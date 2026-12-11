# Historia 003: El dueño publica el estado de la partida

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r2-publicacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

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
- [x] CA-EST003-1: GIVEN cada transición de la máquina THEN el canal ofrece el estado nuevo antes de volver del cambio. — `Every_transition_is_in_the_channel_when_the_change_returns`, `A_rejected_change_publishes_nothing`
- [x] CA-EST003-2: tras cargar una partida (importar) el canal refleja el estado importado. — `A_loaded_game_is_in_the_channel`, `A_failed_load_publishes_nothing`
- [x] CA-EST003-3: el hash es el mismo con y sin lectores del canal. — `The_state_written_for_the_hash_is_the_same_with_and_without_readers`
- [x] Determinismo: sin impacto.
- [x] Rendimiento: sin trabajo por paso.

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
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter FullyQualifiedName~GameStatePublishingTests` → `Con error: 5, Superado: 4, Total: 9`. `Every_transition_is_in_the_channel_when_the_change_returns`, `The_state_written_for_the_hash_is_the_same_with_and_without_readers` y `A_loaded_game_is_in_the_channel` (Creating, InProgress, Finished): «Assert.Equal() Failure: Expected: Creating/InProgress/Finished, Actual: NoGame». Los 4 que pasaban comprueban que algo no publica.
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln` → Presentation 641/641 y Simulation 5705/5706. El único fallo, `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (presupuesto de tiempo real, ajeno), ya pasó aislado en esta sesión. Soak aplazado (no existe SimCli).

## Desviaciones y decisiones
- [PREGUNTA: aplicada la recomendada] El estado importado se publica en `RebuildDerived`, no en `ImportState`: así una carga que falla en otro sistema no llega a la vista.
- [PREGUNTA: aplicada la recomendada] El publicador es opcional en el constructor de `GameStateMachine`.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: GameStateMachine, GameStatePublisher, GameStatePublishingTests
Autorrevisión de la misma sesión (sin contexto limpio). ADR-0010 D11 COMPLIANT; arquitectura CLEAN; TDD OK.
1. Las transiciones publican el estado sin fase, progreso ni error, y `RebuildDerived` debe llamarse en toda carga. — Consecuencia: si el orquestador publica el error de una creación fallida antes de la transición a Sin partida, se pierde. — Propuesta: deuda (disparador: estado-de-la-partida 005; publicar el error después del cambio).

## Dependencias
- Depende de: production/stories/estado-de-la-partida/historia-001-maquina-de-estados.md; production/stories/publicacion-a-la-vista/historia-006-canal-del-estado-de-la-partida.md
- Desbloquea: historia 005; pantallas (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 5 de 5 · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `GameStatePublishingTests`; test `983b99c9` antes que feat `3bb09a2e`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-401

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
