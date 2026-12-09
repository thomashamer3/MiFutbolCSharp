using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Bienestar;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

/// <summary>CRUD único para todas las secciones. Tablas y columnas salen de una lista cerrada, nunca del usuario.</summary>
public sealed class BienestarRepository
{
    private const string FormatoFecha = "yyyy-MM-dd";

    private readonly Database _db;

    public BienestarRepository(Database db) => _db = db;

    public async Task<List<RegistroBienestar>> GetAllAsync(SeccionBienestar s, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = $"""
            SELECT id, {string.Join(", ", s.Campos.Select(c => c.Clave))}
            FROM {s.Tabla} ORDER BY {s.CampoFecha} DESC, id DESC;
            """;
        var lista = new List<RegistroBienestar>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var r = new RegistroBienestar { Id = reader.GetInt64(0) };
            for (int i = 0; i < s.Campos.Count; i++)
            {
                r.Valores[s.Campos[i].Clave] = Leer(reader, i + 1, s.Campos[i].Tipo);
            }
            lista.Add(r);
        }
        return lista;
    }

    public async Task<long> InsertAsync(SeccionBienestar s, RegistroBienestar r, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        var claves = s.Campos.Select(c => c.Clave).ToList();
        cmd.CommandText = $"""
            INSERT INTO {s.Tabla} ({string.Join(", ", claves)}) VALUES ({string.Join(", ", claves.Select(c => "$" + c))});
            SELECT last_insert_rowid();
            """;
        Parametros(cmd, s, r);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task<bool> UpdateAsync(SeccionBienestar s, RegistroBienestar r, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = $"UPDATE {s.Tabla} SET {string.Join(", ", s.Campos.Select(c => $"{c.Clave} = ${c.Clave}"))} WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", r.Id);
        Parametros(cmd, s, r);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task DeleteAsync(SeccionBienestar s, long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = $"DELETE FROM {s.Tabla} WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> ExisteFechaAsync(SeccionBienestar s, DateTime fecha, long exceptoId, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = $"SELECT EXISTS(SELECT 1 FROM {s.Tabla} WHERE {s.CampoFecha} = $fecha AND id <> $id);";
        cmd.Parameters.AddWithValue("$fecha", fecha.ToString(FormatoFecha, CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$id", exceptoId);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) == 1;
    }

    private static void Parametros(SqliteCommand cmd, SeccionBienestar s, RegistroBienestar r)
    {
        foreach (CampoBienestar c in s.Campos)
        {
            cmd.Parameters.AddWithValue("$" + c.Clave, r.Valores.GetValueOrDefault(c.Clave) switch
            {
                DateTime f => f.ToString(FormatoFecha, CultureInfo.InvariantCulture),
                bool b => b ? 1 : 0,
                object valor => valor,
                null => DBNull.Value
            });
        }
    }

    private static object? Leer(SqliteDataReader r, int i, TipoCampoBienestar tipo)
    {
        if (r.IsDBNull(i))
        {
            return null;
        }

        // Sin casteos a object, el switch convertiría los números al tipo común.
        return tipo switch
        {
            TipoCampoBienestar.Fecha => DateTime.TryParseExact(r.GetString(i), FormatoFecha, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime f) ? f : DateTime.MinValue,
            TipoCampoBienestar.Entero => (object)r.GetInt32(i),
            TipoCampoBienestar.Decimal => (object)r.GetDouble(i),
            TipoCampoBienestar.Booleano => r.GetInt32(i) == 1,
            _ => r.GetString(i)
        };
    }
}
