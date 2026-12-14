namespace AcademicApi.Services;

public static class AppTime
{
    private static readonly TimeSpan _wibOffset = TimeSpan.FromHours(7);

    public static DateTime Now =>
        DateTime.SpecifyKind(DateTime.UtcNow.Add(_wibOffset), DateTimeKind.Unspecified);
}
