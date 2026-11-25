using System.Runtime.InteropServices;

namespace MiFutbolC.Forms.Shared;

/// <summary>
/// DateTimePicker que, en temas oscuros, repinta su superficie y su texto
/// para integrarse con la paleta. En temas claros se conserva el control
/// nativo.
/// </summary>
public sealed class TemaDateTimePicker : DateTimePicker
{
    private const int WmPaint = 0x000F;

    public TemaDateTimePicker()
    {
        DoubleBuffered = true;
    }

    protected override void OnValueChanged(EventArgs e)
    {
        base.OnValueChanged(e);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        Invalidate();
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        Invalidate();
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);

        if (m.Msg != WmPaint || !Tema.Oscuro || !IsHandleCreated || IsDisposed)
        {
            return;
        }

        try
        {
            Dibujar();
        }
        catch (ExternalException)
        {
            // La ventana nativa se está cerrando o recreando.
        }
    }

    private void Dibujar()
    {
        using var g = Graphics.FromHwnd(Handle);
        Rectangle r = ClientRectangle;
        if (r.Width < 30 || r.Height < 12)
        {
            return;
        }

        g.FillRectangle(Tema.Pincel(Tema.CampoFondo), r);
        g.DrawRectangle(
            Tema.Lapiz(Focused ? Tema.Acento : Tema.Borde),
            0, 0, r.Width - 1, r.Height - 1);

        int izquierda = 5;
        if (ShowCheckBox)
        {
            double factor = DeviceDpi / 96.0;
            int tamCheck = Math.Max(13, (int)Math.Round(13 * factor));
            int xCheck = Math.Max(4, (int)Math.Round(4 * factor));
            DibujarCheckbox(g, new Rectangle(xCheck, (r.Height - tamCheck) / 2, tamCheck, tamCheck), Checked);
            izquierda = xCheck + tamCheck + 6;
        }

        double escala = DeviceDpi / 96.0;
        int anchoBoton = Math.Max(18, (int)Math.Round((ShowUpDown ? 18 : 22) * escala));
        var zonaTexto = new Rectangle(
            izquierda, 2, Math.Max(0, r.Width - izquierda - anchoBoton - 4), r.Height - 4);

        string texto = TextoFormateado();
        TextRenderer.DrawText(
            g,
            texto,
            Font,
            zonaTexto,
            Enabled ? Tema.Texto : Tema.TextoSecundario,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        var zonaBoton = new Rectangle(r.Width - anchoBoton, 2, anchoBoton - 2, r.Height - 4);
        g.FillRectangle(Tema.Pincel(Tema.SuperficieAlterna), zonaBoton);
        g.DrawRectangle(
            Tema.Lapiz(Tema.Borde),
            zonaBoton.Left, zonaBoton.Top, zonaBoton.Width - 1, zonaBoton.Height - 1);

        SolidBrush pincel = Tema.Pincel(Enabled ? Tema.Texto : Tema.TextoSecundario);
        if (ShowUpDown)
        {
            DibujarFlecha(g, pincel, zonaBoton.Left + zonaBoton.Width / 2,
                zonaBoton.Top + zonaBoton.Height / 2 - 3, arriba: true);
            DibujarFlecha(g, pincel, zonaBoton.Left + zonaBoton.Width / 2,
                zonaBoton.Top + zonaBoton.Height / 2 + 3, arriba: false);
        }
        else
        {
            int cx = zonaBoton.Left + zonaBoton.Width / 2;
            int cy = zonaBoton.Top + zonaBoton.Height / 2;
            Point[] triangulo = [new(cx - 4, cy - 2), new(cx + 4, cy - 2), new(cx, cy + 3)];
            g.FillPolygon(pincel, triangulo);
        }
    }

    private string TextoFormateado()
    {
        try
        {
            return Format switch
            {
                DateTimePickerFormat.Short => Value.ToShortDateString(),
                DateTimePickerFormat.Long => Value.ToLongDateString(),
                DateTimePickerFormat.Time => Value.ToString("HH:mm"),
                DateTimePickerFormat.Custom => string.IsNullOrWhiteSpace(CustomFormat)
                    ? Value.ToString("dd/MM/yyyy HH:mm")
                    : Value.ToString(CustomFormat),
                _ => Value.ToString()
            };
        }
        catch (FormatException)
        {
            return Value.ToString("dd/MM/yyyy HH:mm");
        }
    }

    private static void DibujarCheckbox(Graphics g, Rectangle rect, bool marcado)
    {
        g.FillRectangle(Tema.Pincel(Tema.CampoFondo), rect);
        g.DrawRectangle(Tema.Lapiz(Tema.Borde), rect);

        if (!marcado)
        {
            return;
        }

        Pen lapiz = Tema.Lapiz(Tema.Acento, 2f);
        g.DrawLines(lapiz,
        [
            new Point(rect.Left + 3, rect.Top + rect.Height / 2),
            new Point(rect.Left + 6, rect.Bottom - 4),
            new Point(rect.Right - 3, rect.Top + 4)
        ]);
    }

    private static void DibujarFlecha(Graphics g, Brush pincel, int cx, int cy, bool arriba)
    {
        Point[] puntos = arriba
            ? [new(cx - 4, cy + 2), new(cx + 4, cy + 2), new(cx, cy - 2)]
            : [new(cx - 4, cy - 2), new(cx + 4, cy - 2), new(cx, cy + 2)];
        g.FillPolygon(pincel, puntos);
    }
}
