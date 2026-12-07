---
titulo: Spike — Ocio elegido cerca de donde está el colono (SP-6d)
sistema: transversal
estado: borrador
fecha: 2026-12-07
relacionados: [docs/30-investigacion/spike-rutas-c.md, docs/30-investigacion/spike-rutas-b.md, docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md, docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md, docs/40-decisiones/adr-0028-asignacion-con-rutas.md, docs/10-sistemas/colonos/ocio/especificacion.md, production/informes/decisiones-2026-12-07.md]
origen: SP-6d, R25 y R26 de production/informes/decisiones-2026-12-07.md
resultado: parcial   # concluyente | parcial | negativo
---

# Spike: ocio elegido cerca de donde está el colono (SP-6d)

Sesión sin usuario delante (`sesion/spike-rutas-d`, Opus 5.5). Donde la skill pide confirmación se aplica la opción recomendada, marcada `[PREGUNTA: aplicada la recomendada …]` y repetida en «Preguntas nuevas».

## Pregunta
Con R25 (el colono elige su ocio entre los sitios a distancia aceptable **de donde está** —a las 18:00, su puesto— y **sin campos de casa**) y el desfase de R1 (15 pasos en turno y ocio), ¿cabe la jornada sintética de 1.000 colonos en el presupuesto de rutas de ADR-0014 (criterio 4: p99 ≤ 3 ms por paso normal, espera ≤ 10 pasos, cola vacía al cierre) y en el reparto provisional 3 + 0,5 + 0,5 (R11)?

## Requisitos y decisiones que alimenta
- TR-ocio-002 (pico del ocio), TR-ctrans-001/002, TR-cam-002; TR-ocio-009 (propuesto por SP-6c para el campo de la casa) **deja de tener objeto** si R25 se confirma.
- Confirma o corrige: ADR-0014 D8 (salidas al pico, criterio 4 con la lectura de R23), D6 (pasillo con tope), D11 (sin campos de casa: 12 campos compartidos, 270 pasos, 2 hilos), D12; ADR-0015 D1 (índice por trozo usado por el ocio); el reparto 3 + 0,5 + 0,5 (R11, reabierto por R26); F3 de `colonos/ocio`.

## Restricciones
- Las de SP-6b y SP-6c: C# puro (.NET 8) sin Godot ni NuGet, enteros en el estado, sin recorrer `Dictionary` para decidir, desempate por id, azar por clave (sin flujo secuencial); reglas de D12.
- **Máquina:** portátil del desarrollador, Intel i7-13700HX (16 núcleos: 8 P + 8 E, 24 hilos lógicos), 32 GB, Windows 11, .NET 8. Es el **equipo de referencia provisional (R3)**, **no el equipo de referencia definitivo de ADR-0002 P9**: toda cifra de tiempo va marcada «sin repetir en el equipo de referencia». Máquina inactiva (sin otras sesiones de cómputo).
- **Prototipo:** copia de `prototypes/spike-rutas-c/` (que viene de SP-6b, base v1.1, `BASE-VERSION.txt`) en `prototypes/spike-rutas-d/`, **sin los campos de casa**. Desechable; no entra en `src/`.

## Modelo (fijado antes de medir)
La jornada de SP-6c (valle `valle-1`, 4 km, 1.000 colonos, 350 casas en 400 m, 60 puestos a 150–700 m, barro en el paso 0, camino terminado en el 500, crecida 600–900 con lectura de la lámina cada 15 pasos, carga sintética de ADR-0015/0028, 12 campos compartidos de 1 km con `flow_field_delay_steps` = 270 y 2 hilos de fondo, pasillo con el modelo estimado por sentido y dilatación 2, tope por número 200), con estos cambios:
- **Sin campos de casa** (R25): se quitan del código; quedan los 12 campos compartidos de D11.
- **Posición en el trabajo:** cada colono trabaja en una celda transitable a 0–40 m de la puerta de su puesto (sorteada una vez con la semilla de la colonia), no en la puerta misma, para que los 17 colonos de un puesto no compartan origen y la caché no lo resuelva todo. `[PREGUNTA: aplicada la recomendada — dispersión de 40 m, una zona de explotación pequeña]`.
- **R1:** desfase `id mod 15` en las entradas de turno (420, 840) y en la entrada al ocio (1080), como SP-6c. Control: sin desfase (`shift_stagger_steps` = `leisure_stagger_steps` = 1).
- **Ocio (lo que se mide), regla 8 + R25.** En su paso de salida (1080 + id mod 15), el colono decide su primer tramo **desde donde está** (su puesto); hasta 4 tramos por franja; el siguiente se decide 8 + u·18 pasos después de recibir la ruta (u por clave). Las decisiones paran en el paso 1200 (comedor), cuya ruta sale de donde quedó el colono.
- **Sitios:** los puntos de paseo de la regla 11, uno por trozo de 32 m (`lado_celda_paseo_m` = 32 = el trozo de ADR-0008/0015): la celda transitable, seca y libre más cercana al centro del trozo (empate por índice), calculados una vez fuera de la jornada (son del paso diario).
- **Elección de candidatos**, dos variantes (`leisure_pick`), las dos con veredicto:
  - **`nearest` (la del encargo):** consulta del **índice por trozo** (ADR-0015 D1, búsqueda por anillos de trozos): los **N** puntos más cercanos a la posición (clave distancia, id) a una distancia entre `r_min` = 30 m y **R**, en la misma zona (`ZoneOf`), sin el punto donde está ni el último destino rechazado.
  - **`ring` (F3 con el ancla en la posición, lectura literal de R25):** N tiradas por clave uniformes en el área del anillo [30 m, R] alrededor de la posición → trozo → su punto; se descartan sin punto, fuera del mapa, otra zona, el punto actual, el último rechazado y los repetidos.
  - **Sorteo** uniforme por clave entre los que quedan (F1/F2 —rasgos, novedad, concurrencia— no se modelan: no cambian el coste de rutas). Sin candidatos: **vuelta** (se cuenta; no pide ruta).
- **Ruta acotada:** el tramo entra en la cola de rutas (D8) como una ruta más, **con tope de distancia 1,5·R**: el pasillo de D6 (A* del grafo de regiones, dilatación 2) se recorta a los sectores a ≤ 1,5·R del origen, y si no da ruta, A* de celdas dentro de ese disco; sin ruta dentro del disco = **rechazo**. La caché distingue las rutas acotadas.
- **Rechazo:** el colono elige otro candidato en el paso siguiente (excluyendo el rechazado), hasta 2 reintentos; después, **vuelta** (espera junto al ancla; se cuenta).
- **Pasos de frontera (R23):** la **ventana entera de desfase** del turno (420–434, 840–854) y del ocio (1080–1094) es de frontera; además, como en SP-6b, el cambio diario, las fronteras de franja y la crecida general. El **p99 «normal»** del criterio 4 se mide **sin** esos pasos. Como dato, también el p99 con la definición de SP-6c (solo los pasos sueltos de turno y franja) para comparar con sus 53 ms.

## Lista cerrada de comprobaciones, métricas y criterios (fijados el 2026-12-07, antes de medir)
Reglas de medida: Release, .NET 8, calentamiento (un día entero sin medir en el mismo proceso), **3 pasadas medidas por configuración**, **cada configuración en su propio proceso**; se informa mediana de las 3 pasadas y su variación [mín–máx]. Máximo 3 pasadas por medida. Comando único: `prototypes/spike-rutas-d/scripts/medir-rutas-d.ps1`. Como en SP-6b y SP-6c, **los criterios de tiempo se juzgan con 4 hilos de lote** (2 de fondo para campos). Se juzga la mediana de las 3 pasadas.

| # | Comprobación | Métrica | Cómo | Criterio PASS (FAIL si no) | Origen |
|---|---|---|---|---|---|
| 1 | Pico del ocio | (a) rutas p99 en pasos normales (R23), espera máxima en la cola, pendientes al final del día; (b) rutas + elección, máximo por paso en la ventana del ocio 1080–1094 | `rutasb-dia --hilos 4 --r leisure_pick=<0,1>,leisure_radius_m=<100,200,400>,leisure_candidates=<1,4,16>`: 18 configuraciones | (a) **p99 ≤ 3 ms**, **espera ≤ 10 pasos** y **0 pendientes** (criterio 4 con R23). (b) **Propuesta:** máximo de rutas + elección en cada paso de la ventana del ocio ≤ **8 ms** (cabe en un paso de 50x, 8,33 ms) | ADR-0014 criterio 4, D8; R1, R23, R25 |
| 2 | Coste de elegir el sitio | p99 por paso de la elección (consulta del índice + sorteo), en todos los pasos; índices + elección p99 en pasos normales; total (rutas + índices + elección) p99 en pasos normales | las 18 de la 1 | **Propuesta:** (a) índices (ADR-0015/0028) + elección p99 ≤ **0,5 ms** (la parte de índices de R11); (b) total p99 ≤ **3,5 ms** (3 + 0,5; el «resto» no se modela) | R11; ADR-0015 D1 |
| 3 | Coste de la ruta acotada | ms por búsqueda de ocio (p50, p99, máx); búsquedas por paso (p99, máx); tramos pedidos, rechazados, reintentos, vueltas por rechazo y sin candidatos | las 18 de la 1 | **Propuesta:** (a) tramos rechazados ≤ **1 %** de los pedidos; (b) vueltas por rechazo ≤ **1** colono de 1.000 | ADR-0014 D6, D10 (tope); ocio regla 9 |
| 4 | Fin de turno y vuelta al trabajo | por ventana (420–434, 840–854, 1080–1094) y en los pasos de comedor (360, 780, 1200): rutas máx e índices máx por paso; con R1 y sin él | con R = 200 m, N = 4, `nearest`: la configuración de la 1 (con R1) y `--r ...,shift_stagger_steps=1,leisure_stagger_steps=1` (control) | Con R1: índices ≤ **5 ms** en cada paso de las ventanas (R23). **Propuesta:** rutas ≤ **8 ms** en cada paso de las ventanas de turno. Control: dato | ADR-0014 D8, R1, R23 |
| 5 | Determinismo | hash del día | las 3 pasadas de cada configuración de la 1; R = 200, N = 4, `nearest` con 1, 4 y 16 hilos de lote y con 4 hilos en un segundo proceso | Mismo hash en todas las pasadas de cada configuración y en las 4 ejecuciones de R = 200, N = 4 | ADR-0014 criterio 3 |
| 6 | Escala | lo de la 1 y la 2 con 500 y 1.500 colonos | el mejor par (R, N) de la 1 con `--r colonos=<500,1500>` (mismas 350 casas y 60 puestos) | Los mismos umbrales de la 1(a) y la 2. 1.500 está por encima de la escala decidida (500 × 2): su veredicto es informativo | ADR-0014 criterio 4; escala del 2026-11-30 |

**Mejor par (R, N)** (regla fijada antes de medir): entre las 18 configuraciones, la que cumple la 1(a) con menor p99 normal; si ninguna cumple, la de menor p99 normal; en empate (diferencia < 0,1 ms), la de R mayor y después N mayor (más libertad para el diseño). El script lo elige leyendo los resultados de la 1.

Lo que no está en la lista va a «Pendiente».

**Cambios a la lista antes de medir** (2026-12-07, tras dos pruebas de humo de una pasada, `tmp/`, no conservadas; **ningún umbral cambia**):
1. **Pasillo solo en la fase 2.** El prototipo de SP-6b/6c calculaba el pasillo de todo el lote en la fase 1 (también para aciertos de caché y duplicados). Se mide con lo que adopta ADR-0014 D8: el pasillo se calcula en la fase 2 y solo para lo que se busca. Las cifras no son, por eso, directamente comparables con las de SP-6c.
2. **Dos configuraciones de dato** (R = 200, N = 4, `nearest`), porque la prueba de humo muestra que el ocio ya no domina el p99 normal (≈ 39 ms) y que lo dominan el comedor de las 13:00 (780–785) y la vuelta al trabajo (840–854) **durante la crecida**, cuando los campos compartidos de los comedores están pendientes: (a) **sin dispersión** en el puesto (`puesto_dispersion_m` = 0, como SP-6c), para separar su efecto en la caché; (b) **día sin cambios** (`--sin-cambios`: sin barro, camino ni crecida), para ver el p99 sin campos pendientes. Sin veredicto propio.
3. **Lectura del barrido de R con `nearest`:** los puntos de paseo están cada 32 m, así que los N más cercanos quedan a 32–80 m sea cual sea R; con `nearest`, R solo actúa como tope. Con `ring`, R fija la longitud del tramo (≈ 0,7·R de mediana). Se mantiene el barrido completo.

## Plan
1. Copia del prototipo de SP-6c (hecho) y retirada de los campos de casa.
2. Ocio dinámico en el enrutador: estado del ocio por colono (posición, siguiente decisión, tramos, reintentos, último rechazado) en el hash y el guardado del prototipo; puntos de paseo e índice por trozo; elección `nearest` y `ring`; ruta acotada con disco de 1,5·R; rechazo y reintento.
3. Ventanas de frontera de R23; métricas nuevas (elección, búsquedas de ocio, rechazos, ventanas). Script único `medir-rutas-d.ps1`. Pruebas de humo (no son medidas) → commit → medir 1–5 → elegir el mejor par → 6.
- Se corta: movimiento real (los colonos no andan; la posición es el destino de la última ruta), F1/F2 del ocio, guardar y cargar (no cambia: el ocio del prototipo es estado simple sin campos), ritmo de 50x (sin campos de casa, la latencia es la de SP-6b), 8 km.
- Tiempo máximo: esta sesión `[PREGUNTA: aplicada la recomendada]`. Si se agota, se cierra con lo medido (resultado parcial).

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-12-07 | 37638b5 | `prototypes/spike-rutas-d/scripts/medir-rutas-d.ps1` (todas las partes) | i7-13700HX portátil, 24 hilos lógicos, .NET 8.0.34, Release, GC de estación; máquina inactiva | `resultados/c1-*`, `c4-*`, `c5-*`, `c6-*`, `d-*`: 26 configuraciones, una por proceso (commit d89e74b). Mejor par según la regla: `nearest`, R = 400, N = 16 |

## Resultados
Todas las cifras de tiempo son de **una sola máquina (i7-13700HX, portátil; referencia provisional R3), sin repetir en el equipo de referencia** de ADR-0002 P9. Mediana de 3 pasadas [mín–máx], 4 hilos de lote y 2 de fondo salvo que se diga. Jornada: 1.000 colonos, ≈ 26.400 peticiones de ruta y ≈ 15.000 de coste al día; 1.372 pasos normales (R23).

### Comprobación 1 — Pico del ocio: (a) **FAIL** en las 18 configuraciones; (b) **PASS** con `nearest` y N ≤ 4, **FAIL** con N = 16 y con `ring`
`c1-{nearest,ring}-r{100,200,400}-n{1,4,16}.txt`.

| Elección | R (m) | N | Rutas p99 normal (ms) | Ventana del ocio, máx rutas + elección (ms) | Tramo (m, mediana) | Espera máx | Pendientes |
|---|---|---|---|---|---|---|---|
| `nearest` | 100 / 200 / 400 | 1 | 37,6 / 39,5 / 38,1 | **5,9 / 5,7 / 5,7** | 32 | 5 | 0 |
| `nearest` | 100 / 200 / 400 | 4 | 38,1 / 38,3 / 39,6 | **7,7 / 7,4 / 7,5** | 32 | 5 | 0 |
| `nearest` | 100 / 200 / 400 | 16 | 38,1 / 37,8 / 37,6 | 9,0 / 9,6 / 9,0 | 60 | 5 | 0 |
| `ring` | 100 / 200 / 400 | 1 | 39,2 / 40,6 / 48,0 | 11,4 / 24,6 / 66,0 | 72 / 143 / 286 | 5 | 0 |
| `ring` | 100 / 200 / 400 | 4 | 39,4 / 39,5 / 53,9 | 11,2 / 30,8 / 63,0 | 72 / 143 / 288 | 5 | 0 |
| `ring` | 100 / 200 / 400 | 16 | 41,5 / 41,2 / 48,9 | 10,5 / 29,2 / 62,9 | 72 / 143 / 286 | 5 | 0 |

Variación entre pasadas del p99 normal: ≤ 4 ms (p. ej. `nearest` R 200 N 4: 37,1–39,8).
- **El ocio ya no es el pico.** Con `nearest`, ningún paso del ocio está entre los 12 peores pasos normales; los tramos van de 32 a 60 m y cada búsqueda cuesta 0,04–0,12 ms de mediana. Con `ring` y R = 400, los pasos 1089–1094 llegan a 56–63 ms y los 1127–1136 a 56–69 ms.
- **(a) falla por lo que no es ocio.** Los peores pasos normales (`nearest`, R 200, N 4) son: el **comedor de las 13:00 durante la crecida** (781–785: 139–197 ms, 160–180 búsquedas de ≈ 1 km cada uno, porque los campos compartidos de los comedores están pendientes de 600 a ≈ 1.170: D11, coste ya aceptado), el **camino terminado** (500: 60 ms, con 27 ms de copias) y el **tráfico normal durante la crecida** (621–892: 38–48 ms, porteadores y replanificaciones sin campos). El p99 cae en esa cola: 37–40 ms.
- **Día sin cambios** (`d-…-sin-cambios`, dato): p99 normal **11,4 [10,9–12,4] ms**; los peores son pasos de porteadores (12–22 ms con 9–27 búsquedas). Ni sin crecida cabe en 3 ms.
- **Sin dispersión en el puesto** (`d-…-sin-dispersion`, dato): p99 36,0 ms; el comedor de las 13:00 baja de 220 a 105 ms (los orígenes repetidos se resuelven como duplicados), pero el p99 casi no cambia.
- **Con `ring` y R = 400** aparece otro pico: la vuelta al comedor de las 20:00 desde donde acabó el paseo (1204–1205: 330–457 ms; origen lejos de las ventanas de los campos).

### Comprobación 2 — Coste de elegir el sitio: (a) **PASS**; (b) **FAIL**
- **Elección** (consulta del índice por trozo o tiradas + sorteo), p99 por paso: **0,016–0,057 ms** con `nearest` (máx 0,04–0,10) y 0,010–0,090 ms con `ring`. Por decisión, ≈ 0,4 µs (`nearest`, N 4, 67–90 decisiones por paso).
- **(a) Índices + elección, p99 normal: 0,20–0,21 ms ≤ 0,5: PASS** en las 18 (la elección casi no añade a los 0,20 ms de ADR-0015/0028).
- **(b) Total, p99 normal: 37,8–54,0 ms > 3,5: FAIL** en las 18, por las rutas (comprobación 1).

### Comprobación 3 — Ruta acotada: (a) **PASS** en las 18; (b) **PASS** salvo `ring` R 400 N 4
| | Búsqueda de ocio p50 / p99 / máx (ms) | Búsquedas por paso p99 / máx (todas) | Rechazados | Vueltas por rechazo | Sin candidatos |
|---|---|---|---|---|---|
| `nearest`, N 1–4 | 0,036–0,038 / 0,18–0,20 / 0,38–2,7 | 81–83 / 81–88 de ocio | **0** | 0 | 0 |
| `nearest`, N 16 | 0,115–0,117 / 0,50–0,51 / 0,85–3,7 | 85 / 91 | **0** | 0 | 0 |
| `ring`, R 100 | 0,21–0,23 / 0,86–0,87 / 1,4–3,5 | 86–87 / 88–92 | 0 % | 0 | 0–82 (N 1) |
| `ring`, R 200 | 0,76–0,79 / 1,98–2,21 / 10–13 | 84–89 / 87–93 | 0,28–0,40 % | 0 | 0–159 (N 1) |
| `ring`, R 400 | 1,96–2,01 / 5,4–6,1 / 36–40 | 88–90 / 88–95 | 0,23–0,57 % | 1, 2, 1 | 0–191 (N 1) |

- Tope de distancia 1,5·R: con `nearest` ningún tramo se rechaza; con `ring`, 0,23–0,57 % (destinos de la misma zona sin ruta dentro del disco; la causa de cada uno no se ha inspeccionado). El rechazo se resuelve eligiendo otro candidato en el paso siguiente: con 2 reintentos solo 1–2 colonos de 1.000 acaban en la vuelta (`ring`, R 400). Con `ring` y N = 1, 82–191 decisiones se quedan **sin candidato** (el único sorteado cae en agua, en otra zona o fuera del mapa) y hacen la vuelta.
- **(b) Vueltas por rechazo ≤ 1:** `ring` R 400 N 4 da **2: FAIL**; el resto, PASS.

### Comprobación 4 — Fin de turno y vuelta al trabajo: índices **PASS**; propuesta de rutas en las ventanas de turno **FAIL**
`c1-nearest-r200-n4.txt` (con R1) y `c4-sin-r1-nearest-r200-n4.txt` (control).

| | Ventana 420–434 (mañana) | Ventana 840–854 (vuelta del comedor, con crecida) | Comedor 780 (sin desfase) | Ocio 1080… |
|---|---|---|---|---|
| **Con R1**, rutas máx por paso | **8,1 ms** (431) | **79–121 ms** en los 15 pasos | 220 ms (781–785: 139–197) | 1,2–7,4 ms (1080–1094) |
| **Sin R1**, rutas | 0,5 ms (420) | **247 ms** (840) y 212–223 (841–844) | 162 (781–785: 145–162) | **4,1 ms** (1080; los 1.000 primeros tramos entran en 5 pasos por el tope de 200, espera ≤ 5) |
| Índices máx en las ventanas | 2,6–2,9 ms con y sin R1 | | | |

- **Índices ≤ 5 ms en las ventanas (R23): PASS** (2,72 [2,71–2,79] ms).
- **Propuesta, rutas ≤ 8 ms por paso de ventana de turno: FAIL**: la mañana roza el tope (8,1 ms) y la vuelta del comedor con crecida pasa de 79 a 121 ms en cada uno de sus 15 pasos.
- **Qué hace R1:** en la vuelta al trabajo baja el máximo a la mitad (247 → 121 ms), pero reparte la carga en 15 pasos de ≈ 100 ms. En el ocio con `nearest`, **el desfase no hace falta**: sin él, el pico del ocio es de 4,1 ms y la cola lo absorbe en 5 pasos.

### Comprobación 5 — Determinismo: **PASS**
Un solo hash por configuración en sus 3 pasadas (las 26). `nearest`, R 200, N 4: **`2A6470654CB6A08E`** con 1, 4 y 16 hilos de lote y en un segundo proceso (`c5-*`). Como se esperaba de `nearest`, el hash no depende de R (R solo es tope): N 4 da el mismo hash con R 100, 200 y 400, y N 1 también (`10FE170EE828A581`).

### Comprobación 6 — Escala: **FAIL** con 500 y con 1.500
Mejor par por la regla de la ficha: **`nearest`, R 400, N 16** (p99 37,6 ms; las 9 configuraciones `nearest` quedan entre 37,6 y 39,6, dentro de la variación entre pasadas, así que la elección la decide el desempate y no los datos; además falla la propuesta 1(b)).

| Colonos | Rutas p99 normal | Ventana del ocio máx | Espera máx | Pendientes | Índices + elección p99 | Índices máx en ventana de turno |
|---|---|---|---|---|---|---|
| 500 | **33,0 [32,2–34,3] ms** | 3,9 ms | 2 | 0 | 0,11 ms | 1,4 ms |
| 1.000 | 37,6 [37,5–39,1] | 9,0 | 5 | 0 | 0,21 | 2,6 |
| 1.500 (informativo) | **56,5 [55,3–58,9]** | 17,9 | 8 | 0 | 0,35 | **5,07** (> 5) |

Con 500 colonos el p99 sigue dominado por el comedor de las 13:00 con crecida (781–782: 172–213 ms) y el tráfico de la crecida.

### Hilos (dato de la comprobación 5)
`nearest`, R 200, N 4: rutas p99 normal **112 ms con 1 hilo**, 38 con 4 y **37 con 16** (máx 560 / 197 / 81 ms). Más hilos casi no bajan el p99: lo fijan pasos con pocas búsquedas largas.

### Resumen por comprobación
| # | Comprobación | Resultado | Cifra (4 hilos; sin repetir en el equipo de referencia) |
|---|---|---|---|
| 1 | Pico del ocio | (a) **FAIL** · (b) **PASS** (`nearest`, N ≤ 4) | p99 normal 37,6–54 ms frente a 3 (no por el ocio); ventana del ocio 5,7–7,7 ms (`nearest`, N ≤ 4), 9,0–9,6 (N 16), 10,5–66 (`ring`) |
| 2 | Elegir el sitio | (a) **PASS** · (b) **FAIL** | elección p99 ≤ 0,06 ms; índices + elección 0,20–0,21 ms ≤ 0,5; total ≥ 37,8 ms |
| 3 | Ruta acotada | **PASS** (salvo `ring` R 400 N 4 en (b)) | búsqueda de ocio 0,04 ms p50 (`nearest`) a 2,0 ms (`ring` R 400); rechazos 0–0,57 %; vueltas por rechazo 0–2 |
| 4 | Turno con y sin R1 | índices **PASS** · rutas **FAIL** | índices ≤ 2,9 ms; ventana 840–854 con crecida 79–121 ms por paso (247 sin R1); mañana 8,1 ms |
| 5 | Determinismo | **PASS** | `2A6470654CB6A08E` con 1/4/16 hilos y dos procesos |
| 6 | Escala | **FAIL** | 500: 33,0 ms; 1.500: 56,5 ms |

## Hipótesis
- **Elegir el ocio cerca de donde está el colono quita el pico del ocio (R25):** **CONFIRMADA** con `nearest` (ventana del ocio ≤ 7,7 ms con N ≤ 4; ningún paso del ocio entre los peores) y con `ring` R 100 (≤ 11,4 ms). Con `ring` y R ≥ 200 el pico vuelve a crecer con la longitud del tramo (25–66 ms).
- **Sin campos de casa y con R1, la jornada cabe en el criterio 4 (reparto 3 + 0,5 + 0,5):** **REFUTADA.** El p99 normal queda en 37–54 ms por pasos que no son de ocio: el comedor de las 13:00 y la vuelta al trabajo con los campos compartidos pendientes por la crecida, el tráfico de la crecida y el camino terminado; sin cambios en el mundo, 11,4 ms.
- **El desfase de R1 es necesario para el ocio:** **REFUTADA** con `nearest` (sin desfase, 4,1 ms y 5 pasos de cola). Para la vuelta al trabajo baja el máximo a la mitad.
- **Elegir con el índice por trozo cabe en la parte de índices:** **CONFIRMADA** (≤ 0,06 ms p99).

## Conclusión
**Resultado: parcial.** La parte que R25 cambia **funciona y cabe**: con la elección entre los puntos de paseo más cercanos (`nearest`) y N ≤ 4, el ocio cuesta ≤ 7,7 ms en el peor paso de su ventana, la elección ≤ 0,06 ms y la ruta acotada 0,04 ms de mediana, sin rechazos; determinista. Lo que **no** cumple es el criterio 4 de ADR-0014 para la jornada entera: con el ocio resuelto, el p99 normal (37–40 ms con 4 hilos) lo fijan **otros picos que R1 no toca** y que SP-6c tapaba con el del ocio.

### Mejor (R, N)
- Por la regla de la ficha: `nearest`, R 400, N 16. Pero los datos **no separan** las configuraciones `nearest` en el p99 normal (37,6–39,6 ms, dentro del ruido), y N 16 **falla** la propuesta 1(b) (9,0 ms). Por los datos del ocio, lo mejor es **`nearest` con N = 4** (7,4–7,7 ms, PASS 1(b)), con **R como tope** (cualquier valor de 100–400 da lo mismo; R solo importa si los puntos de paseo son escasos, p. ej. con edificios de ocio). N = 1 cuesta menos (5,7 ms) pero hace que el colono vaya y vuelva entre dos puntos vecinos: es una cuestión de diseño, no de coste.
- `ring` (F3 con el ancla en la posición) solo cabe con R ≈ 100 (11 ms, por encima de la propuesta de 8): el coste de la ventana crece con la longitud del tramo (≈ 0,7·R).

### Qué confirma o corrige del reparto 3 + 0,5 + 0,5 (R11)
- **Índices 0,5: confirmado**, también con la elección del ocio (0,20–0,21 ms p99; 0,35 con 1.500 colonos).
- **Rutas 3: no se confirma.** Con el ocio resuelto, el p99 normal es 37–40 ms con 4 hilos (37 con 16; 112 con 1) y 11,4 ms en un día sin cambios. El reparto sigue **reabierto** (R26): no por el ocio, sino por (1) el comedor de las 13:00 durante la crecida (5 pasos de 139–197 ms), (2) el tráfico durante la crecida (38–48 ms), (3) el camino terminado (60 ms) y (4) los porteadores (12–22 ms sin cambios). Las cuatro tienen en común **búsquedas largas (≈ 1 km) que ningún campo sirve**: con crecida, porque `flow_field_delay_steps` (270) ≫ la cadencia de la lámina (15) y los campos de los comedores no son usables de 600 a ≈ 1.170.

### Qué cambiaría (para el usuario; nada de esto se ha medido aquí)
1. **Para el ocio:** adoptar R25 con `nearest`, N ≤ 4, R como tope; el desfase del ocio (`leisure_stagger_steps`) se puede dejar en 1 o mantener sin coste. Ya no hace falta estudiar pasos de frontera para el inicio del ocio ni campos por puesto **para el ocio**.
2. **Para el resto del p99 (fuera de R25), salidas que estudiar:** (a) **búsquedas reanudables** (hoy D8 las prohíbe): es la única que acota el coste por paso sea cual sea su origen (comedor, porteadores, crecida); (b) **que los campos compartidos sigan sirviendo durante la crecida** (invalidar solo los que cambian de verdad la ruta, o un retraso menor con más hilos de fondo, o construir sin esperar a la lámina siguiente); (c) **desfasar también las idas al comedor** (R1 solo desfasa turno y ocio); (d) **campos por puesto o caseta** para la vuelta al trabajo y los porteadores; (e) aceptar el comedor de las 13:00 y la ventana de la vuelta al trabajo como **pasos de frontera** con tope propio (hoy 100–200 ms: más de un paso de 50x).
3. **Escala:** con 500 colonos (la escala decidida) el p99 es 33 ms: el problema no es de número de colonos, sino de esos pasos.

## Propuesta de nota posterior para ADR-0014 (la escribe la principal; aquí no se edita)
> **Nota posterior (SP-6d, 2026-12-07).** `spike-rutas-d.md`, resultado parcial, portátil i7-13700HX (referencia provisional R3, sin repetir en el equipo de referencia). Jornada de SP-6c **sin campos de casa** (R25), R1 aplicado, pasillo adoptado (estimado, dilatación 2, calculado solo en la fase 2), ventanas de desfase como frontera (R23), colonos a ≤ 40 m de la puerta de su puesto. El ocio elige entre los N puntos de paseo más cercanos a su posición (índice por trozo, ADR-0015 D1) y pide una ruta acotada a 1,5·R. **Cumple:** el pico del ocio (ventana 1080–1094 ≤ 7,7 ms con N ≤ 4; búsqueda de ocio 0,04 ms p50; 0 rechazos), índices + elección 0,20–0,21 ms ≤ 0,5, criterio 3 (`2A6470654CB6A08E` con 1/4/16 hilos y dos procesos), espera ≤ 5 pasos y cola vacía. **No cumple el criterio 4:** p99 de rutas en pasos normales 37–40 ms con 4 hilos (11,4 ms en un día sin cambios; 33 ms con 500 colonos). Lo fijan el comedor de las 13:00 con los campos compartidos pendientes por la crecida (139–197 ms), el tráfico de la crecida (38–48 ms), el camino terminado (60 ms) y los porteadores; ninguno es del ocio. Con `nearest`, el desfase del ocio no es necesario (sin él, 4,1 ms). La pregunta 9 (pico del ocio) se da por resuelta con R25; **el reparto 3 + 0,5 + 0,5 sigue reabierto** en su parte de rutas por los pasos citados, y la salida del campo local de la casa (D8, R1) se retira.

## Propuesta de redacción de F3 de `colonos/ocio` (la aplica la principal con `/propagate-design-change`; aquí no se edita)
> **Candidatos (R25).** Los candidatos se buscan alrededor de **la posición actual del colono** (su puesto al empezar el ocio laboral o al acabar la jornada; el destino anterior en los tramos siguientes), no alrededor del ancla. Son los `candidatos_por_eleccion` **puntos de paseo más cercanos** a esa posición (clave: distancia, índice del sitio) a una distancia entre `radio_min_m` y `radio_max_m` de su contexto, en la misma zona conectada, sin el punto donde está ni el último destino rechazado; se buscan en el índice por trozo (ADR-0015 D1). El ancla sigue siendo el sitio de la **vuelta** (regla 9). El peso (F2) y el **sorteo** no cambian. **Tope de ruta:** el tramo se pide a transporte con un tope de distancia de `factor_ruta_max_paseo` × `radio_max_m` alrededor del origen; si no hay ruta dentro de ese tope, el colono elige otro candidato en el paso siguiente (hasta `reintentos_paseo_max`, propuesta 2) y después hace la vuelta. Valor propuesto con medida: `candidatos_por_eleccion` ≤ 4. `[PREGUNTA]` ¿N = 4 o N = 1 (más barato, pero el colono va y viene entre dos puntos)? ¿Se mantiene la variante de tiradas en el anillo (F3 actual con el ancla en la posición), que solo cabe con `radio_max_m` ≈ 100 m?
> Se retira el párrafo «Campo local de la casa» (R1).

## Preguntas nuevas
- `[PREGUNTA: aplicada la recomendada]` Dispersión de 40 m alrededor del puesto.
- `[PREGUNTA: aplicada la recomendada]` Dos variantes de elección (`nearest` del encargo y `ring` de F3), las dos con veredicto.
- `[PREGUNTA: aplicada la recomendada]` Rechazo: 2 reintentos y después vuelta.
- `[PREGUNTA: aplicada la recomendada]` Criterios propuestos de las comprobaciones 1(b), 2, 3 y 4 (8 ms por paso de ventana, 0,5 y 3,5 ms, 1 % de rechazos).
- `[PREGUNTA: aplicada la recomendada]` Criterios de tiempo con 4 hilos de lote; tiempo máximo: esta sesión.
- `[PREGUNTA]` ¿Se adopta R25 con `nearest` y N ≤ 4 (R como tope), o la variante de tiradas en el anillo con R ≈ 100? ¿N = 4 o N = 1?
- `[PREGUNTA]` ¿Se mantiene `leisure_stagger_steps` = 15, visto que con `nearest` el pico del ocio cabe sin desfase (4,1 ms)?
- `[PREGUNTA]` El reparto 3 + 0,5 + 0,5 sigue reabierto por pasos que no son de ocio: ¿qué salida se estudia (búsquedas reanudables, campos compartidos usables durante la crecida, desfase de las idas al comedor, campos por puesto, o comedor y vuelta al trabajo como frontera)?
- `[PREGUNTA]` La regla del mejor par eligió N = 16 por desempate dentro del ruido; ¿se toma N = 4 como valor de referencia para las historias?
- `[PREGUNTA]` Equipo de referencia de ADR-0002 P9: sigue sin definir.

## Pendiente (fuera de la lista cerrada)
- Repetir en el equipo de referencia y en la CPU mínima provisional (R20).
- Medir las salidas del punto 2 de «Qué cambiaría», sobre todo campos compartidos usables durante la crecida y búsquedas reanudables.
- Inspeccionar los rechazos de `ring` (qué los causa) y la vuelta al comedor de las 20:00 desde posiciones lejanas (1204–1205: 330–457 ms con `ring` R 400).
- Guardar y cargar con el estado del ocio nuevo (no se midió: el estado es simple y sin campos; el clon ya lo incluye).
- 8 km y el ritmo de 50x (sin campos de casa, la latencia de los campos es la de SP-6b).
- Promoción a la base: el índice de puntos de paseo por trozo y la búsqueda por anillos (`Router2.WalkPoints`, `Choose`) podrían ser pieza del catálogo si otro spike los necesita.

## Revisión
Sin agentes revisores (la sesión va sin subagentes). **¿La medición es justa?** Sí, con sesgos declarados: misma jornada, terreno y semilla en todas las variantes; una configuración por proceso; 3 pasadas con variación del p99 normal ≤ 4 ms (≈ 10 %); criterios fijados y en un commit (cbff2ad) antes de medir, con los cambios previos anotados (pasillo solo en fase 2, dos datos añadidos). Sesgos: los colonos no andan; F1/F2 no se modelan (los destinos no se concentran en sitios atractivos, lo que podría crear duplicados o, al revés, tramos más largos); la dispersión de 40 m encarece la vuelta al trabajo frente a SP-6c (medido: sin ella, el comedor de las 13:00 baja de 220 a 105 ms, pero el p99 casi no cambia). **¿La conclusión se sigue de los datos?** Sí: el ocio desaparece de los peores pasos en todas las variantes `nearest` y su ventana cabe en 8 ms con N ≤ 4; el p99 normal falla por un factor de 12–18 en todas, con pasos identificados que no son de ocio, y sigue fallando sin crecida (11,4 ms) y con 500 colonos (33 ms). La única cifra decidida por una regla y no por los datos es el «mejor par», y la ficha lo dice.
