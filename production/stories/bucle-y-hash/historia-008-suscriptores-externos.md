# Historia 008: Suscriptores externos de la fase 4

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/bucle-y-hash-008-suscriptores-externos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12 (fase 4)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23b, CA-23e
**Requisitos**: TR-tiempo-012, TR-tiempo-013
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D2, D4; ADR-0003 D10
**Resumen del ADR**: los suscriptores externos solo leen y emiten, ordenados por identificador ordinal, nunca por carga, y entregados anuncio por anuncio.
**Versión del ADR**: ADR-0002 2026-12-01; ADR-0003 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: fase 4 solo lee y emite; orden por ID.
- Prohibido: orden de carga.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-23e (a, f): suscriptores «b» y «a», y «Z» y «a», corren en orden ordinal de identificador.
- [ ] CA-23e (b, e1, e2): corren después de los pasos diarios, anuncio por anuncio, y sus comandos se aplican en ese orden en k + 1.
- [ ] CA-23e (g) y CA-23b: un suscriptor que no es mod emite con origen sistema; ninguno se aplica en k.
- [ ] CA-23e (c1, c2): un suscriptor falso que lanza una excepción queda registrado con su emisor, sus comandos se descartan y el estado no cambia.

## Notas de implementación
- Con suscriptores falsos; los de mod llegan por `ModApi` (ADR-0021, bloqueado, historia 023).
- Usa el ámbito de retención de comandos (comandos 011).

## Fuera de alcance
- Historia 023: mods reales.

## Archivos
- src/Simulation/Loop/IStepSubscriber.cs
- src/Simulation/Loop/SubscriberPhase.cs
- tests/Simulation.Tests/Loop/SubscriberPhaseTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde; /soak-test cuando exista SimCli.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-007-anuncios-y-fase-del-reloj.md; production/stories/comandos/historia-011-retencion-por-llamada-de-mod.md
- Desbloquea: historia 023 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
