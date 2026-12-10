using MiFutbolC.Domain.Entities;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Botines;

public sealed class BotinEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long? _id;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: 100);

    private readonly CheckBox _chkActiva = UiHelper.Check("Activo");

    private readonly CheckBox _chkSorteada = UiHelper.Check("Sorteada");

    private readonly ImagePicker _imagen = new() { Dock = DockStyle.Fill };

    private readonly Button _btnGuardar;

    public BotinEditForm(AppServices servicios, long? id)
    {
        _servicios = servicios;
        _id = id;
        _validador = new ValidadorForm(this);

        Text = id.HasValue ? "Editar botín" : "Nuevo botín";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(560, 360);
        MaximizeBox = true;
        MinimizeBox = false;
        ClientSize = new Size(620, 400);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblNombre = UiHelper.AgregarFila(tabla, "Nombre", _txtNombre, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Estado", _chkActiva);
        UiHelper.AgregarFila(tabla, "Sorteo", _chkSorteada);
        UiHelper.AgregarFila(tabla, "Imagen", _imagen);

        _validador.Texto(_txtNombre, "El nombre", 2, 100, lblNombre);
        _validador.Regla(_imagen, "La imagen", () =>
            !string.IsNullOrWhiteSpace(_imagen.Ruta) && !File.Exists(_imagen.Ruta)
                ? "El archivo de imagen ya no existe. Vuelva a seleccionarlo."
                : null);

        _btnGuardar = UiHelper.Boton("Guardar", primario: true);
        _btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;

        var panelBotones = UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, _btnGuardar);

        var encabezado = AppBrand.CrearEncabezado("Botines", 62, 34, 14f);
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
        raiz.Controls.Add(encabezado, 0, 0);
        raiz.Controls.Add(UiHelper.PanelDesplazable(tabla), 0, 1);
        raiz.Controls.Add(panelBotones, 0, 2);
        Controls.Add(raiz);

        AcceptButton = _btnGuardar;
        CancelButton = btnCancelar;

        _chkActiva.Checked = true;
        if (id.HasValue)
        {
            Shown += async (_, _) => await CargarAsync();
        }
    }

    private async Task CargarAsync()
    {
        try
        {
            var b = await AsyncBackground.EjecutarAsync(
                () => _servicios.Botines.ObtenerAsync(_id!.Value));
            if (b is null)
            {
                UiHelper.Informar(this, "El botín ya no existe.");
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            _txtNombre.Text = b.Nombre;
            _chkActiva.Checked = b.Activa;
            _chkSorteada.Checked = b.Sorteada;
            _imagen.Ruta = b.ImagenRuta;
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cargar el botín");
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
            var b = new Botin
            {
                Id = _id ?? 0,
                Nombre = _txtNombre.Text,
                Activa = _chkActiva.Checked,
                Sorteada = _chkSorteada.Checked,
                ImagenRuta = _imagen.Ruta
            };

            await AsyncBackground.EjecutarAsync(
                () => _servicios.Botines.GuardarAsync(b, esNuevo: !_id.HasValue));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el botín");
        }
    }
}