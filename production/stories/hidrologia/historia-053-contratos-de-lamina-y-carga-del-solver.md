# Historia 053: Contratos de `RequestSheet` y `Load` del solver, sin silencios (deuda TD-426)

> **Épica**: hidrología · **Estado**: En curso · **Rama**: sesion/r852-hidro-053 · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: TD-426 (revisión de código de hidrología 002-004, hallazgo 6), vigente en `main` `af97825f` (r789): `CpuWaterSolver.RequestSheet` (`:199`) guarda un paso ya pasado y no lo captura nunca; `Load` (`:129-148`) pone `_pendingSubsteps = 0` y vacía `_summaries` aunque haya un paso a medias; `_summaries` solo se vacía al tomar o cargar.
> **Especificación**: `agua/hidrologia` (aprobada) · **ADR**: ADR-0001, ADR-0029
> **Última actualización**: 2026-12-23 (r713: creada)

## Criterios de aceptación
- [ ] CA-H053-1: `RequestSheet(step)` con `step` anterior al último comenzado (`_step`) lanza `InvalidOperationException` en la gemela y en la GPU (hoy se ignora sin avisar). `step == _step` con el paso a medias sigue esperando a su fin; un paso futuro sigue admitido. «Último comenzado» cuenta **desde la última carga**: tras `Load` no hay ninguno y se admite cualquier paso, como hoy. Ni la gemela ni la GPU reinician `_step` al cargar, y `WaterSimulation.RequestSheet` pide `_nextStep - 1`: sin esto, cargar un guardado anterior haría lanzar la primera lámina. Test también de eso (pasos, `Load`, pedir un paso menor: no lanza). Test antes: la aserción que falla es «no lanzó». En la GPU, caso nuevo del arnés `sheet-of-a-past-step`, con la gemela y la GPU.
- [ ] CA-H053-2: `Load` con subpasos pendientes y el solver sano lanza `InvalidOperationException` (como `ExportState`, `ThrowIfMidStep`); tras un fallo (`_failed`) sigue permitido, es su vía de recuperación. `[PREGUNTA: aplicada la recomendada: rechazar y no descartar en silencio; antes de implementar, Grep de los llamadores de Load (en `af97825f` `WaterSimulation.Load` tiene tres vías: el constructor de `WaterSimulation`, `WaterSaving.cs:59` y `SessionWaterSettlement.cs:20`; el arnés `SurfaceCases` carga con el paso terminado) para confirmar que todos cargan en frontera de paso; si alguno no, parar y consultar]` El rechazo no cambia nada: al terminar después los subpasos, el `ExportState` es igual, bit a bit, al de un solver que no recibió el `Load`. En la GPU, caso nuevo del arnés `load-mid-step`, con la gemela y la GPU.
- [ ] CA-H053-3: los resúmenes no tomados no se acumulan: un test (WaterSimulation, al menos 10 × R pasos) comprueba que tras cada paso `PendingSummaryCount` (propiedad interna solo para tests, en `CpuWaterSolver`) es ≤ 1 con la gemela directa, porque `WaterSimulation.ReadArrivedSummaries` recoge al empezar cada paso. Es de caracterización: nace en verde y se anota así en «Fallo inicial»; los fallos iniciales de la historia son los de CA-1 y CA-2. Se limita a la gemela: en la GPU el equivalente es `ReadsOwed`, que no distingue resúmenes de láminas. Si no se cumple, el arreglo es de quien toma (`WaterSimulation`): se anota y se consulta.
- [ ] CA-H053-4: el contrato queda en el comentario de `IWaterSolver` (por qué lanzan, no qué hacen).

## Archivos
Recontados contra `af97825f` (r789): 3 de producción.
- src/Simulation/Water/CpuWaterSolver.cs
- src/WaterGpu/GpuWaterSolver.cs (la lámina vive en la clase de la 052 si ya está integrada; entonces es ese archivo)
- src/Simulation/Water/IWaterSolver.cs
Tests: `tests/Simulation.Tests/Water/` (gemela) y el arnés de `WaterGpu` (paridad de los dos lanzamientos).

## Fuera de alcance
- TD-450 (cota de `Load`): descartada, ver el registro de deuda.
- Cambiar quién toma los resúmenes.

## Deuda
- Cierra TD-426. `comprobar-deuda.ps1` con los archivos de arriba.

## Dependencias
- Depende de: 002 de obras-hidráulicas integrada (cumplido), 052 (mismos archivos de la GPU). En serie con la 054 (`GpuWaterSolver.cs`).
- Conviene antes de la 010 de obras-hidráulicas (toca `CpuWaterSolver.cs`).
- Serie: 052 → 054 → 053 → obras-hidráulicas 011 → 012a (comparten `GpuWaterSolver.cs`; en serie, nunca en paralelo). La fila de la épica la escribe la principal al integrar.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SolverContractTests"`: 3 fallan, 4 pasan.
  - `SheetOfAPastStep_IsRefused`, `HalfWayThroughAStep_OnlyTheSheetsOfPastStepsAreRefused` y `LoadHalfWayThroughAStep_IsRefusedAndChangesNothing`: `Assert.Throws() Failure: No exception was thrown · Expected: typeof(System.InvalidOperationException)`.
  - En verde de partida: `AfterALoad_TheSheetOfAnEarlierStepIsAdmitted` (no regresión) y `SummariesNotYetUsed_DoNotPileUpInTheSolver` (CA-H053-3, de caracterización: nace en verde).
- Arnés, `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case sheet-of-a-past-step,load-mid-step` (con ventana):
  - `case sheet-of-a-past-step: FAIL - the twin took the sheet of a past step, with the last step ended`
  - `case load-mid-step: FAIL - the twin took a load half way through a step`
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Hash igual: solo lanza donde antes se ignoraba.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
