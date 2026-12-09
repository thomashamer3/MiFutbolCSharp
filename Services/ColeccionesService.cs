using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Services;

public sealed record DatosColecciones(
    IReadOnlyList<InventarioItem> Items,
    IReadOnlyList<Coleccion> Colecciones,
    IReadOnlyList<Equipamiento> Equipamiento);

public sealed record GrupoValor(string Nombre, int Cantidad, long Valor);

public sealed record ResumenInventario(
    int Cantidad, int Nuevos, int Usados, long Valor, IReadOnlyList<GrupoValor> PorTipo);

public sealed record ResumenEquipamiento(
    int Cantidad,
    int Activos,
    int Partidos,
    long Gastado,
    double? RatingPromedio,
    IReadOnlyList<GrupoValor> PorTipo,
    Equipamiento? MejorCostoPorPartido);

/// <summary>Colecciones, inventario e historial de equipamiento (opción 17 de MiFutbolC).</summary>
public sealed class ColeccionesService
{
    /// <summary>Tope en centavos (1.000.000.000.000) para que las sumas no desborden.</summary>
    private const long MaximoDinero = 1_000_000_000_000;

    private readonly ColeccionesRepository _repo;

    public ColeccionesService(ColeccionesRepository repo) => _repo = repo;

    public async Task<DatosColecciones> ObtenerDatosAsync(CancellationToken ct = default)
        => new(await _repo.GetItemsAsync(ct), await _repo.GetColeccionesAsync(ct), await _repo.GetEquipamientoAsync(ct));

    public Task<List<Equipamiento>> ObtenerEquipamientoAsync(CancellationToken ct = default)
        => _repo.GetEquipamientoAsync(ct);

    public async Task<long> GuardarItemAsync(InventarioItem i, CancellationToken ct = default)
    {
        i.Nombre = i.Nombre.Trim();
        if (!Enum.IsDefined(i.Tipo) || !Enum.IsDefined(i.Estado))
        {
            throw new ValidationException("El tipo o el estado no son válidos.");
        }

        if (i.Tipo != TipoInventario.Camiseta)
        {
            i.CamisetaId = null;
        }

        if (i.CamisetaId is null && i.Nombre.Length == 0)
        {
            throw new ValidationException("Escriba un nombre o vincule una camiseta.");
        }

        if (i.Nombre.Length > 120)
        {
            throw new ValidationException("El nombre no puede superar los 120 caracteres.");
        }

        if (i.Valor < 0)
        {
            throw new ValidationException("El valor no puede ser negativo.");
        }

        if (i.Valor > MaximoDinero)
        {
            throw new ValidationException("El valor es demasiado alto.");
        }

        ValidarFechaCompra(i.FechaCompra);
        if (i.Id != 0 && !await _repo.ExisteAsync("inventario_item", i.Id, ct))
        {
            throw new ValidationException("El ítem ya no existe.");
        }

        if (i.CamisetaId is long camiseta)
        {
            if (!await _repo.ExisteAsync("camiseta", camiseta, ct))
            {
                throw new ValidationException("La camiseta seleccionada no existe.");
            }

            if ((await _repo.GetItemsAsync(ct)).Any(x => x.CamisetaId == camiseta && x.Id != i.Id))
            {
                throw new ValidationException("Esa camiseta ya está en el inventario.");
            }
        }

        return await _repo.GuardarItemAsync(i, ct);
    }

    public async Task<long> GuardarColeccionAsync(
        Coleccion c, IReadOnlyCollection<long> itemIds, CancellationToken ct = default)
    {
        c.Nombre = c.Nombre.Trim();
        c.Descripcion = c.Descripcion.Trim();
        if (c.Nombre.Length is 0 or > 100)
        {
            throw new ValidationException("El nombre de la colección debe tener entre 1 y 100 caracteres.");
        }

        if (c.Descripcion.Length > 300)
        {
            throw new ValidationException("La descripción no puede superar los 300 caracteres.");
        }

        if ((await _repo.GetColeccionesAsync(ct)).Any(
                x => x.Id != c.Id && x.Nombre.Equals(c.Nombre, StringComparison.CurrentCultureIgnoreCase)))
        {
            throw new ValidationException("Ya existe una colección con ese nombre.");
        }

        if (c.Id != 0 && !await _repo.ExisteAsync("coleccion", c.Id, ct))
        {
            throw new ValidationException("La colección ya no existe.");
        }

        List<long> ids = [.. itemIds.Distinct()];
        foreach (long id in ids)
        {
            if (!await _repo.ExisteAsync("inventario_item", id, ct))
            {
                throw new ValidationException("Alguno de los ítems seleccionados no existe.");
            }
        }

        return await _repo.GuardarColeccionAsync(c, ids, ct);
    }

    public async Task<long> GuardarEquipamientoAsync(Equipamiento e, CancellationToken ct = default)
    {
        e.Marca = e.Marca.Trim();
        e.Modelo = e.Modelo.Trim();
        e.Notas = e.Notas.Trim();
        if (e.Nombre.Length == 0)
        {
            throw new ValidationException("Escriba al menos la marca o el modelo.");
        }

        if (e.Marca.Length > 100 || e.Modelo.Length > 100 || e.Notas.Length > 500)
        {
            throw new ValidationException("La marca y el modelo admiten 100 caracteres; las notas, 500.");
        }

        if (!Enum.IsDefined(e.Tipo) || !Enum.IsDefined(e.EstadoFisico))
        {
            throw new ValidationException("El tipo o el estado físico no son válidos.");
        }

        if (e.Rating is < 1 or > 10)
        {
            throw new ValidationException("La calificación va de 1 a 10.");
        }

        if (e.Precio < 0 || e.PartidosUsados < 0)
        {
            throw new ValidationException("El precio y los partidos no pueden ser negativos.");
        }

        if (e.Precio > MaximoDinero)
        {
            throw new ValidationException("El precio es demasiado alto.");
        }

        ValidarFechaCompra(e.FechaCompra);
        if (e.Id != 0 && !await _repo.ExisteAsync("equipamiento_historial", e.Id, ct))
        {
            throw new ValidationException("El equipamiento ya no existe.");
        }

        if (e.TiendaId is long tienda && !await _repo.ExisteAsync("tienda", tienda, ct))
        {
            throw new ValidationException("La tienda seleccionada no existe.");
        }

        return await _repo.GuardarEquipamientoAsync(e, ct);
    }

    public Task<int> SincronizarCamisetasAsync(CancellationToken ct = default) => _repo.SincronizarCamisetasAsync(ct);

    /// <summary>Borra la colección; sus ítems quedan en el inventario.</summary>
    public Task EliminarColeccionAsync(long id, CancellationToken ct = default) => _repo.EliminarColeccionAsync(id, ct);

    public Task EliminarItemAsync(long id, CancellationToken ct = default) => _repo.EliminarItemAsync(id, ct);

    public Task EliminarEquipamientoAsync(long id, CancellationToken ct = default)
        => _repo.EliminarEquipamientoAsync(id, ct);

    public static List<InventarioItem> Filtrar(
        IEnumerable<InventarioItem> items, TipoInventario? tipo, EstadoInventario? estado, long? coleccionId, string buscar)
        => items
            .Where(i => (tipo is null || i.Tipo == tipo) && (estado is null || i.Estado == estado)
                        && (coleccionId is null || i.ColeccionIds.Contains(coleccionId.Value))
                        && i.NombreVisible.Contains(buscar.Trim(), StringComparison.CurrentCultureIgnoreCase))
            .ToList();

    public static ResumenInventario Resumir(IReadOnlyList<InventarioItem> items)
        => new(items.Count,
            items.Count(i => i.Estado == EstadoInventario.Nuevo),
            items.Count(i => i.Estado == EstadoInventario.Usado),
            items.Sum(i => i.Valor),
            Agrupar(items, i => i.Tipo, i => i.Valor));

    public static ResumenEquipamiento Resumir(IReadOnlyList<Equipamiento> equipamiento)
        => new(equipamiento.Count,
            equipamiento.Count(e => e.Activo),
            equipamiento.Sum(e => e.PartidosUsados),
            equipamiento.Sum(e => e.Precio),
            equipamiento.Count > 0 ? equipamiento.Average(e => e.Rating) : null,
            Agrupar(equipamiento, e => e.Tipo, e => e.Precio),
            equipamiento.Where(e => e.Precio > 0 && e.PartidosUsados > 0).MinBy(e => e.CostoPorPartido));

    private static List<GrupoValor> Agrupar<T, TTipo>(IEnumerable<T> filas, Func<T, TTipo> tipo, Func<T, long> valor)
        where TTipo : struct, Enum
        => filas.GroupBy(tipo).OrderBy(g => g.Key)
            .Select(g => new GrupoValor(g.Key.Descripcion(), g.Count(), g.Sum(valor)))
            .ToList();

    private static void ValidarFechaCompra(DateTime? fecha)
    {
        if (fecha is { } f && (f.Year < 1900 || f.Date > DateTime.Today))
        {
            throw new ValidationException("La fecha de compra no es válida: no puede ser posterior a hoy.");
        }
    }
}
