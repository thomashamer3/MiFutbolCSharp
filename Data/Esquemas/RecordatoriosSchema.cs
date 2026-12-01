namespace MiFutbolC.Data.Esquemas;

/// <summary>
/// Tabla de recordatorios con el esquema de MiFutbolR (MiFutbolC los guarda en un JSON).
/// Fechas como texto: fecha y fecha_fin en yyyy-MM-dd, hora en HH:mm; vacío = sin valor.
/// </summary>
public static class RecordatoriosSchema
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS recordatorio (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            titulo TEXT NOT NULL,
            nota TEXT NOT NULL DEFAULT '',
            fecha TEXT NOT NULL,
            hora TEXT NOT NULL DEFAULT '',
            periodicidad INTEGER NOT NULL DEFAULT 0 CHECK (periodicidad BETWEEN 0 AND 3),
            fecha_fin TEXT NOT NULL DEFAULT '',
            tematica TEXT NOT NULL DEFAULT '',
            completado INTEGER NOT NULL DEFAULT 0 CHECK (completado IN (0, 1)),
            creado TEXT NOT NULL DEFAULT (datetime('now','localtime'))
        );
        CREATE INDEX IF NOT EXISTS idx_recordatorio_fecha ON recordatorio(fecha, hora);
        """;
}
