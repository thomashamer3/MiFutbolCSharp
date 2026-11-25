using Microsoft.Data.Sqlite;
using MiFutbolC.Data;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

public abstract class DatabaseTestBase : IDisposable
{
    protected DatabaseTestBase()
    {
        Root = Path.Combine(Path.GetTempPath(), "MiFutbolC.Tests", Guid.NewGuid().ToString("N"));
        Paths = new AppPaths(Root);
        Paths.EnsureCreated();
        Database = new Database(Paths.DatabasePath);
        new SchemaInitializer(Database).InitializeAsync().GetAwaiter().GetResult();
        Services = new AppServices(Paths, Database);
    }

    protected string Root { get; }
    protected AppPaths Paths { get; }
    protected Database Database { get; }
    protected AppServices Services { get; }

    protected async Task<long> CrearCamisetaAsync(string nombre = "Camiseta", bool activa = true)
    {
        long id = await Services.Camisetas.GuardarAsync(
            new Camiseta { Nombre = nombre }, esNueva: true, modoAvanzado: false);
        if (!activa)
        {
            await Services.Camisetas.CambiarActivaAsync(id, false);
        }
        return id;
    }

    protected async Task<long> CrearCanchaAsync(string nombre = "Cancha", bool activa = true)
    {
        long id = await Services.Canchas.GuardarAsync(
            new Cancha { Nombre = nombre, Direccion = "Calle 123" },
            esNueva: true,
            modoCompleto: false);
        if (!activa)
        {
            await Services.Canchas.CambiarActivaAsync(id, false);
        }
        return id;
    }

    protected Task<long> CrearBotinAsync(string nombre = "Botín")
        => Services.Botines.GuardarAsync(new Botin { Nombre = nombre }, esNuevo: true);

    protected static Partido PartidoValido(long canchaId, long camisetaId, long? botinId = null) => new()
    {
        CanchaId = canchaId,
        CamisetaId = camisetaId,
        BotinId = botinId,
        FechaHora = new DateTime(2026, 10, 24, 21, 30, 0),
        Goles = 2,
        Asistencias = 1,
        GolesEnContra = 1,
        Resultado = ResultadoPartido.Victoria,
        GolesEquipo = 3,
        GolesRival = 1,
        RendimientoGeneral = 8,
        Cansancio = 6,
        EstadoAnimo = 8,
        Clima = Clima.Despejado,
        TipoPartido = TipoPartido.Amistoso,
        RivalNombre = "Rival",
        TipoRival = "Amistoso",
        FormatoPartido = "Fútbol 5",
        PosicionJugada = "Defensor",
        MinutosJugados = 60,
        Intensidad = 7,
        EstadoCancha = EstadoCancha.Buena,
        Tarjeta = Tarjeta.No,
        DolorFisico = DolorFisico.Ninguna,
        ArbitrajeScore = Arbitraje.Normal,
        RatingTecnico = 7,
        RatingFisico = 7,
        RatingMental = 7,
        AtajasteTodo = AtajasteTodo.NoEspecificado
    };

    protected Task<long> CrearPartidoAsync(
        long canchaId, long camisetaId, long? botinId = null, Action<Partido>? ajustar = null)
    {
        var partido = PartidoValido(canchaId, camisetaId, botinId);
        ajustar?.Invoke(partido);
        return Services.Partidos.GuardarAsync(partido, esNuevo: true);
    }

    protected Task<long> CrearLesionAsync(long camisetaId, long? partidoId = null)
        => Services.Lesiones.GuardarAsync(new Lesion
        {
            Jugador = "Tester",
            Tipo = "Esguince",
            Descripcion = "Molestia leve",
            Fecha = new DateTime(2026, 10, 25, 10, 0, 0),
            CamisetaId = camisetaId,
            Estado = EstadoLesion.Activa,
            PartidoId = partidoId
        }, esNueva: true);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
        catch
        {
            // La limpieza temporal no debe fallar una prueba.
        }
    }
}