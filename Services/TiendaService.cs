using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Infrastructure;
using System.Net.Mail;

namespace MiFutbolC.Services;

public sealed record ResumenTiendas(
    int Cantidad,
    int Favoritas,
    int Calificadas,
    double? RatingPromedio,
    int Compras,
    long Gastado,
    Tienda? MayorGasto,
    IReadOnlyList<(string Nombre, int Cantidad)> PorTipo,
    IReadOnlyList<(string Nombre, int Cantidad)> PorProducto);

/// <summary>Tiendas deportivas (opción 19 de MiFutbolC). Sus compras son el historial de equipamiento.</summary>
public sealed class TiendaService
{
    private readonly TiendaRepository _repo;

    public TiendaService(TiendaRepository repo) => _repo = repo;

    public Task<List<Tienda>> ObtenerTodasAsync(CancellationToken ct = default) => _repo.GetAllAsync(ct);

    public async Task<long> GuardarAsync(Tienda t, CancellationToken ct = default)
    {
        t.Nombre = t.Nombre.Trim();
        t.Url = t.Url.Trim();
        t.Direccion = t.Direccion.Trim();
        t.Telefono = t.Telefono.Trim();
        t.Whatsapp = t.Whatsapp.Trim();
        t.Instagram = t.Instagram.Trim();
        t.Email = t.Email.Trim();
        t.Notas = t.Notas.Trim();
        if (t.Nombre.Length is 0 or > 100)
        {
            throw new ValidationException("El nombre de la tienda debe tener entre 1 y 100 caracteres.");
        }

        if (t.Direccion.Length > 300 || t.Telefono.Length > 50 || t.Whatsapp.Length > 50
            || t.Instagram.Length > 100 || t.Email.Length > 100 || t.Notas.Length > 500)
        {
            throw new ValidationException("Alguno de los datos de contacto o las notas es demasiado largo.");
        }

        if (!Enum.IsDefined(t.Tipo) || !Enum.IsDefined(t.RangoPrecio) || (int)t.Productos is < 0 or > 31)
        {
            throw new ValidationException("El tipo, el rango de precio o los productos no son válidos.");
        }

        if (t.Rating is < 0 or > 10)
        {
            throw new ValidationException("La calificación va de 1 a 10 (0: sin calificar).");
        }

        if (t.Email.Length > 0 && !MailAddress.TryCreate(t.Email, out _))
        {
            throw new ValidationException("El correo electrónico no es válido.");
        }

        if (t.Url.Length > 0)
        {
            t.Url = ReferenciaExterna.ValidarWeb(t.Url);
        }

        if (t.Id != 0 && !await _repo.ExisteAsync(t.Id, ct))
        {
            throw new ValidationException("La tienda ya no existe.");
        }

        return await _repo.GuardarAsync(t, ct);
    }

    /// <summary>Borra la tienda; sus compras quedan en el historial sin tienda.</summary>
    public Task EliminarAsync(long id, CancellationToken ct = default) => _repo.DeleteAsync(id, ct);

    public static List<Tienda> Filtrar(
        IEnumerable<Tienda> tiendas, TipoTienda? tipo, ProductosTienda? producto, bool soloFavoritas, string buscar)
        => tiendas
            .Where(t => tipo is null || t.Tipo == tipo || t.Tipo == TipoTienda.Ambas)
            .Where(t => producto is null || t.Productos.HasFlag(producto.Value))
            .Where(t => !soloFavoritas || t.Favorito)
            .Where(t => $"{t.Nombre}\n{t.Direccion}\n{t.Notas}".Contains(buscar.Trim(), StringComparison.CurrentCultureIgnoreCase))
            .ToList();

    public static ResumenTiendas Resumir(IReadOnlyList<Tienda> tiendas)
    {
        var calificadas = tiendas.Where(t => t.Rating > 0).ToList();
        return new ResumenTiendas(
            tiendas.Count,
            tiendas.Count(t => t.Favorito),
            calificadas.Count,
            calificadas.Count > 0 ? calificadas.Average(t => t.Rating) : null,
            tiendas.Sum(t => t.Compras),
            tiendas.Sum(t => t.Gastado),
            tiendas.Where(t => t.Gastado > 0).MaxBy(t => t.Gastado),
            EnumHelper.Opciones<TipoTienda>().Select(o => (o.Texto, tiendas.Count(t => t.Tipo == o.Valor)))
                .Where(x => x.Item2 > 0).ToList(),
            EnumHelper.OpcionesSinCero<ProductosTienda>()
                .Select(o => (o.Texto, tiendas.Count(t => t.Productos.HasFlag(o.Valor)))).ToList());
    }
}
