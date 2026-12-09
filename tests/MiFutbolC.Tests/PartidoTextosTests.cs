using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;

namespace MiFutbolC.Tests;

/// <summary>
/// El servicio limita el largo de cada texto del partido con el mayor máximo entre el formulario y MiFutbolC (C):
/// el MaxLength de la pantalla no protege lo que llega por otros caminos.
/// </summary>
public sealed class PartidoTextosTests : DatabaseTestBase
{
    public static TheoryData<string, int, string> Campos => new()
    {
        { nameof(Partido.GolesDetalle), 511, "El detalle de los goles no puede superar los 511 caracteres." },
        { nameof(Partido.AsistenciasDetalle), 511, "El detalle de las asistencias no puede superar los 511 caracteres." },
        { nameof(Partido.ComentarioPersonal), 511, "El comentario no puede superar los 511 caracteres." },
        { nameof(Partido.RivalNombre), 100, "El rival no puede superar los 100 caracteres." },
        { nameof(Partido.TipoRival), 50, "El tipo de rival no puede superar los 50 caracteres." },
        { nameof(Partido.PosicionJugada), 63, "La posición jugada no puede superar los 63 caracteres." },
        { nameof(Partido.LoMejor), 511, "Lo mejor no puede superar los 511 caracteres." },
        { nameof(Partido.QueMejorar), 511, "Qué mejorar no puede superar los 511 caracteres." },
        { nameof(Partido.Tags), 255, "Las etiquetas no pueden superar los 255 caracteres." },
        { nameof(Partido.EventosClave), 1000, "Los eventos clave no pueden superar los 1000 caracteres." }
    };

    [Theory]
    [MemberData(nameof(Campos))]
    public async Task Texto_EnElMaximoSeGuarda_UnoMasSeRechaza(string propiedad, int maximo, string error)
    {
        long cancha = await CrearCanchaAsync();
        long camiseta = await CrearCamisetaAsync();
        var prop = typeof(Partido).GetProperty(propiedad)!;

        long id = await CrearPartidoAsync(cancha, camiseta, ajustar: p => prop.SetValue(p, new string('a', maximo)));
        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => CrearPartidoAsync(cancha, camiseta, ajustar: p => prop.SetValue(p, new string('a', maximo + 1))));

        Assert.True(id > 0);
        Assert.Equal(error, ex.Message);
        Assert.Single(await Services.Estadisticas.ObtenerPartidosAsync());
    }
}
