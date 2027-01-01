# Historia 014: Las subidas de cota se aplican por lotes

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`) · **Estado**: Hecha (2026-12-26) · **Rama**: sesion/r874-rejilla-014 · **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda T28 de `triaje-cierre-2026-12-26.md`. **Paga**: TD-346
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), cota efectiva · **ADR**: ADR-0008 D6, D7 y D9 (aprobado)
> **Versión del manifiesto**: 2026-12-12b
> **Cambia la simulación**: solo el coste; el resultado, el hash y el guardado no cambian.

## Defecto comprobado en el código (`42b37fe0`, sin ejecutar)
`World/Terrain/ObstacleRiseRow.cs:25-51`: `ObstacleRises.Set` inserta o borra una fila cada vez y desplaza las siguientes. `TerrainGrid.SetRises` (`TerrainGrid.cs:160-169`) la llama celda a celda: una edición de n celdas sobre m subidas puestas cuesta n·m. Las celdas ya llegan ordenadas (`TerrainEditor.InCanonicalOrder`).

## Criterios de aceptación
- [x] CA-H014-1: `ObstacleRises` recibe un lote ordenado y, si añade o quita más de 8 filas, lo aplica en una sola pasada sobre la tabla (fusión); si no, celda a celda. En los dos casos devuelve las celdas cuya subida cambió, en orden de celda. — `ObstacleRiseBatchTests.Apply_ABatch_MergesItAndReturnsTheChangedCellsInOrder`
- [x] CA-H014-2 (propiedad, semilla fija): para lotes con altas, cambios, bajas a 0, valores sin cambio y celdas repetidas, la tabla y las celdas cambiadas son las mismas que aplicando `Set` celda a celda (con una celda repetida manda la última, como hoy). La referencia del test es un modelo propio. — `Apply_RandomBatches_MatchSettingEveryCellInTurn`
- [x] CA-H014-3: un lote vacío o sin cambios no altera la tabla ni anota cambios de relieve. — `Apply_ABatchThatChangesNothing_LeavesTheTableAndReturnsNoCell` y `ObstacleRiseTests.Apply_ARiseThatChangesNothing_PublishesNothing`
- [x] CA-H014-4: se mide antes y después, y se anota en la ficha, el tiempo de 10 000 altas sobre 10 000 filas intercaladas. Sin umbral en el test. — ver Evidencias

## Archivos (4)
- `src/Simulation/World/Terrain/ObstacleRiseRow.cs`: `ObstacleRises.Apply`.
- `src/Simulation/World/Terrain/TerrainGrid.cs`: los cambios de capas salen de aquí (TD-348).
- `src/Simulation/World/Terrain/TerrainGridEditing.cs` (nuevo): esos cambios; `SetRises` usa el lote.
- `src/Simulation/Entities/ColumnStorage.cs`: `ReserveRows`, para reservar antes de escribir las dos columnas.
- `TerrainEditor.cs` (lista del triaje) no cambia: ya entrega el lote ordenado.
- Tests: `ObstacleRiseBatchTests.cs` (nuevo), `ColumnStorageTests.cs`, `TerrainEditorArchitectureTests.cs`.

## Dependencias
Ninguna. La carga (`TerrainGridSaving.cs:153-166`) añade en orden y sigue usando `Set`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (firmas inertes), `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ObstacleRiseBatchTests|FullyQualifiedName~ColumnStorageTests.ReserveRows"`: 3 fallan, 2 pasan (los dos casos de CA-3, que un cuerpo inerte cumple).
- `ReserveRows_ThenThatManyAppends_GrowsOnlyOnce`: `Assert.Equal() Failure: Values differ. Expected: 1 Actual: 4`
- `Apply_RandomBatches_MatchSettingEveryCellInTurn`: `Collections differ. Expected: [CellIndex { Value = 37 }] Actual: []`
- `Apply_ABatch_MergesItAndReturnsTheChangedCellsInOrder`: `Collections differ` (la tabla no cambia).

**Medida (CA-H014-4)**: 10 000 altas intercaladas sobre 10 000 filas, mapa de 256×256, Release, `TerrainEditor.Apply` entero (ordenar incluido), mediana de 7 pasadas en el mismo proceso, con la prueba temporal que no se confirma: antes 11,2 ms · después 5,2 ms.
**Verde final**:
- Rápidas de `TheGrass.sln` (`79027324`): 10 175 de Simulation (5 omitidas que ya lo estaban) y 2560 de Presentation, 0 fallan.
- Lentas de lo tocado: `Entities`, 5 pasan; `World.Terrain` no tiene ninguna.
- Tras el último cambio (`7b56b29f`): rápidas de `World`, `Entities` y `Architecture`, 1796 pasan; `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos.
- SimCli (`79027324`, semilla 1, `DOTNET_PROCESSOR_COUNT=8`): día 1 12:00 `1622e6deff71784a`, el mismo que dan las fichas de `main`. La ejecución se paró después; el punto de las 24:00 no se ha comprobado. Soak corto de la tanda: pendiente de la principal.

**Arreglos de `previa-r874-rejilla-014.md`** (H1, H2, H3):
- **Fallo inicial**: `Apply_ASmallBatchAtTheStartOfALargeTable_DoesNotCopyTheRows` (`Range: (0 - 1024) Actual: 80160`), `Apply_ALargeBatchThatAddsNoRow_DoesNotCopyTheRows`, 64 valores (`Range: (0 - 4096) Actual: 81216`), y `TheSearch_FindsAChangeThroughAnInternalSetter` (`Expected: [SetterMeddler] Actual: []`). Los dos primeros quedan en la teoría `Apply_NewValuesAtTheStartOfALargeTable_DoesNotCopyTheRows`.
- **H1**: un lote que añade o quita hasta 8 filas se aplica celda a celda, como antes; por encima se fusiona. Release, `DOTNET_TieredCompilation=0`, 10 000 filas, cambios al principio, µs por lote (celda a celda, que es lo de antes → `Apply`):

| Lote | Antes del arreglo | Después |
|---|---|---|
| 4 valores nuevos | 0,07 → 79 | 0,08 → 0,14 |
| 4 sin cambio | 0,07 → 5,4 | 0,07 → 0,12 |
| 4 altas y bajas | 60 → 74 | 55 → 54 |
| 16 valores nuevos | 0,33 → 74 | 0,30 → 0,63 |
| 16 altas y bajas | 219 → 74 | 217 → 70 |
| 128 altas y bajas | 1725 → 73 | 1715 → 71 |
| 10 000 altas sobre tabla vacía (ms) | 0,35 → 0,12 | 0,33 → 0,11 |

  Sin filas añadidas ni quitadas, `Apply` busca cada celda dos veces (contar y escribir): cuesta unas 2 veces lo de antes, menos de 3 µs de más con 128 celdas.
- **H2**: `ReserveRow` recupera el cuerpo de `main`; `ReserveRows` comparte `Grow`. `TablePerformanceTests`, sobrecoste de `Append` sobre la escritura directa (tope 10 %): `bool` 14,6 % (fallaba) → −3,4 %; `Id` 0,3 % → 1,9 %.
- **H3**: el test solo excluye los `get_`.
- **Verde final**: rápidas de `TheGrass.sln`, 10 178 de Simulation (5 omitidas) y 2560 de Presentation, 0 fallan; lentas de `Entities`, 5 pasan; `dotnet format --verify-no-changes` limpio.

**Deuda**: TD-346, TD-348 (`6be098ef`) y TD-344 (`79027324`, `7b56b29f`: test de arquitectura sobre IL) pagadas. TD-117 sigue en «Espera» (su disparador, bajar de ~1 ms por compactación, no se ha cumplido y `Compact` no se toca). Carpetas: TD-079, 080, 102, 128, 389 y 517 no se cumplen con esta rama; TD-342 (`FillStrata.cs`, no tocado): su disparador, generacion-del-mapa 020, figura `Hecha`; queda para la principal.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión, sin subagentes; la independiente, en `previa-r874-rejilla-014.md`) · Archivos: `ObstacleRiseRow.cs`, `TerrainGrid.cs`, `TerrainGridEditing.cs`, `ColumnStorage.cs` y sus tests
1. `Merged` pasaba del umbral de unas 30 líneas. — Arreglado en `7b56b29f` (`SetInTurn`).
2. El test de TD-344 enumeraba los métodos por nombre y no habría visto uno nuevo. — Arreglado en `7b56b29f`: vigila todo método `internal` de la rejilla salvo `Separates`.
- Determinismo: el lote llega ordenado por celda y unidades desde `TerrainEditor`; hash y guardado no cambian. La carga sigue usando `Set`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
