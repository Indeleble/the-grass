# Historia 005: Fase, progreso y fallo de la creación

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: Bloqueada — TR-partida-002 sin ADR
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/estado-de-la-partida-005-fallo-y-progreso-de-la-creacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), regla 4, caso 4
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-06 (parte de rechazo), CA-08
**Requisitos**: TR-partida-002, TR-partida-001
**ADR**: ADR-0010 (D11, aprobado); el orquestador, sin ADR
**Resumen del ADR**: mientras se crea no hay pasos: fase, progreso y error viajan por el canal del estado.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entre hilos solo intercambios seguros.
- Prohibido: dejar una partida a medias.
- Límite: —

## Criterios de aceptación
- [ ] CA-08: GIVEN un fallo forzado en la generación THEN el estado vuelve a Sin partida con el error visible y no queda nada a medias.
- [ ] CA-06 (mecanismo): datos inválidos: la creación no empieza y el error nombra el parámetro.
- [ ] CA-EST005-3: cada fase se publica con progreso monótono en [0, 1].
- [ ] Determinismo: sin impacto.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- El mundo se construye aparte y solo se adopta si termina bien.

## Fuera de alcance
- Barra de progreso: Presentación.

## Archivos
- src/Simulation/GameStatus/CreationOrchestrator.cs
- src/Simulation/GameStatus/CreationResult.cs
- tests/Simulation.Tests/Partida/CreationFailureTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/estado-de-la-partida/historia-004-orquestador-de-la-creacion.md; production/stories/estado-de-la-partida/historia-003-publicacion-del-estado.md
- Desbloquea: pantalla de creación

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
