using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;

namespace MiFutbolC.Forms.Shared;

public abstract class ListFormBase : ThemedForm
{
    private readonly System.Windows.Forms.Timer _temporizadorBusqueda;

    private readonly Panel _contenedorFiltros;

    private bool _inicializado;

    private bool _cargando;

    private bool _recargaPendiente;

    private bool _ajustandoFiltros;

    private IReadOnlyList<IListItem> _items = [];

    private readonly Dictionary<string, PropertyInfo?> _propiedades = [];

    private Type? _tipoLista;

    private readonly Dictionary<string, Image?> _miniaturas = new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> _miniaturasPendientes = new(StringComparer.OrdinalIgnoreCase);

    protected ListFormBase(AppServices servicios, string titulo)
    {
        Servicios = servicios;
        Text = titulo;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(860, 520);
        ClientSize = new Size(1080, 680);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        var encabezado = AppBrand.CrearEncabezado(titulo, 62, 34, 14f);

        Toolbar = new ToolStrip
        {
            Dock = DockStyle.Fill,
            GripStyle = ToolStripGripStyle.Hidden,
            RenderMode = ToolStripRenderMode.Professional,
            Padding = new Padding(8, 4, 8, 4),
            BackColor = Tema.Superficie,
            ForeColor = Tema.Texto,
            ImageScalingSize = new Size(16, 16),
            Tag = RolTema.Superficie
        };

        var btnActualizar = new ToolStripButton("Actualizar")
        {
            DisplayStyle = ToolStripItemDisplayStyle.Text
        };
        btnActualizar.Click += async (_, _) => await RecargarAsync();
        Toolbar.Items.Add(btnActualizar);

        TxtBuscar = new TextBox
        {
            Width = 260,
            MaxLength = 100,
            PlaceholderText = "Buscar...",
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(3, 4, 12, 4),
            Tag = RolTema.Campo
        };

        PanelFiltros = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = false,
            Height = 40,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(8, 4, 8, 4),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Buscar:", TxtBuscar));

        Grid = UiHelper.CrearGrid();
        Grid.CellValueNeeded += Grid_CellValueNeeded;
        LblEstado = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Text = "Cargando...",
            Padding = new Padding(10, 6, 10, 6),
            ForeColor = Tema.TextoSecundario,
            BackColor = Tema.Superficie,
            Font = new Font("Segoe UI", 9f),
            Tag = RolTema.TextoSecundario
        };

        _contenedorFiltros = new Panel
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Height = 40,
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        _contenedorFiltros.Controls.Add(PanelFiltros);

        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(encabezado, 0, 0);
        raiz.Controls.Add(Toolbar, 0, 1);
        raiz.Controls.Add(_contenedorFiltros, 0, 2);
        raiz.Controls.Add(Grid, 0, 3);
        raiz.Controls.Add(LblEstado, 0, 4);
        Controls.Add(raiz);

        _temporizadorBusqueda = new System.Windows.Forms.Timer { Interval = 300 };
        _temporizadorBusqueda.Tick += async (_, _) =>
        {
            _temporizadorBusqueda.Stop();
            await RecargarAsync();
        };

        TxtBuscar.TextChanged += (_, _) =>
        {
            _temporizadorBusqueda.Stop();
            _temporizadorBusqueda.Start();
        };

        Grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0 && IdSeleccionado is long id)
            {
                await EditarAsync(id);
            }
        };

        Grid.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Delete && IdSeleccionado is long id)
            {
                e.Handled = true;
                await EliminarAsync(id);
            }
        };

        KeyDown += async (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.N)
            {
                e.Handled = true;
                await CrearAsync();
            }
            else if (e.KeyCode == Keys.Escape && !e.Control)
            {
                // Esc primero limpia la búsqueda; con la búsqueda vacía vuelve al menú, como en MiFutbolC.
                e.Handled = e.SuppressKeyPress = true;
                if (TxtBuscar.Focused && TxtBuscar.TextLength > 0)
                {
                    TxtBuscar.Clear();
                }
                else
                {
                    Close();
                }
            }
        };

        Resize += (_, _) =>
        {
            if (IsHandleCreated)
            {
                AjustarAlturaFiltros();
            }
        };
    }

    protected void AjustarAlturaFiltros()
    {
        if (_ajustandoFiltros || !IsHandleCreated)
        {
            return;
        }

        _ajustandoFiltros = true;
        try
        {
            int ancho = ClientSize.Width - 2;
            if (ancho < 200)
            {
                return;
            }

            if (PanelFiltros.Width != ancho)
            {
                PanelFiltros.Width = ancho;
            }

            PanelFiltros.PerformLayout();
            int inferior = 0;
            foreach (Control control in PanelFiltros.Controls)
            {
                if (control.Visible)
                {
                    inferior = Math.Max(inferior, control.Bottom + control.Margin.Bottom);
                }
            }

            int alto = Math.Max(40, inferior + PanelFiltros.Padding.Bottom);
            if (PanelFiltros.Height != alto)
            {
                PanelFiltros.Height = alto;
            }
            if (_contenedorFiltros.Height != alto)
            {
                _contenedorFiltros.Height = alto;
            }
        }
        finally
        {
            _ajustandoFiltros = false;
        }
    }

    protected AppServices Servicios { get; }
    protected DataGridView Grid { get; }
    protected ToolStrip Toolbar { get; }
    protected TextBox TxtBuscar { get; }
    protected FlowLayoutPanel PanelFiltros { get; }
    protected Label LblEstado { get; }

    protected string? MensajeEstado { get; set; }

    protected static Task<T> EnSegundoPlano<T>(Func<Task<T>> trabajo)
        => AsyncBackground.EjecutarAsync(trabajo);

    protected long? IdSeleccionado
    {
        get
        {
            int indice = Grid.CurrentRow?.Index ?? -1;
            return indice >= 0 && indice < _items.Count ? _items[indice].Id : null;
        }
    }

    protected void MostrarLista<T>(IReadOnlyList<T> items) where T : class, IListItem
    {
        if (_tipoLista != typeof(T))
        {
            _tipoLista = typeof(T);
            _propiedades.Clear();
        }

        Grid.CurrentCell = null;
        _items = items;
        Grid.RowCount = items.Count;
        if (items.Count > 0 && Grid.Columns.Count > 0)
        {
            Grid.CurrentCell = Grid.Rows[0].Cells[0];
        }
        Grid.Invalidate();
    }

    private void Grid_CellValueNeeded(object? sender, DataGridViewCellValueEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _items.Count
            || e.ColumnIndex < 0 || e.ColumnIndex >= Grid.Columns.Count)
        {
            return;
        }

        string nombre = Grid.Columns[e.ColumnIndex].DataPropertyName;
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return;
        }

        PropertyInfo? propiedad = ObtenerPropiedad(nombre);
        object? valor = propiedad?.GetValue(_items[e.RowIndex]);
        if (Grid.Columns[e.ColumnIndex] is DataGridViewImageColumn)
        {
            e.Value = ObtenerMiniatura(valor as string ?? "");
            return;
        }

        string? formato = Grid.Columns[e.ColumnIndex].DefaultCellStyle.Format;
        e.Value = valor is IFormattable formateable && !string.IsNullOrWhiteSpace(formato)
            ? formateable.ToString(formato, CultureInfo.CurrentCulture)
            : valor ?? "";
    }

    private Image? ObtenerMiniatura(string ruta)
    {
        if (string.IsNullOrWhiteSpace(ruta))
        {
            return null;
        }

        if (_miniaturas.TryGetValue(ruta, out Image? miniatura))
        {
            return miniatura;
        }

        if (_miniaturasPendientes.Add(ruta))
        {
            CargarMiniaturaAsync(ruta);
        }
        return null;
    }

    // Decoding runs off the UI thread so large photos do not freeze scrolling; the grid repaints when ready.
    private async void CargarMiniaturaAsync(string ruta)
    {
        string cache = Servicios.Paths.MiniaturasPath;
        Image? miniatura = await Task.Run(() => Miniatura.Obtener(ruta, UiHelper.LadoMiniatura, cache));
        if (IsDisposed || Disposing)
        {
            miniatura?.Dispose();
            return;
        }

        _miniaturasPendientes.Remove(ruta);
        _miniaturas[ruta] = miniatura;
        Grid.Invalidate();
    }

    private PropertyInfo? ObtenerPropiedad(string nombre)
    {
        if (_tipoLista is null)
        {
            return null;
        }

        if (_propiedades.TryGetValue(nombre, out PropertyInfo? propiedad))
        {
            return propiedad;
        }

        propiedad = _tipoLista.GetProperty(nombre, BindingFlags.Public | BindingFlags.Instance);
        _propiedades[nombre] = propiedad;
        return propiedad;
    }

    protected ToolStripButton AgregarBoton(string texto, EventHandler onClick)
    {
        var boton = new ToolStripButton(texto)
        {
            DisplayStyle = ToolStripItemDisplayStyle.Text
        };
        boton.Click += onClick;
        Toolbar.Items.Add(boton);
        return boton;
    }

    protected void AgregarSeparador() => Toolbar.Items.Add(new ToolStripSeparator());

    protected virtual void CrearColumnas()
    {
    }

    protected virtual void CrearFiltros()
    {
    }

    protected abstract Task CargarAsync();

    protected abstract Task CrearAsync();

    protected abstract Task EditarAsync(long id);

    protected abstract Task EliminarAsync(long id);

    protected void ProgramarRecarga()
    {
        _temporizadorBusqueda.Stop();
        _temporizadorBusqueda.Start();
    }

    protected async Task RecargarAsync()
    {
        if (_cargando)
        {
            _recargaPendiente = true;
            return;
        }

        _cargando = true;
        long? seleccion = IdSeleccionado;
        var cronometro = Stopwatch.StartNew();
        UseWaitCursor = true;
        try
        {
            do
            {
                _recargaPendiente = false;
                MensajeEstado = null;
                await CargarAsync();
                if (IsDisposed)
                {
                    return;
                }

                string? mensaje = MensajeEstado;
                LblEstado.Text = mensaje ?? $"{Grid.Rows.Count} registro(s)";
                if (seleccion.HasValue)
                {
                    SeleccionarPorId(seleccion.Value);
                }
            }
            while (_recargaPendiente);

            if (cronometro.ElapsedMilliseconds >= 500)
            {
                Log.Info($"Lista {GetType().Name}: {Grid.Rows.Count} filas en {cronometro.ElapsedMilliseconds} ms.");
            }
        }
        catch (Exception ex)
        {
            LblEstado.Text = "No se pudo cargar la lista.";
            UiHelper.MostrarError(this, ex, "cargar la lista");
        }
        finally
        {
            _cargando = false;
            if (!IsDisposed)
            {
                UseWaitCursor = false;
            }
        }
    }

    private void SeleccionarPorId(long id)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (_items[i].Id != id)
            {
                continue;
            }

            DataGridViewRow fila = Grid.Rows[i];
            fila.Selected = true;
            if (fila.Cells.Count > 0)
            {
                Grid.CurrentCell = fila.Cells[0];
            }
            return;
        }
    }

    protected async Task ExportarAsync(string nombre)
    {
        try
        {
            if (Grid.Rows.Count == 0)
            {
                UiHelper.Informar(this, "No hay registros para exportar.");
                return;
            }

            UseWaitCursor = true;
            await CsvExporter.ExportarDataGridViewAsync(Grid, nombre, this);
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "exportar la lista");
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            if (!_inicializado)
            {
                _inicializado = true;
                CrearColumnas();
                CrearFiltros();
                AjustarAlturaFiltros();
                Tema.Aplicar(this);
            }

            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "inicializar la lista");
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _temporizadorBusqueda.Dispose();
            foreach (Image? miniatura in _miniaturas.Values)
            {
                miniatura?.Dispose();
            }
            _miniaturas.Clear();
        }
        base.Dispose(disposing);
    }
}