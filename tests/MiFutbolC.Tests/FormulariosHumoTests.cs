using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

/// <summary>
/// Prueba de humo: cada ventana del menú abre, carga sus datos y se cierra sin errores, en una
/// paleta clara y una oscura. Atrapa fallos que solo aparecen al cargar (p. ej. una columna mal buscada).
/// </summary>
[Trait("Categoria", "UI")]
public sealed class FormulariosHumoTests : DatabaseTestBase
{
    private static readonly (string Nombre, Func<AppServices, Form> Crear)[] Formularios =
    [
        ("Panel", s => new MiFutbolC.Forms.MainForm(s)),
        ("Calendario", s => new MiFutbolC.Forms.Calendario.CalendarioForm(s)),
        ("Camisetas", s => new MiFutbolC.Forms.Camisetas.CamisetaListForm(s)),
        ("Canchas", s => new MiFutbolC.Forms.Canchas.CanchaListForm(s)),
        ("Botines", s => new MiFutbolC.Forms.Botines.BotinListForm(s)),
        ("Equipos", s => new MiFutbolC.Forms.Equipos.EquiposForm(s)),
        ("Partidos", s => new MiFutbolC.Forms.Partidos.PartidoListForm(s)),
        ("Lesiones", s => new MiFutbolC.Forms.Lesiones.LesionListForm(s)),
        ("Estadísticas: resumen", s => new MiFutbolC.Forms.Estadisticas.EstadisticasForm(s, 0)),
        ("Estadísticas: por mes", s => new MiFutbolC.Forms.Estadisticas.EstadisticasForm(s, 1)),
        ("Estadísticas: grupos", s => new MiFutbolC.Forms.Estadisticas.EstadisticasForm(s, 2)),
        ("Estadísticas: análisis", s => new MiFutbolC.Forms.Estadisticas.EstadisticasForm(s, 3)),
        ("Estadísticas: lesiones", s => new MiFutbolC.Forms.Estadisticas.EstadisticasForm(s, 4)),
        ("Estadísticas: comparar", s => new MiFutbolC.Forms.Estadisticas.EstadisticasForm(s, 5)),
        ("Logros", s => new MiFutbolC.Forms.Logros.LogrosForm(s)),
        ("Finanzas", s => new MiFutbolC.Forms.Finanzas.FinanzasForm(s)),
        ("Torneos", s => new MiFutbolC.Forms.Torneos.TorneosForm(s)),
        ("Temporadas", s => new MiFutbolC.Forms.Temporadas.TemporadasForm(s)),
        ("Bienestar", s => new MiFutbolC.Forms.Bienestar.BienestarForm(s)),
        ("Carrera", s => new MiFutbolC.Forms.Carrera.CarreraForm(s)),
        ("Recordatorios", s => new MiFutbolC.Forms.Recordatorios.RecordatoriosForm(s)),
        ("Colecciones", s => new MiFutbolC.Forms.Colecciones.ColeccionesForm(s)),
        ("Récords", s => new MiFutbolC.Forms.Records.RecordsForm(s)),
        ("Tiendas", s => new MiFutbolC.Forms.Tiendas.TiendasForm(s)),
        ("Multimedia", s => new MiFutbolC.Forms.Media.MediaForm(s)),
        ("Química", s => new MiFutbolC.Forms.Quimica.QuimicaForm(s)),
        ("Resumen compartible", s => new MiFutbolC.Forms.Resumen.ResumenCompartibleForm(s)),
        ("Ranking de amigos", s => new MiFutbolC.Forms.Amigos.AmigosForm(s)),
        ("Ajustes", s => new MiFutbolC.Forms.Ajustes.AjustesForm(s)),
        ("Copias de seguridad", s => new MiFutbolC.Forms.Backups.BackupForm(s)),
        ("Sincronización", s => new MiFutbolC.Forms.Sync.SyncForm(s))
    ];

    private async Task SembrarAsync()
    {
        long camiseta = await CrearCamisetaAsync("Azul");
        long cancha = await CrearCanchaAsync();
        await CrearBotinAsync();
        long partido = await CrearPartidoAsync(cancha, camiseta);
        await CrearPartidoAsync(cancha, camiseta, ajustar: p => p.FechaHora = p.FechaHora.AddMonths(-2));
        // Segunda camiseta y cancha: el comparador A/B solo compara con dos opciones distintas.
        await CrearPartidoAsync(await CrearCanchaAsync(), await CrearCamisetaAsync("Roja"));
        await CrearLesionAsync(camiseta, partido);
        await Services.Quimica.GuardarAsync(new EstadisticaQuimica { PartidoId = partido, Jugador = "Juan", Rating = 7 });
        long tienda = await Services.Tiendas.GuardarAsync(new Tienda { Nombre = "Centro", Rating = 8 });
        await Services.Colecciones.GuardarEquipamientoAsync(new Equipamiento { Marca = "Nike", Precio = 100_00, TiendaId = tienda, Rating = 8 });
        await Services.Media.GuardarAsync(new Media { Titulo = "Video", Entidad = EntidadMedia.Partido, EntidadId = partido });
    }

    [Fact]
    public async Task CadaVentana_AbreYCargaSinErrores_EnTemaClaroYOscuro()
    {
        await SembrarAsync();
        var errores = new List<string>();
        var anterior = UiHelper.MostrarAviso;
        int temaAnterior = Tema.Indice;

        var hilo = new Thread(() =>
        {
            Application.ThreadException += (_, e) => errores.Add($"excepción no controlada: {e.Exception.Message}");
            UiHelper.MostrarAviso = (_, mensaje) => errores.Add(mensaje);
            int clara = Tema.Opciones.ToList().FindIndex(p => !p.Oscura);
            int oscura = Tema.Opciones.ToList().FindIndex(p => p.Oscura);
            foreach (int tema in new[] { clara, oscura })
            {
                Tema.Iniciar(tema);
                foreach (var (nombre, crear) in Formularios)
                {
                    int antes = errores.Count;
                    try
                    {
                        using Form form = crear(Services);
                        form.ShowInTaskbar = false;
                        form.Show();
                        // Las ventanas cargan en Shown con tareas en segundo plano: se bombea hasta que terminen.
                        var fin = DateTime.UtcNow.AddMilliseconds(700);
                        while (DateTime.UtcNow < fin)
                        {
                            Application.DoEvents();
                            Thread.Sleep(10);
                        }
                        form.Close();
                    }
                    catch (Exception ex)
                    {
                        errores.Add(ex.Message);
                    }

                    for (int i = antes; i < errores.Count; i++)
                    {
                        errores[i] = $"{nombre} ({Tema.Actual.Nombre}): {errores[i]}";
                    }
                }
            }
        })
        { IsBackground = true };
        hilo.SetApartmentState(ApartmentState.STA);

        try
        {
            hilo.Start();
            Assert.True(hilo.Join(TimeSpan.FromMinutes(3)), "Alguna ventana quedó bloqueada (¿un diálogo modal?).");
        }
        finally
        {
            UiHelper.MostrarAviso = anterior;
            Tema.Iniciar(temaAnterior);
        }

        Assert.Empty(errores);
    }
}
