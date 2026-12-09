using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Services;

public sealed class CamisetaService
{
    private readonly CamisetaRepository _repo;

    public CamisetaService(CamisetaRepository repo) => _repo = repo;

    public Task<List<CamisetaListItem>> ObtenerListaAsync(
        bool? activa = null, string? buscar = null, CancellationToken ct = default)
        => _repo.GetListAsync(activa, buscar, ct);

    public Task<Camiseta?> ObtenerAsync(long id, CancellationToken ct = default)
        => _repo.GetByIdAsync(id, ct);

    public Task<List<Camiseta>> ObtenerTodasAsync(bool incluirInactivas = false, CancellationToken ct = default)
        => _repo.GetAllAsync(incluirInactivas, ct);

    public Task<List<Camiseta>> ObtenerActivasAsync(CancellationToken ct = default)
        => _repo.GetAllAsync(false, ct);

    public async Task<long> GuardarAsync(
        Camiseta c, bool esNueva, bool modoAvanzado, CancellationToken ct = default)
    {
        Normalizar(c);
        Validar(c, modoAvanzado);

        if (esNueva)
        {
            return await _repo.InsertAsync(c, ct);
        }

        await _repo.UpdateAsync(c, ct);
        return c.Id;
    }

    private static void Normalizar(Camiseta c)
    {
        c.Nombre = c.Nombre.Trim();
        c.ColorPrincipal = c.ColorPrincipal.Trim();
        c.ColorSecundario = c.ColorSecundario.Trim();
        c.Marca = c.Marca.Trim();
        c.Modelo = c.Modelo.Trim();
        c.Temporada = c.Temporada.Trim();
        c.EstadoFisico = EnumHelper.DescribirEstadoFisico(c.EstadoFisico);
        c.Observaciones = c.Observaciones.Trim();
        c.Proveedor = c.Proveedor.Trim();
        c.RegaloDe = c.FueRegalo ? c.RegaloDe.Trim() : "";
        c.ImagenRuta = c.ImagenRuta.Trim();
    }

    private static void Validar(Camiseta c, bool modoAvanzado)
    {
        if (string.IsNullOrWhiteSpace(c.Nombre))
        {
            throw new ValidationException("El nombre es obligatorio.");
        }

        if (c.Nombre.Length > 100)
        {
            throw new ValidationException("El nombre no puede superar los 100 caracteres.");
        }

        if (c.Observaciones.Length > 240)
        {
            throw new ValidationException("Las observaciones no pueden superar los 240 caracteres.");
        }

        ValidarLargo(c.ColorPrincipal, 80, "El color principal no puede");
        ValidarLargo(c.ColorSecundario, 80, "El color secundario no puede");
        ValidarLargo(c.Marca, 80, "La marca no puede");
        ValidarLargo(c.Modelo, 80, "El modelo no puede");
        ValidarLargo(c.Temporada, 39, "La temporada no puede");
        ValidarLargo(c.EstadoFisico, 39, "El estado físico no puede");
        ValidarLargo(c.Proveedor, 119, "El proveedor no puede");
        ValidarLargo(c.RegaloDe, 100, "El regalo de no puede");
        ValidarLargo(c.ImagenRuta, 1024, "La ruta de la imagen no puede");

        if (c.CostoCentavos < 0)
        {
            throw new ValidationException("El costo debe ser un número mayor o igual a 0.");
        }

        if (c.FueRegalo && string.IsNullOrWhiteSpace(c.RegaloDe))
        {
            throw new ValidationException("Indique de quién fue el regalo.");
        }

        if (!modoAvanzado)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(c.ColorPrincipal)) throw new ValidationException("El color principal es obligatorio.");
        if (string.IsNullOrWhiteSpace(c.ColorSecundario)) throw new ValidationException("El color secundario es obligatorio.");
        if (string.IsNullOrWhiteSpace(c.Marca)) throw new ValidationException("La marca es obligatoria.");
        if (string.IsNullOrWhiteSpace(c.Modelo)) throw new ValidationException("El modelo es obligatorio.");
        if (string.IsNullOrWhiteSpace(c.Temporada)) throw new ValidationException("La temporada es obligatoria.");
        if (string.IsNullOrWhiteSpace(c.Proveedor)) throw new ValidationException("El proveedor es obligatorio.");
        if (c.FechaCompra is null) throw new ValidationException("La fecha de compra es obligatoria en el modo avanzado.");
    }

    private static void ValidarLargo(string valor, int maximo, string sujeto)
    {
        if (valor.Length > maximo)
        {
            throw new ValidationException($"{sujeto} superar los {maximo} caracteres.");
        }
    }

    public Task<int> ContarPartidosAsync(long id, CancellationToken ct = default)
        => _repo.CountPartidosAsync(id, ct);

    public Task<int> ContarLesionesAsync(long id, CancellationToken ct = default)
        => _repo.CountLesionesAsync(id, ct);

    public Task<int> ContarActivasAsync(CancellationToken ct = default)
        => _repo.CountActivasAsync(ct);

    public Task CambiarActivaAsync(long id, bool activa, CancellationToken ct = default)
        => _repo.SetActivaAsync(id, activa, ct);

    public Task EliminarAsync(long id, CancellationToken ct = default)
        => _repo.DeleteAsync(id, ct);

    public async Task ReasignarYEliminarAsync(long origenId, long destinoId, CancellationToken ct = default)
    {
        if (origenId == destinoId)
        {
            throw new ValidationException("La camiseta de destino debe ser distinta de la camiseta a eliminar.");
        }

        Camiseta destino = await _repo.GetByIdAsync(destinoId, ct)
            ?? throw new ValidationException("La camiseta de destino no existe.");
        if (!destino.Activa)
        {
            throw new ValidationException("La camiseta de destino debe estar activa.");
        }

        await _repo.ReasignarYEliminarAsync(origenId, destinoId, ct);
    }

    public Task EliminarConPartidosAsync(long id, CancellationToken ct = default)
        => _repo.EliminarConPartidosAsync(id, ct);

    public async Task<List<Camiseta>> ObtenerDestinosAsync(long origenId, CancellationToken ct = default)
    {
        var lista = await _repo.GetAllAsync(incluirInactivas: false, ct);
        return lista.Where(c => c.Id != origenId).ToList();
    }
}