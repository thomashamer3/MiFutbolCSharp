namespace MiFutbolC.Data.Esquemas;

/// <summary>
/// Tablas de Bienestar (opción 14) y Carrera (opción 15), con los nombres y columnas de
/// MiFutbolR para que los datos se puedan importar. Fechas en yyyy-MM-dd; los textos de
/// opción se guardan como en MiFutbolC (sin tildes).
/// </summary>
public static class BienestarCarreraSchema
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS bienestar_habito (
            id             INTEGER PRIMARY KEY AUTOINCREMENT,
            fecha          TEXT    NOT NULL,
            dormi_bien     INTEGER NOT NULL DEFAULT 0 CHECK (dormi_bien IN (0, 1)),
            hidratacion    INTEGER NOT NULL DEFAULT 0 CHECK (hidratacion BETWEEN 0 AND 10),
            alcohol        INTEGER NOT NULL DEFAULT 0 CHECK (alcohol IN (0, 1)),
            estado_animico TEXT    NOT NULL DEFAULT '',
            nervios        INTEGER NOT NULL DEFAULT 0 CHECK (nervios BETWEEN 0 AND 10),
            confianza      INTEGER NOT NULL DEFAULT 0 CHECK (confianza BETWEEN 0 AND 10),
            motivacion     INTEGER NOT NULL DEFAULT 0 CHECK (motivacion BETWEEN 0 AND 10),
            notas          TEXT    NOT NULL DEFAULT '',
            tipo_diario    TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS bienestar_entrenamiento (
            id           INTEGER PRIMARY KEY AUTOINCREMENT,
            fecha        TEXT    NOT NULL,
            tipo         TEXT    NOT NULL,
            duracion_min INTEGER NOT NULL CHECK (duracion_min BETWEEN 1 AND 600),
            intensidad   INTEGER NOT NULL CHECK (intensidad BETWEEN 1 AND 10),
            omitido      INTEGER NOT NULL DEFAULT 0 CHECK (omitido IN (0, 1)),
            notas        TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS bienestar_comida (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            fecha       TEXT NOT NULL,
            tipo        TEXT NOT NULL,
            calidad     TEXT NOT NULL,
            descripcion TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS bienestar_dia_nutricional (
            id            INTEGER PRIMARY KEY AUTOINCREMENT,
            fecha         TEXT    NOT NULL UNIQUE,
            hidratacion   TEXT    NOT NULL,
            alcohol       INTEGER NOT NULL DEFAULT 0 CHECK (alcohol IN (0, 1)),
            peso_corporal REAL,
            notas         TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS bienestar_sesion_mental (
            id                 INTEGER PRIMARY KEY AUTOINCREMENT,
            fecha              TEXT    NOT NULL,
            tipo               TEXT    NOT NULL,
            momento            TEXT    NOT NULL DEFAULT 'N/A',
            partido_id         INTEGER REFERENCES partido(id) ON DELETE SET NULL,
            confianza          INTEGER NOT NULL DEFAULT 0 CHECK (confianza BETWEEN 0 AND 10),
            estres             INTEGER NOT NULL DEFAULT 0 CHECK (estres BETWEEN 0 AND 10),
            motivacion         INTEGER NOT NULL DEFAULT 0 CHECK (motivacion BETWEEN 0 AND 10),
            miedos             TEXT    NOT NULL DEFAULT '',
            presion            INTEGER NOT NULL DEFAULT 0 CHECK (presion BETWEEN 0 AND 10),
            concentracion      INTEGER NOT NULL DEFAULT 0 CHECK (concentracion BETWEEN 0 AND 10),
            pensamientos_clave TEXT    NOT NULL DEFAULT '',
            texto_libre        TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS bienestar_objetivo (
            id           INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre       TEXT NOT NULL,
            fecha_inicio TEXT NOT NULL,
            fecha_fin    TEXT NOT NULL,
            estado       TEXT NOT NULL DEFAULT 'Activo',
            notas        TEXT NOT NULL DEFAULT ''
        );

        CREATE INDEX IF NOT EXISTS idx_bienestar_habito_fecha        ON bienestar_habito(fecha);
        CREATE INDEX IF NOT EXISTS idx_bienestar_entrenamiento_fecha ON bienestar_entrenamiento(fecha);
        CREATE INDEX IF NOT EXISTS idx_bienestar_comida_fecha        ON bienestar_comida(fecha);
        CREATE INDEX IF NOT EXISTS idx_bienestar_mental_fecha        ON bienestar_sesion_mental(fecha);
        CREATE INDEX IF NOT EXISTS idx_bienestar_mental_partido      ON bienestar_sesion_mental(partido_id);

        CREATE TABLE IF NOT EXISTS carrera_identidad (
            id              INTEGER PRIMARY KEY CHECK (id = 1),
            nombre          TEXT    NOT NULL DEFAULT '',
            edad            INTEGER NOT NULL DEFAULT 0 CHECK (edad BETWEEN 0 AND 120),
            pie_habil       TEXT    NOT NULL DEFAULT '',
            posiciones      TEXT    NOT NULL DEFAULT '',
            altura_cm       REAL,
            peso_kg         REAL,
            estilo          TEXT    NOT NULL DEFAULT '',
            dorsal_favorito INTEGER NOT NULL DEFAULT 0 CHECK (dorsal_favorito BETWEEN 0 AND 99),
            objetivos       TEXT    NOT NULL DEFAULT '',
            historia        TEXT    NOT NULL DEFAULT '',
            updated_at      TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS carrera_partido_hito (
            id         INTEGER PRIMARY KEY AUTOINCREMENT,
            partido_id INTEGER NOT NULL UNIQUE REFERENCES partido(id) ON DELETE CASCADE,
            tipo_hito  TEXT    NOT NULL,
            nota       TEXT    NOT NULL DEFAULT '',
            created_at TEXT    NOT NULL DEFAULT (datetime('now','localtime'))
        );
        """;
}
