using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Globalization;

namespace MiFutbolC.Forms.Recordatorios;

public sealed class RecordatorioEditForm : ThemedForm
{
    private const string Otra = "Otra";

    private readonly AppServices _servicios;

    private readonly long? _id;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtTitulo = UiHelper.Texto(maxLength: 100);

    private readonly TextBox _txtNota = UiHelper.Texto(multiline: true, maxLength: 500);

    private readonly DateTimePicker _dtpFecha = new TemaDateTimePicker
    {
        Format = DateTimePickerFormat.Short,
        Dock = DockStyle.Left,
        Width = 160,
        Font = new Font("Segoe UI", 9f)
    };

    private readonly DateTimePicker _dtpHora = new TemaDateTimePicker
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "HH:mm",
        ShowUpDown = true,
        ShowCheckBox = true,
        Checked = false,
        Dock = DockStyle.Left,
        Width = 110,
        Value = DateTime.Today.AddHours(20),
        Font = new Font("Segoe UI", 9f)
    };

    private readonly ComboBox _cboPeriodicidad = UiHelper.Combo();

    private readonly DateTimePicker _dtpFin = new TemaDateTimePicker
    {
        Format = DateTimePickerFormat.Short,
        ShowCheckBox = true,
        Checked = false,
        Dock = DockStyle.Left,
        Width = 160,
        Font = new Font("Segoe UI", 9f)
    };

    private readonly ComboBox _cboTematica = UiHelper.Combo();

    private readonly TextBox _txtOtra = UiHelper.Texto(maxLength: 50);

    private readonly CheckBox _chkCompletado = UiHelper.Check("Completado");

    public RecordatorioEditForm(AppServices servicios, long? id)
    {
        _servicios = servicios;
        _id = id;
        _validador = new ValidadorForm(this);

        Text = id.HasValue ? "Editar recordatorio" : "Nuevo recordatorio";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(520, 480);
        MinimizeBox = false;
        ClientSize = new Size(600, 560);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        UiHelper.CargarComboEnum(_cboPeriodicidad, EnumHelper.Opciones<Periodicidad>());
        UiHelper.CargarOpciones(_cboTematica, Recordatorio.Tematicas);
        _txtOtra.PlaceholderText = "Escriba la temática";

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblTitulo = UiHelper.AgregarFila(tabla, "Título", _txtTitulo, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Nota", _txtNota);
        UiHelper.AgregarFila(tabla, "Fecha", _dtpFecha, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Hora", _dtpHora, "Sin marcar: todo el día.");
        Label lblPeriodicidad = UiHelper.AgregarFila(tabla, "Periodicidad", _cboPeriodicidad, obligatorio: true);
        Label lblFin = UiHelper.AgregarFila(tabla, "Fecha de fin", _dtpFin, "Solo para recurrentes. Sin marcar: sin fin.");
        UiHelper.AgregarFila(tabla, "Temática", _cboTematica);
        UiHelper.AgregarFila(tabla, "Otra temática", _txtOtra);
        UiHelper.AgregarFila(tabla, "Estado", _chkCompletado);

        _validador.Texto(_txtTitulo, "El título", 1, 100, lblTitulo);
        _validador.Combo(_cboPeriodicidad, "la periodicidad", lblPeriodicidad);
        _validador.Regla(_dtpFin, "La fecha de fin",
            () => EsRecurrente && _dtpFin.Checked && _dtpFin.Value.Date < _dtpFecha.Value.Date
                ? "La fecha de fin no puede ser anterior a la fecha."
                : null,
            lblFin);

        _cboPeriodicidad.SelectedIndexChanged += (_, _) => _dtpFin.Enabled = EsRecurrente;
        _cboTematica.SelectedIndexChanged += (_, _) => _txtOtra.Enabled = EsOtra;
        _dtpFin.Enabled = false;
        _txtOtra.Enabled = false;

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
        raiz.Controls.Add(AppBrand.CrearEncabezado("Recordatorios", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(UiHelper.PanelDesplazable(tabla), 0, 1);
        raiz.Controls.Add(UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, btnGuardar), 0, 2);
        Controls.Add(raiz);

        AcceptButton = btnGuardar;
        CancelButton = btnCancelar;

        if (id.HasValue)
        {
            Shown += async (_, _) => await CargarAsync();
        }
    }

    private bool EsRecurrente
        => _cboPeriodicidad.SelectedItem is EnumOption<Periodicidad> o && o.Valor != Periodicidad.UnaVez;

    private bool EsOtra => _cboTematica.SelectedItem as string == Otra;

    private async Task CargarAsync()
    {
        try
        {
            var r = await AsyncBackground.EjecutarAsync(() => _servicios.Recordatorios.ObtenerAsync(_id!.Value));
            if (r is null)
            {
                UiHelper.Informar(this, "El recordatorio ya no existe.");
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            _txtTitulo.Text = r.Titulo;
            _txtNota.Text = r.Nota;
            _dtpFecha.Value = r.Fecha;
            _dtpHora.Checked = r.Hora.Length > 0;
            if (r.Hora.Length > 0)
            {
                _dtpHora.Value = r.FechaHora;
            }
            UiHelper.SeleccionarValor(_cboPeriodicidad, r.Periodicidad);
            _dtpFin.Checked = r.FechaFin.HasValue;
            if (r.FechaFin.HasValue)
            {
                _dtpFin.Value = r.FechaFin.Value;
            }

            int indice = _cboTematica.Items.IndexOf(r.Tematica);
            _cboTematica.SelectedIndex = indice >= 0 ? indice : _cboTematica.Items.IndexOf(Otra);
            _txtOtra.Text = indice >= 0 ? "" : r.Tematica;
            _chkCompletado.Checked = r.Completado;
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cargar el recordatorio");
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
            string otra = _txtOtra.Text.Trim();
            var r = new Recordatorio
            {
                Id = _id ?? 0,
                Titulo = _txtTitulo.Text,
                Nota = _txtNota.Text,
                Fecha = _dtpFecha.Value.Date,
                Hora = _dtpHora.Checked ? _dtpHora.Value.ToString("HH:mm", CultureInfo.InvariantCulture) : "",
                Periodicidad = ((EnumOption<Periodicidad>)_cboPeriodicidad.SelectedItem!).Valor,
                FechaFin = _dtpFin.Checked ? _dtpFin.Value.Date : null,
                Tematica = EsOtra && otra.Length > 0 ? otra : _cboTematica.SelectedItem as string ?? Otra,
                Completado = _chkCompletado.Checked
            };

            await AsyncBackground.EjecutarAsync(
                () => _servicios.Recordatorios.GuardarAsync(r, esNuevo: !_id.HasValue));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el recordatorio");
        }
    }
}
