# Historia 068b-2: La etiqueta no dice «radio mínimo» en las curvas que bajan de él

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (2026-12-27, r974; 3 archivos de producción)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27

## Contexto
**Origen**: CA-H068b-8, partido de la [068b](historia-068b-las-curvas-de-dos-quiebros-juntos-bajan-del-radio-minimo.md) porque con él pasaba de 6 archivos.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11, «Dos quiebros muy juntos», y Preguntas abiertas, 23; `pruebas.md`, CU-05.

**Cómo está**: con la 068b las curvas de dos quiebros sin sitio salen con `IsAdjusted`, y `PlanMarkBuilder.MarkOfParts` añade `tools.reason.min_radius` a todo lo ajustado. La etiqueta dice «Limitada por el radio mínimo de este camino», y es falso: esas curvas quedan por debajo. Es solo el texto: el plano se construye bien.

## Criterios de aceptación
- [ ] CA-H068b2-1 (era CA-H068b-8): la etiqueta del plano del caso mínimo de la 068b sale «Ajustada» sin `tools.reason.min_radius` (test en `tests/Presentation.Tests`; fallo inicial: sale el motivo).
- [ ] CA-H068b2-2: un quiebro solo, abierto al radio mínimo, sigue diciendo `tools.reason.min_radius`; también si el mismo trazo tiene además dos quiebros juntos.
- [ ] CA-H068b2-3: si el evaluador da `min_radius`, la etiqueta lo dice como hoy.

## Archivos (3)
- `src/Presentation/Tools/RoadPlanAssembler.cs`: conoce el radio mínimo; dice de cada parte ajustada si quedó por debajo (`ArcRadius.IsAtLeast`).
- `src/Presentation/Tools/PlanGhost.cs`: `SectionSource` lleva el dato.
- `src/Presentation/Tools/PlanMarkBuilder.cs`: añade el motivo solo si alguna parte ajustada llega al mínimo.

## Dependencias
068b. Conviene integrarlas juntas: con la 068b sola, el texto es falso en ese caso.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
