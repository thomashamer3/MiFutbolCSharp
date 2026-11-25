using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Infrastructure;

namespace MiFutbolC.Tests;

public sealed class UsuarioTests : DatabaseTestBase
{
    [Fact]
    public async Task CuentaSinPassword_PuedeIngresarSinClave()
    {
        var usuario = new Usuario
        {
            NombreUsuario = "jugador.local",
            NombreVisible = "Jugador Local",
            SinPassword = true,
            Activo = true
        };

        long id = await Services.Usuarios.GuardarAsync(
            usuario, passwordNueva: null, esNuevo: true, quitarPassword: true);

        Usuario autenticado = await Services.Usuarios.AutenticarAsync(
            "JUGADOR.LOCAL", password: "", ingresarSinPassword: true);

        Assert.Equal(id, autenticado.Id);
        Assert.Equal("Jugador Local", autenticado.NombreMostrar);
        Assert.False(autenticado.TienePassword);
        Assert.NotNull(autenticado.UltimoAcceso);
    }

    [Fact]
    public async Task CuentaConPassword_ValidaLaClaveCorrecta()
    {
        var usuario = new Usuario
        {
            NombreUsuario = "protegido",
            NombreVisible = "Cuenta protegida",
            Activo = true
        };

        await Services.Usuarios.GuardarAsync(
            usuario, passwordNueva: "clave123", esNuevo: true, quitarPassword: false);

        await Assert.ThrowsAsync<ValidationException>(() =>
            Services.Usuarios.AutenticarAsync("protegido", "incorrecta", false));

        Usuario autenticado = await Services.Usuarios.AutenticarAsync("protegido", "clave123", false);
        Assert.Equal("protegido", autenticado.NombreUsuario);
        Assert.True(autenticado.TienePassword);
        Assert.NotEqual("clave123", autenticado.PasswordHash);
    }

    [Fact]
    public async Task CuentaConPassword_NoPermiteEntrarSinClave()
    {
        var usuario = new Usuario
        {
            NombreUsuario = "seguro",
            NombreVisible = "Seguro",
            Activo = true
        };

        await Services.Usuarios.GuardarAsync(
            usuario, passwordNueva: "clave123", esNuevo: true, quitarPassword: false);

        await Assert.ThrowsAsync<ValidationException>(() =>
            Services.Usuarios.AutenticarAsync("seguro", "", ingresarSinPassword: true));
    }

    [Fact]
    public async Task NombreDeUsuarioDuplicado_EsRechazado()
    {
        await Services.Usuarios.GuardarAsync(
            new Usuario { NombreUsuario = "repetido", Activo = true },
            passwordNueva: "clave123",
            esNuevo: true,
            quitarPassword: false);

        await Assert.ThrowsAsync<ValidationException>(() =>
            Services.Usuarios.GuardarAsync(
                new Usuario { NombreUsuario = "REPETIDO", Activo = true },
                passwordNueva: "otra123",
                esNuevo: true,
                quitarPassword: false));
    }

    [Fact]
    public async Task Tema_SeGuardaYRecupera()
    {
        Assert.Equal(0, await Services.Settings.ObtenerIndiceTemaAsync());

        await Services.Settings.GuardarIndiceTemaAsync(6);
        Assert.Equal(6, await Services.Settings.ObtenerIndiceTemaAsync());

        await Services.Settings.GuardarIndiceTemaAsync(3);
        Assert.Equal(3, await Services.Settings.ObtenerIndiceTemaAsync());
    }

    [Fact]
    public void AppPaths_UsaUnaBaseDeDatosPropia()
    {
        var paths = new AppPaths();
        Assert.Equal("mifutbolcsharp.db", Path.GetFileName(paths.DatabasePath));
        Assert.EndsWith("MiFutbolCSharp", paths.RootPath, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PasswordHasher_GeneraSalYVerifica()
    {
        (string hash, string sal) = PasswordHasher.Crear("clave-segura");
        Assert.NotEmpty(hash);
        Assert.NotEmpty(sal);
        Assert.True(PasswordHasher.Verificar("clave-segura", hash, sal));
        Assert.False(PasswordHasher.Verificar("otra-clave", hash, sal));
    }
}
