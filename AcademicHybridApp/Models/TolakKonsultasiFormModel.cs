using System.ComponentModel.DataAnnotations;

namespace AcademicHybridApp.Models;

public class TolakKonsultasiFormModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Dosen wajib dipilih.")]
    public int DosenId { get; set; }

    [Required(ErrorMessage = "Alasan penolakan wajib diisi.")]
    [StringLength(500, ErrorMessage = "Alasan penolakan tidak boleh lebih dari 500 karakter.")]
    public string AlasanPenolakan { get; set; } = string.Empty;
}
