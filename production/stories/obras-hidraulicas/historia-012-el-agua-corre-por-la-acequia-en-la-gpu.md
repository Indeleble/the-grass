# Historia 012: El agua corre por la acequia en la GPU: el núcleo, con paridad y coste

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH3 (GPU)
> **Estado**: En curso (falta el coste con 2.000 acequias y la revisión de `godot-shaders-specialist`)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: sesion/r1128-agua-gpu
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1128: núcleo y paridad; coste sin cumplir)

## Contexto
**Origen**: lo mismo que la 009, en el solver del juego. ADR-0020, pauta: «todo cambio de estos núcleos debe hacerse a la vez en la gemela y en la GPU»; aquí va justo detrás y se mide contra ella. Historia de núcleo (criterios revisados por `qa-tester` antes de `Lista`) y de sombreadores: la revisa `godot-shaders-specialist` antes de `Implementada` `[PREGUNTA: aplicada la recomendada: los núcleos de cálculo `.glsl` cuentan como sombreadores para esa regla]`.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2 y 9; «Pendiente de arquitectura» (la medida sin acequias se repite en la historia).
**Pruebas**: CA-10 (en la GPU), CA-46.
**Requisitos**: TR-agua-015, TR-agua-016.
**ADR**: ADR-0020 (aprobado), D3, D4, D9 (tolerancia en la lámina, igualdad en lo entero) y «Criterios de validación» 1 y 8; nota de S-7d (TFx); ADR-0001 (aprobado), D11 y D13.
**Ensamblados**: WaterGpu · **APIs de Godot**: `RenderingDevice` (despachos ya en uso), GLSL de cálculo con `precise`

### Qué hay hoy (leído en el código, `cda6f72d`)
- `water_step.glsl`: `move_face` (`src/WaterGpu/water_step.glsl:152`) calcula una sola lámina por cara con `bed + water`.
- La 011 deja en `GpuWaterChannels` (`src/WaterGpu/GpuWaterChannels.cs`) las cabeceras, los registros y dos copias de caudal y resto, privados y sin enlazar; la 009 y la 010 dan la referencia en la gemela.
- **Formato de los registros** (`ChannelRecordFormat`, en `src/Simulation/Water/GpuChannelRecords.cs`; difiere de la letra de ADR-0020 D3, ver la decisión 1 de la 011):
  - Cabecera, 12 palabras por trozo: base; máscara (1–8); recuentos previos de 8 bits (9–10); marcas (11; bit 0, «tiene canales cerca»).
  - Superficie de la zanja en cm², partida: `(word0[0-9] << 9) | word3[18-26]`.
  - Hondo de la zanja bajo la cota de su celda, 22 bits en 0,1 mm: `word0[10-31]`.
  - Caras este y sur, `word1` y `word2`: ancho en cm (0–15) y solera (16–31); 0, sin fila.
  - `word3`: largo este (0–8) y sur (9–17) en cm; compuerta este y sur cerradas, bits 27 y 28.
  - Caudal y resto: hueco `registro × 2 + lado`, dos copias que se alternan con las del agua (`GpuWaterBuffers.Current`).
- **La fórmula de la gemela** (`ChannelFlux.Move`, en `src/Simulation/Water/ChannelFlux.cs`; `ChannelFluxTests` la comprueba cara a cara):
  - En una cara con canal que conduce, la lámina ocupa **lado − ancho** y el canal su ancho; en las demás, el lado entero.
  - Hay **dos restos** por cara, el de la lámina y el del canal. El cuarto del donante se aplica a la suma de los dos caudales y otra vez a la suma de los dos enteros; si estos se pasan, cede el canal y su resto queda a 0.
- **El arnés no compara hoy los caudales secos con la gemela**: la GPU los conserva y la gemela los pone a 0. Cinco casos de `ChannelCases` (`channel-flow-removed`, `-shut`, `-first-input`, `-first-input-shut` y `-moved`) llevan el resultado escrito.
- **Conjuntos que caducan**: `GpuWaterChannels.Grow` libera los búferes al crecer y Godot libera con ellos los conjuntos que los enlazan. Hoy nadie avisa. `GpuWaterSolver.StartOnTheGpu` llama a `_channels.Apply` antes que a `_core.BeginStep`: ahí se pueden rehacer.

## Criterios de aceptación
- [x] `water_step.glsl`: un trozo sin marca recorre el camino de hoy; uno marcado lee el registro de la celda, usa η (fondo + V / superficie de zanja, mismas operaciones enteras que `DitchLevel`) y suma el caudal de canal en las caras con fila (TFx sin bit «extendida»: solo enlaces E y S y sus entrantes). Test antes en el arnés (aserción que falla: el caso de la cadena recta de la 009 en la GPU deja la última celda seca). — `channel-water-tank`, `-wakes`, `-film-above`, `-film-below`
- [ ] Paridad con la gemela en el arnés (casos de la 009: recta 0°, 45°, arco de 5 m, con depósito y con el río del valle): IoU de celdas con agua ≥ 0,997 (`HydrographIoU`, `CoreCases.cs:20`), **balance igual a la unidad**, 0 celdas negativas, y bit a bit el agua entera por celda y el resto entero por cara `[PREGUNTA: aplicada la recomendada: los caudales `float32` con la tolerancia de D9, el resto de enteros igual]`. Dos ejecuciones del mismo caso en la GPU dan el mismo hash. Sin canales, el arnés de hoy sin cambios. — **Cumplido salvo el «bit a bit»** (ver «Paridad»): `channel-water-straight0`, `-straight45`, `-arcs5`, `-tank`, `-river`, `-shut`, `-repeat`
- [x] `GpuWaterChannels` da sus búferes y dice cuándo han cambiado; `GpuWaterSolver` se los pasa a `GpuWaterCore`, que enlaza los que declara `water_step.glsl` (los de la copia que se lee y la que se escribe) y rehace sus conjuntos cuando los búferes crecen. Test antes en el arnés: con agua en una acequia, un paso con acequias nuevas bastantes para que los búferes crezcan, y otro después; agua, caudal y resto iguales a los de la gemela y sin errores de Godot (aserción que falla: sin rehacer los conjuntos, el paso siguiente falla o difiere). — `channel-water-grow`
- [ ] (Partido en la 012a) `MaxChannelDepth` en el resumen de la GPU y el mismo N con los dos solvers. Aquí no se toca; la paridad del criterio 2 se mide con N fijado a mano hasta que la 012a esté.
- [ ] (Partido en la 012b) La lámina que lee la vista, `water_surface.glsl`. Aquí no se toca.
- [ ] Coste en la GPU frente al núcleo sin canales, a 4 km (criterio 1 de ADR-0020): sin acequias ≤ 5 % (se repite la medida de S-7d), con 200 ≤ 5 %, con 2.000 ≤ 10 % (CA-46). Se anota la máquina y si estaba libre; si no lo está, queda pendiente en reposo (punto 3 de «Revisión independiente antes de integrar»). — **NO CUMPLIDO** con 2.000 (ver «Coste»)
- [x] Los cinco casos de `ChannelCases` con el resultado escrito vuelven a compararse con la gemela, sin caudales en caras secas. — `channel-flow-removed`, `-shut`, `-first-input`, `-first-input-shut`, `-moved`
- [x] Mismo hash con el paso repartido en fotogramas (criterio 8). — `channel-water-repeat` (bit a bit, también con dos ejecuciones)

## Archivos
Producción: 4 (≤ 5). Con la lámina serían 6, por eso va en la 012b; el resumen y el N del planificador, en la 012a.
- src/WaterGpu/water_step.glsl
- src/WaterGpu/GpuWaterCore.cs (enlaces de los búferes de canal y conjuntos que se rehacen)
- src/WaterGpu/GpuWaterChannels.cs (dar los búferes y avisar de que han cambiado)
- src/WaterGpu/GpuWaterSolver.cs (pasarlos al núcleo)
Tests: `tests/WaterGpu.Harness/` (casos de canal en `CoreCases.cs` o en una clase nueva).

## Fuera de alcance
- La lámina para la vista (012b); `MaxChannelDepth` y el N (012a).
- Compuertas, conductos y el bit «extendida» (OH5, OH7); uniones con agua (OH11).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro.

## Qué cambia en el hash, la huella y el soak
El hash de la GPU con acequias (la gemela no cambia). Sin acequias, nada.

## Dependencias
- Depende de: 009, 011.
- Desbloquea: 012a y 012b (en serie: las dos tocan `GpuWaterSolver.cs`).

## Evidencias
**Tipo**: Integración · **Exigido**: arnés en verde; el test antes que la implementación; medidas o su pendiente; revisión de `godot-shaders-specialist`.
**Fallo inicial** (2026-12-29, commit `558133fae`, antes de implementar; `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case <casos>`, RTX 4070 Laptop):
```
channel-water-tank: FAIL - tank, step 1: IoU 0,99502 and 19274 units apart in a cell
channel-water-straight0: FAIL - straight 0°, step 1: IoU 1,00000 and 127 units apart in a cell
channel-water-river: FAIL - river, step 50: IoU 0,68627 and 3124 units apart in a cell
channel-water-film-above: FAIL - 21 units in a ditch: water did not move
channel-water-wakes: FAIL - a channel dug in a still chunk lets nothing out
channel-water-grow: FAIL - the step with the new ditches: IoU 0,97800 and 13101 units apart in a cell
channel-flow-removed: FAIL - channel flows: (130, 3204448256, -5678) (1), expected (130, 0, 0) (1)
```
`-film-below` y `-repeat` pasaban ya: son guardas. Comprobado aparte que sin rehacer los conjuntos al empezar el paso, `-grow` falla (741 unidades y `uniform_set is null`).
**Verde final** (2026-12-29):
```
Arnés de GPU                                   99 casos, 0 fallan (los 3 «no-compute» con gl_compatibility; sin channel-core-cost)
dotnet format (solución y arnés), build        sin avisos
dotnet test TheGrass.sln "Category!=Slow"      15343 pasan, 0 fallan, 1 omitido
```
No cambia `src/Simulation`, `src/ModApi`, `src/Content`, `data/` ni SimCli: no se repiten las lentas ni el hash con río.

### Paridad
- Balance exacto, sin celdas negativas, IoU 1,00000 sobre 5 cm y los mismos trozos activos en todos los casos.
- **Un paso desde el mismo estado** (cada 50 pasos, con los subpasos del caso): 0 unidades en las celdas y ≤ 1,1e-4 m²/s en el canal. La fórmula es la misma.
- **Tras cientos de pasos** la lámina deriva: recta, 45° y arcos, 5–8 unidades; depósito, 160; río, 140 (caudal de canal, 3,5e-2 m²/s). La gemela contra sí misma con una unidad añadida deriva igual o más (río 154, depósito 435).
- `[PREGUNTA: aplicada la recomendada: manda ADR-0020 D9 (tolerancia en la lámina; igualdad bit a bit solo en extracciones, traslados y servido). El «bit a bit el agua por celda y el resto por cara» del criterio 2 no se puede cumplir con float32 frente a double y no se exige]`
- `[PREGUNTA: aplicada la recomendada: «el río del valle» es un valle sintético de 64 × 64 con hidrograma y una acequia que sale del río; el del juego se verá al montar]`

### Coste (indicativo: otra sesión compilaba; repetir en reposo)
`channel-core-cost`, 2.048², todo el mapa con 20 cm, ms por subpaso, frente al núcleo anterior (`558133fae`), dos tandas alternas comparando la misma posición de la serie:

| Acequias de 100 caras | Antes | Ahora | Sobrecoste | Tope |
|---|---|---|---|---|
| 0 | 0,66–0,85 | 0,67–0,83 | ±1 % (una serie +5 %) | ≤ 5 % |
| 200 | 0,67–0,84 | 0,71–0,87 | +4 a +7 % | ≤ 5 % |
| 2.000 | 0,65–0,78 | 1,18–1,28 | **+60 a +75 %** | ≤ 10 % |

- El caso de 2.000 de aquí marca casi todos los trozos (en S-7d, 67 %, y dio +2,9 %).
- Desglose (sondas desechadas): una búsqueda de registro por celda, ≈ 0; las tres del camino con zanja, +10 a +13 %; el resto, la superficie de zanja (tres por hilo) y el caudal de canal. Atajar la división de `mul_div` no mejora nada.
- **Pendiente (historia propuesta, antes de integrar o con decisión del usuario):** optimizar el camino con zanja (p. ej. calcular cada superficie de zanja una vez, en un pase propio) y medir en reposo con la carga de S-7d.

**Decisiones propias** `[PREGUNTA: aplicada la recomendada]`:
1. Los búferes de canal van en el set 2; `GpuWaterChannels.Generation` avisa de que han cambiado.
2. Dos constantes nuevas en el bloque de coeficientes: unidades de agua por unidad de cota y lado de celda en cm.
3. Los trozos de las ediciones de canal del paso cuentan como entradas, como `FirstChunks` de la gemela.
4. Límites del arnés: un paso, 2 unidades y 5e-4 m²/s; la deriva larga solo se anota.

**Deuda**: `comprobar-deuda` da TD-490 (exacta) y TD-485 (carpeta), las dos de esfuerzo M y ya en la historia 046b de hidrología; nada que pagar aquí.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (La gemela no cambia; el soak es de la gemela.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: la vista no cambia hasta la 012b.)
- [ ] /revisar-codigo aprobado.
