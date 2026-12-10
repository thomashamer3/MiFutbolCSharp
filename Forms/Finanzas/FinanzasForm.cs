using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Text;

namespace MiFutbolC.Forms.Finanzas;

/// <summary>
/// Financiamiento (financiamiento.c de MiFutbolC, opción 10): movimientos,
/// resumen con gráficos y presupuesto mensual con alertas. El gasto en canchas
/// se deriva del precio de los partidos y se muestra como fila no editable.
/// </summary>
public sealed class FinanzasForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly DataGridView _grid = UiHelper.CrearGrid();

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly ComboBox _cboCategoria = UiHelper.Combo();

    private readonly ComboBox _cboMes = UiHelper.Combo();

    private readonly Label _lblEstado = UiHelper.Etiqueta("Cargando...");

    private readonly TarjetaKpi _kpiIngresosMes = new("Ingresos del mes", () => Tema.Exito);

    private readonly TarjetaKpi _kpiGastosMes = new("Gastos del mes", () => Tema.Peligro);

    private readonly TarjetaKpi _kpiBalanceMes = new("Balance del mes");

    private readonly TarjetaKpi _kpiIngresos = new("Ingresos totales", () => Tema.Exito);

    private readonly TarjetaKpi _kpiGastos = new("Gastos totales", () => Tema.Peligro);

    private readonly TarjetaKpi _kpiBalance = new("Balance total");

    private readonly Grafico _graficoCategorias = new() { Tipo = TipoGrafico.Dona, Titulo = "Gastos por categoría", FormatoValor = "#,0" };

    private readonly Grafico _graficoMeses = new() { Tipo = TipoGrafico.Barras, Titulo = "Ingresos vs. gastos (últimos 12 meses)", FormatoValor = "#,0" };

    private readonly Grafico _graficoItems = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "Equipamiento: ítems con más gasto", FormatoValor = "#,0" };

    private readonly Grafico _graficoUso = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "Uso del límite de gasto", FormatoValor = "0.0'%'", Maximo = 100 };

    private readonly TextBox _txtBalance = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Font = new Font("Segoe UI", 9.5f),
        Margin = new Padding(8),
        Tag = RolTema.Campo
    };

    private readonly NumericUpDown _numTotal = UiHelper.Dinero();

    private readonly NumericUpDown _numLimite = UiHelper.Dinero();

    private readonly CheckBox _chkAlertas = UiHelper.Check("Mostrar alertas de gasto");

    private readonly Label _lblMesPresupuesto = UiHelper.Etiqueta("");

    private readonly Label _lblAlerta = new()
    {
        AutoSize = true,
        Font = new Font("Segoe UI Semibold", 12f),
        Margin = new Padding(14, 10, 14, 4),
        Tag = RolTema.Texto
    };

    private readonly Label _lblDetallePresupuesto = new()
    {
        AutoSize = true,
        Font = new Font("Segoe UI", 10f),
        Margin = new Padding(14, 4, 14, 10),
        Tag = RolTema.TextoSecundario
    };

    private DatosFinanzas _datos = new([], new Dictionary<string, long>());

    private PresupuestoMensual? _presupuesto;

    public FinanzasForm(AppServices servicios)
    {
        _servicios = servicios;
        Text = "Financiamiento";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(900, 600);
        ClientSize = new Size(1180, 760);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        var pestanas = new TemaTabControl { Dock = DockStyle.Fill };
        pestanas.TabPages.Add(CrearPaginaMovimientos());
        pestanas.TabPages.Add(CrearPaginaResumen());
        pestanas.TabPages.Add(CrearPaginaPresupuesto());

        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(AppBrand.CrearEncabezado("Financiamiento: ingresos, gastos y presupuesto", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(pestanas, 0, 1);
        _lblEstado.Tag = RolTema.TextoSecundario;
        _lblEstado.Margin = new Padding(12, 6, 12, 6);
        raiz.Controls.Add(_lblEstado, 0, 2);
        Controls.Add(raiz);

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
                await EditarAsync(null);
            }
        };
        Shown += async (_, _) => await CargarAsync();
        Tema.Cambio += AlCambiarTema;
    }

    // Tema.Aplicar repone el color de rol de la alerta y las series guardan colores fijos: se vuelven a pintar.
    private void AlCambiarTema()
    {
        if (IsHandleCreated && !IsDisposed && !InvokeRequired)
        {
            MostrarResumen(FinanzasService.CalcularResumen(_datos, DateTime.Today));
            MostrarPresupuesto(cargarCampos: false);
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

    internal static string Dinero(long centavos) => $"$ {centavos / 100m:N2}";

    /// <summary>Valor grande de la tarjeta: sin decimales y en millones si no entra.</summary>
    internal static string Abreviado(long centavos)
    {
        decimal pesos = centavos / 100m;
        decimal abs = Math.Abs(pesos);
        // Con 24 pt caben unas 7 cifras: "-223.800" ya se corta.
        return abs >= 1_000_000 ? $"{pesos / 1_000_000:0.#} M"
            : abs >= 100_000 && pesos < 0 ? $"{pesos / 1_000:0} mil"
            : $"{pesos:#,0}";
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

    private static TableLayoutPanel Columna(params (Control Control, SizeType Tipo, float Alto)[] filas)
    {
        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = filas.Length,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        foreach (var (control, tipo, alto) in filas)
        {
            tabla.RowStyles.Add(new RowStyle(tipo, alto));
            if (tipo != SizeType.AutoSize)
            {
                control.Dock = DockStyle.Fill;
            }
            tabla.Controls.Add(control);
        }
        return tabla;
    }

    private TabPage CrearPaginaMovimientos()
    {
        UiHelper.AgregarColumna(_grid, nameof(MovimientoListItem.FechaTexto), "Fecha", 70);
        UiHelper.AgregarColumna(_grid, nameof(MovimientoListItem.Tipo), "Tipo", 60);
        UiHelper.AgregarColumna(_grid, nameof(MovimientoListItem.Categoria), "Categoría", 90);
        UiHelper.AgregarColumna(_grid, nameof(MovimientoListItem.Descripcion), "Descripción", 220);
        UiHelper.AgregarColumna(_grid, nameof(MovimientoListItem.Item), "Ítem", 110);
        UiHelper.AgregarColumna(_grid, nameof(MovimientoListItem.Monto), "Monto", 80, "N2");
        _grid.Columns[^1].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        _grid.VirtualMode = false;
        _grid.Margin = new Padding(8);
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.CellStyle is not null
                && _grid.Rows[e.RowIndex].DataBoundItem is MovimientoListItem { Derivado: true })
            {
                e.CellStyle.ForeColor = Tema.TextoSecundario;
            }
        };
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await EditarSeleccionadoAsync();
            }
        };
        _grid.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = e.SuppressKeyPress = true;
                await EditarSeleccionadoAsync();
            }
            else if (e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                await EliminarAsync();
            }
        };

        var opcionesTipo = new List<FiltroOpcion<TipoMovimiento>> { new(null, "Todos") };
        opcionesTipo.AddRange(EnumHelper.Opciones<TipoMovimiento>().Select(o => new FiltroOpcion<TipoMovimiento>(o.Valor, o.Texto)));
        UiHelper.CargarOpciones(_cboTipo, opcionesTipo);
        var opcionesCategoria = new List<FiltroOpcion<CategoriaFinanciera>> { new(null, "Todas") };
        opcionesCategoria.AddRange(EnumHelper.Opciones<CategoriaFinanciera>().Select(o => new FiltroOpcion<CategoriaFinanciera>(o.Valor, o.Texto)));
        UiHelper.CargarOpciones(_cboCategoria, opcionesCategoria);
        _cboTipo.Width = 110;
        _cboCategoria.Width = 140;
        _cboMes.Width = 120;
        foreach (ComboBox combo in new[] { _cboTipo, _cboCategoria, _cboMes })
        {
            combo.SelectedIndexChanged += (_, _) => MostrarMovimientos();
        }

        var btnNuevo = UiHelper.Boton("Nuevo", primario: true);
        btnNuevo.Click += async (_, _) => await EditarAsync(null);
        var btnEditar = UiHelper.Boton("Editar");
        btnEditar.Click += async (_, _) => await EditarSeleccionadoAsync();
        var btnEliminar = UiHelper.Boton("Eliminar");
        btnEliminar.Click += async (_, _) => await EliminarAsync();
        var btnExportar = UiHelper.Boton("Exportar CSV");
        btnExportar.Click += async (_, _) => await ExportarAsync();

        var barra = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Padding = new Padding(8, 6, 8, 2),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        barra.Controls.AddRange([btnNuevo, btnEditar, btnEliminar, btnExportar,
            UiHelper.CampoFiltro("Tipo:", _cboTipo),
            UiHelper.CampoFiltro("Categoría:", _cboCategoria),
            UiHelper.CampoFiltro("Mes:", _cboMes)]);

        return CrearPagina("Movimientos", Columna((barra, SizeType.AutoSize, 0), (_grid, SizeType.Percent, 100)));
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
        tarjetas.Controls.AddRange([_kpiIngresosMes, _kpiGastosMes, _kpiBalanceMes, _kpiIngresos, _kpiGastos, _kpiBalance]);
        foreach (Control tarjeta in tarjetas.Controls)
        {
            tarjeta.Width = 166;
        }

        var graficos = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(8),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        graficos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        graficos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        graficos.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        graficos.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        foreach (Control control in new Control[] { _graficoCategorias, _graficoMeses, _graficoItems, _txtBalance })
        {
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(8);
            graficos.Controls.Add(control);
        }

        return CrearPagina("Resumen", Columna((tarjetas, SizeType.AutoSize, 0), (graficos, SizeType.Percent, 100)));
    }

    private TabPage CrearPaginaPresupuesto()
    {
        var formulario = UiHelper.Tabla();
        formulario.Dock = DockStyle.Fill;
        formulario.AutoSize = true;
        formulario.AutoScroll = false;
        UiHelper.AgregarFila(formulario, "Mes", _lblMesPresupuesto);
        UiHelper.AgregarFila(formulario, "Presupuesto total", _numTotal);
        UiHelper.AgregarFila(formulario, "Límite de gasto", _numLimite);
        UiHelper.AgregarFila(formulario, "Alertas", _chkAlertas);
        var btnGuardar = UiHelper.Boton("Guardar presupuesto", primario: true);
        btnGuardar.Click += async (_, _) => await GuardarPresupuestoAsync();
        UiHelper.AgregarFila(formulario, "", btnGuardar);
        btnGuardar.Dock = DockStyle.None;
        btnGuardar.Anchor = AnchorStyles.Left;

        _graficoUso.Margin = new Padding(14, 8, 14, 8);
        return CrearPagina("Presupuesto", Columna(
            (formulario, SizeType.AutoSize, 0),
            (_lblAlerta, SizeType.AutoSize, 0),
            (_graficoUso, SizeType.Absolute, 180),
            (_lblDetallePresupuesto, SizeType.AutoSize, 0),
            (new Panel { Tag = RolTema.Fondo }, SizeType.Percent, 100)));
    }

    private async Task CargarAsync()
    {
        _lblEstado.Text = "Cargando...";
        string mesActual = FinanzasService.Mes(DateTime.Today);
        try
        {
            (_datos, _presupuesto) = await AsyncBackground.EjecutarAsync(async () =>
                (await _servicios.Finanzas.ObtenerDatosAsync(), await _servicios.Finanzas.ObtenerPresupuestoAsync(mesActual)));
            if (IsDisposed)
            {
                return;
            }

            CargarMeses();
            MostrarMovimientos();
            MostrarResumen(FinanzasService.CalcularResumen(_datos, DateTime.Today));
            MostrarPresupuesto(cargarCampos: true);
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudieron cargar las finanzas.";
            UiHelper.MostrarError(this, ex, "cargar las finanzas");
        }
    }

    private void CargarMeses()
    {
        string? seleccion = (_cboMes.SelectedItem as FiltroOpcion<DateTime>)?.Texto;
        var meses = _datos.Movimientos.Select(m => FinanzasService.Mes(m.Fecha))
            .Concat(_datos.CanchasPorMes.Keys)
            .Distinct()
            .OrderDescending()
            .Select(m => new FiltroOpcion<DateTime>(DateTime.ParseExact(m, "yyyy-MM", System.Globalization.CultureInfo.InvariantCulture), FinanzasService.NombreMes(m)));
        var opciones = new List<FiltroOpcion<DateTime>> { new(null, "Todos") };
        opciones.AddRange(meses);
        UiHelper.CargarOpciones(_cboMes, opciones);
        _cboMes.SelectedIndex = Math.Max(0, opciones.FindIndex(o => o.Texto == seleccion));
    }

    private void MostrarMovimientos()
    {
        var tipo = (_cboTipo.SelectedItem as FiltroOpcion<TipoMovimiento>)?.Valor;
        var categoria = (_cboCategoria.SelectedItem as FiltroOpcion<CategoriaFinanciera>)?.Valor;
        var mes = (_cboMes.SelectedItem as FiltroOpcion<DateTime>)?.Valor is DateTime d ? FinanzasService.Mes(d) : null;
        var filas = FinanzasService.Listar(_datos, tipo, categoria, mes);
        _grid.DataSource = filas;
        long ingresos = filas.Where(f => f.Tipo == TipoMovimiento.Ingreso.Descripcion()).Sum(f => f.MontoCentavos);
        long gastos = filas.Sum(f => f.MontoCentavos) - ingresos;
        _lblEstado.Text = $"{filas.Count} registro(s) · ingresos {Dinero(ingresos)} · gastos {Dinero(gastos)} · balance {Dinero(ingresos - gastos)}";
    }

    private void MostrarResumen(ResumenFinanzas r)
    {
        string mes = FinanzasService.NombreMes(FinanzasService.Mes(DateTime.Today));
        _kpiIngresosMes.Mostrar(Abreviado(r.IngresosMes), $"{Dinero(r.IngresosMes)} · {mes}");
        _kpiGastosMes.Mostrar(Abreviado(r.GastosMes), $"{Dinero(r.GastosMes)} · con canchas");
        _kpiBalanceMes.ColorAcento = () => r.BalanceMes < 0 ? Tema.Peligro : Tema.Exito;
        _kpiBalanceMes.Mostrar(Abreviado(r.BalanceMes), $"{Dinero(r.BalanceMes)} · {mes}");
        _kpiIngresos.Mostrar(Abreviado(r.Ingresos), Dinero(r.Ingresos));
        _kpiGastos.Mostrar(Abreviado(r.Gastos), $"{Dinero(r.Gastos)} · con canchas");
        _kpiBalance.ColorAcento = () => r.Balance < 0 ? Tema.Peligro : Tema.Exito;
        _kpiBalance.Mostrar(Abreviado(r.Balance), $"{Dinero(r.Balance)} · {r.Cantidad} mov.");

        _graficoCategorias.Establecer(r.GastosPorCategoria.Select(c => c.Nombre).ToList(),
            new SerieGrafico("Gastos", r.GastosPorCategoria.Select(c => c.Monto / 100.0).ToList()));
        _graficoMeses.Establecer(r.PorMes.Select(m => m.Nombre).ToList(),
            new SerieGrafico("Ingresos", r.PorMes.Select(m => m.Ingresos / 100.0).ToList(), Tema.Exito),
            new SerieGrafico("Gastos", r.PorMes.Select(m => m.Gastos / 100.0).ToList(), Tema.Peligro));
        _graficoItems.TextoVacio = "Cargue gastos de Equipamiento con un ítem específico";
        _graficoItems.Establecer(r.TopItemsEquipamiento.Select(t => t.Item).ToList(),
            new SerieGrafico("Gasto", r.TopItemsEquipamiento.Select(t => t.Monto / 100.0).ToList()));

        var sb = new StringBuilder();
        sb.AppendLine("BALANCE DE GASTOS");
        sb.AppendLine($"Total de gastos: {Dinero(r.Gastos)}");
        sb.AppendLine($"Promedio por gasto registrado: {Dinero(r.PromedioPorGasto)} (sin canchas de partidos)");
        sb.AppendLine();
        sb.AppendLine("Top 5 gastos:");
        int posicion = 1;
        foreach (MovimientoFinanciero g in r.TopGastos)
        {
            sb.AppendLine($"  {posicion++}. {g.Fecha:dd/MM/yyyy} · {g.Descripcion} — {Dinero(g.Monto)}");
        }
        if (r.TopGastos.Count == 0)
        {
            sb.AppendLine("  (sin gastos registrados)");
        }
        sb.AppendLine();
        sb.AppendLine("Gastos por categoría:");
        foreach (TotalCategoria c in r.GastosPorCategoria)
        {
            sb.AppendLine($"  {c.Nombre}: {Dinero(c.Monto)} ({c.Porcentaje:0.0} %){(c.Derivado ? " · derivado" : "")}");
        }
        sb.AppendLine();
        sb.AppendLine("Ingresos por categoría:");
        foreach (TotalCategoria c in r.IngresosPorCategoria)
        {
            sb.AppendLine($"  {c.Nombre}: {Dinero(c.Monto)} ({c.Porcentaje:0.0} %)");
        }
        _txtBalance.Text = sb.ToString();
    }

    private void MostrarPresupuesto(bool cargarCampos)
    {
        string mes = FinanzasService.Mes(DateTime.Today);
        _lblMesPresupuesto.Text = FinanzasService.NombreMes(mes) + (_presupuesto is null ? " (sin configurar)" : "");
        if (cargarCampos)
        {
            _numTotal.Value = Math.Clamp((_presupuesto?.PresupuestoTotal ?? 0) / 100m, _numTotal.Minimum, _numTotal.Maximum);
            _numLimite.Value = Math.Clamp((_presupuesto?.LimiteGasto ?? 0) / 100m, _numLimite.Minimum, _numLimite.Maximum);
            _chkAlertas.Checked = _presupuesto?.Alertas ?? true;
        }

        long gastos = FinanzasService.GastosDelMes(_datos, mes);
        long canchas = _datos.CanchasPorMes.GetValueOrDefault(mes);
        EstadoPresupuesto estado = FinanzasService.EvaluarPresupuesto(gastos, _presupuesto?.LimiteGasto ?? 0);

        bool alertas = _presupuesto?.Alertas ?? true;
        Color colorBarra = estado.Nivel switch
        {
            NivelAlertaPresupuesto.Excedido => Tema.Peligro,
            NivelAlertaPresupuesto.Cerca => Tema.Mezclar(Grafico.PaletaSeries[2], Tema.Peligro, 0.5),
            NivelAlertaPresupuesto.Aviso => Grafico.PaletaSeries[2],
            _ => Tema.Exito
        };
        _lblAlerta.ForeColor = !alertas || estado.Nivel == NivelAlertaPresupuesto.SinLimite ? Tema.Texto : colorBarra;
        _lblAlerta.Text = alertas || estado.Nivel == NivelAlertaPresupuesto.SinLimite
            ? estado.Mensaje
            : $"Las alertas están desactivadas. Usó el {estado.PorcentajeUso:0.0} % del límite.";

        _graficoUso.ColoresCategoria = [colorBarra];
        _graficoUso.TextoVacio = estado.Nivel == NivelAlertaPresupuesto.SinLimite
            ? "Configure un límite de gasto para ver el uso" : "Sin gastos este mes";
        _graficoUso.Establecer(estado.Nivel == NivelAlertaPresupuesto.SinLimite ? [] : [FinanzasService.NombreMes(mes)],
            new SerieGrafico("Uso", [estado.PorcentajeUso]));

        long ingresosMes = _datos.Movimientos
            .Where(m => m.Tipo == TipoMovimiento.Ingreso && FinanzasService.Mes(m.Fecha) == mes).Sum(m => m.Monto);
        var detalle = new StringBuilder();
        detalle.AppendLine($"Gastos del mes: {Dinero(gastos)} (movimientos {Dinero(gastos - canchas)} + canchas de partidos {Dinero(canchas)})");
        if (_presupuesto is not null)
        {
            detalle.AppendLine($"Límite de gasto: {Dinero(_presupuesto.LimiteGasto)} · disponible: {Dinero(Math.Max(0, _presupuesto.LimiteGasto - gastos))}");
            detalle.AppendLine($"Presupuesto total: {Dinero(_presupuesto.PresupuestoTotal)} · ingresos del mes: {Dinero(ingresosMes)}");
        }
        detalle.AppendLine("El límite incluye el precio de los partidos del mes. Con 0 no hay límite.");
        _lblDetallePresupuesto.Text = detalle.ToString().TrimEnd();
    }

    private async Task GuardarPresupuestoAsync()
    {
        try
        {
            var p = new PresupuestoMensual
            {
                MesAnio = FinanzasService.Mes(DateTime.Today),
                PresupuestoTotal = (long)Math.Round(_numTotal.Value * 100m),
                LimiteGasto = (long)Math.Round(_numLimite.Value * 100m),
                Alertas = _chkAlertas.Checked
            };
            _presupuesto = await AsyncBackground.EjecutarAsync(async () =>
            {
                await _servicios.Finanzas.GuardarPresupuestoAsync(p);
                return await _servicios.Finanzas.ObtenerPresupuestoAsync(p.MesAnio);
            });
            if (!IsDisposed)
            {
                MostrarPresupuesto(cargarCampos: false);
                _lblEstado.Text = "Presupuesto guardado.";
            }
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el presupuesto");
        }
    }

    private MovimientoListItem? Seleccionado => _grid.CurrentRow?.DataBoundItem as MovimientoListItem;

    private async Task EditarSeleccionadoAsync()
    {
        if (Seleccionado is not { } fila)
        {
            return;
        }

        if (fila.Derivado)
        {
            UiHelper.Informar(this,
                "Este gasto se calcula con el precio de los partidos del mes y no se edita aquí. " +
                "Modifique el precio desde Partidos.");
            return;
        }

        await EditarAsync(fila.Id);
    }

    private async Task EditarAsync(long? id)
    {
        using var editor = new MovimientoEditForm(_servicios, id);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task EliminarAsync()
    {
        if (Seleccionado is not { } fila)
        {
            return;
        }

        if (fila.Derivado)
        {
            UiHelper.Informar(this, "El gasto derivado de los partidos no se puede eliminar aquí.");
            return;
        }

        if (!UiHelper.Confirmar(this, $"¿Desea eliminar el movimiento \"{fila.Descripcion}\" por {Dinero(fila.MontoCentavos)}?"))
        {
            return;
        }

        try
        {
            await AsyncBackground.EjecutarAsync(() => _servicios.Finanzas.EliminarAsync(fila.Id));
            await CargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar el movimiento");
        }
    }

    private async Task ExportarAsync()
    {
        try
        {
            if (_grid.Rows.Count == 0)
            {
                UiHelper.Informar(this, "No hay movimientos para exportar.");
                return;
            }

            await CsvExporter.ExportarDataGridViewAsync(_grid, "finanzas", this);
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "exportar los movimientos");
        }
    }
}