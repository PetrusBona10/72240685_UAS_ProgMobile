namespace AcademicHybridApp.Services.Local;

public abstract class OwnerScopedLocalEntity
{
    public int LocalId { get; set; }

    public string OwnerType { get; set; } = string.Empty;

    public string OwnerId { get; set; } = string.Empty;

    public DateTime CachedAtUtc { get; set; }
}

public sealed class CachedJadwal : OwnerScopedLocalEntity
{
    public int JadwalKonsultasiId { get; set; }

    public string PayloadJson { get; set; } = string.Empty;
}

public sealed class CachedKonsultasi : OwnerScopedLocalEntity
{
    public int KonsultasiId { get; set; }

    public string PayloadJson { get; set; } = string.Empty;
}

public sealed class KonsultasiDraft : OwnerScopedLocalEntity
{
    public int JadwalKonsultasiId { get; set; }

    public string Topik { get; set; } = string.Empty;

    public string Deskripsi { get; set; } = string.Empty;
}

public sealed class SyncQueueItem : OwnerScopedLocalEntity
{
    public string EntityType { get; set; } = string.Empty;

    public string EntityId { get; set; } = string.Empty;

    public string Operation { get; set; } = string.Empty;

    public string PayloadJson { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public string SyncStatus { get; set; } = SyncStatusValues.Pending;

    public int RetryCount { get; set; }

    public string? LastError { get; set; }
}

public sealed record SyncQueueItemRecord(
    long LocalId,
    string EntityType,
    string EntityId,
    string Operation,
    string PayloadJson,
    DateTimeOffset CreatedAt,
    string SyncStatus,
    int RetryCount,
    string? LastError,
    string OwnerType,
    string OwnerId);
