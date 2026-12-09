using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Carrera;
using MiFutbolC.Domain.Entities;

namespace MiFutbolC.Services;

public sealed class CarreraService
{
    public static readonly IReadOnlyList<string> PiesHabiles = ["Derecho", "Izquierdo", "Ambidiestro"];

    /// <summary>Tipos de hito de carrera.c; además se admite un texto propio.</summary>
    public static readonly IReadOnlyList<string> TiposHito =
        ["Memorable", "Triste", "Debut", "Clásico", "Lesión importante", "Mejor partido"];

    private readonly CarreraRepository _repo;

    private readonly EstadisticasService _estadisticas;

    private readonly LesionService _lesiones;

    public CarreraService(CarreraRepository repo, EstadisticasService estadisticas, LesionService lesiones)
    {
        _repo = repo;
        _estadisticas = estadisticas;
        _lesiones = lesiones;
    }

    public async Task<DatosCarrera> ObtenerDatosAsync(CancellationToken ct = default)
        => new(
            await _repo.GetIdentidadAsync(ct) ?? new CarreraIdentidad(),
            await _repo.GetHitosAsync(ct),
            await _estadisticas.ObtenerPartidosAsync(ct),
            await _lesiones.ObtenerListaAsync(ct: ct));

    public Task GuardarIdentidadAsync(CarreraIdentidad i, CancellationToken ct = default)
    {
        i.Nombre = Texto(i.Nombre, "El nombre", 128);
        i.Posiciones = Texto(i.Posiciones, "Las posiciones", 160);
        i.Estilo = Texto(i.Estilo, "El estilo", 80);
        i.Objetivos = Texto(i.Objetivos, "Los objetivos", 320);
        i.Historia = Texto(i.Historia, "La historia", 512);
        if (!PiesHabiles.Contains(i.PieHabil))
        {
            throw new ValidationException("El pie hábil debe ser Derecho, Izquierdo o Ambidiestro.");
        }

        Rango(i.Edad, 0, 120, "La edad");
        Rango(i.Dorsal, 0, 99, "El dorsal");
        if (i.AlturaCm is { } altura)
        {
            Rango(altura, 50, 250, "La altura");
        }
        if (i.PesoKg is { } peso)
        {
            Rango(peso, 20, 300, "El peso");
        }

        return _repo.GuardarIdentidadAsync(i, ct);
    }

    public async Task<long> GuardarHitoAsync(HitoCarrera h, CancellationToken ct = default)
    {
        h.Tipo = Texto(h.Tipo, "El tipo de hito", 64);
        h.Nota = Texto(h.Nota, "La nota", 240);
        if (h.PartidoId <= 0)
        {
            throw new ValidationException("Elija un partido.");
        }

        if (h.Tipo.Length == 0)
        {
            throw new ValidationException("El tipo de hito es obligatorio.");
        }

        if (!await _repo.ExisteAsync("partido", h.PartidoId, ct))
        {
            throw new ValidationException("El partido seleccionado no existe.");
        }

        if (h.Id != 0 && !await _repo.ExisteAsync("carrera_partido_hito", h.Id, ct))
        {
            throw new ValidationException("El hito ya no existe.");
        }

        if (await _repo.ExisteHitoAsync(h.PartidoId, h.Id, ct))
        {
            throw new ValidationException("Ese partido ya tiene un hito: edite el existente.");
        }

        return await _repo.GuardarHitoAsync(h, ct);
    }

    public Task EliminarHitoAsync(long id, CancellationToken ct = default) => _repo.EliminarHitoAsync(id, ct);

    private static string Texto(string? valor, string campo, int maximo)
    {
        string texto = (valor ?? "").Trim();
        return texto.Length <= maximo
            ? texto
            : throw new ValidationException($"{campo}: no puede superar los {maximo} caracteres.");
    }

    private static void Rango(double valor, double min, double max, string campo)
    {
        if (!(valor >= min && valor <= max))
        {
            throw new ValidationException($"{campo}: debe estar entre {min} y {max}.");
        }
    }
}
