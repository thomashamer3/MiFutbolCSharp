using MiFutbolC.Domain.Amigos;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Amigos;

/// <summary>
/// Ranking de amigos (opción 23 de MiFutbolC): tabla con el usuario incluido, gráfico del criterio
/// elegido y comparación del usuario con el amigo seleccionado.
/// </summary>
public sealed class AmigosForm : ListFormBase
{
    private const int BarrasGrafico = 12;

    private readonly ComboBox _cboCriterio = UiHelper.Combo();

    private readonly Grafico _graficoRanking = new()
    {
        Tipo = TipoGrafico.BarrasHorizontales,
        TextoVacio = "Agregue amigos o registre partidos para ver el ranking"
    };

    private readonly Grafico _graficoComparacion = new()
    {
        Tipo = TipoGrafico.Barras,
        Titulo = "Comparar conmigo",
        FormatoValor = "0.##"
    };

    private IReadOnlyList<FilaRanking> _ranking = [];

    private IReadOnlyList<FilaRanking> _lista = [];

    public AmigosForm(AppServices servicios) : base(servicios, "Ranking de amigos")
    {
        MinimumSize = new Size(1080, 640);
        ClientSize = new Size(1180, 700);
        LblEstado.AutoSize = true;
        AgregarBoton("Nuevo", async (_, _) => await CrearAsync());
        AgregarBoton("Editar", async (_, _) => { if (IdSeleccionado is long id) await EditarAsync(id); });
        AgregarBoton("Eliminar", async (_, _) => { if (IdSeleccionado is long id) await EliminarAsync(id); });
        AgregarSeparador();
        AgregarBoton("Exportar CSV", async (_, _) => await ExportarAsync("ranking_amigos"));
        _cboCriterio.Width = 160;

        // La grilla de la base comparte su fila con los dos gráficos.
        var raiz = (TableLayoutPanel)Grid.Parent!;
        TableLayoutPanelCellPosition celda = raiz.GetCellPosition(Grid);
        raiz.Controls.Remove(Grid);
        _graficoRanking.Margin = new Padding(8, 8, 8, 4);
        _graficoComparacion.Margin = new Padding(8, 4, 8, 8);
        TableLayoutPanel graficos = Paginas.Columna(
            (_graficoRanking, SizeType.Percent, 55), (_graficoComparacion, SizeType.Percent, 45));
        graficos.Margin = Padding.Empty;
        Grid.Margin = new Padding(8);
        var contenido = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        contenido.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        contenido.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        contenido.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        contenido.Controls.Add(Grid, 0, 0);
        contenido.Controls.Add(graficos, 1, 0);
        raiz.Controls.Add(contenido, celda.Column, celda.Row);

        Grid.SelectionChanged += (_, _) => MostrarComparacion();
        Grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < _lista.Count && e.CellStyle is not null && _lista[e.RowIndex].EsUsuario)
            {
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = Tema.Exito;
            }
        };
        Tema.Cambio += MostrarGraficos;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Tema.Cambio -= MostrarGraficos;
        }
        base.Dispose(disposing);
    }

    protected override void CrearColumnas()
    {
        UiHelper.AgregarColumna(Grid, nameof(FilaRanking.Puesto), "#", 40);
        UiHelper.AgregarColumna(Grid, nameof(FilaRanking.Nombre), "Nombre", 160);
        UiHelper.AgregarColumna(Grid, nameof(FilaRanking.Posicion), "Posición", 100);
        UiHelper.AgregarColumna(Grid, nameof(FilaRanking.Partidos), "Partidos", 72);
        UiHelper.AgregarColumna(Grid, nameof(FilaRanking.Goles), "Goles", 60);
        UiHelper.AgregarColumna(Grid, nameof(FilaRanking.Asistencias), "Asist.", 60);
        UiHelper.AgregarColumna(Grid, nameof(FilaRanking.Promedio), "Goles/part.", 84, "0.00");
        UiHelper.AgregarColumna(Grid, nameof(FilaRanking.MejorRendimientoTexto), "Mejor rend.", 84);
        UiHelper.AgregarColumna(Grid, nameof(FilaRanking.Notas), "Notas", 120);
    }

    protected override void CrearFiltros()
    {
        UiHelper.CargarComboEnum(_cboCriterio, EnumHelper.Opciones<CriterioRanking>());
        _cboCriterio.SelectedIndexChanged += (_, _) => ProgramarRecarga();
        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Ordenar por:", _cboCriterio));
    }

    private CriterioRanking Criterio
        => _cboCriterio.SelectedItem is EnumOption<CriterioRanking> o ? o.Valor : CriterioRanking.Goles;

    protected override async Task CargarAsync()
    {
        CriterioRanking criterio = Criterio;
        string nombre = Servicios.Sesion.Iniciada ? Servicios.Sesion.NombreMostrar : "";
        string buscar = TxtBuscar.Text.Trim();
        var ranking = await EnSegundoPlano(() => Servicios.Amigos.ObtenerRankingAsync(nombre, criterio));

        // El puesto se conserva aunque la búsqueda oculte filas.
        _ranking = ranking;
        _lista = ranking
            .Where(f => buscar.Length == 0
                || f.Nombre.Contains(buscar, StringComparison.CurrentCultureIgnoreCase)
                || f.Posicion.Contains(buscar, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
        MostrarLista(_lista);
        MostrarGraficos();
        FilaRanking? usted = ranking.FirstOrDefault(f => f.EsUsuario);
        MensajeEstado = $"{ranking.Count(f => !f.EsUsuario)} amigo(s)"
            + (usted is null ? " · registre un partido para entrar en el ranking" : $" · su puesto: {usted.Puesto} de {ranking.Count}");
    }

    protected override Task CrearAsync() => AbrirEditorAsync(null);

    protected override Task EditarAsync(long id)
    {
        if (id == 0)
        {
            UiHelper.Informar(this, "Su fila se calcula con sus partidos: no se edita ni se elimina desde aquí.");
            return Task.CompletedTask;
        }
        return AbrirEditorAsync(id);
    }

    protected override async Task EliminarAsync(long id)
    {
        if (id == 0)
        {
            await EditarAsync(id);
            return;
        }

        FilaRanking? amigo = _lista.FirstOrDefault(f => f.Id == id);
        if (amigo is null || !UiHelper.Confirmar(this, $"¿Eliminar definitivamente a \"{amigo.Nombre}\" del ranking?"))
        {
            return;
        }

        try
        {
            await Servicios.Amigos.EliminarAsync(id);
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar el amigo");
        }
    }

    private async Task AbrirEditorAsync(long? id)
    {
        using var formulario = new AmigoEditForm(Servicios, id);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await RecargarAsync();
        }
    }

    private void MostrarGraficos()
    {
        if (IsDisposed || InvokeRequired)
        {
            return;
        }

        CriterioRanking criterio = Criterio;
        // Se dibujan los primeros puestos y siempre el usuario; la tabla tiene la lista completa.
        var visibles = _ranking.Where(f => f.Puesto <= BarrasGrafico || f.EsUsuario).ToList();
        _graficoRanking.Titulo = $"Ranking por {criterio.Descripcion().ToLowerInvariant()}";
        _graficoRanking.FormatoValor = criterio == CriterioRanking.Promedio ? "0.00" : "0";
        _graficoRanking.ColoresCategoria = visibles.Select(f => f.EsUsuario ? Tema.Exito : Tema.Acento).ToList();
        _graficoRanking.Establecer(
            visibles.Select(f => $"{f.Puesto}. {f.Nombre}").ToList(),
            new SerieGrafico(criterio.Descripcion(), visibles.Select(f => f.Valor(criterio)).ToList()));
        MostrarComparacion();
    }

    private void MostrarComparacion()
    {
        FilaRanking? usted = _ranking.FirstOrDefault(f => f.EsUsuario);
        FilaRanking? amigo = IdSeleccionado is long id ? _lista.FirstOrDefault(f => f.Id == id) : null;
        if (usted is null || amigo is null || amigo.EsUsuario)
        {
            _graficoComparacion.TextoVacio = usted is null ? "Registre un partido para compararse" : "Elija un amigo en la tabla";
            _graficoComparacion.Establecer([]);
            return;
        }

        SerieGrafico Serie(FilaRanking f, string nombre, Color color)
            => new(nombre, [f.Goles, f.Asistencias, f.Partidos, f.Promedio, f.MejorRendimiento], color);
        _graficoComparacion.Establecer(
            ["Goles", "Asistencias", "Partidos", "Goles/part.", "Mejor rend."],
            Serie(usted, "Usted", Tema.Exito),
            Serie(amigo, amigo.Nombre, Tema.Acento));
    }
}
