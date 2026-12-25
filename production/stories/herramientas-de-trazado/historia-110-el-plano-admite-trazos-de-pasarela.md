# Historia 110: El plano de caminos admite trazos de pasarela

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Bloqueada (espera a caminos 029d-1)
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S-M
> **Origen**: sin ella nadie puede pedir una pasarela: la subherramienta existe (`SubTool.Footbridge`) pero el ensamblador manda siempre el tipo 0.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9; `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)

## Criterios de aceptación
- [ ] Cada trazo del plano recuerda si es camino o pasarela; se fija al empezarlo y lo conservan terminar, reabrir, invertir, deshacer y la devolución de un plano rechazado.
- [ ] El ensamblador manda cada tramo de pasarela con el id del tipo marcado en las reglas; un plano mezcla ambos.
- [ ] Un trazo de pasarela sale con sus dos extremos a la altura del terreno.
- [ ] Sin reglas de pasarela, un trazo de pasarela no se ensambla.
- [ ] La consulta, la confirmación y las piezas usan el mismo ensamblado.
- [ ] Con una pasarela y un camino en el plano, deshacer todo y rehacer devuelve a cada trazo su clase, aunque la subherramienta activa sea otra. Test antes.

## Nota de implementación
La clase viaja en `PlanSpan`, que `PointPlaced` ya guarda: `PlanContent.Add` la toma del primer punto del trazo (cuyo tramo hoy se ignora) y `PlanStroke` la conserva al terminar, reabrir e invertir. Así deshacer y rehacer la mantienen sin tocar `PlanHistory.cs`.

## [PREGUNTA: aplicada la recomendada]
En el MVP no se elige la altura de cada extremo (F3 permite 0 a `altura_pilar_max_m`): el tablero va de orilla a orilla. El control de altura es una historia posterior.

## Archivos (5)
`src/Presentation/Tools/PlanStroke.cs`, `ToolPlan.cs`, `RoadPlanAssembler.cs`, `PlanGhost.cs` (`AssemblerOf`), `RoadPlanController.cs`.

## Dependencias
029d-1. En serie por `ToolPlan.cs` con 051, y por `RoadPlanAssembler.cs` con 041 y 051b.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: es la 111)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
