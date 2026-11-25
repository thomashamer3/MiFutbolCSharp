namespace MiFutbolC.Infrastructure;

public static class ImageStorage
{
    private static string _carpeta = "";

    public static void Configurar(string carpeta)
    {
        _carpeta = carpeta;
        Directory.CreateDirectory(_carpeta);
    }

    public static string CopiarImagen(string rutaOrigen)
    {
        if (string.IsNullOrWhiteSpace(rutaOrigen) || !File.Exists(rutaOrigen))
        {
            return rutaOrigen;
        }

        string destino = PrepararDestino(rutaOrigen);
        if (destino == Path.GetFullPath(rutaOrigen))
        {
            return destino;
        }

        File.Copy(rutaOrigen, destino, overwrite: false);
        return destino;
    }

    public static async Task<string> CopiarImagenAsync(
        string rutaOrigen, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rutaOrigen) || !File.Exists(rutaOrigen))
        {
            return rutaOrigen;
        }

        string destino = PrepararDestino(rutaOrigen);
        if (destino == Path.GetFullPath(rutaOrigen))
        {
            return destino;
        }

        await using var origen = new FileStream(
            rutaOrigen, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 81920, useAsync: true);
        await using var salida = new FileStream(
            destino, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize: 81920, useAsync: true);
        await origen.CopyToAsync(salida, ct);
        return destino;
    }

    private static string PrepararDestino(string rutaOrigen)
    {
        Directory.CreateDirectory(_carpeta);
        string destino = Path.GetFullPath(_carpeta);
        string origen = Path.GetFullPath(rutaOrigen);
        if (origen.StartsWith(destino, StringComparison.OrdinalIgnoreCase))
        {
            return origen;
        }

        string extension = Path.GetExtension(origen);
        string nombre = $"img_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}{extension}";
        return Path.Combine(destino, nombre);
    }
}