using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Domain.Entities;

public sealed class Tienda
{
    public long Id { get; set; }
    public string Nombre { get; set; } = "";
    public TipoTienda Tipo { get; set; } = TipoTienda.Online;
    public string Url { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Whatsapp { get; set; } = "";
    public string Instagram { get; set; } = "";
    public string Email { get; set; } = "";
    public ProductosTienda Productos { get; set; }
    public RangoPrecio RangoPrecio { get; set; }
    public bool TieneEnvio { get; set; }
    public bool MercadoPago { get; set; }

    /// <summary>1-10; 0 = sin calificar.</summary>
    public int Rating { get; set; }

    public bool Favorito { get; set; }
    public string Notas { get; set; } = "";

    /// <summary>Compras de equipamiento hechas en la tienda (centavos): las calcula la consulta.</summary>
    public int Compras { get; init; }

    public long Gastado { get; init; }

    public string FavoritoTexto => Favorito ? "★" : "";
    public string TipoTexto => Tipo.Descripcion();
    public string RangoTexto => RangoPrecio.Descripcion();
    public string RatingTexto => Rating == 0 ? "—" : $"{Rating}/10";
    public string EnvioTexto => TieneEnvio ? "Sí" : "No";
    public decimal GastadoPesos => Gastado / 100m;

    public string ProductosTexto => string.Join(", ", EnumHelper.OpcionesSinCero<ProductosTienda>()
        .Where(o => Productos.HasFlag(o.Valor)).Select(o => o.Texto));

    public string Contacto => new[] { Telefono, Whatsapp, Instagram, Email }.FirstOrDefault(c => c.Length > 0) ?? "";
}