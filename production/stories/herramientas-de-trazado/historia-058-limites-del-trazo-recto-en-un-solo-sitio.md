# Historia 058: Los límites del trazo recto se construyen en un solo sitio

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a la integración de la 040)
> **Capa**: Presentación (con un miembro nuevo en el lector de reglas de la simulación)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: deuda TD-527 y hallazgo M2 de la previa de la 040 (`production/informes/revisiones/previa-r464-caminos-040.md`). La construcción de `StraightStrokeLimits` (radio mínimo, tolerancia, anchura y tipo del trazo) está copiada tres veces: `RoadPlanLimits.cs` (simulación), `RoadPlanController.cs` (ensamblador) y `PlanMarkModel.PieceCutter` (colores de la 040). La prueba de arquitectura no deja a Presentación usar `RoadPlanLimits`. Si una copia cambia, se colorearía una geometría distinta de la evaluada y construida.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla de «lo que se ve es lo que se evalúa y se construye». **ADR**: ADR-0017 D9.
**Ensamblado**: Presentation y Simulation.

## Criterios de aceptación
- [ ] CA-H058-1: un único miembro de `IRoadRulesReader` (en `RoadPlan.cs`) entrega los `StraightStrokeLimits` de un tipo de camino; lo implementa la simulación sobre las reglas de `data/`. Test: para cada tipo de camino de `data/`, el valor es el mismo que el que ya usaba `RoadPlanLimits`.
- [ ] CA-H058-2: el controlador, el ensamblador y `PlanMarkModel` obtienen los límites de ese miembro y no construyen ninguno por su cuenta. Test de arquitectura o de búsqueda que falle si `new StraightStrokeLimits(` aparece fuera del implementador.
- [ ] CA-H058-4 (deuda TD-369, disparador cumplido por la 040): los tests de arquitectura de `tests/Simulation.Tests/ArchitectureTests.cs` y de `tests/Simulation.Tests/Architecture/` quedan en un solo sitio, en un commit `refactor` aparte, sin cambiar ninguna aserción.
- [ ] CA-H058-3: ninguna regla de comportamiento cambia: los tests de 039 y 040 pasan sin tocarlos; el hash del día 1 no cambia.

## Archivos
Producción: 5 (a recontar contra `main` antes de pasar a `Lista`).
- src/Presentation/Tools/RoadPlan.cs (miembro nuevo de `IRoadRulesReader`)
- src/Simulation/Roads/RoadPlanLimits.cs (implementación)
- src/Presentation/Tools/RoadPlanController.cs
- src/Presentation/Tools/PlanMarkModel.cs
- el implementador del lector de reglas en la raíz de composición (`ValleyView.cs` o el adaptador que `RoadPlanning.Rules` entregue)

## Fuera de alcance
Cambiar valores de `data/`, el modo curva (051), nuevos límites.

## Dependencias
- Depende de: 040 integrada (la copia de `PlanMarkModel` nace allí).
- En serie por `RoadPlanController.cs` con 041, 050 y 051; conviene antes de la 051 (disparador de TD-527).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (hash del día 1 sin cambio)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
