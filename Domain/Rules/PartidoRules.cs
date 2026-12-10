using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Domain.Rules;

public static class PartidoRules
{
    public static int CalcularDiferenciaGol(ResultadoPartido resultado, int diferenciaAbsoluta)
    {
        int valor = Math.Max(0, diferenciaAbsoluta);
        return resultado switch
        {
            ResultadoPartido.Victoria => valor,
            ResultadoPartido.Derrota => -valor,
            _ => 0
        };
    }

    public static int DiferenciaAbsoluta(int golesEquipo, int golesRival)
    {
        if (golesEquipo < 0 || golesRival < 0)
        {
            return 0;
        }

        return Math.Abs(golesEquipo - golesRival);
    }

    public static FranjaHoraria CalcularFranja(DateTime fecha)
    {
        int tardeFin = fecha.Month is >= 4 and <= 8 ? 17 : fecha.Month is 3 or 9 or 10 ? 18 : 19;
        int atardecerFin = tardeFin + 2;

        if (fecha.Hour < 6) return FranjaHoraria.Madrugada;
        if (fecha.Hour < 12) return FranjaHoraria.Manana;
        if (fecha.Hour < 15) return FranjaHoraria.Mediodia;
        if (fecha.Hour < tardeFin) return FranjaHoraria.Tarde;
        if (fecha.Hour < atardecerFin) return FranjaHoraria.Atardecer;
        return FranjaHoraria.Noche;
    }

    public static string CalcularMesAnio(DateTime fecha)
        => fecha.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);

    public static string TextoOConValorPorDefecto(string? valor, string valorPorDefecto)
        => string.IsNullOrWhiteSpace(valor) ? valorPorDefecto : valor.Trim();
}