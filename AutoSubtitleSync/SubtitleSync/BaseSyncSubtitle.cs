using System.Diagnostics;
using AutoSubtitleSync.Helpers;

namespace AutoSubtitleSync.SubtitleSync;

public class BaseSyncSubtitle
{
    private const string SubtitleExtension = ".srt";
    private readonly int _retryCount;

    public BaseSyncSubtitle(int retryCount = 3)
    {
        _retryCount = retryCount;
    }
    public void SyncSubtitlesForDirectoryAndSubDirectories(string directory)
    {
        var subDirectories = Directory.GetDirectories(directory);
        foreach (var subDirectory in subDirectories)
        {
            SyncSubtitlesForDirectoryAndSubDirectories(subDirectory);
        }
        
        Console.WriteLine($"Trying to sync subtitles for {directory}");

        var allFilesInDirectory = Directory.GetFiles(directory);
        var videoFilesInDirectory = allFilesInDirectory.Where(file => Constants.VideoFileFormats.Contains(Path.GetExtension(file)));

        var videoAndSubtitlePair = new List<string[]>();
        foreach (var videoFile in videoFilesInDirectory)
        {
            var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(videoFile);
            // var subtitleFile = Path.Combine(directory, $"{fileNameWithoutExtension}{SubtitleExtension}");
            // if (!File.Exists(subtitleFile))
            // {
            //     continue;
            // }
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

        if (videoAndSubtitlePair.Any())
        {
            Console.WriteLine(1);
        }
        SyncForFiles(videoAndSubtitlePair);
    }

    private bool SyncForFiles(IEnumerable<string[]> videoAndSubtitlePair)
    {
        foreach (var pair in videoAndSubtitlePair)
        {
            var isSubtitleSyncSuccessful = false;
            var tried = 0;
            while (tried < _retryCount && !isSubtitleSyncSuccessful)
            {
                var videoPath = pair[0];
                var subtitlePath = pair[1];

                var subtitleSyncProcess = new ProcessStartInfo
                {
                    FileName = "/bin/bash",
                    ArgumentList = { $"{Directory.GetCurrentDirectory()}/SubtitleSync/sync-sub.sh", videoPath, subtitlePath },
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                
                using var process = System.Diagnostics.Process.Start(subtitleSyncProcess);
                if (process is null) continue;

                var stdout = process.StandardOutput.ReadToEnd();
                var stderr = process.StandardError.ReadToEnd();
                process.WaitForExit();

                if (process.ExitCode != 0)
                {
                    Console.Error.WriteLine($"sync-sub.sh failed for:\nVideo: {videoPath}\nSubtitle: {subtitlePath}\nError: {stderr}");
                    tried++;
                    isSubtitleSyncSuccessful = false;
                }
                else
                {
                    isSubtitleSyncSuccessful = true;
                }
            }
        }
        return true;
    }
}