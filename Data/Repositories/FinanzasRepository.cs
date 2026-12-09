using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

public sealed class FinanzasRepository
{
    private const string FormatoFecha = "yyyy-MM-dd";

    private readonly Database _db;

    public FinanzasRepository(Database db) => _db = db;

    public async Task<List<MovimientoFinanciero>> GetAllAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, fecha, tipo, categoria, descripcion, monto, item
            FROM movimiento_financiero
            ORDER BY fecha DESC, id DESC;
            """;
        var lista = new List<MovimientoFinanciero>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(Map(reader));
        }
        return lista;
    }

    public async Task<MovimientoFinanciero?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, fecha, tipo, categoria, descripcion, monto, item
            FROM movimiento_financiero WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<long> InsertAsync(MovimientoFinanciero m, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO movimiento_financiero (fecha, tipo, categoria, descripcion, monto, item)
            VALUES ($fecha, $tipo, $categoria, $descripcion, $monto, $item);
            SELECT last_insert_rowid();
            """;
        Parametros(cmd, m);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task<bool> UpdateAsync(MovimientoFinanciero m, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            UPDATE movimiento_financiero
            SET fecha = $fecha, tipo = $tipo, categoria = $categoria,
                descripcion = $descripcion, monto = $monto, item = $item
            WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", m.Id);
        Parametros(cmd, m);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "DELETE FROM movimiento_financiero WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>Gasto en canchas derivado de partido.precio (centavos), por mes yyyy-MM.</summary>
    public async Task<Dictionary<string, long>> GetGastoCanchasPorMesAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT mes_anio, SUM(precio)
            FROM partido
            WHERE precio > 0 AND LENGTH(mes_anio) = 7
            GROUP BY mes_anio;
            """;
        var porMes = new Dictionary<string, long>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            porMes[reader.GetString(0)] = reader.GetInt64(1);
        }
        return porMes;
    }

    public async Task<PresupuestoMensual?> GetPresupuestoAsync(string mesAnio, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, mes_anio, presupuesto_total, limite_gasto, alertas
            FROM presupuesto_mensual WHERE mes_anio = $mes;
            """;
        cmd.Parameters.AddWithValue("$mes", mesAnio);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        return new PresupuestoMensual
        {
            Id = reader.GetInt64(0),
            MesAnio = reader.GetString(1),
            PresupuestoTotal = reader.GetInt64(2),
            LimiteGasto = reader.GetInt64(3),
            Alertas = reader.GetInt32(4) == 1
        };
    }

    /// <summary>Crea el presupuesto del mes o lo actualiza si ya existe (mes_anio es único).</summary>
    public async Task UpsertPresupuestoAsync(PresupuestoMensual p, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO presupuesto_mensual (mes_anio, presupuesto_total, limite_gasto, alertas, creado, modificado)
            VALUES ($mes, $total, $limite, $alertas, $ahora, $ahora)
            ON CONFLICT(mes_anio) DO UPDATE SET
                presupuesto_total = excluded.presupuesto_total,
                limite_gasto = excluded.limite_gasto,
                alertas = excluded.alertas,
                modificado = excluded.modificado;
            """;
        cmd.Parameters.AddWithValue("$mes", p.MesAnio);
        cmd.Parameters.AddWithValue("$total", p.PresupuestoTotal);
        cmd.Parameters.AddWithValue("$limite", p.LimiteGasto);
        cmd.Parameters.AddWithValue("$alertas", p.Alertas ? 1 : 0);
        cmd.Parameters.AddWithValue("$ahora", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static void Parametros(SqliteCommand cmd, MovimientoFinanciero m)
    {
        cmd.Parameters.AddWithValue("$fecha", m.Fecha.ToString(FormatoFecha, CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$tipo", (int)m.Tipo);
        cmd.Parameters.AddWithValue("$categoria", (int)m.Categoria);
        cmd.Parameters.AddWithValue("$descripcion", m.Descripcion);
        cmd.Parameters.AddWithValue("$monto", m.Monto);
        cmd.Parameters.AddWithValue("$item", m.Item);
    }

    private static MovimientoFinanciero Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Fecha = DateTime.TryParseExact(r.GetString(1), FormatoFecha, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out DateTime fecha) ? fecha : DateTime.MinValue,
        Tipo = (TipoMovimiento)r.GetInt32(2),
        Categoria = (CategoriaFinanciera)r.GetInt32(3),
        Descripcion = r.GetString(4),
        Monto = r.GetInt64(5),
        Item = r.GetString(6)
    };
}
