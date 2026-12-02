using MiFutbolC.Domain.Resumen;
using MiFutbolC.Forms.Shared;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace MiFutbolC.Forms.Resumen;

/// <summary>
/// Tarjeta PNG del resumen, dibujada con GDI+ y los colores del tema activo. Tiene ancho fijo y
/// alto según el contenido; las fuentes van en píxeles para que no cambie con la escala de pantalla.
/// </summary>
public static class TarjetaResumen
{
    public const int Ancho = 1080;

    private const int Margen = 48;

    private const int Util = Ancho - 2 * Margen;

    private const int AltoEncabezado = 190, AltoIndicador = 150, AltoResultados = 92, AltoGrafico = 290, AltoFila = 42, AltoTitulo = 62;

    /// <summary>Llamar desde el hilo de interfaz: usa los pinceles compartidos de <see cref="Tema"/>.</summary>
    public static Bitmap Crear(DatosResumen d)
    {
        bool vacio = d.Partidos == 0;
        int alto = AltoEncabezado + 110 + (vacio
            ? 100
            : 2 * (AltoIndicador + 16) + AltoResultados + AltoGrafico
              + d.Secciones.Sum(s => AltoTitulo + s.Filas.Count * AltoFila + 18));

        var bmp = new Bitmap(Ancho, alto);
        bmp.SetResolution(96, 96);
        using Graphics g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Tema.Fondo);

        using var normal = Fuente(22);
        using var seccion = Fuente(26, negrita: true);
        using var izquierda = Formato(StringAlignment.Near);
        using var titulo = FuenteQueEntra(g, d.Titulo, 44, 24, Util - 128, negrita: true);
        using var alMedio = Formato(StringAlignment.Near);
        alMedio.LineAlignment = StringAlignment.Center;

        g.FillRectangle(Tema.Pincel(Tema.Acento), 0, 0, Ancho, AltoEncabezado);
        g.DrawImage(AppBrand.Logo, Margen, 43, 104, 104);
        var texto = Tema.Pincel(Tema.TextoSobreAcento);
        g.DrawString(d.Titulo, titulo, texto, new RectangleF(Margen + 128, 44, Util - 128, 60), alMedio);
        g.DrawString(d.Periodo.Texto, seccion, texto, new RectangleF(Margen + 130, 106, Util - 130, 38), izquierda);

        float y = AltoEncabezado + 32;
        if (vacio)
        {
            g.DrawString("Sin partidos en este período.", seccion, Tema.Pincel(Tema.Texto), Margen, y);
        }
        else
        {
            y = DibujarIndicadores(g, d, y);
            y = DibujarResultados(g, d, y, normal);
            y = DibujarGrafico(g, d, y, seccion);
            foreach (SeccionResumen s in d.Secciones)
            {
                y = DibujarSeccion(g, s, y, seccion);
            }
        }

        using var centro = Formato(StringAlignment.Center);
        g.DrawString(d.Pie, normal, Tema.Pincel(Tema.TextoSecundario), new RectangleF(Margen, alto - 62, Util, 34), centro);
        return bmp;
    }

    private static float DibujarIndicadores(Graphics g, DatosResumen d, float y)
    {
        using var etiqueta = Fuente(21, negrita: true);
        using var valor = Fuente(52, negrita: true);
        using var detalle = Fuente(19);
        using var formato = Formato(StringAlignment.Near);
        const float hueco = 16, ancho = (Util - 2 * hueco) / 3f;
        for (int i = 0; i < d.Indicadores.Count; i++)
        {
            IndicadorResumen ind = d.Indicadores[i];
            float x = Margen + i % 3 * (ancho + hueco);
            float yy = y + i / 3 * (AltoIndicador + hueco);
            Caja(g, x, yy, ancho, AltoIndicador);
            g.FillRectangle(Tema.Pincel(Grafico.PaletaSeries[i % 4]), x + 1, yy + 22, 6, AltoIndicador - 44);
            g.DrawString(ind.Etiqueta, etiqueta, Tema.Pincel(Tema.TextoSecundario), new RectangleF(x + 22, yy + 14, ancho - 34, 30), formato);
            g.DrawString(ind.Valor, valor, Tema.Pincel(Tema.Texto), new RectangleF(x + 18, yy + 40, ancho - 30, 68), formato);
            g.DrawString(ind.Detalle, detalle, Tema.Pincel(Tema.TextoSecundario), new RectangleF(x + 22, yy + 110, ancho - 34, 28), formato);
        }
        return y + 2 * (AltoIndicador + hueco);
    }

    private static float DibujarResultados(Graphics g, DatosResumen d, float y, Font normal)
    {
        g.DrawString(d.Resultados, normal, Tema.Pincel(Tema.Texto), Margen - 4, y + 6);
        var barra = new RectangleF(Margen, y + 46, Util, 22);
        int total = d.Victorias + d.Empates + d.Derrotas;
        using GraphicsPath ruta = TarjetaKpi.Redondeado(barra, 11);
        g.FillPath(Tema.Pincel(Tema.SuperficieAlterna), ruta);
        if (total > 0)
        {
            GraphicsState estado = g.Save();
            g.SetClip(ruta);
            float x = barra.Left;
            foreach (var (color, cantidad) in new[]
                     {
                         (Tema.Exito, d.Victorias), (Tema.TextoSecundario, d.Empates), (Tema.Peligro, d.Derrotas)
                     })
            {
                float ancho = barra.Width * cantidad / total;
                g.FillRectangle(Tema.Pincel(color), x, barra.Top, ancho, barra.Height);
                x += ancho;
            }
            g.Restore(estado);
        }
        return y + AltoResultados;
    }

    private static float DibujarGrafico(Graphics g, DatosResumen d, float y, Font seccion)
    {
        using var chica = Fuente(17);
        using var centro = Formato(StringAlignment.Center);
        Caja(g, Margen, y, Util, AltoGrafico - 18);
        g.DrawString(d.TituloGrafico, seccion, Tema.Pincel(Tema.Texto), Margen + 20, y + 14);

        Color[] colores = [Grafico.PaletaSeries[0], Grafico.PaletaSeries[2]];
        string[] nombres = ["Goles", "Asistencias"];
        float leyenda = Margen + Util - 230;
        for (int s = 0; s < 2; s++)
        {
            g.FillEllipse(Tema.Pincel(colores[s]), leyenda, y + 26, 12, 12);
            g.DrawString(nombres[s], chica, Tema.Pincel(Tema.TextoSecundario), leyenda + 16, y + 20);
            leyenda += 90;
        }

        var area = new RectangleF(Margen + 20, y + 82, Util - 40, AltoGrafico - 18 - 82 - 42);
        int max = Math.Max(1, d.Grafico.Max(p => Math.Max(p.Goles, p.Asistencias)));
        float paso = area.Width / d.Grafico.Count;
        float barra = Math.Min(30, paso * 0.36f);
        g.DrawLine(Tema.Lapiz(Tema.Borde, 2), area.Left, area.Bottom, area.Right, area.Bottom);
        for (int i = 0; i < d.Grafico.Count; i++)
        {
            float medio = area.Left + paso * (i + 0.5f);
            int[] valores = [d.Grafico[i].Goles, d.Grafico[i].Asistencias];
            for (int s = 0; s < 2; s++)
            {
                if (valores[s] == 0)
                {
                    continue;
                }

                float alto = area.Height * valores[s] / max;
                float x = medio + (s == 0 ? -barra : 0);
                g.FillRectangle(Tema.Pincel(colores[s]), x, area.Bottom - alto, barra - 2, alto);
                g.DrawString(valores[s].ToString(CultureInfo.InvariantCulture), chica, Tema.Pincel(Tema.TextoSecundario),
                    new RectangleF(x - 20, area.Bottom - alto - 26, barra + 38, 26), centro);
            }
            g.DrawString(d.Grafico[i].Etiqueta, chica, Tema.Pincel(Tema.TextoSecundario),
                new RectangleF(medio - paso / 2, area.Bottom + 6, paso, 28), centro);
        }
        return y + AltoGrafico;
    }

    private static float DibujarSeccion(Graphics g, SeccionResumen s, float y, Font seccion)
    {
        float alto = AltoTitulo + s.Filas.Count * AltoFila;
        Caja(g, Margen, y, Util, alto);
        g.DrawString(s.Titulo, seccion, Tema.Pincel(Tema.Texto), Margen + 20, y + 14);
        using var izquierda = Formato(StringAlignment.Near);
        using var derecha = Formato(StringAlignment.Far);
        izquierda.LineAlignment = derecha.LineAlignment = StringAlignment.Center;
        float yy = y + AltoTitulo - 6;
        foreach (FilaResumen f in s.Filas)
        {
            // Si los dos lados no entran se achica la letra; recién entonces se recorta con puntos suspensivos.
            const float disponible = Util - 56;
            using Font fuente = FuenteQueEntra(g, f.Etiqueta + f.Valor, 22, 15, disponible);
            float etiqueta = Medir(g, f.Etiqueta, fuente);
            float valor = Medir(g, f.Valor, fuente);
            if (etiqueta + valor > disponible)
            {
                etiqueta = Math.Min(etiqueta, Math.Max(disponible / 2, disponible - valor));
                valor = disponible - etiqueta;
            }

            g.DrawString(f.Etiqueta, fuente, Tema.Pincel(Tema.TextoSecundario), new RectangleF(Margen + 20, yy, etiqueta, 32), izquierda);
            g.DrawString(f.Valor, fuente, Tema.Pincel(Tema.Texto), new RectangleF(Margen + Util - 20 - valor, yy, valor, 32), derecha);
            yy += AltoFila;
        }
        return y + alto + 18;
    }

    private static void Caja(Graphics g, float x, float y, float ancho, float alto)
    {
        using GraphicsPath ruta = TarjetaKpi.Redondeado(new RectangleF(x, y, ancho, alto), 14);
        g.FillPath(Tema.Pincel(Tema.Superficie), ruta);
        g.DrawPath(Tema.Lapiz(Tema.Borde, 1.5f), ruta);
    }

    private static float Medir(Graphics g, string texto, Font fuente) => g.MeasureString(texto, fuente).Width + 8;

    private static Font FuenteQueEntra(Graphics g, string texto, float pixeles, float minimo, float ancho, bool negrita = false)
    {
        Font fuente = Fuente(pixeles, negrita);
        // El margen extra cubre el relleno que GDI+ suma a cada lado de los textos.
        while (pixeles > minimo && Medir(g, texto, fuente) + pixeles > ancho)
        {
            fuente.Dispose();
            fuente = Fuente(--pixeles, negrita);
        }
        return fuente;
    }

    private static Font Fuente(float pixeles, bool negrita = false)
        => new(negrita ? "Segoe UI Semibold" : "Segoe UI", pixeles, GraphicsUnit.Pixel);

    private static StringFormat Formato(StringAlignment alineacion) => new()
    {
        Alignment = alineacion,
        Trimming = StringTrimming.EllipsisCharacter,
        FormatFlags = StringFormatFlags.NoWrap
    };
}
