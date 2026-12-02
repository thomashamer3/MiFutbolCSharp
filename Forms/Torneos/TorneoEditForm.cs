using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Torneos;

public sealed class TorneoEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long? _id;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: 100);

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly CheckedListBox _clbEquipos = new()
    {
        CheckOnClick = true,
        IntegralHeight = false,
        Height = 220,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 9f),
        BorderStyle = BorderStyle.FixedSingle,
        Tag = RolTema.Campo
    };

    private readonly TextBox _txtNuevo = UiHelper.Texto(maxLength: 100);

    private readonly ComboBox _cboFijo = UiHelper.Combo();

    private Torneo _torneo = new();

    public TorneoEditForm(AppServices servicios, long? id)
    {
        _servicios = servicios;
        _id = id;
        _validador = new ValidadorForm(this);

        Text = id.HasValue ? "Editar torneo" : "Nuevo torneo";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(640, 580);
        ClientSize = new Size(680, 600);
        MinimizeBox = false;
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        UiHelper.CargarComboEnum(_cboTipo, EnumHelper.Opciones<TipoTorneo>());
        UiHelper.SeleccionarValor(_cboTipo, TipoTorneo.SoloIda);
        _txtNuevo.PlaceholderText = "Nombre del equipo";

        var btnNuevo = UiHelper.Boton("Crear y agregar");
        btnNuevo.Click += async (_, _) => await CrearEquipoAsync();
        var panelNuevo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            Margin = new Padding(0),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        panelNuevo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panelNuevo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _txtNuevo.Margin = new Padding(3, 8, 3, 4);
        panelNuevo.Controls.Add(_txtNuevo, 0, 0);
        panelNuevo.Controls.Add(btnNuevo, 1, 0);

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblNombre = UiHelper.AgregarFila(tabla, "Nombre", _txtNombre, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Tipo", _cboTipo, "Con grupos hacen falta al menos 6 equipos; en los demás, 2.");
        UiHelper.AgregarFila(tabla, "Equipos", _clbEquipos);
        UiHelper.AgregarFila(tabla, "Equipo nuevo", panelNuevo, "El equipo queda guardado aunque cancele el torneo.");
        UiHelper.AgregarFila(tabla, "Mi equipo", _cboFijo, "Opcional. Se resalta en la tabla de posiciones.");
        _validador.Texto(_txtNombre, "El nombre", 1, 100, lblNombre);

        // ItemCheck avisa antes de cambiar la marca: se espera a que se aplique.
        _clbEquipos.ItemCheck += (_, _) =>
        {
            if (IsHandleCreated)
            {
                BeginInvoke(CargarMiEquipo);
            }
        };

        var btnGuardar = UiHelper.Boton("Guardar", primario: true);
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;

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
        raiz.Controls.Add(AppBrand.CrearEncabezado("Torneo", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(UiHelper.PanelDesplazable(tabla), 0, 1);
        raiz.Controls.Add(UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, btnGuardar), 0, 2);
        Controls.Add(raiz);

        CancelButton = btnCancelar;
        Shown += async (_, _) => await CargarAsync();
    }

    private List<OpcionEntidad> Marcados => _clbEquipos.CheckedItems.Cast<OpcionEntidad>().ToList();

    private void CargarMiEquipo()
    {
        long? actual = (_cboFijo.SelectedItem as OpcionEntidad)?.Id;
        var opciones = Marcados.Prepend(new OpcionEntidad(null, "(ninguno)")).ToList();
        UiHelper.CargarOpciones(_cboFijo, opciones);
        _cboFijo.SelectedIndex = Math.Max(0, opciones.FindIndex(o => o.Id == actual));
    }

    private async Task CargarAsync()
    {
        try
        {
            var (ficha, equipos) = await AsyncBackground.EjecutarAsync(async () => (
                _id is long id ? await _servicios.Torneos.ObtenerFichaAsync(id) : null,
                await _servicios.Equipos.ObtenerTodosAsync()));
            if (IsDisposed)
            {
                return;
            }

            if (_id.HasValue && ficha is null)
            {
                UiHelper.Informar(this, "El torneo ya no existe.");
                DialogResult = DialogResult.Cancel;
                return;
            }

            var asociados = ficha?.Equipos.Select(e => e.Id).ToHashSet() ?? [];
            foreach (Equipo e in equipos.Where(e => e.Activa || asociados.Contains(e.Id)))
            {
                _clbEquipos.Items.Add(new OpcionEntidad(e.Id, e.Nombre), asociados.Contains(e.Id));
            }

            CargarMiEquipo();
            if (ficha is not null)
            {
                _torneo = ficha.Torneo;
                _txtNombre.Text = _torneo.Nombre;
                UiHelper.SeleccionarValor(_cboTipo, _torneo.Tipo);
                _cboFijo.SelectedIndex = Math.Max(0,
                    _cboFijo.Items.Cast<OpcionEntidad>().ToList().FindIndex(o => o.Id == _torneo.EquipoFijoId));
            }
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cargar el torneo");
            DialogResult = DialogResult.Cancel;
        }
    }

    private async Task CrearEquipoAsync()
    {
        try
        {
            string nombre = _txtNuevo.Text.Trim();
            long id = await AsyncBackground.EjecutarAsync(
                () => _servicios.Equipos.GuardarAsync(new Equipo { Nombre = nombre }, esNuevo: true));
            _clbEquipos.Items.Add(new OpcionEntidad(id, nombre), isChecked: true);
            _txtNuevo.Clear();
            _txtNuevo.Focus();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "crear el equipo");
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
            _torneo.Nombre = _txtNombre.Text;
            _torneo.Tipo = (_cboTipo.SelectedItem as EnumOption<TipoTorneo>)?.Valor ?? TipoTorneo.SoloIda;
            _torneo.EquipoFijoId = (_cboFijo.SelectedItem as OpcionEntidad)?.Id;
            var equipos = Marcados.Select(o => o.Id!.Value).ToList();
            await AsyncBackground.EjecutarAsync(
                () => _servicios.Torneos.GuardarAsync(_torneo, equipos, esNuevo: !_id.HasValue));
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el torneo");
        }
    }
}
