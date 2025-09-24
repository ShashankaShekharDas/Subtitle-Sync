namespace AutoSubtitleSync;

class Program
{
    private static HashSet<string> VideoFileFormats =
    [
        "webm", "mkv", "flv", "vob", "ogv", "ogg", "drc", "gifv", "mng", "avi", "mts", "m2ts", "ts", "mov", "qt", "wmv",
        "yuv", "rm", "rmvb", "viv", "asf", "amv", "mp4", "m4p", "m4v", "mpg", "mp2", "mpeg", "mpe", "mpv", "m2v", "3gp",
        "3g2", "mxf", "roq", "nsv", "f4v", "f4p", "f4a", "f4b"
    ];
    
    static void Main(string[] args)
    {
        var baseMediaDirectory = Environment.GetEnvironmentVariable("BaseMediaDirectory") 
                                 ?? throw new ArgumentNullException("BaseMediaDirectory is not set in environment variables.");
    }
    
    static void SyncSubtitlesForDirectoryAndSubDirectories(string directory)
    {
        var subDirectories = Directory.GetDirectories(directory);
        foreach (var subDirectory in subDirectories)
        {
            SyncSubtitlesForDirectoryAndSubDirectories(subDirectory);
        }
        
        Console.WriteLine($"Syncing subtitles for {directory}");

        var allFilesInDirectory = Directory.GetFiles(directory);
        var videoFilesInDirectory = allFilesInDirectory.Where(file => VideoFileFormats.Contains(Path.GetExtension(file)));
    }
}