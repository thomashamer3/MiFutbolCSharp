using MiFutbolC.Forms.Shared;

namespace MiFutbolC.Tests;

public sealed class GraficoTests
{
    [Theory]
    [InlineData(1, true, 1)]
    [InlineData(2, true, 2)]
    [InlineData(5, true, 5)]
    [InlineData(10, true, 5)]
    [InlineData(20, true, 4)]
    [InlineData(25, true, 5)]
    [InlineData(2.5, true, 4)] // máximo fraccionario: la regla de enteros no aplica
    [InlineData(2, false, 4)]
    [InlineData(10, false, 5)]
    public void LineasGuia_ConValoresEnterosNuncaMarcanFracciones(double maximo, bool enteros, int esperado)
    {
        int lineas = Grafico.LineasGuia(maximo, enteros);

        Assert.Equal(esperado, lineas);
        if (enteros && maximo % 1 == 0)
        {
            Assert.All(Enumerable.Range(0, lineas + 1), i => Assert.Equal(0, maximo * i / lineas % 1, 9));
        }
    }
}
