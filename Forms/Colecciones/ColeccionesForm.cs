using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Finanzas;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Text;

namespace MiFutbolC.Forms.Colecciones;

/// <summary>
/// Colecciones (colecciones.c y equipamiento_historial.c de MiFutbolC, opción 17):
/// inventario con valor y estado, colecciones de ítems e historial de equipamiento.
/// </summary>
public sealed class ColeccionesForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly TemaTabControl _pestanas = new() { Dock = DockStyle.Fill };

    private readonly DataGridView _gridItems;

    private readonly DataGridView _gridColecciones;

    private readonly DataGridView _gridMiembros;

    private readonly DataGridView _gridEquipamiento;

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly ComboBox _cboEstado = UiHelper.Combo();

    private readonly ComboBox _cboColeccion = UiHelper.Combo();

    private readonly TextBox _txtBuscar = new()
    {
        Width = 150,
        MaxLength = 100,
        PlaceholderText = "Buscar...",
        Font = new Font("Segoe UI", 9f),
        Tag = RolTema.Campo
    };

    private readonly Label _lblEstado = UiHelper.Etiqueta("Cargando...");

    private readonly TarjetaKpi _kpiItems = new("Ítems en inventario");

    private readonly TarjetaKpi _kpiValor = new("Valor estimado", () => Tema.Exito);

    private readonly TarjetaKpi _kpiColecciones = new("Colecciones", () => Grafico.PaletaSeries[4]);

    private readonly TarjetaKpi _kpiEquipamiento = new("Equipamiento activo", () => Grafico.PaletaSeries[2]);

    private readonly TarjetaKpi _kpiGastado = new("Gastado en equipo", () => Tema.Peligro);

    private readonly TarjetaKpi _kpiRating = new("Calificación media", () => Grafico.PaletaSeries[3]);

    private readonly Grafico _graficoTipos = new() { Tipo = TipoGrafico.Dona, Titulo = "Valor del inventario por tipo", FormatoValor = "#,0" };

    private readonly Grafico _graficoColecciones = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "Valor por colección", FormatoValor = "#,0" };

    private readonly Grafico _graficoEquipamiento = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "Gasto en equipamiento por tipo", FormatoValor = "#,0" };

    private readonly TextBox _txtResumen = Paginas.TextoLectura();

    private DatosColecciones _datos = new([], [], []);

    public ColeccionesForm(AppServices servicios)
    {
        _servicios = servicios;
        Text = "Colecciones";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(1140, 720);
        ClientSize = new Size(1180, 760);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        _gridItems = Grillas.Crear(EditarItemAsync, EliminarItemAsync);
        _gridColecciones = Grillas.Crear(EditarColeccionAsync, EliminarColeccionAsync);
        _gridMiembros = Grillas.Crear(EditarColeccionAsync, () => Task.CompletedTask);
        _gridEquipamiento = Grillas.Crear(EditarEquipamientoAsync, EliminarEquipamientoAsync);

        _pestanas.TabPages.Add(CrearPaginaInventario());
        _pestanas.TabPages.Add(CrearPaginaColecciones());
        _pestanas.TabPages.Add(CrearPaginaEquipamiento());
        _pestanas.TabPages.Add(Paginas.Pagina("Resumen", Paginas.Tablero(
            [_kpiItems, _kpiValor, _kpiColecciones, _kpiEquipamiento, _kpiGastado, _kpiRating],
            _graficoTipos, _graficoColecciones, _graficoEquipamiento, _txtResumen)));

        _lblEstado.Tag = RolTema.TextoSecundario;
        _lblEstado.Margin = new Padding(12, 6, 12, 6);
        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Colecciones, inventario y equipamiento", 62, 34, 14f), SizeType.AutoSize, 0),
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
                await (_pestanas.SelectedIndex switch
                {
                    1 => AbrirColeccionAsync(null),
                    2 => AbrirEquipamientoAsync(null),
                    _ => AbrirItemAsync(null)
                });
            }
        };
        _pestanas.SelectedIndexChanged += (_, _) => MostrarEstado();
        _gridColecciones.SelectionChanged += (_, _) => MostrarMiembros();
        Shown += async (_, _) => await CargarAsync();
    }

    private TabPage CrearPaginaInventario()
    {
        ColumnasItem(_gridItems);
        UiHelper.AgregarColumna(_gridItems, nameof(InventarioItem.ColeccionesTexto), "Colecciones", 180);

        var tipos = EnumHelper.Opciones<TipoInventario>().Select(o => new FiltroOpcion<TipoInventario>(o.Valor, o.Texto));
        UiHelper.CargarOpciones(_cboTipo, tipos.Prepend(new(null, "Todos")));
        var estados = EnumHelper.Opciones<EstadoInventario>().Select(o => new FiltroOpcion<EstadoInventario>(o.Valor, o.Texto));
        UiHelper.CargarOpciones(_cboEstado, estados.Prepend(new(null, "Todos")));
        UiHelper.CargarOpciones(_cboColeccion, [new OpcionEntidad(null, "Todas")]);
        _cboTipo.Width = 110;
        _cboEstado.Width = 90;
        _cboColeccion.Width = 170;
        foreach (ComboBox combo in new[] { _cboTipo, _cboEstado, _cboColeccion })
        {
            combo.SelectedIndexChanged += (_, _) => MostrarItems();
        }
        _txtBuscar.TextChanged += (_, _) => MostrarItems();

        return Paginas.Pagina("Inventario", Paginas.Columna(
            (Paginas.Barra(
                Grillas.Boton("Nuevo", () => AbrirItemAsync(null), primario: true),
                Grillas.Boton("Editar", EditarItemAsync),
                Grillas.Boton("Eliminar", EliminarItemAsync),
                Grillas.Boton("Traer camisetas", SincronizarAsync),
                Grillas.Boton("Exportar CSV", () => ExportarAsync(_gridItems, "inventario")),
                UiHelper.CampoFiltro("Tipo:", _cboTipo),
                UiHelper.CampoFiltro("Estado:", _cboEstado),
                UiHelper.CampoFiltro("Colección:", _cboColeccion),
                UiHelper.CampoFiltro("Buscar:", _txtBuscar)), SizeType.AutoSize, 0),
            (_gridItems, SizeType.Percent, 100)));
    }

    private TabPage CrearPaginaColecciones()
    {
        UiHelper.AgregarColumna(_gridColecciones, nameof(Coleccion.Nombre), "Colección", 130);
        UiHelper.AgregarColumna(_gridColecciones, nameof(Coleccion.Descripcion), "Descripción", 190);
        UiHelper.AgregarColumna(_gridColecciones, nameof(Coleccion.Items), "Ítems", 50);
        Grillas.ColumnaDinero(_gridColecciones, nameof(Coleccion.ValorPesos), "Valor", 90);
        ColumnasItem(_gridMiembros);

        return Paginas.Pagina("Colecciones", Paginas.Columna(
            (Paginas.Barra(
                Grillas.Boton("Nueva", () => AbrirColeccionAsync(null), primario: true),
                Grillas.Boton("Editar e ítems", EditarColeccionAsync),
                Grillas.Boton("Eliminar", EliminarColeccionAsync)), SizeType.AutoSize, 0),
            (_gridColecciones, SizeType.Percent, 45),
            (UiHelper.Separador("Ítems de la colección seleccionada"), SizeType.AutoSize, 0),
            (_gridMiembros, SizeType.Percent, 55)));
    }

    private TabPage CrearPaginaEquipamiento()
    {
        ColumnasEquipamiento(_gridEquipamiento);
        _gridEquipamiento.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.CellStyle is not null
                && _gridEquipamiento.Rows[e.RowIndex].DataBoundItem is Equipamiento { Activo: false })
            {
                e.CellStyle.ForeColor = Tema.TextoSecundario;
            }
        };
        return Paginas.Pagina("Equipamiento", Paginas.Columna(
            (Paginas.Barra(
                Grillas.Boton("Nueva compra", () => AbrirEquipamientoAsync(null), primario: true),
                Grillas.Boton("Editar", EditarEquipamientoAsync),
                Grillas.Boton("Eliminar", EliminarEquipamientoAsync),
                Grillas.Boton("Exportar CSV", () => ExportarAsync(_gridEquipamiento, "equipamiento"))), SizeType.AutoSize, 0),
            (_gridEquipamiento, SizeType.Percent, 100)));
    }

    private static void ColumnasItem(DataGridView grid)
    {
        UiHelper.AgregarColumna(grid, nameof(InventarioItem.NombreVisible), "Ítem", 190);
        UiHelper.AgregarColumna(grid, nameof(InventarioItem.TipoTexto), "Tipo", 80);
        UiHelper.AgregarColumna(grid, nameof(InventarioItem.EstadoTexto), "Estado", 70);
        Grillas.ColumnaDinero(grid, nameof(InventarioItem.ValorPesos), "Valor", 90);
        UiHelper.AgregarColumna(grid, nameof(InventarioItem.FechaTexto), "Compra", 80);
    }

    internal static void ColumnasEquipamiento(DataGridView grid)
    {
        UiHelper.AgregarColumna(grid, nameof(Equipamiento.FechaTexto), "Compra", 80);
        UiHelper.AgregarColumna(grid, nameof(Equipamiento.TipoTexto), "Tipo", 80);
        UiHelper.AgregarColumna(grid, nameof(Equipamiento.Nombre), "Marca y modelo", 170);
        UiHelper.AgregarColumna(grid, nameof(Equipamiento.TiendaNombre), "Tienda", 110);
        Grillas.ColumnaDinero(grid, nameof(Equipamiento.PrecioPesos), "Precio", 90);
        UiHelper.AgregarColumna(grid, nameof(Equipamiento.PartidosUsados), "Partidos", 65);
        Grillas.ColumnaDinero(grid, nameof(Equipamiento.CostoPorPartido), "Por partido", 85);
        UiHelper.AgregarColumna(grid, nameof(Equipamiento.EstadoTexto), "Estado", 70);
        UiHelper.AgregarColumna(grid, nameof(Equipamiento.RatingTexto), "Nota", 55);
        UiHelper.AgregarColumna(grid, nameof(Equipamiento.ActivoTexto), "Activo", 55);
    }

    private async Task CargarAsync()
    {
        _lblEstado.Text = "Cargando...";
        try
        {
            _datos = await AsyncBackground.EjecutarAsync(() => _servicios.Colecciones.ObtenerDatosAsync());
            if (IsDisposed)
            {
                return;
            }

            long? coleccion = (_cboColeccion.SelectedItem as OpcionEntidad)?.Id;
            var opciones = _datos.Colecciones.Select(c => new OpcionEntidad(c.Id, c.Nombre)).Prepend(new(null, "Todas")).ToList();
            UiHelper.CargarOpciones(_cboColeccion, opciones);
            _cboColeccion.SelectedIndex = Math.Max(0, opciones.FindIndex(o => o.Id == coleccion));

            MostrarItems();
            Grillas.Mostrar(_gridColecciones, _datos.Colecciones, c => c.Id);
            MostrarMiembros();
            Grillas.Mostrar(_gridEquipamiento, _datos.Equipamiento, e => e.Id);
            MostrarResumen();
            MostrarEstado();
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudieron cargar las colecciones.";
            UiHelper.MostrarError(this, ex, "cargar las colecciones");
        }
    }

    private void MostrarItems()
    {
        var filas = ColeccionesService.Filtrar(_datos.Items,
            (_cboTipo.SelectedItem as FiltroOpcion<TipoInventario>)?.Valor,
            (_cboEstado.SelectedItem as FiltroOpcion<EstadoInventario>)?.Valor,
            (_cboColeccion.SelectedItem as OpcionEntidad)?.Id,
            _txtBuscar.Text);
        Grillas.Mostrar(_gridItems, filas, i => i.Id);
        MostrarEstado();
    }

    private void MostrarMiembros()
    {
        Coleccion? c = Grillas.Seleccionado<Coleccion>(_gridColecciones);
        Grillas.Mostrar(_gridMiembros,
            c is null ? [] : ColeccionesService.Filtrar(_datos.Items, null, null, c.Id, ""), i => i.Id);
    }

    private void MostrarEstado()
    {
        if (_pestanas.SelectedIndex == 0)
        {
            var filas = _gridItems.DataSource as List<InventarioItem> ?? [];
            _lblEstado.Text = $"{filas.Count} ítem(s) · valor {FinanzasForm.Dinero(filas.Sum(i => i.Valor))}";
        }
        else
        {
            _lblEstado.Text = $"{_datos.Colecciones.Count} colección(es) · {_datos.Items.Count} ítem(s) · {_datos.Equipamiento.Count} compra(s) de equipamiento";
        }
    }

    private void MostrarResumen()
    {
        ResumenInventario inventario = ColeccionesService.Resumir(_datos.Items);
        ResumenEquipamiento equipo = ColeccionesService.Resumir(_datos.Equipamiento);

        _kpiItems.Mostrar($"{inventario.Cantidad}", $"{inventario.Nuevos} nuevos · {inventario.Usados} usados");
        _kpiValor.Mostrar(FinanzasForm.Abreviado(inventario.Valor), FinanzasForm.Dinero(inventario.Valor));
        _kpiColecciones.Mostrar($"{_datos.Colecciones.Count}", $"{_datos.Items.Count(i => i.ColeccionIds.Count == 0)} ítems sin colección");
        _kpiEquipamiento.Mostrar($"{equipo.Activos}", $"de {equipo.Cantidad} compras");
        _kpiGastado.Mostrar(FinanzasForm.Abreviado(equipo.Gastado), FinanzasForm.Dinero(equipo.Gastado));
        _kpiRating.Mostrar(equipo.RatingPromedio?.ToString("0.0") ?? "—", "de 10");

        _graficoTipos.TextoVacio = "Cargue ítems con su valor";
        var conValor = inventario.PorTipo.Where(g => g.Valor > 0).ToList();
        _graficoTipos.Establecer(conValor.Select(g => g.Nombre).ToList(),
            new SerieGrafico("Valor", conValor.Select(g => g.Valor / 100.0).ToList()));
        var colecciones = _datos.Colecciones.Where(c => c.ValorTotal > 0).OrderByDescending(c => c.ValorTotal).Take(8).ToList();
        _graficoColecciones.TextoVacio = "Agregue ítems con valor a una colección";
        _graficoColecciones.Establecer(colecciones.Select(c => c.Nombre).ToList(),
            new SerieGrafico("Valor", colecciones.Select(c => c.ValorTotal / 100.0).ToList()));
        _graficoEquipamiento.TextoVacio = "Registre compras de equipamiento";
        _graficoEquipamiento.Establecer(equipo.PorTipo.Select(g => $"{g.Nombre} ({g.Cantidad})").ToList(),
            new SerieGrafico("Gasto", equipo.PorTipo.Select(g => g.Valor / 100.0).ToList()));

        var sb = new StringBuilder();
        sb.AppendLine("EQUIPAMIENTO");
        sb.AppendLine($"  Compras: {equipo.Cantidad} · activas: {equipo.Activos}");
        sb.AppendLine($"  Partidos jugados con ellas: {equipo.Partidos}");
        sb.AppendLine($"  Total gastado: {FinanzasForm.Dinero(equipo.Gastado)}");
        sb.AppendLine(equipo.MejorCostoPorPartido is { } mejor
            ? $"  Mejor rendimiento: {mejor.Nombre}, $ {mejor.CostoPorPartido:N2} por partido"
            : "  Mejor rendimiento: falta cargar precio y partidos usados");
        sb.AppendLine();
        sb.AppendLine("INVENTARIO POR TIPO");
        foreach (GrupoValor g in inventario.PorTipo)
        {
            sb.AppendLine($"  {g.Nombre}: {g.Cantidad} · {FinanzasForm.Dinero(g.Valor)}");
        }
        if (inventario.Cantidad == 0)
        {
            sb.AppendLine("  (sin ítems)");
        }
        _txtResumen.Text = sb.ToString();
    }

    private async Task EditarItemAsync()
    {
        if (Grillas.Seleccionado<InventarioItem>(_gridItems) is { } item)
        {
            await AbrirItemAsync(item);
        }
    }

    private async Task AbrirItemAsync(InventarioItem? item)
    {
        try
        {
            var usadas = _datos.Items.Where(i => i.Id != item?.Id).Select(i => i.CamisetaId).ToHashSet();
            var camisetas = await AsyncBackground.EjecutarAsync(() => _servicios.Camisetas.ObtenerTodasAsync(incluirInactivas: true));
            using var editor = new InventarioItemEditForm(_servicios, camisetas.Where(c => !usadas.Contains(c.Id)).ToList(), item);
            if (editor.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "abrir el ítem");
        }
    }

    private async Task EditarColeccionAsync()
    {
        if (Grillas.Seleccionado<Coleccion>(_gridColecciones) is { } coleccion)
        {
            await AbrirColeccionAsync(coleccion);
        }
    }

    private async Task AbrirColeccionAsync(Coleccion? coleccion)
    {
        using var editor = new ColeccionEditForm(_servicios, _datos.Items, coleccion);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task EditarEquipamientoAsync()
    {
        if (Grillas.Seleccionado<Equipamiento>(_gridEquipamiento) is { } equipo)
        {
            await AbrirEquipamientoAsync(equipo);
        }
    }

    private async Task AbrirEquipamientoAsync(Equipamiento? equipo)
    {
        try
        {
            var tiendas = await AsyncBackground.EjecutarAsync(() => _servicios.Tiendas.ObtenerTodasAsync());
            using var editor = new EquipamientoEditForm(_servicios, tiendas, equipo);
            if (editor.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "abrir el equipamiento");
        }
    }

    private Task EliminarItemAsync()
        => Grillas.Seleccionado<InventarioItem>(_gridItems) is { } i
            ? EliminarAsync($"¿Desea eliminar \"{i.NombreVisible}\" del inventario? También sale de sus colecciones.",
                () => _servicios.Colecciones.EliminarItemAsync(i.Id))
            : Task.CompletedTask;

    private Task EliminarColeccionAsync()
        => Grillas.Seleccionado<Coleccion>(_gridColecciones) is { } c
            ? EliminarAsync($"¿Desea eliminar la colección \"{c.Nombre}\"? Sus ítems quedan en el inventario.",
                () => _servicios.Colecciones.EliminarColeccionAsync(c.Id))
            : Task.CompletedTask;

    private Task EliminarEquipamientoAsync()
        => Grillas.Seleccionado<Equipamiento>(_gridEquipamiento) is { } e
            ? EliminarAsync($"¿Desea eliminar \"{e.Nombre}\" del historial de equipamiento?",
                () => _servicios.Colecciones.EliminarEquipamientoAsync(e.Id))
            : Task.CompletedTask;

    private async Task EliminarAsync(string pregunta, Func<Task> eliminar)
    {
        if (!UiHelper.Confirmar(this, pregunta))
        {
            return;
        }

        try
        {
            await AsyncBackground.EjecutarAsync(eliminar);
            await CargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar el registro");
        }
    }

    private async Task SincronizarAsync()
    {
        try
        {
            int nuevos = await AsyncBackground.EjecutarAsync(() => _servicios.Colecciones.SincronizarCamisetasAsync());
            await CargarAsync();
            UiHelper.Informar(this, nuevos == 0
                ? "Todas sus camisetas ya están en el inventario."
                : $"Se agregaron {nuevos} camiseta(s) al inventario.");
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "traer las camisetas");
        }
    }

    private async Task ExportarAsync(DataGridView grid, string nombre)
    {
        try
        {
            if (grid.Rows.Count == 0)
            {
                UiHelper.Informar(this, "No hay registros para exportar.");
                return;
            }

            await CsvExporter.ExportarDataGridViewAsync(grid, nombre, this);
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "exportar los registros");
        }
    }
}