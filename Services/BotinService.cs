using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Services;

public sealed class BotinService
{
    private readonly BotinRepository _repo;

    public BotinService(BotinRepository repo) => _repo = repo;

    public Task<List<BotinListItem>> ObtenerListaAsync(
        bool? activa = null, string? buscar = null, CancellationToken ct = default)
        => _repo.GetListAsync(activa, buscar, ct);

    public Task<Botin?> ObtenerAsync(long id, CancellationToken ct = default)
        => _repo.GetByIdAsync(id, ct);

    public Task<List<Botin>> ObtenerTodosAsync(bool incluirInactivos = true, CancellationToken ct = default)
        => _repo.GetAllAsync(incluirInactivos, ct);

    public Task<List<Botin>> ObtenerActivosAsync(CancellationToken ct = default)
        => _repo.GetAllAsync(false, ct);

    public async Task<long> GuardarAsync(Botin b, bool esNuevo, CancellationToken ct = default)
    {
        b.Nombre = b.Nombre.Trim();
        b.ImagenRuta = b.ImagenRuta.Trim();
        if (string.IsNullOrWhiteSpace(b.Nombre))
        {
            throw new ValidationException("El nombre es obligatorio.");
        }

        if (b.Nombre.Length > 100)
        {
            throw new ValidationException("El nombre no puede superar los 100 caracteres.");
        }

        if (b.ImagenRuta.Length > 1024)
        {
            throw new ValidationException("La ruta de la imagen no puede superar los 1024 caracteres.");
        }

        if (esNuevo)
        {
            return await _repo.InsertAsync(b, ct);
        }

        await _repo.UpdateAsync(b, ct);
        return b.Id;
    }

    public Task<int> ContarPartidosAsync(long id, CancellationToken ct = default)
        => _repo.CountPartidosAsync(id, ct);

    public Task<int> ContarActivosAsync(CancellationToken ct = default)
        => _repo.CountActivosAsync(ct);

    public Task CambiarActivaAsync(long id, bool activa, CancellationToken ct = default)
        => _repo.SetActivaAsync(id, activa, ct);

    public Task CambiarSorteadaAsync(long id, bool sorteada, CancellationToken ct = default)
        => _repo.SetSorteadaAsync(id, sorteada, ct);

    public async Task EliminarAsync(long id, CancellationToken ct = default)
    {
        int usos = await _repo.CountPartidosAsync(id, ct);
        if (usos > 0)
        {
            throw new ValidationException(
                $"El botín está asociado a {usos} partido(s) y no se puede eliminar.");
        }

        await _repo.DeleteAsync(id, ct);
    }

    public Task<long?> ObtenerPredeterminadoAsync(CancellationToken ct = default)
        => _repo.GetPredeterminadoIdAsync(ct);

    public async Task EstablecerPredeterminadoAsync(long? id, CancellationToken ct = default)
    {
        if (id.HasValue)
        {
            Botin botin = await _repo.GetByIdAsync(id.Value, ct)
                ?? throw new ValidationException("El botín seleccionado no existe.");
            if (!botin.Activa)
            {
                throw new ValidationException("El botín debe estar activo para ser predeterminado.");
            }
        }

        await _repo.SetPredeterminadoAsync(id, ct);
    }
}