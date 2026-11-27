---
titulo: Spike — tormenta repartida en horas con G, optimización de G en el pico y edificios como obstáculos del agua
sistema: transversal
estado: borrador
fecha: 2026-11-27
relacionados: [docs/30-investigacion/spike-agua-render-paso-local.md, docs/30-investigacion/spike-agua-gpu-multirresolucion.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md]
origen: quinto spike del agua (S9 del cuarto, optimización de G abierta en S7, decisión del usuario de que los edificios alteran el agua)
resultado: PARCIAL
---

# Spike: ¿cabe la tormenta repartida en horas con G, se puede bajar G a ≤ 3 ms en el pico y cuánto cuestan los edificios como obstáculos?

## Pregunta
Cinco partes, en este orden (orden del encargo; la 4 solo si queda tiempo):
0. **P0 del estado del arte** (`estado-del-arte-agua.md`, añadida por el encargo del 2026-11-27 antes de medirla): ¿qué celda fija la lámina máxima (y el número de subpasos) en el pico y en la tormenta, y su agua está quieta? ¿Cuánta agua «quieta y profunda» hay? Decide si la candidata B (agregación hidrostática) tiene recorrido.
1. **S9.** Con la tormenta de 20 mm repartida en horas (hietogramas de 1, 3 y 6 h; escorrentía del 100, 25 y 5 %), ¿a qué velocidad corre G a 2 m con el render del juego (mediana y peor paso) y cumple la fidelidad (IoU ≥ 0,9, pico ≤ 5 %) frente a la 2D de 2 m? ¿Cabe a ≥ 1x? ¿A 10x?
2. **Optimizar G en el pico** (hoy 3,1–4,1 ms por paso): ¿qué núcleo y qué parte del coste manda, y qué palanca concreta baja la mediana a **≤ 3 ms (≥ 13x)** con el **mismo hash** y el balance exacto?
3. **Edificios como obstáculos** (decisión del usuario: los edificios alteran el agua): ¿cuánto cuesta y es exacto marcar como obstáculo, en tiempo de juego, 1, 100 y 10 000 celdas en un paso (y quitarlas), con el balance exacto y el hash determinista?
4. **Tirones de ~440 ms** (cuarto spike, hallazgo 3): ¿de dónde vienen (Godot, el driver, el sistema)?

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-agua-001 | Método del agua | hidrología, «Pendiente de arquitectura» |
| TR-agua-003 | CPU o GPU, con referencia en CPU | ídem |
| TR-agua-004 | Activación dispersa coherente con lo que leen otros sistemas | ídem |
| TR-agua-007 | Determinismo del agua: orden estable, cantidades discretas | ídem |
| TR-agua-009 | Presupuesto de coste por tick | ídem |
| TR-determinismo-001 | Mundo determinista por semilla | premisas |
| [PREGUNTA] falta el TR | Obstáculos del agua que cambian en tiempo de juego (edificios) | decisión del usuario recogida en el encargo de esta sesión (2026-11-27); para `/create-architecture` |

## Decisiones que alimenta
ADR del método del agua (G y su variante de núcleo); ADR de determinismo y unidades del agua; ADR de tiempo (velocidad en tormenta, qué pasa con el fotograma cuando un paso no cabe); ADR de tormenta (S8: G sola perdiendo tiempo real); ADR o sección de obstáculos del agua (edificios).

## Restricciones
- Premisas de `CLAUDE.md`: `Simulation` en C# puro sin Godot; RNG con semilla inyectada; sin `DateTime` ni `Random` globales; valores en datos (`sim/agua.params.json`, `sim/valle/valle.params.json`); agua en todo el mapa.
- Decisiones vigentes del usuario (no se reabren): agua 2D en todo el mapa (4 km, celdas de 2 m), sin zonas declaradas, mismo resultado a cualquier velocidad; enteros de 0,1 L con balance exacto; 10x con la mediana y se pierde tiempo real en los pasos lentos (S1, S7); fidelidad IoU ≥ 0,9 y pico ≤ 5 % frente a la 2D de 0,5 m en el hidrograma y frente a la 2D de 2 m en la tormenta (S2); tormenta con G sola perdiendo tiempo real, L no se adopta (S8); lectura asíncrona R = 3 (S11); presupuesto GPU 4 ms por fotograma; única máquina de referencia este portátil (S10).
- ADRs vigentes: ninguno aprobado en este dominio.
- Determinismo: GPU, hash idéntico entre ejecuciones; gemela en CPU por tolerancia (no bit a bit: `pow` frente a `Cbrt`) y, en CPU, hash idéntico con 1, 8 y 16 hilos.
- Máquina de medición (la de los spikes 3 y 4): portátil i7-13700HX (16 núcleos, 24 hilos), 31,7 GB, NVIDIA GeForce RTX 4070 Laptop GPU (Vulkan), Windows 11 10.0.26300. Consola: .NET 8, `Release`, afinidad a 16 hilos lógicos. Godot 4.7.2 mono, Forward+, ventana 1280×720 y driver real. Estado térmico: `nvidia-smi` registra temperatura, relojes y motivos de limitación cada 500 ms durante cada pasada de GPU.
- Arranque: normal (encargo de la sesión principal, 2026-11-27). Sesión sin usuario delante: las métricas y criterios son los del encargo; las aclaraciones de medida se anotan como tales y no mueven umbrales.
- Base de spikes: **v1.1** (`prototypes/spike-agua-optimizacion-tormenta/BASE-VERSION.txt`), copiada con `nuevo-spike.ps1 -Partes banco,valle,godot` (ya funciona con `-Partes`).

## Opciones
### Parte 1 — S9: G con el hietograma
G tal como quedó en el cuarto spike (dispositivo principal, núcleo fusionado, despacho directo, R = 3) más un núcleo de lluvia: al principio de cada paso del mundo suma a cada celda con escorrentía las unidades de ese paso (entero, con el reparto exacto del total: la celda recibe ⌊U·(k+1)/N⌋ − ⌊U·k/N⌋ en el paso k de N, U = 20 mm en unidades) y actualiza el máximo del trozo. La gemela (`IntWater`) hace lo mismo. Hietograma de bloque (intensidad constante); 0 h = el escenario de los spikes anteriores (todo en un paso), como comparación.
- La opción más simple que podría bastar: la misma G sin cambios (la lluvia es un núcleo aparte de un despacho por paso).

### Parte 2 — palancas para G en el pico
Primero se perfila (qué parte del paso es lanzamiento y barreras, activación, cálculo), luego se prueban las palancas que el perfil señale. Candidatas del encargo:
- **T (bloqueo temporal en memoria compartida)**: cada grupo carga su trozo con un halo de K celdas en memoria compartida, avanza K subpasos dentro del grupo (la región válida se encoge una celda por subpaso) y escribe su trozo; K subpasos por despacho en vez de 1. El cálculo del halo se repite en los vecinos con las mismas entradas y la misma función: el resultado es el mismo entero (análisis propio; se comprueba con el hash). Origen: técnica estándar de stencils (bloqueo temporal, «trapezoidal tiling»). Ganaría si el coste es de lanzamiento y barreras; se descarta si el trabajo repetido del halo (×1,6–4) se come el ahorro o si el hash cambia.
- **Menos despachos por subpaso**: fundir la activación (reinicio + lista) con el subpaso siguiente.
- **Compactación más barata**: lista de activos sin `atomicAdd` global, o activación cada más subpasos.
- **Tamaño de grupo y formato**: grupos de 8×8 o 32×8; `q` y resto en `half` o empaquetados.
- La más simple: no optimizar (3,1–4,1 ms, el cuarto spike).

### Parte 3 — obstáculos
**Opción que se mide (cambio del 2026-11-27, antes de medir P3):** tras fusionar `main`, `construccion/edificios` regla 10 ya fija el obstáculo como **cota elevada** de la huella (rebasable), y la huella se construye en seco (regla 6). Se mide eso:
- Una orden de edición sube al empezar el paso una lista (celda, cota nueva) y un núcleo la escribe en el búfer de cotas, antes de los subpasos.
- El agua que hubiera en la celda se queda en ella (su lámina no cambia, así que el CFL tampoco) y sale por encima con la regla de cara de siempre: el balance es exacto por construcción.
- Quitar el obstáculo es escribir la cota antigua. No hay sobrecoste sin obstáculos, porque el núcleo ya lee la cota.
- Bloque cuadrado sobre el cauce en mitad del mapa, a máx(cota de la huella) + 2,5 m (`altura_muro_m` propuesta en edificios).

La opción del búfer de bits con desplazamiento, descrita abajo, queda como alternativa no medida: es un obstáculo infinito (la regla 10 lo rechaza) y tiene un núcleo de desplazamiento.

Alternativa (no medida): un búfer de bits (1 bit por celda, 512 KB a 4 km) que anula las caras de una celda obstáculo (q = 0, resto = 0, movimiento 0). Una orden de edición, al principio de un paso, sube las palabras cambiadas y lanza un núcleo que **desplaza el agua** de cada celda que pasa a obstáculo a la celda libre más cercana (búsqueda en anillos, orden fijo, radio máximo en datos; `atomicAdd` entero, conmutativo: determinista) y actualiza el máximo del trozo. Quitar un obstáculo solo borra el bit. La gemela hace lo mismo en CPU.
- Regla del agua desplazada: **[PREGUNTA]** es de diseño (hidrología/edificios); el spike usa «a la celda libre más cercana» porque es la más cara y exacta de medir; la alternativa barata (el agua queda atrapada e inmóvil bajo el edificio) tiene coste nulo de desplazamiento y se anota como opción.
- La más simple: un obstáculo como lecho muy alto. Antes se descartó porque el agua de la celda saldría con una pendiente enorme. Revisión: con la huella construida en seco no hay agua, y si la hubiera bajaría como en un salto del terreno (las pozas de P0 ya lo hacen, con el tope de 1/4 del donante). Es la opción que se mide.

### Parte 4 — tirones
Pasadas sin agua con distintas condiciones (ventana con foco y sin él, sin sombras, `--disable-vsync`, sin la lámina) y la traza de fotogramas largos de la base; si se puede, el perfilador de Godot.

## Métricas y criterios (fijados el 2026-11-27, antes de medir)
| Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen del criterio |
|---|---|---|---|---|---|
| **P0** Dónde está la h_max | celda, lámina, velocidad (máx. de \|q\|/h en sus caras), pendiente de la superficie | `bench=gpu mode=p0` (G en dispositivo local, R = 3, lee V, Qx y Qy en pasos fijados); sin reloj | 4 km, 2 m; pico (pasos 1–840) y tormenta del 100 % en un paso (pasos 1–180) | Hipótesis del estado del arte: excluir el agua quieta multiplica Δt por ≥ 2 en la tormenta y por ≥ 1,2 en el pico; si no, B se descarta | estado del arte (P0), fijado allí antes de medir |
| P0 Agua quieta y profunda | celdas y % del volumen con velocidad < ε_v y lámina > 0,3 m (y > 1 m); h_max de las celdas que se mueven y sus subpasos | ídem; ε_v = 0,01, 0,03 y 0,1 m/s; segundo criterio: además, pendiente de la superficie < 2·10⁻⁴ | ídem | Dato | aclaración de medida (los ε son de la sonda, no de diseño) |
| P0 Palancas baratas del CFL | subpasos con la lámina de cara h_f = máx(η) − máx(z) en vez de la de celda; percentiles 99/99,9/99,99 % de la lámina de las celdas mojadas | ídem | ídem | Dato | aclaración de medida |
| **P1** Coste de G en la tormenta repartida con render | ms GPU por paso: mediana, p95, máx. | `scripts/run-render.ps1 -Only T-*`: marcas de tiempo del `RenderingDevice` alrededor del paso (incluida la lluvia); ventana = la duración de la lluvia + 1 h; 30 pasos de estiaje antes | 4 km, 2 m; hietogramas 0 (un paso), 1, 3 y 6 h; escorrentía 100/25/5 %; 1 pasada por caso (+1 repetida del 100 % 1 h) | Velocidad por presupuesto (240 ms ÷ (ms × 6)): ≥ 1x y ≥ 10x con la mediana; el peor paso como dato | usuario (S1, S7, S9) |
| P1 Fotograma en la tormenta | ms (mediana, máx.) | reloj propio entre `_Process` | ídem | Dato (con 1 paso por fotograma, un paso de 50 ms da un fotograma de ≥ 50 ms) | aclaración de medida |
| **P1** Fidelidad de la tormenta repartida | error del pico en las caras de 248/496/752/992 m; IoU > 5 cm | `tormenta-fid` con `--horas <D>`: gemela de G (`intlag`) frente a la 2D de 2 m global (`int`, R = 1) con el mismo hietograma; IoU al final de la lluvia + 1 h y al final de la lluvia | 1 km; 100 %; 1, 3 y 6 h | IoU ≥ 0,9 y pico ≤ 5 % | usuario (S2) |
| P1 Diferencia con la lluvia en un paso | ídem | `int` con hietograma D frente a `int` con todo en un paso | 1 km; 100 % | Dato | aclaración de medida (ver nota 1) |
| P1 Equivalencia GPU–gemela con lluvia | volumen, IoU | `bench=gpu mode=equiv-rain` | 1 km; 100 %, 1 h | Dato (los spikes anteriores: 8e-7, IoU 0,9998) | aclaración de medida |
| P1 Determinismo y balance | hash, unidades | dos pasadas de 4 km 100 % 1 h con render | 4 km | Idéntico; 0 | usuario |
| **P2** Coste de G en el pico por variante | ms GPU por paso: mediana de cada pasada; mediana y dispersión (mín.–máx.) de las pasadas | `run-render.ps1` con `kernel=<v>`, pico, 240 + 600 pasos, 60 fps; ≥ 3 pasadas por variante, intercaladas (A B A B …); `nvidia-smi` cada 500 ms | 4 km, 2 m | Mediana de las pasadas ≤ 3 ms (≥ 13x) | usuario (encargo) |
| P2 Exactitud de cada variante | hash tras 840 pasos de pico; balance | en las mismas pasadas | 4 km | Hash idéntico al de G (`0xAF7FE9579E4F922E`, cuarto spike); balance 0 | usuario |
| P2 Perfil por núcleo | ms GPU | variantes de perfil (solo despachos vacíos; sin activación; sin cálculo de caras) en el mismo arnés | 4 km, pico | Dato | aclaración de medida |
| **P3** Sobrecoste de los obstáculos sin obstáculos | ms GPU por paso | pico, variante con obstáculos frente a la misma sin ellos, intercaladas | 4 km | Dato (fracción de los 4 ms) | sin presupuesto aprobado: [PREGUNTA] |
| P3 Coste de la edición | ms GPU del paso de la edición y de los 5 siguientes; ms CPU de la orden | pico, editar en el paso 300 y quitar en el 400; 1, 100 y 10 000 celdas | 4 km | Dato | ídem |
| P3 Exactitud de la edición | balance; unidades en celdas obstáculo; hash | las mismas pasadas, dos veces | 4 km | Balance 0 exacto; 0 unidades en obstáculos; hash idéntico entre ejecuciones | usuario |
| P3 GPU frente a gemela con obstáculos | volumen, IoU | `bench=gpu mode=equiv-obst` | 1 km | Dato | aclaración de medida |
| P4 Tirones | número de fotogramas > 100 ms y su duración | `R-solo-render-*` con variantes | 4 km | Dato | aclaración de medida |

Notas de medida (no cambian umbrales):
1. «Fidelidad frente a la 2D de 2 m de un solo paso de lluvia equivalente» se lee como **la 2D de 2 m con subpasos globales (un solo paso de tiempo para todo el mapa, `int`) con la misma lluvia**: es la referencia de S2 y la que distingue un error del método. La diferencia entre repartir la lluvia y echarla en un paso se informa aparte como dato (no es un error de G, es otra tormenta). Si el usuario quería lo segundo, los números están en la tabla.
2. Hietograma de bloque (intensidad constante): no hay datos de forma aprobados en `clima`; otra forma (triangular) no se mide.
3. Velocidad por presupuesto = 240 ms de GPU por segundo real ÷ (ms por paso × 6 pasos por segundo a 1x), como en el cuarto spike.
4. Estado térmico: cada pasada de GPU guarda su registro de `nvidia-smi` (`resultados/<nombre>.gpu.csv`); en la tabla va la temperatura y el reloj medianos.

Cambios posteriores a los criterios: ninguno en los umbrales. P3 mide la cota elevada de la regla 10 de edificios en vez del búfer de bits (antes de medir P3); la exactitud se comprueba con el balance y con el hash entre dos pasadas y con 2 pasos por fotograma (otra velocidad); «0 unidades en obstáculos» no aplica (el agua puede estar encima del muro). P2 añade el perfil `empty` (solo despachos) y la variante `noreset`, también exacta. P0 se añadió el 2026-11-27 (encargo de la sesión principal) con el criterio que el estado del arte ya había fijado. Su sonda es sin reloj. Las filas de las palancas baratas del CFL (lámina de cara y percentiles) se añadieron tras la primera lectura de P0, como dato.

## Plan
- Se construye: copia de la base v1.1 y de las piezas del cuarto spike (`GpuWaterRender.cs`, `RenderBench.cs`, `GpuIntWaterFused.cs`, `GpuIntWater.cs`, `GpuBench.cs`, `IntWater.cs`, `LtsWater.cs`, `RefWater.cs`, `MultiResWater.cs`, `Escenarios.cs`, `Depresiones.cs`, el valle y la referencia de 0,5 m en caché) sin tocar su carpeta; núcleo de lluvia, hietograma en la gemela y en `tormenta-fid`; variantes del núcleo de G; obstáculos en G y en la gemela; `scripts/run-render.ps1` con registro de `nvidia-smi`.
- Se corta: L (S8), otras máquinas (S10), Terrain3D, interfaz, guardado, 8 km, formas de hietograma distintas del bloque.
- Orden: P0 → P1 → P2 → P3 → P4.
- Tiempo máximo: el de la sesión.
- Código: `prototypes/spike-agua-optimizacion-tormenta/` · Salidas: `prototypes/spike-agua-optimizacion-tormenta/resultados/`

## Piezas copiadas del catálogo y sus defectos conocidos
| Pieza | Origen | Uso aquí | Defectos que se heredan |
|---|---|---|---|
| Base v1.1 (banco, valle, godot) | `prototypes/base` | Arnés, terreno, plantilla Godot | Valle sintético de un cauce sin afluentes; malla sin LOD ni colisión |
| G en el dispositivo principal (`GpuWaterRender`, `RenderBench`) | cuarto spike | Arnés de render y G con R = 3 | Coste según el estado térmico (hasta un 30 %); tirones de ~440 ms sin atribuir |
| G fusionada (`GpuIntWaterFused`) | tercer spike | Texto de los núcleos | Despacho indirecto inutilizable; no igual bit a bit a la gemela |
| Gemela entera (`IntWater`, `SubstepLag`) | spikes 3 y 4 | Referencia de 2 m y gemela de G | — |
| Escenarios de tormenta | spikes 2–4 | Máscara de escorrentía por parches | La fracción de escorrentía es un parámetro, no infiltración |

## Registro de ejecución
| Fecha | Commit | Comando | Resultado (`resultados/`) |
|---|---|---|---|
| 2026-11-27 | cfffc5f (código de P0) | `bench=gpu mode=p0 scenario=pico` y `scenario=storm frac=1 storm-h=0` | `P0-pico.txt`, `P0-tormenta-100-0h.txt` |
| 2026-11-27 | cfffc5f | `scripts/run-render.ps1 -Only T-*` (12 casos) y `-Only T-100-1h -Suffix -b` | `T-*.txt`, `T-*.gpu.csv` |
| 2026-11-27 | cfffc5f | `scripts/run-cpu.ps1` (F-0h … F-6h-vs-0h) | `2026-11-27-F-*.txt` |
| 2026-11-27 | cfffc5f | `scripts/run-p2.ps1` (5 variantes × 3 pasadas) y la comprobación de tb4 | `P-pico-p2-*.txt`, `P-pico-tb4-check.txt` |
| 2026-11-27 | commit de cierre (arnés corregido para 2 pasos por fotograma) | `scripts/run-render.ps1 -Only O-1,O-100,O-10000,O-10000-spf2` y `-Only O-10000,O-10000-spf2 -Suffix -b` | `O-*.txt` |
| 2026-11-27 | commit de cierre | `-Only T-5-1h -Suffix -p4-nosmi-a -NoSmi` y `-Suffix -p4-smi-a` | `T-5-1h-p4-*.txt` |

## Resultados

### P0 — dónde está la lámina que fija el CFL (sin reloj)
G en dispositivo local, R = 3, mismos núcleos que el juego; se lee V, Qx y Qy en los pasos indicados (`resultados/P0-pico.txt`, `resultados/P0-tormenta-100-0h.txt`; la primera lectura del pico, con más pasos, quedó sobrescrita por la segunda, con las métricas de cara y percentiles; sus datos coinciden en los pasos comunes). Balance 0 en las dos.

| Estado | h_max (celda) | Dónde y cómo está esa agua | Subpasos | Subpasos sin el agua quieta (ε_v = 0,01 / 0,03 / 0,1 m/s) | Con la lámina de cara h_f | Percentiles de la lámina (subpasos que darían) | Agua quieta y profunda |
|---|---|---|---|---|---|---|---|
| Pico, paso 240 | 1,40 m | escalón del lecho a 60 celdas de la entrada (x = 59): 1,0 m/s, pendiente de la superficie 0,58 | 170 | 170 / 170 / 170 (×1,00) | 1,40 m (×1,00) | p99 0,75 m (126) · p99,9 0,95 m (142) · p99,99 1,15 m (154); 39 celdas > 1 m | > 1 m: 0 celdas; > 0,3 m y < 0,1 m/s: 2603 celdas, 8,9 % del volumen |
| Pico, paso 840 | 1,38 m | misma zona (x = 54): 0,65 m/s, pendiente 0,45 (en el paso 480 la h_max estaba en x = 459, 1,37 m, 1,1 m/s) | 170 | ×1,00 con los tres ε | ×1,00 | p99 0,75 (126) · p99,9 0,89 (136) · p99,99 1,15 (154); 45 celdas > 1 m | > 1 m: 0; > 0,3 m y < 0,1 m/s: 11,5 % del volumen |
| Tormenta 100 %, paso 5 | 3,22 m | poza al pie de un salto (766, 1780): 1,5 m/s, pendiente 1,6 | 256 | ×1,00 | ×1,00 | p99 0,46 (100) · p99,9 0,90 (138) · p99,99 1,51 (176); 13 celdas > 3 m | < 0,1 m/s y > 1 m: 5 celdas |
| Tormenta 100 %, paso 30 | 4,02 m | la misma poza: 1,05 m/s, pendiente 1,6 | 284 | ×1,00 | ×1,00 | p99 0,88 (136) · p99,9 1,54 (178) · p99,99 2,42 (222); 191 celdas > 2 m, 14 > 3 m | < 0,1 m/s y > 1 m: 339 celdas; > 0,3 m: 22 % del volumen |
| Tormenta 100 %, paso 120 | 3,84 m | la misma poza (768, 1780): 0,99 m/s, pendiente 1,7; otras dos pozas alternan (1344, 238) y (502, 309) | 278 | ×1,00 | ×1,00 | p99 0,99 (144) · p99,9 1,67 (186) · p99,99 2,65 (232); 229 > 2 m, 15 > 3 m | < 0,1 m/s y > 1 m: 490 celdas; 23 % del volumen |

Lectura:
- **La celda que fija el CFL nunca tiene el agua quieta.** En el pico es el cauce que corre, sobre un escalón del lecho cerca de la entrada. En la tormenta son tres pozas al pie de saltos del terreno (la superficie cae 2–3 m en una celda, pendiente 1–1,7), con 0,5–1,5 m/s. Con ningún ε (ni con el segundo criterio, que exige además superficie plana) baja la h_max: ×1,00 en todos los pasos medidos.
- Sí hay agua quieta y profunda en la tormenta (hasta 490 celdas de > 1 m y ~23 % del volumen con < 0,1 m/s y > 0,3 m), pero no es la más profunda: quitarla del CFL no cambia nada.
- Usar la lámina de cara (h_f) en vez de la de celda tampoco cambia nada: la poza desborda por encima de su borde, h_f = h.
- **Lo que fija el CFL son pocas celdas:** si se excluyeran las 15 más profundas (p99,99), los subpasos bajarían ×1,2 en la tormenta y ×1,1 en el pico; si se excluyera el 1 % más profundo, ×2 en la tormenta y ×1,35 en el pico. Es una pista para un paso local por celda o por zona pequeña (no para B).
- **Hipótesis de P0 refutada:** excluir el agua quieta da ×1,00 (se pedía ≥ 2 en la tormenta y ≥ 1,2 en el pico). Según el criterio del estado del arte, **la candidata B se descarta** con este valle.

### P1 — tormenta de 20 mm repartida en horas, G a 2 m con el render (S9)
`scripts/run-render.ps1 -Only T-*`: 4 km, estiaje, 30 pasos antes; ventana medida = lluvia + 1 h; 1 paso por fotograma; agua en el dispositivo principal, R = 3. Velocidad por presupuesto = 240 ÷ (ms × 6). Estado térmico: 63–67 °C y 2460–2475 MHz de mediana en las pasadas con registro (en las cortas de la primera tanda el registro de `nvidia-smi` perdía su búfer; se cambió a una consulta cada 500 ms y la repetición del 100 % 1 h ya lo tiene).

| Escorrentía | Lluvia en | Subpasos med. / máx. | Agua GPU ms med. / p95 / máx. | Velocidad por presupuesto med. / peor | Fotograma ms med. / máx. | Velocidad lograda (todo el fotograma) | Balance |
|---|---|---|---|---|---|---|---|
| 100 % | 1 paso | 270 / 296 | 138,5 / 176,3 / 192,8 | 0,29x / 0,21x | 147 / 328 | 1,11x | 0 |
| 100 % | 1 h | 264 / 298 | 145,1 / 190,0 / 194,6 | 0,28x / 0,21x | 153 / 428 | 1,10x | 0 |
| 100 % | 1 h (repetición) | 264 / 298 | 145,0 / 190,1 / 194,6 | 0,28x / 0,21x | 154 / 383 | 1,10x | 0 |
| 100 % | 3 h | 250 / 288 | 159,6 / 190,2 / 197,4 | 0,25x / 0,20x | 166 / 460 | 1,06x | 0 |
| 100 % | 6 h | 248 / 294 | 165,5 / 190,6 / 201,2 | 0,24x / 0,20x | 170 / 514 | 1,04x | 0 |
| 25 % | 1 paso | 210 / 232 | 95,6 / 106,6 / 109,1 | 0,42x / 0,37x | 100 / 370 | 1,43x | 0 |
| 25 % | 1 h | 201 / 228 | 94,1 / 115,4 / 121,7 | 0,43x / 0,33x | 98 / 376 | 1,49x | 0 |
| 25 % | 3 h | 188 / 238 | 96,7 / 115,7 / 122,5 | 0,41x / 0,33x | 101 / 448 | 1,49x | 0 |
| 25 % | 6 h | 184 / 232 | 95,3 / 116,6 / 125,4 | 0,42x / 0,32x | 101 / 434 | 1,49x | 0 |
| 5 % | 1 paso | 132 / 162 | 38,3 / 41,3 / 43,9 | 1,05x / 0,91x | 40 / 444 | 2,61x | 0 |
| 5 % | 1 h | 140 / 160 | 39,5 / 46,9 / 50,1 | 1,01x / 0,80x | 42 / 437 | 2,91x | 0 |
| 5 % | 3 h | 133 / 168 | 40,0 / 47,8 / 55,3 | 1,00x / 0,72x | 42 / 450 | 2,72x | 0 |
| 5 % | 6 h | 130 / 164 | 39,6 / 47,7 / 50,6 | 1,01x / 0,79x | 42 / 457 | 2,62x | 0 |

- **Determinismo:** las dos pasadas del 100 % 1 h dan el mismo hash (`0xF8D7A5D7C046D075`) y balance 0; las 13 pasadas, balance 0.
- «Velocidad lograda» es la que se vio con todo el fotograma para el agua (sin el tope de 4 ms): es lo que pasaría si el juego le diera al agua todo el fotograma en la tormenta.
- **Repartir la lluvia no abarata la tormenta; la encarece un poco.** Con el 100 % la mediana pasa de 138 ms (en un paso) a 145–165 ms (1–6 h). Con el 25 % y el 5 % no cambia. Causa: el umbral de actividad es de 0,5 mm, así que la primera lluvia (0,06–0,33 mm por paso) activa casi todos los trozos en 2–9 pasos, y los subpasos (180–270) los siguen fijando las pozas de P0, que se llenan igual. Lo que cambia es que la tormenta dura más pasos (6 h + 1 h = 420 pasos lentos en vez de ~60).
- Ninguna cabe a 10x. Con el presupuesto de 4 ms: el 100 % ~0,25x, el 25 % ~0,42x y el 5 % ~1,0x. Ninguno cabe a 1x con el 100 % ni con el 25 %.

**Fidelidad** (`scripts/run-cpu.ps1`, `resultados/2026-11-27-F-*.txt`): 1 km, 100 %, gemela de G (`intlag`, R = 3, subpasos pares) frente a la 2D de 2 m global (`int`) con el mismo hietograma.

| Lluvia en | Error máx. del pico (4 caras) | IoU visible 1 h tras la lluvia | IoU al final de la lluvia | Criterio S2 |
|---|---|---|---|---|
| 1 paso | 4,9 % | 0,981 | — | CUMPLE |
| 1 h | 0,0 % | 0,997 | — | CUMPLE |
| 3 h | 0,0 % | 0,992 | 0,998 | CUMPLE |
| 6 h | 0,8 % | 0,981 | 0,991 | CUMPLE |

- Con la lluvia repartida, la gemela de G es casi idéntica a la referencia: el error que tenía en un paso (4,9 %) venía del frente brusco con el retardo R = 3, y desaparece con intensidades realistas.
- **Dato (otra tormenta, no error del método):** la 2D de 2 m con la lluvia repartida frente a la misma con todo en un paso da picos un 13–23 % menores con 1 h, un 46–61 % menores con 3 h y un 69–77 % menores con 6 h. Echar los 20 mm en un paso exagera mucho la avenida.

### P2 — G en el pico: perfil y palancas
`scripts/run-p2.ps1`: pico, 240 + 600 pasos, 60 fps, 1 paso por fotograma; 5 variantes × 3 pasadas intercaladas (A B C D E ×3); `resultados/P-pico-p2-<variante>-<n>.txt` y `.gpu.csv`.

| Variante | Qué cambia | Agua GPU ms, mediana de cada pasada | Mediana (mín.–máx.) | Hash tras 840 pasos | Balance | Reloj GPU (mediana por pasada) |
|---|---|---|---|---|---|---|
| `fused` (G del cuarto spike) | — | 4,10 / 4,09 / 4,09 | **4,09** (4,09–4,10) | `0xAF7FE9579E4F922E` = G | 0 | 1650 / 1515 / 1560 MHz |
| `noreset` | la activación pone a cero el otro contador (se alternan); desaparece el despacho de reinicio: 9 despachos por ventana en vez de 10 | 4,06 / 3,93 / 4,08 | **4,06** (3,93–4,08) | = G | 0 | 1530 / 1635 / 1545 |
| `tb2` | bloqueo temporal: 2 subpasos por despacho en memoria compartida (halo 2), activación sin reinicio | 4,44 / 4,44 / 4,44 | **4,44** | = G | 0 | 1875 / 1875 / 1875 |
| `tb4` | ídem con 4 subpasos por despacho (halo 4; 2 despachos por ventana de 8) | 4,54 / 4,54 / 4,53 | **4,54** | = G | 0 | 1965 / 2055 / 2025 |
| `empty` (perfil) | mismos despachos y barreras, el núcleo de paso sale al instante | 1,21 / 1,21 / 1,20 | **1,21** | (otro: no calcula) | — | 720 / 825 / 780 |

Temperaturas: 43–51 °C (sin limitación térmica).

- **Perfil:** lanzar los ~208 despachos de un paso de pico (166 subpasos + 21 ventanas × 2) con sus barreras cuesta ~1,2 ms (~6 µs cada uno). El cálculo de caras y volúmenes es ~2,9 ms (**~70 %**). La hipótesis «lo mandan los lanzamientos y las barreras» queda refutada.
- **noreset:** exacto, −0,03 ms de mediana (−0,7 %), dentro de la dispersión entre pasadas. Gana poco porque el despacho que quita es de un solo hilo.
- **Bloqueo temporal (T):** exacto (mismo hash en las 6 pasadas), pero **un 9–11 % más lento**, y eso que su reloj fue más alto. El halo repite trabajo (×1,5 con K = 2 y ×1,74 con K = 4 en celdas·subpaso), la memoria compartida (8 vectores, 18 KB con K = 4) baja la ocupación, y el ahorro solo toca la parte de lanzamientos, que es la menor. Con A = 8 y la regla de paridad, K > 4 no reduce más despachos.
- **Objetivo ≤ 3 ms no alcanzado** con palancas exactas. Ninguna variante cambia de régimen.
- **Hallazgo de medida:** el reloj de la GPU lo fija su gestor de energía según la carga, no la temperatura. Con 4 ms de agua en un fotograma de 16,7 ms va a 1500–2050 MHz; en la tormenta (fotogramas llenos), a 2460–2475; con 2 pasos por fotograma a 30 fps baja a ~1080 MHz y el mismo paso pasa de 4,1 a 6,0 ms (P3). Los ms del pico son, por tanto, ms a reloj reducido. Fijar el reloj (`nvidia-smi -lgc`, con administrador) no se ha hecho: cambia la configuración del sistema.
- **No medidas, con lo que ganarían y a qué renunciarían:**
  - **Trozo de 8×8 o activación cada 16 subpasos:** el cauce del pico es estrecho (~110 000 celdas mojadas en trozos de 256), así que trozos menores quitan celdas secas del cálculo. Renuncia: cambian el conjunto activo y, con él, el resultado (el hash deja de ser el de G). Sigue siendo determinista y exacto en balance, pero pide volver a medir la fidelidad.
  - **q y resto en `half`:** menos tráfico. Renuncia: otro resultado y menos precisión en el caudal; ídem.
  - **Datos intercalados por celda (v, q, r juntos):** sería exacto (misma aritmética). Ganancia incierta, porque el conjunto de trabajo ya cabe en la L2 (32 MB).
  - **Lista de celdas mojadas en vez de trozos:** sería exacta si se escriben los ceros de las caras secas. Es la que más ataca el ~70 % de cálculo, pero es compleja.

### P3 — edificios como obstáculos: cota elevada de la huella
`scripts/run-render.ps1 -Only O-*`: pico; bloque cuadrado sobre el cauce en mitad del mapa (x = 1000), cota = máx(huella) + 2,5 m; puesto en el paso 540 (300 tras la medida) y quitado en el 640; `resultados/O-*.txt`.

| Celdas | Orden en CPU (lista + subida) al poner / quitar | Agua GPU ms del paso de la edición y de los 5 siguientes (poner) | Mediana antes / con obstáculo / después | Hash | Balance |
|---|---|---|---|---|---|
| 1 | 12,6 ms (incluye compilar el núcleo la primera vez) / 0,008 ms | 4,14 · 3,99 · 4,14 · 4,09 · 4,05 · 4,09 | 4,02 / 4,17 / 4,12 | `0xC613B573D297A4F7` | 0 |
| 100 | 2,06 / 0,018 ms | 4,19 · 4,04 · 4,19 · 4,14 · 4,10 · 4,04 | 4,02 / 4,15 / 4,12 | `0x820EB04EEC8E401D` | 0 |
| 10 000 (100×100: presa que corta el valle) | 1,93 / 0,11 ms | 4,18 · 4,08 · 4,25 · 4,22 · 4,17 · 4,22 | 4,02 / **4,36** / 4,03 | `0x5C8E0C20EAC61094` | 0 |
| 10 000, repetición | 2,20 / 0,11 ms | 4,19 · 4,08 · 4,23 · 4,19 · 4,15 · 4,21 | 4,02 / 4,36 / 4,06 | `0x5C8E0C20EAC61094` (= ) | 0 |
| 10 000, 2 pasos por fotograma a 30 fps (otra velocidad) | 2,17 / 0,18 ms | 6,13 · 5,98 · 6,25 · 6,17 · 6,13 · 6,21 (a ~1080 MHz) | 5,80 / 6,61 / 6,26 | `0x5C8E0C20EAC61094` (= ) | 0 |

- **El coste de la edición en GPU no se distingue del ruido** (+0,05–0,1 ms en el paso de la edición, dentro de la dispersión) con 1, 100 o 10 000 celdas. Un despacho que escribe ≤ 10 000 cotas es despreciable frente a los ~208 del paso.
- **Sin obstáculos, el sobrecoste es 0 por construcción:** el núcleo ya lee la cota.
- La orden en CPU cuesta ~2 ms al poner (se construye la lista y se sube; en un juego real la lista ya existiría) y 0,01–0,2 ms al quitar.
- **Lo que sí cuesta es la física:** la presa de 10 000 celdas embalsa el río, el agua más profunda sube los subpasos (máx. 200 frente a 186) y la mediana con la presa sube un 8 %. Al quitarla, la ola de vaciado cuesta 4,4–4,7 ms durante ~6 pasos.
- **Exacta y determinista:** balance 0 en todas las pasadas; el mismo hash en dos pasadas y con 2 pasos por fotograma (las ediciones van por número de paso, no por fotograma). Para que el número de pasos fuera el mismo con 2 pasos por fotograma se corrigió el arnés, que se pasaba un paso; la primera pasada con 2 pasos por fotograma registró 841 pasos y no cuenta para el hash.
- No medido: la equivalencia GPU–gemela con obstáculos (la gemela usaría la misma cota en su `Z`; no hay código nuevo en el núcleo que pueda divergir).

### P4 — tirones de ~440 ms
De los registros que ya había, más dos pasadas del 5 % 1 h con y sin `nvidia-smi` (`resultados/T-5-1h-p4-*.txt`):
- Son fotogramas de 420–515 ms que aparecen **por pasadas enteras**: en todas las de la tormenta de la primera tanda, en la primera ronda de P2 (las 5 variantes, **también `empty`**, que no calcula agua) y en la comprobación de tb4. En las rondas 2 y 3 de P2, en P3 y en las dos pasadas finales del 5 % no hay ninguno.
- Dentro de una pasada afectada son **periódicos**: cada ~38 fotogramas a 60 fps (~0,63 s) en el pico.
- **No son del agua:** salen con el núcleo vacío, y el mismo caso da el mismo hash con y sin tirones.
- **No son de `nvidia-smi`:** la pasada sin él y la pasada con él, seguidas, no tienen tirones.
- No hubo recolecciones de .NET durante la medida (gen0 = gen1 = gen2 = 0).
- **Sin atribuir.** Candidatos que no se han podido separar: otra sesión en paralelo usando la máquina (durante la sesión había un `Banco` de spike-agua-6 en marcha, aunque en la última pasada, también con él, no hubo tirones), el planificador de la GPU de Windows y el gestor de energía. El perfilador de Godot no se ha usado.
- Consecuencia para las medidas: los ms de GPU (marcas de tiempo) no se ven afectados; la «velocidad lograda» por reloj de pared sí (el 5 % 1 h dio 2,91x con tirones y 4,30x sin ellos).

## Hallazgos
1. **P0 descarta B.** La h_max que fija el CFL está en agua que corre: en el pico, el escalón del cauce cerca de la entrada; en la tormenta, pozas al pie de saltos con 0,5–1,5 m/s. Agregar el agua quieta da ×1,00.
2. **Pocas celdas fijan el CFL.** Excluir las 15 más profundas daría ×1,2 en la tormenta; el 1 % más profundo, ×2. Es una pista para un paso local por celda o por zona pequeña, o para la candidata A/C, no para B.
3. **Repartir la lluvia en horas no hace caber la tormenta:** el 100 % queda a 0,24–0,29x, el 25 % a ~0,42x y el 5 % a ~1,0x. La lluvia fina activa casi todo el mapa y los subpasos los siguen fijando las pozas. Sí mejora la física (la avenida es un 13–77 % menor que con todo en un paso) y la fidelidad de la gemela de G frente a la 2D de 2 m (≤ 0,8 %).
4. **G en el pico es ~70 % cálculo y ~30 % despachos.** Las palancas exactas medidas no bajan de ~4,06 ms (noreset) y el bloqueo temporal es más lento. ≤ 3 ms no se alcanza sin cambiar el resultado (trozos menores, otro formato) o sin una reescritura con lista de celdas.
5. **La cota elevada de la regla 10 de edificios cuesta ~0 en la GPU**, y su balance y su hash son exactos a cualquier velocidad. El coste real del edificio es el del agua que desvía o embalsa.
6. **El reloj de la GPU depende de la carga** (1080–2475 MHz): una misma pasada cuesta 4,1 o 6,0 ms por paso según los pasos por fotograma. Cualquier presupuesto en ms debe fijar la carga a la que se mide.
7. **Los tirones de ~440 ms no son del agua** (salen con el núcleo vacío) y van y vienen por pasadas enteras. Siguen sin atribuir.

## Hipótesis
| Hipótesis | Estado | Dato |
|---|---|---|
| (P0) Excluir el agua quieta multiplica Δt por ≥ 2 en la tormenta y ≥ 1,2 en el pico | REFUTADA | ×1,00 en todos los pasos medidos; la h_max está en agua que corre (0,5–1,5 m/s) |
| Con la lluvia repartida en horas, G cabe a ≥ 1x en la tormenta | REFUTADA con el 100 % y el 25 %; CONFIRMADA con el 5 % | por presupuesto: 0,24–0,29x, 0,41–0,43x y 1,00–1,05x |
| Con la lluvia repartida en horas, la gemela de G cumple S2 frente a la 2D de 2 m | CONFIRMADA | pico ≤ 0,8 %, IoU ≥ 0,981 |
| El coste de G en el pico lo mandan los lanzamientos y las barreras, no el cálculo | REFUTADA | despachos ~1,2 ms de 4,1 (~30 %) |
| El bloqueo temporal da el mismo hash que G | CONFIRMADA | tb2 y tb4: `0xAF7FE9579E4F922E` en 6 pasadas; pero un 9–11 % más lento |
| G en el pico baja a ≤ 3 ms con una palanca exacta | REFUTADA (con las medidas) | mejor: noreset, 4,06 ms |
| Los obstáculos cuestan poco en el paso y la edición es exacta y determinista | CONFIRMADA | edición en el ruido (≤ 0,1 ms) con ≤ 10 000 celdas; balance 0; mismo hash en 2 pasadas y a 2 pasos por fotograma |

## Conclusión
**Resultado: PARCIAL.** Lo que se puede decir con datos:
- **P0:** la candidata B (agregar el agua quieta) **no tiene recorrido** con este valle: ×1,00. El CFL lo fijan pocas celdas de agua que corre.
- **P1 (S9):** con G a 2 m y la lluvia repartida en 1–6 h, la tormenta del 100 % y la del 25 % **no caben a 1x** con 4 ms (0,24–0,43x); la del 5 % cabe justo a ~1x. Ninguna llega a 10x. La gemela de G **cumple S2** frente a la 2D de 2 m con los tres hietogramas. Repartir la lluvia cambia mucho la avenida (picos un 13–77 % menores), no el coste.
- **P2:** G en el pico queda en **~4,1 ms** (a 1500–2000 MHz) con las palancas exactas medidas. El bloqueo temporal es exacto pero más lento. Lo que queda para ≤ 3 ms cambia el resultado (trozos menores, `half`) o es una reescritura (lista de celdas).
- **P3:** los edificios como cota elevada **cuestan ~0 en la GPU** y son exactos y deterministas. Cuesta la física que provocan (presas: +8 % de mediana en el pico con 10 000 celdas).
- **P4:** tirones sin atribuir; no son del agua.

Qué gana y a qué se renuncia (sin decidir):

| Opción | Gana | Renuncia |
|---|---|---|
| G tal cual (fused) | Exacta, determinista, fiel; ~10x en el pico (justa) | La tormenta del 100 % y del 25 % a < 1x con 4 ms; margen nulo en el pico |
| G + noreset | −0,7 %, exacta | Nada (cambio pequeño) |
| G + bloqueo temporal | — | +9–11 % de coste: no conviene |
| Trozo 8×8 o activación cada 16 subpasos (no medidas) | Probablemente menos cálculo en cauces estrechos | Hash distinto del de G; hay que volver a medir la fidelidad |
| Lluvia repartida en horas (hietograma) | Física más realista (avenidas un 13–77 % menores) y una gemela más fiel | Más pasos lentos: la tormenta dura 6 h + 1 h en vez de ~1 h |
| Obstáculo por cota elevada (regla 10) | Coste ~0, exacto, rebasable | Nada en el método; el coste es el de la física (presas) |
| Obstáculo por bits + desplazamiento (no medida) | — | Infinito (la regla 10 lo rechaza) y con núcleo de desplazamiento |

## ADR propuesto
Sin cambiar de método (lo decide el usuario), estos datos alimentan:
- **ADR del método del agua:** B queda descartada por P0. La tormenta sigue fuera de presupuesto con G a 2 m aun con la lluvia repartida; las vías que quedan son A (subrejilla, en spike-agua-6), C (semiimplícita) o un paso local por celda o zona pequeña (hallazgo 2).
- **ADR de obstáculos del agua:** la cota elevada por celda, aplicada al empezar el paso con un despacho que la escribe, como mecanismo para edificios y muros. Sin sobrecoste y con el hash a cualquier velocidad.
- **ADR de tiempo o presupuesto:** los ms de GPU deben medirse a una carga fija (el reloj varía entre 1080 y 2475 MHz según la carga).

## Preguntas nuevas
- [PREGUNTA] ¿Se mide la variante con trozos de 8×8 (o activación cada 16 subpasos)? Cambia el hash de G y pide volver a medir la fidelidad. Es la palanca que queda para ≤ 3 ms en el pico.
- [PREGUNTA] ¿Se prueba un paso local por celda o por zona pequeña sobre las pocas celdas que fijan el CFL (p99,99: ×1,2; p99: ×2 en la tormenta)? L (trozos de 16×16) ya se midió y no se adoptó (S8).
- [PREGUNTA] ¿Qué forma tiene el hietograma de diseño (bloque, triangular) y en cuántas horas cae la tormenta de 20 mm? Cambia mucho la avenida (dato de P1) y es de `clima`.
- [PREGUNTA] ¿Con qué carga se fija el presupuesto de 4 ms? El reloj de la GPU depende de ella (hallazgo 6).

## Preguntas abiertas
- [PREGUNTA] falta el TR de los obstáculos del agua (edificios) para `/create-architecture`.
- [PREGUNTA] regla del agua que ocupa una celda cuando se construye encima (desplazada o atrapada): es de diseño.
- [PREGUNTA] presupuesto de coste de una edición de obstáculos: no hay ninguno aprobado (medido: ~0 en GPU).
- [PREGUNTA] ¿Se mide la variante con trozos de 8×8 o activación cada 16 subpasos (cambia el hash de G)?
- [PREGUNTA] ¿Se prueba un paso local por celda o por zona pequeña sobre las celdas que fijan el CFL?
- [PREGUNTA] Forma y duración del hietograma de diseño (dato de `clima`).
- [PREGUNTA] Carga con la que se fija el presupuesto de 4 ms (el reloj de la GPU depende de ella).

## Revisión
(pendiente)
