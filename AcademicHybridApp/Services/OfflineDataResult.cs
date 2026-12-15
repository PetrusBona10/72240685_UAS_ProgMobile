namespace AcademicHybridApp.Services;

public sealed class OfflineDataResult<T>
{
    public bool Success { get; init; }

    public T? Data { get; init; }

    public bool IsFromCache { get; init; }

    public bool CacheUnavailable { get; init; }

    public DateTimeOffset? CachedAtUtc { get; init; }

    public string Message { get; init; } = string.Empty;

    public int? StatusCode { get; init; }
}
