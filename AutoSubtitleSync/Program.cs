using System.Configuration;
using AutoSubtitleSync.Helpers;
using AutoSubtitleSync.SubtitleSync;

namespace AutoSubtitleSync
{
    public static class Program
    {
        private static async Task Main()
        {
            await FirstTimeSetup.Startup();
            var unfinishedJob = await CheckIfUnfinishedSyncPresent();
            var baseSubtitleSync = new BaseSyncSubtitle();

            if (!unfinishedJob)
            {
                Constants.Guid = Guid.NewGuid();
                await baseSubtitleSync.FindAndIndexDirectoriesEligibleForSync(Constants.BaseMediaDirectory);
                
                Console.WriteLine("Logging placeholder record to declare that Finding Directories was successful");
                await DatabaseHelper.LogRowToPostgres([new KeyValuePair<string, string>("Complete", string.Empty)]);
            }

            await baseSubtitleSync.SyncUnsyncedFiles();
        }

        private static async Task<bool> CheckIfUnfinishedSyncPresent()
        {
            var unfinishedSyncJob = await DatabaseHelper.CheckIfRowIsPresent();
            if (!unfinishedSyncJob)
            {
                await DatabaseHelper.DeleteAllRows();
            }

            return unfinishedSyncJob;
        }
    }
}