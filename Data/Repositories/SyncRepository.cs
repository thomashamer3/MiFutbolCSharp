using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Sync;

namespace MiFutbolC.Data.Repositories;

/// <summary>Estado local de una fila (o de su lápida local) para el algoritmo de sync.</summary>
public sealed record SyncLocal(
    long Id,
    string ActualizadoEn,
    string? SyncBase,
    string? SyncPayload,
    bool EsLapida,
    Dictionary<string, object?> Columnas);

public sealed record SyncConflictoRegistro(long Id, string Entidad, string Uuid, string LocalJson, string RemotoJson, string CreadoEn);

/// <summary>
/// SQL del sync v2. Trabaja sobre una conexión y transacción abiertas por
/// SyncService (métodos sincrónicos: todo ocurre dentro de una transacción corta).
/// </summary>
public sealed class SyncRepository : ISyncResolver
{
    private readonly SqliteConnection _cn;
    private readonly SqliteTransaction _tx;

    public SyncRepository(SqliteConnection cn, SqliteTransaction tx)
    {
        _cn = cn;
        _tx = tx;
    }

    public SqliteTransaction Transaccion => _tx;

    /// <summary>Activa o desactiva los triggers de "fila sucia" dentro de esta transacción.</summary>
    public void SetAplicando(bool aplicando)
        => Exec("INSERT OR REPLACE INTO sync_config (clave, valor) VALUES ('aplicando_remoto', $v);", ("$v", aplicando ? "1" : "0"));

    public string? GetConfig(string clave)
        => Scalar("SELECT valor FROM sync_config WHERE clave = $c;", ("$c", clave)) as string;

    public void SetConfig(string clave, string? valor)
    {
        if (valor is null)
        {
            Exec("DELETE FROM sync_config WHERE clave = $c;", ("$c", clave));
            return;
        }
        Exec("INSERT OR REPLACE INTO sync_config (clave, valor) VALUES ($c, $v);", ("$c", clave), ("$v", valor));
    }

    public SyncLocal? LeerFila(SyncEntidad e, string uuid)
    {
        var columnas = e.Campos.Select(c => c.Columna).Distinct().ToList();
        using var cmd = Comando(
            $"SELECT id, actualizado_en, sync_base, sync_payload, {string.Join(", ", columnas)} FROM {e.Tabla} WHERE uuid = $u;",
            ("$u", uuid));
        using var r = cmd.ExecuteReader();
        if (!r.Read())
        {
            return null;
        }

        var valores = new Dictionary<string, object?>();
        for (int i = 0; i < columnas.Count; i++)
        {
            valores[columnas[i]] = r.IsDBNull(i + 4) ? null : r.GetValue(i + 4);
        }
        return new SyncLocal(r.GetInt64(0), Texto(r, 1), Nulo(r, 2), Nulo(r, 3), false, valores);
    }

    public SyncLocal? LeerLapida(SyncEntidad e, string uuid)
    {
        using var cmd = Comando(
            "SELECT actualizado_en, sync_base FROM sync_tombstones WHERE entidad = $e AND uuid = $u;",
            ("$e", e.Tabla), ("$u", uuid));
        using var r = cmd.ExecuteReader();
        return r.Read() ? new SyncLocal(0, Texto(r, 0), Nulo(r, 1), null, true, []) : null;
    }

    public SyncLocal? LeerLocal(SyncEntidad e, string uuid) => LeerFila(e, uuid) ?? LeerLapida(e, uuid);

    public string? RemotoId(SyncEntidad e, string uuid)
        => Scalar($"SELECT remoto_id FROM {e.Tabla} WHERE uuid = $u UNION ALL " +
                  "SELECT remoto_id FROM sync_tombstones WHERE entidad = $e AND uuid = $u LIMIT 1;",
                  ("$u", uuid), ("$e", e.Tabla)) as string;

    public bool HayPendiente(SyncEntidad e, string uuid)
        => Scalar("SELECT 1 FROM sync_dirty WHERE entidad = $e AND uuid = $u;", ("$e", e.Tabla), ("$u", uuid)) is not null;

    public List<string> Pendientes(SyncEntidad e)
    {
        using var cmd = Comando("SELECT uuid FROM sync_dirty WHERE entidad = $e AND error IS NULL ORDER BY rowid;", ("$e", e.Tabla));
        using var r = cmd.ExecuteReader();
        var lista = new List<string>();
        while (r.Read())
        {
            lista.Add(r.GetString(0));
        }
        return lista;
    }

    public void Insertar(SyncEntidad e, string uuid, Dictionary<string, object?> fila, string uac, string payload, string? remotoId)
    {
        var valores = ConMesAnio(e, fila);
        var cols = valores.Keys.ToList();
        var parametros = cols.Select((c, i) => ($"$p{i}", valores[c])).ToList();
        parametros.AddRange([("$u", uuid), ("$uac", uac), ("$pl", payload), ("$rid", remotoId)]);
        Exec($"""
            INSERT INTO {e.Tabla} (uuid, actualizado_en, sync_base, sync_payload, remoto_id, {string.Join(", ", cols)})
            VALUES ($u, $uac, $uac, $pl, $rid, {string.Join(", ", cols.Select((_, i) => $"$p{i}"))});
            """, [.. parametros]);
    }

    public void Actualizar(SyncEntidad e, long id, Dictionary<string, object?> fila, string uac, string payload, string? remotoId)
    {
        var valores = ConMesAnio(e, fila);
        var cols = valores.Keys.ToList();
        var parametros = cols.Select((c, i) => ($"$p{i}", valores[c])).ToList();
        parametros.AddRange([("$id", id), ("$uac", uac), ("$pl", payload), ("$rid", remotoId)]);
        Exec($"""
            UPDATE {e.Tabla} SET {string.Join(", ", cols.Select((c, i) => $"{c} = $p{i}"))},
                actualizado_en = $uac, sync_base = $uac, sync_payload = $pl, remoto_id = COALESCE($rid, remoto_id)
            WHERE id = $id;
            """, [.. parametros]);
    }

    /// <summary>Regla 9: si la FK impide borrar una cancha, camiseta o botín, se desactiva.</summary>
    public void BorrarODesactivar(SyncEntidad e, long id, string uac, string? remotoId)
    {
        try
        {
            Exec($"DELETE FROM {e.Tabla} WHERE id = $id;", ("$id", id));
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19 && e.TieneActiva)
        {
            Exec($"""
                UPDATE {e.Tabla} SET activa = 0, actualizado_en = $uac, sync_base = $uac, sync_payload = '{"{}"}',
                    remoto_id = COALESCE($rid, remoto_id)
                WHERE id = $id;
                """, ("$id", id), ("$uac", uac), ("$rid", remotoId));
        }
    }

    public void MarcarBase(SyncEntidad e, string uuid, string syncBase, string? remotoId)
    {
        Exec($"UPDATE {e.Tabla} SET sync_base = $b, remoto_id = COALESCE($rid, remoto_id) WHERE uuid = $u;",
            ("$b", syncBase), ("$rid", remotoId), ("$u", uuid));
        Exec("UPDATE sync_tombstones SET sync_base = $b, remoto_id = COALESCE($rid, remoto_id) WHERE entidad = $e AND uuid = $u;",
            ("$b", syncBase), ("$rid", remotoId), ("$e", e.Tabla), ("$u", uuid));
    }

    public void SetRemotoId(SyncEntidad e, string uuid, string? remotoId)
    {
        if (remotoId is not null)
        {
            Exec($"UPDATE {e.Tabla} SET remoto_id = $rid WHERE uuid = $u;", ("$rid", remotoId), ("$u", uuid));
        }
    }

    public void OlvidarRemotoId(SyncEntidad e, string uuid)
    {
        Exec($"UPDATE {e.Tabla} SET remoto_id = NULL WHERE uuid = $u;", ("$u", uuid));
        Exec("UPDATE sync_tombstones SET remoto_id = NULL WHERE entidad = $e AND uuid = $u;", ("$e", e.Tabla), ("$u", uuid));
    }

    /// <summary>
    /// Tras subir: la versión subida pasa a ser la base acordada. El pendiente
    /// solo se quita si el usuario no volvió a modificar la fila mientras tanto.
    /// </summary>
    public void MarcarSubido(SyncEntidad e, string uuid, string uac, string? payload, string? remotoId)
    {
        MarcarBase(e, uuid, uac, remotoId);
        if (payload is not null)
        {
            Exec($"UPDATE {e.Tabla} SET sync_payload = $pl WHERE uuid = $u;", ("$pl", payload), ("$u", uuid));
        }

        int lapidas = Exec("DELETE FROM sync_tombstones WHERE entidad = $e AND uuid = $u AND actualizado_en = $uac;",
            ("$e", e.Tabla), ("$u", uuid), ("$uac", uac));
        Exec($"""
            DELETE FROM sync_dirty WHERE entidad = $e AND uuid = $u
              AND ($lapida > 0 OR (SELECT actualizado_en FROM {e.Tabla} WHERE uuid = $u) = $uac);
            """, ("$e", e.Tabla), ("$u", uuid), ("$uac", uac), ("$lapida", lapidas));
    }

    public void MarcarError(SyncEntidad e, string uuid, string mensaje)
        => Exec("UPDATE sync_dirty SET error = $m WHERE entidad = $e AND uuid = $u;", ("$m", mensaje), ("$e", e.Tabla), ("$u", uuid));

    public void QuitarPendiente(SyncEntidad e, string uuid)
        => Exec("DELETE FROM sync_dirty WHERE entidad = $e AND uuid = $u;", ("$e", e.Tabla), ("$u", uuid));

    public void QuitarLapida(SyncEntidad e, string uuid)
        => Exec("DELETE FROM sync_tombstones WHERE entidad = $e AND uuid = $u;", ("$e", e.Tabla), ("$u", uuid));

    /// <summary>"Gana lo local": se acepta la versión remota como base y la fila vuelve a ser la más nueva.</summary>
    public void ConservarLocal(SyncEntidad e, string uuid, string baseRemota)
    {
        string ahora = SchemaInitializer.AhoraUtcSql;
        Exec($"UPDATE {e.Tabla} SET sync_base = $b, actualizado_en = {ahora} WHERE uuid = $u;", ("$b", baseRemota), ("$u", uuid));
        Exec($"UPDATE sync_tombstones SET sync_base = $b, actualizado_en = {ahora} WHERE entidad = $e AND uuid = $u;",
            ("$b", baseRemota), ("$e", e.Tabla), ("$u", uuid));
        bool lapida = LeerFila(e, uuid) is null;
        Exec("INSERT OR REPLACE INTO sync_dirty (entidad, uuid, operacion, error) VALUES ($e, $u, $op, NULL);",
            ("$e", e.Tabla), ("$u", uuid), ("$op", lapida ? "delete" : "upsert"));
    }

    public void RegistrarConflicto(SyncEntidad e, string uuid, string localJson, string remotoJson)
        => Exec($"""
            INSERT OR REPLACE INTO sync_conflicto (entidad, uuid, local_json, remoto_json, creado_en)
            VALUES ($e, $u, $l, $r, {SchemaInitializer.AhoraUtcSql});
            """, ("$e", e.Tabla), ("$u", uuid), ("$l", localJson), ("$r", remotoJson));

    public List<SyncConflictoRegistro> Conflictos()
    {
        using var cmd = Comando("SELECT id, entidad, uuid, local_json, remoto_json, creado_en FROM sync_conflicto ORDER BY id;");
        using var r = cmd.ExecuteReader();
        var lista = new List<SyncConflictoRegistro>();
        while (r.Read())
        {
            lista.Add(new SyncConflictoRegistro(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5)));
        }
        return lista;
    }

    public void BorrarConflicto(long id) => Exec("DELETE FROM sync_conflicto WHERE id = $id;", ("$id", id));

    public (int Pendientes, int Errores, int Conflictos) Contadores()
    {
        using var cmd = Comando("""
            SELECT (SELECT COUNT(*) FROM sync_dirty WHERE error IS NULL),
                   (SELECT COUNT(*) FROM sync_dirty WHERE error IS NOT NULL),
                   (SELECT COUNT(*) FROM sync_conflicto);
            """);
        using var r = cmd.ExecuteReader();
        r.Read();
        return (r.GetInt32(0), r.GetInt32(1), r.GetInt32(2));
    }

    /// <summary>
    /// Regla 10: un partido que quedó en "Sin X" se vuelve a resolver cuando
    /// llega la entidad cuyo uuid se conserva en sync_payload. No toca partidos
    /// con cambios locales pendientes.
    /// </summary>
    public void ResolverRelacionesPendientes()
    {
        foreach (var (clave, columna, tabla) in new[]
                 {
                     ("cancha_uuid", "cancha_id", "cancha"),
                     ("camiseta_uuid", "camiseta_id", "camiseta"),
                     ("botin_uuid", "botin_id", "botin")
                 })
        {
            string referido = $"(SELECT x.id FROM {tabla} x WHERE x.uuid = json_extract(partido.sync_payload, '$.{clave}'))";
            string pendiente = tabla == "botin"
                ? "botin_id IS NULL"
                : $"{columna} IN (SELECT id FROM {tabla} WHERE uuid = '{SyncCatalogo.UuidPendiente}')";
            Exec($"""
                UPDATE partido SET {columna} = {referido}
                WHERE json_valid(sync_payload) AND {pendiente} AND {referido} IS NOT NULL
                  AND NOT EXISTS (SELECT 1 FROM sync_dirty d WHERE d.entidad = 'partido' AND d.uuid = partido.uuid);
                """);
        }
    }

    public long? IdPorUuid(string entidad, string uuid)
        => Scalar($"SELECT id FROM {SyncCatalogo.Por(entidad).Tabla} WHERE uuid = $u;", ("$u", uuid)) is long id ? id : null;

    public string? UuidPorId(string entidad, long id)
        => Scalar($"SELECT uuid FROM {SyncCatalogo.Por(entidad).Tabla} WHERE id = $id;", ("$id", id)) as string;

    /// <summary>cancha_id y camiseta_id son NOT NULL: se usa (o crea) la fila "Sin cancha" / "Sin camiseta".</summary>
    public long? IdPendiente(string entidad)
    {
        string? nombre = entidad switch { "cancha" => "Sin cancha", "camiseta" => "Sin camiseta", _ => null };
        if (nombre is null)
        {
            return null;
        }

        if (IdPorUuid(entidad, SyncCatalogo.UuidPendiente) is long id)
        {
            return id;
        }

        Exec($"INSERT INTO {entidad} (nombre, uuid) VALUES ($n, $u);", ("$n", nombre), ("$u", SyncCatalogo.UuidPendiente));
        return IdPorUuid(entidad, SyncCatalogo.UuidPendiente);
    }

    private static Dictionary<string, object?> ConMesAnio(SyncEntidad e, Dictionary<string, object?> fila)
    {
        var valores = new Dictionary<string, object?>(fila);
        if (e.Tabla == "partido" && fila.GetValueOrDefault("fecha_hora") is string f)
        {
            valores["mes_anio"] = f.Length >= 7 ? f[..7] : "";
        }
        return valores;
    }

    private SqliteCommand Comando(string sql, params (string Nombre, object? Valor)[] parametros)
    {
        var cmd = _cn.CreateCommand();
        cmd.Transaction = _tx;
        cmd.CommandText = sql;
        foreach (var (nombre, valor) in parametros)
        {
            cmd.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
        }
        return cmd;
    }

    private int Exec(string sql, params (string, object?)[] parametros)
    {
        using var cmd = Comando(sql, parametros);
        return cmd.ExecuteNonQuery();
    }

    private object? Scalar(string sql, params (string, object?)[] parametros)
    {
        using var cmd = Comando(sql, parametros);
        object? valor = cmd.ExecuteScalar();
        return valor is DBNull ? null : valor;
    }

    private static string Texto(SqliteDataReader r, int i) => r.IsDBNull(i) ? "" : r.GetString(i);

    private static string? Nulo(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);
}
