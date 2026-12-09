namespace MiFutbolC.Domain.Entities;

/// <summary>Lo que hizo un compañero en un partido (quimica_jugador_estadistica).</summary>
public sealed class EstadisticaQuimica
{
    public long Id { get; set; }
    public long PartidoId { get; set; }
    public string Jugador { get; set; } = "";
    public string Posicion { get; set; } = "";
    public int Goles { get; set; }

    /// <summary>Veces que el compañero asistió al usuario.</summary>
    public int AsistenciasAlUsuario { get; set; }

    /// <summary>Veces que el usuario asistió al compañero.</summary>
    public int AsistenciasDelUsuario { get; set; }

    /// <summary>1-10.</summary>
    public int Rating { get; set; } = 5;
    public string Comentario { get; set; } = "";

    /// <summary>Fecha del partido tal como se guardó (la completa la consulta).</summary>
    public string FechaTexto { get; init; } = "—";
}
