using System.ComponentModel;

namespace MiFutbolC.Domain.Enums;

/// <summary>Mismos códigos que colecciones.c.</summary>
public enum TipoInventario
{
    [Description("Camiseta")] Camiseta = 1,

    [Description("Botines")] Botines = 2,

    [Description("Accesorio")] Accesorio = 3
}

public enum EstadoInventario
{
    [Description("Nuevo")] Nuevo = 0,

    [Description("Usado")] Usado = 1
}

/// <summary>Mismos códigos que equipamiento_historial.c.</summary>
public enum TipoEquipamiento
{
    [Description("Botines")] Botines = 1,

    [Description("Camiseta")] Camiseta = 2,

    [Description("Short")] Short = 3,

    [Description("Canilleras")] Canilleras = 4,

    [Description("Guantes")] Guantes = 5,

    [Description("Otro")] Otro = 6
}

public enum EstadoEquipamiento
{
    [Description("Nuevo")] Nuevo = 1,

    [Description("Bueno")] Bueno = 2,

    [Description("Usado")] Usado = 3,

    [Description("Gastado")] Gastado = 4,

    [Description("Descarte")] Descarte = 5
}
