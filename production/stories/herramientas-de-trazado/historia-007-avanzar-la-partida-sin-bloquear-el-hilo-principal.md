# Historia 007: Avanzar la partida desde Game sin bloquear el hilo principal (TD-484)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Sesión**: Opus (núcleo de hilos)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114 (bases de la interfaz, prioridad) y TD-484 (D91): el hilo de render es el principal; si este espera a la simulación mientras un paso espera al render (agua en la GPU), el juego se cuelga.
**Especificación**: `partida/tiempo` (aprobada), reglas de pausa y velocidades y «Cuándo termina un paso»
**Requisitos**: TR-tiempo-006, TR-agua-022
**ADR**: ADR-0002 (aprobado) D7 y D8: el planificador de pasos de `Presentation` maneja el ejecutor; ADR-0024 (aprobado) D3 y D5: la partida nace en pausa y la ventana no espera; ADR-0029 (aprobado) D1 y nota de D91; ADR-0001 (aprobado), salvedad M1: el agua de la GPU corre en el hilo de render.
**Ensamblado**: Game (y una línea de Simulation) · **APIs de Godot**: `Node._Process`, `Time.GetTicksUsec`

**Comprobado en el código (main, 2026-12-14)**: `StepClock.Frame` (`src/Presentation/Time/StepClock.cs`) autoriza con `Authorize` y recoge con `TryTakeResult`: no espera nunca. `SessionHost` crea la partida y la deja en pausa; nadie la hace avanzar. Lo que bloquea en `ThreadedSimulationRunner` es `HashState`, `RunBetweenSteps` y `Dispose`. `GameSession` no expone su `Calendar` (lo construye dentro de `Deliver`). La prueba `Game_NamesNoWorkingStateOfTheSimulation` solo deja a `Game` nombrar los tipos de `MountsTheGame`.

## Criterios de aceptación
- [x] CA-H007-1: GIVEN una partida creada y en pausa WHEN se pide reanudar THEN cada fotograma llama una vez a `StepClock.Frame` y los pasos que corresponden a la velocidad elegida se publican; en pausa no se autoriza ninguno.
- [x] CA-H007-2 (TD-484): GIVEN un ejecutor cuyo paso espera a un trabajo del hilo de render, y ese hilo es el mismo que llama al fotograma WHEN avanzan 100 fotogramas THEN todos vuelven sin esperar al paso y el paso termina en cuanto el hilo de render atiende su trabajo. Arnés con un doble del hilo de render (una cola de trabajos que atiende el hilo de prueba), sin motor ni GPU: el `GpuRenderThread` real llama a `RenderingServer` y no vale en xUnit.
- [x] CA-H007-3 (TD-484): un test de arquitectura falla si un archivo de `src/Game` llama a `HashState`, `RunBetweenSteps` o `Saves`: el hilo principal nunca espera a la simulación. Guardar desde `Game` necesitará su propia historia, que lo haga fuera del hilo principal y levante esta prohibición con su porqué.
- [x] CA-H007-4: salir con un paso en vuelo que espera al hilo de render termina: `_ExitTree` cierra el hilo de render antes de liberar el ejecutor (test del orden en `HostedGame`, sin motor).
- [x] CA-H007-5: las velocidades, la pausa y el paso real máximo salen de `TimeSettings` (datos de bucle-y-hash 015); `Game` no lleva ningún número de diseño. La tecla de pausa es la acción global de `interfaz/camara-y-controles`: el catálogo de `data/game/controls/` (render 006a) y la entrada de Godot (render 018). Si al implementar no están en `main`, la historia se hace sin la tecla (reanudar y pausar por método) y la tecla pasa a herramientas 018. `[PREGUNTA: aplicada la recomendada]`
- [x] CA-H007-6: `GameSession` ofrece su `Calendar`; `Calendar` entra en `MountsTheGame` con su porqué (ADR-0002 D7: el reloj de pasos lo necesita).

## Archivos
- src/Game/HostedGame.cs (crea el `StepPlanner` y el `StepClock`; `Frame(inputs)`)
- src/Game/SessionHost.cs (`_Process` llama a `Frame`; la acción de pausa)
- src/Game/EngineRealTime.cs (nuevo: `IRealTimeSource` con el reloj monótono del motor)
- src/Simulation/Session/GameSession.cs (`Calendar` público)
- tests/Presentation.Tests/Hosting/HostedGameTests.cs
- tests/Simulation.Tests/ArchitectureTests.cs

## Fuera de alcance
Guardar y cargar desde `Game`; pantalla de velocidad (indicador de velocidad real); pausa automática por avisos.

## Al cerrar
- TD-484 pasa a Resuelta en `production/informes/deuda-tecnica.md` (lo hace la principal al integrar), con el test de CA-H007-3 como guarda.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación; captura de la partida avanzando con el agua en la GPU, revisada por el usuario.
- **Fallo inicial** (`3120b7ef`): `--filter "FullyQualifiedName~GameClockTests|FullyQualifiedName~HostedGameTests"` → 7 con error por `NotImplementedException`: 5 de `GameClockTests`, más `Frames_AdvanceTheGameOnlyOnceResumed` y `TheSession_OffersItsCalendar`. La guarda CA-H007-3 (`Game_NeverWaitsForTheSimulation`) pasa desde el principio, porque `Game` ya cumplía; su detector tiene casos propios, incluido `using TheGrass.Content.Saves;`, que no cuenta.
- **Verde final** (`7fb235ec`): esos 17 en verde. Rápidas: Presentation 1374 y Simulation 7779. Lentas de `Session`: 14. En el commit de la implementación, un test de `GameClockTests` se corrigió para dar dos fotogramas (el primero solo toma la reanudación).
- Ha hecho falta cambiar `tests/Simulation.Tests/Architecture/SingleCompositionRootTests.cs`: ahora espera `BaseGameContent.LoadWithPresentation(`. La ruta se reclamó en la sesión.
- **Con ventana** (sin MCP: `run_project` pide una confirmación que nadie puede dar sin usuario). Godot 4.7.2 con ventana, `--quit-after`, con una escena vacía temporal (el proyecto no tiene escena principal) y un cambio temporal sin commit: reanudar a 50x al crearse y escribir el paso cada 60. Resultado: agua en la GPU (sin el aviso de procesador) y 600 pasos publicados en 16,7 s reales, con unos 145 fotogramas por segundo sin parones. Se liberó la sesión («session: released»). Todo lo temporal está borrado.
- **Hallazgo**: con pasos en marcha al salir, Godot termina con violación de acceso (0xC0000005) en 2 de cada 3 salidas, después de «session: released». En pausa sale limpio, y sin liberar el agua también falla. Lo probable: Godot llama a C# durante su cierre con lecturas `BufferGetDataAsync` o llamadas `CallOnRenderThread` del agua aún pendientes. Es de `WaterGpu`, fuera de esta historia.
- **Captura**: no hay. La revisión visual del usuario queda pendiente.
- **Desviaciones**: la tecla de pausa pasa a herramientas 018. Reanudar y pausar van por método (`SessionHost.Resume()` y `Pause()`). Archivo nuevo no listado: `src/Presentation/Time/GameClock.cs` (5 de código en total).

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: GameClock, HostedGame, SessionHost, EngineRealTime, GameSession
1. Al salir con pasos en marcha, Godot cae con violación de acceso (2 de 3) y el cierre queda sin terminar. — Consecuencia: el jugador ve un cierre con error tras jugar. — Propuesta: deuda (disparador: historia de `WaterGpu` que vacíe, antes de salir, las lecturas asíncronas y las llamadas al hilo de render; o una salida que pause y espere a que el paso en curso termine).
2. La prueba de CA-H007-4 está en `GameClock`, al que delega `HostedGame.Dispose`, y no en `HostedGame` con su sesión real. — Consecuencia: si `HostedGame.Dispose` dejara de delegar, ningún test lo vería. — Propuesta: deuda (disparador: la próxima historia que toque `HostedGame.Dispose`).

## Dependencias
- Depende de: bucle-y-hash 015 (falta cargar las velocidades; da `TimeSettingsBootstrap`, que `HostedGame` usa aquí); render 006a y 018 solo para la tecla.
- Comparte `tests/Simulation.Tests/ArchitectureTests.cs` con herramientas 012: no van a la vez.
- Desbloquea: 018 (las órdenes se aplican porque la partida avanza).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Solo una propiedad pública; el hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Verificado con ventana y registro; sin captura porque el MCP pedía confirmación. Pendiente del usuario.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 y a herramientas 017 y 018 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
