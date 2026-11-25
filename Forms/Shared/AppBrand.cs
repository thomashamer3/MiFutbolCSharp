using System.Drawing;
using System.Reflection;

namespace MiFutbolC.Forms.Shared;

/// <summary>
/// Identidad visual común de la aplicación: logotipo, icono y encabezado
/// superior izquierdo que se reutiliza en todos los formularios.
/// </summary>
public static class AppBrand
{
    public const string Nombre = "MiFutbolC#";

    private static readonly Lazy<Image> LogoPeresozo = new(CargarLogo);
    private static readonly Lazy<Icon> IconoPerezoso = new(CargarIcono);

    public static Image Logo => LogoPeresozo.Value;

    public static Icon Icono => IconoPerezoso.Value;

    public static Panel CrearEncabezado(
        string? subtitulo = null,
        int alto = 66,
        int tamanoLogo = 40,
        float tamanoTitulo = 15f)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            Height = alto,
            MinimumSize = new Size(0, alto),
            BackColor = Color.White,
            Padding = new Padding(18, 6, 18, 6),
            Tag = RolTema.Superficie
        };

        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, tamanoLogo + 14));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var logo = new PictureBox
        {
            Image = Logo,
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(tamanoLogo, tamanoLogo),
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, 2, 12, 2),
            BackColor = Color.Transparent
        };

        var textos = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0),
            Padding = new Padding(0),
            BackColor = Color.Transparent
        };

        var titulo = new Label
        {
            Text = Nombre,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", tamanoTitulo),
            ForeColor = Color.FromArgb(30, 45, 60),
            Margin = new Padding(0, 0, 0, 0),
            Tag = RolTema.Texto
        };
        textos.Controls.Add(titulo);

        if (!string.IsNullOrWhiteSpace(subtitulo))
        {
            var lblSubtitulo = new Label
            {
                Text = subtitulo,
                AutoSize = true,
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = Color.DimGray,
                Margin = new Padding(1, 2, 0, 0),
                Tag = RolTema.TextoSecundario
            };
            textos.Controls.Add(lblSubtitulo);
        }

        tabla.Controls.Add(logo, 0, 0);
        tabla.Controls.Add(textos, 1, 0);
        panel.Controls.Add(tabla);
        return panel;
    }

    private static Image CargarLogo()
    {
        using Stream? flujo = AbrirRecurso("MiFutbolC.app-logo.png")
            ?? AbrirArchivo("MiFutbolC#.png");
        if (flujo is null)
        {
            var respaldo = new Bitmap(64, 64);
            using var g = Graphics.FromImage(respaldo);
            g.Clear(Color.FromArgb(90, 28, 255));
            using var fuente = new Font("Segoe UI Semibold", 12f);
            TextRenderer.DrawText(g, "C#", fuente, new Rectangle(0, 0, 64, 64),
                Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return respaldo;
        }

        using var original = Image.FromStream(flujo);
        var reducida = new Bitmap(256, 256);
        using (var g = Graphics.FromImage(reducida))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
            g.DrawImage(original, 0, 0, 256, 256);
        }
        return reducida;
    }

    private static Icon CargarIcono()
    {
        using Stream? flujo = AbrirRecurso("MiFutbolC.app.ico")
            ?? AbrirArchivo("MiFutbolC#.ico");
        if (flujo is null)
        {
            return SystemIcons.Application;
        }

        using var icono = new Icon(flujo);
        return (Icon)icono.Clone();
    }

    private static Stream? AbrirRecurso(string nombre)
    {
        try
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(nombre);
        }
        catch
        {
            return null;
        }
    }

    private static Stream? AbrirArchivo(string nombre)
    {
        try
        {
            string ruta = Path.Combine(AppContext.BaseDirectory, nombre);
            return File.Exists(ruta) ? File.OpenRead(ruta) : null;
        }
        catch
        {
            return null;
        }
    }
}
