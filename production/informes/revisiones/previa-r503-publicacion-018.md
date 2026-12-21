# Previa de integración: sesion/r503-publicacion-018 (publicación 018)

> **Revisor**: r504-previa-018 (solo lectura, Opus) · **Fecha**: 2026-12-20
> **Diff**: `main...sesion/r503-publicacion-018` (fa74b7f3 test → eaddc6da feat → ef9cfca8 docs), 5 archivos de producción y 2 de test.

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Rama sesion/r503-publicacion-018`: sin hallazgos.
- Batería: sin compilar (prompt). Último registro en `main`: `production/informes/baterias/2026-12-19-bateria-b.md` (anterior a la rama); la ficha anota la rápida de la solución en verde, las lentas de Loop/Publicacion/Hosting y el hash del día 1 (`b8dd4e089ab7259d` / `85298827815ebb70`) sin cambios.

## Comprobado sin defecto
- **Determinismo y hash (ADR-0002 D7)**: la publicación entre pasos va por `ISimulationRunner.RunBetweenSteps` y corre en el hilo «simulation» (test con hilo); `PublisherRegistry.PublishBetweenSteps` no muta estado de la simulación (solo pool, `_full`, `_publishedInterest`), y todo eso lo toca solo el hilo de la simulación.
- **Ni pérdida ni duplicado**: la marca se baja justo antes de pedir; un interés declarado mientras la petición está en curso deja la marca subida y se pide al completar. Si la petición lee ya el interés nuevo, la siguiente vuelve `false` en el registro (`ReferenceEquals` con `_publishedInterest`). Con el tiempo en marcha la marca se conserva y el registro decide al pausar (test de CA-2). El valle no reconstruye la instantánea completa al arrancar: `FullSnapshotRequest._met` sigue en pie mientras el interés pida `NeedsFullSnapshot`.
- **Cierre**: no quedan tareas colgadas. `ThreadedSimulationRunner.Dispose` rechaza la cola pendiente con `ObjectDisposedException`, y `ThrowIfClosed` corta una petición que llega tarde. Si queda una tarea con fallo sin observar al cerrar, .NET no tumba el proceso.
- **TD-484 / `Game_NeverWaitsForTheSimulation`**: el hilo de la vista solo llama a `GetResult()` con `IsCompleted` cierto (`BetweenStepsView.cs:69-74`) y la espera va al grupo de hilos. `ValleyView` no nombra `RunBetweenSteps` y el detector textual sigue limpio. No hay carrera con el trabajador de la 062: `RoadToolFeed`/`CaptureBuilder` siguen en el hilo de la vista y solo cambia lo que llega por `TryTakeNext`.
- **TD-361**: el `Step` repetido ya llega de verdad en pausa. `PublicationConsumer.Keep` (`src/Presentation/View/PublicationConsumer.cs:40`) lo trata como reemplazo, y no encuentro en `Presentation` ninguna comparación estricta de pasos que se rompa. TD-361 sigue abierta y bien descrita.
- **CA-7 (premisa desfasada)**: es cierto. `PublicationWriter.AddRegionChunk` (`PublicationWriter.cs:120-127`) escribe aunque `StateOnly` esté activo; solo `AddChunk` (`:109`, relieve y sustrato) se descarta. `ColumnChunkSet` y `GroundRulesChunkSet` usan `AddRegionChunk`, y `TerrainPublisher.PublishColumn` (`:116-118`) marca como enviado después de escribir. No había que tocarlos.
- **TDD**: el commit `test` va antes del `feat`. Los fallos iniciales son de aserción (`Assert.Single`/`Assert.Equal`) y, en la integración, el error de `CaptureBuilder` que se esperaba. La ficha está completa (Evidencias, Decisiones, Pendiente de la captura y Revisión).
- **Capa Game**: solo compone. No hay lógica nueva.

## Hallazgos
### M1 (medio): un fallo de la petición rompe la vista para siempre, y no tiene test
`src/Simulation/Publication/BetweenStepsView.cs:74`. Si `Publishing` acaba con fallo, `GetAwaiter().GetResult()` relanza **en cada** `TryTakeNext`, porque `Publishing` no se repone nunca. Además, `_isUnpublished` ya se había bajado en `:80`, así que el interés de esa petición se pierde.
Escenario: un publicador lanza dentro de `PublishBetweenSteps` (cualquier `InvalidOperationException` o `ArgumentException` de `AddChunk` en un publicador futuro) con la partida en pausa. `ValleyTerrainFeed`, que está por encima del decorador, lanza en cada fotograma y no vuelve a tomar ninguna publicación, tampoco cuando el tiempo corre y los pasos siguen publicando. El juego parece congelado y llena el registro. `ThreadedSimulationRunner.Request.Outcome` relanza una sola vez a quien pidió, y aquí debería pasar lo mismo. La decisión de la ficha («se relanza en el siguiente `TryTakeNext`») no tiene ningún test.
Arreglo: relanzar una vez (devolver `Publishing` a `Task.CompletedTask` antes de relanzar), decidir si se vuelve a subir `_isUnpublished` y añadir un test con un runner o publicador que lance: el primer `TryTakeNext` lanza y el siguiente vuelve a entregar.

### m2 (menor): `SimulationWorld.PublishBetweenSteps` es público aunque su contrato es de un solo hilo
`src/Simulation/Loop/SimulationWorld.cs:56`. `GameSession.World` ya es accesible desde Game (`ValleyView.cs:152`). Una llamada directa como `game.Session.World.PublishBetweenSteps()` desde el hilo principal correría a la vez que el paso y escribiría en el pool sin que ningún detector lo vea: `Waits` solo busca `HashState`, `RunBetweenSteps` y `Saves`. Su único consumidor, `BetweenStepsView`, está en el mismo ensamblado, y `SimulationStep.PublishBetweenSteps` ya es `internal`. Arreglo: `internal`, porque los tests ya ven lo interno (`Publishing`).

### m3 (menor): el montaje de `ValleyView` está duplicado en el test y nadie lo comprueba
`src/Game/Valley/ValleyView.cs:152` y `tests/Presentation.Tests/Hosting/PausedRoadToolFeedTests.cs` («Composed as ValleyView composes it»). Si `ValleyView` dejara de envolver la vista o pasara otro predicado de pausa, CA-6 seguiría en verde. Arreglo propuesto: mover la composición de `RoadToolFeed` a un método de `HostedGame`, que no tiene tipos del motor y los tests ya compilan, y hacer que el test lo use. Si no cabe en el presupuesto de archivos (serían 6 de producción), se puede descartar con ese motivo escrito en la ficha.

## Pendiente que no es hallazgo
- CA-6, segunda parte (`tests/visual/esperado/` y captura de la 018b-1b): necesita Terrain3D importado o pasarse en `main`. La ficha ya lo anota y la historia sigue `Implementada`.
- TD-359 se cierra al integrar (lo hace la principal).

## Repaso de los arreglos (r511-previa-018, Opus, 2026-12-20)
Solo lo cambiado desde `aa9e6dea`: `dac59a27` y `a8b1d031` (test) → `a60998bb` (fix), `bbb5203a` (test), `d511882d` (fix del hilo propio), `80f29e5a` (ficha). Sin compilar: la ficha declara el verde (Presentation 2025, Simulation 8880) y el hash del día 1 sin cambios.
- **M1: cerrado.** `ThrowWhatTheLastRequestThrew` (`BetweenStepsView.cs:92-97`) repone `Publishing` antes de `GetResult()`, así que el fallo se relanza una sola vez. `ARequestThatThrows_IsThrownOnce…` cubre el primer lanzamiento, el segundo `TryTakeNext` sin excepción y `BetweenSteps == 1` (no vuelve a pedir). `AfterARequestThatThrew_TheNextStepPublishesTheInterest` cubre que la vista vuelve a entregar con el tiempo en marcha. Los fallos iniciales anotados son de aserción.
- **m2: cerrado.** `SimulationWorld.cs:56` es `internal`. Lo vigila `TheWorldsPublicationBetweenSteps_IsNotPublic`.
- **m3: el descarte es válido.** Moverlo a `HostedGame` sería el sexto archivo de producción, por encima del tope de 5 de la práctica 1 de épica. El riesgo queda acotado por el test de CA-6 y por la captura pendiente.
- **La decisión «tras un fallo no se vuelve a pedir en la misma pausa» es razonable.** Así se evita lanzar en cada fotograma, y la vista no queda muerta. Un `SetInterest` con otra referencia vuelve a subir `_isUnpublished` (`:64`), también si llega con la petición en curso, y con el tiempo en marcha el paso siguiente publica. En el fotograma en que se relanza, `_view.TryTakeNext` no se llama, pero la publicación sigue en la cola y se entrega en el siguiente: nada se pierde.
- **Hilo propio (`d511882d`): correcto.** Nunca hay más de una petición a la vez, porque solo se crea con `Publishing.IsCompleted` (`:69`), así que nada se duplica. El hilo de `LongRunning` es de fondo y no retiene el proceso. Al cerrar, `ThreadedSimulationRunner.Dispose` rechaza lo pendiente con `ObjectDisposedException` y el hilo termina: no queda ningún hilo colgado. `Game` sigue sin esperar: `GetResult()` solo se llama con la tarea completada. El coste es un hilo por cambio de interés en pausa, con los cambios agrupados, y es aceptable.

### m4 (menor), nuevo: el cambio a hilo propio no tiene test, y sí se puede probar de forma determinista
`d511882d` es un `fix` sin `test` delante. La ficha dice que «la saturación del grupo no se reproduce de forma determinista», pero lo que hay que proteger es la opción, no la saturación, y la opción sí se comprueba. Escenario: alguien vuelve a poner `Task.Run` y los nueve tests siguen en verde con la máquina libre. Con carga vuelven los agotamientos de 30 s que la sesión ya vio, y nada señala la causa.
Arreglo: un test que, tras declarar un interés en pausa y llamar a `TryTakeNext`, compruebe `Assert.Equal(TaskCreationOptions.LongRunning, _view.Publishing.CreationOptions & TaskCreationOptions.LongRunning)`. Falla con `Task.Run`. Se anota en la ficha como fallo inicial: se ve volviendo a `Task.Run` o escribiéndolo en un commit `test` que siga al fix y explicando el orden. El comentario de `Finishes` («a starved thread pool runs the request inline») ya no describe el caso y conviene ajustarlo de paso.

## Repaso de m4 (r514-previa-018, 2026-12-21)
Solo `7f4aacce`, `3fe74dfa`, `cdad8f99`; leído el diff, sin compilar. **m4 cerrado.** `TheRequest_RunsOnItsOwnThread_NotOnThePool` exige `LongRunning` en `Publishing.CreationOptions` (`BetweenStepsView.cs:45`, opción en `:86`): con `Task.Run` (sin `LongRunning`) o con `Task.CompletedTask` fallaría. Toma `Publishing` justo tras el primer `TryTakeNext`, antes de que se descarte, así que no lee estado descartado. El diff de `src/` desde `d511882d` está vacío; solo cambian el test, el comentario de `Finishes` (ya describe el hilo propio) y la ficha.

Veredicto: APROBADA
Hallazgos abiertos: 0
