using System.Configuration;
using AutoSubtitleSync.SubtitleSync;

namespace AutoSubtitleSync
{
    public static class Program
    {
        private static void Main()
        {
            var baseSubtitleSync = new BaseSyncSubtitle();
            var baseMediaDirectory = ConfigurationManager.AppSettings["BaseMediaDirectory"];

            if (string.IsNullOrEmpty(baseMediaDirectory))
            {
                throw new ArgumentException("BaseMediaDirectory not found in app.config");       
            }

            baseSubtitleSync.SyncSubtitlesForDirectoryAndSubDirectories(baseMediaDirectory);
        }
    }
}