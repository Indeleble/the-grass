# Historia 018b-2a: Cablear «Confirmar» en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r613-018b2
> **Capa**: Presentación
> **Tipo**: UI (lógica con test en Presentation)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Partición de la [018b-2](historia-018b-2-confirmar-en-el-valle.md) (10-11 archivos, r613). «Confirmar» no hace nada: nadie escucha `ToolPanel.ConfirmPressed` y `OrderTracker.Read` no se llama en producción. Especificación y ADR: los de la 018b-2.

## Criterios de aceptación
- [x] CA-H018b-2a-1: pulsar «Confirmar» con un plano sin problemas envía la orden (`roads.build`) y deja la herramienta lista para dibujar otro. Con el plano en rojo no envía nada. Test en `Presentation`. — `RoadToolFeedTests.Confirm_WithAPlanWithNoProblems_SendsTheOrder_AndLeavesTheToolReadyForAnother`, `Confirm_WithThePlanInRed_SendsNothing_AndKeepsThePlan`, `Confirm_WithTheToolClosed_SendsNothing`; el botón: `RoadToolSession` suscribe `ConfirmPressed` (sin test: nodo Godot, se ve en el valle).
- [x] CA-H018b-2a-2: cada publicación se entrega a `OrderTracker.Read`, también con la herramienta cerrada, sin reservar memoria por fotograma. — `RoadToolFeedTests.EveryPublication_ReachesTheOrderTracker_AlsoWithTheToolClosed`; sin reservas: `AFrameWithNothingNew_ChangesNothing_AndAllocatesNothing` sigue en verde, y `Read` solo corre por publicación tomada y recorre `Events<CommandOutcome>()`, un `ReadOnlySpan`.
- [ ] CA-H018b-2a-3: con la partida corriendo la orden se aplica en el paso siguiente; en pausa, al reanudar (regla 8). Se comprueba en el valle (captura o pasos para el usuario). — **Pendiente del usuario** (sesión sin captura del valle). Pasos:
  1. Abrir el valle, herramienta de caminos, dibujar un tramo corto en terreno llano y esperar a que el panel deje «Calculando…» sin problemas.
  2. Con la partida corriendo, pulsar «Confirmar»: el plano desaparece de la herramienta y en el paso siguiente aparece el camino construido.
  3. Pausar, dibujar otro tramo, «Confirmar»: el plano se va de la herramienta pero el camino **no** aparece; al reanudar, aparece en el primer paso.
  4. Dibujar un tramo con un problema (en rojo, p. ej. cruzando el río) y «Confirmar»: no se envía nada y el plano sigue en la herramienta. (La marca «en cola» y el motivo de un rechazo son de la 018b-2b: aún no se ven.)

## Archivos
Producción: 4 (`src/Game/Tools/RoadToolSession.cs`, `src/Presentation/Tools/RoadToolFeed.cs`, `src/Presentation/Tools/RoadPlanController.cs` y, por la previa m-1, `src/Presentation/Tools/OrderTracker.cs`). Test: `tests/Presentation.Tests/Tools/RoadToolFeedTests.cs`, `tests/Presentation.Tests/Tools/OrderTrackerTests.cs`.

## Fuera de alcance
Marca «en cola» y motivo del rechazo (018b-2b); teclado con diálogo abierto (018b-2c); Intro y clic derecho (081).

## Evidencias
**Fallo inicial** (commit `7289da86`):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadToolFeedTests" -m:1`, con `RoadToolFeed.Confirm()` vacío y sin `OrderTracker.Read`:
```
RoadToolFeedTests.EveryPublication_ReachesTheOrderTracker_AlsoWithTheToolClosed
   Assert.Empty() Failure: Collection was not empty
RoadToolFeedTests.Confirm_WithAPlanWithNoProblems_SendsTheOrder_AndLeavesTheToolReadyForAnother
   Assert.Single() Failure: The collection was empty
Con error: 2, Superado: 15, Total: 17
```
`Confirm_WithThePlanInRed_SendsNothing_AndKeepsThePlan` y `Confirm_WithTheToolClosed_SendsNothing` pasan ya con el cuerpo vacío: son los negativos (no enviar) y protegen la implementación.

**Verde final** (commit `270d6fef`): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Tools" -m:1`: 478 pasan, 0 fallan. `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2217 y Simulation 9086 pasan, 0 fallan (sin lentas tocadas: no cambia `data/` ni la simulación). `dotnet build src/Game/TheGrass.Game.csproj`: 0 advertencias, 0 errores. `dotnet format TheGrass.sln --verify-no-changes`: OK. `tools/comprobar-premisas.ps1` sobre los 3 archivos: sin hallazgos. SimCli `--seed 1 --days 1`: día 1 12:00 = `b8dd4e089ab7259d` (igual que antes); 24:00 = `85298827815ebb70`.

**Arreglos de la previa** (`previa-r613-018b2.md`, M-1 y m-1), cada uno con su test antes:
- M-1 — fallo inicial (`0d3beb92`): `RoadToolFeedTests.Confirm_ThenClosingBeforeTheRevalidation_StillSendsTheOrder` → `Assert.Single() Failure: The collection was empty`. Arreglo (`74f65952`): `RoadPlanController.PollConfirmation()`; `RoadToolFeed.Frame` lo llama con la herramienta cerrada (abierta ya lo hace `Frame()`).
- m-1 — fallo inicial (`a10666ab`): `OrderTrackerTests.TakeSettled_WithAnOrderQueuedAndNoneSettled_AllocatesNothing` → `Assert.Equal() Failure: Expected: 0, Actual: 184`. Arreglo (`5346e3ad`): sale con `Array.Empty` si no hay resueltas; las lambdas pasan a `Take` porque su cierre se crea al entrar en el método que captura `toolId` (con ellas dentro seguía reservando 24 bytes).
- Verde final (`5346e3ad`): `Tools` 480 pasan; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2219 y Simulation 9086 pasan, 0 fallan; `dotnet build src/Game/TheGrass.Game.csproj`: 0 advertencias, 0 errores; SimCli `--seed 1 --days 1`: día 1 12:00 = `b8dd4e089ab7259d` (igual); 24:00 = `85298827815ebb70`.

**Deuda** (`comprobar-deuda.ps1`): ninguna EXACTA; CARPETA TD-519 (`PivotMarker.cs`, valores de la marca de la órbita): su disparador no se cumple, esta historia no toca la marca.

**Decisiones propias:**
- `RoadToolFeed.Confirm()` no hace nada con la herramienta cerrada, como deshacer y descartar (`RoadToolFeed.cs`).
- `OrderTracker.Read` se llama desde `RoadPlanController.ReadOrders`, en `RoadToolFeed.TryTakeNext`, antes de `PublicationApplied`; también sin reglas (`_tool` nulo), para que ninguna orden se quede en cola (`RoadPlanController.cs`).

## Revisión de código
Autorrevisión (`/revisar-codigo`, sin subagente) tras el filtro sin modelo (premisas sin hallazgos; batería rápida en verde). **Aprobada**; la revisión independiente previa a integrar la reparte la principal.
- Arquitectura: `Presentation` sin Godot; `Game` solo suscribe el evento del panel. Sin estado de la simulación escrito: la orden va por `OrderTracker.Submit` → `IPlayerCommandInbox`.
- Sin reservas por fotograma: `Confirm` va por evento; `ReadOrders` por publicación, sobre un `ReadOnlySpan`.
- ~~Menor (observación, sin arreglo): confirmar y cerrar antes de la revalidación~~ → la previa lo subió a medio (M-1: la orden podía perderse si el primer clic al reabrir cambiaba el plano); arreglado en la rama, ver Evidencias.
- Revisión independiente previa (r615): CON DEFECTOS, M-1 y m-1, arreglados en `74f65952` y `5346e3ad`; falta el repaso del revisor.
- `ConfirmPressed`, como los demás eventos del panel, no se desuscribe: la sesión vive lo que el valle.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
