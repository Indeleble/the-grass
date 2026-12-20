# Historia 018: Volver a publicar entre pasos cuando cambia el interés de la vista (en pausa)

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: En curso
> **Rama**: sesion/r503-publicacion-018
> **Capa**: Simulación (publicación) · **Tipo**: Lógica · **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: hallazgo M1 de la previa de la 018b-1b (`production/informes/revisiones/previa-r489-caminos-018b-1b.md`, rama `sesion/r490-previa-r489`) y cumplimiento del disparador de **TD-359** (`production/informes/deuda-tecnica.md`): nadie llama a `PublisherRegistry.PublishBetweenSteps` salvo `GameSession.Deliver` (`src/Simulation/Session/GameSession.cs:262-279`, al crear o cargar). La partida arranca en pausa y la herramienta de caminos declara su región de interés al abrirse (`RoadToolFeed`), pero esa región solo se publica con un paso nuevo: en pausa, `CaptureBuilder.Build` falla con «Chunks … have not arrived» (`CaptureBuilder.cs:97-100`) y todo plano sale «No se pudo comprobar el plano» hasta poner el tiempo en marcha. **Qué hace**: cuando cambia el `ViewInterest` de la vista y el reloj está parado, la sesión vuelve a publicar entre pasos (vía `ISimulationRunner.RunBetweenSteps`) lo que el nuevo interés pide, sin avanzar el estado ni cambiar el hash.
**Especificación**: `publicacion-a-la-vista` (aprobada) y ADR-0024 D5, ADR-0002 D7 (la operación entre pasos pasa por el ejecutor). **Archivos candidatos**: `src/Simulation/Publication/PublisherRegistry.cs`, `src/Simulation/Session/GameSession.cs`, `src/Simulation/Loop/*` (solo si hace falta un gancho), el puerto de la vista (`ISimulationView`).

## Criterios de aceptación
- [ ] CA-H018pv-1: con la partida creada y en pausa, cambiar el interés de la vista a una región nueva publica esa región sin avanzar ningún paso (test con un doble de vista; el contador de pasos y el hash no cambian).
- [ ] CA-H018pv-2: cambiar el interés con el reloj en marcha no publica dos veces lo mismo (la publicación normal de cada paso sigue siendo la única).
- [ ] CA-H018pv-3: la publicación entre pasos se pide al ejecutor (`RunBetweenSteps`); con el ejecutor con hilo no toca el estado de la simulación desde el hilo de la vista (test con el ejecutor en línea y con hilo).
- [ ] CA-H018pv-4: dos cambios de interés seguidos en pausa dan una sola publicación con el último; sin cambio de interés no hay publicación.
- [ ] CA-H018pv-5: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00, `85298827815ebb70` a las 24:00); `TD-359` se cierra.
- [ ] CA-H018pv-7 (previa r490, 2026-12-20): la publicación entre pasos lleva los TROZOS de la región nueva, no solo el estado: hoy `PublicationWriter.cs:109` los descarta entre pasos y `TerrainPublisher.PublishColumn` (`:118`) los da por enviados, así que, si se publicara por ese camino, la región se daría por servida sin sus trozos y el plano saldría «No se pudo comprobar» para siempre (el controlador de la 018b-1b da la región por llegada si viene en la publicación). Test: tras cambiar el interés en pausa, el doble de vista recibe los trozos y no solo el estado; las columnas no se marcan como enviadas si no se escribieron. Añade `PublicationWriter.cs` y `TerrainPublisher.cs` a los archivos candidatos.
- [ ] CA-H018pv-6 (para la 018b-1b): con la partida recién creada y en pausa, `RoadToolFeed` recibe los trozos de su región (test de integración con la sesión real y sin avanzar pasos). Y llenar `tests/visual/esperado/` de la 064 con la clase y los motivos de cada escenario, que hoy salen `Unknown` en pausa (previa r499).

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

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
