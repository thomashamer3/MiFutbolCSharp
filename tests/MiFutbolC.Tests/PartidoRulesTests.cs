using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Rules;

namespace MiFutbolC.Tests;

public sealed class PartidoRulesTests
{
    [Theory]
    [InlineData(ResultadoPartido.Victoria, 3, 3)]
    [InlineData(ResultadoPartido.Derrota, 3, -3)]
    [InlineData(ResultadoPartido.Empate, 3, 0)]
    [InlineData(ResultadoPartido.NoDefinido, 3, 0)]
    [InlineData(ResultadoPartido.Victoria, -5, 0)]
    public void CalcularDiferenciaGol_AplicaSigno(ResultadoPartido resultado, int absoluta, int esperada)
    {
        Assert.Equal(esperada, PartidoRules.CalcularDiferenciaGol(resultado, absoluta));
    }

    [Theory]
    [InlineData(1, 5, 59, FranjaHoraria.Madrugada)]
    [InlineData(1, 6, 0, FranjaHoraria.Manana)]
    [InlineData(1, 11, 59, FranjaHoraria.Manana)]
    [InlineData(1, 12, 0, FranjaHoraria.Mediodia)]
    [InlineData(1, 14, 59, FranjaHoraria.Mediodia)]
    [InlineData(1, 15, 0, FranjaHoraria.Tarde)]
    [InlineData(1, 18, 59, FranjaHoraria.Tarde)]
    [InlineData(1, 19, 0, FranjaHoraria.Atardecer)]
    [InlineData(1, 20, 59, FranjaHoraria.Atardecer)]
    [InlineData(1, 21, 0, FranjaHoraria.Noche)]
    [InlineData(4, 16, 59, FranjaHoraria.Tarde)]
    [InlineData(4, 17, 0, FranjaHoraria.Atardecer)]
    [InlineData(4, 19, 0, FranjaHoraria.Noche)]
    [InlineData(9, 17, 59, FranjaHoraria.Tarde)]
    [InlineData(9, 18, 0, FranjaHoraria.Atardecer)]
    [InlineData(12, 18, 59, FranjaHoraria.Tarde)]
    [InlineData(12, 19, 0, FranjaHoraria.Atardecer)]
    [InlineData(12, 21, 0, FranjaHoraria.Noche)]
    public void CalcularFranja_RespetaLimitesMensuales(
        int mes, int hora, int minuto, FranjaHoraria esperada)
    {
        var fecha = new DateTime(2026, mes, 1, hora, minuto, 0);
        Assert.Equal(esperada, PartidoRules.CalcularFranja(fecha));
    }

    [Fact]
    public void DiferenciaAbsoluta_DevuelveCeroSiFaltaUnMarcador()
    {
        Assert.Equal(0, PartidoRules.DiferenciaAbsoluta(-1, 3));
        Assert.Equal(0, PartidoRules.DiferenciaAbsoluta(2, -1));
        Assert.Equal(2, PartidoRules.DiferenciaAbsoluta(2, 4));
    }

    [Fact]
    public void CalcularMesAnio_UsaFormatoIso()
    {
        Assert.Equal("2026-10", PartidoRules.CalcularMesAnio(new DateTime(2026, 10, 24, 21, 30, 0)));
    }

    [Fact]
    public void TextoOConValorPorDefecto_ReemplazaVacios()
    {
        Assert.Equal("(sin registro)", PartidoRules.TextoOConValorPorDefecto("   ", "(sin registro)"));
        Assert.Equal("texto", PartidoRules.TextoOConValorPorDefecto(" texto ", "(sin registro)"));
    }
}