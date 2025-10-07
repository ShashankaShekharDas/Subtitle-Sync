using DatabaseClient.Interfaces;

namespace AutoSubtitleSync.Logging.Model
{
    public class ElasticStatsLoggingModel : IElasticModel
    {
        public required string DirectoryName { get; set; }
        public required int TimeTakenInSeconds { get; set; }
    }
}