# Historia 023: Órdenes, muros y acopios para la tasación: tipo y publicador

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-17)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r252-herramientas-023
> **Sesión**: Opus (lectores compartidos con la simulación)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: informe de preparación del 2026-12-17. Además del terreno, `WorkOrderValidation` lee los encargos (`IsOverlapped`, `IsOfEarlierSegment`, `IsPlannedByRoad`, `GoesWith`), los muros en pie (`StandingWalls.Finished`), los acopios y almacenes bajo la huella (`ClearingOfStores.StoresOn`) y la previsión de acopios automáticos (`ISurplusForecast.AutomaticsFor`). Nada de eso se publica.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D8; ADR-0010 (aprobado), nota del 2026-12-02 (objeto inmutable por referencia, forma B).
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [x] CA-H023-1: el publicador añade un objeto inmutable con los encargos sin terminar (id, huella, grupo de camino, celdas de sus nodos y cotas objetivo de sus tramos) y con los muros en pie, en orden estable; responde a las cuatro preguntas de encargos de `WorkOrders.Roads.cs` igual que el estado en ese paso. — `IsOverlapped_AnswersAsTheState…`, `IsOfEarlierSegment_AnswersAsTheState…`, `IsPlannedByRoad_AnswersAsTheState…`, `GoesWith_AnswersAsTheState…`, `GoesWith_ForTheFinishedOrderOfAStandingWall…`, `Publish_SharesTheStandingWallsInTheOrderOfTheState`
- [x] CA-H023-2: lleva los acopios y almacenes (id y celdas) y lo que la previsión necesita (capacidad y sitio libre); «acopios bajo esta huella» da lo mismo y en el mismo orden que `ClearingOfStores.StoresOn`. — `StoresOn_GivesWhatTheClearingGivesInTheSameOrder`, `Publish_SharesTheStockpilesByIdWithTheirCellsAndFreeRoom`, `AutomaticsFor_GivesWhatTheSurplusOfTheStateGives`
- [x] CA-H023-3: tras confirmar, avanzar o cancelar un encargo, o cambiar un acopio, sale un objeto nuevo y el anterior no cambia; sin cambios se reutiliza la misma referencia. — los tests `Publish_After…` y `Publish_WithoutChanges_SharesTheSameReference`
- [x] CA-H023-4: el hash es el mismo con y sin publicador; lo publicado no se guarda. — `TheHash_IsTheSameWithAndWithoutThePublisher`, `WhatIsPublished_IsNotSaved`

`[PREGUNTA: aplicada la recomendada: un solo objeto publicado para encargos, muros y acopios, porque la tasación los lee juntos y del mismo paso]`

## Notas de implementación
- Comprobar al empezar qué necesita exactamente `StockpileSurplus.AutomaticsFor` (usa `StockpilePlacement`, que mira el suelo). Si la previsión no se puede responder con el objeto publicado más las capas de 022, parar y sacar la previsión a una historia propia; no se sustituye por cero, porque cambia el trabajo y con él la huella del plano.
- Comprobado: la previsión se puede responder. De `StockpilePlacement` solo usa `ReceiversNear` (preparado, no mojado, sin encargo sin terminar encima; el orden por distancia no afecta a la suma); no consulta obstáculos, cotas ni el agua del momento. El bucle se comparte entre el estado y lo publicado (`StockpileSurplus.AutomaticsFor` estático).

### Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` Los almacenes entran al publicador por un `Func<IReadOnlyList<ClearingStore>>` (todos, por sitio ascendente): `IStoragePort` solo responde por huella y hoy no tiene implementación en producción. Lo conecta 024.
- Además de los encargos sin terminar se publican los terminados o cancelados que son de un camino, sin huella ni cotas: `GoesWith` se pregunta por el encargo dueño de un muro en pie, que ya ha terminado.
- El cambio se detecta comparando con el objeto vigente, sin contador de revisión en `WorkOrders` ni en `Stockpiles` (no toca más archivos ni el hash).

## Archivos
Producción: 4, con tope de 5. `Stockpiles.cs` no hizo falta; sí `StockpileSurplus.cs`.
- src/Simulation/Publication/PublishedEarthworks.cs (nuevo)
- src/Simulation/World/Terraforming/EarthworksPublisher.cs (nuevo)
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs (lo que se publica de los encargos)
- src/Simulation/World/Terraforming/StockpileSurplus.cs (bucle de la previsión, compartido)
- tests/Simulation.Tests/World/Terraforming/EarthworksPublisherTests.cs (nuevo; no cuenta)

## Fuera de alcance
Registrar el publicador en la raíz (024); los lectores de la captura (015b-2); replicar en `Presentation` (015b-3).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación.

**Fallo inicial** (con firmas que compilan y publican un objeto vacío): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~EarthworksPublisherTests"`. Fallan por aserción, por ejemplo:
- `StoresOn_GivesWhatTheClearingGivesInTheSameOrder(cells: "100 400")`: `Assert.Equal() Failure: Collections differ` · `Expected: ["2:100", "901:100"]` · `Actual: []`
- `AutomaticsFor_GivesWhatTheSurplusOfTheStateGives(kind: "partly full")`: `Assert.Equal() Failure: Collections differ` · `Expected: [0, 1, 1, 2]` · `Actual: []`
- `Publish_SharesTheUnfinishedOrdersByAscendingIdWithTheirFootprints`: `Expected: [1, 2, 3, 5]` · `Actual: []`
- `TheHash_IsTheSameWithAndWithoutThePublisher`: `Expected: 4` · `Actual: 0`

**Verde final** (commit `ff828df4`):
- `EarthworksPublisherTests`: 38 pasan, 0 fallan.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8429 (Simulation) + 1481 (Presentation) pasan, 0 fallan.
- Lentas: `Category=Slow&FullyQualifiedName~Terraforming` 12 pasan; `…~Publication` 1 pasa.
- `dotnet build TheGrass.sln` sin warnings; `dotnet format TheGrass.sln --verify-no-changes` limpio.
- `dotnet run --project tools/SimCli -c Release -- --seed 1 --days 1`: día 1 12:00, paso 360, `8bb943b6427d9e34`, igual que main. Sin soak: el publicador no está registrado.

## Dependencias
- Depende de: nada pendiente (encargos, muros y acopios existen en el código). No espera a la raíz.
- Desbloquea: 024, 015a (el tipo) y 015b-2.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no cambia.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `PublishedEarthworks.cs`, `EarthworksPublisher.cs`, `WorkOrders.Roads.cs`, `StockpileSurplus.cs`, `EarthworksPublisherTests.cs`
1. Para saber si algo cambió, `EarthworksPublisher` recorre en cada paso todos los tramos (`StandingWalls.Finished`, también los terminados) y reserva las filas de acopios; la forma B de ADR-0010 apunta a coste 0 por paso — Consecuencia: el coste por paso puede crecer con el historial de obras en cuanto se registre — Propuesta: medir con SimCli en la historia 024.
2. El orden por sitio ascendente de los almacenes es contrato del `Func` inyectado y el publicador no lo comprueba — Consecuencia: si quien lo conecte los da en otro orden, `StoresOn` deja de coincidir con `ClearingOfStores.StoresOn` y con él el orden de los tramos de vaciado de la vista previa — Propuesta: deuda (disparador: historia 024, al conectar el `Func`).

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS).
