---
titulo: ADR-0015 — Índices espaciales, reservas y asignación a escala
sistema: transversal
estado: aprobado
fecha: 2026-12-07
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/rendimiento.md, docs/20-arquitectura/determinismo.md, docs/30-investigacion/spike-bucle-entidades.md, docs/30-investigacion/spike-rutas.md, docs/30-investigacion/spike-rutas-b.md, production/informes/decisiones-2026-12-07.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md, docs/40-decisiones/adr-0016-geometria-compartida.md, docs/10-sistemas/colonos/trabajo/especificacion.md, docs/10-sistemas/colonos/necesidades/especificacion.md, docs/10-sistemas/logistica/transporte/especificacion.md, docs/10-sistemas/logistica/almacenamiento/especificacion.md, docs/10-sistemas/produccion/recoleccion/especificacion.md, docs/10-sistemas/produccion/mineria/especificacion.md, docs/10-sistemas/produccion/zonas/especificacion.md, docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md, docs/10-sistemas/produccion/procesos-y-subproductos/especificacion.md, docs/10-sistemas/construccion/obras/especificacion.md, production/epics/entidades.md, docs/40-decisiones/adr-0028-asignacion-con-rutas.md, docs/20-arquitectura/revision-arquitectura-2026-12-06.md, production/informes/decisiones-2026-12-05.md]
sustituye:
---

# ADR-0015 — Índices espaciales, reservas y asignación a escala

**Aprobado por el usuario el 2026-12-07**, junto con ADR-0014, 0017, 0018, 0019 y 0028. Las recomendadas aplicadas quedan marcadas «asumida por el usuario al aprobar (2026-12-07)» y listadas en «Preguntas resueltas». Las notas de corrección siguientes son historial.

**Nota del 2026-12-17 (cambio de diseño aprobado por el usuario; no cambia la decisión).** La cobertura automática de puestos deja de ser global: solo corre dentro del alcance de un organizador en activo, y el resto de asignaciones son órdenes del jugador (`colonos/trabajo`, reglas 36 a 44). D5 sigue valiendo sobre ese conjunto menor. Al hacer la historia de asignación hay que comprobar el encaje de las clases y de la condición «solo si algo cambió» con los eventos nuevos (nombramiento, muerte del organizador, cambio de tope). TR-trab-008.

**Corregido y partido el 2026-12-06 (`sesion/corregir-adr`)** tras la revisión de arquitectura independiente ([`revision-arquitectura-2026-12-06.md`](../20-arquitectura/revision-arquitectura-2026-12-06.md): B1, I1, I3, I5 y G9) y las decisiones del usuario del mismo día (novena ronda de `production/informes/decisiones-2026-12-05.md`):
- **U1:** las reservas entre sistemas van **por comando**; D3 ya no propone el lote publicado.
- **U5:** el ADR se **parte**. Aquí queda lo que no depende de ADR-0014: D1 a D4, D5 sin la llegada, D7 a D9. **D6 (porteadores y fuentes por coste de camino) y la llegada de D5 («en el sitio») pasan a [ADR-0028](adr-0028-asignacion-con-rutas.md)**, que depende de ADR-0014 y de este. La numeración D1 a D9 y P1 a P11 se conserva para no romper las citas.
- **U3:** presupuesto provisional de 1 ms dentro del reparto 2 + 1 + 1 de los 4 ms del paso.

Lo decidido por el usuario va marcado «decidido por el usuario, 2026-12-06»; lo demás quedaba como recomendada aplicada, a la espera de la aprobación.

**Corregido el 2026-12-07 (`sesion/corregir-adr-spikes`)** con las cifras de SP-6b ([`spike-rutas-b.md`](../30-investigacion/spike-rutas-b.md), comprobaciones 6 y 7) y las decisiones del usuario de la ronda 11 ([`decisiones-2026-12-07.md`](../../production/informes/decisiones-2026-12-07.md): R3 y R9). Cambian D9, P9, el rendimiento, los riesgos y el criterio 8.

## Resumen
Trabajo, logística, recolección, minería, zonas, obras, ciclo de vida y ocio necesitan responder en cada paso a «qué hay cerca», «qué está libre» y «quién hace qué» con 500 colonos (medido con 1.000), miles de puestos y 10⁵ plantas, sin recorrer el mundo y con el mismo resultado en cualquier máquina. Se propone un juego pequeño de mecanismos comunes de `Simulation`: un índice espacial por trozo de 16 × 16 celdas, índices por clave mantenidos por evento, reservas como tablas de estado con liberación explícita (y por comando entre sistemas), asignación voraz exacta por clases de puestos, memoria de trabajo reutilizada por paso y una regla única de desempate por clave total. Lo que necesita el coste de camino o la llegada del colono (porteadores a viajes, fuente de una necesidad, «en el sitio») está en ADR-0028.

## Fecha de la decisión
2026-12-07, aprobado por el usuario (redacción del 2026-12-06).

## Última verificación
2026-12-06: contrastado con ADR-0002, 0003, 0004, 0006, 0008 y 0016 aprobados, con SP-2/SP-3 (`spike-bucle-entidades.md`) y con SP-6 (`spike-rutas.md`, PARCIAL). No usa APIs de Godot. Segunda pasada del mismo día: contrastado con la revisión de arquitectura, con `recursos-y-materiales` (regla 14 y CA-16), ADR-0003 D6 y la historia 008 de recursos, que D3 ya respeta sin cambios. Tras la partición, **este ADR no usa nada de ADR-0014**. 2026-12-07: contrastado con SP-6b (carga conjunta con rutas) y con R3 y R9.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-alm-003 | Consulta de huecos sin recorrer todos los almacenamientos en cada paso | Índice por clave (recurso, prioridad, id) mantenido por evento (D2) |
| TR-ltrans-001 | Demandas sin recorrer los almacenamientos; por recurso y prioridad, ordenado por nivel | Índice por clave de demandas (nivel, antigüedad, id), por evento (D2) |
| TR-rec-002 | Reserva de planta y de kilos con orden determinista; interfaz con trabajo y rutas | Tabla de reservas de recolección (D3); orden de concesión por clave (D8) |
| TR-rec-003 | Hueco con lo pendiente de acarreo, sin dependencias circulares | Contador propio de pendiente por pila, restado del hueco publicado (D4) |
| TR-rec-004 | Índice espacial de plantas elegibles por área y por pila | Índice por trozo y búsqueda por anillos desde la pila (D1) |
| TR-rec-007 | Capacidad y contenido de las zonas de explotación por franja; índice de plantas elegibles | Recuento en la frontera de franja sobre los trozos de la zona (D5); búsqueda de D1 filtrada por zona |
| TR-min-002 | Celdas elegibles por área, con recálculo al cambiar altura o agua | Búsqueda por anillos sobre celdas; trozos marcados por `TerrainChangeSet` y por el resumen del agua (D1) |
| TR-min-003 | Reserva de celdas con orden determinista | Tabla de reservas de minería (D3, D8) |
| TR-min-004 | Hueco con lo pendiente de acarreo | Igual que TR-rec-003 (D4) |
| TR-proc-006 | Índice de reservas por proceso y prioridad, por evento | Índice por clave (D2) sobre la tabla de reservas (D3) |
| TR-cam-006 | Prioridad entre reservas de existencias de varias obras | Por comando: el sistema de obras emite las reservas de todas sus obras en orden de prioridad, y su secuencia de emisión es la clave (D3; decidido por el usuario, U1) |
| TR-trab-001 | Coste de la cobertura voraz con cientos de colonos y miles de puestos | Clases de puestos intercambiables, montículo por clave y ejecución por evento, con resultado idéntico a evaluar todas las parejas (D5) |
| TR-trab-006 | Coste de FM5/F5a y F7; aforo, genéricos y capacidad al leerse | Contadores por zona mantenidos por evento; reparto solo en las fronteras de franja (D5) |
| TR-obras-002 | Publicar solo las plazas de los primeros tramos ejecutables | Cola ordenada de tramos ejecutables por obra, mantenida por evento; cada obra es una clase con su cabeza (D5) |
| TR-ciclo-004 | Búsqueda de sitio funerario; índice de candidatas | Contador de celdas libres por zona Bosque de difuntos y versión de zona; reintento solo si cambia la versión (D1) |
| TR-ciclo-008 | Punto de plantado en la celda y `distancia_min_m` | Punto fijo en la celda y consulta de radio al índice espacial (D1) |
| TR-zonas-002 | Local o general como evento, con un contador por zona | Contador derivado por zona (D2) |
| TR-zonas-005 | Aforo, genéricos y capacidad al leerse; contenido por franja | Contadores por evento y recuento en la frontera de franja (D5) |
| TR-edif-004 (coste) | Anegado por paso con cientos de edificios | Anillo exterior precalculado por edificio y lectura directa del resumen del agua (D7) |
| TR-riego-001 | Orden fijo de celdas y de colonos al repartir el riego | Regla de desempate por clave total (D8) |
| TR-ocio-001 | Rejilla de paseo: estructura, cálculo en la fase 3, recálculo de lo que cambia | Arreglo denso propio, celdas marcadas por evento y recálculo en el cierre por bandas (D7) |
| TR-ocio-008 | Jornada del día sin multiplicar el coste por paso | Columna fijada a las 00:00, leída sin cálculo (D7) |
| TR-veg-001, TR-zonas-001, TR-zonas-004 (partes que el registro remite a este ADR) | Índice espacial de plantas; consulta «celdas de una zona»; Bosque de difuntos | D1 (índice por trozo; lista de trozos por zona) |
| Premisa: simulación determinista | Mismo resultado con la misma semilla, con 1 y con N hilos y tras cargar | Índices derivados con test «reconstruido = incremental»; reservas en el hash; desempate por clave (D8) |
| Premisa: balance en `data/` | Sin valores de diseño en el código | Topes, radios y presupuestos de este ADR son constantes técnicas o parámetros de `data/` (D9) |

**Trasladados a ADR-0028 (U5):** TR-ltrans-002 (porteadores a viajes sin una ruta por pareja), TR-trab-005 («en el sitio») y el reparto de TR-nec-003 (fuente de una necesidad). De TR-nec-003 queda aquí solo el índice de existencias libres por recurso (D2), que ADR-0028 consulta.

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica (solo Simulation) |
| Ensamblado | Simulation |
| Capa | Base (mecanismos: índice por trozo, índice por clave, tabla de reservas, memoria de trabajo); Núcleo y Funcionalidad (su uso en cada sistema) |
| APIs de Godot usadas | Ninguna |
| Verificación | No aplica. .NET 8: arrays, `Span<T>`, `ArrayPool<T>`, structs `unmanaged` |
| Qué probar antes de dar por buena la decisión | Los criterios de validación 1 a 9. El coste lo midió SP-6b con carga sintética (D9): cabe en el paso normal; la cobertura del cambio de turno pasa del tope provisional de 3 ms y entra en el de R9 (5 ms) |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0002 (fases, orden de procesos, hash), ADR-0003 (comandos, dueño único), ADR-0004 (enteros y `double` deterministas), ADR-0006 (tablas, índices derivados), ADR-0008 (trozo de 16 × 16, capas de zona, `TerrainChangeSet`), ADR-0012 (guardado del estado nuevo), ADR-0016 (red y huellas). **Todos aprobados.** Ya no depende de ADR-0014 (decidido por el usuario, 2026-12-06, U5) |
| Permite | ADR-0028 (asignación con rutas: usa los índices de D2, la clave de D8 y las reservas de D3); las épicas de trabajo, logística, recolección, minería, zonas y obras en lo que publican o asignan sin coste de camino |
| Bloquea | entidades 011; recursos-y-materiales 013 (junto con rejilla y agua); el índice por trozo de la red de geometria-compartida; ADR-0028 |
| Nota de orden | Podía aprobarse antes que ADR-0014 (U5): todas sus dependencias están aprobadas. SP-6b ya está hecho (2026-12-07); se aprueba junto con ADR-0014 y ADR-0028 |

## Contexto
### Problema
SP-2 midió el suelo del paso (22–38 µs con 1.000 colonos) y dejó dicho que el techo lo ponen rutas y asignación. Las especificaciones aprobadas piden, en cada paso o por evento:
- **Consultas por posición:** planta elegible más cercana a una pila, celda de extracción elegible, celda libre más cercana, plantas dentro de `distancia_min_m`, celdas de una zona, sitio funerario.
- **Consultas por categoría:** almacenamientos con hueco por recurso y prioridad, demandas por nivel, reservas por proceso.
- **Reservas:** de existencias (recursos, regla 8), de planta y de kilos (recolección, regla 6), de celdas (minería), de sitio apartado (transporte).
- **Asignaciones:** colonos a puestos (trabajo, F4), porteadores a viajes (logística, regla 7), tareas de riego.

Hecho sin estructura, cada una es un producto: 1.000 colonos × 3.000 puestos son 3 millones de parejas; 500 recolectores × 10⁵ plantas, 5 × 10⁷ distancias. El presupuesto del paso entero es de 4 ms (ADR-0002 P9).

### Restricciones (técnicas, de rendimiento, de las premisas)
- **ADR-0006 D3 y D6:** todo índice es derivado, queda fuera del hash y del guardado, se reconstruye al cargar y tiene su test «reconstruido = incremental». Un índice basado en `Dictionary` solo se consulta, nunca se recorre. La fila no se guarda entre cambios estructurales. Ninguna regla usa «el primero que llega»: gana la clave menor.
- **ADR-0008 D5 y D6:** el trozo de 16 × 16 celdas (32 m) es ya la unidad del índice espacial de entidades, y la rejilla guarda por trozo la lista ordenada de las entidades con huella que lo tocan. Este ADR no puede elegir otra unidad para esas entidades sin sustituir ADR-0008.
- **ADR-0002 D4 y D11:** orden de procesos declarado (obras y logística publican puestos → trabajo asigna → necesidades → colonos/transporte → logística asigna viajes; zonas antes de «trabajo asigna»). Todo lo que influye en el futuro entra en el hash.
- **ADR-0003:** cada sistema escribe solo su estado; lo ajeno se pide por comando, aplicado en la fase 1 del paso siguiente en el orden total (paso, etapa, instante, origen, emisor, secuencia).
- **ADR-0004:** cantidades y tiempos en `long`; los `double` son deterministas con `DetMath`.
- **Especificaciones:** trabajo F4 exige que «el resultado no depende del orden en que se procesen los colonos» y que una caché «dé exactamente lo mismo que evaluar al momento»; recolección y logística desempatan por «menor identificador».
- **Especificación aprobada de recursos:** «las existencias cambian por comando […] nunca dentro de la fase del sistema que causa el cambio» (regla 14); dos consumidores que reservan lo mismo en un paso se atienden en el orden de los comandos (CA-16). La historia 008 (Reservas, Lista) lo implementa así.
- **Presupuestos:** paso normal p99 ≤ 4 ms sin el agua, con 1.000 colonos (ADR-0002 P9). Reparto provisional decidido por el usuario (2026-12-06, U3): 2 ms de rutas + **1 ms de índices, reservas y asignación (este ADR y ADR-0028)** + 1 ms del resto y de los mods; los pasos de frontera llevan tope propio. SP-6b propone un reparto provisional 3 + **0,5** + 0,5, válido solo con las salidas al pico de ADR-0014 (R1), que el usuario fijó como provisional (2026-12-07, R11); se reabre si el criterio 4 de ADR-0014 falla (D9). Equipo de referencia provisional: el portátil de los spikes (decidido por el usuario, 2026-12-07, R3).

### Spike
- **SP-2/SP-3** (`docs/30-investigacion/spike-bucle-entidades.md`, concluyente): paso sintético de 22–38 µs con 1.000 colonos; acceso por fila 2,6 ns; recorrido 1,2 ns por planta; **no incluye asignación ni índices** («es el suelo del coste, no su techo»). El control «primero que llega» dio hashes distintos según el almacenamiento: confirma la regla de la clave.
- **SP-6** (`docs/30-investigacion/spike-rutas.md`, PARCIAL): el coste de camino F4 a un destino compartido (comedor, almacén) se lee de un campo de flujo en ≈ 4 ns; la alcanzabilidad es una comparación de componentes (≈ 20 ns); una ruta a un destino no compartido cuesta 1–10 ms. Conclusión: «la asignación no debe pedir F4 a muchos candidatos no compartidos en un mismo paso» (ahora asunto de ADR-0028).
- **Ningún spike ha medido** el índice espacial, las reservas ni la asignación. Las estructuras propuestas son derivadas (se pueden cambiar sin tocar el hash ni los guardados), así que este ADR no pide un spike propio para aprobarse.
- **SP-6b** (segunda iteración del spike de rutas, que el usuario decidió hacer antes de aprobar ADR-0014) incluye en su jornada la carga de este ADR: cobertura por clases en los cambios de turno y recuento en las fronteras de franja, para decidir el reparto definitivo de los 4 ms (ADR-0014, «Spike», puntos 6 y 7). No condiciona la aprobación de este ADR; sí puede corregir D9.
- **Resultado de SP-6b** ([`spike-rutas-b.md`](../30-investigacion/spike-rutas-b.md), comprobación 6; portátil i7-13700HX, carga sintética de Anegado, índices por clave, necesidades y logística con 1.000 colonos, 60 clases y 3.000 puestos, montículo `PriorityQueue` de C#):
  - **Paso normal: PASS.** Índices y asignación p99 **0,22–0,28 ms** (0,25 de referencia) en todas las configuraciones, frente a ≤ 1 ms.
  - **Cambio de turno: FAIL frente al tope provisional de 3 ms.** Cobertura con los 1.000 colonos libres: **3,2 ms** (paso 420) y **3,3–4,8 ms** (paso 840). Cabe en el tope de 5 ms que el usuario fijó después (R9).
  - **Frontera de franja:** recuento de zonas < 0,4 ms; índices del paso ≤ 4,8 ms cuando coincide con otro pico.
  - No mide: la carga real de las especificaciones (es sintética), ni los colonos andando.

## Decisión
Las decisiones D1 a D9 están escritas con la opción recomendada aplicada, salvo las que el usuario ya decidió (D3 entre sistemas, la partición y el presupuesto provisional); cada una nombra sus alternativas, que se detallan en «Alternativas consideradas» y se repiten en «Preguntas abiertas».

### D1. Índice espacial: por trozo de 16 × 16 celdas
`[asumida por el usuario al aprobar (2026-12-07) — índice por trozo (P1)]`
- **Un solo nivel, el trozo de ADR-0008** (32 m; 15.625 trozos a 4 km, 62.500 a 8 km). Vale para las entidades con huella (ya decidido en ADR-0008 D6) y, con este ADR, para las puntuales: plantas y montones.
- **Contenido:** por trozo, la lista de **ids** de sus entidades, ordenada por id ascendente. Se guardan ids, no filas (ADR-0006 D3: la fila no sobrevive a una compactación). La fila se obtiene con `TryGetRow`.
- **Mantenimiento por evento:** la tabla avisa al índice de altas, bajas y cambios de celda, igual que a las columnas adjuntas (ADR-0006 D2). Las altas y bajas de una sección en paralelo llegan con los búferes ya combinados en orden de partición (ADR-0006 D7).
- **Contador por trozo y por consulta frecuente** (plantas, montones, celdas libres): permite saltar trozos vacíos. Recorrer todos los contadores del mapa son 15.625 lecturas (62.500 a 8 km): no hace falta un segundo nivel.
- **Búsqueda del más cercano (anillos):** desde el trozo del origen se visitan anillos de trozos por distancia de Chebyshev creciente. La búsqueda termina cuando la distancia mínima posible al anillo siguiente supera la del mejor candidato. El ganador es el mínimo de la clave (distancia, id) de D8, así que no depende del orden de visita.
- **Distancias en línea recta:** cuadrado de la distancia en mm², en `long`, entre puntos enteros. Sin raíz ni `double`.
- **Filtros en la consulta, no en el índice:** elegibilidad (especie, fruta, cota, agua), zona (lectura de la capa de zona de la celda, ADR-0008) y «no reservada» (D3) se evalúan sobre cada candidato. El índice no guarda copias de esos datos.
- **Pista de anillo vacío:** por (zona de explotación, pila, tipo) se recuerda el radio hasta el que ya no quedan candidatos. Es una caché derivada; se borra con cualquier evento que pueda crear candidatos (cierre del día, alta de planta, cambio de zona, liberación de reserva). Debe dar el mismo resultado que buscar desde cero (test).
- **Celdas (minería, celda libre, sitio funerario):** la misma búsqueda por anillos, recorriendo las celdas del trozo en orden canónico. Lo que cambia la elegibilidad de una celda marca su trozo: `TerrainChangeSet` (ADR-0008 D7) y el resumen del agua publicado en 2c.
- **Celdas de una zona:** por zona, la lista ordenada de trozos que toca y el número de celdas en cada uno (derivado; se actualiza con los comandos de zona). Las celdas se enumeran en orden canónico leyendo la capa dentro de esos trozos.
- **Sitio funerario (TR-ciclo-004, 008):** por zona Bosque de difuntos, un contador de celdas libres viables y una versión de zona que sube al cambiar la zona o al plantar en ella. Un difunto pendiente solo reintenta si la versión cambió. `[asumida por el usuario al aprobar (2026-12-07) — el árbol se planta en el centro de la celda (P1b)]`: así la viabilidad es una propiedad de la celda y se puede contar; `distancia_min_m` se comprueba con una consulta de radio al índice.
- **Red de caminos y canales (ADR-0016):** sus tramos usan la lista por trozo de ADR-0008 D6. Este ADR no añade otra estructura.

### D2. Índices por clave, mantenidos por evento
`[asumida por el usuario al aprobar (2026-12-07) — marcar y refrescar en un punto fijo (P2)]`
- Un **índice por clave** es un arreglo ordenado por una clave compuesta que acaba en un id: huecos (recurso, prioridad descendente, id de almacenamiento), demandas (nivel, paso de nacimiento, id de demanda), reservas de proceso (proceso, prioridad, id), puestos vacantes (D5). Se recorre siempre en orden de clave.
- **Evento = marca.** El dueño del dato, al cambiarlo, marca la entidad como sucia en el índice. No recalcula nada en ese momento.
- **Refresco en un punto fijo:** cada índice se refresca en un punto declarado del orden de ADR-0002 D4, antes de sus consumidores: se recalculan solo las entradas marcadas, en orden de id, y se recolocan. Un paso sin marcas no cuesta nada.
- **Qué punto** `[asumida por el usuario al aprobar (2026-12-07) — proceso propio solo cuando el índice lo lee otro sistema (P2b)]`:
  - un índice que **solo lee su dueño** (demandas de logística, vacantes por clase de trabajo, reservas de recolección y de minería) se refresca al empezar el proceso de su dueño que lo consulta; no añade procesos;
  - un índice que **lee otro sistema** tiene un proceso de refresco propio de su dueño, con identificador y aristas. Son dos:

| Proceso | Fase | Dueño | Refresca | Después de | Antes de | Nuevo |
|---|---|---|---|---|---|---|
| `storage.indexes` | 2 | almacenamiento | huecos por (recurso, prioridad, id) y el hueco publicado de D4 | `water.publish`, `buildings.publish` | `logistics.posts`, `worksites.posts`, `work.assign`, `needs.step`, `logistics.trips` | **Sí** |
| `resources.indexes` | 2 | recursos | existencias libres por recurso; reservas por objetivo y por titular | `water.publish`, `buildings.publish` | `logistics.posts`, `worksites.posts`, `work.assign`, `needs.step`, `logistics.trips` | **Sí** |

  Los dos faltan en la lista dorada de ADR-0002 D4 (hoy 32 procesos): las filas las añade la sesión principal con una nota posterior en ADR-0002 (ver «Migración»). Entre sí no tienen arista: los ordena el desempate ordinal del identificador. Como las existencias y las reservas solo cambian por comando en la fase 1 (recursos, regla 14), lo que estos procesos dejan vale para toda la fase 2.
- **Contadores por evento** (elementos que no son almacenamiento por zona, TR-zonas-002; contenido por zona): el mismo patrón con una suma en vez de un arreglo.
- **Oráculo:** todo índice tiene una función que lo construye desde cero recorriendo las tablas. Es la que se usa al cargar y la que compara el test «reconstruido = incremental».
- Un `Dictionary` puede acompañar al arreglo para la búsqueda puntual; no se recorre nunca.

### D3. Reservas: tablas de estado con liberación explícita
`[asumida por el usuario al aprobar (2026-12-07) — tabla de reservas del dueño y liberación por evento (P3)]`
- **Una reserva es estado**, no un índice: decide el futuro, entra en el hash y en el guardado (ADR-0002 D11). Vive en una **tabla de reservas** (ADR-0006) del sistema dueño de lo reservado: recursos (existencias), recolección (plantas y kilos), minería (celdas), logística (sitio apartado).
- **Fila:** id de reserva, titular (tipo, id), objetivo (id o índice de celda), cantidad en `long` (0 si es exclusiva) y paso de concesión. Es la **única fuente de verdad**: el titular guarda el id de su reserva, no una copia de lo reservado.
- **Índices derivados** sobre la tabla: por objetivo (¿está libre?, ¿cuánto queda?) y por titular (¿qué tiene este colono?). Siguen D2.
- **Concesión dentro del propio sistema** (el recolector que reserva una planta de recolección, el minero una celda de minería): en el proceso del dueño en la fase 2 y en orden de clave (D8).
- **Concesión entre sistemas: por comando. Decidido por el usuario, 2026-12-06 (U1).** Un sistema que reserva algo de otro dueño (una obra, un proceso o una necesidad que reserva existencias de recursos) **emite un comando de reserva** (ADR-0003 D6); el dueño lo aplica en la fase 1 del paso siguiente, en el orden total de los comandos, y concede o rechaza con lo que haya en ese momento. Es lo que ya dicen `recursos-y-materiales` (regla 14, casos límite, CA-16), ADR-0003 D6 y la historia 008 de recursos: **este ADR no cambia ninguno de los tres.**
  - **La prioridad es el orden de emisión del consumidor.** El sistema que reserva para varios titulares (obras, para todas sus obras) recorre sus peticiones en su orden de prioridad (la clave de D8: criterios de su especificación y, al final, id) y emite los comandos en ese orden; como la clave de orden de ADR-0003 acaba en (emisor, secuencia), su secuencia de emisión dentro del paso **es** su prioridad. Así se cumple TR-cam-006 sin mecanismo nuevo. La clave de prioridad entre obras la fijan las especificaciones de caminos y obras.
  - **Límite aceptado:** entre **sistemas emisores distintos** (obras frente a necesidades o a un mod) manda el orden fijo de emisores de ADR-0003, no una prioridad de diseño.
  - Un comando rechazado (ya no quedan existencias) no deja nada pendiente en el dueño: el consumidor lo ve en el paso siguiente y vuelve a pedir si sigue queriéndolo. No hay «antigüedad» de petición que guardar.
  - No hay un segundo camino: mods, necesidades y obras reservan todos por comando.
- **Liberación: siempre una operación del dueño, por una causa de una lista cerrada:** fin del trabajo, cancelación, el objetivo deja de existir o de ser elegible, el titular deja de existir o pierde el puesto. Si la causa está en el estado del dueño, libera en su proceso. Si está en otro sistema (muere el colono), ese sistema emite un comando de origen Sistema, que se aplica en la fase 1 del paso siguiente (ADR-0003).
- **Sin caducidad.** Una reserva no vence por tiempo.
- **Invariante «sin huérfanas»:** al final de cada paso, toda reserva tiene titular vivo o un comando de liberación pendiente, y todo titular que cita una reserva la encuentra. Se comprueba en tests y en el soak; en una partida normal no se repara nada en silencio (una reparación cambiaría el estado sin causa).

### D4. Hueco con lo pendiente de acarreo
`[asumida por el usuario al aprobar (2026-12-07) — contador propio del productor (P4)]`
- Recolección y minería llevan, por pila de destino, la suma de **lo suyo pendiente de llegar**: lo talado o extraído sin recoger y lo que sus trabajadores llevan en la mano. Es un contador derivado de su propio estado (D2).
- `hueco efectivo = hueco publicado por almacenamiento al empezar la fase 2 − pendiente propio`. La lectura va en un solo sentido: almacenamiento no lee nada de recolección ni de minería. No hay ciclo.
- Dos productores con la misma pila no ven lo pendiente del otro. El exceso lo absorbe la regla de destino sin hueco de cada especificación (montón junto a la pila); no se pierde nada.

### D5. Asignación de trabajo: clases de puestos, por evento, exacta
`[asumida por el usuario al aprobar (2026-12-07) — clases y montículo, con la evaluación completa como oráculo (P5)]`
- **Clase de puestos:** puestos intercambiables para F1, es decir, con la misma categoría, atributo principal y secundario, nivel de prioridad y marca de aprendiz. `idoneidad(c, p)` vale lo mismo para todos los puestos de una clase (F1 no usa nada propio del puesto). Si una especificación añade a F1 un dato del puesto, la clase se parte por ese dato.
- **Vacantes por clase:** arreglo de ids de puesto vacantes, ascendente (D2). La **cabeza** es el de menor id. De una obra solo cuenta la cabeza de su cola (F4).
- **Algoritmo:** por cada nivel de prioridad, un montículo de parejas (colono libre, clase con vacantes) con clave (idoneidad descendente, id de colono, id de la cabeza de la clase). Se saca la mejor, se confirma el colono en la cabeza, se retira el colono y avanza la cabeza. Las entradas viejas se descartan al salir. Coste: O(L × K × log) con L colonos libres y K clases, frente a O(L × V) parejas con V vacantes.
- **Exactitud:** el resultado es el de ordenar todas las parejas por la clave de F4 (idoneidad, id de colono, id de puesto). La evaluación completa se conserva como oráculo y un test con casos aleatorios compara los dos.
- **Por evento:** la cobertura solo se ejecuta si hay colonos libres y vacantes y algo cambió desde la última vez (vacante nueva, colono liberado, cambio de prioridad, cierre del día). Un paso sin cambios no la ejecuta.
- **Caché de idoneidad:** por (colono, clase), el `double` que da F1. Se invalida al cerrar el día y cuando cambia un atributo o una habilidad del colono. Guarda el resultado de la misma función con las mismas entradas, así que es idéntico bit a bit. Comparar ese `double` «tal como sale» solo es válido entre equipos si F1 se calcula con las operaciones deterministas de ADR-0004: sumas, productos y divisiones IEEE en orden fijo y **`DetMath` para toda función no exacta** (potencias, exponenciales, logaritmos); nunca `System.Math` para ellas (revisión, G9).
- **Obras (TR-obras-002):** cada obra mantiene por evento la cola ordenada de sus tramos ejecutables y publica solo las plazas de los primeros, hasta el número de colonos asignables. No recorre los demás tramos.
- **Zonas (TR-trab-006, TR-zonas-005, TR-rec-007):** aforo, genéricos y capacidad se calculan de contadores por evento (D2) y **solo se leen para decidir en las fronteras de franja** y en los eventos que nombran las especificaciones. El contenido de una zona de explotación se recuenta en esa frontera sobre sus trozos (D1). Lo que resulta (el reparto de genéricos) es estado de trabajo y zonas; la capacidad no se guarda. Como nada decide con ella a media franja, una partida cargada a media franja continúa igual.
- **«En el sitio» (TR-trab-005): trasladado a ADR-0028 D1** (U5). Necesita la llegada del colono como dato legible, que es de ADR-0014 D10. Nada de lo que queda en D5 la usa: la cobertura decide quién ocupa qué puesto, no si ya ha llegado.

### D6. Porteadores a viajes sin una ruta por pareja — trasladada a ADR-0028
**Decidido por el usuario, 2026-12-06 (U5):** esta decisión entera (porteador de menor coste de camino, campo o cota inferior, peticiones de coste, fuente de una necesidad y su reparto, P6 y P10) depende del contrato de ADR-0014 y pasa a [ADR-0028](adr-0028-asignacion-con-rutas.md), D2 a D5. Lo que aquí queda y ADR-0028 usa: el índice de demandas y el de existencias libres (D2), las reservas por comando (D3) y la clave de desempate (D8).

### D7. Lo que se calcula entero porque cabe, y lo diario
- **Anegado (TR-edif-004):** `[asumida por el usuario al aprobar (2026-12-07) — evaluar todos los edificios cada paso (P7b)]` cada edificio tiene la lista precalculada de las celdas de su anillo exterior (derivada; se rehace al cambiar la huella). Cada paso se leen del resumen del agua, en orden de id de edificio. Estimación: 300 edificios × 40 celdas = 12.000 lecturas, decenas de µs. Si la medida supera su parte del presupuesto, se pasa a evaluar solo los edificios de trozos con agua cambiada.
- **Rejilla de paseo (TR-ocio-001):** arreglo denso propio de lado `lado_celda_paseo_m` (validado como múltiplo del lado de celda). Los cambios de terreno, vegetación y edificios marcan sus celdas de paseo; en el cierre del día (fase 3) se recalculan solo las marcadas, por bandas (ADR-0002 D6). Como se fija en el cierre y se usa todo el día, es **estado de ocio**: entra en el hash y en el guardado.
- **Jornada del día (TR-ocio-008):** una columna por colono, escrita a las 00:00 por su dueño y leída sin cálculo. Se publica a la vista solo cuando cambia (ADR-0010).
- **Riego (TR-riego-001):** las celdas con tarea se recorren por (prioridad de la especificación, índice de celda) y los colonos por id; el emparejamiento sigue D8.

### D8. Desempate: clave total que acaba en id
`[asumida por el usuario al aprobar (2026-12-07) — mínimo de una clave total (P8)]`
- **Toda elección entre candidatos es el mínimo de una clave total:** primero los criterios de la especificación, en su orden; al final, los ids que hagan falta para que no haya dos candidatos iguales.
- **Ids de tablas distintas** se ordenan por (ordinal del tipo de entidad, id). Las celdas, por índice canónico (ADR-0008 D1).
- **Criterios en enteros siempre que existan:** distancia en línea recta como cuadrado en mm² (`long`); coste de camino en ms (`long`, SP-6); cantidades en su unidad entera. Un criterio en `double` (idoneidad) se compara tal como sale de su función; no se redondea ni se compara con tolerancia.
- **Varios solicitantes en el mismo paso, dentro de un sistema:** las peticiones se ordenan por su clave (la de la especificación y el id del solicitante) y se resuelven una a una; cada concesión se ve en la siguiente. Recorrer los colonos por id ascendente es un caso de esta regla. **Entre sistemas** el orden es el de los comandos (D3): quien emite ordena sus comandos con esta misma regla.
- El resultado de una búsqueda o asignación no puede depender del orden de visita de trozos, de la disposición en memoria, del número de hilos ni de `GetHashCode`.
- No se desempata con azar. Las especificaciones leídas dicen «menor identificador».

### D9. Memoria de trabajo por paso, hilos y presupuesto
- **Memoria de trabajo:** `[asumida por el usuario al aprobar (2026-12-07) — búferes propios de cada proceso, reutilizados (P7)]` las estructuras que solo viven dentro de un paso (candidatos, montículos, listas de comandos por emitir) son búferes del proceso que las usa, vaciados al empezar y reutilizados. No son estado, no se guardan y no se leen en el paso siguiente. En régimen estable un paso no reserva memoria gestionada.
- **Hilos:** los procesos de este ADR corren en serie en el hilo de simulación. Si una medida lo pide, se paralelizan con las particiones fijas de ADR-0006 D7 y búferes combinados en orden de partición; nunca de otro modo.
- **Presupuesto del paso normal.** Índices, reservas y asignación de todos los sistemas (este ADR y ADR-0028), con 1.000 colonos, 3.000 puestos, 300 almacenamientos y 10⁵ plantas: **≤ 1 ms p99** por U3 (2026-12-06, provisional). SP-6b midió **0,25 ms p99** (0,22–0,28) con carga sintética y propone bajar la parte a **0,5 ms** dentro de un reparto 3 + 0,5 + 0,5 que solo vale con las salidas al pico de ADR-0014 (R1). **Decidido por el usuario, 2026-12-07 (R11): 0,5 ms p99**, provisional, a medir con la primera historia de rutas. Las cifras son del portátil, equipo de referencia provisional (R3).
- **Pasos de frontera (decidido por el usuario, 2026-12-07, R9, como propuesta provisional):** en el cambio de turno y en la frontera de franja, **índices ≤ 5 ms** (más el lote de rutas con sus topes, que es de ADR-0014). No cuentan en el p99 del paso normal y su número por día lo fijan las especificaciones (2 turnos y 7 franjas en la jornada de SP-6b). Sustituye al tope provisional de 3 ms de este borrador, que la cobertura no cumplía (3,2–4,8 ms medidos con 1.000 colonos libres). El margen es pequeño (4,8 frente a 5): si la carga real lo supera, la salida es la alternativa 10 (repartir la cobertura con tope, cambia F4) o un montículo propio en vez de `PriorityQueue`. La sesión principal anota los topes en `rendimiento.md` con una nota posterior en ADR-0002.
- **Parámetros:** los tamaños iniciales de búfer y el lado del trozo son constantes técnicas (el segundo, de ADR-0008). Todo tope que cambie el resultado de la partida (por ejemplo, un máximo de rutas pedidas por asignación) va a `data/`.

### Diagrama
```
              ESTADO (hash y guardado)                      DERIVADO (se reconstruye)
  tablas de entidades (ADR-0006) ──altas, bajas, celda──►  índice por trozo: ids por trozo + contadores
  tablas de reservas  (D3)       ──marca────────────────►  índices por clave: por objetivo, por titular,
  almacenamientos, demandas, puestos ──marca────────────►  huecos, demandas, vacantes por clase
  capas de zona (ADR-0008)       ──comando de zona──────►  trozos por zona, contadores por zona

  Fase 1 del paso k: comandos de reserva y de liberación emitidos en k − 1, en el orden total de ADR-0003
     (la secuencia de emisión del consumidor es su prioridad)

  Fase 2 del paso k (orden de ADR-0002 D4):
   storage.indexes, resources.indexes ─► zones.allocation (solo en frontera de franja)
     ─► worksites.posts, logistics.posts ─► work.assign (clases + montículo, si hay cambios)
     ─► needs.step ─► settler_transport.step ─► logistics.trips (ADR-0028)
   cada dueño refresca al empezar su proceso los índices que solo lee él;
   quien reserva algo ajeno emite su comando, que se aplica en la fase 1 de k + 1

  elección = mínimo de (criterios de la especificación en enteros…, id)   ← nunca el orden de visita
```

### Interfaces
Internas de `Simulation` (no son ModApi). Nombres provisionales hasta la primera historia.
```csharp
namespace TheGrass.Simulation.Indexing;

// Derived: rebuilt on load, never hashed. Ids ascending inside each chunk.
public sealed class ChunkIndex<TId> where TId : unmanaged, IComparable<TId>
{
    public void Add(int chunk, TId id);
    public void Remove(int chunk, TId id);
    public void Move(int fromChunk, int toChunk, TId id);
    public ReadOnlySpan<TId> InChunk(int chunk);
    public int CountIn(int chunk);
}

// Ring search around an origin. The winner is the minimum of (squared distance in mm², id):
// independent of the visiting order.
public static class NearestSearch
{
    public static bool TryFindNearest<TId, TFilter>(
        ChunkIndex<TId> index, CellPoint origin, ref TFilter filter, out TId best)
        where TId : unmanaged, IComparable<TId>
        where TFilter : struct, ICandidateFilter<TId>;
}

// Sorted by a composite key that ends in an id. Owners mark; a declared process refreshes.
public sealed class KeyedIndex<TKey, TId> where TKey : unmanaged, IComparable<TKey>
{
    public void MarkDirty(TId id);
    public void Refresh<TSource>(ref TSource source) where TSource : struct, IKeySource<TKey, TId>;
    public ReadOnlySpan<TKey> Keys { get; }
}

// State: hashed and saved through its owner's IHashableState. One table per owning system.
public readonly record struct ReservationId(long Value);
public struct Reservation
{
    public EntityRef Holder;      // (entity kind, id)
    public long Target;           // entity id or canonical cell index
    public long Quantity;         // 0 = exclusive
    public long GrantedAtStep;
}
public enum ReleaseCause { Completed, Cancelled, TargetGone, TargetNotEligible, HolderGone, HolderReassigned }

// Per-process scratch memory: cleared at the start of the step, never read across steps.
public sealed class StepScratch<T> where T : unmanaged
{
    public Span<T> Rent(int length);
    public void Reset();
}
```
ModApi no expone índices, reservas ni asignación. Lo que un mod consulta o pide es de ADR-0021; desde un mod, reservar o liberar es un comando.

### Pautas de implementación
- **Debe:** todo índice de este ADR es derivado, tiene una función que lo construye desde cero y un test «reconstruido = incremental».
- **Debe:** el índice espacial se organiza por el trozo de ADR-0008 y guarda ids en orden ascendente, nunca filas.
- **Debe:** toda elección entre candidatos es el mínimo de una clave total que acaba en id; las distancias en línea recta se comparan como cuadrados en `long`.
- **Debe:** una búsqueda por anillos termina solo cuando ningún trozo sin visitar puede mejorar al mejor candidato.
- **Debe:** los índices por clave se refrescan en un punto declarado del orden de ADR-0002 D4, antes de sus consumidores: en `storage.indexes` y `resources.indexes` los que lee otro sistema; al empezar el proceso de su dueño los demás.
- **Debe:** toda reserva vive en la tabla de reservas de su dueño, entra en el hash y en el guardado y se libera por una causa de la lista cerrada.
- **Debe:** una reserva sobre el estado de otro sistema se pide por comando; el sistema que reserva para varios titulares emite sus comandos en su orden de prioridad.
- **Debe:** las peticiones de reserva que un dueño resuelve en su propio proceso se atienden en orden de clave, una a una.
- **Debe:** la idoneidad (F1) se calcula con operaciones deterministas y `DetMath` para toda función no exacta (ADR-0004).
- **Debe:** la cobertura de vacantes por clases da el mismo resultado que la evaluación de todas las parejas, y un test los compara.
- **Debe:** asignación y cobertura se ejecutan solo si algo cambió desde la última vez.
- **Debe:** toda caché (idoneidad, anillo vacío) devuelve exactamente lo que daría calcular al momento y declara qué eventos la invalidan.
- **Debe:** la memoria de trabajo de un paso se reutiliza; en régimen estable el paso no reserva memoria gestionada.
- **No debe nunca:** recorrer todas las entidades de una tabla, todos los almacenamientos o todas las celdas de una zona en un proceso por paso para responder a una consulta que tiene índice.
- **No debe nunca:** resolver una elección por orden de llegada, de visita, de hilo o de `GetHashCode`, ni con tolerancia sobre un `double`.
- **No debe nunca:** guardar en un índice una copia de datos de elegibilidad que tengan otro dueño.
- **No debe nunca:** caducar una reserva por tiempo ni reparar una reserva huérfana fuera de un test.
- **No debe nunca:** escribir un sistema en la tabla de reservas de otro, ni resolver un dueño reservas ajenas leyendo peticiones publicadas en la fase 2: entre sistemas, solo comandos.
- **No debe nunca:** leer en un paso la memoria de trabajo de otro paso, ni decidir a media franja con la capacidad de una zona.

## Alternativas consideradas
### Alternativa 1 (P1): índice espacial por celda
- **Descripción:** una cabeza de lista por celda de 2 m y un enlace por entidad.
- **Pros:** consultas de radio pequeño (`distancia_min_m`) sin filtrar; acceso directo «qué hay en esta celda».
- **Contras:** 16 MB a 4 km y 64 MB a 8 km solo de cabezas, casi todas vacías con 10⁵ plantas; la búsqueda del más cercano recorre 256 veces más cubos; pone una segunda unidad junto a la de ADR-0008 D5.
- **Por qué no se recomienda:** el caso caro es «el más cercano lejos», no «el vecino inmediato». Los montones ya tienen su índice por celda (ADR-0006 D4) para el acceso directo.

### Alternativa 2 (P1): cuadrícula gruesa (64–128 m) o jerárquica
- **Descripción:** cubos mayores que el trozo, o dos niveles (trozo y sector).
- **Pros:** menos cubos que saltar en un mapa vacío; el nivel alto resume zonas enteras.
- **Contras:** más candidatos por cubo que filtrar en un bosque denso (un cubo de 128 m puede tener miles de plantas); el segundo nivel es más código y otro test de reconstrucción.
- **Por qué no se recomienda:** recorrer los contadores de todos los trozos ya es barato (15.625 lecturas). Se puede añadir un nivel después sin tocar el estado, porque el índice es derivado.

### Alternativa 3 (P2): reconstruir los índices por clave en cada paso
- **Descripción:** sin marcas; cada paso se recorren almacenamientos, demandas y puestos y se ordena.
- **Pros:** lo más simple; sin riesgo de índice desfasado; es el oráculo que hay que escribir de todos modos.
- **Contras:** coste fijo en todos los pasos (120 por segundo a 50x), aunque no cambie nada; contradice la letra de TR-alm-003 y TR-ltrans-001.
- **Por qué no se recomienda:** con cientos de almacenamientos podría caber (sin medir), pero el coste crece con la colonia y no con la actividad. Queda como salida si el mantenimiento por evento da problemas.

### Alternativa 4 (P2): actualizar el índice en cada cambio, al momento
- **Pros:** el índice está siempre al día, sin proceso de refresco.
- **Contras:** un dato que cambia varias veces en un paso recoloca su entrada cada vez; el consumidor puede ver el índice a medio actualizar dentro de un proceso; más difícil de probar.
- **Por qué no se recomienda:** el punto fijo de refresco hace visible en la lista de procesos quién ve qué.

### Alternativa 5 (P3): reservas derivadas de la tarea del titular
- **Descripción:** no hay tabla. Cada colono guarda su objetivo (planta, kilos, celda) y «reservado» se deduce recorriendo los objetivos.
- **Pros:** no puede haber reservas huérfanas: si el colono muere, la reserva desaparece con él.
- **Contras:** no sirve para titulares que no son colonos (una obra o un proceso que reserva existencias); el reparto libre, reservado y comprometido de recursos es estado en su especificación; habría dos mecanismos.
- **Por qué no se recomienda:** un solo mecanismo para todas las reservas. La ventaja se recupera con el invariante «sin huérfanas».

### Alternativa 6 (P3): reservas con caducidad
- **Descripción:** toda reserva vence a los N pasos si no se renueva.
- **Pros:** una fuga se cura sola.
- **Contras:** añade un valor de diseño; un viaje largo o una espera por agua pueden perder la reserva sin motivo visible; renovar cuesta en cada paso; tapa los errores en vez de mostrarlos.
- **Por qué no se recomienda:** el jugador vería trabajos abandonados sin causa.

### Alternativa 7 (P3b): reservas entre sistemas por peticiones publicadas y resueltas en lote
Era la recomendada de este borrador hasta la revisión del 2026-12-06. **Descartada por el usuario (U1); la elegida, por comando, está en D3.**
- **Descripción:** el consumidor publica su petición en la fase 2 y el dueño las resuelve todas juntas en su proceso, ordenadas por (prioridad del consumidor, antigüedad, id). Sin comando.
- **Pros:** la prioridad entre sistemas emisores distintos se expresa en la clave.
- **Contras** (revisión, B1): contradice `recursos-y-materiales` (regla 14 y CA-16), ADR-0003 D6 y la historia 008, que está Lista; deja dos caminos para reservar lo mismo (mods y necesidades por comando, obras por lote) con resultados distintos; la «antigüedad» exige que la petición sea estado entre pasos; no gana latencia, porque el lote se resuelve al final de la fase 2 y la reserva se ve en k + 1, igual que con un comando. Exigiría `/propagate-design-change` en recursos, una nota en ADR-0003 y reescribir la historia 008.
- **Variante (U1 c): comando que solo anota la petición y lote del dueño en la fase 2.** Respeta ADR-0003 y da prioridad entre sistemas; cuesta un paso más y también cambia la regla 14.

### Alternativa 8 (P4): apartar sitio en el almacenamiento por comando
- **Descripción:** el recolector aparta hueco en la pila antes de talar, como el porteador con su sitio apartado.
- **Pros:** el hueco es exacto también con varios productores.
- **Contras:** un comando y un paso de espera por cada tala; almacenamiento pasa a depender del ritmo de recolección; más reservas vivas que vigilar.
- **Por qué no se recomienda:** el exceso ya tiene salida en las especificaciones.

### Alternativa 9 (P5): evaluar todas las parejas, solo por evento
- **Descripción:** F4 tal cual, pero ejecutada solo cuando algo cambia.
- **Pros:** es literalmente la especificación; sin clases ni montículo.
- **Contras:** con pocos colonos libres cabe (10 × 3.000 parejas), pero el inicio de la partida, un cambio de prioridades o el fin de una obra grande dejan cientos libres a la vez: del orden de 10⁶ parejas en un paso.
- **Por qué no se recomienda:** el pico cae en los mismos pasos que los picos de rutas (SP-6). Se conserva como oráculo.

### Alternativa 10 (P5): repartir la cobertura en varios pasos con un tope
- **Pros:** coste por paso acotado por construcción.
- **Contras:** el tope decide quién espera: es un valor de diseño nuevo y cambia el resultado de F4 («se confirma la primera y se repite»); colonos parados unos pasos sin causa visible.
- **Por qué no se recomienda:** cambia una especificación aprobada.

### Alternativas 11 a 13 (P5b y P6): trasladadas a ADR-0028
«En el sitio» por prueba espacial, porteador por distancia en línea recta y un campo de flujo por origen de demanda se discuten ahora en ADR-0028, «Alternativas consideradas».

### Alternativa 14 (P7): memoria de trabajo nueva en cada paso, o una arena común
- **Nueva en cada paso:** simple, pero basura gestionada 120 veces por segundo a 50x y pausas del recolector en el hilo de simulación.
- **Arena común del paso:** una sola reserva y vaciado al final; pero un proceso puede quedarse con un tramo que otro reutiliza, y el error no se ve.
- **Por qué no se recomiendan:** los búferes por proceso cuestan lo mismo que la arena y cada uno tiene un dueño.

### Alternativa 15 (P7b): Anegado solo en edificios con agua cambiada
- **Pros:** coste proporcional al agua que se mueve.
- **Contras:** necesita la relación trozo → edificios y que el agua publique qué trozos cambiaron; un fallo deja un edificio anegado sin evaluar.
- **Por qué no se recomienda de entrada:** la evaluación completa se estima en decenas de µs. Queda como segundo paso si la medida lo pide.

### Alternativa 16 (P8): desempate con azar con semilla
- **Pros:** reparte los empates; el colono de menor id no gana siempre.
- **Contras:** las especificaciones dicen «menor identificador»; cada desempate gasta una tirada con su clave (ADR-0005); más difícil de leer en un test.
- **Por qué no se recomienda:** cambia especificaciones aprobadas.

### Alternativa 17 (P9): spike propio antes de aprobar
- **Descripción:** un SP de asignación e índices con la carga de SP-6 antes de decidir.
- **Pros:** cifras antes de comprometer el presupuesto.
- **Contras:** retrasa las épicas de trabajo y logística; las estructuras son derivadas y se pueden cambiar después sin tocar guardados ni hash.
- **Por qué no se recomienda:** el riesgo de equivocarse es barato de corregir. La medida conjunta ya está prevista sin spike propio: SP-6b lleva la carga de este ADR (U3).

### Otras opciones de presupuesto (U3)
- **Fijar ya 2 + 1 + 1 y exigir ≤ 2 ms en los pasos de recuento:** 2 + 2 + 0,4 = 4,4 ms; sigue sin caber del todo.
- **Subir P9 a 6 ms:** a 50x deja 2,3 ms de margen por paso; cambia un presupuesto aprobado.
- **Elegida por el usuario:** reparto provisional, pasos de frontera con tope propio y decisión tras SP-6b (D9). Tras SP-6b, el usuario fijó los topes de frontera (R9: índices ≤ 5 ms en turno y franja); el reparto definitivo sigue pendiente.

## Consecuencias
### Positivas
- Un paso sin cambios no paga índices ni asignación.
- Un único patrón (estado en tablas, índice derivado, clave total) para ocho sistemas; cada uno se prueba contra su oráculo.
- Cambiar una estructura (otro nivel de índice, otra caché) no toca el hash ni los guardados.
- Las reservas se ven en el hash: una divergencia se localiza por sistema con SimCli.
- Desbloquea entidades 011 y fija la parte de índices de recursos 013, sin esperar a rutas.
- Un solo camino para reservar algo de otro sistema: el comando. No toca la especificación de recursos, ADR-0003 ni la historia 008.

### Negativas (costes aceptados)
- Cada índice son dos implementaciones (incremental y desde cero) y un test que las compara.
- El mantenimiento por evento puede fallar en silencio si un dueño olvida marcar; solo lo detecta el test de reconstrucción y el soak.
- Las reservas no se curan solas: una fuga es un error visible hasta que se corrige.
- Una reserva entre sistemas se ve un paso después de pedirla, y entre sistemas emisores distintos manda el orden fijo de emisores, no una prioridad de diseño (D3).
- Dos procesos más en la lista dorada de ADR-0002 D4.
- Dos productores con la misma pila pueden llevar más de lo que cabe (D4).
- El presupuesto de D9 está medido solo con carga sintética y en el portátil (SP-6b, R3).
- En el cambio de turno la cobertura queda cerca de su tope (3,2–4,8 ms frente a 5).

## Riesgos
- **F1 llega a depender de algo propio del puesto (distancia, edificio)** → las clases se parten y el coste vuelve hacia el producto. Mitigación: el oráculo sigue valiendo; se mide el número de clases en el soak.
- **Bosque denso: cientos de plantas por trozo y anillos anchos cuando lo cercano está agotado** → la pista de anillo vacío; si no basta, contador de elegibles por trozo y zona.
- **Un evento olvidado deja un índice viejo** → test «reconstruido = incremental» en cada historia y comprobación periódica en el soak (reconstruir y comparar cada N días).
- **Una obra de mucha prioridad pierde existencias frente a otro sistema emisor** que va antes en el orden fijo de ADR-0003 (necesidades, un mod) → es el límite aceptado en U1; si un playtest lo muestra como problema, la salida es la variante (c) de la alternativa 7, con cambio de la regla 14 de recursos.
- **Un sistema emite sus reservas en un orden que no es su prioridad** (recorre por id y no por clave) → pauta «debe» y test por sistema: dos titulares, existencias para uno, gana el de más prioridad.
- **Los picos de cobertura coinciden con los de rutas** (06:00, 14:00; SP-6) → los pasos de frontera llevan tope propio (U3; R9: índices ≤ 5 ms). SP-6b midió las dos cargas juntas: la cobertura cabe (3,2–4,8 ms) y lo que pasa del tope del paso son las rutas, que ADR-0014 resuelve con las salidas de R1. El desfase por colono de R1 también reparte la cobertura del turno en varios pasos, lo que la abarata (colonos/trabajo ya lo adopta: propagado el 2026-12-07).
- **La cobertura con carga real pasa de 5 ms** (más clases, más colonos libres a la vez, otro equipo) → medir en la primera historia de D5 con el oráculo; salidas: montículo propio en vez de `PriorityQueue`, paralelizar por niveles de prioridad con particiones fijas (D9) o la alternativa 10 (cambia F4, decisión del usuario).
- Los riesgos de la asignación por coste de camino (ADR-0014 cambia, costes de dos mecanismos, oleadas de reelección, peticiones de coste en la cola) están ahora en ADR-0028.
- **Una especificación lee la capacidad de una zona a media franja** → deja de ser derivable y habría que guardarla. Mitigación: pauta «no debe nunca» y revisión en `/architecture-review`.
- **Búsqueda id → fila de plantas en la consulta espacial** (búsqueda binaria, ADR-0006 P5) → si pesa, índice derivado id → fila de plantas, que ADR-0006 P5 ya prevé.
- **8 km:** 62.500 trozos y hasta 10⁷ plantas (80 MB de ids) → sin medir; se revisa con la escala de la versión completa.

## Rendimiento
- **CPU:** presupuesto provisional de D9 (0,5 ms p99 en el paso normal, compartido con ADR-0028, dentro del reparto provisional 3 + 0,5 + 0,5; pasos de frontera: índices ≤ 5 ms, R9). **Medido en SP-6b** (portátil, carga sintética): 0,22–0,28 ms p99 en el paso normal; cobertura del cambio de turno 3,2–4,8 ms; recuento de franja < 0,4 ms. Estimaciones propias por mecanismo, sin medir por separado: refresco de índices proporcional a las marcas; cobertura O(L × K × log); búsqueda por anillos proporcional a los trozos visitados por sus entidades (1,2 ns por candidato recorrido, SP-3); Anegado, decenas de µs.
- **Memoria:** 8 B por entidad en el índice por trozo más la cabecera por trozo: ≈ 1 MB con 10⁵ plantas, ≈ 8 MB con 10⁶, ≈ 80 MB con 10⁷. Índices por clave y reservas: < 1 MB. Caché de idoneidad: 1.000 colonos × K clases × 8 B.
- **Carga:** reconstruir todos los índices al cargar; con 10⁶ plantas es una pasada de inserción ordenada (ya llegan en orden de id): estimado en decenas de ms, a medir contra el presupuesto de carga de ADR-0012.
- **Guardado:** se añaden las tablas de reservas (decenas de bytes por reserva viva; cientos de reservas) y la rejilla de paseo (62.500 celdas a 8 km por los bytes que fije ocio).

## Determinismo y mods
- Los índices no entran en el hash; las reservas, la rejilla de paseo y la jornada del día, sí.
- Las reservas entre sistemas siguen el orden total de los comandos (ADR-0003): mismo resultado con 1 y N hilos y tras cargar, porque los comandos pendientes se guardan.
- Ningún resultado depende del orden de visita, del número de hilos ni de la historia de altas y bajas: todo es el mínimo de una clave total (D8). Los enteros evitan diferencias entre equipos; la idoneidad en `double` es determinista por ADR-0004.
- Guardar y cargar reconstruye los índices con la función desde cero; el test de continuidad de ADR-0002 D11 cubre que la partida sigue igual.
- Mods: no ven índices ni reservas. Un mod que añade un tipo de puesto o de almacenamiento entra en las clases y en los índices por sus datos (ADR-0021), sin código nuevo. Un mod no desplaza desempates ajenos porque los ids son por tabla (ADR-0006 D1).

## Migración
No hay código que migrar: `src/Simulation` no tiene todavía índices espaciales, reservas ni asignación. La historia entidades 011 se reescribe con los criterios de este ADR al aprobarse (mecanismos de D1 a D3 y D9; las reglas de asignación quedan fuera de ella, como ya dice). Documentos que conviene poner al día (sesión principal):
- **ADR-0002 (aprobado; nota posterior, no se toca aquí):** dos filas nuevas en la lista dorada de D4, `storage.indexes` y `resources.indexes`, con las aristas de la tabla de D2; y, por U3, el reparto provisional y el tope propio de los pasos de frontera.
- **Registro TR:** estado de los TR de este ADR y de las partes de TR-veg-001, TR-zonas-001 y 004; TR-ltrans-002, TR-trab-005 y el reparto de TR-nec-003 pasan a citar ADR-0028; TR-cam-006 se resuelve por comando (D3).
- **`rendimiento.md`:** presupuesto de D9 y «lo que falta medir»; **`vision-general.md`:** fila 14 partida en dos (este ADR y ADR-0028); el manifiesto de control; el glosario de identificadores (`storage.indexes`, `resources.indexes`).
- **Sin cambios, a propósito:** `recursos-y-materiales`, ADR-0003 y la historia 008 de recursos (U1).

## Criterios de validación
1. **Reconstruido = incremental:** cada índice (por trozo, por clave, contadores, trozos por zona) coincide con su construcción desde cero tras secuencias aleatorias de altas, bajas, movimientos y marcas.
2. **Independencia del orden de visita:** la búsqueda por anillos da el mismo ganador que la búsqueda exhaustiva en casos aleatorios, incluidos empates de distancia.
3. **Cobertura exacta:** clases y montículo dan la misma asignación que ordenar todas las parejas (F4), en casos aleatorios con empates de idoneidad.
4. (Trasladado a ADR-0028: porteadores exactos.)
5. **Reservas:** ninguna huérfana al final de ningún paso en el soak; cada causa de liberación de la lista tiene su test; dos solicitantes del mismo objetivo en el mismo paso se resuelven por clave dentro del sistema dueño y **por el orden de los comandos entre sistemas** (CA-16 de recursos); dos obras con existencias para una sola: reserva la de más prioridad, porque obras emitió su comando antes.
6. **Continuidad:** N días seguidos = N/2 + exportar + importar + N/2 con reservas vivas y comandos de reserva pendientes en el corte, incluido un corte a media franja.
7. **1 frente a N hilos:** mismo hash con 1, 4 y 24 hilos.
8. **Coste:** con 1.000 colonos, 3.000 puestos, 300 almacenamientos y 10⁵ plantas en el equipo de referencia, la suma de los procesos de este ADR y de ADR-0028 cumple D9: p99 ≤ 0,5 ms en el paso normal (o la parte del reparto definitivo que fije el usuario) e índices ≤ 5 ms en el cambio de turno y la frontera de franja (R9); un paso sin cambios cuesta menos de 50 µs en ellos. SP-6b, con carga sintética en el portátil (R3): 0,25 ms y 3,2–4,8 ms; cumple.
9. **Memoria de trabajo:** 0 bytes gestionados reservados por paso en régimen estable (medido en un test con 1.000 pasos).
10. **Soak:** `/soak-test` con semilla fija sin cambio de hash, con la comprobación periódica de índices activada.

## Revisión previa a la escritura
Sin agentes (sesión sin ventana y sin subagentes, por las reglas de ahorro); las dos revisiones las hace esta sesión.
- **C# y separación Simulation/Game:** solo arrays, `Span<T>` y structs de .NET 8; nada de Godot. Sin bloqueos. Notas pasadas a Riesgos: búsqueda id → fila de plantas, índice desfasado por evento olvidado.
- **Coherencia con la arquitectura:** cubre la fila 14 de `vision-general.md` con sus 24 TR, más el reparto de TR-nec-003. No contradice ADR-0006 (índices derivados, ids y no filas, sin recorrer `Dictionary`), ADR-0008 (misma unidad de trozo; no añade capas), ADR-0002 (procesos declarados; reservas en el hash) ni ADR-0003 (libera el dueño; lo ajeno por comando). El punto que esta revisión previa dejó señalado (las peticiones publicadas de D3) lo confirmó la revisión independiente como bloqueo (B1) y está corregido: por comando.
- **Revisión independiente (2026-12-06; FAIL en D3, CONCERNS en el resto):** corregidos B1 (U1), I5 (tabla de procesos con identificadores en inglés), G9 (pauta de `DetMath` para la idoneidad) y, con la partición (U5), I3 entero, que pasa a ADR-0014 y ADR-0028. I1 queda con el reparto provisional de U3. Sigue sin medir: el presupuesto de D9.
- **Corrección del 2026-12-07:** D9 medido en SP-6b (carga sintética) y topes de frontera de R9. Queda pendiente el reparto definitivo de los 4 ms.
- **Sincronía con ADR-0014:** ya no hay dependencia; lo que usaba su contrato está en ADR-0028.
- **Sincronía con las especificaciones:** se leyeron trabajo F1 y F4, logística regla 7, recolección regla 6, recursos regla 8, necesidades regla 12 y las secciones «Pendiente de arquitectura» de los sistemas citados; se usan sus términos (libre, reservado, comprometido, sitio apartado, cabeza de la cola). **Aviso:** D5 afirma que nada decide con la capacidad de una zona a media franja; trabajo dice «se calculan al leerse y no se guardan», y no se comprobó regla por regla. NOT ASSESSED para el resto de cada especificación, para minería, riego, ciclo de vida y ocio más allá de su «Pendiente», y para el glosario de identificadores (no tiene entradas de estos nombres).

## Preguntas abiertas
- `[PREGUNTA]` **Reparto definitivo de los 4 ms** (P9). El 3 + 0,5 + 0,5 es provisional (R11). Disparador: primera historia de rutas con R1 aplicado (criterio 4 de ADR-0014); si falla, se reabre.

## Preguntas resueltas
Decididas por el usuario o asumidas al aprobar (2026-12-07); P5b, P6 y P10 pasaron a ADR-0028. La primera opción de cada una es la elegida.
- **P1.** `[asumida por el usuario al aprobar (2026-12-07) — índice por trozo]` Unidad del índice espacial de plantas y montones: **(a) trozo de 16 × 16 de ADR-0008, un nivel, con contadores**; (b) por celda de 2 m (16–64 MB de cabezas; segunda unidad junto a ADR-0008); (c) cuadrícula gruesa o de dos niveles (menos cubos, más filtrado y más código).
- **P1b.** `[asumida por el usuario al aprobar (2026-12-07) — centro de la celda]` Punto de plantado del árbol del difunto (TR-ciclo-008): **(a) centro de la celda** (la viabilidad es de la celda y se puede contar); (b) punto al azar con semilla dentro de la celda (menos regular a la vista; la viabilidad depende de la tirada). Es también una decisión de aspecto.
- **P2.** `[asumida por el usuario al aprobar (2026-12-07) — marcar y refrescar en un punto fijo]` Mantenimiento de los índices por clave: **(a) el dueño marca y un proceso declarado refresca antes de los consumidores**; (b) reconstruir entero en cada paso (simple, coste fijo); (c) actualizar al momento en cada cambio.
- **P2b.** `[asumida por el usuario al aprobar (2026-12-07) — proceso propio solo cuando el índice lo lee otro sistema]` Dónde se refresca: **(a) `storage.indexes` y `resources.indexes` para los índices que lee otro sistema; los demás, al empezar el proceso de su dueño**; (b) un proceso de refresco por cada índice (más filas en la lista dorada); (c) un único proceso `indexes.refresh` de nadie (rompe «cada proceso, solo su estado»).
- **P3.** `[asumida por el usuario al aprobar (2026-12-07) — tabla de reservas del dueño y liberación por evento]` Reservas: **(a) tablas de estado del dueño, liberación explícita por lista cerrada de causas, invariante «sin huérfanas»**; (b) derivadas de la tarea del titular (sin fugas, pero no vale para obras ni procesos); (c) con caducidad (se cura sola, pero abandona trabajos sin causa).
- **P3b. Decidido por el usuario, 2026-12-06 (U1):** reservas entre sistemas (TR-cam-006) **por comando**; la prioridad es el orden de emisión del consumidor. No cambia `recursos-y-materiales`, ADR-0003 ni la historia 008. Descartado el lote publicado (alternativa 7). Queda para las especificaciones de caminos y obras fijar la clave de prioridad entre obras, que es su orden de emisión.
- **P4.** `[asumida por el usuario al aprobar (2026-12-07) — contador propio del productor]` Hueco con lo pendiente de acarreo: **(a) contador propio restado del hueco publicado**; (b) apartar sitio por comando antes de talar o extraer (exacto con varios productores; un comando y un paso por tala).
- **P5.** `[asumida por el usuario al aprobar (2026-12-07) — clases y montículo]` Cobertura de vacantes a escala: **(a) clases de puestos intercambiables y montículo, por evento, con la evaluación completa como oráculo**; (b) todas las parejas, solo por evento (literal; picos de ~10⁶ parejas); (c) repartida en varios pasos con tope (cambia F4).
- **P5b y P6.** Trasladadas a ADR-0028 (sus preguntas 1 y 2).
- **P7.** `[asumida por el usuario al aprobar (2026-12-07) — búferes propios de cada proceso]` Estructuras que viven un paso: **(a) búferes del proceso, reutilizados**; (b) memoria nueva en cada paso; (c) arena común del paso.
- **P7b.** `[asumida por el usuario al aprobar (2026-12-07) — evaluar todos los edificios cada paso]` Anegado: **(a) todos los edificios cada paso con su anillo precalculado** (estimado en decenas de µs); (b) solo los de trozos con agua cambiada.
- **P8.** `[asumida por el usuario al aprobar (2026-12-07) — mínimo de una clave total]` Desempate: **(a) clave total con los criterios de la especificación en enteros y los ids al final, sin tolerancias**; (b) azar con semilla en los empates (cambia las especificaciones que dicen «menor identificador»).
- **P9. Decidido por el usuario, 2026-12-06 (U3), como provisional:** ≤ 1 ms p99 dentro del reparto 2 + 1 + 1 de los 4 ms de ADR-0002 P9; pasos de frontera con tope propio. **Tope de los pasos de frontera: decidido por el usuario, 2026-12-07 (R9), como propuesta provisional:** índices ≤ 5 ms en el cambio de turno y la frontera de franja (sustituye a la recomendada de 3 ms, que la cobertura no cumplía). **Decidido por el usuario, 2026-12-07 (R11), provisional:** 0,5 ms p99 en el paso normal, reparto 3 + 0,5 + 0,5 de SP-6b. Parte de este ADR y de ADR-0028 en el reparto definitivo: **(a) 0,5 ms** (medido 0,25); (b) mantener 1 ms.
- **P10.** Trasladada a ADR-0028 (su pregunta 5).
- **P11. Decidido por el usuario, 2026-12-06 (U5):** se parte el ADR. Aquí quedan D1 a D4, D5 sin la llegada y D7 a D9, que se pueden aprobar antes que ADR-0014; D6 y la llegada de D5 pasan a ADR-0028, que depende de ADR-0014 y de este.

## Recomendación
Aprobar junto con ADR-0014 y ADR-0028 (SP-6b ya está hecho), tras confirmar P1 a P5, P7, P7b y P8: todas las dependencias están aprobadas y el bloqueo de la revisión (D3) está resuelto por U1. P3 y P5 son las que más condicionan el código. Desbloquea entidades 011. El presupuesto de D9 está medido (SP-6b) y queda provisional hasta el reparto definitivo.

## Decisión del usuario
**2026-12-07: aprobado** («Aprobar los seis»), asumiendo las recomendadas aplicadas. Decidido el 2026-12-06 (novena ronda de `production/informes/decisiones-2026-12-05.md`):
- **U1:** reservas entre sistemas por comando; la prioridad es el orden de emisión del consumidor (D3, P3b).
- **U3:** presupuesto provisional de 1 ms dentro del reparto 2 + 1 + 1 y tope propio de los pasos de frontera; decisión definitiva tras SP-6b (D9, P9).
- **2026-12-07, R3:** equipo de referencia provisional, el portátil.
- **2026-12-07, R9:** índices ≤ 5 ms en el cambio de turno y la frontera de franja (propuesta provisional).
- **2026-12-07, R11:** reparto 3 + 0,5 + 0,5 fijado como provisional.
- **U5:** partición; D6 y la llegada de D5 pasan a ADR-0028 (P11).

## Notas posteriores
- **2026-12-07 (admin; `revision-arquitectura-2026-12-07.md`, H5; no cambia ninguna decisión D# ni el texto anterior).** Donde el criterio 8 dice «SP-6b … 0,25 ms y 3,2–4,8 ms; cumple», se lee **medido solo en parte**: SP-6b dio esas cifras con una carga sintética que **no incluía** la búsqueda por anillos (D1), las tablas de reservas (D3) ni F1 real, y el «paso sin cambios < 50 µs» **no se midió**. Se repite con los procesos reales en la primera historia que los implemente.
- **2026-12-07 (admin; decisión del usuario R23; no cambia ninguna decisión D# ni el texto anterior).** Con la salida desfasada de R1, el tope de **5 ms de índices** (R9) vale para **cada paso de la ventana entera de desfase (15 pasos)** del turno y del ocio, que es de frontera. El reparto de los 4 ms no cambia; los mods tienen 0,1 ms dentro del «resto» (nota de la misma fecha en ADR-0002).
- **2026-12-07 (admin; decisiones del usuario R25 y R26; no cambia ninguna decisión D# ni el texto anterior).** El reparto 3 + 0,5 + 0,5 (R11) **queda reabierto** hasta SP-6d: R25 sustituye el campo local de la casa por la elección cercana (nota de la misma fecha en ADR-0014), y el criterio 4 de ese ADR sigue sin cumplir. La parte de índices (≤ 0,5 ms) midió 0,20–0,22 ms en SP-6c, con carga sintética: la salvedad del criterio 8 no cambia.
- **2026-12-07 (admin; SP-6d y decisiones del usuario R32 a R34; no cambia ninguna decisión D# ni el texto anterior).** El ocio es un consumidor más del **índice por trozo** (D1): busca por anillos los **4** puntos de paseo más cercanos al colono. SP-6d (`docs/30-investigacion/spike-rutas-d.md`) midió la elección en ≤ 0,06 ms p99 por paso e índices + elección en 0,20–0,21 ms ≤ 0,5 (0,35 con 1.500 colonos), con carga sintética: la salvedad del criterio 8 no cambia. Sin `leisure_stagger_steps` (R33), el tope de 5 ms de índices de la ventana de desfase vale solo para la del turno. Los topes de R34 son de rutas, no de índices (nota de la misma fecha en ADR-0014).
- **2026-12-07 (admin; historia 011 de entidades y TD-137, aprobada por el usuario; no cambia ninguna decisión D# ni el texto anterior).**
  - **Posiciones.** Donde «Interfaces» dice `CellPoint`, se lee `Mm2`: la implementación y la historia 011 usan `Mm2` para el origen de `NearestSearch` y para la posición de cada candidato.
  - **Ids.** `ChunkIndex<TId>` y `KeyedIndex<TKey,TId>` exigen `IEquatable<TId>` e `IComparable<TId>` sobre `TId`, y desde TD-137 `IEntityId<T>` exige los dos. Cada id nuevo declara `CompareTo` y, si es público, los cuatro operadores `<`, `<=`, `>` y `>=` (CA1036).
  - **Reparto y construcción.** Las reservas (D3) se separan en la historia 017 de entidades. El lado del trozo lo pasa quien construye el índice.
- **2026-12-07 (admin; corrección de recuento aprobada por el usuario; no cambia ninguna decisión D#).** D2 decía que la lista dorada tenía «hoy 31 procesos»; eran **32**. Se corrige la cifra. Con los dos de ADR-0014 y los dos de este ADR son 36.
