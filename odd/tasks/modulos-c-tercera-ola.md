# Feature: modulos-c-tercera-ola

Locator: `odd/tasks/modulos-c-tercera-ola.md` · Engram: `odd/modulos-c-tercera-ola/tasks`
Rama: `feat/estadisticas-dashboard-visual` (continuación; sin push).

## Objetivo

Completar el menú de MiFutbolC (1-25) en MiFutbolC#, en versión gráfica:
Equipos (5), Torneos (11), Temporada (12), Análisis (13), Bienestar (14),
Carrera (15), Colecciones (17), Tiendas (19), Referencias multimedia (20),
Resumen compartible (22), Ranking de amigos (23) y Sincronización (25).
Además, verificar los atajos con eventos de teclado reales sobre el panel.

## Alcance autorizado

Continuación del `/goal` del usuario. Sin push ni PR (decisión del usuario).
Fuera: entrenador IA con modelos externos, clima por red (openmeteo),
importación de formatos de C, PDF/ODS.

## Decisiones

- Esquemas basados en las migraciones de MiFutbolR (más limpias que C); comportamiento de C.
- Cada módulo: `Data/Esquemas/<X>Schema.cs`, repositorio, servicio con validaciones y cálculos puros probados, formulario gráfico temático.
- 13 Análisis abre Estadísticas en la pestaña Análisis; 25 abre Sincronización (ya existen).

## Modo TDD

Desactivado (sin configuración). Runner: `dotnet test "tests\MiFutbolC.Tests\MiFutbolC.Tests.csproj"`.

## RDD

`gentle-ai` no instalado → `unavailable`; política ordinaria (`disabled/unmanaged`).

## Tareas

- [x] V1 Equipos (5) + Torneos (11) + Temporada (12). Ruta: delegado (worktree; disparador writer). Commits `77f588c`, `22a3d3d`, `a5266ee`, `2c17630` (cherry-pick) + integración en panel y exportación. Capturas claro/oscuro revisadas. 239/239 pruebas. Extra: pie de listas sin corte; exportación por rowid. RDD: unavailable.
- [x] V2 Bienestar (14) + Carrera (15). Ruta: delegado (worktree; disparador writer). Commits `94b4e79` y `8b9b2ef` (cherry-pick de `934469b` y `d39288f`) + integración en el panel y la exportación. Capturas claro/oscuro revisadas. Extra: aviso al descartar la ficha sin guardar y barras de desplazamiento oscuras. La fórmula de nivel es propia (ni C ni R tienen una). RDD: unavailable.
- [x] V3 Colecciones (17) + Tiendas (19) + Referencias multimedia (20). Ruta: delegado (worktree; disparador writer). Commits `74eedbd`, `ecf7fdc`, `3785295` + integración `050be0d`; `f24c033` (bases de C con tablas homónimas). Capturas claro/oscuro revisadas (2026-12-09). RDD: unavailable.
- [x] V4 Resumen compartible (22, HTML/texto/PNG) + Ranking de amigos (23). Ruta: delegado (worktree; disparador writer). Commits `f4be874`, `2f19848` (cherry-pick) + integración en panel y exportación. 259/259 pruebas. Capturas revisadas. RDD: unavailable.
- [x] V5 Panel: 13 y 25, verificación de atajos con eventos de teclado reales. Ruta: inline. 54 casos con WM_KEYDOWN sobre el MainForm real (15 números, Enter, Esc, teclado numérico; foco en barra lateral, botón y grilla). Encontró y corrigió: Enter con un botón enfocado lo pulsaba; un número a medio teclear podía abrir una segunda ventana. RDD: unavailable.
- [x] V6 Integración. Ruta: inline. `0596610`: barra lateral 1-25 compacta, teclas de acceso en el menú Juego, README y blueprint; prueba que obliga a exportar toda tabla de datos nueva. Capturas claro/oscuro del panel, Colecciones, Tiendas y Multimedia revisadas. Encontró y corrigió (`d09cce9`): primeros pasos pedía camiseta aunque ya existiera. Validaciones en `odd/tasks/validaciones-servicios.md`.

## Criterios de aceptación

- Build sin advertencias; todas las pruebas pasan.
- Teclear cualquier número 1-25 (salvo 0) abre su módulo; verificado con eventos de teclado sobre el MainForm real.
- Capturas en claro y oscuro de cada pantalla nueva.

## Progreso y evidencia

- Inicio: 176/176 pruebas, 0 advertencias (commit `dca5ce4`).
- 2026-12-02: los primeros agentes se cortaron por límite de uso sin dejar cambios; V1 y V2 relanzados (commit por módulo); V3 y V4 después.
- Espejo Engram: PENDIENTE (el servidor rechazó la escritura: "Claude host session already ended").
- 2026-12-09: capturas claro/oscuro de los formularios de edición de V3 (ítem, colección, equipamiento, tienda, referencia) revisadas; sin defectos.
- 2026-12-09: pendiente del blueprint "Estadísticas por lesión" implementado (`d441b07`, inline, RED→GREEN: 5 pruebas), portado de `estadisticas_lesiones.c` con fechas reales (C comparaba texto dd/mm/aaaa). Capturas claro/oscuro revisadas; encontraron ejes con marcas 0,5 en conteos pequeños, corregido en `Grafico` (`57c15c1`, Risk: item 3 por ser código compartido → verificador independiente: PASS; su riesgo residual, máximo fraccionario con formato entero, quedó cerrado y probado). 391/391.
- 2026-12-09: comparador A/B de `analisis.c` (camisetas, canchas, periodos; canchas en lugar de torneos porque en C# los partidos propios no se vinculan a torneos). Inline, RED→GREEN: 10 pruebas. La captura encontró un error en el formulario (columna buscada por `Name` en vez de `DataPropertyName`), corregido antes del commit. Química: pendiente (requiere tabla y ABM propios).
- 2026-12-09: química de jugadores (delegado, worktree; disparador: salvaguarda de contexto). `e2cd047` (cherry-pick de `ddaa7c1`), 13 pruebas con RED. Revisión del padre: la tabla de C declara la FK sin CASCADE y bloqueaba borrar partidos en bases de MiFutbolC (RED reproducido); corregido con un disparador (`adb7e14`, Risk: item 1, cubierto por la prueba con el DDL exacto de C). Capturas: fechas ISO en la grilla y spinners a todo el ancho en filas con ayuda (también en Tiendas), corregidos en `UiHelper`/repositorio.
- 2026-12-09: cierre del blueprint. Lo único no excluido que queda es el multi-idioma, y se declara fuera de alcance: en MiFutbolC `lang.c` es solo infraestructura (`tr()` se usa en 2 archivos y no hay ninguna clave traducida en menús ni módulos), así que C# ya está a la par. Hacerlo de verdad implica externalizar todos los textos de la interfaz y elegir idiomas (decisión de producto). Excluidos por alcance desde el inicio: entrenador IA, clima por red, importación de C, PDF/ODS. Suite: 414/414, 0 advertencias.
- 2026-12-09: prueba de humo de UI (`FormulariosHumoTests`): abre las 31 ventanas del menú (6 pestañas de Estadísticas) en tema claro y oscuro con datos y falla si alguna muestra un error. `UiHelper.MostrarAviso` es el punto de sustitución (por defecto, el MessageBox de siempre). RED: con el bug de Comparar reintroducido falla; con el código actual pasa. Suite: 415/415.
- 2026-12-09: prueba de los formularios de edición (`Edicion_VacioNoGuardaYAvisaQueFalta_ExistenteGuardaSinCambios`, 19 formularios): vacío no se guarda y dice qué falta, sin errores inesperados; un registro existente se guarda sin cambios. Detectó que una camiseta simple no se guarda en modo avanzado: es la regla del servicio (datos completos), no un bug; la prueba usa una camiseta completa. Equipo, Temporada y Torneo no declaran AcceptButton (Enter no guarda); se deja así. Sin cubrir: CanchaEditForm completo, Usuario, Bienestar, ResultadoEditForm, JugadorEditForm. Suite: 416/416 (2 m 50 s).
- 2026-12-09: la prueba de edición cubre ahora 24 formularios (sumados Cancha completa, Usuario, Bienestar, Resultado de torneo y Jugador). Un hábito nuevo es válido por diseño (fecha de hoy, escalas al medio): el caso vacío usa Objetivos. `ValidadorFormTests` (12): obligatorio, largo mínimo/máximo, opcional, patrón, combo, lista marcada, regla que lanza, orden del resumen y colores de etiqueta; mutar el largo mínimo hace fallar 3. Suite: 428/428.
- 2026-12-09: decisión del usuario: "Fuera de alcance (Recommended)" para el multi-idioma. La app queda solo en español; objetivo cerrado. Suite: 428/428.
- 2026-12-09: la prueba de edición escribe 1001 caracteres en cada campo de texto libre y exige un rechazo con aviso. Encontró que `PartidoService` no limitaba el largo de ningún texto: RED con `PartidoTextosTests` (10 casos, sin excepción), GREEN con límites en el servicio iguales al mayor entre el MaxLength del formulario y los buffers de C (511/255/63), para que un partido traído de C se pueda volver a guardar. Los demás servicios solo leen partidos; sync y backups no pasan por esta validación. El filtro `Categoria!=UI` se verificó: 426 pruebas en 38 s. Suite: 438/438 (4 m 12 s).
- 2026-12-09: auditoría de largos (delegado, disparador: salvaguarda de contexto). `e1b43dc`: límites en Lesión (3), Cancha (4) y Camiseta (8), el mayor entre formulario y buffer de C; Tienda y Multimedia ya los tenían (pruebas que lo fijan). RED: 15/15 sin excepción. Sin límite: ImagenRuta de Cancha y Camiseta (rutas de archivo; un tope bajo rechazaría rutas válidas de Windows). El escritor vio 1 falla no identificada en una corrida completa; dos corridas del padre: 455/455 y 455/455 (posible intermitencia de las pruebas de UI, no reproducida).
- 2026-12-09: ImagenRuta de Cancha y Camiseta con tope 1024 (el de ReferenciaExterna; sin exigir letra de unidad para no romper rutas relativas de C). RED 2/2, GREEN. Las pruebas de UI pasan a una colección sin paralelismo (`ColeccionUi`): hipótesis de la falla intermitente = esperas fijas con la CPU ocupada por la suite en paralelo; no se pudo reproducir, es mitigación. Suite: 457/457.
- 2026-12-09: intermitencia: 3 corridas completas seguidas tras aislar la UI, 457/457 las tres. `Edicion_ValoresConFormatoInvalido_SeRechazanConSuMensaje`: web sin http (Tienda), teléfono sin dígitos (Cancha), compra futura (Camiseta), fin antes del inicio (Temporada), contraseñas distintas (Usuario) y dirección inválida (Multimedia) se rechazan con su mensaje. El caso Usuario marcó «se guardó» hasta que la prueba desmarcó «Sin contraseña» y marcó «Cambiar contraseña»: con esas casillas los campos están deshabilitados y el formulario ignora lo escrito (comportamiento correcto). Suite: 458/458.
- 2026-12-09: el usuario da el objetivo por cumplido: "Sí, dar por cumplido (Recommended)". Cierre: suite 458/458, 0 advertencias, último commit de código 8251cbd. Sin push ni PR.
