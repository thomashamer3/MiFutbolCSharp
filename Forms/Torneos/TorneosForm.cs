using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Torneos;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Torneos;

/// <summary>Torneos (opción 11 de MiFutbolC): lista arriba; posiciones y fixture del seleccionado abajo.</summary>
public sealed class TorneosForm : ListFormBase
{
    private readonly DataGridView _gridPosiciones = UiHelper.CrearGrid();

    private readonly DataGridView _gridFixture = UiHelper.CrearGrid();

    private readonly TemaTabControl _pestanas = new() { Dock = DockStyle.Fill };

    private readonly Grafico _graficoPuntos = new()
    {
        Tipo = TipoGrafico.BarrasHorizontales,
        Titulo = "Puntos",
        FormatoValor = "0",
        TextoVacio = "Todavía no hay resultados",
        Dock = DockStyle.Fill,
        Margin = new Padding(8)
    };

    private readonly Grafico _graficoGoles = new()
    {
        Tipo = TipoGrafico.Barras,
        Titulo = "Goles a favor y en contra",
        FormatoValor = "0",
        TextoVacio = "Todavía no hay resultados",
        Dock = DockStyle.Fill,
        Margin = new Padding(8)
    };

    private readonly Label _lblResumen = UiHelper.Etiqueta("");

    private readonly Font _fuenteMiEquipo = new("Segoe UI", 9f, FontStyle.Bold);

    private readonly ToolStripButton _btnFinalizar;

    private List<TorneoFicha> _lista = [];

    public TorneosForm(AppServices servicios) : base(servicios, "Torneos")
    {
        ClientSize = new Size(1180, 760);
        AgregarBoton("Nuevo", async (_, _) => await CrearAsync());
        AgregarBoton("Editar", async (_, _) => { if (IdSeleccionado is long id) await EditarAsync(id); });
        AgregarBoton("Eliminar", async (_, _) => { if (IdSeleccionado is long id) await EliminarAsync(id); });
        AgregarSeparador();
        AgregarBoton("Generar fixture", async (_, _) => await GenerarFixtureAsync());
        AgregarBoton("Cargar resultado", async (_, _) => await CargarResultadoAsync());
        _btnFinalizar = AgregarBoton("Finalizar", async (_, _) => await FinalizarAsync());
        AgregarSeparador();
        AgregarBoton("Exportar posiciones", async (_, _) => await ExportarGrillaAsync(_gridPosiciones, "posiciones"));
        AgregarBoton("Exportar fixture", async (_, _) => await ExportarGrillaAsync(_gridFixture, "fixture"));

        CrearGrillas();
        _lblResumen.Font = new Font("Segoe UI Semibold", 10f);

        var paginaPosiciones = UiHelper.Pagina("Posiciones");
        paginaPosiciones.Controls.Add(Columnas((_gridPosiciones, 62), (_graficoPuntos, 38)));
        var paginaFixture = UiHelper.Pagina("Fixture y resultados");
        paginaFixture.Controls.Add(_gridFixture);
        var paginaGoles = UiHelper.Pagina("Goles");
        paginaGoles.Controls.Add(_graficoGoles);
        _pestanas.TabPages.AddRange([paginaPosiciones, paginaFixture, paginaGoles]);

        var raiz = (TableLayoutPanel)Grid.Parent!;
        TableLayoutPanelCellPosition celda = raiz.GetCellPosition(Grid);
        raiz.Controls.Remove(Grid);
        var division = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        division.RowStyles.Add(new RowStyle(SizeType.Percent, 35));
        division.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        division.RowStyles.Add(new RowStyle(SizeType.Percent, 65));
        division.Controls.Add(Grid, 0, 0);
        division.Controls.Add(_lblResumen, 0, 1);
        division.Controls.Add(_pestanas, 0, 2);
        raiz.Controls.Add(division, celda.Column, celda.Row);

        Grid.SelectionChanged += (_, _) => MostrarTorneo();
        Tema.Cambio += AlCambiarTema;
    }

    // Las series guardan colores fijos: se vuelven a pintar con los del tema nuevo.
    private void AlCambiarTema()
    {
        if (IsHandleCreated && !IsDisposed && !InvokeRequired)
        {
            MostrarTorneo();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Tema.Cambio -= AlCambiarTema;
            _fuenteMiEquipo.Dispose();
        }

        base.Dispose(disposing);
    }

    private TorneoFicha? Seleccionado => _lista.FirstOrDefault(f => f.Id == IdSeleccionado);

    private static TableLayoutPanel Columnas(params (Control Control, float Ancho)[] columnas)
    {
        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = columnas.Length,
            RowCount = 1,
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        foreach (var (control, ancho) in columnas)
        {
            tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, ancho));
            tabla.Controls.Add(control);
        }
        return tabla;
    }

    private void CrearGrillas()
    {
        UiHelper.AgregarColumna(_gridPosiciones, nameof(FilaPosicion.Grupo), "Grupo", 70);
        UiHelper.AgregarColumna(_gridPosiciones, nameof(FilaPosicion.Posicion), "#", 35);
        UiHelper.AgregarColumna(_gridPosiciones, nameof(FilaPosicion.Equipo), "Equipo", 170);
        UiHelper.AgregarColumna(_gridPosiciones, nameof(FilaPosicion.Puntos), "Pts", 45);
        UiHelper.AgregarColumna(_gridPosiciones, nameof(FilaPosicion.Jugados), "PJ", 40);
        UiHelper.AgregarColumna(_gridPosiciones, nameof(FilaPosicion.Ganados), "PG", 40);
        UiHelper.AgregarColumna(_gridPosiciones, nameof(FilaPosicion.Empatados), "PE", 40);
        UiHelper.AgregarColumna(_gridPosiciones, nameof(FilaPosicion.Perdidos), "PP", 40);
        UiHelper.AgregarColumna(_gridPosiciones, nameof(FilaPosicion.GolesFavor), "GF", 40);
        UiHelper.AgregarColumna(_gridPosiciones, nameof(FilaPosicion.GolesContra), "GC", 40);
        UiHelper.AgregarColumna(_gridPosiciones, nameof(FilaPosicion.Diferencia), "DG", 45, "+0;-0;0");
        _gridPosiciones.VirtualMode = false;
        _gridPosiciones.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.CellStyle is not null
                && _gridPosiciones.Rows[e.RowIndex].DataBoundItem is FilaPosicion fila
                && fila.EquipoId == Seleccionado?.Torneo.EquipoFijoId)
            {
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = Tema.Acento;
                e.CellStyle.Font = _fuenteMiEquipo;
            }
        };

        UiHelper.AgregarColumna(_gridFixture, nameof(EncuentroTorneo.Fase), "Fase", 110);
        UiHelper.AgregarColumna(_gridFixture, nameof(EncuentroTorneo.Local), "Local", 150);
        UiHelper.AgregarColumna(_gridFixture, nameof(EncuentroTorneo.MarcadorTexto), "Resultado", 130);
        UiHelper.AgregarColumna(_gridFixture, nameof(EncuentroTorneo.Visitante), "Visitante", 150);
        UiHelper.AgregarColumna(_gridFixture, nameof(EncuentroTorneo.FechaTexto), "Fecha", 80);
        _gridFixture.VirtualMode = false;
        _gridFixture.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.CellStyle is not null
                && _gridFixture.Rows[e.RowIndex].DataBoundItem is EncuentroTorneo { Jugado: false })
            {
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = Tema.TextoSecundario;
            }
        };
        _gridFixture.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await CargarResultadoAsync();
            }
        };
        _gridFixture.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = e.SuppressKeyPress = true;
                await CargarResultadoAsync();
            }
        };
    }

    protected override void CrearColumnas()
    {
        UiHelper.AgregarColumna(Grid, nameof(TorneoFicha.Nombre), "Torneo", 200);
        UiHelper.AgregarColumna(Grid, nameof(TorneoFicha.TipoTexto), "Tipo", 120);
        UiHelper.AgregarColumna(Grid, nameof(TorneoFicha.CantidadEquipos), "Equipos", 55);
        UiHelper.AgregarColumna(Grid, nameof(TorneoFicha.ProgresoTexto), "Jugados", 60);
        UiHelper.AgregarColumna(Grid, nameof(TorneoFicha.EstadoTexto), "Estado", 110);
        UiHelper.AgregarColumna(Grid, nameof(TorneoFicha.LiderTexto), "Líder / campeón", 140);
    }

    protected override async Task CargarAsync()
    {
        string buscar = TxtBuscar.Text;
        _lista = await EnSegundoPlano(() => Servicios.Torneos.ObtenerFichasAsync(buscar));
        MostrarLista(_lista);
        MostrarTorneo();
        MensajeEstado = $"{_lista.Count} torneo(s)";
    }

    private void MostrarTorneo()
    {
        if (IsDisposed)
        {
            return;
        }

        TorneoFicha? f = Seleccionado;
        _btnFinalizar.Text = f?.Torneo.Finalizado == true ? "Reabrir" : "Finalizar";
        bool conGrupos = f?.Torneo.Tipo == TipoTorneo.GruposYEliminacion;
        _gridPosiciones.Columns[0].Visible = conGrupos;
        _gridPosiciones.DataSource = f is null ? [] : TablaVisible(f);
        _gridFixture.DataSource = f?.Encuentros.ToList() ?? [];

        var filas = f is { Jugados: > 0 } ? f.Clasificacion.OrderByDescending(c => c.Puntos).ToList() : [];
        _graficoPuntos.Establecer(filas.Select(c => c.Equipo).ToList(),
            new SerieGrafico("Puntos", filas.Select(c => (double)c.Puntos).ToList()));
        _graficoGoles.Establecer(filas.Select(c => c.Equipo).ToList(),
            new SerieGrafico("A favor", filas.Select(c => (double)c.GolesFavor).ToList(), Tema.Exito),
            new SerieGrafico("En contra", filas.Select(c => (double)c.GolesContra).ToList(), Tema.Peligro));
        _lblResumen.Text = f is null ? "Cree un torneo para ver su tabla y su fixture." : Resumir(f);
    }

    private static List<FilaPosicion> TablaVisible(TorneoFicha f)
        => f.Torneo.Tipo == TipoTorneo.GruposYEliminacion
            ? CalculoTorneos.TablaPorGrupos(f.Equipos, f.Encuentros)
            : f.Clasificacion.ToList();

    private static string Resumir(TorneoFicha f)
    {
        var partes = new List<string> { f.Nombre };
        if (f.Campeon is string campeon)
        {
            partes.Add($"campeón: {campeon}");
        }
        if (TablaVisible(f).FirstOrDefault(c => c.EquipoId == f.Torneo.EquipoFijoId) is FilaPosicion mio)
        {
            partes.Add($"mi equipo: {mio.Posicion}.º{(mio.Grupo.Length > 0 ? $" del {mio.Grupo}" : "")} con {mio.Puntos} pts");
        }
        if (f.Encuentros.FirstOrDefault(e => !e.Jugado) is EncuentroTorneo proximo)
        {
            partes.Add($"próximo: {proximo.Local} vs {proximo.Visitante}");
        }
        return string.Join("  ·  ", partes);
    }

    protected override Task CrearAsync() => AbrirEditorAsync(null);

    protected override Task EditarAsync(long id) => AbrirEditorAsync(id);

    private async Task AbrirEditorAsync(long? id)
    {
        using var formulario = new TorneoEditForm(Servicios, id);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await RecargarAsync();
        }
    }

    protected override async Task EliminarAsync(long id)
    {
        if (Seleccionado is TorneoFicha f
            && UiHelper.Confirmar(this, $"¿Eliminar el torneo \"{f.Nombre}\" con su fixture e historial?"))
        {
            await EjecutarAsync(() => Servicios.Torneos.EliminarAsync(id), "eliminar el torneo");
        }
    }

    private async Task GenerarFixtureAsync()
    {
        if (Seleccionado is not TorneoFicha f)
        {
            return;
        }

        if (f.Jugados > 0 && !UiHelper.Confirmar(this,
            $"El torneo ya tiene {f.Jugados} resultado(s). Si genera el fixture de nuevo se pierden. ¿Continuar?"))
        {
            return;
        }

        if (await EjecutarAsync(() => Servicios.Torneos.GenerarFixtureAsync(f.Id), "generar el fixture"))
        {
            _pestanas.SelectedIndex = 1;
        }
    }

    private async Task CargarResultadoAsync()
    {
        if (Seleccionado is not TorneoFicha f)
        {
            return;
        }

        if (f.Torneo.Finalizado)
        {
            UiHelper.Informar(this, "El torneo está finalizado. Reábralo para cargar o corregir resultados.");
            return;
        }

        // En la pestaña del fixture se usa el partido elegido; en las otras, el próximo pendiente.
        EncuentroTorneo? e = _pestanas.SelectedIndex == 1
            ? _gridFixture.CurrentRow?.DataBoundItem as EncuentroTorneo
            : f.Encuentros.FirstOrDefault(x => !x.Jugado);
        if (e is null)
        {
            UiHelper.Informar(this, f.Encuentros.Count == 0
                ? "Primero genere el fixture."
                : "No quedan partidos pendientes. Para corregir uno, elíjalo en la pestaña del fixture.");
            return;
        }

        using var formulario = new ResultadoEditForm(Servicios, e);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await RecargarAsync();
        }
    }

    private async Task FinalizarAsync()
    {
        if (Seleccionado is not TorneoFicha f)
        {
            return;
        }

        if (f.Torneo.Finalizado)
        {
            if (UiHelper.Confirmar(this, "¿Reabrir el torneo? Se quita del historial de los equipos hasta que lo finalice otra vez."))
            {
                await EjecutarAsync(() => Servicios.Torneos.ReabrirAsync(f.Id), "reabrir el torneo");
            }
            return;
        }

        int pendientes = f.Encuentros.Count(e => !e.Jugado);
        string aviso = pendientes > 0 ? $"Quedan {pendientes} partido(s) sin jugar. " : "";
        if (UiHelper.Confirmar(this, $"{aviso}¿Finalizar \"{f.Nombre}\" y guardar la clasificación en el historial de los equipos?"))
        {
            await EjecutarAsync(() => Servicios.Torneos.FinalizarAsync(f.Id, DateTime.Today), "finalizar el torneo");
        }
    }

    private async Task<bool> EjecutarAsync(Func<Task> accion, string contexto)
    {
        try
        {
            await AsyncBackground.EjecutarAsync(accion);
            await RecargarAsync();
            return true;
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, contexto);
            return false;
        }
    }

    private async Task ExportarGrillaAsync(DataGridView grid, string nombre)
    {
        try
        {
            if (grid.Rows.Count == 0)
            {
                UiHelper.Informar(this, "No hay datos para exportar.");
                return;
            }

            await CsvExporter.ExportarDataGridViewAsync(grid, $"torneo_{nombre}", this);
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "exportar el torneo");
        }
    }
}
