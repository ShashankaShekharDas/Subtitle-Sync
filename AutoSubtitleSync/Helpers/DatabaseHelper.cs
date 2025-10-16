using AutoSubtitleSync.Logging.Model;
using DatabaseClient.Constants.SQL;
using DatabaseClient.Databases.Elastic;
using DatabaseClient.Databases.Postgres;
using DatabaseClient.Interfaces;

namespace AutoSubtitleSync.Helpers
{
    public static class DatabaseHelper
    {
        private static readonly WhereClause CheckIfUnfinishedJobExists =
            new(nameof(PostgresRowLoggingModel.VideoFileDirectory), "Complete", DatabaseOperator.Equal);

        private static IElasticHelper<ElasticStatsLoggingModel> _elasticHelper = new GenericElasticHelper<ElasticStatsLoggingModel>(Constants.ElasticUri);

        private static IGenericSqlDatabaseHelper<PostgresRowLoggingModel> _postgresHelper =
            new GenericPostgresDatabaseHelper<PostgresRowLoggingModel>(Constants.PostgresUri);

        public static void Init(IElasticHelper<ElasticStatsLoggingModel> elasticHelper,
                                IGenericSqlDatabaseHelper<PostgresRowLoggingModel> databaseHelper)
        {
            _elasticHelper = elasticHelper;
            _postgresHelper = databaseHelper;
        }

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
            _elasticHelper.InsertData([elasticLogRecords]);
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

            return await _postgresHelper.InsertDataAsync(rowList);
        }

        public static async Task<bool> CheckIfRowIsPresent()
        {
            var searchedRow = await SearchForRows(CheckIfUnfinishedJobExists);
            return searchedRow.Any();
        }

        public static async Task<List<PostgresRowLoggingModel>> SearchForRows(WhereClause clause)
        {
            var filteredRows = await _postgresHelper.SearchRows([clause], PostgresRowLoggingModel.Deserialize);
            return filteredRows ?? [];
        }

        public static async Task DeleteAllRows()
        {
            await _postgresHelper.DeleteRowsAsync(null);
        }

        public static void UpdateStatusToPostgres(string[] pair)
        {
            var deletingWhereClause = new List<WhereClause>
            {
                new(nameof(PostgresRowLoggingModel.VideoFileDirectory), pair[0], DatabaseOperator.Equal),
                new(nameof(PostgresRowLoggingModel.SubtitleFileDirectory), pair[1], DatabaseOperator.Equal)
            };
            _postgresHelper.DeleteRows(deletingWhereClause);

            var postgresRow = new PostgresRowLoggingModel
            {
                Guid = Constants.Guid.ToString(),
                VideoFileDirectory = pair[0],
                SubtitleFileDirectory = pair[1],
                JobStatus = Status.Finished
            };

            _postgresHelper.InsertData([postgresRow]);
        }
    }
}