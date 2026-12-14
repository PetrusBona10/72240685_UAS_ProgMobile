using AcademicApi.DTOs;

namespace AcademicApi.Services;

public interface IKonsultasiService
{
    Task<KonsultasiServiceResult<KonsultasiDto>> GetByIdAsync(int id);
    Task<KonsultasiServiceResult<List<KonsultasiDto>>> GetByMahasiswaAsync(int mahasiswaId);
    Task<KonsultasiServiceResult<List<KonsultasiDto>>> GetByDosenAsync(int dosenId);
    Task<KonsultasiServiceResult<KonsultasiDto>> CreateAsync(KonsultasiCreateDto dto);
    Task<KonsultasiServiceResult<bool>> UpdateAsync(int id, KonsultasiUpdateDto dto);
}
