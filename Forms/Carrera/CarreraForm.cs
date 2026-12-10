using MiFutbolC.Domain.Carrera;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Text;

namespace MiFutbolC.Forms.Carrera;

/// <summary>
/// Carrera futbolística (carrera.c y progresion.c de MiFutbolC, opción 15): resumen por año,
/// nivel calculado con los partidos, hitos, línea de tiempo y ficha del jugador.
/// </summary>
public sealed class CarreraForm : ThemedForm
{
    private sealed record FilaHito(HitoCarrera Hito, string Fecha, string Tipo, string Partido, string Nota);

    private readonly AppServices _servicios;

    private readonly TemaTabControl _pestanas = new() { Dock = DockStyle.Fill };

    private readonly Label _lblEstado = UiHelper.Etiqueta("Cargando...");

    private readonly TarjetaKpi _kpiPartidos = new("Partidos");

    private readonly TarjetaKpi _kpiGoles = new("Goles", () => Grafico.PaletaSeries[1]);

    private readonly TarjetaKpi _kpiAsistencias = new("Asistencias", () => Grafico.PaletaSeries[2]);

    private readonly TarjetaKpi _kpiVictorias = new("Victorias", () => Tema.Exito);

    private readonly TarjetaKpi _kpiRendimiento = new("Rendimiento", () => Grafico.PaletaSeries[3]);

    private readonly TarjetaKpi _kpiRacha = new("Mejor racha", () => Grafico.PaletaSeries[5]);

    private readonly TarjetaKpi _kpiNivel = new("Nivel");

    private readonly TarjetaKpi _kpiExperiencia = new("Experiencia", () => Grafico.PaletaSeries[1]);

    private readonly TarjetaKpi _kpiProximo = new("Próximo nivel", () => Grafico.PaletaSeries[2]);

    private readonly TarjetaKpi _kpiMomento = new("Momento actual", () => Grafico.PaletaSeries[3]);

    private readonly TarjetaKpi _kpiLogros = new("Logros", () => Tema.Exito);

    private readonly Grafico _graficoAnios = new() { Tipo = TipoGrafico.Barras, Titulo = "Goles y asistencias por año", FormatoValor = "0" };

    private readonly Grafico _graficoRendimiento = new() { Tipo = TipoGrafico.Linea, Titulo = "Rendimiento promedio por año", Maximo = 10, FormatoValor = "0.0" };

    private readonly Grafico _graficoResultados = new() { Tipo = TipoGrafico.Dona, Titulo = "Resultados", FormatoValor = "0" };

    private readonly Grafico _graficoNivel = new() { Tipo = TipoGrafico.Linea, Titulo = "Nivel al cierre de cada mes", FormatoValor = "0" };

    private readonly Grafico _graficoExperiencia = new() { Tipo = TipoGrafico.Barras, Titulo = "Experiencia ganada por mes", FormatoValor = "0" };

    private readonly Grafico _graficoLogros = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "Avance de los logros", Maximo = 100, FormatoValor = "0'%'" };

    private readonly TextBox _txtResumen = Paginas.TextoLectura();

    private readonly TextBox _txtProgresion = Paginas.TextoLectura();

    private readonly DataGridView _gridHitos = UiHelper.CrearGrid();

    private readonly DataGridView _gridEventos = UiHelper.CrearGrid();

    private readonly Label _lblRecuerdos = new()
    {
        AutoSize = true,
        Font = new Font("Segoe UI", 10f),
        Margin = new Padding(12, 10, 12, 6),
        Tag = RolTema.Texto
    };

    private string? _fichaGuardada;

    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: 128);

    private readonly NumericUpDown _numEdad = UiHelper.Numero(0, 120);

    private readonly ComboBox _cboPie = UiHelper.Combo();

    private readonly TextBox _txtPosiciones = UiHelper.Texto(maxLength: 160);

    private readonly NumericUpDown _numAltura = UiHelper.Numero(0, 250);

    private readonly NumericUpDown _numPeso = UiHelper.Numero(0, 300);

    private readonly TextBox _txtEstilo = UiHelper.Texto(maxLength: 80);

    private readonly NumericUpDown _numDorsal = UiHelper.Numero(0, 99);

    private readonly TextBox _txtObjetivos = UiHelper.Texto(multiline: true, maxLength: 320);

    private readonly TextBox _txtHistoria = UiHelper.Texto(multiline: true, maxLength: 512);

    private DatosCarrera _datos = DatosCarrera.Vacio;

    public CarreraForm(AppServices servicios)
    {
        _servicios = servicios;
        Text = "Carrera futbolística";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(900, 600);
        ClientSize = new Size(1180, 760);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        _graficoRendimiento.TextoVacio = "Califique sus partidos para ver la evolución";
        _pestanas.TabPages.Add(Paginas.Pagina("Resumen", Paginas.Tablero(
            [_kpiPartidos, _kpiGoles, _kpiAsistencias, _kpiVictorias, _kpiRendimiento, _kpiRacha],
            _graficoAnios, _graficoRendimiento, _graficoResultados, _txtResumen)));
        _pestanas.TabPages.Add(Paginas.Pagina("Progresión", Paginas.Tablero(
            [_kpiNivel, _kpiExperiencia, _kpiProximo, _kpiMomento, _kpiLogros],
            _graficoNivel, _graficoExperiencia, _graficoLogros, _txtProgresion)));
        _pestanas.TabPages.Add(CrearPaginaHitos());
        _pestanas.TabPages.Add(CrearPaginaEventos());
        _pestanas.TabPages.Add(CrearPaginaFicha());

        _lblEstado.Tag = RolTema.TextoSecundario;
        _lblEstado.Margin = new Padding(12, 6, 12, 6);
        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Carrera futbolística: evolución, nivel, hitos y ficha del jugador", 62, 34, 14f), SizeType.AutoSize, 0),
            (_pestanas, SizeType.Percent, 100),
            (_lblEstado, SizeType.AutoSize, 0)));

        KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = e.SuppressKeyPress = true;
                Close();
            }
            else if (e.KeyCode == Keys.F5 && DescartarFicha())
            {
                await CargarAsync();
            }
            else if (e.Control && e.KeyCode == Keys.N)
            {
                e.Handled = true;
                await EditarHitoAsync(null);
            }
        };
        Shown += async (_, _) => await CargarAsync();
        Tema.Cambio += AlCambiarTema;
    }

    // Las series guardan colores fijos: se vuelven a pintar con el tema nuevo.
    private void AlCambiarTema()
    {
        if (IsHandleCreated && !IsDisposed && !InvokeRequired)
        {
            MostrarGraficos(AnalisisCarrera.Calcular(_datos, DateTime.Today));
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

    private TabPage CrearPaginaHitos()
    {
        UiHelper.AgregarColumna(_gridHitos, nameof(FilaHito.Fecha), "Fecha", 80);
        UiHelper.AgregarColumna(_gridHitos, nameof(FilaHito.Tipo), "Tipo", 90);
        UiHelper.AgregarColumna(_gridHitos, nameof(FilaHito.Partido), "Partido", 180);
        UiHelper.AgregarColumna(_gridHitos, nameof(FilaHito.Nota), "Nota", 220);
        _gridHitos.VirtualMode = false;
        _gridHitos.Margin = new Padding(8);
        _gridHitos.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await EditarSeleccionadoAsync();
            }
        };
        _gridHitos.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = e.SuppressKeyPress = true;
                await EditarSeleccionadoAsync();
            }
            else if (e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                await EliminarHitoAsync();
            }
        };

        var btnNuevo = UiHelper.Boton("Nuevo hito", primario: true);
        btnNuevo.Click += async (_, _) => await EditarHitoAsync(null);
        var btnEditar = UiHelper.Boton("Editar");
        btnEditar.Click += async (_, _) => await EditarSeleccionadoAsync();
        var btnEliminar = UiHelper.Boton("Eliminar");
        btnEliminar.Click += async (_, _) => await EliminarHitoAsync();

        return Paginas.Pagina("Hitos", Paginas.Columna(
            (Paginas.Barra(btnNuevo, btnEditar, btnEliminar), SizeType.AutoSize, 0),
            (_gridHitos, SizeType.Percent, 100)));
    }

    private TabPage CrearPaginaEventos()
    {
        UiHelper.AgregarColumna(_gridEventos, nameof(EventoCarrera.FechaTexto), "Fecha", 70);
        UiHelper.AgregarColumna(_gridEventos, nameof(EventoCarrera.Titulo), "Momento", 110);
        UiHelper.AgregarColumna(_gridEventos, nameof(EventoCarrera.Detalle), "Detalle", 320);
        _gridEventos.VirtualMode = false;
        _gridEventos.Margin = new Padding(8);
        return Paginas.Pagina("Línea de tiempo", Paginas.Columna(
            (_lblRecuerdos, SizeType.AutoSize, 0),
            (_gridEventos, SizeType.Percent, 100)));
    }

    private TabPage CrearPaginaFicha()
    {
        UiHelper.CargarOpciones(_cboPie, CarreraService.PiesHabiles);
        _numAltura.DecimalPlaces = _numPeso.DecimalPlaces = 1;

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        UiHelper.AgregarFila(tabla, "Nombre", _txtNombre);
        UiHelper.AgregarFila(tabla, "Edad (0 = sin dato)", _numEdad);
        UiHelper.AgregarFila(tabla, "Pie hábil", _cboPie);
        UiHelper.AgregarFila(tabla, "Posiciones", _txtPosiciones);
        UiHelper.AgregarFila(tabla, "Altura en cm (0 = sin dato)", _numAltura);
        UiHelper.AgregarFila(tabla, "Peso en kg (0 = sin dato)", _numPeso);
        UiHelper.AgregarFila(tabla, "Estilo de juego", _txtEstilo);
        UiHelper.AgregarFila(tabla, "Dorsal favorito", _numDorsal);
        UiHelper.AgregarFila(tabla, "Objetivos", _txtObjetivos);
        UiHelper.AgregarFila(tabla, "Historia", _txtHistoria);

        var btnGuardar = UiHelper.Boton("Guardar ficha", primario: true);
        btnGuardar.Click += async (_, _) => await GuardarFichaAsync();
        return Paginas.Pagina("Ficha del jugador", Paginas.Columna(
            (UiHelper.PanelDesplazable(tabla), SizeType.Percent, 100),
            (Paginas.Barra(btnGuardar), SizeType.AutoSize, 0)));
    }

    private async Task CargarAsync(bool conFicha = true)
    {
        _lblEstado.Text = "Cargando...";
        try
        {
            ResumenCarrera resumen;
            (_datos, resumen) = await AsyncBackground.EjecutarAsync(async () =>
            {
                DatosCarrera datos = await _servicios.Carrera.ObtenerDatosAsync();
                return (datos, AnalisisCarrera.Calcular(datos, DateTime.Today));
            });
            if (IsDisposed)
            {
                return;
            }

            MostrarTextos(resumen);
            MostrarGraficos(resumen);
            MostrarListas(resumen);
            if (conFicha)
            {
                MostrarFicha();
            }
            _lblEstado.Text = $"{resumen.Totales.Partidos} partido(s) · {_datos.Hitos.Count} hito(s) · Ctrl+N agrega un hito";
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudo cargar la carrera.";
            UiHelper.MostrarError(this, ex, "cargar la carrera");
        }
    }

    private void MostrarTextos(ResumenCarrera r)
    {
        var t = r.Totales;
        _kpiPartidos.Mostrar($"{t.Partidos}", r.AniosJugando == 0 ? "sin partidos" : $"en {r.AniosJugando} año(s)");
        _kpiGoles.Mostrar($"{t.Goles}", $"{t.GolesPorPartido:0.00} por partido");
        _kpiAsistencias.Mostrar($"{t.Asistencias}", $"{t.AsistenciasPorPartido:0.00} por partido");
        _kpiVictorias.Mostrar($"{t.PorcentajeVictorias:0} %", $"{t.Victorias} de {t.ConResultado}");
        _kpiRendimiento.Mostrar(t.RendimientoPromedio > 0 ? $"{t.RendimientoPromedio:0.0}" : "—", "promedio sobre 10");
        _kpiRacha.Mostrar($"{t.MejorRachaVictorias}", $"victorias · actual {t.RachaVictoriasActual}");

        _kpiNivel.Mostrar($"{r.Nivel.Nivel}", $"etapa {r.Nivel.Etapa}");
        _kpiExperiencia.Mostrar($"{r.Nivel.Experiencia:#,0}", "puntos en total");
        _kpiProximo.Mostrar($"{r.Nivel.Progreso:0} %", $"faltan {r.Nivel.Faltan:#,0} puntos");
        _kpiMomento.Mostrar(r.Perfil.Momento is { } m ? $"{m:+0.0;-0.0;0.0}" : "—", r.Perfil.MomentoTexto);
        _kpiLogros.Mostrar($"{r.Logros.Count(l => l.Progreso >= l.Meta)}", $"de {r.Logros.Count} completados");

        var sb = new StringBuilder();
        sb.AppendLine($"PERFIL: {r.Perfil.Etiqueta}");
        sb.AppendLine($"  {r.Perfil.Descripcion}");
        sb.AppendLine();
        sb.AppendLine("SALÓN DE LA FAMA");
        sb.AppendLine($"  Mejor año: {(r.MejorAnio is { } a ? $"{a.Anio} ({a.Goles} goles, {a.Asistencias} asistencias)" : "sin datos")}");
        sb.AppendLine($"  Mejor partido: {Destacado(r.MejorPartido)}");
        sb.AppendLine($"  Partido más flojo: {Destacado(r.PeorPartido)}");
        sb.AppendLine($"  Camiseta con más victorias: {(r.MejorCamiseta is { } c
            ? $"{c.Nombre} ({c.PorcentajeVictorias:0} % en {c.ConResultado} partidos)"
            : $"se necesitan {AnalisisCarrera.MinimoPartidosCamiseta} partidos con la misma")}");
        sb.AppendLine();
        sb.AppendLine("AÑO POR AÑO");
        foreach (AnioCarrera anio in r.Anios.Reverse())
        {
            sb.AppendLine($"  {anio.Anio}: {anio.Partidos} partidos, {anio.Victorias} victorias, {anio.Goles} goles, " +
                          $"{anio.Asistencias} asistencias, rendimiento {(anio.Rendimiento is { } x ? $"{x:0.0}" : "sin calificar")}");
        }
        _txtResumen.Text = sb.ToString();

        sb.Clear();
        sb.AppendLine("ETAPAS DE SU CARRERA");
        foreach (EtapaCarrera e in r.Etapas)
        {
            sb.AppendLine($"  {e.Nombre} (nivel {e.Nivel}): {(e.Alcanzada is { } f ? $"desde el {f:dd/MM/yyyy}" : "pendiente")}");
        }
        sb.AppendLine();
        sb.AppendLine("CÓMO SE SUMA EXPERIENCIA");
        sb.AppendLine("  Cada partido: 10 · victoria: 15 · empate: 5");
        sb.AppendLine("  Cada gol: 10 · cada asistencia: 6 · más su rendimiento (1-10)");
        sb.AppendLine();
        sb.AppendLine("LOGROS");
        foreach (LogroCarrera l in r.Logros)
        {
            sb.AppendLine($"  {(l.Progreso >= l.Meta ? "✓" : "·")} {l.Nombre}: {l.Descripcion} ({Math.Min(l.Progreso, l.Meta)}/{l.Meta})");
        }
        _txtProgresion.Text = sb.ToString();
    }

    private static string Destacado(PartidoListItem? p)
        => p is null ? "sin partidos calificados" : $"{p.FechaHora:dd/MM/yyyy} · {AnalisisCarrera.Describir(p)} · rendimiento {p.Rendimiento}";

    private void MostrarGraficos(ResumenCarrera r)
    {
        var anios = r.Anios.Select(a => a.Anio.ToString()).ToList();
        _graficoAnios.Establecer(anios,
            new SerieGrafico("Goles", r.Anios.Select(a => (double)a.Goles).ToList()),
            new SerieGrafico("Asistencias", r.Anios.Select(a => (double)a.Asistencias).ToList()));
        var calificados = r.Anios.Where(a => a.Rendimiento.HasValue).ToList();
        _graficoRendimiento.Establecer(calificados.Select(a => a.Anio.ToString()).ToList(),
            new SerieGrafico("Rendimiento", calificados.Select(a => a.Rendimiento!.Value).ToList()));
        _graficoResultados.ColoresCategoria = [Tema.Exito, Grafico.PaletaSeries[2], Tema.Peligro];
        _graficoResultados.Establecer(["Victorias", "Empates", "Derrotas"],
            new SerieGrafico("Partidos", [r.Totales.Victorias, r.Totales.Empates, r.Totales.Derrotas]));

        var meses = r.Meses.Select(m => m.Nombre).ToList();
        _graficoNivel.Establecer(meses, new SerieGrafico("Nivel", r.Meses.Select(m => (double)m.Nivel).ToList()));
        _graficoExperiencia.Establecer(meses, new SerieGrafico("Experiencia", r.Meses.Select(m => (double)m.Experiencia).ToList()));
        _graficoLogros.ColoresCategoria = r.Logros.Select(l => l.Progreso >= l.Meta ? Tema.Exito : Tema.Acento).ToList();
        _graficoLogros.Establecer(r.Logros.Select(l => l.Nombre).ToList(),
            new SerieGrafico("Avance", r.Logros.Select(l => l.Porcentaje).ToList()));
    }

    private void MostrarListas(ResumenCarrera r)
    {
        var porId = _datos.Partidos.ToDictionary(p => p.Id);
        _gridHitos.DataSource = _datos.Hitos
            .Where(h => porId.ContainsKey(h.PartidoId))
            .OrderByDescending(h => porId[h.PartidoId].FechaHora)
            .Select(h => new FilaHito(h, porId[h.PartidoId].FechaTexto, h.Tipo, AnalisisCarrera.Describir(porId[h.PartidoId]), h.Nota))
            .ToList();
        _gridEventos.DataSource = r.Eventos;
        _lblRecuerdos.Text = r.Recuerdos.Count == 0
            ? "Un día como hoy: no hay partidos de otros años en esta fecha."
            : "Un día como hoy:" + string.Concat(r.Recuerdos.Take(3).Select(p =>
                $"{Environment.NewLine}  {p.FechaHora.Year}: {AnalisisCarrera.Describir(p)}"));
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.CloseReason == CloseReason.UserClosing && !e.Cancel)
        {
            e.Cancel = !DescartarFicha();
        }
    }

    /// <summary>true si no hay cambios sin guardar en la ficha o si el usuario acepta perderlos.</summary>
    private bool DescartarFicha()
        => _fichaGuardada is null || _fichaGuardada == HuellaFicha()
            || UiHelper.Confirmar(this, "La ficha del jugador tiene cambios sin guardar. ¿Desea descartarlos?");

    private string HuellaFicha() => string.Join('',
        _txtNombre.Text, _numEdad.Value, _cboPie.SelectedIndex, _txtPosiciones.Text, _numAltura.Value,
        _numPeso.Value, _txtEstilo.Text, _numDorsal.Value, _txtObjetivos.Text, _txtHistoria.Text);

    private void MostrarFicha()
    {
        CarreraIdentidad i = _datos.Identidad;
        _txtNombre.Text = i.Nombre.Length > 0 ? i.Nombre : _servicios.Sesion.Usuario?.NombreMostrar ?? "";
        _numEdad.Value = Math.Clamp(i.Edad, _numEdad.Minimum, _numEdad.Maximum);
        _cboPie.SelectedIndex = Math.Max(0, CarreraService.PiesHabiles.ToList().IndexOf(i.PieHabil));
        _txtPosiciones.Text = i.Posiciones;
        _numAltura.Value = Math.Clamp((decimal)(i.AlturaCm ?? 0), _numAltura.Minimum, _numAltura.Maximum);
        _numPeso.Value = Math.Clamp((decimal)(i.PesoKg ?? 0), _numPeso.Minimum, _numPeso.Maximum);
        _txtEstilo.Text = i.Estilo;
        _numDorsal.Value = Math.Clamp(i.Dorsal, _numDorsal.Minimum, _numDorsal.Maximum);
        _txtObjetivos.Text = i.Objetivos;
        _txtHistoria.Text = i.Historia;
        _fichaGuardada = HuellaFicha();
    }

    private async Task GuardarFichaAsync()
    {
        try
        {
            string huella = HuellaFicha();
            var i = new CarreraIdentidad
            {
                Nombre = _txtNombre.Text,
                Edad = (int)_numEdad.Value,
                PieHabil = _cboPie.SelectedItem as string ?? "",
                Posiciones = _txtPosiciones.Text,
                AlturaCm = _numAltura.Value == 0 ? null : (double)_numAltura.Value,
                PesoKg = _numPeso.Value == 0 ? null : (double)_numPeso.Value,
                Estilo = _txtEstilo.Text,
                Dorsal = (int)_numDorsal.Value,
                Objetivos = _txtObjetivos.Text,
                Historia = _txtHistoria.Text
            };
            await AsyncBackground.EjecutarAsync(() => _servicios.Carrera.GuardarIdentidadAsync(i));
            if (!IsDisposed)
            {
                _fichaGuardada = huella;
                _lblEstado.Text = "Ficha guardada.";
            }
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar la ficha");
        }
    }

    private HitoCarrera? Seleccionado => (_gridHitos.CurrentRow?.DataBoundItem as FilaHito)?.Hito;

    private async Task EditarSeleccionadoAsync()
    {
        if (Seleccionado is { } hito)
        {
            await EditarHitoAsync(hito);
        }
    }

    private async Task EditarHitoAsync(HitoCarrera? hito)
    {
        if (_datos.Partidos.Count == 0)
        {
            UiHelper.Informar(this, "Registre primero un partido para marcarlo como hito.");
            return;
        }

        using var editor = new HitoEditForm(_servicios, _datos.Partidos, hito);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            // La ficha no se recarga: puede tener cambios sin guardar.
            await CargarAsync(conFicha: false);
        }
    }

    private async Task EliminarHitoAsync()
    {
        if (Seleccionado is not { } hito
            || !UiHelper.Confirmar(this, $"¿Desea eliminar el hito \"{hito.Tipo}\"? El partido no se borra."))
        {
            return;
        }

        try
        {
            await AsyncBackground.EjecutarAsync(() => _servicios.Carrera.EliminarHitoAsync(hito.Id));
            await CargarAsync(conFicha: false);
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar el hito");
        }
    }
}