namespace MiFutbolC.Data.Repositories;

public sealed class SettingsRepository
{
    private readonly Database _db;

    public SettingsRepository(Database db) => _db = db;

    public async Task<(int Tema, int Modo)> GetTemaAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(theme, 0), COALESCE(mode, 0) FROM settings WHERE id = 1;";
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return (0, 0);
        }

        return (
            reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
            reader.IsDBNull(1) ? 0 : reader.GetInt32(1));
    }

    public async Task SetTemaAsync(int tema, int modo, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "UPDATE settings SET theme = $tema, mode = $modo WHERE id = 1;";
        cmd.Parameters.AddWithValue("$tema", tema);
        cmd.Parameters.AddWithValue("$modo", modo);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}