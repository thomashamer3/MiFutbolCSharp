# Feature: modulos-c-segunda-ola

Locator: `odd/tasks/modulos-c-segunda-ola.md` · Engram: `odd/modulos-c-segunda-ola/tasks`
Rama: `feat/estadisticas-dashboard-visual` (continuación; sin push).

## Objetivo

Seguir acercando MiFutbolC# al menú de MiFutbolC/MiFutbolR, en versión gráfica:
Logros (9), Financiamiento (10), Recordatorios (16), Récords y Rankings (18),
Tutorial (21) y Ajustes (24), con números de varias cifras como en C/R.

## Alcance autorizado

Continuación del `/goal` del usuario. Sin push ni PR (decisión del usuario).
Fuera de esta ola: equipos, torneos/temporadas, bienestar, carrera, colecciones,
tiendas, referencias multimedia, entrenador IA, importación de formatos de C.

## Decisiones

- Logros: globales (todos los partidos) con filtro opcional por camiseta (C los
  calcula por camiseta). No se copian los bugs de C: "goles en primer tiempo" /
  "asistencias en segundo tiempo" (son simulados) se omiten; los logros que dicen
  "en N partidos" cuentan partidos.
- Récords: el año de temporada sale de `substr(fecha_hora,1,4)` (bug de C con fechas ISO).
- Financiamiento: montos en centavos INTEGER (convención de MiFutbolC#). El gasto
  en canchas se DERIVA de `partido.precio` en lugar de duplicar filas como C; así
  no hay que mantener la transacción sincronizada con el partido.
- Recordatorios: tabla SQLite con el esquema de MiFutbolR (C usa un JSON). El
  bug de importar/reemplazar de C no aplica (no se porta la importación).

## Modo TDD

Desactivado (sin configuración). Runner: `dotnet test "tests\MiFutbolC.Tests\MiFutbolC.Tests.csproj"`.
Pruebas para la lógica nueva no trivial.

## RDD

`gentle-ai` no instalado → `unavailable`; política ordinaria (`disabled/unmanaged`).

## Tareas

- [x] U0 Ajustes: selector visual de tema + exportar todo a JSON. Ruta: inline. Commit `f1ca366`.
- [ ] U1 Logros + U2 Récords y Rankings. Ruta: delegado (worktree A; disparador writer: dominio + 2 formularios + pruebas).
- [ ] U3 Financiamiento (movimientos, resumen con gráficos, presupuesto mensual con alertas). Ruta: delegado (worktree B; disparador writer).
- [ ] U4 Recordatorios (CRUD, periodicidad, agenda con partidos, próximos en el panel). Ruta: delegado (worktree C; disparador writer).
- [ ] U5 Tutorial de 7 pasos + marca en settings. Ruta: inline.
- [ ] U6 Integración en el panel: números de varias cifras (como R), barra lateral, menús. Ruta: inline.
- [ ] U7 Documentación. Ruta: inline.

## Criterios de aceptación

- Build sin advertencias; todas las pruebas pasan.
- Cada pantalla nueva revisada con capturas en tema claro y oscuro.
- Teclear 9, 10, 16, 18, 21, 24 abre el módulo como en MiFutbolR.

## Progreso y evidencia

- Inicio: 115/115 pruebas, build sin advertencias.
- Rendimiento medido (Release, fuera del hilo de UI): 20 000 partidos → lista 134 ms, panel 0,2 ms, estadísticas 38 ms. No hace falta paginar.
