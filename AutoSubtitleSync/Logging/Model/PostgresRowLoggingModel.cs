using System.Diagnostics.CodeAnalysis;
using DatabaseClient.Interfaces;
using Npgsql;

namespace AutoSubtitleSync.Logging.Model
{
    public class PostgresRowLoggingModel : IDatabaseModels
    {
        public PostgresRowLoggingModel()
        {
        }

        [SetsRequiredMembers]
        public PostgresRowLoggingModel(string guid,
                                       string videoFileDirectory,
                                       string subtitleFileDirectory,
                                       Status jobStatus)
        {
            Guid = guid;
            VideoFileDirectory = videoFileDirectory;
            SubtitleFileDirectory = subtitleFileDirectory;
            JobStatus = jobStatus;
        }

        public required string Guid { get; set; }
        public required string VideoFileDirectory { get; set; }
        public string SubtitleFileDirectory { get; set; } = "NA";
        public Status JobStatus { get; set; } = Status.NotStarted;

        public static PostgresRowLoggingModel? Deserialize(NpgsqlDataReader? reader)
        {
            if (reader is null)
            {
                return null;
            }

            var guid = reader.GetString(0);
            var videoFileDirectory = reader.GetString(1);
            var subtitleFileDirectory = reader.GetString(2);
            var status = (Status)reader.GetInt32(3);

            return new PostgresRowLoggingModel
            {
                Guid = guid,
                VideoFileDirectory = videoFileDirectory,
                SubtitleFileDirectory = subtitleFileDirectory,
                JobStatus = status
            };
        }
    }

    public enum Status
    {
        NotStarted = 0,
        Started = 1,
        Finished = 2
    }
}