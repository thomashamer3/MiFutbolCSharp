using MiFutbolC.Data.Repositories;

namespace MiFutbolC.Services;

/// <summary>
/// Persiste la paleta elegida en la tabla settings. El índice global se
/// compone de 4 paletas claras (modo 0) y 4 oscuras (modo 1).
/// </summary>
public sealed class SettingsService
{
    public const int PaletasPorModo = 4;

    private readonly SettingsRepository _repo;

    public SettingsService(SettingsRepository repo) => _repo = repo;

    public async Task<int> ObtenerIndiceTemaAsync(CancellationToken ct = default)
    {
        var (tema, modo) = await _repo.GetTemaAsync(ct);
        int modoSeguro = Math.Clamp(modo, 0, 1);
        int temaSeguro = Math.Clamp(tema, 0, PaletasPorModo - 1);
        return modoSeguro * PaletasPorModo + temaSeguro;
    }

    /// <summary>Marca del tutorial (settings.tutorial_completed, como tutorial.c).</summary>
    public Task<bool> TutorialCompletadoAsync(CancellationToken ct = default)
        => _repo.GetTutorialCompletadoAsync(ct);

    public Task MarcarTutorialAsync(bool completado, CancellationToken ct = default)
        => _repo.SetTutorialCompletadoAsync(completado, ct);

    public Task GuardarIndiceTemaAsync(int indice, CancellationToken ct = default)
    {
        int seguro = Math.Clamp(indice, 0, PaletasPorModo * 2 - 1);
        return _repo.SetTemaAsync(seguro % PaletasPorModo, seguro / PaletasPorModo, ct);
    }
}
