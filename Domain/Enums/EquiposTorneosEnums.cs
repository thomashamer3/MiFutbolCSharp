using System.ComponentModel;

namespace MiFutbolC.Domain.Enums;

// Mismos códigos que equipo.h y torneo.h de MiFutbolC.

public enum TipoEquipo
{
    [Description("Fijo")] Fijo = 0,

    [Description("Momentáneo")] Momentaneo = 1
}

public enum TipoFutbol
{
    [Description("Fútbol 5")] Futbol5 = 0,

    [Description("Fútbol 7")] Futbol7 = 1,

    [Description("Fútbol 8")] Futbol8 = 2,

    [Description("Fútbol 11")] Futbol11 = 3
}

public enum PosicionJugador
{
    [Description("Arquero")] Arquero = 0,

    [Description("Defensor")] Defensor = 1,

    [Description("Mediocampista")] Mediocampista = 2,

    [Description("Delantero")] Delantero = 3
}

public enum TipoTorneo
{
    [Description("Liga ida y vuelta")] IdaYVuelta = 0,

    [Description("Liga solo ida")] SoloIda = 1,

    [Description("Eliminación directa")] EliminacionDirecta = 2,

    [Description("Grupos y eliminación")] GruposYEliminacion = 3
}

public enum EstadoTemporada
{
    [Description("Planificada")] Planificada,

    [Description("Activa")] Activa,

    [Description("Finalizada")] Finalizada
}

/// <summary>Se guarda como texto con el nombre del miembro (MiFutbolC usa "Jugado" y NULL).</summary>
public enum EstadoEncuentro
{
    [Description("Pendiente")] Pendiente,

    [Description("Jugado")] Jugado,

    [Description("Ganó el local por penales")] PenalesLocal,

    [Description("Ganó el visitante por penales")] PenalesVisitante
}
