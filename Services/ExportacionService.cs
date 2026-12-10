using MiFutbolC.Data;
using System.Text.Json;

namespace MiFutbolC.Services;

/// <summary>
/// "Exportar todo" (export_all.c de MiFutbolC): vuelca las tablas de datos del
/// usuario a un único JSON legible, con una entrada por tabla.
/// </summary>
public sealed class ExportacionService
{
    // Solo datos del usuario: sin cuentas, contraseñas ni estado de sincronización.
    public static readonly IReadOnlyList<string> Tablas = ["camiseta", "cancha", "botin", "partido", "lesion", "recordatorio", "movimiento_financiero", "presupuesto_mensual",
        "bienestar_habito", "bienestar_entrenamiento", "bienestar_comida", "bienestar_dia_nutricional", "bienestar_sesion_mental", "bienestar_objetivo",
        "carrera_identidad", "carrera_partido_hito",
        "equipo", "jugador", "torneo", "equipo_torneo", "partido_torneo", "equipo_historial", "temporada", "torneo_temporada", "amigo",
        "coleccion", "inventario_item", "coleccion_inventario", "tienda", "equipamiento_historial", "media", "quimica_jugador_estadistica"];

    private static readonly JsonSerializerOptions OpcionesJson = new() { WriteIndented = true };

    private readonly Database _db;

    public ExportacionService(Database db) => _db = db;

    public async Task<int> ExportarJsonAsync(string destino, CancellationToken ct = default)
    {
        var datos = new Dictionary<string, object>
        {
            ["app"] = "MiFutbolC#",
            ["exportado"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)
        };

        int total = 0;
        await using var cn = await _db.OpenAsync(ct);
        foreach (string tabla in Tablas)
        {
            await using var cmd = cn.CreateCommand();
            cmd.CommandText = $"SELECT * FROM {tabla} ORDER BY rowid;";
            var filas = new List<Dictionary<string, object?>>();
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var fila = new Dictionary<string, object?>(reader.FieldCount);
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    fila[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                }
                filas.Add(fila);
            }
            datos[tabla] = filas;
            total += filas.Count;
        }

        await using var archivo = File.Create(destino);
        await JsonSerializer.SerializeAsync(archivo, datos, OpcionesJson, ct);
        return total;
    }
}