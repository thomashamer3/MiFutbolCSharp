using MiFutbolC.Data;
using MiFutbolC.Domain.Entities;

namespace MiFutbolC.Tests;

public sealed class EsquemasModulosTests : DatabaseTestBase
{
    private async Task<long> SqlAsync(string sql)
    {
        await using var cn = await Services.Database.OpenAsync();
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt64(await cmd.ExecuteScalarAsync() ?? 0L);
    }

    private Task InicializarAsync() => new SchemaInitializer(Services.Database).InitializeAsync();

    [Fact]
    public async Task TablaDeMiFutbolCIncompatible_SeConservaConOtroNombre()
    {
        await SqlAsync("DELETE FROM schema_meta WHERE key = 'modulos_revisados'; DROP TABLE amigo;" +
            "CREATE TABLE amigo (id INTEGER PRIMARY KEY, apodo TEXT NOT NULL); INSERT INTO amigo (apodo) VALUES ('Beto');");

        await InicializarAsync();
        await InicializarAsync();

        Assert.Equal(1, await SqlAsync("SELECT COUNT(*) FROM amigo_mifutbolc WHERE apodo = 'Beto';"));
        await Services.Amigos.GuardarAsync(new Amigo { Nombre = "Ana", Goles = 3 }, true);
        Assert.Equal(1, await SqlAsync("SELECT COUNT(*) FROM amigo;"));
        Assert.Equal(0, await SqlAsync("SELECT COUNT(*) FROM sqlite_master WHERE name = 'amigo_mifutbolc2';"));
    }

    [Fact]
    public async Task TablasPropias_NoSeApartanNiPierdenDatos()
    {
        await Services.Amigos.GuardarAsync(new Amigo { Nombre = "Ana", Goles = 3 }, true);
        await SqlAsync("DELETE FROM schema_meta WHERE key = 'modulos_revisados';");

        await InicializarAsync();

        Assert.Equal(1, await SqlAsync("SELECT COUNT(*) FROM amigo;"));
        Assert.Equal(0, await SqlAsync("SELECT COUNT(*) FROM sqlite_master WHERE name LIKE '%_mifutbolc%';"));
    }
}
