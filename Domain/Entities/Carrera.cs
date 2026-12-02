namespace MiFutbolC.Domain.Entities;

/// <summary>Ficha única del jugador (fila 1). Altura y peso null = sin dato.</summary>
public sealed class CarreraIdentidad
{
    public string Nombre { get; set; } = "";

    /// <summary>0 = sin dato.</summary>
    public int Edad { get; set; }

    public string PieHabil { get; set; } = "Derecho";
    public string Posiciones { get; set; } = "";
    public double? AlturaCm { get; set; }
    public double? PesoKg { get; set; }
    public string Estilo { get; set; } = "";
    public int Dorsal { get; set; }
    public string Objetivos { get; set; } = "";
    public string Historia { get; set; } = "";
}

/// <summary>Partido marcado por el usuario como momento importante (uno por partido).</summary>
public sealed class HitoCarrera
{
    public long Id { get; set; }
    public long PartidoId { get; set; }
    public string Tipo { get; set; } = "";
    public string Nota { get; set; } = "";
}
