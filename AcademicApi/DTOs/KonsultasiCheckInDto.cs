using System.ComponentModel.DataAnnotations;

namespace AcademicApi.DTOs;

public class KonsultasiCheckInDto
{
    public DateTimeOffset WaktuCheckIn { get; set; }

    [Range(-90, 90, ErrorMessage = "Latitude harus berada antara -90 sampai 90.")]
    public double Latitude { get; set; }

    [Range(-180, 180, ErrorMessage = "Longitude harus berada antara -180 sampai 180.")]
    public double Longitude { get; set; }

    [Range(double.Epsilon, double.MaxValue, ErrorMessage = "Akurasi lokasi harus lebih besar dari 0.")]
    public double? AkurasiLokasi { get; set; }
}
