using AutoSubtitleSync.SubtitleSync;

namespace AutoSubtitleSync;

public static class Program
{
    private static void Main()
    {
        var baseSubtitleSync = new BaseSyncSubtitle();
        var baseMediaDirectory = Environment.GetEnvironmentVariable("BaseMediaDirectory") 
                                 ?? throw new DirectoryNotFoundException("BaseMediaDirectory is not set in environment variables.");

        baseSubtitleSync.SyncSubtitlesForDirectoryAndSubDirectories(baseMediaDirectory);
    }
}