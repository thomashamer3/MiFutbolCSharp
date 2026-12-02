using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;

namespace MiFutbolC.Data.Repositories;

public sealed class AmigoRepository
{
    private const string Columnas =
        "id, nombre, posicion, goles, asistencias, partidos, mejor_rendimiento, notas";

    private readonly Database _db;

    public AmigoRepository(Database db) => _db = db;

    public async Task<List<Amigo>> GetAllAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = $"SELECT {Columnas} FROM amigo ORDER BY id;";
        var lista = new List<Amigo>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(Map(reader));
        }
        return lista;
    }

    public async Task<Amigo?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = $"SELECT {Columnas} FROM amigo WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<long> InsertAsync(Amigo a, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO amigo (nombre, posicion, goles, asistencias, partidos, mejor_rendimiento, notas)
            VALUES ($nombre, $posicion, $goles, $asistencias, $partidos, $mejor, $notas);
            SELECT last_insert_rowid();
            """;
        Parametros(cmd, a);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    /// <summary>Devuelve false si el amigo ya no existe.</summary>
    public async Task<bool> UpdateAsync(Amigo a, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            UPDATE amigo SET nombre = $nombre, posicion = $posicion, goles = $goles, asistencias = $asistencias,
                partidos = $partidos, mejor_rendimiento = $mejor, notas = $notas
            WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", a.Id);
        Parametros(cmd, a);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "DELETE FROM amigo WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static void Parametros(SqliteCommand cmd, Amigo a)
    {
        cmd.Parameters.AddWithValue("$nombre", a.Nombre);
        cmd.Parameters.AddWithValue("$posicion", a.Posicion);
        cmd.Parameters.AddWithValue("$goles", a.Goles);
        cmd.Parameters.AddWithValue("$asistencias", a.Asistencias);
        cmd.Parameters.AddWithValue("$partidos", a.Partidos);
        cmd.Parameters.AddWithValue("$mejor", a.MejorRendimiento);
        cmd.Parameters.AddWithValue("$notas", a.Notas);
    }

    private static Amigo Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Nombre = r.GetString(1),
        Posicion = r.GetString(2),
        Goles = r.GetInt32(3),
        Asistencias = r.GetInt32(4),
        Partidos = r.GetInt32(5),
        MejorRendimiento = r.GetInt32(6),
        Notas = r.GetString(7)
    };
}
