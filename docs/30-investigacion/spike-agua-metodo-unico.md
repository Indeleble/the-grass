---
titulo: Spike — método de agua único para todas las velocidades de juego
sistema: transversal
estado: borrador
fecha: 2026-11-27
relacionados: [docs/30-investigacion/spike-terreno-agua-caminos.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md]
origen: segundo spike del agua (continúa el resultado PARCIAL del primero)
resultado: parcial   # A: parcial · B: concluyente (cauce) · C: concluyente · D: parcial · E: no medido
---

# Spike: ¿qué método de agua, el mismo a cualquier velocidad, cabe en el presupuesto y con qué fidelidad?

## Pregunta
¿Qué método de agua, **el mismo a cualquier velocidad de juego**, cabe en el presupuesto en la máquina de referencia, con qué fidelidad, y cuál es la velocidad máxima que permite?

Restricción de diseño (`partida/tiempo`, regla 10, aprobada): la partida da el mismo resultado a cualquier velocidad; la velocidad solo cambia cuántos pasos se simulan por segundo real. No vale un método distinto por velocidad. Decisión del usuario (2026-11-27): la velocidad 50x no es crítica; puede eliminarse o tener otro tope si los datos lo piden.

## Requisitos que lo motivan
| TR | Requisito |
|---|---|
| TR-agua-001 | Método del agua: red 1D + 2D local o rejilla única |
| TR-agua-003 | CPU o GPU, con referencia en CPU |
| TR-agua-004 | Activación dispersa coherente con lo que leen otros sistemas |
| TR-agua-007 | Determinismo del agua: orden estable, cantidades discretas |
| TR-agua-009 | Presupuesto de coste por tick |
| TR-agua-010 | Asentamiento dentro de los 60 s de generación |
| TR-mapa-001, TR-mapa-002 | Rejilla compartida, 4 a 8 km, generación ≤ 60 s (4 km) |
| TR-determinismo-001 | Mundo determinista por semilla |

## Decisiones que alimenta
ADR del método del agua; ADR de rejilla y resolución; ADR de determinismo del agua (enteros); ADR de tiempo (velocidades y `paso_mundo_s`); ADR de asentamiento.

## Punto de partida
Ficha y código del primer spike (`docs/30-investigacion/spike-terreno-agua-caminos.md`, resultado PARCIAL). Del primer spike se copia a esta carpeta lo necesario; no se referencia.

## Restricciones
- `Simulation` en C# puro sin Godot; sin `DateTime` ni `Random` globales; valores de balance en `config/params.json`.
- Código del spike desechable, fuera de `src/`.
- Determinismo: mismo hash en la misma máquina; la igualdad entre PCs no se exige.
- Las especificaciones aprobadas no se editan: los cambios que pidan los datos van como hallazgo.

## Criterios (fijados con el usuario el 2026-11-27, antes de medir)
- **Máquina de referencia:** PC de gama media actual de unos 8 núcleos y 16 hilos. Se mide en el portátil limitando el proceso a 16 hilos lógicos (afinidad: los 8 núcleos de rendimiento con hyper-threading) y se anota. También se informa con 1 hilo.
- **Presupuesto del agua:** como mucho el 25 % de la CPU a la velocidad máxima de cada candidata. Operativamente: tiempo de reloj del agua por segundo real ≤ 250 ms con 16 hilos (equivale a 4 de 16 hilos ocupados).
- **Paso del mundo:** `paso_mundo_s` = 60 s como base; barrido de 30, 120 y 180 s solo en la parte A (el criterio queda [PREGUNTA]).
- **Pasos por segundo real:** 86 400 s / `paso_mundo_s` / `duracion_dia_real_s` (240 s) × velocidad = 6, 30, 60, 120 y 300 pasos por segundo a 1x, 5x, 10x, 20x y 50x con un paso de 60 s.
- **Tiempo máximo:** 1 día de trabajo. Orden A, B, C, D; la parte E solo si ninguna candidata de A cabe.
- Reglas de medición: Release, calentamiento, 5 repeticiones, mediana y máximo; misma semilla y mismos caudales (hidrología F1, `factor_calendario` = 365,25 / 60) en todas las candidatas.

| # | Métrica | Cómo se mide | Criterio |
|---|---|---|---|
| A1 | Coste por paso (ms, mediana y máx.) de cada candidata: (1) red 1D + 2D local, (2) 2D dispersa explícita de 2 m, (3) 2D implícita con paso de 60 s | Consola, 4 km, estiaje, primavera y pico, 16 hilos y 1 hilo | Dato |
| A2 | Velocidad máxima: la mayor v con ms/paso × pasos/s ≤ 250 ms por segundo real | A partir de A1 | ≤ 25 % de la CPU |
| A3 | Fidelidad frente a una 2D fina de 0,5 m con lecho monótono y cauce de 6 celdas: caudal en 3 puntos de control (error del pico y del tiempo del 50 % del escalón), extensión inundada en la crecida (área e IoU), nivel de una charca y de un embalse tras un terraplén | Mismo caso en todas | Dato; umbrales propuestos, [PREGUNTA]: caudal ≤ 5 %, nivel ≤ 5 cm, IoU ≥ 0,9 |
| B1 | Asentamiento no explícito (priority-flood + caudal base): tiempo en 4 km | Cronómetro por fase | ≤ 60 s (TR-agua-010) |
| B2 | Parecido con el asentamiento explícito: diferencia de nivel, IoU, caudal de salida | Misma semilla y terreno | Dato |
| C1 | Conservación exacta con enteros | Σ entradas − Σ salidas − Δ almacenado | = 0 exacto (TR-agua-007) |
| C2 | Coste entero frente a float32 | ms/paso, misma carga | Dato |
| C3 | Determinismo: mismo hash en 2 ejecuciones y con 1, 8 y 16 hilos | FNV-1a tras N pasos | Idéntico |
| D1 | Tormenta de 20 mm en todo el mapa: coste y estrategias | 4 km, fracción con escorrentía y reparto en pasos | Dato; cabe si ≤ 250 ms/s |
| D2 | Misma salida al agrupar los pasos de otro modo (a cualquier velocidad) | Hash | Idéntico |
| E | GPU dispersa | Solo si ninguna candidata de A cabe | Si no, NO MEDIDO con motivo |

Cambios posteriores a los criterios: ninguno.

## Plan
1. Copiar el generador de terreno y el agua 2D del primer spike; corregir el cauce (lecho monótono, ≥ 3 celdas en la referencia).
2. A: tres candidatas y la referencia fina; coste, velocidad máxima y fidelidad.
3. B: priority-flood y caudal base frente al asentamiento explícito.
4. C: agua con cantidades enteras.
5. D: tormenta y estrategias.
6. Cierre: ficha, informe.
- Código: `prototypes/spike-agua-metodo-unico/` · Salidas: `prototypes/spike-agua-metodo-unico/resultados/`

## Registro de ejecución
Máquina de todas las filas: portátil i7-13700HX (16 núcleos, 24 hilos), 31,7 GB, RTX 4070 Laptop (sin uso: no hay GPU en este spike), Windows 11 10.0.26300, .NET SDK 8.0.428 (runtime 8.0.34), `Release`, **proceso limitado por afinidad a 16 hilos lógicos (máscara 0xFFFF: los 8 núcleos de rendimiento con hyper-threading)** salvo la fila de 1 hilo. Código: commit b102a9b (rama `sesion/spike-agua-2`); resultados en bruto: commit 927558d. Comando base: `dotnet sim/bin/Release/net8.0/SpikeAgua.dll <orden>` desde `prototypes/spike-agua-metodo-unico/` (lotes en `scripts/run-all.ps1`).

| Fecha | Comando | Resultado (archivo de `resultados/`) |
|---|---|---|
| 2026-11-27 | `fid --methods exp,imp,c1:0,c1:0.1,c1:0.2,c1:0.3,c1:1000` | `A3-fid-4.txt` (la primera, `A3-fid-prueba.txt`, usó una versión de la implícita que no propagaba el frente y se descarta) |
| 2026-11-27 | `charca`, `embalse` | `A3-charca.txt`, `A3-embalse-3.txt`. `A3-embalse.txt` y `A3-embalse-2.txt` se descartan: la candidata 1 arrancaba con otro volumen inicial (agua de llanura de la 1D en el cauce de la 2D) y, en la primera, con zonas solapadas |
| 2026-11-27 | `cost` (4 km, celda 2 m, 16 hilos, 5 × 20 pasos tras 4 h de calentamiento) | `A1-cost-4km-c2-16h.txt`, `A1-cost-c1-umbrales.txt` |
| 2026-11-27 | `cost --paso 30/120/180`, `cost --threads 1` | `A1-cost-paso*.txt`, `A1-cost-1hilo.txt` |
| 2026-11-27 | `settle` | `B-settle.txt` |
| 2026-11-27 | `int`, `int --norain --skip-det [--unit 0.1/10]`, `cost --methods exp,int --flows pico` | `C-int.txt`, `C-int-norain.txt`, `C-int-plateau*.txt`, `C-cost-int-vs-float.txt` |
| 2026-11-27 | `storm --det`, `storm --only-det --det --lado 1000`, `storm --celda 4/8` | `D-storm.txt`, `D2-det.txt`, `D-storm-celda*.txt` (la primera prueba de D2 agrupaba 50 pasos en lugar de 48 con ráfagas de 10: error del spike; se repitió con ráfagas de 12 en `D2-det.txt`) |

## Qué se midió exactamente (y qué no)
- **Agua 2D explícita (candidata 2 y referencia):** forma inercial local (de Almeida y Bates, 2012), float32, trozos de 32×32 con activación dispersa, paso con CFL, actualización «gather». Es el código del primer spike con la rejilla generalizada. La referencia es la misma con celda de 0,5 m.
- **Candidata 3:** onda difusiva 2D implícita (Manning) con gradiente conjugado con precondicionador de Jacobi y 2 iteraciones de Picard, una resolución por paso de 60 s. Es una implementación mínima mía, sin multimalla ni tratamiento riguroso de seco/mojado: los números de la candidata 3 valen para **este solver**, no para el esquema implícito en general.
- **Candidata 1:** red 1D de onda cinemática implícita con sección compuesta del valle (cauce exacto y llanura tomados del perfil de generación; conveyance por subsecciones) sobre todo el río, más parches 2D explícitos que sustituyen un tramo de secciones cuando la profundidad 1D supera la orilla más un umbral (0; 0,1; 0,2; 0,3 m) o dentro de zonas fijas (obras). El 2D recibe el caudal del 1D aguas arriba y devuelve el de su última columna. La variante con umbral 1000 m (nunca activa 2D) y la de 0,3 m (que a estos caudales tampoco se activa) son **1D sola con mapa de inundación por cota**. La 1D no modela remanso: el embalse solo funciona porque se declara su zona 2D.
- **Terreno:** el del primer spike con el cauce corregido (lecho plano y monótono en x, independiente del muestreo; en la referencia, 6 celdas de ancho; 0 pasos a contrapendiente comprobado). Fidelidad: valle de 1 km, ruido de 0,1 m; coste: 4 km, ruido de 0,6 m como en el primer spike. **No es el generador real** (cota inferior de la complejidad del terreno).
- **Hidrograma de fidelidad (1 km):** 0,5 h a estiaje (0,183 m³/s), subida lineal de 1 h al pico (3,026), meseta de 2 h, bajada de 1 h y 1 h a estiaje; caudales de hidrología F1 con `factor_calendario` = 365,25 / 60; entrada por la columna 0 del cauce, salida libre por la última. Puntos de control en x = 250, 500 y 750 m. Extensión inundada = celdas con lámina > 0,05 m en una trama común de 2 m (la referencia, agregada: celda mojada si lo está al menos la mitad).
- **Presupuesto:** ms de reloj de pared por paso × pasos por segundo real / 1000 ≤ 0,25 con 16 hilos. Equivale a ocupar un 25 % de la capacidad de 16 hilos solo si el resto de la simulación usa los otros hilos; la escala de hilos del agua es floja (1 hilo: 4,3 a 4,9 veces más lento que 16).
- **NO MEDIDO:** GPU dispersa (parte E; ver Resultados); 8 km; terreno del generador real; humedad del suelo, acuífero, evaporación e infiltración dentro del agua; compuertas y pasarelas; la candidata 3 con un solver serio; el reparto de lluvia con infiltración real (se parametriza la fracción con escorrentía); doble precisión de Godot.

## Resultados
### A1 y A2 — coste por paso y velocidad máxima (4 km, celda 2 m, 16 hilos, paso de 60 s = 6 pasos/s a 1x)
ms por paso, mediana (máx.) y velocidad máxima con la mediana, con el criterio de 250 ms de agua por segundo real:

| Candidata | Estiaje (0,183 m³/s) | Primavera (1,826) | Pico (3,026) |
|---|---|---|---|
| 2. 2D explícita dispersa | 43,9 (45,1): **0,95x** | 134,3 (176,3): **0,31x** | 160,5 (175,6): **0,26x** |
| 3. 2D implícita (mi solver) | 151 (158): 0,28x | 220 (245): 0,19x | 310 (353): 0,13x |
| 1. 1D + 2D, umbral 0 (2D en todo el río en cuanto desborda) | 0,07: 608x | 189 (195): 0,22x | 213 (273): 0,20x |
| 1. 1D + 2D, umbral 0,1 m | — | 187 (198): 0,22x | 210 (219): 0,20x |
| 1. 1D + 2D, umbral 0,2 m | — | 229 (258): 0,18x | 275 (323): 0,15x (2449 activaciones: oscila) |
| 1. 1D + 2D umbral 0,3 m o 1D sola | 0,03–0,04: >1000x | 0,13: **318x** | 0,11 (máx. 0,41): **373x** (101x con el máximo) |

Parte del tiempo, como porcentaje de los 250 ms (50x = 300 pasos/s): la 1D sola ocupa el 3–4 % del segundo a 50x (0,11–0,13 ms × 300); ninguna variante con 2D en todo el río cabe a 1x en primavera ni en pico.
- **Paso del mundo** (pico, 2D explícita): 79,6 ms con 30 s, 160,5 con 60 s, 346 con 120 s, 547 con 180 s. Los ms **por segundo de mundo** casi no cambian (2,65; 2,67; 2,89; 3,04), así que el reparto de CPU a 1x es el mismo (95–109 %): el coste del agua lo marca el CFL, no `paso_mundo_s`. En estiaje igual (27–28 % a 1x con cualquiera). Un paso mayor solo ayuda a la 1D y al reparto de otros sistemas.
- **Hilos** (2D explícita, 4 km): 1 hilo, 190 ms en estiaje y 791 ms en pico, frente a 44 y 161 ms con 16 hilos (4,3 y 4,9 veces).
- La candidata 1 con 2D en todo el río es más cara que la 2D sola (189 frente a 134 ms en primavera): el acoplamiento (parche con banda de ±250 m, volumen equivalente por sección) tiene sobrecoste propio.

### A3 — fidelidad frente a la 2D fina de 0,5 m (valle de 1 km)
Referencia: 1206 ms por paso, cierre de volumen 1,7e-8. Cauce de la referencia de 6 celdas, lecho monótono.

| Candidata | Error del pico (3 puntos) | Error de la meseta | Tiempo del 50 % del escalón (ref. 57 / 76 / 101 min) | IoU extensión en la meseta | Cierre de volumen |
|---|---|---|---|---|---|
| 2. 2D explícita 2 m | 0,0 / 0,1 / 0,2 % | 0,0 / 0,1 / 0,6 % | 58 / 77 / 104 | **0,928** | 6e-10 |
| 3. implícita | 0,6 / −0,9 / −3,0 % | −1,3 / −3,9 / **−10,1 %** | 63 / 86 / 122 | 0,824 | **2,5e-2** |
| 1. umbral 0 | 6,1 / 5,4 / 1,2 % | 0,5 / 2,0 / 2,0 % | 67 / 82 / 111 | 0,897 | 4e-9 |
| 1. umbral 0,1 m | 6,3 / 8,1 / 2,7 % | 2,9 / 2,5 / 1,4 % | 60 / 84 / 117 | 0,876 | 1e-8 |
| 1. umbral 0,2 m | 9,1 / 10,7 / 6,2 % | 3,5 / 6,0 / 4,2 % | 62 / 82 / 111 | 0,864 | 5e-8 |
| 1. umbral 0,3 m o 1D + mapa de cota | **0,1 / 0,2 / 0,6 %** | 0,1 / 0,6 / 2,7 % | 63 / 86 / 118 | 0,860 | 1e-6 |

- Con el lecho monótono la 2D explícita de 2 m, con el cauce de 1,5 celdas, reproduce la referencia a ≤ 0,2 % en el pico: **el defecto del primer spike (retención en el cauce, hallazgo 3) era del muestreo del lecho, no del método ni de la celda**.
- La 1D llega 6 a 17 minutos (10 a 17 %) más tarde que la 2D en el 50 % del escalón; la extensión tiene IoU 0,86.
- Tras la recesión (1 h a estiaje) la referencia conserva 36 900 m² mojados en microdepresiones del ruido, la 2D de 2 m 15 916 m² (IoU 0,43), la 1D 14 588 m² (0,39): las depresiones de 10 cm que la rejilla de 2 m o la sección 1D no ven no son comparables; el agua retenida en charcas de verdad se trata como zonas 2D fijas (siguiente punto).
- **Charca** (radio 18 m, 1,5 m de profundidad, mitad oeste llena a 1 m, 2 h): nivel final frente al analítico del volumen: referencia −0,0 cm, 2D explícita −0,1 cm, implícita 0,0 cm y parche 2D de la candidata 1 −0,1 cm; pérdida de volumen 0 %. Oscilación residual (desviación típica del nivel) de 7 a 12 cm en todos (ref. 10,6). Coste: 2,1 ms por paso el parche, 4,1 la 2D sobre el mapa de 1 km.
- **Embalse tras terraplén** (3 h, 1,826 m³/s, cota de coronación 1,6 m sobre el lecho, zona 2D fija 100–900 m, mismo estado inicial en todas): nivel en x = 760 m a 1/2/3 h: referencia 39,507 / 39,657 / 39,806; 2D explícita 39,594 / 39,810 / 39,744; candidata 1 39,584 / 39,718 / 39,932; implícita 39,485 / 39,917 / 39,588. La diferencia máxima con la referencia es de 0,13 m, del orden de la oscilación del nivel en un punto del cauce. Volumen almacenado a las 3 h: 20 449 (ref.), 20 447, 20 534 y 20 453 m³; superficie mojada 100–900 m: 89 328 (ref.), 86 160, 86 640 y 89 480 m². Con un único punto de nivel y la oscilación observada, **el dato no separa las candidatas** en el embalse.

### B — asentamiento no explícito
- **B1, 4 km, celda 2 m (4 M celdas), caudal de primavera sin pico (1,826 m³/s):** priority-flood (Barnes) 584 ms (2 888 depresiones, 1 359 de más de 5 cm, 1,22 M m³ en total, profundidad máxima 7,6 m: del ruido del generador); caudal base en 1D y mapa de inundación conectado por cota 30 ms (399 secciones, 96 896 celdas mojadas, 387 584 m², 86 072 m³). **Total 0,61 s, en un hilo, frente al criterio de 60 s** (la generación del terreno de este spike, 67 ms, es solo una cota inferior). Con la charca de prueba, el nivel de desborde sale de la inundación por prioridad: 39,507 m (1,318 m sobre el fondo).
- Para comparar: un día de asentamiento explícito a 4 km cuesta 1440 pasos × 134 ms = 193 s con 16 hilos (primer spike, 24 hilos: 340 s), y hacen falta como mínimo 5 días estables.
- **B2, 1 km, 8 h de agua explícita a 2 m con el mismo caudal frente al mapa no explícito:** a las 4 h el volumen se estabiliza (dV por hora < 1 %); IoU de extensión **0,869**; diferencia media de lámina sobre la unión 2,1 cm; volumen 8 814 m³ (mapa) frente a 8 684 (explícito), razón 1,015; niveles en x = 250/500/750 m: +1,4 / −2,1 / +1,8 cm. Tiempo: 3,0 ms frente a 23 223 ms.
- No se ha comparado el llenado de charcas con agua explícita (el explícito parte seco y no llena depresiones desconectadas); el mapa no explícito solo llena por conexión con el cauce y por el nivel de desborde de las zonas marcadas.

### C — cantidades enteras
- **C1 conservación:** con unidades enteras (1 L por unidad, entrada 34,3 M unidades, lluvia 20 M, salida 46,7 M) el balance «entrada + lluvia − salida − almacenado» da **0 exacto** contando las 898 688 unidades iniciales (aritmética `long`); con float32 (2D explícita, balance en `double`) el cierre relativo es 1,4e-10 en este escenario (7e-6 m³ de 54 327 m³) y de 6e-10 a 1e-8 en los de la fidelidad: no llega a exacto, pero queda tres órdenes por debajo del 1e-5 a 5e-4 del primer spike (que incluía infiltración acumulada en float).
- **Fidelidad del entero respecto de float32** (fin de la meseta, 1 km, sin lluvia): con 1 L por unidad (0,25 mm de lámina por unidad en celda de 2 m), IoU 0,943, diferencia media 1,6 cm, diferencia máxima 0,73 m en alguna celda, volumen +6,5 % (17 587 frente a 16 508 m³): los flujos por debajo de una unidad con tope de un cuarto del donante retienen agua en las láminas finas. Con **0,1 L por unidad (0,03 mm), IoU 1,000, diferencia máxima 9,3 mm, volumen idéntico**. Con 10 L, IoU 0,784 y volumen +41 %. `int32` alcanza: una celda de 2 m con 4,5 m de lámina son 180 000 unidades de 0,1 L.
- **C2 coste** (4 km, pico, 1 L): entero 228,5 ms por paso frente a 160,8 ms float32 (1,42 veces); en 1 km 56 frente a 32 ms (1,75 veces).
- **C3 determinismo** (1 km, 120 pasos con lluvia): hash idéntico en dos ejecuciones con 16 hilos y con 8 y 1 hilo, tanto en float32 como en entero.

### D — tormenta de 20 mm en todo el mapa (4 km)
Parametrizada con la fracción del mapa que produce escorrentía (parches de 60 m elegidos por hash con semilla; el resto se infiltra en el paso diario). Coste por paso con la 2D explícita, 16 hilos, 120 pasos (el presupuesto a 1x son 41,7 ms por paso):

| Fracción con escorrentía | Celda 2 m (mediana / máx., ms) | Celda 4 m | Celda 8 m |
|---|---|---|---|
| 100 % | 2670 / 3645 | 376 / 492 | 59,5 / 116 |
| 25 % | 1604 / 1949 | 249 / 282 | 33,9 / 41,9 |
| 5 % | 601 / 743 | 114 / 132 | 20,4 / 22,9 |

- Repartir la lluvia en 24 pasos (en lugar de uno) **no baja el máximo ni la mediana** de la celda de 2 m (2807 frente a 2670 ms con el 100 %) y solo adelanta los primeros pasos. Con 5 % de escorrentía se activan igualmente 2,5 M de las 4 M celdas porque el parche (60 m) es del tamaño del trozo (64 m): sin agrupación espacial la activación dispersa no ahorra.
- Velocidad máxima solo para el paso más caro: celda 2 m 0,01 a 0,06x; celda 4 m 0,08 a 0,31x; celda 8 m **0,36 a 1,8x**. La celda de 8 m es una prueba de coste: **su fidelidad no se midió**.
- La candidata 3 en la tormenta **no es válida**: tras el primer paso (4,9 s) ya no queda agua activa (4096 celdas), porque el recorte de profundidades negativas elimina láminas finas (coherente con el cierre de 2,5 %).
- La candidata 1 no sirve para la tormenta: la 1D no representa la escorrentía de ladera; con escorrentía generalizada el coste es el de la 2D.
- **D2 (mismo resultado a cualquier velocidad):** mapa de 1 km, tormenta con 25 % de escorrentía repartida en 24 pasos, 48 pasos: el hash es idéntico emitiendo los pasos de uno en uno, en ráfagas de 12 y con 16, 8 y 1 hilo. La velocidad solo cambia cuántos pasos se piden por segundo.

### Parte E
**NO MEDIDO.** El criterio era medirla solo si ninguna candidata de A cabe. La 1D sola cabe hasta 50x; las demás no caben a 1x con pico. La GPU sigue pendiente para dos usos que sí lo necesitarían: la tormenta y el 2D local en crecida (el primer spike midió que la GPU densa es 3,8 veces más lenta que el CPU disperso en el cauce y 6,5 a 8,9 veces más rápida que el CPU denso).

## Hipótesis
| Hipótesis | Estado | Dato |
|---|---|---|
| (Spike 1) La red 1D más 2D local es suficientemente fiel | CONFIRMADA para la 1D compuesta con mapa de cota en un valle sin obras (error del pico ≤ 0,6 %, IoU 0,86, llegada 10–17 % tarde); REFUTADA para la 1D + parche 2D de este acoplamiento (5–10 % en el pico, peor que la 1D sola) | A3 |
| (Spike 1) La retención del cauce de 2 celdas era un defecto del método | REFUTADA: era del muestreo del lecho | 2D de 2 m con lecho monótono: ≤ 0,2 % en el pico |
| 1D + 2D cuesta mucho menos que la 2D | CONFIRMADA solo mientras el agua esté dentro de la sección compuesta (0,03–0,13 ms); con 2D en el desbordamiento cuesta igual o más que la 2D sola | A1 |
| El método implícito permite pasos largos y velocidades altas | NO PROBADA con un solver serio; REFUTADA para el mío (más caro que el explícito y no conserva el agua) | A1, A3, D |
| El paso del mundo mayor abarata el agua | REFUTADA para los métodos 2D (el CFL manda) | A1, barrido del paso |
| float32 no cierra el balance; los enteros sí | CONFIRMADA con la condición de la unidad (0,1 L) | C |
| El asentamiento no explícito cabe en 60 s | CONFIRMADA para el cauce y su llanura (0,6 s a 4 km); NO PROBADA para el llenado de depresiones de verdad | B |
| La activación dispersa basta en la tormenta | REFUTADA (2,5 M a 4 M celdas activas aun con el 5 % de escorrentía) | D |

## Hallazgos que contradicen o dejan en el aire a las especificaciones aprobadas
(Las especificaciones aprobadas no se editan; esto es para `/propagate-design-change` y el ADR.)
1. **`partida/tiempo`: las velocidades que caben dependen del método del agua, no del paso.** Con el criterio de 250 ms por segundo real, a 4 km y con 16 hilos: 2D explícita 0,26x en una crecida de pico y 0,95x en estiaje; 1D compuesta 300x o más. Si el agua es 2D en todo el mapa, ni 1x se sostiene en crecida (se pierde tiempo real, no pasos: regla 11); con 1D hasta 50x ocupa el 4 %. La velocidad 50x solo cabe con el 1D como método de las crecidas. `paso_mundo_s` no cambia el coste 2D (el CFL manda): decidirlo por latencia y por los demás sistemas.
2. **Hidrología, «Pendiente de arquitectura»:** la estrategia «1D en todo el mapa y 2D local» solo es barata si el desborde cabe en la sección compuesta; el umbral de activación del 2D es una decisión de calidad: umbral 0,3 m o más (nunca activo en las crecidas de este valle) da IoU 0,86 y 10–17 % de retraso; activar el 2D al desbordar cuesta como la 2D sola y no mejora la fidelidad con este acoplamiento. Falta remanso en la 1D: una obra (terraplén) exige zona 2D declarada.
3. **Hidrología, TR-agua-010 y regla 16:** el asentamiento no explícito da el estado del cauce y la inundación de primavera en 0,6 s a 4 km (IoU 0,87, niveles ±2 cm frente al explícito). El asentamiento explícito (5 días × 193 s) no cabe en 60 s. Queda decidir cómo entran las charcas desconectadas y el criterio de convergencia (reglas 16 y 17), que el método no explícito no necesita.
4. **Hidrología, regla 4 (tormenta):** la 2D a 2 m no cabe (0,6 a 2,7 s por paso); solo una celda gruesa (8 m) se acerca a 1x. Hay que decidir si la tormenta es un evento con método propio (celda gruesa, escorrentía agrupada) y cuánta velocidad se limita durante él. El reparto de la lluvia en pasos no ayuda.
5. **TR-agua-007 (cantidades discretas):** una unidad de 0,1 L reproduce float32 (volumen idéntico, IoU 1,0); con 1 L el entero retiene un 6,5 % más de agua en las láminas finas. Coste 1,4 veces el de float32. El hash no cambia con los hilos.
6. **Generación, V14 (cauce ≥ 2 celdas):** con lecho monótono, una celda de 2 m y 1,5 celdas de cauce ya reproduce la referencia en el caudal (≤ 0,2 %). La restricción del primer spike se debía al muestreo del lecho; revisar qué exige V14 una vez fijado cómo se talla el cauce (propuesta, sin editar).
7. **Coste de la 1D con 2D acoplado:** el parche 2D acoplado tiene un sobrecoste propio del 40 % sobre la 2D sola y oscila entre activación y desactivación con umbrales cerca del nivel de crecida (hasta 2449 activaciones en 240 pasos con 0,2 m); necesita histéresis temporal, no solo de nivel.

## Conclusión
**Resultado por parte:**
- **A: PARCIAL.** Separa las candidatas por coste (1D ≫ las demás) y por fidelidad (2D explícita ≥ 1D compuesta > 1D + 2D acoplada), da la velocidad máxima de cada una y corrige el defecto del primer spike. No concluye la candidata 3 (solver básico), la GPU (parte E), 8 km, ni un valle distinto al sintético.
- **B: CONCLUYENTE** para el cauce y la inundación de primavera (0,6 s, IoU 0,87); **NO MEDIDO** el llenado de depresiones desconectadas frente a un explícito.
- **C: CONCLUYENTE** (exactitud, determinismo y la unidad necesaria), con el coste de 1,4 veces.
- **D: PARCIAL.** Demuestra que la tormenta no cabe en 2D de 2 m y que repartirla no ayuda; la celda gruesa solo tiene coste, sin fidelidad; la implícita no vale.

**Velocidad máxima que cabe (4 km, 16 hilos, paso de 60 s, 250 ms por segundo real, mediana):**

| Opción | Estiaje | Primavera | Pico | Tormenta de 20 mm (2 m / 8 m) |
|---|---|---|---|---|
| 2D explícita, celda 2 m | 0,95x | 0,31x | 0,26x | 0,01–0,06x / 0,36–1,8x |
| 2D implícita (mi solver) | 0,28x | 0,19x | 0,13x | no válida |
| 1D + 2D al desbordar (umbral 0–0,2 m) | 608x | 0,15–0,22x | 0,15–0,20x | = 2D |
| 1D compuesta + mapa de cota (o umbral ≥ 0,3 m) | > 1000x | 318x | 373x (101x con el máximo) | no aplica |

**Recomendación** (ordenada por los datos; la elección es del usuario):
1. **Método único: 1D compuesta sobre todo el río con mapa de inundación por cota**, y 2D explícita solo en zonas declaradas (obras, charcas, embalses) y, si hace falta, un 2D de crecida con umbral alto. Cabe hasta 50x (el 4 % del segundo), tiene error de caudal ≤ 0,6 % y IoU 0,86; costes: 10–17 % de retraso en el frente, sin remanso, sin escorrentía de ladera. Es el único método medido que da el mismo resultado a cualquier velocidad y llega a 50x.
2. **2D explícita en todo el valle (2 m):** la más fiel (≤ 0,2 %, IoU 0,93), pero 0,95x en estiaje y 0,26–0,31x en crecida: la velocidad máxima sería 1x con pérdida de tiempo real en las crecidas (regla 11) y una velocidad máxima de menos de 1x; no deja velocidades 5x ni 10x.
3. **1D + 2D al desbordar acoplada:** peor fidelidad que la 1D sola (5–10 % en el pico) y coste de la 2D. No aporta con este acoplamiento.
4. **2D implícita:** no se puede ordenar con este solver.
- Asentamiento: el mapa no explícito (0,6 s). Cantidades: entero de 0,1 L (hash invariante con los hilos). Tormenta: método propio (celda gruesa y escorrentía agrupada) a decidir, con límite de velocidad durante el evento.

## ADR propuestos
- **ADR del método del agua** (transversal; TR-agua-001, 003, 004, 009; TR-determinismo-001): 1D compuesta + zonas 2D declaradas frente a 2D en todo el valle; umbral de activación; velocidad máxima de cada una; qué hace el agua en la crecida de pico.
- **ADR de asentamiento** (TR-agua-010): mapa no explícito (priority-flood + base + conexión) y criterio de las depresiones desconectadas.
- **ADR de determinismo y unidades del agua** (TR-agua-007): cantidades enteras de 0,1 L, orden fijo, hash sin dependencia de hilos.
- **ADR de tiempo** (con `partida/tiempo`): velocidades máximas por método, `paso_mundo_s` y la regla de pérdida de tiempo real durante crecidas y tormentas.
- **ADR de tormenta** (TR-agua-004, 009): método propio, celda gruesa y agrupación de escorrentía.

## Preguntas nuevas
- [PREGUNTA] ¿Se acepta que el agua sea 1D en las crecidas y 2D solo en zonas declaradas, con el 10–17 % de retraso del frente y sin remanso salvo en obras?
- [PREGUNTA] Umbrales de fidelidad (propuestos: caudal ≤ 5 %, nivel ≤ 5 cm, IoU ≥ 0,9): con ellos la 1D sola tiene IoU 0,86 y no cumple; ¿se baja el umbral de la extensión o se acepta 2D en crecida a 0,3x?
- [PREGUNTA] ¿Qué velocidad máxima se quiere (1x, 5x, 10x, 20x o 50x)? Con la 1D basta el 4 % para 50x; con 2D no pasa de 1x.
- [PREGUNTA] `paso_mundo_s`: el agua no depende de él; decídelo por la latencia (`partida/tiempo`, regla 11) y los demás sistemas.
- [PREGUNTA] ¿La tormenta es un evento con método propio y velocidad limitada? ¿Qué celda mínima?
- [PREGUNTA] ¿Hace falta un spike de GPU dispersa para la tormenta y el 2D local, y uno de esquema implícito con un solver serio (multimalla, seco/mojado de Casulli)?

## Revisión
No se ha lanzado el agente `technical-director` (no se pidió); la revisión es del propio spike:
- **¿La medición es justa?** Todas las candidatas usan el mismo terreno, semilla, hidrograma, estado inicial (corregido en el embalse) y presupuesto. Desigualdades: la candidata 3 es un solver mío básico y recibió menos esfuerzo; las candidatas 1 y 2 comparten el núcleo explícito; la candidata 1 tiene un acoplamiento sin optimizar (sobrecoste del 40 %); la 1D usa un perfil de sección tomado del generador (no del raster); la fidelidad se midió en un solo valle de 1 km con un cauce sinuoso y sin afluentes; el nivel del embalse se midió en un solo punto con oscilación de ±0,1 m; los tiempos de coste a 4 km tienen ruido de 0,6 m del generador.
- **¿La conclusión se sigue de los datos?** Las cifras de coste, el asentamiento, la conservación y el determinismo, sí. «La 1D sola es la mejor» se sigue del coste y de un error de caudal ≤ 0,6 %, pero su extensión (IoU 0,86) está por debajo del umbral propuesto (0,9) y no se ha medido con afluentes, canales ni obras más allá del embalse con zona 2D declarada. La recomendación sobre la implícita no se sigue de los datos (solver básico).
- **Errores del spike detectados y corregidos antes de cerrar:** primera implícita que limitaba el avance del frente a una celda por paso; zonas 2D solapadas y estado inicial distinto en el embalse; ráfagas de 10 sobre 48 pasos en D2. Las salidas erróneas se conservan en `resultados/` y la ficha las marca como descartadas.
