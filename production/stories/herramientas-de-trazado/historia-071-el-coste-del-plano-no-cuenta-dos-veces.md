# Historia 071: El coste del plano no cuenta dos veces el área de los cruces

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-24)
> **Rama**: sesion/r536-071
> **Capa**: Simulación (superficie y evaluador del plano)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Origen**: deuda TD-493 (caminos 010a y 010b-3). El área de los cruces y las celdas compartidas entre partes se cuentan dos veces: el plano muestra más trabajo (`road_work`) del que piden los encargos. **Disparador cumplido** (r527/061, previa r528): el panel de la herramienta muestra `road_work` desde la 017b (`ToolPanel.cs:70`, 2026-12-19).
**Qué hace**: el trabajo que muestra el plano es el que piden los encargos: cada celda se cuenta una vez aunque la compartan dos partes o un cruce.
**Premisa a verificar (lección de la 060)**: un test con dos partes que se cruzan debe mostrar en `main` un trabajo mayor que el de los encargos. Si ya coinciden, se descarta con el motivo escrito.

## Criterios de aceptación
- [x] CA-H071-1: dos partes que se cruzan dan un `road_work` igual a la suma de los encargos sin doble conteo (fallo inicial: el área del cruce sale dos veces). — `BuildRoadTests.Preview_OfAJunction_ShowsTheAreaItsPiecesShareOnce` (X y T)
- [x] CA-H071-2: **Descartado con motivo (decisión del usuario, 2026-12-21)**: son 26 s de unas 300 h (< 0,01 %) y arreglarlo toca 5 archivos de terraformación, otro módulo, solo para igualar un precio que ya se redondea a la celda. No se abre la 071b. (Texto anterior:) celdas compartidas entre partes contadas una vez. — Trasladado [PREGUNTA: aplicada la recomendada: pasa a una historia propia (071b, propuesta en el informe)]. El área de superficie ya cuenta cada celda una vez (CA-H071-1). Lo que queda es la terraformación: el plano pide cada parte sin las anteriores y cobra dos veces su talud y su plataforma compartidos (26 s en la X de 10° de la premisa). Igualarlo exige que el puerto de terraformación evalúe una parte con las anteriores del plano ya encargadas (`WorkOrderValidation.OwnCells`): `IWorldReaders.cs`, `RoadWorkOrders.cs`, `WorkOrderValidation.cs` y `CaptureEarthworksReader.cs`, más `RoadTerraformingRequest.cs`. Es otro módulo y no está reclamado.
- [x] CA-H071-3: un plano sin cruces no cambia (acotado en la previa, m2: un plano cuyas secciones no comparten celdas; dos secciones encadenadas en ángulo comparten la de la esquina y la descuentan, ver «Decisiones propias»). — `BuildRoadTests.Preview_OfASectionOnASlope_ShowsItsAreaAndTheWorkOfItsOrder` y los 790 de `Roads` sin tocar
- [x] CA-H071-4: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00). — SimCli Release `--seed 1 --days 1`: 12:00 `b8dd4e089ab7259d`, 24:00 `85298827815ebb70`

## Archivos
Producción (2, contados contra `main`): `src/Simulation/Roads/RoadTerraformingRequest.cs` (el trabajo de cada parte; reclamado en la sesión) y `src/Simulation/Roads/RoadPlanSurface.cs` (`CellsUnder`). `RoadPlanEvaluator.cs` no cambia.
Tests: `tests/Simulation.Tests/Roads/BuildRoadTests.cs`.

## Fuera de alcance
La pantalla que muestra el coste (017b, ya hecha).

## Dependencias
- Depende de: 061 integrada (mismo `RoadPlanEvaluator.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1). Cambia el precio del plano, que entra en la huella con la que se aceptan `BuildRoad` y `MoveNode` (ver «Revisión de código»); el hash del día 1 es el mismo porque su escenario no traza caminos.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Premisa (comprobada en `main`, 9743709b)
Test de prueba con el puerto real de terraformación (`BuildRoadTests.Game`): X de 80 m y 40 m por 4 m sobre una ladera de 10°. El plano muestra 1 137 139 200 ms; el área de la unión (464 m² a 0,5 h/m²) más el trabajo de los encargos confirmados da 1 108 313 280 ms. Sobran 28 825 920 ms:
- **28 800 000 ms (8 h), el área del cruce contada dos veces** (16 m²): llega al jugador, porque el panel suma `road_work` (`ToolPanel.cs:70`), que el evaluador añade por tramo (`RoadPlanEvaluator.cs:51`).
- **25 920 ms (26 s), celdas de terraformación compartidas entre partes**: el segundo encargo de un mismo camino se salta lo que ya planifica el primero (`WorkOrderValidation.OwnCells`), pero el plano pregunta por cada parte como si no hubiera otras.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~BuildRoadTests.Preview_OfA" -m:1`), en terreno llano, sin encargos:
```
Preview_OfAJunction_ShowsTheAreaItsPiecesShareOnce(branchStartZ: 80000, areaM2: 464) [FAIL]
Expected: 835200000
Actual:   864000000
Preview_OfAJunction_ShowsTheAreaItsPiecesShareOnce(branchStartZ: 100000, areaM2: 392) [FAIL]
Expected: 705600000
Actual:   720000000
```
La X cobra 480 m² en vez de 464 y la T, 400 en vez de 392. `Preview_OfASectionOnASlope_ShowsItsAreaAndTheWorkOfItsOrder` (CA-H071-3) ya pasa: protege el plano sin cruces.

**Primer intento descartado**: descontar las celdas de la franja (`Strip`) quitaba 12 celdas en la X y 8 en la T (salían 432 y 368 m²). La franja suma las celdas que cruza el eje (`PathFootprint`, para que un camino estrecho no tenga huecos), y un eje sobre la frontera entre celdas las pone en las dos partes: es un efecto de la rejilla, no área repetida. Se cuentan solo las celdas cuyo centro queda bajo el ancho (`RoadPlanSurface.CellsUnder`).

**Verde final** (sobre `4541ee91`): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Roads" -m:1` → 792 pasan. `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Simulation 8933 y Presentation 2039 pasan, 0 fallan. Lentas de `Roads` (`Category=Slow&FullyQualifiedName~Roads`) → 3 pasan. Build sin warnings; `dotnet format --verify-no-changes` OK. `data/` no cambia. SimCli Release `--seed 1 --days 1`: 12:00 `b8dd4e089ab7259d`.

**Arreglos de la previa r540** (sobre `5d7c6b45`): dos tests nuevos que fijan el comportamiento ya implementado (m2, m3), sin cambio de producción, así que pasan desde el primer momento. `BuildRoadTests.Preview_OfA*` → 9 pasan. `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Simulation 8936 y Presentation 2039 pasan, 0 fallan. `dotnet format --verify-no-changes` OK. SimCli Release `--seed 1 --days 1`: 12:00 `b8dd4e089ab7259d`, 24:00 `85298827815ebb70`.

## Decisiones propias
- El área repetida se mide en celdas de 2 m (centro bajo el ancho), no con la intersección exacta de los rectángulos. En cruces en ángulo recto de caminos de 4 m alineados con la rejilla coincide con la geometría; en oblicuo difiere en alguna celda. (`RoadTerraformingRequest.cs`, `UnpricedAreaOf`)
  - **Caminos estrechos** (previa m3): con anchos que no son múltiplo de la celda (la senda de 1,5 m, `types.jsonc`), el descuento va por celdas enteras cuyo centro queda bajo los dos anchos. Una senda de 1,5 m que cruza un camino de 4 m solapa 6 m²: con su eje sobre los centros de una fila descuenta 2 celdas (8 m², 2 m² de más); con su eje sobre la frontera entre filas no cubre ningún centro y no descuenta nada (6 m² contados dos veces, como antes de la 071). Error máximo: menos de una celda (4 m², 2 h a 0,5 h/m²) por cada celda del cruce, en un sentido u otro. Se acepta porque es la misma rejilla con la que terraformación trabaja las celdas, el error es acotado y no se acumula (cada celda se descuenta como mucho una vez), y medir la intersección exacta de rectángulos y arcos sería otro cálculo para un precio que ya se redondea a la celda. Fijado en `BuildRoadTests.Preview_OfANarrowPathCrossingARoad_DiscountsTheWholeCellsUnderBothWidths` (272 y 280 m²).
- **Secciones encadenadas** (previa m2): el descuento vale para cualquier celda que ya cobró otra parte del plano, no solo en los cruces. Dos secciones de 4 m encadenadas en L comparten la celda de la esquina, que cubren los dos anchos, y se cobra una vez: 316 m², la unión, no 320. Es lo que pide la historia (el coste real no se cuenta dos veces donde las celdas se comparten), así que se mantiene y se acota CA-H071-3 a planos cuyas secciones no comparten celdas. Una sola sección con un quiebro sigue cobrando su largo por su ancho, como antes de la 071: sus cuerdas se fusionan y no se descuenta a sí misma (con el quiebro de 90° de la previa la sección ni siquiera tiene precio, porque no es un plano construible). Fijado en `BuildRoadTests.Preview_OfAnLInTwoSections_PricesTheCellAtTheCornerOnce`.
- La celda la cobra la primera parte construible en el orden del plano (secciones y, dentro, partes): el mismo orden en que `BuildRoadHandler` crea los encargos. Una sección que terraformación rechaza no cobra y deja sus celdas a la siguiente.
- El área de una parte no baja de 0 (`Math.Max`): valor técnico, para partes más cortas que las celdas que comparten.

## Revisión de código
Autorrevisión de la sesión, tras el filtro sin modelo. Falta la revisión independiente previa, que reparte la principal.
- **Filtro**: `tools/comprobar-premisas.ps1 -Rama sesion/r536-071`, sin hallazgos. Batería rápida y lentas de `Roads`, en verde (Verde final).
- **Arquitectura y determinismo**: solo `Simulation/Roads`, sin Godot. `_priced` es un `HashSet` del que solo se pregunta si contiene una celda; nunca se recorre, así que el orden no afecta. Los encargos y su trabajo no cambian (`BuildRoadHandler.Apply` usa `PiecesOf`, no `WorkOf`), pero el precio sí decide la aceptación: `BuildRoadHandler.Validate` y `MoveNodeHandler.Validate` evalúan el plano y `PlanEvaluation.Fingerprint` incluye los costes, así que una orden cuya huella se tomó con el precio anterior se rechaza con `ResultChanged` (corregido tras la previa, M1). Dentro de una misma versión la vista previa y la validación coinciden (`Build(plan).Applied` en los tests). **Consecuencia**: un registro de órdenes (`OrderLogReplay`) grabado antes de la 071 con un `BuildRoad` o `MoveNode` de secciones que comparten celdas no se reproduce igual. **Comprobado**: no hay ninguno en el repositorio. `tests/` y `data/` no guardan registros de órdenes; los escenarios visuales (`tests/visual/escenarios.jsonc`, con cruces) se trazan y confirman en la misma ejecución y sus esperados solo guardan piezas y cortes; la huella fija de `ConfirmationFingerprintTests` es de un plano de prueba, no de caminos; SimCli y el soak no trazan caminos.
- **Datos**: la tarifa sigue en `data/` (`SurfaceWorkPerM2`). `CellAreaMm2` sale de `GridResolve.CellSizeMm` (técnico).
- **Menor, aceptado**: `RoadPlanChecks.WorkOf` tiene estado (`_priced`). Hay que llamarlo una vez por sección y en el orden del plano. Su único llamador, `RoadPlanEvaluator.Evaluate`, lo hace así, y el `<summary>` lo dice. Pasar el conjunto por parámetro llevaría `EarthworksCostOf` a 5 parámetros, por encima del umbral.
- **Menor, aceptado**: `CellsUnder` vuelve a trazar los rectángulos que `Strip` ya trazó para la misma parte, un `ShapeCells` más por parte en cada evaluación. Es poco frente a la consulta de terraformación de esa parte.
- Veredicto de la autorrevisión: sin defectos abiertos.

## Deuda (comprobar-deuda -Rama)
- EXACTA TD-493: CA-H071-1 la paga en lo que toca al área. TD-493 está cerrada en el registro; las celdas de terraformación compartidas (CA-H071-2) se descartaron y no se abre la 071b.
- CARPETA (TD-467, 481, 494, 495, 498, 499, 501, 502, 526 y 529): ninguna ve cumplido su disparador con este cambio; no tocan el coste del plano.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
