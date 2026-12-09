using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Domain.Estadisticas;

/// <summary>Promedios por partido de un lado de la comparación.</summary>
public sealed record MetricasLado(int Partidos, double Goles, double Asistencias, double Rendimiento);

/// <summary>Una métrica comparada; <see cref="Porcentaje"/> es relativo a B y nulo si B vale 0.</summary>
public sealed record FilaComparador(string Metrica, double A, double B, double Diferencia, double? Porcentaje, string Ganador);

/// <summary>Comparador A/B de analisis.c (MiFutbolC): dos camisetas, canchas o periodos.</summary>
public static class Comparador
{
    public static MetricasLado Medir(IReadOnlyCollection<PartidoListItem> partidos)
    {
        if (partidos.Count == 0)
        {
            return new MetricasLado(0, 0, 0, 0);
        }

        var calificados = partidos.Where(p => p.Rendimiento > 0).ToList();
        return new MetricasLado(
            partidos.Count,
            partidos.Average(p => p.Goles),
            partidos.Average(p => p.Asistencias),
            calificados.Count == 0 ? 0 : calificados.Average(p => p.Rendimiento));
    }

    public static string? ValidarSeleccion(long? a, long? b)
        => a is null || b is null ? "Elija qué comparar en A y en B."
            : a == b ? "Elija dos opciones distintas."
            : null;

    public static string? ValidarPeriodos(DateTime desdeA, DateTime hastaA, DateTime desdeB, DateTime hastaB)
        => desdeA.Date > hastaA.Date ? "El periodo A empieza después de terminar."
            : desdeB.Date > hastaB.Date ? "El periodo B empieza después de terminar."
            : null;

    /// <summary>Partidos entre dos días, ambos incluidos completos.</summary>
    public static List<PartidoListItem> EnPeriodo(IEnumerable<PartidoListItem> partidos, DateTime desde, DateTime hasta)
        => [.. partidos.Where(p => p.FechaHora.Date >= desde.Date && p.FechaHora.Date <= hasta.Date)];

    public static IReadOnlyList<FilaComparador> Comparar(MetricasLado a, MetricasLado b, string nombreA, string nombreB)
    {
        return [Fila("Goles", a.Goles, b.Goles), Fila("Asistencias", a.Asistencias, b.Asistencias), Fila("Rendimiento", a.Rendimiento, b.Rendimiento)];

        FilaComparador Fila(string metrica, double va, double vb)
        {
            double diferencia = va - vb;
            string ganador = Math.Abs(diferencia) < 1e-9 ? "Empate" : diferencia > 0 ? nombreA : nombreB;
            return new FilaComparador(metrica, va, vb, diferencia, vb == 0 ? null : diferencia / vb * 100, ganador);
        }
    }
}
