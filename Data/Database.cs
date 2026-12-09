using Microsoft.Data.Sqlite;

namespace MiFutbolC.Data;

public sealed class Database
{
    private readonly string _connectionString;

    public Database(string dbPath)
    {
        DatabasePath = dbPath;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true,
            DefaultTimeout = 10
        }.ToString();
    }

    public string DatabasePath { get; }

    public async Task<SqliteConnection> OpenAsync(CancellationToken ct = default)
    {
        var cn = new SqliteConnection(_connectionString);
        await cn.OpenAsync(ct);

        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            PRAGMA journal_mode = WAL;
            PRAGMA synchronous = NORMAL;
            PRAGMA temp_store = MEMORY;
            PRAGMA cache_size = -32768;
            PRAGMA mmap_size = 268435456;
            PRAGMA journal_size_limit = 4194304;
            PRAGMA cache_spill = OFF;
            PRAGMA busy_timeout = 5000;
            PRAGMA foreign_keys = ON;
            """;
        await cmd.ExecuteNonQueryAsync(ct);

        return cn;
    }

    /// <summary>
    /// True if <paramref name="tabla"/> has a row with that id. Services use it to
    /// report a missing reference as a friendly message instead of a raw FK error.
    /// </summary>
    public async Task<bool> ExisteAsync(string tabla, long id, CancellationToken ct = default)
    {
        await using var cn = await OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        // The table name cannot be a parameter: only accept names present in the schema.
        cmd.CommandText = "SELECT EXISTS(SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = $t);";
        cmd.Parameters.AddWithValue("$t", tabla);
        if (Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) == 0)
        {
            throw new ArgumentException($"Tabla desconocida: {tabla}", nameof(tabla));
        }

        cmd.Parameters.Clear();
        cmd.CommandText = $"SELECT EXISTS(SELECT 1 FROM \"{tabla}\" WHERE id = $id);";
        cmd.Parameters.AddWithValue("$id", id);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) == 1;
    }
}