using MiFutbolC.Forms.Shared;

namespace MiFutbolC.Forms;

/// <summary>
/// Pantalla breve de inicio. Se muestra antes del login mientras se prepara
/// la base, se cargan las preferencias y se aplica el tema guardado, sin
/// bloquear el hilo de interfaz.
/// </summary>
public sealed class SplashForm : ThemedForm
{
    private readonly Label _lblEstado = new()
    {
        AutoSize = true,
        Font = new Font("Segoe UI", 9f),
        ForeColor = Color.DimGray,
        Margin = new Padding(24, 12, 24, 4),
        Tag = RolTema.TextoSecundario
    };

    public SplashForm()
    {
        Text = "Iniciando";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        TopMost = true;
        ClientSize = new Size(500, 210);
        BackColor = Tema.Fondo;

        var encabezado = AppBrand.CrearEncabezado("Preparando la aplicación", 78, 46, 17f);
        encabezado.Margin = new Padding(0);

        var cuerpo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie,
            Padding = new Padding(0)
        };
        cuerpo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cuerpo.Controls.Add(_lblEstado, 0, 0);

        var version = new Label
        {
            Text = "Datos locales · SQLite",
            AutoSize = true,
            ForeColor = Color.DimGray,
            Font = new Font("Segoe UI", 8f),
            Margin = new Padding(24, 0, 24, 14),
            Tag = RolTema.TextoSecundario
        };

        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(encabezado, 0, 0);
        raiz.Controls.Add(cuerpo, 0, 1);
        raiz.Controls.Add(version, 0, 2);
        Controls.Add(raiz);

        ActualizarEstado("Iniciando...");
    }

    public void ActualizarEstado(string texto)
    {
        if (IsDisposed)
        {
            return;
        }

        _lblEstado.Text = texto;
    }
}
