using MiFutbolC.Data;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Forms;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Diagnostics;

namespace MiFutbolC;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var paths = new AppPaths(Environment.GetEnvironmentVariable("MIFUTBOLC_DATA_DIR"));
        paths.EnsureCreated();
        Log.Configurar(paths.LogPath);
        ImageStorage.Configurar(paths.ImagesPath);

        Application.ThreadException += (_, e) =>
        {
            Log.Error(e.Exception, "Excepción no controlada en la interfaz");
            MessageBox.Show(
                $"Se produjo un error inesperado.\n\n{e.Exception.Message}\n\nSe registró el detalle en el log.",
                AppBrand.Nombre,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                Log.Error(ex, "Excepción no controlada");
            }
        };

        AppServices? servicios = null;
        var relojInicio = Stopwatch.StartNew();

        using (var splash = new SplashForm())
        {
            splash.Shown += async (_, _) =>
            {
                try
                {
                    IProgress<string> progreso = new Progress<string>(texto =>
                    {
                        if (splash.IsDisposed)
                        {
                            return;
                        }

                        if (splash.InvokeRequired)
                        {
                            splash.BeginInvoke(new Action(() => splash.ActualizarEstado(texto)));
                        }
                        else
                        {
                            splash.ActualizarEstado(texto);
                        }
                    });
                    var resultado = await Task.Run(async () =>
                    {
                        progreso.Report("Preparando la base de datos...");
                        var database = new Database(paths.DatabasePath);
                        var inicializador = new SchemaInitializer(database);
                        await inicializador.InitializeAsync();

                        var svc = new AppServices(paths, database);
                        progreso.Report("Creando copia de seguridad...");
                        try
                        {
                            await svc.Backups.CrearBackupDeInicioAsync();
                        }
                        catch (Exception ex)
                        {
                            // Un backup fallido no debe impedir el arranque.
                            Log.Error(ex, "crear la copia de seguridad de inicio");
                        }

                        progreso.Report("Cargando preferencias...");

                        int tema = 0;
                        try
                        {
                            tema = await svc.Settings.ObtenerIndiceTemaAsync();
                        }
                        catch (Exception ex)
                        {
                            Log.Error(ex, "cargar el tema guardado");
                        }

                        return (Servicios: svc, Tema: tema);
                    });

                    Tema.Iniciar(resultado.Tema);
                    servicios = resultado.Servicios;
                    splash.Close();
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "No se pudo iniciar la aplicación");
                    MessageBox.Show(
                        splash,
                        $"No se pudo iniciar {AppBrand.Nombre}.\n\n{ex.Message}\n\nRevise el log en:\n{paths.LogPath}",
                        AppBrand.Nombre,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    servicios = null;
                    splash.Close();
                }
            };

            Application.Run(splash);
        }

        if (servicios is null)
        {
            return;
        }

        Log.Info($"Aplicación iniciada en {relojInicio.ElapsedMilliseconds} ms.");

        try
        {
            EjecutarConLogin(servicios);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error inesperado durante la ejecución");
            MessageBox.Show(
                $"Ocurrió un error inesperado.\n\n{ex.Message}\n\nRevise el log en:\n{paths.LogPath}",
                AppBrand.Nombre,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static void EjecutarConLogin(AppServices servicios)
    {
        while (true)
        {
            using var login = new LoginForm(servicios);
            if (login.ShowDialog() != DialogResult.OK || login.UsuarioAutenticado is null)
            {
                Log.Info("Aplicación cerrada desde el inicio de sesión.");
                return;
            }

            Usuario usuario = login.UsuarioAutenticado;
            servicios.Sesion.Iniciar(usuario);
            Log.Info($"Sesión iniciada por {usuario.NombreUsuario}.");

            using var principal = new MainForm(servicios);
            Application.Run(principal);

            servicios.Sesion.Cerrar();
            if (!principal.CambioUsuarioSolicitado)
            {
                Log.Info("Aplicación cerrada.");
                return;
            }

            Log.Info("El usuario solicitó cambiar de cuenta.");
        }
    }
}
