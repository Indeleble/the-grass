# Historia 005: Operación «entre pasos» en los dos ejecutores; guardado y publicación por ella

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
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
- [ ] CA-MON005-1: `InlineSimulationRunner.RunBetweenSteps` ejecuta la acción en el acto y devuelve su resultado.
- [ ] CA-MON005-2: con `ThreadedSimulationRunner`, una acción pedida desde otro hilo mientras corre un paso se ejecuta en el hilo de la simulación **después** de ese paso y **antes** del siguiente; con el ejecutor en pausa, se atiende igual y la llamada vuelve con el resultado.
- [ ] CA-MON005-3: una excepción dentro de la acción llega al hilo que la pidió y el ejecutor sigue funcionando.
- [ ] CA-MON005-4: GIVEN 1.000 peticiones de guardado desde otro hilo intercaladas con pasos THEN ninguna copia cae a mitad de paso (el contador de pasos de cada copia coincide con un paso terminado) y el hash de cada copia es el del mundo en ese paso.
- [ ] CA-MON005-5: `AtBoundary` queda documentado como solo del hilo de la simulación y `SaveCoordinator.RequestSave` sigue usándolo (un guardado pedido durante un paso espera a su fin, CA-GUA004-2); los demás hilos guardan por `RunBetweenSteps` [decisión del usuario, D11, 2026-12-12].
- [ ] CA-MON005-6: en el guardado en segundo plano, solo la copia corre dentro de la acción; serializar y escribir, fuera (se comprueba con un doble de escritura que registra el hilo).
- [ ] CA-MON005-7: `Dispose` con acciones pendientes no se cuelga: las pendientes reciben `ObjectDisposedException`.

## Notas de implementación
- `HashState` puede pasar a la operación nueva o quedarse; no cambia el resultado (D9).
- La nota posterior en ADR-0002 D7 la escribe la principal en admin.

## Fuera de alcance
- Continuidad de hash entre ejecutores con la raíz (criterio 5 de ADR-0029: historia 011). Llamar a `StandAt` al crear o cargar (011).

## Archivos
- src/Simulation/Loop/ISimulationRunner.cs
- src/Simulation/Loop/InlineSimulationRunner.cs
- src/Simulation/Loop/ThreadedSimulationRunner.cs
- src/Simulation/Loop/SimulationWorld.cs
- src/Simulation/Saving/SaveCoordinator.cs
- tests/Simulation.Tests/Loop/ThreadedRunnerTests.cs
- tests/Simulation.Tests/Loop/InlineRunnerHashTests.cs
- tests/Simulation.Tests/Guardado/ContinuityTests.cs (o un archivo nuevo de guardado entre hilos en `Guardado/`)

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna.
- Desbloquea: 011, 013, 015.
- En paralelo con: 001, 002, 003, 006, 009, 016.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Bloqueos (2026-12-12, sesión r19-montaje)
No se ha empezado: no hay código ni tests de esta historia.
1. **Archivos fuera de las rutas reclamadas.** ADR-0029 D9 añade `RunBetweenSteps` a `ISimulationRunner`, y hay dos implementaciones de prueba que dejarían de compilar: `tests/Presentation.Tests/Time/ClockFakes.cs` (`FakeRunner`) y `tests/Presentation.Tests/Time/DeterminismFakeWorld.cs` (`ThrottledRunner`). **Desbloquea:** dar esas dos rutas a la sesión que haga la historia.
2. **`[PREGUNTA]` CA-MON005-5 frente a CA-GUA004-2.** `ContinuityTests.RequestInTheMiddleOfAStep_IsServedAtTheEndOfTheStep` pide el guardado desde dentro de un paso y exige que se sirva al terminarlo; hoy lo garantiza `AtBoundary`. Si `SaveCoordinator` deja de llamarlo, esa petición se serviría a mitad de paso. Opciones: (a) *recomendada*: `AtBoundary` se queda, solo para el hilo de la simulación, y `SaveCoordinator` sigue usándolo; los demás hilos entran por `RunBetweenSteps` (cambia el texto de CA-MON005-5, que ADR-0029 D9 permite); (b) `RequestSave` a mitad de paso pasa a ser un error y se cambia CA-GUA004-2.

