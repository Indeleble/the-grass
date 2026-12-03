---
titulo: Spike — Rutas a escala (SP-6)
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/10-sistemas/colonos/transporte/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/10-sistemas/logistica/transporte/especificacion.md, docs/10-sistemas/colonos/ocio/especificacion.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0016-geometria-compartida.md, docs/30-investigacion/spike-bucle-entidades.md, docs/30-investigacion/spike-terreno-agua-caminos.md]
origen: nuevo (SP-6 de vision-general.md)
resultado: parcial   # pendiente | concluyente | parcial | no-concluyente
---

# Spike: rutas a escala (SP-6)

Sesión sin usuario delante (`sesion/spike-rutas`, Fable 5.2): donde la skill pide confirmación se ha aplicado la opción recomendada, marcada `[PREGUNTA: aplicada la recomendada …]` y repetida en «Preguntas nuevas».

## Pregunta
¿Qué algoritmo, vecindad y caché, con conectividad incremental por sectores, sostienen la colonia objetivo (500 colonos vivos ×2: se miden 1.000) en una rejilla de 4 M de celdas (mapa de 4 km, celda de 2 m) y de 16 M (8 km), dentro del presupuesto del paso de ADR-0002, con resultado determinista con 1 y N hilos?

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-cam-001 | Rutas con cientos de colonos: algoritmo, vecindad, coste por sentido, campo a través | caminos, Pendiente |
| TR-cam-002 | Invalidación de rutas: replanificar ya o en la siguiente planificación | caminos, Pendiente |
| TR-cam-003 | Contrato «no hay ruta»: componentes conexas y caché negativa | caminos, Pendiente |
| TR-cam-007 | Conectividad incremental por sectores a 8 km (partir la tierra firme: ~0,9 s medidos; recorrer la rejilla: 256–920 ms) | caminos, Pendiente; spike terreno-agua-caminos |
| TR-ctrans-001 | Cola de rutas con tope `rutas_max_por_paso` y su relación con la caché | colonos/transporte, regla 15 |
| TR-ctrans-002 | Algoritmo, vecindad y caché que aproveche que la ruta no depende del colono; límite de alcance del ocio | colonos/transporte, Pendiente |
| TR-ctrans-003 | Rutas a la escala decidida (500 vivos con margen ×2) | registro TR, nota 12 |
| TR-ocio-002 | Rutas de paseo (radio acotado, caché), pico de entrada en ocio con la cola | ocio, Pendiente 3 |

## Decisiones que alimenta
- **ADR-0014** «Rutas, conectividad y desplazamiento de colonos» (principal).
- **ADR-0015** «Índices espaciales, reservas y asignación a escala» (aporta: coste de camino F4 en O(1) con campos, consulta de alcanzabilidad).
- Confirma o no las **primitivas del paso** de ADR-0016 D10 (diagonal de 2828 mm, muro como cara, diagonal solo con las cuatro caras de la esquina libres).

## Restricciones
- Premisas de CLAUDE.md: `Simulation` en C# puro sin Godot; determinismo con semilla; valores de diseño en `data/` (aquí en `rutas.params.json`).
- ADR aprobados: **0002** (paso de 60 s de mundo en hilo propio; 50x = 120 pasos/s = 8,3 ms reales por paso; presupuesto P9: paso normal p99 ≤ 4 ms con 1.000 colonos sin contar el agua; cierre del día ≤ 50 ms; crédito de tiempo y viaje encadenado), **0003** (todo cambio por comandos aplicados en la fase 1), **0004** (enteros; sin `float` en el estado; trascendentes por tabla/`DetMath`), **0005** (azar por clave), **0006** (tablas propias, recorrido en orden de id; prohibido recorrer `Dictionary`), **0008** (celda de 2 m, muros y acequias en caras, ocupación por celda, trozos de 16×16), **0010** (el recorrido del colono se publica en vértices de giro, mm enteros), **0016** (primitivas del paso, D10).
- Determinismo exigido: mismo estado y mismas peticiones → mismas rutas (mismo hash) en la misma máquina, con 1 y con N hilos; empates por identificador de celda (colonos/transporte, regla 13).
- Hardware objetivo: [PREGUNTA] (equipo de referencia de ADR-0002 P9 sin medir aquí). **Máquina de medición: una sola, x64, gama alta (24 hilos lógicos), Windows 11, .NET 8**; cabecera exacta en cada fichero de `resultados/`. Las cifras hay que repetirlas en el equipo de referencia.
- Arranque: normal (especificaciones y ADR citados, aprobados).

### Modelo común a todas las opciones (fijado antes de medir)
- Rejilla de celdas de 2 m, **8 vecinos**. Paso ortogonal de 2000 mm y diagonal de 2828 mm (ADR-0016 D10). Un muro es un bit por cara (este y sur de cada celda) y corta el paso que cruza esa cara; el paso en diagonal existe solo si las cuatro caras que tocan la esquina están libres de muro. Una celda ocupada (edificio, agua profunda) no se pisa. `[PREGUNTA: aplicada la recomendada — la diagonal junto a una celda ocupada sin muro (agua profunda, edificio) sí se permite; ADR-0016 solo la restringe por muros]`.
- Coste del paso en **ms enteros de mundo**, por sentido: `L_mm × lentitud[celda destino] × tobler_inv[pendiente ‰] / (v_base)`, con `lentitud` = 1024/(f_superficie × f_agua × f_veg) en Q10 por celda y `tobler_inv` una tabla de 2.001 entradas (pendiente en ‰, de −1000 a 1000) construida al cargar. `[PREGUNTA: aplicada la recomendada — los factores de superficie, agua y vegetación se leen de la celda de destino del paso; la pendiente, de las dos celdas con la distancia real del paso]`.
- Paso intransitable: celda destino ocupada o con agua > `profundidad_vadeable_max_m`; cara con muro; |pendiente| > tan(30°) salvo que las dos celdas sean de camino construido. Vadear: `factor_vado`.
- Terreno: generador de SP-1b copiado (`spike-generacion-b`, cauce (b) medio, semilla `valle-1`), con su asentamiento del agua; sustrato de su columna (`Capa`). Colonia sintética junto a la celda de arranque: 250 casas, 60 puestos, 2 comedores, 4 almacenes, 8 caminos radiales de 900 m con pasarelas donde cruzan agua, 2 anillos, vallas (muros en caras) en una de cada 5 casas.
- Heurística: octil con el coste mínimo teórico por mm (camino de tierra en bajada del 5 %): admisible.
- «No hay ruta» en la jornada: todas las configuraciones consultan primero los componentes de la opción C (si no, cada destino inalcanzable recorre todo el componente; se mide aparte en M1).

## Opciones
### A. A* en la rejilla con octil + caché de rutas
Qué es: A* de 8 vecinos sobre el modelo común, montículo binario con clave (f, id de celda) para empates fijos, nodos en páginas de 16×16 pedidas según se tocan; caché por par (celda origen, celda destino) que se vacía con cada cambio de transitabilidad. Variante **A-w**: heurística ponderada ×1,5 (subóptima, cota 1,5). · Origen: la opción más simple; análisis propio. · Ganaría si la caché absorbe casi todo y lo que queda cabe. · Se descarta si una ruta típica cuesta más que el presupuesto del paso entero. · Dependencias: ninguna.

### B. JPS (saltos) en rejilla de coste uniforme
Qué es: Jump Point Search (Harabor y Grastien, 2011, <https://ojs.aaai.org/index.php/AAAI/article/view/7994>) sobre una máscara de celdas bloqueadas. JPS exige **coste uniforme**: no optimiza el tiempo de viaje F2 (superficie, pendiente por sentido) y no representa muros en caras ni pasos intransitables por pendiente salvo convirtiéndolos en celdas bloqueadas. Se mide con la máscara «agua profunda, edificio o celda con algún paso demasiado pendiente» y se informa de: tiempo, exceso de tiempo de viaje real frente a A, rutas inválidas con el modelo real (cruzan un muro o un paso prohibido) y rutas que no encuentra. · Origen: hallazgo documentado + medida propia. · Ganaría si su ruta costara ≤ 5 % más que la óptima y fuera válida. · Se descarta si da rutas inválidas o claramente peores. · Dependencias: ninguna (implementación propia).

### C. Jerárquico por sectores con conectividad incremental
Qué es: el mapa en sectores de 16×16 celdas (el trozo de ADR-0008; variante de 32). En cada sector, sus **regiones** (componentes conexas internas); grafo de regiones vecinas; **componente global** por región. «No hay ruta» = componentes distintos, O(1). Una edición recalcula solo los sectores tocados y reetiqueta el grafo de regiones (no la rejilla). La ruta: A* sobre el grafo de regiones → pasillo de sectores (dilatado 1) → A* de la opción A restringido al pasillo. Variante **C-w** (×1,5 dentro del pasillo). · Origen: HPA* (Botea, Müller y Schaeffer, 2004) simplificado, sin costes precalculados entre entradas porque el coste cambia por sentido y con el barro; análisis propio. · Ganaría si acota las expansiones y parte la tierra firme en ≪ 0,9 s. · Se descarta si el exceso de coste es > 5 % o la actualización no cabe en un paso. · Dependencias: ninguna.

### D. Campos de flujo para destinos compartidos
Qué es: por cada destino compartido (comedores y almacenes), un Dijkstra desde el destino sobre una ventana de radio R que guarda coste (ms) y dirección por celda; dos campos por destino («hacia» y «desde», porque el coste depende del sentido). La ruta de cualquier colono a ese destino es seguir direcciones; el coste de camino F4 es una lectura. Se combina con A o C para lo demás. · Origen: campos de flujo (Emerson, «Crowd Pathfinding and Steering Using Flow Field Tiles», Game AI Pro, 2013); análisis propio. · Ganaría si los destinos compartidos son la mayoría de peticiones y construir un campo cabe fuera del paso. · Se descarta si la memoria o la reconstrucción tras cada cambio no caben. · Dependencias: ninguna.

## Métricas y criterios (fijados el 2026-12-02, antes de medir)
`[PREGUNTA: aplicada la recomendada — tabla y criterios sin confirmar por el usuario (sesión sin ventana)]`. Todo en Release, .NET 8, tras calentamiento; mediana y máximo (p95/p99 donde hay muchas muestras). Comando único: `prototypes/spike-rutas/scripts/medir-rutas.ps1`.

| Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen del criterio |
|---|---|---|---|---|---|
| M1 Coste por ruta, expansiones y exceso de coste frente a A | ms, nodos, % | `Banco.dll rutas-micro`: 100 pares por clase de distancia (100, 300, 1000, 2000 m; 5000 m a 8 km), A, A-w, B, C, C-w; y 5 destinos inalcanzables con A sin componentes | 4 y 8 km | Dato. Exceso de coste aceptable ≤ 5 % de mediana y ≤ 15 % de máximo `[PREGUNTA: aplicada la recomendada]`; 0 rutas inválidas | Propuesto aquí (F2 pide la de menor tiempo; no hay tolerancia aprobada) |
| M2 Campo de flujo: construcción, memoria y extracción de ruta | ms, MB, µs | `rutas-campo`: radios 250, 500, 1000 m y mapa entero, «hacia» y «desde», 3 pasadas | 4 y 8 km | Dato; memoria total de campos ≤ 100 MB con 6 destinos `[PREGUNTA: aplicada la recomendada]` | Propuesto (no hay presupuesto de memoria aprobado) |
| M3 Conectividad: construcción, edición pequeña, **edición que parte la tierra firme**, unión, tormenta (toda el agua se corta) y referencia de recorrer la rejilla entera | ms, MB | `rutas-conect`, sectores de 16 y 32; 20 ediciones pequeñas, 5 pasadas del resto | 4 y 8 km | Partir la tierra firme ≤ 4 ms (cabe en un paso); tormenta: dato (si no cabe, se propone repartir) | ADR-0002 P9; TR-cam-007 |
| M4 Jornada con cola: ms por paso (p50, p99, máx) para topes 25, 50, 100, 200 y sin tope; espera máxima en la cola; picos de turno, ocio y tormenta | ms, pasos | `rutas-jornada`: 1 día (1.440 pasos), 1.000 colonos, configuraciones A+caché, C+caché, C-w+caché, C+caché+D, C-w+caché+D; 1 hilo; 3 pasadas (se informa la mediana de cada estadístico) | 4 y 8 km | Rutas p99 ≤ 2 ms por paso (la mitad de los 4 ms de P9) `[PREGUNTA: aplicada la recomendada]` y espera máxima ≤ 10 pasos (10 min de mundo) `[PREGUNTA: aplicada la recomendada]`; a 1x (417 ms reales por paso) y a 50x (8,3 ms) el tope es el mismo porque está en `data/` | ADR-0002 P9; colonos/transporte regla 15 |
| M5 Hilos y determinismo: la jornada con lotes reales en 1, 8 y 24 hilos | ms por paso, hash | `rutas-hilos`: mejor configuración de M4 y A+caché; tope 200 y sin tope | 4 km | Hash idéntico con 1, 8 y 24 hilos y en dos ejecuciones; dato de ms | CLAUDE.md; ADR-0002 |
| M6 Memoria por estructura | MB | suma de arrays (rejilla de rutas, sectores, nodos de búsqueda por hilo, caché, campos) y pico del proceso, en las salidas de M3, M4 y M2 | 4 y 8 km | Dato; rutas ≤ 256 MB a 8 km `[PREGUNTA: aplicada la recomendada]` | Propuesto |

Cambios posteriores a los criterios: ninguno en criterios ni métricas. Añadidos al medir (variantes y datos extra, sin tocar los criterios): (1) A* sin reabrir nodos cerrados (con reapertura, A-w llegaba a 96 M de expansiones en una ruta; con la heurística octil, que es consistente, A no cambia); (2) variante de C con pasillo dilatado 2, porque el máximo de exceso de C no cumplía; (3) tope de 5 rutas por paso como dato extra en M4; (4) los destinos inalcanzables de M1 se buscan con la tormenta activa (en seco, el mapa de 4 km tiene un solo componente); (5) M4 a 8 km con 1 pasada y solo las dos configuraciones con campos (las mejores a 4 km); (6) M5 añade C+D y el tope 100.

Lista cerrada: M1–M6, máximo 3 pasadas por medida (5 en M3, que es barata). Lo que no está aquí va a «Pendiente».

## Plan
- Se construye: rejilla de rutas sobre el valle de SP-1b, colonia sintética, A*, JPS, sectores con regiones y componentes, campos, generador de la jornada de peticiones, cola y lotes en paralelo.
- Se corta: el movimiento del colono por la ruta (medido en SP-2), las dos superficies bajo un tablero, la asignación real de trabajo y logística (las peticiones son sintéticas), barro, guardado, comandos reales.
- Orden: M3 y M1 (pueden descartar opciones), M2, M4, M5.
- Tiempo máximo: una sesión `[PREGUNTA: aplicada la recomendada]`.
- Código: `prototypes/spike-rutas/` (base v1.1, copiada a través de `spike-generacion-b`) · Salidas: `prototypes/spike-rutas/resultados/`

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-12-03 | aef3fdb | `rutas-conect` (4 y 8 km) | x64, 24 hilos lógicos, Windows 11, .NET 8.0.34, GC de estación | `m3-conect-4km.txt`, `m3-conect-8km.txt` |
| 2026-12-03 | aef3fdb / 0aef95e | `rutas-micro` (4 km, 4 km dilatación 2, 8 km, inalcanzables 4 y 8 km) | ídem | `m1-*.txt` |
| 2026-12-03 | 0aef95e | `rutas-campo` (4 y 8 km) | ídem | `m2-campo-*.txt` |
| 2026-12-03 | 0aef95e | `rutas-jornada` (4 km: 6 configuraciones × 6 topes; 8 km: 2 × 4) | ídem | `m4-jornada-*.txt` |
| 2026-12-03 | 0aef95e | `rutas-hilos` (4 km: 3 configuraciones × 3 topes × 1/8/24 hilos × 2 ejecuciones) | ídem | `m5-hilos-4km.txt` |

Todo reproducible con `prototypes/spike-rutas/scripts/medir-rutas.ps1`. **Una sola máquina x64** (24 hilos lógicos, gama alta): no es el equipo de referencia de ADR-0002 P9; hay que repetir M4 y M5 en él.

## Resultados
Terreno: valle `valle-1`, cauce (b) medio. 4 km: 2.000×2.000 celdas, 0,18 % intransitable, 123.742 celdas con agua (119.772 vadeables), 1 componente en seco. 8 km: 4.000×4.000, 3 componentes en seco (dos piezas aisladas en el borde). Colonia sintética: 9.931 celdas de camino, 1.125 de pasarela, 1.350 caras con valla. Cifras en `prototypes/spike-rutas/resultados/` (un fichero por medida, con la cabecera de la máquina).

### M3 Conectividad (sectores de 16 y de 32)
| Medida | 4 km, S=16 | 4 km, S=32 | 8 km, S=16 | 8 km, S=32 | Criterio |
|---|---|---|---|---|---|
| Referencia: etiquetar la rejilla entera | 204 ms | — | 911 ms | — | (TR-cam-007: 256–920 ms) |
| Construir sectores, regiones y componentes (arranque, carga) | 101 ms | 85 ms | 396 ms | 334 ms | dato |
| Regiones / aristas | 15.866 / 61.889 | 4.086 / 15.597 | 62.902 / 248.735 | 15.841 / 61.922 | — |
| Edición pequeña (casa 5×5), p50 / máx | 0,22 / 2,25 ms | 0,08 / 0,11 ms | 0,78 / 2,83 ms | 0,23 / 0,51 ms | dato |
| **Partir la tierra firme** (valla de borde a borde: 2.000 / 4.000 caras), p50 / máx | **1,69 / 2,14 ms** (1→3 comp.) | **1,35 / 1,47 ms** | **3,75 / 4,04 ms** | **2,81 / 2,83 ms** | ≤ 4 ms: **cumple**, salvo el máximo de S=16 a 8 km (4,04) |
| Unión (quitar la valla), p50 | 1,59 ms | 1,44 ms | 3,71 ms | 2,65 ms | dato |
| Tormenta (toda el agua y las pasarelas a la vez: 119.772 / 239.226 celdas) | 26,9 ms (629 sectores; 3,2 de recorrer el agua) | 7,3 ms (193) | 21,2 ms (máx 66,8; 11,5 de recorrido) | 19,2 ms (378) | dato: **no cabe en 4 ms** |
| Fin de la tormenta | 29,7 ms | 9,0 ms | 25,9 ms | 23,8 ms | dato |
| Memoria de sectores (+ 7 B/celda de la rejilla de rutas: 28 / 112 MB) | 6,0 MB | 4,5 MB | 23,8 MB | 18,0 MB | ≤ 256 MB a 8 km: cumple |

- El coste de una edición lo domina el reetiquetado global del grafo de regiones (lineal en regiones: 16 k a 4 km, 63 k a 8 km), no el relleno de los sectores. Reetiquetar solo cuando una edición quita una arista o parte una región (y unir por conjuntos disjuntos al añadir) lo bajaría; no se ha medido.
- La tormenta parte el valle (4 km: 1→2 componentes; 8 km: 3→4): es el caso real de «partir la tierra firme» por el agua.

### M1 Coste por ruta (100 pares por clase; p50 / p95 en ms; exceso de coste frente a A en %, p50 / máx)
| Clase | A (óptimo) | A-w (×1,5) | B JPS | C (pasillo, dilatación 1) | C-w | C dilatación 2 |
|---|---|---|---|---|---|---|
| 100 m (4 km) | 0,34 / 3,2 | 0,14 / 1,5 · 0 / 4,2 % | 0,68 / 7,3 · 4 inválidas · máx 122 % | 0,36 / 1,0 · 0 / 3,9 % | 0,13 / 0,9 · 0 / 4,2 % | 0,34 / 1,9 · 0 / 0,2 % |
| 300 m | 3,0 / 12,0 | 1,3 / 7,8 · 0 / 4,0 % | 1,3 / 2,8 · 13 inválidas · máx 75 % | 1,2 / 2,4 · 0 / **36 %** | 1,0 / 2,0 · 0 / 36 % | 2,1 / 4,3 · 0 / 23 % |
| 1.000 m | 39 / 159 | 16 / 96 · 0,06 / 6,3 % | 2,4 / 12,8 · 19 inválidas · máx 107 % | 3,9 / 8,4 · 0,42 / **27 %** | 4,2 / 9,0 · 0,72 / 27 % | 7,3 / 16,0 · 0,03 / 26 % |
| 2.000 m | 168 / 241 | 81 / 126 · 0,19 / 3,7 % | 4,0 / 52 · 44 inválidas + 1 sin ruta · máx 73 % | 8,1 / 9,9 · 2,3 / 13,1 % | 9,7 / 11,4 · 2,5 / 14,4 % | 14,8 / 18,5 · 0,7 / 13,0 % |
| 5.000 m (8 km) | 1.237 / 1.502 | 579 / 708 · 0,06 / 1,5 % | 22 / 211 · 54 inválidas · máx 20 % | 22,0 / 26,3 · 1,4 / 6,1 % | 25,8 / 30,8 | — |

- A 8 km las clases de 100–2.000 m dan lo mismo que a 4 km (±10 %): el coste depende de la distancia, no del tamaño del mapa.
- **B (JPS) queda descartada**: entre el 4 % y el 54 % de sus rutas cruzan una valla o un paso prohibido con el modelo real y, de las válidas, el exceso de tiempo llega al 73–132 %. Es el resultado esperado de una rejilla de coste uniforme frente a F2 (Tobler, superficie) y muros en caras.
- **A sola no cabe**: 39 ms de mediana a 1 km y 168 ms a 2 km; A-w la divide por 2 y su exceso real es pequeño (≤ 6,3 %), pero sigue lejos.
- **C** acota las expansiones (≈ 28 k a 1 km, 56 k a 2 km, 138 k a 5 km) y su tiempo crece lineal con la distancia (≈ 4 ms/km). Exceso de mediana ≤ 2,3 % (cumple ≤ 5 %), pero **el máximo pasa del 15 % a 300 m (36 %) y a 1 km (27 %)**: el grafo de regiones usa centroides y lentitud media, y un pasillo de un sector no siempre contiene la ruta óptima (p. ej., un camino que corre por el sector vecino). Dilatar 2 duplica el tiempo y apenas baja el máximo (23–26 %). C-w no aporta dentro del pasillo.
- **Destino inalcanzable sin componentes** (en tormenta, a la otra orilla): A recorre todo su componente, 0,50–0,59 s y 2,2 M de nodos a 4 km (20 MB de nodos); 1,6–1,7 s y 8,5 M a 8 km (78 MB). Con los componentes: 15–180 ns. TR-cam-003 queda resuelto con los componentes de C.
- Nodos de búsqueda en páginas de 16×16: 7–13 MB de pico por buscador en rutas de ≤ 2 km; 61 MB a 5 km.

### M2 Campo de flujo (destino: un comedor; «hacia» y «desde»)
| Radio | Construir (p50) 4 km | 8 km | Memoria por campo | 12 campos (6 destinos × 2) |
|---|---|---|---|---|
| 250 m | 16 ms | 11 ms | 0,3 MB | 3,8 MB |
| 500 m | 37 ms | 33 ms | 1,3 MB | 15 MB |
| 1.000 m | 156 ms | 157 ms | 5,0 MB | **60 MB** (≤ 100 MB: cumple) |
| Mapa entero | 704 ms | 3.144 ms | 20 / 80 MB | 240 / 960 MB (no cumple) |

- Extraer la ruta de una casa al comedor: 0,6 µs de mediana (≈ 75 celdas); leer el coste F4: ≈ 4 ns. 0 diferencias de coste y de camino frente a A en 20 comprobaciones por radio: el campo da la ruta óptima.
- Con 250 m el campo no cubre el 3 % de las casas: el radio sale de la colonia, no de un número fijo.
- Construir un campo de 1 km no cabe en un paso (156 ms): se hace fuera del paso (hilo de fondo o repartido en pasos) y mientras tanto se usa C.

### M4 Jornada con cola (1.000 colonos, 1 día = 1.440 pasos, 1 hilo; mediana de 3 pasadas a 4 km, 1 pasada a 8 km)
Carga del día: 27.113 peticiones (4.000 de necesidad, 2.000 de trabajo, 17.113 de acarreo de 143 porteadores, 4.000 de ocio); seis picos de 1.000 peticiones en el mismo paso (06:00, 07:00, 13:00, 14:00, 18:00 ocio, 20:00); tormenta de 10:00 a 15:00 (pasos 600–900) que corta el agua y las pasarelas y replanifica a 244 colonos. Con la caché (por par origen–destino, vaciada en cada cambio de transitabilidad) solo 10.153 peticiones buscan ruta (37 %); 14.807 salen de la caché o de un duplicado del mismo lote; 2.397 son inalcanzables en la tormenta (resuelto por componentes, O(1)). Con campos (D: 2 comedores y 4 almacenes, radio 1 km, «hacia» y «desde») 6.226 de esas 10.153 se resuelven siguiendo el campo.

| Config. (4 km) | Tope | p50 | p99 | máx | Pasos > 2 ms | Pasos > 8,3 ms | Espera máx (pasos) | Tiempo de búsqueda del día |
|---|---|---|---|---|---|---|---|---|
| A + caché | 200 | 0 | 291 ms | 2.596 ms | 672 | 577 | 4 | 46 s |
| A + caché | ninguno | 0 | 263 ms | 8.615 ms | 657 | 593 | 0 | 43 s |
| C + caché | 25 | 4,3 ms | 51 ms | 60 ms | 931 | 436 | **249** (quedan 862 al final) | 12 s |
| C + caché | 100 | 0 | 122 ms | 267 ms | 659 | 338 | 9 | 14 s |
| C-w + caché | 100 | 0 | 80 ms | 200 ms | 613 | 233 | 9 | 9 s |
| C + caché + D | 5 | 0,003 | 0,04 ms | 15 ms | 2 | 2 | **899** (no se vacía) | 0,01 s |
| C + caché + D | 100 | 0 | 80 ms | 262 ms | 74 | 69 | 9 | 5,6 s |
| C + caché + D | 200 | 0 | 63 ms | 474 ms | 71 | 65 | 4 | 4,8 s |
| C-w + caché + D | 100 | 0 | 63 ms | 246 ms | 73 | 67 | 9 | 4,6 s |
| C-w + caché + D | 200 | 0 | 50 ms | 460 ms | 69 | 63 | 4 | 4,3 s |
| C-w + caché + D | ninguno | 0 | 59 ms | 2.493 ms | 68 | 61 | 0 | 5,5 s |

- **Ninguna configuración cumple a la vez p99 ≤ 2 ms y espera ≤ 10 pasos con un hilo.** Los dos criterios chocan en los picos: 1.000 peticiones en un paso necesitan un tope ≥ 100 para esperar ≤ 10 pasos, y 100 búsquedas de C cuestan 50–150 ms.
- Con campos, el 95 % de los pasos no tiene trabajo de rutas (> 2 ms solo ≈ 70 de 1.440). Lo que queda son los picos y, sobre todo, el **ocio** (pasos 1.080–1.130): 4.000 paseos a sitios al azar alrededor de casa, todos distintos, sin caché ni campo posibles.
- Los campos reducen el tiempo de búsqueda del día de 9–14 s a 4–6 s; un día entero de rutas cuesta ~5 s de CPU frente a los 2,9 s que da el criterio (1.440 × 2 ms).
- A 1x (417 ms reales por paso) todo cabe con cualquier tope ≥ 25 salvo el pico sin tope; a 50x (8,3 ms) no.
- La reconstrucción de los 12 campos tras la tormenta: 2,0–4,9 s en total (fuera del paso). El paso de la tormenta (conectividad + vaciar caché + replanes): 7–35 ms.
- 8 km: los mismos números con C+D y C-w+D (p99 27–67 ms, espera 4–9 con tope ≥ 100); solo sube la conectividad de la tormenta (25 ms). Memoria máxima del proceso: 1,4 GB, casi todo del generador del terreno.

### M5 Hilos y determinismo (4 km, lotes en paralelo, mediana de 2 ejecuciones)
El lote del paso se resuelve en tres fases: (1) secuencial en orden de petición: componentes, caché y duplicados; (2) en paralelo, en trozos contiguos, un buscador por hilo; (3) secuencial en orden de petición: escribir en la caché y publicar.

| Config. | Tope | 1 hilo p99 / máx | 8 hilos p99 / máx | 24 hilos p99 / máx | Pasos > 8,3 ms (24 h) | Hash (1 = 8 = 24, dos ejecuciones) |
|---|---|---|---|---|---|---|
| C-w + D | 100 | 48 / 185 ms | 13,2 / 43 ms | 7,8 / 28 ms | 14 | idéntico (`530EEAA4…`) |
| C-w + D | 200 | 38 / 366 ms | 9,5 / 81 ms | 6,3 / 37 ms | 7 | idéntico |
| C-w + D | ninguno | 30 / 1.365 ms | 6,1 / 244 ms | **4,8** / 127 ms | 2 | idéntico |
| C + D | 200 | 56 / 391 ms | 10,6 / 88 ms | 7,4 / 51 ms | 8,5 | idéntico |
| A + caché | 200 | 199 / 1.323 ms | 43 / 284 ms | 34 / 159 ms | 237 | idéntico |

- **Determinismo: cumple.** El hash de todas las rutas del día (coste y vértices de giro, en orden de petición) es el mismo con 1, 8 y 24 hilos y en las dos ejecuciones, en las 27 filas; y coincide con el de M4 (secuencial). Los empates se resuelven por (f, id de celda) en el montículo; el paralelo no decide nada que dependa del orden de llegada.
- Ocho hilos dividen el p99 por 4–5; 24 hilos, por 6–8. **Ni con 24 hilos se llega a p99 ≤ 2 ms**; con 8 hilos y tope 200, 25 de 1.440 pasos pasan de 8,3 ms (los del ocio).

### M6 Memoria (estructuras de rutas)
| Estructura | 4 km | 8 km |
|---|---|---|
| Rejilla de rutas (lentitud Q10 ×2, muros, camino, ocupación: 7 B/celda) | 28 MB | 112 MB |
| Sectores de 16 (regiones, componentes, aristas) | 6,0 MB | 23,8 MB |
| Campos (12, radio 1 km) | 60 MB | 60 MB |
| Caché de un día (6.800–7.200 entradas, en vértices de giro) | 1,3–1,6 MB | ídem |
| Nodos de búsqueda por hilo (páginas de 16×16): jornada / ruta de 2 km / 5 km / inalcanzable sin componentes | 0,4 MB / 13 MB / — / 20 MB | 0,8 MB / 13 MB / 61 MB / 78 MB |
| **Total rutas** (sin nodos) | **≈ 96 MB** | **≈ 197 MB** (≤ 256 MB: cumple) |

## Hipótesis del análisis propio
- La ruta no depende del colono (colonos/transporte, regla 3): por eso una caché por par de celdas y los campos sirven a todos. Confirmado: 63 % de aciertos en la jornada.
- El coste por sentido (Tobler) obliga a dos campos por destino: confirmado; los dos cuestan lo mismo.
- Un pasillo de sectores con regiones de centroide basta para la ruta casi óptima: **solo a medias** (mediana ≤ 2,3 %, máximos de 13–36 %).
- La conectividad por sectores hace barato partir la tierra firme: confirmado (1,3–3,8 ms frente a 204–911 ms).

## Conclusión
**Resultado: parcial.** Respuesta a la pregunta:
- **Vecindad y primitivas:** 8 vecinos con diagonal de 2828 mm, muro como cara y diagonal solo con las cuatro caras de la esquina libres (ADR-0016 D10) funcionan en todas las opciones de coste variable y dan rutas válidas; **confirma D10**. Es lo que deja fuera a JPS.
- **Algoritmo:** A* entero con montículo (f, id) sobre la rejilla, **restringido a un pasillo de sectores** (C) para rutas largas. A sola no cabe (40–170 ms por ruta de 1–2 km); JPS da rutas inválidas.
- **Conectividad:** sectores de 16×16 (el trozo de ADR-0008) con regiones y componentes globales: «no hay ruta» en O(1) (TR-cam-003), partir la tierra firme en 1,7 ms a 4 km y 3,8 ms a 8 km (TR-cam-007: **cumple ≤ 4 ms**, justo a 8 km). Una tormenta que corta todo el agua de golpe cuesta 20–30 ms: no cabe en un paso.
- **Caché:** por par de celdas, vaciada con cada cambio de transitabilidad; 63 % de aciertos; 1,5 MB al día.
- **Campos de flujo** para comedores y almacenes (radio 1 km, 60 MB, ~150 ms cada uno fuera del paso): la ruta y el coste F4 salen en < 1 µs y son óptimos.
- **Determinismo:** cumple con 1, 8 y 24 hilos (mismo hash).
- **Lo que no cumple:** el presupuesto de rutas por paso (p99 ≤ 2 ms) en los picos de 1.000 peticiones simultáneas, ni con 24 hilos (4,8 ms), y el máximo de exceso de C (≤ 15 %). Ni la conectividad ni la memoria son el problema; lo es **el número de búsquedas distintas en un mismo paso** (sobre todo el ocio).

## ADR propuesto
**ADR-0014 «Rutas, conectividad y desplazamiento de colonos»** — opción recomendada (para que el usuario decida):
1. Rejilla de rutas propia de 7 B/celda (lentitud Q10 por celda calculada de superficie, agua y vegetación; muros por cara; camino; ocupación), actualizada por los comandos que cambian el suelo. Coste del paso en ms enteros por sentido con Tobler por tabla.
2. 8 vecinos con las primitivas de ADR-0016 D10.
3. Sectores de 16×16 con regiones, grafo de regiones y componentes globales; actualización por sectores tocados en la fase 1. Consulta de alcanzabilidad O(1) antes de toda búsqueda.
4. Búsqueda: A* entero (f, id) dentro de un pasillo de sectores del grafo de regiones (dilatación 1); sin pasillo para rutas cortas (< 2 sectores).
5. Campos de flujo «hacia» y «desde» para los destinos compartidos (comedores, almacenes y lo que el ADR-0015 declare), de radio en `data/`, reconstruidos fuera del paso tras un cambio; mientras tanto, la búsqueda normal.
6. Caché por par de celdas, vaciada (o invalidada por sectores, sin medir) con cada cambio de transitabilidad.
7. Cola de rutas FIFO con `rutas_max_por_paso` en `data/`, lote resuelto en tres fases (secuencial–paralelo–secuencial) en orden de petición; ruta publicada en vértices de giro (ADR-0010).
8. Para cumplir el presupuesto en los picos hace falta **al menos una** de estas, aún sin medir (siguiente iteración del spike o del soak):
   - **(a) tope por trabajo, no por número**: `rutas_max_por_paso` en nodos expandidos (determinista), con búsquedas que se reanudan en el paso siguiente. Recomendada.
   - (b) repartir los picos en el diseño (cada colono empieza su turno o su ocio con un desfase propio) → afecta a colonos/trabajo y ocio: `[PREGUNTA]`.
   - (c) paseos de ocio sin búsqueda: el destino del tramo lo elige el propio paseo sobre un campo local de la casa («desde casa», radio del paseo) → afecta a colonos/ocio.
   - (d) aceptar el presupuesto P9 solo a 1x y subir el tope de pasos con atraso a 50x (crédito de tiempo de ADR-0002).
9. La tormenta (o cualquier edición masiva) aplica la conectividad repartida en varios pasos o en su propio presupuesto, no dentro de los 4 ms.

**Alternativas:** (i) A* sin jerarquía + caché + campos: más simple, óptimo, pero 4–10 veces más caro por búsqueda (A+caché: p99 34 ms con 24 hilos). (ii) HPA* completo con costes precalculados entre entradas por sentido: acotaría mejor el exceso, pero cada cambio de barro o de camino recalcula aristas; sin medir. (iii) JPS: descartada (coste uniforme, rutas inválidas). (iv) Sectores de 32: ediciones y tormenta más baratas (7 ms a 4 km), pasillos más anchos; sin medir en rutas.

**Aporta a ADR-0015:** el coste de camino F4 a un destino compartido es una lectura del campo (≈ 4 ns), y la alcanzabilidad es la comparación de componentes (≈ 20 ns): la asignación a escala puede usar ambos sin búsquedas. Un destino no compartido necesita búsqueda (1–10 ms): la asignación no debe pedir F4 a muchos candidatos no compartidos en un mismo paso.

## Preguntas nuevas
- `[PREGUNTA: aplicada la recomendada — la diagonal junto a una celda ocupada sin muro se permite]` (modelo común).
- `[PREGUNTA: aplicada la recomendada — factores de la celda de destino; pendiente con la distancia real del paso]` (modelo común).
- `[PREGUNTA: aplicada la recomendada]` criterios de M1 (exceso ≤ 5 % / ≤ 15 %), M2 (≤ 100 MB de campos), M4 (p99 ≤ 2 ms, espera ≤ 10 pasos), M6 (≤ 256 MB) y tiempo máximo de una sesión.
- `[PREGUNTA]` Hardware de referencia de ADR-0002 P9: las cifras son de una máquina de 24 hilos; hay que repetir M4 y M5 allí.
- `[PREGUNTA]` ¿Exceso de coste de ruta aceptable (C llega al 36 % en algún par)? Si no, hace falta un pasillo mejor (costes de región por sentido) o una heurística de distancia a nivel de región.
- `[PREGUNTA]` ¿Los picos de turno y de ocio son simultáneos por diseño o cada colono puede llevar un desfase? (opción 8b).
- `[PREGUNTA]` ¿Puede el paseo de ocio elegir su tramo sobre un campo local en vez de pedir una ruta a un sitio al azar? (opción 8c).
- Pendiente (fuera de la lista cerrada): medir 8a, la invalidación de la caché por sectores, el reetiquetado incremental de componentes, sectores de 32 en rutas y la jornada en el equipo de referencia.

## Revisión
Sin revisar (sesión sin usuario). La revisa la sesión principal junto con ADR-0014.
