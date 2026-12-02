using Microsoft.Data.Sqlite;
using MiFutbolC.Data.Esquemas;
using MiFutbolC.Domain.Sync;

namespace MiFutbolC.Data;

public sealed class SchemaInitializer
{
    private readonly Database _db;

    public SchemaInitializer(Database db) => _db = db;

    private const string Script = """
        CREATE TABLE IF NOT EXISTS camiseta (
            id                INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre            TEXT    NOT NULL,
            color_principal   TEXT    NOT NULL DEFAULT '',
            color_secundario  TEXT    NOT NULL DEFAULT '',
            marca             TEXT    NOT NULL DEFAULT '',
            modelo            TEXT    NOT NULL DEFAULT '',
            temporada         TEXT    NOT NULL DEFAULT '',
            estado_fisico     TEXT    NOT NULL DEFAULT 'Nueva',
            fecha_compra      TEXT    NOT NULL DEFAULT '',
            costo_centavos    INTEGER NOT NULL DEFAULT 0 CHECK (costo_centavos >= 0),
            observaciones     TEXT    NOT NULL DEFAULT '',
            proveedor         TEXT    NOT NULL DEFAULT '',
            fue_regalo        INTEGER NOT NULL DEFAULT 0 CHECK (fue_regalo IN (0, 1)),
            regalo_de         TEXT    NOT NULL DEFAULT '',
            imagen_ruta       TEXT    NOT NULL DEFAULT '',
            activa            INTEGER NOT NULL DEFAULT 1 CHECK (activa IN (0, 1))
        );

        CREATE TABLE IF NOT EXISTS botin (
            id       INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre   TEXT    NOT NULL,
            activa   INTEGER NOT NULL DEFAULT 1 CHECK (activa IN (0, 1)),
            sorteada INTEGER NOT NULL DEFAULT 0 CHECK (sorteada IN (0, 1))
        );

        CREATE TABLE IF NOT EXISTS cancha (
            id                          INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre                      TEXT    NOT NULL,
            telefono                    TEXT    NOT NULL DEFAULT '',
            direccion                   TEXT    NOT NULL DEFAULT '',
            localidad                   TEXT    NOT NULL DEFAULT '',
            tipo_cancha_codigo          INTEGER NOT NULL DEFAULT 0,
            superficie_codigo           INTEGER NOT NULL DEFAULT 0,
            techada_estado_codigo       INTEGER NOT NULL DEFAULT 2,
            tiene_iluminacion           INTEGER NOT NULL DEFAULT 0 CHECK (tiene_iluminacion IN (0, 1)),
            horario_apertura_min        INTEGER NOT NULL DEFAULT -1,
            horario_cierre_min          INTEGER NOT NULL DEFAULT -1,
            precio_hora_dia_centavos    INTEGER NOT NULL DEFAULT 0 CHECK (precio_hora_dia_centavos >= 0),
            precio_hora_noche_centavos  INTEGER NOT NULL DEFAULT 0 CHECK (precio_hora_noche_centavos >= 0),
            tiene_vestuarios            INTEGER NOT NULL DEFAULT 0 CHECK (tiene_vestuarios IN (0, 1)),
            tiene_duchas                INTEGER NOT NULL DEFAULT 0 CHECK (tiene_duchas IN (0, 1)),
            tiene_buffet                INTEGER NOT NULL DEFAULT 0 CHECK (tiene_buffet IN (0, 1)),
            tiene_estacionamiento       INTEGER NOT NULL DEFAULT 0 CHECK (tiene_estacionamiento IN (0, 1)),
            cantidad_canchas            INTEGER NOT NULL DEFAULT 1 CHECK (cantidad_canchas >= 1),
            descripcion                 TEXT    NOT NULL DEFAULT '',
            imagen_ruta                 TEXT    NOT NULL DEFAULT '',
            activa                      INTEGER NOT NULL DEFAULT 1 CHECK (activa IN (0, 1))
        );

        CREATE TABLE IF NOT EXISTS partido (
            id                        INTEGER PRIMARY KEY AUTOINCREMENT,
            cancha_id                 INTEGER NOT NULL,
            camiseta_id               INTEGER NOT NULL,
            botin_id                  INTEGER,
            fecha_hora                TEXT    NOT NULL,
            mes_anio                  TEXT    NOT NULL DEFAULT '',
            goles                     INTEGER NOT NULL DEFAULT 0 CHECK (goles >= 0),
            asistencias               INTEGER NOT NULL DEFAULT 0 CHECK (asistencias >= 0),
            goles_detalle             TEXT    NOT NULL DEFAULT '',
            asistencias_detalle       TEXT    NOT NULL DEFAULT '',
            resultado                 INTEGER NOT NULL DEFAULT 0 CHECK (resultado IN (0, 1, 2, 3)),
            goles_equipo              INTEGER NOT NULL DEFAULT -1 CHECK (goles_equipo >= -1),
            goles_rival               INTEGER NOT NULL DEFAULT -1 CHECK (goles_rival >= -1),
            goles_en_contra           INTEGER NOT NULL DEFAULT 0 CHECK (goles_en_contra >= 0),
            diferencia_gol            INTEGER NOT NULL DEFAULT 0,
            rendimiento_general       INTEGER NOT NULL DEFAULT 0 CHECK (rendimiento_general BETWEEN 0 AND 10),
            cansancio                 INTEGER NOT NULL DEFAULT 0 CHECK (cansancio BETWEEN 0 AND 10),
            estado_animo              INTEGER NOT NULL DEFAULT 0 CHECK (estado_animo BETWEEN 0 AND 10),
            comentario_personal       TEXT    NOT NULL DEFAULT '',
            clima                     INTEGER NOT NULL DEFAULT 0 CHECK (clima BETWEEN 0 AND 12),
            dia                       INTEGER NOT NULL DEFAULT 0 CHECK (dia BETWEEN 0 AND 6),
            precio                    INTEGER NOT NULL DEFAULT 0 CHECK (precio >= 0),
            tipo_partido              INTEGER NOT NULL DEFAULT 1 CHECK (tipo_partido IN (1, 2, 3)),
            rival_nombre              TEXT    NOT NULL DEFAULT '',
            tipo_rival                TEXT    NOT NULL DEFAULT '',
            formato_partido           TEXT    NOT NULL DEFAULT '',
            posicion_jugada           TEXT    NOT NULL DEFAULT '',
            minutos_jugados           INTEGER NOT NULL DEFAULT 0 CHECK (minutos_jugados BETWEEN 0 AND 180),
            intensidad                INTEGER NOT NULL DEFAULT 0 CHECK (intensidad BETWEEN 0 AND 10),
            estado_cancha             INTEGER NOT NULL DEFAULT 0 CHECK (estado_cancha BETWEEN 0 AND 5),
            tarjeta                   INTEGER NOT NULL DEFAULT 1 CHECK (tarjeta IN (1, 2, 3)),
            dolor_fisico              INTEGER NOT NULL DEFAULT 0 CHECK (dolor_fisico BETWEEN 0 AND 3),
            arbitraje_score           INTEGER NOT NULL DEFAULT 0 CHECK (arbitraje_score BETWEEN 0 AND 5),
            rating_tecnico            INTEGER NOT NULL DEFAULT 0 CHECK (rating_tecnico BETWEEN 0 AND 10),
            rating_fisico             INTEGER NOT NULL DEFAULT 0 CHECK (rating_fisico BETWEEN 0 AND 10),
            rating_mental             INTEGER NOT NULL DEFAULT 0 CHECK (rating_mental BETWEEN 0 AND 10),
            lo_mejor                  TEXT    NOT NULL DEFAULT '',
            que_mejorar               TEXT    NOT NULL DEFAULT '',
            tags                      TEXT    NOT NULL DEFAULT '',
            eventos_clave             TEXT    NOT NULL DEFAULT '',
            atajaste_todo_el_partido  INTEGER NOT NULL DEFAULT 0 CHECK (atajaste_todo_el_partido IN (0, 1, 2)),
            FOREIGN KEY (cancha_id)   REFERENCES cancha(id)   ON DELETE RESTRICT,
            FOREIGN KEY (camiseta_id) REFERENCES camiseta(id) ON DELETE RESTRICT,
            FOREIGN KEY (botin_id)    REFERENCES botin(id)    ON DELETE SET NULL
        );

        CREATE TABLE IF NOT EXISTS lesion (
            id            INTEGER PRIMARY KEY AUTOINCREMENT,
            jugador       TEXT    NOT NULL,
            tipo          TEXT    NOT NULL,
            descripcion   TEXT    NOT NULL,
            fecha         TEXT    NOT NULL,
            camiseta_id   INTEGER NOT NULL,
            estado        TEXT    NOT NULL DEFAULT 'ACTIVA',
            partido_id    INTEGER,
            FOREIGN KEY (camiseta_id) REFERENCES camiseta(id) ON DELETE RESTRICT,
            FOREIGN KEY (partido_id)  REFERENCES partido(id)  ON DELETE SET NULL
        );

        CREATE TABLE IF NOT EXISTS settings (
            id                   INTEGER PRIMARY KEY CHECK (id = 1),
            theme                INTEGER NOT NULL DEFAULT 0,
            language             INTEGER NOT NULL DEFAULT 0,
            mode                 INTEGER NOT NULL DEFAULT 0,
            text_size            INTEGER NOT NULL DEFAULT 1,
            image_viewer         TEXT    NOT NULL DEFAULT '',
            botin_predeterminado INTEGER NOT NULL DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS usuario (
            id              INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre_usuario  TEXT    NOT NULL COLLATE NOCASE,
            nombre_visible  TEXT    NOT NULL DEFAULT '',
            password_hash   TEXT    NOT NULL DEFAULT '',
            password_salt   TEXT    NOT NULL DEFAULT '',
            sin_password    INTEGER NOT NULL DEFAULT 0 CHECK (sin_password IN (0, 1)),
            activo          INTEGER NOT NULL DEFAULT 1 CHECK (activo IN (0, 1)),
            creado_en       TEXT    NOT NULL DEFAULT '',
            ultimo_acceso   TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS schema_meta (
            key   TEXT PRIMARY KEY,
            value TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS sync_config (
            clave TEXT PRIMARY KEY,
            valor TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS sync_dirty (
            entidad   TEXT NOT NULL,
            uuid      TEXT NOT NULL,
            operacion TEXT NOT NULL,
            error     TEXT,
            PRIMARY KEY (entidad, uuid)
        );

        CREATE TABLE IF NOT EXISTS sync_conflicto (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            entidad     TEXT NOT NULL,
            uuid        TEXT NOT NULL,
            local_json  TEXT NOT NULL,
            remoto_json TEXT NOT NULL,
            creado_en   TEXT NOT NULL,
            UNIQUE (entidad, uuid)
        );

        CREATE TABLE IF NOT EXISTS sync_tombstones (
            entidad        TEXT NOT NULL,
            uuid           TEXT NOT NULL,
            actualizado_en TEXT NOT NULL,
            sync_base      TEXT,
            remoto_id      TEXT,
            PRIMARY KEY (entidad, uuid)
        );

        INSERT OR IGNORE INTO settings (id) VALUES (1);
        """;

    private static readonly (string Tabla, string Columna, string Definicion)[] ColumnasEsperadas =
    [
        ("camiseta", "nombre", "TEXT NOT NULL DEFAULT ''"),
        ("camiseta", "color_principal", "TEXT NOT NULL DEFAULT ''"),
        ("camiseta", "color_secundario", "TEXT NOT NULL DEFAULT ''"),
        ("camiseta", "marca", "TEXT NOT NULL DEFAULT ''"),
        ("camiseta", "modelo", "TEXT NOT NULL DEFAULT ''"),
        ("camiseta", "temporada", "TEXT NOT NULL DEFAULT ''"),
        ("camiseta", "estado_fisico", "TEXT NOT NULL DEFAULT 'Nueva'"),
        ("camiseta", "fecha_compra", "TEXT NOT NULL DEFAULT ''"),
        ("camiseta", "costo_centavos", "INTEGER NOT NULL DEFAULT 0"),
        ("camiseta", "observaciones", "TEXT NOT NULL DEFAULT ''"),
        ("camiseta", "proveedor", "TEXT NOT NULL DEFAULT ''"),
        ("camiseta", "fue_regalo", "INTEGER NOT NULL DEFAULT 0"),
        ("camiseta", "regalo_de", "TEXT NOT NULL DEFAULT ''"),
        ("camiseta", "imagen_ruta", "TEXT NOT NULL DEFAULT ''"),
        ("camiseta", "activa", "INTEGER NOT NULL DEFAULT 1"),
        .. ColumnasSync("camiseta"),

        ("botin", "nombre", "TEXT NOT NULL DEFAULT ''"),
        ("botin", "activa", "INTEGER NOT NULL DEFAULT 1"),
        ("botin", "sorteada", "INTEGER NOT NULL DEFAULT 0"),
        ("botin", "marca", "TEXT NOT NULL DEFAULT ''"),
        ("botin", "modelo", "TEXT NOT NULL DEFAULT ''"),
        ("botin", "talla", "TEXT NOT NULL DEFAULT ''"),
        ("botin", "superficie", "TEXT NOT NULL DEFAULT ''"),
        ("botin", "estado_fisico", "TEXT NOT NULL DEFAULT ''"),
        ("botin", "fecha_compra", "TEXT NOT NULL DEFAULT ''"),
        ("botin", "costo_centavos", "INTEGER NOT NULL DEFAULT 0"),
        .. ColumnasSync("botin"),

        ("cancha", "nombre", "TEXT NOT NULL DEFAULT ''"),
        ("cancha", "telefono", "TEXT NOT NULL DEFAULT ''"),
        ("cancha", "direccion", "TEXT NOT NULL DEFAULT ''"),
        ("cancha", "localidad", "TEXT NOT NULL DEFAULT ''"),
        ("cancha", "tipo_cancha_codigo", "INTEGER NOT NULL DEFAULT 0"),
        ("cancha", "superficie_codigo", "INTEGER NOT NULL DEFAULT 0"),
        ("cancha", "techada_estado_codigo", "INTEGER NOT NULL DEFAULT 2"),
        ("cancha", "tiene_iluminacion", "INTEGER NOT NULL DEFAULT 0"),
        ("cancha", "horario_apertura_min", "INTEGER NOT NULL DEFAULT -1"),
        ("cancha", "horario_cierre_min", "INTEGER NOT NULL DEFAULT -1"),
        ("cancha", "precio_hora_dia_centavos", "INTEGER NOT NULL DEFAULT 0"),
        ("cancha", "precio_hora_noche_centavos", "INTEGER NOT NULL DEFAULT 0"),
        ("cancha", "tiene_vestuarios", "INTEGER NOT NULL DEFAULT 0"),
        ("cancha", "tiene_duchas", "INTEGER NOT NULL DEFAULT 0"),
        ("cancha", "tiene_buffet", "INTEGER NOT NULL DEFAULT 0"),
        ("cancha", "tiene_estacionamiento", "INTEGER NOT NULL DEFAULT 0"),
        ("cancha", "cantidad_canchas", "INTEGER NOT NULL DEFAULT 1"),
        ("cancha", "descripcion", "TEXT NOT NULL DEFAULT ''"),
        ("cancha", "imagen_ruta", "TEXT NOT NULL DEFAULT ''"),
        ("cancha", "activa", "INTEGER NOT NULL DEFAULT 1"),
        ("cancha", "latitud", "REAL"),
        ("cancha", "longitud", "REAL"),
        ("cancha", "tiene_grabacion", "INTEGER NOT NULL DEFAULT 0"),
        ("cancha", "tiene_marcador", "INTEGER NOT NULL DEFAULT 0"),
        ("cancha", "estado", "TEXT NOT NULL DEFAULT ''"),
        ("cancha", "contacto_alt", "TEXT NOT NULL DEFAULT ''"),
        .. ColumnasSync("cancha"),

        ("partido", "cancha_id", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "camiseta_id", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "botin_id", "INTEGER"),
        ("partido", "fecha_hora", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "mes_anio", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "goles", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "asistencias", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "goles_detalle", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "asistencias_detalle", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "resultado", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "goles_equipo", "INTEGER NOT NULL DEFAULT -1"),
        ("partido", "goles_rival", "INTEGER NOT NULL DEFAULT -1"),
        ("partido", "goles_en_contra", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "diferencia_gol", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "rendimiento_general", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "cansancio", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "estado_animo", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "comentario_personal", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "clima", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "dia", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "precio", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "tipo_partido", "INTEGER NOT NULL DEFAULT 1"),
        ("partido", "rival_nombre", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "tipo_rival", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "formato_partido", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "posicion_jugada", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "minutos_jugados", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "intensidad", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "estado_cancha", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "tarjeta", "INTEGER NOT NULL DEFAULT 1"),
        ("partido", "dolor_fisico", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "arbitraje_score", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "rating_tecnico", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "rating_fisico", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "rating_mental", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "lo_mejor", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "que_mejorar", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "tags", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "eventos_clave", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "atajaste_todo_el_partido", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "esfuerzo_percibido", "INTEGER NOT NULL DEFAULT 0"),
        ("partido", "arbitraje", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "condicion_cancha", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "temperatura_c", "REAL"),
        ("partido", "apparent_temp_c", "REAL"),
        ("partido", "precip_mm", "REAL"),
        ("partido", "wind_kmh", "REAL"),
        ("partido", "weather_code", "INTEGER"),
        ("partido", "clima_json", "TEXT NOT NULL DEFAULT ''"),
        ("partido", "favorito", "INTEGER NOT NULL DEFAULT 0"),
        .. ColumnasSync("partido"),

        ("lesion", "jugador", "TEXT NOT NULL DEFAULT ''"),
        ("lesion", "tipo", "TEXT NOT NULL DEFAULT ''"),
        ("lesion", "descripcion", "TEXT NOT NULL DEFAULT ''"),
        ("lesion", "fecha", "TEXT NOT NULL DEFAULT ''"),
        ("lesion", "camiseta_id", "INTEGER NOT NULL DEFAULT 0"),
        ("lesion", "estado", "TEXT NOT NULL DEFAULT 'ACTIVA'"),
        ("lesion", "partido_id", "INTEGER"),

        ("settings", "theme", "INTEGER NOT NULL DEFAULT 0"),
        ("settings", "language", "INTEGER NOT NULL DEFAULT 0"),
        ("settings", "mode", "INTEGER NOT NULL DEFAULT 0"),
        ("settings", "text_size", "INTEGER NOT NULL DEFAULT 1"),
        ("settings", "image_viewer", "TEXT NOT NULL DEFAULT ''"),
        ("settings", "botin_predeterminado", "INTEGER NOT NULL DEFAULT 0"),
        ("settings", "tutorial_completed", "INTEGER NOT NULL DEFAULT 0"),

        ("usuario", "nombre_usuario", "TEXT NOT NULL DEFAULT ''"),
        ("usuario", "nombre_visible", "TEXT NOT NULL DEFAULT ''"),
        ("usuario", "password_hash", "TEXT NOT NULL DEFAULT ''"),
        ("usuario", "password_salt", "TEXT NOT NULL DEFAULT ''"),
        ("usuario", "sin_password", "INTEGER NOT NULL DEFAULT 0"),
        ("usuario", "activo", "INTEGER NOT NULL DEFAULT 1"),
        ("usuario", "creado_en", "TEXT NOT NULL DEFAULT ''"),
        ("usuario", "ultimo_acceso", "TEXT NOT NULL DEFAULT ''")
    ];

    /// <summary>Columnas del contrato de sync v2 comunes a las 4 entidades.</summary>
    private static (string, string, string)[] ColumnasSync(string tabla) =>
    [
        (tabla, "uuid", "TEXT NOT NULL DEFAULT ''"),
        (tabla, "creado_en", "TEXT NOT NULL DEFAULT ''"),
        (tabla, "actualizado_en", "TEXT NOT NULL DEFAULT ''"),
        (tabla, "sync_base", "TEXT"),
        (tabla, "sync_payload", "TEXT"),
        (tabla, "remoto_id", "TEXT")
    ];

    private const string Indices = """
        CREATE INDEX IF NOT EXISTS idx_camiseta_nombre        ON camiseta(nombre);
        CREATE INDEX IF NOT EXISTS idx_camiseta_activa        ON camiseta(activa);
        CREATE INDEX IF NOT EXISTS idx_cancha_nombre          ON cancha(nombre);
        CREATE INDEX IF NOT EXISTS idx_cancha_activa          ON cancha(activa);
        CREATE INDEX IF NOT EXISTS idx_botin_nombre           ON botin(nombre);
        CREATE INDEX IF NOT EXISTS idx_botin_activa           ON botin(activa);

        CREATE INDEX IF NOT EXISTS idx_partido_fecha_hora     ON partido(fecha_hora);
        CREATE INDEX IF NOT EXISTS idx_partido_cancha_fecha   ON partido(cancha_id, fecha_hora);
        CREATE INDEX IF NOT EXISTS idx_partido_camiseta_fecha ON partido(camiseta_id, fecha_hora);
        CREATE INDEX IF NOT EXISTS idx_partido_botin          ON partido(botin_id);
        CREATE INDEX IF NOT EXISTS idx_partido_resultado      ON partido(resultado);
        CREATE INDEX IF NOT EXISTS idx_partido_tipo           ON partido(tipo_partido);
        CREATE INDEX IF NOT EXISTS idx_partido_mes_anio       ON partido(mes_anio);

        CREATE INDEX IF NOT EXISTS idx_lesion_camiseta_fecha  ON lesion(camiseta_id, fecha);
        CREATE INDEX IF NOT EXISTS idx_lesion_partido         ON lesion(partido_id);
        CREATE INDEX IF NOT EXISTS idx_lesion_estado          ON lesion(estado);

        CREATE UNIQUE INDEX IF NOT EXISTS idx_usuario_nombre  ON usuario(nombre_usuario COLLATE NOCASE);
        CREATE INDEX IF NOT EXISTS idx_usuario_activo         ON usuario(activo);
        """;

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);

        bool esBaseLegada = await ExisteTablaAsync(cn, "camiseta", ct)
            && await ExisteTablaAsync(cn, "partido", ct)
            && !await ExisteMetaAppAsync(cn, ct)
            && (await ExisteColumnaAsync(cn, "cancha", "tipo_cancha", ct)
                || await ExisteColumnaAsync(cn, "cancha", "precio_hora", ct));

        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandText = Script;
            await cmd.ExecuteNonQueryAsync(ct);
        }

        foreach (var (tabla, columna, definicion) in ColumnasEsperadas)
        {
            await AgregarColumnaSiFaltaAsync(cn, tabla, columna, definicion, ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandText = Indices;
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandText = RecordatoriosSchema.Sql + FinanzasSchema.Sql + BienestarCarreraSchema.Sql + EquiposTorneosSchema.Sql + AmigosSchema.Sql + ColeccionesSchema.Sql;
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct))
        {
            if (esBaseLegada)
            {
                await using var conversion = cn.CreateCommand();
                conversion.Transaction = tx;
                conversion.CommandText = "UPDATE partido SET precio = precio * 100 WHERE precio > 0;";
                await conversion.ExecuteNonQueryAsync(ct);
            }

            await using var meta = cn.CreateCommand();
            meta.Transaction = tx;
            meta.CommandText = """
                INSERT OR IGNORE INTO schema_meta (key, value) VALUES ('app', 'MiFutbolC#');
                INSERT OR IGNORE INTO schema_meta (key, value) VALUES ('schema_version', '2');
                UPDATE schema_meta SET value = '2' WHERE key = 'schema_version';
                """;
            await meta.ExecuteNonQueryAsync(ct);
            await tx.CommitAsync(ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandText = """
                INSERT OR IGNORE INTO settings (id) VALUES (1);

                UPDATE partido
                SET mes_anio =
                    CASE
                        WHEN LENGTH(fecha_hora) >= 10 AND SUBSTR(fecha_hora, 5, 1) = '-'
                            THEN SUBSTR(fecha_hora, 1, 7)
                        ELSE SUBSTR(fecha_hora, 7, 4) || '-' || SUBSTR(fecha_hora, 4, 2)
                    END
                WHERE (mes_anio IS NULL OR mes_anio = '')
                  AND LENGTH(fecha_hora) >= 7;

                UPDATE lesion SET estado = 'ACTIVA'        WHERE UPPER(estado) IN ('1', 'ACTIVE', 'ACTIVA');
                UPDATE lesion SET estado = 'EN TRATAMIENTO' WHERE UPPER(estado) IN ('2', 'EN_TRATAMIENTO', 'EN TRATAMIENTO');
                UPDATE lesion SET estado = 'MEJORANDO'     WHERE UPPER(estado) IN ('3', 'MEJORANDO');
                UPDATE lesion SET estado = 'RECUPERADO'    WHERE UPPER(estado) IN ('4', 'RECUPERADO');
                UPDATE lesion SET estado = 'RECAIDA'       WHERE UPPER(estado) IN ('5', 'RECAIDA', 'RECAÍDA');
                """;
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandText = string.Concat(SyncCatalogo.Todas.Select(EsquemaSync));
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    /// <summary>"Ahora" en UTC ISO con milisegundos y Z (regla 2 del contrato).</summary>
    public const string AhoraUtcSql = "strftime('%Y-%m-%dT%H:%M:%fZ', 'now')";

    /// <summary>Falso mientras SyncService aplica cambios remotos: así no se encolan (regla 9).</summary>
    public const string NoAplicandoRemotoSql =
        "(SELECT valor FROM sync_config WHERE clave = 'aplicando_remoto') IS NOT '1'";

    private const string UuidV4Sql =
        "lower(hex(randomblob(4))) || '-' || lower(hex(randomblob(2))) || '-4' || " +
        "substr(lower(hex(randomblob(2))), 2) || '-' || substr('89ab', 1 + (abs(random()) % 4), 1) || " +
        "substr(lower(hex(randomblob(2))), 2) || '-' || lower(hex(randomblob(6)))";

    /// <summary>
    /// Backfill de uuid y marcas, índice único y triggers que fijan
    /// actualizado_en y encolan en sync_dirty cada alta, cambio o baja del usuario.
    /// Los triggers cubren todos los repositorios sin tocar su SQL.
    /// </summary>
    private static string EsquemaSync(SyncEntidad e)
    {
        string t = e.Tabla;
        var columnas = e.Campos.Select(c => c.Columna).Distinct().ToList();
        string cambio = string.Join(" OR ", columnas.Select(c => $"OLD.{c} IS NOT NEW.{c}"));
        string pendiente = $"'{SyncCatalogo.UuidPendiente}'";
        return $"""
            UPDATE {t} SET uuid = {UuidV4Sql} WHERE uuid IS NULL OR uuid = '';
            UPDATE {t} SET creado_en = {AhoraUtcSql} WHERE creado_en IS NULL OR creado_en = '';
            UPDATE {t} SET actualizado_en = {AhoraUtcSql} WHERE actualizado_en IS NULL OR actualizado_en = '';
            CREATE UNIQUE INDEX IF NOT EXISTS idx_{t}_uuid ON {t}(uuid) WHERE uuid <> '';
            INSERT OR IGNORE INTO sync_dirty (entidad, uuid, operacion)
                SELECT '{t}', uuid, 'upsert' FROM {t} WHERE sync_base IS NULL AND uuid <> {pendiente};

            DROP TRIGGER IF EXISTS trg_{t}_sync_insert;
            CREATE TRIGGER trg_{t}_sync_insert AFTER INSERT ON {t}
            BEGIN
                UPDATE {t} SET
                    uuid = CASE WHEN uuid IS NULL OR uuid = '' THEN {UuidV4Sql} ELSE uuid END,
                    creado_en = CASE WHEN creado_en IS NULL OR creado_en = '' THEN {AhoraUtcSql} ELSE creado_en END,
                    actualizado_en = CASE WHEN actualizado_en IS NULL OR actualizado_en = '' THEN {AhoraUtcSql} ELSE actualizado_en END
                WHERE id = NEW.id;
                INSERT OR REPLACE INTO sync_dirty (entidad, uuid, operacion, error)
                    SELECT '{t}', uuid, 'upsert', NULL FROM {t}
                    WHERE id = NEW.id AND uuid <> {pendiente} AND {NoAplicandoRemotoSql};
            END;

            DROP TRIGGER IF EXISTS trg_{t}_sync_update;
            CREATE TRIGGER trg_{t}_sync_update AFTER UPDATE OF {string.Join(", ", columnas)} ON {t}
            WHEN NEW.uuid <> {pendiente} AND {NoAplicandoRemotoSql} AND ({cambio})
            BEGIN
                UPDATE {t} SET actualizado_en = {AhoraUtcSql} WHERE id = NEW.id;
                INSERT OR REPLACE INTO sync_dirty (entidad, uuid, operacion, error) VALUES ('{t}', NEW.uuid, 'upsert', NULL);
            END;

            DROP TRIGGER IF EXISTS trg_{t}_sync_delete;
            CREATE TRIGGER trg_{t}_sync_delete AFTER DELETE ON {t}
            WHEN OLD.uuid <> '' AND OLD.uuid <> {pendiente} AND {NoAplicandoRemotoSql}
            BEGIN
                INSERT OR REPLACE INTO sync_tombstones (entidad, uuid, actualizado_en, sync_base, remoto_id)
                    VALUES ('{t}', OLD.uuid, {AhoraUtcSql}, OLD.sync_base, OLD.remoto_id);
                INSERT OR REPLACE INTO sync_dirty (entidad, uuid, operacion, error) VALUES ('{t}', OLD.uuid, 'delete', NULL);
            END;

            """;
    }

    private static async Task<bool> ExisteTablaAsync(SqliteConnection cn, string tabla, CancellationToken ct)
    {
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $tabla;";
        cmd.Parameters.AddWithValue("$tabla", tabla);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    private static async Task<bool> ExisteMetaAppAsync(SqliteConnection cn, CancellationToken ct)
    {
        if (!await ExisteTablaAsync(cn, "schema_meta", ct))
        {
            return false;
        }

        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM schema_meta WHERE key = 'app';";
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    private static async Task<bool> ExisteColumnaAsync(
        SqliteConnection cn, string tabla, string columna, CancellationToken ct)
    {
        if (!await ExisteTablaAsync(cn, tabla, ct))
        {
            return false;
        }

        await using var cmd = cn.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info(\"{tabla}\");";
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            if (string.Equals(reader.GetString(1), columna, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static async Task AgregarColumnaSiFaltaAsync(
        SqliteConnection cn, string tabla, string columna, string definicion, CancellationToken ct)
    {
        await using (var info = cn.CreateCommand())
        {
            info.CommandText = $"PRAGMA table_info(\"{tabla}\");";
            await using var reader = await info.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                if (string.Equals(reader.GetString(1), columna, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }
        }

        await using var alter = cn.CreateCommand();
        alter.CommandText = $"ALTER TABLE \"{tabla}\" ADD COLUMN \"{columna}\" {definicion};";
        await alter.ExecuteNonQueryAsync(ct);
    }
}