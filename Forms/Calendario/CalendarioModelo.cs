using System.Globalization;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Forms.Calendario;

/// <summary>Totales de un mes para el resumen del calendario.</summary>
public sealed record ResumenMes(int Partidos, int Goles, int Asistencias, int Victorias, int Empates, int Derrotas)
{
    public override string ToString()
        => $"Partidos: {Partidos} · Goles: {Goles} · Asistencias: {Asistencias}{Environment.NewLine}" +
           $"Victorias: {Victorias} · Empates: {Empates} · Derrotas: {Derrotas}";
}

/// <summary>
/// Lógica pura del calendario mensual: cuadrícula de 6 semanas que empieza
/// en lunes, agrupación por día y textos. Sin dependencias de WinForms.
/// </summary>
public static class CalendarioModelo
{
    public const int Semanas = 6;

    public const int DiasVisibles = Semanas * 7;

    public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-ES");

    /// <summary>Lunes de la semana que contiene el día 1 del mes de <paramref name="mes"/>.</summary>
    public static DateTime PrimerDiaVisible(DateTime mes)
    {
        var primero = new DateTime(mes.Year, mes.Month, 1);
        int desdeLunes = ((int)primero.DayOfWeek + 6) % 7;
        return primero.AddDays(-desdeLunes);
    }

    /// <summary>Los 42 días (6 semanas, lunes a domingo) que muestra la cuadrícula.</summary>
    public static DateTime[] Dias(DateTime mes)
    {
        DateTime inicio = PrimerDiaVisible(mes);
        var dias = new DateTime[DiasVisibles];
        for (int i = 0; i < dias.Length; i++)
        {
            dias[i] = inicio.AddDays(i);
        }
        return dias;
    }

    public static Dictionary<DateTime, List<T>> AgruparPorDia<T>(IEnumerable<T> items, Func<T, DateTime> fecha)
    {
        var grupos = new Dictionary<DateTime, List<T>>();
        foreach (T item in items)
        {
            DateTime dia = fecha(item).Date;
            if (!grupos.TryGetValue(dia, out List<T>? lista))
            {
                grupos[dia] = lista = [];
            }
            lista.Add(item);
        }
        return grupos;
    }

    public static ResumenMes Resumir(IEnumerable<PartidoListItem> partidos, DateTime mes)
    {
        var delMes = partidos.Where(p => p.FechaHora.Year == mes.Year && p.FechaHora.Month == mes.Month).ToList();
        return new ResumenMes(
            delMes.Count,
            delMes.Sum(p => p.Goles),
            delMes.Sum(p => p.Asistencias),
            delMes.Count(p => p.Resultado == ResultadoPartido.Victoria),
            delMes.Count(p => p.Resultado == ResultadoPartido.Empate),
            delMes.Count(p => p.Resultado == ResultadoPartido.Derrota));
    }

    /// <summary>"Diciembre 2026".</summary>
    public static string TituloMes(DateTime mes) => Capitalizar(mes.ToString("MMMM yyyy", Cultura));

    /// <summary>"Lunes 1 de diciembre de 2026".</summary>
    public static string TituloDia(DateTime dia) => Capitalizar(dia.ToString("dddd d 'de' MMMM 'de' yyyy", Cultura));

    /// <summary>Resumen hablado del día para lectores de pantalla.</summary>
    public static string DescribirDia(
        DateTime dia, IReadOnlyCollection<PartidoListItem> partidos, IReadOnlyCollection<LesionListItem> lesiones)
    {
        var partes = new List<string>();
        if (partidos.Count > 0)
        {
            string detalle = string.Join("; ", partidos.Select(p => p.Goles > 0
                ? $"{p.ResultadoTexto}, {p.Goles} {(p.Goles == 1 ? "gol" : "goles")}"
                : p.ResultadoTexto));
            partes.Add($"{partidos.Count} {(partidos.Count == 1 ? "partido" : "partidos")} ({detalle})");
        }
        if (lesiones.Count > 0)
        {
            partes.Add($"{lesiones.Count} {(lesiones.Count == 1 ? "lesión" : "lesiones")}");
        }
        return $"{TituloDia(dia)}: {(partes.Count == 0 ? "sin actividad" : string.Join(", ", partes))}";
    }

    private static string Capitalizar(string texto)
        => texto.Length == 0 ? texto : char.ToUpper(texto[0], Cultura) + texto[1..];
}
