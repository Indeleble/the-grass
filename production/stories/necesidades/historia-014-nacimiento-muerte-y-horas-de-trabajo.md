# Historia 014: Nacimiento, muerte y horas de trabajo

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/necesidades-014-nacimiento-muerte-y-horas-de-trabajo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), casos 7, 8 y 16, reglas 11 y 28
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-41, CA-42, CA-43 y CA-46
**Requisitos**: TR-nec-001
**ADR**: ADR-0003 — Comandos (estado: aprobado); ADR-0006 — Tablas propias de entidades (estado: aprobado)
**Resumen del ADR**: cada sistema es dueño de su tabla; un nacimiento o una muerte se aplica en la fase 1 y los sistemas lo ven como un evento.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un recién nacido empieza con los cuatro niveles en 100 (`initial_level`); al morir, sus niveles se congelan, su plaza se libera y sus reservas se cancelan sin cambiar las existencias.
- Prohibido: escribir en la tabla de otro sistema.
- Límite: O(eventos) por paso.

## Criterios de aceptación
- [ ] CA-41: GIVEN un recién nacido WHEN nace THEN tiene los cuatro niveles en 100 y su plaza es la de sus padres si ciclo de vida publica la familia.
- [ ] CA-42: GIVEN un colono con reservas pendientes que muere WHEN se aplica la muerte THEN sus niveles se congelan, su plaza se libera y sus reservas se cancelan sin cambiar las existencias.
- [ ] CA-43: GIVEN un colono que interrumpe su trabajo 0,4 h para beber WHEN trabajo cuenta sus horas THEN esas 0,4 h no cuentan como trabajadas y su puesto no cambia.
- [ ] CA-46: GIVEN un colono que empieza a las 08:00 en el primer día parcial THEN sigue `trabajo_manana` desde las 08:00 con todos los niveles en 100.
- [ ] Determinismo: el efecto es el mismo con cualquier orden de eventos del paso.
- [ ] Rendimiento: sin impacto esperado.

## Notas de implementación
- Se suscribe al evento de nacimiento de ciclo de vida (`IBirthSubscribers.ChildBorn`, ciclo-de-vida 017) y al de muerte.
Todo valor nuevo va a `data/` (`needs.jsonc` → `initial_level`).

## Fuera de alcance
- Historia 011: la asignación general de plazas. El panel de familia (interfaz).

## Archivos
- src/Simulation/Settlers/Needs/NeedsLifecycleEvents.cs
- tests/Simulation.Tests/Settlers/Needs/NeedsLifecycleEventsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más `/soak-test` si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 005, 008, 011; ciclo-de-vida 017 (hecha)
- Desbloquea: 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
