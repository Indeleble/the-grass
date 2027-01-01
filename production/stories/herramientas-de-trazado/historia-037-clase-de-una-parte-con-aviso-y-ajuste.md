# Historia 037: Una parte con aviso y con ajuste muestra el aviso

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (2026-12-24, sesión r759: el defecto no se puede dar hoy, porque ningún evaluador da aviso y ajuste en la misma parte. Disparador: la primera historia que añada un motivo de aviso a `RoadPlanEvaluator` o un ajuste a `TerraformingPlanEvaluator` la incluye en sus criterios)
> **Capa**: Núcleo (evaluador) y Presentación · **Tipo**: Lógica · **Estimación**: S-M
> **Origen**: hallazgo r343-a de la revisión previa de la 018b-1a (`previa-r343-herramientas-018b-1a.md`, repaso): `RoadPlanEvaluator.cs:111-112` toma la clase más alta de las razones, y `PlanPartClass` solo tiene `Buildable < Adjusted < NotBuildable`; el aviso es «Buildable con alguna razón», así que una parte con razón de aviso y de ajuste sale `Adjusted` y su aviso no se cuenta ni se muestra.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 3: «Si una parte tiene varias causas, su estado es el más grave (no construible > con aviso > ajustada > construible) y muestra todos los motivos» · **ADR**: ADR-0011 (aprobado)

## Criterios de aceptación
- [ ] CA-H037-1: el estado de una parte sigue el orden de la regla 3: con razón de aviso y de ajuste sale «con aviso» (aviso por encima de ajustada), y con una razón de no construible sigue siendo no construible; muestra todos los motivos.
- [ ] CA-H037-2: el resumen («N avisos»), «ir al siguiente problema» y el dibujo del plano cuentan y marcan esa parte como aviso (un solo predicado de aviso, el de `PlanSummary.IsWarning`).
- [ ] CA-H037-3: una parte solo ajustada sigue siendo «Ajustada» y no cuenta como aviso; una parte sin razones sigue construible.
- [ ] CA-H037-4: el resultado de la evaluación es determinista y no cambia el hash de la partida (la vista previa no se guarda).
- [ ] CA-H037-5 (previa de la 041, 2026-12-26): el orden vale también para el ajuste que pone la herramienta (arco abierto al radio mínimo, `IsAdjusted`): una parte con aviso que además se abrió sale «con aviso», con sus dos motivos, en la marca (`PlanMarkBuilder.MarkOfParts`) y en sus piezas (`PlanCut.ClassOfSection`). Hoy sale «Ajustada». Suma `PlanMarkBuilder.cs` y `PlanGhost.cs` a los archivos, y necesita que `PlanMarkClass` tenga aspecto para los avisos o que la historia que lo dé recoja este criterio.

## Archivos
Contados contra `main` en `9b27c417`: **1 de producción**, `src/Simulation/Roads/RoadPlanEvaluator.cs` (lo reclama `r691-079b`). `ClassOf` (`:111-112`) aplica el orden de la regla 3 y deja la parte como «Buildable con razón», que `PlanSummary.IsWarning` (`PlanSummary.cs:36`) y `PlanConfirmation.cs:246` ya cuentan como aviso: no hace falta un valor nuevo en `PlanPartClass`.

**Por qué no es alcanzable**: `ClassedReason` (`RoadPlanEvaluator.cs:116-129`) solo crea motivos de ajuste y de no construible; el único aviso del código es `TerraformingPlanEvaluator.cs:106`, y ese evaluador no ajusta. No hay fallo que escribir como test sin inventar un motivo.

**El dibujo** (CA-H037-2): `PlanMarkClass` no tiene clase «con aviso» y `PlanGhost.ClassOf` (`PlanGhost.cs:252-257`) pinta hoy como construible una parte avisada, también la del tramo sin excavar. Marcarlo en el plano no cabe en esta historia y queda para la que dé aspecto a los avisos.

## Dependencias
- Depende de: 018b-1a (Implementada, integrada: deja un único predicado de aviso). Desbloquea la comprobación en pantalla de la 018b-1b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (el evaluador no entra en el hash; confirmar con el punto del día 1 12:00)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
