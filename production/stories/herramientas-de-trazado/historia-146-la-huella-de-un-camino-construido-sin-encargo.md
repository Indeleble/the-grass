# Historia 146: Terraformación ve un camino construido aunque su tramo no tenga encargo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: En curso (criterios revisados como `qa-tester` por r873, sin agente aparte) · **Rama**: sesion/r878-huella-146 · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: recorrido del borrado contra el código (r864, 2026-12-26). Defecto que ya existe y que la 143 extendería
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 12 («El talud de cierre de un encargo cancelado nunca recorta un tramo de camino construido ni en obra») · **ADR**: ADR-0016 (aprobado) D8
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **Cambia la simulación**: sí.

## El defecto
`RoadFootprints.At` solo da los tramos con huella de encargo (`RoadFootprints.cs:55-56`). `RoadNetwork.Split` deja las partes sin encargo (`Insert`), y `BuildRoadHandler.ReplaceOrders` solo lo pide para las de tramos sin empezar; `SplitSectionHandler` no pide ninguno. Así, al cortar un camino construido (o en obra) con una T o al dividirlo, sus partes no salen en `At`. Lo leen dos sitios, y los dos solo miran si hay alguno:
- `ClosingSurroundings.IsRoad` (`:21`): el cierre de un encargo cancelado puede recortar el camino.
- `AutomaticStockpileGround.IsRoadOrWetPile` (`SessionTerraformingPorts.cs:216`): puede nacer un montón automático sobre él.

Pasa igual con un tramo empezado que nunca pidió encargo porque dejaba el terreno como estaba.

## Criterios de aceptación
- [ ] CA-H146-1: un tramo vivo, que no es pasarela, ha empezado su obra (`HasStarted`) y no tiene huella de encargo sale en `At` con su franja como `Footprint` y como `Strip`, el grupo de su camino, sus dos nodos y el estado que le da su condición. Test (`RoadFootprintsTests`, teoría): en obra, construido, cortado, en reemplazo, desmantelando y bloqueado desde en obra.
- [ ] CA-H146-2: en ese tramo, la cota planeada de cada celda de la franja es la que le da el encargo de otro tramo de su camino (el de id más bajo que la planea) y, si ninguno, la del terreno. Test (`RoadFootprintsTests`): una celda de cada caso.
- [ ] CA-H146-3: un tramo con encargo sale como hoy (los tests actuales siguen en verde sin cambiar sus aserciones). Siguen sin salir: el que no ha empezado y no tiene encargo (también bloqueado desde sin empezar) y el que está en estado final (también el partido).
- [ ] CA-H146-4 (el corte real): en una partida montada, un camino A-B llega a construido y se corta con una T mediante `BuildRoadCommand`. Las dos partes de A-B quedan sin encargo y, para cada celda que estaba en la franja de A-B antes del corte, `At` da al menos un tramo. Test: `SessionRoadWorkTests`. Las celdas de talud del encargo antiguo, fuera de la franja, dejan de salir (ver la pregunta).
- [ ] CA-H146-5 (cierre): un encargo de terraformación con la fila 0 terminada y la fila 1 sin hacer, y un camino construido, partido en dos y sin encargo, cuya franja cubre la fila 1 y no la 0. Al cancelar el encargo, ningún talud de cierre toca la fila 1, sus cotas no cambian y queda un escalón abierto `Treads`. Test: `CancelClosingTests`, con `RoadFootprints` y `RoadNetwork` reales en lugar de `NoRoads` (con un doble de `IRoadFootprintReader` pasaría ya hoy y no probaría nada).
- [ ] CA-H146-6 (pasarelas): con reglas que declaran pasarela, una pasarela sin encargo no sale en `At`, tampoco terminada: no toma el suelo bajo el tablero (como en `RoadSurfaceCells`). Un camino construido sin encargo que pasa bajo ella sale solo él. Test: `RoadFootprintsTests`.

- [ ] CA-H146-7 (coste): las franjas de los tramos sin encargo se calculan una vez por revisión de la red (`RoadNetwork.Revision`), no en cada consulta de `At`. Test (`RoadFootprintsTests`), con un `ITerrainReader` de test que cuenta las lecturas de `Shape` (cada franja calculada lee una) y dos tramos empezados sin encargo: la primera consulta lee `Shape` dos veces; las siguientes, sobre celdas dentro y fuera de las franjas, ninguna; tras un cambio de estado de un tramo (sube la revisión y los dos siguen empezados), la primera consulta vuelve a leer dos y las siguientes ninguna.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La huella sin encargo es solo la franja: los taludes que hizo el encargo ya son terreno y no se protegen.

## Notas
- La partida aún no declara pasarelas (`SessionRoadRules` no rellena `Footbridge`): el CA-H146-6 solo se puede probar con reglas de test, y en la partida se activa solo cuando se rellene, como en `RoadEliminations.CanEnd`.
- El comentario XML de `RoadFootprints` («the live sections whose order takes a cell») deja de ser cierto y se actualiza.
- Coste (CA-H146-7): `At` se llama celda a celda y hoy solo calcula la franja de los tramos cuya huella de encargo contiene la celda. Las franjas sin encargo se guardan dentro de `RoadFootprints`, como hace `RoadSurfaceCells` con la revisión; no son estado (ni hash ni guardado). Se guardan solo las celdas: las cotas se leen en cada consulta, y `RememberWorkOrder` y `ForgetWorkOrder` no suben la revisión, así que si un tramo tiene encargo se mira también en cada consulta. El coste general de `At` sigue apuntado aparte (`hallazgos-abiertos.md`, «m2, m3», TD-463 y TD-469).
- TDD: para que el **Fallo inicial** sea una aserción, primero se añade el parámetro de reglas al constructor sin cambiar la conducta.

## Archivos (2)
`src/Simulation/Roads/RoadFootprints.cs` (recibe `IRoadRulesReader`; es pasarela si su tipo es el de `rules.Footbridge`), `src/Simulation/Session/SessionRoads.cs` (le pasa `Rules`; es el único sitio de `src/` que lo construye).
Tests: `tests/Simulation.Tests/Roads/RoadFootprintsTests.cs`, `tests/Simulation.Tests/Session/SessionRoadWorkTests.cs`, `tests/Simulation.Tests/World/Terraforming/CancelClosingTests.cs`.

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial** (2026-12-26): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadFootprintsTests|FullyQualifiedName~SessionRoadWorkTests|FullyQualifiedName~CancelClosingTests"` → `Con error: 12, Superado: 47`, con `RoadFootprints` recibiendo ya las reglas y sin cambiar la conducta.
- `CancelClosingTests.Cancel_BesideARoadSplitWithoutOrders_…`: `Assert.All() Failure: 6 out of 6` (los taludes de cierre tocan la fila 1).
- `SessionRoadWorkTests.Build_ATeeOnABuiltRoad_…`: `Assert.All() Failure: 20 out of 28` (`Assert.NotEmpty`: celdas del camino cortado sin tramo).
- `RoadFootprintsTests.At_TheStripsWithoutAnOrder_AreWorkedOutOncePerRevision`: `Expected: 2, Actual: 0`.
- `At_ASplitSection_…` y `At_AFootbridgeWithoutAnOrder_…`: `Assert.Equal() Failure` con la colección vacía; igual `At_ABegunSectionWithoutAnOrder_…` (6 casos) y `At_TheGradeOfABegunSection…`.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
