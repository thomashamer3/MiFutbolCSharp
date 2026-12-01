using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

public sealed class PartidoFiltro
{
    public string? Buscar { get; set; }
    public TipoPartido? Tipo { get; set; }
    public ResultadoPartido? Resultado { get; set; }
    public long? CanchaId { get; set; }
    public long? CamisetaId { get; set; }
    public Clima? Clima { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public bool OrdenAscendente { get; set; }
}

public sealed class PartidoRepository
{
    private readonly Database _db;

    public PartidoRepository(Database db) => _db = db;

    public async Task<List<PartidoListItem>> GetListAsync(PartidoFiltro filtro, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT p.id, p.tipo_partido, p.fecha_hora, c.nombre AS cancha,
                   p.rival_nombre, p.goles, p.asistencias, p.resultado,
                   ca.nombre AS camiseta, COALESCE(b.nombre, '') AS botin,
                   p.rendimiento_general, p.precio, p.tags, p.clima,
                   p.camiseta_id, p.cancha_id, p.estado_animo
            FROM partido p
            JOIN cancha c ON c.id = p.cancha_id
            JOIN camiseta ca ON ca.id = p.camiseta_id
            LEFT JOIN botin b ON b.id = p.botin_id
            WHERE ($tipo IS NULL OR p.tipo_partido = $tipo)
              AND ($resultado IS NULL OR p.resultado = $resultado)
              AND ($cancha IS NULL OR p.cancha_id = $cancha)
              AND ($camiseta IS NULL OR p.camiseta_id = $camiseta)
              AND ($clima IS NULL OR p.clima = $clima)
              AND ($desde IS NULL OR p.fecha_hora >= $desde)
              AND ($hasta IS NULL OR p.fecha_hora <= $hasta)
              AND ($buscar = '' OR p.rival_nombre LIKE $like OR c.nombre LIKE $like
                   OR ca.nombre LIKE $like OR p.tags LIKE $like OR CAST(p.id AS TEXT) = $buscar)
            ORDER BY p.fecha_hora {{ORDEN}}, p.id {{ORDEN}};
            """;
        cmd.CommandText = cmd.CommandText.Replace("{{ORDEN}}", filtro.OrdenAscendente ? "ASC" : "DESC");
        cmd.Parameters.AddWithValue("$tipo", filtro.Tipo.HasValue ? (object)(int)filtro.Tipo.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$resultado", filtro.Resultado.HasValue ? (object)(int)filtro.Resultado.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$cancha", filtro.CanchaId.HasValue ? filtro.CanchaId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$camiseta", filtro.CamisetaId.HasValue ? filtro.CamisetaId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$clima", filtro.Clima.HasValue ? (object)(int)filtro.Clima.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$desde", filtro.Desde.HasValue
            ? (object)filtro.Desde.Value.ToString("yyyy-MM-dd 00:00", CultureInfo.InvariantCulture)
            : DBNull.Value);
        cmd.Parameters.AddWithValue("$hasta", filtro.Hasta.HasValue
            ? (object)filtro.Hasta.Value.ToString("yyyy-MM-dd 23:59", CultureInfo.InvariantCulture)
            : DBNull.Value);
        cmd.Parameters.AddWithValue("$buscar", (filtro.Buscar ?? "").Trim());
        cmd.Parameters.AddWithValue("$like", $"%{(filtro.Buscar ?? "").Trim()}%");

        var lista = new List<PartidoListItem>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(new PartidoListItem
            {
                Id = reader.GetInt64(0),
                Tipo = (TipoPartido)(reader.IsDBNull(1) ? 1 : reader.GetInt32(1)),
                FechaHora = ParseFecha(Text(reader, 2)),
                Cancha = Text(reader, 3),
                Rival = Text(reader, 4),
                Goles = reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
                Asistencias = reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
                Resultado = (ResultadoPartido)(reader.IsDBNull(7) ? 0 : reader.GetInt32(7)),
                Camiseta = Text(reader, 8),
                Botin = Text(reader, 9),
                Rendimiento = reader.IsDBNull(10) ? 0 : reader.GetInt32(10),
                PrecioCentavos = reader.IsDBNull(11) ? 0 : reader.GetInt32(11),
                Tags = Text(reader, 12),
                Clima = (Clima)(reader.IsDBNull(13) ? 0 : reader.GetInt32(13)),
                CamisetaId = reader.GetInt64(14),
                CanchaId = reader.GetInt64(15),
                EstadoAnimo = reader.IsDBNull(16) ? 0 : reader.GetInt32(16)
            });
        }
        return lista;
    }

    public async Task<Partido?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = SelectCompleto + " WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<long> InsertAsync(Partido p, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO partido
                (cancha_id, camiseta_id, botin_id, fecha_hora, mes_anio,
                 goles, asistencias, goles_detalle, asistencias_detalle, resultado,
                 goles_equipo, goles_rival, goles_en_contra, diferencia_gol,
                 rendimiento_general, cansancio, estado_animo, comentario_personal,
                 clima, dia, precio, tipo_partido, rival_nombre, tipo_rival,
                 formato_partido, posicion_jugada, minutos_jugados, intensidad,
                 estado_cancha, tarjeta, dolor_fisico, arbitraje_score,
                 rating_tecnico, rating_fisico, rating_mental,
                 lo_mejor, que_mejorar, tags, eventos_clave, atajaste_todo_el_partido)
            VALUES
                ($cancha, $camiseta, $botin, $fecha, $mes,
                 $goles, $asistencias, $golesDetalle, $asistenciasDetalle, $resultado,
                 $golesEquipo, $golesRival, $golesContra, $diferencia,
                 $rendimiento, $cansancio, $animo, $comentario,
                 $clima, $dia, $precio, $tipo, $rival, $tipoRival,
                 $formato, $posicion, $minutos, $intensidad,
                 $estadoCancha, $tarjeta, $dolor, $arbitraje,
                 $ratingTecnico, $ratingFisico, $ratingMental,
                 $loMejor, $queMejorar, $tags, $eventos, $atajaste);
            SELECT last_insert_rowid();
            """;
        AddParams(cmd, p);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task UpdateAsync(Partido p, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            UPDATE partido SET
                cancha_id = $cancha, camiseta_id = $camiseta, botin_id = $botin,
                fecha_hora = $fecha, mes_anio = $mes,
                goles = $goles, asistencias = $asistencias,
                goles_detalle = $golesDetalle, asistencias_detalle = $asistenciasDetalle,
                resultado = $resultado, goles_equipo = $golesEquipo, goles_rival = $golesRival,
                goles_en_contra = $golesContra, diferencia_gol = $diferencia,
                rendimiento_general = $rendimiento, cansancio = $cansancio, estado_animo = $animo,
                comentario_personal = $comentario, clima = $clima, dia = $dia, precio = $precio,
                tipo_partido = $tipo, rival_nombre = $rival, tipo_rival = $tipoRival,
                formato_partido = $formato, posicion_jugada = $posicion,
                minutos_jugados = $minutos, intensidad = $intensidad,
                estado_cancha = $estadoCancha, tarjeta = $tarjeta, dolor_fisico = $dolor,
                arbitraje_score = $arbitraje, rating_tecnico = $ratingTecnico,
                rating_fisico = $ratingFisico, rating_mental = $ratingMental,
                lo_mejor = $loMejor, que_mejorar = $queMejorar, tags = $tags,
                eventos_clave = $eventos, atajaste_todo_el_partido = $atajaste
            WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", p.Id);
        AddParams(cmd, p);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE lesion SET partido_id = NULL WHERE partido_id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM partido WHERE id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
    }

    public async Task<int> CountAllAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM partido;";
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task<int> CountDelMesAsync(DateTime fecha, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM partido WHERE mes_anio = $mes;";
        cmd.Parameters.AddWithValue("$mes", fecha.ToString("yyyy-MM", CultureInfo.InvariantCulture));
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    private const string SelectCompleto = """
        SELECT id, cancha_id, camiseta_id, botin_id, fecha_hora,
               goles, asistencias, goles_detalle, asistencias_detalle, resultado,
               goles_equipo, goles_rival, goles_en_contra, diferencia_gol,
               rendimiento_general, cansancio, estado_animo, comentario_personal,
               clima, dia, precio, tipo_partido, rival_nombre, tipo_rival,
               formato_partido, posicion_jugada, minutos_jugados, intensidad,
               estado_cancha, tarjeta, dolor_fisico, arbitraje_score,
               rating_tecnico, rating_fisico, rating_mental,
               lo_mejor, que_mejorar, tags, eventos_clave, atajaste_todo_el_partido
        FROM partido
        """;

    private static void AddParams(SqliteCommand cmd, Partido p)
    {
        cmd.Parameters.AddWithValue("$cancha", p.CanchaId);
        cmd.Parameters.AddWithValue("$camiseta", p.CamisetaId);
        cmd.Parameters.AddWithValue("$botin", p.BotinId.HasValue ? p.BotinId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$fecha", p.FechaHora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$mes", p.FechaHora.ToString("yyyy-MM", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$goles", p.Goles);
        cmd.Parameters.AddWithValue("$asistencias", p.Asistencias);
        cmd.Parameters.AddWithValue("$golesDetalle", p.GolesDetalle.Trim());
        cmd.Parameters.AddWithValue("$asistenciasDetalle", p.AsistenciasDetalle.Trim());
        cmd.Parameters.AddWithValue("$resultado", (int)p.Resultado);
        cmd.Parameters.AddWithValue("$golesEquipo", p.GolesEquipo);
        cmd.Parameters.AddWithValue("$golesRival", p.GolesRival);
        cmd.Parameters.AddWithValue("$golesContra", p.GolesEnContra);
        cmd.Parameters.AddWithValue("$diferencia", p.DiferenciaGol);
        cmd.Parameters.AddWithValue("$rendimiento", p.RendimientoGeneral);
        cmd.Parameters.AddWithValue("$cansancio", p.Cansancio);
        cmd.Parameters.AddWithValue("$animo", p.EstadoAnimo);
        cmd.Parameters.AddWithValue("$comentario", p.ComentarioPersonal.Trim());
        cmd.Parameters.AddWithValue("$clima", (int)p.Clima);
        cmd.Parameters.AddWithValue("$dia", (int)p.Dia);
        cmd.Parameters.AddWithValue("$precio", p.Precio);
        cmd.Parameters.AddWithValue("$tipo", (int)p.TipoPartido);
        cmd.Parameters.AddWithValue("$rival", p.RivalNombre.Trim());
        cmd.Parameters.AddWithValue("$tipoRival", p.TipoRival.Trim());
        cmd.Parameters.AddWithValue("$formato", p.FormatoPartido.Trim());
        cmd.Parameters.AddWithValue("$posicion", p.PosicionJugada.Trim());
        cmd.Parameters.AddWithValue("$minutos", p.MinutosJugados);
        cmd.Parameters.AddWithValue("$intensidad", p.Intensidad);
        cmd.Parameters.AddWithValue("$estadoCancha", (int)p.EstadoCancha);
        cmd.Parameters.AddWithValue("$tarjeta", (int)p.Tarjeta);
        cmd.Parameters.AddWithValue("$dolor", (int)p.DolorFisico);
        cmd.Parameters.AddWithValue("$arbitraje", (int)p.ArbitrajeScore);
        cmd.Parameters.AddWithValue("$ratingTecnico", p.RatingTecnico);
        cmd.Parameters.AddWithValue("$ratingFisico", p.RatingFisico);
        cmd.Parameters.AddWithValue("$ratingMental", p.RatingMental);
        cmd.Parameters.AddWithValue("$loMejor", p.LoMejor.Trim());
        cmd.Parameters.AddWithValue("$queMejorar", p.QueMejorar.Trim());
        cmd.Parameters.AddWithValue("$tags", p.Tags.Trim());
        cmd.Parameters.AddWithValue("$eventos", p.EventosClave.Trim());
        cmd.Parameters.AddWithValue("$atajaste", (int)p.AtajasteTodo);
    }

    private static Partido Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        CanchaId = r.GetInt64(1),
        CamisetaId = r.GetInt64(2),
        BotinId = r.IsDBNull(3) ? null : r.GetInt64(3),
        FechaHora = ParseFecha(Text(r, 4)),
        Goles = r.IsDBNull(5) ? 0 : r.GetInt32(5),
        Asistencias = r.IsDBNull(6) ? 0 : r.GetInt32(6),
        GolesDetalle = Text(r, 7),
        AsistenciasDetalle = Text(r, 8),
        Resultado = (ResultadoPartido)(r.IsDBNull(9) ? 0 : r.GetInt32(9)),
        GolesEquipo = r.IsDBNull(10) ? -1 : r.GetInt32(10),
        GolesRival = r.IsDBNull(11) ? -1 : r.GetInt32(11),
        GolesEnContra = r.IsDBNull(12) ? 0 : r.GetInt32(12),
        DiferenciaGol = r.IsDBNull(13) ? 0 : r.GetInt32(13),
        RendimientoGeneral = r.IsDBNull(14) ? 0 : r.GetInt32(14),
        Cansancio = r.IsDBNull(15) ? 0 : r.GetInt32(15),
        EstadoAnimo = r.IsDBNull(16) ? 0 : r.GetInt32(16),
        ComentarioPersonal = Text(r, 17),
        Clima = (Clima)(r.IsDBNull(18) ? 0 : r.GetInt32(18)),
        Dia = (FranjaHoraria)(r.IsDBNull(19) ? 0 : r.GetInt32(19)),
        Precio = r.IsDBNull(20) ? 0 : r.GetInt32(20),
        TipoPartido = (TipoPartido)(r.IsDBNull(21) ? 1 : r.GetInt32(21)),
        RivalNombre = Text(r, 22),
        TipoRival = Text(r, 23),
        FormatoPartido = Text(r, 24),
        PosicionJugada = Text(r, 25),
        MinutosJugados = r.IsDBNull(26) ? 0 : r.GetInt32(26),
        Intensidad = r.IsDBNull(27) ? 0 : r.GetInt32(27),
        EstadoCancha = (EstadoCancha)(r.IsDBNull(28) ? 0 : r.GetInt32(28)),
        Tarjeta = (Tarjeta)(r.IsDBNull(29) ? 1 : r.GetInt32(29)),
        DolorFisico = (DolorFisico)(r.IsDBNull(30) ? 0 : r.GetInt32(30)),
        ArbitrajeScore = (Arbitraje)(r.IsDBNull(31) ? 0 : r.GetInt32(31)),
        RatingTecnico = r.IsDBNull(32) ? 0 : r.GetInt32(32),
        RatingFisico = r.IsDBNull(33) ? 0 : r.GetInt32(33),
        RatingMental = r.IsDBNull(34) ? 0 : r.GetInt32(34),
        LoMejor = Text(r, 35),
        QueMejorar = Text(r, 36),
        Tags = Text(r, 37),
        EventosClave = Text(r, 38),
        AtajasteTodo = (AtajasteTodo)(r.IsDBNull(39) ? 0 : r.GetInt32(39))
    };

    private static DateTime ParseFecha(string valor)
    {
        string[] formatos = ["yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd", "dd/MM/yyyy HH:mm", "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy"];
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