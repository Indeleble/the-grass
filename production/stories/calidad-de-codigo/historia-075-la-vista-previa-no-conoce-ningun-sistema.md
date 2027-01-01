# Historia 075: La vista previa no conoce ningún sistema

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
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). `DitchPlanPreview` y `DitchTracePreview` son lo último de `Preview` que usa un sistema. Van al final porque usan `PlanPartClass`: el cruce `HydraulicWorks → Preview` solo es inocuo cuando `Preview` ya no usa a nadie.
**Qué hace**: los dos pasan a `HydraulicWorks`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H075-1: en `Preview/` solo quedan `IPlanEvaluator`, `PlanEvaluation` y `PlanFingerprint`, que de `Simulation` solo usan `Hashing`. `Preview` no aparece en `folder-cycles-baseline.txt`.
- [ ] CA-H075-2: con las historias 020 a 035 y 058 hechas, `folder-cycles-baseline.txt` no tiene ninguna línea de `Simulation`.
- [ ] CA-H075-3: la lista `ConfirmsADitchPlan` de `ArchitectureTests` se amplía solo con estos dos tipos.
- [ ] CA-H075-4: sin cambio de comportamiento: batería rápida y lentas de `Preview` y `HydraulicWorks` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H075-5: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Simulation/HydraulicWorks/DitchPlanPreview.cs (viene de `Preview/`)
- src/Presentation/Tools/DitchGhost.cs (sobra un `using`)
- src/Presentation/Tools/DitchSight.cs (sobra un `using`)
- src/Presentation/Tools/DitchToolFeed.cs (sobra un `using`)
- src/Presentation/Tools/DitchPlanController.cs (sobra un `using`)

`DitchPreview` y `DitchConfirmation` ya tienen el `using` de `HydraulicWorks` y conservan el de `Preview`.

## Fuera de alcance
Los círculos de Presentation y Game (049 y 050).

## Dependencias
Depende de: la nota al ADR-0016 y 074. CA-H075-2 espera además a 020 a 035 y 058, con la 024 corregida (sección 5 de la propuesta).

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
