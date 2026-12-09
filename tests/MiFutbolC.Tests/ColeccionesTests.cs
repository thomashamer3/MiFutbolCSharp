using MiFutbolC.Data;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

public sealed class ColeccionesTests : DatabaseTestBase
{
    private static InventarioItem Item(string nombre, long valor = 0, TipoInventario tipo = TipoInventario.Accesorio) => new()
    {
        Nombre = nombre,
        Valor = valor,
        Tipo = tipo
    };

    private static Equipamiento Equipo(string marca, long precio, int partidos = 0, int rating = 5) => new()
    {
        Marca = marca,
        Precio = precio,
        PartidosUsados = partidos,
        Rating = rating
    };

    [Fact]
    public async Task ColeccionesIniciales_NoReaparecenSiSeBorran()
    {
        var iniciales = (await Services.Colecciones.ObtenerDatosAsync()).Colecciones;
        Assert.Equal(["Equipamiento actual", "Histórico", "Vendidos"], iniciales.Select(c => c.Nombre));
        foreach (Coleccion c in iniciales)
        {
            await Services.Colecciones.EliminarColeccionAsync(c.Id);
        }

        await new SchemaInitializer(Database).InitializeAsync();
        Assert.Empty((await Services.Colecciones.ObtenerDatosAsync()).Colecciones);
    }

    [Fact]
    public async Task Item_ValidaYConvierte()
    {
        var s = Services.Colecciones;
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarItemAsync(Item("  ")));
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarItemAsync(Item("x", -1)));
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarItemAsync(Item("x", tipo: (TipoInventario)4)));
        InventarioItem futuro = Item("x");
        futuro.FechaCompra = DateTime.Today.AddDays(1);
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarItemAsync(futuro));

        InventarioItem bolso = Item(" Bolso ", 1500_50);
        bolso.CamisetaId = await CrearCamisetaAsync();
        bolso.FechaCompra = new DateTime(2026, 3, 4);
        bolso.Id = await s.GuardarItemAsync(bolso);
        InventarioItem leido = Assert.Single((await s.ObtenerDatosAsync()).Items);
        Assert.Equal("Bolso", leido.NombreVisible);
        Assert.Equal(1500.50m, leido.ValorPesos);
        Assert.Equal(new DateTime(2026, 3, 4), leido.FechaCompra);
        Assert.Null(leido.CamisetaId);

        leido.Estado = EstadoInventario.Usado;
        await s.GuardarItemAsync(leido);
        Assert.Equal("Usado", Assert.Single((await s.ObtenerDatosAsync()).Items).EstadoTexto);
        await s.EliminarItemAsync(leido.Id);
        Assert.Empty((await s.ObtenerDatosAsync()).Items);
    }

    [Fact]
    public async Task Camisetas_SeSincronizanUnaVezYConservanElNombreAlBorrarse()
    {
        var s = Services.Colecciones;
        long titular = await CrearCamisetaAsync("Titular");
        await CrearCamisetaAsync("Suplente");
        InventarioItem vinculada = Item("", tipo: TipoInventario.Camiseta);
        vinculada.CamisetaId = titular;
        await s.GuardarItemAsync(vinculada);
        Assert.Equal(1, await s.SincronizarCamisetasAsync());
        Assert.Equal(0, await s.SincronizarCamisetasAsync());

        InventarioItem repetida = Item("", tipo: TipoInventario.Camiseta);
        repetida.CamisetaId = titular;
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarItemAsync(repetida));

        await Services.Camisetas.EliminarAsync(titular);
        var items = (await s.ObtenerDatosAsync()).Items;
        Assert.Equal(["Suplente", "Titular"], items.Select(i => i.NombreVisible).Order());
    }

    [Fact]
    public async Task Coleccion_NombreUnicoYDejaSoloLosItemsElegidos()
    {
        var s = Services.Colecciones;
        long a = await s.GuardarItemAsync(Item("Bolso", 100_00));
        long b = await s.GuardarItemAsync(Item("Guantes", 50_00));
        var retro = new Coleccion { Nombre = " Retro " };
        retro.Id = await s.GuardarColeccionAsync(retro, [a, b]);
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarColeccionAsync(new Coleccion { Nombre = "RETRO" }, []));
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarColeccionAsync(new Coleccion { Nombre = " " }, []));

        async Task<Coleccion> Leer() => (await s.ObtenerDatosAsync()).Colecciones.Single(c => c.Id == retro.Id);
        Assert.Equal((2, 150_00L), ((await Leer()).Items, (await Leer()).ValorTotal));
        await s.GuardarColeccionAsync(retro, [b]);
        Assert.Equal((1, 50_00L), ((await Leer()).Items, (await Leer()).ValorTotal));
        await s.GuardarColeccionAsync(retro, []);
        Assert.Equal(0, (await Leer()).Items);

        await s.GuardarColeccionAsync(retro, [a]);
        await s.EliminarColeccionAsync(retro.Id);
        var datos = await s.ObtenerDatosAsync();
        Assert.Equal(2, datos.Items.Count);
        Assert.All(datos.Items, i => Assert.Empty(i.ColeccionIds));
    }

    [Fact]
    public async Task Filtrar_CombinaTipoEstadoColeccionYTexto()
    {
        var s = Services.Colecciones;
        long bolso = await s.GuardarItemAsync(Item("Bolso"));
        await s.GuardarItemAsync(Item("Predator", tipo: TipoInventario.Botines));
        long retro = await s.GuardarColeccionAsync(new Coleccion { Nombre = "Retro" }, [bolso]);
        var items = (await s.ObtenerDatosAsync()).Items;

        Assert.Equal(2, ColeccionesService.Filtrar(items, null, null, null, "").Count);
        Assert.Equal("Predator", Assert.Single(ColeccionesService.Filtrar(items, TipoInventario.Botines, null, null, "")).Nombre);
        Assert.Equal("Bolso", Assert.Single(ColeccionesService.Filtrar(items, null, null, retro, "")).Nombre);
        Assert.Equal("Bolso", Assert.Single(ColeccionesService.Filtrar(items, null, null, null, " BOL ")).Nombre);
        Assert.Empty(ColeccionesService.Filtrar(items, null, EstadoInventario.Usado, null, ""));
        Assert.Equal("Retro", items.Single(i => i.Id == bolso).ColeccionesTexto);
    }

    [Fact]
    public async Task Equipamiento_ValidaYResume()
    {
        var s = Services.Colecciones;
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarEquipamientoAsync(Equipo(" ", 0)));
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarEquipamientoAsync(Equipo("Nike", 0, rating: 0)));
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarEquipamientoAsync(Equipo("Nike", 0, rating: 11)));
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarEquipamientoAsync(Equipo("Nike", -1)));
        await Assert.ThrowsAsync<ValidationException>(() => s.GuardarEquipamientoAsync(Equipo("Nike", 0, partidos: -1)));

        await s.GuardarEquipamientoAsync(Equipo("Nike", 100_000_00, partidos: 10, rating: 8));
        Equipamiento barato = Equipo("Puma", 30_000_00, partidos: 15, rating: 7);
        barato.Activo = false;
        barato.Tipo = TipoEquipamiento.Guantes;
        barato.Id = await s.GuardarEquipamientoAsync(barato);
        await s.GuardarEquipamientoAsync(Equipo("Sin uso", 5_000_00, rating: 6));

        ResumenEquipamiento r = ColeccionesService.Resumir(await s.ObtenerEquipamientoAsync());
        Assert.Equal((3, 2, 25, 135_000_00L), (r.Cantidad, r.Activos, r.Partidos, r.Gastado));
        Assert.Equal(7.0, r.RatingPromedio);
        Assert.Equal("Puma", r.MejorCostoPorPartido!.Nombre);
        Assert.Equal(2000m, r.MejorCostoPorPartido.CostoPorPartido);
        Assert.Equal([new GrupoValor("Botines", 2, 105_000_00), new GrupoValor("Guantes", 1, 30_000_00)], r.PorTipo);

        await s.EliminarEquipamientoAsync(barato.Id);
        Assert.Equal(2, (await s.ObtenerEquipamientoAsync()).Count);
    }

    [Fact]
    public void Resumen_SinDatosNoInventaPromedios()
    {
        ResumenEquipamiento r = ColeccionesService.Resumir(new List<Equipamiento>());
        Assert.Null(r.RatingPromedio);
        Assert.Null(r.MejorCostoPorPartido);
        ResumenInventario i = ColeccionesService.Resumir(new List<InventarioItem>());
        Assert.Equal((0, 0L), (i.Cantidad, i.Valor));
    }

    [Fact]
    public void ResumenInventario_SumaPorTipoYEstado()
    {
        InventarioItem usado = Item("Guantes", 20_00);
        usado.Estado = EstadoInventario.Usado;
        ResumenInventario r = ColeccionesService.Resumir(
            new List<InventarioItem> { Item("Bolso", 10_00), usado, Item("F50", 70_00, TipoInventario.Botines) });
        Assert.Equal((3, 2, 1, 100_00L), (r.Cantidad, r.Nuevos, r.Usados, r.Valor));
        Assert.Equal([new GrupoValor("Botines", 1, 70_00), new GrupoValor("Accesorio", 2, 30_00)], r.PorTipo);
    }

    private static async Task<string> Mensaje(Task tarea)
        => (await Assert.ThrowsAsync<ValidationException>(() => tarea)).Message;

    [Fact]
    public async Task Item_ValidaReferenciasTopesYLimites()
    {
        var s = Services.Colecciones;
        InventarioItem camiseta = Item("", tipo: TipoInventario.Camiseta);
        camiseta.CamisetaId = 9999;
        Assert.Contains("camiseta", await Mensaje(s.GuardarItemAsync(camiseta)), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("valor", await Mensaje(s.GuardarItemAsync(Item("x", 1_000_000_000_001))), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("nombre", await Mensaje(s.GuardarItemAsync(Item(new string('x', 121)))), StringComparison.OrdinalIgnoreCase);
        InventarioItem estado = Item("x");
        estado.Estado = (EstadoInventario)5;
        Assert.Contains("estado", await Mensaje(s.GuardarItemAsync(estado)), StringComparison.OrdinalIgnoreCase);
        InventarioItem antigua = Item("x");
        antigua.FechaCompra = new DateTime(1800, 1, 1);
        Assert.Contains("fecha", await Mensaje(s.GuardarItemAsync(antigua)), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ya no existe", await Mensaje(s.GuardarItemAsync(new InventarioItem { Id = 9999, Nombre = "x", Tipo = TipoInventario.Accesorio })));

        InventarioItem valida = Item("Bolso", 1_000_000_000_000);
        Assert.True(await s.GuardarItemAsync(valida) > 0);
    }

    [Fact]
    public async Task Coleccion_ValidaLimitesItemsYExistencia()
    {
        var s = Services.Colecciones;
        Assert.Contains("nombre", await Mensaje(s.GuardarColeccionAsync(new Coleccion { Nombre = new string('x', 101) }, [])), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("descripción", await Mensaje(s.GuardarColeccionAsync(new Coleccion { Nombre = "A", Descripcion = new string('x', 301) }, [])), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ítem", await Mensaje(s.GuardarColeccionAsync(new Coleccion { Nombre = "A" }, [9999])), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ya no existe", await Mensaje(s.GuardarColeccionAsync(new Coleccion { Id = 9999, Nombre = "A" }, [])));

        long a = await s.GuardarItemAsync(Item("Bolso"));
        long id = await s.GuardarColeccionAsync(new Coleccion { Nombre = "Dup" }, [a, a]);
        Assert.Equal(1, (await s.ObtenerDatosAsync()).Colecciones.Single(c => c.Id == id).Items);
    }

    [Fact]
    public async Task Equipamiento_ValidaReferenciasTopesYLimites()
    {
        var s = Services.Colecciones;
        Equipamiento tienda = Equipo("Nike", 0);
        tienda.TiendaId = 9999;
        Assert.Contains("tienda", await Mensaje(s.GuardarEquipamientoAsync(tienda)), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("precio", await Mensaje(s.GuardarEquipamientoAsync(Equipo("Nike", 1_000_000_000_001))), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("marca", await Mensaje(s.GuardarEquipamientoAsync(Equipo(new string('x', 101), 0))), StringComparison.OrdinalIgnoreCase);
        Equipamiento modelo = Equipo("Nike", 0);
        modelo.Modelo = new string('x', 101);
        Assert.Contains("modelo", await Mensaje(s.GuardarEquipamientoAsync(modelo)), StringComparison.OrdinalIgnoreCase);
        Equipamiento notas = Equipo("Nike", 0);
        notas.Notas = new string('x', 501);
        Assert.Contains("notas", await Mensaje(s.GuardarEquipamientoAsync(notas)), StringComparison.OrdinalIgnoreCase);
        Equipamiento tipo = Equipo("Nike", 0);
        tipo.Tipo = (TipoEquipamiento)9;
        Assert.Contains("tipo", await Mensaje(s.GuardarEquipamientoAsync(tipo)), StringComparison.OrdinalIgnoreCase);
        Equipamiento fisico = Equipo("Nike", 0);
        fisico.EstadoFisico = (EstadoEquipamiento)9;
        Assert.Contains("estado", await Mensaje(s.GuardarEquipamientoAsync(fisico)), StringComparison.OrdinalIgnoreCase);
        Equipamiento fantasma = Equipo("Nike", 0);
        fantasma.Id = 9999;
        Assert.Contains("ya no existe", await Mensaje(s.GuardarEquipamientoAsync(fantasma)));

        long tiendaId = await Services.Tiendas.GuardarAsync(new Tienda { Nombre = "Deportes" });
        Equipamiento valido = Equipo("Nike", 1_000_000_000_000);
        valido.TiendaId = tiendaId;
        Assert.True(await s.GuardarEquipamientoAsync(valido) > 0);
    }
}
