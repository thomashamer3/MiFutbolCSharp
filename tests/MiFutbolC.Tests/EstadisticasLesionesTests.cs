using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Estadisticas;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Tests;

public sealed class EstadisticasLesionesTests
{
    private static LesionListItem L(string tipo, DateTime fecha, long camisetaId = 1, string camiseta = "Azul",
        EstadoLesion estado = EstadoLesion.Activa)
        => new() { Tipo = tipo, Fecha = fecha, CamisetaId = camisetaId, Camiseta = camiseta, Estado = estado };

    private static PartidoListItem P(DateTime fecha, int goles, int asistencias, long camisetaId = 1)
        => new() { FechaHora = fecha, Goles = goles, Asistencias = asistencias, CamisetaId = camisetaId };

    [Fact]
    public void SinLesiones_DevuelveCerosYNulos()
    {
        ResumenLesiones r = EstadisticasLesiones.Calcular([], [P(new DateTime(2026, 1, 1), 2, 1)]);

        Assert.Equal(0, r.Total);
        Assert.Empty(r.PorTipo);
        Assert.Empty(r.PorCamiseta);
        Assert.Equal(12, r.PorMes.Count);
        Assert.All(r.PorMes, m => Assert.Equal(0, m.Cantidad));
        Assert.Null(r.MesConMasLesiones);
        Assert.Null(r.DiasPromedioEntreLesiones);
        Assert.Null(r.RendimientoAntes);
        Assert.Null(r.RendimientoDespues);
    }

    [Fact]
    public void Conteos_PorTipoCamisetaYMes()
    {
        LesionListItem[] lesiones =
        [
            L("Esguince", new DateTime(2026, 3, 5)),
            L(" esguince ", new DateTime(2026, 3, 20), 2, "Roja"),
            L("Desgarro", new DateTime(2026, 7, 1), estado: EstadoLesion.EnTratamiento),
            L("Esguince", new DateTime(2025, 7, 9), 2, "Roja")
        ];

        ResumenLesiones r = EstadisticasLesiones.Calcular(lesiones, []);

        Assert.Equal((4, 3), (r.Total, r.Activas));
        Assert.Equal([new ConteoLesiones("Esguince", 3), new ConteoLesiones("Desgarro", 1)], r.PorTipo);
        Assert.Equal([new ConteoLesiones("Azul", 2), new ConteoLesiones("Roja", 2)], r.PorCamiseta);
        Assert.Equal("Enero", r.PorMes[0].Nombre);
        Assert.Equal((2, 2), (r.PorMes[2].Cantidad, r.PorMes[6].Cantidad));
        // Empate entre marzo y julio: gana el primero del año.
        Assert.Equal("Marzo", r.MesConMasLesiones);
    }

    [Fact]
    public void DiasPromedio_EntreLesionesConsecutivasDeLaMismaCamiseta()
    {
        LesionListItem[] lesiones =
        [
            L("A", new DateTime(2026, 1, 1)),
            L("A", new DateTime(2026, 1, 31)),   // 30 días
            L("A", new DateTime(2026, 1, 11)),   // ordenadas: 1 -> 11 -> 31 = 10 y 20
            L("A", new DateTime(2026, 6, 1), 2), // sola en su camiseta: no aporta
        ];

        Assert.Equal(15, EstadisticasLesiones.Calcular(lesiones, []).DiasPromedioEntreLesiones);
    }

    [Fact]
    public void Rendimiento_AntesYDespues_PromediaGolesMasAsistenciasDeLaMismaCamiseta()
    {
        LesionListItem[] lesiones = [L("A", new DateTime(2026, 5, 1))];
        PartidoListItem[] partidos =
        [
            P(new DateTime(2026, 4, 1), 1, 1),     // antes: 2
            P(new DateTime(2026, 4, 20), 3, 1),    // antes: 4
            P(new DateTime(2026, 6, 1), 0, 1),     // después: 1
            P(new DateTime(2026, 4, 1), 9, 9, 2),  // otra camiseta: no cuenta
        ];

        ResumenLesiones r = EstadisticasLesiones.Calcular(lesiones, partidos);

        Assert.Equal(3, r.RendimientoAntes);
        Assert.Equal(1, r.RendimientoDespues);
    }
}

public sealed class LesionListaTests : DatabaseTestBase
{
    [Fact]
    public async Task ObtenerLista_IncluyeElIdDeLaCamiseta()
    {
        long camiseta = await CrearCamisetaAsync("Roja");
        await CrearLesionAsync(camiseta);

        LesionListItem item = Assert.Single(await Services.Lesiones.ObtenerListaAsync());

        Assert.Equal((camiseta, "Roja"), (item.CamisetaId, item.Camiseta));
    }
}
