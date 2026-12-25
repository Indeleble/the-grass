# Historia 088d4: Los muros levantados, leídos de la publicación

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r796: partida en 088d4 y 088d4b y contada contra `63ec7d7e`)

## Problema
Un muro terminado es una elevación de obstáculo y la capa del relieve solo lleva la superficie: tras confirmar, la presa **desaparece de la pantalla** aunque el agua se quede detrás.

**Corregido (r796):** la ficha decía que ninguna publicación lleva los muros. Sí los lleva: `PublishedEarthworks.Walls` (`EarthworksPublisher`, ya registrado en la partida) da las secciones terminadas (`StandingWall`: celda, base, coronación, orientación, encargo). **No hace falta tocar la simulación** ni `GameSession.cs`; la vista no las lee.

## Decisión del usuario (2026-12-25)
«Si a lo del muro»: el muro construido se dibuja igual que el alzado previo, pero sólido, siguiendo la línea.

**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 y 23 · **ADR**: ADR-0010, ADR-0016 (aprobados) · **APIs de Godot**: ninguna

## Criterios de aceptación
Cada uno con su test antes que la implementación.
- [ ] De una lista de `StandingWall` salen tramos de `WallStation` (punto en metros, base, coronación), en el orden de la lista. Lista vacía: ningún tramo.
- [ ] Un tramo agrupa secciones seguidas del mismo encargo y orientación en celdas contiguas (las ocho vecinas). Dos muros separados, o dos con distinta orientación, son dos tramos.
- [ ] La línea de un tramo es la recta del centro de su primera celda al de la última, con un punto por sección proyectado sobre ella. Un muro a 30° no sale escalonado. `[PREGUNTA: aplicada la recomendada: la publicación no lleva la línea dibujada; puede diferir del alzado previo en hasta una celda. Alternativa: que la simulación publique los extremos]`
- [ ] Un quiebro no deja hueco: si el primer punto de un tramo es vecino del último del anterior del mismo encargo, los une.
- [ ] Una publicación sin una sección demolida ya no la tiene; una sin `PublishedEarthworks` conserva lo anterior; si los muros no cambian, el resultado es el mismo objeto (sin reservar memoria por fotograma).
- [ ] `ValleyTerrainFeed` entrega cada publicación antes de devolverla, con cualquier herramienta abierta o ninguna.

## Archivos (2)
`src/Presentation/Tools/BuiltWalls.cs` (nuevo, con `WallStation`), `src/Presentation/View/ValleyTerrainFeed.cs`.
Tests: `tests/Presentation.Tests/Tools/BuiltWallsTests.cs` (nuevo) y el de `ValleyTerrainFeed`.

## Fuera de alcance
Dibujar ([088d4b](historia-088d4b-el-muro-levantado-se-dibuja.md)). Muros a medio levantar (no retienen hasta estar terminados).

## Dependencias
Ninguna sin hacer.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: se ve en la 088d4b.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
