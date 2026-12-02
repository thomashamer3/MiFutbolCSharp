using MiFutbolC.Domain.Enums;
using System.Globalization;

namespace MiFutbolC.Domain.Entities;

public sealed class Torneo
{
    public const string FaseFinalizado = "Finalizado";

    public long Id { get; set; }
    public string Nombre { get; set; } = "";
    public TipoTorneo Tipo { get; set; } = TipoTorneo.SoloIda;

    /// <summary>"Mi equipo" dentro del torneo; null = ninguno.</summary>
    public long? EquipoFijoId { get; set; }

    public bool Finalizado { get; set; }

    public bool TieneEliminatorias => Tipo is TipoTorneo.EliminacionDirecta or TipoTorneo.GruposYEliminacion;
}

public sealed record TorneoEquipo(long Id, string Nombre);

public sealed class EncuentroTorneo
{
    public long Id { get; set; }
    public long TorneoId { get; set; }
    public long LocalId { get; set; }
    public long VisitanteId { get; set; }
    public string Local { get; set; } = "";
    public string Visitante { get; set; } = "";
    public DateTime? Fecha { get; set; }
    public int GolesLocal { get; set; }
    public int GolesVisitante { get; set; }
    public EstadoEncuentro Estado { get; set; }
    public string Fase { get; set; } = "";

    public bool Jugado => Estado != EstadoEncuentro.Pendiente;

    /// <summary>Equipo que pasa de ronda; null si falta jugar o terminó empatado sin penales.</summary>
    public long? GanadorId => Estado switch
    {
        EstadoEncuentro.Pendiente => null,
        EstadoEncuentro.PenalesLocal => LocalId,
        EstadoEncuentro.PenalesVisitante => VisitanteId,
        _ => GolesLocal > GolesVisitante ? LocalId : GolesLocal < GolesVisitante ? VisitanteId : null
    };

    public long? PerdedorId => GanadorId is long g ? (g == LocalId ? VisitanteId : LocalId) : null;

    public string FechaTexto => Fecha?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "";

    public string MarcadorTexto => Estado switch
    {
        EstadoEncuentro.Pendiente => "pendiente",
        EstadoEncuentro.Jugado => $"{GolesLocal} - {GolesVisitante}",
        _ => $"{GolesLocal} - {GolesVisitante} (pen. {(Estado == EstadoEncuentro.PenalesLocal ? Local : Visitante)})"
    };
}

public sealed class FilaPosicion
{
    public long EquipoId { get; init; }
    public string Equipo { get; init; } = "";
    public string Grupo { get; set; } = "";
    public int Posicion { get; set; }
    public int Ganados { get; set; }
    public int Empatados { get; set; }
    public int Perdidos { get; set; }
    public int GolesFavor { get; set; }
    public int GolesContra { get; set; }

    public int Jugados => Ganados + Empatados + Perdidos;
    public int Puntos => Ganados * 3 + Empatados;
    public int Diferencia => GolesFavor - GolesContra;
}

/// <summary>Resultado de un equipo en un torneo finalizado.</summary>
public sealed record HistorialTorneo(
    string Torneo, int Posicion, int Jugados, int Ganados, int Empatados, int Perdidos,
    int GolesFavor, int GolesContra, string FechaFin);
