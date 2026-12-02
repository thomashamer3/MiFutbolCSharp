using MiFutbolC.Domain;
using MiFutbolC.Infrastructure;

namespace MiFutbolC.Tests;

public sealed class ReferenciaExternaTests : IDisposable
{
    private readonly string _carpeta = Directory.CreateTempSubdirectory("mifutbol-ref").FullName;

    public void Dispose() => Directory.Delete(_carpeta, recursive: true);

    private string Archivo(string nombre)
    {
        string ruta = Path.Combine(_carpeta, nombre);
        File.WriteAllText(ruta, "x");
        return ruta;
    }

    [Theory]
    [InlineData("https://youtube.com/watch?v=abc", "https://youtube.com/watch?v=abc")]
    [InlineData("  HTTP://Ejemplo.com  ", "http://ejemplo.com/")]
    [InlineData("https://ejemplo.com/archivo.exe", "https://ejemplo.com/archivo.exe")]
    [InlineData("https://ejemplo.com/a\"b", "https://ejemplo.com/a%22b")]
    public void Web_Acepta(string texto, string esperado)
    {
        Assert.Equal(esperado, ReferenciaExterna.Validar(texto));
        Assert.Equal(esperado, ReferenciaExterna.ValidarWeb(texto));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("http://")]
    [InlineData("https://banco.com@malo.com/")]
    [InlineData("ftp://ejemplo.com/a.png")]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///C:/Windows/notepad.exe")]
    [InlineData("file://servidor/foto.png")]
    [InlineData("ms-settings:privacy")]
    [InlineData("mailto:a@b.com")]
    [InlineData("youtube.com/video")]
    [InlineData("foto.png")]
    [InlineData(@"..\foto.png")]
    [InlineData("C:foto.png")]
    [InlineData(@"\\servidor\recurso\foto.png")]
    [InlineData("//servidor/recurso/foto.png")]
    [InlineData(@"\/servidor\foto.png")]
    [InlineData(@"\\?\C:\foto.png")]
    [InlineData(@"\\.\C:\foto.png")]
    [InlineData(@"\foto.png")]
    [InlineData("C:\\foto\n.png")]
    [InlineData(@"C:\programa.exe:foto.png")]
    [InlineData(@"C:\carpeta")]
    public void Rechaza(string texto)
        => Assert.Throws<ValidationException>(() => ReferenciaExterna.Validar(texto, debeExistir: false));

    [Theory]
    [InlineData("a.exe")]
    [InlineData("a.BAT")]
    [InlineData("a.cmd")]
    [InlineData("a.ps1")]
    [InlineData("a.vbs")]
    [InlineData("a.js")]
    [InlineData("a.lnk")]
    [InlineData("a.msi")]
    [InlineData("a.scr")]
    [InlineData("a.com")]
    [InlineData("a.hta")]
    [InlineData("a.url")]
    [InlineData("a.reg")]
    [InlineData("a.jar")]
    [InlineData("foto.png.exe")]
    public void ArchivoExistente_RechazaEjecutablesYScripts(string nombre)
    {
        string ruta = Archivo(nombre);
        Assert.Throws<ValidationException>(() => ReferenciaExterna.Validar(ruta));
        Assert.Throws<ValidationException>(() => ReferenciaExterna.Validar(ruta + "."));
        Assert.Throws<ValidationException>(() => ReferenciaExterna.Validar(ruta + " . "));
        Assert.Throws<ValidationException>(() => ReferenciaExterna.Abrir(ruta));
    }

    [Theory]
    [InlineData("foto.PNG")]
    [InlineData("video con espacios.mp4")]
    [InlineData("nota.pdf")]
    [InlineData("audio.mp3")]
    public void ArchivoLocal_DebeExistir(string nombre)
    {
        string ruta = Path.Combine(_carpeta, nombre);
        Assert.Throws<ValidationException>(() => ReferenciaExterna.Validar(ruta));
        Assert.Equal(ruta, ReferenciaExterna.Validar(ruta, debeExistir: false));
        Archivo(nombre);
        Assert.Equal(ruta, ReferenciaExterna.Validar($"  {ruta.Replace('\\', '/')} "));
    }

    [Fact]
    public void Web_NoAceptaArchivosLocales()
    {
        Assert.Throws<ValidationException>(() => ReferenciaExterna.ValidarWeb(Archivo("a.png")));
        Assert.Throws<ValidationException>(() => ReferenciaExterna.ValidarWeb("https://a.com/" + new string('x', 1100)));
    }

    [Theory]
    [InlineData(@"C:\a.JPG", true)]
    [InlineData(@"C:\a.mp4", false)]
    [InlineData("https://a.com/a.jpg", false)]
    public void EsImagenLocal_SoloArchivos(string texto, bool esperado)
        => Assert.Equal(esperado, ReferenciaExterna.EsImagenLocal(texto));
}
