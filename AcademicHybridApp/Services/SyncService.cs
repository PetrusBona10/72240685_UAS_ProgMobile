using System.Text.Json;
using AcademicHybridApp.Models;
using AcademicHybridApp.Services.Local;

namespace AcademicHybridApp.Services;

public sealed class SyncService : ISyncService, IDisposable
{
    private readonly IConnectivityService _connectivityService;
    private readonly IKonsultasiService _konsultasiService;
    private readonly IOfflineDataService _offlineDataService;
    private readonly IUserContext _userContext;
    private readonly LocalDatabase _localDatabase;
    private readonly CheckInSendGuard _sendGuard;
    private readonly SemaphoreSlim _syncGate = new(1, 1);
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public SyncService(
        IConnectivityService connectivityService,
        IKonsultasiService konsultasiService,
        IOfflineDataService offlineDataService,
        IUserContext userContext,
        LocalDatabase localDatabase,
        CheckInSendGuard sendGuard)
    {
        _connectivityService = connectivityService;
        _konsultasiService = konsultasiService;
        _offlineDataService = offlineDataService;
        _userContext = userContext;
        _localDatabase = localDatabase;
        _sendGuard = sendGuard;
        _localDatabase.SyncQueueChanged += OnQueueChanged;
    }

    public event EventHandler? Changed;

    public async Task<SyncRunResult> SyncPendingCheckInsAsync(int mahasiswaId)
    {
        if (mahasiswaId <= 0)
        {
            return new SyncRunResult(false, 0, 0, "Pilih pengguna mahasiswa terlebih dahulu.");
        }

        if (!await _syncGate.WaitAsync(0))
        {
            return new SyncRunResult(_connectivityService.IsOnline, 0, 0, "Proses sinkronisasi sedang berjalan.");
        }

        try
        {
            if (!await _connectivityService.CheckAsync())
            {
                return new SyncRunResult(false, 0, 0, "Tidak dapat sinkron saat offline. Periksa koneksi lalu coba lagi.");
            }

            var sent = 0;
            var failed = 0;
            string? stopMessage = null;
            var items = await _localDatabase.GetSyncQueueItemsAsync(mahasiswaId);
            foreach (var item in items.Where(item => item.EntityType == "CheckIn" && item.Operation == "POST" && item.SyncStatus == SyncStatusValues.Pending))
            {
                if (_userContext.ActiveUserType != "Mahasiswa" || _userContext.ActiveMahasiswaId != mahasiswaId)
                {
                    stopMessage = "Pengguna aktif telah berubah. Sinkronisasi dihentikan; item yang tersisa tetap menunggu.";
                    break;
                }

                if (!int.TryParse(item.EntityId, out var konsultasiId))
                {
                    await _localDatabase.UpdateSyncQueueItemAsync(item.LocalId, mahasiswaId, SyncStatusValues.Failed, item.RetryCount + 1, "ID konsultasi pada antrean tidak valid.");
                    failed++;
                    continue;
                }

                using var lease = _sendGuard.TryAcquire(mahasiswaId, konsultasiId);
                if (lease is null)
                {
                    continue;
                }

                CheckInRequest? request;
                try
                {
                    request = JsonSerializer.Deserialize<CheckInRequest>(item.PayloadJson, _jsonOptions);
                }
                catch (JsonException)
                {
                    request = null;
                }

                if (request is null)
                {
                    await _localDatabase.UpdateSyncQueueItemAsync(item.LocalId, mahasiswaId, SyncStatusValues.Failed, item.RetryCount + 1, "Data check-in pada antrean tidak dapat dibaca.");
                    failed++;
                    continue;
                }

                var response = await _konsultasiService.CheckInAsync(konsultasiId, request);
                if (response.Success)
                {
                    if (response.Data is not null)
                    {
                        await CacheUpdatedCheckInAsync(mahasiswaId, response.Data);
                    }

                    await _localDatabase.UpdateSyncQueueItemAsync(item.LocalId, mahasiswaId, SyncStatusValues.Synced, item.RetryCount, null);
                    sent++;
                    continue;
                }

                var retryable = response.StatusCode >= 500 || (!response.StatusCode.HasValue && !_connectivityService.IsOnline);
                var nextStatus = retryable ? SyncStatusValues.Pending : SyncStatusValues.Failed;
                await _localDatabase.UpdateSyncQueueItemAsync(item.LocalId, mahasiswaId, nextStatus, item.RetryCount + 1, response.Message);
                failed++;
                if (retryable && !_connectivityService.IsOnline)
                {
                    break;
                }
            }

            if (stopMessage is null)
            {
                await RefreshCachesAsync(mahasiswaId);
            }
            Changed?.Invoke(this, EventArgs.Empty);
            return new SyncRunResult(_connectivityService.IsOnline, sent, failed, stopMessage);
        }
        finally
        {
            _syncGate.Release();
        }
    }

    public async Task<SyncRunResult> RetryFailedCheckInAsync(int mahasiswaId, long localId)
    {
        var changed = await _localDatabase.RetryFailedSyncQueueItemAsync(localId, mahasiswaId);
        if (!changed)
        {
            return new SyncRunResult(_connectivityService.IsOnline, 0, 0, "Item gagal tidak ditemukan.");
        }

        return await SyncPendingCheckInsAsync(mahasiswaId);
    }

    public Task<bool> DeleteFailedCheckInAsync(int mahasiswaId, long localId) =>
        _localDatabase.DeleteFailedSyncQueueItemAsync(localId, mahasiswaId);

    public Task<List<SyncQueueItemRecord>> GetQueueItemsAsync(int mahasiswaId) =>
        _localDatabase.GetSyncQueueItemsAsync(mahasiswaId);

    public Task<int> GetPendingCountAsync(int mahasiswaId) =>
        _localDatabase.GetPendingSyncQueueCountAsync(mahasiswaId);

    private async Task RefreshCachesAsync(int mahasiswaId)
    {
        if (!_connectivityService.IsOnline)
        {
            return;
        }

        var consultations = await _offlineDataService.GetKonsultasiMahasiswaAsync(mahasiswaId);
        var schedules = await _offlineDataService.GetAvailableJadwalForMahasiswaAsync(mahasiswaId);
        if (consultations.Success && !consultations.IsFromCache && schedules.Success && !schedules.IsFromCache)
        {
            _localDatabase.SetLastSyncUtc(DateTimeOffset.UtcNow);
        }
    }

    private async Task CacheUpdatedCheckInAsync(int mahasiswaId, KonsultasiModel updatedConsultation)
    {
        try
        {
            const string ownerType = "Mahasiswa";
            var ownerId = mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var snapshot = await _localDatabase.GetKonsultasiSnapshotAsync(ownerType, ownerId);
            var consultations = snapshot is null
                ? new List<KonsultasiModel>()
                : JsonSerializer.Deserialize<List<KonsultasiModel>>(snapshot.PayloadJson, _jsonOptions) ?? [];
            consultations.RemoveAll(item => item.KonsultasiId == updatedConsultation.KonsultasiId);
            consultations.Add(updatedConsultation);
            await _localDatabase.SaveKonsultasiSnapshotAsync(ownerType, ownerId, consultations, DateTimeOffset.UtcNow);
        }
        catch (Exception)
        {
            // Queue status still reflects the server response; a later successful refresh repairs the cache.
        }
    }

    private void OnQueueChanged(object? sender, EventArgs args) => Changed?.Invoke(this, EventArgs.Empty);

    public void Dispose() => _localDatabase.SyncQueueChanged -= OnQueueChanged;
}
