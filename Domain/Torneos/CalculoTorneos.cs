using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Domain.Torneos;

public sealed record Cruce(long LocalId, long VisitanteId, string Fase);

/// <summary>Fixture, tabla de posiciones y clasificación (torneo.c de MiFutbolC). Funciones puras.</summary>
public static class CalculoTorneos
{
    public const int MinimoConGrupos = 6;

    /// <summary>Las fases de liga y de grupos empiezan con estas palabras; el resto son eliminatorias.</summary>
    public static bool EsEliminatoria(string fase)
        => !fase.StartsWith("Fecha ", StringComparison.Ordinal)
           && !fase.StartsWith("Grupo ", StringComparison.Ordinal)
           && !fase.StartsWith("Fase ", StringComparison.Ordinal); // "Fase de Grupos" de MiFutbolC

    /// <summary>Primeros cruces del torneo. En las eliminatorias es solo la primera ronda.</summary>
    public static List<Cruce> Fixture(TipoTorneo tipo, IReadOnlyList<long> equipos) => tipo switch
    {
        TipoTorneo.IdaYVuelta => TodosContraTodos(equipos, idaYVuelta: true),
        TipoTorneo.SoloIda => TodosContraTodos(equipos, idaYVuelta: false),
        TipoTorneo.EliminacionDirecta => Ronda(equipos),
        _ => FaseDeGrupos(equipos)
    };

    /// <summary>Método del círculo. La vuelta repite las fechas con la localía invertida.</summary>
    public static List<Cruce> TodosContraTodos(IReadOnlyList<long> equipos, bool idaYVuelta, string prefijo = "")
    {
        var cruces = new List<Cruce>();
        if (equipos.Count < 2)
        {
            return cruces;
        }

        var circulo = equipos.ToList();
        if (circulo.Count % 2 == 1)
        {
            circulo.Add(0); // Fecha libre.
        }

        int total = circulo.Count;
        for (int fecha = 1; fecha < total; fecha++)
        {
            for (int i = 0; i < total / 2; i++)
            {
                long a = circulo[i], b = circulo[total - 1 - i];
                if (a != 0 && b != 0)
                {
                    // El primero queda fijo: se alterna para que no sea siempre local.
                    cruces.Add(i == 0 && fecha % 2 == 0
                        ? new Cruce(b, a, $"{prefijo}Fecha {fecha}")
                        : new Cruce(a, b, $"{prefijo}Fecha {fecha}"));
                }
            }

            long ultimo = circulo[^1];
            circulo.RemoveAt(total - 1);
            circulo.Insert(1, ultimo);
        }

        if (idaYVuelta)
        {
            int cantidad = cruces.Count;
            int porFecha = equipos.Count / 2;
            for (int i = 0; i < cantidad; i++)
            {
                cruces.Add(new Cruce(cruces[i].VisitanteId, cruces[i].LocalId, $"{prefijo}Fecha {total + i / porFecha}"));
            }
        }
        return cruces;
    }

    /// <summary>2, 4 u 8 grupos (potencia de 2) para que los dos mejores de cada uno armen un cuadro completo.</summary>
    private static List<Cruce> FaseDeGrupos(IReadOnlyList<long> equipos)
    {
        if (equipos.Count < MinimoConGrupos)
        {
            return [];
        }

        int grupos = equipos.Count >= 24 ? 8 : equipos.Count >= 12 ? 4 : 2;
        return Enumerable.Range(0, grupos)
            .SelectMany(g => TodosContraTodos(
                equipos.Where((_, i) => i % grupos == g).ToList(), false, $"Grupo {(char)('A' + g)} · "))
            .ToList();
    }

    /// <summary>
    /// Cruces de una ronda eliminatoria: el primero contra el último. Si no son potencia de 2, los
    /// últimos juegan una ronda previa y los primeros pasan directo.
    /// </summary>
    public static List<Cruce> Ronda(IReadOnlyList<long> vivos)
    {
        int n = vivos.Count;
        if (n < 2)
        {
            return [];
        }

        int potencia = 1;
        while (potencia * 2 <= n)
        {
            potencia *= 2;
        }

        bool completa = potencia == n;
        string fase = !completa ? "Ronda previa" : n switch
        {
            2 => "Final",
            4 => "Semifinal",
            8 => "Cuartos de final",
            16 => "Octavos de final",
            _ => $"Ronda de {n}"
        };
        var juegan = completa ? vivos.ToList() : vivos.Skip(n - 2 * (n - potencia)).ToList();
        return Enumerable.Range(0, juegan.Count / 2)
            .Select(i => new Cruce(juegan[i], juegan[^(i + 1)], fase))
            .ToList();
    }

    /// <summary>Ronda que sigue cuando no queda nada pendiente; vacía si no corresponde o ya hay campeón.</summary>
    public static List<Cruce> SiguienteRonda(
        TipoTorneo tipo, IReadOnlyList<TorneoEquipo> equipos, IReadOnlyList<EncuentroTorneo> encuentros)
    {
        if (tipo is not (TipoTorneo.EliminacionDirecta or TipoTorneo.GruposYEliminacion)
            || encuentros.Count == 0 || encuentros.Any(e => !e.Jugado))
        {
            return [];
        }

        var eliminados = encuentros.Where(e => EsEliminatoria(e.Fase)).Select(e => e.PerdedorId).ToHashSet();
        var participantes = tipo == TipoTorneo.GruposYEliminacion
            ? Clasificados(equipos, encuentros)
            : equipos.Select(e => e.Id).ToList();
        return Ronda(participantes.Where(id => !eliminados.Contains(id)).ToList());
    }

    /// <summary>Primeros de cada grupo y después los segundos: así no se cruzan rivales del mismo grupo.</summary>
    private static List<long> Clasificados(
        IReadOnlyList<TorneoEquipo> equipos, IReadOnlyList<EncuentroTorneo> encuentros)
    {
        var tablas = TablaPorGrupos(equipos, encuentros).GroupBy(f => f.Grupo).ToList();
        return tablas.Select(t => t.First().EquipoId)
            .Concat(tablas.Select(t => t.Skip(1).First().EquipoId))
            .ToList();
    }

    /// <summary>Puntos, diferencia de gol, goles a favor y nombre. Un empate con penales cuenta como empate.</summary>
    public static List<FilaPosicion> CalcularTabla(
        IEnumerable<TorneoEquipo> equipos, IEnumerable<EncuentroTorneo> encuentros)
    {
        var filas = equipos.ToDictionary(e => e.Id, e => new FilaPosicion { EquipoId = e.Id, Equipo = e.Nombre });
        foreach (EncuentroTorneo e in encuentros.Where(e => e.Jugado))
        {
            Sumar(filas.GetValueOrDefault(e.LocalId), e.GolesLocal, e.GolesVisitante);
            Sumar(filas.GetValueOrDefault(e.VisitanteId), e.GolesVisitante, e.GolesLocal);
        }

        return Numerar(filas.Values
            .OrderByDescending(f => f.Puntos)
            .ThenByDescending(f => f.Diferencia)
            .ThenByDescending(f => f.GolesFavor)
            .ThenBy(f => f.Equipo, StringComparer.CurrentCultureIgnoreCase));
    }

    /// <summary>Una tabla por grupo, una detrás de otra, solo con los partidos de la fase de grupos.</summary>
    public static List<FilaPosicion> TablaPorGrupos(
        IReadOnlyList<TorneoEquipo> equipos, IReadOnlyList<EncuentroTorneo> encuentros)
        => encuentros
            .Where(e => e.Fase.StartsWith("Grupo ", StringComparison.Ordinal))
            .GroupBy(e => e.Fase.Split(" · ")[0])
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .SelectMany(g =>
            {
                var ids = g.SelectMany(e => new[] { e.LocalId, e.VisitanteId }).ToHashSet();
                var tabla = CalcularTabla(equipos.Where(e => ids.Contains(e.Id)), g);
                tabla.ForEach(f => f.Grupo = g.Key);
                return tabla;
            })
            .ToList();

    /// <summary>Orden final: en las ligas es la tabla; en las eliminatorias manda la ronda alcanzada.</summary>
    public static List<FilaPosicion> Clasificacion(
        TipoTorneo tipo, IReadOnlyList<TorneoEquipo> equipos, IReadOnlyList<EncuentroTorneo> encuentros)
    {
        var tabla = CalcularTabla(equipos, encuentros);
        if (tipo is TipoTorneo.IdaYVuelta or TipoTorneo.SoloIda)
        {
            return tabla;
        }

        var rondas = encuentros.Where(e => EsEliminatoria(e.Fase)).Select(e => e.Fase).Distinct().ToList();
        int Alcance(long id)
        {
            var ultimo = encuentros.LastOrDefault(e =>
                EsEliminatoria(e.Fase) && (e.LocalId == id || e.VisitanteId == id));
            return ultimo is null ? -1 : rondas.IndexOf(ultimo.Fase) * 2 + (ultimo.PerdedorId == id ? 0 : 1);
        }
        return Numerar(tabla.OrderByDescending(f => Alcance(f.EquipoId)));
    }

    /// <summary>Equipo campeón, o null si el torneo todavía no está definido.</summary>
    public static long? Campeon(
        TipoTorneo tipo, IReadOnlyList<TorneoEquipo> equipos, IReadOnlyList<EncuentroTorneo> encuentros)
        => encuentros.Count == 0 || encuentros.Any(e => !e.Jugado) ? null
            : tipo is TipoTorneo.IdaYVuelta or TipoTorneo.SoloIda ? CalcularTabla(equipos, encuentros).FirstOrDefault()?.EquipoId
            : encuentros.LastOrDefault(e => e.Fase == "Final")?.GanadorId;

    private static void Sumar(FilaPosicion? fila, int favor, int contra)
    {
        if (fila is null)
        {
            return;
        }

        fila.GolesFavor += favor;
        fila.GolesContra += contra;
        if (favor > contra)
        {
            fila.Ganados++;
        }
        else if (favor == contra)
        {
            fila.Empatados++;
        }
        else
        {
            fila.Perdidos++;
        }
    }

    private static List<FilaPosicion> Numerar(IEnumerable<FilaPosicion> filas)
    {
        var lista = filas.ToList();
        for (int i = 0; i < lista.Count; i++)
        {
            lista[i].Posicion = i + 1;
        }
        return lista;
    }
}
