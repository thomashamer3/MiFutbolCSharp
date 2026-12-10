using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Domain.ViewModels;

public interface IListItem
{
    long Id { get; }
}

public sealed class CamisetaListItem : IListItem
{
    public long Id { get; init; }
    public string Nombre { get; init; } = "";
    public string Marca { get; init; } = "";
    public string Temporada { get; init; } = "";
    public string EstadoFisico { get; init; } = "";
    public bool Activa { get; init; }
    public int Partidos { get; init; }
    public long Goles { get; init; }
    public int Victorias { get; init; }
    public string ImagenRuta { get; init; } = "";

    public string ActivaTexto => Activa ? "Sí" : "No";
}

public sealed class CanchaListItem : IListItem
{
    public long Id { get; init; }
    public string Nombre { get; init; } = "";
    public string Localidad { get; init; } = "";
    public int TipoCancha { get; init; }
    public int Superficie { get; init; }
    public int TechadaEstado { get; init; }
    public int PrecioDiaCentavos { get; init; }
    public int PrecioNocheCentavos { get; init; }
    public bool Activa { get; init; }
    public int Partidos { get; init; }
    public string ImagenRuta { get; init; } = "";

    public string TipoTexto => CanchaCatalogs.DescribirTipo(TipoCancha);
    public string SuperficieTexto => CanchaCatalogs.DescribirSuperficie(Superficie);
    public string TechadaTexto => ((Enums.TechadaEstado)TechadaEstado).Descripcion();
    public decimal PrecioDia => PrecioDiaCentavos / 100m;
    public decimal PrecioNoche => PrecioNocheCentavos / 100m;
    public string ActivaTexto => Activa ? "Sí" : "No";
}

public sealed class BotinListItem : IListItem
{
    public long Id { get; init; }
    public string Nombre { get; init; } = "";
    public bool Activa { get; init; }
    public bool Sorteada { get; init; }
    public bool Predeterminado { get; init; }
    public int Usos { get; init; }
    public string ImagenRuta { get; init; } = "";

    public string ActivaTexto => Activa ? "Sí" : "No";
    public string SorteadaTexto => Sorteada ? "Sí" : "No";
    public string PredeterminadoTexto => Predeterminado ? "Sí" : "No";
}

public sealed class PartidoListItem : IListItem
{
    public long Id { get; init; }
    public TipoPartido Tipo { get; init; }
    public DateTime FechaHora { get; init; }
    public string Cancha { get; init; } = "";
    public string Rival { get; init; } = "";
    public int Goles { get; init; }
    public int Asistencias { get; init; }
    public ResultadoPartido Resultado { get; init; }
    public string Camiseta { get; init; } = "";
    public string Botin { get; init; } = "";
    public int Rendimiento { get; init; }
    public int PrecioCentavos { get; init; }
    public string Tags { get; init; } = "";
    public Clima Clima { get; init; }
    public long CamisetaId { get; init; }
    public long CanchaId { get; init; }

    /// <summary>Estado de ánimo 1-10; 0 = sin calificar.</summary>
    public int EstadoAnimo { get; init; }

    public string TipoTexto => Tipo.Descripcion();
    public string ResultadoTexto => Resultado.Descripcion();
    public string FechaTexto => FechaHora.ToString("dd/MM/yyyy HH:mm");
    public decimal Precio => PrecioCentavos / 100m;
    public string BotinTexto => string.IsNullOrWhiteSpace(Botin) ? "(Sin botín)" : Botin;
    public string ClimaTexto => Clima.Descripcion();
}

public sealed class LesionListItem : IListItem
{
    public long Id { get; init; }
    public string Jugador { get; init; } = "";
    public string Tipo { get; init; } = "";
    public string Descripcion { get; init; } = "";
    public DateTime Fecha { get; init; }
    public string Camiseta { get; init; } = "";
    public long CamisetaId { get; init; }
    public EstadoLesion Estado { get; init; }
    public string Partido { get; init; } = "";
    public string Cancha { get; init; } = "";

    public string FechaTexto => Fecha.ToString("dd/MM/yyyy HH:mm");
    public string EstadoTexto => Estado.Descripcion();
}

public sealed class DashboardStats
{
    public int CamisetasActivas { get; init; }
    public int CanchasActivas { get; init; }
    public int BotinesActivos { get; init; }
    public int PartidosDelMes { get; init; }
    public int LesionesActivas { get; init; }
    public int PartidosTotales { get; init; }
    public int GolesDelMes { get; init; }
    public int AsistenciasDelMes { get; init; }
}

public sealed class OpcionDestino
{
    public long Id { get; init; }
    public string Nombre { get; init; } = "";

    public override string ToString() => Nombre;
}