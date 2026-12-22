# MiFutbolC#

Aplicación de escritorio WinForms para gestionar su vida futbolera: partidos,
equipos, torneos, finanzas, bienestar, carrera y más. Funciona como MiFutbolC (C) y MiFutbolR (Rust),
pero con interfaz gráfica: calendario, estadísticas con gráficos y copias de
seguridad.

## Menú principal

El panel principal tiene un menú lateral con los mismos números que el menú de
MiFutbolC y MiFutbolR. Basta con teclear el número; los de dos cifras se teclean
seguidos (si el número puede seguir, por ejemplo 1 → 10, 16 o 18, la aplicación
espera un momento o Enter; Esc cancela):

| Tecla | Módulo |
|---|---|
| 1 | Calendario mensual de partidos y lesiones |
| 2 | Camisetas |
| 3 | Canchas |
| 4 | Botines |
| 5 | Equipos |
| 6 | Partidos |
| 7 | Lesiones |
| 8 | Estadísticas |
| 9 | Logros |
| 10 | Financiamiento |
| 11 | Torneos |
| 12 | Temporada |
| 13 | Análisis |
| 14 | Bienestar |
| 15 | Carrera |
| 16 | Recordatorios |
| 17 | Colecciones |
| 18 | Récords y rankings |
| 19 | Tiendas |
| 20 | Referencias multimedia |
| 21 | Tutorial |
| 22 | Resumen compartible |
| 23 | Ranking de amigos |
| 24 | Ajustes |
| 25 | Sincronización |

`F5` actualiza el panel y `Esc` cierra la ventana de un módulo (en los listados,
primero limpia la búsqueda). El panel muestra indicadores clicables, la dona de
resultados, la evolución del rendimiento, los últimos partidos (doble clic para
editar), los recordatorios pendientes y, con la base vacía, los primeros pasos.

## Novedades de esta versión

- **Equipos, Torneos y Temporada (5, 11 y 12):** planteles con capitán, fixture,
  posiciones con desempates, eliminatorias y comparación entre temporadas.
- **Bienestar y Carrera (14 y 15):** hábitos, entrenamientos, comidas y estado
  mental; nivel, hitos y ficha del jugador. La fórmula del nivel es propia.
- **Colecciones, Tiendas y Multimedia (17, 19 y 20):** inventario, historial de
  equipamiento, compras y enlaces o fotos asociados a otros registros.
- **Resumen compartible y Ranking de amigos (22 y 23):** resumen en texto, HTML
  o imagen PNG (nada se publica solo) y comparación con amigos.
- **Estadísticas de lesiones (tecla 8, pestaña Lesiones):** por tipo, mes y camiseta,
  días promedio entre lesiones y goles + asistencias antes y después de lesionarse.
- **Comparador A/B (tecla 8, pestaña Comparar):** dos camisetas, dos canchas o dos
  periodos; promedios por partido, diferencia y mejor por métrica.
- **Química de jugadores (tecla 13, botón en Análisis):** lo que hizo cada compañero
  en un partido y la dupla con mejor porcentaje de victorias.
- **Validaciones:** guardar con una referencia a un registro borrado, editar algo que
  ya no existe, fechas fuera de 1900-2100 o importes mayores a $ 10.000.000.000
  muestran un mensaje claro en lugar de un error de la base de datos.
- **Bases de MiFutbolC:** si tienen tablas con el mismo nombre y otras columnas,
  se conservan como `<tabla>_mifutbolc`; sus datos no se importan.
- **Logros (tecla 9):** 148 logros portados de `logros.c` (goles, asistencias,
  victorias, rachas, hat-tricks, promedios, rendimiento y ánimo) con insignias
  dibujadas, anillo y barra de progreso, filtros por estado, camiseta y texto.
  Se corrigieron fallas de C: los logros "en N partidos" cuentan partidos y se
  quitaron los de primer/segundo tiempo, que eran simulados.
- **Financiamiento (tecla 10):** ingresos y gastos por categoría, resumen con
  dona y barras mensuales, ítems de equipamiento, balance de gastos y
  presupuesto mensual con alertas al 75 %, 90 % y al pasar el límite. El precio
  de los partidos se suma solo como "Canchas (partidos)": no hace falta cargarlo
  dos veces. Montos en centavos.
- **Recordatorios (tecla 16):** con temática, hora opcional y periodicidad
  (una vez, diario, semanal, mensual, con fecha de fin). Al iniciar, los
  recurrentes avanzan a su próxima fecha. La pestaña *Agenda* mezcla
  recordatorios y partidos en Próximos y Pasados.
- **Récords y rankings (tecla 18):** 13 récords (más goles, asistencias, mejor y
  peor rendimiento, combinaciones cancha + camiseta, temporadas, rachas) y
  rankings con gráficos y el top 5 de partidos.
- **Tutorial (tecla 21):** 7 pasos navegables, como `tutorial.c`.
- **Ajustes (tecla 24):** vista previa de las 8 paletas y *Exportar todo* a un
  JSON con todas las tablas de datos (sin cuentas ni contraseñas).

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
- Medido en Release, fuera del hilo de interfaz: con 20 000 partidos la lista
  completa tarda 134 ms, la búsqueda 93 ms, el panel 0,2 ms y el cálculo de
  estadísticas 38 ms (con 1 000 partidos: 6,7 ms, 10 ms, 0,3 ms y 3,9 ms), así
  que por ahora no hace falta paginar.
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

## Licencia

Copyright (C) 2026 Thomas Hamer.

Este proyecto se distribuye bajo la **GNU General Public License v3.0** (ver
[LICENSE](LICENSE)): se puede usar, estudiar, modificar y redistribuir, y las
versiones modificadas que se publiquen deben conservar la misma licencia.
