---
titulo: Spike — agua en todo el mapa a 10x: GPU dispersa y multirresolución automática
sistema: transversal
estado: borrador
fecha: 2026-11-27
relacionados: [docs/30-investigacion/spike-agua-metodo-unico.md, docs/30-investigacion/spike-terreno-agua-caminos.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md]
origen: tercer spike del agua (sigue a spike-agua-metodo-unico)
resultado: parcial
---

# Spike: ¿agua 2D en todo el mapa, con el mismo resultado a cualquier velocidad, hasta 10x?

## Pregunta
¿Hay un método que simule el agua en **todo** el mapa (premisa no negociable: sin zonas declaradas ni red de entidades; el jugador abre cauces nuevos al terraformar), que dé el mismo resultado a cualquier velocidad y que quepa hasta 10x en la máquina de referencia?

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-agua-001 | Método del agua | hidrología, «Pendiente de arquitectura» |
| TR-agua-003 | CPU o GPU, con referencia en CPU | ídem |
| TR-agua-004 | Activación dispersa coherente con lo que leen otros sistemas | ídem |
| TR-agua-007 | Determinismo del agua: orden estable, cantidades discretas | ídem |
| TR-agua-009 | Presupuesto de coste por tick | ídem |
| TR-agua-010 | Asentamiento dentro de los 60 s de generación | ídem |
| TR-determinismo-001 | Mundo determinista por semilla | premisas |

## Decisiones que alimenta
ADR del método del agua (CPU, GPU o multirresolución); ADR de determinismo y unidades del agua; ADR de tiempo (velocidades, `paso_mundo_s`, pérdida de tiempo real en tormentas); ADR de asentamiento (depresiones desconectadas).

## Restricciones
- Premisas de `CLAUDE.md`: `Simulation` en C# puro sin Godot; RNG con semilla inyectada; sin `DateTime` ni `Random` globales; valores en datos (aquí `sim/agua.params.json` y `sim/valle/valle.params.json`); agua en todo el mapa.
- Fijadas por el usuario para este spike (2026-11-27): sin zonas declaradas ni red de entidades; la multirresolución refina y engruesa sola según el estado, nunca por declaración del jugador; el método es el mismo a cualquier velocidad.
- ADRs vigentes: ninguno aprobado en este dominio.
- Determinismo: CPU, hash idéntico entre ejecuciones y entre 1, 8 y 16 hilos; GPU, hash idéntico entre ejecuciones (entre fabricantes: riesgo anotado, no verificable aquí).
- Máquina de medición: portátil i7-13700HX (16 núcleos, 24 hilos), 31,7 GB, NVIDIA GeForce RTX 4070 Laptop GPU (Vulkan), Windows 11 10.0.26300. Consola: .NET 8.0.34, `Release`, proceso limitado por afinidad a 16 hilos lógicos (máscara 0xFFFF). Godot 4.7.2 mono (ejecuta en .NET 10.0.15), con ventana (driver real), `RenderingDevice` local. El hardware objetivo sigue `[PREGUNTA]` (R-04); la referencia es la fijada en el segundo spike (8 núcleos / 16 hilos).
- Arranque: normal (orden de la sesión principal, criterios fijados por el usuario el 2026-11-27).
- Base de spikes: **v1** (`prototypes/spike-agua-gpu-multirresolucion/BASE-VERSION.txt`), partes banco, valle y godot.

## Opciones
### G. Agua 2D explícita dispersa en GPU, en enteros
Los mismos núcleos de la 2D explícita (forma inercial local, de Almeida y Bates 2012) en compute shaders de Godot (`RenderingDevice` local), con cantidades enteras de 0,1 L, trozos de 16×16 celdas, lista de trozos activos (activos + halo) construida en la GPU y número de subpasos por paso del mundo fijado al principio del paso con la profundidad máxima leída del paso anterior. Origen: catálogo («Agua en GPU» de S1, densa en float32; «Agua entera» de S2) + propuesta nueva (dispersión en la GPU). Ganaría si cabe a 10x en pico con la fidelidad de la 2D de 2 m. Se descarta si la lectura de vuelta o los despachos se comen el presupuesto. Sin dependencias nuevas.
Dos variantes medidas: **dividida** (núcleo de caras y núcleo de volumen) y **fusionada** (un núcleo por subpaso: caras propias, caras vecinas recalculadas en el borde del trozo, volumen; búferes dobles y número de subpasos par).
Gemela en CPU: `sim/IntWater.cs` (el mismo algoritmo; con `EvenSubsteps` para la fusionada). La fidelidad del método se mide en la gemela; la GPU se compara con la gemela.

### M. Agua 2D en CPU con multirresolución automática (8 m / 2 m)
Bloques de 4×4 celdas de 2 m: o una celda gruesa de 8 m o 16 finas. Un bloque es fino si tiene lámina (≥ 5 cm), si está mojado y es rugoso (residuo del terreno del bloque a su mejor plano ≥ 0,15 m: un cauce) o si se editó; se engruesa tras 5 pasos sin cumplirlo y con lámina < 2,5 cm. Los niveles solo cambian entre pasos del mundo. Volumen entero exacto (al refinar, reparto por nivel con el resto entero a las celdas más bajas; al engrosar, suma). Caras fina–fina, gruesa–gruesa y gruesa–fina (2 m de ancho, centros a 5 m). Paso local en el tiempo: las caras gruesas se mueven cada K subpasos finos (K por el CFL de las celdas gruesas, tope 8). Origen: propuesta nueva (análisis propio). Ganaría si la mayor parte del agua activa está en celdas gruesas. Se descarta si las láminas, que por definición son finas, dominan el coste en pico.

### GM. La combinación (M en GPU)
Solo si G y M se quedan cortas. **No construida** (ver Resultados): se informa una estimación a partir de lo medido, marcada como tal.

### Opción más simple que podría bastar
La 2D de 8 m en GPU (G a celda gruesa): se mide su coste y su fidelidad (8 m agregado del terreno de 2 m).

## Métricas y criterios (fijados por el usuario el 2026-11-27, antes de medir)
| Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen |
|---|---|---|---|---|---|
| Coste por paso del mundo (60 s) | ms, mediana y máx. | Consola (`coste`) y Godot (`mode=cost`): 4 h de calentamiento, 20 × 5 pasos | 4 km, celda 2 m; estiaje (0,183 m³/s), primavera (1,826), pico (3,026) | — | usuario |
| Velocidad máxima | x | CPU: 250 ms de agua por segundo real ÷ (ms/paso × 6 pasos/s a 1x). GPU: 4 ms por fotograma × 60 fps = 240 ms por segundo real, **incluida la lectura de vuelta** | ídem | ≥ 10x en pico | usuario |
| Presupuesto CPU | % | ≤ 25 % de una CPU de 16 hilos | — | ≤ 250 ms/s | usuario |
| Presupuesto GPU | ms/fotograma | ≤ 4 ms a 60 fps, incluida la lectura de vuelta que la simulación necesita | — | 10x = 1 paso por fotograma ≤ 4 ms | usuario |
| Fidelidad frente a la 2D fina de 0,5 m | IoU, % | Hidrograma de S2 en el valle de 1 km; caras de control a 248/496/752 m | 1 km | IoU de la extensión ≥ 0,9 y error del pico ≤ 5 % | usuario |
| Tormenta de 20 mm | ms/paso, x, IoU, % | Escorrentía 100/25/5 % (parches de 60 m), 120 pasos a 4 km; fidelidad en 1 km frente a 0,5 m | 4 km y 1 km; celdas 2 y 8 m; CPU y GPU | Dato; mismos umbrales | usuario |
| Balance | unidades | entradas + lluvia − salidas − almacenado | todas | = 0 exacto | usuario |
| Determinismo | hash | FNV-1a de V, qx, qy | 1 km, 60 pasos (pico + tormenta 25 %) | CPU: idéntico entre ejecuciones y con 1/8/16 hilos; GPU: entre ejecuciones | usuario |
| Depresiones desconectadas | m³, nivel, IoU | Explícito (lluvia 20 y 60 mm, 6 h) frente al asentamiento no explícito (priority-flood + llenado y desbordamiento) | 1 km con 3 charcas | Dato | usuario |

Unidad del agua: 0,1 L (S2: con 1 L el entero retiene un 6,5 % más). `paso_mundo_s` = 60 s; 6 pasos por segundo real a 1x (día de 240 s), 60 a 10x.
Cambios posteriores a los criterios: **ninguno**. Aclaraciones de medida (no cambian umbrales): (1) la «lectura de vuelta que la simulación necesita» se ha definido como el resumen por trozo de cada paso (máximo y salida por trozo, 2 × 62,5 KB a 4 km, más la cuenta de trozos activos): es lo que necesita el propio agua para fijar los subpasos y el balance, y lo que leerían otros sistemas como mapa grueso; la lectura completa de la lámina (16 MB) se mide aparte y se considera diaria. (2) La velocidad máxima se da con la mediana (como en S2) y con el peor paso.

## Plan
- Se construye: copia de la base v1; gemela entera en CPU (`IntWater`); M (`MultiResWater`); G dividida y fusionada (`godot/GpuIntWater*.cs`); escenarios de coste, fidelidad, tormenta, determinismo y depresiones; referencia de 0,5 m (la 2D float de S2, `RefWater`).
- Se corta: render del agua, interfaz, guardado, 8 km, obras y compuertas, infiltración (la tormenta usa la fracción de escorrentía de S2), GM.
- Orden: determinismo y balance → fidelidad → coste CPU → GPU (lo que podía descartar opciones) → tormenta → depresiones.
- Tiempo máximo: el de la sesión (no fijado aparte); GM no se construyó por tiempo.
- Código: `prototypes/spike-agua-gpu-multirresolucion/` · Salidas: `prototypes/spike-agua-gpu-multirresolucion/resultados/`

## Piezas copiadas del catálogo y sus defectos conocidos
| Pieza | Origen | Uso aquí | Defectos que se heredan |
|---|---|---|---|
| Base v1 (banco, valle, godot) | `prototypes/base` | Arnés, terreno, proyecto Godot | Valle sintético de un cauce sin afluentes; cauce ≥ 1,5 celdas; a 8 m el generador ensancha el cauce (por eso el 8 m se agrega del de 2 m) |
| Agua 2D explícita (float) | S2 `sim/Water.cs` → `RefWater.cs` | Solo como referencia de 0,5 m | float32: cierre ~1e-8, no exacto |
| WaterInt (0,1 L) | S2 `sim/WaterInt.cs` → `IntWater.cs` | Gemela y candidata de 2 m | Coste 1,4x el float en S2 (aquí, con trozos de 16, no se notó) |
| Escenarios de fidelidad y tormenta | S2 `Scenarios.cs`, `StormScenarios.cs` | Hidrograma, parches de escorrentía | La fracción de escorrentía es un parámetro, no infiltración real |
| Priority-flood | S2 `Settle.cs` | Asentamiento no explícito | No llenaba depresiones: se añade aquí el llenado y desbordamiento |
| GpuWater | S1 `godot/GpuWater.cs` | Punto de partida de los shaders | Denso, float, lectura cara |

## Registro de ejecución
Máquina de todas las filas: la de Restricciones. Comandos desde `prototypes/spike-agua-gpu-multirresolucion/`: consola `dotnet sim/bin/Release/net8.0/Banco.dll <orden>`; GPU `Godot_v4.7.2-stable_mono_win64_console.exe --path godot -- bench=gpu <args>` (con ventana).

| Fecha | Commit | Comando | Resultado (`resultados/`) |
|---|---|---|---|
| 2026-11-27 | 0f324b2 | `det` | `prueba-det.txt` |
| 2026-11-27 | 0f324b2 | `fid --methods int,mr,int8` | `fid-1.txt` (el cierre de la referencia, −2,5e-2, es de la contabilidad: no contaba el agua inicial; corregido después en `RefWater`, la referencia física no cambia y queda en `resultados/cache/`) |
| 2026-11-27 | 0f324b2 | `coste --methods int,mr` | `coste-4km-16h.txt` |
| 2026-11-27 | 0f324b2 | `mode=det` (dividida, despacho indirecto) | `gpu-det-prueba.txt` (pierde agua y el hash cambia: ver hallazgo 1) |
| 2026-11-27 | 0f324b2 | `mode=det dispatch=indirect lists=separate` | `G-det-indirect-separate.txt` (sigue perdiendo agua) |
| 2026-11-27 | 0f324b2 | `mode=det` (despacho directo) | `G-det-direct.txt` |
| 2026-11-27 | 0f324b2 | `mode=cost` (todos los trozos) y `groups-factor=2` | `G-coste-4km-todos.txt`, `G-coste-4km-acotado.txt` |
| 2026-11-27 | 0f324b2 | `kernel=fused groups-factor=2`: `mode=det`, `cost`, `storm`, `storm agg=4`, `equiv` | `G-det-fusionado.txt`, `G-coste-4km-fusionado.txt`, `G-tormenta-2m.txt`, `G-tormenta-8m.txt`, `G-equiv-fusionado.txt` |
| 2026-11-27 | 0f324b2 | `scripts/run-cpu.ps1` (`fid intpar`, `tormenta`, `dep`, `tormenta-fid`) | `fid-intpar.txt`, `tormenta-coste-4km.txt`, `depresiones.txt`, `tormenta-fid.txt` |

## Resultados

### 1. Velocidad máxima por candidata y escenario (4 km, celda 2 m salvo indicación; mediana, entre paréntesis con el peor paso)
Presupuesto: CPU 250 ms de agua por segundo real con 16 hilos (4,17 ms por paso a 10x); GPU 240 ms por segundo real (4 ms por fotograma a 60 fps, 1 paso por fotograma a 10x), con la lectura del resumen incluida.

| Candidata | Estiaje | Primavera | Pico | Tormenta 20 mm, escorrentía 100 / 25 / 5 % |
|---|---|---|---|---|
| CPU 2D entera 2 m (gemela, referencia del método) | 41,1 ms: **1,01x** (0,69x) | 152,8 ms: **0,27x** (0,24x) | 181,9 ms: **0,23x** (0,20x) | 4405 / 2425 / 793 ms: 0,01 / 0,02 / 0,05x |
| **M** CPU multirresolución 8/2 m | 14,6 ms: **2,86x** (2,51x) | 92,6 ms: **0,45x** (0,38x) | 123,8 ms: **0,34x** (0,30x) | 2100 / 748 / 185 ms: 0,02 / 0,06 / 0,22x |
| CPU 2D entera 8 m (agregada) | — | — | — | 76,5 / 50,9 / 29,0 ms: 0,54 / 0,82 / 1,44x |
| **G** GPU dividida, lanzamiento de todos los trozos | 4,87 ms: 8,2x (5,9x) | 8,42 ms: 4,8x (4,1x) | 9,09 ms: 4,4x (3,7x) | — |
| **G** GPU dividida, lanzamiento acotado | 1,95 ms: 20,5x (9,6x) | 4,27 ms: 9,4x (6,2x) | 4,20 ms: 9,5x (5,9x) | — |
| **G** GPU fusionada, lanzamiento acotado | 1,52 ms: **26,3x** (13,0x) | 2,89 ms: **13,9x** (8,3x) | 3,10 ms: **12,9x** (8,5x) | 179,5 / 119,4 / 44,4 ms: **0,22 / 0,34 / 0,90x** |
| G GPU fusionada a 8 m (agregada) | — | — | — | 1,79 / 1,77 / 1,05 ms: **22,4 / 22,6 / 37,9x** (8,2 / 17,7 / 18,7x) |
| **GM** (M en GPU) | NO MEDIDO — no construido; estimación abajo | | | |

Desglose de la GPU fusionada en pico (mediana): grabar la lista 0,17 ms, enviar y esperar 2,64 ms, leer el resumen por trozo (2 × 62,5 KB + 4 B) 0,22 ms. Lectura completa de la lámina (16 MB): 7,9 a 9,5 ms (no cabe en un fotograma; diaria o asíncrona). 845 trozos activos (216 320 celdas) y 166 subpasos por paso del mundo.
Trabajo por paso (pico): la 2D de 2 m procesa 35,9 M celdas·subpaso; M, 13,0 M (2,8 veces menos) pero solo es 1,5 veces más rápida: en pico el agua está en láminas (> 5 cm), que por definición son finas (4 144 bloques finos), y el coste por celda de M es mayor (ramas, caras mixtas).

### 2. Fidelidad frente a la 2D fina de 0,5 m (valle de 1 km)
| Candidata | Error del pico (248/496/752 m) | t50 (ref. 56/76/101 min) | IoU en la meseta | IoU tras la recesión | Balance | ¿Cumple IoU ≥ 0,9 y pico ≤ 5 %? |
|---|---|---|---|---|---|---|
| 2D entera 2 m (gemela de G dividida) | 0,0 / 0,1 / 0,2 % | 57 / 77 / 104 | **0,928** | 0,429 | 0 exacto | **Sí** |
| 2D entera 2 m, subpasos pares (gemela de G fusionada) | ≤ 0,2 % | — | **0,929** | — | 0 exacto | **Sí** |
| **M** 8/2 m | 0,0 / 0,1 / 0,2 % | 57 / 77 / 104 | **0,929** | 0,425 | 0 exacto | **Sí** |
| 2D entera 8 m | 0,0 / 0,1 / 0,3 % | 55 / 74 / 101 | 0,847 | 0,859 | 0 exacto | No (extensión) |

- **G frente a su gemela** (hidrograma completo, 330 pasos): mismo número de subpasos en todos los pasos; volumen con diferencia relativa 7,9e-7 al final de la meseta y 6,1e-7 al final; IoU de la extensión 0,9998 y 0,9993; diferencia máxima de lámina 1,1 cm; no son iguales bit a bit (24 117 de 250 000 celdas difieren: `pow` de la GPU frente a `Cbrt` de .NET). La fidelidad de G es la de su gemela.
- Tras la recesión, como en S2, las microdepresiones que la 0,5 m ve y la 2 m no (IoU 0,43) no son comparables.

### 3. Tormenta de 20 mm: fidelidad frente a 0,5 m (1 km, 100 % de escorrentía, 3 h)
| Candidata | Error del pico (248/496/752/992 m) | IoU > 5 cm a 1 h | IoU > 1 cm a 1 h | Volumen a las 3 h (ref. 5168 m³) | ¿Cumple? |
|---|---|---|---|---|---|
| 2D entera 2 m | −1,7 / +21,0 / +26,0 / −8,1 % | 0,809 | 0,903 | 2246 | No |
| M 8/2 m | +13,5 / +15,8 / +22,7 / −17,3 % | 0,843 | 0,720 | 2297 | No |
| 2D entera 8 m | −4,1 / +16,0 / +22,6 / −12,4 % | **0,948** | 0,796 | 4957 | No (pico) |

**Ninguna cumple en la tormenta, tampoco la 2D de 2 m**, que es la que cumple en el hidrograma. La referencia de 0,5 m retiene más del doble de agua (5168 frente a 2246 m³) en el relieve fino que la 2 m no resuelve (ruido de 0,1 m y bordes del cauce) y lamina los picos intermedios. La tormenta es sensible a la resolución de la microtopografía, no solo al método. La 8 m agregada retiene casi el mismo volumen que la referencia (la media del bloque crea charcos de 8 m) y tiene mejor extensión visible, pero el pico falla igual. Coste de la referencia: 4,9 s por paso.

### 4. Balance y determinismo
| Método | Balance | Hash |
|---|---|---|
| CPU 2D entera 2 m | 0 exacto en todas las ejecuciones | idéntico en 2 ejecuciones y con 1, 8 y 16 hilos (`prueba-det.txt`) |
| M | 0 exacto (también con refinado y engrosado: hasta 96 157 refinados en la tormenta) | idéntico en 2 ejecuciones y con 1, 8 y 16 hilos |
| G dividida, despacho indirecto | **pierde 3 000–27 000 unidades** | **distinto en cada ejecución** (también con una lista de cómputo por despacho) |
| G dividida, despacho directo | 0 exacto | idéntico en 3 ejecuciones |
| G fusionada, despacho directo acotado | 0 exacto en coste, tormenta y equivalencia | idéntico en 3 ejecuciones |

Mismo resultado a cualquier velocidad: cada paso del mundo es atómico (los subpasos, la lista de activos y la entrada se fijan con el estado al principio del paso; la lectura del resumen es parte del paso), así que agrupar pasos por fotograma no cambia nada; en CPU, S2 ya lo comprobó con ráfagas (D2). En GPU no se midió una variante con ráfagas porque el diseño no las admite: cada paso necesita la lectura del anterior. Entre fabricantes de GPU: **NO MEDIDO** (riesgo).

### 5. Depresiones desconectadas: explícito frente al asentamiento no explícito (1 km, 3 charcas, lluvia uniforme 100 %, 6 h)
| Lluvia | No explícito (priority-flood + llenado y desbordamiento) | 2D 2 m: agua en depresiones, razón, IoU | M: ídem |
|---|---|---|---|
| 20 mm | 127 ms; 91 depresiones, capacidad 4336 m³, retiene 1213 m³ | 1424 m³; 1,174; IoU 0,873 (61,5 s) | 1439 m³; 1,186; 0,791 (16,1 s) |
| 60 mm | 141 ms; retiene 3187 m³ | 3580 m³; 1,123; 0,895 (87,7 s) | 3574 m³; 1,122; 0,896 (27,9 s) |

Por charca (20 / 60 mm, explícito 2 m frente a no explícito): la grande (r 30 m) +11 / +13 % de volumen y +5 / +10 cm de nivel; la mediana +37 / +59 %; la pequeña se llena entera en el explícito con las dos lluvias (107 m³) y en el no explícito no (14 / 43 m³): **no explicado** (sospecha: la charca recibe agua del río o de la llanura en el explícito, que el no explícito, que solo reparte la lluvia, no ve). El no explícito queda corto un 12–19 % en total; es barato (0,13 s a 1 km, lineal en celdas) y conserva el orden de magnitud, pero su simplificación (una depresión con subcuencas se llena como un solo vaso; enrutado por un solo camino) no reproduce las charcas pequeñas.

### 6. GM (estimación, NO MEDIDO)
Con el trabajo medido de M y el rendimiento medido de G fusionada: en pico M hace 2,8 veces menos trabajo, lo que daría ~1,1–1,5 ms por paso si la GPU escalara con el trabajo (pero G ya cumple la mediana a 10x en pico); en la tormenta del 100 % M hace 2,7 veces menos trabajo que la 2 m (392 M frente a 1045 M celdas·subpaso en el peor paso): con G a 217 ms en el peor paso, GM quedaría en ~80 ms, es decir **~0,5x**, lejos de 10x. La tormenta no la salva la multirresolución tal como la definió el usuario: el número de subpasos (260–290) lo fija la lámina más profunda de todo el mapa, y las láminas de la tormenta en las vaguadas son finas por definición.

NO MEDIDO: GM; 8 km; terreno del generador real; GPU con el render del juego a la vez (el `RenderingDevice` local corre aislado; el reparto con el render y la lectura asíncrona no se midieron); determinismo entre fabricantes de GPU; obras, compuertas y edición del terreno durante la simulación (M admite la marca de edición, no se ejercitó); infiltración real en la tormenta; la variante de M con paso local en el tiempo por profundidad dentro de las celdas finas.

## Hallazgos
1. **El despacho indirecto de Godot 4.7.2 (`ComputeListDispatchIndirect`) no queda sincronizado con la escritura de los argumentos por un compute shader** en esta máquina (Vulkan, RTX 4070 Laptop): la cuenta de trozos que se lee es a veces la antigua, trozos marcados como activos no se ejecutan y se pierde agua (3 000–27 000 unidades en 60 pasos), con hash distinto en cada ejecución. Ni separar listas de cómputo lo arregla. Con despacho directo (número de grupos fijo, salida temprana tras la cuenta) es exacto y determinista. Lanzar todos los trozos cuesta: 4,4x en pico frente a 9,5x lanzando 2 × activos + 256. Que se haya visto aquí no prueba que sea un error del motor (podría ser de este código); el comportamiento es reproducible (`G-det-indirect-separate.txt`).
2. **El coste de la GPU en el cauce lo marcan los despachos, no el ancho de banda.** Fusionar caras y volumen en un núcleo (búferes dobles) pasa el pico de 4,20 a 3,10 ms (9,5x → 12,9x).
3. **El peor paso no cabe a 10x** en primavera ni en pico (4,7–4,8 ms; 8,3–8,5x) aunque la mediana sí. Los picos no se han atribuido (relojes de la GPU portátil, sistema); con 4 ms de presupuesto estricto por fotograma habría que repartir un paso en dos fotogramas o aceptar perder tiempo real en esos pasos.
4. **El número de subpasos es global**: lo fija la lámina más profunda del mapa (166 en pico; 260–290 en la tormenta, por charcas profundas). Es lo que hace inviable la tormenta a 2 m en GPU (180 ms) y en M. Un paso local en el tiempo por clase de profundidad es la palanca que queda (no medida).
5. **M (multirresolución) cumple la fidelidad y el balance, pero rinde poco donde importa**: 2,9x en estiaje (frente a 1,0x de la 2 m), 0,34x en pico. Las láminas, finas por definición, son el agua del pico.
6. **La tormenta no tiene una resolución «correcta» barata**: frente a 0,5 m fallan la 2 m, M y la 8 m (picos +16 a +26 %). Para la tormenta, el criterio de fidelidad frente a 0,5 m puede no ser el adecuado (la propia 2 m, aceptada en el hidrograma, falla), o el relieve fino debe entrar en el modelo de otra forma (almacenamiento de microdepresiones por celda).
7. **El asentamiento no explícito de depresiones** (priority-flood + llenado y desbordamiento) es rápido (0,13 s a 1 km) y queda un 12–19 % por debajo del explícito en volumen total; no vale para charcas pequeñas tal como está.

## Hipótesis
| Hipótesis | Estado | Dato |
|---|---|---|
| La GPU dispersa en enteros cabe a 10x en pico a 4 km | CONFIRMADA con la mediana (fusionada, 12,9x); REFUTADA con el peor paso (8,5x) | §1 |
| La GPU dispersa en enteros es determinista entre ejecuciones | CONFIRMADA con despacho directo; REFUTADA con el despacho indirecto de Godot 4.7.2 tal como se usó aquí | §4, hallazgo 1 |
| La GPU reproduce el algoritmo de CPU dentro de tolerancia | CONFIRMADA (volumen 8e-7, IoU 0,9998) | §2 |
| La multirresolución automática conserva el volumen exacto y la fidelidad | CONFIRMADA (balance 0, IoU 0,929, pico 0,2 %) | §2, §4 |
| La multirresolución en CPU cabe a 10x | REFUTADA (2,9x estiaje, 0,34x pico) | §1 |
| La tormenta cabe a 8 m y en GPU | CONFIRMADA en coste (22x mediana; 8,2x peor paso con el 100 %); REFUTADA en fidelidad frente a 0,5 m (pico +22,6 %) | §1, §3 |
| La tormenta cabe a 2 m en GPU | REFUTADA (0,22–0,90x) | §1 |
| GM resolvería la tormenta | REFUTADA por estimación (~0,5x), NO PROBADA por medida | §6 |
| El asentamiento no explícito llena las depresiones como el explícito | REFUTADA en parte: total −12 a −19 %, charcas pequeñas mal | §5 |

## Conclusión
**Resultado: PARCIAL.** Los datos separan las candidatas en el cauce (estiaje, primavera, pico) y en determinismo; no hay ninguna que cumpla la tormenta con el criterio de fidelidad fijado, y GM no se midió.

**Veredicto por candidata** (la decisión es del usuario):
- **G (GPU dispersa, entera, núcleo fusionado, despacho directo acotado): cumple 10x en estiaje, primavera y pico con la mediana (26 / 14 / 13x) y la fidelidad de la 2 m; no cumple 10x con el peor paso en primavera y pico (8,3–8,5x); no cumple la tormenta a 2 m (0,22x).** Determinista entre ejecuciones y con balance exacto. Riesgos: determinismo entre fabricantes (no verificable), convivencia con el render del juego (no medida), despacho indirecto inutilizable tal como se probó, lectura completa de la lámina de 8–9 ms (solo diaria o asíncrona).
- **M (CPU multirresolución): no cumple 10x** (máximo 2,9x en estiaje, 0,34x en pico). Cumple fidelidad, balance y determinismo entre hilos. Es la mejor opción en CPU pura (×2,8 en estiaje y ×1,5 en pico sobre la 2 m) pero lejos del objetivo.
- **GM: NO MEDIDO.** Por estimación no cambia la tormenta (~0,5x) y no hace falta para el cauce (G ya cumple la mediana).
- **8 m en GPU (la opción más simple): cabe la tormenta (22x)** pero no cumple la fidelidad del hidrograma (IoU 0,847) ni el pico de la tormenta (+22,6 %).

**Respuesta a la pregunta:** con agua 2D en todo el mapa, sin zonas declaradas y el mismo método a cualquier velocidad, **sí hay un método que cabe a 10x en el cauce (G), pero ninguno cabe a 10x en la tormenta con la fidelidad fijada**, y el peor paso de G en crecida queda en 8,5x. Lo que se puede decidir con estos datos, ordenado:
1. **G para el agua de todo el mapa** (CPU solo como referencia y gemela), con un tope de velocidad durante la tormenta a 2 m (0,2–0,9x según la escorrentía: perder tiempo real, regla 11 de `partida/tiempo`) o con un método propio para la tormenta.
2. **Tormenta**: decidir si el criterio de fidelidad frente a 0,5 m aplica a la tormenta (la propia 2 m falla) y, si no, si la tormenta corre en G a celda gruesa (8 m, 22x) mientras dura, con lo que pierde fidelidad, o con paso local en el tiempo (no medido).
3. **M** solo si la GPU queda descartada por otras razones (convivencia con el render, determinismo entre fabricantes): da 2,9x en estiaje y menos de 1x en crecida.

## ADR propuesto
- **ADR del método del agua** (transversal; TR-agua-001, 003, 004, 009): G (2D explícita dispersa en GPU, núcleo fusionado, despacho directo) frente a M (CPU multirresolución) frente a la 1D compuesta de S2 (que exige zonas declaradas, ahora excluidas por el usuario). Alternativas a llevar: las tres, con las velocidades de §1. Consecuencias: dependencia de Vulkan/compute en Godot; gemela en CPU obligatoria para pruebas y referencia.
- **ADR de determinismo y unidades del agua** (TR-agua-007, TR-determinismo-001): enteros de 0,1 L; subpasos fijados al principio del paso; activación cada A subpasos; en GPU, sin atómicos de coma flotante, sin despacho indirecto (o con su sincronización comprobada); determinismo por máquina y riesgo entre fabricantes.
- **ADR de tiempo** (con `partida/tiempo`): velocidad máxima por régimen (10x en cauce con G; tormenta con tope o pérdida de tiempo real), qué hacer con el peor paso (repartir un paso en dos fotogramas o perder tiempo real), lectura de vuelta por paso (resumen por trozo) y diaria (lámina completa, asíncrona).
- **ADR de tormenta** (TR-agua-004, 009): criterio de fidelidad propio, celda gruesa temporal o paso local en el tiempo.
- **ADR de asentamiento** (TR-agua-010): llenado y desbordamiento no explícito (0,13 s a 1 km) con su desviación del 12–19 %, o un asentamiento explícito corto en GPU (no medido).

## Preguntas nuevas
Respondidas por el usuario el 2026-11-27 (las recomendadas):
- S1. Criterio de 10x: la mediana. En los pasos que no caben se pierde tiempo real (regla 11 de `partida/tiempo`); no se reparte un paso en dos fotogramas.
- S2. El criterio de fidelidad frente a 0,5 m no aplica a la tormenta. La tormenta se mide frente a la 2D de 2 m.
- S3. Tormenta: se decide tras medir el paso local en el tiempo (S5). Mientras tanto, provisional: se pierde tiempo real (0,2–0,9x con G a 2 m); no hay celda gruesa temporal.
- S4. Sí: se mide G con el render del juego a la vez y con lectura asíncrona antes del ADR (cuarto spike).
- S5. Sí: el paso local en el tiempo por profundidad se mide en el mismo cuarto spike.
- S6. GPU objetivo mínima: gama media de unos 4 años (RTX 3060 de sobremesa o RX 6600). Las medidas siguen en la RTX 4070 Laptop como máquina de referencia.

## Revisión
No se ha lanzado el agente `technical-director` (sesión sin usuario; no se pidió). Autorrevisión:
- **¿La medición es justa?** Mismo terreno, semilla, caudales, unidad, trozo (16), intervalo de activación (8) y número de subpasos en todas; la GPU se compara con su gemela exacta. Desigualdades: G recibió más esfuerzo de optimización (dos variantes y lanzamiento acotado) que M (una versión, sin perfilar; su coste por celda es alto); el presupuesto de GPU se midió con un `RenderingDevice` local aislado, sin el render del juego; la tormenta a 8 m usa un terreno agregado (no el generador a 8 m); el valle es sintético.
- **¿La conclusión se sigue de los datos?** Las velocidades, el balance, el determinismo y la equivalencia GPU–CPU, sí. «G cumple 10x» se sigue solo con la mediana. La estimación de GM es una extrapolación lineal y está marcada como tal. La explicación de por qué la tormenta falla frente a 0,5 m (relieve fino) es una interpretación del volumen retenido, no una medida aislada.
- **Errores del spike detectados y corregidos antes de cerrar:** la contabilidad de la referencia no contaba el agua inicial (cierre −2,5e-2 en `fid-1.txt`; la física no cambia); la primera GPU con despacho indirecto perdía agua (se conserva como prueba del hallazgo 1).

## Propuestas para la base (para la sesión principal)
- `scripts/nuevo-spike.ps1`: con `powershell -File`, `-Partes banco,valle,godot` falla en la validación (llega como una sola cadena); solo funciona sin `-Partes`. Proponer aceptar una cadena separada por comas.
- Promocionar a la base (catálogo, no base): la gemela entera con subpasos fijos por paso (`sim/IntWater.cs`), la rejilla genérica con agregación (`sim/Grid.cs`) y el banco de GPU con despacho directo y núcleo fusionado (`godot/GpuIntWaterFused.cs`), anotando el hallazgo 1.
