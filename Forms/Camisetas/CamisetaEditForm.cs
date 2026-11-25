using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Diagnostics;

namespace MiFutbolC.Forms.Camisetas;

public sealed class CamisetaEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long? _id;

    private readonly bool _modoAvanzado;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: 100);

    private readonly TextBox _txtColor1 = UiHelper.Texto(maxLength: 80);

    private readonly TextBox _txtColor2 = UiHelper.Texto(maxLength: 80);

    private readonly TextBox _txtMarca = UiHelper.Texto(maxLength: 80);

    private readonly TextBox _txtModelo = UiHelper.Texto(maxLength: 80);

    private readonly TextBox _txtTemporada = UiHelper.Texto(maxLength: 30);

    private readonly ComboBox _cboEstado = UiHelper.Combo();

    private readonly CheckBox _chkActiva = UiHelper.Check("Activa");

    private readonly DateTimePicker _dtpFechaCompra = new TemaDateTimePicker()
    {
        Format = DateTimePickerFormat.Short,
        ShowCheckBox = true,
        Dock = DockStyle.Left,
        Width = 160,
        Font = new Font("Segoe UI", 9f)
    };

    private readonly NumericUpDown _numCosto = UiHelper.Dinero();

    private readonly TextBox _txtProveedor = UiHelper.Texto(maxLength: 100);

    private readonly CheckBox _chkRegalo = UiHelper.Check("Fue un regalo");

    private readonly TextBox _txtRegaloDe = UiHelper.Texto(maxLength: 100);

    private readonly TextBox _txtImagen = UiHelper.Texto();

    private readonly TextBox _txtObservaciones = UiHelper.Texto(multiline: true, maxLength: 240);

    private readonly Button _btnGuardar;

    private readonly Label _lblColor1;

    private readonly Label _lblColor2;

    private readonly Label _lblMarca;

    private readonly Label _lblModelo;

    private readonly Label _lblTemporada;

    private readonly Label _lblProveedor;

    private readonly Label _lblRegaloDe;

    private readonly Label _lblFechaCompra;

    public CamisetaEditForm(AppServices servicios, long? id, bool modoAvanzado)
    {
        _servicios = servicios;
        _id = id;
        _modoAvanzado = modoAvanzado;
        _validador = new ValidadorForm(this);

        Text = id.HasValue ? "Editar camiseta" : (modoAvanzado ? "Nueva camiseta (avanzada)" : "Nueva camiseta (simple)");
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(560, 480);
        ClientSize = new Size(720, 700);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        UiHelper.CargarComboEnum(_cboEstado, EnumHelper.Opciones<EstadoFisicoCamiseta>());

        var tabs = new TemaTabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9f),
            Tag = RolTema.Superficie
        };

        var tabDatos = UiHelper.Pagina("Datos generales");
        var tablaDatos = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblNombre = UiHelper.AgregarFila(tablaDatos, "Nombre", _txtNombre, obligatorio: true);
        _lblColor1 = UiHelper.AgregarFila(tablaDatos, "Color principal", _txtColor1, obligatorio: modoAvanzado);
        _lblColor2 = UiHelper.AgregarFila(tablaDatos, "Color secundario", _txtColor2, obligatorio: modoAvanzado);
        _lblMarca = UiHelper.AgregarFila(tablaDatos, "Marca", _txtMarca, obligatorio: modoAvanzado);
        _lblModelo = UiHelper.AgregarFila(tablaDatos, "Modelo", _txtModelo, obligatorio: modoAvanzado);
        _lblTemporada = UiHelper.AgregarFila(tablaDatos, "Temporada", _txtTemporada, obligatorio: modoAvanzado);
        UiHelper.AgregarFila(tablaDatos, "Estado físico", _cboEstado);
        UiHelper.AgregarFila(tablaDatos, "Estado", _chkActiva);
        tabDatos.Controls.Add(tablaDatos);

        var tabCompra = UiHelper.Pagina("Compra");
        var tablaCompra = UiHelper.Tabla(contenidoDesplazable: true);
        _lblFechaCompra = UiHelper.AgregarFila(tablaCompra, "Fecha de compra", _dtpFechaCompra,
            obligatorio: modoAvanzado);
        UiHelper.AgregarFila(tablaCompra, "Costo", _numCosto);
        _lblProveedor = UiHelper.AgregarFila(tablaCompra, "Proveedor", _txtProveedor,
            obligatorio: modoAvanzado);
        UiHelper.AgregarFila(tablaCompra, "Regalo", _chkRegalo);
        _lblRegaloDe = UiHelper.AgregarFila(tablaCompra, "Regalo de", _txtRegaloDe);
        tabCompra.Controls.Add(tablaCompra);

        var tabFicha = UiHelper.Pagina("Imagen y notas");
        var tablaFicha = UiHelper.Tabla(contenidoDesplazable: true);
        UiHelper.AgregarFila(tablaFicha, "Imagen", CrearPanelImagen());
        UiHelper.AgregarFila(tablaFicha, "Observaciones", _txtObservaciones);
        tabFicha.Controls.Add(tablaFicha);

        tabs.TabPages.Add(tabDatos);
        tabs.TabPages.Add(tabCompra);
        tabs.TabPages.Add(tabFicha);

        if (!id.HasValue && !modoAvanzado)
        {
            tabs.TabPages.Remove(tabCompra);
            tabs.TabPages.Remove(tabFicha);
            MinimumSize = new Size(600, 430);
            ClientSize = new Size(720, 480);
        }

        _validador.Texto(_txtNombre, "El nombre", 2, 100, lblNombre);
        _validador.Texto(_txtColor1, "El color principal", 2, 80, _lblColor1, obligatorio: modoAvanzado);
        _validador.Texto(_txtColor2, "El color secundario", 2, 80, _lblColor2, obligatorio: modoAvanzado);
        _validador.Texto(_txtMarca, "La marca", 2, 80, _lblMarca, obligatorio: modoAvanzado);
        _validador.Texto(_txtModelo, "El modelo", 2, 80, _lblModelo, obligatorio: modoAvanzado);
        _validador.Texto(_txtTemporada, "La temporada", 2, 30, _lblTemporada, obligatorio: modoAvanzado);
        _validador.Texto(_txtProveedor, "El proveedor", 2, 100, _lblProveedor, obligatorio: modoAvanzado);
        _validador.Regla(_txtRegaloDe, "El regalo de", () =>
        {
            if (!_chkRegalo.Checked)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(_txtRegaloDe.Text))
            {
                return "Indique de quién fue el regalo.";
            }

            return _txtRegaloDe.Text.Trim().Length > 100
                ? "El regalo de no puede superar los 100 caracteres."
                : null;
        }, _lblRegaloDe);
        _validador.Regla(_dtpFechaCompra, "La fecha de compra", () =>
        {
            if (modoAvanzado && !_dtpFechaCompra.Checked)
            {
                return "Seleccione la fecha de compra en el modo avanzado.";
            }

            return _dtpFechaCompra.Checked && _dtpFechaCompra.Value.Date > DateTime.Today
                ? "La fecha de compra no puede ser futura."
                : null;
        }, _lblFechaCompra);
        _validador.Regla(_txtImagen, "La imagen", () =>
            !string.IsNullOrWhiteSpace(_txtImagen.Text) && !File.Exists(_txtImagen.Text)
                ? "El archivo de imagen ya no existe. Vuelva a seleccionarlo."
                : null);

        _btnGuardar = UiHelper.Boton("Guardar", primario: true);
        _btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;

        var panelBotones = UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, _btnGuardar);

        var encabezado = AppBrand.CrearEncabezado(
            modoAvanzado ? "Camisetas · ficha completa" : "Camisetas", 64, 36, 14f);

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
        raiz.Controls.Add(tabs, 0, 1);
        raiz.Controls.Add(panelBotones, 0, 2);
        Controls.Add(raiz);

        AcceptButton = _btnGuardar;
        CancelButton = btnCancelar;

        _chkRegalo.CheckedChanged += (_, _) =>
        {
            _txtRegaloDe.Enabled = _chkRegalo.Checked;
            _lblRegaloDe.Text = _chkRegalo.Checked ? "Regalo de *" : "Regalo de";
        };

        if (!id.HasValue)
        {
            _chkActiva.Checked = true;
            _dtpFechaCompra.Value = DateTime.Today;
            _dtpFechaCompra.Checked = modoAvanzado;
            _txtRegaloDe.Enabled = false;
            Shown += async (_, _) => await CargarAsync();
            return;
        }

        Shown += async (_, _) => await CargarAsync();
    }

    private Control CrearPanelImagen()
    {
        _txtImagen.ReadOnly = true;
        var btnSeleccionar = UiHelper.Boton("Seleccionar...");
        var btnVer = UiHelper.Boton("Ver");
        var btnQuitar = UiHelper.Boton("Quitar");

        btnSeleccionar.Click += async (_, _) =>
        {
            using var dialogo = new OpenFileDialog
            {
                Title = "Seleccionar imagen",
                Filter = "Imágenes|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.webp|Todos los archivos|*.*"
            };
            if (dialogo.ShowDialog(this) == DialogResult.OK)
            {
                try
                {
                    UseWaitCursor = true;
                    _txtImagen.Text = await ImageStorage.CopiarImagenAsync(dialogo.FileName);
                }
                catch (Exception ex)
                {
                    UiHelper.MostrarError(this, ex, "copiar la imagen");
                }
                finally
                {
                    UseWaitCursor = false;
                }
            }
        };

        btnVer.Click += (_, _) => AbrirImagen();
        btnQuitar.Click += (_, _) => _txtImagen.Text = "";

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            AutoSize = true,
            Margin = new Padding(0),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.Controls.Add(_txtImagen, 0, 0);

        var acciones = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        acciones.Controls.Add(btnSeleccionar);
        acciones.Controls.Add(btnVer);
        acciones.Controls.Add(btnQuitar);
        panel.Controls.Add(acciones, 1, 0);
        return panel;
    }

    private void AbrirImagen()
    {
        if (string.IsNullOrWhiteSpace(_txtImagen.Text) || !File.Exists(_txtImagen.Text))
        {
            UiHelper.Informar(this, "No hay una imagen válida seleccionada.");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(_txtImagen.Text) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "abrir la imagen");
        }
    }

    private async Task CargarAsync()
    {
        if (!_id.HasValue)
        {
            return;
        }

        try
        {
            var c = await AsyncBackground.EjecutarAsync(
                () => _servicios.Camisetas.ObtenerAsync(_id.Value));
            if (c is null)
            {
                UiHelper.Informar(this, "La camiseta ya no existe.");
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            _txtNombre.Text = c.Nombre;
            _txtColor1.Text = c.ColorPrincipal;
            _txtColor2.Text = c.ColorSecundario;
            _txtMarca.Text = c.Marca;
            _txtModelo.Text = c.Modelo;
            _txtTemporada.Text = c.Temporada;
            UiHelper.SeleccionarValor(_cboEstado, Enum.GetValues<EstadoFisicoCamiseta>()
                .FirstOrDefault(v => string.Equals(v.Descripcion(), c.EstadoFisico, StringComparison.OrdinalIgnoreCase)
                                     || string.Equals(v.ToString(), c.EstadoFisico, StringComparison.OrdinalIgnoreCase)));
            _chkActiva.Checked = c.Activa;
            _dtpFechaCompra.Checked = c.FechaCompra.HasValue;
            if (c.FechaCompra.HasValue)
            {
                _dtpFechaCompra.Value = c.FechaCompra.Value.ToDateTime(TimeOnly.MinValue);
            }
            _numCosto.Value = Math.Clamp(c.Costo, _numCosto.Minimum, _numCosto.Maximum);
            _txtProveedor.Text = c.Proveedor;
            _chkRegalo.Checked = c.FueRegalo;
            _txtRegaloDe.Text = c.RegaloDe;
            _txtRegaloDe.Enabled = c.FueRegalo;
            _txtImagen.Text = c.ImagenRuta;
            _txtObservaciones.Text = c.Observaciones;
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cargar la camiseta");
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    private async Task GuardarAsync()
    {
        if (!_validador.Validar())
        {
            return;
        }

        try
        {
            var c = new Camiseta
            {
                Id = _id ?? 0,
                Nombre = _txtNombre.Text,
                ColorPrincipal = _txtColor1.Text,
                ColorSecundario = _txtColor2.Text,
                Marca = _txtMarca.Text,
                Modelo = _txtModelo.Text,
                Temporada = _txtTemporada.Text,
                EstadoFisico = _cboEstado.SelectedItem is EnumOption<EstadoFisicoCamiseta> opcion
                    ? opcion.Texto
                    : EstadoFisicoCamiseta.Nueva.Descripcion(),
                FechaCompra = _dtpFechaCompra.Checked
                    ? DateOnly.FromDateTime(_dtpFechaCompra.Value)
                    : null,
                CostoCentavos = (int)Math.Round(_numCosto.Value * 100m),
                Observaciones = _txtObservaciones.Text,
                Proveedor = _txtProveedor.Text,
                FueRegalo = _chkRegalo.Checked,
                RegaloDe = _txtRegaloDe.Text,
                ImagenRuta = _txtImagen.Text,
                Activa = _chkActiva.Checked
            };

            await AsyncBackground.EjecutarAsync(
                () => _servicios.Camisetas.GuardarAsync(
                    c, esNueva: !_id.HasValue, modoAvanzado: _modoAvanzado));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar la camiseta");
        }
    }
}