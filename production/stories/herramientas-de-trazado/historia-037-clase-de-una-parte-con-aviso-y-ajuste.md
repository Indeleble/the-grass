# Historia 037: Una parte con aviso y con ajuste muestra el aviso

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (falta contar los archivos de producción contra `main`: el enum `PlanPartClass` lo usan el resumen, la confirmación, el modelo de marcas y el dibujo; si salen más de 5, partir)
> **Capa**: Núcleo (evaluador) y Presentación · **Tipo**: Lógica · **Estimación**: S-M
> **Origen**: hallazgo r343-a de la revisión previa de la 018b-1a (`previa-r343-herramientas-018b-1a.md`, repaso): `RoadPlanEvaluator.cs:111-112` toma la clase más alta de las razones, y `PlanPartClass` solo tiene `Buildable < Adjusted < NotBuildable`; el aviso es «Buildable con alguna razón», así que una parte con razón de aviso y de ajuste sale `Adjusted` y su aviso no se cuenta ni se muestra.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 3: «Si una parte tiene varias causas, su estado es el más grave (no construible > con aviso > ajustada > construible) y muestra todos los motivos» · **ADR**: ADR-0011 (aprobado)

## Criterios de aceptación
- [ ] CA-H037-1: el estado de una parte sigue el orden de la regla 3: con razón de aviso y de ajuste sale «con aviso» (aviso por encima de ajustada), y con una razón de no construible sigue siendo no construible; muestra todos los motivos.
- [ ] CA-H037-2: el resumen («N avisos»), «ir al siguiente problema» y el dibujo del plano cuentan y marcan esa parte como aviso (un solo predicado de aviso, el de `PlanSummary.IsWarning`).
- [ ] CA-H037-3: una parte solo ajustada sigue siendo «Ajustada» y no cuenta como aviso; una parte sin razones sigue construible.
- [ ] CA-H037-4: el resultado de la evaluación es determinista y no cambia el hash de la partida (la vista previa no se guarda).

## Archivos
Por contar contra `main`. Candidatos: src/Simulation/Preview/PlanEvaluation.cs (clase «con aviso» explícita en vez de «Buildable con razón»), src/Simulation/Roads/RoadPlanEvaluator.cs, src/Presentation/Tools/PlanSummary.cs, src/Presentation/Tools/PlanMarkModel.cs, src/Presentation/Tools/PlanConfirmation.cs; más lo que consuma el enum. `[PREGUNTA: aplicada la recomendada: añadir una clase explícita «con aviso» al enum en lugar de interpretar Buildable+razón; si el recuento pasa de 5, partir en evaluador y consumidores]`.

## Dependencias
- Depende de: 018b-1a (Implementada, integrada: deja un único predicado de aviso). Desbloquea la comprobación en pantalla de la 018b-1b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (el evaluador no entra en el hash; confirmar con el punto del día 1 12:00)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
