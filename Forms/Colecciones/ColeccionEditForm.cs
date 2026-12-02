using MiFutbolC.Domain.Entities;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Colecciones;

public sealed class ColeccionEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long _id;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: 100);

    private readonly TextBox _txtDescripcion = UiHelper.Texto(multiline: true, maxLength: 300);

    private readonly CheckedListBox _clbItems = new()
    {
        CheckOnClick = true,
        Height = 220,
        IntegralHeight = false,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 9f),
        Margin = new Padding(3, 4, 3, 4),
        Tag = RolTema.Campo
    };

    public ColeccionEditForm(AppServices servicios, IReadOnlyList<InventarioItem> items, Coleccion? coleccion)
    {
        _servicios = servicios;
        _id = coleccion?.Id ?? 0;
        _validador = new ValidadorForm(this);

        Text = coleccion is null ? "Nueva colección" : "Editar colección";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(520, 480);
        ClientSize = new Size(620, 530);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        _txtNombre.Text = coleccion?.Nombre ?? "";
        _txtDescripcion.Text = coleccion?.Descripcion ?? "";
        foreach (InventarioItem item in items)
        {
            _clbItems.Items.Add(item, coleccion is not null && item.ColeccionIds.Contains(coleccion.Id));
        }

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblNombre = UiHelper.AgregarFila(tabla, "Nombre", _txtNombre, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Descripción", _txtDescripcion);
        UiHelper.AgregarFila(tabla, "Ítems", _clbItems, ayuda: items.Count == 0
            ? "El inventario está vacío: cargue ítems en la pestaña Inventario."
            : "Marque los ítems que forman parte de la colección.");
        _validador.Texto(_txtNombre, "El nombre", 1, 100, lblNombre);

        var btnGuardar = Grillas.Boton("Guardar", GuardarAsync, primario: true);
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;
        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Colección", 64, 36, 14f), SizeType.AutoSize, 0),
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
            var coleccion = new Coleccion { Id = _id, Nombre = _txtNombre.Text, Descripcion = _txtDescripcion.Text };
            var items = _clbItems.CheckedItems.Cast<InventarioItem>().Select(i => i.Id).ToList();
            await AsyncBackground.EjecutarAsync(() => _servicios.Colecciones.GuardarColeccionAsync(coleccion, items));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar la colección");
        }
    }
}
