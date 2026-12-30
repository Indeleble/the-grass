# Historia 010d-1: Pasarela: se construye en rasante fija, sin tocar el terreno y con hierba debajo

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: S
> **Origen**: [010d](historia-010d-pasarela-al-construir.md), partida el 2026-12-25 (criterios R3 sin la madera, y R4).
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 6 y 9 · **ADR**: ADR-0003, ADR-0016 (aprobados)

## Criterios de aceptación
- [x] `BuildRoadHandler.Apply` guarda el tramo de pasarela en rasante fija, no con el modo pedido. `Build_OfAFootbridge_KeepsItOnAFixedGradeWhateverWasAsked`.
- [x] CA-40e, CA-40f, CA-41: con accesos de rasante fija es construible sin avisos; bajo el tablero no hay encargo ni cambio de terreno. `Accesses_OfAFootbridge_AreBuildableWithoutReasonsAndPriceTheirEarthworks`, `Build_OfAFootbridge_AsksForNoOrderAndLeavesTheGroundAsItWas`. El factor de infiltración de CA-41 no se comprueba en partida: `RoadInfiltration` no está montada; su caso de pasarela es el `IsFootbridge` que ya tiene.
- [x] CA-64 y CA-70 (casos de pasarela): sobre el cauce seco es construible y sin aviso. `Preview_OfAFootbridgeOverADryChannel_IsBuildableWithoutReasons` (cauce = hondonada seca de 1 m).
- [x] `IRoadDecks` por el tipo de camino (`RoadDecksByType`): con él, `RoadSurfaceCells` deja libre la celda bajo el tablero. `DecksByType_LeaveTheCellsUnderTheDeckToTheGround`.
- [x] Una pasarela confirmada en modo de validación llega a Construida. `Build_OfAFootbridge_IsBuiltInTheValidationMode`.

## [PREGUNTA: aplicada la recomendada]
En el MVP la pasarela publica su madera en el plano pero no la reserva: no hay colonos ni recursos que la den. La reserva es de la 010d-2.

## Archivos (4)
`src/Simulation/Roads/BuildRoadHandler.cs`, `RoadSurfaceCells.cs` (`RoadDecksByType`), `RoadTerraformingRequest.cs` (el tablero no pide encargo: sin esto la obra nacía con uno bajo la pasarela), `FootbridgePlan.cs` (`ProfileModeOf`). Test: `tests/Simulation.Tests/Roads/FootbridgeBuildGroundTests.cs`.

## Decisiones propias
- El extremo de un acceso se ancla al nodo de la pasarela; sin ancla el evaluador lo une con el aviso `joined_node` (comportamiento ya existente).
- Las alturas de los dos extremos se guardan tal como llegan en el plano: nada impone los 0,5 m ni que los dos sean iguales (decisión del usuario del 2026-12-28; las rampas y la elección de altura son historias aparte).

## Desviaciones
- Darle `IRoadDecks` a la partida queda para [montaje 031a](../montaje/historia-031a-las-reglas-de-la-pasarela-en-la-raiz.md) (vegetación 029 ya está hecha).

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

**Verde final** (2026-12-28, compartido con la 037): `dotnet build TheGrass.sln` sin advertencias y `dotnet format --verify-no-changes` limpio; rápidas (`--filter "Category!=Slow"`): Presentation 3499/3499, Simulation 11188 con 1 fallo de arquitectura de la 037, arreglado y repasado (Architecture + FootbridgeBuild: 545/545); lentas en Release de Roads, Content, Session y SimCli: 474/474; SimCli `--seed 1 --days 1` con río: día 1 12:00 `d0dd847bbbbb5eac` (sin cambio). Deuda de los archivos: TD-495 (cuerdas al partir, M) no se toca; TD-502 pierde la parte de la rasante fija (queda la madera, 010d-2).

## Revisión de código
Autorrevisión de la sesión (2026-12-28): sin defectos conocidos. Falta la revisión independiente previa a la integración (es simulación). Para el revisor: `RoadTerraformingRequest.PiecesOf` deja la superficie vacía en los tableros, y con ello `AsksForSomething` no pide encargo al construir, mover ni partir; `AreaMm2` de esas piezas no se usa para preciar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores sin recopilar; soak de 10 dias no repetido desde caminos 041
