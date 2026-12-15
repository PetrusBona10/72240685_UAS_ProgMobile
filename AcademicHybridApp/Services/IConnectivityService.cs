namespace AcademicHybridApp.Services;

public interface IConnectivityService
{
    bool IsOnline { get; }

    event EventHandler? Changed;

    Task<bool> CheckAsync();

    void ReportApiResponse(bool responseReceived);
}
