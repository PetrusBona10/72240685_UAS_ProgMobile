using AcademicApi.Data;

namespace AcademicApi.Services;

public class MahasiswaService
{
    private readonly IMahasiswaDAL _mahasiswaDal;

    public MahasiswaService(IMahasiswaDAL mahasiswaDal)
    {
        _mahasiswaDal = mahasiswaDal;
    }

    public Task<bool> HasDeletionBlockersAsync(int mahasiswaId)
    {
        return _mahasiswaDal.HasKonsultasiAsync(mahasiswaId);
    }
}
