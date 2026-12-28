# Historia 002: El plano rellena la forma y la publicación la conserva

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Implementada
> **Rama**: `sesion/r1093-forma-excavada` · **Última actualización**: 2026-12-28
> **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017, ADR-0010 (aprobados; notas del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 2.

## Criterios de aceptación
- [x] El evaluador del plano rellena la forma desde el trazo de la zanja (cada trazo con su ancho y profundidad). Test antes. (`TerraformingPlanEvaluatorTests.CommandOf_*Shape*` y `…_GivesTheShapeOfEach…`)
- [x] La publicación lleva las formas, también las de encargos ya terminados, y también en la publicación completa tras cargar. (`ExcavationPublicationTests.Publish_SharesTheShapes*`, `_AFinishedOrder_*`, `_AfterLoading_*`)
- [x] Un encargo cancelado sin excavar nada no publica forma. (`Publish_AnOrderCancelledBeforeDigging_*`, `_WithNoSegmentDone_*`, `_AfterDiggingASegment_*`)
- [x] Publicar sin cambios no copia ni reserva de nuevo. (`Publish_WithoutChanges_*`, `_AfterAChangeOfSomethingElse_*`)

## Archivos (4)
`TerraformingPlanEvaluator.cs`, `PublishedEarthworks.cs`, `EarthworksPublisher.cs`, `WorkOrders.Roads.cs`

## Dependencias
001.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ExcavationPublicationTests|FullyQualifiedName~TerraformingPlanEvaluatorTests.CommandOf"`, con firmas vacías):
- `CommandOf_TwoTrenchStrokes_…`: `Assert.Collection() Failure · Expected count: 2 · Actual count: 0`.
- `Publish_AFinishedOrder_KeepsItsShapes`: `Assert.Equal() Failure: Collections differ · Actual: []`.
- `Publish_AfterAChangeOfSomethingElse_…`: `Assert.False() Failure`.
- `Publish_WithoutChanges_…`: `System.NotImplementedException` en `StillPublishesExcavations`.

**Verde final** (2026-12-28, con la 002): `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 3543 de 3543 y Simulation 11268 con 1 omitida. Lentas en Release de `World`, `Session`, `SimCli` y publicación: 71 de 71. SimCli con río, semilla 1: día 1 12:00 `b51f042d117a7f13` y 24:00 `6afe0a3b8f8d1725`, sin cambio.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada, ningún tramo de corte terminado]` «Cancelado sin excavar nada»: el terreno solo cambia al terminar un tramo.
- Las formas se publican en una lista aparte (`PublishedEarthworks.Excavations`), sin huella ni id de encargo: los encargos terminados siguen sin publicarse como encargo.
- Un trazo que no excava ninguna casilla no da forma.

## Revisión de código
Autorrevisión de la sesión (2026-12-28), sin hallazgos propios abiertos: la lista solo se copia cuando cambia, la comparación no reserva y lo publicado es inmutable. Nota para el revisor: la lista crece con la partida (no se quitan formas de casillas ya rellenadas; la vista las recorta, historia 003). Falta la revisión independiente, que reparte la principal.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
