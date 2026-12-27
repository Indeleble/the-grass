# Historia 088d4: Los muros levantados, leídos de la publicación

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: En curso
> **Rama**: sesion/r999-088d4
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r796: sigue la línea publicada)

## Problema
Un muro terminado es una elevación de obstáculo y la capa del relieve solo lleva la superficie: tras confirmar, la presa **desaparece de la pantalla** aunque el agua se quede detrás. `PublishedEarthworks.Walls` da las secciones terminadas (`StandingWall`) y, desde la [050c](../terraformacion/historia-050c-el-muro-publica-la-linea-dibujada.md), el trozo de línea dibujada de cada una; la vista no las lee.

## Decisión del usuario (2026-12-25)
El muro construido se dibuja igual que el alzado previo, pero sólido, siguiendo la línea que se dibuja.

**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 y 23 · **ADR**: ADR-0010, ADR-0016 (aprobados) · **APIs de Godot**: ninguna

## Criterios de aceptación
Cada uno con su test antes que la implementación.
- [ ] De una lista de `StandingWall` salen recorridos (puntos en metros y coronación) sobre su `Line`, no sobre los centros de las celdas. Lista vacía: ninguno.
- [ ] Los trozos del mismo encargo, misma coronación y con un extremo común forman un solo recorrido; un quiebro conserva su vértice. Un hueco (demolido o sin sección) parte el recorrido. Un muro a 30° no sale escalonado.
- [ ] Una sección sin `Line` (guardado anterior) da un recorrido de una celda por su centro, perpendicular a `Facing`.
- [ ] Una publicación sin una sección demolida ya no la tiene; una sin `PublishedEarthworks` conserva lo anterior; si los muros no cambian, el resultado es el mismo objeto (sin reservar memoria por fotograma).
- [ ] `ValleyTerrainFeed` entrega cada publicación antes de devolverla, con cualquier herramienta abierta o ninguna.

## Archivos (2)
`src/Presentation/Tools/BuiltWalls.cs` (nuevo), `src/Presentation/View/ValleyTerrainFeed.cs`.
Tests: `tests/Presentation.Tests/Tools/BuiltWallsTests.cs` (nuevo) y el de `ValleyTerrainFeed`.
`tests/Simulation.Tests/Architecture/ArchitectureTests.cs` (test): `BuiltWalls` solo lee valores publicados, sin estado de trabajo; se añaden uno a uno a la lista de lo que puede nombrar Presentation `TheGrass.Simulation.World.Terraforming.StandingWall`, `TheGrass.Simulation.World.Terraforming.WallStretch` y `TheGrass.Simulation.World.Terrain.Elevation`. La sesión que la implemente lo reclama junto con el resto.

## Fuera de alcance
Dibujar ([088d4b](historia-088d4b-el-muro-levantado-se-dibuja.md)). Muros a medio levantar (no retienen hasta estar terminados).

## Dependencias
Terraformación [050c](../terraformacion/historia-050c-el-muro-publica-la-linea-dibujada.md).
En serie con render [023c](../render-del-terreno-y-camara/historia-023c-caminos-de-la-partida-en-el-valle.md) (le añade un parámetro al mismo constructor de `ValleyTerrainFeed`), render 042 (si lo toca) y vegetación 031 (`ValleyTerrainFeed.cs`).

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~BuiltWalls|FullyQualifiedName~ValleyTerrainFeed" -m:1` → `Con error: 18, Superado: 9`. La entrega de `ValleyTerrainFeed` falla por aserción (`Frame_APublicationWithWalls_HandsItToTheBuiltWallsBeforeReleasingIt`: `Assert.Equal() Failure: Collections differ. Expected: [1], Actual: [0]`); los de `BuiltWallsTests`, por `System.NotImplementedException` en `BuiltWalls.Take`/`Apply`.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: se ve en la 088d4b.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
