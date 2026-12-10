# Historia 011: Hash del mundo y ejecutor en línea

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/cadena-hash
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 10 y 12
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20 (puntos del hash), CA-15 (hash a k + 1.000)
**Requisitos**: TR-determinismo-006, TR-tiempo-001
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D7, D11
**Resumen del ADR**: entra todo lo que influye en el futuro (estado, contador, cola, secuencias, restos, diferido pendiente, `DetMath.Version`); el hash se toma tras la fase 6 de los pasos que terminan a las 12:00 y las 24:00; SimCli y tests usan el ejecutor en línea.
**Versión del ADR**: 2026-12-01 (nota 2026-12-02: alcance del hash)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entra todo lo que influye en el futuro; ejecutor en línea y en hilo dan el mismo hash.
- Prohibido: presentación en el hash; dejar fuera estado futuro.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-B011-1: GIVEN un mundo de sistemas falsos WHEN se avanzan dos días en línea THEN hay un hash tras la fase 6 de cada paso que termina a las 12:00 y a las 24:00, y a petición en cualquier paso. — `Authorize_TwoDays_HashesTheStepsThatEndAtNoonAndAtMidnight`, `Authorize_UpToNoon_HashesTheStateThatPhaseSixLeft`, `HashState_BetweenAnyTwoSteps_FollowsTheState`
- [x] CA-B011-2: el hash del mundo incluye el contador de pasos, la cola y secuencias, el diferido pendiente y `DetMath.Version`; cambiar cualquiera lo cambia. — `ComputeHash_OfAWorld_NamesEveryPartOfItsState`, `…_ClockPart_…`, `…_WithAnotherStepCounter_…`, `…_WithACommandPending_…`, `…_AfterACommandOfAnEmitterHasApplied_…`, `…_WithADeferredDayPending_…`
- [x] CA-B011-3 (CA-15): dos ejecuciones con las mismas órdenes registradas dan hashes idénticos hasta k + 1.000. — `Authorize_ReplayingTheOrderLog_GivesTheSameHashesUpToAThousandStepsLater`
- [x] Rendimiento: coste del hash anotado; no corre fuera de los puntos fijados. — `Authorize_TwoDays_WritesTheStateOnlyOnTheHashPoints`; coste en «Verde final»

## Notas de implementación
- `ISimulationRunner` según las firmas de ADR-0002; el ejecutor en línea ejecuta los pasos autorizados al llamar.
- Los restos de acumulador, créditos y entradas del agua entran con sus sistemas.

## Fuera de alcance
- Historia 012: SimCli. Historia 013: hilo propio.

## Archivos
- src/Simulation/Loop/ISimulationRunner.cs
- src/Simulation/Loop/InlineSimulationRunner.cs
- src/Simulation/Loop/SimulationWorld.cs
- src/Simulation/Loop/SimulationStep.cs (expone al mundo la cola, el diferido y la fecha de un paso)
- tests/Simulation.Tests/Loop/InlineRunnerHashTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde; /soak-test cuando exista SimCli.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter InlineRunnerHashTests` con los esqueletos: `Con error: 12, Superado: 0, Total: 12`. Todos por `System.NotImplementedException` (en `InlineSimulationRunner.Authorize` o `SimulationWorld.ComputeHash`).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: Simulation 4747 y Presentation 605 en verde, 0 fallan (las pruebas de rendimiento marcadas como omitidas siguen omitidas); build sin warnings; `dotnet format --verify-no-changes` limpio.
**Coste del hash** (medición temporal en Release, no versionada, en el equipo de desarrollo): 0,30 ms por MiB de estado escrito con `Write(long)` (media de 100 hashes). El coste real depende de los bytes de cada sistema, aún sin mundo completo que medir.

## Desviaciones
- Soak aplazado: no existe SimCli (historia 012).
- Versión del manifiesto: la historia citaba 2026-12-03c; se aplica la vigente, 2026-12-08b.
- Rama `sesion/cadena-hash` (cadena 010 → 011) en lugar de la propia de la historia.
- `StepResult` lleva además `StateHash? Hash` respecto a las firmas provisionales de ADR-0002.

## Decisiones propias
- Decidido (2026-12-10): el hash de un punto fijo va en `StepResult.Hash` (total y por sistema), para que SimCli no lo recalcule.
- Decidido (2026-12-10): `StepResult.HasNewCriticalAlert` es siempre `false` y el ejecutor no se detiene por avisos hasta que exista el sistema de avisos.
- Decidido (2026-12-10): id nuevo en el hash, `loop.clock` (contador de pasos y `DetMath.Version`); la cola entra como `commands` y el diferido como `loop.deferred_day`.
- `SimulationWorld` añade por sí mismo contador, cola y diferido; quien lo compone solo pasa los sistemas y mods.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md; historia-009-pasos-diarios-y-diferidos.md; historia-010-particiones-fijas.md; production/stories/comandos/historia-013-codecs-y-hash-de-la-cola.md; production/stories/numeros-exactos/historia-007-detmath-exp-log.md
- Desbloquea: historias 012, 013 y 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado, ver Desviaciones)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (no aplica)
- [ ] /revisar-codigo aprobado. (solo autorrevisión, ver Notas de cierre)

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `ISimulationRunner.cs`, `InlineSimulationRunner.cs`, `SimulationWorld.cs`, `SimulationStep.cs`, `InlineRunnerHashTests.cs` (autorrevisión de la sesión que implementó, sin contexto limpio)
1. La parada tras un paso con aviso crítico nuevo (ADR-0002 D8) no está: `HasNewCriticalAlert` es siempre `false` — Consecuencia: el juego no podría pausar solo — Propuesta: deuda (disparador: historia de `alerts.resolve`).
2. `SimulationWorld` se fía de que quien lo compone pase todos los sistemas y mods; uno olvidado queda fuera del hash sin error — Consecuencia: una divergencia suya no se vería en el soak — Propuesta: deuda (disparador: historia 012, que compone el primer mundo real).
3. La semilla y `world_step_s` influyen en el futuro y no están en la lista de ADR-0002 D11 ni en el hash — Consecuencia: dos partidas que solo difieran en eso coinciden en el hash hasta que algún estado cambie — Propuesta: deuda (disparador: historia 012).

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: soak aplazado (no existe SimCli, aceptada); sin `/revisar-codigo` independiente (aceptada); rama de la cadena `sesion/cadena-hash`; `SimulationStep.cs` tocado sin estar previsto al planificar; manifiesto 2026-12-08b en lugar del citado; `StepResult` con `Hash`; TD-330 a TD-332 · **Evidencias**: `InlineRunnerHashTests`; build sin warnings, 4838 tests de Simulation y 605 de Presentation en verde y format limpio con `main` traído
**Revisión**: autorrevisión sin contexto limpio, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- El hash de un punto fijo va en `StepResult.Hash` (`SimulationWorld.cs`) · se queda, 2026-12-10
- `HasNewCriticalAlert` es siempre `false` hasta que existan los avisos (`SimulationWorld.cs`) · se queda, 2026-12-10
- El contador de pasos y `DetMath.Version` entran en el hash con el id `loop.clock` (`SimulationWorld.cs`) · se queda, 2026-12-10
