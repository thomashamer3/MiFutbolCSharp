using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

public sealed class ColeccionesRepository
{
    private const string FormatoFecha = "yyyy-MM-dd";

    private readonly Database _db;

    public ColeccionesRepository(Database db) => _db = db;

    public Task<bool> ExisteAsync(string tabla, long id, CancellationToken ct = default) => _db.ExisteAsync(tabla, id, ct);

    public async Task<List<Coleccion>> GetColeccionesAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT c.id, c.nombre, c.descripcion, COUNT(i.id), COALESCE(SUM(i.valor), 0)
            FROM coleccion c
            LEFT JOIN coleccion_inventario ci ON ci.coleccion_id = c.id
            LEFT JOIN inventario_item i ON i.id = ci.inventario_id
            GROUP BY c.id
            ORDER BY c.nombre COLLATE NOCASE;
            """;
        var lista = new List<Coleccion>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            lista.Add(new Coleccion
            {
                Id = r.GetInt64(0),
                Nombre = r.GetString(1),
                Descripcion = r.GetString(2),
                Items = r.GetInt32(3),
                ValorTotal = r.GetInt64(4)
            });
        }
        return lista;
    }

    public async Task<List<InventarioItem>> GetItemsAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT i.id, i.tipo, i.nombre, i.estado, i.valor, i.fecha_compra, i.camiseta_id, COALESCE(c.nombre, '')
            FROM inventario_item i
            LEFT JOIN camiseta c ON c.id = i.camiseta_id
            ORDER BY i.tipo, i.id;

            SELECT ci.inventario_id, c.id, c.nombre
            FROM coleccion_inventario ci
            JOIN coleccion c ON c.id = ci.coleccion_id
            ORDER BY c.nombre COLLATE NOCASE;
            """;
        var items = new Dictionary<long, InventarioItem>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            items.Add(r.GetInt64(0), new InventarioItem
            {
                Id = r.GetInt64(0),
                Tipo = (TipoInventario)r.GetInt32(1),
                Nombre = r.GetString(2),
                Estado = (EstadoInventario)r.GetInt32(3),
                Valor = r.GetInt64(4),
                FechaCompra = Fecha(r.GetString(5)),
                CamisetaId = r.IsDBNull(6) ? null : r.GetInt64(6),
                CamisetaNombre = r.GetString(7)
            });
        }

        await r.NextResultAsync(ct);
        while (await r.ReadAsync(ct))
        {
            if (items.TryGetValue(r.GetInt64(0), out InventarioItem? item))
            {
                item.ColeccionIds.Add(r.GetInt64(1));
                item.ColeccionesTexto += (item.ColeccionesTexto.Length > 0 ? ", " : "") + r.GetString(2);
            }
        }
        return [.. items.Values];
    }

    public async Task<long> GuardarItemAsync(InventarioItem i, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = i.Id == 0
            ? """
              INSERT INTO inventario_item (tipo, nombre, estado, valor, fecha_compra, camiseta_id)
              VALUES ($tipo, COALESCE((SELECT nombre FROM camiseta WHERE id = $camiseta), $nombre),
                      $estado, $valor, $fecha, $camiseta);
              SELECT last_insert_rowid();
              """
            : """
              UPDATE inventario_item
              SET tipo = $tipo, nombre = COALESCE((SELECT nombre FROM camiseta WHERE id = $camiseta), $nombre),
                  estado = $estado, valor = $valor, fecha_compra = $fecha, camiseta_id = $camiseta
              WHERE id = $id;
              SELECT $id;
              """;
        cmd.Parameters.AddWithValue("$id", i.Id);
        cmd.Parameters.AddWithValue("$tipo", (int)i.Tipo);
        cmd.Parameters.AddWithValue("$nombre", i.Nombre);
        cmd.Parameters.AddWithValue("$estado", (int)i.Estado);
        cmd.Parameters.AddWithValue("$valor", i.Valor);
        cmd.Parameters.AddWithValue("$fecha", Texto(i.FechaCompra));
        cmd.Parameters.AddWithValue("$camiseta", (object?)i.CamisetaId ?? DBNull.Value);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    /// <summary>Crea un ítem por cada camiseta que todavía no está en el inventario.</summary>
    public async Task<int> SincronizarCamisetasAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO inventario_item (tipo, nombre, camiseta_id)
            SELECT 1, c.nombre, c.id
            FROM camiseta c
            WHERE NOT EXISTS (SELECT 1 FROM inventario_item i WHERE i.camiseta_id = c.id);
            """;
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>Guarda la colección y deja en ella exactamente los ítems indicados.</summary>
    public async Task<long> GuardarColeccionAsync(
        Coleccion c, IReadOnlyCollection<long> itemIds, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = c.Id == 0
            ? """
              INSERT INTO coleccion (nombre, descripcion) VALUES ($nombre, $descripcion);
              SELECT last_insert_rowid();
              """
            : """
              UPDATE coleccion SET nombre = $nombre, descripcion = $descripcion WHERE id = $id;
              SELECT $id;
              """;
        cmd.Parameters.AddWithValue("$id", c.Id);
        cmd.Parameters.AddWithValue("$nombre", c.Nombre);
        cmd.Parameters.AddWithValue("$descripcion", c.Descripcion);
        long id = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));

        // Los ítems que ya estaban conservan su fecha de asociación.
        string lista = string.Join(",", itemIds);
        cmd.CommandText = $"""
            DELETE FROM coleccion_inventario WHERE coleccion_id = $coleccion AND inventario_id NOT IN ({lista});
            INSERT OR IGNORE INTO coleccion_inventario (coleccion_id, inventario_id)
            SELECT $coleccion, id FROM inventario_item WHERE id IN ({lista});
            """;
        cmd.Parameters.Clear();
        cmd.Parameters.AddWithValue("$coleccion", id);
        await cmd.ExecuteNonQueryAsync(ct);
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task<List<Equipamiento>> GetEquipamientoAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT e.id, e.tipo, e.marca, e.modelo, e.fecha_compra, e.precio, e.partidos_usados,
                   e.estado_fisico, e.rating, e.notas, e.activo, e.tienda_id, COALESCE(t.nombre, '')
            FROM equipamiento_historial e
            LEFT JOIN tienda t ON t.id = e.tienda_id
            ORDER BY e.activo DESC, e.fecha_compra DESC, e.id DESC;
            """;
        var lista = new List<Equipamiento>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            lista.Add(new Equipamiento
            {
                Id = r.GetInt64(0),
                Tipo = (TipoEquipamiento)r.GetInt32(1),
                Marca = r.GetString(2),
                Modelo = r.GetString(3),
                FechaCompra = Fecha(r.GetString(4)),
                Precio = r.GetInt64(5),
                PartidosUsados = r.GetInt32(6),
                EstadoFisico = (EstadoEquipamiento)r.GetInt32(7),
                Rating = r.GetInt32(8),
                Notas = r.GetString(9),
                Activo = r.GetInt32(10) == 1,
                TiendaId = r.IsDBNull(11) ? null : r.GetInt64(11),
                TiendaNombre = r.GetString(12)
            });
        }
        return lista;
    }

    public async Task<long> GuardarEquipamientoAsync(Equipamiento e, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = e.Id == 0
            ? """
              INSERT INTO equipamiento_historial (tipo, marca, modelo, fecha_compra, precio, partidos_usados,
                                                  estado_fisico, rating, notas, activo, tienda_id)
              VALUES ($tipo, $marca, $modelo, $fecha, $precio, $partidos, $estado, $rating, $notas, $activo, $tienda);
              SELECT last_insert_rowid();
              """
            : """
              UPDATE equipamiento_historial
              SET tipo = $tipo, marca = $marca, modelo = $modelo, fecha_compra = $fecha, precio = $precio,
                  partidos_usados = $partidos, estado_fisico = $estado, rating = $rating, notas = $notas,
                  activo = $activo, tienda_id = $tienda
              WHERE id = $id;
              SELECT $id;
              """;
        cmd.Parameters.AddWithValue("$id", e.Id);
        cmd.Parameters.AddWithValue("$tipo", (int)e.Tipo);
        cmd.Parameters.AddWithValue("$marca", e.Marca);
        cmd.Parameters.AddWithValue("$modelo", e.Modelo);
        cmd.Parameters.AddWithValue("$fecha", Texto(e.FechaCompra));
        cmd.Parameters.AddWithValue("$precio", e.Precio);
        cmd.Parameters.AddWithValue("$partidos", e.PartidosUsados);
        cmd.Parameters.AddWithValue("$estado", (int)e.EstadoFisico);
        cmd.Parameters.AddWithValue("$rating", e.Rating);
        cmd.Parameters.AddWithValue("$notas", e.Notas);
        cmd.Parameters.AddWithValue("$activo", e.Activo ? 1 : 0);
        cmd.Parameters.AddWithValue("$tienda", (object?)e.TiendaId ?? DBNull.Value);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public Task EliminarItemAsync(long id, CancellationToken ct = default) => EliminarAsync("inventario_item", id, ct);

    public Task EliminarColeccionAsync(long id, CancellationToken ct = default) => EliminarAsync("coleccion", id, ct);

    public Task EliminarEquipamientoAsync(long id, CancellationToken ct = default)
        => EliminarAsync("equipamiento_historial", id, ct);

    private async Task EliminarAsync(string tabla, long id, CancellationToken ct)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = $"DELETE FROM {tabla} WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static string Texto(DateTime? fecha) => fecha?.ToString(FormatoFecha, CultureInfo.InvariantCulture) ?? "";

    private static DateTime? Fecha(string texto)
        => DateTime.TryParseExact(texto, FormatoFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime f)
            ? f : null;
}
