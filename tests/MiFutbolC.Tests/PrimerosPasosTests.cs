using MiFutbolC.Forms;

namespace MiFutbolC.Tests;

public sealed class PrimerosPasosTests
{
    [Theory]
    [InlineData(0, 0, "Primeros pasos: cree una cancha (3) y una camiseta (2); después registre su primer partido (6).")]
    [InlineData(0, 1, "Primeros pasos: cree una cancha (3); después registre su primer partido (6).")]
    [InlineData(1, 0, "Primeros pasos: cree una camiseta (2); después registre su primer partido (6).")]
    [InlineData(2, 3, "Todo listo: registre su primer partido con «Registrar partido» o la tecla 6.")]
    public void PideSoloLoQueFalta(int canchas, int camisetas, string esperado)
        => Assert.Equal(esperado, MainForm.PrimerosPasos(canchas, camisetas));
}
