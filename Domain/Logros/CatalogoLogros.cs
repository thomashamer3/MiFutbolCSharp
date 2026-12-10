using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Domain.Logros;

public enum EstadoLogro
{
    NoIniciado,

    EnProgreso,

    Completado
}

/// <summary>
/// Definición de un logro. <see cref="Progreso"/> recibe los partidos en orden
/// cronológico (fecha y luego id) y devuelve el avance hacia <see cref="Objetivo"/>.
/// </summary>
public sealed record DefinicionLogro(
    int Id,
    string Grupo,
    string Nombre,
    string Descripcion,
    double Objetivo,
    Func<IReadOnlyList<PartidoListItem>, double> Progreso,
    string Formato = "0");

public sealed record LogroCalculado(DefinicionLogro Definicion, double Progreso, EstadoLogro Estado)
{
    public double Fraccion => Definicion.Objetivo <= 0 ? 1 : Math.Clamp(Progreso / Definicion.Objetivo, 0, 1);

    // Completado se muestra como meta/meta ("58/1" confundía); el valor real queda en ValorTexto.
    public string ProgresoTexto
        => $"{Math.Min(Progreso, Definicion.Objetivo).ToString(Definicion.Formato)}/{Definicion.Objetivo.ToString(Definicion.Formato)}";

    public string ValorTexto => Progreso.ToString(Definicion.Formato);
}

/// <summary>
/// Catálogo de logros portado de logros.c de MiFutbolC. Diferencias deliberadas:
/// se omiten "goles en primer tiempo" y "asistencias en segundo tiempo" (eran
/// simulados), los logros "en N partidos" cuentan partidos (C sumaba goles), el
/// rendimiento y el ánimo 0 ("sin calificar") no cuentan como bajos ni entran en
/// promedios, y las rachas ignoran los partidos sin resultado, como Estadísticas.
/// </summary>
public static class CatalogoLogros
{
    private static readonly string[] Niveles = ["Novato", "Promedio", "Experto", "Maestro", "Leyenda"];

    public static IReadOnlyList<DefinicionLogro> Todos { get; } = Construir();

    private static List<DefinicionLogro> Construir()
    {
        var lista = new List<DefinicionLogro>();

        void Agregar(string grupo, string nombre, string descripcion, double objetivo,
            Func<IReadOnlyList<PartidoListItem>, double> progreso, string formato = "0")
            => lista.Add(new DefinicionLogro(lista.Count + 1, grupo, nombre, descripcion, objetivo, progreso, formato));

        void Serie(string grupo, string prefijo, string accion, string objeto,
            Func<IReadOnlyList<PartidoListItem>, double> progreso, params int[] objetivos)
        {
            for (int i = 0; i < objetivos.Length; i++)
            {
                Agregar(grupo, $"{prefijo} {Niveles[i]}", $"{accion} {objetivos[i]} {objeto}", objetivos[i], progreso);
            }
        }

        // Las métricas se crean una vez y se comparten: Logros.Calcular las cachea por referencia.
        var goles = Suma(p => p.Goles);
        var asistencias = Suma(p => p.Asistencias);
        var contribucion = Suma(p => p.Goles + p.Asistencias);
        var partidos = Contar(_ => true);
        var victorias = Contar(p => p.Resultado == ResultadoPartido.Victoria);
        var empates = Contar(p => p.Resultado == ResultadoPartido.Empate);
        var derrotas = Contar(p => p.Resultado == ResultadoPartido.Derrota);
        var rendimiento = Suma(p => p.Rendimiento);
        var animo = Suma(p => p.EstadoAnimo);
        Func<IReadOnlyList<PartidoListItem>, double> canchas = ps => ps.Select(p => p.CanchaId).Distinct().Count();
        var hatTricks = Contar(p => p.Goles >= 3);
        var hatTricksDobles = Contar(p => p.Goles >= 4);
        var pokerAsistencias = Contar(p => p.Asistencias >= 4);
        var asistenciasDobles = Contar(p => p.Asistencias >= 5);
        var rendimientoPerfecto = Contar(p => p.Rendimiento == 10);
        var animoPerfecto = Contar(p => p.EstadoAnimo == 10);
        var golesVictorias = Suma(p => p.Goles, ResultadoPartido.Victoria);
        var asistenciasVictorias = Suma(p => p.Asistencias, ResultadoPartido.Victoria);
        var golesDerrotas = Suma(p => p.Goles, ResultadoPartido.Derrota);
        var asistenciasDerrotas = Suma(p => p.Asistencias, ResultadoPartido.Derrota);
        var golesEmpates = Suma(p => p.Goles, ResultadoPartido.Empate);
        var asistenciasEmpates = Suma(p => p.Asistencias, ResultadoPartido.Empate);
        var rendimientoDerrotas = Suma(p => p.Rendimiento, ResultadoPartido.Derrota);
        var animoDerrotas = Suma(p => p.EstadoAnimo, ResultadoPartido.Derrota);
        var sinGoles = Contar(p => p.Goles == 0);
        var sinAsistencias = Contar(p => p.Asistencias == 0);
        var conGoles = Contar(p => p.Goles > 0);
        var conAsistencias = Contar(p => p.Asistencias > 0);
        var conContribucion = Contar(p => p.Goles > 0 || p.Asistencias > 0);
        var rendimientoAlto = Contar(p => p.Rendimiento >= 8);
        var animoAlto = Contar(p => p.EstadoAnimo >= 8);
        var rendimientoBajo = Contar(p => p.Rendimiento is >= 1 and <= 3);
        var animoBajo = Contar(p => p.EstadoAnimo is >= 1 and <= 3);
        var rendimientoCasiPerfecto = Contar(p => p.Rendimiento >= 9);
        var animoCasiPerfecto = Contar(p => p.EstadoAnimo >= 9);
        var diaPerfecto = Contar(p => p.Rendimiento == 10 && p.EstadoAnimo == 10);
        Func<IReadOnlyList<PartidoListItem>, double> promedioGoles = ps => ps.Count == 0 ? 0 : ps.Average(p => p.Goles);
        Func<IReadOnlyList<PartidoListItem>, double> promedioAsistencias = ps => ps.Count == 0 ? 0 : ps.Average(p => p.Asistencias);
        var promedioRendimiento = PromedioCalificado(p => p.Rendimiento);
        var promedioAnimo = PromedioCalificado(p => p.EstadoAnimo);
        var rachaVictorias = RachaMaxima(ResultadoPartido.Victoria);
        var rachaDerrotas = RachaMaxima(ResultadoPartido.Derrota);
        var rachaEmpates = RachaMaxima(ResultadoPartido.Empate);

        const string GGoles = "Goles", GAsist = "Asistencias", GPartidos = "Partidos", GResultados = "Resultados",
            GRend = "Rendimiento", GAnimo = "Ánimo", GCanchas = "Canchas", GEspeciales = "Partidos especiales",
            GPorResultado = "Por resultado", GPromedios = "Promedios", GRachas = "Rachas", GUltimo = "Último partido";

        Agregar(GGoles, "Primer Gol", "Anotar su primer gol", 1, goles);
        Serie(GGoles, "Goleador", "Anotar", "goles", goles, 5, 10, 25, 50, 100);
        Agregar(GAsist, "Primera Asistencia", "Dar su primera asistencia", 1, asistencias);
        Serie(GAsist, "Asistente", "Dar", "asistencias", asistencias, 5, 10, 25, 50, 100);
        Agregar(GPartidos, "Debutante", "Jugar su primer partido", 1, partidos);
        Agregar(GPartidos, "Jugador Regular", "Jugar 5 partidos", 5, partidos);
        Agregar(GPartidos, "Jugador Estrella", "Jugar 10 partidos", 10, partidos);
        Agregar(GPartidos, "Jugador Veterano", "Jugar 25 partidos", 25, partidos);
        Agregar(GPartidos, "Jugador Maestro", "Jugar 50 partidos", 50, partidos);
        Agregar(GPartidos, "Jugador Leyenda", "Jugar 100 partidos", 100, partidos);
        Serie(GGoles, "Contribuidor", "Acumular", "puntos (goles + asistencias)", contribucion, 10, 25, 50, 100, 250);

        Agregar(GResultados, "Primera Victoria", "Ganar su primer partido", 1, victorias);
        Serie(GResultados, "Ganador", "Ganar", "partidos", victorias, 5, 10, 25, 50, 100);
        Agregar(GResultados, "Primer Empate", "Empatar su primer partido", 1, empates);
        Serie(GResultados, "Empatador", "Empatar", "partidos", empates, 5, 10, 25, 50, 100);
        Agregar(GResultados, "Primera Derrota", "Perder su primer partido", 1, derrotas);
        Serie(GResultados, "Perdedor", "Perder", "partidos", derrotas, 5, 10, 25, 50, 100);

        Agregar(GRend, "Rendimiento Inicial", "Acumular 10 puntos de rendimiento general", 10, rendimiento);
        Serie(GRend, "Rendimiento", "Acumular", "puntos de rendimiento general", rendimiento, 50, 100, 250, 500, 1000);
        Agregar(GAnimo, "Ánimo Inicial", "Acumular 10 puntos de estado de ánimo", 10, animo);
        Serie(GAnimo, "Ánimo", "Acumular", "puntos de estado de ánimo", animo, 50, 100, 250, 500, 1000);

        Agregar(GCanchas, "Explorador de Canchas", "Jugar en 1 cancha distinta", 1, canchas);
        Serie(GCanchas, "Viajero", "Jugar en", "canchas distintas", canchas, 5, 10, 25, 50);

        Agregar(GEspeciales, "Primer Hat-Trick", "Anotar 3 o más goles en un partido", 1, hatTricks);
        Serie(GEspeciales, "Hat-Tricker", "Anotar 3 o más goles en", "partidos", hatTricks, 5, 10, 25);
        Agregar(GEspeciales, "Primer Póker de Asistencias", "Dar 4 o más asistencias en un partido", 1, pokerAsistencias);
        Serie(GEspeciales, "Póker Asistente", "Dar 4 o más asistencias en", "partidos", pokerAsistencias, 5, 10);
        Agregar(GRend, "Primer Rendimiento Perfecto", "Obtener rendimiento perfecto (10) en un partido", 1, rendimientoPerfecto);
        Serie(GRend, "Rendimiento Perfecto", "Obtener rendimiento perfecto en", "partidos", rendimientoPerfecto, 5, 10, 25);
        Agregar(GAnimo, "Primer Ánimo Perfecto", "Obtener ánimo perfecto (10) en un partido", 1, animoPerfecto);
        Serie(GAnimo, "Ánimo Perfecto", "Obtener ánimo perfecto en", "partidos", animoPerfecto, 5, 10, 25);

        Agregar(GPorResultado, "Goleador Victorioso", "Anotar 10 goles en partidos ganados", 10, golesVictorias);
        Agregar(GPorResultado, "Asistente Victorioso", "Dar 10 asistencias en partidos ganados", 10, asistenciasVictorias);
        Agregar(GPorResultado, "Rendimiento Victorioso", "Acumular 50 puntos de rendimiento en victorias", 50,
            Suma(p => p.Rendimiento, ResultadoPartido.Victoria));
        Agregar(GPorResultado, "Ánimo Victorioso", "Acumular 50 puntos de ánimo en victorias", 50,
            Suma(p => p.EstadoAnimo, ResultadoPartido.Victoria));
        Agregar(GPorResultado, "Goleador en Derrotas", "Anotar 5 goles en partidos perdidos", 5, golesDerrotas);
        Agregar(GPorResultado, "Asistente en Derrotas", "Dar 5 asistencias en partidos perdidos", 5, asistenciasDerrotas);
        Agregar(GPorResultado, "Rendimiento en Empates", "Acumular 25 puntos de rendimiento en empates", 25,
            Suma(p => p.Rendimiento, ResultadoPartido.Empate));
        Agregar(GPorResultado, "Ánimo en Empates", "Acumular 25 puntos de ánimo en empates", 25,
            Suma(p => p.EstadoAnimo, ResultadoPartido.Empate));
        Agregar(GPorResultado, "Gol en Victoria", "Anotar en 5 partidos ganados", 5,
            Contar(p => p.Goles > 0 && p.Resultado == ResultadoPartido.Victoria));
        Agregar(GPorResultado, "Asistencia Clave", "Asistir en 5 partidos ganados", 5,
            Contar(p => p.Asistencias > 0 && p.Resultado == ResultadoPartido.Victoria));
        Agregar(GPorResultado, "Presente en la Derrota", "Anotar en 5 partidos perdidos", 5,
            Contar(p => p.Goles > 0 && p.Resultado == ResultadoPartido.Derrota));
        Agregar(GPorResultado, "Asistencia en Derrota", "Asistir en 5 partidos perdidos", 5,
            Contar(p => p.Asistencias > 0 && p.Resultado == ResultadoPartido.Derrota));
        Agregar(GPorResultado, "Primer Gol en Empate", "Anotar su primer gol en un empate", 1, golesEmpates);
        Agregar(GPorResultado, "Goleador en Empates", "Anotar 5 goles en empates", 5, golesEmpates);
        Agregar(GPorResultado, "Asistente en Empates", "Dar 5 asistencias en empates", 5, asistenciasEmpates);
        Agregar(GPorResultado, "Contribuidor en Empates", "Acumular 10 puntos (goles + asistencias) en empates", 10,
            Suma(p => p.Goles + p.Asistencias, ResultadoPartido.Empate));
        Agregar(GPorResultado, "Rendimiento en Derrotas", "Acumular 50 puntos de rendimiento en derrotas", 50, rendimientoDerrotas);
        Agregar(GPorResultado, "Ánimo en Derrotas", "Acumular 50 puntos de ánimo en derrotas", 50, animoDerrotas);

        Agregar(GGoles, "Primer Partido Sin Goles", "Jugar un partido sin anotar", 1, sinGoles);
        Agregar(GGoles, "5 Partidos Sin Goles", "Jugar 5 partidos sin anotar", 5, sinGoles);
        Agregar(GAsist, "Primer Partido Sin Asistencias", "Jugar un partido sin asistir", 1, sinAsistencias);
        Agregar(GAsist, "5 Partidos Sin Asistencias", "Jugar 5 partidos sin asistir", 5, sinAsistencias);
        Agregar(GGoles, "Primer Gol Anotado", "Anotar en un partido", 1, conGoles);
        Agregar(GGoles, "5 Partidos con Goles", "Anotar en 5 partidos", 5, conGoles);
        Agregar(GAsist, "Primera Asistencia Dada", "Asistir en un partido", 1, conAsistencias);
        Agregar(GAsist, "5 Partidos con Asistencias", "Asistir en 5 partidos", 5, conAsistencias);
        Agregar(GPartidos, "Contribuidor Inicial", "Contribuir (gol o asistencia) en un partido", 1, conContribucion);
        Agregar(GPartidos, "Contribuidor Regular", "Contribuir en 10 partidos", 10, conContribucion);

        Agregar(GEspeciales, "Primer Hat-Trick Doble", "Anotar 4 o más goles en un partido", 1, hatTricksDobles);
        Agregar(GEspeciales, "Hat-Tricker Doble Novato", "Anotar 4 o más goles en 3 partidos", 3, hatTricksDobles);
        Agregar(GEspeciales, "Primer Póker de Asistencias Doble", "Dar 5 o más asistencias en un partido", 1, asistenciasDobles);
        Agregar(GEspeciales, "Póker Asistente Doble Novato", "Dar 5 o más asistencias en 3 partidos", 3, asistenciasDobles);
        Agregar(GRend, "Rendimiento Alto Inicial", "Obtener rendimiento de 8 o más en un partido", 1, rendimientoAlto);
        Agregar(GRend, "Rendimiento Alto Regular", "Obtener rendimiento de 8 o más en 10 partidos", 10, rendimientoAlto);
        Agregar(GAnimo, "Ánimo Alto Inicial", "Obtener ánimo de 8 o más en un partido", 1, animoAlto);
        Agregar(GAnimo, "Ánimo Alto Regular", "Obtener ánimo de 8 o más en 10 partidos", 10, animoAlto);
        Agregar(GRend, "Rendimiento Bajo", "Obtener rendimiento de 3 o menos en un partido", 1, rendimientoBajo);
        Agregar(GAnimo, "Ánimo Bajo", "Obtener ánimo de 3 o menos en un partido", 1, animoBajo);

        Agregar(GPromedios, "Promedio Goleador", "Mantener un promedio de 0,5 goles por partido", 0.5, promedioGoles, "0.##");
        Agregar(GPromedios, "Promedio Asistente", "Mantener un promedio de 0,5 asistencias por partido", 0.5, promedioAsistencias, "0.##");
        Agregar(GPromedios, "Promedio Rendimiento Alto", "Mantener un rendimiento promedio de 7 o más", 7, promedioRendimiento, "0.0");
        Agregar(GPromedios, "Promedio Ánimo Alto", "Mantener un ánimo promedio de 7 o más", 7, promedioAnimo, "0.0");

        Agregar(GRend, "Rendimiento Cercano a Perfecto", "Obtener rendimiento de 9 o más en un partido", 1, rendimientoCasiPerfecto);
        Agregar(GAnimo, "Ánimo Cercano a Perfecto", "Obtener ánimo de 9 o más en un partido", 1, animoCasiPerfecto);
        Agregar(GEspeciales, "Día Perfecto", "Obtener rendimiento y ánimo perfectos en un partido", 1, diaPerfecto);

        Agregar(GRachas, "Racha de Victorias", "Ganar 3 partidos consecutivos", 3, rachaVictorias);
        Agregar(GRachas, "Racha de Derrotas", "Perder 3 partidos consecutivos", 3, rachaDerrotas);
        Agregar(GRachas, "Racha de Empates", "Empatar 3 partidos consecutivos", 3, rachaEmpates);

        Agregar(GUltimo, "Último Gol", "Anotar en el último partido", 1, Ultimo(p => p.Goles));
        Agregar(GUltimo, "Última Asistencia", "Asistir en el último partido", 1, Ultimo(p => p.Asistencias));
        Agregar(GUltimo, "Último Rendimiento Perfecto", "Rendimiento perfecto (10) en el último partido", 10, Ultimo(p => p.Rendimiento));
        Agregar(GUltimo, "Último Ánimo Perfecto", "Ánimo perfecto (10) en el último partido", 10, Ultimo(p => p.EstadoAnimo));

        Agregar(GPorResultado, "Goleador en Empates Experto", "Anotar 10 goles en empates", 10, golesEmpates);
        Agregar(GPorResultado, "Asistente en Empates Experto", "Dar 10 asistencias en empates", 10, asistenciasEmpates);
        Agregar(GPorResultado, "Rendimiento en Derrotas Experto", "Acumular 100 puntos de rendimiento en derrotas", 100, rendimientoDerrotas);
        Agregar(GPorResultado, "Ánimo en Derrotas Experto", "Acumular 100 puntos de ánimo en derrotas", 100, animoDerrotas);
        Agregar(GGoles, "10 Partidos Sin Goles", "Jugar 10 partidos sin anotar", 10, sinGoles);
        Agregar(GAsist, "10 Partidos Sin Asistencias", "Jugar 10 partidos sin asistir", 10, sinAsistencias);
        Agregar(GGoles, "10 Partidos con Goles", "Anotar en 10 partidos", 10, conGoles);
        Agregar(GAsist, "10 Partidos con Asistencias", "Asistir en 10 partidos", 10, conAsistencias);
        Agregar(GPartidos, "Contribuidor Avanzado", "Contribuir en 25 partidos", 25, conContribucion);
        Agregar(GEspeciales, "Hat-Tricker Doble Experto", "Anotar 4 o más goles en 10 partidos", 10, hatTricksDobles);
        Agregar(GEspeciales, "Póker Asistente Doble Experto", "Dar 5 o más asistencias en 10 partidos", 10, asistenciasDobles);
        Agregar(GRend, "Rendimiento Alto Experto", "Obtener rendimiento de 8 o más en 25 partidos", 25, rendimientoAlto);
        Agregar(GAnimo, "Ánimo Alto Experto", "Obtener ánimo de 8 o más en 25 partidos", 25, animoAlto);
        Agregar(GRend, "Rendimiento Bajo Experto", "Obtener rendimiento de 3 o menos en 5 partidos", 5, rendimientoBajo);
        Agregar(GAnimo, "Ánimo Bajo Experto", "Obtener ánimo de 3 o menos en 5 partidos", 5, animoBajo);
        Agregar(GPromedios, "Promedio Goleador Experto", "Mantener un promedio de 1 gol por partido", 1, promedioGoles, "0.##");
        Agregar(GPromedios, "Promedio Asistente Experto", "Mantener un promedio de 1 asistencia por partido", 1, promedioAsistencias, "0.##");
        Agregar(GRend, "Rendimiento Cercano a Perfecto Experto", "Obtener rendimiento de 9 o más en 10 partidos", 10, rendimientoCasiPerfecto);
        Agregar(GAnimo, "Ánimo Cercano a Perfecto Experto", "Obtener ánimo de 9 o más en 10 partidos", 10, animoCasiPerfecto);
        Agregar(GEspeciales, "Día Perfecto Experto", "Obtener rendimiento y ánimo perfectos en 5 partidos", 5, diaPerfecto);
        Agregar(GRachas, "Racha de Victorias Experta", "Ganar 5 partidos consecutivos", 5, rachaVictorias);
        Agregar(GRachas, "Racha de Derrotas Experta", "Perder 5 partidos consecutivos", 5, rachaDerrotas);
        Agregar(GRachas, "Racha de Empates Experta", "Empatar 5 partidos consecutivos", 5, rachaEmpates);

        return lista;
    }

    private static Func<IReadOnlyList<PartidoListItem>, double> Suma(
        Func<PartidoListItem, int> valor, ResultadoPartido? resultado = null)
        => ps => ps.Where(p => resultado is null || p.Resultado == resultado).Sum(valor);

    private static Func<IReadOnlyList<PartidoListItem>, double> Contar(Func<PartidoListItem, bool> condicion)
        => ps => ps.Count(condicion);

    private static Func<IReadOnlyList<PartidoListItem>, double> PromedioCalificado(Func<PartidoListItem, int> valor)
        => ps =>
        {
            var notas = ps.Select(valor).Where(v => v > 0).ToList();
            return notas.Count == 0 ? 0 : notas.Average();
        };

    private static Func<IReadOnlyList<PartidoListItem>, double> Ultimo(Func<PartidoListItem, int> valor)
        => ps => ps.Count == 0 ? 0 : valor(ps[^1]);

    private static Func<IReadOnlyList<PartidoListItem>, double> RachaMaxima(ResultadoPartido resultado)
        => ps =>
        {
            int mejor = 0, actual = 0;
            foreach (var p in ps.Where(p => p.Resultado != ResultadoPartido.NoDefinido))
            {
                actual = p.Resultado == resultado ? actual + 1 : 0;
                mejor = Math.Max(mejor, actual);
            }
            return mejor;
        };
}

/// <summary>Cálculo puro del progreso y estado de cada logro (logros.c de MiFutbolC).</summary>
public static class Logros
{
    public static EstadoLogro Estado(double progreso, double objetivo)
        => progreso >= objetivo ? EstadoLogro.Completado
         : progreso > 0 ? EstadoLogro.EnProgreso
         : EstadoLogro.NoIniciado;

    /// <param name="camisetaId">Null = todos los partidos; si no, solo los jugados con esa camiseta.</param>
    public static IReadOnlyList<LogroCalculado> Calcular(IReadOnlyList<PartidoListItem> partidos, long? camisetaId = null)
    {
        var cronologico = partidos
            .Where(p => camisetaId is null || p.CamisetaId == camisetaId)
            .OrderBy(p => p.FechaHora)
            .ThenBy(p => p.Id)
            .ToList();

        var cache = new Dictionary<Func<IReadOnlyList<PartidoListItem>, double>, double>(ReferenceEqualityComparer.Instance);
        var resultado = new List<LogroCalculado>(CatalogoLogros.Todos.Count);
        foreach (var definicion in CatalogoLogros.Todos)
        {
            if (!cache.TryGetValue(definicion.Progreso, out double progreso))
            {
                progreso = definicion.Progreso(cronologico);
                cache[definicion.Progreso] = progreso;
            }
            resultado.Add(new LogroCalculado(definicion, progreso, Estado(progreso, definicion.Objetivo)));
        }
        return resultado;
    }
}