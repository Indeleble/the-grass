# Revisión previa: sesion/r493-triage-deuda

> **Revisor**: r495-previa-docs (solo lectura, Opus) · **Fecha**: 2026-12-20
> **Diff**: `main...sesion/r493-triage-deuda` (1 archivo: `production/informes/deuda/triage-2026-12-20.md`, 80 líneas)

## Filtro sin modelo
- `tools/validar-docs.ps1` en el worktree de la rama: 1070 archivos, 0 errores, 0 avisos.
- No hay código en la rama: sin premisas ni batería.

## Muestra comprobada contra `main` (Grep)
**(b) «ya resuelta, cerrar»: las 5 se confirman.**
- TD-266, 269, 273: `partners.Run`, `conceptions.Run` y `births.Run` están en `LifecycleDailyChain.Run` (`src/Simulation/Settlers/Lifecycle/LifecycleDailyProcess.cs:48-51`; el informe dice 49-51, la clase es `LifecycleDailyChain`, no `LifecycleDailyProcess`) y la cadena se monta de verdad en `src/Simulation/Session/SessionProcesses.cs:135`.
- TD-314: hay códec de `CreateFounder`, `Die`, `GiveBirth` (`LifecycleCommandCodecs.cs:55,68,79`) y `SetWorkday` (`NeedsCommandCodecs.cs:15`), registrados en `SessionCommands.cs:84-85`.
- TD-378: los cuatro comandos de `ReservationCommands.cs` tienen códec (`ReservationCommandCodecs.cs:40,57,72,87`), registrado en `SessionCommands.cs:87`.

**(a) «pasar a Lista»: las 6 se confirman.**
- TD-171: los tres archivos existen; no hay medida (no comprobable por Grep, se acepta).
- TD-204: `EvaluatorRules.CanWrite` (`tests/Simulation.Tests/Geometry/PlanEvaluationTests.cs:519-520`) solo mira eventos y propiedades con setter: un método mutador en un `I…Reader` pasa. `RoadPlanEvaluator : IPlanEvaluator<RoadPlan>` existe (`RoadPlanEvaluator.cs:18`).
- TD-303: `PathFootprint.cs` existe; sin medida.
- TD-465: en `src/Simulation/Roads` no hay ningún `Remove…` de nodos ni de caminos; `RemoveSection` (`RoadNetwork.cs:254`) y `DismantleRoadHandler` (`EditRoadHandlers.cs:334-413`, solo `Transition(…Dismantled)`) dejan los nodos.
- TD-466: `AddSection` (`RoadNetwork.cs:86-87`) va directo a `Insert` sin validar tipo ni modos.
- TD-460: `WorkOrders.Create(…, ReadOnlySpan<CellIndex> footprint = default, …)` (`WorkOrders.cs:93-95`).

Todos los archivos citados por las 6 historias propuestas existen.

## Hallazgos
| # | Gravedad | Archivo:línea | Hallazgo y escenario |
|---|---|---|---|
| M1 | medio | `triage-2026-12-20.md:24,71` | **H-RED choca con historias `Lista` ya escritas.** TD-468 ya tiene destino: CA-H061-5 de `herramientas-de-trazado/historia-061` (mismo `RoadPlanTopology.cs`). Y `RoadNetwork.cs`, eje de H-RED, lo tocan también la 060 (`Split`) y la 052a (rama r494). Si la principal escribe H-RED tal cual, dos fichas pagan TD-468 y tres compiten por `RoadNetwork.cs`. Arreglo: sacar TD-468 de H-RED (la cierra la 061) y ordenar H-RED **después** de 060 y 052a, o declararlo en la ficha. |
| M2 | medio | `triage-2026-12-20.md:39,73` | **H-TERRA duplica la 025.** TD-459 tiene como destino `terraformacion/historia-025` (Lista), y la 025 toca `WorkOrders.cs`, el mismo archivo que H-TERRA. El triage lo reconoce («025 ya es la historia») pero sigue listando 459 en H-TERRA. Arreglo: TD-459 se queda en la 025; H-TERRA = 458 + 460, y va antes o después de la 025, no a la vez. |
| m1 | menor | `triage-2026-12-20.md:26,72` | TD-372 apunta en el registro a `guardado-y-carga/historia-015` (Lista), que no la menciona. H-GUARDADO se la lleva sin decirlo: la principal tiene que cambiar el destino de la fila para que no quede en dos sitios. |
| m2 | menor | `triage-2026-12-20.md:22-23` | TD-465 y TD-466 tienen como archivo una CARPETA en el registro (`src/Simulation/Roads/`). La regla 4 de «Deuda técnica» pide archivos exactos. El propio triage da el exacto (`RoadNetwork.cs:254`, `:86`): la principal debería reescribir esas dos filas. |
| m3 | menor | `triage-2026-12-20.md:70-74` | Las listas de archivos no son exactas: H-GEO dice «3-4» (son 4: `StrokeFitting.cs`, `Biarc.cs`, `Simplification.cs` por TD-171 y `PathFootprint.cs` por TD-303), H-RED y H-TERRA usan «si hace falta» o «si 462», y H-HASH no nombra sus 3 (`DeferredDayState.cs`, `SimulationStep.cs`, `SimulationWorld.cs`). Con esa lista todas caben en ≤ 5, pero la ficha tiene que nombrarlos. |

Sin choques entre H-GEO, H-GUARDADO, H-HASH y H-TEXTOS: sus archivos no se solapan entre sí ni con las demás.

## Veredicto
Las clasificaciones de la muestra son correctas. Los defectos están en dónde acaba cada deuda (destinos duplicados y choques de archivos), no en el diagnóstico. Se arreglan editando el informe o como instrucción explícita a la principal en «Para la principal».

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
