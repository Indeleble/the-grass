# Historia 112: Las horas de preparar acopios no frenan la confirmación de un camino

> **Épica**: herramientas-de-trazado · **Estado**: Hecha (2026-12-30) · **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo 2 de `production/informes/revisiones/previa-r774-herramientas-105-104.md`
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 4 · **ADR**: ADR-0016 (aprobado) D7 y D8
> **Cambia la simulación**: sí (lo que comparan la vista y el dueño; ni el estado ni las órdenes).

## Contexto
El coste `road_work` suma `segment.Work`, que en los desmontes incluye preparar los acopios automáticos previstos (`WorkOrderValidation.cs:366` y `:389`; lo suma `RoadPlanSurface.WorkOf`, `:80-83`). `PlanEvaluation.Fingerprint()` mezcla ese total, y lo comparan `PlanConfirmation.Settle` y `BuildRoadHandler` / `EditRoadHandlers`. Si cambia el sitio libre en los acopios, el camino da `Differs` o el dueño lo rechaza. La zanja ya está resuelta (historia 104).

## Criterios de aceptación
- [x] CA-H112-1: un camino visto con otra previsión de acopios (de 0 a 8 h, de 8 a 16 h y de 8 a 0 h) lo acepta `BuildRoadHandler.Validate`. (`Build_SeenWithAnotherForecastOfStockpiles_IsAccepted`)
- [x] CA-H112-2: si cambia el resto del trabajo, el dueño lo rechaza con `ResultChanged`. (`Build_SeenWithOtherEarthworks_IsRejectedAsChanged`)
- [x] CA-H112-3: el coste que se enseña sigue incluyendo la preparación. (`Preview_WithStockpilesToPrepare_ShowsTheirHoursInTheCost`)

## Diseño (decisión propia: la menor que sirve a la vista y al dueño a la vez)
- `Preview/PlanEvaluation.cs`: `AddCost(string itemId, long amount, long notCompared = 0)`. `Costs` enseña `amount`; `WriteCosts` mezcla `amount - notCompared` (un diccionario aparte). Con `notCompared` 0 la huella no cambia: el vector fijado en `ConfirmationFingerprintTests` sigue igual.
- `Roads/RoadPlanSurface.cs`, `WorkOf`: devuelve además `evaluation.StockpilePreparation`.
- `Roads/RoadTerraformingRequest.cs`, `RoadPlanChecks.WorkOf`: la suma por pieza y la devuelve.
- `Roads/RoadPlanEvaluator.cs`: `EarthworksCostOf` la devuelve y el `AddCost` de `RoadPlanCosts.Work` la pasa como `notCompared`.

La vista y los dos manejadores no cambian: comparan `Fingerprint()`.

## Archivos (4)
Los cuatro de arriba. Tests: `tests/Simulation.Tests/Roads/RoadStockpilePreparationTests.cs` (nuevo), con un `IRoadWorkOrders` de prueba cuyo `Evaluate` da un desmonte con `StockpilePreparation` (validar no pide nada más del puerto).

## Dependencias
Ninguna abierta. Sitios: `PlanEvaluation.cs:78-121`; `RoadTerraformingRequest.cs:429-451` (`RoadPlanChecks.WorkOf`); `RoadPlanEvaluator.cs:40-91`. En serie con las historias de caminos que toquen `RoadTerraformingRequest.cs` o `RoadPlanEvaluator.cs`.

## Qué cambia en el hash y el soak
El estado no cambia: punto del día 1 12:00 y batería de `Roads` y `Preview` con lentas. La huella de un `BuildRoadCommand` en cola cambia solo si hay preparación prevista.

## Evidencias
### Fallo inicial
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadStockpilePreparationTests" -m:1`
```
Build_SeenWithAnotherForecastOfStockpiles_IsAccepted (0→8, 8→16, 8→0) [FAIL]
   Assert.True() Failure
   Expected: True
   Actual:   False
Con error: 3, Superado: 2, Total: 5
```
Los dos que ya pasaban (CA-H112-2 y CA-H112-3) fijan lo que no debe cambiar.

**Verde final**
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadStockpilePreparationTests" -m:1`: 7 pasan (incluida la frontera de `notCompared`, añadida después).
- Rápidas, `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3190 pasan; Simulation 11010 pasan, 1 omitido, 0 fallan.
- Lentas en Release: `Roads` 30 pasan; `Preview` no tiene ninguna.
- `dotnet format --verify-no-changes`: sin cambios.
- SimCli `--seed 1 --days 1` (Release, 8 hilos): 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, los mismos que antes; sin infracciones de conservación.

## Revisión de código
Autorrevisión de la sesión r1017 (2026-12-27) sobre el commit `c3bb5c185` y el test posterior; la revisión independiente previa a integrar queda pendiente. **Sin cambios obligatorios ni sugerencias.**
- `notCompared` nunca supera el importe: `WorkOrderValidation.SegmentsOf` suma a los tramos de desmonte la misma preparación que declara en `StockpilePreparation`, y una pieza rechazada no tiene precio.
- Con `notCompared` 0 la huella no cambia (`ConfirmationFingerprintTests` en verde). El diccionario nuevo solo se consulta por clave, no se recorre.
- Construir y mover un nodo comparten `EvaluateFirst`, así que quedan cubiertos por el mismo cambio; borrar no compara huella. La zanja compara `OrderFingerprint` y no se toca.

**Hallazgo 1 de `previa-r1017-112.md` (2026-12-27):** tests añadidos para dos tramos, dos tramos cruzados (cada uno partido en dos piezas) y mover un nodo con otra previsión (`RoadStockpilePreparationTests`, 11 casos). El código ya cumplía; se comprobó que fallan con dos mutaciones temporales: `preparation =` en `RoadPlanChecks.WorkOf` (falla el de cruce) y sin acumular `notCompared` en `AddCost` (fallan el de dos tramos y el de cruce).

**Cambio posterior en la rama:** la historia comandos 021 pone versión a la huella, así que el vector fijado cambia después de esta historia (la frase «el vector fijado sigue igual» vale para los commits de la 112).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
