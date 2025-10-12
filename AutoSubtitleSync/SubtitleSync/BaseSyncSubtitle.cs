using System.Diagnostics;
using AutoSubtitleSync.Helpers;
using AutoSubtitleSync.Logging.Model;
using DatabaseClient.Constants.SQL;

namespace AutoSubtitleSync.SubtitleSync
{
    public class BaseSyncSubtitle(int retryCount = 3)
    {
        private const string SubtitleExtension = ".srt";
        private static readonly WhereClause CheckIfUnstartedOrErroredJobsExists =
            new(nameof(PostgresRowLoggingModel.JobStatus), $"{(int)Status.NotStarted}", DatabaseOperator.Equal);
        
        public async Task FindAndIndexDirectoriesEligibleForSync(string directory)
        {
            var subDirectories = Directory.GetDirectories(directory);
            var videoAndSubtitlePair = new List<KeyValuePair<string,string>>();
            foreach (var subDirectory in subDirectories)
            {
                await FindAndIndexDirectoriesEligibleForSync(subDirectory);
            }
        
            var allFilesInDirectory = Directory.GetFiles(directory);
            var videoFilesInDirectory = allFilesInDirectory.Where(file => Constants.VideoFileFormats.Contains(Path.GetExtension(file)));

            foreach (var videoFile in videoFilesInDirectory)
            {
                var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(videoFile);
                var subtitleFile = allFilesInDirectory.Where(
                        file => Path.GetFileNameWithoutExtension(file).StartsWith(fileNameWithoutExtension) 
                                && Path.GetExtension(file) == SubtitleExtension
                                && 
                                (
                                    Path.GetFileNameWithoutExtension(file).Replace(fileNameWithoutExtension, "") == "" 
                                    || Path.GetFileNameWithoutExtension(file).Replace(fileNameWithoutExtension, "").Contains("eng")
                                )
                    );
                foreach (var subtitle in subtitleFile)
                {
                    videoAndSubtitlePair.Add(new KeyValuePair<string, string>(videoFile, subtitle));
                }
            }

            if (!videoAndSubtitlePair.Any())
            {
                return;
            }
            
        #region Log Rows to Postgres
            await DatabaseHelper.LogRowToPostgres(videoAndSubtitlePair);
        #endregion
        }

        private bool SyncForFiles(IEnumerable<string[]> videoAndSubtitlePair)
        {
            var maxDegreeOfParallelism = int.Parse(Constants.Parallelism);

            
            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = maxDegreeOfParallelism
            };
        
            Parallel.ForEach(videoAndSubtitlePair, parallelOptions, pair =>
            {
                if (pair[0] == "Complete")
                {
                    return;
                }

                var stopWatch = new Stopwatch();
                stopWatch.Start();
                    
                var isSubtitleSyncSuccessful = false;
                var tried = 0;
                while (tried < retryCount && !isSubtitleSyncSuccessful)
                {
                    var videoPath = pair[0];
                    var subtitlePath = pair[1];


                    var subtitleSyncProcess = new ProcessStartInfo
                    {
                        FileName = "/bin/bash",
                        ArgumentList =
                            { $"{Directory.GetCurrentDirectory()}/SubtitleSync/sync-sub.sh", videoPath, subtitlePath },
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                    using var process = Process.Start(subtitleSyncProcess);
                    if (process is null)
                    {
                        continue;
                    }

                    var stderr = process.StandardError.ReadToEnd();
                    process.WaitForExit();

                    if (process.ExitCode != 0)
                    {
                        Console.Error.WriteLine(
                            $"sync-sub.sh failed for:\nVideo: {videoPath}\nSubtitle: {subtitlePath}\nError: {stderr}");
                        tried++;
                    }
                    else
                    {
                        isSubtitleSyncSuccessful = true;
                    }
                }
                DatabaseHelper.UpdateStatusToPostgres(pair);
                stopWatch.Stop();
                DatabaseHelper.LogRecordToElastic(pair.First(), stopWatch.Elapsed.Seconds, new FileInfo(pair[0]).Length);
            });
            return true;
        }

        public async Task SyncUnsyncedFiles()
        {
            var unSyncedRows = await DatabaseHelper.SearchForRows(CheckIfUnstartedOrErroredJobsExists);
            var allRowsInASingleList = unSyncedRows.Select(row => (string[])[row.VideoFileDirectory, row.SubtitleFileDirectory]).ToList();

            var isAllSuccess = SyncForFiles(allRowsInASingleList);

            if (isAllSuccess)
            {
                await DatabaseHelper.DeleteAllRows();
            }
        }
    }
}