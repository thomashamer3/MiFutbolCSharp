using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Estadisticas;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Estadisticas;

/// <summary>
/// Estadísticas y análisis básico (estadisticas.c + analisis.c de MiFutbolC)
/// con gráficos. Los partidos se leen una vez; cambiar el año recalcula en memoria.
/// </summary>
public sealed class EstadisticasForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly ComboBox _cboAnio = UiHelper.Combo();

    private readonly ComboBox _cboAgrupar = UiHelper.Combo();

    private readonly Label _lblEstado = UiHelper.Etiqueta("Cargando...");

    private readonly TarjetaKpi _kpiPartidos = new("Partidos");
    private readonly TarjetaKpi _kpiGoles = new("Goles", () => Tema.Exito);
    private readonly TarjetaKpi _kpiAsistencias = new("Asistencias", () => Grafico.PaletaSeries[2]);
    private readonly TarjetaKpi _kpiVictorias = new("% de victorias", () => Tema.Exito);
    private readonly TarjetaKpi _kpiRendimiento = new("Rendimiento medio", () => Grafico.PaletaSeries[3]);
    private readonly TarjetaKpi _kpiRacha = new("Racha de victorias", () => Grafico.PaletaSeries[5]);

    private readonly Grafico _graficoResultados = new() { Tipo = TipoGrafico.Dona, Titulo = "Resultados", FormatoValor = "0" };
    private readonly Grafico _graficoEvolucion = new() { Tipo = TipoGrafico.Linea, Titulo = "Rendimiento de los últimos partidos", Maximo = 10 };
    private readonly Grafico _graficoMesGoles = new() { Tipo = TipoGrafico.Barras, Titulo = "Goles y asistencias por mes", FormatoValor = "0" };
    private readonly Grafico _graficoMesPartidos = new() { Tipo = TipoGrafico.Linea, Titulo = "Partidos jugados por mes", FormatoValor = "0" };
    private readonly Grafico _graficoGrupoPartidos = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "Partidos", FormatoValor = "0" };
    private readonly Grafico _graficoGrupoVictorias = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "% de victorias", FormatoValor = "0'%'", Maximo = 100 };
    private readonly Grafico _graficoComparacion = new() { Tipo = TipoGrafico.Barras, Titulo = "Últimos 5 partidos vs. su promedio", FormatoValor = "0.##" };
    private readonly Grafico _graficoTipo = new() { Tipo = TipoGrafico.Dona, Titulo = "Partidos por tipo", FormatoValor = "0" };

    private readonly TarjetaKpi _kpiLesiones = new("Lesiones", () => Tema.Peligro);
    private readonly TarjetaKpi _kpiEntreLesiones = new("Días entre lesiones", () => Grafico.PaletaSeries[3]);
    private readonly TarjetaKpi _kpiAntes = new("G+A antes de lesionarse", () => Tema.Exito);
    private readonly TarjetaKpi _kpiDespues = new("G+A después de lesionarse", () => Grafico.PaletaSeries[2]);

    private readonly Grafico _graficoLesionTipo = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "Lesiones por tipo", FormatoValor = "0" };
    private readonly Grafico _graficoLesionMes = new() { Tipo = TipoGrafico.Barras, Titulo = "Lesiones por mes", FormatoValor = "0" };
    private readonly Grafico _graficoLesionCamiseta = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "Lesiones por camiseta", FormatoValor = "0" };

    private readonly DataGridView _gridGrupos = UiHelper.CrearGrid();

    private readonly ComboBox _cboComparar = UiHelper.Combo();
    private readonly ComboBox _cboA = UiHelper.Combo();
    private readonly ComboBox _cboB = UiHelper.Combo();
    private readonly TemaDateTimePicker _dtpDesdeA = FechaComparar(-12);
    private readonly TemaDateTimePicker _dtpHastaA = FechaComparar(-6);
    private readonly TemaDateTimePicker _dtpDesdeB = FechaComparar(-6);
    private readonly TemaDateTimePicker _dtpHastaB = FechaComparar(0);
    private readonly FlowLayoutPanel _panelEntidades = PanelFiltros();
    private readonly FlowLayoutPanel _panelPeriodos = PanelFiltros();
    private readonly Label _lblComparacion = UiHelper.Etiqueta("");
    private readonly DataGridView _gridComparacion = UiHelper.CrearGrid();
    private readonly Grafico _graficoComparar = new() { Tipo = TipoGrafico.Barras, Titulo = "Promedio por partido", FormatoValor = "0.##" };

    private IReadOnlyList<PartidoListItem> _partidosFiltrados = [];

    private readonly Label _lblMensaje = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI Semibold", 12f),
        Padding = new Padding(14, 10, 14, 4),
        Tag = RolTema.Acento
    };

    private readonly Label _lblDetalleAnalisis = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 10f),
        Padding = new Padding(14, 4, 14, 10),
        Tag = RolTema.Texto
    };

    private List<PartidoListItem> _partidos = [];

    private List<LesionListItem> _lesiones = [];

    private ResumenEstadisticas? _resumen;

    public const int PestanaAnalisis = 3;

    public EstadisticasForm(AppServices servicios, int pestana = 0)
    {
        _servicios = servicios;
        Text = "Estadísticas";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(900, 600);
        ClientSize = new Size(1120, 760);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        _cboAnio.Width = 150;
        _cboAnio.SelectedIndexChanged += (_, _) => Recalcular();
        _cboAgrupar.Width = 150;
        UiHelper.CargarOpciones(_cboAgrupar, new[] { "Cancha", "Camiseta", "Clima", "Tipo de partido" });
        _cboAgrupar.SelectedIndexChanged += (_, _) => MostrarGrupos();

        var barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(12, 6, 12, 6),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        var btnActualizar = UiHelper.Boton("Actualizar");
        btnActualizar.Click += async (_, _) => await CargarAsync();
        barra.Controls.Add(UiHelper.CampoFiltro("Año:", _cboAnio));
        barra.Controls.Add(btnActualizar);
        _lblEstado.Margin = new Padding(12, 10, 3, 3);
        _lblEstado.Tag = RolTema.TextoSecundario;
        barra.Controls.Add(_lblEstado);

        var pestanas = new TemaTabControl { Dock = DockStyle.Fill };
        pestanas.TabPages.Add(CrearPaginaResumen());
        pestanas.TabPages.Add(CrearPagina("Por mes", Grilla(1, 2, _graficoMesGoles, _graficoMesPartidos)));
        pestanas.TabPages.Add(CrearPaginaGrupos());
        pestanas.TabPages.Add(CrearPaginaAnalisis());
        pestanas.TabPages.Add(CrearPaginaLesiones());
        pestanas.TabPages.Add(CrearPaginaComparar());
        pestanas.SelectedIndex = pestana;

        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.Controls.Add(AppBrand.CrearEncabezado("Estadísticas y análisis de sus partidos", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(barra, 0, 1);
        raiz.Controls.Add(pestanas, 0, 2);
        Controls.Add(raiz);

        KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.F5)
            {
                await CargarAsync();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        };
        Shown += async (_, _) => await CargarAsync();
    }

    private static TabPage CrearPagina(string titulo, Control contenido)
    {
        TabPage pagina = UiHelper.Pagina(titulo);
        pagina.BackColor = Tema.Fondo;
        pagina.Tag = RolTema.Fondo;
        contenido.Dock = DockStyle.Fill;
        pagina.Controls.Add(contenido);
        return pagina;
    }

    /// <summary>Cuadrícula de controles con celdas de igual tamaño.</summary>
    private static TableLayoutPanel Grilla(int columnas, int filas, params Control[] controles)
    {
        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = columnas,
            RowCount = filas,
            Padding = new Padding(8),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        for (int c = 0; c < columnas; c++)
        {
            tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columnas));
        }
        for (int f = 0; f < filas; f++)
        {
            tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / filas));
        }
        foreach (Control control in controles)
        {
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(8);
            tabla.Controls.Add(control);
        }
        return tabla;
    }

    private TabPage CrearPaginaResumen()
    {
        var tarjetas = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(8, 8, 8, 0),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        tarjetas.Controls.AddRange([_kpiPartidos, _kpiGoles, _kpiAsistencias, _kpiVictorias, _kpiRendimiento, _kpiRacha]);
        foreach (Control tarjeta in tarjetas.Controls)
        {
            tarjeta.Width = 158;
        }

        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        tabla.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tabla.Controls.Add(tarjetas, 0, 0);
        tabla.Controls.Add(Grilla(2, 1, _graficoResultados, _graficoEvolucion), 0, 1);
        return CrearPagina("Resumen", tabla);
    }

    private TabPage CrearPaginaGrupos()
    {
        UiHelper.AgregarColumna(_gridGrupos, nameof(GrupoEstadistico.Nombre), "Nombre", 160);
        UiHelper.AgregarColumna(_gridGrupos, nameof(GrupoEstadistico.Partidos), "Partidos", 60);
        UiHelper.AgregarColumna(_gridGrupos, nameof(GrupoEstadistico.Goles), "Goles", 55);
        UiHelper.AgregarColumna(_gridGrupos, nameof(GrupoEstadistico.Asistencias), "Asist.", 55);
        UiHelper.AgregarColumna(_gridGrupos, nameof(GrupoEstadistico.Victorias), "V", 40);
        UiHelper.AgregarColumna(_gridGrupos, nameof(GrupoEstadistico.Empates), "E", 40);
        UiHelper.AgregarColumna(_gridGrupos, nameof(GrupoEstadistico.Derrotas), "D", 40);
        UiHelper.AgregarColumna(_gridGrupos, nameof(GrupoEstadistico.PorcentajeVictorias), "% V", 55, "0.#");
        UiHelper.AgregarColumna(_gridGrupos, nameof(GrupoEstadistico.GolesPorPartido), "Goles/PJ", 60, "0.##");
        UiHelper.AgregarColumna(_gridGrupos, nameof(GrupoEstadistico.RendimientoPromedio), "Rend.", 55, "0.#");
        _gridGrupos.VirtualMode = false;
        _gridGrupos.Margin = new Padding(8);

        var barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(8, 8, 8, 0),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        barra.Controls.Add(UiHelper.CampoFiltro("Agrupar por:", _cboAgrupar));

        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        tabla.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        tabla.Controls.Add(barra, 0, 0);
        tabla.Controls.Add(Grilla(2, 1, _graficoGrupoPartidos, _graficoGrupoVictorias), 0, 1);
        _gridGrupos.Dock = DockStyle.Fill;
        tabla.Controls.Add(_gridGrupos, 0, 2);
        return CrearPagina("Canchas y camisetas", tabla);
    }

    private TabPage CrearPaginaAnalisis()
    {
        var textos = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(8),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        textos.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        textos.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        textos.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        textos.Controls.Add(_lblMensaje, 0, 0);
        textos.Controls.Add(_lblDetalleAnalisis, 0, 1);
        var btnQuimica = UiHelper.Boton("Química de jugadores");
        btnQuimica.Margin = new Padding(14, 4, 14, 10);
        btnQuimica.Click += (_, _) =>
        {
            using var quimica = new Forms.Quimica.QuimicaForm(_servicios);
            quimica.ShowDialog(this);
        };
        textos.Controls.Add(btnQuimica, 0, 2);

        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(8),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        _graficoComparacion.Dock = DockStyle.Fill;
        _graficoComparacion.Margin = new Padding(8);
        _graficoTipo.Dock = DockStyle.Fill;
        _graficoTipo.Margin = new Padding(8);
        tabla.Controls.Add(textos, 0, 0);
        tabla.SetRowSpan(textos, 2);
        tabla.Controls.Add(_graficoComparacion, 1, 0);
        tabla.Controls.Add(_graficoTipo, 1, 1);
        return CrearPagina("Análisis", tabla);
    }

    private TabPage CrearPaginaLesiones()
    {
        var tarjetas = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(8, 8, 8, 0),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        tarjetas.Controls.AddRange([_kpiLesiones, _kpiEntreLesiones, _kpiAntes, _kpiDespues]);
        foreach (Control tarjeta in tarjetas.Controls)
        {
            tarjeta.Width = 190;
        }

        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        tabla.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tabla.Controls.Add(tarjetas, 0, 0);
        tabla.Controls.Add(Grilla(3, 1, _graficoLesionTipo, _graficoLesionMes, _graficoLesionCamiseta), 0, 1);
        return CrearPagina("Lesiones", tabla);
    }

    private static TemaDateTimePicker FechaComparar(int meses) => new()
    {
        Format = DateTimePickerFormat.Short,
        Width = 110,
        Value = DateTime.Today.AddMonths(meses)
    };

    private static FlowLayoutPanel PanelFiltros() => new()
    {
        Dock = DockStyle.Fill,
        AutoSize = true,
        WrapContents = true,
        Padding = new Padding(8, 0, 8, 0),
        BackColor = Tema.Fondo,
        Tag = RolTema.Fondo
    };

    /// <summary>Comparador A/B de analisis.c: dos camisetas, dos canchas o dos periodos.</summary>
    private TabPage CrearPaginaComparar()
    {
        _cboComparar.Width = 130;
        UiHelper.CargarOpciones(_cboComparar, new[] { "Camisetas", "Canchas", "Periodos" });
        _cboA.Width = 200;
        _cboB.Width = 200;
        _cboComparar.SelectedIndexChanged += (_, _) => { CargarOpcionesComparar(); CompararAB(); };
        _cboA.SelectedIndexChanged += (_, _) => CompararAB();
        _cboB.SelectedIndexChanged += (_, _) => CompararAB();
        foreach (DateTimePicker fecha in new[] { _dtpDesdeA, _dtpHastaA, _dtpDesdeB, _dtpHastaB })
        {
            fecha.ValueChanged += (_, _) => CompararAB();
        }

        var barra = PanelFiltros();
        barra.Padding = new Padding(8, 8, 8, 0);
        barra.Controls.Add(UiHelper.CampoFiltro("Comparar:", _cboComparar));
        _panelEntidades.Controls.Add(UiHelper.CampoFiltro("A:", _cboA));
        _panelEntidades.Controls.Add(UiHelper.CampoFiltro("B:", _cboB));
        _panelPeriodos.Controls.Add(UiHelper.CampoFiltro("A desde:", _dtpDesdeA));
        _panelPeriodos.Controls.Add(UiHelper.CampoFiltro("hasta:", _dtpHastaA));
        _panelPeriodos.Controls.Add(UiHelper.CampoFiltro("B desde:", _dtpDesdeB));
        _panelPeriodos.Controls.Add(UiHelper.CampoFiltro("hasta:", _dtpHastaB));
        _panelPeriodos.Visible = false;
        barra.Controls.Add(_panelEntidades);
        barra.Controls.Add(_panelPeriodos);

        UiHelper.AgregarColumna(_gridComparacion, nameof(FilaComparador.Metrica), "Métrica", 110);
        UiHelper.AgregarColumna(_gridComparacion, nameof(FilaComparador.A), "A", 90, "0.##");
        UiHelper.AgregarColumna(_gridComparacion, nameof(FilaComparador.B), "B", 90, "0.##");
        UiHelper.AgregarColumna(_gridComparacion, nameof(FilaComparador.Diferencia), "Diferencia", 80, "+0.##;-0.##;0");
        UiHelper.AgregarColumna(_gridComparacion, nameof(FilaComparador.Porcentaje), "% sobre B", 80, "+0.#'%';-0.#'%';0'%'");
        UiHelper.AgregarColumna(_gridComparacion, nameof(FilaComparador.Ganador), "Mejor", 140);
        _gridComparacion.VirtualMode = false;
        _gridComparacion.Margin = new Padding(8);

        _lblComparacion.Margin = new Padding(16, 8, 8, 4);
        _lblComparacion.Tag = RolTema.TextoSecundario;

        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        tabla.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tabla.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tabla.Controls.Add(barra, 0, 0);
        tabla.Controls.Add(_lblComparacion, 0, 1);
        tabla.Controls.Add(Grilla(2, 1, _gridComparacion, _graficoComparar), 0, 2);
        return CrearPagina("Comparar", tabla);
    }

    private void CargarOpcionesComparar()
    {
        bool periodos = _cboComparar.SelectedIndex == 2;
        _panelEntidades.Visible = !periodos;
        _panelPeriodos.Visible = periodos;
        if (periodos)
        {
            return;
        }

        bool camisetas = _cboComparar.SelectedIndex == 0;
        var opciones = _partidosFiltrados
            .GroupBy(p => camisetas ? p.CamisetaId : p.CanchaId)
            .Select(g => new OpcionEntidad(g.Key, camisetas ? g.First().Camiseta : g.First().Cancha))
            .OrderBy(o => o.Texto, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        long? a = (_cboA.SelectedItem as OpcionEntidad)?.Id;
        long? b = (_cboB.SelectedItem as OpcionEntidad)?.Id;
        UiHelper.CargarOpciones(_cboA, opciones, seleccionarPrimero: false);
        UiHelper.CargarOpciones(_cboB, opciones, seleccionarPrimero: false);
        // Conserva la elección si sigue disponible; si no, propone las dos primeras.
        _cboA.SelectedIndex = Math.Max(opciones.FindIndex(o => o.Id == a), opciones.Count > 0 ? 0 : -1);
        int indiceB = opciones.FindIndex(o => o.Id == b);
        _cboB.SelectedIndex = indiceB >= 0 ? indiceB : Math.Min(1, opciones.Count - 1);
    }

    private void CompararAB()
    {
        List<PartidoListItem> a, b;
        string nombreA, nombreB;
        string? error;
        if (_cboComparar.SelectedIndex == 2)
        {
            error = Comparador.ValidarPeriodos(_dtpDesdeA.Value, _dtpHastaA.Value, _dtpDesdeB.Value, _dtpHastaB.Value);
            // Los periodos fijan sus fechas: no se limitan al año elegido arriba.
            a = Comparador.EnPeriodo(_partidos, _dtpDesdeA.Value, _dtpHastaA.Value);
            b = Comparador.EnPeriodo(_partidos, _dtpDesdeB.Value, _dtpHastaB.Value);
            (nombreA, nombreB) = ("Periodo A", "Periodo B");
        }
        else
        {
            var opcionA = _cboA.SelectedItem as OpcionEntidad;
            var opcionB = _cboB.SelectedItem as OpcionEntidad;
            error = Comparador.ValidarSeleccion(opcionA?.Id, opcionB?.Id);
            Func<PartidoListItem, long> clave = _cboComparar.SelectedIndex == 0 ? p => p.CamisetaId : p => p.CanchaId;
            a = [.. _partidosFiltrados.Where(p => clave(p) == opcionA?.Id)];
            b = [.. _partidosFiltrados.Where(p => clave(p) == opcionB?.Id)];
            (nombreA, nombreB) = (opcionA?.Texto ?? "A", opcionB?.Texto ?? "B");
        }

        if (error is not null)
        {
            _lblComparacion.Text = error;
            _gridComparacion.DataSource = null;
            _graficoComparar.Establecer([]);
            return;
        }

        MetricasLado ma = Comparador.Medir(a);
        MetricasLado mb = Comparador.Medir(b);
        IReadOnlyList<FilaComparador> filas = Comparador.Comparar(ma, mb, nombreA, nombreB);
        _lblComparacion.Text = $"{nombreA}: {ma.Partidos} partido(s) · {nombreB}: {mb.Partidos} partido(s). El rendimiento promedia solo los partidos calificados.";
        foreach (DataGridViewColumn columna in _gridComparacion.Columns)
        {
            columna.HeaderText = columna.DataPropertyName switch
            {
                nameof(FilaComparador.A) => nombreA,
                nameof(FilaComparador.B) => nombreB,
                _ => columna.HeaderText
            };
        }
        _gridComparacion.DataSource = filas.ToList();
        _graficoComparar.Establecer(filas.Select(f => f.Metrica).ToList(),
            new SerieGrafico(nombreA, filas.Select(f => f.A).ToList(), Grafico.PaletaSeries[0]),
            new SerieGrafico(nombreB, filas.Select(f => f.B).ToList(), Grafico.PaletaSeries[2]));
    }

    private async Task CargarAsync()
    {
        _lblEstado.Text = "Cargando...";
        try
        {
            _partidos = await AsyncBackground.EjecutarAsync(() => _servicios.Estadisticas.ObtenerPartidosAsync());
            _lesiones = await AsyncBackground.EjecutarAsync(() => _servicios.Lesiones.ObtenerListaAsync());
            if (IsDisposed)
            {
                return;
            }

            object? seleccion = _cboAnio.SelectedItem;
            var anios = new List<string> { "(Todos)" };
            anios.AddRange(EstadisticasPartidos.Anios(_partidos).Select(a => a.ToString()));
            _cboAnio.BeginUpdate();
            _cboAnio.Items.Clear();
            _cboAnio.Items.AddRange([.. anios]);
            _cboAnio.EndUpdate();
            int indice = seleccion is string texto ? anios.IndexOf(texto) : 0;
            _cboAnio.SelectedIndex = Math.Max(0, indice);
            Recalcular();
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudieron cargar las estadísticas.";
            UiHelper.MostrarError(this, ex, "cargar las estadísticas");
        }
    }

    private void Recalcular()
    {
        DateTime hoy = DateTime.Today;
        IReadOnlyList<PartidoListItem> partidos = _partidos;
        IReadOnlyList<LesionListItem> lesiones = _lesiones;
        if (_cboAnio.SelectedItem is string texto && int.TryParse(texto, out int anio))
        {
            partidos = _partidos.Where(p => p.FechaHora.Year == anio).ToList();
            lesiones = _lesiones.Where(l => l.Fecha.Year == anio).ToList();
            if (anio != hoy.Year)
            {
                hoy = new DateTime(anio, 12, 31);
            }
        }

        _resumen = EstadisticasPartidos.Calcular(partidos, hoy);
        _partidosFiltrados = partidos;
        CargarOpcionesComparar();
        CompararAB();
        MostrarResumen(_resumen);
        MostrarGrupos();
        MostrarLesiones(EstadisticasLesiones.Calcular(lesiones, partidos));
        _lblEstado.Text = $"{_resumen.Partidos} partido(s) · actualizado {DateTime.Now:HH:mm}";
    }

    private void MostrarLesiones(ResumenLesiones r)
    {
        _kpiLesiones.Mostrar(r.Total.ToString(), r.MesConMasLesiones is null ? $"{r.Activas} activa(s)" : $"{r.Activas} activa(s) · más en {r.MesConMasLesiones.ToLowerInvariant()}");
        _kpiEntreLesiones.Mostrar(r.DiasPromedioEntreLesiones is double dias ? $"{dias:0.#}" : "—", "con la misma camiseta");
        _kpiAntes.Mostrar(r.RendimientoAntes is double antes ? $"{antes:0.##}" : "—", "por partido");
        _kpiDespues.Mostrar(r.RendimientoDespues is double despues ? $"{despues:0.##}" : "—", "por partido");

        Mostrar(_graficoLesionTipo, r.PorTipo, Tema.Peligro);
        Mostrar(_graficoLesionMes, [.. r.PorMes.Select(m => m with { Nombre = m.Nombre[..3] })], Tema.Peligro);
        Mostrar(_graficoLesionCamiseta, r.PorCamiseta, Grafico.PaletaSeries[2]);

        static void Mostrar(Grafico grafico, IReadOnlyList<ConteoLesiones> conteos, Color color)
            => grafico.Establecer(conteos.Select(c => c.Nombre).ToList(),
                new SerieGrafico("Lesiones", conteos.Select(c => (double)c.Cantidad).ToList(), color));
    }

    private void MostrarResumen(ResumenEstadisticas r)
    {
        _kpiPartidos.Mostrar(r.Partidos.ToString(), $"{r.Victorias} V · {r.Empates} E · {r.Derrotas} D");
        _kpiGoles.Mostrar(r.Goles.ToString(), $"{r.GolesPorPartido:0.##} por partido");
        _kpiAsistencias.Mostrar(r.Asistencias.ToString(), $"{r.AsistenciasPorPartido:0.##} por partido");
        _kpiVictorias.Mostrar(r.ConResultado == 0 ? "—" : $"{r.PorcentajeVictorias:0}%", $"{r.ConResultado} con resultado");
        _kpiRendimiento.Mostrar(r.RendimientoPromedio == 0 ? "—" : $"{r.RendimientoPromedio:0.0}", "sobre 10");
        _kpiRacha.Mostrar(r.RachaVictoriasActual.ToString(), $"mejor: {r.MejorRachaVictorias} · invicto: {r.RachaInvictoActual}");

        _graficoResultados.ColoresCategoria = [Tema.Exito, Grafico.PaletaSeries[2], Tema.Peligro, Tema.TextoSecundario];
        _graficoResultados.Establecer(
            ["Victorias", "Empates", "Derrotas", "Sin resultado"],
            new SerieGrafico("Partidos", [r.Victorias, r.Empates, r.Derrotas, r.SinResultado]));

        var ultimos = r.Ultimos;
        _graficoEvolucion.Establecer(
            ultimos.Select(p => p.Fecha.ToString("dd/MM")).ToList(),
            new SerieGrafico("Rendimiento", ultimos.Select(p => (double)p.Rendimiento).ToList()));

        var meses = r.PorMes;
        var etiquetasMes = meses.Select(m => m.Nombre).ToList();
        _graficoMesGoles.Establecer(etiquetasMes,
            new SerieGrafico("Goles", meses.Select(m => (double)m.Goles).ToList(), Tema.Exito),
            new SerieGrafico("Asistencias", meses.Select(m => (double)m.Asistencias).ToList(), Grafico.PaletaSeries[2]));
        _graficoMesPartidos.Establecer(etiquetasMes,
            new SerieGrafico("Partidos", meses.Select(m => (double)m.Partidos).ToList()));

        _graficoTipo.ColoresCategoria = null;
        _graficoTipo.Establecer(r.PorTipo.Select(t => t.Nombre).ToList(),
            new SerieGrafico("Partidos", r.PorTipo.Select(t => (double)t.Partidos).ToList()));

        MostrarAnalisis(r);
    }

    private void MostrarAnalisis(ResumenEstadisticas r)
    {
        _lblMensaje.Text = r.Mensaje;
        var lineas = new List<string>();
        if (r.Comparacion is { } c)
        {
            lineas.Add($"Goles: {c.GolesRecientes:0.##} en los últimos 5 vs {c.GolesGeneral:0.##} de promedio {Flecha(c.GolesRecientes, c.GolesGeneral)}");
            lineas.Add($"Asistencias: {c.AsistenciasRecientes:0.##} vs {c.AsistenciasGeneral:0.##} {Flecha(c.AsistenciasRecientes, c.AsistenciasGeneral)}");
            if (c.RendimientoGeneral > 0)
            {
                lineas.Add($"Rendimiento: {c.RendimientoReciente:0.#} vs {c.RendimientoGeneral:0.#} {Flecha(c.RendimientoReciente, c.RendimientoGeneral)}");
            }
            lineas.Add("");
            _graficoComparacion.Establecer(["Goles", "Asistencias", "Rendimiento"],
                new SerieGrafico("Últimos 5", [c.GolesRecientes, c.AsistenciasRecientes, c.RendimientoReciente]),
                new SerieGrafico("Promedio", [c.GolesGeneral, c.AsistenciasGeneral, c.RendimientoGeneral], Tema.TextoSecundario));
        }
        else
        {
            _graficoComparacion.Establecer([]);
        }

        lineas.Add($"Racha actual marcando: {r.RachaGolesActual} partido(s) · mejor racha: {r.MejorRachaGoles}");
        lineas.Add($"Racha actual de victorias: {r.RachaVictoriasActual} · mejor: {r.MejorRachaVictorias}");
        lineas.Add($"Partidos seguidos sin perder: {r.RachaInvictoActual}");
        if (r.MejorPartido is { } mejor)
        {
            lineas.Add("");
            lineas.Add($"Mejor partido: {mejor.FechaTexto} en {mejor.Cancha}" +
                       (string.IsNullOrWhiteSpace(mejor.Rival) ? "" : $" vs {mejor.Rival}") +
                       $" — {mejor.Goles} gol(es), {mejor.Asistencias} asistencia(s), {mejor.ResultadoTexto.ToLowerInvariant()}.");
        }
        if (r.PorCancha.FirstOrDefault(g => g.ConResultado >= 3) is { } canchaFavorita)
        {
            var mejorCancha = r.PorCancha.Where(g => g.ConResultado >= 3).MaxBy(g => g.PorcentajeVictorias)!;
            lineas.Add($"Cancha más jugada: {canchaFavorita.Nombre} ({canchaFavorita.Partidos} PJ). " +
                       $"Donde más gana: {mejorCancha.Nombre} ({mejorCancha.PorcentajeVictorias:0}% de victorias).");
        }
        _lblDetalleAnalisis.Text = string.Join(Environment.NewLine, lineas);
    }

    private static string Flecha(double reciente, double general)
        => reciente > general + 0.05 ? "▲" : reciente < general - 0.05 ? "▼" : "＝";

    private void MostrarGrupos()
    {
        if (_resumen is null)
        {
            return;
        }

        (IReadOnlyList<GrupoEstadistico> grupos, string nombre) = _cboAgrupar.SelectedIndex switch
        {
            1 => (_resumen.PorCamiseta, "camiseta"),
            2 => (_resumen.PorClima, "clima"),
            3 => (_resumen.PorTipo, "tipo"),
            _ => (_resumen.PorCancha, "cancha")
        };

        var top = grupos.Take(8).ToList();
        var etiquetas = top.Select(g => g.Nombre).ToList();
        _graficoGrupoPartidos.Titulo = $"Partidos por {nombre}";
        _graficoGrupoPartidos.Establecer(etiquetas,
            new SerieGrafico("Partidos", top.Select(g => (double)g.Partidos).ToList()));
        _graficoGrupoVictorias.Titulo = $"% de victorias por {nombre}";
        _graficoGrupoVictorias.Establecer(etiquetas,
            new SerieGrafico("% victorias", top.Select(g => g.PorcentajeVictorias).ToList(), Tema.Exito));
        _gridGrupos.DataSource = grupos.ToList();
    }
}
