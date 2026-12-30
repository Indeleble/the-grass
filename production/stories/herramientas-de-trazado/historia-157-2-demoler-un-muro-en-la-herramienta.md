# Historia 157-2: Demoler un muro desde Editar: la tecla y el envío

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: En curso · **Rama**: sesion/r1153-muro-editar
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: M
> **Origen**: partición de la historia 157 (2026-12-30); decisión del usuario, 2026-12-28.
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada); `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)

## Criterios de aceptación
- [ ] En Editar, Supr con un muro bajo el cursor (y ningún camino seleccionado ni bajo el cursor) lo marca con `WallDemolitionController.Mark`, con el radio de selección de Editar. Test antes.
- [ ] Cada publicación llega a `WallDemolitionController.PublicationApplied`, también con la herramienta cerrada. Test antes.
- [ ] Con muros marcados, Intro y «Confirmar» piden confirmación (un aviso de la alimentación, como el de borrar) y solo al aceptarla se envía la demolición. Descartar quita la marca. Test antes.
- [ ] Una orden devuelta dice su motivo (`WallDemolitionController.TextOf`) en el estado del panel, y el muro vuelve marcado. Test antes.

Hasta la 157-3 no hay diálogo que acepte, así que **desde el juego todavía no se envía nada**.

## Archivos (4)
- src/Presentation/Tools/RoadEditInput.cs
- src/Presentation/Tools/RoadToolFeed.cs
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

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
