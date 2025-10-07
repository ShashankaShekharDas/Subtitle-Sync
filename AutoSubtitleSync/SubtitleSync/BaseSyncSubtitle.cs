using System.Diagnostics;
using AutoSubtitleSync.Helpers;
using AutoSubtitleSync.Logging;
using AutoSubtitleSync.Logging.Model;
using DatabaseClient.Databases.Elastic;

namespace AutoSubtitleSync.SubtitleSync
{
    public class BaseSyncSubtitle(string elasticUri, int retryCount = 3)
    {
        private const string SubtitleExtension = ".srt";
        private readonly GenericElasticHelper<ElasticStatsLoggingModel> _elasticHelper = new(elasticUri);

        private async Task<bool> LogRecordToElastic(string directoryName, int timeTakenInSeconds)
        {
            var elasticLogRecords = new ElasticStatsLoggingModel
                                    {
                                        DirectoryName = new DirectoryInfo(directoryName).Name,
                                        TimeTakenInSeconds = timeTakenInSeconds
                                    };
            var isInsertSuccess = await _elasticHelper.InsertData(elasticLogRecords, retryCount);
            return isInsertSuccess;
        }

        public async Task SyncSubtitlesForDirectoryAndSubDirectories(string directory)
        {
            var subDirectories = Directory.GetDirectories(directory);
            var videoAndSubtitlePair = new List<string[]>();
            foreach (var subDirectory in subDirectories)
            {
                await SyncSubtitlesForDirectoryAndSubDirectories(subDirectory);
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
                    videoAndSubtitlePair.Add([videoFile, subtitle]);
                }
            }

            if (videoAndSubtitlePair.Count == 0)
            {
                return;
            }

            
        #region Sync subtitle and LogToElastic
            Console.WriteLine($"Trying to sync subtitles for {directory}");
            var stopwatch = new Stopwatch();
            stopwatch.Start();
            SyncForFiles(videoAndSubtitlePair);
            stopwatch.Stop();
            
            await LogRecordToElastic(directory, stopwatch.Elapsed.Seconds);
        #endregion
            
        }

        private bool SyncForFiles(IEnumerable<string[]> videoAndSubtitlePair)
        {
            var maxDegreeOfParallelism = Math.Max(1, 
                    Math.Min(Environment.ProcessorCount / 2, videoAndSubtitlePair.Count())
                );
            Console.WriteLine($"Using {maxDegreeOfParallelism} number of threads.");
            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = maxDegreeOfParallelism
            };
        
            Parallel.ForEach(videoAndSubtitlePair, parallelOptions, pair =>
            {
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

                    using var process = System.Diagnostics.Process.Start(subtitleSyncProcess);
                    if (process is null)
                    {
                        continue;
                    }

                    var stdout = process.StandardOutput.ReadToEnd();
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
            });
            return true;
        }
    }
}