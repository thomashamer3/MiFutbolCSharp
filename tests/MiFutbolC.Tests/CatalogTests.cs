using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Tests;

public sealed class CatalogTests
{
    [Fact]
    public void TipoCancha_CodificaSimpleYCombinaciones()
    {
        Assert.Equal(5, CanchaCatalogs.CodificarTipo([5]));
        Assert.Equal(7, CanchaCatalogs.CodificarTipo([7]));
        Assert.Equal(99, CanchaCatalogs.CodificarTipo([99]));
        Assert.Equal(1003, CanchaCatalogs.CodificarTipo([7, 5]));
        Assert.Equal(1017, CanchaCatalogs.CodificarTipo([5, 99]));
    }

    [Fact]
    public void TipoCancha_DecodificaCombinacionesLegadas()
    {
        Assert.Equal([5, 7], CanchaCatalogs.DecodificarTipo(1003));
        Assert.Equal([5, 7, 8, 11, 99], CanchaCatalogs.DecodificarTipo(1031));
        Assert.Equal("Fútbol 5 + Fútbol 7", CanchaCatalogs.DescribirTipo(1003));
        Assert.Equal("No especificado", CanchaCatalogs.DescribirTipo(0));
    }

    [Fact]
    public void Superficie_CodificaSimpleYCombinaciones()
    {
        Assert.Equal(2, CanchaCatalogs.CodificarSuperficie([2]));
        Assert.Equal(2003, CanchaCatalogs.CodificarSuperficie([2, 1]));
        Assert.Equal(2015, CanchaCatalogs.CodificarSuperficie([1, 2, 3, 4]));
        Assert.Equal(0, CanchaCatalogs.CodificarSuperficie([]));
    }

    [Fact]
    public void Superficie_DecodificaCombinacionesLegadas()
    {
        Assert.Equal([1, 2], CanchaCatalogs.DecodificarSuperficie(2003));
        Assert.Equal("Natural + Sintético", CanchaCatalogs.DescribirSuperficie(2003));
        Assert.Equal("No sé", CanchaCatalogs.DescribirSuperficie(0));
    }

    [Theory]
    [InlineData("ACTIVA", EstadoLesion.Activa)]
    [InlineData("1", EstadoLesion.Activa)]
    [InlineData("EN TRATAMIENTO", EstadoLesion.EnTratamiento)]
    [InlineData("2", EstadoLesion.EnTratamiento)]
    [InlineData("Mejorando", EstadoLesion.Mejorando)]
    [InlineData("RECUPERADO", EstadoLesion.Recuperado)]
    [InlineData("5", EstadoLesion.Recaida)]
    [InlineData("otro", EstadoLesion.Activa)]
    public void EstadoLesion_ConvierteValoresLegados(string valor, EstadoLesion esperado)
    {
        Assert.Equal(esperado, EstadoLesionDb.FromDb(valor));
    }

    [Fact]
    public void EstadoLesion_GuardaTexto()
    {
        Assert.Equal("EN TRATAMIENTO", EstadoLesionDb.ToDb(EstadoLesion.EnTratamiento));
    }
}