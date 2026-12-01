namespace MiFutbolC.Data.Esquemas;

/// <summary>
/// Tablas de financiamiento (financiamiento.c de MiFutbolC). Montos en centavos
/// INTEGER, como partido.precio. El gasto en canchas no se guarda aquí: se deriva
/// de partido.precio para no duplicar datos.
/// </summary>
public static class FinanzasSchema
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS movimiento_financiero (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            fecha       TEXT    NOT NULL,
            tipo        INTEGER NOT NULL CHECK (tipo IN (0, 1)),
            categoria   INTEGER NOT NULL CHECK (categoria BETWEEN 0 AND 7),
            descripcion TEXT    NOT NULL,
            monto       INTEGER NOT NULL CHECK (monto >= 0),
            item        TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS presupuesto_mensual (
            id                INTEGER PRIMARY KEY AUTOINCREMENT,
            mes_anio          TEXT    NOT NULL UNIQUE,
            presupuesto_total INTEGER NOT NULL DEFAULT 0 CHECK (presupuesto_total >= 0),
            limite_gasto      INTEGER NOT NULL DEFAULT 0 CHECK (limite_gasto >= 0),
            alertas           INTEGER NOT NULL DEFAULT 1 CHECK (alertas IN (0, 1)),
            creado            TEXT    NOT NULL DEFAULT '',
            modificado        TEXT    NOT NULL DEFAULT ''
        );

        CREATE INDEX IF NOT EXISTS idx_movimiento_fecha     ON movimiento_financiero(fecha);
        CREATE INDEX IF NOT EXISTS idx_movimiento_tipo_cat  ON movimiento_financiero(tipo, categoria);
        """;
}
