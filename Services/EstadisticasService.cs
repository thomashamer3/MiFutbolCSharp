using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain.Estadisticas;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Services;

public sealed class EstadisticasService
{
    private readonly EstadisticasRepository _repo;

    private readonly PartidoRepository _partidos;

    public EstadisticasService(EstadisticasRepository repo, PartidoRepository partidos)
    {
        _repo = repo;
        _partidos = partidos;
    }

    public Task<DashboardStats> ObtenerPanelAsync(DateTime hoy, CancellationToken ct = default)
        => _repo.ObtenerPanelAsync(hoy, ct);

    /// <summary>Listado completo de partidos, más reciente primero, para calcular en memoria.</summary>
    public Task<List<PartidoListItem>> ObtenerPartidosAsync(CancellationToken ct = default)
        => _partidos.GetListAsync(new PartidoFiltro(), ct);

    public static ResumenEstadisticas Calcular(IReadOnlyList<PartidoListItem> partidos, DateTime hoy)
        => EstadisticasPartidos.Calcular(partidos, hoy);
}
