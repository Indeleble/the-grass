---
titulo: Spike — tormenta de G repartida en varios fotogramas y G exacta más rápida en el pico
sistema: transversal
estado: borrador
fecha: 2026-11-29
relacionados: [docs/30-investigacion/sintesis-agua.md, docs/30-investigacion/spike-agua-cfl-local-acequias.md, docs/30-investigacion/spike-agua-optimizacion-tormenta.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md]
origen: noveno spike del agua (sesión en paralelo spike-agua-9, sin usuario delante); decisión del usuario del 2026-11-29 (paquete P1 = G) y decisión 4 (b) de la síntesis
resultado: "pendiente de medir"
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

## Resultados
Pendiente de medir.

## Preguntas abiertas
Ninguna todavía.
