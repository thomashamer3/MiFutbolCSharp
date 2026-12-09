using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Torneos;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

public sealed class TorneoRepository
{
    private const string FormatoFecha = "yyyy-MM-dd";

    private readonly Database _db;

    public TorneoRepository(Database db) => _db = db;

    public Task<bool> ExisteAsync(string tabla, long id, CancellationToken ct = default) => _db.ExisteAsync(tabla, id, ct);

    public async Task<List<Torneo>> GetAllAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        // MiFutbolC guarda -1 cuando no hay equipo fijo.
        cmd.CommandText = """
            SELECT id, nombre, tipo_torneo, CASE WHEN equipo_fijo_id > 0 THEN equipo_fijo_id END, COALESCE(fase_actual, '')
            FROM torneo ORDER BY id DESC;
            """;
        var lista = new List<Torneo>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(new Torneo
            {
                Id = reader.GetInt64(0),
                Nombre = reader.GetString(1),
                Tipo = (TipoTorneo)reader.GetInt32(2),
                EquipoFijoId = reader.IsDBNull(3) ? null : reader.GetInt64(3),
                Finalizado = reader.GetString(4) == Torneo.FaseFinalizado
            });
        }
        return lista;
    }

    /// <summary>Equipos de cada torneo, por id de equipo (orden del sorteo).</summary>
    public async Task<ILookup<long, TorneoEquipo>> GetEquiposAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT et.torneo_id, e.id, e.nombre
            FROM equipo_torneo et JOIN equipo e ON e.id = et.equipo_id
            ORDER BY e.id;
            """;
        var filas = new List<(long Torneo, TorneoEquipo Equipo)>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            filas.Add((reader.GetInt64(0), new TorneoEquipo(reader.GetInt64(1), reader.GetString(2))));
        }
        return filas.ToLookup(f => f.Torneo, f => f.Equipo);
    }

    public async Task<ILookup<long, EncuentroTorneo>> GetEncuentrosAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT pt.id, pt.torneo_id, pt.equipo1_id, e1.nombre, pt.equipo2_id, e2.nombre, COALESCE(pt.fecha, ''),
                   COALESCE(pt.goles_equipo1, 0), COALESCE(pt.goles_equipo2, 0),
                   COALESCE(pt.estado, ''), COALESCE(pt.fase, '')
            FROM partido_torneo pt
            JOIN equipo e1 ON e1.id = pt.equipo1_id
            JOIN equipo e2 ON e2.id = pt.equipo2_id
            ORDER BY pt.id;
            """;
        var filas = new List<EncuentroTorneo>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            filas.Add(new EncuentroTorneo
            {
                Id = reader.GetInt64(0),
                TorneoId = reader.GetInt64(1),
                LocalId = reader.GetInt64(2),
                Local = reader.GetString(3),
                VisitanteId = reader.GetInt64(4),
                Visitante = reader.GetString(5),
                Fecha = DateTime.TryParseExact(reader.GetString(6), FormatoFecha, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime fecha) ? fecha : null,
                GolesLocal = reader.GetInt32(7),
                GolesVisitante = reader.GetInt32(8),
                Estado = Enum.TryParse(reader.GetString(9), out EstadoEncuentro estado) ? estado : EstadoEncuentro.Pendiente,
                Fase = reader.GetString(10)
            });
        }
        return filas.ToLookup(e => e.TorneoId);
    }

    /// <summary>Guarda el torneo con sus equipos. <paramref name="borrarFixture"/> descarta los partidos pendientes.</summary>
    public async Task<long> SaveAsync(
        Torneo t, IReadOnlyCollection<long> equipos, bool esNuevo, bool borrarFixture, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        long id = t.Id;
        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = esNuevo
                ? """
                  INSERT INTO torneo (nombre, tiene_equipo_fijo, equipo_fijo_id, cantidad_equipos, tipo_torneo, formato_torneo, fase_actual)
                  VALUES ($nombre, $fijo IS NOT NULL, $fijo, $cantidad, $tipo, 0, '');
                  SELECT last_insert_rowid();
                  """
                : """
                  UPDATE torneo SET nombre = $nombre, tiene_equipo_fijo = $fijo IS NOT NULL, equipo_fijo_id = $fijo,
                         cantidad_equipos = $cantidad, tipo_torneo = $tipo
                  WHERE id = $id;
                  """;
            cmd.Parameters.AddWithValue("$id", t.Id);
            cmd.Parameters.AddWithValue("$nombre", t.Nombre);
            cmd.Parameters.AddWithValue("$fijo", (object?)t.EquipoFijoId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$cantidad", equipos.Count);
            cmd.Parameters.AddWithValue("$tipo", (int)t.Tipo);
            if (esNuevo)
            {
                id = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
            }
            else
            {
                await cmd.ExecuteNonQueryAsync(ct);
            }
        }

        if (borrarFixture)
        {
            await EjecutarAsync(cn, tx, "DELETE FROM partido_torneo WHERE torneo_id = $id;", id, ct);
        }
        await EjecutarAsync(cn, tx, "DELETE FROM equipo_torneo WHERE torneo_id = $id;", id, ct);
        foreach (long equipo in equipos)
        {
            await EjecutarAsync(cn, tx, "INSERT INTO equipo_torneo (torneo_id, equipo_id) VALUES ($id, $equipo);", id, ct,
                ("$equipo", equipo));
        }
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task ReemplazarFixtureAsync(long torneoId, IEnumerable<Cruce> cruces, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        await EjecutarAsync(cn, tx, "DELETE FROM partido_torneo WHERE torneo_id = $id;", torneoId, ct);
        await InsertarAsync(cn, tx, torneoId, cruces, ct);
        await tx.CommitAsync(ct);
    }

    /// <summary>Guarda el resultado, borra las rondas que dejó sin efecto e inserta la siguiente, todo junto.</summary>
    public async Task RegistrarResultadoAsync(
        EncuentroTorneo e, IEnumerable<long> borrar, IEnumerable<Cruce> nuevos, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        await EjecutarAsync(cn, tx, """
            UPDATE partido_torneo SET goles_equipo1 = $g1, goles_equipo2 = $g2, estado = $estado, fecha = $fecha
            WHERE id = $id;
            """, e.Id, ct,
            ("$g1", e.GolesLocal), ("$g2", e.GolesVisitante), ("$estado", e.Estado.ToString()),
            ("$fecha", e.Fecha?.ToString(FormatoFecha, CultureInfo.InvariantCulture)));
        foreach (long id in borrar)
        {
            await EjecutarAsync(cn, tx, "DELETE FROM partido_torneo WHERE id = $id;", id, ct);
        }
        await InsertarAsync(cn, tx, e.TorneoId, nuevos, ct);
        await tx.CommitAsync(ct);
    }

    /// <summary>Guarda la clasificación en el historial de cada equipo (reemplaza la anterior) y cierra el torneo.</summary>
    public async Task FinalizarAsync(
        long torneoId, IEnumerable<FilaPosicion> clasificacion, DateTime fecha, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        await EjecutarAsync(cn, tx, "DELETE FROM equipo_historial WHERE torneo_id = $id;", torneoId, ct);
        foreach (FilaPosicion f in clasificacion)
        {
            await EjecutarAsync(cn, tx, """
                INSERT INTO equipo_historial (equipo_id, torneo_id, posicion_final, partidos_jugados, partidos_ganados,
                    partidos_empatados, partidos_perdidos, goles_favor, goles_contra, fecha_fin)
                VALUES ($equipo, $id, $pos, $pj, $pg, $pe, $pp, $gf, $gc, $fecha);
                """, torneoId, ct,
                ("$equipo", f.EquipoId), ("$pos", f.Posicion), ("$pj", f.Jugados), ("$pg", f.Ganados),
                ("$pe", f.Empatados), ("$pp", f.Perdidos), ("$gf", f.GolesFavor), ("$gc", f.GolesContra),
                ("$fecha", fecha.ToString(FormatoFecha, CultureInfo.InvariantCulture)));
        }
        await EjecutarAsync(cn, tx, "UPDATE torneo SET fase_actual = $fase WHERE id = $id;", torneoId, ct,
            ("$fase", Torneo.FaseFinalizado));
        await tx.CommitAsync(ct);
    }

    public async Task ReabrirAsync(long torneoId, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        await EjecutarAsync(cn, tx, "DELETE FROM equipo_historial WHERE torneo_id = $id;", torneoId, ct);
        await EjecutarAsync(cn, tx, "UPDATE torneo SET fase_actual = '' WHERE id = $id;", torneoId, ct);
        await tx.CommitAsync(ct);
    }

    public async Task DeleteAsync(long torneoId, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        // Las bases creadas por MiFutbolC no tienen ON DELETE CASCADE: se borra todo a mano.
        foreach (string tabla in new[] { "partido_torneo", "equipo_torneo", "equipo_historial", "torneo_temporada" })
        {
            await EjecutarAsync(cn, tx, $"DELETE FROM {tabla} WHERE torneo_id = $id;", torneoId, ct);
        }
        await EjecutarAsync(cn, tx, "DELETE FROM torneo WHERE id = $id;", torneoId, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<ILookup<long, HistorialTorneo>> GetHistorialAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT h.equipo_id, t.nombre, COALESCE(h.posicion_final, 0), h.partidos_jugados, h.partidos_ganados,
                   h.partidos_empatados, h.partidos_perdidos, h.goles_favor, h.goles_contra, COALESCE(h.fecha_fin, '')
            FROM equipo_historial h JOIN torneo t ON t.id = h.torneo_id
            ORDER BY h.id DESC;
            """;
        var filas = new List<(long Equipo, HistorialTorneo Fila)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            filas.Add((r.GetInt64(0), new HistorialTorneo(r.GetString(1), r.GetInt32(2), r.GetInt32(3), r.GetInt32(4),
                r.GetInt32(5), r.GetInt32(6), r.GetInt32(7), r.GetInt32(8), r.GetString(9))));
        }
        return filas.ToLookup(f => f.Equipo, f => f.Fila);
    }

    private static async Task InsertarAsync(
        SqliteConnection cn, SqliteTransaction tx, long torneoId, IEnumerable<Cruce> cruces, CancellationToken ct)
    {
        foreach (Cruce c in cruces)
        {
            await EjecutarAsync(cn, tx, """
                INSERT INTO partido_torneo (torneo_id, equipo1_id, equipo2_id, goles_equipo1, goles_equipo2, estado, fase)
                VALUES ($id, $local, $visitante, 0, 0, 'Pendiente', $fase);
                """, torneoId, ct,
                ("$local", c.LocalId), ("$visitante", c.VisitanteId), ("$fase", c.Fase));
        }
    }

    private static async Task EjecutarAsync(
        SqliteConnection cn, SqliteTransaction tx, string sql, long id, CancellationToken ct,
        params (string Nombre, object? Valor)[] parametros)
    {
        await using var cmd = cn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$id", id);
        foreach (var (nombre, valor) in parametros)
        {
            cmd.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
        }
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
