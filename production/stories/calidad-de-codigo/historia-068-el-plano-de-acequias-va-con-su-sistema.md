# Historia 068: El plano de acequias va con su sistema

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
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`), segunda parte de la 067.
**Qué hace**: `DitchPlan` sale de `DitchPlanEvaluator.cs` y pasa a `HydraulicWorks`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H068-1: `DitchPlan` está en `HydraulicWorks` sin cambiar de nombre ni de firma, y `HydraulicWorks` no usa `Preview`.
- [ ] CA-H068-2: la lista `ConfirmsADitchPlan` de `ArchitectureTests` se amplía solo con `DitchPlan`.
- [ ] CA-H068-3: sin cambio de comportamiento: batería rápida y lentas de `Preview` y `HydraulicWorks` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H068-4: ningún par de carpetas nuevo en `folder-cycles-baseline.txt`; commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción:
- src/Simulation/HydraulicWorks/DitchPlan.cs (nuevo; sale de `Preview/DitchPlanEvaluator.cs`)
- src/Simulation/Preview/DitchPlanEvaluator.cs
- src/Presentation/Tools/DitchPreview.cs (`using`)

`DitchGhost` tiene el `using` desde la 067; `DitchConfirmation` y `DitchPlanController`, desde antes.

## Fuera de alcance
`DitchPlanPreview` y `DitchTracePreview` (075): usan `PlanPartClass`, y moverlos antes abriría el cruce `HydraulicWorks → Preview` dentro del círculo.

## Dependencias
Depende de: la nota al ADR-0016 y 067.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
