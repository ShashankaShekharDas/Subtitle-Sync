using AutoSubtitleSync.Helpers;
using AutoSubtitleSync.Logging.Model;
using DatabaseClient.Constants.SQL;
using DatabaseClient.Interfaces;
using Moq;
using Npgsql;

namespace AutoSubtitleSync.Tests.Helpers
{
    public class DatabaseHelperTest
    {
        private readonly Mock<IElasticHelper<ElasticStatsLoggingModel>> _mockedElasticHelperObject = new();
        private readonly Mock<IGenericSqlDatabaseHelper<PostgresRowLoggingModel>> _mockedGenericDatabase = new();

        private readonly List<PostgresRowLoggingModel> _rows =
        [
            new(Guid.NewGuid().ToString(), "directory", "subtitleFileDirectory", Status.Finished)
        ];

        [OneTimeSetUp]
        public void OneTimeSetup()
        {
            _mockedElasticHelperObject.Setup(m => m.InsertData(It.IsAny<List<ElasticStatsLoggingModel>>())).Returns(true);
            _mockedGenericDatabase.Setup(m => m.InsertDataAsync(It.IsAny<List<PostgresRowLoggingModel>>())).Returns(Task.FromResult(true));
            _mockedGenericDatabase.Setup(m => m.DeleteRowsAsync(It.IsAny<List<WhereClause>>())).Returns(Task.FromResult(true));
            _mockedGenericDatabase.Setup(m => m.SearchRows(It.IsAny<List<WhereClause>>(), PostgresRowLoggingModel.Deserialize))
                .Returns(Task.FromResult(_rows)!);
            DatabaseHelper.Init(_mockedElasticHelperObject.Object, _mockedGenericDatabase.Object);
        }

        [TestCase("dir", 123, 456L)]
        [TestCase("dir2", 0, 123L)]
        [TestCase("dir3", 789, 612L)]
        public void AssertThatLoggingToElasticWorksAsExpected(string directory,
                                                              int time,
                                                              long size)
        {
            DatabaseHelper.LogRecordToElastic(directory, time, size);
            _mockedElasticHelperObject.Verify(m => 
                                                m.InsertData(
                                                        It.Is<IEnumerable<ElasticStatsLoggingModel>>(
                                                            record => 
                                                                record.First().DirectoryName == directory &&
                                                                record.First().TimeTakenInSeconds == time &&
                                                                record.First().SizeInBytes == size)
                                                    )
                                            , Times.Once);
        }
        
        [TestCase("key1", "value1")]
        [TestCase("key2", "value2")]
        [TestCase("key3", "value3")]
        public async Task AssertThatLoggingToPostgresWorksAsExpected(string key, string value)
        {
            var keyValuePair = new KeyValuePair<string, string>(key, value);
            await DatabaseHelper.LogRowToPostgres([keyValuePair]);
            _mockedGenericDatabase.Verify(m => 
                                            m.InsertDataAsync(
                                                    It.Is<List<PostgresRowLoggingModel>>(
                                                        record => 
                                                            record.First().Guid == Constants.Guid.ToString() &&
                                                            record.First().VideoFileDirectory == key &&
                                                            record.First().SubtitleFileDirectory == value &&
                                                            record.First().JobStatus == Status.NotStarted )
                                                )
                                        , Times.Once);
        }

        [Test]
        public async Task AssertThatRowChecksReturnExpectedResult()
        {
            Assert.That(await DatabaseHelper.CheckIfRowIsPresent(), Is.True);
        }
        
        [TestCase("colA", "valA", DatabaseOperator.Equal)]
        [TestCase("colB", "valB", DatabaseOperator.NotEqual)]
        [TestCase("colC", "valC", DatabaseOperator.GreaterThan)]
        public async Task AssertThatRowChecksReturnExpectedResult(string column, string value, DatabaseOperator operation)
        {
            var whereClause = new WhereClause(column, value, operation);

            var filteredRows = await DatabaseHelper.SearchForRows(whereClause);
            Assert.That(filteredRows, Is.Not.Null.Or.Empty);
            
            _mockedGenericDatabase.Verify(m => 
                    m.SearchRows(
                            It.Is<List<WhereClause>>(clause => clause.First() == whereClause), 
                            It.IsAny<Func<NpgsqlDataReader, PostgresRowLoggingModel?>>()
                        )
                , Times.Once);
        }
    }
}