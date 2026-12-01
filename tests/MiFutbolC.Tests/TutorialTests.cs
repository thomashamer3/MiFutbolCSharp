namespace MiFutbolC.Tests;

public sealed class TutorialTests : DatabaseTestBase
{
    [Fact]
    public async Task MarcaDelTutorial_EmpiezaApagadaYSeGuarda()
    {
        Assert.False(await Services.Settings.TutorialCompletadoAsync());

        await Services.Settings.MarcarTutorialAsync(true);
        Assert.True(await Services.Settings.TutorialCompletadoAsync());

        await Services.Settings.MarcarTutorialAsync(false);
        Assert.False(await Services.Settings.TutorialCompletadoAsync());
    }
}
