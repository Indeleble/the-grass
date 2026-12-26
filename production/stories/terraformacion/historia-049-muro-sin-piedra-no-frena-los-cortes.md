# Historia 049: Un muro sin piedra no frena los cortes que la producen

> **Épica**: terraformacion · **Estado**: Hecha (2026-12-26) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A1 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-457
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), regla 3 (con la excepción D36) · **ADR**: ADR-0016 (aprobado), D8
> **Rama**: sesion/r867-terra-045b · **Última actualización**: 2026-12-26
> **Cambia la simulación**: `SegmentOrder` no tiene llamador de producción; `AppendInServiceOrder` sí, y con H4 sirve antes los vaciados.

## Comprobado en el código
`World/Terraforming/SegmentOrder.cs` (`SegmentOrder.Of`) pone todos los muros antes que todos los cortes. Con un muro sin piedra y un corte de roca que la produce, la obra que siga ese orden se bloquea sola. Solo lo llaman tests (`SegmentPlanTests`, `EmptyingTests`).

## Criterios de aceptación
- [x] CA-H049-1: con un muro que espera piedra y un corte de roca en el mismo encargo, el corte de roca va antes que ese muro. Hoy falla: va después. Primero el parámetro nuevo, para que falle por aserción: lleva los muros que esperan piedra y qué cortes dan roca (`PlannedSegment` no lo dice, `SegmentPlan.cs:21`).
- [x] CA-H049-2: ese muro sigue antes que los rellenos.
- [x] CA-H049-3: los muros con piedra siguen antes que los cortes; los vaciados siguen primero.
- [x] CA-H049-4: con un corte de roca y un corte de tierra junto a la línea de un muro que espera piedra, el orden es corte de roca, muro, corte de tierra (regla 3, punto 2: solo se exceptúa el corte de roca).

## Archivos (3)
`World/Terraforming/SegmentOrder.cs` y, por H2 a H4 de la previa r869, `World/Terraforming/WorkOrders.ServiceOrder.cs` (con un comentario en `WorkOrders.Batches.cs`).

## Dependencias
Ninguna. Antes de la historia de obras con colonos, que será su primer llamador.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SegmentPlanTests"`, con el parámetro nuevo y sin comportamiento: 3 con error, 15 superadas; `Assert.Equal() Failure: Collections differ`):
```
A_cut_of_rock_goes_before_the_wall_that_waits_for_its_stone
  Expected: Segment 0, Wall 3, Segment 1 · Actual: Wall 3, Segment 0, Segment 1
Only_the_walls_that_wait_for_stone_let_the_cut_of_rock_go_first
  Expected: Emptying 0, Wall 5, Wall 7, Segment 0, Wall 3, … · Actual: Emptying 0, Wall 3, Wall 5, Wall 7, Segment 0, …
A_cut_of_earth_still_waits_for_the_wall_that_waits_for_stone
  Expected: Segment 1, Wall 3, Segment 0 · Actual: Wall 3, Segment 0, Segment 1
```
**Verde final**: Terraformación rápida (952) antes de seguir; al final, para las dos historias de la rama: `dotnet build TheGrass.sln` con 0 advertencias; rápidas `Category!=Slow`, 12 687 superadas, 0 con error y 5 omitidas (Simulation.Tests 3266 + 6894, Presentation.Tests 2527); lenta de `World.Terraforming` (1) en verde; `dotnet format --verify-no-changes` sobre las carpetas tocadas, sin cambios; `comprobar-premisas.ps1`, sin hallazgos.

Tests (`SegmentPlanTests`): CA-1 y CA-2, `A_cut_of_rock_goes_before_the_wall_that_waits_for_its_stone`; CA-3, `Only_the_walls_that_wait_for_stone_let_the_cut_of_rock_go_first`; CA-4, `A_cut_of_earth_still_waits_for_the_wall_that_waits_for_stone`; sin muros que esperen, `A_cut_of_rock_goes_with_the_other_cuts_when_no_wall_waits_for_stone`.

Decisión propia: el parámetro es un tipo nuevo, `StoneWait` (muros que esperan y cortes que dan roca), en el mismo archivo; `Of` sin él conserva el orden de antes.

**Arreglo H2 de la previa r869** (CA-H049-3): `WorkOrders.AppendInServiceOrder` recibe también qué muros esperan piedra y sirve antes los que no esperan, en el encargo y en el lote; sin muros que esperen el orden no cambia. **Fallo inicial** (`RockStoneTests`, con el parámetro nuevo ignorado; `Assert.Equal() Failure: Collections differ`):
```
ServiceOrder_AWallWithItsStone_GoesBeforeTheCutOfStone
  Expected: 1, 3, 2 · Actual: 3, 1, 2
ServiceOrder_AWallWithItsStoneInABatch_GoesBeforeTheCutOfStone
  Expected: 3, 4, 1, 2 · Actual: 4, 1, 3, 2
```
**Verde final**: el del arreglo H1, en la ficha de la 045b (961 de terraformación y 12 691 rápidas, 0 con error).

**Arreglo H3 de la previa r869** (coste lineal del orden de servicio, que se paga en cada paso): cada encargo o lote lee solo sus filas; el orden no cambia. El test cuenta filas leídas (`OrdersReadByService`, contador que no es estado) en vez de medir tiempo. **Fallo inicial** (`RockStoneTests`): `ServiceOrder_ReadsEachOrderAFewTimes_HoweverManyThereAre`, `Assert.InRange() Failure: Value not in range · Range: (40 - 320) · Actual: 5500`.

**Arreglo H4 de la previa r869** (CA-H049-3): los vaciados del encargo o del lote se sirven los primeros. También pasan delante los vaciados de cierre, que se añaden al final del encargo. **Fallo inicial** (`RockStoneTests`; `Assert.Equal() Failure: Collections differ`):
```
ServiceOrder_AnEmptyingOfAnOrderWithAWaitingWall_GoesFirst
  Expected: 1, 2, 4, 3 · Actual: 2, 4, 3, 1
ServiceOrder_TheEmptyingsOfABatch_GoBeforeTheWallsOfEveryPart(isWaiting: True | False)
  Expected: 1, 3, 4, 2 · Actual: 4, 2, 1, 3   |   Expected: 1, 3, 2, 4 · Actual: 2, 1, 3, 4
```
**Verde final** (H3 y H4): `World.Terraforming` rápidas, 964 superadas; rápidas de la solución, 12 695 superadas, 0 con error y 5 omitidas; `dotnet format --verify-no-changes` sin cambios.

## Revisión de código
Fecha: 2026-12-26 · Autorrevisión, falta el repaso de la independiente · Veredicto: APPROVED · Archivos: `SegmentOrder.cs`, `WorkOrders.ServiceOrder.cs`
1. El comentario de `SegmentOrder` decía que el modo de validación ejecuta esta secuencia, y no tiene llamador de producción — Propuesta: arreglado en el commit de la implementación.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
