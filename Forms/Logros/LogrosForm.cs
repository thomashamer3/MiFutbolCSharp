using MiFutbolC.Domain.Logros;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using CalculoLogros = MiFutbolC.Domain.Logros.Logros;

namespace MiFutbolC.Forms.Logros;

/// <summary>
/// Logros (opción 9 de MiFutbolC): cuadrícula de insignias con su progreso.
/// Los partidos se leen una vez fuera del hilo de UI; filtrar recalcula en memoria.
/// </summary>
public sealed class LogrosForm : ThemedForm
{
    private const string Todas = "Todas";

    private const int AnchoMinimoInsignia = 250;

    private readonly AppServices _servicios;

    private readonly ComboBox _cboEstado = UiHelper.Combo();

    private readonly ComboBox _cboCamiseta = UiHelper.Combo();

    private readonly TextBox _txtBuscar = new()
    {
        Width = 220,
        MaxLength = 100,
        PlaceholderText = "Buscar logro...",
        Font = new Font("Segoe UI", 9f),
        Tag = RolTema.Campo
    };

    private readonly Label _lblEstado = UiHelper.Etiqueta("Cargando...");

    private readonly TarjetaKpi _kpiCompletados = new("Completados", () => Tema.Exito);

    private readonly TarjetaKpi _kpiEnProgreso = new("En progreso", () => Tema.Acento);

    private readonly TarjetaKpi _kpiNoIniciados = new("No iniciados", () => Tema.TextoSecundario);

    private readonly TarjetaKpi _kpiTotal = new("Avance total", () => Grafico.PaletaSeries[3]);

    private readonly FlowLayoutPanel _panelInsignias = new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        Padding = new Padding(8),
        BackColor = Tema.Fondo,
        Tag = RolTema.Fondo
    };

    private readonly ToolTip _tooltip = new() { InitialDelay = 300, AutoPopDelay = 12000 };

    private readonly List<InsigniaLogro> _insignias = [];

    private List<PartidoListItem> _partidos = [];

    private bool _cargando;

    public LogrosForm(AppServices servicios)
    {
        _servicios = servicios;
        Text = "Logros";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(760, 520);
        ClientSize = new Size(1120, 760);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        _cboEstado.Width = 140;
        UiHelper.CargarOpciones(_cboEstado, new[] { "Todos", "Completados", "En progreso", "No completados" });
        _cboEstado.SelectedIndexChanged += (_, _) => Filtrar();
        _cboCamiseta.Width = 180;
        _cboCamiseta.SelectedIndexChanged += (_, _) =>
        {
            if (!_cargando)
            {
                Recalcular();
            }
        };
        _txtBuscar.TextChanged += (_, _) => Filtrar();

        var barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(12, 6, 12, 6),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        barra.Controls.Add(UiHelper.CampoFiltro("Estado:", _cboEstado));
        barra.Controls.Add(UiHelper.CampoFiltro("Camiseta:", _cboCamiseta));
        barra.Controls.Add(UiHelper.CampoFiltro("Buscar:", _txtBuscar));
        _lblEstado.Margin = new Padding(12, 10, 3, 3);
        _lblEstado.Tag = RolTema.TextoSecundario;
        barra.Controls.Add(_lblEstado);

        var tarjetas = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(8, 8, 8, 0),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        tarjetas.Controls.AddRange([_kpiCompletados, _kpiEnProgreso, _kpiNoIniciados, _kpiTotal]);
        foreach (Control tarjeta in tarjetas.Controls)
        {
            tarjeta.Width = 165;
        }

        _insignias.AddRange(CatalogoLogros.Todos.Select(_ => new InsigniaLogro()));
        _panelInsignias.Controls.AddRange([.. _insignias]);
        _panelInsignias.Resize += (_, _) => AjustarAnchos();

        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.Controls.Add(AppBrand.CrearEncabezado("Logros: su progreso como jugador", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(barra, 0, 1);
        raiz.Controls.Add(tarjetas, 0, 2);
        raiz.Controls.Add(_panelInsignias, 0, 3);
        Controls.Add(raiz);

        KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.F5)
            {
                await CargarAsync();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                // Esc primero limpia la búsqueda, como en los listados.
                e.Handled = e.SuppressKeyPress = true;
                if (_txtBuscar.Focused && _txtBuscar.TextLength > 0)
                {
                    _txtBuscar.Clear();
                }
                else
                {
                    Close();
                }
            }
        };
        Shown += async (_, _) => await CargarAsync();
    }

    private async Task CargarAsync()
    {
        _lblEstado.Text = "Cargando...";
        try
        {
            _partidos = await AsyncBackground.EjecutarAsync(() => _servicios.Estadisticas.ObtenerPartidosAsync());
            if (IsDisposed)
            {
                return;
            }

            long? seleccion = (_cboCamiseta.SelectedItem as OpcionDestino)?.Id;
            var camisetas = _partidos
                .GroupBy(p => p.CamisetaId)
                .Select(g => new OpcionDestino { Id = g.Key, Nombre = g.First().Camiseta })
                .OrderBy(o => o.Nombre, StringComparer.CurrentCultureIgnoreCase)
                .Prepend(new OpcionDestino { Id = 0, Nombre = Todas })
                .ToList();
            _cargando = true;
            try
            {
                UiHelper.CargarOpciones(_cboCamiseta, camisetas, seleccionarPrimero: false);
                _cboCamiseta.SelectedIndex = Math.Max(0, camisetas.FindIndex(o => o.Id == seleccion));
            }
            finally
            {
                _cargando = false;
            }
            Recalcular();
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudieron cargar los logros.";
            UiHelper.MostrarError(this, ex, "cargar los logros");
        }
    }

    private void Recalcular()
    {
        long? camiseta = _cboCamiseta.SelectedItem is OpcionDestino { Id: > 0 } opcion ? opcion.Id : null;
        var logros = CalculoLogros.Calcular(_partidos, camiseta);

        for (int i = 0; i < logros.Count; i++)
        {
            LogroCalculado logro = logros[i];
            _insignias[i].Logro = logro;
            _tooltip.SetToolTip(_insignias[i],
                $"{logro.Definicion.Nombre} ({logro.Definicion.Grupo})\n{logro.Definicion.Descripcion}\n" +
                $"Progreso: {logro.ProgresoTexto} · {InsigniaLogro.EstadoTexto(logro.Estado)}");
        }

        int completados = logros.Count(l => l.Estado == EstadoLogro.Completado);
        int enProgreso = logros.Count(l => l.Estado == EstadoLogro.EnProgreso);
        int noIniciados = logros.Count - completados - enProgreso;
        double avance = logros.Count == 0 ? 0 : 100.0 * completados / logros.Count;
        _kpiCompletados.Mostrar(completados.ToString(), $"de {logros.Count} logros");
        _kpiEnProgreso.Mostrar(enProgreso.ToString(), "con algún avance");
        _kpiNoIniciados.Mostrar(noIniciados.ToString(), "todavía sin avance");
        _kpiTotal.Mostrar($"{avance:0}%", "logros completados");
        Filtrar();
    }

    /// <summary>Reparte el ancho disponible entre columnas de insignias iguales.</summary>
    private void AjustarAnchos()
    {
        // Se descuenta siempre la barra de desplazamiento para no oscilar cuando aparece o desaparece.
        int disponible = _panelInsignias.Width - _panelInsignias.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 2;
        int margen = _insignias.Count == 0 ? 0 : _insignias[0].Margin.Horizontal;
        int columnas = Math.Max(1, disponible / (LogicalToDeviceUnits(AnchoMinimoInsignia) + margen));
        int ancho = Math.Max(LogicalToDeviceUnits(200), disponible / columnas - margen);
        if (_insignias.Count == 0 || _insignias[0].Width == ancho)
        {
            return;
        }

        _panelInsignias.SuspendLayout();
        foreach (var insignia in _insignias)
        {
            insignia.Width = ancho;
        }
        _panelInsignias.ResumeLayout(true);
    }

    private void Filtrar()
    {
        string buscar = _txtBuscar.Text.Trim();
        int visibles = 0;
        _panelInsignias.SuspendLayout();
        foreach (var insignia in _insignias)
        {
            if (insignia.Logro is not { } logro)
            {
                insignia.Visible = false;
                continue;
            }

            bool estadoOk = _cboEstado.SelectedIndex switch
            {
                1 => logro.Estado == EstadoLogro.Completado,
                2 => logro.Estado == EstadoLogro.EnProgreso,
                3 => logro.Estado != EstadoLogro.Completado,
                _ => true
            };
            bool textoOk = buscar.Length == 0
                || logro.Definicion.Nombre.Contains(buscar, StringComparison.CurrentCultureIgnoreCase)
                || logro.Definicion.Descripcion.Contains(buscar, StringComparison.CurrentCultureIgnoreCase)
                || logro.Definicion.Grupo.Contains(buscar, StringComparison.CurrentCultureIgnoreCase);
            insignia.Visible = estadoOk && textoOk;
            visibles += insignia.Visible ? 1 : 0;
        }
        _panelInsignias.ResumeLayout(true);

        string camiseta = _cboCamiseta.SelectedItem is OpcionDestino { Id: > 0 } opcion ? $" con {opcion.Nombre}" : "";
        int partidos = _cboCamiseta.SelectedItem is OpcionDestino { Id: > 0 } o
            ? _partidos.Count(p => p.CamisetaId == o.Id)
            : _partidos.Count;
        _lblEstado.Text = $"{visibles} logro(s) visibles · {partidos} partido(s){camiseta}";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tooltip.Dispose();
        }

        base.Dispose(disposing);
    }
}