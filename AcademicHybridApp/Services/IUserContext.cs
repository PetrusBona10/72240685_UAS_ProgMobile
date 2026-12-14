namespace AcademicHybridApp.Services;

public interface IUserContext
{
    string? ActiveUserType { get; }
    int? ActiveDosenId { get; }
    int? ActiveMahasiswaId { get; }
    event EventHandler? Changed;
    void SetActiveUser(string userType, int? dosenId = null, int? mahasiswaId = null);
}
