---
titulo: Spike — Rutas a escala, segunda iteración (SP-6b)
sistema: transversal
estado: borrador
fecha: 2026-12-06
relacionados: [docs/30-investigacion/spike-rutas.md, docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md, docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md, docs/40-decisiones/adr-0028-asignacion-con-rutas.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/20-arquitectura/rendimiento.md]
origen: SP-6b, lista cerrada de ADR-0014 «Spike» (decidida por el usuario, 2026-12-06)
resultado: parcial   # concluyente | parcial | negativo
---

# Spike: rutas a escala, segunda iteración (SP-6b)

Sesión sin usuario delante (`sesion/spike-rutas-b`, Opus 5.5). Donde la skill pide confirmación se aplica la opción recomendada, marcada `[PREGUNTA: aplicada la recomendada …]` y repetida en «Preguntas nuevas».

## Pregunta
¿Cumplen las decisiones D3, D6, D7, D8, D11 y D12 de ADR-0014, con la carga de ADR-0015 y ADR-0028 en la misma jornada, los criterios 3 a 6 de ADR-0014 y el reparto provisional 2 + 1 + 1 de los 4 ms de ADR-0002 P9, con la jornada sintética de SP-6 (1.000 colonos, mapa de 4 km; 8 km en lo que escala con el mapa)?

## Requisitos y decisiones que alimenta
- TR de SP-6 (TR-cam-001, 002, 003, 007; TR-ctrans-001, 002, 003; TR-ocio-002) más TR-nec-003, TR-ltrans-002 y TR-trab-005 (ADR-0028).
- Confirma o corrige ADR-0014 D6 (tolerancia del pasillo), D7 (vaciado), D8 (tope por trabajo), D11 (campos con retraso fijo); da las cifras del reparto definitivo de P9 y del tope de los pasos de frontera; mide la carga de ADR-0015 D5/D9 y ADR-0028 D2–D5.

## Restricciones
- Igual que SP-6 (C# puro sin Godot, enteros en el estado, sin recorrer `Dictionary` para decidir, desempate por id) y las reglas de D12.
- **Máquina:** portátil del desarrollador, Intel i7-13700HX (16 núcleos: 8 P + 8 E, 24 hilos lógicos), 32 GB, RTX 4070 Laptop, Windows 11, .NET 8 (`net8.0`, SDK 8.0.428). **No es el equipo de referencia de ADR-0002 P9** (sin definir en `rendimiento.md`): toda cifra de tiempo va marcada «sin repetir en el equipo de referencia». Medida con la máquina inactiva (sin otras sesiones; nada en paralelo).
- **Prototipo:** copia de `prototypes/spike-rutas/` (base v1.1, ver `BASE-VERSION.txt`) en `prototypes/spike-rutas-b/`. Desechable; no entra en `src/`. Sin NuGet.

## Modelo de la jornada (fijado antes de medir)
La jornada de SP-6 (27.113 peticiones; picos de 1.000 a las 06:00, 07:00, 13:00, 14:00, 18:00 ocio, 20:00, 21:00) con estos cambios, todos sintéticos y en `rutas.params.json`:
- **La tormenta de SP-6 se sustituye por una crecida** (pasos 600–900): un nivel que sube y baja; la banda de agua de cada sitio se lee cada `road_sheet_cadence_steps` = 15 pasos (valor provisional de caminos). Bandas: seco, vadeable (factor de vado) e intransitable (> 0,5 m). Las orillas (hasta 60 m del agua) se mojan con el nivel: seco → vadeable es **cambio de solo coste**; vadeable → intransitable, de transitabilidad. Sin histéresis.
- **Barro:** el paso 0 es el `DailyChangeStep` del cierre del día anterior: las celdas de limo y arcilla toman el factor de barro (`factor_barro`). Invalidación total en el paso 0.
- **Camino que se termina a mitad del día** (paso 500): un tramo nuevo de 400 m (bit de camino y `slowness`, solo coste).
- **Reglas de ADR-0014:** rejilla de rutas con sus tres listas (D3); `RouteGridStep`; conectividad por sectores (D5) en el paso del cambio; caché por par vaciada con cualquier cambio (D7); cola con orden (paso de entrada, ordinal, id, etiqueta) y tope por número y por trabajo nominal (D8); lote en tres fases con bloques de tamaño fijo (D8); replanificación por filtro de sectores (D9); campos «hacia» y «desde» de 2 comedores y 4 almacenes (radio 1 km) construidos en hilos de fondo **desde una copia de la ventana**, usables en `p + flow_field_delay_steps` y vueltos a pendiente por cualquier celda cambiada en su ventana (D11); región A* con desempate canónico (D12).
- **Carga de ADR-0015 y ADR-0028 (sintética):** 3.000 puestos en 60 clases y 3 niveles; cobertura con montículo (D5) en los cambios de turno con los 1.000 colonos libres (peor caso); recuento de 20 zonas de explotación con 10⁵ plantas por trozo en cada frontera de franja; Anegado de los 316 edificios por paso; índices por clave (300 almacenamientos × 10 recursos) refrescados por marca; **necesidades** elige comedor con el campo o, si está pendiente, con cota inferior y peticiones de coste (D5); **logística** asigna porteador a cada montón suelto con cota inferior y rondas de 4 peticiones, máximo 3 rondas (D2, D3). Las peticiones de coste entran por comando en el paso siguiente (D4).
- **Simplificaciones heredadas de SP-6:** los colonos no andan; su posición es la del horario. El porteador elegido por logística queda ocupado, pero el horario de acarreo no cambia.
- `[PREGUNTA: aplicada la recomendada — pasos de frontera de la jornada sintética]`: **turno** = 06:00 y 13:00 de vuelta al trabajo (pasos 420 y 840, cobertura con todos libres); **franja** = los siete cambios de bloque del horario (360, 420, 780, 840, 1080, 1200, 1260); **crecida general** = paso cuya lectura de la lámina toca ≥ 64 sectores; **cambio diario** = paso 0. Fuera de esos pasos, el paso es normal.

## Lista cerrada de comprobaciones, métricas y criterios (fijados el 2026-12-06, antes de medir)
Reglas de medida: Release, .NET 8, calentamiento (un día entero sin medir en el mismo proceso), 3 pasadas medidas por configuración, **cada configuración en su propio proceso**; se informa la mediana y el p99 (y el máximo) de cada estadístico y la variación entre pasadas (mín–máx de la cifra de cada pasada). Las configuraciones clave se repiten en un segundo proceso para dar la variación entre ejecuciones. Máximo 3 pasadas por medida. Comando único: `prototypes/spike-rutas-b/scripts/medir-rutas-b.ps1`.

`[PREGUNTA: aplicada la recomendada — número de hilos con el que se juzga]`: el equipo de referencia no está definido; **los criterios de tiempo se juzgan con 4 hilos de trabajo** en la fase 2 del lote (supuesto: 6–8 núcleos con el hilo principal, el agua y la simulación). Se informan también 1, 8 y 16.

| # | Comprobación | Métrica | Cómo | Criterio PASS (FAIL si no) | Origen |
|---|---|---|---|---|---|
| 1 | Determinismo | hash del día (rutas, respuestas de coste, estado final de la cola) | `rutasb-dia` con 1, 4, 8, 16 y 24 hilos; dos procesos | Mismo hash con todos los hilos y en los dos procesos | ADR-0014 criterio 3 |
| 2 | Invalidación por cualquier cambio | (a) hash a las 24:00 con guardar y cargar en 5 cortes; (b) campos reconstruidos al cargar = vivos; (c) aciertos de caché, campos a pendiente por cierre y por lámina, peticiones por búsqueda, copia de la ventana | `rutasb-guardar` (cortes: mitad de pico; paso siguiente a un cambio de solo coste con campo usable sobre la celda; paso del cambio diario con barro; con un campo pendiente; con peticiones de coste en la cola y respuestas sin leer) y `rutasb-dia` | (a) y (b): mismo hash y 0 diferencias en los 5 cortes. (c): dato. **Propuesta:** la copia de una ventana ≤ 1 ms dentro del paso | ADR-0014 criterio 6; D7, D11 |
| 3 | Tope por trabajo nominal | p99 de rutas por paso (pasos normales), espera máxima, coste de la fase secuencial (pasillo también para aciertos) | `rutasb-dia` con `route_work_max_per_step` ∈ {8, 16, 32, 64, 128} y sin tope (tope por número 200); trabajo = sectores del pasillo; variante de trabajo O(1) (cota inferior / constante) | p99 de rutas ≤ 2 ms **y** espera máxima ≤ 10 pasos en la misma configuración (4 hilos). **Propuesta:** fase secuencial ≤ 0,5 ms p99; si no, trabajo O(1) | ADR-0014 criterio 4, D8 |
| 4 | Pasillo mejorado | exceso de coste frente a A* sin pasillo (mediana, máx) y ms | `rutasb-micro`: 100 pares por clase (100, 300, 1.000, 2.000 m a 4 km; 5.000 m a 8 km); pasillo de SP-6, pasillo con costes de región por sentido exactos y estimados; dilatación 1 (y 2 si no cumple) | Mediana ≤ 5 % y máximo ≤ 15 % en todas las clases | ADR-0014 criterio 5, D6 |
| 5 | Campos con retraso fijo | esperas (número y ms) por valor de `flow_field_delay_steps` | `rutasb-dia --ritmo 50` (pasos al ritmo de 50x: 8,3 ms reales), 2 hilos de fondo, retrasos {5, 10, 20, 30, 45} | Existe un retraso con 0 esperas en las 3 pasadas; se propone el menor × 1,5. Dato: si es > 15, cuántos pasos de la crecida quedan los campos del río sin ser usables | ADR-0014 D11, D8 |
| 6 | Carga conjunta de ADR-0015 y ADR-0028 | ms de índices y asignación por paso; ms de cobertura y recuento en fronteras; peticiones de coste del día, su espera, rondas por demanda y espera máxima de una demanda | dentro de `rutasb-dia` | Índices y asignación p99 ≤ 1 ms en pasos normales; frontera de este ADR ≤ 3 ms (tope provisional de ADR-0015 P9). **Propuesta:** espera máxima de una demanda «en asignación» ≤ 10 pasos | ADR-0015 D9, P9; ADR-0028 D3, criterio 6 |
| 7 | Reparto de los 4 ms | p99 por separado y sumado de rutas e índices en pasos normales y coste por clase de paso de frontera; pasos de frontera por día | dentro de `rutasb-dia` | Rutas ≤ 2 ms, índices ≤ 1 ms y suma ≤ 3 ms p99 en pasos normales (el 1 ms del resto y de los mods: NO MEDIBLE aquí). Frontera: dato → se propone tope y número por día | ADR-0002 P9; U3 |

8 km: comprobación 4 (clase de 5.000 m) y la jornada con la mejor configuración de 4 km (comprobaciones 3, 6 y 7: la conectividad de la crecida y la memoria escalan con el mapa).

**Regla fijada antes de medir para encadenar comprobaciones:** la jornada usa el pasillo que cumpla el criterio 5 con menos ms (si ninguno, el de menor máximo de exceso); los retrasos de campo de las comprobaciones 1–3, 6 y 7 son 30 pasos hasta que la 5 dé su cifra, y se anota cuál se usó.

Lo que no está en la lista va a «Pendiente».

**Cambios a la lista antes de medir** (2026-12-06, tras las pruebas de humo del prototipo, sin tocar ningún criterio):
1. Comprobación 5: se añaden los retrasos {60, 90, 120, 180} y la variante con 4 hilos de fondo para campos (30, 60, 90). Motivo: un campo de 1 km tarda ≈ 150 ms y tras el cierre del día se rehacen los 12; con 2 hilos de fondo eso son ≈ 1 s reales, ≈ 120 pasos a 50x, fuera de la lista inicial.
2. Comprobación 2: se añade un **control negativo** (la caché se vacía solo por transitabilidad, la regla de SP-6) y una **validación directa** (cada acierto de caché se compara con una búsqueda nueva). Sirven para saber si la prueba de guardar y cargar es sensible.
3. Comprobación 3: la variante de trabajo O(1) usa como unidad la cota inferior de un sector recto (16 celdas × coste ortogonal mínimo = 17.904 ms); topes {4, 8, 16, 32} en esa unidad.
4. Comprobación 7: además del pasillo elegido, la jornada con los otros dos modelos de coste de región, como dato.

## Plan
1. Copia del prototipo; pasillo con costes de región por sentido y desempate canónico (región A* por (f, celda semilla)). `rutasb-micro` (comprobación 4).
2. Rejilla de rutas con barro, camino terminado y crecida; listas de D3; invalidación de caché y de campos; copia de ventana; campos en hilos de fondo; cola con tope por trabajo; peticiones de coste; carga de ADR-0015/0028; guardar y cargar.
3. Medir 4 → 1 y 2 → 3 → 5 → 6 y 7 → 8 km.
- Se corta: movimiento real, tableros (D4), terreno que cambia de cota, mods.
- Tiempo máximo: esta sesión `[PREGUNTA: aplicada la recomendada]`. Si se agota, se cierra con lo medido (resultado parcial).

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-12-06 | cf21579 | `prototypes/spike-rutas-b/scripts/medir-rutas-b.ps1 -Parte micro` | i7-13700HX portátil, 24 hilos lógicos, .NET 8.0.34, Release, GC de estación | `resultados/c4-*.txt`: comprobación 4 FAIL; fija el pasillo de la jornada (exacto, dilatación 2) |
| 2026-12-06 | 61a866a | `medir-rutas-b.ps1 -Parte dia -Modo exact -Dilate 2` | la misma | `resultados/c1-*`, `c2-*`, `c3-*`, `c5-*`, `c7-*`: 45 configuraciones, una por proceso |

## Resultados
Todas las cifras de tiempo son de **una sola máquina (i7-13700HX, portátil), sin repetir en el equipo de referencia**. Terreno y colonia, los de SP-6 (valle `valle-1`, cauce (b) medio): 4 km, 123.742 celdas con agua, 259.891 celdas inundables (agua y orillas de 60 m), 9.931 de camino, 1.125 de pasarela, 506 del camino nuevo, 316 edificios.

### Comprobación 4 — Pasillo mejorado (criterio 5): **FAIL**
`medir-rutas-b.ps1 -Parte micro` → `c4-pasillo-4km.txt`, `c4-pasillo-4km-dilate2.txt`, `c4-pasillo-8km-5000m.txt`. 100 pares por clase; exceso de coste frente a A* sin pasillo (mediana / máximo, %); ms por ruta (mediana). Tres modelos de coste de arista del grafo de regiones, todos con desempate canónico: **SP-6** (centroides y lentitud media, sin sentido), **exacto** (A* entre las celdas representativas de las dos regiones, dentro de sus dos sectores, por sentido) y **estimado** (O(1): distancia entre representativas × cuartil bajo de la lentitud × Tobler de la pendiente entre representativas, por sentido).

| Clase | SP-6, dil. 1 | Exacto, dil. 1 | Estimado, dil. 1 | SP-6, dil. 2 | Exacto, dil. 2 | Estimado, dil. 2 |
|---|---|---|---|---|---|---|
| 100 m | 0 / 3,9 · 0,44 ms | 0 / 3,9 · 0,44 | 0 / **62,6** · 0,45 | 0 / 0,2 · 0,38 | 0 / 0,2 · 0,36 | 0 / 1,5 · 0,36 |
| 300 m | 0 / **36,4** · 1,55 | 0 / **23,2** · 1,51 | 0 / **29,1** · 1,52 | 0 / **23,2** · 2,77 | 0 / **20,2** · 2,74 | 0 / **23,2** · 2,77 |
| 1.000 m | 0,42 / **26,9** · 4,8 | 0,01 / **22,0** · 5,0 | 0,60 / **31,0** · 5,0 | 0,03 / **25,6** · 8,9 | 0 / 14,2 · 9,5 | 0 / **19,1** · 9,3 |
| 2.000 m | 2,20 / 13,1 · 10,4 | 1,35 / 11,0 · 10,9 | 4,87 / **17,9** · 11,0 | 0,73 / 13,0 · 19,8 | 0,38 / 8,8 · 20,1 | 2,90 / 13,7 · 19,6 |
| 5.000 m (8 km) | 1,38 / 5,4 · 28,2 | 0,34 / 4,3 · 29,1 | 2,01 / 6,4 · 29,8 | — | — | — |

- **Ninguna variante cumple máximo ≤ 15 % en todas las clases.** La mediana cumple siempre (≤ 5 %). El mejor máximo lo da el coste exacto con dilatación 2 (20,2 % a 300 m), que duplica el tiempo de búsqueda. El peor par a 300 m es el mismo con exacto en dilatación 1 y 2 (23,2 → 20,2 %): la ruta óptima sale del pasillo por más de dos sectores.
- **Coste del modelo exacto** (A* por arista): construir las aristas 1,5 s con 4 hilos a 4 km (5,1 s con 1) y 5,6 s a 8 km (18,9 s con 1); una edición pequeña, +0,9 ms; y **todo cambio de solo coste del mapa entero (el barro diario) obliga a recalcularlas todas**. El estimado cuesta lo mismo que SP-6 (≈ 1–8 ms de aristas) pero no mejora el máximo.
- Coste del pasillo en sí (A* de regiones), mediana: 0,02 ms a 300 m, 0,2 ms a 1 km, 0,85 ms a 2 km, 5 ms a 5 km. Trabajo nominal (sectores del pasillo dilatado 1), mediana: 20 a 100 m, 42 a 300 m, 119 a 1 km, 230 a 2 km.
- **Regla fijada antes de medir:** la jornada usa el pasillo de menor máximo de exceso: **exacto con dilatación 2**. Como dato se mide también con dilatación 1 y con los otros dos modelos.

Qué cambiaría (decisión del usuario): (a) aceptar un máximo del ~20–25 % en algún par de 300 m–1 km (mediana ≤ 1,4 %), (b) caer en la alternativa 2 de D6 (HPA* con costes entre entradas) o en un pasillo más ancho, más caro en cada búsqueda, o (c) pedir la ruta óptima solo cuando el exceso importa (campo de flujo, que ya es óptimo).

### La jornada (base de las comprobaciones 1, 2, 3, 5, 6 y 7)
`medir-rutas-b.ps1 -Parte dia -Modo exact -Dilate 2` (3 pasadas por proceso tras un día de calentamiento; mediana [mín–máx de las pasadas]). Carga del día: 26.946 peticiones de ruta y **15.350 peticiones de coste** (13.784 de logística, 1.566 de necesidades); 1.687 demandas de montón suelto. Sin tope por trabajo: 16.692 búsquedas, 6.985 aciertos de caché (**29 %** de lo que no sirve un campo; SP-6 daba 63 % con el vaciado antiguo), 2.306 duplicados, 15.648 servidas por campo, 533 inalcanzables, 39 replanificaciones (D9). La caché se vacía 22 veces al día. **13.728 peticiones van por búsqueda porque el campo que las serviría está pendiente**: con la crecida, los 12 campos (todos tocan el río) están pendientes 375 de 1.440 pasos (286 de los 301 de la crecida). Pasos de frontera por día: 1 de cambio diario, 2 de turno, 7 de franja y **20 de crecida general** (cada lectura de la lámina toca de 64 a 899 sectores); en total 28 (dos coinciden).

### Comprobación 1 — Determinismo (criterio 3): **PASS**
`c1-hash-h{1,4,8,16,24}.txt`, `c1-hash-h4-bis.txt`, `c1-hash-tope64-h{1,4}.txt` y los `c3-*`. Hash del día (rutas, respuestas de coste, asignaciones de logística y cola final) **`E7D22F81A04BA2B2` con 1, 4, 8, 16 y 24 hilos, en dos procesos y en las 3 pasadas de cada `c3-tope-0`**; con tope de 64, `0DDB772D5C4AAB4B` con 1, 4, 8 y 16 hilos. Además, **al ritmo de 50x con esperas reales a los campos da el mismo hash que sin ritmo** (`c5-retraso-30-h4`): la disponibilidad en paso fijo (D11) hace que cuándo acaba un hilo no cambie nada. El desempate canónico del grafo de regiones (por celda semilla) era necesario: el identificador de región depende del historial de ediciones.

### Comprobación 2 — Invalidación por cualquier cambio (criterio 6): **PASS** en (a) y (b); (c) datos y la propuesta de copia, **FAIL**
`c2-guardar-4km.txt`, `c2-guardar-4km-control.txt`, `c2-validar-cache-4km.txt`, `c2-sin-cambios-4km.txt`.
- (a) **Guardar y cargar en los 5 cortes da el hash de referencia**: paso 0 (cambio diario con barro, 12 campos pendientes); 1081 (mitad del pico de ocio, 620 en cola, 20 de coste); 500 (camino terminado: los 12 campos, usables en 499, vuelven a pendiente); 616 (campos pendientes en la crecida); 425 (12 comandos de coste para el paso siguiente y 4 respuestas sin leer). La rejilla reconstruida es igual byte a byte.
- (b) **Los campos usables reconstruidos al cargar son idénticos** a los vivos (0 diferencias en los 5 cortes).
- **Validación directa:** 6.985 aciertos de caché comparados con una búsqueda nueva: **0 diferencias**.
- **Control negativo (vaciar solo por transitabilidad): tampoco cambia el hash.** En esta jornada el único cambio de solo coste sin transitabilidad es el camino del paso 500 y no cambia ninguna ruta repetida antes de la crecida (que siempre trae cambios de transitabilidad). La prueba **no es sensible** a la regla de D7 en esta jornada; la regla se sostiene por el argumento (un acierto tras un cambio de coste en su recorrido devuelve un coste viejo), no por esta medida.
- (c) Aciertos de caché: 29 % con cambios frente a **6 % sin cambios** (`c2-sin-cambios`, porque sin crecida los campos sirven 28.133 peticiones y a la caché solo llega lo raro): la caché pesa poco; los campos, mucho. Campos a pendiente al día: 12 por el cierre, 240 por la lámina (20 lecturas × 12), 12 por el camino. **Copia de la ventana: ≈ 1,4–2,3 ms por campo de 1 km (8 MB: lentitud, muros, camino y cota) y hasta 11–34 ms en algún caso por recolección de memoria**; las 12 del cambio diario, 17 ms; las del camino terminado, 23–28 ms en un paso normal. **Propuesta ≤ 1 ms: FAIL.** 2,1 GB copiados al día con crecida. La cota no está en los 7 B/celda de D3: la copia necesita 8 B/celda.

### Comprobación 3 — Tope por trabajo nominal (criterio 4): **FAIL**
`c3-tope-{0,8,16,32,64,128}-h4.txt`, `c3-o1-tope-{4,8,16,32}-h4.txt`, `c3-tope-{0,64}-h{1,8,16}.txt`, `c3-tope-{0,64}-h4-dilate1.txt`. Rutas por paso en pasos normales (1.414), 4 hilos:

| Tope (sectores) | p99 rutas | máx | espera máx de ruta | cola al final del día | demandas asignadas | fase secuencial p99 |
|---|---|---|---|---|---|---|
| ninguno (solo 200 por número) | 55,2 [54,5–56,6] ms | 274 | 7 | 0 | 1.687 / 1.687 | **5,7 ms** |
| 128 | 6,6 [6,4–6,7] | 37 | 7 | 8.505 | 201 | 0,07 |
| 64 | 4,7 [4,1–4,9] | 37 | 15 | 8.876 | 108 | 0,05 |
| 32 | 3,1 [2,7–3,5] | 37 | 31 | 9.107 | 51 | 0,04 |
| 16 | 2,8 [2,8–2,9] | 30 | 59 | 9.133 | 45 | 0,03 |
| 8 | 4,7 [3,9–5,4] | 41 | 133 | 9.123 | 47 | 0,07 |
| O(1), tope 32 (unidades de cota) | 10,1 | 40 | 31 | 5.345 | 598 | 0,005 |
| O(1), tope 8 | 6,0 | 45 | 133 | 8.955 | 89 | 0,003 |

- **Ninguna configuración cumple a la vez p99 ≤ 2 ms y espera ≤ 10 pasos.** Sin tope, la cola se vacía (espera ≤ 7) pero el p99 es 55 ms (35 ms con dilatación 1; 52 ms con 24 hilos; 154 ms con 1 hilo). **Con cualquier tope por trabajo la cola diverge**: la llegada de trabajo nominal supera el tope y el día acaba con 5.000–9.000 peticiones pendientes; la «espera máxima» de 15–133 pasos es solo la de las atendidas.
- **Por qué:** (1) una sola búsqueda larga cuesta más que el presupuesto (1 km: 5 ms con dilatación 1, 9,5 ms con 2; con tope 64 los peores pasos llevan 2 peticiones y 5,5 ms); como las búsquedas no se interrumpen (D8), el tope por trabajo no baja el p99 de 2 ms; (2) cargar el trabajo entero a aciertos y duplicados (D8, D12) hace que el trabajo nominal del día sea ≈ 10 veces el de las búsquedas reales; (3) las peticiones de coste de logística (≈ 14.000 al día, 4 por ronda) compiten en la misma cola y, con tope, la atascan: las demandas esperan hasta 900–990 pasos.
- **Fase secuencial:** calcular el pasillo para todas las peticiones del lote (también aciertos) cuesta 5,7 ms p99 sin tope: **propuesta ≤ 0,5 ms, FAIL**. El trabajo O(1) (cota inferior / constante) la baja a 0,005 ms, pero no arregla lo demás.
- Hilos: con tope 64, el p99 es 4,8 (1 hilo), 4,7 (4), 4,4 (8), 4,2 (16): los lotes son de 1–2 peticiones y no hay nada que repartir. Sin tope: 154 (1), 55 (4), 54 (8), 57 (16) ms: el pico del ocio no escala más allá de 4 hilos.
- **Lo que domina** (sin tope, 4 hilos): los pasos 1081–1084 del ocio (lotes de 200, 235–274 ms), 844–845 (vuelta al trabajo, 84–91 ms), el paso 500 (copias y búsquedas, 113 ms) y los pasos de la crecida con replanificaciones.

### Comprobación 5 — Campos con retraso fijo: **PASS** con retraso 180 (2 hilos de fondo); el criterio auxiliar ≤ 15 no se cumple
`c5-retraso-*-h4.txt` (al ritmo de 50x, 8,33 ms por paso), 3 pasadas:

| Retraso (pasos) | 5 | 10 | 20 | 30 | 45 | 60 | 90 | 120 | **180** | 30 (4 hilos) | 60 (4 hilos) | 90 (4 hilos) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Esperas al día | 206–217 | 182–190 | 21–22 | 13–17 | 9–10 | 8 | 5–6 | 2–4 | **0, 0, 0** | 4–7 | 2–3 | 0–2 |
| Tiempo perdido al día (ms reales) | 19.000 | 17.000 | 2.000–2.400 | 1.300–1.700 | 760–1.030 | 730–920 | 490–650 | 190–410 | **0** | 420–540 | 150–190 | 0–33 |

- El menor retraso sin esperas en las 3 pasadas es **180 pasos (3 h de mundo)** con 2 hilos de fondo; con 4 hilos, 90 casi (una pasada sin esperas). **Propuesta (menor × 1,5): `flow_field_delay_steps` = 270 con 2 hilos de fondo, o 135–180 con 4.** Lo que fija el valor es rehacer los 12 campos a la vez tras el cierre del día y tras la crecida (≈ 150–250 ms cada uno), no un campo suelto.
- **Coste:** con 180, los campos están pendientes 760 de 1.440 pasos (375 con 30) y las búsquedas suben de 16.692 a 18.562; el p99 apenas cambia (53–56 ms) porque ya domina el ocio.
- Como 180 ≫ 15 (`road_sheet_cadence_steps`), **ningún campo junto al río es usable durante la crecida** (ya pasa con 30: 286 de 301 pasos).

### Comprobación 6 — Carga conjunta de ADR-0015 y ADR-0028: **PASS** en pasos normales; **FAIL** en la frontera y en la propuesta de espera
- Índices y asignación (Anegado, índices por clave, necesidades y logística) en pasos normales: **p99 0,22–0,28 ms** en todas las configuraciones (≤ 1 ms: cumple).
- **Cobertura con los 1.000 colonos libres en el cambio de turno: 3,2 ms (420) y 3,3–4,8 ms (840)**, frente al tope provisional de 3 ms: **FAIL por poco** (60 clases, 3.000 puestos, montículo de C# `PriorityQueue`). Recuento de zonas en la franja: < 0,4 ms.
- **Peticiones de coste:** 15.350 al día (el 57 % del número de peticiones de ruta). Necesidades solo pide cuando el campo del comedor está pendiente (1.566). Sin tope, esperan ≤ 7 pasos en la cola; las rondas llegan a 3. **Espera máxima de una demanda «en asignación»: 100 pasos** sin tope (incluye la espera a que quede un porteador libre, que la medida no separa) y 900–990 con tope por trabajo. **Propuesta ≤ 10 pasos: FAIL.** Elegir comedor: espera máxima 8 pasos.

### Comprobación 7 — Reparto de los 4 ms: **FAIL**
| En pasos normales (4 hilos) | p99 | Criterio |
|---|---|---|
| Rutas, sin tope por trabajo | 55 ms (35 con dilatación 1; 52 con modelo SP-6; 54 a 8 km) | ≤ 2 ms |
| Rutas, mejor tope (16) | 2,8 ms, con la cola divergiendo | ≤ 2 ms |
| Índices y asignación | 0,25 ms | ≤ 1 ms |
| Suma | 55 ms (3,0 con tope 16) | ≤ 3 ms |
| Resto y mods | NO MEDIBLE aquí | 1 ms |

Pasos de frontera (mediana de las 3 pasadas; rutas incluye conectividad, aristas, copias y el lote):

| Clase | Número al día | Rutas, modelo exacto | Rutas, modelo SP-6 o estimado | Índices | Lo que domina |
|---|---|---|---|---|---|
| Cambio diario (paso 0) | 1 | 17 ms | 14–20 ms | 0,02 | copiar 12 ventanas |
| Cierre del día con barro (fase 3, fuera del paso) | 1 | **1,5 s a 4 km, 5,6 s a 8 km** (aristas exactas de todo el mapa, 4 hilos) + 15–65 ms de barro | 2–4 ms + 14–65 ms | — | aristas exactas |
| Turno (420, 840) | 2 | 0,7 / 423 ms (840 coincide con la crecida) | 0,6 / 157–180 | 3,2–4,8 | cobertura; crecida |
| Franja | 7 | 0,3–542 ms | 0,3–270 | ≤ 4,8 | coinciden con la crecida y el ocio |
| Crecida general (≥ 64 sectores) | 20 | **290–634 ms** (aristas 300–590) · 8 km: 530–1.316 | **29–180 ms** (conectividad 6–15) | ≤ 3,4 | aristas exactas; copias (≤ 47 ms); replanificaciones y lote |

- **Propuesta de tope de frontera (sin modelo exacto):** crecida general ≤ 200 ms a 4 km y ≤ 20 por día de crecida (una por lectura); turno y franja ≤ 5 ms de índices más el lote de rutas con sus topes; cambio diario ≤ 25 ms. Con el modelo exacto la crecida cuesta 0,3–1,3 s por lectura: no cabe en ningún tope razonable.
- Memoria (4 km): rejilla de rutas 28 MB, sectores 7,5 MB, campos 12 × 5 MB, copias en vuelo hasta 12 × 8 MB, caché ≤ 6.624 entradas. 8 km: 112 + 30 MB. Pico del proceso 1,2–1,7 GB (4 km) y 2,4 GB (8 km), casi todo del generador.

### Resumen por comprobación
| # | Comprobación | Resultado | Cifra |
|---|---|---|---|
| 1 | Determinismo | **PASS** | mismo hash con 1–24 hilos, dos procesos, y a 50x con esperas |
| 2 | Invalidación | **PASS** (a, b) · propuesta de copia **FAIL** | 5 cortes iguales; 0/6.985 aciertos distintos; copia 1,4–34 ms por campo; control negativo no sensible |
| 3 | Tope por trabajo | **FAIL** | sin tope p99 55 ms y espera 7; con tope p99 ≥ 2,8 ms y la cola diverge |
| 4 | Pasillo mejorado | **FAIL** | máx. 20,2 % (exacto, dil. 2) a 22–23 % (exacto, dil. 1); mediana ≤ 1,4 % |
| 5 | Retraso de campos | **PASS** (180 con 2 hilos) | 0 esperas; propuesta 270 (2 hilos) o 135–180 (4 hilos); ≫ 15 |
| 6 | ADR-0015/0028 | **PASS** normal (0,25 ms) · **FAIL** frontera (3,2–4,8 ms > 3) y espera de demanda (100 > 10) | 15.350 peticiones de coste al día |
| 7 | Reparto | **FAIL** | rutas p99 55 ms frente a 2; índices 0,25 frente a 1 |

## Hipótesis del análisis propio (ADR-0014)
- **D6, costes de región por sentido acotan el máximo del pasillo a ≤ 15 %:** REFUTADA. El exacto baja el máximo de 36 a 23 % (20 % con dilatación 2) y el estimado no mejora.
- **D7, vaciar con cualquier cambio cuesta poco:** CONFIRMADA en coste (22 vaciados al día; la caché solo da el 29 % de aciertos), NO PROBADA en necesidad (el control negativo no es sensible en esta jornada).
- **D8, el tope por trabajo nominal permite p99 ≤ 2 ms con espera ≤ 10:** REFUTADA. Las búsquedas no interrumpibles de > 2 ms y el trabajo cargado a aciertos y duplicados lo impiden.
- **D11, un retraso fijo con margen evita las esperas:** CONFIRMADA, pero el margen es de 180 pasos, no de unos pocos; y los campos no sirven durante una crecida.
- **D12, guardar y cargar no cambia la partida:** CONFIRMADA en los 5 cortes, con la condición de que el grafo de regiones desempate por algo canónico (celda semilla), no por identificador de región.

## Conclusión
**Resultado: parcial.** Lo que la arquitectura de ADR-0014 garantiza por construcción (determinismo con N hilos, guardar y cargar con todo lo derivado reconstruido, campos en paso fijo) **se cumple**. Lo que depende del coste **no cumple**: ni el pasillo mejorado (máximo > 15 %), ni el tope por trabajo (p99 de rutas, en un portátil de 24 hilos lógicos, sin repetir en el equipo de referencia), ni el reparto 2 + 1 + 1, ni el tope de 3 ms de la cobertura. El límite no es el número de hilos ni la conectividad: es **el coste de cada búsqueda larga (5–20 ms) y el número de búsquedas distintas en los picos**, al que SP-6b añade dos cargas nuevas: las peticiones de coste de logística (≈ 14.000 al día) y la pérdida de los campos durante la crecida y tras cada cierre.

### Confirmación o corrección de las decisiones
- **D6 (tolerancia):** corregir. La mediana cumple (≤ 1,4 %); el máximo no baja de ~20 % con ningún modelo barato. Opciones para el usuario: tolerancia máxima del 25 %, alternativa 2 (HPA* por sentido) o ruta óptima solo por campo. **El modelo exacto no es viable** con barro diario y crecida (1,5–5,6 s por cierre; 0,3–1,3 s por lectura de la lámina).
- **D7:** confirmar la regla (vaciado total, exacto, 0 diferencias); su coste es pequeño porque la caché aporta poco (6–29 %).
- **D8:** corregir. El tope por trabajo nominal **no sirve** tal como está: no baja el p99 por debajo del coste de una búsqueda y hace diverger la cola. Si se mantiene, el trabajo debe ser O(1) (la fase secuencial del pasillo cuesta 5,7 ms) y no cargar entero a aciertos ni duplicados (lo que choca con la regla 2 de D12 tal como está escrita).
- **D11:** confirmar el mecanismo; fijar `flow_field_delay_steps` ≈ 270 con 2 hilos de fondo (o 135–180 con 4); aceptar que con crecida los campos del río no se usan; y anotar que la copia necesita la cota (8 B/celda) y no cabe en 1 ms si se asigna memoria nueva en cada copia.

### Cifras propuestas para el usuario
- **Reparto de los 4 ms:** índices y asignación caben con holgura en **0,5 ms** (p99 0,25). Rutas **no cabe en ningún reparto de 4 ms** con este diseño en esta máquina (p99 35–55 ms); el reparto definitivo depende de qué salida elija el usuario para el pico (pregunta 9) y de la medida en el equipo de referencia. Propuesta provisional: **rutas 3 ms + índices 0,5 ms + resto 0,5 ms**, solo si se adopta una salida de la pregunta 9.
- **Pasos de frontera:** cambio diario ≤ 25 ms; turno y franja: índices ≤ 5 ms (cobertura 3,2–4,8 ms medida); **crecida general ≤ 200 ms a 4 km, como mucho una por lectura de la lámina (≤ 20 por día de crecida)**, sin modelo exacto de aristas; cierre del día: el recálculo de aristas exacto (1,5 s) no cabe en los 50 ms de ADR-0002.

### Pregunta que se abre (criterio 4 falla)
**Pregunta 9 de ADR-0014 (pico del ocio), ampliada:** el pico del ocio domina (pasos 1081–1084, 235–274 ms), pero no es lo único: también la vuelta al trabajo (844–845), el paso del camino terminado y las peticiones de coste de logística. Las tres salidas de ADR-0014 D8 (desfase por colono en turno y ocio; paseo sobre un campo local de la casa; presupuesto solo hasta 5x) siguen abiertas y **hace falta al menos una más otra de estas**: búsquedas reanudables entre pasos (hoy D8 lo prohíbe), o menos peticiones de coste de logística (por ejemplo, rondas más pequeñas o elegir porteador solo con la cota, que cambia logística, regla 7).

## ADR propuesto
No hace falta un ADR nuevo. **Propuesta de nota posterior para ADR-0014** (la escribe la sesión principal; aquí no se edita):

> **Nota posterior (SP-6b, 2026-12-06).** `spike-rutas-b.md`, resultado parcial, medido en un portátil i7-13700HX (no el equipo de referencia). Cumplen: criterio 3 (mismo hash con 1–24 hilos y a 50x con esperas) y criterio 6 (5 cortes de guardar y cargar, 0 diferencias en aciertos de caché y en campos reconstruidos), con una condición nueva para D5/D6: el A* del grafo de regiones desempata por la celda semilla de cada región (menor índice), no por su identificador. No cumplen: criterio 5 (máximo de exceso 20–23 % con costes de región por sentido exactos; el modelo exacto cuesta 1,5–5,6 s por cierre del día y 0,3–1,3 s por lectura de la lámina con crecida, inviable), criterio 4 (sin tope, p99 de rutas 35–55 ms con espera ≤ 7; con tope por trabajo, p99 ≥ 2,8 ms y la cola diverge), y el reparto 2 + 1 + 1 (índices y asignación caben en 0,25 ms p99; rutas, no). D11: `flow_field_delay_steps` medido sin esperas a partir de 180 pasos con 2 hilos de fondo; la copia de la ventana necesita la cota (8 B/celda) y cuesta 1,4–2,3 ms por campo. Las peticiones de coste de ADR-0028 son ≈ 15.000 al día en la jornada sintética. Queda abierta la pregunta 9, ampliada (ver la ficha). D6, D8 y el reparto se deciden con estos datos.

Notas para otros ADR (propuestas, no se editan aquí):
- **ADR-0015 D9 / P9:** índices y asignación p99 0,25 ms en pasos normales; cobertura con 1.000 libres, 3,2–4,8 ms (supera el tope provisional de 3 ms).
- **ADR-0028 D3:** 13.784 peticiones de coste de logística al día con rondas de 4 y 3 rondas; espera máxima de una demanda 100 pasos sin tope y ~990 con tope por trabajo. Pide revisar `path_cost_requests_per_round` y `path_cost_rounds_max`, o el riesgo «una ronda no se completa».

## Preguntas nuevas
- `[PREGUNTA: aplicada la recomendada]` Pasos de frontera de la jornada sintética (turno, franja, crecida general ≥ 64 sectores, cambio diario).
- `[PREGUNTA: aplicada la recomendada]` Criterios de tiempo juzgados con 4 hilos de trabajo.
- `[PREGUNTA: aplicada la recomendada]` Tiempo máximo: esta sesión.
- `[PREGUNTA]` ¿Tolerancia máxima del pasillo (D6) del 25 %, o HPA* por sentido?
- `[PREGUNTA]` ¿Búsquedas reanudables entre pasos (contra D8 tal como está)?
- `[PREGUNTA]` ¿Cuál de las salidas de la pregunta 9 se adopta? Sin una, ningún reparto de 4 ms cumple.
- `[PREGUNTA]` ¿Cuántos hilos de fondo para campos (fija `flow_field_delay_steps`)?
- `[PREGUNTA]` Equipo de referencia de ADR-0002 P9: sigue sin definir; nada de esto se ha repetido en él.

## Pendiente (fuera de la lista cerrada)
- Repetir todo en el equipo de referencia.
- Una jornada donde un cambio de solo coste altere rutas que se repiten (para que el control negativo de D7 sea sensible).
- Copia de la ventana con búferes reutilizados (sin recolección de memoria) y la medida de la espera de una demanda separando «sin porteador libre» de «en cola».
- Tableros (D4), movimiento real, terreno que cambia de cota.

## Revisión
Sin agentes revisores (la sesión va sin subagentes). Las dos preguntas de la skill, respondidas aquí: **¿la medición es justa?** Sí para lo comparado entre sí (mismo terreno, misma jornada, mismo proceso por configuración, 3 pasadas con variación ≤ 15 % en p99); con dos sesgos declarados: la carga de ADR-0015/0028 es sintética y los colonos no andan. **¿La conclusión se sigue de los datos?** Sí: los FAIL lo son por un orden de magnitud (55 frente a 2 ms; cola divergente) o por un margen claro (máximo 20 % frente a 15 %), no por variación entre pasadas; el de la cobertura (3,2–4,8 frente a 3 ms) es el único ajustado.
