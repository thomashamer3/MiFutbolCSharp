using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;

namespace MiFutbolC.Tests;

/// <summary>El servicio limita el largo de cada texto de la cancha con el mayor máximo entre el formulario y MiFutbolC (C).</summary>
public sealed class CanchaTextosTests : DatabaseTestBase
{
    public static TheoryData<string, int, string> Campos => new()
    {
        { nameof(Cancha.Nombre), 120, "El nombre no puede superar los 120 caracteres." },
        { nameof(Cancha.Telefono), 40, "El teléfono no puede superar los 40 caracteres." },
        { nameof(Cancha.Direccion), 199, "La dirección no puede superar los 199 caracteres." },
        { nameof(Cancha.Localidad), 100, "La localidad no puede superar los 100 caracteres." },
        // Ruta de archivo: mismo tope que ReferenciaExterna (las rutas de Windows llegan a 260).
        { nameof(Cancha.ImagenRuta), 1024, "La ruta de la imagen no puede superar los 1024 caracteres." }
    };

    [Theory]
    [MemberData(nameof(Campos))]
    public async Task Texto_EnElMaximoSeGuarda_UnoMasSeRechaza(string propiedad, int maximo, string error)
    {
        var prop = typeof(Cancha).GetProperty(propiedad)!;

        Task<long> Guardar(int largo)
        {
            var c = new Cancha { Nombre = "Cancha", Direccion = "Calle 123" };
            prop.SetValue(c, new string('1', largo));
            return Services.Canchas.GuardarAsync(c, esNueva: true, modoCompleto: false);
        }

        long id = await Guardar(maximo);
        var ex = await Assert.ThrowsAsync<ValidationException>(() => Guardar(maximo + 1));

        Assert.True(id > 0);
        Assert.Equal(error, ex.Message);
        Assert.Single(await Services.Canchas.ObtenerListaAsync());
    }
}
