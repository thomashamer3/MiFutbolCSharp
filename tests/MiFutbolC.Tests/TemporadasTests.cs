using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

public sealed class TemporadasTests : DatabaseTestBase
{
    private static readonly Temporada T2026 = new()
    {
        Id = 1,
        Nombre = "2026",
        Inicio = new DateTime(2026, 1, 1),
        Fin = new DateTime(2026, 12, 31)
    };

    private static PartidoListItem P(
        DateTime fecha, ResultadoPartido resultado, int goles = 0, int rendimiento = 0, int precio = 0) => new()
        {
            FechaHora = fecha,
            Resultado = resultado,
            Goles = goles,
            Rendimiento = rendimiento,
            PrecioCentavos = precio
        };

    private static DatosTemporadas Datos(params PartidoListItem[] partidos) => new([], partidos, [], [], [], []);

    [Fact]
    public void Validar_RechazaNombreYFechasInvalidas()
    {
        Assert.Throws<ValidationException>(() => TemporadaService.Validar(new Temporada { Nombre = " " }));
        Assert.Throws<ValidationException>(() => TemporadaService.Validar(new Temporada { Nombre = new string('x', 101) }));
        Assert.Throws<ValidationException>(() => TemporadaService.Validar(
            new Temporada { Nombre = "X", Inicio = new DateTime(2026, 2, 1), Fin = new DateTime(2026, 1, 31) }));
        Assert.Throws<ValidationException>(() => TemporadaService.Validar(
            new Temporada { Nombre = "X", Inicio = new DateTime(1800, 1, 1) }));
        TemporadaService.Validar(new Temporada { Nombre = "X", Inicio = new DateTime(2026, 1, 1), Fin = new DateTime(2026, 1, 1) });
    }

    [Fact]
    public void Validar_RechazaDescripcionLargaYAnioFuturo()
    {
        Assert.Contains("descripción", Assert.Throws<ValidationException>(() => TemporadaService.Validar(
            new Temporada { Nombre = "X", Descripcion = new string('x', 501), Inicio = T2026.Inicio, Fin = T2026.Fin })).Message);
        Assert.Contains("fechas", Assert.Throws<ValidationException>(() => TemporadaService.Validar(
            new Temporada { Nombre = "X", Inicio = new DateTime(2101, 1, 1), Fin = new DateTime(2101, 2, 1) })).Message);
    }

    [Fact]
    public async Task Guardar_RechazaTorneoInexistenteYTemporadaBorrada()
    {
        Assert.Contains("torneo", (await Assert.ThrowsAsync<ValidationException>(() => Services.Temporadas.GuardarAsync(
            new Temporada { Nombre = "X", Inicio = T2026.Inicio, Fin = T2026.Fin, TorneoIds = [9999] }, true))).Message);
        Assert.Contains("ya no existe", (await Assert.ThrowsAsync<ValidationException>(() => Services.Temporadas.GuardarAsync(
            new Temporada { Id = 9999, Nombre = "X", Inicio = T2026.Inicio, Fin = T2026.Fin }, false))).Message);
    }

    [Theory]
    [InlineData("2025-12-31", EstadoTemporada.Planificada)]
    [InlineData("2026-01-01", EstadoTemporada.Activa)]
    [InlineData("2026-12-31", EstadoTemporada.Activa)]
    [InlineData("2027-01-01", EstadoTemporada.Finalizada)]
    public void Estado_SaleDeLasFechas(string hoy, EstadoTemporada esperado)
        => Assert.Equal(esperado, T2026.Estado(DateTime.Parse(hoy)));

    [Fact]
    public void Fases_CubrenLaTemporadaSinHuecos()
    {
        var t = new Temporada { Nombre = "X", Inicio = new DateTime(2025, 8, 1), Fin = new DateTime(2026, 6, 30) };
        var fases = TemporadaService.Fases(t);
        Assert.Equal(["Pretemporada", "Temporada regular", "Postemporada"], fases.Select(f => f.Nombre));
        Assert.Equal(t.Inicio, fases[0].Inicio);
        Assert.Equal(fases[0].Fin.AddDays(1), fases[1].Inicio);
        Assert.Equal(fases[1].Fin.AddDays(1), fases[2].Inicio);
        Assert.Equal(t.Fin, fases[2].Fin);

        t.Fin = t.Inicio;
        Assert.Equal(t.Inicio, Assert.Single(TemporadaService.Fases(t)).Fin);
    }

    [Fact]
    public void Resumen_SoloCuentaLoQueCaeEnLaTemporada()
    {
        var datos = Datos(
            P(new DateTime(2025, 12, 31, 23, 0, 0), ResultadoPartido.Victoria, goles: 9),
            P(new DateTime(2026, 1, 1, 0, 30, 0), ResultadoPartido.Victoria, goles: 2, rendimiento: 8, precio: 500_00),
            P(new DateTime(2026, 3, 10), ResultadoPartido.Empate, goles: 1, rendimiento: 6),
            P(new DateTime(2026, 3, 20), ResultadoPartido.Derrota),
            P(new DateTime(2026, 12, 31, 23, 30, 0), (ResultadoPartido)0, goles: 1)) with
        {
            Lesiones = [new DateTime(2026, 3, 10), new DateTime(2027, 1, 1)],
            Movimientos =
            [
                new MovimientoFinanciero { Fecha = new DateTime(2026, 1, 5), Tipo = TipoMovimiento.Gasto, Monto = 100_00 },
                new MovimientoFinanciero { Fecha = new DateTime(2026, 1, 6), Tipo = TipoMovimiento.Ingreso, Monto = 900_00 },
                new MovimientoFinanciero { Fecha = new DateTime(2025, 1, 6), Tipo = TipoMovimiento.Ingreso, Monto = 1 }
            ]
        };

        var r = TemporadaService.CalcularResumen(T2026, datos, new DateTime(2027, 5, 1));
        Assert.Equal(12, r.Meses.Count);
        Assert.Equal((4, 4, 1, 1, 1, 1), (r.Partidos, r.Goles, r.Ganados, r.Empatados, r.Perdidos, r.Lesiones));
        Assert.Equal(100 / 3.0, r.PorcentajeVictorias, 6); // Sin contar el partido sin resultado.
        Assert.Equal(7, r.Rendimiento); // Sin contar los no calificados.
        Assert.Equal(600_00, r.Meses[0].GastosCentavos); // Movimientos + precio de los partidos.
        Assert.Equal(900_00, r.IngresosCentavos);
        Assert.Equal(1, r.Meses[2].Lesiones);
        Assert.Equal(10, r.Fatiga); // Solo el partido del 31/12 entra en los últimos 14 días.
    }

    [Fact]
    public void Fatiga_TopeDeCienYCeroSiNoEmpezo()
    {
        var hoy = new DateTime(2026, 6, 15);
        var muchos = Enumerable.Range(0, 14).Select(i => P(hoy.AddDays(-i), ResultadoPartido.Victoria)).ToArray();
        Assert.Equal(100, TemporadaService.CalcularResumen(T2026, Datos(muchos), hoy).Fatiga);
        Assert.Equal(0, TemporadaService.CalcularResumen(T2026, Datos(muchos), new DateTime(2025, 6, 1)).Fatiga);
        // El día 15 hacia atrás ya no cuenta.
        Assert.Equal(0, TemporadaService.CalcularResumen(
            T2026, Datos(P(hoy.AddDays(-14), ResultadoPartido.Victoria)), hoy).Fatiga);
    }

    [Fact]
    public void Comparar_MuestraLaDiferenciaConSigno()
    {
        var hoy = new DateTime(2027, 5, 1);
        var a = TemporadaService.CalcularResumen(T2026, Datos(P(new DateTime(2026, 2, 1), ResultadoPartido.Victoria, 3)), hoy);
        var b = TemporadaService.CalcularResumen(T2026, Datos(), hoy);
        var filas = TemporadaService.Comparar(a, b);
        Assert.Equal(new FilaComparacion("Goles", "3", "0", "-3"), filas.Single(f => f.Metrica == "Goles"));
        Assert.Equal("0", filas.Single(f => f.Metrica == "Lesiones").Diferencia);
        Assert.Equal("+3", TemporadaService.Comparar(b, a).Single(f => f.Metrica == "Goles").Diferencia);
    }

    [Fact]
    public async Task Guardar_ConTorneosYResumenDeCampeonYMejorEquipo()
    {
        long azul = await Services.Equipos.GuardarAsync(new Equipo { Nombre = "Azul" }, true);
        long rojo = await Services.Equipos.GuardarAsync(new Equipo { Nombre = "Rojo" }, true);
        async Task<long> TorneoAsync(string nombre, int golesAzul, int golesRojo)
        {
            long id = await Services.Torneos.GuardarAsync(new Torneo { Nombre = nombre }, [azul, rojo], true);
            await Services.Torneos.GenerarFixtureAsync(id);
            var e = (await Services.Torneos.ObtenerFichaAsync(id))!.Encuentros[0];
            bool azulLocal = e.LocalId == azul;
            await Services.Torneos.RegistrarResultadoAsync(id, e.Id,
                azulLocal ? golesAzul : golesRojo, azulLocal ? golesRojo : golesAzul, null, new DateTime(2026, 5, 1));
            return id;
        }
        long copa = await TorneoAsync("Copa", 1, 0);
        long liga = await TorneoAsync("Liga", 0, 4);

        long id = await Services.Temporadas.GuardarAsync(
            new Temporada { Nombre = " 2026 ", Inicio = T2026.Inicio, Fin = T2026.Fin, TorneoIds = [copa, liga] }, true);
        await Assert.ThrowsAsync<ValidationException>(() => Services.Temporadas.GuardarAsync(
            new Temporada { Nombre = "Otra", TorneoIds = [copa] }, true));

        DatosTemporadas datos = await Services.Temporadas.ObtenerDatosAsync();
        Temporada t = Assert.Single(datos.Temporadas);
        Assert.Equal("2026", t.Nombre);
        var r = TemporadaService.CalcularResumen(t, datos, new DateTime(2026, 6, 1));
        Assert.Equal((2, 5, "Rojo", 3), (r.PartidosTorneos, r.GolesTorneos, r.MejorEquipo, r.PuntosMejorEquipo));
        string texto = TemporadaService.Texto(t, r, new DateTime(2026, 6, 1));
        Assert.Contains("Copa: Completo · campeón: Azul", texto);
        Assert.Contains("Activa", texto);

        // Editar la misma temporada conserva sus torneos; eliminarla no borra los torneos.
        t.TorneoIds = [liga];
        await Services.Temporadas.GuardarAsync(t, false);
        Assert.Equal([liga], Assert.Single(await Services.Temporadas.ObtenerTodasAsync()).TorneoIds);
        await Services.Temporadas.EliminarAsync(id);
        Assert.Empty(await Services.Temporadas.ObtenerTodasAsync());
        Assert.Equal(2, (await Services.Torneos.ObtenerFichasAsync()).Count);
    }

    [Fact]
    public async Task BalancePorAnio_UsaElMarcadorDelEquipo()
    {
        long cancha = await CrearCanchaAsync(), camiseta = await CrearCamisetaAsync();
        await CrearPartidoAsync(cancha, camiseta, ajustar: p => p.FechaHora = new DateTime(2025, 5, 1, 20, 0, 0));
        await CrearPartidoAsync(cancha, camiseta, ajustar: p =>
        {
            p.FechaHora = new DateTime(2026, 5, 1, 20, 0, 0);
            p.Resultado = ResultadoPartido.Derrota;
            p.GolesEquipo = 1;
            p.GolesRival = 4;
        });

        var anios = (await Services.Temporadas.ObtenerDatosAsync()).PorAnio;
        Assert.Equal(["2026", "2025"], anios.Select(a => a.Anio));
        Assert.Equal((0, 1, -3, 0.0), (anios[0].Puntos, anios[0].Perdidos, anios[0].Diferencia, anios[0].PorcentajeVictorias));
        Assert.Equal((3, 3, 1, 100.0), (anios[1].Puntos, anios[1].GolesFavor, anios[1].GolesContra, anios[1].PorcentajeVictorias));
    }
}