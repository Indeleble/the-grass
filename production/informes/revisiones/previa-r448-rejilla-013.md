# Revisión previa: sesion/r448-rejilla-013 (rejilla 013, opción B)

> **Revisor**: r450-previa-r448 (solo lectura, Opus) · **Fecha**: 2026-12-20
> **Diff**: `main...sesion/r448-rejilla-013`, 8 commits (`0ee22a28..2240c43f`), 4 archivos de producción, 12 de test.

## Filtro sin modelo
- `tools/comprobar-premisas.ps1` sobre `src/Simulation/World/Terrain`, `src/Simulation/World/Terraforming` y `src/Simulation/Session`: no encuentra nada.
- Batería: no se ha repetido. Se toma el verde de la ficha (Simulation 8759, Presentation 1881; lentas de Session 30/30).
- `tools/validar-docs.ps1` en el worktree de r448: 1061 archivos, 0 errores y 0 avisos.

## Comprobado (sin defecto)
1. **Corrección.** `StateSectionSet.Restore` (`StateSectionSet.cs:67-76`) importa todas las secciones antes de la primera reconstrucción.
   - `StockpilesSaving.RebuildDerived` (`:39-48`) cierra `ClosedCells()`, que solo incluye los montones con `ContentOf > 0` (`Stockpiles.cs:108-109`). Un montón vacío no cierra nada. La rejilla cargada parte del terreno inicial, sin `NoWalking` (`TerrainGridSaving.cs:52-55`), así que basta con poner el bit (OR).
   - `CloseToWalkingOnLoad` (`TerrainGridSaving.cs:79-86`) no llama a `ChangeRecorder`. El bit no entra en `LiveState` ni en la exportación, y la sección de montones no cambia: el hash y el formato quedan igual. Tanto CA-H013-3 como la propia lectura lo confirman.
   - Orden real: `resources` < `world.terraforming.stockpiles` < `world.terrain`. `ResourceState.RebuildDerived` (`RebuildStock`) va antes de que los montones lean el contenido. `TerrainGrid.RebuildDerived` corre después, pero `SetChannelBit` (`TerrainGrid.cs:235-244`) solo toca `ChannelCell` y conserva `NoWalking`.
   - El orden en que se cierran las celdas no importa (es un OR). Aun así, `ClosedCells` las ordena.
2. **Abstracción.** `ILoadedWalkingClosures` tiene un solo método y no puede cavar ni rellenar.
   - Tiene que ser pública por fuerza: aparece en el constructor público de `Stockpiles` (CS0051), no solo porque la usen las pruebas de `Presentation`.
   - La implementación explícita y su sitio en `TerrainGridSaving.cs`, sin hacer crecer `TerrainGrid.cs` (TD-348), son razonables.
3. **Guardado dañado.** Las dos excepciones del arreglo salen ya dentro de la reconstrucción de `world.terraforming.stockpiles`. `WorldLoader.cs:41-54` las captura como `InvalidDataException` y nombra esa sección.
   - Sin `89ea47aa`, `ResourceSites.Find` lanza `KeyNotFoundException` (`ResourceSites.cs:377-381`) y `_occupancy[cell]` lanza `IndexOutOfRangeException`. Los dos tests de `dca72674` fallan, como dice la ficha.
   - No queda ninguna otra excepción no capturada en esa ruta: `ReadCells` ya rechaza las celdas negativas o desordenadas (`StockpilesSaving.cs:119-124`), y `RowOf` sale de `Ids`.
4. **Criterios que pasaron al escribirse.**
   - `EmptyingAFullStockpile_ChangesTheHash` fallaría si el hash de recursos no incluyera el contenido de cada sitio: mueve lotes entre sitios sin cambiar los totales.
   - `ACellClosedOnALoad_…` fallaría si el cierre anotara cambios (`TouchedChunks`) o si el bit entrara en `WriteState`/`ExportState`. La aserción `StateVersion == 2` es trivial, pero no hace daño.
   - «Reconstruido = incremental» (`TheOccupancyOfALoadedGame_IsThatOfThePlayedOne`) compara la ocupación de todas las celdas y el hash. Su fallo con la reconstrucción vacía está anotado.
5. **Dobles y firmas.**
   - `RecordedClosures` (en `TerraformingSamples.cs`) y `NoClosures` (pruebas de `Presentation`, que no ven lo interno) no tienen efecto o solo registran.
   - `StockpilesSavingTests`: `WithSites(7)` crea los sitios 1-7, que comparten el guardado y el recargado. Sin eso, la reconstrucción no puede leer el contenido.
   - El hash fijado de CA-T022b-6 no cambia: la sección de montones no incluye los recursos. Ningún test cambia de significado.
6. **Forma.**
   - El test va antes que la implementación (`f7e1a2be` → `a9fac2f1`; `dca72674` → `89ea47aa`), con el fallo por aserción anotado.
   - 4 archivos de producción, sin números de diseño. Los comentarios explican el porqué. `TerrainGrid.cs` no se toca.

## Hallazgos
| # | Gravedad | Archivo:línea | Hallazgo y escenario | Estado |
|---|---|---|---|---|
| m1 | menor | commit `a9fac2f1`, `tests/Simulation.Tests/World/Terraforming/StockpilesSavingTests.cs:31,55` (en ese commit) | El commit `feat` deja en rojo las pruebas de `StockpilesSavingTests` que recargan montones con sitios que no existen. `Reload` → `RebuildDerived` → `ContentOf(SiteId 5)` sobre un `ResourceState` sin sitios → `KeyNotFoundException`. Los dobles se arreglan después, en el commit `test(...)` `6f8fc309` (su mensaje lo dice). Visto por lectura, no ejecutado. Consecuencia: un `git bisect` se para en un commit rojo que no es el culpable. | **Descartado (motivo):** reescribir el historial exige rebase, que `sesiones.md` prohíbe en una sesión en paralelo. El final de la rama está en verde. Se deja como aviso de práctica: los ajustes de los dobles van en el mismo commit que rompe su premisa. |

Notas que no son hallazgos de esta rama:
- **Montón vacío con una celda fuera del mapa.** No se valida, porque `ClosedCells` solo incluye los llenos. Un guardado así solo pasa la huella del pie si se fabrica con el hash rehecho, y ya ocurría antes de esta rama.
- **`NoClosures` duplicado** en las dos pruebas de `Presentation`. Sigue el patrón de `NoAudit`, que ya está igual en ambos archivos.

## Para la principal
- **Orden de reconstrucción (riesgo latente, no es defecto de hoy).** `roads.passability` se reconstruye antes que `world.terraforming.stockpiles`, por el orden ordinal (`StateSectionSet.cs:73-76`). `Passability.RebuildDerived` (`Passability.cs:88-105`) lee `NoWalking` para `RouteGrid` (`RouteGrid.cs:291`).
  - Hoy no está montada: nadie construye `Passability` fuera de `src/Simulation/Roads/`.
  - Propuesta: una deuda con archivos exactos `src/Simulation/Roads/Passability.cs` y `src/Simulation/Saving/StateSectionSet.cs`. Disparador: la historia que monte `Passability` en `GameSession`. Esa historia debe llevar un test de cruce: «montón lleno guardado y cargado → la ruta no pasa».
  - Arreglo posible: un orden declarado entre las reconstrucciones, o una segunda fase. ADR-0012 no fija ninguno de los dos.
- **TD-391 (EXACTA en `TerrainGridSaving.cs`).** Su disparador ya se cumplió, y ya está mitigada: cada carga construye una sesión nueva (`SessionLoad.cs:45`) y una carga fallida devuelve `Session: null` (`:57-59`). Propongo cerrarla con ese motivo. No le tocaba a esta rama pagarla.
- **TD-344 (carpeta).** No se dispara: `Stockpiles` recibe la interfaz estrecha, no la rejilla concreta. Sigue en «Espera».
- **TD-348.** No se dispara: la rama no añade estado a la rejilla (el bit es derivado) y no toca `TerrainGrid.cs`.
- **TD-390.** Queda pagada con la opción B.
- **CA-H013-5** (hash de SimCli del día 1): sigue pendiente de la principal. Por lectura se espera igual (`f0111ffd7b28c296`).

Veredicto: APROBADA
Hallazgos abiertos: 0
