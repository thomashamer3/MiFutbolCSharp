using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Torneos;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Torneos;

public sealed class ResultadoEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly EncuentroTorneo _encuentro;

    private readonly ValidadorForm _validador;

    private readonly NumericUpDown _numLocal = UiHelper.Numero(0, 99);

    private readonly NumericUpDown _numVisitante = UiHelper.Numero(0, 99);

    private readonly ComboBox _cboPenales = UiHelper.Combo();

    private readonly DateTimePicker _dtpFecha = new TemaDateTimePicker
    {
        Format = DateTimePickerFormat.Short,
        Dock = DockStyle.Left,
        Width = 150,
        Font = new Font("Segoe UI", 9f)
    };

    public ResultadoEditForm(AppServices servicios, EncuentroTorneo encuentro)
    {
        _servicios = servicios;
        _encuentro = encuentro;
        _validador = new ValidadorForm(this);

        Text = "Resultado";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(520, 380);
        ClientSize = new Size(580, 380);
        MinimizeBox = false;
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        bool eliminatoria = CalculoTorneos.EsEliminatoria(encuentro.Fase);
        UiHelper.CargarOpciones(_cboPenales, ["(elija)", encuentro.Local, encuentro.Visitante]);
        _numLocal.Value = encuentro.GolesLocal;
        _numVisitante.Value = encuentro.GolesVisitante;
        _cboPenales.SelectedIndex = encuentro.Estado switch
        {
            EstadoEncuentro.PenalesLocal => 1,
            EstadoEncuentro.PenalesVisitante => 2,
            _ => 0
        };
        _dtpFecha.Value = encuentro.Fecha ?? DateTime.Today;

        var tabla = UiHelper.Tabla();
        UiHelper.AgregarFila(tabla, "Fase", UiHelper.Etiqueta(encuentro.Fase));
        UiHelper.AgregarFila(tabla, $"Goles de {encuentro.Local}", _numLocal, obligatorio: true);
        UiHelper.AgregarFila(tabla, $"Goles de {encuentro.Visitante}", _numVisitante, obligatorio: true);
        if (eliminatoria)
        {
            Label lblPenales = UiHelper.AgregarFila(tabla, "Ganó por penales", _cboPenales, "Solo si empataron.");
            _validador.Regla(_cboPenales, "Los penales",
                () => Empate && _cboPenales.SelectedIndex <= 0 ? "Empataron: elija quién ganó por penales." : null,
                lblPenales);
            _numLocal.ValueChanged += (_, _) => _cboPenales.Enabled = Empate;
            _numVisitante.ValueChanged += (_, _) => _cboPenales.Enabled = Empate;
            _cboPenales.Enabled = Empate;
        }
        UiHelper.AgregarFila(tabla, "Fecha", _dtpFecha, obligatorio: true);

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
        raiz.Controls.Add(AppBrand.CrearEncabezado("Resultado del partido", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(tabla, 0, 1);
        raiz.Controls.Add(UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, btnGuardar), 0, 2);
        Controls.Add(raiz);

        AcceptButton = btnGuardar;
        CancelButton = btnCancelar;
    }

    private bool Empate => _numLocal.Value == _numVisitante.Value;

    private async Task GuardarAsync()
    {
        if (!_validador.Validar())
        {
            return;
        }

        try
        {
            int local = (int)_numLocal.Value, visitante = (int)_numVisitante.Value;
            bool? penales = _cboPenales.SelectedIndex > 0 ? _cboPenales.SelectedIndex == 1 : null;
            DateTime fecha = _dtpFecha.Value;
            await AsyncBackground.EjecutarAsync(() => _servicios.Torneos.RegistrarResultadoAsync(
                _encuentro.TorneoId, _encuentro.Id, local, visitante, penales, fecha));
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el resultado");
        }
    }
}
