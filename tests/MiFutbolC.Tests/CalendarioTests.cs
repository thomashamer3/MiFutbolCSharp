using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Calendario;

namespace MiFutbolC.Tests;

public sealed class CalendarioTests
{
    [Theory]
    [InlineData(2026, 6, 2026, 6, 1)]    // junio 2026 empieza en lunes
    [InlineData(2026, 11, 2026, 10, 26)] // noviembre 2026 empieza en domingo
    [InlineData(2026, 12, 2026, 11, 30)] // diciembre 2026 empieza en martes
    [InlineData(2024, 2, 2024, 1, 29)]   // febrero bisiesto empieza en jueves
    public void PrimerDiaVisible_EsElLunesDeLaPrimeraSemana(int anio, int mes, int ea, int em, int ed)
    {
        DateTime primero = CalendarioModelo.PrimerDiaVisible(new DateTime(anio, mes, 15));
        Assert.Equal(new DateTime(ea, em, ed), primero);
        Assert.Equal(DayOfWeek.Monday, primero.DayOfWeek);
    }

    [Theory]
    [InlineData(2024, 2, 29)]
    [InlineData(2026, 2, 28)]
    [InlineData(2026, 11, 30)]
    [InlineData(2026, 6, 30)]
    public void Dias_SonSeisSemanasConsecutivasQueCubrenElMes(int anio, int mes, int diasDelMes)
    {
        DateTime[] dias = CalendarioModelo.Dias(new DateTime(anio, mes, 1));

        Assert.Equal(42, dias.Length);
        Assert.Equal(DayOfWeek.Monday, dias[0].DayOfWeek);
        Assert.Equal(DayOfWeek.Sunday, dias[^1].DayOfWeek);
        Assert.All(dias.Zip(dias.Skip(1)), par => Assert.Equal(par.First.AddDays(1), par.Second));
        Assert.Equal(diasDelMes, dias.Count(d => d.Year == anio && d.Month == mes));
        Assert.Contains(new DateTime(anio, mes, diasDelMes), dias);
    }

    [Fact]
    public void AgruparPorDia_IgnoraLaHora()
    {
        var partidos = new[]
        {
            Partido(new DateTime(2026, 12, 1, 9, 0, 0), 2, ResultadoPartido.Victoria),
            Partido(new DateTime(2026, 12, 1, 21, 30, 0), 0, ResultadoPartido.Derrota),
            Partido(new DateTime(2026, 12, 2, 0, 0, 0), 1, ResultadoPartido.Empate)
        };

        var grupos = CalendarioModelo.AgruparPorDia(partidos, p => p.FechaHora);

        Assert.Equal(2, grupos.Count);
        Assert.Equal(2, grupos[new DateTime(2026, 12, 1)].Count);
        Assert.Single(grupos[new DateTime(2026, 12, 2)]);
    }

    [Fact]
    public void Resumir_SoloCuentaElMesPedido()
    {
        var partidos = new[]
        {
            Partido(new DateTime(2026, 11, 30, 20, 0, 0), 5, ResultadoPartido.Victoria),
            Partido(new DateTime(2026, 12, 1, 20, 0, 0), 2, ResultadoPartido.Victoria, asistencias: 1),
            Partido(new DateTime(2026, 12, 5, 20, 0, 0), 1, ResultadoPartido.Empate, asistencias: 2),
            Partido(new DateTime(2026, 12, 9, 20, 0, 0), 0, ResultadoPartido.Derrota),
            Partido(new DateTime(2026, 12, 10, 20, 0, 0), 0, ResultadoPartido.NoDefinido)
        };

        var resumen = CalendarioModelo.Resumir(partidos, new DateTime(2026, 12, 1));

        Assert.Equal(new ResumenMes(4, 3, 3, 1, 1, 1), resumen);
    }

    [Fact]
    public void Textos_EnEspanolConMayusculaInicial()
    {
        Assert.Equal("Diciembre 2026", CalendarioModelo.TituloMes(new DateTime(2026, 12, 1)));
        Assert.Equal("Martes 1 de diciembre de 2026", CalendarioModelo.TituloDia(new DateTime(2026, 12, 1)));
    }

    [Fact]
    public void DescribirDia_ResumePartidosYLesiones()
    {
        var dia = new DateTime(2026, 12, 1);
        var partidos = new[] { Partido(dia.AddHours(20), 1, ResultadoPartido.Victoria) };
        var lesiones = new[] { new LesionListItem { Fecha = dia, Tipo = "Esguince" } };

        Assert.Equal("Martes 1 de diciembre de 2026: 1 partido (Victoria, 1 gol), 1 lesión",
            CalendarioModelo.DescribirDia(dia, partidos, lesiones));
        Assert.EndsWith("sin actividad", CalendarioModelo.DescribirDia(dia, [], []));
    }

    [Fact]
    public void CalendarioMes_DibujaYCambiaDeMes()
    {
        using var calendario = new CalendarioMes { Size = new Size(700, 500) };
        int cambiosDeMes = 0;
        calendario.MesCambiado += (_, _) => cambiosDeMes++;
        var dia = new DateTime(2026, 12, 1);
        calendario.Seleccionar(dia);
        calendario.EstablecerDatos(
            Enumerable.Range(0, 6).Select(i => Partido(dia.AddHours(i), i, (ResultadoPartido)(i % 4))),
            [new LesionListItem { Fecha = dia }, new LesionListItem { Fecha = dia }]);

        using var imagen = new Bitmap(700, 500);
        calendario.DrawToBitmap(imagen, new Rectangle(0, 0, 700, 500));
        calendario.Seleccionar(dia.AddDays(-1));

        Assert.Equal(new DateTime(2026, 11, 1), calendario.Mes);
        Assert.True(cambiosDeMes >= 1);
        Assert.Contains("sin actividad", calendario.AccessibleDescription);
    }

    private static PartidoListItem Partido(DateTime fecha, int goles, ResultadoPartido resultado, int asistencias = 0)
        => new() { FechaHora = fecha, Goles = goles, Resultado = resultado, Asistencias = asistencias };
}
