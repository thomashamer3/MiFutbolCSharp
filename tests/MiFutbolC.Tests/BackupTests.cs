using Microsoft.Data.Sqlite;
using MiFutbolC.Domain;

namespace MiFutbolC.Tests;

public sealed class BackupTests : DatabaseTestBase
{
    private static long Contar(string ruta, string tabla)
    {
        using var cn = new SqliteConnection($"Data Source={ruta};Mode=ReadOnly;Pooling=False");
        cn.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(*) FROM {tabla};";
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    private async Task CargarDatosAsync()
    {
        long camiseta = await CrearCamisetaAsync();
        long cancha = await CrearCanchaAsync();
        await CrearPartidoAsync(cancha, camiseta);
    }

    [Fact]
    public async Task Crear_ProduceArchivoValidoConLosMismosDatos()
    {
        await CargarDatosAsync();

        string ruta = await Services.Backups.CrearAsync("manual");

        Assert.True(File.Exists(ruta));
        Assert.StartsWith(Paths.BackupsPath, ruta);
        Assert.EndsWith("_manual.db", ruta);
        Assert.Equal(1, Contar(ruta, "partido"));
        Assert.Equal(1, Contar(ruta, "camiseta"));
        Assert.Contains(Services.Backups.Listar(), f => f.FullName == ruta);
    }

    [Fact]
    public async Task BackupDeInicio_NoSeCreaConBaseVacia()
    {
        Assert.Null(await Services.Backups.CrearBackupDeInicioAsync());
        Assert.Empty(Services.Backups.Listar());
    }

    [Fact]
    public async Task BackupDeInicio_ReemplazaElDelDiaYConservaSieteDias()
    {
        await CargarDatosAsync();
        string hoy = DateTime.Now.ToString("yyyyMMdd");
        string previoHoy = Path.Combine(Paths.BackupsPath, $"backup_{hoy}_000001_inicio.db");
        File.WriteAllText(previoHoy, "viejo");
        for (int dia = 1; dia <= 10; dia++)
        {
            File.WriteAllText(Path.Combine(Paths.BackupsPath, $"backup_202001{dia:00}_120000_inicio.db"), "x");
        }
        string manualViejo = Path.Combine(Paths.BackupsPath, "backup_20190101_120000_manual.db");
        File.WriteAllText(manualViejo, "x");

        string? ruta = await Services.Backups.CrearBackupDeInicioAsync();

        Assert.NotNull(ruta);
        Assert.False(File.Exists(previoHoy));
        var inicio = Services.Backups.Listar().Where(f => f.Name.EndsWith("_inicio.db")).Select(f => f.Name).ToList();
        Assert.Equal(7, inicio.Count);
        Assert.Equal(Path.GetFileName(ruta), inicio[0]);
        Assert.Equal("backup_20200110_120000_inicio.db", inicio[1]);
        Assert.Equal("backup_20200105_120000_inicio.db", inicio[^1]);
        Assert.True(File.Exists(manualViejo));
    }

    [Theory]
    [InlineData("no soy una base de datos")]
    [InlineData(null)]
    public async Task Restaurar_ArchivoInvalido_LanzaYDejaLaBaseIntacta(string? contenido)
    {
        await CargarDatosAsync();
        string invalido = Path.Combine(Root, "invalido.db");
        if (contenido is null)
        {
            // SQLite válido pero sin la tabla partido.
            using var cn = new SqliteConnection($"Data Source={invalido};Pooling=False");
            cn.Open();
            using var cmd = cn.CreateCommand();
            cmd.CommandText = "CREATE TABLE otra (id INTEGER);";
            cmd.ExecuteNonQuery();
        }
        else
        {
            File.WriteAllText(invalido, contenido);
        }

        await Assert.ThrowsAsync<ValidationException>(() => Services.Backups.RestaurarAsync(invalido));

        Assert.Equal(1, Contar(Paths.DatabasePath, "partido"));
        Assert.Empty(Services.Backups.Listar());
    }

    [Fact]
    public async Task Restaurar_BackupValido_RecuperaLosDatos()
    {
        await CargarDatosAsync();
        string copia = await Services.Backups.CrearAsync("manual");
        long camiseta = await CrearCamisetaAsync("Otra");
        long cancha = await CrearCanchaAsync("Otra");
        await CrearPartidoAsync(cancha, camiseta);
        Assert.Equal(2, Contar(Paths.DatabasePath, "partido"));

        await Services.Backups.RestaurarAsync(copia);

        Assert.Equal(1, Contar(Paths.DatabasePath, "partido"));
        Assert.Contains(Services.Backups.Listar(), f => f.Name.EndsWith("_pre_restaurar.db"));
        // La base sigue operativa después de restaurar.
        await CrearCamisetaAsync("Después");
        Assert.Equal(2, Contar(Paths.DatabasePath, "camiseta"));
    }

    [Fact]
    public async Task Restaurar_MigracionFallida_RecuperaLaBasePrevia()
    {
        await CargarDatosAsync();
        // Pasa la validación (SQLite íntegro con tabla partido) pero rompe la migración: no se indexa una vista.
        string rara = Path.Combine(Root, "incompatible.db");
        using (var cn = new SqliteConnection($"Data Source={rara};Pooling=False"))
        {
            cn.Open();
            using var cmd = cn.CreateCommand();
            cmd.CommandText = "CREATE TABLE partido (x INTEGER); CREATE VIEW camiseta AS SELECT 1 AS nombre, 1 AS activa;";
            cmd.ExecuteNonQuery();
        }

        var error = await Assert.ThrowsAsync<ValidationException>(() => Services.Backups.RestaurarAsync(rara));

        Assert.Contains("se recuperó", error.Message);
        Assert.Equal(1, Contar(Paths.DatabasePath, "partido"));
        await CrearCamisetaAsync("Después");
        Assert.Equal(2, Contar(Paths.DatabasePath, "camiseta"));
    }

    [Fact]
    public async Task BackupDeInicio_DosVecesElMismoDia_DejaUnaSola()
    {
        await CargarDatosAsync();
        await Services.Backups.CrearBackupDeInicioAsync();
        await Task.Delay(1100);
        string? segunda = await Services.Backups.CrearBackupDeInicioAsync();

        var deHoy = Services.Backups.Listar().Where(f => f.Name.EndsWith("_inicio.db")).ToList();
        Assert.Single(deHoy);
        Assert.Equal(Path.GetFileName(segunda), deHoy[0].Name);
    }
}
