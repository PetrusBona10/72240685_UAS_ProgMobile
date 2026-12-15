using System.ComponentModel.DataAnnotations;
using AcademicApi.Constants;
using AcademicApi.Services;

namespace AcademicApi.Models;

public class Konsultasi
{
    public int KonsultasiId { get; set; }

    public int JadwalKonsultasiId { get; set; }

    public int MahasiswaId { get; set; }

    [Required, StringLength(150)]
    public string Topik { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Deskripsi { get; set; } = string.Empty;

    public DateTime TanggalPengajuan { get; set; } = AppTime.Now;

    [Required, StringLength(20)]
    public string StatusKonsultasi { get; set; } = AcademicApi.Constants.StatusKonsultasi.Diajukan;

    [StringLength(500)]
    public string? AlasanPenolakan { get; set; }

    [StringLength(1000)]
    public string? CatatanDosen { get; set; }

    public DateTime? WaktuCheckIn { get; set; }

    public double? LatitudeCheckIn { get; set; }

    public double? LongitudeCheckIn { get; set; }

    public double? AkurasiLokasi { get; set; }

    public JadwalKonsultasi JadwalKonsultasi { get; set; } = null!;

    public Mahasiswa Mahasiswa { get; set; } = null!;
}
