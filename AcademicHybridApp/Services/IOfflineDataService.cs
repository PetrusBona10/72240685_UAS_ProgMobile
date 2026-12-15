using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services;

public interface IOfflineDataService
{
    Task<OfflineDataResult<List<JadwalModel>>> GetAvailableJadwalForMahasiswaAsync(int mahasiswaId);

    Task<OfflineDataResult<List<KonsultasiModel>>> GetKonsultasiMahasiswaAsync(int mahasiswaId);

    Task<OfflineDataResult<KonsultasiModel>> GetKonsultasiDetailMahasiswaAsync(int mahasiswaId, int konsultasiId);

    Task<OfflineDataResult<List<JadwalModel>>> GetJadwalDosenAsync(int dosenId);

    Task<OfflineDataResult<List<KonsultasiModel>>> GetKonsultasiDosenAsync(int dosenId);

    Task<ServiceResult<KonsultasiDraftModel?>> GetKonsultasiDraftAsync(int mahasiswaId, int jadwalKonsultasiId);

    Task<ServiceResult<List<KonsultasiDraftModel>>> GetKonsultasiDraftsAsync(int mahasiswaId);

    Task<ServiceResult> SaveKonsultasiDraftAsync(int mahasiswaId, int jadwalKonsultasiId, string topik, string deskripsi);

    Task<ServiceResult> DeleteKonsultasiDraftAsync(int mahasiswaId, int jadwalKonsultasiId);

    Task<ServiceResult<bool>> QueueCheckInAsync(int mahasiswaId, int konsultasiId, CheckInRequest request);

    Task<ServiceResult<bool>> HasQueuedCheckInAsync(int mahasiswaId, int konsultasiId);
}
