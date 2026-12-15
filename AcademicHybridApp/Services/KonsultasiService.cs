using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services;

public class KonsultasiService : ApiServiceBase, IKonsultasiService
{
    private const string BasePath = "api/konsultasi";

    public KonsultasiService(HttpClient httpClient, IConnectivityService connectivityService) : base(httpClient, connectivityService)
    {
    }

    public Task<ServiceResult<KonsultasiModel>> GetByIdAsync(int id) => GetItemAsync<KonsultasiModel>($"{BasePath}/{id}");

    public Task<ServiceResult<List<KonsultasiModel>>> GetByMahasiswaAsync(int mahasiswaId) =>
        GetListAsync<KonsultasiModel>($"api/mahasiswa/{mahasiswaId}/konsultasi");

    public Task<ServiceResult<List<KonsultasiModel>>> GetByDosenAsync(int dosenId) =>
        GetListAsync<KonsultasiModel>($"api/dosen/{dosenId}/konsultasi");

    public Task<ServiceResult<KonsultasiModel>> CreateAsync(PengajuanKonsultasiFormModel form) =>
        CreateItemAsync<PengajuanKonsultasiFormModel, KonsultasiModel>(BasePath, form, "Permohonan konsultasi berhasil diajukan.");

    public Task<ServiceResult> UpdateAsync(int id, PengajuanKonsultasiFormModel form) =>
        UpdateItemAsync($"{BasePath}/{id}", form, "Permohonan konsultasi berhasil diperbarui.");

    public Task<ServiceResult<KonsultasiModel>> SetujuiAsync(int id, int dosenId) =>
        UpdateItemAsync<object, KonsultasiModel>(
            $"{BasePath}/{id}/setujui",
            new { DosenId = dosenId },
            "Permohonan konsultasi berhasil disetujui.");

    public Task<ServiceResult<KonsultasiModel>> TolakAsync(int id, TolakKonsultasiFormModel form) =>
        UpdateItemAsync<TolakKonsultasiFormModel, KonsultasiModel>(
            $"{BasePath}/{id}/tolak",
            form,
            "Permohonan konsultasi berhasil ditolak.");

    public Task<ServiceResult<KonsultasiModel>> SelesaikanAsync(int id, SelesaikanKonsultasiFormModel form) =>
        UpdateItemAsync<SelesaikanKonsultasiFormModel, KonsultasiModel>(
            $"{BasePath}/{id}/selesaikan",
            form,
            "Konsultasi berhasil diselesaikan.");

    public Task<ServiceResult<KonsultasiModel>> BatalkanAsync(int id, int mahasiswaId) =>
        UpdateItemAsync<object, KonsultasiModel>(
            $"{BasePath}/{id}/batalkan",
            new { MahasiswaId = mahasiswaId },
            "Konsultasi berhasil dibatalkan.");

    public Task<ServiceResult<KonsultasiModel>> CheckInAsync(int id, CheckInRequest request) =>
        CreateItemAsync<CheckInRequest, KonsultasiModel>(
            $"{BasePath}/{id}/check-in",
            request,
            "Check-in berhasil dicatat.");
}
