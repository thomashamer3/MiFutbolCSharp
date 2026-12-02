namespace MiFutbolC.Domain.Entities;

/// <summary>Amigo del ranking, con estadísticas cargadas a mano.</summary>
public sealed class Amigo
{
    public const int MaximoEstadistica = 9999;

    public long Id { get; set; }

    public string Nombre { get; set; } = "";

    public string Posicion { get; set; } = "";

    public int Goles { get; set; }

    public int Asistencias { get; set; }

    public int Partidos { get; set; }

    /// <summary>1 a 10; 0 = sin calificar.</summary>
    public int MejorRendimiento { get; set; }

    public string Notas { get; set; } = "";
}
