using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using System.ComponentModel;

namespace MiFutbolC.Domain.Amigos;

public enum CriterioRanking
{
    [Description("Goles")] Goles,

    [Description("Asistencias")] Asistencias,

    [Description("Partidos")] Partidos,

    [Description("Goles por partido")] Promedio
}

/// <summary>Fila del ranking. <see cref="Id"/> es 0 en la fila del usuario.</summary>
public sealed record FilaRanking(
    long Id, string Nombre, string Posicion, int Goles, int Asistencias, int Partidos, int MejorRendimiento, string Notas)
    : IListItem
{
    public int Puesto { get; init; }

    public bool EsUsuario => Id == 0;

    /// <summary>Goles por partido; 0 si no hay partidos.</summary>
    public double Promedio => Partidos == 0 ? 0 : (double)Goles / Partidos;

    public string MejorRendimientoTexto => MejorRendimiento == 0 ? "—" : MejorRendimiento.ToString();

    public double Valor(CriterioRanking criterio) => criterio switch
    {
        CriterioRanking.Goles => Goles,
        CriterioRanking.Asistencias => Asistencias,
        CriterioRanking.Partidos => Partidos,
        _ => Promedio
    };
}

/// <summary>
/// Ranking de amigos (ranking_amigos.c de MiFutbolC), calculado en memoria. El usuario entra si
/// tiene al menos un partido, con sus totales y su mejor rendimiento reales.
/// </summary>
public static class RankingAmigos
{
    /// <summary>
    /// Ordena por el criterio y desempata por goles, asistencias, promedio, mejor rendimiento,
    /// nombre y orden de carga.
    /// </summary>
    public static IReadOnlyList<FilaRanking> Calcular(
        IEnumerable<Amigo> amigos, IReadOnlyCollection<PartidoListItem> partidos, string nombreUsuario, CriterioRanking criterio)
    {
        var filas = amigos
            .Select(a => new FilaRanking(
                a.Id, a.Nombre, a.Posicion, a.Goles, a.Asistencias, a.Partidos, a.MejorRendimiento, a.Notas))
            .ToList();
        if (partidos.Count > 0)
        {
            filas.Add(new FilaRanking(
                0,
                string.IsNullOrWhiteSpace(nombreUsuario) ? "Usted" : $"{nombreUsuario.Trim()} (usted)",
                "",
                partidos.Sum(p => p.Goles),
                partidos.Sum(p => p.Asistencias),
                partidos.Count,
                partidos.Max(p => p.Rendimiento),
                "Totales de sus partidos"));
        }

        return filas
            .OrderByDescending(f => f.Valor(criterio))
            .ThenByDescending(f => f.Goles)
            .ThenByDescending(f => f.Asistencias)
            .ThenByDescending(f => f.Promedio)
            .ThenByDescending(f => f.MejorRendimiento)
            .ThenBy(f => f.Nombre, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(f => f.Id)
            .Select((f, i) => f with { Puesto = i + 1 })
            .ToList();
    }
}
