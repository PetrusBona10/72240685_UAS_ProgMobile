using AcademicApi.Constants;
using AcademicApi.Data;
using AcademicApi.DTOs;
using AcademicApi.Models;
using Microsoft.AspNetCore.Http;

namespace AcademicApi.Services;

public class JadwalKonsultasiService : IJadwalKonsultasiService
{
    private readonly IJadwalKonsultasiDAL _jadwalDal;

    public JadwalKonsultasiService(IJadwalKonsultasiDAL jadwalDal)
    {
        _jadwalDal = jadwalDal;
    }

    public async Task<JadwalKonsultasiResult<List<JadwalKonsultasiDto>>> GetAllAsync()
    {
        var jadwal = await _jadwalDal.GetAllAsync();
        return JadwalKonsultasiResult<List<JadwalKonsultasiDto>>.Ok(jadwal.Select(ToDto).ToList());
    }

    public async Task<JadwalKonsultasiResult<JadwalKonsultasiDto>> GetByIdAsync(int id)
    {
        var jadwal = await _jadwalDal.GetByIdAsync(id);
        return jadwal is null
            ? JadwalKonsultasiResult<JadwalKonsultasiDto>.Fail(StatusCodes.Status404NotFound, "Jadwal konsultasi tidak ditemukan.")
            : JadwalKonsultasiResult<JadwalKonsultasiDto>.Ok(ToDto(jadwal));
    }

    public async Task<JadwalKonsultasiResult<List<JadwalKonsultasiDto>>> GetByDosenAsync(int dosenId)
    {
        if (!await _jadwalDal.DosenExistsAsync(dosenId))
        {
            return JadwalKonsultasiResult<List<JadwalKonsultasiDto>>.Fail(StatusCodes.Status404NotFound, "Dosen tidak ditemukan.");
        }

        var jadwal = await _jadwalDal.GetByDosenAsync(dosenId);
        return JadwalKonsultasiResult<List<JadwalKonsultasiDto>>.Ok(jadwal.Select(ToDto).ToList());
    }

    public async Task<JadwalKonsultasiResult<List<JadwalKonsultasiDto>>> GetAvailableByDosenAsync(int dosenId)
    {
        if (!await _jadwalDal.DosenExistsAsync(dosenId))
        {
            return JadwalKonsultasiResult<List<JadwalKonsultasiDto>>.Fail(StatusCodes.Status404NotFound, "Dosen tidak ditemukan.");
        }

        var now = AppTime.Now;
        var jadwal = await _jadwalDal.GetAvailableByDosenAsync(
            dosenId,
            DateOnly.FromDateTime(now),
            TimeOnly.FromDateTime(now));

        return JadwalKonsultasiResult<List<JadwalKonsultasiDto>>.Ok(jadwal.Select(ToDto).ToList());
    }

    public async Task<JadwalKonsultasiResult<JadwalKonsultasiDto>> CreateAsync(JadwalKonsultasiCreateDto dto)
    {
        if (!await _jadwalDal.DosenExistsAsync(dto.DosenId))
        {
            return JadwalKonsultasiResult<JadwalKonsultasiDto>.Fail(StatusCodes.Status404NotFound, "Dosen tidak ditemukan.");
        }

        var validationError = ValidatePeriod(dto.Tanggal, dto.JamMulai, dto.JamSelesai);
        if (validationError is not null)
        {
            return JadwalKonsultasiResult<JadwalKonsultasiDto>.Fail(StatusCodes.Status400BadRequest, validationError);
        }

        if (!IsMetodeValid(dto.Metode))
        {
            return JadwalKonsultasiResult<JadwalKonsultasiDto>.Fail(StatusCodes.Status400BadRequest, "Metode hanya boleh TatapMuka atau Online.");
        }

        var jadwal = await _jadwalDal.AddAsync(new JadwalKonsultasi
        {
            DosenId = dto.DosenId,
            Tanggal = dto.Tanggal,
            JamMulai = dto.JamMulai,
            JamSelesai = dto.JamSelesai,
            Metode = dto.Metode.Trim(),
            Lokasi = dto.Lokasi.Trim(),
            Keterangan = dto.Keterangan?.Trim(),
            StatusJadwal = StatusJadwal.Tersedia,
        });

        var created = await _jadwalDal.GetByIdAsync(jadwal.JadwalKonsultasiId);
        return JadwalKonsultasiResult<JadwalKonsultasiDto>.Ok(ToDto(created!), StatusCodes.Status201Created);
    }

    public async Task<JadwalKonsultasiResult<bool>> UpdateAsync(int id, JadwalKonsultasiUpdateDto dto)
    {
        var jadwal = await _jadwalDal.GetByIdAsync(id);
        if (jadwal is null)
        {
            return JadwalKonsultasiResult<bool>.Fail(StatusCodes.Status404NotFound, "Jadwal konsultasi tidak ditemukan.");
        }

        if (await _jadwalDal.HasActiveKonsultasiAsync(id))
        {
            return JadwalKonsultasiResult<bool>.Fail(StatusCodes.Status409Conflict, "Jadwal tidak dapat diubah karena sudah dipilih mahasiswa untuk konsultasi aktif.");
        }

        var validationError = ValidatePeriod(dto.Tanggal, dto.JamMulai, dto.JamSelesai);
        if (validationError is not null)
        {
            return JadwalKonsultasiResult<bool>.Fail(StatusCodes.Status400BadRequest, validationError);
        }

        if (!IsMetodeValid(dto.Metode))
        {
            return JadwalKonsultasiResult<bool>.Fail(StatusCodes.Status400BadRequest, "Metode hanya boleh TatapMuka atau Online.");
        }

        if (dto.StatusJadwal != StatusJadwal.Tersedia && dto.StatusJadwal != StatusJadwal.Dibatalkan)
        {
            return JadwalKonsultasiResult<bool>.Fail(StatusCodes.Status400BadRequest, "Status jadwal hanya boleh Tersedia atau Dibatalkan.");
        }

        jadwal.Tanggal = dto.Tanggal;
        jadwal.JamMulai = dto.JamMulai;
        jadwal.JamSelesai = dto.JamSelesai;
        jadwal.Metode = dto.Metode.Trim();
        jadwal.Lokasi = dto.Lokasi.Trim();
        jadwal.Keterangan = dto.Keterangan?.Trim();
        jadwal.StatusJadwal = dto.StatusJadwal;
        await _jadwalDal.UpdateAsync(jadwal);

        return JadwalKonsultasiResult<bool>.Ok(true, StatusCodes.Status204NoContent);
    }

    public async Task<JadwalKonsultasiResult<bool>> DeleteAsync(int id)
    {
        var jadwal = await _jadwalDal.GetByIdAsync(id);
        if (jadwal is null)
        {
            return JadwalKonsultasiResult<bool>.Fail(StatusCodes.Status404NotFound, "Jadwal konsultasi tidak ditemukan.");
        }

        if (await _jadwalDal.HasAnyKonsultasiAsync(id))
        {
            return JadwalKonsultasiResult<bool>.Fail(StatusCodes.Status409Conflict, "Jadwal tidak dapat dihapus karena sudah memiliki konsultasi.");
        }

        await _jadwalDal.DeleteAsync(jadwal);
        return JadwalKonsultasiResult<bool>.Ok(true, StatusCodes.Status204NoContent);
    }

    private static string? ValidatePeriod(DateOnly tanggal, TimeOnly jamMulai, TimeOnly jamSelesai)
    {
        if (tanggal == DateOnly.MinValue)
        {
            return "Tanggal konsultasi wajib diisi.";
        }

        if (jamSelesai <= jamMulai)
        {
            return "Jam selesai harus setelah jam mulai.";
        }

        var now = AppTime.Now;
        var today = DateOnly.FromDateTime(now);
        var currentTime = TimeOnly.FromDateTime(now);
        if (tanggal < today || (tanggal == today && jamMulai < currentTime))
        {
            return "Tanggal dan jam mulai konsultasi tidak boleh sudah lewat menurut waktu WIB.";
        }

        return null;
    }

    private static bool IsMetodeValid(string metode)
    {
        return metode == MetodeKonsultasi.TatapMuka || metode == MetodeKonsultasi.Online;
    }

    private static JadwalKonsultasiDto ToDto(JadwalKonsultasi jadwal)
    {
        var konsultasiTerpilih = jadwal.Konsultasi
            .Where(item => item.StatusKonsultasi == StatusKonsultasi.Diajukan
                || item.StatusKonsultasi == StatusKonsultasi.Disetujui
                || item.StatusKonsultasi == StatusKonsultasi.Selesai)
            .OrderByDescending(item => item.TanggalPengajuan)
            .ThenByDescending(item => item.KonsultasiId)
            .FirstOrDefault()
            ?? jadwal.Konsultasi
                .OrderByDescending(item => item.TanggalPengajuan)
                .ThenByDescending(item => item.KonsultasiId)
                .FirstOrDefault();

        var statusKonsultasi = konsultasiTerpilih?.StatusKonsultasi;
        var sudahDipilih = statusKonsultasi == StatusKonsultasi.Diajukan
            || statusKonsultasi == StatusKonsultasi.Disetujui
            || statusKonsultasi == StatusKonsultasi.Selesai;

        return new JadwalKonsultasiDto
        {
            JadwalKonsultasiId = jadwal.JadwalKonsultasiId,
            DosenId = jadwal.DosenId,
            Tanggal = jadwal.Tanggal,
            JamMulai = jadwal.JamMulai,
            JamSelesai = jadwal.JamSelesai,
            Metode = jadwal.Metode,
            Lokasi = jadwal.Lokasi,
            Keterangan = jadwal.Keterangan,
            StatusJadwal = jadwal.StatusJadwal,
            NamaDosen = jadwal.Dosen.NamaDosen,
            SudahDipilih = sudahDipilih,
        };
    }
}
