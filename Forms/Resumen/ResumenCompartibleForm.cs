using MiFutbolC.Domain.Resumen;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Text;

namespace MiFutbolC.Forms.Resumen;

/// <summary>
/// Resumen compartible (opción 22 de MiFutbolC): el usuario elige período y secciones, ve la tarjeta
/// y el texto, y decide si copia, guarda el HTML o guarda la imagen. Nada se envía por red.
/// </summary>
public sealed class ResumenCompartibleForm : ThemedForm
{
    private sealed record OpcionTipo(TipoPeriodo Valor, string Texto);

    private readonly AppServices _servicios;

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly ComboBox _cboPeriodo = UiHelper.Combo();

    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: ResumenCompartible.LargoNombre);

    private readonly (CheckBox Casilla, SeccionesResumen Seccion)[] _secciones =
    [
        (UiHelper.Check("Rachas"), SeccionesResumen.Rachas),
        (UiHelper.Check("Mejores partidos"), SeccionesResumen.MejoresPartidos),
        (UiHelper.Check("Récords"), SeccionesResumen.Records),
        (UiHelper.Check("Canchas, camisetas y rivales"), SeccionesResumen.Nombres)
    ];

    private readonly Button _btnCopiar = UiHelper.Boton("Copiar texto", primario: true);

    private readonly Button _btnHtml = UiHelper.Boton("Guardar HTML...");

    private readonly Button _btnImagen = UiHelper.Boton("Guardar imagen...");

    private readonly PictureBox _tarjeta = new() { SizeMode = PictureBoxSizeMode.Zoom, AccessibleName = "Vista previa de la tarjeta" };

    private readonly Panel _panelTarjeta = new() { AutoScroll = true, Margin = new Padding(12, 10, 6, 6), BackColor = Tema.Fondo, Tag = RolTema.Fondo };

    private readonly TextBox _txtVista = Paginas.TextoLectura();

    private readonly Label _lblEstado = UiHelper.Etiqueta("Cargando...");

    private List<PartidoListItem> _partidos = [];

    private DatosResumen? _datos;

    private bool _preparando = true;

    public ResumenCompartibleForm(AppServices servicios)
    {
        _servicios = servicios;
        Text = "Resumen compartible";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(900, 600);
        ClientSize = new Size(1160, 780);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        _cboTipo.DisplayMember = nameof(OpcionTipo.Texto);
        _cboPeriodo.DisplayMember = nameof(PeriodoResumen.Texto);
        UiHelper.CargarOpciones(_cboTipo, new[]
        {
            new OpcionTipo(TipoPeriodo.Todo, "Todo"),
            new OpcionTipo(TipoPeriodo.Anio, "Año"),
            new OpcionTipo(TipoPeriodo.Mes, "Mes")
        });
        _cboTipo.Width = 90;
        _cboPeriodo.Width = 190;
        _txtNombre.Width = 200;
        _txtNombre.Text = servicios.Sesion.Iniciada ? servicios.Sesion.NombreMostrar : "";
        _txtNombre.PlaceholderText = "Sin nombre";

        _cboTipo.SelectedIndexChanged += (_, _) => CargarPeriodos();
        _cboPeriodo.SelectedIndexChanged += (_, _) => Actualizar();
        _txtNombre.TextChanged += (_, _) => Actualizar();
        foreach (var (casilla, _) in _secciones)
        {
            casilla.Checked = true;
            casilla.Margin = new Padding(6, 8, 10, 4);
            casilla.CheckedChanged += (_, _) => Actualizar();
        }

        _btnCopiar.Click += (_, _) => CopiarTexto();
        _btnHtml.Click += async (_, _) => await GuardarHtmlAsync();
        _btnImagen.Click += async (_, _) => await GuardarImagenAsync();

        FlowLayoutPanel opciones = Paginas.Barra(
            UiHelper.CampoFiltro("Período:", _cboTipo),
            UiHelper.CampoFiltro("", _cboPeriodo),
            UiHelper.CampoFiltro("Nombre:", _txtNombre));
        FlowLayoutPanel incluir = Paginas.Barra(
            [UiHelper.Etiqueta("Incluir:"), .. _secciones.Select(s => s.Casilla), _btnCopiar, _btnHtml, _btnImagen]);

        _panelTarjeta.Controls.Add(_tarjeta);
        _panelTarjeta.Resize += (_, _) => AjustarTarjeta();
        _txtVista.AccessibleName = "Vista previa del texto";
        _txtVista.Margin = new Padding(6, 10, 12, 6);
        var vistas = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, BackColor = Tema.Fondo, Tag = RolTema.Fondo };
        vistas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        vistas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        vistas.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _panelTarjeta.Dock = DockStyle.Fill;
        _txtVista.Dock = DockStyle.Fill;
        vistas.Controls.Add(_panelTarjeta, 0, 0);
        vistas.Controls.Add(_txtVista, 1, 0);

        _lblEstado.Tag = RolTema.TextoSecundario;
        _lblEstado.Margin = new Padding(12, 4, 12, 6);
        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Resumen compartible: usted elige qué mostrar y dónde guardarlo", 62, 34, 14f), SizeType.AutoSize, 0),
            (opciones, SizeType.AutoSize, 0),
            (incluir, SizeType.AutoSize, 0),
            (vistas, SizeType.Percent, 100),
            (_lblEstado, SizeType.AutoSize, 0)));

        KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = e.SuppressKeyPress = true;
                Close();
            }
            else if (e.KeyCode == Keys.F5)
            {
                await CargarAsync();
            }
        };
        Shown += async (_, _) => await CargarAsync();
        Tema.Cambio += Actualizar;
        HabilitarSalidas(false);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Tema.Cambio -= Actualizar;
            _tarjeta.Image?.Dispose();
        }

        base.Dispose(disposing);
    }

    private TipoPeriodo Tipo => ((OpcionTipo)_cboTipo.SelectedItem!).Valor;

    private async Task CargarAsync()
    {
        _lblEstado.Text = "Cargando...";
        try
        {
            var partidos = await AsyncBackground.EjecutarAsync(() => _servicios.Estadisticas.ObtenerPartidosAsync());
            if (IsDisposed)
            {
                return;
            }

            _partidos = partidos;
            CargarPeriodos();
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudo cargar el resumen.";
            UiHelper.MostrarError(this, ex, "cargar el resumen");
        }
    }

    private void CargarPeriodos()
    {
        object? anterior = _cboPeriodo.SelectedItem;
        _preparando = true;
        UiHelper.CargarOpciones(_cboPeriodo, ResumenCompartible.Periodos(_partidos, Tipo));
        if (anterior is not null && _cboPeriodo.Items.Contains(anterior))
        {
            _cboPeriodo.SelectedItem = anterior;
        }
        _cboPeriodo.Enabled = Tipo != TipoPeriodo.Todo && _cboPeriodo.Items.Count > 0;
        _preparando = false;
        Actualizar();
    }

    private void Actualizar()
    {
        if (_preparando || IsDisposed || InvokeRequired)
        {
            return;
        }

        // Sin partidos no hay meses ni años para elegir: se muestra el resumen completo vacío.
        var periodo = _cboPeriodo.SelectedItem as PeriodoResumen ?? new PeriodoResumen(TipoPeriodo.Todo);
        SeccionesResumen secciones = _secciones
            .Where(s => s.Casilla.Checked)
            .Aggregate(SeccionesResumen.Ninguna, (todas, s) => todas | s.Seccion);
        _datos = ResumenCompartible.Crear(_txtNombre.Text, _partidos, periodo, secciones, DateTime.Now);

        _txtVista.Text = ResumenCompartible.Texto(_datos);
        Image? vieja = _tarjeta.Image;
        _tarjeta.Image = TarjetaResumen.Crear(_datos);
        vieja?.Dispose();
        AjustarTarjeta();
        HabilitarSalidas(_datos.Partidos > 0);
        _lblEstado.Text = _datos.Partidos > 0
            ? $"{_datos.Partidos} partido(s) en el período. Nada se publica ni se envía: solo se copia o se guarda lo que usted elija."
            : "Todavía no hay partidos para resumir.";
    }

    private void HabilitarSalidas(bool hay) => _btnCopiar.Enabled = _btnHtml.Enabled = _btnImagen.Enabled = hay;

    private void AjustarTarjeta()
    {
        if (_tarjeta.Image is { } imagen)
        {
            // Se reserva siempre el ancho de la barra para que el alto no oscile al aparecer.
            int ancho = Math.Max(100, _panelTarjeta.Width - SystemInformation.VerticalScrollBarWidth - 2);
            _tarjeta.Size = new Size(ancho, ancho * imagen.Height / imagen.Width);
            // Dentro de Resize el panel ya midió con el ancho viejo: sin esto queda una barra horizontal de más.
            _panelTarjeta.PerformLayout();
        }
    }

    private void CopiarTexto()
    {
        try
        {
            Clipboard.SetText(ResumenCompartible.Texto(_datos!));
            _lblEstado.Text = "Texto copiado al portapapeles.";
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "copiar el resumen");
        }
    }

    private Task GuardarHtmlAsync()
    {
        string html = ResumenCompartible.Html(_datos!);
        return GuardarAsync("Página HTML (*.html)|*.html", "html",
            ruta => File.WriteAllText(ruta, html, new UTF8Encoding(false)));
    }

    private async Task GuardarImagenAsync()
    {
        // Copia propia: la vista previa puede redibujarse mientras se guarda.
        using var copia = new Bitmap(_tarjeta.Image!);
        await GuardarAsync("Imagen PNG (*.png)|*.png", "png", ruta => copia.Save(ruta, ImageFormat.Png));
    }

    private async Task GuardarAsync(string filtro, string extension, Action<string> escribir)
    {
        using var dialogo = new SaveFileDialog
        {
            Title = "Guardar resumen",
            Filter = filtro,
            DefaultExt = extension,
            AddExtension = true,
            FileName = $"{_datos!.Periodo.NombreArchivo}.{extension}"
        };
        if (dialogo.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        string ruta = dialogo.FileName;
        try
        {
            UseWaitCursor = true;
            await Task.Run(() => escribir(ruta));
            UseWaitCursor = false;
            if (IsDisposed)
            {
                return;
            }

            _lblEstado.Text = $"Guardado en {ruta}";
            if (UiHelper.Confirmar(this, "El resumen se guardó. ¿Desea abrirlo ahora?", "Resumen guardado"))
            {
                using Process? proceso = Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el resumen");
        }
        finally
        {
            UseWaitCursor = false;
        }
    }
}