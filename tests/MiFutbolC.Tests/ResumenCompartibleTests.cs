using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Resumen;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Tests;

public sealed class ResumenCompartibleTests
{
    private static readonly DateTime Ahora = new(2026, 12, 2);

    private static readonly PeriodoResumen Todo = new(TipoPeriodo.Todo);

    private static PartidoListItem P(
        long id, DateTime fecha, int goles = 0, int asistencias = 0, int rendimiento = 0,
        ResultadoPartido resultado = ResultadoPartido.Victoria, string cancha = "Club Norte", string rival = "Los Pibes") => new()
        {
            Id = id,
            FechaHora = fecha,
            Goles = goles,
            Asistencias = asistencias,
            Rendimiento = rendimiento,
            Resultado = resultado,
            Cancha = cancha,
            Rival = rival,
            Camiseta = "Celeste"
        };

    private static readonly PartidoListItem[] Partidos =
    [
        P(1, new(2025, 12, 31, 23, 59, 0), goles: 5, rendimiento: 10),
        P(2, new(2026, 1, 1), goles: 1, resultado: ResultadoPartido.Empate),
        P(3, new(2026, 10, 1), goles: 2, asistencias: 1, rendimiento: 8),
        P(4, new(2026, 10, 31, 23, 59, 0), asistencias: 3, rendimiento: 6, resultado: ResultadoPartido.Derrota)
    ];

    private static DatosResumen Crear(
        PeriodoResumen? periodo = null, SeccionesResumen secciones = SeccionesResumen.Todas, string nombre = "Ana",
        params PartidoListItem[] partidos)
        => ResumenCompartible.Crear(nombre, partidos.Length == 0 ? Partidos : partidos, periodo ?? Todo, secciones, Ahora);

    [Fact]
    public void Periodos_SoloLosQueTienenPartidosDelMasRecienteAlMasAntiguo()
    {
        Assert.Equal(["2026", "2025"], ResumenCompartible.Periodos(Partidos, TipoPeriodo.Anio).Select(p => p.Texto));
        Assert.Equal(
            ["Octubre de 2026", "Enero de 2026", "Diciembre de 2025"],
            ResumenCompartible.Periodos(Partidos, TipoPeriodo.Mes).Select(p => p.Texto));
        Assert.Equal("Todos los partidos", Assert.Single(ResumenCompartible.Periodos([], TipoPeriodo.Todo)).Texto);
        Assert.Empty(ResumenCompartible.Periodos([], TipoPeriodo.Mes));
    }

    [Theory]
    [InlineData(TipoPeriodo.Todo, 4, "resumen_completo")]
    [InlineData(TipoPeriodo.Anio, 3, "resumen_2026")]
    [InlineData(TipoPeriodo.Mes, 2, "resumen_2026-10")]
    public void Crear_FiltraPorPeriodoConBordesIncluidos(TipoPeriodo tipo, int partidos, string archivo)
    {
        PeriodoResumen periodo = ResumenCompartible.Periodos(Partidos, tipo)[0];
        Assert.Equal(partidos, Crear(periodo).Partidos);
        Assert.Equal(archivo, periodo.NombreArchivo);
    }

    [Fact]
    public void Grafico_AnioVaDeEneroADiciembreYMesVaPorPartido()
    {
        var anio = Crear(new(TipoPeriodo.Anio, new(2026, 1, 1))).Grafico;
        Assert.Equal(12, anio.Count);
        Assert.Equal(("ene 26", 1, 0), anio[0]);
        Assert.Equal((2, 4), (anio[9].Goles, anio[9].Asistencias));

        var mes = Crear(new(TipoPeriodo.Mes, new(2026, 10, 1))).Grafico;
        Assert.Equal([("01/10", 2, 1), ("31/10", 0, 3)], mes);
    }

    [Fact]
    public void Texto_IncluyeIndicadoresRachasMejoresPartidosYRecords()
    {
        string texto = ResumenCompartible.Texto(Crear());
        Assert.StartsWith("RESUMEN DE FÚTBOL DE ANA", texto);
        Assert.Contains("• Partidos: 4", texto);
        Assert.Contains("• Goles: 8 (2,00 por partido)", texto);
        Assert.Contains("• Rendimiento: 8,0 (promedio sobre 10)", texto);
        Assert.Contains("• Resultados: Ganados 2 · Empatados 1 · Perdidos 1", texto);
        Assert.Contains("• Partidos seguidos con gol al cierre: 0 (mejor: 3)", texto);
        Assert.Contains("• 1. 31/12/2025 · Club Norte · vs Los Pibes: 5 G · 0 A · 10/10", texto);
        Assert.Contains("• Más goles: 5 · 31/12/2025", texto);
        Assert.Contains("• Cancha más usada: Club Norte (4)", texto);
        Assert.EndsWith("Generado con MiFutbolC# el 02/12/2026", texto);
    }

    [Fact]
    public void Secciones_LoQueNoSeEligeNoAparece()
    {
        var sinNombres = Crear(secciones: SeccionesResumen.Todas & ~SeccionesResumen.Nombres);
        foreach (string salida in new[] { ResumenCompartible.Texto(sinNombres), ResumenCompartible.Html(sinNombres) })
        {
            Assert.DoesNotContain("Club Norte", salida);
            Assert.DoesNotContain("Los Pibes", salida);
            Assert.DoesNotContain("Celeste", salida);
        }
        Assert.Equal(["Rachas", "Mejores partidos", "Récords"], sinNombres.Secciones.Select(s => s.Titulo));
        Assert.Empty(Crear(secciones: SeccionesResumen.Ninguna).Secciones);
        Assert.Equal("Mi resumen de fútbol", Crear(nombre: "  ").Titulo);
    }

    [Fact]
    public void Html_EscapaTodoTextoDelUsuario()
    {
        const string malo = "<script>alert('x')</script>\"><img src=x onerror=alert(1)>&";
        string html = ResumenCompartible.Html(Crear(nombre: malo, partidos: P(1, Ahora, goles: 1, cancha: malo, rival: malo)));
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;alert(&#39;x&#39;)&lt;/script&gt;&quot;&gt;&lt;img src=x onerror=alert(1)&gt;&amp;", html);
    }

    [Fact]
    public void Html_EsAutocontenidoYUsaPuntoDecimalEnElSvg()
    {
        string html = ResumenCompartible.Html(Crear());
        foreach (string externo in new[] { "http:", "https:", "src=", "href=", "url(", "@import", "<script", "<link" })
        {
            Assert.DoesNotContain(externo, html, StringComparison.OrdinalIgnoreCase);
        }
        Assert.StartsWith("<!doctype html>", html);
        Assert.Contains("default-src 'none'", html);
        Assert.EndsWith("</html>", html);
        Assert.Matches("height=\"\\d+\\.\\d+\"", html);
        Assert.DoesNotMatch("(x|y|width|height)=\"\\d+,", html);
    }

    [Fact]
    public void SinPartidos_LasSalidasLoDicenSinFallar()
    {
        var vacio = ResumenCompartible.Crear("Ana", [], Todo, SeccionesResumen.Todas, Ahora);
        Assert.Contains("Sin partidos en este período.", ResumenCompartible.Texto(vacio));
        Assert.Contains("Sin partidos en este período.", ResumenCompartible.Html(vacio));
        Assert.Empty(vacio.Secciones);
    }

    [Fact]
    public void SinCalificarNiResultado_NoMuestraCerosEnganosos()
    {
        var d = Crear(partidos: P(1, Ahora, resultado: ResultadoPartido.NoDefinido, rival: ""));
        Assert.Equal("—", d.Indicadores.Single(i => i.Etiqueta == "Rendimiento").Valor);
        Assert.Equal("1 sin resultado", d.Indicadores[0].Detalle);
        Assert.DoesNotContain(d.Secciones, s => s.Titulo == "Récords");
        Assert.Contains("• 1. 02/12/2026 · Club Norte: 0 G · 0 A", ResumenCompartible.Texto(d));
        Assert.DoesNotContain("svg class=\"barra\"", ResumenCompartible.Html(d));
    }
}