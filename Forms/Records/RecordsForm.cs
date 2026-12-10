using MiFutbolC.Domain.Records;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Partidos;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Records;

/// <summary>
/// Récords y rankings (opción 18 de MiFutbolC): tarjetas con los récords y una
/// pestaña de rankings con gráficos y grillas. Las tarjetas de un partido y las
/// grillas abren el partido (clic / doble clic).
/// </summary>
public sealed class RecordsForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly Label _lblEstado = UiHelper.Etiqueta("Cargando...");

    private readonly TarjetaKpi _kpiGoles;

    private readonly TarjetaKpi _kpiAsistencias;

    private readonly TarjetaKpi _kpiContribucion;

    private readonly TarjetaKpi _kpiMejorRendimiento;

    private readonly TarjetaKpi _kpiPeorRendimiento;

    private readonly TarjetaKpi _kpiMejorCombinacion = new("Mejor cancha + camiseta", () => Tema.Exito);

    private readonly TarjetaKpi _kpiPeorCombinacion = new("Peor cancha + camiseta", () => Tema.Peligro);

    private readonly TarjetaKpi _kpiMejorTemporada = new("Mejor temporada", () => Tema.Exito);

    private readonly TarjetaKpi _kpiPeorTemporada = new("Peor temporada", () => Tema.Peligro);

    private readonly TarjetaKpi _kpiRachaGoleadora = new("Mejor racha goleadora", () => Grafico.PaletaSeries[5]);

    private readonly TarjetaKpi _kpiRachaSinGoles = new("Peor racha sin goles", () => Tema.TextoSecundario);

    private readonly TarjetaKpi _kpiSinGoles = new("Partidos sin goles", () => Tema.TextoSecundario);

    private readonly TarjetaKpi _kpiSinAsistencias = new("Partidos sin asistencias", () => Tema.TextoSecundario);

    private readonly Grafico _graficoCamisetas = new()
    {
        Tipo = TipoGrafico.BarrasHorizontales,
        Titulo = "% de victorias por camiseta (V-E-D)",
        FormatoValor = "0.#'%'",
        Maximo = 100
    };

    private readonly Grafico _graficoTemporadas = new()
    {
        Tipo = TipoGrafico.BarrasHorizontales,
        Titulo = "Rendimiento promedio por temporada",
        FormatoValor = "0.00",
        Maximo = 10
    };

    private readonly DataGridView _gridTop = UiHelper.CrearGrid();

    private readonly DataGridView _gridCombinaciones = UiHelper.CrearGrid();

    private ResumenRecords? _resumen;

    private int _totalPartidos;

    public RecordsForm(AppServices servicios)
    {
        _servicios = servicios;
        Text = "Récords y rankings";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(900, 600);
        ClientSize = new Size(1120, 760);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        _kpiGoles = new("Más goles en un partido", () => Tema.Exito, () => AbrirPartido(_resumen?.MasGoles));
        _kpiAsistencias = new("Más asistencias en un partido", () => Grafico.PaletaSeries[2], () => AbrirPartido(_resumen?.MasAsistencias));
        _kpiContribucion = new("Más goles + asistencias", () => Tema.Acento, () => AbrirPartido(_resumen?.MejorContribucion));
        _kpiMejorRendimiento = new("Mejor rendimiento", () => Grafico.PaletaSeries[3], () => AbrirPartido(_resumen?.MejorRendimiento));
        _kpiPeorRendimiento = new("Peor rendimiento", () => Tema.Peligro, () => AbrirPartido(_resumen?.PeorRendimiento));

        var btnActualizar = UiHelper.Boton("Actualizar");
        btnActualizar.Click += async (_, _) => await CargarAsync();
        var barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(12, 6, 12, 6),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        barra.Controls.Add(btnActualizar);
        _lblEstado.Margin = new Padding(12, 10, 3, 3);
        _lblEstado.Tag = RolTema.TextoSecundario;
        barra.Controls.Add(_lblEstado);

        var pestanas = new TemaTabControl { Dock = DockStyle.Fill };
        pestanas.TabPages.Add(CrearPaginaRecords());
        pestanas.TabPages.Add(CrearPaginaRankings());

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
        raiz.Controls.Add(AppBrand.CrearEncabezado("Récords y rankings de sus partidos", 62, 34, 14f), 0, 0);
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

    private TabPage CrearPaginaRecords()
    {
        var tarjetas = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(8),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        tarjetas.Controls.AddRange([
            _kpiGoles, _kpiAsistencias, _kpiContribucion, _kpiMejorRendimiento, _kpiPeorRendimiento,
            _kpiMejorCombinacion, _kpiPeorCombinacion, _kpiMejorTemporada, _kpiPeorTemporada,
            _kpiRachaGoleadora, _kpiRachaSinGoles, _kpiSinGoles, _kpiSinAsistencias]);
        foreach (Control tarjeta in tarjetas.Controls)
        {
            tarjeta.Width = 250;
        }
        return CrearPagina("Récords", tarjetas);
    }

    private TabPage CrearPaginaRankings()
    {
        UiHelper.AgregarColumna(_gridTop, nameof(PartidoListItem.FechaTexto), "Fecha", 110);
        UiHelper.AgregarColumna(_gridTop, nameof(PartidoListItem.Cancha), "Cancha", 120);
        UiHelper.AgregarColumna(_gridTop, nameof(PartidoListItem.Rival), "Rival", 100);
        UiHelper.AgregarColumna(_gridTop, nameof(PartidoListItem.Goles), "Goles", 50);
        UiHelper.AgregarColumna(_gridTop, nameof(PartidoListItem.Asistencias), "Asist.", 50);
        UiHelper.AgregarColumna(_gridTop, nameof(PartidoListItem.Rendimiento), "Rend.", 50);
        UiHelper.AgregarColumna(_gridTop, nameof(PartidoListItem.ResultadoTexto), "Resultado", 80);
        _gridTop.VirtualMode = false;
        _gridTop.AccessibleName = "Top 5 partidos";
        _gridTop.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && _gridTop.Rows[e.RowIndex].DataBoundItem is PartidoListItem partido)
            {
                AbrirPartido(partido);
            }
        };
        _gridTop.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && _gridTop.CurrentRow?.DataBoundItem is PartidoListItem partido)
            {
                e.Handled = true;
                AbrirPartido(partido);
            }
        };

        UiHelper.AgregarColumna(_gridCombinaciones, nameof(CombinacionRendimiento.Cancha), "Cancha", 130);
        UiHelper.AgregarColumna(_gridCombinaciones, nameof(CombinacionRendimiento.Camiseta), "Camiseta", 130);
        UiHelper.AgregarColumna(_gridCombinaciones, nameof(CombinacionRendimiento.Promedio), "Rend. medio", 70, "0.00");
        UiHelper.AgregarColumna(_gridCombinaciones, nameof(CombinacionRendimiento.Partidos), "Calificados", 70);
        _gridCombinaciones.VirtualMode = false;
        _gridCombinaciones.AccessibleName = "Combinaciones de cancha y camiseta";

        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(8),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        foreach (Control control in new Control[]
                 {
                     _graficoCamisetas, _graficoTemporadas,
                     ConTitulo("Top 5 partidos (doble clic para abrir)", _gridTop),
                     ConTitulo("Cancha + camiseta por rendimiento", _gridCombinaciones)
                 })
        {
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(8);
            tabla.Controls.Add(control);
        }
        return CrearPagina("Rankings", tabla);
    }

    private static Control ConTitulo(string titulo, Control contenido)
    {
        var panel = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(new Label
        {
            Text = titulo,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 10f),
            Margin = new Padding(2, 0, 2, 6),
            Tag = RolTema.Texto
        }, 0, 0);
        contenido.Dock = DockStyle.Fill;
        panel.Controls.Add(contenido, 0, 1);
        return panel;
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

    private async Task CargarAsync()
    {
        _lblEstado.Text = "Cargando...";
        try
        {
            var partidos = await AsyncBackground.EjecutarAsync(() => _servicios.Estadisticas.ObtenerPartidosAsync());
            var resumen = await Task.Run(() => RecordsRankings.Calcular(partidos));
            if (IsDisposed)
            {
                return;
            }

            _resumen = resumen;
            _totalPartidos = partidos.Count;
            Mostrar(resumen);
            _lblEstado.Text = $"{partidos.Count} partido(s) · actualizado {DateTime.Now:HH:mm}";
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudieron cargar los récords.";
            UiHelper.MostrarError(this, ex, "cargar los récords");
        }
    }

    private void Mostrar(ResumenRecords r)
    {
        MostrarPartido(_kpiGoles, r.MasGoles, p => p.Goles.ToString());
        MostrarPartido(_kpiAsistencias, r.MasAsistencias, p => p.Asistencias.ToString());
        MostrarPartido(_kpiContribucion, r.MejorContribucion, p => (p.Goles + p.Asistencias).ToString());
        MostrarPartido(_kpiMejorRendimiento, r.MejorRendimiento, p => $"{p.Rendimiento}/10");
        MostrarPartido(_kpiPeorRendimiento, r.PeorRendimiento, p => $"{p.Rendimiento}/10");

        MostrarCombinacion(_kpiMejorCombinacion, r.MejorCombinacion);
        MostrarCombinacion(_kpiPeorCombinacion, r.PeorCombinacion);
        MostrarTemporada(_kpiMejorTemporada, r.MejorTemporada);
        MostrarTemporada(_kpiPeorTemporada, r.PeorTemporada);
        MostrarRacha(_kpiRachaGoleadora, r.MejorRachaGoleadora);
        MostrarRacha(_kpiRachaSinGoles, r.PeorRachaSinGoles);
        _kpiSinGoles.Mostrar(r.PartidosSinGoles.ToString(), $"de {_totalPartidos} partido(s)");
        _kpiSinAsistencias.Mostrar(r.PartidosSinAsistencias.ToString(), $"de {_totalPartidos} partido(s)");

        _graficoCamisetas.Establecer(
            r.RankingCamisetas.Select(c => $"{c.Camiseta} ({c.Victorias}-{c.Empates}-{c.Derrotas})").ToList(),
            new SerieGrafico("% victorias", r.RankingCamisetas.Select(c => c.PorcentajeVictorias).ToList(), Tema.Exito));
        _graficoTemporadas.Establecer(
            r.Temporadas.Select(t => $"{t.Anio} ({t.Partidos} PJ)").ToList(),
            new SerieGrafico("Rendimiento", r.Temporadas.Select(t => t.Promedio).ToList()));
        _gridTop.DataSource = r.Top5.ToList();
        _gridCombinaciones.DataSource = r.Combinaciones.ToList();
    }

    private static void MostrarPartido(TarjetaKpi tarjeta, PartidoListItem? partido, Func<PartidoListItem, string> valor)
    {
        if (partido is null)
        {
            tarjeta.Mostrar("—", "Sin datos todavía");
            return;
        }

        string rival = string.IsNullOrWhiteSpace(partido.Rival) ? "" : $" · vs {partido.Rival}";
        tarjeta.Mostrar(valor(partido), $"{partido.FechaHora:dd/MM/yyyy} · {partido.Cancha}{rival}");
    }

    private static void MostrarCombinacion(TarjetaKpi tarjeta, CombinacionRendimiento? c)
        => tarjeta.Mostrar(
            c is null ? "—" : $"{c.Promedio:0.00}",
            c is null ? "Sin partidos calificados" : $"{c.Cancha} · {c.Camiseta} · {c.Partidos} PJ");

    private static void MostrarTemporada(TarjetaKpi tarjeta, TemporadaRendimiento? t)
        => tarjeta.Mostrar(
            t is null ? "—" : t.Anio.ToString(),
            t is null ? "Sin partidos calificados" : $"Rendimiento {t.Promedio:0.00} · {t.Partidos} PJ");

    private static void MostrarRacha(TarjetaKpi tarjeta, RachaPartidos racha)
        => tarjeta.Mostrar(
            racha.Partidos.ToString(),
            racha.Inicio is { } inicio && racha.Fin is { } fin
                ? $"partido(s) · {inicio:dd/MM/yyyy} – {fin:dd/MM/yyyy}"
                : "Sin racha todavía");

    private async void AbrirPartido(PartidoListItem? partido)
    {
        if (partido is null)
        {
            return;
        }

        try
        {
            using var editor = new PartidoEditForm(_servicios, partido.Id);
            if (editor.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "abrir el partido");
        }
    }
}