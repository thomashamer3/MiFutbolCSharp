using MiFutbolC.Domain.ViewModels;
using System.Globalization;

namespace MiFutbolC.Domain.Bienestar;

public sealed record DatosBienestar(
    IReadOnlyDictionary<SeccionBienestar, List<RegistroBienestar>> Registros,
    IReadOnlyList<PartidoListItem> Partidos)
{
    public static readonly DatosBienestar Vacio =
        new(SeccionesBienestar.Todas.ToDictionary(s => s, _ => new List<RegistroBienestar>()), []);

    public IReadOnlyList<RegistroBienestar> De(SeccionBienestar s) => Registros[s];
}

/// <summary>Índice 0-100 por área; null = sin registros en esa área.</summary>
public sealed record IndiceBienestar(double? Habitos, double? Nutricion, double? Mental, double? Entrenamiento, double? Rendimiento)
{
    /// <summary>Pesos de bienestar.c, repartidos solo entre las áreas con datos.</summary>
    public double? General
    {
        get
        {
            (double? Valor, double Peso)[] areas =
                [(Habitos, 0.2), (Nutricion, 0.2), (Mental, 0.2), (Entrenamiento, 0.1), (Rendimiento, 0.3)];
            var conDatos = areas.Where(a => a.Valor.HasValue).ToList();
            return conDatos.Count == 0 ? null : conDatos.Sum(a => a.Valor!.Value * a.Peso) / conDatos.Sum(a => a.Peso);
        }
    }
}

/// <summary>Promedio de los últimos 7 días frente a los 7 anteriores.</summary>
public sealed record TendenciaBienestar(string Nombre, double? Actual, double? Anterior, double Umbral)
{
    public string Texto => Actual is not { } a || Anterior is not { } b ? "sin datos para comparar"
        : a - b > Umbral ? "sube"
        : b - a > Umbral ? "baja"
        : "estable";
}

public sealed record RendimientoSegun(string Nombre, double Promedio, int Partidos);

public sealed record PuntoSemana(string Etiqueta, double Valor);

public sealed record SemanaComidas(string Etiqueta, int Buenas, int Regulares, int Malas);

public sealed record ResumenBienestar(
    IndiceBienestar Indice,
    IReadOnlyList<PuntoSemana> IndicePorSemana,
    IReadOnlyList<PuntoSemana> MinutosPorSemana,
    IReadOnlyList<SemanaComidas> ComidasPorSemana,
    IReadOnlyList<TendenciaBienestar> Tendencias,
    IReadOnlyList<RendimientoSegun> Rendimiento,
    int DiasConComida,
    int DiasConComidaBuena,
    int DiasIntensos,
    int ObjetivosActivos,
    int ObjetivosLogrados,
    int ObjetivosAbandonados,
    IReadOnlyList<string> Avisos)
{
    public double PorcentajeComidaBuena => DiasConComida == 0 ? 0 : 100.0 * DiasConComidaBuena / DiasConComida;
}

/// <summary>
/// Cálculos puros de Bienestar (fórmulas de bienestar.c). Describe lo registrado;
/// no da recomendaciones de salud.
/// </summary>
public static class AnalisisBienestar
{
    public const int Semanas = 8;

    public const int IntensidadAlta = 8;

    public const int DiasIntensosAviso = 4;

    public static ResumenBienestar Calcular(DatosBienestar d, DateTime hoy)
    {
        hoy = hoy.Date;
        var habitos = d.De(SeccionesBienestar.Habitos);
        var comidas = d.De(SeccionesBienestar.Comidas);
        var mental = d.De(SeccionesBienestar.Mental);
        var objetivos = d.De(SeccionesBienestar.Objetivos);
        var hechos = d.De(SeccionesBienestar.Entrenamientos).Where(e => !e.Si("omitido")).ToList();

        var lunes = hoy.AddDays(-(((int)hoy.DayOfWeek + 6) % 7));
        var semanas = Enumerable.Range(0, Semanas).Select(i => lunes.AddDays(-7 * (Semanas - 1 - i))).ToList();
        static bool EnSemana(DateTime fecha, DateTime inicio) => fecha >= inicio && fecha < inicio.AddDays(7);

        // Solo las semanas con registros: una semana vacía no vale 0.
        var indicePorSemana = new List<PuntoSemana>();
        foreach (DateTime s in semanas)
        {
            var indice = CalcularIndice(new DatosBienestar(
                d.Registros.ToDictionary(r => r.Key, r => r.Value.Where(x => EnSemana(x.Fecha(r.Key.CampoFecha), s)).ToList()),
                d.Partidos.Where(p => EnSemana(p.FechaHora, s)).ToList()));
            if (indice.General is { } valor)
            {
                indicePorSemana.Add(new PuntoSemana(Etiqueta(s), valor));
            }
        }

        var minutosPorSemana = semanas
            .Select(s => new PuntoSemana(Etiqueta(s), hechos.Where(e => EnSemana(e.Fecha(), s)).Sum(e => e.Entero("duracion_min"))))
            .ToList();

        var comidasPorSemana = semanas.Select(s =>
        {
            var deSemana = comidas.Where(c => EnSemana(c.Fecha(), s)).ToLookup(c => c.Texto("calidad"));
            return new SemanaComidas(Etiqueta(s), deSemana["Buena"].Count(), deSemana["Regular"].Count(), deSemana["Mala"].Count());
        }).ToList();

        double? MediaEntre(IReadOnlyList<RegistroBienestar> filas, string clave, int diasDesde, int diasHasta)
            => Promedio(filas.Where(f => f.Fecha() > hoy.AddDays(-diasDesde) && f.Fecha() <= hoy.AddDays(-diasHasta))
                .Select(f => (double)f.Entero(clave)));
        TendenciaBienestar Tendencia(string nombre, IReadOnlyList<RegistroBienestar> filas, string clave, double umbral = 0.4)
            => new(nombre, MediaEntre(filas, clave, 7, 0), MediaEntre(filas, clave, 14, 7), umbral);

        int diasIntensos = hechos
            .Where(e => e.Entero("intensidad") >= IntensidadAlta && e.Fecha() > hoy.AddDays(-7) && e.Fecha() <= hoy)
            .Select(e => e.Fecha()).Distinct().Count();

        var diasMala = DiasCon(comidas, "Mala");
        int partidosConMala = d.Partidos.Count(p => diasMala.Contains(p.FechaHora.Date));
        int vencidos = objetivos.Count(o => o.Texto("estado") == "Activo" && o.Fecha("fecha_fin") < hoy);
        var avisos = new List<string>();
        if (diasIntensos >= DiasIntensosAviso)
        {
            avisos.Add($"Registró entrenamientos de intensidad alta en {diasIntensos} de los últimos 7 días.");
        }
        if (partidosConMala > 0)
        {
            avisos.Add($"{partidosConMala} partido(s) con alguna comida marcada como mala el mismo día.");
        }
        if (vencidos > 0)
        {
            avisos.Add($"{vencidos} objetivo(s) activo(s) con la fecha de fin vencida.");
        }

        return new ResumenBienestar(
            CalcularIndice(d),
            indicePorSemana,
            minutosPorSemana,
            comidasPorSemana,
            [
                Tendencia("Hidratación", habitos, "hidratacion"),
                Tendencia("Nervios", habitos, "nervios"),
                Tendencia("Confianza (hábitos)", habitos, "confianza"),
                Tendencia("Motivación (hábitos)", habitos, "motivacion"),
                Tendencia("Estrés", mental, "estres"),
                Tendencia("Concentración", mental, "concentracion"),
                Tendencia("Minutos por entrenamiento", hechos, "duracion_min", 10)
            ],
            CompararRendimiento(d, hechos, diasMala),
            comidas.Select(c => c.Fecha()).Distinct().Count(),
            DiasCon(comidas, "Buena").Count,
            diasIntensos,
            objetivos.Count(o => o.Texto("estado") == "Activo"),
            objetivos.Count(o => o.Texto("estado") == "Logrado"),
            objetivos.Count(o => o.Texto("estado") == "Abandonado"),
            avisos);
    }

    /// <summary>
    /// Puntajes de bienestar.c sobre los registros más recientes. A diferencia de C, un área
    /// sin registros queda sin puntaje en lugar de valer 0.
    /// </summary>
    public static IndiceBienestar CalcularIndice(DatosBienestar d)
    {
        var habitos = Recientes(d.De(SeccionesBienestar.Habitos), 14);
        var comidas = Recientes(d.De(SeccionesBienestar.Comidas), 14);
        var dias = Recientes(d.De(SeccionesBienestar.DiasNutricionales), 14);
        var mental = Recientes(d.De(SeccionesBienestar.Mental), 10);
        var entrenamientos = Recientes(d.De(SeccionesBienestar.Entrenamientos).Where(e => !e.Si("omitido")), 14);
        var rendimientos = d.Partidos.Where(p => p.Rendimiento > 0)
            .OrderByDescending(p => p.FechaHora).ThenByDescending(p => p.Id)
            .Take(10).Select(p => (double)p.Rendimiento);

        static double Media(List<RegistroBienestar> filas, string clave) => filas.Average(f => f.Entero(clave));
        static double Frecuencia(List<RegistroBienestar> filas, string clave) => filas.Average(f => f.Si(clave) ? 1.0 : 0.0);

        double? indHabitos = habitos.Count == 0 ? null : Limitar(
            (Frecuencia(habitos, "dormi_bien") * 100
             + Media(habitos, "hidratacion") * 10
             + (10 - Media(habitos, "nervios")) * 10
             + Media(habitos, "confianza") * 10
             + Media(habitos, "motivacion") * 10) / 5
            - Frecuencia(habitos, "alcohol") * 15);

        // Cada nivel se lleva a 0, 50 o 100; se promedian solo las partes con registros.
        var partes = new List<double>();
        if (comidas.Count > 0)
        {
            partes.Add(comidas.Average(c => c.Texto("calidad") switch { "Buena" => 100.0, "Regular" => 50.0, _ => 0.0 }));
        }
        if (dias.Count > 0)
        {
            partes.Add(dias.Average(x => x.Texto("hidratacion") switch { "Alta" => 100.0, "Media" => 50.0, _ => 0.0 }));
        }
        double? indNutricion = partes.Count == 0 ? null
            : Limitar(partes.Average() - (dias.Count == 0 ? 0 : Frecuencia(dias, "alcohol") * 15));

        double? indMental = mental.Count == 0 ? null : Limitar(
            (Media(mental, "confianza") + Media(mental, "motivacion") + Media(mental, "concentracion")) / 3 * 10
            - (Media(mental, "estres") + Media(mental, "presion")) / 2 * 3);

        double? indEntrenamiento = null;
        if (entrenamientos.Count > 0)
        {
            double puntaje = Media(entrenamientos, "intensidad") switch { >= 8 => 55, >= 6 => 75, >= 4 => 70, _ => 60 };
            indEntrenamiento = puntaje - (Media(entrenamientos, "duracion_min") is > 90 or < 30 ? 5 : 0);
        }

        return new IndiceBienestar(indHabitos, indNutricion, indMental, indEntrenamiento, Promedio(rendimientos) * 10);
    }

    private static List<RendimientoSegun> CompararRendimiento(
        DatosBienestar d, List<RegistroBienestar> hechos, HashSet<DateTime> diasMala)
    {
        // Rendimiento 0 = sin calificar: no entra en los promedios.
        var calificados = d.Partidos.Where(p => p.Rendimiento > 0).ToList();
        var mental = d.De(SeccionesBienestar.Mental);
        var diasEntreno = hechos.Select(e => e.Fecha()).ToHashSet();
        var diasBuena = DiasCon(d.De(SeccionesBienestar.Comidas), "Buena");
        var confianzaAlta = mental.Where(m => m.Entero("confianza") >= 8).Select(m => m.Fecha()).ToHashSet();
        var confianzaBaja = mental.Where(m => m.Entero("confianza") <= 4).Select(m => m.Fecha()).ToHashSet();

        var lista = new List<RendimientoSegun>();
        void Agregar(string nombre, Func<DateTime, bool> dia)
        {
            var grupo = calificados.Where(p => dia(p.FechaHora.Date)).ToList();
            if (grupo.Count > 0)
            {
                lista.Add(new RendimientoSegun(nombre, grupo.Average(p => p.Rendimiento), grupo.Count));
            }
        }

        if (diasEntreno.Count > 0)
        {
            Agregar("Con entrenamiento", diasEntreno.Contains);
            Agregar("Sin entrenamiento", f => !diasEntreno.Contains(f));
        }
        Agregar("Comida buena", diasBuena.Contains);
        Agregar("Comida mala", diasMala.Contains);
        Agregar("Confianza alta", confianzaAlta.Contains);
        Agregar("Confianza baja", confianzaBaja.Contains);
        return lista;
    }

    private static HashSet<DateTime> DiasCon(IEnumerable<RegistroBienestar> comidas, string calidad)
        => comidas.Where(c => c.Texto("calidad") == calidad).Select(c => c.Fecha()).ToHashSet();

    private static List<RegistroBienestar> Recientes(IEnumerable<RegistroBienestar> filas, int cantidad)
        => filas.OrderByDescending(f => f.Fecha()).ThenByDescending(f => f.Id).Take(cantidad).ToList();

    private static double? Promedio(IEnumerable<double> valores)
    {
        var lista = valores.ToList();
        return lista.Count == 0 ? null : lista.Average();
    }

    private static double Limitar(double valor) => Math.Clamp(valor, 0, 100);

    private static string Etiqueta(DateTime fecha) => fecha.ToString("dd/MM", CultureInfo.InvariantCulture);
}
