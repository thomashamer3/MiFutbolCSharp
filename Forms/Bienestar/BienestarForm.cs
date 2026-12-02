using MiFutbolC.Domain.Bienestar;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Text;

namespace MiFutbolC.Forms.Bienestar;

/// <summary>
/// Bienestar (bienestar.c de MiFutbolC, opción 14): hábitos, entrenamientos, nutrición,
/// estado mental y objetivos, con índice, tendencias y gráficos de evolución.
/// </summary>
public sealed class BienestarForm : ThemedForm
{
    private const int PuntosGrafico = 14;

    private readonly AppServices _servicios;

    private readonly TemaTabControl _pestanas = new() { Dock = DockStyle.Fill };

    private readonly Dictionary<SeccionBienestar, (DataGridView Grid, Grafico Grafico)> _vistas = [];

    private readonly Label _lblEstado = UiHelper.Etiqueta("Cargando...");

    private readonly TarjetaKpi _kpiGeneral = new("Índice general");
    private readonly TarjetaKpi _kpiHabitos = new("Hábitos", () => Grafico.PaletaSeries[1]);
    private readonly TarjetaKpi _kpiNutricion = new("Nutrición", () => Grafico.PaletaSeries[2]);
    private readonly TarjetaKpi _kpiMental = new("Estado mental", () => Grafico.PaletaSeries[3]);
    private readonly TarjetaKpi _kpiEntrenamiento = new("Entrenamiento", () => Grafico.PaletaSeries[5]);
    private readonly TarjetaKpi _kpiObjetivos = new("Objetivos logrados", () => Tema.Exito);

    private readonly Grafico _graficoIndice = new() { Tipo = TipoGrafico.Linea, Titulo = "Evolución del índice por semana", Maximo = 100, FormatoValor = "0" };
    private readonly Grafico _graficoAreas = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "Índice por área (0-100)", Maximo = 100, FormatoValor = "0" };
    private readonly Grafico _graficoRendimiento = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "Rendimiento en partidos según el día", Maximo = 10, FormatoValor = "0.0" };

    private readonly TextBox _txtResumen = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Font = new Font("Segoe UI", 9.5f),
        Margin = new Padding(8),
        Tag = RolTema.Campo
    };

    private DatosBienestar _datos = DatosBienestar.Vacio;

    public BienestarForm(AppServices servicios)
    {
        _servicios = servicios;
        Text = "Bienestar";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(900, 600);
        ClientSize = new Size(1180, 760);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        _pestanas.TabPages.Add(CrearPaginaResumen());
        foreach (SeccionBienestar s in SeccionesBienestar.Todas)
        {
            _pestanas.TabPages.Add(CrearPaginaSeccion(s));
        }

        _lblEstado.Tag = RolTema.TextoSecundario;
        _lblEstado.Margin = new Padding(12, 6, 12, 6);
        Controls.Add(Columna(
            (AppBrand.CrearEncabezado("Bienestar: hábitos, entrenamientos, nutrición, estado mental y objetivos", 62, 34, 14f), SizeType.AutoSize, 0),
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
            else if (e.Control && e.KeyCode == Keys.N && SeccionActual is { } seccion)
            {
                e.Handled = true;
                await EditarAsync(seccion, null);
            }
        };
        _pestanas.SelectedIndexChanged += (_, _) => MostrarEstado();
        Shown += async (_, _) => await CargarAsync();
        Tema.Cambio += AlCambiarTema;
    }

    private SeccionBienestar? SeccionActual
        => _pestanas.SelectedIndex > 0 ? SeccionesBienestar.Todas[_pestanas.SelectedIndex - 1] : null;

    // Las series guardan colores fijos: se vuelven a pintar con el tema nuevo.
    private void AlCambiarTema()
    {
        if (IsHandleCreated && !IsDisposed && !InvokeRequired)
        {
            MostrarGraficos(AnalisisBienestar.Calcular(_datos, DateTime.Today));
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

    private static TabPage CrearPagina(string titulo, Control contenido)
    {
        TabPage pagina = UiHelper.Pagina(titulo);
        pagina.BackColor = Tema.Fondo;
        pagina.Tag = RolTema.Fondo;
        contenido.Dock = DockStyle.Fill;
        pagina.Controls.Add(contenido);
        return pagina;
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
        tarjetas.Controls.AddRange([_kpiGeneral, _kpiHabitos, _kpiNutricion, _kpiMental, _kpiEntrenamiento, _kpiObjetivos]);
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
        _graficoRendimiento.TextoVacio = "Registre partidos calificados y datos de bienestar del mismo día";
        foreach (Control control in new Control[] { _graficoIndice, _graficoAreas, _graficoRendimiento, _txtResumen })
        {
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(8);
            graficos.Controls.Add(control);
        }

        return CrearPagina("Resumen", Columna((tarjetas, SizeType.AutoSize, 0), (graficos, SizeType.Percent, 100)));
    }

    private TabPage CrearPaginaSeccion(SeccionBienestar s)
    {
        DataGridView grid = UiHelper.CrearGrid();
        grid.VirtualMode = false;
        grid.Margin = new Padding(8);
        foreach (CampoBienestar c in s.Campos.Where(c => c.EnGrilla))
        {
            UiHelper.AgregarColumna(grid, c.Clave, c.Etiqueta, c.Tipo == TipoCampoBienestar.Texto ? 150 : 90);
        }
        grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await EditarSeleccionadoAsync(s);
            }
        };
        grid.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = e.SuppressKeyPress = true;
                await EditarSeleccionadoAsync(s);
            }
            else if (e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                await EliminarAsync(s);
            }
        };

        var grafico = new Grafico { Margin = new Padding(8) };
        _vistas[s] = (grid, grafico);

        var btnNuevo = UiHelper.Boton("Nuevo", primario: true);
        btnNuevo.Click += async (_, _) => await EditarAsync(s, null);
        var btnEditar = UiHelper.Boton("Editar");
        btnEditar.Click += async (_, _) => await EditarSeleccionadoAsync(s);
        var btnEliminar = UiHelper.Boton("Eliminar");
        btnEliminar.Click += async (_, _) => await EliminarAsync(s);
        var btnExportar = UiHelper.Boton("Exportar CSV");
        btnExportar.Click += async (_, _) => await ExportarAsync(s);
        var barra = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Padding = new Padding(8, 6, 8, 2),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        barra.Controls.AddRange([btnNuevo, btnEditar, btnEliminar, btnExportar]);

        return CrearPagina(s.Titulo, Columna(
            (barra, SizeType.AutoSize, 0),
            (grafico, SizeType.Percent, 42),
            (grid, SizeType.Percent, 58)));
    }

    private async Task CargarAsync()
    {
        _lblEstado.Text = "Cargando...";
        try
        {
            ResumenBienestar resumen;
            (_datos, resumen) = await AsyncBackground.EjecutarAsync(async () =>
            {
                DatosBienestar datos = await _servicios.Bienestar.ObtenerDatosAsync();
                return (datos, AnalisisBienestar.Calcular(datos, DateTime.Today));
            });
            if (IsDisposed)
            {
                return;
            }

            foreach (SeccionBienestar s in SeccionesBienestar.Todas)
            {
                MostrarGrilla(s);
            }
            MostrarResumen(resumen);
            MostrarGraficos(resumen);
            MostrarEstado();
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudieron cargar los datos de bienestar.";
            UiHelper.MostrarError(this, ex, "cargar los datos de bienestar");
        }
    }

    private void MostrarGrilla(SeccionBienestar s)
    {
        DataGridView grid = _vistas[s].Grid;
        var campos = s.Campos.Where(c => c.EnGrilla).ToList();
        var filas = _datos.De(s).Select(r =>
        {
            var fila = new DataGridViewRow { Tag = r };
            fila.CreateCells(grid, campos.Select(c => (object)TextoCelda(c, r)).ToArray());
            return fila;
        }).ToArray();
        grid.Rows.Clear();
        grid.Rows.AddRange(filas);
    }

    private static string TextoCelda(CampoBienestar c, RegistroBienestar r) => c.Tipo switch
    {
        TipoCampoBienestar.Fecha => r.Fecha(c.Clave).ToString("dd/MM/yyyy"),
        TipoCampoBienestar.Entero => r.Entero(c.Clave).ToString(),
        TipoCampoBienestar.Decimal => r.Decimal(c.Clave)?.ToString("0.0") ?? "",
        TipoCampoBienestar.Booleano => r.Si(c.Clave) ? "Sí" : "No",
        TipoCampoBienestar.Opcion => SeccionesBienestar.Mostrar(r.Texto(c.Clave)),
        _ => r.Texto(c.Clave)
    };

    private void MostrarEstado()
        => _lblEstado.Text = SeccionActual is { } s
            ? $"{_datos.De(s).Count} registro(s) · Ctrl+N agrega · Enter edita · Supr elimina"
            : "Registro personal: describe lo que usted anota y no reemplaza la consulta con un profesional.";

    private void MostrarResumen(ResumenBienestar r)
    {
        static void Kpi(TarjetaKpi tarjeta, double? valor, string detalle)
            => tarjeta.Mostrar(valor is { } v ? $"{v:0}" : "—", valor is null ? "sin registros" : detalle);
        Kpi(_kpiGeneral, r.Indice.General, "de 100");
        Kpi(_kpiHabitos, r.Indice.Habitos, "últimos 14 registros");
        Kpi(_kpiNutricion, r.Indice.Nutricion, $"{r.PorcentajeComidaBuena:0} % días buenos");
        Kpi(_kpiMental, r.Indice.Mental, "últimas 10 sesiones");
        Kpi(_kpiEntrenamiento, r.Indice.Entrenamiento, $"{r.MinutosPorSemana[^1].Valor:0} min esta semana");
        _kpiObjetivos.Mostrar($"{r.ObjetivosLogrados}", $"{r.ObjetivosActivos} activo(s)");

        var sb = new StringBuilder();
        sb.AppendLine("TENDENCIAS (últimos 7 días frente a los 7 anteriores)");
        foreach (TendenciaBienestar t in r.Tendencias)
        {
            string numeros = t is { Actual: { } a, Anterior: { } b } ? $" ({b:0.0} → {a:0.0})" : "";
            sb.AppendLine($"  {t.Nombre}: {t.Texto}{numeros}");
        }
        sb.AppendLine();
        sb.AppendLine("NUTRICIÓN");
        sb.AppendLine($"  Días con comidas: {r.DiasConComida} · con alguna buena: {r.DiasConComidaBuena} ({r.PorcentajeComidaBuena:0.0} %)");
        sb.AppendLine();
        sb.AppendLine("AVISOS");
        foreach (string aviso in r.Avisos.DefaultIfEmpty("Sin avisos."))
        {
            sb.AppendLine($"  {aviso}");
        }
        sb.AppendLine();
        sb.AppendLine("OBJETIVOS ACTIVOS");
        foreach (string objetivo in _datos.De(SeccionesBienestar.Objetivos)
                     .Where(o => o.Texto("estado") == "Activo")
                     .Select(o => $"{o.Texto("nombre")} (hasta el {o.Fecha("fecha_fin"):dd/MM/yyyy})")
                     .DefaultIfEmpty("Sin objetivos activos."))
        {
            sb.AppendLine($"  {objetivo}");
        }
        _txtResumen.Text = sb.ToString();
    }

    private void MostrarGraficos(ResumenBienestar r)
    {
        _graficoIndice.Establecer(r.IndicePorSemana.Select(p => p.Etiqueta).ToList(),
            new SerieGrafico("Índice", r.IndicePorSemana.Select(p => p.Valor).ToList()));

        (string Nombre, double? Valor)[] areas =
        [
            ("Hábitos", r.Indice.Habitos), ("Nutrición", r.Indice.Nutricion), ("Estado mental", r.Indice.Mental),
            ("Entrenamiento", r.Indice.Entrenamiento), ("Rendimiento", r.Indice.Rendimiento)
        ];
        var conDatos = areas.Where(a => a.Valor.HasValue).ToList();
        _graficoAreas.Establecer(conDatos.Select(a => a.Nombre).ToList(),
            new SerieGrafico("Índice", conDatos.Select(a => a.Valor!.Value).ToList()));

        _graficoRendimiento.Establecer(r.Rendimiento.Select(x => $"{x.Nombre} ({x.Partidos})").ToList(),
            new SerieGrafico("Rendimiento", r.Rendimiento.Select(x => x.Promedio).ToList()));

        Evolucion(SeccionesBienestar.Habitos, "Evolución de los hábitos (últimos registros)",
            ("Hidratación", "hidratacion"), ("Nervios", "nervios"), ("Confianza", "confianza"), ("Motivación", "motivacion"));
        Evolucion(SeccionesBienestar.Mental, "Evolución del estado mental (últimas sesiones)",
            ("Confianza", "confianza"), ("Estrés", "estres"), ("Motivación", "motivacion"),
            ("Presión", "presion"), ("Concentración", "concentracion"));

        Grafico g = _vistas[SeccionesBienestar.Entrenamientos].Grafico;
        g.Titulo = "Minutos de entrenamiento por semana";
        g.FormatoValor = "0";
        g.Establecer(r.MinutosPorSemana.Select(s => s.Etiqueta).ToList(),
            new SerieGrafico("Minutos", r.MinutosPorSemana.Select(s => s.Valor).ToList()));

        g = _vistas[SeccionesBienestar.Comidas].Grafico;
        g.Titulo = "Comidas por semana según su calidad";
        g.FormatoValor = "0";
        g.Establecer(r.ComidasPorSemana.Select(s => s.Etiqueta).ToList(),
            new SerieGrafico("Buenas", r.ComidasPorSemana.Select(s => (double)s.Buenas).ToList(), Tema.Exito),
            new SerieGrafico("Regulares", r.ComidasPorSemana.Select(s => (double)s.Regulares).ToList(), Grafico.PaletaSeries[2]),
            new SerieGrafico("Malas", r.ComidasPorSemana.Select(s => (double)s.Malas).ToList(), Tema.Peligro));

        var pesos = _datos.De(SeccionesBienestar.DiasNutricionales)
            .Where(d => d.Decimal("peso_corporal").HasValue).Take(PuntosGrafico).Reverse().ToList();
        g = _vistas[SeccionesBienestar.DiasNutricionales].Grafico;
        g.Tipo = TipoGrafico.Linea;
        g.Titulo = "Evolución del peso corporal (kg)";
        g.FormatoValor = "0.0";
        g.TextoVacio = "Registre su peso en un día nutricional para ver la evolución";
        g.Establecer(pesos.Select(d => d.Fecha().ToString("dd/MM")).ToList(),
            new SerieGrafico("Peso", pesos.Select(d => d.Decimal("peso_corporal")!.Value).ToList()));

        g = _vistas[SeccionesBienestar.Objetivos].Grafico;
        g.Tipo = TipoGrafico.Dona;
        g.Titulo = "Objetivos por estado";
        g.FormatoValor = "0";
        g.ColoresCategoria = [Tema.Acento, Tema.Exito, Tema.TextoSecundario];
        g.Establecer(["Activos", "Logrados", "Abandonados"],
            new SerieGrafico("Objetivos", [r.ObjetivosActivos, r.ObjetivosLogrados, r.ObjetivosAbandonados]));
    }

    private void Evolucion(SeccionBienestar s, string titulo, params (string Nombre, string Clave)[] series)
    {
        // Los registros vienen del más reciente al más antiguo.
        var filas = _datos.De(s).Take(PuntosGrafico).Reverse().ToList();
        Grafico g = _vistas[s].Grafico;
        g.Tipo = TipoGrafico.Linea;
        g.Titulo = titulo;
        g.Maximo = 10;
        g.Establecer(filas.Select(f => f.Fecha().ToString("dd/MM")).ToList(),
            series.Select(x => new SerieGrafico(x.Nombre, filas.Select(f => (double)f.Entero(x.Clave)).ToList())).ToArray());
    }

    private RegistroBienestar? Seleccionado(SeccionBienestar s) => _vistas[s].Grid.CurrentRow?.Tag as RegistroBienestar;

    private async Task EditarSeleccionadoAsync(SeccionBienestar s)
    {
        if (Seleccionado(s) is { } registro)
        {
            await EditarAsync(s, registro);
        }
    }

    private async Task EditarAsync(SeccionBienestar s, RegistroBienestar? registro)
    {
        using var editor = new RegistroBienestarEditForm(_servicios, s, registro);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task EliminarAsync(SeccionBienestar s)
    {
        if (Seleccionado(s) is not { } registro
            || !UiHelper.Confirmar(this, $"¿Desea eliminar este registro ({s.Singular})?"))
        {
            return;
        }

        try
        {
            await AsyncBackground.EjecutarAsync(() => _servicios.Bienestar.EliminarAsync(s, registro.Id));
            await CargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar el registro");
        }
    }

    private async Task ExportarAsync(SeccionBienestar s)
    {
        try
        {
            if (_vistas[s].Grid.Rows.Count == 0)
            {
                UiHelper.Informar(this, "No hay registros para exportar.");
                return;
            }

            await CsvExporter.ExportarDataGridViewAsync(_vistas[s].Grid, s.Tabla, this);
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "exportar los registros");
        }
    }
}
