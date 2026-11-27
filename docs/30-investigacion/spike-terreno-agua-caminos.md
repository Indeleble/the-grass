---
titulo: Spike — terreno, agua y caminos juntos (R-01, R-04, R-06)
sistema: transversal
estado: borrador
fecha: 2026-11-27
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/90-referencias/godot/version.md]
origen: R-01, R-04 y R-06 del paquete
resultado: parcial   # A: parcial · B: parcial · C: parcial (detalle en Conclusión)
---

# Spike: ¿pueden el terreno, el agua y los caminos del diseño aprobado funcionar juntos?

## Pregunta
¿Pueden el terreno, el agua y los caminos del diseño aprobado funcionar juntos dentro de un presupuesto razonable de coste, memoria y determinismo, y con qué decisiones técnicas? Tres partes, en este orden, porque la primera puede descartar opciones de las demás:
- **A. Rejilla y agua** (R-01 + R-04).
- **B. Terraformación y render** (R-06).
- **C. Caminos sobre agua y terreno** (versión mínima).

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-agua-001 a 010 | Agua en todo el mapa: método, resolución, CPU/GPU, activación dispersa, publicación, vista, determinismo, guardado, presupuesto, asentamiento en 60 s | hidrología, Pendiente de arquitectura |
| TR-mapa-001 a 003 | Rejilla compartida, 4 a 8 km, generación ≤ 60 s (4 km), determinismo | generación, Pendiente de arquitectura |
| TR-render-001 | Terrain3D o sistema propio; LOD por trozos | generación, cámara |
| TR-terra-001, 005, 006 | Coste de enviar ediciones al render; rango y precisión de la altura; invalidación de plantas, colisión y rutas | terraformación |
| TR-agua-005 | Cadencia y forma de lo que lee caminos | hidrología |
| TR-determinismo-001 | Mundo determinista por semilla | CLAUDE.md |

## Decisiones que alimenta
ADR de rejilla del terreno y resolución de celda; de agua en CPU o GPU; de activación dispersa; de determinismo del agua; de render del terreno (Terrain3D o propio); de unidades de la altura.

## Restricciones
- Premisas de CLAUDE.md: `Simulation` en C# puro sin Godot, RNG con semilla inyectada, sin `DateTime` ni `Random` globales, valores fuera del código (aquí: argumentos y `config.json` del spike).
- ADRs vigentes: ninguno aprobado en este dominio (solo existe el registro TR).
- Determinismo exigido: misma semilla y mismos datos dan el mismo hash en la misma máquina (R-04 D2). No se exige igualdad entre equipos; la GPU se compara con la CPU por tolerancia.
- Hardware objetivo: [PREGUNTA] (abierto en R-04). FPS objetivo: [PREGUNTA]. Máquina de medición: Windows 11 (10.0.26300), Intel i7-13700HX (16 núcleos, 24 hilos), 31,7 GB RAM, NVIDIA RTX 4070 Laptop (4 GB reportados por WMI; la cifra real se mide en el spike) más Intel UHD, .NET SDK 8.0.428, Godot 4.7.2 mono.
- Arranque: normal (descripción y especificaciones de hidrología, generación, terraformación y caminos en `aprobado`).

## Hallazgo previo de la documentación
V14 de generación exige `ancho_cauce_m` (3 m) ≥ 2 celdas, así que la celda es ≤ 1,5 m. Eso son 7,1 M celdas a 4 km y 28 M a 8 km con celda de 1,5 m (16 M y 64 M a 1 m). La escala de la rejilla es la primera pregunta de A.

## Opciones
### A1. Rejilla única de agua 2D, a la misma resolución que el terreno
Tuberías virtuales o forma inercial local (LISFLOOD-FP), sobre todo el mapa, con activación dispersa por zonas. Origen: paquete R-04 (hallazgos y análisis propio). Es la opción más simple que podría bastar.
### A2. Red hidrológica 1D global más agua 2D local bajo demanda
Origen: análisis propio del paquete R-04 (niveles 1 a 3). Ganaría si A1 no cabe en coste o memoria a 8 km. Se descarta si la fidelidad de la red 1D frente a la rejilla es mala o si el acoplamiento desborda de forma inestable.
### A3. Agua en GPU (compute, `RenderingDevice`) con referencia en CPU
Ganaría si el coste por tick de A1 en CPU no cabe y la subida/bajada de datos es asumible. Se descarta si la lectura de vuelta (humedad, caminos, estados) cuesta más que lo que ahorra.
### B1. Terrain3D detrás de `ITerrainView`
Origen: paquete R-06. Dependencia de terceros: licencia, versión y compatibilidad con Godot 4.7.2 mono se anotan en la sección Dependencias.
### B2. Sistema propio detrás de la misma interfaz (malla por trozos con colisión)
Ganaría si Terrain3D no actualiza lo bastante rápido o no admite el canal como geometría aparte.
### B3. Canal fino como geometría aparte frente a canal tallado en la heightmap
Origen: paquete R-04 y R-06.
### C1. Reevaluación diaria de Cortado/Inundado con conectividad por componentes, completa o incremental
Origen: caminos, Pendiente de arquitectura (octava revisión).

## Dependencias de terceros
| Dependencia | Versión | Licencia | Mantenimiento | Compatibilidad |
|---|---|---|---|---|
| Terrain3D | 1.1.0-stable (publicada el 30 de octubre; `Terrain3D_v1.1.0-stable.zip`, 45,7 MB) | MIT (`LICENSE.txt` del zip; <https://github.com/TokisanGames/Terrain3D>) | Versión estable y 1.0.2 (mayo) en este año; la fecha del último commit no se pudo leer | `terrain.gdextension` declara `compatibility_minimum = 4.5`; las notas de 1.1.0 dicen «Godot 4.5-4.8+» y las de 1.0.2, «4.4-4.7». **Comprobado aquí:** carga y funciona en Godot 4.7.2 mono (Forward+, Vulkan, Windows) con sus enlaces de C# (`namespace TokisanGames`, incluidos en `addons/terrain_3d/csharp`). Binario de Windows: `libterrain.windows.release.x86_64.dll`, 3,9 MB |
| Godot | 4.7.2 mono. El ejecutable usó el runtime .NET 10.0.15 (el del SDK instalado, `rollForward: LatestMajor`), no el 8 que fija `global.json` para `dotnet build` | — | — | — |

Terrain3D no se versiona en el spike (59 MB con los binarios de todas las plataformas): ver `prototypes/spike-terreno-agua-caminos/README.md`. Fuentes: <https://github.com/TokisanGames/Terrain3D/releases>, <https://terrain3d.readthedocs.io/en/stable/docs/installation.html>.

## Métricas y criterios (fijados el 2026-11-27, antes de medir; aprobados por el usuario)
| # | Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen del criterio |
|---|---|---|---|---|---|---|
| A1 | Memoria de rejilla (terreno, agua, estado) | MB | `GC.GetTotalMemory`, working set | 4 y 8 km; celda 2, 1,5, 1 y 0,5 m | Dato | [PREGUNTA] presupuesto |
| A2 | Coste por tick de agua 2D en rejilla única (CPU 1 hilo y N hilos) | ms/tick, celdas/s | Consola Release, calentamiento, 5 repeticiones, mediana y máximo | igual | Dato | [PREGUNTA] FPS y presupuesto |
| A3 | Red 1D más 2D local: coste y fidelidad frente a la referencia 2D | ms/tick, error de nivel | Misma carga y semilla | 4 y 8 km | Dato | — |
| A4 | Activación dispersa: fracción activa, coste de activar y dormir | %, ms | Escenarios estiaje, pico de primavera, tormenta | 4 y 8 km | Dato | — |
| A5 | GPU frente a CPU: ms/tick y transferencias | ms | Godot, `RenderingDevice` | 4 y 8 km | Tolerancia con la CPU: [PREGUNTA] (propuesta: masa ≤ 1e-6 relativa) | R-04 D2 |
| A6 | Conservación de masa | error relativo | Σ entradas − salidas − Δvolumen | todas | ≤ 1e-9 relativo en CPU | Comprobación de implementación |
| A7 | Estabilidad tras compuerta o pico | amplitud | Serie de niveles | 1 km² | Sin niveles negativos ni oscilación creciente | R-04 spike parte 2 |
| A8 | Determinismo CPU: dos ejecuciones, misma semilla, 1 hilo y N hilos | hash | FNV-1a del estado tras N ticks | todas | Hash idéntico | TR-agua-007, TR-determinismo-001 |
| A9 | Generar el valle y asentar el agua | s por fase | Cronómetro por fase | 4 km; 8 km solo dato | ≤ 60 s en 4 km | TR-mapa-002, TR-agua-010 |
| A10 | Resolución vertical de la altura | m | Análisis y prueba de flujo en cauce | float, half, int16 en mm y cm | Paso < `pendiente_cauce_min` × celda | generación, Pendiente |
| B1 | Edición de terreno hasta datos, malla y colisión por trozos sucios | ms | Godot headless y con ventana | 8 km; 1 a 64 trozos | Dato | [PREGUNTA] FPS |
| B2 | Ediciones por fotograma dentro del presupuesto | nº | Barrido del tope | 8 km | Dato | TR-terra-001 |
| B3 | Terrain3D frente a sistema propio | ms, FPS | Misma edición y escena | 8 km | Dato | — |
| B4 | Calidad del canal de 0,5 a 3 m: tallado frente a geometría aparte | varianza de la cota de orilla, captura | Captura y métrica | 0,5, 1, 2 y 3 m | Sin sierra visible; lo juzga el usuario | paquete R-04 |
| C1 | Reevaluar Cortado/Inundado, conectividad e islas tras una edición | ms | Red sintética sobre el agua de A | 4 y 8 km; 1 000 a 20 000 tramos | Dato | [PREGUNTA] presupuesto por paso |
| C2 | Rutas invalidadas por tramo cambiado | nº, ms | Rutas sintéticas | igual | Solo las afectadas | TR-terra-006 |
| C3 | Partición de tierra firme, peor caso | ms | Corte que parte el mapa | 8 km | Dato | caminos, octava revisión |

Reglas: Release, calentamiento, 5 repeticiones, mediana y máximo, misma semilla en todas las opciones.
Cambios posteriores a los criterios: ninguno.

## Plan
- Se construye: (A) consola .NET sin Godot con generador mínimo de valle, agua 2D, variante 1D+2D, activación dispersa y hash; (A-GPU) compute en proyecto Godot propio; (B) terreno propio por trozos sucios y Terrain3D, con tope por fotograma y escena del canal; (C) red de caminos sintética sobre el agua de A.
- Se corta: UI, arte, guardado, robustez, erosión, acuífero detallado.
- Orden: A, A-GPU, B, C, cierre.
- Tiempo máximo (fijado por el usuario, 2026-11-27): 1 día de trabajo. Si se agota, se cierra con lo medido (resultado parcial).
- Código: `prototypes/spike-terreno-agua-caminos/` · Salidas: `prototypes/spike-terreno-agua-caminos/resultados/`

## Registro de ejecución
Máquina de todas las filas: la de Restricciones (i7-13700HX, 24 hilos, 31,7 GB, RTX 4070 Laptop). Build `Release`. Cada fila es un archivo de `resultados/` (el nombre indica la métrica). Los commits 5be4496 (código), 212b73e (resultados) y 9117985 (correcciones) son de la rama `sesion/spike-terreno`; el código usado en cada medida es el de 5be4496 salvo que se diga lo contrario.

| Fecha | Comando | Resultado |
|---|---|---|
| 2026-11-27 | `scripts/run-a.ps1`: `gen`, `mem` (4 y 8 km; celda 2, 1,5, 1 y 0,5 m), `water` disperso (4 escenarios, 24, 8 y 1 hilos) y denso | Ver Resultados A1, A2, A9 |
| 2026-11-27 | `scripts/run-a2.ps1`: `chan`, `quant`, `det`, `mass`, `net`, `settle`, `roads` | Ver Resultados A3, A6 a A10, B4, C |
| 2026-11-27 | `net --spin-s 45000 --t-end 30000` (repetición de A3 con arranque más largo) | `A3-net-4km-c1.5-spin45000.txt`; sustituye a la primera, que no había llegado a régimen |
| 2026-11-27 | `scripts/run-b.ps1` (Godot, commit 9117985 para las correcciones de Terrain3D y del canal) | Ver Resultados A5, B1 a B4 |
| 2026-11-27 | `mode=edit system=t3d` y `mode=gpu cell=0.5 dt=0.1` (repeticiones tras corregir la verificación de colisión y el paso con CFL) | `B1-t3d-collision-verify-8km.txt`, `A5-gpu-4km-c0.5-dt0.1.txt` |

## Qué se midió exactamente (y qué no)
- **Agua:** forma inercial local de las ecuaciones de aguas poco profundas (de Almeida y Bates, 2012) con caudal por cara, float32, 16 bytes por celda (altura, lámina y dos caudales), rejilla única, trozos de 32×32 con activación dispersa (trozo con lámina > `profundidad_activa_m` más sus 4 vecinos), paso con CFL global y actualización «gather» (sin sumas entre hilos). Entrada por la columna 0 del cauce, salida libre por la última columna, infiltración uniforme de 50 mm/día (limo) solo en los escenarios de `water`.
- **Terreno:** generador mínimo propio (línea central sinuosa, lecho, llanura, dos terrazas, ladera, ruido). **No es la técnica del esqueleto de la especificación** (sin meandros abandonados, ramblas, afloramientos ni correcciones del remate), así que los tiempos de generación son una **cota inferior**.
- **Paso de mundo:** `paso_mundo_s` = 60 s (el ejemplo de `partida/tiempo`; el valor real lo fija el ADR de tiempo). Un día dura 240 s reales a 1x. Pasos por segundo: 6 a 1x, 30 a 5x, 300 a 50x. «Presupuesto» = ms de agua por paso × pasos por segundo, sobre 1000 ms.
- **Caudales:** los de hidrología F1 con `factor_calendario` = 365/60: estiaje 0,183 m³/s, primavera 1,825, pico 3,025.
- **No incluido en el agua:** humedad del suelo, acuífero, evaporación, lluvia por estación, compuertas (se cortó el caudal de entrada), pasarelas, el estado por celda de hidrología (la memoria real por celda será mayor que 16 bytes).
- **Medidas a 8 km con `--substeps`:** el río solo llevaba 3000 s de arranque (frente a 12 000 s en 4 km), así que la fracción mojada es menor y los ms por paso a 8 km **no son comparables** con los de 4 km; solo sirven para comparar celdas entre sí a 8 km.

## Resultados
### Parte A
**A1 memoria de la rejilla** (`GC.GetTotalMemory`, MB; 16 bytes por celda; no incluye el estado extra de hidrología):

| Mapa | celda 2 m | 1,5 m | 1 m | 0,5 m |
|---|---|---|---|---|
| 4 km | 61 MB (4,0 M celdas) | 108 (7,1 M) | 244 (16 M) | 977 (64 M) |
| 8 km | 244 (16 M) | 434 (28,4 M) | 977 (64 M) | 3910 (256 M) |

**A9 generación** (mediana de 3, cota inferior, ms): 4 km: 40 / 70 / 153 / 309; 8 km: 161 / 220 / 324 / 1293 (mismo orden de celdas).

**A2 coste por tick, 4 km, celda 1,5 m, 24 hilos, rejilla única dispersa** (ms por paso de 60 s; mediana de 10 pasos; máximo entre paréntesis):

| Escenario | Subpasos por paso | Celdas procesadas | ms por paso | A 1x (6 pasos/s) | A 5x | A 50x |
|---|---|---|---|---|---|---|
| Estiaje (0,18 m³/s) | 127 | 2,4 % | 48,4 (50,0) | 29 % | 145 % | 1450 % |
| Primavera (1,83) | 163 | 4,0 % | 133,9 (144,9) | 80 % | 402 % | 4017 % |
| Pico (3,03) | 168 | 4,5 % | 160,0 (164,0) | 96 % | 480 % | 4800 % |
| Tormenta de 20 mm sobre todo el mapa | 380 | 83,8 % | 4055 (4059) | 24 330 % | — | — |

Hilos (primavera): 24 hilos 134 ms, 8 hilos 143 ms, 1 hilo 693 ms (la escala se satura hacia 5×). Rendimiento de núcleo: unos 330–350 M celdas/s con 24 hilos, 68 M con uno.

**A2 por celda** (ms por paso derivado = ms/subpaso × 60/dt; disperso con el río a medio llenar, denso con 20 subpasos y sin aislar el calentamiento del JIT, por eso la fila de 2 m es peor que la de 1,5 m):

| | 4 km, 2 m | 1,5 m | 1 m | 0,5 m | 8 km, 2 m | 1,5 m | 1 m | 0,5 m |
|---|---|---|---|---|---|---|---|---|
| Denso CPU | 1280 | 1184 | 3852 | 28 217 | 2905 | 4458 | 15 001 | 113 064 |
| Disperso CPU | 24 | (134, régimen) | 140 | 829 | 30 | 68 | 209 | 1150 |

Subpasos por paso: 112 (2 m), 148–163 (1,5 m), 222 (1 m), 441 (0,5 m). Con 0,5 m el dt cae a 0,13 s.

**A3 red 1D frente a 2D (4 km, escalón 0,18 → 1,83 m³/s, 1D = onda cinemática implícita, 533 secciones):** coste 1D 0,07 ms por paso de 60 s frente a 215 ms del 2D (3000 veces menos); cierre de volumen 1D 2e-5. Fidelidad frente al 2D: llegada del 10 % del escalón 9800 s (1D) frente a 10 520 s (2D); del 50 %, 10 040 s frente a 18 860 s; del 90 %, 10 220 s frente a 26 360 s; RMS del hidrograma normalizado 0,42. En 30 000 s el 2D solo llega a 0,27 m³/s de salida (el 1D, a 1,83). **La diferencia no sirve para ordenar** (ver Hallazgos): el 2D con cauce de 2 celdas muestrea mal el lecho. La primera ejecución (arranque de 14 000 s) no llegó a régimen y se descarta (`A3-net-4km-c1.5.txt`).

**A5 GPU frente a CPU denso** (RTX 4070 Laptop, `RenderingDevice` local, 2 dispatches por subpaso, dt fijo en ambos):

| Mapa, celda | GPU ms/subpaso | CPU denso ms/subpaso | Aceleración | Lectura completa | Diferencia de volumen | Máx. dif. de lámina | L2 relativo |
|---|---|---|---|---|---|---|---|
| 4 km, 1,5 m (1500 subpasos) | 3,09 | 20,6 | 6,7× | 17 ms (27 MB) | 6,3e-9 | 8,8e-5 m | 3,6e-5 |
| 8 km, 1,5 m (600) | 12,9 | 84,3 | 6,5× | 77 ms (108 MB) | 5,5e-8 | 3,2e-5 m | 2,0e-5 |
| 4 km, 0,5 m, dt 0,1 s (300) | 21,9 | 194,7 | 8,9× | 156 ms (244 MB) | 7,6e-8 | 3,8e-5 m | 1,9e-5 |

Lectura parcial de 64 KB a 1 MB: 3–5 ms a 1,5 m (66–81 ms a 0,5 m, sin explicar). **La primera ejecución a 0,5 m con dt = 0,4 s superaba el CFL y divergió (0,23 m de diferencia); se descarta y queda en `A5-gpu-4km-c0.5.txt` como prueba de que el paso depende de la celda.** Comparado con el CPU **disperso** (0,82 ms/subpaso en 4 km a 1,5 m), el GPU **denso** es 3,8 veces más lento; un GPU disperso (dispatch indirecto por trozos activos) **no se midió**. El hash del GPU no se compara bit a bit (no se exige).

**A6 conservación de masa (CPU, float32):** error relativo 5,5e-9 (1 km, con corte y reapertura del caudal) y 1,4e-8 (4 km); en los escenarios de `water` con infiltración y salida 1,6e-5 a 4,8e-4 (la infiltración se acumula en float). Sin celdas con lámina negativa. **No cumple el criterio de 1e-9.**
**A7 estabilidad:** tras cerrar y reabrir el caudal de entrada (6000 y 9000 s) no hay oscilaciones crecientes (1 cambio de signo en 1 km, 0 en 4 km; salto máximo de caudal de salida 3,7e-2 m³/s en 1 km). No se simuló una compuerta real.
**A8 determinismo (4 km, 3000 s, pico):** el hash de lámina y caudales es idéntico en dos ejecuciones con 1 hilo, dos con 24 hilos (disperso) y entre 1 y 24 hilos (denso). **Disperso y denso dan hashes distintos** (el volumen coincide a 3 decimales): la activación dispersa no es una optimización exacta.
**A9 asentamiento (4 km, 1,5 m, primavera, criterio de la regla 16):** un día de juego de asentamiento cuesta 231 669 subpasos y **340 s** de reloj con 24 hilos (1,47 ms/subpaso); a 8 km, 234 281 subpasos y **461 s**. No converge en un día (volumen 74 067 m³ al cierre). El objetivo es 60 s para hasta 365 días.
**A10 resolución vertical** (lecho analítico con pendiente 0,0008; paso entre celdas 1,2 mm a 1,5 m y 0,4 mm a 0,5 m): float32 y entero de 0,1 mm: 0 tramos planos o contracorriente. Entero de 1 mm: 0 con celda 1,5 m, 4799 de 7999 tramos planos con 0,5 m. Entero de 1 cm y half: 2346 de 2666 planos a 1,5 m. Entero de 16 bits en mm no cubre la altura (error de 6,7 m). Muestreo del cauce tallado: la cota del lecho en la celda central **no es monótona** (1269 de 2666 pasos a contrapendiente a 1,5 m; 3454 de 7999 a 0,5 m).

### Parte B
**B1 coste de editar el terreno** (8 km, celda 1,5 m, parches de 8×8 celdas = 12 m, 60 fotogramas por caso, ventana de 1280×720, sin vsync; fotograma = tiempo hasta el siguiente fotograma, mediana):

| Ediciones por fotograma | Sistema propio: fotograma / aplicar (malla + colisión) | Terrain3D: fotograma / aplicar |
|---|---|---|
| 0 | 0,52 ms | 1,09 ms |
| 1 | 1,06 / 0,79 ms (0,82 + 0,29 por fotograma) | 1,05 / 0,13 ms |
| 4 | 4,45 / 4,11 ms (1,5 trozos de 64×64 celdas por edición) | 1,02 / 0,42 ms |
| 16 | 15,4 / 14,6 ms (p95 19,2) | 2,01 / 1,75 ms |
| 64 | 61,3 / 59,5 ms (p95 69,4; 68,5 trozos sucios) | 6,76 / 6,38 ms |

Sistema propio: una `ArrayMesh` y un `HeightMapShape3D` por trozo de 64 celdas, **solo 225 trozos instanciados** (ventana de 1,4 km), malla reconstruida entera (`ClearSurfaces` + `AddSurfaceFromArrays`) y normales recalculadas; todo en el hilo principal, sin LOD ni optimización. Terrain3D: 36 regiones de 1024 px (`region_size` 1024; **hay que fijarlo después de añadir el nodo al árbol**, antes se ignora y queda en 256), `SetHeight` por píxel (64 llamadas por parche) y `UpdateMaps(Height, false)`. Preparación: sistema propio 0,72 s; Terrain3D 1,0 s de regiones (1,5 s en total). Memoria estática del motor: 104 MB frente a 569 MB.
**Verificado en Terrain3D:** la altura en los datos coincide con la simulación. **La colisión no se actualiza con `UpdateMaps(Height, false)`:** tras 30 fotogramas de física el rayo seguía en la cota antigua (44,326 frente a 43,326 esperado). Hace falta `Collision.Update(rebuild: true)` (22,1 ms en esa medida) y entonces coincide. `UpdateMaps(Height, true)` (todas las regiones) cuesta 28 ms **por fotograma**, con cualquier número de ediciones (fotograma de 31 ms). **No se verificó con captura** que la textura de alturas de Terrain3D se actualice en pantalla con `UpdateMaps(.., false)`.
**B2 tope por fotograma:** con el presupuesto de 16,6 ms por fotograma (criterio solo ilustrativo; los FPS objetivo son [PREGUNTA]): sistema propio 16 ediciones de 12 m (15,4 ms); Terrain3D 64 ediciones (6,8 ms) sin contar la colisión. Los dos escalan casi lineales con las ediciones.
**B3** — ver B1. Líneas de código del sistema propio medidas: `OwnView` ≈ 70 líneas para un mallado sin LOD, sin costuras entre LOD, sin materiales, sin culling ni sombras; no es comparable con lo que haría falta en producción.

**B4 calidad del canal** (600 m de cauce sinuoso, profundidad 0,5 m, muestreo en nodos de rejilla, `chan`):

| Ancho del canal | Celda 1,5 m: secciones sin canal | 1,0 m | 0,5 m |
|---|---|---|---|
| 0,5 m | 69,8 % | 39,9 % | 0 % |
| 1 m | 20,0 % | 0 % | 0 % |
| 2 m | 0 % | 0 % | 0 % |
| 3 m | 0 % | 0 % | 0 % |

La desviación típica del ancho tallado a 1,5 m es de 0,5 a 0,7 m con cualquier ancho (la «sierra»); el área de la sección sale entre 0,91 y 1,17 veces la exacta. Capturas (`resultados/B4-canal-w*-*.png`): con 0,5 y 1 m el canal tallado en la rejilla es una **cadena de hoyos sin continuidad**; el canal como geometría aparte (terreno liso con hueco y malla propia de ancho exacto) es continuo, pero con el hueco hecho por cuadros de celda **asoman huecos escalonados** junto al canal (hay que cubrirlos con un ala de orilla más ancha o hacer el hueco con el borde del canal). Con celda 0,5 m el canal de 0,5 m ya es continuo.

### Parte C (versión mínima; caminos sintéticos al azar, 1000 a 20 000 tramos de 5 celdas = 7,5 m, sobre el agua del pico)
| Métrica | 4 km, 20 000 tramos | 8 km, 20 000 tramos |
|---|---|---|
| C1 reevaluar Cortado de todos los tramos (mediana, máx.) | 0,17 ms (2,6) | 0,19 ms (4,5) |
| C1 solo tramos en trozos de agua activos | 0,09 ms | 0,08 ms |
| C1 Inundado (recorrido desde el cauce por celdas con lámina, un hilo, `HashSet`) | 11,5 ms (85 115 celdas mojadas) | 23,9 ms (82 140) |
| C1 componentes del grafo de tramos (isleos) | 1,7 ms (51 componentes) | 1,4 ms (77) |
| C3 etiquetado completo de la rejilla | 256 ms (7,1 M celdas) | 720 ms (28,4 M) |
| C3 peor caso, partición con muro: comprobación bidireccional | **inválida a 4 km** (el origen quedó en una bolsa aislada de 3169 celdas) | 893 ms con muro cerrado; 921 ms con hueco (recorre todo el mapa) |
| C2 invalidar rutas: 50 000 rutas de 60 tramos, 174 a 243 tramos cambiados | recorrer todas 1,5 ms; índice tramo→rutas 0,09 ms | 1,5 ms; 0,06 ms |

Cambio diario: se bajó el caudal a estiaje durante 6 h de juego (no un día entero), cambiando 243 tramos de 20 000 (1,2 %). La invalidación afectó a un 44 % de las rutas, porque las rutas sintéticas son aleatorias y largas. El resultado depende del reparto de rutas.
**NO MEDIDO:** pasarelas (tablero y cota bajo el tablero), histéresis con la estación real, red de caminos realista, conectividad incremental (solo se midió el peor caso completo), actualización de la malla del camino, rutas de colonos con su coste de recalcularse (solo se contaron las invalidadas).

**NO MEDIDO en la ficha entera:** GPU disperso; red 1D con embalse, compuerta y ramal (solo un río sin afluentes); coste de la lectura de la lámina de la GPU por la capa de caminos y de humedad (solo la lectura bruta); presupuesto del suelo, el acuífero y la humedad (TR-agua-009 parcial); generación con la técnica real del esqueleto; 12 km; render del agua (shader y flow map); doble precisión de Godot por encima de 8 km (no hay mapas de más de 8 km en este spike).

## Hallazgos que contradicen o dejan en el aire a las especificaciones aprobadas
(Las especificaciones aprobadas no se editan; esto es para `/propagate-design-change`.)
1. **TR-agua-010 (asentamiento en 60 s) no cabe con agua explícita.** Un solo día de asentamiento tarda 340 s (4 km) y 461 s (8 km), y la regla 16 permite hasta 365 días. Hace falta otro método de asentamiento (inicializar con una solución estacionaria 1D o una conservación de masa por tramos, o simular a un paso mucho mayor) o relajar el criterio. Estimación (no medida de punta a punta): con celda de 2 m, 24 ms por paso (A2) × 1440 pasos por día ≈ 35 s por día de juego, y hacen falta varios días (cinco como mínimo según `dias_estables_asentamiento`), así que tampoco basta.
2. **El paso del agua está limitado por el CFL, no por el reloj de la simulación.** 112 a 441 subpasos por paso de 60 s según la celda. A 5x y 50x el agua de toda la rejilla no cabe en ninguna configuración medida (ni en CPU disperso ni en GPU denso). La especificación de hidrología solo dice que el reloj es del ADR; el dato es que **a velocidad alta hay que cambiar de método (red 1D, menor resolución o pasos más largos con otro esquema)**.
3. **V14 (cauce ≥ 2 celdas) fuerza celda ≤ 1,5 m**, pero a 1,5 m un cauce de 3 m tiene 2 celdas y su lecho muestreado **no es monótono** (53 % de los pasos a contrapendiente), así que el cauce retiene agua en charcos y retrasa la onda (A3: 50 % del escalón a 18 860 s en 2D frente a 10 040 s en 1D). Los canales de 0,5 m (obras hidráulicas) no existen como celdas con 1,5 m: 70 % de las secciones sin canal.
4. **La tormenta de lluvia sobre todo el mapa (regla 4) activa el 84 % de las celdas** y cuesta 4 s por paso: es el caso que domina el presupuesto, no el río. En estas pruebas la lámina de 20 mm no se infiltró del todo en el paso y llegó a 4,5 m de lámina en depresiones del terreno de prueba.
5. **La conservación del pilar 3 (CA-02) con float32 no llega a 1e-9** (1e-8 a 5e-4 según el escenario). Si el criterio es exacto hay que usar enteros de volumen (TR-agua-007, «cantidades discretas») o `double` en el balance.
6. **Resolución vertical (TR-terra-005):** una altura entera en milímetros de 32 bits o float32 bastan con celda de 1,5 m; con 0,5 m hacen falta unidades de 0,1 mm o float32. Entero de 16 bits, half y centímetros no sirven.
7. **Hidrología regla 17 (el valle entero no es invariante):** no se midió con `dias_por_estacion` distintos; queda para el ADR de tiempo.
8. **`profundidad_vadeable_max_m` = 0,5 m coincide con `profundidad_cauce_m` = 0,5:** el cauce lleno de arroyo ya es Cortado para el camino con casi cualquier crecida. Es un dato de calibración, no un fallo.

## Hipótesis del análisis propio
| Hipótesis | Estado | Dato |
|---|---|---|
| Los canales finos no deben tallarse en la heightmap | CONFIRMADA | 70 % (0,5 m) y 20 % (1 m) de secciones sin canal con celda de 1,5 m; cadena de hoyos en captura. El canal ≥ 2 m sí se talla |
| Un sistema propio con la misma rejilla tendría los mismos dientes de sierra | CONFIRMADA | Mismo resultado con celda de 1,0 m (40 % a 0,5 m de ancho): es del muestreo, no de Terrain3D |
| Red 1D más 2D local es más barata que la rejilla única | CONFIRMADA en coste | 0,07 ms frente a 134–215 ms por paso (3000 veces) |
| Red 1D más 2D local es suficientemente fiel | NO PROBADA | La referencia 2D con cauce de 2 celdas es poco fiable (hallazgo 3); falta calibrar un 2D con canal subcelda y el acoplamiento 1D-2D |
| Terrain3D es una vista suficiente y su coste de edición cabe | CONFIRMADA con reservas | 0,13 a 6,4 ms de datos para 1 a 64 ediciones; la colisión pide `Collision.Update(rebuild)` (22 ms por llamada); falta verificar la actualización visual |
| Un terreno propio costaría mucho más de escribir y mantener | NO PROBADA | Solo se midió el coste de ejecución de una versión mínima (6 a 10 veces más que Terrain3D por edición, sin contar la colisión de este) |
| La GPU solo compensa si la lectura de vuelta es rara | PARCIALMENTE CONFIRMADA | 6,5 a 8,9 veces más rápida que CPU denso, pero 3,8 veces más lenta que el CPU disperso; lectura completa de 17 a 156 ms |
| La activación dispersa basta para el río | CONFIRMADA | 2,4 % a 4,5 % de las celdas; falla con la tormenta (84 %) |
| Los ríos activos simultáneos caben en tiempo real | REFUTADA para 5x y 50x | 40 s por segundo a 50x |

## Conclusión
**Resultado: PARCIAL** (por parte):
- **A: PARCIAL.** Separa las opciones de coste (rejilla única dispersa frente a red 1D frente a GPU denso) y de determinismo (en la misma máquina, con el mismo hash entre hilos). No separa la fidelidad de la red 1D (referencia 2D no fiable), no mide GPU disperso, ni el asentamiento con un método alternativo, ni la conservación con enteros.
- **B: PARCIAL.** Separa Terrain3D (6 a 10 veces más barato por edición, sin colisión, que el propio mínimo) y deja claro que el canal fino no se puede tallar. Falta verificar la actualización visual de Terrain3D con captura, LOD y trozos lejanos del propio, y el render del agua.
- **C: PARCIAL.** El coste de reevaluar tramos, componentes e invalidar rutas es pequeño (< 7 ms, sin contar el recorrido de rejilla). Lo que cuesta es la conectividad de toda la rejilla (256 a 920 ms) y el peor caso de partición (≈ 0,9 s a 8 km), que exige conectividad incremental por sectores. No se modelaron pasarelas ni una red realista.

**Recomendación** (la decisión es del usuario). Ordenado por los datos:
1. **Rejilla de agua.** (a) Rejilla única dispersa en CPU, celda de 2 m para el agua con el terreno a 1,5 m o menos: 24 ms por paso en 4 km (14 % de un segundo a 1x). (b) La misma a 1,5 m: 80 % de un segundo a 1x, con toda la CPU. (c) 1 m o menos: no cabe. El coste crece con el cuadrado de la resolución y con la raíz del calado máximo; **no hay una resolución que cumpla V14 y quepa en 1x con margen** sin cambiar de método.
2. **Velocidades altas y asentamiento: cambiar de método.** La red 1D cuesta 3000 veces menos y es el único método medido que cabe a 5x y 50x; hay que decidir si el agua se simula en 2D solo a 1x y en 1D a velocidades altas (o con 2D local bajo demanda), y cómo se inicializa el 2D (el asentamiento actual no cabe en 60 s).
3. **CPU o GPU.** En CPU disperso hasta que el GPU disperso se haya medido. El GPU denso queda descartado para el cauce: es más lento que el CPU disperso, aunque es 6,5 a 8,9 veces más rápido que el CPU denso. El GPU solo es candidato para la tormenta (84 % de las celdas activas), que es el caso que el CPU no resuelve.
4. **Render del terreno.** Terrain3D 1.1.0 detrás de `ITerrainView` es la opción más barata por edición, con dos condiciones: recoger la colisión explícitamente y no usar `UpdateMaps` sobre todas las regiones. El sistema propio solo se justifica si no se puede verificar la actualización visual o la colisión. Las dos opciones necesitan el canal como geometría aparte por debajo de 2 m.
5. **Altura:** float32 o entero de 32 bits con paso de 0,1 mm si la celda baja a 0,5 m.
6. **Determinismo del agua:** hash idéntico entre hilos en la misma máquina con actualización por «gather» (sin sumas entre hilos), en dispersa y en densa; no entre las dos. El ADR debe decidir si el hash incluye el modo.

## ADR propuesto
- **ADR de rejilla del terreno y resolución de celda** (transversal; TR-mapa-001, TR-agua-002, TR-terra-005): alternativas celda de 2, 1,5 y 1 m; altura float32 o entero de 32 bits en 0,1 mm; el agua con celda propia o la del terreno.
- **ADR del método del agua** (TR-agua-001, 003, 004, 009): rejilla única dispersa frente a red 1D más 2D local; el método a 5x y 50x; el asentamiento (TR-agua-010).
- **ADR de agua en CPU o GPU** (TR-agua-003): CPU disperso, GPU denso o GPU disperso (a medir).
- **ADR de determinismo del agua** (TR-agua-007, TR-determinismo-001): actualización por «gather», orden fijo, balance entero o `double`; hash disperso frente a denso.
- **ADR de render del terreno** (TR-render-001, TR-terra-001): Terrain3D tras `ITerrainView` frente a sistema propio; el canal fino como geometría aparte.
- **ADR de publicación del agua a caminos** (TR-agua-005, TR-terra-006): lista de trozos cambiados por versión, histéresis y conectividad incremental.

## Preguntas nuevas
- [PREGUNTA] ¿Qué `paso_mundo_s` se usa? El coste del agua depende de él solo por el CFL (subpasos por paso), pero el presupuesto por segundo sí.
- [PREGUNTA] ¿Se acepta simular el agua en 2D solo a 1x y en 1D a 5x y 50x? Si no, ¿qué resolución y qué hardware mínimo?
- [PREGUNTA] ¿Qué presupuesto de CPU tiene el agua por segundo (y por paso)? Hoy 134 ms por paso (4 km, 1,5 m) ocupa el 80 % de un segundo a 1x con 24 hilos.
- [PREGUNTA] Hardware objetivo y FPS objetivo (siguen abiertos desde R-04); ningún criterio de render se ha aplicado.
- [PREGUNTA] ¿Se relaja TR-agua-010 (60 s con asentamiento) o se adopta un asentamiento no explícito?
- [PREGUNTA] ¿La conservación de agua exacta del pilar 3 se garantiza con enteros? Hoy float32 da 1e-8 a 5e-4.
- [PREGUNTA] ¿La tormenta sobre todo el mapa (84 % de celdas) se cuenta como evento aparte con su propio método (GPU, celda gruesa)?

## Revisión
No se ha lanzado el agente `technical-director` (no se pidió expresamente); la revisión es del propio spike:
- **¿La medición es justa?** Los cuatro métodos usan la misma semilla, el mismo terreno y los mismos caudales; las dos opciones de render reciben la misma edición. Dos desigualdades a favor de una opción: el sistema propio no tiene LOD ni optimizaciones (puede mejorar), Terrain3D se mide sin la colisión salvo en la verificación. Las medidas a 8 km con `--substeps` y el denso de 20 subpasos son de menor calidad (sin calentar el JIT por separado). La fidelidad de A3 no es válida; la partición de C3 a 4 km tampoco.
- **¿La conclusión se sigue de los datos?** Las cifras de coste, el asentamiento y la tormenta sí. La recomendación de la red 1D es de coste, no de fidelidad. Lo que dice sobre Terrain3D no incluye verificación visual.
- **Pendientes de medida que podrían cambiar la recomendación:** GPU disperso; 2D con canal subcelda; el asentamiento alternativo; la actualización visual de Terrain3D.
