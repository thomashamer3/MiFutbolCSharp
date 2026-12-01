using MiFutbolC.Forms.Shared;
using static MiFutbolC.Forms.Shared.AtajoNumerico;

namespace MiFutbolC.Tests;

public sealed class AtajoNumericoTests
{
    private static AtajoNumerico Nuevo() => new([1, 2, 3, 4, 6, 7, 8, 9, 10, 16, 18, 21, 24]);

    [Fact]
    public void CodigoSinContinuaciones_AbreAlInstante()
    {
        var atajo = Nuevo();
        Assert.Equal(Accion.Abrir, atajo.Teclear(9, out int codigo));
        Assert.Equal(9, codigo);
    }

    [Fact]
    public void DosCifras_EsperaYDespuesAbre()
    {
        var atajo = Nuevo();
        Assert.Equal(Accion.Esperar, atajo.Teclear(1, out _));
        Assert.Equal("1", atajo.Buffer);
        Assert.Equal(Accion.Abrir, atajo.Teclear(8, out int codigo));
        Assert.Equal(18, codigo);
        Assert.Equal("", atajo.Buffer);
    }

    [Fact]
    public void PrefijoConfirmado_AbreElCodigoCorto()
    {
        var atajo = Nuevo();
        atajo.Teclear(2, out _);
        Assert.Equal(Accion.Abrir, atajo.Confirmar(out int codigo));
        Assert.Equal(2, codigo);
    }

    [Fact]
    public void DigitoQueNoContinua_EmpiezaOtroCodigo()
    {
        var atajo = Nuevo();
        atajo.Teclear(1, out _);
        Assert.Equal(Accion.Abrir, atajo.Teclear(7, out int codigo));
        Assert.Equal(7, codigo);
    }

    [Fact]
    public void DigitoSinCodigos_EsInvalido()
    {
        var atajo = Nuevo();
        Assert.Equal(Accion.Invalido, atajo.Teclear(5, out _));
        Assert.Equal(Accion.Esperar, atajo.Confirmar(out _));
    }
}
