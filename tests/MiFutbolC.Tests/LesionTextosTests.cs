using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;

namespace MiFutbolC.Tests;

/// <summary>El servicio limita el largo de cada texto de la lesión: el MaxLength de la pantalla no protege lo que llega por otros caminos.</summary>
public sealed class LesionTextosTests : DatabaseTestBase
{
    public static TheoryData<string, int, string> Campos => new()
    {
        { nameof(Lesion.Jugador), 100, "El jugador no puede superar los 100 caracteres." },
        { nameof(Lesion.Tipo), 100, "El tipo de lesión no puede superar los 100 caracteres." },
        { nameof(Lesion.Descripcion), 1000, "La descripción no puede superar los 1000 caracteres." }
    };

    [Theory]
    [MemberData(nameof(Campos))]
    public async Task Texto_EnElMaximoSeGuarda_UnoMasSeRechaza(string propiedad, int maximo, string error)
    {
        long camiseta = await CrearCamisetaAsync();
        var prop = typeof(Lesion).GetProperty(propiedad)!;

        Task<long> Guardar(int largo)
        {
            var l = new Lesion
            {
                Jugador = "Tester",
                Tipo = "Esguince",
                Descripcion = "Molestia leve",
                Fecha = new DateTime(2026, 10, 25, 10, 0, 0),
                CamisetaId = camiseta
            };
            prop.SetValue(l, new string('a', largo));
            return Services.Lesiones.GuardarAsync(l, esNueva: true);
        }

        long id = await Guardar(maximo);
        var ex = await Assert.ThrowsAsync<ValidationException>(() => Guardar(maximo + 1));

        Assert.True(id > 0);
        Assert.Equal(error, ex.Message);
        Assert.Single(await Services.Lesiones.ObtenerListaAsync());
    }
}