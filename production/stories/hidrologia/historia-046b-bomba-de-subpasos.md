# Historia 046b: Repartir los subpasos del agua entre fotogramas (TD-485)

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Implementada (pendientes CA-HID046-8 completo y CA-HID046-9; antes 2026-12-24, sesión r759: 046a, 029e, 045, 024 y 026 están en `main`; 3 archivos de producción contados contra `9b27c417`). La sesión necesita lanzar Godot con ventana: los casos del arnés usan la GPU
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Modelo**: Opus, con revisión aparte (hilos y trabajo de GPU sobre el solver)
> **Rama**: sesion/r1394-hidrologia-046b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r769: recontados contra `main` `f39cc591`, siguen 3; `RenderThreadWaterSolver`, `WaterProcesses.cs:619` y `SessionHost._Process` como se describen)

## Contexto
Parte de la [046](historia-046-repartir-el-paso-del-agua-en-subpasos.md).
**Condición previa: permiso del usuario** (`src/WaterGpu/` y `src/Game/SessionHost.cs`, concedido en D123).
**Origen**: TD-485 (`production/informes/deuda-tecnica.md`): un paso de agua en GPU va entero en un fotograma y cuesta unos 3; con agua honda hay tirones de más de 1 s. En juego, cerca del 40 % de los refrescos de la superficie tarda 1,3–3,1 ms porque su barrera espera al paso del fotograma anterior (evidencias de render 024).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Requisitos visuales («Lámina por paso, señales por día»)
**Diseño técnico**: `docs/20-arquitectura/agua-nucleo.md` (borrador), §5 (mecánica del reparto y por qué el resultado es idéntico), §9 (publicación) y §10 (4 ms de GPU por fotograma)
**Requisitos**: TR-agua-006, TR-agua-007, TR-agua-009, TR-agua-013, TR-agua-022
**ADR**: ADR-0001 (aprobado), D5, D6, D14 y salvedad M1; ADR-0002 (aprobado), D7; ADR-0010 (aprobado), D9
**Resumen de los ADR**: el paso k puede correr en varios fotogramas sin cambiar su resultado; la simulación puede ir hasta R pasos por delante del agua y espera si el resumen k − R no ha llegado; todo lo que toca el `RenderingDevice` corre en el hilo de render; el agua visible se dibuja desde las texturas del solver, sin interpolar, porque se mueve por subpasos.
**Versión del ADR**: ADR-0001 2026-11-29 · ADR-0002 2026-11-30 · ADR-0010 2026-12-01 (con sus notas)
**Decisiones**: D123: tope propio de 1,2 ms para el refresco y la superficie, dentro de los 4 ms del agua.
**Ensamblado**: WaterGpu y Game. `src/Simulation` no cambia.
**APIs de Godot**: `RenderingServer.CallOnRenderThread`, `RenderingDevice.CaptureTimestamp`, `RenderingDevice.GetCapturedTimestampGpuTime`

**Comprobado en el código (2026-12-16)**:
- El reparto ya existe en el solver: `GpuWaterSolver.Advance(m)` corre como mucho m subpasos desde el índice en el que iba, y solo al acabar el último pide el resumen y la lámina (`FinishStep`). La gemela hace lo mismo (hidrología 005).
- Nadie lo usa: el proceso `water.step` llama a `water.Advance(int.MaxValue)` (`src/Simulation/Water/WaterProcesses.cs`) y `RenderThreadWaterSolver` lo pasa tal cual en una sola llamada al hilo de render.
- `SessionHost._Process` ya tiene el sitio por fotograma: `Clock.Frame()` y después `RefreshSurface()`.
- El hash y el guardado leen el agua con `WaterSimulation.Export()`, y `GpuWaterSolver.ExportState` rechaza un paso a medias.

**Lo que falla hoy** (`9b27c417`): `RenderThreadWaterSolver.cs:16` corre todo el `Advance` en una sola llamada al hilo de render, y `WaterProcesses.cs:619` se lo pide con `int.MaxValue`; `GpuWaterPort` no tiene bomba y `SessionHost.cs:53-61` solo llama a `Clock.Frame()` y `RefreshSurface()`. `solver_gpu_budget_ms_per_frame` (`water_view.jsonc:25`) se lee en `WaterViewBinding.cs:47` y nada lo usa: `SessionHost` se lo pasa a la bomba desde el contenido de la partida creada.

## Enfoque
- `RenderThreadWaterSolver` pasa a tener una cola FIFO de pasos: `BeginStep` y `Advance` anotan el trabajo y vuelven sin esperar al fotograma (`Advance` devuelve 0, así que `WaterProcesses` no cambia).
- `GpuWaterPort` gana una bomba que `SessionHost` llama una vez por fotograma, antes de `RefreshSurface`: ejecuta `Advance(m)` sobre la cabeza de la cola, con m calculado a partir del coste por subpaso medido con marcas de GPU en fotogramas anteriores y del presupuesto (`solver_gpu_budget_ms_per_frame`, 046a). Si un paso acaba y queda presupuesto, empieza el siguiente. Siempre corre al menos un subpaso si hay trabajo.
- El paso k + 1 (`BeginStep`, con sus ediciones y sus fuentes) no llega al solver hasta que el k ha corrido su último subpaso.
- `WaitSummary(k)` y `WaitSheet(k)` esperan, en el hilo de la simulación, a que la bomba termine el paso k; `ExportState` espera a que la cola esté vacía; `Load` la descarta. Ninguna de esas esperas ocurre en el hilo principal mientras el juego corre: si el hilo que espera es el de render, vacía la cola él mismo.
- En pausa la bomba sigue hasta vaciar la cola y después no despacha nada.
- Si la 034a o la 039b ya han entrado, la foto de H se espera igual que el resumen y la lámina.

## Determinismo
Repartir no cambia el hash: N se fija en `BeginStep` con el resumen k − R, las fuentes se aplican una vez, la activación va por el índice del subpaso dentro del paso y el resumen se calcula una vez tras el subpaso N − 1 (`agua-nucleo` §5). El presupuesto y el coste medido dependen del reloj, pero solo deciden **en qué fotograma** se envía cada despacho; no entran en la planificación, ni en el estado, ni en el paso en que se usa un resumen o una lámina. Lo prueba CA-HID046-1 bit a bit.

`[PREGUNTA: aplicada la recomendada: la igualdad bit a bit en la GPU está razonada en agua-nucleo §5 pero nunca medida (allí figura «sin medir todavía»). CA-HID046-1 va primero; si falla, por ejemplo por una barrera que falte entre dos listas de cómputo, se arregla dentro del solver o la historia para y consulta. No se acepta un hash distinto ni se relaja a una tolerancia.]`

## Criterios de aceptación
- [x] CA-HID046-1 (caso del arnés `split-equals-whole`): GIVEN el mismo estado inicial, las mismas entradas (río, lluvia, extracciones y una edición de la cama) y 32 pasos WHEN se corren enteros, de 1 en 1 subpaso, de 7 en 7 y con una secuencia irregular de m THEN `ExportState` es igual bit a bit, y también cada resumen y cada lámina pedida. Incluye pasos con N par e impar y un corte justo antes y justo después de un subpaso de activación.
- [x] CA-HID046-2 (`split-hash`): GIVEN una partida con agua en GPU, semilla fija, 200 pasos WHEN se corre con un presupuesto que obliga a partir todos los pasos y con uno que no parte ninguno THEN el hash del estado es igual en los pasos 1, R, R + 1 y 200.
- [x] CA-HID046-3 (`split-budget`): GIVEN un paso de N subpasos, un coste por subpaso inyectado c y un presupuesto B WHEN se bombea un fotograma THEN corren max(1, ⌊B / c⌋) subpasos o los que queden; con pasos cortos en cola, un fotograma acaba varios pasos sin pasar de B. Coste inyectado, sin depender de la GPU.
- [x] CA-HID046-4 (`split-order`): con tres pasos en cola, ningún `BeginStep(k + 1)` llega al solver antes del último subpaso de k; `WaitSummary(k)` y `WaitSheet(k)` pedidos con k a medias devuelven lo mismo que sin reparto y no lanzan «has not finished».
- [x] CA-HID046-5 (`split-save`): guardar con un paso a medias y otros en cola espera a la frontera y da el mismo estado que guardar sin reparto; cargar con trabajo en cola lo descarta y ningún subpaso viejo toca el estado cargado; una carga rechazada no cambia nada y la aceptada conserva las ediciones de cama de los pasos descartados (TD-489).
- [x] CA-HID046-6 (`split-failure`, `split-exit`): un fallo en un subpaso bombeado llega a la simulación en su siguiente llamada o espera (hidrología 041) y nadie se queda esperando; cerrar con trabajo en cola cancela las esperas y deja 0 llamadas debidas (los casos `owed-on-exit` y `closed-queues-nothing` de la 045 siguen en verde).
- [ ] CA-HID046-8 (medida, con ventana): partida de 4 km a 1080p, 1x, sin tormenta, misma semilla y mismos pasos, antes y después, con agua honda (la que hoy da tirones; anotar semilla y paso), al menos 600 fotogramas con pasos en marcha. Se anota, por fotograma, GPU del solver, del refresco y de la superficie por separado (marcas de `CaptureTimestamp`) y el tiempo de fotograma. Se cumple si: solver + refresco + superficie ≤ 4 ms en p99; refresco + superficie ≤ 1,2 ms en p99; y ningún fotograma con pasos en marcha pasa de 100 ms. `[PREGUNTA: aplicada la recomendada: 100 ms como tope de «sin tirones»; TD-485 solo cita los de más de 1 s]` Además se mide un paso con un embalse de 30 m a 4 km (subpasos, ms de GPU y velocidad real a 1x) contra el presupuesto de ADR-0001 (TD-490).
- [ ] CA-HID046-9 (visible): grabación del río a 1x reanudado, antes y después, revisada por el usuario: el agua se mueve dentro del paso en vez de saltar una vez por paso, y en pausa termina lo pendiente y se queda quieta.

## Archivos
- src/WaterGpu/RenderThreadWaterSolver.cs (cola de pasos, esperas y vaciados)
- src/WaterGpu/GpuWaterPort.cs (bomba por fotograma y coste por subpaso)
- src/WaterGpu/GpuWaterSolver.cs (carga que descarta el paso a medias y toma las ediciones de cama pendientes)
- src/WaterGpu/GpuWaterBed.cs (cambio de cama que se deshace si el agua cargada no cabe)
- src/WaterGpu/GpuRenderThread.cs (`Closed` y `ThrowIfClosed` internos, para las esperas)
- src/Game/SessionHost.cs (bomba una vez por fotograma, antes del refresco)
- Test: tests/WaterGpu.Harness/SplitCases.cs (nuevo), tests/WaterGpu.Harness/GpuHarness.cs, tests/Simulation.Tests/Architecture/size-baseline.txt

## Fuera de alcance
- El dato y su binding (046a, con CA-HID046-7).
- El presupuesto de tormenta (`storm_gpu_budget_ms_per_frame`, 10 ms). `[PREGUNTA: aplicada la recomendada: se usa el mismo presupuesto también con tormenta, más lento pero sin tirones; subirlo en tormenta es de la historia que publique la tormenta a Game]`
- Bajar el coste por subpaso, cambiar N, R o α.
- Interpolar la lámina (ADR-0010 D9 lo excluye) y el aspecto del agua (render 026 y la pasada de arte).
- El núcleo de humedad en GPU (039a a 039c).
- El reparto en la gemela durante el juego sin GPU capaz (D80).

## Casos de prueba
Casos del arnés (necesita Godot con ventana): `split-equals-whole`, `split-hash`, `split-budget`, `split-order`, `split-save`, `split-failure`, `split-exit`. Regresión: `render-thread`, `game-ports`, `summary-equals-twin`, `summary-served`, `sheet`, `late-readback`, `save-gpu-load-cpu`, `owed-on-exit`, `closed-queues-nothing` y los `surface-*` de render 024.

## Riesgos
- **Interbloqueo.** El hilo de la simulación pasa a esperar a una bomba que corre en el principal. Si el principal espera a la simulación (guardar, salir, descartar la partida, crear la partida) y la simulación espera un resumen, se cuelgan. Lo cubren CA-HID046-5 y 6.
- **El agua va más despacio en tiempo real.** Con 2,8 ms por fotograma, cuando los pasos no caben la simulación espera en k − R: se pierde tiempo real, no pasos (ADR-0002 D7). Un paso de tormenta del 100 % (126 ms de GPU) ocuparía unos 45 fotogramas. CA-HID046-8 anota también la velocidad real alcanzada.
- **Hash o guardado frecuentes anulan el reparto**, porque `Export()` espera a la cola vacía. Comprobar que `Game` no calcula el hash del agua en cada paso durante el juego.
- **La medida es ruidosa**: las marcas de GPU llegan con fotogramas de retraso y el reloj de la GPU varía con la carga (`agua-nucleo` §10). Una estimación baja del coste por subpaso se salta el presupuesto; la de partida debe ser prudente.
- **Más despachos por paso**: partir añade listas de cómputo y barreras (~30 % del pico ya son despachos, §10).
- **Resúmenes que llegan más tarde** en fotogramas: con R = 8 no deberían faltar, pero a 50x SP-7b midió que R pequeño pierde tiempo real.

## Evidencias
**Tipo**: Integración · **Exigido**: casos del arnés antes que la implementación, con su salida; medida de CA-HID046-8 antes y después; grabación de CA-HID046-9.
**Fallo inicial**: `Godot ... --path tests/WaterGpu.Harness -- --case split-...`, con `Pump`/`PumpFrame` vacíos y `Advance` corriendo entero:
```
case split-equals-whole: FAIL - 1 substeps a frame: 0 frames pumped: no step was split
case split-hash: FAIL - 0 frames pumped: no step was split
case split-budget: FAIL - steps of 10 at 1 ms with 2,8 ms ran 0,0,0,0,0,0
case split-order: FAIL - the solver was asked 'begin 1, run 3, begin 2, run 2, begin 3, run 1'
case split-save: FAIL - the save did not wait for the queue
case split-failure: FAIL - InvalidOperationException: A substep of the fake failed.
case split-exit: FAIL - the wait did not wait
```
Arreglos de la previa `r1396` (commit `test` anterior al `fix`):
```
case split-save: FAIL - after rejecting another grid: water 0 is 73024, expected 5; a load of too much water for the edited bed was not rejected; a load with queued edits: water 239 is 72, expected 73; a load with edits queued behind a failure: water 239 is 72, expected 73; an input the GPU cannot take was queued
```
**Verde final** (2027-01-02):
- Arnés con ventana, 23 casos en PASS: los 7 `split-*`, `render-thread`, `game-ports`, `invalid-in-game`, `summary-equals-twin`, `summary-served`, `sheet`, `late-readback`, `save-gpu-load-cpu`, `owed-on-exit`, `closed-queues-nothing` y los 6 `surface-*`.
- `dotnet build` sin avisos; `dotnet format --verify-no-changes` limpio.
- Rápidas: Presentation 4292/4292; Simulation 12870, con un solo fallo (límites de tamaño), arreglado en el commit `refactor`; después `Architecture` 673/673.
- Tras los arreglos de la previa `r1396`: 52 casos del arnés en PASS (los 7 `split-*`, contrato, cargas, canales y `surface-*`); rápidas de la solución sin fallos (Presentation 4292, Simulation 12871 y 1 omitida).

**Medida del arnés** (`measure-split`, embalse de 30 m a 4 km, presupuesto 2,8 ms, coste medido por la GPU; `measure-step` para el «antes»):
- Antes: 1095 ms de fotograma por paso (865 subpasos en una sola lista).
- Después: 1 o 2 subpasos por fotograma; bomba 1,09 ms de mediana y 2,0 a 3,1 ms de p99; fotograma 4,6 ms de mediana y 6 a 10 ms de p99. Un paso ocupa unos 830 a 860 fotogramas (unos 14 s a 60 fps): con ese embalse el agua va mucho más lenta que 1x (TD-490). Una pasada con otra sesión compilando dio p99 de 12,9 ms de GPU.
- Hay fotogramas sueltos de unos 500 ms también sin trabajo en la bomba (arnés): no son del juego ni del agua (ver CA-HID046-8).

**Juego a 1080p, 60 s a 1x, semilla `development`** (instrumentación temporal, sin commit; agua somera; antes y después):

| | mediana | p99 | máximo | fotogramas > 100 ms | paso alcanzado |
|---|---|---|---|---|---|
| Sin reparto | 4,6 ms | 12,5 ms | 149 ms | 33 | 79 |
| Con reparto | 4,6 ms | 5,8 ms | 150 ms | 31 | 79 |

**CA-HID046-8, pendiente:** falta el caso de agua honda dentro del juego, la GPU del refresco y de la superficie por separado y los 4 ms y 1,2 ms en p99. El tope de 100 ms no se cumple en el juego ni antes ni después (unos 150 ms cada 2 s). **Los parones no son del juego ni del agua** (previa `r1396`): salen en pausa, con la bomba a 0 subpasos y sin recolección de memoria, y un proyecto de Godot vacío da parones de unos 505 ms cada 1 a 4 s en esta máquina, con Vulkan, con D3D12 y sin sincronización vertical. Que los 150 ms del juego sean lo mismo es probable, no está probado. Queda por saber si es el controlador, el portátil con dos gráficas o la ventana sin escritorio visible; lo mira el usuario con la ventana delante. El tope de 100 ms se juzga descontándolos.
**CA-HID046-9, pendiente:** grabación y revisión del usuario.

**Decisiones propias** (`[PREGUNTA: aplicada la recomendada]`):
- El reparto es opcional en `GpuWaterPort` (`splitsSteps`); solo lo activa `SessionHost`.
- Coste por subpaso: una muestra más cara se toma entera y de una más barata, un cuarto. Hasta la primera, un subpaso por fotograma. Con los subpasos de activación (el doble de caros) suele quedarse en 1.
- `split-hash` usa el bucle real de `WaterSimulation` sobre el valle de 32 × 32, sin extracciones y con R = 4, no una partida completa.
- Una entrada que la GPU no admite se rechaza en el propio `BeginStep` y no entra en la cola (antes llegaba en la llamada siguiente): así las ediciones que conserva una carga siempre caben. Un fallo al ejecutar sí llega en la llamada siguiente.
- Tras un fallo, la cola se para pero se guarda hasta la carga, por sus ediciones de cama.

**Deuda:** TD-485 queda pagada. TD-490: medido aquí, sigue abierta. TD-535: su disparador (teclas de mods) no se da.

## Revisión de código
Autorrevisión de la sesión. Independiente: `production/informes/revisiones/previa-r1394-hidrologia-046b.md`, 2 hallazgos medios en `Load`, arreglados en la rama; falta el repaso del revisor.
- Hilos: solo el de render saca pasos de la cola y toca el solver; el resto espera con el cerrojo, y `Close` lo despierta (`split-exit`).
- Determinismo: `src/Simulation` no cambia; `split-equals-whole` y `split-hash` comparan bit a bit.
- Para el revisor: `RunBetweenSteps` u `HashState` pedidos desde el hilo principal mientras la simulación espera la bomba se bloquearían (ya ocurría con la espera al hilo de render; hoy `Game` no los llama).

## Dependencias
- Depende de: 046a; production/stories/render-del-terreno-y-camara/historia-026-superficie-del-agua.md (**lanzar tras la 026**: la medida incluye la superficie y la revisión visual la necesita dibujada), production/stories/render-del-terreno-y-camara/historia-024-puente-de-la-lamina-al-render.md (hecha), hidrología 029e y 045 (cola del hilo de render y cierre).
- Comparte `src/WaterGpu/` con hidrología 034a y 039a a 039c, y `src/Game/SessionHost.cs` con las historias de render y de herramientas que lo toquen: en serie.
- Paga: TD-485.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
