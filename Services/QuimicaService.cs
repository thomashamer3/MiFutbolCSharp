using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Quimica;

namespace MiFutbolC.Services;

/// <summary>Química entre jugadores (analisis.c de MiFutbolC, opción 13).</summary>
public sealed class QuimicaService
{
    private const int MaximoConteo = 99;

    private readonly QuimicaRepository _repo;

    public QuimicaService(QuimicaRepository repo) => _repo = repo;

    public Task<List<EstadisticaQuimica>> ObtenerTodasAsync(CancellationToken ct = default) => _repo.GetAllAsync(ct);

    public async Task<long> GuardarAsync(EstadisticaQuimica q, CancellationToken ct = default)
    {
        q.Jugador = q.Jugador.Trim();
        q.Posicion = q.Posicion.Trim();
        q.Comentario = q.Comentario.Trim();
        if (q.Jugador.Length is 0 or > 100)
        {
            throw new ValidationException("El nombre del compañero debe tener entre 1 y 100 caracteres.");
        }

        if (q.Posicion.Length > 40)
        {
            throw new ValidationException("La posición no puede superar los 40 caracteres.");
        }

        if (q.Comentario.Length > 200)
        {
            throw new ValidationException("El comentario no puede superar los 200 caracteres.");
        }

        ValidarConteo(q.Goles, "Los goles");
        ValidarConteo(q.AsistenciasAlUsuario, "Las veces que te asistió");
        ValidarConteo(q.AsistenciasDelUsuario, "Las veces que le asististe");
        if (q.Rating is < 1 or > 10)
        {
            throw new ValidationException("El rating debe estar entre 1 y 10.");
        }

        if (!await _repo.ExistePartidoAsync(q.PartidoId, ct))
        {
            throw new ValidationException("El partido seleccionado no existe.");
        }

        if (q.Id != 0 && !await _repo.ExisteAsync(q.Id, ct))
        {
            throw new ValidationException("El registro ya no existe.");
        }

        return await _repo.GuardarAsync(q, ct);
    }

    public Task EliminarAsync(long id, CancellationToken ct = default) => _repo.DeleteAsync(id, ct);

    /// <summary>La dupla con mejor winrate, contando al usuario con los compañeros cargados a mano; nulo sin datos.</summary>
    public async Task<DuplaResumen?> MejorDuplaAsync(string nombreUsuario, CancellationToken ct = default)
        => MejorQuimica.Calcular(await _repo.GetDuplasAsync(
            string.IsNullOrWhiteSpace(nombreUsuario) ? "Usuario" : nombreUsuario.Trim(), ct));

    private static void ValidarConteo(int valor, string campo)
    {
        if (valor is < 0 or > MaximoConteo)
        {
            throw new ValidationException($"{campo} deben estar entre 0 y {MaximoConteo}.");
        }
    }
}
