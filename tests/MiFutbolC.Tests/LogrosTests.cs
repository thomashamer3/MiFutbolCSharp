using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Logros;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Tests;

public sealed class LogrosTests
{
    private static readonly DateTime Dia = new(2026, 6, 1, 20, 0, 0);

    private static PartidoListItem P(
        int id, int dia, ResultadoPartido resultado = ResultadoPartido.NoDefinido, int goles = 0,
        int asistencias = 0, int rendimiento = 0, int animo = 0, long camiseta = 1, long cancha = 1) => new()
        {
            Id = id,
            FechaHora = Dia.AddDays(dia),
            Resultado = resultado,
            Goles = goles,
            Asistencias = asistencias,
            Rendimiento = rendimiento,
            EstadoAnimo = animo,
            CamisetaId = camiseta,
            Camiseta = $"Camiseta {camiseta}",
            CanchaId = cancha
        };

    private static LogroCalculado L(IReadOnlyList<LogroCalculado> logros, string nombre)
        => logros.Single(l => l.Definicion.Nombre == nombre);

    [Theory]
    [InlineData(0, 5, EstadoLogro.NoIniciado)]
    [InlineData(3, 5, EstadoLogro.EnProgreso)]
    [InlineData(5, 5, EstadoLogro.Completado)]
    [InlineData(7, 5, EstadoLogro.Completado)]
    public void Estado_SegunProgresoYObjetivo(double progreso, double objetivo, EstadoLogro esperado)
        => Assert.Equal(esperado, Logros.Estado(progreso, objetivo));

    [Fact]
    public void Catalogo_TieneIdsYNombresUnicosYSinSimulados()
    {
        var todos = CatalogoLogros.Todos;
        Assert.True(todos.Count > 100);
        Assert.Equal(todos.Count, todos.Select(d => d.Id).Distinct().Count());
        Assert.Equal(todos.Count, todos.Select(d => d.Nombre).Distinct().Count());
        Assert.DoesNotContain(todos, d => d.Descripcion.Contains("simulado"));
        Assert.All(todos, d => Assert.True(d.Objetivo > 0));
    }

    [Fact]
    public void Calcular_SinPartidos_TodoNoIniciado()
    {
        var logros = Logros.Calcular([]);

        Assert.Equal(CatalogoLogros.Todos.Count, logros.Count);
        Assert.All(logros, l => Assert.Equal(EstadoLogro.NoIniciado, l.Estado));
        Assert.All(logros, l => Assert.Equal(0, l.Fraccion));
    }

    [Fact]
    public void Calcular_UmbralesDeSeriesDeGoles()
    {
        var partidos = new[] { P(1, 0, goles: 3), P(2, 1, goles: 2) };

        var logros = Logros.Calcular(partidos);

        Assert.Equal(EstadoLogro.Completado, L(logros, "Primer Gol").Estado);
        Assert.Equal(EstadoLogro.Completado, L(logros, "Goleador Novato").Estado);
        var promedio = L(logros, "Goleador Promedio");
        Assert.Equal(EstadoLogro.EnProgreso, promedio.Estado);
        Assert.Equal("5/10", promedio.ProgresoTexto);
        Assert.Equal(0.5, promedio.Fraccion, 3);
        Assert.Equal(EstadoLogro.Completado, L(logros, "Primer Hat-Trick").Estado);
        Assert.Equal(EstadoLogro.NoIniciado, L(logros, "Primer Hat-Trick Doble").Estado);
    }

    [Fact]
    public void Calcular_LogrosEnNPartidos_CuentanPartidosNoGoles()
    {
        // C sumaba goles: 6 goles en 2 victorias completaban "Anotar en 5 partidos ganados".
        var partidos = new[]
        {
            P(1, 0, ResultadoPartido.Victoria, goles: 3),
            P(2, 1, ResultadoPartido.Victoria, goles: 3),
            P(3, 2, ResultadoPartido.Empate, goles: 1, asistencias: 2)
        };

        var logros = Logros.Calcular(partidos);

        Assert.Equal(2, L(logros, "Gol en Victoria").Progreso);
        Assert.Equal(6, L(logros, "Goleador Victorioso").Progreso);
        Assert.Equal(3, L(logros, "Contribuidor en Empates").Progreso);
    }

    [Fact]
    public void Calcular_RachasUsanOrdenFechaEId()
    {
        // Mismo día: el id desempata. Orden real: V(1) V(2) V(4) D(3).
        var partidos = new List<PartidoListItem>
        {
            P(3, 1, ResultadoPartido.Derrota),
            P(4, 0, ResultadoPartido.Victoria),
            P(1, 0, ResultadoPartido.Victoria),
            P(2, 0, ResultadoPartido.Victoria),
            P(5, 2, ResultadoPartido.NoDefinido),
            P(6, 3, ResultadoPartido.Derrota)
        };

        var logros = Logros.Calcular(partidos);

        Assert.Equal(3, L(logros, "Racha de Victorias").Progreso);
        Assert.Equal(EstadoLogro.Completado, L(logros, "Racha de Victorias").Estado);
        // El partido sin resultado no corta la racha de derrotas (como en Estadísticas).
        Assert.Equal(2, L(logros, "Racha de Derrotas").Progreso);
        Assert.Equal(0, L(logros, "Racha de Empates").Progreso);
    }

    [Fact]
    public void Calcular_UltimoPartidoEsElMasRecientePorFechaEId()
    {
        var partidos = new[] { P(9, 0, goles: 0, rendimiento: 10), P(2, 5, goles: 1, rendimiento: 7), P(1, 5, goles: 0) };

        var logros = Logros.Calcular(partidos);

        Assert.Equal(EstadoLogro.Completado, L(logros, "Último Gol").Estado);
        Assert.Equal("7/10", L(logros, "Último Rendimiento Perfecto").ProgresoTexto);
    }

    [Fact]
    public void Calcular_CalificacionCeroNoCuentaComoBajaNiEnPromedios()
    {
        var partidos = new[] { P(1, 0, rendimiento: 0, animo: 0), P(2, 1, rendimiento: 8, animo: 6) };

        var logros = Logros.Calcular(partidos);

        Assert.Equal(EstadoLogro.NoIniciado, L(logros, "Rendimiento Bajo").Estado);
        Assert.Equal(EstadoLogro.NoIniciado, L(logros, "Ánimo Bajo").Estado);
        Assert.Equal(EstadoLogro.Completado, L(logros, "Promedio Rendimiento Alto").Estado);
        Assert.Equal(6, L(logros, "Promedio Ánimo Alto").Progreso);
    }

    [Fact]
    public void Calcular_PromediosConDecimales()
    {
        var partidos = new[] { P(1, 0, goles: 1), P(2, 1), P(3, 2), P(4, 3, goles: 1) };

        var logros = Logros.Calcular(partidos);

        Assert.Equal(EstadoLogro.Completado, L(logros, "Promedio Goleador").Estado);
        Assert.Equal(EstadoLogro.EnProgreso, L(logros, "Promedio Goleador Experto").Estado);
        Assert.Equal(EstadoLogro.NoIniciado, L(logros, "Promedio Asistente").Estado);
    }

    [Fact]
    public void Calcular_FiltroPorCamisetaYCanchasDistintas()
    {
        var partidos = new[]
        {
            P(1, 0, ResultadoPartido.Victoria, goles: 1, camiseta: 1, cancha: 10),
            P(2, 1, ResultadoPartido.Victoria, goles: 1, camiseta: 1, cancha: 11),
            P(3, 2, ResultadoPartido.Derrota, goles: 4, camiseta: 2, cancha: 10)
        };

        var todas = Logros.Calcular(partidos);
        var camiseta1 = Logros.Calcular(partidos, camisetaId: 1);
        var camiseta2 = Logros.Calcular(partidos, camisetaId: 2);

        Assert.Equal(6, L(todas, "Goleador Novato").Progreso);
        Assert.Equal(2, L(camiseta1, "Goleador Novato").Progreso);
        Assert.Equal(2, L(todas, "Explorador de Canchas").Progreso);
        Assert.Equal(2, L(camiseta1, "Explorador de Canchas").Progreso);
        Assert.Equal(1, L(camiseta2, "Explorador de Canchas").Progreso);
        Assert.Equal(EstadoLogro.Completado, L(camiseta2, "Primer Hat-Trick Doble").Estado);
        Assert.Equal(EstadoLogro.NoIniciado, L(camiseta1, "Primer Hat-Trick Doble").Estado);
        Assert.All(Logros.Calcular(partidos, camisetaId: 99), l => Assert.Equal(EstadoLogro.NoIniciado, l.Estado));
    }
}