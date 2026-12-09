using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Services;

public sealed class CanchaService
{
    private readonly CanchaRepository _repo;

    public CanchaService(CanchaRepository repo) => _repo = repo;

    public Task<List<CanchaListItem>> ObtenerListaAsync(
        bool? activa = null, string? buscar = null, CancellationToken ct = default)
        => _repo.GetListAsync(activa, buscar, ct);

    public Task<Cancha?> ObtenerAsync(long id, CancellationToken ct = default)
        => _repo.GetByIdAsync(id, ct);

    public Task<List<Cancha>> ObtenerTodasAsync(bool incluirInactivas = true, CancellationToken ct = default)
        => _repo.GetAllAsync(incluirInactivas, ct);

    public Task<List<Cancha>> ObtenerActivasAsync(CancellationToken ct = default)
        => _repo.GetAllAsync(false, ct);

    public async Task<long> GuardarAsync(
        Cancha c, bool esNueva, bool modoCompleto, CancellationToken ct = default)
    {
        Normalizar(c);
        Validar(c, modoCompleto);

        if (esNueva)
        {
            return await _repo.InsertAsync(c, ct);
        }

        await _repo.UpdateAsync(c, ct);
        return c.Id;
    }

    private static void Normalizar(Cancha c)
    {
        c.Nombre = c.Nombre.Trim();
        c.Telefono = c.Telefono.Trim();
        c.Direccion = c.Direccion.Trim();
        c.Localidad = c.Localidad.Trim();
        c.Descripcion = c.Descripcion.Trim();
        c.ImagenRuta = c.ImagenRuta.Trim();
    }

    private static void Validar(Cancha c, bool modoCompleto)
    {
        if (string.IsNullOrWhiteSpace(c.Nombre))
        {
            throw new ValidationException("El nombre es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(c.Direccion))
        {
            throw new ValidationException("La dirección es obligatoria.");
        }

        ValidarLargo(c.Nombre, 120, "El nombre no puede");
        ValidarLargo(c.Telefono, 40, "El teléfono no puede");
        ValidarLargo(c.Direccion, 199, "La dirección no puede");
        ValidarLargo(c.Localidad, 100, "La localidad no puede");
        ValidarLargo(c.ImagenRuta, 1024, "La ruta de la imagen no puede");

        if (c.Descripcion.Length > 200)
        {
            throw new ValidationException("La descripción no puede superar los 200 caracteres.");
        }

        if (c.PrecioDiaCentavos < 0 || c.PrecioNocheCentavos < 0)
        {
            throw new ValidationException("Los precios deben ser mayores o iguales a 0.");
        }

        if (c.CantidadCanchas < 1)
        {
            throw new ValidationException("La cantidad de canchas debe ser al menos 1.");
        }

        if (!modoCompleto)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(c.Localidad))
        {
            throw new ValidationException("La localidad es obligatoria.");
        }

        if (string.IsNullOrWhiteSpace(c.Telefono) || !c.Telefono.Any(char.IsDigit))
        {
            throw new ValidationException("El teléfono debe contener al menos un dígito.");
        }

        if (CanchaCatalogs.DecodificarTipo(c.TipoCancha).Count == 0)
        {
            throw new ValidationException("Seleccione al menos un tipo de cancha.");
        }

        if (CanchaCatalogs.DecodificarSuperficie(c.Superficie).Count == 0)
        {
            throw new ValidationException("Seleccione al menos una superficie.");
        }

        if (c.TechadaEstado is < 0 or > 2)
        {
            throw new ValidationException("El estado de techada no es válido.");
        }

        bool tieneApertura = c.HorarioAperturaMin >= 0;
        bool tieneCierre = c.HorarioCierreMin >= 0;
        if (tieneApertura != tieneCierre)
        {
            throw new ValidationException("Debe indicar apertura y cierre juntos, o dejar ambos vacíos.");
        }

        if (tieneApertura)
        {
            if (c.HorarioAperturaMin > 1439 || c.HorarioCierreMin > 1439)
            {
                throw new ValidationException("El horario debe estar entre 00:00 y 23:59.");
            }

            if (c.HorarioAperturaMin >= c.HorarioCierreMin)
            {
                throw new ValidationException("La apertura debe ser anterior al cierre.");
            }
        }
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
            throw new ValidationException("La cancha de destino debe ser distinta de la cancha a eliminar.");
        }

        Cancha destino = await _repo.GetByIdAsync(destinoId, ct)
            ?? throw new ValidationException("La cancha de destino no existe.");
        if (!destino.Activa)
        {
            throw new ValidationException("La cancha de destino debe estar activa.");
        }

        await _repo.ReasignarYEliminarAsync(origenId, destinoId, ct);
    }

    public Task EliminarConPartidosAsync(long id, CancellationToken ct = default)
        => _repo.EliminarConPartidosAsync(id, ct);

    public async Task<List<Cancha>> ObtenerDestinosAsync(long origenId, CancellationToken ct = default)
    {
        var lista = await _repo.GetAllAsync(incluirInactivas: false, ct);
        return lista.Where(c => c.Id != origenId).ToList();
    }
}