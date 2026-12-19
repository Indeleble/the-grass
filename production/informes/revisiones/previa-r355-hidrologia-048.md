# Revisión previa a integrar: sesion/r355-hidrologia-048

> **Estado**: borrador · **Fecha**: 2026-12-19 · **Revisor**: r364-previa-r355 (solo lectura, Opus) · **Rama**: `sesion/r355-hidrologia-048` (fb19f667, 6 commits) · **Historia**: `production/stories/hidrologia/historia-048-el-agua-ve-las-obras-guardadas.md` · **Origen**: S1 de `2026-12-19-hidrologia-revision-independiente.md`

## Filtro sin modelo
- `tools/comprobar-premisas.ps1` sobre `WaterProcesses.cs`, `WaterSaving.cs` y `SessionWater.cs` (worktree r355): sin hallazgos.
- Batería: el último registro (`baterias/2026-12-16-bateria-b.md`, a0763b0b) es anterior a la rama; vale la rápida de la sesión (Simulation 8678/8678; lentas de `Water` y `Session` en verde). No se ha compilado ni pasado tests aquí.

## Lo comprobado (sin defecto)
- **Una sola emisión, en orden de celda.** `LoadedBedEdits.Take()` vacía lo pendiente en el primer `water.inputs` (`WaterProcesses.cs:57-62`, `:384`); `EditsOf` se llama una vez por paso (`:371`). `StateSectionSet.Restore` llama a `RebuildDerived` una vez por carga (`StateSectionSet.cs:73-76`), y cada carga monta una sesión nueva con fuentes nuevas: cargar dos veces no repite nada. Guardar justo tras cargar no guarda lo pendiente (no entra en la sección); la nueva carga lo recalcula. No hay carga «a mitad de paso»: se guarda entre pasos y las sumas en vuelo van en la sección. Peticiones abiertas y retiradas en vuelo no tocan el lecho. Bucle ascendente sobre un arreglo, `List` sin hash; la unión la ordena y deduplica `WaterElevationEdits.From`.
- **Orden de la reconstrucción.** `Effective` solo lee `_surface` y `_obstacleRises` (`TerrainGrid.cs:79`), rellenos en `ImportState`; no depende de los bits de canal de `TerrainGridSaving.RebuildDerived`. Además `world.terrain` < `water` en orden ordinal.
- **Sin falsos positivos.** `MountedBed` es el mismo arreglo `BedOf(terrain)` con que se construyó el solver (`SessionWater.cs:43-50`), leído con el mismo `Effective`: no hay redondeo posible. Toda celda que difiere es una cota que el solver no tiene; la emisión nunca es de más. El solver copia el lecho (`CpuWaterSolver.cs:84`, `GpuWaterSolver.cs:63`): `MountedBed` no cambia con las ediciones.
- **CA-H048-3 es una prueba real**, aunque pasara antes: mata la mutación «comparar con otra referencia» (p. ej. `ReferenceSurface` o `default`), que emitiría celdas. El hash no detectaría falsos positivos (una edición igual al lecho no cambia nada); lo detecta el `Assert.Empty`.
- **Tests que fallan de verdad.** CA-H048-1 compara lámina y hash 20 pasos después y exige que el agua llegue a la zanja; CA-H048-2 exige exactamente las celdas 33 (zanja) y 34 (obstáculo) y nada en la segunda entrada. Con `RebuildDerived` vacío fallan por aserción (Fallo inicial anotado con valores). El `fix` de la cota por celda tiene su test antes (377e5d4b → 180dee60).
- **`IWaterSolver` no cambia; la GPU recibe lo mismo** por `ElevationEdits` (`GpuWaterSolver.cs:145-147`), aplicado antes del primer subpaso como en la CPU; tras `Load` los dos activan todo. Riesgo GPU sin test: bajo, la aplicación de ediciones ya está en la batería de equivalencia; la propuesta 4 de la autorrevisión basta.
- **Guardado:** no se escribe nada nuevo; `CurrentVersion` sigue en 4 y el hash de partidas guardadas no cambia.
- **Refactor:** sin reservas por paso: `Take()` devuelve `[]` (arreglo vacío compartido) y el camino sin cambios devuelve `[]`. La unión `[.. resent, .. changed]` reserva una vez, solo en el primer paso tras una carga con obras.
- **`WaterInputSources`** es público, pero solo lo construyen `SessionWater` y los tests: el parámetro nuevo no rompe a nadie.
- **Ficha:** 3 archivos de producción (contados), Evidencias con Fallo inicial y Verde final, `## Revisión de código` escrita. El hash del día 1 con SimCli queda como pendiente de la principal (regla 3; no es hallazgo).

## Hallazgos

### m1 — Menor: la unión de lo pendiente de la carga con los cambios de la fase 1 no tiene test
- **Dónde:** `WaterProcesses.cs:384-395` (`return WaterElevationEdits.From(sources.Terrain, [.. resent, .. changed])`); tests en `SessionContinuityTests.cs` (los tres nuevos no editan nada en el primer paso tras la carga).
- **Escenario:** una partida se guarda con una excavación en curso o un comando de obra en la cola; en el primer paso tras la carga la fase 1 cambia otra celda. Es el caso habitual, no un borde. La mutación «en el primer paso devolver solo `resent`» (o solo `changed`) pasa todos los tests: la celda editada en ese paso no llegaría al agua y la partida cargada divergiría sin que nada se pusiera en rojo.
- **Arreglo:** un test (en `WaterProcessesTests` con `TestWorld` o en `SessionContinuityTests`) que, tras `RebuildDerived`, edite otra celda en el primer paso y exija las dos ediciones (y una sola si es la misma celda), en orden.

### m2 — Menor: el lecho montado se retiene toda la partida para usarlo una vez
- **Dónde:** `WaterProcesses.cs:25` (`MountedBed` en el registro de fuentes) y `SessionWater.cs:107`.
- **Escenario:** un `Elevation[]` de 4 B por celda vive mientras dure la partida y solo se lee en `RebuildDerived`. Cifra real (`agua-nucleo.md:41`): 4 km son 2000 × 2000 = 4 M celdas → **16 MB**; 8 km → **64 MB** (no 64 MB a 4 km). Duplica `InitialTerrain.Surface`, que la petición ya retiene. En una partida nueva no sirve para nada.
- **Sobre la alternativa:** `InitialTerrain.Surface` da hoy lo mismo (`GameSession.cs:85-89`: el agua se monta justo después de `new TerrainGrid(request.Terrain)`, sin obstáculos, y la rejilla copia la superficie, `TerrainGrid.cs:42`), sin memoria extra, pero ata la corrección a ese invariante. La elección de la sesión (lecho exacto) es la más segura; lo que sobra es retenerlo.
- **Arreglo recomendado:** conservar la referencia exacta y soltarla tras su único uso: que `LoadedBedEdits` reciba el lecho al construirse y lo libere en el primer `Take()` (una carga solo entra en una sesión recién montada; `TerrainGridSaving.ImportState` ya rechaza una rejilla editada). Mismos archivos; el test de la cota por celda sigue valiendo.

### Fuera de la rama (no cuenta)
- `StepClockTests.Frame_RunningClock_AllocatesNothingOverSixHundredFrames(5)`: **no es regresión**. La rama no toca `src/Game` ni `tests/Presentation.Tests` (`git diff --stat` vacío), y el reloj no usa el agua. La prueba mide `GC.GetAllocatedBytesForCurrentThread` alrededor de `Clock.Frame()` (`StepClockTests.cs:194-196`), sin reloj real; bajo carga, una inicialización perezosa o el cambio de nivel del JIT dentro de la ventana medida puede asignar en ese hilo. Pasó 13/13 aislada. **No está registrado:** TD-396 es otro test y TD-476 y TD-516 están resueltos. Para la principal: abrir una TD («rojo falso bajo carga», disparador: el próximo fallo; arreglo probable: calentar con unos fotogramas más antes de medir o repetir la medida).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
