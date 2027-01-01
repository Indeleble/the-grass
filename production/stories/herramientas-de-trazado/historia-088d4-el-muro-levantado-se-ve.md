# Historia 088d4: Los muros levantados, leídos de la publicación

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-30)
> **Rama**: sesion/r999-088d4
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r999: implementada)

## Problema
Un muro terminado es una elevación de obstáculo y la capa del relieve solo lleva la superficie: tras confirmar, la presa **desaparece de la pantalla** aunque el agua se quede detrás. `PublishedEarthworks.Walls` da las secciones terminadas (`StandingWall`) y, desde la [050c](../terraformacion/historia-050c-el-muro-publica-la-linea-dibujada.md), el trozo de línea dibujada de cada una; la vista no las lee.

## Decisión del usuario (2026-12-25)
El muro construido se dibuja igual que el alzado previo, pero sólido, siguiendo la línea que se dibuja.

**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 y 23 · **ADR**: ADR-0010, ADR-0016 (aprobados) · **APIs de Godot**: ninguna

## Criterios de aceptación
Cada uno con su test antes que la implementación.
- [x] De una lista de `StandingWall` salen recorridos (puntos en metros y coronación) sobre su `Line`, no sobre los centros de las celdas. Lista vacía: ninguno. — `Take_NoWalls_GivesNoRuns`, `Take_ASection_RunsOnItsLineAndNotOnTheCentreOfItsCell`
- [x] Los trozos del mismo encargo, misma coronación y con un extremo común forman un solo recorrido; un quiebro conserva su vértice. Un hueco (demolido o sin sección) parte el recorrido. Un muro a 30° no sale escalonado. — `Take_PiecesThatShareAnEnd_…`, `Take_AClosedWall_…`, `Take_ThreePiecesThatMeet_…`, `Take_PiecesOfAnotherOrderOrCrown_…`, `Take_AGap_SplitsTheRun`, `Take_AWallAtThirtyDegrees_DoesNotStep`
- [x] Una sección sin `Line` (guardado anterior) da un recorrido de una celda por su centro, perpendicular a `Facing`. — `Take_ASectionWithoutALine_…` (cuatro orientaciones)
- [x] Una publicación sin una sección demolida ya no la tiene; una sin `PublishedEarthworks` conserva lo anterior; si los muros no cambian, el resultado es el mismo objeto (sin reservar memoria por fotograma). — `Apply_APublicationWithoutADemolishedSection_…`, `Apply_APublicationWithoutEarthworks_…`, `Apply_UnchangedWalls_…`, `Take_TheSameWalls_…`
- [x] `ValleyTerrainFeed` entrega cada publicación antes de devolverla, con cualquier herramienta abierta o ninguna. — `Frame_APublicationWithWalls_HandsItToTheBuiltWallsBeforeReleasingIt` (el valle aún no crea `BuiltWalls`: lo monta la 088d4b)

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
**Verde final** (2026-12-27): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 3175/3175, Simulation 10908 superadas, 1 omitida (ya lo estaba), 0 fallos. Lentas de `Tools` y `View` de Presentation en Release: 6/6. Tras quitar después un `using` de test: `BuiltWalls` 18/18. `dotnet format --verify-no-changes` sin cambios. Sin soak (no cambia la simulación).
**Commits**: test `18071f2c5` → feat `a41b89e99` → test (using) `5656079d0`.
**Deuda**: `comprobar-deuda.ps1` solo señala TD-479 por carpeta (`Architecture/`); su disparador (un lector nuevo con `Span<T>`) no se cumple: `BuiltWalls` no es un lector de la simulación.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] Un recorrido termina en una bifurcación (tres o más trozos en un punto): una sola polilínea no puede seguir por dos ramas.
- [PREGUNTA: aplicada la recomendada] Un muro cerrado sale como un recorrido que acaba en su punto inicial.
- [PREGUNTA: aplicada la recomendada] La sección sin `Line` mide lo que dice su orientación (`StepGeometry.LengthMm`: 2 m, o 2,83 m en diagonal).
- La coronación se compara exacta: un muro que sigue el terreno da un recorrido por cada nivel de coronación (es lo que pide el criterio 2).

## Revisión de código
Autorrevisión de la sesión r999 (2026-12-27), tras `comprobar-antes-de-revisar.ps1` (premisas, historias y documentos sin hallazgos; el `using` sin uso, quitado). No sustituye a la revisión independiente.
- **Arquitectura**: Presentación solo lee valores publicados; `ArchitectureTests` admite por su nombre `StandingWall`, `WallStretch` y `Elevation`. Sin Godot. Sin números de diseño (solo conversión de unidades).
- **Determinismo y orden**: el orden de los recorridos sale del de las secciones publicadas, nunca del del diccionario.
- **Memoria**: con muros sin cambios no se reserva nada (test).
- **Excepción a los umbrales**: el constructor de `ValleyTerrainFeed` pasa a 6 parámetros. Se justifica: los tres opcionales son consumidores independientes de la publicación, con el mismo patrón que ya había; agruparlos obliga a tocar `ValleyView.cs`, fuera de esta historia.
- **Para la 088d4b**: crear `BuiltWalls` en la composición del valle y pasarlo al `ValleyTerrainFeed` (`walls:`).
- Sin defectos abiertos.
- Arreglo corto (2026-12-27), menor de la revisión previa: `BuiltWalls.Take` guarda el array nuevo aunque su contenido sea igual, para recuperar el atajo por referencia; sin cambio observable (commit `refactor`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: se ve en la 088d4b.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
