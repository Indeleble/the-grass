---
titulo: Spike — Campo local de la casa a escala (SP-6c)
sistema: transversal
estado: borrador
fecha: 2026-12-07
relacionados: [docs/30-investigacion/spike-rutas-b.md, docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md, docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md, docs/40-decisiones/adr-0028-asignacion-con-rutas.md, docs/10-sistemas/colonos/ocio/especificacion.md, docs/20-arquitectura/revision-arquitectura-2026-12-07.md, production/informes/decisiones-2026-12-07.md]
origen: SP-6c, R17 de production/informes/decisiones-2026-12-07.md (hallazgo H4 de la revisión de arquitectura del 2026-12-07)
resultado: pendiente   # concluyente | parcial | negativo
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

## Resultados
Pendiente de medir.

## Preguntas nuevas
- `[PREGUNTA: aplicada la recomendada]` Forma del campo y tramos que sirve (modo 1 juzgado; modo 2 como dato).
- `[PREGUNTA: aplicada la recomendada]` 350 casas en 400 m; radio del campo 250 m.
- `[PREGUNTA: aplicada la recomendada]` Criterios de tiempo con 4 hilos de lote.
- `[PREGUNTA: aplicada la recomendada]` Tiempo máximo: esta sesión.
