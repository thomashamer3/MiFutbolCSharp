using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

public sealed class FinanzasTests : DatabaseTestBase
{
    private static readonly DateTime Hoy = new(2026, 10, 30);

    private static MovimientoFinanciero M(
        DateTime fecha, TipoMovimiento tipo, CategoriaFinanciera categoria, long monto,
        string descripcion = "Movimiento", string item = "") => new()
        {
            Fecha = fecha,
            Tipo = tipo,
            Categoria = categoria,
            Monto = monto,
            Descripcion = descripcion,
            Item = item
        };

    private async Task CrearPartidoConPrecioAsync(DateTime fecha, int precioCentavos)
    {
        long cancha = await CrearCanchaAsync($"Cancha {Guid.NewGuid():N}");
        long camiseta = await CrearCamisetaAsync($"Camiseta {Guid.NewGuid():N}");
        await CrearPartidoAsync(cancha, camiseta, ajustar: p =>
        {
            p.FechaHora = fecha;
            p.Precio = precioCentavos;
        });
    }

    [Fact]
    public async Task Guardar_ValidaDescripcionMontoYCategoria()
    {
        var finanzas = Services.Finanzas;
        await Assert.ThrowsAsync<ValidationException>(() => finanzas.GuardarAsync(
            M(Hoy, TipoMovimiento.Gasto, CategoriaFinanciera.Otros, 100, descripcion: "   "), esNuevo: true));
        await Assert.ThrowsAsync<ValidationException>(() => finanzas.GuardarAsync(
            M(Hoy, TipoMovimiento.Gasto, CategoriaFinanciera.Otros, -1), esNuevo: true));
        await Assert.ThrowsAsync<ValidationException>(() => finanzas.GuardarAsync(
            M(Hoy, TipoMovimiento.Gasto, (CategoriaFinanciera)8, 100), esNuevo: true));
        await Assert.ThrowsAsync<ValidationException>(() => finanzas.GuardarAsync(
            M(Hoy, (TipoMovimiento)2, CategoriaFinanciera.Otros, 100), esNuevo: true));

        long id = await finanzas.GuardarAsync(
            M(Hoy, TipoMovimiento.Gasto, CategoriaFinanciera.Equipamiento, 0, "  Botines  ", " Nike "), esNuevo: true);
        var guardado = await finanzas.ObtenerAsync(id);
        Assert.NotNull(guardado);
        Assert.Equal("Botines", guardado.Descripcion);
        Assert.Equal("Nike", guardado.Item);
        Assert.Equal(0, guardado.Monto);
        Assert.Equal(Hoy, guardado.Fecha);

        guardado.Monto = 1_234_56;
        await finanzas.GuardarAsync(guardado, esNuevo: false);
        Assert.Equal(1_234_56, (await finanzas.ObtenerAsync(id))!.Monto);

        await finanzas.EliminarAsync(id);
        Assert.Null(await finanzas.ObtenerAsync(id));
    }

    [Theory]
    [InlineData("desc", "descripción")]
    [InlineData("item", "ítem")]
    [InlineData("monto", "monto")]
    [InlineData("fechaBaja", "fecha")]
    [InlineData("fechaAlta", "fecha")]
    public async Task Guardar_RechazaTextosMontoYFechasFueraDeRango(string caso, string campo)
    {
        var m = M(Hoy, TipoMovimiento.Gasto, CategoriaFinanciera.Otros, 100);
        switch (caso)
        {
            case "desc": m.Descripcion = new string('a', 201); break;
            case "item": m.Item = new string('a', 101); break;
            case "monto": m.Monto = 1_000_000_000_001; break;
            case "fechaBaja": m.Fecha = new DateTime(1899, 12, 31); break;
            default: m.Fecha = new DateTime(2101, 1, 1); break;
        }
        var ex = await Assert.ThrowsAsync<ValidationException>(() => Services.Finanzas.GuardarAsync(m, esNuevo: true));
        Assert.Contains(campo, ex.Message);

        long id = await Services.Finanzas.GuardarAsync(
            M(Hoy, TipoMovimiento.Gasto, CategoriaFinanciera.Otros, 1_000_000_000_000), esNuevo: true);
        Assert.Equal(1_000_000_000_000, (await Services.Finanzas.ObtenerAsync(id))!.Monto);
    }

    [Fact]
    public async Task Guardar_ActualizarUnMovimientoBorradoFalla()
    {
        long id = await Services.Finanzas.GuardarAsync(M(Hoy, TipoMovimiento.Gasto, CategoriaFinanciera.Otros, 100), esNuevo: true);
        var m = (await Services.Finanzas.ObtenerAsync(id))!;
        await Services.Finanzas.EliminarAsync(id);
        var ex = await Assert.ThrowsAsync<ValidationException>(() => Services.Finanzas.GuardarAsync(m, esNuevo: false));
        Assert.Contains("movimiento", ex.Message);
    }

    [Theory]
    [InlineData("2026-10", -1, 0, "presupuesto")]
    [InlineData("2026-10", 0, -1, "presupuesto")]
    [InlineData("2026-10", 1_000_000_000_001, 0, "presupuesto")]
    [InlineData("2026-10", 0, 1_000_000_000_001, "límite")]
    [InlineData("1899-12", 0, 0, "mes")]
    [InlineData("2101-01", 0, 0, "mes")]
    public async Task Presupuesto_RechazaMontosYMesFueraDeRango(string mes, long total, long limite, string campo)
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() => Services.Finanzas.GuardarPresupuestoAsync(
            new PresupuestoMensual { MesAnio = mes, PresupuestoTotal = total, LimiteGasto = limite }));
        Assert.Contains(campo, ex.Message);

        await Services.Finanzas.GuardarPresupuestoAsync(new PresupuestoMensual
        { MesAnio = "2026-10", PresupuestoTotal = 1_000_000_000_000, LimiteGasto = 1_000_000_000_000 });
        Assert.Equal(1_000_000_000_000, (await Services.Finanzas.ObtenerPresupuestoAsync("2026-10"))!.LimiteGasto);
    }

    [Fact]
    public async Task Resumen_SumaMovimientosYCanchasDerivadasDeLosPartidos()
    {
        var finanzas = Services.Finanzas;
        await finanzas.GuardarAsync(M(new DateTime(2026, 10, 5), TipoMovimiento.Ingreso, CategoriaFinanciera.Cuotas, 50_000_00), true);
        await finanzas.GuardarAsync(M(new DateTime(2026, 10, 6), TipoMovimiento.Gasto, CategoriaFinanciera.Equipamiento, 30_000_00, item: "Botines"), true);
        await finanzas.GuardarAsync(M(new DateTime(2026, 9, 6), TipoMovimiento.Gasto, CategoriaFinanciera.Equipamiento, 5_000_00, item: "botines"), true);
        await finanzas.GuardarAsync(M(new DateTime(2026, 9, 7), TipoMovimiento.Gasto, CategoriaFinanciera.Equipamiento, 8_000_00, item: "Canilleras"), true);
        await finanzas.GuardarAsync(M(new DateTime(2025, 1, 7), TipoMovimiento.Gasto, CategoriaFinanciera.Transporte, 1_000_00), true);
        await CrearPartidoConPrecioAsync(new DateTime(2026, 10, 10, 20, 0, 0), 4_000_00);
        await CrearPartidoConPrecioAsync(new DateTime(2026, 10, 17, 20, 0, 0), 6_000_00);
        await CrearPartidoConPrecioAsync(new DateTime(2026, 8, 17, 20, 0, 0), 0);

        var datos = await finanzas.ObtenerDatosAsync();
        Assert.Equal(10_000_00, datos.CanchasPorMes["2026-10"]);
        Assert.False(datos.CanchasPorMes.ContainsKey("2026-08"));

        var r = FinanzasService.CalcularResumen(datos, Hoy);

        Assert.Equal(5, r.Cantidad);
        Assert.Equal(50_000_00, r.Ingresos);
        Assert.Equal(54_000_00, r.Gastos);
        Assert.Equal(-4_000_00, r.Balance);
        Assert.Equal(50_000_00, r.IngresosMes);
        Assert.Equal(40_000_00, r.GastosMes);
        Assert.Equal(10_000_00, r.BalanceMes);

        Assert.Equal("Equipamiento", r.GastosPorCategoria[0].Nombre);
        var canchas = Assert.Single(r.GastosPorCategoria, c => c.Derivado);
        Assert.Equal(FinanzasService.NombreCanchasDerivadas, canchas.Nombre);
        Assert.Equal(10_000_00, canchas.Monto);
        Assert.Equal(100.0, r.GastosPorCategoria.Sum(c => c.Porcentaje), 6);
        Assert.Equal("Cuotas", Assert.Single(r.IngresosPorCategoria).Nombre);

        Assert.Equal(2, r.TopItemsEquipamiento.Count);
        Assert.Equal(35_000_00, r.TopItemsEquipamiento[0].Monto);
        Assert.Equal(2, r.TopItemsEquipamiento[0].Cantidad);

        Assert.Equal(30_000_00, r.TopGastos[0].Monto);
        Assert.Equal(4, r.TopGastos.Count);
        Assert.Equal(44_000_00 / 4, r.PromedioPorGasto);

        Assert.Equal(FinanzasService.MesesHistorial, r.PorMes.Count);
        Assert.Equal("2025-11", r.PorMes[0].Mes);
        Assert.Equal("2026-10", r.PorMes[^1].Mes);
        Assert.Equal(40_000_00, r.PorMes[^1].Gastos);
        Assert.Equal(13_000_00, r.PorMes[^2].Gastos);
        Assert.Equal(10_000_00, r.PorMes[^1].Balance);
        Assert.DoesNotContain(r.PorMes, m => m.Mes == "2025-01");
    }

    [Fact]
    public void Listar_AgregaFilaDerivadaSoloSiLosFiltrosLaIncluyen()
    {
        var datos = new DatosFinanzas(
            [
                M(new DateTime(2026, 10, 5), TipoMovimiento.Ingreso, CategoriaFinanciera.Cuotas, 100),
                M(new DateTime(2026, 9, 5), TipoMovimiento.Gasto, CategoriaFinanciera.Canchas, 200)
            ],
            new Dictionary<string, long> { ["2026-10"] = 300 });

        Assert.Equal(3, FinanzasService.Listar(datos, null, null, null).Count);
        Assert.Single(FinanzasService.Listar(datos, TipoMovimiento.Ingreso, null, null));
        Assert.DoesNotContain(FinanzasService.Listar(datos, null, CategoriaFinanciera.Cuotas, null), f => f.Derivado);

        var canchas = FinanzasService.Listar(datos, TipoMovimiento.Gasto, CategoriaFinanciera.Canchas, null);
        Assert.Equal(2, canchas.Count);
        Assert.True(canchas[0].Derivado);
        Assert.Equal(3.00m, canchas[0].Monto);

        var octubre = FinanzasService.Listar(datos, null, null, "2026-10");
        Assert.Equal(2, octubre.Count);
    }

    [Theory]
    [InlineData(0, NivelAlertaPresupuesto.Ok)]
    [InlineData(7_500, NivelAlertaPresupuesto.Ok)]
    [InlineData(7_501, NivelAlertaPresupuesto.Aviso)]
    [InlineData(9_000, NivelAlertaPresupuesto.Aviso)]
    [InlineData(9_001, NivelAlertaPresupuesto.Cerca)]
    [InlineData(10_000, NivelAlertaPresupuesto.Cerca)]
    [InlineData(10_001, NivelAlertaPresupuesto.Excedido)]
    public void EvaluarPresupuesto_UmbralesDe75_90Y100(long gastos, NivelAlertaPresupuesto esperado)
    {
        var estado = FinanzasService.EvaluarPresupuesto(gastos, 10_000);

        Assert.Equal(esperado, estado.Nivel);
        Assert.Equal(gastos / 100.0, estado.PorcentajeUso, 6);
        Assert.False(string.IsNullOrWhiteSpace(estado.Mensaje));
    }

    [Fact]
    public void EvaluarPresupuesto_ExcesoYSinLimite()
    {
        var exceso = FinanzasService.EvaluarPresupuesto(12_500, 10_000);
        Assert.Equal(25.0, exceso.PorcentajeExceso, 6);
        Assert.Contains("25,0", exceso.Mensaje.Replace('.', ','));

        Assert.Equal(NivelAlertaPresupuesto.SinLimite, FinanzasService.EvaluarPresupuesto(5_000, 0).Nivel);
    }

    [Fact]
    public async Task Presupuesto_UnicoPorMes_ActualizaEnLugarDeDuplicar()
    {
        var finanzas = Services.Finanzas;
        await finanzas.GuardarPresupuestoAsync(new PresupuestoMensual
        {
            MesAnio = "2026-10",
            PresupuestoTotal = 100_000_00,
            LimiteGasto = 80_000_00,
            Alertas = true
        });
        await finanzas.GuardarPresupuestoAsync(new PresupuestoMensual
        {
            MesAnio = "2026-10",
            PresupuestoTotal = 120_000_00,
            LimiteGasto = 90_000_00,
            Alertas = false
        });

        var p = await finanzas.ObtenerPresupuestoAsync("2026-10");
        Assert.NotNull(p);
        Assert.Equal(120_000_00, p.PresupuestoTotal);
        Assert.Equal(90_000_00, p.LimiteGasto);
        Assert.False(p.Alertas);
        Assert.Null(await finanzas.ObtenerPresupuestoAsync("2026-11"));

        await using var cn = await Database.OpenAsync();
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM presupuesto_mensual;";
        Assert.Equal(1L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));

        await Assert.ThrowsAsync<ValidationException>(() => finanzas.GuardarPresupuestoAsync(
            new PresupuestoMensual { MesAnio = "10/2026", LimiteGasto = 1 }));
        await Assert.ThrowsAsync<ValidationException>(() => finanzas.GuardarPresupuestoAsync(
            new PresupuestoMensual { MesAnio = "2026-12", LimiteGasto = -1 }));
    }

    [Fact]
    public async Task Presupuesto_GastosDelMesIncluyenCanchasDerivadas()
    {
        await Services.Finanzas.GuardarAsync(
            M(new DateTime(2026, 10, 2), TipoMovimiento.Gasto, CategoriaFinanciera.Arbitraje, 5_000_00), true);
        await CrearPartidoConPrecioAsync(new DateTime(2026, 10, 3, 19, 0, 0), 5_000_00);

        var datos = await Services.Finanzas.ObtenerDatosAsync();
        long gastos = FinanzasService.GastosDelMes(datos, "2026-10");

        Assert.Equal(10_000_00, gastos);
        Assert.Equal(NivelAlertaPresupuesto.Excedido, FinanzasService.EvaluarPresupuesto(gastos, 9_000_00).Nivel);
    }
}