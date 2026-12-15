using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services;

public interface IOfflineDataService
{
    Task<OfflineDataResult<List<JadwalModel>>> GetAvailableJadwalForMahasiswaAsync(int mahasiswaId);

    Task<OfflineDataResult<List<KonsultasiModel>>> GetKonsultasiMahasiswaAsync(int mahasiswaId);

    Task<OfflineDataResult<KonsultasiModel>> GetKonsultasiDetailMahasiswaAsync(int mahasiswaId, int konsultasiId);

    Task<OfflineDataResult<List<JadwalModel>>> GetJadwalDosenAsync(int dosenId);

    Task<OfflineDataResult<List<KonsultasiModel>>> GetKonsultasiDosenAsync(int dosenId);
}
