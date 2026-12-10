namespace MiFutbolC.Domain.Sync;

/// <summary>Cómo se traduce una columna local a su clave del payload v2.</summary>
public enum TipoCampo
{
    Texto,

    Entero,

    /// <summary>Entero con centinela -1 local que viaja como null.</summary>
    EnteroMenosUnoNull,

    EnteroNullable,

    RealNullable,

    Bool,

    /// <summary>0 = no especificado, 1 = sí, 2 = no ↔ null / true / false.</summary>
    TriBool,

    Enum,

    FormatoPartido,

    ArrayTipoCancha,

    ArraySuperficie,

    Relacion,

    FechaHora
}

public sealed record SyncCampo(
    string Clave,
    string Columna,
    TipoCampo Tipo,
    object? Defecto = null,
    IReadOnlyDictionary<long, string?>? Codigos = null,
    string? Relacion = null,
    bool Obligatorio = false);

public sealed record SyncEntidad(string Tabla, string Coleccion, IReadOnlyList<SyncCampo> Campos)
{
    public bool TieneActiva => Tabla != "partido";
}

/// <summary>
/// Contrato de sync v2 (MiFutbolServidor/CONTRATO_SYNC.md, secciones 2 y 3):
/// qué columna local corresponde a cada clave y el texto canónico de cada
/// enum de Domain/Enums.
/// </summary>
public static class SyncCatalogo
{
    /// <summary>uuid de las filas "Sin cancha" / "Sin camiseta": nunca viajan.</summary>
    public const string UuidPendiente = "00000000-0000-0000-0000-000000000000";

    // Códigos de Domain/Enums (los mismos que MiFutbolC) → canónico; null = sin dato.
    public static readonly IReadOnlyDictionary<long, string?> Resultado = new Dictionary<long, string?>
    {
        [0] = null,
        [1] = "victoria",
        [2] = "empate",
        [3] = "derrota"
    };

    public static readonly IReadOnlyDictionary<long, string?> TipoPartido = new Dictionary<long, string?>
    {
        [1] = "amistoso",
        [2] = "torneo",
        [3] = "entrenamiento"
    };

    // Tarjeta.No (1) es "ninguna".
    public static readonly IReadOnlyDictionary<long, string?> Tarjeta = new Dictionary<long, string?>
    {
        [1] = "ninguna",
        [2] = "amarilla",
        [3] = "roja"
    };

    public static readonly IReadOnlyDictionary<long, string?> EstadoCancha = new Dictionary<long, string?>
    {
        [0] = null,
        [1] = "excelente",
        [2] = "buena",
        [3] = "regular",
        [4] = "mala",
        [5] = "pesima"
    };

    public static readonly IReadOnlyDictionary<long, string?> Clima = new Dictionary<long, string?>
    {
        [0] = null,
        [1] = "despejado",
        [2] = "nublado",
        [3] = "lluvia",
        [4] = "ventoso",
        [5] = "mucho_calor",
        [6] = "mucho_frio",
        [7] = "frio",
        [8] = "calor",
        [9] = "llovizna_leve",
        [10] = "lluvia_moderada",
        [11] = "lluvia_fuerte",
        [12] = "cancha_inundada"
    };

    public static readonly IReadOnlyDictionary<long, string?> Dia = new Dictionary<long, string?>
    {
        [0] = null,
        [1] = "madrugada",
        [2] = "manana",
        [3] = "mediodia",
        [4] = "tarde",
        [5] = "atardecer",
        [6] = "noche"
    };

    // "parcial" no existe en C#: llega como desconocido y cae al defecto no_se (2).
    public static readonly IReadOnlyDictionary<long, string?> TechadaEstado = new Dictionary<long, string?>
    {
        [1] = "si",
        [0] = "no",
        [2] = "no_se"
    };

    /// <summary>Código simple de CanchaCatalogs, en el orden del contrato.</summary>
    public static readonly IReadOnlyList<(int Codigo, string Canonico)> TiposCancha =
        [(5, "futbol_5"), (7, "futbol_7"), (8, "futbol_8"), (11, "futbol_11"), (99, "otro")];

    public static readonly IReadOnlyList<(int Codigo, string Canonico)> Superficies =
        [(1, "natural"), (2, "sintetico"), (3, "cemento"), (4, "otra")];

    /// <summary>Texto local de formato_partido (PartidoEditForm) ↔ canónico.</summary>
    public static readonly IReadOnlyList<(string Local, string Canonico)> FormatosPartido =
        [("Fútbol 5", "futbol_5"), ("Fútbol 7", "futbol_7"), ("Fútbol 8", "futbol_8"), ("Fútbol 11", "futbol_11")];

    private static SyncCampo T(string clave, string? columna = null, bool obligatorio = false)
        => new(clave, columna ?? clave, TipoCampo.Texto, "", Obligatorio: obligatorio);

    private static SyncCampo I(string clave, string? columna = null, long defecto = 0, bool obligatorio = false)
        => new(clave, columna ?? clave, TipoCampo.Entero, defecto, Obligatorio: obligatorio);

    private static SyncCampo B(string clave, string? columna = null, bool defecto = false)
        => new(clave, columna ?? clave, TipoCampo.Bool, defecto ? 1L : 0L);

    private static SyncCampo R(string clave) => new(clave, clave, TipoCampo.RealNullable);

    private static SyncCampo E(string clave, IReadOnlyDictionary<long, string?> codigos, long defecto, string? columna = null)
        => new(clave, columna ?? clave, TipoCampo.Enum, defecto, codigos);

    private static SyncCampo Rel(string clave, string columna, string entidad)
        => new(clave, columna, TipoCampo.Relacion, Relacion: entidad);

    public static readonly SyncEntidad Cancha = new("cancha", "canchas_sync",
    [
        T("nombre", obligatorio: true),
        T("telefono"),
        T("direccion"),
        T("localidad"),
        R("latitud"),
        R("longitud"),
        new("tipo_cancha", "tipo_cancha_codigo", TipoCampo.ArrayTipoCancha, 0L),
        new("superficie", "superficie_codigo", TipoCampo.ArraySuperficie, 0L),
        E("techada_estado", TechadaEstado, 2, "techada_estado_codigo"),
        B("tiene_iluminacion"),
        new("horario_apertura_min", "horario_apertura_min", TipoCampo.EnteroMenosUnoNull, -1L),
        new("horario_cierre_min", "horario_cierre_min", TipoCampo.EnteroMenosUnoNull, -1L),
        I("precio_hora_dia_centavos"),
        I("precio_hora_noche_centavos"),
        B("tiene_vestuarios"),
        B("tiene_duchas"),
        B("tiene_buffet"),
        B("tiene_estacionamiento"),
        I("cantidad_canchas", defecto: 1),
        B("tiene_grabacion"),
        new("tiene_marcador", "tiene_marcador", TipoCampo.TriBool, 0L),
        T("estado"),
        T("descripcion"),
        T("contacto_alt"),
        B("activa", defecto: true)
    ]);

    public static readonly SyncEntidad Camiseta = new("camiseta", "camisetas_sync",
    [
        T("nombre", obligatorio: true),
        T("color_principal"),
        T("color_secundario"),
        T("marca"),
        T("modelo"),
        T("temporada"),
        T("estado_fisico"),
        T("fecha_compra"),
        I("costo_centavos"),
        T("observaciones"),
        T("proveedor"),
        B("fue_regalo"),
        T("regalo_de"),
        B("activa", defecto: true)
    ]);

    public static readonly SyncEntidad Botin = new("botin", "botines_sync",
    [
        T("nombre", obligatorio: true),
        T("marca"),
        T("modelo"),
        T("talla"),
        T("superficie"),
        T("estado_fisico"),
        T("fecha_compra"),
        I("costo_centavos"),
        B("activa", defecto: true)
    ]);

    public static readonly SyncEntidad Partido = new("partido", "partidos_sync",
    [
        new("fecha_hora", "fecha_hora", TipoCampo.FechaHora, Obligatorio: true),
        I("goles", obligatorio: true),
        I("asistencias", obligatorio: true),
        Rel("cancha_uuid", "cancha_id", "cancha"),
        Rel("camiseta_uuid", "camiseta_id", "camiseta"),
        Rel("botin_uuid", "botin_id", "botin"),
        E("resultado", Resultado, 0),
        new("goles_equipo", "goles_equipo", TipoCampo.EnteroMenosUnoNull, -1L),
        new("goles_rival", "goles_rival", TipoCampo.EnteroMenosUnoNull, -1L),
        I("diferencia_gol"),
        I("goles_en_contra"),
        new("atajaste_todo_el_partido", "atajaste_todo_el_partido", TipoCampo.TriBool, 0L),
        E("tipo_partido", TipoPartido, 1),
        T("rival_nombre"),
        T("tipo_rival"),
        new("formato_partido", "formato_partido", TipoCampo.FormatoPartido, ""),
        T("posicion_jugada"),
        I("minutos_jugados"),
        I("rendimiento_general"),
        I("cansancio"),
        I("estado_animo"),
        I("intensidad"),
        I("esfuerzo_percibido"),
        I("rating_tecnico"),
        I("rating_fisico"),
        I("rating_mental"),
        I("dolor_fisico"),
        I("arbitraje_score"),
        T("arbitraje"),
        T("condicion_cancha"),
        E("estado_cancha", EstadoCancha, 0),
        E("clima", Clima, 0),
        E("dia", Dia, 0),
        E("tarjeta", Tarjeta, 1),
        I("precio_centavos", "precio"),
        T("comentario_personal"),
        T("lo_mejor"),
        T("que_mejorar"),
        T("eventos_clave"),
        T("tags"),
        T("goles_detalle"),
        T("asistencias_detalle"),
        R("temperatura_c"),
        R("apparent_temp_c"),
        R("precip_mm"),
        R("wind_kmh"),
        new("weather_code", "weather_code", TipoCampo.EnteroNullable),
        T("clima_json"),
        B("favorito")
    ]);

    /// <summary>Orden de la regla 7: cancha → camiseta → botín → partido.</summary>
    public static readonly IReadOnlyList<SyncEntidad> Todas = [Cancha, Camiseta, Botin, Partido];

    public static SyncEntidad Por(string tabla)
        => Todas.FirstOrDefault(e => e.Tabla == tabla)
           ?? throw new ArgumentException($"Entidad de sync desconocida: {tabla}", nameof(tabla));
}