using System.Configuration;
using AutoSubtitleSync.SubtitleSync;

namespace AutoSubtitleSync
{
    public static class Program
    {
        private static void Main()
        {
            var baseMediaDirectory = ConfigurationManager.AppSettings["BaseMediaDirectory"];
            var elasticUri = ConfigurationManager.AppSettings["ElasticLoggingUri"] ?? throw new ArgumentException("ElasticLoggingUri not found in app.config");
            var baseSubtitleSync = new BaseSyncSubtitle(elasticUri);

            if (string.IsNullOrEmpty(baseMediaDirectory))
            {
                throw new ArgumentException("BaseMediaDirectory not found in app.config");       
            }

            baseSubtitleSync.SyncSubtitlesForDirectoryAndSubDirectories(baseMediaDirectory);
        }
    }
}