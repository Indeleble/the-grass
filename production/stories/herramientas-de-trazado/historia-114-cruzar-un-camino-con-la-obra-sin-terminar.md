# Historia 114: Cruzar un camino con la obra sin terminar lo parte y se construye

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Bloqueada (`RoadPlanEvaluator.cs` está reclamado por `r691-079b`; al integrarla, recontar y pasar a Lista)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: M · **Modelo**: Opus (núcleo)
> **Origen**: hallazgo J2 de `production/informes/revisiones/hallazgos-abiertos.md` (flujo F3 de `tests/visual/flujos-mcp.md`); parte 1 de 2, con la [115](historia-115-la-vista-previa-cuenta-los-caminos-en-cola.md)
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 11; `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), regla 12 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-25

## Contexto
Dos caminos A y B que se cruzan, confirmados en pausa: B se rechaza. Hay dos causas, una detrás de otra (leídas en el código, sin ejecutar):
1. **La huella.** B se evaluó sin A, que solo está en la cola. Al reanudar, A se aplica primero; `BuildRoadHandler.Validate` evalúa B otra vez con A en la red, le sale otra huella y devuelve `ResultChanged` (`src/Simulation/Roads/BuildRoadHandler.cs:36-38`). Es el «el terreno cambió» que ve el jugador. Lo resuelve la 115.
2. **La D78.** Aunque la huella coincidiera, B no sería construible: `CutsOfUnfinishedRoads` (`src/Simulation/Roads/RoadPlanEvaluator.cs`) rechaza con `unfinished_road` todo cruce sobre un tramo `ConfirmedNotStarted`, `UnderConstruction` o `Blocked`, y A está sin terminar cuando se valida B. Lo resuelve esta historia.

La D78 era provisional («hasta la 011»); la 011 no la levantó y la épica de caminos anota que «levantarlo no tiene historia». La especificación sí decide: «Una unión nueva sobre un tramo en obra lo parte, así que cuenta como editarlo», y editarlo cancela su encargo y planifica lo nuevo **en el mismo comando** (caminos, regla 11).

Sola, esta historia ya arregla el caso con el juego corriendo: cruzar un camino aplicado que aún está en obra.

## Criterios de aceptación
Tests antes que la implementación, en `tests/Simulation.Tests/Roads/CutUnfinishedRoadTests.cs` (nuevo).
- [ ] CA-H114-1: con A `ConfirmedNotStarted` o `UnderConstruction`, un plano B que lo corta en X o en T es construible, y `roads.build` se aplica. (Aserción que falla hoy: `Applied` es falso.) La red queda con A partido en dos tramos vivos y B unido al nodo nuevo.
- [ ] CA-H114-2: el encargo de A que no ha terminado se cancela y cada parte que aún cambia el terreno recibe el suyo, en el grupo de A. Las celdas ya hechas no se vuelven a encargar.
- [ ] CA-H114-3: en el modo de validación, a los pocos pasos las dos partes de A y los tramos de B están `Built` y no queda ningún encargo vivo de esos caminos.
- [ ] CA-H114-4: la vista previa sobre la captura y la validación sobre el estado dan la misma huella para ese B (ADR-0016 D8).
- [ ] CA-H114-5: se sigue rechazando con `unfinished_road`, sin cambiar el hash: A `Blocked`, y A que es la obra nueva de un tramo En reemplazo. `[PREGUNTA: aplicada la recomendada: el segundo caso sigue rechazado, porque partir la obra nueva obliga a decidir cuál de sus partes retira el tramo viejo]`
- [ ] CA-H114-6: todo plano que `Validate` acepta se aplica sin excepción: cruces de A y B a varios ángulos y en ladera, con semilla fija. Si el talud de B pisa el encargo de A fuera de las celdas del nodo, `Validate` lo rechaza con `earthworks_rejected`.
- [ ] CA-H114-7: `Build_CuttingAnUnfinishedSection_IsNotBuildable` (`BuildRoadTests.cs`) se cambia: conserva solo el caso `Blocked`.
- [ ] CA-H114-8: guardar y cargar justo después de aplicar B da el mismo hash N pasos después que la partida sin guardar.

## Notas de implementación
- **Encargos de las partes.** `IRoadWorkOrders.TryGetFootprint` ya da las celdas y las cotas del encargo de A: cada celda va a la parte cuyo eje tenga más cerca (en empate, la primera). Se lee antes de cancelar. `RoadNetwork.Split` no pasa el encargo a las partes, así que cada una guarda el suyo con `RememberWorkOrder`.
- **Orden al aplicar.** Leer el encargo de A, cancelarlo, partir A, encargar sus partes con las celdas del nodo nuevo y, por último, encargar B.
- **Valoración de B.** El encargo vivo de A no conoce el nodo nuevo, así que hoy solaparía con B. `RoadNodeCells` lleva además el grupo del camino cortado: dentro de las celdas de ese nodo, su encargo va con B. Se identifica por grupo y no por encargo porque la captura no publica el encargo de cada tramo.
- **A que sustituye a otro tramo.** Se reconoce por un tramo `BeingReplaced` del mismo camino que comparte un nodo con A; se puede leer también de la captura.
- Los cierres de lo cancelado: valen las reglas de `CancelWorkOrderHandler`. Si un talud de cierre pisa las celdas de una parte o de B, manda lo nuevo (terraformación, regla 12).

## Fuera de alcance
- Que la vista previa cuente lo que está en cola: [115](historia-115-la-vista-previa-cuenta-los-caminos-en-cola.md). Sin ella, F3 sigue fallando por la huella.
- `SplitSectionHandler` y borrar una curva, que siguen con su regla.
- La confirmación al editar un tramo en obra (CA-48 de caminos), que necesita `construccion/obras`.

## Archivos (5 de producción, contados el 2026-12-25 contra `80d341ae`)
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadTerraformingRequest.cs
- src/Simulation/Roads/BuildRoadHandler.cs
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs

Si hace falta un sexto, se para y se parte la historia. Deudas sobre estos archivos: TD-495, TD-497 (historia 090), TD-502 y TD-533; ninguna se paga aquí.

## Dependencias
- Integrar o cerrar `r691-079b`. En serie con la 090 y la 112, que tocan `RoadPlanEvaluator.cs`.
- Desbloquea: 115.

## Qué cambia en el hash y el soak
El formato del guardado no cambia. Una partida sin cruces sobre obras da el mismo hash; soak corto de 10 días por tanda.

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
