using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Rules;
using System.Globalization;
using System.Text.Json;

namespace MiFutbolC.Tests;

/// <summary>
/// Values that are stored or read back keep the invariant format whatever the Windows culture is.
/// th-TH uses the Buddhist calendar by default, so a culture-dependent "yyyy" writes 2569 instead of 2026.
/// </summary>
public sealed class CulturaPersistenciaTests : DatabaseTestBase
{
    internal static IDisposable Cultura(string nombre) => new CulturaTemporal(nombre);

    [Fact]
    public void CalcularMesAnio_EsIsoAunqueLaCulturaUseOtroCalendario()
    {
        using var _ = Cultura("th-TH");

        Assert.Equal("2026-10", PartidoRules.CalcularMesAnio(new DateTime(2026, 10, 24, 21, 30, 0)));
    }

    [Fact]
    public async Task Usuario_FechasSeGuardanEnIsoYSeLeenBienEnCualquierCultura()
    {
        long id;
        using (Cultura("th-TH"))
        {
            id = await Services.Usuarios.GuardarAsync(
                new Usuario { NombreUsuario = "jugador", NombreVisible = "Jugador", SinPassword = true, Activo = true },
                passwordNueva: null, esNuevo: true, quitarPassword: true);
            await Services.Usuarios.AutenticarAsync("jugador", password: "", ingresarSinPassword: true);
        }

        string creado = (string)(await EscalarAsync($"SELECT creado_en FROM usuario WHERE id = {id};"))!;
        string acceso = (string)(await EscalarAsync($"SELECT ultimo_acceso FROM usuario WHERE id = {id};"))!;
        Assert.StartsWith(DateTime.Now.Year + "-", creado);
        Assert.StartsWith(DateTime.Now.Year + "-", acceso);

        using (Cultura("th-TH"))
        {
            Usuario leido = await Services.Usuarios.AutenticarAsync("jugador", password: "", ingresarSinPassword: true);
            Assert.Equal(DateTime.Now.Year, leido.CreadoEn.Year);
            Assert.Equal(DateTime.Now.Year, leido.UltimoAcceso!.Value.Year);
        }
    }

    [Fact]
    public async Task Usuario_FechaLegadaEnFormatoLocalSigueLeyendose()
    {
        long id = await Services.Usuarios.GuardarAsync(
            new Usuario { NombreUsuario = "legado", NombreVisible = "Legado", SinPassword = true, Activo = true },
            passwordNueva: null, esNuevo: true, quitarPassword: true);
        string legado = new DateTime(2025, 3, 4, 5, 6, 7).ToString(CultureInfo.CurrentCulture);
        await EscalarAsync($"UPDATE usuario SET creado_en = '{legado}' WHERE id = {id};");

        Usuario leido = await Services.Usuarios.AutenticarAsync("legado", password: "", ingresarSinPassword: true);

        Assert.Equal(new DateTime(2025, 3, 4, 5, 6, 7), leido.CreadoEn);
    }

    [Fact]
    public async Task ExportarJson_FechaDeExportacionEsIso()
    {
        string destino = Path.Combine(Root, "todo.json");
        using (Cultura("th-TH"))
        {
            await Services.Exportacion.ExportarJsonAsync(destino);
        }

        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(destino));
        string exportado = doc.RootElement.GetProperty("exportado").GetString()!;
        Assert.True(DateTime.TryParseExact(exportado, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out DateTime fecha), exportado);
        Assert.Equal(DateTime.Now.Year, fecha.Year);
    }

    [Fact]
    public async Task Backup_NombreUsaElAnioGregoriano()
    {
        string ruta;
        using (Cultura("th-TH"))
        {
            ruta = await Services.Backups.CrearAsync("manual");
        }

        Assert.StartsWith($"backup_{DateTime.Now.Year}", Path.GetFileName(ruta));
        Assert.EndsWith("_manual.db", ruta);
        Assert.True(File.Exists(ruta));
    }

    private async Task<object?> EscalarAsync(string sql)
    {
        await using var cn = await Database.OpenAsync();
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        return await cmd.ExecuteScalarAsync();
    }

    private sealed class CulturaTemporal : IDisposable
    {
        private readonly CultureInfo _previa = CultureInfo.CurrentCulture;

        public CulturaTemporal(string nombre) => CultureInfo.CurrentCulture = new CultureInfo(nombre);

        public void Dispose() => CultureInfo.CurrentCulture = _previa;
    }
}
