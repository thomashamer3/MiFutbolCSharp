using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Quimica;

namespace MiFutbolC.Data.Repositories;

public sealed class QuimicaRepository
{
    private readonly Database _db;

    public QuimicaRepository(Database db) => _db = db;

    public Task<bool> ExisteAsync(long id, CancellationToken ct = default) => _db.ExisteAsync("quimica_jugador_estadistica", id, ct);

    public Task<bool> ExistePartidoAsync(long id, CancellationToken ct = default) => _db.ExisteAsync("partido", id, ct);

    public async Task<List<EstadisticaQuimica>> GetAllAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT q.id, q.partido_id, p.fecha_hora, q.jugador, q.posicion, q.goles,
                   q.asistencias_al_usuario, q.asistencias_del_usuario, q.rating, q.comentario
            FROM quimica_jugador_estadistica q
            LEFT JOIN partido p ON p.id = q.partido_id
            ORDER BY q.id DESC;
            """;
        var lista = new List<EstadisticaQuimica>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            lista.Add(new EstadisticaQuimica
            {
                Id = r.GetInt64(0),
                PartidoId = r.GetInt64(1),
                FechaTexto = r.IsDBNull(2) ? "—" : FormatearFecha(r.GetString(2)),
                Jugador = r.GetString(3),
                Posicion = r.GetString(4),
                Goles = r.GetInt32(5),
                AsistenciasAlUsuario = r.GetInt32(6),
                AsistenciasDelUsuario = r.GetInt32(7),
                Rating = r.GetInt32(8),
                Comentario = r.GetString(9)
            });
        }
        return lista;
    }

    public async Task<long> GuardarAsync(EstadisticaQuimica q, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = q.Id == 0
            ? """
              INSERT INTO quimica_jugador_estadistica
                  (partido_id, jugador, posicion, goles, asistencias_al_usuario, asistencias_del_usuario, rating, comentario)
              VALUES ($partido, $jugador, $posicion, $goles, $alUsuario, $delUsuario, $rating, $comentario);
              SELECT last_insert_rowid();
              """
            : """
              UPDATE quimica_jugador_estadistica
              SET partido_id = $partido, jugador = $jugador, posicion = $posicion, goles = $goles,
                  asistencias_al_usuario = $alUsuario, asistencias_del_usuario = $delUsuario,
                  rating = $rating, comentario = $comentario
              WHERE id = $id;
              SELECT $id;
              """;
        cmd.Parameters.AddWithValue("$id", q.Id);
        cmd.Parameters.AddWithValue("$partido", q.PartidoId);
        cmd.Parameters.AddWithValue("$jugador", q.Jugador);
        cmd.Parameters.AddWithValue("$posicion", q.Posicion);
        cmd.Parameters.AddWithValue("$goles", q.Goles);
        cmd.Parameters.AddWithValue("$alUsuario", q.AsistenciasAlUsuario);
        cmd.Parameters.AddWithValue("$delUsuario", q.AsistenciasDelUsuario);
        cmd.Parameters.AddWithValue("$rating", q.Rating);
        cmd.Parameters.AddWithValue("$comentario", q.Comentario);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "DELETE FROM quimica_jugador_estadistica WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// Duplas por partido: los pares de jugadores de un mismo equipo asignado al partido, más el
    /// usuario con cada compañero cargado a mano (una vez por partido).
    /// </summary>
    public async Task<List<DuplaPartido>> GetDuplasAsync(string nombreUsuario, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT j1.nombre, j2.nombre, p.resultado, e.partido_id
            FROM equipo e
            JOIN partido p ON p.id = e.partido_id
            JOIN jugador j1 ON j1.equipo_id = e.id
            JOIN jugador j2 ON j2.equipo_id = e.id AND j1.id < j2.id
            UNION ALL
            SELECT DISTINCT $usuario, q.jugador, p.resultado, q.partido_id
            FROM quimica_jugador_estadistica q
            JOIN partido p ON p.id = q.partido_id
            WHERE q.jugador <> '';
            """;
        cmd.Parameters.AddWithValue("$usuario", nombreUsuario);
        var lista = new List<DuplaPartido>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            lista.Add(new DuplaPartido(r.GetString(0), r.GetString(1), (ResultadoPartido)(r.IsDBNull(2) ? 0 : r.GetInt32(2))));
        }
        return lista;
    }

    // La fecha del partido se guarda como "yyyy-MM-dd HH:mm"; la grilla la muestra como el resto de la app.
    private static string FormatearFecha(string valor)
        => DateTime.TryParse(valor, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime fecha)
            ? fecha.ToString("dd/MM/yyyy HH:mm")
            : valor;
}
