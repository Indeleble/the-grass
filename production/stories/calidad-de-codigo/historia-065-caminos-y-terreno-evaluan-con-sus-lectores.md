# Historia 065: Caminos y terreno evalúan con sus propios lectores

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1g)
> **Estado**: Bloqueada (nota ADR-0016)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). Con la 063 y la 064 hechas, los dos evaluadores ya pueden pedir solo lo suyo.
**Qué hace**: `RoadPlanEvaluator` pide `IRoadPlanReaders`, y `TerraformingPlanEvaluator`, `ITerraformingPlanReaders`. `RoadStateReaders` implementa solo el de caminos. Se borra el puente `IPlanEvaluator<TPlan>`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H065-1: ningún archivo de `Roads` ni de `World/Terraforming` nombra `IWorldReaders`; de `Preview` solo usan `IPlanEvaluator`, `PlanEvaluation` (con sus partes) y `PlanFingerprint`.
- [ ] CA-H065-2: el manejador y la vista previa siguen llamando al mismo evaluador y dan la misma huella (tests existentes de `Preview` y `Roads`).
- [ ] CA-H065-3: `ReadOnlyReadersTests` reconoce los evaluadores por la interfaz de dos parámetros y sigue encontrando los dos.
- [ ] CA-H065-4: sin cambio de comportamiento: batería rápida y lentas de `Roads`, `World` y `Preview` en verde antes y después, sin tocar aserciones (solo la firma de los dobles); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H065-5: commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción (`src/Simulation/`):
- Preview/IPlanEvaluator.cs
- Roads/RoadPlanEvaluator.cs
- Roads/RoadStateReaders.cs
- World/Terraforming/TerraformingPlanEvaluator.cs

## Fuera de alcance
Mover `IWorldReaders` (074).

## Dependencias
Depende de: la nota al ADR-0016, 064 y 090 de herramientas (divide `RoadPlanEvaluator`; si crea archivos que nombran `IWorldReaders`, se vuelven a contar).

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
