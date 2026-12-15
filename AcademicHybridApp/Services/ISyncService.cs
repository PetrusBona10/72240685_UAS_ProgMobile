using AcademicHybridApp.Services.Local;

namespace AcademicHybridApp.Services;

public interface ISyncService
{
    event EventHandler? Changed;

    Task<SyncRunResult> SyncPendingCheckInsAsync(int mahasiswaId);

    Task<SyncRunResult> RetryFailedCheckInAsync(int mahasiswaId, long localId);

    Task<bool> DeleteFailedCheckInAsync(int mahasiswaId, long localId);

    Task<List<SyncQueueItemRecord>> GetQueueItemsAsync(int mahasiswaId);

    Task<int> GetPendingCountAsync(int mahasiswaId);
}
