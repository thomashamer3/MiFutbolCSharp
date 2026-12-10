using System.Text;

namespace MiFutbolC.Infrastructure;

public static class Log
{
    private static readonly object Candado = new();

    private static string? _ruta;

    public static void Configurar(string ruta)
    {
        _ruta = ruta;
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
    }

    public static void Info(string mensaje) => Escribir("INFO", mensaje);

    public static void Error(Exception ex, string? contexto = null)
    {
        string mensaje = string.IsNullOrWhiteSpace(contexto)
            ? ex.ToString()
            : $"{contexto}{Environment.NewLine}{ex}";
        Escribir("ERROR", mensaje);
    }

    private static void Escribir(string nivel, string mensaje)
    {
        if (string.IsNullOrWhiteSpace(_ruta))
        {
            return;
        }

        try
        {
            lock (Candado)
            {
                var sb = new StringBuilder();
                sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture));
                sb.Append(" [").Append(nivel).Append("] ");
                sb.AppendLine(mensaje);
                File.AppendAllText(_ruta, sb.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // El registro nunca debe tumbar la aplicación.
        }
    }
}