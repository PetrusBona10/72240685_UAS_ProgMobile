using AcademicApi.Constants;
using AcademicApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AcademicApi.Data;

public class JadwalKonsultasiDAL : IJadwalKonsultasiDAL
{
    private readonly AcademicDbContext _context;

    public JadwalKonsultasiDAL(AcademicDbContext context)
    {
        _context = context;
    }

    public Task<List<JadwalKonsultasi>> GetAllAsync()
    {
        return Ordered(_context.JadwalKonsultasi)
            .Include(j => j.Dosen)
            .Include(j => j.Konsultasi)
            .ToListAsync();
    }

    public Task<JadwalKonsultasi?> GetByIdAsync(int id)
    {
        return _context.JadwalKonsultasi
            .Include(j => j.Dosen)
            .Include(j => j.Konsultasi)
            .FirstOrDefaultAsync(j => j.JadwalKonsultasiId == id);
    }

    public Task<List<JadwalKonsultasi>> GetByDosenAsync(int dosenId)
    {
        return Ordered(_context.JadwalKonsultasi.Where(j => j.DosenId == dosenId))
            .Include(j => j.Dosen)
            .Include(j => j.Konsultasi)
            .ToListAsync();
    }

    public Task<List<JadwalKonsultasi>> GetAvailableByDosenAsync(
        int dosenId,
        DateOnly tanggal,
        TimeOnly waktu)
    {
        var query = _context.JadwalKonsultasi.Where(j =>
            j.DosenId == dosenId
            && j.StatusJadwal == StatusJadwal.Tersedia
            && (j.Tanggal > tanggal || (j.Tanggal == tanggal && j.JamMulai >= waktu)));

        return Ordered(query)
            .Include(j => j.Dosen)
            .Include(j => j.Konsultasi)
            .ToListAsync();
    }

    public Task<bool> DosenExistsAsync(int dosenId)
    {
        return _context.Dosen.AnyAsync(d => d.DosenId == dosenId);
    }

    public Task<bool> HasActiveKonsultasiAsync(int jadwalId)
    {
        return _context.Konsultasi.AnyAsync(k =>
            k.JadwalKonsultasiId == jadwalId
            && (k.StatusKonsultasi == StatusKonsultasi.Diajukan
                || k.StatusKonsultasi == StatusKonsultasi.Disetujui
                || k.StatusKonsultasi == StatusKonsultasi.Selesai));
    }

    public Task<bool> HasAnyKonsultasiAsync(int jadwalId)
    {
        return _context.Konsultasi.AnyAsync(k => k.JadwalKonsultasiId == jadwalId);
    }

    public async Task<JadwalKonsultasi> AddAsync(JadwalKonsultasi jadwal)
    {
        _context.JadwalKonsultasi.Add(jadwal);
        await _context.SaveChangesAsync();
        return jadwal;
    }

    public async Task UpdateAsync(JadwalKonsultasi jadwal)
    {
        _context.JadwalKonsultasi.Update(jadwal);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(JadwalKonsultasi jadwal)
    {
        _context.JadwalKonsultasi.Remove(jadwal);
        await _context.SaveChangesAsync();
    }

    private static IOrderedQueryable<JadwalKonsultasi> Ordered(IQueryable<JadwalKonsultasi> query)
    {
        return query.OrderBy(j => j.Tanggal).ThenBy(j => j.JamMulai);
    }
}
