# Historia 048: Al cargar una partida, el agua ve las obras guardadas

> **Rama**: `sesion/r355-hidrologia-048` · **Última actualización**: 2026-12-19
> **Épica**: hidrología · **Estado**: Hecha (2026-12-25) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: hallazgo S1 (serio) de `2026-12-19-hidrologia-revision-independiente.md` (r354): `CpuWaterSolver.cs:84` (`_bed` solo se rellena en el constructor) y `:111-126` (`Load` copia el agua, no el lecho); igual en `src/WaterGpu/GpuWaterSolver.cs:63,106`; `SessionWater.cs:44` construye el solver con `BedOf(terrain)` al montar; `SessionLoad.cs:44` monta el valle de la semilla y luego importa las secciones; `TerrainGridSaving.cs:37-55` carga ediciones «sin anotar cambios»; `WaterSaving.cs:124` (`RebuildDerived`) no hace nada.
> **Especificación**: `agua/hidrologia` (aprobada) · **ADR**: ADR-0029 (criterio 4: guardar y cargar da el mismo hash), TR-guardado-002

## Criterios de aceptación
- [x] CA-H048-1 (test primero, `SessionContinuityTests`): cavar una zanja en una celda que moja el río, guardar, cargar, y comparar hash y lámina de agua N pasos después con la partida que no se guardó: iguales. — `SessionContinuityTests.SavedAfterADitchAndAnObstacleByTheRiver_GoesOnAsTheGameThatWasNeverSaved` (20 pasos tras la carga, con el río; comprueba además que el agua llegó a la zanja).
- [x] CA-H048-2: tras la carga, el primer `water.inputs` emite como `ElevationEdits` las celdas cuyo lecho efectivo difiere del generado (`RebuildDerived` deja pendiente esa emisión), sin cambiar `IWaterSolver`; sirve igual a CPU y GPU. — `SessionContinuityTests.Load_SendsTheEditedBedInTheFirstInputOnly` (exactamente las celdas 33 y 34, y nada en la segunda entrada). `IWaterSolver` no cambia; la GPU recibe lo mismo por la entrada (sin test de GPU propio: no se ejecutan en esta máquina sin Godot).
- [x] CA-H048-3: una partida sin obras no emite nada extra y su hash del día 1 no cambia (`b8dd4e089ab7259d` / `85298827815ebb70`). — `SessionContinuityTests.Load_OfAGameWithoutWorks_SendsNoEdit` (entrada vacía y mismo hash que la partida no guardada). En una partida nueva nada llama a `RebuildDerived` del agua, y el camino sin carga devuelve `[]` como antes. **Pendiente de la principal:** medir el hash del día 1 con SimCli al integrar (no se lanzó: ~28 min).
- [x] CA-H048-4: levantar un obstáculo (cota por encima de la generada) también queda cubierto. — el obstáculo de la celda 34 en los dos primeros tests.

## Archivos
Producción: ≤ 4 propuestos por la revisión (`WaterSaving.cs`, `WaterProcesses.cs` y, si hace falta exponer las celdas editadas, `TerrainGrid*.cs`). Recontar contra `main`; si salen más de 5, partir.

**Recuento contra `main` (2026-12-19, r355): 3 archivos de producción**, dentro del tope de 5 (confirmado al terminar):
- `src/Simulation/Water/WaterProcesses.cs`: `WaterInputSources` recibe el lecho sobre el que se montó el solver y lo guarda `LoadedBedEdits` hasta el primer paso; `water.inputs` emite una vez lo pendiente de la carga junto con los cambios de la fase 1; el constructor rechaza un lecho de otra malla.
- `src/Simulation/Water/WaterSaving.cs`: `RebuildDerived` anota las celdas cuyo lecho efectivo difiere del montado.
- `src/Simulation/Session/SessionWater.cs`: pasa a las fuentes el mismo `bed` con que construye el solver.
No hace falta tocar `TerrainGrid*.cs`: `ITerrainReader.Effective` basta. Tests: `tests/Simulation.Tests/Session/SessionContinuityTests.cs` y `tests/Simulation.Tests/Water/WaterProcessesTests.cs`.

## Dependencias
Depende de: 007, 008, 015, 016, 029f (hechas). Registro: `hallazgos-abiertos.md` (r354). Bloquea: 047, 033b, 034b.

## Decisiones propias
- La referencia es el lecho con que se construyó el solver (`MountedBed`, el `bed` de `SessionWater.Mount`), no `InitialTerrain.Surface`: es exacto aunque algo editara el terreno antes de montar el agua. Coste: un `Elevation[]` por celda (4 B/celda) hasta el primer `water.inputs`, que lo suelta (m2 de la revisión previa); una carga solo entra en una sesión que no ha dado pasos.
- Las celdas pendientes no se guardan: son derivadas; un guardado hecho justo tras cargar las recalcula al cargarse.
- Orden: celdas ascendentes por índice (bucle sobre el arreglo); la unión con los cambios de la fase 1 la ordena y deduplica `WaterElevationEdits.From`.

## Evidencias

**Fallo inicial** (commit `test(hidrologia-048)` 87b1bab8, sin implementación):
`dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~SessionContinuityTests"`
```
Con error SessionContinuityTests.SavedAfterADitchAndAnObstacleByTheRiver_GoesOnAsTheGameThatWasNeverSaved
   Assert.Equal() Failure: Collections differ
Expected: [0, 1884, 0, 3724, 3885, ···]
Actual:   [0, 1598, 0, 2888, 3218, ···]
Con error SessionContinuityTests.Load_SendsTheEditedBedInTheFirstInputOnly
   Assert.Equal() Failure: Collections differ
Expected: [BedElevationEdit { Cell = 33, Bed = 99000 }, BedElevationEdit { Cell = 34, Bed = 101000 }]
Actual:   ReadOnlyCollection<BedElevationEdit> []
Con error: 2, Superado: 7, Total: 9
```
La lámina de la partida cargada diverge de la que no se guardó: el agua no ve la zanja ni el obstáculo. `Load_OfAGameWithoutWorks_SendsNoEdit` (CA-H048-3) pasa ya: es la red que impide emitir de más.

Arreglo de la revisión (commit `test(hidrologia-048)` 377e5d4b): `WaterProcessesTests.Build_WithAMountedBedOfAnotherGrid_Throws` — `Assert.Throws() Failure: No exception was thrown / Expected: typeof(System.ArgumentException)`.

**Verde final** (tras `refactor` 112253c6):
- `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Simulation 8678 pasan, 0 fallan. Presentation 1869/1870: falló `StepClockTests.Frame_RunningClock_AllocatesNothingOverSixHundredFrames(5)` con otra sesión compilando a la vez; repetido aislado, 13/13 en verde. No toca el agua: intermitente por carga.
- Lentas: `Category=Slow&FullyQualifiedName~Water` 38/38; `Category=Slow&FullyQualifiedName~Session` 30/30.
- `dotnet format --verify-no-changes`: sin cambios. Build sin warnings (`TreatWarningsAsErrors`).
- `tools/comprobar-premisas.ps1` sobre los 3 archivos de producción: sin hallazgos.
- Soak: no lanzado (prohibido por tiempo en esta sesión); la principal mide el día 1 (`--seed 1 --days 1`) al integrar.

**Arreglos de la revisión previa (m1 y m2 de `previa-r355-hidrologia-048.md`)**

Fallo inicial (commit `test` c13b2652, sin el arreglo):
- m2: `WaterProcessesTests.FirstInput_ReleasesTheMountedBed(load: true/false)`: `Assert.False() Failure / Expected: False / Actual: True` en los dos casos: el lecho montado seguía vivo tras el primer paso.
- m1: `WaterProcessesTests.FirstInputAfterALoad_JoinsTheLoadedEditsAndThoseOfPhaseOne` es un test de caracterización: la unión ya funcionaba y el test pasa con el código de entonces. Su fallo se demuestra por mutación (abajo).

Mutaciones (2026-12-19, con el arreglo 62d4bcab aplicado y deshechas después; el árbol quedó limpio):
- m1, `EditsOf` con solo `[.. resent]`: falla `FirstInputAfterALoad_JoinsTheLoadedEditsAndThoseOfPhaseOne` (1 con error, 2 superados).
- m1, `EditsOf` con solo `[.. changed]`: falla el mismo test (1 con error, 2 superados).
- m2, sin `_mountedBed = null;` en `LoadedBedEdits.Take()`: fallan los dos casos de `FirstInput_ReleasesTheMountedBed` (2 con error, 1 superado).

Verde final (tras el `fix` 62d4bcab, sin otra sesión compilando):
- `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Simulation 8682/8682. Presentation 1869/1870: falló `StepClockTests.Frame_RunningClock_AllocatesNothingOverSixHundredFrames(5)` (TD-520, intermitente); repetido aislado, `StepClockTests` 13/13.
- Lentas: `Category=Slow&FullyQualifiedName~Water` 38/38; `~Session` 30/30.
- `dotnet format --verify-no-changes`: sin cambios. Build sin warnings.
- `tools/comprobar-premisas.ps1` sobre `WaterProcesses.cs` y `WaterSaving.cs`: sin hallazgos.

## Revisión de código
Fecha: 2026-12-19 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `WaterProcesses.cs`, `WaterSaving.cs`, `SessionWater.cs` (autorrevisión; falta la independiente previa a integrar)
1. `WaterProcesses` no comprobaba que `MountedBed` tuviera una cota por celda; con una lista corta, la carga dejaba celdas sin reenviar sin avisar — Consecuencia: divergencia silenciosa tras cargar si un montaje pasa otro lecho — Propuesta: arreglado en 377e5d4b (test) → 180dee60 (fix).
2. El nuevo `EditsOf` reservaba una lista vacía en cada paso sin cambios — Consecuencia: basura por paso en el bucle de la simulación — Propuesta: arreglado en 112253c6 (refactor).
3. Se retiene el lecho montado (4 B/celda) toda la partida — Consecuencia: memoria en mapas grandes — Propuesta: medir con SimCli; si pesa, comparar con `InitialTerrain.Surface` (ver Decisiones propias).
4. Sin test de GPU de la carga con obras — Consecuencia: la equivalencia CPU/GPU tras cargar se apoya en que la GPU aplica `ElevationEdits` igual que la CPU (ya probado por sus tests de equivalencia) — Propuesta: añadir el caso en la próxima historia que toque la batería de equivalencia de la GPU.

**Revisión independiente previa** (`production/informes/revisiones/previa-r355-hidrologia-048.md`, r364: CON DEFECTOS, 2 menores). Arreglados en la rama el 2026-12-19; falta el repaso del revisor:
- m1 (menor, la unión de lo pendiente de la carga con los cambios de la fase 1 no tenía test) — **cerrado**: `FirstInputAfterALoad_JoinsTheLoadedEditsAndThoseOfPhaseOne` (c13b2652); cae si `EditsOf` pierde cualquiera de las dos partes (mutaciones en Evidencias).
- m2 (menor, el lecho montado se retenía toda la partida para usarlo una vez) — **cerrado**: `FirstInput_ReleasesTheMountedBed` (c13b2652) → 62d4bcab: `WaterInputSources` pasa de record posicional a clase y solo `LoadedBedEdits` guarda el lecho, que suelta en el primer `Take()`. Cierra también el punto 3 de la autorrevisión.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (pendiente de la principal: día 1, semilla 1)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración. (autorrevisión hecha; falta la independiente)

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre (2026-12-25)
