using System.ComponentModel.DataAnnotations;

namespace AcademicHybridApp.Models;

public class PengajuanKonsultasiFormModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Jadwal konsultasi wajib dipilih.")]
    public int JadwalKonsultasiId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Mahasiswa wajib dipilih.")]
    public int MahasiswaId { get; set; }

    [Required(ErrorMessage = "Topik konsultasi wajib diisi.")]
    [StringLength(150, ErrorMessage = "Topik konsultasi tidak boleh lebih dari 150 karakter.")]
    public string Topik { get; set; } = string.Empty;

    [Required(ErrorMessage = "Deskripsi konsultasi wajib diisi.")]
    [StringLength(1000, ErrorMessage = "Deskripsi konsultasi tidak boleh lebih dari 1000 karakter.")]
    public string Deskripsi { get; set; } = string.Empty;
}
