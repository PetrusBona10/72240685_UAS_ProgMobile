using AcademicApi.Models;

namespace AcademicApi.Data;

public interface IJadwalKonsultasiDAL
{
    Task<List<JadwalKonsultasi>> GetAllAsync();
    Task<JadwalKonsultasi?> GetByIdAsync(int id);
    Task<List<JadwalKonsultasi>> GetByDosenAsync(int dosenId);
    Task<List<JadwalKonsultasi>> GetAvailableByDosenAsync(int dosenId, DateOnly tanggal, TimeOnly waktu);
    Task<bool> DosenExistsAsync(int dosenId);
    Task<bool> HasActiveKonsultasiAsync(int jadwalId);
    Task<bool> HasAnyKonsultasiAsync(int jadwalId);
    Task<JadwalKonsultasi> AddAsync(JadwalKonsultasi jadwal);
    Task UpdateAsync(JadwalKonsultasi jadwal);
    Task DeleteAsync(JadwalKonsultasi jadwal);
}
