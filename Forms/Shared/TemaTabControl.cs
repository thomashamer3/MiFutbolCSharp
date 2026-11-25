namespace MiFutbolC.Forms.Shared;

/// <summary>
/// TabControl que pinta la tira de pestañas con la paleta activa. Se usa
/// dibujo propio para que las pestañas seleccionadas y las inactivas
/// respeten los temas claros y oscuros.
/// </summary>
public sealed class TemaTabControl : TabControl
{
    public TemaTabControl()
    {
        SetStyle(
            ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer,
            true);

        DrawMode = TabDrawMode.OwnerDrawFixed;
        Padding = new Point(14, 6);
        Tag = RolTema.Superficie;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Tema.Superficie);
        base.OnPaint(e);

        if (TabPages.Count == 0)
        {
            return;
        }

        int altoTira = Math.Max(DisplayRectangle.Top, GetTabRect(0).Bottom + 2);
        if (altoTira <= 0)
        {
            return;
        }

        e.Graphics.FillRectangle(Tema.Pincel(Tema.Superficie), 0, 0, Width, altoTira);

        for (int i = 0; i < TabPages.Count; i++)
        {
            Rectangle rect = GetTabRect(i);
            if (rect.Width <= 0 || rect.Height <= 0)
            {
                continue;
            }

            bool seleccionada = SelectedIndex == i;
            Color fondo = seleccionada ? Tema.Acento : Tema.SuperficieAlterna;
            Color texto = seleccionada ? Tema.TextoSobreAcento : Tema.Texto;

            e.Graphics.FillRectangle(Tema.Pincel(fondo), rect);
            e.Graphics.DrawRectangle(
                Tema.Lapiz(Tema.Borde),
                rect.Left, rect.Top, rect.Width - 1, rect.Height - 1);

            TextRenderer.DrawText(
                e.Graphics,
                TabPages[i].Text,
                Font,
                Rectangle.Inflate(rect, -6, 0),
                texto,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        e.Graphics.DrawLine(Tema.Lapiz(Tema.Borde), 0, altoTira - 1, Width, altoTira - 1);
    }
}
