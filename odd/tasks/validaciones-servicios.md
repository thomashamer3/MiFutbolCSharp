# Feature: validaciones-servicios

Objetivo: cerrar los huecos de validación de la capa `Services/` y probar las validaciones que no tenían prueba.
Rama: `feat/estadisticas-dashboard-visual` (sin push). Entrega: `ask-on-risk`. Runner: `dotnet test "tests\MiFutbolC.Tests\MiFutbolC.Tests.csproj"`.

## Specs

- S1 "haz todos los Test Necesarios y agrega todas las Validaciones Necesarias." (pedido del usuario, L1).
- S2 Referencias: guardar con un id que apunta a una fila inexistente lanza `ValidationException` con mensaje amable ("La camiseta seleccionada no existe.", patrón `PartidoService.cs:190`), no un error crudo de SQLite. Usar `Database.ExisteAsync(tabla, id)` a través del repositorio del servicio.
- S3 Editar un registro que ya no existe lanza `ValidationException` ("El <x> ya no existe.", patrón `AmigosService.cs:329`) en vez de no hacer nada en silencio.
- S4 Fechas: año entre 1900 y 2100 donde hoy falte (patrón `FinanzasService.cs:111`).
- S5 Montos y valores: tope superior 1.000.000.000.000 en la unidad que ya use el campo, para que las sumas no desborden.
- S6 Rutas de imagen o archivo guardadas por el usuario se validan con `ReferenciaExterna` (como `MediaService`).
- S7 Cada validación existente o nueva tiene al menos una prueba que la ejerce por la API pública del servicio.

Supuestos (no pedidos explícitamente): no se agregan reglas de unicidad de nombres nuevas ni reglas de negocio que el código no insinúe.

## Tareas

- [x] W1 Colecciones + Tiendas + Media + Carrera (S2-S5, S7; S6 ya cubierto). Ruta: delegado (worktree; disparador writer: 3 unidades paralelas disjuntas). Commit `aabd65c` (cherry-pick de `8c7df8a`). RED: 6 pruebas nuevas fallaron antes del cambio.
- [x] W2 Equipos + Torneos + Temporadas (S2-S4, S6, S7; S5 no aplica). Ruta: delegado (worktree). Commit `4835bbc` (cherry-pick de `edf423b`) + `c05c74c` (redacción). RED: 3 pruebas nuevas fallaron antes del cambio.
- [x] W3 Finanzas + Recordatorios + Bienestar (S3-S5, S7). Ruta: delegado (worktree). Commit `40ff86a` (cherry-pick de `79f22ea`). RED: 11 casos fallaron antes del cambio.
- [x] W4 Integración. Ruta: inline. Diffs dentro de sus superficies; `ab5847a` unifica el tope (los mensajes citaban centavos: 100× la cifra real). README actualizado. 377/377, 0 advertencias. Risk: none. RDD: unavailable (`gentle-ai` no instalado).

## Log

- L1 (2026-12-09) Usuario: "Continua con el Desarrollo del Proyecto y haz todos los Test Necesarios y agrega todas las Validaciones Necesarias."
- L2 Auditoría de solo lectura de `Services/*.cs` (explorador): huecos de FK, fechas, topes, edición de registros borrados, `EquipoService.ImagenRuta` sin validar y validaciones sin prueba. Base: 339/339, commit `d0b9d46` (agrega `Database.ExisteAsync`).
- L3 W1-W3 integrados por cherry-pick. Revisión de fronteras no auditadas: `BackupService.RestaurarAsync` (existencia, base en uso, integridad, tabla partido; con pruebas) y `SyncService.AplicarRemoto` (parseo con error, savepoint por registro) ya validan; `UsuarioService`, `BotinService` y `LesionService` también. Sin cambios ahí.
- L4 Unicidad de nombres en torneos, temporadas y amigos: fuera de alcance. Ni MiFutbolR (`migrations/001_init.sql`, `008_ola2.sql`: `nombre TEXT NOT NULL` sin UNIQUE) ni MiFutbolC la exigen; C# conserva ese comportamiento.
