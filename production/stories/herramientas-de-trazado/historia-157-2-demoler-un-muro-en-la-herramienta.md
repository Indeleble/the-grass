# Historia 157-2: Demoler un muro desde Editar: la tecla y el envío

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: M
> **Origen**: partición de la historia 157 (2026-12-30); decisión del usuario, 2026-12-28.
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada); `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)

## Criterios de aceptación
- [x] En Editar, Supr con un muro bajo el cursor (y ningún camino seleccionado ni bajo el cursor) lo marca con `WallDemolitionController.Mark`, con el radio de selección de Editar. Test antes. — `RoadEditWallInputTests`
- [x] Cada publicación llega a `WallDemolitionController.PublicationApplied`, también con la herramienta cerrada. Test antes. — `EveryPublication_ReachesTheWalls_WithTheToolClosed`
- [x] Con muros marcados, Intro y «Confirmar» piden confirmación (un aviso de la alimentación, como el de borrar) y solo al aceptarla se envía la demolición. Descartar quita la marca. Test antes. — `RoadToolFeedTests.Walls`
- [x] Una orden devuelta dice su motivo (`WallDemolitionController.TextOf`) en el estado del panel, y el muro vuelve marcado. Test antes. — `ADemolitionTurnedDown_*`

Hasta la 157-3 no hay diálogo que acepte, así que **desde el juego todavía no se envía nada**.

## Archivos (6)
- src/Presentation/Tools/RoadEditInput.cs
- src/Presentation/Tools/RoadEditReason.cs
- src/Presentation/Tools/RoadToolFeed.cs
- src/Presentation/Tools/RoadToolFeed.Walls.cs (nuevo)
- src/Presentation/Tools/RoadToolSlot.cs
- src/Game/Valley/ValleyTools.cs

## Notas
- `[PREGUNTA: aplicada la recomendada]` «El muro entero» es el muro de la simulación (un tramo recto de lo dibujado); un muro dibujado con un quiebro son dos.
- `[PREGUNTA: aplicada la especificación]` La demolición corta el talud del lado alto (regla 9, aprobada), así que solo un muro sin desnivel deja «el terreno como estaba».

## Dependencias
Historia 157.

## Evidencias
**Fallo inicial** (firmas puestas, sin comportamiento):
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadEditWallInputTests|FullyQualifiedName~RoadToolFeedTests" -m:1` → 18 fallan de 96, p. ej. `Delete_OverAWallAndNoRoad_MarksIt`: `Assert.Equal() Failure: Collections differ`; `EveryPublication_ReachesTheWalls_WithTheToolClosed` y `Confirm_WithWallsMarked_AsksWithTheirCount_AndSendsNothing`: `Assert.True() Failure`.

**Verde final** (2026-12-30): `dotnet build -m:1` 0 advertencias; `dotnet format --verify-no-changes` sin cambios; `dotnet test tests/Presentation.Tests --filter "Category!=Slow" -m:1` → 3789 de 3789. La simulación no cambia (ni soak ni hash).

## Desviaciones y decisiones
- Seis archivos, no cuatro: el aviso junto al cursor también se olvida al marcar un muro, y lo del muro del suministro va en un parcial para no engordar `RoadToolFeed`.
- `[PREGUNTA: aplicada la recomendada]` Con marcas de caminos y de muros a la vez (una orden devuelta puede traerlas), se confirman y descartan primero las de caminos.
- `[PREGUNTA: aplicada la recomendada]` Como en caminos, no se marca un muro habiendo trazos sin confirmar, y con muros marcados Dibujar no traza.
- `[PREGUNTA: aplicada la recomendada]` Las marcas de muro no tienen deshacer: solo descartar.
- La petición de confirmar aún no abre diálogo (157-3).

## Revisión de código
Autorrevisión de la sesión, 2026-12-30, sobre `e9e819a93`. **No sustituye a la revisión independiente.** Sin hallazgos abiertos propios. Visto: sin reglas de juego en `Game`; la comprobación por fotograma no reserva memoria; el diálogo de descartar todavía no distingue muros de plano (157-3).

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-d.md (commit c9ee8d331), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por buenas las capturas de apuntar al muro y en cola.
