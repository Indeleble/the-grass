# Historia 110: El plano de caminos admite trazos de pasarela

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: En curso · **Rama**: sesion/r1088-pasarela-trazos · **Última actualización**: 2026-12-28
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S-M
> **Origen**: sin ella nadie puede pedir una pasarela: la subherramienta existe (`SubTool.Footbridge`) pero el ensamblador manda siempre el tipo 0.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9; `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)

## Criterios de aceptación
- [ ] Cada trazo del plano recuerda si es camino o pasarela; se fija al empezarlo y lo conservan terminar, reabrir, invertir, deshacer y la devolución de un plano rechazado.
- [ ] El ensamblador manda cada tramo de pasarela con el id del tipo marcado en las reglas; un plano mezcla ambos.
- [ ] Un trazo de pasarela sale con cada extremo a su altura sobre el punto elegido; por defecto 0,5 m, con el valor en `data/`. El plano guarda una altura por extremo, para que la 156 la cambie.
- [ ] Sin reglas de pasarela, un trazo de pasarela no se ensambla.
- [ ] La consulta, la confirmación y las piezas usan el mismo ensamblado.
- [ ] Con una pasarela y un camino en el plano, deshacer todo y rehacer devuelve a cada trazo su clase, aunque la subherramienta activa sea otra. Test antes.

## Nota de implementación
La clase viaja en `PlanSpan`, que `PointPlaced` ya guarda: `PlanContent.Add` la toma del primer punto del trazo (cuyo tramo hoy se ignora) y `PlanStroke` la conserva al terminar, reabrir e invertir. Así deshacer y rehacer la mantienen sin tocar `PlanHistory.cs`.

## Alturas (decisión del usuario, 2026-12-28)
Los dos extremos tienen altura configurable, 0,5 m por defecto; elegirla es la historia 156.

## Archivos (5)
`src/Presentation/Tools/PlanStroke.cs`, `ToolPlan.cs`, `RoadPlanAssembler.cs`, `PlanGhost.cs` (`AssemblerOf`), `RoadPlanController.cs`.

## Dependencias
029d-1. En serie por `ToolPlan.cs` con 051, y por `RoadPlanAssembler.cs` con 041 y 051b.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Footbridge" -m:1`, con las firmas vacías: 12 fallan y 38 pasan.
```
FootbridgeStrokeTests.AStrokeStartedWithTheFootbridge_StaysOne_...   Assert.NotNull() Failure: Value is null
FootbridgeStrokeTests.UndoingAllAndRedoing_GivesEachStrokeItsClass   Expected: [True, False] Actual: [False, False]
FootbridgeStrokeTests.TheAssembledPlan_MixesARoadAndAFootbridge      Expected: [(0, 4000), (1, 1500)] Actual: [(0, 4000), (0, 4000)]
FootbridgeStrokeTests.TheEndsOfAFootbridge_AreTheirHeight...         Expected: [1016000, 1026000] Actual: [0, 0]
FootbridgeStrokeTests.WithoutFootbridgeRules_...                     Assert.Single() Failure: 2 items
RoadPlanControllerTests.AFootbridgeStroke_IsAskedAndConfirmed...     Expected: (1, 1200, 5100) Actual: (0, 1500, 0)
PlanGhostTests.TheGhostOfAFootbridge_IsAssembledWithItsType          Expected: 1 Actual: 0
```
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: es la 111)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
