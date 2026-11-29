---
titulo: Spike — tormenta de G repartida en varios fotogramas y G exacta más rápida en el pico
sistema: transversal
estado: borrador
fecha: 2026-11-29
relacionados: [docs/30-investigacion/sintesis-agua.md, docs/30-investigacion/spike-agua-cfl-local-acequias.md, docs/30-investigacion/spike-agua-optimizacion-tormenta.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md]
origen: noveno spike del agua (sesión en paralelo spike-agua-9, sin usuario delante); decisión del usuario del 2026-11-29 (paquete P1 = G) y decisión 4 (b) de la síntesis
resultado: "sin decidir; el reparto por subpasos da 60 fps con el mismo hash (tormenta del 100 %: 0,65x con 10 ms de agua por fotograma y 0,19x con 4 ms, frente a 1,2x a 7 fps); ninguna de las 3 optimizaciones exactas gana ≥ 5 % en el pico (la mejor, empaquetar q y resto: −2,9 % en el pico y −6,7 % en la tormenta); con α = 0,85 la equivalencia G–gemela con obstáculo baja a IoU 0,95"
---

# Spike: ¿puede G repartir un paso de tormenta entre varios fotogramas a 60 fps con el mismo hash, y hay optimizaciones exactas que bajen el pico?

## Pregunta
Tres partes (lista cerrada del encargo):
1. **Tormenta en varios fotogramas (W4).** Si los subpasos de un paso de agua se reparten entre N fotogramas, ¿se mantienen 60 fps con el render y el **mismo hash** que con un paso por fotograma? ¿Qué velocidad real se consigue en la tormenta del 100 / 25 / 5 % repartida en 3 h con α = 0,85?
2. **G exacta más rápida en el pico** (hoy ~3,7 ms con α = 0,85). Como mucho 3 optimizaciones que **no cambien el hash**. Se mantienen solo las que ganen ≥ 5 %.
3. **Equivalencia** de G con las optimizaciones frente a la gemela de CPU: hash y balance.

## Requisitos que lo motivan
| TR | Requisito |
|---|---|
| TR-agua-001 | Método del agua |
| TR-agua-003 | CPU o GPU, con referencia en CPU |
| TR-agua-007 | Determinismo del agua |
| TR-agua-009 | Presupuesto de coste por tick |
| TR-determinismo-001 | Mundo determinista por semilla |

## Decisiones que alimenta
ADR del método del agua (P1 = G), ADR de tiempo y presupuesto (qué pasa con la tormenta en pantalla: decisión 4 de la síntesis; excepción a S1 para el agua) y ADR de tormenta.

## Restricciones
- Decisión del usuario (2026-11-29): **paquete P1 = G** (2D explícita a 2 m en GPU, núcleo fusionado, despacho directo, enteros de 0,1 L, R = 3, **α = 0,85 en datos**, tormenta de diseño repartida en 1–3 h).
- Lo ya decidido en `sintesis-agua.md` §1 no se reabre. S1 dice que un paso no se reparte entre fotogramas: esta parte 1 mide la excepción (b) de la decisión 4, sin adoptarla.
- Determinismo: mismo hash en la misma máquina; gemela en CPU por tolerancia (`pow` frente a `Cbrt`).
- Máquina (única de referencia): portátil i7-13700HX, 31,7 GB, RTX 4070 Laptop (Vulkan), Windows 11. Godot 4.7.2 mono, Forward+, ventana 1280×720.
- **Carga fija de la GPU**: todo con el render, tope de 60 fps y, fuera de la parte 1, 1 paso por fotograma. `nvidia-smi` cada 500 ms (temperatura y reloj) en cada pasada.
- Esta sesión es la única que mide tiempos; `scripts/estado-maquina.ps1` anota otros procesos en cada pasada.
- Sesión sin usuario delante: métricas y criterios del encargo, fijados aquí antes de medir.
- Base de spikes: v1.1 (`BASE-VERSION.txt`), copia del prototipo de `spike-agua-cfl-local-acequias` sin sus resultados.

## Opciones
### Parte 1 — reparto por subpasos
Un paso del mundo son n subpasos (n fijado con el resumen del paso k − R, como siempre). Hoy se graban los n en un fotograma. Con el reparto, cada fotograma graba un trozo de subpasos (múltiplo de la ventana de activación, 8) y el resumen se pide al acabar el último. La secuencia de despachos es la misma: el resultado no depende de dónde se corta.
- El tamaño del trozo lo fija un **presupuesto de ms de agua por fotograma** (`frame-ms=`), con un regulador que estima los ms por subpaso con las marcas de tiempo de la GPU de los fotogramas anteriores. El reloj no entra en el resultado, solo en dónde se corta.
- Tope de velocidad: como mucho 1 paso empezado por fotograma (= 10x).
- Presupuestos medidos: **4 ms** (el aprobado) y **10 ms** (lo que deja el fotograma de 16,7 ms con el render).
- Referencia: la misma tormenta con un paso por fotograma (`split=off`).

### Parte 2 — optimizaciones exactas (3 como máximo)
Perfil de partida (S-5 P2): ~70 % cálculo y ~30 % despachos; quitar el despacho de reinicio (−0,7 %) y el bloqueo temporal (+9–11 %) ya están medidos y no se repiten.
- **`shm` — memoria compartida para leer vecinos.** Cada hilo carga su V y su z en memoria compartida del grupo; las caras este y sur leen al vecino de ahí (salvo en el borde del trozo). De 6 lecturas globales por celda a 2, a cambio de una barrera más.
- **`pack` — caudal y resto empaquetados.** q y resto de las dos caras en un `vec4` por celda: 1 lectura y 1 escritura en vez de 4 y 4; 2 buffers en vez de 8.
- **`const` — constantes del mapa en el núcleo.** Tamaño de rejilla, trozos, dx, g, n² y umbrales como literales al compilar el shader en vez de constantes de empuje: sin divisiones enteras por variable.
- Se miden las 8 combinaciones (ninguna, cada una, pares y las tres) para que la combinación de las que ganen esté medida.
- No medidas (quedan en «Pendiente»): tamaño de grupo distinto del trozo, lista de celdas mojadas, lanzar menos grupos vacíos.

### Parte 3 — equivalencia
`bench=gpu mode=equiv2` a 1 km (hidrograma, lluvia de 20 mm en 1 h, obstáculo) con α = 0,85, para `fused` y para cada combinación.

## Métricas y criterios (fijados el 2026-11-29, antes de medir)
| Parte | Métrica | Cómo se mide | Criterio | Origen |
|---|---|---|---|---|
| 1 | Hash y balance tras la tormenta | `RESULT` de `T-<frac>-3h` con `split=on` frente a `split=off` | **Hash idéntico**, balance 0 | Encargo |
| 1 | Fotograma (mediana, p95, fotogramas > 20 ms) | `FRAME ms` | Mediana ≤ 16,9 ms (60 fps) y p95 ≤ 20 ms | Encargo (60 fps); el p95 es aclaración de medida |
| 1 | ms de agua en GPU por fotograma (mediana, p95) | `WATER GPU ms` | Dato; se compara con el presupuesto pedido (4 y 10 ms) | Presupuesto de 4 ms |
| 1 | Velocidad real conseguida | `SPEED achieved` (pasos por segundo real / pasos a 1x) | Dato (no hay umbral aprobado para la tormenta) | Encargo |
| 2 | ms de agua en GPU por paso en el pico, mediana de 600 pasos | `P-pico`, α = 0,85, 60 fps, 1 paso por fotograma, 3 pasadas intercaladas; mediana de las 3 | Se mantiene si gana **≥ 5 %** frente a `fused` en la misma tanda | Encargo |
| 2 | Hash tras 840 pasos | `RESULT` | **Idéntico al de `fused`**; si no, la variante se descarta | Encargo |
| 2 | Tormenta del 100 % en 3 h, un paso por fotograma | `T-100-3h`, 2 pasadas, variantes sueltas y las tres juntas | Dato | — |
| 3 | Hash de G optimizada frente a G | `gpu_hash` de `equiv2` por escenario | Idéntico al de `fused` | Encargo |
| 3 | G frente a la gemela | `equiv2`: diferencia de volumen, IoU > 5 cm, balance | Balance 0 en las dos; volumen ≤ 1e-5 e IoU ≥ 0,99 (los valores de S-7 P5 con margen) | S-7 P5 |

Reglas: `Release` no aplica al shader; ensamblado de Godot en la configuración por defecto, como en los spikes 4–7. Calentamiento de 240 pasos en el pico y 30 en la tormenta. Máximo 3 pasadas por medida. Se informa la mediana y el p95.

## Plan
- Se construye: reparto por subpasos en `GpuWaterRender` y `RenderBench` (`split=on frame-ms=`), `godot/GOpt.cs` (núcleo fusionado con `shm`, `pack`, `const`), `opt=` en `RenderBench` y `GEquiv`, `scripts/medir.ps1` (toda la tanda de una vez).
- Se corta: CFL local, otras máquinas, 8 km, hietogramas distintos del bloque de 3 h, fijar el reloj de la GPU.
- Orden de la tanda: equivalencia → pico → tormenta con variantes → tormenta repartida.
- Código: `prototypes/spike-agua-fotogramas-optimizacion/` · Salidas: `prototypes/spike-agua-fotogramas-optimizacion/resultados/`

## Piezas copiadas del catálogo y sus defectos conocidos
| Pieza | Origen | Defectos que se heredan |
|---|---|---|
| G en el dispositivo principal (`GpuWaterRender`, `RenderBench`, `run-render.ps1`), núcleo fusionado, `GEquiv` | `spike-agua-cfl-local-acequias` | Coste según el reloj de la GPU, que fija la carga; tirones de ~450 ms del sistema; no igual bit a bit a la gemela |
| Gemela entera (`IntWater`, `CflWater` con m = 1), escenarios y valle | ídem | Valle sintético de un cauce sin afluentes; la escorrentía es un parámetro |

## Registro de ejecución
| Fecha | Commit | Comando | Resultado (`resultados/`) |
|---|---|---|---|
| 2026-11-29 | sin commit | `scripts/medir.ps1 -Smoke` y tres pasadas cortas de `T-100-3h` con `split=on` (ajuste del regulador; no son medidas, salidas borradas) | — |
| 2026-11-29 | `e377f66` | `scripts/medir.ps1` (toda la tanda, 12:00–12:53; línea `MACHINE` en cada archivo de render) | `resumen.txt`, `E-*`, `P-pico-*`, `T-*-3h-*` (con su `.gpu.csv`) |

## Resultados
Todo con α = 0,85, R = 3, 4 km a 2 m, render a 60 fps de tope. 0 esperas por el resumen y balance 0 en todas las pasadas.

### Parte 1 — tormenta de 20 mm en 3 h repartida en varios fotogramas
240 pasos medidos (3 h de lluvia + 1 h), 2 pasadas (las dos cifras, o una si coinciden). «Un fotograma» = un paso entero por fotograma, como hasta ahora.

| Escorrentía | Modo | Fotograma: mediana / p95 (ms) | Agua en GPU por fotograma: mediana / p95 / máx. (ms) | Fotogramas por paso | Velocidad real | Agua en GPU por paso (ms) | Reloj / temp. mediana | Hash |
|---|---|---|---|---|---|---|---|---|
| 100 % | un fotograma | 142–144 / 182–199 (**~7 fps**) | 135 / 165 / 176 | 1 | 1,20–1,24x | 127,5 | 2460 MHz / 63–67 °C | `…784609` |
| 100 % | repartido, 10 ms | **16,66 / 16,8** | 9,78 / 9,94 / 10,1 | 13,1 | **0,65–0,66x** | 127,2 | 2475 / 63–64 | **igual** |
| 100 % | repartido, 4 ms | **16,66 / 16,8–16,9** | 3,13 / 3,6–3,7 / 9,6–15,5 | 46 | **0,18–0,20x** | 143–145 (+13 %) | 1080 / 50 | **igual** |
| 25 % | un fotograma | 84–85 / 297–302 (~12 fps) | 79,5 / 99,8 / 111–250 | 1 | 1,63–1,67x | 76–77 | 2475 / 59–62 | `…AD7FB4` |
| 25 % | repartido, 10 ms | 16,66 / 16,8 | 9,0 / 9,97 / 10,2–11,4 | 8,2 | **1,01–1,04x** | 76,0 | 2475 / 61–62 | **igual** |
| 25 % | repartido, 4 ms | 16,66 / 16,8–16,9 | 3,65 / 3,8 / 5,7–18,2 | 24–25 | **0,32–0,35x** | 86–87 (+13 %) | 1275 / 50–51 | **igual** |
| 5 % | un fotograma | 35 / 44–45 (~29 fps) | 32,7 / 39,9 / 42,7 | 1 | 3,19–3,21x | 30,7 | 2475 / 54–56 | `…F7D6E1` |
| 5 % | repartido, 10 ms | 16,66 / 16,8 | 9,71 / 9,95 / 10,4–11,8 | 3,2 | **2,2–2,4x** | 30,7 | 2475 / 56–57 | **igual** |
| 5 % | repartido, 4 ms | 16,66 / 16,8 | 3,67 / 3,8–3,9 / 6,4 | 9,6 | **0,77–0,88x** | 34,8 (+13 %) | 1305 / 51–52 | **igual** |

- **El hash y el balance son idénticos** a los de un paso por fotograma en las 12 pasadas repartidas. El corte no entra en el resultado: la secuencia de despachos es la misma.
- **60 fps con el render**: mediana 16,66 ms y p95 ≤ 16,9 ms con los dos presupuestos. Quedan fotogramas de > 20 ms (9–100 por pasada; en la del 100 % a 4 ms, de unos 11 000). No se han atribuido uno a uno: S-7 P6 vio tirones del sistema de ~450 ms, y aquí hay además algún fotograma de agua suelto (máximos de 10–18 ms con el presupuesto de 4).
- **El presupuesto se cumple**: mediana y p95 por debajo de lo pedido (4 ms: 3,1–3,7 / ≤ 3,9; 10 ms: 9,0–9,8 / ≤ 9,97).
- **Velocidad**: con 10 ms, la tormenta del 100 % va a 0,65x (frente a 1,2x a 7 fps) y la del 25 % a 1,0x. Con 4 ms, a 0,19x y 0,33x. La síntesis estimaba 0,25–0,4x.
- **Con 4 ms el mismo trabajo cuesta un 13 % más**: la GPU baja el reloj a 1080–1305 MHz (hallazgo 6 de S-5). Con 10 ms el reloj queda en 2475 MHz y el coste por paso es el de un fotograma.
- **Regulador**: estima los ms por subpaso y grupo lanzado con las marcas de tiempo de la GPU (sube de golpe, baja despacio). Necesita un previo en un caso: el paso en que la lluvia acumulada supera la profundidad activa y se activan de golpe todos los trozos (el coste por subpaso se multiplica de un fotograma al siguiente). El juego lo sabe en la CPU. Sin el previo, ese fotograma duró ~50 ms en las pruebas cortas. Otras activaciones bruscas (una rotura de presa) no se han medido.
- El trozo mínimo son 2 subpasos (~1,2 ms en la tormenta del 100 %): es la granularidad del presupuesto.

### Parte 2 — optimizaciones exactas en el pico
`P-pico`, 240 + 600 pasos, 1 paso por fotograma, 140 subpasos, 3 pasadas intercaladas. Hash de las 24 pasadas: `…D0FD62` (idéntico). Temperatura 45–49 °C.

| Variante | Agua en GPU, mediana por pasada (ms) | Mediana | Frente a `fused` | Reloj (MHz, por pasada) | Tormenta 100 % en 3 h: ms por paso (2 pasadas, 2460 MHz) | ¿Se mantiene (≥ 5 % en el pico)? |
|---|---|---|---|---|---|---|
| `fused` (G) | 3,72 / 3,86 / 3,73 | **3,73** | — | 1440 / 1410 / 1410 | 127,5 / 127,5 | — |
| `shm` | 3,90 / 3,87 / 3,84 | 3,87 | +3,8 % | 1455 / 1380 / 1500 | 127,0 / 127,0 (−0,3 %) | No |
| `pack` | 3,62 / 3,66 / 3,57 | **3,62** | **−2,9 %** | 1350 / 1305 / 1335 | **118,9 / 118,9 (−6,7 %)** | No |
| `const` | 3,85 / 3,80 / 3,82 | 3,82 | +2,4 % | 1350 / 1410 / 1365 | 127,0 / 127,1 (−0,3 %) | No |
| `shm` + `pack` | 3,77 / 3,74 / 3,69 | 3,74 | +0,3 % | 1320 / 1350 / 1410 | — | No |
| `shm` + `const` | 3,85 / 3,73 / 3,82 | 3,82 | +2,4 % | 1485 / 1485 / 1470 | — | No |
| `pack` + `const` | 3,63 / 3,62 / 3,62 | 3,62 | −2,9 % | 1275 / 1290 / 1350 | — | No |
| las tres | 3,70 / 3,58 / 3,72 | 3,70 | −0,8 % | 1320 / 1410 / 1335 | 119,2 / 119,3 (−6,5 %) | No |

- **Ninguna gana ≥ 5 % en el pico**: con el criterio fijado, no se mantiene ninguna. Todas dan el hash de G, también en la tormenta (`…784609`).
- **`pack` es la única que gana**: −2,9 % en el pico, con el reloj un 6 % más bajo que en `fused`, y **−6,7 % en la tormenta**, donde el reloj está al máximo en todas. La mediana por fotograma de la tormenta baja menos (134,8 → 131,1 ms, −2,7 %).
- **`shm` es más lenta en el pico** (+3,8 %) y no gana en la tormenta.
- **`const` no gana** (+2,4 % en el pico, −0,3 % en la tormenta).
- El pico sigue en ~3,6–3,7 ms: ≤ 3 ms no se alcanza.

### Parte 3 — equivalencia
`equiv2`, 1 km, α = 0,85. Las 8 combinaciones dan **el mismo hash de GPU que `fused` en los tres escenarios** y las mismas cifras frente a la gemela: una fila por escenario.

| Escenario | Volumen GPU − CPU (relativo) a mitad / al final | IoU > 5 cm a mitad / al final | Pasos con distinto número de subpasos | Balance GPU / CPU | ¿Criterio (≤ 1e-5, ≥ 0,99)? |
|---|---|---|---|---|---|
| Hidrograma | 2,1e-7 / −3,8e-6 | 0,9996 / 0,999 | 2 | 0 / 0 | Sí |
| Lluvia de 20 mm en 1 h, 100 % | 2,3e-7 / 1,0e-6 | 0,9993 / 0,9972 | 3 | 0 / 0 | Sí |
| Obstáculo 10×10 en el cauce (pasos 120–240) | −9,5e-7 / **−2,2e-3** | 0,9998 / **0,9503** | **69** | 0 / 0 | **No** |

- **Las optimizaciones no cambian nada**: hash idéntico al de G y balance 0.
- **Con α = 0,85, G y su gemela se separan tras quitar el obstáculo** (IoU 0,95; con α = 0,7 era 0,9985, S-7 P5). Le pasa a G sin optimizar, no a las variantes. La causa no se ha aislado. S-7 vio algo parecido con α = 0,9 y lo atribuyó a `pow` frente a `Cbrt` cerca del tope; aquí difieren 69 pasos en número de subpasos.

## Hallazgos
1. **Repartir un paso por subpasos entre fotogramas es exacto y da 60 fps.** Mismo hash y balance que un paso por fotograma; p95 del fotograma ≤ 16,9 ms. Lo que se elige es el presupuesto: con 10 ms, 0,65x / 1,0x / 2,3x (100 / 25 / 5 %); con 4 ms, 0,19x / 0,33x / 0,8x.
2. **Con 4 ms por fotograma la GPU baja el reloj y el paso cuesta un 13 % más**; con 10 ms no.
3. **El regulador necesita saber cuándo se activa todo el mapa** (lluvia acumulada > profundidad activa) o deja un fotograma largo.
4. **Ninguna de las tres optimizaciones exactas gana ≥ 5 % en el pico.** Empaquetar q y resto en un `vec4` gana un 2,9 % en el pico y un 6,7 % en la tormenta; la memoria compartida para vecinos pierde un 3,8 %; las constantes al compilar no ganan.
5. **Con α = 0,85 la equivalencia G–gemela con obstáculo baja a IoU 0,95** (volumen 2,2e-3). El hidrograma y la lluvia siguen dentro (IoU ≥ 0,997).

## Hipótesis
| Hipótesis | Estado | Dato |
|---|---|---|
| El reparto por subpasos da el mismo hash que un paso por fotograma | **CONFIRMADA** | 12 pasadas, 3 escorrentías, 2 presupuestos |
| El reparto mantiene 60 fps con el render | **CONFIRMADA** | mediana 16,66 ms, p95 ≤ 16,9 ms |
| Con 4 ms, la tormenta del 100 % va a 0,25–0,4x (síntesis, decisión 4 b) | **REFUTADA por poco** | 0,18–0,20x (reloj a 1080 MHz) |
| Alguna optimización exacta gana ≥ 5 % en el pico | **REFUTADA** | la mejor, `pack`: −2,9 % |
| G con α = 0,85 equivale a su gemela | **PARCIAL** | hidrograma y lluvia sí; obstáculo no (IoU 0,95) |

## Conclusión
**Resultado: CONCLUYENTE** para las tres partes; sin decidir.

| Opción | Qué gana | A qué renuncia |
|---|---|---|
| Un paso por fotograma (S1 tal cual) | La mayor velocidad en la tormenta (1,2x / 1,65x / 3,2x) | Los fps: ~7 / 12 / 29 durante la tormenta |
| Repartir con 10 ms de agua por fotograma | 60 fps; mismo resultado; mismo coste por paso | Velocidad: 0,65x / 1,0x / 2,3x; el agua ocupa 10 de los 16,7 ms (el presupuesto aprobado es 4); excepción a S1 |
| Repartir con 4 ms | 60 fps dentro del presupuesto aprobado | Velocidad: 0,19x / 0,33x / 0,8x; +13 % de coste por el reloj; excepción a S1 |
| `pack` (q y resto en un `vec4`) | −2,9 % en el pico, −6,7 % en la tormenta; 2 buffers en vez de 8; mismo hash | No llega al 5 % fijado para el pico; un núcleo distinto del medido en los spikes 3–7 |
| `shm`, `const` | Nada | +3,8 % y +2,4 % en el pico |
| α = 0,85 (ya decidido) | Lo medido en S-7 | La equivalencia con la gemela tras quitar un obstáculo baja a IoU 0,95 |

El presupuesto de agua por fotograma durante el reparto es un dato: la velocidad de la tormenta sale casi proporcional a él.

## ADR propuesto
Ninguno nuevo. Alimenta el ADR 3 de la síntesis («Tiempo y presupuesto»: reparto del paso de agua por subpasos, presupuesto de agua por fotograma durante el reparto, regulador con previo de activación masiva) y el ADR 1 («Método del agua»: disposición de los buffers de q y resto).

## Pendiente (no medido; fuera de la lista cerrada)
- Tamaño de grupo distinto del trozo, lista de celdas mojadas y lanzar menos grupos vacíos.
- Fotograma largo con activaciones bruscas que no vienen de la lluvia (rotura de presa).
- Reparto con presupuestos intermedios (6–8 ms) y con el reloj de la GPU fijado.
- Causa de la separación G–gemela con obstáculo y α = 0,85.

## Revisión
No se han lanzado agentes (ahorro de tokens). Las dos preguntas, hechas aquí:
- **¿La medición es justa?** Misma carga, semilla y tanda para todas las variantes, y pasadas intercaladas. Límites: el reloj de la GPU no está fijado (los ms del pico son a 1275–1500 MHz, y los de `pack` salen con el reloj más bajo); la parte 1 tiene 2 pasadas; la velocidad es la media de la ventana de 4 h; los fotogramas de > 20 ms no se han atribuido.
- **¿La conclusión se sigue de los datos?** Sí para el hash y los fps. «No se mantiene ninguna» sale del criterio fijado antes de medir; el −6,7 % de `pack` en la tormenta queda como dato para el usuario.

## Preguntas abiertas
- [PREGUNTA] Presupuesto de agua por fotograma durante el reparto (4 ms, 10 ms u otro): fija la velocidad de la tormenta. Sin opción aplicada; va con la decisión 4 de la síntesis.
- [PREGUNTA: aplicada la recomendada por el criterio: no se mantiene] ¿Se adopta `pack` aunque no llegue al 5 % en el pico?
- [PREGUNTA] Tolerancia de la equivalencia G–gemela con α = 0,85 y obstáculos (IoU 0,95), o buscar antes la causa.

## Diagnóstico de obstáculos (agua-obstaculos)

**Resultado: causa NO aislada.** Se gastaron 2 de las 3 pasadas permitidas en una medida con traza por paso (escenario `obst`, α = 0,85, `ReadV` y recuento de celdas distintas cada paso). Ambas se pararon por tiempo máximo (10 min y 1 h) sin escribir salida: el proceso no terminó, así que no hay medida nueva. La instrumentación se descartó (árbol limpio). No se probó α = 0,7 ni umbral mayor.

**Lo que sí dicen los datos existentes (`resultados/E-obst-*.txt`, idénticos en las 8 combinaciones):**
- A mitad de la carrera (paso 165, obstáculo puesto en el 120) IoU = 0,9998 y volumen −9,5e-7: G y gemela concuerdan con el obstáculo ya activo.
- Al final (paso 330, obstáculo quitado en el 240) IoU = 0,9503, volumen −2,2e-3, diferencia máxima de lámina 0,79 m. La divergencia aparece tras la retirada del obstáculo (liberación de agua represada, transitorio con frente), no con el obstáculo puesto.
- Subpasos gruesos distintos G/gemela: 69 pasos en `obst` frente a 2 en `hydro` y 3 en `rain`. Es el único indicador que cambia con obstáculos; correlaciona con la caída de IoU, pero no se ha probado que sea causa y no efecto (una vez divergen los estados, divergen los máximos y, con ellos, el número de subpasos).

**Hipótesis:**
1. Aritmética en caras con obstáculo (pow/Cbrt, redondeo, recorte): sin probar. En `hydro`/`rain` la misma aritmética da ≥ 0,997 y a mitad de `obst` 0,9998, lo que la hace poco probable como causa única.
2. Número de subpasos: correlacionado (69 pasos distintos), causalidad sin probar. Sospecha concreta a verificar: el máximo que fija el recuento sale en la gemela de `_tileMaxU` (solo trozos procesados, con `gt.Z` editado directamente) y en G del resumen retardado `R = 3`; tras `EditZ` pueden desfasarse al activar o desactivar trozos.
3. Métrica (IoU de láminas finas en el umbral de 5 cm): sin probar; plausible, porque un frente en transición tiene muchas celdas cerca del umbral.
4. Fallo de implementación: sin probar ni descartar.

**Siguiente medida (1 pasada):** traza ligera solo en los pasos 240–330, escribiendo cada línea al instante (`log` directo) y con límite corto, para ver el primer paso donde divergen `n` y `V`; añadir `alfa=0.7` en `obst` y el IoU con umbral 20 cm. Hay que averiguar antes por qué el proceso no termina con `trace=1`.

**Tolerancia propuesta para el ADR-0001 (pregunta 8), provisional:** no aceptar «IoU 0,95» como criterio general mientras no se aísle la causa. Mantener ≥ 0,997 en hidrograma y lluvia, y para obstáculos exigir IoU ≥ 0,99 a mitad de la carrera con el obstáculo activo (cumplido, 0,9998) y reportar aparte, sin criterio de aprobado, el transitorio posterior a la retirada.
