using System.Drawing.Drawing2D;

namespace MiFutbolC.Forms.Shared;

/// <summary>
/// Entrada del menú lateral: número de atajo (como el menú de MiFutbolC) y
/// texto. Dibujado con los colores del tema, con hover y foco visibles.
/// </summary>
public sealed class BotonLateral : Control
{
    private readonly string _atajo;

    private readonly Action _accion;

    private Font? _fuenteNumero;

    private bool _hover;

    public BotonLateral(string atajo, string texto, Action accion)
    {
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        _atajo = atajo;
        _accion = accion;
        Text = texto;
        Font = new Font("Segoe UI", 9.5f);
        Height = 38;
        Margin = new Padding(0, 1, 0, 1);
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
        AccessibleName = texto;
        AccessibleDescription = string.IsNullOrEmpty(atajo) ? "" : $"Atajo: tecla {atajo}";
        Tema.Cambio += Invalidate;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Tema.Superficie);

        bool activo = _hover || Focused;
        if (activo)
        {
            using var ruta = new GraphicsPath();
            var r = new RectangleF(6, 2, Width - 12, Height - 4);
            const float d = 12;
            ruta.AddArc(r.Left, r.Top, d, d, 180, 90);
            ruta.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            ruta.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            ruta.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            ruta.CloseFigure();
            g.FillPath(Tema.Pincel(Tema.Mezclar(Tema.Superficie, Tema.Acento, Tema.Oscuro ? 0.22 : 0.12)), ruta);
            g.FillRectangle(Tema.Pincel(Tema.Acento), 6, 9, 3, Height - 18);
        }

        float centroY = Height / 2f;
        if (!string.IsNullOrEmpty(_atajo))
        {
            _fuenteNumero ??= new Font("Segoe UI Semibold", 8.5f);
            var circulo = new RectangleF(16, centroY - 11, 22, 22);
            g.FillEllipse(Tema.Pincel(activo ? Tema.Acento : Tema.SuperficieAlterna), circulo);
            using var centro = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(_atajo, _fuenteNumero, Tema.Pincel(activo ? Tema.TextoSobreAcento : Tema.TextoSecundario), circulo, centro);
        }

        using var formato = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        g.DrawString(Text, Font, Tema.Pincel(activo ? Tema.Acento : Tema.Texto),
            new RectangleF(48, 0, Width - 54, Height), formato);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        Invalidate();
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

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        _accion();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            e.Handled = true;
            _accion();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Tema.Cambio -= Invalidate;
            _fuenteNumero?.Dispose();
        }

        base.Dispose(disposing);
    }
}
