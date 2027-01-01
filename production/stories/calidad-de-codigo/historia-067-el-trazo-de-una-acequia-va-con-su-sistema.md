# Historia 067: El trazo de una acequia va con su sistema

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
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). El plano de caminos vive en `Roads` y el de terreno en `World/Terraforming`; el de acequias, en `Preview`.
**Qué hace**: `DitchTrace`, `DitchCutPoint` y `DitchBedLimit` pasan a `HydraulicWorks`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H067-1: los tres tipos están en `HydraulicWorks` sin cambiar de nombre ni de firma, y `HydraulicWorks` no usa `Preview`.
- [ ] CA-H067-2: la lista `ConfirmsADitchPlan` de `ArchitectureTests` se amplía solo con `DitchTrace` y `DitchCutPoint`, por su nombre.
- [ ] CA-H067-3: sin cambio de comportamiento: batería rápida y lentas de `Preview` y `HydraulicWorks` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H067-4: ningún par de carpetas nuevo en `folder-cycles-baseline.txt`; commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Simulation/HydraulicWorks/DitchTrace.cs (viene de `Preview/`)
- src/Presentation/Tools/DitchGhost.cs (`using`)
- src/Presentation/Tools/DitchSight.cs (`using`)
- src/Presentation/Tools/DitchToolFeed.cs (`using`)
- src/Presentation/Tools/DitchTraces.cs (sobra el `using`)

`DitchPlanController` y los archivos de `Preview` que usan estos tipos ya tienen el `using` de `HydraulicWorks`.

## Fuera de alcance
El plano y lo que dice de él la vista previa (068 y 075).

## Dependencias
Depende de: la nota al ADR-0016 y 066. Nunca a la vez que otra historia de la herramienta de acequias.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
