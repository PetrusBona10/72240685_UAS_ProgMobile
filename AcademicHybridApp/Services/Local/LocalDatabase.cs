using Microsoft.Maui.Storage;
using Microsoft.Data.Sqlite;

namespace AcademicHybridApp.Services.Local;

public sealed class LocalDatabase
{
    private const string DatabaseFileName = "academic-local.db3";
    private const string LastSyncPreferenceKey = "LastSyncUtc";
    private readonly string _databasePath;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _initialized;

    public LocalDatabase()
    {
        SQLitePCL.Batteries_V2.Init();
        _databasePath = Path.Combine(FileSystem.AppDataDirectory, DatabaseFileName);
    }

    public DateTimeOffset? LastSyncUtc
    {
        get
        {
            var value = Preferences.Default.Get(LastSyncPreferenceKey, string.Empty);
            return DateTimeOffset.TryParse(value, out var timestamp) ? timestamp.ToUniversalTime() : null;
        }
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        await _initializeLock.WaitAsync();
        try
        {
            if (_initialized)
            {
                return;
            }

            await using var connection = new SqliteConnection($"Data Source={_databasePath}");
            await connection.OpenAsync();
            await CreateSchemaAsync(connection);
            _initialized = true;
        }
        finally
        {
            _initializeLock.Release();
        }
    }

    public void SetLastSyncUtc(DateTimeOffset timestamp)
    {
        Preferences.Default.Set(LastSyncPreferenceKey, timestamp.ToUniversalTime().ToString("O"));
    }

    private static async Task CreateSchemaAsync(SqliteConnection connection)
    {
        const string schema = """
            CREATE TABLE IF NOT EXISTS CachedJadwal (
                LocalId INTEGER PRIMARY KEY AUTOINCREMENT,
                JadwalKonsultasiId INTEGER NOT NULL,
                OwnerType TEXT NOT NULL,
                OwnerId TEXT NOT NULL,
                CachedAtUtc TEXT NOT NULL,
                PayloadJson TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_CachedJadwal_Owner
                ON CachedJadwal (OwnerType, OwnerId, JadwalKonsultasiId);

            CREATE TABLE IF NOT EXISTS CachedKonsultasi (
                LocalId INTEGER PRIMARY KEY AUTOINCREMENT,
                KonsultasiId INTEGER NOT NULL,
                OwnerType TEXT NOT NULL,
                OwnerId TEXT NOT NULL,
                CachedAtUtc TEXT NOT NULL,
                PayloadJson TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_CachedKonsultasi_Owner
                ON CachedKonsultasi (OwnerType, OwnerId, KonsultasiId);

            CREATE TABLE IF NOT EXISTS KonsultasiDraft (
                LocalId INTEGER PRIMARY KEY AUTOINCREMENT,
                JadwalKonsultasiId INTEGER NOT NULL,
                OwnerType TEXT NOT NULL,
                OwnerId TEXT NOT NULL,
                CachedAtUtc TEXT NOT NULL,
                Topik TEXT NOT NULL,
                Deskripsi TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS SyncQueueItem (
                LocalId INTEGER PRIMARY KEY AUTOINCREMENT,
                EntityType TEXT NOT NULL,
                EntityId TEXT NOT NULL,
                Operation TEXT NOT NULL,
                PayloadJson TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                SyncStatus TEXT NOT NULL CHECK (SyncStatus IN ('Pending', 'Synced', 'Failed')),
                RetryCount INTEGER NOT NULL DEFAULT 0,
                LastError TEXT NULL,
                OwnerType TEXT NOT NULL,
                OwnerId TEXT NOT NULL,
                CachedAtUtc TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_SyncQueueItem_Status_CreatedAt
                ON SyncQueueItem (SyncStatus, CreatedAt);
            """;

        await using var command = connection.CreateCommand();
        command.CommandText = schema;
        await command.ExecuteNonQueryAsync();
    }
}
