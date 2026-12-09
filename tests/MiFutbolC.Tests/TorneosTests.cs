using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Torneos;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

public sealed class TorneosTests : DatabaseTestBase
{
    private static readonly DateTime Hoy = new(2026, 10, 30);

    private static List<TorneoEquipo> Equipos(params string[] nombres)
        => nombres.Select((n, i) => new TorneoEquipo(i + 1, n)).ToList();

    private static EncuentroTorneo E(
        long local, long visitante, int gl, int gv, string fase = "Fecha 1", EstadoEncuentro estado = EstadoEncuentro.Jugado)
        => new() { LocalId = local, VisitanteId = visitante, GolesLocal = gl, GolesVisitante = gv, Fase = fase, Estado = estado };

    private async Task<long> CrearTorneoAsync(TipoTorneo tipo, int cantidad, long? fijo = null)
    {
        var ids = new List<long>();
        for (int i = 1; i <= cantidad; i++)
        {
            ids.Add(await Services.Equipos.GuardarAsync(new Equipo { Nombre = $"Equipo {i:00}" }, esNuevo: true));
        }
        return await Services.Torneos.GuardarAsync(
            new Torneo { Nombre = "Copa", Tipo = tipo, EquipoFijoId = fijo }, ids, esNuevo: true);
    }

    private async Task<TorneoFicha> FichaAsync(long id) => (await Services.Torneos.ObtenerFichaAsync(id))!;

    /// <summary>Juega todo lo pendiente: gana siempre el equipo con menor id.</summary>
    private async Task JugarTodoAsync(long id)
    {
        while ((await FichaAsync(id)).Encuentros.FirstOrDefault(e => !e.Jugado) is EncuentroTorneo e)
        {
            bool ganaLocal = e.LocalId < e.VisitanteId;
            await Services.Torneos.RegistrarResultadoAsync(id, e.Id, ganaLocal ? 1 : 0, ganaLocal ? 0 : 1, null, Hoy);
        }
    }

    [Fact]
    public void Tabla_DesempataPorDiferenciaLuegoGolesYNombre()
    {
        var equipos = Equipos("Delta", "Beta", "Alfa", "Gama", "Zeta");
        var tabla = CalculoTorneos.CalcularTabla(equipos,
        [
            E(1, 5, 1, 0), // Delta: 3 pts, +1, 1 gol
            E(2, 5, 3, 1), // Beta: 3 pts, +2, 3 goles
            E(3, 5, 2, 0), // Alfa: 3 pts, +2, 2 goles
            E(4, 5, 2, 0), // Gama: igual que Alfa, decide el nombre
            E(1, 2, 9, 9, estado: EstadoEncuentro.Pendiente) // No cuenta.
        ]);

        Assert.Equal(["Beta", "Alfa", "Gama", "Delta", "Zeta"], tabla.Select(f => f.Equipo));
        Assert.Equal([1, 2, 3, 4, 5], tabla.Select(f => f.Posicion));
        FilaPosicion ultimo = tabla[^1];
        Assert.Equal((4, 0, 0, 4, 1, 8, -7), (ultimo.Jugados, ultimo.Ganados, ultimo.Empatados, ultimo.Perdidos,
            ultimo.GolesFavor, ultimo.GolesContra, ultimo.Diferencia));
    }

    [Fact]
    public void Tabla_PenalesCuentanComoEmpate()
    {
        var tabla = CalculoTorneos.CalcularTabla(Equipos("A", "B"),
            [E(1, 2, 1, 1, "Final", EstadoEncuentro.PenalesVisitante)]);
        Assert.All(tabla, f => Assert.Equal((1, 1), (f.Puntos, f.Empatados)));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(9)]
    public void TodosContraTodos_CadaParUnaVezYNadieRepiteFecha(int n)
    {
        var ids = Enumerable.Range(1, n).Select(i => (long)i).ToList();
        var ida = CalculoTorneos.TodosContraTodos(ids, idaYVuelta: false);
        Assert.Equal(n * (n - 1) / 2, ida.Count);
        Assert.Equal(ida.Count, ida.Select(c => (Math.Min(c.LocalId, c.VisitanteId), Math.Max(c.LocalId, c.VisitanteId))).Distinct().Count());

        var vuelta = CalculoTorneos.TodosContraTodos(ids, idaYVuelta: true);
        Assert.Equal(ida.Count * 2, vuelta.Count);
        Assert.Equal(vuelta.Count, vuelta.Select(c => (c.LocalId, c.VisitanteId)).Distinct().Count());
        Assert.Equal((n % 2 == 0 ? n - 1 : n) * 2, vuelta.Select(c => c.Fase).Distinct().Count());
        foreach (var fecha in vuelta.GroupBy(c => c.Fase))
        {
            var juegan = fecha.SelectMany(c => new[] { c.LocalId, c.VisitanteId }).ToList();
            Assert.Equal(juegan.Count, juegan.Distinct().Count());
        }
    }

    [Theory]
    [InlineData(2, "Final", 1)]
    [InlineData(4, "Semifinal", 2)]
    [InlineData(8, "Cuartos de final", 4)]
    [InlineData(16, "Octavos de final", 8)]
    [InlineData(5, "Ronda previa", 1)]
    [InlineData(7, "Ronda previa", 3)]
    public void Ronda_NombreYCruces(int n, string fase, int cruces)
    {
        var ronda = CalculoTorneos.Ronda(Enumerable.Range(1, n).Select(i => (long)i).ToList());
        Assert.Equal(cruces, ronda.Count);
        Assert.All(ronda, c => Assert.Equal(fase, c.Fase));
    }

    [Fact]
    public void Validar_RechazaNombreTipoYEquipoAjeno()
    {
        Assert.Throws<ValidationException>(() => TorneoService.Validar(new Torneo { Nombre = " " }, []));
        Assert.Throws<ValidationException>(() => TorneoService.Validar(new Torneo { Nombre = new string('x', 101) }, []));
        Assert.Throws<ValidationException>(() => TorneoService.Validar(new Torneo { Nombre = "X", Tipo = (TipoTorneo)9 }, []));
        Assert.Throws<ValidationException>(() => TorneoService.Validar(new Torneo { Nombre = "X", EquipoFijoId = 3 }, [1, 2]));
    }

    [Fact]
    public async Task Liga_FixtureResultadosCorreccionYCierre()
    {
        long id = await CrearTorneoAsync(TipoTorneo.SoloIda, 4);
        await Assert.ThrowsAsync<ValidationException>(() => Services.Torneos.FinalizarAsync(id, Hoy));
        Assert.Equal(6, await Services.Torneos.GenerarFixtureAsync(id));

        long primero = (await FichaAsync(id)).Encuentros[0].Id;
        await Assert.ThrowsAsync<ValidationException>(
            () => Services.Torneos.RegistrarResultadoAsync(id, primero, -1, 0, null, Hoy));
        await Services.Torneos.RegistrarResultadoAsync(id, primero, 0, 5, null, Hoy);
        // Corregir reemplaza el resultado (C lo sumaba dos veces en la tabla).
        await Services.Torneos.RegistrarResultadoAsync(id, primero, 2, 2, null, Hoy);
        TorneoFicha f = await FichaAsync(id);
        Assert.Equal(2, f.Clasificacion.Sum(c => c.Puntos));
        Assert.Equal(2, f.Clasificacion.Sum(c => c.Jugados));
        Assert.Equal(Hoy, f.Encuentros[0].Fecha);
        Assert.Null(f.Campeon);

        // Con resultados no se cambian los equipos, pero sí el nombre.
        var ids = f.Equipos.Select(e => e.Id).ToList();
        await Assert.ThrowsAsync<ValidationException>(() => Services.Torneos.GuardarAsync(f.Torneo, ids.Skip(1).ToList(), false));
        f.Torneo.Nombre = "Copa renombrada";
        await Services.Torneos.GuardarAsync(f.Torneo, ids, false);
        Assert.Equal(6, (await FichaAsync(id)).Encuentros.Count);

        await JugarTodoAsync(id);
        await Services.Torneos.FinalizarAsync(id, Hoy);
        f = await FichaAsync(id);
        Assert.Equal("Finalizado", f.EstadoTexto);
        await Assert.ThrowsAsync<ValidationException>(
            () => Services.Torneos.RegistrarResultadoAsync(id, primero, 1, 0, null, Hoy));
        await Assert.ThrowsAsync<ValidationException>(() => Services.Torneos.GenerarFixtureAsync(id));

        // Finalizar, reabrir y finalizar no duplica el historial.
        await Services.Torneos.ReabrirAsync(id);
        await Services.Torneos.FinalizarAsync(id, Hoy);
        var historial = await Services.Torneos.ObtenerHistorialAsync();
        Assert.Equal(1, Assert.Single(historial[f.Clasificacion[0].EquipoId]).Posicion);

        await Services.Torneos.EliminarAsync(id);
        Assert.Empty(await Services.Torneos.ObtenerFichasAsync());
        Assert.Empty(await Services.Torneos.ObtenerHistorialAsync());
    }

    [Fact]
    public async Task Resultado_RechazaGolesYFechaFueraDeRango()
    {
        long id = await CrearTorneoAsync(TipoTorneo.SoloIda, 3);
        await Services.Torneos.GenerarFixtureAsync(id);
        long partido = (await FichaAsync(id)).Encuentros[0].Id;
        Assert.Contains("goles", (await Assert.ThrowsAsync<ValidationException>(
            () => Services.Torneos.RegistrarResultadoAsync(id, partido, 100, 0, null, Hoy))).Message);
        Assert.Contains("fecha", (await Assert.ThrowsAsync<ValidationException>(
            () => Services.Torneos.RegistrarResultadoAsync(id, partido, 1, 0, null, new DateTime(1899, 12, 31)))).Message);
        await Services.Torneos.RegistrarResultadoAsync(id, partido, 99, 0, null, Hoy);
    }

    [Fact]
    public async Task Guardar_RechazaEquiposInexistentesYFinalizar_FechaFueraDeRango()
    {
        long a = await Services.Equipos.GuardarAsync(new Equipo { Nombre = "A" }, esNuevo: true);
        foreach (long malo in new long[] { 9999, 0, -1 })
        {
            Assert.Contains("equipo", (await Assert.ThrowsAsync<ValidationException>(
                () => Services.Torneos.GuardarAsync(new Torneo { Nombre = "Copa" }, [a, malo], true))).Message);
        }

        long id = await CrearTorneoAsync(TipoTorneo.SoloIda, 3);
        await Services.Torneos.GenerarFixtureAsync(id);
        await JugarTodoAsync(id);
        Assert.Contains("fecha", (await Assert.ThrowsAsync<ValidationException>(
            () => Services.Torneos.FinalizarAsync(id, new DateTime(2101, 1, 1)))).Message);
        await Services.Torneos.FinalizarAsync(id, Hoy);
    }

    [Fact]
    public async Task Editar_CambiarEquiposSinResultadosDescartaElFixture()
    {
        long id = await CrearTorneoAsync(TipoTorneo.SoloIda, 3);
        await Services.Torneos.GenerarFixtureAsync(id);
        TorneoFicha f = await FichaAsync(id);
        await Services.Torneos.GuardarAsync(f.Torneo, f.Equipos.Take(2).Select(e => e.Id).ToList(), false);
        f = await FichaAsync(id);
        Assert.Equal(2, f.Equipos.Count);
        Assert.Empty(f.Encuentros);
    }

    [Fact]
    public async Task Eliminacion_ConRondaPreviaPenalesYCampeon()
    {
        long id = await CrearTorneoAsync(TipoTorneo.EliminacionDirecta, 5);
        await Services.Torneos.GenerarFixtureAsync(id);
        EncuentroTorneo previa = Assert.Single((await FichaAsync(id)).Encuentros);
        Assert.Equal("Ronda previa", previa.Fase);

        await Assert.ThrowsAsync<ValidationException>(
            () => Services.Torneos.RegistrarResultadoAsync(id, previa.Id, 1, 1, null, Hoy));
        await Services.Torneos.RegistrarResultadoAsync(id, previa.Id, 1, 1, penalesLocal: false, Hoy);
        TorneoFicha f = await FichaAsync(id);
        Assert.Equal(2, f.Encuentros.Count(e => e.Fase == "Semifinal"));
        Assert.DoesNotContain(f.Encuentros.Skip(1), e => e.LocalId == previa.LocalId || e.VisitanteId == previa.LocalId);

        // Corregir la previa rehace las semifinales todavía sin jugar.
        await Services.Torneos.RegistrarResultadoAsync(id, previa.Id, 3, 1, null, Hoy);
        f = await FichaAsync(id);
        Assert.Equal(3, f.Encuentros.Count);
        Assert.DoesNotContain(f.Encuentros.Skip(1), e => e.LocalId == previa.VisitanteId || e.VisitanteId == previa.VisitanteId);

        await Assert.ThrowsAsync<ValidationException>(() => Services.Torneos.FinalizarAsync(id, Hoy));
        await JugarTodoAsync(id);
        await Assert.ThrowsAsync<ValidationException>(
            () => Services.Torneos.RegistrarResultadoAsync(id, previa.Id, 0, 1, null, Hoy));
        f = await FichaAsync(id);
        Assert.Equal("Equipo 01", f.Campeon);
        Assert.Equal("Equipo 01", f.Clasificacion[0].Equipo);
        EncuentroTorneo final = f.Encuentros.Single(e => e.Fase == "Final");
        Assert.Equal(final.PerdedorId, f.Clasificacion[1].EquipoId);
        Assert.Equal(previa.VisitanteId, f.Clasificacion[^1].EquipoId);
        await Services.Torneos.FinalizarAsync(id, Hoy);
    }

    [Fact]
    public async Task Grupos_ClasificanDosPorGrupoYNoSeRepitenRivalesEnSemifinal()
    {
        long chico = await CrearTorneoAsync(TipoTorneo.GruposYEliminacion, 5);
        await Assert.ThrowsAsync<ValidationException>(() => Services.Torneos.GenerarFixtureAsync(chico));
        await Services.Torneos.EliminarAsync(chico);

        var ids = (await Services.Equipos.ObtenerTodosAsync()).Select(e => e.Id).ToList();
        for (int i = 6; i <= 8; i++)
        {
            ids.Add(await Services.Equipos.GuardarAsync(new Equipo { Nombre = $"Equipo {i:00}" }, true));
        }
        long id = await Services.Torneos.GuardarAsync(
            new Torneo { Nombre = "Mundialito", Tipo = TipoTorneo.GruposYEliminacion }, ids, true);
        Assert.Equal(12, await Services.Torneos.GenerarFixtureAsync(id)); // 2 grupos de 4.

        await JugarTodoAsync(id);
        TorneoFicha f = await FichaAsync(id);
        Assert.Equal(15, f.Encuentros.Count);
        var grupos = CalculoTorneos.TablaPorGrupos(f.Equipos, f.Encuentros);
        Assert.Equal(["Grupo A", "Grupo B"], grupos.Select(g => g.Grupo).Distinct());
        Assert.All(grupos, g => Assert.Equal(3, g.Jugados)); // Sin los partidos de eliminatoria.
        foreach (EncuentroTorneo semi in f.Encuentros.Where(e => e.Fase == "Semifinal"))
        {
            Assert.NotEqual(grupos.First(g => g.EquipoId == semi.LocalId).Grupo,
                grupos.First(g => g.EquipoId == semi.VisitanteId).Grupo);
        }
        Assert.Equal("Equipo 01", f.Campeon);
    }
}
