using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Partidos;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Calendario;

/// <summary>Calendario mensual de partidos y lesiones con el detalle del día seleccionado.</summary>
public sealed class CalendarioForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly CalendarioMes _calendario = new() { Dock = DockStyle.Fill, Margin = new Padding(8) };

    private readonly Label _lblMes = new()
    {
        AutoSize = true,
        Font = new Font("Segoe UI Semibold", 13f),
        Margin = new Padding(12, 6, 12, 0),
        Tag = RolTema.Texto
    };

    private readonly Label _lblDia = UiHelper.Separador("");

    private readonly Label _lblResumen = UiHelper.Etiqueta("—");

    private readonly DataGridView _gridPartidos = UiHelper.CrearGrid();

    private readonly DataGridView _gridLesiones = UiHelper.CrearGrid();

    // Cada carga toma un número; las respuestas de cargas anteriores se descartan.
    private int _versionCarga;

    public CalendarioForm(AppServices servicios)
    {
        _servicios = servicios;

        Text = "Calendario";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;
        MinimumSize = new Size(760, 520);
        ClientSize = new Size(1040, 680);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        _gridPartidos.VirtualMode = false;
        UiHelper.AgregarColumna(_gridPartidos, nameof(PartidoListItem.FechaHora), "Hora", 45, "HH:mm");
        UiHelper.AgregarColumna(_gridPartidos, nameof(PartidoListItem.TipoTexto), "Tipo", 70);
        UiHelper.AgregarColumna(_gridPartidos, nameof(PartidoListItem.Cancha), "Cancha", 90);
        UiHelper.AgregarColumna(_gridPartidos, nameof(PartidoListItem.Rival), "Rival", 90);
        UiHelper.AgregarColumna(_gridPartidos, nameof(PartidoListItem.Goles), "Goles", 45);
        UiHelper.AgregarColumna(_gridPartidos, nameof(PartidoListItem.ResultadoTexto), "Resultado", 70);
        _gridPartidos.AccessibleName = "Partidos del día";
        _gridPartidos.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await EditarPartidoAsync();
            }
        };

        _gridLesiones.VirtualMode = false;
        UiHelper.AgregarColumna(_gridLesiones, nameof(LesionListItem.Tipo), "Tipo", 90);
        UiHelper.AgregarColumna(_gridLesiones, nameof(LesionListItem.EstadoTexto), "Estado", 80);
        UiHelper.AgregarColumna(_gridLesiones, nameof(LesionListItem.Descripcion), "Descripción", 130);
        _gridLesiones.AccessibleName = "Lesiones del día";

        _calendario.DiaSeleccionado += (_, _) => MostrarDia();
        _calendario.MesCambiado += async (_, _) => await CargarAsync();
        _calendario.DiaActivado += async (_, _) => await EditarPartidoAsync();

        var btnAnterior = UiHelper.Boton("◀ Mes anterior");
        var btnSiguiente = UiHelper.Boton("Mes siguiente ▶");
        var btnHoy = UiHelper.Boton("Hoy", primario: true);
        btnAnterior.Click += (_, _) => _calendario.Seleccionar(_calendario.Seleccionado.AddMonths(-1));
        btnSiguiente.Click += (_, _) => _calendario.Seleccionar(_calendario.Seleccionado.AddMonths(1));
        btnHoy.Click += (_, _) => _calendario.Seleccionar(DateTime.Today);
        var barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Padding = new Padding(8, 6, 8, 2),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        barra.Controls.AddRange([btnAnterior, _lblMes, btnSiguiente, btnHoy]);

        var detalle = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7,
            Padding = new Padding(8, 0, 8, 8),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        detalle.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detalle.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        detalle.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detalle.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        detalle.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        // Tamaño fijo de dos líneas: el texto cambia tras la carga asíncrona y la tabla no
        // volvía a medir el label (quedaba recortado en "Partidos: N ·").
        detalle.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        detalle.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _lblResumen.AutoSize = false;
        _lblResumen.Size = new Size(360, 36);
        _lblResumen.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        detalle.Controls.Add(_lblDia, 0, 0);
        detalle.Controls.Add(_gridPartidos, 0, 1);
        detalle.Controls.Add(UiHelper.Separador("Lesiones"), 0, 2);
        detalle.Controls.Add(_gridLesiones, 0, 3);
        detalle.Controls.Add(UiHelper.Separador("Resumen del mes"), 0, 4);
        detalle.Controls.Add(_lblResumen, 0, 5);
        var leyenda = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 8, 0, 0),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        // Cada etiqueta toma el color de su rol, igual que los puntos del calendario.
        foreach (var (texto, rol) in new[]
        {
            ("● Victoria", RolTema.Exito), ("● Empate", RolTema.TextoSecundario),
            ("● Derrota", RolTema.Peligro), ("● Sin definir", RolTema.Acento), ("◥ Lesión", RolTema.Peligro)
        })
        {
            leyenda.Controls.Add(new Label { Text = texto, AutoSize = true, Margin = new Padding(3, 0, 6, 2), Tag = rol });
        }
        leyenda.Controls.Add(new Label
        {
            Text = "Flechas y RePág/AvPág para moverse; Enter o doble clic abre el partido.",
            AutoSize = true,
            MaximumSize = new Size(360, 0),
            Margin = new Padding(3, 4, 3, 0),
            Tag = RolTema.TextoSecundario
        });
        leyenda.SetFlowBreak(leyenda.Controls[^2], true);
        detalle.Controls.Add(leyenda, 0, 6);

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
        contenido.Controls.Add(_calendario, 0, 0);
        contenido.Controls.Add(detalle, 1, 0);

        var btnCerrar = UiHelper.Boton("Cerrar");
        btnCerrar.DialogResult = DialogResult.Cancel;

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
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(AppBrand.CrearEncabezado("Calendario de partidos y lesiones", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(barra, 0, 1);
        raiz.Controls.Add(contenido, 0, 2);
        raiz.Controls.Add(UiHelper.PanelAcciones(new Label(), btnCerrar), 0, 3);
        Controls.Add(raiz);

        CancelButton = btnCerrar;
        MostrarDia();
        Shown += async (_, _) =>
        {
            _calendario.Focus();
            await CargarAsync();
        };
    }

    private async Task CargarAsync()
    {
        int version = ++_versionCarga;
        DateTime mes = _calendario.Mes;
        _lblMes.Text = CalendarioModelo.TituloMes(mes);
        _lblResumen.Text = "Cargando…";

        // Se carga la cuadrícula completa (6 semanas) para ver también los días de meses vecinos.
        DateTime desde = CalendarioModelo.PrimerDiaVisible(mes);
        DateTime hasta = desde.AddDays(CalendarioModelo.DiasVisibles - 1);
        try
        {
            var (partidos, lesiones) = await AsyncBackground.EjecutarAsync(async () =>
            {
                var p = await _servicios.Partidos.ObtenerListaAsync(
                    new PartidoFiltro { Desde = desde, Hasta = hasta, OrdenAscendente = true });
                // shortcut: el repositorio de lesiones no filtra por fecha; se filtra en memoria. Agregar filtro si crecen mucho.
                var l = (await _servicios.Lesiones.ObtenerListaAsync())
                    .Where(x => x.Fecha.Date >= desde && x.Fecha.Date <= hasta)
                    .ToList();
                return (p, l);
            });
            if (IsDisposed || version != _versionCarga)
            {
                return;
            }

            _calendario.EstablecerDatos(partidos, lesiones);
            _lblResumen.Text = CalendarioModelo.Resumir(partidos, mes).ToString();
            MostrarDia();
        }
        catch (Exception ex)
        {
            if (!IsDisposed && version == _versionCarga)
            {
                _lblResumen.Text = "No se pudo cargar el mes.";
                UiHelper.MostrarError(this, ex, "cargar el calendario");
            }
        }
    }

    private void MostrarDia()
    {
        DateTime dia = _calendario.Seleccionado;
        _lblMes.Text = CalendarioModelo.TituloMes(_calendario.Mes);
        _lblDia.Text = CalendarioModelo.TituloDia(dia);
        _gridPartidos.DataSource = _calendario.PartidosDe(dia).ToList();
        _gridLesiones.DataSource = _calendario.LesionesDe(dia).ToList();
    }

    private async Task EditarPartidoAsync()
    {
        var partido = _gridPartidos.CurrentRow?.DataBoundItem as PartidoListItem
            ?? _calendario.PartidosDe(_calendario.Seleccionado).FirstOrDefault();
        if (partido is null)
        {
            return;
        }

        using var editor = new PartidoEditForm(_servicios, partido.Id);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            await CargarAsync();
        }
    }
}
