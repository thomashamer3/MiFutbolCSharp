using MiFutbolC.Domain.Estadisticas;
using MiFutbolC.Domain.Records;
using MiFutbolC.Domain.ViewModels;
using System.Globalization;
using System.Net;
using System.Text;

namespace MiFutbolC.Domain.Resumen;

public enum TipoPeriodo
{
    Todo,

    Anio,

    Mes
}

/// <summary>Período del resumen; <see cref="Inicio"/> es el primer día del año o del mes elegido.</summary>
public sealed record PeriodoResumen(TipoPeriodo Tipo, DateTime Inicio = default)
{
    public string Texto => Tipo switch
    {
        TipoPeriodo.Anio => Inicio.Year.ToString(CultureInfo.InvariantCulture),
        TipoPeriodo.Mes => ResumenCompartible.Capitalizar(Inicio.ToString("MMMM 'de' yyyy", ResumenCompartible.Cultura)),
        _ => "Todos los partidos"
    };

    /// <summary>Nombre de archivo sugerido, sin extensión.</summary>
    public string NombreArchivo => Tipo switch
    {
        TipoPeriodo.Anio => $"resumen_{Inicio:yyyy}",
        TipoPeriodo.Mes => $"resumen_{Inicio:yyyy-MM}",
        _ => "resumen_completo"
    };

    public bool Contiene(DateTime fecha)
        => Tipo == TipoPeriodo.Todo
           || (fecha.Year == Inicio.Year && (Tipo == TipoPeriodo.Anio || fecha.Month == Inicio.Month));
}

/// <summary>Lo que el usuario elige compartir además de los indicadores.</summary>
[Flags]
public enum SeccionesResumen
{
    Ninguna = 0,

    Rachas = 1,

    MejoresPartidos = 2,

    Records = 4,

    /// <summary>Nombres de canchas, camisetas y rivales.</summary>
    Nombres = 8,

    Todas = Rachas | MejoresPartidos | Records | Nombres
}

public sealed record IndicadorResumen(string Etiqueta, string Valor, string Detalle);

public sealed record FilaResumen(string Etiqueta, string Valor);

public sealed record SeccionResumen(string Titulo, IReadOnlyList<FilaResumen> Filas);

/// <summary>Contenido ya elegido y redactado; las tres salidas (texto, HTML y tarjeta) solo le dan formato.</summary>
public sealed record DatosResumen(
    string Titulo,
    PeriodoResumen Periodo,
    DateTime Generado,
    int Partidos,
    int Victorias,
    int Empates,
    int Derrotas,
    IReadOnlyList<IndicadorResumen> Indicadores,
    IReadOnlyList<SeccionResumen> Secciones,
    string TituloGrafico,
    IReadOnlyList<(string Etiqueta, int Goles, int Asistencias)> Grafico)
{
    public string Resultados => $"Ganados {Victorias} · Empatados {Empates} · Perdidos {Derrotas}";

    public string Pie => $"Generado con MiFutbolC# el {Generado.ToString("dd/MM/yyyy", ResumenCompartible.Cultura)}";
}

/// <summary>
/// Resumen compartible (opción 22, resumen_compartible.c de MiFutbolC). Todo es cálculo y
/// armado de texto puro: no toca la base, el disco ni la red.
/// </summary>
public static class ResumenCompartible
{
    public const int LargoNombre = 60;

    private const string SinDato = "—";

    internal static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-ES");

    /// <summary>Años o meses con partidos, del más reciente al más antiguo.</summary>
    public static IReadOnlyList<PeriodoResumen> Periodos(IEnumerable<PartidoListItem> partidos, TipoPeriodo tipo)
        => tipo == TipoPeriodo.Todo
            ? [new PeriodoResumen(tipo)]
            : partidos
                .Select(p => new DateTime(p.FechaHora.Year, tipo == TipoPeriodo.Mes ? p.FechaHora.Month : 1, 1))
                .Distinct()
                .OrderDescending()
                .Select(inicio => new PeriodoResumen(tipo, inicio))
                .ToList();

    public static DatosResumen Crear(
        string nombre,
        IEnumerable<PartidoListItem> todos,
        PeriodoResumen periodo,
        SeccionesResumen secciones,
        DateTime ahora)
    {
        var partidos = todos.Where(p => periodo.Contiene(p.FechaHora)).ToList();
        // El gráfico por mes termina en diciembre del año elegido o en el último mes jugado.
        DateTime cierre = periodo.Tipo == TipoPeriodo.Anio
            ? periodo.Inicio.AddMonths(11)
            : partidos.Select(p => p.FechaHora).DefaultIfEmpty(ahora).Max();
        ResumenEstadisticas e = EstadisticasPartidos.Calcular(partidos, cierre);
        ResumenRecords r = RecordsRankings.Calcular(partidos);
        bool porPartido = periodo.Tipo == TipoPeriodo.Mes;

        nombre = nombre.Trim();
        return new DatosResumen(
            nombre.Length == 0 ? "Mi resumen de fútbol" : $"Resumen de fútbol de {nombre}",
            periodo,
            ahora,
            e.Partidos,
            e.Victorias,
            e.Empates,
            e.Derrotas,
            Indicadores(e),
            Secciones(e, r, secciones),
            porPartido ? "Goles y asistencias por partido" : "Goles y asistencias por mes",
            porPartido
                ? e.Ultimos.Select(p => (p.Fecha.ToString("dd/MM", Cultura), p.Goles, p.Asistencias)).ToList()
                : e.PorMes.Select(m => (m.Nombre, m.Goles, m.Asistencias)).ToList());
    }

    private static List<IndicadorResumen> Indicadores(ResumenEstadisticas e) =>
    [
        new("Partidos", e.Partidos.ToString(Cultura), e.SinResultado > 0 ? $"{e.SinResultado} sin resultado" : ""),
        new("Goles", e.Goles.ToString(Cultura), $"{DosDecimales(e.GolesPorPartido)} por partido"),
        new("Asistencias", e.Asistencias.ToString(Cultura), $"{DosDecimales(e.AsistenciasPorPartido)} por partido"),
        new("Victorias", e.Victorias.ToString(Cultura), $"{e.PorcentajeVictorias.ToString("0.#", Cultura)}% de los definidos"),
        new("Goles + asistencias", (e.Goles + e.Asistencias).ToString(Cultura), ""),
        new("Rendimiento", e.RendimientoPromedio > 0 ? e.RendimientoPromedio.ToString("0.0", Cultura) : SinDato,
            e.RendimientoPromedio > 0 ? "promedio sobre 10" : "sin calificar")
    ];

    private static List<SeccionResumen> Secciones(ResumenEstadisticas e, ResumenRecords r, SeccionesResumen elegidas)
    {
        var lista = new List<SeccionResumen>();
        if (e.Partidos == 0)
        {
            return lista;
        }

        bool nombres = elegidas.HasFlag(SeccionesResumen.Nombres);
        if (elegidas.HasFlag(SeccionesResumen.Rachas))
        {
            lista.Add(new("Rachas",
            [
                new("Victorias seguidas al cierre", $"{e.RachaVictoriasActual} (mejor: {e.MejorRachaVictorias})"),
                new("Partidos sin perder al cierre", e.RachaInvictoActual.ToString(Cultura)),
                new("Partidos seguidos con gol al cierre", $"{e.RachaGolesActual} (mejor: {e.MejorRachaGoles})")
            ]));
        }

        if (elegidas.HasFlag(SeccionesResumen.MejoresPartidos))
        {
            lista.Add(new("Mejores partidos", r.Top5
                .Select((p, i) => new FilaResumen(
                    $"{i + 1}. {Partido(p, nombres)}",
                    $"{p.Goles} G · {p.Asistencias} A" + (p.Rendimiento > 0 ? $" · {p.Rendimiento}/10" : "")))
                .ToList()));
        }

        if (elegidas.HasFlag(SeccionesResumen.Records))
        {
            var filas = new List<FilaResumen>();
            AgregarRecord(filas, "Más goles", r.MasGoles, p => p.Goles.ToString(Cultura), nombres);
            AgregarRecord(filas, "Más asistencias", r.MasAsistencias, p => p.Asistencias.ToString(Cultura), nombres);
            AgregarRecord(filas, "Mejor rendimiento", r.MejorRendimiento, p => $"{p.Rendimiento}/10", nombres);
            if (r.MejorRachaGoleadora is { Inicio: { } inicio, Fin: { } fin } racha)
            {
                filas.Add(new("Mejor racha goleadora", $"{racha.Partidos} partido(s), {Fecha(inicio)} – {Fecha(fin)}"));
            }
            if (filas.Count > 0)
            {
                lista.Add(new("Récords", filas));
            }
        }

        if (nombres)
        {
            lista.Add(new("Favoritos",
            [
                new("Cancha más usada", $"{e.PorCancha[0].Nombre} ({e.PorCancha[0].Partidos})"),
                new("Camiseta más usada", $"{e.PorCamiseta[0].Nombre} ({e.PorCamiseta[0].Partidos})")
            ]));
        }
        return lista;
    }

    private static void AgregarRecord(
        List<FilaResumen> filas, string etiqueta, PartidoListItem? partido, Func<PartidoListItem, string> valor, bool nombres)
    {
        if (partido is not null)
        {
            filas.Add(new(etiqueta, $"{valor(partido)} · {Partido(partido, nombres)}"));
        }
    }

    private static string Partido(PartidoListItem p, bool nombres)
        => string.Join(" · ", new[]
        {
            Fecha(p.FechaHora),
            nombres ? p.Cancha : "",
            nombres && !string.IsNullOrWhiteSpace(p.Rival) ? $"vs {p.Rival}" : ""
        }.Where(t => !string.IsNullOrWhiteSpace(t)));

    private static string Fecha(DateTime fecha) => fecha.ToString("dd/MM/yyyy", Cultura);

    private static string DosDecimales(double valor) => valor.ToString("0.00", Cultura);

    internal static string Capitalizar(string texto)
        => texto.Length == 0 ? texto : char.ToUpper(texto[0], Cultura) + texto[1..];

    /// <summary>Texto plano para pegar en un chat o un correo.</summary>
    public static string Texto(DatosResumen d)
    {
        var sb = new StringBuilder();
        sb.AppendLine(d.Titulo.ToUpper(Cultura));
        sb.AppendLine($"Período: {d.Periodo.Texto}");
        sb.AppendLine();
        if (d.Partidos == 0)
        {
            sb.AppendLine("Sin partidos en este período.");
        }
        else
        {
            foreach (IndicadorResumen i in d.Indicadores)
            {
                sb.AppendLine($"• {i.Etiqueta}: {i.Valor}" + (i.Detalle.Length > 0 ? $" ({i.Detalle})" : ""));
            }
            sb.AppendLine($"• Resultados: {d.Resultados}");
            foreach (SeccionResumen s in d.Secciones)
            {
                sb.AppendLine().AppendLine(s.Titulo.ToUpper(Cultura));
                foreach (FilaResumen f in s.Filas)
                {
                    sb.AppendLine($"• {f.Etiqueta}: {f.Valor}");
                }
            }
        }
        return sb.AppendLine().Append(d.Pie).ToString();
    }

    /// <summary>
    /// Página HTML de un solo archivo: estilos y gráficos SVG adentro, sin scripts ni recursos externos
    /// (la CSP además los prohíbe). Todo texto pasa por <see cref="WebUtility.HtmlEncode(string)"/>.
    /// </summary>
    public static string Html(DatosResumen d)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!doctype html>")
            .AppendLine("<html lang=\"es\">")
            .AppendLine("<head>")
            .AppendLine("<meta charset=\"utf-8\">")
            .AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">")
            .AppendLine("<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; style-src 'unsafe-inline'\">")
            .AppendLine($"<title>{H(d.Titulo)} · {H(d.Periodo.Texto)}</title>")
            .AppendLine("<style>").AppendLine(Css).AppendLine("</style>")
            .AppendLine("</head>")
            .AppendLine("<body>")
            .AppendLine("<main>")
            .AppendLine($"<header><h1>{H(d.Titulo)}</h1><p>{H(d.Periodo.Texto)}</p></header>");
        if (d.Partidos == 0)
        {
            sb.AppendLine("<p>Sin partidos en este período.</p>");
        }
        else
        {
            sb.AppendLine("<section class=\"kpis\">");
            foreach (IndicadorResumen i in d.Indicadores)
            {
                sb.AppendLine($"<div class=\"kpi\"><span>{H(i.Etiqueta)}</span><strong>{H(i.Valor)}</strong><small>{H(i.Detalle)}</small></div>");
            }
            sb.AppendLine("</section>");
            sb.AppendLine($"<section><h2>Resultados</h2><p>{H(d.Resultados)}</p>{SvgResultados(d)}</section>");
            sb.AppendLine($"<section><h2>{H(d.TituloGrafico)}</h2><p><i class=\"g\"></i> Goles <i class=\"a\"></i> Asistencias</p>{SvgBarras(d)}</section>");
            foreach (SeccionResumen s in d.Secciones)
            {
                sb.AppendLine($"<section><h2>{H(s.Titulo)}</h2><table>");
                foreach (FilaResumen f in s.Filas)
                {
                    sb.AppendLine($"<tr><th scope=\"row\">{H(f.Etiqueta)}</th><td>{H(f.Valor)}</td></tr>");
                }
                sb.AppendLine("</table></section>");
            }
        }
        return sb.AppendLine($"<footer>{H(d.Pie)}</footer>")
            .AppendLine("</main>").AppendLine("</body>").Append("</html>").ToString();
    }

    private static string H(string texto) => WebUtility.HtmlEncode(texto);

    private static string N(double valor) => valor.ToString("0.##", CultureInfo.InvariantCulture);

    private static string SvgResultados(DatosResumen d)
    {
        int total = d.Victorias + d.Empates + d.Derrotas;
        if (total == 0)
        {
            return "";
        }

        var sb = new StringBuilder("<svg class=\"barra\" viewBox=\"0 0 600 16\" preserveAspectRatio=\"none\" role=\"img\">");
        sb.Append($"<title>{H(d.Resultados)}</title>");
        double x = 0;
        foreach (var (clase, cantidad) in new[] { ("v", d.Victorias), ("e", d.Empates), ("d", d.Derrotas) })
        {
            double ancho = 600.0 * cantidad / total;
            sb.Append($"<rect class=\"{clase}\" x=\"{N(x)}\" y=\"0\" width=\"{N(ancho)}\" height=\"16\"/>");
            x += ancho;
        }
        return sb.Append("</svg>").ToString();
    }

    private static string SvgBarras(DatosResumen d)
    {
        const double ancho = 600, piso = 150, techo = 16;
        int max = Math.Max(1, d.Grafico.Max(g => Math.Max(g.Goles, g.Asistencias)));
        double paso = ancho / d.Grafico.Count;
        double barra = Math.Min(18, paso * 0.36);
        var sb = new StringBuilder("<svg viewBox=\"0 0 600 176\" role=\"img\">");
        sb.Append($"<title>{H(d.TituloGrafico)}</title><line class=\"eje\" x1=\"0\" x2=\"600\" y1=\"{N(piso)}\" y2=\"{N(piso)}\"/>");
        for (int i = 0; i < d.Grafico.Count; i++)
        {
            var (etiqueta, goles, asistencias) = d.Grafico[i];
            double centro = paso * (i + 0.5);
            foreach (var (clase, valor, x) in new[] { ("g", goles, centro - barra), ("a", asistencias, centro) })
            {
                if (valor > 0)
                {
                    double alto = (piso - techo) * valor / max;
                    sb.Append($"<rect class=\"{clase}\" x=\"{N(x)}\" y=\"{N(piso - alto)}\" width=\"{N(barra - 1)}\" height=\"{N(alto)}\"/>");
                    sb.Append($"<text x=\"{N(x + barra / 2)}\" y=\"{N(piso - alto - 3)}\">{valor}</text>");
                }
            }
            sb.Append($"<text x=\"{N(centro)}\" y=\"{N(piso + 16)}\">{H(etiqueta)}</text>");
        }
        return sb.Append("</svg>").ToString();
    }

    private const string Css = """
        :root{color-scheme:light dark;--f:#f4f7fb;--s:#fff;--t:#1e2b3a;--t2:#5b6c7e;--b:#d3dce7;--g:#1769c2;--a:#b8740c;--v:#23854a;--e:#8795a5;--d:#c23b3b}
        @media (prefers-color-scheme:dark){:root{--f:#111a27;--s:#1a2636;--t:#e8eef6;--t2:#a3b3c6;--b:#31425a;--g:#5aa9ff;--a:#ffc457;--v:#4ecb81;--e:#8795a5;--d:#ff7b7b}}
        *{box-sizing:border-box}body{margin:0;background:var(--f);color:var(--t);font:16px/1.5 "Segoe UI",system-ui,sans-serif}
        main{max-width:760px;margin:0 auto;padding:24px 16px;overflow-wrap:anywhere}
        h1{margin:0;font-size:1.7rem;line-height:1.2}header p{margin:4px 0 20px;color:var(--t2)}h2{margin:0 0 6px;font-size:1.05rem}
        section{background:var(--s);border:1px solid var(--b);border-radius:12px;padding:16px;margin-bottom:16px}section p{margin:0 0 10px;color:var(--t2)}
        .kpis{display:grid;grid-template-columns:repeat(auto-fit,minmax(180px,1fr));gap:16px}.kpi span,.kpi small{display:block;color:var(--t2);font-size:.85rem}.kpi strong{font-size:1.9rem;line-height:1.2}
        svg{display:block;width:100%;height:auto}svg.barra{height:16px;border-radius:8px}svg text{fill:var(--t2);font-size:10px;text-anchor:middle}.eje{stroke:var(--b)}
        rect.g{fill:var(--g)}rect.a{fill:var(--a)}rect.v{fill:var(--v)}rect.e{fill:var(--e)}rect.d{fill:var(--d)}
        i{display:inline-block;width:10px;height:10px;border-radius:5px}i.g{background:var(--g)}i.a{background:var(--a);margin-left:10px}
        table{width:100%;border-collapse:collapse}th,td{padding:7px 0;border-top:1px solid var(--b);text-align:left;vertical-align:top}th{font-weight:400;color:var(--t2);padding-right:16px}td{text-align:right}
        footer{color:var(--t2);font-size:.85rem;text-align:center}
        """;
}