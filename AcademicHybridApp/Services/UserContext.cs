using Microsoft.Maui.Storage;

namespace AcademicHybridApp.Services;

public class UserContext : IUserContext
{
    private const string ActiveUserTypeKey = "ActiveUserType";
    private const string ActiveDosenIdKey = "ActiveDosenId";
    private const string ActiveMahasiswaIdKey = "ActiveMahasiswaId";

    public UserContext()
    {
        ActiveUserType = Preferences.Default.Get<string?>(ActiveUserTypeKey, null);
        ActiveDosenId = ReadId(ActiveDosenIdKey);
        ActiveMahasiswaId = ReadId(ActiveMahasiswaIdKey);
    }

    public string? ActiveUserType { get; private set; }
    public int? ActiveDosenId { get; private set; }
    public int? ActiveMahasiswaId { get; private set; }

    public event EventHandler? Changed;

    public void SetActiveUser(string userType, int? dosenId = null, int? mahasiswaId = null)
    {
        if (userType is not "Petugas" and not "Dosen" and not "Mahasiswa")
        {
            throw new ArgumentException("Tipe pengguna tidak dikenal.", nameof(userType));
        }

        if (userType == "Dosen" && dosenId is null or <= 0)
        {
            throw new ArgumentException("Dosen wajib dipilih.", nameof(dosenId));
        }

        if (userType == "Mahasiswa" && mahasiswaId is null or <= 0)
        {
            throw new ArgumentException("Mahasiswa wajib dipilih.", nameof(mahasiswaId));
        }

        ActiveUserType = userType;
        ActiveDosenId = userType == "Dosen" ? dosenId : null;
        ActiveMahasiswaId = userType == "Mahasiswa" ? mahasiswaId : null;

        Preferences.Default.Set(ActiveUserTypeKey, ActiveUserType);
        SetId(ActiveDosenIdKey, ActiveDosenId);
        SetId(ActiveMahasiswaIdKey, ActiveMahasiswaId);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static int? ReadId(string key)
    {
        var value = Preferences.Default.Get(key, 0);
        return value > 0 ? value : null;
    }

    private static void SetId(string key, int? value)
    {
        if (value.HasValue)
        {
            Preferences.Default.Set(key, value.Value);
        }
        else
        {
            Preferences.Default.Remove(key);
        }
    }
}
