---
titulo: Spike — Campo local de la casa a escala (SP-6c)
sistema: transversal
estado: borrador
fecha: 2026-12-07
relacionados: [docs/30-investigacion/spike-rutas-b.md, docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md, docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md, docs/40-decisiones/adr-0028-asignacion-con-rutas.md, docs/10-sistemas/colonos/ocio/especificacion.md, docs/20-arquitectura/revision-arquitectura-2026-12-07.md, production/informes/decisiones-2026-12-07.md]
origen: SP-6c, R17 de production/informes/decisiones-2026-12-07.md (hallazgo H4 de la revisión de arquitectura del 2026-12-07)
resultado: negativo   # concluyente | parcial | negativo
---

# Spike: campo local de la casa a escala (SP-6c)

Sesión sin usuario delante (`sesion/spike-rutas-c`, Opus 5.5). Donde la skill pide confirmación se aplica la opción recomendada, marcada `[PREGUNTA: aplicada la recomendada …]` y repetida en «Preguntas nuevas».

## Pregunta
¿Cabe el **campo local de la casa** (ADR-0014 D8, salida 2 de R1; `colonos/ocio`, regla 10.5) con 1.000 colonos y 300–400 casas dentro de las cifras que lo sostienen: el reparto provisional 3 + 0,5 + 0,5 de los 4 ms (R11), `flow_field_delay_steps` = 270 con 2 hilos de fondo (R8), el cambio diario ≤ 25 ms (R9) y la memoria de rutas ≤ 256 MB a 8 km (ADR-0014, criterio 8)? Esas cifras se calibraron en SP-6b con 12 campos (H4).

## Requisitos y decisiones que alimenta
- Sin TR propio: `[PREGUNTA] falta el TR` — la revisión propone **TR-ocio-009** (campo local: forma, disponibilidad, invalidación, memoria); esta ficha propone su texto al final. Relacionados: TR-ocio-002 (pico del ocio), TR-ctrans-001/002, TR-cam-002.
- Confirma o corrige: ADR-0014 D8 (salida 2 de R1 y pregunta 9c), D11 (`flow_field_delay_steps` = 270, copia de la ventana), criterio 4 (p99 de rutas ≤ 3 ms con R1), 6, 6b, 6c y 8; el reparto 3 + 0,5 + 0,5 (ADR-0002 P9, R11).

## Restricciones
- Las de SP-6b: C# puro sin Godot ni NuGet, enteros en el estado, sin recorrer `Dictionary` para decidir, desempate por id; reglas de D12.
- **Máquina:** portátil del desarrollador, Intel i7-13700HX (16 núcleos: 8 P + 8 E, 24 hilos lógicos), 32 GB, Windows 11, .NET 8. Es el **equipo de referencia provisional (R3)**, **no el equipo de referencia definitivo de ADR-0002 P9**: toda cifra de tiempo va marcada «sin repetir en el equipo de referencia». Máquina inactiva (en paralelo solo una sesión de documentos sin cómputo).
- **Prototipo:** copia de `prototypes/spike-rutas-b/` (base v1.1, `BASE-VERSION.txt`) en `prototypes/spike-rutas-c/`. Desechable; no entra en `src/`.

## Modelo (fijado antes de medir)
La jornada sintética de SP-6b (valle `valle-1`, 4 km, 1.000 colonos, barro en el paso 0, camino terminado en el paso 500, crecida 600–900 con lectura de la lámina cada 15 pasos, carga sintética de ADR-0015/0028, 2 comedores y 4 almacenes con campos «hacia» y «desde» de 1 km) con estos cambios:
- **Configuración adoptada por ADR-0014** (no la de SP-6b): pasillo con **modelo estimado por sentido y dilatación 2** (D6); sin tope por trabajo (D8; tope por número 200); `flow_field_delay_steps` = **270**, 2 hilos de fondo (R8). Así se responde también a la parte de H5 que toca a la jornada (SP-6b midió con el modelo exacto).
- **Casas:** 350 por defecto (300 y 400 en la comprobación 2 y en la 3); en un radio de 400 m del centro (SP-6b: 250 en 240 m; con 350 no caben). Los colonos se reparten por igual entre las casas (≈ 2,9 por casa).
- **R1 aplicado:** desfase por colono `id mod 15` en las dos entradas de turno (pasos 420 y 840, `shift_stagger_steps` = 15; `colonos/trabajo`, regla 20) y en la entrada al ocio (paso 1080, `leisure_stagger_steps` = 15). Las idas al comedor (360, 780, 1200) y a casa (1260) no se desfasan: R1 no las toca. Los tramos siguientes del paseo, como en SP-6b (8–25 pasos de parada desde el anterior).
- **Campo local de la casa** (lo que se mide): por cada casa, un campo de flujo de radio `house_field_radius_m` = **250 m** (el `radio_max_m` del contexto `general_tarde`, el del pico de las 18:00) sobre una ventana de 251 × 251 celdas; se trata **igual que un campo de D11**: copia de la ventana en el paso `p`, construcción en los hilos de fondo, usable en `p + 270`, vuelta a pendiente con cualquier celda cambiada en su ventana y todos en el `DailyChangeStep`. El ocio lo lee en su propio proceso (no entra en la cola ni cuenta en `routes_max_per_step`); su coste se mide aparte («ocio») y sumado.
- `[PREGUNTA: aplicada la recomendada — forma del campo y qué tramos sirve]`. Un campo de una sola fuente da rutas exactas solo desde (o hacia) la casa. Variantes, en `house_field_mode`:
  - **0, sin campo de la casa** (solo el desfase): control.
  - **1, un campo «desde» la casa (recomendada, la que se juzga):** sirve un tramo de paseo si sale de la casa, la casa tiene el campo usable y el destino está en la ventana y alcanzado; ruta óptima. Un destino que el campo no alcanza se descarta (regla 10.2). Lo demás va a la cola como una ruta más (regla 10.5).
  - **2, pareja «hacia» y «desde» (dato):** sirve además todo tramo A → B con A y B en la ventana, como A → casa → B (ruta **no óptima**: rodea por la casa; el exceso no se mide en este spike).
  - Las tres con el mismo desfase.
- **Simplificaciones heredadas:** los colonos no andan; su posición es la del horario. **En la jornada sintética, a las 18:00 cada colono está en su puesto** (viene del trabajo), así que su primer tramo de ocio no sale de casa; la ficha lo dice al leer la comprobación 5.

## Lista cerrada de comprobaciones, métricas y criterios (fijados el 2026-12-07, antes de medir)
Reglas de medida: Release, .NET 8, calentamiento (un día entero sin medir en el mismo proceso; en el banco de campos, una pasada sin medir), **3 pasadas medidas por configuración**, **cada configuración en su propio proceso**; se informa mediana, p99 y máximo y la variación entre pasadas (mín–máx de la cifra de cada pasada). Máximo 3 pasadas por medida. Comando único: `prototypes/spike-rutas-c/scripts/medir-rutas-c.ps1`. Como en SP-6b, **los criterios de tiempo se juzgan con 4 hilos de trabajo** en el lote; se informan también 1 y 16.

| # | Comprobación | Métrica | Cómo | Criterio PASS (FAIL si no) | Origen |
|---|---|---|---|---|---|
| 1 | Coste de construir y mantener los campos | (a) por campo: copia y construcción (ms, p50/p99); rehacer todos: CPU total y tiempo real con 1, 2, 4 y 16 hilos de fondo; 300, 350 y 400 casas; 4 y 8 km. (b) en la jornada: ms del cambio diario (copias de todos los campos) y rutas p99 en pasos normales, con 1, 4 y 16 hilos de lote y 2 de fondo | (a) `rutasc-campos`; (b) `rutasb-dia --r house_field_mode=1` | Cambio diario (paso 0) ≤ **25 ms** (R9). **Propuesta:** rehacer todos los campos de las casas con 2 hilos de fondo ≤ 2,25 s reales (= 270 pasos a 50x) | ADR-0014 D8 (tabla de frontera), D11; R8, R9 |
| 2 | Memoria | bytes por campo; total de los campos de las casas; total de rutas (rejilla + sectores + 12 campos de D11 + campos de las casas + caché) con 300/350/400 casas a 4 y 8 km; copias en vuelo (pico) | `rutasc-campos` | Total de rutas ≤ **256 MB a 8 km** sin copias en vuelo (criterio 8). Dato: con las copias en vuelo del cambio diario | ADR-0014 criterio 8 |
| 3 | Retraso | esperas de la simulación a un campo (número y ms) al ritmo de 50x; latencia de cada construcción (de `p` a terminada) en pasos a 50x (p99, máx); tramos que van a la cola por campo pendiente | `rutasb-dia --ritmo 50 --hilos-campo 2 --r house_field_mode=1,flow_field_delay_steps=270`, con 350 y 400 casas | **0 esperas en las 3 pasadas** con 270 y 2 hilos (criterio 6c). Dato: latencia máxima; menor retraso sin esperas en lo medido (también 180) | ADR-0014 D11, criterio 6c; R8 |
| 4 | Invalidación | campos de casa que vuelven a pendiente por cambio (cierre del día, cada lectura de la lámina, camino terminado); ms de las copias y de rutas en esos pasos; guardar y cargar | `rutasb-dia` (los de la 5); `rutasb-guardar --r house_field_mode=1` (los 5 cortes de SP-6b) | (a) **Mismo hash en los 5 cortes** y 0 diferencias en los campos reconstruidos (criterio 6). (b) Crecida general ≤ **200 ms** a 4 km (R9). (c) **Propuesta:** el paso del camino terminado (paso normal con muchas copias) ≤ 25 ms de rutas | ADR-0014 criterios 6 y 6b; D11; R9 |
| 5 | Pico del ocio con R1 | p99 y máx de rutas por paso en pasos normales; p99 de rutas + ocio; espera máxima; cola al final del día; tramos de paseo: servidos por el campo de la casa, a la cola (por salir fuera de la casa / por campo pendiente / por destino fuera de la ventana) y descartados | `rutasb-dia --hilos 4 --r house_field_mode=<0,1,2>` y, como dato, sin R1 (`stagger=1`, modo 0) | Con el modo 1: rutas p99 ≤ **3 ms** en pasos normales, espera máxima ≤ **10 pasos** y **0** peticiones pendientes al terminar el día (criterio 4). Dato: modos 0 y 2 y sin R1 | ADR-0014 criterio 4, D8; R1, R11 |
| 6 | Determinismo | hash del día | modo 1 con 1, 4 y 16 hilos de lote; 4 hilos en dos procesos; y al ritmo de 50x frente a sin ritmo | Mismo hash en todos | ADR-0014 criterio 3 |

8 km: comprobaciones 1a y 2 (el número de casas no escala con el mapa; la rejilla y los sectores, sí). La jornada se mide solo a 4 km.

**Qué se juzga con qué:** las comprobaciones 1b, 3, 4, 5 y 6 con el modo 1 y 350 casas; el modo 2, 400 casas y sin R1 son datos.

Lo que no está en la lista va a «Pendiente».

**Cambios a la lista antes de medir** (2026-12-07, tras las pruebas de humo del prototipo, sin tocar ningún umbral):
1. Comprobación 5: la prueba de humo confirma que en la jornada sintética **ningún tramo de paseo sale de casa** (el primero sale del puesto; los siguientes, del destino anterior), así que el modo 1 sirve 0 tramos por construcción. Se mantiene el modo 1 como el juzgado y **se da también veredicto al modo 2** con los mismos umbrales (es la lectura de la regla 10.5, «fuera de él … se pide ruta», que sirve todo tramo dentro del campo).
2. Comprobación 5: se añaden como dato los modos 1 y 2 en la jornada **sin cambios** (`--sin-cambios`: sin barro, camino ni crecida), porque con la crecida de la jornada (pasos 600–900) los campos de las casas junto al río están pendientes hasta ≈ 1.170, después del inicio del ocio (1.080).

## Plan
1. Copia del prototipo (hecho). Parámetros nuevos: `casas`, `radio_casas_m`, `house_field_mode`, `house_field_radius_m`, `shift_stagger_steps`, `leisure_stagger_steps`.
2. Campos de casa como ranuras de D11 (misma copia, construcción, disponibilidad, invalidación y restauración al cargar); búsqueda de ranura por clave; invalidación por sectores tocados (exacta por celda dentro del sector).
3. Desfase de R1 en la jornada; el ocio lee el campo de la casa en su proceso, antes del lote.
4. `rutasc-campos` (1a y 2). Script único. Medir 1a/2 → 5 y 6 → 3 → 4.
- Se corta: movimiento real, exceso de la variante 2, casas construidas durante el día (la latencia de un campo nuevo es la misma que la de uno invalidado), 8 km en la jornada.
- Tiempo máximo: esta sesión `[PREGUNTA: aplicada la recomendada]`. Si se agota, se cierra con lo medido (resultado parcial).

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-12-07 | c39dcc7 | `prototypes/spike-rutas-c/scripts/medir-rutas-c.ps1` (todas las partes) | i7-13700HX portátil, 24 hilos lógicos, .NET 8.0.34, Release, GC de estación; máquina inactiva | `resultados/c1-*`, `c3-*`, `c4-*`, `c5-*`, `c6-*`: 18 configuraciones, una por proceso (commit c356049) |

## Resultados
Todas las cifras de tiempo son de **una sola máquina (i7-13700HX, portátil; referencia provisional R3), sin repetir en el equipo de referencia** de ADR-0002 P9. Terreno, colonia y jornada: los de SP-6b con 350 casas en 400 m (416 edificios), 26.377 peticiones de ruta y 14.838 de coste al día. Mediana de 3 pasadas [mín–máx]. Un campo de casa es una ventana de 251 × 251 celdas (63.001); el Dijkstra alcanza el 94–98 % de ellas.

### Comprobación 1 — Coste de construir y mantener los campos: **FAIL** (cambio diario)
`c1-campos-{4km-300,4km-350,4km-400,8km-350,8km-400}.txt` y la jornada (`c5-m1-h{1,4,16}.txt`, `c6-m1-h4-bis.txt`).
- **Por campo:** copia de la ventana 0,07–0,10 ms (p99 0,16–0,25 ms; máx 9–14 ms cuando salta la recolección de memoria); construcción 6,7 ms (p99 7,6–7,8 ms). Igual a 4 y 8 km: el campo de la casa no depende del mapa.
- **Rehacer todos** (tras el cierre del día), tiempo real (en pasos a 50x):

| Casas | CPU total | 1 hilo de fondo | **2 hilos (R8)** | 4 hilos | 16 hilos |
|---|---|---|---|---|---|
| 300 | 2,05 s | 2,04 s (244) | 1,16 s (139) | 0,59 s (71) | 0,22 s (26) |
| 350 | 2,40 s | 2,35 s (281) | **1,28 s (153)** | 0,79 s (95) | 0,25 s (30) |
| 400 | 2,73 s | 2,67 s (321) | 1,48 s (178) | 0,90 s (108) | 0,28 s (34) |

  La propuesta (≤ 2,25 s con 2 hilos) **se cumple solos**; pero en la jornada los 12 campos compartidos de 1 km (≈ 1 s con 2 hilos) van en la misma cola de construcción, y la suma es la latencia de la comprobación 3.
- **Cambio diario (paso 0), criterio ≤ 25 ms: FAIL.** Copiar 12 + 350 ventanas: **30,7–33,0 ms** con 1, 4 y 16 hilos de lote (34,2 a 50x; 35,6 con 400 casas; 44 en la jornada sin cambios; 51 con la pareja del modo 2). Sin campos de casa, 13,6 ms. Banco aislado: 30,9 [29,3–53,8] ms con búferes nuevos. Todo es copia.
- **Rutas p99 en pasos normales (modo 1):** 150 ms con 1 hilo de lote, **67 [62–69] ms con 4**, 42 ms con 16 (ver la comprobación 5).

### Comprobación 2 — Memoria: **FAIL** a 8 km
`c1-campos-*.txt`. Por campo 315 KB (5 B/celda: coste y dirección); su copia en vuelo, 504 KB (8 B/celda).

| | 4 km, 300 | 4 km, 350 | 4 km, 400 | **8 km, 350** | 8 km, 400 |
|---|---|---|---|---|---|
| Campos de las casas | 94,5 MB | 110,3 | 126,0 | 110,3 | 126,0 |
| Total de rutas (rejilla, sectores, 12 campos, caché ≈ 2 MB, casas) | 192 | 208 | 224 | **314** | 330 |
| Con la pareja (modo 2) | 287 | 318 | 350 | 425 | 456 |
| Con las copias en vuelo del cambio diario | 440 | 481 | 521 | 587 | 628 |

Criterio 8 (≤ 256 MB a 8 km): **FAIL, 314–330 MB**; sin los campos de las casas son 204 MB, así que caben unos **52 MB de campos de casa** (≈ 165 casas a 315 KB). A 4 km cumple. El pico de las copias en vuelo (+272 MB con 350 casas) no lo cubre ningún criterio.

### Comprobación 3 — Retraso: **FAIL** (270 pasos con 2 hilos no basta)
`c3-ritmo-270-casas350.txt`, `c3-ritmo-270-casas400.txt`, `c3-ritmo-180-casas350.txt` (al ritmo de 50x, 8,33 ms por paso, 2 hilos de fondo).

| Configuración | Esperas al día (3 pasadas) | Tiempo perdido | Latencia de construcción de un campo de casa: p50 / p99 / máx |
|---|---|---|---|
| 270 pasos, 350 casas | **1, 23, 47** | 3–193 ms (≤ 9 ms cada una) | 1,46–1,55 s / 2,22–2,41 s / **2,24–2,44 s = 269–292 pasos** |
| 270 pasos, 400 casas | 36, 66, 86 | 130–306 ms | 1,51–1,57 s / 2,34–2,52 s / 2,37–2,55 s = 285–306 pasos |
| 180 pasos, 350 casas (dato) | 199–225 | 743–804 ms | igual |

- Lo que fija la latencia es **rehacer a la vez los 362 campos del cambio diario** (12 compartidos de 1 km + 350 casas) con 2 hilos: ≈ 2,2–2,4 s, justo encima de los 2,25 s de 270 pasos. Con el modo 2 (700 campos de casa), la latencia máxima es 3,5 s (≈ 420 pasos).
- **Lo que haría falta medido:** 0 esperas pide un retraso ≥ 292 pasos con 350 casas y ≥ 306 con 400 (con el margen × 1,5 de R8, ≈ 440–460), o más hilos de fondo (con 4, rehacer las casas cuesta 0,79–0,90 s).
- **Tramos que van a la cola por campo pendiente:** 0 en el modo 1 (ningún tramo sale de casa, comprobación 5); **1.877 de 4.000 en el modo 2**, porque la crecida devuelve a pendiente los campos del río hasta su última lectura (900) + 270 = 1.170, después de empezar el ocio.

### Comprobación 4 — Invalidación: **PASS** en guardar y cargar y en la crecida general; propuesta del camino terminado **FAIL**
`c5-m1-h4.txt` (línea INVALIDATION) y `c4-guardar-m1.txt`.
- **Campos de casa que vuelven a pendiente:** cambio diario, los 350; **cada lectura de la lámina con crecida, 200–231** (21 lecturas, 4.344 al día); camino terminado, 159. Al día, **4.853 reconstrucciones de campos de casa** frente a 264 de los compartidos; 4,56 GB copiados al día (2,1 GB en SP-6b).
- (a) **Guardar y cargar: mismo hash `B45D3B14309ADE71` en los 5 cortes y 0 diferencias** en los 130–362 campos usables reconstruidos al cargar. **Advertencia:** en el modo 1 el campo de la casa no sirve ningún tramo en esta jornada, así que el hash no es sensible a él; lo que sí prueba la regla es la comparación directa de los campos reconstruidos.
- (b) **Crecida general ≤ 200 ms: PASS.** Rutas en los 20 pasos de crecida general: **41,7–137,5 ms** (el máximo, 780, coincide con una frontera de franja); sin campos de casa, 19,8–121 ms. Las copias de los campos de casa añaden 23–58 ms por lectura.
- (c) **Paso del camino terminado ≤ 25 ms (propuesta): FAIL, 73 ms** (35 ms de copias de 159 + 12 ventanas) en un paso normal.

### Comprobación 5 — Pico del ocio con R1: **FAIL** (modo 1 y modo 2)
`c5-m{0,1,2}-h4.txt`, `c5-m{1,2}-sin-cambios-h4.txt`, `c5-sin-r1-h4.txt`. Pasos normales, 4 hilos de lote.

| Configuración | Rutas p99 | Rutas máx | Espera máx | Pendientes al final | Tramos de paseo servidos por el campo / a la cola / descartados |
|---|---|---|---|---|---|
| **Modo 1** (juzgado) | **67 [62–69] ms** | 106 | 5 | 0 | **0** / 4.000 (todos: no salen de casa) / 0 |
| **Modo 2** | **60 [57–65] ms** | 108 | 5 | 0 | 1.230 / 2.770 (893 fuera de la ventana, 1.877 campo pendiente) / 0 |
| Modo 0 (solo el desfase) | 53 [47–54] | 112 | 5 | 0 | — / 4.000 |
| Sin R1 (SP-6b con el pasillo adoptado) | 42 [42–44] | **255** | 5 | 0 | — / 4.000 |
| Modo 1 sin cambios (dato) | 42 [41–42] | 111 | 4 | 0 | 0 / 4.000 / 0 |
| Modo 2 sin cambios (dato) | **18 [18–18]** | 93 | 4 | 0 | 3.102 / 893 / 5 |

- **Criterio (p99 ≤ 3 ms, espera ≤ 10, cola vacía):** la espera (≤ 5) y la cola (0) cumplen; **el p99 falla por un factor de 20** en el modo 1 y en el 2. Ni el mejor caso (modo 2, día sin barro ni crecida) baja de 18 ms.
- **Lo que domina:** los pasos **1082–1094**: el **primer tramo del ocio** de cada colono, que sale del **puesto** (a 150–700 m del centro) hacia un punto a ≤ 250 m de su casa. Con el desfase llegan 67–91 por paso; son búsquedas de 0,5–1 km con dilatación 2 (≈ 10.000 sectores de trabajo nominal por paso, fase paralela 77–97 ms con 4 hilos). **Ningún campo de la casa puede servir ese tramo**: el origen está fuera de su ventana. El campo solo sirve los tramos 2.º a 4.º, que ya iban repartidos por las paradas.
- **El desfase de 15 pasos baja el máximo (255 → 112 ms) pero sube el p99 (42 → 53 ms):** reparte 4 pasos muy malos en ~15 malos, que entran en el 1 % peor de los 1.414 pasos normales. Para que el primer tramo quepa en 3 ms con 4 hilos (≈ 12 ms de búsqueda, 1–2 búsquedas largas por paso) harían falta ≥ 500 pasos de desfase, más que toda la franja.
- Modo 1 frente a modo 0: las rutas son idénticas (mismo hash) pero el p99 sube de 53 a 67 ms: el coste extra es de los 2 hilos de fondo reconstruyendo 4.853 campos y de la recolección de los 4,6 GB copiados; no se separa más.
- Leer el campo en el ocio: p99 ≤ 0,001 ms (modo 1) y 0,12–0,22 ms (modo 2, con extracción de la ruta A → casa → B).
- Índices y asignación: p99 0,20–0,22 ms en todas (cabe en 0,5 ms).

### Comprobación 6 — Determinismo: **PASS**
Hash `B45D3B14309ADE71` con 1, 4 y 16 hilos de lote (3 pasadas cada uno), en un segundo proceso con 4 hilos (`c6-m1-h4-bis`) y **al ritmo de 50x con esperas reales** (`c3-ritmo-270-casas350`). Modo 2: `02F19FA5C0B5477B` en sus 3 pasadas. Misma advertencia que en la 4: en el modo 1 el campo de la casa no cambia ninguna ruta (el modo 0 da el mismo hash).

### Resumen por comprobación
| # | Comprobación | Resultado | Cifra |
|---|---|---|---|
| 1 | Coste | **FAIL** (cambio diario) | cambio diario 30,7–35,6 ms > 25; rehacer 350 casas 1,28 s con 2 hilos (cumple la propuesta solo) |
| 2 | Memoria | **FAIL** a 8 km | 314 MB (350 casas) y 330 (400) > 256; a 4 km 208–224 |
| 3 | Retraso | **FAIL** | 1–47 esperas al día con 270 y 2 hilos; latencia máx 269–292 pasos (285–306 con 400 casas) |
| 4 | Invalidación | **PASS** (a, b) · propuesta (c) **FAIL** | 5 cortes iguales; crecida general 42–138 ms ≤ 200; camino terminado 73 ms > 25; 200–231 campos por lectura de la lámina |
| 5 | Pico del ocio | **FAIL** | p99 67 ms (modo 1) y 60 ms (modo 2) frente a 3; el campo sirve 0 y 1.230 de 4.000 tramos |
| 6 | Determinismo | **PASS** | mismo hash con 1/4/16 hilos, dos procesos y a 50x |

## Hipótesis (H4 y ADR-0014 D8)
- **El campo local de la casa quita el pico del ocio** (base del reparto 3 + 0,5 + 0,5 «con las salidas de R1»): **REFUTADA.** El pico es el primer tramo, que sale del puesto, fuera de cualquier campo de casa.
- **Las cifras calibradas con 12 campos valen con un campo por casa:** **REFUTADA** para las tres: cambio diario 31–36 ms (> 25), latencia 269–306 pasos (> 270), memoria 314–330 MB a 8 km (> 256).
- **La invalidación por cualquier cambio sigue siendo exacta con cientos de campos:** CONFIRMADA (5 cortes, 0 diferencias), con la advertencia de sensibilidad dicha.

## Conclusión
**Resultado: negativo** para la pregunta: con 350–400 casas, el campo local de la casa tal como lo describen ADR-0014 D8 y `colonos/ocio` regla 10.5 **no cabe** en las cifras que lo sostienen y **no quita el pico** que justificaba el reparto. Lo que la arquitectura garantiza por construcción (determinismo, guardar y cargar, crecida general dentro de 200 ms) se mantiene.

### Qué confirma o corrige
- **Reparto 3 + 0,5 + 0,5 (R11):** no se confirma la parte de rutas: con R1 aplicado (desfase + campo de la casa), **p99 de rutas 60–67 ms** con 4 hilos (42 con 16, 150 con 1), frente a 3 ms. La parte de índices sí: 0,20–0,22 ms ≤ 0,5. Según R17, **se reabre el reparto**.
- **`flow_field_delay_steps` = 270 (R8):** corregir si se adoptan campos de casa: con 2 hilos y 350 casas hacen falta ≥ 292 pasos sin margen (≈ 440 con el × 1,5 de R8), o 4 hilos de fondo. Sin campos de casa, 270 sigue valiendo (12 campos: latencia ≈ 1,0–1,1 s, 120–130 pasos).
- **Cambio diario ≤ 25 ms (R9):** corregir si se adoptan campos de casa: 31–36 ms medido (todo copia); necesita búferes reutilizados o repartir las copias con tope por paso (D11 ya lo prevé, sin medir), o un tope de 40 ms.
- **Memoria ≤ 256 MB a 8 km (criterio 8):** con campos de casa de 5 B/celda no cumple. Caben ≈ 52 MB.

### Qué cambiaría (para el usuario; nada de esto se ha medido aquí)
1. **El pico está en el primer tramo desde el puesto.** Salidas posibles: (a) que el primer paseo de la franja elija su tramo alrededor de donde está el colono (cambio de diseño en `colonos/ocio`, regla 7 o 10); (b) tratar la entrada al ocio como un paso de frontera con tope propio (≈ 15 pasos de 80–110 ms al día), como el turno; (c) búsquedas reanudables entre pasos (hoy D8 lo prohíbe); (d) campos «desde» por puesto o por caseta (60 puestos), que sí sirven el primer tramo, con su propio coste de memoria.
2. **Si se mantiene un campo por casa:** guardar el coste en 2 B (unidades de 10 ms) y derivar la dirección del coste (126 KB por campo, 44 MB con 350 casas: cabría a 8 km), ventana circular (−21 %), y construir solo los campos de las casas cuyos colonos van a estar en ocio (no los 350 en cada cambio).
3. **La forma del campo (modo 1 o 2) importa:** un campo de una sola fuente solo da rutas exactas desde la casa; servir «todo tramo dentro del campo» (regla 10.5) exige la pareja y rodear por la casa (ruta no óptima, exceso sin medir), el doble de memoria (425 MB a 8 km) y de latencia (3,5 s).

## Propuesta de TR-ocio-009 (la escribe la principal en `requisitos-tecnicos.md`)
> **TR-ocio-009 — Campo local del paseo.** El tramo de un paseo anclado al hogar que sale de dentro del radio del paseo se sirve sin pasar por la cola de rutas, con una estructura derivable (fuera del hash y del guardado) que: (1) es usable en un paso fijo tras construirse o invalidarse, sin esperas de la simulación a 50x en el equipo de referencia; (2) vuelve a pendiente con cualquier cambio de la rejilla de rutas en su ventana; (3) cabe, junto al resto de rutas, en 256 MB a 8 km con 400 casas; (4) su copia y su invalidación caben en el tope del cambio diario y en el presupuesto de rutas del paso normal. Origen: `colonos/ocio` regla 10.5 (R1); medido en SP-6c (no cumple 1, 3 y 4 con un campo por casa de 5 B/celda).

## Propuesta de nota posterior para ADR-0014 (la escribe la principal; aquí no se edita)
> **Nota posterior (SP-6c, 2026-12-07).** `spike-rutas-c.md`, resultado negativo, portátil i7-13700HX (referencia provisional R3, sin repetir en el equipo de referencia). Jornada de SP-6b con el pasillo adoptado (estimado, dilatación 2), R1 aplicado (desfase 15 en turno y ocio) y un campo «desde» de 250 m por casa (350 casas), tratado como un campo de D11. **Cumple:** criterio 3 (mismo hash con 1/4/16 hilos, dos procesos y a 50x), criterio 6 (5 cortes; 0 diferencias en los campos de casa reconstruidos) y la crecida general (42–138 ms ≤ 200). **No cumple:** criterio 4 con R1 (p99 de rutas 60–67 ms con 4 hilos; el pico es el primer tramo del ocio, que sale del puesto y que ningún campo de casa sirve: el modo de un campo sirve 0 de 4.000 tramos y la pareja «hacia» + «desde», 1.230); cambio diario (31–36 ms > 25: copiar 362 ventanas); criterio 6c con 270 pasos y 2 hilos (1–47 esperas al día; latencia máxima 269–306 pasos); criterio 8 (314–330 MB a 8 km con 350–400 casas). La pregunta 9c se responde así: **un campo por casa no sostiene el reparto 3 + 0,5 + 0,5**; se reabre el reparto (R17) y la salida 2 de R1.

## Preguntas nuevas
- `[PREGUNTA: aplicada la recomendada]` Forma del campo y tramos que sirve (modo 1 juzgado; modo 2 también con veredicto, ver «Cambios a la lista antes de medir»).
- `[PREGUNTA: aplicada la recomendada]` 350 casas en 400 m; radio del campo 250 m.
- `[PREGUNTA: aplicada la recomendada]` Criterios de tiempo con 4 hilos de lote.
- `[PREGUNTA: aplicada la recomendada]` Tiempo máximo: esta sesión.
- `[PREGUNTA]` ¿Se mantiene la salida 2 de R1 (campo de la casa) visto que no sirve el primer tramo? ¿Cuál de las salidas de «Qué cambiaría», 1, se estudia?
- `[PREGUNTA]` Si se mantiene: ¿2 o 4 hilos de fondo, o un `flow_field_delay_steps` ≈ 440? ¿Tope del cambio diario de 40 ms o copias repartidas?
- `[PREGUNTA]` Equipo de referencia de ADR-0002 P9: sigue sin definir.
- `[PREGUNTA] falta el TR`: alta de TR-ocio-009 (texto propuesto arriba) por la principal.

## Pendiente (fuera de la lista cerrada)
- Repetir en el equipo de referencia.
- Una jornada en la que algún tramo salga de casa (el colono que vuelve a casa y sale), para que el hash sea sensible al campo del modo 1.
- Exceso de la ruta A → casa → B del modo 2; campos de 2 B/celda; ventana circular; copias con búferes reutilizados; campos por puesto.
- Separar en el modo 1 el coste de los hilos de fondo y de la recolección (p99 53 → 67 ms con las mismas rutas).

## Revisión
Sin agentes revisores (la sesión va sin subagentes). **¿La medición es justa?** Sí: misma jornada, terreno y semilla en todas las variantes, una configuración por proceso, 3 pasadas con variación ≤ 15 % en el p99 sin ritmo (57–65 ms en el modo 2) y mayor al ritmo de 50x (51–70 ms con 400 casas). Sesgos declarados: los colonos no andan y en la jornada nadie sale de casa a pasear, lo que deja el modo 1 sin trabajo; por eso se dio veredicto también al modo 2 y al día sin cambios. **¿La conclusión se sigue de los datos?** Sí: el p99 falla por un factor de 6 a 22 en todas las variantes, incluso en la más favorable; la memoria a 8 km, por un 23–29 %; el cambio diario, por un 23–42 %. Lo único ajustado es el retraso (269–292 pasos frente a 270), y su veredicto lo fija el criterio escrito (0 esperas), no el margen.
