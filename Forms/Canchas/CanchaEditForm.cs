using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Canchas;

public sealed class CanchaEditForm : ThemedForm
{
    private sealed record CodigoOpcion(int Codigo, string Texto)
    {
        public override string ToString() => Texto;
    }

    private readonly AppServices _servicios;

    private readonly long? _id;

    private readonly bool _modoCompleto;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: 120);

    private readonly TextBox _txtTelefono = UiHelper.Texto(maxLength: 40);

    private readonly TextBox _txtDireccion = UiHelper.Texto(maxLength: 160);

    private readonly TextBox _txtLocalidad = UiHelper.Texto(maxLength: 100);

    private readonly CheckBox _chkActiva = UiHelper.Check("Activa");

    private readonly ComboBox _cboTechada = UiHelper.Combo();

    private readonly CheckBox _chkIluminacion = UiHelper.Check("Tiene iluminación");

    private readonly CheckBox _chkVestuarios = UiHelper.Check("Tiene vestuarios");

    private readonly CheckBox _chkDuchas = UiHelper.Check("Tiene duchas");

    private readonly CheckBox _chkBuffet = UiHelper.Check("Tiene buffet");

    private readonly CheckBox _chkEstacionamiento = UiHelper.Check("Tiene estacionamiento");

    private readonly NumericUpDown _numCantidad = UiHelper.Numero(1, 50, 1);

    private readonly CheckedListBox _clbTipos = new()
    {
        CheckOnClick = true,
        IntegralHeight = false,
        Height = 105,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 9f),
        BorderStyle = BorderStyle.FixedSingle,
        Tag = RolTema.Campo
    };

    private readonly CheckedListBox _clbSuperficies = new()
    {
        CheckOnClick = true,
        IntegralHeight = false,
        Height = 105,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 9f),
        BorderStyle = BorderStyle.FixedSingle,
        Tag = RolTema.Campo
    };

    private readonly CheckBox _chkSinHorario = UiHelper.Check("Sin horario definido");

    private readonly DateTimePicker _dtpApertura = new TemaDateTimePicker()
    {
        Format = DateTimePickerFormat.Time,
        ShowUpDown = true,
        Dock = DockStyle.Left,
        Width = 100,
        Value = DateTime.Today.AddHours(8),
        Font = new Font("Segoe UI", 9f)
    };

    private readonly DateTimePicker _dtpCierre = new TemaDateTimePicker()
    {
        Format = DateTimePickerFormat.Time,
        ShowUpDown = true,
        Dock = DockStyle.Left,
        Width = 100,
        Value = DateTime.Today.AddHours(23),
        Font = new Font("Segoe UI", 9f)
    };

    private readonly NumericUpDown _numPrecioDia = UiHelper.Dinero();

    private readonly NumericUpDown _numPrecioNoche = UiHelper.Dinero();

    private readonly ImagePicker _imagen = new() { Dock = DockStyle.Fill };

    private readonly TextBox _txtDescripcion = UiHelper.Texto(multiline: true, maxLength: 200);

    private readonly Button _btnGuardar;

    private readonly Label _lblLocalidad;

    private readonly Label _lblTelefono;

    private readonly Label _lblTipos;

    private readonly Label _lblSuperficies;

    private readonly Label _lblCierre;

    public CanchaEditForm(AppServices servicios, long? id, bool modoCompleto)
    {
        _servicios = servicios;
        _id = id;
        _modoCompleto = modoCompleto;
        _validador = new ValidadorForm(this);

        Text = id.HasValue ? "Editar cancha" : (modoCompleto ? "Nueva cancha (completa)" : "Nueva cancha (simple)");
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(600, 520);
        ClientSize = new Size(780, 740);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        UiHelper.CargarComboEnum(_cboTechada, EnumHelper.Opciones<TechadaEstado>());
        UiHelper.SeleccionarValor(_cboTechada, TechadaEstado.NoSe);

        _clbTipos.BeginUpdate();
        try
        {
            foreach (int tipo in CanchaCatalogs.TiposDisponibles)
            {
                _clbTipos.Items.Add(new CodigoOpcion(tipo, ((TipoCancha)tipo).Descripcion()));
            }
        }
        finally
        {
            _clbTipos.EndUpdate();
        }

        _clbSuperficies.BeginUpdate();
        try
        {
            foreach (int superficie in CanchaCatalogs.SuperficiesDisponibles)
            {
                _clbSuperficies.Items.Add(new CodigoOpcion(superficie, ((Superficie)superficie).Descripcion()));
            }
        }
        finally
        {
            _clbSuperficies.EndUpdate();
        }

        var tabs = new TemaTabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9f),
            Tag = RolTema.Superficie
        };

        var tabDatos = UiHelper.Pagina("Datos generales");
        var tablaDatos = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblNombre = UiHelper.AgregarFila(tablaDatos, "Nombre", _txtNombre, obligatorio: true);
        Label lblDireccion = UiHelper.AgregarFila(tablaDatos, "Dirección", _txtDireccion, obligatorio: true);
        _lblLocalidad = UiHelper.AgregarFila(tablaDatos, "Localidad", _txtLocalidad, obligatorio: modoCompleto);
        _lblTelefono = UiHelper.AgregarFila(tablaDatos, "Teléfono", _txtTelefono, obligatorio: modoCompleto,
            ayuda: "Si lo indica, debe contener al menos un dígito.");
        UiHelper.AgregarFila(tablaDatos, "Estado", _chkActiva);
        tabDatos.Controls.Add(tablaDatos);

        var tabTipos = UiHelper.Pagina("Tipo y superficie");
        var tablaTipos = UiHelper.Tabla(contenidoDesplazable: true);
        _lblTipos = UiHelper.AgregarFila(tablaTipos, "Tipo de cancha", _clbTipos, obligatorio: modoCompleto,
            ayuda: "Puede seleccionar más de una opción.");
        _lblSuperficies = UiHelper.AgregarFila(tablaTipos, "Superficie", _clbSuperficies, obligatorio: modoCompleto,
            ayuda: "Puede seleccionar más de una opción.");
        tabTipos.Controls.Add(tablaTipos);

        var tabServicios = UiHelper.Pagina("Servicios");
        var tablaServicios = UiHelper.Tabla(contenidoDesplazable: true);
        UiHelper.AgregarFila(tablaServicios, "Techada", _cboTechada);
        UiHelper.AgregarFila(tablaServicios, "Iluminación", _chkIluminacion);
        UiHelper.AgregarFila(tablaServicios, "Vestuarios", _chkVestuarios);
        UiHelper.AgregarFila(tablaServicios, "Duchas", _chkDuchas);
        UiHelper.AgregarFila(tablaServicios, "Buffet", _chkBuffet);
        UiHelper.AgregarFila(tablaServicios, "Estacionamiento", _chkEstacionamiento);
        UiHelper.AgregarFila(tablaServicios, "Cantidad de canchas", _numCantidad);
        tabServicios.Controls.Add(tablaServicios);

        var tabHorarios = UiHelper.Pagina("Horarios y precios");
        var tablaHorarios = UiHelper.Tabla(contenidoDesplazable: true);
        UiHelper.AgregarFila(tablaHorarios, "Horario", _chkSinHorario);
        _ = UiHelper.AgregarFila(tablaHorarios, "Apertura", _dtpApertura,
            obligatorio: modoCompleto);
        _lblCierre = UiHelper.AgregarFila(tablaHorarios, "Cierre", _dtpCierre,
            obligatorio: modoCompleto);
        UiHelper.AgregarFila(tablaHorarios, "Precio día", _numPrecioDia);
        UiHelper.AgregarFila(tablaHorarios, "Precio noche", _numPrecioNoche);
        tabHorarios.Controls.Add(tablaHorarios);

        var tabFicha = UiHelper.Pagina("Imagen y notas");
        var tablaFicha = UiHelper.Tabla(contenidoDesplazable: true);
        UiHelper.AgregarFila(tablaFicha, "Imagen", _imagen);
        UiHelper.AgregarFila(tablaFicha, "Descripción", _txtDescripcion);
        tabFicha.Controls.Add(tablaFicha);

        tabs.TabPages.Add(tabDatos);
        tabs.TabPages.Add(tabTipos);
        tabs.TabPages.Add(tabServicios);
        tabs.TabPages.Add(tabHorarios);
        tabs.TabPages.Add(tabFicha);

        if (!id.HasValue && !modoCompleto)
        {
            tabs.TabPages.Remove(tabTipos);
            tabs.TabPages.Remove(tabServicios);
            tabs.TabPages.Remove(tabHorarios);
            tabs.TabPages.Remove(tabFicha);
            MinimumSize = new Size(650, 470);
            ClientSize = new Size(780, 450);
        }

        _validador.Texto(_txtNombre, "El nombre", 2, 120, lblNombre);
        _validador.Texto(_txtDireccion, "La dirección", 5, 160, lblDireccion);
        _validador.Texto(_txtLocalidad, "La localidad", 2, 100, _lblLocalidad, obligatorio: modoCompleto);
        _validador.Texto(_txtTelefono, "El teléfono", 6, 40, _lblTelefono, obligatorio: modoCompleto);
        _validador.Texto(_txtDescripcion, "La descripción", 0, 200, obligatorio: false);
        _validador.Regla(_clbTipos, "Tipo de cancha", () =>
            modoCompleto && _clbTipos.CheckedItems.Count == 0
                ? "Seleccione al menos un tipo de cancha."
                : null, _lblTipos);
        _validador.Regla(_clbSuperficies, "Superficie", () =>
            modoCompleto && _clbSuperficies.CheckedItems.Count == 0
                ? "Seleccione al menos una superficie."
                : null, _lblSuperficies);
        _validador.Regla(_txtTelefono, "El teléfono", () =>
            !string.IsNullOrWhiteSpace(_txtTelefono.Text) && !_txtTelefono.Text.Any(char.IsDigit)
                ? "El teléfono debe contener al menos un dígito."
                : null, _lblTelefono);
        _validador.Regla(_dtpCierre, "El horario", () =>
            !_chkSinHorario.Checked
            && _dtpCierre.Value.TimeOfDay <= _dtpApertura.Value.TimeOfDay
                ? "La apertura debe ser anterior al cierre."
                : null, _lblCierre);
        _validador.Regla(_imagen, "La imagen", () =>
            !string.IsNullOrWhiteSpace(_imagen.Ruta) && !File.Exists(_imagen.Ruta)
                ? "El archivo de imagen ya no existe. Vuelva a seleccionarlo."
                : null);

        _btnGuardar = UiHelper.Boton("Guardar", primario: true);
        _btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;

        var panelBotones = UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, _btnGuardar);

        var encabezado = AppBrand.CrearEncabezado(
            modoCompleto ? "Canchas · ficha completa" : "Canchas", 64, 36, 14f);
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

        _chkSinHorario.CheckedChanged += (_, _) =>
        {
            _dtpApertura.Enabled = !_chkSinHorario.Checked;
            _dtpCierre.Enabled = !_chkSinHorario.Checked;
        };

        if (!id.HasValue)
        {
            _chkActiva.Checked = true;
            _chkSinHorario.Checked = !modoCompleto;
            _dtpApertura.Enabled = modoCompleto;
            _dtpCierre.Enabled = modoCompleto;
        }

        Shown += async (_, _) => await CargarAsync();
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
                () => _servicios.Canchas.ObtenerAsync(_id.Value));
            if (c is null)
            {
                UiHelper.Informar(this, "La cancha ya no existe.");
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            _txtNombre.Text = c.Nombre;
            _txtTelefono.Text = c.Telefono;
            _txtDireccion.Text = c.Direccion;
            _txtLocalidad.Text = c.Localidad;
            _chkActiva.Checked = c.Activa;
            UiHelper.SeleccionarValor(_cboTechada, (TechadaEstado)c.TechadaEstado);
            _chkIluminacion.Checked = c.TieneIluminacion;
            _chkVestuarios.Checked = c.TieneVestuarios;
            _chkDuchas.Checked = c.TieneDuchas;
            _chkBuffet.Checked = c.TieneBuffet;
            _chkEstacionamiento.Checked = c.TieneEstacionamiento;
            _numCantidad.Value = Math.Clamp(c.CantidadCanchas, 1, 50);

            var tipos = CanchaCatalogs.DecodificarTipo(c.TipoCancha);
            for (int i = 0; i < _clbTipos.Items.Count; i++)
            {
                _clbTipos.SetItemChecked(i, tipos.Contains(((CodigoOpcion)_clbTipos.Items[i]!).Codigo));
            }

            var superficies = CanchaCatalogs.DecodificarSuperficie(c.Superficie);
            for (int i = 0; i < _clbSuperficies.Items.Count; i++)
            {
                _clbSuperficies.SetItemChecked(i, superficies.Contains(((CodigoOpcion)_clbSuperficies.Items[i]!).Codigo));
            }

            bool sinHorario = c.HorarioAperturaMin < 0 || c.HorarioCierreMin < 0;
            _chkSinHorario.Checked = sinHorario;
            _dtpApertura.Enabled = !sinHorario;
            _dtpCierre.Enabled = !sinHorario;
            if (!sinHorario)
            {
                _dtpApertura.Value = DateTime.Today.AddMinutes(c.HorarioAperturaMin);
                _dtpCierre.Value = DateTime.Today.AddMinutes(c.HorarioCierreMin);
            }

            _numPrecioDia.Value = Math.Clamp(c.PrecioDiaCentavos / 100m, _numPrecioDia.Minimum, _numPrecioDia.Maximum);
            _numPrecioNoche.Value = Math.Clamp(c.PrecioNocheCentavos / 100m, _numPrecioNoche.Minimum, _numPrecioNoche.Maximum);
            _imagen.Ruta = c.ImagenRuta;
            _txtDescripcion.Text = c.Descripcion;
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cargar la cancha");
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
            int tipo = CanchaCatalogs.CodificarTipo(
                _clbTipos.CheckedItems.Cast<CodigoOpcion>().Select(o => o.Codigo));
            int superficie = CanchaCatalogs.CodificarSuperficie(
                _clbSuperficies.CheckedItems.Cast<CodigoOpcion>().Select(o => o.Codigo));

            var c = new Cancha
            {
                Id = _id ?? 0,
                Nombre = _txtNombre.Text,
                Telefono = _txtTelefono.Text,
                Direccion = _txtDireccion.Text,
                Localidad = _txtLocalidad.Text,
                TipoCancha = tipo,
                Superficie = superficie,
                TechadaEstado = _cboTechada.SelectedItem is EnumOption<TechadaEstado> t ? (int)t.Valor : 2,
                TieneIluminacion = _chkIluminacion.Checked,
                HorarioAperturaMin = _chkSinHorario.Checked
                    ? -1
                    : _dtpApertura.Value.Hour * 60 + _dtpApertura.Value.Minute,
                HorarioCierreMin = _chkSinHorario.Checked
                    ? -1
                    : _dtpCierre.Value.Hour * 60 + _dtpCierre.Value.Minute,
                PrecioDiaCentavos = (int)Math.Round(_numPrecioDia.Value * 100m),
                PrecioNocheCentavos = (int)Math.Round(_numPrecioNoche.Value * 100m),
                TieneVestuarios = _chkVestuarios.Checked,
                TieneDuchas = _chkDuchas.Checked,
                TieneBuffet = _chkBuffet.Checked,
                TieneEstacionamiento = _chkEstacionamiento.Checked,
                CantidadCanchas = (int)_numCantidad.Value,
                Descripcion = _txtDescripcion.Text,
                ImagenRuta = _imagen.Ruta,
                Activa = _chkActiva.Checked
            };

            await AsyncBackground.EjecutarAsync(
                () => _servicios.Canchas.GuardarAsync(
                    c, esNueva: !_id.HasValue, modoCompleto: _modoCompleto));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar la cancha");
        }
    }
}