# Historia 064: Un evaluador dice qué lectores necesita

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
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). `IPlanEvaluator<TPlan>` nombra `IWorldReaders` y, con él, todos los sistemas.
**Qué hace**: nace `IPlanEvaluator<TPlan, in TReaders>` y Presentation pasa a usarlo con `IWorldReaders`. Como `TReaders` es contravariante, un evaluador que pide menos sirve donde se entregan todos los lectores. `IPlanEvaluator<TPlan>` queda de puente, heredando el nuevo, hasta la 065.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D7 y D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H064-1: `PreviewQuery`, `RoadToolWorld.EvaluatorFor`, `RequiresCapture` y `DitchPreview` usan la interfaz de dos parámetros; los evaluadores de `Simulation` no cambian.
- [ ] CA-H064-2: sin cambio de comportamiento: batería rápida y lentas de `Preview` en verde antes y después, sin tocar aserciones (solo la firma de los dobles); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H064-3: commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción:
- src/Simulation/Preview/IPlanEvaluator.cs
- src/Presentation/Tools/PreviewQuery.cs
- src/Presentation/Tools/RoadPlanController.cs
- src/Presentation/Tools/DitchPreview.cs

## Fuera de alcance
Quitar el puente (065).

## Dependencias
Depende de: la nota al ADR-0016 y 063. Nunca a la vez que 010 ni que otra historia de `RoadPlanController`.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
