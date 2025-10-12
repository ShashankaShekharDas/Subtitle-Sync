using AutoSubtitleSync.Logging.Model;
using DatabaseClient.Databases.Postgres;

namespace AutoSubtitleSync.Helpers
{
    public static class FirstTimeSetup
    {
        private static readonly PostgresDatabaseHelper<PostgresRowLoggingModel> PostgresHelper = new(Constants.PostgresUri);

        public static async Task Startup()
        {
            await PostgresHelper.CreateTableAsync();
        }
    }
}