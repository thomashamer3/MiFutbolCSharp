using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

public sealed class MediaTests : DatabaseTestBase
{
    private string Archivo(string nombre)
    {
        string ruta = Path.Combine(Root, nombre);
        File.WriteAllText(ruta, "x");
        return ruta;
    }

    [Fact]
    public async Task Guardar_Valida()
    {
        var s = Services.Media;
        Task Falla(Media m) => Assert.ThrowsAsync<ValidationException>(() => s.GuardarAsync(m));
        await Falla(new Media { Titulo = "  " });
        await Falla(new Media { Titulo = new string('x', 201) });
        await Falla(new Media { Titulo = "A", Tipo = (TipoMedia)5 });
        await Falla(new Media { Titulo = "A", Entidad = EntidadMedia.Partido });
        await Falla(new Media { Titulo = "A", Url = "youtube.com" });
        await Falla(new Media { Titulo = "A", Url = @"\\servidor\foto.png" });
        await Falla(new Media { Titulo = "A", Url = Archivo("truco.bat") });
        await Falla(new Media { Titulo = "A", Url = Path.Combine(Root, "no_existe.png") });
        Assert.Empty(await s.ObtenerTodasAsync());

        await s.GuardarAsync(new Media { Titulo = " Sin dirección " });
        Assert.Equal("Sin dirección", Assert.Single(await s.ObtenerTodasAsync()).Titulo);
    }

    [Fact]
    public async Task ArchivoMovido_SeMarcaYAunAsiPermiteCorregirElTitulo()
    {
        var s = Services.Media;
        string ruta = Archivo("foto.png");
        await s.GuardarAsync(new Media { Titulo = "Foto", Tipo = TipoMedia.Foto, Url = ruta });
        Media m = Assert.Single(await s.ObtenerTodasAsync());
        Assert.Equal((MediaService.OrigenArchivo, ruta), (m.Origen, m.Url));

        File.Delete(ruta);
        m = Assert.Single(await s.ObtenerTodasAsync());
        Assert.Equal(MediaService.OrigenNoDisponible, m.Origen);
        m.Titulo = "Foto vieja";
        await s.GuardarAsync(m);
        Assert.Equal("Foto vieja", Assert.Single(await s.ObtenerTodasAsync()).Titulo);
        m.Url = Path.Combine(Root, "otra.png");
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarAsync(m));
    }

    [Fact]
    public async Task Asociacion_MuestraElNombreYSeLimpiaAlBorrarElRegistro()
    {
        var s = Services.Media;
        long cancha = await CrearCanchaAsync("La Bombonera");
        long camiseta = await CrearCamisetaAsync("Titular");
        long botin = await CrearBotinAsync("Predator");
        long partido = await CrearPartidoAsync(cancha, camiseta);
        (EntidadMedia Entidad, long Id, string Texto)[] casos =
        [
            (EntidadMedia.Partido, partido, "Partido: 24/10/2026 · Rival"),
            (EntidadMedia.Camiseta, camiseta, "Camiseta: Titular"),
            (EntidadMedia.Cancha, cancha, "Cancha: La Bombonera"),
            (EntidadMedia.Botin, botin, "Botín: Predator")
        ];
        foreach (var caso in casos)
        {
            await s.GuardarAsync(new Media { Titulo = caso.Entidad.ToString(), Entidad = caso.Entidad, EntidadId = caso.Id });
        }
        var lista = await s.ObtenerTodasAsync();
        Assert.All(casos, c =>
        {
            Media m = lista.Single(x => x.Titulo == c.Entidad.ToString());
            Assert.Equal((c.Entidad, (long?)c.Id, c.Texto), (m.Entidad, m.EntidadId, m.AsociadoTexto));
        });

        // Cambiar la asociación no deja la anterior.
        Media cambiada = lista.Single(x => x.Entidad == EntidadMedia.Botin);
        cambiada.Entidad = EntidadMedia.Partido;
        cambiada.EntidadId = partido;
        await s.GuardarAsync(cambiada);
        Assert.Equal(2, (await s.ObtenerTodasAsync()).Count(m => m.Entidad == EntidadMedia.Partido));

        await Services.Partidos.EliminarAsync(partido);
        lista = await s.ObtenerTodasAsync();
        Assert.Equal(4, lista.Count);
        Assert.Equal(2, lista.Count(m => m.Entidad == EntidadMedia.Ninguna && m.EntidadId is null && m.AsociadoTexto == ""));
    }

    [Fact]
    public async Task Editar_ConservaLaFechaDeAltaYEliminarNoBorraElArchivo()
    {
        var s = Services.Media;
        string ruta = Archivo("nota.pdf");
        var alta = new DateTime(2025, 3, 4, 10, 20, 30);
        long id = await s.GuardarAsync(new Media { Titulo = "Nota", Url = ruta, Fecha = alta });
        await s.GuardarAsync(new Media { Id = id, Titulo = "Nota nueva", Url = ruta });
        Assert.Equal(alta, Assert.Single(await s.ObtenerTodasAsync()).Fecha);

        await s.EliminarAsync(id);
        Assert.Empty(await s.ObtenerTodasAsync());
        Assert.True(File.Exists(ruta));
    }

    [Fact]
    public void Filtrar_PorTipoAsociacionYTexto()
    {
        Media[] lista =
        [
            new() { Titulo = "Gol", Tipo = TipoMedia.Video, Entidad = EntidadMedia.Partido, EntidadNombre = "24/10/2026 · Los Pibes" },
            new() { Titulo = "Equipo", Tipo = TipoMedia.Foto, Descripcion = "Final del torneo" }
        ];
        Assert.Equal(2, MediaService.Filtrar(lista, null, null, "").Count);
        Assert.Equal("Equipo", Assert.Single(MediaService.Filtrar(lista, TipoMedia.Foto, null, "")).Titulo);
        Assert.Equal("Equipo", Assert.Single(MediaService.Filtrar(lista, null, EntidadMedia.Ninguna, "")).Titulo);
        Assert.Equal("Gol", Assert.Single(MediaService.Filtrar(lista, null, null, " pibes")).Titulo);
        Assert.Equal("Equipo", Assert.Single(MediaService.Filtrar(lista, null, null, "TORNEO")).Titulo);
    }

    [Fact]
    public void Resumir_CuentaPorOrigenTipoYMes()
    {
        var hoy = new DateTime(2026, 12, 2);
        Media[] lista =
        [
            new() { Titulo = "a", Origen = MediaService.OrigenWeb, Fecha = hoy },
            new() { Titulo = "b", Origen = MediaService.OrigenArchivo, Tipo = TipoMedia.Foto, Fecha = new(2026, 1, 31), Entidad = EntidadMedia.Cancha },
            new() { Titulo = "c", Origen = MediaService.OrigenNoDisponible, Fecha = new(2025, 12, 31) }
        ];
        ResumenMedia r = MediaService.Resumir(lista, hoy);
        Assert.Equal((3, 1, 1, 1, 1), (r.Cantidad, r.Web, r.Archivos, r.NoDisponibles, r.Asociadas));
        Assert.Equal([("Video", 2), ("Foto", 1)], r.PorTipo);
        Assert.Equal([("Nada en particular", 2), ("Cancha", 1)], r.PorEntidad);
        Assert.Equal(12, r.PorMes.Count);
        Assert.Equal((1, 1, 2), (r.PorMes[0].Cantidad, r.PorMes[^1].Cantidad, r.PorMes.Sum(m => m.Cantidad)));
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("https://a.com", MediaService.OrigenWeb)]
    [InlineData(@"\\servidor\foto.png", MediaService.OrigenNoDisponible)]
    [InlineData(@"C:\Windows\notepad.exe", MediaService.OrigenNoDisponible)]
    public void DescribirOrigen(string url, string esperado) => Assert.Equal(esperado, MediaService.DescribirOrigen(url));

    [Fact]
    public async Task Guardar_ValidaAsociacionFechaYExistencia()
    {
        var s = Services.Media;
        async Task<string> Mensaje(Media m) => (await Assert.ThrowsAsync<ValidationException>(() => s.GuardarAsync(m))).Message;
        Assert.Contains("partido", await Mensaje(new Media { Titulo = "A", Entidad = EntidadMedia.Partido, EntidadId = 9999 }), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("camiseta", await Mensaje(new Media { Titulo = "A", Entidad = EntidadMedia.Camiseta, EntidadId = 9999 }), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("cancha", await Mensaje(new Media { Titulo = "A", Entidad = EntidadMedia.Cancha, EntidadId = 9999 }), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("botín", await Mensaje(new Media { Titulo = "A", Entidad = EntidadMedia.Botin, EntidadId = 9999 }), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("partido", await Mensaje(new Media { Titulo = "A", Entidad = EntidadMedia.Partido, EntidadId = 0 }), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("fecha", await Mensaje(new Media { Titulo = "A", Fecha = new DateTime(1800, 1, 1) }), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("fecha", await Mensaje(new Media { Titulo = "A", Fecha = new DateTime(2101, 1, 1) }), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("descripción", await Mensaje(new Media { Titulo = "A", Descripcion = new string('x', 1001) }), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ya no existe", await Mensaje(new Media { Id = 9999, Titulo = "A" }));
        Assert.Empty(await s.ObtenerTodasAsync());

        long camiseta = await CrearCamisetaAsync("Titular");
        long id = await s.GuardarAsync(new Media { Titulo = "Ok", Entidad = EntidadMedia.Camiseta, EntidadId = camiseta });
        Assert.Equal(camiseta, Assert.Single(await s.ObtenerTodasAsync()).EntidadId);
        long libre = await s.GuardarAsync(new Media { Titulo = "Libre", Entidad = EntidadMedia.Ninguna, EntidadId = 9999 });
        Assert.Null((await s.ObtenerTodasAsync()).Single(m => m.Id == libre).EntidadId);
        Assert.NotEqual(id, libre);
    }
}
