namespace MiFutbolC.Domain.Entities;

public sealed class Botin
{
    public long Id { get; set; }
    public string Nombre { get; set; } = "";
    public bool Activa { get; set; } = true;
    public bool Sorteada { get; set; }
    public string ImagenRuta { get; set; } = "";

    public override string ToString() => Nombre;
}