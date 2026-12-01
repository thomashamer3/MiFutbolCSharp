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
- [x] U1 Logros + U2 Récords y Rankings. Ruta: delegado (worktree A; disparador writer: dominio + 2 formularios + pruebas). Commits `cfa2020` (cherry-pick de `f15c66e`), `f079893` (de `c500515`); integración `7078a3a` (teclas 9 y 18; logros completados muestran meta/meta). Capturas claro/oscuro revisadas.
- [x] U3 Financiamiento (movimientos, resumen con gráficos, presupuesto mensual con alertas). Ruta: delegado (worktree B; disparador writer). Commit `485c098` (cherry-pick de `4c00ce4`, conflicto en SchemaInitializer/AppServices resuelto uniendo ambos); integración `f92012c` (tecla 10, exportación, eje con miles, tarjeta "-254 mil"). Capturas de las 3 pestañas en claro/oscuro, aviso 75 % visto.
- [x] U4 Recordatorios (CRUD, periodicidad, agenda con partidos, próximos en el panel). Ruta: delegado (worktree C; disparador writer). Commits `711c79b` (cherry-pick de `d781a71`), integración `83e1015` (tecla 16, avance al iniciar, pendientes en el panel, exportación). Capturas claro/oscuro revisadas. Límite conocido: un mensual que cayó en día 28 no vuelve al 31 en ejecuciones posteriores (no se guarda el día original).
- [x] U5 Tutorial de 7 pasos + marca en settings. Ruta: inline. Commit `54ef566`. Capturas claro/oscuro revisadas.
- [x] U6 Integración en el panel: números de varias cifras (como R), barra lateral, menús. Ruta: inline. `916618d`, `83e1015`, `f92012c`, `7078a3a` (barra lateral compacta: 16 entradas sin desplazamiento horizontal).
- [x] U7 Documentación (README: menú, novedades, benchmark; blueprint sección 11). Ruta: inline. Commit: este documento.

## Criterios de aceptación

- [x] Build sin advertencias; todas las pruebas pasan (176/176).
- [x] Cada pantalla nueva revisada con capturas en tema claro y oscuro (Ajustes, Tutorial, Recordatorios ×2, Finanzas ×3, Logros, Récords ×2, panel).
- [x] Teclear 9, 10, 16, 18, 21, 24 abre el módulo como en MiFutbolR (lógica `AtajoNumerico` con pruebas; las capturas no simulan teclado).

## Progreso y evidencia

- Inicio: 115/115 pruebas, build sin advertencias.
- Rendimiento medido (Release, fuera del hilo de UI): 20 000 partidos → lista 134 ms, panel 0,2 ms, estadísticas 38 ms. No hace falta paginar.
- Final: 176/176 pruebas, 0 advertencias. Arranque real con carpeta temporal: "Aplicación iniciada en 447 ms", llega al inicio de sesión con el esquema nuevo.
- Tamaño de la ola: 39 archivos, +4779/−32 (≈1 500 de finanzas). RDD unavailable en todas las tareas.

## Pendiente / siguiente paso

- Push y PR: decisión del usuario. La rama acumula las dos features (~8 700 líneas); conviene `feature-branch-chain` o `stacked-to-main` cortando por feature.
- Límites conocidos: un recordatorio mensual que cayó en día 28 no vuelve al 31; la lista de recordatorios filtra en memoria.
- Siguientes módulos de C/R sin portar: equipos, torneos/temporadas, bienestar, carrera, colecciones, tiendas, multimedia, entrenador IA, exportación HTML/PDF.
