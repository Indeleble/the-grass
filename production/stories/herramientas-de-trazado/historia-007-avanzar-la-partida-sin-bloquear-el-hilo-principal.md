# Historia 007: Avanzar la partida desde Game sin bloquear el hilo principal (TD-484)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a bucle-y-hash 015; la tecla, a render 006a y 018)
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
- [ ] CA-H007-1: GIVEN una partida creada y en pausa WHEN se pide reanudar THEN cada fotograma llama una vez a `StepClock.Frame` y los pasos que corresponden a la velocidad elegida se publican; en pausa no se autoriza ninguno.
- [ ] CA-H007-2 (TD-484): GIVEN un ejecutor cuyo paso espera a un trabajo del hilo de render, y ese hilo es el mismo que llama al fotograma WHEN avanzan 100 fotogramas THEN todos vuelven sin esperar al paso y el paso termina en cuanto el hilo de render atiende su trabajo. Arnés con un doble del hilo de render (una cola de trabajos que atiende el hilo de prueba), sin motor ni GPU: el `GpuRenderThread` real llama a `RenderingServer` y no vale en xUnit.
- [ ] CA-H007-3 (TD-484): un test de arquitectura falla si un archivo de `src/Game` llama a `HashState`, `RunBetweenSteps` o `Saves`: el hilo principal nunca espera a la simulación. Guardar desde `Game` necesitará su propia historia, que lo haga fuera del hilo principal y levante esta prohibición con su porqué.
- [ ] CA-H007-4: salir con un paso en vuelo que espera al hilo de render termina: `_ExitTree` cierra el hilo de render antes de liberar el ejecutor (test del orden en `HostedGame`, sin motor).
- [ ] CA-H007-5: las velocidades, la pausa y el paso real máximo salen de `TimeSettings` (datos de bucle-y-hash 015); `Game` no lleva ningún número de diseño. La tecla de pausa es la acción global de `interfaz/camara-y-controles`: el catálogo de `data/game/controls/` (render 006a) y la entrada de Godot (render 018). Si al implementar no están en `main`, la historia se hace sin la tecla (reanudar y pausar por método) y la tecla pasa a herramientas 018. `[PREGUNTA: aplicada la recomendada]`
- [ ] CA-H007-6: `GameSession` ofrece su `Calendar`; `Calendar` entra en `MountsTheGame` con su porqué (ADR-0002 D7: el reloj de pasos lo necesita).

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
**Exigido**: test xUnit escrito antes que la implementación; captura de la partida avanzando con el agua en la GPU, revisada por el usuario. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: bucle-y-hash 015 (falta cargar las velocidades; da `TimeSettingsBootstrap`, que `HostedGame` usa aquí); render 006a y 018 solo para la tecla.
- Comparte `tests/Simulation.Tests/ArchitectureTests.cs` con herramientas 012: no van a la vez.
- Desbloquea: 018 (las órdenes se aplican porque la partida avanza).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Solo una propiedad pública; el hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
