using MiFutbolC.Services;
using System.Text.Json;

namespace MiFutbolC.Tests;

public sealed class ExportacionTests : DatabaseTestBase
{
    [Fact]
    public async Task ExportarJson_IncluyeTodasLasTablasYNoLasCuentas()
    {
        long camiseta = await CrearCamisetaAsync("Azul");
        long cancha = await CrearCanchaAsync();
        await CrearPartidoAsync(cancha, camiseta);
        await CrearLesionAsync(camiseta);
        string destino = Path.Combine(Root, "todo.json");

        int total = await Services.Exportacion.ExportarJsonAsync(destino);

        Assert.Equal(4 + 3, total); // 3 colecciones iniciales
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(destino));
        Assert.Equal("Azul", doc.RootElement.GetProperty("camiseta")[0].GetProperty("nombre").GetString());
        Assert.Equal(1, doc.RootElement.GetProperty("partido").GetArrayLength());
        Assert.Equal(0, doc.RootElement.GetProperty("botin").GetArrayLength());
        Assert.False(doc.RootElement.TryGetProperty("usuario", out _));
    }

    [Fact]
    public async Task Tablas_CubrenTodasLasTablasDeDatosDelEsquema()
    {
        // Lo que no se exporta a propósito: cuentas, ajustes y estado de sincronización.
        string[] excluidas = ["usuario", "settings", "schema_meta", "sync_config", "sync_conflicto", "sync_dirty", "sync_tombstones"];
        var tablas = new List<string>();
        await using (var cn = await Database.OpenAsync())
        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tablas.Add(reader.GetString(0));
            }
        }

        Assert.Empty(tablas.Except(excluidas).Except(ExportacionService.Tablas));
        Assert.Empty(ExportacionService.Tablas.Except(tablas));
    }
}
