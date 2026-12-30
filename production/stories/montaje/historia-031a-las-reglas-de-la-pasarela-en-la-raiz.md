# Historia 031a: Las reglas y los obstáculos de la pasarela en la raíz

> **Épica**: montaje (`production/epics/montaje.md`); la lanza [pasarelas](../../epics/pasarelas.md) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Base · **Tipo**: Integración · **Estimación**: S
> **Origen**: [031](historia-031-pasarelas-en-la-raiz.md), partida el 2026-12-25: lo que no es de rutas. Contada contra `4366270e`: no necesita montaje 019c.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0029 D3, D4 (aprobado)

## Criterios de aceptación
- [x] CA-MON031-1: `GameSession.Build` monta las reglas de la pasarela desde `data/` (tipo marcado, alturas, separación, tasas de `movement.jsonc`) y el lector de obstáculos real: sobre un acopio a 2,00 m, `deck_over_stockpile`; sin él, construible. — `TheGame_MountsTheFootbridgeOfData`, `ADeckAtTwoMetresOverAStockpile_…`
- [x] Cambiar en una copia de `data/` cada valor (`max_pier_height_m`, `max_pier_spacing_m`, `min_clearance_height_m`, tasas de trabajo y de madera de `footbridge`) cambia el campo correspondiente de `RoadFootbridgeRules` montado (un caso por campo; viene de la 029d). — `AChangedValueOfData_…` (7 casos)
- [x] Si vegetación 029 ya está hecha, la raíz da `IRoadDecks` (010d-1) a `RoadSurfaceCells`, y un test en la partida comprueba que bajo el tablero crece hierba. — `Grass_GrowsUnderTheDeckOfABuiltFootbridge`
- [x] La vista previa (`RoadPlanning.ReadersOf`) da la misma huella que `roads.build`. — `ADeckAtTwoMetresOverAStockpile_…`: la huella de la captura se envía con la orden y no se rechaza por resultado cambiado
- [x] CA-MON031-6 (parte de pilares): guardar, cargar y continuar con una pasarela construida da el mismo hash. — `ABuiltFootbridge_SavedLoadedAndContinued_GivesTheSameHash`
- [x] La fuente de edificios es el neutro de 029d-2 y queda anotada como ausente. Decide y anota si la pasarela lee los edificios del mismo puerto que la hierba (`SessionVegetation.BuildingsOnCells`; hallazgo P3). — ver «Decisiones» (sin test: es una ausencia)
- [x] `SessionRoads` pasa la fuente de obstáculos también a `MoveNodeHandler`: en la partida, mover el nodo de una pasarela sin empezar hasta cubrir un acopio se rechaza con `deck_over_stockpile` (hallazgo P2). — `MoveNode_OfAFootbridgeNotBegun_OverAStockpile_IsRejected`

## Decisiones
- `[PREGUNTA: aplicada la recomendada]` **Edificios (P3):** la pasarela no lee todavía el puerto `StockpileObstacles`; usa el neutro (`NoRoadBuildings`). La captura de la vista previa no publica edificios, así que leerlo solo en las órdenes daría una huella distinta de la vista previa. **Disparador:** la historia que sustituya `AbsentStockpileObstacles` por edificios reales publica los edificios y da la misma fuente a la hierba, a `SessionRoads` y a `CaptureReaders`.
- El tipo de la pasarela es el de `types.jsonc` marcado `footbridge` (la validación admite uno como mucho); sin ninguno, la partida no tiene pasarelas.
- `CancelRoadHandler` y los de borrar no reciben la fuente: no trazan ningún tablero nuevo.
- **Fuera de esta historia:** nada impide colocar un acopio bajo una pasarela ya hecha (hallazgo P1, montaje 048).
- **Deuda:** solo de carpeta (`Session`); ningún disparador se cumple.

## Archivos (3)
`src/Simulation/Session/SessionRoadRules.cs`, `SessionRoads.cs`, `SessionVegetation.cs`. Tests: `tests/Simulation.Tests/Session/SessionFootbridgeTests.cs` (nuevo), `SessionRoadNetworkTests.cs` (dos tests negaban la pasarela: uno cae, otro pasa a unas reglas sin ella), `SessionTerrainPlanningTests.cs` (`CaptureAround` compartida).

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
**Verde final** (sobre `b114c3b10`; después solo se quitó un `using` de `SessionFootbridgeTests`, `ba81962dc`, con sus 14 tests en verde):
- Rápidas, `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 3501 en verde; Simulation 11201 en verde, 1 omitida y 2 en rojo, los dos tests que negaban la pasarela. Corregidos, `SessionRoadNetworkTests` pasa 12 de 12; no se repitió la solución entera.
- Lentas en Release: `Session` 36 de 36 y `SimCli` 30 de 30.
- SimCli `--seed 1 --days 1` con río: día 1 12:00 `d0dd847bbbbb5eac` (sin cambios), 24:00 `52eada2e84f6e527`; sin violaciones. El soak lo pasa la principal.
- `dotnet format --verify-no-changes`: sin cambios.

## Revisión de código
Pendiente la revisión independiente previa a la integración (cambia `src/Simulation`): la reparte la principal. Esta sesión no se ha revisado a sí misma.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Si el hash cambia, renovar la línea base con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: decisiones menores sin recopilar
