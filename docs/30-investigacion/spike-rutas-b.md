---
titulo: Spike — Rutas a escala, segunda iteración (SP-6b)
sistema: transversal
estado: borrador
fecha: 2026-12-06
relacionados: [docs/30-investigacion/spike-rutas.md, docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md, docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md, docs/40-decisiones/adr-0028-asignacion-con-rutas.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/20-arquitectura/rendimiento.md]
origen: SP-6b, lista cerrada de ADR-0014 «Spike» (decidida por el usuario, 2026-12-06)
resultado: pendiente   # pendiente | concluyente | parcial | negativo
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
