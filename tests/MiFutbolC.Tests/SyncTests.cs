using Microsoft.Data.Sqlite;
using MiFutbolC.Data;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Sync;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace MiFutbolC.Tests;

public sealed class SyncTests : DatabaseTestBase
{
    private static readonly Regex Iso = new(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}Z$");

    private static readonly Regex UuidV4 = new("^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$");

    private SyncService Sync => Services.Sync;

    private static JsonObject Fixture(string nombre)
        => (JsonObject)JsonNode.Parse(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", "SyncV2", nombre + ".json"), Encoding.UTF8))!;

    private static string Uuid(JsonObject f) => f["uuid"]!.GetValue<string>();

    /// <summary>JSON con las claves ordenadas: compara la estructura sin importar el orden.</summary>
    private static string Canonico(JsonNode? n) => n switch
    {
        null => "null",
        JsonObject o => "{" + string.Join(",", o.OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => JsonSerializer.Serialize(p.Key) + ":" + Canonico(p.Value))) + "}",
        JsonArray a => "[" + string.Join(",", a.Select(Canonico)) + "]",
        _ => JsonNode.Parse(n.ToJsonString())!.ToJsonString()
    };

    private async Task CargarCatalogosAsync()
    {
        await Sync.AplicarRemotoAsync(SyncCatalogo.Cancha, Fixture("cancha"));
        await Sync.AplicarRemotoAsync(SyncCatalogo.Camiseta, Fixture("camiseta"));
        await Sync.AplicarRemotoAsync(SyncCatalogo.Botin, Fixture("botin"));
    }

    private async Task<object?> ScalarAsync(string sql, params (string, object)[] parametros)
    {
        await using var cn = await Database.OpenAsync();
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (n, v) in parametros)
        {
            cmd.Parameters.AddWithValue(n, v);
        }
        return await cmd.ExecuteScalarAsync();
    }

    private async Task ExecAsync(string sql, params (string, object)[] parametros) => await ScalarAsync(sql, parametros);

    private async Task<long> ContarAsync(string sql, params (string, object)[] parametros)
        => Convert.ToInt64(await ScalarAsync(sql, parametros));

    [Theory]
    [InlineData("cancha", "cancha")]
    [InlineData("camiseta", "camiseta")]
    [InlineData("botin", "botin")]
    [InlineData("partido", "partido")]
    [InlineData("partido", "partido_min")]
    [InlineData("partido", "partido_claves_extra")]
    public async Task Fixture_ParsearYSerializarDevuelveElMismoRegistro(string entidad, string archivo)
    {
        await CargarCatalogosAsync();
        JsonObject f = Fixture(archivo);
        SyncEntidad e = SyncCatalogo.Por(entidad);
        await Sync.AplicarRemotoAsync(e, f);

        JsonObject? cuerpo = await Sync.CuerpoLocalAsync(e, Uuid(f));

        Assert.Equal(Canonico(f), Canonico(cuerpo));
    }

    [Fact]
    public async Task Fixture_Partido_LlenaColumnasLocalesConTraduccion()
    {
        await CargarCatalogosAsync();
        await Sync.AplicarRemotoAsync(SyncCatalogo.Partido, Fixture("partido"));

        long id = (long)(await ScalarAsync("SELECT id FROM partido WHERE uuid = $u;", ("$u", Uuid(Fixture("partido")))))!;
        Partido p = (await Services.Partidos.ObtenerAsync(id))!;
        Assert.Equal(new DateTime(2026, 11, 22, 21, 30, 0), p.FechaHora);
        Assert.Equal(Domain.Enums.Clima.LluviaModerada, p.Clima);
        Assert.Equal(Domain.Enums.Tarjeta.Amarilla, p.Tarjeta);
        Assert.Equal(Domain.Enums.TipoPartido.Torneo, p.TipoPartido);
        Assert.Equal(Domain.Enums.AtajasteTodo.No, p.AtajasteTodo);
        Assert.Equal(650000, p.Precio);
        Assert.Equal("Fútbol 7", p.FormatoPartido);
        Assert.Equal("Complejo La Bombonera del Sur", (await Services.Canchas.ObtenerAsync(p.CanchaId))!.Nombre);
        Assert.NotNull(p.BotinId);
        Assert.Equal("2026-11", await ScalarAsync("SELECT mes_anio FROM partido WHERE id = $id;", ("$id", p.Id)));
        Assert.Equal(1003L, await ScalarAsync("SELECT tipo_cancha_codigo FROM cancha WHERE id = $id;", ("$id", p.CanchaId)));
    }

    [Fact]
    public async Task ClavesExtra_SeConservanAlModificarOtraClave()
    {
        await CargarCatalogosAsync();
        JsonObject f = Fixture("partido_claves_extra");
        await Sync.AplicarRemotoAsync(SyncCatalogo.Partido, f);

        await ExecAsync("UPDATE partido SET goles = 5 WHERE uuid = $u;", ("$u", Uuid(f)));
        JsonObject payload = (JsonObject)(await Sync.CuerpoLocalAsync(SyncCatalogo.Partido, Uuid(f)))!["payload"]!;

        Assert.Equal(5, payload["goles"]!.GetValue<long>());
        Assert.Equal("granizo", payload["clima"]!.GetValue<string>());
        Assert.Equal("{\"a\":1}", payload["x_futuro"]!.ToJsonString());
        Assert.Null(payload["camiseta_uuid"]);
        Assert.False(payload.ContainsKey("tarjeta"));
    }

    [Fact]
    public async Task FilaLocalNueva_SerializaTodasLasClavesConocidas()
    {
        long cancha = await CrearCanchaAsync();
        long camiseta = await CrearCamisetaAsync();
        long id = await CrearPartidoAsync(cancha, camiseta);
        string uuid = (string)(await ScalarAsync("SELECT uuid FROM partido WHERE id = $id;", ("$id", id)))!;

        JsonObject cuerpo = (await Sync.CuerpoLocalAsync(SyncCatalogo.Partido, uuid))!;
        var payload = (JsonObject)cuerpo["payload"]!;

        Assert.Equal(SyncCatalogo.Partido.Campos.Select(c => c.Clave).OrderBy(c => c), payload.Select(p => p.Key).OrderBy(c => c));
        Assert.Equal("2026-10-24T21:30", payload["fecha_hora"]!.GetValue<string>());
        Assert.Equal("futbol_5", payload["formato_partido"]!.GetValue<string>());
        Assert.Equal("ninguna", payload["tarjeta"]!.GetValue<string>());
        Assert.Null(payload["botin_uuid"]);
        Assert.Null(payload["atajaste_todo_el_partido"]);
        Assert.Matches(Iso, cuerpo["updated_at_client"]!.GetValue<string>());
        Assert.Matches(UuidV4, uuid);
    }

    [Fact]
    public async Task AplicarRemoto_NoEncolaNada()
    {
        await CargarCatalogosAsync();
        await Sync.AplicarRemotoAsync(SyncCatalogo.Partido, Fixture("partido"));
        await Sync.AplicarRemotoAsync(SyncCatalogo.Partido, Fixture("partido_min"));
        await Sync.AplicarRemotoAsync(SyncCatalogo.Partido, Fixture("partido_claves_extra"));
        await Sync.AplicarRemotoAsync(SyncCatalogo.Partido, Fixture("partido_lapida"));

        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM sync_dirty;"));
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM sync_tombstones;"));
        Assert.Equal(0, (await Sync.ObtenerEstadoAsync()).Pendientes);
    }

    [Fact]
    public async Task CambiosDelUsuario_EncolanYMarcanActualizadoEn()
    {
        long id = await CrearCamisetaAsync("Mía");
        string uuid = (string)(await ScalarAsync("SELECT uuid FROM camiseta WHERE id = $id;", ("$id", id)))!;
        Assert.Matches(UuidV4, uuid);
        Assert.Equal(1, await ContarAsync("SELECT COUNT(*) FROM sync_dirty WHERE uuid = $u AND operacion = 'upsert';", ("$u", uuid)));

        await ExecAsync("DELETE FROM sync_dirty;");
        await ExecAsync("UPDATE camiseta SET actualizado_en = '2000-01-01T00:00:00.000Z', imagen_ruta = 'x.png' WHERE id = $id;", ("$id", id));
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM sync_dirty;"));

        await Services.Camisetas.CambiarActivaAsync(id, false);
        string actualizado = (string)(await ScalarAsync("SELECT actualizado_en FROM camiseta WHERE id = $id;", ("$id", id)))!;
        Assert.Matches(Iso, actualizado);
        Assert.True(string.CompareOrdinal(actualizado, "2000-01-01T00:00:00.000Z") > 0);
        Assert.Equal(1, await ContarAsync("SELECT COUNT(*) FROM sync_dirty;"));

        await Services.Camisetas.EliminarAsync(id);
        JsonObject lapida = (await Sync.CuerpoLocalAsync(SyncCatalogo.Camiseta, uuid))!;
        Assert.True(lapida["deleted"]!.GetValue<bool>());
        Assert.Equal("{}", lapida["payload"]!.ToJsonString());
        Assert.Equal(1, await ContarAsync("SELECT COUNT(*) FROM sync_dirty WHERE operacion = 'delete';"));
    }

    [Fact]
    public async Task Lapida_BorraElPartidoYDesactivaLaCanchaUsada()
    {
        await CargarCatalogosAsync();
        JsonObject partido = Fixture("partido");
        await Sync.AplicarRemotoAsync(SyncCatalogo.Partido, partido);

        await Sync.AplicarRemotoAsync(SyncCatalogo.Partido, Fixture("partido_lapida"));
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM partido WHERE uuid = $u;", ("$u", Uuid(partido))));

        // Con otro partido que la usa, la lápida de la cancha no puede borrarla: se desactiva.
        await Sync.AplicarRemotoAsync(SyncCatalogo.Partido, Fixture("partido_min"));
        await ExecAsync("UPDATE partido SET cancha_id = (SELECT id FROM cancha WHERE uuid = $c);", ("$c", Uuid(Fixture("cancha"))));
        await ExecAsync("UPDATE cancha SET activa = 1;");
        await ExecAsync("DELETE FROM sync_dirty;");
        JsonObject lapidaCancha = Fixture("partido_lapida");
        lapidaCancha["uuid"] = Uuid(Fixture("cancha"));
        lapidaCancha["updated_at_client"] = "2099-01-01T00:00:00.000Z";
        await Sync.AplicarRemotoAsync(SyncCatalogo.Cancha, lapidaCancha);

        Assert.Equal(0L, await ScalarAsync("SELECT activa FROM cancha WHERE uuid = $u;", ("$u", Uuid(Fixture("cancha")))));
        Assert.Equal("{}", await ScalarAsync("SELECT sync_payload FROM cancha WHERE uuid = $u;", ("$u", Uuid(Fixture("cancha")))));

        // Sin partidos que la usen, la lápida borra el botín.
        JsonObject lapidaBotin = Fixture("partido_lapida");
        lapidaBotin["uuid"] = Uuid(Fixture("botin"));
        lapidaBotin["updated_at_client"] = "2099-01-01T00:00:00.000Z";
        await Sync.AplicarRemotoAsync(SyncCatalogo.Botin, lapidaBotin);
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM botin WHERE uuid = $u;", ("$u", Uuid(Fixture("botin")))));
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM sync_dirty;"));
    }

    [Fact]
    public async Task Lww_GanaElRemotoMasNuevoYSeIgnoranElViejoYElEco()
    {
        JsonObject f = Fixture("camiseta");
        await Sync.AplicarRemotoAsync(SyncCatalogo.Camiseta, f);
        string uuid = Uuid(f);

        JsonObject Version(string uac, string nombre)
        {
            var v = (JsonObject)f.DeepClone();
            v["updated_at_client"] = uac;
            v["payload"]!["nombre"] = nombre;
            return v;
        }

        async Task<string> NombreAsync() => (string)(await ScalarAsync("SELECT nombre FROM camiseta WHERE uuid = $u;", ("$u", uuid)))!;

        await Sync.AplicarRemotoAsync(SyncCatalogo.Camiseta, Version("2026-11-22T00:00:00.000Z", "Nueva"));
        Assert.Equal("Nueva", await NombreAsync());
        Assert.Equal("2026-11-22T00:00:00.000Z", await ScalarAsync("SELECT sync_base FROM camiseta WHERE uuid = $u;", ("$u", uuid)));

        await Sync.AplicarRemotoAsync(SyncCatalogo.Camiseta, Version("2026-11-21T23:59:59.999Z", "Vieja"));
        Assert.Equal("Nueva", await NombreAsync());

        await Sync.AplicarRemotoAsync(SyncCatalogo.Camiseta, Version("2026-11-22T00:00:00.000Z", "Eco distinto"));
        Assert.Equal("Nueva", await NombreAsync());
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM sync_conflicto;"));
    }

    [Fact]
    public async Task PendienteLocalYRemotoDistintoDeLaBase_RegistraConflicto()
    {
        JsonObject f = Fixture("camiseta");
        await Sync.AplicarRemotoAsync(SyncCatalogo.Camiseta, f);
        string uuid = Uuid(f);
        await ExecAsync("UPDATE camiseta SET marca = 'Local' WHERE uuid = $u;", ("$u", uuid));
        Assert.Equal(1, await ContarAsync("SELECT COUNT(*) FROM sync_dirty;"));

        // Mismo updated_at_client que sync_base: el servidor no cambió, no hay conflicto.
        await Sync.AplicarRemotoAsync(SyncCatalogo.Camiseta, f);
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM sync_conflicto;"));

        var remoto = (JsonObject)f.DeepClone();
        remoto["updated_at_client"] = "2026-11-21T09:10:00.002Z";
        remoto["payload"]!["marca"] = "Remota";
        await Sync.AplicarRemotoAsync(SyncCatalogo.Camiseta, remoto);

        Assert.Equal("Local", await ScalarAsync("SELECT marca FROM camiseta WHERE uuid = $u;", ("$u", uuid)));
        var conflictos = await Sync.ListarConflictosAsync();
        Assert.Single(conflictos);
        Assert.Equal("camiseta", conflictos[0].Entidad);

        await Sync.ResolverConflictoAsync(conflictos[0].Id, ganaLocal: false);
        Assert.Equal("Remota", await ScalarAsync("SELECT marca FROM camiseta WHERE uuid = $u;", ("$u", uuid)));
        Assert.Equal("2026-11-21T09:10:00.002Z", await ScalarAsync("SELECT sync_base FROM camiseta WHERE uuid = $u;", ("$u", uuid)));
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM sync_dirty;"));
        Assert.Empty(await Sync.ListarConflictosAsync());
    }

    [Fact]
    public async Task ConflictoGanaLocal_MantieneElPendienteConLaBaseDelServidor()
    {
        JsonObject f = Fixture("botin");
        await Sync.AplicarRemotoAsync(SyncCatalogo.Botin, f);
        await ExecAsync("UPDATE botin SET talla = '43' WHERE uuid = $u;", ("$u", Uuid(f)));
        var remoto = (JsonObject)f.DeepClone();
        remoto["updated_at_client"] = "2026-11-22T00:00:00.000Z";
        await Sync.AplicarRemotoAsync(SyncCatalogo.Botin, remoto);

        await Sync.ResolverConflictoAsync((await Sync.ListarConflictosAsync()).Single().Id, ganaLocal: true);

        Assert.Equal("43", await ScalarAsync("SELECT talla FROM botin WHERE uuid = $u;", ("$u", Uuid(f))));
        Assert.Equal("2026-11-22T00:00:00.000Z", await ScalarAsync("SELECT sync_base FROM botin WHERE uuid = $u;", ("$u", Uuid(f))));
        Assert.Equal(1, await ContarAsync("SELECT COUNT(*) FROM sync_dirty;"));
    }

    [Fact]
    public async Task RelacionPendiente_SeResuelveCuandoLlegaLaEntidad()
    {
        JsonObject partido = Fixture("partido");
        await Sync.AplicarRemotoAsync(SyncCatalogo.Partido, partido);
        Assert.Equal("Sin cancha", await ScalarAsync(
            "SELECT c.nombre FROM partido p JOIN cancha c ON c.id = p.cancha_id WHERE p.uuid = $u;", ("$u", Uuid(partido))));

        // Al reserializar, el uuid pedido sigue viajando aunque la cancha no exista todavía.
        JsonObject cuerpo = (await Sync.CuerpoLocalAsync(SyncCatalogo.Partido, Uuid(partido)))!;
        Assert.Equal(Canonico(partido), Canonico(cuerpo));

        await CargarCatalogosAsync();
        await using (var cn = await Database.OpenAsync())
        using (var tx = cn.BeginTransaction())
        {
            new Data.Repositories.SyncRepository(cn, tx).ResolverRelacionesPendientes();
            tx.Commit();
        }

        Assert.Equal("Complejo La Bombonera del Sur", await ScalarAsync(
            "SELECT c.nombre FROM partido p JOIN cancha c ON c.id = p.cancha_id WHERE p.uuid = $u;", ("$u", Uuid(partido))));
    }

    [Fact]
    public async Task Sincronizar_ContraPocketBaseFalso_BajaSubeYDetectaEco()
    {
        var pb = new PocketBaseFalso();
        JsonObject canchaRemota = Fixture("cancha");
        canchaRemota["id"] = "cancharemota001";
        canchaRemota["owner"] = "owner1";
        canchaRemota["updated"] = "2026-11-25 00:00:00.000Z";
        pb.Coleccion("canchas_sync").Add(canchaRemota);
        long camisetaId = await CrearCamisetaAsync("Local");
        string uuidCamiseta = (string)(await ScalarAsync("SELECT uuid FROM camiseta WHERE id = $id;", ("$id", camisetaId)))!;
        var sync = new SyncService(Database, new HttpClient(pb));

        await sync.SincronizarAsync("http://pb.test", "yo@test", "clave");

        Assert.Equal(1, await ContarAsync("SELECT COUNT(*) FROM cancha WHERE uuid = $u;", ("$u", Uuid(canchaRemota))));
        JsonObject subida = pb.Coleccion("camisetas_sync").Single();
        Assert.Equal(uuidCamiseta, subida["uuid"]!.GetValue<string>());
        Assert.Equal("owner1", subida["owner"]!.GetValue<string>());
        Assert.Equal(2, subida["schema_version"]!.GetValue<int>());
        Assert.Equal("Local", subida["payload"]!["nombre"]!.GetValue<string>());
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM sync_dirty;"));
        Assert.Equal("2026-11-25 00:00:00.000Z", await ScalarAsync("SELECT valor FROM sync_config WHERE clave = 'cursor:canchas_sync:updated';"));

        // Segunda corrida con el token guardado: baja el eco de la camiseta y no lo aplica ni lo reenvía.
        await sync.SincronizarAsync("http://pb.test", null, null);
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM sync_dirty;"));
        Assert.Equal(0, await ContarAsync("SELECT COUNT(*) FROM sync_conflicto;"));

        // Un cambio local se sube como PATCH sobre el mismo registro.
        await Services.Camisetas.CambiarActivaAsync(camisetaId, false);
        await sync.SincronizarAsync("http://pb.test", null, null);
        subida = pb.Coleccion("camisetas_sync").Single();
        Assert.False(subida["payload"]!["activa"]!.GetValue<bool>());
        Assert.Contains(pb.Pedidos, p => p.StartsWith("PATCH /api/collections/camisetas_sync/records/"));
        Assert.Null(await ScalarAsync("SELECT valor FROM sync_config WHERE valor = 'clave';"));
    }

    [Fact]
    public async Task Sincronizar_EmpiezaConAuthRefreshYGuardaElTokenNuevo()
    {
        var pb = new PocketBaseFalso();
        var sync = new SyncService(Database, new HttpClient(pb));
        await sync.SincronizarAsync("http://pb.test", "yo@test", "clave");
        pb.Pedidos.Clear();
        pb.Token = "token-2";

        await sync.SincronizarAsync("http://pb.test", null, null);

        Assert.Equal("POST /api/collections/users/auth-refresh", pb.Pedidos[0]);
        Assert.Contains(pb.Pedidos, p => p.StartsWith("GET /api/collections/partidos_sync/records"));
        Assert.Equal("token-2", await ScalarAsync("SELECT valor FROM sync_config WHERE clave = 'token';"));
    }

    [Fact]
    public async Task Sincronizar_UltimaSyncSeGuardaEnIsoAunqueLaCulturaUseOtroCalendario()
    {
        var sync = new SyncService(Database, new HttpClient(new PocketBaseFalso()));
        using (CulturaPersistenciaTests.Cultura("th-TH"))
        {
            await sync.SincronizarAsync("http://pb.test", "yo@test", "clave");
        }

        string ultima = (await sync.ObtenerEstadoAsync()).UltimaSync;

        Assert.True(DateTime.TryParseExact(ultima, "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out DateTime fecha), ultima);
        Assert.Equal(DateTime.Now.Year, fecha.Year);
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    public async Task Sincronizar_RefreshRechazado_CortaSinTocarRegistrosCursoresNiCola(int estado)
    {
        var pb = new PocketBaseFalso();
        JsonObject canchaRemota = Fixture("cancha");
        canchaRemota["id"] = "cancharemota001";
        canchaRemota["owner"] = "owner1";
        canchaRemota["updated"] = "2026-11-25 00:00:00.000Z";
        pb.Coleccion("canchas_sync").Add(canchaRemota);
        var sync = new SyncService(Database, new HttpClient(pb));
        await sync.SincronizarAsync("http://pb.test", "yo@test", "clave");
        await CrearCamisetaAsync("Pendiente");
        const string Cursores = "SELECT group_concat(clave || '=' || valor, ';') FROM sync_config WHERE clave LIKE 'cursor:%';";
        object? cursores = await ScalarAsync(Cursores);
        long pendientes = await ContarAsync("SELECT COUNT(*) FROM sync_dirty;");
        Assert.NotNull(cursores);
        Assert.True(pendientes > 0);
        pb.Pedidos.Clear();
        pb.EstadoRefresh = estado;

        var ex = await Assert.ThrowsAsync<SyncException>(() => sync.SincronizarAsync("http://pb.test", null, null));

        Assert.Contains("Sesión vencida", ex.Message);
        Assert.Equal(["POST /api/collections/users/auth-refresh"], pb.Pedidos);
        Assert.Equal(cursores, await ScalarAsync(Cursores));
        Assert.Equal(pendientes, await ContarAsync("SELECT COUNT(*) FROM sync_dirty;"));
        Assert.False((await sync.ObtenerEstadoAsync()).ConSesion);
    }

    /// <summary>PocketBase en memoria con las reglas que usa el cliente: auth, cursor, filtro por uuid, POST y PATCH.</summary>
    private sealed class PocketBaseFalso : HttpMessageHandler
    {
        private readonly Dictionary<string, List<JsonObject>> _colecciones = [];

        private int _secuencia;

        public List<string> Pedidos { get; } = [];
        public string Token { get; set; } = "token-1";
        public int EstadoRefresh { get; set; } = 200;

        public List<JsonObject> Coleccion(string nombre)
            => _colecciones.TryGetValue(nombre, out var l) ? l : _colecciones[nombre] = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            string ruta = req.RequestUri!.AbsolutePath;
            string query = Uri.UnescapeDataString(req.RequestUri.Query);
            Pedidos.Add($"{req.Method} {ruta}");
            JsonObject? cuerpo = req.Content is null ? null : JsonNode.Parse(await req.Content.ReadAsStringAsync(ct)) as JsonObject;

            if (ruta.EndsWith("/auth-refresh") && EstadoRefresh != 200)
            {
                return Responder(EstadoRefresh, new JsonObject { ["status"] = EstadoRefresh, ["data"] = new JsonObject() });
            }

            if (ruta.EndsWith("/auth-with-password") || ruta.EndsWith("/auth-refresh"))
            {
                return Responder(200, new JsonObject { ["token"] = Token, ["record"] = new JsonObject { ["id"] = "owner1" } });
            }

            if (!req.Headers.TryGetValues("Authorization", out var auth) || auth.Single() != Token)
            {
                return Responder(401, new JsonObject());
            }

            Match m = Regex.Match(ruta, @"^/api/collections/(\w+)/records(?:/(\w+))?$");
            List<JsonObject> lista = Coleccion(m.Groups[1].Value);
            string? id = m.Groups[2].Success ? m.Groups[2].Value : null;

            if (req.Method == HttpMethod.Get && id is not null)
            {
                JsonObject? r = lista.FirstOrDefault(x => x["id"]!.GetValue<string>() == id);
                return r is null ? Responder(404, new JsonObject()) : Responder(200, r.DeepClone());
            }

            if (req.Method == HttpMethod.Get)
            {
                IEnumerable<JsonObject> items = lista.OrderBy(x => x["updated"]!.GetValue<string>(), StringComparer.Ordinal)
                    .ThenBy(x => x["id"]!.GetValue<string>(), StringComparer.Ordinal);
                Match porUuid = Regex.Match(query, "uuid = \"([^\"]+)\"");
                Match cursor = Regex.Match(query, "updated > \"([^\"]+)\".*id > \"([^\"]+)\"");
                if (porUuid.Success)
                {
                    items = items.Where(x => x["uuid"]!.GetValue<string>() == porUuid.Groups[1].Value);
                }
                else if (cursor.Success)
                {
                    string x0 = cursor.Groups[1].Value, y0 = cursor.Groups[2].Value;
                    items = items.Where(x =>
                    {
                        int c = string.CompareOrdinal(x["updated"]!.GetValue<string>(), x0);
                        return c > 0 || (c == 0 && string.CompareOrdinal(x["id"]!.GetValue<string>(), y0) > 0);
                    });
                }
                return Responder(200, new JsonObject { ["items"] = new JsonArray([.. items.Select(x => (JsonNode)x.DeepClone())]) });
            }

            string ahora = $"2026-11-26 00:00:{++_secuencia:00}.000Z";
            if (req.Method == HttpMethod.Post)
            {
                cuerpo!["id"] = $"remoto{_secuencia:000000000}";
                cuerpo["updated"] = ahora;
                lista.Add(cuerpo);
                return Responder(200, cuerpo.DeepClone());
            }

            JsonObject? existente = lista.FirstOrDefault(x => x["id"]!.GetValue<string>() == id);
            if (existente is null)
            {
                return Responder(404, new JsonObject());
            }
            foreach (var (clave, valor) in cuerpo!)
            {
                existente[clave] = valor?.DeepClone();
            }
            existente["updated"] = ahora;
            return Responder(200, existente.DeepClone());
        }

        private static HttpResponseMessage Responder(int estado, JsonNode cuerpo) => new((System.Net.HttpStatusCode)estado)
        {
            Content = new StringContent(cuerpo.ToJsonString(), Encoding.UTF8, "application/json")
        };
    }
}

public sealed class SyncMigracionTests
{
    [Fact]
    public async Task Migracion_SobreBaseViejaConservaFilasYGeneraUuid()
    {
        string root = Path.Combine(Path.GetTempPath(), "MiFutbolC.Tests", Guid.NewGuid().ToString("N"));
        var paths = new AppPaths(root);
        paths.EnsureCreated();
        var db = new Database(paths.DatabasePath);
        try
        {
            await using (var cn = await db.OpenAsync())
            {
                await using var cmd = cn.CreateCommand();
                cmd.CommandText = """
                    CREATE TABLE camiseta (id INTEGER PRIMARY KEY AUTOINCREMENT, nombre TEXT NOT NULL);
                    CREATE TABLE cancha (id INTEGER PRIMARY KEY AUTOINCREMENT, nombre TEXT NOT NULL);
                    CREATE TABLE botin (id INTEGER PRIMARY KEY AUTOINCREMENT, nombre TEXT NOT NULL);
                    CREATE TABLE partido (
                        id INTEGER PRIMARY KEY AUTOINCREMENT, cancha_id INTEGER NOT NULL,
                        camiseta_id INTEGER NOT NULL, fecha_hora TEXT NOT NULL, goles INTEGER DEFAULT 0);
                    INSERT INTO camiseta (nombre) VALUES ('C1'), ('C2');
                    INSERT INTO cancha (nombre) VALUES ('K1'), ('K2');
                    INSERT INTO botin (nombre) VALUES ('B1'), ('B2');
                    INSERT INTO partido (cancha_id, camiseta_id, fecha_hora, goles)
                        VALUES (1, 1, '2026-10-24 21:30', 2), (2, 2, '2026-10-25 10:00', 0);
                    """;
                await cmd.ExecuteNonQueryAsync();
            }

            await new SchemaInitializer(db).InitializeAsync();
            var primera = await LeerUuidsAsync(db);
            await new SchemaInitializer(db).InitializeAsync();
            var segunda = await LeerUuidsAsync(db);

            Assert.Equal(8, primera.Count);
            Assert.Equal(8, primera.Distinct().Count());
            Assert.All(primera, u => Assert.Matches("^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$", u));
            Assert.Equal(primera, segunda);

            await using var cn2 = await db.OpenAsync();
            await using var q = cn2.CreateCommand();
            q.CommandText = "SELECT COUNT(*) FROM partido WHERE goles = 2 AND cancha_id = 1;";
            Assert.Equal(1L, await q.ExecuteScalarAsync());
            q.CommandText = """
                SELECT COUNT(*) FROM (SELECT actualizado_en, creado_en FROM camiseta UNION ALL SELECT actualizado_en, creado_en FROM partido)
                WHERE actualizado_en GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]T[0-9][0-9]:[0-9][0-9]:[0-9][0-9].[0-9][0-9][0-9]Z'
                  AND creado_en <> '';
                """;
            Assert.Equal(4L, await q.ExecuteScalarAsync());
            q.CommandText = "SELECT COUNT(*) FROM sync_dirty WHERE operacion = 'upsert';";
            Assert.Equal(8L, await q.ExecuteScalarAsync());
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    private static async Task<List<string>> LeerUuidsAsync(Database db)
    {
        await using var cn = await db.OpenAsync();
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT uuid FROM camiseta UNION ALL SELECT uuid FROM cancha
            UNION ALL SELECT uuid FROM botin UNION ALL SELECT uuid FROM partido;
            """;
        var lista = new List<string>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            lista.Add(r.GetString(0));
        }
        return lista;
    }
}