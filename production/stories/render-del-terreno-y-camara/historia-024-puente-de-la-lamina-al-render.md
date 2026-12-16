# Historia 024: Puente de la lámina del solver de GPU al render

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Modelo**: Opus, con revisión aparte (trabajo de GPU sobre los búferes del solver)
> **Rama**: sesion/r191-puente-agua
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-15

## Contexto
**Origen**: ninguna historia dibuja la superficie del agua; ADR-0017 la excluye («la superficie del agua (ADR-0001 y ADR-0010 D9)»). Esta da los datos, la 025 los parámetros y la 026 la dibuja.
**Condición previa: permiso del usuario** para escribir en `src/WaterGpu/` (carpeta existente, de hidrología) y en `src/Game/SessionHost.cs`.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Requisitos visuales («Lámina por paso, señales por día»)
**Pruebas**: criterios de aceptación de esta ficha, con el arnés `tests/WaterGpu.Harness` (necesita Godot con ventana)
**Requisitos**: TR-agua-006, TR-render-002
**ADR**: ADR-0010 (aprobado), D9; ADR-0001 (aprobado), D2, D13 punto 4 y salvedad M1
**Resumen del ADR**: el render lee las texturas del solver en el hilo principal, sin copia a la CPU y sin escribir en ellas; no se interpola; se acepta un desfase de hasta T pasos (1 a 1x, 4 a 50x).
**Versión del ADR**: ADR-0010 2026-12-01 · ADR-0001 2026-11-29 (con sus notas)
**Ensamblado**: WaterGpu y Game
**APIs de Godot**: `RenderingDevice.TextureCreate`, `RDTextureFormat`, `ComputeListDispatch`, `TextureIsFormatSupportedForUsage`, `TextureGetData` (solo el arnés), `CaptureTimestamp`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: dispositivo principal y despacho directo; todas las llamadas al `RenderingDevice`, en el hilo de render.
- Prohibido: leer `data/` o contener balance en `WaterGpu`; un segundo dispositivo; leer la lámina desde la CPU para dibujar; que `Game` espere a la simulación.
- Límite: 4 ms de GPU por fotograma para el agua entera (`gpu_budget_ms_per_frame`).

**Comprobado en el código (2026-12-15)**: el solver **no tiene texturas**, aunque los ADR hablen de «las texturas del solver». `GpuWaterBuffers` guarda dos copias del agua (`_water`, alternadas por `Swap`) y la cama (`_bed`) en búferes de almacenamiento de enteros de 32 bits, en unidades de lámina (`WaterKernelCoefficients.UnitDepthMetres`, 0,025 mm). `GpuWaterPort` crea el solver y `SessionHost` guarda el puerto.

**Comprobado en la documentación de Godot 4.7 (Context7, 2026-12-15)**:
- `Texture2DRD`: «allows you to use a 2D texture created directly on the RenderingDevice as a texture for materials, meshes, etc.» (propiedad `texture_rd_rid`). Es la vía para un material 3D.
- Un dispositivo local «cannot draw to the screen nor share data with the global RenderingDevice»: solo vale el principal, que es el que ya usa el solver.
- `buffer_copy` copia de búfer a búfer, `texture_copy` de textura a textura y `texture_update` recibe bytes de la CPU. No se ha encontrado una copia directa de búfer a textura: hace falta **un sombreador de cómputo que lea los búferes y escriba la textura** (`TEXTURE_USAGE_STORAGE_BIT`, con `TEXTURE_USAGE_SAMPLING_BIT` para leerla al dibujar).
- La demo oficial `compute/texture` hace lo mismo: cómputo en el dispositivo principal, textura propia y `Texture2DRD` en el material.

**No hace falta un spike**: S-4 (`docs/30-investigacion/spike-agua-render-paso-local.md`) ya usó este camino en Godot 4.7.2 mono, con el solver y el render en el mismo fotograma: un núcleo de pintado a una textura RGBA32F leída con `Texture2Drd`, **0,2 ms** de GPU a 4 km, con un texel por cada 2 × 2 celdas. Aquí hay un texel por celda (cuatro veces más): su coste está sin medir y lo mide CA-H024-6. El prototipo no se copia.

## Criterios de aceptación
- [x] CA-H024-1 (`surface-values`): GIVEN un estado cargado en el solver WHEN se refresca la superficie THEN la textura, leída por el arnés, da en cada celda la cota de la superficie (cama más agua) con un error ≤ 1 mm y la profundidad con un error ≤ 0,1 mm respecto a `ExportState` y la cama.
- [x] CA-H024-2 (`surface-mid-step`): lo mismo tras un número par y otro impar de subpasos (las dos copias), a mitad de un paso, tras una edición de la cama y tras un `Load`.
- [x] CA-H024-3 (`surface-read-only`): refrescar no cambia el agua: `ExportState` y los resúmenes son iguales bit a bit con un refresco entre cada dos subpasos y sin ninguno.
- [x] CA-H024-4 (`surface-idle`): sin cambios desde el último refresco no se despacha nada (en pausa el coste es 0); varios pasos en un fotograma dan un solo despacho.
- [x] CA-H024-5 (`surface-thread`; ninguna lectura síncrona: `GpuWaterSurface` no llama a ningún `Get…Data`): en un camino normal no hay ninguna lectura de GPU a CPU, y todas las llamadas al dispositivo se hacen en el hilo de render (como el caso `render-thread` de hidrología 029e).
- [x] CA-H024-6 (`measure-surface`; cifras en Evidencias): medida anotada en la ficha: ms de GPU del refresco a 4 km (2000 × 2000) y memoria de la textura. Límite: ≤ 1 ms. `[PREGUNTA: aplicada la recomendada: 1 ms como tope propio del pintado dentro de los 4 ms del agua; S-4 midió 0,2 con la cuarta parte de texeles]`
- [x] CA-H024-7 (`surface-released`, `owed-on-exit`, `closed-queues-nothing`, y 14 cierres con ventana): al salir y al descartar una partida no hay errores de RID ni llamadas pendientes (casos de salida de hidrología 045 en verde).
- [x] CA-H024-8 (`surface-no-compute`, `no-compute-game`): sin GPU capaz de calcular el agua (la gemela, D80), el puerto no ofrece superficie (nulo) y nada falla.

## Notas de implementación
- Clase nueva `GpuWaterSurface` (interna, con lo mínimo público para `Game`): la textura, el sombreador `water_surface.glsl`, su canal y dos conjuntos de uniformes, uno por copia del agua. Lee `_water[Current]` y `_bed`, declarados `readonly`.
- Contenido de la textura: R = cota de la superficie en metros, G = profundidad en metros, sin umbral (el umbral visible es de la 025 y la 026). La suma se hace en enteros y solo el resultado pasa a `float`.
- Formato: `R32G32Sfloat` (32 MB a 4 km; 128 MB a 8 km) si `TextureIsFormatSupportedForUsage` lo admite para almacenamiento y muestreo; si no, `R32G32B32A32Sfloat` (el doble; el formato de S-4). 16 bits no bastan para una cota de cientos de metros.
- `GpuCompute.UniformSet` solo admite búferes: el conjunto con la imagen lo crea la clase nueva.
- Quién refresca: `SessionHost`, una vez por fotograma desde `_Process`, por `GpuWaterPort`. Con el modelo de hilos por defecto, el hilo de render es el principal. No se refresca desde `Advance`: a 50x se pintaría varias veces por fotograma.
- `GpuWaterPort` expone el `Rid` de la textura y el tamaño de la rejilla; `Game` lo envuelve en un `Texture2Drd` (026). Al liberar, quien lo envuelve suelta el `Rid` antes de que se libere la textura. Una partida nueva trae otro `Rid`.
- `[PREGUNTA: aplicada la recomendada: las pautas de ADR-0001 y el manifiesto dicen que el adaptador «solo implementa IWaterSolver». Este puente vive en WaterGpu porque los búferes son internos, y lo ampara el propio D13 punto 4 («la vista puede leer las texturas del solver»). Se pide a la principal una nota en ADR-0001]`

## Lo que no se sabe
- Si el agua se verá continua. ADR-0010 D9 no interpola porque «la GPU la mueve por subpasos y ya se ve continua», pero hoy `Advance` corre todos los subpasos de un paso en una llamada (hidrología 029e; **TD-485**): a 1x el agua cambia a saltos, uno por paso. Esta historia no lo arregla; el puente ya admite pintar a mitad de paso (CA-H024-2).
- El coste con un texel por celda y el comportamiento en otra marca de GPU.

## Fuera de alcance
- Dibujar (026) y sus parámetros (025); caudal y dirección del flujo; capas Profundidad y Flujo (lectura asíncrona de ADR-0010 D9); repartir los subpasos (TD-485).

## Archivos
- src/WaterGpu/GpuWaterSurface.cs (nuevo)
- src/WaterGpu/water_surface.glsl (nuevo; el csproj ya incrusta `*.glsl`)
- src/WaterGpu/GpuWaterSolver.cs (crea la superficie, la marca al cambiar el estado y la libera la primera; `Surface` y `ReadWater` para el arnés)
- src/WaterGpu/GpuWaterPort.cs (`Surface` y `RefreshSurface`)
- src/Game/SessionHost.cs (un refresco por fotograma tras `Advance`)
- Test: tests/WaterGpu.Harness/SurfaceCases.cs (nuevo) y tests/WaterGpu.Harness/GpuHarness.cs (casos en hilo aparte de varias clases)

5 archivos de 6, sin contar los de test: `GpuWaterBuffers.cs` no hizo falta (`StateBindings` ya da cada copia del agua y la cama, como en `GpuWaterSummary`).

## Casos de prueba
Casos del arnés: `surface-values`, `surface-mid-step`, `surface-read-only`, `surface-idle`, `surface-thread`, `surface-no-compute`, `measure-surface`.

## Evidencias
**Tipo**: Integración · **Exigido**: los casos del arnés escritos antes que la implementación y en verde, con su salida anotada, y la medida de CA-H024-6.
**Fallo inicial** (solo firmas: `GpuWaterSurface`, `WaterSurfaceTexture`, `GpuWaterSolver.Surface` y `ReadWater`, `GpuWaterPort.Surface` y `RefreshSurface`): `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case surface-values,surface-mid-step,surface-read-only,surface-idle,surface-released,surface-thread,measure-surface` (con ventana) y `--rendering-method gl_compatibility -- --case surface-no-compute`: los 8 casos «FAIL - NotImplementedException: The method or operation is not implemented.», salida 1.
**Verde final** (`78f88795`, medida ampliada en `212c286e`): arnés `surface-values, surface-mid-step, surface-read-only, surface-idle, surface-released, render-thread, game-ports, invalid-in-game, summary-equals-twin, summary-served, sheet, late-readback, save-gpu-load-cpu, owed-on-exit, closed-queues-nothing, surface-thread, measure-surface` en PASS, salida 0; con `gl_compatibility`, `surface-no-compute, no-compute-game` en PASS. Rápidas: Presentation 1423 y Simulation 7981 en verde; lentas de `Hosting`: 5. Build sin warnings y `dotnet format` sin cambios (solución y arnés).
- **CA-H024-6, medida** (arnés, embalse de 4 km, 2000 × 2000, 865 subpasos por paso): refresco solo **0,146 ms** de GPU de mediana (p95 0,147; máx. 0,159; 120 fotogramas); justo después de un paso en el mismo fotograma, 0,088 (p95 0,134); repetido, 0,134 (p95 0,182). Textura `R32G32Sfloat`: **30,5 MiB** (32 MB). Dentro del 1 ms del criterio y del tope de 1,2 ms de D123.
- **En juego** (Godot con ventana, partida de 4 km a 1x; escena temporal borrada): mediana 0,20-0,25 ms por refresco, pero cerca del 40 % de los refrescos da 1,3-3,1 ms, en parejas, justo tras un fotograma con trabajo del solver. Una ventana vacía en esos mismos fotogramas da 0,00 ms: es la barrera del refresco esperando a que la GPU acabe el paso del fotograma anterior (todos los subpasos en una llamada, **TD-485**), no el pintado. No se cuenta contra el tope del refresco; queda para quien resuelva TD-485 medir el agua entera por fotograma.
- **Cierres con ventana** (`Godot_v4.7.2-stable_mono_win64.exe`, código final salvo dos medidas con sellos temporales en `SessionHost`, ya quitados): 14 de 14 limpios, salida 0, «session: released» y sin avisos de llamadas debidas: 1 durante la creación, 9 por `SceneTree.Quit` con pasos en marcha y 4 por la petición de cierre de la ventana. godot-mcp en modo `attach`: enlazado y captura tomada (ventana gris: nada se dibuja hasta la 026).
- **Decisiones propias**:
  - `[PREGUNTA: aplicada la recomendada: sin la variante R32G32B32A32Sfloat. El almacenamiento de R32G32Sfloat es obligatorio en Vulkan y en Direct3D 12; si `TextureIsFormatSupportedForUsage` lo negara, el solver sigue y no hay superficie (el agua no se dibuja, como sin GPU capaz). Así se evita compilar el sombreador con otro formato de imagen]`
  - Despacho en 2D, grupos de 8 × 8 (`water_surface.glsl`); la conversión a metros divide por 40 000 unidades por metro, sacadas de `WaterKernelCoefficients.UnitDepthMetres`.
  - `GpuWaterPort.Surface` y `RefreshSurface` usan la última partida hecha mientras no se libere; liberada, `Surface` es nulo.
  - La textura lleva también `CanCopyFromBit`, solo para que el arnés la lea.
- **Desviaciones**: ninguna sobre el alcance.

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: GpuWaterSurface, water_surface.glsl, GpuWaterSolver, GpuWaterPort, SessionHost
1. Si la textura no se puede crear (`InvalidOperationException`, p. ej. sin memoria de vídeo en un mapa de 8 km, 128 MB), falla el solver entero y la partida no se crea; el puerto solo recoge `NotSupportedException`. — Consecuencia: sin VRAM para la superficie, el jugador no puede jugar en vez de jugar sin agua visible. — Propuesta: deuda (disparador: mapas de 8 km o la 026 si decide que el agua sin superficie es aceptable).
2. Con un hilo de render propio (modelo de hilos no predeterminado), `RefreshSurface` desde `_Process` espera cada fotograma a que el hilo de render la ejecute. — Consecuencia: un tirón por fotograma si el proyecto cambia de modelo de hilos. — Propuesta: deuda (disparador: cambiar `rendering/driver/threads/thread_model`).

## Dependencias
- Depende de: production/stories/hidrologia/historia-029e-solver-de-gpu-en-game.md y production/stories/hidrologia/historia-045-cierre-con-el-agua-de-la-gpu.md (implementadas)
- Comparte `src/WaterGpu/` con hidrología 039 (humedad en GPU) y con quien resuelva TD-485, y `SessionHost.cs` con render 019 y herramientas-de-trazado 018 si lo tocan: en serie.
- Desbloquea: historia 026 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: la simulación no cambia)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada se dibuja hasta la 026)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
