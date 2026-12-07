---
titulo: Spike — Ocio elegido cerca de donde está el colono (SP-6d)
sistema: transversal
estado: borrador
fecha: 2026-12-07
relacionados: [docs/30-investigacion/spike-rutas-c.md, docs/30-investigacion/spike-rutas-b.md, docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md, docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md, docs/40-decisiones/adr-0028-asignacion-con-rutas.md, docs/10-sistemas/colonos/ocio/especificacion.md, production/informes/decisiones-2026-12-07.md]
origen: SP-6d, R25 y R26 de production/informes/decisiones-2026-12-07.md
resultado: pendiente   # concluyente | parcial | negativo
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

## Resultados
Pendiente de medir.

## Preguntas nuevas
- `[PREGUNTA: aplicada la recomendada]` Dispersión de 40 m alrededor del puesto.
- `[PREGUNTA: aplicada la recomendada]` Dos variantes de elección (`nearest` del encargo y `ring` de F3), las dos con veredicto.
- `[PREGUNTA: aplicada la recomendada]` Rechazo: 2 reintentos y después vuelta.
- `[PREGUNTA: aplicada la recomendada]` Criterios propuestos de las comprobaciones 1(b), 2, 3 y 4 (8 ms por paso de ventana, 0,5 y 3,5 ms, 1 % de rechazos).
- `[PREGUNTA: aplicada la recomendada]` Criterios de tiempo con 4 hilos de lote; tiempo máximo: esta sesión.
