using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Domain.Entities;

/// <summary>Referencia multimedia: una dirección web o un archivo de este equipo.</summary>
public sealed class Media
{
    public long Id { get; set; }
    public TipoMedia Tipo { get; set; } = TipoMedia.Video;
    public string Titulo { get; set; } = "";
    public string Url { get; set; } = "";
    public string Descripcion { get; set; } = "";

    /// <summary>Cuándo se agregó.</summary>
    public DateTime Fecha { get; init; } = DateTime.Now;

    public EntidadMedia Entidad { get; set; }
    public long? EntidadId { get; set; }

    public string EntidadNombre { get; init; } = "";

    /// <summary>Web, Archivo o No disponible: lo completa el servicio.</summary>
    public string Origen { get; set; } = "";

    public string TipoTexto => Tipo.Descripcion();
    public string FechaTexto => Fecha.ToString("dd/MM/yyyy");
    public string AsociadoTexto => Entidad == EntidadMedia.Ninguna ? "" : $"{Entidad.Descripcion()}: {EntidadNombre}";
}