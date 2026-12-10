using Microsoft.Data.Sqlite;
using MiFutbolC.Data;
using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using System.Drawing.Imaging;

namespace MiFutbolC.Tests;

/// <summary>Camisetas, botines y canchas guardan una imagen y el listado la recibe para mostrarla.</summary>
[Collection(ColeccionUi.Nombre)]
public sealed class ImagenesListadoTests : DatabaseTestBase
{
    [Fact]
    public async Task Botin_ImagenRuta_SeGuardaYSeActualiza()
    {
        long id = await Services.Botines.GuardarAsync(
            new Botin { Nombre = "Predator", ImagenRuta = "  C:\\fotos\\predator.png  " }, esNuevo: true);

        Assert.Equal("C:\\fotos\\predator.png", (await Services.Botines.ObtenerAsync(id))!.ImagenRuta);

        await Services.Botines.GuardarAsync(new Botin { Id = id, Nombre = "Predator", ImagenRuta = "" }, esNuevo: false);

        var botin = (await Services.Botines.ObtenerAsync(id))!;
        Assert.Equal("", botin.ImagenRuta);
        Assert.Equal("Predator", botin.Nombre);
    }

    [Fact]
    public async Task Botin_ImagenRuta_EnElMaximoSeGuarda_UnoMasSeRechaza()
    {
        Task<long> Guardar(int largo) => Services.Botines.GuardarAsync(
            new Botin { Nombre = "Botín", ImagenRuta = new string('1', largo) }, esNuevo: true);

        long id = await Guardar(1024);
        var ex = await Assert.ThrowsAsync<ValidationException>(() => Guardar(1025));

        Assert.True(id > 0);
        Assert.Equal("La ruta de la imagen no puede superar los 1024 caracteres.", ex.Message);
        Assert.Single(await Services.Botines.ObtenerListaAsync());
    }

    [Fact]
    public async Task Botin_NombreObligatorio_SigueValidandose()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            Services.Botines.GuardarAsync(new Botin { Nombre = " ", ImagenRuta = "C:\\a.png" }, esNuevo: true));

        Assert.Equal("El nombre es obligatorio.", ex.Message);
        Assert.Empty(await Services.Botines.ObtenerListaAsync());
    }

    [Fact]
    public async Task Listas_IncluyenLaRutaDeLaImagen()
    {
        await Services.Camisetas.GuardarAsync(
            new Camiseta { Nombre = "Titular", ImagenRuta = "C:\\fotos\\camiseta.png" }, esNueva: true, modoAvanzado: false);
        await Services.Canchas.GuardarAsync(
            new Cancha { Nombre = "La Bombonera", Direccion = "Calle 123", ImagenRuta = "C:\\fotos\\cancha.png" },
            esNueva: true, modoCompleto: false);
        await Services.Botines.GuardarAsync(
            new Botin { Nombre = "Mercurial", ImagenRuta = "C:\\fotos\\botin.png" }, esNuevo: true);

        var camiseta = Assert.Single(await Services.Camisetas.ObtenerListaAsync());
        var cancha = Assert.Single(await Services.Canchas.ObtenerListaAsync());
        var botin = Assert.Single(await Services.Botines.ObtenerListaAsync());

        Assert.Equal("C:\\fotos\\camiseta.png", camiseta.ImagenRuta);
        Assert.Equal("Titular", camiseta.Nombre);
        Assert.Equal("C:\\fotos\\cancha.png", cancha.ImagenRuta);
        Assert.Equal("La Bombonera", cancha.Nombre);
        Assert.Equal("C:\\fotos\\botin.png", botin.ImagenRuta);
        Assert.Equal("Mercurial", botin.Nombre);
    }

    [Fact]
    public async Task Inicializador_AgregaImagenRutaABotinLegadoYConservaDatos()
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
                    CREATE TABLE botin (
                        id       INTEGER PRIMARY KEY AUTOINCREMENT,
                        nombre   TEXT    NOT NULL,
                        activa   INTEGER NOT NULL DEFAULT 1,
                        sorteada INTEGER NOT NULL DEFAULT 0
                    );
                    INSERT INTO botin (nombre, activa, sorteada) VALUES ('Botín legado', 1, 1);
                    """;
                await cmd.ExecuteNonQueryAsync();
            }

            await new SchemaInitializer(db).InitializeAsync();

            var botin = Assert.Single(await new BotinRepository(db).GetAllAsync(incluirInactivos: true));
            Assert.Equal("Botín legado", botin.Nombre);
            Assert.True(botin.Sorteada);
            Assert.Equal("", botin.ImagenRuta);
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

    [Fact]
    public void Miniatura_EscalaConservandoProporcionYNoBloqueaElArchivo()
    {
        string ruta = Path.Combine(Root, "ancha.png");
        using (var original = new Bitmap(200, 100))
        {
            original.Save(ruta, ImageFormat.Png);
        }

        using (Image? miniatura = Miniatura.Crear(ruta, 48))
        {
            Assert.NotNull(miniatura);
            Assert.Equal(48, miniatura.Width);
            Assert.Equal(24, miniatura.Height);
        }

        File.Delete(ruta);
        Assert.False(File.Exists(ruta));
    }

    [Fact]
    public void Miniatura_RutaVaciaInexistenteOInvalida_DevuelveNull()
    {
        string invalida = Path.Combine(Root, "no_es_imagen.png");
        File.WriteAllText(invalida, "texto");

        Assert.Null(Miniatura.Crear("", 48));
        Assert.Null(Miniatura.Crear(Path.Combine(Root, "no_existe.png"), 48));
        Assert.Null(Miniatura.Crear(invalida, 48));
    }

    [Fact]
    public void FiltroDeImagenes_SoloOfreceFormatosQueLaMiniaturaPuedeLeer()
    {
        var formatos = new Dictionary<string, ImageFormat>
        {
            [".jpg"] = ImageFormat.Jpeg,
            [".jpeg"] = ImageFormat.Jpeg,
            [".png"] = ImageFormat.Png,
            [".bmp"] = ImageFormat.Bmp,
            [".gif"] = ImageFormat.Gif
        };
        string[] extensiones = ImagePicker.FiltroImagenes.Split('|')[1]
            .Split(';')
            .Select(p => p.TrimStart('*'))
            .ToArray();

        Assert.DoesNotContain(".webp", extensiones);
        Assert.Equal(formatos.Keys.Order(), extensiones.Order());
        foreach (string extension in extensiones)
        {
            string ruta = Path.Combine(Root, "muestra" + extension);
            using (var original = new Bitmap(10, 10))
            {
                original.Save(ruta, formatos[extension]);
            }

            using Image? miniatura = Miniatura.Crear(ruta, 48);
            Assert.NotNull(miniatura);
        }
    }

    [Fact]
    public void MiniaturaEnCache_SeGuardaEnDiscoYSeReutiliza()
    {
        string cache = Path.Combine(Root, "cache");
        string ruta = Path.Combine(Root, "foto.png");
        using (var original = new Bitmap(200, 100))
        {
            original.Save(ruta, ImageFormat.Png);
        }

        using (Image? primera = Miniatura.Obtener(ruta, 48, cache))
        {
            Assert.NotNull(primera);
            Assert.Equal(new Size(48, 24), primera.Size);
        }
        string archivo = Assert.Single(Directory.GetFiles(cache));
        DateTime escrito = File.GetLastWriteTimeUtc(archivo);

        using (Image? segunda = Miniatura.Obtener(ruta, 48, cache))
        {
            Assert.NotNull(segunda);
            Assert.Equal(new Size(48, 24), segunda.Size);
        }

        Assert.Single(Directory.GetFiles(cache));
        Assert.Equal(escrito, File.GetLastWriteTimeUtc(archivo));
    }

    [Fact]
    public void MiniaturaEnCache_SeRegeneraSiCambiaLaImagenOSiLaCacheEstaDanada()
    {
        string cache = Path.Combine(Root, "cache");
        string ruta = Path.Combine(Root, "foto.png");
        using (var original = new Bitmap(200, 100))
        {
            original.Save(ruta, ImageFormat.Png);
        }
        Miniatura.Obtener(ruta, 48, cache)!.Dispose();

        using (var nueva = new Bitmap(100, 200))
        {
            nueva.Save(ruta, ImageFormat.Png);
        }
        File.SetLastWriteTimeUtc(ruta, DateTime.UtcNow.AddMinutes(1));
        using (Image? cambiada = Miniatura.Obtener(ruta, 48, cache))
        {
            Assert.Equal(new Size(24, 48), cambiada!.Size);
        }
        Assert.Equal(2, Directory.GetFiles(cache).Length);

        foreach (string archivo in Directory.GetFiles(cache))
        {
            File.WriteAllText(archivo, "dañado");
        }
        using (Image? regenerada = Miniatura.Obtener(ruta, 48, cache))
        {
            Assert.Equal(new Size(24, 48), regenerada!.Size);
        }
    }

    [Fact]
    public void MiniaturaEnCache_SinImagenNoEscribeNada()
    {
        string cache = Path.Combine(Root, "cache");

        Assert.Null(Miniatura.Obtener("", 48, cache));
        Assert.Null(Miniatura.Obtener(Path.Combine(Root, "no_existe.png"), 48, cache));
        Assert.False(Directory.Exists(cache) && Directory.EnumerateFiles(cache).Any());
    }

    [Fact]
    public void AppPaths_UbicaLasMiniaturasFueraDeLasImagenesDelUsuario()
    {
        Assert.Equal(Path.Combine(Root, "cache", "miniaturas"), Paths.MiniaturasPath);
        Assert.NotEqual(Paths.ImagesPath, Path.GetDirectoryName(Paths.MiniaturasPath));
    }

    [Fact]
    public void Csv_OmiteLaColumnaDeImagen()
    {
        using var grid = new DataGridView { AllowUserToAddRows = false };
        UiHelper.AgregarColumnaImagen(grid, "ImagenRuta");
        UiHelper.AgregarColumna(grid, "Nombre", "Nombre");
        UiHelper.AgregarColumna(grid, "Marca", "Marca");
        grid.Rows.Add(null!, "Titular", "Adidas");

        string csv = CsvExporter.GenerarCsv(grid);

        Assert.Equal($"Nombre;Marca{Environment.NewLine}Titular;Adidas{Environment.NewLine}", csv);
    }
}
