using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using System.Globalization;

namespace MiFutbolC.Domain.Estadisticas;

public sealed record ConteoLesiones(string Nombre, int Cantidad);

/// <summary>Estadísticas de lesiones (estadisticas_lesiones.c de MiFutbolC).</summary>
public sealed record ResumenLesiones(
    int Total,
    int Activas,
    IReadOnlyList<ConteoLesiones> PorTipo,
    IReadOnlyList<ConteoLesiones> PorCamiseta,
    IReadOnlyList<ConteoLesiones> PorMes,
    string? MesConMasLesiones,
    double? DiasPromedioEntreLesiones,
    double? RendimientoAntes,
    double? RendimientoDespues);

public static class EstadisticasLesiones
{
    private static readonly TextInfo Texto = CultureInfo.GetCultureInfo("es-ES").TextInfo;

    private static readonly string[] Meses = CultureInfo.GetCultureInfo("es-ES").DateTimeFormat.MonthNames[..12];

    public static ResumenLesiones Calcular(IReadOnlyList<LesionListItem> lesiones, IReadOnlyList<PartidoListItem> partidos)
    {
        var porTipo = lesiones
            .GroupBy(l => l.Tipo.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new ConteoLesiones(g.First().Tipo.Trim(), g.Count()));
        var porCamiseta = lesiones
            .GroupBy(l => l.CamisetaId)
            .Select(g => new ConteoLesiones(g.First().Camiseta.Length == 0 ? "(sin camiseta)" : g.First().Camiseta, g.Count()));

        int[] cantidades = new int[12];
        foreach (LesionListItem l in lesiones)
        {
            cantidades[l.Fecha.Month - 1]++;
        }
        var porMes = cantidades.Select((n, i) => new ConteoLesiones(Texto.ToTitleCase(Meses[i]), n)).ToList();
        int maximo = cantidades.Max();

        // Igual que C: diferencias entre lesiones consecutivas de la misma camiseta.
        var intervalos = lesiones
            .GroupBy(l => l.CamisetaId)
            .SelectMany(g =>
            {
                var fechas = g.Select(l => l.Fecha).Order().ToList();
                return fechas.Skip(1).Select((f, i) => (f - fechas[i]).TotalDays);
            })
            .ToList();

        // Igual que C: cada par (partido, lesión) de la misma camiseta cuenta una vez.
        var antes = new List<int>();
        var despues = new List<int>();
        foreach (LesionListItem l in lesiones)
        {
            foreach (PartidoListItem p in partidos.Where(p => p.CamisetaId == l.CamisetaId))
            {
                if (p.FechaHora < l.Fecha)
                {
                    antes.Add(p.Goles + p.Asistencias);
                }
                else if (p.FechaHora > l.Fecha)
                {
                    despues.Add(p.Goles + p.Asistencias);
                }
            }
        }

        return new ResumenLesiones(
            lesiones.Count,
            lesiones.Count(l => l.Estado == EstadoLesion.Activa),
            Ordenar(porTipo),
            Ordenar(porCamiseta),
            porMes,
            maximo == 0 ? null : porMes[Array.IndexOf(cantidades, maximo)].Nombre,
            intervalos.Count == 0 ? null : intervalos.Average(),
            antes.Count == 0 ? null : antes.Average(),
            despues.Count == 0 ? null : despues.Average());
    }

    private static List<ConteoLesiones> Ordenar(IEnumerable<ConteoLesiones> conteos)
        => [.. conteos.OrderByDescending(c => c.Cantidad).ThenBy(c => c.Nombre, StringComparer.CurrentCultureIgnoreCase)];
}
