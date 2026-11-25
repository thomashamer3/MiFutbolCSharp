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
}