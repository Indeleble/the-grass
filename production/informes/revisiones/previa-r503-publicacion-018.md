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

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
