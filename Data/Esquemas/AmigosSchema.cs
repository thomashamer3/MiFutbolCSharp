namespace MiFutbolC.Data.Esquemas;

/// <summary>
/// Ranking de amigos (opción 23), con la tabla de MiFutbolR más controles de rango.
/// El usuario no se guarda aquí: sus totales salen de la tabla partido.
/// </summary>
public static class AmigosSchema
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS amigo (
            id                INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre            TEXT    NOT NULL,
            posicion          TEXT    NOT NULL DEFAULT '',
            goles             INTEGER NOT NULL DEFAULT 0 CHECK (goles BETWEEN 0 AND 9999),
            asistencias       INTEGER NOT NULL DEFAULT 0 CHECK (asistencias BETWEEN 0 AND 9999),
            partidos          INTEGER NOT NULL DEFAULT 0 CHECK (partidos BETWEEN 0 AND 9999),
            mejor_rendimiento INTEGER NOT NULL DEFAULT 0 CHECK (mejor_rendimiento BETWEEN 0 AND 10),
            notas             TEXT    NOT NULL DEFAULT ''
        );
        """;
}
