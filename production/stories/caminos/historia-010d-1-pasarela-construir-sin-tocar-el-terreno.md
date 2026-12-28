# Historia 010d-1: Pasarela: se construye en rasante fija, sin tocar el terreno y con hierba debajo

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: En curso · **Rama**: sesion/r1080-pasarela-obra
> **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: S
> **Origen**: [010d](historia-010d-pasarela-al-construir.md), partida el 2026-12-25 (criterios R3 sin la madera, y R4).
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 6 y 9 · **ADR**: ADR-0003, ADR-0016 (aprobados)

## Criterios de aceptación
- [ ] `BuildRoadHandler.Apply` guarda el tramo de pasarela en rasante fija, no con el modo pedido. Test que hoy falla.
- [ ] CA-40e, CA-40f, CA-41: con accesos de rasante fija es construible sin avisos; bajo el tablero no hay encargo ni cambio de terreno.
- [ ] CA-64 y CA-70 (casos de pasarela): sobre el cauce seco es construible y sin aviso.
- [ ] `IRoadDecks` por el tipo de camino (no hace falta guardar nada nuevo): con él, `RoadSurfaceCells` deja libre la celda bajo el tablero.
- [ ] Una pasarela confirmada en modo de validación llega a Construida.

## [PREGUNTA: aplicada la recomendada]
En el MVP la pasarela publica su madera en el plano pero no la reserva: no hay colonos ni recursos que la den. La reserva es de la 010d-2.

## Archivos (2; como mucho 4 si la obra de validación lo pide)
`src/Simulation/Roads/BuildRoadHandler.cs`, `RoadSurfaceCells.cs`.

## Dependencias
029d-2, 029c-3. Montar `RoadSurfaceCells` en la partida es de vegetación 029. Darle `IRoadDecks` es de la que vaya última: vegetación 029 (si esta historia ya está hecha) o [montaje 031a](../montaje/historia-031a-las-reglas-de-la-pasarela-en-la-raiz.md) (si la 029 ya está hecha).

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FootbridgeBuildGroundTests" -m:1`: 6 fallan, 2 pasan):
- `Build_OfAFootbridge_KeepsItOnAFixedGradeWhateverWasAsked(FollowTerrain)`: `Expected: FixedGrade, Actual: FollowTerrain`.
- `Build_OfAFootbridge_AsksForNoOrderAndLeavesTheGroundAsItWas`: `Assert.Null() Failure ... Actual: WorkOrderId { Value = 1 }`.
- `Build_OfAFootbridge_IsBuiltInTheValidationMode`: `Expected: Built, Actual: ConfirmedNotStarted`.
- `DecksByType_LeaveTheCellsUnderTheDeckToTheGround`: `NotImplementedException` en `RoadDecksByType.IsFootbridge`.
- Los dos de accesos fallaban por el test (extremo sin ancla: `Adjusted`, `joined_node`); con el ancla al nodo de la pasarela pasan sin implementación, igual que `Preview_OfAFootbridgeOverADryChannel...`: CA-40e, 40f, 64 y 70 ya los cumplía el evaluador y quedan como regresión.

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
