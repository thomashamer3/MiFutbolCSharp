using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Records;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Tests;

public sealed class RecordsTests
{
    private static readonly DateTime Dia = new(2025, 3, 1, 20, 0, 0);

    private static PartidoListItem P(
        int id, DateTime fecha, int goles = 0, int asistencias = 0, int rendimiento = 0,
        ResultadoPartido resultado = ResultadoPartido.NoDefinido,
        long cancha = 1, long camiseta = 1) => new()
        {
            Id = id,
            FechaHora = fecha,
            Goles = goles,
            Asistencias = asistencias,
            Rendimiento = rendimiento,
            Resultado = resultado,
            CanchaId = cancha,
            Cancha = $"Cancha {cancha}",
            CamisetaId = camiseta,
            Camiseta = $"Camiseta {camiseta}"
        };

    [Fact]
    public void Calcular_SinPartidos_NoHayRecords()
    {
        var r = RecordsRankings.Calcular([]);

        Assert.Null(r.MasGoles);
        Assert.Null(r.MasAsistencias);
        Assert.Null(r.MejorContribucion);
        Assert.Null(r.MejorRendimiento);
        Assert.Null(r.PeorRendimiento);
        Assert.Null(r.MejorCombinacion);
        Assert.Null(r.MejorTemporada);
        Assert.Equal(0, r.MejorRachaGoleadora.Partidos);
        Assert.Null(r.MejorRachaGoleadora.Inicio);
        Assert.Empty(r.Top5);
        Assert.Empty(r.RankingCamisetas);
    }

    [Fact]
    public void Calcular_RecordDeGolesDesempataPorFechaMasReciente()
    {
        var partidos = new[]
        {
            P(1, Dia, goles: 3),
            P(2, Dia.AddDays(10), goles: 3, asistencias: 1),
            P(3, Dia.AddDays(5), goles: 1, asistencias: 4)
        };

        var r = RecordsRankings.Calcular(partidos);

        Assert.Equal(2, r.MasGoles!.Id);
        Assert.Equal(3, r.MasAsistencias!.Id);
        Assert.Equal(3, r.MejorContribucion!.Id);
    }

    [Fact]
    public void Calcular_SinGolesNiAsistencias_NoHayRecordDeCero()
    {
        var r = RecordsRankings.Calcular([P(1, Dia), P(2, Dia.AddDays(1))]);

        Assert.Null(r.MasGoles);
        Assert.Null(r.MasAsistencias);
        Assert.Equal(2, r.PartidosSinGoles);
        Assert.Equal(2, r.PartidosSinAsistencias);
    }

    [Fact]
    public void Calcular_RendimientoCeroSeIgnoraEnMejorPeorYPromedios()
    {
        var partidos = new[]
        {
            P(1, Dia, rendimiento: 0, cancha: 1, camiseta: 1),
            P(2, Dia.AddDays(1), rendimiento: 9, cancha: 1, camiseta: 1),
            P(3, Dia.AddDays(2), rendimiento: 6, cancha: 1, camiseta: 1),
            P(4, Dia.AddDays(3), rendimiento: 4, cancha: 2, camiseta: 1),
            P(5, new DateTime(2026, 1, 5), rendimiento: 3, cancha: 2, camiseta: 2)
        };

        var r = RecordsRankings.Calcular(partidos);

        Assert.Equal(2, r.MejorRendimiento!.Id);
        Assert.Equal(5, r.PeorRendimiento!.Id);
        // Cancha 1 + camiseta 1: (9 + 6) / 2; el 0 no cuenta.
        Assert.Equal(new CombinacionRendimiento("Cancha 1", "Camiseta 1", 7.5, 2), r.MejorCombinacion);
        Assert.Equal(new CombinacionRendimiento("Cancha 2", "Camiseta 2", 3, 1), r.PeorCombinacion);
        Assert.Equal(3, r.Combinaciones.Count);
        Assert.Equal(new TemporadaRendimiento(2025, 6.33, 3), r.MejorTemporada);
        Assert.Equal(new TemporadaRendimiento(2026, 3, 1), r.PeorTemporada);
        Assert.Equal([2025, 2026], r.Temporadas.Select(t => t.Anio));
    }

    [Fact]
    public void Calcular_RachasEnOrdenFechaEIdConFechas()
    {
        // Mismo día: el id desempata. Orden: 1(gol) 2(gol) 3(gol) 4(sin) 5(sin) 6(gol).
        var partidos = new[]
        {
            P(6, Dia.AddDays(3), goles: 1),
            P(3, Dia.AddDays(1), goles: 2),
            P(2, Dia.AddDays(1), goles: 1),
            P(1, Dia, goles: 1),
            P(5, Dia.AddDays(2)),
            P(4, Dia.AddDays(1))
        };

        var r = RecordsRankings.Calcular(partidos);

        Assert.Equal(new RachaPartidos(3, Dia, Dia.AddDays(1)), r.MejorRachaGoleadora);
        Assert.Equal(new RachaPartidos(2, Dia.AddDays(1), Dia.AddDays(2)), r.PeorRachaSinGoles);
    }

    [Fact]
    public void Calcular_RachaEmpatadaConservaLaPrimera()
    {
        var partidos = new[] { P(1, Dia, goles: 1), P(2, Dia.AddDays(1)), P(3, Dia.AddDays(2), goles: 1) };

        var r = RecordsRankings.Calcular(partidos);

        Assert.Equal(new RachaPartidos(1, Dia, Dia), r.MejorRachaGoleadora);
    }

    [Fact]
    public void Calcular_Top5OrdenaPorRendimientoContribucionYFecha()
    {
        var partidos = new[]
        {
            P(1, Dia, rendimiento: 8, goles: 1),
            P(2, Dia.AddDays(1), rendimiento: 8, goles: 3),
            P(3, Dia.AddDays(2), rendimiento: 9),
            P(4, Dia.AddDays(3), rendimiento: 8, goles: 1),
            P(5, Dia.AddDays(4), rendimiento: 2),
            P(6, Dia.AddDays(5), rendimiento: 0, goles: 5)
        };

        var r = RecordsRankings.Calcular(partidos);

        Assert.Equal([3, 2, 4, 1, 5], r.Top5.Select(p => p.Id));
    }

    [Fact]
    public void Calcular_RankingDeCamisetasPorWinrateVictoriasYPartidos()
    {
        var partidos = new[]
        {
            // Camiseta 1: 1 V de 2 (50 %). Camiseta 2: 2 V de 4 (50 %, más victorias). Camiseta 3: 1 V de 1.
            P(1, Dia, resultado: ResultadoPartido.Victoria, camiseta: 1),
            P(2, Dia.AddDays(1), resultado: ResultadoPartido.Derrota, camiseta: 1),
            P(3, Dia.AddDays(2), resultado: ResultadoPartido.Victoria, camiseta: 2),
            P(4, Dia.AddDays(3), resultado: ResultadoPartido.Victoria, camiseta: 2),
            P(5, Dia.AddDays(4), resultado: ResultadoPartido.Empate, camiseta: 2),
            P(6, Dia.AddDays(5), resultado: ResultadoPartido.NoDefinido, camiseta: 2),
            P(7, Dia.AddDays(6), resultado: ResultadoPartido.Victoria, camiseta: 3)
        };

        var r = RecordsRankings.Calcular(partidos);

        Assert.Equal(["Camiseta 3", "Camiseta 2", "Camiseta 1"], r.RankingCamisetas.Select(c => c.Camiseta));
        var dos = r.RankingCamisetas[1];
        Assert.Equal((4, 2, 1, 0), (dos.Partidos, dos.Victorias, dos.Empates, dos.Derrotas));
        Assert.Equal(50, dos.PorcentajeVictorias, 3);
    }
}