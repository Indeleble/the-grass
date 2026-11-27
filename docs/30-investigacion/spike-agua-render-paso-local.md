---
titulo: Spike — agua G con el render del juego y lectura asíncrona (S4) y paso local en el tiempo (S5)
sistema: transversal
estado: borrador
fecha: 2026-11-27
relacionados: [docs/30-investigacion/spike-agua-gpu-multirresolucion.md, docs/30-investigacion/spike-agua-metodo-unico.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md]
origen: cuarto spike del agua (cierra las preguntas S4 y S5 del tercero)
resultado: parcial
---

# Spike: ¿cabe G con el render del juego y lectura asíncrona a 10x, y el paso local en el tiempo hace caber la tormenta?

## Pregunta
Dos partes, en orden de prioridad (si una medida se alargaba, la 1 iba primero y la 2 podía quedarse en CPU con su estimación en GPU):
1. **S4.** ¿Cumple G (agua 2D entera dispersa en GPU, núcleo fusionado, despacho directo, del tercer spike) 10x con la mediana en estiaje, primavera y pico **mientras el juego dibuja** el terreno y la lámina de agua a 60 fps, con la lectura de vuelta **asíncrona** (resumen por trozo en cada paso y lámina completa diaria) sin bloquear el fotograma, y con el **mismo hash** entre ejecuciones con el render activo?
2. **S5.** ¿Hace el **paso local en el tiempo por clase de profundidad** (subpasos por trozo, con balance entero exacto y determinismo) que la tormenta de 20 mm quepa a ≥ 1x (y cuánto más) con IoU ≥ 0,9 y error del pico ≤ 5 % frente a la 2D de 2 m con subpasos globales?

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-agua-001 | Método del agua | hidrología, «Pendiente de arquitectura» |
| TR-agua-003 | CPU o GPU, con referencia en CPU | ídem |
| TR-agua-004 | Activación dispersa coherente con lo que leen otros sistemas | ídem |
| TR-agua-007 | Determinismo del agua: orden estable, cantidades discretas | ídem |
| TR-agua-009 | Presupuesto de coste por tick | ídem |
| TR-determinismo-001 | Mundo determinista por semilla | premisas |

## Decisiones que alimenta
ADR del método del agua; ADR de determinismo y unidades del agua; ADR de tiempo (velocidades, pérdida de tiempo real, lectura de vuelta); ADR de tormenta; ADR de asentamiento (sin datos nuevos aquí).

## Restricciones
- Premisas de `CLAUDE.md`: `Simulation` en C# puro sin Godot; RNG con semilla inyectada; sin `DateTime` ni `Random` globales; valores en datos (`sim/agua.params.json`, `sim/valle/valle.params.json`); agua en todo el mapa.
- Decisiones vigentes del usuario (no se reabren): agua 2D en todo el mapa, sin zonas declaradas, mismo resultado a cualquier velocidad; enteros de 0,1 L con balance exacto; 10x = mediana, y en los pasos lentos se pierde tiempo real (S1); fidelidad IoU ≥ 0,9 y pico ≤ 5 % frente a la 2D de 0,5 m en el hidrograma; la tormenta se mide frente a la 2D de 2 m (S2); mapa de 4 km, celdas de 2 m; presupuesto GPU 4 ms por fotograma con la lectura incluida; máquina de referencia la RTX 4070 Laptop; GPU objetivo mínima RTX 3060 de sobremesa o RX 6600 (S6), estimada si no se puede medir.
- ADRs vigentes: ninguno aprobado en este dominio.
- Determinismo: CPU, hash idéntico entre ejecuciones y con 1, 8 y 16 hilos; GPU, hash idéntico entre ejecuciones (entre fabricantes: riesgo anotado, no verificable aquí).
- Máquina de medición (la del tercer spike): portátil i7-13700HX (16 núcleos, 24 hilos), 31,7 GB, NVIDIA GeForce RTX 4070 Laptop GPU (Vulkan 1.4.312), Windows 11 10.0.26300. Consola: .NET 8.0.34, `Release`, afinidad a 16 hilos lógicos (0xFFFF). Godot 4.7.2 mono (.NET 10.0.15), Forward+, con ventana de 1280×720 y driver real.
- Arranque: normal (orden de la sesión principal; criterios fijados por el usuario en el tercer spike y en el encargo de esta sesión, 2026-11-27). Sesión sin usuario delante: las métricas y criterios de abajo son los del encargo; las aclaraciones de medida se anotan como tales.
- Base de spikes: **v1** (`prototypes/spike-agua-render-paso-local/BASE-VERSION.txt`), copiada con `nuevo-spike.ps1` sin `-Partes` (con `-Partes` falla, ya anotado en el tercer spike).

## Opciones
### S4 — G en el `RenderingDevice` principal con lectura asíncrona (propuesta nueva)
El mismo núcleo fusionado de G (texto de shader idéntico al del tercer spike) grabado en el **`RenderingDevice` principal** dentro de cada fotograma (`RenderingServer.CallOnRenderThread`), sin `Submit`/`Sync`: el grafo de render de Godot lo ejecuta con el resto del fotograma. Un núcleo de pintado escribe una textura RGBA32F (`Texture2Drd`, superficie, profundidad máxima y lecho por bloque de 2×2 celdas) que lee el sombreador de vértices de la lámina de agua.
- **Lectura del resumen asíncrona y con retardo fijo.** El paso k copia su resumen por trozo (máximo, salida, cuenta de activos: 125 KB) a un búfer y lo pide con `BufferGetDataAsync`. El paso k fija sus subpasos y los grupos que lanza con el resumen del paso **k − R** (R = 3), nunca con «el último que haya llegado»; si el del paso k − R no ha llegado, el paso no se graba en ese fotograma (se pierde tiempo real, el resultado no cambia). Así el resultado no depende de cuándo llega la lectura. La gemela en CPU (`IntWater` con `SubstepLag = 3` y subpasos pares, método `intlag`) es el mismo algoritmo.
- **Lámina completa** (16 MB) pedida con `BufferGetDataAsync` cada 300 pasos durante la medida (en el juego, diaria: 1440 pasos).
- Variante aislada para comparar: el mismo código en un `RenderingDevice` local con `Submit`/`Sync` y lectura síncrona, con el mismo R.
- Render de la escena: plantilla de la base (`TerrainView`, malla de altura sin LOD) sobre el valle de 4 km a 1 vértice cada 4 m (1 M vértices; variante «pesada» a 2 m, 4 M) más la lámina de agua (plano de 1 M o 4 M vértices con desplazamiento por textura, transparente), luz direccional con sombras. No se usó Terrain3D: la pregunta es la convivencia en la GPU, y la plantilla da una carga de render conocida y medible; Terrain3D queda en el catálogo (S1).
- Ganaría si el agua cabe en 4 ms por fotograma con el render a 60 fps, sin esperas y con el hash idéntico. Se descarta si el render y el agua juntos no sostienen 60 fps o si la lectura asíncrona rompe el determinismo o el balance.

### S5 — Paso local en el tiempo por trozo (L, propuesta nueva)
Sobre la gemela entera (`IntWater`): el paso del mundo se parte en n subpasos finos (CFL global con la lámina más profunda, como G), redondeados a múltiplo de 2^Lmax (Lmax = 3). Cada ventana de activación (8 subpasos finos) cada trozo procesado recibe un nivel L ∈ 0..3 por su propio CFL (misma fórmula y márgenes que la cuenta global) y se rebaja al mínimo de sus 3×3 trozos vecinos. Una cara de nivel Lf (interior: el del trozo; borde: el menor de los dos) se evalúa en los subpasos k con k mod 2^Lf = 0, con dt·2^Lf, y mueve unidades enteras de una vez. Todas las caras de un subpaso leen la misma instantánea de V y cada una se lleva como mucho 1/4 del donante: balance exacto, sin negativos e independiente de los hilos. Código: `sim/LtsWater.cs`.
- Variante de sensibilidad `lts-m1`: margen absoluto del CFL de los niveles de 1 cm en vez de 5 cm (la cuenta global mantiene 5 cm). Es un parámetro técnico, no un criterio.
- Ganaría si la mayor parte del trabajo de la tormenta está en trozos poco profundos. Se descarta si pierde la fidelidad frente a la 2D de 2 m o si el ahorro de trabajo no pasa la tormenta de 1x.
- En GPU: **no construida** (ver Resultados); estimación a partir del trabajo medido en CPU y del rendimiento medido de G en la tormenta.

### Opción más simple que podría bastar
S4: G aislada en un `RenderingDevice` local (como en el tercer spike) en un hilo aparte y la textura del render subida desde la CPU. Se descarta sin medir: la lectura completa de la lámina cuesta 8–9 ms síncrona (tercer spike) y subirla a la textura cada fotograma otro tanto. S5: la 2D global de 2 m perdiendo tiempo real (lo provisional de S3: 0,22–0,90x en GPU).

## Métricas y criterios (del encargo de 2026-11-27 y del tercer spike, fijados antes de medir)
| Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen |
|---|---|---|---|---|---|
| Coste de G por fotograma con render | ms GPU, mediana, p95, máx. | Marcas de tiempo del `RenderingDevice` (`CaptureTimestamp`) antes y después del paso, incluidas las copias del resumen y la petición asíncrona | 4 km, 2 m; estiaje, primavera, pico; 240 pasos de calentamiento + 600 medidos | ≤ 4 ms (mediana) = 10x | usuario (S1, presupuesto) |
| fps del render | fps, ms por fotograma | Reloj propio entre `_Process` (Godot suaviza `delta`); tope de 60 fps sin vsync, y sin tope | ídem; escena ligera (1 M + 1 M vértices) y pesada (4 M + 4 M) | 60 fps sostenidos | usuario |
| Velocidad conseguida | x | pasos del mundo por segundo real ÷ 6 | ídem | ≥ 10x (mediana); en los pasos lentos se pierde tiempo real | usuario (S1) |
| Esperas por la lectura | fotogramas | Fotogramas en los que el resumen del paso k − R no había llegado | ídem | Dato (0 = no bloquea) | aclaración de medida |
| Lámina completa asíncrona | fotogramas de latencia, ms | `BufferGetDataAsync` de V (16 MB) cada 300 pasos; tiempo de fotograma en los fotogramas de petición y llegada; copia en la llamada de vuelta | ídem | No sube el fotograma por encima de 16,7 ms | usuario («sin bloquear el fotograma») |
| Determinismo con render | hash FNV-1a de V, qx, qy | Tras 840 pasos de pico: dos ejecuciones con render, sin tope de fps, escena pesada y en el dispositivo local | 4 km | Idéntico | usuario |
| Balance | unidades | entradas − salidas − almacenado | todas | 0 exacto | usuario |
| Coste de L (CPU) | ms por paso, x | `tormenta --methods lts` y `coste --methods int,lts` (16 hilos) | 4 km, 2 m; tormenta 100/25/5 %, 120 pasos; estiaje, primavera, pico | Dato; la tormenta ≥ 1x en GPU | usuario |
| Fidelidad de L | IoU > 5 cm a 1 h, error del pico en las caras de 248/496/752/992 m | `tormenta-fid --ref int` (1 km, 100 %, 3 h) y `fid` (hidrograma, frente a 0,5 m y a `int`) | 1 km | IoU ≥ 0,9 y pico ≤ 5 % frente a la 2D de 2 m | usuario (S2) |
| Determinismo de L | hash | `det` (1 km, 60 pasos, pico + estiaje + tormenta del 25 %) con 16, 16, 8 y 1 hilos | 1 km | Idéntico | usuario |

Aclaraciones de medida (no cambian umbrales): (1) el coste de G «por fotograma» es el tiempo de GPU entre dos marcas alrededor del paso; con el render en el mismo fotograma, el tiempo total de GPU del fotograma es render + agua + pintado, y se informa también. (2) Con tope de 60 fps la GPU del portátil baja los relojes (ver Hallazgos): el render solo mide 4,5 ms a 60 fps y 1,15 ms sin tope. Por eso se mide con tope (lo que verá el jugador) y sin tope (capacidad). (3) GPU objetivo mínima: **no medida**; se estima por especificaciones y se marca como estimación.

## Plan
- Se construye: copia de la base v1; piezas del tercer spike copiadas (`GpuIntWaterFused.cs`, `GpuIntWater.cs`, `GpuBench.cs`, `IntWater.cs`, `RefWater.cs`, `MultiResWater.cs`, `Escenarios.cs`, `Depresiones.cs`, la carga del valle y la referencia de 0,5 m en caché), sin tocar su carpeta; `godot/GpuWaterRender.cs` (G en el dispositivo principal o local, con resumen asíncrono y retardo fijo), `godot/RenderBench.cs` (escena y medidas), `sim/LtsWater.cs` (L), `IntWater.SubstepLag` (gemela con retardo), `scripts/run-render.ps1`.
- Se corta: Terrain3D, LOD, interfaz, guardado, obras y compuertas, infiltración, 8 km, L en GPU (estimada), GPU objetivo (estimada).
- Orden: S4 primero (render, asíncrono, determinismo), después L en CPU (determinismo y balance → fidelidad → coste).
- Tiempo máximo: el de la sesión.
- Código: `prototypes/spike-agua-render-paso-local/` · Salidas: `prototypes/spike-agua-render-paso-local/resultados/`

## Piezas copiadas del catálogo y sus defectos conocidos
| Pieza | Origen | Uso aquí | Defectos que se heredan |
|---|---|---|---|
| Base v1 (banco, valle, godot) | `prototypes/base` | Arnés, terreno, plantilla Godot | Valle sintético de un cauce sin afluentes; malla de la plantilla sin LOD ni colisión |
| G fusionada (`GpuIntWaterFused`) | tercer spike | Texto de los núcleos (sin cambios) | Despacho indirecto inutilizable (hallazgo 1 del tercer spike); no igual bit a bit a la gemela (`pow` frente a `Cbrt`) |
| Gemela entera (`IntWater`) | tercer spike | Referencia de 2 m y base de L | Hash comprobado idéntico al del tercer spike (`0x11A789106125FB5C`, `S5-det`) |
| Escenarios de fidelidad y tormenta | tercer spike (de S2) | Hidrograma, tormenta | La fracción de escorrentía es un parámetro, no infiltración |
| Referencia de 0,5 m en caché | tercer spike | Hidrograma frente a 0,5 m | La de su `fid-1.txt` (contabilidad corregida, física igual) |

## Registro de ejecución
Máquina de todas las filas: la de Restricciones. Comandos desde `prototypes/spike-agua-render-paso-local/`: GPU con `scripts/run-render.ps1 -Only <nombre>` (Godot `_console.exe --path godot -- bench=render <args>`, con ventana); CPU con `scripts/run-cpu.ps1 -Only <nombre>` (`dotnet sim/bin/Release/net8.0/Banco.dll <orden>`).

| Fecha | Commit | Comando | Resultado (`resultados/`) |
|---|---|---|---|
| 2026-11-27 | 28779d3 + código sin commit (= 94bbab4) | ensayo `bench=render flow=pico warm=60 steps=120` | solo consola: agua 2,27 ms (con las marcas mal escaladas, corregido); y otro ensayo de 240 + 600 pasos con agua **4,10 ms** de mediana (no guardado en archivo) |
| 2026-11-27 | ídem | `run-render.ps1` (todas las de S4) | `R-solo-render-60`, `R-solo-render-libre`, `R-estiaje-60`, `R-primavera-60`, `R-pico-60-a` (+ `R-pico-60.png`), `R-pico-60-b`, `R-pico-local`, `R-pico-libre`, `R-pico-60-pesado`, `R-solo-render-60-pesado` (`R-pico-60-b` y `R-solo-render-60` se sobrescribieron después: ver abajo; los valores de la primera pasada están en §1) |
| 2026-11-27 | ídem | `det --methods int,intlag,lts` | `2026-11-27-S5-det.txt` (sobrescrito por la tanda de 9e22b6a, mismos hashes) |
| 2026-11-27 | ídem | `tormenta-fid --ref int --methods lts,intlag` | `2026-11-27-S5-tormenta-fid-vs-int.txt` (sobrescrito por la tanda, mismos números) |
| 2026-11-27 | 94bbab4 | `tormenta --methods lts`; `tormenta --methods int --fracs 0.05` | `2026-11-27-S5-tormenta-coste-4km-lts.txt`, `2026-11-27-S5-tormenta-coste-4km-int-5.txt` |
| 2026-11-27 | 94bbab4 + `lts-m1` (= 9e22b6a) | `run-cpu.ps1` (todas) | `S5-det`, `S5-fid-ref05`, `S5-fid-vs-int`, `S5-tormenta-fid-vs-int`, `S5-coste-4km`, `S5-tormenta-coste-4km-lts-m1` |
| 2026-11-27 | ídem | `run-render.ps1 -Only R-pico-60-lag1,R-pico-60-lag2,R-pico-60-c,R-pico-60-d,R-pico-60-e,R-primavera-60-b` | los archivos del mismo nombre |
| 2026-11-27 | 9e22b6a | `run-render.ps1 -Only R-solo-render-60,R-pico-60-b,R-pico-60-gclow,R-solo-render-60-gclow` (con registro de fotogramas largos y recolecciones) | los archivos del mismo nombre (`R-pico-60-b` y `R-solo-render-60`, segunda y tercera pasada) |

## Resultados

### 1. S4 — G con el render del juego (4 km, celda 2 m, R = 3, 60 fps de tope, escena ligera salvo indicación)
Presupuesto: 4 ms de GPU por fotograma a 60 fps = 1 paso por fotograma a 10x. Velocidad por presupuesto = 240 ms ÷ (ms por paso × 6 pasos/s).

| Escenario | Agua, ms GPU por paso: mediana (p95; máx.) | Velocidad por presupuesto: mediana / peor paso | Render (viewport), ms GPU | Pintado, ms GPU | Subpasos | fps (mediana) | Esperas | Balance | ¿10x con la mediana? |
|---|---|---|---|---|---|---|---|---|---|
| Estiaje | 0,96 (0,97; 3,61) | **41,6x** / 11,1x | 1,33 | 0,37 | 88 | 60 | 0 | 0 | **Sí** |
| Primavera, 1.ª pasada | 2,79 (3,10; 3,23) | **14,3x** / 12,4x | 1,36 | 0,19 | 160 (máx. 176) | 60 | 0 | 0 | **Sí** |
| Primavera, 2.ª pasada | 3,93 (4,26; 4,77) | **10,2x** / 8,4x | 1,86 | 0,19 | ídem | 60 | 0 | 0 | Sí (justo) |
| Pico, 8 pasadas | 3,13 · 3,14 · 3,95 · 4,02 · 4,06 · 4,06 · 4,08 · 4,08 → **mediana de las pasadas 4,04** (máx. por pasada 3,66–6,32) | **12,8x** (las 2 primeras) a **9,8x** (las 6 últimas); mediana de las pasadas **9,9x** / peor paso 6,3–10,9x | 1,36–1,79 | 0,19 | 166 (máx. 180) | 60 | 0 | 0 | **En el límite**: sí en 3 de 8 pasadas |
| Pico sin tope de fps | 3,17 (3,39; 3,69) | 12,6x / 10,9x | 1,37 | 0,19 | 166 | **180** | 0 | 0 | Sí |
| Pico, escena pesada (4 M + 4 M vértices) | 3,16 (3,38; 3,67) | 12,7x / 10,9x | 4,77 | 0,55 | 166 | 60 | 0 | 0 | Sí |
| Pico, `RenderingDevice` local aislado (R = 3, síncrono) | 4,12 por paso de reloj de pared (envío + espera 3,57) | 9,7x / 6,1x | — | — | 166 | — | — | 0 | No |
| Referencia: tercer spike, local, R = 1 | 3,10 (envío + espera 2,64) | 12,9x / 8,5x | — | — | 166 | — | — | 0 | Sí |

- **GPU total por fotograma en pico**: render 1,4–1,8 + agua 3,1–4,1 + pintado 0,2 ≈ **4,7–6,1 ms** (ligera); **8,5 ms** (pesada). En todas las pasadas el fotograma mediano es 16,66 ms (60 fps sostenidos) y la CPU graba el paso en 0,22 ms (mediana; máx. 0,76).
- **Render solo** (sin agua): 60 fps; viewport 4,5–4,7 ms con tope de 60 fps y 1,15 ms sin tope (664 fps); pesada 4,6 ms con tope. Con agua, el mismo render baja a 1,4–1,8 ms: la GPU sube los relojes al tener más trabajo (hallazgo 2).
- **Lectura asíncrona del resumen** (125 KB por paso): con R = 3 y R = 2, **0 esperas** en todas las pasadas; con R = 1, el paso k no tiene el resumen del k − 1 y espera en 1 de cada 2 fotogramas (600 esperas en 1200 fotogramas): 4,7x conseguida. La llamada de vuelta llega en 1 fotograma (la lámina completa también).
- **Lámina completa asíncrona** (16 MB, 2 peticiones por pasada): latencia **1 fotograma** en todas; copia en la llamada de vuelta 1,8–4,2 ms en el hilo principal; el fotograma de la petición y el de la llegada miden 16,6–16,8 ms (con tope) y 5,6–5,7 ms (sin tope, mediana 5,57): **no bloquea el fotograma**. La lectura síncrona costaba 7,9–9,5 ms (tercer spike).
- **Velocidad conseguida en tiempo real**: 10,0x en una pasada; 6,2–9,6x en las demás, por **tirones de ~440 ms** que aparecen también **sin agua** (2 por pasada al principio de la sesión, 12–16 al final; 0 recolecciones de .NET durante la medida, con y sin `SustainedLowLatency`). No se atribuyen al agua (hallazgo 3).
- **Captura**: `resultados/R-pico-60.png` (lámina del pico sobre el valle de 4 km). Verificación visual del usuario: pendiente.

### 2. S4 — Determinismo con render
| Ejecución (pico, 840 pasos, R = 3) | Hash | Balance |
|---|---|---|
| 60 fps, ligera: pasadas a, b (×3), c, d, e, con `gc=low` | `0xAF7FE9579E4F922E` | 0 |
| Sin tope de fps | `0xAF7FE9579E4F922E` | 0 |
| Escena pesada | `0xAF7FE9579E4F922E` | 0 |
| `RenderingDevice` local, sin render, síncrono | `0xAF7FE9579E4F922E` | 0 |
| R = 2 / R = 1 (otro algoritmo: otra cuenta de subpasos) | `0xC5C9E394D8E01513` / `0xE8DAE7EA00E33E82` | 0 |

**Idéntico** con y sin render, con y sin tope de fps, con la escena ligera y la pesada y entre el dispositivo principal y el local: el resultado no depende de cuándo llega la lectura. Estiaje: una pasada (`0x63BF9FFBBB69D49F`). Primavera: `0x6F115547C91A800B`, idéntico en sus 2 pasadas.

### 3. S4 — Efecto del retardo R = 3 en la fidelidad (gemela `intlag` frente a `int`, CPU)
| Escenario (1 km) | `intlag` (R = 3, subpasos pares) | `intpar` (R = 1, subpasos pares) |
|---|---|---|
| Hidrograma frente a 0,5 m | pico ≤ 0,2 %, IoU 0,929 (= `int`) | ídem |
| Hidrograma frente a `int` | 0,0 %, IoU 1,000 | 0,0 %, IoU 1,000 |
| Tormenta 100 % frente a `int` | pico **+4,9 %** (cara de 248 m), IoU 0,981: cumple, en el límite | pico 0,1 %, IoU 0,997 |

El retardo no cambia nada en el cauce; en la tormenta, mientras las láminas crecen, la cuenta de subpasos de hace 3 pasos se queda corta (paso más largo) y el pico de la primera cara sube un 4,9 %.

### 4. S5 — Paso local en el tiempo (L) en CPU
**Determinismo y balance** (`S5-det`, 1 km, 60 pasos con tormenta del 25 %): `lts` `0x5FC9DF8D8EBC08E7` y `lts-m1` `0x35CF09F12AFDA900`, **idénticos con 16, 16, 8 y 1 hilos**; balance **0 exacto** en todas las ejecuciones de L (también a 4 km).

**Fidelidad** (1 km):
| Candidata | Tormenta 100 % frente a `int`: error del pico 248/496/752/992 m | IoU > 5 cm a 1 h | Volumen a 3 h (`int` 2246 m³) | Hidrograma frente a `int` | Hidrograma frente a 0,5 m | ¿Cumple (S2)? |
|---|---|---|---|---|---|---|
| `lts` (margen 5 cm) | −0,1 / +0,1 / 0,0 / −1,4 % | **0,996** | 2242 | 0,0 %, IoU 1,000 | ≤ 0,2 %, IoU 0,929 | **Sí** |
| `lts-m1` (margen 1 cm, sensibilidad) | −0,3 / 0,0 / 0,0 / −2,5 % | **0,996** | 2240 | 0,0 %, IoU 1,000 | ≤ 0,2 %, IoU 0,929 | **Sí** |

**Coste** (4 km, 16 hilos, ms por paso, mediana; trabajo = celdas·subpaso equivalentes en el peor paso):
| Escenario | `int` (2D global) | `lts` | `lts-m1` | Trabajo `int` / `lts` (/ `lts-m1`) | Ahorro de trabajo | Velocidad CPU de `lts` |
|---|---|---|---|---|---|---|
| Tormenta 100 % | 4405 (tercer spike) | **2391** | 2308 | 1045 M / 443 M (/ 426 M) | **2,36x** (2,45x) | 0,02x |
| Tormenta 25 % | 2425 (tercer spike) | **1382** | 1257 | 732 M / 306 M (/ 274 M) | **2,39x** (2,67x) | 0,03x |
| Tormenta 5 % | 793 (tercer spike); **809** repetido aquí | **561** | — | 221 M / 137 M | **1,62x** | 0,07x |
| Estiaje | 41,3 | 46,3 | — | 11,5 M / 11,6 M | 1,0x | 0,90x (int 1,01x) |
| Primavera | 151,1 | 166,3 | — | 32,0 M / 31,7 M | 1,0x | 0,25x (int 0,28x) |
| Pico | 178,8 | 199,9 | — | 35,9 M / 36,5 M | 1,0x | 0,21x (int 0,23x) |

- Niveles (acumulado de la tormenta del 100 %, `lts`): 9,5 / 57,3 / 23,7 / 9,5 % de los trozos procesados en los niveles 0 / 1 / 2 / 3. En el cauce: 96–100 % en el nivel 0 (el agua del cauce es la profunda).
- El peor paso de `lts` al 100 % midió 1083 s: **pausa de la máquina** (el resto de pasos, 2,3–4,2 s); su máximo no se usa.
- Desigualdad: L cuesta un 10–12 % más que `int` en el cauce (comprobaciones de nivel por cara) y no ahorra nada ahí.

### 5. S5 — L en GPU (ESTIMACIÓN, NO MEDIDO)
L no se construyó en GPU (se priorizó S4). Estimación: la tormenta de G es de trabajo (en pico, 166 despachos cuestan 2,6 ms; en la tormenta, 280 cuestan 215 ms), así que el tiempo se escala con el ahorro de trabajo medido en CPU, y se toma como cota optimista (en GPU, L sigue lanzando un despacho por subpaso fino, y los trozos que no tocan salen pronto):
| Tormenta | G medida (tercer spike, aislada) | L estimada | `lts-m1` estimada | ¿≥ 1x? |
|---|---|---|---|---|
| 100 % | 179,5 ms: 0,22x | ~76 ms: **~0,53x** | ~73 ms: ~0,55x | No |
| 25 % | 119,4 ms: 0,34x | ~50 ms: **~0,80x** | ~45 ms: ~0,89x | No |
| 5 % | 44,4 ms: 0,90x | ~27 ms: **~1,5x** | — | Sí |
Con el render a la vez y los relojes de las últimas pasadas (hallazgo 2) habría que sumar ~2 ms de render y hasta un 30 %.

### 6. GPU objetivo mínima (ESTIMACIÓN, NO MEDIDO)
Especificaciones: RTX 4070 Laptop, 4608 núcleos, 256 GB/s, 15,6 TFLOPS FP32 a 1695 MHz (más con más potencia) ([TechPowerUp vía technical.city](https://technical.city/en/video/GeForce-RTX-4070-mobile), [LaptopMedia](https://laptopmedia.com/video-card/nvidia-geforce-rtx-4070-laptop-110w/)); RTX 3060 de sobremesa, 3584 núcleos, 360 GB/s, 12,7 TFLOPS; RX 6600, 1792 sombreadores, 224 GB/s (más 32 MB de Infinity Cache), 8,9 TFLOPS ([technical.city](https://technical.city/en/video/GeForce-RTX-3060-vs-Radeon-RX-6600)). G es sensible a la cuenta de despachos y a la memoria; se estima la 3060 entre 0,8 y 1,2 veces el tiempo de la referencia y la RX 6600 entre 1,2 y 1,8 veces:
| GPU | Pico (agua, desde 4,04 ms) | Velocidad estimada | Estiaje (desde 0,96 ms) |
|---|---|---|---|
| RTX 3060 | 3,2–4,8 ms | **~8–12x** | ~35–52x |
| RX 6600 | 4,8–7,3 ms | **~5,5–8x** | ~23–35x |
Entre fabricantes, además, el determinismo no está verificado (riesgo del tercer spike).

NO MEDIDO: L en GPU; GPU objetivo; Terrain3D en la escena (se usó la plantilla de la base); juego con más carga de render (edificios, vegetación, sombras de muchos objetos); 8 km; tormenta con el render a la vez (la tormenta se midió en CPU y, en GPU, solo en el tercer spike aislada); determinismo entre fabricantes; la causa de los tirones de 440 ms.

## Hallazgos
1. **La lectura asíncrona con retardo fijo funciona y es determinista.** Con `BufferGetDataAsync` del resumen por trozo y R = 3 (R = 2 también), no hay ni una espera y el hash es idéntico con render, sin render, con y sin tope de fps y entre el dispositivo principal y el local. El resultado deja de depender de cuándo llega la lectura. La lámina completa (16 MB) llega en 1 fotograma sin subir el tiempo de fotograma. Con R = 1 se espera en la mitad de los fotogramas.
2. **El portátil cambia los relojes de la GPU según la carga y su estado térmico, y eso mueve el coste de G hasta un 30 %.** El render solo mide 4,5 ms a 60 fps y 1,15 ms sin tope; con agua, 1,4 ms. G en pico midió 3,1 ms en las primeras pasadas y 4,0–4,1 ms en las de después de las tandas largas de CPU (mismo código y mismo hash). La mediana de G en pico queda **en el límite de 4 ms** (9,8x–12,8x según la pasada).
3. **Tirones de ~440 ms ajenos al agua.** Aparecen también sin agua y sin recolecciones de .NET; su frecuencia creció durante la sesión (2 → 16 por 10 s). Hacen que la velocidad conseguida en tiempo real sea 6,2–10x aunque el presupuesto por fotograma dé 9,8–12,8x. No se han atribuido (sospecha: energía o térmica del portátil, u otros procesos de la máquina).
4. **G en el dispositivo principal no es más cara que aislada**, y es más barata que la variante local con R = 3 (4,12 ms de reloj de pared): el render y el agua comparten el fotograma sin esperas de la CPU. La GPU total del fotograma en pico es 4,7–6,1 ms (ligera) y 8,5 ms (pesada) de 16,7.
5. **El retardo de la lectura se paga en la tormenta**: con R = 3 el pico de la primera cara sube un 4,9 % frente a la 2D de 2 m (en el límite del criterio); en el cauce, nada.
6. **El paso local en el tiempo conserva todo (balance, determinismo, fidelidad: pico ≤ 2,5 %, IoU 0,996) pero solo ahorra 2,4 veces el trabajo de la tormenta**, porque el nivel de un trozo lo fija su agua más profunda: en 16×16 celdas casi siempre hay una vaguada con decenas de cm, y el 3×3 extiende los niveles finos. El margen de 1 cm apenas cambia nada (2,45–2,67x). En el cauce no ahorra y cuesta un 10–12 % más.
7. **La tormenta sigue sin caber a 1x** salvo con poca escorrentía: L en GPU, estimada, daría ~0,5x (100 %), ~0,8x (25 %) y ~1,5x (5 %).

## Hipótesis
| Hipótesis | Estado | Dato |
|---|---|---|
| G cabe en 4 ms por fotograma con el render del juego a 60 fps (mediana, pico) | **NO PROBADA del todo: en el límite** (3,1–4,1 ms; 3 de 8 pasadas ≤ 4 ms; mediana de las pasadas 4,04 ms = 9,9x) | §1, hallazgo 2 |
| El render sostiene 60 fps con G a la vez | CONFIRMADA (fotograma mediano 16,66 ms en todas; GPU total 4,7–8,5 ms) | §1 |
| La lectura asíncrona no bloquea el fotograma | CONFIRMADA (0 esperas con R ≥ 2; lámina completa en 1 fotograma, sin subir el fotograma) | §1 |
| El determinismo se mantiene con render y lectura asíncrona | CONFIRMADA (mismo hash en 11 ejecuciones de pico de 4 configuraciones, y en las 2 de primavera) | §2 |
| El paso local conserva balance, determinismo y fidelidad | CONFIRMADA | §4 |
| El paso local hace caber la tormenta a ≥ 1x | **REFUTADA por estimación** al 100 % y al 25 % (~0,5x y ~0,8x); CONFIRMADA por estimación al 5 % (~1,5x); NO PROBADA en GPU | §5 |
| G cumple 10x en la GPU objetivo mínima | NO PROBADA; por estimación, la 3060 ~8–12x y la RX 6600 ~5,5–8x en pico | §6 |

## Conclusión
**Resultado: PARCIAL.** S4 queda respondida en la máquina de referencia (con una medida en el límite y una variación de la máquina que no se pudo controlar); S5 queda respondida en CPU y estimada en GPU; la GPU objetivo no se midió.

**Respuesta a la pregunta:**
1. **S4: G convive con el render.** El render sostiene 60 fps, la lectura del resumen y la de la lámina completa son asíncronas sin una sola espera (R = 3), el balance es exacto y el hash es idéntico con y sin render. Lo que queda en el límite es el coste en pico: **3,1–4,1 ms por paso (9,8–12,8x)**, según el estado térmico del portátil; estiaje (41x) y primavera (10–14x) cumplen. En la GPU objetivo mínima, por estimación, el pico quedaría **por debajo de 10x** (3060 ~8–12x, RX 6600 ~5,5–8x): con la regla S1 se perdería tiempo real en las crecidas.
2. **S5: el paso local en el tiempo no hace caber la tormenta.** Conserva todo, pero ahorra ~2,4 veces el trabajo de la tormenta (1,8 veces el tiempo en CPU); en GPU daría ~0,5x con el 100 % de escorrentía y ~0,8x con el 25 % (estimación). Solo con el 5 % pasa de 1x (~1,5x), donde G sola ya está en 0,9x. En el cauce no ahorra y cuesta un 10–12 % más.

**Opciones ordenadas por los datos** (la decisión es del usuario):
- Método: **G en el `RenderingDevice` principal con resumen asíncrono y retardo fijo R = 3** es la única que cumple el cauce a ~10x con el render; la variante local síncrona da 9,7x y bloquea la CPU; M (CPU) no pasa de 2,9x.
- Tormenta: **perder tiempo real** (lo provisional de S3) con G sola (0,22–0,90x) o con G + L (~0,5–1,5x, estimado; un 10–12 % más caro en el cauce y más código), o reabrir el escenario de la tormenta (20 mm en un solo paso es el caso extremo; con un hietograma real las láminas crecerían más despacio, no medido).
- Antes de aprobar el ADR del método conviene medir en una máquina de sobremesa (tirones y relojes) y en una GPU de la gama objetivo, o rebajar el objetivo de 10x en crecida.

## ADR propuesto
- **ADR del método del agua** (transversal; TR-agua-001, 003, 004, 009): G en el `RenderingDevice` principal del juego, núcleo fusionado, despacho directo, textura de pintado leída por el render; gemela en CPU obligatoria. Alternativas a llevar: G local síncrona, M (CPU), G + L. Consecuencias: el agua comparte la GPU con el render (4,7–8,5 ms de GPU total en pico con esta escena); dependencia de Vulkan/compute en Godot 4.7.2; GPU mínima con 10x en crecida no garantizada.
- **ADR de determinismo y unidades del agua** (TR-agua-007, TR-determinismo-001): enteros de 0,1 L; subpasos y grupos del paso k fijados con el resumen del paso k − R (R fijo, de datos); la llegada de la lectura nunca cambia el resultado; sin despacho indirecto; si L entra, niveles por trozo cada ventana de activación con la instantánea común de V.
- **ADR de tiempo** (con `partida/tiempo`): 1 paso por fotograma a 10x; el paso que no tiene su resumen no se graba (se pierde tiempo real); lámina completa asíncrona (1 fotograma) para los sistemas que la lean, diaria; qué velocidad máxima se promete en crecida y en tormenta según la GPU.
- **ADR de tormenta** (TR-agua-004, 009): perder tiempo real (G sola o G + L) frente a revisar el escenario de lluvia; el criterio S2 (frente a la 2D de 2 m) lo cumplen G, L y la gemela con retardo.
- **ADR de asentamiento** (TR-agua-010): sin datos nuevos.

## Preguntas nuevas
- S7. ¿Se acepta que en la GPU mínima (estimada) el pico no llegue a 10x y se pierda tiempo real en crecidas, o se sube la GPU mínima, o se rebaja el objetivo en crecida? `[PREGUNTA]`
- S8. ¿Se adopta L (paso local) para la tormenta pese a ganar solo ~2,4x y costar un 10–12 % en el cauce? `[PREGUNTA]`
- S9. ¿Se mide la tormenta con un hietograma (lluvia repartida en horas) en vez de 20 mm en un paso? `[PREGUNTA]`
- S10. ¿Se repiten las medidas de S4 en una máquina de sobremesa y en una GPU de la gama objetivo antes del ADR del método? `[PREGUNTA]`
- S11. R = 2 o R = 3 (R = 2 sin esperas aquí, menos margen en máquinas lentas; R = 3 sube el pico de la tormenta un 4,9 %). `[PREGUNTA]`

## Preguntas abiertas
S7–S11 (arriba).

## Revisión
No se ha lanzado el agente `technical-director` (sesión sin usuario; no se pidió). Autorrevisión:
- **¿La medición es justa?** Mismo terreno, semilla, caudales, unidad, trozo, intervalo de activación y núcleo de shader que el tercer spike; L y `int` con la misma cara, la misma activación y la misma salida. Desigualdades: (1) la máquina no fue estable: el coste de G varió un 30 % entre pasadas y aparecieron tirones ajenos al agua que crecieron durante la sesión; se informan todas las pasadas y la mediana de las pasadas, no la mejor. (2) La tormenta en GPU es del tercer spike (aislada), no con el render. (3) L en GPU es una estimación proporcional al trabajo, optimista. (4) La escena es más ligera que el juego. (5) Los costes de `int` en la tormenta del 100 y el 25 % son del tercer spike (el del 5 % se repitió: 809 frente a 793 ms).
- **¿La conclusión se sigue de los datos?** Determinismo, balance, esperas, lectura de la lámina, fidelidad y ahorro de trabajo de L, sí. «G cumple 10x con el render» solo se sostiene en el límite y en esta máquina. Las cifras de la GPU objetivo y de L en GPU son estimaciones y están marcadas.
- **Errores del spike detectados y corregidos:** las marcas de tiempo de la GPU vienen en nanosegundos (el primer ensayo las dividía como microsegundos); el `delta` de Godot está suavizado (se mide con reloj propio); el primer formato de los niveles de L se sustituyó por otro equivalente (mismos niveles; se comprobó que no cambian los resultados).

## Propuestas para la base (para la sesión principal)
- Catálogo (no base): `godot/GpuWaterRender.cs` (G en el dispositivo principal, resumen asíncrono con retardo fijo, textura de pintado) y `godot/RenderBench.cs` (escena con lámina de agua por textura, marcas de tiempo de GPU, reloj propio de fotograma, fotogramas largos y recolecciones); `sim/LtsWater.cs` (paso local, sin ganancia suficiente para la tormenta); `IntWater.SubstepLag`.
- Nota para la plantilla Godot de la base: con tope de fps, `ViewportGetMeasuredRenderTimeGpu` refleja relojes bajos de la GPU; medir también sin tope. Las marcas de `GetCapturedTimestampGpuTime` vienen en ns.
