using System.Configuration;

namespace AutoSubtitleSync.Helpers
{
    public static class Constants
    {
        public static Guid Guid = Guid.NewGuid();
        public static readonly string Parallelism = ConfigurationManager.AppSettings["NumberOfThreadsToUse"] ?? "1";

        public static readonly string BaseMediaDirectory = ConfigurationManager.AppSettings["BaseMediaDirectory"]
                                                           ?? throw new ArgumentException("ElasticLoggingUri not found in app.config");

        public static readonly string ElasticUri = ConfigurationManager.AppSettings["ElasticLoggingUri"]
                                                   ?? throw new ArgumentException("ElasticLoggingUri not found in app.config");

        public static readonly string PostgresUri =
            ConfigurationManager.AppSettings["PostgresLoggingUri"] ?? throw new ArgumentException("PostgresUri not found in app.config");

        public static readonly HashSet<string> VideoFileFormats =
        [
            ".webm", ".mkv", ".flv", ".vob", ".ogv", ".ogg", ".drc", ".gifv", ".mng", ".avi", ".mts", ".m2ts", ".ts",
            ".mov", ".qt", ".wmv", ".yuv", ".rm", ".rmvb", ".viv", ".asf", ".amv", ".mp4", ".m4p", ".m4v", ".mpg", ".mp2",
            ".mpeg", ".mpe", ".mpv", ".m2v", ".3gp", ".3g2", ".mxf", ".roq", ".nsv", ".f4v", ".f4p", ".f4a", ".f4b"
        ];
    }
}