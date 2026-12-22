# Revisión previa a integrar: sesion/r613-018b2 (historia 018b-2a)

> **Fecha**: 2026-12-22 · **Revisor**: sesión r615-previa-018b2a (solo lectura, Opus) · **Diff**: `main...sesion/r613-018b2` (3 commits, `7289da86..377810ed`)

## Filtro sin modelo
- `comprobar-premisas.ps1 -Rama sesion/r613-018b2`: sin hallazgos.
- `comprobar-deuda.ps1 -Rama sesion/r613-018b2`: solo CARPETA TD-519 (`PivotMarker.cs`); la rama no toca la marca: disparador no cumplido.
- Batería: no ejecutada (sesión sin `dotnet`); la ficha anota la rápida en verde en `270d6fef`.

## Cadena botón → `roads.build` (comprobada leyendo el código)
`ToolPanel._confirm.Pressed` → `ConfirmPressed` (`ToolPanel.cs:120`) → `RoadToolSession` lo suscribe (`RoadToolSession.cs:23`) → `RoadToolFeed.Confirm` (solo abierta) → `RoadPlanController.Confirm` → `PlanConfirmation.Confirm` pide la revalidación → `Poll` en `RoadPlanController.Frame` → `Settle` → `Send` → `OrderTracker.Submit` → `game.Session.PlayerInbox` (`ValleyView.cs:166`). En la simulación, `BuildRoads.Register` (`SessionCommands.cs:74`), el códec (`:89`) y `BuildRoadHandler` (`SessionRoads.cs:87`) están montados en la raíz; `PlayerOutcomePublisher` (`SessionProcesses.cs:41`) publica los `CommandOutcome` del jugador, que ahora llegan a `OrderTracker.Read` por `RoadToolFeed.TryTakeNext`. **No falta cableado** para que la orden se aplique en la partida real; pausa y reanudar dependen de la cola de la simulación (CA-3, pendiente del usuario en el valle). La herramienta queda lista para otro plano: `Send` hace `TryDiscard(confirmed: true)` y el test lo comprueba (`HasPlan` falso, `PlanState.Empty`).

`OrderTracker.Read` no reserva por fotograma: corre por publicación tomada y recorre `Events<CommandOutcome>()`, un `ReadOnlySpan` (`StepPublication.cs:57`); con cero eventos no reserva nada.

TDD: `test(...)` (`7289da86`) antes de `feat(...)` (`270d6fef`); el fallo inicial anota aserciones (`Assert.Single`/`Assert.Empty`), no «no compila». Los dos negativos ya pasaban con el cuerpo vacío y la ficha lo dice: aceptable.

## Hallazgos

### M-1 (medio) — Confirmar y cerrar la herramienta antes de la revalidación: la orden no sale, o sale tarde, o se pierde en silencio
`RoadToolFeed.cs:89-92`: `_controller.Frame()` (y con él `PlanConfirmation.Poll`) solo corre con la herramienta abierta. Escenario: el jugador pulsa «Confirmar» y cambia en seguida de herramienta (atajo o barra) mientras la revalidación calcula. (a) El camino no se construye hasta que vuelve a abrir caminos, quizá minutos después y con el mundo cambiado. (b) Si al reabrir su primer clic cambia el plano antes del `Frame`, `Poll` descarta `_pending` porque `plan.Version != pending.Version` (`PlanConfirmation.cs`, `Poll`) sin `Outcome`: confirmó y no pasó nada, sin aviso. (c) Igual con `TakeBackSettledOrders`: un rechazo con la herramienta cerrada no devuelve el plano hasta reabrir. La autorrevisión lo dejó como observación para la 018b-2b; es un defecto del cableado de esta historia (que «Confirmar» envíe es su CA-1) y el arreglo es pequeño.
**Arreglo propuesto:** separar del `Frame` del controlador un `PollConfirmation()` (`_tool?.Confirmation.Poll()`) y llamarlo en `RoadToolFeed.Frame` en todos los fotogramas, abierta o cerrada (con nada pendiente no hace nada ni reserva). Test antes: `Confirm_ThenClosingBeforeTheRevalidation_StillSendsTheOrder` (confirmar, `Frame(false)`, `Finish`, `Frame(false)` → una orden en el buzón).

### m-1 (menor) — `OrderTracker.TakeSettled` reserva cada fotograma mientras hay una orden en cola
`OrderTracker.cs` `TakeSettled`: `FindAll` + `RemoveAll` con lambdas que capturan `toolId` crean una lista y dos cierres por llamada; `PlanConfirmation.Poll` lo llama cada fotograma mientras `_sentStrokes.Count > 0`. Con la partida **en pausa** una orden confirmada queda en cola indefinidamente → reservas por fotograma todo ese tiempo. El código es anterior, pero esta rama es la que lo pone en producción. **Arreglo:** salir con `[]` si `_settled.Count == 0` (test de reservas cero con una orden en cola, como `AFrameWithNothingNew_ChangesNothing_AndAllocatesNothing`). Un archivo; cabe en el presupuesto.

## Comprobado sin hallazgo
- `ReadOrders` también sin reglas (`_tool` nulo): correcto, ninguna orden queda en cola.
- Doble pulsación: `IsConfirming` la ignora. `Confirm` con la herramienta cerrada no hace nada, igual que deshacer y descartar.
- `Presentation` sin Godot; `Game` solo suscribe el evento. Sin valores de diseño nuevos.
- Eventos del panel sin desuscribir: la sesión vive lo que el valle (como los demás).

## Pendiente del usuario (no es hallazgo)
- CA-H018b-2a-3 en el valle: pasos 1-4 de la ficha (corriendo, en pausa y en rojo).

## Repaso de los arreglos (2026-12-22, `25f25bd9..13a06266`)
- **M-1, cerrado.** `RoadPlanController.PollConfirmation()` (`_tool?.Confirmation.Poll()`) lo usan `Frame()` y `RoadToolFeed.Frame` con la herramienta cerrada (`RoadToolFeed.cs:92-99`). Con ella cerrada el plano no cambia (deshacer, descartar y confirmar exigen `_open`), así que la versión pendiente sigue valiendo y la orden sale en el fotograma en que vuelve la revalidación; un rechazo devuelve el plano también cerrada. Con nada pendiente, `Poll` sale sin reservar. Test `Confirm_ThenClosingBeforeTheRevalidation_StillSendsTheOrder` (`0d3beb92`, antes del arreglo `74f65952`; fallo inicial `Assert.Single` vacío).
- **m-1, cerrado.** `TakeSettled` sale con `Array.Empty` si `_settled` está vacía; las lambdas pasan a `Take` para que el cierre no se cree al entrar (bien visto: con ellas dentro seguía reservando). Test de cero bytes con una orden en cola (`a10666ab`, antes de `5346e3ad`; fallo inicial 184 bytes).
- Ficha: archivos de producción 4 (≤ 5), evidencias y verde final anotados (rápida 2219 + 9086, build sin avisos, hash del día 1 igual). Sin hallazgos nuevos.

Veredicto: APROBADA
Hallazgos abiertos: 0
