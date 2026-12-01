using MiFutbolC.Domain.Entities;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Recordatorios;

/// <summary>
/// Recordatorios (opción 16 de MiFutbolC): lista con filtros y una pestaña Agenda que mezcla
/// recordatorios y partidos del último año y del próximo.
/// </summary>
public sealed class RecordatoriosForm : ListFormBase
{
    private const int DiasAgenda = 365;

    private readonly ComboBox _cboTematica = UiHelper.Combo();

    private readonly ComboBox _cboEstado = UiHelper.Combo();

    private readonly TemaTabControl _pestanas = new() { Dock = DockStyle.Fill };

    private readonly DataGridView _gridProximos = CrearGridAgenda();

    private readonly DataGridView _gridPasados = CrearGridAgenda();

    private readonly List<ToolStripItem> _accionesLista = [];

    private List<Recordatorio> _lista = [];

    public RecordatoriosForm(AppServices servicios) : base(servicios, "Recordatorios")
    {
        _accionesLista.Add(AgregarBoton("Nuevo", async (_, _) => await CrearAsync()));
        _accionesLista.Add(AgregarBoton("Editar", async (_, _) => { if (IdSeleccionado is long id) await EditarAsync(id); }));
        _accionesLista.Add(AgregarBoton("Eliminar", async (_, _) => { if (IdSeleccionado is long id) await EliminarAsync(id); }));
        _accionesLista.Add(AgregarBoton("Marcar completado", async (_, _) => await CambiarCompletadoAsync()));
        AgregarSeparador();
        _accionesLista.Add(Toolbar.Items[^1]);
        _accionesLista.Add(AgregarBoton("Exportar", async (_, _) => await ExportarAsync("recordatorios")));

        _cboTematica.Width = 160;
        _cboEstado.Width = 140;

        // La grilla de la base pasa a la primera pestaña; la segunda es la agenda.
        var raiz = (TableLayoutPanel)Grid.Parent!;
        TableLayoutPanelCellPosition celda = raiz.GetCellPosition(Grid);
        raiz.Controls.Remove(Grid);
        var paginaLista = UiHelper.Pagina("Recordatorios");
        paginaLista.Controls.Add(Grid);
        var paginaAgenda = UiHelper.Pagina("Agenda");
        paginaAgenda.Controls.Add(CrearPanelAgenda());
        _pestanas.TabPages.Add(paginaLista);
        _pestanas.TabPages.Add(paginaAgenda);
        raiz.Controls.Add(_pestanas, celda.Column, celda.Row);

        _pestanas.SelectedIndexChanged += (_, _) =>
        {
            bool enLista = _pestanas.SelectedIndex == 0;
            PanelFiltros.Parent!.Visible = enLista;
            _accionesLista.ForEach(b => b.Visible = enLista);
        };

        Grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < _lista.Count && e.CellStyle is not null)
            {
                ColorearEstado(e.CellStyle, _lista[e.RowIndex]);
            }
        };
    }

    protected override void CrearColumnas()
    {
        UiHelper.AgregarColumna(Grid, nameof(Recordatorio.FechaTexto), "Fecha", 80);
        UiHelper.AgregarColumna(Grid, nameof(Recordatorio.HoraTexto), "Hora", 70);
        UiHelper.AgregarColumna(Grid, nameof(Recordatorio.Titulo), "Título", 220);
        UiHelper.AgregarColumna(Grid, nameof(Recordatorio.TematicaTexto), "Temática", 110);
        UiHelper.AgregarColumna(Grid, nameof(Recordatorio.PeriodicidadTexto), "Periodicidad", 90);
        UiHelper.AgregarColumna(Grid, nameof(Recordatorio.FechaFinTexto), "Hasta", 80);
        UiHelper.AgregarColumna(Grid, nameof(Recordatorio.EstadoTexto), "Estado", 90);
        UiHelper.AgregarColumna(Grid, nameof(Recordatorio.Nota), "Nota", 200);
    }

    protected override void CrearFiltros()
    {
        UiHelper.CargarOpciones(_cboTematica, Recordatorio.Tematicas.Prepend("Todas"));
        UiHelper.CargarOpciones(_cboEstado, new List<FiltroOpcion<bool>>
        {
            new(false, "Pendientes"),
            new(true, "Completados"),
            new(null, "Todos")
        });
        _cboTematica.SelectedIndexChanged += (_, _) => ProgramarRecarga();
        _cboEstado.SelectedIndexChanged += (_, _) => ProgramarRecarga();

        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Temática:", _cboTematica));
        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Estado:", _cboEstado));
    }

    protected override async Task CargarAsync()
    {
        string? tematica = _cboTematica.SelectedIndex > 0 ? _cboTematica.SelectedItem as string : null;
        bool? completado = (_cboEstado.SelectedItem as FiltroOpcion<bool>)?.Valor;
        string buscar = TxtBuscar.Text;
        DateTime ahora = DateTime.Now;
        DateTime hoy = ahora.Date;

        var (lista, agenda) = await EnSegundoPlano(async () => (
            await Servicios.Recordatorios.ObtenerListaAsync(tematica, completado, buscar),
            await Servicios.Recordatorios.ObtenerAgendaAsync(hoy.AddDays(-DiasAgenda), hoy.AddDays(DiasAgenda))));

        _lista = lista;
        MostrarLista(lista);
        int vencidos = lista.Count(r => r.Vencido);
        MensajeEstado = $"{lista.Count} recordatorio(s)" + (vencidos > 0 ? $" · {vencidos} vencido(s)" : "");

        // Sin hora cuenta como todo el día: el de hoy sigue entre los próximos.
        bool EsProximo(AgendaItem a) => a.Fecha >= ahora || (a.TodoElDia && a.Fecha.Date == hoy);
        _gridProximos.DataSource = agenda.Where(EsProximo).ToList();
        _gridPasados.DataSource = agenda.Where(a => !EsProximo(a)).Reverse().ToList();
    }

    protected override Task CrearAsync() => AbrirEditorAsync(null);

    protected override Task EditarAsync(long id) => AbrirEditorAsync(id);

    protected override async Task EliminarAsync(long id)
    {
        Recordatorio? r = _lista.FirstOrDefault(x => x.Id == id);
        if (r is null || !UiHelper.Confirmar(this, $"¿Eliminar definitivamente el recordatorio \"{r.Titulo}\"?"))
        {
            return;
        }

        try
        {
            await Servicios.Recordatorios.EliminarAsync(id);
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar el recordatorio");
        }
    }

    private async Task CambiarCompletadoAsync()
    {
        if (IdSeleccionado is not long id || _lista.FirstOrDefault(x => x.Id == id) is not Recordatorio r)
        {
            return;
        }

        try
        {
            await Servicios.Recordatorios.CambiarCompletadoAsync(id, !r.Completado);
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cambiar el estado del recordatorio");
        }
    }

    private async Task AbrirEditorAsync(long? id)
    {
        using var formulario = new RecordatorioEditForm(Servicios, id);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await RecargarAsync();
        }
    }

    private async Task AbrirDesdeAgendaAsync(DataGridView grid, int fila)
    {
        if (fila < 0 || grid.Rows[fila].DataBoundItem is not AgendaItem item)
        {
            return;
        }

        if (!item.EsPartido)
        {
            await AbrirEditorAsync(item.Id);
            return;
        }

        using var formulario = new Partidos.PartidoEditForm(Servicios, item.Id);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await RecargarAsync();
        }
    }

    private Control CrearPanelAgenda()
    {
        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        tabla.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tabla.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tabla.Controls.Add(UiHelper.Separador($"Próximos ({DiasAgenda} días)"), 0, 0);
        tabla.Controls.Add(_gridProximos, 0, 1);
        tabla.Controls.Add(UiHelper.Separador($"Pasados (últimos {DiasAgenda} días)"), 0, 2);
        tabla.Controls.Add(_gridPasados, 0, 3);

        foreach (DataGridView grid in new[] { _gridProximos, _gridPasados })
        {
            grid.CellDoubleClick += async (_, e) => await AbrirDesdeAgendaAsync(grid, e.RowIndex);
            grid.CellFormatting += (_, e) =>
            {
                if (e.RowIndex >= 0 && e.CellStyle is not null
                    && grid.Rows[e.RowIndex].DataBoundItem is AgendaItem item)
                {
                    e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor =
                        item.EsPartido ? Tema.Acento : Tema.Exito;
                }
            };
        }
        return tabla;
    }

    private static DataGridView CrearGridAgenda()
    {
        DataGridView grid = UiHelper.CrearGrid();
        grid.VirtualMode = false;
        UiHelper.AgregarColumna(grid, nameof(AgendaItem.FechaTexto), "Fecha", 120);
        UiHelper.AgregarColumna(grid, nameof(AgendaItem.Tipo), "Tipo", 80);
        UiHelper.AgregarColumna(grid, nameof(AgendaItem.Titulo), "Título", 240);
        UiHelper.AgregarColumna(grid, nameof(AgendaItem.Detalle), "Detalle", 140);
        return grid;
    }

    private static void ColorearEstado(DataGridViewCellStyle estilo, Recordatorio r)
    {
        if (r.Vencido)
        {
            estilo.ForeColor = estilo.SelectionForeColor = Tema.Peligro;
        }
        else if (r.EsHoy)
        {
            estilo.ForeColor = estilo.SelectionForeColor = Tema.Acento;
        }
        else if (r.Completado)
        {
            estilo.ForeColor = estilo.SelectionForeColor = Tema.TextoSecundario;
        }
    }
}
