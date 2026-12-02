using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Amigos;
using MiFutbolC.Domain.Entities;

namespace MiFutbolC.Services;

/// <summary>Ranking de amigos (opción 23 de MiFutbolC): perfiles locales, sin red.</summary>
public sealed class AmigosService
{
    private readonly AmigoRepository _repo;

    private readonly EstadisticasService _estadisticas;

    public AmigosService(AmigoRepository repo, EstadisticasService estadisticas)
    {
        _repo = repo;
        _estadisticas = estadisticas;
    }

    public Task<Amigo?> ObtenerAsync(long id, CancellationToken ct = default) => _repo.GetByIdAsync(id, ct);

    public async Task<IReadOnlyList<FilaRanking>> ObtenerRankingAsync(
        string nombreUsuario, CriterioRanking criterio, CancellationToken ct = default)
        => RankingAmigos.Calcular(
            await _repo.GetAllAsync(ct), await _estadisticas.ObtenerPartidosAsync(ct), nombreUsuario, criterio);

    public async Task<long> GuardarAsync(Amigo a, bool esNuevo, CancellationToken ct = default)
    {
        Validar(a);
        if (esNuevo)
        {
            return await _repo.InsertAsync(a, ct);
        }

        if (!await _repo.UpdateAsync(a, ct))
        {
            throw new ValidationException("El amigo ya no existe.");
        }
        return a.Id;
    }

    public Task EliminarAsync(long id, CancellationToken ct = default) => _repo.DeleteAsync(id, ct);

    /// <summary>Normaliza y valida; lanza <see cref="ValidationException"/> con el primer error.</summary>
    public static void Validar(Amigo a)
    {
        a.Nombre = a.Nombre.Trim();
        a.Posicion = a.Posicion.Trim();
        a.Notas = a.Notas.Trim();

        if (a.Nombre.Length == 0)
        {
            throw new ValidationException("El nombre del amigo es obligatorio.");
        }
        Largo(a.Nombre, 100, "El nombre");
        Largo(a.Posicion, 40, "La posición");
        Largo(a.Notas, 240, "Las notas");
        foreach (var (valor, campo) in new[] { (a.Goles, "Los goles"), (a.Asistencias, "Las asistencias"), (a.Partidos, "Los partidos") })
        {
            if (valor is < 0 or > Amigo.MaximoEstadistica)
            {
                throw new ValidationException($"{campo} deben estar entre 0 y {Amigo.MaximoEstadistica}.");
            }
        }
        if (a.MejorRendimiento is < 0 or > 10)
        {
            throw new ValidationException("El mejor rendimiento debe estar entre 0 y 10.");
        }
    }

    private static void Largo(string texto, int maximo, string campo)
    {
        if (texto.Length > maximo)
        {
            throw new ValidationException($"{campo}: el máximo es de {maximo} caracteres.");
        }
    }
}
