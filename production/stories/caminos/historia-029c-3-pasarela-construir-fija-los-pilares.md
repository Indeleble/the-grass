# Historia 029c-3: Pasarela: construir fija los pilares y el plano lee los fijados

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: En curso
> **Rama**: sesion/r1078-pasarela-construir
> **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: S
> **Origen**: [029c](historia-029c-pasarela-pilares-en-el-tramo.md), partida el 2026-12-25.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 D10, ADR-0003 (aprobados)

## Criterios de aceptación
- [ ] Al confirmar con `roads.build` un plano con pasarela, su tramo guarda pilares iguales a los de `RoadPlanEvaluator.PiersOf`. Casos de CA-62g (9,00 m y 9,01 m) y CA-62i.
- [ ] GIVEN un camino y después una pasarela que lo cruza WHEN se borra el camino THEN los pilares no cambian.
- [ ] CA-62k tras borrarlo: un camino por la celda de un pilar guardado no es construible (`crosses_pier`); uno por la celda donde caería el recalculado, sí.
- [ ] Partir el camino de debajo sigue sin moverlos.
- [ ] La vista previa con la captura y el comando dan la misma huella.
- [ ] Mover un nodo de una pasarela **no terminada** (sin empezar, en obras o bloqueada: `MoveNodeHandler` cancela el tramo y añade otro) deja en cada tramo de pasarela nuevo los pilares de su trazo nuevo (`PiersOf` del plano del movimiento), no una lista vacía; también si el nodo lo comparte con un camino. Test antes.
- [ ] Mover un nodo del que cuelga una pasarela **terminada o cortada** se rechaza con `NotEditable` y la red no cambia (tramos, pilares y hash), también si el nodo lo comparte con un camino. Test antes. `[PREGUNTA: aplicada la recomendada]` No sustituir el tablero, como en `Split` y `CanEnd`; la alternativa era dar pilares al sustituto. Recoge CA-H010d-R1 de la 010d-2.
- [ ] El lector de la red sin los tramos movidos (`NetworkWithout`) devuelve los pilares de la red para los demás tramos, no el vacío por defecto de la 029c-2: mover un camino para que pase por la celda de un pilar guardado no es construible (`crosses_pier`). Test antes.
- [ ] Cancelar una pasarela no terminada (`roads.cancel`, `DeleteSegment` o `DismantleRoad`) libera sus celdas: después, un camino por la celda de su pilar es construible. Test.
- [ ] Los manejadores calculan los pilares **antes** de cambiar la red (`PiersOf` lee la red al llamarlo).

## Operaciones sobre un tramo con pilares (recorridas en r796)
| Operación | Estado del tablero | Resultado |
|---|---|---|
| Mover un nodo | no terminado | tramo nuevo con sus pilares (criterio) |
| Mover un nodo | terminado o cortado | `NotEditable` (criterio) |
| Mover un nodo | sustituyéndose o desmantelándose | ya `NotEditable`; con lo anterior un tablero no llega a sustituirse |
| Partir (`roads.split`) | cualquiera | ya `NotEditable` |
| Partir al construir un plano que lo toca | cualquiera | ya no construible (`junction_on_crossing`): `RoadNetwork.Split` no recibe tableros |
| Cortar por el agua (018) | terminado | misma fila: los pilares no cambian, sin código aquí |
| Cancelar o borrar | no terminado | deja de bloquear (criterio) |
| Borrar o desmantelar | terminado o cortado | ya `NotEditable` (`CanEnd`); desmantelar con obras es la 010d-2 |
| Partir, mover o borrar el camino de debajo | — | los pilares no cambian (criterios) |

## Archivos (3)
`src/Simulation/Roads/BuildRoadHandler.cs`, `FootbridgePlan.cs` (`RoadsBefore` deja de usarse para las pasarelas de la red), `EditRoadHandlers.cs`.

## Dependencias
029c-2. En serie por `BuildRoadHandler.cs` con 029d-2 y 010d-1, y por `EditRoadHandlers.cs` con 032, 035 y herramientas 080.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Footbridge"`): 18 con error, 151 superados. Aserciones:
- `Build_OfAFootbridge_KeepsThePillarsOfThePlan`: `Expected: [0, 30000, 60000, 90000] Actual: []`.
- `MoveNode_OfAFinishedOrCutFootbridge_…`: `Expected: ReasonCode { Id = 2 } Actual: ReasonCode { Id = 0 }` (se deja mover).
- `MoveNode_OfARoadOntoAStoredPillar_IsNotBuildable`: `Assert.Contains() Failure` (sin `crosses_pier`).
- `Road_UnderADeckWhoseRoadWasDeleted_…`: el pilar se recalcula (`Expected: True Actual: False`).
`CancellingAnUnfinishedFootbridge_FreesTheCellsOfItsPillars` pasa desde el principio: es de regresión. Dos casos de `FootbridgeCrossingTests` pasan a guardar los pilares de su pasarela, que antes recalculaba el plano.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
