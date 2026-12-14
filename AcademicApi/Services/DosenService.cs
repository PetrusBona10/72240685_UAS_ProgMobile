using AcademicApi.Data;

namespace AcademicApi.Services;

public class DosenService
{
    private readonly IDosenDAL _dosenDal;

    public DosenService(IDosenDAL dosenDal)
    {
        _dosenDal = dosenDal;
    }

    public async Task<bool> HasDeletionBlockersAsync(int dosenId)
    {
        return await _dosenDal.HasMahasiswaAsync(dosenId)
            || await _dosenDal.HasJadwalAsync(dosenId);
    }
}
