---
titulo: Spike — Rutas a escala (SP-6)
sistema: transversal
estado: borrador
fecha: 2026-12-02
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/10-sistemas/colonos/transporte/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/10-sistemas/logistica/transporte/especificacion.md, docs/10-sistemas/colonos/ocio/especificacion.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0016-geometria-compartida.md, docs/30-investigacion/spike-bucle-entidades.md, docs/30-investigacion/spike-terreno-agua-caminos.md]
origen: nuevo (SP-6 de vision-general.md)
resultado: pendiente   # pendiente | concluyente | parcial | no-concluyente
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

Cambios posteriores a los criterios: ninguno.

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

## Resultados
Pendiente.

## Hipótesis del análisis propio
Pendiente.

## Conclusión
Pendiente.

## ADR propuesto
Pendiente.

## Preguntas nuevas
Pendiente.

## Revisión
Pendiente.
