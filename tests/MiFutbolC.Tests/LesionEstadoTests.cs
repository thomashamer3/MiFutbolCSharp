using MiFutbolC.Domain.Enums;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

public sealed class LesionEstadoTests : DatabaseTestBase
{
    [Theory]
    [InlineData(EstadoLesion.Activa, EstadoLesion.EnTratamiento)]
    [InlineData(EstadoLesion.EnTratamiento, EstadoLesion.Mejorando)]
    [InlineData(EstadoLesion.Mejorando, EstadoLesion.Recuperado)]
    [InlineData(EstadoLesion.Recuperado, EstadoLesion.Recaida)]
    [InlineData(EstadoLesion.Recaida, EstadoLesion.EnTratamiento)]
    public void SiguienteEstado_SigueElCicloDeMiFutbolC(EstadoLesion actual, EstadoLesion esperado)
    {
        Assert.Equal(esperado, LesionService.SiguienteEstado(actual));
    }

    [Fact]
    public async Task AvanzarEstado_GuardaYDescuentaDeActivas()
    {
        long camiseta = await CrearCamisetaAsync();
        long id = await CrearLesionAsync(camiseta);
        Assert.Equal(1, await Services.Lesiones.ContarActivasAsync());

        EstadoLesion nuevo = await Services.Lesiones.AvanzarEstadoAsync(id);

        Assert.Equal(EstadoLesion.EnTratamiento, nuevo);
        Assert.Equal(EstadoLesion.EnTratamiento, (await Services.Lesiones.ObtenerAsync(id))!.Estado);
        Assert.Equal(0, await Services.Lesiones.ContarActivasAsync());
    }

    [Fact]
    public async Task AvanzarEstado_LesionInexistenteLanza()
    {
        await Assert.ThrowsAsync<MiFutbolC.Domain.ValidationException>(
            () => Services.Lesiones.AvanzarEstadoAsync(999));
    }
}
