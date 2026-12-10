using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.ViewModels;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

public sealed class CamisetaRepository
{
    private readonly Database _db;

    public CamisetaRepository(Database db) => _db = db;

    public async Task<List<CamisetaListItem>> GetListAsync(
        bool? activa = null, string? buscar = null, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT c.id, c.nombre, c.marca, c.temporada, c.estado_fisico, c.activa,
                   COUNT(p.id) AS partidos,
                   COALESCE(SUM(p.goles), 0) AS goles,
                   COALESCE(SUM(CASE WHEN p.resultado = 1 THEN 1 ELSE 0 END), 0) AS victorias,
                   c.imagen_ruta
            FROM camiseta c
            LEFT JOIN partido p ON p.camiseta_id = c.id
            WHERE ($activa IS NULL OR COALESCE(c.activa, 1) = $activa)
              AND ($buscar = '' OR c.nombre LIKE $like OR c.marca LIKE $like OR c.temporada LIKE $like)
            GROUP BY c.id, c.nombre, c.marca, c.temporada, c.estado_fisico, c.activa, c.imagen_ruta
            ORDER BY c.activa DESC, c.nombre COLLATE NOCASE;
            """;
        cmd.Parameters.AddWithValue("$activa", activa.HasValue ? (object)(activa.Value ? 1 : 0) : DBNull.Value);
        cmd.Parameters.AddWithValue("$buscar", (buscar ?? "").Trim());
        cmd.Parameters.AddWithValue("$like", $"%{(buscar ?? "").Trim()}%");

        var lista = new List<CamisetaListItem>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(new CamisetaListItem
            {
                Id = reader.GetInt64(0),
                Nombre = Text(reader, 1),
                Marca = Text(reader, 2),
                Temporada = Text(reader, 3),
                EstadoFisico = Text(reader, 4),
                Activa = reader.IsDBNull(5) || reader.GetInt32(5) == 1,
                Partidos = reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
                Goles = reader.IsDBNull(7) ? 0 : reader.GetInt64(7),
                Victorias = reader.IsDBNull(8) ? 0 : reader.GetInt32(8),
                ImagenRuta = Text(reader, 9)
            });
        }
        return lista;
    }

    public async Task<List<Camiseta>> GetAllAsync(bool incluirInactivas = false, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, nombre, color_principal, color_secundario, marca, modelo,
                   temporada, estado_fisico, fecha_compra, costo_centavos,
                   observaciones, proveedor, fue_regalo, regalo_de, imagen_ruta, activa
            FROM camiseta
            WHERE ($todas = 1 OR COALESCE(activa, 1) = 1)
            ORDER BY nombre COLLATE NOCASE;
            """;
        cmd.Parameters.AddWithValue("$todas", incluirInactivas ? 1 : 0);

        var lista = new List<Camiseta>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(Map(reader));
        }
        return lista;
    }

    public async Task<Camiseta?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, nombre, color_principal, color_secundario, marca, modelo,
                   temporada, estado_fisico, fecha_compra, costo_centavos,
                   observaciones, proveedor, fue_regalo, regalo_de, imagen_ruta, activa
            FROM camiseta WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<long> InsertAsync(Camiseta c, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO camiseta
                (nombre, color_principal, color_secundario, marca, modelo, temporada,
                 estado_fisico, fecha_compra, costo_centavos, observaciones, proveedor,
                 fue_regalo, regalo_de, imagen_ruta, activa)
            VALUES
                ($nombre, $color1, $color2, $marca, $modelo, $temporada,
                 $estado, $fechaCompra, $costo, $obs, $proveedor,
                 $regalo, $regaloDe, $imagen, $activa);
            SELECT last_insert_rowid();
            """;
        AddParams(cmd, c);
        cmd.Parameters.AddWithValue("$activa", c.Activa ? 1 : 0);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task UpdateAsync(Camiseta c, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            UPDATE camiseta SET
                nombre = $nombre,
                color_principal = $color1,
                color_secundario = $color2,
                marca = $marca,
                modelo = $modelo,
                temporada = $temporada,
                estado_fisico = $estado,
                fecha_compra = $fechaCompra,
                costo_centavos = $costo,
                observaciones = $obs,
                proveedor = $proveedor,
                fue_regalo = $regalo,
                regalo_de = $regaloDe,
                imagen_ruta = $imagen,
                activa = $activa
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
        cmd.CommandText = "DELETE FROM camiseta WHERE id = $id;";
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
            cmd.CommandText = "UPDATE partido SET camiseta_id = $destino WHERE camiseta_id = $origen;";
            cmd.Parameters.AddWithValue("$destino", destinoId);
            cmd.Parameters.AddWithValue("$origen", origenId);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "UPDATE lesion SET camiseta_id = $destino WHERE camiseta_id = $origen;";
            cmd.Parameters.AddWithValue("$destino", destinoId);
            cmd.Parameters.AddWithValue("$origen", origenId);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM camiseta WHERE id = $id;";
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
                DELETE FROM lesion
                WHERE camiseta_id = $id
                   OR partido_id IN (SELECT id FROM partido WHERE camiseta_id = $id);
                """;
            cmd.Parameters.AddWithValue("$id", id);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM partido WHERE camiseta_id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM camiseta WHERE id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
    }

    public async Task<int> CountPartidosAsync(long camisetaId, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM partido WHERE camiseta_id = $id;";
        cmd.Parameters.AddWithValue("$id", camisetaId);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task<int> CountLesionesAsync(long camisetaId, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM lesion WHERE camiseta_id = $id;";
        cmd.Parameters.AddWithValue("$id", camisetaId);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task SetActivaAsync(long id, bool activa, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "UPDATE camiseta SET activa = $activa WHERE id = $id;";
        cmd.Parameters.AddWithValue("$activa", activa ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> CountActivasAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM camiseta WHERE activa = 1;";
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    private static void AddParams(SqliteCommand cmd, Camiseta c)
    {
        cmd.Parameters.AddWithValue("$nombre", c.Nombre.Trim());
        cmd.Parameters.AddWithValue("$color1", c.ColorPrincipal.Trim());
        cmd.Parameters.AddWithValue("$color2", c.ColorSecundario.Trim());
        cmd.Parameters.AddWithValue("$marca", c.Marca.Trim());
        cmd.Parameters.AddWithValue("$modelo", c.Modelo.Trim());
        cmd.Parameters.AddWithValue("$temporada", c.Temporada.Trim());
        cmd.Parameters.AddWithValue("$estado", c.EstadoFisico.Trim());
        cmd.Parameters.AddWithValue("$fechaCompra", c.FechaCompra?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "");
        cmd.Parameters.AddWithValue("$costo", c.CostoCentavos);
        cmd.Parameters.AddWithValue("$obs", c.Observaciones.Trim());
        cmd.Parameters.AddWithValue("$proveedor", c.Proveedor.Trim());
        cmd.Parameters.AddWithValue("$regalo", c.FueRegalo ? 1 : 0);
        cmd.Parameters.AddWithValue("$regaloDe", c.RegaloDe.Trim());
        cmd.Parameters.AddWithValue("$imagen", c.ImagenRuta.Trim());
    }

    private static Camiseta Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Nombre = Text(r, 1),
        ColorPrincipal = Text(r, 2),
        ColorSecundario = Text(r, 3),
        Marca = Text(r, 4),
        Modelo = Text(r, 5),
        Temporada = Text(r, 6),
        EstadoFisico = Text(r, 7),
        FechaCompra = FechaOpcional(Text(r, 8)),
        CostoCentavos = r.IsDBNull(9) ? 0 : r.GetInt32(9),
        Observaciones = Text(r, 10),
        Proveedor = Text(r, 11),
        FueRegalo = !r.IsDBNull(12) && r.GetInt32(12) == 1,
        RegaloDe = Text(r, 13),
        ImagenRuta = Text(r, 14),
        Activa = r.IsDBNull(15) || r.GetInt32(15) == 1
    };

    private static DateOnly? FechaOpcional(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        if (DateOnly.TryParseExact(valor, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
        {
            return fecha;
        }

        return DateOnly.TryParse(valor, CultureInfo.CurrentCulture, DateTimeStyles.None, out fecha) ? fecha : null;
    }

    private static string Text(SqliteDataReader r, int i) => r.IsDBNull(i) ? "" : r.GetString(i);
}