namespace MiFutbolC.Domain.Entities;

public sealed class Usuario
{
    public long Id { get; set; }

    public string NombreUsuario { get; set; } = "";

    public string NombreVisible { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    public string PasswordSalt { get; set; } = "";

    public bool SinPassword { get; set; }

    public bool Activo { get; set; } = true;

    public DateTime CreadoEn { get; set; }

    public DateTime? UltimoAcceso { get; set; }

    public string NombreMostrar
        => string.IsNullOrWhiteSpace(NombreVisible) ? NombreUsuario : NombreVisible;

    public bool TienePassword
        => !SinPassword && !string.IsNullOrWhiteSpace(PasswordHash);
}