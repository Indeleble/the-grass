---
titulo: ADR-0014 — Rutas, conectividad y desplazamiento de colonos
sistema: transversal
estado: borrador
fecha: 2026-12-06
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/capas.md, docs/20-arquitectura/rendimiento.md, docs/20-arquitectura/glosario-de-identificadores.md, docs/30-investigacion/spike-rutas.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/10-sistemas/colonos/transporte/especificacion.md, docs/10-sistemas/colonos/ocio/especificacion.md, docs/10-sistemas/colonos/necesidades/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/interfaz/avisos/especificacion.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0016-geometria-compartida.md, docs/40-decisiones/adr-0022-avisos.md, docs/40-decisiones/adr-0026-identificadores-en-ingles.md, production/informes/decisiones-2026-12-05.md]
sustituye:
---

# ADR-0014 — Rutas, conectividad y desplazamiento de colonos

Sesión sin usuario delante (`sesion/adr-0014`): donde la skill pide confirmación se ha escrito la opción recomendada, marcada `[PREGUNTA: aplicada la recomendada …]` y repetida en «Preguntas abiertas». **Nada de lo marcado está decidido**: lo decide el usuario al aprobar.

## Resumen
Todo lo que mueve a un colono (necesidades, trabajo, acarreo, ocio) necesita rutas de menor tiempo sobre una rejilla de 4 a 16 millones de celdas con coste por sentido, saber en O(1) si hay ruta, y hacerlo dentro del presupuesto del paso con 1.000 colonos y con resultado idéntico con 1 y N hilos y tras guardar y cargar. Se propone, en `Simulation` y sin Godot: una rejilla de rutas derivada con coste entero por paso y sentido, conectividad por sectores de 16 × 16 con regiones y zonas, A* entero dentro de un pasillo de sectores, campos de flujo para los destinos compartidos, caché por par de celdas que nunca cambia un resultado, y una cola determinista con presupuesto por paso.

## Fecha de la decisión
Pendiente (borrador del 2026-12-06).

## Última verificación
2026-12-06: contrastado con los ADR 0002, 0003, 0004, 0006, 0008, 0010, 0012, 0016 y 0022 aprobados, con el spike SP-6 (PARCIAL, 2026-12-03) y con la decisión G1 del usuario del 2026-12-05. La navegación de Godot 4.7 (alternativa descartada) se contrastó con Context7.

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
| TR-nec-003 | Fuente más cercana y reparto: estructura espacial por recurso | D11: coste de camino por campo; alcanzabilidad por zona. El reparto y las reservas de existencias son de ADR-0015 |
| TR-terra-006 (rutas) | Invalidación de rutas al cambiar un tramo | D3 y D9: el `TerrainChangeSet` actualiza la rejilla de rutas y la conectividad; D9 decide quién replanifica |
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
| Qué probar antes de dar por buena la decisión | Los criterios 3 a 6: nada de D7, D8 (presupuesto por trabajo) ni D11 está medido en SP-6 con las reglas de determinismo de D12 |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0002 (fases, orden de procesos, hilos, hash, crédito de tiempo), ADR-0003 (comandos e intenciones), ADR-0004 (enteros, `DetMath`), ADR-0006 (tabla de colonos, columnas adjuntas), ADR-0007 (parámetros), ADR-0008 (celda, caras, trozos, `TerrainChangeSet`, `ITerrainReader`), ADR-0010 (recorrido publicado, bandas del agua), ADR-0012 (qué se guarda), ADR-0016 (red y primitivas del paso, D10), ADR-0026 (identificadores). Todos aprobados |
| Permite | ADR-0015 (asignación a escala: usa el coste de camino y la alcanzabilidad de D11), ADR-0022 D4 y D5 (dejan de esperar), ADR-0017 (dibujo del colono sobre tablero) |
| Bloquea | Las historias de rutas, conectividad, movimiento de colonos, islas y destinos inalcanzables; la historia de las primitivas del paso de la épica `geometria-compartida`; D4 y D5 de avisos |
| Nota de orden | No espera a ningún spike para escribirse. D7, D8 y D11 piden una segunda medida (criterios 3 a 6) que puede hacerse como primera historia o como segunda iteración de SP-6 |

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
- Presupuesto P9 de ADR-0002: paso normal p99 ≤ 4 ms con 1.000 colonos sin contar el agua; a 50x un paso dura 8,3 ms reales.
- Lo derivable no entra en el hash ni en el guardado y lleva su test «reconstruido = incremental» (ADR-0002 D11, ADR-0012).
- Especificaciones aprobadas: ruta de menor tiempo F2, sin congestión en el MVP, una intención vigente por colono, cola de rutas con tope en `data/` y orden «primero las que ya esperaban; entre iguales, por identificador de colono» (colonos/transporte, reglas 3, 4 y 15); zona conectada, tierra firme, isla y rescate (caminos, regla 8).
- **Decisión del usuario ya tomada (2026-12-05, G1):** una diagonal junto a una celda ocupada sin muro **sí** se permite.

### Spike
[`spike-rutas.md`](../30-investigacion/spike-rutas.md) (SP-6), **PARCIAL**, una sola máquina de 24 hilos que no es el equipo de referencia.
- **Cumple:** determinismo (mismo hash con 1, 8 y 24 hilos); conectividad (partir la tierra firme en 1,7 ms a 4 km y 3,8 ms a 8 km; «no hay ruta» en 15–180 ns); memoria (≈ 96 MB a 4 km y ≈ 197 MB a 8 km).
- **No cumple:** el coste por paso en los picos (p99 de 50–80 ms con un hilo y 4,8–7,8 ms con 24, frente a 2 ms) y el exceso máximo de coste del pasillo de sectores (hasta el 36 % en algún par; la mediana, ≤ 2,3 %).
- **Descartadas con medida:** JPS (del 4 al 54 % de rutas inválidas) y A* sin jerarquía (39 ms de mediana a 1 km).
- **Sin medir:** presupuesto por trabajo, invalidación de la caché por sectores, reetiquetado incremental, sectores de 32 en rutas, dos superficies bajo un tablero y el movimiento real.

## Decisión
Doce decisiones. Las que llevan `[PREGUNTA]` presentan la recomendada; sus alternativas están en «Alternativas consideradas».

### D1. Reparto: quién es dueño de qué
- **Caminos** (`roads`) es dueño del **suelo que se pisa**: la rejilla de rutas (D3), la capa de tableros (D4) y la conectividad (D5). Publica el coste por paso y sentido, la transitabilidad, la zona de un sitio y la lista de pasos que cambian.
- **Colonos/transporte** es dueño de **quién lo pisa**: la búsqueda (D6), la caché (D7), los campos (D11), la cola (D8), la ruta de cada colono y su avance (D10).
- Es el reparto que ya dice `capas.md` (filas de caminos y de colonos/transporte). No se crea ningún sistema nuevo: son dos módulos dentro de los dos que existen.
- `[PREGUNTA: aplicada la recomendada — un espacio de nombres propio `Simulation.Routing` para el código compartido (búsqueda, montículo, campos), usado por los dos dueños; el estado sigue siendo de cada dueño]`.

### D2. El paso: vecindad, transitabilidad y coste (TR-cam-001, TR-cam-008)
- **Vecindad de 8.** Paso ortogonal de 2000 mm y diagonal de 2828 mm. **Confirma ADR-0016 D10:** un muro es una cara y corta el paso que la cruza; un paso en diagonal existe solo si las cuatro caras que tocan la esquina están libres de muro.
- **G1 (decisión del usuario, 2026-12-05):** una diagonal junto a una celda ocupada **sin muro** (agua profunda, edificio, acopio) **se permite**. La diagonal solo la restringen las caras con muro.
- **Un paso no se puede dar** si: la celda de destino está ocupada (edificio, acopio) o es intransitable por su banda de agua; una cara con muro o pared de roca lo corta; la pendiente pasa de `max_walkable_slope` y las dos celdas no son del mismo camino construido ni de tramos unidos por un nodo; o el destino es una celda bajo un tablero sin `min_clearance` (D4). Todo lo demás se puede pisar: la ruta va campo a través cuando le sale más barato.
- **La transitabilidad es simétrica** por construcción (el límite de pendiente usa |s|; muros y ocupación no tienen sentido). El coste no lo es.
- **Coste del paso, en ms enteros de mundo y por sentido:** `L_mm × slowness[destino] × tobler_inv[pendiente ‰] / v_base`, con división entera de redondeo fijo (ADR-0004).
  - `slowness` (Q10) = 1024 / (f_superficie × f_agua × f_veg) de la **celda de destino**. `[PREGUNTA: aplicada la recomendada — los factores de superficie, agua y vegetación se leen de la celda de destino; la pendiente, de las dos celdas con la longitud real del paso (2000 o 2828 mm)]` (es el modelo medido en SP-6).
  - La cota de cada celda es la de la superficie por la que se camina: camino o tablero si lo hay, terreno si no (caminos, regla 8).
  - **Tobler por tabla derivada.** `tobler_inv` es una tabla de 2.001 entradas (pendiente en ‰, de −1000 a 1000) construida al cargar con `DetMath.Exp`; los coeficientes 3,5 y 0,05 son constantes universales (caminos, F1). `[PREGUNTA: aplicada la recomendada — tabla derivada en memoria con `DetMath.Exp`, no una curva en `data/`]` (ADR-0004 dejó la elección a este ADR).
- El coste se calcula con el colono de referencia: la ruta no depende de quién camina (colonos/transporte, regla 3). La Velocidad efectiva, la carga y el factor de la intención se aplican al andar (D10), no al buscar.

### D3. Rejilla de rutas: derivada, de caminos
- 7 bytes por celda: `slowness` Q10 en los dos estados que cambian a diario (seco y con barro), muros por cara (este y sur), bit de camino construido, ocupación y banda de agua. 28 MB a 4 km y 112 MB a 8 km.
- **Es derivable:** no entra en el hash ni en el guardado; se reconstruye al cargar desde la rejilla del terreno, la red de caminos, las entidades y las bandas de agua, con su test «reconstruido = incremental».
- **Se actualiza en un proceso de la fase 2 de caminos**, después de `agua.publicacion` y antes de trabajo, necesidades y colonos/transporte, a partir de: el `TerrainChangeSet` del paso (ADR-0008 D7), las altas y bajas de entidades con huella, la lista de sitios que cambian de banda de agua (ADR-0010 P8, cada `cadencia_lamina_caminos_pasos`) y los cambios de estado de los tramos (pasarela Cortada).
- Ese proceso produce dos listas, en orden de índice de celda: **pasos que dejan de poder darse** y **pasos que vuelven a poder darse**. Son la única entrada de D5, D7 y D9.
- Los cambios que solo tocan el coste (barro, sendero, vegetación, que son diarios) se aplican en el cierre del día y no producen esas listas.

### D4. Dos superficies bajo un tablero (TR-cam-005)
`[PREGUNTA: aplicada la recomendada — tablero como capa dispersa de nodos]`
- Cada celda del tablero de una pasarela es un **nodo de tablero**, en una capa dispersa aparte del suelo. Identificador de nodo: `número de celdas + índice de nodo de tablero`, con los tableros en orden de id de tramo y sus celdas en orden de avance; así el desempate por identificador sigue siendo total.
- Un nodo de tablero solo tiene pasos a los nodos de tablero contiguos de su tramo y, en los dos **extremos**, al suelo. No hay paso entre el tablero y el suelo de debajo.
- La celda de suelo bajo un tablero sigue siendo un nodo de suelo normal si quedan `min_clearance` o más; si no, es una pared para quien va por el suelo. Los pilares no cuentan.
- La posición del colono (celda + fracción) gana un bit de superficie (`OnDeck`). Estado del tramo Cortado: nadie entra; quien está dentro conserva el factor de agua con que entró (caminos, regla 8).
- Para los sectores (D5), los nodos de tablero de un sector forman sus propias regiones: la conectividad y el pasillo los tratan sin caso especial.

### D5. Conectividad por sectores y zonas (TR-cam-003, TR-cam-007, TR-ocio-003, ADR-0022 D4 y D5)
`[PREGUNTA: aplicada la recomendada — sectores de 16 × 16 con regiones, grafo de regiones y zona por componente]`
- **Sector** = el trozo de 16 × 16 de ADR-0008. Dentro de cada sector, sus **regiones** (conjuntos de nodos unidos por pasos que se pueden dar sin salir del sector); entre regiones de sectores vecinos, una arista si hay algún paso entre ellas; cada componente del grafo de regiones es una **zona conectada** (la de caminos, regla 8).
- **Etiqueta canónica:** el identificador de una zona es el **menor índice de sitio** que contiene. No depende del historial de ediciones, que es lo que exige el test «reconstruido = incremental». Como dice caminos, el índice no identifica una isla a lo largo del tiempo: solo distingue zonas en un mismo paso.
- **`ZoneOf(sitio)` en O(1):** región local del sitio (1 byte por celda) → zona de la región. Un sitio que no se puede pisar no tiene zona.
- **«No hay ruta»** = zonas distintas. Se comprueba **antes de toda búsqueda**, también en la consulta de coste (D11). No hay caché negativa.
- **Tierra firme:** cada zona lleva su número de sitios; la tierra firme es la mayor y, en empate, la de menor identificador (caminos, regla 8).
- **Actualización:** con las listas de D3, se rehacen las regiones de los sectores tocados y se reetiqueta el grafo. Partir la tierra firme: 1,7 ms a 4 km y 3,8 ms a 8 km (medido). Añadir pasos une zonas por conjuntos disjuntos; solo quitar una arista o partir una región obliga a reetiquetar (sin medir).
- **Edición masiva** (una crecida que cambia de banda cientos de sectores a la vez: 20–30 ms medidos): `[PREGUNTA: aplicada la recomendada — se aplica entera en el paso en que ocurre, con su propio presupuesto, fuera de los 4 ms]`. Repartirla en varios pasos dejaría pasos con zonas falsas (búsquedas que recorren un componente entero o rutas por el agua). Es el mismo criterio que el cierre del día (ADR-0002 D6, P1), y ocurre como mucho en una lectura de la lámina de cada 15 pasos.
- **Vecindad de sitios para avisos (ADR-0022 D5) y borde de una isla (caminos, regla 8):** `[PREGUNTA: aplicada la recomendada — la vecindad geométrica de 8, sin mirar muros ni transitabilidad, recorrida en orden de índice de sitio]`. Los sitios Inundados no se pueden pisar, así que la vecindad «de pasos» no sirve para unir inundaciones.
- **Huella de una isla (ADR-0022 D4):** caminos la calcula cuando la isla aparece, recorriendo las regiones de su zona, y la guarda como tramos por fila; la entrega en el `End`. Coste proporcional al tamaño de la isla, una vez por isla.
- La conectividad es derivable: fuera del hash y del guardado. Lo que es estado (islas vivas, huellas, avisos dados) es de caminos y de avisos, como ya dicen sus especificaciones.

### D6. Algoritmo de ruta (TR-cam-001, TR-ctrans-002)
`[PREGUNTA: aplicada la recomendada — A* entero dentro de un pasillo de sectores, con campos de flujo para los destinos compartidos (D11)]`
- **A\* entero** sobre los nodos de D2 y D4, con heurística octil por el coste mínimo teórico por milímetro (admisible y consistente), sin reabrir nodos cerrados y con los nodos de búsqueda en páginas de 16 × 16 pedidas según se tocan, un buscador por hilo de trabajo.
- **Pasillo:** para rutas de dos sectores o más, primero A* sobre el grafo de regiones y después A* de celdas restringido a los sectores del pasillo, dilatado 1. Rutas más cortas: A* sin pasillo.
- **Exceso de coste: punto sin cerrar.** El pasillo medido en SP-6 da una mediana ≤ 2,3 % sobre el óptimo, pero un máximo del 13 al 36 %. La especificación aprobada dice «la ruta de menor tiempo» (colonos/transporte, regla 3). `[PREGUNTA: aplicada la recomendada — aceptar una ruta casi óptima con tolerancia en los criterios (mediana ≤ 5 %, máximo ≤ 15 %) y mejorar el pasillo con costes de región por sentido antes de dar la decisión por buena; exige una nota en colonos/transporte, regla 3, por `/propagate-design-change`]`. Si el pasillo mejorado no cumple el máximo, se ensancha o se cae en la alternativa 2.
- Las rutas servidas por un campo (D11) son óptimas dentro del radio del campo.

### D7. Caché y reutilización (TR-ctrans-001, TR-ctrans-002)
`[PREGUNTA: aplicada la recomendada — caché por par de celdas, vaciada entera con cada cambio]`
- Clave: (nodo de origen, nodo de destino). Valor: coste y vértices de giro. Sirve a cualquier colono porque la ruta no depende de él. 63 % de aciertos y 1,5 MB al día en SP-6.
- **Se vacía entera** cuando D3 publica algún paso que cambia de transitabilidad y en el cierre del día (cuando cambian los costes por barro, sendero y vegetación). Así una entrada es siempre exactamente lo que devolvería una búsqueda nueva.
- **Regla dura (D12): la caché no cambia ningún resultado ni ningún instante.** Un acierto devuelve la misma ruta que la búsqueda y consume el mismo presupuesto nominal (D8). Por eso puede estar fuera del hash y del guardado y empezar vacía tras cargar.
- **No se reutilizan trozos de otras rutas** (la subruta X→B de una ruta A→B): con costes iguales puede no ser la que daría la búsqueda desde X, y el resultado dependería de qué había en la caché.
- Duplicados dentro del mismo lote: se resuelven una vez (fase secuencial de D8).

### D8. Cola y presupuesto por paso (TR-ctrans-001, TR-ocio-002)
- **Cola de peticiones**, estado de colonos/transporte (entra en el hash y en el guardado): colono, origen, destino, tope de coste, paso de entrada. **Orden: paso de entrada y, entre iguales, id de colono** (colonos/transporte, regla 15, sin cambios). La prioridad entre motivos ya la resuelve la intención vigente (regla 2); la cola no reordena por motivo.
- **Lote del paso en tres fases** (medido en SP-6, mismo hash con 1, 8 y 24 hilos):
  1. secuencial, en orden de cola: zona (D5), campo (D11), caché y duplicados; se cierra el lote con el presupuesto;
  2. en paralelo, por bloques contiguos de tamaño fijo (no por número de hilos, ADR-0002 D6), un buscador por hilo;
  3. secuencial, en orden de cola: escribir la caché, entregar la ruta al colono y publicar.
- **Presupuesto.** `[PREGUNTA: aplicada la recomendada — tope por trabajo nominal además del tope por número]`
  - `routes_max_per_step` (el `rutas_max_por_paso` de la regla 15) se mantiene como tope por número.
  - Se añade `route_work_max_per_step`: cada petición carga un **trabajo nominal**, función pura de la petición y del estado (por ejemplo, las celdas de su pasillo; fijo y pequeño si la sirve un campo). El lote se cierra cuando la suma pasa del tope. Las búsquedas **no se interrumpen ni se reanudan**: no hay búsquedas a medias que guardar.
  - El trabajo nominal **no depende de la caché** (D12): un acierto carga lo mismo que una búsqueda.
  - Sin medir. SP-6 demostró que con el tope por número ninguna configuración cumple a la vez p99 ≤ 2 ms y espera ≤ 10 pasos.
- **Presupuesto objetivo de rutas:** `[PREGUNTA: aplicada la recomendada — p99 ≤ 2 ms por paso (la mitad de P9) y espera máxima ≤ 10 pasos, con 1.000 colonos en el equipo de referencia]`. Son los criterios de SP-6, que el usuario no ha confirmado.
- **El pico del ocio** (4.000 paseos distintos al acabar la jornada, sin caché ni campo posibles) es lo que más pesa. Si con el tope por trabajo no se cumple el objetivo, quedan tres salidas que **no son de este ADR** porque cambian diseño aprobado o presupuestos aprobados: desfase por colono en el inicio del turno o del ocio (colonos/trabajo, colonos/ocio), paseo que elige su tramo sobre un campo local de la casa (colonos/ocio) o aceptar el presupuesto solo hasta 5x y perder tiempo real a 50x (ADR-0002 P9). Ver «Preguntas abiertas», 9.
- Mientras espera, el colono se queda donde está o sigue su ruta anterior si el destino no ha cambiado (regla 15).

### D9. Ruta con terreno cambiante (TR-cam-002, TR-terra-006)
`[PREGUNTA: aplicada la recomendada — filtro por sectores sobre las rutas en curso; sin índice inverso]`
- **Replanifican ya** solo los colonos cuya ruta restante contiene algún paso de la lista «dejan de poder darse» de D3. Se detectan recorriendo los colonos en camino en orden de id: primero un filtro barato (¿algún sector de su ruta restante está en el mapa de bits de sectores tocados?) y, si pasa, la comprobación exacta paso a paso. Su petición entra en la cola (D8).
- **No replanifican** por cambios de coste (barro, sendero, vegetación, vado más lento): cuentan en la siguiente planificación (colonos/transporte, regla 3).
- **Pasos que vuelven a poder darse:** los colonos en estado Inalcanzable se reevalúan con `ZoneOf` (O(1) cada uno); los que ya tienen ruta posible entran en la cola. Los demás colonos no cambian de ruta aunque ahora exista una mejor.
- **Defensa al andar:** antes de dar cada paso, el movimiento comprueba que ese paso se puede dar en la rejilla de rutas. Si no (su replanificación sigue en la cola), el colono se para en la celda anterior. Nunca cruza un muro ni entra en agua profunda por una ruta vieja.
- Un colono sin ningún paso de salida es asunto del rescate de caminos (regla 8), con comando de colocación.

### D10. La ruta del colono y su avance
- **La ruta en curso es estado** de colonos/transporte (hash y guardado): como no se recalcula por cambios de coste, no se puede reconstruir al cargar. Se guarda como **vértices de giro** (nodos), en una tabla propia alineada con la de colonos (ADR-0006 D2); entre dos vértices los nodos son una recta de la vecindad de 8 y se derivan.
- **Avance** (colonos/transporte, F3): en cada paso el colono gasta su tiempo de mundo por los pasos de su ruta con el coste **vigente** de cada paso, escalado por su Velocidad efectiva, su carga y el factor de la intención; el resto se conserva (crédito de tiempo, ADR-0002 D10). El coste que usó la búsqueda no se guarda paso a paso.
- **Tope de coste de la petición** (ocio, regla 29): la petición puede llevar un coste máximo; la búsqueda se corta cuando el menor `f` lo supera y el resultado es «inalcanzable para esta petición». Cubre el límite de alcance del ocio junto con `radio_max_m`, que acota el pasillo.
- **Publicación:** vértices de giro con instante del tramo andado en el paso, tope 16 (ADR-0010 P7, sin cambios).
- **Travesías:** una por paso completado hacia un sitio distinto, acumuladas por sitio y publicadas a caminos una vez al día (regla 10).

### D11. Coste de camino y destinos compartidos (TR-nec-003, TR-ctrans-002)
`[PREGUNTA: aplicada la recomendada — campos de flujo «hacia» y «desde» por destino compartido, con disponibilidad en un paso fijo]`
- Un **campo** es un Dijkstra desde un destino sobre una ventana de radio `flow_field_radius` (en `data/`): coste en ms y dirección por celda. Dos por destino («hacia» y «desde») porque el coste depende del sentido. Seguir el campo da la ruta óptima; leerlo da el coste de camino F4 en ≈ 4 ns (medido).
- **Qué destinos llevan campo** lo declara el tipo en `data/` (`shared_destination`): comedores, almacenes y las fuentes de necesidades que ADR-0015 confirme. Memoria medida: 5 MB por campo de 1 km; 60 MB con 12.
- **Disponibilidad determinista.** Un campo se construye fuera del paso (156 ms el de 1 km) en un hilo de trabajo, pero **es usable a partir de un paso fijo** `p + flow_field_delay_steps`, nunca «cuando termine»: si no ha terminado, la simulación lo espera (el mismo patrón que la lámina del agua, ADR-0002 D3). Hasta ese paso se usa la búsqueda normal. El paso en que cada campo pasa a usable es estado; al cargar, los campos usables se reconstruyen antes de seguir.
- Un cambio de transitabilidad dentro de la ventana invalida el campo, que vuelve a pendiente con un paso nuevo.
- **Consulta de coste de camino** (colonos/transporte, regla 8), pura: zonas distintas → infinito; destino con campo usable y origen en su ventana → lectura; si no, **petición de coste por la cola** (D8), con respuesta en un paso posterior. `[PREGUNTA: aplicada la recomendada — nunca una búsqueda síncrona dentro del proceso de otro sistema]`.
- **Fuente más cercana** (necesidades, regla 12): entre las fuentes alcanzables (por zona), la de menor coste de camino y, en empate, menor identificador. La estructura espacial «por recurso» de TR-nec-003 son los campos de sus fuentes. Qué fuente queda tras las reservas y el reparto cuando muchos piden lo mismo es de ADR-0015.

### D12. Determinismo y desempates
`[PREGUNTA: aplicada la recomendada — clave (f, identificador de nodo) y orden fijo de vecinos]`
- **Montículo con clave (f, id de nodo)**; vecinos en orden fijo; un nodo solo cambia de padre con mejora estricta de `g`. Es lo medido en SP-6 y cumple «empates por identificador de celda» (colonos/transporte, regla 13). La ruta queda definida por el algoritmo, no por una propiedad declarativa.
- En un campo, a igual coste gana el vecino de menor id.
- **Tres reglas que hacen que guardar y cargar no cambie la partida:**
  1. la caché devuelve exactamente lo que devolvería la búsqueda (D7);
  2. el presupuesto se carga por trabajo nominal, igual con acierto que sin él (D8);
  3. qué mecanismo sirve una petición (campo o búsqueda) depende solo del estado, nunca de cuándo acabó un hilo (D11).
- Sin azar. Sin `float`. Ningún `Dictionary` se recorre: la caché solo se consulta por clave.
- **Reservas de camino:** `[PREGUNTA: aplicada la recomendada — ninguna]`. Sin congestión en el MVP (decisión del usuario, 2026-11-30), los colonos comparten celda y no se reserva ni celda ni instante. Es lo que permite que la ruta no dependa del colono, y con ello la caché y los campos. Las reservas de existencias, plazas y puestos son de ADR-0015.

### Diagrama
```
fase 1   comandos: intención «ir a», colocación, obras, terreno
            │ TerrainChangeSet, entidades, bandas de agua, estado de tramos
fase 2   caminos · rejilla de rutas ──► pasos que cambian ──► sectores → regiones → zonas
            │  (derivado)                     │                    │ ZoneOf O(1)
            │                                 ▼                    ▼
         trabajo → necesidades ──────► consulta de coste (campo | cola)
            │
         colonos/transporte
            ├─ invalidación: vaciar caché · campos a pendiente · rutas cortadas → cola
            ├─ cola (estado) ─ lote: 1 secuencial (zona, campo, caché, presupuesto)
            │                        2 paralelo  (A* en pasillo, un buscador por hilo)
            │                        3 secuencial (caché, ruta al colono)
            └─ avance: tiempo del paso por la ruta (estado) → llegada, travesías
         caminos · rescate (último)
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
}

// Owned by settler transport.
public interface IPathCost
{
    // Pure. Infinite when zones differ; Pending when it needs a queued search.
    PathCostResult Query(NodeId from, NodeId to);
}

public readonly record struct RouteRequest(
    SettlerId Settler, NodeId From, NodeId To, int MaxCostMs, long EnqueuedStep);

public readonly record struct NodeId(int Value);     // cell index, or cell count + deck node index
public readonly record struct ZoneId(int Value);     // least site index of the zone
```

### Pautas de implementación
- **Debe:** todo el código de rutas, conectividad y movimiento vivir en `Simulation`, sin Godot.
- **Debe:** comprobarse la zona (`ZoneOf`) antes de toda búsqueda y de toda consulta de coste.
- **Debe:** el coste del paso calcularse en enteros (ms de mundo), con `tobler_inv` construida con `DetMath.Exp`.
- **Debe:** la caché, la rejilla de rutas, la conectividad y los campos tener su test «reconstruido = incremental» y quedar fuera del hash y del guardado.
- **Debe:** la cola, la ruta en curso de cada colono, el estado Inalcanzable y el paso en que cada campo pasa a usable entrar en el hash y en el guardado.
- **Debe:** el lote de rutas resolverse en tres fases (secuencial, paralelo, secuencial) con bloques de tamaño fijo.
- **Debe:** los parámetros (`routes_max_per_step`, `route_work_max_per_step`, `flow_field_radius`, `flow_field_delay_steps`, dilatación del pasillo) vivir en `data/`.
- **No debe nunca:** depender un resultado o un instante de si una entrada estaba en la caché o de cuándo terminó un hilo.
- **No debe nunca:** lanzarse una búsqueda síncrona desde el proceso de otro sistema; se pide por la cola.
- **No debe nunca:** interrumpirse una búsqueda para reanudarla en otro paso.
- **No debe nunca:** reutilizarse un trozo de una ruta en caché como ruta de otro par.
- **No debe nunca:** recorrerse un `Dictionary` o un `HashSet` de rutas, zonas o campos.
- **No debe nunca:** dar un colono un paso sin comprobar que se puede dar en la rejilla de rutas vigente.

## Alternativas consideradas
Por punto abierto. La primera de cada uno es la recomendada, ya descrita en «Decisión».

### Algoritmo de ruta (D6)
- **1. A\* en pasillo de sectores + campos (recomendada).** 4 ms/km, lineal con la distancia; mediana de exceso ≤ 2,3 %. Contra: máximo de exceso del 13–36 % con el pasillo medido; hay que mejorarlo y medirlo.
- **2. A\* sin jerarquía + caché + campos.** Óptimo y más simple (cumple la regla 3 al pie de la letra). Contra: 39 ms de mediana a 1 km y 168 ms a 2 km; p99 por paso de 34 ms con 24 hilos. No cabe.
- **3. HPA\* completo con costes precalculados entre entradas, por sentido.** Acotaría el exceso. Contra: cada cambio de barro, sendero o camino recalcula aristas; sin medir.
- **4. Sectores de 32.** Ediciones y crecida más baratas (7 ms frente a 27 a 4 km). Contra: pasillos más anchos, sin medir en rutas; deja de coincidir con el trozo de ADR-0008.
- **5. JPS.** Descartada con medida: exige coste uniforme; del 4 al 54 % de sus rutas cruzan un muro o un paso prohibido.
- **6. Navegación de Godot (`AStarGrid2D`, `NavigationServer3D`).** Descartada por premisa (`Simulation` no referencia Godot) y, verificado con Context7, por modelo: peso por punto y coste en `float`, sin muros en caras; el servidor de navegación sincroniza los cambios con el fotograma de física, no con el paso de mundo.

### Caché y reutilización (D7)
- **1. Par de celdas, vaciado completo (recomendada).** Medida; trivialmente correcta.
- **2. Invalidación por sectores:** solo caen las rutas que pasan por un sector tocado. Más aciertos tras una obra pequeña. Contra: una ruta que no pasa por el sector puede dejar de ser la mejor (se abre un atajo), así que para ser exacta hay que vaciar igual cuando un paso **se abre**; sin medir.
- **3. Reutilizar subrutas.** Más aciertos. Contra: rompe la regla «la caché no cambia el resultado» en los empates; descartada.
- **4. Sin caché, solo campos.** Menos piezas. Contra: pierde el 63 % de aciertos medido (acarreos repetidos entre los mismos pares).

### Conectividad (D5)
- **1. Sectores de 16 con regiones y zonas (recomendada).** Medida: 1,7–3,8 ms al partir la tierra firme.
- **2. Reetiquetar la rejilla entera por evento.** Simple. Contra: 204 ms a 4 km y 911 ms a 8 km.
- **3. Conjuntos disjuntos sobre celdas.** Unir es barato. Contra: no sabe partir; cada corte reetiqueta todo.
- **Edición masiva — repartida en varios pasos** en vez de entera: cabe en 4 ms por paso. Contra: pasos con zonas falsas y más estado intermedio que probar.
- **Vecindad para avisos — de 4** en vez de 8: inundaciones que se tocan en diagonal serían dos avisos. Contra: no coincide con la vecindad de los pasos.

### Presupuesto por paso (D8)
- **1. Tope por trabajo nominal + tope por número (recomendada).** Acota el peor paso sin interrumpir búsquedas. Contra: sin medir; añade un parámetro a la regla 15.
- **2. Solo tope por número (lo que dice la regla 15).** Medido: no cumple p99 ≤ 2 ms y espera ≤ 10 pasos a la vez en los picos.
- **3. Búsquedas que se reanudan** en el paso siguiente (la 8a literal de SP-6). Aprovecha el presupuesto al nodo. Contra: los frentes abiertos serían estado que guardar (decenas de MB), o guardar y cargar cambiaría la partida.
- **4. Desfase por colono** en turno y ocio. Quita el pico en origen. Contra: cambia colonos/trabajo y colonos/ocio (aprobadas; O8 dice que todos deciden en el paso en que entran).
- **5. Paseo sobre un campo local de la casa**, sin búsqueda. Quita el mayor consumidor. Contra: cambia colonos/ocio (F3 elige un sitio y pide una ruta).
- **6. Presupuesto solo hasta 5x.** No toca el diseño. Contra: a 50x se pierde tiempo real en cada pico (regla 11 de tiempo); revisa P9.

### Ruta con terreno cambiante (D9)
- **1. Filtro por sectores sobre las rutas en curso (recomendada).** Sin estructura extra; coste O(colonos en camino) solo en los pasos con cambios.
- **2. Índice inverso sector → colonos.** Consulta directa. Contra: se actualiza con cada ruta y cada avance; más estado derivado que probar.
- **3. Replanificar a todos con cualquier cambio.** Trivial. Contra: 1.000 búsquedas por cada obra terminada.
- **4. No replanificar; el colono se para al topar.** Mínimo. Contra: contradice la regla 3 (se recalcula cuando un paso de la ruta deja de ser transitable) y se ve mal.

### Desempate (D12)
- **1. (f, id de nodo) (recomendada).** Medida, hash idéntico con 1, 8 y 24 hilos.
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
- La asignación (ADR-0015) puede comparar candidatos por coste de camino sin lanzar búsquedas.
- Guardar y cargar no cambia la partida aunque todo lo derivado se reconstruya.
- El guardado solo crece en la cola y las rutas en curso.
- Sin dependencias nuevas ni API del motor.

### Negativas (costes aceptados)
- Ruta casi óptima, no óptima, fuera de los campos: pide una nota en una especificación aprobada.
- Un acierto de caché ahorra CPU pero no espera en la cola (regla 2 de D12).
- Los campos cuestan 5 MB por destino y un retraso fijo antes de servir.
- Una crecida general cuesta un paso de 20–30 ms.
- Cuatro mecanismos (pasillo, campos, caché, cola) con sus cuatro tests de equivalencia.

## Riesgos
- El presupuesto por trabajo no basta para el pico del ocio → medir primero (criterio 4); si falla, decisión de diseño de la pregunta 9.
- El pasillo mejorado no baja el exceso máximo → ensanchar el pasillo con coste medido o alternativa 2 solo para rutas cortas.
- Las cifras son de una máquina de 24 hilos → repetir M4 y M5 en el equipo de referencia (criterio 3).
- El número de destinos con campo crece con la colonia y supera la memoria → tope de memoria en los criterios; radio menor o menos tipos declarados.
- Un campo que no termina a tiempo detiene la simulación un instante → `flow_field_delay_steps` con margen medido; contador en SimCli.
- El filtro de D9 con muchas rutas largas y cambios frecuentes del agua → medir en el soak con crecidas.
- Dos superficies sin medir ni prototipar → primera historia con test de propiedades (nadie pasa del tablero al suelo de debajo).
- El bit `OnDeck` cambia la posición publicada → nota en ADR-0010 (Propagaciones).

## Rendimiento
- **CPU por paso:** objetivo p99 ≤ 2 ms de rutas con 1.000 colonos (pregunta 8). Medido hoy: 95 % de los pasos sin trabajo de rutas con campos; picos de 50–80 ms con un hilo y tope por número. Conectividad por edición: 0,2–3,8 ms; crecida: 20–30 ms.
- **Memoria:** ≈ 96 MB a 4 km y ≈ 197 MB a 8 km (rejilla de rutas, sectores, 12 campos, caché), más 7–13 MB por buscador.
- **Carga:** construir sectores 101 ms a 4 km y 396 ms a 8 km; campos, 156 ms cada uno en paralelo.
- **Guardado:** cola y rutas en curso, del orden de 200 B por colono en camino.

## Determinismo y mods
- Determinismo: D12. Alcance del hash: igual entre equipos (todo es entero), salvo lo que dependa del agua (bandas), que hereda el alcance de ADR-0001.
- Mods: no ven la rejilla de rutas ni la cola. Un mod que añade un tipo de superficie o de edificio lo hace por datos (factores, `shared_destination`). Una lectura de coste de camino o de zona por `ModApi` queda para una versión posterior de la API.

## Migración
No hay código de rutas en `src/`. El prototipo `prototypes/spike-rutas/` no pasa a `src/`: se reescribe con TDD.

## Criterios de validación
1. Tests de propiedades del paso: ningún paso cruza una cara con muro; la diagonal existe si y solo si las cuatro caras de la esquina están libres; la diagonal junto a una celda ocupada sin muro existe (G1); transitabilidad simétrica.
2. «Reconstruido = incremental» para rejilla de rutas, regiones, zonas (con su etiqueta canónica) y campos, tras secuencias aleatorias de ediciones con semilla inyectada.
3. Jornada de SP-6 repetida en el equipo de referencia con 1.000 colonos: mismo hash con 1 y N hilos.
4. Misma jornada con el presupuesto de D8: p99 de rutas ≤ 2 ms por paso y espera máxima ≤ 10 pasos (o los valores que el usuario fije en la pregunta 8).
5. Exceso de coste frente a A* sin pasillo: mediana ≤ 5 % y máximo ≤ 15 % en las clases de 100 m a 5 km.
6. Guardar a mitad de un pico, cargar y seguir: mismo hash a las 24:00 que sin guardar (caché y campos vacíos al cargar).
7. Partir la tierra firme ≤ 4 ms a 8 km; «no hay ruta» sin ninguna expansión.
8. Memoria de rutas ≤ 256 MB a 8 km.
9. Ningún colono pasa del tablero al suelo de debajo ni al revés; uno que cruza una pasarela que se corta termina de cruzar.
10. /soak-test con crecidas: sin deriva del coste por paso ni de la memoria.

## Propagaciones
Para la sesión principal, al aprobar:
- **Registro TR:** TR-cam-001, 002, 003, 005, 007, TR-ctrans-001, 002, 003, TR-ocio-002, 003, TR-nec-003 → resueltos por ADR-0014 (TR-nec-003: el reparto, a ADR-0015); TR-cam-008 → resuelto; TR-terra-006 ya figura resuelto.
- **`colonos/transporte`:** regla 3 («menor tiempo» → con la tolerancia de D6, si se acepta); regla 15 y Parámetros (segundo tope `route_work_max_per_step`, si se acepta); pregunta 9 (valor de `rutas_max_por_paso`).
- **`logistica/caminos`:** «Pendiente de arquitectura», Rutas y «Huella de isla y etiqueta de zona» → resueltos aquí; posición con bit de tablero.
- **`interfaz/avisos` y ADR-0022:** nota posterior: D4 y D5 ya pueden implementarse; vecindad geométrica de 8.
- **ADR-0010:** nota posterior: el marco del colono lleva el bit de superficie para que la vista tome la altura del tablero.
- **ADR-0016:** nota posterior: D10 confirmada, con G1.
- **ADR-0004:** nota posterior: Tobler por tabla derivada.
- **Glosario de identificadores:** `routes_max_per_step`, `route_work_max_per_step`, `flow_field_radius`, `flow_field_delay_steps`, `shared_destination`, `max_walkable_slope`, `min_clearance` y los identificadores de proceso de caminos y colonos/transporte.
- **`vision-general.md`, `capas.md`, `rendimiento.md`:** estado de la fila 13 y cifras de SP-6.

## Revisión previa (sin subagentes, por las reglas de la sesión)
- **Lente de Godot y C#:** no se usa ninguna API del motor; la alternativa de navegación de Godot se contrastó con Context7 y se descarta. Estructuras `unmanaged` y arrays, coherentes con ADR-0006. Riesgo anotado: presión de memoria de los buscadores por hilo.
- **Lente de arquitectura:** cubre los trece TR encargados (TR-nec-003 sin el reparto, que va a ADR-0015). No contradice ningún ADR aprobado; pide cinco notas posteriores. Veredicto propio: **CONCERNS** (D7, D8 y D11 sin medir con las reglas de D12; exceso del pasillo sin cerrar). No sustituye a `/architecture-review`.
- **Sincronía con las especificaciones:** dos diferencias que hay que resolver con `/propagate-design-change` si se aceptan las recomendadas: (1) «ruta de menor tiempo» frente a ruta casi óptima (D6); (2) un solo tope `rutas_max_por_paso` frente a dos topes (D8). Los identificadores de parámetros están en inglés (ADR-0026) y las especificaciones los citan aún en español: el glosario los empareja.

## Recomendación
Aprobar D1 a D5, D9, D10 y D12 con las recomendadas (están medidas o son consecuencia directa de las especificaciones) y dejar D6 (tolerancia), D7, D8 y D11 aprobadas **a condición** de los criterios 3 a 6, medidos en una segunda iteración de SP-6 o en la primera historia de rutas. La pregunta 9 (pico del ocio) solo se abre si el criterio 4 falla.

## Decisión del usuario
Pendiente.

## Preguntas abiertas
Cada una con la recomendada primero. Sin usuario delante: aplicada la recomendada en el texto.

1. `[PREGUNTA: aplicada la recomendada]` **Algoritmo de ruta (D6).** A* entero en pasillo de sectores + campos / A* sin jerarquía (óptimo, no cabe) / HPA* con costes precalculados (sin medir) / sectores de 32 (sin medir en rutas).
2. `[PREGUNTA: aplicada la recomendada]` **Tolerancia de la ruta (D6).** Aceptar ruta casi óptima (mediana ≤ 5 %, máximo ≤ 15 %) con pasillo mejorado y nota en colonos/transporte, regla 3 / exigir la óptima siempre (alternativa 2, no cabe en el presupuesto).
3. `[PREGUNTA: aplicada la recomendada]` **Caché y reutilización (D7).** Par de celdas con vaciado completo y sin subrutas / invalidación por sectores (sin medir) / sin caché.
4. `[PREGUNTA: aplicada la recomendada]` **Conectividad por componentes (D5).** Sectores de 16 con regiones y zona = menor índice de sitio / reetiquetar la rejilla entera / conjuntos disjuntos sobre celdas.
5. `[PREGUNTA: aplicada la recomendada]` **Edición masiva de conectividad (D5).** Entera en su paso, con presupuesto propio (20–30 ms) / repartida en varios pasos (zonas falsas mientras tanto).
6. `[PREGUNTA: aplicada la recomendada]` **Vecindad para avisos y borde de isla (D5).** Geométrica de 8 / de 4.
7. `[PREGUNTA: aplicada la recomendada]` **Presupuesto por paso (D8).** Tope por trabajo nominal además del tope por número / solo por número (medido: no cumple) / búsquedas que se reanudan (sus frentes serían estado).
8. `[PREGUNTA: aplicada la recomendada]` **Objetivo de rutas (D8).** p99 ≤ 2 ms por paso y espera ≤ 10 pasos con 1.000 colonos / otros valores. Va con el equipo de referencia de ADR-0002 P9, aún sin medir.
9. `[PREGUNTA]` **Pico del ocio, solo si el criterio 4 falla (D8).** Recomendada: paseo sobre un campo local de la casa (cambia colonos/ocio) / desfase por colono en turno y ocio (cambia colonos/trabajo y ocio) / presupuesto solo hasta 5x (revisa P9). No se aplica ninguna: son cambios de diseño.
10. `[PREGUNTA: aplicada la recomendada]` **Ruta con terreno cambiante (D9).** Filtro por sectores sobre las rutas en curso, defensa al andar / índice inverso sector → colonos / replanificar a todos.
11. `[PREGUNTA: aplicada la recomendada]` **Desempate determinista (D12).** (f, id de nodo) con orden fijo de vecinos / (f, h, id) / ruta canónica declarativa.
12. `[PREGUNTA: aplicada la recomendada]` **Reservas de camino (D12).** Ninguna (sin congestión en el MVP) / capacidad por paso o tramo (invalida caché y campos).
13. `[PREGUNTA: aplicada la recomendada]` **Dos superficies (D4).** Capa dispersa de nodos de tablero y bit `OnDeck` en la posición / pasarela como un único paso especial.
14. `[PREGUNTA: aplicada la recomendada]` **Destinos compartidos y coste de camino (D11).** Campos «hacia» y «desde» con disponibilidad en un paso fijo, y coste por la cola donde no hay campo / búsqueda síncrona al pedir el coste / sin campos.
15. `[PREGUNTA: aplicada la recomendada]` **De dónde sale cada factor del paso (D2).** Superficie, agua y vegetación de la celda de destino; pendiente de las dos celdas con la longitud real / media de las dos celdas.
16. `[PREGUNTA: aplicada la recomendada]` **Tobler (D2).** Tabla derivada con `DetMath.Exp` / `DetMath.Exp` en cada paso / curva en `data/`.
17. `[PREGUNTA: aplicada la recomendada]` **Código compartido (D1).** Espacio de nombres `Simulation.Routing` usado por caminos y colonos/transporte / todo dentro de colonos/transporte.
18. Cerrada (decisión del usuario, 2026-12-05, G1): la diagonal junto a una celda ocupada sin muro se permite.

## Notas posteriores
