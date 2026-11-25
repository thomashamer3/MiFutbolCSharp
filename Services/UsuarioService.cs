using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Infrastructure;
using System.Text.RegularExpressions;

namespace MiFutbolC.Services;

public sealed class UsuarioService
{
    private static readonly Regex FormatoUsuario = new(
        @"^[\p{L}\p{N}._-]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly UsuarioRepository _repo;

    public UsuarioService(UsuarioRepository repo) => _repo = repo;

    public Task<List<Usuario>> ListarAsync(CancellationToken ct = default) => _repo.GetAllAsync(ct);

    public Task<Usuario?> ObtenerAsync(long id, CancellationToken ct = default) => _repo.GetByIdAsync(id, ct);

    public Task<int> ContarAsync(CancellationToken ct = default) => _repo.CountAsync(ct);

    public async Task<Usuario> AutenticarAsync(
        string nombreUsuario,
        string? password,
        bool ingresarSinPassword,
        CancellationToken ct = default)
    {
        string nombre = (nombreUsuario ?? "").Trim();
        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw new ValidationException("Ingrese el nombre de usuario.");
        }

        Usuario usuario = await _repo.GetByNombreAsync(nombre, ct)
            ?? throw new ValidationException("El usuario no existe. Cree una cuenta para continuar.");

        if (!usuario.Activo)
        {
            throw new ValidationException("La cuenta está desactivada. Contacte al administrador local.");
        }

        bool cuentaSinPassword = usuario.SinPassword || string.IsNullOrWhiteSpace(usuario.PasswordHash);
        if (ingresarSinPassword)
        {
            if (!cuentaSinPassword)
            {
                throw new ValidationException(
                    "Esta cuenta tiene contraseña. Escriba su contraseña para ingresar.");
            }
        }
        else if (!cuentaSinPassword)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ValidationException("Ingrese la contraseña de la cuenta.");
            }

            if (!await Task.Run(
                    () => PasswordHasher.Verificar(password, usuario.PasswordHash, usuario.PasswordSalt),
                    ct))
            {
                throw new ValidationException("La contraseña no es correcta.");
            }
        }

        DateTime ahora = DateTime.Now;
        await _repo.ActualizarUltimoAccesoAsync(usuario.Id, ahora, ct);
        usuario.UltimoAcceso = ahora;
        return usuario;
    }

    public async Task<long> GuardarAsync(
        Usuario usuario,
        string? passwordNueva,
        bool esNuevo,
        bool quitarPassword,
        CancellationToken ct = default)
    {
        Normalizar(usuario);
        ValidarDatos(usuario);

        if (await _repo.ExisteNombreAsync(usuario.NombreUsuario, esNuevo ? null : usuario.Id, ct))
        {
            throw new ValidationException("Ya existe una cuenta con ese nombre de usuario.");
        }

        Usuario? existente = esNuevo ? null : await _repo.GetByIdAsync(usuario.Id, ct);
        if (!esNuevo && existente is null)
        {
            throw new ValidationException("La cuenta que intenta editar ya no existe.");
        }

        if (quitarPassword || usuario.SinPassword)
        {
            usuario.SinPassword = true;
            usuario.PasswordHash = "";
            usuario.PasswordSalt = "";
        }
        else if (!string.IsNullOrWhiteSpace(passwordNueva))
        {
            ValidarPassword(passwordNueva);
            (string hash, string sal) = await Task.Run(
                () => PasswordHasher.Crear(passwordNueva), ct);
            usuario.PasswordHash = hash;
            usuario.PasswordSalt = sal;
            usuario.SinPassword = false;
        }
        else if (esNuevo)
        {
            throw new ValidationException("Defina una contraseña o marque la opción Sin contraseña.");
        }
        else if (existente!.TienePassword)
        {
            usuario.PasswordHash = existente.PasswordHash;
            usuario.PasswordSalt = existente.PasswordSalt;
            usuario.SinPassword = false;
        }
        else
        {
            throw new ValidationException(
                "Esta cuenta no tiene contraseña. Escriba una nueva o mantenga la opción Sin contraseña.");
        }

        usuario.NombreVisible = string.IsNullOrWhiteSpace(usuario.NombreVisible)
            ? usuario.NombreUsuario
            : usuario.NombreVisible;

        if (esNuevo)
        {
            usuario.CreadoEn = DateTime.Now;
            usuario.Id = await _repo.InsertAsync(usuario, ct);
            return usuario.Id;
        }

        await _repo.UpdateAsync(usuario, ct);
        return usuario.Id;
    }

    public async Task EliminarAsync(long id, CancellationToken ct = default)
    {
        if (await _repo.GetByIdAsync(id, ct) is null)
        {
            throw new ValidationException("La cuenta ya no existe.");
        }

        int total = await _repo.CountAsync(ct);
        if (total <= 1)
        {
            throw new ValidationException("Debe existir al menos una cuenta local.");
        }

        await _repo.DeleteAsync(id, ct);
    }

    private static void Normalizar(Usuario usuario)
    {
        usuario.NombreUsuario = (usuario.NombreUsuario ?? "").Trim();
        usuario.NombreVisible = (usuario.NombreVisible ?? "").Trim();
    }

    private static void ValidarDatos(Usuario usuario)
    {
        if (string.IsNullOrWhiteSpace(usuario.NombreUsuario))
        {
            throw new ValidationException("El nombre de usuario es obligatorio.");
        }

        if (usuario.NombreUsuario.Length is < 3 or > 40)
        {
            throw new ValidationException("El usuario debe tener entre 3 y 40 caracteres.");
        }

        if (!FormatoUsuario.IsMatch(usuario.NombreUsuario))
        {
            throw new ValidationException(
                "El usuario solo puede contener letras, números, punto, guion y guion bajo.");
        }

        if (usuario.NombreVisible.Length > 80)
        {
            throw new ValidationException("El nombre visible no puede superar los 80 caracteres.");
        }
    }

    private static void ValidarPassword(string password)
    {
        if (password.Length < 6)
        {
            throw new ValidationException("La contraseña debe tener al menos 6 caracteres.");
        }

        if (password.Length > 100)
        {
            throw new ValidationException("La contraseña no puede superar los 100 caracteres.");
        }
    }
}
