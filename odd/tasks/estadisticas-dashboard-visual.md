# Feature: estadisticas-dashboard-visual

Locator: `odd/tasks/estadisticas-dashboard-visual.md` · Engram: `odd/estadisticas-dashboard-visual/tasks`
Rama: `feat/estadisticas-dashboard-visual` (desde `feat/sync-contrato-v2`).

## Objetivo

Terminar de mejorar, optimizar y pulir visualmente MiFutbolC#. El funcionamiento
debe parecerse a MiFutbolC (C) y MiFutbolR (Rust): menú numerado con los módulos
del "modo simple", estadísticas, calendario y copias de seguridad; la diferencia
es que aquí todo es gráfico (WinForms + GDI+).

## Problema

- El panel principal solo muestra 6 contadores y abre 6 conexiones en cada
  `Activated` (cada vez que la ventana recibe foco).
- Faltan módulos que C y R tienen en el modo simple o como núcleo:
  Calendario, Estadísticas (con gráficos), análisis básico, copias de seguridad
  y avanzar el estado de una lesión.
- No hay atajos numéricos como el menú de C/R.

## Alcance autorizado

Implementación completa por el `/goal` del usuario. Sin push, sin PR (decisión
del usuario). Fuera de alcance: torneos, equipos, bienestar, finanzas, IA,
importación de formatos de C.

## Restricciones

- Sin dependencias nuevas (gráficos con GDI+ propio, tema existente).
- Reutilizar `PartidoListItem`, `Tema`, `UiHelper`, `ThemedForm`, `AsyncBackground`.
- No tocar el contrato de sincronización.

## Modo TDD

Desactivado: no hay configuración de proyecto ni elección del usuario.
Runner: `dotnet test "tests\MiFutbolC.Tests\MiFutbolC.Tests.csproj"`.
Se agregan pruebas para la lógica nueva no trivial (cálculo de estadísticas,
backups, avance de estado).

## RDD

`gentle-ai` no está instalado: evaluación no disponible → registrada como
`unavailable` por tarea; entrega bajo política ordinaria (`disabled/unmanaged`).

## Entrega

Previsión ≈ 2000 líneas. Estrategia: commits de trabajo locales en la rama;
la estrategia de PR (stacked/feature-branch-chain) queda pendiente del usuario.

## Tareas

- [x] T1 Cálculo de estadísticas + panel en 1 consulta + pruebas. Ruta: inline. Commit `260de2e`. RDD: unavailable.
- [x] T2 Control `Grafico` temático (barras, horizontales, línea, dona). Ruta: inline. Commits `98ee931`, ajustes en `33e1d92`. RDD: unavailable.
- [x] T3 `EstadisticasForm` (Resumen, Por mes, Canchas y camisetas, Análisis) + `TarjetaKpi`. Ruta: inline. Commit `33e1d92`. RDD: unavailable.
- [x] T4 Panel principal: menú lateral numerado (1,2,3,4,6,7,8 como C), KPIs, gráficos, últimos partidos, primeros pasos; sin recarga en `Activated`; Esc en listados. Ruta: inline. Commit `73f1ea2`. RDD: unavailable.
- [x] T5 Calendario mensual. Ruta: delegado (worktree; disparador writer: control + form + pruebas). Commits `40b2fe5` (cherry-pick de `71f115a`), fix `e756ce4`. RDD: unavailable.
- [x] T6 Copias de seguridad. Ruta: delegado (worktree; disparador writer: servicio + form + pruebas + Program). Commits `df07b71` (cherry-pick de `05d7213`), fix `40a0800` (vuelta atrás automática al fallar la restauración; la copia de inicio del día se reemplaza después de crear la nueva). RDD: unavailable.
- [x] T7 Lesiones: avanzar estado + pruebas. Ruta: inline. Commit `d823de5`. RDD: unavailable.
- [x] T8 README y blueprint (sección 11). Ruta: inline. Commit: este documento.

Extra: `033d4c4` excluye `.claude/` (worktrees de agentes) del build y del repo.

## Criterios de aceptación

- [x] `dotnet build` sin advertencias ni errores.
- [x] Todas las pruebas pasan: 114/114 (base: 79).
- [x] Módulos nuevos verificados con capturas reales en paleta clara (Cielo azul) y oscura (Noche azul): panel con datos y vacío, Estadísticas (4 pestañas), Calendario, Copias de seguridad.
- [x] Teclas 1, 2, 3, 4, 6, 7, 8 abren los módulos con los números de MiFutbolC (revisado en código; las capturas no simulan teclado).

## Progreso y evidencia

- Base: build OK (0 advertencias), 79/79 pruebas.
- Final: build OK (0 advertencias), 114/114 pruebas; arranque real con carpeta temporal: "Aplicación iniciada en 852 ms", llega al inicio de sesión.
- Capturas generadas con un arnés fuera del repo (scratchpad) que siembra 46 partidos y usa `DrawToBitmap`.
- Hallazgo: el resumen del calendario quedaba recortado porque la tabla no volvía a medir el label tras la carga asíncrona; se resolvió con tamaño fijo. Se probó cambiar `Tema.AplicarRecursivo` a `ResumeLayout(true)` y no era la causa (revertido).

## Pendiente / siguiente paso

- Push y PR: decisión del usuario (≈3900 líneas cambiadas con pruebas y documentación, 30 archivos; conviene `feature-branch-chain` o `stacked-to-main`).
- Fuera de alcance, para próximas features: equipos, torneos/temporadas, estadísticas por lesión, bienestar, finanzas, recordatorios, exportación avanzada.
