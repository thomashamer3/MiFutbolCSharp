using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Torneos;
using MiFutbolC.Domain.ViewModels;
using System.Text;

namespace MiFutbolC.Services;

/// <summary>Todo lo que hace falta para resumir cualquier temporada sin volver a la base.</summary>
public sealed record DatosTemporadas(
    IReadOnlyList<Temporada> Temporadas,
    IReadOnlyList<PartidoListItem> Partidos,
    IReadOnlyList<DateTime> Lesiones,
    IReadOnlyList<MovimientoFinanciero> Movimientos,
    IReadOnlyList<TorneoFicha> Torneos,
    IReadOnlyList<BalanceAnual> PorAnio);

public sealed record MesTemporada(
    string Nombre, int Partidos, int Goles, int Asistencias, int Ganados, int Empatados, int Perdidos,
    int Lesiones, long IngresosCentavos, long GastosCentavos)
{
    public decimal Ingresos => IngresosCentavos / 100m;
    public decimal Gastos => GastosCentavos / 100m;
}

public sealed record ResumenTemporada(
    IReadOnlyList<MesTemporada> Meses,
    IReadOnlyList<TorneoFicha> Torneos,
    double Rendimiento,
    int Fatiga,
    int PartidosTorneos,
    int GolesTorneos,
    string MejorEquipo,
    int PuntosMejorEquipo)
{
    public int Partidos => Meses.Sum(m => m.Partidos);
    public int Goles => Meses.Sum(m => m.Goles);
    public int Asistencias => Meses.Sum(m => m.Asistencias);
    public int Ganados => Meses.Sum(m => m.Ganados);
    public int Empatados => Meses.Sum(m => m.Empatados);
    public int Perdidos => Meses.Sum(m => m.Perdidos);
    public int Lesiones => Meses.Sum(m => m.Lesiones);
    public long IngresosCentavos => Meses.Sum(m => m.IngresosCentavos);
    public long GastosCentavos => Meses.Sum(m => m.GastosCentavos);
    public double PromedioGoles => Partidos == 0 ? 0 : (double)Goles / Partidos;

    /// <summary>Sobre los partidos con resultado cargado.</summary>
    public double PorcentajeVictorias
        => Ganados + Empatados + Perdidos is int n and > 0 ? Ganados * 100.0 / n : 0;
}

public sealed record FilaComparacion(string Metrica, string A, string B, string Diferencia);

public sealed class TemporadaListItem(Temporada t, DateTime hoy) : IListItem
{
    public Temporada Temporada { get; } = t;
    public long Id => Temporada.Id;
    public string Nombre => Temporada.Nombre;
    public string InicioTexto => Temporada.Inicio.ToString("dd/MM/yyyy");
    public string FinTexto => Temporada.Fin.ToString("dd/MM/yyyy");
    public string EstadoTexto => Temporada.Estado(hoy).Descripcion();
    public int Torneos => Temporada.TorneoIds.Count;
    public string Descripcion => Temporada.Descripcion;
}

/// <summary>Temporadas y su resumen (temporada.c y posiciones.c de MiFutbolC, opción 12).</summary>
public sealed class TemporadaService
{
    public const int DiasFatiga = 14;

    private readonly TemporadaRepository _repo;

    private readonly PartidoService _partidos;

    private readonly LesionService _lesiones;

    private readonly FinanzasService _finanzas;

    private readonly TorneoService _torneos;

    public TemporadaService(
        TemporadaRepository repo, PartidoService partidos, LesionService lesiones,
        FinanzasService finanzas, TorneoService torneos)
    {
        _repo = repo;
        _partidos = partidos;
        _lesiones = lesiones;
        _finanzas = finanzas;
        _torneos = torneos;
    }

    public Task<List<Temporada>> ObtenerTodasAsync(CancellationToken ct = default) => _repo.GetAllAsync(ct);

    public async Task<DatosTemporadas> ObtenerDatosAsync(CancellationToken ct = default) => new(
        await _repo.GetAllAsync(ct),
        await _partidos.ObtenerTodosAsync(ct),
        (await _lesiones.ObtenerListaAsync(ct: ct)).Select(l => l.Fecha).ToList(),
        (await _finanzas.ObtenerDatosAsync(ct)).Movimientos,
        await _torneos.ObtenerFichasAsync(ct: ct),
        await _repo.GetBalanceAnualAsync(ct));

    public async Task<long> GuardarAsync(Temporada t, bool esNueva, CancellationToken ct = default)
    {
        Validar(t);
        if (!esNueva && !await _repo.ExisteAsync("temporada", t.Id, ct))
        {
            throw new ValidationException("La temporada ya no existe.");
        }
        t.TorneoIds = t.TorneoIds.Distinct().ToList();
        foreach (long torneo in t.TorneoIds)
        {
            if (!await _repo.ExisteAsync("torneo", torneo, ct))
            {
                throw new ValidationException("Uno de los torneos seleccionados no existe.");
            }
        }
        var ajenos = (await _repo.GetAllAsync(ct))
            .Where(o => esNueva || o.Id != t.Id)
            .SelectMany(o => o.TorneoIds)
            .ToHashSet();
        if (t.TorneoIds.Any(ajenos.Contains))
        {
            throw new ValidationException("Uno de los torneos ya pertenece a otra temporada.");
        }

        return await _repo.SaveAsync(t, esNueva, ct);
    }

    public Task EliminarAsync(long id, CancellationToken ct = default) => _repo.DeleteAsync(id, ct);

    public static void Validar(Temporada t)
    {
        t.Nombre = (t.Nombre ?? "").Trim();
        t.Descripcion = (t.Descripcion ?? "").Trim();
        t.Inicio = t.Inicio.Date;
        t.Fin = t.Fin.Date;
        if (t.Nombre.Length == 0)
        {
            throw new ValidationException("El nombre de la temporada es obligatorio.");
        }
        if (t.Nombre.Length > 100)
        {
            throw new ValidationException("El nombre de la temporada no puede superar los 100 caracteres.");
        }
        if (t.Descripcion.Length > 500)
        {
            throw new ValidationException("La descripción no puede superar los 500 caracteres.");
        }
        if (t.Inicio.Year is < 1900 or > 2100 || t.Fin.Year is < 1900 or > 2100)
        {
            throw new ValidationException("Las fechas de la temporada no son válidas.");
        }
        if (t.Fin < t.Inicio)
        {
            throw new ValidationException("La fecha de fin no puede ser anterior al inicio.");
        }
    }

    /// <summary>
    /// Pretemporada (2/12 del período), regular y postemporada (1/12). MiFutbolC las fijaba en enero,
    /// marzo y diciembre aunque la temporada empezara en otro mes.
    /// </summary>
    public static List<FaseTemporada> Fases(Temporada t)
    {
        int dias = (t.Fin - t.Inicio).Days + 1;
        int pre = dias * 2 / 12;
        int post = dias / 12;
        var fases = new List<FaseTemporada>();
        if (pre > 0)
        {
            fases.Add(new FaseTemporada("Pretemporada", t.Inicio, t.Inicio.AddDays(pre - 1)));
        }
        fases.Add(new FaseTemporada("Temporada regular", t.Inicio.AddDays(pre), t.Fin.AddDays(-post)));
        if (post > 0)
        {
            fases.Add(new FaseTemporada("Postemporada", t.Fin.AddDays(1 - post), t.Fin));
        }
        return fases;
    }

    public static ResumenTemporada CalcularResumen(Temporada t, DatosTemporadas datos, DateTime hoy)
    {
        bool EnTemporada(DateTime f) => f.Date >= t.Inicio && f.Date <= t.Fin;
        var partidos = datos.Partidos.Where(p => EnTemporada(p.FechaHora)).ToLookup(p => FinanzasService.Mes(p.FechaHora));
        var lesiones = datos.Lesiones.Where(EnTemporada).ToLookup(FinanzasService.Mes);
        var movimientos = datos.Movimientos.Where(m => EnTemporada(m.Fecha)).ToLookup(m => FinanzasService.Mes(m.Fecha));

        var meses = new List<MesTemporada>();
        for (var mes = new DateTime(t.Inicio.Year, t.Inicio.Month, 1); mes <= t.Fin; mes = mes.AddMonths(1))
        {
            string clave = FinanzasService.Mes(mes);
            var del = partidos[clave].ToList();
            meses.Add(new MesTemporada(
                FinanzasService.NombreMes(clave),
                del.Count,
                del.Sum(p => p.Goles),
                del.Sum(p => p.Asistencias),
                del.Count(p => p.Resultado == ResultadoPartido.Victoria),
                del.Count(p => p.Resultado == ResultadoPartido.Empate),
                del.Count(p => p.Resultado == ResultadoPartido.Derrota),
                lesiones[clave].Count(),
                movimientos[clave].Where(m => m.Tipo == TipoMovimiento.Ingreso).Sum(m => m.Monto),
                // El gasto en canchas sale del precio de los partidos, como en Financiamiento.
                movimientos[clave].Where(m => m.Tipo == TipoMovimiento.Gasto).Sum(m => m.Monto)
                    + del.Sum(p => (long)p.PrecioCentavos)));
        }

        // 0 = sin calificar: no baja el promedio.
        var calificados = partidos.SelectMany(g => g).Where(p => p.Rendimiento > 0).Select(p => p.Rendimiento).ToList();

        DateTime cierre = t.Fin < hoy.Date ? t.Fin : hoy.Date;
        int recientes = datos.Partidos.Count(p =>
            EnTemporada(p.FechaHora) && p.FechaHora.Date <= cierre && p.FechaHora.Date > cierre.AddDays(-DiasFatiga));

        var torneos = datos.Torneos.Where(f => t.TorneoIds.Contains(f.Id)).ToList();
        var jugados = torneos.SelectMany(f => f.Encuentros).Where(e => e.Jugado).ToList();
        // Puntos de todos los torneos juntos: MiFutbolC miraba un solo torneo y lo llamaba campeón.
        FilaPosicion? mejor = jugados.Count == 0 ? null : CalculoTorneos.CalcularTabla(
            torneos.SelectMany(f => f.Equipos).DistinctBy(e => e.Id), jugados).FirstOrDefault();

        return new ResumenTemporada(
            meses, torneos,
            calificados.Count == 0 ? 0 : calificados.Average(),
            Math.Min(100, recientes * 10),
            jugados.Count,
            jugados.Sum(e => e.GolesLocal + e.GolesVisitante),
            mejor?.Equipo ?? "",
            mejor?.Puntos ?? 0);
    }

    public static List<FilaComparacion> Comparar(ResumenTemporada a, ResumenTemporada b)
    {
        static FilaComparacion Fila(string metrica, double x, double y, string formato = "0")
            => new(metrica, x.ToString(formato), y.ToString(formato), (y - x).ToString($"+{formato};-{formato};0"));
        return
        [
            Fila("Partidos", a.Partidos, b.Partidos),
            Fila("Goles", a.Goles, b.Goles),
            Fila("Asistencias", a.Asistencias, b.Asistencias),
            Fila("Goles por partido", a.PromedioGoles, b.PromedioGoles, "0.00"),
            Fila("Victorias", a.Ganados, b.Ganados),
            Fila("Empates", a.Empatados, b.Empatados),
            Fila("Derrotas", a.Perdidos, b.Perdidos),
            Fila("% de victorias", a.PorcentajeVictorias, b.PorcentajeVictorias, "0.0"),
            Fila("Rendimiento promedio", a.Rendimiento, b.Rendimiento, "0.00"),
            Fila("Lesiones", a.Lesiones, b.Lesiones),
            Fila("Fatiga al cierre", a.Fatiga, b.Fatiga),
            Fila("Gastos", a.GastosCentavos / 100.0, b.GastosCentavos / 100.0, "#,0.00"),
            Fila("Partidos de torneos", a.PartidosTorneos, b.PartidosTorneos),
            Fila("Goles en torneos", a.GolesTorneos, b.GolesTorneos)
        ];
    }

    public static string Texto(Temporada t, ResumenTemporada r, DateTime hoy)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"RESUMEN DE TEMPORADA: {t.Nombre}");
        sb.AppendLine($"{t.Inicio:dd/MM/yyyy} al {t.Fin:dd/MM/yyyy} · {t.Estado(hoy).Descripcion()}");
        if (t.Descripcion.Length > 0)
        {
            sb.AppendLine(t.Descripcion);
        }
        sb.AppendLine();
        sb.AppendLine("MIS PARTIDOS");
        sb.AppendLine($"  Partidos: {r.Partidos} · goles: {r.Goles} · asistencias: {r.Asistencias}");
        sb.AppendLine($"  Goles por partido: {r.PromedioGoles:0.00}");
        sb.AppendLine($"  Victorias: {r.Ganados} · empates: {r.Empatados} · derrotas: {r.Perdidos} ({r.PorcentajeVictorias:0.0} % de victorias)");
        sb.AppendLine($"  Rendimiento promedio: {r.Rendimiento:0.00} · lesiones: {r.Lesiones} · fatiga: {r.Fatiga} %");
        sb.AppendLine($"  Ingresos: $ {r.IngresosCentavos / 100m:N2} · gastos: $ {r.GastosCentavos / 100m:N2}");
        sb.AppendLine();
        sb.AppendLine("FASES");
        foreach (FaseTemporada f in Fases(t))
        {
            sb.AppendLine($"  {f.Nombre}: {f.InicioTexto} al {f.FinTexto}");
        }
        sb.AppendLine();
        sb.AppendLine("TORNEOS");
        if (r.Torneos.Count == 0)
        {
            sb.AppendLine("  Sin torneos asociados.");
        }
        foreach (TorneoFicha f in r.Torneos)
        {
            sb.AppendLine($"  {f.Nombre}: {f.EstadoTexto}" + (f.Campeon is string c ? $" · campeón: {c}" : ""));
        }
        if (r.MejorEquipo.Length > 0)
        {
            sb.AppendLine($"  Partidos jugados: {r.PartidosTorneos} · goles: {r.GolesTorneos}");
            sb.AppendLine($"  Equipo con más puntos: {r.MejorEquipo} ({r.PuntosMejorEquipo})");
        }
        sb.AppendLine();
        sb.AppendLine("MES A MES");
        foreach (MesTemporada m in r.Meses)
        {
            sb.AppendLine($"  {m.Nombre}: {m.Partidos} PJ · {m.Ganados}-{m.Empatados}-{m.Perdidos} · {m.Goles} goles · " +
                          $"{m.Lesiones} lesiones · gastos $ {m.Gastos:N2}");
        }
        return sb.ToString();
    }
}