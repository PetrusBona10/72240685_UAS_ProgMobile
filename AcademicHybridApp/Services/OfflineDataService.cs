using System.Globalization;
using System.Net;
using System.Text.Json;
using AcademicHybridApp.Models;
using AcademicHybridApp.Services.Local;

namespace AcademicHybridApp.Services;

public sealed class OfflineDataService : IOfflineDataService
{
    private const string MahasiswaOwnerType = "Mahasiswa";
    private const string DosenOwnerType = "Dosen";
    private const string CacheUnavailableMessage = "Data offline belum tersedia.";
    private readonly IJadwalKonsultasiService _jadwalService;
    private readonly IKonsultasiService _konsultasiService;
    private readonly IMahasiswaService _mahasiswaService;
    private readonly IConnectivityService _connectivityService;
    private readonly LocalDatabase _localDatabase;
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public OfflineDataService(
        IJadwalKonsultasiService jadwalService,
        IKonsultasiService konsultasiService,
        IMahasiswaService mahasiswaService,
        IConnectivityService connectivityService,
        LocalDatabase localDatabase)
    {
        _jadwalService = jadwalService;
        _konsultasiService = konsultasiService;
        _mahasiswaService = mahasiswaService;
        _connectivityService = connectivityService;
        _localDatabase = localDatabase;
    }

    public async Task<OfflineDataResult<List<JadwalModel>>> GetAvailableJadwalForMahasiswaAsync(int mahasiswaId)
    {
        var mahasiswa = await _mahasiswaService.GetByIdAsync(mahasiswaId);
        if (!mahasiswa.Success || mahasiswa.Data is null)
        {
            return await ResolveAsync(
                ServiceResult<List<JadwalModel>>.Fail(mahasiswa.Message, mahasiswa.StatusCode),
                data => _localDatabase.SaveJadwalSnapshotAsync(MahasiswaOwnerType, OwnerId(mahasiswaId), data, DateTimeOffset.UtcNow),
                () => _localDatabase.GetJadwalSnapshotAsync(MahasiswaOwnerType, OwnerId(mahasiswaId)));
        }

        var response = await _jadwalService.GetAvailableByDosenAsync(mahasiswa.Data.DosenId);
        if (response.Success)
        {
            response.Data = (response.Data ?? [])
                .Where(item => item.DosenId == mahasiswa.Data.DosenId && item.StatusJadwal == "Tersedia")
                .OrderBy(item => item.Tanggal)
                .ThenBy(item => item.JamMulai)
                .ToList();
        }

        return await ResolveAsync(
            response,
            data => _localDatabase.SaveJadwalSnapshotAsync(MahasiswaOwnerType, OwnerId(mahasiswaId), data, DateTimeOffset.UtcNow),
            () => _localDatabase.GetJadwalSnapshotAsync(MahasiswaOwnerType, OwnerId(mahasiswaId)));
    }

    public Task<OfflineDataResult<List<KonsultasiModel>>> GetKonsultasiMahasiswaAsync(int mahasiswaId) =>
        GetKonsultasiListAsync(MahasiswaOwnerType, mahasiswaId, () => _konsultasiService.GetByMahasiswaAsync(mahasiswaId));

    public async Task<OfflineDataResult<KonsultasiModel>> GetKonsultasiDetailMahasiswaAsync(int mahasiswaId, int konsultasiId)
    {
        var response = await _konsultasiService.GetByIdAsync(konsultasiId);
        if (response.Success && response.Data?.MahasiswaId != mahasiswaId)
        {
            return Failure<KonsultasiModel>("Konsultasi ini bukan milik pengguna aktif.", (int)HttpStatusCode.Forbidden);
        }

        if (response.Success && response.Data is not null)
        {
            var cachedAt = DateTimeOffset.UtcNow;
            try
            {
                var snapshot = await _localDatabase.GetKonsultasiSnapshotAsync(MahasiswaOwnerType, OwnerId(mahasiswaId));
                var consultations = snapshot is null
                    ? []
                    : JsonSerializer.Deserialize<List<KonsultasiModel>>(snapshot.PayloadJson, _jsonOptions) ?? [];
                consultations.RemoveAll(item => item.KonsultasiId == konsultasiId);
                consultations.Add(response.Data);
                await _localDatabase.SaveKonsultasiSnapshotAsync(MahasiswaOwnerType, OwnerId(mahasiswaId), consultations, cachedAt);
                _localDatabase.SetLastSyncUtc(cachedAt);
            }
            catch (Exception)
            {
                // The live detail remains usable when the local cache cannot be updated.
            }

            return Live(response.Data);
        }

        if (!ShouldUseCache(response.StatusCode))
        {
            return Failure<KonsultasiModel>(response.Message, response.StatusCode);
        }

        var cache = await TryReadCacheAsync(() => _localDatabase.GetKonsultasiSnapshotAsync(MahasiswaOwnerType, OwnerId(mahasiswaId)));
        if (cache is null)
        {
            return CacheUnavailable<KonsultasiModel>();
        }

        try
        {
            var consultations = JsonSerializer.Deserialize<List<KonsultasiModel>>(cache.PayloadJson, _jsonOptions) ?? [];
            var consultation = consultations.FirstOrDefault(item => item.KonsultasiId == konsultasiId);
            return consultation is null
                ? CacheUnavailable<KonsultasiModel>()
                : Cached(consultation, cache.CachedAtUtc);
        }
        catch (JsonException)
        {
            return CacheUnavailable<KonsultasiModel>();
        }
    }

    public Task<OfflineDataResult<List<JadwalModel>>> GetJadwalDosenAsync(int dosenId) =>
        GetJadwalListAsync(DosenOwnerType, dosenId, () => _jadwalService.GetByDosenAsync(dosenId));

    public Task<OfflineDataResult<List<KonsultasiModel>>> GetKonsultasiDosenAsync(int dosenId) =>
        GetKonsultasiListAsync(DosenOwnerType, dosenId, () => _konsultasiService.GetByDosenAsync(dosenId));

    public async Task<ServiceResult<KonsultasiDraftModel?>> GetKonsultasiDraftAsync(int mahasiswaId, int jadwalKonsultasiId)
    {
        try
        {
            var draft = await _localDatabase.GetKonsultasiDraftAsync(mahasiswaId, jadwalKonsultasiId);
            if (draft is null)
            {
                return ServiceResult<KonsultasiDraftModel?>.Ok(null);
            }

            var model = await MapDraftAsync(mahasiswaId, draft);
            return ServiceResult<KonsultasiDraftModel?>.Ok(model);
        }
        catch (Exception)
        {
            return ServiceResult<KonsultasiDraftModel?>.Fail(ServiceMessages.Unexpected);
        }
    }

    public async Task<ServiceResult<List<KonsultasiDraftModel>>> GetKonsultasiDraftsAsync(int mahasiswaId)
    {
        try
        {
            var drafts = await _localDatabase.GetKonsultasiDraftsAsync(mahasiswaId);
            var models = new List<KonsultasiDraftModel>(drafts.Count);
            foreach (var draft in drafts)
            {
                models.Add(await MapDraftAsync(mahasiswaId, draft));
            }

            return ServiceResult<List<KonsultasiDraftModel>>.Ok(models);
        }
        catch (Exception)
        {
            return ServiceResult<List<KonsultasiDraftModel>>.Fail(ServiceMessages.Unexpected);
        }
    }

    public async Task<ServiceResult> SaveKonsultasiDraftAsync(int mahasiswaId, int jadwalKonsultasiId, string topik, string deskripsi)
    {
        try
        {
            await _localDatabase.SaveKonsultasiDraftAsync(mahasiswaId, jadwalKonsultasiId, topik, deskripsi, DateTimeOffset.UtcNow);
            return ServiceResult.Ok("Draft tersimpan di perangkat.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail(ServiceMessages.Unexpected);
        }
    }

    public async Task<ServiceResult> DeleteKonsultasiDraftAsync(int mahasiswaId, int jadwalKonsultasiId)
    {
        try
        {
            await _localDatabase.DeleteKonsultasiDraftAsync(mahasiswaId, jadwalKonsultasiId);
            return ServiceResult.Ok("Draft dihapus.");
        }
        catch (Exception)
        {
            return ServiceResult.Fail(ServiceMessages.Unexpected);
        }
    }

    public async Task<ServiceResult<bool>> QueueCheckInAsync(int mahasiswaId, int konsultasiId, CheckInRequest request)
    {
        try
        {
            var queued = await _localDatabase.QueueCheckInAsync(mahasiswaId, konsultasiId, request, DateTimeOffset.UtcNow);
            return ServiceResult<bool>.Ok(queued);
        }
        catch (Exception)
        {
            return ServiceResult<bool>.Fail(ServiceMessages.Unexpected);
        }
    }

    public async Task<ServiceResult<bool>> HasQueuedCheckInAsync(int mahasiswaId, int konsultasiId)
    {
        try
        {
            return ServiceResult<bool>.Ok(await _localDatabase.HasQueuedCheckInAsync(mahasiswaId, konsultasiId));
        }
        catch (Exception)
        {
            return ServiceResult<bool>.Fail(ServiceMessages.Unexpected);
        }
    }

    private async Task<KonsultasiDraftModel> MapDraftAsync(int mahasiswaId, ConsultationDraftRecord draft)
    {
        JadwalModel? jadwal = null;
        var snapshot = await _localDatabase.GetJadwalSnapshotAsync(MahasiswaOwnerType, OwnerId(mahasiswaId));
        if (snapshot is not null)
        {
            try
            {
                jadwal = (JsonSerializer.Deserialize<List<JadwalModel>>(snapshot.PayloadJson, _jsonOptions) ?? [])
                    .FirstOrDefault(item => item.JadwalKonsultasiId == draft.JadwalKonsultasiId);
            }
            catch (JsonException)
            {
                // The draft remains available even if its cached schedule cannot be read.
            }
        }

        return new KonsultasiDraftModel
        {
            JadwalKonsultasiId = draft.JadwalKonsultasiId,
            Topik = draft.Topik,
            Deskripsi = draft.Deskripsi,
            UpdatedAtUtc = draft.UpdatedAtUtc,
            Jadwal = jadwal,
        };
    }

    private Task<OfflineDataResult<List<JadwalModel>>> GetJadwalListAsync(
        string ownerType,
        int ownerId,
        Func<Task<ServiceResult<List<JadwalModel>>>> fetchAsync) =>
        ResolveListAsync(
            ownerType,
            ownerId,
            fetchAsync,
            data => _localDatabase.SaveJadwalSnapshotAsync(ownerType, OwnerId(ownerId), data, DateTimeOffset.UtcNow),
            () => _localDatabase.GetJadwalSnapshotAsync(ownerType, OwnerId(ownerId)));

    private Task<OfflineDataResult<List<KonsultasiModel>>> GetKonsultasiListAsync(
        string ownerType,
        int ownerId,
        Func<Task<ServiceResult<List<KonsultasiModel>>>> fetchAsync) =>
        ResolveListAsync(
            ownerType,
            ownerId,
            fetchAsync,
            data => _localDatabase.SaveKonsultasiSnapshotAsync(ownerType, OwnerId(ownerId), data, DateTimeOffset.UtcNow),
            () => _localDatabase.GetKonsultasiSnapshotAsync(ownerType, OwnerId(ownerId)));

    private async Task<OfflineDataResult<List<T>>> ResolveListAsync<T>(
        string ownerType,
        int ownerId,
        Func<Task<ServiceResult<List<T>>>> fetchAsync,
        Func<List<T>, Task> saveAsync,
        Func<Task<OfflineCacheSnapshot?>> readAsync)
    {
        var response = await fetchAsync();
        return await ResolveAsync(response, saveAsync, readAsync);
    }

    private async Task<OfflineDataResult<T>> ResolveAsync<T>(
        ServiceResult<T> response,
        Func<T, Task> saveAsync,
        Func<Task<OfflineCacheSnapshot?>> readAsync)
    {
        if (response.Success && response.Data is not null)
        {
            var cachedAt = DateTimeOffset.UtcNow;
            try
            {
                await saveAsync(response.Data);
                _localDatabase.SetLastSyncUtc(cachedAt);
            }
            catch (Exception)
            {
                // The live server response remains usable if local storage is unavailable.
            }

            return Live(response.Data);
        }

        if (!ShouldUseCache(response.StatusCode))
        {
            return Failure<T>(response.Message, response.StatusCode);
        }

        var cache = await TryReadCacheAsync(readAsync);
        if (cache is null)
        {
            return CacheUnavailable<T>();
        }

        try
        {
            var data = JsonSerializer.Deserialize<T>(cache.PayloadJson, _jsonOptions);
            return data is null ? CacheUnavailable<T>() : Cached(data, cache.CachedAtUtc);
        }
        catch (JsonException)
        {
            return CacheUnavailable<T>();
        }
    }

    private async Task<OfflineCacheSnapshot?> TryReadCacheAsync(Func<Task<OfflineCacheSnapshot?>> readAsync)
    {
        try
        {
            return await readAsync();
        }
        catch (Exception)
        {
            return null;
        }
    }

    private bool ShouldUseCache(int? statusCode) => statusCode >= 500 || (!statusCode.HasValue && !_connectivityService.IsOnline);

    private static string OwnerId(int id) => id.ToString(CultureInfo.InvariantCulture);

    private static OfflineDataResult<T> Live<T>(T data) => new() { Success = true, Data = data };

    private static OfflineDataResult<T> Cached<T>(T data, DateTimeOffset cachedAtUtc) => new()
    {
        Success = true,
        Data = data,
        IsFromCache = true,
        CachedAtUtc = cachedAtUtc,
    };

    private static OfflineDataResult<T> CacheUnavailable<T>() => new()
    {
        CacheUnavailable = true,
        Message = CacheUnavailableMessage,
    };

    private static OfflineDataResult<T> Failure<T>(string message, int? statusCode) => new()
    {
        Message = message,
        StatusCode = statusCode,
    };
}
