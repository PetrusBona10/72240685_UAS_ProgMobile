using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services;

public interface IKonsultasiService
{
    Task<ServiceResult<KonsultasiModel>> GetByIdAsync(int id);
    Task<ServiceResult<List<KonsultasiModel>>> GetByMahasiswaAsync(int mahasiswaId);
    Task<ServiceResult<List<KonsultasiModel>>> GetByDosenAsync(int dosenId);
    Task<ServiceResult<KonsultasiModel>> CreateAsync(PengajuanKonsultasiFormModel form);
    Task<ServiceResult> UpdateAsync(int id, PengajuanKonsultasiFormModel form);
    Task<ServiceResult<KonsultasiModel>> SetujuiAsync(int id, int dosenId);
    Task<ServiceResult<KonsultasiModel>> TolakAsync(int id, TolakKonsultasiFormModel form);
    Task<ServiceResult<KonsultasiModel>> SelesaikanAsync(int id, SelesaikanKonsultasiFormModel form);
    Task<ServiceResult<KonsultasiModel>> BatalkanAsync(int id, int mahasiswaId);
    Task<ServiceResult<KonsultasiModel>> CheckInAsync(int id, CheckInRequest request);
}
