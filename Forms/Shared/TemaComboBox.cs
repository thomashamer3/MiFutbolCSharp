using System.Runtime.InteropServices;

namespace MiFutbolC.Forms.Shared;

/// <summary>
/// ComboBox que repinta el botón de despliegue con el color del tema. El
/// área de texto y los elementos ya se dibujan mediante Tema.
/// </summary>
public sealed class TemaComboBox : ComboBox
{
    public TemaComboBox()
    {
        DoubleBuffered = true;
    }

    private const int WmPaint = 0x000F;

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);

        if (m.Msg != WmPaint || !IsHandleCreated || IsDisposed || Width < 40 || Height < 16)
        {
            return;
        }

        if (!Tema.Oscuro)
        {
            return;
        }

        try
        {
            using var g = Graphics.FromHwnd(Handle);
            Rectangle r = ClientRectangle;
            g.FillRectangle(Tema.Pincel(Tema.CampoFondo), r);
            g.DrawRectangle(
                Tema.Lapiz(Focused ? Tema.Acento : Tema.Borde),
                0, 0, r.Width - 1, r.Height - 1);

            int anchoZona = Math.Max(21, (int)Math.Round(23 * DeviceDpi / 96.0));
            var zonaTexto = new Rectangle(6, 2, Math.Max(0, r.Width - anchoZona - 8), r.Height - 4);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                zonaTexto,
                Enabled ? Tema.Texto : Tema.TextoSecundario,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            var zona = new Rectangle(r.Width - anchoZona, 2, anchoZona - 2, r.Height - 4);
            g.FillRectangle(Tema.Pincel(Tema.SuperficieAlterna), zona);
            g.DrawRectangle(
                Tema.Lapiz(Tema.Borde),
                zona.Left, zona.Top, zona.Width - 1, zona.Height - 1);

            int cx = zona.Left + zona.Width / 2;
            int cy = zona.Top + zona.Height / 2;
            Point[] triangulo =
            [
                new(cx - 4, cy - 2),
                new(cx + 4, cy - 2),
                new(cx, cy + 3)
            ];
            g.FillPolygon(
                Tema.Pincel(Enabled ? Tema.Texto : Tema.TextoSecundario),
                triangulo);
        }
        catch (ExternalException)
        {
            // La ventana nativa se está cerrando o recreando.
        }
    }
}
