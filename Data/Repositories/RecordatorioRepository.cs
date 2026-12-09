using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

public sealed class RecordatorioRepository
{
    private const string FormatoFecha = "yyyy-MM-dd";

    private const string Columnas =
        "id, titulo, nota, fecha, hora, periodicidad, fecha_fin, tematica, completado";

    private readonly Database _db;

    public RecordatorioRepository(Database db) => _db = db;

    /// <summary>Recordatorios ordenados por fecha y hora; el rango es opcional e inclusivo.</summary>
    public async Task<List<Recordatorio>> GetAllAsync(
        DateTime? desde = null, DateTime? hasta = null, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = $"""
            SELECT {Columnas} FROM recordatorio
            WHERE ($desde IS NULL OR fecha >= $desde) AND ($hasta IS NULL OR fecha <= $hasta)
            ORDER BY fecha, hora, id;
            """;
        cmd.Parameters.AddWithValue("$desde", desde.HasValue ? (object)Fecha(desde.Value) : DBNull.Value);
        cmd.Parameters.AddWithValue("$hasta", hasta.HasValue ? (object)Fecha(hasta.Value) : DBNull.Value);

        var lista = new List<Recordatorio>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(Map(reader));
        }
        return lista;
    }

    public async Task<Recordatorio?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = $"SELECT {Columnas} FROM recordatorio WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<long> InsertAsync(Recordatorio r, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO recordatorio (titulo, nota, fecha, hora, periodicidad, fecha_fin, tematica, completado)
            VALUES ($titulo, $nota, $fecha, $hora, $periodicidad, $fecha_fin, $tematica, $completado);
            SELECT last_insert_rowid();
            """;
        Parametros(cmd, r);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task<bool> UpdateAsync(Recordatorio r, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            UPDATE recordatorio SET titulo = $titulo, nota = $nota, fecha = $fecha, hora = $hora,
                periodicidad = $periodicidad, fecha_fin = $fecha_fin, tematica = $tematica,
                completado = $completado
            WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", r.Id);
        Parametros(cmd, r);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "DELETE FROM recordatorio WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> SetCompletadoAsync(long id, bool completado, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "UPDATE recordatorio SET completado = $completado WHERE id = $id;";
        cmd.Parameters.AddWithValue("$completado", completado ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", id);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task UpdateFechasAsync(
        IReadOnlyCollection<(long Id, DateTime Fecha)> cambios, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        foreach (var (id, fecha) in cambios)
        {
            await using var cmd = cn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE recordatorio SET fecha = $fecha WHERE id = $id;";
            cmd.Parameters.AddWithValue("$fecha", Fecha(fecha));
            cmd.Parameters.AddWithValue("$id", id);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    private static void Parametros(SqliteCommand cmd, Recordatorio r)
    {
        cmd.Parameters.AddWithValue("$titulo", r.Titulo);
        cmd.Parameters.AddWithValue("$nota", r.Nota);
        cmd.Parameters.AddWithValue("$fecha", Fecha(r.Fecha));
        cmd.Parameters.AddWithValue("$hora", r.Hora);
        cmd.Parameters.AddWithValue("$periodicidad", (int)r.Periodicidad);
        cmd.Parameters.AddWithValue("$fecha_fin", r.FechaFin.HasValue ? Fecha(r.FechaFin.Value) : "");
        cmd.Parameters.AddWithValue("$tematica", r.Tematica);
        cmd.Parameters.AddWithValue("$completado", r.Completado ? 1 : 0);
    }

    private static Recordatorio Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Titulo = r.GetString(1),
        Nota = r.GetString(2),
        Fecha = ParseFecha(r.GetString(3)) ?? DateTime.Today,
        Hora = r.GetString(4),
        Periodicidad = (Periodicidad)r.GetInt32(5),
        FechaFin = ParseFecha(r.GetString(6)),
        Tematica = r.GetString(7),
        Completado = r.GetInt32(8) == 1
    };

    private static string Fecha(DateTime fecha) => fecha.ToString(FormatoFecha, CultureInfo.InvariantCulture);

    private static DateTime? ParseFecha(string texto)
        => DateTime.TryParseExact(texto, FormatoFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime f)
            ? f
            : null;
}
