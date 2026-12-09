using MiFutbolC.Domain.Entities;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

public sealed class CarreraRepository
{
    private readonly Database _db;

    public CarreraRepository(Database db) => _db = db;

    public Task<bool> ExisteAsync(string tabla, long id, CancellationToken ct = default) => _db.ExisteAsync(tabla, id, ct);

    private static string Ahora => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    public async Task<CarreraIdentidad?> GetIdentidadAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT nombre, edad, pie_habil, posiciones, altura_cm, peso_kg, estilo, dorsal_favorito, objetivos, historia
            FROM carrera_identidad WHERE id = 1;
            """;
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return !await r.ReadAsync(ct) ? null : new CarreraIdentidad
        {
            Nombre = r.GetString(0),
            Edad = r.GetInt32(1),
            PieHabil = r.GetString(2),
            Posiciones = r.GetString(3),
            AlturaCm = r.IsDBNull(4) ? null : r.GetDouble(4),
            PesoKg = r.IsDBNull(5) ? null : r.GetDouble(5),
            Estilo = r.GetString(6),
            Dorsal = r.GetInt32(7),
            Objetivos = r.GetString(8),
            Historia = r.GetString(9)
        };
    }

    public async Task GuardarIdentidadAsync(CarreraIdentidad i, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT OR REPLACE INTO carrera_identidad
                (id, nombre, edad, pie_habil, posiciones, altura_cm, peso_kg, estilo, dorsal_favorito, objetivos, historia, updated_at)
            VALUES (1, $nombre, $edad, $pie, $posiciones, $altura, $peso, $estilo, $dorsal, $objetivos, $historia, $ahora);
            """;
        cmd.Parameters.AddWithValue("$nombre", i.Nombre);
        cmd.Parameters.AddWithValue("$edad", i.Edad);
        cmd.Parameters.AddWithValue("$pie", i.PieHabil);
        cmd.Parameters.AddWithValue("$posiciones", i.Posiciones);
        cmd.Parameters.AddWithValue("$altura", (object?)i.AlturaCm ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$peso", (object?)i.PesoKg ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$estilo", i.Estilo);
        cmd.Parameters.AddWithValue("$dorsal", i.Dorsal);
        cmd.Parameters.AddWithValue("$objetivos", i.Objetivos);
        cmd.Parameters.AddWithValue("$historia", i.Historia);
        cmd.Parameters.AddWithValue("$ahora", Ahora);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<List<HitoCarrera>> GetHitosAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT id, partido_id, tipo_hito, nota FROM carrera_partido_hito;";
        var lista = new List<HitoCarrera>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            lista.Add(new HitoCarrera { Id = r.GetInt64(0), PartidoId = r.GetInt64(1), Tipo = r.GetString(2), Nota = r.GetString(3) });
        }
        return lista;
    }

    public async Task<bool> ExisteHitoAsync(long partidoId, long exceptoId, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT EXISTS(SELECT 1 FROM carrera_partido_hito WHERE partido_id = $partido AND id <> $id);";
        cmd.Parameters.AddWithValue("$partido", partidoId);
        cmd.Parameters.AddWithValue("$id", exceptoId);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) == 1;
    }

    /// <summary>Inserta el hito, o lo actualiza si ya tiene id.</summary>
    public async Task<long> GuardarHitoAsync(HitoCarrera h, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = h.Id == 0
            ? """
              INSERT INTO carrera_partido_hito (partido_id, tipo_hito, nota, created_at) VALUES ($partido, $tipo, $nota, $ahora);
              SELECT last_insert_rowid();
              """
            : """
              UPDATE carrera_partido_hito SET partido_id = $partido, tipo_hito = $tipo, nota = $nota WHERE id = $id;
              SELECT $id;
              """;
        cmd.Parameters.AddWithValue("$id", h.Id);
        cmd.Parameters.AddWithValue("$partido", h.PartidoId);
        cmd.Parameters.AddWithValue("$tipo", h.Tipo);
        cmd.Parameters.AddWithValue("$nota", h.Nota);
        cmd.Parameters.AddWithValue("$ahora", Ahora);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task EliminarHitoAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "DELETE FROM carrera_partido_hito WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
