# Historia 002: El plano rellena la forma y la publicación la conserva

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: En curso
> **Rama**: `sesion/r1093-forma-excavada` · **Última actualización**: 2026-12-28
> **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017, ADR-0010 (aprobados; notas del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 2.

## Criterios de aceptación
- [ ] El evaluador del plano rellena la forma desde el trazo de la zanja (cada trazo con su ancho y profundidad). Test antes.
- [ ] La publicación lleva las formas, también las de encargos ya terminados (hoy no se publican), y también en la publicación completa tras cargar.
- [ ] Un encargo cancelado sin excavar nada no publica forma.
- [ ] Publicar sin cambios no copia ni reserva de nuevo.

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

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
