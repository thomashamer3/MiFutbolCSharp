using MiFutbolC.Domain.Entities;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Text;

namespace MiFutbolC.Forms.Temporadas;

/// <summary>Temporadas (opción 12 de MiFutbolC): lista arriba; resumen, comparación y balance por año abajo.</summary>
public sealed class TemporadasForm : ListFormBase
{
    private readonly TarjetaKpi _kpiPartidos = new("Partidos");

    private readonly TarjetaKpi _kpiGoles = new("Goles");

    private readonly TarjetaKpi _kpiVictorias = new("% de victorias", () => Tema.Exito);

    private readonly TarjetaKpi _kpiRendimiento = new("Rendimiento");

    private readonly TarjetaKpi _kpiLesiones = new("Lesiones", () => Tema.Peligro);

    private readonly TarjetaKpi _kpiFatiga = new("Fatiga", () => Tema.Peligro);

    private readonly Grafico _graficoMeses = CrearGrafico(TipoGrafico.Barras, "Resultados por mes");

    private readonly Grafico _graficoGoles = CrearGrafico(TipoGrafico.Linea, "Goles y asistencias por mes");

    private readonly Grafico _graficoComparacion = CrearGrafico(TipoGrafico.Barras, "Comparación");

    private readonly Grafico _graficoAnios = CrearGrafico(TipoGrafico.Barras, "Resultados por año");

    private readonly DataGridView _gridMeses = UiHelper.CrearGrid();

    private readonly DataGridView _gridFases = UiHelper.CrearGrid();

    private readonly DataGridView _gridTorneos = UiHelper.CrearGrid();

    private readonly DataGridView _gridComparacion = UiHelper.CrearGrid();

    private readonly DataGridView _gridAnios = UiHelper.CrearGrid();

    private readonly ComboBox _cboA = UiHelper.Combo();

    private readonly ComboBox _cboB = UiHelper.Combo();

    private readonly Label _lblTorneos = UiHelper.Etiqueta("");

    private DatosTemporadas _datos = new([], [], [], [], [], []);

    public TemporadasForm(AppServices servicios) : base(servicios, "Temporadas")
    {
        ClientSize = new Size(1180, 800);
        AgregarBoton("Nueva", async (_, _) => await CrearAsync());
        AgregarBoton("Editar", async (_, _) => { if (IdSeleccionado is long id) await EditarAsync(id); });
        AgregarBoton("Eliminar", async (_, _) => { if (IdSeleccionado is long id) await EliminarAsync(id); });
        AgregarSeparador();
        AgregarBoton("Exportar resumen (TXT)", async (_, _) => await ExportarResumenAsync());
        AgregarBoton("Exportar lista", async (_, _) => await ExportarAsync("temporadas"));

        CrearGrillas();
        var pestanas = new TemaTabControl { Dock = DockStyle.Fill };
        pestanas.TabPages.AddRange([
            Pagina("Resumen", CrearResumen()),
            Pagina("Mes a mes", _gridMeses),
            Pagina("Fases y torneos", CrearFasesYTorneos()),
            Pagina("Comparar", CrearComparacion()),
            Pagina("Mi balance por año", Tabla([(_gridAnios, 55)], [(_graficoAnios, 45)]))]);

        var raiz = (TableLayoutPanel)Grid.Parent!;
        TableLayoutPanelCellPosition celda = raiz.GetCellPosition(Grid);
        raiz.Controls.Remove(Grid);
        var division = Tabla([(Grid, 100)]);
        division.RowCount = 2;
        division.RowStyles.Clear();
        division.RowStyles.Add(new RowStyle(SizeType.Percent, 28));
        division.RowStyles.Add(new RowStyle(SizeType.Percent, 72));
        // La grilla recuerda la fila que tenía en la base: hay que fijarla.
        division.SetCellPosition(Grid, new TableLayoutPanelCellPosition(0, 0));
        division.Controls.Add(pestanas, 0, 1);
        raiz.Controls.Add(division, celda.Column, celda.Row);

        Grid.SelectionChanged += (_, _) => MostrarResumen();
        Tema.Cambio += AlCambiarTema;
        _cboA.SelectedIndexChanged += (_, _) => MostrarComparacion();
        _cboB.SelectedIndexChanged += (_, _) => MostrarComparacion();
    }

    // Las series guardan colores fijos: se vuelven a pintar con los del tema nuevo.
    private void AlCambiarTema()
    {
        if (IsHandleCreated && !IsDisposed && !InvokeRequired)
        {
            MostrarResumen();
            MostrarAnios();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Tema.Cambio -= AlCambiarTema;
        }

        base.Dispose(disposing);
    }

    private Temporada? Seleccionada => _datos.Temporadas.FirstOrDefault(t => t.Id == IdSeleccionado);

    private static Grafico CrearGrafico(TipoGrafico tipo, string titulo) => new()
    {
        Tipo = tipo,
        Titulo = titulo,
        Dock = DockStyle.Fill,
        Margin = new Padding(8)
    };

    private static TabPage Pagina(string titulo, Control contenido)
    {
        TabPage pagina = UiHelper.Pagina(titulo);
        contenido.Dock = DockStyle.Fill;
        pagina.Controls.Add(contenido);
        return pagina;
    }

    /// <summary>Una fila de columnas en porcentaje.</summary>
    private static TableLayoutPanel Tabla(params (Control Control, float Ancho)[][] columnas)
    {
        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = columnas.Length,
            RowCount = 1,
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        foreach (var (control, ancho) in columnas.SelectMany(c => c))
        {
            tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, ancho));
            tabla.Controls.Add(control);
        }
        return tabla;
    }

    private void CrearGrillas()
    {
        foreach (DataGridView grid in new[] { _gridMeses, _gridFases, _gridTorneos, _gridComparacion, _gridAnios })
        {
            grid.VirtualMode = false;
        }

        UiHelper.AgregarColumna(_gridMeses, nameof(MesTemporada.Nombre), "Mes", 80);
        UiHelper.AgregarColumna(_gridMeses, nameof(MesTemporada.Partidos), "Partidos", 70);
        UiHelper.AgregarColumna(_gridMeses, nameof(MesTemporada.Ganados), "Ganados", 70);
        UiHelper.AgregarColumna(_gridMeses, nameof(MesTemporada.Empatados), "Empatados", 75);
        UiHelper.AgregarColumna(_gridMeses, nameof(MesTemporada.Perdidos), "Perdidos", 70);
        UiHelper.AgregarColumna(_gridMeses, nameof(MesTemporada.Goles), "Goles", 60);
        UiHelper.AgregarColumna(_gridMeses, nameof(MesTemporada.Asistencias), "Asistencias", 80);
        UiHelper.AgregarColumna(_gridMeses, nameof(MesTemporada.Lesiones), "Lesiones", 70);
        UiHelper.AgregarColumna(_gridMeses, nameof(MesTemporada.Ingresos), "Ingresos", 90, "N2");
        UiHelper.AgregarColumna(_gridMeses, nameof(MesTemporada.Gastos), "Gastos", 90, "N2");

        UiHelper.AgregarColumna(_gridFases, nameof(FaseTemporada.Nombre), "Fase", 160);
        UiHelper.AgregarColumna(_gridFases, nameof(FaseTemporada.InicioTexto), "Desde", 80);
        UiHelper.AgregarColumna(_gridFases, nameof(FaseTemporada.FinTexto), "Hasta", 80);

        UiHelper.AgregarColumna(_gridTorneos, nameof(TorneoFicha.Nombre), "Torneo", 160);
        UiHelper.AgregarColumna(_gridTorneos, nameof(TorneoFicha.TipoTexto), "Tipo", 120);
        UiHelper.AgregarColumna(_gridTorneos, nameof(TorneoFicha.ProgresoTexto), "Jugados", 70);
        UiHelper.AgregarColumna(_gridTorneos, nameof(TorneoFicha.EstadoTexto), "Estado", 110);
        UiHelper.AgregarColumna(_gridTorneos, nameof(TorneoFicha.LiderTexto), "Líder / campeón", 140);

        UiHelper.AgregarColumna(_gridComparacion, nameof(FilaComparacion.Metrica), "Métrica", 150);
        UiHelper.AgregarColumna(_gridComparacion, nameof(FilaComparacion.A), "A", 90);
        UiHelper.AgregarColumna(_gridComparacion, nameof(FilaComparacion.B), "B", 90);
        UiHelper.AgregarColumna(_gridComparacion, nameof(FilaComparacion.Diferencia), "Diferencia", 90);

        UiHelper.AgregarColumna(_gridAnios, nameof(BalanceAnual.Anio), "Año", 55);
        UiHelper.AgregarColumna(_gridAnios, nameof(BalanceAnual.Puntos), "Pts", 45);
        UiHelper.AgregarColumna(_gridAnios, nameof(BalanceAnual.Jugados), "PJ", 45);
        UiHelper.AgregarColumna(_gridAnios, nameof(BalanceAnual.Ganados), "PG", 45);
        UiHelper.AgregarColumna(_gridAnios, nameof(BalanceAnual.Empatados), "PE", 45);
        UiHelper.AgregarColumna(_gridAnios, nameof(BalanceAnual.Perdidos), "PP", 45);
        UiHelper.AgregarColumna(_gridAnios, nameof(BalanceAnual.GolesFavor), "GF", 45);
        UiHelper.AgregarColumna(_gridAnios, nameof(BalanceAnual.GolesContra), "GC", 45);
        UiHelper.AgregarColumna(_gridAnios, nameof(BalanceAnual.Diferencia), "DG", 45, "+0;-0;0");
        UiHelper.AgregarColumna(_gridAnios, nameof(BalanceAnual.PorcentajeVictorias), "% V", 55, "0.0");
    }

    private TableLayoutPanel CrearResumen()
    {
        var tarjetas = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(8, 8, 8, 0),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        tarjetas.Controls.AddRange([_kpiPartidos, _kpiGoles, _kpiVictorias, _kpiRendimiento, _kpiLesiones, _kpiFatiga]);
        foreach (Control tarjeta in tarjetas.Controls)
        {
            tarjeta.Width = 166;
        }
        return Filas((tarjetas, SizeType.AutoSize, 0),
            (Tabla([(_graficoMeses, 50)], [(_graficoGoles, 50)]), SizeType.Percent, 100));
    }

    private TableLayoutPanel CrearFasesYTorneos()
        => Filas(
            (UiHelper.Separador("Fases"), SizeType.AutoSize, 0),
            (_gridFases, SizeType.Percent, 40),
            (UiHelper.Separador("Torneos asociados"), SizeType.AutoSize, 0),
            (_gridTorneos, SizeType.Percent, 60),
            (_lblTorneos, SizeType.AutoSize, 0));

    private TableLayoutPanel CrearComparacion()
    {
        _cboA.Width = _cboB.Width = 220;
        var barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 4),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        barra.Controls.Add(UiHelper.CampoFiltro("Temporada A:", _cboA));
        barra.Controls.Add(UiHelper.CampoFiltro("Temporada B:", _cboB));
        return Filas((barra, SizeType.AutoSize, 0),
            (Tabla([(_gridComparacion, 50)], [(_graficoComparacion, 50)]), SizeType.Percent, 100));
    }

    private static TableLayoutPanel Filas(params (Control Control, SizeType Tipo, float Alto)[] filas)
    {
        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = filas.Length,
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        foreach (var (control, tipo, alto) in filas)
        {
            tabla.RowStyles.Add(new RowStyle(tipo, alto));
            tabla.Controls.Add(control);
        }
        return tabla;
    }

    protected override void CrearColumnas()
    {
        UiHelper.AgregarColumna(Grid, nameof(TemporadaListItem.Nombre), "Temporada", 170);
        UiHelper.AgregarColumna(Grid, nameof(TemporadaListItem.InicioTexto), "Inicio", 80);
        UiHelper.AgregarColumna(Grid, nameof(TemporadaListItem.FinTexto), "Fin", 80);
        UiHelper.AgregarColumna(Grid, nameof(TemporadaListItem.EstadoTexto), "Estado", 90);
        UiHelper.AgregarColumna(Grid, nameof(TemporadaListItem.Torneos), "Torneos", 60);
        UiHelper.AgregarColumna(Grid, nameof(TemporadaListItem.Descripcion), "Descripción", 220);
    }

    protected override async Task CargarAsync()
    {
        string buscar = TxtBuscar.Text.Trim();
        _datos = await EnSegundoPlano(() => Servicios.Temporadas.ObtenerDatosAsync());
        var lista = _datos.Temporadas
            .Where(t => buscar.Length == 0 || t.Nombre.Contains(buscar, StringComparison.CurrentCultureIgnoreCase))
            .Select(t => new TemporadaListItem(t, DateTime.Today))
            .ToList();
        MostrarLista(lista);
        MostrarResumen();
        CargarCombos();
        MostrarAnios();
        MensajeEstado = $"{lista.Count} temporada(s)";
    }

    private void CargarCombos()
    {
        foreach (var (combo, porDefecto) in new[] { (_cboA, 1), (_cboB, 0) })
        {
            // Las temporadas vienen de la más nueva a la más vieja: A = anterior, B = última.
            long? actual = (combo.SelectedItem as Temporada)?.Id;
            UiHelper.CargarOpciones(combo, _datos.Temporadas, seleccionarPrimero: false);
            int indice = _datos.Temporadas.ToList().FindIndex(t => t.Id == actual);
            combo.SelectedIndex = indice >= 0 ? indice : Math.Min(porDefecto, combo.Items.Count - 1);
        }
        MostrarComparacion();
    }

    private void MostrarResumen()
    {
        if (IsDisposed)
        {
            return;
        }

        Temporada? t = Seleccionada;
        ResumenTemporada r = t is null
            ? new ResumenTemporada([], [], 0, 0, 0, 0, "", 0)
            : TemporadaService.CalcularResumen(t, _datos, DateTime.Today);

        _kpiPartidos.Mostrar($"{r.Partidos}", $"{r.Ganados} G · {r.Empatados} E · {r.Perdidos} P");
        _kpiGoles.Mostrar($"{r.Goles}", $"{r.PromedioGoles:0.00} por partido");
        _kpiVictorias.Mostrar($"{r.PorcentajeVictorias:0}%", "con resultado cargado");
        _kpiRendimiento.Mostrar($"{r.Rendimiento:0.0}", "promedio de 1 a 10");
        _kpiLesiones.Mostrar($"{r.Lesiones}", "en la temporada");
        _kpiFatiga.ColorAcento = () => r.Fatiga >= 50 ? Tema.Peligro : Tema.Exito;
        _kpiFatiga.Mostrar($"{r.Fatiga}%", $"últimos {TemporadaService.DiasFatiga} días");

        var meses = r.Partidos == 0 ? [] : r.Meses;
        var nombres = meses.Select(m => m.Nombre).ToList();
        _graficoMeses.Establecer(nombres,
            new SerieGrafico("Ganados", meses.Select(m => (double)m.Ganados).ToList(), Tema.Exito),
            new SerieGrafico("Empatados", meses.Select(m => (double)m.Empatados).ToList(), Grafico.PaletaSeries[2]),
            new SerieGrafico("Perdidos", meses.Select(m => (double)m.Perdidos).ToList(), Tema.Peligro));
        _graficoGoles.Establecer(nombres,
            new SerieGrafico("Goles", meses.Select(m => (double)m.Goles).ToList()),
            new SerieGrafico("Asistencias", meses.Select(m => (double)m.Asistencias).ToList()));

        _gridMeses.DataSource = r.Meses.ToList();
        _gridFases.DataSource = t is null ? new List<FaseTemporada>() : TemporadaService.Fases(t);
        _gridTorneos.DataSource = r.Torneos.ToList();
        _lblTorneos.Text = r.MejorEquipo.Length == 0
            ? "Asocie torneos al editar la temporada."
            : $"{r.PartidosTorneos} partido(s) y {r.GolesTorneos} gol(es) en torneos · equipo con más puntos: " +
              $"{r.MejorEquipo} ({r.PuntosMejorEquipo})";
    }

    private void MostrarComparacion()
    {
        if (_cboA.SelectedItem is not Temporada a || _cboB.SelectedItem is not Temporada b)
        {
            _gridComparacion.DataSource = new List<FilaComparacion>();
            _graficoComparacion.Establecer([]);
            return;
        }

        ResumenTemporada ra = TemporadaService.CalcularResumen(a, _datos, DateTime.Today);
        ResumenTemporada rb = TemporadaService.CalcularResumen(b, _datos, DateTime.Today);
        _gridComparacion.Columns[1].HeaderText = a.Nombre;
        _gridComparacion.Columns[2].HeaderText = b.Nombre;
        _gridComparacion.DataSource = TemporadaService.Comparar(ra, rb);
        static List<double> Valores(ResumenTemporada r) => [r.Partidos, r.Goles, r.Asistencias, r.Ganados, r.Perdidos];
        _graficoComparacion.Establecer(["Partidos", "Goles", "Asist.", "Ganados", "Perdidos"],
            new SerieGrafico(a.Nombre, Valores(ra)),
            new SerieGrafico(b.Nombre, Valores(rb)));
    }

    private void MostrarAnios()
    {
        _gridAnios.DataSource = _datos.PorAnio.ToList();
        var anios = _datos.PorAnio.Reverse().ToList();
        _graficoAnios.Establecer(anios.Select(x => x.Anio).ToList(),
            new SerieGrafico("Ganados", anios.Select(x => (double)x.Ganados).ToList(), Tema.Exito),
            new SerieGrafico("Empatados", anios.Select(x => (double)x.Empatados).ToList(), Grafico.PaletaSeries[2]),
            new SerieGrafico("Perdidos", anios.Select(x => (double)x.Perdidos).ToList(), Tema.Peligro));
    }

    protected override Task CrearAsync() => AbrirEditorAsync(null);

    protected override Task EditarAsync(long id) => AbrirEditorAsync(id);

    private async Task AbrirEditorAsync(long? id)
    {
        using var formulario = new TemporadaEditForm(Servicios, id);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await RecargarAsync();
        }
    }

    protected override async Task EliminarAsync(long id)
    {
        if (Seleccionada is not Temporada t || !UiHelper.Confirmar(this,
            $"¿Eliminar la temporada \"{t.Nombre}\"? Los partidos y los torneos no se borran."))
        {
            return;
        }

        try
        {
            await AsyncBackground.EjecutarAsync(() => Servicios.Temporadas.EliminarAsync(id));
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar la temporada");
        }
    }

    private async Task ExportarResumenAsync()
    {
        if (Seleccionada is not Temporada t)
        {
            UiHelper.Informar(this, "Elija una temporada.");
            return;
        }

        try
        {
            string nombre = string.Join("_", t.Nombre.Split(Path.GetInvalidFileNameChars()));
            using var dialogo = new SaveFileDialog
            {
                Filter = "Texto (*.txt)|*.txt",
                FileName = $"temporada_{nombre}.txt"
            };
            if (dialogo.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            string texto = TemporadaService.Texto(
                t, TemporadaService.CalcularResumen(t, _datos, DateTime.Today), DateTime.Today);
            await File.WriteAllTextAsync(dialogo.FileName, texto, Encoding.UTF8);
            LblEstado.Text = $"Resumen guardado en {dialogo.FileName}";
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "exportar el resumen");
        }
    }
}