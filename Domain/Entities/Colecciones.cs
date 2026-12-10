using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Domain.Entities;

public sealed class Coleccion
{
    public long Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";

    /// <summary>Cantidad de ítems y valor total (centavos): los calcula la consulta.</summary>
    public int Items { get; init; }

    public long ValorTotal { get; init; }
    public decimal ValorPesos => ValorTotal / 100m;
}

public sealed class InventarioItem
{
    public long Id { get; set; }
    public TipoInventario Tipo { get; set; } = TipoInventario.Accesorio;

    /// <summary>Nombre propio. Con camiseta vinculada es una copia: sobrevive si la camiseta se elimina.</summary>
    public string Nombre { get; set; } = "";

    public EstadoInventario Estado { get; set; }

    /// <summary>Valor estimado en centavos.</summary>
    public long Valor { get; set; }

    public DateTime? FechaCompra { get; set; }
    public long? CamisetaId { get; set; }

    public string CamisetaNombre { get; init; } = "";
    public HashSet<long> ColeccionIds { get; } = [];
    public string ColeccionesTexto { get; set; } = "";

    public string NombreVisible => CamisetaId.HasValue ? CamisetaNombre
        : Nombre.Length > 0 ? Nombre : "(Camiseta eliminada)";

    public string TipoTexto => Tipo.Descripcion();
    public string EstadoTexto => Estado.Descripcion();
    public string FechaTexto => FechaCompra?.ToString("dd/MM/yyyy") ?? "";
    public decimal ValorPesos => Valor / 100m;

    public override string ToString() => $"{NombreVisible} · {TipoTexto}";
}

/// <summary>Compra de equipamiento (equipamiento_historial.c), con la tienda si se conoce.</summary>
public sealed class Equipamiento
{
    public long Id { get; set; }
    public TipoEquipamiento Tipo { get; set; } = TipoEquipamiento.Botines;
    public string Marca { get; set; } = "";
    public string Modelo { get; set; } = "";
    public DateTime? FechaCompra { get; set; }

    /// <summary>Precio en centavos.</summary>
    public long Precio { get; set; }

    public int PartidosUsados { get; set; }
    public EstadoEquipamiento EstadoFisico { get; set; } = EstadoEquipamiento.Nuevo;
    public int Rating { get; set; } = 5;
    public string Notas { get; set; } = "";
    public bool Activo { get; set; } = true;
    public long? TiendaId { get; set; }

    public string TiendaNombre { get; init; } = "";

    public string Nombre => $"{Marca} {Modelo}".Trim();
    public string TipoTexto => Tipo.Descripcion();
    public string EstadoTexto => EstadoFisico.Descripcion();
    public string ActivoTexto => Activo ? "Sí" : "No";
    public string RatingTexto => $"{Rating}/10";
    public string FechaTexto => FechaCompra?.ToString("dd/MM/yyyy") ?? "";
    public decimal PrecioPesos => Precio / 100m;

    /// <summary>Pesos por partido; nulo si todavía no se usó.</summary>
    public decimal? CostoPorPartido => PartidosUsados > 0 ? PrecioPesos / PartidosUsados : null;
}