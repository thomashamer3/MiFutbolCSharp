using Microsoft.Data.Sqlite;
using MiFutbolC.Data;
using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain.Sync;
using MiFutbolC.Infrastructure;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MiFutbolC.Services;

public sealed class SyncException(string mensaje) : Exception(mensaje);

public sealed record SyncEstado(string Url, bool ConSesion, int Pendientes, int Errores, int Conflictos, string UltimaSync);

public sealed class SyncConflictoItem
{
    public long Id { get; init; }
    public string Entidad { get; init; } = "";
    public string Local { get; init; } = "";
    public string Servidor { get; init; } = "";
    public string Uuid { get; init; } = "";
}

/// <summary>
/// Sync v2 con PocketBase (MiFutbolServidor/CONTRATO_SYNC.md, sección 5):
/// pull con cursor (updated, id) y después push, en el orden cancha →
/// camiseta → botín → partido. Aplicar lo remoto nunca encola nada.
/// </summary>
public sealed class SyncService
{
    private const int PorPagina = 200;

    private readonly Database _db;

    private readonly HttpClient _http;

    private readonly SemaphoreSlim _enCurso = new(1, 1);

    private Uri? _base;

    private string? _token;

    private string? _owner;

    private string? _correo;

    private string? _password;

    public SyncService(Database db, HttpClient? http = null)
    {
        _db = db;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    }

    public Task<SyncEstado> ObtenerEstadoAsync(CancellationToken ct = default)
        => EnTransaccionAsync(repo =>
        {
            var (pendientes, errores, conflictos) = repo.Contadores();
            return new SyncEstado(
                repo.GetConfig("url") ?? "",
                repo.GetConfig("token") is not null,
                pendientes,
                errores,
                conflictos,
                repo.GetConfig("ultima_sync") ?? "");
        }, ct);

    /// <summary>
    /// Inicia sesión si se pasa contraseña y sincroniza. Solo se guardan la URL,
    /// el token y el id del usuario; nunca la contraseña.
    /// </summary>
    public async Task<string> SincronizarAsync(
        string url, string? correo, string? password, IProgress<string>? progreso = null, CancellationToken ct = default)
    {
        if (!await _enCurso.WaitAsync(0, ct))
        {
            throw new SyncException("Ya hay una sincronización en curso.");
        }

        try
        {
            if (!Uri.TryCreate(url.Trim().TrimEnd('/') + "/", UriKind.Absolute, out Uri? baseUri)
                || baseUri.Scheme is not ("http" or "https"))
            {
                throw new SyncException("La URL del servidor no es válida.");
            }

            _base = baseUri;
            _correo = string.IsNullOrWhiteSpace(correo) ? null : correo.Trim();
            _password = string.IsNullOrEmpty(password) ? null : password;
            await EnTransaccionAsync(repo =>
            {
                repo.SetConfig("url", baseUri.ToString());
                _token = repo.GetConfig("token");
                _owner = repo.GetConfig("owner");
                return 0;
            }, ct);

            if (_correo is not null && _password is not null)
            {
                progreso?.Report("Iniciando sesión...");
                await IniciarSesionAsync(ct);
            }
            else if (_token is null || _owner is null)
            {
                throw new SyncException("Ingrese correo y contraseña para iniciar sesión.");
            }
            else
            {
                // Sección 6: PB no da 401 en los registros con un token vencido, solo en auth-refresh.
                progreso?.Report("Renovando sesión...");
                await RenovarSesionAsync(ct);
            }

            int bajados = 0;
            foreach (SyncEntidad e in SyncCatalogo.Todas)
            {
                progreso?.Report($"Bajando {e.Tabla}...");
                bajados += await BajarAsync(e, ct);
            }
            await EnTransaccionAsync(repo => { repo.ResolverRelacionesPendientes(); return 0; }, ct);

            int subidos = 0;
            foreach (SyncEntidad e in SyncCatalogo.Todas)
            {
                progreso?.Report($"Subiendo {e.Tabla}...");
                subidos += await SubirAsync(e, ct);
            }

            string ahora = DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            var estado = await EnTransaccionAsync(repo =>
            {
                repo.SetConfig("ultima_sync", ahora);
                return repo.Contadores();
            }, ct);
            return $"Recibidos {bajados}, enviados {subidos}, pendientes {estado.Pendientes}, " +
                   $"con error {estado.Errores}, conflictos {estado.Conflictos}.";
        }
        catch (HttpRequestException ex)
        {
            throw new SyncException($"No se pudo conectar con el servidor: {ex.Message}");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new SyncException("El servidor no respondió a tiempo.");
        }
        finally
        {
            _password = null;
            _enCurso.Release();
        }
    }

    public Task CerrarSesionAsync(CancellationToken ct = default)
        => EnTransaccionAsync(repo =>
        {
            repo.SetConfig("token", null);
            repo.SetConfig("owner", null);
            _token = _owner = null;
            return 0;
        }, ct);

    // ---------- Pull ----------

    private async Task<int> BajarAsync(SyncEntidad e, CancellationToken ct)
    {
        int total = 0;
        while (true)
        {
            var (x, y) = await EnTransaccionAsync(
                repo => (repo.GetConfig($"cursor:{e.Coleccion}:updated") ?? "", repo.GetConfig($"cursor:{e.Coleccion}:id") ?? ""), ct);
            string ruta = $"api/collections/{e.Coleccion}/records?sort=updated,id&perPage={PorPagina}&skipTotal=1";
            if (x != "")
            {
                ruta += "&filter=" + Uri.EscapeDataString($"(updated > \"{Escapar(x)}\" || (updated = \"{Escapar(x)}\" && id > \"{Escapar(y)}\"))");
            }

            var (estado, json, texto) = await EnviarAsync(HttpMethod.Get, ruta, null, ct);
            if (estado != HttpStatusCode.OK || json?["items"] is not JsonArray items)
            {
                throw new SyncException($"No se pudo bajar {e.Coleccion}: {(int)estado} {Recortar(texto)}");
            }

            if (items.Count == 0)
            {
                return total;
            }

            await EnTransaccionAsync(repo =>
            {
                foreach (JsonObject r in items.OfType<JsonObject>())
                {
                    AplicarConSavepoint(repo, e, r);
                }
                var ultimo = items[^1]!;
                repo.SetConfig($"cursor:{e.Coleccion}:updated", SyncCodec.Texto(ultimo["updated"]) ?? "");
                repo.SetConfig($"cursor:{e.Coleccion}:id", SyncCodec.Texto(ultimo["id"]) ?? "");
                return 0;
            }, ct);
            total += items.Count;

            if (items.Count < PorPagina)
            {
                return total;
            }
        }
    }

    /// <summary>Aplica un registro PB (cuerpo tal cual lo devuelve el servidor). Expuesto para pruebas.</summary>
    public Task AplicarRemotoAsync(SyncEntidad e, JsonObject registro, CancellationToken ct = default)
        => EnTransaccionAsync(repo => { AplicarConSavepoint(repo, e, registro); return 0; }, ct);

    private static void AplicarConSavepoint(SyncRepository repo, SyncEntidad e, JsonObject r)
    {
        repo.Transaccion.Save("registro");
        try
        {
            AplicarRemoto(repo, e, r, forzar: false);
            repo.Transaccion.Release("registro");
        }
        catch (SqliteException ex)
        {
            // Un registro que viola un CHECK local no frena la página: se registra y el cursor avanza.
            repo.Transaccion.Rollback("registro");
            Log.Error(ex, $"sync: no se pudo aplicar {e.Coleccion} {SyncCodec.Texto(r["uuid"])}");
        }
    }

    private static void AplicarRemoto(SyncRepository repo, SyncEntidad e, JsonObject r, bool forzar)
    {
        string? uuid = SyncCodec.Texto(r["uuid"]);
        string? uac = SyncCodec.Texto(r["updated_at_client"]);
        string? remotoId = SyncCodec.Texto(r["id"]);
        if (uuid is null || uac is null)
        {
            Log.Info($"sync: registro de {e.Coleccion} sin uuid o updated_at_client; se ignora.");
            return;
        }

        bool borrado = r["deleted"]?.GetValueKind() == JsonValueKind.True;
        JsonObject payload = r["payload"] as JsonObject ?? new JsonObject();
        Dictionary<string, object?>? fila = null;
        if (!borrado)
        {
            fila = SyncCodec.Parsear(e, payload, repo, out string? error);
            if (error is not null)
            {
                Log.Info($"sync: {error} (uuid {uuid}); no se aplica.");
                return;
            }
        }

        string payloadJson = borrado ? "{}" : payload.ToJsonString(SyncCodec.Json);
        bool pendiente = repo.HayPendiente(e, uuid);
        SyncLocal? local = repo.LeerLocal(e, uuid);
        if (local is { EsLapida: true } && !pendiente && !forzar)
        {
            repo.QuitarLapida(e, uuid);
            local = null;
        }

        if (local is null)
        {
            if (!borrado)
            {
                repo.Insertar(e, uuid, fila!, uac, payloadJson, remotoId);
            }
            return;
        }

        if (!forzar && pendiente)
        {
            repo.SetRemotoId(e, uuid, remotoId);
            if (uac != local.SyncBase)
            {
                repo.RegistrarConflicto(e, uuid, CuerpoLocal(repo, e, uuid)!.ToJsonString(SyncCodec.Json), r.ToJsonString(SyncCodec.Json));
            }
            return;
        }

        int comparacion = forzar ? 1 : string.CompareOrdinal(uac, local.ActualizadoEn);
        if (comparacion > 0)
        {
            if (local.EsLapida)
            {
                repo.QuitarLapida(e, uuid);
                if (!borrado)
                {
                    repo.Insertar(e, uuid, fila!, uac, payloadJson, remotoId);
                }
            }
            else if (borrado)
            {
                repo.BorrarODesactivar(e, local.Id, uac, remotoId);
            }
            else
            {
                repo.Actualizar(e, local.Id, fila!, uac, payloadJson, remotoId);
            }
        }
        else if (comparacion == 0)
        {
            repo.MarcarBase(e, uuid, uac, remotoId);
        }
        else
        {
            repo.SetRemotoId(e, uuid, remotoId);
        }
    }

    // ---------- Push ----------

    /// <summary>Cuerpo PB de la fila o lápida local, sin owner (regla 5 y sección 4). Expuesto para pruebas.</summary>
    public Task<JsonObject?> CuerpoLocalAsync(SyncEntidad e, string uuid, CancellationToken ct = default)
        => EnTransaccionAsync(repo => CuerpoLocal(repo, e, uuid), ct);

    private static JsonObject? CuerpoLocal(SyncRepository repo, SyncEntidad e, string uuid)
    {
        SyncLocal? local = repo.LeerLocal(e, uuid);
        if (local is null)
        {
            return null;
        }

        JsonObject payload = local.EsLapida
            ? new JsonObject()
            : SyncCodec.Serializar(e, local.Columnas, SyncCodec.ParsearObjeto(local.SyncPayload), repo);
        return new JsonObject
        {
            ["uuid"] = uuid,
            ["deleted"] = local.EsLapida,
            ["updated_at_client"] = local.ActualizadoEn,
            ["schema_version"] = 2,
            ["payload"] = payload
        };
    }

    private async Task<int> SubirAsync(SyncEntidad e, CancellationToken ct)
    {
        var pendientes = await EnTransaccionAsync(repo => repo.Pendientes(e), ct);
        int subidos = 0;
        foreach (string uuid in pendientes)
        {
            if (await SubirUnoAsync(e, uuid, reintentarUnicidad: true, ct))
            {
                subidos++;
            }
        }
        return subidos;
    }

    private async Task<bool> SubirUnoAsync(SyncEntidad e, string uuid, bool reintentarUnicidad, CancellationToken ct)
    {
        var (cuerpo, local, remotoId) = await EnTransaccionAsync(
            repo => (CuerpoLocal(repo, e, uuid), repo.LeerLocal(e, uuid), repo.RemotoId(e, uuid)), ct);
        if (cuerpo is null || local is null)
        {
            await EnTransaccionAsync(repo => { repo.QuitarPendiente(e, uuid); return 0; }, ct);
            return false;
        }

        JsonObject? remoto = await ObtenerRemotoAsync(e, uuid, remotoId, ct);
        string uac = local.ActualizadoEn;
        if (remoto is not null)
        {
            string? remotoUac = SyncCodec.Texto(remoto["updated_at_client"]);
            if (remotoUac == uac)
            {
                await EnTransaccionAsync(repo =>
                {
                    repo.MarcarSubido(e, uuid, uac, (remoto["payload"] as JsonObject)?.ToJsonString(SyncCodec.Json), SyncCodec.Texto(remoto["id"]));
                    return 0;
                }, ct);
                return false;
            }

            if (remotoUac != local.SyncBase)
            {
                await EnTransaccionAsync(repo =>
                {
                    repo.RegistrarConflicto(e, uuid, cuerpo.ToJsonString(SyncCodec.Json), remoto.ToJsonString(SyncCodec.Json));
                    return 0;
                }, ct);
                return false;
            }
        }

        var (estado, json, texto) = remoto is not null
            ? await EnviarAsync(HttpMethod.Patch, $"api/collections/{e.Coleccion}/records/{SyncCodec.Texto(remoto["id"])}", cuerpo, ct)
            : (HttpStatusCode.NotFound, null, "");
        if (estado == HttpStatusCode.NotFound)
        {
            var conOwner = (JsonObject)cuerpo.DeepClone();
            conOwner["owner"] = _owner;
            (estado, json, texto) = await EnviarAsync(HttpMethod.Post, $"api/collections/{e.Coleccion}/records", conOwner, ct);
            if (estado == HttpStatusCode.BadRequest && texto.Contains("validation_not_unique") && reintentarUnicidad)
            {
                await EnTransaccionAsync(repo => { repo.OlvidarRemotoId(e, uuid); return 0; }, ct);
                return await SubirUnoAsync(e, uuid, reintentarUnicidad: false, ct);
            }
        }

        if ((int)estado is >= 200 and < 300)
        {
            await EnTransaccionAsync(repo =>
            {
                repo.MarcarSubido(e, uuid, uac, (cuerpo["payload"] as JsonObject)!.ToJsonString(SyncCodec.Json), SyncCodec.Texto(json?["id"]));
                return 0;
            }, ct);
            return true;
        }

        // 400 de validación, 403 u otro 4xx: queda en error, sin reintentos en bucle.
        string mensaje = $"{(int)estado} {Recortar(texto)}";
        Log.Info($"sync: {e.Coleccion} {uuid} quedó con error: {mensaje}");
        await EnTransaccionAsync(repo => { repo.MarcarError(e, uuid, mensaje); return 0; }, ct);
        return false;
    }

    private async Task<JsonObject?> ObtenerRemotoAsync(SyncEntidad e, string uuid, string? remotoId, CancellationToken ct)
    {
        if (remotoId is not null)
        {
            var (estado, json, _) = await EnviarAsync(HttpMethod.Get, $"api/collections/{e.Coleccion}/records/{remotoId}", null, ct);
            if (estado == HttpStatusCode.OK && json is JsonObject registro)
            {
                return registro;
            }
            await EnTransaccionAsync(repo => { repo.OlvidarRemotoId(e, uuid); return 0; }, ct);
        }

        string filtro = Uri.EscapeDataString($"(uuid = \"{Escapar(uuid)}\")");
        var (est, lista, texto) = await EnviarAsync(
            HttpMethod.Get, $"api/collections/{e.Coleccion}/records?perPage=1&skipTotal=1&filter={filtro}", null, ct);
        if (est != HttpStatusCode.OK)
        {
            throw new SyncException($"No se pudo consultar {e.Coleccion}: {(int)est} {Recortar(texto)}");
        }
        return (lista?["items"] as JsonArray)?.FirstOrDefault() as JsonObject;
    }

    // ---------- Conflictos ----------

    public Task<List<SyncConflictoItem>> ListarConflictosAsync(CancellationToken ct = default)
        => EnTransaccionAsync(repo => repo.Conflictos().Select(c => new SyncConflictoItem
        {
            Id = c.Id,
            Entidad = c.Entidad,
            Uuid = c.Uuid,
            Local = Resumen(c.LocalJson),
            Servidor = Resumen(c.RemotoJson)
        }).ToList(), ct);

    /// <summary>Resolución manual (sección 5): gana lo local o gana lo del servidor.</summary>
    public Task ResolverConflictoAsync(long id, bool ganaLocal, CancellationToken ct = default)
        => EnTransaccionAsync(repo =>
        {
            var conflicto = repo.Conflictos().FirstOrDefault(c => c.Id == id);
            if (conflicto is null)
            {
                return 0;
            }

            SyncEntidad e = SyncCatalogo.Por(conflicto.Entidad);
            JsonObject remoto = SyncCodec.ParsearObjeto(conflicto.RemotoJson) ?? new JsonObject();
            if (ganaLocal)
            {
                repo.ConservarLocal(e, conflicto.Uuid, SyncCodec.Texto(remoto["updated_at_client"]) ?? "");
            }
            else
            {
                AplicarRemoto(repo, e, remoto, forzar: true);
                repo.QuitarPendiente(e, conflicto.Uuid);
                repo.QuitarLapida(e, conflicto.Uuid);
            }
            repo.BorrarConflicto(id);
            return 0;
        }, ct);

    private static string Resumen(string json)
    {
        JsonObject? r = SyncCodec.ParsearObjeto(json);
        if (r is null)
        {
            return "";
        }

        string? nombre = SyncCodec.Texto(r["payload"]?["nombre"]) ?? SyncCodec.Texto(r["payload"]?["fecha_hora"]);
        string estado = r["deleted"]?.GetValueKind() == JsonValueKind.True ? "borrado" : nombre ?? "";
        return $"{estado} · {SyncCodec.Texto(r["updated_at_client"])}";
    }

    // ---------- HTTP y sesión ----------

    private async Task IniciarSesionAsync(CancellationToken ct)
    {
        var cuerpo = new JsonObject { ["identity"] = _correo, ["password"] = _password };
        var (estado, json, texto) = await EnviarAsync(
            HttpMethod.Post, "api/collections/users/auth-with-password", cuerpo, ct, autenticar: false);
        if (estado != HttpStatusCode.OK)
        {
            throw new SyncException(estado == HttpStatusCode.BadRequest
                ? "Correo o contraseña incorrectos."
                : $"No se pudo iniciar sesión: {(int)estado} {Recortar(texto)}");
        }
        await GuardarSesionAsync(json, ct);
    }

    private async Task RenovarSesionAsync(CancellationToken ct)
    {
        var (estado, json, _) = await EnviarAsync(
            HttpMethod.Post, "api/collections/users/auth-refresh", null, ct, autenticar: true, reintentar401: false);
        if (estado == HttpStatusCode.OK)
        {
            await GuardarSesionAsync(json, ct);
            return;
        }
        if (estado is not (HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden))
        {
            throw new SyncException($"No se pudo renovar la sesión: {(int)estado}.");
        }

        if (_correo is not null && _password is not null)
        {
            await IniciarSesionAsync(ct);
            return;
        }

        await CerrarSesionAsync(ct);
        throw new SyncException("Sesión vencida. Ingrese correo y contraseña de nuevo.");
    }

    private async Task GuardarSesionAsync(JsonNode? json, CancellationToken ct)
    {
        string? token = SyncCodec.Texto(json?["token"]);
        string? owner = SyncCodec.Texto(json?["record"]?["id"]);
        if (token is null || owner is null)
        {
            throw new SyncException("Respuesta de inicio de sesión inesperada.");
        }

        _token = token;
        _owner = owner;
        await EnTransaccionAsync(repo =>
        {
            repo.SetConfig("token", token);
            repo.SetConfig("owner", owner);
            return 0;
        }, ct);
    }

    /// <summary>Sección 6: 401 renueva la sesión y reintenta una vez; 5xx corta el sync.</summary>
    private async Task<(HttpStatusCode Estado, JsonNode? Json, string Texto)> EnviarAsync(
        HttpMethod metodo, string ruta, JsonObject? cuerpo, CancellationToken ct,
        bool autenticar = true, bool reintentar401 = true)
    {
        while (true)
        {
            using var req = new HttpRequestMessage(metodo, new Uri(_base!, ruta));
            if (autenticar && _token is not null)
            {
                req.Headers.TryAddWithoutValidation("Authorization", _token);
            }
            if (cuerpo is not null)
            {
                req.Content = new StringContent(cuerpo.ToJsonString(SyncCodec.Json), Encoding.UTF8, "application/json");
            }

            using HttpResponseMessage resp = await _http.SendAsync(req, ct);
            string texto = await resp.Content.ReadAsStringAsync(ct);
            if (resp.StatusCode == HttpStatusCode.Unauthorized && autenticar)
            {
                if (!reintentar401)
                {
                    return (resp.StatusCode, null, texto);
                }
                await RenovarSesionAsync(ct);
                reintentar401 = false;
                continue;
            }

            if ((int)resp.StatusCode >= 500)
            {
                throw new SyncException($"El servidor respondió {(int)resp.StatusCode}. Se reintentará en la próxima sincronización.");
            }

            JsonNode? json = null;
            try
            {
                json = string.IsNullOrWhiteSpace(texto) ? null : JsonNode.Parse(texto);
            }
            catch (JsonException)
            {
                // Respuesta no JSON: se informa con el texto crudo.
            }
            return (resp.StatusCode, json, texto);
        }
    }

    private async Task<T> EnTransaccionAsync<T>(Func<SyncRepository, T> trabajo, CancellationToken ct)
    {
        await using SqliteConnection cn = await _db.OpenAsync(ct);
        using var tx = cn.BeginTransaction();
        var repo = new SyncRepository(cn, tx);
        repo.SetAplicando(true);
        T resultado = trabajo(repo);
        repo.SetAplicando(false);
        tx.Commit();
        return resultado;
    }

    private static string Escapar(string valor) => valor.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static string Recortar(string texto) => texto.Length > 300 ? texto[..300] : texto;
}