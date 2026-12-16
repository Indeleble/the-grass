# Historia 005: Operación «entre pasos» en los dos ejecutores; guardado y publicación por ella

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r26-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029: regenerar antes de empezar)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada), pausa y ejecución
**Requisitos**: TR-tiempo-006, TR-guardado-002
**ADR**: ADR-0029 (aprobado), D9 y D10 historia 5; ADR-0002 (aprobado), D7; ADR-0012 (aprobado), D2 y D9
**Resumen del ADR**: `ISimulationRunner` gana `RunBetweenSteps<T>(Func<T>)`: en línea, en el acto; con hilo, se encola bajo su cerrojo y el hilo de simulación la atiende antes del paso siguiente, también en pausa. Guardar, `PublishBetweenSteps` y `StandAt` pasan por ahí cuando los pide otro hilo; `AtBoundary` deja de ser la vía entre hilos. En el guardado en segundo plano solo la copia en la frontera corre en el hilo de la simulación.
**Versión del ADR**: ADR-0029 2026-12-12 · ADR-0002 (D7) · ADR-0012 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: A2; TD-402, TD-359 (la parte de hilos)
**Comprobado en el código (2026-12-12)**: `ISimulationRunner` (`Authorize`, `RevokeNotStarted`, `TryTakeResult`, `HashState`); `ThreadedSimulationRunner.HashState` (`:99-121`) ejecuta con el hilo detenido; `SaveCoordinator.RequestSave` llama a `SimulationWorld.AtBoundary` (`SaveCoordinator.cs:36`), que usa `_isStepping` y una `Queue` sin sincronizar (`SimulationWorld.cs:62-71`).

## Criterios de aceptación
- [x] CA-MON005-1: `InlineSimulationRunner.RunBetweenSteps` ejecuta la acción en el acto y devuelve su resultado. — `RunBetweenStepsTests.Inline_…`
- [x] CA-MON005-2: con `ThreadedSimulationRunner`, una acción pedida desde otro hilo mientras corre un paso se ejecuta en el hilo de la simulación **después** de ese paso y **antes** del siguiente; con el ejecutor en pausa, se atiende igual y la llamada vuelve con el resultado. — `Threaded_AskedDuringAStep_… y Threaded_Paused_…`
- [x] CA-MON005-3: una excepción dentro de la acción llega al hilo que la pidió y el ejecutor sigue funcionando. — `Threaded_AnActionThatThrows_…`
- [x] CA-MON005-4: GIVEN 1.000 peticiones de guardado desde otro hilo intercaladas con pasos THEN ninguna copia cae a mitad de paso (el contador de pasos de cada copia coincide con un paso terminado) y el hash de cada copia es el del mundo en ese paso. — `ThreadedSaveTests.SavesAskedBetweenSteps_… (ambos modos)`
- [x] CA-MON005-5: `AtBoundary` queda documentado como solo del hilo de la simulación y `SaveCoordinator.RequestSave` sigue usándolo (un guardado pedido durante un paso espera a su fin, CA-GUA004-2); los demás hilos guardan por `RunBetweenSteps` [decisión del usuario, D11, 2026-12-12]. — `ContinuityTests.RequestInTheMiddleOfAStep_… y ThreadedSaveTests`
- [x] CA-MON005-6: en el guardado en segundo plano, solo la copia corre dentro de la acción; serializar y escribir, fuera (se comprueba con un doble de escritura que registra el hilo). — `ThreadedSaveTests.BackgroundSave_…`
- [x] CA-MON005-7: `Dispose` con acciones pendientes no se cuelga: las pendientes reciben `ObjectDisposedException`. — `Dispose_WithAPendingAction_…`

## Notas de implementación
- `HashState` puede pasar a la operación nueva o quedarse; no cambia el resultado (D9).
- La nota posterior en ADR-0002 D7 la escribe la principal en admin.

## Fuera de alcance
- Continuidad de hash entre ejecutores con la raíz (criterio 5 de ADR-0029: historia 011). Llamar a `StandAt` al crear o cargar (011).

## Archivos
- src/Simulation/Loop/ISimulationRunner.cs
- src/Simulation/Loop/InlineSimulationRunner.cs
- src/Simulation/Loop/ThreadedSimulationRunner.cs
- src/Simulation/Loop/SimulationWorld.cs (solo el comentario de `AtBoundary`)
- src/Simulation/Saving/SaveCoordinator.cs
- src/Simulation/Saving/StateSectionSet.cs (separa la copia de la serialización, para CA-MON005-6)
- tests/Simulation.Tests/Loop/RunBetweenStepsTests.cs (nuevo)
- tests/Simulation.Tests/Guardado/ThreadedSaveTests.cs (nuevo)
- tests/Presentation.Tests/Time/ClockFakes.cs, DeterminismFakeWorld.cs (implementan el miembro nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde; los de hilos con tiempo máximo y sin esperas de reloj.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~RunBetweenStepsTests|FullyQualifiedName~ThreadedSaveTests"`, con `RunBetweenSteps` y `TakeBetweenSteps` solo como firmas.
```
ThreadedSaveTests.InlineRunner_GivesTheSaveOfTheSimulationThread: System.NotImplementedException (SaveCoordinator.TakeBetweenSteps)
RunBetweenStepsTests.Threaded_Paused_ServesTheActionAndReturnsItsResult: System.NotImplementedException (ThreadedSimulationRunner.RunBetweenSteps)
Con error: 13, Superado: 0, Total: 13
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — presentación 1.119 pasan; simulación 6.771 pasan, 2 omitidos, 0 fallan. Build sin warnings y `dotnet format --verify-no-changes` OK.
En la primera batería falló `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (37 s; presupuesto de tiempo, ajeno a la historia); pasa aislado y en la batería final.

## Dependencias
- Depende de: ninguna.
- Desbloquea: 011, 013, 015.
- En paralelo con: 001, 002, 003, 006, 009, 016.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. **Desviación:** sin soak (sin línea base hasta 017).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Bloqueos
Los dos de la sesión r19-montaje quedaron resueltos el 2026-12-12: las rutas de `tests/Presentation.Tests/Time/` se reclamaron y D11 decidió que `AtBoundary` se queda para el hilo de la simulación.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Simulation/Loop`, `src/Simulation/Saving`
1. Una acción entre pasos que pedía `HashState` se esperaba a sí misma — Consecuencia: el hilo de la simulación bloqueado — Propuesta: arreglado (test y `fix(montaje-005)`).
2. `RunBetweenSteps` pasaba de las 30 líneas — Consecuencia: mantenimiento — Propuesta: arreglado (`refactor(montaje-005)`).
3. `InlineSimulationRunner.RunBetweenSteps` llamado desde dentro de un paso actúa a mitad de paso, así que `TakeBetweenSteps` copiaría un estado a medias — Consecuencia: un llamante del hilo de la simulación que use la vía equivocada guarda mal sin aviso (hoy no hay ninguno) — Propuesta: deuda (disparador: historia 011 o 013, al cablear el guardado; lanzar si el mundo está dando un paso).
4. `ThreadedSimulationRunner` supera las 300 líneas (unas 390) — Consecuencia: mantenimiento — Propuesta: deuda (disparador: la próxima operación que se añada al ejecutor).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
