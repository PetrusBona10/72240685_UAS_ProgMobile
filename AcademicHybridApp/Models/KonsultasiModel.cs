namespace AcademicHybridApp.Models;

public class KonsultasiModel
{
    public int KonsultasiId { get; set; }
    public int JadwalKonsultasiId { get; set; }
    public int MahasiswaId { get; set; }
    public string Topik { get; set; } = string.Empty;
    public string Deskripsi { get; set; } = string.Empty;
    public DateTime TanggalPengajuan { get; set; }
    public string StatusKonsultasi { get; set; } = string.Empty;
    public string? AlasanPenolakan { get; set; }
    public string? CatatanDosen { get; set; }
    public DateTime? WaktuCheckIn { get; set; }
    public double? LatitudeCheckIn { get; set; }
    public double? LongitudeCheckIn { get; set; }
    public double? AkurasiLokasi { get; set; }
    public DateOnly Tanggal { get; set; }
    public TimeOnly JamMulai { get; set; }
    public TimeOnly JamSelesai { get; set; }
    public string Metode { get; set; } = string.Empty;
    public string Lokasi { get; set; } = string.Empty;
    public int DosenId { get; set; }
    public string NamaDosen { get; set; } = string.Empty;
    public string Nim { get; set; } = string.Empty;
    public string NamaMahasiswa { get; set; } = string.Empty;
    public int Angkatan { get; set; }
}
