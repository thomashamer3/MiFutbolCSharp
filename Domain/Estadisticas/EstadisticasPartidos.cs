using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using System.Globalization;

namespace MiFutbolC.Domain.Estadisticas;

/// <summary>Totales de un grupo de partidos (una cancha, una camiseta, un clima, un mes...).</summary>
public sealed record GrupoEstadistico(
    string Nombre,
    int Partidos,
    int Goles,
    int Asistencias,
    int Victorias,
    int Empates,
    int Derrotas,
    double RendimientoPromedio)
{
    public int ConResultado => Victorias + Empates + Derrotas;

    public double PorcentajeVictorias => ConResultado == 0 ? 0 : 100.0 * Victorias / ConResultado;

    public double GolesPorPartido => Partidos == 0 ? 0 : (double)Goles / Partidos;
}

public sealed record PuntoPartido(DateTime Fecha, int Goles, int Asistencias, int Rendimiento, ResultadoPartido Resultado);

/// <summary>Promedios de los últimos 5 partidos frente al promedio general (análisis básico de MiFutbolC).</summary>
public sealed record ComparacionReciente(
    double GolesRecientes, double GolesGeneral,
    double AsistenciasRecientes, double AsistenciasGeneral,
    double RendimientoReciente, double RendimientoGeneral);

public sealed class ResumenEstadisticas
{
    public int Partidos { get; init; }
    public int Victorias { get; init; }
    public int Empates { get; init; }
    public int Derrotas { get; init; }
    public int SinResultado { get; init; }
    public int Goles { get; init; }
    public int Asistencias { get; init; }
    public double RendimientoPromedio { get; init; }
    public int RachaVictoriasActual { get; init; }
    public int MejorRachaVictorias { get; init; }
    public int RachaInvictoActual { get; init; }
    public int RachaGolesActual { get; init; }
    public int MejorRachaGoles { get; init; }
    public PartidoListItem? MejorPartido { get; init; }
    public IReadOnlyList<GrupoEstadistico> PorMes { get; init; } = [];
    public IReadOnlyList<GrupoEstadistico> PorCancha { get; init; } = [];
    public IReadOnlyList<GrupoEstadistico> PorCamiseta { get; init; } = [];
    public IReadOnlyList<GrupoEstadistico> PorClima { get; init; } = [];
    public IReadOnlyList<GrupoEstadistico> PorTipo { get; init; } = [];
    public IReadOnlyList<PuntoPartido> Ultimos { get; init; } = [];
    public ComparacionReciente? Comparacion { get; init; }
    public string Mensaje { get; init; } = "";

    public int ConResultado => Victorias + Empates + Derrotas;
    public double PorcentajeVictorias => ConResultado == 0 ? 0 : 100.0 * Victorias / ConResultado;
    public double GolesPorPartido => Partidos == 0 ? 0 : (double)Goles / Partidos;
    public double AsistenciasPorPartido => Partidos == 0 ? 0 : (double)Asistencias / Partidos;
}

/// <summary>
/// Cálculo puro de estadísticas a partir del listado de partidos (equivalente a
/// estadisticas.c y analisis.c de MiFutbolC). El rendimiento 0 significa "sin
/// calificar" y no entra en los promedios.
/// </summary>
public static class EstadisticasPartidos
{
    public const int MesesHistorial = 12;

    public const int PartidosRecientes = 5;

    public const int PuntosEvolucion = 15;

    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-ES");

    public static ResumenEstadisticas Calcular(IReadOnlyList<PartidoListItem> partidos, DateTime hoy)
    {
        var cronologico = partidos.OrderBy(p => p.FechaHora).ThenBy(p => p.Id).ToList();
        var total = Agrupar("Total", cronologico);

        // Rachas: se recorren los partidos del más reciente al más antiguo.
        var conResultado = cronologico.Where(p => p.Resultado != ResultadoPartido.NoDefinido).ToList();
        var comparacion = Comparar(cronologico);

        return new ResumenEstadisticas
        {
            Partidos = total.Partidos,
            Victorias = total.Victorias,
            Empates = total.Empates,
            Derrotas = total.Derrotas,
            SinResultado = total.Partidos - total.ConResultado,
            Goles = total.Goles,
            Asistencias = total.Asistencias,
            RendimientoPromedio = total.RendimientoPromedio,
            RachaVictoriasActual = RachaFinal(conResultado, p => p.Resultado == ResultadoPartido.Victoria),
            MejorRachaVictorias = MejorRacha(conResultado, p => p.Resultado == ResultadoPartido.Victoria),
            RachaInvictoActual = RachaFinal(conResultado, p => p.Resultado != ResultadoPartido.Derrota),
            RachaGolesActual = RachaFinal(cronologico, p => p.Goles > 0),
            MejorRachaGoles = MejorRacha(cronologico, p => p.Goles > 0),
            MejorPartido = cronologico
                .OrderByDescending(p => p.Goles + p.Asistencias)
                .ThenByDescending(p => p.Rendimiento)
                .ThenByDescending(p => p.FechaHora)
                .FirstOrDefault(p => p.Goles + p.Asistencias > 0),
            PorMes = PorMes(cronologico, hoy),
            PorCancha = AgruparPor(cronologico, p => p.Cancha),
            PorCamiseta = AgruparPor(cronologico, p => p.Camiseta),
            PorClima = AgruparPor(cronologico.Where(p => p.Clima != Clima.NoDefinido), p => p.ClimaTexto),
            PorTipo = AgruparPor(cronologico, p => p.TipoTexto),
            Ultimos = cronologico
                .TakeLast(PuntosEvolucion)
                .Select(p => new PuntoPartido(p.FechaHora, p.Goles, p.Asistencias, p.Rendimiento, p.Resultado))
                .ToList(),
            Comparacion = comparacion,
            Mensaje = Motivacion(total.Partidos, comparacion)
        };
    }

    public static IReadOnlyList<int> Anios(IEnumerable<PartidoListItem> partidos)
        => partidos.Select(p => p.FechaHora.Year).Distinct().OrderByDescending(a => a).ToList();

    private static GrupoEstadistico Agrupar(string nombre, IReadOnlyCollection<PartidoListItem> grupo)
    {
        var calificados = grupo.Where(p => p.Rendimiento > 0).ToList();
        return new GrupoEstadistico(
            nombre,
            grupo.Count,
            grupo.Sum(p => p.Goles),
            grupo.Sum(p => p.Asistencias),
            grupo.Count(p => p.Resultado == ResultadoPartido.Victoria),
            grupo.Count(p => p.Resultado == ResultadoPartido.Empate),
            grupo.Count(p => p.Resultado == ResultadoPartido.Derrota),
            calificados.Count == 0 ? 0 : calificados.Average(p => p.Rendimiento));
    }

    private static List<GrupoEstadistico> AgruparPor(
        IEnumerable<PartidoListItem> partidos, Func<PartidoListItem, string> clave)
        => partidos
            .GroupBy(p => string.IsNullOrWhiteSpace(clave(p)) ? "(Sin nombre)" : clave(p))
            .Select(g => Agrupar(g.Key, g.ToList()))
            .OrderByDescending(g => g.Partidos)
            .ThenByDescending(g => g.Goles)
            .ThenBy(g => g.Nombre, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    private static List<GrupoEstadistico> PorMes(IReadOnlyList<PartidoListItem> partidos, DateTime hoy)
    {
        var porMes = partidos.ToLookup(p => (p.FechaHora.Year, p.FechaHora.Month));
        var inicio = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-(MesesHistorial - 1));
        var meses = new List<GrupoEstadistico>(MesesHistorial);
        for (int i = 0; i < MesesHistorial; i++)
        {
            DateTime mes = inicio.AddMonths(i);
            string etiqueta = mes.ToString("MMM yy", Cultura).Replace(".", "");
            meses.Add(Agrupar(etiqueta, porMes[(mes.Year, mes.Month)].ToList()));
        }
        return meses;
    }

    private static int RachaFinal(IReadOnlyList<PartidoListItem> cronologico, Func<PartidoListItem, bool> cumple)
    {
        int racha = 0;
        for (int i = cronologico.Count - 1; i >= 0 && cumple(cronologico[i]); i--)
        {
            racha++;
        }
        return racha;
    }

    private static int MejorRacha(IEnumerable<PartidoListItem> cronologico, Func<PartidoListItem, bool> cumple)
    {
        int mejor = 0, actual = 0;
        foreach (var p in cronologico)
        {
            actual = cumple(p) ? actual + 1 : 0;
            mejor = Math.Max(mejor, actual);
        }
        return mejor;
    }

    private static ComparacionReciente? Comparar(IReadOnlyList<PartidoListItem> cronologico)
    {
        if (cronologico.Count < PartidosRecientes)
        {
            return null;
        }

        var recientes = cronologico.TakeLast(PartidosRecientes).ToList();
        return new ComparacionReciente(
            recientes.Average(p => p.Goles), cronologico.Average(p => p.Goles),
            recientes.Average(p => p.Asistencias), cronologico.Average(p => p.Asistencias),
            PromedioCalificado(recientes), PromedioCalificado(cronologico));
    }

    private static double PromedioCalificado(IEnumerable<PartidoListItem> partidos)
    {
        var notas = partidos.Where(p => p.Rendimiento > 0).Select(p => p.Rendimiento).ToList();
        return notas.Count == 0 ? 0 : notas.Average();
    }

    private static string Motivacion(int partidos, ComparacionReciente? comparacion)
    {
        if (partidos == 0)
        {
            return "Todavía no hay partidos. ¡Registrá el primero para ver tus estadísticas!";
        }

        if (comparacion is null)
        {
            return $"Llevás {partidos} partido(s). Con {PartidosRecientes} o más vas a ver tu tendencia.";
        }

        double delta = (comparacion.GolesRecientes + comparacion.AsistenciasRecientes)
                       - (comparacion.GolesGeneral + comparacion.AsistenciasGeneral);
        return delta switch
        {
            > 0.25 => "¡Estás en racha! Tus últimos partidos superan tu promedio.",
            < -0.25 => "Tus últimos partidos están por debajo de tu promedio. ¡A recuperar el nivel!",
            _ => "Rendimiento estable: mantenés tu nivel habitual."
        };
    }
}
