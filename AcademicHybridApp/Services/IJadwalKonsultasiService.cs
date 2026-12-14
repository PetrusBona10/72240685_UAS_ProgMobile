using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services;

public interface IJadwalKonsultasiService
{
    Task<ServiceResult<List<JadwalModel>>> GetAllAsync();
    Task<ServiceResult<JadwalModel>> GetByIdAsync(int id);
    Task<ServiceResult<List<JadwalModel>>> GetByDosenAsync(int dosenId);
    Task<ServiceResult<List<JadwalModel>>> GetAvailableByDosenAsync(int dosenId);
    Task<ServiceResult<JadwalModel>> CreateAsync(JadwalFormModel form);
    Task<ServiceResult> UpdateAsync(int id, JadwalFormModel form, string statusJadwal = "Tersedia");
    Task<ServiceResult> DeleteAsync(int id);
}
