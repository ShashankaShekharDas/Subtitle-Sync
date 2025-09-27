using AutoSubtitleSync.SubtitleSync;

namespace AutoSubtitleSync;

public static class Program
{
    private static void Main()
    {
        var baseSubtitleSync = new BaseSyncSubtitle();
        // var baseMediaDirectory = Environment.GetEnvironmentVariable("BaseMediaDirectory") 
        //                          ?? throw new DirectoryNotFoundException("BaseMediaDirectory is not set in environment variables.");
        var baseMediaDirectory = @"/run/user/1000/gvfs/smb-share:server=192.168.1.240,share=shashanka/Jellyfin/tvseries/Hannibal";

        baseSubtitleSync.SyncSubtitlesForDirectoryAndSubDirectories(baseMediaDirectory);
    }
}