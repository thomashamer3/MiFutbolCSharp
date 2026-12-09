using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;

namespace MiFutbolC.Tests;

/// <summary>Los textos de tiendas y multimedia tienen tope en el servicio, URL incluida (1024 como en los formularios).</summary>
public sealed class TiendaMediaTextosTests : DatabaseTestBase
{
    private static string Web(int largo) => "https://a.com/" + new string('a', largo - 14);

    [Fact]
    public async Task Tienda_UrlEnElMaximoSeGuarda_UnoMasSeRechaza()
    {
        long id = await Services.Tiendas.GuardarAsync(new Tienda { Nombre = "T", Url = Web(1024) });
        await Assert.ThrowsAsync<ValidationException>(
            () => Services.Tiendas.GuardarAsync(new Tienda { Nombre = "T", Url = Web(1025) }));

        Assert.True(id > 0);
        Assert.Single(await Services.Tiendas.ObtenerTodasAsync());
    }

    [Fact]
    public async Task Media_UrlEnElMaximoSeGuarda_UnoMasSeRechaza()
    {
        Media Nueva(int largo) => new() { Titulo = "M", Url = Web(largo), Fecha = new DateTime(2026, 10, 1) };

        long id = await Services.Media.GuardarAsync(Nueva(1024));
        await Assert.ThrowsAsync<ValidationException>(() => Services.Media.GuardarAsync(Nueva(1025)));

        Assert.True(id > 0);
        Assert.Single(await Services.Media.ObtenerTodasAsync());
    }
}
