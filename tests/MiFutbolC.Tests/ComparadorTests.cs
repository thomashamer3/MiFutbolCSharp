using MiFutbolC.Domain.Estadisticas;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Tests;

public sealed class ComparadorTests
{
    private static PartidoListItem P(int goles, int asistencias, int rendimiento = 0)
        => new() { Goles = goles, Asistencias = asistencias, Rendimiento = rendimiento };

    [Fact]
    public void Medir_PromediaPorPartidoYElRendimientoSoloDeLosCalificados()
    {
        MetricasLado m = Comparador.Medir([P(2, 1, 8), P(0, 1, 0), P(1, 1, 6)]);

        Assert.Equal((3, 1.0, 1.0, 7.0), (m.Partidos, m.Goles, m.Asistencias, m.Rendimiento));
    }

    [Fact]
    public void Medir_SinPartidos_TodoCero()
        => Assert.Equal(new MetricasLado(0, 0, 0, 0), Comparador.Medir([]));

    [Fact]
    public void Comparar_DiferenciaPorcentajeYGanadorPorMetrica()
    {
        var a = new MetricasLado(4, 1.5, 1, 7);
        var b = new MetricasLado(2, 1, 1, 0);

        IReadOnlyList<FilaComparador> filas = Comparador.Comparar(a, b, "Azul", "Roja");

        Assert.Equal(["Goles", "Asistencias", "Rendimiento"], filas.Select(f => f.Metrica));
        Assert.Equal(new FilaComparador("Goles", 1.5, 1, 0.5, 50, "Azul"), filas[0]);
        Assert.Equal(new FilaComparador("Asistencias", 1, 1, 0, 0, "Empate"), filas[1]);
        // Sin base en B no hay porcentaje (C mostraba 0 %, que confunde).
        Assert.Equal(new FilaComparador("Rendimiento", 7, 0, 7, null, "Azul"), filas[2]);
    }

    [Fact]
    public void Comparar_GanaB_CuandoSuPromedioEsMayor()
        => Assert.Equal("Roja", Comparador.Comparar(new(1, 0.5, 0, 0), new(1, 2, 0, 0), "Azul", "Roja")[0].Ganador);

    [Theory]
    [InlineData(null, 2L, "Elija qué comparar en A y en B.")]
    [InlineData(1L, null, "Elija qué comparar en A y en B.")]
    [InlineData(3L, 3L, "Elija dos opciones distintas.")]
    [InlineData(1L, 2L, null)]
    public void ValidarSeleccion(long? a, long? b, string? error)
        => Assert.Equal(error, Comparador.ValidarSeleccion(a, b));

    [Fact]
    public void ValidarPeriodos_RechazaInicioPosteriorAlFinal()
    {
        DateTime ene = new(2026, 1, 1), jun = new(2026, 6, 30);

        Assert.Null(Comparador.ValidarPeriodos(ene, jun, ene, ene));
        Assert.Equal("El periodo A empieza después de terminar.", Comparador.ValidarPeriodos(jun, ene, ene, jun));
        Assert.Equal("El periodo B empieza después de terminar.", Comparador.ValidarPeriodos(ene, jun, jun, ene));
    }

    [Fact]
    public void EnPeriodo_IncluyeAmbosDiasCompletos()
    {
        PartidoListItem[] partidos =
        [
            new() { FechaHora = new DateTime(2026, 1, 1, 9, 0, 0) },
            new() { FechaHora = new DateTime(2026, 1, 31, 23, 0, 0) },
            new() { FechaHora = new DateTime(2026, 2, 1, 0, 30, 0) }
        ];

        Assert.Equal(2, Comparador.EnPeriodo(partidos, new DateTime(2026, 1, 1, 12, 0, 0), new DateTime(2026, 1, 31)).Count);
    }
}
