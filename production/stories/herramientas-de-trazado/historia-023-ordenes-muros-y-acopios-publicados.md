# Historia 023: Órdenes, muros y acopios para la tasación: tipo y publicador

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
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
- [ ] CA-H023-1: el publicador añade un objeto inmutable con los encargos sin terminar (id, huella, grupo de camino, celdas de sus nodos y cotas objetivo de sus tramos) y con los muros en pie, en orden estable; responde a las cuatro preguntas de encargos de `WorkOrders.Roads.cs` igual que el estado en ese paso.
- [ ] CA-H023-2: lleva los acopios y almacenes (id y celdas) y lo que la previsión necesita (capacidad y sitio libre); «acopios bajo esta huella» da lo mismo y en el mismo orden que `ClearingOfStores.StoresOn`.
- [ ] CA-H023-3: tras confirmar, avanzar o cancelar un encargo, o cambiar un acopio, sale un objeto nuevo y el anterior no cambia; sin cambios se reutiliza la misma referencia.
- [ ] CA-H023-4: el hash es el mismo con y sin publicador; lo publicado no se guarda.

`[PREGUNTA: aplicada la recomendada: un solo objeto publicado para encargos, muros y acopios, porque la tasación los lee juntos y del mismo paso]`

## Notas de implementación
- Comprobar al empezar qué necesita exactamente `StockpileSurplus.AutomaticsFor` (usa `StockpilePlacement`, que mira el suelo). Si la previsión no se puede responder con el objeto publicado más las capas de 022, parar y sacar la previsión a una historia propia; no se sustituye por cero, porque cambia el trabajo y con él la huella del plano.

## Archivos
Producción: 4, con tope de 5.
- src/Simulation/Publication/PublishedEarthworks.cs (nuevo)
- src/Simulation/World/Terraforming/EarthworksPublisher.cs (nuevo)
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs (existe: enumerar lo que se publica)
- src/Simulation/World/Terraforming/Stockpiles.cs (existe: enumerar acopios, solo si hoy no se puede)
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

**Verde final**: —

## Dependencias
- Depende de: nada pendiente (encargos, muros y acopios existen en el código). No espera a la raíz.
- Desbloquea: 024, 015a (el tipo) y 015b-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
