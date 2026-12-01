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

- [ ] V1 Equipos (5) + Torneos (11) + Temporada (12). Ruta: delegado (worktree; disparador writer).
- [ ] V2 Bienestar (14) + Carrera (15). Ruta: delegado (worktree; disparador writer).
- [ ] V3 Colecciones (17) + Tiendas (19) + Referencias multimedia (20). Ruta: delegado (worktree; disparador writer).
- [ ] V4 Resumen compartible (22, HTML/texto) + Ranking de amigos (23). Ruta: delegado (worktree; disparador writer).
- [ ] V5 Panel: 13 y 25, verificación de atajos con eventos de teclado reales. Ruta: inline.
- [ ] V6 Integración (teclas, barra lateral, menús, exportar todo), capturas claro/oscuro, docs. Ruta: inline.

## Criterios de aceptación

- Build sin advertencias; todas las pruebas pasan.
- Teclear cualquier número 1-25 (salvo 0) abre su módulo; verificado con eventos de teclado sobre el MainForm real.
- Capturas en claro y oscuro de cada pantalla nueva.

## Progreso y evidencia

- Inicio: 176/176 pruebas, 0 advertencias (commit `dca5ce4`).
