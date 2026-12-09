using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;

namespace MiFutbolC.Tests;

/// <summary>Borrar una camiseta con partidos no debe chocar con las tablas de los módulos nuevos.</summary>
public sealed class BorradoEnCascadaTests : DatabaseTestBase
{
    private async Task<long> ContarAsync(string sql)
    {
        await using var cn = await Database.OpenAsync();
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    [Fact]
    public async Task EliminarCamisetaConPartidos_LimpiaHitosYConservaMultimediaEInventario()
    {
        long camiseta = await CrearCamisetaAsync("Azul");
        long cancha = await CrearCanchaAsync();
        long partido = await CrearPartidoAsync(cancha, camiseta);
        await CrearLesionAsync(camiseta, partido);
        await Services.Carrera.GuardarHitoAsync(new HitoCarrera { PartidoId = partido, Tipo = "Debut" });
        await Services.Media.GuardarAsync(new Media { Titulo = "Video", Entidad = EntidadMedia.Partido, EntidadId = partido });
        await Services.Media.GuardarAsync(new Media { Titulo = "Foto", Entidad = EntidadMedia.Camiseta, EntidadId = camiseta });
        await Services.Colecciones.GuardarItemAsync(new InventarioItem { Nombre = "Azul", Tipo = TipoInventario.Camiseta, CamisetaId = camiseta });

        await Services.Camisetas.EliminarConPartidosAsync(camiseta);

        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM camiseta;"));
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM partido;"));
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM lesion;"));
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM carrera_partido_hito;"));
        Assert.Equal(2, await ContarAsync("SELECT COUNT(*) FROM media WHERE partido_id IS NULL AND camiseta_id IS NULL;"));
        Assert.Equal(1, await ContarAsync("SELECT COUNT(*) FROM inventario_item WHERE camiseta_id IS NULL;"));
    }

    [Fact]
    public async Task EliminarCanchaConPartidos_LimpiaHitosYConservaMultimedia()
    {
        long camiseta = await CrearCamisetaAsync();
        long cancha = await CrearCanchaAsync();
        long partido = await CrearPartidoAsync(cancha, camiseta);
        await Services.Carrera.GuardarHitoAsync(new HitoCarrera { PartidoId = partido, Tipo = "Debut" });
        await Services.Media.GuardarAsync(new Media { Titulo = "Video", Entidad = EntidadMedia.Partido, EntidadId = partido });
        await Services.Media.GuardarAsync(new Media { Titulo = "Plano", Entidad = EntidadMedia.Cancha, EntidadId = cancha });

        await Services.Canchas.EliminarConPartidosAsync(cancha);

        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM cancha;"));
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM partido;"));
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM carrera_partido_hito;"));
        Assert.Equal(2, await ContarAsync("SELECT COUNT(*) FROM media WHERE partido_id IS NULL AND cancha_id IS NULL;"));
        Assert.Equal(1, await ContarAsync("SELECT COUNT(*) FROM camiseta;"));
    }
}
