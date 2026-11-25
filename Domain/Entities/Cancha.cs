namespace MiFutbolC.Domain.Entities;

public sealed class Cancha
{
    public long Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Localidad { get; set; } = "";
    public int TipoCancha { get; set; }
    public int Superficie { get; set; }
    public int TechadaEstado { get; set; } = 2;
    public bool TieneIluminacion { get; set; }
    public int HorarioAperturaMin { get; set; } = -1;
    public int HorarioCierreMin { get; set; } = -1;
    public int PrecioDiaCentavos { get; set; }
    public int PrecioNocheCentavos { get; set; }
    public bool TieneVestuarios { get; set; }
    public bool TieneDuchas { get; set; }
    public bool TieneBuffet { get; set; }
    public bool TieneEstacionamiento { get; set; }
    public int CantidadCanchas { get; set; } = 1;
    public string Descripcion { get; set; } = "";
    public string ImagenRuta { get; set; } = "";
    public bool Activa { get; set; } = true;

    public override string ToString() => Nombre;
}