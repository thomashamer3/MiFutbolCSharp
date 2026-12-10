using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace MiFutbolC.Forms.Ajustes;

/// <summary>Ajustes (opción 24 de MiFutbolC): tema con vista previa y datos (exportar, carpeta).</summary>
public sealed class AjustesForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly List<MuestraTema> _muestras = [];

    private readonly Label _lblEstado = UiHelper.Etiqueta("");

    public AjustesForm(AppServices servicios)
    {
        _servicios = servicios;
        Text = "Ajustes";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(720, 520);
        ClientSize = new Size(860, 620);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        var paletas = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(12, 4, 12, 4),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        for (int i = 0; i < Tema.Opciones.Count; i++)
        {
            int indice = i;
            var muestra = new MuestraTema(Tema.Opciones[i], () => _ = ElegirTemaAsync(indice));
            _muestras.Add(muestra);
            paletas.Controls.Add(muestra);
        }

        var btnExportar = UiHelper.Boton("Exportar todo (JSON)...", primario: true);
        btnExportar.Click += async (_, _) => await ExportarAsync();
        var btnCarpeta = UiHelper.Boton("Abrir carpeta de datos");
        btnCarpeta.Click += (_, _) => AbrirCarpeta();
        var datos = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(12, 0, 12, 4),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        datos.Controls.AddRange([btnExportar, btnCarpeta]);
        _lblEstado.Margin = new Padding(10, 10, 3, 3);
        _lblEstado.Tag = RolTema.TextoSecundario;
        datos.Controls.Add(_lblEstado);

        var btnCerrar = UiHelper.Boton("Cerrar");
        btnCerrar.DialogResult = DialogResult.Cancel;
        CancelButton = btnCerrar;

        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(AppBrand.CrearEncabezado("Ajustes de la aplicación", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(Seccion("Tema: elija una paleta (se aplica al instante y se guarda)"), 0, 1);
        raiz.Controls.Add(paletas, 0, 2);
        raiz.Controls.Add(Seccion("Datos"), 0, 3);
        raiz.Controls.Add(datos, 0, 4);
        raiz.Controls.Add(UiHelper.PanelAcciones(new Label(), btnCerrar), 0, 5);
        Controls.Add(raiz);
    }

    private static Label Seccion(string texto)
    {
        Label lbl = UiHelper.Separador(texto);
        lbl.Margin = new Padding(18, 12, 3, 6);
        return lbl;
    }

    private async Task ElegirTemaAsync(int indice)
    {
        Tema.Cambiar(indice);
        foreach (MuestraTema muestra in _muestras)
        {
            muestra.Invalidate();
        }

        try
        {
            await AsyncBackground.EjecutarAsync(() => _servicios.Settings.GuardarIndiceTemaAsync(indice));
            _lblEstado.Text = $"Tema guardado: {Tema.Actual.Nombre}";
        }
        catch (Exception ex)
        {
            Log.Error(ex, "guardar el tema");
            _lblEstado.Text = "No se pudo guardar el tema.";
        }
    }

    private async Task ExportarAsync()
    {
        using var dialogo = new SaveFileDialog
        {
            Title = "Exportar todo",
            Filter = "JSON (*.json)|*.json",
            FileName = $"mifutbolcsharp_{DateTime.Now:yyyyMMdd_HHmm}.json",
            DefaultExt = "json",
            AddExtension = true
        };
        if (dialogo.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        string destino = dialogo.FileName;
        try
        {
            UseWaitCursor = true;
            int total = await AsyncBackground.EjecutarAsync(() => _servicios.Exportacion.ExportarJsonAsync(destino));
            _lblEstado.Text = $"Exportados {total} registro(s).";
            UiHelper.Informar(this, $"Se exportaron {total} registro(s) a:\n{destino}");
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "exportar los datos");
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private void AbrirCarpeta()
    {
        try
        {
            Process.Start(new ProcessStartInfo(_servicios.Paths.RootPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "abrir la carpeta de datos");
        }
    }

    /// <summary>Miniatura de una paleta: fondo, superficie, acento y texto, con el nombre.</summary>
    private sealed class MuestraTema : Control
    {
        private readonly PaletaTema _paleta;

        private readonly Action _elegir;

        private bool _hover;

        public MuestraTema(PaletaTema paleta, Action elegir)
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.Selectable, true);
            _paleta = paleta;
            _elegir = elegir;
            Size = new Size(184, 122);
            Margin = new Padding(6);
            Cursor = Cursors.Hand;
            TabStop = true;
            Font = new Font("Segoe UI Semibold", 9f);
            AccessibleRole = AccessibleRole.RadioButton;
            AccessibleName = $"Tema {paleta.Nombre}" + (paleta.Oscura ? " (oscuro)" : " (claro)");
        }

        private bool Seleccionada => ReferenceEquals(Tema.Actual, _paleta);

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Tema.Fondo);
            PaletaTema p = _paleta;

            var caja = new Rectangle(2, 2, Width - 5, Height - 5);
            g.FillRectangle(Tema.Pincel(p.Fondo), caja);
            // Ventana en miniatura: barra de superficie, tarjeta y botón de acento.
            g.FillRectangle(Tema.Pincel(p.Superficie), caja.Left, caja.Top, caja.Width, 18);
            g.FillRectangle(Tema.Pincel(p.Superficie), caja.Left + 10, caja.Top + 28, caja.Width - 20, 44);
            g.FillRectangle(Tema.Pincel(p.Acento), caja.Left + 10, caja.Top + 28, 4, 44);
            g.FillRectangle(Tema.Pincel(p.Texto), caja.Left + 22, caja.Top + 38, 70, 6);
            g.FillRectangle(Tema.Pincel(p.TextoSecundario), caja.Left + 22, caja.Top + 52, 110, 5);
            g.FillRectangle(Tema.Pincel(p.Acento), caja.Right - 54, caja.Top + 4, 44, 10);
            g.FillEllipse(Tema.Pincel(p.Exito), caja.Right - 36, caja.Top + 40, 9, 9);
            g.FillEllipse(Tema.Pincel(p.Peligro), caja.Right - 24, caja.Top + 40, 9, 9);

            string nombre = p.Nombre + (Seleccionada ? "  ✓" : "");
            g.DrawString(nombre, Font, Tema.Pincel(p.Texto), caja.Left + 10, caja.Bottom - 26);
            g.DrawString(p.Oscura ? "oscuro" : "claro", Control.DefaultFont, Tema.Pincel(p.TextoSecundario), caja.Right - 46, caja.Bottom - 24);

            Color borde = Seleccionada ? Tema.Acento : _hover || Focused ? Tema.TextoSecundario : Tema.Borde;
            g.DrawRectangle(Tema.Lapiz(borde, Seleccionada ? 3f : 1f), caja);
        }

        protected override void OnMouseEnter(EventArgs e)
        { base.OnMouseEnter(e); _hover = true; Invalidate(); }

        protected override void OnMouseLeave(EventArgs e)
        { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override void OnGotFocus(EventArgs e)
        { base.OnGotFocus(e); Invalidate(); }

        protected override void OnLostFocus(EventArgs e)
        { base.OnLostFocus(e); Invalidate(); }

        protected override void OnClick(EventArgs e)
        { base.OnClick(e); _elegir(); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode is Keys.Enter or Keys.Space)
            {
                e.Handled = true;
                _elegir();
            }
        }
    }
}