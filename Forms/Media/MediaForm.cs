using MiFutbolC.Domain;
using MiFutbolC.Domain.Carrera;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Text;
using MediaItem = MiFutbolC.Domain.Entities.Media;

namespace MiFutbolC.Forms.Media;

/// <summary>
/// Referencias multimedia (media.c de MiFutbolC, opción 20): videos, fotos, artículos y audios
/// asociados a partidos, camisetas, canchas o botines, con vista previa de las fotos.
/// </summary>
public sealed class MediaForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly TemaTabControl _pestanas = new() { Dock = DockStyle.Fill };

    private readonly DataGridView _grid;

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly ComboBox _cboEntidad = UiHelper.Combo();

    private readonly TextBox _txtBuscar = new()
    {
        Width = 170,
        MaxLength = 100,
        PlaceholderText = "Buscar...",
        Font = new Font("Segoe UI", 9f),
        Tag = RolTema.Campo
    };

    private readonly PictureBox _imagen = new() { SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(8) };

    private readonly TextBox _txtDetalle = Paginas.TextoLectura();

    private readonly Label _lblEstado = UiHelper.Etiqueta("Cargando...");

    private readonly TarjetaKpi _kpiTotal = new("Referencias");

    private readonly TarjetaKpi _kpiWeb = new("En la web", () => Grafico.PaletaSeries[1]);

    private readonly TarjetaKpi _kpiArchivos = new("Archivos locales", () => Grafico.PaletaSeries[2]);

    private readonly TarjetaKpi _kpiAsociadas = new("Asociadas", () => Grafico.PaletaSeries[3]);

    private readonly TarjetaKpi _kpiNoDisponibles = new("No disponibles", () => Tema.Peligro);

    private readonly Grafico _graficoTipos = new() { Tipo = TipoGrafico.Dona, Titulo = "Referencias por tipo", FormatoValor = "0" };

    private readonly Grafico _graficoEntidades = new() { Tipo = TipoGrafico.BarrasHorizontales, Titulo = "A qué están asociadas", FormatoValor = "0" };

    private readonly Grafico _graficoMeses = new() { Tipo = TipoGrafico.Barras, Titulo = "Agregadas por mes", FormatoValor = "0" };

    private readonly TextBox _txtResumen = Paginas.TextoLectura();

    private List<MediaItem> _lista = [];

    public MediaForm(AppServices servicios)
    {
        _servicios = servicios;
        Text = "Referencias multimedia";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(1140, 720);
        ClientSize = new Size(1180, 760);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        _grid = Grillas.Crear(AbrirReferenciaAsync, EliminarAsync);
        _pestanas.TabPages.Add(CrearPaginaLista());
        _pestanas.TabPages.Add(Paginas.Pagina("Resumen", Paginas.Tablero(
            [_kpiTotal, _kpiWeb, _kpiArchivos, _kpiAsociadas, _kpiNoDisponibles],
            _graficoTipos, _graficoEntidades, _graficoMeses, _txtResumen)));

        _lblEstado.Tag = RolTema.TextoSecundario;
        _lblEstado.Margin = new Padding(12, 6, 12, 6);
        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Referencias multimedia", 62, 34, 14f), SizeType.AutoSize, 0),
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
                await EditarAsync(null);
            }
        };
        _grid.SelectionChanged += async (_, _) => await MostrarDetalleAsync();
        Shown += async (_, _) => await CargarAsync();
    }

    private MediaItem? Seleccionada => Grillas.Seleccionado<MediaItem>(_grid);

    private TabPage CrearPaginaLista()
    {
        UiHelper.AgregarColumna(_grid, nameof(MediaItem.FechaTexto), "Agregada", 75);
        UiHelper.AgregarColumna(_grid, nameof(MediaItem.TipoTexto), "Tipo", 60);
        UiHelper.AgregarColumna(_grid, nameof(MediaItem.Titulo), "Título", 180);
        UiHelper.AgregarColumna(_grid, nameof(MediaItem.AsociadoTexto), "Asociada a", 160);
        UiHelper.AgregarColumna(_grid, nameof(MediaItem.Origen), "Origen", 85);
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.CellStyle is not null
                && _grid.Rows[e.RowIndex].DataBoundItem is MediaItem { Origen: MediaService.OrigenNoDisponible })
            {
                e.CellStyle.ForeColor = Tema.Peligro;
            }
        };

        var tipos = EnumHelper.Opciones<TipoMedia>().Select(o => new FiltroOpcion<TipoMedia>(o.Valor, o.Texto));
        UiHelper.CargarOpciones(_cboTipo, tipos.Prepend(new(null, "Todos")));
        var entidades = EnumHelper.Opciones<EntidadMedia>().Select(o => new FiltroOpcion<EntidadMedia>(o.Valor, o.Texto));
        UiHelper.CargarOpciones(_cboEntidad, entidades.Prepend(new(null, "Todo")));
        _cboTipo.Width = 100;
        _cboEntidad.Width = 150;
        _cboTipo.SelectedIndexChanged += (_, _) => MostrarLista();
        _cboEntidad.SelectedIndexChanged += (_, _) => MostrarLista();
        _txtBuscar.TextChanged += (_, _) => MostrarLista();

        _txtDetalle.Margin = new Padding(8);
        var cuerpo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
        cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cuerpo.Controls.Add(_grid, 0, 0);
        cuerpo.Controls.Add(Paginas.Columna(
            (_imagen, SizeType.Percent, 55), (_txtDetalle, SizeType.Percent, 45)), 1, 0);

        return Paginas.Pagina("Referencias", Paginas.Columna(
            (Paginas.Barra(
                Grillas.Boton("Nueva", () => EditarAsync(null), primario: true),
                Grillas.Boton("Abrir", AbrirReferenciaAsync),
                Grillas.Boton("Editar", () => Seleccionada is { } m ? EditarAsync(m) : Task.CompletedTask),
                Grillas.Boton("Eliminar", EliminarAsync),
                Grillas.Boton("Exportar CSV", ExportarAsync),
                UiHelper.CampoFiltro("Tipo:", _cboTipo),
                UiHelper.CampoFiltro("Asociada a:", _cboEntidad),
                UiHelper.CampoFiltro("Buscar:", _txtBuscar)), SizeType.AutoSize, 0),
            (cuerpo, SizeType.Percent, 100)));
    }

    private async Task CargarAsync()
    {
        _lblEstado.Text = "Cargando...";
        try
        {
            _lista = await AsyncBackground.EjecutarAsync(() => _servicios.Media.ObtenerTodasAsync());
            if (IsDisposed)
            {
                return;
            }

            MostrarLista();
            MostrarResumen();
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudieron cargar las referencias.";
            UiHelper.MostrarError(this, ex, "cargar las referencias");
        }
    }

    private void MostrarLista()
    {
        var filas = MediaService.Filtrar(_lista,
            (_cboTipo.SelectedItem as FiltroOpcion<TipoMedia>)?.Valor,
            (_cboEntidad.SelectedItem as FiltroOpcion<EntidadMedia>)?.Valor,
            _txtBuscar.Text);
        Grillas.Mostrar(_grid, filas, m => m.Id);
        _ = MostrarDetalleAsync();
        _lblEstado.Text = $"{filas.Count} referencia(s) · doble clic o Enter abre";
    }

    private async Task MostrarDetalleAsync()
    {
        MediaItem? m = Seleccionada;
        _txtDetalle.Text = m is null ? "" : string.Join(Environment.NewLine + Environment.NewLine,
            new[] { m.Titulo, m.AsociadoTexto, m.Url.Length > 0 ? m.Url : "(sin dirección)", m.Descripcion }.Where(t => t.Length > 0));
        CambiarImagen(null);
        if (m is not { Origen: MediaService.OrigenArchivo } || !ReferenciaExterna.EsImagenLocal(m.Url))
        {
            return;
        }

        Bitmap? imagen = null;
        try
        {
            imagen = await AsyncBackground.EjecutarAsync(() => Task.FromResult(LeerImagen(m.Url)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
            or OutOfMemoryException or ValidationException or System.Runtime.InteropServices.ExternalException)
        {
            // GDI+ no lee webp ni heic, y un archivo puede estar dañado: la referencia se abre igual, sin vista previa.
        }

        if (IsDisposed || Seleccionada?.Id != m.Id)
        {
            imagen?.Dispose();
            return;
        }
        CambiarImagen(imagen);
    }

    // Se copia para no dejar bloqueado el archivo y se achica para no retener una foto de 40 megapíxeles.
    private static Bitmap LeerImagen(string ruta)
    {
        using Stream archivo = File.OpenRead(ReferenciaExterna.Validar(ruta));
        using Image original = Image.FromStream(archivo);
        double escala = Math.Min(1, 900.0 / Math.Max(original.Width, original.Height));
        return new Bitmap(original, Math.Max(1, (int)(original.Width * escala)), Math.Max(1, (int)(original.Height * escala)));
    }

    private void CambiarImagen(Bitmap? imagen)
    {
        Image? anterior = _imagen.Image;
        _imagen.Image = imagen;
        anterior?.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            CambiarImagen(null);
        }

        base.Dispose(disposing);
    }

    private void MostrarResumen()
    {
        ResumenMedia r = MediaService.Resumir(_lista, DateTime.Today);
        _kpiTotal.Mostrar($"{r.Cantidad}", "guardadas");
        _kpiWeb.Mostrar($"{r.Web}", "direcciones");
        _kpiArchivos.Mostrar($"{r.Archivos}", "en este equipo");
        _kpiAsociadas.Mostrar($"{r.Asociadas}", $"de {r.Cantidad}");
        _kpiNoDisponibles.Mostrar($"{r.NoDisponibles}", "no se encuentran");

        static void Grafica(Grafico g, IReadOnlyList<(string Nombre, int Cantidad)> datos)
            => g.Establecer(datos.Select(d => d.Nombre).ToList(),
                new SerieGrafico("Referencias", datos.Select(d => (double)d.Cantidad).ToList()));
        Grafica(_graficoTipos, r.PorTipo);
        Grafica(_graficoEntidades, r.PorEntidad);
        Grafica(_graficoMeses, r.Cantidad == 0 ? [] : r.PorMes);

        var sb = new StringBuilder();
        sb.AppendLine("ÚLTIMAS REFERENCIAS");
        foreach (MediaItem m in _lista.Take(8))
        {
            sb.AppendLine($"  {m.FechaTexto} · {m.TipoTexto} · {m.Titulo}");
        }
        if (_lista.Count == 0)
        {
            sb.AppendLine("  (sin referencias)");
        }
        _txtResumen.Text = sb.ToString();
    }

    private async Task AbrirReferenciaAsync()
    {
        if (Seleccionada is not { } m)
        {
            return;
        }

        if (m.Url.Length == 0)
        {
            UiHelper.Informar(this, "La referencia no tiene dirección ni archivo. Edítela para agregarlo.");
            return;
        }

        try
        {
            await AsyncBackground.EjecutarAsync(() =>
            {
                ReferenciaExterna.Abrir(m.Url);
                return Task.CompletedTask;
            });
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "abrir la referencia");
        }
    }

    private async Task EditarAsync(MediaItem? media)
    {
        try
        {
            var entidades = await AsyncBackground.EjecutarAsync(ObtenerEntidadesAsync);
            using var editor = new MediaEditForm(_servicios, entidades, media);
            if (editor.ShowDialog(this) == DialogResult.OK)
            {
                await CargarAsync();
            }
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "abrir el editor");
        }
    }

    private async Task<Dictionary<EntidadMedia, List<OpcionEntidad>>> ObtenerEntidadesAsync() => new()
    {
        [EntidadMedia.Partido] = (await _servicios.Partidos.ObtenerTodosAsync())
            .Select(p => new OpcionEntidad(p.Id, $"{p.FechaTexto} · {AnalisisCarrera.Describir(p)}")).ToList(),
        [EntidadMedia.Camiseta] = (await _servicios.Camisetas.ObtenerTodasAsync(incluirInactivas: true))
            .Select(c => new OpcionEntidad(c.Id, c.Nombre)).ToList(),
        [EntidadMedia.Cancha] = (await _servicios.Canchas.ObtenerTodasAsync())
            .Select(c => new OpcionEntidad(c.Id, c.Nombre)).ToList(),
        [EntidadMedia.Botin] = (await _servicios.Botines.ObtenerTodosAsync())
            .Select(b => new OpcionEntidad(b.Id, b.Nombre)).ToList()
    };

    private async Task EliminarAsync()
    {
        if (Seleccionada is not { } m
            || !UiHelper.Confirmar(this, $"¿Desea eliminar la referencia \"{m.Titulo}\"? El archivo no se borra."))
        {
            return;
        }

        try
        {
            await AsyncBackground.EjecutarAsync(() => _servicios.Media.EliminarAsync(m.Id));
            await CargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar la referencia");
        }
    }

    private async Task ExportarAsync()
    {
        try
        {
            if (_grid.Rows.Count == 0)
            {
                UiHelper.Informar(this, "No hay referencias para exportar.");
                return;
            }

            await CsvExporter.ExportarDataGridViewAsync(_grid, "multimedia", this);
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "exportar las referencias");
        }
    }
}