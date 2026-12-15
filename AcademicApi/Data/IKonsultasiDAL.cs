using AcademicApi.DTOs;
using AcademicApi.Models;

namespace AcademicApi.Data;

public interface IKonsultasiDAL
{
    Task<KonsultasiDto?> GetByIdAsync(int id);
    Task<List<KonsultasiDto>> GetByMahasiswaAsync(int mahasiswaId);
    Task<List<KonsultasiDto>> GetByDosenAsync(int dosenId);
    Task<Mahasiswa?> GetMahasiswaAsync(int mahasiswaId);
    Task<JadwalKonsultasi?> GetJadwalAsync(int jadwalId);
    Task<bool> MahasiswaExistsAsync(int mahasiswaId);
    Task<bool> DosenExistsAsync(int dosenId);
    Task<bool> HasStudentRequestedScheduleAsync(int mahasiswaId, int jadwalId);
    Task<bool> HasActiveOtherConsultationAsync(int mahasiswaId, int jadwalId);
    Task<Konsultasi> AddWithScheduleReservationAsync(Konsultasi konsultasi, JadwalKonsultasi jadwal);
    Task UpdateAsync(Konsultasi konsultasi);
    Task<int> RecordCheckInIfAvailableAsync(int id, DateTime waktuCheckIn, double latitude, double longitude, double? akurasiLokasi);
    Task<Konsultasi?> GetEntityByIdAsync(int id);
    Task<Konsultasi?> GetEntityWithJadwalByIdAsync(int id);
    Task UpdateStatusWithJadwalAsync(Konsultasi konsultasi, JadwalKonsultasi jadwal);
}
