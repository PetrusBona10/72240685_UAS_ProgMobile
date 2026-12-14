using System.ComponentModel.DataAnnotations;

namespace AcademicHybridApp.Models;

public class CheckInRequest : IValidatableObject
{
    public DateTimeOffset WaktuCheckIn { get; set; }

    [Range(-90, 90, ErrorMessage = "Latitude harus berada antara -90 sampai 90.")]
    public double Latitude { get; set; }

    [Range(-180, 180, ErrorMessage = "Longitude harus berada antara -180 sampai 180.")]
    public double Longitude { get; set; }

    [Range(double.Epsilon, double.MaxValue, ErrorMessage = "Akurasi lokasi harus lebih besar dari 0.")]
    public double? AkurasiLokasi { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (WaktuCheckIn == default)
        {
            yield return new ValidationResult("Waktu check-in wajib diisi.", [nameof(WaktuCheckIn)]);
        }
        else if (WaktuCheckIn > DateTimeOffset.UtcNow.AddMinutes(5))
        {
            yield return new ValidationResult("Waktu check-in tidak boleh lebih dari 5 menit di masa depan.", [nameof(WaktuCheckIn)]);
        }
    }
}
