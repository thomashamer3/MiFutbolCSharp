namespace MiFutbolC.Data.Esquemas;

/// <summary>
/// Química entre jugadores (analisis.c de MiFutbolC): lo que hizo cada compañero en un partido.
/// Mismas columnas que la base de MiFutbolC (sin las dos heredadas que siempre quedaban vacías),
/// con las restricciones de MiFutbolR (010_ola2_quimica.sql). El partido es obligatorio, así que
/// al borrarlo se borran sus estadísticas (CASCADE).
/// </summary>
public static class QuimicaSchema
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS quimica_jugador_estadistica (
            id                      INTEGER PRIMARY KEY AUTOINCREMENT,
            partido_id              INTEGER NOT NULL REFERENCES partido(id) ON DELETE CASCADE,
            jugador                 TEXT    NOT NULL,
            posicion                TEXT    NOT NULL DEFAULT '',
            goles                   INTEGER NOT NULL DEFAULT 0 CHECK (goles BETWEEN 0 AND 99),
            asistencias_al_usuario  INTEGER NOT NULL DEFAULT 0 CHECK (asistencias_al_usuario BETWEEN 0 AND 99),
            asistencias_del_usuario INTEGER NOT NULL DEFAULT 0 CHECK (asistencias_del_usuario BETWEEN 0 AND 99),
            rating                  INTEGER NOT NULL DEFAULT 1 CHECK (rating BETWEEN 1 AND 10),
            comentario              TEXT    NOT NULL DEFAULT ''
        );

        CREATE INDEX IF NOT EXISTS idx_quimica_partido ON quimica_jugador_estadistica(partido_id);
        """;

    /// <summary>
    /// La tabla que crea MiFutbolC tiene la FK sin CASCADE: sin este disparador no se podría borrar
    /// el partido. Va aparte porque necesita la tabla partido (la comparación de esquemas no la tiene).
    /// </summary>
    public const string Disparadores = """
        CREATE TRIGGER IF NOT EXISTS trg_quimica_borrar_con_partido
        BEFORE DELETE ON partido
        BEGIN
            DELETE FROM quimica_jugador_estadistica WHERE partido_id = OLD.id;
        END;
        """;
}
