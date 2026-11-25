using Microsoft.Data.Sqlite;
using MiFutbolC.Data;
using MiFutbolC.Data.Repositories;
using MiFutbolC.Infrastructure;

namespace MiFutbolC.Tests;

public sealed class MigrationTests
{
    [Fact]
    public async Task Inicializador_AgregaColumnasFaltantesYConservaDatos()
    {
        string root = Path.Combine(Path.GetTempPath(), "MiFutbolC.Tests", Guid.NewGuid().ToString("N"));
        var paths = new AppPaths(root);
        paths.EnsureCreated();
        var db = new Database(paths.DatabasePath);

        try
        {
            await using (var cn = await db.OpenAsync())
            {
                await using var cmd = cn.CreateCommand();
                cmd.CommandText = """
                    CREATE TABLE camiseta (
                        id     INTEGER PRIMARY KEY AUTOINCREMENT,
                        nombre TEXT NOT NULL
                    );
                    INSERT INTO camiseta (nombre) VALUES ('Camiseta legada');

                    CREATE TABLE cancha (
                        id                        INTEGER PRIMARY KEY AUTOINCREMENT,
                        nombre                    TEXT NOT NULL,
                        tipo_cancha               TEXT DEFAULT '',
                        superficie                TEXT DEFAULT '',
                        techada_estado            TEXT DEFAULT '',
                        tipo_cancha_codigo        INTEGER DEFAULT 0,
                        superficie_codigo         INTEGER DEFAULT 0,
                        techada_estado_codigo     INTEGER DEFAULT 2,
                        precio_hora_dia_centavos  INTEGER DEFAULT 0,
                        precio_hora_noche_centavos INTEGER DEFAULT 0,
                        activa                    INTEGER DEFAULT 1
                    );
                    INSERT INTO cancha
                        (nombre, tipo_cancha, superficie, techada_estado,
                         tipo_cancha_codigo, superficie_codigo, techada_estado_codigo,
                         precio_hora_dia_centavos, precio_hora_noche_centavos)
                    VALUES
                        ('Cancha legada', 'Fútbol 5 + Fútbol 7', 'Sintético', 'Sí',
                         1003, 2, 1, 4500000, 6000000);

                    CREATE TABLE partido (
                        id          INTEGER PRIMARY KEY,
                        cancha_id   INTEGER NOT NULL,
                        camiseta_id INTEGER NOT NULL,
                        fecha_hora  TEXT NOT NULL,
                        precio      INTEGER DEFAULT 0
                    );
                    INSERT INTO partido (id, cancha_id, camiseta_id, fecha_hora, precio)
                    VALUES (1, 1, 1, '2026-10-24 21:30', 6000);
                    """;
                await cmd.ExecuteNonQueryAsync();
            }

            await new SchemaInitializer(db).InitializeAsync();

            var repo = new CamisetaRepository(db);
            var lista = await repo.GetAllAsync(incluirInactivas: true);
            Assert.Single(lista);
            Assert.Equal("Camiseta legada", lista[0].Nombre);
            Assert.True(lista[0].Activa);
            Assert.Equal("Nueva", lista[0].EstadoFisico);
            Assert.Equal(0, lista[0].CostoCentavos);

            var canchas = await new CanchaRepository(db).GetAllAsync(incluirInactivas: true);
            Assert.Single(canchas);
            Assert.Equal(1003, canchas[0].TipoCancha);
            Assert.Equal(2, canchas[0].Superficie);
            Assert.Equal(1, canchas[0].TechadaEstado);
            Assert.Equal(4500000, canchas[0].PrecioDiaCentavos);
            Assert.Equal(6000000, canchas[0].PrecioNocheCentavos);
            Assert.True(canchas[0].Activa);

            await using (var cn = await db.OpenAsync())
            {
                await using var cmd = cn.CreateCommand();
                cmd.CommandText = """
                    SELECT COUNT(*) FROM settings WHERE id = 1;
                    """;
                Assert.Equal(1L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));

                cmd.CommandText = "SELECT precio FROM partido WHERE id = 1;";
                Assert.Equal(600000L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));

                cmd.CommandText = "SELECT mes_anio FROM partido WHERE id = 1;";
                Assert.Equal("2026-10", Convert.ToString(await cmd.ExecuteScalarAsync()));
            }

            await new SchemaInitializer(db).InitializeAsync();

            await using (var cn = await db.OpenAsync())
            {
                await using var cmd = cn.CreateCommand();
                cmd.CommandText = "SELECT precio FROM partido WHERE id = 1;";
                Assert.Equal(600000L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}