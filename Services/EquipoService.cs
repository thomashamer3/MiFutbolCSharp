using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Infrastructure;

namespace MiFutbolC.Services;

public sealed class EquipoListItem(Equipo equipo) : IListItem
{
    public Equipo Equipo { get; } = equipo;
    public long Id => Equipo.Id;
    public string Nombre => Equipo.Nombre;
    public string TipoTexto => Equipo.Tipo.Descripcion();
    public string FutbolTexto => Equipo.TipoFutbol.Descripcion();
    public string PlantelTexto => EquipoService.ResumenPlantel(Equipo);
    public string Capitan => Equipo.Jugadores.FirstOrDefault(j => j.EsCapitan)?.Nombre ?? "(sin capitán)";
    public string ActivaTexto => Equipo.Activa ? "Sí" : "No";
}

/// <summary>Equipos y planteles (equipo.c de MiFutbolC, opción 5).</summary>
public sealed class EquipoService
{
    public const int MaximoJugadores = 11;

    private readonly EquipoRepository _repo;

    public EquipoService(EquipoRepository repo) => _repo = repo;

    public Task<List<Equipo>> ObtenerTodosAsync(CancellationToken ct = default) => _repo.GetAllAsync(ct);

    public async Task<List<EquipoListItem>> ObtenerListaAsync(
        string? buscar = null, TipoFutbol? futbol = null, TipoEquipo? tipo = null, bool? activa = null,
        CancellationToken ct = default)
    {
        // shortcut: filtra en memoria; alcanza para cientos de equipos, pasar a SQL si crecen a miles.
        string texto = (buscar ?? "").Trim();
        return (await _repo.GetAllAsync(ct))
            .Where(e => futbol is null || e.TipoFutbol == futbol)
            .Where(e => tipo is null || e.Tipo == tipo)
            .Where(e => activa is null || e.Activa == activa)
            .Where(e => texto.Length == 0
                || e.Nombre.Contains(texto, StringComparison.CurrentCultureIgnoreCase)
                || e.Jugadores.Any(j => j.Nombre.Contains(texto, StringComparison.CurrentCultureIgnoreCase)))
            .Select(e => new EquipoListItem(e))
            .ToList();
    }

    public async Task<Equipo?> ObtenerAsync(long id, CancellationToken ct = default)
        => (await _repo.GetAllAsync(ct)).FirstOrDefault(e => e.Id == id);

    public async Task<long> GuardarAsync(Equipo e, bool esNuevo, CancellationToken ct = default)
    {
        Validar(e);
        if (!esNuevo && !await _repo.ExisteAsync("equipo", e.Id, ct))
        {
            throw new ValidationException("El equipo ya no existe.");
        }
        if (e.PartidoId is long partido && !await _repo.ExisteAsync("partido", partido, ct))
        {
            throw new ValidationException("El partido seleccionado no existe.");
        }
        bool repetido = (await _repo.GetAllAsync(ct)).Any(o =>
            (esNuevo || o.Id != e.Id) && string.Equals(o.Nombre, e.Nombre, StringComparison.CurrentCultureIgnoreCase));
        if (repetido)
        {
            throw new ValidationException($"Ya existe un equipo con el nombre \"{e.Nombre}\".");
        }

        return await _repo.SaveAsync(e, JugadoresEsperados(e.TipoFutbol), esNuevo, ct);
    }

    public Task CambiarActivaAsync(long id, bool activa, CancellationToken ct = default)
        => _repo.SetActivaAsync(id, activa, ct);

    /// <summary>Borra el equipo; si participó en torneos lo desactiva. Devuelve true si lo borró.</summary>
    public async Task<bool> EliminarAsync(long id, CancellationToken ct = default)
    {
        if (await _repo.TieneTorneosAsync(id, ct))
        {
            await _repo.SetActivaAsync(id, false, ct);
            return false;
        }

        await _repo.DeleteAsync(id, ct);
        return true;
    }

    public static int JugadoresEsperados(TipoFutbol tipo) => tipo switch
    {
        TipoFutbol.Futbol7 => 7,
        TipoFutbol.Futbol8 => 8,
        TipoFutbol.Futbol11 => 11,
        _ => 5
    };

    /// <summary>"4/5 (falta 1)", "5/5" o "7/5 (2 suplentes)".</summary>
    public static string ResumenPlantel(Equipo e)
    {
        int esperados = JugadoresEsperados(e.TipoFutbol);
        int diferencia = e.Jugadores.Count - esperados;
        string detalle = diferencia switch
        {
            0 => "",
            < 0 => $" (falta{(diferencia == -1 ? "" : "n")} {-diferencia})",
            _ => $" ({diferencia} suplente{(diferencia == 1 ? "" : "s")})"
        };
        return $"{e.Jugadores.Count}/{esperados}{detalle}";
    }

    /// <summary>Primer dorsal libre desde el 1, para proponerlo al agregar un jugador.</summary>
    public static int SiguienteNumero(IEnumerable<Jugador> jugadores)
    {
        var usados = jugadores.Select(j => j.Numero).ToHashSet();
        return Enumerable.Range(1, 99).First(n => !usados.Contains(n));
    }

    /// <summary>Normaliza y valida equipo y plantel; lanza <see cref="ValidationException"/> con el primer error.</summary>
    public static void Validar(Equipo e)
    {
        e.Nombre = (e.Nombre ?? "").Trim();
        e.ImagenRuta = (e.ImagenRuta ?? "").Trim();
        ValidarImagen(e.ImagenRuta);
        if (e.Nombre.Length == 0)
        {
            throw new ValidationException("El nombre del equipo es obligatorio.");
        }
        if (e.Nombre.Length > 100)
        {
            throw new ValidationException("El nombre del equipo no puede superar los 100 caracteres.");
        }
        if (!Enum.IsDefined(e.Tipo) || !Enum.IsDefined(e.TipoFutbol))
        {
            throw new ValidationException("El tipo de equipo o de fútbol no es válido.");
        }
        if (e.Jugadores.Count > MaximoJugadores)
        {
            throw new ValidationException($"El equipo no puede tener más de {MaximoJugadores} jugadores.");
        }

        foreach (Jugador j in e.Jugadores)
        {
            ValidarJugador(j, e.Jugadores);
        }
    }

    private static void ValidarImagen(string ruta)
    {
        if (ruta.Length == 0)
        {
            return;
        }
        try
        {
            // El archivo pudo moverse: solo se valida la forma de la ruta, como al abrirla.
            if (!ReferenciaExterna.EsImagenLocal(ReferenciaExterna.Validar(ruta, debeExistir: false)))
            {
                throw new ValidationException("La imagen del equipo debe ser un archivo de imagen de esta computadora.");
            }
        }
        catch (ValidationException ex) when (!ex.Message.StartsWith("La imagen", StringComparison.Ordinal))
        {
            throw new ValidationException("La imagen del equipo no es válida. " + ex.Message);
        }
    }

    /// <summary>Reglas de un jugador contra el resto del plantel: dorsal único, un arquero y un capitán.</summary>
    public static void ValidarJugador(Jugador j, IEnumerable<Jugador> plantel)
    {
        j.Nombre = (j.Nombre ?? "").Trim();
        if (j.Nombre.Length == 0)
        {
            throw new ValidationException("El nombre del jugador es obligatorio.");
        }
        if (j.Nombre.Length > 100)
        {
            throw new ValidationException("El nombre del jugador no puede superar los 100 caracteres.");
        }
        if (j.Numero is < 0 or > 99)
        {
            throw new ValidationException("El dorsal debe estar entre 0 y 99.");
        }
        if (!Enum.IsDefined(j.Posicion))
        {
            throw new ValidationException("La posición no es válida.");
        }

        foreach (Jugador otro in plantel.Where(o => !ReferenceEquals(o, j)))
        {
            if (otro.Numero == j.Numero)
            {
                throw new ValidationException($"El dorsal {j.Numero} ya lo usa {otro.Nombre}.");
            }
            if (j.Posicion == PosicionJugador.Arquero && otro.Posicion == PosicionJugador.Arquero)
            {
                throw new ValidationException($"Ya hay un arquero en el equipo ({otro.Nombre}). Solo se permite uno.");
            }
            if (j.EsCapitan && otro.EsCapitan)
            {
                throw new ValidationException($"El equipo ya tiene un capitán ({otro.Nombre}).");
            }
        }
    }
}