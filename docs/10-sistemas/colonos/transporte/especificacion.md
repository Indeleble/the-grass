---
titulo: Transporte de colonos
sistema: colonos/transporte
estado: aprobado
fecha: 2026-11-29
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/logistica/transporte/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - docs/10-sistemas/colonos/trabajo/especificacion.md
  - docs/10-sistemas/colonos/ocio/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
---

# Transporte de colonos

> **Cambio admin 2026-12-17** (aprobado por el usuario). El atributo Velocidad ya no existe: donde este documento dice **Velocidad efectiva** se lee el valor efectivo de **Cuerpo** (`colonos/atributos-y-habilidades`, regla 1), con el mismo rango y la misma F1. Ya no cambia con la práctica, solo con la edad.

## Resumen

El movimiento de los colonos por el mapa. Recibe de necesidades, trabajo, ocio y transporte logístico la intención de ir a un sitio, y mueve al colono por la ruta más rápida (o casi: regla 3) a la velocidad que le dan su Velocidad efectiva, lo que lleva a cuestas y el suelo que pisa. Es el único dueño de la posición de un colono. No sabe de recursos ni de por qué se va: solo cuánto se tarda, y cuándo se ha llegado.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `logistica/caminos (aprobada), colonos/atributos-y-habilidades (aprobada), partida/tiempo (aprobada), logistica/transporte (aprobada, fracción de carga)` · Lo usan: `colonos/necesidades, colonos/trabajo, colonos/ocio, logistica/transporte, produccion/recoleccion, produccion/mineria, agua/riego, partida/inicio-y-fin, colonos/ciclo-de-vida, logistica/caminos` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §4 Logística: transportistas y caminos; los colonos «van y vienen» y los senderos nacen de su paso.
- §3 Día a día: el jugador no mueve a nadie; actúa con condiciones (caminos, zonas, jornada).
- Decisión del usuario, 2026-11-26 (`colonos/atributos-y-habilidades`, [PREGUNTA 5] y requisito 7): el desplazamiento tiene su propio subsistema, que lee la Velocidad efectiva para el tiempo de viaje y el andar visible.
- Mapa de sistemas: `logistica/caminos` es dueño del efecto del terreno y de los caminos; el algoritmo de rutas va a arquitectura.

## Visión general

**Frontera con `logistica/transporte`** (fijada el 2026-11-29 al redactar las dos especificaciones; la regla 1 de `logistica/transporte` la completa con almacenamiento):

| Es de `colonos/transporte` (el cuerpo que se mueve) | Es de `logistica/transporte` (la mercancía que hay que mover) |
|---|---|
| Mover a cualquier colono, sea cual sea su motivo: intenciones de ir, posición, llegada | Qué hay que mover, de dónde a dónde y en qué orden: las demandas de transporte |
| Velocidad real: Velocidad efectiva, terreno y caminos, y el efecto de ir cargado | Quién carga cada cosa, cuánto lleva por viaje (capacidad de carga) y el ciclo cargar, ir, descargar |
| Tiempo y coste de camino; destino inalcanzable; travesías para el desgaste de los caminos | Puestos de acarreo; elección de porteador y de destino entre iguales; la carga que no se puede dejar |
| Andar visible del colono | Carga visible y modos de transporte (a pie en el MVP) |

`logistica/transporte` emite intenciones de ir con el motivo `acarreo` y le dice a este subsistema qué fracción de su capacidad lleva el porteador; este subsistema no sabe de recursos.

**Cómo se mueve un colono.** Cada colono tiene como mucho una **intención vigente**: un destino (o una secuencia de destinos) y un motivo. Su ruta es el camino de menor tiempo (o casi: regla 3) entre su posición y el destino, con el coste de cada paso que da `logistica/caminos` (F1: superficie, pendiente, agua y vegetación). La velocidad real en cada paso es la del colono (su Velocidad efectiva, su carga) multiplicada por el factor de ese paso. Como lo que depende del colono multiplica por igual todos los pasos, **la ruta más rápida es la misma para cualquier colono**: no depende de quién camina (propiedad que usa la arquitectura de rutas).

**Qué se ve.** Los colonos caminan por el mapa a su velocidad real: el joven fuerte y veloz adelanta al anciano; el cargado va más lento; por un camino se va más deprisa que campo a través, y por el barro, más despacio. No se dibuja la ruta que va a seguir (pilar 2; criterio del usuario: sin predicciones ni marcas fuera de la herramienta).

## Fantasía del jugador

El jugador mira el valle y ve la vida de la colonia en los pies de la gente: la fila que baja al río a las seis, el anciano que llega el último, la cuesta que frena a todos, el sendero que aparece donde pasan. No manda a nadie a ninguna parte: si un trabajo queda lejos, lo ve en lo que tardan en llegar, y entonces traza un camino, mueve una zona o acerca un almacén.

Momento de referencia: tras la tormenta el camino de la ladera está embarrado; los colonos, con la mitad de velocidad, prefieren el atajo por la grava, y el jugador entiende por qué el sendero nuevo ha nacido ahí.

## Diseño detallado

### Reglas

1. **Dueño.** Este subsistema es dueño de: la **posición** de cada colono, la intención vigente, la ruta, la velocidad real, el tiempo de viaje, la llegada y el andar visible. **No** es dueño de qué intenciones se emiten (necesidades, trabajo, ocio, transporte logístico), de dónde está el destino (cada sistema declara su sitio), del coste de cada paso (`logistica/caminos`, F1), de la Velocidad efectiva (`colonos/atributos-y-habilidades`) ni de lo que el colono lleva (`logistica/transporte`).
   - Un colono vivo tiene una posición: una celda del mapa y una fracción de avance hacia la siguiente. Dentro de un edificio (vivienda, caseta, comedor) la posición es la del edificio: **entrar y salir no cuesta tiempo** y no se camina dentro de un edificio.
   - Quien coloca a un colono sin que camine lo hace con un **comando de colocación** a este subsistema: el rescate de `logistica/caminos` (regla 8), los fundadores y el campamento de `partida/inicio-y-fin`, y los nacimientos de `colonos/ciclo-de-vida`. Un fallecido no se mueve. **Este subsistema no crea ni retira colonos**: su existencia es de `colonos/ciclo-de-vida` (que emite el comando de colocación al nacer y marca Fallecido al morir; el cuerpo queda quieto como Fallecido hasta que ciclo de vida decida retirarlo) y los fundadores los coloca `partida/inicio-y-fin` con el mismo comando (C-A5, 2026-11-30). La colocación no gasta tiempo, conserva la intención vigente y replanifica desde el sitio nuevo (revisión 2026-11-30, lo que ya suponía CA-30).
2. **Intención de ir.** Un sistema emite a este subsistema un comando «ir a» con: el colono, un **destino** o una **secuencia de destinos** (las visitas encadenadas de `colonos/necesidades`, regla 28), un **motivo** y un factor de velocidad de la intención (1 por defecto; el paseo, el `factor_velocidad_paseo` de `colonos/ocio`, regla 13).
   - Motivos del MVP, de mayor a menor prioridad: `necesidad` (necesidades), `trabajo` (trabajo: ir al puesto, regla 20), `acarreo` (transporte logístico: ir al origen o al destino de un viaje; se trata como `trabajo` a efectos de prioridad) y `ocio` (paseo). La prioridad es la del contrato de `colonos/ocio`: necesidades > trabajo > ocio.
   - **`trabajo` y `acarreo` no compiten por el mismo colono** (C-B4, decisión del usuario, 2026-11-30): `colonos/trabajo` no emite «ir al puesto» para los puestos de acarreo; de ir al origen o al destino de un viaje se ocupa solo `logistica/transporte`. El empate por igual prioridad queda como defensa y se resuelve por identificador de emisor (regla siguiente).
   - Un colono tiene **una sola intención vigente**: la de mayor prioridad entre las recibidas. Una intención de mayor prioridad sustituye a la vigente (que no se recuerda: quien la emitió vuelve a emitirla cuando le toca); una de menor prioridad que llega mientras hay otra se **descarta** sin efecto. Entre dos del mismo motivo, la nueva sustituye a la anterior. Si en el mismo paso llegan varias, se aplican por prioridad y, en empate, por identificador de quien las emite.
   - Cuando la intención vigente cambia de destino, el colono **replanifica desde donde está** (nunca vuelve atrás por lo ya andado).
   - Un colono que ya está en el sitio del destino llega en el acto, sin consumir tiempo.
3. **Ruta.** La ruta de un colono es un camino **casi óptimo** en tiempo de viaje (F2) entre su posición y el destino por pasos entre sitios vecinos: tarda **como mucho un 25 % más** que el de menor tiempo (R2, decidido por el usuario, 2026-12-07; ADR-0014 D6; antes «el camino de menor tiempo»). La cota es una tolerancia de diseño que se comprueba en las pruebas, no un valor que el jugador o `data/` ajusten. `[PREGUNTA: aplicada la recomendada]` (ver «Preguntas abiertas», 10). Se puede ir **campo a través**: el coste lo decide el sustrato y lo demás de `logistica/caminos` (F1), de modo que los colonos siguen un camino cuando es más rápido que el atajo, sin una regla propia (así lo prevé `colonos/ocio`, regla 13). El algoritmo, la vecindad, la caché de rutas y el límite de alcance son de arquitectura (→ ADR de rutas).
   - La transitabilidad por paso (pendiente máxima, muros, acopios, agua profunda, pasarelas cortadas) es de `logistica/caminos`, regla 8; este subsistema no añade ninguna. Un sendero no exime de la pendiente.
   - **Replanificación.** La ruta se recalcula desde la posición actual cuando cambia el destino o cuando un paso de la ruta deja de ser transitable (lo publica caminos). No se recalcula por cambios de velocidad o de barro que solo la alargan: ir por donde se decidió es lo que haría quien ya está andando; se recalcula al empezar un viaje nuevo (cada tramo de una secuencia de destinos cuenta como viaje nuevo) y cuando caminos publica un cambio de transitabilidad. (Decisión del usuario, 2026-11-30: pregunta 6.)
4. **Velocidad.** La velocidad de un colono en un paso es (F1) la velocidad base por su factor de Velocidad efectiva, por el freno de la carga que lleva, por el factor de la intención y por el factor del paso de `logistica/caminos` (`v / v_base`).
   - **Velocidad efectiva** es el valor efectivo del atributo Velocidad (1–100, con el declive por edad ya aplicado) que da `colonos/atributos-y-habilidades` al leer. Se lee en cada paso de la simulación: un colono que cumple años o que gana práctica anda con la velocidad del momento. Se mapea con una función lineal y acotada (`f_vel`, F1).
   - **Carga.** Un colono con carga anda más despacio en proporción a la fracción de su capacidad que lleva (F1). La fracción la declara `logistica/transporte` (es 0 para quien no lleva nada); este subsistema solo aplica el freno. Quien carga algo fuera del acarreo (el cántaro de `agua/riego`) no declara fracción: pasa el freno como `f_intencion` solo mientras va cargado (C-B2, decisión del usuario, 2026-11-30); no existe `colonos/movimiento`.
   - **El apuro no acelera.** Un motivo urgente no hace correr al colono: la urgencia cambia qué hace primero, no cuánto anda por segundo (física antes que regla). (Decisión del usuario, 2026-11-30: pregunta 5.)
   - **Sin congestión en el MVP.** Los colonos no se estorban ni se frenan entre sí: la densidad no cambia la velocidad. (Decisión del usuario, 2026-11-30: pregunta 2.)
5. **Tiempo de viaje y avance por paso.** El tiempo de viaje es la suma, por pasos de la ruta, de su longitud entre la velocidad en él (F2). En cada paso de la simulación el colono dispone de `paso_mundo_s` segundos de mundo y avanza por la ruta gastando el tiempo de cada paso (F3); el tiempo sobrante de un paso a medias se **conserva** para el siguiente paso de la simulación (no se redondea al paso). Así el resultado no depende de la longitud del paso de la simulación salvo en el instante de la llegada (que se publica en el paso en que ocurre).
   - Andar es del **reloj del día**: tiempo de mundo, sin escalar con el calendario (`partida/tiempo`, regla 4).
   - Caminar no es trabajar: el camino al puesto no cuenta como horas de trabajo (`colonos/trabajo`, regla 15), salvo el acarreo, cuyo viaje sí es su trabajo (`logistica/transporte`, regla 12).
6. **Llegada.** Un colono **llega** cuando su posición es el sitio de su destino (la misma celda; para un edificio, su punto de entrada que declara quien lo emite). Este subsistema publica la llegada (colono, destino, paso) para que el emisor reaccione en el paso siguiente (comandos de la fase 1; `partida/tiempo`, regla 12). Con una secuencia de destinos, publica cada llegada y sigue con el siguiente sin pausa; la secuencia termina con la última.
   - Tras llegar, el colono se queda donde está hasta que reciba otra intención. Qué hace allí (esperar, trabajar, comer) es de quien lo emitió.
7. **Destino inalcanzable.** Si no hay ruta (coste infinito) hasta el destino, el colono **no se mueve** y se publica `destino_inalcanzable` (colono, destino, emisor) a quien emitió la intención y a `interfaz/avisos` a través de `logistica/caminos` (islas y destinos inalcanzables, su regla 8: el aviso es de caminos; este subsistema da el hecho). El colono reintenta cuando caminos publica un cambio de transitabilidad y en el reintento diario de caminos (fase 3, después de hidrología). Si durante el viaje la ruta se corta, el colono se detiene donde está y se aplica lo mismo; nunca se teletransporta (el rescate de caminos es un comando de colocación, regla 1).
   - Cómo el emisor reacciona a un destino inalcanzable es suyo: el ocio pasa a la vuelta (`colonos/ocio`, regla 14), necesidades elige otra fuente (regla 12), el transporte logístico lo trata como destino no disponible (`logistica/transporte`, regla 9).
8. **Coste de camino.** Este subsistema ofrece, a quien lo pida, el **coste de camino** (F4) entre dos sitios: el tiempo de viaje a velocidad de referencia (un colono medio, sin carga). Es lo que usan necesidades para elegir la fuente más cercana (su regla 12) y `logistica/transporte` para elegir porteador y destino. Es una consulta pura: no depende del colono (regla 3) y no cambia nada. Un coste infinito significa inalcanzable.
9. **Pasarelas y agua.** El factor de agua de un paso lo da caminos (F1). Un colono que ya está cruzando una pasarela cuando se corta termina de cruzar **con el factor que tenía al entrar** (caminos, regla 8 y Casos límite) y nadie empieza a cruzar un paso cortado. Este subsistema recuerda ese factor mientras el colono esté dentro del tramo.
10. **Travesías.** Por cada paso completado hacia un sitio distinto, este subsistema cuenta una travesía y publica a `logistica/caminos`, una vez por día de juego, el total de travesías por sitio (su F4: se suman después de decaer el uso, así que el orden de los colonos no cambia el resultado). Un comando de colocación (rescate) no cuenta. En un sitio con agua visible el uso no crece: lo decide caminos.
11. **Andar visible** (requisito 7 de `colonos/atributos-y-habilidades`). La presentación mueve el modelo del colono por su ruta a su velocidad real (la de la simulación), interpolando entre pasos: lo que se ve es lo que la simulación calcula, no una animación aparte. El ciclo de pasos va con la velocidad (más rápido, zancada más viva), y quien lleva carga se ve más lento y con la carga a cuestas (de `logistica/transporte`). La diferencia de Velocidad efectiva entre dos colonos debe ser **perceptible** a la distancia normal de cámara: lo cifra `diferencia_perceptible_velocidad_frac` (Parámetros) y se comprueba por captura con revisión del usuario (cierre de pendientes de atributos, 2026-11-26).
    - Qué hace un colono parado (sentado, esperando) es de presentación y de quien lo emitió; este subsistema solo dice «ha llegado» y «está parado».
12. **Niños.** El colono en infancia anda como los demás con su Velocidad efectiva (la que dé atributos para su edad); no hay un factor propio de infancia. (Decisión del usuario, 2026-11-30: pregunta 4.)
13. **Ritmo y determinismo.**
    - Corre en la **fase 2, cada paso**, en el orden **trabajo → necesidades → colonos/transporte** (C7, admin 2026-11-30, recomendada aceptada: publicar antes, asignar después, como logística; antes decía «necesidades → transporte → trabajo»). `colonos/trabajo` lee, por tanto, la posición del paso anterior (`colonos/trabajo`, regla 21). Las intenciones llegan como comandos (aplicados en la fase 1 del paso siguiente al que se emiten); el orden exacto entre sistemas de la fase 2 es del ADR del orden de procesos.
    - Sin azar. Los empates (misma ruta equivalente, intenciones iguales) se resuelven por identificador de celda y de colono. Como los colonos no interactúan entre sí (regla 4), el orden en que se procesan no cambia el resultado.
    - Con el mismo estado y los mismos comandos, las posiciones y las llegadas son las mismas.
15. **Cola de rutas** (C-B3, decisión del usuario, 2026-11-30; la cita `colonos/ocio`, regla 19, O14). Calcular una ruta nueva (intención nueva, cambio de destino, viaje nuevo o cambio de transitabilidad) cuesta; en cada paso se calculan como mucho `routes_max_per_step` rutas. Las que no caben **esperan en una cola determinista**: primero las que ya esperaban del paso anterior y, entre iguales, por identificador de colono. Mientras espera, el colono se queda donde está (o sigue su ruta anterior si la intención no ha cambiado de destino); una intención nunca se pierde por esperar. Es el absorbedor de los picos (por ejemplo, el ocio de muchos colonos a la vez). El algoritmo, la caché y el reparto técnico son del ADR de rutas; la regla funcional es solo el tope en `data/` y el orden determinista. (Identificador en inglés según ADR-0014 y ADR-0026, 2026-12-07; antes `rutas_max_por_paso`.)
    - **Un solo tope** (R1, 2026-12-07; ADR-0014 D8): el número de rutas por paso. No hay un segundo tope por trabajo de cálculo, y una búsqueda no se corta para seguir en otro paso. El pico del turno se reparte en origen, con la salida desfasada de `colonos/trabajo` (regla 20). El ocio no desfasa su salida (R33, 2026-12-07): sus tramos son cortos y la cola los absorbe (`colonos/ocio`, regla 19).
    - Todo tramo de paseo pide su ruta como las demás: entra en la cola y cuenta en el tope. No hay campo local de la casa (R25, 2026-12-07, que lo quita; `colonos/ocio`, regla 10.1). El tramo del ocio general de un adulto lleva un tope de distancia alrededor de su origen; sin ruta dentro de él, el destino se publica como inalcanzable y el ocio elige otro (`colonos/ocio`, regla 10).
14. **Lo que el jugador no puede hacer:** mover a un colono a mano, fijarle una ruta o mandarlo a un sitio (pilar 2; Desc §3). Actúa sobre lo que le hace ir más rápido o más cerca: caminos, zonas, jornada, ubicación de edificios.

### Estados y transiciones

Estados de movimiento de un colono (los de qué hace —trabajar, comer, pasear— son de sus sistemas):

| Estado | Posición cambia | Pasa a | Cuando |
|---|---|---|---|
| Parado | No | En camino | Hay una intención vigente con ruta y destino distinto de donde está |
| | | Parado (llega en el acto) | La intención vigente tiene el destino en el sitio donde está |
| | | Inalcanzable | La intención vigente no tiene ruta (regla 7) |
| En camino | Sí, por paso (F3) | Parado | Llega al último destino (regla 6) |
| | | En camino | Llega a un destino intermedio de la secuencia; cambia el destino o la ruta se replanifica (regla 3) |
| | | Inalcanzable | La ruta se corta y no hay otra (regla 7) |
| Inalcanzable | No | En camino | Hay ruta otra vez (cambio de transitabilidad o reintento diario) |
| | | Parado | La intención se sustituye por una de destino alcanzable o se retira |
| Cualquiera | — | Fallecido (no se mueve) | Muere (`colonos/ciclo-de-vida`) |

### Interacción con otros sistemas

| Sistema | Entra aquí | Sale de aquí | Dueño de la interfaz |
|---|---|---|---|
| colonos/necesidades (aprobada) | Intención de ir (destino o secuencia, motivo `necesidad`); servicio terminado | Posición; llegada; coste de camino a una fuente; destino inalcanzable | Necesidades: la intención. Transporte: el movimiento |
| colonos/trabajo (aprobada) | Intención de ir al sitio del puesto (motivo `trabajo`; no para puestos de acarreo, regla 2) | Posición («en el sitio»); llegada | Trabajo: el puesto y las horas |
| colonos/ocio (aprobada) | Intención de ir (motivo `ocio`, `factor_velocidad_paseo`) | Posición; llegada; destino inalcanzable | Ocio: el paseo. Transporte: el andar |
| logistica/transporte (aprobada, la otra mitad) | Intención de ir (motivo `acarreo`); fracción de carga del porteador | Posición; llegada; coste de camino; destino inalcanzable | Cada uno lo suyo (tabla de Visión general) |
| produccion/recoleccion, produccion/mineria (aprobadas) | Intención de ir (motivo `trabajo` o `acarreo`) de sus genéricos, también cuando llevan el montón a la pila (C-B1) | Posición; llegada; coste de camino | Cada uno lo suyo |
| agua/riego (aprobada) | Intención de ir con el cántaro; `f_intencion` solo con carga (regla 4) | Posición; llegada; coste de camino | Riego: el cántaro. Transporte: el andar |
| logistica/caminos (aprobada) | Factores de paso (`v / v_base`), transitabilidad, cambios de red | Travesías por sitio y día; posición (para el rescate); destinos inalcanzables | Caminos: el suelo. Transporte: quién lo pisa |
| colonos/atributos-y-habilidades (aprobada) | Velocidad efectiva (valor efectivo, 1–100) | Nada | Atributos |
| colonos/ciclo-de-vida (aprobada) | Nacimiento (colocación); muerte | Posición del colono | Ciclo de vida |
| partida/inicio-y-fin (aprobada) | Colocación de fundadores y campamento | — | Inicio y fin |
| agua/hidrologia (aprobada) | Nada directo: el agua llega por caminos (F1) | — | Hidrología |
| partida/tiempo (aprobada) | `paso_mundo_s`, fases, orden de comandos | — | Tiempo |
| interfaz/avisos, paneles | — | Destino inalcanzable (hecho); motivo y destino actuales de un colono | Interfaz |
| Arquitectura (rutas) | — | Coste por paso y sentido, intención, posición | ADR |

## Fórmulas

### F1. Velocidad de un colono en un paso

La fórmula se define como:

`v = velocidad_base_m_s × f_vel(V) × f_carga(ρ) × f_intencion × φ`

`f_vel(V) = clamp(1 + k_vel × (V − V_ref), f_vel_min, f_vel_max)`

`f_carga(ρ) = 1 − freno_carga_max × ρ`

`φ = v_caminos / v_base_caminos` (el factor del paso: `f_superficie × f_pendiente × f_agua × f_veg`, F1 de `logistica/caminos`)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| velocidad_base_m_s | float | 0,5–2 | m/s | data/ | Velocidad a pie de un colono medio (V = V_ref), sin carga, en llano sin camino ni sustrato que frene (φ = 1). Sustituye al provisional de caminos |
| V | float | 1–100 | puntos | calculado | Velocidad efectiva: valor efectivo del atributo Velocidad (atributos, F1) |
| V_ref | float | 1–100 | puntos | data/ | Valor al que `f_vel` vale 1 (propuesta: 50) |
| k_vel | float | 0–0,008 | 1/punto | data/ | Pendiente de `f_vel` (propuesta: 0,004: de 1 a 100 puntos, de 0,80 a 1,20) |
| f_vel_min, f_vel_max | float | 0,3–1 y 1–2 | — | data/ | Cotas de `f_vel` (propuestas: 0,5 y 1,5; no actúan con los valores propuestos) |
| ρ | float | 0–1 | — | calculado | Fracción de su capacidad de carga que lleva (la publica `logistica/transporte`, F1 de esa especificación) |
| freno_carga_max | float | 0–0,6 | — | data/ | Cuánto frena ir con la carga máxima (propuesta: 0,30) |
| f_intencion | float | 0,1–1 | — | data/ de quien emite | Factor de la intención (1 por defecto; `factor_velocidad_paseo` del paseo) |
| φ | float | 0–1,5 | — | calculado | Factor del paso (caminos): 0 si no se puede dar |

**Rango de salida:** 0 (paso intransitable) o positivo. Con los valores propuestos, en camino de tierra (φ = 1,25), V = 50 y sin carga: 1,2 × 1 × 1 × 1 × 1,25 = 1,5 m/s. Máximo con V = 100: 1,2 × 1,2 × 1,25 = 1,8 m/s en camino y 2,1 m/s en la bajada del 5 % (φ ≈ 1,49).
**Ejemplos:**
- V = 20, sin carga, camino de tierra: f_vel = 0,88 y v = 1,2 × 0,88 × 1,25 = 1,32 m/s. V = 80: f_vel = 1,12 y v = 1,68 m/s. Entre los dos hay un 27 % de diferencia, por encima de `diferencia_perceptible_velocidad_frac`.
- Portador con ρ = 1 (carga máxima), V = 50, camino de tierra: 1,5 × 0,70 = 1,05 m/s.
- Paseante (`factor_velocidad_paseo` = 0,6, valor de ocio) por barro (φ = 0,75 en camino de tierra: 1,25 × 0,6): 1,2 × 0,6 × 0,75 = 0,54 m/s.

### F2. Tiempo de viaje

La fórmula se define como:

`T = Σᵢ Lᵢ / vᵢ`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| Lᵢ | float | > 0 | m | calculado | Longitud del paso i de la ruta, de centro a centro de celda (1 m en horizontal; √2 m en diagonal con celdas de 1 m; la vecindad → ADR) |
| vᵢ | float | > 0 | m/s | calculado | Velocidad en ese paso (F1) |

**Rango de salida:** ≥ 0 s de mundo; infinito si algún paso de toda ruta es intransitable.
**Ejemplo:** 300 m por un camino de tierra llano, colono con V = 50 y sin carga: 300 / 1,5 = 200 s (3,3 min de mundo). Con ρ = 1: 300 / 1,05 = 286 s.

### F3. Avance por paso de simulación

La fórmula se define como:

Mientras `τ > 0`: el tiempo que falta para terminar el paso actual de la ruta es `t_i_resto = (1 − fraccion) × Lᵢ / vᵢ`; si `τ ≥ t_i_resto`, se avanza al paso siguiente y `τ ← τ − t_i_resto`; si no, `fraccion ← fraccion + τ × vᵢ / Lᵢ` y `τ ← 0`. Empieza con `τ = paso_mundo_s`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| τ | float | 0–`paso_mundo_s` | s | calculado | Tiempo de mundo que le queda al colono en este paso |
| fraccion | float | [0, 1) | — | calculado | Parte ya recorrida del paso de ruta actual; se guarda entre pasos |
| paso_mundo_s | float | divisor de 86.400 | s | valor técnico (→ ADR, `partida/tiempo`) | Tiempo de mundo de un paso de simulación |

**Rango de salida:** una posición (celda y fracción) y, si ha acabado la ruta, la llegada. Con `paso_mundo_s` = 60 s y 1,5 m/s, un colono recorre 90 m por paso: el bucle recorre unas 90 celdas por colono y paso.
**Ejemplo:** a 1,5 m/s, un paso de 60 s de un colono que había recorrido la mitad de un paso de ruta de 1 m: gasta 0,33 s en terminarlo, y los 59,67 s restantes avanzan 89,5 m más.

**Crédito de tiempo y viaje encadenado** (ADR-0002 D10, decisiones del usuario del 2026-12-01; propagado):
- El colono que llega a su destino con tiempo de movimiento sobrante (τ > 0) lo conserva como **crédito**, y lo gasta en el tramo siguiente, en la fase 2 de k + 1. El crédito es **estado del colono**: se guarda y entra en el hash. No supera un paso (tope `paso_mundo_s`); se pierde si en k + 1 el colono no empieza a moverse; se conserva aunque el comando que lo originó se rechace. El tramo siguiente empieza con `τ = paso_mundo_s + crédito`, sin pasar del tope.
- **Viaje encadenado:** en el paso k el colono emite los traspasos siguientes de su viaje (cargar en A, descargar en B…) con su instante dentro del paso k + 1, calculado con su crédito. La fase 1 de k + 1 los aplica en orden de instante; si uno se rechaza, los posteriores del mismo viaje se descartan y el colono replanifica. Pérdida esperada en tramos encadenados: 0 % (sin medir; se valida con logística real y SimCli).

### F4. Coste de camino

La fórmula se define como:

`C(a, b) = Σᵢ Lᵢ / (velocidad_base_m_s × φᵢ)` por la ruta de menor valor entre a y b

**Variables:** las de F2 y F1. φᵢ es el factor del paso i.
**Rango de salida:** ≥ 0 s de mundo; infinito si no hay ruta. Es el tiempo de viaje de un colono medio sin carga (V = V_ref, ρ = 0, f_intencion = 1). Para un colono concreto, `T = C / (f_vel × f_carga × f_intencion)`, porque esos factores multiplican todos los pasos por igual.
**Ejemplo:** los 300 m del ejemplo de F2: C = 300 / (1,2 × 1,25) = 200 s.
**Tolerancia** (R2, 2026-12-07; regla 3): el coste de camino que se publica puede ser el de una ruta casi óptima, entre el mínimo y 1,25 veces el mínimo. Quien elige «por el menor coste de camino» (necesidades, almacenamiento, transporte logístico) compara los costes publicados.

## Casos límite

- **Si un colono recibe a la vez una intención de necesidad y otra de trabajo:** gana la de necesidad; la de trabajo se descarta y trabajo la vuelve a emitir al terminar el servicio (`colonos/trabajo`, regla 20).
- **Si llega una intención de ocio mientras hay otra de trabajo:** se descarta sin efecto (contrato de `colonos/ocio`).
- **Si el destino es el sitio donde ya está el colono:** llega en el acto y no gasta tiempo.
- **Si el destino es una celda con un acopio (no se puede pisar):** el emisor declara el sitio de entrada del acopio, no la celda; si la celda de destino es intransitable, el colono llega a la más próxima transitable por coste y se publica la llegada (`destino_inalcanzable` solo si no hay ninguna ruta a su borde). (Decisión del usuario, 2026-11-30: pregunta 7.)
- **Si un paso de la ruta se vuelve intransitable con el colono dentro de un sitio sin salida:** rescate de `logistica/caminos` (regla 8), que es un comando de colocación.
- **Si el agua corta una pasarela con el colono en ella:** cruza con el factor que tenía al entrar y no se le rescata (regla 9).
- **Si un colono con intención vigente muere:** su intención se descarta y queda congelado.
- **Si un edificio se anega o se demuele con el colono dentro:** su posición pasa a la celda libre más cercana por coste de camino fuera del edificio (comando de colocación del sistema que lo decide); si no hay ruta, es un caso de rescate.
- **Si un colono con velocidad F1 casi nula (barro con carga) tarda más de lo que dura el día:** el viaje continúa durante el día siguiente; este subsistema no avisa de nada (predicción) y quien emitió la intención decide si la reemite.
- **Si cambia la Velocidad efectiva a mitad de un viaje** (cumpleaños, práctica): se usa el valor nuevo desde el paso siguiente; la ruta no se replanifica (regla 3).
- **Si hay muchos colonos con intención a la vez (hasta unos 500 vivos, con margen ×2; C4):** el coste es de arquitectura (caché de rutas, aproximación por zonas, presupuesto por paso). La regla funcional es que una intención nunca se pierde: si la ruta no se calcula en este paso, el colono espera y se calcula en el siguiente.
- **Si el equipo va a 50x:** nada cambia (`partida/tiempo`, regla 10). A 1x y con el día de 600 s, un colono a 1,5 m/s recorre unos 216 m por segundo real (21,6 m/s a 0,1x); es la consecuencia de comprimir el día, y el modo adaptativo de presentación permite observarlo mejor (pregunta 3, decidida).
- **Si los colonos cruzan campos de cultivo:** este subsistema no distingue campos: pisan lo que diga caminos (vegetación y sustrato) y cuentan para el desgaste. Pregunta pendiente de caminos que se cierra con `produccion/zonas`.

## Dependencias

**Dependen de este subsistema:** colonos/necesidades (movimiento a la fuente, coste de camino), colonos/trabajo (en el sitio), colonos/ocio (paseo), logistica/transporte (acarreo), produccion/recoleccion y produccion/mineria (sus genéricos andan y llevan), agua/riego (cántaro), logistica/caminos (travesías y rescate; caminos debe citarlo, propuesta de C-A4), partida/inicio-y-fin, colonos/ciclo-de-vida.

**Este subsistema depende de:**

| Sistema | Tipo | Qué usa | Estado |
|---|---|---|---|
| logistica/caminos | Fuerte | Factor y transitabilidad por paso; cambios de red | Aprobada. Propuestas en el informe (dueño de `velocidad_base_m_s`, factor φ, posición) |
| colonos/atributos-y-habilidades | Fuerte | Velocidad efectiva | Aprobada |
| partida/tiempo | Fuerte | `paso_mundo_s`, fases, comandos | Aprobada |
| logistica/transporte | Fuerte | Fracción de carga ρ | Aprobada |
| colonos/necesidades, colonos/trabajo, colonos/ocio | Fuerte | Intenciones | Aprobadas; esta especificación confirma sus contratos |

## Parámetros (van a data/)

Valores propuestos; se revisan con el soak y con la captura del andar.

| Parámetro | Valor inicial | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `velocidad_base_m_s` | 1,2 | 0,5–2 | Todo queda cerca; caminos y almacenes pierden sentido | Todo queda lejos; la colonia no llega a trabajar | F1; F1 de caminos; masas y capacidad de `logistica/transporte` |
| `V_ref` | 50 | 1–100 | — | — | F1; atributos |
| `k_vel` | 0,004 | 0–0,008 | Un viejo y un joven no se parecen: sobra Velocidad | La Velocidad no se nota (requisito 7 de atributos) | `diferencia_perceptible_velocidad_frac` |
| `f_vel_min` / `f_vel_max` | 0,5 / 1,5 | 0,3–1 / 1–2 | — | — | F1 (cotas) |
| `freno_carga_max` | 0,30 | 0–0,6 | Ningún porteador compensa | Cargar no pesa | F1; capacidad de carga |
| `diferencia_perceptible_velocidad_frac` | 0,10 | 0,05–0,3 | Exige una diferencia que ningún colono tiene | Cualquier diferencia cuenta | Validación de datos: `f_vel(V_ref + 30) / f_vel(V_ref − 30)` − 1 ≥ este valor |
| `routes_max_per_step` | sin fijar (≥ 1; se fija con el ADR de rutas y el soak) | ≥ 1 | Picos de CPU en un paso | Los colonos esperan mucho para empezar a andar | Regla 15; ocio (O14); presupuesto del ADR de rutas |
| `cadencia_<dato>` (por dato del panel) | según el dato (`diaria` o `paso`) | `diaria`, `paso` | — | — | Panel del colono; fijadas al implementar |

**Valores que no son de este subsistema:** `factor_velocidad_paseo` (ocio), `velocidad_base` de caminos (pasa a ser `velocidad_base_m_s`, de aquí), `pendiente_max_transitable_grados` y los factores de superficie (caminos), `paso_mundo_s` (tiempo y ADR).

**Validación de datos al arrancar:** `f_vel_min` ≤ 1 ≤ `f_vel_max`; `f_vel(V)` creciente; `f_vel(V_ref + 30) / f_vel(V_ref − 30) − 1` ≥ `diferencia_perceptible_velocidad_frac`; `routes_max_per_step` ≥ 1; cada cadencia es `diaria` o `paso`.

## Requisitos visuales y sonoros

- **Andar:** el colono se mueve por el terreno, siguiendo la pendiente, a su velocidad real (regla 11). El ciclo de pasos va con la velocidad. Quien lleva carga se ve más lento y con ella a cuestas (de transporte).
- **Parado:** el colono que ha llegado y espera se queda quieto, sin deambular (el deambular es del ocio).
- **Nada se dibuja de la ruta futura:** ni líneas ni flechas ni marcas (criterio del usuario). Solo el estado: «atrapado» en islas y la señal de Cortado, que son de caminos.
- **Comprobación:** captura con revisión del usuario a la distancia normal de cámara, con dos colonos de Velocidad 20 y 80 en el mismo camino; y a 1x y a 0,1x, el recorrido de un trayecto típico, con y sin modo adaptativo (pregunta 3).
- **Modo adaptativo (solo presentación; tiempo observable, decisión del usuario, 2026-11-30):** al seguir a un colono, el reloj se frena mientras anda para que se le vea a N veces la velocidad real (N ajustable, 4 por defecto, es decir, 6 m/s con 1,5 m/s) y vuelve a la velocidad elegida cuando se para. No cambia el resultado de la simulación (`partida/tiempo`, regla 10).
- **Sonoros:** pasos según la superficie (tierra, grava, barro, tablón) y la velocidad; sin prioridad propia, la fija `audio` cuando exista.

## Requisitos de interfaz

- **Ficha del colono:** motivo y destino actual en texto («va al puesto de talar», «pasea cerca de casa»), su velocidad actual en m/s con el desglose de F1 en texto («×1,12 Velocidad, ×0,70 carga, ×1,25 camino»), y si está parado o inalcanzable. Es estado del momento, sin predicción de llegada.
- **Capas de información:** velocidad relativa por sitio es de caminos; este subsistema no añade capa. Una capa de **uso** (travesías) es de caminos.
- **Avisos:** el destino inalcanzable y las islas son de `interfaz/avisos` a través de caminos; este subsistema solo da el hecho.
- **Cadencia y textos** (propuesta 11 de `panel-del-colono.md`, aplicada 2026-11-30): este subsistema declara en `data/` la **cadencia** (`diaria` o `paso`) de cada dato que lee el panel (motivo y destino actuales, velocidad y su desglose, parado o inalcanzable); la cadencia es de lectura de la interfaz y no cambia cuándo calcula este subsistema. Los textos del panel («va al puesto de talar», «pasea cerca de casa», los factores del desglose, «parado», «inalcanzable») se publican como **cadenas traducibles** (claves de traducción con sus valores numéricos como argumentos), no como texto fijo. Valores de cadencia, al implementar.

## Referencias cruzadas

- `colonos/atributos-y-habilidades`: Velocidad (regla 1), declive por edad (regla 6), requisito 7 y su cierre de pendientes.
- `logistica/caminos`: reglas 7 y 8, F1, F4, rescate, islas.
- `colonos/necesidades`: reglas 12 y 28, requisito 5. `colonos/trabajo`: reglas 15, 20 y 21. `colonos/ocio`: reglas 5, 13 y 14, requisitos 1 y 2.
- `partida/tiempo`: reglas 4, 10 y 12.
- Descripción del juego §3 y §4. Pilares 1 y 2. Borrador: `B: logistics`.

## Pendiente de arquitectura (→ ADR)

- **Cola de rutas** (regla 15): estructura, valor de `routes_max_per_step` y su interacción con la caché de rutas.
- **Algoritmo de rutas.** A*, campos de flujo por destino u otra técnica; vecindad (4, 8 u otra); caché de rutas aprovechando que la ruta no depende del colono (regla 3); límite de alcance para el ocio (`radio_max_m`, `[PREGUNTA 14 y 15]` de ocio: picos y rutas más largas que la estimada).
- **Escala** (C4, admin 2026-11-30, aceptada por el usuario; alineada con la descripción, D2): unos 500 colonos vivos en el MVP con margen ×2 (no «miles»), con rutas largas por paso de 60 s, medido en SP-2; presupuesto de CPU por paso; estructura de datos para el factor φ por paso y sentido que caminos publica, e invalidación por eventos.
- **Crédito de tiempo** (ADR-0002 D10): campo del colono, en ms (ADR-0004), en el hash y en el guardado; el tipo y el tope exactos son del ADR de entidades.
- **Posición:** representación (celda + fracción), propiedad exclusiva de este subsistema (los comandos de colocación), guardado y carga.
- **Orden de procesos** de la fase 2: trabajo → necesidades → colonos/transporte → … (C7, admin 2026-11-30; ADR del orden).
- **Interpolación en presentación** entre pasos de simulación y cómo se mantiene la velocidad visual a 1x, 5x y 50x.

## Preguntas abiertas

Decididas por el usuario el 2026-11-30 (recomendadas aceptadas); la 3 quedó cerrada (opción C).

[PREGUNTA: aplicada la recomendada] 9. **Valor de `routes_max_per_step`** (regla 15). El usuario decidió que existe en `data/` con orden por identificador; el valor y la política exacta de espera (primero las que ya esperaban, luego por identificador) quedan como propuesta hasta el ADR de rutas y el soak. Alternativa: orden solo por identificador (puede dejar sin servicio a los de identificador alto en picos sostenidos). El 2026-12-07 (R1; ADR-0014 D8) quedó cerrado que es el **único** tope; el valor sigue sin fijar.

10. **Decisión del usuario, 2026-12-07 (R12). Mediana del exceso de ruta** (regla 3). Mediana ≤ 5 % y máximo ≤ 25 % (R2). La especificación fija el máximo; la mediana es un criterio de validación de ADR-0014 (aprobado el 2026-12-07). El 1,4 % que citaba R2 era una medida de SP-6b con el modelo exacto, descartado (`production/informes/decisiones-2026-12-07.md`).

1. **Decisión del usuario, 2026-11-30.** Cómo la Velocidad efectiva cambia la velocidad. Función lineal acotada, de 0,80 a 1,20 entre 1 y 100 puntos (F1). Alternativa: curva no lineal (más separación en los extremos) o un rango más ancho (0,6–1,5) si la captura no muestra diferencia perceptible.
2. **Decisión del usuario, 2026-11-30.** Congestión. Sin congestión en el MVP: los colonos no se estorban. Alternativas: capacidad de paso por ancho de camino (flujo peatonal que frena con la densidad), o colisión entre colonos. Más realista y más caro; con cientos de colonos sobre caminos estrechos podría importar.
3. **Decisión del usuario, 2026-11-30 (tiempo observable, opción C). Andar visible a 1x.** El día pasa a 600 s reales (`duracion_dia_real_s`, `partida/tiempo`): un segundo real son 144 s de mundo y un colono a 1,5 m/s se ve a unos 216 m/s a 1x (21,6 m/s a 0,1x); un trayecto de 300 m dura 1,4 s reales a 1x. La regla del andar sigue siendo la física (la simulación y lo que se ve coinciden; no se separa la velocidad visual de la simulada). Para observar: velocidades lentas (0,1x y 0,25x, además de 1x, 5x y 50x) y el **modo adaptativo** de presentación (requisitos visuales). Lo que hace el colono cuenta k = `factor_calendario` veces (trabajo, carga, consumo: `partida/tiempo/propuesta-tiempo-observable.md`), pero el andar no se escala: no es un flujo, es el reloj del día.
4. **Decisión del usuario, 2026-11-30.** Niños. Andan con su Velocidad efectiva sin factor de infancia. Alternativa: factor por edad (pasos más cortos), propuesta a `colonos/ciclo-de-vida`.
5. **Decisión del usuario, 2026-11-30.** Urgencia. El apuro no acelera (regla 4). Alternativa: un factor de «correr» con gasto de descanso, que necesitaría una necesidad que lo pague.
6. **Decisión del usuario, 2026-11-30.** Replanificación. Solo al empezar un viaje y cuando caminos publica un cambio de transitabilidad (regla 3). Alternativa: replanificar cuando el coste de lo que queda sube más de un umbral (barro, tormenta): más reactivo y más costoso.
7. **Decisión del usuario, 2026-11-30.** Destino en una celda intransitable. El colono llega a la celda transitable más próxima por coste y se publica la llegada; solo es inalcanzable si no hay ruta a su borde. Alternativa: inalcanzable siempre.
8. **Decisión del usuario, 2026-11-30.** Dueño de `velocidad_base_m_s`. Pasa de caminos (provisional) a este subsistema, y caminos publica `φ = v / v_base` por paso. Propuesta a `logistica/caminos` (aprobada) en el informe de la sesión.
