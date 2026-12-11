# Historia 007: Alzado «rasante fija» y ajustes de altura

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-007-rasante-fija
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 1 (prioridad de alturas), 4, F2 y F3
**Pruebas**: `pruebas.md` (en borrador), CA-03, CA-04, CA-14, CA-15, CA-16, CA-16b, CA-17
**Requisitos**: TR-cam-008
**ADR**: ADR-0016 (aprobado); ADR-0004 (aprobado)
**Resumen del ADR**: números exactos; un solo redondeo (`GeoRound`).
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: redondeo único.
- Prohibido: cambiar tramos ya construidos al ajustar.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-14 y CA-15: rampa uniforme, también en curva (4 m en 50 m = 4,57°).
- [ ] CA-16 y CA-17: ajuste al límite (7,03 m con 8°); manda min(tipo, jugador).
- [ ] CA-03, CA-04 y CA-16b: la altura de una unión manda y, si excede, no es construible.
- [ ] El plano muestra la altura original y la ajustada.

## Notas de implementación
- Los muros automáticos (CA-49b) necesitan terraformación: quedan fuera y se anotan.

## Fuera de alcance
- Cortes, rellenos y taludes (terraformación).

## Archivos
- src/Simulation/Roads/FixedGradeProfile.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- tests/Simulation.Tests/Roads/FixedGradeProfileTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-004-evaluador-nodos-cruces-y-solapes.md; historia-006-alzado-seguir-el-terreno.md
- Desbloquea: historias 010 y 017 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
