using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Botines;
using MiFutbolC.Forms.Camisetas;
using MiFutbolC.Forms.Canchas;
using MiFutbolC.Forms.Lesiones;
using MiFutbolC.Forms.Partidos;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Forms.Sync;
using MiFutbolC.Forms.Usuarios;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Diagnostics;

namespace MiFutbolC.Forms;

public sealed class MainForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly Label _lblCamisetas = CrearValor();

    private readonly Label _lblCanchas = CrearValor();

    private readonly Label _lblBotines = CrearValor();

    private readonly Label _lblPartidos = CrearValor();

    private readonly Label _lblLesiones = CrearValor();

    private readonly Label _lblTotalPartidos = CrearValor();

    private readonly ToolStripStatusLabel _lblEstado = new("Listo")
    {
        Tag = RolTema.Texto
    };

    private readonly ToolStripStatusLabel _lblRuta;

    private readonly ToolStripStatusLabel _lblUsuario;

    private readonly List<ToolStripMenuItem> _itemsTema = [];

    private bool _actualizando;

    public MainForm(AppServices servicios)
    {
        _servicios = servicios;

        Text = "MiFutbolC# — Gestión de fútbol personal";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(860, 560);
        ClientSize = new Size(1080, 720);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        var menu = new MenuStrip
        {
            BackColor = Tema.Superficie,
            ForeColor = Tema.Texto,
            Font = new Font("Segoe UI", 9f),
            Tag = RolTema.Superficie
        };

        var archivo = new ToolStripMenuItem("&Archivo");
        archivo.DropDownItems.Add("&Abrir carpeta de datos", null, (_, _) => AbrirCarpetaDatos());
        archivo.DropDownItems.Add("S&incronización...", null, (_, _) => AbrirSincronizacion());
        archivo.DropDownItems.Add(new ToolStripSeparator());
        archivo.DropDownItems.Add("&Salir", null, (_, _) => Close());

        var catalogos = new ToolStripMenuItem("&Catálogos");
        catalogos.DropDownItems.Add("&Camisetas", null, (_, _) => AbrirCamisetas());
        catalogos.DropDownItems.Add("Ca&nchas", null, (_, _) => AbrirCanchas());
        catalogos.DropDownItems.Add("&Botines", null, (_, _) => AbrirBotines());

        var juego = new ToolStripMenuItem("&Juego");
        juego.DropDownItems.Add("&Partidos", null, (_, _) => AbrirPartidos());
        juego.DropDownItems.Add("&Lesiones", null, (_, _) => AbrirLesiones());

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
        ver.DropDownItems.Add(new ToolStripSeparator());
        ver.DropDownItems.Add("&Actualizar resumen", null, async (_, _) => await ActualizarResumenAsync());

        var sesion = new ToolStripMenuItem("&Sesión");
        sesion.DropDownItems.Add("&Editar mi cuenta...", null, (_, _) => AbrirMiCuenta());
        sesion.DropDownItems.Add("&Cambiar de usuario", null, (_, _) => CambiarUsuario());
        sesion.DropDownItems.Add(new ToolStripSeparator());
        sesion.DropDownItems.Add("Cerrar &sesión", null, (_, _) => CambiarUsuario());

        var ayuda = new ToolStripMenuItem("A&yuda");
        ayuda.DropDownItems.Add("&Acerca de", null, (_, _) => MostrarAcercaDe());

        menu.Items.AddRange([archivo, catalogos, juego, ver, sesion, ayuda]);
        MainMenuStrip = menu;

        var encabezado = AppBrand.CrearEncabezado(
            "Camisetas, canchas, botines, partidos y lesiones en un solo lugar.",
            alto: 96,
            tamanoLogo: 56,
            tamanoTitulo: 22f);

        var panelTarjetas = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(20, 18, 20, 10),
            BackColor = Tema.Fondo,
            WrapContents = true,
            Tag = RolTema.Fondo
        };
        panelTarjetas.Controls.Add(CrearTarjeta("Camisetas activas", _lblCamisetas, AbrirCamisetas));
        panelTarjetas.Controls.Add(CrearTarjeta("Canchas activas", _lblCanchas, AbrirCanchas));
        panelTarjetas.Controls.Add(CrearTarjeta("Botines activos", _lblBotines, AbrirBotines));
        panelTarjetas.Controls.Add(CrearTarjeta("Partidos del mes", _lblPartidos, AbrirPartidos));
        panelTarjetas.Controls.Add(CrearTarjeta("Lesiones activas", _lblLesiones, AbrirLesiones));
        panelTarjetas.Controls.Add(CrearTarjeta("Partidos totales", _lblTotalPartidos, AbrirPartidos));

        var panelAcciones = new Panel
        {
            Dock = DockStyle.Fill,
            Height = 58,
            BackColor = Tema.Superficie,
            Padding = new Padding(20, 10, 20, 10),
            Tag = RolTema.Superficie
        };
        var flujoAcciones = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        var btnPartido = UiHelper.Boton("Registrar partido", primario: true);
        btnPartido.Click += (_, _) => AbrirPartidos();
        var btnLesion = UiHelper.Boton("Registrar lesión");
        btnLesion.Click += (_, _) => AbrirLesiones();
        var btnCamiseta = UiHelper.Boton("Nueva camiseta");
        btnCamiseta.Click += (_, _) => AbrirCamisetas();
        var btnCancha = UiHelper.Boton("Nueva cancha");
        btnCancha.Click += (_, _) => AbrirCanchas();
        flujoAcciones.Controls.AddRange([btnPartido, btnLesion, btnCamiseta, btnCancha]);
        panelAcciones.Controls.Add(flujoAcciones);

        var inferior = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            AutoSize = true,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        inferior.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inferior.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inferior.Controls.Add(panelAcciones, 0, 0);

        var status = new StatusStrip
        {
            BackColor = Tema.Superficie,
            ForeColor = Tema.Texto,
            SizingGrip = false,
            Tag = RolTema.Superficie
        };
        _lblEstado.Spring = true;
        _lblEstado.TextAlign = ContentAlignment.MiddleLeft;
        _lblRuta = new ToolStripStatusLabel($"BD propia: {Path.GetFileName(_servicios.Database.DatabasePath)}")
        {
            ForeColor = Color.DimGray,
            Tag = RolTema.TextoSecundario,
            ToolTipText = _servicios.Database.DatabasePath
        };
        _lblUsuario = new ToolStripStatusLabel($"Usuario: {_servicios.Sesion.NombreMostrar}")
        {
            ForeColor = Color.DimGray,
            Tag = RolTema.TextoSecundario
        };
        status.Items.Add(_lblEstado);
        status.Items.Add(_lblRuta);
        status.Items.Add(new ToolStripStatusLabel("   ") { Tag = RolTema.TextoSecundario });
        status.Items.Add(_lblUsuario);
        inferior.Controls.Add(status, 0, 1);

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
        raiz.Controls.Add(menu, 0, 0);
        raiz.Controls.Add(encabezado, 0, 1);
        raiz.Controls.Add(panelTarjetas, 0, 2);
        raiz.Controls.Add(inferior, 0, 3);
        Controls.Add(raiz);

        Shown += async (_, _) => await ActualizarResumenAsync();
        Activated += async (_, _) => await ActualizarResumenAsync();
    }

    public bool CambioUsuarioSolicitado { get; private set; }

    private static Label CrearValor() => new()
    {
        Text = "—",
        AutoSize = true,
        Font = new Font("Segoe UI Semibold", 26f),
        ForeColor = Tema.Acento,
        Margin = new Padding(0),
        Tag = RolTema.Acento
    };

    private Control CrearTarjeta(string titulo, Label valor, Action accion)
    {
        var tarjeta = new Panel
        {
            Width = 215,
            Height = 112,
            BackColor = Tema.Superficie,
            Margin = new Padding(8),
            Cursor = Cursors.Hand,
            Padding = new Padding(16, 12, 16, 10),
            Tag = RolTema.Superficie
        };
        tarjeta.Paint += (_, e) =>
        {
            e.Graphics.DrawRectangle(Tema.Lapiz(Tema.Borde), 0, 0, tarjeta.Width - 1, tarjeta.Height - 1);
        };

        var lblTitulo = new Label
        {
            Text = titulo,
            AutoSize = true,
            Location = new Point(16, 14),
            ForeColor = Color.DimGray,
            Font = new Font("Segoe UI Semibold", 9f),
            Tag = RolTema.TextoSecundario
        };
        valor.Location = new Point(14, 36);

        var lblAbrir = new Label
        {
            Text = "Abrir →",
            AutoSize = true,
            Location = new Point(16, 84),
            ForeColor = Tema.Acento,
            Font = new Font("Segoe UI", 8.5f),
            Tag = RolTema.Acento
        };

        tarjeta.Controls.Add(lblTitulo);
        tarjeta.Controls.Add(valor);
        tarjeta.Controls.Add(lblAbrir);

        EventHandler abrir = (_, _) => accion();
        tarjeta.Click += abrir;
        lblTitulo.Click += abrir;
        valor.Click += abrir;
        lblAbrir.Click += abrir;

        return tarjeta;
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
            var camisetasTask = AsyncBackground.EjecutarAsync(() => _servicios.Camisetas.ContarActivasAsync());
            var canchasTask = AsyncBackground.EjecutarAsync(() => _servicios.Canchas.ContarActivasAsync());
            var botinesTask = AsyncBackground.EjecutarAsync(() => _servicios.Botines.ContarActivosAsync());
            var partidosMesTask = AsyncBackground.EjecutarAsync(() => _servicios.Partidos.ContarDelMesAsync(DateTime.Today));
            var lesionesTask = AsyncBackground.EjecutarAsync(() => _servicios.Lesiones.ContarActivasAsync());
            var totalPartidosTask = AsyncBackground.EjecutarAsync(() => _servicios.Partidos.ContarTodosAsync());

            await Task.WhenAll(
                camisetasTask,
                canchasTask,
                botinesTask,
                partidosMesTask,
                lesionesTask,
                totalPartidosTask);

            if (IsDisposed)
            {
                return;
            }

            var stats = new DashboardStats
            {
                CamisetasActivas = await camisetasTask,
                CanchasActivas = await canchasTask,
                BotinesActivos = await botinesTask,
                PartidosDelMes = await partidosMesTask,
                LesionesActivas = await lesionesTask,
                PartidosTotales = await totalPartidosTask
            };

            _lblCamisetas.Text = stats.CamisetasActivas.ToString();
            _lblCanchas.Text = stats.CanchasActivas.ToString();
            _lblBotines.Text = stats.BotinesActivos.ToString();
            _lblPartidos.Text = stats.PartidosDelMes.ToString();
            _lblLesiones.Text = stats.LesionesActivas.ToString();
            _lblTotalPartidos.Text = stats.PartidosTotales.ToString();
            _lblUsuario.Text = $"Usuario: {_servicios.Sesion.NombreMostrar}";
            _lblEstado.Text = $"Actualizado {DateTime.Now:HH:mm}";
        }
        catch (Exception ex)
        {
            _lblEstado.Text = "No se pudo actualizar el resumen.";
            Infrastructure.Log.Error(ex, "actualizar el resumen");
        }
        finally
        {
            _actualizando = false;
        }
    }

    private async void AbrirCamisetas()
    {
        using var form = new CamisetaListForm(_servicios);
        form.ShowDialog(this);
        await ActualizarResumenAsync();
    }

    private async void AbrirCanchas()
    {
        using var form = new CanchaListForm(_servicios);
        form.ShowDialog(this);
        await ActualizarResumenAsync();
    }

    private async void AbrirBotines()
    {
        using var form = new BotinListForm(_servicios);
        form.ShowDialog(this);
        await ActualizarResumenAsync();
    }

    private async void AbrirPartidos()
    {
        using var form = new PartidoListForm(_servicios);
        form.ShowDialog(this);
        await ActualizarResumenAsync();
    }

    private async void AbrirLesiones()
    {
        using var form = new LesionListForm(_servicios);
        form.ShowDialog(this);
        await ActualizarResumenAsync();
    }

    private async void AbrirSincronizacion()
    {
        using var form = new SyncForm(_servicios);
        form.ShowDialog(this);
        await ActualizarResumenAsync();
    }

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

    private void MostrarAcercaDe()
    {
        UiHelper.Informar(this,
            $"{AppBrand.Nombre}\n\n" +
            "Gestión de camisetas, canchas, botines, partidos y lesiones.\n" +
            "Datos locales en SQLite, en una base independiente de MiFutbolC.\n\n" +
            $"Usuario: {_servicios.Sesion.NombreMostrar}\n" +
            $"Base de datos:\n{_servicios.Database.DatabasePath}",
            $"Acerca de {AppBrand.Nombre}");
    }
}
