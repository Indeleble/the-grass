# Historia 003: El dueño publica el estado de la partida

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/estado-de-la-partida-003-publicacion-del-estado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), «Estados y transiciones»; `pantallas.md`, «Pendiente de arquitectura»
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-35 (estado observado); criterios de ADR-0010 (D11)
**Requisitos**: TR-partida-001
**ADR**: ADR-0010 — Publicación a la vista (D11, aprobado)
**Resumen del ADR**: el dueño sustituye por referencia un `GameStatePublication` inmutable en cada cambio, también sin pasos.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada dueño publica solo lo suyo.
- Prohibido: publicar cambia estado.
- Límite: —

## Criterios de aceptación
- [ ] CA-EST003-1: GIVEN cada transición de la máquina THEN el canal ofrece el estado nuevo antes de volver del cambio.
- [ ] CA-EST003-2: tras cargar una partida (importar) el canal refleja el estado importado.
- [ ] CA-EST003-3: el hash es el mismo con y sin lectores del canal.
- [ ] Determinismo: sin impacto.
- [ ] Rendimiento: sin trabajo por paso.

## Notas de implementación
- El canal es de publicacion-a-la-vista 006. Fase y progreso de la creación los escribe el orquestador (historia 005).

## Fuera de alcance
- Pantallas.

## Archivos
- src/Simulation/GameStatus/GameStateMachine.cs
- src/Simulation/GameStatus/GameStatePublisher.cs
- tests/Simulation.Tests/Partida/GameStatePublishingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/estado-de-la-partida/historia-001-maquina-de-estados.md; production/stories/publicacion-a-la-vista/historia-006-canal-del-estado-de-la-partida.md
- Desbloquea: historia 005; pantallas (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
