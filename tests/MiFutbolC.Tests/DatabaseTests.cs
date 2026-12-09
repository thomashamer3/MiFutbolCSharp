namespace MiFutbolC.Tests;

public sealed class DatabaseTests : DatabaseTestBase
{
    [Fact]
    public async Task ExisteAsync_DistingueFilasExistentesDeLasQueNo()
    {
        long id = await CrearCamisetaAsync();

        Assert.True(await Database.ExisteAsync("camiseta", id));
        Assert.False(await Database.ExisteAsync("camiseta", id + 1000));
        Assert.False(await Database.ExisteAsync("cancha", id));
    }

    [Theory]
    [InlineData("no_existe")]
    [InlineData("camiseta; DROP TABLE camiseta")]
    [InlineData("camiseta\" WHERE 1=1 --")]
    public async Task ExisteAsync_RechazaTablasQueNoEstanEnElEsquema(string tabla)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Database.ExisteAsync(tabla, 1));
        Assert.True(await Database.ExisteAsync("camiseta", await CrearCamisetaAsync()));
    }
}
