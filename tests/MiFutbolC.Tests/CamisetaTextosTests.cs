using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;

namespace MiFutbolC.Tests;

/// <summary>El servicio limita el largo de cada texto de la camiseta con el mayor máximo entre el formulario y MiFutbolC (C).</summary>
public sealed class CamisetaTextosTests : DatabaseTestBase
{
    public static TheoryData<string, int, string> Campos => new()
    {
        { nameof(Camiseta.ColorPrincipal), 80, "El color principal no puede superar los 80 caracteres." },
        { nameof(Camiseta.ColorSecundario), 80, "El color secundario no puede superar los 80 caracteres." },
        { nameof(Camiseta.Marca), 80, "La marca no puede superar los 80 caracteres." },
        { nameof(Camiseta.Modelo), 80, "El modelo no puede superar los 80 caracteres." },
        { nameof(Camiseta.Temporada), 39, "La temporada no puede superar los 39 caracteres." },
        { nameof(Camiseta.EstadoFisico), 39, "El estado físico no puede superar los 39 caracteres." },
        { nameof(Camiseta.Proveedor), 119, "El proveedor no puede superar los 119 caracteres." },
        { nameof(Camiseta.RegaloDe), 100, "El regalo de no puede superar los 100 caracteres." },
        // Ruta de archivo: mismo tope que ReferenciaExterna (las rutas de Windows llegan a 260).
        { nameof(Camiseta.ImagenRuta), 1024, "La ruta de la imagen no puede superar los 1024 caracteres." }
    };

    [Theory]
    [MemberData(nameof(Campos))]
    public async Task Texto_EnElMaximoSeGuarda_UnoMasSeRechaza(string propiedad, int maximo, string error)
    {
        var prop = typeof(Camiseta).GetProperty(propiedad)!;

        Task<long> Guardar(int largo)
        {
            var c = new Camiseta { Nombre = "Camiseta", FueRegalo = true, RegaloDe = "Tío" };
            prop.SetValue(c, new string('a', largo));
            return Services.Camisetas.GuardarAsync(c, esNueva: true, modoAvanzado: false);
        }

        long id = await Guardar(maximo);
        var ex = await Assert.ThrowsAsync<ValidationException>(() => Guardar(maximo + 1));

        Assert.True(id > 0);
        Assert.Equal(error, ex.Message);
        Assert.Single(await Services.Camisetas.ObtenerListaAsync());
    }
}
