# Historia 022: Ocupación y bloqueo por canal de la región, publicados

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-17)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r244-herramientas-022
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: informe de preparación del 2026-12-17. La tasación de un camino (`WorkOrderValidation.WhyNot`) pregunta a `ITerrainReader.Occupancy` (línea 285) e `ITerrainReader.IsColumnLocked` (línea 290), y ninguna de las dos cosas se publica: sin ellas la captura (015a) no puede dar lo mismo que el estado.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D8: lo que un evaluador lee debe estar publicado; ADR-0010 (aprobado) D8 y nota del 2026-12-02.
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-17)**: `TerrainPublisher` publica de la región solo la columna (`ColumnChunkSet`) y la reenvía por la versión de `TerrainLayerGroup.Column`; la ocupación tiene su propio grupo (`TerrainLayerGroup.Occupancy`) y `IsColumnLocked` se deriva de los canales (`TerrainGrid.cs:85`).

## Criterios de aceptación
- [x] CA-H022-1: GIVEN una vista que declara los trozos 3 y 4 como región THEN la publicación lleva, por celda de esos dos trozos y de ningún otro, los bits de `CellOccupancy` y si la columna está bloqueada por un canal, con los mismos valores que `ITerrainReader` en ese paso. — `Publish_ARegionOfChunksThreeAndFour_*`, `Publish_TheOccupancyOfEachCell_IsThatOfTheReader`, `Publish_TheLockOfEachCell_IsThatOfTheReader`
- [x] CA-H022-2: un cambio de ocupación sin cambio de columna reenvía el trozo; un canal nuevo o quitado en una cara de una celda del trozo (también si la cara es de una celda del trozo vecino) reenvía su bloqueo. — `Publish_AnOccupancyChangeWithoutAColumnChange_SendsTheChunkAgain`, `Publish_ANewChannel*`, `Publish_AChannelTakenAway_SendsTheLockAgainUnlocked`
- [x] CA-H022-3: sin cambios no se reenvía nada; con la región vacía no se publica nada; en pausa, una región nueva sale con `StandAt`, sin ejecutar pasos. — `Publish_NothingChanged_SendsNothingAgain`, `Publish_AnEmptyRegion_CarriesNeitherLayer`, `Publish_ARegionThatWasEmptiedAndComesBack_SendsBothAgain`, `PublishBetweenSteps_ANewRegion_DeliversBothWithoutRunningAStep`
- [x] CA-H022-4: el hash es el mismo con y sin región; lo publicado no se guarda. — `Publish_WithARegion_GivesTheSameHashAsWithoutOne`; no se añade estado al guardado

`[PREGUNTA: aplicada la recomendada: dos capas de byte por trozo (ocupación y bloqueo ya derivado), en vez de publicar la tabla de canales y derivar el bloqueo en la captura]`

## Archivos
Producción: 3, con tope de 5.
- src/Simulation/World/Terrain/TerrainViewLayers.cs (existe: dos ids)
- src/Simulation/World/Terrain/GroundRulesChunkSet.cs (nuevo: lee y escribe las dos capas)
- src/Simulation/World/Terrain/TerrainPublisher.cs (existe)
- tests/Simulation.Tests/Publication/ToolRegionGroundRulesTests.cs (nuevo; no cuenta)

## Fuera de alcance
Órdenes, muros y acopios (023 y 024); replicarlas en `Presentation` (015b-3); ya registrado el publicador, no se toca la raíz.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación.

**Fallo inicial** (solo tests y los dos ids de capa, sin comportamiento; compila):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ToolRegionGroundRulesTests"` → 16 fallan, 0 pasan. Aserciones que fallan:
- `Publish_ARegionOfChunksThreeAndFour_CarriesTheLockOfThoseTwoAndNoOther` (CA-H022-1): `Assert.Equal() Failure: Collections differ · Expected: [3, 4] · Actual: []`
- `Publish_ANewChannelOnAFaceOfTheWesternChunk_SendsTheLockAgain` (CA-H022-2): `Expected: [4] · Actual: []`
- `Publish_TheLockOfEachCell_IsThatOfTheReader` (CA-H022-1): `Assert.Single() Failure: The collection did not contain any matching items`

**Verde final** (`605386e4`):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8264 (Simulation) y 1481 (Presentation), 0 fallan; build sin warnings; `dotnet format TheGrass.sln --verify-no-changes` sin cambios.
- Lentas de publicación (`PublicationPoolTests`, en `Publicacion/`): 1 pasa. En `Terrain` no hay lentas con esa etiqueta.
- Hash montado sin cambios: SimCli `--seed 1 --days 1`, `day=1 time=12:00 step=360 total=f0111ffd7b28c296` (parada tras ese punto; sin soak).

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `TerrainViewLayers.cs`, `GroundRulesChunkSet.cs`, `TerrainPublisher.cs`, `ToolRegionGroundRulesTests.cs`
1. Las dos capas se reenvían por separado y la versión de `ColumnLock` es el máximo de `Faces` del trozo, su vecino oeste y su vecino norte — Consecuencia: si quien las replique espera que lleguen juntas o compara la versión con `Faces` del propio trozo, leerá bloqueos viejos o ninguno — Propuesta: deuda (disparador: historias 015a y 015b-3).

## Dependencias
- Depende de: 014b (hecha).
- Comparte `TerrainViewLayers.cs` y `TerrainPublisher.cs` con nadie abierto en esta épica.
- Desbloquea: 015a y 015b-3.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS).
