using MiFutbolC.Domain.Entities;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Amigos;

public sealed class AmigoEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long? _id;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: 100);

    private readonly ComboBox _cboPosicion = UiHelper.Combo(dropDownList: false);

    private readonly NumericUpDown _numPartidos = UiHelper.Numero(0, Amigo.MaximoEstadistica);

    private readonly NumericUpDown _numGoles = UiHelper.Numero(0, Amigo.MaximoEstadistica);

    private readonly NumericUpDown _numAsistencias = UiHelper.Numero(0, Amigo.MaximoEstadistica);

    private readonly NumericUpDown _numRendimiento = UiHelper.Numero(0, 10);

    private readonly TextBox _txtNotas = UiHelper.Texto(multiline: true, maxLength: 240);

    public AmigoEditForm(AppServices servicios, long? id)
    {
        _servicios = servicios;
        _id = id;
        _validador = new ValidadorForm(this);

        Text = id.HasValue ? "Editar amigo" : "Nuevo amigo";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(500, 440);
        MinimizeBox = false;
        ClientSize = new Size(560, 500);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        _cboPosicion.MaxLength = 40;
        UiHelper.CargarOpciones(_cboPosicion, new[] { "Delantero", "Mediocampista", "Defensor", "Arquero" }, seleccionarPrimero: false);

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblNombre = UiHelper.AgregarFila(tabla, "Nombre", _txtNombre, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Posición", _cboPosicion);
        UiHelper.AgregarFila(tabla, "Partidos", _numPartidos);
        UiHelper.AgregarFila(tabla, "Goles", _numGoles);
        UiHelper.AgregarFila(tabla, "Asistencias", _numAsistencias);
        UiHelper.AgregarFila(tabla, "Mejor rendimiento", _numRendimiento, "De 1 a 10. Con 0 queda sin calificar.");
        UiHelper.AgregarFila(tabla, "Notas", _txtNotas);
        _validador.Texto(_txtNombre, "El nombre", 1, 100, lblNombre);

        var btnGuardar = UiHelper.Boton("Guardar", primario: true);
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;

        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Amigos: los datos quedan solo en su equipo", 62, 34, 14f), SizeType.AutoSize, 0),
            (UiHelper.PanelDesplazable(tabla), SizeType.Percent, 100),
            (UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, btnGuardar), SizeType.AutoSize, 0)));

        AcceptButton = btnGuardar;
        CancelButton = btnCancelar;
        if (id.HasValue)
        {
            Shown += async (_, _) => await CargarAsync();
        }
    }

    private async Task CargarAsync()
    {
        try
        {
            Amigo? a = await AsyncBackground.EjecutarAsync(() => _servicios.Amigos.ObtenerAsync(_id!.Value));
            if (IsDisposed)
            {
                return;
            }
            if (a is null)
            {
                UiHelper.Informar(this, "El amigo ya no existe.");
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            _txtNombre.Text = a.Nombre;
            _cboPosicion.Text = a.Posicion;
            _numPartidos.Value = a.Partidos;
            _numGoles.Value = a.Goles;
            _numAsistencias.Value = a.Asistencias;
            _numRendimiento.Value = a.MejorRendimiento;
            _txtNotas.Text = a.Notas;
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cargar el amigo");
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
            var a = new Amigo
            {
                Id = _id ?? 0,
                Nombre = _txtNombre.Text,
                Posicion = _cboPosicion.Text,
                Partidos = (int)_numPartidos.Value,
                Goles = (int)_numGoles.Value,
                Asistencias = (int)_numAsistencias.Value,
                MejorRendimiento = (int)_numRendimiento.Value,
                Notas = _txtNotas.Text
            };
            await AsyncBackground.EjecutarAsync(() => _servicios.Amigos.GuardarAsync(a, esNuevo: !_id.HasValue));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el amigo");
        }
    }
}