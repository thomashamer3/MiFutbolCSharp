using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Domain.Entities;

public sealed class Equipo
{
    public long Id { get; set; }
    public string Nombre { get; set; } = "";
    public TipoEquipo Tipo { get; set; }
    public TipoFutbol TipoFutbol { get; set; }

    /// <summary>Partido al que está asignado; null = ninguno.</summary>
    public long? PartidoId { get; set; }

    public bool Activa { get; set; } = true;
    public string ImagenRuta { get; set; } = "";
    public List<Jugador> Jugadores { get; set; } = [];

    public override string ToString() => Nombre;
}

public sealed class Jugador
{
    public string Nombre { get; set; } = "";
    public int Numero { get; set; }
    public PosicionJugador Posicion { get; set; } = PosicionJugador.Delantero;
    public bool EsCapitan { get; set; }

    public string PosicionTexto => Posicion.Descripcion();
    public string CapitanTexto => EsCapitan ? "Sí" : "";
}
