using MiFutbolC.Domain.Entities;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Temporadas;

public sealed class TemporadaEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long? _id;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: 100);

    private readonly TextBox _txtDescripcion = UiHelper.Texto(multiline: true, maxLength: 500);

    private readonly DateTimePicker _dtpInicio = Fecha(1, 1);

    private readonly DateTimePicker _dtpFin = Fecha(12, 31);

    private readonly CheckedListBox _clbTorneos = new()
    {
        CheckOnClick = true,
        IntegralHeight = false,
        Height = 150,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 9f),
        BorderStyle = BorderStyle.FixedSingle,
        Tag = RolTema.Campo
    };

    public TemporadaEditForm(AppServices servicios, long? id)
    {
        _servicios = servicios;
        _id = id;
        _validador = new ValidadorForm(this);

        Text = id.HasValue ? "Editar temporada" : "Nueva temporada";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(600, 540);
        ClientSize = new Size(640, 560);
        MinimizeBox = false;
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblNombre = UiHelper.AgregarFila(tabla, "Nombre", _txtNombre, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Inicio", _dtpInicio, obligatorio: true);
        Label lblFin = UiHelper.AgregarFila(tabla, "Fin", _dtpFin, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Descripción", _txtDescripcion);
        UiHelper.AgregarFila(tabla, "Torneos", _clbTorneos, "Solo aparecen los torneos que no están en otra temporada.");

        _validador.Texto(_txtNombre, "El nombre", 1, 100, lblNombre);
        _validador.Regla(_dtpFin, "La fecha de fin",
            () => _dtpFin.Value.Date < _dtpInicio.Value.Date ? "La fecha de fin no puede ser anterior al inicio." : null,
            lblFin);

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
        raiz.Controls.Add(AppBrand.CrearEncabezado("Temporada", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(UiHelper.PanelDesplazable(tabla), 0, 1);
        raiz.Controls.Add(UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, btnGuardar), 0, 2);
        Controls.Add(raiz);

        CancelButton = btnCancelar;
        Shown += async (_, _) => await CargarAsync();
    }

    private static TemaDateTimePicker Fecha(int mes, int dia) => new()
    {
        Format = DateTimePickerFormat.Short,
        Dock = DockStyle.Left,
        Width = 150,
        Value = new DateTime(DateTime.Today.Year, mes, dia),
        Font = new Font("Segoe UI", 9f)
    };

    private async Task CargarAsync()
    {
        try
        {
            var (temporadas, torneos) = await AsyncBackground.EjecutarAsync(async () => (
                await _servicios.Temporadas.ObtenerTodasAsync(),
                await _servicios.Torneos.ObtenerFichasAsync()));
            if (IsDisposed)
            {
                return;
            }

            Temporada? actual = temporadas.FirstOrDefault(t => t.Id == _id);
            if (_id.HasValue && actual is null)
            {
                UiHelper.Informar(this, "La temporada ya no existe.");
                DialogResult = DialogResult.Cancel;
                return;
            }

            var ajenos = temporadas.Where(t => t.Id != _id).SelectMany(t => t.TorneoIds).ToHashSet();
            foreach (TorneoFicha f in torneos.Where(f => !ajenos.Contains(f.Id)))
            {
                _clbTorneos.Items.Add(new OpcionEntidad(f.Id, f.Nombre), actual?.TorneoIds.Contains(f.Id) == true);
            }

            if (actual is not null)
            {
                _txtNombre.Text = actual.Nombre;
                _txtDescripcion.Text = actual.Descripcion;
                _dtpInicio.Value = actual.Inicio;
                _dtpFin.Value = actual.Fin;
            }
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cargar la temporada");
            DialogResult = DialogResult.Cancel;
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
            var t = new Temporada
            {
                Id = _id ?? 0,
                Nombre = _txtNombre.Text,
                Descripcion = _txtDescripcion.Text,
                Inicio = _dtpInicio.Value.Date,
                Fin = _dtpFin.Value.Date,
                TorneoIds = _clbTorneos.CheckedItems.Cast<OpcionEntidad>().Select(o => o.Id!.Value).ToList()
            };
            await AsyncBackground.EjecutarAsync(() => _servicios.Temporadas.GuardarAsync(t, esNueva: !_id.HasValue));
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar la temporada");
        }
    }
}
