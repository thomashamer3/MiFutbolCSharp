using MiFutbolC.Domain;
using MiFutbolC.Domain.Bienestar;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Tests;

public sealed class BienestarTests : DatabaseTestBase
{
    private static readonly DateTime Hoy = new(2026, 10, 30);

    private static RegistroBienestar R(DateTime fecha, params (string Clave, object? Valor)[] valores)
    {
        var r = new RegistroBienestar { Valores = { ["fecha"] = fecha } };
        foreach (var (clave, valor) in valores)
        {
            r.Valores[clave] = valor;
        }
        return r;
    }

    private static RegistroBienestar Habito(DateTime fecha, int escala = 5, bool durmio = true) => R(fecha,
        ("dormi_bien", durmio), ("hidratacion", escala), ("nervios", escala), ("confianza", escala), ("motivacion", escala));

    private static RegistroBienestar Entreno(DateTime fecha, int minutos = 60, int intensidad = 7, bool omitido = false) => R(fecha,
        ("tipo", "Fuerza"), ("duracion_min", minutos), ("intensidad", intensidad), ("omitido", omitido));

    private static RegistroBienestar Comida(DateTime fecha, string calidad) => R(fecha, ("tipo", "Cena"), ("calidad", calidad));

    private static RegistroBienestar Dia(DateTime fecha, object? peso = null) => R(fecha, ("hidratacion", "Alta"), ("peso_corporal", peso));

    private static RegistroBienestar Mental(DateTime fecha, int confianza) => R(fecha,
        ("tipo", "Charla"), ("momento", "Antes"), ("confianza", confianza), ("estres", 2), ("motivacion", 8),
        ("presion", 4), ("concentracion", 8));

    private static RegistroBienestar Objetivo(string nombre, DateTime inicio, DateTime fin, string estado = "Activo") => new()
    {
        Valores = { ["nombre"] = nombre, ["fecha_inicio"] = inicio, ["fecha_fin"] = fin, ["estado"] = estado }
    };

    private static DatosBienestar Datos(
        IReadOnlyList<PartidoListItem>? partidos = null, params (SeccionBienestar Seccion, RegistroBienestar Registro)[] filas)
        => new(SeccionesBienestar.Todas.ToDictionary(s => s, s => filas.Where(f => f.Seccion == s).Select(f => f.Registro).ToList()),
            partidos ?? []);

    private static PartidoListItem Partido(DateTime fecha, int rendimiento) => new() { FechaHora = fecha, Rendimiento = rendimiento };

    private Task<long> Guardar(SeccionBienestar s, RegistroBienestar r) => Services.Bienestar.GuardarAsync(s, r, esNuevo: true);

    [Fact]
    public async Task Guardar_RechazaValoresInvalidos()
    {
        (SeccionBienestar, RegistroBienestar)[] invalidos =
        [
            (SeccionesBienestar.Habitos, Habito(Hoy, 11)),
            (SeccionesBienestar.Habitos, Habito(DateTime.MinValue)),
            (SeccionesBienestar.Entrenamientos, Entreno(Hoy, minutos: 0)),
            (SeccionesBienestar.Entrenamientos, Entreno(Hoy, intensidad: 11)),
            (SeccionesBienestar.Comidas, Comida(Hoy, "Excelente")),
            (SeccionesBienestar.DiasNutricionales, Dia(Hoy, 0.0)),
            (SeccionesBienestar.DiasNutricionales, Dia(Hoy, double.NaN)),
            (SeccionesBienestar.Mental, Mental(Hoy, -1)),
            (SeccionesBienestar.Objetivos, Objetivo("  ", Hoy, Hoy)),
            (SeccionesBienestar.Objetivos, Objetivo("Correr", Hoy, Hoy.AddDays(-1))),
            (SeccionesBienestar.Objetivos, Objetivo(new string('a', 121), Hoy, Hoy))
        ];
        foreach (var (seccion, registro) in invalidos)
        {
            await Assert.ThrowsAsync<ValidationException>(() => Guardar(seccion, registro));
        }
    }

    [Fact]
    public async Task Guardar_RechazaTextosLargosYOpcionNula()
    {
        (SeccionBienestar, RegistroBienestar)[] invalidos =
        [
            (SeccionesBienestar.Habitos, Con(Habito(Hoy), "notas", new string('a', 241))),
            (SeccionesBienestar.Mental, Con(Mental(Hoy, 5), "texto_libre", new string('a', 401))),
            (SeccionesBienestar.Mental, Con(Mental(Hoy, 5), "pensamientos_clave", new string('a', 241))),
            (SeccionesBienestar.Comidas, Con(Comida(Hoy, "Buena"), "calidad", null)),
            (SeccionesBienestar.Entrenamientos, Con(Entreno(Hoy), "tipo", null))
        ];
        foreach (var (seccion, registro) in invalidos)
        {
            await Assert.ThrowsAsync<ValidationException>(() => Guardar(seccion, registro));
        }

        Assert.True(await Guardar(SeccionesBienestar.Mental, Con(Mental(Hoy, 5), "texto_libre", new string('a', 400))) > 0);
    }

    [Fact]
    public async Task Guardar_ActualizarUnRegistroBorradoFalla()
    {
        long id = await Guardar(SeccionesBienestar.Habitos, Habito(Hoy));
        var r = Habito(Hoy);
        r.Id = id;
        await Services.Bienestar.EliminarAsync(SeccionesBienestar.Habitos, id);
        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => Services.Bienestar.GuardarAsync(SeccionesBienestar.Habitos, r, esNuevo: false));
        Assert.Contains("registro", ex.Message);
    }

    private static RegistroBienestar Con(RegistroBienestar r, string clave, object? valor)
    {
        r.Valores[clave] = valor;
        return r;
    }

    [Fact]
    public async Task Crud_DeTodasLasSecciones()
    {
        (SeccionBienestar Seccion, RegistroBienestar Registro)[] validos =
        [
            (SeccionesBienestar.Habitos, Habito(Hoy.AddHours(5))),
            (SeccionesBienestar.Entrenamientos, Entreno(Hoy)),
            (SeccionesBienestar.Comidas, Comida(Hoy, "Buena")),
            (SeccionesBienestar.DiasNutricionales, Dia(Hoy, 72.5)),
            (SeccionesBienestar.Mental, Mental(Hoy, 7)),
            (SeccionesBienestar.Objetivos, Objetivo("  Correr 5 km  ", Hoy, Hoy.AddDays(30)))
        ];
        foreach (var (seccion, registro) in validos)
        {
            registro.Id = await Guardar(seccion, registro);
        }

        var datos = await Services.Bienestar.ObtenerDatosAsync();
        Assert.All(SeccionesBienestar.Todas, s => Assert.Single(datos.De(s)));
        var habito = datos.De(SeccionesBienestar.Habitos)[0];
        Assert.Equal((Hoy, true, 5), (habito.Fecha(), habito.Si("dormi_bien"), habito.Entero("hidratacion")));
        Assert.Equal(72.5, datos.De(SeccionesBienestar.DiasNutricionales)[0].Decimal("peso_corporal"));

        var objetivo = datos.De(SeccionesBienestar.Objetivos)[0];
        Assert.Equal("Correr 5 km", objetivo.Texto("nombre"));
        objetivo.Valores["estado"] = "Logrado";
        await Services.Bienestar.GuardarAsync(SeccionesBienestar.Objetivos, objetivo, esNuevo: false);
        datos = await Services.Bienestar.ObtenerDatosAsync();
        Assert.Equal("Logrado", datos.De(SeccionesBienestar.Objetivos)[0].Texto("estado"));

        foreach (var (seccion, registro) in validos)
        {
            await Services.Bienestar.EliminarAsync(seccion, registro.Id);
        }
        datos = await Services.Bienestar.ObtenerDatosAsync();
        Assert.All(SeccionesBienestar.Todas, s => Assert.Empty(datos.De(s)));
    }

    [Fact]
    public async Task DiaNutricional_NoSePisaConOtroDeLaMismaFecha()
    {
        long id = await Guardar(SeccionesBienestar.DiasNutricionales, Dia(Hoy, 72.5));
        await Assert.ThrowsAsync<ValidationException>(() => Guardar(SeccionesBienestar.DiasNutricionales, Dia(Hoy)));

        var mismo = Dia(Hoy);
        mismo.Id = id;
        await Services.Bienestar.GuardarAsync(SeccionesBienestar.DiasNutricionales, mismo, esNuevo: false);
        Assert.Null((await Services.Bienestar.ObtenerDatosAsync()).De(SeccionesBienestar.DiasNutricionales)[0].Decimal("peso_corporal"));
    }

    [Fact]
    public void Indice_SinDatosEsNuloYNoCuentaComoCero()
    {
        var vacio = AnalisisBienestar.Calcular(DatosBienestar.Vacio, Hoy);
        Assert.Null(vacio.Indice.General);
        Assert.Empty(vacio.IndicePorSemana);
        Assert.Equal(0, vacio.PorcentajeComidaBuena);

        // Solo comidas buenas: 100, aunque no haya días nutricionales.
        var soloComida = AnalisisBienestar.CalcularIndice(Datos(null, (SeccionesBienestar.Comidas, Comida(Hoy, "Buena"))));
        Assert.Equal(100, soloComida.Nutricion!.Value, 6);
        Assert.Equal(100, soloComida.General!.Value, 6);
        Assert.Null(soloComida.Habitos);
    }

    [Fact]
    public void Indice_UsaLasFormulasDeBienestarC()
    {
        var indice = AnalisisBienestar.CalcularIndice(Datos(
            [Partido(Hoy, 8), Partido(Hoy.AddDays(-1), 0)],
            (SeccionesBienestar.Habitos, Habito(Hoy, 5)),
            (SeccionesBienestar.Comidas, Comida(Hoy, "Regular")),
            (SeccionesBienestar.DiasNutricionales, Dia(Hoy)),
            (SeccionesBienestar.Mental, Mental(Hoy, 8)),
            (SeccionesBienestar.Entrenamientos, Entreno(Hoy, 100, 7)),
            (SeccionesBienestar.Entrenamientos, Entreno(Hoy, 10, 1, omitido: true))));
        Assert.Equal(60, indice.Habitos!.Value, 6);       // (100 + 50 + 50 + 50 + 50) / 5
        Assert.Equal(75, indice.Nutricion!.Value, 6);     // (50 + 100) / 2
        Assert.Equal(71, indice.Mental!.Value, 6);        // 80 - 3 * 3
        Assert.Equal(70, indice.Entrenamiento!.Value, 6); // 75 - 5 por más de 90 min
        Assert.Equal(80, indice.Rendimiento!.Value, 6);   // el partido sin calificar no cuenta
        Assert.Equal(12 + 15 + 14.2 + 7 + 24, indice.General!.Value, 6);
    }

    [Fact]
    public void Tendencias_ComparanDosSemanas()
    {
        var r = AnalisisBienestar.Calcular(Datos(null,
            (SeccionesBienestar.Habitos, Habito(Hoy, 8)),
            (SeccionesBienestar.Habitos, Habito(Hoy.AddDays(-7), 4)),
            (SeccionesBienestar.Mental, Mental(Hoy, 8))), Hoy);
        var hidratacion = r.Tendencias.Single(t => t.Nombre == "Hidratación");
        Assert.Equal((8.0, 4.0, "sube"), (hidratacion.Actual!.Value, hidratacion.Anterior!.Value, hidratacion.Texto));
        Assert.Equal("sin datos para comparar", r.Tendencias.Single(t => t.Nombre == "Estrés").Texto);
    }

    [Fact]
    public void Rendimiento_ComparaPorDiaYOmiteGruposSinPartidos()
    {
        var r = AnalisisBienestar.Calcular(Datos(
            [Partido(Hoy.AddHours(21), 9), Partido(Hoy.AddDays(-1).AddHours(20), 5), Partido(Hoy, 0)],
            (SeccionesBienestar.Entrenamientos, Entreno(Hoy)),
            (SeccionesBienestar.Entrenamientos, Entreno(Hoy.AddDays(-1), omitido: true)),
            (SeccionesBienestar.Comidas, Comida(Hoy.AddDays(-1), "Mala")),
            (SeccionesBienestar.Mental, Mental(Hoy, 9))), Hoy);
        Assert.Equal(9, r.Rendimiento.Single(x => x.Nombre == "Con entrenamiento").Promedio);
        Assert.Equal(5, r.Rendimiento.Single(x => x.Nombre == "Sin entrenamiento").Promedio);
        Assert.Equal(5, r.Rendimiento.Single(x => x.Nombre == "Comida mala").Promedio);
        Assert.Equal(9, r.Rendimiento.Single(x => x.Nombre == "Confianza alta").Promedio);
        Assert.DoesNotContain(r.Rendimiento, x => x.Nombre is "Comida buena" or "Confianza baja");
    }

    [Fact]
    public void Avisos_CuentanDiasDistintosYObjetivosVencidos()
    {
        var mismoDia = Enumerable.Range(0, 5).Select(_ => (SeccionesBienestar.Entrenamientos, Entreno(Hoy, intensidad: 9))).ToArray();
        Assert.Empty(AnalisisBienestar.Calcular(Datos(null, mismoDia), Hoy).Avisos);

        var cuatroDias = Enumerable.Range(0, 4).Select(i => (SeccionesBienestar.Entrenamientos, Entreno(Hoy.AddDays(-i), intensidad: 8)))
            .Append((SeccionesBienestar.Objetivos, Objetivo("Viejo", Hoy.AddDays(-9), Hoy.AddDays(-1))))
            .Append((SeccionesBienestar.Objetivos, Objetivo("Vence hoy", Hoy, Hoy)))
            .ToArray();
        var r = AnalisisBienestar.Calcular(Datos(null, cuatroDias), Hoy);
        Assert.Equal(4, r.DiasIntensos);
        Assert.Equal(2, r.Avisos.Count);
        Assert.Equal(2, r.ObjetivosActivos);
        Assert.Contains(r.Avisos, a => a.StartsWith("1 objetivo"));
    }

    [Fact]
    public void Semanas_AgrupanDeLunesADomingo()
    {
        // 30/10/2026 es viernes: su semana empieza el lunes 26.
        var r = AnalisisBienestar.Calcular(Datos(null,
            (SeccionesBienestar.Entrenamientos, Entreno(new DateTime(2026, 10, 26), 40)),
            (SeccionesBienestar.Entrenamientos, Entreno(new DateTime(2026, 10, 25), 30))), Hoy);
        Assert.Equal(AnalisisBienestar.Semanas, r.MinutosPorSemana.Count);
        Assert.Equal(new PuntoSemana("26/10", 40), r.MinutosPorSemana[^1]);
        Assert.Equal(30, r.MinutosPorSemana[^2].Valor);
        Assert.Equal(2, r.IndicePorSemana.Count);
    }
}
