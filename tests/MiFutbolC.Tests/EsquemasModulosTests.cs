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
    public async Task QuimicaDeMiFutbolC_SeConservaSinApartarse()
    {
        // Tabla tal como la crea el C (con sus columnas heredadas): es compatible y conserva los datos.
        await SqlAsync("DELETE FROM schema_meta WHERE key = 'modulos_revisados'; DROP TABLE quimica_jugador_estadistica;" +
            "CREATE TABLE quimica_jugador_estadistica (id INTEGER PRIMARY KEY AUTOINCREMENT, partido_id INTEGER NOT NULL," +
            " jugador TEXT NOT NULL, companero_asistido TEXT DEFAULT '', posicion TEXT DEFAULT '', goles INTEGER DEFAULT 0," +
            " asistencias INTEGER DEFAULT 0, asistencias_al_usuario INTEGER DEFAULT 0, asistencias_del_usuario INTEGER DEFAULT 0," +
            " rating INTEGER DEFAULT 0, comentario TEXT DEFAULT '');");

        await InicializarAsync();

        Assert.Equal(0, await SqlAsync("SELECT COUNT(*) FROM sqlite_master WHERE name LIKE 'quimica%_mifutbolc%';"));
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

    [Fact]
    public async Task QuimicaDeMiFutbolC_ConSuClaveForanea_NoImpideBorrarElPartido()
    {
        // DDL exacto de analisis.c: FK sin ON DELETE CASCADE, que con foreign_keys=ON bloquearía el borrado.
        await SqlAsync("DELETE FROM schema_meta WHERE key = 'modulos_revisados'; DROP TABLE quimica_jugador_estadistica;" +
            "CREATE TABLE quimica_jugador_estadistica (id INTEGER PRIMARY KEY AUTOINCREMENT, partido_id INTEGER NOT NULL," +
            " jugador TEXT NOT NULL, companero_asistido TEXT DEFAULT '', posicion TEXT DEFAULT '', goles INTEGER DEFAULT 0," +
            " asistencias INTEGER DEFAULT 0, asistencias_al_usuario INTEGER DEFAULT 0, asistencias_del_usuario INTEGER DEFAULT 0," +
            " rating INTEGER DEFAULT 0, comentario TEXT DEFAULT '', FOREIGN KEY(partido_id) REFERENCES partido(id));");
        await InicializarAsync();
        long camiseta = await CrearCamisetaAsync();
        long partido = await CrearPartidoAsync(await CrearCanchaAsync(), camiseta);
        await SqlAsync($"INSERT INTO quimica_jugador_estadistica (partido_id, jugador) VALUES ({partido}, 'Juan');");

        await Services.Partidos.EliminarAsync(partido);

        Assert.Equal(0, await SqlAsync("SELECT COUNT(*) FROM partido;"));
        Assert.Equal(0, await SqlAsync("SELECT COUNT(*) FROM quimica_jugador_estadistica;"));
    }
}
