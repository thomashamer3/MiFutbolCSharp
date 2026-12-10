using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Data.Repositories;

public sealed class CanchaRepository
{
    private readonly Database _db;

    public CanchaRepository(Database db) => _db = db;

    public async Task<List<CanchaListItem>> GetListAsync(
        bool? activa = null, string? buscar = null, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT c.id, c.nombre, c.localidad, c.tipo_cancha_codigo, c.superficie_codigo,
                   c.techada_estado_codigo, c.precio_hora_dia_centavos, c.precio_hora_noche_centavos,
                   c.activa, COUNT(p.id) AS partidos, c.imagen_ruta
            FROM cancha c
            LEFT JOIN partido p ON p.cancha_id = c.id
            WHERE ($activa IS NULL OR COALESCE(c.activa, 1) = $activa)
              AND ($buscar = '' OR c.nombre LIKE $like OR c.localidad LIKE $like OR c.direccion LIKE $like)
            GROUP BY c.id, c.nombre, c.localidad, c.tipo_cancha_codigo, c.superficie_codigo,
                     c.techada_estado_codigo, c.precio_hora_dia_centavos, c.precio_hora_noche_centavos, c.activa,
                     c.imagen_ruta
            ORDER BY c.activa DESC, c.nombre COLLATE NOCASE;
            """;
        cmd.Parameters.AddWithValue("$activa", activa.HasValue ? (object)(activa.Value ? 1 : 0) : DBNull.Value);
        cmd.Parameters.AddWithValue("$buscar", (buscar ?? "").Trim());
        cmd.Parameters.AddWithValue("$like", $"%{(buscar ?? "").Trim()}%");

        var lista = new List<CanchaListItem>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(new CanchaListItem
            {
                Id = reader.GetInt64(0),
                Nombre = Text(reader, 1),
                Localidad = Text(reader, 2),
                TipoCancha = reader.IsDBNull(3) ? 0 : reader.GetInt32(3),
                Superficie = reader.IsDBNull(4) ? 0 : reader.GetInt32(4),
                TechadaEstado = reader.IsDBNull(5) ? 2 : reader.GetInt32(5),
                PrecioDiaCentavos = reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
                PrecioNocheCentavos = reader.IsDBNull(7) ? 0 : reader.GetInt32(7),
                Activa = reader.IsDBNull(8) || reader.GetInt32(8) == 1,
                Partidos = reader.IsDBNull(9) ? 0 : reader.GetInt32(9),
                ImagenRuta = Text(reader, 10)
            });
        }
        return lista;
    }

    public async Task<List<Cancha>> GetAllAsync(bool incluirInactivas = true, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, nombre, telefono, direccion, localidad, tipo_cancha_codigo, superficie_codigo,
                   techada_estado_codigo, tiene_iluminacion, horario_apertura_min, horario_cierre_min,
                   precio_hora_dia_centavos, precio_hora_noche_centavos, tiene_vestuarios, tiene_duchas,
                   tiene_buffet, tiene_estacionamiento, cantidad_canchas, descripcion, imagen_ruta, activa
            FROM cancha
            WHERE ($todas = 1 OR COALESCE(activa, 1) = 1)
            ORDER BY nombre COLLATE NOCASE;
            """;
        cmd.Parameters.AddWithValue("$todas", incluirInactivas ? 1 : 0);

        var lista = new List<Cancha>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(Map(reader));
        }
        return lista;
    }

    public async Task<Cancha?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, nombre, telefono, direccion, localidad, tipo_cancha_codigo, superficie_codigo,
                   techada_estado_codigo, tiene_iluminacion, horario_apertura_min, horario_cierre_min,
                   precio_hora_dia_centavos, precio_hora_noche_centavos, tiene_vestuarios, tiene_duchas,
                   tiene_buffet, tiene_estacionamiento, cantidad_canchas, descripcion, imagen_ruta, activa
            FROM cancha WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<long> InsertAsync(Cancha c, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO cancha
                (nombre, telefono, direccion, localidad, tipo_cancha_codigo, superficie_codigo, techada_estado_codigo,
                 tiene_iluminacion, horario_apertura_min, horario_cierre_min,
                 precio_hora_dia_centavos, precio_hora_noche_centavos, tiene_vestuarios, tiene_duchas,
                 tiene_buffet, tiene_estacionamiento, cantidad_canchas, descripcion, imagen_ruta, activa)
            VALUES
                ($nombre, $telefono, $direccion, $localidad, $tipo, $superficie, $techada,
                 $iluminacion, $apertura, $cierre, $precioDia, $precioNoche, $vestuarios, $duchas,
                 $buffet, $estacionamiento, $cantidad, $descripcion, $imagen, $activa);
            SELECT last_insert_rowid();
            """;
        AddParams(cmd, c);
        cmd.Parameters.AddWithValue("$activa", c.Activa ? 1 : 0);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task UpdateAsync(Cancha c, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            UPDATE cancha SET
                nombre = $nombre, telefono = $telefono, direccion = $direccion,
                localidad = $localidad, tipo_cancha_codigo = $tipo, superficie_codigo = $superficie,
                techada_estado_codigo = $techada, tiene_iluminacion = $iluminacion,
                horario_apertura_min = $apertura, horario_cierre_min = $cierre,
                precio_hora_dia_centavos = $precioDia, precio_hora_noche_centavos = $precioNoche,
                tiene_vestuarios = $vestuarios, tiene_duchas = $duchas,
                tiene_buffet = $buffet, tiene_estacionamiento = $estacionamiento,
                cantidad_canchas = $cantidad, descripcion = $descripcion,
                imagen_ruta = $imagen, activa = $activa
            WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", c.Id);
        cmd.Parameters.AddWithValue("$activa", c.Activa ? 1 : 0);
        AddParams(cmd, c);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "DELETE FROM cancha WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task ReasignarYEliminarAsync(long origenId, long destinoId, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE partido SET cancha_id = $destino WHERE cancha_id = $origen;";
            cmd.Parameters.AddWithValue("$destino", destinoId);
            cmd.Parameters.AddWithValue("$origen", origenId);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM cancha WHERE id = $id;";
            cmd.Parameters.AddWithValue("$id", origenId);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
    }

    public async Task EliminarConPartidosAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                UPDATE lesion SET partido_id = NULL
                WHERE partido_id IN (SELECT id FROM partido WHERE cancha_id = $id);
                """;
            cmd.Parameters.AddWithValue("$id", id);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM partido WHERE cancha_id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM cancha WHERE id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
    }

    public async Task<int> CountPartidosAsync(long canchaId, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM partido WHERE cancha_id = $id;";
        cmd.Parameters.AddWithValue("$id", canchaId);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task SetActivaAsync(long id, bool activa, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "UPDATE cancha SET activa = $activa WHERE id = $id;";
        cmd.Parameters.AddWithValue("$activa", activa ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> CountActivasAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM cancha WHERE activa = 1;";
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    private static void AddParams(SqliteCommand cmd, Cancha c)
    {
        cmd.Parameters.AddWithValue("$nombre", c.Nombre.Trim());
        cmd.Parameters.AddWithValue("$telefono", c.Telefono.Trim());
        cmd.Parameters.AddWithValue("$direccion", c.Direccion.Trim());
        cmd.Parameters.AddWithValue("$localidad", c.Localidad.Trim());
        cmd.Parameters.AddWithValue("$tipo", c.TipoCancha);
        cmd.Parameters.AddWithValue("$superficie", c.Superficie);
        cmd.Parameters.AddWithValue("$techada", c.TechadaEstado);
        cmd.Parameters.AddWithValue("$iluminacion", c.TieneIluminacion ? 1 : 0);
        cmd.Parameters.AddWithValue("$apertura", c.HorarioAperturaMin);
        cmd.Parameters.AddWithValue("$cierre", c.HorarioCierreMin);
        cmd.Parameters.AddWithValue("$precioDia", c.PrecioDiaCentavos);
        cmd.Parameters.AddWithValue("$precioNoche", c.PrecioNocheCentavos);
        cmd.Parameters.AddWithValue("$vestuarios", c.TieneVestuarios ? 1 : 0);
        cmd.Parameters.AddWithValue("$duchas", c.TieneDuchas ? 1 : 0);
        cmd.Parameters.AddWithValue("$buffet", c.TieneBuffet ? 1 : 0);
        cmd.Parameters.AddWithValue("$estacionamiento", c.TieneEstacionamiento ? 1 : 0);
        cmd.Parameters.AddWithValue("$cantidad", c.CantidadCanchas);
        cmd.Parameters.AddWithValue("$descripcion", c.Descripcion.Trim());
        cmd.Parameters.AddWithValue("$imagen", c.ImagenRuta.Trim());
    }

    private static Cancha Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Nombre = Text(r, 1),
        Telefono = Text(r, 2),
        Direccion = Text(r, 3),
        Localidad = Text(r, 4),
        TipoCancha = r.IsDBNull(5) ? 0 : r.GetInt32(5),
        Superficie = r.IsDBNull(6) ? 0 : r.GetInt32(6),
        TechadaEstado = r.IsDBNull(7) ? 2 : r.GetInt32(7),
        TieneIluminacion = !r.IsDBNull(8) && r.GetInt32(8) == 1,
        HorarioAperturaMin = r.IsDBNull(9) ? -1 : r.GetInt32(9),
        HorarioCierreMin = r.IsDBNull(10) ? -1 : r.GetInt32(10),
        PrecioDiaCentavos = r.IsDBNull(11) ? 0 : r.GetInt32(11),
        PrecioNocheCentavos = r.IsDBNull(12) ? 0 : r.GetInt32(12),
        TieneVestuarios = !r.IsDBNull(13) && r.GetInt32(13) == 1,
        TieneDuchas = !r.IsDBNull(14) && r.GetInt32(14) == 1,
        TieneBuffet = !r.IsDBNull(15) && r.GetInt32(15) == 1,
        TieneEstacionamiento = !r.IsDBNull(16) && r.GetInt32(16) == 1,
        CantidadCanchas = r.IsDBNull(17) ? 1 : r.GetInt32(17),
        Descripcion = Text(r, 18),
        ImagenRuta = Text(r, 19),
        Activa = r.IsDBNull(20) || r.GetInt32(20) == 1
    };

    private static string Text(SqliteDataReader r, int i) => r.IsDBNull(i) ? "" : r.GetString(i);
}