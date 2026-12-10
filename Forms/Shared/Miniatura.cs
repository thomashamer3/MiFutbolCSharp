using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace MiFutbolC.Forms.Shared;

/// <summary>Builds small previews of the images stored for list rows.</summary>
public static class Miniatura
{
    /// <summary>
    /// Same as <see cref="Crear"/>, but keeps the result as a PNG in <paramref name="carpetaCache"/> so the
    /// original photo is decoded only once. The cache key includes the file's size and last write time, so a
    /// changed image gets a new thumbnail; a damaged cache file is rebuilt. Cache failures never hide the image.
    /// </summary>
    public static Image? Obtener(string ruta, int lado, string carpetaCache)
    {
        if (string.IsNullOrWhiteSpace(ruta) || lado <= 0 || !File.Exists(ruta))
        {
            return null;
        }

        string? enCache = RutaEnCache(ruta, lado, carpetaCache);
        if (enCache is not null && File.Exists(enCache) && Leer(enCache) is Image guardada)
        {
            return guardada;
        }

        Image? miniatura = Crear(ruta, lado);
        if (miniatura is not null && enCache is not null)
        {
            Guardar(miniatura, enCache);
        }
        return miniatura;
    }

    private static string? RutaEnCache(string ruta, int lado, string carpetaCache)
    {
        if (string.IsNullOrWhiteSpace(carpetaCache))
        {
            return null;
        }

        try
        {
            var info = new FileInfo(ruta);
            string clave = $"{info.FullName.ToUpperInvariant()}|{info.LastWriteTimeUtc.Ticks}|{info.Length}|{lado}";
            string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(clave)))[..32];
            return Path.Combine(carpetaCache, hash.ToLowerInvariant() + ".png");
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException
                                       or NotSupportedException)
        {
            return null;
        }
    }

    private static Image? Leer(string archivo)
    {
        try
        {
            using var flujo = new MemoryStream(File.ReadAllBytes(archivo));
            using var imagen = Image.FromStream(flujo);
            return new Bitmap(imagen);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException
                                       or OutOfMemoryException or ExternalException)
        {
            return null;
        }
    }

    private static void Guardar(Image miniatura, string destino)
    {
        string temporal = destino + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
            miniatura.Save(temporal, ImageFormat.Png);
            File.Move(temporal, destino, overwrite: true);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException
                                       or ExternalException)
        {
            try
            {
                File.Delete(temporal);
            }
            catch (Exception borrado) when (borrado is IOException or UnauthorizedAccessException)
            {
                // A leftover temp file is harmless; the next call rebuilds the thumbnail anyway.
            }
        }
    }

    /// <summary>
    /// Returns a copy of the image scaled to fit in a <paramref name="lado"/> square, keeping its
    /// proportions, or null when the path is empty, missing or not an image. The file is not locked.
    /// </summary>
    public static Image? Crear(string ruta, int lado)
    {
        if (string.IsNullOrWhiteSpace(ruta) || lado <= 0 || !File.Exists(ruta))
        {
            return null;
        }

        try
        {
            using var flujo = new MemoryStream(File.ReadAllBytes(ruta));
            using var original = Image.FromStream(flujo);
            double escala = Math.Min(1d, Math.Min((double)lado / original.Width, (double)lado / original.Height));
            int ancho = Math.Max(1, (int)Math.Round(original.Width * escala));
            int alto = Math.Max(1, (int)Math.Round(original.Height * escala));

            var miniatura = new Bitmap(ancho, alto);
            using var g = Graphics.FromImage(miniatura);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(original, 0, 0, ancho, alto);
            return miniatura;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException
                                       or OutOfMemoryException or ExternalException)
        {
            return null;
        }
    }
}
