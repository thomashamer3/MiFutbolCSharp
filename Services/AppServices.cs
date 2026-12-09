using MiFutbolC.Data;
using MiFutbolC.Data.Repositories;
using MiFutbolC.Infrastructure;

namespace MiFutbolC.Services;

public sealed class AppServices
{
    public AppServices(AppPaths paths, Database database)
    {
        Paths = paths;
        Database = database;

        var camisetaRepo = new CamisetaRepository(database);
        var canchaRepo = new CanchaRepository(database);
        var botinRepo = new BotinRepository(database);
        var partidoRepo = new PartidoRepository(database);
        var lesionRepo = new LesionRepository(database);
        var usuarioRepo = new UsuarioRepository(database);
        var settingsRepo = new SettingsRepository(database);

        Camisetas = new CamisetaService(camisetaRepo);
        Canchas = new CanchaService(canchaRepo);
        Botines = new BotinService(botinRepo);
        Partidos = new PartidoService(partidoRepo, canchaRepo, camisetaRepo, botinRepo);
        Lesiones = new LesionService(lesionRepo, camisetaRepo, partidoRepo, canchaRepo);
        Usuarios = new UsuarioService(usuarioRepo);
        Settings = new SettingsService(settingsRepo);
        Sesion = new SesionActual();
        Sync = new SyncService(database);
        Estadisticas = new EstadisticasService(new EstadisticasRepository(database), partidoRepo);
        Backups = new BackupService(paths, database);
        Exportacion = new ExportacionService(database);
        Recordatorios = new RecordatorioService(new RecordatorioRepository(database), Partidos);
        Finanzas = new FinanzasService(new FinanzasRepository(database));
        Bienestar = new BienestarService(new BienestarRepository(database), Estadisticas);
        Carrera = new CarreraService(new CarreraRepository(database), Estadisticas, Lesiones);
        Equipos = new EquipoService(new EquipoRepository(database));
        Torneos = new TorneoService(new TorneoRepository(database));
        Temporadas = new TemporadaService(new TemporadaRepository(database), Partidos, Lesiones, Finanzas, Torneos);
        Amigos = new AmigosService(new AmigoRepository(database), Estadisticas);
        Colecciones = new ColeccionesService(new ColeccionesRepository(database));
        Tiendas = new TiendaService(new TiendaRepository(database));
        Media = new MediaService(new MediaRepository(database));
        Quimica = new QuimicaService(new QuimicaRepository(database));
    }

    public AppPaths Paths { get; }
    public Database Database { get; }
    public CamisetaService Camisetas { get; }
    public CanchaService Canchas { get; }
    public BotinService Botines { get; }
    public PartidoService Partidos { get; }
    public LesionService Lesiones { get; }
    public UsuarioService Usuarios { get; }
    public SettingsService Settings { get; }
    public SesionActual Sesion { get; }
    public SyncService Sync { get; }
    public EstadisticasService Estadisticas { get; }
    public BackupService Backups { get; }
    public ExportacionService Exportacion { get; }
    public RecordatorioService Recordatorios { get; }
    public FinanzasService Finanzas { get; }
    public BienestarService Bienestar { get; }
    public CarreraService Carrera { get; }
    public EquipoService Equipos { get; }
    public TorneoService Torneos { get; }
    public TemporadaService Temporadas { get; }
    public AmigosService Amigos { get; }
    public ColeccionesService Colecciones { get; }
    public TiendaService Tiendas { get; }
    public MediaService Media { get; }
    public QuimicaService Quimica { get; }
}