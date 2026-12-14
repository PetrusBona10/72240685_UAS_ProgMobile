using System.ComponentModel.DataAnnotations;

namespace AcademicHybridApp.Models;

public class JadwalFormModel : IValidatableObject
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

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Tanggal == DateOnly.MinValue)
        {
            yield return new ValidationResult("Tanggal konsultasi wajib diisi.", [nameof(Tanggal)]);
        }

        if (JamSelesai <= JamMulai)
        {
            yield return new ValidationResult("Jam selesai harus setelah jam mulai.", [nameof(JamSelesai)]);
        }

        var now = DateTime.UtcNow.AddHours(7);
        if (Tanggal < DateOnly.FromDateTime(now)
            || (Tanggal == DateOnly.FromDateTime(now) && JamMulai < TimeOnly.FromDateTime(now)))
        {
            yield return new ValidationResult("Tanggal dan jam mulai konsultasi tidak boleh sudah lewat menurut waktu WIB.", [nameof(Tanggal), nameof(JamMulai)]);
        }

        if (Metode is not "TatapMuka" and not "Online")
        {
            yield return new ValidationResult("Metode hanya boleh TatapMuka atau Online.", [nameof(Metode)]);
        }
    }
}
