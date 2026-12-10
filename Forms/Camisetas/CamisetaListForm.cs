using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Camisetas;

public sealed class CamisetaListForm : ListFormBase
{
    private readonly ComboBox _cboEstado;

    private bool _inicializandoFiltros;

    public CamisetaListForm(AppServices servicios) : base(servicios, "Camisetas")
    {
        AgregarBoton("Nueva simple", async (_, _) => await AbrirEditorAsync(null, false));
        AgregarBoton("Nueva avanzada", async (_, _) => await AbrirEditorAsync(null, true));
        AgregarBoton("Editar", async (_, _) => await EditarSeleccionadaAsync());
        AgregarBoton("Eliminar", async (_, _) => await EliminarSeleccionadaAsync());
        AgregarBoton("Activar/Desactivar", async (_, _) => await CambiarEstadoAsync());
        AgregarSeparador();
        AgregarBoton("Exportar", async (_, _) => await ExportarAsync("camisetas"));

        _cboEstado = UiHelper.Combo();
        _cboEstado.Width = 150;
        _cboEstado.Dock = DockStyle.None;
    }

    protected override void CrearColumnas()
    {
        UiHelper.AgregarColumna(Grid, nameof(CamisetaListItem.Id), "ID", 45);
        UiHelper.AgregarColumnaImagen(Grid, nameof(CamisetaListItem.ImagenRuta));
        UiHelper.AgregarColumna(Grid, nameof(CamisetaListItem.Nombre), "Nombre", 160);
        UiHelper.AgregarColumna(Grid, nameof(CamisetaListItem.Marca), "Marca", 100);
        UiHelper.AgregarColumna(Grid, nameof(CamisetaListItem.Temporada), "Temporada", 80);
        UiHelper.AgregarColumna(Grid, nameof(CamisetaListItem.EstadoFisico), "Estado físico", 100);
        UiHelper.AgregarColumna(Grid, nameof(CamisetaListItem.ActivaTexto), "Activa", 60);
        UiHelper.AgregarColumna(Grid, nameof(CamisetaListItem.Partidos), "Partidos", 65);
        UiHelper.AgregarColumna(Grid, nameof(CamisetaListItem.Goles), "Goles", 60);
        UiHelper.AgregarColumna(Grid, nameof(CamisetaListItem.Victorias), "Victorias", 70);
    }

    protected override void CrearFiltros()
    {
        UiHelper.CargarOpciones(_cboEstado, new List<FiltroOpcion<bool>>
        {
            new(null, "Todas"),
            new(true, "Activas"),
            new(false, "Inactivas")
        });
        _cboEstado.SelectedIndexChanged += (_, _) =>
        {
            if (!_inicializandoFiltros)
            {
                ProgramarRecarga();
            }
        };
        _inicializandoFiltros = true;

        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Estado:", _cboEstado));
        _inicializandoFiltros = false;
    }

    protected override async Task CargarAsync()
    {
        bool? activa = (_cboEstado.SelectedItem as FiltroOpcion<bool>)?.Valor;
        string buscar = TxtBuscar.Text;
        var lista = await EnSegundoPlano(() =>
            Servicios.Camisetas.ObtenerListaAsync(activa, buscar));
        MostrarLista(lista);
    }

    protected override Task CrearAsync() => AbrirEditorAsync(null, true);

    protected override async Task EditarAsync(long id)
    {
        var camiseta = await Servicios.Camisetas.ObtenerAsync(id);
        if (camiseta is null)
        {
            UiHelper.Informar(this, "La camiseta ya no existe.");
            await RecargarAsync();
            return;
        }

        bool avanzada = !string.IsNullOrWhiteSpace(camiseta.ColorPrincipal)
            || !string.IsNullOrWhiteSpace(camiseta.Marca)
            || !string.IsNullOrWhiteSpace(camiseta.Modelo)
            || !string.IsNullOrWhiteSpace(camiseta.Proveedor)
            || camiseta.CostoCentavos > 0
            || camiseta.FechaCompra.HasValue;

        await AbrirEditorAsync(id, avanzada);
    }

    protected override async Task EliminarAsync(long id)
    {
        var camiseta = await Servicios.Camisetas.ObtenerAsync(id);
        if (camiseta is null)
        {
            await RecargarAsync();
            return;
        }

        int partidos = await Servicios.Camisetas.ContarPartidosAsync(id);
        int lesiones = await Servicios.Camisetas.ContarLesionesAsync(id);

        if (partidos == 0)
        {
            if (lesiones > 0)
            {
                UiHelper.Informar(this,
                    $"La camiseta \"{camiseta.Nombre}\" tiene {lesiones} lesión(es) asociada(s).\n" +
                    "Puede retirarla (inactivarla) para conservar el historial.");
                return;
            }

            if (!UiHelper.Confirmar(this, $"¿Eliminar definitivamente la camiseta \"{camiseta.Nombre}\"?"))
            {
                return;
            }

            try
            {
                await Servicios.Camisetas.EliminarAsync(id);
                UiHelper.Informar(this, "Registro eliminado correctamente.");
                await RecargarAsync();
            }
            catch (Exception ex)
            {
                UiHelper.MostrarError(this, ex, "eliminar la camiseta");
            }
            return;
        }

        var destinos = await Servicios.Camisetas.ObtenerDestinosAsync(id);
        var opciones = destinos.Select(c => new OpcionDestino { Id = c.Id, Nombre = c.Nombre }).ToList();
        using var dialogo = new DeleteConflictForm(
            $"La camiseta \"{camiseta.Nombre}\"", partidos, opciones, "camiseta");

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
                    await Servicios.Camisetas.ReasignarYEliminarAsync(id, destino);
                    break;

                case DeleteConflictChoice.Cascada:
                    await Servicios.Camisetas.EliminarConPartidosAsync(id);
                    break;

                case DeleteConflictChoice.Retirar:
                    await Servicios.Camisetas.CambiarActivaAsync(id, false);
                    break;

                default:
                    return;
            }

            UiHelper.Informar(this, "Operación completada correctamente.");
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "resolver la eliminación de la camiseta");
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

        var camiseta = await Servicios.Camisetas.ObtenerAsync(id);
        if (camiseta is null)
        {
            await RecargarAsync();
            return;
        }

        bool nuevoEstado = !camiseta.Activa;
        string accion = nuevoEstado ? "reactivar" : "desactivar";
        if (!UiHelper.Confirmar(this,
                $"¿Desea {accion} la camiseta \"{camiseta.Nombre}\"?" +
                (nuevoEstado ? "" : "\n\nNo aparecerá en los combos de partidos nuevos.")))
        {
            return;
        }

        try
        {
            await Servicios.Camisetas.CambiarActivaAsync(id, nuevoEstado);
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cambiar el estado de la camiseta");
        }
    }

    private async Task AbrirEditorAsync(long? id, bool modoAvanzado)
    {
        using var formulario = new CamisetaEditForm(Servicios, id, modoAvanzado);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await RecargarAsync();
        }
    }
}