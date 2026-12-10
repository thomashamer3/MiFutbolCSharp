using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace MiFutbolC.Forms.Shared;

public enum TipoGrafico
{
    Barras,

    BarrasHorizontales,

    Linea,

    Dona
}

public sealed record SerieGrafico(string Nombre, IReadOnlyList<double> Valores, Color? Color = null);

/// <summary>
/// Gráfico liviano dibujado con GDI+ que toma los colores del tema activo.
/// Sin dependencias externas: barras agrupadas, barras horizontales, línea con
/// área y dona. Muestra el valor exacto en un tooltip al pasar el mouse.
/// </summary>
public sealed class Grafico : Control
{
    private readonly ToolTip _tooltip = new() { InitialDelay = 150, ReshowDelay = 50 };

    private readonly List<(RectangleF Zona, string Texto)> _zonas = [];

    private IReadOnlyList<string> _etiquetas = [];

    private IReadOnlyList<SerieGrafico> _series = [];

    private string? _tooltipActual;

    private Font? _fuenteTitulo;

    private Font? _fuenteCentro;

    public Grafico()
    {
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor,
            true);
        Font = new Font("Segoe UI", 8.5f);
        MinimumSize = new Size(220, 160);
        AccessibleRole = AccessibleRole.Chart;
        Tema.Cambio += Invalidate;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TipoGrafico Tipo { get; set; } = TipoGrafico.Barras;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Titulo { get; set; } = "";

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string FormatoValor { get; set; } = "0.#";

    /// <summary>Máximo fijo del eje (por ejemplo 10 para el rendimiento); null = automático.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double? Maximo { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string TextoVacio { get; set; } = "Sin datos todavía";

    /// <summary>Colores por categoría (dona y barras de una sola serie).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<Color>? ColoresCategoria { get; set; }

    public static IReadOnlyList<Color> PaletaSeries =>
    [
        Tema.Acento,
        Tema.Exito,
        Tema.Oscuro ? Color.FromArgb(255, 196, 87) : Color.FromArgb(214, 137, 16),
        Tema.Oscuro ? Color.FromArgb(196, 148, 255) : Color.FromArgb(123, 76, 196),
        Tema.Peligro,
        Tema.Oscuro ? Color.FromArgb(77, 208, 225) : Color.FromArgb(0, 131, 143),
        Tema.Oscuro ? Color.FromArgb(255, 138, 196) : Color.FromArgb(194, 24, 91),
        Tema.TextoSecundario
    ];

    public void Establecer(IReadOnlyList<string> etiquetas, params SerieGrafico[] series)
    {
        _etiquetas = etiquetas;
        _series = series;
        AccessibleName = Titulo;
        AccessibleDescription = DescribirDatos();
        Invalidate();
    }

    private string DescribirDatos()
    {
        if (_series.Count == 0 || _etiquetas.Count == 0)
        {
            return TextoVacio;
        }

        return string.Join("; ", _series.Select(s =>
            $"{s.Nombre}: " + string.Join(", ", _etiquetas.Select((e, i) =>
                $"{e} {Formatear(i < s.Valores.Count ? s.Valores[i] : 0)}"))));
    }

    private string Formatear(double valor) => valor.ToString(FormatoValor, CultureInfo.CurrentCulture);

    private Color ColorSerie(int indiceSerie, int indiceCategoria)
    {
        if (_series.Count == 1 && ColoresCategoria is { Count: > 0 } porCategoria)
        {
            return porCategoria[indiceCategoria % porCategoria.Count];
        }

        if (_series.Count == 1 && Tipo == TipoGrafico.Dona)
        {
            return PaletaSeries[indiceCategoria % PaletaSeries.Count];
        }

        return _series[indiceSerie].Color ?? PaletaSeries[indiceSerie % PaletaSeries.Count];
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Tema.Superficie);
        _zonas.Clear();

        var borde = new Rectangle(0, 0, Width - 1, Height - 1);
        g.DrawRectangle(Tema.Lapiz(Tema.Borde), borde);

        _fuenteTitulo ??= new Font(Font.FontFamily, Font.Size + 1.5f, FontStyle.Bold);
        float y = 10;
        if (!string.IsNullOrWhiteSpace(Titulo))
        {
            g.DrawString(Titulo, _fuenteTitulo, Tema.Pincel(Tema.Texto), 12, y);
            y += _fuenteTitulo.GetHeight(g) + 6;
        }

        var area = new RectangleF(12, y, Width - 24, Height - y - 10);
        bool vacio = _etiquetas.Count == 0 || _series.Count == 0 ||
                     _series.All(s => s.Valores.All(v => v == 0));
        if (vacio || area.Width < 40 || area.Height < 30)
        {
            using var formato = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(TextoVacio, Font, Tema.Pincel(Tema.TextoSecundario), area, formato);
            return;
        }

        area = DibujarLeyenda(g, area);
        switch (Tipo)
        {
            case TipoGrafico.Dona:
                DibujarDona(g, area);
                break;

            case TipoGrafico.BarrasHorizontales:
                DibujarBarrasHorizontales(g, area);
                break;

            default:
                DibujarEjes(g, area, Tipo == TipoGrafico.Linea);
                break;
        }
    }

    private RectangleF DibujarLeyenda(Graphics g, RectangleF area)
    {
        if (_series.Count < 2 || Tipo == TipoGrafico.Dona)
        {
            return area;
        }

        float x = area.Right;
        float alto = Font.GetHeight(g);
        for (int i = _series.Count - 1; i >= 0; i--)
        {
            float ancho = g.MeasureString(_series[i].Nombre, Font).Width;
            x -= ancho;
            g.DrawString(_series[i].Nombre, Font, Tema.Pincel(Tema.TextoSecundario), x, area.Top);
            x -= 14;
            g.FillEllipse(Tema.Pincel(ColorSerie(i, 0)), x, area.Top + (alto - 9) / 2, 9, 9);
            x -= 12;
        }

        return RectangleF.FromLTRB(area.Left, area.Top + alto + 6, area.Right, area.Bottom);
    }

    private double MaximoEje()
    {
        double max = Maximo ?? _series.SelectMany(s => s.Valores).DefaultIfEmpty(0).Max();
        if (max <= 0)
        {
            return 1;
        }

        if (Maximo.HasValue)
        {
            return max;
        }

        // Redondeo "agradable" del máximo para que las líneas guía caigan en números limpios.
        double magnitud = Math.Pow(10, Math.Floor(Math.Log10(max)));
        double[] pasos = [1, 2, 2.5, 5, 10];
        return pasos.Select(p => p * magnitud).First(v => v >= max);
    }

    /// <summary>
    /// 5 divisiones si el máximo es múltiplo de 5 (10 → 0,2,4...), si no 4: así el eje muestra números exactos.
    /// Con valores enteros y máximo menor que 4, una división por unidad (sin marcas de 0,5).
    /// </summary>
    public static int LineasGuia(double max, bool enteros)
    {
        if (enteros && max < 4 && max == Math.Floor(max))
        {
            return Math.Max(1, (int)max);
        }

        return Math.Abs(max / 5 - Math.Round(max / 5)) < 1e-9 && Math.Abs(max % 4) > 1e-9 ? 5 : 4;
    }

    private void DibujarEjes(Graphics g, RectangleF area, bool linea)
    {
        double max = MaximoEje();
        float altoTexto = Font.GetHeight(g);
        string textoMax = Formatear(max);
        float margenIzq = Math.Max(g.MeasureString(textoMax, Font).Width, 18) + 6;
        var plot = RectangleF.FromLTRB(area.Left + margenIzq, area.Top + altoTexto / 2, area.Right - 4,
            area.Bottom - altoTexto - 6);
        if (plot.Width <= 10 || plot.Height <= 10)
        {
            return;
        }

        using var formatoDerecha = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        using var guia = new Pen(Tema.Mezclar(Tema.Superficie, Tema.Borde, 0.7)) { DashStyle = DashStyle.Dot };
        int lineasGuia = LineasGuia(max, enteros: !FormatoValor.Contains('.'));
        for (int i = 0; i <= lineasGuia; i++)
        {
            float yy = plot.Bottom - plot.Height * i / lineasGuia;
            g.DrawLine(i == 0 ? Tema.Lapiz(Tema.Borde) : guia, plot.Left, yy, plot.Right, yy);
            g.DrawString((max * i / lineasGuia).ToString("#,0.##", CultureInfo.CurrentCulture), Font, Tema.Pincel(Tema.TextoSecundario),
                new RectangleF(area.Left, yy - altoTexto / 2, margenIzq - 4, altoTexto), formatoDerecha);
        }

        int n = _etiquetas.Count;
        float anchoCategoria = plot.Width / n;
        DibujarEtiquetasX(g, plot, anchoCategoria, altoTexto);

        if (linea)
        {
            DibujarLineas(g, plot, anchoCategoria, max);
            return;
        }

        int series = _series.Count;
        float hueco = anchoCategoria * 0.22f;
        float anchoBarra = Math.Max(2, (anchoCategoria - hueco) / series);
        for (int c = 0; c < n; c++)
        {
            for (int s = 0; s < series; s++)
            {
                double valor = c < _series[s].Valores.Count ? _series[s].Valores[c] : 0;
                float alto = (float)(plot.Height * Math.Clamp(valor / max, 0, 1));
                var barra = new RectangleF(
                    plot.Left + c * anchoCategoria + hueco / 2 + s * anchoBarra,
                    plot.Bottom - alto, Math.Max(1, anchoBarra - 1), alto);
                if (alto > 0)
                {
                    using var ruta = Redondeado(barra, Math.Min(4, anchoBarra / 3), soloArriba: true);
                    g.FillPath(Tema.Pincel(ColorSerie(s, c)), ruta);
                }

                var zona = RectangleF.FromLTRB(barra.Left, plot.Top, barra.Right, plot.Bottom);
                _zonas.Add((zona, $"{_etiquetas[c]} · {_series[s].Nombre}: {Formatear(valor)}"));
            }
        }
    }

    private void DibujarEtiquetasX(Graphics g, RectangleF plot, float anchoCategoria, float altoTexto)
    {
        int n = _etiquetas.Count;
        float anchoMax = _etiquetas.Max(e => g.MeasureString(e, Font).Width) + 6;
        int salto = Math.Max(1, (int)Math.Ceiling(anchoMax / anchoCategoria));
        using var centro = new StringFormat { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        for (int c = 0; c < n; c += salto)
        {
            var celda = new RectangleF(plot.Left + c * anchoCategoria - anchoCategoria * (salto - 1) / 2f,
                plot.Bottom + 4, anchoCategoria * salto, altoTexto + 2);
            g.DrawString(_etiquetas[c], Font, Tema.Pincel(Tema.TextoSecundario), celda, centro);
        }
    }

    private void DibujarLineas(Graphics g, RectangleF plot, float anchoCategoria, double max)
    {
        int n = _etiquetas.Count;
        for (int s = 0; s < _series.Count; s++)
        {
            var puntos = new PointF[n];
            for (int c = 0; c < n; c++)
            {
                double valor = c < _series[s].Valores.Count ? _series[s].Valores[c] : 0;
                puntos[c] = new PointF(
                    plot.Left + anchoCategoria * (c + 0.5f),
                    plot.Bottom - (float)(plot.Height * Math.Clamp(valor / max, 0, 1)));
                _zonas.Add((new RectangleF(puntos[c].X - anchoCategoria / 2, plot.Top, anchoCategoria, plot.Height),
                    $"{_etiquetas[c]} · {_series[s].Nombre}: {Formatear(valor)}"));
            }

            Color color = ColorSerie(s, 0);
            if (_series.Count == 1 && n > 1)
            {
                using var area = new GraphicsPath();
                area.AddLine(puntos[0].X, plot.Bottom, puntos[0].X, puntos[0].Y);
                area.AddLines(puntos);
                area.AddLine(puntos[^1].X, puntos[^1].Y, puntos[^1].X, plot.Bottom);
                using var relleno = new LinearGradientBrush(plot,
                    Color.FromArgb(Tema.Oscuro ? 90 : 70, color), Color.FromArgb(0, color), LinearGradientMode.Vertical);
                g.FillPath(relleno, area);
            }

            if (n > 1)
            {
                using var lapiz = new Pen(color, 2.4f) { LineJoin = LineJoin.Round };
                g.DrawLines(lapiz, puntos);
            }

            foreach (PointF p in puntos)
            {
                g.FillEllipse(Tema.Pincel(Tema.Superficie), p.X - 4, p.Y - 4, 8, 8);
                g.DrawEllipse(Tema.Lapiz(color, 2f), p.X - 4, p.Y - 4, 8, 8);
            }
        }
    }

    private void DibujarBarrasHorizontales(Graphics g, RectangleF area)
    {
        var serie = _series[0];
        double max = MaximoEje();
        int n = _etiquetas.Count;
        float altoFila = Math.Min(30, area.Height / n);
        float anchoEtiqueta = Math.Min(area.Width * 0.38f, _etiquetas.Max(e => g.MeasureString(e, Font).Width) + 8);
        float anchoValor = g.MeasureString(Formatear(max), Font).Width + 8;
        float anchoBarraMax = area.Width - anchoEtiqueta - anchoValor;
        float altoTexto = Font.GetHeight(g);
        using var recorte = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        for (int i = 0; i < n; i++)
        {
            float yy = area.Top + i * altoFila;
            double valor = i < serie.Valores.Count ? serie.Valores[i] : 0;
            float centroY = yy + (altoFila - altoTexto) / 2;
            g.DrawString(_etiquetas[i], Font, Tema.Pincel(Tema.Texto),
                new RectangleF(area.Left, centroY, anchoEtiqueta - 6, altoTexto + 2), recorte);

            float altoBarra = Math.Max(4, altoFila * 0.58f);
            var fondo = new RectangleF(area.Left + anchoEtiqueta, yy + (altoFila - altoBarra) / 2, anchoBarraMax, altoBarra);
            using (var rutaFondo = Redondeado(fondo, altoBarra / 2))
            {
                g.FillPath(Tema.Pincel(Tema.SuperficieAlterna), rutaFondo);
            }

            float ancho = (float)(anchoBarraMax * Math.Clamp(valor / max, 0, 1));
            if (ancho > 0.5f)
            {
                using var ruta = Redondeado(new RectangleF(fondo.Left, fondo.Top, Math.Max(ancho, altoBarra), altoBarra), altoBarra / 2);
                g.FillPath(Tema.Pincel(ColorSerie(0, i)), ruta);
            }

            g.DrawString(Formatear(valor), Font, Tema.Pincel(Tema.TextoSecundario), fondo.Right + 6, centroY);
            _zonas.Add((new RectangleF(area.Left, yy, area.Width, altoFila), $"{_etiquetas[i]}: {Formatear(valor)}"));
        }
    }

    private void DibujarDona(Graphics g, RectangleF area)
    {
        var valores = _series[0].Valores;
        double total = valores.Sum();
        float altoTexto = Font.GetHeight(g);
        float anchoLeyenda = Math.Min(area.Width * 0.48f,
            _etiquetas.Max(e => g.MeasureString(e + " 100% (999)", Font).Width) + 20);
        float diametro = Math.Min(area.Width - anchoLeyenda - 12, area.Height);
        if (diametro < 40)
        {
            return;
        }

        var circulo = new RectangleF(area.Left + 4, area.Top + (area.Height - diametro) / 2, diametro, diametro);
        float grosor = Math.Max(10, diametro * 0.2f);
        var anillo = RectangleF.Inflate(circulo, -grosor / 2, -grosor / 2);
        float inicio = -90;
        for (int i = 0; i < valores.Count; i++)
        {
            if (valores[i] <= 0)
            {
                continue;
            }

            float barrido = (float)(360 * valores[i] / total);
            using var lapiz = new Pen(ColorSerie(0, i), grosor);
            g.DrawArc(lapiz, anillo, inicio, Math.Max(0.5f, barrido - (valores.Count(v => v > 0) > 1 ? 1.2f : 0)));
            inicio += barrido;
        }

        _fuenteCentro ??= new Font(Font.FontFamily, Font.Size + 7f, FontStyle.Bold);
        using var centrado = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(Formatear(total), _fuenteCentro, Tema.Pincel(Tema.Texto), circulo, centrado);
        _zonas.Add((circulo, string.Join("\n", _etiquetas.Select((e, i) => $"{e}: {Formatear(valores[i])}"))));

        float x = circulo.Right + 16;
        float filaAlto = altoTexto + 8;
        float yy = area.Top + Math.Max(0, (area.Height - filaAlto * _etiquetas.Count) / 2);
        for (int i = 0; i < _etiquetas.Count; i++)
        {
            double valor = i < valores.Count ? valores[i] : 0;
            double porcentaje = total == 0 ? 0 : 100 * valor / total;
            g.FillEllipse(Tema.Pincel(ColorSerie(0, i)), x, yy + (altoTexto - 10) / 2, 10, 10);
            g.DrawString($"{_etiquetas[i]}  {porcentaje:0}% ({Formatear(valor)})", Font,
                Tema.Pincel(Tema.Texto), x + 16, yy);
            yy += filaAlto;
        }
    }

    private static GraphicsPath Redondeado(RectangleF r, float radio, bool soloArriba = false)
    {
        var ruta = new GraphicsPath();
        float d = Math.Max(0.1f, Math.Min(radio * 2, Math.Min(r.Width, r.Height)));
        if (d < 1)
        {
            ruta.AddRectangle(r);
            return ruta;
        }

        ruta.AddArc(r.Left, r.Top, d, d, 180, 90);
        ruta.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        if (soloArriba)
        {
            ruta.AddLine(r.Right, r.Bottom, r.Left, r.Bottom);
        }
        else
        {
            ruta.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            ruta.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        }
        ruta.CloseFigure();
        return ruta;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        string? texto = _zonas.FirstOrDefault(z => z.Zona.Contains(e.Location)).Texto;
        if (texto == _tooltipActual)
        {
            return;
        }

        _tooltipActual = texto;
        if (texto is null)
        {
            _tooltip.Hide(this);
        }
        else
        {
            _tooltip.Show(texto, this, e.X + 14, e.Y + 18);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _tooltipActual = null;
        _tooltip.Hide(this);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Tema.Cambio -= Invalidate;
            _tooltip.Dispose();
            _fuenteTitulo?.Dispose();
            _fuenteCentro?.Dispose();
        }

        base.Dispose(disposing);
    }
}