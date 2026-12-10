using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Estadisticas;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Ajustes;
using MiFutbolC.Forms.Amigos;
using MiFutbolC.Forms.Backups;
using MiFutbolC.Forms.Bienestar;
using MiFutbolC.Forms.Botines;
using MiFutbolC.Forms.Calendario;
using MiFutbolC.Forms.Camisetas;
using MiFutbolC.Forms.Canchas;
using MiFutbolC.Forms.Carrera;
using MiFutbolC.Forms.Colecciones;
using MiFutbolC.Forms.Equipos;
using MiFutbolC.Forms.Estadisticas;
using MiFutbolC.Forms.Finanzas;
using MiFutbolC.Forms.Lesiones;
using MiFutbolC.Forms.Logros;
using MiFutbolC.Forms.Media;
using MiFutbolC.Forms.Partidos;
using MiFutbolC.Forms.Recordatorios;
using MiFutbolC.Forms.Records;
using MiFutbolC.Forms.Resumen;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Forms.Sync;
using MiFutbolC.Forms.Temporadas;
using MiFutbolC.Forms.Tiendas;
using MiFutbolC.Forms.Torneos;
using MiFutbolC.Forms.Tutorial;
using MiFutbolC.Forms.Usuarios;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Diagnostics;

namespace MiFutbolC.Forms;

/// <summary>
/// Panel principal: menú lateral numerado como el de MiFutbolC (teclas 1–8),
/// indicadores, gráficos de resultados y rendimiento y los últimos partidos.
/// </summary>
public sealed class MainForm : ThemedForm
{
    private const int UltimosPartidos = 8;

    private readonly AppServices _servicios;

    private readonly TarjetaKpi _kpiMes;

    private readonly TarjetaKpi _kpiTotal;

    private readonly TarjetaKpi _kpiCamisetas;

    private readonly TarjetaKpi _kpiCanchas;

    private readonly TarjetaKpi _kpiBotines;

    private readonly TarjetaKpi _kpiLesiones;

    private readonly Grafico _graficoResultados = new()
    {
        Tipo = TipoGrafico.Dona,
        Titulo = "Resultados (todos los partidos)",
        FormatoValor = "0"
    };

    private readonly Grafico _graficoRendimiento = new()
    {
        Tipo = TipoGrafico.Linea,
        Titulo = "Rendimiento de los últimos partidos",
        Maximo = 10,
        TextoVacio = "Califique el rendimiento de sus partidos para ver la evolución"
    };

    private readonly DataGridView _gridUltimos = UiHelper.CrearGrid();

    private readonly DataGridView _gridRecordatorios = UiHelper.CrearGrid();

    private readonly Label _lblSaludo = new()
    {
        AutoSize = true,
        Font = new Font("Segoe UI Semibold", 15f),
        Margin = new Padding(16, 12, 16, 0),
        Tag = RolTema.Texto
    };

    private readonly Label _lblMensaje = new()
    {
        AutoSize = true,
        Font = new Font("Segoe UI", 10f),
        Margin = new Padding(16, 2, 16, 6),
        Tag = RolTema.TextoSecundario
    };

    private readonly ToolStripStatusLabel _lblEstado = new("Listo")
    {
        Tag = RolTema.Texto
    };

    private readonly ToolStripStatusLabel _lblRuta;

    private readonly ToolStripStatusLabel _lblUsuario;

    private readonly List<ToolStripMenuItem> _itemsTema = [];

    private readonly SortedDictionary<int, (string Nombre, Action Abrir)> _modulos;

    private readonly AtajoNumerico _atajo;

    // Espera de la segunda cifra (1 → 10, 16, 18), como el menú numerado de C/R.
    private readonly System.Windows.Forms.Timer _esperaAtajo = new() { Interval = 900 };

    private bool _actualizando;

    public MainForm(AppServices servicios)
    {
        _servicios = servicios;

        Text = "MiFutbolC# — Gestión de fútbol personal";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(980, 640);
        ClientSize = new Size(1240, 800);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        _kpiMes = new TarjetaKpi("Partidos del mes", accion: AbrirPartidos);
        _kpiTotal = new TarjetaKpi("Partidos totales", () => Grafico.PaletaSeries[3], AbrirEstadisticas);
        _kpiCamisetas = new TarjetaKpi("Camisetas activas", () => Grafico.PaletaSeries[2], AbrirCamisetas);
        _kpiCanchas = new TarjetaKpi("Canchas activas", () => Tema.Exito, AbrirCanchas);
        _kpiBotines = new TarjetaKpi("Botines activos", () => Grafico.PaletaSeries[5], AbrirBotines);
        _kpiLesiones = new TarjetaKpi("Lesiones activas", () => Tema.Peligro, AbrirLesiones);

        MenuStrip menu = CrearMenu();
        MainMenuStrip = menu;

        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(menu, 0, 0);
        raiz.SetColumnSpan(menu, 2);
        raiz.Controls.Add(CrearBarraLateral(), 0, 1);
        raiz.Controls.Add(CrearContenido(), 1, 1);

        var status = CrearBarraEstado(out _lblRuta, out _lblUsuario);
        raiz.Controls.Add(status, 0, 2);
        raiz.SetColumnSpan(status, 2);
        Controls.Add(raiz);

        _modulos = new()
        {
            [1] = ("Calendario", AbrirCalendario),
            [2] = ("Camisetas", AbrirCamisetas),
            [3] = ("Canchas", AbrirCanchas),
            [4] = ("Botines", AbrirBotines),
            [5] = ("Equipos", AbrirEquipos),
            [6] = ("Partidos", AbrirPartidos),
            [7] = ("Lesiones", AbrirLesiones),
            [8] = ("Estadísticas", AbrirEstadisticas),
            [9] = ("Logros", AbrirLogros),
            [10] = ("Financiamiento", AbrirFinanzas),
            [11] = ("Torneos", AbrirTorneos),
            [12] = ("Temporada", AbrirTemporadas),
            [13] = ("Análisis", AbrirAnalisis),
            [14] = ("Bienestar", AbrirBienestar),
            [15] = ("Carrera futbolística", AbrirCarrera),
            [16] = ("Recordatorios", AbrirRecordatorios),
            [17] = ("Colecciones", AbrirColecciones),
            [18] = ("Récords y rankings", AbrirRecords),
            [19] = ("Tiendas", AbrirTiendas),
            [20] = ("Referencias multimedia", AbrirMedia),
            [21] = ("Tutorial", AbrirTutorial),
            [22] = ("Resumen compartible", AbrirResumen),
            [23] = ("Ranking de amigos", AbrirAmigos),
            [24] = ("Ajustes", AbrirAjustes),
            [25] = ("Sincronización", AbrirSincronizacion)
        };
        _atajo = new AtajoNumerico(_modulos.Keys);
        _esperaAtajo.Tick += (_, _) => ConfirmarAtajo();
        FormClosed += (_, _) => _esperaAtajo.Dispose();
        KeyDown += AlPresionarTecla;
        // Solo se refresca al mostrarse y al volver de cada módulo: los datos no cambian por fuera.
        Shown += async (_, _) =>
        {
            await AvanzarRecordatoriosAsync();
            await ActualizarResumenAsync();
        };
    }

    public bool CambioUsuarioSolicitado { get; private set; }

    private MenuStrip CrearMenu()
    {
        var menu = new MenuStrip
        {
            BackColor = Tema.Superficie,
            ForeColor = Tema.Texto,
            Font = new Font("Segoe UI", 9f),
            Dock = DockStyle.Fill,
            Tag = RolTema.Superficie
        };

        var archivo = new ToolStripMenuItem("&Archivo");
        archivo.DropDownItems.Add("&Copias de seguridad...", null, (_, _) => AbrirCopiasDeSeguridad());
        archivo.DropDownItems.Add(Item("S&incronización...", "25", AbrirSincronizacion));
        archivo.DropDownItems.Add("&Abrir carpeta de datos", null, (_, _) => AbrirCarpetaDatos());
        archivo.DropDownItems.Add(new ToolStripSeparator());
        archivo.DropDownItems.Add("&Salir", null, (_, _) => Close());

        var catalogos = new ToolStripMenuItem("&Catálogos");
        catalogos.DropDownItems.Add(Item("&Camisetas", "2", AbrirCamisetas));
        catalogos.DropDownItems.Add(Item("Ca&nchas", "3", AbrirCanchas));
        catalogos.DropDownItems.Add(Item("&Botines", "4", AbrirBotines));
        catalogos.DropDownItems.Add(Item("&Equipos", "5", AbrirEquipos));
        catalogos.DropDownItems.Add(Item("C&olecciones", "17", AbrirColecciones));
        catalogos.DropDownItems.Add(Item("&Tiendas", "19", AbrirTiendas));
        catalogos.DropDownItems.Add(Item("Referencias &multimedia", "20", AbrirMedia));

        var juego = new ToolStripMenuItem("&Juego");
        juego.DropDownItems.Add(Item("&Calendario", "1", AbrirCalendario));
        juego.DropDownItems.Add(Item("&Partidos", "6", AbrirPartidos));
        juego.DropDownItems.Add(Item("&Lesiones", "7", AbrirLesiones));
        juego.DropDownItems.Add(Item("&Estadísticas", "8", AbrirEstadisticas));
        juego.DropDownItems.Add(Item("&Torneos", "11", AbrirTorneos));
        juego.DropDownItems.Add(Item("Te&mporada", "12", AbrirTemporadas));
        juego.DropDownItems.Add(Item("&Análisis", "13", AbrirAnalisis));
        juego.DropDownItems.Add(Item("Lo&gros", "9", AbrirLogros));
        juego.DropDownItems.Add(Item("&Financiamiento", "10", AbrirFinanzas));
        juego.DropDownItems.Add(Item("&Bienestar", "14", AbrirBienestar));
        juego.DropDownItems.Add(Item("Carrera &futbolística", "15", AbrirCarrera));
        juego.DropDownItems.Add(Item("&Recordatorios", "16", AbrirRecordatorios));
        juego.DropDownItems.Add(Item("Ré&cords y rankings", "18", AbrirRecords));
        juego.DropDownItems.Add(Item("Res&umen compartible", "22", AbrirResumen));
        juego.DropDownItems.Add(Item("Ran&king de amigos", "23", AbrirAmigos));

        var ver = new ToolStripMenuItem("&Ver");
        var menuTema = new ToolStripMenuItem("&Tema");
        var claras = new ToolStripMenuItem("Paletas claras");
        var oscuras = new ToolStripMenuItem("Paletas oscuras");
        for (int i = 0; i < Tema.Opciones.Count; i++)
        {
            PaletaTema paleta = Tema.Opciones[i];
            var item = new ToolStripMenuItem(paleta.Nombre)
            {
                Checked = i == Tema.Indice,
                Tag = i
            };
            item.Click += async (_, _) => await CambiarTemaAsync((int)item.Tag);
            _itemsTema.Add(item);
            (paleta.Oscura ? oscuras : claras).DropDownItems.Add(item);
        }
        menuTema.DropDownItems.Add(claras);
        menuTema.DropDownItems.Add(oscuras);
        ver.DropDownItems.Add(menuTema);
        ver.DropDownItems.Add(Item("A&justes...", "24", AbrirAjustes));
        ver.DropDownItems.Add(new ToolStripSeparator());
        var actualizar = new ToolStripMenuItem("&Actualizar resumen", null, async (_, _) => await ActualizarResumenAsync())
        {
            ShortcutKeyDisplayString = "F5"
        };
        ver.DropDownItems.Add(actualizar);

        var sesion = new ToolStripMenuItem("&Sesión");
        sesion.DropDownItems.Add("&Editar mi cuenta...", null, (_, _) => AbrirMiCuenta());
        sesion.DropDownItems.Add("&Cambiar de usuario", null, (_, _) => CambiarUsuario());
        sesion.DropDownItems.Add(new ToolStripSeparator());
        sesion.DropDownItems.Add("Cerrar &sesión", null, (_, _) => CambiarUsuario());

        var ayuda = new ToolStripMenuItem("A&yuda");
        ayuda.DropDownItems.Add(Item("&Tutorial", "21", AbrirTutorial));
        ayuda.DropDownItems.Add("&Atajos de teclado", null, (_, _) => MostrarAtajos());
        ayuda.DropDownItems.Add("A&cerca de", null, (_, _) => MostrarAcercaDe());

        menu.Items.AddRange([archivo, catalogos, juego, ver, sesion, ayuda]);
        return menu;
    }

    private static ToolStripMenuItem Item(string texto, string atajo, Action accion)
        => new(texto, null, (_, _) => accion()) { ShortcutKeyDisplayString = atajo };

    private Control CrearBarraLateral()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(4, 8, 4, 8),
            Margin = new Padding(0),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };

        var logo = new PictureBox
        {
            Image = AppBrand.Logo,
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(190, 52),
            Margin = new Padding(4, 2, 4, 6),
            BackColor = Color.Transparent
        };
        panel.Controls.Add(logo);
        panel.Controls.Add(Titulo("MENÚ"));
        // Mismos números que el menú principal de MiFutbolC y MiFutbolR.
        panel.Controls.Add(new BotonLateral("1", "Calendario", AbrirCalendario));
        panel.Controls.Add(new BotonLateral("2", "Camisetas", AbrirCamisetas));
        panel.Controls.Add(new BotonLateral("3", "Canchas", AbrirCanchas));
        panel.Controls.Add(new BotonLateral("4", "Botines", AbrirBotines));
        panel.Controls.Add(new BotonLateral("5", "Equipos", AbrirEquipos));
        panel.Controls.Add(new BotonLateral("6", "Partidos", AbrirPartidos));
        panel.Controls.Add(new BotonLateral("7", "Lesiones", AbrirLesiones));
        panel.Controls.Add(new BotonLateral("8", "Estadísticas", AbrirEstadisticas));
        panel.Controls.Add(new BotonLateral("9", "Logros", AbrirLogros));
        panel.Controls.Add(new BotonLateral("10", "Financiamiento", AbrirFinanzas));
        panel.Controls.Add(new BotonLateral("11", "Torneos", AbrirTorneos));
        panel.Controls.Add(new BotonLateral("12", "Temporada", AbrirTemporadas));
        panel.Controls.Add(new BotonLateral("13", "Análisis", AbrirAnalisis));
        panel.Controls.Add(new BotonLateral("14", "Bienestar", AbrirBienestar));
        panel.Controls.Add(new BotonLateral("15", "Carrera", AbrirCarrera));
        panel.Controls.Add(new BotonLateral("16", "Recordatorios", AbrirRecordatorios));
        panel.Controls.Add(new BotonLateral("17", "Colecciones", AbrirColecciones));
        panel.Controls.Add(new BotonLateral("18", "Récords y rankings", AbrirRecords));
        panel.Controls.Add(new BotonLateral("19", "Tiendas", AbrirTiendas));
        panel.Controls.Add(new BotonLateral("20", "Multimedia", AbrirMedia));
        panel.Controls.Add(new BotonLateral("22", "Resumen compartible", AbrirResumen));
        panel.Controls.Add(new BotonLateral("23", "Ranking de amigos", AbrirAmigos));
        panel.Controls.Add(Titulo("HERRAMIENTAS"));
        panel.Controls.Add(new BotonLateral("25", "Sincronización", AbrirSincronizacion));
        panel.Controls.Add(new BotonLateral("", "Copias de seguridad", AbrirCopiasDeSeguridad));
        panel.Controls.Add(new BotonLateral("21", "Tutorial", AbrirTutorial));
        panel.Controls.Add(new BotonLateral("24", "Ajustes", AbrirAjustes));
        panel.Controls.Add(new BotonLateral("", "Mi cuenta", AbrirMiCuenta));

        foreach (Control control in panel.Controls)
        {
            if (control is BotonLateral boton)
            {
                // Deja sitio a la barra vertical en ventanas bajas sin crear una horizontal.
                boton.Width = 190;
            }
        }

        // Separador vertical entre la barra y el contenido.
        var contenedor = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = Tema.Borde, Padding = new Padding(0, 0, 1, 0), Tag = RolTema.Borde };
        contenedor.Controls.Add(panel);
        return contenedor;
    }

    private static Label Titulo(string texto) => new()
    {
        Text = texto,
        AutoSize = true,
        Font = new Font("Segoe UI Semibold", 8f),
        Margin = new Padding(16, 12, 4, 4),
        Tag = RolTema.TextoSecundario
    };

    private Control CrearContenido()
    {
        var tarjetas = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 0),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        foreach (TarjetaKpi kpi in new[] { _kpiMes, _kpiTotal, _kpiCamisetas, _kpiCanchas, _kpiBotines, _kpiLesiones })
        {
            kpi.Width = 150;
            tarjetas.Controls.Add(kpi);
        }

        var acciones = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(12, 0, 12, 0),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        var btnPartido = UiHelper.Boton("Registrar partido", primario: true);
        btnPartido.Click += (_, _) => AbrirPartidos();
        var btnLesion = UiHelper.Boton("Registrar lesión");
        btnLesion.Click += (_, _) => AbrirLesiones();
        var btnCalendario = UiHelper.Boton("Ver calendario");
        btnCalendario.Click += (_, _) => AbrirCalendario();
        var btnEstadisticas = UiHelper.Boton("Ver estadísticas");
        btnEstadisticas.Click += (_, _) => AbrirEstadisticas();
        acciones.Controls.AddRange([btnPartido, btnLesion, btnCalendario, btnEstadisticas]);

        var cabecera = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        cabecera.Controls.AddRange([_lblSaludo, _lblMensaje, acciones]);

        var graficos = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(8, 0, 8, 0),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        graficos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        graficos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        _graficoResultados.Dock = DockStyle.Fill;
        _graficoResultados.Margin = new Padding(8);
        _graficoRendimiento.Dock = DockStyle.Fill;
        _graficoRendimiento.Margin = new Padding(8);
        graficos.Controls.Add(_graficoResultados, 0, 0);
        graficos.Controls.Add(_graficoRendimiento, 1, 0);

        UiHelper.AgregarColumna(_gridUltimos, nameof(PartidoListItem.FechaTexto), "Fecha", 118);
        UiHelper.AgregarColumna(_gridUltimos, nameof(PartidoListItem.TipoTexto), "Tipo", 68);
        UiHelper.AgregarColumna(_gridUltimos, nameof(PartidoListItem.Cancha), "Cancha", 120);
        UiHelper.AgregarColumna(_gridUltimos, nameof(PartidoListItem.Rival), "Rival", 95);
        UiHelper.AgregarColumna(_gridUltimos, nameof(PartidoListItem.Goles), "Goles", 45);
        UiHelper.AgregarColumna(_gridUltimos, nameof(PartidoListItem.Asistencias), "Asist.", 45);
        UiHelper.AgregarColumna(_gridUltimos, nameof(PartidoListItem.ResultadoTexto), "Resultado", 70);
        UiHelper.AgregarColumna(_gridUltimos, nameof(PartidoListItem.Rendimiento), "Rend.", 45);
        _gridUltimos.VirtualMode = false;
        _gridUltimos.AccessibleName = "Últimos partidos";
        _gridUltimos.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0 && _gridUltimos.Rows[e.RowIndex].DataBoundItem is PartidoListItem p)
            {
                await EditarPartidoAsync(p.Id);
            }
        };
        _gridUltimos.CellFormatting += ColorearResultado;

        var bloqueUltimos = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(16, 8, 16, 12),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        bloqueUltimos.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        bloqueUltimos.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var lblUltimos = new Label
        {
            Text = "Últimos partidos  ·  doble clic para editar",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 10f),
            Margin = new Padding(10, 10, 10, 6),
            Tag = RolTema.Texto
        };
        bloqueUltimos.Controls.Add(lblUltimos, 0, 0);
        bloqueUltimos.Controls.Add(_gridUltimos, 0, 1);

        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Margin = new Padding(0),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        tabla.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tabla.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        tabla.Controls.Add(cabecera, 0, 0);
        tabla.Controls.Add(tarjetas, 0, 1);
        tabla.Controls.Add(graficos, 0, 2);
        tabla.Controls.Add(CrearFilaInferior(bloqueUltimos), 0, 3);
        return tabla;
    }

    private Control CrearFilaInferior(Control bloqueUltimos)
    {
        UiHelper.AgregarColumna(_gridRecordatorios, nameof(Recordatorio.FechaTexto), "Fecha", 80);
        UiHelper.AgregarColumna(_gridRecordatorios, nameof(Recordatorio.HoraTexto), "Hora", 70);
        UiHelper.AgregarColumna(_gridRecordatorios, nameof(Recordatorio.Titulo), "Recordatorio", 140);
        _gridRecordatorios.VirtualMode = false;
        _gridRecordatorios.AccessibleName = "Próximos recordatorios";
        _gridRecordatorios.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) AbrirRecordatorios(); };
        _gridRecordatorios.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && _gridRecordatorios.Rows[e.RowIndex].DataBoundItem is Recordatorio r && (r.Vencido || r.EsHoy))
            {
                e.CellStyle!.ForeColor = r.Vencido ? Tema.Peligro : Tema.Acento;
            }
        };

        var bloque = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 8, 16, 12),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        bloque.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        bloque.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bloque.Controls.Add(new Label
        {
            Text = "Recordatorios pendientes  ·  doble clic (16)",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 10f),
            Margin = new Padding(10, 10, 10, 6),
            Tag = RolTema.Texto
        }, 0, 0);
        bloque.Controls.Add(_gridRecordatorios, 0, 1);

        var fila = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
        fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        fila.Controls.Add(bloqueUltimos, 0, 0);
        fila.Controls.Add(bloque, 1, 0);
        return fila;
    }

    private async Task AvanzarRecordatoriosAsync()
    {
        try
        {
            int avanzados = await AsyncBackground.EjecutarAsync(
                () => _servicios.Recordatorios.AvanzarRecurrentesAsync(DateTime.Today));
            if (avanzados > 0)
            {
                Log.Info($"Recordatorios recurrentes avanzados: {avanzados}");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "avanzar los recordatorios recurrentes");
        }
    }

    private void ColorearResultado(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _gridUltimos.Columns[e.ColumnIndex].DataPropertyName != nameof(PartidoListItem.ResultadoTexto)
            || _gridUltimos.Rows[e.RowIndex].DataBoundItem is not PartidoListItem p)
        {
            return;
        }

        e.CellStyle!.ForeColor = p.Resultado switch
        {
            Domain.Enums.ResultadoPartido.Victoria => Tema.Exito,
            Domain.Enums.ResultadoPartido.Derrota => Tema.Peligro,
            _ => Tema.TextoSecundario
        };
    }

    private StatusStrip CrearBarraEstado(out ToolStripStatusLabel ruta, out ToolStripStatusLabel usuario)
    {
        var status = new StatusStrip
        {
            BackColor = Tema.Superficie,
            ForeColor = Tema.Texto,
            SizingGrip = false,
            Dock = DockStyle.Fill,
            Tag = RolTema.Superficie
        };
        _lblEstado.Spring = true;
        _lblEstado.TextAlign = ContentAlignment.MiddleLeft;
        ruta = new ToolStripStatusLabel($"BD propia: {Path.GetFileName(_servicios.Database.DatabasePath)}")
        {
            Tag = RolTema.TextoSecundario,
            ToolTipText = _servicios.Database.DatabasePath
        };
        usuario = new ToolStripStatusLabel($"Usuario: {_servicios.Sesion.NombreMostrar}")
        {
            Tag = RolTema.TextoSecundario
        };
        status.Items.Add(_lblEstado);
        status.Items.Add(ruta);
        status.Items.Add(new ToolStripStatusLabel("   ") { Tag = RolTema.TextoSecundario });
        status.Items.Add(usuario);
        return status;
    }

    private async void AlPresionarTecla(object? sender, KeyEventArgs e)
    {
        if (e.Control || e.Alt || ActiveControl is TextBoxBase)
        {
            return;
        }

        int digito = e.KeyCode switch
        {
            >= Keys.D0 and <= Keys.D9 => e.KeyCode - Keys.D0,
            >= Keys.NumPad0 and <= Keys.NumPad9 => e.KeyCode - Keys.NumPad0,
            _ => -1
        };

        if (digito >= 0)
        {
            e.Handled = e.SuppressKeyPress = true;
            _esperaAtajo.Stop();
            switch (_atajo.Teclear(digito, out int codigo))
            {
                case AtajoNumerico.Accion.Abrir:
                    AbrirModulo(codigo);
                    break;

                case AtajoNumerico.Accion.Esperar:
                    _lblEstado.Text = $"Opción: {_atajo.Buffer}…  (Enter para abrir)";
                    _esperaAtajo.Start();
                    break;

                default:
                    _lblEstado.Text = $"No hay ninguna opción {digito}. Vea Ayuda > Atajos de teclado.";
                    break;
            }
        }
        else if (e.KeyCode == Keys.F5)
        {
            e.Handled = true;
            await ActualizarResumenAsync();
        }
    }

    // Enter y Esc van aquí: con un botón enfocado, WinForms los consume antes de KeyDown.
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_atajo.Buffer.Length > 0 && keyData == Keys.Enter)
        {
            ConfirmarAtajo();
            return true;
        }

        if (_atajo.Buffer.Length > 0 && keyData == Keys.Escape)
        {
            CancelarAtajo();
            _lblEstado.Text = "Listo";
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void CancelarAtajo()
    {
        _esperaAtajo.Stop();
        _atajo.Cancelar();
    }

    private void ConfirmarAtajo()
    {
        _esperaAtajo.Stop();
        if (_atajo.Confirmar(out int codigo) == AtajoNumerico.Accion.Abrir)
        {
            AbrirModulo(codigo);
        }
    }

    private void AbrirModulo(int codigo)
    {
        var (nombre, abrir) = _modulos[codigo];
        _lblEstado.Text = $"{codigo}  {nombre}";
        abrir();
    }

    private async Task CambiarTemaAsync(int indice)
    {
        Tema.Cambiar(indice);
        foreach (ToolStripMenuItem item in _itemsTema)
        {
            item.Checked = item.Tag is int valor && valor == Tema.Indice;
        }

        try
        {
            await AsyncBackground.EjecutarAsync(() => _servicios.Settings.GuardarIndiceTemaAsync(Tema.Indice));
            if (!IsDisposed)
            {
                _lblEstado.Text = $"Tema: {Tema.Actual.Nombre}";
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "guardar el tema");
            if (!IsDisposed)
            {
                _lblEstado.Text = "No se pudo guardar el tema.";
            }
        }
    }

    private async Task ActualizarResumenAsync()
    {
        if (_actualizando)
        {
            return;
        }

        _actualizando = true;
        try
        {
            DateTime hoy = DateTime.Today;
            var panelTask = AsyncBackground.EjecutarAsync(() => _servicios.Estadisticas.ObtenerPanelAsync(hoy));
            var partidosTask = AsyncBackground.EjecutarAsync(() => _servicios.Estadisticas.ObtenerPartidosAsync());
            var recordatoriosTask = AsyncBackground.EjecutarAsync(() => _servicios.Recordatorios.ObtenerProximosAsync(hoy.AddDays(-30), 37));
            await Task.WhenAll(panelTask, partidosTask, recordatoriosTask);
            if (IsDisposed)
            {
                return;
            }

            DashboardStats panel = await panelTask;
            List<PartidoListItem> partidos = await partidosTask;
            ResumenEstadisticas resumen = await AsyncBackground.EjecutarAsync(
                () => Task.FromResult(EstadisticasPartidos.Calcular(partidos, hoy)));
            if (IsDisposed)
            {
                return;
            }

            MostrarPanel(panel, resumen, partidos);
            _gridRecordatorios.DataSource = await recordatoriosTask;
            _lblEstado.Text = $"Actualizado {DateTime.Now:HH:mm}";
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudo actualizar el resumen.";
            Log.Error(ex, "actualizar el resumen");
        }
        finally
        {
            _actualizando = false;
        }
    }

    /// <summary>Mensaje del panel sin partidos: pide solo lo que falta.</summary>
    public static string PrimerosPasos(int canchasActivas, int camisetasActivas) => (canchasActivas == 0, camisetasActivas == 0) switch
    {
        (true, true) => "Primeros pasos: cree una cancha (3) y una camiseta (2); después registre su primer partido (6).",
        (true, false) => "Primeros pasos: cree una cancha (3); después registre su primer partido (6).",
        (false, true) => "Primeros pasos: cree una camiseta (2); después registre su primer partido (6).",
        _ => "Todo listo: registre su primer partido con «Registrar partido» o la tecla 6."
    };

    private void MostrarPanel(DashboardStats panel, ResumenEstadisticas resumen, List<PartidoListItem> partidos)
    {
        string nombre = _servicios.Sesion.NombreMostrar;
        _lblSaludo.Text = $"{Saludo(DateTime.Now)}, {nombre}";
        _lblMensaje.Text = panel.PartidosTotales > 0
            ? resumen.Mensaje
            : PrimerosPasos(panel.CanchasActivas, panel.CamisetasActivas);
        _lblUsuario.Text = $"Usuario: {nombre}";

        _kpiMes.Mostrar(panel.PartidosDelMes.ToString(), $"{panel.GolesDelMes} goles · {panel.AsistenciasDelMes} asist.");
        _kpiTotal.Mostrar(panel.PartidosTotales.ToString(),
            resumen.ConResultado == 0 ? "Ver estadísticas →" : $"{resumen.PorcentajeVictorias:0}% de victorias");
        _kpiCamisetas.Mostrar(panel.CamisetasActivas.ToString());
        _kpiCanchas.Mostrar(panel.CanchasActivas.ToString());
        _kpiBotines.Mostrar(panel.BotinesActivos.ToString());
        _kpiLesiones.Mostrar(panel.LesionesActivas.ToString(), panel.LesionesActivas == 0 ? "¡Sin lesiones activas!" : "");

        _graficoResultados.ColoresCategoria = [Tema.Exito, Grafico.PaletaSeries[2], Tema.Peligro, Tema.TextoSecundario];
        _graficoResultados.Establecer(
            ["Victorias", "Empates", "Derrotas", "Sin resultado"],
            new SerieGrafico("Partidos", [resumen.Victorias, resumen.Empates, resumen.Derrotas, resumen.SinResultado]));

        var calificados = resumen.Ultimos.Where(p => p.Rendimiento > 0).ToList();
        _graficoRendimiento.Establecer(
            calificados.Select(p => p.Fecha.ToString("dd/MM")).ToList(),
            new SerieGrafico("Rendimiento", calificados.Select(p => (double)p.Rendimiento).ToList()));

        _gridUltimos.DataSource = partidos.Take(UltimosPartidos).ToList();
    }

    private static string Saludo(DateTime ahora) => ahora.Hour switch
    {
        < 6 => "Buenas noches",
        < 13 => "Buen día",
        < 20 => "Buenas tardes",
        _ => "Buenas noches"
    };

    private async Task AbrirAsync(Func<Form> crear)
    {
        // Un número a medio teclear no debe abrir otra ventana encima de esta.
        CancelarAtajo();
        using Form form = crear();
        form.ShowDialog(this);
        await ActualizarResumenAsync();
    }

    private async void AbrirCalendario() => await AbrirAsync(() => new CalendarioForm(_servicios));

    private async void AbrirCamisetas() => await AbrirAsync(() => new CamisetaListForm(_servicios));

    private async void AbrirCanchas() => await AbrirAsync(() => new CanchaListForm(_servicios));

    private async void AbrirBotines() => await AbrirAsync(() => new BotinListForm(_servicios));

    private async void AbrirEquipos() => await AbrirAsync(() => new EquiposForm(_servicios));

    private async void AbrirTorneos() => await AbrirAsync(() => new TorneosForm(_servicios));

    private async void AbrirTemporadas() => await AbrirAsync(() => new TemporadasForm(_servicios));

    private async void AbrirPartidos() => await AbrirAsync(() => new PartidoListForm(_servicios));

    private async void AbrirLesiones() => await AbrirAsync(() => new LesionListForm(_servicios));

    private async void AbrirEstadisticas() => await AbrirAsync(() => new EstadisticasForm(_servicios));

    private async void AbrirAnalisis()
        => await AbrirAsync(() => new EstadisticasForm(_servicios, EstadisticasForm.PestanaAnalisis));

    private async void AbrirSincronizacion() => await AbrirAsync(() => new SyncForm(_servicios));

    private async void AbrirCopiasDeSeguridad() => await AbrirAsync(() => new BackupForm(_servicios));

    private async void AbrirLogros() => await AbrirAsync(() => new LogrosForm(_servicios));

    private async void AbrirRecords() => await AbrirAsync(() => new RecordsForm(_servicios));

    private async void AbrirFinanzas() => await AbrirAsync(() => new FinanzasForm(_servicios));

    private async void AbrirBienestar() => await AbrirAsync(() => new BienestarForm(_servicios));

    private async void AbrirCarrera() => await AbrirAsync(() => new CarreraForm(_servicios));

    private async void AbrirRecordatorios() => await AbrirAsync(() => new RecordatoriosForm(_servicios));

    private async void AbrirColecciones() => await AbrirAsync(() => new ColeccionesForm(_servicios));

    private async void AbrirTiendas() => await AbrirAsync(() => new TiendasForm(_servicios));

    private async void AbrirMedia() => await AbrirAsync(() => new MediaForm(_servicios));

    private async void AbrirResumen() => await AbrirAsync(() => new ResumenCompartibleForm(_servicios));

    private async void AbrirAmigos() => await AbrirAsync(() => new AmigosForm(_servicios));

    private async void AbrirTutorial() => await AbrirAsync(() => new TutorialForm(_servicios));

    private async void AbrirAjustes()
    {
        await AbrirAsync(() => new AjustesForm(_servicios));
        foreach (ToolStripMenuItem item in _itemsTema)
        {
            item.Checked = item.Tag is int valor && valor == Tema.Indice;
        }
    }

    private async Task EditarPartidoAsync(long id) => await AbrirAsync(() => new PartidoEditForm(_servicios, id));

    private void AbrirMiCuenta()
    {
        if (_servicios.Sesion.Usuario is not { } usuario)
        {
            UiHelper.Informar(this, "No hay una sesión activa.");
            return;
        }

        using var editor = new UsuarioEditForm(_servicios, usuario.Id);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            _lblUsuario.Text = $"Usuario: {_servicios.Sesion.NombreMostrar}";
            _lblSaludo.Text = $"{Saludo(DateTime.Now)}, {_servicios.Sesion.NombreMostrar}";
            UiHelper.Informar(this, "Cuenta actualizada correctamente.");
        }
    }

    private void CambiarUsuario()
    {
        if (!UiHelper.Confirmar(this,
                "¿Cerrar la sesión actual y volver al inicio de sesión?",
                "Cambiar de usuario"))
        {
            return;
        }

        CambioUsuarioSolicitado = true;
        Close();
    }

    private void AbrirCarpetaDatos()
    {
        try
        {
            Process.Start(new ProcessStartInfo(_servicios.Paths.DataPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "abrir la carpeta de datos");
        }
    }

    private void MostrarAtajos()
    {
        string lista = string.Join("\n", _modulos.Select(m => $"{m.Key,2}  {m.Value.Nombre}"));
        UiHelper.Informar(this,
            "Como en el menú de MiFutbolC, escriba el número del módulo\n" +
            "(los de dos cifras, seguidos; Enter abre sin esperar):\n\n" +
            lista + "\n\n" +
            "F5  Actualizar el panel\nEsc  Cerrar la ventana de un módulo",
            "Atajos de teclado");
    }

    private void MostrarAcercaDe()
    {
        UiHelper.Informar(this,
            $"{AppBrand.Nombre}\n\n" +
            "Gestión de camisetas, canchas, botines, partidos, lesiones,\n" +
            "calendario, estadísticas, copias de seguridad y sincronización.\n" +
            "Datos locales en SQLite, en una base independiente de MiFutbolC.\n\n" +
            $"Usuario: {_servicios.Sesion.NombreMostrar}\n" +
            $"Base de datos:\n{_servicios.Database.DatabasePath}",
            $"Acerca de {AppBrand.Nombre}");
    }
}