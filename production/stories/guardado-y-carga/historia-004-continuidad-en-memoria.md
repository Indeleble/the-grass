# Historia 004: Guardar en la frontera de paso y continuidad en memoria

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: sesion/r2-guardado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), reglas 9 y 20; `partida/tiempo` (aprobada), regla 8 y caso 10
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-09, CA-10; `partida/tiempo/pruebas.md`, CA-15d, CA-36
**Requisitos**: TR-guardado-002, TR-tiempo-014
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D2, D9 (congelado); ADR-0002 (D7, D11); ADR-0003 (D11)
**Resumen del ADR**: se guarda solo en frontera de paso, con la cola pendiente entera; en modo congelado se exporta el estado vivo, sección por sistema en orden de `SystemId`.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: guardar solo en frontera de paso; orden de implementación: exportar, importar e ida y vuelta primero.
- Prohibido: guardar publicaciones, índices, estado de azar o fecha real.
- Límite: —

## Criterios de aceptación
- [x] CA-09: GIVEN una orden dada en pausa WHEN se exporta, se importa en un mundo nuevo y se reanuda THEN se aplica en el primer paso y el hash coincide con el de la ejecución sin guardar. — `OrderGivenInPause_IsAppliedOnTheFirstStepAfterLoading`
- [x] CA-10: GIVEN la misma semilla y órdenes WHEN una ejecución guarda varias veces y otra no THEN el hash final es idéntico. — `SavingSeveralTimes_GivesTheHashOfNotSaving`
- [x] CA-GUA004-1: N pasos seguidos dan el mismo hash que N/2 + guardar + cargar + N/2, con cola pendiente y dos órdenes en pausa. — `SaveAndLoadHalfWay_GivesTheHashOfTheContinuousRun`
- [x] CA-GUA004-2: GIVEN una petición de guardado a mitad de un paso THEN se atiende entre el final de la fase 7 y el inicio del paso siguiente, con el contador de paso k. — `RequestInTheMiddleOfAStep_IsServedAtTheEndOfTheStep`
- [x] CA-GUA004-3: dos guardados del mismo estado dan los mismos bytes. — `TwoSavesOfTheSameState_GiveTheSameBytes`
- [x] Determinismo: es el objeto de la historia.
- [x] Rendimiento: la parada no se presupuesta aquí (sin sistemas reales).

## Notas de implementación
- Sin formato de archivo: las secciones se guardan en memoria, una por `ISavableState`, en orden ordinal de `SystemId`. El formato en disco es de las historias 006 a 008 (bloqueadas).
- Calendario y cola: sus dueños (épicas bucle-y-hash y comandos) implementan `ISavableState`; si sus historias no lo hacen, se para y se consulta.

## Bloqueo (2026-12-11, sesión `r1-guardado`; resuelto en `r2-guardado`)
- La cola ya cumple (`CommandQueueState`). El calendario no: `loop.clock` (privado en `SimulationWorld`) y `loop.deferred_day` (`DeferredDayState`) son solo `IHashableState`, y ninguna historia de bucle-y-hash prevé exportarlos. La nota de implementación manda parar y consultar.
- El contador de paso se puede restaurar con `SimulationStep.StepCount`, pero el diferido pendiente se perdería al cargar (TD-312).
- La desbloquea: una tarea con reclamo en `src/Simulation/Loop/` que haga `ISavableState` el reloj y el diferido. [PREGUNTA: recomendado, historia propia antes de esta; alternativa, ampliar los archivos de esta historia.]

## Fuera de alcance
- Historia 005: rechazo y sustitución del mundo. Historia 015: camino completo a disco.

## Archivos
- src/Simulation/Saving/SaveCoordinator.cs
- src/Simulation/Loop/SimulationWorld.cs
- src/Simulation/Loop/DeferredDayState.cs
- src/Simulation/Loop/SimulationStep.cs
- src/Simulation/Saving/StateSectionSet.cs
- src/Simulation/Saving/SnapshotArena.cs (añadido 2026-12-10: implementación real de `ISnapshotArena`, que guardado-y-carga 002 declara en `ISaveSnapshot.cs`)
- tests/Simulation.Tests/Guardado/ContinuityTests.cs
- tests/Simulation.Tests/Guardado/FakeWorld.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~ContinuityTests`: los casos de `ContinuityTests` fallan con `System.NotImplementedException` (`RequestSave`, `Restore`, `SavableStates`, `ImportState`).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: 641 (Presentation) y 5702 de 5703 (Simulation); el único rojo es `Run_WholeBattery_FitsTheTimeBudget` (presupuesto de tiempo del azar, máquina cargada por sesiones en paralelo), que pasa aislado. Build sin warnings y `dotnet format --verify-no-changes` en verde. Soak aplazado (no existe SimCli).

## Desviaciones
- [PREGUNTA: aplicada la recomendada] El reloj (`loop.clock`) y el diferido (`loop.deferred_day`) se hacen `ISavableState` en esta historia (permiso de la sesión): seis archivos, con `SimulationStep.Resume` para restaurar el contador. `SaveMode` va dentro de `SaveCoordinator.cs`.
- [PREGUNTA: aplicada la recomendada] La versión de `DetMath` guardada se lee y se descarta: el estado se carga igual (ADR-0012 D10).
- [PREGUNTA: aplicada la recomendada] `SimulationWorld` ofrece la frontera (`AtBoundary`); el coordinador se llama desde el hilo de la simulación. Los ejecutores no cambian.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SaveCoordinator, StateSectionSet, SnapshotArena, SimulationWorld, DeferredDayState, SimulationStep
1. `SaveCoordinator.RequestSave` no es seguro desde otro hilo con `ThreadedSimulationRunner` (`SimulationWorld.AtBoundary` sin sincronizar) — Consecuencia: al conectar el guardado en Game, carrera entre el hilo principal y el de simulación — Propuesta: deuda (disparador: historia 015 o la primera que guarde desde Game).
2. `StateSectionSet.Restore` no comprueba que cada `ImportState` consuma la sección entera — Consecuencia: una sección con bytes de más se carga; solo la detectaría el hash — Propuesta: deuda (disparador: historia 010, corrupción en archivo).

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md; production/stories/guardado-y-carga/historia-003-ids-de-contenido-y-ausentes.md; épicas bucle-y-hash (ejecutor, calendario) y comandos (cola y códecs)
- Desbloquea: historias 005 y 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 5 de 5, más determinismo y rendimiento · **Desviaciones**: soak aplazado (no existe SimCli); el único rojo del verde final (`Run_WholeBattery_FitsTheTimeBudget`, TD-396) no salió en la pasada tras integrar · **Evidencias**: `ContinuityTests`; test `56d4d169` antes que feat `c4119320`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-402, TD-403

## Decisiones fuera del diseño
- Las de «Desviaciones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
