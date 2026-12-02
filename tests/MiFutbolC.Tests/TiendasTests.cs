using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

public sealed class TiendasTests : DatabaseTestBase
{
    [Fact]
    public async Task Guardar_Valida()
    {
        var s = Services.Tiendas;
        Task Falla(Tienda t) => Assert.ThrowsAsync<ValidationException>(() => s.GuardarAsync(t));
        await Falla(new Tienda { Nombre = "  " });
        await Falla(new Tienda { Nombre = new string('x', 101) });
        await Falla(new Tienda { Nombre = "A", Rating = 11 });
        await Falla(new Tienda { Nombre = "A", Rating = -1 });
        await Falla(new Tienda { Nombre = "A", Tipo = (TipoTienda)9 });
        await Falla(new Tienda { Nombre = "A", Productos = (ProductosTienda)32 });
        await Falla(new Tienda { Nombre = "A", Email = "sin arroba" });
        await Falla(new Tienda { Nombre = "A", Url = "www.tienda.com" });
        await Falla(new Tienda { Nombre = "A", Url = @"C:\tienda.exe" });
        await Falla(new Tienda { Nombre = "A", Telefono = new string('1', 51) });
        Assert.Empty(await s.ObtenerTodasAsync());
    }

    [Fact]
    public async Task Crud_ConservaTodosLosDatosYOrdenaFavoritasPrimero()
    {
        var s = Services.Tiendas;
        await s.GuardarAsync(new Tienda { Nombre = "Alfa" });
        var zeta = new Tienda
        {
            Nombre = " Zeta ",
            Tipo = TipoTienda.Ambas,
            Url = "https://zeta.com.ar",
            Direccion = "Calle 1",
            Telefono = "11",
            Whatsapp = "22",
            Instagram = "@zeta",
            Email = "a@zeta.com",
            Productos = ProductosTienda.Botines | ProductosTienda.Accesorios,
            RangoPrecio = RangoPrecio.Premium,
            TieneEnvio = true,
            MercadoPago = true,
            Rating = 9,
            Favorito = true,
            Notas = "Buena"
        };
        zeta.Id = await s.GuardarAsync(zeta);

        var lista = await s.ObtenerTodasAsync();
        Assert.Equal(["Zeta", "Alfa"], lista.Select(t => t.Nombre));
        Tienda leida = lista[0];
        Assert.Equal("https://zeta.com.ar/", leida.Url);
        Assert.Equal(("Botines, Accesorios", "9/10", "11"), (leida.ProductosTexto, leida.RatingTexto, leida.Contacto));
        Assert.Equal((TipoTienda.Ambas, RangoPrecio.Premium, true, true, true),
            (leida.Tipo, leida.RangoPrecio, leida.TieneEnvio, leida.MercadoPago, leida.Favorito));
        Assert.Equal(("Calle 1", "22", "@zeta", "a@zeta.com", "Buena"),
            (leida.Direccion, leida.Whatsapp, leida.Instagram, leida.Email, leida.Notas));

        leida.Favorito = false;
        await s.GuardarAsync(leida);
        Assert.Equal(["Alfa", "Zeta"], (await s.ObtenerTodasAsync()).Select(t => t.Nombre));
    }

    [Fact]
    public async Task Compras_SeSumanALaTiendaYSobrevivenSiSeElimina()
    {
        var s = Services.Tiendas;
        long id = await s.GuardarAsync(new Tienda { Nombre = "Alfa", Rating = 8 });
        await s.GuardarAsync(new Tienda { Nombre = "Beta" });
        await Services.Colecciones.GuardarEquipamientoAsync(new Equipamiento { Marca = "Nike", Precio = 100_00, TiendaId = id });
        await Services.Colecciones.GuardarEquipamientoAsync(new Equipamiento { Marca = "Puma", Precio = 50_50, TiendaId = id });
        await Services.Colecciones.GuardarEquipamientoAsync(new Equipamiento { Marca = "Suelta", Precio = 1_00 });

        ResumenTiendas r = TiendaService.Resumir(await s.ObtenerTodasAsync());
        Assert.Equal((2, 2, 150_50L, "Alfa"), (r.Cantidad, r.Compras, r.Gastado, r.MayorGasto!.Nombre));
        // Una tienda sin calificar no baja el promedio.
        Assert.Equal((1, 8.0), (r.Calificadas, r.RatingPromedio!.Value));
        Assert.Contains(await Services.Colecciones.ObtenerEquipamientoAsync(), e => e.TiendaNombre == "Alfa");

        await s.EliminarAsync(id);
        var compras = await Services.Colecciones.ObtenerEquipamientoAsync();
        Assert.Equal(3, compras.Count);
        Assert.All(compras, c => Assert.Null(c.TiendaId));
    }

    [Fact]
    public void Filtrar_PorTipoProductoFavoritaYTexto()
    {
        Tienda[] tiendas =
        [
            new() { Nombre = "Online", Tipo = TipoTienda.Online, Productos = ProductosTienda.Botines },
            new() { Nombre = "Local", Tipo = TipoTienda.Fisica, Favorito = true, Direccion = "Avenida 9" },
            new() { Nombre = "Mixta", Tipo = TipoTienda.Ambas, Productos = ProductosTienda.Pelotas }
        ];
        string Nombres(TipoTienda? tipo = null, ProductosTienda? producto = null, bool favoritas = false, string buscar = "")
            => string.Join(",", TiendaService.Filtrar(tiendas, tipo, producto, favoritas, buscar).Select(t => t.Nombre));

        Assert.Equal("Online,Local,Mixta", Nombres());
        Assert.Equal("Online,Mixta", Nombres(TipoTienda.Online));
        Assert.Equal("Local,Mixta", Nombres(TipoTienda.Fisica));
        Assert.Equal("Mixta", Nombres(producto: ProductosTienda.Pelotas));
        Assert.Equal("Local", Nombres(favoritas: true));
        Assert.Equal("Local", Nombres(buscar: " avenida "));
    }

    [Fact]
    public void Resumen_SinTiendas()
    {
        ResumenTiendas r = TiendaService.Resumir([]);
        Assert.Null(r.RatingPromedio);
        Assert.Null(r.MayorGasto);
        Assert.Empty(r.PorTipo);
    }
}
