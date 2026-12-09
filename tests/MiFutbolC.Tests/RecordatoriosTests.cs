using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

public sealed class RecordatoriosTests : DatabaseTestBase
{
    private static readonly DateTime Hoy = new(2026, 12, 1);

    private Task<long> CrearAsync(
        string titulo, DateTime fecha, Periodicidad periodicidad = Periodicidad.UnaVez,
        DateTime? fin = null, bool completado = false, string hora = "", string tematica = "Partidos")
        => Services.Recordatorios.GuardarAsync(new Recordatorio
        {
            Titulo = titulo,
            Fecha = fecha,
            Hora = hora,
            Periodicidad = periodicidad,
            FechaFin = fin,
            Completado = completado,
            Tematica = tematica
        }, esNuevo: true);

    [Theory]
    [InlineData("  ", "", Periodicidad.UnaVez, "título")]
    [InlineData("Pagar cancha", "25:00", Periodicidad.UnaVez, "hora")]
    [InlineData("Pagar cancha", "8:5", Periodicidad.UnaVez, "hora")]
    [InlineData("Pagar cancha", "", (Periodicidad)7, "periodicidad")]
    public async Task Guardar_RechazaDatosInvalidos(string titulo, string hora, Periodicidad periodicidad, string campo)
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() => Services.Recordatorios.GuardarAsync(
            new Recordatorio { Titulo = titulo, Hora = hora, Periodicidad = periodicidad, Fecha = Hoy }, esNuevo: true));
        Assert.Contains(campo, ex.Message);
    }

    [Theory]
    [InlineData("titulo", "título")]
    [InlineData("nota", "nota")]
    [InlineData("tematica", "temática")]
    [InlineData("fecha", "fecha")]
    [InlineData("fin", "fin")]
    [InlineData("finMax", "fin")]
    public async Task Guardar_RechazaLargosYFechasFueraDeRango(string caso, string campo)
    {
        var r = new Recordatorio { Titulo = "Pagar", Fecha = Hoy, Periodicidad = Periodicidad.Diario };
        switch (caso)
        {
            case "titulo": r.Titulo = new string('a', 101); break;
            case "nota": r.Nota = new string('a', 501); break;
            case "tematica": r.Tematica = new string('a', 51); break;
            case "fecha": r.Fecha = new DateTime(1899, 12, 31); break;
            case "fin": r.FechaFin = new DateTime(2101, 1, 1); break;
            default: r.FechaFin = DateTime.MaxValue; break;
        }
        var ex = await Assert.ThrowsAsync<ValidationException>(() => Services.Recordatorios.GuardarAsync(r, esNuevo: true));
        Assert.Contains(campo, ex.Message);

        r = new Recordatorio { Titulo = "Pagar", Fecha = Hoy, Periodicidad = Periodicidad.Diario, FechaFin = new DateTime(2100, 12, 31) };
        Assert.True(await Services.Recordatorios.GuardarAsync(r, esNuevo: true) > 0);
    }

    [Fact]
    public async Task RecordatorioBorrado_ActualizarYCompletarFallan()
    {
        long id = await CrearAsync("Pagar", Hoy);
        var r = (await Services.Recordatorios.ObtenerAsync(id))!;
        await Services.Recordatorios.EliminarAsync(id);
        var ex = await Assert.ThrowsAsync<ValidationException>(() => Services.Recordatorios.GuardarAsync(r, esNuevo: false));
        Assert.Contains("recordatorio", ex.Message);
        ex = await Assert.ThrowsAsync<ValidationException>(() => Services.Recordatorios.CambiarCompletadoAsync(id, true));
        Assert.Contains("recordatorio", ex.Message);
    }

    [Fact]
    public async Task Guardar_FechaFinAnteriorSoloFallaEnRecurrentes()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => CrearAsync("Semanal", Hoy, Periodicidad.Semanal, fin: Hoy.AddDays(-1)));

        long id = await CrearAsync("  Una vez  ", Hoy, fin: Hoy.AddDays(-1), hora: "21:30");
        Recordatorio guardado = (await Services.Recordatorios.ObtenerAsync(id))!;
        Assert.Equal("Una vez", guardado.Titulo);
        Assert.Null(guardado.FechaFin);
        Assert.Equal(Hoy.AddHours(21.5), guardado.FechaHora);
    }

    [Theory]
    [InlineData("2026-11-25", Periodicidad.Diario, "2026-12-01")]
    [InlineData("2026-11-24", Periodicidad.Semanal, "2026-12-01")]
    [InlineData("2026-11-25", Periodicidad.Semanal, "2026-12-02")]
    [InlineData("2026-10-01", Periodicidad.Semanal, "2026-12-03")]
    [InlineData("2026-11-01", Periodicidad.Mensual, "2026-12-01")]
    [InlineData("2026-10-31", Periodicidad.Mensual, "2026-12-31")]
    [InlineData("2025-12-15", Periodicidad.Mensual, "2026-12-15")]
    public void SiguienteOcurrencia_LlegaALaPrimeraDesdeHoy(string fecha, Periodicidad p, string esperada)
        => Assert.Equal(DateTime.Parse(esperada), RecordatorioService.SiguienteOcurrencia(DateTime.Parse(fecha), p, Hoy, null));

    [Theory]
    [InlineData("2026-01-31", "2026-02-01", "2026-02-28")]
    [InlineData("2024-01-31", "2024-02-10", "2024-02-29")]
    [InlineData("2026-01-31", "2026-03-05", "2026-03-31")]
    [InlineData("2026-01-31", "2026-04-05", "2026-04-30")]
    public void SiguienteOcurrencia_MensualAjustaElFinDeMes(string fecha, string hoy, string esperada)
        => Assert.Equal(DateTime.Parse(esperada),
            RecordatorioService.SiguienteOcurrencia(DateTime.Parse(fecha), Periodicidad.Mensual, DateTime.Parse(hoy), null));

    [Fact]
    public void SiguienteOcurrencia_NoAvanzaSiNoCorresponde()
    {
        Assert.Null(RecordatorioService.SiguienteOcurrencia(Hoy.AddDays(-3), Periodicidad.UnaVez, Hoy, null));
        Assert.Null(RecordatorioService.SiguienteOcurrencia(Hoy, Periodicidad.Diario, Hoy, null));
        Assert.Null(RecordatorioService.SiguienteOcurrencia(Hoy.AddDays(-7), Periodicidad.Mensual, Hoy, Hoy.AddDays(10)));
        Assert.Equal(Hoy, RecordatorioService.SiguienteOcurrencia(Hoy.AddDays(-7), Periodicidad.Semanal, Hoy, Hoy));
    }

    [Fact]
    public async Task AvanzarRecurrentes_MueveLaMismaFilaYRespetaFinYCompletados()
    {
        long diario = await CrearAsync("Diario", Hoy.AddDays(-3), Periodicidad.Diario);
        long semanal = await CrearAsync("Semanal", Hoy.AddDays(-6), Periodicidad.Semanal);
        long mensual = await CrearAsync("Mensual", new DateTime(2026, 10, 31), Periodicidad.Mensual);
        long conFin = await CrearAsync("Con fin", Hoy.AddDays(-6), Periodicidad.Semanal, fin: Hoy.AddDays(-1));
        long completado = await CrearAsync("Hecho", Hoy.AddDays(-3), Periodicidad.Diario, completado: true);
        long unaVez = await CrearAsync("Una vez", Hoy.AddDays(-3));
        long futuro = await CrearAsync("Futuro", Hoy.AddDays(2), Periodicidad.Diario);

        int avanzados = await Services.Recordatorios.AvanzarRecurrentesAsync(Hoy);

        Assert.Equal(3, avanzados);
        Assert.Equal(7, (await Services.Recordatorios.ObtenerListaAsync()).Count);
        Assert.Equal(Hoy, await FechaAsync(diario));
        Assert.Equal(Hoy.AddDays(1), await FechaAsync(semanal));
        Assert.Equal(new DateTime(2026, 12, 31), await FechaAsync(mensual));
        Assert.Equal(Hoy.AddDays(-6), await FechaAsync(conFin));
        Assert.Equal(Hoy.AddDays(-3), await FechaAsync(completado));
        Assert.Equal(Hoy.AddDays(-3), await FechaAsync(unaVez));
        Assert.Equal(Hoy.AddDays(2), await FechaAsync(futuro));
        Assert.Equal(0, await Services.Recordatorios.AvanzarRecurrentesAsync(Hoy));
    }

    [Fact]
    public async Task Agenda_MezclaYOrdenaPartidosYRecordatorios()
    {
        long camiseta = await CrearCamisetaAsync("Azul");
        long cancha = await CrearCanchaAsync("La Bombonera");
        long partido = await CrearPartidoAsync(cancha, camiseta); // 24/10/2026 21:30, victoria
        await CrearAsync("Después", new DateTime(2026, 10, 24), hora: "22:00");
        await CrearAsync("Todo el día", new DateTime(2026, 10, 24));
        await CrearAsync("Mañana", new DateTime(2026, 10, 25), hora: "10:00", completado: true);
        await CrearAsync("Fuera de rango", new DateTime(2026, 10, 26));

        var agenda = await Services.Recordatorios.ObtenerAgendaAsync(new DateTime(2026, 10, 24), new DateTime(2026, 10, 25));

        Assert.Equal(["Todo el día", "La Bombonera · Azul", "Después", "Mañana"], agenda.Select(a => a.Titulo));
        AgendaItem p = agenda[1];
        Assert.Equal((AgendaItem.TipoPartido, partido, "Victoria"), (p.Tipo, p.Id, p.Detalle));
        Assert.True(agenda[0].TodoElDia);
        Assert.Equal(AgendaItem.TipoRecordatorio, agenda[3].Tipo);
        Assert.EndsWith("Completado", agenda[3].Detalle);
    }

    [Fact]
    public async Task Proximos_SoloPendientesDentroDelRango()
    {
        await CrearAsync("Ayer", Hoy.AddDays(-1));
        await CrearAsync("Hoy tarde", Hoy, hora: "20:00");
        await CrearAsync("Hoy", Hoy);
        await CrearAsync("En una semana", Hoy.AddDays(7));
        await CrearAsync("Hecho", Hoy.AddDays(2), completado: true);
        await CrearAsync("Lejos", Hoy.AddDays(8));

        var proximos = await Services.Recordatorios.ObtenerProximosAsync(Hoy.AddHours(15), 7);

        Assert.Equal(["Hoy", "Hoy tarde", "En una semana"], proximos.Select(r => r.Titulo));
    }

    [Fact]
    public async Task Lista_FiltraPorTematicaEstadoYTexto()
    {
        await CrearAsync("Pagar cancha", Hoy, tematica: "Canchas");
        await CrearAsync("Comprar vendas", Hoy, tematica: "Botiquín");
        await CrearAsync("Sin tema", Hoy, tematica: "", completado: true);

        var otras = await Services.Recordatorios.ObtenerListaAsync("Otra");
        var pendientes = await Services.Recordatorios.ObtenerListaAsync(completado: false, buscar: "CANCHA");

        Assert.Equal(["Comprar vendas", "Sin tema"], otras.Select(r => r.Titulo).Order());
        Assert.Equal("Pagar cancha", Assert.Single(pendientes).Titulo);
    }

    private async Task<DateTime> FechaAsync(long id) => (await Services.Recordatorios.ObtenerAsync(id))!.Fecha;
}
