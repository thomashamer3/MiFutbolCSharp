using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Colecciones;
using MiFutbolC.Forms.Finanzas;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Text;

namespace MiFutbolC.Forms.Tiendas;

/// <summary>
/// Tiendas deportivas (tienda.c de MiFutbolC, opción 19): datos, calificación y compras.
/// Cada compra es un registro del historial de equipamiento con su tienda.
/// </summary>
public sealed class TiendasForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly TemaTabControl _pestanas = new() { Dock = DockStyle.Fill };

    private readonly DataGridView _gridTiendas;

    private readonly DataGridView _gridCompras;

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly ComboBox _cboProducto = UiHelper.Combo();

    private readonly CheckBox _chkFavoritas = UiHelper.Check("Solo favoritas");

    private readonly TextBox _txtBuscar = new()
    {
        Width = 150,
        MaxLength = 100,
        PlaceholderText = "Buscar...",
        Font = new Font("Segoe UI", 9f),
        Tag = RolTema.Campo
    };

    private readonly Label _lblEstado = UiHelper.Etiqueta("Cargando...");

    private readonly TarjetaKpi _kpiTiendas = new("Tiendas");

    private readonly TarjetaKpi _kpiFavoritas = new("Favoritas", () => Grafico.PaletaSeries[2]);

    private readonly TarjetaKpi _kpiRating = new("Calificación media", () => Grafico.PaletaSeries[3]);

    private readonly TarjetaKpi _kpiCompras = new("Compras", () => Tema.Exito);

    private readonly TarjetaKpi _kpiGastado = new("Total gastado", () => Tema.Peligro);

    private readonly Grafico _graficoGasto = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "Gasto por tienda", FormatoValor = "#,0", TextoVacio = "Registre compras en una tienda" };

    private readonly Grafico _graficoRating = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "Mejor calificadas", FormatoValor = "0", Maximo = 10, TextoVacio = "Califique una tienda" };

    private readonly Grafico _graficoTipos = new() { Tipo = TipoGrafico.Dona, Titulo = "Tiendas por tipo", FormatoValor = "0" };

    private readonly TextBox _txtResumen = Paginas.TextoLectura();

    private List<Tienda> _tiendas = [];

    private List<Equipamiento> _compras = [];

    public TiendasForm(AppServices servicios)
    {
        _servicios = servicios;
        Text = "Tiendas";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(1140, 720);
        ClientSize = new Size(1180, 760);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        _gridTiendas = Grillas.Crear(EditarAsync, EliminarAsync);
        _gridCompras = Grillas.Crear(EditarCompraAsync, EliminarCompraAsync);
        _pestanas.TabPages.Add(CrearPaginaTiendas());
        _pestanas.TabPages.Add(Paginas.Pagina("Resumen", Paginas.Tablero(
            [_kpiTiendas, _kpiFavoritas, _kpiRating, _kpiCompras, _kpiGastado],
            _graficoGasto, _graficoRating, _graficoTipos, _txtResumen)));

        _lblEstado.Tag = RolTema.TextoSecundario;
        _lblEstado.Margin = new Padding(12, 6, 12, 6);
        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Tiendas deportivas y compras", 62, 34, 14f), SizeType.AutoSize, 0),
            (_pestanas, SizeType.Percent, 100),
            (_lblEstado, SizeType.AutoSize, 0)));

        KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = e.SuppressKeyPress = true;
                Close();
            }
            else if (e.KeyCode == Keys.F5)
            {
                await CargarAsync();
            }
            else if (e.Control && e.KeyCode == Keys.N)
            {
                e.Handled = true;
                await AbrirAsync(null);
            }
        };
        _gridTiendas.SelectionChanged += (_, _) => MostrarCompras();
        Shown += async (_, _) => await CargarAsync();
    }

    private Tienda? Seleccionada => Grillas.Seleccionado<Tienda>(_gridTiendas);

    private TabPage CrearPaginaTiendas()
    {
        UiHelper.AgregarColumna(_gridTiendas, nameof(Tienda.FavoritoTexto), "Fav.", 35);
        UiHelper.AgregarColumna(_gridTiendas, nameof(Tienda.Nombre), "Tienda", 140);
        UiHelper.AgregarColumna(_gridTiendas, nameof(Tienda.TipoTexto), "Tipo", 85);
        UiHelper.AgregarColumna(_gridTiendas, nameof(Tienda.RatingTexto), "Nota", 45);
        UiHelper.AgregarColumna(_gridTiendas, nameof(Tienda.RangoTexto), "Precios", 85);
        UiHelper.AgregarColumna(_gridTiendas, nameof(Tienda.ProductosTexto), "Productos", 170);
        UiHelper.AgregarColumna(_gridTiendas, nameof(Tienda.EnvioTexto), "Envío", 45);
        UiHelper.AgregarColumna(_gridTiendas, nameof(Tienda.Contacto), "Contacto", 110);
        UiHelper.AgregarColumna(_gridTiendas, nameof(Tienda.Compras), "Compras", 60);
        Grillas.ColumnaDinero(_gridTiendas, nameof(Tienda.GastadoPesos), "Gastado", 85);
        ColeccionesForm.ColumnasEquipamiento(_gridCompras);

        var tipos = EnumHelper.Opciones<TipoTienda>().Where(o => o.Valor != TipoTienda.Ambas)
            .Select(o => new FiltroOpcion<TipoTienda>(o.Valor, o.Texto));
        UiHelper.CargarOpciones(_cboTipo, tipos.Prepend(new(null, "Todos")));
        var productos = EnumHelper.OpcionesSinCero<ProductosTienda>().Select(o => new FiltroOpcion<ProductosTienda>(o.Valor, o.Texto));
        UiHelper.CargarOpciones(_cboProducto, productos.Prepend(new(null, "Todos")));
        _cboTipo.Width = 100;
        _cboProducto.Width = 130;
        _cboTipo.SelectedIndexChanged += (_, _) => MostrarTiendas();
        _cboProducto.SelectedIndexChanged += (_, _) => MostrarTiendas();
        _chkFavoritas.CheckedChanged += (_, _) => MostrarTiendas();
        _txtBuscar.TextChanged += (_, _) => MostrarTiendas();

        return Paginas.Pagina("Tiendas", Paginas.Columna(
            (Paginas.Barra(
                Grillas.Boton("Nueva", () => AbrirAsync(null), primario: true),
                Grillas.Boton("Editar", EditarAsync),
                Grillas.Boton("Eliminar", EliminarAsync),
                Grillas.Boton("Favorita", CambiarFavoritaAsync),
                Grillas.Boton("Abrir sitio web", AbrirSitioAsync),
                Grillas.Boton("Registrar compra", RegistrarCompraAsync),
                Grillas.Boton("Exportar CSV", ExportarAsync),
                UiHelper.CampoFiltro("Tipo:", _cboTipo),
                UiHelper.CampoFiltro("Producto:", _cboProducto),
                UiHelper.CampoFiltro("Buscar:", _txtBuscar),
                _chkFavoritas), SizeType.AutoSize, 0),
            (_gridTiendas, SizeType.Percent, 60),
            (UiHelper.Separador("Compras en la tienda seleccionada"), SizeType.AutoSize, 0),
            (_gridCompras, SizeType.Percent, 40)));
    }

    private async Task CargarAsync()
    {
        _lblEstado.Text = "Cargando...";
        try
        {
            (_tiendas, _compras) = await AsyncBackground.EjecutarAsync(async () =>
                (await _servicios.Tiendas.ObtenerTodasAsync(), await _servicios.Colecciones.ObtenerEquipamientoAsync()));
            if (IsDisposed)
            {
                return;
            }

            MostrarTiendas();
            MostrarResumen();
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudieron cargar las tiendas.";
            UiHelper.MostrarError(this, ex, "cargar las tiendas");
        }
    }

    private void MostrarTiendas()
    {
        var filas = TiendaService.Filtrar(_tiendas,
            (_cboTipo.SelectedItem as FiltroOpcion<TipoTienda>)?.Valor,
            (_cboProducto.SelectedItem as FiltroOpcion<ProductosTienda>)?.Valor,
            _chkFavoritas.Checked,
            _txtBuscar.Text);
        Grillas.Mostrar(_gridTiendas, filas, t => t.Id);
        MostrarCompras();
        _lblEstado.Text = $"{filas.Count} tienda(s) · {filas.Sum(t => t.Compras)} compra(s) · {FinanzasForm.Dinero(filas.Sum(t => t.Gastado))}";
    }

    private void MostrarCompras()
    {
        long? id = Seleccionada?.Id;
        Grillas.Mostrar(_gridCompras, id is null ? [] : _compras.Where(c => c.TiendaId == id), c => c.Id);
    }

    private void MostrarResumen()
    {
        ResumenTiendas r = TiendaService.Resumir(_tiendas);
        _kpiTiendas.Mostrar($"{r.Cantidad}", r.Cantidad == 0 ? "sin tiendas" : "registradas");
        _kpiFavoritas.Mostrar($"{r.Favoritas}", $"de {r.Cantidad}");
        _kpiRating.Mostrar(r.RatingPromedio?.ToString("0.0") ?? "—", $"{r.Calificadas} calificada(s)");
        _kpiCompras.Mostrar($"{r.Compras}", $"{_compras.Count - r.Compras} sin tienda");
        _kpiGastado.Mostrar(FinanzasForm.Abreviado(r.Gastado), FinanzasForm.Dinero(r.Gastado));

        var conGasto = _tiendas.Where(t => t.Gastado > 0).OrderByDescending(t => t.Gastado).Take(8).ToList();
        _graficoGasto.Establecer(conGasto.Select(t => t.Nombre).ToList(),
            new SerieGrafico("Gasto", conGasto.Select(t => t.Gastado / 100.0).ToList()));
        var calificadas = _tiendas.Where(t => t.Rating > 0).OrderByDescending(t => t.Rating).Take(8).ToList();
        _graficoRating.Establecer(calificadas.Select(t => t.Nombre).ToList(),
            new SerieGrafico("Calificación", calificadas.Select(t => (double)t.Rating).ToList()));
        _graficoTipos.Establecer(r.PorTipo.Select(t => t.Nombre).ToList(),
            new SerieGrafico("Tiendas", r.PorTipo.Select(t => (double)t.Cantidad).ToList()));

        var sb = new StringBuilder();
        sb.AppendLine("DÓNDE COMPRA MÁS");
        sb.AppendLine(r.MayorGasto is { } t
            ? $"  {t.Nombre}: {FinanzasForm.Dinero(t.Gastado)} en {t.Compras} compra(s)"
            : "  (sin compras registradas)");
        sb.AppendLine();
        sb.AppendLine("TIENDAS POR PRODUCTO");
        foreach ((string nombre, int cantidad) in r.PorProducto)
        {
            sb.AppendLine($"  {nombre}: {cantidad}");
        }
        _txtResumen.Text = sb.ToString();
    }

    private Task EditarAsync() => Seleccionada is { } t ? AbrirAsync(t) : Task.CompletedTask;

    private async Task AbrirAsync(Tienda? tienda)
    {
        using var editor = new TiendaEditForm(_servicios, tienda);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private Task EliminarAsync()
        => Seleccionada is { } t
           && UiHelper.Confirmar(this, $"¿Desea eliminar la tienda \"{t.Nombre}\"? Sus compras quedan en el historial, sin tienda.")
            ? EjecutarAsync(() => _servicios.Tiendas.EliminarAsync(t.Id), "eliminar la tienda")
            : Task.CompletedTask;

    private Task CambiarFavoritaAsync()
    {
        if (Seleccionada is not { } t)
        {
            return Task.CompletedTask;
        }

        t.Favorito = !t.Favorito;
        return EjecutarAsync(() => _servicios.Tiendas.GuardarAsync(t), "cambiar la favorita");
    }

    private Task AbrirSitioAsync()
    {
        try
        {
            if (Seleccionada is { Url.Length: > 0 } t)
            {
                ReferenciaExterna.Abrir(ReferenciaExterna.ValidarWeb(t.Url));
            }
            else
            {
                UiHelper.Informar(this, "La tienda seleccionada no tiene sitio web.");
            }
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "abrir el sitio web");
        }
        return Task.CompletedTask;
    }

    private Task RegistrarCompraAsync()
    {
        if (Seleccionada is { } t)
        {
            return AbrirCompraAsync(new Equipamiento { TiendaId = t.Id });
        }

        UiHelper.Informar(this, "Seleccione o cree una tienda para registrar la compra.");
        return Task.CompletedTask;
    }

    private Task EditarCompraAsync()
        => Grillas.Seleccionado<Equipamiento>(_gridCompras) is { } c ? AbrirCompraAsync(c) : Task.CompletedTask;

    private async Task AbrirCompraAsync(Equipamiento compra)
    {
        using var editor = new EquipamientoEditForm(_servicios, _tiendas, compra);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private Task EliminarCompraAsync()
        => Grillas.Seleccionado<Equipamiento>(_gridCompras) is { } c
           && UiHelper.Confirmar(this, $"¿Desea eliminar la compra \"{c.Nombre}\"? También sale del historial de equipamiento.")
            ? EjecutarAsync(() => _servicios.Colecciones.EliminarEquipamientoAsync(c.Id), "eliminar la compra")
            : Task.CompletedTask;

    private async Task EjecutarAsync(Func<Task> accion, string contexto)
    {
        try
        {
            await AsyncBackground.EjecutarAsync(accion);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, contexto);
        }
    }

    private async Task ExportarAsync()
    {
        try
        {
            if (_gridTiendas.Rows.Count == 0)
            {
                UiHelper.Informar(this, "No hay tiendas para exportar.");
                return;
            }

            await CsvExporter.ExportarDataGridViewAsync(_gridTiendas, "tiendas", this);
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "exportar las tiendas");
        }
    }
}