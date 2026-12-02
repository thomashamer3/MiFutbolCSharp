using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Tiendas;

public sealed class TiendaEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long _id;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: 100);

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly TextBox _txtUrl = UiHelper.Texto(maxLength: 1024);

    private readonly TextBox _txtDireccion = UiHelper.Texto(maxLength: 300);

    private readonly TextBox _txtTelefono = UiHelper.Texto(maxLength: 50);

    private readonly TextBox _txtWhatsapp = UiHelper.Texto(maxLength: 50);

    private readonly TextBox _txtInstagram = UiHelper.Texto(maxLength: 100);

    private readonly TextBox _txtEmail = UiHelper.Texto(maxLength: 100);

    private readonly CheckedListBox _clbProductos = new()
    {
        CheckOnClick = true,
        Height = 100,
        IntegralHeight = false,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 9f),
        Margin = new Padding(3, 4, 3, 4),
        Tag = RolTema.Campo
    };

    private readonly ComboBox _cboRango = UiHelper.Combo();

    private readonly NumericUpDown _numRating = UiHelper.Numero(0, 10);

    private readonly CheckBox _chkEnvio = UiHelper.Check("Hace envíos");

    private readonly CheckBox _chkMercadoPago = UiHelper.Check("Acepta MercadoPago");

    private readonly CheckBox _chkFavorito = UiHelper.Check("Favorita");

    private readonly TextBox _txtNotas = UiHelper.Texto(multiline: true, maxLength: 500);

    public TiendaEditForm(AppServices servicios, Tienda? tienda)
    {
        _servicios = servicios;
        _id = tienda?.Id ?? 0;
        _validador = new ValidadorForm(this);

        Text = tienda is null ? "Nueva tienda" : "Editar tienda";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(560, 500);
        ClientSize = new Size(660, 800);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        Tienda t = tienda ?? new Tienda();
        UiHelper.CargarComboEnum(_cboTipo, EnumHelper.Opciones<TipoTienda>());
        UiHelper.CargarComboEnum(_cboRango, EnumHelper.Opciones<RangoPrecio>());
        UiHelper.SeleccionarValor(_cboTipo, t.Tipo);
        UiHelper.SeleccionarValor(_cboRango, t.RangoPrecio);
        _clbProductos.DisplayMember = nameof(EnumOption<ProductosTienda>.Texto);
        foreach (EnumOption<ProductosTienda> o in EnumHelper.OpcionesSinCero<ProductosTienda>())
        {
            _clbProductos.Items.Add(o, t.Productos.HasFlag(o.Valor));
        }
        _txtNombre.Text = t.Nombre;
        _txtUrl.Text = t.Url;
        _txtUrl.PlaceholderText = "https://...";
        _txtDireccion.Text = t.Direccion;
        _txtTelefono.Text = t.Telefono;
        _txtWhatsapp.Text = t.Whatsapp;
        _txtInstagram.Text = t.Instagram;
        _txtEmail.Text = t.Email;
        _numRating.Value = t.Rating;
        _chkEnvio.Checked = t.TieneEnvio;
        _chkMercadoPago.Checked = t.MercadoPago;
        _chkFavorito.Checked = t.Favorito;
        _txtNotas.Text = t.Notas;

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblNombre = UiHelper.AgregarFila(tabla, "Nombre", _txtNombre, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Tipo", _cboTipo, obligatorio: true);
        Label lblUrl = UiHelper.AgregarFila(tabla, "Sitio web", _txtUrl);
        UiHelper.AgregarFila(tabla, "Dirección", _txtDireccion);
        UiHelper.AgregarFila(tabla, "Teléfono", _txtTelefono);
        UiHelper.AgregarFila(tabla, "WhatsApp", _txtWhatsapp);
        UiHelper.AgregarFila(tabla, "Instagram", _txtInstagram);
        UiHelper.AgregarFila(tabla, "Correo electrónico", _txtEmail);
        UiHelper.AgregarFila(tabla, "Productos que vende", _clbProductos);
        UiHelper.AgregarFila(tabla, "Rango de precio", _cboRango);
        UiHelper.AgregarFila(tabla, "Calificación (0-10)", _numRating, ayuda: "0: sin calificar.");
        UiHelper.AgregarFila(tabla, "Servicios", _chkEnvio);
        UiHelper.AgregarFila(tabla, "", _chkMercadoPago);
        UiHelper.AgregarFila(tabla, "", _chkFavorito);
        UiHelper.AgregarFila(tabla, "Notas", _txtNotas);
        _validador.Texto(_txtNombre, "El nombre", 1, 100, lblNombre);
        _validador.Regla(_txtUrl, "Sitio web", () =>
        {
            if (_txtUrl.Text.Trim().Length > 0)
            {
                ReferenciaExterna.ValidarWeb(_txtUrl.Text);
            }
            return null;
        }, lblUrl);

        var btnGuardar = Grillas.Boton("Guardar", GuardarAsync, primario: true);
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;
        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Tienda", 64, 36, 14f), SizeType.AutoSize, 0),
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
            var t = new Tienda
            {
                Id = _id,
                Nombre = _txtNombre.Text,
                Tipo = ((EnumOption<TipoTienda>)_cboTipo.SelectedItem!).Valor,
                Url = _txtUrl.Text,
                Direccion = _txtDireccion.Text,
                Telefono = _txtTelefono.Text,
                Whatsapp = _txtWhatsapp.Text,
                Instagram = _txtInstagram.Text,
                Email = _txtEmail.Text,
                Productos = _clbProductos.CheckedItems.Cast<EnumOption<ProductosTienda>>()
                    .Aggregate(ProductosTienda.Ninguno, (total, o) => total | o.Valor),
                RangoPrecio = ((EnumOption<RangoPrecio>)_cboRango.SelectedItem!).Valor,
                TieneEnvio = _chkEnvio.Checked,
                MercadoPago = _chkMercadoPago.Checked,
                Rating = (int)_numRating.Value,
                Favorito = _chkFavorito.Checked,
                Notas = _txtNotas.Text
            };
            await AsyncBackground.EjecutarAsync(() => _servicios.Tiendas.GuardarAsync(t));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar la tienda");
        }
    }
}
