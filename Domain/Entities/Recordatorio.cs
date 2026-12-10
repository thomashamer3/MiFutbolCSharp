using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using System.ComponentModel;
using System.Globalization;

namespace MiFutbolC.Domain.Entities;

public enum Periodicidad
{
    [Description("Una vez")] UnaVez = 0,

    [Description("Diario")] Diario = 1,

    [Description("Semanal")] Semanal = 2,

    [Description("Mensual")] Mensual = 3
}

public sealed class Recordatorio : IListItem
{
    /// <summary>Temáticas fijas de MiFutbolC; "Otra" admite texto libre.</summary>
    public static readonly IReadOnlyList<string> Tematicas =
        ["Partidos", "Canchas", "Equipos", "Financiamiento", "Torneos", "Bienestar", "Otra"];

    public long Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Nota { get; set; } = "";
    public DateTime Fecha { get; set; } = DateTime.Today;

    /// <summary>HH:mm o vacío (todo el día).</summary>
    public string Hora { get; set; } = "";

    public Periodicidad Periodicidad { get; set; }
    public DateTime? FechaFin { get; set; }
    public string Tematica { get; set; } = "";
    public bool Completado { get; set; }

    public bool Vencido => !Completado && Fecha < DateTime.Today;
    public bool EsHoy => !Completado && Fecha == DateTime.Today;

    /// <summary>Fecha con la hora si la tiene; sin hora cuenta desde el inicio del día.</summary>
    public DateTime FechaHora => TimeSpan.TryParse(Hora, CultureInfo.InvariantCulture, out TimeSpan h) ? Fecha.Add(h) : Fecha;

    public string FechaTexto => Fecha.ToString("dd/MM/yyyy");
    public string HoraTexto => Hora.Length == 0 ? "Todo el día" : Hora;
    public string PeriodicidadTexto => Periodicidad.Descripcion();
    public string FechaFinTexto => FechaFin?.ToString("dd/MM/yyyy") ?? "";
    public string TematicaTexto => Tematica.Length == 0 ? "Otra" : Tematica;
    public string EstadoTexto => Completado ? "Completado" : Vencido ? "Vencido" : EsHoy ? "Hoy" : "Pendiente";
}

/// <summary>Fila de la agenda: un recordatorio o un partido.</summary>
public sealed record AgendaItem(DateTime Fecha, string Tipo, string Titulo, string Detalle, long Id, bool TodoElDia = false)
    : IListItem
{
    public const string TipoRecordatorio = "Recordatorio";
    public const string TipoPartido = "Partido";

    public bool EsPartido => Tipo == TipoPartido;
    public string FechaTexto => TodoElDia ? Fecha.ToString("dd/MM/yyyy") + " (todo el día)" : Fecha.ToString("dd/MM/yyyy HH:mm");
}