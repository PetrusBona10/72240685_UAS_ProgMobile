using AcademicHybridApp.Models;
using AcademicHybridApp.Services.Local;
using Microsoft.Data.Sqlite;

namespace AcademicApi.Tests.Offline;

public sealed class LocalDatabaseSyncQueueTests
{
    [Fact]
    public async Task SyncedItemCannotBeOverwrittenAsFailed()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"uas-sync-queue-{Guid.NewGuid():N}.db3");
        try
        {
            var database = new LocalDatabase(databasePath);
            await database.InitializeAsync();
            var queued = await database.QueueCheckInAsync(
                mahasiswaId: 81,
                konsultasiId: 914,
                request: new CheckInRequest
                {
                    WaktuCheckIn = DateTimeOffset.UtcNow,
                    Latitude = -7.7,
                    Longitude = 110.3,
                },
                createdAt: DateTimeOffset.UtcNow);

            Assert.True(queued);
            Assert.True(await database.UpdateSyncQueueItemAsync(1, 81, SyncStatusValues.Pending, 1, "Network timeout"));
            Assert.True(await database.UpdateSyncQueueItemAsync(1, 81, SyncStatusValues.Failed, 2, "Conflict"));
            Assert.True(await database.RetryFailedSyncQueueItemAsync(1, 81));
            Assert.True(await database.UpdateSyncQueueItemAsync(1, 81, SyncStatusValues.Synced, 2, null));

            var staleFailureWasApplied = await database.UpdateSyncQueueItemAsync(
                1,
                81,
                SyncStatusValues.Failed,
                retryCount: 1,
                lastError: "Simulated stale response");

            Assert.False(staleFailureWasApplied);
            var item = Assert.Single(await database.GetSyncQueueItemsAsync(81));
            Assert.Equal(SyncStatusValues.Synced, item.SyncStatus);
            Assert.Equal(2, item.RetryCount);
            Assert.Null(item.LastError);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
            {
                var path = databasePath + suffix;
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
