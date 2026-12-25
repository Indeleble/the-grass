# Historia 018: Volver a publicar entre pasos cuando cambia el interés de la vista (en pausa)

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha (2026-12-25)
> **Rama**: sesion/r503-publicacion-018
> **Capa**: Simulación (publicación) · **Tipo**: Lógica · **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: hallazgo M1 de la previa de la 018b-1b (`production/informes/revisiones/previa-r489-caminos-018b-1b.md`, rama `sesion/r490-previa-r489`) y cumplimiento del disparador de **TD-359** (`production/informes/deuda-tecnica.md`): nadie llama a `PublisherRegistry.PublishBetweenSteps` salvo `GameSession.Deliver` (`src/Simulation/Session/GameSession.cs:262-279`, al crear o cargar). La partida arranca en pausa y la herramienta de caminos declara su región de interés al abrirse (`RoadToolFeed`), pero esa región solo se publica con un paso nuevo: en pausa, `CaptureBuilder.Build` falla con «Chunks … have not arrived» (`CaptureBuilder.cs:97-100`) y todo plano sale «No se pudo comprobar el plano» hasta poner el tiempo en marcha. **Qué hace**: cuando cambia el `ViewInterest` de la vista y el reloj está parado, la sesión vuelve a publicar entre pasos (vía `ISimulationRunner.RunBetweenSteps`) lo que el nuevo interés pide, sin avanzar el estado ni cambiar el hash.
**Especificación**: `publicacion-a-la-vista` (aprobada) y ADR-0024 D5, ADR-0002 D7 (la operación entre pasos pasa por el ejecutor). **Archivos candidatos**: `src/Simulation/Publication/PublisherRegistry.cs`, `src/Simulation/Session/GameSession.cs`, `src/Simulation/Loop/*` (solo si hace falta un gancho), el puerto de la vista (`ISimulationView`).

## Criterios de aceptación
- [x] CA-H018pv-1 (`BetweenStepsViewTests.InAPause_ANewInterest_IsPublishedWithItsChunksWithoutRunningAStep`): con la partida creada y en pausa, cambiar el interés de la vista a una región nueva publica esa región sin avanzar ningún paso (test con un doble de vista; el contador de pasos y el hash no cambian).
- [x] CA-H018pv-2 (`WithTimeRunning_ANewInterest_IsPublishedOnlyByTheNextStep`, `APauseAfterTheStepThatPublishedTheInterest_PublishesNothingAgain`): cambiar el interés con el reloj en marcha no publica dos veces lo mismo (la publicación normal de cada paso sigue siendo la única).
- [x] CA-H018pv-3 (en línea: el test de CA-1 cuenta una petición a `RunBetweenSteps`; con hilo: `WithTheThreadedRunner_TheViewThreadNeverPublishes`, el publicador corre solo en el hilo «simulation»): la publicación entre pasos se pide al ejecutor (`RunBetweenSteps`); con el ejecutor con hilo no toca el estado de la simulación desde el hilo de la vista (test con el ejecutor en línea y con hilo).
- [x] CA-H018pv-4 (`TwoInterestsInARow_GiveOnePublicationWithTheLast`, `WithoutAChangeOfInterest_NothingIsPublished`): dos cambios de interés seguidos en pausa dan una sola publicación con el último; sin cambio de interés no hay publicación.
- [x] CA-H018pv-5 (SimCli `--seed 1 --days 1`, ver Evidencias; TD-359 queda para cerrar al integrar): hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00, `85298827815ebb70` a las 24:00); `TD-359` se cierra.
- [x] CA-H018pv-7 (el doble recibe los trozos: aserción de trozos en el test de CA-1; con el `TerrainPublisher` real: `ToolRegionColumnTests.PublishBetweenSteps_ANewRegion_DeliversItsColumnWithoutRunningAStep`, que ya existía, y la integración de CA-6) (previa r490, 2026-12-20): la publicación entre pasos lleva los TROZOS de la región nueva, no solo el estado: hoy `PublicationWriter.cs:109` los descarta entre pasos y `TerrainPublisher.PublishColumn` (`:118`) los da por enviados, así que, si se publicara por ese camino, la región se daría por servida sin sus trozos y el plano saldría «No se pudo comprobar» para siempre (el controlador de la 018b-1b da la región por llegada si viene en la publicación). Test: tras cambiar el interés en pausa, el doble de vista recibe los trozos y no solo el estado; las columnas no se marcan como enviadas si no se escribieron. Añade `PublicationWriter.cs` y `TerrainPublisher.cs` a los archivos candidatos.
- [~] CA-H018pv-6 (integración: `PausedRoadToolFeedTests`, partida real en pausa y paso 0; `tests/visual/esperado/`: ver Pendiente) (para la 018b-1b): con la partida recién creada y en pausa, `RoadToolFeed` recibe los trozos de su región (test de integración con la sesión real y sin avanzar pasos). Y llenar `tests/visual/esperado/` de la 064 con la clase y los motivos de cada escenario, que hoy salen `Unknown` en pausa (previa r499).

## Fuera de alcance
La capa activada en pausa de otras herramientas (misma vía, historia propia si se necesita).

## Dependencias
- Depende de: 018b-1b integrada (es su primer consumidor; la captura CA-H018b1-4 espera a esta).

## Evidencias
**Fallo inicial** (firmas sin comportamiento: `BetweenStepsView` solo reenvía, `SimulationWorld.PublishBetweenSteps` devuelve false):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~BetweenStepsViewTests" -m:1` → Con error 4, Superado 2:
  - `InAPause_ANewInterest_IsPublishedWithItsChunksWithoutRunningAStep`: `Assert.Single() Failure: The collection was empty`
  - `TwoInterestsInARow_GiveOnePublicationWithTheLast`: `Assert.Single() Failure: The collection was empty`
  - `WithoutAChangeOfInterest_NothingIsPublished`: `Assert.Equal() Failure: Expected: 1 Actual: 0` (peticiones al ejecutor)
  - `WithTheThreadedRunner_TheViewThreadNeverPublishes`: `Assert.Single() Failure: The collection was empty`
  - Pasan ya (guardas de CA-2, sin publicación de más): `WithTimeRunning_ANewInterest_IsPublishedOnlyByTheNextStep`, `APauseAfterTheStepThatPublishedTheInterest_PublishesNothingAgain`.
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PausedRoadToolFeedTests" -m:1` → Con error 1: `Chunks 7686, 7687, 7688, 7811, 7812, 7813, 7936, 7937, 7938 have not arrived from the publication.` (el fallo de la previa r490, con la partida real en pausa).

- Nota sobre CA-7: su premisa estaba desfasada. `PublicationWriter.cs:109` descarta entre pasos solo los trozos de `AddChunk` (relieve y sustrato, que llegan en la publicación completa); los de la región van por `AddRegionChunk` (014b), que sí se escriben entre pasos, y `TerrainPublisher.PublishColumn` los da por enviados después de escribirlos. No hizo falta tocar ninguno de los dos.

**Verde final**:
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~BetweenStepsViewTests" -m:1` → 6/6.
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PausedRoadToolFeedTests" -m:1` → 1/1 (9 s, `Slow`).
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 2025/2025, Simulation 8877/8877. Lentas de lo tocado (Loop, Publicacion, Publication: 4/4; Hosting: 9/9). `dotnet build src/Game` sin warnings; `dotnet format --verify-no-changes` limpio.
- Hash: `dotnet run --project tools/SimCli -- --seed 1 --days 1` → `day=1 12:00 step=360 total=b8dd4e089ab7259d`, `24:00 step=1080 total=85298827815ebb70` (sin cambios).

**Arreglos de la previa (r504, M1 y m2)**
- Fallo inicial (`dac59a27`, `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~BetweenStepsViewTests" -m:1` → Con error 3, Superado 6):
  - `ARequestThatThrows_IsThrownOnce_AndTheViewThenGoesOnDelivering`: `Assert.Null() Failure: Value is not null … InvalidOperationException: A publisher failed.` (el segundo `TryTakeNext` relanzaba).
  - `AfterARequestThatThrew_TheNextStepPublishesTheInterest`: `Assert.Null() Failure` con la misma excepción (la vista no volvía a entregar el paso 2).
  - `TheWorldsPublicationBetweenSteps_IsNotPublic`: `Assert.False() Failure: Expected False, Actual True`.
- Verde final (`a60998bb` fix, `bbb5203a` espera del test, `fix` del hilo propio): la clase 9/9; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 2025/2025, Simulation 8880/8880; `PausedRoadToolFeedTests` 1/1 (9 s); `dotnet format --verify-no-changes` limpio. Hash del día 1 sin cambios (`b8dd4e089ab7259d` / `85298827815ebb70`).
- Encontrado al pasar la batería: con el grupo de hilos saturado (la solución a la vez que SimCli), `APauseAfterTheStepThatPublishedTheInterest…` y `ARequestThatThrows…` agotaron la paciencia de 30 s: la petición, que bloquea mientras espera al hilo de la simulación, iba en `Task.Run` y no llegaba a ejecutarse. Ahora va en un hilo propio (`TaskCreationOptions.LongRunning`). La saturación del grupo no se reproduce de forma determinista; el hilo propio lo guarda el test de m4 (más abajo).
- **m4 (menor), arreglado** (previa): `TheRequest_RunsOnItsOwnThread_NotOnThePool` exige `LongRunning` en `Publishing.CreationOptions`. **Fallo inicial** (mutando la producción a `Task.Run`): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~BetweenStepsViewTests" -m:1` → Con error 1, Superado 9: `Assert.True() Failure: Expected True, Actual False` (`BetweenStepsViewTests.cs:186`). **Verde final**: la clase 10/10 con `LongRunning`. Commits `7f4aacce` (primera versión del test, que leía `Publishing` ya descartado y fallaba también con la producción buena) y el que lo corrige. El comentario de `Finishes` ya no habla del grupo de hilos.

## Archivos
Producción (5): `src/Simulation/Loop/IStepPublisher.cs` (miembro por defecto `PublishBetweenSteps`), `src/Simulation/Loop/SimulationStep.cs`, `src/Simulation/Loop/SimulationWorld.cs` (`PublishBetweenSteps` interno, solo hilo de la simulación), `src/Simulation/Publication/BetweenStepsView.cs` (nuevo), `src/Game/Valley/ValleyView.cs` (cableado). Tests: `tests/Simulation.Tests/Publicacion/BetweenStepsViewTests.cs`, `tests/Presentation.Tests/Hosting/PausedRoadToolFeedTests.cs`. Sin tocar `GameSession.cs` (reclamado por r323).

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] El gancho es un decorador de la vista (`BetweenStepsView`), no la sesión: la sesión está reclamada y el anfitrión es quien sabe si el tiempo está parado (`Clock.Readout.IsPaused`). Se monta en `ValleyView.RoadToolFeedOf`, igual que lo monta el test de CA-6.
- [PREGUNTA: aplicada la recomendada] La espera de `RunBetweenSteps` va a un hilo propio (`LongRunning`; antes `Task.Run`), no al hilo principal: en pausa puede quedar un paso en curso que espera al hilo de render (TD-484, `ArchitectureTests.Game_NeverWaitsForTheSimulation`). La publicación llega uno o dos fotogramas después.
- Los cambios de interés se juntan hasta que se sirve la petición en curso; con el tiempo en marcha la marca se conserva y, al pausar, `PublisherRegistry.PublishBetweenSteps` decide (no publica si el último paso ya llevaba ese interés).
- Un fallo de la petición se relanza **una sola vez** en el siguiente `TryTakeNext` del hilo de la vista, como hace `ThreadedSimulationRunner` con quien pidió; después la vista sigue entregando (previa M1).
- [PREGUNTA: aplicada la recomendada] Tras un fallo, el interés no se vuelve a pedir en la misma pausa: un publicador que falla siempre lanzaría en cada fotograma. Se vuelve a pedir al declarar otro interés, y con el tiempo en marcha lo publica el paso siguiente (test `AfterARequestThatThrew_TheNextStepPublishesTheInterest`).

## Pendiente
- `tests/visual/esperado/` (CA-6, segunda parte): sin rellenar. `tools/captura-caminos.ps1` no pudo jugar los escenarios en este worktree: Godot no carga Terrain3D (`ERROR: Cannot get class 'Terrain3D'`, `Terrain3DView.cs:215`; la extensión no está importada aquí) y el juego se cortó a los 15 min (salida 2). Hay que pasarlo en `main` o tras importar el proyecto en el editor y apuntar `parts` y `reasons` de lo que salga; la captura la revisa el usuario.

## Revisión de código
Autorrevisión (filtro sin modelo: `comprobar-premisas.ps1` y batería rápida; después lectura del diff `main...sesion/r503-publicacion-018`).
- Arquitectura: `Simulation` sin Godot; `Game` no espera a la simulación ni nombra estado de trabajo (`ArchitectureTests` en verde). La operación entre pasos pasa por el ejecutor (ADR-0002 D7, ADR-0024 D5).
- Determinismo: solo publica, no cambia estado ni hash (test de CA-1 y SimCli).
- Menor (aceptado): con el ejecutor en línea, la petición corre en otro hilo; quien pase pasos debe esperar `Publishing` antes (documentado en la clase; hoy solo lo usan los tests).
- Menor (TD-361, ya registrada): la publicación entre pasos repite el `Step` de la anterior; ahora ocurre de verdad en pausa. Las réplicas actuales lo aceptan (tests de RoadToolFeed y ValleyTerrainFeed en verde).
- Veredicto: sin defectos abiertos; pendiente la revisión independiente previa a integrar.

Revisión independiente previa (r504, `production/informes/revisiones/previa-r503-publicacion-018.md`: CON DEFECTOS, 3) y arreglos en la rama:
- **M1 (medio), arreglado** (`dac59a27` test → `a60998bb` fix): `BetweenStepsView` repone `Publishing` antes de relanzar, así que el fallo se lanza una vez y la vista no queda rota. Decisión sobre el interés perdido en «Decisiones propias».
- **m2 (menor), arreglado** (mismos commits): `SimulationWorld.PublishBetweenSteps` es `internal`; lo vigila `TheWorldsPublicationBetweenSteps_IsNotPublic`. Nadie de fuera de `Simulation` lo llamaba.
- **m3 (menor), descartado**. Motivo: llevar la composición de `RoadToolFeed` a `HostedGame` (`src/Game/HostedGame.cs`) suma un sexto archivo de producción a una historia que ya tiene 5, por encima del presupuesto de la práctica 1 de épica (≤ 5). El riesgo queda acotado: el test de CA-6 monta la vista como `ValleyView.RoadToolFeedOf` (comentario «Composed as ValleyView composes it»), y la captura de CA-6 (pendiente) prueba el montaje real. Si se quiere, va como historia aparte de `HostedGame`.
- Además (no estaba en la previa): la petición va en un hilo propio, no en el grupo de hilos (ver Evidencias).
- Pendiente del revisor: repasar solo lo cambiado (`BetweenStepsView.cs`, `SimulationWorld.cs:56`, los tres tests nuevos) y actualizar la previa.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre (2026-12-25)
