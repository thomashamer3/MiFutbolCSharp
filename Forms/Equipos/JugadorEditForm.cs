using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Services;
using System.ComponentModel;

namespace MiFutbolC.Forms.Equipos;

/// <summary>Edita un jugador en memoria; se guarda en la base junto con el equipo.</summary>
public sealed class JugadorEditForm : ThemedForm
{
    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: 100);

    private readonly NumericUpDown _numNumero = UiHelper.Numero(0, 99);

    private readonly ComboBox _cboPosicion = UiHelper.Combo();

    private readonly CheckBox _chkCapitan = UiHelper.Check("Es el capitán");

    /// <param name="otros">Resto del plantel, para validar dorsal y arquero.</param>
    public JugadorEditForm(Jugador? jugador, IReadOnlyList<Jugador> otros)
    {
        var validador = new ValidadorForm(this);
        Text = jugador is null ? "Nuevo jugador" : "Editar jugador";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(480, 340);
        ClientSize = new Size(520, 340);
        MinimizeBox = false;
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        UiHelper.CargarComboEnum(_cboPosicion, EnumHelper.Opciones<PosicionJugador>());
        _txtNombre.Text = jugador?.Nombre ?? "";
        _numNumero.Value = jugador?.Numero ?? EquipoService.SiguienteNumero(otros);
        UiHelper.SeleccionarValor(_cboPosicion, jugador?.Posicion ?? PosicionJugador.Delantero);
        _chkCapitan.Checked = jugador?.EsCapitan ?? false;

        var tabla = UiHelper.Tabla();
        Label lblNombre = UiHelper.AgregarFila(tabla, "Nombre", _txtNombre, obligatorio: true);
        Label lblNumero = UiHelper.AgregarFila(tabla, "Dorsal", _numNumero, obligatorio: true);
        Label lblPosicion = UiHelper.AgregarFila(tabla, "Posición", _cboPosicion, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Capitán", _chkCapitan, "Si ya había otro capitán, deja de serlo.");

        validador.Texto(_txtNombre, "El nombre", 1, 100, lblNombre);
        validador.Regla(_numNumero, "El dorsal", () =>
        {
            try
            {
                // Sin capitán: el formulario del equipo le quita la cinta al anterior.
                Jugador prueba = Leer();
                prueba.EsCapitan = false;
                EquipoService.ValidarJugador(prueba, otros);
                return null;
            }
            catch (ValidationException ex)
            {
                return ex.Message;
            }
        }, lblNumero);
        validador.Combo(_cboPosicion, "la posición", lblPosicion);

        var btnGuardar = UiHelper.Boton("Aceptar", primario: true);
        btnGuardar.Click += (_, _) =>
        {
            if (validador.Validar())
            {
                Resultado = Leer();
                DialogResult = DialogResult.OK;
            }
        };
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
        raiz.Controls.Add(AppBrand.CrearEncabezado("Jugador", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(tabla, 0, 1);
        raiz.Controls.Add(UiHelper.PanelAcciones(validador.Resumen, btnCancelar, btnGuardar), 0, 2);
        Controls.Add(raiz);

        AcceptButton = btnGuardar;
        CancelButton = btnCancelar;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Jugador? Resultado { get; private set; }

    private Jugador Leer() => new()
    {
        Nombre = _txtNombre.Text.Trim(),
        Numero = (int)_numNumero.Value,
        Posicion = (_cboPosicion.SelectedItem as EnumOption<PosicionJugador>)?.Valor ?? PosicionJugador.Delantero,
        EsCapitan = _chkCapitan.Checked
    };
}
