using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Domain.Quimica;

/// <summary>Una dupla que compartió un partido, con el resultado de ese partido.</summary>
public sealed record DuplaPartido(string JugadorA, string JugadorB, ResultadoPartido Resultado);

public sealed record DuplaResumen(string JugadorA, string JugadorB, int Victorias, int Derrotas, int Empates)
{
    public int Partidos => Victorias + Derrotas + Empates;

    /// <summary>Victorias sobre victorias más derrotas (los empates no entran); 0 si no hay ninguna.</summary>
    public double Winrate => Victorias + Derrotas == 0 ? 0 : Victorias * 100.0 / (Victorias + Derrotas);
}

/// <summary>"Mejor combinación de jugadores" (mostrar_mejor_quimica_jugadores de MiFutbolC).</summary>
public static class MejorQuimica
{
    /// <summary>
    /// Agrupa por dupla y elige la de mayor winrate; desempata por victorias, partidos jugados y
    /// nombres (el C dejaba ese último empate al azar). Nulo si no hay duplas.
    /// </summary>
    public static DuplaResumen? Calcular(IEnumerable<DuplaPartido> duplas)
        => duplas
            .GroupBy(d => (d.JugadorA, d.JugadorB))
            .Select(g => new DuplaResumen(
                g.Key.JugadorA, g.Key.JugadorB,
                g.Count(d => d.Resultado == ResultadoPartido.Victoria),
                g.Count(d => d.Resultado == ResultadoPartido.Derrota),
                g.Count(d => d.Resultado == ResultadoPartido.Empate)))
            .OrderByDescending(r => r.Winrate)
            .ThenByDescending(r => r.Victorias)
            .ThenByDescending(r => r.Partidos)
            .ThenBy(r => r.JugadorA, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(r => r.JugadorB, StringComparer.CurrentCultureIgnoreCase)
            .FirstOrDefault();
}
