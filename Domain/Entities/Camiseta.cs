namespace MiFutbolC.Domain.Entities;

public sealed class Camiseta
{
    public long Id { get; set; }
    public string Nombre { get; set; } = "";
    public string ColorPrincipal { get; set; } = "";
    public string ColorSecundario { get; set; } = "";
    public string Marca { get; set; } = "";
    public string Modelo { get; set; } = "";
    public string Temporada { get; set; } = "";
    public string EstadoFisico { get; set; } = "Nueva";
    public DateOnly? FechaCompra { get; set; }
    public int CostoCentavos { get; set; }
    public decimal Costo => CostoCentavos / 100m;
    public string Observaciones { get; set; } = "";
    public string Proveedor { get; set; } = "";
    public bool FueRegalo { get; set; }
    public string RegaloDe { get; set; } = "";
    public string ImagenRuta { get; set; } = "";
    public bool Activa { get; set; } = true;

    public override string ToString() => Nombre;
}