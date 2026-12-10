using MiFutbolC.Domain.Enums;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MiFutbolC.Domain.Sync;

/// <summary>Resuelve relaciones por uuid (regla 10) contra la base local.</summary>
public interface ISyncResolver
{
    long? IdPorUuid(string entidad, string uuid);

    string? UuidPorId(string entidad, long id);

    /// <summary>Id de la fila "Sin X" si la FK es NOT NULL; null si admite NULL.</summary>
    long? IdPendiente(string entidad);
}

/// <summary>
/// Traduce entre el payload v2 y una fila local (columna → valor SQLite:
/// long, double, string o null). Trabaja con JsonNode y lee las fechas como
/// string: nunca se convierten a DateTime.
/// </summary>
public static partial class SyncCodec
{
    public static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$")]
    private static partial Regex FechaHoraRegex();

    /// <summary>Parsea un payload completo. Devuelve el error si falta una clave obligatoria.</summary>
    public static Dictionary<string, object?> Parsear(
        SyncEntidad entidad, JsonObject payload, ISyncResolver resolver, out string? error)
    {
        error = null;
        var fila = new Dictionary<string, object?>();
        foreach (SyncCampo campo in entidad.Campos)
        {
            JsonNode? nodo = payload[campo.Clave];
            if (campo.Obligatorio && !EsValidoObligatorio(campo, nodo))
            {
                error = $"{entidad.Coleccion}: clave obligatoria '{campo.Clave}' ausente o inválida";
                return fila;
            }
            fila[campo.Columna] = ParsearCampo(campo, nodo, resolver);
        }
        return fila;
    }

    /// <summary>
    /// Regla 5: parte del payload preservado y reescribe una clave conocida
    /// solo si el valor local difiere del que se obtiene al parsear el preservado.
    /// </summary>
    public static JsonObject Serializar(
        SyncEntidad entidad, IReadOnlyDictionary<string, object?> fila, JsonObject? preservado, ISyncResolver resolver)
    {
        var salida = (JsonObject?)preservado?.DeepClone() ?? new JsonObject();
        foreach (SyncCampo campo in entidad.Campos)
        {
            object? local = Normalizar(campo, fila.GetValueOrDefault(campo.Columna));
            if (preservado is null || !Equals(ParsearCampo(campo, preservado[campo.Clave], resolver), local))
            {
                salida[campo.Clave] = Escribir(campo, local, resolver);
            }
        }
        return salida;
    }

    public static JsonObject? ParsearObjeto(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(json) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string? Texto(JsonNode? nodo)
        => nodo is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null;

    private static bool EsValidoObligatorio(SyncCampo campo, JsonNode? nodo) => campo.Tipo switch
    {
        TipoCampo.FechaHora => Texto(nodo) is { } s && FechaHoraRegex().IsMatch(s),
        TipoCampo.Entero => TryEntero(nodo, out _),
        _ => Texto(nodo) is not null
    };

    private static object? ParsearCampo(SyncCampo campo, JsonNode? nodo, ISyncResolver resolver)
    {
        switch (campo.Tipo)
        {
            case TipoCampo.Texto:
                return Texto(nodo) ?? "";

            case TipoCampo.Entero:
            case TipoCampo.EnteroMenosUnoNull:
                return TryEntero(nodo, out long n) ? n : campo.Defecto;

            case TipoCampo.EnteroNullable:
                return TryEntero(nodo, out long m) ? m : null;

            case TipoCampo.RealNullable:
                return TryReal(nodo, out double d) ? d : null;

            case TipoCampo.Bool:
                return Booleano(nodo) is { } b ? (b ? 1L : 0L) : campo.Defecto;

            case TipoCampo.TriBool:
                return Booleano(nodo) switch { true => 1L, false => 2L, null => 0L };

            case TipoCampo.Enum:
                {
                    string? canonico = Texto(nodo);
                    foreach (var (codigo, texto) in campo.Codigos!)
                    {
                        if (texto == canonico)
                        {
                            return codigo;
                        }
                    }
                    return campo.Defecto;
                }
            case TipoCampo.FormatoPartido:
                {
                    string? canonico = Texto(nodo);
                    return SyncCatalogo.FormatosPartido.FirstOrDefault(f => f.Canonico == canonico).Local ?? "";
                }
            case TipoCampo.ArrayTipoCancha:
                return (long)CanchaCatalogs.CodificarTipo(CodigosDeArray(nodo, SyncCatalogo.TiposCancha));

            case TipoCampo.ArraySuperficie:
                // "tierra" solo existe en Ionic: aquí se muestra como "otra" (la regla 5 conserva el original).
                return (long)CanchaCatalogs.CodificarSuperficie(
                    CodigosDeArray(nodo, [.. SyncCatalogo.Superficies, (4, "tierra")]));

            case TipoCampo.Relacion:
                {
                    string? uuid = Texto(nodo);
                    long? id = string.IsNullOrEmpty(uuid) ? null : resolver.IdPorUuid(campo.Relacion!, uuid);
                    return id ?? resolver.IdPendiente(campo.Relacion!);
                }
            case TipoCampo.FechaHora:
                return Texto(nodo) is { } s && FechaHoraRegex().IsMatch(s) ? s.Replace('T', ' ') : "";

            default:
                throw new ArgumentOutOfRangeException(nameof(campo));
        }
    }

    /// <summary>Lleva el valor leído de SQLite al mismo tipo que produce ParsearCampo.</summary>
    private static object? Normalizar(SyncCampo campo, object? valor)
    {
        if (valor is DBNull)
        {
            valor = null;
        }

        return campo.Tipo switch
        {
            TipoCampo.Texto or TipoCampo.FormatoPartido or TipoCampo.FechaHora => Convert.ToString(valor, CultureInfo.InvariantCulture) ?? "",
            TipoCampo.RealNullable => valor is null ? null : Convert.ToDouble(valor, CultureInfo.InvariantCulture),
            TipoCampo.EnteroNullable or TipoCampo.Relacion => valor is null ? null : Convert.ToInt64(valor, CultureInfo.InvariantCulture),
            _ => valor is null ? campo.Defecto : Convert.ToInt64(valor, CultureInfo.InvariantCulture)
        };
    }

    private static JsonNode? Escribir(SyncCampo campo, object? local, ISyncResolver resolver)
    {
        switch (campo.Tipo)
        {
            case TipoCampo.Texto:
                return JsonValue.Create((string)local!);

            case TipoCampo.Entero:
                return JsonValue.Create((long)local!);

            case TipoCampo.EnteroMenosUnoNull:
                return (long)local! < 0 ? null : JsonValue.Create((long)local);

            case TipoCampo.EnteroNullable:
                return local is long n ? JsonValue.Create(n) : null;

            case TipoCampo.RealNullable:
                return local is double d ? JsonValue.Create(d) : null;

            case TipoCampo.Bool:
                return JsonValue.Create((long)local! == 1);

            case TipoCampo.TriBool:
                return (long)local! switch { 1 => JsonValue.Create(true), 2 => JsonValue.Create(false), _ => null };

            case TipoCampo.Enum:
                {
                    var codigos = campo.Codigos!;
                    string? canonico = codigos.TryGetValue((long)local!, out string? t) ? t : codigos[(long)campo.Defecto!];
                    return canonico is null ? null : JsonValue.Create(canonico);
                }
            case TipoCampo.FormatoPartido:
                {
                    // shortcut: "Otro" (solo existe en C#) no tiene canónico y viaja como null.
                    string sinAcento = ((string)local!).Replace('ú', 'u').Trim();
                    string? canonico = SyncCatalogo.FormatosPartido
                        .FirstOrDefault(f => string.Equals(f.Local.Replace('ú', 'u'), sinAcento, StringComparison.OrdinalIgnoreCase))
                        .Canonico;
                    return canonico is null ? null : JsonValue.Create(canonico);
                }
            case TipoCampo.ArrayTipoCancha:
                return ArrayDeCodigos(CanchaCatalogs.DecodificarTipo((int)(long)local!), SyncCatalogo.TiposCancha);

            case TipoCampo.ArraySuperficie:
                return ArrayDeCodigos(CanchaCatalogs.DecodificarSuperficie((int)(long)local!), SyncCatalogo.Superficies);

            case TipoCampo.Relacion:
                {
                    string? uuid = local is long id ? resolver.UuidPorId(campo.Relacion!, id) : null;
                    return uuid is null || uuid == SyncCatalogo.UuidPendiente ? null : JsonValue.Create(uuid);
                }
            case TipoCampo.FechaHora:
                return JsonValue.Create(FechaHoraCanonica((string)local!));

            default:
                throw new ArgumentOutOfRangeException(nameof(campo));
        }
    }

    /// <summary>Regla 3: hora de pared local sin zona ni segundos.</summary>
    private static string FechaHoraCanonica(string local)
    {
        string[] formatos = ["yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm", "yyyy-MM-dd", "dd/MM/yyyy HH:mm", "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy"];
        return DateTime.TryParseExact(local, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out var f)
            ? f.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture)
            : local;
    }

    private static List<int> CodigosDeArray(JsonNode? nodo, IReadOnlyList<(int Codigo, string Canonico)> tabla)
    {
        var codigos = new List<int>();
        if (nodo is JsonArray arr)
        {
            foreach (JsonNode? item in arr)
            {
                string? s = Texto(item);
                foreach (var (codigo, canonico) in tabla)
                {
                    if (canonico == s)
                    {
                        codigos.Add(codigo);
                    }
                }
            }
        }
        return codigos;
    }

    private static JsonArray ArrayDeCodigos(IReadOnlyList<int> codigos, IReadOnlyList<(int Codigo, string Canonico)> tabla)
        => new([.. tabla.Where(t => codigos.Contains(t.Codigo)).Select(t => (JsonNode?)JsonValue.Create(t.Canonico))]);

    private static bool? Booleano(JsonNode? nodo)
        => nodo is JsonValue v && v.GetValueKind() is JsonValueKind.True or JsonValueKind.False
            ? v.GetValueKind() == JsonValueKind.True
            : null;

    // Se lee el texto del número para no depender del tipo con el que se creó el JsonValue.
    private static bool TryEntero(JsonNode? nodo, out long valor)
    {
        valor = 0;
        return nodo is JsonValue v && v.GetValueKind() == JsonValueKind.Number
               && long.TryParse(v.ToJsonString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out valor);
    }

    private static bool TryReal(JsonNode? nodo, out double valor)
    {
        valor = 0;
        return nodo is JsonValue v && v.GetValueKind() == JsonValueKind.Number
               && double.TryParse(v.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out valor);
    }
}