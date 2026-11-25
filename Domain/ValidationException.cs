namespace MiFutbolC.Domain;

public sealed class ValidationException : Exception
{
    public ValidationException(string mensaje) : base(mensaje)
    {
    }
}