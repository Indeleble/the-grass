# Historia 114: Cruzar un camino con la obra sin empezar lo parte y se construye

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: M · **Modelo**: Opus (núcleo)
> **Origen**: hallazgo J2 de `production/informes/revisiones/hallazgos-abiertos.md` (flujo F3 de `tests/visual/flujos-mcp.md`); con la [115](historia-115-la-vista-previa-cuenta-los-caminos-en-cola.md) cubre F3
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 11; `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), regla 12 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
Dos caminos A y B que se cruzan, confirmados en pausa: B se rechaza. Hay dos causas, una detrás de otra (leídas en el código, sin ejecutar):
1. **La huella.** B se evaluó sin A, que solo está en la cola. Al reanudar, A se aplica primero; `BuildRoadHandler.Validate` evalúa B otra vez con A en la red, le sale otra huella y devuelve `ResultChanged` (`src/Simulation/Roads/BuildRoadHandler.cs:36-38`). Lo resuelve la 115.
2. **La D78.** Aunque la huella coincidiera, B no sería construible: `CutsOfUnfinishedRoads` (`src/Simulation/Roads/RoadPlanEvaluator.cs`) rechaza con `unfinished_road` todo cruce sobre un tramo `ConfirmedNotStarted`, `UnderConstruction` o `Blocked`. Lo resuelve esta historia **para A sin empezar**, que es el caso de F3.

La D78 era provisional («hasta la 011»); la 011 no la levantó. La especificación decide: «Una unión nueva sobre un tramo en obra lo parte, así que cuenta como editarlo», y editarlo cancela su encargo y planifica lo nuevo en el mismo comando (caminos, regla 11).

Con A **empezado** hay que sustituir su encargo sin encargar los cierres que cubren los nuevos (caminos, regla 11), y eso es de terraformación 014b-4: lo hace la [118](historia-118-cruzar-un-camino-con-la-obra-empezada.md). Hasta entonces sigue `unfinished_road`.

## Criterios de aceptación
Tests antes que la implementación, en `tests/Simulation.Tests/Roads/CutUnfinishedRoadTests.cs` (nuevo). Usan los encargos reales (`RoadWorkOrders`, `WorkOrders`, `CancelWorkOrderHandler`), no el doble de `EditRoadTests.cs`.
- [x] CA-H114-1: con A `ConfirmedNotStarted`, con encargo sin empezar o sin encargo, un plano B que lo corta en X o en T es construible y `roads.build` se aplica. (Aserción que falla hoy: `Applied` es falso.) La red queda con A partido en dos tramos vivos y B unido al nodo nuevo. — `Build_AcrossARoadNotStarted_SplitsItAtTheNewNode`
- [x] CA-H114-2: el encargo de A pasa a Cancelado sin pasar por Cerrando y sin tramos de cierre, y cada parte que cambia el terreno recibe el suyo, en el grupo de A. — `…_GivesUpItsOrderWithoutClosingAndOrdersItsParts`, `Build_AcrossARoadWithBanks_AsksItsPartsForTheSameLevels` y, en `SharedBanksTests.cs`, `Build_AcrossASectionThatSharesBanksWithTheNext_…`, `Build_AcrossARoadWithAPlatform_…` y `Build_AcrossRoadsWithPlatformsAndBanks_…` (60 casos). Desde la [129](historia-129-los-vecinos-de-un-camino-nuevo-toman-su-rampa.md), las partes conservan sus cotas pasada la rampa de la plataforma nueva (8 m); antes, justo al salir de ella
- [x] CA-H114-3: en el modo de validación, sobre una ladera donde los dos caminos solo piden desmontes, 10 pasos después de aplicar B las partes de A y los tramos de B están `Built` y no queda ningún encargo vivo de esos caminos. — `…_IsBuiltInTheValidationMode`
- [x] CA-H114-4: la vista previa sobre la captura y la validación sobre el estado dan la misma huella para ese B (ADR-0016 D8). — `Preview_OverACapture_GivesTheFingerprintOfTheState`
- [x] CA-H114-5: se sigue rechazando, sin cambiar el hash ni lanzar excepciones: A `UnderConstruction`, A `Blocked`, A cuyo encargo ya está Empezado aunque el tramo aún figure `ConfirmedNotStarted`, y A que es la obra nueva de un tramo En reemplazo. `[PREGUNTA: aplicada la recomendada: el último caso sigue rechazado, porque partir la obra nueva obliga a decidir cuál de sus partes retira el tramo viejo]` — `Build_AcrossARoadWhoseWorksAreNotToBegin_…`, `…WhoseOrderHasBegun_…`, `…WhoseOrderDoesNotGoOn_…`, `Build_AcrossTheReplacementOfARoad_…`
- [x] CA-H114-6: todo plano que `Validate` acepta se aplica sin excepción: cruces de A y B a varios ángulos y en ladera, con semilla fija. Si el talud de B pisa el encargo de A fuera de las celdas del nodo, `Validate` lo rechaza con `earthworks_rejected`. — `Build_AcrossRoadsAtManyAnglesAndSlopes_…`, `Build_WhoseBanksTreadOnTheOrder…`, `Build_TwoRoadsAcrossOneNotStarted_…`, `Build_AcrossTwoRoadsNotStartedBesideTheirNode_…`
- [x] CA-H114-7: `Build_CuttingAnUnfinishedSection_IsNotBuildable` (`BuildRoadTests.cs`) se cambia: conserva `UnderConstruction` y `Blocked`. — `Build_CuttingAnUnfinishedSection_IsNotBuildable`
- [x] CA-H114-8: guardar y cargar justo después de aplicar B da el mismo hash N pasos después que la partida sin guardar. — `…_SavedLoadedAndContinued_GivesTheSameHash`
- [x] CA-H114-9: en una ladera donde la cota de A en el cruce (siguiendo el terreno) no coincide con la interpolada entre sus extremos, con A y B terminados cada celda de la plataforma del nudo nuevo tiene la cota del plano de esa plataforma que da la evaluación de B con A en la red, en su centro. — `Build_AcrossARoadThatFollowsAHollow_LeavesThePlatformOnItsPlane`

## Notas de implementación
- **Encargos de las partes.** `IRoadWorkOrders.TryGetFootprint` ya da las celdas y las cotas del encargo de A: cada celda va a la parte cuyo eje tenga más cerca (en empate, la primera). Se lee antes de cancelar. `RoadNetwork.Split` no pasa el encargo a las partes, así que cada una guarda el suyo con `RememberWorkOrder`.
- **Plataforma del nudo nuevo.** Las cotas del encargo viejo no la conocen. Cada parte de A que llega al nudo se encarga con la plataforma que ya llevan las piezas de B (`PlannedPiece.Surface.Platforms`), que prevalece sobre la franja (`JunctionPlatform.Lay`): así A y B piden el mismo nivel en las mismas celdas.
- **Orden al aplicar.** Leer el encargo de A, cancelarlo, partir A, encargar sus partes con las celdas del nodo nuevo y, por último, encargar B.
- **Valoración de B.** El encargo vivo de A no conoce el nodo nuevo, así que hoy solaparía con B. `RoadNodeCells` lleva además el grupo del camino cortado: dentro de las celdas de ese nodo, su encargo va con B. Se identifica por grupo y no por encargo porque la captura no publica el encargo de cada tramo.
- **Estado del tramo y del encargo.** La vista previa solo ve el estado del tramo; `Validate` comprueba además el del encargo (`TryGetState`) y devuelve `ResultChanged` si ya está Empezado.
- **A que sustituye a otro tramo.** Se reconoce por un tramo `BeingReplaced` del mismo camino que comparte un nodo con A; se puede leer también de la captura.
- **Otros manejadores.** `MoveNodeHandler` rechaza todo movimiento que corte (`PiecesOf` pide una sola pieza). Lo demás de mover un nodo es la [122](historia-122-mover-un-nodo-con-la-obra-sin-empezar.md).

## Decisiones propias
- **Celdas del nodo nuevo**: las de siempre (a media anchura del camino más ancho) más las de su plataforma. Solo con el radio de 2 m, un cruce de dos caminos de 4 m fuera de la rejilla de celdas se rechazaba siempre que A tuviera encargo. Vale solo para el nodo que parte un camino sin empezar; los demás no cambian.
- **Uniones fundidas**: si el plano corta dos caminos sin empezar junto a su nodo, cada parte y cada tramo lleva todos los cortes de la plataforma que pone.
- **Taludes del encargo de A**: no se reparten como cotas pedidas, porque las partes los vuelven a calcular; repartirlos los haría crecer en cada corte. Lo separa `AskedOf`.
- **`Validate` ensaya los encargos** (`CanReplace`) antes de aceptar. En 600 partidas al azar con tres cruces cada una, la vista previa y el comando coincidieron siempre.
- **A con encargo bloqueado o cancelado** y el tramo sin empezar: `NotBuildable`, porque nada va a cambiar por sí solo; Empezado y Terminado, `ResultChanged`.
- **Taludes que otro tramo había cedido** (S1 de la previa): quien sustituye a un encargo no cede una celda a quien solo la tenía cedida al sustituido. Donde dos encargos cambian la misma celda manda el último, y eso es lo que comparan los tests.
- **Cotas de plataforma** (M1): fuera de la franja solo se conservan las que están en las celdas de sus nodos; cada nodo guarda las de su plataforma.
- `[PREGUNTA: aplicada la recomendada: la obra nueva de un tramo En reemplazo sigue sin poder cortarse (CA-H114-5)]`

**Cuándo se rechaza por taludes**: en 900 cruces al azar, ninguno con la pendiente máxima por debajo del 12,5 % en cada eje; entre 15 y 20 %, del 13 al 29 %, con `earthworks_rejected`.

## Fuera de alcance
- A con la obra empezada: [118](historia-118-cruzar-un-camino-con-la-obra-empezada.md).
- Que la vista previa cuente lo que está en cola: [115](historia-115-la-vista-previa-cuenta-los-caminos-en-cola.md). Sin ella, F3 sigue fallando por la huella donde cruzar A cambie lo que se ve de B; en llano la huella es la misma y B ya se construye (visto en `BuildRoadTests`).
- El tramo cuya tierra mueve entera otro encargo (TD-508): [120](historia-120-un-tramo-no-nace-construido-con-la-tierra-de-otro-sin-mover.md).
- `SplitSectionHandler` y borrar una curva, que siguen con su regla.
- La confirmación al editar un tramo en obra (CA-48 de caminos), que necesita `construccion/obras`.

## Archivos (5 de producción, los previstos)
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadTerraformingRequest.cs
- src/Simulation/Roads/BuildRoadHandler.cs
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs

Si hace falta un sexto, se para y se parte la historia.

**Deudas sobre estos archivos**: TD-495 (espera a la 080), TD-497 (historia 090), TD-502 (historia caminos 010d), TD-508 (historia 120) y TD-533 (su disparador no lo cumple esta historia). La TD-496 y la historia caminos 060 se cerraron como inalcanzables por la D78: esta historia vuelve a hacer alcanzable partir un tramo con encargo vivo, y lo resuelve en el manejador (CA-H114-2), sin tocar `RoadNetwork.Split`.

## Dependencias
- La 079b y la 079b-6 ya están en `main` (2026-12-26). Cambiaron en `RoadPlanEvaluator.cs` los solapes (`TouchPastTheirCuts`), no `CutsOfUnfinishedRoads`: el recuento de archivos no cambia.
- En serie con la 090 y la 112 (`RoadPlanEvaluator.cs`) y con la 119 (`BuildRoadHandler.cs`).
- Desbloquea: 115, 118 y 120.

## Qué cambia en el hash y el soak
El formato del guardado no cambia. Una partida sin cruces sobre obras da el mismo hash; soak corto de 10 días por tanda.

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (2026-12-26): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CutUnfinishedRoadTests"`: 15 fallan, 3 pasan (los rechazos que ya existían de CA-H114-5). Los fallos son de aserción, porque hoy el cruce da `unfinished_road`:
```
Build_AcrossARoadNotStarted_SplitsItAtTheNewNode(isHillside: True, endZ: 50000)
  Assert.True() Failure: rejected: 1   (outcome.Applied)
Build_AcrossARoadWhoseOrderHasBegun_IsRejectedAsChangedAndNothingChanges
  Assert.Equal() Failure  Expected: ReasonCode { Id = -1 }  Actual: ReasonCode { Id = 1 }
Build_AcrossRoadsAtManyAnglesAndSlopes_AppliesWhatThePreviewAccepts
  Assert.InRange() Failure  Range: (40 - 120)  Actual: 0
```
**Verde final** (`f5478e45`, Release): rápidas de `TheGrass.sln`: 12.532 pasan (10.042 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas que ya lo estaban. Lentas de `Roads` y `Terraforming`: 27 pasan. Build sin warnings, formato limpio en lo tocado, `comprobar-premisas.ps1` sin hallazgos. SimCli, semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, los de `main` desde vegetación 029. Falta el soak corto de la tanda.

**Arreglos de la previa** (S1, M1 y menores). Fallo inicial:
```
Build_AcrossASectionThatSharesBanksWithTheNext_LeavesTheWholeRoadAtTheSameLevels(crossingX: 18000)
  Assert.Equal() Failure: Collections differ
Build_AcrossARoadWithAPlatform_LeavesItAtTheSameLevels(east: 2589, …)
  Assert.True() Failure: rejected: 1   (la vista previa lo aceptaba)
Build_AcrossARoadWhoseOrderDoesNotGoOn_IsRejectedAsNotBuildableAndNothingChanges
  Assert.Equal() Failure  Expected: ReasonCode { Id = 1 }  Actual: ReasonCode { Id = -1 }
```
Verde final de la rama entera: rápidas de `TheGrass.sln` (`d884efd2`): 12.554 pasan (10.064 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas que ya lo estaban. Lentas de `Roads` y `Terraforming`: 27 pasan. Build sin warnings, `comprobar-premisas.ps1` sin hallazgos. Formato limpio en lo tocado. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios. Falta el soak corto de la tanda.

**Tests cambiados aparte de CA-H114-7**: `Build_WithTheFingerprintOfAnotherState_…` usa ahora un camino paralelo que solapa: cruzar uno sin empezar en llano ya no cambia la huella.

## Revisión de código
Autorrevisión de la sesión (2026-12-26); falta la independiente previa a la integración.
- Comprobaciones automáticas: OK. ADR-0003 y ADR-0016: COMPLIANT (el mismo evaluador sobre el estado y la captura). Arquitectura: CLEAN (`BuildRequests` solo recibe la interfaz de lectura de los encargos). TDD: OK, test (`c43011f1`) antes que implementación (`e2baf333`).
- Previa independiente (`production/informes/revisiones/previa-r847-herr-114.md`): S1, M1, m1, m2, m3 y m5 cerrados aquí; M2 y m4 en la [121](historia-121-unirse-a-un-nodo-con-la-obra-sin-terminar.md); el defecto de `MoveNodeHandler` en la [122](historia-122-mover-un-nodo-con-la-obra-sin-empezar.md). La [123](historia-123-quitar-un-tramo-no-deja-a-su-vecino-sin-taludes.md) la encontró esta sesión. Falta el repaso del revisor.
- Veredicto: APPROVED.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
