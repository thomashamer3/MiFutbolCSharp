using MiFutbolC.Domain;
using MiFutbolC.Domain.Amigos;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

public sealed class AmigosTests : DatabaseTestBase
{
    private static Amigo A(long id, string nombre, int goles = 0, int asistencias = 0, int partidos = 0, int mejor = 0) => new()
    {
        Id = id,
        Nombre = nombre,
        Goles = goles,
        Asistencias = asistencias,
        Partidos = partidos,
        MejorRendimiento = mejor
    };

    private static string[] Orden(CriterioRanking criterio, params Amigo[] amigos)
        => RankingAmigos.Calcular(amigos, [], "", criterio).Select(f => f.Nombre).ToArray();

    [Theory]
    [InlineData(CriterioRanking.Goles, "Ana", "Beto", "Caro")]
    [InlineData(CriterioRanking.Asistencias, "Beto", "Caro", "Ana")]
    [InlineData(CriterioRanking.Partidos, "Ana", "Caro", "Beto")]
    [InlineData(CriterioRanking.Promedio, "Beto", "Ana", "Caro")]
    public void Ranking_OrdenaPorCadaCriterio(CriterioRanking criterio, params string[] esperado)
        => Assert.Equal(esperado, Orden(criterio,
            A(1, "Ana", goles: 20, asistencias: 1, partidos: 40),
            A(2, "Beto", goles: 10, asistencias: 9, partidos: 5),
            A(3, "Caro", goles: 2, asistencias: 5, partidos: 30)));

    [Fact]
    public void Ranking_DesempataEnOrdenYNumeraPuestosCorridos()
    {
        Assert.Equal(["Asistidor", "Eficaz", "Nota", "ana", "Beto", "Beto"], Orden(CriterioRanking.Goles,
            A(6, "Beto", 5, 1, 10), A(5, "Beto", 5, 1, 10), A(4, "ana", 5, 1, 10),
            A(3, "Nota", 5, 1, 10, mejor: 9), A(2, "Eficaz", 5, 1, 5), A(1, "Asistidor", 5, 2, 99)));

        var iguales = RankingAmigos.Calcular([A(6, "Beto", 1), A(5, "Beto", 1)], [], "", CriterioRanking.Goles);
        Assert.Equal([(1, 5L), (2, 6L)], iguales.Select(f => (f.Puesto, f.Id)));
        Assert.Equal(["Más goles", "Menos goles"], Orden(CriterioRanking.Partidos,
            A(1, "Menos goles", 1, partidos: 3), A(2, "Más goles", 2, partidos: 3)));
    }

    [Fact]
    public void Ranking_SinPartidosElPromedioEsCeroYElUsuarioNoAparece()
    {
        var fila = Assert.Single(RankingAmigos.Calcular([A(1, "Ana", goles: 8)], [], "Yo", CriterioRanking.Promedio));
        Assert.Equal(0, fila.Promedio);
        Assert.False(fila.EsUsuario);
        Assert.Equal("—", fila.MejorRendimientoTexto);
        Assert.Empty(RankingAmigos.Calcular([], [], "Yo", CriterioRanking.Goles));
    }

    [Fact]
    public void Ranking_ElUsuarioSumaSusPartidosConSuMejorRendimientoReal()
    {
        PartidoListItem[] partidos =
        [
            new() { Id = 1, Goles = 3, Asistencias = 1, Rendimiento = 9 },
            new() { Id = 2, Goles = 0, Asistencias = 1, Rendimiento = 0 }
        ];
        var ranking = RankingAmigos.Calcular([A(1, "Ana", 4), A(2, "Beto", 1)], partidos, " Leo ", CriterioRanking.Goles);
        Assert.Equal(["Ana", "Leo (usted)", "Beto"], ranking.Select(f => f.Nombre));
        FilaRanking usted = Assert.Single(ranking, f => f.EsUsuario);
        Assert.Equal((2, 3, 2, 2, 9, 1.5), (usted.Puesto, usted.Goles, usted.Asistencias, usted.Partidos, usted.MejorRendimiento, usted.Promedio));
        Assert.Contains(RankingAmigos.Calcular([], partidos, "", CriterioRanking.Goles), f => f.Nombre == "Usted");
    }

    [Fact]
    public async Task Crud_GuardaEditaBorraYElRankingLeeLosPartidosDeLaBase()
    {
        AmigosService servicio = Services.Amigos;
        long id = await servicio.GuardarAsync(new Amigo { Nombre = " Ana ", Posicion = " Delantero ", Goles = 7, Partidos = 5, MejorRendimiento = 8, Notas = " Zurda " }, esNuevo: true);
        Amigo ana = (await servicio.ObtenerAsync(id))!;
        Assert.Equal(("Ana", "Delantero", 7, 5, 8, "Zurda"), (ana.Nombre, ana.Posicion, ana.Goles, ana.Partidos, ana.MejorRendimiento, ana.Notas));

        ana.Goles = 1;
        await servicio.GuardarAsync(ana, esNuevo: false);
        await CrearPartidoAsync(await CrearCanchaAsync(), await CrearCamisetaAsync());
        var ranking = await servicio.ObtenerRankingAsync("Leo", CriterioRanking.Goles);
        Assert.Equal([("Leo (usted)", 2), ("Ana", 1)], ranking.Select(f => (f.Nombre, f.Goles)));

        await servicio.EliminarAsync(id);
        Assert.Null(await servicio.ObtenerAsync(id));
        Assert.True(Assert.Single(await servicio.ObtenerRankingAsync("Leo", CriterioRanking.Goles)).EsUsuario);
        await Assert.ThrowsAsync<ValidationException>(() => servicio.GuardarAsync(ana, esNuevo: false));
    }

    [Fact]
    public async Task Validar_RechazaDatosInvalidosYNoGuardaNada()
    {
        Action<Amigo>[] invalidos =
        [
            a => a.Nombre = "  ", a => a.Nombre = new string('a', 101), a => a.Posicion = new string('a', 41),
            a => a.Notas = new string('a', 241), a => a.Goles = -1, a => a.Asistencias = 10000, a => a.Partidos = -1,
            a => a.MejorRendimiento = 11, a => a.MejorRendimiento = -1
        ];
        foreach (var cambiar in invalidos)
        {
            var malo = new Amigo { Nombre = "Ana" };
            cambiar(malo);
            await Assert.ThrowsAsync<ValidationException>(() => Services.Amigos.GuardarAsync(malo, esNuevo: true));
        }
        Assert.Empty(await Services.Amigos.ObtenerRankingAsync("", CriterioRanking.Goles));
        AmigosService.Validar(new Amigo { Nombre = new string('a', 100), Goles = 9999, MejorRendimiento = 10 });
    }
}