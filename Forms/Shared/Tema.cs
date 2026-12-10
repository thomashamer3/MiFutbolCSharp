using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace MiFutbolC.Forms.Shared;

/// <summary>Rol semántico que un control cumple dentro del tema visual.</summary>
public enum RolTema
{
    Fondo,

    Superficie,

    SuperficieAlterna,

    Texto,

    TextoSecundario,

    Acento,

    AcentoTexto,

    Borde,

    Peligro,

    Exito,

    Campo,

    BotonPrimario,

    BotonSecundario
}

public sealed record PaletaTema(
    string Nombre,
    bool Oscura,
    Color Fondo,
    Color Superficie,
    Color SuperficieAlterna,
    Color Texto,
    Color TextoSecundario,
    Color Borde,
    Color Acento,
    Color AcentoHover,
    Color TextoSobreAcento,
    Color Peligro,
    Color Exito)
{
    public Color CampoFondo => Oscura ? Tema.Mezclar(Fondo, Superficie, 0.55) : Color.White;

    public Color Seleccion => Tema.Mezclar(Superficie, Acento, Oscura ? 0.42 : 0.28);
}

/// <summary>
/// Administra las paletas claras y oscuras de la aplicación y aplica el tema
/// de forma recursiva a cualquier formulario.
/// </summary>
public static class Tema
{
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? subAppName, string? subIdList);

    private sealed class RolGuardado
    {
        public RolTema Rol;
    }

    private static readonly ConditionalWeakTable<Control, RolGuardado> Roles = new();

    private static readonly Dictionary<int, SolidBrush> Pinceles = [];

    private static readonly Dictionary<(int Color, int Ancho), Pen> Lapices = [];

    private static readonly IReadOnlyList<PaletaTema> Paletas =
    [
        new(
            "Cielo azul", false,
            Color.FromArgb(244, 247, 251), Color.White, Color.FromArgb(233, 240, 248),
            Color.FromArgb(30, 43, 58), Color.FromArgb(91, 108, 126), Color.FromArgb(211, 220, 231),
            Color.FromArgb(25, 118, 210), Color.FromArgb(21, 101, 192), Color.White,
            Color.FromArgb(180, 45, 55), Color.FromArgb(28, 125, 78)),
        new(
            "Verde cancha", false,
            Color.FromArgb(244, 249, 245), Color.White, Color.FromArgb(231, 242, 233),
            Color.FromArgb(27, 46, 34), Color.FromArgb(89, 112, 97), Color.FromArgb(207, 225, 211),
            Color.FromArgb(46, 125, 50), Color.FromArgb(27, 94, 32), Color.White,
            Color.FromArgb(174, 43, 49), Color.FromArgb(28, 125, 78)),
        new(
            "Lavanda", false,
            Color.FromArgb(249, 246, 252), Color.White, Color.FromArgb(241, 234, 248),
            Color.FromArgb(45, 35, 56), Color.FromArgb(113, 97, 132), Color.FromArgb(225, 215, 237),
            Color.FromArgb(106, 63, 181), Color.FromArgb(84, 48, 150), Color.White,
            Color.FromArgb(180, 45, 70), Color.FromArgb(28, 125, 78)),
        new(
            "Arena", false,
            Color.FromArgb(252, 248, 240), Color.FromArgb(255, 253, 248), Color.FromArgb(246, 237, 220),
            Color.FromArgb(51, 42, 27), Color.FromArgb(120, 103, 77), Color.FromArgb(232, 217, 191),
            Color.FromArgb(178, 106, 0), Color.FromArgb(143, 85, 0), Color.White,
            Color.FromArgb(174, 43, 49), Color.FromArgb(28, 125, 78)),
        new(
            "Noche azul", true,
            Color.FromArgb(15, 23, 42), Color.FromArgb(22, 33, 58), Color.FromArgb(30, 44, 73),
            Color.FromArgb(231, 238, 249), Color.FromArgb(159, 176, 199), Color.FromArgb(44, 60, 89),
            Color.FromArgb(76, 154, 255), Color.FromArgb(111, 177, 255), Color.FromArgb(8, 17, 31),
            Color.FromArgb(255, 138, 128), Color.FromArgb(85, 217, 146)),
        new(
            "Bosque oscuro", true,
            Color.FromArgb(15, 26, 21), Color.FromArgb(21, 36, 29), Color.FromArgb(29, 49, 40),
            Color.FromArgb(230, 242, 234), Color.FromArgb(155, 181, 167), Color.FromArgb(42, 65, 54),
            Color.FromArgb(53, 196, 124), Color.FromArgb(85, 217, 146), Color.FromArgb(6, 18, 12),
            Color.FromArgb(255, 138, 128), Color.FromArgb(85, 217, 146)),
        new(
            "Grafito", true,
            Color.FromArgb(20, 21, 24), Color.FromArgb(29, 31, 36), Color.FromArgb(38, 41, 47),
            Color.FromArgb(236, 239, 244), Color.FromArgb(163, 170, 183), Color.FromArgb(51, 55, 64),
            Color.FromArgb(138, 180, 248), Color.FromArgb(169, 200, 255), Color.FromArgb(16, 18, 22),
            Color.FromArgb(255, 138, 128), Color.FromArgb(129, 201, 149)),
        new(
            "Vino", true,
            Color.FromArgb(27, 16, 18), Color.FromArgb(37, 23, 26), Color.FromArgb(50, 32, 36),
            Color.FromArgb(245, 233, 235), Color.FromArgb(192, 162, 168), Color.FromArgb(69, 44, 50),
            Color.FromArgb(224, 108, 122), Color.FromArgb(240, 138, 150), Color.FromArgb(26, 13, 15),
            Color.FromArgb(255, 138, 128), Color.FromArgb(129, 201, 149))
    ];

    private static int _indice;

    public static event Action? Cambio;

    public static IReadOnlyList<PaletaTema> Opciones => Paletas;

    public static PaletaTema Actual => Paletas[Math.Clamp(_indice, 0, Paletas.Count - 1)];

    public static int Indice => Math.Clamp(_indice, 0, Paletas.Count - 1);

    public static bool Oscuro => Actual.Oscura;

    public static Color Fondo => Actual.Fondo;
    public static Color Superficie => Actual.Superficie;
    public static Color SuperficieAlterna => Actual.SuperficieAlterna;
    public static Color Texto => Actual.Texto;
    public static Color TextoSecundario => Actual.TextoSecundario;
    public static Color Borde => Actual.Borde;
    public static Color Acento => Actual.Acento;
    public static Color AcentoHover => Actual.AcentoHover;
    public static Color TextoSobreAcento => Actual.TextoSobreAcento;
    public static Color Peligro => Actual.Peligro;
    public static Color Exito => Actual.Exito;
    public static Color CampoFondo => Actual.CampoFondo;
    public static Color Seleccion => Actual.Seleccion;

    public static void Iniciar(int indice)
    {
        int nuevo = Math.Clamp(indice, 0, Paletas.Count - 1);
        if (nuevo == _indice)
        {
            return;
        }

        _indice = nuevo;
        LimpiarRecursosGraficos();
        Cambio?.Invoke();
    }

    public static SolidBrush Pincel(Color color)
    {
        int clave = color.ToArgb();
        if (!Pinceles.TryGetValue(clave, out SolidBrush? pincel))
        {
            pincel = new SolidBrush(color);
            Pinceles[clave] = pincel;
        }

        return pincel;
    }

    public static Pen Lapiz(Color color, float ancho = 1f)
    {
        var clave = (Color: color.ToArgb(), Ancho: (int)Math.Round(ancho * 10));
        if (!Lapices.TryGetValue(clave, out Pen? lapiz))
        {
            lapiz = new Pen(color, ancho);
            Lapices[clave] = lapiz;
        }

        return lapiz;
    }

    private static void LimpiarRecursosGraficos()
    {
        foreach (SolidBrush pincel in Pinceles.Values)
        {
            pincel.Dispose();
        }
        Pinceles.Clear();

        foreach (Pen lapiz in Lapices.Values)
        {
            lapiz.Dispose();
        }
        Lapices.Clear();
    }

    public static void Cambiar(int indice) => Iniciar(indice);

    public static Color ColorDeRol(RolTema rol) => rol switch
    {
        RolTema.Fondo => Fondo,
        RolTema.Superficie => Superficie,
        RolTema.SuperficieAlterna => SuperficieAlterna,
        RolTema.Texto => Texto,
        RolTema.TextoSecundario => TextoSecundario,
        RolTema.Acento => Acento,
        RolTema.AcentoTexto => TextoSobreAcento,
        RolTema.Borde => Borde,
        RolTema.Peligro => Peligro,
        RolTema.Exito => Exito,
        RolTema.Campo => CampoFondo,
        RolTema.BotonPrimario => Acento,
        RolTema.BotonSecundario => SuperficieAlterna,
        _ => Texto
    };

    public static void Aplicar(Control raiz)
    {
        if (raiz is null || raiz.IsDisposed)
        {
            return;
        }

        raiz.SuspendLayout();
        try
        {
            AplicarRecursivo(raiz);
        }
        finally
        {
            raiz.ResumeLayout(true);
            raiz.Invalidate(true);
        }
    }

    public static void AplicarControl(Control control)
    {
        if (control is null || control.IsDisposed)
        {
            return;
        }

        RolTema rol = ObtenerRol(control);
        if (control is ScrollBar or TextBoxBase { Multiline: true } or ListBox or ScrollableControl { AutoScroll: true })
        {
            AplicarTemaNativo(control);
        }

        switch (control)
        {
            case Form form:
                form.BackColor = Fondo;
                form.ForeColor = Texto;
                break;

            case TabPage pagina:
                pagina.BackColor = Superficie;
                pagina.ForeColor = Texto;
                break;

            case TabControl tabs:
                tabs.BackColor = Superficie;
                tabs.ForeColor = Texto;
                ConfigurarTabs(tabs);
                break;

            case DataGridView grid:
                ConfigurarGrid(grid);
                break;

            case Button boton:
                ConfigurarBoton(boton, rol);
                break;

            case TextBoxBase texto:
                texto.BackColor = CampoFondo;
                texto.ForeColor = Texto;
                texto.BorderStyle = BorderStyle.FixedSingle;
                break;

            case ComboBox combo:
                ConfigurarCombo(combo);
                break;

            case NumericUpDown numero:
                numero.BackColor = CampoFondo;
                numero.ForeColor = Texto;
                numero.BorderStyle = BorderStyle.FixedSingle;
                break;

            case DateTimePicker fecha:
                fecha.ForeColor = Texto;
                fecha.CalendarMonthBackground = CampoFondo;
                fecha.CalendarForeColor = Texto;
                fecha.CalendarTitleBackColor = Acento;
                fecha.CalendarTitleForeColor = TextoSobreAcento;
                fecha.CalendarTrailingForeColor = TextoSecundario;
                AplicarTemaNativo(fecha);
                break;

            case CheckedListBox lista:
                lista.BackColor = CampoFondo;
                lista.ForeColor = Texto;
                lista.BorderStyle = BorderStyle.FixedSingle;
                break;

            case ListBox lista:
                lista.BackColor = CampoFondo;
                lista.ForeColor = Texto;
                lista.BorderStyle = BorderStyle.FixedSingle;
                break;

            case CheckBox check:
                check.ForeColor = Texto;
                check.BackColor = FondoDePadre(check);
                break;

            case RadioButton radio:
                radio.ForeColor = Texto;
                radio.BackColor = FondoDePadre(radio);
                break;

            case LinkLabel enlace:
                enlace.LinkColor = Acento;
                enlace.ActiveLinkColor = AcentoHover;
                enlace.VisitedLinkColor = Acento;
                enlace.ForeColor = Acento;
                enlace.BackColor = Color.Transparent;
                break;

            case Label etiqueta:
                etiqueta.ForeColor = ColorDeRol(rol);
                etiqueta.BackColor = Color.Transparent;
                break;

            case PictureBox imagen:
                imagen.BackColor = Color.Transparent;
                break;

            case MenuStrip menu:
                ConfigurarToolStrip(menu);
                break;

            case StatusStrip estado:
                ConfigurarToolStrip(estado);
                break;

            case ToolStrip barra:
                ConfigurarToolStrip(barra);
                break;

            case TableLayoutPanel tabla:
                tabla.BackColor = ColorDeRol(rol);
                tabla.ForeColor = Texto;
                break;

            case FlowLayoutPanel flujo:
                flujo.BackColor = ColorDeRol(rol);
                flujo.ForeColor = Texto;
                break;

            case Panel panel:
                panel.BackColor = ColorDeRol(rol);
                panel.ForeColor = Texto;
                break;

            case GroupBox grupo:
                grupo.BackColor = ColorDeRol(rol);
                grupo.ForeColor = Texto;
                break;

            case UserControl usuario:
                usuario.BackColor = ColorDeRol(rol);
                usuario.ForeColor = Texto;
                break;

            case SplitContainer divisor:
                divisor.BackColor = Borde;
                break;

            default:
                control.ForeColor = Texto;
                break;
        }
    }

    private static void AplicarRecursivo(Control control)
    {
        bool suspendido = control.Controls.Count > 0;
        if (suspendido)
        {
            control.SuspendLayout();
        }

        try
        {
            AplicarControl(control);
            foreach (Control hijo in control.Controls)
            {
                AplicarRecursivo(hijo);
            }
        }
        finally
        {
            if (suspendido)
            {
                control.ResumeLayout(false);
            }
        }
    }

    private static RolTema ObtenerRol(Control control)
    {
        if (control.Tag is RolTema explicito)
        {
            return explicito;
        }

        if (Roles.TryGetValue(control, out RolGuardado? guardado))
        {
            return guardado.Rol;
        }

        RolTema inferido = InferirRol(control);
        Roles.AddOrUpdate(control, new RolGuardado { Rol = inferido });
        return inferido;
    }

    private static RolTema InferirRol(Control control)
    {
        switch (control)
        {
            case Form:
                return RolTema.Fondo;

            case LinkLabel:
                return RolTema.Acento;

            case Label etiqueta:
                return InferirRolTexto(etiqueta.ForeColor, esEtiqueta: true);

            case Button:
                return ColorEsAcento(control.BackColor) ? RolTema.BotonPrimario : RolTema.BotonSecundario;

            case TextBoxBase:
            case ComboBox:
            case NumericUpDown:
            case DateTimePicker:
            case CheckedListBox:
            case ListBox:
                return RolTema.Campo;

            case DataGridView:
                return RolTema.Superficie;

            case MenuStrip:
            case StatusStrip:
            case ToolStrip:
                return RolTema.Superficie;

            case CheckBox:
            case RadioButton:
            case PictureBox:
                return RolTema.Texto;

            case TableLayoutPanel:
            case FlowLayoutPanel:
            case TabPage:
            case Panel:
            case TabControl:
            case GroupBox:
            case UserControl:
                {
                    Color fondo = control.BackColor;
                    if (fondo == Fondo || fondo == Color.FromArgb(245, 247, 250))
                    {
                        return RolTema.Fondo;
                    }
                    return RolTema.Superficie;
                }

            default:
                return RolTema.Texto;
        }
    }

    private static RolTema InferirRolTexto(Color color, bool esEtiqueta)
    {
        if (ColorEsPeligro(color))
        {
            return RolTema.Peligro;
        }

        if (ColorEsAcento(color))
        {
            return RolTema.Acento;
        }

        if (color == Color.White || color == Color.FromArgb(255, 255, 255))
        {
            return RolTema.AcentoTexto;
        }

        if (EsGrisSecundario(color))
        {
            return RolTema.TextoSecundario;
        }

        return RolTema.Texto;
    }

    private static bool ColorEsAcento(Color color)
    {
        Color acento = Acento;
        return color.A > 0
            && Math.Abs(color.R - acento.R) <= 3
            && Math.Abs(color.G - acento.G) <= 3
            && Math.Abs(color.B - acento.B) <= 3;
    }

    private static bool ColorEsPeligro(Color color)
    {
        if (color == Color.Firebrick || color == Color.DarkRed || color == Color.Red)
        {
            return true;
        }

        Color peligro = Peligro;
        return color.A > 0
            && Math.Abs(color.R - peligro.R) <= 12
            && Math.Abs(color.G - peligro.G) <= 12
            && Math.Abs(color.B - peligro.B) <= 12;
    }

    private static bool EsGrisSecundario(Color color)
    {
        if (color == Color.DimGray || color == Color.Gray)
        {
            return true;
        }

        int max = Math.Max(color.R, Math.Max(color.G, color.B));
        int min = Math.Min(color.R, Math.Min(color.G, color.B));
        int promedio = (color.R + color.G + color.B) / 3;
        return max - min <= 34 && promedio is >= 65 and <= 185;
    }

    private static Color FondoDePadre(Control control)
    {
        Color fondo = control.Parent?.BackColor ?? Superficie;
        return fondo.A == 0 ? Superficie : fondo;
    }

    private static void ConfigurarBoton(Button boton, RolTema rol)
    {
        bool primario = rol == RolTema.BotonPrimario;
        boton.UseVisualStyleBackColor = false;
        boton.FlatStyle = FlatStyle.Flat;
        boton.FlatAppearance.BorderSize = 1;
        if (primario)
        {
            boton.BackColor = Acento;
            boton.ForeColor = TextoSobreAcento;
            boton.FlatAppearance.BorderColor = AcentoHover;
            boton.FlatAppearance.MouseOverBackColor = AcentoHover;
            boton.FlatAppearance.MouseDownBackColor = AcentoHover;
        }
        else
        {
            boton.BackColor = SuperficieAlterna;
            boton.ForeColor = Texto;
            boton.FlatAppearance.BorderColor = Borde;
            boton.FlatAppearance.MouseOverBackColor = Mezclar(SuperficieAlterna, Acento, 0.12);
            boton.FlatAppearance.MouseDownBackColor = Mezclar(SuperficieAlterna, Acento, 0.2);
        }
    }

    private static void ConfigurarCombo(ComboBox combo)
    {
        combo.BackColor = CampoFondo;
        combo.ForeColor = Texto;
        combo.FlatStyle = FlatStyle.Flat;
        if (combo.DrawMode != DrawMode.OwnerDrawFixed)
        {
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.ItemHeight = Math.Max(18, combo.Font.Height + 4);
        }

        combo.DrawItem -= DibujarCombo;
        combo.DrawItem += DibujarCombo;
        AplicarTemaNativo(combo);
    }

    private static void AlCrearHandle(object? sender, EventArgs e) => AplicarTemaNativo((Control)sender!);

    private static void AplicarTemaNativo(Control control)
    {
        control.HandleCreated -= AlCrearHandle;
        control.HandleCreated += AlCrearHandle;
        if (!control.IsHandleCreated)
        {
            return;
        }

        try
        {
            _ = SetWindowTheme(control.Handle, Oscuro ? "DarkMode_Explorer" : "Explorer", null);
        }
        catch (DllNotFoundException)
        {
            // uxtheme no está disponible en versiones muy antiguas.
        }
        catch (EntryPointNotFoundException)
        {
            // La versión de Windows no expone SetWindowTheme.
        }
    }

    private static void DibujarCombo(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ComboBox combo)
        {
            return;
        }

        e.DrawBackground();
        if (e.Index >= 0 && e.Index < combo.Items.Count)
        {
            bool seleccionado = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color fondo = seleccionado ? Seleccion : CampoFondo;
            e.Graphics.FillRectangle(Tema.Pincel(fondo), e.Bounds);

            string texto = combo.GetItemText(combo.Items[e.Index]) ?? "";
            TextRenderer.DrawText(
                e.Graphics,
                texto,
                e.Font ?? combo.Font,
                Rectangle.Inflate(e.Bounds, -3, 0),
                Texto,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            e.DrawFocusRectangle();
        }
        else
        {
            e.Graphics.FillRectangle(Tema.Pincel(CampoFondo), e.Bounds);
            TextRenderer.DrawText(
                e.Graphics,
                combo.Text,
                combo.Font,
                Rectangle.Inflate(e.Bounds, -3, 0),
                Texto,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private static void ConfigurarGrid(DataGridView grid)
    {
        grid.BackgroundColor = Superficie;
        grid.ForeColor = Texto;
        grid.GridColor = Borde;
        grid.BorderStyle = BorderStyle.None;
        grid.EnableHeadersVisualStyles = false;

        grid.ColumnHeadersDefaultCellStyle.BackColor = SuperficieAlterna;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Texto;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = SuperficieAlterna;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Texto;

        grid.RowHeadersDefaultCellStyle.BackColor = Superficie;
        grid.RowHeadersDefaultCellStyle.ForeColor = Texto;

        grid.DefaultCellStyle.BackColor = Superficie;
        grid.DefaultCellStyle.ForeColor = Texto;
        grid.DefaultCellStyle.SelectionBackColor = Seleccion;
        grid.DefaultCellStyle.SelectionForeColor = Texto;
        grid.AlternatingRowsDefaultCellStyle.BackColor = SuperficieAlterna;
        grid.AlternatingRowsDefaultCellStyle.ForeColor = Texto;
        grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Seleccion;
        grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = Texto;
    }

    private static void ConfigurarTabs(TabControl tabs)
    {
        if (tabs.DrawMode != TabDrawMode.OwnerDrawFixed)
        {
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.Padding = new Point(14, 6);
        }

        if (tabs is not TemaTabControl)
        {
            tabs.DrawItem -= DibujarPestana;
            tabs.DrawItem += DibujarPestana;
        }
    }

    internal static void DibujarPestana(object? sender, DrawItemEventArgs e)
    {
        if (sender is not TabControl tabs || e.Index < 0 || e.Index >= tabs.TabPages.Count)
        {
            return;
        }

        Rectangle rect = tabs.GetTabRect(e.Index);
        bool seleccionada = tabs.SelectedIndex == e.Index;
        Color fondo = seleccionada ? Acento : SuperficieAlterna;
        Color texto = seleccionada ? TextoSobreAcento : Texto;
        Color borde = Borde;

        e.Graphics.FillRectangle(Pincel(fondo), rect);
        e.Graphics.DrawRectangle(Lapiz(borde), rect.Left, rect.Top, rect.Width - 1, rect.Height - 1);

        TextRenderer.DrawText(
            e.Graphics,
            tabs.TabPages[e.Index].Text,
            e.Font ?? tabs.Font,
            rect,
            texto,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private static void ConfigurarToolStrip(ToolStrip barra)
    {
        barra.BackColor = Superficie;
        barra.ForeColor = Texto;
        barra.RenderMode = ToolStripRenderMode.Professional;
        barra.Renderer = new ToolStripProfessionalRenderer(new TablaColoresTema());

        foreach (ToolStripItem item in barra.Items)
        {
            ConfigurarItemToolStrip(item);
        }
    }

    private static void ConfigurarItemToolStrip(ToolStripItem item)
    {
        if (item is ToolStripSeparator)
        {
            return;
        }

        RolTema rol = item.Tag is RolTema explicito
            ? explicito
            : EsGrisSecundario(item.ForeColor) || item.ForeColor == Color.DimGray
                ? RolTema.TextoSecundario
                : RolTema.Texto;
        item.ForeColor = ColorDeRol(rol);

        if (item is ToolStripDropDownItem desplegable)
        {
            foreach (ToolStripItem hijo in desplegable.DropDownItems)
            {
                ConfigurarItemToolStrip(hijo);
            }
        }
    }

    public static Color Mezclar(Color a, Color b, double proporcion)
    {
        double t = Math.Clamp(proporcion, 0d, 1d);
        return Color.FromArgb(
            (int)Math.Round(a.R + (b.R - a.R) * t),
            (int)Math.Round(a.G + (b.G - a.G) * t),
            (int)Math.Round(a.B + (b.B - a.B) * t));
    }

    private sealed class TablaColoresTema : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Superficie;
        public override Color ImageMarginGradientBegin => Superficie;
        public override Color ImageMarginGradientMiddle => Superficie;
        public override Color ImageMarginGradientEnd => Superficie;
        public override Color MenuBorder => Borde;
        public override Color MenuItemBorder => Acento;
        public override Color MenuItemSelected => Mezclar(Superficie, Acento, 0.2);
        public override Color MenuItemSelectedGradientBegin => Mezclar(Superficie, Acento, 0.2);
        public override Color MenuItemSelectedGradientEnd => Mezclar(Superficie, Acento, 0.2);
        public override Color MenuItemPressedGradientBegin => SuperficieAlterna;
        public override Color MenuItemPressedGradientEnd => SuperficieAlterna;
        public override Color ButtonSelectedHighlight => Mezclar(Superficie, Acento, 0.2);
        public override Color ButtonSelectedBorder => Acento;
        public override Color ButtonSelectedGradientBegin => Mezclar(Superficie, Acento, 0.2);
        public override Color ButtonSelectedGradientEnd => Mezclar(Superficie, Acento, 0.2);
        public override Color ButtonPressedGradientBegin => SuperficieAlterna;
        public override Color ButtonPressedGradientEnd => SuperficieAlterna;
        public override Color ButtonCheckedGradientBegin => Mezclar(Superficie, Acento, 0.25);
        public override Color ButtonCheckedGradientEnd => Mezclar(Superficie, Acento, 0.25);
        public override Color CheckBackground => Acento;
        public override Color CheckSelectedBackground => AcentoHover;
        public override Color CheckPressedBackground => AcentoHover;
        public override Color SeparatorDark => Borde;
        public override Color SeparatorLight => Borde;
        public override Color StatusStripGradientBegin => Superficie;
        public override Color StatusStripGradientEnd => Superficie;
        public override Color ToolStripGradientBegin => Superficie;
        public override Color ToolStripGradientMiddle => Superficie;
        public override Color ToolStripGradientEnd => Superficie;
        public override Color ToolStripBorder => Borde;
        public override Color ToolStripContentPanelGradientBegin => Superficie;
        public override Color ToolStripContentPanelGradientEnd => Superficie;
        public override Color GripDark => Borde;
        public override Color GripLight => SuperficieAlterna;
        public override Color OverflowButtonGradientBegin => Superficie;
        public override Color OverflowButtonGradientMiddle => Superficie;
        public override Color OverflowButtonGradientEnd => Superficie;
    }
}