using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Canchas;

public sealed class CanchaListForm : ListFormBase
{
    private readonly ComboBox _cboEstado = UiHelper.Combo();

    public CanchaListForm(AppServices servicios) : base(servicios, "Canchas")
    {
        AgregarBoton("Nueva simple", async (_, _) => await AbrirEditorAsync(null, false));
        AgregarBoton("Nueva completa", async (_, _) => await AbrirEditorAsync(null, true));
        AgregarBoton("Editar", async (_, _) => await EditarSeleccionadaAsync());
        AgregarBoton("Eliminar", async (_, _) => await EliminarSeleccionadaAsync());
        AgregarBoton("Activar/Desactivar", async (_, _) => await CambiarEstadoAsync());
        AgregarSeparador();
        AgregarBoton("Exportar", async (_, _) => await ExportarAsync("canchas"));

        _cboEstado.Width = 150;
        _cboEstado.Dock = DockStyle.None;
    }

    protected override void CrearColumnas()
    {
        UiHelper.AgregarColumna(Grid, nameof(CanchaListItem.Id), "ID", 45);
        UiHelper.AgregarColumnaImagen(Grid, nameof(CanchaListItem.ImagenRuta));
        UiHelper.AgregarColumna(Grid, nameof(CanchaListItem.Nombre), "Nombre", 150);
        UiHelper.AgregarColumna(Grid, nameof(CanchaListItem.Localidad), "Localidad", 100);
        UiHelper.AgregarColumna(Grid, nameof(CanchaListItem.TipoTexto), "Tipo", 100);
        UiHelper.AgregarColumna(Grid, nameof(CanchaListItem.SuperficieTexto), "Superficie", 100);
        UiHelper.AgregarColumna(Grid, nameof(CanchaListItem.TechadaTexto), "Techada", 70);
        UiHelper.AgregarColumna(Grid, nameof(CanchaListItem.PrecioDia), "Precio día", 80, "N2");
        UiHelper.AgregarColumna(Grid, nameof(CanchaListItem.PrecioNoche), "Precio noche", 90, "N2");
        UiHelper.AgregarColumna(Grid, nameof(CanchaListItem.ActivaTexto), "Activa", 55);
        UiHelper.AgregarColumna(Grid, nameof(CanchaListItem.Partidos), "Partidos", 65);
    }

    protected override void CrearFiltros()
    {
        UiHelper.CargarOpciones(_cboEstado, new List<FiltroOpcion<bool>>
        {
            new(null, "Todas"),
            new(true, "Activas"),
            new(false, "Inactivas")
        });
        _cboEstado.SelectedIndexChanged += (_, _) => ProgramarRecarga();

        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Estado:", _cboEstado));
    }

    protected override async Task CargarAsync()
    {
        bool? activa = (_cboEstado.SelectedItem as FiltroOpcion<bool>)?.Valor;
        string buscar = TxtBuscar.Text;
        var lista = await EnSegundoPlano(() =>
            Servicios.Canchas.ObtenerListaAsync(activa, buscar));
        MostrarLista(lista);
    }

    protected override Task CrearAsync() => AbrirEditorAsync(null, true);

    protected override async Task EditarAsync(long id)
    {
        var cancha = await Servicios.Canchas.ObtenerAsync(id);
        if (cancha is null)
        {
            UiHelper.Informar(this, "La cancha ya no existe.");
            await RecargarAsync();
            return;
        }

        bool completa = !string.IsNullOrWhiteSpace(cancha.Localidad)
            || cancha.TipoCancha != 0
            || cancha.Telefono.Length > 0
            || cancha.TechadaEstado != 2;

        await AbrirEditorAsync(id, completa);
    }

    protected override async Task EliminarAsync(long id)
    {
        var cancha = await Servicios.Canchas.ObtenerAsync(id);
        if (cancha is null)
        {
            await RecargarAsync();
            return;
        }

        int partidos = await Servicios.Canchas.ContarPartidosAsync(id);
        if (partidos == 0)
        {
            if (!UiHelper.Confirmar(this, $"¿Eliminar definitivamente la cancha \"{cancha.Nombre}\"?"))
            {
                return;
            }

            try
            {
                await Servicios.Canchas.EliminarAsync(id);
                UiHelper.Informar(this, "Registro eliminado correctamente.");
                await RecargarAsync();
            }
            catch (Exception ex)
            {
                UiHelper.MostrarError(this, ex, "eliminar la cancha");
            }
            return;
        }

        var destinos = await Servicios.Canchas.ObtenerDestinosAsync(id);
        var opciones = destinos.Select(c => new OpcionDestino { Id = c.Id, Nombre = c.Nombre }).ToList();
        using var dialogo = new DeleteConflictForm(
            $"La cancha \"{cancha.Nombre}\"", partidos, opciones, "cancha");

        if (dialogo.ShowDialog(this) != DialogResult.OK
            || dialogo.Resultado.Opcion == DeleteConflictChoice.Cancelar)
        {
            return;
        }

        try
        {
            switch (dialogo.Resultado.Opcion)
            {
                case DeleteConflictChoice.Reasignar when dialogo.Resultado.DestinoId is long destino:
                    await Servicios.Canchas.ReasignarYEliminarAsync(id, destino);
                    break;

                case DeleteConflictChoice.Cascada:
                    await Servicios.Canchas.EliminarConPartidosAsync(id);
                    break;

                case DeleteConflictChoice.Retirar:
                    await Servicios.Canchas.CambiarActivaAsync(id, false);
                    break;

                default:
                    return;
            }

            UiHelper.Informar(this, "Operación completada correctamente.");
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "resolver la eliminación de la cancha");
        }
    }

    private async Task EditarSeleccionadaAsync()
    {
        if (IdSeleccionado is long id)
        {
            await EditarAsync(id);
        }
    }

    private async Task EliminarSeleccionadaAsync()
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

        var cancha = await Servicios.Canchas.ObtenerAsync(id);
        if (cancha is null)
        {
            await RecargarAsync();
            return;
        }

        bool nuevoEstado = !cancha.Activa;
        string accion = nuevoEstado ? "reactivar" : "desactivar";
        if (!UiHelper.Confirmar(this,
                $"¿Desea {accion} la cancha \"{cancha.Nombre}\"?" +
                (nuevoEstado ? "" : "\n\nNo aparecerá en los combos de partidos nuevos.")))
        {
            return;
        }

        try
        {
            await Servicios.Canchas.CambiarActivaAsync(id, nuevoEstado);
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cambiar el estado de la cancha");
        }
    }

    private async Task AbrirEditorAsync(long? id, bool modoCompleto)
    {
        using var formulario = new CanchaEditForm(Servicios, id, modoCompleto);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await RecargarAsync();
        }
    }
}