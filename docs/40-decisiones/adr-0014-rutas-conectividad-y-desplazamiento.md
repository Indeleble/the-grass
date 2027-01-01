---
titulo: ADR-0014 — Rutas, conectividad y desplazamiento de colonos
sistema: transversal
estado: aprobado
fecha: 2026-12-07
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/capas.md, docs/20-arquitectura/rendimiento.md, docs/20-arquitectura/glosario-de-identificadores.md, docs/30-investigacion/spike-rutas.md, docs/30-investigacion/spike-rutas-b.md, production/informes/decisiones-2026-12-07.md, docs/10-sistemas/colonos/trabajo/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/10-sistemas/colonos/transporte/especificacion.md, docs/10-sistemas/colonos/ocio/especificacion.md, docs/10-sistemas/colonos/necesidades/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/interfaz/avisos/especificacion.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0016-geometria-compartida.md, docs/40-decisiones/adr-0022-avisos.md, docs/40-decisiones/adr-0026-identificadores-en-ingles.md, docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md, docs/40-decisiones/adr-0028-asignacion-con-rutas.md, docs/20-arquitectura/revision-arquitectura-2026-12-06.md, production/informes/decisiones-2026-12-05.md]
sustituye:
---

# ADR-0014 — Rutas, conectividad y desplazamiento de colonos

**Aprobado por el usuario el 2026-12-07**, junto con ADR-0015, 0017, 0018, 0019 y 0028. Redactado sin usuario delante (`sesion/adr-0014`): las opciones recomendadas que se aplicaron quedan marcadas «asumida por el usuario al aprobar (2026-12-07)» y listadas en «Preguntas resueltas»; lo que sigue sin resolver está en «Preguntas abiertas». Las dos notas de corrección siguientes son historial y describen el estado anterior a la aprobación.

**Corregido el 2026-12-06 (`sesion/corregir-adr`)** tras la revisión de arquitectura independiente ([`revision-arquitectura-2026-12-06.md`](../20-arquitectura/revision-arquitectura-2026-12-06.md): B2, I1, I3 e I5) y las decisiones del usuario del mismo día (novena ronda de `production/informes/decisiones-2026-12-05.md`: U2, U3 y SP-6b antes de aprobar). Lo que el usuario decidió va marcado «decidido por el usuario, 2026-12-06»; lo demás quedaba como recomendada aplicada, a la espera de la aprobación.

**Corregido el 2026-12-07 (`sesion/corregir-adr-spikes`)** con los resultados de SP-6b ([`spike-rutas-b.md`](../30-investigacion/spike-rutas-b.md), parcial) y las decisiones del usuario de la ronda 11 ([`decisiones-2026-12-07.md`](../../production/informes/decisiones-2026-12-07.md): R1, R2, R3, R8 y R9), marcadas «decidido por el usuario, 2026-12-07 (R#)».

## Resumen
Todo lo que mueve a un colono (necesidades, trabajo, acarreo, ocio) necesita rutas de menor tiempo sobre una rejilla de 4 a 16 millones de celdas con coste por sentido, saber en O(1) si hay ruta, y hacerlo dentro del presupuesto del paso con 1.000 colonos y con resultado idéntico con 1 y N hilos y tras guardar y cargar. Se propone, en `Simulation` y sin Godot: una rejilla de rutas derivada con coste entero por paso y sentido, conectividad por sectores de 16 × 16 con regiones y zonas, A* entero dentro de un pasillo de sectores, campos de flujo para los destinos compartidos, caché por par de celdas que nunca cambia un resultado, y una cola determinista con presupuesto por paso. Cualquier cambio de la rejilla de rutas (de coste o de transitabilidad) vacía la caché y devuelve a pendiente los campos afectados; el coste de camino que otro sistema no puede leer de un campo se pide por comando.

## Fecha de la decisión
2026-12-07, aprobado por el usuario (borrador del 2026-12-06, corregido el 2026-12-07).

## Última verificación
2026-12-06: contrastado con los ADR 0002, 0003, 0004, 0006, 0008, 0010, 0012, 0016 y 0022 aprobados, con el spike SP-6 (PARCIAL, 2026-12-03) y con la decisión G1 del usuario del 2026-12-05. La navegación de Godot 4.7 (alternativa descartada) se contrastó con Context7. Mismo día, segunda pasada: contrastado con la revisión de arquitectura del 2026-12-06, con ADR-0015 (borrador, ya sin la parte de rutas) y con ADR-0028 (borrador nuevo: asignación con rutas). 2026-12-07: contrastado con SP-6b (parcial: cumplen los criterios 3 y 6; no cumplen el 4, el 5 y el reparto 2 + 1 + 1) y con las decisiones R1 a R9 del usuario.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-cam-001 | Rutas con cientos de colonos: algoritmo, vecindad, coste por sentido, campo a través | D2 (8 vecinos, coste entero por sentido, toda la rejilla es transitable salvo lo que se corta: campo a través), D6 (algoritmo) |
| TR-cam-002 | Invalidación de rutas: replanificar ya o en la siguiente planificación | D9: solo replanifica quien tiene en su ruta un paso que deja de poder darse; los cambios de coste cuentan en la siguiente planificación |
| TR-cam-003 | Contrato «no hay ruta»: componentes conexas y caché negativa | D5: comparación de zonas en O(1) antes de toda búsqueda; no hace falta caché negativa |
| TR-cam-005 | Dos superficies bajo un tablero y el cruce de una pasarela | D4: nodos de tablero en una capa dispersa, unidos al suelo solo por sus extremos |
| TR-cam-007 | Conectividad incremental por sectores a 8 km | D5: sectores de 16 × 16, regiones y grafo de regiones; partir la tierra firme recalcula sectores tocados y reetiqueta el grafo, no la rejilla |
| TR-cam-008 (resto) | Uso de la geometría del paso en el coste de ruta | D2: confirma las primitivas de ADR-0016 D10 y fija de qué celda sale cada factor. Recoge G1 |
| TR-ctrans-001 | Cola de rutas con tope por paso y su relación con la caché | D8 (cola y presupuesto) y D7 (la caché no cambia ni el resultado ni el instante) |
| TR-ctrans-002 | Algoritmo, vecindad, caché que aproveche que la ruta no depende del colono; límite de alcance del ocio | D2, D6, D7; D10 (tope de coste de la petición) |
| TR-ctrans-003 | Rutas a la escala decidida (500 vivos con margen ×2) | Rendimiento y criterios 3 a 6, medidos con 1.000 colonos |
| TR-ocio-002 | Rutas de paseo, prioridad por motivo y pico de entrada en ocio | D8 (cola, presupuesto y opciones para el pico), D10 (tope de coste) |
| TR-ocio-003 | Zona conectada de un sitio en O(1), publicada por caminos | D5: `ZoneOf(sitio)` |
| TR-nec-003 | Fuente más cercana y reparto: estructura espacial por recurso | D11: coste de camino por campo; alcanzabilidad por zona. El reparto es de ADR-0028 y las reservas de existencias, de ADR-0015 |
| TR-terra-006 (rutas) | Invalidación de rutas al cambiar un tramo | D3 y D9: el `TerrainChangeSet` actualiza la rejilla de rutas y la conectividad; D9 decide quién replanifica |
| TR-trab-005 (el dato) | Cómo se sabe que el colono está «en el sitio» | D10: la llegada (destino y paso) es una columna de colonos/transporte. Quién la lee y cómo es de ADR-0028 |
| ADR-0022 D4 y D5 (TR-avisos-002) | Etiqueta de zona por sitio y vecindad de sitios | D5: `ZoneOf` y vecindad geométrica de 8 |
| Premisas | `Simulation` en C# puro y determinista; valores en `data/` | D1, D12, Pautas |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica (solo `Simulation`; `Presentation` lee lo publicado) |
| Ensamblado | `Simulation` (caminos: rejilla de rutas y conectividad; colonos/transporte: búsqueda, caché, campos, cola, movimiento) |
| Capa | Núcleo |
| APIs de Godot usadas | Ninguna |
| Verificación | Context7 (`/godotengine/godot-docs/4.7`), solo para la alternativa 6: `AStarGrid2D` pondera **por punto** (`set_point_weight_scale`: «de un vecino a este punto») y `_compute_cost(from, to)` devuelve `float`; `NavigationServer3D` aplica los cambios al final del fotograma de física y sus costes son `travel_cost` y `enter_cost` por región. Ninguna de las dos da enteros, muros en caras ni independencia del fotograma |
| Qué probar antes de dar por buena la decisión | SP-6b hecho (2026-12-07): criterios 3 y 6 cumplidos; 4 y 5 no, resueltos con R1 y R2. Queda: el criterio 4 con las salidas de R1 aplicadas (primera historia de rutas o una medida corta) y repetir todo en el equipo de referencia cuando exista (R3) |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0002 (fases, orden de procesos, hilos, hash, crédito de tiempo), ADR-0003 (comandos e intenciones), ADR-0004 (enteros, `DetMath`), ADR-0006 (tabla de colonos, columnas adjuntas), ADR-0007 (parámetros), ADR-0008 (celda, caras, trozos, `TerrainChangeSet`, `ITerrainReader`), ADR-0010 (recorrido publicado, bandas del agua), ADR-0012 (qué se guarda), ADR-0016 (red y primitivas del paso, D10), ADR-0026 (identificadores). Todos aprobados |
| Permite | ADR-0028 (asignación con rutas: usa el coste de camino, la cota inferior, la petición de coste por comando y la llegada de D10 y D11), ADR-0022 D4 y D5 (dejan de esperar), ADR-0018 D11 (el dibujo del colono usa el bit `OnDeck`; requisito TR-render-004). ADR-0015 (índices, reservas y cobertura) ya **no** depende de este ADR: su parte de rutas pasó a ADR-0028 (decidido por el usuario, 2026-12-06, U5) |
| Bloquea | Las historias de rutas, conectividad, movimiento de colonos, islas y destinos inalcanzables; la historia de las primitivas del paso de la épica `geometria-compartida`; D4 y D5 de avisos; ADR-0028 |
| Nota de orden | SP-6b, que se hacía antes de aprobar este ADR (decidido por el usuario, 2026-12-06), está hecho (2026-12-07). Este ADR se aprueba junto con ADR-0015 y ADR-0028; las salidas de R1 ya están propagadas a colonos/trabajo, colonos/ocio, colonos/transporte y logística (2026-12-07) |

## Contexto
### Problema
- **Coste por sentido y por paso.** La velocidad depende de la superficie, la pendiente en el sentido de la marcha (Tobler), el agua y la vegetación (caminos, F1); un muro es una cara, no una celda. Eso descarta las técnicas de coste uniforme.
- **Escala.** 1.000 colonos, 27.000 peticiones al día en la jornada sintética de SP-6, con picos de 1.000 peticiones en un mismo paso; mapa de 4 km (4 M de celdas) y de 8 km (16 M).
- **«No hay ruta» sin recorrer el mapa.** Un destino inalcanzable buscado con A* recorre todo su componente (0,5 s a 4 km, 1,7 s a 8 km).
- **El terreno cambia.** Obras, acopios, agua y barro cambian pasos; unos obligan a replanificar y otros solo cuentan en la siguiente planificación (colonos/transporte, regla 3).
- **Determinismo completo.** Mismas rutas con 1 y N hilos, y la misma partida tras guardar y cargar, aunque la caché y los índices se reconstruyan vacíos.

### Restricciones (técnicas, de rendimiento, de las premisas)
- `Simulation` sin Godot; sin `float` en el estado (ADR-0004); recorrido en orden de id y prohibido recorrer un `Dictionary` (ADR-0006).
- La rejilla solo cambia en la fase 1; el `TerrainChangeSet` se lee en la fase 2 (ADR-0008 D7). Los cambios de estado ajeno van por comando al paso siguiente (ADR-0003).
- Presupuesto P9 de ADR-0002: paso normal p99 ≤ 4 ms con 1.000 colonos sin contar el agua; a 50x un paso dura 8,3 ms reales. El reparto 2 + 1 + 1 (U3, 2026-12-06) **no se cumple** en SP-6b (rutas p99 35–55 ms sin las salidas de R1; índices y asignación 0,25 ms). **Reparto provisional que propone SP-6b: rutas 3 ms + índices, reservas y asignación (ADR-0015 y ADR-0028) 0,5 ms + resto y mods 0,5 ms, válido solo con las salidas de R1** (**decidido por el usuario, 2026-12-07, R11:** fijado como provisional, a medir con la primera historia de rutas; si el criterio 4 falla con R1 aplicado, se reabre). Los pasos de frontera llevan tope propio (R9, D8).
- **Equipo de referencia (decidido por el usuario, 2026-12-07, R3):** provisionalmente, el portátil de los spikes (i7-13700HX, 24 hilos lógicos). Los presupuestos de este ADR usan sus cifras y son **provisionales** hasta medir en otro equipo; ADR-0002 P9 sigue sin equipo definitivo.
- Lo derivable no entra en el hash ni en el guardado y lleva su test «reconstruido = incremental» (ADR-0002 D11, ADR-0012).
- Especificaciones aprobadas: ruta de menor tiempo F2, sin congestión en el MVP, una intención vigente por colono, cola de rutas con tope en `data/` y orden «primero las que ya esperaban; entre iguales, por identificador de colono» (colonos/transporte, reglas 3, 4 y 15); zona conectada, tierra firme, isla y rescate (caminos, regla 8).
- **Decisión del usuario ya tomada (2026-12-05, G1):** una diagonal junto a una celda ocupada sin muro **sí** se permite.

### Spike
[`spike-rutas.md`](../30-investigacion/spike-rutas.md) (SP-6), **PARCIAL**, una sola máquina de 24 hilos que no es el equipo de referencia.
- **Cumple:** determinismo (mismo hash con 1, 8 y 24 hilos); conectividad (partir la tierra firme en 1,7 ms a 4 km y 3,8 ms a 8 km; «no hay ruta» en 15–180 ns); memoria (≈ 96 MB a 4 km y ≈ 197 MB a 8 km).
- **No cumple:** el coste por paso en los picos (p99 de 50–80 ms con un hilo y 4,8–7,8 ms con 24, frente a 2 ms) y el exceso máximo de coste del pasillo de sectores (hasta el 36 % en algún par; la mediana, ≤ 2,3 %).
- **Descartadas con medida:** JPS (del 4 al 54 % de rutas inválidas) y A* sin jerarquía (39 ms de mediana a 1 km).
- **Sin medir:** presupuesto por trabajo, invalidación de la caché por sectores, reetiquetado incremental, sectores de 32 en rutas, dos superficies bajo un tablero y el movimiento real.

**SP-6b (segunda iteración del spike de rutas): se hace antes de aprobar este ADR** (decidido por el usuario, 2026-12-06). Lista cerrada, en el **equipo de referencia** de ADR-0002 P9, con la jornada sintética de SP-6 y 1.000 colonos, a 4 km (y a 8 km lo que escala con el mapa):
1. **Determinismo** (criterio 3): mismo hash con 1 y N hilos con todas las reglas de D12.
2. **Invalidación por cualquier cambio** (D3, D7, D11; criterio 6): jornada con barro, con un camino que se termina a mitad del día y con crecida (cambio de banda en cada lectura de la lámina). Mide: aciertos de caché que quedan; número de campos que vuelven a pendiente por cierre del día y por lectura de la lámina; cuánto tiempo va todo por búsqueda; coste de la copia de la ventana de un campo dentro del paso; guardar y cargar en medio de un cambio de coste da el mismo hash.
3. **Tope por trabajo nominal** (D8; criterio 4): p99 de rutas por paso y espera máxima con el tope por trabajo; coste de calcular el pasillo en la fase secuencial también para los aciertos de caché; los duplicados cargando su trabajo entero.
4. **Pasillo mejorado** (D6; criterio 5): exceso de coste con costes de región por sentido (mediana y máximo, de 100 m a 5 km).
5. **Campos con retraso fijo** (D11): valor de `flow_field_delay_steps` con el que ningún campo hace esperar a la simulación; veces que se espera y cuánto.
6. **Carga conjunta de ADR-0015 y ADR-0028** en la misma jornada: cobertura por clases en los cambios de turno, recuento en las fronteras de franja, peticiones de coste por comando compitiendo en la cola con las rutas de los colonos y selección por cota inferior.
7. **Reparto de los 4 ms** (U3): p99 de rutas, de índices y asignación y del resto por separado y sumados, en el paso normal y en los pasos de frontera; número de pasos de frontera por día y coste de cada clase (turno, franja, crecida general).

Resultado esperado: confirmar o corregir D6 (tolerancia), D7, D8 y D11, y dar al usuario las cifras del reparto definitivo y del tope de los pasos de frontera. Si el criterio 4 falla con todo lo anterior, se abre la pregunta 9 (pico del ocio).

**Resultado de SP-6b** ([`spike-rutas-b.md`](../30-investigacion/spike-rutas-b.md), **parcial**, 2026-12-06; portátil i7-13700HX, equipo de referencia provisional por R3; valle de 4 km de SP-6, jornada sintética con 1.000 colonos, 26.946 peticiones de ruta y 15.350 de coste al día):
1. **Determinismo: PASS.** Hash `E7D22F81A04BA2B2` con 1, 4, 8, 16 y 24 hilos, en dos procesos, y el mismo a 50x con esperas reales a los campos. **Condición nueva:** el A* del grafo de regiones desempata por la **celda semilla** de cada región (menor índice), no por su identificador, que depende del historial de ediciones (D12).
2. **Invalidación: PASS** en guardar y cargar (5 cortes, rejilla y campos reconstruidos idénticos; 0 diferencias en 6.985 aciertos de caché). La caché acierta el 29 % (6 % sin cambios) y se vacía 22 veces al día. El control negativo (vaciar solo por transitabilidad) **no es sensible** en esta jornada: la regla de D7 se sostiene por el argumento. **Copia de la ventana: FAIL** frente a ≤ 1 ms: necesita la cota (8 B/celda), cuesta 1,4–2,3 ms por campo de 1 km y hasta 11–34 ms con recolección de memoria.
3. **Tope por trabajo nominal: FAIL.** Sin tope, p99 de rutas 55 ms (35 con dilatación 1) y espera ≤ 7 pasos; con cualquier tope por trabajo, p99 ≥ 2,8 ms y la cola diverge (5.000–9.000 pendientes al final del día). Una búsqueda larga cuesta más que el presupuesto y el trabajo cargado a aciertos y duplicados multiplica por ≈ 10 el trabajo nominal. La fase secuencial del pasillo cuesta 5,7 ms p99.
4. **Pasillo mejorado: FAIL** frente a máximo ≤ 15 %. Mejor máximo: 20,2 % (modelo exacto por sentido, dilatación 2); mediana ≤ 1,4 %. El modelo exacto cuesta 1,5 s por cierre del día y 0,3–1,3 s por lectura de la lámina con crecida: **inviable**.
5. **Campos con retraso fijo: PASS** con 180 pasos y 2 hilos de fondo (0 esperas en 3 pasadas). Con crecida, ningún campo junto al río es usable.
6. **Carga conjunta:** índices y asignación p99 0,22–0,28 ms; cobertura en el cambio de turno 3,2–4,8 ms; peticiones de coste 15.350 al día (ver ADR-0015 y ADR-0028).
7. **Reparto 2 + 1 + 1: FAIL** por las rutas. Pasos de frontera al día: 1 de cambio diario, 2 de turno, 7 de franja y 20 de crecida general.

Lo que la arquitectura garantiza por construcción (determinismo, guardar y cargar, campos en paso fijo) se cumple; lo que depende del coste de cada búsqueda larga y del número de búsquedas en los picos, no. Las decisiones del usuario de la ronda 11 (R1, R2, R8, R9) responden a eso y se aplican abajo.

## Decisión
Doce decisiones. Las marcadas como asumidas presentan la recomendada; sus alternativas están en «Alternativas consideradas».

### D1. Reparto: quién es dueño de qué
- **Caminos** (`roads`) es dueño del **suelo que se pisa**: la rejilla de rutas (D3), la capa de tableros (D4) y la conectividad (D5). Publica el coste por paso y sentido, la transitabilidad, la zona de un sitio y la lista de pasos que cambian.
- **Colonos/transporte** es dueño de **quién lo pisa**: la búsqueda (D6), la caché (D7), los campos (D11), la cola (D8), la ruta de cada colono y su avance (D10).
- Es el reparto que ya dice `capas.md` (filas de caminos y de colonos/transporte). No se crea ningún sistema nuevo: son dos módulos dentro de los dos que existen.
- `[asumida por el usuario al aprobar (2026-12-07) — un espacio de nombres propio `Simulation.Routing` para el código compartido (búsqueda, montículo, campos), usado por los dos dueños; el estado sigue siendo de cada dueño]`.

### D2. El paso: vecindad, transitabilidad y coste (TR-cam-001, TR-cam-008)
- **Vecindad de 8.** Paso ortogonal de 2000 mm y diagonal de 2828 mm. **Confirma ADR-0016 D10:** un muro es una cara y corta el paso que la cruza; un paso en diagonal existe solo si las cuatro caras que tocan la esquina están libres de muro.
- **G1 (decisión del usuario, 2026-12-05):** una diagonal junto a una celda ocupada **sin muro** (agua profunda, edificio, acopio) **se permite**. La diagonal solo la restringen las caras con muro.
- **Un paso no se puede dar** si: la celda de destino está ocupada (edificio, acopio) o es intransitable por su banda de agua; una cara con muro o pared de roca lo corta; la pendiente pasa de `max_walkable_slope` y las dos celdas no son del mismo camino construido ni de tramos unidos por un nodo; o el destino es una celda bajo un tablero sin `min_clearance` (D4). Todo lo demás se puede pisar: la ruta va campo a través cuando le sale más barato.
- **La transitabilidad es simétrica** por construcción (el límite de pendiente usa |s|; muros y ocupación no tienen sentido). El coste no lo es.
- **Coste del paso, en ms enteros de mundo y por sentido:** `L_mm × slowness[destino] × tobler_inv[pendiente ‰] / v_base`, con división entera de redondeo fijo (ADR-0004).
  - `slowness` (Q10) = 1024 / (f_superficie × f_agua × f_veg) de la **celda de destino**. `[asumida por el usuario al aprobar (2026-12-07) — los factores de superficie, agua y vegetación se leen de la celda de destino; la pendiente, de las dos celdas con la longitud real del paso (2000 o 2828 mm)]` (es el modelo medido en SP-6).
  - La cota de cada celda es la de la superficie por la que se camina: camino o tablero si lo hay, terreno si no (caminos, regla 8).
  - **Tobler por tabla derivada.** `tobler_inv` es una tabla de 2.001 entradas (pendiente en ‰, de −1000 a 1000) construida al cargar con `DetMath.Exp`; los coeficientes 3,5 y 0,05 son constantes universales (caminos, F1). `[asumida por el usuario al aprobar (2026-12-07) — tabla derivada en memoria con `DetMath.Exp`, no una curva en `data/`]` (ADR-0004 dejó la elección a este ADR).
- El coste se calcula con el colono de referencia: la ruta no depende de quién camina (colonos/transporte, regla 3). La Velocidad efectiva, la carga y el factor de la intención se aplican al andar (D10), no al buscar.

### D3. Rejilla de rutas: derivada, de caminos
- 7 bytes por celda: `slowness` Q10 en los dos estados que cambian a diario (seco y con barro), muros por cara (este y sur), bit de camino construido, ocupación y banda de agua. 28 MB a 4 km y 112 MB a 8 km.
- **Es derivable:** no entra en el hash ni en el guardado; se reconstruye al cargar desde la rejilla del terreno, la red de caminos, las entidades y las bandas de agua, con su test «reconstruido = incremental».
- **Se actualiza en el proceso `roads.route_grid`, nuevo, de la fase 2** (tabla de procesos, más abajo): después de `water.publish` y de `roads.underwater` y antes de `logistics.posts`, `worksites.posts`, `work.assign`, `needs.step` y `settler_transport.step`. Entradas: el `TerrainChangeSet` del paso (ADR-0008 D7), las altas y bajas de entidades con huella, la lista de sitios que cambian de banda de agua (ADR-0010 P8, cada `road_sheet_cadence_steps`) y los cambios de estado de los tramos (camino terminado, pasarela Cortada). El mismo proceso actualiza la conectividad (D5).
- **Tres salidas del paso**, en orden de índice de celda. Son la única entrada de D5, D7, D9 y D11:
  1. **pasos que dejan de poder darse**;
  2. **pasos que vuelven a poder darse**;
  3. **celdas cambiadas**: toda celda (o nodo de tablero) con algún byte distinto del que tenía, sea de transitabilidad o **solo de coste**, con el mapa de bits de sus sectores.
- **La rejilla cambia de coste también dentro del día** sin cambiar de transitabilidad: una celda que cambia de banda de agua sin dejar de ser vadeable, un camino que se termina (bit de camino y `slowness`), una tala o un despeje. Esos cambios entran por `roads.route_grid` en el paso en que ocurren y salen en la lista 3.
- Los cambios de coste diarios (barro, sendero, vegetación) los aplica `roads.daily` en el cierre del día (fase 3). Tocan el mapa entero, así que no producen lista: caminos anota el paso siguiente como **paso de cambio diario** (`DailyChangeStep`, estado) y en ese paso la invalidación es total (D7, D11). Así el efecto no depende de una lista que no se podría reconstruir al cargar.
- **Paso del último cambio** (`RouteGridStep`): caminos lleva el número del último paso en que cambió algún byte de la rejilla (un cambio diario cuenta como del paso siguiente, que es cuando lo ven las rutas). Es **estado** de caminos (un número; entra en el hash y en el guardado), porque las respuestas de coste lo llevan (D11) y no se puede deducir de la rejilla reconstruida.

**Tabla de procesos de este ADR** (identificadores de ADR-0026; orden de ADR-0002 D4):

| Proceso | Fase | Dueño | Después de | Antes de | Nuevo |
|---|---|---|---|---|---|
| `roads.route_grid` | 2 | caminos | `water.publish`, `roads.underwater` | `logistics.posts`, `worksites.posts`, `work.assign`, `needs.step`, `settler_transport.step` | **Sí**: falta en la lista dorada de ADR-0002 D4 (pasa de 32 a 33) |
| `settler_transport.invalidate` | 2 | colonos/transporte | `roads.route_grid` | `logistics.posts`, `worksites.posts`, `work.assign`, `needs.step`, `settler_transport.step` | **Sí** (de 33 a 34). Vacía la caché (D7), devuelve campos a pendiente y toma sus copias (D11), encola las rutas cortadas y reevalúa los Inalcanzables (D9) |
| `settler_transport.step` | 2 | colonos/transporte | `needs.step` (ya declarado) | `logistics.trips` (ya declarado) | No. Dentro, en orden fijo: (1) lote de rutas y de peticiones de coste (D8), (2) avance y llegada (D10) |
| `roads.daily` | 3 | caminos | — (ya declarado) | — | No. Añade: aplicar los costes diarios a la rejilla de rutas y anotar `DailyChangeStep` |
| `roads.rescue` | 2 | caminos | ancla `último` (ya declarado) | — | No |

La invalidación va en un proceso propio y **antes de todo consumidor** porque `work.assign` y `needs.step` leen campos (`IPathCost.Query`) antes de `settler_transport.step`: si se invalidara allí, leerían durante un paso un campo que ya no corresponde a la rejilla. El único comando nuevo es `settler_transport.request_path_cost` (D11). Las dos filas nuevas de la lista dorada las añade la sesión principal con una nota posterior en ADR-0002 (ver «Propagaciones»).

### D4. Dos superficies bajo un tablero (TR-cam-005)
`[asumida por el usuario al aprobar (2026-12-07) — tablero como capa dispersa de nodos]`
- Cada celda del tablero de una pasarela es un **nodo de tablero**, en una capa dispersa aparte del suelo. Identificador de nodo: `número de celdas + índice de nodo de tablero`, con los tableros en orden de id de tramo y sus celdas en orden de avance; así el desempate por identificador sigue siendo total.
- Un nodo de tablero solo tiene pasos a los nodos de tablero contiguos de su tramo y, en los dos **extremos**, al suelo. No hay paso entre el tablero y el suelo de debajo.
- La celda de suelo bajo un tablero sigue siendo un nodo de suelo normal si quedan `min_clearance` o más; si no, es una pared para quien va por el suelo. Los pilares no cuentan.
- La posición del colono (celda + fracción) gana un bit de superficie (`OnDeck`). Estado del tramo Cortado: nadie entra; quien está dentro conserva el factor de agua con que entró (caminos, regla 8).
- Para los sectores (D5), los nodos de tablero de un sector forman sus propias regiones: la conectividad y el pasillo los tratan sin caso especial.

### D5. Conectividad por sectores y zonas (TR-cam-003, TR-cam-007, TR-ocio-003, ADR-0022 D4 y D5)
`[asumida por el usuario al aprobar (2026-12-07) — sectores de 16 × 16 con regiones, grafo de regiones y zona por componente]`
- **Sector** = el trozo de 16 × 16 de ADR-0008. Dentro de cada sector, sus **regiones** (conjuntos de nodos unidos por pasos que se pueden dar sin salir del sector); entre regiones de sectores vecinos, una arista si hay algún paso entre ellas; cada componente del grafo de regiones es una **zona conectada** (la de caminos, regla 8).
- **Etiqueta canónica:** el identificador de una zona es el **menor índice de sitio** que contiene. No depende del historial de ediciones, que es lo que exige el test «reconstruido = incremental». Como dice caminos, el índice no identifica una isla a lo largo del tiempo: solo distingue zonas en un mismo paso.
- **`ZoneOf(sitio)` en O(1):** región local del sitio (1 byte por celda) → zona de la región. Un sitio que no se puede pisar no tiene zona.
- **«No hay ruta»** = zonas distintas. Se comprueba **antes de toda búsqueda**, también en la consulta de coste (D11). No hay caché negativa.
- **Tierra firme:** cada zona lleva su número de sitios; la tierra firme es la mayor y, en empate, la de menor identificador (caminos, regla 8).
- **Actualización:** con las listas de D3, se rehacen las regiones de los sectores tocados y se reetiqueta el grafo. Partir la tierra firme: 1,7 ms a 4 km y 3,8 ms a 8 km (medido). Añadir pasos une zonas por conjuntos disjuntos; solo quitar una arista o partir una región obliga a reetiquetar (sin medir).
- **Edición masiva** (una crecida que cambia de banda cientos de sectores a la vez: 20–30 ms medidos): **decidido por el usuario, 2026-12-06 (U3):** se aplica entera en el paso en que ocurre y ese paso es un **paso de frontera**, con tope propio y número máximo por día, como el cierre del día (ADR-0002 D6, P1), fuera del p99 de 4 ms. **Cifra (decidido por el usuario, 2026-12-07, R9, como propuesta provisional): crecida general ≤ 200 ms a 4 km, como mucho una por lectura de la lámina (≤ 20 por día de crecida), sin modelo exacto de aristas** (medido en SP-6b: 29–180 ms con el modelo SP-6 o el estimado, de ellos 6–15 ms de conectividad; con aristas exactas, 290–634 ms a 4 km y hasta 1,3 s a 8 km). Se anota en `rendimiento.md` con una nota posterior en ADR-0002. Repartirla en varios pasos dejaría pasos con zonas falsas (búsquedas que recorren un componente entero o rutas por el agua). Ocurre como mucho en una lectura de la lámina de cada 15 pasos.
- **Vecindad de sitios para avisos (ADR-0022 D5) y borde de una isla (caminos, regla 8):** `[asumida por el usuario al aprobar (2026-12-07) — la vecindad geométrica de 8, sin mirar muros ni transitabilidad, recorrida en orden de índice de sitio]`. Los sitios Inundados no se pueden pisar, así que la vecindad «de pasos» no sirve para unir inundaciones.
- **Huella de una isla (ADR-0022 D4):** caminos la calcula cuando la isla aparece, recorriendo las regiones de su zona, y la guarda como tramos por fila; la entrega en el `End`. Coste proporcional al tamaño de la isla, una vez por isla.
- **Qué sale de `Simulation`:** `ZoneOf` es una consulta interna; la etiqueta de zona por sitio **no se publica a la vista** (es derivada y cambia de valor al reetiquetar). Lo que la vista necesita para el contorno de una isla es su huella: caminos publica la lista de islas vivas con su huella por tramos de fila en la copia por paso, solo cuando cambia (es «el estado que publica caminos» de ADR-0022 D8; lo dibuja ADR-0018 D6; pide nota en ADR-0010).
- La conectividad es derivable: fuera del hash y del guardado. Lo que es estado (islas vivas, huellas, avisos dados) es de caminos y de avisos, como ya dicen sus especificaciones.

### D6. Algoritmo de ruta (TR-cam-001, TR-ctrans-002)
`[asumida por el usuario al aprobar (2026-12-07) — A* entero dentro de un pasillo de sectores, con campos de flujo para los destinos compartidos (D11)]`
- **A\* entero** sobre los nodos de D2 y D4, con heurística octil por el coste mínimo teórico por milímetro (admisible y consistente), sin reabrir nodos cerrados y con los nodos de búsqueda en páginas de 16 × 16 pedidas según se tocan, un buscador por hilo de trabajo.
- **Pasillo:** para rutas de dos sectores o más, primero A* sobre el grafo de regiones (desempate por celda semilla, D12) y después A* de celdas restringido a los sectores del pasillo dilatado. Rutas más cortas: A* sin pasillo.
- **Tolerancia (decidido por el usuario, 2026-12-07, R2 y R12): ruta casi óptima con exceso máximo ≤ 25 % y mediana ≤ 5 %** frente a A* sin pasillo (medido en SP-6b: mediana ≤ 1,4 %, máximo 20,2–23,2 % con los modelos por sentido). **Sin HPA\* por sentido** (alternativa 3 descartada) y **sin modelo exacto de aristas** (R9: 1,5–5,6 s por cierre del día y 0,3–1,3 s por lectura de la lámina). La especificación aprobada dice «la ruta de menor tiempo» (colonos/transporte, regla 3): la nota ya está aplicada (propagación del 2026-12-07).
- **Modelo de arista y dilatación del pasillo.** Sin el modelo exacto, solo cumple el máximo del 25 % en todas las clases medidas el **modelo estimado por sentido con dilatación 2** (máximo 23,2 % a 300 m; mediana ≤ 2,9 %; O(1) por arista, ≈ 1–8 ms de aristas por edición, como SP-6). El modelo de SP-6 con dilatación 2 se queda en 25,6 % (1 km) y con dilatación 1 llega al 36,4 %. Coste: la dilatación 2 casi duplica cada búsqueda larga (1 km: 9,3 ms frente a 5,0). `[asumida por el usuario al aprobar (2026-12-07) — modelo estimado por sentido (distancia entre celdas representativas × cuartil bajo de la lentitud × Tobler de su pendiente) con dilatación 2; la dilatación vive en `data/` (`route_corridor_dilation`)]`.
- Las rutas servidas por un campo (D11) son óptimas dentro del radio del campo.

### D7. Caché y reutilización (TR-ctrans-001, TR-ctrans-002)
`[asumida por el usuario al aprobar (2026-12-07) — caché por par de celdas, vaciada entera con cada cambio]` (la forma de la caché sigue abierta; **cuándo se vacía está decidido por el usuario, 2026-12-06, U2**).
- Clave: (nodo de origen, nodo de destino). Valor: coste y vértices de giro. Sirve a cualquier colono porque la ruta no depende de él. 63 % de aciertos y 1,5 MB al día en SP-6 con el vaciado antiguo; 29 % con el vaciado por cualquier cambio (SP-6b), ≤ 6.624 entradas.
- **Se vacía entera con cualquier cambio de un byte de la rejilla de rutas**, de transitabilidad o solo de coste: `settler_transport.invalidate` la vacía en todo paso en que alguna de las tres listas de D3 no esté vacía o que sea el `DailyChangeStep`. Así una entrada es siempre exactamente lo que devolvería una búsqueda nueva, y tras guardar y cargar (caché vacía) la búsqueda da la misma ruta. Vaciar solo lo que toca un sector cambiado no es exacto (alternativa 2): un cambio de coste lejos puede cambiar la mejor ruta entre dos celdas que no pasan por él.
- **Coste aceptado, medido en SP-6b:** con crecida, la caché se vacía en cada lectura de la lámina que cambie alguna banda (cada `road_sheet_cadence_steps`), y con obras, en cada paso con un tramo terminado: 22 vaciados al día y un 29 % de aciertos de lo que no sirve un campo (6 % en un día sin cambios, porque los campos sirven casi todo). Validación directa: 6.985 aciertos comparados con una búsqueda nueva, 0 diferencias. La caché pesa poco; los campos, mucho. **Confirmada.** El control negativo (vaciar solo por transitabilidad) no cambió el hash en esa jornada: la regla se sostiene por el argumento de arriba, no por esa medida (falta una jornada sensible; ver «Riesgos»).
- **Regla dura (D12): la caché no cambia ningún resultado ni ningún instante.** Un acierto devuelve la misma ruta que la búsqueda y cuenta igual en el presupuesto (D8). Por eso puede estar fuera del hash y del guardado y empezar vacía tras cargar.
- **No se reutilizan trozos de otras rutas** (la subruta X→B de una ruta A→B): con costes iguales puede no ser la que daría la búsqueda desde X, y el resultado dependería de qué había en la caché.
- Duplicados dentro del mismo lote: se resuelven una vez (fase secuencial de D8).

### D8. Cola y presupuesto por paso (TR-ctrans-001, TR-ocio-002)
- **Cola de peticiones**, estado de colonos/transporte (entra en el hash y en el guardado). Lleva dos clases de petición:
  - **de ruta**, de un colono: colono, origen, destino, tope de coste, paso de entrada;
  - **de coste**, de otro sistema (D11): solicitante (ordinal del tipo de solicitante, id), etiqueta que el solicitante elige, origen, destino, paso de entrada. Entra solo por el comando `settler_transport.request_path_cost`, que colonos/transporte aplica en la fase 1: **nadie más escribe en la cola**.
- **Orden de la cola: (paso de entrada, ordinal del tipo de solicitante, id del solicitante, etiqueta).** Los colonos tienen el ordinal 0: entre peticiones de ruta el orden sigue siendo «paso de entrada y, entre iguales, id de colono» (colonos/transporte, regla 15, sin cambios), y a igual paso de entrada las rutas de los colonos van antes que las peticiones de coste. El ordinal de los demás solicitantes es el de su tipo de entidad (el mismo que ADR-0015 D8 usa para ordenar ids de tablas distintas). La prioridad entre motivos ya la resuelve la intención vigente (regla 2); la cola no reordena por motivo.
- **Lote del paso en tres fases** (medido en SP-6, mismo hash con 1, 8 y 24 hilos):
  1. secuencial, en orden de cola: zona (D5), campo (D11), caché y duplicados; se cierra el lote con el presupuesto (el pasillo ya no se calcula aquí: se calcula en la fase 2 solo para lo que se busca, porque calcularlo para todo el lote costaba 5,7 ms p99 en SP-6b y solo lo exigía el trabajo nominal);
  2. en paralelo, por bloques contiguos de tamaño fijo (no por número de hilos, ADR-0002 D6), un buscador por hilo;
  3. secuencial, en orden de cola: escribir la caché, entregar la ruta al colono, escribir las respuestas de coste (D11) y publicar.
- **Presupuesto.** `[asumida por el usuario al aprobar (2026-12-07) — solo el tope por número; sin tope por trabajo nominal]`
  - `routes_max_per_step` (el `rutas_max_por_paso` de la regla 15) es el tope del lote. Cuenta rutas y peticiones de coste; un acierto de caché, un duplicado o una petición servida por campo cuenta uno, igual que una búsqueda (D12). Las búsquedas **no se interrumpen ni se reanudan** (decidido por el usuario, 2026-12-07, R1: D8 no cambia): no hay búsquedas a medias que guardar.
  - **El tope por trabajo nominal (`route_work_max_per_step`) se retira:** SP-6b lo refutó. Con cualquier tope por trabajo la cola diverge (5.000–9.000 peticiones pendientes al final del día; demandas de logística esperando 900–990 pasos) y el p99 no baja de 2,8 ms, porque una búsqueda larga sola (5–20 ms) ya pasa del presupuesto y el trabajo cargado a aciertos y duplicados es ≈ 10 veces el real. Queda en «Alternativas» (con trabajo O(1)) por si la medida con R1 lo pide.
  - El pico se quita en origen con las salidas de R1 (abajo), no con el presupuesto.
- **Presupuesto objetivo de rutas:** p99 ≤ **3 ms** por paso con 1.000 colonos, dentro del reparto provisional 3 + 0,5 + 0,5 (ver «Restricciones»; sustituye al p99 ≤ 2 ms de U3, que SP-6b no cumple), en el portátil de referencia provisional (R3). **Sin medir con las salidas de R1**: sin ellas, el p99 es 35–55 ms. `[asumida por el usuario al aprobar (2026-12-07) — espera máxima en la cola ≤ 10 pasos]` (medido sin tope: ≤ 7 pasos).
- **Pasos de frontera (U3; cifras decididas por el usuario, 2026-12-07, R9, como propuestas provisionales):** no cuentan en ese p99; cada clase lleva tope propio y número máximo por día:

  | Clase | Al día (jornada SP-6b) | Tope | Medido en SP-6b (sin modelo exacto) |
  |---|---|---|---|
  | Cambio diario (`DailyChangeStep`) | 1 | ≤ 25 ms | 14–20 ms (copiar 12 ventanas) |
  | Cambio de turno | 2 | índices ≤ 5 ms + el lote de rutas con su tope | índices 3,2–4,8 ms; rutas 0,6 ms (157–180 si coincide con la crecida) |
  | Frontera de franja | 7 | índices ≤ 5 ms + el lote de rutas con su tope | índices ≤ 4,8 ms; rutas 0,3–270 ms (coinciden con el ocio y la crecida) |
  | Crecida general (≥ 64 sectores) | ≤ 20 por día de crecida, una por lectura de la lámina | ≤ 200 ms a 4 km | 29–180 ms (conectividad 6–15) |

  El cierre del día (fase 3) sigue con su tope de 50 ms de ADR-0002: con el modelo estimado, sus costes diarios midieron 2–4 ms de aristas + 14–65 ms de barro, **por encima de 50 ms en el peor caso** (ver «Riesgos»); el recálculo de aristas exacto (1,5 s) no cabe y por eso no se usa (R9). Los picos del turno y la franja que hoy pasan del tope son los del pico de R1, que se quita en origen.
- **Espera a un campo** (D11): si un campo no ha terminado en su paso fijo, la simulación espera. Es tiempo real perdido, no pasos (el mismo criterio que el atraso del agua), y tampoco cuenta en el p99: `flow_field_delay_steps` se fija con margen medido para que no ocurra (270 pasos con 2 hilos de fondo, R8; ver D11) y SimCli cuenta las veces y los ms.
- **Salidas al pico (decidido por el usuario, 2026-12-07, R1): desfase por colono en el inicio del turno y del ocio + paseo sobre un campo local de la casa.** El pico domina: pasos 1081–1084 del ocio (lotes de 200, 235–274 ms), 844–845 de la vuelta al trabajo (84–91 ms). Las dos salidas cambian especificaciones aprobadas y **ya están propagadas** (2026-12-07, `production/informes/cambios-de-diseno/impacto-2026-12-07-pico-de-rutas-r1.md`):
  - **Desfase por colono:** cada colono empieza su turno y su ocio en un paso propio dentro de una ventana corta, en vez de todos en el paso de la frontera, para que las peticiones lleguen repartidas a la cola. El desfase es función pura del colono y del estado (sin azar global; si usa azar, con propósito propio y semilla inyectada, ADR-0002). `[asumida por el usuario al aprobar (2026-12-07) — desfase fijo por colono (su identificador módulo la ventana) y ventana en `data/` (`shift_stagger_steps`, `leisure_stagger_steps`); su valor, con colonos/trabajo y colonos/ocio]`.
  - **Paseo sobre un campo local de la casa:** el paseo elige su tramo leyendo un campo de coste de radio acotado (`radio_max_m` del ocio) alrededor de la casa, sin pedir una ruta a la cola; como un campo de D11, se construye desde una copia, es usable en un paso fijo y vuelve a pendiente con cualquier cambio en su ventana. `[PREGUNTA: forma del campo local — por casa o por grupo de casas cercanas, cuándo se construye y cuánta memoria; lo fija la historia tras la propagación, con medida]`.
  - **Peticiones de coste de logística:** no se tocan (R1). Su peso en la cola es de ADR-0028.
  - **No adoptadas en R1:** búsquedas reanudables entre pasos (D8 no cambia) y presupuesto solo hasta 5x (quedan en «Alternativas»).
- Mientras espera, el colono se queda donde está o sigue su ruta anterior si el destino no ha cambiado (regla 15).

### D9. Ruta con terreno cambiante (TR-cam-002, TR-terra-006)
`[asumida por el usuario al aprobar (2026-12-07) — filtro por sectores sobre las rutas en curso; sin índice inverso]`
- **Replanifican ya** solo los colonos cuya ruta restante contiene algún paso de la lista «dejan de poder darse» de D3. Se detectan recorriendo los colonos en camino en orden de id: primero un filtro barato (¿algún sector de su ruta restante está en el mapa de bits de sectores tocados?) y, si pasa, la comprobación exacta paso a paso. Su petición entra en la cola (D8).
- **No replanifican** por cambios de coste (barro, sendero, vegetación, vado más lento, camino terminado): cuentan en la siguiente planificación (colonos/transporte, regla 3). La ruta en curso es estado (D10) y no pasa por la caché, así que vaciar la caché (D7) no la toca.
- **Pasos que vuelven a poder darse:** los colonos en estado Inalcanzable se reevalúan con `ZoneOf` (O(1) cada uno); los que ya tienen ruta posible entran en la cola. Los demás colonos no cambian de ruta aunque ahora exista una mejor.
- **Defensa al andar:** antes de dar cada paso, el movimiento comprueba que ese paso se puede dar en la rejilla de rutas. Si no (su replanificación sigue en la cola), el colono se para en la celda anterior. Nunca cruza un muro ni entra en agua profunda por una ruta vieja.
- Un colono sin ningún paso de salida es asunto del rescate de caminos (regla 8), con comando de colocación.

### D10. La ruta del colono y su avance
- **La ruta en curso es estado** de colonos/transporte (hash y guardado): como no se recalcula por cambios de coste, no se puede reconstruir al cargar. Se guarda como **vértices de giro** (nodos), en una tabla propia alineada con la de colonos (ADR-0006 D2); entre dos vértices los nodos son una recta de la vecindad de 8 y se derivan.
- **Avance** (colonos/transporte, F3): en cada paso el colono gasta su tiempo de mundo por los pasos de su ruta con el coste **vigente** de cada paso, escalado por su Velocidad efectiva, su carga y el factor de la intención; el resto se conserva (crédito de tiempo, ADR-0002 D10). El coste que usó la búsqueda no se guarda paso a paso.
- **Tope de coste de la petición** (ocio, regla 29): la petición puede llevar un coste máximo; la búsqueda se corta cuando el menor `f` lo supera y el resultado es «inalcanzable para esta petición». Cubre el límite de alcance del ocio junto con `radio_max_m`, que acota el pasillo.
- **Llegada como dato legible** (lo pide ADR-0028 D1 para TR-trab-005): la intención «ir a» lleva, además del nodo de destino, la **entidad de destino** como (tipo, id), o ninguna si el destino es solo un sitio. Cuando el avance completa la ruta, `settler_transport.step` escribe en una columna propia, alineada con la de colonos (ADR-0006 D2), la **llegada**: entidad de destino, nodo y paso de llegada. La borra el mismo dueño cuando el colono da el primer paso de otra ruta o recibe un comando de colocación. Es **estado** (hash y guardado): decide qué hace el colono después y no se deduce de la posición (dos destinos pueden compartir celda de acceso). Solo la escribe colonos/transporte; los demás la leen: los procesos posteriores a `settler_transport.step` la ven en el mismo paso y los anteriores (`work.assign`, `needs.step`), en el siguiente.
- **Publicación:** vértices de giro con instante del tramo andado en el paso, tope 16 (ADR-0010 P7, sin cambios).
- **Travesías:** una por paso completado hacia un sitio distinto, acumuladas por sitio y publicadas a caminos una vez al día (regla 10).

### D11. Coste de camino y destinos compartidos (TR-nec-003, TR-ctrans-002)
`[asumida por el usuario al aprobar (2026-12-07) — campos de flujo «hacia» y «desde» por destino compartido, con disponibilidad en un paso fijo]` (**la invalidación y la copia de la ventana están decididas por el usuario, 2026-12-06, U2**).
- Un **campo** es un Dijkstra desde un destino sobre una ventana de radio `flow_field_radius` (en `data/`): coste en ms y dirección por celda. Dos por destino («hacia» y «desde») porque el coste depende del sentido. Seguir el campo da la ruta óptima; leerlo da el coste de camino F4 en ≈ 4 ns (medido).
- **Qué destinos llevan campo** lo declara el tipo en `data/` (`shared_destination`): comedores, almacenes y las fuentes de necesidades que ADR-0028 confirme. Memoria medida: 5 MB por campo de 1 km; 60 MB con 12.
- **Disponibilidad determinista.** Un campo se construye fuera del paso (156 ms el de 1 km) en un hilo de trabajo, pero **es usable a partir de un paso fijo** `p + flow_field_delay_steps`, nunca «cuando termine»: si no ha terminado, la simulación lo espera (el mismo patrón que la lámina del agua, ADR-0002 D3; ver D8, «Espera a un campo»). Hasta ese paso se usa la búsqueda normal. El paso `p` de cada campo (pendiente o usable) es estado.
- **`flow_field_delay_steps` = 270 con 2 hilos de fondo para campos (decidido por el usuario, 2026-12-07, R8).** Medido en SP-6b a 50x: con 180 pasos y 2 hilos, 0 esperas en las 3 pasadas; 270 es 180 × 1,5 de margen. Lo que fija el valor es rehacer los 12 campos a la vez tras el cierre del día y tras una lectura de la lámina con crecida (≈ 150–250 ms cada uno), no un campo suelto. El número de hilos de fondo vive en `data/` (`flow_field_worker_threads`) y no cambia ningún resultado (D12). Coste: los campos están pendientes ≈ 760 de 1.440 pasos en un día con crecida y las búsquedas suben ≈ 11 %.
- **Se construye desde una copia.** En el paso `p`, después de `roads.route_grid`, colonos/transporte toma una **copia inmutable de la ventana** de la rejilla de rutas (sus bytes y sus nodos de tablero) tal como quedó en ese paso; el hilo de trabajo solo lee esa copia, nunca la rejilla viva, que se sigue escribiendo en la fase 2 de cada paso. **La copia lleva también la cota** (la pendiente del paso la necesita y no está en los 7 B/celda de D3): 8 B/celda, unos 8 MB por ventana de 1 km. Medido en SP-6b: 1,4–2,3 ms por campo y hasta 11–34 ms cuando salta la recolección de memoria; las 12 del cambio diario, 17 ms (dentro de su tope de frontera); las del camino terminado, 23–28 ms **en un paso normal**. No cumple el ≤ 1 ms propuesto. Por eso **las copias usan búferes reutilizados, sin asignar memoria en el paso**, y, si aun así no caben, se reparten con un tope de copias por paso (el campo sigue pendiente mientras tanto, que es estado). Ninguna de las dos cosas está medida (ver «Riesgos»).
- **Invalidación por cualquier cambio.** En `settler_transport.invalidate`: si alguna celda de la lista «celdas cambiadas» de D3 (transitabilidad **o solo coste**) cae dentro de la ventana, el campo, esté pendiente o usable, **vuelve a pendiente con un paso `p` nuevo y una copia nueva**; la construcción en curso se descarta. En el `DailyChangeStep` vuelven a pendiente **todos**. Mientras un campo está pendiente, todo lo que serviría va por búsqueda.
- **Por qué cargar no cambia la partida:** al terminar la fase 2, un campo vivo (pendiente o usable con paso `p`) no ha visto ningún cambio en su ventana desde `p`; por tanto la ventana de la rejilla reconstruida al cargar es byte a byte la copia de `p`, y el campo reconstruido es el mismo. La única excepción es el cierre del día (fase 3), y en el paso siguiente todos los campos vuelven a pendiente antes de que nadie los lea, se haya cargado o no. Al cargar, los campos usables se reconstruyen antes de seguir y los pendientes conservan su paso.
- **Coste aceptado, medido en SP-6b:** tras cada cierre del día con barro o sendero nuevo y tras cada lectura de la lámina con crecida, los campos tocados se rehacen (≈ 150–250 ms cada uno fuera del paso): 12 por el cierre, 240 por la lámina (20 lecturas × 12) y 12 por el camino terminado en la jornada. Como `flow_field_delay_steps` (270) ≫ `road_sheet_cadence_steps` (15), **ningún campo junto al río es usable mientras dura la crecida** (ya pasaba con 30): todo lo que servirían va por búsqueda. Se acepta (SP-6b, D11 confirmada).
- **Consulta de coste de camino** (colonos/transporte, regla 8), `IPathCost.Query`, **pura de verdad: no encola ni escribe nada.** Devuelve: zonas distintas → infinito; destino con campo usable y origen en su ventana → el coste leído; si no → `NoField` («no se puede leer; hay que pedirlo»).
- **Cota inferior del coste** (lo pide ADR-0028 D2), `IPathCost.LowerBoundMs`, pura y O(1): distancia octil entre los dos nodos (2000 y 2828 mm por paso) por el **coste mínimo teórico por milímetro**. Es la misma función que la heurística de D6. El mínimo por milímetro se calcula **una vez al cargar los datos** y es función solo de ellos: el mejor factor de superficie de `data/` (también los de mods, tableros incluidos) con agua y vegetación en su mejor valor, por el mínimo de `tobler_inv`, entre `v_base`, redondeado hacia abajo. Todo coste que devuelva este ADR, óptimo (campo) o de pasillo, es mayor o igual que la cota. Un nodo de tablero usa la celda sobre la que está. No depende del estado: no entra en el hash.
- **Petición de coste: por comando.** Quien recibe `NoField` y quiere el coste emite el comando **`settler_transport.request_path_cost`** (origen Sistema, ADR-0003) con su identidad de solicitante (tipo, id), una etiqueta suya, origen y destino. Colonos/transporte lo aplica en la fase 1 del paso siguiente y lo mete en su cola (D8). Es la única vía: **ningún otro sistema escribe en la cola** (ADR-0003 D6). `[asumida por el usuario al aprobar (2026-12-07) — nunca una búsqueda síncrona dentro del proceso de otro sistema]`.
- **Respuesta: publicada por su dueño, con el paso de la rejilla.** Cuando el lote resuelve una petición de coste, `settler_transport.step` escribe en su **tabla de respuestas de coste** (estado de colonos/transporte: hash y guardado): solicitante, etiqueta, coste en ms o «inalcanzable», y el `RouteGridStep` (D3) de la rejilla con que se calculó. Las respuestas escritas en el paso j se pueden leer desde ese momento hasta que `settler_transport.step` empieza en el paso j + 1, que las borra: cada proceso tiene **exactamente una ocasión** de leerlas (los posteriores, en j; los anteriores, en j + 1) y quien las quiera conservar las copia a su propio estado. Qué hace el solicitante si la rejilla cambió entre dos respuestas es suyo (ADR-0028 D3).
- **Fuente más cercana** (necesidades, regla 12): entre las fuentes alcanzables (por zona), la de menor coste de camino y, en empate, menor identificador. La estructura espacial «por recurso» de TR-nec-003 son los campos de sus fuentes. Qué fuente queda tras el reparto cuando muchos piden lo mismo es de ADR-0028; las reservas de existencias, de ADR-0015.

### D12. Determinismo y desempates
`[asumida por el usuario al aprobar (2026-12-07) — clave (f, identificador de nodo) y orden fijo de vecinos]`
- **Montículo con clave (f, id de nodo)**; vecinos en orden fijo; un nodo solo cambia de padre con mejora estricta de `g`. Es lo medido en SP-6 y cumple «empates por identificador de celda» (colonos/transporte, regla 13). La ruta queda definida por el algoritmo, no por una propiedad declarativa.
- En un campo, a igual coste gana el vecino de menor id.
- **En el A\* del grafo de regiones (pasillo, D6) se desempata por la celda semilla de cada región** (su menor índice de nodo), nunca por el identificador de región, que depende del historial de ediciones: tras guardar y cargar las regiones se renumeran y el pasillo cambiaría. Condición nueva hallada en SP-6b (criterio 3); con ella, mismo hash en los 5 cortes de guardar y cargar.
- **Cuatro reglas que hacen que guardar y cargar no cambie la partida:**
  1. la caché devuelve exactamente lo que devolvería la búsqueda, porque se vacía con cualquier cambio de la rejilla (D7);
  2. el presupuesto cuenta cada petición igual, acierte en la caché o no (D8);
  3. qué mecanismo sirve una petición (campo o búsqueda) depende solo del estado, nunca de cuándo acabó un hilo (D11);
  4. un campo vivo es siempre el que saldría de la rejilla vigente: se construye desde una copia y cualquier cambio en su ventana lo devuelve a pendiente (D11).
- Sin azar. Sin `float`. Ningún `Dictionary` se recorre: la caché solo se consulta por clave.
- **Reservas de camino:** `[asumida por el usuario al aprobar (2026-12-07) — ninguna]`. Sin congestión en el MVP (decisión del usuario, 2026-11-30), los colonos comparten celda y no se reserva ni celda ni instante. Es lo que permite que la ruta no dependa del colono, y con ello la caché y los campos. Las reservas de existencias, plazas y puestos son de ADR-0015.

### Diagrama
```
fase 1   comandos: intención «ir a», colocación, obras, terreno,
            │      settler_transport.request_path_cost → cola (estado)
            │ TerrainChangeSet, entidades, bandas de agua, estado de tramos
fase 2   roads.route_grid · rejilla de rutas ──► pasos cerrados · pasos abiertos · celdas cambiadas
            │  (derivado)                              │
            │                                          ▼
            │                              sectores → regiones → zonas ── ZoneOf O(1)
         settler_transport.invalidate: vaciar caché · campos de la ventana a pendiente (copia nueva)
            │                          · rutas cortadas → cola · Inalcanzables
         work.assign → needs.step ──► IPathCost: Query (campo | NoField) · LowerBoundMs
            │                          (NoField → emiten el comando de petición de coste)
         settler_transport.step
            ├─ 1 cola (estado) ─ lote: secuencial (zona, campo, caché, duplicados, tope por número)
            │                          paralelo  (pasillo y A* en pasillo, un buscador por hilo)
            │                          secuencial (caché, ruta al colono, respuestas de coste)
            └─ 2 avance: tiempo del paso por la ruta (estado) → llegada (columna), travesías
         logistics.trips ──► lee respuestas de coste y llegada
         roads.rescue (último)
fase 3   roads.daily: costes diarios → DailyChangeStep = paso siguiente (invalidación total)
fase 7   publicación: vértices de giro con instante (ADR-0010)
```

### Interfaces
Internas de `Simulation`; nada es API de `ModApi` en esta versión (un mod actúa con comandos y lee lo publicado, ADR-0021). Nombres orientativos; los fija la historia.

```csharp
// Owned by roads. Read-only for everyone else.
public interface IPassability
{
    bool CanStep(NodeId from, NodeId to);
    int StepCostMs(NodeId from, NodeId to);          // reference settler, directional
    ZoneId ZoneOf(NodeId node);                      // ZoneId.None if not walkable
    bool IsMainland(ZoneId zone);
    ReadOnlySpan<Step> StepsClosedThisStep { get; }  // ordered by node index
    ReadOnlySpan<Step> StepsOpenedThisStep { get; }
    ReadOnlySpan<NodeId> NodesChangedThisStep { get; } // any byte: passability or cost only
    long RouteGridStep { get; }                      // last step in which any byte changed (state)
    long DailyChangeStep { get; }                    // step after the last day close that changed costs (state)
}

// Owned by settler transport. Both members are pure: they never enqueue or write.
public interface IPathCost
{
    // Infinite when zones differ; a cost when a usable field covers the pair; otherwise NoField.
    PathCostResult Query(NodeId from, NodeId to);

    // Octile distance times the least cost per millimetre derived from loaded data.
    // Never greater than any cost this system returns.
    long LowerBoundMs(NodeId from, NodeId to);
}

// The only way another system asks for a searched cost (command id: settler_transport.request_path_cost).
public readonly record struct RequestPathCost(EntityRef Requester, int Tag, NodeId From, NodeId To);

// Written by settler transport; readable until its next step starts.
public readonly record struct PathCostAnswer(
    EntityRef Requester, int Tag, long CostMs, bool Unreachable, long RouteGridStep);

public readonly record struct RouteRequest(
    SettlerId Settler, NodeId From, NodeId To, int MaxCostMs, long EnqueuedStep);

// Column owned by settler transport, aligned with the settler table.
public readonly record struct Arrival(EntityRef Target, NodeId Node, long ArrivedStep);

public readonly record struct NodeId(int Value);     // cell index, or cell count + deck node index
public readonly record struct ZoneId(int Value);     // least site index of the zone
```

### Pautas de implementación
- **Debe:** todo el código de rutas, conectividad y movimiento vivir en `Simulation`, sin Godot.
- **Debe:** comprobarse la zona (`ZoneOf`) antes de toda búsqueda y de toda consulta de coste.
- **Debe:** el coste del paso calcularse en enteros (ms de mundo), con `tobler_inv` construida con `DetMath.Exp`.
- **Debe:** la caché, la rejilla de rutas, la conectividad y los campos tener su test «reconstruido = incremental» y quedar fuera del hash y del guardado.
- **Debe:** la cola (rutas y peticiones de coste), la ruta en curso de cada colono, la llegada, las respuestas de coste, el estado Inalcanzable, el paso `p` de cada campo, `RouteGridStep` y `DailyChangeStep` entrar en el hash y en el guardado.
- **Debe:** la invalidación (`settler_transport.invalidate`) correr después de `roads.route_grid` y antes de todo proceso que lea un campo.
- **Debe:** el lote de rutas resolverse en tres fases (secuencial, paralelo, secuencial) con bloques de tamaño fijo.
- **Debe:** vaciarse la caché y volver a pendiente los campos de la ventana con cualquier cambio de un byte de la rejilla de rutas, también de solo coste y en el cierre del día.
- **Debe:** construirse cada campo desde una copia inmutable de su ventana (con la cota, 8 B/celda) tomada en el paso de la petición, en búferes reutilizados.
- **Debe:** desempatarse el A* del grafo de regiones por la celda semilla de cada región, no por su identificador.
- **Debe:** la cota inferior ser función solo de los datos cargados y no superar nunca un coste devuelto (test de propiedades con datos aleatorios).
- **Debe:** los parámetros (`routes_max_per_step`, `flow_field_radius`, `flow_field_delay_steps`, `flow_field_worker_threads`, `route_corridor_dilation`) vivir en `data/`.
- **No debe nunca:** depender un resultado o un instante de si una entrada estaba en la caché o de cuándo terminó un hilo.
- **No debe nunca:** lanzarse una búsqueda síncrona desde el proceso de otro sistema; se pide con el comando `settler_transport.request_path_cost`.
- **No debe nunca:** escribir otro sistema en la cola, en la llegada ni en las respuestas de coste de colonos/transporte; `IPathCost` no escribe nada.
- **No debe nunca:** leer el hilo que construye un campo la rejilla de rutas viva.
- **No debe nunca:** interrumpirse una búsqueda para reanudarla en otro paso.
- **No debe nunca:** reutilizarse un trozo de una ruta en caché como ruta de otro par.
- **No debe nunca:** recorrerse un `Dictionary` o un `HashSet` de rutas, zonas o campos.
- **No debe nunca:** dar un colono un paso sin comprobar que se puede dar en la rejilla de rutas vigente.

## Alternativas consideradas
Por punto abierto. La primera de cada uno es la recomendada, ya descrita en «Decisión».

### Algoritmo de ruta (D6)
- **1. A\* en pasillo de sectores + campos (recomendada).** 4 ms/km, lineal con la distancia; mediana de exceso ≤ 2,3 %. Contra: máximo de exceso del 13–36 % con el pasillo de SP-6; con costes por sentido y dilatación 2, 20–23 % (SP-6b), dentro de la tolerancia del 25 % (R2).
- **1b. Costes de región exactos por sentido** (A* por arista). El mejor máximo medido (20,2 %). Descartada con medida (R9): 1,5 s a 4 km y 5,6 s a 8 km por cierre del día con barro; 0,3–1,3 s por lectura de la lámina con crecida.
- **2. A\* sin jerarquía + caché + campos.** Óptimo y más simple (cumple la regla 3 al pie de la letra). Contra: 39 ms de mediana a 1 km y 168 ms a 2 km; p99 por paso de 34 ms con 24 hilos. No cabe.
- **3. HPA\* completo con costes precalculados entre entradas, por sentido.** Acotaría el exceso. Contra: cada cambio de barro, sendero o camino recalcula aristas (el modelo exacto de SP-6b, de coste parecido, no cabe). Descartada por el usuario (R2, 2026-12-07).
- **4. Sectores de 32.** Ediciones y crecida más baratas (7 ms frente a 27 a 4 km). Contra: pasillos más anchos, sin medir en rutas; deja de coincidir con el trozo de ADR-0008.
- **5. JPS.** Descartada con medida: exige coste uniforme; del 4 al 54 % de sus rutas cruzan un muro o un paso prohibido.
- **6. Navegación de Godot (`AStarGrid2D`, `NavigationServer3D`).** Descartada por premisa (`Simulation` no referencia Godot) y, verificado con Context7, por modelo: peso por punto y coste en `float`, sin muros en caras; el servidor de navegación sincroniza los cambios con el fotograma de física, no con el paso de mundo.

### Caché y reutilización (D7)
- **1. Par de celdas, vaciado completo con cualquier cambio (recomendada; el cuándo, decidido en U2).** Trivialmente correcta. Medida en SP-6b: 29 % de aciertos, 22 vaciados al día, 0 diferencias.
- **2. Invalidación por sectores:** solo caen las rutas que pasan por un sector tocado. Más aciertos tras una obra pequeña. Contra: una ruta que no pasa por el sector puede dejar de ser la mejor (se abre un atajo o baja un coste), así que para ser exacta hay que vaciar igual cuando un paso **se abre** o se abarata; sin medir.
- **Invalidación solo por transitabilidad** (lo que decía este borrador antes de la revisión): más aciertos. Descartada (B2): tras un cambio de coste a mitad del día, una entrada ya no es lo que daría la búsqueda, y guardar y cargar cambia la partida.
- **Guardar el paso de construcción de cada entrada y reconstruir con la rejilla de entonces** (U2 b): exige guardar rejillas pasadas. No viable.
- **Aplazar todos los cambios de coste al cierre del día** (U2 c): cambia `logistica/caminos` y deja colonos andando a la velocidad vieja sobre un vado crecido.
- **3. Reutilizar subrutas.** Más aciertos. Contra: rompe la regla «la caché no cambia el resultado» en los empates; descartada.
- **4. Sin caché, solo campos.** Menos piezas. Contra: pierde el 29 % de aciertos medido en SP-6b (acarreos repetidos entre los mismos pares).

### Conectividad (D5)
- **1. Sectores de 16 con regiones y zonas (recomendada).** Medida: 1,7–3,8 ms al partir la tierra firme.
- **2. Reetiquetar la rejilla entera por evento.** Simple. Contra: 204 ms a 4 km y 911 ms a 8 km.
- **3. Conjuntos disjuntos sobre celdas.** Unir es barato. Contra: no sabe partir; cada corte reetiqueta todo.
- **Edición masiva — repartida en varios pasos** en vez de entera: cabe en 4 ms por paso. Contra: pasos con zonas falsas y más estado intermedio que probar.
- **Vecindad para avisos — de 4** en vez de 8: inundaciones que se tocan en diagonal serían dos avisos. Contra: no coincide con la vecindad de los pasos.

### Presupuesto por paso (D8)
- **1. Solo tope por número (lo que dice la regla 15) + salidas de R1 (recomendada).** Sin parámetro nuevo; la cola no diverge (sin tope por trabajo, espera ≤ 7 pasos en SP-6b). Contra: sin las salidas de R1, p99 de 35–55 ms; con ellas, sin medir.
- **2. Tope por trabajo nominal + tope por número** (la recomendada de este borrador hasta SP-6b). Refutada con medida: con cualquier tope (8 a 128 sectores) la cola diverge y el p99 no baja de 2,8 ms; calcular el pasillo de todo el lote cuesta 5,7 ms p99. Variante con trabajo O(1) (cota inferior entre una constante): fase secuencial 0,005 ms, pero la cola diverge igual (5.345–8.955 pendientes) y no cargar entero a aciertos y duplicados choca con la regla 2 de D12.
- **3. Búsquedas que se reanudan** en el paso siguiente (la 8a literal de SP-6). Aprovecha el presupuesto al nodo. Contra: los frentes abiertos serían estado que guardar (decenas de MB), o guardar y cargar cambiaría la partida. No adoptada (R1: D8 no cambia).
- **4. Desfase por colono** en turno y ocio. Quita el pico en origen. Contra: cambia colonos/trabajo y colonos/ocio (aprobadas; O8 dice que todos deciden en el paso en que entran). **Adoptada (R1, 2026-12-07)**, como propuesta de cambio.
- **5. Paseo sobre un campo local de la casa**, sin búsqueda. Quita el mayor consumidor. Contra: cambia colonos/ocio (F3 elige un sitio y pide una ruta). **Adoptada (R1, 2026-12-07)**, como propuesta de cambio.
- **6. Presupuesto solo hasta 5x.** No toca el diseño. Contra: a 50x se pierde tiempo real en cada pico (regla 11 de tiempo); revisa P9. No adoptada (R1).
- **7. Menos peticiones de coste de logística** (rondas más pequeñas o elegir porteador solo con la cota). Contra: cambia logística, regla 7. No adoptada (R1: no se tocan); ver ADR-0028.

### Ruta con terreno cambiante (D9)
- **1. Filtro por sectores sobre las rutas en curso (recomendada).** Sin estructura extra; coste O(colonos en camino) solo en los pasos con cambios.
- **2. Índice inverso sector → colonos.** Consulta directa. Contra: se actualiza con cada ruta y cada avance; más estado derivado que probar.
- **3. Replanificar a todos con cualquier cambio.** Trivial. Contra: 1.000 búsquedas por cada obra terminada.
- **4. No replanificar; el colono se para al topar.** Mínimo. Contra: contradice la regla 3 (se recalcula cuando un paso de la ruta deja de ser transitable) y se ve mal.

### Desempate (D12)
- **1. (f, id de nodo) (recomendada), y celda semilla en el grafo de regiones.** Medida, hash idéntico con 1, 8 y 24 hilos (SP-6) y con 1–24 hilos, dos procesos y 5 cortes de guardar y cargar (SP-6b).
- **2. (f, h, id):** prefiere el nodo más cercano al destino, menos expansiones en llano. Contra: sin medir; cambia las rutas respecto a SP-6.
- **3. Ruta canónica declarativa** (la menor en orden lexicográfico de nodos entre las de igual coste). Independiente del algoritmo. Contra: más cara y sin beneficio mientras haya una sola implementación.

### Reservas de camino (D12)
- **1. Ninguna (recomendada).** Coherente con «sin congestión en el MVP».
- **2. Capacidad por paso o por tramo** (congestión). Más realista con cientos de colonos en un camino estrecho. Contra: la ruta pasa a depender del colono y del instante; invalida la caché y los campos; contradice una decisión del usuario.

### Dos superficies (D4)
- **1. Capa dispersa de nodos de tablero (recomendada).** Mismo A*, mismos sectores, travesías por sitio.
- **2. La pasarela como un único paso especial entre sus extremos.** Menos nodos. Contra: arista entre regiones que no son vecinas (el pasillo tiene un hueco), y la posición dentro necesita igualmente un caso propio.

### Tobler (D2)
- **1. Tabla derivada con `DetMath.Exp` (recomendada).** Una lectura por paso; sin dato nuevo.
- **2. `DetMath.Exp` en cada paso.** Sin tabla. Contra: ≈ 8 ns por arista en el bucle más caliente.
- **3. Curva en `data/`.** Un mod podría cambiarla. Contra: la especificación la da como fórmula con constantes universales.

## Consecuencias
### Positivas
- «No hay ruta», zona de un sitio, tierra firme y borde de isla salen de una sola estructura, en O(1); desbloquea ADR-0022 D4 y D5 y TR-ocio-003.
- La asignación (ADR-0028) puede comparar candidatos por coste de camino sin lanzar búsquedas: campo, cota inferior y petición por comando.
- La cola, la llegada y las respuestas de coste solo las escribe su dueño: no hay escrituras entre sistemas fuera de comando.
- Guardar y cargar no cambia la partida aunque todo lo derivado se reconstruya.
- El guardado solo crece en la cola y las rutas en curso.
- Sin dependencias nuevas ni API del motor.

### Negativas (costes aceptados)
- Ruta casi óptima, no óptima, fuera de los campos (hasta un 25 % más lenta en algún par; mediana ≤ 5 %): pide una nota en una especificación aprobada.
- La dilatación 2 del pasillo casi duplica el coste de cada búsqueda larga.
- El pico se quita cambiando dos especificaciones aprobadas (R1): turno y ocio dejan de empezar para todos en el mismo paso, y el paseo deja de pedir ruta.
- Un acierto de caché ahorra CPU pero no espera en la cola (regla 2 de D12).
- Los campos cuestan 5 MB por destino y un retraso fijo de 270 pasos (4,5 h de mundo) antes de servir; con crecida, los del río no sirven.
- Una crecida general cuesta un paso de frontera de hasta 200 ms a 4 km (29–180 ms medidos), hasta 20 al día de crecida.
- La caché se vacía y los campos tocados se rehacen con cada cambio de coste, no solo de transitabilidad: menos aciertos y más búsquedas en días de obra, de barro y de crecida.
- Una petición de coste tarda un paso más (el del comando) que la de un colono.
- Dos procesos más en la lista dorada de ADR-0002 D4.
- Cuatro mecanismos (pasillo, campos, caché, cola) con sus cuatro tests de equivalencia.

## Riesgos
- **Las salidas de R1 están sin medir** y el p99 de rutas sin ellas es 35–55 ms, frente a 3 ms → el criterio 4 se mide con R1 aplicado (primera historia de rutas o una medida corta sobre el prototipo de SP-6b) antes de cerrar el reparto. Si no basta, quedan las alternativas 3, 6 y 7 de D8, todas con decisión del usuario.
- La propagación de R1 a colonos/trabajo y colonos/ocio (aplicada el 2026-12-07) no cambió la forma del desfase ni del paseo; las franjas de servicio de comida no se desfasan → se mide con el criterio 4.
- La dilatación 2 sube el p99 de las rutas largas (55 frente a 35 ms en la jornada sin R1) → se mide con R1; si pesa, dilatación 1 con el modelo estimado y una tolerancia revisada (máximo medido 31 %), con decisión del usuario.
- El cierre del día con barro midió hasta 65 ms (14–65 ms de barro), por encima de los 50 ms de ADR-0002 → medir en la historia de `roads.daily`; salida: repartir el barro en el cierre o subir su tope (decisión del usuario, nota en ADR-0002).
- Las copias de ventana dentro de un paso normal (camino terminado: 23–28 ms; recolección de memoria: hasta 34 ms) → búferes reutilizados y tope de copias por paso (D11); sin medir.
- La regla de D7 (vaciar con cambios de solo coste) no la probó una jornada sensible → test con un cambio de solo coste que altere una ruta repetida (pendiente de SP-6b).
- Las cifras son de una máquina de 24 hilos, referencia provisional (R3) → repetir los criterios 3 a 5 y los pasos de frontera en otro equipo cuando exista.
- El número de destinos con campo crece con la colonia y supera la memoria → tope de memoria en los criterios; radio menor o menos tipos declarados.
- Un campo que no termina a tiempo detiene la simulación un instante → `flow_field_delay_steps` = 270 con 2 hilos (R8), 1,5 veces el menor retraso sin esperas medido; contador en SimCli. En un equipo con menos núcleos, revisar con la medida.
- Con crecida, los campos junto al agua se reinician en cada lectura de la lámina y no llegan a servir; la caché se vacía cada pocos pasos. Medido: 13.728 peticiones al día van por búsqueda porque su campo está pendiente. Aceptado (D11).
- Las peticiones de coste de la asignación compiten con las rutas de los colonos en la cola (15.350 al día, el 57 % del número de peticiones de ruta) → van detrás a igual paso de entrada (D8); sin tope por trabajo esperan ≤ 7 pasos en la cola. R1 no las toca; su número es de ADR-0028.
- El filtro de D9 con muchas rutas largas y cambios frecuentes del agua → medir en el soak con crecidas.
- Dos superficies sin medir ni prototipar → primera historia con test de propiedades (nadie pasa del tablero al suelo de debajo).
- El bit `OnDeck` cambia la posición publicada → nota en ADR-0010 (Propagaciones).

## Rendimiento
- **CPU por paso:** objetivo provisional p99 ≤ 3 ms de rutas con 1.000 colonos, dentro del reparto provisional 3 + 0,5 + 0,5 de los 4 ms de ADR-0002 P9, válido solo con las salidas de R1 (pendiente de decisión definitiva) y en el portátil de referencia provisional (R3). Los pasos de frontera y la espera a un campo van aparte, con los topes de R9 (D8). Medido en SP-6b sin las salidas de R1: p99 35–55 ms con 4 hilos (154 ms con 1; no escala más allá de 4 hilos porque domina el pico del ocio). Conectividad por edición: 0,2–3,8 ms; crecida general: 29–180 ms.
- **Memoria:** ≈ 96 MB a 4 km y ≈ 197 MB a 8 km (rejilla de rutas, sectores, 12 campos, caché), más 7–13 MB por buscador. SP-6b: rejilla 28 MB, sectores 7,5 MB, campos 12 × 5 MB, copias en vuelo hasta 12 × 8 MB y caché ≤ 6.624 entradas a 4 km; a 8 km, 112 + 30 MB.
- **Carga:** construir sectores 101 ms a 4 km y 396 ms a 8 km; campos, 150–250 ms cada uno en paralelo.
- **Guardado:** cola y rutas en curso, del orden de 200 B por colono en camino; la llegada (≈ 24 B por colono), las respuestas de coste del paso y tres números (`RouteGridStep`, `DailyChangeStep` y el paso de cada campo).

## Determinismo y mods
- Determinismo: D12. Alcance del hash: igual entre equipos (todo es entero), salvo lo que dependa del agua (bandas), que hereda el alcance de ADR-0001.
- Mods: no ven la rejilla de rutas ni la cola. Un mod que añade un tipo de superficie o de edificio lo hace por datos (factores, `shared_destination`). Una lectura de coste de camino o de zona por `ModApi` queda para una versión posterior de la API.

## Migración
No hay código de rutas en `src/`. El prototipo `prototypes/spike-rutas/` no pasa a `src/`: se reescribe con TDD.

## Criterios de validación
1. Tests de propiedades del paso: ningún paso cruza una cara con muro; la diagonal existe si y solo si las cuatro caras de la esquina están libres; la diagonal junto a una celda ocupada sin muro existe (G1); transitabilidad simétrica.
2. «Reconstruido = incremental» para rejilla de rutas, regiones, zonas (con su etiqueta canónica) y campos, tras secuencias aleatorias de ediciones con semilla inyectada.
3. Jornada de SP-6 con 1.000 colonos: mismo hash con 1 y N hilos. **Cumplido en SP-6b** (1–24 hilos, dos procesos, y a 50x con esperas a los campos), en el portátil de referencia provisional (R3); se repite si cambia el equipo de referencia.
4. Misma jornada con las salidas de R1 aplicadas y el presupuesto de D8: p99 de rutas ≤ 3 ms por paso (reparto provisional) y espera máxima ≤ 10 pasos, sin que la cola crezca de un día al siguiente. **Sin medir con R1**; sin R1 falla (SP-6b).
5. Exceso de coste frente a A* sin pasillo: mediana ≤ 5 % y **máximo ≤ 25 %** (R2) en las clases de 100 m a 5 km. Medido en SP-6b con el modelo estimado y dilatación 2: máximo 23,2 %, mediana ≤ 2,9 %.
6. Guardar, cargar y seguir da el mismo hash a las 24:00 que sin guardar (caché vacía y campos reconstruidos al cargar), con el corte en cada uno de estos puntos: a mitad de un pico; en el paso siguiente a un cambio de solo coste (cambio de banda vadeable, camino terminado) con un campo usable sobre la celda; en el paso del cierre del día con barro; con un campo pendiente; con peticiones de coste en la cola y respuestas sin leer. **Cumplido en SP-6b** (5 cortes; 0 diferencias en rejilla, campos y 6.985 aciertos). Falta una jornada en que un cambio de solo coste altere una ruta repetida (control negativo sensible).
6b. Pasos de frontera dentro de los topes de R9: cambio diario ≤ 25 ms; turno y franja, índices ≤ 5 ms; crecida general ≤ 200 ms a 4 km y como mucho una por lectura de la lámina. Medido en SP-6b sin R1: cumplen el cambio diario y la crecida (modelo estimado); turno y franja, sí los índices; las rutas de esos pasos, no (el pico de R1).
6c. Con `flow_field_delay_steps` = 270 y 2 hilos de fondo, 0 esperas a campos en la jornada a 50x (SP-6b: 0 con 180).
7. Partir la tierra firme ≤ 4 ms a 8 km; «no hay ruta» sin ninguna expansión.
8. Memoria de rutas ≤ 256 MB a 8 km.
9. Ningún colono pasa del tablero al suelo de debajo ni al revés; uno que cruza una pasarela que se corta termina de cruzar.
10. /soak-test con crecidas: sin deriva del coste por paso ni de la memoria.
11. Cota inferior: en mapas y datos aleatorios (con superficies de mod y tableros), `LowerBoundMs(a, b)` ≤ coste devuelto por campo y por búsqueda para todo par alcanzable.
12. Ningún sistema distinto de colonos/transporte escribe en la cola, la llegada o las respuestas de coste (test de arquitectura sobre el dueño del estado, ADR-0003 D6); una petición de coste emitida en k se responde como pronto en k + 1.

## Propagaciones
Para la sesión principal, al aprobar:
- **ADR-0002 (aprobado; nota posterior, no se toca aquí):** dos filas nuevas en la lista dorada de D4 (`roads.route_grid` y `settler_transport.invalidate`, con las aristas de la tabla de D3); el reparto provisional de los 4 ms (3 + 0,5 + 0,5, válido con R1, pendiente de decisión definitiva); los topes de los pasos de frontera (R9: cambio diario ≤ 25 ms; turno y franja, índices ≤ 5 ms; crecida general ≤ 200 ms a 4 km, una por lectura de la lámina); el portátil como equipo de referencia provisional (R3, P9 sigue abierta); y el riesgo del cierre del día con barro (hasta 65 ms frente a 50).
- **`colonos/trabajo` y `colonos/ocio` (aprobadas) — R1 ya propagado (2026-12-07):**
  - colonos/trabajo: el inicio del turno se desfasa por colono dentro de una ventana corta (`shift_stagger_steps`), en vez de que todos decidan en el paso de la frontera;
  - colonos/ocio: el inicio del ocio se desfasa igual (`leisure_stagger_steps`; cambia O8: «todos deciden en el paso en que entran»), y el paseo elige su tramo sobre un campo local de la casa en vez de pedir una ruta (cambia F3).
- **`rendimiento.md`:** cifras de SP-6b, reparto provisional y topes de frontera.
- **ADR-0003:** registrar el comando `settler_transport.request_path_cost` (origen Sistema). No cambia ninguna decisión.
- **Registro TR:** TR-cam-001, 002, 003, 005, 007, TR-ctrans-001, 002, 003, TR-ocio-002, 003, TR-nec-003 → resueltos por ADR-0014 (TR-nec-003: el reparto, a ADR-0028); TR-cam-008 → resuelto; TR-terra-006 ya figura resuelto. TR-trab-005: el dato (llegada) aquí, su uso en ADR-0028.
- **`colonos/transporte`:** regla 3 («menor tiempo» → ruta casi óptima con exceso máximo ≤ 25 %, R2); regla 15 sin segundo tope (el tope por trabajo se retira); pregunta 9 (valor de `rutas_max_por_paso`).
- **`logistica/caminos`:** «Pendiente de arquitectura», Rutas y «Huella de isla y etiqueta de zona» → resueltos aquí; posición con bit de tablero.
- **`interfaz/avisos` y ADR-0022:** nota posterior: D4 y D5 ya pueden implementarse; vecindad geométrica de 8.
- **ADR-0010:** nota posterior: el marco del colono lleva el bit de superficie para que la vista tome la altura del tablero (lo usa ADR-0018 D11; requisito TR-render-004 propuesto); y la copia por paso lleva la lista de islas vivas con su huella, copiada solo cuando cambia (D5; lo usa ADR-0018 D6).
- **`colonos/transporte`, intención «ir a»:** lleva la entidad de destino (tipo, id) además del sitio (D10).
- **ADR-0016:** nota posterior: D10 confirmada, con G1.
- **ADR-0004:** nota posterior: Tobler por tabla derivada.
- **Glosario de identificadores:** `routes_max_per_step`, `flow_field_radius`, `flow_field_delay_steps`, `flow_field_worker_threads`, `route_corridor_dilation`, `shift_stagger_steps`, `leisure_stagger_steps` (estos dos, si la propagación de R1 los confirma), `shared_destination`, `max_walkable_slope`, `min_clearance`, `road_sheet_cadence_steps`, los procesos `roads.route_grid` y `settler_transport.invalidate` y el comando `settler_transport.request_path_cost`.
- **`vision-general.md`, `capas.md`, `rendimiento.md`:** estado de la fila 13 y cifras de SP-6 y SP-6b; en `capas.md`, las columnas nuevas de colonos/transporte (llegada, respuestas de coste) y los dos números de caminos.

## Revisión previa (sin subagentes, por las reglas de la sesión)
- **Lente de Godot y C#:** no se usa ninguna API del motor; la alternativa de navegación de Godot se contrastó con Context7 y se descarta. Estructuras `unmanaged` y arrays, coherentes con ADR-0006. Riesgo anotado: presión de memoria de los buscadores por hilo.
- **Lente de arquitectura:** cubre los trece TR encargados (TR-nec-003 sin el reparto, que va a ADR-0028). No contradice ningún ADR aprobado; pide cinco notas posteriores. Veredicto propio: **CONCERNS** (D7, D8 y D11 sin medir con las reglas de D12; exceso del pasillo sin cerrar). No sustituye a `/architecture-review`.
- **Sincronía con las especificaciones:** dos diferencias que hay que resolver con `/propagate-design-change` si se aceptan las recomendadas: (1) «ruta de menor tiempo» frente a ruta casi óptima (D6); (2) un solo tope `rutas_max_por_paso` frente a dos topes (D8). Los identificadores de parámetros están en inglés (ADR-0026) y las especificaciones los citan aún en español: el glosario los empareja.
- **Revisión independiente (2026-12-06, CONCERNS para este ADR):** corregidos B2 (invalidación por cualquier cambio, copia de la ventana, proceso de invalidación antes de los consumidores), I3.1 a I3.3 (cota inferior, llegada, peticiones de coste por comando y respuestas publicadas), I5 (tabla de procesos e identificadores en inglés) y las dos precisiones del trabajo nominal. I1 queda con el reparto provisional de U3. Sigue sin medir: D7, D8 y D11 (SP-6b).
- **Corrección del 2026-12-07 (SP-6b y ronda 11):** D7 y D11 medidos y confirmados; D5 y D12 con el desempate por celda semilla; D6 con la tolerancia del 25 % (R2); D8 sin tope por trabajo y con las salidas de R1; topes de frontera (R9). Veredicto propio: **CONCERNS** (criterio 4 sin medir con R1; reparto definitivo pendiente; cierre del día con barro por encima de 50 ms en el peor caso).

## Recomendación
SP-6b está hecho (2026-12-07). Aprobar junto con ADR-0015 y ADR-0028 (R1 ya propagado): D1 a D5, D7, D9, D10, D11 y D12 están medidos o decididos; D6 con la tolerancia del 25 % (R2) y el modelo estimado con dilatación 2; D8 con solo el tope por número y las salidas de R1. El criterio 4 queda como condición de la primera historia de rutas (medir con R1 antes de cerrar el reparto definitivo).

## Decisión del usuario
**2026-12-07: aprobado** («Aprobar los seis»: ADR-0014, 0015, 0017, 0018, 0019 y 0028). Al aprobar, el usuario asume las recomendadas aplicadas. Decidido además:
- **2026-12-05, G1:** la diagonal junto a una celda ocupada sin muro se permite (D2).
- **2026-12-06, U2:** cualquier cambio de la rejilla de rutas invalida lo afectado (caché entera; campos de la ventana) y el campo se construye desde una copia (D3, D7, D11).
- **2026-12-06, U3:** reparto provisional 2 + 1 + 1 ms dentro de los 4 ms de ADR-0002 P9 y tope propio para los pasos de frontera, crecida general incluida (D5, D8); el definitivo, tras SP-6b.
- **2026-12-06:** SP-6b antes de aprobar este ADR.
- **2026-12-06, U5:** la parte de ADR-0015 que depende de este ADR pasa a ADR-0028.
- **2026-12-07, R1:** salidas al pico: desfase por colono en turno y ocio + paseo sobre un campo local de la casa (propuesta de cambio a colonos/trabajo y colonos/ocio); D8 sin búsquedas reanudables; las peticiones de coste de logística no se tocan.
- **2026-12-07, R2:** tolerancia máxima del pasillo 25 %; sin HPA* por sentido.
- **2026-12-07, R3:** equipo de referencia provisional: el portátil; presupuestos provisionales.
- **2026-12-07, R8:** 2 hilos de fondo para campos y `flow_field_delay_steps` = 270.
- **2026-12-07, R9:** topes de los pasos de frontera, como propuestas provisionales; sin modelo exacto de aristas.
- **2026-12-07, R11:** reparto 3 + 0,5 + 0,5 de los 4 ms fijado como provisional.
- **2026-12-07, R12:** mediana del exceso de ruta ≤ 5 %.

## Preguntas abiertas
Lo que sigue sin resolver tras la aprobación, cada cosa con su disparador. Los números remiten a «Preguntas resueltas».

- `[PREGUNTA]` **Criterio 4 con R1 aplicado y reparto de los 4 ms** (8; provisional por R11). Disparador: primera historia de rutas; si el criterio 4 falla, se reabre el reparto.
- `[PREGUNTA]` **Franjas de servicio de comida sin cubrir por R1:** todos salen a comer en el mismo paso. Disparador: la medida del criterio 4.
- `[PREGUNTA]` **Modelo de arista estimado con dilatación 2** (2b; asumido al aprobar, con margen corto: 23,2 % frente a 25 % y casi el doble de coste por búsqueda larga). Disparador: primera historia de rutas (criterios 4 y 5).
- `[PREGUNTA]` **Cierre del día con barro** (25): hasta 65 ms medidos frente al tope de 50 ms de ADR-0002. Disparador: historia de `roads.daily` (medir antes de repartir el barro o subir el tope).
- `[PREGUNTA]` **Equipo de referencia definitivo** (23; ADR-0002 P9). Disparador: cuando haya un segundo equipo en el que medir.

## Preguntas resueltas
Decididas por el usuario o asumidas al aprobar (2026-12-07); se conservan con sus alternativas, la elegida primero. Las que reaparecen arriba siguen pendientes solo en lo que allí se dice.

1. `[asumida por el usuario al aprobar (2026-12-07)]` **Algoritmo de ruta (D6).** A* entero en pasillo de sectores + campos / A* sin jerarquía (óptimo, no cabe) / HPA* con costes precalculados (sin medir) / sectores de 32 (sin medir en rutas).
2. **Tolerancia de la ruta (D6). Decidido por el usuario, 2026-12-07 (R2):** ruta casi óptima con máximo ≤ 25 % (mediana ≤ 5 %), sin HPA* por sentido; nota en colonos/transporte, regla 3.
   - 2b. `[asumida por el usuario al aprobar (2026-12-07)]` **Modelo de arista y dilatación del pasillo (D6).** Estimado por sentido con dilatación 2 (único sin modelo exacto que cumple el 25 %: 23,2 %) / modelo de SP-6 con dilatación 2 (25,6 %, falla por poco) / dilatación 1, más barata (máximo 31–36 %, no cumple).
3. `[asumida por el usuario al aprobar (2026-12-07)]` **Caché y reutilización (D7).** Par de celdas con vaciado completo y sin subrutas / invalidación por sectores (no es exacta con cambios de coste) / sin caché. **Cuándo se vacía: decidido por el usuario, 2026-12-06 (U2):** con cualquier cambio de la rejilla de rutas.
4. `[asumida por el usuario al aprobar (2026-12-07)]` **Conectividad por componentes (D5).** Sectores de 16 con regiones y zona = menor índice de sitio / reetiquetar la rejilla entera / conjuntos disjuntos sobre celdas.
5. **Edición masiva de conectividad (D5). Decidido por el usuario, 2026-12-06 (U3):** entera en su paso, que es un paso de frontera con tope propio y número máximo por día. **Cifra decidida el 2026-12-07 (R9), provisional:** ≤ 200 ms a 4 km, una por lectura de la lámina.
6. `[asumida por el usuario al aprobar (2026-12-07)]` **Vecindad para avisos y borde de isla (D5).** Geométrica de 8 / de 4.
7. `[asumida por el usuario al aprobar (2026-12-07)]` **Presupuesto por paso (D8).** Solo el tope por número, con las salidas de R1 / tope por trabajo nominal (refutado en SP-6b: la cola diverge) / trabajo O(1) (la cola diverge igual). Las búsquedas reanudables quedan fuera (R1).
8. **Objetivo de rutas (D8).** El p99 ≤ 2 ms de U3 (2026-12-06) no se cumple (SP-6b). **Decidido por el usuario, 2026-12-07 (R11):** reparto provisional 3 + 0,5 + 0,5 que propone SP-6b, válido solo con R1, a medir con la primera historia de rutas. `[asumida por el usuario al aprobar (2026-12-07)]` Espera máxima en la cola: ≤ 10 pasos / otro valor (medido sin tope: ≤ 7).
9. **Pico del ocio (D8). Decidido por el usuario, 2026-12-07 (R1):** desfase por colono en turno y ocio + paseo sobre un campo local de la casa. Propagado a colonos/trabajo y colonos/ocio el 2026-12-07.
   - 9b. `[asumida por el usuario al aprobar (2026-12-07)]` **Forma del desfase.** Fijo por colono (id módulo la ventana) con la ventana en `data/` / sorteado con semilla y propósito propio.
   - 9c. **Forma del campo local de la casa.** Por casa o por grupo de casas, cuándo se construye y su memoria. **Cerrada (2026-12-20, admin) por R25** (`production/informes/decisiones-2026-12-07.md`): se quitan los campos de casa y el colono elige su ocio entre los sitios cercanos a su puesto.
10. `[asumida por el usuario al aprobar (2026-12-07)]` **Ruta con terreno cambiante (D9).** Filtro por sectores sobre las rutas en curso, defensa al andar / índice inverso sector → colonos / replanificar a todos.
11. `[asumida por el usuario al aprobar (2026-12-07)]` **Desempate determinista (D12).** (f, id de nodo) con orden fijo de vecinos / (f, h, id) / ruta canónica declarativa.
12. `[asumida por el usuario al aprobar (2026-12-07)]` **Reservas de camino (D12).** Ninguna (sin congestión en el MVP) / capacidad por paso o tramo (invalida caché y campos).
13. `[asumida por el usuario al aprobar (2026-12-07)]` **Dos superficies (D4).** Capa dispersa de nodos de tablero y bit `OnDeck` en la posición / pasarela como un único paso especial.
14. `[asumida por el usuario al aprobar (2026-12-07)]` **Destinos compartidos y coste de camino (D11).** Campos «hacia» y «desde» con disponibilidad en un paso fijo, y coste pedido por comando a la cola donde no hay campo / búsqueda síncrona al pedir el coste / sin campos. **Invalidación de los campos y copia de la ventana: decidido por el usuario, 2026-12-06 (U2).**
15. `[asumida por el usuario al aprobar (2026-12-07)]` **De dónde sale cada factor del paso (D2).** Superficie, agua y vegetación de la celda de destino; pendiente de las dos celdas con la longitud real / media de las dos celdas.
16. `[asumida por el usuario al aprobar (2026-12-07)]` **Tobler (D2).** Tabla derivada con `DetMath.Exp` / `DetMath.Exp` en cada paso / curva en `data/`.
17. `[asumida por el usuario al aprobar (2026-12-07)]` **Código compartido (D1).** Espacio de nombres `Simulation.Routing` usado por caminos y colonos/transporte / todo dentro de colonos/transporte.
18. Cerrada (decisión del usuario, 2026-12-05, G1): la diagonal junto a una celda ocupada sin muro se permite.
19. `[asumida por el usuario al aprobar (2026-12-07)]` **Cambios diarios de coste (D3, D11).** En el paso siguiente al cierre del día vuelven a pendiente todos los campos (un número de estado, sin lista) / solo los de las ventanas tocadas (exige guardar la lista de celdas cambiadas del cierre).
20. `[asumida por el usuario al aprobar (2026-12-07)]` **Orden de la cola con peticiones de coste (D8).** (paso de entrada, ordinal del tipo de solicitante, id, etiqueta), con los colonos primero / cola aparte con su propio tope.
21. `[asumida por el usuario al aprobar (2026-12-07)]` **Vida de una respuesta de coste (D11).** Hasta el siguiente `settler_transport.step` (una ocasión de lectura por proceso) / hasta que el solicitante la retire por comando.
22. **Hilos de fondo y retraso de los campos (D11). Decidido por el usuario, 2026-12-07 (R8):** 2 hilos, `flow_field_delay_steps` = 270.
23. **Equipo de referencia. Decidido por el usuario, 2026-12-07 (R3), provisional:** el portátil. El equipo definitivo sigue abierto (ver «Preguntas abiertas»).
24. `[asumida por el usuario al aprobar (2026-12-07)]` **Copia de la ventana (D11).** Búferes reutilizados y, si no basta, tope de copias por paso / aceptar las copias del camino terminado (23–28 ms) como paso de frontera.
25. **Cierre del día con barro (D8):** midió hasta 65 ms frente al tope de 50 ms de ADR-0002. Repartir el barro / subir el tope / medir antes en la historia de `roads.daily`. Sigue abierta (ver «Preguntas abiertas»).

## Notas posteriores
- **2026-12-07 (admin; `revision-arquitectura-2026-12-07.md`, H3, H4, H5, H9, M2 y M4, y decisiones del usuario R17 y R20; no cambia ninguna decisión D# ni el texto anterior).**
  1. **H3 — la clave de la cola de rutas empieza por la clase de petición (D8).** La clave de D8 no es total: ADR-0028 D4 pone como solicitante de una petición de coste de necesidades **al colono**, así que una ruta y una petición de coste del mismo colono entradas en el mismo paso coinciden en todo salvo en la etiqueta, que la ruta no lleva; y esas peticiones de coste se mezclan con las rutas, contra la regla «las rutas van antes». Se lee: **(paso de entrada, clase de petición —ruta = 0, coste = 1—, ordinal del tipo de solicitante, id, etiqueta)**. El orden decide quién entra en el lote, así que **afecta al hash**: la primera historia de la cola lo prueba con un colono que tiene las dos a la vez.
  2. **H4 y R17 — campo local de la casa, sin medir a escala (D8, D11; pregunta 9c).** El reparto 3 + 0,5 + 0,5 se sostiene sobre el campo local, y las cifras que lo acompañan se calibraron con **12 campos**: `flow_field_delay_steps` = 270 (R8), cambio diario ≤ 25 ms (R9, copiar 12 ventanas) y memoria ≤ 256 MB a 8 km (criterio 8). Con un campo por casa habrá cientos y ninguna está medida así. Además, cualquier cambio en la ventana de una casa deja su campo pendiente 270 pasos: una obra terminada después de las 13:30 devuelve a la cola el pico del ocio de las 18:00, y con crecida las casas junto al río no tienen campo en todo el día (`colonos/ocio`, regla 10.5). **Decidido por el usuario (R17): un spike corto, SP-6c, a escala de 1.000 colonos, lo mide antes de la primera historia de rutas; si falla, se reabre el reparto de los 4 ms.** La pregunta 9c se amplía con esas cuatro cifras (las tres de arriba y el pico del ocio) y su disparador pasa a ser SP-6c. Requisito nuevo en el registro: **TR-ocio-009** `[PREGUNTA: aplicada la recomendada de la revisión — alta]`, `parcial`.
  3. **H5 — criterios dados por cumplidos con otra configuración.** La configuración adoptada es el modelo de arista **estimado** con dilatación 2 (D6). La jornada de SP-6b se midió con el modelo **exacto** y dilatación 2 (`-Modo exact -Dilate 2`).
     - **Criterios 3 y 6:** donde dicen «Cumplido en SP-6b» se lee «medido con el modelo exacto; **sin repetir con el estimado**». Repetir el hash con 1 y N hilos y los 5 cortes de guardar y cargar con el estimado es condición de la primera historia de rutas.
     - **«Rendimiento» y D8, p99 de 35–55 ms:** 55 ms es del exacto con dilatación 2; 35, con dilatación 1; 52, del modelo de SP-6. La ficha **no da** la cifra del paso normal con el modelo adoptado.
     - **Criterio 5:** las clases de 100 m a 2 km sí se midieron con el estimado y dilatación 2 (máximo 23,2 %); la de **5 km no** se midió con dilatación 2.
  4. **H9 y R20 — presupuesto y equipo.**
     - **CPU mínima provisional (R20):** 6 núcleos / 12 hilos de hace unos 4 años (nivel Ryzen 5 3600 / i5-10400). Nada se ha medido en ese nivel: el p99 se juzgó con 4 hilos de trabajo y 2 de fondo en un equipo de 24 hilos lógicos.
     - **Memoria de rutas a 8 km (criterio 8, ≤ 256 MB):** la revisión suma ≈ **326–350 MB** con 4 hilos (rejilla 112 + sectores 30 + campos 60 + copias en vuelo hasta 96 + buscadores 7–13 por hilo), antes de los campos locales; los «≈ 197 MB» de «Rendimiento» no cuentan las copias en vuelo ni los buscadores. **R20:** la memoria de rutas se limita a mapas de 4 km hasta medirla a 8 km, o se sube el tope con una nota. Hasta entonces el criterio 8 **no está cumplido ni comprobado**.
     - **`routes_max_per_step` sigue sin valor** (el spike usó 200); es el único tope de la cola.
     - **Pasos de frontera:** con la salida desfasada de R1, el cambio de turno y el del ocio ya no son un paso sino una ventana (`shift_stagger_steps`, `leisure_stagger_steps`). Qué pasos de esa ventana son de frontera **está por redefinir**; hasta entonces, el p99 «normal» del criterio 4 no está bien delimitado.
     - **Copias de ventana en un paso normal** (23–28 ms tras un camino terminado): sin tope ni medida; la pregunta 24 figura como resuelta en la forma, no en la cifra. Disparador: la medida del criterio 4.
  5. **M2 — `flow_field_worker_threads` es configuración del anfitrión, no de `data/`.** D11 y «Pautas de implementación» lo sitúan en `data/`, pero ADR-0002 D6 dice que el número de hilos de trabajo es configuración del anfitrión: no cambia ningún resultado, y en `data/` entraría en el contenido que registra un guardado y un mod podría tocarlo. Se lee como configuración del anfitrión. El valor de R8 (2 hilos) y todo lo demás de D11 no cambian.
  6. **M4 — cifras copiadas con desvío.** D11: «pendientes ≈ 760 de 1.440 pasos» y «las búsquedas suben ≈ 11 %» son las medidas con un retraso de **180** pasos, no de 270; con 270 serán más (sin medir). «Riesgos», preguntas abiertas, pregunta 25 y «Propagaciones»: el cierre del día con barro llega a **69 ms** (2–4 ms de aristas + 14–65 de barro), no a 65.
- **2026-12-07 (admin; decisión del usuario R23; no cambia ninguna decisión D# ni el texto anterior).** Resuelve el punto «Pasos de frontera» de la nota anterior (D8): con la salida desfasada de R1, la **ventana entera de desfase (15 pasos)** del turno y del ocio es de frontera, con **tope de 5 ms de índices** y el lote de rutas con su tope; el p99 «normal» del criterio 4 se mide sin esos pasos. Los **mods tienen 0,1 ms** dentro del 0,5 «resto» y el reparto sigue en 4 ms (nota de la misma fecha en ADR-0002).
- **2026-12-07 (admin; SP-6c y decisiones del usuario R25, R26 y R27, `production/informes/decisiones-2026-12-07.md`; no cambia ninguna decisión D# ni el texto anterior).**
  1. **SP-6c, resultado negativo** (`docs/30-investigacion/spike-rutas-c.md`; portátil i7-13700HX, referencia provisional R3, sin repetir en el equipo de referencia). Jornada de SP-6b con el pasillo adoptado (estimado, dilatación 2), el desfase de R1 y un campo «desde» de 250 m por casa (350 casas). **Cumple:** criterio 3 (mismo hash con 1, 4 y 16 hilos, en dos procesos y a 50x), criterio 6 (5 cortes; 0 diferencias en los campos reconstruidos; con la advertencia de que en el modo de un campo el hash no es sensible a él) y la crecida general (42–138 ms ≤ 200). **No cumple:** criterio 4 (p99 de rutas 60–67 ms con 4 hilos, frente a 3; 53 ms solo con el desfase), cambio diario (31–36 ms > 25), criterio 6c con 270 pasos y 2 hilos (1–47 esperas al día) y criterio 8 (314–330 MB a 8 km). El pico es el **primer tramo del ocio**, que sale del puesto y que ningún campo de casa sirve. Responde la pregunta 9c: un campo por casa no sostiene el reparto.
  2. **R25 — elección cercana en lugar del campo local de la casa.** Sustituye la segunda salida de R1 (D8, «Salidas al pico», alternativa 5, pregunta 9 y «Propagaciones»): el colono elige su ocio entre los sitios a distancia aceptable de **donde está** (su puesto), no de su casa (`colonos/ocio`, regla 10.1), y cada tramo pide su ruta a la cola. **Se quitan los campos de casa** y con ellos la pregunta 9c, abierta hasta hoy. El **desfase por colono de R1 se mantiene**. **R8 no cambia** para los campos de destino compartido: 2 hilos de fondo y `flow_field_delay_steps` = 270 (SP-6c midió ≈ 120–130 pasos de latencia con solo esos 12 campos). El radio y el número de candidatos son parámetros de `data/`, pendientes de SP-6d.
  3. **R27 — cambio diario.** Búferes reutilizados y **copia de las ventanas repartida en varios pasos**; el **tope de 25 ms** del cambio diario (R9) se mantiene. Los 31–36 ms medidos eran con 12 + 350 ventanas; sin campos de casa, SP-6c dio 13,6 ms. El reparto de las copias no está medido; debe seguir siendo determinista (D11).
  4. **R26 — el reparto 3 + 0,5 + 0,5 queda reabierto** hasta el spike **SP-6d** (pico del ocio con elección cercana y rutas acotadas; R ∈ {100, 200, 400 m}, N ∈ {1, 4, 16}), anterior a las historias de rutas. Si falla, se estudia otra salida (frontera, búsquedas reanudables —que D8 hoy no admite— o campos por puesto).
  5. **Estado honesto.** **El criterio 4 sigue sin cumplir** y no hay medida de R25. Además, SP-6c cuenta como «normales» los pasos 1082–1094, que la nota de R23 declara de frontera; con esa definición el p99 no está calculado, y el lote de rutas de la ventana sigue sin tope aprobado (`routes_max_per_step` sin valor). SP-6d debe declarar qué definición usa. El criterio 8 tampoco está comprobado: los 204 MB a 8 km sin campos de casa de SP-6c no cuentan las copias en vuelo ni los buscadores (R20).
- **2026-12-07 (admin; SP-6d y decisiones del usuario R28 a R34, `production/informes/decisiones-2026-12-07.md`; no cambia ninguna decisión D# ni el texto anterior).**
  1. **SP-6d, resultado parcial** (`docs/30-investigacion/spike-rutas-d.md`; portátil i7-13700HX, referencia provisional R3, sin repetir en el equipo de referencia). Jornada de SP-6c sin campos de casa (R25), con R1, pasillo adoptado calculado solo en la fase 2, las ventanas de desfase como frontera (R23) y 4 hilos de lote. **Cumple:** el pico del ocio (ventana 1080–1094 ≤ 7,7 ms con los N ≤ 4 puntos más cercanos; búsqueda de ocio 0,04 ms p50; 0 rechazos), índices + elección 0,20–0,21 ms ≤ 0,5, criterio 3 (`2A6470654CB6A08E` con 1, 4 y 16 hilos y en dos procesos), espera ≤ 5 pasos y cola vacía. **No cumple:** el p99 de rutas en pasos normales es 37–40 ms (11,4 ms en un día sin cambios; 33 ms con 500 colonos), por búsquedas de ≈ 1 km que ningún campo sirve. Ninguna es del ocio.
  2. **R28, R29 y R32 — elección del ocio.** Solo el ocio general de adultos: los **4** puntos de paseo más cercanos a su posición al empezar el paseo (índice por trozo, ADR-0015 D1), con el radio solo como tope. La **pregunta 9** (pico del ocio) se da por resuelta con R25.
  3. **R33 — `leisure_stagger_steps` se retira**; `shift_stagger_steps` se mantiene. Corrige las notas anteriores (R23, R25): ya no hay ventana de desfase del ocio, y el desfase de R1 que se mantiene es solo el del turno.
  4. **R31 y R34 — pasos de frontera con tope propio.** Estos pasos salen del p99 «normal» del criterio 4 y cada tipo de búsqueda tiene un tope **provisional**, en `data/` (`route_boundary_step_budget_ms`), nunca en código:

     | Tipo de paso | Clave | Medido en SP-6d | Tope |
     |---|---|---|---|
     | Comedor de las 13:00 con crecida | `canteen_during_flood` | 139–197 ms | 200 ms |
     | Tráfico durante la crecida | `flood_traffic` | 38–48 ms | 60 ms |
     | Camino terminado | `road_completed` | 60 ms | 80 ms |
     | Porteadores | `haulers` | 11,4 ms (p99 de un día sin cambios) | 20 ms |

     Es un presupuesto que se **comprueba al medir**: no corta ni aplaza búsquedas (D8 no cambia) y no entra en las reglas de la simulación. Los topes generales de R9 se mantienen (25 ms el cambio diario, 200 ms la crecida general). Se fijan definitivos cuando haya hardware objetivo.
  5. **Estado del criterio 4: «tope propio provisional», no cumplido en sentido estricto.** El reparto 3 + 0,5 + 0,5 (R11) sigue sin cerrar. Quedan fuera de los topes o por encima de ellos, según la misma ficha: el paso 780 (frontera de franja) midió 220 ms; con 500 colonos el comedor llegó a 213 ms; los pasos de porteadores de un día sin cambios llegan a 12–22 ms; y la ventana de vuelta al trabajo con crecida (840–854, frontera por R23) mide 79–121 ms por paso sin tope de rutas en ms. `[PREGUNTA]` ¿Esos cuatro casos necesitan tope propio o mayor? Cómo se reconoce en la medida el tipo de cada paso lo fija la primera historia de rutas.
- **2026-12-07 (admin; corrección de recuento aprobada por el usuario; no cambia ninguna decisión D#).** La lista dorada de ADR-0002 D4 tenía 32 procesos, no 31: en la tabla de procesos de D3, las dos filas nuevas la llevan **de 32 a 33** y **de 33 a 34**. Se corrigen esas cifras.
- **2027-01-01 (decisión del usuario; no cambia ninguna decisión D#).** Los caminos pasan a la capa de Funcionalidad, por encima de la terraformación, porque le encargan sus obras (`docs/20-arquitectura/capas.md`). Donde este ADR sitúa en «Núcleo» la parte de caminos se lee así; el reparto de dueños y las dependencias de las rutas no cambian.
