using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

public sealed class MediaRepository
{
    private const string FormatoFecha = "yyyy-MM-dd HH:mm:ss";

    private readonly Database _db;

    public MediaRepository(Database db) => _db = db;

    public Task<bool> ExisteAsync(string tabla, long id, CancellationToken ct = default) => _db.ExisteAsync(tabla, id, ct);

    public async Task<List<Media>> GetAllAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        // entidad usa los códigos de EntidadMedia.
        cmd.CommandText = """
            SELECT m.id, m.tipo, m.titulo, m.url, m.descripcion, m.fecha,
                   CASE WHEN m.partido_id IS NOT NULL THEN 1 WHEN m.camiseta_id IS NOT NULL THEN 2
                        WHEN m.cancha_id IS NOT NULL THEN 3 WHEN m.botin_id IS NOT NULL THEN 4 ELSE 0 END,
                   COALESCE(m.partido_id, m.camiseta_id, m.cancha_id, m.botin_id),
                   COALESCE(strftime('%d/%m/%Y', p.fecha_hora) || COALESCE(' · ' || NULLIF(p.rival_nombre, ''), ''),
                            k.nombre, c.nombre, b.nombre, '')
            FROM media m
            LEFT JOIN partido  p ON p.id = m.partido_id
            LEFT JOIN camiseta k ON k.id = m.camiseta_id
            LEFT JOIN cancha   c ON c.id = m.cancha_id
            LEFT JOIN botin    b ON b.id = m.botin_id
            ORDER BY m.fecha DESC, m.id DESC;
            """;
        var lista = new List<Media>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            lista.Add(new Media
            {
                Id = r.GetInt64(0),
                Tipo = (TipoMedia)r.GetInt32(1),
                Titulo = r.GetString(2),
                Url = r.GetString(3),
                Descripcion = r.GetString(4),
                Fecha = DateTime.TryParseExact(r.GetString(5), FormatoFecha, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime fecha) ? fecha : DateTime.MinValue,
                Entidad = (EntidadMedia)r.GetInt32(6),
                EntidadId = r.IsDBNull(7) ? null : r.GetInt64(7),
                EntidadNombre = r.GetString(8)
            });
        }
        return lista;
    }

    /// <summary>Al editar conserva la fecha en que se agregó.</summary>
    public async Task<long> GuardarAsync(Media m, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = m.Id == 0
            ? """
              INSERT INTO media (tipo, titulo, url, descripcion, fecha, partido_id, camiseta_id, cancha_id, botin_id)
              VALUES ($tipo, $titulo, $url, $descripcion, $fecha, $partido, $camiseta, $cancha, $botin);
              SELECT last_insert_rowid();
              """
            : """
              UPDATE media
              SET tipo = $tipo, titulo = $titulo, url = $url, descripcion = $descripcion,
                  partido_id = $partido, camiseta_id = $camiseta, cancha_id = $cancha, botin_id = $botin
              WHERE id = $id;
              SELECT $id;
              """;
        cmd.Parameters.AddWithValue("$id", m.Id);
        cmd.Parameters.AddWithValue("$tipo", (int)m.Tipo);
        cmd.Parameters.AddWithValue("$titulo", m.Titulo);
        cmd.Parameters.AddWithValue("$url", m.Url);
        cmd.Parameters.AddWithValue("$descripcion", m.Descripcion);
        cmd.Parameters.AddWithValue("$fecha", m.Fecha.ToString(FormatoFecha, CultureInfo.InvariantCulture));
        object Si(EntidadMedia e) => m.Entidad == e && m.EntidadId is long id ? id : DBNull.Value;
        cmd.Parameters.AddWithValue("$partido", Si(EntidadMedia.Partido));
        cmd.Parameters.AddWithValue("$camiseta", Si(EntidadMedia.Camiseta));
        cmd.Parameters.AddWithValue("$cancha", Si(EntidadMedia.Cancha));
        cmd.Parameters.AddWithValue("$botin", Si(EntidadMedia.Botin));
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "DELETE FROM media WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
