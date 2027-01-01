# Historia 014: Evaluador del plano de acequias (misma resolución y solera que el manejador)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH2 y OH9; extensión de trazado, reglas 27, 29 y 32
> **Estado**: Hecha (2027-01-01)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1189-evaluador
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1189: implementada; arreglos de la revisión previa)

## Contexto
**Origen**: la herramienta tiene que decir, antes de confirmar, si el trazo se puede construir y por qué no, con **la misma función** que el manejador (ADR-0020, pautas). Evalúa sobre la captura del mundo, como el plano de caminos y el de terreno (087), fuera del hilo de la simulación.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 27 (un comando por plano, cuatro estados de validez), 29 (datos de hoy, sin predicciones: nada de «el agua no entrará») y 32 (radio mínimo «ajustado», solera, sentido); `agua/obras-hidraulicas` (aprobada), reglas 3 y 10.
**Pruebas**: CA-05, CA-07 y CA-42 en el plano (la misma causa que daría el manejador); CA-28 solo el dato del perfil (la vista es de la 016).
**Requisitos**: TR-trazado-009, TR-trazado-012.
**ADR**: ADR-0020 (aprobado), D2 y pautas; ADR-0016 (aprobado), D3 y D5; ADR-0017 (aprobado), dibujo del plano; ADR-0010 y ADR-0011 (aprobados), captura y evaluación fuera del hilo.
**Ensamblados**: Simulation (Preview) · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `CaptureTerrainReader.TryGetChannel` y `Channels` lanzan `NotSupportedException` («la captura no lo tiene», `src/Simulation/Preview/CaptureTerrainReader.cs:13`, `:35`, `:37`); `WorldCapture` ya captura el bloqueo de columna (`WorldCapture.cs:71`).
- `RoadPlanEvaluator` (`src/Simulation/Roads/RoadPlanEvaluator.cs`) es el modelo de evaluador por partes con clases y motivos.

## Criterios de aceptación
- [x] La captura guarda qué caras tienen fila de canal (y su ancho, para dibujar), y `CaptureTerrainReader.TryGetChannel` la da; guarda además el alzado de los obstáculos y `CaptureTerrainReader.Effective` lo da, porque `DitchFaceUse` lo lee para ver los muros (test antes: hoy lanza). Lo demás sigue lanzando. Test antes (aserción que falla: `TryGetChannel` sobre una cara con canal en la captura lanza `NotSupportedException`). — `DitchPlanEvaluatorTests.Capture_AFaceWithACanal_…`, `…Capture_AFinishedWall_…`; `CaptureReadersTests.Readers_OfferNoWater_…`
- [x] `DitchPlanEvaluator`: para cada trazo del plano, resuelve con `GridResolve.ResolveChannel` y `DitchFaceUse` (005) sobre la captura, calcula la solera con `DitchBed` (003) y devuelve la clase (Construible / No construible) con todos los motivos y la parte del trazo a la que se refieren (la cara o el tramo); un arco bajo el radio mínimo se devuelve **ajustado** al radio, no rechazado (regla 32), y el ajuste usa el mismo `CurveLimits` que caminos con `min_ditch_curve_radius_m`. El evaluador da el **mismo motivo** que el manejador también para edificio, encargo sin terminar (`ditch_face_under_works`) y muro (`ditch_face_in_wall`); los encargos los da `CaptureWorkOrderSites`. — `…Evaluate_WhatCannotBeDug_…`, `…ABuildingOnACell…`, `…AnArcUnderTheRadius_…`, `…WidthAndDepthOutOfRange…`, `…TooDeep_NamesTheFirstFace…`
- [x] El comando que arma el plano confirmado lleva el trazo ya ajustado y la lista de caras resuelta; el manejador de la 005 lo acepta (test de ida: evaluar → comando → manejar, sobre el mismo mundo, sin rechazo). — `…Evaluate_ABuildableTrace_GivesTheCommandTheHandlerAccepts`
- [x] Mismo motivo en el plano y en el manejador para: cara con canal (también la del propio trazo), celda con camino, fuera del mapa, demasiado honda (test por motivo). — `…Evaluate_WhatCannotBeDug_…`, `…ARoadPlannedAndNotStarted…`, `…ASecondTraceOverAFace…`, `…PassesAFaceTwice…`, `…OverTheBattersOfARoad_…`
- [x] Cada trazo del plano lleva ancho, hondo, toma, pendiente y bocas; el evaluador los pasa a la solera y al comando (versión 2 de la 040), y da los mismos motivos que el manejador para ancho, hondo y toma fuera de rango y para una boca sin hueco. Aquí las bocas llegan dadas: encontrarlas, recortar y partir es de la [041](historia-041-recortar-en-la-boca-y-partir-al-cruzar.md). — `…Evaluate_WhatCannotBeDug_…`, `…AMouthWithAHollow_…`
- [x] Datos de hoy: el perfil de solera (cota del terreno y solera por cara, en orden de trazo) se da como dato; ningún motivo ni aviso depende del agua (regla 29). — `…Evaluate_GivesTheGroundAndTheBedOfEachFaceInTraceOrder`

## Archivos
Producción: 6 (la ficha preveía 4), más 7 del arreglo de la revisión previa (abajo).
- src/Simulation/Preview/WorldCapture.cs
- src/Simulation/Preview/CaptureTerrainReader.cs
- src/Simulation/Preview/DitchPlanEvaluator.cs (nuevo) `[PREGUNTA: aplicada la recomendada: en `Preview`, junto a la captura, como los demás evaluadores que leen la captura; alternativa: `HydraulicWorks/`]`
- src/Presentation/Tools/CaptureBuilder.cs (es quien construye `WorldCapture`, `CaptureBuilder.cs:109`; confirmado con Grep)
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs (las comprobaciones pasan a `DitchSurvey`, común al manejador y al plano)
- src/Simulation/HydraulicWorks/DitchFaceUse.cs (admite los caminos leídos de una captura)
Arreglo de los hallazgos 1 y 2 (pasa del límite de 6 archivos; va en esta misma rama antes de integrar, como pide la revisión previa y ha confirmado la principal):
- src/Simulation/Publication/PublishedRoadNetwork.cs (cada tramo publica su encargo)
- src/Simulation/Roads/RoadNetworkPublisher.cs
- src/Simulation/Roads/RoadNetwork.cs (tomar o dejar un encargo sube `Revision`)
- src/Simulation/Roads/RoadFootprints.cs (solo un comentario)
- src/Simulation/Publication/PublishedEarthworks.cs (un encargo terminado conserva su huella y no estorba a nadie)
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs
- src/Simulation/Vegetation/FreeCells.cs (hallazgo 7)

Tests: `tests/Simulation.Tests/Preview/` (nuevos y los de `CaptureReadersTests.cs:265`, que hoy esperan la excepción y cambian).

## Fuera de alcance
- Imán y guías (regla 30), trazo libre suavizado, invertir sentido, fijar soleras que no sean la toma, empalme como rama: después de lo jugable mínimo `[PREGUNTA: aplicada la recomendada: lo jugable mínimo traza con puntos en recto y en curva, como el primer caminos]`.
- Tierra excavada en el resumen (ver la 005).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro.

## Qué cambia en el hash, la huella y el soak
Nada (la captura y el evaluador están fuera del hash).

## Dependencias
- Depende de: 040 (y, ya hechas, 003 y 005).
- Desbloquea: 041.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (solo firmas):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Preview.DitchPlanEvaluatorTests|…CaptureReadersTests"`
- `Capture_AFaceWithACanal_IsReadAsTheStateReadsIt`: `System.NotSupportedException : The capture does not hold it…`
- `Evaluate_*`: `System.NotImplementedException`
- `CaptureBuilderTests.Build_WithDitchesPublished_…` (Presentation.Tests): 1 con error, 25 superados.
- `Evaluate_UnderAFootbridge_IsBuildable` se escribió después de la implementación (cobertura, sin rojo previo).
**Fallo inicial de los arreglos** (`d26e3eb52`; 4 con error, 165 superados):
- `Evaluate_OverTheBattersOfARoad_…(Finished)`: esperado `NotBuildable`, obtenido `Buildable` (hallazgo 1).
- `…(CancelledAndClosing)`: esperado `ditch_face_under_works`, obtenido `ditch_face_occupied` (hallazgo 2).
- `Publish_TheEndedOrderOfARoad_KeepsItsFootprint`: esperado `[50]`, obtenido `[]`.
- `Publish_AfterASectionTakesOrGivesUpItsOrder_SharesIt`: esperado `[null, 7, null]`, obtenido `[null, null, null]`.
- Sin rojo previo, como cobertura: los encargos sin empezar y en obra, el camino retirado,
  `BuildDitchTests.Build_OverTheBattersOfABuiltRoad_IsRejected` (el manejador ya lo hacía bien) y
  `TheEndedOrderOfARoad_IsInNobodysWayAsInTheState` (vigila que la huella publicada no estorbe).
**Fallo inicial del hallazgo 7**: `Run_AfterTheWorkOfARoadEnds_GreensItsBattersAgain`, `Finished` y `Cancelled`:
`Assert.True() Failure`, la hierba de la celda del talud seguía en 0 aunque `IsFree` ya la daba por libre.
**Verde final**:
- `dotnet build` sin avisos; `dotnet format --verify-no-changes` limpio.
- Rápidas (`TheGrass.sln`, `Category!=Slow`): Presentation 3810 superadas; Simulation 12079, con 2 fallos que corrigió
  `ac103d951`; repetidas `Preview`, `HydraulicWorks` y `StraightStrokeLimits`: 241 superadas. No hay lentas en `Preview`
  ni `HydraulicWorks`.
- SimCli `--seed 1 --days 1` (Release, 8 hilos): día 1 12:00 `53c88b320adbd892`, sin cambios.
- Tras los arreglos (`5929038a6`): rápidas, Simulation 12 090 y Presentation 3 810 superadas; lentas en Release de
  `Roads`, `Terraforming`, `Publicacion`, `Session`, `SimCli` y `Presentation`, 262 superadas; día 1 12:00
  `53c88b320adbd892`, sin cambios.
- Tras el hallazgo 7: rápidas, Simulation 12 092 y Presentation 3 810 superadas; lentas en Release de `Vegetation` y
  `Terraforming`, 53 superadas; día 1 12:00 `53c88b320adbd892`, sin cambios (ese día no hay caminos).
- `comprobar-deuda.ps1`: sin deuda abierta en los archivos.

## Decisiones propias
- Un `ditches.build` por trazo (historia 005); el comando único por plano de la regla 27 lo hace la historia 052.
  Los trazos se evalúan en orden y las caras de uno construible cuentan como ocupadas para los
  siguientes.
- [PREGUNTA: aplicada la recomendada: el arco ajustado conserva el giro y crece, como en caminos; lo que le sigue se
  desplaza con su final.]
- [PREGUNTA: aplicada la recomendada: la captura dice que una cara con canal no es toma ni tiene compuerta, porque
  `PublishedDitches` no lo publica; ninguna regla del plano lo lee.]
- El camino de tierra se lee en la captura como en el estado: de cada tramo vivo que no sea pasarela, la huella de su
  encargo, terminado o no, o su franja si no tiene.
- El manejador rechaza por el mismo motivo que antes (el primero); el plano da todos los que puede calcular.
- Un canal que no cabe en el registro de la GPU da `ditch_refused_by_the_ground` también en el plano.

## Revisión de código
**Revisión independiente** (r1192, `previa-r1189-evaluador.md`): CON DEFECTOS, 6 hallazgos; el repaso (r1193)
cierra esos seis y abre el 7. Repaso del 7 pendiente.
- 1 (serio, talud de un camino construido) y 2 (medio, camino cancelado en cierre): `ec752b758`. El plano va de cada tramo
  vivo a su encargo, como el manejador.
- 3 (medio, encargos de camino sin test): `d26e3eb52`, con `RoadWorkOrders` real en los tests del plano y del manejador.
- 4 (medio, un comando por plano): historia 052, delante de la 041 y la 015.
- 5 y 6 (menores): `5929038a6` y esta sección.
- 7 (serio, la hierba no volvía a los taludes de un camino terminado o cancelado): `FreeSoilMap.MarkTaken` ya solo cuenta
  los encargos sin terminar, como `FreeCells.IsFree`. Lo destapó `ec752b758`, y el barrido de entonces no lo vio porque
  solo miró `PublishedEarthworks`, `Presentation` y `Game`.

**Barrido de los lectores de la huella de un encargo** (repetido entero en `src`):

| Lector | Encargo terminado | Test |
|---|---|---|
| `FreeSoilMap.MarkTaken` | no cuenta (hallazgo 7) | `HerbaceousDayStepTests.Run_AfterTheWorkOfARoadEnds_GreensItsBattersAgain` |
| `PublishedEarthworks`: `IsOverlapped`, `IsOfEarlierSegment`, `IsPlannedByRoad`, `AutomaticsFor` | no cuenta (`Holds`) | `EarthworksPublisherTests.TheEndedOrderOfARoad_IsInNobodysWayAsInTheState` |
| `DitchPlanEvaluator.DirtRoadCells` | cuenta si su tramo vive | `DitchPlanEvaluatorTests.Evaluate_OverTheBattersOfARoad_…`, `…TakenAway_IsBuildable` |
| `WorkOrders.StillPublishes` (`EarthworksPublisher`) | compara la huella | `EarthworksPublisherTests.Publish_AfterAChangeOfFootprint_SharesANewObject` |
| `WorkOrders.TryGetUnfinishedAt` | no cuenta | `ConfirmWorkOrderTests.TryGetUnfinishedAt_…` (dos) |
| … la usa `FreeCells.IsFree` | no cuenta | `FreeCellsTests.IsFree_InTheFootprintOfAnUnfinishedWork_IsFalse` y el del hallazgo 7 |
| … la usa `StockpilePlacement` | no cuenta | `StockpileTests.Place_InTheFootprintOfAnUnfinishedOrder_…`, `StockpileSurplusTests.Surplus_SkipsTheStockpileUnderAnUnfinishedOrder` |
| … la usa `ClosingSurroundings` (`IsOccupied`, `CanReceive`) | no cuenta | ninguno con otro encargo al lado; anterior a la rama |
| `WorkOrders`: `IsOverlapped`, `IsOfEarlierSegment`, `IsPlannedByRoad` | no cuenta (`IsUnfinishedAt`) | `ConfirmWorkOrderTests.Confirm_OverAFinishedOrder_IsAccepted`, `RoadWorkOrderTests` |
| `WorkOrders.TryGetRoadFootprint` → `RoadFootprints.At` | cuenta si su tramo vive | `RoadWorkOrderFootprintTests`, `RoadFootprintsTests`, `BuildDitchTests.Build_OverTheBattersOfABuiltRoad_IsRejected` |
| `RoadWorkOrders`: `AskedOf`, `TakesBackBanks`, `InPlaceOf` | leen el estado, que la rama no cambia | `CutUnfinishedRoadTests`, `SharedBanksTests` (indirectos) |
| Guardado y hash (`WorkOrders.Saving`) | entera, siempre | `WorkOrdersSavingTests.A_road_order_keeps_its_group_its_nodes_and_its_footprint` |

`Presentation` y `Game` no la leen: `TerrainOrderCancel` solo mira el id y el estado.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
