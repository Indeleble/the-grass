# Historia 090: Partir el evaluador y las uniones del plano de caminos (TD-497)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista, en espera de que la 079b y la 079 estén integradas y limpias (tocan los mismos archivos)
> **Capa**: Simulación
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23

## Contexto
**Origen**: TD-497 (triaje r722). Medido contra `main` `052469a5`: `RoadPlanEvaluator.cs` tiene 481 líneas, de las que `RoadPlanChecks` es desde la 132; `RoadPlanJunctions.cs` tiene 555 y guarda cuatro cosas (`AxisWalk`, los registros, `PlanJunctionSet` y `RoadPlanJunctions`). El disparador («la próxima historia que los toque») se ha cumplido varias veces y los archivos han crecido.
**Qué hace**: mueve cada clase a su archivo. Sin cambiar ni una línea de comportamiento ni de firma.
**ADR**: ADR-0016 (aprobado) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H090-1: `RoadPlanEvaluator.cs` se queda con `RoadPlanEvaluator` y `ClassedReason`; la parte `partial` de `RoadPlanChecks` que tenía pasa a `RoadPlanChecks.cs`. El archivo nuevo nace con unas 360 líneas, por encima del umbral orientativo de 300: se acepta, porque es una sola clase y acortarla pide cambiar firmas, que este movimiento no hace; la revisión lo anota como excepción justificada.
- [ ] CA-H090-2: `RoadPlanJunctions.cs` se queda con `RoadPlanJunctions` y `PlatformCheck`; `PlanJunctionSet` pasa a `PlanJunctionSet.cs` junto con los registros `PlanEdge`, `JunctionEdge` y `CurveCut` (los comparten otros archivos de `Roads`), y `AxisWalk` a `AxisWalk.cs`.
- [ ] CA-H090-3: sin cambios de comportamiento: batería rápida y lentas de `Roads` en verde sin tocar ningún test; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H090-4: commits solo `refactor(...)`; build sin warnings y `dotnet format --verify-no-changes`.

## Archivos
Producción: 5.
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadPlanChecks.cs (nuevo)
- src/Simulation/Roads/RoadPlanJunctions.cs
- src/Simulation/Roads/PlanJunctionSet.cs (nuevo)
- src/Simulation/Roads/AxisWalk.cs (nuevo)

## Fuera de alcance
Las otras dos partes `partial` de `RoadPlanChecks` (`FootbridgePlan.cs`, `RoadTerraformingRequest.cs`); acortar métodos; `RoadPlanPieces.cs`.

## Dependencias
Depende de: 079b y 079 integradas. En serie con cualquier historia que toque `Simulation/Roads` (076 si usa sus condicionales, 080, 075).

## Deuda
Cierra TD-497. Pasar `tools/comprobar-deuda.ps1` al empezar: TD-494 y TD-495 están en archivos vecinos y no se pagan aquí.

## Evidencias
**Tipo**: Lógica (refactor) · **Exigido**: los tests existentes en verde antes y después.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
