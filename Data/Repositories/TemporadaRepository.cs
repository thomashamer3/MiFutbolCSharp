using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

public sealed class TemporadaRepository
{
    private const string FormatoFecha = "yyyy-MM-dd";

    private readonly Database _db;

    public TemporadaRepository(Database db) => _db = db;

    public Task<bool> ExisteAsync(string tabla, long id, CancellationToken ct = default) => _db.ExisteAsync(tabla, id, ct);

    public async Task<List<Temporada>> GetAllAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        var lista = new List<Temporada>();
        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT id, nombre, fecha_inicio, fecha_fin, COALESCE(descripcion, '')
                FROM temporada ORDER BY fecha_inicio DESC, id DESC;
                """;
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                lista.Add(new Temporada
                {
                    Id = r.GetInt64(0),
                    Nombre = r.GetString(1),
                    Inicio = Leer(r.GetString(2)),
                    Fin = Leer(r.GetString(3)),
                    Descripcion = r.GetString(4)
                });
            }
        }

        var porId = lista.ToDictionary(t => t.Id);
        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandText = "SELECT temporada_id, torneo_id FROM torneo_temporada ORDER BY torneo_id;";
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                if (porId.TryGetValue(r.GetInt64(0), out Temporada? t))
                {
                    t.TorneoIds.Add(r.GetInt64(1));
                }
            }
        }
        return lista;
    }

    public async Task<long> SaveAsync(Temporada t, bool esNueva, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        long id = t.Id;
        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = esNueva
                ? """
                  INSERT INTO temporada (nombre, anio, fecha_inicio, fecha_fin, descripcion)
                  VALUES ($nombre, $anio, $inicio, $fin, $descripcion);
                  SELECT last_insert_rowid();
                  """
                : """
                  UPDATE temporada SET nombre = $nombre, anio = $anio, fecha_inicio = $inicio,
                         fecha_fin = $fin, descripcion = $descripcion
                  WHERE id = $id;
                  """;
            cmd.Parameters.AddWithValue("$id", t.Id);
            cmd.Parameters.AddWithValue("$nombre", t.Nombre);
            cmd.Parameters.AddWithValue("$anio", t.Inicio.Year);
            cmd.Parameters.AddWithValue("$inicio", t.Inicio.ToString(FormatoFecha, CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("$fin", t.Fin.ToString(FormatoFecha, CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("$descripcion", t.Descripcion);
            if (esNueva)
            {
                id = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
            }
            else
            {
                await cmd.ExecuteNonQueryAsync(ct);
            }
        }

        await EjecutarAsync(cn, tx, "DELETE FROM torneo_temporada WHERE temporada_id = $id;", id, ct);
        foreach (long torneo in t.TorneoIds.Distinct())
        {
            await EjecutarAsync(cn, tx,
                "INSERT INTO torneo_temporada (temporada_id, torneo_id) VALUES ($id, $torneo);", id, ct, torneo);
        }
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        await EjecutarAsync(cn, tx, "DELETE FROM torneo_temporada WHERE temporada_id = $id;", id, ct);
        await EjecutarAsync(cn, tx, "DELETE FROM temporada WHERE id = $id;", id, ct);
        await tx.CommitAsync(ct);
    }

    /// <summary>Partidos propios con resultado, por año. Los goles suman solo si se cargó el marcador.</summary>
    public async Task<List<BalanceAnual>> GetBalanceAnualAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT substr(mes_anio, 1, 4), SUM(resultado = 1), SUM(resultado = 2), SUM(resultado = 3),
                   SUM(CASE WHEN goles_equipo >= 0 AND goles_rival >= 0 THEN goles_equipo ELSE 0 END),
                   SUM(CASE WHEN goles_equipo >= 0 AND goles_rival >= 0 THEN goles_rival ELSE 0 END)
            FROM partido
            WHERE resultado > 0 AND LENGTH(mes_anio) = 7
            GROUP BY 1 ORDER BY 1 DESC;
            """;
        var lista = new List<BalanceAnual>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            lista.Add(new BalanceAnual(
                r.GetString(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3), r.GetInt32(4), r.GetInt32(5)));
        }
        return lista;
    }

    private static DateTime Leer(string texto)
        => DateTime.TryParseExact(texto, FormatoFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime f)
            ? f : DateTime.Today;

    private static async Task EjecutarAsync(
        SqliteConnection cn, SqliteTransaction tx, string sql, long id, CancellationToken ct, long torneo = 0)
    {
        await using var cmd = cn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$id", id);
        cmd.Parameters.AddWithValue("$torneo", torneo);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
