using AcademicApi.Constants;
using AcademicApi.DTOs;
using AcademicApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AcademicApi.Data;

public class KonsultasiDAL : IKonsultasiDAL
{
    private readonly AcademicDbContext _context;

    public KonsultasiDAL(AcademicDbContext context)
    {
        _context = context;
    }

    public Task<KonsultasiDto?> GetByIdAsync(int id)
    {
        return Project(_context.Konsultasi)
            .FirstOrDefaultAsync(k => k.KonsultasiId == id);
    }

    public Task<List<KonsultasiDto>> GetByMahasiswaAsync(int mahasiswaId)
    {
        return Project(_context.Konsultasi.Where(k => k.MahasiswaId == mahasiswaId))
            .OrderByDescending(k => k.TanggalPengajuan)
            .ThenByDescending(k => k.KonsultasiId)
            .ToListAsync();
    }

    public Task<List<KonsultasiDto>> GetByDosenAsync(int dosenId)
    {
        return Project(_context.Konsultasi.Where(k => k.Mahasiswa.DosenId == dosenId))
            .OrderByDescending(k => k.TanggalPengajuan)
            .ThenByDescending(k => k.KonsultasiId)
            .ToListAsync();
    }

    public Task<Mahasiswa?> GetMahasiswaAsync(int mahasiswaId)
    {
        return _context.Mahasiswa.FirstOrDefaultAsync(m => m.MahasiswaId == mahasiswaId);
    }

    public Task<JadwalKonsultasi?> GetJadwalAsync(int jadwalId)
    {
        return _context.JadwalKonsultasi.FirstOrDefaultAsync(j => j.JadwalKonsultasiId == jadwalId);
    }

    public Task<bool> MahasiswaExistsAsync(int mahasiswaId)
    {
        return _context.Mahasiswa.AnyAsync(m => m.MahasiswaId == mahasiswaId);
    }

    public Task<bool> DosenExistsAsync(int dosenId)
    {
        return _context.Dosen.AnyAsync(d => d.DosenId == dosenId);
    }

    public Task<bool> HasStudentRequestedScheduleAsync(int mahasiswaId, int jadwalId)
    {
        return _context.Konsultasi.AnyAsync(k =>
            k.MahasiswaId == mahasiswaId && k.JadwalKonsultasiId == jadwalId);
    }

    public Task<bool> HasActiveOtherConsultationAsync(int mahasiswaId, int jadwalId)
    {
        return _context.Konsultasi.AnyAsync(k =>
            k.JadwalKonsultasiId == jadwalId
            && k.MahasiswaId != mahasiswaId
            && (k.StatusKonsultasi == StatusKonsultasi.Diajukan
                || k.StatusKonsultasi == StatusKonsultasi.Disetujui
                || k.StatusKonsultasi == StatusKonsultasi.Selesai));
    }

    public async Task<Konsultasi> AddWithScheduleReservationAsync(
        Konsultasi konsultasi,
        JadwalKonsultasi jadwal)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        jadwal.StatusJadwal = StatusJadwal.Dipesan;
        _context.Konsultasi.Add(konsultasi);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return konsultasi;
    }

    public async Task UpdateAsync(Konsultasi konsultasi)
    {
        await _context.SaveChangesAsync();
    }

    public Task<int> RecordCheckInIfAvailableAsync(
        int id,
        DateTime waktuCheckIn,
        double latitude,
        double longitude,
        double? akurasiLokasi)
    {
        return _context.Konsultasi
            .Where(k => k.KonsultasiId == id
                && k.StatusKonsultasi == StatusKonsultasi.Disetujui
                && k.WaktuCheckIn == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(k => k.WaktuCheckIn, (DateTime?)waktuCheckIn)
                .SetProperty(k => k.LatitudeCheckIn, (double?)latitude)
                .SetProperty(k => k.LongitudeCheckIn, (double?)longitude)
                .SetProperty(k => k.AkurasiLokasi, akurasiLokasi));
    }

    public Task<Konsultasi?> GetEntityByIdAsync(int id)
    {
        return _context.Konsultasi.FirstOrDefaultAsync(k => k.KonsultasiId == id);
    }

    public Task<Konsultasi?> GetEntityWithJadwalByIdAsync(int id)
    {
        return _context.Konsultasi
            .Include(k => k.JadwalKonsultasi)
            .Include(k => k.Mahasiswa)
            .FirstOrDefaultAsync(k => k.KonsultasiId == id);
    }

    public async Task UpdateStatusWithJadwalAsync(Konsultasi konsultasi, JadwalKonsultasi jadwal)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        _context.Entry(konsultasi).State = EntityState.Modified;
        _context.Entry(jadwal).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static IQueryable<KonsultasiDto> Project(IQueryable<Konsultasi> query)
    {
        return query.Select(k => new KonsultasiDto
        {
            KonsultasiId = k.KonsultasiId,
            JadwalKonsultasiId = k.JadwalKonsultasiId,
            MahasiswaId = k.MahasiswaId,
            Topik = k.Topik,
            Deskripsi = k.Deskripsi,
            TanggalPengajuan = k.TanggalPengajuan,
            StatusKonsultasi = k.StatusKonsultasi,
            AlasanPenolakan = k.AlasanPenolakan,
            CatatanDosen = k.CatatanDosen,
            WaktuCheckIn = k.WaktuCheckIn,
            LatitudeCheckIn = k.LatitudeCheckIn,
            LongitudeCheckIn = k.LongitudeCheckIn,
            AkurasiLokasi = k.AkurasiLokasi,
            Tanggal = k.JadwalKonsultasi.Tanggal,
            JamMulai = k.JadwalKonsultasi.JamMulai,
            JamSelesai = k.JadwalKonsultasi.JamSelesai,
            Metode = k.JadwalKonsultasi.Metode,
            Lokasi = k.JadwalKonsultasi.Lokasi,
            DosenId = k.JadwalKonsultasi.DosenId,
            NamaDosen = k.JadwalKonsultasi.Dosen.NamaDosen,
            Nim = k.Mahasiswa.Nim,
            NamaMahasiswa = k.Mahasiswa.NamaMahasiswa,
            Angkatan = k.Mahasiswa.Angkatan,
        });
    }
}
