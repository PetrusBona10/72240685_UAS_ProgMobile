using Microsoft.Maui.Storage;
using Microsoft.Data.Sqlite;
using System.Text.Json;
using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services.Local;

public sealed class LocalDatabase
{
    private const string DatabaseFileName = "academic-local.db3";
    private const string LastSyncPreferenceKey = "LastSyncUtc";
    private readonly string _databasePath;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _initialized;
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public event EventHandler? SyncQueueChanged;

    public LocalDatabase()
        : this(Path.Combine(FileSystem.AppDataDirectory, DatabaseFileName))
    {
    }

    public LocalDatabase(string databasePath)
    {
        SQLitePCL.Batteries_V2.Init();
        _databasePath = databasePath;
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
            INSERT INTO KonsultasiDraft (JadwalKonsultasiId, MahasiswaId, OwnerType, OwnerId, CachedAtUtc, Topik, Deskripsi)
            VALUES ($jadwalId, $mahasiswaId, 'Mahasiswa', $mahasiswaIdText, $updatedAtUtc, $topik, $deskripsi)
            ON CONFLICT (MahasiswaId, JadwalKonsultasiId) DO UPDATE SET
                CachedAtUtc = excluded.CachedAtUtc,
                Topik = excluded.Topik,
                Deskripsi = excluded.Deskripsi;
            """;
        command.Parameters.AddWithValue("$jadwalId", jadwalKonsultasiId);
        command.Parameters.AddWithValue("$mahasiswaId", mahasiswaId);
        command.Parameters.AddWithValue("$mahasiswaIdText", mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture));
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
            WHERE MahasiswaId = $mahasiswaId AND JadwalKonsultasiId = $jadwalId
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$mahasiswaId", mahasiswaId);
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
            WHERE MahasiswaId = $mahasiswaId
            ORDER BY CachedAtUtc DESC;
            """;
        command.Parameters.AddWithValue("$mahasiswaId", mahasiswaId);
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
        command.CommandText = "DELETE FROM KonsultasiDraft WHERE MahasiswaId = $mahasiswaId AND JadwalKonsultasiId = $jadwalId;";
        command.Parameters.AddWithValue("$mahasiswaId", mahasiswaId);
        command.Parameters.AddWithValue("$jadwalId", jadwalKonsultasiId);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<bool> QueueCheckInAsync(int mahasiswaId, int konsultasiId, CheckInRequest request, DateTimeOffset createdAt)
    {
        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO SyncQueueItem (EntityType, EntityId, Operation, PayloadJson, CreatedAt, SyncStatus, RetryCount, LastError, OwnerType, OwnerId, CachedAtUtc)
            SELECT 'CheckIn', $entityId, 'POST', $payloadJson, $createdAt, 'Pending', 0, NULL, 'Mahasiswa', $ownerId, $createdAt
            WHERE NOT EXISTS (
                SELECT 1 FROM SyncQueueItem
                WHERE EntityType = 'CheckIn' AND EntityId = $entityId AND OwnerType = 'Mahasiswa' AND OwnerId = $ownerId
                    AND SyncStatus IN ('Pending', 'Failed')
            );
            """;
        command.Parameters.AddWithValue("$entityId", konsultasiId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$ownerId", mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$payloadJson", JsonSerializer.Serialize(request, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        command.Parameters.AddWithValue("$createdAt", createdAt.ToUniversalTime().ToString("O"));
        var inserted = await command.ExecuteNonQueryAsync() == 1;
        if (inserted)
        {
            SyncQueueChanged?.Invoke(this, EventArgs.Empty);
        }

        return inserted;
    }

    public async Task<bool> HasQueuedCheckInAsync(int mahasiswaId, int konsultasiId)
    {
        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EXISTS (
                SELECT 1 FROM SyncQueueItem
                WHERE EntityType = 'CheckIn' AND EntityId = $entityId AND OwnerType = 'Mahasiswa' AND OwnerId = $ownerId
                    AND SyncStatus IN ('Pending', 'Failed')
            );
            """;
        command.Parameters.AddWithValue("$entityId", konsultasiId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$ownerId", mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture) != 0;
    }

    public async Task<List<SyncQueueItemRecord>> GetSyncQueueItemsAsync(int mahasiswaId)
    {
        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT LocalId, EntityType, EntityId, Operation, PayloadJson, CreatedAt, SyncStatus, RetryCount, LastError, OwnerType, OwnerId
            FROM SyncQueueItem
            WHERE OwnerType = 'Mahasiswa' AND OwnerId = $ownerId
            ORDER BY CreatedAt ASC, LocalId ASC;
            """;
        command.Parameters.AddWithValue("$ownerId", mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var items = new List<SyncQueueItemRecord>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (DateTimeOffset.TryParse(reader.GetString(5), out var createdAt))
            {
                items.Add(new SyncQueueItemRecord(
                    reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4),
                    createdAt, reader.GetString(6), reader.GetInt32(7), reader.IsDBNull(8) ? null : reader.GetString(8),
                    reader.GetString(9), reader.GetString(10)));
            }
        }

        return items;
    }

    public async Task<int> GetPendingSyncQueueCountAsync(int mahasiswaId)
    {
        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM SyncQueueItem WHERE OwnerType = 'Mahasiswa' AND OwnerId = $ownerId AND SyncStatus = 'Pending';";
        command.Parameters.AddWithValue("$ownerId", mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    public async Task<bool> UpdateSyncQueueItemAsync(long localId, int mahasiswaId, string status, int retryCount, string? lastError)
    {
        if (status is not SyncStatusValues.Pending and not SyncStatusValues.Synced and not SyncStatusValues.Failed)
        {
            System.Diagnostics.Debug.WriteLine($"Ignored unsupported sync queue status '{status}' for item {localId}.");
            return false;
        }

        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SyncQueueItem SET SyncStatus = $status, RetryCount = $retryCount, LastError = $lastError
            WHERE LocalId = $localId AND OwnerType = 'Mahasiswa' AND OwnerId = $ownerId
                AND SyncStatus IN ($expectedStatus);
            """;
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$expectedStatus", SyncStatusValues.Pending);
        command.Parameters.AddWithValue("$retryCount", retryCount);
        command.Parameters.AddWithValue("$lastError", (object?)lastError ?? DBNull.Value);
        command.Parameters.AddWithValue("$localId", localId);
        command.Parameters.AddWithValue("$ownerId", mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var changed = await command.ExecuteNonQueryAsync() == 1;
        if (changed)
        {
            SyncQueueChanged?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            System.Diagnostics.Debug.WriteLine($"Ignored stale sync queue update for item {localId}; item is no longer Pending for mahasiswa {mahasiswaId}.");
        }

        return changed;
    }

    public async Task<bool> RetryFailedSyncQueueItemAsync(long localId, int mahasiswaId)
    {
        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE SyncQueueItem SET SyncStatus = 'Pending', LastError = NULL
            WHERE LocalId = $localId AND OwnerType = 'Mahasiswa' AND OwnerId = $ownerId
                AND SyncStatus IN ('Failed');
            """;
        command.Parameters.AddWithValue("$localId", localId);
        command.Parameters.AddWithValue("$ownerId", mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var changed = await command.ExecuteNonQueryAsync() == 1;
        if (changed)
        {
            SyncQueueChanged?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            System.Diagnostics.Debug.WriteLine($"Ignored stale retry request for sync queue item {localId} and mahasiswa {mahasiswaId}.");
        }

        return changed;
    }

    public async Task<bool> DeleteFailedSyncQueueItemAsync(long localId, int mahasiswaId)
    {
        await InitializeAsync();
        await using var connection = new SqliteConnection($"Data Source={_databasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM SyncQueueItem WHERE LocalId = $localId AND OwnerType = 'Mahasiswa' AND OwnerId = $ownerId AND SyncStatus = 'Failed';";
        command.Parameters.AddWithValue("$localId", localId);
        command.Parameters.AddWithValue("$ownerId", mahasiswaId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var changed = await command.ExecuteNonQueryAsync() == 1;
        if (changed)
        {
            SyncQueueChanged?.Invoke(this, EventArgs.Empty);
        }

        return changed;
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
                MahasiswaId INTEGER NOT NULL,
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
            DELETE FROM SyncQueueItem
            WHERE EntityType = 'CheckIn' AND SyncStatus IN ('Pending', 'Failed')
                AND LocalId NOT IN (
                    SELECT MIN(LocalId) FROM SyncQueueItem
                    WHERE EntityType = 'CheckIn' AND SyncStatus IN ('Pending', 'Failed')
                    GROUP BY OwnerType, OwnerId, EntityId
                );
            CREATE UNIQUE INDEX IF NOT EXISTS UX_SyncQueueItem_CheckIn_Unresolved
                ON SyncQueueItem (OwnerType, OwnerId, EntityId)
                WHERE EntityType = 'CheckIn' AND SyncStatus IN ('Pending', 'Failed');
            """;

        await using var command = connection.CreateCommand();
        command.CommandText = schema;
        await command.ExecuteNonQueryAsync();
        await EnsureKonsultasiDraftKeyAsync(connection);
    }

    private static async Task EnsureKonsultasiDraftKeyAsync(SqliteConnection connection)
    {
        var hasMahasiswaId = false;
        await using (var columnsCommand = connection.CreateCommand())
        {
            columnsCommand.CommandText = "PRAGMA table_info(KonsultasiDraft);";
            await using var reader = await columnsCommand.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (string.Equals(reader.GetString(1), "MahasiswaId", StringComparison.OrdinalIgnoreCase))
                {
                    hasMahasiswaId = true;
                    break;
                }
            }
        }

        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = connection.CreateCommand();
        command.Transaction = (SqliteTransaction)transaction;
        if (!hasMahasiswaId)
        {
            command.CommandText = "ALTER TABLE KonsultasiDraft ADD COLUMN MahasiswaId INTEGER;";
            await command.ExecuteNonQueryAsync();
        }

        command.CommandText = """
            UPDATE KonsultasiDraft
            SET MahasiswaId = CAST(OwnerId AS INTEGER)
            WHERE MahasiswaId IS NULL AND OwnerType = 'Mahasiswa'
                AND OwnerId <> '' AND OwnerId NOT GLOB '*[^0-9]*';
            """;
        await command.ExecuteNonQueryAsync();

        command.CommandText = """
            DELETE FROM KonsultasiDraft
            WHERE MahasiswaId IS NULL OR JadwalKonsultasiId <= 0
                OR EXISTS (
                    SELECT 1 FROM KonsultasiDraft AS newer
                    WHERE newer.MahasiswaId = KonsultasiDraft.MahasiswaId
                        AND newer.JadwalKonsultasiId = KonsultasiDraft.JadwalKonsultasiId
                        AND (newer.CachedAtUtc > KonsultasiDraft.CachedAtUtc
                            OR (newer.CachedAtUtc = KonsultasiDraft.CachedAtUtc AND newer.LocalId > KonsultasiDraft.LocalId))
                );
            DROP INDEX IF EXISTS UX_KonsultasiDraft_Owner_Schedule;
            CREATE UNIQUE INDEX IF NOT EXISTS UX_KonsultasiDraft_Mahasiswa_Schedule
                ON KonsultasiDraft (MahasiswaId, JadwalKonsultasiId);
            """;
        await command.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
    }
}

public sealed record OfflineCacheSnapshot(string PayloadJson, DateTimeOffset CachedAtUtc);
public sealed record ConsultationDraftRecord(int JadwalKonsultasiId, DateTimeOffset UpdatedAtUtc, string Topik, string Deskripsi);
