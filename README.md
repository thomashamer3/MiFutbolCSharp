# MiFutbolC#

Aplicación de escritorio WinForms para gestionar camisetas, canchas, botines,
partidos y lesiones de fútbol.

## Novedades de esta versión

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

## Primer uso

1. Ejecute la aplicación.
2. En la pantalla de inicio de sesión pulse **Crear cuenta**.
3. Elija un nombre de usuario y, si lo desea, marque **Sin contraseña**.
4. Ingrese con su usuario y contraseña, o active **Ingresar sin contraseña**
   cuando la cuenta se haya creado sin clave.

## Datos y respaldo

La base SQLite, las imágenes y el log se guardan en:

```text
%LOCALAPPDATA%\MiFutbolCSharp\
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
