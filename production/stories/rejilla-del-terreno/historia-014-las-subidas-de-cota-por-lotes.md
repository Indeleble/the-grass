# Historia 014: Las subidas de cota se aplican por lotes

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`) · **Estado**: En curso · **Rama**: sesion/r874-rejilla-014 · **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda T28 de `triaje-cierre-2026-12-26.md`. **Paga**: TD-346
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), cota efectiva · **ADR**: ADR-0008 D6, D7 y D9 (aprobado)
> **Versión del manifiesto**: 2026-12-12b
> **Cambia la simulación**: solo el coste; el resultado, el hash y el guardado no cambian.

## Defecto comprobado en el código (`42b37fe0`, sin ejecutar)
`World/Terrain/ObstacleRiseRow.cs:25-51`: `ObstacleRises.Set` inserta o borra una fila cada vez y desplaza las siguientes. `TerrainGrid.SetRises` (`TerrainGrid.cs:160-169`) la llama celda a celda: una edición de n celdas sobre m subidas puestas cuesta n·m. Las celdas ya llegan ordenadas (`TerrainEditor.InCanonicalOrder`).

## Criterios de aceptación
- [ ] CA-H014-1: `ObstacleRises` recibe un lote ordenado y lo aplica en una sola pasada sobre la tabla (fusión), y devuelve las celdas cuya subida cambió, en orden de celda.
- [ ] CA-H014-2 (propiedad, semilla fija): para lotes con altas, cambios, bajas a 0, valores sin cambio y celdas repetidas, la tabla y las celdas cambiadas son las mismas que aplicando `Set` celda a celda (con una celda repetida manda la última, como hoy). La referencia del test es un modelo propio.
- [ ] CA-H014-3: un lote vacío o sin cambios no altera la tabla ni anota cambios de relieve.
- [ ] CA-H014-4: se mide antes y después, y se anota en la ficha, el tiempo de 10 000 altas sobre 10 000 filas intercaladas. Sin umbral en el test.

## Archivos (2)
- `src/Simulation/World/Terrain/ObstacleRiseRow.cs`
- `src/Simulation/World/Terrain/TerrainGrid.cs`
- `TerrainEditor.cs` (lista del triaje) no cambia: ya entrega el lote ordenado. Si la fusión pide un método en `Entities/ColumnStorage.cs`, son 3.

## Dependencias
Ninguna. La carga (`TerrainGridSaving.cs:153-166`) añade en orden y sigue usando `Set`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (firmas inertes), `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ObstacleRiseBatchTests|FullyQualifiedName~ColumnStorageTests.ReserveRows"`: 3 fallan, 2 pasan (los dos casos de CA-3, que un cuerpo inerte cumple).
- `ReserveRows_ThenThatManyAppends_GrowsOnlyOnce`: `Assert.Equal() Failure: Values differ. Expected: 1 Actual: 4`
- `Apply_RandomBatches_MatchSettingEveryCellInTurn`: `Collections differ. Expected: [CellIndex { Value = 37 }] Actual: []`
- `Apply_ABatch_MergesItAndReturnsTheChangedCellsInOrder`: `Collections differ` (la tabla no cambia).

**Medida (CA-H014-4)**: 10 000 altas intercaladas sobre 10 000 filas, mapa de 256×256, Release, `TerrainEditor.Apply` entero (ordenar incluido), mediana de 7 pasadas en el mismo proceso, con la prueba temporal que no se confirma: antes 11,2 ms · después 5,2 ms.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
