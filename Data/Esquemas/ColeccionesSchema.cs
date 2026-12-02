namespace MiFutbolC.Data.Esquemas;

/// <summary>
/// Colecciones e inventario, historial de equipamiento (con la tienda de la compra), tiendas y
/// referencias multimedia. Base: migraciones 008, 012 y 020 de MiFutbolR; dinero en centavos.
/// </summary>
public static class ColeccionesSchema
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS coleccion (
            id             INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre         TEXT    NOT NULL UNIQUE COLLATE NOCASE,
            descripcion    TEXT    NOT NULL DEFAULT '',
            fecha_creacion TEXT    NOT NULL DEFAULT (datetime('now', 'localtime'))
        );

        CREATE TABLE IF NOT EXISTS inventario_item (
            id           INTEGER PRIMARY KEY AUTOINCREMENT,
            tipo         INTEGER NOT NULL CHECK (tipo BETWEEN 1 AND 3),
            nombre       TEXT    NOT NULL DEFAULT '',
            estado       INTEGER NOT NULL DEFAULT 0 CHECK (estado IN (0, 1)),
            valor        INTEGER NOT NULL DEFAULT 0 CHECK (valor >= 0),
            fecha_compra TEXT    NOT NULL DEFAULT '',
            camiseta_id  INTEGER UNIQUE REFERENCES camiseta(id) ON DELETE SET NULL
        );

        CREATE TABLE IF NOT EXISTS coleccion_inventario (
            coleccion_id     INTEGER NOT NULL REFERENCES coleccion(id) ON DELETE CASCADE,
            inventario_id    INTEGER NOT NULL REFERENCES inventario_item(id) ON DELETE CASCADE,
            fecha_asociacion TEXT    NOT NULL DEFAULT (datetime('now', 'localtime')),
            PRIMARY KEY (coleccion_id, inventario_id)
        );

        CREATE TABLE IF NOT EXISTS tienda (
            id             INTEGER PRIMARY KEY AUTOINCREMENT,
            nombre         TEXT    NOT NULL,
            tipo           INTEGER NOT NULL DEFAULT 1 CHECK (tipo BETWEEN 1 AND 3),
            url            TEXT    NOT NULL DEFAULT '',
            direccion      TEXT    NOT NULL DEFAULT '',
            telefono       TEXT    NOT NULL DEFAULT '',
            whatsapp       TEXT    NOT NULL DEFAULT '',
            instagram      TEXT    NOT NULL DEFAULT '',
            email          TEXT    NOT NULL DEFAULT '',
            productos      INTEGER NOT NULL DEFAULT 0 CHECK (productos BETWEEN 0 AND 31),
            rango_precio   INTEGER NOT NULL DEFAULT 0 CHECK (rango_precio BETWEEN 0 AND 3),
            tiene_envio    INTEGER NOT NULL DEFAULT 0 CHECK (tiene_envio IN (0, 1)),
            mercadopago    INTEGER NOT NULL DEFAULT 0 CHECK (mercadopago IN (0, 1)),
            rating         INTEGER NOT NULL DEFAULT 0 CHECK (rating BETWEEN 0 AND 10),
            favorito       INTEGER NOT NULL DEFAULT 0 CHECK (favorito IN (0, 1)),
            notas          TEXT    NOT NULL DEFAULT '',
            fecha_agregado TEXT    NOT NULL DEFAULT (datetime('now', 'localtime'))
        );

        CREATE TABLE IF NOT EXISTS equipamiento_historial (
            id              INTEGER PRIMARY KEY AUTOINCREMENT,
            tipo            INTEGER NOT NULL CHECK (tipo BETWEEN 1 AND 6),
            marca           TEXT    NOT NULL DEFAULT '',
            modelo          TEXT    NOT NULL DEFAULT '',
            fecha_compra    TEXT    NOT NULL DEFAULT '',
            precio          INTEGER NOT NULL DEFAULT 0 CHECK (precio >= 0),
            partidos_usados INTEGER NOT NULL DEFAULT 0 CHECK (partidos_usados >= 0),
            estado_fisico   INTEGER NOT NULL DEFAULT 1 CHECK (estado_fisico BETWEEN 1 AND 5),
            rating          INTEGER NOT NULL DEFAULT 5 CHECK (rating BETWEEN 1 AND 10),
            notas           TEXT    NOT NULL DEFAULT '',
            activo          INTEGER NOT NULL DEFAULT 1 CHECK (activo IN (0, 1)),
            tienda_id       INTEGER REFERENCES tienda(id) ON DELETE SET NULL
        );

        CREATE TABLE IF NOT EXISTS media (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            tipo        INTEGER NOT NULL DEFAULT 1 CHECK (tipo BETWEEN 1 AND 4),
            titulo      TEXT    NOT NULL,
            url         TEXT    NOT NULL DEFAULT '',
            descripcion TEXT    NOT NULL DEFAULT '',
            fecha       TEXT    NOT NULL,
            partido_id  INTEGER REFERENCES partido(id)  ON DELETE SET NULL,
            camiseta_id INTEGER REFERENCES camiseta(id) ON DELETE SET NULL,
            cancha_id   INTEGER REFERENCES cancha(id)   ON DELETE SET NULL,
            botin_id    INTEGER REFERENCES botin(id)    ON DELETE SET NULL
        );

        CREATE INDEX IF NOT EXISTS idx_inventario_tipo           ON inventario_item(tipo);
        CREATE INDEX IF NOT EXISTS idx_coleccion_inventario_item ON coleccion_inventario(inventario_id);
        CREATE INDEX IF NOT EXISTS idx_tienda_nombre             ON tienda(nombre);
        CREATE INDEX IF NOT EXISTS idx_equipamiento_tienda       ON equipamiento_historial(tienda_id);
        CREATE INDEX IF NOT EXISTS idx_media_tipo                ON media(tipo);
        CREATE INDEX IF NOT EXISTS idx_media_partido             ON media(partido_id);
        CREATE INDEX IF NOT EXISTS idx_media_camiseta            ON media(camiseta_id);
        CREATE INDEX IF NOT EXISTS idx_media_cancha              ON media(cancha_id);
        CREATE INDEX IF NOT EXISTS idx_media_botin               ON media(botin_id);

        -- sqlite_sequence recuerda si la tabla ya tuvo filas: las colecciones borradas no reaparecen al iniciar.
        INSERT INTO coleccion (nombre, descripcion)
        SELECT column1, column2 FROM (VALUES
            ('Equipamiento actual', 'Ítems que usa actualmente.'),
            ('Histórico', 'Ítems de temporadas anteriores.'),
            ('Vendidos', 'Ítems vendidos o fuera del inventario activo.'))
        WHERE NOT EXISTS (SELECT 1 FROM sqlite_sequence WHERE name = 'coleccion');
        """;
}
