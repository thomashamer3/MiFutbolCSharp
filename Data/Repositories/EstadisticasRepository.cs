using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

public sealed class EstadisticasRepository
{
    private readonly Database _db;

    public EstadisticasRepository(Database db) => _db = db;

    /// <summary>Todos los contadores del panel principal en una sola consulta y una sola conexión.</summary>
    public async Task<DashboardStats> ObtenerPanelAsync(DateTime hoy, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT
                (SELECT COUNT(*) FROM camiseta WHERE activa = 1),
                (SELECT COUNT(*) FROM cancha   WHERE activa = 1),
                (SELECT COUNT(*) FROM botin    WHERE activa = 1),
                (SELECT COUNT(*) FROM partido  WHERE mes_anio = $mes),
                (SELECT COUNT(*) FROM lesion   WHERE estado = $activa),
                (SELECT COUNT(*) FROM partido),
                (SELECT COALESCE(SUM(goles), 0) FROM partido WHERE mes_anio = $mes),
                (SELECT COALESCE(SUM(asistencias), 0) FROM partido WHERE mes_anio = $mes);
            """;
        cmd.Parameters.AddWithValue("$mes", hoy.ToString("yyyy-MM", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$activa", EstadoLesionDb.ToDb(EstadoLesion.Activa));

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        return new DashboardStats
        {
            CamisetasActivas = reader.GetInt32(0),
            CanchasActivas = reader.GetInt32(1),
            BotinesActivos = reader.GetInt32(2),
            PartidosDelMes = reader.GetInt32(3),
            LesionesActivas = reader.GetInt32(4),
            PartidosTotales = reader.GetInt32(5),
            GolesDelMes = reader.GetInt32(6),
            AsistenciasDelMes = reader.GetInt32(7)
        };
    }
}
