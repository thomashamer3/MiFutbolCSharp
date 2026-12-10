using System.Security.Cryptography;

namespace MiFutbolC.Infrastructure;

/// <summary>
/// Hash de contraseñas locales con PBKDF2-SHA256. Cada contraseña utiliza
/// una sal aleatoria distinta y la comparación es de tiempo constante.
/// </summary>
public static class PasswordHasher
{
    private const int Iteraciones = 120_000;

    private const int LargoSal = 16;

    private const int LargoHash = 32;

    public static (string Hash, string Sal) Crear(string password)
    {
        byte[] sal = RandomNumberGenerator.GetBytes(LargoSal);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            sal,
            Iteraciones,
            HashAlgorithmName.SHA256,
            LargoHash);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(sal));
    }

    public static bool Verificar(string password, string hashBase64, string salBase64)
    {
        if (string.IsNullOrWhiteSpace(hashBase64) || string.IsNullOrWhiteSpace(salBase64))
        {
            return false;
        }

        try
        {
            byte[] hashEsperado = Convert.FromBase64String(hashBase64);
            byte[] sal = Convert.FromBase64String(salBase64);
            byte[] hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
                password,
                sal,
                Iteraciones,
                HashAlgorithmName.SHA256,
                hashEsperado.Length);
            return CryptographicOperations.FixedTimeEquals(hashEsperado, hashCalculado);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}