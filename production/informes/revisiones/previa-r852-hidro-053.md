# Revisión previa: r852-hidro-053 (`main...sesion/r852-hidro-053`, `8eb4dbe8`)

> **Fecha**: 2026-12-26 · **Sesión**: r853 (solo lectura, sin `dotnet`, arnés ni subagentes) · **Pasada**: 1.ª, completa
> **Historia**: hidrología 053, contratos de `RequestSheet` y `Load` del solver (TD-426)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
Deuda solucionable pendiente: 2

Los cinco son menores. Ninguno se da hoy en el juego. La deuda pendiente son H2 y H5, ya contados como hallazgos.

## Hallazgos
**H1 (menor). Tras `Load`, la lámina de un paso que aún no ha empezado puede salir con el agua cargada.** `CpuWaterSolver.cs:220` y `GpuWaterSolver.cs:227`.
- `_step` no se reinicia al cargar y esas dos líneas no miran si algún paso ha empezado desde la carga.
- Escenario: pasos 1 y 2, `Load`, `RequestSheet(2)`, `BeginStep(2)`, `Advance`. La lámina se copia en el acto y llega como «paso 2» con el agua cargada; al acabar el paso 2 no se copia otra.
- `AfterALoad_TheSheetOfAnEarlierStepIsAdmitted` no lo ve: prueba -1, 0 y 1, y solo que no lance.
- Arreglo: copiar en el acto solo si `_begunSinceLoad` (gemela) o `_begunStep` (GPU) dice que el paso ha empezado. Test antes, en la gemela y en `sheet-of-a-past-step`, que compare el agua de la lámina con la del final del paso 2.

**H2 (menor, anterior a la rama). La gemela fallida acepta la petición de lámina en silencio y la GPU lanza.** `CpuWaterSolver.cs:211`, frente a `GpuWaterSolver.cs:226`.
- Tras un `Advance` que falla a mitad, `RequestSheet(_step)` se apunta y no llega nunca: es el silencio que la 053 quiere quitar. Si lo que falla es `RunSoil` o `FinishStep` (`:278-279`), `_pendingSubsteps` ya es 0 y se entrega una lámina de medio paso.
- `TryTakeSheet`, `WaitSheet`, `TryTakeSummary` y `WaitSummary` tampoco miran `_failed` en la gemela; en la GPU, sí.
- Arreglo: `ThrowIfFailed()` en los cinco, con su test, y ponerlo en `IWaterSolver` (ver H4).

**H3 (menor, test). Nada prueba en la GPU la carga tras un fallo con subpasos pendientes.** `GpuWaterSolver.cs:120-123`.
- Los casos con fallo y `Load` posterior (`begin-failure-*`, `invalid-*`) cargan con `_pendingSubsteps == 0`. Si se quitara el `if (_failure is null)`, todos seguirían pasando y se perdería la vía de recuperación de CA-H053-2. En la gemela sí está cubierto (CA-HID041-3).
- Arreglo: caso del arnés con paso 1 inválido sin recoger su resumen, `BeginStep(2)`, `Advance(1)`, `WaitSummary(1)` lanza, y `Load` y un paso posterior funcionan.

**H4 (menor). Comentarios desfasados.**
- `IWaterSolver.cs:15`: `Load` es «the only way back after a failed `Advance`». Desde la 054, también tras un `BeginStep` o un `Load` que fallan a medias, o un resumen inválido.
- `IWaterSolver.cs:22`: `BeginStep` solo cita el `Advance` fallido; falta que lanza con subpasos pendientes.
- `IWaterSolver.cs:26-28`: la lista de lo que lanza un solver inválido no incluye láminas ni resúmenes (va con H2).
- Ficha, «Revisión de código»: habla de «los dos llamadores de `WaterSimulation.RequestSheet`». Hay uno, `WaterPublication.cs:38`; los demás llaman a `WaterPublication.RequestSheet`, que solo pone una marca.

**H5 (menor). Código de test duplicado.**
- `SolverContractTests.cs:132` añade otra copia de `AssertSameState`, igual a la de `SolverFailureTests` y `CpuWaterSolverFlowTests` (hay otra en `CpuWaterSolverDeterminismTests`). Llevarla a un sitio común, p. ej. `WaterTestValley`.
- `ContractCases.cs:97` (`Refused`) repite `ReadbackCases.Throws<T>` (`:482`). Compartir esa.
- En un commit `refactor(...)` aparte.

## Comprobado, sin hallazgos
- **Contrato:** la gemela y la GPU rechazan lo mismo: paso anterior al último comenzado desde la carga, y `Load` a medias con el solver sano, antes de tocar nada. Un `BeginStep` rechazado no cambia el último paso.
- **Llamadores de lámina:** `water.publish` va después de `water.step` en el mismo paso, así que siempre se pide el paso recién empezado. No puede lanzar.
- **Llamadores de `Load`:** el constructor de `WaterSimulation`, `WaterSaving.ImportState` y `SessionWaterSettlement.Settle`. `StepProcess` agota los subpasos antes de volver, luego cargan en frontera. `WaterSimulation.Load` no cambia nada suyo antes de que el solver acepte.
- **Envoltorios:** `RiverlessWaterSolver` y `RenderThreadWaterSolver` delegan sin más, y `GpuRenderThread` devuelve la excepción original.
- **Carga tras fallo:** la gemela limpia `_failed`; en la GPU, una carga que falla a medias deja `_failure` puesto y la siguiente se admite.
- **`using` sin uso:** ninguno en los 7 `.cs` de la rama (por lectura).
- **TDD:** el commit `test(...)` va antes que el `feat(...)`, y el fallo inicial es de aserción.

## Filtro sin modelo y estado
- `comprobar-premisas.ps1` (`src/Simulation/Water`): sin hallazgos. `comprobar-historia.ps1 -Rama`: sin problemas.
- `git merge-tree` con `main` (`07114fd0`): sin conflictos. Worktree de r852 limpio.
- **No he ejecutado tests ni el arnés.** Las cifras en verde son las de la ficha.

## Deuda
- **TD-426 (EXACTA):** sus tres partes están atendidas (lámina pasada, `Load` a medias, resúmenes con test de caracterización). Se cierra al integrar, con H2 arreglado.
- **TD-434 (EXACTA) y TD-452 (CARPETA):** la rama no cumple sus disparadores. No se pueden resolver aquí: falta el molino y el saldo de agua.
- **TD-485 y TD-490 (CARPETA):** las recoge la 046b (`Lista`).

## Para la principal
- Tras los arreglos, repaso solo de lo cambiado. Al integrar: cerrar TD-426 y pasar la fila 053 de la épica a `Implementada`.
- Destinos del triaje del 2026-12-24 sin aplicar: la historia 036 no cita TD-452, y la épica `obras-hidraulicas` no tiene la fila del molino (TD-434).
