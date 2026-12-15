using System.ComponentModel.DataAnnotations;
using AcademicApi.Constants;

namespace AcademicApi.Models;

public class JadwalKonsultasi
{
    public int JadwalKonsultasiId { get; set; }

    public int DosenId { get; set; }

    public DateOnly Tanggal { get; set; }

    public TimeOnly JamMulai { get; set; }

    public TimeOnly JamSelesai { get; set; }

    [Required, StringLength(20)]
    public string Metode { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Lokasi { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Keterangan { get; set; }

    [Required, StringLength(20)]
    public string StatusJadwal { get; set; } = AcademicApi.Constants.StatusJadwal.Tersedia;

    public Dosen Dosen { get; set; } = null!;

    public ICollection<Konsultasi> Konsultasi { get; set; } = new List<Konsultasi>();
}
