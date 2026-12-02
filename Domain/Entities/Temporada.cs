using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Domain.Entities;

public sealed class Temporada
{
    public long Id { get; set; }
    public string Nombre { get; set; } = "";
    public DateTime Inicio { get; set; } = new(DateTime.Today.Year, 1, 1);
    public DateTime Fin { get; set; } = new(DateTime.Today.Year, 12, 31);
    public string Descripcion { get; set; } = "";

    /// <summary>Torneos asociados; cada torneo pertenece a una sola temporada.</summary>
    public List<long> TorneoIds { get; set; } = [];

    /// <summary>Se deriva de las fechas: MiFutbolC lo guardaba y quedaba viejo.</summary>
    public EstadoTemporada Estado(DateTime hoy)
        => hoy.Date < Inicio ? EstadoTemporada.Planificada
            : hoy.Date > Fin ? EstadoTemporada.Finalizada
            : EstadoTemporada.Activa;

    public override string ToString() => Nombre;
}

public sealed record FaseTemporada(string Nombre, DateTime Inicio, DateTime Fin)
{
    public string InicioTexto => Inicio.ToString("dd/MM/yyyy");
    public string FinTexto => Fin.ToString("dd/MM/yyyy");
}

/// <summary>Balance de un año de partidos propios (posiciones.c de MiFutbolC).</summary>
public sealed record BalanceAnual(string Anio, int Ganados, int Empatados, int Perdidos, int GolesFavor, int GolesContra)
{
    public int Jugados => Ganados + Empatados + Perdidos;
    public int Puntos => Ganados * 3 + Empatados;
    public int Diferencia => GolesFavor - GolesContra;
    public double PorcentajeVictorias => Jugados == 0 ? 0 : Ganados * 100.0 / Jugados;
}
