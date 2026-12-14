using System.ComponentModel.DataAnnotations;

namespace AcademicApi.DTOs;

public class JadwalKonsultasiCreateDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Dosen wajib dipilih.")]
    public int DosenId { get; set; }

    public DateOnly Tanggal { get; set; }

    public TimeOnly JamMulai { get; set; }

    public TimeOnly JamSelesai { get; set; }

    [Required(ErrorMessage = "Metode konsultasi wajib dipilih.")]
    [StringLength(20, ErrorMessage = "Metode konsultasi tidak boleh lebih dari 20 karakter.")]
    public string Metode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lokasi konsultasi wajib diisi.")]
    [StringLength(200, ErrorMessage = "Lokasi konsultasi tidak boleh lebih dari 200 karakter.")]
    public string Lokasi { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Keterangan tidak boleh lebih dari 300 karakter.")]
    public string? Keterangan { get; set; }
}
