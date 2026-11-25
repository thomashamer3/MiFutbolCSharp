using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Lesiones;

public sealed class LesionEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long? _id;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtJugador = UiHelper.Texto(maxLength: 100);

    private readonly TextBox _txtTipo = UiHelper.Texto(maxLength: 100);

    private readonly TextBox _txtDescripcion = UiHelper.Texto(multiline: true, maxLength: 1000);

    private readonly DateTimePicker _dtpFecha = new TemaDateTimePicker()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy HH:mm",
        ShowUpDown = true,
        Dock = DockStyle.Left,
        Width = 150,
        Font = new Font("Segoe UI", 9f)
    };

    private readonly ComboBox _cboCamiseta = UiHelper.Combo();

    private readonly ComboBox _cboPartido = UiHelper.Combo();

    private readonly ComboBox _cboEstado = UiHelper.Combo();

    private readonly Button _btnGuardar;

    private readonly Label _lblJugador;

    private readonly Label _lblTipo;

    private readonly Label _lblDescripcion;

    private readonly Label _lblFecha;

    private readonly Label _lblCamiseta;

    private readonly Label _lblEstado;

    public LesionEditForm(AppServices servicios, long? id)
    {
        _servicios = servicios;
        _id = id;
        _validador = new ValidadorForm(this);

        Text = id.HasValue ? "Editar lesión" : "Nueva lesión";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(560, 480);
        ClientSize = new Size(650, 590);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        UiHelper.CargarComboEnum(_cboEstado, EnumHelper.Opciones<EstadoLesion>());
        UiHelper.SeleccionarValor(_cboEstado, EstadoLesion.Activa);

        var tabla = UiHelper.Tabla();
        _lblJugador = UiHelper.AgregarFila(tabla, "Jugador", _txtJugador, obligatorio: true);
        _lblTipo = UiHelper.AgregarFila(tabla, "Tipo", _txtTipo, obligatorio: true);
        _lblDescripcion = UiHelper.AgregarFila(tabla, "Descripción", _txtDescripcion, obligatorio: true);
        _lblFecha = UiHelper.AgregarFila(tabla, "Fecha", _dtpFecha, obligatorio: true);
        _lblCamiseta = UiHelper.AgregarFila(tabla, "Camiseta", _cboCamiseta, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Partido", _cboPartido,
            ayuda: "Opcional. Vincule la lesión al partido donde ocurrió.");
        _lblEstado = UiHelper.AgregarFila(tabla, "Estado", _cboEstado, obligatorio: true);

        _validador.Texto(_txtJugador, "El jugador", 2, 100, _lblJugador);
        _validador.Texto(_txtTipo, "El tipo de lesión", 2, 100, _lblTipo);
        _validador.Texto(_txtDescripcion, "La descripción", 3, 1000, _lblDescripcion);
        _validador.Combo(_cboCamiseta, "una camiseta", _lblCamiseta);
        _validador.Combo(_cboEstado, "un estado", _lblEstado);
        _validador.Regla(_dtpFecha, "La fecha", () =>
        {
            if (_dtpFecha.Value > DateTime.Now.AddMinutes(1))
            {
                return "La fecha de la lesión no puede ser futura.";
            }
            return null;
        }, _lblFecha);

        _btnGuardar = UiHelper.Boton("Guardar", primario: true);
        _btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;

        var panelBotones = UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, _btnGuardar);

        var encabezado = AppBrand.CrearEncabezado("Lesiones", 64, 36, 14f);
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
        raiz.Controls.Add(tabla, 0, 1);
        raiz.Controls.Add(panelBotones, 0, 2);
        Controls.Add(raiz);

        AcceptButton = _btnGuardar;
        CancelButton = btnCancelar;

        string nombreSesion = _servicios.Sesion.Usuario?.NombreMostrar
            ?? (string.IsNullOrWhiteSpace(Environment.UserName) ? "Usuario Desconocido" : Environment.UserName);
        _txtJugador.Text = nombreSesion;
        _dtpFecha.Value = DateTime.Now;

        Shown += async (_, _) => await InicializarAsync();
    }

    private async Task InicializarAsync()
    {
        try
        {
            var tareaCamisetas = AsyncBackground.EjecutarAsync(
                () => _servicios.Lesiones.ObtenerCamisetasAsync());
            var tareaPartidos = AsyncBackground.EjecutarAsync(
                () => _servicios.Lesiones.ObtenerPartidosAsync());
            await Task.WhenAll(tareaCamisetas, tareaPartidos);

            var camisetas = await tareaCamisetas;
            if (camisetas.Count == 0)
            {
                UiHelper.Informar(this,
                    "No hay camisetas registradas. Cree una camiseta antes de registrar una lesión.");
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            UiHelper.CargarOpciones(_cboCamiseta, camisetas
                .Select(c => new OpcionEntidad(c.Id, c.Nombre + (c.Activa ? "" : " (inactiva)")))
                .ToList());

            var partidos = await tareaPartidos;
            var opcionesPartidos = new List<OpcionEntidad> { new(null, "(Sin partido)") };
            opcionesPartidos.AddRange(partidos.Select(p =>
                new OpcionEntidad(p.Id, $"#{p.Id} · {p.FechaTexto} · {p.Cancha}" +
                    (string.IsNullOrWhiteSpace(p.Rival) ? "" : $" vs {p.Rival}"))));
            UiHelper.CargarOpciones(_cboPartido, opcionesPartidos);

            if (_id.HasValue)
            {
                var l = await AsyncBackground.EjecutarAsync(
                    () => _servicios.Lesiones.ObtenerAsync(_id.Value));
                if (l is null)
                {
                    UiHelper.Informar(this, "La lesión ya no existe.");
                    DialogResult = DialogResult.Cancel;
                    Close();
                    return;
                }

                _txtJugador.Text = l.Jugador;
                _txtTipo.Text = l.Tipo;
                _txtDescripcion.Text = l.Descripcion;
                if (l.Fecha != default)
                {
                    _dtpFecha.Value = l.Fecha;
                }
                SeleccionarEntidad(_cboCamiseta, l.CamisetaId);
                if (l.PartidoId.HasValue)
                {
                    SeleccionarEntidad(_cboPartido, l.PartidoId.Value);
                }
                UiHelper.SeleccionarValor(_cboEstado, l.Estado);
            }
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cargar la lesión");
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    private static void SeleccionarEntidad(ComboBox combo, long id)
    {
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is OpcionEntidad opcion && opcion.Id == id)
            {
                combo.SelectedIndex = i;
                return;
            }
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
            if (_cboCamiseta.SelectedItem is not OpcionEntidad camiseta || camiseta.Id is null)
            {
                throw new Domain.ValidationException("Seleccione una camiseta.");
            }

            var partido = _cboPartido.SelectedItem as OpcionEntidad;

            var l = new Lesion
            {
                Id = _id ?? 0,
                Jugador = _txtJugador.Text,
                Tipo = _txtTipo.Text,
                Descripcion = _txtDescripcion.Text,
                Fecha = _dtpFecha.Value,
                CamisetaId = camiseta.Id.Value,
                PartidoId = partido?.Id,
                Estado = _cboEstado.SelectedItem is EnumOption<EstadoLesion> estado
                    ? estado.Valor
                    : EstadoLesion.Activa
            };

            await AsyncBackground.EjecutarAsync(
                () => _servicios.Lesiones.GuardarAsync(l, esNueva: !_id.HasValue));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar la lesión");
        }
    }
}