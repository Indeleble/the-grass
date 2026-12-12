# Historia 021: Evaluador del plano de terraformación

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-021-vista-previa-del-plano
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 11 y 14, F2 y F3
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-17b, CA-64
**Requisitos**: TR-terra-011
**ADR**: ADR-0016 (estado: aprobado), D8 y D9
**Resumen del ADR**: `IPlanEvaluator` puro, incremental por tramo y fuera del hilo principal.
**Versión del ADR**: ADR-0016 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo lee por interfaces; incremental igual a reconstruido.
- Prohibido: cambiar estado o consumir azar (TD-204).
- Límite: el presupuesto de ADR-0016.

## Criterios de aceptación
- [ ] La evaluación da huella, volúmenes, trabajo y motivos, con los mismos valores que al confirmar.
- [ ] CA-17b, CA-64: construible y sin avisos de lo que hará el agua.
- [ ] El balance previsto no cuenta los acopios con agua.
- [ ] Tras cambiar el plano, la evaluación incremental tiene el mismo hash que la completa.

## Fuera de alcance
- Herramienta y dibujo del fantasma.
- Las plantas del plano: sin vegetación no se pueden comprobar; entran con la 024 (bloqueada).

## Archivos
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs
- src/Simulation/World/Terraforming/TerraformingPlan.cs
- tests/Simulation.Tests/World/Terraforming/PlanEvaluatorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-007-confirmar-y-validez.md (el hilo de la vista previa de `Presentation` aún no tiene historia)
- Desbloquea: la herramienta de terreno

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
