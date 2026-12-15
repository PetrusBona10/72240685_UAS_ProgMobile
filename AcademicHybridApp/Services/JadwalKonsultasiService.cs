using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services;

public class JadwalKonsultasiService : ApiServiceBase, IJadwalKonsultasiService
{
    private const string BasePath = "api/jadwal-konsultasi";

    public JadwalKonsultasiService(HttpClient httpClient, IConnectivityService connectivityService) : base(httpClient, connectivityService)
    {
    }

    public Task<ServiceResult<List<JadwalModel>>> GetAllAsync() => GetListAsync<JadwalModel>(BasePath);

    public Task<ServiceResult<JadwalModel>> GetByIdAsync(int id) => GetItemAsync<JadwalModel>($"{BasePath}/{id}");

    public Task<ServiceResult<List<JadwalModel>>> GetByDosenAsync(int dosenId) =>
        GetListAsync<JadwalModel>($"api/dosen/{dosenId}/jadwal-konsultasi");

    public Task<ServiceResult<List<JadwalModel>>> GetAvailableByDosenAsync(int dosenId) =>
        GetListAsync<JadwalModel>($"api/dosen/{dosenId}/jadwal-konsultasi/tersedia");

    public Task<ServiceResult<JadwalModel>> CreateAsync(JadwalFormModel form) =>
        CreateItemAsync<JadwalFormModel, JadwalModel>(BasePath, form, "Jadwal konsultasi berhasil ditambahkan.");

    public Task<ServiceResult> UpdateAsync(int id, JadwalFormModel form, string statusJadwal = "Tersedia") =>
        UpdateItemAsync($"{BasePath}/{id}", new
        {
            form.Tanggal,
            form.JamMulai,
            form.JamSelesai,
            form.Metode,
            form.Lokasi,
            form.Keterangan,
            StatusJadwal = statusJadwal,
        }, "Jadwal konsultasi berhasil diperbarui.");

    public Task<ServiceResult> DeleteAsync(int id) =>
        DeleteItemAsync($"{BasePath}/{id}", "Jadwal konsultasi berhasil dihapus.");
}
