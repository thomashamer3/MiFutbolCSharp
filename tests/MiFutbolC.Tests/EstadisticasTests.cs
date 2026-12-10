using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Estadisticas;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Tests;

public sealed class EstadisticasTests
{
    private static readonly DateTime Hoy = new(2026, 12, 1);

    private static PartidoListItem P(
        int id, DateTime fecha, int goles, ResultadoPartido resultado,
        int asistencias = 0, int rendimiento = 0, string cancha = "Norte", string camiseta = "Azul",
        Clima clima = Clima.NoDefinido) => new()
        {
            Id = id,
            FechaHora = fecha,
            Goles = goles,
            Asistencias = asistencias,
            Resultado = resultado,
            Rendimiento = rendimiento,
            Cancha = cancha,
            Camiseta = camiseta,
            Clima = clima,
            Tipo = TipoPartido.Amistoso
        };

    [Fact]
    public void Calcular_SinPartidos_DevuelveCerosYMensaje()
    {
        var r = EstadisticasPartidos.Calcular([], Hoy);

        Assert.Equal(0, r.Partidos);
        Assert.Equal(0, r.PorcentajeVictorias);
        Assert.Null(r.MejorPartido);
        Assert.Null(r.Comparacion);
        Assert.Equal(EstadisticasPartidos.MesesHistorial, r.PorMes.Count);
        Assert.Contains("primero", r.Mensaje);
    }

    [Fact]
    public void Calcular_TotalesYPorcentajeIgnoranSinResultado()
    {
        var lista = new List<PartidoListItem>
        {
            P(1, Hoy.AddDays(-3), 2, ResultadoPartido.Victoria, asistencias: 1, rendimiento: 8),
            P(2, Hoy.AddDays(-2), 0, ResultadoPartido.Derrota, rendimiento: 4),
            P(3, Hoy.AddDays(-1), 1, ResultadoPartido.NoDefinido)
        };

        var r = EstadisticasPartidos.Calcular(lista, Hoy);

        Assert.Equal(3, r.Partidos);
        Assert.Equal(3, r.Goles);
        Assert.Equal(1, r.Asistencias);
        Assert.Equal(1, r.SinResultado);
        Assert.Equal(50, r.PorcentajeVictorias, 3);
        // El rendimiento 0 es "sin calificar": promedio de 8 y 4.
        Assert.Equal(6, r.RendimientoPromedio, 3);
        Assert.Equal(1, r.MejorPartido!.Id);
    }

    [Fact]
    public void Calcular_RachasActualesYMejores()
    {
        var b = new DateTime(2026, 1, 1);
        var lista = new List<PartidoListItem>
        {
            P(1, b.AddDays(1), 1, ResultadoPartido.Victoria),
            P(2, b.AddDays(2), 1, ResultadoPartido.Victoria),
            P(3, b.AddDays(3), 1, ResultadoPartido.Victoria),
            P(4, b.AddDays(4), 0, ResultadoPartido.Derrota),
            P(5, b.AddDays(5), 0, ResultadoPartido.Empate),
            P(6, b.AddDays(6), 2, ResultadoPartido.Victoria),
            // Sin resultado: no corta la racha de victorias pero sí cuenta para goles.
            P(7, b.AddDays(7), 1, ResultadoPartido.NoDefinido)
        };

        // Se pasa desordenado a propósito: el cálculo ordena por fecha.
        var r = EstadisticasPartidos.Calcular(lista.OrderByDescending(p => p.Id).ToList(), Hoy);

        Assert.Equal(1, r.RachaVictoriasActual);
        Assert.Equal(3, r.MejorRachaVictorias);
        Assert.Equal(2, r.RachaInvictoActual);
        Assert.Equal(2, r.RachaGolesActual);
        Assert.Equal(3, r.MejorRachaGoles);
    }

    [Fact]
    public void Calcular_PorMesCubreDoceMesesTerminandoEnElActual()
    {
        var lista = new List<PartidoListItem>
        {
            P(1, new DateTime(2026, 12, 1, 20, 0, 0), 3, ResultadoPartido.Victoria),
            P(2, new DateTime(2026, 1, 15), 1, ResultadoPartido.Empate),
            // Fuera de la ventana de 12 meses.
            P(3, new DateTime(2025, 12, 31), 5, ResultadoPartido.Victoria)
        };

        var r = EstadisticasPartidos.Calcular(lista, Hoy);

        Assert.Equal(12, r.PorMes.Count);
        Assert.Equal(1, r.PorMes[0].Partidos);
        Assert.Equal(1, r.PorMes[0].Goles);
        Assert.Equal(3, r.PorMes[^1].Goles);
        Assert.Equal(4, r.PorMes.Sum(m => m.Goles));
    }

    [Fact]
    public void Calcular_AgrupaPorCanchaYCamisetaOrdenadoPorUso()
    {
        var lista = new List<PartidoListItem>
        {
            P(1, Hoy.AddDays(-3), 1, ResultadoPartido.Victoria, cancha: "Sur", camiseta: "Roja"),
            P(2, Hoy.AddDays(-2), 2, ResultadoPartido.Derrota, cancha: "Norte", camiseta: "Roja"),
            P(3, Hoy.AddDays(-1), 0, ResultadoPartido.Victoria, cancha: "Norte", camiseta: "Azul",
                clima: Clima.Lluvia)
        };

        var r = EstadisticasPartidos.Calcular(lista, Hoy);

        Assert.Equal("Norte", r.PorCancha[0].Nombre);
        Assert.Equal(2, r.PorCancha[0].Partidos);
        Assert.Equal(50, r.PorCancha[0].PorcentajeVictorias, 3);
        Assert.Equal("Roja", r.PorCamiseta[0].Nombre);
        Assert.Single(r.PorClima);
        Assert.Equal("Lluvia", r.PorClima[0].Nombre);
    }

    [Fact]
    public void Calcular_ComparacionRecienteDetectaRacha()
    {
        var b = new DateTime(2026, 1, 1);
        var lista = Enumerable.Range(1, 10)
            .Select(i => P(i, b.AddDays(i), i > 5 ? 3 : 0, ResultadoPartido.Victoria, rendimiento: i > 5 ? 9 : 5))
            .ToList();

        var r = EstadisticasPartidos.Calcular(lista, Hoy);

        Assert.NotNull(r.Comparacion);
        Assert.Equal(3, r.Comparacion!.GolesRecientes, 3);
        Assert.Equal(1.5, r.Comparacion.GolesGeneral, 3);
        Assert.Equal(9, r.Comparacion.RendimientoReciente, 3);
        Assert.Contains("racha", r.Mensaje);
        Assert.Equal(10, r.Ultimos.Count);
    }
}

public sealed class PanelEstadisticasTests : DatabaseTestBase
{
    [Fact]
    public async Task ObtenerPanel_CuentaTodoEnUnaConsulta()
    {
        long cancha = await CrearCanchaAsync();
        long camiseta = await CrearCamisetaAsync();
        await CrearCamisetaAsync("Inactiva", activa: false);
        await CrearBotinAsync();

        Partido p = PartidoValido(cancha, camiseta);
        p.FechaHora = new DateTime(2026, 12, 1, 20, 0, 0);
        await Services.Partidos.GuardarAsync(p, esNuevo: true);
        Partido viejo = PartidoValido(cancha, camiseta);
        viejo.FechaHora = new DateTime(2026, 6, 1, 20, 0, 0);
        await Services.Partidos.GuardarAsync(viejo, esNuevo: true);

        var panel = await Services.Estadisticas.ObtenerPanelAsync(new DateTime(2026, 12, 15));

        Assert.Equal(1, panel.CamisetasActivas);
        Assert.Equal(1, panel.CanchasActivas);
        Assert.Equal(1, panel.BotinesActivos);
        Assert.Equal(1, panel.PartidosDelMes);
        Assert.Equal(2, panel.PartidosTotales);
        Assert.Equal(p.Goles, panel.GolesDelMes);
        Assert.Equal(p.Asistencias, panel.AsistenciasDelMes);
        Assert.Equal(await Services.Lesiones.ContarActivasAsync(), panel.LesionesActivas);
    }
}