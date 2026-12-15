using AcademicApi.Constants;
using AcademicApi.Data;
using AcademicApi.DTOs;
using AcademicApi.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;

namespace AcademicApi.Services;

public class KonsultasiService : IKonsultasiService
{
    private const string DuplicateStudentMessage = "Mahasiswa sudah pernah mengajukan konsultasi pada jadwal ini.";
    private const string ScheduleTakenMessage = "Jadwal sudah dipilih mahasiswa lain.";

    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> AllowedTransitions =
        new Dictionary<string, IReadOnlySet<string>>
        {
            [StatusKonsultasi.Diajukan] = new HashSet<string>
            {
                StatusKonsultasi.Disetujui,
                StatusKonsultasi.Ditolak,
                StatusKonsultasi.Dibatalkan,
            },
            [StatusKonsultasi.Disetujui] = new HashSet<string>
            {
                StatusKonsultasi.Selesai,
                StatusKonsultasi.Dibatalkan,
            },
        };

    private readonly IKonsultasiDAL _konsultasiDal;
    private readonly int _checkInMinutesBefore;
    private readonly int _checkInMinutesAfter;

    public KonsultasiService(IKonsultasiDAL konsultasiDal, IConfiguration configuration)
    {
        _konsultasiDal = konsultasiDal;
        _checkInMinutesBefore = configuration.GetValue<int>("CheckIn:MinutesBefore", 30);
        _checkInMinutesAfter = configuration.GetValue<int>("CheckIn:MinutesAfter", 60);
    }

    public async Task<KonsultasiServiceResult<KonsultasiDto>> GetByIdAsync(int id)
    {
        var konsultasi = await _konsultasiDal.GetByIdAsync(id);
        return konsultasi is null
            ? KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status404NotFound, "Konsultasi tidak ditemukan.")
            : KonsultasiServiceResult<KonsultasiDto>.Ok(konsultasi);
    }

    public async Task<KonsultasiServiceResult<List<KonsultasiDto>>> GetByMahasiswaAsync(int mahasiswaId)
    {
        if (!await _konsultasiDal.MahasiswaExistsAsync(mahasiswaId))
        {
            return KonsultasiServiceResult<List<KonsultasiDto>>.Fail(StatusCodes.Status404NotFound, "Mahasiswa tidak ditemukan.");
        }

        var konsultasi = await _konsultasiDal.GetByMahasiswaAsync(mahasiswaId);
        return KonsultasiServiceResult<List<KonsultasiDto>>.Ok(konsultasi);
    }

    public async Task<KonsultasiServiceResult<List<KonsultasiDto>>> GetByDosenAsync(int dosenId)
    {
        if (!await _konsultasiDal.DosenExistsAsync(dosenId))
        {
            return KonsultasiServiceResult<List<KonsultasiDto>>.Fail(StatusCodes.Status404NotFound, "Dosen tidak ditemukan.");
        }

        var konsultasi = await _konsultasiDal.GetByDosenAsync(dosenId);
        return KonsultasiServiceResult<List<KonsultasiDto>>.Ok(konsultasi);
    }

    public async Task<KonsultasiServiceResult<KonsultasiDto>> CreateAsync(KonsultasiCreateDto dto)
    {
        var mahasiswa = await _konsultasiDal.GetMahasiswaAsync(dto.MahasiswaId);
        if (mahasiswa is null)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status404NotFound, "Mahasiswa tidak ditemukan.");
        }

        var jadwal = await _konsultasiDal.GetJadwalAsync(dto.JadwalKonsultasiId);
        if (jadwal is null)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status404NotFound, "Jadwal konsultasi tidak ditemukan.");
        }

        if (jadwal.DosenId != mahasiswa.DosenId)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status403Forbidden, "Jadwal konsultasi hanya dapat dipilih dari dosen wali mahasiswa.");
        }

        var now = AppTime.Now;
        var today = DateOnly.FromDateTime(now);
        var currentTime = TimeOnly.FromDateTime(now);
        if (jadwal.Tanggal < today || (jadwal.Tanggal == today && jadwal.JamMulai < currentTime))
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status400BadRequest, "Jadwal konsultasi sudah lewat menurut waktu WIB.");
        }

        if (await _konsultasiDal.HasStudentRequestedScheduleAsync(dto.MahasiswaId, dto.JadwalKonsultasiId))
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status409Conflict, DuplicateStudentMessage);
        }

        if (await _konsultasiDal.HasActiveOtherConsultationAsync(dto.MahasiswaId, dto.JadwalKonsultasiId))
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status409Conflict, ScheduleTakenMessage);
        }

        if (jadwal.StatusJadwal != StatusJadwal.Tersedia)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status409Conflict, "Jadwal konsultasi tidak tersedia.");
        }

        var konsultasi = new Konsultasi
        {
            JadwalKonsultasiId = dto.JadwalKonsultasiId,
            MahasiswaId = dto.MahasiswaId,
            Topik = dto.Topik.Trim(),
            Deskripsi = dto.Deskripsi.Trim(),
            TanggalPengajuan = now,
            StatusKonsultasi = StatusKonsultasi.Diajukan,
        };

        try
        {
            await _konsultasiDal.AddWithScheduleReservationAsync(konsultasi, jadwal);
        }
        catch (DbUpdateException)
        {
            var duplicateStudentRequest = await _konsultasiDal.HasStudentRequestedScheduleAsync(
                dto.MahasiswaId,
                dto.JadwalKonsultasiId);

            var message = duplicateStudentRequest ? DuplicateStudentMessage : ScheduleTakenMessage;
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status409Conflict, message);
        }

        var created = await _konsultasiDal.GetByIdAsync(konsultasi.KonsultasiId);
        return created is null
            ? KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status500InternalServerError, "Konsultasi tidak dapat dibaca setelah disimpan.")
            : KonsultasiServiceResult<KonsultasiDto>.Ok(created, StatusCodes.Status201Created);
    }

    public async Task<KonsultasiServiceResult<bool>> UpdateAsync(int id, KonsultasiUpdateDto dto)
    {
        var konsultasi = await _konsultasiDal.GetEntityByIdAsync(id);
        if (konsultasi is null)
        {
            return KonsultasiServiceResult<bool>.Fail(StatusCodes.Status404NotFound, "Konsultasi tidak ditemukan.");
        }

        if (konsultasi.StatusKonsultasi != StatusKonsultasi.Diajukan)
        {
            return KonsultasiServiceResult<bool>.Fail(StatusCodes.Status409Conflict, "Konsultasi hanya dapat diubah saat berstatus Diajukan.");
        }

        if (dto.MahasiswaId != konsultasi.MahasiswaId)
        {
            return KonsultasiServiceResult<bool>.Fail(StatusCodes.Status400BadRequest, "Mahasiswa pada konsultasi tidak dapat diubah.");
        }

        konsultasi.Topik = dto.Topik.Trim();
        konsultasi.Deskripsi = dto.Deskripsi.Trim();
        await _konsultasiDal.UpdateAsync(konsultasi);
        return KonsultasiServiceResult<bool>.Ok(true, StatusCodes.Status204NoContent);
    }

    public Task<KonsultasiServiceResult<KonsultasiDto>> SetujuiAsync(int id, KonsultasiSetujuiDto dto)
    {
        return TransitionAsync(id, StatusKonsultasi.Disetujui, ActorType.Dosen, dto.DosenId);
    }

    public Task<KonsultasiServiceResult<KonsultasiDto>> TolakAsync(int id, KonsultasiTolakDto dto)
    {
        return TransitionAsync(
            id,
            StatusKonsultasi.Ditolak,
            ActorType.Dosen,
            dto.DosenId,
            alasanPenolakan: dto.AlasanPenolakan);
    }

    public Task<KonsultasiServiceResult<KonsultasiDto>> SelesaikanAsync(int id, KonsultasiSelesaikanDto dto)
    {
        return TransitionAsync(
            id,
            StatusKonsultasi.Selesai,
            ActorType.Dosen,
            dto.DosenId,
            catatanDosen: dto.CatatanDosen);
    }

    public Task<KonsultasiServiceResult<KonsultasiDto>> BatalkanAsync(int id, KonsultasiBatalkanDto dto)
    {
        return TransitionAsync(id, StatusKonsultasi.Dibatalkan, ActorType.Mahasiswa, dto.MahasiswaId);
    }

    public async Task<KonsultasiServiceResult<KonsultasiDto>> CheckInAsync(int id, KonsultasiCheckInDto dto)
    {
        var konsultasi = await _konsultasiDal.GetEntityWithJadwalByIdAsync(id);
        if (konsultasi is null)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status404NotFound, "Konsultasi tidak ditemukan.");
        }

        if (konsultasi.StatusKonsultasi != StatusKonsultasi.Disetujui)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status409Conflict, "Check-in hanya dapat dilakukan pada konsultasi berstatus Disetujui.");
        }

        if (konsultasi.JadwalKonsultasi.Metode != MetodeKonsultasi.TatapMuka)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status409Conflict, "Check-in hanya tersedia untuk konsultasi TatapMuka.");
        }

        if (konsultasi.WaktuCheckIn.HasValue)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status409Conflict, "Check-in sudah dilakukan.");
        }

        if (dto.Latitude is < -90 or > 90)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status400BadRequest, "Latitude harus berada antara -90 sampai 90.");
        }

        if (dto.Longitude is < -180 or > 180)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status400BadRequest, "Longitude harus berada antara -180 sampai 180.");
        }

        if (dto.AkurasiLokasi.HasValue && dto.AkurasiLokasi.Value <= 0)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status400BadRequest, "Akurasi lokasi harus lebih besar dari 0.");
        }

        if (dto.WaktuCheckIn == default)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status400BadRequest, "Waktu check-in wajib diisi.");
        }

        if (dto.WaktuCheckIn > DateTimeOffset.UtcNow.AddMinutes(5))
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status400BadRequest, "Waktu check-in tidak boleh lebih dari 5 menit di masa depan.");
        }

        var waktuCheckInWib = AppTime.ToWib(dto.WaktuCheckIn);
        var tanggalCheckIn = DateOnly.FromDateTime(waktuCheckInWib.DateTime);
        if (tanggalCheckIn != konsultasi.JadwalKonsultasi.Tanggal)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status400BadRequest, "Tanggal check-in harus sama dengan tanggal jadwal menurut WIB.");
        }

        var waktuMulaiJadwal = konsultasi.JadwalKonsultasi.Tanggal
            .ToDateTime(konsultasi.JadwalKonsultasi.JamMulai, DateTimeKind.Unspecified);
        var waktuCheckInLocal = DateTime.SpecifyKind(waktuCheckInWib.DateTime, DateTimeKind.Unspecified);
        if (waktuCheckInLocal < waktuMulaiJadwal.AddMinutes(-_checkInMinutesBefore)
            || waktuCheckInLocal > waktuMulaiJadwal.AddMinutes(_checkInMinutesAfter))
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(
                StatusCodes.Status400BadRequest,
                $"Waktu check-in harus berada antara {_checkInMinutesBefore} menit sebelum dan {_checkInMinutesAfter} menit sesudah jam mulai jadwal.");
        }

        var affectedRows = await _konsultasiDal.RecordCheckInIfAvailableAsync(
            id,
            dto.WaktuCheckIn.UtcDateTime,
            dto.Latitude,
            dto.Longitude,
            dto.AkurasiLokasi);
        if (affectedRows == 0)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(
                StatusCodes.Status409Conflict,
                "Check-in sudah dilakukan.");
        }

        var updated = await _konsultasiDal.GetByIdAsync(id);
        return updated is null
            ? KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status404NotFound, "Konsultasi tidak ditemukan.")
            : KonsultasiServiceResult<KonsultasiDto>.Ok(updated);
    }

    private async Task<KonsultasiServiceResult<KonsultasiDto>> TransitionAsync(
        int id,
        string targetStatus,
        ActorType actorType,
        int actorId,
        string? alasanPenolakan = null,
        string? catatanDosen = null)
    {
        var konsultasi = await _konsultasiDal.GetEntityWithJadwalByIdAsync(id);
        if (konsultasi is null)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status404NotFound, "Konsultasi tidak ditemukan.");
        }

        if (actorType == ActorType.Dosen
            && (konsultasi.JadwalKonsultasi.DosenId != actorId || konsultasi.Mahasiswa.DosenId != actorId))
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status403Forbidden, "Dosen tidak memiliki jadwal konsultasi ini atau bukan dosen wali mahasiswa.");
        }

        if (actorType == ActorType.Mahasiswa && konsultasi.MahasiswaId != actorId)
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status403Forbidden, "Mahasiswa bukan pemilik konsultasi ini.");
        }

        if (!AllowedTransitions.TryGetValue(konsultasi.StatusKonsultasi, out var allowed)
            || !allowed.Contains(targetStatus))
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(
                StatusCodes.Status409Conflict,
                $"Transisi ke {targetStatus} tidak diizinkan karena status saat ini {konsultasi.StatusKonsultasi}.");
        }

        if (targetStatus == StatusKonsultasi.Ditolak && string.IsNullOrWhiteSpace(alasanPenolakan))
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status400BadRequest, "Alasan penolakan wajib diisi.");
        }

        if (targetStatus == StatusKonsultasi.Selesai && string.IsNullOrWhiteSpace(catatanDosen))
        {
            return KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status400BadRequest, "Catatan dosen wajib diisi.");
        }

        konsultasi.StatusKonsultasi = targetStatus;
        if (targetStatus == StatusKonsultasi.Ditolak)
        {
            konsultasi.AlasanPenolakan = alasanPenolakan!.Trim();
            konsultasi.JadwalKonsultasi.StatusJadwal = StatusJadwal.Tersedia;
        }
        else if (targetStatus == StatusKonsultasi.Selesai)
        {
            konsultasi.CatatanDosen = catatanDosen!.Trim();
        }
        else if (targetStatus == StatusKonsultasi.Dibatalkan)
        {
            konsultasi.JadwalKonsultasi.StatusJadwal = StatusJadwal.Tersedia;
        }

        await _konsultasiDal.UpdateStatusWithJadwalAsync(konsultasi, konsultasi.JadwalKonsultasi);
        var updated = await _konsultasiDal.GetByIdAsync(id);
        return updated is null
            ? KonsultasiServiceResult<KonsultasiDto>.Fail(StatusCodes.Status404NotFound, "Konsultasi tidak ditemukan.")
            : KonsultasiServiceResult<KonsultasiDto>.Ok(updated);
    }

    private enum ActorType
    {
        Dosen,
        Mahasiswa,
    }
}
