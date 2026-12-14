namespace AcademicApi.DTOs;

public class JadwalKonsultasiDto
{
    public int JadwalKonsultasiId { get; set; }
    public int DosenId { get; set; }
    public DateOnly Tanggal { get; set; }
    public TimeOnly JamMulai { get; set; }
    public TimeOnly JamSelesai { get; set; }
    public string Metode { get; set; } = string.Empty;
    public string Lokasi { get; set; } = string.Empty;
    public string? Keterangan { get; set; }
    public string StatusJadwal { get; set; } = string.Empty;
    public string NamaDosen { get; set; } = string.Empty;
    public bool SudahDipilih { get; set; }
}
