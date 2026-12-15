# Historia 024: Puente de la lámina del solver de GPU al render

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: En curso (permiso del usuario: D123, 2026-12-15; sesión r191-puente-agua)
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
- [ ] CA-H024-1: GIVEN un estado cargado en el solver WHEN se refresca la superficie THEN la textura, leída por el arnés, da en cada celda la cota de la superficie (cama más agua) con un error ≤ 1 mm y la profundidad con un error ≤ 0,1 mm respecto a `ExportState` y la cama.
- [ ] CA-H024-2: lo mismo tras un número par y otro impar de subpasos (las dos copias), a mitad de un paso, tras una edición de la cama y tras un `Load`.
- [ ] CA-H024-3: refrescar no cambia el agua: `ExportState` y los resúmenes son iguales bit a bit con un refresco entre cada dos subpasos y sin ninguno.
- [ ] CA-H024-4: sin cambios desde el último refresco no se despacha nada (en pausa el coste es 0); varios pasos en un fotograma dan un solo despacho.
- [ ] CA-H024-5: en un camino normal no hay ninguna lectura de GPU a CPU, y todas las llamadas al dispositivo se hacen en el hilo de render (como el caso `render-thread` de hidrología 029e).
- [ ] CA-H024-6: medida anotada en la ficha: ms de GPU del refresco a 4 km (2000 × 2000) y memoria de la textura. Límite: ≤ 1 ms. `[PREGUNTA: aplicada la recomendada: 1 ms como tope propio del pintado dentro de los 4 ms del agua; S-4 midió 0,2 con la cuarta parte de texeles]`
- [ ] CA-H024-7: al salir y al descartar una partida no hay errores de RID ni llamadas pendientes (casos de salida de hidrología 045 en verde).
- [ ] CA-H024-8: sin GPU capaz de calcular el agua (la gemela, D80), el puerto no ofrece superficie (nulo) y nada falla.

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
- src/WaterGpu/GpuWaterBuffers.cs (acceso de lectura a las dos copias y a la cama)
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuWaterPort.cs
- src/Game/SessionHost.cs
- Test: tests/WaterGpu.Harness/SurfaceCases.cs (nuevo) y tests/WaterGpu.Harness/GpuHarness.cs

6 archivos de 6, sin contar los de test.

## Casos de prueba
Casos del arnés: `surface-values`, `surface-mid-step`, `surface-read-only`, `surface-idle`, `surface-thread`, `surface-no-compute`, `measure-surface`.

## Evidencias
**Tipo**: Integración · **Exigido**: los casos del arnés escritos antes que la implementación y en verde, con su salida anotada, y la medida de CA-H024-6.
**Fallo inicial** (solo firmas: `GpuWaterSurface`, `WaterSurfaceTexture`, `GpuWaterSolver.Surface` y `ReadWater`, `GpuWaterPort.Surface` y `RefreshSurface`): `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case surface-values,surface-mid-step,surface-read-only,surface-idle,surface-released,surface-thread,measure-surface` (con ventana) y `--rendering-method gl_compatibility -- --case surface-no-compute`: los 8 casos «FAIL - NotImplementedException: The method or operation is not implemented.», salida 1.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-029e-solver-de-gpu-en-game.md y production/stories/hidrologia/historia-045-cierre-con-el-agua-de-la-gpu.md (implementadas)
- Comparte `src/WaterGpu/` con hidrología 039 (humedad en GPU) y con quien resuelva TD-485, y `SessionHost.cs` con render 019 y herramientas-de-trazado 018 si lo tocan: en serie.
- Desbloquea: historia 026 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: la simulación no cambia)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada se dibuja hasta la 026)
- [ ] /revisar-codigo aprobado.
