using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace MiFutbolC.Forms.Shared;

/// <summary>
/// Tarjeta de indicador dibujada a mano: título, valor grande, detalle y una
/// franja de color. Toma los colores del tema en cada repintado, así que no
/// necesita roles de tema. Si tiene <see cref="Accion"/>, se comporta como botón.
/// </summary>
public sealed class TarjetaKpi : Control
{
    private Font? _fuenteValor;

    private Font? _fuenteTitulo;

    private bool _hover;

    private string _valor = "—";

    private string _detalle = "";

    public TarjetaKpi(string titulo, Func<Color>? color = null, Action? accion = null)
    {
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable,
            true);
        Titulo = titulo;
        ColorAcento = color ?? (() => Tema.Acento);
        Accion = accion;
        Size = new Size(200, 104);
        Margin = new Padding(8);
        Font = new Font("Segoe UI", 9f);
        TabStop = accion is not null;
        Cursor = accion is null ? Cursors.Default : Cursors.Hand;
        AccessibleRole = accion is null ? AccessibleRole.StaticText : AccessibleRole.PushButton;
        ActualizarAccesible();
        Tema.Cambio += Invalidate;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Titulo { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Color> ColorAcento { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action? Accion { get; set; }

    public void Mostrar(string valor, string detalle = "")
    {
        _valor = valor;
        _detalle = detalle;
        ActualizarAccesible();
        Invalidate();
    }

    private void ActualizarAccesible()
    {
        AccessibleName = $"{Titulo}: {_valor}";
        AccessibleDescription = _detalle;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Parent?.BackColor ?? Tema.Fondo);

        Color acento = ColorAcento();
        var caja = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var ruta = Redondeado(caja, 10))
        {
            Color fondo = _hover ? Tema.Mezclar(Tema.Superficie, acento, Tema.Oscuro ? 0.14 : 0.07) : Tema.Superficie;
            g.FillPath(Tema.Pincel(fondo), ruta);
            g.DrawPath(Tema.Lapiz(Focused ? acento : Tema.Borde, Focused ? 2f : 1f), ruta);
        }

        using (var franja = Redondeado(new RectangleF(0.5f, 10, 5, Height - 20), 2.5f))
        {
            g.FillPath(Tema.Pincel(acento), franja);
        }

        _fuenteTitulo ??= new Font("Segoe UI Semibold", 9f);
        _fuenteValor ??= new Font("Segoe UI Semibold", 24f);
        using var recorte = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        float x = 18, ancho = Width - x - 12;
        g.DrawString(Titulo, _fuenteTitulo, Tema.Pincel(Tema.TextoSecundario), new RectangleF(x, 12, ancho, 20), recorte);
        g.DrawString(_valor, _fuenteValor, Tema.Pincel(Tema.Texto), new RectangleF(x - 3, 30, ancho, 46), recorte);
        string pie = Accion is not null && string.IsNullOrEmpty(_detalle) ? "Abrir →" : _detalle;
        g.DrawString(pie, Font, Tema.Pincel(Accion is not null && string.IsNullOrEmpty(_detalle) ? acento : Tema.TextoSecundario),
            new RectangleF(x, Height - 26, ancho, 18), recorte);
    }

    internal static GraphicsPath Redondeado(RectangleF r, float radio)
    {
        var ruta = new GraphicsPath();
        float d = Math.Min(radio * 2, Math.Min(r.Width, r.Height));
        ruta.AddArc(r.Left, r.Top, d, d, 180, 90);
        ruta.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        ruta.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        ruta.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        ruta.CloseFigure();
        return ruta;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (Accion is not null)
        {
            _hover = true;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        Invalidate();
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Accion?.Invoke();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Accion is not null && e.KeyCode is Keys.Enter or Keys.Space)
        {
            e.Handled = true;
            Accion();
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Tema.Cambio -= Invalidate;
            _fuenteValor?.Dispose();
            _fuenteTitulo?.Dispose();
        }

        base.Dispose(disposing);
    }
}
