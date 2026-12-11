# Historia 022: Calendario de subpasos de humedad

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/hidrologia-022-calendario-de-humedad
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0
**Pruebas**: `pruebas.md` (en borrador), CA-41
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 — Humedad y acuífero (aprobado), D2
**Resumen del ADR**: N = ⌈4 × `factor_calendario`⌉ subpasos repartidos en los 1.440 pasos, como mucho uno por paso; el último corre en p − R_h.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: función pura del número de paso y los parámetros.
- Prohibido: reloj, velocidad o llegada de lecturas.
- Límite: un subpaso por paso como mucho.

## Criterios de aceptación
- [ ] CA-41: 25 subpasos con factor 6,0875, uniformes; el último en p − R_h.
- [ ] Cada subpaso lleva el Δt transcurrido desde el anterior; el primer día parcial suma exactamente (24 − `hora_inicio_h`) / 24 del día.
- [ ] Un parámetro que no permita un subpaso por paso (N > 1.440 − R_h) lanza al construir.

## Notas de implementación
- El planificador solo dice cuándo y con qué Δt; quien ejecuta es la gemela (018–021) en su integración posterior con `IWaterSolver`.
- La integración dentro de la petición del agua de la subfase 2b se hace aquí solo si los contratos lo permiten sin tocar más de 6 archivos; si no, se para y se consulta.

## Fuera de alcance
- La foto de H (publicación).

## Archivos
- src/Simulation/Water/SoilSubstepPlanner.cs
- src/Simulation/Water/WaterStepInput.cs
- tests/Simulation.Tests/Water/SoilSubstepPlannerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-002-estado-y-contratos.md; historia-011-datos-de-hidrologia.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
