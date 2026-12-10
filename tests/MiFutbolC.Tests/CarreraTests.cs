using MiFutbolC.Domain;
using MiFutbolC.Domain.Carrera;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Tests;

public sealed class CarreraTests : DatabaseTestBase
{
    private static readonly DateTime Hoy = new(2026, 10, 30);

    private static PartidoListItem P(
        long id, DateTime fecha, int goles = 0, int asistencias = 0, int rendimiento = 0,
        ResultadoPartido resultado = ResultadoPartido.Derrota, string camiseta = "Azul") => new()
        {
            Id = id,
            FechaHora = fecha,
            Goles = goles,
            Asistencias = asistencias,
            Rendimiento = rendimiento,
            Resultado = resultado,
            Camiseta = camiseta,
            Rival = "Rival"
        };

    private static ResumenCarrera Calcular(params PartidoListItem[] partidos)
        => AnalisisCarrera.Calcular(DatosCarrera.Vacio with { Partidos = partidos }, Hoy);

    private static List<PartidoListItem> ConNotas(params int[] notas)
        => notas.Select((n, i) => P(i + 1, Hoy.AddDays(i - 100), rendimiento: n, resultado: ResultadoPartido.Victoria)).ToList();

    [Fact]
    public async Task Identidad_ValidaYGuardaUnaSolaFicha()
    {
        Action<CarreraIdentidad>[] invalidas =
        [
            i => i.Edad = 121, i => i.Edad = -1, i => i.Dorsal = 100, i => i.PieHabil = "Zurdo",
            i => i.AlturaCm = 10, i => i.AlturaCm = double.NaN, i => i.PesoKg = 301, i => i.Historia = new string('a', 513)
        ];
        foreach (var cambiar in invalidas)
        {
            var mala = new CarreraIdentidad();
            cambiar(mala);
            await Assert.ThrowsAsync<ValidationException>(() => Services.Carrera.GuardarIdentidadAsync(mala));
        }

        await Services.Carrera.GuardarIdentidadAsync(new CarreraIdentidad { Nombre = " Ana ", Edad = 30, AlturaCm = 170.5, Dorsal = 10 });
        await Services.Carrera.GuardarIdentidadAsync(new CarreraIdentidad { Nombre = "Ana", Edad = 31, Dorsal = 9 });
        var guardada = (await Services.Carrera.ObtenerDatosAsync()).Identidad;
        Assert.Equal(("Ana", 31, 9), (guardada.Nombre, guardada.Edad, guardada.Dorsal));
        Assert.Null(guardada.AlturaCm);
    }

    [Fact]
    public async Task Hitos_UnoPorPartidoYSeBorranConElPartido()
    {
        long cancha = await CrearCanchaAsync(), camiseta = await CrearCamisetaAsync();
        long a = await CrearPartidoAsync(cancha, camiseta);
        long b = await CrearPartidoAsync(cancha, camiseta, ajustar: p => p.FechaHora = p.FechaHora.AddDays(1));
        var carrera = Services.Carrera;

        await Assert.ThrowsAsync<ValidationException>(() => carrera.GuardarHitoAsync(new HitoCarrera { PartidoId = a, Tipo = " " }));
        await Assert.ThrowsAsync<ValidationException>(() => carrera.GuardarHitoAsync(new HitoCarrera { PartidoId = 0, Tipo = "Debut" }));
        await Assert.ThrowsAsync<ValidationException>(() => carrera.GuardarHitoAsync(
            new HitoCarrera { PartidoId = a, Tipo = "Debut", Nota = new string('a', 241) }));

        long id = await carrera.GuardarHitoAsync(new HitoCarrera { PartidoId = a, Tipo = "Debut", Nota = " Frío " });
        await Assert.ThrowsAsync<ValidationException>(() => carrera.GuardarHitoAsync(new HitoCarrera { PartidoId = a, Tipo = "Otro" }));
        Assert.Equal(id, await carrera.GuardarHitoAsync(new HitoCarrera { Id = id, PartidoId = b, Tipo = "Clásico", Nota = "Frío" }));

        var hito = Assert.Single((await carrera.ObtenerDatosAsync()).Hitos);
        Assert.Equal((b, "Clásico", "Frío"), (hito.PartidoId, hito.Tipo, hito.Nota));

        await Services.Partidos.EliminarAsync(b);
        Assert.Empty((await carrera.ObtenerDatosAsync()).Hitos);

        long otro = await carrera.GuardarHitoAsync(new HitoCarrera { PartidoId = a, Tipo = "Triste" });
        await carrera.EliminarHitoAsync(otro);
        Assert.Empty((await carrera.ObtenerDatosAsync()).Hitos);
    }

    [Theory]
    [InlineData(0, 1, "Amateur", 100)]
    [InlineData(99, 1, "Amateur", 100)]
    [InlineData(100, 2, "Amateur", 300)]
    [InlineData(600, 4, "Promesa", 1000)]
    [InlineData(15300, 18, "Leyenda", 17100)]
    public void Nivel_SeCalculaConLaExperiencia(int experiencia, int nivel, string etapa, int proximo)
    {
        var n = AnalisisCarrera.CalcularNivel(experiencia);
        Assert.Equal((nivel, etapa, proximo), (n.Nivel, n.Etapa, n.ProximoNivel));
        Assert.InRange(n.Progreso, 0, 99.999);
    }

    [Fact]
    public void Experiencia_SumaPartidoResultadoGolesAsistenciasYRendimiento()
    {
        Assert.Equal(10 + 15 + 20 + 6 + 8, AnalisisCarrera.Experiencia(P(1, Hoy, 2, 1, 8, ResultadoPartido.Victoria)));
        Assert.Equal(15, AnalisisCarrera.Experiencia(P(1, Hoy, resultado: ResultadoPartido.Empate)));
        Assert.Equal(10, AnalisisCarrera.Experiencia(P(1, Hoy)));
    }

    [Fact]
    public void Meses_AcumulanLaExperienciaAnterior()
    {
        var r = Calcular(P(1, Hoy.AddYears(-3), goles: 9), P(2, Hoy.AddMonths(-1), goles: 20), P(3, Hoy));
        Assert.Equal(12, r.Meses.Count);
        Assert.Equal((0, 2), (r.Meses[0].Experiencia, r.Meses[0].Nivel)); // 100 puntos previos
        Assert.Equal((210, 3), (r.Meses[^2].Experiencia, r.Meses[^2].Nivel));
        Assert.Equal(r.Nivel.Nivel, r.Meses[^1].Nivel);
        Assert.Equal(Hoy.AddYears(-3), r.Etapas[0].Alcanzada);
        Assert.Null(r.Etapas[^1].Alcanzada);
    }

    [Fact]
    public void Anios_ElRendimientoIgnoraLosPartidosSinCalificar()
    {
        var r = Calcular(
            P(1, new DateTime(2024, 3, 1), goles: 5, rendimiento: 8), P(2, new DateTime(2024, 4, 1)),
            P(3, new DateTime(2026, 5, 1), goles: 1));
        Assert.Equal([2024, 2026], r.Anios.Select(a => a.Anio));
        Assert.Equal(8, r.Anios[0].Rendimiento);
        Assert.Null(r.Anios[1].Rendimiento);
        Assert.Equal(2024, r.MejorAnio!.Anio);
        Assert.Equal(3, r.AniosJugando);
        Assert.Equal((1L, 1L), (r.MejorPartido!.Id, r.PeorPartido!.Id));
    }

    [Fact]
    public void Perfil_NoInventaMomentoSinDiezPartidosCalificados()
    {
        Assert.Equal("Sin datos", AnalisisCarrera.Perfil([]).Etiqueta);

        var pocos = AnalisisCarrera.Perfil(ConNotas(7, 7, 7));
        Assert.Null(pocos.Momento);
        Assert.Equal("En formación", pocos.Etiqueta);

        var diez = AnalisisCarrera.Perfil(ConNotas(5, 5, 5, 5, 5, 7, 7, 7, 7, 7));
        Assert.Equal(2, diez.Momento!.Value, 6);
        Assert.Equal("en alza", diez.MomentoTexto);

        Assert.Equal("Regular", AnalisisCarrera.Perfil(ConNotas(Enumerable.Repeat(6, 15).ToArray())).Etiqueta);
        Assert.Equal("Inconsistente", AnalisisCarrera.Perfil(
            ConNotas(Enumerable.Range(0, 16).Select(i => i % 2 == 0 ? 2 : 9).ToArray())).Etiqueta);
    }

    [Theory]
    [InlineData(2, 0, "Goleador")]
    [InlineData(0, 1, "Asistidor")]
    [InlineData(1, 1, "Playmaker")]
    public void Perfil_EtiquetasOfensivas(int goles, int asistencias, string esperada)
        => Assert.Equal(esperada, AnalisisCarrera.Perfil([P(1, Hoy, goles, asistencias)]).Etiqueta);

    [Fact]
    public void Eventos_RecuerdosYCamiseta()
    {
        var partidos = new[]
        {
            P(1, new DateTime(2024, 10, 30), camiseta: "Roja", resultado: ResultadoPartido.Victoria),
            P(2, new DateTime(2025, 1, 5), goles: 1, resultado: ResultadoPartido.Victoria),
            P(3, new DateTime(2025, 1, 6), asistencias: 1, resultado: ResultadoPartido.Victoria),
            P(4, new DateTime(2025, 1, 7)),
            P(5, Hoy)
        };
        var datos = DatosCarrera.Vacio with
        {
            Partidos = partidos,
            Hitos = [new HitoCarrera { Id = 1, PartidoId = 4, Tipo = "Triste", Nota = "Lluvia" }],
            Lesiones = [new LesionListItem { Fecha = new DateTime(2025, 2, 1), Tipo = "Esguince" }]
        };
        var r = AnalisisCarrera.Calcular(datos, Hoy);

        Assert.Equal(
            ["Lesión", "Triste", "Primera asistencia", "Primer gol", "Debut", "Primera victoria"],
            r.Eventos.Select(e => e.Titulo));
        Assert.Equal("Lluvia", r.Eventos.Single(e => e.Titulo == "Triste").Detalle);
        Assert.Equal(1, Assert.Single(r.Recuerdos).Id);

        // "Roja" ganó el 100 %, pero con un solo partido no alcanza.
        Assert.Equal("Azul", r.MejorCamiseta!.Nombre);
        Assert.Equal(1, r.Logros.Single(l => l.Nombre == "Narrador").Progreso);
        Assert.Equal(60, r.Logros.Single(l => l.Nombre == "Imparable").Porcentaje);
    }

    [Fact]
    public void SinPartidos_NoFalla()
    {
        var r = Calcular();
        Assert.Equal((1, 0), (r.Nivel.Nivel, r.AniosJugando));
        Assert.Null(r.MejorAnio);
        Assert.Null(r.MejorPartido);
        Assert.Null(r.MejorCamiseta);
        Assert.Empty(r.Eventos);
    }

    [Fact]
    public async Task Hito_ValidaPartidoExistenteYLimites()
    {
        var carrera = Services.Carrera;
        async Task<string> Mensaje(HitoCarrera h) => (await Assert.ThrowsAsync<ValidationException>(() => carrera.GuardarHitoAsync(h))).Message;
        Assert.Contains("partido", await Mensaje(new HitoCarrera { PartidoId = 9999, Tipo = "Debut" }), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tipo", await Mensaje(new HitoCarrera { PartidoId = 9999, Tipo = new string('a', 65) }), StringComparison.OrdinalIgnoreCase);

        long partido = await CrearPartidoAsync(await CrearCanchaAsync(), await CrearCamisetaAsync());
        Assert.Contains("ya no existe", await Mensaje(new HitoCarrera { Id = 9999, PartidoId = partido, Tipo = "Debut" }));
        Assert.True(await carrera.GuardarHitoAsync(new HitoCarrera { PartidoId = partido, Tipo = new string('a', 64) }) > 0);
    }

    [Fact]
    public async Task Identidad_ValidaLargosMaximos()
    {
        Action<CarreraIdentidad>[] invalidas =
        [
            i => i.Nombre = new string('a', 129), i => i.Posiciones = new string('a', 161),
            i => i.Estilo = new string('a', 81), i => i.Objetivos = new string('a', 321)
        ];
        foreach (var cambiar in invalidas)
        {
            var mala = new CarreraIdentidad();
            cambiar(mala);
            await Assert.ThrowsAsync<ValidationException>(() => Services.Carrera.GuardarIdentidadAsync(mala));
        }
    }
}