using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Estadisticas;
using MiFutbolC.Domain.ViewModels;
using System.Globalization;

namespace MiFutbolC.Domain.Carrera;

public sealed record DatosCarrera(
    CarreraIdentidad Identidad,
    IReadOnlyList<HitoCarrera> Hitos,
    IReadOnlyList<PartidoListItem> Partidos,
    IReadOnlyList<LesionListItem> Lesiones)
{
    public static readonly DatosCarrera Vacio = new(new CarreraIdentidad(), [], [], []);
}

/// <summary>Rendimiento null = ningún partido calificado ese año.</summary>
public sealed record AnioCarrera(int Anio, int Partidos, int Victorias, int Goles, int Asistencias, double? Rendimiento);

public sealed record PerfilCarrera(string Etiqueta, string Descripcion, double? Momento)
{
    public string MomentoTexto => Momento switch
    {
        null => "sin datos para comparar",
        > 0.40 => "en alza",
        < -0.40 => "en baja",
        _ => "estable"
    };
}

public sealed record NivelCarrera(int Nivel, string Etapa, int Experiencia, int DesdeNivel, int ProximoNivel)
{
    public int Faltan => ProximoNivel - Experiencia;

    public double Progreso => 100.0 * (Experiencia - DesdeNivel) / (ProximoNivel - DesdeNivel);
}

public sealed record MesCarrera(string Nombre, int Experiencia, int Nivel);

public sealed record EtapaCarrera(string Nombre, int Nivel, DateTime? Alcanzada);

public sealed record LogroCarrera(string Nombre, string Descripcion, int Progreso, int Meta)
{
    public double Porcentaje => 100.0 * Math.Min(Progreso, Meta) / Meta;
}

public sealed record EventoCarrera(DateTime Fecha, string Titulo, string Detalle)
{
    public string FechaTexto => Fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}

public sealed record ResumenCarrera(
    ResumenEstadisticas Totales,
    IReadOnlyList<AnioCarrera> Anios,
    AnioCarrera? MejorAnio,
    int AniosJugando,
    PerfilCarrera Perfil,
    NivelCarrera Nivel,
    IReadOnlyList<EtapaCarrera> Etapas,
    IReadOnlyList<MesCarrera> Meses,
    IReadOnlyList<LogroCarrera> Logros,
    IReadOnlyList<EventoCarrera> Eventos,
    IReadOnlyList<PartidoListItem> Recuerdos,
    PartidoListItem? MejorPartido,
    PartidoListItem? PeorPartido,
    GrupoEstadistico? MejorCamiseta);

/// <summary>
/// Cálculos puros de Carrera (carrera.c) y progresión de nivel a partir de los partidos.
/// El rendimiento 0 significa "sin calificar" y no entra en los promedios.
/// </summary>
public static class AnalisisCarrera
{
    public const int MinimoPartidosCamiseta = 3;

    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-ES");

    /// <summary>Etapas de la carrera y el nivel en que empieza cada una.</summary>
    private static readonly (string Nombre, int Nivel)[] EtapasPorNivel =
        [("Amateur", 1), ("Promesa", 4), ("Titular", 8), ("Figura", 12), ("Leyenda", 18)];

    public static ResumenCarrera Calcular(DatosCarrera d, DateTime hoy)
    {
        var cronologico = d.Partidos.OrderBy(p => p.FechaHora).ThenBy(p => p.Id).ToList();
        var totales = EstadisticasPartidos.Calcular(d.Partidos, hoy);
        var calificados = cronologico.Where(p => p.Rendimiento > 0).ToList();
        var anios = cronologico.GroupBy(p => p.FechaHora.Year).Select(Anio).OrderBy(a => a.Anio).ToList();
        var etapas = Etapas(cronologico);

        return new ResumenCarrera(
            totales,
            anios,
            anios.OrderByDescending(a => a.Goles + a.Asistencias).ThenByDescending(a => a.Partidos).FirstOrDefault(),
            anios.Count == 0 ? 0 : anios[^1].Anio - anios[0].Anio + 1,
            Perfil(cronologico),
            CalcularNivel(cronologico.Sum(Experiencia)),
            etapas,
            Meses(cronologico, hoy),
            Logros(totales, d.Hitos.Count),
            Eventos(d, cronologico, etapas),
            cronologico.Where(p => p.FechaHora.Month == hoy.Month && p.FechaHora.Day == hoy.Day && p.FechaHora.Year < hoy.Year)
                .Reverse().ToList(),
            calificados.OrderByDescending(p => p.Rendimiento).ThenByDescending(p => p.Goles + p.Asistencias)
                .ThenByDescending(p => p.FechaHora).FirstOrDefault(),
            calificados.OrderBy(p => p.Rendimiento).ThenBy(p => p.Goles + p.Asistencias)
                .ThenByDescending(p => p.FechaHora).FirstOrDefault(),
            totales.PorCamiseta.Where(c => c.ConResultado >= MinimoPartidosCamiseta)
                .OrderByDescending(c => c.PorcentajeVictorias).ThenByDescending(c => c.RendimientoPromedio)
                .ThenByDescending(c => c.Partidos).FirstOrDefault());
    }

    /// <summary>10 por jugar, 15 por ganar, 5 por empatar, 10 por gol, 6 por asistencia y el rendimiento (1-10).</summary>
    public static int Experiencia(PartidoListItem p)
        => 10
           + p.Resultado switch { ResultadoPartido.Victoria => 15, ResultadoPartido.Empate => 5, _ => 0 }
           + p.Goles * 10
           + p.Asistencias * 6
           + p.Rendimiento;

    /// <summary>Experiencia total para llegar a un nivel: 0, 100, 300, 600, 1000... (cada nivel pide 100 más que el anterior).</summary>
    public static int ExperienciaDelNivel(int nivel) => 50 * nivel * (nivel - 1);

    public static NivelCarrera CalcularNivel(int experiencia)
    {
        int nivel = 1;
        while (ExperienciaDelNivel(nivel + 1) <= experiencia)
        {
            nivel++;
        }

        return new NivelCarrera(nivel, EtapasPorNivel.Last(e => e.Nivel <= nivel).Nombre, experiencia,
            ExperienciaDelNivel(nivel), ExperienciaDelNivel(nivel + 1));
    }

    private static AnioCarrera Anio(IGrouping<int, PartidoListItem> g)
    {
        var calificados = g.Where(p => p.Rendimiento > 0).ToList();
        return new AnioCarrera(g.Key, g.Count(), g.Count(p => p.Resultado == ResultadoPartido.Victoria),
            g.Sum(p => p.Goles), g.Sum(p => p.Asistencias),
            calificados.Count == 0 ? null : calificados.Average(p => p.Rendimiento));
    }

    /// <summary>Etiquetas y umbrales de perfil_dinamico_definir_etiqueta (carrera.c).</summary>
    public static PerfilCarrera Perfil(IReadOnlyList<PartidoListItem> cronologico)
    {
        if (cronologico.Count == 0)
        {
            return new PerfilCarrera("Sin datos", "Registre partidos para ver su perfil.", null);
        }

        static double Media(IEnumerable<int> valores) => valores.DefaultIfEmpty(0).Average();
        double goles = cronologico.Average(p => p.Goles);
        double asistencias = cronologico.Average(p => p.Asistencias);
        var notas = cronologico.Where(p => p.Rendimiento > 0).Select(p => p.Rendimiento).ToList();
        double rendimiento = Media(notas);
        double animo = Media(cronologico.Where(p => p.EstadoAnimo > 0).Select(p => p.EstadoAnimo));
        double dispersion = notas.Count == 0 ? 0 : notas.Average(n => Math.Abs(n - rendimiento));
        int conResultado = cronologico.Count(p => p.Resultado != ResultadoPartido.NoDefinido);
        double victorias = conResultado == 0 ? 0
            : 100.0 * cronologico.Count(p => p.Resultado == ResultadoPartido.Victoria) / conResultado;

        // Hacen falta 10 partidos calificados: los últimos 5 contra los 5 anteriores.
        double? momento = notas.Count < 10 ? null : notas.TakeLast(5).Average() - notas.SkipLast(5).TakeLast(5).Average();

        var (etiqueta, descripcion) = (goles, asistencias) switch
        {
            ( >= 1.20, < 0.70) => ("Goleador", "Su aporte principal llega por el gol."),
            ( < 0.90, >= 1.00) => ("Asistidor", "Genera juego y habilita mucho a sus compañeros."),
            ( >= 0.60, >= 0.80) => ("Playmaker", "Combina creación y definición."),
            _ when rendimiento >= 7.50 && animo >= 7.00 => ("Equilibrado", "Sostiene un rendimiento alto con buen ánimo."),
            _ when goles + asistencias >= 0.70 && conResultado > 0 && victorias < 45 =>
                ("Guerrero", "Aporta siempre, aunque el equipo no siempre gane."),
            _ when notas.Count < 15 => ("En formación", "Faltan partidos calificados para definir su perfil."),
            _ when dispersion <= 1.20 => ("Regular", "Su rendimiento es parejo de un partido a otro."),
            _ => ("Inconsistente", "Alterna partidos muy buenos con otros flojos.")
        };
        return new PerfilCarrera(etiqueta, descripcion, momento);
    }

    private static List<EtapaCarrera> Etapas(IReadOnlyList<PartidoListItem> cronologico)
    {
        var fechas = new DateTime?[EtapasPorNivel.Length];
        int experiencia = 0;
        foreach (PartidoListItem p in cronologico)
        {
            experiencia += Experiencia(p);
            for (int i = 0; i < fechas.Length; i++)
            {
                if (experiencia >= ExperienciaDelNivel(EtapasPorNivel[i].Nivel))
                {
                    fechas[i] ??= p.FechaHora;
                }
            }
        }
        return EtapasPorNivel.Select((e, i) => new EtapaCarrera(e.Nombre, e.Nivel, fechas[i])).ToList();
    }

    private static List<MesCarrera> Meses(IReadOnlyList<PartidoListItem> cronologico, DateTime hoy)
    {
        var primero = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-11);
        int acumulada = cronologico.Where(p => p.FechaHora < primero).Sum(Experiencia);
        var meses = new List<MesCarrera>();
        for (int i = 0; i < 12; i++)
        {
            DateTime mes = primero.AddMonths(i);
            int delMes = cronologico.Where(p => p.FechaHora >= mes && p.FechaHora < mes.AddMonths(1)).Sum(Experiencia);
            acumulada += delMes;
            meses.Add(new MesCarrera(mes.ToString("MMM yy", Cultura).Replace(".", ""), delMes, CalcularNivel(acumulada).Nivel));
        }
        return meses;
    }

    /// <summary>Logros de mostrar_logros_carrera; los de torneos y temporadas pertenecen a esos módulos.</summary>
    private static List<LogroCarrera> Logros(ResumenEstadisticas r, int hitos) =>
    [
        new("Debut", "Jugar el primer partido", r.Partidos, 1),
        new("Constancia", "Jugar 25 partidos", r.Partidos, 25),
        new("Veterano", "Jugar 100 partidos", r.Partidos, 100),
        new("Goleador", "Convertir 25 goles", r.Goles, 25),
        new("Artillero", "Convertir 100 goles", r.Goles, 100),
        new("Asistidor", "Dar 25 asistencias", r.Asistencias, 25),
        new("Ganador", "Ganar 25 partidos", r.Victorias, 25),
        new("Imparable", "Ganar 5 partidos seguidos", r.MejorRachaVictorias, 5),
        new("Narrador", "Registrar 5 hitos", hitos, 5)
    ];

    private static List<EventoCarrera> Eventos(
        DatosCarrera d, IReadOnlyList<PartidoListItem> cronologico, IReadOnlyList<EtapaCarrera> etapas)
    {
        var eventos = new List<EventoCarrera>();
        void Primero(Func<PartidoListItem, bool> cumple, string titulo)
        {
            if (cronologico.FirstOrDefault(cumple) is { } p)
            {
                eventos.Add(new EventoCarrera(p.FechaHora, titulo, Describir(p)));
            }
        }

        Primero(_ => true, "Debut");
        Primero(p => p.Goles > 0, "Primer gol");
        Primero(p => p.Asistencias > 0, "Primera asistencia");
        Primero(p => p.Resultado == ResultadoPartido.Victoria, "Primera victoria");
        eventos.AddRange(etapas.Where(e => e.Nivel > 1 && e.Alcanzada.HasValue)
            .Select(e => new EventoCarrera(e.Alcanzada!.Value, $"Etapa {e.Nombre}", $"Llegó al nivel {e.Nivel}")));

        var porId = d.Partidos.ToDictionary(p => p.Id);
        eventos.AddRange(d.Hitos.Where(h => porId.ContainsKey(h.PartidoId)).Select(h => new EventoCarrera(
            porId[h.PartidoId].FechaHora, h.Tipo, h.Nota.Length > 0 ? h.Nota : Describir(porId[h.PartidoId]))));
        eventos.AddRange(d.Lesiones.Select(l => new EventoCarrera(l.Fecha, "Lesión",
            string.Join(" - ", new[] { l.Tipo, l.Descripcion }.Where(t => !string.IsNullOrWhiteSpace(t))))));
        return eventos.OrderByDescending(e => e.Fecha).ToList();
    }

    public static string Describir(PartidoListItem p)
        => $"{(string.IsNullOrWhiteSpace(p.Rival) ? "Sin rival" : p.Rival)} · {p.ResultadoTexto} · {p.Goles} G, {p.Asistencias} A";
}
