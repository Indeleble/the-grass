# Historia 114: Cruzar un camino con la obra sin empezar lo parte y se construye

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: En curso (5 archivos, recontados el 2026-12-26 contra `25ae7e96`, con la 079b y la 079b-6 en `main`) · **Rama**: `sesion/r847-herr-114`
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
- [ ] CA-H114-1: con A `ConfirmedNotStarted`, con encargo sin empezar o sin encargo, un plano B que lo corta en X o en T es construible y `roads.build` se aplica. (Aserción que falla hoy: `Applied` es falso.) La red queda con A partido en dos tramos vivos y B unido al nodo nuevo.
- [ ] CA-H114-2: el encargo de A pasa a Cancelado sin pasar por Cerrando y sin tramos de cierre, y cada parte que cambia el terreno recibe el suyo, en el grupo de A.
- [ ] CA-H114-3: en el modo de validación, sobre una ladera donde los dos caminos solo piden desmontes, 10 pasos después de aplicar B las partes de A y los tramos de B están `Built` y no queda ningún encargo vivo de esos caminos.
- [ ] CA-H114-4: la vista previa sobre la captura y la validación sobre el estado dan la misma huella para ese B (ADR-0016 D8).
- [ ] CA-H114-5: se sigue rechazando, sin cambiar el hash ni lanzar excepciones: A `UnderConstruction`, A `Blocked`, A cuyo encargo ya está Empezado aunque el tramo aún figure `ConfirmedNotStarted`, y A que es la obra nueva de un tramo En reemplazo. `[PREGUNTA: aplicada la recomendada: el último caso sigue rechazado, porque partir la obra nueva obliga a decidir cuál de sus partes retira el tramo viejo]`
- [ ] CA-H114-6: todo plano que `Validate` acepta se aplica sin excepción: cruces de A y B a varios ángulos y en ladera, con semilla fija. Si el talud de B pisa el encargo de A fuera de las celdas del nodo, `Validate` lo rechaza con `earthworks_rejected`.
- [ ] CA-H114-7: `Build_CuttingAnUnfinishedSection_IsNotBuildable` (`BuildRoadTests.cs`) se cambia: conserva `UnderConstruction` y `Blocked`.
- [ ] CA-H114-8: guardar y cargar justo después de aplicar B da el mismo hash N pasos después que la partida sin guardar.
- [ ] CA-H114-9: en una ladera donde la cota de A en el cruce (siguiendo el terreno) no coincide con la interpolada entre sus extremos, con A y B terminados cada celda de la plataforma del nudo nuevo tiene la cota del plano de esa plataforma que da la evaluación de B con A en la red, en su centro.

## Notas de implementación
- **Encargos de las partes.** `IRoadWorkOrders.TryGetFootprint` ya da las celdas y las cotas del encargo de A: cada celda va a la parte cuyo eje tenga más cerca (en empate, la primera). Se lee antes de cancelar. `RoadNetwork.Split` no pasa el encargo a las partes, así que cada una guarda el suyo con `RememberWorkOrder`.
- **Plataforma del nudo nuevo.** Las cotas del encargo viejo no la conocen. Cada parte de A que llega al nudo se encarga con la plataforma que ya llevan las piezas de B (`PlannedPiece.Surface.Platforms`), que prevalece sobre la franja (`JunctionPlatform.Lay`): así A y B piden el mismo nivel en las mismas celdas.
- **Orden al aplicar.** Leer el encargo de A, cancelarlo, partir A, encargar sus partes con las celdas del nodo nuevo y, por último, encargar B.
- **Valoración de B.** El encargo vivo de A no conoce el nodo nuevo, así que hoy solaparía con B. `RoadNodeCells` lleva además el grupo del camino cortado: dentro de las celdas de ese nodo, su encargo va con B. Se identifica por grupo y no por encargo porque la captura no publica el encargo de cada tramo.
- **Estado del tramo y del encargo.** La vista previa solo ve el estado del tramo; `Validate` comprueba además el del encargo (`TryGetState`) y devuelve `ResultChanged` si ya está Empezado.
- **A que sustituye a otro tramo.** Se reconoce por un tramo `BeingReplaced` del mismo camino que comparte un nodo con A; se puede leer también de la captura.
- **Otros manejadores.** `MoveNodeHandler` usa el mismo evaluador, pero ya rechaza todo movimiento que corte (`PiecesOf` pide una sola pieza): no cambia.

## Fuera de alcance
- A con la obra empezada: [118](historia-118-cruzar-un-camino-con-la-obra-empezada.md).
- Que la vista previa cuente lo que está en cola: [115](historia-115-la-vista-previa-cuenta-los-caminos-en-cola.md). Sin ella, F3 sigue fallando por la huella.
- El tramo cuya tierra mueve entera otro encargo (TD-508): [120](historia-120-un-tramo-no-nace-construido-con-la-tierra-de-otro-sin-mover.md).
- `SplitSectionHandler` y borrar una curva, que siguen con su regla.
- La confirmación al editar un tramo en obra (CA-48 de caminos), que necesita `construccion/obras`.

## Archivos (5 de producción, contados el 2026-12-25 contra `80d341ae`)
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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
