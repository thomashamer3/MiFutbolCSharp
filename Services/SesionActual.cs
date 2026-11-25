using MiFutbolC.Domain.Entities;

namespace MiFutbolC.Services;

public sealed class SesionActual
{
    public Usuario? Usuario { get; private set; }

    public bool Iniciada => Usuario is not null;

    public string NombreMostrar => Usuario?.NombreMostrar ?? "Invitado";

    public void Iniciar(Usuario usuario) => Usuario = usuario;

    public void Actualizar(Usuario usuario)
    {
        if (Usuario?.Id == usuario.Id)
        {
            Usuario = usuario;
        }
    }

    public void Cerrar() => Usuario = null;
}
