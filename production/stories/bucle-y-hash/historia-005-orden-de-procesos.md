# Historia 005: Descriptores de proceso y orden topológico

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/bucle-y-hash-005-orden-de-procesos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12 y «Pendiente de arquitectura» (órdenes y repetición)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23g (a)
**Requisitos**: TR-tiempo-008, TR-tiempo-013
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D4
**Resumen del ADR**: cada proceso declara ID `<sistema>.<proceso>`, fase, cadencia, antes/después y ancla; orden topológico por fase con desempate ordinal; ciclo, ID inexistente o ancla doble fallan al arrancar.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ProcessDescriptor` con ID estable; orden topológico con desempate ordinal.
- Prohibido: fijar el orden por registro o carga.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-B005-1 (CA-23g a): GIVEN tres procesos «agua», «río» y «rescate de caminos» (ancla `último`) registrados en orden inverso THEN el orden es agua, río, rescate.
- [ ] CA-B005-2: GIVEN procesos sin dependencias, también «Z» y «a», THEN el desempate es ordinal y la lista es la misma con cualquier orden de registro; la lista de un conjunto de descriptores falsos con las aristas de D4 coincide con una lista dorada.
- [ ] CA-B005-3: GIVEN un ciclo, un «después de» a un ID inexistente, dos anclas iguales en una fase o un ID repetido THEN error de arranque (`InvalidOperationException`) que nombra los procesos.
- [ ] Tipo de valor: ID vacío o sin la forma `<sistema>.<proceso>` → `ArgumentException`; una arista entre fases distintas es un error; `default` de `StepPhase` (0) no es una fase válida y se rechaza. `[PREGUNTA: aplicada la recomendada: aristas entre fases = error]`

## Notas de implementación
- Los descriptores se declaran en código. La lista dorada del MVP la fijan las épicas de cada sistema al registrar sus procesos reales.

## Fuera de alcance
- Historia 006: ejecutar las fases.

## Archivos
- src/Simulation/Loop/ProcessDescriptor.cs
- src/Simulation/Loop/ProcessSchedule.cs
- tests/Simulation.Tests/Loop/ProcessScheduleTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Condición previa (permiso del usuario, no concedido): crear las carpetas nuevas `src/Simulation/Loop/` y `tests/Simulation.Tests/Loop/`.
- Desbloquea: historia 006 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
