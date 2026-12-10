using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Botines;

public sealed class BotinListForm : ListFormBase
{
    private readonly ComboBox _cboEstado = UiHelper.Combo();

    public BotinListForm(AppServices servicios) : base(servicios, "Botines")
    {
        AgregarBoton("Nuevo", async (_, _) => await AbrirEditorAsync(null));
        AgregarBoton("Editar", async (_, _) => await EditarSeleccionadoAsync());
        AgregarBoton("Eliminar", async (_, _) => await EliminarSeleccionadoAsync());
        AgregarBoton("Activar/Desactivar", async (_, _) => await CambiarEstadoAsync());
        AgregarBoton("Predeterminado", async (_, _) => await CambiarPredeterminadoAsync());
        AgregarBoton("Sortear", async (_, _) => await CambiarSorteadoAsync());
        AgregarSeparador();
        AgregarBoton("Exportar", async (_, _) => await ExportarAsync("botines"));

        _cboEstado.Width = 150;
        _cboEstado.Dock = DockStyle.None;
    }

    protected override void CrearColumnas()
    {
        UiHelper.AgregarColumna(Grid, nameof(BotinListItem.Id), "ID", 45);
        UiHelper.AgregarColumnaImagen(Grid, nameof(BotinListItem.ImagenRuta));
        UiHelper.AgregarColumna(Grid, nameof(BotinListItem.Nombre), "Nombre", 220);
        UiHelper.AgregarColumna(Grid, nameof(BotinListItem.ActivaTexto), "Activa", 70);
        UiHelper.AgregarColumna(Grid, nameof(BotinListItem.SorteadaTexto), "Sorteada", 80);
        UiHelper.AgregarColumna(Grid, nameof(BotinListItem.PredeterminadoTexto), "Predeterminado", 110);
        UiHelper.AgregarColumna(Grid, nameof(BotinListItem.Usos), "Veces usado", 100);
    }

    protected override void CrearFiltros()
    {
        UiHelper.CargarOpciones(_cboEstado, new List<FiltroOpcion<bool>>
        {
            new(null, "Todos"),
            new(true, "Activos"),
            new(false, "Inactivos")
        });
        _cboEstado.SelectedIndexChanged += (_, _) => ProgramarRecarga();

        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Estado:", _cboEstado));
    }

    protected override async Task CargarAsync()
    {
        bool? activa = (_cboEstado.SelectedItem as FiltroOpcion<bool>)?.Valor;
        string buscar = TxtBuscar.Text;
        var lista = await EnSegundoPlano(() =>
            Servicios.Botines.ObtenerListaAsync(activa, buscar));
        MostrarLista(lista);
    }

    protected override Task CrearAsync() => AbrirEditorAsync(null);

    protected override async Task EditarAsync(long id)
    {
        var botin = await Servicios.Botines.ObtenerAsync(id);
        if (botin is null)
        {
            UiHelper.Informar(this, "El botín ya no existe.");
            await RecargarAsync();
            return;
        }

        await AbrirEditorAsync(id);
    }

    protected override async Task EliminarAsync(long id)
    {
        var botin = await Servicios.Botines.ObtenerAsync(id);
        if (botin is null)
        {
            await RecargarAsync();
            return;
        }

        int usos = await Servicios.Botines.ContarPartidosAsync(id);
        if (usos > 0)
        {
            UiHelper.Informar(this,
                $"El botín está asociado a {usos} partido(s). No se puede eliminar.");
            return;
        }

        if (!UiHelper.Confirmar(this, $"¿Eliminar definitivamente el botín \"{botin.Nombre}\"?"))
        {
            return;
        }

        try
        {
            await Servicios.Botines.EliminarAsync(id);
            UiHelper.Informar(this, "Registro eliminado correctamente.");
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar el botín");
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

    private async Task CambiarEstadoAsync()
    {
        if (IdSeleccionado is not long id)
        {
            return;
        }

        var botin = await Servicios.Botines.ObtenerAsync(id);
        if (botin is null)
        {
            await RecargarAsync();
            return;
        }

        bool nuevoEstado = !botin.Activa;
        if (!UiHelper.Confirmar(this,
                $"¿Desea {(nuevoEstado ? "reactivar" : "desactivar")} el botín \"{botin.Nombre}\"?"))
        {
            return;
        }

        try
        {
            await Servicios.Botines.CambiarActivaAsync(id, nuevoEstado);
            if (!nuevoEstado)
            {
                long? predeterminado = await Servicios.Botines.ObtenerPredeterminadoAsync();
                if (predeterminado == id)
                {
                    await Servicios.Botines.EstablecerPredeterminadoAsync(null);
                }
            }
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cambiar el estado del botín");
        }
    }

    private async Task CambiarPredeterminadoAsync()
    {
        if (IdSeleccionado is not long id || Grid.CurrentRow?.DataBoundItem is not BotinListItem item)
        {
            return;
        }

        try
        {
            if (item.Predeterminado)
            {
                await Servicios.Botines.EstablecerPredeterminadoAsync(null);
                UiHelper.Informar(this, "Se quitó el botín predeterminado.");
            }
            else
            {
                await Servicios.Botines.EstablecerPredeterminadoAsync(id);
                UiHelper.Informar(this, $"El botín \"{item.Nombre}\" es ahora el predeterminado.");
            }
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "establecer el botín predeterminado");
        }
    }

    private async Task CambiarSorteadoAsync()
    {
        if (IdSeleccionado is not long id)
        {
            return;
        }

        var botin = await Servicios.Botines.ObtenerAsync(id);
        if (botin is null)
        {
            await RecargarAsync();
            return;
        }

        try
        {
            await Servicios.Botines.CambiarSorteadaAsync(id, !botin.Sorteada);
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cambiar el estado de sorteo");
        }
    }

    private async Task AbrirEditorAsync(long? id)
    {
        using var formulario = new BotinEditForm(Servicios, id);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await RecargarAsync();
        }
    }
}