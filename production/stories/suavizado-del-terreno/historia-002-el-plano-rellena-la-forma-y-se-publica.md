# Historia 002: El plano rellena la forma y la publicación la conserva

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: `sesion/r1093-forma-excavada` · **Última actualización**: 2026-12-28
> **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017, ADR-0010 (aprobados; notas del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 2.

## Criterios de aceptación
- [x] El evaluador del plano rellena la forma desde el trazo de la zanja (cada trazo con su ancho y profundidad). Test antes. (`TerraformingPlanEvaluatorTests.CommandOf_*Shape*` y `…_GivesTheShapeOfEach…`)
- [x] La publicación lleva las formas, también las de encargos ya terminados, y también en la publicación completa tras cargar. (`ExcavationPublicationTests.Publish_SharesTheShapes*`, `_AFinishedOrder_*`, `_AfterLoading_*`)
- [x] Un encargo cancelado sin excavar nada no publica forma. (`Publish_AnOrderCancelledBeforeDigging_*`, `_WithNoSegmentDone_*`, `_AfterDiggingASegment_*`)
- [x] Publicar sin cambios no copia ni reserva de nuevo. (`Publish_WithoutChanges_*`, `_AfterAChangeOfSomethingElse_*`)

## Archivos (6)
`TerraformingPlanEvaluator.cs`, `PublishedEarthworks.cs`, `EarthworksPublisher.cs`, `WorkOrders.Excavations.cs`, `WorkOrders.cs`, `WorkOrders.Saving.cs`

## Dependencias
001.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ExcavationPublicationTests|FullyQualifiedName~TerraformingPlanEvaluatorTests.CommandOf"`, con firmas vacías):
- `CommandOf_TwoTrenchStrokes_…`: `Assert.Collection() Failure · Expected count: 2 · Actual count: 0`.
- `Publish_AFinishedOrder_KeepsItsShapes`: `Assert.Equal() Failure: Collections differ · Actual: []`.
- `Publish_AfterAChangeOfSomethingElse_…`: `Assert.False() Failure`.
- `Publish_WithoutChanges_…`: `System.NotImplementedException` en `StillPublishesExcavations`.

**Verde final** (2026-12-28, con la 002): `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 3543 de 3543 y Simulation 11268 con 1 omitida. Lentas en Release de `World`, `Session`, `SimCli` y publicación: 71 de 71. SimCli con río, semilla 1: día 1 12:00 `b51f042d117a7f13` y 24:00 `6afe0a3b8f8d1725`, sin cambio.

**Verde final tras los arreglos de la revisión** (2026-12-28): rápidas de la solución, Presentation 3543 de 3543 y Simulation 11281 con 1 omitida; lentas en Release de `World` y publicación, 5 de 5; SimCli con río, semilla 1: día 1 12:00 `b51f042d117a7f13` y 24:00 `6afe0a3b8f8d1725`, sin cambio.

## Decisiones propias
- Un trazo que no excava ninguna casilla no da forma.
- Las casillas de cada encargo se guardan hasta su siguiente corte (derivado, fuera del hash y del guardado): un corte solo rehace las de su encargo.
- `[PREGUNTA: aplicada la recomendada, ningún tramo de corte terminado]` «Cancelado sin excavar nada»: el terreno solo cambia al terminar un tramo.
- Lo excavado se publica en una lista aparte (`PublishedEarthworks.Excavations`), por encargo y por id ascendente: id, formas y casillas de sus tramos de corte terminados que no son de cierre. Los encargos terminados siguen sin publicarse como encargo. Un encargo sin forma (un camino) figura, sin formas, si excavó después de alguno con forma.
- La publicación se rehace al terminar un corte (`WorkOrders.DugRevision`, derivado, fuera del hash y del guardado); sin cambios no copia ni reserva.
- `WorkOrders.Excavations.cs` es archivo nuevo (6 en total): sale de `WorkOrders.Roads.cs`, que ya pasaba de 300 líneas.

## Regla para la 003
Una forma vale en una casilla mientras su suelo esté en la cota del fondo, con esta excepción: si la casilla figura en las `Cells` de alguna entrada, de las formas solo valen las de la **última entrada que la tiene y las posteriores**; las anteriores no. Si no figura en ninguna, valen todas. Una casilla que un encargo posterior encontró ya al fondo no está en sus `Cells`, así que en un cruce valen las dos.

## Revisión de código
Autorrevisión de la sesión (2026-12-28), sin hallazgos propios abiertos: la lista solo se copia cuando cambia, la comparación no reserva y lo publicado es inmutable. Nota para el revisor: la lista crece con la partida (no se quitan formas de casillas ya rellenadas; la vista las recorta, historia 003). Falta la revisión independiente, que reparte la principal.

Revisión independiente (`previa-r1093-forma-excavada.md`): M1 (casillas en las que una forma deja de valer), m2 (talud de cierre) y m3 (comentarios) arreglados. Tests: `Publish_GivesWithTheShapesTheCells*`, `_ACellDugAgain_*`, `_ACancelledOrderFinishedByAnother_*`, `_ACrossing_*`, `_ALaterExcavationWithoutShape_*`, `_AnOrderCancelledWithOnlyAClosingCut_*`.
**Fallo inicial de los arreglos:** `_GivesWithTheShapes…`: `Expected: [CellIndex 2] · Actual: []`; `_ACellDugAgain_…`: `Assert.Equal() Failure: Collections differ` (sobra la forma vieja); `_ALaterExcavationWithoutShape_…`: `Expected: 2 · Actual: 1`; `_OnlyAClosingCut_…`: `Assert.Empty() Failure`; arco imposible: `Expected: False · Actual: True`.

Segunda vuelta: m5 (`Publish_AfterAnotherOrderDigs_SharesTheCellsOfTheOrderThatDidNot`; **fallo inicial**: `Assert.True() Failure · Expected: True · Actual: False`), m6 y m7 arreglados.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: capturas dadas por buenas sin verlas (los defectos saldran al jugar); decisiones menores sin recopilar
