using AcademicApi.DTOs;

namespace AcademicApi.Services;

public interface IKonsultasiService
{
    Task<KonsultasiServiceResult<KonsultasiDto>> GetByIdAsync(int id);
    Task<KonsultasiServiceResult<List<KonsultasiDto>>> GetByMahasiswaAsync(int mahasiswaId);
    Task<KonsultasiServiceResult<List<KonsultasiDto>>> GetByDosenAsync(int dosenId);
    Task<KonsultasiServiceResult<KonsultasiDto>> CreateAsync(KonsultasiCreateDto dto);
    Task<KonsultasiServiceResult<bool>> UpdateAsync(int id, KonsultasiUpdateDto dto);
    Task<KonsultasiServiceResult<KonsultasiDto>> SetujuiAsync(int id, KonsultasiSetujuiDto dto);
    Task<KonsultasiServiceResult<KonsultasiDto>> TolakAsync(int id, KonsultasiTolakDto dto);
    Task<KonsultasiServiceResult<KonsultasiDto>> SelesaikanAsync(int id, KonsultasiSelesaikanDto dto);
    Task<KonsultasiServiceResult<KonsultasiDto>> BatalkanAsync(int id, KonsultasiBatalkanDto dto);
    Task<KonsultasiServiceResult<KonsultasiDto>> CheckInAsync(int id, KonsultasiCheckInDto dto);
}
