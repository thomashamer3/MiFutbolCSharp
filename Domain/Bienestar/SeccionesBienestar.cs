using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Domain.Bienestar;

public enum TipoCampoBienestar
{
    Fecha,
    Entero,
    Decimal,
    Booleano,
    Opcion,
    Texto
}

/// <summary>Campo editable. Min/Max: rango del número, o largo máximo del texto.</summary>
public sealed record CampoBienestar(
    string Clave,
    string Etiqueta,
    TipoCampoBienestar Tipo,
    int Min = 0,
    int Max = 0,
    IReadOnlyList<string>? Opciones = null,
    bool Obligatorio = false,
    bool EnGrilla = true);

/// <summary>Sección de Bienestar: una tabla plana descrita por sus campos (lista cerrada, como en MiFutbolR).</summary>
public sealed class SeccionBienestar
{
    public required string Titulo { get; init; }
    public required string Singular { get; init; }
    public required string Tabla { get; init; }
    public required IReadOnlyList<CampoBienestar> Campos { get; init; }
    public string CampoFecha { get; init; } = "fecha";
    public bool FechaUnica { get; init; }
}

/// <summary>
/// Fila de una sección. Tipos según el campo: DateTime, int, double?, bool o string.
/// </summary>
public sealed class RegistroBienestar : IListItem
{
    public long Id { get; set; }
    public Dictionary<string, object?> Valores { get; init; } = [];

    public DateTime Fecha(string clave = "fecha") => Valores.GetValueOrDefault(clave) is DateTime f ? f : DateTime.MinValue;
    public int Entero(string clave) => Valores.GetValueOrDefault(clave) is int n ? n : 0;
    public bool Si(string clave) => Valores.GetValueOrDefault(clave) is true;
    public double? Decimal(string clave) => Valores.GetValueOrDefault(clave) as double?;
    public string Texto(string clave) => Valores.GetValueOrDefault(clave) as string ?? "";
}

public static class SeccionesBienestar
{
    private static readonly Dictionary<string, string> ConTilde = new()
    {
        ["Tecnica"] = "Técnica",
        ["Recuperacion"] = "Recuperación",
        ["Visualizacion"] = "Visualización",
        ["Reflexion"] = "Reflexión",
        ["Despues"] = "Después",
        ["N/A"] = "Sin partido"
    };

    public static readonly SeccionBienestar Habitos = new()
    {
        Titulo = "Hábitos",
        Singular = "hábito",
        Tabla = "bienestar_habito",
        Campos =
        [
            Fecha(),
            Si("dormi_bien", "Durmió bien"),
            Escala("hidratacion", "Hidratación"),
            Si("alcohol", "Alcohol"),
            Texto("estado_animico", "Estado anímico", 40),
            Escala("nervios", "Nervios"),
            Escala("confianza", "Confianza"),
            Escala("motivacion", "Motivación"),
            Texto("notas", "Notas", 240)
        ]
    };

    public static readonly SeccionBienestar Entrenamientos = new()
    {
        Titulo = "Entrenamientos",
        Singular = "entrenamiento",
        Tabla = "bienestar_entrenamiento",
        Campos =
        [
            Fecha(),
            Opcion("tipo", "Tipo", "Fuerza", "Resistencia", "Tecnica", "Recuperacion"),
            new("duracion_min", "Duración (min)", TipoCampoBienestar.Entero, 1, 600),
            new("intensidad", "Intensidad (1-10)", TipoCampoBienestar.Entero, 1, 10),
            Si("omitido", "Omitido"),
            Texto("notas", "Notas", 240)
        ]
    };

    public static readonly SeccionBienestar Comidas = new()
    {
        Titulo = "Comidas",
        Singular = "comida",
        Tabla = "bienestar_comida",
        Campos =
        [
            Fecha(),
            Opcion("tipo", "Tipo", "Desayuno", "Almuerzo", "Cena", "Snack"),
            Opcion("calidad", "Calidad", "Buena", "Regular", "Mala"),
            Texto("descripcion", "Descripción", 240)
        ]
    };

    public static readonly SeccionBienestar DiasNutricionales = new()
    {
        Titulo = "Día nutricional",
        Singular = "día nutricional",
        Tabla = "bienestar_dia_nutricional",
        FechaUnica = true,
        Campos =
        [
            Fecha(),
            Opcion("hidratacion", "Hidratación", "Alta", "Media", "Baja"),
            Si("alcohol", "Alcohol"),
            new("peso_corporal", "Peso corporal (kg)", TipoCampoBienestar.Decimal, 20, 300),
            Texto("notas", "Notas", 240)
        ]
    };

    public static readonly SeccionBienestar Mental = new()
    {
        Titulo = "Estado mental",
        Singular = "sesión mental",
        Tabla = "bienestar_sesion_mental",
        Campos =
        [
            Fecha(),
            Opcion("tipo", "Tipo", "Charla", "Visualizacion", "Reflexion"),
            Opcion("momento", "Momento del partido", "N/A", "Antes", "Despues"),
            Escala("confianza", "Confianza"),
            Escala("estres", "Estrés"),
            Escala("motivacion", "Motivación"),
            Escala("presion", "Presión"),
            Escala("concentracion", "Concentración"),
            Texto("miedos", "Miedos", 240, enGrilla: false),
            Texto("pensamientos_clave", "Pensamientos clave", 240),
            Texto("texto_libre", "Texto libre", 400, enGrilla: false)
        ]
    };

    public static readonly SeccionBienestar Objetivos = new()
    {
        Titulo = "Objetivos",
        Singular = "objetivo",
        Tabla = "bienestar_objetivo",
        CampoFecha = "fecha_fin",
        Campos =
        [
            new("nombre", "Objetivo", TipoCampoBienestar.Texto, Max: 120, Obligatorio: true),
            Fecha("fecha_inicio", "Inicio"),
            Fecha("fecha_fin", "Fin"),
            Opcion("estado", "Estado", "Activo", "Logrado", "Abandonado"),
            Texto("notas", "Notas", 240)
        ]
    };

    public static readonly IReadOnlyList<SeccionBienestar> Todas =
        [Habitos, Entrenamientos, Comidas, DiasNutricionales, Mental, Objetivos];

    /// <summary>Texto en pantalla de una opción guardada sin tildes.</summary>
    public static string Mostrar(string opcion) => ConTilde.GetValueOrDefault(opcion, opcion);

    private static CampoBienestar Fecha(string clave = "fecha", string etiqueta = "Fecha")
        => new(clave, etiqueta, TipoCampoBienestar.Fecha, Obligatorio: true);

    private static CampoBienestar Escala(string clave, string etiqueta)
        => new(clave, $"{etiqueta} (0-10)", TipoCampoBienestar.Entero, 0, 10);

    private static CampoBienestar Si(string clave, string etiqueta) => new(clave, etiqueta, TipoCampoBienestar.Booleano);

    private static CampoBienestar Texto(string clave, string etiqueta, int max, bool enGrilla = true)
        => new(clave, etiqueta, TipoCampoBienestar.Texto, Max: max, EnGrilla: enGrilla);

    private static CampoBienestar Opcion(string clave, string etiqueta, params string[] opciones)
        => new(clave, etiqueta, TipoCampoBienestar.Opcion, Opciones: opciones, Obligatorio: true);
}
