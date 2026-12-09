using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Data.Repositories;

public sealed class EquipoRepository
{
    private readonly Database _db;

    public EquipoRepository(Database db) => _db = db;

    public Task<bool> ExisteAsync(string tabla, long id, CancellationToken ct = default) => _db.ExisteAsync(tabla, id, ct);

    /// <summary>Todos los equipos con su plantel, ordenados por nombre.</summary>
    public async Task<List<Equipo>> GetAllAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        var equipos = new List<Equipo>();
        await using (var cmd = cn.CreateCommand())
        {
            // MiFutbolC guarda -1 cuando no hay partido asignado.
            cmd.CommandText = """
                SELECT id, nombre, tipo, tipo_futbol, CASE WHEN partido_id > 0 THEN partido_id END,
                       COALESCE(activa, 1), COALESCE(imagen_ruta, '')
                FROM equipo ORDER BY nombre COLLATE NOCASE, id;
                """;
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                equipos.Add(new Equipo
                {
                    Id = reader.GetInt64(0),
                    Nombre = reader.GetString(1),
                    Tipo = (TipoEquipo)reader.GetInt32(2),
                    TipoFutbol = (TipoFutbol)reader.GetInt32(3),
                    PartidoId = reader.IsDBNull(4) ? null : reader.GetInt64(4),
                    Activa = reader.GetInt32(5) == 1,
                    ImagenRuta = reader.GetString(6)
                });
            }
        }

        var porId = equipos.ToDictionary(e => e.Id);
        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandText = "SELECT equipo_id, nombre, numero, posicion, es_capitan FROM jugador ORDER BY numero, id;";
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                if (porId.TryGetValue(reader.GetInt64(0), out Equipo? equipo))
                {
                    equipo.Jugadores.Add(new Jugador
                    {
                        Nombre = reader.GetString(1),
                        Numero = reader.GetInt32(2),
                        Posicion = (PosicionJugador)reader.GetInt32(3),
                        EsCapitan = reader.GetInt32(4) == 1
                    });
                }
            }
        }
        return equipos;
    }

    /// <summary>Guarda cabecera y plantel juntos: o entra todo o no entra nada.</summary>
    public async Task<long> SaveAsync(Equipo e, int numJugadores, bool esNuevo, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        long id = e.Id;
        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = esNuevo
                ? """
                  INSERT INTO equipo (nombre, tipo, tipo_futbol, num_jugadores, partido_id, activa, imagen_ruta)
                  VALUES ($nombre, $tipo, $futbol, $num, $partido, $activa, $imagen);
                  SELECT last_insert_rowid();
                  """
                : """
                  UPDATE equipo SET nombre = $nombre, tipo = $tipo, tipo_futbol = $futbol, num_jugadores = $num,
                         partido_id = $partido, activa = $activa, imagen_ruta = $imagen
                  WHERE id = $id;
                  """;
            cmd.Parameters.AddWithValue("$id", e.Id);
            cmd.Parameters.AddWithValue("$nombre", e.Nombre);
            cmd.Parameters.AddWithValue("$tipo", (int)e.Tipo);
            cmd.Parameters.AddWithValue("$futbol", (int)e.TipoFutbol);
            cmd.Parameters.AddWithValue("$num", numJugadores);
            cmd.Parameters.AddWithValue("$partido", (object?)e.PartidoId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$activa", e.Activa ? 1 : 0);
            cmd.Parameters.AddWithValue("$imagen", e.ImagenRuta);
            if (esNuevo)
            {
                id = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
            }
            else
            {
                await cmd.ExecuteNonQueryAsync(ct);
            }
        }

        // Ninguna tabla apunta a jugador: reescribir el plantel evita choques al intercambiar dorsales.
        await EjecutarAsync(cn, tx, "DELETE FROM jugador WHERE equipo_id = $id;", id, ct);
        foreach (Jugador j in e.Jugadores)
        {
            await using var cmd = cn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO jugador (equipo_id, nombre, numero, posicion, es_capitan)
                VALUES ($equipo, $nombre, $numero, $posicion, $capitan);
                """;
            cmd.Parameters.AddWithValue("$equipo", id);
            cmd.Parameters.AddWithValue("$nombre", j.Nombre);
            cmd.Parameters.AddWithValue("$numero", j.Numero);
            cmd.Parameters.AddWithValue("$posicion", (int)j.Posicion);
            cmd.Parameters.AddWithValue("$capitan", j.EsCapitan ? 1 : 0);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
        return id;
    }

    public async Task SetActivaAsync(long id, bool activa, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "UPDATE equipo SET activa = $activa WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.Parameters.AddWithValue("$activa", activa ? 1 : 0);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>Participa en algún torneo: borrarlo rompería su fixture o su historial.</summary>
    public async Task<bool> TieneTorneosAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT EXISTS (SELECT 1 FROM equipo_torneo WHERE equipo_id = $id)
                OR EXISTS (SELECT 1 FROM partido_torneo WHERE equipo1_id = $id OR equipo2_id = $id)
                OR EXISTS (SELECT 1 FROM equipo_historial WHERE equipo_id = $id);
            """;
        cmd.Parameters.AddWithValue("$id", id);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) == 1;
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        // Las bases creadas por MiFutbolC no tienen ON DELETE CASCADE: se borra el plantel a mano.
        await EjecutarAsync(cn, tx, "DELETE FROM jugador WHERE equipo_id = $id;", id, ct);
        await EjecutarAsync(cn, tx, "DELETE FROM equipo WHERE id = $id;", id, ct);
        await tx.CommitAsync(ct);
    }

    private static async Task EjecutarAsync(
        SqliteConnection cn, SqliteTransaction tx, string sql, long id, CancellationToken ct)
    {
        await using var cmd = cn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
