namespace AcademicHybridApp.Services;

public enum LocationErrorType
{
    PermissionDenied,
    LocationServiceDisabled,
    NotSupported,
    Timeout,
    Unknown,
}

public sealed class LocationResult
{
    public bool Success { get; private init; }
    public double? Latitude { get; private init; }
    public double? Longitude { get; private init; }
    public double? Accuracy { get; private init; }
    public DateTimeOffset? Timestamp { get; private init; }
    public LocationErrorType? ErrorType { get; private init; }
    public string Message { get; private init; } = string.Empty;

    public static LocationResult FromLocation(double latitude, double longitude, double? accuracy, DateTimeOffset timestamp) => new()
    {
        Success = true,
        Latitude = latitude,
        Longitude = longitude,
        Accuracy = accuracy,
        Timestamp = timestamp,
        Message = "Lokasi berhasil didapatkan.",
    };

    public static LocationResult Failure(LocationErrorType errorType, string message) => new()
    {
        Success = false,
        ErrorType = errorType,
        Message = message,
    };
}
