using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Domain.Entities;

public sealed class Lesion
{
    public long Id { get; set; }
    public string Jugador { get; set; } = "";
    public string Tipo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public DateTime Fecha { get; set; } = DateTime.Now;
    public long CamisetaId { get; set; }
    public EstadoLesion Estado { get; set; } = EstadoLesion.Activa;
    public long? PartidoId { get; set; }
}