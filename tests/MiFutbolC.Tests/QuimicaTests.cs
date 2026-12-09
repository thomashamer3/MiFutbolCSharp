using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Quimica;

namespace MiFutbolC.Tests;

public sealed class QuimicaTests : DatabaseTestBase
{
    private async Task<long> PartidoAsync(ResultadoPartido resultado = ResultadoPartido.Victoria)
    {
        long cancha = await CrearCanchaAsync($"C{Guid.NewGuid():N}");
        long camiseta = await CrearCamisetaAsync($"K{Guid.NewGuid():N}");
        return await CrearPartidoAsync(cancha, camiseta, null, p => p.Resultado = resultado);
    }

    private async Task SqlAsync(string sql)
    {
        await using var cn = await Database.OpenAsync();
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }

    private static EstadisticaQuimica Valida(long partidoId, string jugador = "Beto") => new()
    {
        PartidoId = partidoId,
        Jugador = jugador,
        Posicion = "Defensor",
        Goles = 1,
        AsistenciasAlUsuario = 2,
        AsistenciasDelUsuario = 3,
        Rating = 8,
        Comentario = "Buena dupla"
    };

    [Fact]
    public async Task Guardar_Valida_CadaCampoNombraElError()
    {
        long partido = await PartidoAsync();
        async Task Falla(Action<EstadisticaQuimica> ajustar, string campo)
        {
            var q = Valida(partido);
            ajustar(q);
            var ex = await Assert.ThrowsAsync<ValidationException>(() => Services.Quimica.GuardarAsync(q));
            Assert.Contains(campo, ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        await Falla(q => q.Jugador = "  ", "compañero");
        await Falla(q => q.Jugador = new string('x', 101), "compañero");
        await Falla(q => q.Posicion = new string('x', 41), "posición");
        await Falla(q => q.Comentario = new string('x', 201), "comentario");
        await Falla(q => q.Goles = -1, "goles");
        await Falla(q => q.Goles = 100, "goles");
        await Falla(q => q.AsistenciasAlUsuario = -1, "te asistió");
        await Falla(q => q.AsistenciasDelUsuario = 100, "asististe");
        await Falla(q => q.Rating = 0, "rating");
        await Falla(q => q.Rating = 11, "rating");
        await Falla(q => q.PartidoId = partido + 99, "partido");
        Assert.Empty(await Services.Quimica.ObtenerTodasAsync());
    }

    [Fact]
    public async Task Crud_GuardaEditaYElimina()
    {
        long p1 = await PartidoAsync();
        long p2 = await PartidoAsync();
        long id = await Services.Quimica.GuardarAsync(Valida(p1, "  Beto "));

        var guardada = Assert.Single(await Services.Quimica.ObtenerTodasAsync());
        Assert.Equal(id, guardada.Id);
        Assert.Equal("Beto", guardada.Jugador);
        Assert.Equal((p1, 1, 2, 3, 8), (guardada.PartidoId, guardada.Goles, guardada.AsistenciasAlUsuario, guardada.AsistenciasDelUsuario, guardada.Rating));
        Assert.Equal("Buena dupla", guardada.Comentario);

        guardada.PartidoId = p2;
        guardada.Rating = 10;
        guardada.Jugador = "Carlos";
        await Services.Quimica.GuardarAsync(guardada);
        var editada = Assert.Single(await Services.Quimica.ObtenerTodasAsync());
        Assert.Equal((id, p2, 10, "Carlos"), (editada.Id, editada.PartidoId, editada.Rating, editada.Jugador));

        await Services.Quimica.EliminarAsync(id);
        Assert.Empty(await Services.Quimica.ObtenerTodasAsync());
    }

    [Fact]
    public async Task Editar_FilaInexistente_Falla()
    {
        long partido = await PartidoAsync();
        var q = Valida(partido);
        q.Id = 999;
        var ex = await Assert.ThrowsAsync<ValidationException>(() => Services.Quimica.GuardarAsync(q));
        Assert.Equal("El registro ya no existe.", ex.Message);
    }

    [Fact]
    public async Task BorrarElPartido_BorraSusEstadisticasEnCascada()
    {
        long p1 = await PartidoAsync();
        long p2 = await PartidoAsync();
        await Services.Quimica.GuardarAsync(Valida(p1, "A"));
        await Services.Quimica.GuardarAsync(Valida(p2, "B"));

        await Services.Partidos.EliminarAsync(p1);

        Assert.Equal("B", Assert.Single(await Services.Quimica.ObtenerTodasAsync()).Jugador);
    }

    [Fact]
    public async Task MejorDupla_CombinaEquiposYEstadisticasManuales()
    {
        long victoria = await PartidoAsync(ResultadoPartido.Victoria);
        long derrota = await PartidoAsync(ResultadoPartido.Derrota);
        await SqlAsync($"INSERT INTO equipo (nombre, partido_id) VALUES ('E1', {victoria});" +
            "INSERT INTO jugador (equipo_id, nombre, numero, posicion) SELECT MAX(id), 'Ana', 1, 0 FROM equipo;" +
            "INSERT INTO jugador (equipo_id, nombre, numero, posicion) SELECT MAX(id), 'Luis', 2, 0 FROM equipo;");
        await Services.Quimica.GuardarAsync(Valida(victoria, "Beto"));
        await Services.Quimica.GuardarAsync(Valida(derrota, "Beto"));

        var mejor = await Services.Quimica.MejorDuplaAsync("Yo");

        // Ana + Luis: 1 victoria, 0 derrotas (100%); Yo + Beto: 1 victoria, 1 derrota (50%).
        Assert.NotNull(mejor);
        Assert.Equal(("Ana", "Luis", 1, 0, 100.0), (mejor.JugadorA, mejor.JugadorB, mejor.Victorias, mejor.Derrotas, mejor.Winrate));
    }

    [Fact]
    public async Task MejorDupla_SinDatos_EsNulo()
        => Assert.Null(await Services.Quimica.MejorDuplaAsync("Yo"));

    [Fact]
    public void Mejor_OrdenaPorWinrateYLosEmpatesNoCuentanEnElCociente()
    {
        static DuplaPartido D(string a, string b, ResultadoPartido r) => new(a, b, r);
        var mejor = MejorQuimica.Calcular(
        [
            D("A", "B", ResultadoPartido.Victoria), D("A", "B", ResultadoPartido.Derrota),
            D("C", "D", ResultadoPartido.Victoria), D("C", "D", ResultadoPartido.Victoria), D("C", "D", ResultadoPartido.Derrota), D("C", "D", ResultadoPartido.Derrota),
            D("E", "F", ResultadoPartido.Victoria), D("E", "F", ResultadoPartido.Victoria), D("E", "F", ResultadoPartido.Empate)
        ]);

        Assert.Equal(("E", "F", 2, 0, 1), (mejor!.JugadorA, mejor.JugadorB, mejor.Victorias, mejor.Derrotas, mejor.Empates));
    }

    [Fact]
    public void Mejor_Empates_DesempataPorVictoriasLuegoPartidosLuegoNombre()
    {
        static DuplaPartido D(string a, string b, ResultadoPartido r) => new(a, b, r);
        var porVictorias = MejorQuimica.Calcular(
        [
            D("A", "B", ResultadoPartido.Victoria), D("A", "B", ResultadoPartido.Derrota),
            D("C", "D", ResultadoPartido.Victoria), D("C", "D", ResultadoPartido.Victoria),
            D("C", "D", ResultadoPartido.Derrota), D("C", "D", ResultadoPartido.Derrota)
        ]);
        Assert.Equal("C", porVictorias!.JugadorA);

        var porPartidos = MejorQuimica.Calcular(
        [
            D("A", "B", ResultadoPartido.Victoria), D("C", "D", ResultadoPartido.Victoria), D("C", "D", ResultadoPartido.Empate)
        ]);
        Assert.Equal("C", porPartidos!.JugadorA);

        var porNombre = MejorQuimica.Calcular(
        [
            D("Z", "Y", ResultadoPartido.Victoria), D("A", "B", ResultadoPartido.Victoria)
        ]);
        Assert.Equal("A", porNombre!.JugadorA);
    }

    [Fact]
    public void Mejor_SinDuplas_EsNulo()
        => Assert.Null(MejorQuimica.Calcular([]));
}
