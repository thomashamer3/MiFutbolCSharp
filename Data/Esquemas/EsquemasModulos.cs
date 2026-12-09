using Microsoft.Data.Sqlite;
using MiFutbolC.Infrastructure;

namespace MiFutbolC.Data.Esquemas;

/// <summary>
/// Crea las tablas de los módulos. MiFutbolC usa algunos nombres iguales con otras columnas o
/// unidades; en su base esas tablas se conservan como "&lt;tabla&gt;_mifutbolc" y se crean las propias.
/// </summary>
public static class EsquemasModulos
{
    private const string Marca = "modulos_revisados";

    private static readonly string[] Grupos =
    [
        RecordatoriosSchema.Sql, FinanzasSchema.Sql, BienestarCarreraSchema.Sql,
        EquiposTorneosSchema.Sql, AmigosSchema.Sql, ColeccionesSchema.Sql, QuimicaSchema.Sql
    ];

    private sealed record Columna(string Nombre, string Tipo, bool Requerida, bool ConDefecto, bool Clave);

    public static async Task AplicarAsync(SqliteConnection cn, CancellationToken ct = default)
    {
        await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);
        // Solo una vez por base: después, una tabla distinta es una migración propia y no se aparta.
        bool revisar = await EscalarAsync(cn, tx, $"SELECT COUNT(*) FROM schema_meta WHERE key = '{Marca}';", ct) == 0;
        foreach (string sql in Grupos)
        {
            if (revisar)
            {
                await ApartarIncompatiblesAsync(cn, tx, sql, ct);
            }

            await EjecutarAsync(cn, tx, sql, ct);
        }

        await EjecutarAsync(cn, tx, QuimicaSchema.Disparadores, ct);
        await EjecutarAsync(cn, tx, $"INSERT OR IGNORE INTO schema_meta (key, value) VALUES ('{Marca}', '1');", ct);
        await tx.CommitAsync(ct);
    }

    private static async Task ApartarIncompatiblesAsync(SqliteConnection cn, SqliteTransaction tx, string sql, CancellationToken ct)
    {
        await using var referencia = new SqliteConnection("Data Source=:memory:");
        await referencia.OpenAsync(ct);
        await EjecutarAsync(referencia, null, sql, ct);

        var existentes = new List<string>();
        bool incompatible = false;
        foreach (string tabla in await TablasAsync(referencia, null, ct))
        {
            List<Columna> actuales = await ColumnasAsync(cn, tx, tabla, ct);
            if (actuales.Count > 0)
            {
                existentes.Add(tabla);
                incompatible |= !Compatible(await ColumnasAsync(referencia, null, tabla, ct), actuales);
            }
        }

        if (!incompatible)
        {
            return;
        }

        // El grupo completo: renombrar solo el padre dejaría a las hijas apuntando a la tabla vieja.
        List<string> ocupadas = await TablasAsync(cn, tx, ct);
        foreach (string tabla in existentes)
        {
            string destino = $"{tabla}_mifutbolc";
            for (int n = 2; ocupadas.Contains(destino, StringComparer.OrdinalIgnoreCase); n++)
            {
                destino = $"{tabla}_mifutbolc{n}";
            }

            await EjecutarAsync(cn, tx, $"ALTER TABLE \"{tabla}\" RENAME TO \"{destino}\";", ct);
            Log.Info($"La tabla {tabla} de MiFutbolC se conservó como {destino}.");
        }
    }

    private static bool Compatible(List<Columna> esperadas, List<Columna> actuales)
        => esperadas.All(e => actuales.Any(a => Igual(a, e) && a.Tipo.Equals(e.Tipo, StringComparison.OrdinalIgnoreCase)))
            && actuales.All(a => esperadas.Any(e => Igual(a, e)) || !a.Requerida || a.ConDefecto || a.Clave);

    private static bool Igual(Columna a, Columna b) => a.Nombre.Equals(b.Nombre, StringComparison.OrdinalIgnoreCase);

    private static async Task<List<Columna>> ColumnasAsync(SqliteConnection cn, SqliteTransaction? tx, string tabla, CancellationToken ct)
    {
        await using var cmd = cn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT name, type, \"notnull\", dflt_value IS NOT NULL, pk FROM pragma_table_info($tabla);";
        cmd.Parameters.AddWithValue("$tabla", tabla);
        var columnas = new List<Columna>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            columnas.Add(new Columna(r.GetString(0), r.GetString(1), r.GetInt64(2) != 0, r.GetInt64(3) != 0, r.GetInt64(4) != 0));
        }

        return columnas;
    }

    private static async Task<List<string>> TablasAsync(SqliteConnection cn, SqliteTransaction? tx, CancellationToken ct)
    {
        await using var cmd = cn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
        var tablas = new List<string>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            tablas.Add(r.GetString(0));
        }

        return tablas;
    }

    private static async Task EjecutarAsync(SqliteConnection cn, SqliteTransaction? tx, string sql, CancellationToken ct)
    {
        await using var cmd = cn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task<long> EscalarAsync(SqliteConnection cn, SqliteTransaction tx, string sql, CancellationToken ct)
    {
        await using var cmd = cn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }
}
