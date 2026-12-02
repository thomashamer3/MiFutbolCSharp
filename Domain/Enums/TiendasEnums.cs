using System.ComponentModel;

namespace MiFutbolC.Domain.Enums;

/// <summary>Mismos códigos que tienda.c.</summary>
public enum TipoTienda
{
    [Description("Online")] Online = 1,

    [Description("Física")] Fisica = 2,

    [Description("Online y física")] Ambas = 3
}

public enum RangoPrecio
{
    [Description("Sin información")] SinInfo = 0,

    [Description("Económico")] Economico = 1,

    [Description("Medio")] Medio = 2,

    [Description("Premium")] Premium = 3
}

/// <summary>Las cinco columnas vende_* de tienda.c en un solo valor.</summary>
[Flags]
public enum ProductosTienda
{
    Ninguno = 0,

    [Description("Botines")] Botines = 1,

    [Description("Camisetas")] Camisetas = 2,

    [Description("Pelotas")] Pelotas = 4,

    [Description("Equipamiento")] Equipamiento = 8,

    [Description("Accesorios")] Accesorios = 16
}
