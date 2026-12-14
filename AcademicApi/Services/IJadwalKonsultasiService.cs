using AcademicApi.DTOs;

namespace AcademicApi.Services;

public interface IJadwalKonsultasiService
{
    Task<JadwalKonsultasiResult<List<JadwalKonsultasiDto>>> GetAllAsync();
    Task<JadwalKonsultasiResult<JadwalKonsultasiDto>> GetByIdAsync(int id);
    Task<JadwalKonsultasiResult<List<JadwalKonsultasiDto>>> GetByDosenAsync(int dosenId);
    Task<JadwalKonsultasiResult<List<JadwalKonsultasiDto>>> GetAvailableByDosenAsync(int dosenId);
    Task<JadwalKonsultasiResult<JadwalKonsultasiDto>> CreateAsync(JadwalKonsultasiCreateDto dto);
    Task<JadwalKonsultasiResult<bool>> UpdateAsync(int id, JadwalKonsultasiUpdateDto dto);
    Task<JadwalKonsultasiResult<bool>> DeleteAsync(int id);
}
