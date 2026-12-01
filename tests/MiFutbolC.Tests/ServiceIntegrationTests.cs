using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Tests;

public sealed class ServiceIntegrationTests : DatabaseTestBase
{
    [Fact]
    public async Task Partido_CalculaFranjaDiferenciaYMes()
    {
        long canchaId = await CrearCanchaAsync();
        long camisetaId = await CrearCamisetaAsync();
        long botinId = await CrearBotinAsync();

        long partidoId = await CrearPartidoAsync(canchaId, camisetaId, botinId);
        Partido partido = await Services.Partidos.ObtenerAsync(partidoId) ?? throw new Exception("Partido no encontrado.");

        Assert.Equal(FranjaHoraria.Noche, partido.Dia);
        Assert.Equal(2, partido.DiferenciaGol);
        Assert.Equal(1, await Services.Partidos.ContarDelMesAsync(new DateTime(2026, 10, 1)));

        var lista = await Services.Partidos.ObtenerListaAsync(new PartidoFiltro
        {
            Tipo = TipoPartido.Amistoso,
            Resultado = ResultadoPartido.Victoria,
            CanchaId = canchaId,
            CamisetaId = camisetaId,
            Clima = Clima.Despejado,
            Desde = new DateTime(2026, 10, 1),
            Hasta = new DateTime(2026, 10, 31)
        });
        Assert.Single(lista);
        Assert.Equal("Rival", lista[0].Rival);
        Assert.Equal(camisetaId, lista[0].CamisetaId);
        Assert.Equal(canchaId, lista[0].CanchaId);
        Assert.Equal(8, lista[0].EstadoAnimo);
    }

    [Fact]
    public async Task Entrenamiento_LimpiaRivalResultadoYMarcador()
    {
        long canchaId = await CrearCanchaAsync();
        long camisetaId = await CrearCamisetaAsync();

        long partidoId = await CrearPartidoAsync(canchaId, camisetaId, ajustar: p =>
        {
            p.TipoPartido = TipoPartido.Entrenamiento;
            p.Resultado = ResultadoPartido.Victoria;
            p.RivalNombre = "No debería quedar";
            p.GolesEquipo = 4;
            p.GolesRival = 2;
            p.Goles = 1;
        });

        Partido partido = await Services.Partidos.ObtenerAsync(partidoId) ?? throw new Exception("Partido no encontrado.");
        Assert.Equal(ResultadoPartido.NoDefinido, partido.Resultado);
        Assert.Equal("", partido.RivalNombre);
        Assert.Equal(-1, partido.GolesEquipo);
        Assert.Equal(-1, partido.GolesRival);
        Assert.Equal(0, partido.DiferenciaGol);
        Assert.Equal(FranjaHoraria.Noche, partido.Dia);
    }

    [Fact]
    public async Task Partido_ValidaPrerrequisitosRangosYTorneo()
    {
        var inicial = await Services.Partidos.VerificarPrerrequisitosAsync();
        Assert.Equal(0, inicial.CanchasActivas);
        Assert.Equal(0, inicial.CamisetasActivas);
        Assert.False(inicial.PuedeCrear);

        long canchaId = await CrearCanchaAsync();
        long camisetaId = await CrearCamisetaAsync();
        var listo = await Services.Partidos.VerificarPrerrequisitosAsync();
        Assert.True(listo.PuedeCrear);

        await Assert.ThrowsAsync<ValidationException>(() => CrearPartidoAsync(canchaId, camisetaId, ajustar: p =>
        {
            p.Intensidad = 11;
        }));

        await Assert.ThrowsAsync<ValidationException>(() => CrearPartidoAsync(canchaId, camisetaId, ajustar: p =>
        {
            p.TipoPartido = TipoPartido.Torneo;
            p.RivalNombre = "";
            p.GolesEquipo = 0;
            p.GolesRival = 0;
        }));

        long canchaInactiva = await CrearCanchaAsync("Inactiva", activa: false);
        await Assert.ThrowsAsync<ValidationException>(() => CrearPartidoAsync(canchaInactiva, camisetaId));
    }

    [Fact]
    public async Task Camiseta_ReasignaY_EliminaEnCascada()
    {
        long origen = await CrearCamisetaAsync("Origen");
        long destino = await CrearCamisetaAsync("Destino");
        long canchaId = await CrearCanchaAsync();
        long partidoId = await CrearPartidoAsync(canchaId, origen);
        long lesionId = await CrearLesionAsync(origen, partidoId);

        await Services.Camisetas.ReasignarYEliminarAsync(origen, destino);

        Assert.Null(await Services.Camisetas.ObtenerAsync(origen));
        Assert.Equal(destino, (await Services.Partidos.ObtenerAsync(partidoId))!.CamisetaId);
        Assert.Equal(destino, (await Services.Lesiones.ObtenerAsync(lesionId))!.CamisetaId);

        long tercera = await CrearCamisetaAsync("Cascada");
        long partidoCascada = await CrearPartidoAsync(canchaId, tercera);
        long lesionCascada = await CrearLesionAsync(tercera, partidoCascada);

        await Services.Camisetas.EliminarConPartidosAsync(tercera);

        Assert.Null(await Services.Camisetas.ObtenerAsync(tercera));
        Assert.Null(await Services.Partidos.ObtenerAsync(partidoCascada));
        Assert.Null(await Services.Lesiones.ObtenerAsync(lesionCascada));
    }

    [Fact]
    public async Task Camiseta_RetirarConservaHistorial()
    {
        long camisetaId = await CrearCamisetaAsync();
        long canchaId = await CrearCanchaAsync();
        long partidoId = await CrearPartidoAsync(canchaId, camisetaId);

        await Services.Camisetas.CambiarActivaAsync(camisetaId, false);

        Assert.False((await Services.Camisetas.ObtenerAsync(camisetaId))!.Activa);
        Assert.NotNull(await Services.Partidos.ObtenerAsync(partidoId));
    }

    [Fact]
    public async Task Cancha_CascadaDesvinculaLesion()
    {
        long canchaId = await CrearCanchaAsync();
        long camisetaId = await CrearCamisetaAsync();
        long partidoId = await CrearPartidoAsync(canchaId, camisetaId);
        long lesionId = await CrearLesionAsync(camisetaId, partidoId);

        await Services.Canchas.EliminarConPartidosAsync(canchaId);

        Assert.Null(await Services.Canchas.ObtenerAsync(canchaId));
        Assert.Null(await Services.Partidos.ObtenerAsync(partidoId));
        Lesion? lesion = await Services.Lesiones.ObtenerAsync(lesionId);
        Assert.NotNull(lesion);
        Assert.Null(lesion!.PartidoId);
    }

    [Fact]
    public async Task Botin_PredeterminadoYBorradoBloqueado()
    {
        long botinId = await CrearBotinAsync();
        await Services.Botines.EstablecerPredeterminadoAsync(botinId);
        Assert.Equal(botinId, await Services.Botines.ObtenerPredeterminadoAsync());

        long canchaId = await CrearCanchaAsync();
        long camisetaId = await CrearCamisetaAsync();
        long partidoId = await CrearPartidoAsync(canchaId, camisetaId, botinId);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => Services.Botines.EliminarAsync(botinId));
        Assert.Contains("1 partido", ex.Message);

        await Services.Partidos.EliminarAsync(partidoId);
        await Services.Botines.EliminarAsync(botinId);
        Assert.Null(await Services.Botines.ObtenerPredeterminadoAsync());
        Assert.Null(await Services.Botines.ObtenerAsync(botinId));
    }

    [Fact]
    public async Task Lesion_CrudYValidaciones()
    {
        long canchaId = await CrearCanchaAsync();
        long camisetaId = await CrearCamisetaAsync();
        long partidoId = await CrearPartidoAsync(canchaId, camisetaId);
        long lesionId = await CrearLesionAsync(camisetaId, partidoId);

        var lista = await Services.Lesiones.ObtenerListaAsync(EstadoLesion.Activa, "Esguince");
        Assert.Single(lista);
        Assert.Equal("Esguince", lista[0].Tipo);
        Assert.Contains("Rival", lista[0].Partido);
        Assert.Equal("Cancha", lista[0].Cancha);

        Lesion lesion = (await Services.Lesiones.ObtenerAsync(lesionId))!;
        lesion.Estado = EstadoLesion.Recuperado;
        await Services.Lesiones.GuardarAsync(lesion, esNueva: false);
        Assert.Equal(EstadoLesion.Recuperado, (await Services.Lesiones.ObtenerAsync(lesionId))!.Estado);

        await Assert.ThrowsAsync<ValidationException>(() => Services.Lesiones.GuardarAsync(new Lesion
        {
            Tipo = "",
            Descripcion = "x",
            CamisetaId = camisetaId,
            Fecha = DateTime.Now
        }, esNueva: true));

        await Assert.ThrowsAsync<ValidationException>(() => Services.Lesiones.GuardarAsync(new Lesion
        {
            Tipo = "Golpe",
            Descripcion = "x",
            CamisetaId = 9999,
            Fecha = DateTime.Now
        }, esNueva: true));

        await Services.Lesiones.EliminarAsync(lesionId);
        Assert.Null(await Services.Lesiones.ObtenerAsync(lesionId));
    }

    [Fact]
    public async Task Partidos_OrdenaPorFechaSegunFiltro()
    {
        long canchaId = await CrearCanchaAsync();
        long camisetaId = await CrearCamisetaAsync();
        long antiguo = await CrearPartidoAsync(canchaId, camisetaId, ajustar: p =>
            p.FechaHora = new DateTime(2026, 9, 1, 20, 0, 0));
        long reciente = await CrearPartidoAsync(canchaId, camisetaId, ajustar: p =>
            p.FechaHora = new DateTime(2026, 10, 1, 20, 0, 0));

        var ascendente = await Services.Partidos.ObtenerListaAsync(new PartidoFiltro { OrdenAscendente = true });
        Assert.Equal(antiguo, ascendente[0].Id);

        var descendente = await Services.Partidos.ObtenerListaAsync(new PartidoFiltro { OrdenAscendente = false });
        Assert.Equal(reciente, descendente[0].Id);
    }

    [Fact]
    public async Task Partidos_LosIdsNoSeRenumeran()
    {
        long canchaId = await CrearCanchaAsync();
        long camisetaId = await CrearCamisetaAsync();
        long primero = await CrearPartidoAsync(canchaId, camisetaId);
        long segundo = await CrearPartidoAsync(canchaId, camisetaId);

        await Services.Partidos.EliminarAsync(primero);
        long tercero = await CrearPartidoAsync(canchaId, camisetaId);

        Assert.True(tercero > segundo);
        Assert.NotNull(await Services.Partidos.ObtenerAsync(segundo));
        Assert.NotNull(await Services.Partidos.ObtenerAsync(tercero));
    }

    [Fact]
    public async Task Catalogos_ValidanCamposObligatorios()
    {
        await Assert.ThrowsAsync<ValidationException>(() => Services.Camisetas.GuardarAsync(
            new Camiseta { Nombre = "" }, esNueva: true, modoAvanzado: false));

        await Assert.ThrowsAsync<ValidationException>(() => Services.Camisetas.GuardarAsync(
            new Camiseta { Nombre = "Simple", CostoCentavos = -1 },
            esNueva: true,
            modoAvanzado: false));

        await Assert.ThrowsAsync<ValidationException>(() => Services.Camisetas.GuardarAsync(
            new Camiseta { Nombre = "Avanzada" }, esNueva: true, modoAvanzado: true));

        long canchaId = await Services.Canchas.GuardarAsync(new Cancha
        {
            Nombre = "Completa",
            Direccion = "Calle 1",
            Localidad = "Centro",
            Telefono = "1234",
            TipoCancha = CanchaCatalogs.CodificarTipo([5]),
            Superficie = CanchaCatalogs.CodificarSuperficie([2]),
            TechadaEstado = 1,
            HorarioAperturaMin = 8 * 60,
            HorarioCierreMin = 22 * 60,
            CantidadCanchas = 2
        }, esNueva: true, modoCompleto: true);
        Assert.True(canchaId > 0);

        await Assert.ThrowsAsync<ValidationException>(() => Services.Canchas.GuardarAsync(new Cancha
        {
            Nombre = "Teléfono inválido",
            Direccion = "Calle",
            Localidad = "Centro",
            Telefono = "abc",
            TipoCancha = 5,
            HorarioAperturaMin = 8 * 60,
            HorarioCierreMin = 22 * 60
        }, esNueva: true, modoCompleto: true));

        await Assert.ThrowsAsync<ValidationException>(() => Services.Canchas.GuardarAsync(new Cancha
        {
            Nombre = "Horario inválido",
            Direccion = "Calle",
            Localidad = "Centro",
            Telefono = "123",
            TipoCancha = 5,
            HorarioAperturaMin = 20 * 60,
            HorarioCierreMin = 8 * 60
        }, esNueva: true, modoCompleto: true));

        await Assert.ThrowsAsync<ValidationException>(() =>
            Services.Botines.GuardarAsync(new Botin { Nombre = " " }, esNuevo: true));
    }
}