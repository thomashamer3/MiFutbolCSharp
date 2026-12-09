using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Domain.Quimica;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Quimica;

/// <summary>
/// Química entre jugadores (analisis.c de MiFutbolC, opción 13): estadísticas de cada compañero
/// por partido y la mejor combinación de jugadores.
/// </summary>
public sealed class QuimicaForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly DataGridView _grid;

    private readonly Label _lblMejor = new()
    {
        AutoSize = true,
        MaximumSize = new Size(1100, 0),
        Font = new Font("Segoe UI Semibold", 10f),
        Margin = new Padding(12, 8, 12, 8),
        Tag = RolTema.Acento
    };

    private readonly Label _lblEstado = UiHelper.Etiqueta("Cargando...");

    private List<EstadisticaQuimica> _filas = [];

    private List<PartidoListItem> _partidos = [];

    public QuimicaForm(AppServices servicios)
    {
        _servicios = servicios;
        Text = "Química de jugadores";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(900, 560);
        ClientSize = new Size(1100, 680);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        _grid = Grillas.Crear(EditarAsync, EliminarAsync);
        UiHelper.AgregarColumna(_grid, nameof(EstadisticaQuimica.PartidoId), "Partido", 55);
        UiHelper.AgregarColumna(_grid, nameof(EstadisticaQuimica.FechaTexto), "Fecha", 110);
        UiHelper.AgregarColumna(_grid, nameof(EstadisticaQuimica.Jugador), "Compañero", 140);
        UiHelper.AgregarColumna(_grid, nameof(EstadisticaQuimica.Posicion), "Posición", 100);
        UiHelper.AgregarColumna(_grid, nameof(EstadisticaQuimica.Goles), "Goles", 50);
        UiHelper.AgregarColumna(_grid, nameof(EstadisticaQuimica.AsistenciasAlUsuario), "Te asistió", 70);
        UiHelper.AgregarColumna(_grid, nameof(EstadisticaQuimica.AsistenciasDelUsuario), "Le asististe", 75);
        UiHelper.AgregarColumna(_grid, nameof(EstadisticaQuimica.Rating), "Rating", 55);
        UiHelper.AgregarColumna(_grid, nameof(EstadisticaQuimica.Comentario), "Comentario", 220);

        _lblEstado.Tag = RolTema.TextoSecundario;
        _lblEstado.Margin = new Padding(12, 6, 12, 6);
        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Química entre jugadores", 62, 34, 14f), SizeType.AutoSize, 0),
            (Paginas.Barra(
                Grillas.Boton("Nueva", () => AbrirAsync(null), primario: true),
                Grillas.Boton("Editar", EditarAsync),
                Grillas.Boton("Eliminar", EliminarAsync),
                Grillas.Boton("Actualizar", CargarAsync)), SizeType.AutoSize, 0),
            (_lblMejor, SizeType.AutoSize, 0),
            (_grid, SizeType.Percent, 100),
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
        Shown += async (_, _) => await CargarAsync();
    }

    private async Task CargarAsync()
    {
        _lblEstado.Text = "Cargando...";
        try
        {
            string usuario = _servicios.Sesion.NombreMostrar;
            DuplaResumen? mejor;
            (_filas, _partidos, mejor) = await AsyncBackground.EjecutarAsync(async () =>
                (await _servicios.Quimica.ObtenerTodasAsync(), await _servicios.Partidos.ObtenerTodosAsync(),
                 await _servicios.Quimica.MejorDuplaAsync(usuario)));
            if (IsDisposed)
            {
                return;
            }

            Grillas.Mostrar(_grid, _filas, f => f.Id);
            _lblMejor.Text = mejor is null
                ? "Mejor combinación: sin datos (asigne equipos a partidos o cargue estadísticas de compañeros)."
                : $"Mejor combinación: {mejor.JugadorA} + {mejor.JugadorB} · {mejor.Victorias} V / {mejor.Derrotas} D / {mejor.Empates} E · winrate {mejor.Winrate:0.0}%";
            _lblEstado.Text = $"{_filas.Count} estadística(s)";
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudieron cargar las estadísticas.";
            UiHelper.MostrarError(this, ex, "cargar la química de jugadores");
        }
    }

    private Task EditarAsync() => Grillas.Seleccionado<EstadisticaQuimica>(_grid) is { } q ? AbrirAsync(q) : Task.CompletedTask;

    private async Task AbrirAsync(EstadisticaQuimica? estadistica)
    {
        if (_partidos.Count == 0)
        {
            UiHelper.Informar(this, "Registre al menos un partido para cargar estadísticas de compañeros.");
            return;
        }

        using var editor = new QuimicaEditForm(_servicios, _partidos, estadistica);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }

    private async Task EliminarAsync()
    {
        if (Grillas.Seleccionado<EstadisticaQuimica>(_grid) is not { } q
            || !UiHelper.Confirmar(this, $"¿Desea eliminar la estadística de \"{q.Jugador}\"?"))
        {
            return;
        }

        try
        {
            await AsyncBackground.EjecutarAsync(() => _servicios.Quimica.EliminarAsync(q.Id));
            await CargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar la estadística");
        }
    }
}
