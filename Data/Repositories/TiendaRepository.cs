using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Data.Repositories;

public sealed class TiendaRepository
{
    private readonly Database _db;

    public TiendaRepository(Database db) => _db = db;

    public Task<bool> ExisteAsync(long id, CancellationToken ct = default) => _db.ExisteAsync("tienda", id, ct);

    public async Task<List<Tienda>> GetAllAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT t.id, t.nombre, t.tipo, t.url, t.direccion, t.telefono, t.whatsapp, t.instagram, t.email,
                   t.productos, t.rango_precio, t.tiene_envio, t.mercadopago, t.rating, t.favorito, t.notas,
                   COUNT(e.id), COALESCE(SUM(e.precio), 0)
            FROM tienda t
            LEFT JOIN equipamiento_historial e ON e.tienda_id = t.id
            GROUP BY t.id
            ORDER BY t.favorito DESC, t.nombre COLLATE NOCASE;
            """;
        var lista = new List<Tienda>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            lista.Add(new Tienda
            {
                Id = r.GetInt64(0),
                Nombre = r.GetString(1),
                Tipo = (TipoTienda)r.GetInt32(2),
                Url = r.GetString(3),
                Direccion = r.GetString(4),
                Telefono = r.GetString(5),
                Whatsapp = r.GetString(6),
                Instagram = r.GetString(7),
                Email = r.GetString(8),
                Productos = (ProductosTienda)r.GetInt32(9),
                RangoPrecio = (RangoPrecio)r.GetInt32(10),
                TieneEnvio = r.GetInt32(11) == 1,
                MercadoPago = r.GetInt32(12) == 1,
                Rating = r.GetInt32(13),
                Favorito = r.GetInt32(14) == 1,
                Notas = r.GetString(15),
                Compras = r.GetInt32(16),
                Gastado = r.GetInt64(17)
            });
        }
        return lista;
    }

    public async Task<long> GuardarAsync(Tienda t, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = t.Id == 0
            ? """
              INSERT INTO tienda (nombre, tipo, url, direccion, telefono, whatsapp, instagram, email, productos,
                                  rango_precio, tiene_envio, mercadopago, rating, favorito, notas)
              VALUES ($nombre, $tipo, $url, $direccion, $telefono, $whatsapp, $instagram, $email, $productos,
                      $rango, $envio, $mercadopago, $rating, $favorito, $notas);
              SELECT last_insert_rowid();
              """
            : """
              UPDATE tienda
              SET nombre = $nombre, tipo = $tipo, url = $url, direccion = $direccion, telefono = $telefono,
                  whatsapp = $whatsapp, instagram = $instagram, email = $email, productos = $productos,
                  rango_precio = $rango, tiene_envio = $envio, mercadopago = $mercadopago, rating = $rating,
                  favorito = $favorito, notas = $notas
              WHERE id = $id;
              SELECT $id;
              """;
        cmd.Parameters.AddWithValue("$id", t.Id);
        cmd.Parameters.AddWithValue("$nombre", t.Nombre);
        cmd.Parameters.AddWithValue("$tipo", (int)t.Tipo);
        cmd.Parameters.AddWithValue("$url", t.Url);
        cmd.Parameters.AddWithValue("$direccion", t.Direccion);
        cmd.Parameters.AddWithValue("$telefono", t.Telefono);
        cmd.Parameters.AddWithValue("$whatsapp", t.Whatsapp);
        cmd.Parameters.AddWithValue("$instagram", t.Instagram);
        cmd.Parameters.AddWithValue("$email", t.Email);
        cmd.Parameters.AddWithValue("$productos", (int)t.Productos);
        cmd.Parameters.AddWithValue("$rango", (int)t.RangoPrecio);
        cmd.Parameters.AddWithValue("$envio", t.TieneEnvio ? 1 : 0);
        cmd.Parameters.AddWithValue("$mercadopago", t.MercadoPago ? 1 : 0);
        cmd.Parameters.AddWithValue("$rating", t.Rating);
        cmd.Parameters.AddWithValue("$favorito", t.Favorito ? 1 : 0);
        cmd.Parameters.AddWithValue("$notas", t.Notas);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "DELETE FROM tienda WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
