using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Services;

public sealed class LesionService
{
    private readonly LesionRepository _repo;

    private readonly CamisetaRepository _camisetas;

    private readonly PartidoRepository _partidos;

    private readonly CanchaRepository _canchas;

    public LesionService(
        LesionRepository repo,
        CamisetaRepository camisetas,
        PartidoRepository partidos,
        CanchaRepository canchas)
    {
        _repo = repo;
        _camisetas = camisetas;
        _partidos = partidos;
        _canchas = canchas;
    }

    public Task<List<LesionListItem>> ObtenerListaAsync(
        EstadoLesion? estado = null, string? buscar = null, CancellationToken ct = default)
        => _repo.GetListAsync(estado, buscar, ct);

    public Task<Lesion?> ObtenerAsync(long id, CancellationToken ct = default)
        => _repo.GetByIdAsync(id, ct);

    public Task<List<Camiseta>> ObtenerCamisetasAsync(CancellationToken ct = default)
        => _camisetas.GetAllAsync(incluirInactivas: true, ct);

    public Task<List<PartidoListItem>> ObtenerPartidosAsync(CancellationToken ct = default)
        => _partidos.GetListAsync(new PartidoFiltro(), ct);

    public Task<List<Cancha>> ObtenerCanchasAsync(CancellationToken ct = default)
        => _canchas.GetAllAsync(incluirInactivas: true, ct);

    public async Task<long> GuardarAsync(Lesion l, bool esNueva, CancellationToken ct = default)
    {
        l.Jugador = string.IsNullOrWhiteSpace(l.Jugador)
            ? (string.IsNullOrWhiteSpace(Environment.UserName) ? "Usuario Desconocido" : Environment.UserName)
            : l.Jugador.Trim();
        l.Tipo = l.Tipo.Trim();
        l.Descripcion = l.Descripcion.Trim();

        if (string.IsNullOrWhiteSpace(l.Tipo))
        {
            throw new ValidationException("El tipo de lesión es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(l.Descripcion))
        {
            throw new ValidationException("La descripción es obligatoria.");
        }

        ValidarLargo(l.Jugador, 100, "El jugador no puede");
        ValidarLargo(l.Tipo, 100, "El tipo de lesión no puede");
        ValidarLargo(l.Descripcion, 1000, "La descripción no puede");

        if (l.Fecha == default)
        {
            throw new ValidationException("La fecha es obligatoria.");
        }

        if (!Enum.IsDefined(l.Estado))
        {
            throw new ValidationException("El estado de la lesión no es válido.");
        }

        if (!await _repo.ExisteCamisetaAsync(l.CamisetaId, ct))
        {
            throw new ValidationException("La camiseta seleccionada no existe.");
        }

        if (l.PartidoId.HasValue && !await _repo.ExistePartidoAsync(l.PartidoId.Value, ct))
        {
            throw new ValidationException("El partido seleccionado no existe.");
        }

        if (esNueva)
        {
            return await _repo.InsertAsync(l, ct);
        }

        await _repo.UpdateAsync(l, ct);
        return l.Id;
    }

    private static void ValidarLargo(string valor, int maximo, string sujeto)
    {
        if (valor.Length > maximo)
        {
            throw new ValidationException($"{sujeto} superar los {maximo} caracteres.");
        }
    }

    /// <summary>Estado siguiente del ciclo de MiFutbolC: Activa → En tratamiento → Mejorando → Recuperado; Recuperado → Recaída; Recaída → En tratamiento.</summary>
    public static EstadoLesion SiguienteEstado(EstadoLesion estado) => estado switch
    {
        EstadoLesion.Activa => EstadoLesion.EnTratamiento,
        EstadoLesion.EnTratamiento => EstadoLesion.Mejorando,
        EstadoLesion.Mejorando => EstadoLesion.Recuperado,
        EstadoLesion.Recuperado => EstadoLesion.Recaida,
        _ => EstadoLesion.EnTratamiento
    };

    /// <summary>Avanza la lesión al estado siguiente pasando por las mismas validaciones que la edición.</summary>
    public async Task<EstadoLesion> AvanzarEstadoAsync(long id, CancellationToken ct = default)
    {
        Lesion lesion = await _repo.GetByIdAsync(id, ct)
                        ?? throw new ValidationException("La lesión ya no existe.");
        lesion.Estado = SiguienteEstado(lesion.Estado);
        await GuardarAsync(lesion, esNueva: false, ct);
        return lesion.Estado;
    }

    public Task EliminarAsync(long id, CancellationToken ct = default)
        => _repo.DeleteAsync(id, ct);

    public Task<int> ContarActivasAsync(CancellationToken ct = default)
        => _repo.CountActivasAsync(ct);
}