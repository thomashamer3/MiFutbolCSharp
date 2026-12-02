using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Colecciones;

public sealed class InventarioItemEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long _id;

    private readonly ValidadorForm _validador;

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly ComboBox _cboCamiseta = UiHelper.Combo();

    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: 120);

    private readonly ComboBox _cboEstado = UiHelper.Combo();

    private readonly NumericUpDown _numValor = UiHelper.Dinero();

    private readonly DateTimePicker _dtpCompra = new TemaDateTimePicker
    {
        Format = DateTimePickerFormat.Short,
        ShowCheckBox = true,
        Checked = false,
        Dock = DockStyle.Left,
        Width = 160,
        Font = new Font("Segoe UI", 9f)
    };

    /// <param name="servicios">Servicios de la aplicación.</param>
    /// <param name="camisetas">Camisetas sin ítem en el inventario, más la del ítem que se edita.</param>
    /// <param name="item">Ítem a editar; nulo para uno nuevo.</param>
    public InventarioItemEditForm(AppServices servicios, IReadOnlyList<Camiseta> camisetas, InventarioItem? item)
    {
        _servicios = servicios;
        _id = item?.Id ?? 0;
        _validador = new ValidadorForm(this);

        Text = item is null ? "Nuevo ítem del inventario" : "Editar ítem del inventario";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(520, 460);
        ClientSize = new Size(620, 460);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        UiHelper.CargarComboEnum(_cboTipo, EnumHelper.Opciones<TipoInventario>());
        UiHelper.CargarComboEnum(_cboEstado, EnumHelper.Opciones<EstadoInventario>());
        var opciones = camisetas.Select(c => new OpcionEntidad(c.Id, c.Nombre)).Prepend(new(null, "(Sin vincular)")).ToList();
        UiHelper.CargarOpciones(_cboCamiseta, opciones);

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblTipo = UiHelper.AgregarFila(tabla, "Tipo", _cboTipo, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Camiseta", _cboCamiseta, ayuda: "Solo aparecen las que todavía no están en el inventario.");
        Label lblNombre = UiHelper.AgregarFila(tabla, "Nombre", _txtNombre, ayuda: "Con una camiseta vinculada se usa el nombre de ella.");
        UiHelper.AgregarFila(tabla, "Estado", _cboEstado, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Valor estimado", _numValor);
        UiHelper.AgregarFila(tabla, "Fecha de compra", _dtpCompra);
        _validador.Combo(_cboTipo, "un tipo", lblTipo);
        _validador.Regla(_txtNombre, "Nombre",
            () => CamisetaElegida is null && _txtNombre.Text.Trim().Length == 0
                ? "Escriba un nombre o vincule una camiseta." : null,
            lblNombre);

        _cboTipo.SelectedIndexChanged += (_, _) => ActualizarCampos();
        _cboCamiseta.SelectedIndexChanged += (_, _) => ActualizarCampos();
        if (item is not null)
        {
            UiHelper.SeleccionarValor(_cboTipo, item.Tipo);
            UiHelper.SeleccionarValor(_cboEstado, item.Estado);
            _cboCamiseta.SelectedIndex = Math.Max(0, opciones.FindIndex(o => o.Id == item.CamisetaId));
            _txtNombre.Text = item.Nombre;
            _numValor.Value = Math.Clamp(item.Valor / 100m, _numValor.Minimum, _numValor.Maximum);
            _dtpCompra.Value = item.FechaCompra ?? DateTime.Today;
            _dtpCompra.Checked = item.FechaCompra.HasValue;
        }
        ActualizarCampos();

        var btnGuardar = Grillas.Boton("Guardar", GuardarAsync, primario: true);
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;
        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Inventario", 64, 36, 14f), SizeType.AutoSize, 0),
            (UiHelper.PanelDesplazable(tabla), SizeType.Percent, 100),
            (UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, btnGuardar), SizeType.AutoSize, 0)));
        AcceptButton = btnGuardar;
        CancelButton = btnCancelar;
    }

    private bool EsCamiseta => _cboTipo.SelectedItem is EnumOption<TipoInventario> { Valor: TipoInventario.Camiseta };

    private long? CamisetaElegida => EsCamiseta ? (_cboCamiseta.SelectedItem as OpcionEntidad)?.Id : null;

    private void ActualizarCampos()
    {
        _cboCamiseta.Enabled = EsCamiseta;
        _txtNombre.Enabled = CamisetaElegida is null;
    }

    private async Task GuardarAsync()
    {
        if (!_validador.Validar())
        {
            return;
        }

        try
        {
            var item = new InventarioItem
            {
                Id = _id,
                Tipo = ((EnumOption<TipoInventario>)_cboTipo.SelectedItem!).Valor,
                CamisetaId = CamisetaElegida,
                Nombre = _txtNombre.Text,
                Estado = ((EnumOption<EstadoInventario>)_cboEstado.SelectedItem!).Valor,
                Valor = (long)Math.Round(_numValor.Value * 100m),
                FechaCompra = _dtpCompra.Checked ? _dtpCompra.Value.Date : null
            };
            await AsyncBackground.EjecutarAsync(() => _servicios.Colecciones.GuardarItemAsync(item));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el ítem");
        }
    }
}
