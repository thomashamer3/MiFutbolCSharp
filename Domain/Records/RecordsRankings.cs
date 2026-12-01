using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Domain.Records;

/// <summary>Rendimiento promedio (2 decimales) de una combinación cancha + camiseta.</summary>
public sealed record CombinacionRendimiento(string Cancha, string Camiseta, double Promedio, int Partidos);

public sealed record TemporadaRendimiento(int Anio, double Promedio, int Partidos);

/// <summary>Partidos seguidos que cumplen una condición; fechas null si no hubo racha.</summary>
public sealed record RachaPartidos(int Partidos, DateTime? Inicio, DateTime? Fin);

public sealed record RankingCamiseta(string Camiseta, int Partidos, int Victorias, int Empates, int Derrotas)
{
    public double PorcentajeVictorias => Partidos == 0 ? 0 : Victorias * 100.0 / Partidos;
}

public sealed class ResumenRecords
{
    public PartidoListItem? MasGoles { get; init; }
    public PartidoListItem? MasAsistencias { get; init; }
    public PartidoListItem? MejorContribucion { get; init; }
    public PartidoListItem? MejorRendimiento { get; init; }
    public PartidoListItem? PeorRendimiento { get; init; }
    public CombinacionRendimiento? MejorCombinacion { get; init; }
    public CombinacionRendimiento? PeorCombinacion { get; init; }
    public TemporadaRendimiento? MejorTemporada { get; init; }
    public TemporadaRendimiento? PeorTemporada { get; init; }
    public int PartidosSinGoles { get; init; }
    public int PartidosSinAsistencias { get; init; }
    public RachaPartidos MejorRachaGoleadora { get; init; } = new(0, null, null);
    public RachaPartidos PeorRachaSinGoles { get; init; } = new(0, null, null);
    public IReadOnlyList<PartidoListItem> Top5 { get; init; } = [];
    public IReadOnlyList<RankingCamiseta> RankingCamisetas { get; init; } = [];

    /// <summary>Combinaciones cancha + camiseta de mejor a peor rendimiento.</summary>
    public IReadOnlyList<CombinacionRendimiento> Combinaciones { get; init; } = [];

    /// <summary>Temporadas en orden cronológico.</summary>
    public IReadOnlyList<TemporadaRendimiento> Temporadas { get; init; } = [];
}

/// <summary>
/// Récords y rankings (records_rankings.c de MiFutbolC), en memoria sobre el
/// listado de partidos. El rendimiento 0 es "sin calificar": no entra en
/// promedios ni en el mejor/peor partido. Los récords de goles, asistencias y
/// goles + asistencias exigen al menos 1 y desempatan por la fecha más reciente.
/// </summary>
public static class RecordsRankings
{
    public const int TopPartidos = 5;

    public static ResumenRecords Calcular(IReadOnlyList<PartidoListItem> partidos)
    {
        var cronologico = partidos.OrderBy(p => p.FechaHora).ThenBy(p => p.Id).ToList();
        var calificados = cronologico.Where(p => p.Rendimiento > 0).ToList();

        var combinaciones = calificados
            .GroupBy(p => (p.CanchaId, p.CamisetaId))
            .Select(g => new CombinacionRendimiento(
                g.First().Cancha, g.First().Camiseta, Math.Round(g.Average(p => p.Rendimiento), 2), g.Count()))
            .OrderByDescending(c => c.Promedio)
            .ThenByDescending(c => c.Partidos)
            .ThenBy(c => c.Cancha, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var temporadas = calificados
            .GroupBy(p => p.FechaHora.Year)
            .Select(g => new TemporadaRendimiento(g.Key, Math.Round(g.Average(p => p.Rendimiento), 2), g.Count()))
            .OrderBy(t => t.Anio)
            .ToList();

        return new ResumenRecords
        {
            MasGoles = Maximo(cronologico, p => p.Goles),
            MasAsistencias = Maximo(cronologico, p => p.Asistencias),
            MejorContribucion = Maximo(cronologico, p => p.Goles + p.Asistencias),
            MejorRendimiento = calificados
                .OrderByDescending(p => p.Rendimiento).ThenByDescending(p => p.FechaHora).ThenByDescending(p => p.Id)
                .FirstOrDefault(),
            PeorRendimiento = calificados
                .OrderBy(p => p.Rendimiento).ThenByDescending(p => p.FechaHora).ThenByDescending(p => p.Id)
                .FirstOrDefault(),
            MejorCombinacion = combinaciones.FirstOrDefault(),
            PeorCombinacion = combinaciones
                .OrderBy(c => c.Promedio).ThenByDescending(c => c.Partidos)
                .ThenBy(c => c.Cancha, StringComparer.CurrentCultureIgnoreCase)
                .FirstOrDefault(),
            MejorTemporada = temporadas
                .OrderByDescending(t => t.Promedio).ThenByDescending(t => t.Partidos).ThenByDescending(t => t.Anio)
                .FirstOrDefault(),
            PeorTemporada = temporadas
                .OrderBy(t => t.Promedio).ThenByDescending(t => t.Partidos).ThenByDescending(t => t.Anio)
                .FirstOrDefault(),
            PartidosSinGoles = cronologico.Count(p => p.Goles == 0),
            PartidosSinAsistencias = cronologico.Count(p => p.Asistencias == 0),
            MejorRachaGoleadora = MejorRacha(cronologico, p => p.Goles > 0),
            PeorRachaSinGoles = MejorRacha(cronologico, p => p.Goles == 0),
            Top5 = cronologico
                .OrderByDescending(p => p.Rendimiento)
                .ThenByDescending(p => p.Goles + p.Asistencias)
                .ThenByDescending(p => p.FechaHora)
                .ThenByDescending(p => p.Id)
                .Take(TopPartidos)
                .ToList(),
            RankingCamisetas = cronologico
                .GroupBy(p => p.CamisetaId)
                .Select(g => new RankingCamiseta(
                    g.First().Camiseta,
                    g.Count(),
                    g.Count(p => p.Resultado == ResultadoPartido.Victoria),
                    g.Count(p => p.Resultado == ResultadoPartido.Empate),
                    g.Count(p => p.Resultado == ResultadoPartido.Derrota)))
                .OrderByDescending(r => r.PorcentajeVictorias)
                .ThenByDescending(r => r.Victorias)
                .ThenByDescending(r => r.Partidos)
                .ToList(),
            Combinaciones = combinaciones,
            Temporadas = temporadas
        };
    }

    private static PartidoListItem? Maximo(IEnumerable<PartidoListItem> partidos, Func<PartidoListItem, int> valor)
        => partidos
            .Where(p => valor(p) > 0)
            .OrderByDescending(valor)
            .ThenByDescending(p => p.FechaHora)
            .ThenByDescending(p => p.Id)
            .FirstOrDefault();

    /// <summary>Racha más larga en orden cronológico; ante empate queda la primera, como en C.</summary>
    private static RachaPartidos MejorRacha(IReadOnlyList<PartidoListItem> cronologico, Func<PartidoListItem, bool> cumple)
    {
        var mejor = new RachaPartidos(0, null, null);
        int actual = 0;
        DateTime inicio = default;
        foreach (var p in cronologico)
        {
            if (!cumple(p))
            {
                actual = 0;
                continue;
            }

            if (actual == 0)
            {
                inicio = p.FechaHora;
            }
            actual++;
            if (actual > mejor.Partidos)
            {
                mejor = new RachaPartidos(actual, inicio, p.FechaHora);
            }
        }
        return mejor;
    }
}
