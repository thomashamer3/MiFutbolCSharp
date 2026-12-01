using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Lesiones;

public sealed class LesionListForm : ListFormBase
{
    private readonly ComboBox _cboEstado = UiHelper.Combo();

    public LesionListForm(AppServices servicios) : base(servicios, "Lesiones")
    {
        AgregarBoton("Nuevo", async (_, _) => await AbrirEditorAsync(null));
        AgregarBoton("Editar", async (_, _) => await EditarSeleccionadoAsync());
        AgregarBoton("Eliminar", async (_, _) => await EliminarSeleccionadoAsync());
        AgregarSeparador();
        AgregarBoton("Avanzar estado", async (_, _) => await AvanzarEstadoAsync());
        AgregarSeparador();
        AgregarBoton("Exportar", async (_, _) => await ExportarAsync("lesiones"));

        _cboEstado.Width = 160;
        _cboEstado.Dock = DockStyle.None;
    }

    protected override void CrearColumnas()
    {
        UiHelper.AgregarColumna(Grid, nameof(LesionListItem.Id), "ID", 45);
        UiHelper.AgregarColumna(Grid, nameof(LesionListItem.Jugador), "Jugador", 100);
        UiHelper.AgregarColumna(Grid, nameof(LesionListItem.Tipo), "Tipo", 110);
        UiHelper.AgregarColumna(Grid, nameof(LesionListItem.Descripcion), "Descripción", 170);
        UiHelper.AgregarColumna(Grid, nameof(LesionListItem.FechaTexto), "Fecha", 105);
        UiHelper.AgregarColumna(Grid, nameof(LesionListItem.Camiseta), "Camiseta", 110);
        UiHelper.AgregarColumna(Grid, nameof(LesionListItem.EstadoTexto), "Estado", 110);
        UiHelper.AgregarColumna(Grid, nameof(LesionListItem.Partido), "Partido", 130);
        UiHelper.AgregarColumna(Grid, nameof(LesionListItem.Cancha), "Cancha", 120);
    }

    protected override void CrearFiltros()
    {
        var opciones = new List<FiltroOpcion<EstadoLesion>> { new(null, "(Todos)") };
        opciones.AddRange(EnumHelper.Opciones<EstadoLesion>()
            .Select(o => new FiltroOpcion<EstadoLesion>(o.Valor, o.Texto)));

        UiHelper.CargarOpciones(_cboEstado, opciones);
        _cboEstado.SelectedIndexChanged += (_, _) => ProgramarRecarga();

        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Estado:", _cboEstado));
    }

    protected override async Task CargarAsync()
    {
        var estado = (_cboEstado.SelectedItem as FiltroOpcion<EstadoLesion>)?.Valor;
        string buscar = TxtBuscar.Text;
        var lista = await EnSegundoPlano(() =>
            Servicios.Lesiones.ObtenerListaAsync(estado, buscar));
        MostrarLista(lista);
    }

    protected override Task CrearAsync() => AbrirEditorAsync(null);

    protected override async Task EditarAsync(long id)
    {
        var lesion = await Servicios.Lesiones.ObtenerAsync(id);
        if (lesion is null)
        {
            UiHelper.Informar(this, "La lesión ya no existe.");
            await RecargarAsync();
            return;
        }

        await AbrirEditorAsync(id);
    }

    protected override async Task EliminarAsync(long id)
    {
        if (!UiHelper.Confirmar(this, "¿Eliminar definitivamente la lesión?"))
        {
            return;
        }

        try
        {
            await Servicios.Lesiones.EliminarAsync(id);
            UiHelper.Informar(this, "Registro eliminado correctamente.");
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar la lesión");
        }
    }

    private async Task AvanzarEstadoAsync()
    {
        if (IdSeleccionado is not long id)
        {
            UiHelper.Informar(this, "Seleccione una lesión.");
            return;
        }

        try
        {
            EstadoLesion nuevo = await EnSegundoPlano(() => Servicios.Lesiones.AvanzarEstadoAsync(id));
            await RecargarAsync();
            UiHelper.Informar(this, $"La lesión pasó a {nuevo.Descripcion()}.");
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "avanzar el estado de la lesión");
        }
    }

    private async Task EditarSeleccionadoAsync()
    {
        if (IdSeleccionado is long id)
        {
            await EditarAsync(id);
        }
    }

    private async Task EliminarSeleccionadoAsync()
    {
        if (IdSeleccionado is long id)
        {
            await EliminarAsync(id);
        }
    }

    private async Task AbrirEditorAsync(long? id)
    {
        using var formulario = new LesionEditForm(Servicios, id);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await RecargarAsync();
        }
    }
}