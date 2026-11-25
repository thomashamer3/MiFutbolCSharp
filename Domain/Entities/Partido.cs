using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Domain.Entities;

public sealed class Partido
{
    public long Id { get; set; }
    public long CanchaId { get; set; }
    public long CamisetaId { get; set; }
    public long? BotinId { get; set; }
    public DateTime FechaHora { get; set; } = DateTime.Now;
    public int Goles { get; set; }
    public int Asistencias { get; set; }
    public string GolesDetalle { get; set; } = "";
    public string AsistenciasDetalle { get; set; } = "";
    public ResultadoPartido Resultado { get; set; }
    public int GolesEquipo { get; set; } = -1;
    public int GolesRival { get; set; } = -1;
    public int GolesEnContra { get; set; }
    public int DiferenciaGol { get; set; }
    public int RendimientoGeneral { get; set; }
    public int Cansancio { get; set; }
    public int EstadoAnimo { get; set; }
    public string ComentarioPersonal { get; set; } = "";
    public Clima Clima { get; set; }
    public FranjaHoraria Dia { get; set; }
    public int Precio { get; set; }
    public TipoPartido TipoPartido { get; set; } = TipoPartido.Amistoso;
    public string RivalNombre { get; set; } = "";
    public string TipoRival { get; set; } = "";
    public string FormatoPartido { get; set; } = "";
    public string PosicionJugada { get; set; } = "";
    public int MinutosJugados { get; set; }
    public int Intensidad { get; set; }
    public EstadoCancha EstadoCancha { get; set; }
    public Tarjeta Tarjeta { get; set; } = Tarjeta.No;
    public DolorFisico DolorFisico { get; set; }
    public Arbitraje ArbitrajeScore { get; set; }
    public int RatingTecnico { get; set; }
    public int RatingFisico { get; set; }
    public int RatingMental { get; set; }
    public string LoMejor { get; set; } = "";
    public string QueMejorar { get; set; } = "";
    public string Tags { get; set; } = "";
    public string EventosClave { get; set; } = "";
    public AtajasteTodo AtajasteTodo { get; set; }

    public string DescripcionCorta =>
        $"{FechaHora:dd/MM/yyyy} · {TipoPartido.Descripcion()}" +
        (string.IsNullOrWhiteSpace(RivalNombre) ? "" : $" vs {RivalNombre}");
}