# Historia 151: Con un solo punto, el panel no se queda en «Calculando…»

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: En curso · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: informe r951-097 (2026-12-27), defecto anterior: con un solo punto, `RoadToolFeed.cs:92` lo da por «calculando» y `RoadPlanController.cs:214` no pide nada sin un tramo
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada)

## Criterios de aceptación
- [ ] CA-H151-1: con un plano de caminos sin ningún tramo (un solo punto), el panel no dice «Calculando…» ni muestra un resumen; con el segundo punto se calcula como hoy. Test antes, con aserción que falla.
- [ ] CA-H151-2: lo mismo si el plano se queda sin tramos al deshacer.
- [ ] CA-H151-3: comprobar si Terreno tiene el mismo caso y, si lo tiene, arreglarlo aquí.

## Archivos (≤ 3)
`src/Presentation/Tools/RoadToolFeed.cs` y, si hace falta, `RoadPlanController.cs` o el de terreno, con sus tests.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~SinglePoint"`):
```
RoadToolFeedTests.APlanOfASinglePoint_IsNotCalculating_AndHasNoSummary_UntilTheSecondPoint: Assert.False() Failure  Expected: False  Actual: True
RoadToolFeedTests.APlanUndoneToASinglePoint_IsNotCalculating_AndLosesItsSummary: Assert.False() Failure  Expected: False  Actual: True
Con error: 2, Superado: 3, Total: 5
```
CA-H151-3: `TerrainToolFeedTests.APlanOfASinglePoint_IsNotCalculating_AndHasNoSummary` pasa sin cambiar código: Terreno no tiene el caso (`TerrainPlanController.HasEvaluatedPlan` ya exige dos puntos).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
