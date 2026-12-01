using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Finanzas;

public sealed class MovimientoEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long? _id;

    private readonly ValidadorForm _validador;

    private readonly DateTimePicker _dtpFecha = new TemaDateTimePicker
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy",
        Dock = DockStyle.Left,
        Width = 150,
        Font = new Font("Segoe UI", 9f)
    };

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly ComboBox _cboCategoria = UiHelper.Combo();

    private readonly TextBox _txtDescripcion = UiHelper.Texto(maxLength: 200);

    private readonly NumericUpDown _numMonto = UiHelper.Dinero();

    private readonly TextBox _txtItem = UiHelper.Texto(maxLength: 100);

    public MovimientoEditForm(AppServices servicios, long? id)
    {
        _servicios = servicios;
        _id = id;
        _validador = new ValidadorForm(this);

        Text = id.HasValue ? "Editar movimiento" : "Nuevo movimiento";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(520, 380);
        ClientSize = new Size(600, 420);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        UiHelper.CargarComboEnum(_cboTipo, EnumHelper.Opciones<TipoMovimiento>());
        UiHelper.SeleccionarValor(_cboTipo, TipoMovimiento.Gasto);
        UiHelper.CargarComboEnum(_cboCategoria, EnumHelper.Opciones<CategoriaFinanciera>());
        UiHelper.SeleccionarValor(_cboCategoria, CategoriaFinanciera.Otros);

        var tabla = UiHelper.Tabla();
        UiHelper.AgregarFila(tabla, "Fecha", _dtpFecha, obligatorio: true);
        var lblTipo = UiHelper.AgregarFila(tabla, "Tipo", _cboTipo, obligatorio: true);
        var lblCategoria = UiHelper.AgregarFila(tabla, "Categoría", _cboCategoria, obligatorio: true,
            ayuda: "El precio de los partidos ya se suma solo como \"Canchas (partidos)\".");
        var lblDescripcion = UiHelper.AgregarFila(tabla, "Descripción", _txtDescripcion, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Monto", _numMonto, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Ítem específico", _txtItem,
            ayuda: "Opcional. Por ejemplo, el botín o la camiseta que compró.");

        _validador.Combo(_cboTipo, "un tipo", lblTipo);
        _validador.Combo(_cboCategoria, "una categoría", lblCategoria);
        _validador.Texto(_txtDescripcion, "La descripción", 1, 200, lblDescripcion);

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
        raiz.Controls.Add(AppBrand.CrearEncabezado("Financiamiento", 64, 36, 14f), 0, 0);
        raiz.Controls.Add(tabla, 0, 1);
        raiz.Controls.Add(UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, btnGuardar), 0, 2);
        Controls.Add(raiz);

        AcceptButton = btnGuardar;
        CancelButton = btnCancelar;
        _dtpFecha.Value = DateTime.Today;

        if (id.HasValue)
        {
            Shown += async (_, _) => await CargarAsync(id.Value);
        }
    }

    private async Task CargarAsync(long id)
    {
        try
        {
            var m = await AsyncBackground.EjecutarAsync(() => _servicios.Finanzas.ObtenerAsync(id));
            if (m is null)
            {
                UiHelper.Informar(this, "El movimiento ya no existe.");
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            if (m.Fecha != DateTime.MinValue)
            {
                _dtpFecha.Value = m.Fecha;
            }
            UiHelper.SeleccionarValor(_cboTipo, m.Tipo);
            UiHelper.SeleccionarValor(_cboCategoria, m.Categoria);
            _txtDescripcion.Text = m.Descripcion;
            _numMonto.Value = Math.Clamp(m.Monto / 100m, _numMonto.Minimum, _numMonto.Maximum);
            _txtItem.Text = m.Item;
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cargar el movimiento");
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
            var m = new MovimientoFinanciero
            {
                Id = _id ?? 0,
                Fecha = _dtpFecha.Value.Date,
                Tipo = ((EnumOption<TipoMovimiento>)_cboTipo.SelectedItem!).Valor,
                Categoria = ((EnumOption<CategoriaFinanciera>)_cboCategoria.SelectedItem!).Valor,
                Descripcion = _txtDescripcion.Text,
                Monto = (long)Math.Round(_numMonto.Value * 100m),
                Item = _txtItem.Text
            };

            await AsyncBackground.EjecutarAsync(() => _servicios.Finanzas.GuardarAsync(m, esNuevo: !_id.HasValue));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el movimiento");
        }
    }
}
