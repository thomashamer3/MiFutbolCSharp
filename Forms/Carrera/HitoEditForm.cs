using MiFutbolC.Domain.Carrera;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Carrera;

public sealed class HitoEditForm : ThemedForm
{
    private const string Otro = "Otro";

    private readonly AppServices _servicios;

    private readonly long _id;

    private readonly ValidadorForm _validador;

    private readonly ComboBox _cboPartido = UiHelper.Combo();

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly TextBox _txtTipo = UiHelper.Texto(maxLength: 64);

    private readonly TextBox _txtNota = UiHelper.Texto(multiline: true, maxLength: 240);

    public HitoEditForm(AppServices servicios, IReadOnlyList<PartidoListItem> partidos, HitoCarrera? hito)
    {
        _servicios = servicios;
        _id = hito?.Id ?? 0;
        _validador = new ValidadorForm(this);

        Text = hito is null ? "Nuevo hito" : "Editar hito";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(520, 380);
        ClientSize = new Size(620, 400);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        var opciones = partidos.Select(p => new OpcionEntidad(p.Id, $"{p.FechaTexto} · {AnalisisCarrera.Describir(p)}")).ToList();
        UiHelper.CargarOpciones(_cboPartido, opciones);
        UiHelper.CargarOpciones(_cboTipo, CarreraService.TiposHito.Append(Otro));
        if (hito is not null)
        {
            _cboPartido.SelectedIndex = opciones.FindIndex(o => o.Id == hito.PartidoId);
            bool conocido = CarreraService.TiposHito.Contains(hito.Tipo);
            _cboTipo.SelectedItem = conocido ? hito.Tipo : Otro;
            _txtTipo.Text = conocido ? "" : hito.Tipo;
            _txtNota.Text = hito.Nota;
        }

        var tabla = UiHelper.Tabla();
        var lblPartido = UiHelper.AgregarFila(tabla, "Partido", _cboPartido, obligatorio: true);
        var lblTipo = UiHelper.AgregarFila(tabla, "Tipo", _cboTipo, obligatorio: true);
        var lblPropio = UiHelper.AgregarFila(tabla, "Tipo propio", _txtTipo, ayuda: "Escríbalo si eligió \"Otro\".");
        UiHelper.AgregarFila(tabla, "Nota", _txtNota);
        _validador.Combo(_cboPartido, "un partido", lblPartido);
        _validador.Combo(_cboTipo, "un tipo", lblTipo);
        _validador.Regla(_txtTipo, "Tipo propio",
            () => EsOtro && _txtTipo.Text.Trim().Length == 0 ? "Escriba el tipo de hito." : null, lblPropio);
        _cboTipo.SelectedIndexChanged += (_, _) => _txtTipo.Enabled = EsOtro;
        _txtTipo.Enabled = EsOtro;

        var btnGuardar = UiHelper.Boton("Guardar", primario: true);
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;

        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Carrera: hito", 64, 36, 14f), SizeType.AutoSize, 0),
            (tabla, SizeType.Percent, 100),
            (UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, btnGuardar), SizeType.AutoSize, 0)));

        AcceptButton = btnGuardar;
        CancelButton = btnCancelar;
    }

    private bool EsOtro => Equals(_cboTipo.SelectedItem, Otro);

    private async Task GuardarAsync()
    {
        if (!_validador.Validar())
        {
            return;
        }

        try
        {
            var h = new HitoCarrera
            {
                Id = _id,
                PartidoId = ((OpcionEntidad)_cboPartido.SelectedItem!).Id ?? 0,
                Tipo = EsOtro ? _txtTipo.Text : (string)_cboTipo.SelectedItem!,
                Nota = _txtNota.Text
            };
            await AsyncBackground.EjecutarAsync(() => _servicios.Carrera.GuardarHitoAsync(h));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el hito");
        }
    }
}
