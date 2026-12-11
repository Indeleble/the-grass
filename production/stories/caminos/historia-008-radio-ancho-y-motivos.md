# Historia 008: Radio, ancho y motivos del plano

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/caminos-008-radio-y-ancho
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 2, 5 y 13
**Pruebas**: `pruebas.md` (en borrador), CA-06, CA-07, CA-08, CA-10, CA-19
**Requisitos**: TR-trazado-012
**ADR**: ADR-0016 — Geometría compartida (aprobado), D3
**Resumen del ADR**: la orden lleva los trazos ya ajustados; el radio mínimo lo aplica el ajuste.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar los trazos canónicos, no las muestras.
- Prohibido: reajustar en el manejador.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-08 y CA-10: un trazo con radio menor que `radio_curva_min_m` es no construible en el evaluador; el que sale del ajuste de la geometría lo cumple.
- [ ] CA-19: un ancho fuera de rango se queda en el límite y se marca ajustado.
- [ ] Un plano con algún motivo bloqueante no es confirmable; los ajustes no bloquean.

## Notas de implementación
- La herramienta ajusta con `StrokeFitting` y `ArcRadius`; el evaluador solo comprueba.

## Fuera de alcance
- La interfaz de la herramienta.

## Archivos
- src/Simulation/Roads/RoadPlanLimits.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- tests/Simulation.Tests/Roads/RoadPlanLimitsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-004-evaluador-nodos-cruces-y-solapes.md; production/stories/geometria-compartida/historia-006-ajuste-del-trazo-libre-de-caminos.md
- Desbloquea: historia 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
