# MiFutbolC# — Blueprint para reescribir MiFutbolC en C# (.NET + WinForms)

> Documento generado a partir del análisis del código fuente de **MiFutbolC v4.5.1** (Octubre 2026).
> Objetivo: construir un nuevo proyecto **C# / Windows Forms / .NET** con el núcleo funcional de MiFutbolC.
> Alcance esencial: **CRUD de Camisetas, Partidos, Canchas, Botines y Lesiones**.
> El resto de MiFutbolC (torneos, estadísticas avanzadas, bienestar, finanzas, IA, sincronización, etc.) queda fuera de este alcance y se lista al final como evolución futura.

---

## 1. Resumen ejecutivo

MiFutbolC es una aplicación de escritorio **monousuario**, de consola en C, con toda la información en una única base **SQLite**. Su funcionamiento se puede reducir a:

1. Un **menú principal** con módulos.
2. Cada módulo tiene un **submenú CRUD**: Crear, Listar, Modificar, Eliminar, y acciones extra (activar/desactivar, imágenes, exportar).
3. Los datos se guardan en SQLite con **claves foráneas lógicas** entre:
   - `partido` → `cancha`, `camiseta`, `botin`
   - `lesion` → `camiseta`, `partido` (opcional)
4. Reglas de negocio importantes:
   - **Borrado lógico** (`activa = 0`) para camisetas, canchas y botines.
   - No se puede crear un partido sin al menos una **cancha activa** y una **camiseta activa**.
   - Al eliminar una cancha o camiseta con partidos asociados, se debe elegir entre **reasignar**, **borrar en cascada** o **retirar (inactivar)**.
   - Los botines usados en partidos **no se pueden eliminar**.
   - Los precios y costos se guardan en **centavos** (enteros).
   - Las fechas se guardan como texto ISO (`yyyy-MM-dd HH:mm`).
   - El partido calcula automáticamente la **franja horaria** (`dia`) y la **diferencia de gol**.

Para C# se recomienda conservar ese modelo, pero corrigiendo tres decisiones heredadas que complican el mantenimiento:

| Práctica original | Problema | Recomendación C# |
|---|---|---|
| IDs manuales que reutilizan huecos (`MIN(id+1)`) | Colisiones, lógica extra | `INTEGER PRIMARY KEY AUTOINCREMENT` |
| Renumerar IDs de partidos por fecha | Rompe referencias y enlaces externos | IDs estables; ordenar por fecha en consultas |
| Borrado físico + reglas manuales | Riesgo de huérfanos | Transacciones + `FOREIGN KEY ... ON DELETE` explícito |

---

## 2. Stack y arquitectura propuesta

### 2.1 Stack

- **.NET 8 LTS** (o .NET 9) — `net8.0-windows`.
- **Windows Forms** (`<UseWindowsForms>true</UseWindowsForms>`).
- **SQLite** con `Microsoft.Data.Sqlite` (ADO.NET). Es la opción más fiel al proyecto original y evita la complejidad de un ORM para 5 tablas.
- Opcional: **Dapper** para reducir código de mapeo, o **EF Core** si se prefiere Code First.
- **System.Text.Json** para configuración local (tema, último usuario, etc.) si no se quiere una tabla `settings`.
- Pruebas: **xUnit** + base de datos temporal en archivo o `:memory:`.

> No se necesita SQLite.Interop ni el `sqlite3.c` embebido del proyecto C: `Microsoft.Data.Sqlite` ya incluye el motor nativo.

### 2.2 Capas

```
MiFutbolC.WinForms
├── Program.cs
├── Forms/
│   ├── MainForm.cs
│   ├── Camisetas/
│   │   ├── CamisetaListForm.cs
│   │   └── CamisetaEditForm.cs
│   ├── Canchas/
│   ├── Botines/
│   ├── Partidos/
│   └── Lesiones/
├── Domain/
│   ├── Entities/
│   ├── Enums/
│   └── Rules/
├── Data/
│   ├── Database.cs
│   ├── Repositories/
│   └── Migrations/
├── Services/
│   ├── CamisetaService.cs
│   ├── CanchaService.cs
│   ├── BotinService.cs
│   ├── PartidoService.cs
│   └── LesionService.cs
└── Infrastructure/
    ├── AppPaths.cs
    ├── ImageStorage.cs
    └── Export/
```

Regla de dependencias:

```
Forms → Services → Repositories → Database
```

- Los **Forms** no escriben SQL.
- Los **Services** contienen las reglas de negocio (por ejemplo, qué hacer al borrar una cancha con partidos).
- Los **Repositories** solo ejecutan SQL parametrizado.

### 2.3 Patrón de UI

- `MainForm` con `MenuStrip` y navegación por paneles (o MDI).
- Cada módulo tiene:
  - **ListForm**: `DataGridView` + barra de herramientas + búsqueda + botones Nuevo/Editar/Eliminar/Activar/Exportar.
  - **EditForm**: formulario de alta/edición con `TabControl`, validación con `ErrorProvider` y botones Guardar/Cancelar.
- Diálogos de confirmación con `MessageBox`.
- Para conflictos de borrado, un formulario de decisión con 3 opciones (no un `MessageBox` de Sí/No).

---

## 3. Base de datos

### 3.1 Ubicación y configuración

Ruta original en Windows:

```
%LOCALAPPDATA%\MiFutbolC\data\mifutbolc.db
%LOCALAPPDATA%\MiFutbolC\data\mifutbolc.log
```

En C# se puede conservar esa ruta para permitir **migrar la base existente** sin convertir datos.

PRAGMAs que usa el original y conviene replicar:

```sql
PRAGMA journal_mode = WAL;
PRAGMA synchronous = NORMAL;
PRAGMA temp_store = MEMORY;
PRAGMA cache_size = -32768;      -- 32 MB
PRAGMA mmap_size = 268435456;    -- 256 MB
PRAGMA journal_size_limit = 4194304;
PRAGMA cache_spill = OFF;
PRAGMA foreign_keys = ON;        -- la conexión C# debe activarlo siempre
PRAGMA busy_timeout = 5000;
```

> `journal_mode = WAL` es persistente por base. Los demás PRAGMAs se aplican por conexión.

### 3.2 Convenciones

- **IDs**: `INTEGER PRIMARY KEY AUTOINCREMENT` (excepto migración exacta del original).
- **Booleanos**: `INTEGER 0/1` con `CHECK`.
- **Dinero**: `INTEGER` en centavos (`costo_centavos`, `precio_dia_centavos`, etc.).
- **Fechas**: `TEXT` ISO 8601.
  - Partido: `yyyy-MM-dd HH:mm`.
  - Lesión: `yyyy-MM-dd HH:mm:ss` o `yyyy-MM-dd` (el original usa la fecha/hora actual).
  - `mes_anio`: `yyyy-MM` derivado de la fecha del partido.
- **Textos**: `TEXT NOT NULL DEFAULT ''`; evitar `NULL` en campos de texto.
- **Borrado lógico**:
  - `camiseta.activa`
  - `cancha.activa`
  - `botin.activa`
- **Enums**: guardar el valor entero original para facilitar la migración; mostrar texto en la UI.

### 3.3 Esquema esencial recomendado

```sql
-- ============================================================
-- CAMISETAS
-- ============================================================
CREATE TABLE camiseta (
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

-- ============================================================
-- BOTINES
-- ============================================================
CREATE TABLE botin (
    id       INTEGER PRIMARY KEY AUTOINCREMENT,
    nombre   TEXT    NOT NULL,
    activa   INTEGER NOT NULL DEFAULT 1 CHECK (activa IN (0, 1)),
    sorteada INTEGER NOT NULL DEFAULT 0 CHECK (sorteada IN (0, 1))
);

-- ============================================================
-- CANCHAS
-- ============================================================
CREATE TABLE cancha (
    id                          INTEGER PRIMARY KEY AUTOINCREMENT,
    nombre                      TEXT    NOT NULL,
    telefono                    TEXT    NOT NULL DEFAULT '',
    direccion                   TEXT    NOT NULL DEFAULT '',
    localidad                   TEXT    NOT NULL DEFAULT '',
    tipo_cancha                 INTEGER NOT NULL DEFAULT 0,
    superficie                  INTEGER NOT NULL DEFAULT 0,
    techada_estado              INTEGER NOT NULL DEFAULT 2,  -- 1=Sí, 0=No, 2=No sé
    tiene_iluminacion           INTEGER NOT NULL DEFAULT 0 CHECK (tiene_iluminacion IN (0, 1)),
    horario_apertura_min        INTEGER NOT NULL DEFAULT -1,
    horario_cierre_min          INTEGER NOT NULL DEFAULT -1,
    precio_dia_centavos         INTEGER NOT NULL DEFAULT 0 CHECK (precio_dia_centavos >= 0),
    precio_noche_centavos       INTEGER NOT NULL DEFAULT 0 CHECK (precio_noche_centavos >= 0),
    tiene_vestuarios            INTEGER NOT NULL DEFAULT 0 CHECK (tiene_vestuarios IN (0, 1)),
    tiene_duchas                INTEGER NOT NULL DEFAULT 0 CHECK (tiene_duchas IN (0, 1)),
    tiene_buffet                INTEGER NOT NULL DEFAULT 0 CHECK (tiene_buffet IN (0, 1)),
    tiene_estacionamiento       INTEGER NOT NULL DEFAULT 0 CHECK (tiene_estacionamiento IN (0, 1)),
    cantidad_canchas            INTEGER NOT NULL DEFAULT 1 CHECK (cantidad_canchas >= 1),
    descripcion                 TEXT    NOT NULL DEFAULT '',
    imagen_ruta                 TEXT    NOT NULL DEFAULT '',
    activa                      INTEGER NOT NULL DEFAULT 1 CHECK (activa IN (0, 1))
);

-- ============================================================
-- PARTIDOS
-- ============================================================
CREATE TABLE partido (
    id                        INTEGER PRIMARY KEY AUTOINCREMENT,
    cancha_id                 INTEGER NOT NULL,
    camiseta_id               INTEGER NOT NULL,
    botin_id                  INTEGER,
    fecha_hora                TEXT    NOT NULL,           -- yyyy-MM-dd HH:mm
    mes_anio                  TEXT    NOT NULL DEFAULT '',-- yyyy-MM (derivado)
    goles                     INTEGER NOT NULL DEFAULT 0 CHECK (goles >= 0),
    asistencias               INTEGER NOT NULL DEFAULT 0 CHECK (asistencias >= 0),
    goles_detalle             TEXT    NOT NULL DEFAULT '',
    asistencias_detalle       TEXT    NOT NULL DEFAULT '',
    resultado                 INTEGER NOT NULL DEFAULT 0 CHECK (resultado IN (0, 1, 2, 3)),
    goles_equipo              INTEGER NOT NULL DEFAULT -1 CHECK (goles_equipo >= -1),
    goles_rival               INTEGER NOT NULL DEFAULT -1 CHECK (goles_rival >= -1),
    goles_en_contra           INTEGER NOT NULL DEFAULT 0 CHECK (goles_en_contra >= 0),
    diferencia_gol            INTEGER NOT NULL DEFAULT 0, -- con signo
    rendimiento_general       INTEGER NOT NULL DEFAULT 0 CHECK (rendimiento_general BETWEEN 0 AND 10),
    cansancio                 INTEGER NOT NULL DEFAULT 0 CHECK (cansancio BETWEEN 0 AND 10),
    estado_animo              INTEGER NOT NULL DEFAULT 0 CHECK (estado_animo BETWEEN 0 AND 10),
    comentario_personal       TEXT    NOT NULL DEFAULT '',
    clima                     INTEGER NOT NULL DEFAULT 0 CHECK (clima BETWEEN 0 AND 12),
    dia                       INTEGER NOT NULL DEFAULT 0 CHECK (dia BETWEEN 0 AND 6),
    precio                    INTEGER NOT NULL DEFAULT 0 CHECK (precio >= 0), -- entero; en C# usar centavos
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

-- ============================================================
-- LESIONES
-- ============================================================
CREATE TABLE lesion (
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

-- ============================================================
-- CONFIGURACIÓN (una sola fila, id = 1)
-- ============================================================
CREATE TABLE settings (
    id                   INTEGER PRIMARY KEY CHECK (id = 1),
    theme                INTEGER NOT NULL DEFAULT 0,
    language             INTEGER NOT NULL DEFAULT 0,
    mode                 INTEGER NOT NULL DEFAULT 0, -- 0=Simple, 1=Avanzado, 2=Personalizado
    text_size            INTEGER NOT NULL DEFAULT 1,
    image_viewer         TEXT    NOT NULL DEFAULT '',
    botin_predeterminado INTEGER NOT NULL DEFAULT 0
);

INSERT OR IGNORE INTO settings (id) VALUES (1);
```

> El original guarda además columnas opcionales que no son necesarias para el CRUD esencial: clima real (`temperatura_c`, `precip_mm`, `wind_kmh`, `weather_code`, `clima_json`, `apparent_temp_c`), `esfuerzo_percibido`, `condicion_cancha` (texto) y `arbitraje` (texto). Se pueden agregar en una migración posterior.

### 3.4 Índices

```sql
CREATE INDEX idx_camiseta_nombre        ON camiseta(nombre);
CREATE INDEX idx_camiseta_activa        ON camiseta(activa);
CREATE INDEX idx_cancha_nombre          ON cancha(nombre);
CREATE INDEX idx_cancha_activa          ON cancha(activa);
CREATE INDEX idx_botin_nombre           ON botin(nombre);
CREATE INDEX idx_botin_activa           ON botin(activa);

CREATE INDEX idx_partido_fecha_hora     ON partido(fecha_hora);
CREATE INDEX idx_partido_cancha_fecha   ON partido(cancha_id, fecha_hora);
CREATE INDEX idx_partido_camiseta_fecha ON partido(camiseta_id, fecha_hora);
CREATE INDEX idx_partido_botin          ON partido(botin_id);
CREATE INDEX idx_partido_resultado      ON partido(resultado);
CREATE INDEX idx_partido_tipo           ON partido(tipo_partido);
CREATE INDEX idx_partido_mes_anio       ON partido(mes_anio);

CREATE INDEX idx_lesion_camiseta_fecha  ON lesion(camiseta_id, fecha);
CREATE INDEX idx_lesion_partido         ON lesion(partido_id);
CREATE INDEX idx_lesion_estado          ON lesion(estado);
```

### 3.5 Migración desde la base original

La base original se puede abrir directamente. Puntos a revisar:

1. **IDs de partido renumerados**: el original renumera los IDs por fecha después de crear/borrar. Si se migra, conservar los IDs actuales y **no volver a renumerar**.
2. **Campos duplicados en `cancha`**: el original conserva columnas de texto (`tipo_cancha`, `superficie`, `techada_estado`, `precio_hora`, `horario`) además de los códigos. En C# usar solo los códigos y calcular el texto.
3. **Códigos múltiples de cancha**:
   - Tipo: valores simples `5`, `7`, `8`, `11`, `99`; combinaciones = `1000 + máscara de bits` (bit 0=F5, 1=F7, 2=F8, 3=F11, 4=Otro).
   - Superficie: `1`=Natural, `2`=Sintético, `3`=Cemento, `4`=Otra, `0`=No sé; combinaciones = `2000 + máscara`.
   - Se recomienda una tabla puente o un `[Flags]` enum en C#, pero para migrar se debe respetar la codificación.
4. **Botín predeterminado**: el original lo guarda en `settings.botin_predeterminado` (ID, no FK). En C# se puede mantener o crear una FK nullable.
5. **Imágenes**: se guarda la **ruta**, no el binario. Al migrar, copiar las imágenes a una carpeta estable.
6. **`partido.precio`**: es un entero sin decimales; si en la UI se muestra como dinero, definir si son pesos o centavos y ser consistente.
7. **Fechas**: verificar formato exacto antes de migrar; el original almacena `fecha_hora` como `yyyy-MM-dd HH:mm`.

---

## 4. Modelo de dominio en C#

### 4.1 Entidades

```csharp
namespace MiFutbolC.Domain.Entities;

public sealed class Camiseta
{
    public long Id { get; set; }
    public string Nombre { get; set; } = "";
    public string ColorPrincipal { get; set; } = "";
    public string ColorSecundario { get; set; } = "";
    public string Marca { get; set; } = "";
    public string Modelo { get; set; } = "";
    public string Temporada { get; set; } = "";
    public string EstadoFisico { get; set; } = "Nueva";
    public DateOnly? FechaCompra { get; set; }
    public int CostoCentavos { get; set; }
    public decimal Costo => CostoCentavos / 100m;
    public string Observaciones { get; set; } = "";
    public string Proveedor { get; set; } = "";
    public bool FueRegalo { get; set; }
    public string RegaloDe { get; set; } = "";
    public string ImagenRuta { get; set; } = "";
    public bool Activa { get; set; } = true;
}

public sealed class Botin
{
    public long Id { get; set; }
    public string Nombre { get; set; } = "";
    public bool Activa { get; set; } = true;
    public bool Sorteada { get; set; }
}

public sealed class Cancha
{
    public long Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Localidad { get; set; } = "";
    public int TipoCancha { get; set; }
    public int Superficie { get; set; }
    public int TechadaEstado { get; set; } = 2;
    public bool TieneIluminacion { get; set; }
    public int HorarioAperturaMin { get; set; } = -1;
    public int HorarioCierreMin { get; set; } = -1;
    public int PrecioDiaCentavos { get; set; }
    public int PrecioNocheCentavos { get; set; }
    public bool TieneVestuarios { get; set; }
    public bool TieneDuchas { get; set; }
    public bool TieneBuffet { get; set; }
    public bool TieneEstacionamiento { get; set; }
    public int CantidadCanchas { get; set; } = 1;
    public string Descripcion { get; set; } = "";
    public string ImagenRuta { get; set; } = "";
    public bool Activa { get; set; } = true;
}

public sealed class Partido
{
    public long Id { get; set; }
    public long CanchaId { get; set; }
    public long CamisetaId { get; set; }
    public long? BotinId { get; set; }
    public DateTime FechaHora { get; set; }
    public int Goles { get; set; }
    public int Asistencias { get; set; }
    public string GolesDetalle { get; set; } = "";
    public string AsistenciasDetalle { get; set; } = "";
    public ResultadoPartido Resultado { get; set; }
    public int GolesEquipo { get; set; } = -1;
    public int GolesRival { get; set; } = -1;
    public int GolesEnContra { get; set; }
    public int DiferenciaGol { get; set; }
    public int RendimientoGeneral { get; set; }
    public int Cansancio { get; set; }
    public int EstadoAnimo { get; set; }
    public string ComentarioPersonal { get; set; } = "";
    public Clima Clima { get; set; }
    public FranjaHoraria Dia { get; set; }
    public int Precio { get; set; } // centavos
    public TipoPartido TipoPartido { get; set; }
    public string RivalNombre { get; set; } = "";
    public string TipoRival { get; set; } = "";
    public string FormatoPartido { get; set; } = "";
    public string PosicionJugada { get; set; } = "";
    public int MinutosJugados { get; set; }
    public int Intensidad { get; set; }
    public EstadoCancha EstadoCancha { get; set; }
    public Tarjeta Tarjeta { get; set; } = Tarjeta.No;
    public DolorFisico DolorFisico { get; set; }
    public Arbitraje ArbitrajeScore { get; set; }
    public int RatingTecnico { get; set; }
    public int RatingFisico { get; set; }
    public int RatingMental { get; set; }
    public string LoMejor { get; set; } = "";
    public string QueMejorar { get; set; } = "";
    public string Tags { get; set; } = "";
    public string EventosClave { get; set; } = "";
    public AtajasteTodo AtajasteTodo { get; set; }
}

public sealed class Lesion
{
    public long Id { get; set; }
    public string Jugador { get; set; } = "";
    public string Tipo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public DateTime Fecha { get; set; }
    public long CamisetaId { get; set; }
    public EstadoLesion Estado { get; set; } = EstadoLesion.Activa;
    public long? PartidoId { get; set; }
}
```

### 4.2 Enums y catálogos

```csharp
public enum TipoPartido { Amistoso = 1, Torneo = 2, Entrenamiento = 3 }

public enum ResultadoPartido { NoDefinido = 0, Victoria = 1, Empate = 2, Derrota = 3 }

public enum Clima
{
    Despejado = 1, Nublado = 2, Lluvia = 3, Ventoso = 4,
    MuchoCalor = 5, MuchoFrio = 6, Frio = 7, Calor = 8,
    LloviznaLeve = 9, LluviaModerada = 10, LluviaFuerte = 11, CanchaInundada = 12
}

public enum FranjaHoraria
{
    Madrugada = 1, Manana = 2, Mediodia = 3, Tarde = 4, Atardecer = 5, Noche = 6
}

public enum EstadoCancha
{
    NoDefinido = 0, Excelente = 1, Buena = 2, Regular = 3, Mala = 4, Pesima = 5
}

public enum Tarjeta { No = 1, Amarilla = 2, Roja = 3 }

public enum DolorFisico { Ninguna = 0, Leve = 1, Moderada = 2, Fuerte = 3 }

public enum Arbitraje
{
    NoDefinido = 0, MuyMalo = 1, Regular = 2, Normal = 3, Bueno = 4, Excelente = 5
}

public enum AtajasteTodo { NoEspecificado = 0, Si = 1, No = 2 }

public enum EstadoLesion
{
    Activa, EnTratamiento, Mejorando, Recuperado, Recaida
}

public enum EstadoFisicoCamiseta
{
    Nueva, Buena, Desgastada, Rota, Otra
}

public enum TechadaEstado { No = 0, Si = 1, NoSe = 2 }

public enum TipoCancha
{
    NoEspecificado = 0,
    Futbol5 = 5,
    Futbol7 = 7,
    Futbol8 = 8,
    Futbol11 = 11,
    Otro = 99
}

public enum Superficie
{
    NoSe = 0,
    Natural = 1,
    Sintetico = 2,
    Cemento = 3,
    Otra = 4
}
```

### 4.3 Cálculos de dominio

```csharp
public static class PartidoRules
{
    // Regla original: la diferencia es positiva en victoria,
    // negativa en derrota y 0 en empate o entrenamiento.
    public static int CalcularDiferenciaGol(ResultadoPartido resultado, int diferenciaAbsoluta)
    {
        int valor = Math.Max(0, diferenciaAbsoluta);
        return resultado switch
        {
            ResultadoPartido.Victoria => valor,
            ResultadoPartido.Derrota  => -valor,
            _                         => 0
        };
    }

    // Regla original para Buenos Aires (sin conexión a internet).
    public static FranjaHoraria CalcularFranja(DateTime fecha)
    {
        int mes = fecha.Month;
        int tardeFin = mes is >= 4 and <= 8 ? 17 : mes is 3 or 9 or 10 ? 18 : 19;
        int atardecerFin = tardeFin + 2;

        if (fecha.Hour < 6)  return FranjaHoraria.Madrugada;
        if (fecha.Hour < 12) return FranjaHoraria.Manana;
        if (fecha.Hour < 15) return FranjaHoraria.Mediodia;
        if (fecha.Hour < tardeFin) return FranjaHoraria.Tarde;
        if (fecha.Hour < atardecerFin) return FranjaHoraria.Atardecer;
        return FranjaHoraria.Noche;
    }
}
```

---

## 5. Reglas de negocio y CRUD por módulo

### 5.1 Camisetas

**Modelo original:** nombre + datos opcionales de compra + imagen + activa.

#### Crear

Dos modos, igual que el original:

- **Simple:** solo `nombre` (texto libre, normalmente "Nombre y número").
- **Avanzado:** todos los campos.

Campos y validaciones:

| Campo | Tipo | Obligatorio | Regla |
|---|---|---|---|
| Nombre | texto | Sí | No vacío, máx. 50–100 |
| Color principal | texto | En avanzado | No vacío |
| Color secundario | texto | En avanzado | No vacío |
| Marca | texto | En avanzado | No vacío |
| Modelo | texto | En avanzado | No vacío |
| Temporada | texto | En avanzado | No vacío; ej. `2026` |
| Estado físico | catálogo | En avanzado | Nueva / Buena / Desgastada / Rota / Otra |
| Fecha de compra | fecha | En avanzado | Formato válido |
| Costo | dinero | En avanzado | ≥ 0; guardar en centavos |
| Observaciones | texto | No | Máx. 240 |
| Proveedor | texto | En avanzado | No vacío |
| Fue regalo | bool | No | Si es true, pedir "Regalo de" |
| Regalo de | texto | Condicional | Obligatorio si `fue_regalo` |
| Imagen | ruta | No | Copiar a carpeta de imágenes |

#### Listar

Columnas recomendadas:

`ID | Nombre | Marca | Temporada | Estado físico | Activa | Partidos | Goles | Victorias`

El original muestra estadísticas de uso por camiseta (partidos jugados, goles, victorias). Se pueden calcular con `LEFT JOIN partido` y `SUM(CASE WHEN ...)`.

#### Modificar

- Edición completa o por campo.
- Al cambiar `activa`, refrescar el listado.
- Si se cambia la imagen, conservar la anterior o borrarla según preferencia (el original guarda una ruta).

#### Eliminar

Regla original:

1. Si la camiseta no tiene partidos → confirmar y `DELETE`.
2. Si tiene partidos → ofrecer:
   - **Reasignar** esos partidos a otra camiseta y eliminar la actual.
   - **Eliminar la camiseta y todos los partidos asociados** (cascada, con confirmación fuerte).
   - **Retirar** la camiseta (`activa = 0`) y conservar historial.
   - Cancelar.

> En C# implementar todo dentro de una **transacción**. La opción 2 debe borrar también datos dependientes de esos partidos (lesiones, finanzas, medios) o impedir la operación si no se migraron esos módulos.

#### Acciones extra

- **Reactivar/Desactivar** (`activa`).
- **Sortear** camiseta (opcional; el original marca `sorteada`).
- **Cargar/ver imagen** (ruta, no BLOB).

---

### 5.2 Canchas

**Modelo original:** datos de contacto, ubicación, tipo, superficie, servicios, horarios y precios.

#### Crear

Dos modos:

- **Simple:** nombre + dirección.
- **Completo:** todos los campos.

Campos y validaciones:

| Campo | Tipo | Obligatorio | Regla |
|---|---|---|---|
| Nombre | texto | Sí | No vacío |
| Teléfono | texto | En completo | No vacío y debe contener al menos un dígito |
| Dirección | texto | Sí | No vacío |
| Localidad/Zona | texto | En completo | No vacío |
| Tipo de cancha | catálogo múltiple | En completo | 5, 7, 8, 11, 99; puede combinar |
| Superficie | catálogo múltiple | En completo | Natural, Sintético, Cemento, Otra, No sé |
| Techada | catálogo | En completo | Sí / No / No sé |
| Iluminación | bool | En completo | — |
| Horario apertura/cierre | hora | En completo | `HH:mm`; apertura < cierre |
| Precio día | dinero | En completo | ≥ 0; centavos |
| Precio noche | dinero | En completo | ≥ 0; centavos |
| Vestuarios, duchas, buffet, estacionamiento | bool | En completo | — |
| Cantidad de canchas | entero | En completo | ≥ 1 |
| Descripción | texto | No | Máx. 200 |
| Imagen | ruta | No | Opcional |

Codificación heredada de los catálogos múltiples:

```
Tipo:      5 / 7 / 8 / 11 / 99
Combo:     1000 + máscara (bit 0=F5, 1=F7, 2=F8, 3=F11, 4=Otro)
Superficie: 1 / 2 / 3 / 4 / 0(No sé)
Combo:     2000 + máscara (bit 0=Natural, 1=Sintético, 2=Cemento, 3=Otra)
```

Para un proyecto nuevo se recomienda **no** repetir la máscara: usar una tabla puente `cancha_tipo` o un `[Flags] enum` serializado. Si se migra la base, incluir un conversor.

#### Listar

Columnas recomendadas:

`ID | Nombre | Localidad | Tipo | Superficie | Techada | Precio día | Precio noche | Activa | Partidos`

Acciones: filtrar por activa/inactiva, buscar por nombre/localidad, ver información completa.

#### Modificar

- Edición completa o por grupos (datos, servicios, precios, horarios).
- Validar que los horarios y precios sean coherentes.
- Al desactivar, no debe aparecer en el combo de partidos nuevos.

#### Eliminar

Misma regla que camisetas:

1. Sin partidos → eliminar con confirmación.
2. Con partidos → elegir:
   - Reasignar partidos a otra cancha y eliminar.
   - Eliminar cancha y todos sus partidos (cascada).
   - Retirar (inactivar) y conservar historial.
   - Cancelar.

#### Acciones extra

- Reactivar/Desactivar.
- Ver información (incluye cantidad de partidos y uso).
- Exportar información (CSV/HTML en el original).
- Imagen.

---

### 5.3 Botines

**Modelo original:** entidad mínima.

| Campo | Tipo | Obligatorio | Regla |
|---|---|---|---|
| Nombre | texto | Sí | No vacío |
| Activa | bool | Sí | Default `1` |
| Sorteada | bool | No | Default `0` |

#### Reglas

- Se puede **fijar un botín predeterminado**; el original lo guarda en `settings.botin_predeterminado`.
- **No se puede eliminar** un botín asociado a partidos. Mensaje: "El botín está asociado a N partido(s). No se puede eliminar."
- Al eliminar el botín predeterminado, limpiar `settings.botin_predeterminado = 0`.
- Permitir **reactivar/desactivar**.
- En el esquema, `partido.botin_id` es **nullable**. El flujo original, en la práctica, auto-selecciona el botín predeterminado o el único activo; si no hay ninguno, obliga a crear uno. En C# se puede conservar esa comodidad o permitir explícitamente "(Sin botín)".

#### Listar

`ID | Nombre | Activa | Predeterminado | Veces usado`

#### Acciones extra

- Sortear botín.
- Cargar/ver imagen (opcional).
- Ver información.

---

### 5.4 Partidos

Es el módulo central. Un partido relaciona **cancha + camiseta + botín (opcional)** y guarda métricas personales.

#### Prerrequisitos

Antes de abrir el formulario de alta:

- Debe existir al menos **una cancha activa**.
- Debe existir al menos **una camiseta activa**.
- El botín es nullable en el modelo, pero el flujo original obliga a elegir o crear uno si no hay predeterminado ni único activo. Definir en C# si se permite "(Sin botín)".

Si falta alguno, mostrar un mensaje claro y ofrecer crear la entidad faltante.

#### Modos de alta

| Modo | Código | Descripción |
|---|---|---|
| Amistoso | 1 | Partido informal con rival, resultado y métricas básicas |
| Torneo | 2 | Partido formal con marcador global, rival, ratings y notas |
| Entrenamiento | 3 | Sin rival ni resultado; registra cargas y notas |

#### Campos base (todos los modos)

| Campo | Tipo | Obligatorio | Regla |
|---|---|---|---|
| Cancha | FK | Sí | Debe existir y estar activa |
| Estado de cancha | catálogo | Sí | 1–5 |
| Formato | catálogo | Sí | Fútbol 5/7/8/11 |
| Fecha y hora | datetime | Sí | Formato válido; calcula `dia` |
| Goles | entero | Sí | ≥ 0 |
| Detalle de goles | texto | No | Opcional; el original permite cargar tipos |
| Asistencias | entero | Sí | ≥ 0 |
| Detalle de asistencias | texto | No | Opcional |
| Goles en contra | entero | Sí | ≥ 0 |
| Resultado | catálogo | Sí (no entrenamiento) | Victoria / Empate / Derrota |
| Diferencia de gol | entero | Calculado | Con signo según resultado |
| Camiseta | FK | Sí | Activa |
| Botín | FK | No | Activo |
| Rendimiento general | entero | Sí | 1–10 |
| Cansancio | entero | Sí | 1–10 |
| Estado de ánimo | entero | Sí | 1–10 |
| Comentario personal | texto | No | Máx. 256 |
| Clima percibido | catálogo | Sí | 1–12 |
| Precio | entero | Sí | ≥ 0; si > 0 genera transacción financiera en el original |
| Atajaste todo el partido | catálogo | Sí | 0=No especificado, 1=Sí, 2=No |

#### Campos formales (Torneo y Entrenamiento)

| Campo | Tipo | Regla |
|---|---|---|
| Rival | texto | Obligatorio en Torneo |
| Tipo de rival | catálogo/texto | Amistoso / Torneo / Entrenamiento / Otro |
| Marcador global: goles equipo | entero | ≥ 0 |
| Marcador global: goles rival | entero | ≥ 0 |
| Posición jugada | texto | No vacío |
| Minutos jugados | entero | 0–180 |
| Intensidad | entero | 1–10 |
| Dolor/molestia física | catálogo | 0–3 |
| Tarjeta | catálogo | No / Amarilla / Roja |
| Arbitraje | catálogo | 1–5 |
| Rating técnico | entero | 1–10 |
| Rating físico | entero | 1–10 |
| Rating mental | entero | 1–10 |
| Lo mejor | texto | Se guarda "(sin registro)" si está vacío |
| Qué mejorar | texto | Se guarda "(sin registro)" si está vacío |
| Tags | texto | Separados por coma |
| Eventos clave | texto | Se guarda "(sin eventos)" si está vacío |

> En Entrenamiento no se pide rival ni resultado; sí posición, minutos, intensidad, dolor, tarjeta, goles en contra, notas y ratings.

#### Cálculo del `dia`

El original calcula la franja según la hora y el mes (Buenos Aires):

| Franja | Horas |
|---|---|
| Madrugada (1) | 00:00–05:59 |
| Mañana (2) | 06:00–11:59 |
| Mediodía (3) | 12:00–14:59 |
| Tarde (4) | 15:00 hasta `tardeFin` |
| Atardecer (5) | `tardeFin` hasta `atardecerFin` |
| Noche (6) | resto |

Donde:

- Abr–Ago: `tardeFin = 17`, `atardecerFin = 19`.
- Mar, Sep, Oct: `tardeFin = 18`, `atardecerFin = 20`.
- Nov–Feb: `tardeFin = 19`, `atardecerFin = 21`.

> El original también permite modificar `dia` manualmente. En C# se puede dejar calculado automáticamente o exponer un override explícito.

#### Listar

El original tiene listado paginado con filtros. Para WinForms:

- `DataGridView` con columnas:
  `ID | Tipo | Fecha | Cancha | Rival | Goles | Asistencias | Resultado | Camiseta | Botín | Rendimiento | Precio`
- Filtros: tipo, resultado, cancha, camiseta, rango de fechas, clima, tags.
- Orden por fecha ascendente/descendente.
- Búsqueda por ID.
- Paginación configurable (o carga virtual si el volumen es alto).

#### Modificar

El original permite modificar **campo por campo**:

`Cancha | Fecha y hora | Goles | Asistencias | Resultado | Diferencia de gol | Camiseta | Clima | Día | Comentario | Precio | Rendimiento y estado | Detalle ampliado | Atajaste todo | Modificar todo`

En C# se puede simplificar con un formulario de edición por pestañas y guardar todo junto. Si se conserva la edición por campo, cada acción debe ser transaccional y refrescar el listado.

#### Eliminar

- Confirmar.
- `DELETE FROM partido WHERE id = ?`.
- En el original además se **renumeran** los IDs por fecha. **No replicar**: los IDs deben ser estables.
- Si se implementaron finanzas/lesiones, decidir:
  - `ON DELETE SET NULL` para `lesion.partido_id`.
  - Borrar la transacción financiera asociada o bloquear el borrado.
  - Borrar medios/hitos asociados.

#### Acciones extra (opcionales)

- Favoritos, tags, "último partido", simulador con equipos, clima histórico. No son esenciales para el MVP.

---

### 5.5 Lesiones

**Modelo original:** lesión asociada a una camiseta (jugador) y opcionalmente a un partido.

#### Crear

| Campo | Tipo | Obligatorio | Regla |
|---|---|---|---|
| Tipo | texto | Sí | No vacío |
| Descripción | texto | Sí | No vacío |
| Camiseta | FK | Sí | Debe existir |
| Partido | FK | No | Si se asocia, debe existir |
| Estado | catálogo | Sí | Default `ACTIVA` |
| Fecha | datetime | Automática | Fecha/hora actual |
| Jugador | texto | Automático | Usuario actual o "Usuario Desconocido" |

Estados:

| Código | Estado | Significado |
|---|---|---|
| 1 | ACTIVA | Lesión reciente, jugador no apto |
| 2 | EN TRATAMIENTO | En rehabilitación |
| 3 | MEJORANDO | Evolución positiva |
| 4 | RECUPERADO | Alta médica |
| 5 | RECAIDA | Vuelve la lesión |

#### Listar

`ID | Jugador | Tipo | Descripción | Fecha | Camiseta | Estado | Partido | Cancha`

El original hace `LEFT JOIN` a camiseta, partido y cancha para mostrar nombres.

#### Modificar

Permite cambiar: tipo, descripción, fecha, camiseta, partido, estado.

#### Eliminar

- Confirmar y `DELETE`.
- No hay regla de cascada especial en el original.

#### Acciones extra

- Estadísticas de lesiones (por tipo, estado, duración).
- "Actualizar estados" (por ejemplo, marcar recuperadas).
- Comparar diferencias entre lesiones (fechas, duración).

---

## 6. Pantallas WinForms

### 6.1 MainForm

- `MenuStrip`:
  - **Archivo**: Salir.
  - **Catálogos**: Camisetas, Canchas, Botines.
  - **Juego**: Partidos, Lesiones.
  - **Ayuda**: Acerca de.
- Barra de estado con base de datos activa y usuario.
- Opcional: dashboard con contadores (camisetas activas, canchas activas, partidos del mes, lesiones activas).

### 6.2 Patrón ListForm

```
┌─────────────────────────────────────────────────────────────┐
│ [Nuevo] [Editar] [Eliminar] [Activar/Desactivar] [Exportar] │
│ Buscar: [____________________]  Filtro: [Todos ▾]           │
├─────────────────────────────────────────────────────────────┤
│ DataGridView                                                │
│ ID | Nombre | ... | Estado                                  │
│                                                             │
├─────────────────────────────────────────────────────────────┤
│ Estado: 12 registros                                        │
└─────────────────────────────────────────────────────────────┘
```

- Doble clic en fila = editar.
- `Delete` = eliminar con confirmación.
- `Ctrl+N` = nuevo.
- Los formularios de lista deben **recargar** después de cada operación.

### 6.3 Patrón EditForm

- `TabControl` para agrupar campos:
  - **Datos generales**.
  - **Compra / características** (camiseta).
  - **Servicios / horarios / precios** (cancha).
  - **Contexto / métricas / notas** (partido).
- `ErrorProvider` para validación.
- `ComboBox` con `DataSource` y `DisplayMember`/`ValueMember` para enums y FKs.
- Botones **Guardar** y **Cancelar**; `AcceptButton`/`CancelButton`.
- En edición, cargar el registro por ID y no confiar en valores de la grilla.

### 6.4 Combos dependientes

- **Partido**:
  - Cancha: solo activas.
  - Camiseta: solo activas.
  - Botín: solo activos + opción "(Sin botín)".
- **Lesión**:
  - Camiseta: todas (o activas; el original lista todas).
  - Partido: opcional, con "(Sin partido)".
- Al cambiar el tipo de partido a **Entrenamiento**, deshabilitar/ocultar rival y resultado, y ajustar validaciones.
- El original permite crear una cancha, camiseta o botín **al vuelo** desde el flujo de partido. En C# se puede abrir el formulario de alta en un diálogo modal y recargar el combo al volver.

### 6.5 Diálogo de borrado con conflictos

Para cancha/camiseta con partidos asociados:

```
La cancha "Complejo Norte" está asociada a 12 partidos.

¿Qué desea hacer?
( ) Reasignar los partidos a otra cancha y eliminar esta.
( ) Eliminar la cancha y TODOS los partidos asociados.
( ) Retirar la cancha (inactivar) y conservar el historial.
( ) Cancelar
```

- Opción 1: pedir la cancha destino (activa, distinta).
- Opción 2: confirmación adicional escribiendo `ELIMINAR` o marcando un check.
- Opción 3: `UPDATE cancha SET activa = 0`.

---

## 7. Validaciones y mensajes

### 7.1 Reglas transversales

- **Texto obligatorio**: `string.IsNullOrWhiteSpace`.
- **Longitudes**: definir en el dominio y reflejar en `MaxLength` de los controles.
- **Enteros**: `int.TryParse` + rango.
- **Decimales/dinero**: `decimal.TryParse` con cultura local; convertir a centavos con `Math.Round(valor * 100)`.
- **Fechas**: `DateTime.TryParse` o `DateOnly.TryParse`; mostrar `dd/MM/yyyy`.
- **FK**: validar existencia y estado activo antes de guardar.
- **Duplicados**: el original no impone unicidad en nombres; se puede advertir pero no bloquear.
- **Confirmaciones**: toda operación destructiva requiere confirmación.
- **Errores de SQLite**: capturar `SqliteException`, mostrar mensaje amigable y registrar en log.

### 7.2 Mensajes sugeridos

| Situación | Mensaje |
|---|---|
| Campo vacío | "Este campo es obligatorio." |
| Rango inválido | "Ingrese un valor entre {min} y {max}." |
| Cancha inactiva | "La cancha seleccionada está inactiva." |
| Sin canchas activas | "No hay canchas activas. Cree o reactive una cancha para continuar." |
| Sin camisetas activas | "No hay camisetas activas. Cree o reactive una camiseta para continuar." |
| Botín en uso | "El botín está asociado a {n} partido(s) y no se puede eliminar." |
| Borrado exitoso | "Registro eliminado correctamente." |
| Error de guardado | "No se pudo guardar. Intente nuevamente." |

---

## 8. Ejemplos de implementación

### 8.1 Conexión y PRAGMAs

```csharp
using Microsoft.Data.Sqlite;

namespace MiFutbolC.Data;

public sealed class Database
{
    private readonly string _connectionString;

    public Database(string dbPath)
    {
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true
        }.ToString();
    }

    public async Task<SqliteConnection> OpenAsync(CancellationToken ct = default)
    {
        var cn = new SqliteConnection(_connectionString);
        await cn.OpenAsync(ct);

        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            PRAGMA journal_mode = WAL;
            PRAGMA synchronous = NORMAL;
            PRAGMA temp_store = MEMORY;
            PRAGMA cache_size = -32768;
            PRAGMA busy_timeout = 5000;
            PRAGMA foreign_keys = ON;
            """;
        await cmd.ExecuteNonQueryAsync(ct);

        return cn;
    }
}
```

### 8.2 Repositorio de camisetas

```csharp
using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;

namespace MiFutbolC.Data.Repositories;

public sealed class CamisetaRepository
{
    private readonly Database _db;

    public CamisetaRepository(Database db) => _db = db;

    public async Task<List<Camiseta>> GetAllAsync(
        bool incluirInactivas = false, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, nombre, color_principal, color_secundario, marca, modelo,
                   temporada, estado_fisico, fecha_compra, costo_centavos,
                   observaciones, proveedor, fue_regalo, regalo_de, imagen_ruta, activa
            FROM camiseta
            WHERE ($todas = 1 OR COALESCE(activa, 1) = 1)
            ORDER BY nombre;
            """;
        cmd.Parameters.AddWithValue("$todas", incluirInactivas ? 1 : 0);

        var lista = new List<Camiseta>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(Map(reader));
        }
        return lista;
    }

    public async Task<long> InsertAsync(Camiseta c, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO camiseta
                (nombre, color_principal, color_secundario, marca, modelo, temporada,
                 estado_fisico, fecha_compra, costo_centavos, observaciones, proveedor,
                 fue_regalo, regalo_de, imagen_ruta, activa)
            VALUES
                ($nombre, $color1, $color2, $marca, $modelo, $temporada,
                 $estado, $fechaCompra, $costo, $obs, $proveedor,
                 $regalo, $regaloDe, $imagen, 1);
            SELECT last_insert_rowid();
            """;
        AddParams(cmd, c);

        return (long)(await cmd.ExecuteScalarAsync(ct))!;
    }

    public async Task UpdateAsync(Camiseta c, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            UPDATE camiseta SET
                nombre = $nombre,
                color_principal = $color1,
                color_secundario = $color2,
                marca = $marca,
                modelo = $modelo,
                temporada = $temporada,
                estado_fisico = $estado,
                fecha_compra = $fechaCompra,
                costo_centavos = $costo,
                observaciones = $obs,
                proveedor = $proveedor,
                fue_regalo = $regalo,
                regalo_de = $regaloDe,
                imagen_ruta = $imagen
            WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", c.Id);
        AddParams(cmd, c);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> CountPartidosAsync(long camisetaId, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM partido WHERE camiseta_id = $id;";
        cmd.Parameters.AddWithValue("$id", camisetaId);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task SetActivaAsync(long id, bool activa, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "UPDATE camiseta SET activa = $activa WHERE id = $id;";
        cmd.Parameters.AddWithValue("$activa", activa ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static void AddParams(SqliteCommand cmd, Camiseta c)
    {
        cmd.Parameters.AddWithValue("$nombre", c.Nombre.Trim());
        cmd.Parameters.AddWithValue("$color1", c.ColorPrincipal.Trim());
        cmd.Parameters.AddWithValue("$color2", c.ColorSecundario.Trim());
        cmd.Parameters.AddWithValue("$marca", c.Marca.Trim());
        cmd.Parameters.AddWithValue("$modelo", c.Modelo.Trim());
        cmd.Parameters.AddWithValue("$temporada", c.Temporada.Trim());
        cmd.Parameters.AddWithValue("$estado", c.EstadoFisico);
        cmd.Parameters.AddWithValue("$fechaCompra",
            c.FechaCompra?.ToString("yyyy-MM-dd") ?? "");
        cmd.Parameters.AddWithValue("$costo", c.CostoCentavos);
        cmd.Parameters.AddWithValue("$obs", c.Observaciones.Trim());
        cmd.Parameters.AddWithValue("$proveedor", c.Proveedor.Trim());
        cmd.Parameters.AddWithValue("$regalo", c.FueRegalo ? 1 : 0);
        cmd.Parameters.AddWithValue("$regaloDe", c.RegaloDe.Trim());
        cmd.Parameters.AddWithValue("$imagen", c.ImagenRuta);
    }

    private static Camiseta Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Nombre = Text(r, 1),
        ColorPrincipal = Text(r, 2),
        ColorSecundario = Text(r, 3),
        Marca = Text(r, 4),
        Modelo = Text(r, 5),
        Temporada = Text(r, 6),
        EstadoFisico = Text(r, 7),
        FechaCompra = DateOnly.TryParse(Text(r, 8), out var f) ? f : null,
        CostoCentavos = r.IsDBNull(9) ? 0 : r.GetInt32(9),
        Observaciones = Text(r, 10),
        Proveedor = Text(r, 11),
        FueRegalo = !r.IsDBNull(12) && r.GetInt32(12) == 1,
        RegaloDe = Text(r, 13),
        ImagenRuta = Text(r, 14),
        Activa = r.IsDBNull(15) || r.GetInt32(15) == 1
    };

    private static string Text(SqliteDataReader r, int i)
        => r.IsDBNull(i) ? "" : r.GetString(i);
}
```

### 8.3 Borrado transaccional con reasignación

```csharp
// Dentro de CamisetaRepository (reutiliza el campo _db)
public async Task ReasignarYEliminarAsync(
    long camisetaOrigenId, long camisetaDestinoId, CancellationToken ct = default)
{
    await using var cn = await _db.OpenAsync(ct);
    await using var tx = (SqliteTransaction)await cn.BeginTransactionAsync(ct);

    await using (var update = cn.CreateCommand())
    {
        update.Transaction = tx;
        update.CommandText =
            "UPDATE partido SET camiseta_id = $destino WHERE camiseta_id = $origen;";
        update.Parameters.AddWithValue("$destino", camisetaDestinoId);
        update.Parameters.AddWithValue("$origen", camisetaOrigenId);
        await update.ExecuteNonQueryAsync(ct);
    }

    await using (var delete = cn.CreateCommand())
    {
        delete.Transaction = tx;
        delete.CommandText = "DELETE FROM camiseta WHERE id = $id;";
        delete.Parameters.AddWithValue("$id", camisetaOrigenId);
        await delete.ExecuteNonQueryAsync(ct);
    }

    await tx.CommitAsync(ct);
}
```

### 8.4 Validación en el formulario

```csharp
private bool Validar(out string error)
{
    error = "";

    if (string.IsNullOrWhiteSpace(txtNombre.Text))
    {
        error = "El nombre es obligatorio.";
        txtNombre.Focus();
        return false;
    }

    if (!int.TryParse(txtCosto.Text, out int costo) || costo < 0)
    {
        error = "El costo debe ser un número mayor o igual a 0.";
        txtCosto.Focus();
        return false;
    }

    if (chkRegalo.Checked && string.IsNullOrWhiteSpace(txtRegaloDe.Text))
    {
        error = "Indique de quién fue el regalo.";
        txtRegaloDe.Focus();
        return false;
    }

    return true;
}
```

### 8.5 Cargar combos de partido

```csharp
private async Task CargarCombosAsync()
{
    var canchas = await _canchaRepo.GetActivasAsync();
    cboCancha.DataSource = canchas;
    cboCancha.DisplayMember = nameof(Cancha.Nombre);
    cboCancha.ValueMember = nameof(Cancha.Id);

    var camisetas = await _camisetaRepo.GetActivasAsync();
    cboCamiseta.DataSource = camisetas;
    cboCamiseta.DisplayMember = nameof(Camiseta.Nombre);
    cboCamiseta.ValueMember = nameof(Camiseta.Id);

    var botines = await _botinRepo.GetActivosAsync();
    botines.Insert(0, new Botin { Id = 0, Nombre = "(Sin botín)" });
    cboBotin.DataSource = botines;
    cboBotin.DisplayMember = nameof(Botin.Nombre);
    cboBotin.ValueMember = nameof(Botin.Id);
}
```

---

## 9. Plan de implementación por fases

### Fase 0 — Base del proyecto

- Crear solución WinForms .NET 8.
- Configurar `Microsoft.Data.Sqlite`.
- Implementar `Database`, `AppPaths`, migración inicial y `settings`.
- `MainForm` con menú vacío.

### Fase 1 — Catálogos simples

1. **Botines** (CRUD + activar/desactivar + predeterminado).
2. **Camisetas** (CRUD simple/avanzado + activar/desactivar + reglas de borrado).
3. **Canchas** (CRUD simple/completo + activar/desactivar + reglas de borrado).

### Fase 2 — Partidos

1. Listado con filtros y paginación.
2. Alta en modo Amistoso.
3. Edición y borrado.
4. Modo Torneo y Entrenamiento.
5. Cálculo de `dia`, `diferencia_gol` y `mes_anio`.
6. Validación de prerrequisitos.

### Fase 3 — Lesiones

1. CRUD.
2. Asociación opcional a partido.
3. Catálogo de estados.
4. Filtros por estado/camiseta.

### Fase 4 — Calidad

- Pruebas unitarias de reglas (diferencia de gol, franja horaria, validaciones).
- Pruebas de integración de repositorios con SQLite temporal.
- Manejo de errores y log.
- Exportación CSV/HTML (opcional).
- Copias de seguridad (opcional).

### Fase 5 — Evolución

- Estadísticas y reportes.
- Imágenes y visor.
- Importación/exportación JSON.
- Finanzas, torneos, temporadas, bienestar, etc.

---

## 10. Checklist de aceptación del MVP

### Camisetas

- [ ] Crear en modo simple (solo nombre).
- [ ] Crear en modo avanzado con todos los campos.
- [ ] Listar con estado activa/inactiva.
- [ ] Editar todos los campos.
- [ ] Desactivar y reactivar.
- [ ] Eliminar sin partidos.
- [ ] Eliminar con partidos: reasignar, cascada y retirar.
- [ ] Validar nombre obligatorio.
- [ ] Guardar costo en centavos.

### Canchas

- [ ] Crear en modo simple (nombre + dirección).
- [ ] Crear en modo completo con servicios, horarios y precios.
- [ ] Codificar tipo/superficie simples y múltiples.
- [ ] Listar con estado y tipo.
- [ ] Editar.
- [ ] Desactivar y reactivar.
- [ ] Eliminar sin partidos.
- [ ] Eliminar con partidos: reasignar, cascada y retirar.
- [ ] Validar teléfono con al menos un dígito.
- [ ] Validar apertura < cierre.

### Botines

- [ ] Crear con nombre obligatorio.
- [ ] Listar con estado y predeterminado.
- [ ] Editar.
- [ ] Desactivar y reactivar.
- [ ] Fijar predeterminado.
- [ ] Bloquear eliminación si está en partidos.
- [ ] Limpiar predeterminado al eliminar.

### Partidos

- [ ] Bloquear alta sin cancha activa.
- [ ] Bloquear alta sin camiseta activa.
- [ ] Crear amistoso con todos los campos base.
- [ ] Crear torneo con campos formales.
- [ ] Crear entrenamiento sin rival/resultado.
- [ ] Calcular `dia` automáticamente.
- [ ] Calcular `diferencia_gol` con signo.
- [ ] Guardar `mes_anio`.
- [ ] Listar con filtros y orden.
- [ ] Editar.
- [ ] Eliminar con confirmación.
- [ ] Botín nullable y, si se exige, validar que esté activo.
- [ ] Validar rangos 1–10, 0–180, etc.

### Lesiones

- [ ] Crear con tipo y descripción obligatorios.
- [ ] Asociar camiseta existente.
- [ ] Asociar partido opcional.
- [ ] Estado inicial entre los 5 permitidos.
- [ ] Listar con nombres de camiseta/partido/cancha.
- [ ] Editar estado y datos.
- [ ] Eliminar con confirmación.
- [ ] Filtrar por estado.

### Transversal

- [ ] `PRAGMA foreign_keys = ON` en cada conexión.
- [ ] Operaciones multi-tabla en transacción.
- [ ] IDs estables (sin renumerar partidos).
- [ ] Fechas en formato ISO.
- [ ] Dinero en centavos.
- [ ] Confirmaciones de borrado.
- [ ] Mensajes claros y log de errores.
- [ ] Base existente migrable sin pérdida de datos.

---

## 11. Fuera de alcance (pero presente en MiFutbolC)

Estos módulos existen en el proyecto original y se pueden agregar después:

- ~~Equipos y jugadores.~~ Implementados (tecla 5).
- ~~Torneos y temporadas.~~ Implementados (teclas 11 y 12).
- ~~Estadísticas generales, por año, por mes y por cancha.~~ Implementadas con gráficos (`Juego > Estadísticas`, tecla 8). ~~Por lesión~~ implementada: pestaña *Lesiones* (por tipo, mes y camiseta; días entre lesiones; goles + asistencias antes y después).
- ~~Análisis de rendimiento y evolución.~~ Análisis básico y evolución mensual implementados; ~~comparador A/B~~ implementado (Estadísticas, pestaña *Comparar*: camisetas, canchas o periodos); ~~química~~ implementada (botón *Química de jugadores* en la pestaña Análisis).
- ~~Financiamiento y presupuestos.~~ Implementados (tecla 10); el gasto de canchas se deriva del precio de los partidos.
- ~~Bienestar (hábitos, entrenamientos, nutrición, salud mental).~~ Implementado (tecla 14).
- ~~Carrera futbolística y progresión.~~ Implementada (tecla 15; fórmula de nivel propia). (~~Logros~~ implementados: tecla 9.)
- ~~Recordatorios.~~ Implementados (tecla 16) con agenda. (~~Calendario~~ implementado: tecla 1.)
- ~~Colecciones e inventario.~~ Implementados (tecla 17).
- ~~Records y rankings~~ implementados (tecla 18); ~~ranking de amigos~~ implementado (tecla 23).
- ~~Tiendas y equipamiento histórico.~~ Implementados (teclas 19 y 17).
- ~~Referencias multimedia.~~ Implementadas (tecla 20).
- Entrenador IA.
- Exportación/importación avanzada (CSV, JSON, HTML, PDF, ODS). Hecho: CSV por listado y *Exportar todo* a JSON (Ajustes, tecla 24) y resumen en HTML, texto y PNG (tecla 22); PDF, ODS e importación: pendientes.
- ~~Sincronización con PocketBase.~~ Implementada para cancha, camiseta, botín y partido (ver sección 14).
- Multi-idioma: fuera de alcance por decisión del usuario (2026-12-09); la app queda en español. (~~Temas~~ implementados: 8 paletas claras y oscuras. ~~Tutorial~~ implementado: tecla 21.)
- ~~Copias de seguridad.~~ Implementadas: copia de inicio diaria (últimos 7 días), copias manuales y restauración con vuelta atrás automática.

---

## 12. Apéndice: mapa del código original

| Concepto | Archivo(s) originales |
|---|---|
| Menú principal | `menu.c`, `menu.h` |
| Punto de entrada | `main.c` |
| Base de datos y esquema | `db.c`, `db.h` |
| Utilidades de entrada/salida | `utils.c`, `utils.h` |
| Camisetas | `camiseta.c`, `camiseta.h`, `export_camisetas.c` |
| Canchas | `cancha.c`, `cancha.h` |
| Botines | `botin.c`, `botin.h` |
| Partidos | `partido.c`, `partido.h`, `export_partidos.c` |
| Lesiones | `lesion.c`, `lesion.h`, `export_lesiones.c` |
| Modelo de menú | `models.h` |
| Configuración | `settings.c`, `settings.h` |
| Pruebas | `tests/test_camiseta.c`, `test_cancha.c`, `test_botin.c`, `test_partido.c`, `test_lesion.c` |

### Funciones clave del original

| Función | Archivo | Qué hace |
|---|---|---|
| `crear_camiseta_simple` | `camiseta.c:1049` | Alta mínima |
| `crear_camiseta_avanzada` | `camiseta.c:1095` | Alta completa |
| `eliminar_camiseta` | `camiseta.c:1873` | Borrado con reglas |
| `crear_cancha` | `cancha.c:1539` | Alta simple/completa |
| `eliminar_cancha` | `cancha.c:2078` | Borrado con reglas |
| `crear_botin` | `botin.c:91` | Alta |
| `eliminar_botin` | `botin.c:205` | Bloqueo si está en uso |
| `crear_partido` | `partido.c:3288` | Alta en 3 modos |
| `listar_partidos` | `partido.c:3468` | Listado paginado |
| `modificar_partido` | `partido.c:4439` | Edición por campo |
| `eliminar_partido` | `partido.c:3514` | Baja |
| `crear_lesion` | `lesion.c:123` | Alta |
| `listar_lesiones` | `lesion.c:241` | Listado con joins |
| `eliminar_lesion` | `lesion.c:474` | Baja |
| `obtener_siguiente_id` | `utils.c` | ID con reutilización de huecos |
| `reordenar_partidos_por_fecha` | `partido.c:5724` | Renumera IDs por fecha |

---

## 13. Decisiones recomendadas para el nuevo proyecto

1. **No renumerar IDs de partidos.** Usar IDs estables y ordenar por `fecha_hora`.
2. **No reutilizar huecos de IDs.** Usar `AUTOINCREMENT`.
3. **Centralizar las reglas de borrado** en `Services`, no en los formularios.
4. **Usar transacciones** para reasignar/eliminar en cascada.
5. **Separar el esquema limpio del esquema legado.** Migrar datos con un script y convertir códigos múltiples.
6. **Guardar imágenes por ruta** (o en una carpeta de la aplicación) y no como BLOB.
7. **Definir una sola representación de dinero**: centavos en BD, `decimal` en UI.
8. **Definir una sola representación de fechas**: `DateTime`/`DateOnly` en C#, ISO en SQLite.
9. **Agregar `created_at`/`updated_at`** (opcional) para auditoría, aunque el original no los tenga.
10. **Escribir pruebas de las reglas** antes de portar los formularios.

---

**Fin del documento.**

---

## 14. Sincronización con PocketBase (contrato v2)

La norma es `MiFutbolServidor/CONTRATO_SYNC.md`; aquí solo se resume cómo la
implementa MiFutbolC#. Se sincronizan cancha, camiseta, botín y partido (las
lesiones y los usuarios locales no viajan).

### 14.1 Esquema local

- En las 4 tablas, `SchemaInitializer` agrega con `ColumnasEsperadas`: `uuid`
  (v4, índice único, backfill al migrar), `creado_en` y `actualizado_en` (UTC
  `YYYY-MM-DDTHH:MM:SS.sssZ`), `sync_base`, `sync_payload` y `remoto_id`.
- Columnas nuevas del contrato:
  - cancha: `latitud`, `longitud`, `tiene_grabacion`, `tiene_marcador` (0/1/2), `estado`, `contacto_alt`;
  - botín: `marca`, `modelo`, `talla`, `superficie`, `estado_fisico`, `fecha_compra`, `costo_centavos`;
  - partido: `esfuerzo_percibido`, `arbitraje`, `condicion_cancha`, `temperatura_c`, `apparent_temp_c`, `precip_mm`, `wind_kmh`, `weather_code`, `clima_json`, `favorito`.
  Todavía no se editan desde los formularios: se conservan y viajan tal cual.
- Tablas: `sync_config` (URL, token, id del usuario, cursores y la bandera
  `aplicando_remoto`), `sync_dirty` (pendientes, con `error`), `sync_conflicto`
  y `sync_tombstones` (lápidas locales hasta que se suben).
- Triggers por tabla (`trg_<tabla>_sync_insert/update/delete`): fijan
  `actualizado_en` y encolan cada alta, cambio de una columna sincronizada o
  baja. Mientras `SyncService` aplica algo remoto pone `aplicando_remoto = 1`
  dentro de su transacción, así que lo remoto nunca se encola.
- `cancha_id` y `camiseta_id` son NOT NULL: si un partido remoto apunta a un
  uuid que todavía no llegó, queda en las filas "Sin cancha" / "Sin camiseta"
  (uuid `00000000-0000-0000-0000-000000000000`, nunca se suben) y se reasigna
  cuando la entidad llega.

### 14.2 Payload

`Domain/Sync/SyncCatalogo.cs` tiene la tabla clave ↔ columna de cada entidad
y el texto canónico de los enums de `Domain/Enums` (`Tarjeta.No` = `ninguna`,
`Clima.LluviaModerada` = `lluvia_moderada`, etc.). `SyncCodec` aplica la regla
de no degradar: al subir parte de `sync_payload` y reescribe una clave solo si
el valor local cambió, así se conservan las claves desconocidas y los enums que
C# no conoce. `precio` ya está en centavos (`precio_centavos`). `formato_partido`
"Otro" no tiene canónico y viaja como `null`.

### 14.3 Algoritmo y errores

`Services/SyncService.cs` (`HttpClient`, `System.Text.Json` con `JsonNode`;
las fechas siempre como string):

1. Login con `auth-with-password` (solo se guardan token e id; la contraseña nunca).
2. Pull por colección con `sort=updated,id` y el filtro de cursor; el cursor
   se guarda en la misma transacción que cada página.
3. Push de `sync_dirty`: GET previo (por `remoto_id` o por uuid); conflicto si
   el remoto no coincide con `sync_base`; PATCH si existe y POST si no.
4. Errores: 401 renueva la sesión y reintenta una vez; 400 por unicidad repite
   el pendiente una vez; otro 400 o 403 deja el pendiente con `error`; 5xx o un
   error de red cortan el sync sin mover cursores.
5. Una lápida remota borra la fila; si la FK lo impide, `activa = 0`.

La UI está en `Archivo > Sincronización...` (`Forms/Sync/SyncForm.cs`).

