# Historia 029e: Solver de GPU: montaje en `Game` y hilo de render

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Sesión**: r124-gpu (2026-12-14), rama `sesion/r124-gpu`
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-029e-solver-de-gpu-en-game
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisión D69 del usuario (2026-12-14): CA-HID029b-12 (antes CA-HID029-6) sale de la 029b a una historia propia posterior a la 029c. Análisis en «Bloqueos» de `historia-029b-solver-de-gpu-nucleo.md`.
**Condición previa: permiso del usuario** (`src/WaterGpu/`, el mismo de la 029; y `src/Game/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: criterios de validación de ADR-0001 (necesitan Godot con ventana); revisión previa `production/informes/revisiones/gpu-equivalencia-2026-12-13.md` (M1)
**Requisitos**: TR-agua-022
**ADR**: ADR-0001 — Método del agua (aprobado), D2, D13 y salvedad M1 (llamadas al `RenderingDevice` desde el hilo de render); ADR-0012 — Guardado y carga (aprobado), criterio 7
**Resumen del ADR**: el solver de GPU vive en el dispositivo principal de Godot; la simulación no lo llama desde su hilo; la partida lo recibe por el mismo puerto que la gemela.
**Versión del ADR**: ADR-0001 2026-11-29 (con sus notas); ADR-0012 2026-12-02
**Decisiones**: D80 del 2026-12-14 (sin GPU capaz, el juego arranca, avisa y calcula con el procesador); D69 y D71 del 2026-12-14 (D71: sin GPU capaz de calcular el agua, el juego arranca y avisa; en principio, pendiente del requisito mínimo); D42 (solver inválido hasta `Load`)
**Ensamblado**: Game, WaterGpu
**APIs de Godot**: `RenderingServer.CallOnRenderThread`, `RenderingDevice` (verificar con Context7 en 4.7.2 antes)
**Reglas del manifiesto (esta capa)**:
- Prohibido: llamar al solver de GPU desde el hilo de simulación.
- Límite: 4 ms de GPU por fotograma a 60 fps.

## Criterios de aceptación
- [x] CA-HID029e-1 (antes CA-HID029b-12): `Game` inyecta el solver de GPU por `SessionPorts.WaterSolver`, sin otro montaje; la simulación no sabe qué solver tiene. — En `WaterGpu`: `GpuWaterPort.Into(ports)` cambia solo `WaterSolver` (caso `game-ports`); `GpuWaterPort.Solver` es esa fábrica con la gemela por defecto como respaldo. En `Game` (D91): `NewGameRequest.WaterSolver` es la única entrada del host, `SessionCreation.PortsOf` la pone en los puertos (`SessionWaterCreationTests`) y la prueba de arquitectura deja a `Game` nombrar solo `WaterSolverFactory`. Ver «Montaje en `Game`».
- [x] CA-HID029e-2 (M1): todas las llamadas al `RenderingDevice` del solver se hacen desde el hilo de render, por un despachador de `WaterGpu`; ninguna desde el hilo de simulación. Un caso del arnés lo comprueba con el identificador del hilo en cada llamada. — `GpuRenderThread` y `RenderThreadWaterSolver`; caso `render-thread` (11 llamadas: crear, las 9 del paso y liberar; todas con `IsOnRenderThread` y ninguna en el hilo que llama).
- [x] CA-HID029e-3 (D42): ante el solver inválido (029c, CA-HID029c-6), la partida hace lo que decida esta historia. — El error del solver llega al hilo de simulación tal cual (`InvalidOperationException` con su diagnóstico); el paso falla y `ThreadedSimulationRunner` para y lo devuelve al host (ADR-0002 D7); un `Load` lo recupera. Caso `invalid-in-game`. `[PREGUNTA: aplicada la recomendada en lo que existe: la simulación para. El aviso y «recargar el último guardado» son de la historia que ponga el reloj y la carga en Game: hoy Game crea la partida en pausa y nada la hace avanzar]`
- [x] CA-HID029e-4 (sin GPU de cómputo, D71 y D80): sin una GPU capaz de calcular el agua (con `gl_compatibility`), el juego arranca, avisa y calcula con el procesador. — `GpuWaterPort` cae en el solver que tenían los puertos (la gemela) y guarda el mensaje de `GpuWaterSolver` en `Warning`; caso `no-compute-game`. El aviso en `Game` (parche) es un `OS.Alert` con ese texto. `[PREGUNTA: aplicada la recomendada: el texto en inglés de GpuWaterSolver hasta que haya pantalla de avisos con textos en data/locale (ADR-0027)]` D80 contradice ADR-0001 D2 («negarse»): falta la nota en el ADR (principal).
- [x] CA-HID029e-5 (medida): ver «Medidas». No hay partida en marcha en `Game` (nada autoriza pasos), así que se mide el paso por el hilo de render desde otro hilo, como lo llamaría la simulación.

## Notas de implementación
- Lo que anota la 029b: el despachador al hilo de render toca otra vez `WaterGpu`; los archivos de `Game` son `HostedGame.cs`, `SessionHost.cs` y el csproj (referencia a `WaterGpu`).
- Si se hace `Game` sin ventana (headless), no hay dispositivo de render: la gemela.

## Fuera de alcance
- Render del agua y núcleo de humedad (039).

## Archivos
- src/Game/HostedGame.cs
- src/Game/SessionHost.cs
- src/Game/TheGrass.Game.csproj
- src/WaterGpu/GpuRenderThread.cs (nuevo: despachador al hilo de render)
- src/WaterGpu/GpuWaterSolver.cs
- Test: tests/WaterGpu.Harness/GpuHarness.cs (casos nuevos)

## Casos de prueba
Casos del arnés: `render-thread`, `game-ports`, `invalid-in-game`, `no-compute-game`, `measure-frame`.

## Archivos tocados (2026-12-14)
- Nuevos en `src/WaterGpu/`: `GpuRenderThread.cs` (despachador), `RenderThreadWaterSolver.cs` (cada llamada al hilo de render), `GpuWaterPort.cs` (el puerto del host y la caída a la gemela). `GpuWaterSolver.cs` no cambia.
- Arnés: `GameCases.cs` (nuevo), `GpuHarness.cs` (los casos de partida corren en un hilo de trabajo mientras pasan los fotogramas, desde `_Process`), `ReadbackCases.cs` (`Reservoir` y el tamaño del mapa, internos).
- `Game` (D91, 2026-12-14): `HostedGame.cs`, `SessionHost.cs`, `TheGrass.Game.csproj`; además `src/Simulation/Session/SessionCreation.cs` y `src/WaterGpu/GpuWaterPort.cs` (5 archivos), y `tests/Simulation.Tests/ArchitectureTests.cs` y `Session/SessionWaterCreationTests.cs`.

## Montaje en `Game` (D91, 2026-12-14)
Antes, `Game` no podía nombrar `SessionPorts` (`MountsTheGame`). D91 elige la entrada solo para el agua: `NewGameRequest.WaterSolver` (nulo por defecto: el solver de los puertos) y `MountsTheGame` añade solo `TheGrass.Simulation.Session.WaterSolverFactory`. `HostedGame.Create(dataFolder, seed, WaterSolverFactory? water = null)`; `SessionHost` crea `GpuRenderThread` y `GpuWaterPort`, pasa `water.Solver`, avisa si `Warning` no es nulo y, al salir, **cierra el hilo de render antes** de `Game.Dispose()` y luego libera el solver de GPU. El parche `historia-029e-game.patch` queda sustituido y borrado.
- **Fallo inicial** (`13414b7a`): `SessionWaterCreationTests` → 2 «NotImplementedException» de `SessionCreation.PortsOf`. **Verde** (`0509a992`): rápidas 7622 + 1303.
- **Con ventana** (Godot 4.7.2 consola, escena temporal vacía borrada después, tiempo máximo y Godot cerrado siempre): Forward+ en RTX 4070 → `session: creating, seed 'development'` → `created and paused at step 0` → `released` (`--quit-after 2400`, salida 0), sin errores ni aviso; `gl_compatibility` → `created and paused at step 0` y `WARNING: water: on the processor: The water needs a GPU with compute shaders (Vulkan or Direct3D 12)…` con el `OS.Alert` modal (cortado a los 120 s).

## Medidas (CA-HID029e-5, 2026-12-14)
Caso `measure-step`: pasos llamados desde un hilo de trabajo por `RenderThreadWaterSolver` (`BeginStep`, `Advance` de todos los subpasos, `WaitSummary`), con el modelo de hilos por defecto (el hilo de render es el principal).

| Mapa | Subpasos | ms por paso | Llamadas y fotogramas por paso |
|---|---|---|---|
| Rotura de presa, 32 × 32 | 224 | 13,3–13,9 | 3 llamadas, 3,0–3,3 fotogramas |
| Embalse de 30 m, 4 km (2000 × 2000) | 865 | 1073–1263 | 3 llamadas, 3 fotogramas |
| (029c, directo en el hilo principal) embalse de 30 m | 865 | 1425 | — |

- **Frente a los 4 ms por fotograma: no cabe.** `Advance` corre todos los subpasos de un paso en una sola llamada al hilo de render: el fotograma que la ejecuta se para lo que tarde el paso (más de 1 s en el embalse). El despachador no añade coste de GPU, pero sí latencia: cada llamada espera al siguiente fotograma, así que un paso cuesta 3 fotogramas como mínimo y la velocidad máxima queda en unos fps/3 pasos por segundo (~20 a 60 fps).
- Para acercarse a los 4 ms haría falta que la simulación pida los subpasos en tramos (`Advance(maxSubsteps)` ya lo admite) con un presupuesto por fotograma, y juntar las llamadas de un paso: es de `WaterSimulation` (Simulation), fuera de esta historia. Ver la revisión.

## Evidencias
**Tipo**: Integración · **Exigido**: el arnés con ventana, con su salida anotada, y captura de la partida con el agua de GPU.
**Fallo inicial** (commit `6842f5f1`, firmas que lanzan `NotImplementedException`): `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case render-thread,game-ports,invalid-in-game,measure-step` → los 4 «FAIL - NotImplementedException»; `--rendering-method gl_compatibility -- --case no-compute-game` → «FAIL - NotImplementedException».
**Verde final** (commit `47edcd3b`): los 5 casos en PASS (`no-compute-game` con `gl_compatibility`); los 43 casos anteriores del arnés, en PASS en una sola ejecución con el `GpuHarness` nuevo. Build sin warnings; `dotnet format` limpio; rápidas 7344 + 1303 en verde.
**Captura**: no aplica todavía: `Game` no dibuja el agua (039). El montaje se verificó con ventana por la salida (ver «Montaje en `Game`»).

## Dependencias
- Depende de: historia-029c-solver-de-gpu-lecturas.md (y por ella 029b, 029d, 029); montaje 018
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: la simulación no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A hasta 039.)
- [x] /revisar-codigo aprobado (con sugerencias).

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: GpuRenderThread.cs, RenderThreadWaterSolver.cs, GpuWaterPort.cs, GameCases.cs, GpuHarness.cs (revisión ligera de la propia sesión r124-gpu)
ADR-0001 M1 (todo el `RenderingDevice` en el hilo de render) y ADR-0029 D7 (el solver entra por el puerto): cumple. TDD: casos (`6842f5f1`) antes que la implementación (`47edcd3b`). `GpuWaterSolver` no cambia.
1. **Bloqueo mutuo con el hilo principal.** Con el modelo por defecto, el hilo de render es el principal: si el principal espera al hilo de simulación (`HashState`, `RunBetweenSteps`, `Dispose` del runner, un guardado) mientras un paso espera al hilo de render, ninguno sigue. — Consecuencia: el juego se cuelga en cuanto `Game` tenga reloj o guardado con el agua en GPU. — Propuesta: deuda (disparador: la historia que haga avanzar la partida en `Game`): esas esperas no se hacen desde el principal, o se cierra `GpuRenderThread` antes (como hace el parche al salir).
2. **Un paso para el fotograma entero y cuesta 3 fotogramas.** Ver «Medidas». — Consecuencia: tirones de más de 1 s con agua profunda y velocidad máxima ~fps/3. — Propuesta: historia de hidrología: `WaterSimulation` avanza los subpasos en tramos con presupuesto por fotograma y el solver junta en una llamada lo de un paso; medir con el arnés.
3. `GpuWaterPort.Dispose`: si liberar un solver lanza (hilo cerrado con hilo de render propio), los demás no se liberan. Hoy una partida hace un solver. — Consecuencia: recursos de GPU sin liberar al salir, solo con el modelo multihilo. — Propuesta: deuda menor (disparador: más de un solver por partida o el modelo multihilo).
4. D80 (calcular con la gemela sin GPU) contradice ADR-0001 D2 («negarse»). — Consecuencia: el ADR no dice lo que hace el código. — Propuesta: nota en ADR-0001 (principal).

Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SessionCreation.cs, GpuWaterPort.cs, HostedGame.cs, SessionHost.cs, TheGrass.Game.csproj, ArchitectureTests.cs (montaje D91; revisión ligera de la propia sesión)
ADR-0029 D1 (nota D91): `Game` solo aporta el solver de agua y la raíz sigue montando. TDD: `13414b7a` antes que `0509a992`.
5. La entrada es solo de `NewGameRequest`: cuando `Game` cargue partidas, la carga (`SessionLoad`, que recibe `SessionRequest`) no tendrá el solver de GPU. — Consecuencia: una partida cargada en `Game` calcularía el agua con la gemela. — Propuesta: deuda (disparador: la historia que ponga la carga en `Game`): la misma entrada estrecha en la petición de carga.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
