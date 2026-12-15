namespace AcademicHybridApp.Services;

public interface ILocationService
{
    Task<LocationResult> GetCurrentLocationAsync();
}
