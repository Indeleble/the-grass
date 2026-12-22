# Revisión previa: sesion/r638-2b (018b-2b-1 y 018b-2b-2)

> **Revisor**: sesión r640-previa-2b (solo lectura, Opus) · **Fecha**: 2026-12-22 · **Diff**: `main...sesion/r638-2b` (7 commits, `7a7417a9..5a0e1f7f`)

## Filtro sin modelo
- `comprobar-premisas.ps1 -Rama sesion/r638-2b`: sin hallazgos.
- `comprobar-deuda.ps1 -Rama sesion/r638-2b`: EXACTA TD-368 (`ArchitectureTests.cs`); CARPETA TD-479 y TD-519 (disparadores no cumplidos por esta rama: no toca lectores ni `PivotMarker`).
- Batería: no ejecutada (sesión sin `dotnet`); se fía de las evidencias de las fichas.

## Comprobado
- **Criterios con test**: 2b-1 CA-1..4 y 2b-2 CA-2..4 tienen test (`PlanConfirmationTests`, `RoadToolFeedTests`, `RoadRejectionTextsTests`). 2b-2 CA-1 (texto en `ToolPanel`/`RoadToolSession`, `Game`) es presentación pura: la parte lógica (la cola cambia el fotograma, se vacía al aplicarse) está en `AnOrderApplied_LeavesTheQueue_AndTheFrameSaysItChanged`; el resto, en la captura pendiente (CA-5), bien anotada.
- **TDD**: `7a7417a9` (test, firmas vacías) antes de `b8c6fc10`; `b5854112` antes de `4c1a99d4`. Fallos iniciales con aserción. Uno (`AnOrderRejected_…`) pasa ya con la firma vacía y la ficha lo declara.
- **Sin reservas por fotograma**: `Queued` devuelve la propia lista o `Array.Empty`; `TakeWhatIsShown` compara por referencia y por `long`; `IndexOf` sobre `record struct` no reserva; `StatusText` y `ToolPanelState` solo se construyen cuando `Frame` dice que cambió. `AFrameWithNothingNew_AndAnOrderQueued_…` lo mide con una orden en cola.
- **`Frame` cambia con la cola**: `RoadToolFeed.TakeWhatIsShown` añade `QueuedVersion` y `Outcome`; `QueuedVersion` es monótono (no se repite con el mismo número en cola: test propio). `Outcome` es la misma instancia mientras vale (`PlanConfirmation._outcome` / `_unavailable`), así que la comparación por referencia es correcta.
- **Textos en locale**: las 9 claves en `en` y `es`, `{count, number}` como el resto de PO; `RoadRejectionTexts` devuelve `TextKey` (sin literales en `Game`). Inglés británico correcto.
- **`ArchitectureTests`**: añadir `BuildRoadRejections` a `ConfirmsARoadsPlan` es **legítimo**: clase estática con dos `ReasonCode` puros, sin estado; la lista ya admite `BuildRoads` y `BuildRoadCommand`, que son del mismo archivo. `RejectionReasons` está en `Simulation.Commands`, espacio de vista ya permitido.
- **«Plano cambiado» / «no listo»** (recomendada aplicada): `StatusOf` mapea `Differs`, `NotSeen` y `QueryFailed`; `Sent` y `Problems` callan. Test por caso (`Theory`). La deduplicación con `query_failed` del plano evita la línea repetida. Coherente con la nota de la ficha.
- **Motivos**: `ReasonCode.None` → `withdrawn` (un `Withdrawn` llega sin motivo); `ResultChanged` (-1) no choca con los positivos de `roads.build`; código desconocido → `other`.
- Límite de archivos: 4 (2b-1) y 5 (2b-2) de producción.

## Hallazgos
- **m1 (menor) — descartado, motivo**: `ArchitectureTests.Presentation_ReadsNoWorkingStateOfTheSimulation` está en rojo en `b8c6fc10`, `816924f0`, `b5854112` y `4c1a99d4`, hasta `9ba62554`. La ficha 2b-1 lo documenta y el estado final está en verde; reescribir la historia exigiría rebase, que la sesión no puede hacer. Sin arreglo.
- (Sin hallazgo) Una orden `Rejected` sin motivo se leería como «Withdrawn»: es la correspondencia que pide CA-H018b2b1-3 y la ficha la anota como menor decidido. No hay ningún manejador de `roads.build` que rechace con `ReasonCode.None`.

## TD-368 (nota para la principal)
La rama no añade ningún `using TheGrass.Simulation.*` a `Game` (`RoadToolSession` y `ToolPanel` solo leen `Presentation`), así que **esta rama no cumple el disparador**. Pero el disparador literal («primera clase de `Game` que lea una publicación») **ya se cumplió en `main` antes**: `src/Game/Tools/RoadToolNode.cs:12` y `src/Game/Valley/ValleyView.cs:11` usan `TheGrass.Simulation.Publication` (`PublishedRoadNetwork`, `ISimulationView`). El escenario de riesgo **no se da**: `Simulation.Publication` es espacio de vista (no hay falso fallo, la prueba está en verde) y no hay ningún `global using` en `src/Game`. Recomendación (para el registro, de la principal): reescribir el disparador de TD-368 a «primer `global using` o alias en `Game`, o primer id de vista que la prueba marque por error», en lugar de pasarla a `Lista` (ver la memoria «comprobar el escenario de la deuda»).

Veredicto: APROBADA
Hallazgos abiertos: 0
