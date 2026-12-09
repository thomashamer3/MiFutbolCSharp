using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using System.Globalization;

namespace MiFutbolC.Services;

/// <summary>Movimientos cargados a mano + gasto en canchas derivado de partido.precio (centavos por mes).</summary>
public sealed record DatosFinanzas(
    IReadOnlyList<MovimientoFinanciero> Movimientos,
    IReadOnlyDictionary<string, long> CanchasPorMes);

public sealed record TotalCategoria(string Nombre, long Monto, double Porcentaje, bool Derivado = false);

public sealed record TotalItem(string Item, long Monto, int Cantidad);

public sealed record BalanceMes(string Mes, string Nombre, long Ingresos, long Gastos)
{
    public long Balance => Ingresos - Gastos;
}

public sealed record ResumenFinanzas(
    int Cantidad,
    long Ingresos,
    long Gastos,
    long IngresosMes,
    long GastosMes,
    IReadOnlyList<TotalCategoria> IngresosPorCategoria,
    IReadOnlyList<TotalCategoria> GastosPorCategoria,
    IReadOnlyList<TotalItem> TopItemsEquipamiento,
    IReadOnlyList<BalanceMes> PorMes,
    IReadOnlyList<MovimientoFinanciero> TopGastos,
    long PromedioPorGasto)
{
    public long Balance => Ingresos - Gastos;
    public long BalanceMes => IngresosMes - GastosMes;
}

public sealed record EstadoPresupuesto(
    NivelAlertaPresupuesto Nivel, long Gastos, long Limite, double PorcentajeUso, string Mensaje)
{
    public double PorcentajeExceso => Limite > 0 && Gastos > Limite ? (Gastos - Limite) * 100.0 / Limite : 0;
}

public sealed class MovimientoListItem : IListItem
{
    public long Id { get; init; }
    public DateTime Fecha { get; init; }
    public string FechaTexto => Fecha.ToString("dd/MM/yyyy", CultureInfo.CurrentCulture);
    public string Tipo { get; init; } = "";
    public string Categoria { get; init; } = "";
    public string Descripcion { get; init; } = "";
    public string Item { get; init; } = "";
    public long MontoCentavos { get; init; }
    public decimal Monto => MontoCentavos / 100m;

    /// <summary>Fila calculada desde los partidos: no se edita ni se elimina aquí.</summary>
    public bool Derivado { get; init; }
}

public sealed class FinanzasService
{
    public const string NombreCanchasDerivadas = "Canchas (partidos)";

    public const int MesesHistorial = 12;

    /// <summary>Tope de cualquier importe en centavos ($ 10.000.000.000): evita desbordar las sumas.</summary>
    public const long MontoMaximo = 1_000_000_000_000;

    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-ES");

    private readonly FinanzasRepository _repo;

    public FinanzasService(FinanzasRepository repo) => _repo = repo;

    public async Task<DatosFinanzas> ObtenerDatosAsync(CancellationToken ct = default)
        => new(await _repo.GetAllAsync(ct), await _repo.GetGastoCanchasPorMesAsync(ct));

    public Task<MovimientoFinanciero?> ObtenerAsync(long id, CancellationToken ct = default)
        => _repo.GetByIdAsync(id, ct);

    public async Task<long> GuardarAsync(MovimientoFinanciero m, bool esNuevo, CancellationToken ct = default)
    {
        m.Descripcion = (m.Descripcion ?? "").Trim();
        m.Item = (m.Item ?? "").Trim();
        if (m.Descripcion.Length == 0)
        {
            throw new ValidationException("La descripción es obligatoria.");
        }

        if (m.Descripcion.Length > 200)
        {
            throw new ValidationException("La descripción no puede superar los 200 caracteres.");
        }

        if (m.Item.Length > 100)
        {
            throw new ValidationException("El ítem no puede superar los 100 caracteres.");
        }

        if (m.Monto < 0)
        {
            throw new ValidationException("El monto no puede ser negativo.");
        }

        if (m.Monto > MontoMaximo)
        {
            throw new ValidationException("El monto no puede superar $ 10.000.000.000.");
        }

        if (!Enum.IsDefined(m.Tipo) || !Enum.IsDefined(m.Categoria))
        {
            throw new ValidationException("El tipo o la categoría no son válidos.");
        }

        if (m.Fecha.Year is < 1900 or > 2100)
        {
            throw new ValidationException("La fecha no es válida.");
        }

        m.Fecha = m.Fecha.Date;
        if (esNuevo)
        {
            return await _repo.InsertAsync(m, ct);
        }

        if (!await _repo.UpdateAsync(m, ct))
        {
            throw new ValidationException("El movimiento ya no existe.");
        }

        return m.Id;
    }

    public Task EliminarAsync(long id, CancellationToken ct = default) => _repo.DeleteAsync(id, ct);

    public Task<PresupuestoMensual?> ObtenerPresupuestoAsync(string mesAnio, CancellationToken ct = default)
        => _repo.GetPresupuestoAsync(mesAnio, ct);

    public async Task GuardarPresupuestoAsync(PresupuestoMensual p, CancellationToken ct = default)
    {
        if (!DateTime.TryParseExact(p.MesAnio, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime mes))
        {
            throw new ValidationException("El mes del presupuesto debe tener el formato aaaa-mm.");
        }

        if (mes.Year is < 1900 or > 2100)
        {
            throw new ValidationException("El mes del presupuesto debe estar entre los años 1900 y 2100.");
        }

        if (p.PresupuestoTotal < 0 || p.LimiteGasto < 0)
        {
            throw new ValidationException("El presupuesto y el límite de gasto no pueden ser negativos.");
        }

        if (p.PresupuestoTotal > MontoMaximo)
        {
            throw new ValidationException("El presupuesto no puede superar $ 10.000.000.000.");
        }

        if (p.LimiteGasto > MontoMaximo)
        {
            throw new ValidationException("El límite de gasto no puede superar $ 10.000.000.000.");
        }

        await _repo.UpsertPresupuestoAsync(p, ct);
    }

    public static string Mes(DateTime fecha) => fecha.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    public static string NombreMes(string mes)
        => DateTime.TryParseExact(mes, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime f)
            ? f.ToString("MMM yy", Cultura).Replace(".", "")
            : mes;

    /// <summary>Gastos del mes: movimientos manuales + canchas derivadas de los partidos.</summary>
    public static long GastosDelMes(DatosFinanzas datos, string mes)
        => datos.Movimientos.Where(m => m.Tipo == TipoMovimiento.Gasto && Mes(m.Fecha) == mes).Sum(m => m.Monto)
           + datos.CanchasPorMes.GetValueOrDefault(mes);

    /// <summary>Filas de la grilla: movimientos + una fila derivada por mes con partidos pagos.</summary>
    public static List<MovimientoListItem> Listar(
        DatosFinanzas datos, TipoMovimiento? tipo, CategoriaFinanciera? categoria, string? mes)
    {
        var filas = datos.Movimientos
            .Where(m => (tipo is null || m.Tipo == tipo) && (categoria is null || m.Categoria == categoria)
                        && (mes is null || Mes(m.Fecha) == mes))
            .Select(m => new MovimientoListItem
            {
                Id = m.Id,
                Fecha = m.Fecha,
                Tipo = m.Tipo.Descripcion(),
                Categoria = m.Categoria.Descripcion(),
                Descripcion = m.Descripcion,
                Item = m.Item,
                MontoCentavos = m.Monto
            })
            .ToList();

        if ((tipo is null or TipoMovimiento.Gasto) && (categoria is null or CategoriaFinanciera.Canchas))
        {
            filas.AddRange(datos.CanchasPorMes
                .Where(c => c.Value > 0 && (mes is null || c.Key == mes))
                .Select(c => new MovimientoListItem
                {
                    Fecha = DateTime.ParseExact(c.Key, "yyyy-MM", CultureInfo.InvariantCulture),
                    Tipo = TipoMovimiento.Gasto.Descripcion(),
                    Categoria = NombreCanchasDerivadas,
                    Descripcion = $"Precio de los partidos de {NombreMes(c.Key)} (derivado)",
                    MontoCentavos = c.Value,
                    Derivado = true
                }));
        }

        return filas.OrderByDescending(f => f.Fecha).ThenByDescending(f => f.Id).ToList();
    }

    public static ResumenFinanzas CalcularResumen(DatosFinanzas datos, DateTime hoy)
    {
        var movs = datos.Movimientos;
        long canchas = datos.CanchasPorMes.Values.Sum();
        long ingresos = movs.Where(m => m.Tipo == TipoMovimiento.Ingreso).Sum(m => m.Monto);
        var gastosManuales = movs.Where(m => m.Tipo == TipoMovimiento.Gasto).ToList();
        long gastos = gastosManuales.Sum(m => m.Monto) + canchas;

        string mesActual = Mes(hoy);
        long ingresosMes = movs.Where(m => m.Tipo == TipoMovimiento.Ingreso && Mes(m.Fecha) == mesActual).Sum(m => m.Monto);

        var gastosPorCategoria = PorCategoria(gastosManuales, gastos);
        if (canchas > 0)
        {
            gastosPorCategoria.Add(new TotalCategoria(NombreCanchasDerivadas, canchas, canchas * 100.0 / gastos, Derivado: true));
        }

        var topItems = gastosManuales
            .Where(m => m.Categoria == CategoriaFinanciera.Equipamiento && m.Item.Length > 0)
            .GroupBy(m => m.Item, StringComparer.CurrentCultureIgnoreCase)
            .Select(g => new TotalItem(g.First().Item, g.Sum(m => m.Monto), g.Count()))
            .OrderByDescending(t => t.Monto)
            .Take(10)
            .ToList();

        var primerMes = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-(MesesHistorial - 1));
        var porMes = Enumerable.Range(0, MesesHistorial)
            .Select(i => Mes(primerMes.AddMonths(i)))
            .Select(mes => new BalanceMes(mes, NombreMes(mes),
                movs.Where(m => m.Tipo == TipoMovimiento.Ingreso && Mes(m.Fecha) == mes).Sum(m => m.Monto),
                GastosDelMes(datos, mes)))
            .ToList();

        return new ResumenFinanzas(
            movs.Count,
            ingresos,
            gastos,
            ingresosMes,
            GastosDelMes(datos, mesActual),
            PorCategoria(movs.Where(m => m.Tipo == TipoMovimiento.Ingreso), ingresos),
            gastosPorCategoria.OrderByDescending(c => c.Monto).ToList(),
            topItems,
            porMes,
            gastosManuales.OrderByDescending(m => m.Monto).ThenByDescending(m => m.Fecha).Take(5).ToList(),
            gastosManuales.Count == 0 ? 0 : gastosManuales.Sum(m => m.Monto) / gastosManuales.Count);
    }

    private static List<TotalCategoria> PorCategoria(IEnumerable<MovimientoFinanciero> movs, long total)
        => movs.GroupBy(m => m.Categoria)
            .Select(g => (Nombre: g.Key.Descripcion(), Monto: g.Sum(m => m.Monto)))
            .Where(c => c.Monto > 0)
            .Select(c => new TotalCategoria(c.Nombre, c.Monto, total == 0 ? 0 : c.Monto * 100.0 / total))
            .OrderByDescending(c => c.Monto)
            .ToList();

    /// <summary>Umbrales de financiamiento.c: &gt; límite excedido, &gt; 90 % cerca, &gt; 75 % aviso.</summary>
    public static EstadoPresupuesto EvaluarPresupuesto(long gastos, long limite)
    {
        if (limite <= 0)
        {
            return new EstadoPresupuesto(NivelAlertaPresupuesto.SinLimite, gastos, limite, 0,
                "No hay un límite de gasto configurado para este mes.");
        }

        double uso = gastos * 100.0 / limite;
        if (gastos > limite)
        {
            var estado = new EstadoPresupuesto(NivelAlertaPresupuesto.Excedido, gastos, limite, uso, "");
            return estado with
            {
                Mensaje = $"¡Alerta! Superó el límite de gasto en {(gastos - limite) / 100m:N2} " +
                          $"({estado.PorcentajeExceso:0.0} % de exceso)."
            };
        }

        return gastos > limite * 0.9
            ? new(NivelAlertaPresupuesto.Cerca, gastos, limite, uso, $"¡Advertencia! Está cerca del límite: usó el {uso:0.0} %.")
            : gastos > limite * 0.75
                ? new(NivelAlertaPresupuesto.Aviso, gastos, limite, uso, $"Aviso: usó más del 75 % del límite ({uso:0.0} %).")
                : new(NivelAlertaPresupuesto.Ok, gastos, limite, uso, $"Gastos dentro del límite: usó el {uso:0.0} %.");
    }
}
