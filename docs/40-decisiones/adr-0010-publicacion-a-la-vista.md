---
titulo: ADR-0010 — Publicación de la simulación a la vista
sistema: transversal
estado: aprobado
fecha: 2026-12-01
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/capas.md, docs/20-arquitectura/determinismo.md, docs/20-arquitectura/rendimiento.md, docs/20-arquitectura/agua-nucleo.md, docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md, docs/10-sistemas/interfaz/capas-de-informacion/panel-del-colono.md, docs/10-sistemas/interfaz/camara-y-controles/especificacion.md, docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/colonos/transporte/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md]
sustituye:
---

# ADR-0010 — Publicación de la simulación a la vista

## Resumen
La simulación corre en su propio hilo (ADR-0002 D7) y la vista, en el hilo principal de Godot, necesita leer su estado cada fotograma sin bloquearla, sin escribirlo y sin copiar rejillas de millones de celdas. Se propone una **publicación por paso inmutable**, escrita en la fase 7 desde un conjunto acotado de búferes reutilizables, que combina cuatro formas según el dato: **copia por paso** (colonos y lo pequeño), **objeto inmutable compartido por referencia** (lo diario y lo que solo crece), **réplica por trozo con versión** (rejillas y tablas masivas, en los trozos 16 × 16 de ADR-0008) y **lectura directa de la GPU** (el agua visible); la vista interpola entre las dos últimas publicaciones con funciones puras probadas sin Godot.

## Fecha de la decisión
Pendiente (borrador del 2026-12-01).

## Última verificación
2026-12-01: frente a ADR-0001, 0002, 0003, 0004 y 0006 (aprobados) y ADR-0008 (borrador).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|---|---|---|
| TR-render-002 | La presentación lee la simulación y nunca la modifica | D1: publicación inmutable; la vista solo envía comandos al buzón del jugador (ADR-0003) y el interés de D8, que no es estado |
| TR-agua-005 | Publicación del estado del agua: instantánea, orden de fases y cadencia de lo que lee caminos | D10: el resumen k − R y la lámina siguen en 2c (ADR-0001 D5, ADR-0002 D3); la lámina para caminos con cadencia en `data/` (P8) |
| TR-agua-006 | Contrato con la vista: resolución, versión por trozo, interpolación | D9: el agua visible sale de las texturas del solver en el principal (`agua-nucleo` §9), sin copia a la CPU por paso; capa y cursor desde la lámina leída por el principal (P5) |
| TR-capas-001 | Lectura por celda y por tramo sin copiar la rejilla cada fotograma, publicada por cada dueño | D4 (réplica por trozo con versión), D5 (foto diaria por referencia) y D3 (cada dueño publica su parte) |
| TR-capas-005 | Coste con vistas diarias frente a vistas de paso corto y en los saltos de velocidad | D5 y «Rendimiento»: lo diario se copia una vez al día y solo para la capa activa; lo de paso, por trozos sucios; la fusión de D2 absorbe los saltos |
| TR-panel-001 | Lectura por colono (cientos vivos, miles fallecidos) sin copiar el estado cada fotograma; valor efectivo al leer sin cambiar el hash | D6: vivos por paso (≤ 1.000 filas), ficha diaria y fallecidos por referencia; el valor efectivo se evalúa al publicar, en solo lectura |
| TR-panel-005 | Cadencia declarada en `data/` y refresco limitado (`refresco_panel_hz`) | D6 y D7: la cadencia (`diaria`/`paso`) decide la forma de publicar; el refresco lo limita la vista |
| TR-panel-002 (en parte) | Lista sin bloquear el fotograma, con fallecidos | D6: la lista ordena y filtra en la vista sobre datos ya publicados; la virtualización es de la historia |
| TR-zonas-010 | Panel de zona: qué lee y cada cuánto, sin dependencias circulares | D6: resúmenes de zona escritos en la fase 7, cuando ya no corre ningún proceso; nadie de la simulación los lee |
| TR-camara-004 | Lo seguido se interpola entre pasos | D7: la cámara sigue la posición interpolada del colono |
| TR-ctrans-005 | Interpolación del colono y velocidad visual a cada velocidad y en el modo adaptativo | D7: recorrido del paso con instantes; la fracción del tramo de ADR-0002 D9 da la velocidad visual correcta |
| TR-tiempo-016 | Interpolación de la hora, la estación, los colonos y el agua | D7 (hora, estación, colonos) y D9 (agua, sin interpolar: avanza sola en la GPU) |
| TR-partida-001 | Estado de la partida y fases de la creación publicados a `Game` sin Godot | D11: canal propio, objeto inmutable intercambiado por referencia |
| TR-partida-004 | Resumen de la partida Terminada publicado a `Game` | D11 |
| TR-terra-001 (en parte) | Agrupar ediciones por zona y fotograma; tope por fotograma | D4: versión por trozo y tope de subidas al render por fotograma en la vista; el coste de malla y colisión es de ADR-0017 |
| Premisa §15a (C# puro) | `src/Simulation` sin Godot; `src/Game` solo presentación | D3 y «Interfaces»: el contrato vive en `Simulation`; réplica e interpolación en `Presentation` (ADR-0011) |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono (solo en los consumidores de `Game`); el contrato no usa Godot |
| Ensamblado | `Simulation` (contrato y escritores), `Presentation` (réplica, interpolación, modelos de panel y lista; ADR-0011), `Game` (consumidores de render) |
| Capa | Base (publicación) y Presentación |
| APIs de Godot usadas | Ninguna en el contrato. La lectura de la lámina por el principal usa `RenderingDevice.BufferGetDataAsync`, ya verificada con Context7 en ADR-0001 y `vision-general.md`. Los consumidores (Terrain3D, `MultiMeshInstance3D`) son de ADR-0017 y ADR-0018 |
| Verificación | Sin consulta nueva a Context7: no se introduce ninguna API. Que los servidores de Godot admiten llamadas desde el hilo principal sin el árbol ya está verificado (`vision-general.md`) |
| Qué probar antes de dar por buena la decisión | Coste de la fase 7 con 1.000 colonos y un cierre de día con capa diaria activa (criterios 1 y 2); que la vista consume a 50x sin retener la simulación (criterio 4) |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0001, ADR-0002, ADR-0003, ADR-0004, ADR-0006 (aprobados). ADR-0008 (aprobado el 2026-12-01): este ADR usa sus trozos 16 × 16, su versión por trozo y grupo de capas (D7) y su `TerrainChangeSet`, sin cambiarlos. ADR-0011 no es dependencia: se aprueba a la vez y fija dónde vive `Presentation` (ver «Permite») |
| Permite | ADR-0011 (presentación sin Godot), ADR-0014 (forma del recorrido del colono), ADR-0017 y ADR-0018 (render a partir de la réplica), ADR-0021 (publicadores de mods), ADR-0022 (avisos en la publicación) |
| Bloquea | Historias de publicación (Base), de la réplica y la interpolación (Presentación), del panel y la lista de colonos, de las capas de información y del seguimiento de cámara |
| Nota de orden | Se puede aprobar antes que ADR-0011 si se acepta su recomendada (a); no antes que ADR-0008, del que toma los trozos |

## Contexto
### Problema
La vista necesita, cada fotograma: dónde están los colonos y qué hacen; el terreno, las plantas, los montones y las obras; el agua; la capa de información activa con su valor bajo el cursor; la ficha y la lista de colonos; la hora para la luz; el estado de la partida. La simulación los escribe en otro hilo, puede ir varios pasos por delante de lo que se muestra (ADR-0002 D8: se calcula al autorizar y se muestra al terminar el tramo) y algunos datos son enormes: 4 M de celdas por capa a 4 km (16 M a 8 km) y 10⁶–10⁷ plantas.

### Restricciones (técnicas, de rendimiento, de las premisas)
- **ADR-0002 D7:** no hay estado mutable compartido; la publicación es «doble» (la vista conserva las dos últimas) y las rejillas grandes no se copian por paso (versión por trozo, contenido de este ADR). Fase 7 técnica: publicación y hash, sin cambiar estado.
- **ADR-0002 D8 y D9:** el paso k se muestra en el primer fotograma con t ≥ s_k + d_k; interpolación entre k − 1 y k con la fracción (t − s_k)/d_k; pausa congela la fracción; a 50x se muestra la última publicación; el recorrido del colono viaja en la publicación para no cortar esquinas.
- **ADR-0001 D2, D5 y `agua-nucleo` §9:** el agua vive en la GPU y la mueve el hilo principal; la vista dibuja desde las texturas del solver sin pasar por la CPU; la lámina completa (16 MB a 4 km) se lee bajo petición, un fotograma después.
- **ADR-0003:** la vista no escribe estado; envía órdenes al buzón del jugador.
- **ADR-0006:** tablas propias con id creciente, recorrido en orden de id; colonos vivos ≤ 1.000, fallecidos en tabla aparte; plantas 10⁶–10⁷ sin índice id → fila.
- **ADR-0008 (borrador):** trozo 16 × 16 común a todas las capas; almacenamiento denso **por filas**; versión por trozo y grupo de capas = paso de la última edición; la vista nunca lee la rejilla de trabajo.
- **Especificaciones:** cada vista y cada dato del panel muestran lo último publicado con su cadencia (`diaria` o `paso`) declarada por el dueño en `data/`; una capa no mezcla datos de distintos pasos y el panel y la lista salen del mismo paso publicado (capas regla 13, panel regla 18); el cuadro del cursor da el valor publicado, no el interpolado; `refresco_panel_hz` (2, rango 1–4) limita el refresco del texto (F6).
- **Rendimiento:** simulación en el principal ≤ 0,5 ms por fotograma (incluye intercambiar publicaciones); paso normal p99 ≤ 4 ms; cierre del día ≤ 50 ms (`rendimiento.md`).

### Spike
Sin spike propio: los órdenes de magnitud salen de SP-2/SP-3 (paso normal ≤ 0,4 ms; exportar 10⁶ plantas 61–63 ms; 33,6 B por planta) y de los spikes del agua (lectura de la lámina en un fotograma). Lo que este ADR añade se mide con los criterios de validación 1–4 en la primera historia, sin bloquear la decisión: ninguna alternativa cambia el contrato de lectura.

## Decisión
Las decisiones con alternativas razonables (P1–P8) las confirmó el usuario el 2026-12-01; el resto es consecuencia de los ADR aprobados. Ver «Decisión del usuario».

### D1. Principio: publicación inmutable, un paso por publicación
- La vista **solo lee publicaciones**. Una publicación es un objeto sellado: tras sellarse nadie la escribe hasta que la vista la devuelve. La vista nunca recibe referencias al estado de trabajo (tablas, rejillas, listas internas).
- Toda publicación lleva **el número de paso** de lo que contiene. Todo lo que contiene es del final de ese paso (tras la fase 6), salvo lo que declara otro paso de origen: el resumen del agua (k − R) y las fotos diarias (el día cerrado). Así se cumplen «una capa no mezcla pasos» y «panel y lista del mismo paso».
- Publicar **no cambia estado ni entra en el hash** (ADR-0002 D11). Lo que se evalúa al publicar (valor efectivo de un atributo, aforo de una zona) se calcula con funciones puras de solo lectura.

### D2. Intercambio: conjunto acotado de búferes con fusión (P1, decisión del usuario 2026-12-01)
ADR-0002 dice «publicación doble»: la vista conserva siempre dos publicaciones completas (k − 1 y k) para interpolar. Pero la simulación escribe la siguiente mientras tanto y puede ir hasta T pasos por delante de lo mostrado, así que hacen falta más de dos búferes físicos.
- **Recomendada (aplicada): conjunto de búferes reutilizables de tamaño fijo con fusión.** `PublicationPool` de **8** búferes preasignados (constante técnica con comentario: cubre T = 4 a 50x más las dos retenidas por la vista y la que se escribe; se ajusta con el criterio 4). Estados: libre → escribiendo → lista → retenida → libre. La cola de listas y la lista de libres se protegen con un cerrojo corto (como la autorización de pasos de ADR-0002 D7), que solo cubre mover búferes entre colas; nada más se comparte.
  - La simulación tiene siempre **su** búfer en estado «escribiendo». En la fase 7 escribe en él el paso k. Si hay un búfer libre, sella el suyo (el sellado ocurre antes de encolar, dentro del cerrojo), lo pone en la cola de listas y toma el libre para el paso siguiente.
  - **Si no hay búfer libre, la simulación no espera ni sella:** en el paso siguiente **fusiona** en su propio búfer, aún sin sellar (revisión del technical-director). Nunca escribe una publicación sellada ni encolada, y como la vista retiene como mucho dos, nunca se queda sin búfer propio: no hay espera ni interbloqueo con la autorización de pasos, ni siquiera si el principal se para (carga, ventana arrastrada); en ese caso la simulación se detiene igualmente al agotar los T pasos autorizados (ADR-0002 D8).
  - **Reglas de fusión:** lo que es **estado** se sobrescribe con lo más nuevo (marcos de colonos, recorridos, resúmenes, referencias diarias); los **trozos sucios** se unen y de cada trozo queda el contenido más nuevo; lo que es **suceso** (avisos del paso, saltos marcados, altas y bajas visibles) se **concatena en orden de paso**. La publicación fusionada lleva `FirstStep` < `Step`.
  - El hilo principal toma de la cola **todas** las publicaciones en orden de paso, aplica sus trozos a la réplica (D4) aunque no vaya a mostrarlas, muestra la que corresponde al reloj de pasos y devuelve las que ya no necesita (todas salvo las dos que interpola).
  - Entre una publicación fusionada y la anterior no se interpola (salto). Solo pasa a velocidades altas, donde ADR-0002 D9 ya muestra la última sin interpolar.
  - **Relación con ADR-0002 D7:** este punto concreta su «publicación doble» (la vista retiene siempre dos publicaciones completas) sin cambiar el contrato. La cuenta de memoria de ADR-0002 («dos publicaciones de entidades») pasa a ser la de «Rendimiento» de este ADR: nota para la sesión principal.
- Alternativas en «Alternativas consideradas» (doble estricto con copia en la vista; triple clásico).

### D3. Quién publica: cada dueño su parte
- Cada sistema que tiene algo que mostrar implementa `IStatePublisher` y escribe **solo su estado** en la publicación (capas.md: «publicado por cada sistema dueño»). El ejecutor los llama en la fase 7 en **orden ordinal de su ID**, en el hilo de simulación; los que copian mucho (trozos, fotos diarias) pueden usar el grupo de hilos de trabajo con particiones fijas, porque la fase 7 no cambia estado.
- Los tipos del contrato (`ISimulationView`, `StepPublication`, `IStatePublisher`, marcos y deltas) viven en **`src/Simulation`** (`TheGrass.Simulation.Publication`), como pide `capas.md`. La réplica, la interpolación y los modelos de panel y lista viven en **`Presentation`** (ADR-0011, recomendada (a)); `Game` solo convierte lo publicado en nodos y llamadas a servidores.
- Un mod que publique una capa o una columna (TR-capas-004, TR-panel-003) lo hará con un publicador registrado por su ID a través de `ModApi` (ADR-0021); el orden ordinal por ID ya lo admite.

### D4. Cuatro formas de publicar según el dato
| Forma | Para qué | Cómo | Coste por paso |
|---|---|---|---|
| **A. Copia por paso** | Lo pequeño que cambia a menudo: reloj y fecha, colonos vivos (posición, recorrido, actividad, necesidades, velocidad), montones, edificios y obras (estado visible), resúmenes de zona, avisos del paso | Copia por valor en el búfer del conjunto, en orden de id; columnas contiguas (`Span`) | ≤ ~0,5 MB (ver «Rendimiento») |
| **B. Objeto inmutable por referencia** | Lo de cadencia `diaria` y lo que solo crece: ficha diaria de los colonos (atributos efectivos, habilidades, puesto), fallecidos, foto diaria de una capa, clima del día, resumen de la partida | El dueño construye un objeto nuevo cuando cambia (al cerrar el día, al morir alguien) y las publicaciones siguientes lo **referencian** sin copiarlo; el recolector lo libera cuando nadie lo retiene | 0 por paso; la construcción, una vez al día |
| **C. Réplica por trozo con versión** | Rejillas y tablas masivas que cambian por ediciones: relieve, columna superficial y ocupación (ADR-0008), zonas, plantas (estado visual), uso de caminos y cultivos cuando se muestren | La publicación lleva los **trozos sucios del paso** con su contenido completo en esa capa (16 tramos de 16 valores, ADR-0008 D5) y su versión; la vista los aplica en su réplica | Proporcional a los trozos editados (1 KB por trozo y capa de `int32`) |
| **D. Directo de la GPU** | El agua visible | Las texturas del solver, en el hilo principal, sin pasar por la simulación (`agua-nucleo` §9) | 0 en la simulación |

- **Versión por trozo:** la de ADR-0008 D7 (paso de la última edición, por trozo y grupo de capas). Los sistemas con capas propias (zonas, suelo, vegetación…) llevan la suya con la misma forma. La simulación no sabe qué versión tiene la vista: le basta con publicar los trozos sucios de cada paso, porque la vista consume **todas** las publicaciones en orden (D2) y la fusión une trozos.
- **La vista usa la versión** para saber qué trozos de su réplica cambiaron y cuáles debe subir al render, y para aplicar el **tope de subidas por fotograma** (TR-terra-001; el valor y el coste de malla y colisión son de ADR-0017). La réplica está siempre al día; lo que se reparte entre fotogramas es la subida al render.
- **Carga y primer fotograma:** la publicación completa (todos los trozos de las capas replicadas, 16 MB por capa `int32` a 4 km) no cabe en los búferes del conjunto: va como **objeto aparte en forma B** (`FullSnapshot`) con su paso de origen, pedido por el interés (D8) al cargar o al terminar la creación y construido entre pasos. La réplica se inicia con él y aplica después solo los trozos de las publicaciones con paso posterior.
- **Objetos B grandes** (fotos de capa, `FullSnapshot`): sus arrays salen de un conjunto reutilizable (como `ArrayPool`) y vuelven a él cuando la vista los suelta, para no generar basura en el montón de objetos grandes cada día (revisión del especialista; se mide en el criterio 2). Mientras la vista los retiene son inmutables.

### D5. Capas de información (P3, decisión del usuario 2026-12-01)
- **Capas de cadencia `paso` que son ediciones** (zonas; terreno): forma C, siempre, porque el render las necesita igual.
- **Capas de cadencia `diaria`** (suelo, vegetación, cultivos, Agua/Estado, Humedad): **recomendada (aplicada): foto inmutable del día (forma B) solo de la capa activa.** El conjunto de capas activas forma parte del interés de la vista (D8). El dueño construye la foto al cerrar el día (o en el paso diferido del agua, ADR-0002 D5) solo si su capa está activa; al activar una capa sin foto, la simulación la construye en la siguiente fase 7, o entre pasos si está en pausa (como el guardado y el hash de ADR-0002 D7). La vista dibuja la anterior mientras llega. La foto **lleva su paso de origen**: la construida a mitad del día recoge el estado diario vigente, que para una capa diaria es el del último cierre salvo lo que hayan cambiado comandos desde entonces (por ejemplo una enmienda de suelo); por eso el rótulo «Datos de hoy» sale del paso de la foto, no del momento en que se activó la capa.
- **Capas del agua de paso corto** (Profundidad, Flujo): ver D9.
- El **cuadro del cursor** lee la réplica o la foto de la capa activa: el valor publicado, del mismo paso que el relleno.

### D6. Colonos, panel, lista y paneles de zona (P2, decisión del usuario 2026-12-01)
- **Recomendada (aplicada): publicar todos los colonos vivos en cada paso.** Con ≤ 1.000 filas (500 × 2), la parte `paso` (posición y recorrido, actividad, estado de las necesidades, velocidad real en m/s, puesto actual, texto traducible por ID y parámetros) se copia en forma A; la parte `diaria` (atributos y habilidades con su valor efectivo, puesto asignado y motivo, familia) va en una **ficha diaria inmutable** (forma B) que construyen sus dueños al cerrar el día. La **cadencia que declara cada dato en `data/`** (TR-panel-005) decide a cuál de las dos va.
- **Valor efectivo al leer:** se evalúa al construir la publicación con la función pura del dueño (atributos: «el valor efectivo se calcula al leer», ADR-0006 D4). No escribe nada: el hash es el mismo con y sin publicación (criterio 5).
- **Fallecidos:** registro inmutable que solo crece (forma B): cada día con muertes se publica un objeto nuevo que comparte los anteriores. Solo cuesta al pedirlo (panel regla 15, caso 8): la vista los recorre cuando el filtro de estado los incluye.
- **Ficha y lista** salen siempre de **la misma publicación** (la mostrada, o la última si la vista no interpola). La lista ordena y filtra en `Presentation` sobre filas ya publicadas, sin preguntar a la simulación; con 1.000 vivos y miles de fallecidos cabe en el fotograma (a medir en su historia, TR-panel-002). La vista cambia el texto mostrado como mucho a `refresco_panel_hz` (F6): al vencer el intervalo toma el valor de la publicación mostrada; nunca encola valores viejos.
- **Paneles de zona y de edificio** (TR-zonas-010): resúmenes por zona y por edificio (aforo, capacidad, trabajadores) en forma A, escritos en la fase 7, cuando ya no corre ningún proceso. Ningún sistema lee la publicación, así que no hay ciclo posible con trabajo y procesos.
- En pausa no hay paso nuevo: la vista sigue mostrando la última publicación, ficha incluida (panel regla 18).

### D7. Interpolación (cámara, colonos, hora) en `Presentation`
- **Recorrido del colono (P7, decisión del usuario 2026-12-01):** cada colono publica su **recorrido del paso** como lista de vértices de giro con el instante de llegada en ms desde el inicio del paso (`PathVertex`: x, z en metros como `float`, instante); el primero es la posición al empezar el paso y el último al terminarlo. Lo que el colono pasa parado (servicio, espera, crédito sin gastar) aparece como dos vértices en el mismo punto con instantes distintos. Tope de vértices por colono y paso como constante técnica (16); si se supera, el publicador simplifica el tramo intermedio sin salir de la ruta (celdas de la ruta). Una colocación o la entrada en un edificio se marcan como **salto**: sin interpolación.
- **Posición mostrada:** con la fracción f del tramo (ADR-0002 D9), la vista busca el instante f × `paso_mundo_s` en el recorrido de la publicación k y devuelve el punto de la polilínea. Siempre está sobre la ruta: no corta esquinas. La altura sale de la réplica del terreno, no de la publicación.
- **Velocidad visual:** como el recorrido lleva instantes de mundo y f avanza con el reloj de pasos, el colono se ve a su velocidad real escalada por la velocidad de juego, también en el modo adaptativo (un paso de 60 s en 15 s reales) y al cambiar de velocidad (ADR-0002 P3 reescala f). La velocidad que muestra el panel es la real de mundo en m/s (panel regla 18).
- **Cámara siguiendo:** sigue la posición interpolada; el suavizado propio de la cámara es de su especificación.
- **Hora y estación:** fases continuas = las del paso k − 1 más f × un paso (TR-tiempo-016), con la misma función que usa el ciclo de luz. A 50x (última publicación sin interpolar) la hora avanza a saltos de un paso, invisibles con 2 pasos por fotograma.
- **Lo que no se interpola:** plantas, montones, obras, terreno y capas cambian al mostrarse su publicación. El cuadro del cursor y el panel dan el valor publicado, nunca el interpolado (capas regla 13).
- **Pausa y velocidades:** lo decide ADR-0002 D9; aquí solo se consume f. Con f congelada la escena queda quieta en el fotograma de la acción.
- Todo esto son **funciones puras** sobre publicaciones y una fracción, con reloj inyectado: se prueban sin Godot (criterio 6).

### D8. Interés de la vista: lo único que va de la vista a la publicación
- `ViewInterest`: capas activas y si la vista necesita una publicación completa (carga). Lo escribe el principal sustituyendo la referencia con `Volatile.Write` (o `Interlocked.Exchange`), y la simulación lo lee con `Volatile.Read` al empezar la fase 7. `GameStatePublication` (D11) usa el mismo mecanismo en sentido contrario.
- **No es estado ni comando:** no entra en el hash, ni en el guardado, ni en el registro de órdenes; solo cambia **qué se copia**, nunca qué se calcula en las fases 1–6. Un test comprueba que el hash no depende del interés (criterio 5).
- Todo lo que la vista quiere **cambiar** va como orden al buzón del jugador (ADR-0003); su resultado vuelve en las publicaciones siguientes (panel regla 14).

### D9. Agua visible (P4 y P5, decisión del usuario 2026-12-01)
- **Superficie del agua:** el render lee las texturas del solver de GPU en el hilo principal (`agua-nucleo` §9). No se interpola: la GPU la mueve por subpasos y ya se ve continua.
- **Desfase con el resto de la escena (P4):** recomendada (aplicada): **aceptar que el agua vaya hasta T pasos por delante o por detrás de lo mostrado** (T = 1 a 1x, 4 a 50x; ADR-0002 D8) y que, al pausar, el agua termine el paso que la GPU tiene en curso. A 1x son como mucho 0,75 s reales de agua; en tormenta el paso ya se reparte en fotogramas (ADR-0001 D6). Alternativa: que el despachador del agua no adelante subpasos más allá del instante visible; acopla el agua al reloj de la vista y puede bajar el ritmo a 50x.
- **Capas Profundidad y Flujo, y cuadro del cursor (P5):** recomendada (aplicada): **el hilo principal pide la lámina al solver** (lectura asíncrona de ADR-0001) solo mientras una de esas capas está activa, como mucho a `capa_agua_refresco_hz` (dato de presentación en `data/`, provisional 2, igual que `refresco_panel_hz`), y relleno y cursor salen de esa misma lámina, sellada con su paso del agua. No pasa por la simulación ni cambia las láminas que ella pide (que solo usa a partir de p + R). Flujo necesita además los caudales por cara (32 MB a 4 km): se leen solo con esa capa activa. Alternativa: relleno con un sombreador sobre la textura viva y cursor por lectura puntual; más fresco y sin 16 MB, pero relleno y cursor de pasos distintos, contra la regla 13 de capas.
- **Agua/Estado, Humedad y Acuífero** son diarias: D5.

### D10. Publicación interna del agua a la simulación (TR-agua-005)
- No cambia lo que ya fijan ADR-0001 D5 y ADR-0002 D3: el resumen por trozo k − R se publica en 2c y los procesos de la fase 2 lo leen después; la lámina pedida en p se usa desde p + R.
- **Lo que lee caminos (P8, decisión del usuario 2026-12-01):** la lámina para las bandas con histéresis se pide con una cadencia en pasos en `data/agua/` (`cadencia_lamina_caminos_pasos`); recomendada (aplicada): valor provisional 15 (un cuarto de hora de mundo), a confirmar por `logistica/caminos` y medir (16 MB por lectura). Caminos publica a rutas solo la **lista de sitios que cambian de banda**, para no invalidar rutas en masa. Los umbrales y la histéresis son de caminos.
- La petición de lámina pendiente es **estado del agua**: se guarda y entra en el hash como dicen ADR-0001 D5 y ADR-0002 D11 (los R resúmenes y las láminas pendientes). No es la publicación a la vista.

### D11. Estado de la partida y resumen final (TR-partida-001, TR-partida-004)
- Canal propio, porque mientras se crea la partida no hay pasos: `GameStatePublication` inmutable (estado Sin partida / Creando / En curso / Terminada, fase de la creación y su progreso, error si lo hay) que el dueño sustituye por referencia con escritura atómica. La vista la lee cuando quiere.
- El **resumen de la partida Terminada** es un objeto inmutable referenciado desde ese canal; se construye una vez (TR-guardado-005 decide qué contiene para guardarlo).

### Diagrama
```
hilo de simulación                                         hilo principal (Godot)
fases 1–6 (estado de trabajo, ADR-0002)
fase 7: IStatePublisher × N, orden ordinal de ID
   │  A copia por paso ─┐
   │  B referencias ────┼─▶ StepPublication (sellada) ──cola de listas──▶ toma todas en orden
   │  C trozos sucios ──┘        ▲  (fusión si no hay libre)             │ aplica trozos → ViewMirror (Presentation)
   │                             └──────── devuelve al conjunto ◀────────┤ elige k−1, k por reloj de pasos (ADR-0002 D8)
   │                                                                     │ StepInterpolation(f) → colonos, cámara, hora
   ◀── ViewInterest (capas activas; no es estado) ───────────────────────┤ panel y lista ← misma publicación (refresco_panel_hz)
   ◀── órdenes del jugador → buzón (ADR-0003) ───────────────────────────┤
GameStatePublication (referencia atómica) ─────────────────────────────▶ │ pantallas de creación y final
                                       solver de GPU (ADR-0001) ─ texturas ─▶ render del agua; lámina a capa_agua_refresco_hz
```

### Interfaces
Internas (no son ModApi; la lectura para mods la define ADR-0021). Esbozo:

```csharp
namespace TheGrass.Simulation.Publication;

// Read side. Implemented by the executor; used only from the main thread.
public interface ISimulationView
{
    // Ready publications in step order; the caller must Release each one.
    bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication);
    void Release(StepPublication publication);

    GameStatePublication GameState { get; }      // replaced atomically by its owner
    void SetInterest(ViewInterest interest);      // not state: never hashed, saved or logged
}

public sealed record ViewInterest(ImmutableArray<LayerId> ActiveLayers, bool NeedsFullSnapshot);

// Sealed after phase 7; readers get spans, never the working state.
// A span cannot be a field of a class: each getter builds it from a reused array and a count,
// e.g. new ReadOnlySpan<ColonistFrame>(_colonists, 0, _colonistCount).
// Debug builds bump Generation on Release and check it in every getter.
public sealed class StepPublication
{
    public long Step { get; }
    public long FirstStep { get; }               // < Step when merged: no interpolation across it
    public ReadOnlySpan<ColonistFrame> Colonists { get; }   // live colonists, id order
    public ReadOnlySpan<PathVertex> PathVertices { get; }   // sliced by ColonistFrame
    public ColonistDailySheets DailySheets { get; }          // immutable, shared by reference
    public DeceasedRegistry Deceased { get; }                // immutable, append-only
    public ChunkDeltaSet Chunks { get; }                     // dirty chunks of this step (or merged)
    public LayerSnapshots DailyLayers { get; }               // only active daily layers
    public ReadOnlySpan<ZoneSummary> Zones { get; }
    public ReadOnlySpan<NoticeFrame> Notices { get; }
    // Clock and calendar fields for interpolation (step date, day fraction, season phase).
}

// Presentation-only coordinates: float is enough and never enters the hash.
public readonly record struct PathVertex(float X, float Z, int InstantMs);

public readonly record struct ColonistFrame(
    ColonistId Id, int PathStart, byte PathCount, ColonistFrameFlags Flags,
    ActivityId Activity, int SpeedMmPerS /* real world speed */ /* + need states, current job */);

// Write side: one per owning system (or mod, ADR-0021), called in phase 7 by ordinal id.
public interface IStatePublisher
{
    ContentId PublisherId { get; }
    void Publish(in PublishContext context, PublicationWriter writer);  // read-only over owner state
}
```

```csharp
namespace TheGrass.Presentation.View;   // assembly per ADR-0011

public sealed class ViewMirror            // per layer: chunk arrays + version per chunk
{
    public void Apply(StepPublication publication);           // every publication, in order
    public long ChunkVersion(LayerId layer, int chunkIndex);
    public bool TryTakeDirtyForRender(LayerId layer, int maxPerFrame, Span<int> chunks, out int count);
}

public static class StepInterpolation
{
    public static WorldPoint ColonistPosition(StepPublication current, int row, double fraction);
    public static CalendarPhase Calendar(StepPublication previous, StepPublication current, double fraction);
}
```

### Pautas de implementación
- La vista **debe** leer solo `StepPublication`, `GameStatePublication` y la réplica; **no debe nunca** recibir ni guardar referencias al estado de trabajo, a la rejilla de trabajo (ADR-0008) ni a tablas de ADR-0006.
- Una publicación sellada **no debe nunca** escribirse; en depuración, escribir en una sellada lanza excepción.
- La vista **no debe nunca** conservar un span, un array ni la propia publicación después de `Release`: el búfer se reutiliza. Lo que necesite más tiempo lo copia o lo toma de los objetos B, que sí se pueden retener porque son inmutables. En depuración, una `Generation` comprobada en cada lectura detecta el uso tras `Release`.
- La simulación **no debe nunca** escribir en una publicación sellada o encolada; la fusión ocurre solo en su propio búfer sin sellar (D2).
- Publicar **no debe nunca** cambiar estado, avanzar contadores, consumir azar ni emitir comandos. El hash con publicación y sin ella, y con cualquier `ViewInterest`, **debe** ser el mismo (test).
- Cada dueño **debe** publicar solo lo suyo, en la fase 7, desde su `IStatePublisher`; la forma (A, B, C) la decide la cadencia declarada en `data/` y el tamaño del dato.
- La vista **debe** consumir todas las publicaciones en orden de paso y aplicar sus trozos a la réplica, aunque no las muestre; **debe** devolver cada publicación al conjunto en cuanto deja de necesitarla.
- La réplica construida por deltas **debe** ser igual a la construida desde una publicación completa en el mismo paso (test «reconstruido = incremental», como ADR-0002 D11).
- El panel y la lista **deben** leer todos sus campos de la misma publicación; el texto visible **no debe** cambiar más deprisa que `refresco_panel_hz`.
- El cuadro del cursor **debe** dar el valor publicado de la capa activa, del mismo paso que su relleno; nunca el interpolado.
- La interpolación **debe** estar en funciones puras sin Godot, con la fracción y las publicaciones como entrada; **no debe nunca** interpolar a través de una publicación fusionada ni de un salto marcado.
- Coordenadas de la publicación: `float` solo para presentación; **no debe nunca** volver a la simulación un valor calculado con ellas (las órdenes llevan celdas o posiciones según ADR-0003 y su huella).
- `Game` **no debe** hacer en el fotograma más subidas de trozos al render que el tope de ADR-0017.

## Alternativas consideradas
### Alternativa 1 (D2): doble estricto con copia en la vista
- Dos búferes; la vista, al recibir k, copia la anterior en su «previa» para interpolar.
- Pros: lo más literal de ADR-0002. Contras: copia en el hilo principal cada paso (hasta 2 por fotograma a 50x) contra el presupuesto de 0,5 ms; la simulación espera a que la vista suelte el búfer, lo que la acopla al fotograma (≤ 60 pasos/s, menos que los 120 de 50x).
- Por qué no: el acoplamiento al fotograma es justo lo que ADR-0002 D7 evita.

### Alternativa 2 (D2): triple clásico (frontal, pendiente, trasero) sobrescribiendo el pendiente
- Pros: tres búferes, la simulación nunca espera. Contras: la vista no tiene dos publicaciones para interpolar mientras retiene la frontal; sobrescribir el pendiente pierde los trozos sucios del paso sobrescrito (la réplica se rompe) salvo que se fusione, que es la recomendada con más búferes.
- Por qué no: necesita la fusión igualmente y no deja interpolar.

### Alternativa 3 (D4): estructuras persistentes (trozos copia-al-escribir compartidos por referencia)
- Las rejillas guardadas como trozos inmutables; editar reemplaza el trozo y la publicación comparte las referencias.
- Pros: cero copias de rejillas. Contras: contradice el almacenamiento por filas de ADR-0008 D5 y el recorrido de los procesos de fase 3 por filas contiguas; más presión de recolector con miles de trozos al día.
- Por qué no: choca con ADR-0008 (no se contradice sus trozos ni su almacenamiento).

### Alternativa 4 (D6, P2): suscripción de interés por colono
- La vista declara qué colonos muestra (ficha, filas visibles) y la simulación publica solo esos.
- Pros: coste independiente del número de colonos. Contras: el panel recién abierto no tiene datos hasta el paso siguiente (a 0,1x, hasta 4 s), y en pausa hay que republicar un paso que la vista quizá ya no muestra (la simulación puede ir por delante); más estados y más casos de prueba.
- Por qué no (por ahora): con ≤ 1.000 vivos la copia completa cuesta décimas de milisegundo. Queda como salida si la escala crece.

### Alternativa 5 (D5, P3): réplica por trozo de todas las capas siempre
- Todas las capas en forma C, siempre al día, aunque no estén activas.
- Pros: cambiar de capa es instantáneo. Contras: al cerrar el día todas las capas diarias tienen todos sus trozos sucios: 4–16 MB por capa copiados cada día de juego (cada 12 s a 50x) y ~16 MB de réplica por capa en el principal (×4 a 8 km).
- Por qué no: el coste se paga siempre por algo que se mira a ratos; la recomendada lo paga solo con la capa activa y retrasa un paso su primera imagen.

### Alternativa 6 (D9, P5): capa del agua desde la textura viva y cursor por lectura puntual
- Ver D9. Por qué no: relleno y cursor de distinto paso, contra capas regla 13.

### Alternativa 7 (D4, P6): plantas por trozos visibles bajo demanda
- La vista pide los trozos de plantas cercanos a la cámara; la simulación publica solo esos.
- Pros: no paga los cambios de plantas lejanas. Contras: interés espacial que cambia al mover la cámara, con latencia de un paso y estados de carga; el render de lejos (HLOD, ADR-0018) también necesita algo de las lejanas.
- Por qué no (recomendada la forma C): ver P6.

## Consecuencias
### Positivas
- Ningún estado compartido entre hilos salvo la cola de listas y la referencia del interés: el determinismo no depende de la vista (lo comprueba un test).
- Panel, lista, capa y cursor coherentes por construcción (una publicación = un paso).
- La simulación nunca espera a la vista a ninguna velocidad (fusión), y la vista nunca espera a la simulación (muestra lo último que tiene).
- Todo lo que decide qué se ve y cómo se mueve se prueba sin Godot.

### Negativas (costes aceptados)
- Una réplica del relieve y de las capas mostradas en el principal: 16 MB por capa `int32` a 4 km (64 MB a 8 km) además de la copia propia de Terrain3D.
- Cada sistema con algo visible escribe y mantiene un publicador además de su estado.
- Activar una capa diaria tarda un paso (o lo que tarde la simulación entre pasos en pausa) en mostrar su primera imagen.
- El agua puede ir hasta T pasos desfasada de los colonos (P4).

## Riesgos
- **Cierre del día más caro:** construir fichas diarias de 1.000 colonos y la foto de la capa activa se suma a los ~50 ms del cierre → se construyen con el grupo de trabajo en la fase 7 (sin cambiar estado); criterio 2 lo mide; si no cabe, la foto de capa se construye por bandas de trozos en los pasos siguientes (la vista muestra la anterior).
- **Fusión mal hecha rompe la réplica** → test de propiedades: con cualquier patrón de toma de la vista (aleatorio con semilla), réplica = publicación completa.
- **Plantas a 10⁷ al cerrar el día:** si muchas cambian de estado visual a la vez (cambio de estación), los trozos sucios pueden ser casi todos → el estado visual es una clase de pocos valores (P6) y el cambio de estación se mide en el criterio 3.
- **Presión del recolector** por los objetos diarios → son pocos y grandes (uno por día y tipo); el resto vive en búferes reutilizados.
- **ADR-0008 cambia en su corrección** (trozo o versión) → este ADR solo usa «trozo común a todas las capas» y «versión = paso de la última edición»; si eso cambia, se revisa D4.
- **ADR-0011 elige otra ubicación** → cambia el ensamblado de la réplica y la interpolación, no el contrato.
- **El hilo del callback de `BufferGetDataAsync` (sin verificar)** → la lectura de la lámina para la vista solo copia los bytes a un búfer propio y no toca el árbol de escena; la textura de la capa se actualiza en el siguiente proceso del hilo principal. Se comprueba en la historia de la capa del agua.
- **Uso de un búfer tras `Release`** (el recolector no lo detecta) → pauta de no retener nada y comprobación de `Generation` en depuración.

## Rendimiento
Cuenta propia (**E**), MVP de 4 km, 1.000 colonos vivos (500 × 2):

| Qué | Forma | Tamaño | Cuándo |
|---|---|---|---|
| Colonos vivos: marco (~48 B) + recorrido (≤ 16 × 12 B) | A | ~50–240 KB | Cada paso |
| Montones (miles × ~24 B), edificios y obras (cientos), zonas | A | ~100–200 KB | Cada paso |
| Trozos sucios de terreno y zonas | C | ~1 KB por trozo y capa | Al editar (decenas de trozos por tramo) |
| Plantas: estado visual por trozo sucio | C | Proporcional a los cambios; un cambio de estación puede tocar casi todo (a medir) | Al cerrar el día y por talas o siembras |
| Ficha diaria de colonos | B | ~0,5 MB | Una vez al día |
| Foto de una capa diaria activa | B | 4–16 MB (`byte` a `int32` por celda) | Una vez al día, solo si está activa |
| Fallecidos | B | Pocos MB tras siglos | Al morir alguien |
| Lámina para capa del agua | lectura del principal | 16 MB (+32 MB con Flujo) | ≤ `capa_agua_refresco_hz`, solo con la capa activa |

- **Hilo de simulación, por paso:** copiar ≤ 0,5 MB ≈ décimas de ms (objetivo ≤ 0,3 ms p99 con 1.000 colonos; criterio 1). A 50x son ~60 MB/s de copia: asumible frente al presupuesto p99 ≤ 4 ms.
- **Cierre del día:** + fichas y foto de capa; objetivo ≤ 10 ms adicionales con el grupo de trabajo (criterio 2).
- **Hilo principal:** tomar, aplicar trozos y devolver publicaciones dentro de los ≤ 0,5 ms por fotograma de la simulación en el principal (`rendimiento.md`); la subida al render, aparte y con tope (ADR-0017).
- **Memoria:** conjunto de 8 búferes × ~0,5 MB = ~4 MB; réplica del relieve 16 MB (64 MB a 8 km) más la capa activa; objetos diarios: el del día y el anterior mientras la vista lo retenga.
- **Guardado:** no afecta: nada de la publicación se guarda.

## Determinismo y mods
- Publicar es solo lectura en la fase 7: no cambia el hash ni el guardado; `ViewInterest` tampoco. La simulación da el mismo resultado con vista, sin vista (SimCli) y con cualquier patrón de consumo.
- La fusión y el tamaño del conjunto cambian qué ve la vista, nunca qué calcula la simulación.
- Mods: la ModApi no expone estas publicaciones a los mods de la simulación (leen con las interfaces de solo lectura de ADR-0021 en su fase 4). Un mod podrá **publicar** una capa o columna registrando un publicador por su ID (ADR-0021).

## Migración
No hay código de publicación todavía. La primera historia de Base crea los tipos del contrato con un publicador falso; la de colonos y la de la réplica del terreno, sus publicadores.

## Criterios de validación
1. Coste de la fase 7 con 1.000 colonos sintéticos y sus recorridos: p99 ≤ 0,3 ms (SimCli con publicación activada).
2. Cierre del día con fichas diarias y una capa diaria activa: ≤ 10 ms más que sin publicación.
3. Cambio de estación con 10⁶ plantas: tamaño de los trozos de plantas publicados y tiempo de aplicarlos en la réplica.
4. A 50x, 10 minutos: la simulación no espera nunca al conjunto (contador de esperas = 0); número de fusiones registrado.
5. **Hash igual** con publicación desactivada, activada y con `ViewInterest` aleatorio por paso (misma semilla, mismos días).
6. **Interpolación sin Godot** (`Presentation.Tests`): la posición está siempre sobre la polilínea del recorrido; f congelada da la misma posición; un salto o una publicación fusionada no interpola; la hora interpolada es continua y monótona a cada velocidad, también al reescalar f.
7. **Réplica reconstruida = incremental**: para pasos al azar, la réplica construida por deltas (con tomas aleatorias de la vista y fusiones) es igual a la construida desde una publicación completa. Con fusiones, la secuencia de avisos recibida por la vista es igual a la de todos los pasos concatenados (no se pierde ninguno).
8. Panel y lista: todos los campos con el mismo `Step`; el texto no cambia más de `refresco_panel_hz` veces por segundo con 50x (reloj inyectado).
9. Test de arquitectura: `Presentation` y `Game` no referencian tipos de estado de trabajo de `Simulation` fuera de `TheGrass.Simulation.Publication` y de los comandos.
10. Lectura de la lámina para la capa del agua (P5) durante una tormenta de diseño: ms en el hilo principal con Profundidad (16 MB) y con Flujo (48 MB) a `capa_agua_refresco_hz`, sumados a los 10 ms del agua (ADR-0001 D14); si no cabe, se baja la cadencia de esa capa en tormenta.

## Revisión previa a la escritura
2026-12-01, con el borrador ya escrito y en un commit (sesión sin ventana); correcciones aplicadas en esta misma versión.
- **godot-csharp-specialist: CONCERNS, sin bloqueo de diseño.** Aplicado: un span no puede ser campo de una clase, así que los getters lo construyen desde un array y un contador (Interfaces); no se conserva nada tras `Release` y en depuración se comprueba una `Generation`; los objetos B sí se pueden retener (Pautas); `Volatile` para `ViewInterest` y `GameStatePublication` y sellado antes de encolar (D2, D8); nunca se fusiona sobre una publicación encolada (D2); fotos grandes en arrays reutilizables (D4). Va a Riesgos: el hilo del callback de `BufferGetDataAsync`.
- **technical-director: CONCERNS.** Los TR de la fila están cubiertos y se respetan las premisas y los trozos y el almacenamiento por filas de ADR-0008; las recomendadas son razonables. Aplicado: la fusión se hace en el búfer propio sin sellar y no hay espera (D2, que contradecía a D1); los sucesos se concatenan en la fusión y los mide el criterio 7; nota sobre ADR-0002 D7 (D2); la carga inicial va como objeto B (D4); criterio 10 para la lectura de la lámina en tormenta; la petición pendiente del agua es estado (D10); la foto de capa diaria lleva su paso de origen (D5).
- **Sincronía de nombres con las especificaciones:** se usan los nombres que ya existen (`refresco_panel_hz`, la cadencia `diaria`/`paso`, `ElevationEdits`, `ChannelEdits`, `TerrainChangeSet`, `ISimulationView`). Son nuevos y no figuran en ninguna especificación `capa_agua_refresco_hz` (presentación) y `cadencia_lamina_caminos_pasos` (`data/agua/`): los adoptará la especificación dueña al aprobarse el ADR.

## Preguntas abiertas
1. Cerrada (decisión del usuario, 2026-12-01). P1, intercambio: conjunto de 8 búferes con fusión (recomendada, aplicada) / doble con copia en la vista / triple clásico.
2. Cerrada (decisión del usuario, 2026-12-01). P2, colonos: todos los vivos cada paso con ficha diaria por referencia (recomendada, aplicada) / suscripción de interés por colono.
3. Cerrada (decisión del usuario, 2026-12-01). P3, capas diarias: foto inmutable del día solo de la capa activa (recomendada, aplicada) / réplica por trozo de todas las capas siempre.
4. Cerrada (decisión del usuario, 2026-12-01). P4, agua visible: aceptar desfase de hasta T pasos y que el agua termine el paso en curso al pausar (recomendada, aplicada) / frenar el despacho del agua al instante visible.
5. Cerrada (decisión del usuario, 2026-12-01). P5, capa del agua y cursor: lámina leída por el principal a `capa_agua_refresco_hz` (provisional 2) solo con la capa activa (recomendada, aplicada) / textura viva más lectura puntual.
6. Cerrada (decisión del usuario, 2026-12-01). P6, plantas: estado visual como clase de pocos valores publicada por trozo sucio (forma C; recomendada, aplicada) / trozos visibles bajo demanda.
7. Cerrada (decisión del usuario, 2026-12-01). P7, recorrido del colono: vértices de giro con instante, tope 16 por paso (recomendada, aplicada) / inicio y fin más la ruta compartida de ADR-0014.
8. Cerrada (decisión del usuario, 2026-12-01). P8, lámina para caminos: `cadencia_lamina_caminos_pasos` en `data/agua/`, provisional 15 (recomendada, aplicada; la confirma `logistica/caminos`).

## Decisión del usuario
El 2026-12-01 el usuario confirmó P1 a P8 con la recomendada. ADR-0008 se aprobó ese mismo día. Aprobado el 2026-12-01, junto con ADR-0011.

## Notas posteriores
- **2026-12-02 (revisión de arquitectura, texto residual; admin; sin cambiar ninguna decisión ni texto anterior).** Estado real: este ADR está **aprobado desde el 2026-12-01** (P1 a P8 con la recomendada). «Fecha de la decisión» («Pendiente (borrador del 2026-12-01)») es anterior a la aprobación, y las dos menciones «ADR-0008 (borrador)» («Última verificación» y Contexto) también: ADR-0008 está aprobado desde el 2026-12-01.
- **2026-12-02 (revisión de arquitectura, conflicto 1; decisión del usuario, admin).** `PathVertex` (D7 e Interfaces) **pasa a enteros de milímetro**: x y z en `int32`, milímetros desde la esquina (0, 0) del mapa, en lugar de «metros como `float`»; el instante sigue en `int` de ms. `Presentation` y `Game` convierten a `float` al dibujar. Así el contrato de publicación, que vive en `TheGrass.Simulation.Publication`, cumple la prohibición de `float` de ADR-0004 sin exención (la única exención es el caudal por cara del agua; nota de la misma fecha en ADR-0004). El tope de 16 vértices por paso y el resto de D7 no cambian.
- **2026-12-02 (revisión de arquitectura, conflicto 3; decisión del usuario, admin).** Presupuesto del cierre del día: los «≤ 10 ms adicionales» de la fase 7 en el cierre son un tope **propio de la publicación, separado** de los 50 ms de simulación del cierre (ADR-0002 P9): 50 ms + 10 ms, y cada parte se mide contra el suyo.
- **2026-12-02 (admin, propagación de ADR-0016, aprobado el 2026-12-02).** Se añade a lo que se publica, sin cambiar el mecanismo: (1) la **red de caminos con sus piezas** (nodos, tramos y polígonos de tramos y uniones) y la **tabla de caras con canal**, como objetos inmutables por referencia (forma B), porque los leen el fantasma y los evaluadores de la vista previa (ADR-0016 D6 a D8); (2) `ViewInterest` (D8) lleva además la **región de interés de la herramienta abierta**, y la columna completa de estratos se publica solo para los trozos de esa región; sigue sin ser estado: no entra en el hash, el guardado ni el registro. Las posiciones de todo lo publicado van en enteros de milímetro (ADR-0016 D2).
- **2026-12-03 (admin, propagación de ADR-0022, aprobado el 2026-12-03; sin cambiar ninguna decisión ni texto anterior).** Publicación de los avisos: (1) los **sucesos de aviso** (`Appeared`, `Updated`, `Escalated`, `Reactivated`, `Resolved`, `Closed`, `Rekeyed`, `OrderedAs`, cada uno con identificador, paso y secuencia) son sucesos de la categoría A y se concatenan al fusionar publicaciones; (2) la **tabla de avisos vivos** va en la categoría A con un contador de versión y se copia solo en los pasos en que cambia; una publicación completa (tras cargar) la lleva entera y sin sucesos, y nada cuenta como nuevo (ADR-0022 D8).
- **2026-12-07 (admin, ADR-0014, 0017 y 0018 aprobados; sin cambiar el texto anterior).** Se añade a lo que se publica, sin cambiar el mecanismo: (1) el **marco del colono lleva el bit de superficie `OnDeck`**, para que la vista tome la altura del tablero (ADR-0014 D4, ADR-0018 D11); (2) la copia por paso lleva la **lista de islas vivas con su huella** por tramos de fila, copiada solo cuando cambia (ADR-0014 D5, ADR-0018 D6); (3) la **cota máxima de la superficie del agua por trozo**, como columna de forma A, para la cámara (ADR-0017 D12; falta comprobar que `WaterChunkSummary` la lleve y, si no, anotarlo en ADR-0001); (4) el **«estado visual» de las plantas** publicado por trozo tiene que dar lo que pide ADR-0018 D2 (especie, posición, S, etapa, σ, estado, fracción restante, rebrote, fruta e identificador), además de la herbácea por celda; su historia comprueba que cabe en la forma C.
- **2026-12-13 (admin, decisión D31 del 2026-12-12; sin cambiar ninguna decisión ni texto anterior).** El usuario aprobó que `Game` use `GameSession`, `SessionCreation` y `ThreadedSimulationRunner` para montar la partida (ADR-0029; se amplía la guardia de arquitectura). La vista recibe solo `Session.View`. Detalle: `production/informes/decisiones-2026-12-12.md`; historia montaje 013.
- **2026-12-28 (admin, con permiso del usuario; sin cambiar el mecanismo ni el texto anterior).** Se añade a lo que se publica la **forma dibujada de cada excavación** (línea, ancho y cota del fondo, en enteros de milímetro), que se conserva al terminar el encargo, para que la vista dibuje sus bordes (nota de ADR-0017 de la misma fecha).
