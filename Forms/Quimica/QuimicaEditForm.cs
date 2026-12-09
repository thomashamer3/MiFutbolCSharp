using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Quimica;

public sealed class QuimicaEditForm : ThemedForm
{
    private sealed record OpcionPartido(long Id, string Texto)
    {
        public override string ToString() => Texto;
    }

    private readonly AppServices _servicios;

    private readonly long _id;

    private readonly ValidadorForm _validador;

    private readonly ComboBox _cboPartido = UiHelper.Combo();

    private readonly TextBox _txtJugador = UiHelper.Texto(maxLength: 100);

    private readonly TextBox _txtPosicion = UiHelper.Texto(maxLength: 40);

    private readonly NumericUpDown _numGoles = UiHelper.Numero(0, 99);

    private readonly NumericUpDown _numAlUsuario = UiHelper.Numero(0, 99);

    private readonly NumericUpDown _numDelUsuario = UiHelper.Numero(0, 99);

    private readonly NumericUpDown _numRating = UiHelper.Numero(1, 10, 5);

    private readonly TextBox _txtComentario = UiHelper.Texto(multiline: true, maxLength: 200);

    public QuimicaEditForm(AppServices servicios, IEnumerable<PartidoListItem> partidos, EstadisticaQuimica? estadistica)
    {
        _servicios = servicios;
        _id = estadistica?.Id ?? 0;
        _validador = new ValidadorForm(this);

        Text = estadistica is null ? "Nueva estadística de compañero" : "Editar estadística de compañero";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(520, 460);
        ClientSize = new Size(620, 600);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        EstadisticaQuimica q = estadistica ?? new EstadisticaQuimica();
        UiHelper.CargarOpciones(_cboPartido, partidos.OrderByDescending(p => p.FechaHora)
            .Select(p => new OpcionPartido(p.Id, $"{p.FechaTexto} · {p.Cancha} · {p.ResultadoTexto}")), seleccionarPrimero: false);
        _cboPartido.SelectedItem = _cboPartido.Items.Cast<OpcionPartido>().FirstOrDefault(o => o.Id == q.PartidoId)
            ?? (_cboPartido.Items.Count > 0 ? _cboPartido.Items[0] : null);
        _txtJugador.Text = q.Jugador;
        _txtPosicion.Text = q.Posicion;
        _numGoles.Value = q.Goles;
        _numAlUsuario.Value = q.AsistenciasAlUsuario;
        _numDelUsuario.Value = q.AsistenciasDelUsuario;
        _numRating.Value = Math.Clamp(q.Rating, 1, 10);
        _txtComentario.Text = q.Comentario;

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblPartido = UiHelper.AgregarFila(tabla, "Partido jugado", _cboPartido, obligatorio: true);
        Label lblJugador = UiHelper.AgregarFila(tabla, "Compañero", _txtJugador, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Posición que jugó", _txtPosicion);
        UiHelper.AgregarFila(tabla, "Goles que metió", _numGoles);
        UiHelper.AgregarFila(tabla, "Veces que te asistió", _numAlUsuario, ayuda: "Asistencias del compañero hacia usted.");
        UiHelper.AgregarFila(tabla, "Veces que le asististe", _numDelUsuario, ayuda: "Asistencias suyas hacia el compañero.");
        UiHelper.AgregarFila(tabla, "Rating (1-10)", _numRating, ayuda: "Cómo lo vio en este partido.");
        UiHelper.AgregarFila(tabla, "Comentario", _txtComentario);
        _validador.Combo(_cboPartido, "el partido", lblPartido);
        _validador.Texto(_txtJugador, "El nombre del compañero", 1, 100, lblJugador);

        var btnGuardar = Grillas.Boton("Guardar", GuardarAsync, primario: true);
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;
        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Química con un compañero", 64, 36, 14f), SizeType.AutoSize, 0),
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
            var q = new EstadisticaQuimica
            {
                Id = _id,
                PartidoId = ((OpcionPartido)_cboPartido.SelectedItem!).Id,
                Jugador = _txtJugador.Text,
                Posicion = _txtPosicion.Text,
                Goles = (int)_numGoles.Value,
                AsistenciasAlUsuario = (int)_numAlUsuario.Value,
                AsistenciasDelUsuario = (int)_numDelUsuario.Value,
                Rating = (int)_numRating.Value,
                Comentario = _txtComentario.Text
            };
            await AsyncBackground.EjecutarAsync(() => _servicios.Quimica.GuardarAsync(q));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar la estadística");
        }
    }
}
