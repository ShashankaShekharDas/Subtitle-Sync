using AutoSubtitleSync.Logging.Model;
using DatabaseClient.Constants.SQL;
using DatabaseClient.Databases.Elastic;
using DatabaseClient.Databases.Postgres;

namespace AutoSubtitleSync.Helpers
{
    public static class DatabaseHelper
    {
        private static readonly WhereClause CheckIfUnfinishedJobExists = new(nameof(PostgresRowLoggingModel.VideoFileDirectory), "Complete", DatabaseOperator.Equal);
        private static readonly GenericElasticHelper<ElasticStatsLoggingModel> ElasticHelper = new(Constants.ElasticUri);
        private static readonly GenericPostgresDatabaseHelper<PostgresRowLoggingModel> PostgresHelper = new(Constants.PostgresUri);

        public static void LogRecordToElastic(string directoryName, 
                                                    int timeTakenInSeconds,
                                                    long sizeInBytes)
        {
            var elasticLogRecords = new ElasticStatsLoggingModel
            {
                FinishedAt = DateTime.UtcNow,
                DirectoryName = new DirectoryInfo(directoryName).Name,
                TimeTakenInSeconds = timeTakenInSeconds,
                SizeInBytes = sizeInBytes
            };
            ElasticHelper.InsertData([elasticLogRecords]);
        }
        
        public static async Task<bool> LogRowToPostgres(List<KeyValuePair<string, string>> rowsToInsert)
        {
            var rowList = new List<PostgresRowLoggingModel>();
            
            foreach (var rowToInsert in rowsToInsert)
            {
                var postgresRow = new PostgresRowLoggingModel
                {
                    Guid = Constants.Guid.ToString(),
                    VideoFileDirectory = rowToInsert.Key,
                    SubtitleFileDirectory = string.IsNullOrEmpty(rowToInsert.Value) ? "NA" : rowToInsert.Value,
                    JobStatus = Status.NotStarted
                };
                rowList.Add(postgresRow);
            }
            
            return await PostgresHelper.InsertDataAsync(rowList);
        }
        
        public static async Task<bool> CheckIfRowIsPresent()
        {
            var searchedRow = await SearchForRows(CheckIfUnfinishedJobExists);
            return searchedRow.Any();
        }

        public static async Task<List<PostgresRowLoggingModel>> SearchForRows(WhereClause clause)
        {
            var filteredRows = await PostgresHelper.SearchRows([clause], PostgresRowLoggingModel.Deserialize);
            return filteredRows ?? [];
        }

        public static async Task DeleteAllRows()
        {
            await PostgresHelper.DeleteRowsAsync(null);
        }

        public static void UpdateStatusToPostgres(string[] pair)
        {
            var deletingWhereClause = new List<WhereClause>
            {
                new WhereClause(nameof(PostgresRowLoggingModel.VideoFileDirectory), pair[0], DatabaseOperator.Equal),
                new WhereClause(nameof(PostgresRowLoggingModel.SubtitleFileDirectory), pair[1], DatabaseOperator.Equal)
            };
            PostgresHelper.DeleteRows(deletingWhereClause);
            
            var postgresRow = new PostgresRowLoggingModel
            {
                Guid = Constants.Guid.ToString(),
                VideoFileDirectory = pair[0],
                SubtitleFileDirectory = pair[1],
                JobStatus = Status.Finished
            };
            
            PostgresHelper.InsertData([postgresRow]);
        }
    }
}