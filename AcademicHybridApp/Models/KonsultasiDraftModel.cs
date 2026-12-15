namespace AcademicHybridApp.Models;

public sealed class KonsultasiDraftModel
{
    public int JadwalKonsultasiId { get; set; }
    public string Topik { get; set; } = string.Empty;
    public string Deskripsi { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public JadwalModel? Jadwal { get; set; }
}
