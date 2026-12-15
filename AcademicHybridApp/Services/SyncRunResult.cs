namespace AcademicHybridApp.Services;

public sealed record SyncRunResult(bool IsOnline, int Sent, int Failed, string? Message = null);
