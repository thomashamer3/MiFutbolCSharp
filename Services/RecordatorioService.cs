using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using System.Globalization;

namespace MiFutbolC.Services;

/// <summary>Recordatorios (opción 16 de MiFutbolC) y agenda que los mezcla con los partidos.</summary>
public sealed class RecordatorioService
{
    private readonly RecordatorioRepository _repo;

    private readonly PartidoService _partidos;

    public RecordatorioService(RecordatorioRepository repo, PartidoService partidos)
    {
        _repo = repo;
        _partidos = partidos;
    }

    /// <summary>
    /// Lista filtrada. <paramref name="tematica"/> "Otra" agrupa todo lo que no es una temática fija.
    /// </summary>
    public async Task<List<Recordatorio>> ObtenerListaAsync(
        string? tematica = null, bool? completado = null, string? buscar = null, CancellationToken ct = default)
    {
        // shortcut: filtra en memoria; alcanza para cientos de recordatorios, pasar a SQL si crecen a miles.
        string texto = (buscar ?? "").Trim();
        return (await _repo.GetAllAsync(ct: ct))
            .Where(r => completado is null || r.Completado == completado)
            .Where(r => string.IsNullOrEmpty(tematica) || EsDeTematica(r, tematica))
            .Where(r => texto.Length == 0
                || r.Titulo.Contains(texto, StringComparison.CurrentCultureIgnoreCase)
                || r.Nota.Contains(texto, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
    }

    public Task<Recordatorio?> ObtenerAsync(long id, CancellationToken ct = default)
        => _repo.GetByIdAsync(id, ct);

    public async Task<long> GuardarAsync(Recordatorio r, bool esNuevo, CancellationToken ct = default)
    {
        Validar(r);
        if (esNuevo)
        {
            return await _repo.InsertAsync(r, ct);
        }

        if (!await _repo.UpdateAsync(r, ct))
        {
            throw new ValidationException("El recordatorio ya no existe.");
        }

        return r.Id;
    }

    public Task EliminarAsync(long id, CancellationToken ct = default) => _repo.DeleteAsync(id, ct);

    public async Task CambiarCompletadoAsync(long id, bool completado, CancellationToken ct = default)
    {
        if (!await _repo.SetCompletadoAsync(id, completado, ct))
        {
            throw new ValidationException("El recordatorio ya no existe.");
        }
    }

    /// <summary>Normaliza y valida; lanza <see cref="ValidationException"/> con el primer error.</summary>
    public static void Validar(Recordatorio r)
    {
        r.Titulo = r.Titulo.Trim();
        r.Nota = r.Nota.Trim();
        r.Hora = r.Hora.Trim();
        r.Tematica = r.Tematica.Trim();
        r.Fecha = r.Fecha.Date;
        r.FechaFin = r.Periodicidad == Periodicidad.UnaVez ? null : r.FechaFin?.Date;

        if (r.Fecha.Year is < 1900 or > 2100)
        {
            throw new ValidationException("La fecha debe estar entre los años 1900 y 2100.");
        }
        if (r.FechaFin is { Year: < 1900 or > 2100 })
        {
            throw new ValidationException("La fecha de fin debe estar entre los años 1900 y 2100.");
        }
        if (r.Titulo.Length == 0)
        {
            throw new ValidationException("El título es obligatorio.");
        }
        if (r.Titulo.Length > 100)
        {
            throw new ValidationException("El título no puede superar los 100 caracteres.");
        }
        if (r.Nota.Length > 500)
        {
            throw new ValidationException("La nota no puede superar los 500 caracteres.");
        }
        if (r.Hora.Length > 0 && !DateTime.TryParseExact(
                r.Hora, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            throw new ValidationException("La hora debe tener el formato HH:mm.");
        }
        if (!Enum.IsDefined(r.Periodicidad))
        {
            throw new ValidationException("La periodicidad no es válida.");
        }
        if (r.FechaFin < r.Fecha)
        {
            throw new ValidationException("La fecha de fin no puede ser anterior a la fecha.");
        }
        if (r.Tematica.Length > 50)
        {
            throw new ValidationException("La temática no puede superar los 50 caracteres.");
        }
    }

    /// <summary>
    /// Lleva cada recurrente pendiente y atrasado a su primera ocurrencia ≥ hoy, en la misma fila
    /// (MiFutbolC duplicaba filas). Si esa ocurrencia pasa de fecha_fin queda como está (vencido).
    /// </summary>
    public async Task<int> AvanzarRecurrentesAsync(DateTime hoy, CancellationToken ct = default)
    {
        var cambios = new List<(long, DateTime)>();
        foreach (Recordatorio r in await _repo.GetAllAsync(hasta: hoy.Date.AddDays(-1), ct: ct))
        {
            if (!r.Completado && SiguienteOcurrencia(r.Fecha, r.Periodicidad, hoy, r.FechaFin) is DateTime nueva)
            {
                cambios.Add((r.Id, nueva));
            }
        }

        if (cambios.Count > 0)
        {
            await _repo.UpdateFechasAsync(cambios, ct);
        }
        return cambios.Count;
    }

    /// <summary>
    /// Primera ocurrencia ≥ <paramref name="hoy"/>, o null si no corresponde avanzar (una vez, no
    /// atrasado o pasaría de la fecha de fin). Mensual suma meses de calendario al día original:
    /// 31/01 → 28/02 (29 en bisiesto) → 31/03.
    /// </summary>
    public static DateTime? SiguienteOcurrencia(DateTime fecha, Periodicidad periodicidad, DateTime hoy, DateTime? fechaFin)
    {
        fecha = fecha.Date;
        hoy = hoy.Date;
        if (periodicidad == Periodicidad.UnaVez || fecha >= hoy)
        {
            return null;
        }

        DateTime siguiente;
        switch (periodicidad)
        {
            case Periodicidad.Diario:
                siguiente = hoy;
                break;

            case Periodicidad.Semanal:
                int semanas = ((hoy - fecha).Days + 6) / 7;
                siguiente = fecha.AddDays(semanas * 7);
                break;

            case Periodicidad.Mensual:
                int meses = (hoy.Year - fecha.Year) * 12 + hoy.Month - fecha.Month;
                if (fecha.AddMonths(meses) < hoy)
                {
                    meses++;
                }
                siguiente = fecha.AddMonths(meses);
                break;

            default:
                return null;
        }

        return siguiente > fechaFin?.Date ? null : siguiente;
    }

    /// <summary>Pendientes desde el día de <paramref name="desde"/> hasta <paramref name="dias"/> días después.</summary>
    public async Task<List<Recordatorio>> ObtenerProximosAsync(DateTime desde, int dias, CancellationToken ct = default)
        => (await _repo.GetAllAsync(desde.Date, desde.Date.AddDays(Math.Max(0, dias)), ct))
            .Where(r => !r.Completado)
            .ToList();

    /// <summary>Recordatorios y partidos del rango (días completos), ordenados por fecha.</summary>
    public async Task<List<AgendaItem>> ObtenerAgendaAsync(DateTime desde, DateTime hasta, CancellationToken ct = default)
    {
        var agenda = (await _repo.GetAllAsync(desde.Date, hasta.Date, ct))
            .Select(r => new AgendaItem(
                r.FechaHora,
                AgendaItem.TipoRecordatorio,
                r.Titulo,
                r.Completado ? $"{r.TematicaTexto} · Completado" : r.TematicaTexto,
                r.Id,
                TodoElDia: r.Hora.Length == 0))
            .ToList();

        var partidos = await _partidos.ObtenerListaAsync(
            new PartidoFiltro { Desde = desde.Date, Hasta = hasta.Date, OrdenAscendente = true }, ct);
        agenda.AddRange(partidos.Select(p => new AgendaItem(
            p.FechaHora, AgendaItem.TipoPartido, $"{p.Cancha} · {p.Camiseta}", p.ResultadoTexto, p.Id)));

        return agenda
            .OrderBy(a => a.Fecha)
            .ThenBy(a => a.EsPartido)
            .ThenBy(a => a.Id)
            .ToList();
    }

    private static bool EsDeTematica(Recordatorio r, string tematica)
        => tematica == "Otra"
            ? !Recordatorio.Tematicas.Take(Recordatorio.Tematicas.Count - 1)
                .Contains(r.Tematica, StringComparer.CurrentCultureIgnoreCase)
            : string.Equals(r.Tematica, tematica, StringComparison.CurrentCultureIgnoreCase);
}