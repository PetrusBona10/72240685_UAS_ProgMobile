using Microsoft.Maui.Storage;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace AcademicHybridApp.Services.Local;

public sealed class LocalDatabase
{
    private const string DatabaseFileName = "academic-local.db3";
    private const string LastSyncPreferenceKey = "LastSyncUtc";
    private readonly string _databasePath;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _initialized;
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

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

    public async Task SaveKonsultasiDraftAsync(int mahasiswaId, int jadwalKonsultasiId, string topik, string deskripsi, DateTimeOffset updatedAtUtc)
    {
        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO KonsultasiDraft (JadwalKonsultasiId, OwnerType, OwnerId, CachedAtUtc, Topik, Deskripsi)
            VALUES ($jadwalId, 'Mahasiswa', $mahasiswaId, $updatedAtUtc, $topik, $deskripsi)
            ON CONFLICT (OwnerType, OwnerId, JadwalKonsultasiId) DO UPDATE SET
                CachedAtUtc = excluded.CachedAtUtc,
                Topik = excluded.Topik,
                Deskripsi = excluded.Deskripsi;
            """;
        command.Parameters.AddWithValue("$jadwalId", jadwalKonsultasiId);
        command.Parameters.AddWithValue("$mahasiswaId", mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$updatedAtUtc", updatedAtUtc.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("$topik", topik);
        command.Parameters.AddWithValue("$deskripsi", deskripsi);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<ConsultationDraftRecord?> GetKonsultasiDraftAsync(int mahasiswaId, int jadwalKonsultasiId)
    {
        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT JadwalKonsultasiId, CachedAtUtc, Topik, Deskripsi
            FROM KonsultasiDraft
            WHERE OwnerType = 'Mahasiswa' AND OwnerId = $mahasiswaId AND JadwalKonsultasiId = $jadwalId
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$mahasiswaId", mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$jadwalId", jadwalKonsultasiId);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() && DateTimeOffset.TryParse(reader.GetString(1), out var updatedAt)
            ? new ConsultationDraftRecord(reader.GetInt32(0), updatedAt.ToUniversalTime(), reader.GetString(2), reader.GetString(3))
            : null;
    }

    public async Task<List<ConsultationDraftRecord>> GetKonsultasiDraftsAsync(int mahasiswaId)
    {
        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT JadwalKonsultasiId, CachedAtUtc, Topik, Deskripsi
            FROM KonsultasiDraft
            WHERE OwnerType = 'Mahasiswa' AND OwnerId = $mahasiswaId
            ORDER BY CachedAtUtc DESC;
            """;
        command.Parameters.AddWithValue("$mahasiswaId", mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var drafts = new List<ConsultationDraftRecord>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (DateTimeOffset.TryParse(reader.GetString(1), out var updatedAt))
            {
                drafts.Add(new ConsultationDraftRecord(reader.GetInt32(0), updatedAt.ToUniversalTime(), reader.GetString(2), reader.GetString(3)));
            }
        }

        return drafts;
    }

    public async Task DeleteKonsultasiDraftAsync(int mahasiswaId, int jadwalKonsultasiId)
    {
        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM KonsultasiDraft WHERE OwnerType = 'Mahasiswa' AND OwnerId = $mahasiswaId AND JadwalKonsultasiId = $jadwalId;";
        command.Parameters.AddWithValue("$mahasiswaId", mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$jadwalId", jadwalKonsultasiId);
        await command.ExecuteNonQueryAsync();
    }

    public Task SaveJadwalSnapshotAsync<T>(string ownerType, string ownerId, T data, DateTimeOffset cachedAtUtc) =>
        SaveSnapshotAsync("CachedJadwal", "JadwalKonsultasiId", ownerType, ownerId, data, cachedAtUtc);

    public Task SaveKonsultasiSnapshotAsync<T>(string ownerType, string ownerId, T data, DateTimeOffset cachedAtUtc) =>
        SaveSnapshotAsync("CachedKonsultasi", "KonsultasiId", ownerType, ownerId, data, cachedAtUtc);

    public Task<OfflineCacheSnapshot?> GetJadwalSnapshotAsync(string ownerType, string ownerId) =>
        GetSnapshotAsync("CachedJadwal", "JadwalKonsultasiId", ownerType, ownerId);

    public Task<OfflineCacheSnapshot?> GetKonsultasiSnapshotAsync(string ownerType, string ownerId) =>
        GetSnapshotAsync("CachedKonsultasi", "KonsultasiId", ownerType, ownerId);

    private async Task SaveSnapshotAsync<T>(string tableName, string entityIdColumn, string ownerType, string ownerId, T data, DateTimeOffset cachedAtUtc)
    {
        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await using (var deleteCommand = connection.CreateCommand())
        {
            deleteCommand.Transaction = (SqliteTransaction)transaction;
            deleteCommand.CommandText = $"DELETE FROM {tableName} WHERE OwnerType = $ownerType AND OwnerId = $ownerId AND {entityIdColumn} = 0;";
            deleteCommand.Parameters.AddWithValue("$ownerType", ownerType);
            deleteCommand.Parameters.AddWithValue("$ownerId", ownerId);
            await deleteCommand.ExecuteNonQueryAsync();
        }

        await using (var insertCommand = connection.CreateCommand())
        {
            insertCommand.Transaction = (SqliteTransaction)transaction;
            insertCommand.CommandText = $"INSERT INTO {tableName} ({entityIdColumn}, OwnerType, OwnerId, CachedAtUtc, PayloadJson) VALUES (0, $ownerType, $ownerId, $cachedAtUtc, $payloadJson);";
            insertCommand.Parameters.AddWithValue("$ownerType", ownerType);
            insertCommand.Parameters.AddWithValue("$ownerId", ownerId);
            insertCommand.Parameters.AddWithValue("$cachedAtUtc", cachedAtUtc.ToUniversalTime().ToString("O"));
            insertCommand.Parameters.AddWithValue("$payloadJson", JsonSerializer.Serialize(data, _jsonOptions));
            await insertCommand.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
    }

    private async Task<OfflineCacheSnapshot?> GetSnapshotAsync(string tableName, string entityIdColumn, string ownerType, string ownerId)
    {
        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT PayloadJson, CachedAtUtc FROM {tableName} WHERE OwnerType = $ownerType AND OwnerId = $ownerId AND {entityIdColumn} = 0 ORDER BY LocalId DESC LIMIT 1;";
        command.Parameters.AddWithValue("$ownerType", ownerType);
        command.Parameters.AddWithValue("$ownerId", ownerId);
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        var timestampText = reader.GetString(1);
        return DateTimeOffset.TryParse(timestampText, out var timestamp)
            ? new OfflineCacheSnapshot(reader.GetString(0), timestamp.ToUniversalTime())
            : null;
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
            CREATE UNIQUE INDEX IF NOT EXISTS UX_KonsultasiDraft_Owner_Schedule
                ON KonsultasiDraft (OwnerType, OwnerId, JadwalKonsultasiId);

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

public sealed record OfflineCacheSnapshot(string PayloadJson, DateTimeOffset CachedAtUtc);
public sealed record ConsultationDraftRecord(int JadwalKonsultasiId, DateTimeOffset UpdatedAtUtc, string Topik, string Deskripsi);
