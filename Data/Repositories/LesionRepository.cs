using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

public sealed class LesionRepository
{
    private readonly Database _db;

    public LesionRepository(Database db) => _db = db;

    public async Task<List<LesionListItem>> GetListAsync(
        EstadoLesion? estado = null, string? buscar = null, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT l.id, l.jugador, l.tipo, l.descripcion, l.fecha,
                   COALESCE(c.nombre, '') AS camiseta, l.estado,
                   CASE WHEN p.id IS NULL THEN ''
                        ELSE p.fecha_hora || COALESCE(' · ' || NULLIF(p.rival_nombre, ''), '')
                   END AS partido,
                   COALESCE(ca.nombre, '') AS cancha, l.camiseta_id
            FROM lesion l
            LEFT JOIN camiseta c ON c.id = l.camiseta_id
            LEFT JOIN partido p ON p.id = l.partido_id
            LEFT JOIN cancha ca ON ca.id = p.cancha_id
            WHERE ($estado IS NULL OR l.estado = $estado)
              AND ($buscar = '' OR l.tipo LIKE $like OR l.descripcion LIKE $like
                   OR l.jugador LIKE $like OR c.nombre LIKE $like)
            ORDER BY l.fecha DESC, l.id DESC;
            """;
        cmd.Parameters.AddWithValue("$estado", estado.HasValue ? (object)EstadoLesionDb.ToDb(estado.Value) : DBNull.Value);
        cmd.Parameters.AddWithValue("$buscar", (buscar ?? "").Trim());
        cmd.Parameters.AddWithValue("$like", $"%{(buscar ?? "").Trim()}%");

        var lista = new List<LesionListItem>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(new LesionListItem
            {
                Id = reader.GetInt64(0),
                Jugador = Text(reader, 1),
                Tipo = Text(reader, 2),
                Descripcion = Text(reader, 3),
                Fecha = ParseFecha(Text(reader, 4)),
                Camiseta = Text(reader, 5),
                Estado = EstadoLesionDb.FromDb(Text(reader, 6)),
                Partido = Text(reader, 7),
                Cancha = Text(reader, 8),
                CamisetaId = reader.GetInt64(9)
            });
        }
        return lista;
    }

    public async Task<Lesion?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, jugador, tipo, descripcion, fecha, camiseta_id, estado, partido_id
            FROM lesion WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        return new Lesion
        {
            Id = reader.GetInt64(0),
            Jugador = Text(reader, 1),
            Tipo = Text(reader, 2),
            Descripcion = Text(reader, 3),
            Fecha = ParseFecha(Text(reader, 4)),
            CamisetaId = reader.GetInt64(5),
            Estado = EstadoLesionDb.FromDb(Text(reader, 6)),
            PartidoId = reader.IsDBNull(7) ? null : reader.GetInt64(7)
        };
    }

    public async Task<long> InsertAsync(Lesion l, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO lesion (jugador, tipo, descripcion, fecha, camiseta_id, estado, partido_id)
            VALUES ($jugador, $tipo, $descripcion, $fecha, $camiseta, $estado, $partido);
            SELECT last_insert_rowid();
            """;
        AddParams(cmd, l);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task UpdateAsync(Lesion l, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            UPDATE lesion SET
                jugador = $jugador, tipo = $tipo, descripcion = $descripcion,
                fecha = $fecha, camiseta_id = $camiseta, estado = $estado, partido_id = $partido
            WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", l.Id);
        AddParams(cmd, l);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "DELETE FROM lesion WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> CountActivasAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM lesion WHERE estado = 'ACTIVA';";
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task<bool> ExisteCamisetaAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM camiseta WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    public async Task<bool> ExistePartidoAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM partido WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    private static void AddParams(SqliteCommand cmd, Lesion l)
    {
        cmd.Parameters.AddWithValue("$jugador", l.Jugador.Trim());
        cmd.Parameters.AddWithValue("$tipo", l.Tipo.Trim());
        cmd.Parameters.AddWithValue("$descripcion", l.Descripcion.Trim());
        cmd.Parameters.AddWithValue("$fecha", l.Fecha.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$camiseta", l.CamisetaId);
        cmd.Parameters.AddWithValue("$estado", EstadoLesionDb.ToDb(l.Estado));
        cmd.Parameters.AddWithValue("$partido", l.PartidoId.HasValue ? l.PartidoId.Value : DBNull.Value);
    }

    private static DateTime ParseFecha(string valor)
    {
        string[] formatos = ["yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd", "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy HH:mm", "dd/MM/yyyy"];
        if (DateTime.TryParseExact(valor, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
        {
            return fecha;
        }

        return DateTime.TryParse(valor, CultureInfo.CurrentCulture, DateTimeStyles.None, out fecha)
            ? fecha
            : DateTime.MinValue;
    }

    private static string Text(SqliteDataReader r, int i) => r.IsDBNull(i) ? "" : r.GetString(i);
}