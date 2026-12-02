using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Equipos;

/// <summary>Equipos (opción 5 de MiFutbolC): lista, y al costado el plantel del equipo seleccionado.</summary>
public sealed class EquiposForm : ListFormBase
{
    private readonly ComboBox _cboFutbol = UiHelper.Combo();

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly ComboBox _cboEstado = UiHelper.Combo();

    private readonly DataGridView _gridPlantel = UiHelper.CrearGrid();

    private readonly Grafico _grafico = new()
    {
        Tipo = TipoGrafico.Dona,
        Titulo = "Plantel por posición",
        TextoVacio = "El equipo no tiene jugadores",
        Dock = DockStyle.Fill,
        Margin = new Padding(8)
    };

    private readonly Label _lblPlantel = UiHelper.Separador("Plantel");

    private readonly DataGridView _gridHistorial = UiHelper.CrearGrid();

    private List<EquipoListItem> _lista = [];

    private ILookup<long, HistorialTorneo>? _historial;

    public EquiposForm(AppServices servicios) : base(servicios, "Equipos")
    {
        ClientSize = new Size(1180, 700);
        AgregarBoton("Nuevo", async (_, _) => await CrearAsync());
        AgregarBoton("Editar", async (_, _) => { if (IdSeleccionado is long id) await EditarAsync(id); });
        AgregarBoton("Eliminar", async (_, _) => { if (IdSeleccionado is long id) await EliminarAsync(id); });
        AgregarBoton("Activar / desactivar", async (_, _) => await CambiarActivaAsync());
        AgregarSeparador();
        AgregarBoton("Exportar", async (_, _) => await ExportarAsync("equipos"));

        _cboFutbol.Width = 110;
        _cboTipo.Width = 120;
        _cboEstado.Width = 110;

        UiHelper.AgregarColumna(_gridPlantel, nameof(Jugador.Numero), "N.º", 40);
        UiHelper.AgregarColumna(_gridPlantel, nameof(Jugador.Nombre), "Nombre", 160);
        UiHelper.AgregarColumna(_gridPlantel, nameof(Jugador.PosicionTexto), "Posición", 110);
        UiHelper.AgregarColumna(_gridPlantel, nameof(Jugador.CapitanTexto), "Capitán", 70);
        _gridPlantel.VirtualMode = false;

        UiHelper.AgregarColumna(_gridHistorial, nameof(HistorialTorneo.Torneo), "Torneo", 140);
        UiHelper.AgregarColumna(_gridHistorial, nameof(HistorialTorneo.Posicion), "Pos.", 40);
        UiHelper.AgregarColumna(_gridHistorial, nameof(HistorialTorneo.Ganados), "PG", 35);
        UiHelper.AgregarColumna(_gridHistorial, nameof(HistorialTorneo.Empatados), "PE", 35);
        UiHelper.AgregarColumna(_gridHistorial, nameof(HistorialTorneo.Perdidos), "PP", 35);
        UiHelper.AgregarColumna(_gridHistorial, nameof(HistorialTorneo.GolesFavor), "GF", 35);
        UiHelper.AgregarColumna(_gridHistorial, nameof(HistorialTorneo.GolesContra), "GC", 35);
        _gridHistorial.VirtualMode = false;

        // La grilla de la base se queda a la izquierda; el plantel va a la derecha.
        var raiz = (TableLayoutPanel)Grid.Parent!;
        TableLayoutPanelCellPosition celda = raiz.GetCellPosition(Grid);
        raiz.Controls.Remove(Grid);
        var division = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        division.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        division.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        division.Controls.Add(Grid, 0, 0);
        division.Controls.Add(CrearPanelPlantel(), 1, 0);
        raiz.Controls.Add(division, celda.Column, celda.Row);

        Grid.SelectionChanged += (_, _) => MostrarPlantel();
    }

    private TableLayoutPanel CrearPanelPlantel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 35));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 25));
        panel.Controls.Add(_lblPlantel, 0, 0);
        panel.Controls.Add(_gridPlantel, 0, 1);
        panel.Controls.Add(_grafico, 0, 2);
        panel.Controls.Add(UiHelper.Separador("Torneos finalizados"), 0, 3);
        panel.Controls.Add(_gridHistorial, 0, 4);
        return panel;
    }

    protected override void CrearColumnas()
    {
        UiHelper.AgregarColumna(Grid, nameof(EquipoListItem.Nombre), "Equipo", 170);
        UiHelper.AgregarColumna(Grid, nameof(EquipoListItem.FutbolTexto), "Modalidad", 80);
        UiHelper.AgregarColumna(Grid, nameof(EquipoListItem.TipoTexto), "Tipo", 85);
        UiHelper.AgregarColumna(Grid, nameof(EquipoListItem.PlantelTexto), "Jugadores", 120);
        UiHelper.AgregarColumna(Grid, nameof(EquipoListItem.Capitan), "Capitán", 120);
        UiHelper.AgregarColumna(Grid, nameof(EquipoListItem.ActivaTexto), "Activo", 55);
    }

    protected override void CrearFiltros()
    {
        var futbol = new List<FiltroOpcion<TipoFutbol>> { new(null, "Todas") };
        futbol.AddRange(EnumHelper.Opciones<TipoFutbol>().Select(o => new FiltroOpcion<TipoFutbol>(o.Valor, o.Texto)));
        var tipos = new List<FiltroOpcion<TipoEquipo>> { new(null, "Todos") };
        tipos.AddRange(EnumHelper.Opciones<TipoEquipo>().Select(o => new FiltroOpcion<TipoEquipo>(o.Valor, o.Texto)));
        UiHelper.CargarOpciones(_cboFutbol, futbol);
        UiHelper.CargarOpciones(_cboTipo, tipos);
        UiHelper.CargarOpciones(_cboEstado, new List<FiltroOpcion<bool>>
        {
            new(null, "Todos"),
            new(true, "Activos"),
            new(false, "Inactivos")
        });
        foreach (ComboBox combo in new[] { _cboFutbol, _cboTipo, _cboEstado })
        {
            combo.SelectedIndexChanged += (_, _) => ProgramarRecarga();
        }

        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Modalidad:", _cboFutbol));
        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Tipo:", _cboTipo));
        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Estado:", _cboEstado));
    }

    protected override async Task CargarAsync()
    {
        var futbol = (_cboFutbol.SelectedItem as FiltroOpcion<TipoFutbol>)?.Valor;
        var tipo = (_cboTipo.SelectedItem as FiltroOpcion<TipoEquipo>)?.Valor;
        bool? activa = (_cboEstado.SelectedItem as FiltroOpcion<bool>)?.Valor;
        string buscar = TxtBuscar.Text;

        (_lista, _historial) = await EnSegundoPlano(async () => (
            await Servicios.Equipos.ObtenerListaAsync(buscar, futbol, tipo, activa),
            await Servicios.Torneos.ObtenerHistorialAsync()));
        MostrarLista(_lista);
        MostrarPlantel();
        MensajeEstado = $"{_lista.Count} equipo(s) · {_lista.Sum(e => e.Equipo.Jugadores.Count)} jugador(es)";
    }

    private void MostrarPlantel()
    {
        if (IsDisposed)
        {
            return;
        }

        Equipo? equipo = _lista.FirstOrDefault(e => e.Id == IdSeleccionado)?.Equipo;
        List<Jugador> jugadores = equipo?.Jugadores ?? [];
        _lblPlantel.Text = equipo is null ? "Plantel" : $"Plantel de {equipo.Nombre}";
        _gridPlantel.DataSource = jugadores;
        _gridHistorial.DataSource = equipo is null ? new List<HistorialTorneo>() : _historial?[equipo.Id].ToList();

        var porPosicion = jugadores.GroupBy(j => j.Posicion).OrderBy(g => g.Key).ToList();
        _grafico.Establecer(porPosicion.Select(g => g.Key.Descripcion()).ToList(),
            new SerieGrafico("Jugadores", porPosicion.Select(g => (double)g.Count()).ToList()));
    }

    protected override Task CrearAsync() => AbrirEditorAsync(null);

    protected override Task EditarAsync(long id) => AbrirEditorAsync(id);

    private async Task AbrirEditorAsync(long? id)
    {
        using var formulario = new EquipoEditForm(Servicios, id);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await RecargarAsync();
        }
    }

    protected override async Task EliminarAsync(long id)
    {
        if (_lista.FirstOrDefault(e => e.Id == id) is not EquipoListItem item
            || !UiHelper.Confirmar(this, $"¿Eliminar el equipo \"{item.Nombre}\" y su plantel?"))
        {
            return;
        }

        try
        {
            bool borrado = await EnSegundoPlano(() => Servicios.Equipos.EliminarAsync(id));
            if (!borrado)
            {
                UiHelper.Informar(this, $"\"{item.Nombre}\" participó en torneos: se desactivó para conservar su historial.");
            }
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar el equipo");
        }
    }

    private async Task CambiarActivaAsync()
    {
        if (_lista.FirstOrDefault(e => e.Id == IdSeleccionado) is not EquipoListItem item)
        {
            return;
        }

        try
        {
            await Servicios.Equipos.CambiarActivaAsync(item.Id, !item.Equipo.Activa);
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cambiar el estado del equipo");
        }
    }
}
