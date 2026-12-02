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
