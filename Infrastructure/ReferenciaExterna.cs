using MiFutbolC.Domain;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace MiFutbolC.Infrastructure;

/// <summary>
/// Direcciones que escribe el usuario y después abre Windows: solo http/https o un archivo local
/// de un tipo conocido. La lista es de lo permitido: un ejecutable de extensión rara no se cuela.
/// </summary>
public static partial class ReferenciaExterna
{
    private const int LargoMaximo = 1024;

    private static readonly HashSet<string> Imagenes = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".webp", ".tif", ".tiff", ".heic"
    };

    private static readonly HashSet<string> OtrosTipos = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".webm", ".m4v", ".mpg", ".mpeg", ".3gp",
        ".mp3", ".wav", ".ogg", ".flac", ".m4a", ".aac", ".wma", ".opus",
        ".pdf", ".txt", ".rtf", ".doc", ".docx", ".odt", ".ppt", ".pptx", ".xls", ".xlsx", ".csv"
    };

    [GeneratedRegex(@"^[A-Za-z]:[\\/][^:]*$")]
    private static partial Regex RutaLocal();

    /// <summary>URL http/https normalizada.</summary>
    public static string ValidarWeb(string texto)
    {
        texto = Limpiar(texto);
        if (!Uri.TryCreate(texto, UriKind.Absolute, out Uri? uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || uri.Host.Length == 0 || uri.UserInfo.Length > 0)
        {
            throw new ValidationException("La dirección web debe empezar con http:// o https://.");
        }

        return uri.AbsoluteUri;
    }

    /// <summary>URL http/https normalizada o ruta completa de un archivo local permitido.</summary>
    public static string Validar(string texto, bool debeExistir = true)
    {
        texto = Limpiar(texto);
        if (EsWeb(texto))
        {
            return ValidarWeb(texto);
        }

        if (!RutaLocal().IsMatch(texto))
        {
            throw new ValidationException(
                "Escriba una dirección http:// o https://, o la ruta completa de un archivo de este equipo. " +
                "No se admiten rutas de red.");
        }

        // GetFullPath quita puntos y espacios finales ("foto.exe." es "foto.exe") y resuelve "..".
        string ruta = Path.GetFullPath(texto);
        string extension = Path.GetExtension(ruta);
        if (!RutaLocal().IsMatch(ruta) || (!Imagenes.Contains(extension) && !OtrosTipos.Contains(extension)))
        {
            throw new ValidationException(
                "Por seguridad solo se admiten imágenes, videos, audios y documentos; no programas ni scripts.");
        }

        if (debeExistir && !File.Exists(ruta))
        {
            throw new ValidationException("El archivo no existe o fue movido.");
        }

        return ruta;
    }

    public static bool EsWeb(string texto)
        => texto.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
           || texto.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

    public static bool EsImagenLocal(string texto) => !EsWeb(texto) && Imagenes.Contains(Path.GetExtension(texto));

    /// <summary>Vuelve a validar antes de abrir: el dato pudo llegar de un respaldo o de una sincronización.</summary>
    public static void Abrir(string texto)
    {
        string destino = Validar(texto);
        Process.Start(new ProcessStartInfo(destino) { UseShellExecute = true })?.Dispose();
    }

    private static string Limpiar(string texto)
    {
        texto = (texto ?? "").Trim();
        if (texto.Length is 0 or > LargoMaximo || texto.Any(char.IsControl))
        {
            throw new ValidationException($"La dirección está vacía, supera los {LargoMaximo} caracteres o tiene caracteres no válidos.");
        }

        return texto;
    }
}
