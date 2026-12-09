using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Torneos;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Services;

/// <summary>Torneo con sus equipos y encuentros; todo lo demás se calcula.</summary>
public sealed class TorneoFicha(
    Torneo torneo, IReadOnlyList<TorneoEquipo> equipos, IReadOnlyList<EncuentroTorneo> encuentros) : IListItem
{
    public Torneo Torneo { get; } = torneo;
    public IReadOnlyList<TorneoEquipo> Equipos { get; } = equipos;
    public IReadOnlyList<EncuentroTorneo> Encuentros { get; } = encuentros;

    public IReadOnlyList<FilaPosicion> Clasificacion { get; } =
        CalculoTorneos.Clasificacion(torneo.Tipo, equipos, encuentros);

    public long? CampeonId { get; } = CalculoTorneos.Campeon(torneo.Tipo, equipos, encuentros);

    public long Id => Torneo.Id;
    public string Nombre => Torneo.Nombre;
    public string TipoTexto => Torneo.Tipo.Descripcion();
    public int CantidadEquipos => Equipos.Count;
    public int Jugados => Encuentros.Count(e => e.Jugado);
    public string ProgresoTexto => $"{Jugados}/{Encuentros.Count}";

    /// <summary>El torneo se dio por terminado o ya no queda nada por jugar.</summary>
    public string? Campeon => Equipos.FirstOrDefault(e => e.Id == CampeonId)?.Nombre
        ?? (Torneo.Finalizado ? Clasificacion.FirstOrDefault()?.Equipo : null);

    public string LiderTexto => Campeon is string c ? $"{c} (campeón)"
        : Jugados == 0 ? "" : Clasificacion.FirstOrDefault()?.Equipo ?? "";

    public string EstadoTexto => Torneo.Finalizado ? "Finalizado"
        : Encuentros.Count == 0 ? "Sin fixture"
        : Encuentros.FirstOrDefault(e => !e.Jugado)?.Fase is string fase ? fase : "Completo";
}

/// <summary>Torneos, fixture y posiciones (torneo.c de MiFutbolC, opción 11).</summary>
public sealed class TorneoService
{
    private readonly TorneoRepository _repo;

    public TorneoService(TorneoRepository repo) => _repo = repo;

    public async Task<List<TorneoFicha>> ObtenerFichasAsync(string? buscar = null, CancellationToken ct = default)
    {
        // shortcut: carga todos los torneos en memoria; alcanza para cientos, pasar a SQL si crecen a miles.
        string texto = (buscar ?? "").Trim();
        var equipos = await _repo.GetEquiposAsync(ct);
        var encuentros = await _repo.GetEncuentrosAsync(ct);
        return (await _repo.GetAllAsync(ct))
            .Where(t => texto.Length == 0 || t.Nombre.Contains(texto, StringComparison.CurrentCultureIgnoreCase))
            .Select(t => new TorneoFicha(t, equipos[t.Id].ToList(), encuentros[t.Id].ToList()))
            .ToList();
    }

    public async Task<TorneoFicha?> ObtenerFichaAsync(long id, CancellationToken ct = default)
        => (await ObtenerFichasAsync(ct: ct)).FirstOrDefault(f => f.Id == id);

    public Task<ILookup<long, HistorialTorneo>> ObtenerHistorialAsync(CancellationToken ct = default)
        => _repo.GetHistorialAsync(ct);

    public async Task<long> GuardarAsync(
        Torneo t, IReadOnlyCollection<long> equipos, bool esNuevo, CancellationToken ct = default)
    {
        Validar(t, equipos);
        foreach (long equipo in equipos.Distinct())
        {
            if (equipo <= 0 || !await _repo.ExisteAsync("equipo", equipo, ct))
            {
                throw new ValidationException("Uno de los equipos seleccionados no existe.");
            }
        }
        bool borrarFixture = false;
        if (!esNuevo)
        {
            TorneoFicha actual = await ExigirAsync(t.Id, ct);
            bool cambia = actual.Torneo.Tipo != t.Tipo || !actual.Equipos.Select(e => e.Id).ToHashSet().SetEquals(equipos);
            if (cambia && (actual.Jugados > 0 || actual.Torneo.Finalizado))
            {
                throw new ValidationException(
                    "No se pueden cambiar los equipos ni el tipo: el torneo ya tiene resultados cargados.");
            }
            borrarFixture = cambia;
        }

        return await _repo.SaveAsync(t, equipos.Distinct().ToList(), esNuevo, borrarFixture, ct);
    }

    public Task EliminarAsync(long id, CancellationToken ct = default) => _repo.DeleteAsync(id, ct);

    /// <summary>Arma el fixture desde cero (borra el anterior con sus resultados). Devuelve cuántos partidos creó.</summary>
    public async Task<int> GenerarFixtureAsync(long id, CancellationToken ct = default)
    {
        TorneoFicha f = await ExigirAsync(id, ct);
        ExigirAbierto(f.Torneo);
        int minimo = f.Torneo.Tipo == TipoTorneo.GruposYEliminacion ? CalculoTorneos.MinimoConGrupos : 2;
        if (f.Equipos.Count < minimo)
        {
            throw new ValidationException($"Este tipo de torneo necesita al menos {minimo} equipos.");
        }

        var cruces = CalculoTorneos.Fixture(f.Torneo.Tipo, f.Equipos.Select(e => e.Id).ToList());
        await _repo.ReemplazarFixtureAsync(id, cruces, ct);
        return cruces.Count;
    }

    /// <summary>
    /// Guarda o corrige un resultado. En las eliminatorias, al completar una ronda arma la siguiente;
    /// corregir una ronda vieja rehace las posteriores si todavía no se jugaron.
    /// </summary>
    /// <param name="penalesLocal">Quién ganó los penales; obligatorio si empatan en una eliminatoria.</param>
    public async Task RegistrarResultadoAsync(
        long torneoId, long encuentroId, int golesLocal, int golesVisitante, bool? penalesLocal, DateTime fecha,
        CancellationToken ct = default)
    {
        TorneoFicha f = await ExigirAsync(torneoId, ct);
        ExigirAbierto(f.Torneo);
        EncuentroTorneo e = f.Encuentros.FirstOrDefault(x => x.Id == encuentroId)
            ?? throw new ValidationException("El partido ya no existe en el torneo.");
        if (golesLocal is < 0 or > 99 || golesVisitante is < 0 or > 99)
        {
            throw new ValidationException("Los goles deben estar entre 0 y 99.");
        }
        if (fecha.Year is < 1900 or > 2100)
        {
            throw new ValidationException("La fecha no es válida.");
        }

        EstadoEncuentro estado = EstadoEncuentro.Jugado;
        if (golesLocal == golesVisitante && CalculoTorneos.EsEliminatoria(e.Fase))
        {
            estado = penalesLocal switch
            {
                true => EstadoEncuentro.PenalesLocal,
                false => EstadoEncuentro.PenalesVisitante,
                null => throw new ValidationException("En una eliminatoria empatada indique quién ganó por penales.")
            };
        }

        var posteriores = Posteriores(f, e);
        if (posteriores.Any(p => p.Jugado))
        {
            throw new ValidationException("No se puede corregir este resultado: ya se jugó una ronda posterior.");
        }

        e.GolesLocal = golesLocal;
        e.GolesVisitante = golesVisitante;
        e.Estado = estado;
        e.Fecha = fecha.Date;
        var quedan = f.Encuentros.Except(posteriores).ToList();
        var siguiente = CalculoTorneos.SiguienteRonda(f.Torneo.Tipo, f.Equipos, quedan);
        await _repo.RegistrarResultadoAsync(e, posteriores.Select(p => p.Id), siguiente, ct);
    }

    /// <summary>Cierra el torneo y guarda la clasificación en el historial de cada equipo.</summary>
    public async Task FinalizarAsync(long id, DateTime fecha, CancellationToken ct = default)
    {
        TorneoFicha f = await ExigirAsync(id, ct);
        ExigirAbierto(f.Torneo);
        if (fecha.Year is < 1900 or > 2100)
        {
            throw new ValidationException("La fecha no es válida.");
        }
        if (f.Jugados == 0)
        {
            throw new ValidationException("Todavía no hay partidos jugados para finalizar el torneo.");
        }
        if (f.Torneo.TieneEliminatorias && f.CampeonId is null)
        {
            throw new ValidationException("Falta jugar la final: el torneo todavía no tiene campeón.");
        }

        await _repo.FinalizarAsync(id, f.Clasificacion, fecha, ct);
    }

    public Task ReabrirAsync(long id, CancellationToken ct = default) => _repo.ReabrirAsync(id, ct);

    public static void Validar(Torneo t, IReadOnlyCollection<long> equipos)
    {
        t.Nombre = (t.Nombre ?? "").Trim();
        if (t.Nombre.Length == 0)
        {
            throw new ValidationException("El nombre del torneo es obligatorio.");
        }
        if (t.Nombre.Length > 100)
        {
            throw new ValidationException("El nombre del torneo no puede superar los 100 caracteres.");
        }
        if (!Enum.IsDefined(t.Tipo))
        {
            throw new ValidationException("El tipo de torneo no es válido.");
        }
        if (t.EquipoFijoId is long fijo && !equipos.Contains(fijo))
        {
            throw new ValidationException("Su equipo debe estar entre los equipos del torneo.");
        }
    }

    /// <summary>Encuentros de rondas eliminatorias que dependen del resultado de <paramref name="e"/>.</summary>
    private static List<EncuentroTorneo> Posteriores(TorneoFicha f, EncuentroTorneo e)
        => !f.Torneo.TieneEliminatorias ? [] : f.Encuentros
            .Where(x => x.Id > e.Id && x.Fase != e.Fase && CalculoTorneos.EsEliminatoria(x.Fase))
            .ToList();

    private async Task<TorneoFicha> ExigirAsync(long id, CancellationToken ct)
        => await ObtenerFichaAsync(id, ct) ?? throw new ValidationException("El torneo ya no existe.");

    private static void ExigirAbierto(Torneo t)
    {
        if (t.Finalizado)
        {
            throw new ValidationException("El torneo está finalizado. Reábralo para modificarlo.");
        }
    }
}
