using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Domain.Entities;

public sealed class MovimientoFinanciero
{
    public long Id { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Today;
    public TipoMovimiento Tipo { get; set; } = TipoMovimiento.Gasto;
    public CategoriaFinanciera Categoria { get; set; } = CategoriaFinanciera.Otros;
    public string Descripcion { get; set; } = "";

    /// <summary>Monto en centavos.</summary>
    public long Monto { get; set; }

    public string Item { get; set; } = "";
}
