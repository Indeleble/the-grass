# Historia 015b-2: El lector de movimiento de tierras de la captura

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r281-herramientas-015b-2
> **Sesión**: Opus (lectores compartidos con la simulación)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: parte 2 de 3 de la [015b](historia-015b-montar-la-captura-y-poner-precio.md).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D8 (el evaluador es el mismo que usa `BuildRoadHandler`).
**Versión del ADR**: ADR-0016 2026-12-02
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [x] CA-H015b-1 (ADR-0016 D8, criterio 1; `Evaluate_APlanOverAWorldWithRoads_…`): GIVEN un mundo con caminos y un plano de caminos de seguir el terreno THEN `RoadPlanEvaluator` da la misma `PlanEvaluation` y la misma huella con los lectores de la captura que con `RoadStateReaders` del mismo paso.
- [x] CA-H015b2-1 (`Evaluate_ASegmentOverTheCapture_…` ×6 y `…AStockpileUnderTheFootprint…`): lo mismo con, por separado: una celda con `NoBuilding`, una columna bloqueada por un canal, un encargo ajeno sin terminar sobre la huella, un muro en pie junto a una excavación y un acopio bajo la huella. Cada caso da el mismo código o los mismos tramos que sobre el estado.
- [x] CA-H015b-4 (`Readers_OfferNoWater_…`): la evaluación no lee agua: el suelo entra solo por la cota y la columna, y ninguna clase de parte cambia por que haya agua sobre las celdas (ver la pregunta aplicada en 015a).

## Notas de implementación
- Parámetros de terraformación y sustratos entran por el constructor, ya cargados; no se leen de `data/` aquí.
- Si la tasación llama a un miembro de `ITerrainReader` que la captura no ofrece, se para: se amplía 022 o se abre otra historia de publicación.

## Archivos
Producción: 5, con tope de 5 (se añadió `RoadWorkOrders.cs`, reclamado aparte).
- src/Simulation/Preview/CaptureEarthworksReader.cs (nuevo)
- src/Simulation/Preview/CaptureWorkOrderSites.cs (nuevo: encargos y muros sobre lo publicado)
- src/Simulation/Preview/CaptureStores.cs (nuevo: acopios bajo la huella y previsión)
- src/Simulation/Preview/CaptureReaders.cs (de 015a: ofrece `Earthworks`)
- src/Simulation/World/Terraforming/RoadWorkOrders.cs (`EvaluateWith` estático: una sola evaluación para el estado y la captura)
- tests/Simulation.Tests/Preview/CaptureEarthworksReaderTests.cs (nuevo; no cuenta)

## Fuera de alcance
Montar la captura desde la réplica (015b-3); planos de terreno, muros y acequias.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación.

**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CaptureEarthworksReaderTests"`; firmas que compilan, el lector de la captura devuelve una evaluación vacía): 8 fallan por aserción, 1 pasa (`Readers_OfferNoWater…`, el agua ya era `null`):
- `Evaluate_APlanOverAWorldWithRoads_…` — `Assert.Equal` de `PlanFingerprint`: esperado 12097666478364466850, obtenido 4767538258330316883.
- `Evaluate_ASegmentOverTheCapture_…(ForeignUnfinishedOrder)` — `ReasonCode` esperado 4 (`OverlapsWorkOrder`), obtenido 0.
- `…(ColumnLockedByAChannel)` — esperado 3 (`HydraulicWork`), obtenido 0.
- `…(NoBuildingCell)` — esperado 2 (`BuildingInFootprint`), obtenido 0.
- `…(StandingWallBesideTheDig)` — esperado 8 (`WallWithoutSupport`), obtenido 0.
- `…(Plain)` y `…(StockpileUnderTheFootprint)` — `Footprint` esperado `[2802, 2866, …]`, obtenido `[]`.
- `Evaluate_AStockpileUnderTheFootprint_…` — esperado `[Emptying]`, obtenido vacío.

**Verde final**: `dotnet build TheGrass.sln` 0 warnings · `dotnet format --verify-no-changes` OK · rápidas `--filter "Category!=Slow"`: Simulation 8571 y Presentation 1615 pasan, 0 fallan · lentas de `Preview` (12) en verde; no hay lentas de `Terraforming` · `tools/comprobar-premisas.ps1`: sin hallazgos · `CaptureEarthworksReaderTests`: 9 de 9. Sin soak: el hash no cambia (nada montado en la raíz).

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] **Sin demolición en la captura.** La tasación de un plano de caminos no demuele muros; `WorkOrderValidation.Orders` sigue lanzando `InvalidOperationException` sobre una captura y nada del camino de tasación lo llama.
- `CaptureReaders` gana un segundo constructor `(capture, substrates, parameters)`; el de 015a sigue sin `Earthworks` (lanza `NotSupportedException`).
- `CaptureStores` solo delega en `PublishedEarthworks` (que ya sabía `StoresOn` y `AutomaticsFor`) para dar `IStoreSites` e `ISurplusForecast`.
- Fallo de montaje del test tras el commit rojo: la validación del estado del test no tenía `ClearingOfStores`, y el caso del acopio no daba el vaciado; se corrigió en el commit `feat`.

## Revisión de código
Fecha: 2026-12-18 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CaptureEarthworksReader, CaptureWorkOrderSites, CaptureStores, CaptureReaders, RoadWorkOrders
1. El comentario de `WorkOrderValidation.Orders` («until a capture can demolish (story 015b-2)») queda desfasado: la captura no demuele por decisión — Consecuencia: quien lo lea buscará una demolición que no llegará — Propuesta: reescribirlo en la historia que toque ese archivo (no cabe aquí: sería el 6.º de producción).
2. `CapturedChunk.Column` crea un arreglo y una vista por llamada y la tasación la lee por celda de la huella — Consecuencia: posible coste de la vista previa por fotograma — Propuesta: medir con la sonda de render antes de cachear.
3. La paridad con acopios solo se prueba sin acopios libres que cambien la previsión de montones automáticos; no hay test de cruce — Consecuencia: una divergencia futura entre `PublishedEarthworks.AutomaticsFor` y `StockpileSurplus` cambiaría el precio de la vista previa frente al del encargo — Propuesta: test de cruce en 015b-3 o 021b-1.

## Dependencias
- Depende de: 015a y 015b-1 (023 Hecha). Toca `CaptureReaders.cs` de 015a: en serie después de ella. Hash y soak: ninguno.
- Desbloquea: 015b-3 y 021b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min, 2026-12-19-bateria.md); 017a y 027b quedan Implementada (sin capturas / rueda no probada).
