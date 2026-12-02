namespace MiFutbolC.Data.Esquemas;

/// <summary>
/// Equipos, torneos y temporadas (equipo.c, torneo.c y temporada.c de MiFutbolC) con las tablas de MiFutbolR.
/// Se conservan columnas que aquí no se usan (num_jugadores, cantidad_equipos, formato_torneo...) porque
/// en las bases creadas por MiFutbolC ya existen como NOT NULL sin valor por defecto.
/// </summary>
public static class EquiposTorneosSchema
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS equipo (
            id            INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre        TEXT    NOT NULL,
            tipo          INTEGER NOT NULL DEFAULT 0 CHECK (tipo IN (0, 1)),
            tipo_futbol   INTEGER NOT NULL DEFAULT 0 CHECK (tipo_futbol BETWEEN 0 AND 3),
            num_jugadores INTEGER NOT NULL DEFAULT 5 CHECK (num_jugadores BETWEEN 1 AND 11),
            partido_id    INTEGER REFERENCES partido(id) ON DELETE SET NULL,
            activa        INTEGER NOT NULL DEFAULT 1 CHECK (activa IN (0, 1)),
            imagen_ruta   TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS jugador (
            id         INTEGER PRIMARY KEY AUTOINCREMENT,
            equipo_id  INTEGER NOT NULL REFERENCES equipo(id) ON DELETE CASCADE,
            nombre     TEXT    NOT NULL,
            numero     INTEGER NOT NULL CHECK (numero BETWEEN 0 AND 99),
            posicion   INTEGER NOT NULL CHECK (posicion BETWEEN 0 AND 3),
            es_capitan INTEGER NOT NULL DEFAULT 0 CHECK (es_capitan IN (0, 1)),
            UNIQUE (equipo_id, numero)
        );

        CREATE TABLE IF NOT EXISTS torneo (
            id                INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre            TEXT    NOT NULL,
            tiene_equipo_fijo INTEGER NOT NULL DEFAULT 0 CHECK (tiene_equipo_fijo IN (0, 1)),
            equipo_fijo_id    INTEGER REFERENCES equipo(id) ON DELETE SET NULL,
            cantidad_equipos  INTEGER NOT NULL DEFAULT 0,
            tipo_torneo       INTEGER NOT NULL DEFAULT 1 CHECK (tipo_torneo BETWEEN 0 AND 3),
            formato_torneo    INTEGER NOT NULL DEFAULT 0,
            fase_actual       TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS equipo_torneo (
            torneo_id INTEGER NOT NULL REFERENCES torneo(id) ON DELETE CASCADE,
            equipo_id INTEGER NOT NULL REFERENCES equipo(id) ON DELETE RESTRICT,
            PRIMARY KEY (torneo_id, equipo_id)
        );

        CREATE TABLE IF NOT EXISTS partido_torneo (
            id            INTEGER PRIMARY KEY AUTOINCREMENT,
            torneo_id     INTEGER NOT NULL REFERENCES torneo(id) ON DELETE CASCADE,
            equipo1_id    INTEGER NOT NULL REFERENCES equipo(id) ON DELETE RESTRICT,
            equipo2_id    INTEGER NOT NULL REFERENCES equipo(id) ON DELETE RESTRICT,
            fecha         TEXT,
            goles_equipo1 INTEGER NOT NULL DEFAULT 0 CHECK (goles_equipo1 >= 0),
            goles_equipo2 INTEGER NOT NULL DEFAULT 0 CHECK (goles_equipo2 >= 0),
            estado        TEXT    NOT NULL DEFAULT 'Pendiente',
            fase          TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS equipo_historial (
            id                 INTEGER PRIMARY KEY AUTOINCREMENT,
            equipo_id          INTEGER NOT NULL REFERENCES equipo(id) ON DELETE CASCADE,
            torneo_id          INTEGER NOT NULL REFERENCES torneo(id) ON DELETE CASCADE,
            posicion_final     INTEGER NOT NULL DEFAULT 0,
            partidos_jugados   INTEGER NOT NULL DEFAULT 0,
            partidos_ganados   INTEGER NOT NULL DEFAULT 0,
            partidos_empatados INTEGER NOT NULL DEFAULT 0,
            partidos_perdidos  INTEGER NOT NULL DEFAULT 0,
            goles_favor        INTEGER NOT NULL DEFAULT 0,
            goles_contra       INTEGER NOT NULL DEFAULT 0,
            fecha_fin          TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS temporada (
            id           INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre       TEXT    NOT NULL,
            anio         INTEGER NOT NULL,
            fecha_inicio TEXT    NOT NULL,
            fecha_fin    TEXT    NOT NULL,
            descripcion  TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS torneo_temporada (
            temporada_id INTEGER NOT NULL REFERENCES temporada(id) ON DELETE CASCADE,
            torneo_id    INTEGER NOT NULL REFERENCES torneo(id) ON DELETE CASCADE,
            PRIMARY KEY (temporada_id, torneo_id)
        );

        CREATE INDEX IF NOT EXISTS idx_equipo_partido           ON equipo(partido_id);
        CREATE INDEX IF NOT EXISTS idx_torneo_equipo_fijo       ON torneo(equipo_fijo_id);
        CREATE INDEX IF NOT EXISTS idx_equipo_torneo_equipo     ON equipo_torneo(equipo_id);
        CREATE INDEX IF NOT EXISTS idx_partido_torneo_torneo    ON partido_torneo(torneo_id, estado);
        CREATE INDEX IF NOT EXISTS idx_partido_torneo_equipo1   ON partido_torneo(equipo1_id);
        CREATE INDEX IF NOT EXISTS idx_partido_torneo_equipo2   ON partido_torneo(equipo2_id);
        CREATE INDEX IF NOT EXISTS idx_equipo_historial_equipo  ON equipo_historial(equipo_id);
        CREATE INDEX IF NOT EXISTS idx_equipo_historial_torneo  ON equipo_historial(torneo_id);
        CREATE INDEX IF NOT EXISTS idx_torneo_temporada_torneo  ON torneo_temporada(torneo_id);

        """;
}
