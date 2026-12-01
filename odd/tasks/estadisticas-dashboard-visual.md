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

- [ ] T1 Cálculo de estadísticas (dominio puro) + resumen del panel en 1 consulta + pruebas. Ruta: inline.
- [ ] T2 Control de gráficos temático (barras, barras horizontales, línea, dona). Ruta: inline.
- [ ] T3 Formulario Estadísticas (General, Por mes, Canchas/Camisetas, Análisis). Ruta: inline.
- [ ] T4 Rediseño del panel principal: barra lateral numerada (atajos 1–8 como C), KPIs, gráficos, últimos partidos, primeros pasos; sin recarga en `Activated`. Ruta: inline.
- [ ] T5 Calendario mensual de partidos y lesiones. Ruta: delegado (worktree) — disparador writer (form nuevo + integración).
- [ ] T6 Copias de seguridad: backup de inicio (7 días), manual y restaurar + pruebas. Ruta: delegado (worktree) — disparador writer (servicio + pruebas + UI).
- [ ] T7 Lesiones: avanzar estado (Activa → En tratamiento → Mejorando → Recuperado; Recuperado → Recaída) + prueba. Ruta: inline.
- [ ] T8 README y documentación. Ruta: inline.

## Criterios de aceptación

- `dotnet build` sin advertencias ni errores; todas las pruebas pasan.
- Cada módulo nuevo respeta las 8 paletas del tema (claras y oscuras).
- El panel principal abre módulos con teclas 1–8 como el menú de C.

## Progreso y evidencia

Base: build OK (0 advertencias), 79/79 pruebas.
