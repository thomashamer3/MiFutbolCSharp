using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Data.Repositories;

public sealed class BotinRepository
{
    private readonly Database _db;

    public BotinRepository(Database db) => _db = db;

    public async Task<List<BotinListItem>> GetListAsync(
        bool? activa = null, string? buscar = null, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT b.id, b.nombre, b.activa, b.sorteada,
                   CASE WHEN COALESCE(s.botin_predeterminado, 0) = b.id THEN 1 ELSE 0 END AS predeterminado,
                   COUNT(p.id) AS usos, b.imagen_ruta
            FROM botin b
            LEFT JOIN partido p ON p.botin_id = b.id
            LEFT JOIN settings s ON s.id = 1
            WHERE ($activa IS NULL OR COALESCE(b.activa, 1) = $activa)
              AND ($buscar = '' OR b.nombre LIKE $like)
            GROUP BY b.id, b.nombre, b.activa, b.sorteada, s.botin_predeterminado, b.imagen_ruta
            ORDER BY b.activa DESC, b.nombre COLLATE NOCASE;
            """;
        cmd.Parameters.AddWithValue("$activa", activa.HasValue ? (object)(activa.Value ? 1 : 0) : DBNull.Value);
        cmd.Parameters.AddWithValue("$buscar", (buscar ?? "").Trim());
        cmd.Parameters.AddWithValue("$like", $"%{(buscar ?? "").Trim()}%");

        var lista = new List<BotinListItem>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(new BotinListItem
            {
                Id = reader.GetInt64(0),
                Nombre = Text(reader, 1),
                Activa = reader.IsDBNull(2) || reader.GetInt32(2) == 1,
                Sorteada = !reader.IsDBNull(3) && reader.GetInt32(3) == 1,
                Predeterminado = !reader.IsDBNull(4) && reader.GetInt32(4) == 1,
                Usos = reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
                ImagenRuta = Text(reader, 6)
            });
        }
        return lista;
    }

    public async Task<List<Botin>> GetAllAsync(bool incluirInactivos = false, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, nombre, activa, sorteada, imagen_ruta
            FROM botin
            WHERE ($todas = 1 OR COALESCE(activa, 1) = 1)
            ORDER BY nombre COLLATE NOCASE;
            """;
        cmd.Parameters.AddWithValue("$todas", incluirInactivos ? 1 : 0);
        var lista = new List<Botin>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(Map(reader));
        }
        return lista;
    }

    public async Task<Botin?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT id, nombre, activa, sorteada, imagen_ruta FROM botin WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<long> InsertAsync(Botin b, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO botin (nombre, activa, sorteada, imagen_ruta)
            VALUES ($nombre, $activa, $sorteada, $imagen);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$nombre", b.Nombre.Trim());
        cmd.Parameters.AddWithValue("$activa", b.Activa ? 1 : 0);
        cmd.Parameters.AddWithValue("$sorteada", b.Sorteada ? 1 : 0);
        cmd.Parameters.AddWithValue("$imagen", b.ImagenRuta.Trim());
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task UpdateAsync(Botin b, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            UPDATE botin SET nombre = $nombre, activa = $activa, sorteada = $sorteada,
                imagen_ruta = $imagen
            WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", b.Id);
        cmd.Parameters.AddWithValue("$nombre", b.Nombre.Trim());
        cmd.Parameters.AddWithValue("$activa", b.Activa ? 1 : 0);
        cmd.Parameters.AddWithValue("$sorteada", b.Sorteada ? 1 : 0);
        cmd.Parameters.AddWithValue("$imagen", b.ImagenRuta.Trim());
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                UPDATE settings SET botin_predeterminado = 0
                WHERE id = 1 AND botin_predeterminado = $id;
                """;
            cmd.Parameters.AddWithValue("$id", id);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM botin WHERE id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
    }

    public async Task<int> CountPartidosAsync(long botinId, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM partido WHERE botin_id = $id;";
        cmd.Parameters.AddWithValue("$id", botinId);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task SetActivaAsync(long id, bool activa, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "UPDATE botin SET activa = $activa WHERE id = $id;";
        cmd.Parameters.AddWithValue("$activa", activa ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task SetSorteadaAsync(long id, bool sorteada, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "UPDATE botin SET sorteada = $sorteada WHERE id = $id;";
        cmd.Parameters.AddWithValue("$sorteada", sorteada ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<long?> GetPredeterminadoIdAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(botin_predeterminado, 0) FROM settings WHERE id = 1;";
        object? valor = await cmd.ExecuteScalarAsync(ct);
        long id = valor is null or DBNull ? 0 : Convert.ToInt64(valor);
        return id > 0 ? id : null;
    }

    public async Task SetPredeterminadoAsync(long? botinId, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "UPDATE settings SET botin_predeterminado = $id WHERE id = 1;";
        cmd.Parameters.AddWithValue("$id", botinId ?? 0);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> CountActivosAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM botin WHERE activa = 1;";
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    private static Botin Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Nombre = Text(r, 1),
        Activa = r.IsDBNull(2) || r.GetInt32(2) == 1,
        Sorteada = !r.IsDBNull(3) && r.GetInt32(3) == 1,
        ImagenRuta = Text(r, 4)
    };

    private static string Text(SqliteDataReader r, int i) => r.IsDBNull(i) ? "" : r.GetString(i);
}