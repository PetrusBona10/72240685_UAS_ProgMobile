using System.ComponentModel.DataAnnotations;

namespace AcademicHybridApp.Models;

public class SelesaikanKonsultasiFormModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Dosen wajib dipilih.")]
    public int DosenId { get; set; }

    [Required(ErrorMessage = "Catatan dosen wajib diisi.")]
    [StringLength(1000, ErrorMessage = "Catatan dosen tidak boleh lebih dari 1000 karakter.")]
    public string CatatanDosen { get; set; } = string.Empty;
}
