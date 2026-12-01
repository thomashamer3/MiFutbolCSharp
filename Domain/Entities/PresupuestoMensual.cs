namespace MiFutbolC.Domain.Entities;

public sealed class PresupuestoMensual
{
    public long Id { get; set; }

    /// <summary>Mes en formato yyyy-MM (único).</summary>
    public string MesAnio { get; set; } = "";

    /// <summary>Centavos.</summary>
    public long PresupuestoTotal { get; set; }

    /// <summary>Centavos.</summary>
    public long LimiteGasto { get; set; }

    public bool Alertas { get; set; } = true;
}
