using System.ComponentModel;
using System.Reflection;

namespace MiFutbolC.Domain.Enums;

public enum TipoPartido
{
    [Description("Amistoso")] Amistoso = 1,

    [Description("Torneo")] Torneo = 2,

    [Description("Entrenamiento")] Entrenamiento = 3
}

public enum ResultadoPartido
{
    [Description("Sin definir")] NoDefinido = 0,

    [Description("Victoria")] Victoria = 1,

    [Description("Empate")] Empate = 2,

    [Description("Derrota")] Derrota = 3
}

public enum Clima
{
    [Description("Sin definir")] NoDefinido = 0,

    [Description("Despejado")] Despejado = 1,

    [Description("Nublado")] Nublado = 2,

    [Description("Lluvia")] Lluvia = 3,

    [Description("Ventoso")] Ventoso = 4,

    [Description("Mucho calor")] MuchoCalor = 5,

    [Description("Mucho frío")] MuchoFrio = 6,

    [Description("Frío")] Frio = 7,

    [Description("Calor")] Calor = 8,

    [Description("Llovizna leve")] LloviznaLeve = 9,

    [Description("Lluvia moderada")] LluviaModerada = 10,

    [Description("Lluvia fuerte")] LluviaFuerte = 11,

    [Description("Cancha inundada")] CanchaInundada = 12
}

public enum FranjaHoraria
{
    [Description("Sin definir")] NoDefinida = 0,

    [Description("Madrugada")] Madrugada = 1,

    [Description("Mañana")] Manana = 2,

    [Description("Mediodía")] Mediodia = 3,

    [Description("Tarde")] Tarde = 4,

    [Description("Atardecer")] Atardecer = 5,

    [Description("Noche")] Noche = 6
}

public enum EstadoCancha
{
    [Description("Sin definir")] NoDefinido = 0,

    [Description("Excelente")] Excelente = 1,

    [Description("Buena")] Buena = 2,

    [Description("Regular")] Regular = 3,

    [Description("Mala")] Mala = 4,

    [Description("Pésima")] Pesima = 5
}

public enum Tarjeta
{
    [Description("No")] No = 1,

    [Description("Amarilla")] Amarilla = 2,

    [Description("Roja")] Roja = 3
}

public enum DolorFisico
{
    [Description("Ninguna")] Ninguna = 0,

    [Description("Leve")] Leve = 1,

    [Description("Moderada")] Moderada = 2,

    [Description("Fuerte")] Fuerte = 3
}

public enum Arbitraje
{
    [Description("Sin definir")] NoDefinido = 0,

    [Description("Muy malo")] MuyMalo = 1,

    [Description("Regular")] Regular = 2,

    [Description("Normal")] Normal = 3,

    [Description("Bueno")] Bueno = 4,

    [Description("Excelente")] Excelente = 5
}

public enum AtajasteTodo
{
    [Description("No especificado")] NoEspecificado = 0,

    [Description("Sí")] Si = 1,

    [Description("No")] No = 2
}

public enum EstadoLesion
{
    [Description("ACTIVA")] Activa = 1,

    [Description("EN TRATAMIENTO")] EnTratamiento = 2,

    [Description("MEJORANDO")] Mejorando = 3,

    [Description("RECUPERADO")] Recuperado = 4,

    [Description("RECAIDA")] Recaida = 5
}

public enum EstadoFisicoCamiseta
{
    [Description("Nueva")] Nueva,

    [Description("Buena")] Buena,

    [Description("Desgastada")] Desgastada,

    [Description("Rota")] Rota,

    [Description("Otra")] Otra
}

public enum TechadaEstado
{
    [Description("No")] No = 0,

    [Description("Sí")] Si = 1,

    [Description("No sé")] NoSe = 2
}

public enum TipoCancha
{
    [Description("No especificado")] NoEspecificado = 0,

    [Description("Fútbol 5")] Futbol5 = 5,

    [Description("Fútbol 7")] Futbol7 = 7,

    [Description("Fútbol 8")] Futbol8 = 8,

    [Description("Fútbol 11")] Futbol11 = 11,

    [Description("Otro")] Otro = 99
}

public enum Superficie
{
    [Description("No sé")] NoSe = 0,

    [Description("Natural")] Natural = 1,

    [Description("Sintético")] Sintetico = 2,

    [Description("Cemento")] Cemento = 3,

    [Description("Otra")] Otra = 4
}

public sealed record EnumOption<T>(T Valor, string Texto) where T : struct, Enum
{
    public override string ToString() => Texto;
}

public static class EnumHelper
{
    // Las grillas piden la descripción en cada repintado: se cachea para no usar reflexión por celda.
    private static class CacheDescripcion<T> where T : struct, Enum
    {
        public static readonly System.Collections.Concurrent.ConcurrentDictionary<T, string> Valores = new();
    }

    public static string Descripcion<T>(this T value) where T : struct, Enum
        => CacheDescripcion<T>.Valores.GetOrAdd(value, static v =>
        {
            var member = typeof(T).GetMember(v.ToString()).FirstOrDefault();
            return member?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? v.ToString();
        });

    public static IReadOnlyList<EnumOption<T>> Opciones<T>() where T : struct, Enum
        => Enum.GetValues<T>()
            .Select(v => new EnumOption<T>(v, v.Descripcion()))
            .ToList();

    public static IReadOnlyList<EnumOption<T>> OpcionesSinCero<T>() where T : struct, Enum
        => Enum.GetValues<T>()
            .Where(v => Convert.ToInt64(v) != 0)
            .Select(v => new EnumOption<T>(v, v.Descripcion()))
            .ToList();

    public static string[] NombresEstadoFisico()
        => Enum.GetValues<EstadoFisicoCamiseta>().Select(v => v.Descripcion()).ToArray();

    public static string DescribirEstadoFisico(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return EstadoFisicoCamiseta.Nueva.Descripcion();
        }

        var encontrado = Enum.GetValues<EstadoFisicoCamiseta>()
            .FirstOrDefault(v => string.Equals(v.Descripcion(), valor, StringComparison.OrdinalIgnoreCase)
                                 || string.Equals(v.ToString(), valor, StringComparison.OrdinalIgnoreCase));
        return encontrado == default ? valor : encontrado.Descripcion();
    }
}

public static class EstadoLesionDb
{
    public static string ToDb(EstadoLesion estado) => estado.Descripcion();

    public static EstadoLesion FromDb(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return EstadoLesion.Activa;
        }

        var limpio = valor.Trim();
        foreach (var estado in Enum.GetValues<EstadoLesion>())
        {
            if (string.Equals(estado.Descripcion(), limpio, StringComparison.OrdinalIgnoreCase)
                || string.Equals(estado.ToString(), limpio, StringComparison.OrdinalIgnoreCase))
            {
                return estado;
            }
        }

        if (int.TryParse(limpio, out int codigo) && Enum.IsDefined(typeof(EstadoLesion), codigo))
        {
            return (EstadoLesion)codigo;
        }

        return EstadoLesion.Activa;
    }
}