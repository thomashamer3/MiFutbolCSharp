using Microsoft.Data.Sqlite;
using MiFutbolC.Data;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

public sealed class EquiposTests : DatabaseTestBase
{
    private static Jugador J(string nombre, int numero, PosicionJugador posicion = PosicionJugador.Defensor, bool capitan = false)
        => new() { Nombre = nombre, Numero = numero, Posicion = posicion, EsCapitan = capitan };

    [Fact]
    public void Validar_RechazaPlantelesInvalidos()
    {
        static void Falla(params Jugador[] jugadores) => Assert.Throws<ValidationException>(
            () => EquipoService.Validar(new Equipo { Nombre = "Los Pibes", Jugadores = [.. jugadores] }));

        Assert.Throws<ValidationException>(() => EquipoService.Validar(new Equipo { Nombre = "   " }));
        Assert.Throws<ValidationException>(() => EquipoService.Validar(new Equipo { Nombre = new string('x', 101) }));
        Assert.Throws<ValidationException>(() => EquipoService.Validar(new Equipo { Nombre = "X", TipoFutbol = (TipoFutbol)4 }));
        Falla(J(" ", 1));
        Falla(J("Ana", 100));
        Falla(J("Ana", 7), J("Beto", 7));
        Falla(J("Ana", 1, PosicionJugador.Arquero), J("Beto", 2, PosicionJugador.Arquero));
        Falla(J("Ana", 1, capitan: true), J("Beto", 2, capitan: true));
        Falla(Enumerable.Range(1, 12).Select(i => J($"J{i}", i)).ToArray());

        EquipoService.Validar(new Equipo
        {
            Nombre = "OK",
            Jugadores = [J("Ana", 0, PosicionJugador.Arquero, capitan: true), J("Beto", 99)]
        });
    }

    [Fact]
    public void Validar_RechazaNombreLargoPosicionInvalidaYDorsalNegativo()
    {
        static void Falla(string campo, Jugador j) => Assert.Contains(campo, Assert.Throws<ValidationException>(
            () => EquipoService.Validar(new Equipo { Nombre = "X", Jugadores = [j] })).Message);

        Falla("nombre", J(new string('x', 101), 1));
        Falla("posición", J("Ana", 1, (PosicionJugador)99));
        Falla("dorsal", J("Ana", -1));
    }

    [Fact]
    public async Task Guardar_RechazaImagenNoValidaReferenciasInexistentesYEquipoBorrado()
    {
        static Equipo E(string imagen) => new() { Nombre = "Con imagen", ImagenRuta = imagen };
        foreach (string mala in new[] { @"\\servidor\carpeta\escudo.png", @"C:\tmp\escudo.exe", new string('x', 1025) })
        {
            Assert.Contains("imagen", (await Assert.ThrowsAsync<ValidationException>(
                () => Services.Equipos.GuardarAsync(E(mala), esNuevo: true))).Message);
        }
        Assert.Contains("partido", (await Assert.ThrowsAsync<ValidationException>(
            () => Services.Equipos.GuardarAsync(new Equipo { Nombre = "Sin partido", PartidoId = 9999 }, esNuevo: true))).Message);
        Assert.Contains("ya no existe", (await Assert.ThrowsAsync<ValidationException>(
            () => Services.Equipos.GuardarAsync(new Equipo { Id = 9999, Nombre = "Fantasma" }, esNuevo: false))).Message);

        // Una imagen local con extensión permitida (aunque el archivo ya no esté) y la vacía siguen guardando.
        await Services.Equipos.GuardarAsync(E(@"C:\fotos\escudo.png"), esNuevo: true);
        await Services.Equipos.GuardarAsync(new Equipo { Nombre = "Sin imagen" }, esNuevo: true);
    }

    [Theory]
    [InlineData(TipoFutbol.Futbol5, 4, "4/5 (falta 1)")]
    [InlineData(TipoFutbol.Futbol7, 5, "5/7 (faltan 2)")]
    [InlineData(TipoFutbol.Futbol8, 8, "8/8")]
    [InlineData(TipoFutbol.Futbol5, 6, "6/5 (1 suplente)")]
    public void ResumenPlantel_SegunModalidad(TipoFutbol tipo, int jugadores, string esperado)
        => Assert.Equal(esperado, EquipoService.ResumenPlantel(new Equipo
        {
            TipoFutbol = tipo,
            Jugadores = Enumerable.Range(1, jugadores).Select(i => J($"J{i}", i)).ToList()
        }));

    [Fact]
    public void SiguienteNumero_TomaElPrimerHueco()
        => Assert.Equal(2, EquipoService.SiguienteNumero([J("A", 1), J("B", 3)]));

    [Fact]
    public async Task Guardar_RedondoConPlantelYNombreUnico()
    {
        long partido = await CrearPartidoAsync(await CrearCanchaAsync(), await CrearCamisetaAsync());
        long id = await Services.Equipos.GuardarAsync(new Equipo
        {
            Nombre = "  Los Pibes ",
            TipoFutbol = TipoFutbol.Futbol7,
            PartidoId = partido,
            Jugadores = [J("Ana", 10, PosicionJugador.Delantero, capitan: true), J("Beto", 1, PosicionJugador.Arquero)]
        }, esNuevo: true);

        Equipo guardado = (await Services.Equipos.ObtenerAsync(id))!;
        Assert.Equal("Los Pibes", guardado.Nombre);
        Assert.Equal(partido, guardado.PartidoId);
        Assert.Equal(["Beto", "Ana"], guardado.Jugadores.Select(j => j.Nombre));

        // Intercambiar dorsales no choca con el UNIQUE (equipo, dorsal).
        guardado.Jugadores[0].Numero = 10;
        guardado.Jugadores[1].Numero = 1;
        await Services.Equipos.GuardarAsync(guardado, esNuevo: false);
        Assert.Equal(["Ana", "Beto"], (await Services.Equipos.ObtenerAsync(id))!.Jugadores.Select(j => j.Nombre));

        await Assert.ThrowsAsync<ValidationException>(
            () => Services.Equipos.GuardarAsync(new Equipo { Nombre = "LOS PIBES" }, esNuevo: true));

        // Borrar el partido solo quita la asignación.
        await Services.Partidos.EliminarAsync(partido);
        Assert.Null((await Services.Equipos.ObtenerAsync(id))!.PartidoId);
    }

    [Fact]
    public async Task Lista_FiltraPorNombreJugadorModalidadYEstado()
    {
        await Services.Equipos.GuardarAsync(new Equipo { Nombre = "Azul", Jugadores = [J("Zulma", 9)] }, esNuevo: true);
        await Services.Equipos.GuardarAsync(
            new Equipo { Nombre = "Rojo", TipoFutbol = TipoFutbol.Futbol11, Activa = false }, esNuevo: true);

        Assert.Equal("Azul", Assert.Single(await Services.Equipos.ObtenerListaAsync("zulma")).Nombre);
        Assert.Equal("Rojo", Assert.Single(await Services.Equipos.ObtenerListaAsync(futbol: TipoFutbol.Futbol11)).Nombre);
        Assert.Equal("Azul", Assert.Single(await Services.Equipos.ObtenerListaAsync(activa: true)).Nombre);
        Assert.Equal(2, (await Services.Equipos.ObtenerListaAsync()).Count);
    }

    [Fact]
    public async Task Eliminar_BorraSinTorneosYDesactivaConTorneos()
    {
        long libre = await Services.Equipos.GuardarAsync(new Equipo { Nombre = "Libre", Jugadores = [J("Ana", 1)] }, true);
        long ocupado = await Services.Equipos.GuardarAsync(new Equipo { Nombre = "Ocupado" }, true);
        await using (var cn = await Database.OpenAsync())
        {
            await using var cmd = cn.CreateCommand();
            cmd.CommandText = "INSERT INTO torneo (id, nombre) VALUES (1, 'Copa'); INSERT INTO equipo_torneo VALUES (1, $e);";
            cmd.Parameters.AddWithValue("$e", ocupado);
            await cmd.ExecuteNonQueryAsync();
        }

        Assert.True(await Services.Equipos.EliminarAsync(libre));
        Assert.Null(await Services.Equipos.ObtenerAsync(libre));
        Assert.False(await Services.Equipos.EliminarAsync(ocupado));
        Assert.False((await Services.Equipos.ObtenerAsync(ocupado))!.Activa);
    }

    [Fact]
    public async Task TablasCreadasPorMiFutbolC_SiguenFuncionando()
    {
        var db = new Database(Path.Combine(Root, "legada.db"));
        await using (var cn = await db.OpenAsync())
        {
            await using var cmd = cn.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE equipo (id INTEGER PRIMARY KEY AUTOINCREMENT, nombre TEXT NOT NULL, tipo INTEGER NOT NULL,
                    tipo_futbol INTEGER NOT NULL, num_jugadores INTEGER NOT NULL, partido_id INTEGER DEFAULT -1,
                    activa INTEGER DEFAULT 1, imagen_ruta TEXT DEFAULT '');
                CREATE TABLE jugador (id INTEGER PRIMARY KEY AUTOINCREMENT, equipo_id INTEGER NOT NULL, nombre TEXT NOT NULL,
                    numero INTEGER NOT NULL, posicion INTEGER NOT NULL, es_capitan INTEGER NOT NULL,
                    FOREIGN KEY(equipo_id) REFERENCES equipo(id));
                INSERT INTO equipo (nombre, tipo, tipo_futbol, num_jugadores) VALUES ('Legado', 0, 0, 5);
                INSERT INTO jugador (equipo_id, nombre, numero, posicion, es_capitan) VALUES (1, 'Ana', 1, 0, 1);
                """;
            await cmd.ExecuteNonQueryAsync();
        }
        await new SchemaInitializer(db).InitializeAsync();
        var equipos = new AppServices(Paths, db).Equipos;

        Equipo legado = Assert.Single(await equipos.ObtenerTodosAsync());
        Assert.Null(legado.PartidoId);
        await equipos.GuardarAsync(new Equipo { Nombre = "Nuevo" }, esNuevo: true);
        Assert.True(await equipos.EliminarAsync(legado.Id));
        SqliteConnection.ClearAllPools();
    }
}
