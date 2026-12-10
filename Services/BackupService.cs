using Microsoft.Data.Sqlite;
using MiFutbolC.Data;
using MiFutbolC.Domain;
using MiFutbolC.Infrastructure;

namespace MiFutbolC.Services;

/// <summary>
/// Copias de seguridad de la base SQLite con la API de backup en línea:
/// copia de inicio (una por día, últimos 7 días), copias manuales y restauración.
/// </summary>
public sealed class BackupService
{
    private const string SufijoInicio = "inicio";

    private const int DiasConservados = 7;

    private readonly AppPaths _paths;

    private readonly Database _db;

    public BackupService(AppPaths paths, Database db)
    {
        _paths = paths;
        _db = db;
    }

    public async Task<string> CrearAsync(string sufijo, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_paths.BackupsPath);
        // Invariant: backups are rotated by name order, so the name must not depend on the Windows calendar.
        string destino = Path.Combine(_paths.BackupsPath,
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"backup_{DateTime.Now:yyyyMMdd_HHmmss}_{sufijo}.db"));

        await using (var origen = await _db.OpenAsync(ct))
        await using (var copia = AbrirSinPool(destino, SqliteOpenMode.ReadWriteCreate))
        {
            copia.Open();
            origen.BackupDatabase(copia);
            // Un solo archivo autocontenido: sin -wal ni -shm al lado.
            Ejecutar(copia, "PRAGMA journal_mode = DELETE;");
        }

        Log.Info($"Copia de seguridad creada: {destino}");
        return destino;
    }

    public async Task<string?> CrearBackupDeInicioAsync()
    {
        await using (var cn = await _db.OpenAsync())
        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT EXISTS(SELECT 1 FROM camiseta) OR EXISTS(SELECT 1 FROM cancha)
                    OR EXISTS(SELECT 1 FROM botin) OR EXISTS(SELECT 1 FROM partido)
                    OR EXISTS(SELECT 1 FROM lesion);
                """;
            if (Convert.ToInt64(await cmd.ExecuteScalarAsync()) == 0)
            {
                return null;
            }
        }

        // Primero se crea la nueva y después se borra la anterior del día: si la copia falla, no se pierde la de hoy.
        string ruta = await CrearAsync(SufijoInicio);
        foreach (var previo in Directory.GetFiles(_paths.BackupsPath,
                     string.Create(System.Globalization.CultureInfo.InvariantCulture, $"backup_{DateTime.Now:yyyyMMdd}_*_{SufijoInicio}.db")))
        {
            if (!string.Equals(Path.GetFullPath(previo), Path.GetFullPath(ruta), StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(previo);
            }
        }

        // Solo se podan las copias automáticas; las manuales y pre_restaurar las borra el usuario.
        var viejas = Directory.GetFiles(_paths.BackupsPath, $"backup_*_{SufijoInicio}.db")
            .Select(Path.GetFileName)
            .OrderByDescending(n => n, StringComparer.Ordinal)
            .Skip(DiasConservados);
        foreach (var nombre in viejas)
        {
            File.Delete(Path.Combine(_paths.BackupsPath, nombre!));
        }

        return ruta;
    }

    public IReadOnlyList<FileInfo> Listar()
    {
        var carpeta = new DirectoryInfo(_paths.BackupsPath);
        if (!carpeta.Exists)
        {
            return [];
        }

        // El nombre empieza con yyyyMMdd_HHmmss: el orden alfabético es el cronológico.
        return carpeta.GetFiles("backup_*.db")
            .OrderByDescending(f => f.Name, StringComparer.Ordinal)
            .ToList();
    }

    public async Task RestaurarAsync(string origen, CancellationToken ct = default)
    {
        if (!File.Exists(origen))
        {
            throw new ValidationException($"No se encontró el archivo de copia:\n{origen}");
        }
        if (string.Equals(Path.GetFullPath(origen), Path.GetFullPath(_db.DatabasePath), StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("El archivo elegido es la base de datos en uso; elija una copia de seguridad.");
        }

        Validar(origen);

        string previa = await CrearAsync("pre_restaurar", ct);
        try
        {
            await CopiarSobreLaActualAsync(origen, ct);
        }
        catch (Exception ex)
        {
            // La copia o la migración fallaron con la base ya reemplazada: se vuelve a la previa.
            Log.Error(ex, "restaurar la copia de seguridad; se recupera la base previa");
            await CopiarSobreLaActualAsync(previa, CancellationToken.None);
            throw new ValidationException(
                $"No se pudo restaurar la copia y se recuperó la base que había antes.\n\n{ex.Message}");
        }

        Log.Info($"Base restaurada desde: {origen}");
    }

    private async Task CopiarSobreLaActualAsync(string origen, CancellationToken ct)
    {
        SqliteConnection.ClearAllPools();
        await using (var fuente = AbrirSinPool(origen, SqliteOpenMode.ReadOnly))
        await using (var actual = AbrirSinPool(_db.DatabasePath, SqliteOpenMode.ReadWrite))
        {
            fuente.Open();
            actual.Open();
            // En modo WAL la copia falla si los tamaños de página difieren; Database.OpenAsync lo reactiva luego.
            Ejecutar(actual, "PRAGMA journal_mode = DELETE;");
            fuente.BackupDatabase(actual);
        }

        await new SchemaInitializer(_db).InitializeAsync(ct);
    }

    private static void Validar(string origen)
    {
        try
        {
            using var cn = AbrirSinPool(origen, SqliteOpenMode.ReadOnly);
            cn.Open();
            using var cmd = cn.CreateCommand();
            cmd.CommandText = "PRAGMA integrity_check;";
            if (!string.Equals(cmd.ExecuteScalar() as string, "ok", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException("El archivo está dañado (falló la verificación de integridad). No se restauró nada.");
            }

            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'partido';";
            if (Convert.ToInt64(cmd.ExecuteScalar()) == 0)
            {
                throw new ValidationException("El archivo no es una base de MiFutbolC (no tiene la tabla de partidos). No se restauró nada.");
            }
        }
        catch (SqliteException ex)
        {
            throw new ValidationException($"El archivo no es una base de datos SQLite legible. No se restauró nada.\n\n{ex.Message}");
        }
    }

    private static SqliteConnection AbrirSinPool(string ruta, SqliteOpenMode modo) => new(
        new SqliteConnectionStringBuilder { DataSource = ruta, Mode = modo, Pooling = false }.ToString());

    private static void Ejecutar(SqliteConnection cn, string sql)
    {
        using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }
}