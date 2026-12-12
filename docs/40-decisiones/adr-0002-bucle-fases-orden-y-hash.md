---
titulo: ADR-0002 — Bucle, fases, orden y hash
sistema: transversal
estado: aprobado
fecha: 2026-11-30
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/determinismo.md, docs/20-arquitectura/rendimiento.md, docs/20-arquitectura/agua-nucleo.md, docs/20-arquitectura/capas.md, docs/30-investigacion/spike-bucle-entidades.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/interfaz/camara-y-controles/especificacion.md, docs/10-sistemas/logistica/transporte/especificacion.md, docs/10-sistemas/colonos/transporte/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md]
sustituye: nada
origen: sesión en paralelo adr-bucle (sin usuario delante); decisiones del usuario del 2026-11-30 sobre SP-2/SP-3 ya aplicadas; lo no decidido lleva la recomendada aplicada y marcada
---

# ADR-0002 — Bucle, fases, orden y hash

## Resumen
Fija cómo avanza la simulación: paso fijo de 60 s de mundo, seis fases por paso con subfases del agua, un orden único de procesos declarado por los sistemas, los pasos diarios (incluido el diferido de hidrología) y el contrato del hash del estado. La simulación corre en un hilo propio con publicación doble, el agua de GPU se despacha por cola al hilo principal, el cierre del día se paraleliza con particiones fijas y los viajes cortos se resuelven con «crédito de tiempo» y, en cadenas de tramos cortos, con el «viaje encadenado» (traspasos con instante).

## Fecha de la decisión
2026-11-30 (decisiones sobre SP-2/SP-3) y 2026-12-01 (P1 a P13 confirmadas; ver «Decisión del usuario»).

## Última verificación
2026-12-01, frente a `partida/tiempo` (aprobada; reglas 6 a 12 con el crédito de tiempo, CA-62, Estados, F4), `logistica/transporte` (CA-52, CA-69, CA-70), `camara-y-controles` (regla 21, F8), ADR-0001, ADR-0004, ADR-0005, ADR-0007 y el spike `spike-bucle-entidades`. No usa APIs de Godot en `Simulation`.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-tiempo-001 | Paso fijo, divisor de 86.400 y 1.800; mismo resultado a cualquier velocidad | D1: `paso_mundo_s` = 60; la velocidad solo cambia cuándo se autoriza cada paso (D8) |
| TR-tiempo-010, TR-camara-005 | Latencia acotada en todas las velocidades y en el modo adaptativo | D9: excepción de tramos largos (velocidades < 1x y adaptativo): pausa y cambio de velocidad actúan sobre la fracción restante del tramo |
| TR-tiempo-015, TR-tiempo-011 | Velocidades 0,1 · 0,25 · 1 · 5 · 50, franjas solo a 1x, día de 600 s; modo adaptativo N = 4 sin escribir la simulación | D8 y tabla de velocidades: todo es presentación sobre el reloj de pasos |
| TR-tiempo-012 | Seis fases, contador que suma al terminar la fase 2, cada proceso escribe solo su estado | D2 y D3 |
| TR-tiempo-013, TR-tiempo-008, TR-suelo-003, TR-veg-005, TR-trab-003, TR-ciclo-005, TR-ocio-004, TR-ltrans-006, TR-obras-005, TR-edif-004 (orden), TR-zonas-007, TR-avisos-006 (parte) | Orden parcial declarado por sistema, lista única con desempate estable y error de ciclo; órdenes concretos de las fases 2 y 3 | D4: descriptores, orden topológico, aristas de partida y dos tests |
| TR-tiempo-004, TR-veg-003, TR-clima-004 | Paso diario pesado; vegetación a escala; foto diaria del clima | D6 y D7: hilo propio y cierre del día en paralelo con particiones fijas |
| TR-tiempo-005, TR-suelo-002 | Tasas de varios días naturales en un paso diario | D5: el bucle entrega los días naturales exactos; el método de integración queda con recomendada (P8) |
| TR-agua-021 | Foto del último paso del día para los estados diarios de hidrología | D5: paso diario diferido (C3) |
| TR-tiempo-006 | Quién ejecuta los pasos y la pausa; corte del lote en un aviso crítico | D8: planificador en la presentación, ejecutor en `Simulation`; el ejecutor se detiene tras un paso con aviso crítico nuevo |
| TR-tiempo-016 (mecanismo) | Interpolación de la vista entre pasos | D7 y D9: dos publicaciones consecutivas y fracción del tramo; el contenido es de ADR-0010 |
| TR-determinismo-006 | Hash del estado por tiempo de mundo (mitad y final del día) | D11 |
| TR-determinismo-005 (particiones) | Mismo resultado con 1 y con N hilos | D6; lo numérico es de ADR-0004 D9 y el orden de las colecciones, de ADR-0006 |
| TR-ltrans-003 (parte del bucle) | Viajes cortos frente a «todo comando de k se aplica en k + 1» | D10: crédito de tiempo; la forma del comando es de ADR-0003 |
| TR-nec-001 | Coste por paso de N colonos a 50x | 120 pasos/s a 50x con el paso de 60 s; presupuesto en «Rendimiento» |
| TR-recur-003 (cadencia) | Deterioro y caducidad como tasa lenta diaria | D5: paso diario interno de recursos; su llegada como comando es de ADR-0003 |
| Premisas: `Simulation` en C# puro; simulación determinista | — | El hilo, la cola y los búferes son .NET puro; Godot solo aparece en el anfitrión (`Game`) |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono solo en el anfitrión; el bucle no aplica (solo Simulation) |
| Ensamblado | Simulation (fases, orden, ejecutores, hash); lógica de presentación sin Godot (planificador de pasos; ensamblado según ADR-0011); Game (anfitrión: fotograma, cola del agua); tools/SimCli |
| Capa | Base |
| APIs de Godot usadas | Ninguna en `Simulation`. En `Game`: `_Process` para drenar colas y leer publicaciones; el `RenderingDevice` principal solo desde el hilo principal (ADR-0001 D2) |
| Verificación | Context7 (4.7, «Thread-safe APIs», ya citado en `vision-general.md` C5): el árbol de escena no es seguro entre hilos y la GPU desde otro hilo provoca esperas. Sin verificación nueva en esta sesión |
| Qué probar antes de dar por buena la decisión | Que un hilo .NET propio convive con Godot mono sin bloqueos al cerrar o recargar la partida; que el despacho del agua por cola mantiene las 0 esperas de S-4 con R = 3; fotograma real con render (SP-8) |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0001 (aprobado), ADR-0004 (aprobado), ADR-0005 (aprobado), ADR-0007 (aprobado). **ADR-0003** (comandos; aprobado el 2026-12-01, justo antes que este) para la forma de la cola y de la clave. ADR-0006 (entidades) no es dependencia: el bucle no usa tablas de entidades y ADR-0006 se apoya en este (ver «Nota de orden») |
| Permite | ADR-0010 (publicación), ADR-0012 (guardado: reutiliza el escritor canónico), ADR-0013 (humedad en el paso diario), ADR-0014 y ADR-0015 (rutas y asignación dentro de la fase 2), ADR-0023 (foto del clima) |
| Bloquea | Las historias del bucle (reloj, ordenador topológico, ejecutor de fases), SimCli con hash y toda historia de sistema (cada una implementa `IHashableState` y declara sus procesos) |
| Nota de orden | Puede aprobarse sin ADR-0006: la Base no usa tablas de entidades. Debe aprobarse después o a la vez que ADR-0003 (orden de `vision-general.md`) |

## Contexto
### Problema
`partida/tiempo` (aprobada) define seis fases, cinco velocidades, el día de 600 s y que la velocidad no cambia el resultado, y deja al ADR: el tamaño del paso, la latencia en las velocidades lentas, dónde corre el paso, cómo se reúnen los órdenes que declaran las especificaciones, el paso diario pesado, el tope de pasos y el hash. ADR-0001 añade que el agua de GPU usa el `RenderingDevice` principal (C5) y reserva hasta 10 ms por fotograma (C8). La revisión del lead-programmer pide el contrato del hash desde la primera historia.

### Restricciones (técnicas, de rendimiento, de las premisas)
- **`partida/tiempo`, regla 12:** fases 1 a 6; todo comando de k se aplica en la fase 1 de k + 1; paso diario diferido (C3); un paso no se parte; se pierde tiempo real, nunca pasos (regla 11).
- **ADR-0001:** `IWaterSolver` no bloqueante (`BeginStep`/`Advance`/`TryTakeSummary`); subpasos fijados con el resumen de k − R; reparto en fotogramas con resultado idéntico (D6, D14); mismo hash solo en la misma máquina y solver (D11). Su nota del 2026-11-30 deja a este ADR las subfases de la fase 2.
- **ADR-0004:** cantidades en `long`, `Ratio`, restos de acumulador en el hash; reducciones en orden fijo con particiones definidas por los datos (D9); el hash de partida debe ser igual entre equipos (decisión del usuario), con la salvedad del agua.
- **ADR-0005:** azar por clave sin estado: el orden de procesos no afecta a las tiradas; este ADR da el paso y el día que entran en la clave.
- **ADR-0007:** los parámetros (`paso_mundo_s`, topes) viven en `data/` con esquema.
- **Conflictos resueltos por el usuario (2026-11-30):** C1 (subfases), C2 (comandos en fase 1), C3 (paso diario diferido), C7 (trabajo → necesidades → colonos/transporte). C5 y C8 los resuelve este ADR.

### Spike
`docs/30-investigacion/spike-bucle-entidades.md` (SP-2 y SP-3, concluyente; una máquina i7-13700HX de 24 hilos; carga sintética sin rutas, asignación ni agua real):
- Paso normal: 22–38 µs de mediana con 1.000 colonos; p99 por fotograma a 50x ≤ 0,4 ms. El coste no distingue 12, 15, 30 y 60 s.
- Cierre del día en un hilo: 54 ms con 10⁵ plantas (clima ~30 ms, suelo ~9 ms, vegetación ~14 ms), 127 ms con 10⁶ y 586 ms con 10⁷. Con 24 hilos y particiones fijas: 21,8 ms (10⁶) y 106 ms (10⁷), con el mismo hash.
- Mismo hash en dos procesos, con 1 y 24 hilos y entre las tres opciones de almacenamiento cuando la lógica no depende del orden de recorrido. Arch recorre al revés y Friflo cambia de orden con la historia.
- Viajes cortos sin crédito: +56 % a +680 % por tramo con un paso de 60 s; con crédito de tiempo, +0 % en un tramo aislado.
- Latencia por paso a 0,1x: 4,17 s con 60 s; 0,83 s con 12 s.

## Decisión

### D1. Paso de mundo
- `paso_mundo_s` = **60** (divide 86.400 y 1.800): 1.440 pasos por día. Vive en `data/partida/tiempo` como parámetro técnico validado, se guarda con la partida (regla 13 y caso 11 de tiempo) y los mods no lo parchean (decisión del usuario, 2026-12-01 — P7).
- Contador de pasos `long`. Hora, fecha y días naturales se derivan del contador con enteros y `Ratio` (ADR-0004 D3), con productos intermedios en 128 bits (D2): el límite es el del contador, más de 10⁹ años.
- La fecha del inicio del paso se calcula una vez antes de la fase 1 y queda fija en el contexto del paso para las fases 1 a 4 (no se deriva del contador, que ya cuenta k desde el final de la fase 2).
- `pasos_por_s_max` = **2.400** (el peor caso de datos válidos de F4 con un paso de 60 s: 100x y día de 60 s) (decisión del usuario, 2026-12-01 — P6).

### D2. Fases del paso k
Las de la regla 12 de `partida/tiempo`, sin cambios. Entre paréntesis, quién escribe.

| Fase | Qué pasa | Notas |
|---|---|---|
| 0 (técnica) | Se fija el contexto del paso: k, fecha de inicio, si cierra el día, si es el paso diferido | No es una fase de diseño; nada cambia de estado |
| 1 | Órdenes y comandos pendientes en el orden total de ADR-0003 (el dueño, al aplicar) | Las ediciones de cota y canal van a las entradas del agua |
| 2 | Procesos por paso, en el orden de D4 (cada proceso, solo su estado). Empieza con las subfases del agua (D3). El contador suma k al terminar | Fecha del inicio del paso |
| 3 | Si el paso cierra el día: anuncios (día, estación, año) y pasos diarios internos; si es el paso diferido: los diarios diferidos (D5) | Ven los días naturales hasta las 24:00 |
| 4 | Suscriptores externos (mods), por identificador, anuncio por anuncio (nadie escribe: leen y emiten comandos) | — |
| 5 | Avanza el reloj; si cierra el día, clima cambia (incluida la foto del microclima) | Clima es el único que cambia aquí |
| 6 | Avisos críticos del paso | Marca el resultado del paso con «aviso crítico nuevo» (D8) |
| 7 (técnica) | Publicación (D7) y, si toca, hash (D11) | No cambia el estado |

### D3. Subfases del agua en la fase 2 (C1)
Son los tres primeros procesos de la fase 2, del sistema `agua`:
- **2a `agua.entradas`:** cierra `CellDeltas` con las extracciones y aportes pedidos desde el 2a anterior (fases 2 y 3 del paso k − 1), sumados por celda en orden estable y en enteros; añade la lluvia del paso y las ediciones de la fase 1.
- **2b `agua.paso`:** calcula N con el resumen del paso k − R y envía la petición del paso k (D7). Si el resumen k − R no ha llegado, espera.
- **2c `agua.publicacion`:** publica a los demás sistemas el resumen k − R y, si toca, pide la lámina o da por usable la pedida en p (a partir de p + R, nunca «cuando llegue»).

Los demás procesos de la fase 2 leen lo publicado en 2c. «Fase 4» y «fase 5» de ADR-0001 y `agua-nucleo` §8 son 2b y 2c.

### D4. Orden de procesos: declarado, único y probado
- Cada proceso tiene un **identificador de texto estable** `<sistema>.<proceso>` (misma convención que los propósitos de ADR-0005) y un descriptor: fase, cadencia (por paso, cierre del día, diferido), «después de» y «antes de» por identificador, y ancla opcional `primero`/`último` (como mucho una por fase).
- Los descriptores se declaran en código (son comportamiento, no balance). Al arrancar se ordenan topológicamente por fase; **desempate: comparación ordinal del identificador**. Un ciclo, una referencia a un identificador inexistente o dos anclas iguales son errores de validación que nombran los procesos.
- Los suscriptores externos (fase 4) se ordenan por identificador de mod, nunca por orden de carga.
- Los avisos y comandos emitidos en una fase heredan este orden (TR-avisos-006: el orden entre emisores es el de sus procesos).
- **Dos tests:** la lista resultante del MVP, fijada como lista dorada (un cambio de orden se ve en la revisión), y que un ciclo falla al validar.

Aristas de partida (de las especificaciones; la lista dorada las fija):
- **Fase 2:** `agua.entradas` → `agua.paso` → `agua.publicacion` → edificios (Anegado) → publicaciones a necesidades; obras después del agua y de «Bajo agua»; obras y logística publican puestos → trabajo asigna → necesidades → colonos/transporte → logística asigna viajes (C7 y C-A8); ocio después de necesidades y trabajo; rescate por paso de caminos con ancla `último`. Zonas (aforo y reparto de genéricos) antes de «trabajo asigna» (decisión del usuario, 2026-12-01 — P10, TR-zonas-007).
- **Fase 3, cierre del día:** hidrología → suelo → vegetación → cultivos; caminos después de hidrología; reinicios por estación (caminos, avisos) después de la evaluación de Inundado; trabajo → atributos → ciclo de vida → necesidades; pozos, rejilla de paseo, maduración y deterioro sin dependencias declaradas (desempate por identificador).

### D5. Pasos diarios
- **Cierre del día:** en la fase 3 del paso que termina a las 24:00, tras los anuncios. El contexto entrega la fecha del día que se cierra y los días naturales sumados como `Ratio` exacto.
- **Paso diario diferido (C3):** un proceso con cadencia `diferido` corre en la fase 3 del paso p + R, con p el último paso del día d (el R-ésimo paso del día d + 1), con la lámina pedida en p y la fecha del anuncio del día d. Hoy solo el paso diario de hidrología (estados, tramos cortados, días sin lámina). Quien lee esos estados en el cierre del día lee los del día d − 1. El «diferido pendiente» y su anuncio son estado (hash y guardado).
- **Foto del clima:** sigue en la fase 5 del paso que cierra el día, paralelizada (D6). Su resolución es de ADR-0023.
- **Tasas de varios días naturales (TR-tiempo-005):** el bucle no integra; cada proceso diario declara su método. Recomendada: solución exacta donde exista forma cerrada y, donde no, subpasos fijos por día natural con el número en `data/` (recomendada confirmada el 2026-12-01; el número de subpasos lo fija el spike R-04/SP-7 — P8).

### D6. Cierre del día en paralelo
Decisión del usuario: el cierre no cabe en un fotograma (≥ 50 ms en un hilo) y se paraleliza con particiones fijas y suma en orden fijo.
- **Particiones definidas por los datos, no por los hilos:** rejillas, por bandas de filas de trozos; tablas de entidades, por bloques de tamaño fijo de filas en orden de id. El tamaño de banda y de bloque son constantes técnicas; el número de particiones no depende del número de hilos.
- Cada partición escribe solo en sus celdas o filas. Lo que cruza particiones (dispersión, hojarasca, comandos, avisos) sale a un búfer por partición; los búferes se combinan **en orden de partición** y los conflictos se resuelven por clave (la menor gana), nunca por llegada.
- Las reducciones de `double` combinan los parciales en orden de partición (ADR-0004 D9).
- El número de hilos de trabajo es configuración del anfitrión; con 1 hilo se ejecutan las mismas particiones en el mismo orden.
- Lectura aplicada de «se reparte»: el cierre sigue dentro del paso que cierra el día; no se trocea en varios pasos (eso cambiaría lo que ve cada sistema y el caso 5 de tiempo) (decisión del usuario, 2026-12-01 — P1).

### D7. Hilos y qué cruza
- **Hilo de simulación** (propio, creado por el ejecutor de `Simulation`): ejecuta los pasos autorizados, uno tras otro. Usa un grupo de hilos de trabajo propio para D6.
- **Hilo principal** (Godot): planificador de pasos, render, interfaz y **todas** las llamadas al solver de GPU.
- No hay estado mutable compartido. Solo cruzan estas cosas, por colas o intercambios seguros entre hilos:

| Sentido | Qué | Cómo |
|---|---|---|
| Principal → simulación | Autorización de pasos (hasta qué paso, tope) y retirada de los no empezados | Control con cerrojo; la simulación toma un paso cada vez |
| Principal → simulación | Órdenes del jugador | Bandeja de entrada; se vacía de forma atómica al empezar la fase 1 y se sellan con ese paso |
| Principal → simulación | Resúmenes y láminas del agua (lecturas de GPU), con su número de paso | Bandeja de entrada; la simulación los usa en pasos fijos (k − R, p + R) |
| Simulación → principal | Peticiones de paso de agua (k, entradas, N) y de lámina | **Cola del agua (C5)**, en orden de paso; el principal hace `BeginStep`/`Advance(m)` dentro del presupuesto de ADR-0001 D14 |
| Simulación → principal | Publicación del estado para la vista | **Publicación doble**: la simulación escribe el búfer trasero al final del paso y lo intercambia; la vista conserva las dos últimas para interpolar. Las rejillas grandes no se copian por paso (versión por trozo, ADR-0010) |
| Simulación → principal | Resultado del paso: número, avisos, «aviso crítico nuevo», tiempos | Cola de resultados |
| Simulación → principal | Excepción no controlada | Detiene el ejecutor y se muestra; nunca se traga |

- **La simulación puede ir por delante del agua hasta R pasos**, porque el paso k solo necesita el resumen de k − R. Esperar al final del agua de cada paso limitaría a un paso por fotograma (60 pasos/s, menos que los 120 de 50x) (decisión del usuario, 2026-12-01 — P2; matiza `agua-nucleo` §5, «el mundo no avanza hasta que termina»: no avanza más de R pasos).
- **SimCli y tests:** ejecutor en línea (sin hilo) y `CpuWaterSolver` detrás de la misma cola, atendida en línea. Mismo resultado que con hilo.
- Guardar y calcular el hash se piden desde el principal y los atiende la simulación entre dos pasos, tras vaciar el agua pendiente.

### D8. Reloj de pasos, tope y pausa automática
- El **planificador de pasos** (reloj de pasos s_k y d_k, estados, estado pedido, velocidad real, guarda y enfriamiento) es lógica de presentación sin Godot, con reloj inyectado (ensamblado según ADR-0011). `Simulation` no conoce velocidades ni opciones.
- «Ejecutar el paso k en el primer fotograma con t ≥ s_k» pasa a ser **autorizarlo**; se publica en el primer fotograma con t ≥ s_k + d_k en que el paso ya ha terminado. Lo observable es lo que describe Estados de `partida/tiempo`.
- **Tope:** el número de pasos autorizados y sin terminar no supera T = máx(1, ⌈2 × pasos_por_s / 60⌉) (4 a 50x). Lo que el tope no deja autorizar pierde tiempo real (regla 11) (decisión del usuario, 2026-12-01 — P5).
- **Pausar** retira la autorización de los pasos no empezados (son los «pendientes» de «Acciones con atraso»).
- **Aviso crítico:** el ejecutor se detiene siempre tras un paso con aviso crítico nuevo. El planificador decide con la opción y el enfriamiento (datos de presentación) si pausa o vuelve a autorizar.

### D9. Comportamiento a cada velocidad
| Velocidad | Pasos por s real | Duración real de un paso | Vista |
|---|---|---|---|
| 0,1x | 0,24 | 4,17 s | Interpolación; tramo largo (excepción) |
| 0,25x | 0,6 | 1,67 s | Interpolación; tramo largo (excepción) |
| Adaptativo (N = 4, 0,0278x) | 0,067 | 15 s | Interpolación; tramo largo (excepción) |
| 1x (franjas) | 1,33 (peso 1) · 2,21 (trabajo) · 22,1 (noche) | 0,753 · 0,45 · 0,045 s | Interpolación |
| 5x | 12 | 83 ms | Interpolación |
| 50x | 120 | 8,3 ms (2 pasos por fotograma) | Última publicación; el cierre del día llega cada 12 s reales |

- **Interpolación:** durante el tramo [s_k, s_k + d_k] la vista muestra la mezcla de las publicaciones k − 1 y k con la fracción (t − s_k) / d_k. La publicación de un colono incluye el recorrido hecho en el paso, para que la interpolación siga la ruta y no corte esquinas (contenido: ADR-0010 y ADR-0014).
- **Excepción de tramos largos** (decisión del usuario): `paso_real_max_s` se valida solo en las velocidades ≥ 1x. En las velocidades < 1x y en el modo adaptativo:
  - **Pausar** hace efecto en el fotograma de la acción: congela la interpolación y suspende el reloj de pasos en la fracción en curso. Al reanudar, el tramo sigue desde ahí. La simulación no se entera: el paso k ya estaba calculado y las órdenes dadas en esa pausa se sellan con k + 1.
  - **Cambiar de velocidad** (también la entrada y salida del modo adaptativo) reescala la fracción restante del tramo con la d de la velocidad nueva (decisión del usuario, 2026-12-01 — P3).
  - Los avisos y la pausa automática del paso k se siguen publicando al terminar su tramo.
  - El modo adaptativo deja de exigir `n_adaptativo` × `paso_real_max_s` ≥ `paso_mundo_s`.
- Nada de esto cambia qué pasos se ejecutan ni su resultado.

### D10. Viajes cortos: crédito de tiempo (C2)
- Los traspasos siguen siendo comandos: emitidos en el paso k, aplicados en la fase 1 de k + 1.
- El colono que llega a su destino con tiempo de movimiento sobrante lo conserva como **crédito** y lo gasta en el tramo siguiente, en la fase 2 de k + 1. El crédito es estado del colono (en ms, ADR-0004), entra en el hash y en el guardado.
- Es lo que ya dice la regla 12 de `partida/tiempo` (CA-62) y `logistica/transporte` (CA-70), propagado el 2026-11-30: sin excepción para operaciones de un único dueño.
- Detalle con la recomendada aplicada (decisión del usuario, 2026-12-01 — P4): el crédito no supera un paso (sin tope crecería sin límite en el caso de abajo); se pierde si en k + 1 el colono no empieza a moverse; se conserva aunque el comando se rechace.
- **Viaje encadenado (P13, decisión del usuario, 2026-12-01: opción (b)).** En el paso k el colono emite los traspasos siguientes de su viaje (cargar en A, descargar en B…) con su **instante dentro del paso k + 1** (offset en ms desde el inicio de ese paso, calculado con su crédito de tiempo). La fase 1 de k + 1 los aplica en orden de instante (clave de ADR-0003 D4: paso, etapa, instante, origen, emisor, secuencia). Si uno se rechaza, los posteriores del mismo viaje se descartan y el colono replanifica. Sigue cumpliéndose «todo comando de k se aplica en k + 1» y el dueño único. Pérdida esperada en tramos encadenados: 0 %. **Sin medir:** se valida con logística real (CA-52) y SimCli (criterio 11); lo que no se mida queda como riesgo.
- **Análisis previo que motivó P13 (sin medir; contradecía en parte «+0 %» de CA-62 para tramos encadenados, ya resuelto por el viaje encadenado)**: cada traspaso necesita la fase 1 del paso siguiente, así que un colono completa **como mucho un tramo con traspaso por paso**. El crédito quita la pérdida cuando el tramo dura un paso o más; en una cadena de tramos más cortos que un paso (menos de 78 m a 1,3 m/s) el crédito se acumula hasta el tope sin poder gastarse y cada tramo ocupa un paso entero: pérdida = `paso_mundo_s` / duración del tramo − 1 (un acarreo a 30 m, 23 s por tramo: +160 %; CA-52 de logística pasaría de ~17,5 h a ~45 h). SP-2 (M9) calculó el tramo aislado, no la cadena. Opciones:
  - (a) Aceptarlo: el acarreo corto rinde un tramo por minuto de mundo y se calibra F3 con ello.
  - (b) **Elegida por el usuario (2026-12-01): viaje encadenado.** El comando de traspaso lleva el instante de mundo en que el colono llegó; al aplicarse en la fase 1 de k + 1, el colono puede haber emitido ya en k los traspasos siguientes de su viaje (cargar en A, descargar en B) con sus instantes, calculados con su crédito; la fase 1 los aplica en orden de instante y, si uno se rechaza, los posteriores del mismo viaje se descartan y el colono replanifica. Sigue cumpliéndose «todo comando de k se aplica en k + 1» y el dueño único; la forma del comando es de ADR-0003.
  - (c) La excepción de C2 para operaciones de un único dueño dentro de la fase 2 (retirada en la propagación del 2026-11-30).
  - (d) Paso más corto: no lo arregla (a 12 s, los tramos de menos de 16 m siguen igual) y contradice la decisión 1.
  
  Decidido: crédito de tiempo más viaje encadenado (b). Queda por medir con logística real (criterio 11).

### D11. Contrato del hash del estado
Obligatorio desde la primera historia de cada sistema.
- **Qué entra:** todo lo que influye en el futuro de la partida: el estado de cada sistema y mod, el contador de pasos, la cola de comandos pendientes con su orden y sus contadores de secuencia, los restos de acumulador, los créditos de tiempo, el diferido pendiente, las entradas del agua acumuladas, los R resúmenes pendientes y la lámina del agua del paso, y `DetMath.Version`.
- **Qué no entra:** publicaciones, cachés e índices derivables (cada uno con un test «reconstruido = incremental»), el reloj de pasos, la velocidad, la guarda, el enfriamiento y cualquier dato de presentación.
- **Orden:** sistemas en orden ordinal de su identificador; dentro de cada uno, campos en orden fijo declarado; entidades **en orden de id** (ADR-0006: tablas propias; el bucle y la exportación no dependen del orden de recorrido de ninguna librería); rejillas por índice de celda. Ningún `Dictionary` ni `HashSet` se recorre sin ordenar por clave.
- **Escritor canónico:** enteros en little-endian de ancho fijo; `double` por sus bits, sin normalizar −0, y un NaN o infinito es un error (ADR-0004 D10); `Int128` como dos `long`; textos como longitud y UTF-8; colecciones con su número de elementos delante.
- **Función:** xxHash64 (la de ADR-0005) por sistema; el hash total combina (identificador, hash) de cada sistema en orden. SimCli imprime el total y, a petición, el de cada sistema, para localizar una divergencia.
- **Cuándo:** tras la fase 6 de los pasos que terminan a las 12:00 y a las 24:00 de mundo (CA-20 y CA-21 de tiempo). SimCli y /soak-test, siempre; SimCli admite además cada paso para depurar. En el juego, solo a petición (obliga a leer la lámina de la GPU).
- **Alcance:** igual entre equipos para todo salvo el agua (ADR-0004); con el agua, misma máquina y mismo solver (ADR-0001 D11). SimCli fuerza `CpuWaterSolver`.
- ADR-0012 reutiliza el mismo escritor para el guardado; el test de continuidad (N días seguidos = N/2 + exportar + importar + N/2) se añade cuando exista la importación.

### Diagrama
```
Hilo principal (Game)                          Hilo de simulación (Simulation)
---------------------                          -------------------------------
fotograma:
  planificador: autoriza pasos (tope T) ─────► toma el paso k
  órdenes del jugador ───────────────────────► 1 comandos (vacía la bandeja)
  cola del agua ◄──── petición (k, entradas, N) 2 agua.entradas → agua.paso → agua.publicacion
    BeginStep / Advance(m) ≤ presupuesto          … procesos por paso (orden de D4)
    resumen k, lámina ───────────────────────► (usados en k + R)
                                               3 cierre del día ║ particiones fijas ║ / diferido
                                               4 mods (leen, emiten comandos)
                                               5 reloj y clima
                                               6 avisos
  vista: publicaciones k−1 y k ◄──────────────  7 publicación doble, resultado, hash
  interpola con la fracción del tramo
```

### Interfaces
Internas de `Simulation` (no son ModApi). Los nombres son provisionales hasta la primera historia; `IWaterSolver` es de ADR-0001 y la cola de comandos, de ADR-0003.
```csharp
namespace TheGrass.Simulation.Loop;

public enum StepPhase : byte { Commands = 1, PerStep = 2, Daily = 3, Subscribers = 4, ClockAndClimate = 5, Alerts = 6 }
public enum Cadence : byte { EveryStep, DayClose, DeferredDayClose }
public enum Anchor : byte { None, First, Last }

// Id is "<system>.<process>", stable text; ties are broken by ordinal comparison.
public sealed record ProcessDescriptor(
    string Id, StepPhase Phase, Cadence Cadence,
    IReadOnlyList<string> After, IReadOnlyList<string> Before, Anchor Anchor = Anchor.None);

public interface IStepProcess
{
    ProcessDescriptor Descriptor { get; }
    void Run(in StepContext context); // writes only its own system's state
}

public readonly record struct StepContext(
    long Step, long StepSeconds, WorldDate StartDate,
    bool ClosesDay, DayAnnouncement? Announcement, // set on day close and on the deferred step
    IPartitionRunner Partitions);

// Runs body(partition) for 0..count-1; count comes from data, never from the thread count.
public interface IPartitionRunner { void Run(int partitionCount, Action<int> body); }

public interface IHashableState
{
    string SystemId { get; }
    void WriteState(ICanonicalWriter writer); // fixed field order, entities by id
}

public interface ICanonicalWriter
{
    void Write(long value); void Write(int value); void Write(byte value); void Write(bool value);
    void Write(Int128 value); void Write(double value); // raw bits; NaN/infinity throw
    void Write(string value); void Write(ReadOnlySpan<byte> value);
    void WriteCount(int count);
}

// Inline (SimCli, tests) and threaded (Game) implementations must give the same hash.
public interface ISimulationRunner
{
    void Authorize(long upToStep);        // host thread
    void RevokeNotStarted();              // pause
    bool TryTakeResult(out StepResult result);
    ulong HashState();                    // served between steps
}

public readonly record struct StepResult(long Step, bool HasNewCriticalAlert, bool ClosedDay);
```
`paso_mundo_s` y `pasos_por_s_max` se exponen en `TheGrass.ModApi` como solo lectura (su superficie es de ADR-0021).

### Pautas de implementación
- **Debe:** un proceso escribe solo el estado de su sistema; lo ajeno lo pide por comando.
- **Debe:** todo proceso declara un `ProcessDescriptor` con identificador estable; ningún orden se fija por el orden de registro o de carga.
- **Debe:** todo sistema con estado implementa `IHashableState` en su primera historia, con un test de doble ejecución con el mismo hash.
- **Debe:** exportar entidades en orden de id y colecciones en orden de clave.
- **Debe:** toda sección en paralelo usa `IPartitionRunner` con particiones definidas por los datos y combina resultados en orden de partición.
- **Debe:** los procesos por paso aplican `StepSeconds`; solo los pasos diarios usan la diferencia de días naturales.
- **Debe:** el agua se pide por la cola; la simulación usa resúmenes y láminas en pasos fijos (k − R, p + R).
- **No debe nunca:** llamar a Godot, al `RenderingDevice` o a `IWaterSolver` de GPU desde el hilo de simulación.
- **No debe nunca:** leer el reloj del sistema, los fps, el número de hilos o la velocidad de juego dentro de un paso.
- **No debe nunca:** resolver un conflicto por «el primero que llega» ni por el orden de recorrido de un contenedor.
- **No debe nunca:** emitir comandos o avisos directamente desde una partición en paralelo (van al búfer de la partición).
- **No debe nunca:** partir un paso ni repartir un paso diario en varios pasos, salvo el diferido declarado.
- **No debe nunca:** usar `Parallel.For` con estado agregado por hilo, `AsParallel` ni `Task` con continuaciones dentro de un paso.
- **No debe nunca:** meter en el hash datos de presentación ni dejar fuera estado que cambie el futuro.

## Alternativas consideradas
### Alternativa 1: paso de 12 s
- Cumple la latencia a 0,1x sin excepción (0,83 s) y reduce la espera de los viajes cortos.
- Contras: 5 veces más pasos por día (600 pasos/s a 50x); 4–5 veces más coste por segundo de mundo en lo que va por paso, justo donde entrarán rutas y asignación; no arregla C2 (+56 % en tramos de 10–20 m) ni el modo adaptativo (3 s por paso).
- No elegida: decisión del usuario (60 s con excepción).

### Alternativa 2: subir `paso_real_max_s` a ≥ 4,167
- Sin código nuevo. Contras: pausar tardaría hasta 4 s a 0,1x y 15 s en el modo adaptativo; relaja también la validación a 1x.
- No elegida: decisión del usuario.

### Alternativa 3: paso en el hilo principal con presupuesto por fotograma
- Lo más simple; basta para los pasos normales (≤ 0,4 ms a 50x). Contras: el cierre del día (≥ 50 ms) da un tirón visible cada 12 s a 50x y comparte los 16,7 ms con el agua (C8).
- Descartada por los datos de SP-2 y por el usuario.

### Alternativa 4: repartir el cierre del día en varios pasos con estado doble
- Evita el hilo. Contras: cada parte debe leer un estado congelado, cambia lo que ve cada sistema el día del cierre y complica el caso 5 de tiempo y el guardado a mitad del reparto.
- No elegida: el hilo propio da el estado congelado a la vista de serie.

### Alternativa 5: viajes cortos con operaciones indivisibles dentro de la fase 2
- El colono carga y descarga en el mismo paso. Contras: rompe «todo comando de k se aplica en k + 1» y el dueño único de los traspasos (recursos, fase 1).
- No elegida: retirada por el usuario (C2, 2026-11-30). Reaparece solo como opción (c) de P13.

### Alternativa 6: el orden de procesos como lista escrita a mano
- Fácil de leer. Contras: cada sistema nuevo y cada mod obligan a editar una lista central; un mod no puede declararse.
- No elegida: TR-tiempo-013 pide orden parcial declarado. La lista dorada del test da la misma legibilidad.

### Alternativa 7: la simulación espera al agua de cada paso
- Mantiene literal «el mundo no avanza hasta que el agua termina». Contras: un viaje de ida y vuelta al hilo principal por paso: 60 pasos/s como mucho.
- No recomendada (P2).

## Consecuencias
### Positivas
- El hilo principal no ejecuta simulación: el cierre del día y los picos de un paso no paran la imagen.
- Un solo mecanismo (tramo reescalable) resuelve la latencia a 0,1x, a 0,25x y en el modo adaptativo.
- El orden de procesos se ve en un test y un mod no lo puede desplazar.
- El hash existe desde la primera historia y el guardado reutiliza su escritor.
- SimCli, los tests y el juego ejecutan el mismo código de paso con otro ejecutor.

### Negativas (costes aceptados)
- Hilos: colas, publicación doble y una clase nueva de fallos (carreras en el anfitrión), aunque no en el estado.
- La vista va un paso por detrás de la simulación y el cierre del día se ve unos fotogramas después.
- La lámina dibujada (GPU) y los colonos publicados pueden diferir hasta R pasos de mundo (3 min).
- Los efectos de un traspaso se ven en el mundo hasta un paso después (media de 30 s de mundo).
- Publicar por paso cuesta una copia por colono (incluida en lo medido).
- Requiere propagaciones a especificaciones aprobadas (ver «Migración»).

## Riesgos
- Carga sintética: rutas y asignación pueden multiplicar el coste por paso → presupuesto en «Rendimiento», SP-6 y repetir M1; el paso de 60 s es el que deja más margen.
- Una sola máquina de gama alta (24 hilos) → repetir en el equipo de referencia (decisión 12); con 4–8 hilos el cierre de 10⁶ plantas puede acercarse a 50 ms: pierde tiempo real, no pasos.
- Bloqueo mutuo entre la simulación (espera el resumen k − R) y el principal (espera a la simulación para guardar o cerrar) → el principal nunca espera bloqueado a la simulación sin seguir atendiendo la cola del agua.
- Viaje encadenado (D10, P13 (b)): la pérdida del 0 % en tramos más cortos que un paso no está medida; sin él serían +160 % a 30 m → escenario de SimCli con logística real (criterio 11) antes de calibrar F3 de logística. Riesgo añadido: replanificar tras un rechazo a mitad de viaje y el coste de los comandos extra por colono y paso (ADR-0003).
- Un proceso que escribe estado ajeno desde una partición → interfaces estrechas por dueño (ADR-0003) y el test de 1 frente a N hilos.
- Estado olvidado en `WriteState` → test de continuidad con ADR-0012 y revisión de código.
- El agua de la gemela puede no ser idéntica entre equipos → el hash por sistema lo aísla; criterio de validación 9.
- Interpolación con tramos de 15 s (adaptativo): si la publicación no lleva el recorrido, el colono corta esquinas → requisito para ADR-0010 y ADR-0014.

## Rendimiento
- **Hilo principal (C8):** de los 16,7 ms a 60 fps, el agua usa hasta 10 ms en tormenta y 4 ms en régimen normal (ADR-0001 D14; tiempo de GPU contado como del hilo principal, sin medir aquí). La simulación deja de competir: su coste en el principal es planificar, drenar colas e intercambiar publicaciones, objetivo ≤ 0,5 ms por fotograma. El resto (≥ 6 ms en tormenta) es del render y la interfaz (SP-8).
- **Hilo de simulación:** a 50x, 8,3 ms reales por paso. Presupuestos propuestos, con 1.000 colonos en el equipo de referencia (decisión del usuario, 2026-12-01 — P9): paso normal p99 ≤ 4 ms sin contar el agua; cierre del día ≤ 50 ms con 10⁵ plantas. Un cierre de 50 ms a 50x retrasa 6 pasos una vez cada 12 s (0,4 % de tiempo real).
- **Medido (suelo de coste):** paso 22–38 µs; cierre 54 ms en un hilo con 10⁵ plantas; 21,8 ms con 24 hilos y 10⁶.
- **Memoria:** dos publicaciones de entidades (colonos, montones); las rejillas no se duplican por paso.
- **Hash:** exportar 10⁶ plantas costó 61–63 ms en el spike; dos veces por día en SimCli. En el juego, solo a petición.
- **Guardado:** sin efecto directo; reutiliza el escritor.

## Determinismo y mods
- El resultado depende de la semilla, los datos, los mods y el registro de órdenes; no de la velocidad, las pausas, los fps, el número de hilos ni el ejecutor.
- El paso y el día de la clave de azar (ADR-0005) son el contador k y el día de la fecha de inicio del paso; en los pasos diarios, el día que se cierra.
- Los mods de código son suscriptores de la fase 4, ordenados por identificador de mod: leen y emiten comandos. Un mod no declara procesos de las fases 2 y 3 en el MVP (lo abriría ADR-0021).
- El estado de un mod entra en el hash por el mismo contrato (gancho en ModApi, ADR-0021).

## Migración
No hay código que migrar. Documentos que cambian, todos por la sesión principal (aprobados: `/propagate-design-change`):
- `partida/tiempo`: regla 11 y pregunta 0 (d) (excepción de tramos largos; `paso_real_max_s` solo a ≥ 1x), Estados (pausa y cambio de velocidad en tramos largos; «ejecutar» = autorizar), Pendiente de arquitectura.
- `interfaz/camara-y-controles`, regla 21 «Límite técnico»: el modo adaptativo ya no exige `paso_mundo_s` ≤ 4 s.
- Crédito de tiempo (D10): ya propagado a `partida/tiempo` (regla 12, CA-62) y `logistica/transporte` (CA-70) el 2026-11-30; falta `colonos/transporte` (el crédito es estado del colono). Confirmada P13 (b): CA-62, CA-70 y CA-52 necesitan matizar «tramos encadenados» (traspasos con instante dentro del paso siguiente), y `colonos/transporte` recoger el viaje encadenado y el crédito.
- `agua-nucleo.md` §5 y §8: subfases 2a–2c y la simulación hasta R pasos por delante.
- `determinismo.md` §1, §2, §6 y §7 y `vision-general.md` (decisiones 2 y 3, C5 y C8): cerrados por este ADR.

## Criterios de validación
1. **Doble ejecución:** `SimCli --seed <n> --days <d>` dos veces, en procesos distintos, da los mismos hashes a mitad y a final de cada día.
2. **1 frente a N hilos:** la misma ejecución con 1 hilo de trabajo y con N da los mismos hashes.
3. **Ejecutor en línea frente a hilo propio:** mismos hashes.
4. **Velocidad y pausas:** con el planificador y un reloj inyectado, el mismo registro de órdenes a 0,1x, 1x (con franjas), 50x, con pausas y con el modo adaptativo da los mismos hashes (CA-20 y CA-21 de tiempo).
5. **Orden:** la lista dorada del MVP y el test de ciclo (más identificador inexistente y ancla duplicada).
6. **Diferido:** un test con un solver falso comprueba que el paso diario diferido corre en p + R con la lámina de p.
7. **Fotograma:** en el juego, a 50x con 1.000 colonos, ningún fotograma supera 16,7 ms por causa de la simulación, tampoco en el cierre del día; coste de la simulación en el principal ≤ 0,5 ms.
8. **Velocidad sostenida:** a 50x la velocidad real no baja del umbral de la regla 11 con la colonia objetivo en el equipo de referencia (cuando exista, decisión 12).
9. **Entre equipos:** el hash de cada sistema coincide en dos CPU distintas con `CpuWaterSolver`; si el del agua no coincide, se documenta el alcance.
10. **Latencia:** a 0,1x y en el modo adaptativo, la pausa se ve en el fotograma de la acción (test del planificador).
11. **Viajes cortos:** CA-62 de tiempo y CA-70 de logística (tramo con crédito: +0 % de tiempo de movimiento); además, escenario de acarreo **encadenado** a 10, 20, 50 y 100 m con logística real, que informa del tiempo perdido frente al ideal (objetivo 0 %, P13 (b)) y comprueba CA-52 de logística.
12. **Soak:** /soak-test con semilla fija sin deriva del coste por paso ni cambio de hash.

## Revisión previa a la escritura
Sin agentes (sesión sin subagentes por ahorro de tokens); las revisiones las hace esta sesión.
- **C# y separación Simulation/Game:** hilo, colas y búferes con .NET puro; Godot solo en el anfitrión. Sin bloqueos. Riesgo anotado: convivencia del hilo propio con el ciclo de vida de Godot mono.
- **Coherencia con la arquitectura:** cubre la fila 1 de `vision-general.md` (TR-tiempo-005 y TR-zonas-007 con recomendada) y añade TR-ltrans-003 en su parte de bucle. No contradice ADR-0001: usa su contrato no bloqueante y su retardo R. Resultado propio: CONCERNS menores (P2 matiza un texto de `agua-nucleo`; D9 y D10 cambian especificaciones aprobadas). La revisión independiente es de `/architecture-review` en otra sesión.
- **Aviso de sincronía:** sin el viaje encadenado, «+0 %» de CA-62 (tramos encadenados) y la previsión de CA-52 no se cumplirían con tramos más cortos que un paso; P13 (b) lo resuelve, pendiente de medir.
- **Sincronía con las especificaciones:** se usan sus nombres (`paso_mundo_s`, `paso_real_max_s`, `pasos_por_s_max`, `n_adaptativo`, fases 1 a 6, `CellDeltas`). Diferencias que piden propagación: las de «Migración». La velocidad de andar es 1,5 m/s en cámara F8 y 1,3 m/s en el spike: no afecta a la decisión.

## Preguntas abiertas
Todas las recomendadas P1 a P12 y la opción (b) de P13 quedaron confirmadas por el usuario el 2026-12-01. P8 y P11 siguen abiertas como criterios de validación que no bloquean.
- **P1.** [Decisión del usuario, 2026-12-01] «Se reparte» = paralelizar dentro del paso que cierra el día, sin trocearlo en varios pasos.
- **P2.** [Decisión del usuario, 2026-12-01] La simulación puede ir hasta R pasos por delante del agua.
- **P3.** [Decisión del usuario, 2026-12-01] En tramos largos, cambiar de velocidad reescala la fracción restante; la excepción cubre las velocidades < 1x y el modo adaptativo.
- **P4.** [Decisión del usuario, 2026-12-01] Crédito de tiempo: tope de un paso, se pierde si el colono no se mueve en k + 1, se conserva si el comando se rechaza.
- **P5.** [Decisión del usuario, 2026-12-01] Tope de pasos pendientes T = máx(1, ⌈2 × pasos_por_s / 60⌉).
- **P6.** [Decisión del usuario, 2026-12-01] `pasos_por_s_max` = 2.400.
- **P7.** [Decisión del usuario, 2026-12-01] `paso_mundo_s` en `data/`, guardado con la partida y no parcheable por mods.
- **P8.** [PREGUNTA, abierta como criterio de validación; no bloquea] Integración de las tasas de varios días naturales: exacta donde se pueda y subpasos fijos por día natural donde no; la recomendada se confirmó el 2026-12-01 y el número de subpasos se cierra con R-04/SP-7.
- **P9.** [Decisión del usuario, 2026-12-01] Presupuestos del hilo de simulación (paso p99 ≤ 4 ms, cierre ≤ 50 ms) y equipo de referencia (decisión 12).
- **P10.** [Decisión del usuario, 2026-12-01] Zonas (aforo y reparto de genéricos) antes de «trabajo asigna» en la fase 2 (TR-zonas-007).
- **P11.** [PREGUNTA, abierta como criterio de validación; no bloquea] ¿La gemela del agua da el mismo hash entre equipos? Se mide en el equipo de referencia (criterio 9).
- **P12.** [Decisión del usuario, 2026-12-01] El hash en el juego solo a petición; en SimCli y soak, siempre.
- **P13.** [Decisión del usuario, 2026-12-01] Tramos encadenados más cortos que un paso: opción (b), viaje encadenado con instantes en los comandos (D10 y ADR-0003 D4). Se valida con logística real (CA-52) y SimCli (criterio 11).

## Recomendación
Aprobar. Las decisiones están confirmadas; solo P8 y P11 siguen abiertas como criterios de validación sin bloqueo, y el viaje encadenado queda pendiente de medir.

## Decisión del usuario
**Decidido (2026-11-30, a partir de SP-2/SP-3):**
1. Paso de 60 s de mundo, con excepción de la latencia en las velocidades lentas (0,1x y 0,25x) y la pausa visible al instante congelando la interpolación (D1, D9).
2. Simulación en hilo propio con publicación doble y el agua de GPU por cola al hilo principal (C5); el cierre del día se paraleliza con particiones fijas y suma en orden fijo, porque no cabe en un fotograma (D6, D7).
3. Viajes cortos (C2) con crédito de tiempo: comandos de k aplicados en la fase 1 de k + 1 y el colono conserva el tiempo de movimiento sobrante (D10).
4. Entidades en tablas propias (ADR-0006): el bucle no depende del orden de recorrido de ninguna librería; exportación y hash en orden de id (D11).
5. Antes: C1, C3 y C7 con las recomendadas (subfases del agua, paso diario diferido, trabajo → necesidades → colonos/transporte).

**Decidido (2026-12-01):**
6. P1 a P12 confirmadas con las recomendadas aplicadas; P8 y P11 quedan como criterios de validación que no bloquean (P8 con SP-7/R-04; P11 en el equipo de referencia).
7. P13: opción (b), **viaje encadenado**. En el paso k el colono emite los traspasos siguientes de su viaje con su instante dentro del paso k + 1 (offset en ms desde el inicio del paso); la fase 1 los aplica en orden de instante; pérdida 0 % en tramos encadenados. Validación: logística real (CA-52) y SimCli; lo no medido queda como riesgo.

**Aprobación: pendiente de la principal** (`/architecture-decision aprobar ADR-0002`, después o a la vez que ADR-0003).

## Notas posteriores
- **2026-12-01 (decisión del usuario, admin; sin cambiar ninguna decisión ni texto anterior).** Donde este ADR menciona R = 3 (despacho del agua por cola, 0 esperas de S-4), R pasa a 8. Es un parámetro técnico en `data/`, no de diseño, y no cambia el método. Motivo: con el render en el dispositivo principal, R = 3 pierde un 25 % del tiempo real a 50x; R = 8, un 0,07 %. Fuente: `docs/30-investigacion/spike-humedad-acuifero-b.md` (SP-7b).
- **2026-12-02 (revisión de arquitectura, texto residual; admin; sin cambiar ninguna decisión ni texto anterior).** Estado real: este ADR está **aprobado desde el 2026-12-01**, con las decisiones del usuario del 2026-11-30 (puntos 1 a 5) y del 2026-12-01 (puntos 6 y 7). La línea «Aprobación: pendiente de la principal» de «Decisión del usuario» y la `fecha: 2026-11-30` de la cabecera son anteriores a la aprobación; la fecha de aprobación es 2026-12-01.
- **2026-12-02 (revisión de arquitectura, conflicto 2; decisión del usuario, admin).** Redacción única del alcance del hash, que precisa «igual entre equipos para todo salvo el agua» (D11): (1) con `CpuWaterSolver`, el objetivo es el **mismo hash en todos los equipos** para toda la partida, pendiente de P11; (2) con el solver de GPU, el mismo hash solo **en la misma máquina y con el mismo solver durante toda la partida**; (3) SimCli y los tests usan el solver de CPU. El hash por sistema solo aísla a los sistemas que no leen el agua: suelo, vegetación o caminos la leen, y con la GPU su hash no se espera igual entre equipos. Cargar un guardado es exacto en cualquier equipo (ADR-0012).
- **2026-12-02 (revisión de arquitectura, conflicto 3; decisión del usuario, admin).** Presupuesto del cierre del día: **50 ms de simulación** (fases 3 y 5; es el de P9) **más 10 ms de publicación** (fase 7; ADR-0010), **separados**: 60 ms en total, y cada parte se mide contra su propio tope.
- **2026-12-02 (revisión de arquitectura, texto residual; admin).** Donde «Rendimiento», Memoria, dice «dos publicaciones de entidades»: la cuenta vigente es la de ADR-0010 D2 (conjunto de 8 búferes con fusión), que concreta la «publicación doble» de D7 sin cambiar el contrato.
- **2026-12-03 (admin, propagación de ADR-0022, aprobado el 2026-12-03; sin cambiar ninguna decisión ni texto anterior).** La lista dorada de procesos incluye tres procesos de avisos: `avisos.inundaciones` (diferido, fase 3, después del paso diario de hidrología), `avisos.reinicio_estacion` (diferido, fase 3, después de `avisos.inundaciones`, en el diferido del día que cerró la estación) y `avisos.resolver` (fase 6). La marca «aviso crítico nuevo» del resultado del paso (D8) la pone `avisos.resolver`.
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** Subfase 2a (ADR-0020 D7, aprobado el 2026-12-03): `CellDeltas` desaparece. `agua.entradas` cierra **tres listas**, en orden canónico y en enteros: `Withdrawals` y `Transfers` (por celda —la de toma en los traslados—, ordinal del sistema e identificador de quien pide) y `Deposits` (sumados por celda), además de la lluvia del paso y las ediciones de la fase 1. Donde este ADR nombra `CellDeltas` se leen estas listas. Lo servido por entrada vuelve con el resumen del paso, R pasos después.
- **2026-12-05 (admin, decisión del usuario; bucle-y-hash 026; sin cambiar el texto anterior).** Cadencias admitidas por fase: fases 1, 2, 4 y 6, solo `EveryStep`; fase 3, `DayClose` o `DeferredDayClose`; fase 5, `EveryStep` (reloj) o `DayClose` (clima). No se admiten aristas entre un proceso `DayClose` y uno `DeferredDayClose`, en ninguna dirección: corren en pasos distintos y la arista no garantiza un orden. En consecuencia, un proceso que vaya después de uno diferido es diferido, y un sistema con trabajo en el cierre y en el diferido declara dos procesos.
- **2026-12-06 (admin, decisión del usuario: ADR-0026 aprobado; sin cambiar el texto anterior).** Nombres en inglés, según la tabla de ADR-0026. D1: `paso_mundo_s` → `world_step_s`, `pasos_por_s_max` → `max_steps_per_s` y `data/partida/tiempo` → `data/game/time`. D3 y D4: los IDs de proceso pasan a inglés (`agua.paso` → `water.step`, `trabajo.asignar` → `work.assign`, `avisos.resolver` → `alerts.resolve`, etc.; lista completa en la tabla «Procesos» de ADR-0026) y las anclas `primero`/`último` a `first`/`last`. El orden de la lista dorada **cambia** donde decide el desempate ordinal del identificador (D4); se revisa en el diff de M-6. Hasta que se cierren las historias de migración M-1 a M-6 (`registro-de-contenido` 032 a 037, en curso), el código sigue con los nombres antiguos. Todo el texto anterior de este ADR conserva los nombres en español.
- **2026-12-07 (admin, decisiones del usuario R1, R3 y R9 tras SP-6b; sin cambiar ninguna decisión ni texto anterior).** Cifras en el portátil, que es el equipo de referencia **provisional** (R3; P9 sigue sin equipo definitivo).
  - **Reparto provisional** de los 4 ms de p99 del paso normal (P9): rutas **3** + índices **0,5** + resto **0,5**. Vale **solo con las salidas de R1** (salida desfasada en turno y ocio y paseo sobre un campo local de la casa), que están sin medir; sin ellas el p99 de rutas fue 35–55 ms. El reparto definitivo está pendiente.
  - **Pasos de frontera** (R9, propuestas provisionales; no cuentan en ese p99): cambio diario ≤ 25 ms; cambio de turno y frontera de franja, índices ≤ 5 ms más el lote de rutas con su tope; crecida general ≤ 200 ms a 4 km, como mucho una por lectura de la lámina.
  - **Riesgo:** el cierre del día con barro midió hasta 65 ms (2–4 ms de aristas más 14–65 ms de barro), por encima de los 50 ms de simulación. Se mide en la historia de `roads.daily`; repartir el barro o subir el tope lo decide el usuario (ADR-0014, pregunta 25).
- **2026-12-07 (admin; filas propuestas por ADR-0014 D3, en borrador: entran en la lista dorada cuando se apruebe; sin cambiar el texto anterior).** Dos procesos nuevos de la lista dorada de D4, los dos en la fase 2:

  | Proceso | Dueño | Después de | Antes de |
  |---|---|---|---|
  | `roads.route_grid` | caminos | `water.publish`, `roads.underwater` | `logistics.posts`, `worksites.posts`, `work.assign`, `needs.step`, `settler_transport.step` |
  | `settler_transport.invalidate` | colonos/transporte | `roads.route_grid` | `logistics.posts`, `worksites.posts`, `work.assign`, `needs.step`, `settler_transport.step` |
- **2026-12-07 (admin; sin cambiar el texto anterior).** ADR-0014 está **aprobado** (2026-12-07): las dos filas de la nota anterior entran en la lista dorada de D4.
- **2026-12-07 (admin; ADR-0015 D2, aprobado el 2026-12-07; sin cambiar el texto anterior).** Otros dos procesos nuevos de la lista dorada de D4, los dos en la fase 2, que refrescan los índices por clave que lee otro sistema:

  | Proceso | Dueño | Después de | Antes de |
  |---|---|---|---|
  | `storage.indexes` | almacenamiento | `water.publish`, `buildings.publish` | `logistics.posts`, `worksites.posts`, `work.assign`, `needs.step`, `logistics.trips` |
  | `resources.indexes` | recursos | `water.publish`, `buildings.publish` | `logistics.posts`, `worksites.posts`, `work.assign`, `needs.step`, `logistics.trips` |

  Entre ellos no hay arista: los ordena el desempate ordinal del identificador (D4). ADR-0028 no añade procesos (D6).
- **2026-12-07 (admin; `revision-arquitectura-2026-12-07.md`, M1, M4 y H9, y decisión del usuario R20; no cambia ninguna decisión ni texto anterior).**
  - **Lista dorada:** con las cuatro filas de las notas anteriores, la revisión cuenta **36 procesos** (antes 32).
  - **Espera a un campo (ADR-0014 D8 y D11):** si un campo no ha terminado en su paso fijo, la simulación espera; es tiempo real perdido, no pasos, y no cuenta en el p99. Los campos se construyen en **hilos de fondo que trabajan entre pasos**, sobre una copia inmutable: un patrón de hilos que D6 no describía. Su número es configuración del anfitrión (D6; nota de ADR-0014).
  - **Cierre del día con barro:** el peor caso es **69 ms** (2–4 + 14–65), no 65.
  - **CPU mínima provisional (R20; P9):** 6 núcleos / 12 hilos de hace unos 4 años (nivel Ryzen 5 3600 / i5-10400). Sin medir nada en ella.
  - **Sin cerrar en la suma del paso (H9):** las copias de ventana en un paso normal (23–28 ms tras un camino) no tienen tope; los mods tienen en la práctica ≈ 0,1 ms del «resto y mods» (el resto midió 0,4 en SP-2, y ADR-0021 admite hasta ≈ 3,5 ms por llamada en el peor caso); `routes_max_per_step` no tiene valor; y con la salida desfasada de R1 los **pasos de frontera están por redefinir** (el turno es una ventana de pasos). `[PREGUNTA: parte de los mods dentro de los 4 ms y qué pasos de la ventana son de frontera]` Disparador común: la medida del criterio 4 de ADR-0014.
- **2026-12-07 (admin; decisión del usuario R23, `production/informes/decisiones-2026-12-07.md`; no cambia ninguna decisión ni texto anterior).** Cierra la `[PREGUNTA]` de la nota anterior. El reparto provisional de P9 sigue en **4 ms** (rutas 3 + índices 0,5 + resto 0,5).
  - **Mods: 0,1 ms, dentro del 0,5 de «resto».** El peor caso de una llamada que admite ADR-0021 (≈ 3,5 ms) queda muy por encima: sin medir con mods reales.
  - **Pasos de frontera con la salida desfasada de R1:** la **ventana entera de desfase (15 pasos**, `shift_stagger_steps` y `leisure_stagger_steps`) es de frontera, con **tope de 5 ms de índices**. Esos pasos no cuentan en el p99 normal; el lote de rutas sigue con su tope, como en R9. Los 15 pasos son el valor de partida de los dos parámetros, sin medir.
  - Cruzada en ADR-0014 y ADR-0015.
- **2026-12-07 (admin; SP-6c y decisiones del usuario R25 a R27; no cambia ninguna decisión ni texto anterior).** El reparto provisional de P9 (rutas 3 + índices 0,5 + resto 0,5) **queda reabierto** hasta el spike SP-6d (R26): SP-6c (`docs/30-investigacion/spike-rutas-c.md`, negativo) mostró que el campo local de la casa no quita el pico del ocio, y R25 lo sustituye por la elección cercana a donde está el colono, sin medir todavía. El **criterio 4 de ADR-0014 sigue sin cumplir**. El tope de 25 ms del cambio diario (R9) se mantiene, con búferes reutilizados y la copia repartida en varios pasos (R27). P9 sigue sin equipo definitivo. Detalle en la nota de la misma fecha de ADR-0014.
- **2026-12-07 (admin; SP-6d y decisiones del usuario R31, R33 y R34; no cambia ninguna decisión ni texto anterior).** **P9 sigue reabierto** en su parte de rutas. SP-6d (`docs/30-investigacion/spike-rutas-d.md`, parcial) resuelve el pico del ocio y confirma la parte de índices (≤ 0,5 ms), pero no los 3 ms de rutas (p99 37–40 ms en pasos normales). Esos pasos pasan a ser de frontera, con **tope propio provisional por tipo** en `data/` (`route_boundary_step_budget_ms`): comedor de las 13:00 con crecida 200 ms, tráfico de la crecida 60, camino terminado 80 y porteadores 20; R9 mantiene 25 y 200 como topes generales. El **criterio 4 de ADR-0014** queda como «tope propio provisional», no cumplido en sentido estricto. `leisure_stagger_steps` se retira (R33): la ventana de desfase de frontera es solo la del turno. Reparto, topes y equipo definitivos, cuando haya hardware objetivo. Detalle en la nota de la misma fecha de ADR-0014.
- **2026-12-07 (admin; corrección de recuento aprobada por el usuario; no cambia ninguna decisión).** La nota de la lista dorada decía «35 procesos (antes 31)»; son **36 (antes 32)**, los que tiene `ProcessScheduleTests`. Se corrige la cifra en esa nota.
- **2026-12-12 (admin; ADR-0029 D9, montaje 005 y 016; sin cambiar el texto anterior).**
  - **D7, operación «entre pasos»:** el ejecutor gana `RunBetweenSteps`. En línea, la acción corre en el acto; con hilo, se encola y el hilo de la simulación la atiende antes del paso siguiente, también en pausa. Guardar, publicar entre pasos y `StandAt` pasan por ahí cuando los pide otro hilo. `AtBoundary` queda solo para el hilo de la simulación (D11 del usuario, 2026-12-12). Implementada en montaje 005.
  - **D4, proceso nuevo `resources.audit`** (auditoría de conservación, montaje 016): fase 1, cada paso, dueño recursos. Va tras los comandos y antes de `terrain.changes`, que es el `last` de la fase. Lo registra la raíz (montaje 010a) y entra entonces en la lista dorada.
