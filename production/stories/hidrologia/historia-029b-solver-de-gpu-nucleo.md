# Historia 029b: Solver de GPU: núcleo de superficie, activación y salida del río

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L (revisada el 2026-12-13 tras sacar las entradas a la 029d; sigue siendo L por activación, salida y acarreo)
> **Rama**: sesion/r124-gpu (sobre la 029, la 029d y montaje 018, aparcada por D66)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/WaterGpu/`, el mismo de la 029).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: criterios de validación de ADR-0001 (necesitan Godot con ventana); revisión previa `production/informes/revisiones/gpu-equivalencia-2026-12-13.md` (E2, E3, E4, B3, I1, I4, I5, M1, M2)
**Requisitos**: TR-agua-003, TR-agua-014
**ADR**: ADR-0001 — Método del agua (aprobado), D2, D4, D11, D13, D14 y «Criterios de validación»
**Resumen del ADR**: núcleo fusionado; misma aritmética entera que la gemela; entre GPU y gemela hay tolerancia en la dinámica, nunca en las cuentas enteras.
**Versión del ADR**: 2026-11-29 (con sus notas)
**Decisiones**: D19, D20, D30 del 2026-12-12; D40 (acarreo entero), D41 (64 bits emulados) y D42 (trozos de salida siempre calculados; IoU por caso)
**Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice`, `compute` GLSL (verificar con Context7 en 4.7.2 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada cambio del núcleo, a la vez en gemela y GPU.
- Prohibido: leer `data/`, decidir subpasos, ordenar entradas.
- Límite: 4 ms de GPU por fotograma a 60 fps.

## Criterios de aceptación
- [x] CA-HID029b-1 (tolerancia, M2): GPU frente a gemela en los casos de las historias 004, 006 y 013, con los umbrales de ADR-0001 por caso: IoU ≥ 0,997 en hidrograma y lluvia; IoU ≥ 0,99 con obstáculo activo; el transitorio tras retirar un obstáculo se anota sin umbral. Canales: los del hidrograma. — `twin-004` (presa P1 y lámina irregular), `twin-006` (lluvia y fuentes en el cauce), `twin-013` (hidrograma con muro entre los pasos 30 y 50); IoU de lo mojado > 5 cm: 1,00000 en todos (ver «Decisiones propias»)
- [x] CA-HID029b-2 (E3): mismo hash en dos ejecuciones y con el paso repartido. — `hash-repeat`, `hash-split-step` (estado bit a bit en cada paso)
- [x] CA-HID029b-3 (E3): guardar a mitad, cargar y continuar da el mismo hash que no parar. — `save-load-continue`
- [x] CA-HID029b-4 (E4): las dos celdas de una cara usan el mismo entero: una sola función con los argumentos orientados como en `SurfaceFlux.Move` (`from` = oeste o norte siempre) y el cálculo marcado `precise`. Balance de agua exacto, sin una unidad de diferencia, tras ≥ 10⁵ pasos en un mapa rugoso (plantilla: sonda P1). Si no se puede garantizar, núcleo en dos pasadas como la gemela. — núcleo en dos pasadas (caras, después movimientos); `balance-p1`: 10⁵ pasos de 8 subpasos, 5.120.000 unidades exactas y todo resto < 2³⁰
- [x] CA-HID029b-5 (I1, D40): el resto por cara se actualiza con el acarreo entero de la historia 043 (CA-HID043-1): solo la fracción pasa a 2⁻³⁰ y se suma al resto en `int32`; el resto nunca pasa por `float`. Un caso del arnés da la misma tupla (unidades, resto) que la función de la gemela para las fronteras de CA-HID043-2. — `carry-frontiers` (las fronteras de `FaceCarryTests` que caben en un `float` y 2.000 al azar, contra `FaceCarry.Apply` llamada por reflexión)
- [x] CA-HID029b-6 (D20): el resto por cara va en el mismo entero de coma fija de 2⁻³⁰ que en la gemela; lo exportado por un solver se carga en el otro sin conversión y el estado vuelve idéntico. — `save-load-continue` (lo exportado por la GPU a mitad, cargado en la gemela) y los casos de la 029
- [x] CA-HID029b-7 (B3, salida del río): las celdas de salida llegan marcadas con la entrada de cada paso y se vacían **después** de aplicar los movimientos de cada subpaso. Lo que sale se acumula en dos palabras de 32 bits por celda de salida, escritas solo por su celda, y la CPU las suma al leer. En el caso de la 013, en cada paso de la GPU se cumple exacto el balance entero de CA-HID029d-2 con la salida restada: total final = total inicial + aportes + río + lluvia − extracciones servidas − `OutflowUnits`. (Frente a la gemela, `OutflowUnits` solo se exige idéntico cuando no se mueve agua: CA-HID029b-8; con movimiento entra en la tolerancia del criterio 1.) — `outflow-013` (80 pasos, 2.399.441 unidades salen) y el balance de cada paso en `twin-*`
- [x] CA-HID029b-8 (B3, D42): los trozos con celdas de salida se calculan siempre, como los de cualquier entrada. Una película sobre una celda de salida, en un trozo que sin ella estaría apagado, sale y se cuenta una sola vez, y `OutflowUnits` y el estado exportado son idénticos en la GPU y en la gemela (caso de CA-HID040-7). — `outlet-film` (con activación y calculando todo)
- [x] CA-HID029b-9 (I4): en las sondas P1 y P5, el hash por paso calculando todos los trozos es el mismo que con activación (equivalente de CA-HID040-2 en la GPU). — `activation-p1` (periodos 4 y 8), `activation-p5` (400 pasos); los dos comprueban que algún trozo se apagó
- [x] CA-HID029b-10 (D19): un trozo con solo películas no se calcula (umbral `lamina_minima` en unidades, el de la 040, recibido en los coeficientes); conserva su agua y deja a cero caudal y resto en las dos copias. — `films-off` (dos pasos de un subpaso: lee las dos copias; igual a la gemela)
- [x] CA-HID029b-11 (B1): `src/WaterGpu` no contiene ninguna constante del núcleo: el sombreador recibe de `WaterKernelCoefficients` (042) todos los coeficientes del paso. Lo comprueba una búsqueda en la revisión de código y un caso del arnés que cambia `lamina_minima` y la rugosidad y sigue igual a la gemela. — `coefficients-change`; búsqueda en la revisión: solo constantes matemáticas (1/3, 0,5, 2 de la raíz cúbica, las de la gemela)
- ~~CA-HID029b-12~~ (antes CA-HID029-6): `Game` inyecta el solver de GPU por `SessionPorts`, desde el hilo de render. — **Movido el 2026-12-14 a la historia 029e (`historia-029e-solver-de-gpu-en-game.md`) por la decisión D69 del usuario**: una historia propia posterior a la 029c.

## Notas de implementación
- **Reglas de activación (I4)**, copiadas de `ActiveChunks` y `CpuWaterSolver`; la GPU decide sin leer de vuelta y sin despacho indirecto:
  1. Candidatos: solo los trozos activos del tramo anterior con agua por encima del umbral, más los de las entradas y las salidas, estos solo en el subpaso 0.
  2. Vecindad 3 × 3.
  3. Refresco por el índice del subpaso dentro del paso, y siempre en el 0.
  4. Tras `Load`, todos activos hasta el primer refresco, las dos copias escritas y nada heredado del estado anterior.
  5. Al apagar, caudal y resto a cero en las dos copias (D19).
  6. Un periodo de activación mayor que el lado del trozo se rechaza al construir, con el mismo error que la gemela.
- **Reglas del sombreador (I5)**:
  - Diferencias de cota y de superficie en entero antes de pasar a `float`, como `SurfaceFlux.Move`: la superficie absoluta (fondo × 4 + agua) no cabe en los 24 bits de un `float`.
  - La comparación con `lamina_minima` en unidades enteras.
  - Cara seca o tope del donante: resto a 0; en la cara seca, caudal a 0, como `Move` y `Transport`.
  - El fondo en `int32` con el límite de CA-HID029-4.
- **Subpasos pares (M1)**: no se redondean. La gemela intercambia las dos copias con cualquier número de subpasos; la GPU lo hace con dos juegos de enlaces. Solo si la medida lo exige, y con decisión del usuario, se toca el planificador (cambiaría el hash de la gemela).
- Un despacho fallido o un dispositivo perdido deja el solver inválido hasta `Load`, como la gemela (historia 041). `[PREGUNTA: aplicada la recomendada: qué hace la partida (recargar el último guardado o exportación) lo decide la historia que monte el solver en Game]`
- La salida del río se vacía por subpaso hasta unos 865 subpasos por paso: el acumulado de dos palabras (D41) no desborda en un paso.

## Fuera de alcance
- Entradas del paso (029d). Lecturas asíncronas, resumen y valores inválidos (029c). Núcleo de humedad (039).

## Archivos
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuWaterBuffers.cs
- src/WaterGpu/water_step.glsl (nuevo)
- src/WaterGpu/GpuWaterCore.cs (nuevo; en lugar de `GpuChunkActivation.cs`: la activación vive en el sombreador y esta clase despacha todo el subpaso)
- src/WaterGpu/GpuCompute.cs (nuevo, refactor: compilar, enlazar y despachar, compartido con las fuentes)
- src/WaterGpu/GpuWaterSources.cs (recibe la copia actual del agua; usa `GpuCompute`)
- Sin tocar, por el límite (serían el 7.º en adelante): src/Game/HostedGame.cs, src/Game/SessionHost.cs, src/Game/TheGrass.Game.csproj
- Test: tests/WaterGpu.Harness/CoreValley.cs, CoreCases.cs, ActivationCases.cs (nuevos); GpuHarness.cs; SourceCases.cs (avanza el paso antes de exportar)

## Casos de prueba
Casos del arnés: `twin-004`, `twin-006`, `twin-013`, `hash-repeat`, `hash-split-step`, `save-load-continue`, `balance-p1`, `carry-frontiers`, `outflow-013`, `outlet-film`, `activation-p1`, `activation-p5`, `films-off`, `coefficients-change` y, añadidos, `activation-period` (regla 6) y `mid-step` (paso a medias, como la gemela).

## Evidencias
**Tipo**: Integración · **Exigido**: el arnés con ventana, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story): `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case <los 16 casos>` (con ventana), test `ab963b26` con el solver solo con firmas (`ReadOutflow`, `ActiveChunkList`, `ProbeCarry`, `ComputeEveryChunk`):
```
case twin-004 … mid-step (14 casos): FAIL - NotImplementedException: The GPU runs no substep yet: that is hydrology 029b and 029c.
case activation-period: FAIL - a period beyond the chunk: the GPU throws nothing, the twin ArgumentException
exit=1
```
**Verde final** (lo rellena /dev-story): el mismo comando, una ejecución con los 16 casos de la 029b y los de la 029 y la 029d, tras el feat `3b6ebac2`:
```
dam break / uneven sheet: lowest IoU above 5 cm 1,00000; data: above the films 1,00000, volume gap 0
rain and sources: lowest IoU above 5 cm 1,00000; data: above the films 0,61731, volume gap 7,25E-005
river: lowest IoU above 5 cm 1,00000 (obstacle and transient included); data: above the films 0,63077, volume gap 3,33E-005
coefficients: lowest IoU above 5 cm 1,00000; data: above the films 0,92857, volume gap 0
outflow-013: 2399441 units left through the outlets
balance-p1: 100000 steps of 8 substeps, 5120000 units kept
case (los 16 de la 029b, los 9 de la 029d y los 4 de la 029): PASS
exit=0
```
`no-compute` (con `--rendering-method gl_compatibility`): PASS. Sin errores ni avisos de Godot (ningún RID sin liberar). `dotnet build` sin warnings; `dotnet format --verify-no-changes` OK en `WaterGpu` y en el arnés; `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8626 pasan, 0 fallan. No cambia `Simulation` ni `data/`: sin lentas ni soak.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` **IoU de lo mojado por encima de 5 cm**, la medida con que se tomaron los umbrales de ADR-0001 (`spike-agua-gpu-multirresolucion`, S-7 P5: «IoU > 5 cm»). Por encima de la película, el `float` de la GPU y el `double` de la gemela difieren en una unidad en el borde de cada lámina (8/9, 5/4): en recesiones de lámina fina esa IoU baja a 0,62 con el volumen igual a 7e-5 de lo entrado. Se anota como dato, sin umbral.
- **Núcleo en dos pasadas** (caras y movimientos), la alternativa de CA-HID029b-4: el entero de cada cara lo escribe su celda dueña y lo leen las dos, así que el balance es exacto por construcción. Es una desviación menor de «núcleo fusionado» (ADR-0001 D2); su coste está sin medir.
- La activación va en el sombreador con dos palabras por trozo: el estado (`ACTIVE` o `STILLED` desde el refresco que lo apaga) y las marcas (`HOLDS`, con `atomicOr` por celda). Pasadas: `reset`, `holds`, `activate` y `still`, solo en los subpasos de refresco. Las entradas de cada paso llegan como una máscara por trozo (las del subpaso 0, todas si llueve, y las salidas para cada refresco).
- Al apagar un trozo, el caudal y el resto se ponen a cero también en la copia que se lee, como hace `StillCell` de la gemela con `_current`: los vecinos activos leen su caudal en `neighbour_flow`.
- Todos los subpasos de una llamada a `Advance` van en un solo `compute list`, con dos `uniform set` del estado que se alternan (M1: los subpasos no se redondean a pares).
- Las salidas se suben sin repetir (`Distinct`) y acumulan cada una en dos palabras. Sus búferes y los del paso solo crecen; los de las fuentes (029d) siguen creándose en cada paso (sugerencia 1).
- `ProbeCarry` (pase 7 del sombreador) y `ReadOutflow`/`ActiveChunkList` son `internal`, solo para el arnés. El caso `carry-frontiers` llama a `FaceCarry.Apply` de la gemela por reflexión (es `internal` en `Simulation`).
- Resueltas las deudas del «Pendiente» de la 029d y de la 029: ediciones de cota (en `BeginStep`, validadas antes de cambiar nada), trozos que despiertan las entradas, paso a medias rechazado en `BeginStep` y `ExportState` (`InvalidOperationException`, como la gemela), búferes reutilizables en el núcleo y `Dispose` idempotente. Sigue abierta la salvedad M1 (hilo de render), que es CA-HID029b-12.

## Bloqueos
- Resuelto por D69 (2026-12-14): CA-HID029b-12 pasa a la historia 029e. Lo que sigue es el análisis que la motivó.
- **CA-HID029b-12 (conexión con `Game`).** El núcleo ocupa 6 archivos de `src/` (`GpuWaterSolver`, `GpuWaterBuffers`, `GpuWaterSources`, `GpuWaterCore`, `GpuCompute`, `water_step.glsl`). Conectarlo pide `src/Game/HostedGame.cs`, `SessionHost.cs` y el csproj de `Game` (la referencia a `WaterGpu`), y además enviar las llamadas al `RenderingDevice` al hilo de render (`RenderingServer.CallOnRenderThread`), que vuelve a tocar `WaterGpu`. Serían 9 o más. Además, la partida no podría usarlo todavía: `TryTakeSummary`/`WaitSummary` (029c) lanzan `NotImplementedException`. Propuesta: una historia de montaje propia tras la 029c (`HostedGame`, `SessionHost`, csproj y un despachador al hilo de render en `WaterGpu`), o mover el criterio a la 029c.

## Desviaciones
- La rama es `sesion/r124-gpu` (sobre la 029, la 029d y montaje 018, aparcada por D66). Las dependencias 029d, 043, 040 y 041 no están `Hecha`.
- Archivos distintos de la lista: `GpuWaterCore.cs` en lugar de `GpuChunkActivation.cs`, y `GpuCompute.cs` y `GpuWaterSources.cs` además (6 de 6).
- Casos añadidos: `activation-period` y `mid-step`. `SourceCases` avanza el paso antes de exportar, porque exportar a mitad de paso ya se rechaza.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: src/WaterGpu/*, tests/WaterGpu.Harness/CoreValley.cs, CoreCases.cs, ActivationCases.cs, SourceCases.cs, GpuHarness.cs
Comprobaciones: build sin warnings, format OK, 8626 rápidas en verde, arnés 29 + 1 casos PASS · ADRs: COMPLIANT (ADR-0001 D2 despacho directo, D4/D41 solo enteros en agua, unidades, resto y salida; MINOR DEVIATION: dos pasadas en vez de núcleo fusionado, admitida por CA-HID029b-4) · TDD: test `ab963b26` → refactor `53ef1f1f` → test `a02a9b8d` → feat `3b6ebac2`.
1. Las fuentes (029d) siguen creando 8 búferes y un `uniform set` en cada paso. — Consecuencia: asignaciones en el dispositivo principal en cada paso del agua. — Propuesta: deuda (disparador: medición del presupuesto de 4 ms o historia 029c): búferes que solo crecen, como los del núcleo.
2. Una edición de cota, o el agua que crece con las entradas, puede hacer que fondo × 4 + agua pase de 32 bits en la GPU sin marca (`Load` lo rechaza, `BeginStep` no). — Consecuencia: superficie envuelta y caudal absurdo en una celda, solo con cotas o láminas cercanas a 53 km. — Propuesta: deuda (disparador: historia 029c, la de los valores inválidos): marcarlo como el desbordamiento de las fuentes.
3. El pase 7 (`probe_carry`) del sombreador solo lo usa el arnés. — Consecuencia: código de prueba en el sombreador de producción (una rama del `switch` que nunca se despacha en el juego). — Propuesta: aceptado; el arnés solo puede probar el acarreo de la GPU así, y lo documenta el propio sombreador.
4. Coste del núcleo en dos pasadas y de las pasadas de activación, sin medir frente a los 4 ms por fotograma. — Propuesta: medir (con el arnés ampliado o el perfil de Godot) al conectar con `Game`.

## Dependencias
- Depende de: historia-029d-solver-de-gpu-entradas.md (y por ella 029 y 042); historia-043-acarreo-entero-del-resto.md; historia-005-activacion-hilos-y-reparto.md; historia-013-entrada-y-salida-por-los-bordes.md; historia-040-peliculas-sin-movimiento.md; historia-041-fallo-a-mitad-de-paso.md
- Desbloquea: historia 029c de esta épica (y, tras ella, la 029e)

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia `Simulation`; sin soak, por el prompt.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Nada visible.)
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS, en la propia sesión).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
