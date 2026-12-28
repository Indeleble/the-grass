# Historia 031a: Las reglas y los obstáculos de la pasarela en la raíz

> **Épica**: montaje (`production/epics/montaje.md`); la lanza [pasarelas](../../epics/pasarelas.md) · **MVP**: sí
> **Estado**: En curso · **Rama**: `sesion/r1082-pasarela-raiz` · **Última actualización**: 2026-12-28
> **Capa**: Base · **Tipo**: Integración · **Estimación**: S
> **Origen**: [031](historia-031-pasarelas-en-la-raiz.md), partida el 2026-12-25: lo que no es de rutas. Contada contra `4366270e`: no necesita montaje 019c.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0029 D3, D4 (aprobado)

## Criterios de aceptación
- [ ] CA-MON031-1: `GameSession.Build` monta las reglas de la pasarela desde `data/` (tipo marcado, alturas, separación, tasas de `movement.jsonc`) y el lector de obstáculos real: sobre un acopio a 2,00 m, `deck_over_stockpile`; sin él, construible.
- [ ] Cambiar en una copia de `data/` cada valor (`max_pier_height_m`, `max_pier_spacing_m`, `min_clearance_height_m`, tasas de trabajo y de madera de `footbridge`) cambia el campo correspondiente de `RoadFootbridgeRules` montado (un caso por campo; viene de la 029d).
- [ ] Si vegetación 029 ya está hecha, la raíz da `IRoadDecks` (010d-1) a `RoadSurfaceCells`, y un test en la partida comprueba que bajo el tablero crece hierba.
- [ ] La vista previa (`RoadPlanning.ReadersOf`) da la misma huella que `roads.build`.
- [ ] CA-MON031-6 (parte de pilares): guardar, cargar y continuar con una pasarela construida da el mismo hash.
- [ ] La fuente de edificios es el neutro de 029d-2 y queda anotada como ausente. Decide y anota si la pasarela lee los edificios del mismo puerto que la hierba (`SessionVegetation.BuildingsOnCells`; hallazgo P3).
- [ ] `SessionRoads` pasa la fuente de obstáculos también a `MoveNodeHandler`: en la partida, mover el nodo de una pasarela sin empezar hasta cubrir un acopio se rechaza con `deck_over_stockpile` (hallazgo P2).

## Archivos (2; hasta 4)
`src/Simulation/Session/SessionRoadRules.cs`, `SessionRoads.cs`; `SessionVegetation.cs` si vegetación 029 ya está hecha. `AbsentPorts.cs` está reclamado por r323: si hay que tocarlo, se suelta antes ese reclamo.

## Dependencias
Caminos 029d-1, 029d-2, 029c-3, 010d-1.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionFootbridgeTests"`: 13 fallan, 1 pasa, el control sin acopio de mover):
```
TheGame_MountsTheFootbridgeOfData: Assert.IsType() Failure: Value is null
AChangedValueOfData_… (7 casos): Assert.NotNull() Failure: Value is null
ADeckAtTwoMetres…(True): Expected: True, Actual: False (sin motivo deck_over_stockpile)
ADeckAtTwoMetres…(False), Grass_…, ABuiltFootbridge_…: Expected ReasonCode 0, Actual 2 (tipo desconocido)
MoveNode_…(True): Expected: ReasonCode { Id = 3 }, Actual: ReasonCode { Id = 0 }
```
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Si el hash cambia, renovar la línea base con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
