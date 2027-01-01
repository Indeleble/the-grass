# Historia 146: Terraformación ve un camino construido aunque su tramo no tenga encargo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-26) · **Rama**: sesion/r878-huella-146 · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: recorrido del borrado contra el código (r864, 2026-12-26). Defecto que ya existe y que la 143 extendería
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 12 («El talud de cierre de un encargo cancelado nunca recorta un tramo de camino construido ni en obra») · **ADR**: ADR-0016 (aprobado) D8
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **Cambia la simulación**: sí.

## El defecto
`RoadFootprints.At` solo da los tramos con huella de encargo (`RoadFootprints.cs:55-56`). `RoadNetwork.Split` deja las partes sin encargo (`Insert`), y `BuildRoadHandler.ReplaceOrders` solo lo pide para las de tramos sin empezar; `SplitSectionHandler` no pide ninguno. Así, al cortar un camino construido (o en obra) con una T o al dividirlo, sus partes no salen en `At`. Lo leen dos sitios, y los dos solo miran si hay alguno:
- `ClosingSurroundings.IsRoad` (`:21`): el cierre de un encargo cancelado puede recortar el camino.
- `AutomaticStockpileGround.IsRoadOrWetPile` (`SessionTerraformingPorts.cs:216`): puede nacer un montón automático sobre él.

Pasa igual con un tramo empezado que nunca pidió encargo porque dejaba el terreno como estaba.

## Criterios de aceptación
- [x] CA-H146-1: un tramo vivo, que no es pasarela, ha empezado su obra (`HasStarted`) y no tiene huella de encargo sale en `At` con su franja como `Footprint` y como `Strip`, el grupo de su camino, sus dos nodos y el estado que le da su condición. Test (`RoadFootprintsTests`, teoría): en obra, construido, cortado, en reemplazo, desmantelando y bloqueado desde en obra. → `RoadFootprintsTests.At_ABegunSectionWithoutAnOrder_GivesItsStripAsFootprintAndStrip`
- [x] CA-H146-2: en ese tramo, la cota planeada de cada celda de la franja es la que le da el encargo de otro tramo de su camino (el de id más bajo que la planea) y, si ninguno, la del terreno. Test (`RoadFootprintsTests`): una celda de cada caso. → `At_TheGradeOfABegunSectionWithoutAnOrder_IsTheOneOfItsRoadElseTheGround`
- [x] CA-H146-3: un tramo con encargo sale como hoy (los tests actuales siguen en verde sin cambiar sus aserciones). Siguen sin salir: el que no ha empezado y no tiene encargo (también bloqueado desde sin empezar) y el que está en estado final (también el partido). → `At_ASectionWithoutAnOrderNotBegunOrEnded_DoesNotAppear`, `At_ASplitSection_DoesNotAppear`
- [x] CA-H146-4 (el corte real): en una partida montada, un camino A-B llega a construido y se corta con una T mediante `BuildRoadCommand`. Las dos partes de A-B quedan sin encargo y, para cada celda que estaba en la franja de A-B antes del corte, `At` da al menos un tramo. Test: `SessionRoadWorkTests`. Las celdas de talud del encargo antiguo, fuera de la franja, dejan de salir (ver la pregunta). → `SessionRoadWorkTests.Build_ATeeOnABuiltRoad_StillSeesEveryCellOfTheRoadThatWasCut`
- [x] CA-H146-5 (cierre): un encargo de terraformación con la fila 0 terminada y la fila 1 sin hacer, y un camino construido, partido en dos y sin encargo, cuya franja cubre la fila 1 y no la 0. Al cancelar el encargo, ningún talud de cierre toca la fila 1, sus cotas no cambian y queda un escalón abierto `Treads`. Test: `CancelClosingTests`, con `RoadFootprints` y `RoadNetwork` reales en lugar de `NoRoads` (con un doble de `IRoadFootprintReader` pasaría ya hoy y no probaría nada). → `CancelClosingTests.Cancel_BesideARoadSplitWithoutOrders_LeavesAStepAndDoesNotCutIt`
- [x] CA-H146-6 (pasarelas): con reglas que declaran pasarela, una pasarela sin encargo no sale en `At`, tampoco terminada: no toma el suelo bajo el tablero (como en `RoadSurfaceCells`). Un camino construido sin encargo que pasa bajo ella sale solo él. Test: `RoadFootprintsTests`. → `At_AFootbridgeWithoutAnOrder_DoesNotAppearAndTheRoadBelowItDoes`

- [x] CA-H146-7 (coste): las franjas de los tramos sin encargo se calculan una vez por revisión de la red (`RoadNetwork.Revision`), no en cada consulta de `At`. Test (`RoadFootprintsTests`), con un `ITerrainReader` de test que cuenta las lecturas de `Shape` (cada franja calculada lee una) y dos tramos empezados sin encargo: la primera consulta lee `Shape` dos veces; las siguientes, sobre celdas dentro y fuera de las franjas, ninguna; tras un cambio de estado de un tramo (sube la revisión y los dos siguen empezados), la primera consulta vuelve a leer dos y las siguientes ninguna. → `At_TheStripsWithoutAnOrder_AreWorkedOutOncePerRevision`
- [x] CA-H146-8 (previa D1): quien solo pregunta si hay camino (`ClosingSurroundings`, `AutomaticStockpileGround`) usa `IRoadFootprintReader.IsRoad`, que responde igual que `At(cell).Count > 0` y no describe ningún tramo, tampoco a través de `DeferredRoadFootprints`. Test (`RoadFootprintsTests`): con y sin encargo, dentro y fuera; sobre un tramo con encargo no se lee `Shape`. → `IsRoad_SaysWhetherAtGivesAnySegment`, `IsRoad_OnASectionWithAnOrder_DoesNotWorkOutItsStrip`

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La huella sin encargo es solo la franja: los taludes que hizo el encargo ya son terreno y no se protegen.

## Notas
- La partida aún no declara pasarelas (`SessionRoadRules` no rellena `Footbridge`): el CA-H146-6 solo se puede probar con reglas de test, y en la partida se activa solo cuando se rellene, como en `RoadEliminations.CanEnd`.
- El comentario XML de `RoadFootprints` («the live sections whose order takes a cell») deja de ser cierto y se actualiza.
- Coste (CA-H146-7): `At` se llama celda a celda y hoy solo calcula la franja de los tramos cuya huella de encargo contiene la celda. Las franjas sin encargo se guardan dentro de `RoadFootprints`, como hace `RoadSurfaceCells` con la revisión; no son estado (ni hash ni guardado). Se guardan solo las celdas: las cotas se leen en cada consulta, y `RememberWorkOrder` y `ForgetWorkOrder` no suben la revisión, así que si un tramo tiene encargo se mira también en cada consulta. El coste de montar la huella de cada encargo en cada consulta (`TryGetFootprint`) no cambia aquí: se mide en terraformación 023 (CA-COSTE-R1).
- TDD: para que el **Fallo inicial** sea una aserción, primero se añade el parámetro de reglas al constructor sin cambiar la conducta.

## Archivos (5)
`src/Simulation/Roads/RoadFootprints.cs` (recibe `IRoadRulesReader`; es pasarela si su tipo es el de `rules.Footbridge`), `src/Simulation/Session/SessionRoads.cs` (le pasa `Rules`; es el único sitio de `src/` que lo construye). Por CA-H146-8: `src/Simulation/World/Terraforming/RoadWorkOrders.cs` (el puerto), `ClosingSurroundings.cs` y `src/Simulation/Session/SessionTerraformingPorts.cs`.
Tests: `tests/Simulation.Tests/Roads/RoadFootprintsTests.cs`, `tests/Simulation.Tests/Session/SessionRoadWorkTests.cs`, `tests/Simulation.Tests/World/Terraforming/CancelClosingTests.cs`.

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial** (2026-12-26): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadFootprintsTests|FullyQualifiedName~SessionRoadWorkTests|FullyQualifiedName~CancelClosingTests"` → `Con error: 12, Superado: 47`, con `RoadFootprints` recibiendo ya las reglas y sin cambiar la conducta.
- `CancelClosingTests.Cancel_BesideARoadSplitWithoutOrders_…`: `Assert.All() Failure: 6 out of 6` (los taludes de cierre tocan la fila 1).
- `SessionRoadWorkTests.Build_ATeeOnABuiltRoad_…`: `Assert.All() Failure: 20 out of 28` (`Assert.NotEmpty`: celdas del camino cortado sin tramo).
- `RoadFootprintsTests.At_TheStripsWithoutAnOrder_AreWorkedOutOncePerRevision`: `Expected: 2, Actual: 0`.
- `At_ASplitSection_…` y `At_AFootbridgeWithoutAnOrder_…`: `Assert.Equal() Failure` con la colección vacía; igual `At_ABegunSectionWithoutAnOrder_…` (6 casos) y `At_TheGradeOfABegunSection…`.
**CA-H146-8** (previa D1, 2026-12-26): fallo inicial `IsRoad_OnASectionWithAnOrder_DoesNotWorkOutItsStrip` (2 casos) `Expected: 0, Actual: 1`, con `IsRoad` solo como implementación por defecto del puerto. Verde: rápidas de la solución (Simulation 10.233 pasan, 6 omitidos; Presentation 2.567), lentas de `Roads`, `Terraforming` y `Session` (74 pasan, 1 omitido), 0 fallan; `dotnet format --verify-no-changes` sin cambios.
**Verde final** (2026-12-26):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Simulation 10.226 pasan (6 omitidos), Presentation 2.567 pasan, 0 fallan (antes del refactor `d60ab2d6`).
- Tras el refactor: los tests de las tres clases de la historia y las lentas de `Roads`, `Session` y `Terraforming`: 118 pasan, 1 omitido, 0 fallan.
- `dotnet format --verify-no-changes` y `tools/comprobar-premisas.ps1`: sin hallazgos.
- SimCli Release, semilla 1, día 1: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, sin rechazos ni infracciones; los de la línea base vigente (SimCli no construye caminos).
- Deuda: `comprobar-deuda.ps1` sin ninguna EXACTA; 20 de CARPETA, ningún disparador cumplido por esta historia.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta la independiente) · Archivos: RoadFootprints.cs, SessionRoads.cs y los tres de test
1. Arreglado (`d60ab2d6`): con los tramos sin encargo, cada celda de la franja volvía a ordenar los tramos del camino; ahora se piden una vez por tramo.
2. Arreglado (previa de r883, D1): `At` construía la descripción entera para dos lectores que solo miran si hay alguno; ahora preguntan `IsRoad` (CA-H146-8).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
