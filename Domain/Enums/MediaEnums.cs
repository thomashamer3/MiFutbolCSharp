using System.ComponentModel;

namespace MiFutbolC.Domain.Enums;

/// <summary>Mismos códigos que media.c.</summary>
public enum TipoMedia
{
    [Description("Video")] Video = 1,

    [Description("Foto")] Foto = 2,

    [Description("Artículo")] Articulo = 3,

    [Description("Audio")] Audio = 4
}

/// <summary>A qué se asocia una referencia multimedia.</summary>
public enum EntidadMedia
{
    [Description("Nada en particular")] Ninguna = 0,

    [Description("Partido")] Partido = 1,

    [Description("Camiseta")] Camiseta = 2,

    [Description("Cancha")] Cancha = 3,

    [Description("Botín")] Botin = 4
}
