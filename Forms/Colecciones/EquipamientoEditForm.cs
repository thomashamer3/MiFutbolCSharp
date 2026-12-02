using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Colecciones;

public sealed class EquipamientoEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long _id;

    private readonly ValidadorForm _validador;

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly TextBox _txtMarca = UiHelper.Texto(maxLength: 100);

    private readonly TextBox _txtModelo = UiHelper.Texto(maxLength: 100);

    private readonly DateTimePicker _dtpCompra = new TemaDateTimePicker
    {
        Format = DateTimePickerFormat.Short,
        ShowCheckBox = true,
        Checked = false,
        Dock = DockStyle.Left,
        Width = 160,
        Font = new Font("Segoe UI", 9f)
    };

    private readonly NumericUpDown _numPrecio = UiHelper.Dinero();

    private readonly NumericUpDown _numPartidos = UiHelper.Numero(0, 100_000);

    private readonly ComboBox _cboEstado = UiHelper.Combo();

    private readonly NumericUpDown _numRating = UiHelper.Numero(1, 10, 5);

    private readonly ComboBox _cboTienda = UiHelper.Combo();

    private readonly TextBox _txtNotas = UiHelper.Texto(multiline: true, maxLength: 500);

    private readonly CheckBox _chkActivo = UiHelper.Check("Lo sigue usando");

    /// <param name="servicios">Servicios de la aplicación.</param>
    /// <param name="tiendas">Tiendas que se pueden elegir.</param>
    /// <param name="equipo">Compra a editar; con Id 0 es nueva y sus datos son los iniciales.</param>
    public EquipamientoEditForm(AppServices servicios, IReadOnlyList<Tienda> tiendas, Equipamiento? equipo)
    {
        _servicios = servicios;
        Equipamiento e = equipo ?? new Equipamiento();
        _id = e.Id;
        _validador = new ValidadorForm(this);

        Text = e.Id == 0 ? "Nueva compra de equipamiento" : "Editar equipamiento";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(520, 480);
        ClientSize = new Size(620, 620);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        UiHelper.CargarComboEnum(_cboTipo, EnumHelper.Opciones<TipoEquipamiento>());
        UiHelper.CargarComboEnum(_cboEstado, EnumHelper.Opciones<EstadoEquipamiento>());
        var opciones = tiendas.Select(t => new OpcionEntidad(t.Id, t.Nombre)).Prepend(new(null, "(Sin tienda)")).ToList();
        UiHelper.CargarOpciones(_cboTienda, opciones);
        _cboTienda.SelectedIndex = Math.Max(0, opciones.FindIndex(o => o.Id == e.TiendaId));
        UiHelper.SeleccionarValor(_cboTipo, e.Tipo);
        UiHelper.SeleccionarValor(_cboEstado, e.EstadoFisico);
        _txtMarca.Text = e.Marca;
        _txtModelo.Text = e.Modelo;
        _dtpCompra.Value = e.FechaCompra ?? DateTime.Today;
        _dtpCompra.Checked = e.Id == 0 || e.FechaCompra.HasValue;
        _numPrecio.Value = Math.Clamp(e.Precio / 100m, _numPrecio.Minimum, _numPrecio.Maximum);
        _numPartidos.Value = Math.Clamp(e.PartidosUsados, _numPartidos.Minimum, _numPartidos.Maximum);
        _numRating.Value = e.Rating;
        _txtNotas.Text = e.Notas;
        _chkActivo.Checked = e.Activo;

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblTipo = UiHelper.AgregarFila(tabla, "Tipo", _cboTipo, obligatorio: true);
        Label lblMarca = UiHelper.AgregarFila(tabla, "Marca", _txtMarca);
        UiHelper.AgregarFila(tabla, "Modelo", _txtModelo);
        UiHelper.AgregarFila(tabla, "Tienda", _cboTienda);
        UiHelper.AgregarFila(tabla, "Fecha de compra", _dtpCompra);
        UiHelper.AgregarFila(tabla, "Precio", _numPrecio);
        UiHelper.AgregarFila(tabla, "Partidos usados", _numPartidos);
        UiHelper.AgregarFila(tabla, "Estado físico", _cboEstado, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Calificación (1-10)", _numRating, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Notas", _txtNotas);
        UiHelper.AgregarFila(tabla, "Activo", _chkActivo);
        _validador.Combo(_cboTipo, "un tipo", lblTipo);
        _validador.Regla(_txtMarca, "Marca",
            () => (_txtMarca.Text + _txtModelo.Text).Trim().Length == 0 ? "Escriba al menos la marca o el modelo." : null,
            lblMarca);

        var btnGuardar = Grillas.Boton("Guardar", GuardarAsync, primario: true);
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;
        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Equipamiento", 64, 36, 14f), SizeType.AutoSize, 0),
            (UiHelper.PanelDesplazable(tabla), SizeType.Percent, 100),
            (UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, btnGuardar), SizeType.AutoSize, 0)));
        AcceptButton = btnGuardar;
        CancelButton = btnCancelar;
    }

    private async Task GuardarAsync()
    {
        if (!_validador.Validar())
        {
            return;
        }

        try
        {
            var e = new Equipamiento
            {
                Id = _id,
                Tipo = ((EnumOption<TipoEquipamiento>)_cboTipo.SelectedItem!).Valor,
                Marca = _txtMarca.Text,
                Modelo = _txtModelo.Text,
                FechaCompra = _dtpCompra.Checked ? _dtpCompra.Value.Date : null,
                Precio = (long)Math.Round(_numPrecio.Value * 100m),
                PartidosUsados = (int)_numPartidos.Value,
                EstadoFisico = ((EnumOption<EstadoEquipamiento>)_cboEstado.SelectedItem!).Valor,
                Rating = (int)_numRating.Value,
                Notas = _txtNotas.Text,
                Activo = _chkActivo.Checked,
                TiendaId = (_cboTienda.SelectedItem as OpcionEntidad)?.Id
            };
            await AsyncBackground.EjecutarAsync(() => _servicios.Colecciones.GuardarEquipamientoAsync(e));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el equipamiento");
        }
    }
}
