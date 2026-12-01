# MiFutbolC#

Aplicación de escritorio WinForms para gestionar camisetas, canchas, botines,
partidos y lesiones de fútbol. Funciona como MiFutbolC (C) y MiFutbolR (Rust),
pero con interfaz gráfica: calendario, estadísticas con gráficos y copias de
seguridad.

## Menú principal

El panel principal tiene un menú lateral con los mismos números que el menú de
MiFutbolC. Basta con pulsar la tecla:

| Tecla | Módulo |
|---|---|
| 1 | Calendario mensual de partidos y lesiones |
| 2 | Camisetas |
| 3 | Canchas |
| 4 | Botines |
| 6 | Partidos |
| 7 | Lesiones |
| 8 | Estadísticas |

`F5` actualiza el panel y `Esc` cierra la ventana de un módulo (en los listados,
primero limpia la búsqueda). El panel muestra indicadores clicables, la dona de
resultados, la evolución del rendimiento, los últimos partidos (doble clic para
editar) y, con la base vacía, los primeros pasos.

## Novedades de esta versión

- **Estadísticas (tecla 8):** resumen con indicadores, dona de resultados y
  evolución del rendimiento; goles, asistencias y partidos por mes (últimos 12
  meses); tablas y gráficos por cancha, camiseta, clima o tipo; análisis básico
  como `analisis.c` (últimos 5 partidos frente al promedio, rachas, mejor
  partido y mensaje). Filtro por año.
- **Calendario (tecla 1):** cuadrícula mensual dibujada con el tema, con un
  punto por partido coloreado por resultado, goles del día y lesiones. Se navega
  con flechas y RePág/AvPág; Enter o doble clic abre el partido.
- **Copias de seguridad:** al iniciar se guarda una copia del día (se conservan
  las de los últimos 7 días); desde `Archivo > Copias de seguridad...` se crean
  copias manuales y se restaura. Antes de restaurar se guarda la base actual
  (`_pre_restaurar`) y, si la restauración falla, se vuelve a ella sola.
- **Lesiones:** botón *Avanzar estado* (Activa → En tratamiento → Mejorando →
  Recuperado; una recuperada pasa a Recaída), como la tecla `u` de MiFutbolR.
- **Marca e iconografía:** el logotipo de MiFutbolC# aparece en el encabezado
  superior izquierdo de todos los formularios y como icono de la ventana y del
  ejecutable.
- **Inicio de sesión:** cuentas locales con usuario y contraseña, o cuentas sin
  contraseña si el usuario así lo elige. Las contraseñas se almacenan con
  PBKDF2-SHA256 y sal aleatoria, nunca en texto plano.
- **Temas claros y oscuros:** ocho paletas (Cielo azul, Verde cancha, Lavanda,
  Arena, Noche azul, Bosque oscuro, Grafito y Vino), seleccionables desde
  `Ver > Tema` y persistidas en la base de datos.
- **Validaciones:** campos obligatorios marcados con `*`, mensajes por campo con
  `ErrorProvider`, resumen de errores antes de guardar y reglas de negocio
  duplicadas en la capa de servicios.
- **Interfaz adaptable:** formularios redimensionables que se ajustan al área de
  trabajo de la pantalla, con desplazamiento interno cuando el contenido no
  cabe, escalado por DPI y distribución mediante paneles/tablas.
- **Trabajo asíncrono:** las consultas, guardados, carga de imágenes, exportación
  CSV y hashing se ejecutan fuera del hilo de interfaz. Las cargas
  independientes se hacen en paralelo para que la ventana siga respondiendo.
- **Base de datos propia:** la aplicación usa
  `%LOCALAPPDATA%\MiFutbolCSharp\data\mifutbolcsharp.db`; no abre ni modifica la
  base de la aplicación MiFutbolC original.

- **Sincronización con PocketBase (contrato v2):** canchas, camisetas,
  botines y partidos se sincronizan con el servidor `MiFutbolServidor`, igual
  que MiFutbolC, MiFutbolR y MiFutbolMobile. Ver la sección *Sincronización*.

## Primer uso

1. Ejecute la aplicación.
2. En la pantalla de inicio de sesión pulse **Crear cuenta**.
3. Elija un nombre de usuario y, si lo desea, marque **Sin contraseña**.
4. Ingrese con su usuario y contraseña, o active **Ingresar sin contraseña**
   cuando la cuenta se haya creado sin clave.

## Sincronización

1. Levante el servidor del hub: `pwsh -File scripts/iniciar.ps1` en
   `MiFutbolServidor` (por defecto en el puerto 8090).
2. Abra `Archivo > Sincronización...`, escriba la URL (por ejemplo
   `http://127.0.0.1:8090`), su correo y su contraseña de PocketBase y pulse
   **Sincronizar ahora**. Solo se guarda el token de sesión; la contraseña no.
3. La ventana muestra pendientes, conflictos y la última sincronización. Si el
   mismo registro cambió en este equipo y en otro, aparece en la lista de
   conflictos: elija **Quedarme con lo local** o **Usar lo del servidor**.

Primero se baja y después se sube, en el orden cancha, camiseta, botín y
partido. Cada alta, cambio o baja hecha en la aplicación queda pendiente
hasta la próxima sincronización; los datos que existían antes de esta versión
se suben la primera vez. El detalle está en `MiFutbolC#.md` (sección 14) y la
norma en `MiFutbolServidor/CONTRATO_SYNC.md`.

## Datos y respaldo

La base SQLite, las imágenes y el log se guardan en:

```text
%LOCALAPPDATA%\MiFutbolCSharp\
├── backups\
│   └── backup_<AAAAMMDD_HHMMSS>_<inicio|manual|pre_restaurar>.db
├── data\
│   ├── mifutbolcsharp.db
│   └── mifutbolcsharp.log
└── images\
```

Puede cambiar la carpeta raíz con la variable de entorno
`MIFUTBOLC_DATA_DIR` (útil para pruebas o instalaciones portables).

## Rendimiento

- Las grillas de listado usan `VirtualMode` y `CellValueNeeded`, por lo que solo
  se pintan las filas visibles. Si el volumen de datos crece, el siguiente paso
  es paginar las consultas con `LIMIT/OFFSET`.
- `DataGridView` se activa con doble búfer por reflexión.
- El panel principal lee todos sus contadores en una sola consulta y solo se
  refresca al mostrarse o al volver de un módulo (antes eran 6 conexiones cada
  vez que la ventana tomaba foco).
- Las estadísticas leen los partidos una vez y calculan en memoria; cambiar el
  año no vuelve a consultar la base.
- Las descripciones de los enums se cachean: las grillas ya no usan reflexión
  en cada celda pintada.
- Gráficos, tarjetas y calendario se dibujan con GDI+ propio, con doble búfer y
  los pinceles cacheados del tema; no se agregaron dependencias.
- Las consultas usan columnas específicas, parámetros e índices; las conexiones
  se abren y cierran por operación.
- El tema reutiliza pinceles y lápices GDI, y suspende el layout mientras recorre
  los controles.
- Las cargas independientes se ejecutan en paralelo y fuera del hilo de UI.
- El arranque muestra una pantalla de inicio y la inicialización se hace en
  segundo plano con reporte de progreso mediante `IProgress<T>`.
- El proyecto tiene `PublishReadyToRun` habilitado para publicaciones.

## Compilación y pruebas

```powershell
dotnet build "MiFutbolC#.csproj"
dotnet test "tests\MiFutbolC.Tests\MiFutbolC.Tests.csproj"
```
