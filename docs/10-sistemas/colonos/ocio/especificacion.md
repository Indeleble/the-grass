---
titulo: Ocio
sistema: colonos/ocio
estado: aprobado
fecha: 2026-11-29
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/00-vision/borradores/colonist-mood.md
  - docs/00-vision/borradores/cooking.md
  - docs/10-sistemas/produccion/zonas/propuesta-modelo-de-trabajo.md
  - docs/10-sistemas/produccion/zonas/especificacion.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - docs/10-sistemas/colonos/trabajo/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/interfaz/avisos/especificacion.md
---

# Ocio

## Resumen
El ocio es lo que hace un colono cuando no tiene que cubrir una necesidad ni trabajar. Hay dos clases: el **ocio general**, en el tiempo libre del horario, y el **ocio laboral**, cuando un colono tiene puesto pero su puesto no tiene trabajo (un genérico sin zona de explotación o con ella agotada), que no se desasigna ni cambia de puesto. En la visión completa el ocio es un catálogo de actividades visibles (pasear, plantar, esculpir, socializar, acudir a zonas y edificios de ocio, eventos sociales) que dejan huella en el mundo o lo leen, alimentan el ánimo y nunca piden la atención del jugador. **En el MVP solo se pasea:** un algoritmo determinista lleva al colono de un sitio a otro a una distancia aceptable de donde estaba al empezar a pasear (R25, 2026-12-07; en el ocio laboral y en los niños, alrededor de su ancla), con paradas y vuelta a su ancla (su hogar o su edificio de trabajadores), eligiendo destinos que leen el mundo (el agua, el verde, las alturas) con preferencias propias de cada colono (visibles en su ficha, fijas de por vida), hasta que una necesidad, el trabajo o el final de la franja lo reclaman. **En tiempo de ocio el colono siempre sale a pasear**: solo entra en casa para cubrir una necesidad. Su tiempo libre sale de la **jornada de su puesto**, que cada edificio puede configurar (regla 25).

> **Referencia rápida** — Capa: `Funcionalidad` · Prioridad: `MVP (solo paseo); Alpha (ocio básico y socializar); Visión completa (variedad de formas de ocio)` · Depende de: `colonos/necesidades, colonos/trabajo, colonos/transporte, logistica/caminos, partida/tiempo (fuertes); agua/hidrologia, ecologia/vegetacion, mundo/terraformacion, colonos/ciclo-de-vida, produccion/zonas, partida/inicio-y-fin (débiles)` · Pilares: `Pilar 5. Una comunidad de generaciones; Pilar 2. Condiciones, no órdenes; Principio transversal. El estado del mundo se ve en el mundo; Pilar 1. El ecosistema es la infraestructura`

## Origen en la descripción
- §6 Ánimo, tiempo libre y ocio (D30, D31): «Con tiempo libre y buen ánimo, los colonos decoran su entorno, buscan sitios agradables, cuidan plantas, socializan y practican formas de ocio que se van abriendo. Ganar tiempo libre es una forma de progreso. Toda actividad autónoma deja huella o lee el mundo y nunca exige atención del jugador.»
- D31: el tiempo libre se llena de ocio ligado al oficio, la especialidad o los intereses del colono, de socializar y de nuevas formas de ocio que se van abriendo.
- Pilar 5 (comunidad de generaciones) y su límite de autonomía; anti-pilar «sin actividades autónomas que exijan la atención del jugador»; mapa de sistemas, riesgo «la decoración autónoma y el ocio pueden derivar en un simulador de vida de colonos».
- **Decisión del usuario (2026-11-27, modelo de trabajo, pregunta 7):** un genérico sin zona de explotación, o con la explotación agotada, entra en estado de **ocio**: no tiene nada que hacer, pero no se desasigna de su puesto.
- **Decisión del usuario (2026-11-28, modelo de trabajo, Q5 y Q6):** «El ocio hay que tratarlo a fondo ya que va a tener muchas partes. Tiene que haber ocio general y ocio laboral. Hay que hacer un sistema complejo para ello ya que quiero que se vea a los colonos hacer cosas: plantarán, esculpirán, irán de paseo, acudirán a zonas de ocio… Para el MVP simplemente pasearán: debe haber un algoritmo que los haga pasear hasta que tengan que cubrir una necesidad o cumplir su trabajo.» Un genérico en ocio laboral **no** cambia de puesto.
- **Decisiones del usuario (2026-11-28, ronda sobre este borrador):** las opciones recomendadas en las 13 preguntas, **salvo tres**: **O6**, las preferencias de paseo de cada colono son **visibles** (en su ficha), fijas de por vida y salen siempre igual con la semilla; **O8**, en tiempo de ocio **siempre** salen a pasear (el colono no entra en casa en tiempo de ocio salvo para cubrir una necesidad; el descanso urgente es una necesidad), sin probabilidad por franja; **O12**, los **edificios** (de trabajadores y de proceso) podrán **configurar su jornada laboral**, y el tiempo libre de cada colono sale de la jornada de su puesto. Cada pregunta se ha cerrado en su sitio como «Decidido por el usuario (2026-11-28)».
- **Decisión del usuario (2026-12-07, R25; tras el spike SP-6c, de resultado negativo):** «El colono elige su ocio entre los sitios a distancia aceptable de donde está (su puesto) y se quitan los campos de casa.» Sustituye al paseo sobre el campo local de la casa de R1; el desfase por colono de R1 se mantiene (en el ocio, quitado después por R33).
- **Decisiones del usuario (2026-12-07, R28 a R33; tras el spike SP-6d, de resultado parcial):** **R28**, «donde está» es la posición al empezar el paseo, fija durante él; **R29**, vale solo para el ocio general de adultos (el laboral sigue junto a la caseta y los niños, cerca de casa); **R32**, los candidatos son los **4 sitios más cercanos**, con el índice por trozo, y el radio es solo un tope; **R33**, se quita la salida desfasada del ocio (la del turno, de `colonos/trabajo`, se mantiene). R30 quedó cerrada por R32.
- Borradores (trazabilidad): `colonist-mood.md` §Afinidades posibles (preliminar), §Indirecta (mejora de condiciones: infraestructura social), §Eventos Sociales; `cooking.md` §La Taberna, §Estructura como zona, §Mecánica de suministro, §La Taberna sin Alcohol, §Festín de Cosecha. Todos son de la visión completa (sección «Visión completa» del diseño detallado); ninguno entra en el MVP.

**Marcas.** `(U)`: decidido por el usuario. `(B: archivo §sección)`: sale de un borrador. `(P)`: propuesta de este documento, para revisar con atención. `[PREGUNTA n]`: sin decidir; todas se repiten en «Preguntas abiertas». Las preguntas 1 a 13 están **decididas** (2026-11-28). La primera `/design-review` (2026-11-28) abrió dos nuevas, la 14 y la 15 (coste de las rutas), decididas el 2026-11-29 (O14, O15); la 16 (`f_vel` en F4, colono medio), decidida el 2026-11-30. La jornada de los genéricos quedó decidida el 2026-11-29 (J1–J3).

## Visión general
Un colono no está siempre ocupado. El horario de `colonos/necesidades` le deja horas libres cada día (la tarde y la velada), y el modelo de trabajo deja a veces a un genérico con puesto y sin nada que hacer. Hasta ahora, en los dos casos, el colono estaba «en su hogar». Este sistema llena ese hueco con **actividades visibles**: el colono sale, anda, se para a mirar el agua, vuelve.

El sistema tiene dos capas:

1. **La visión completa.** Un **catálogo de actividades de ocio** en `data/`, cada una con sus condiciones (franja, edad, ánimo, interés, lugar, materiales), su duración, su lugar y su huella. El colono elige una actividad cuando le toca ocio, la hace y vuelve a elegir. Unas son del ocio general (socializar, pasear, ir a la taberna, eventos sociales); otras del ocio laboral, ligadas a su oficio (un leñador sin árboles talla un palo, un minero sin cantera apila piedras). Las actividades leen el mundo (buscan agua, sombra, una vista, una plaza) o dejan huella (una figura tallada, una planta, un montón de piedras), y su efecto llega al ánimo. Se abren con el progreso (edificios, zonas de ocio, tecnologías, recetas).
2. **El MVP.** El catálogo tiene **una sola actividad, pasear**, que es también la actividad por defecto de la visión completa (la que se hace cuando ninguna otra es posible). El paseo es una cadena de **tramos** (ir a un destino) y **paradas** (quedarse un rato), a una distancia aceptable de donde el colono empezó a pasear (regla 10), que acaba con la **vuelta** a su **ancla** cuando ya no cabe otro tramo en la franja. Los destinos se eligen leyendo el mundo con preferencias propias de cada colono, con azar de semilla por clave, así que dos colonos no pasean igual y el mismo colono no repite siempre el mismo paseo, pero la partida es idéntica a cualquier velocidad.

Sin este sistema, la colonia a las seis de la tarde es un pueblo vacío y los genéricos sin trabajo son gente quieta dentro de casa. Con él, el valle tiene vida a la vista: colonos que bajan al río al caer la tarde, que pasean por el camino nuevo, que dan vueltas junto a la caseta porque el soto se ha agotado (y así el jugador lo ve en el mundo, no solo en el aviso).

## Fantasía del jugador
El jugador no organiza el ocio de nadie: crea un valle donde da gusto estar, y lo ve en cómo lo usan (pilar 2, pilar 5). Momentos de prueba (P):

- **La tarde en el río.** A 1x, a las cinco, los colonos salen del campo. Unos pasean cerca de donde trabajaban; otros bajan por el camino hasta la orilla, se quedan un rato mirando el agua y suben despacio cuando se acerca la cena. Al trazar un camino hasta la charca, al día siguiente lo usan. Nadie les ha dicho nada: el agua y el camino son la condición.
- **El soto agotado.** El jugador ha talado todo el soto asignado a la caseta. A media mañana, cuatro leñadores dan vueltas junto a la caseta en vez de estar en el bosque. Lo ve antes de abrir el aviso de explotación agotada: el estado se lee en el mundo (principio transversal). Asigna otra zona de tala y, en ese mismo paso, echan a andar hacia ella.
- **Cada uno a lo suyo.** Con el tiempo, el jugador reconoce costumbres: la vieja Aurora sube cada tarde al cerro, Tomás siempre acaba en la orilla. Lo descubre mirando, y la ficha del colono lo confirma con sus preferencias (regla 12, O6): es la forma de pasear de cada uno (pilar 5: individuos, no un contador).
- **El ritmo del día.** En la velada los paseos son cortos y cerca de casa; en la tarde, largos (contextos de Parámetros). El ritmo del día se nota en la gente. Que además cambien con la estación (el invierno corto) es de la visión completa: en el MVP el radio depende de la franja, no de la estación.

Referencias: Banished (el pueblo que se mueve a su ritmo), RimWorld (el «deambular» como relleno del tiempo libre, aquí con destinos que leen el mundo y sin alertas), Animal Crossing (vecinos que pasean y se paran).

## Diseño detallado
### Reglas

**A. Qué es el ocio y de quién es**

1. **Dueño.** Este sistema es dueño de qué hace un colono cuando está en ocio: la actividad elegida, su destino, su duración y su estado. No es dueño del reparto del día (es de `colonos/necesidades`), ni de quién tiene puesto o trabajo (es de `colonos/trabajo`), ni del movimiento (es de `colonos/transporte`). No escribe niveles, puestos ni posiciones: lee estados y emite intenciones de ir.
2. **Dos clases de ocio** (U, 2026-11-28).
   - **Ocio general:** el colono está en una franja de **tiempo libre** del horario de necesidades y no tiene un servicio que atender (regla 4).
   - **Ocio laboral:** el colono está en una franja `trabajo`, tiene puesto y `colonos/trabajo` lo publica **en ocio** (genérico sin zona de explotación, con la explotación agotada o con capacidad cero: trabajo, reglas 14 y 17; causas `sin_zona_de_explotacion`, `explotacion_agotada`, `capacidad_cero`). Conserva su puesto: **no se desasigna ni cambia de puesto** (U, 2026-11-27 pregunta 7 y 2026-11-28 Q6). No suma horas ni práctica (trabajo, regla 14).
   Un colono no está en ocio mientras duerme, mientras atiende o va a atender una **necesidad que cubrir** (incluido el **descanso Urgente o peor**: necesidades, regla 3; el colono cansado va a descansar a su hogar porque es una necesidad, no una excepción del ocio), mientras trabaja o va a su puesto, con el descanso agotado (necesidades, regla 18), si es No asignable por salud cuando exista `colonos/salud`, o si está muerto.
3. **Ocio de colonos sin puesto y niños** (Decidido por el usuario, 2026-11-28, O2 y O3, opciones (a)). Un adulto asignable **sin puesto** en una franja `trabajo` de la jornada por defecto y un **niño** (etapa de infancia de `colonos/ciclo-de-vida`, sin capacidad laboral) en una franja `trabajo` pasean como **ocio general**, anclados a su hogar: el adulto con el contexto `sin_puesto` (la señal en el mundo de que faltan puestos) y el niño con el contexto `nino` (radio corto; con la visión completa, juegan). Su horario es el **horario por defecto de la colonia** (regla 25).
4. **Franjas de ocio general** (P; Decidido por el usuario, 2026-11-28, O1, opción (a)). Son ocio general, **según la jornada del colono** (regla 25):
   - las franjas de actividad `libre` de su jornada (los nombres de franja no cambian; **sus horas dependen de la jornada**, que tiene un tope de horas de puesto, `jornada_max_h`, y por defecto es 09:00–18:30: regla 25; con ella, el tiempo libre empieza hacia las 18:30 y las horas exactas las deriva necesidades), y
   - las franjas de `servicio` mientras el colono no tiene nada que atender (necesidades, regla 28.5 y pregunta 18, resuelta: «es tiempo libre»), con su propio contexto y radio corto.
   En los dos casos, el colono que tiene una necesidad que la franja cubre con nivel ≤ `umbral_servicio` sale a servirse según necesidades (reglas 10 y 28) y el ocio cede.
5. **Prioridad de las actividades** (P). En cada paso manda, por este orden: (1) dormir o el descanso agotado; (2) un servicio de necesidades (también la urgencia y el servicio empezado, necesidades, reglas 11 y 28); (3) el trabajo (ir al puesto o estar en él); (4) el ocio. El ocio **nunca retrasa** a las tres primeras: cuando alguna reclama al colono, el ocio termina **en ese mismo paso**, sin acabar el tramo ni la parada, y el colono sale hacia lo que le reclama desde donde está (regla 14). No existe «un paseo empezado se termina».
6. **Catálogo de actividades** (P; visión completa en la sección «Visión completa»). Las actividades de ocio se definen en `data/` con un ID de texto estable (D17). **En el MVP el catálogo tiene una sola: `pasear`**, válida para las dos clases y para todas las edades. Es la **actividad por defecto**: cuando lleguen otras, `pasear` es la que se hace si ninguna otra cumple sus condiciones, así que el MVP no se tira cuando el catálogo crezca. Un mod puede añadir actividades (→ ADR de mods: qué comportamientos declarables ofrece el sistema).

**B. El paseo (MVP)**

7. **Ancla** (P). Todo paseo tiene un **ancla**, el sitio al que el colono vuelve (desde R25 no es el centro de los destinos del ocio general de un adulto: regla 10.1):
   - en ocio general, su **hogar** (vivienda o campamento: necesidades, regla 16);
   - en ocio laboral, el **edificio de trabajadores** de su puesto, la **caseta**, que es su **punto de vuelta** (Decidido por el usuario, 2026-11-28, O4, opción (a)): es el comedor de la jornada (necesidades, regla 12), el más cercano a su zona si hay varios; empate por identificador. Si su puesto es del campamento, el **campamento**.
   El ancla es un **sitio al aire libre** (la puerta de la vivienda o de la caseta, el claro del campamento): el colono en ocio no entra en el edificio salvo para cubrir una necesidad (regla 8). El ancla se fija al empezar cada paseo y no cambia durante él. Si el ancla deja de existir durante el paseo (la vivienda se anega y el colono queda sin plaza, la caseta se demuele), el paseo termina y, si sigue en ocio, en ese mismo paso vuelve a decidir (Decidiendo) con el ancla nueva.
8. **En ocio, siempre sale** (Decidido por el usuario, 2026-11-28, O8; sustituye a la probabilidad por franja y a la opción (a) de O7). Al entrar en ocio (al empezar la franja o al terminar un servicio o el trabajo que lo interrumpió), el colono **pasea siempre**: pasa a elegir su primer destino en ese mismo paso. No hay tirada de «si sale», ni probabilidad por contexto, ni tiempo mínimo para salir: el colono **no entra en casa en tiempo de ocio**.
   - **Sin salida desfasada** (R33, decidido por el usuario, 2026-12-07): el desfase por colono que R1 puso al principio de la franja se ha quitado del ocio. Todos eligen en el paso en que entran (O8, como antes de R1) y el pico de rutas lo absorbe la cola de `colonos/transporte` (regla 19). El desfase del **turno** (`colonos/trabajo`, regla 20) no cambia.
   - **Única razón para estar en casa: una necesidad que cubrir.** El **descanso Urgente o peor** (necesidades, regla 3) es una necesidad como la sed: sale de ocio (regla 2) y necesidades lo lleva a su hogar a descansar (O7, redactado como cubrir la necesidad). Al cubrirla, si la franja sigue siendo de ocio, vuelve a entrar en ocio y sale a pasear.
   - Si **no cabe ningún tramo** (queda poco de franja o ningún candidato es válido), el colono hace la **vuelta**: va a su ancla y espera **fuera** (regla 7) hasta el final de la franja o hasta que algo lo reclame (regla 5). No es «quedarse en casa»: se ve en la puerta.
9. **Tramo y parada.** Un paseo es una sucesión de:
   - **Tramo:** el colono elige un **destino** (regla 10) y emite a transporte la intención de ir, con el motivo `paseo` (regla 13). El tramo acaba al llegar.
   - **Parada:** al llegar, se queda en el destino una duración de F5 (entre `parada_min_h` y `parada_max_h`), redondeada a pasos enteros. Al acabar la parada, elige el tramo siguiente.
   - **Vuelta:** si ningún candidato cabe (F4), el colono emite la intención de ir a su **ancla** y, al llegar, espera allí, fuera del edificio, hasta el final de la franja. La vuelta es lo único que el paseo hace sin elegir.
10. **Elección del destino** (P; algoritmo determinista, F1 a F4).
    1. **Candidatos.** Dependen de la clase de paseo (F3):
       - **Ocio general de un adulto** (contextos `general_<franja>` y `sin_puesto`; R25, R29 y R32): los `leisure_nearest_candidates` (**4**) **puntos de paseo más cercanos** al **centro de elección** (abajo), por distancia en línea recta y, a igual distancia, por índice del sitio, entre `radio_min_m` y `radio_max_m` de su contexto. Se buscan solo entre los de la misma zona conectada que el colono, sin el punto donde está ni el último destino rechazado (**tope de ruta**, abajo). Sin tiradas. El radio es solo un **tope**: con puntos de paseo cada `lado_celda_paseo_m`, los 4 más cercanos quedan muy dentro de él.
       - **Ocio laboral y niños** (`laboral`, `nino`): se toman `candidatos_por_eleccion` puntos con tiradas por clave, cada uno en un ángulo y una distancia al centro de elección entre `radio_min_m` y `radio_max_m` de su contexto, repartidos de forma uniforme en el área del anillo. Cada punto cae en una **celda de paseo** (una rejilla gruesa de lado `lado_celda_paseo_m`, regla 11); el candidato es el **punto de paseo** de esa celda.
    2. **Se descartan** (sin reemplazo) los candidatos cuya celda no tiene punto de paseo; los que no están en la **misma zona conectada** que el colono (`logistica/caminos`, regla 8: unidos por pasos que se pueden dar en los dos sentidos); el punto donde ya está el colono; y los que no caben en el tiempo que queda (F4). Los candidatos repetidos (dos tiradas en la misma celda) cuentan una vez.
    3. **Peso.** Cada candidato que queda recibe el peso de F2: el **atractivo** de su celda para ese colono (F1), por un factor de **novedad** (menor si está entre sus últimos destinos) y un factor de **concurrencia** (menor si ya van muchos paseantes allí).
    4. **Sorteo.** Se elige uno con una tirada por clave proporcional al peso (F3). Si no queda ninguno, **vuelta** (regla 9).
    **Centro de elección** (R25, R28 y R29, decididos por el usuario, 2026-12-07). En el ocio general de un adulto, el centro es la **posición del colono al empezar el paseo** (al salir del trabajo, su puesto; tras un servicio, donde se ha servido), **no su casa**. Se fija con el ancla al empezar cada paseo y **no cambia durante él**: los tramos siguientes buscan alrededor del mismo centro, no del destino anterior. En el ocio laboral (`laboral`) y en el de los niños (`nino`), el centro es el **ancla**. Todo tramo se pide como una ruta más a la cola de `colonos/transporte` (regla 15 de transporte): no hay campo local de la casa.
    **Tope de ruta del ocio general de un adulto** (R25; redacción de SP-6d). El tramo se pide además con un **tope de distancia** de `factor_ruta_max_paseo` × `radio_max_m` alrededor de su origen. Si no hay ruta dentro de ese tope, en el paso siguiente el colono elige otro candidato, sin el rechazado, hasta `leisure_retries_max` (2) reintentos; después hace la **vuelta** (regla 9). `[PREGUNTA: aplicada la recomendada]` (ver «Preguntas abiertas», 23).
    Así el paseo no es un vagar al azar (los destinos leen el mundo y las costumbres del colono) ni un recorrido fijo (el sorteo, la novedad y la concurrencia lo varían), y nunca manda a nadie a un sitio al que no puede llegar.
11. **Celdas y puntos de paseo** (P). El mapa se divide en celdas de paseo de `lado_celda_paseo_m` (un valor de diseño en `data/`, no un detalle técnico: fija el grano de los destinos). En el **paso diario** (fase 3) el sistema calcula, para cada celda:
    - su **punto de paseo**: el sitio transitable de la celda donde se para un paseante. Es el sitio transitable de mayor atractivo local (orilla sobre el agua, después el más alto), con empate por menor índice de sitio. Una celda sin ningún sitio transitable (toda agua, roca, edificios o acopios) **no tiene punto de paseo**. Ningún punto de paseo está en un sitio con agua por encima de `profundidad_visible_min_m` (hidrología): el paseante mira el agua desde la orilla;
    - sus tres **rasgos**, de 0 a 1, que leen el mundo de ese día: **agua** (hay agua visible en la celda o en sus 8 vecinas), **verde** (la cobertura vegetal media de la celda, de `ecologia/vegetacion`) y **vista** (cuánto más alta está que su entorno; F1). El MVP lee los tres (Decidido por el usuario, 2026-11-28, O5, opción (a)): los caminos no tienen peso propio, la ruta ya los sigue por coste.
    Lo que cambia durante el día (una charca que se seca a media tarde) no cambia los rasgos hasta el día siguiente; la transitabilidad, sí, porque la comprueba transporte al andar (regla 14 y caso límite 6).
12. **Preferencias de cada colono** (Decidido por el usuario, 2026-11-28, O6: **visibles**, no ocultas). Cada colono tiene una **preferencia** por cada rasgo (agua, verde, vista), un número entre `preferencia_min` y `preferencia_max`, que sale de una tirada por clave (semilla, colono, rasgo, `preferencia_paseo`), es **fija de por vida** y **sale siempre igual con la semilla**. No se guarda: se recalcula siempre igual. Es lo que hace que unos acaben siempre en la orilla y otros en el cerro. **Son visibles en la ficha del colono** (Requisitos de interfaz): cada preferencia se muestra en texto con un nivel (baja, media, alta) por umbrales de `data/`; leerlas no predice nada (son un rasgo del colono, no un aviso). Cuando existan los intereses de ocio (visión completa) o el ánimo, las preferencias podrán derivarse de ellos.
13. **El paseo anda despacio** (P). La intención de ir de un tramo o de la vuelta lleva el motivo `paseo` y el factor `factor_velocidad_paseo` (< 1): el paseante anda más despacio que quien va a trabajar o a beber. La ruta, el coste del terreno y de los caminos y el andar visible son de `colonos/transporte` y `logistica/caminos` (requisitos 1 y 2). Por eso los paseos siguen los caminos cuando el camino es más barato que el campo a través, sin regla propia.
14. **Interrupción** (regla 5). El paseo termina en el paso en que:
    - necesidades decide un servicio, una urgencia o dormir (o el descanso se agota);
    - trabajo deja de publicar al colono en ocio (le ha vuelto la capacidad a su zona de explotación, por el recuento de la franja o por un comando del jugador; trabajo, regla 27) y emite la intención de ir a su sitio;
    - termina la franja de ocio (por ejemplo, la `velada` deja paso a la `noche`);
    - el colono deja de estar en la misma zona conectada que su destino (el agua corta el paso): el paseo termina y empieza la **vuelta**; si tampoco puede llegar a su ancla, es el caso de isla de `logistica/caminos` (regla 8), que avisa del estado; el ocio no añade nada;
    - el ancla deja de existir (regla 7).
    Tras un servicio dentro de una franja de ocio (un colono que bebe en el río a media tarde), el colono **vuelve a entrar en ocio**: nueva decisión de la regla 8 desde donde esté.
15. **Lo que el paseo no hace.** No consume ni produce recursos, no suma horas ni práctica, no cambia niveles de necesidades (el descanso baja despierto igual que en casa: necesidades, F1) y no tiene efecto de ánimo en el MVP (`colonos/animo` no existe todavía; requisito 7). Es una actividad visible y nada más: el MVP no la convierte en una mecánica de balance.

**C. Ritmo, determinismo y coste**

16. **Fases** (`partida/tiempo`, regla 12). El ocio corre en la **fase 2** de cada paso, **después** de necesidades y de trabajo (que fijan el sueño, los servicios, el puesto y si el colono está en ocio) y **después del andar de transporte** (para ver las llegadas de este paso), y antes de que se emitan los comandos del paso; ese orden se declara en el ADR del orden de procesos (Pendiente de arquitectura 5). Lee el estado de este paso de esos sistemas, no sus comandos. Emite sus intenciones de ir, que se aplican en la fase 1 del paso siguiente con la prioridad de la regla 5 (requisito 1 a transporte). Todo cambio de estado del ocio (entrar, elegir, interrumpirse) ocurre en el paso en que el ocio lo ve: no hay pasos de espera. En el **paso diario** (fase 3), después de los sistemas que publican lo que lee (hidrología, vegetación), calcula las celdas de paseo (regla 11).
17. **Azar por clave** (P; mismo criterio que `colonos/atributos-y-habilidades`, Pendiente de arquitectura 2, y `colonos/ciclo-de-vida`). Toda tirada del ocio sale de una clave (semilla de la partida, ID del colono, **número de paso**, propósito, índice), no de un flujo secuencial ni de un azar global (F3). Como cada colono hace como mucho una decisión por paso (regla 19), la clave es única sin contador. Así:
    - no depende del orden en que se procesan los colonos ni de cuántos hay;
    - no depende de la velocidad ni de las pausas: los pasos son los mismos (`partida/tiempo`, regla 10);
    - no hay estado del azar ni contador que guardar o reiniciar.
    (La revisión del 2026-11-28 sustituyó la clave «día + número de decisión del día», que repetía claves en el paso del cambio de día.)
18. **Concurrencia sin orden** (P). El factor de concurrencia (F2) cuenta los paseantes cuyo destino es cada celda **al empezar el paso** (la foto del paso anterior), no los que eligen en este mismo paso. Dos colonos que eligen a la vez no se ven entre sí: el resultado no depende de quién se procesa primero. La foto es el recuento, por celda, de los colonos en Tramo o Parada con destino en ella al final del paso anterior (los que han dejado el ocio o han muerto ya no cuentan); se puede mantener por incrementos al elegir y al salir del ocio, y al cargar una partida se reconstruye desde el estado guardado de cada colono antes del primer paso. Consecuencia: los colonos que eligen en el mismo paso no se reparten por concurrencia en esa elección, solo por preferencias y sorteo (caso 12).
19. **Coste acotado** (P; → ADR). Para que los colonos de la escala decidida (500 vivos con margen ×2; decisión del usuario, 2026-11-30) paseen sin coste desbocado:
    - cada colono hace **como mucho una decisión por paso**, y solo al empezar un ocio o al acabar una parada (no en cada paso del tramo);
    - cada decisión evalúa como mucho `leisure_nearest_candidates` (ocio general de un adulto) o `candidatos_por_eleccion` (laboral y niños) candidatos, con datos ya calculados (rasgos y punto de la celda, zona conectada): O(1) por candidato;
    - las celdas de paseo se calculan una vez al día; el coste es O(sitios del mapa) (el punto de paseo, la media de cobertura y el agua recorren los sitios de cada celda), no O(celdas): cómo se acota (recálculo solo de las celdas que cambian, reparto en varios pasos con resultado vigente desde el día siguiente) es del ADR de la rejilla (Pendiente de arquitectura 2);
    - hay un **pico** cuando muchos colonos entran en ocio en el mismo paso (el final de la jornada por defecto, las 18:30): hasta una decisión y una ruta por colono en ese paso. **O14** (decidido por el usuario, 2026-11-29): lo absorbe **`colonos/transporte`** con su cola de rutas determinista (su regla 15, C-B3 de la revisión cruzada: `routes_max_per_step` en `data/`; primero los que ya esperaban y, entre iguales, por identificador); el colono cuya ruta aún no está calculada espera en su sitio unos pasos. **R25 y R32** (2026-12-07; sustituyen al campo local de la casa de R1, que el spike SP-6c descartó): el ocio general se elige entre los puntos más cercanos a donde está el colono, así que los tramos son cortos. **Medido** (SP-6d, portátil, referencia provisional; con el centro en la posición de cada decisión, no fijo como pide R28): sin desfase, el peor paso del arranque del ocio cuesta 4,1 ms de rutas y la cola lo absorbe en 5 pasos; la elección, ≤ 0,06 ms (p99). Por eso el ocio no desfasa su salida (**R33**);
    - el destino está como mucho a `radio_max_m` del centro de elección, lo que acota la ruta de cada tramo (la **vuelta** al ancla puede ser más larga: el puesto puede estar lejos de casa; F4 ya cuenta su tiempo).
    Con 1.000 colonos, unas 10 decisiones por colono y día y 4 a 6 candidatos, son entre 40.000 y 60.000 evaluaciones por día de juego; a 50x (120 pasos por segundo real con pasos de 60 s y el día de 600 s: 1.440 pasos × 50 / 600 s; C-A3), unas 7 decisiones por paso. El coste real es el de las rutas, que es de transporte (requisito 1 y Pendiente de arquitectura).
20. **Determinismo.** Con la misma semilla y los mismos comandos, los mismos colonos pasean igual, a cualquier velocidad y con pausas en cualquier momento. Las listas y los empates van por identificador (colonos, celdas por índice, sitios por índice).
21. **Guardado.** Se guarda, por colono: el estado del ocio (Estados), la clase, el ancla, el centro de elección del paseo (regla 10.1), el destino y su celda, el último destino rechazado y los reintentos gastados, el paso en que acaba la parada y la memoria de los últimos `memoria_destinos` destinos. No se guardan las preferencias (regla 12), ni las celdas de paseo (se recalculan en la fase 3; al cargar, se calculan antes del primer paso), ni el recuento de concurrencia (se reconstruye al cargar: regla 18).

**D. Jugador, avisos y mundo**

22. **Sin órdenes de ocio** (pilar 2; §9). El jugador no manda a nadie a pasear, no elige destinos y no fija el ocio. Influye con condiciones: dónde están las viviendas, las casetas y los puestos de trabajo, los caminos (los paseos los siguen), el agua y el verde del valle (los destinos los buscan) y, en el ocio laboral, asignando zonas de explotación (trabajo). Un mod de código no tiene comandos de ocio en el MVP.
23. **Sin avisos propios** (principio transversal). El ocio no emite avisos. El ocio laboral ya tiene el aviso de estado de trabajo (`sin_zona_de_explotacion`, `explotacion_agotada`: trabajo, regla 24); el paseo de los genéricos junto a su caseta en horas de trabajo es su **señal en el mundo**. Ningún texto del ocio predice nada («pasea porque se agotará el soto»): solo dice lo que pasa.
24. **El paseo nunca crea avisos de otros sistemas.** Como el destino está siempre en la zona conectada del colono (regla 10.2), el paseo no produce «destino inalcanzable» ni «isla» por sí mismo; solo los produce el mundo (el agua o una obra que corta el paso), y entonces son el estado verdadero (caminos, regla 8).

**E. Jornada y tiempo libre** (Decidido por el usuario, 2026-11-28, O12)
25. **La jornada sale del puesto, y los edificios la configuran.** Los **edificios** (de trabajadores y de proceso) pueden **configurar su jornada laboral**: el conjunto de franjas `trabajo` (y por tanto las horas) de quienes trabajan en ellos. Cada colono tiene la **jornada de su puesto**; su **tiempo libre** es el resto del día que no es sueño, servicio ni trabajo de esa jornada, así que dos colonos de edificios distintos pueden tener ocio a horas distintas.
    - **Colonos sin puesto y niños:** el **horario por defecto de la colonia** (necesidades, regla 5: trabajo 07:30–12:00 y 13:30–17:00, libre desde las 17:00), que no cambia con la jornada por defecto de edificio (necesidades, regla 5b).
    - **Genéricos:** la de su **zona urbana**, compartida por todas sus casetas (J1, decidido por el usuario, 2026-11-29; `colonos/trabajo`, regla 35). Necesidades (regla 5b y su pregunta 19) lo recoge por la sesión en modo admin.
    - **Forma de la jornada:** la fija necesidades (regla 5b): inicio y duración; la `tarde` (libre) absorbe la diferencia con el horario por defecto. Por eso los nombres de franja (y los contextos `general_<franja>`) son los mismos con cualquier jornada; solo cambian sus horas.
    - **Jornada con tope** (D-B1, decidido por el usuario, 2026-11-30, que sustituye al «sin límites» J2 del 2026-11-29): la jornada la decide el jugador, sin rango de inicio y con un tope de horas de puesto `jornada_max_h` (10 h; la jornada por defecto, 8 h; provisionales; `colonos/necesidades`, regla 5b); **por defecto 09:00–18:30** (`data/`, ajustable). Puede haber turnos de noche. Manda necesidades: si la jornada no cabe en el día se recorta el trabajo por el final, nunca el sueño ni las comidas. Consecuencias para el ocio: el tiempo libre es **lo que quede** del día fuera de sueño, servicio y trabajo; **una jornada que, ya recortada, no deja tiempo libre** (con el tope no llega a 24 h, pero puede ocurrir con solapes de sueño y comida) no tiene ocio general y el colono no pasea (caso 27); **un turno de noche** tiene su tiempo libre de día (caso 28). `[PREGUNTA: aplicada la recomendada]` el ocio no cambia sus reglas por la hora: las franjas libres se leen tal como las derive necesidades, también de madrugada o de noche cerrada.
    - **Cuándo cambia:** una jornada nueva rige desde el **primer paso del día siguiente** (00:00, con los colonos durmiendo); cada colono guarda la jornada de su día en ese paso, **tras** los cambios de puesto de las 00:00 (J3: quien cambia de puesto a las 00:00 estrena ese mismo día la jornada nueva; `colonos/trabajo`, regla 21, paso 5b).
    - **Lo que el ocio lee:** la jornada del colono ese día (sus franjas `libre` y de `servicio`, y la franja `trabajo` para el ocio laboral). El ocio no escribe la jornada ni el horario: más horas libres son más ocio general, sin regla nueva (V6).

### Visión completa (posterior al MVP)
Lo que sigue fija la forma del sistema completo para que el MVP no la cierre. No se implementa en el MVP; cada punto deja requisitos a sistemas futuros («Requisitos para otros sistemas») y las decisiones abiertas como `[PREGUNTA]`.

**V1. El catálogo de actividades.** Cada actividad de `data/` declara (P):
- **clase**: general, laboral o ambas;
- **condiciones**: franjas, etapas de edad, ánimo mínimo (de `colonos/animo`), interés o afinidad (V3), estación, lugar requerido (una zona de ocio, un edificio, un elemento del mundo: agua, árbol, plaza), materiales (consumidos de verdad: pilar 3) y tecnología o receta abierta (pilar 4);
- **lugar**: dónde se hace (el ancla, un punto de paseo, un edificio, el pie de un árbol) y cuántos a la vez;
- **duración** y si admite participantes (actividad social);
- **huella**: lo que deja en el mundo (un objeto colocado, una planta, un montón de piedras, el desgaste de un sendero) o lo que lee (agua, vista, sombra), siempre una de las dos (D31);
- **efecto**: lo que entrega a `colonos/animo` (y a `colonos/salud` o a una futura cultura) al hacerla.
La elección sigue el patrón del paseo: candidatos acotados, peso por condiciones, preferencias e intereses del colono, novedad y concurrencia, sorteo por clave. `pasear` es siempre la actividad por defecto.

**V2. Actividades previstas** (U, 2026-11-28: «plantarán, esculpirán, irán de paseo, acudirán a zonas de ocio»; B: colonist-mood, cooking):

| Actividad | Clase | Lee o deja | Necesita | Sistema que la habilita |
|---|---|---|---|---|
| Pasear (MVP) | Ambas | Lee agua, verde, vista y caminos | Nada | Este |
| Sentarse en un sitio agradable | General | Lee el sitio | Ánimo | `colonos/animo` (frontera decidida: el ocio es el marco; O9) |
| Plantar (flores, un árbol junto a casa) | General, laboral (recolectores, agricultores) | Deja una planta real que vive o muere | Semilla o esqueje del almacén; suelo y agua viables | `ecologia/vegetacion`, `agricultura/*`; «cuidar plantas» de ánimo cae bajo el marco del ocio (O9) |
| Esculpir, tallar, modelar barro | General, laboral (leñadores, mineros, alfareros) | Deja un objeto decorativo que se deteriora | Madera, piedra o arcilla del almacén; a veces herramienta | `produccion/herramientas`, `produccion/procesos-y-subproductos`; deterioro de ánimo (B: colonist-mood §Deterioro) |
| Apilar piedras, palos decorativos | General, laboral | Deja un montón decorativo | Material suelto | Este (B: colonist-mood §Tipos de elementos) |
| Socializar (charlar en grupo, visitas) | General | Lee la presencia de otros colonos | Coincidencia en tiempo y sitio | Este (Alpha, mapa de sistemas) |
| Ir a una zona de ocio (plaza, hoguera comunal, mirador) | General | Lee la zona | Zona urbana de ocio con su elemento | `produccion/zonas` (zona sin dominio `social`), `construccion/edificios` (B: colonist-mood §Indirecta) |
| Ir a la taberna (infusiones, caldos; después fermentados) | General | Consume bebida real | Taberna con existencias; ración que fija el jugador como política | `produccion/cocina` (B: cooking §La Taberna, §Mecánica de suministro, §La Taberna sin Alcohol) |
| Eventos sociales (fogata nocturna, fiesta de cosecha, velatorio del árbol, reunión al amanecer) | General, colectiva | Lee infraestructura y excedentes; consume comida y bebida | Hoguera, plaza, excedente, árbol de difunto, vista al horizonte | Este, con `produccion/cocina` y `colonos/ciclo-de-vida` (B: colonist-mood §Eventos Sociales; cooking §Festín de Cosecha) |
| Juegos de niños | General (niños) | Lee el entorno cercano al hogar | Edad | `colonos/ciclo-de-vida` |

Del borrador se conservan (B: colonist-mood §Eventos Sociales): **sin la infraestructura necesaria, el evento no ocurre** (los colonos no improvisan) y el jugador no activa un evento a mano; puede inhibirlo con las condiciones (cerrar el acceso al almacén, reducir la bebida: B: cooking §Festín de Cosecha). Ningún evento interrumpe al jugador para pedirle una decisión (pilar 5, «No cumple»). Los efectos de ánimo y vínculos los define `colonos/animo`.

**V3. Intereses y oficio** (D31; B: colonist-mood §Afinidades posibles, aplazado por D9). El ocio ligado al oficio o la especialidad sale de la **práctica acumulada** de cada colono (las horas por categoría de `colonos/atributos-y-habilidades`): quien más horas tiene en Madera tiende a tallar; en Recolección, a plantar. Las categorías del borrador (`Agricultor`, `Constructor`, `Explorador`, `Artesano`, `Cuidador`, `Investigador`, `Pastor`, `Recolector`) son el punto de partida de los **intereses de ocio**; no son fijos y cambian con la experiencia (B). **Decidido por el usuario (2026-11-28, O10, opción (a)):** salen de la **práctica acumulada por categoría** (atributos) más una tirada por clave al nacer; el oficio se nota en el ocio y cambia con los años. Las preferencias de paseo (regla 12) podrán derivarse de ellos.

**V4. Ocio laboral ampliado.** En el MVP solo hay ocio laboral para los genéricos (trabajo, regla 14), incluidos los constructores sin obras y los porteadores sin acarreo (trabajo, regla 29). **Decidido por el usuario (2026-11-28, O11, opción (a)):** no se extiende a los puestos de **proceso detenido** en el MVP; sí en la visión completa, cuando `produccion/procesos-y-subproductos` publique «detenido» por puesto. En la visión completa, el ocio laboral prefiere actividades del oficio cerca del sitio de trabajo (el leñador talla junto a la caseta), **sin producir** recursos del proceso: si produjera, sería trabajo.

**V5. Ánimo, salud y cultura.**
- **Ánimo.** El ocio es la vía principal de recuperar ánimo en el tiempo libre (D30, D31). Este sistema entrega a ánimo «qué actividad hizo cada colono, cuánto tiempo, dónde y con quién»; ánimo decide el efecto y devuelve la condición (ánimo mínimo para decorar, B: colonist-mood §Condición de activación). **Frontera decidida (2026-11-28, O9, opción (a)):** el ocio es el **marco de todas las actividades de tiempo libre** (cuándo, dónde, cuánto, qué deja), incluidas «buscar un sitio agradable», «cuidar plantas» y «decorar»; ánimo define las condiciones de ánimo y los efectos, y es dueño de los elementos decorativos y su deterioro. El colono Angustiado no tiene ocio activo (B: colonist-mood §Colono Angustiado: «se queda parado»): lo decide ánimo.
- **Salud.** Las actividades físicas (pasear, juegos) pueden aportar a la salud cuando exista `colonos/salud`; el ocio solo declara la actividad física de cada una.
- **Cultura.** No hace falta un sistema de cultura por ahora (Decidido por el usuario, 2026-11-28, O13, opción (a)): los lugares con nombre y las tradiciones se quedan como huella del ocio y de ánimo, y se revisa con `/map-systems` si crecen. Si algún día existe, los objetos y eventos del ocio son su materia prima: lugares con nombre propio (B: colonist-mood §Eventos Sociales, «puede dar nombre especial al lugar»), tradiciones de la colonia.

**V6. Ganar tiempo libre** (D31; necesidades, regla 7 y pregunta 1 resuelta: la jornada se recorta por el final de una franja de trabajo; «el disparador se decide con ánimo y ocio»). **Decidido por el usuario (2026-11-28, O12):** los **edificios** (de trabajadores y de proceso) pueden configurar su jornada laboral (regla 25), y el tiempo libre de cada colono sale de la jornada de su puesto. Eso es la vía de ganar tiempo libre en el MVP: una jornada más corta en un edificio da más ocio general a sus trabajadores. Si además una condición automática (producción cubierta, tecnología) acorta jornadas o desbloquea jornadas nuevas, se decide al especificar `colonos/animo`. El ocio solo lee la jornada resultante: más horas libres son más ocio general, sin regla nueva.

**V7. Huella persistente y deterioro.** Lo que deja el ocio es un elemento del mundo con material real que se deteriora (orgánico en 1–3 estaciones, arcilla en años, piedra y metal permanentes: B: colonist-mood §Deterioro de Decoraciones) y vuelve al suelo o queda como residuo (pilar 3). Dueño de esos elementos (Decidido por el usuario, 2026-11-28, O9, opción (a)): **ánimo**, con el ocio como marco de la actividad que los crea.

### Estados y transiciones
**Colono, respecto al ocio**

| Estado | Condición / qué hace | Pasa a |
|---|---|---|
| Fuera de ocio | Duerme, cubre una necesidad (también el descanso Urgente), trabaja o va a su puesto, descanso agotado, muerto (regla 2) | Decidiendo, al entrar en ocio (regla 8) |
| Decidiendo | Transitorio: dentro del mismo paso en que el colono entra en ocio o pierde el ancla, hace la elección de la regla 10 (siempre sale: regla 8); ningún colono termina un paso en Decidiendo | Tramo (hay destino); Vuelta (no cabe ningún destino), en ese mismo paso |
| Tramo | Anda hacia el destino con el motivo `paseo` | Parada, al llegar; Vuelta, si pierde la zona conectada del destino; Fuera de ocio, por interrupción (regla 14) |
| Parada | Quieto en el destino hasta el paso fijado por F5 | Tramo (nueva elección con destino); Vuelta (sin destino que quepa); Fuera de ocio, por interrupción |
| Vuelta | Anda hacia el ancla | En el ancla, al llegar; Fuera de ocio, por interrupción |
| En el ancla | Fuera, a la puerta de su hogar o de su caseta (o en el campamento), sin paseo, porque no cabe otro tramo, hasta el final de la franja | Fuera de ocio (fin de franja o interrupción) |

Al terminar la franja o al interrumpirse, cualquier estado pasa a Fuera de ocio en ese paso. Al volver a entrar en ocio en la misma franja (tras un servicio), pasa por Decidiendo otra vez, en el paso en que necesidades deja de publicarlo en servicio. Si el ancla deja de existir (regla 7), Tramo, Parada, Vuelta y En el ancla pasan por Decidiendo en ese paso, con el ancla nueva. El estado se guarda (regla 21).

**Contexto del paseo** (para los parámetros): `general_<franja>` (una entrada por cada franja libre o de servicio de cada jornada permitida en `data/`, p. ej. `general_tarde`, `general_velada`), `laboral`, `sin_puesto` y `nino`.

### Interacción con otros sistemas
Este sistema es dueño de la actividad de ocio, su destino y su estado. Nadie más los escribe; el ocio no escribe el estado de nadie.

| Sistema | Entra al ocio | Sale del ocio | Dueño |
|---|---|---|---|
| colonos/necesidades | Horario y franjas (actividad de cada franja); si el colono duerme, atiende o va a atender una necesidad; estados de las necesidades (descanso Urgente); hogar | — (el ocio solo cede) | Necesidades (el día, los niveles, el hogar) |
| colonos/trabajo | Si el colono tiene puesto, si está en ocio y por qué causa; si trabaja o va a su puesto; la zona urbana de su puesto; la jornada de su puesto (regla 25) | — | Trabajo (puestos, ocio laboral, jornada del puesto) |
| construccion/edificios | La jornada configurada de cada edificio de trabajadores y de proceso | — | Edificios (la configuración de su jornada) |
| colonos/transporte | Posición del colono; si ha llegado | Intención de ir (destino, motivo `paseo`, `factor_velocidad_paseo`) con prioridad de ocio | Transporte (el movimiento y las rutas) |
| logistica/caminos | Zona conectada de cada sitio; transitabilidad de los sitios | — | Caminos |
| agua/hidrologia | Agua visible por sitio (rasgo agua, puntos de paseo en la orilla) | — | Hidrología |
| ecologia/vegetacion | Cobertura vegetal por celda (rasgo verde) | — | Vegetación |
| mundo/terraformacion (terreno) | Cota del terreno por sitio (rasgo vista) | — | Terraformación |
| produccion/zonas, construccion/edificios | Edificio de trabajadores de cada zona urbana y su sitio; sitios ocupados por edificios y acopios (no transitables) | — | Zonas, edificios |
| partida/inicio-y-fin | Campamento | — | Inicio y fin |
| colonos/ciclo-de-vida | Etapa de edad (niño); muerte | — | Ciclo de vida |
| partida/tiempo | Paso, hora, día, fases | — | Tiempo |
| interfaz/capas-de-informacion | — | Actividad de ocio y su causa para el panel y la lista | Interfaz |
| colonos/animo (después) | Condición de ánimo por actividad | Actividad hecha, duración, sitio, compañía | Ánimo |
| partida/guardado | — | Estado del ocio por colono (regla 21) | Guardado |

### Requisitos para otros sistemas
Provisionales: cada sistema los confirma al especificarse o, si está aprobado, por `/propagate-design-change` en la sesión principal.

**A `colonos/transporte` (aprobada 2026-11-30; contrato confirmado, su regla 2)**
1. Acepta intenciones de ir con el motivo `ocio` (el paseo; en este documento «motivo `paseo`» es ese mismo motivo) y un factor de velocidad (`factor_velocidad_paseo`). Cuando un colono tiene a la vez intenciones de varios motivos, gana la de mayor prioridad: necesidades > trabajo > ocio (regla 5); la intención de ocio se descarta sin efecto si llega otra en el mismo paso. Publica la posición del colono y su llegada. Los destinos de los tramos están a como mucho `radio_max_m` del centro de elección (regla 10.1), así que sus rutas son de alcance acotado (la de la vuelta al ancla puede ser más larga; → ADR de rutas). Los tramos del ocio general de un adulto llevan además un tope de distancia (regla 10); sin ruta dentro de él, transporte publica el destino como inalcanzable. Qué pasa con una ruta real mucho más larga que la estimada (un meandro, un vado) es la `[PREGUNTA 15]`; cómo se absorbe el pico de rutas al entrar muchos en ocio a la vez, la `[PREGUNTA 14]`.
2. Si durante un tramo el destino deja de ser alcanzable, lo publica para que el ocio pase a la vuelta (regla 14).

**A `colonos/necesidades` (aprobada; cambio por `/propagate-design-change`)**
3. Regla 5 («Libre: en el MVP, el colono está en su hogar») y regla 28.5 (tabla de destinos): en las franjas `libre` y en las de servicio sin nada que atender, el destino del colono lo decide `colonos/ocio` (paseo o ancla) en lugar de «en su hogar»; en la fila Trabajo, «un genérico en ocio […] está en su hogar» pasa a «lo decide `colonos/ocio` (ocio laboral: paseo alrededor de su edificio de trabajadores)». Regla 8 («En el MVP no tiene más efecto que mantener al colono en casa») pasa a «en el MVP, el colono pasea (`colonos/ocio`)». Requisitos visuales: «un genérico en ocio se ve en su casa a media mañana» pasa a «se ve paseando junto a su caseta». Mientras el colono está en ocio, necesidades **no emite** destino por actividad para él (si lo emitiera, su intención ganaría siempre a la del ocio por la prioridad del requisito 1); vuelve a emitirlo en cuanto decide un servicio, dormir o una urgencia. Ninguna regla de niveles cambia: el paseo no modifica el desgaste.
4. Que necesidades publique en cada paso, como estado legible por el ocio, si el colono duerme, atiende o va a atender una necesidad (ya lo publica para trabajo: su tabla de interacción), y que trate el **descanso Urgente o peor** como una necesidad que cubrir en el hogar (O7/O8: el colono cansado va a descansar; el ocio no le deja pasear).
13. **Jornada por edificio** (O12; la otra sesión, en modo admin, ya cambia estas reglas: este documento se refiere a ella y no la repite). Necesidades y `partida/tiempo` deben admitir que el horario de un colono dependa de la **jornada de su puesto** (franjas `trabajo` distintas por colono, fijadas al empezar el día) y que el resto del día sea tiempo libre; el ocio lee las franjas del colono, no un horario único. Contrato provisional: la jornada del día de cada colono se publica desde el primer paso del día.

**A `colonos/trabajo` (borrador; otra sesión lo ajusta: propuesta)**
5. La pregunta 13 de trabajo (dónde está un colono en ocio): pasa a «lo decide `colonos/ocio`: pasea alrededor de su edificio de trabajadores (o del campamento)». La pregunta 14 de trabajo (si un genérico en ocio cambia de puesto): **no**, por decisión del usuario del 2026-11-28 (Q6); la regla 11 debe excluir a los genéricos en ocio de los cambios voluntarios. Caso 26: «no suma horas ni práctica; conserva el puesto; come en el edificio de trabajadores; **pasea**». Requisitos visuales: un colono sin puesto **pasea** como ocio general (O2). **Aplicado** en `colonos/trabajo` el 2026-11-28 (reglas 14 y 35).
6. Publicar en cada paso, como estado, si el colono está en ocio laboral y su causa (ya en regla 17), si va a su puesto o está en él y **la jornada de su puesto** (regla 35 de trabajo).

**A `colonos/animo` (sin especificación)**
7. Recibir del ocio la actividad hecha, su duración, el sitio y la compañía, y definir sus efectos; publicar las condiciones de ánimo de las actividades. La frontera está decidida (O9, opción (a)): el ocio es el marco; ánimo es dueño de los elementos decorativos y su deterioro (cambia el README de los dos: la principal). En el MVP el paseo no tiene efecto de ánimo.

**A `logistica/caminos` (aprobada; solo lectura)**
8. Publicar, para cualquier sitio, su zona conectada (la de la regla 8, que ya calcula por evento) de forma que se pueda consultar en O(1). No cambia ninguna regla de caminos.

**A `ecologia/vegetacion` (aprobada; solo lectura)**
9. La cobertura vegetal por celda que ya publica cada día (su «Qué publica») se agrega a la celda de paseo como media. No cambia nada de vegetación.

**A `interfaz/capas-de-informacion` y `interfaz/camara-y-controles`**
10. Los datos de «Requisitos de interfaz».

**A `produccion/cocina`, `construccion/edificios`, `produccion/zonas` (visión completa)**
11. Taberna como lugar de ocio con existencias de bebida (B: cooking §La Taberna); edificios y elementos de ocio (hoguera comunal, plaza, mirador, bancos); zonas urbanas sin dominio `social` como zonas de ocio. Cada uno declara en sus datos qué actividades de ocio habilita.
14. **`construccion/edificios`:** cada edificio de trabajadores y de proceso declara su **jornada configurable** (una de las permitidas en `data/`; por defecto, la de la colonia) y la publica a trabajo (O12).

**A `colonos/ciclo-de-vida` (borrador)**
12. Publicar la etapa de cada colono (para el contexto `nino`, regla 3).

## Fórmulas

### F1. Atractivo de una celda de paseo para un colono

`A(c, g) = a_base + Σ_r ( w_r × p(c, r) × f_r(g) )`, con r ∈ {agua, verde, vista}

y los rasgos de la celda g (regla 11), calculados en la fase 3:
- `f_agua(g)` = 1 si algún sitio de g o de sus 8 celdas vecinas tiene agua visible (profundidad ≥ `profundidad_visible_min_m` de hidrología); 0 si no.
- `f_verde(g)` = media de la cobertura vegetal de los sitios de g (0–1, de vegetación).
- `f_vista(g)` = `clamp((z̄(g) − z̄(anillo de g)) / desnivel_vista_ref_m, 0, 1)`, donde `z̄(g)` es la cota media del terreno de g y `z̄(anillo de g)` la de las celdas a distancia de Chebyshev ≤ `radio_vista_celdas` de g, sin g. Fuera del mapa no cuenta.

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| a_base | real | 0,1–5 | — | data/ | Atractivo de cualquier celda transitable: evita que un sitio sin rasgos sea imposible |
| w_agua, w_verde, w_vista | real | 0–5 | — | data/ | Peso de cada rasgo para toda la colonia |
| p(c, r) | real | `preferencia_min`–`preferencia_max` | — | calculado (regla 12, F3) | Preferencia del colono c por el rasgo r |
| f_agua, f_verde, f_vista | real | 0–1 | — | calculado (fase 3) | Rasgos de la celda |
| desnivel_vista_ref_m | real | 1–50 | m | data/ | Desnivel a partir del cual una celda es «un mirador» del todo |
| radio_vista_celdas | entero | 1–5 | celdas | data/ | Anillo con el que se compara la cota |

**Rango de salida:** de `a_base` (celda sin rasgos) a `a_base + preferencia_max × (w_agua + w_verde + w_vista)`. Con los valores propuestos, de 1 a 1 + 1,75 × 4,5 = 8,875.

**Ejemplo.** Colono c con p(agua) = 1,5, p(verde) = 0,5, p(vista) = 1,0; valores propuestos (a_base 1, w_agua 2, w_verde 1,5, w_vista 1).
- Celda g1, en la orilla: agua 1, verde 0,4, vista 0 → A = 1 + 2 × 1,5 × 1 + 1,5 × 0,5 × 0,4 + 0 = 1 + 3 + 0,3 = **4,3**.
- Celda g2, loma con matorral: agua 0, verde 0,8, vista 0,5 → A = 1 + 0 + 0,6 + 1 × 1 × 0,5 = **2,1**.
- Celda g3, erial llano: todo 0 → A = **1**.
- `f_vista` de una celda 6 m más alta que su anillo, con `desnivel_vista_ref_m` = 12: 6 / 12 = 0,5; 15 m más alta: 1 (acotado).

### F2. Peso de un candidato

`W(c, g) = A(c, g) × f_novedad(c, g) × f_concurrencia(g)`

- `f_novedad(c, g)` = `factor_repetido` si g está entre los últimos `memoria_destinos` destinos de c; 1 si no.
- `f_concurrencia(g)` = `1 / (1 + n(g) / aforo_suave_paseo)`, con `n(g)` = paseantes cuyo destino es g al empezar el paso (regla 18).

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| A(c, g) | real | F1 | — | F1 | Atractivo |
| factor_repetido | real | 0–1 | — | data/ | Cuánto se evita repetir un destino reciente (1: nada) |
| memoria_destinos | entero | 0–10 | destinos | data/ | Cuántos destinos recuerda cada colono (0: sin memoria) |
| n(g) | entero | ≥ 0 | colonos | calculado | Paseantes con destino g al empezar el paso |
| aforo_suave_paseo | real | 0,5–20 | colonos | data/ | Con este número de paseantes, el peso baja a la mitad |

**Rango de salida:** (0, A]. Nunca es 0 con `factor_repetido` > 0: un sitio concurrido o repetido sigue siendo posible, solo menos probable. Con `factor_repetido` = 0, un destino reciente queda excluido.

**Ejemplo** (sigue F1, `factor_repetido` 0,3, `aforo_suave_paseo` 3). g1 tiene 3 paseantes con destino → f = 1 / (1 + 1) = 0,5 → W1 = 4,3 × 0,5 = **2,15**. g2 fue uno de los últimos destinos de c → W2 = 2,1 × 0,3 = **0,63**. g3 → W3 = **1**. Suma 3,78.

### F3. Tiradas por clave, candidatos y sorteo

`u(clave) = H(semilla, id_colono, paso, proposito, j) ∈ [0, 1)`

H es la función de azar por clave del ADR (Pendiente de arquitectura 1): mismo valor para la misma clave, sin estado. `paso` es el número de paso de la partida en que se decide (regla 17: como mucho una decisión por colono y paso); `j`, el índice dentro de la decisión. Las preferencias usan otra clave sin paso (abajo). El ángulo, la raíz y las sumas de pesos deben dar el mismo resultado en cualquier equipo (`partida/tiempo`, regla 11): el ADR del tipo numérico (Pendiente de arquitectura 7) puede sustituir el seno, el coseno y la raíz por una forma exacta equivalente (por ejemplo, tablas o enteros) siempre que la distribución sea la de esta fórmula (CA-20).

**Candidatos del ocio general de un adulto** (R25, R28, R29, R32): sin tiradas. Son los `leisure_nearest_candidates` puntos de paseo más cercanos al `centro` (el centro de elección de la regla 10.1) con `r_min ≤ d(centro, punto) ≤ r_max`, en la zona conectada del colono, sin el punto donde está ni el último rechazado; orden: (distancia, índice del sitio), que es también el índice j del sorteo. Se buscan en el índice por trozo (ADR-0015 D1). Los que no caben (F4) se descartan sin reemplazo.

**Candidato j del ocio laboral y de los niños** (j = 0 … `candidatos_por_eleccion` − 1), con propósito `candidato`:
- ángulo `θ_j = 2π × u(…, candidato, 2j)`;
- distancia `r_j = sqrt(r_min² + u(…, candidato, 2j+1) × (r_max² − r_min²))` (uniforme en el área del anillo);
- punto `centro + r_j × (cos θ_j, sin θ_j)`, con `centro` = el centro de elección de la regla 10.1 → su celda de paseo → su punto de paseo. Un punto fuera del mapa se descarta.

**Sorteo** entre los K candidatos que quedan, en orden de j (con su peso W_j de F2), con propósito `sorteo`: se elige el primer k con `Σ_{i≤k} W_i > u(…, sorteo, 0) × Σ_i W_i`.

**Preferencia** (regla 12): `p(c, r) = preferencia_min + u(semilla, id_colono, r, preferencia_paseo) × (preferencia_max − preferencia_min)`.

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| r_min, r_max | real | 0–2.000, r_min < r_max | m | data/ (`radio_min_m`, `radio_max_m` por contexto) | Distancia aceptable al centro de elección. En el ocio general de un adulto, `r_max` es solo un tope (R32); en laboral y niños, el anillo de las tiradas. Valores iniciales propuestos |
| leisure_nearest_candidates | entero | 1–16 | — | data/ | Puntos más cercanos entre los que sortea un adulto en ocio general (R32: 4) |
| candidatos_por_eleccion | entero | 1–16 | — | data/ | Tiradas por decisión en el ocio laboral y de los niños (coste y variedad) |
| preferencia_min, preferencia_max | real | 0–3, min ≤ max | — | data/ | Rango de las preferencias |

**Ejemplo del sorteo** (sigue F2, candidatos en orden g1, g2, g3): intervalos [0; 0,5688), [0,5688; 0,7354), [0,7354; 1). Con u = 0,60 → 0,60 × 3,78 = 2,268; acumulados 2,15 (no supera), 2,78 (supera) → **g2**. Con u = 0,10 → g1; con u = 0,90 → g3.

**Ejemplo de candidato por tirada:** ancla en (1.000, 1.000) m, contexto `laboral` (r_min 20, r_max 150), u(2j) = 0,25, u(2j+1) = 0,5 → θ = π/2, r = sqrt(400 + 0,5 × (22.500 − 400)) = sqrt(11.450) = 107,00 m → punto (1.000; 1.107,00). Con `lado_celda_paseo_m` = 32, su celda es la (31, 34).

**Ejemplo de candidatos cercanos:** un adulto en `general_tarde` (30–250 m) con puntos de paseo a 12, 33, 45, 51, 64 y 70 m de su centro, parado en el de 45 m: los candidatos son los de 33, 51, 64 y 70 m (el de 12 m queda por debajo de `radio_min_m` y el de 45 m es donde está).

**Ejemplo de preferencia:** con preferencia_min 0,25, preferencia_max 1,75 y u = 0,8333 → p = 0,25 + 0,8333 × 1,5 = 1,5.

### F4. ¿Cabe un tramo?

Un candidato g cabe si:

`t_ida(g) + parada_min_h + t_vuelta(g) + margen_vuelta_h ≤ t_restante`

- `t_ida(g) = d(posición, g) × factor_rodeo_estimado / v_paseo / 3.600`
- `t_vuelta(g) = d(g, ancla) × factor_rodeo_estimado / v_paseo / 3.600`
- `v_paseo = velocidad_base_m_s × factor_velocidad_paseo`
- `t_restante` = horas desde el inicio del paso hasta el final de la franja de ocio vigente **de la jornada del colono** (regla 25; en ocio laboral, hasta el final de su franja `trabajo`).

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| d(a, b) | real | ≥ 0 | m | calculado | Distancia en línea recta entre centros de sitio |
| factor_rodeo_estimado | real | 1–3 | — | data/ | Cuánto más larga que la recta se estima la ruta |
| velocidad_base_m_s | real | 0,5–2 | m/s | data/ (de `colonos/transporte`, que es su dueño; C-A3) | Velocidad a pie de un colono medio en llano sin camino |
| factor_velocidad_paseo | real | 0,3–1 | — | data/ | Cuánto más despacio anda un paseante |
| parada_min_h | real | 0–2 | h | data/ | Parada mínima |
| margen_vuelta_h | real | 0–1 | h | data/ | Holgura para no llegar tarde a lo siguiente |
| t_restante | real | ≥ 0 | h | calculado | Lo que queda de franja |

Es una **estimación** barata y determinista, no la ruta real (la ruta es de transporte). Si se queda corta, el colono llega algo tarde a lo siguiente, y esa franja ya lo resuelve (necesidades, regla 28.1, y caso límite 9); el margen lo hace raro.

**Ejemplo** (valores propuestos: v_paseo = 1,2 × 0,75 = 0,9 m/s; rodeo 1,4; parada mínima 0,1 h; margen 0,25 h). Franja `tarde`, termina a las 19:00. Destino a 200 m del colono y a 180 m del ancla: t_ida = 200 × 1,4 / 0,9 / 3.600 = 0,0864 h; t_vuelta = 180 × 1,4 / 0,9 / 3.600 = 0,0778 h; total 0,0864 + 0,1 + 0,0778 + 0,25 = **0,5142 h**.
- A las 18:10 (t_restante 0,8333 h) → cabe.
- A las 18:30 (t_restante 0,5 h) → no cabe. Si ningún otro candidato cabe, vuelta.

### F5. Duración de una parada

`parada_h = parada_min_h + u(…, parada, 0) × (parada_max_h − parada_min_h)`, redondeada **hacia abajo** a pasos enteros, con un mínimo de 1 paso; y recortada para que la parada no pase de `t_restante − t_vuelta − margen_vuelta_h` (si eso da menos de 1 paso, la parada es de 1 paso).

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| parada_min_h, parada_max_h | real | 0–2, min ≤ max | h | data/ | Rango de la parada |
| paso_mundo_s | real | ADR | s | `partida/tiempo` | Para redondear a pasos |

**Ejemplo** (0,1 a 0,5 h, pasos de 60 s): u = 0,5 → 0,3 h = 18 min = **18 pasos**. u = 0,99 → 0,496 h = 29,76 min → **29 pasos**. u = 0 → 6 pasos.

### F6. ¿Sale a pasear? (eliminada)

Decidido por el usuario (2026-11-28, O8): **en ocio siempre se sale**. No hay probabilidad por contexto ni tiempo mínimo: F6 desaparece y el colono pasa directamente a la primera elección de la regla 10. Lo único que se mantiene de la antigua condición es que un colono con una **necesidad que cubrir** (incluido el descanso Urgente o peor, necesidades, regla 3) **no está en ocio** (regla 2): no hay «no sale», sino «no está en ocio». Si no cabe ningún tramo (F4), el colono hace la vuelta y espera fuera, junto al ancla.

**Ejemplo:** a las 18:50 en la `tarde` (t_restante 0,1667 h): ningún tramo cabe (F4: parada mínima y margen ya superan lo que queda) → Vuelta al ancla y espera fuera hasta las 19:00. Con el descanso en 30 (Urgente, `umbral_urgente` 30) a las 17:00 → no está en ocio: va a su hogar a descansar; no se hace ninguna tirada.

**Calibración de partida.** Con los valores propuestos, en una tarde de 2 h todos los colonos en ocio salen y hacen unas 3 o 4 paradas (tramos de 2–5 min a 0,9 m/s y paradas de 6–30 min) y vuelven a su puerta hacia las 18:40; en la velada de 2 h, con radio menor, unos paseos cortos cerca de casa. Con 12 colonos, los 12 salen (salvo los que cubren una necesidad). Son objetivos de sensación, a revisar con una captura a 1x (pruebas).

## Casos límite
1. **Ningún candidato válido** (todo agua, roca o fuera de la zona conectada; ancla en una isla pequeña): vuelta al ancla, o se queda en ella si ya está allí. No vaga ni se queda parado en mitad del campo.
2. **El colono ya está en el ancla y no cabe ningún tramo:** pasa a En el ancla sin moverse.
3. **Todos los candidatos caen en la misma celda:** cuenta una vez (regla 10.2); si es la del colono, se descarta y hay vuelta.
4. **El destino se vuelve intransitable a mitad de tramo** (el agua sube y lo corta): transporte lo publica (requisito 2) y el colono pasa a la vuelta. Si tampoco llega al ancla, es la isla de caminos (regla 8), con su aviso de estado; el ocio no añade aviso.
5. **El punto de paseo de una celda se inunda durante el día:** el rasgo no cambia hasta la fase 3 siguiente, pero transporte no deja pisar el sitio intransitable; si el destino ya no es alcanzable, caso 4. Si el agua es poca (vadeable), el colono llega más despacio (caminos, `factor_vado`).
6. **Una charca se seca a media tarde:** los paseantes que iban siguen yendo (el destino es un sitio, no el agua) y se paran en una orilla seca; al día siguiente la celda pierde el rasgo agua. El mundo sorprende y el colono también.
7. **Servicio a mitad de paseo:** el paseo termina en ese paso; el colono va a la fuente desde donde está (necesidades, regla 12). Al terminar, si la franja sigue siendo de ocio, vuelve a decidir (regla 14) desde la fuente: a veces sigue paseando por la orilla donde ha bebido.
8. **El genérico recupera trabajo a mitad de paseo** (el jugador asigna una zona de explotación; recuento de la franja): trabajo emite la intención de ir al sitio y el paseo termina en ese paso (regla 14). La intención de ocio de ese paso, si la hubiera, la descarta transporte (requisito 1).
9. **La franja termina con el colono lejos** (la estimación de F4 se quedó corta): el ocio termina; la franja siguiente lo lleva a la fuente o a dormir desde donde está. Llega más tarde y duerme algo menos (necesidades, caso 6). No hay penalización propia.
10. **Ancla sin edificio de trabajadores** (un genérico cuya zona urbana perdió su caseta): sin aforo no hay puesto (trabajo, regla 25), así que deja de ser genérico en ocio y pasa a sin puesto; su ancla pasa a ser el hogar en la decisión siguiente y su contexto, `sin_puesto` (regla 3).
11. **Colono sin hogar** (al raso): su ancla es el campamento (necesidades, regla 16).
12. **Muchos colonos con el mismo ancla** (todos en el campamento al empezar): en la primera elección, como eligen en el mismo paso, los reparten las preferencias (F1) y el sorteo, no la concurrencia (regla 18: no se ven entre sí); desde las elecciones siguientes también la concurrencia (F2). Sin rasgos en ninguna celda (erial uniforme), los pesos son casi iguales y el reparto es el de las tiradas: un pueblo que se dispersa, no una fila. Los adultos en ocio general con el mismo centro de elección se reparten solo entre sus `leisure_nearest_candidates` puntos más cercanos (R32).
13. **Un solo colono en el mapa:** pasea igual y su concurrencia es siempre 1. Su propio destino vigente no le afecta: al acabar una parada es el punto donde está, que se descarta (regla 10.2).
14. **El colono muere a mitad de paseo:** su estado de ocio se congela y deja de contar en la concurrencia desde el paso siguiente.
15. **Mapa con radio mayor que el mapa** (centro de elección junto al borde): los candidatos fuera del mapa se descartan; quedan menos candidatos por decisión, nunca más.
16. **Un contexto con `radio_max_m` que no deja candidatos válidos** (todo agua o roca alrededor del centro de elección): la vuelta y la espera fuera, junto al ancla (casos 1 y 2). Con la decisión O8 ya no existe un contexto «en el que nadie pasea»: en ocio se sale siempre.
17. **`candidatos_por_eleccion` o `leisure_nearest_candidates` = 1:** cada tramo va al único candidato si es válido; si no, vuelta. Paseos más cortos y menos variados; sigue siendo determinista.
18. **Velocidades y pausas:** pausar a mitad de parada, cambiar de 1x a 50x y volver no cambia ni destinos ni duraciones (regla 20): todo se cuenta en pasos.
19. **Cargar una partida a mitad de paseo:** el estado guardado (regla 21) y las celdas recalculadas antes del primer paso dan el mismo hash que sin guardar.
20. **Un mod añade un rasgo o una actividad:** las tiradas por clave de los rasgos existentes no cambian (la clave lleva el ID del rasgo), así que las preferencias de agua, verde y vista de cada colono se mantienen.
21. **Estrategias degeneradas:** el paseo no da nada medible (regla 15), así que no hay forma de explotarlo. Poner las casas o los puestos junto al río hace los paseos más cortos y bonitos, no más productivos. Un aforo enorme sin zonas de explotación llena el pueblo de paseantes en horas de trabajo: es la señal de que sobra aforo (trabajo, caso de aforo grande «por si acaso»).
22. **Partidas largas:** la memoria de destinos está acotada (`memoria_destinos`), no hay contador de decisiones (la clave usa el paso: regla 17) y las celdas se recalculan: no hay crecimiento de estado.
23. **Una zona urbana o un edificio cambia su jornada** (regla 25): rige desde el primer paso del día siguiente. A mitad de día, sus colonos conservan la jornada que fijaron a las 00:00; no se corta un paseo ni una franja de trabajo por el cambio.
24. **Dos colonos de la misma casa con jornadas distintas** (uno en una caseta de jornada corta y otro en un taller de jornada larga): sus franjas de ocio no coinciden; cada uno pasea cuando le toca, con su ancla (el hogar compartido) y la concurrencia de F2 (regla 18) sin tratamiento especial.
25. **El colono pierde el puesto a mitad de día** (cambio forzado): conserva la jornada de su día hasta las 00:00; desde entonces, la del nuevo puesto o la de la colonia si no tiene. Si cambia de puesto **a las 00:00**, estrena la del puesto nuevo ese mismo día (J3).
26. **Preferencias visibles y semilla:** dos partidas con la misma semilla muestran las mismas preferencias en la ficha del mismo colono; que sean visibles no las cambia ni las guarda (regla 12).
27. **Jornada sin tiempo libre** (una que, con el trabajo recortado por el final para respetar sueño y comidas, no deja franjas `libre`): el colono no tiene ocio general ni paseo; el servicio y el sueño mandan (regla 5). No es un fallo ni genera aviso: es lo que eligió el jugador (decisión del usuario, 2026-11-29: manda necesidades, el trabajo se recorta).
28. **Turno de noche** (J2, p. ej. 22:00–06:00): su tiempo libre cae de día; el colono pasea con el contexto de la franja `libre` que le toque, con la luz del día; el pico de entrada en ocio (regla 19) se reparte en el reloj entre jornadas distintas. `[PREGUNTA: aplicada la recomendada]` no se crea un contexto «de noche».
29. **Tope de ruta** (O15): una ruta de paseo cuyo tiempo pasa de `factor_ruta_max_paseo` veces la estimación de F4 es inalcanzable para el paseo; el ocio descarta ese destino y elige otro en el paso siguiente (o vuelta). El paseo nunca manda a nadie lejos.

## Dependencias

**De qué depende**

| Subsistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| colonos/necesidades | Fuerte | Horario y jornada del colono, actividad del colono, servicio en curso, estado del descanso, hogar | Aprobada. Necesita el cambio del requisito 3 (destino en `libre` y en ocio laboral) y el 13 (jornada por edificio, que cambia otra sesión en modo admin) |
| colonos/trabajo | Fuerte | Puesto, ocio laboral y su causa, ir al puesto, zona urbana del puesto, jornada del puesto | Aprobada (reglas 14 y 35) |
| colonos/transporte | Fuerte | Intención de ir con motivo y prioridad; posición; llegada; destino inalcanzable | Aprobada (2026-11-30). Contrato confirmado (requisitos 1 y 2; reglas 2, 6 y 7 de transporte: prioridad, llegada y destino inalcanzable) |
| logistica/caminos | Fuerte | Zona conectada de un sitio; transitabilidad; `velocidad_base_m_s` | Aprobada; solo lectura (requisito 8) |
| partida/tiempo | Fuerte | Paso, hora, día, fases | Aprobada |
| agua/hidrologia | Débil | Agua visible por sitio | Aprobada; solo lectura |
| ecologia/vegetacion | Débil | Cobertura por celda | Aprobada; solo lectura (requisito 9) |
| mundo/terraformacion | Débil | Cota del terreno por sitio | Aprobada; solo lectura |
| produccion/zonas, construccion/edificios | Débil (jornada: fuerte) | Edificio de trabajadores de cada zona urbana; sitios ocupados; jornada configurada de cada edificio (requisito 14) | Zonas y edificios aprobadas |
| partida/inicio-y-fin | Débil | Campamento | Aprobada (el campamento ya es contrato de necesidades) |
| colonos/ciclo-de-vida | Débil | Etapa de edad | Aprobada |

**Qué depende de él**

| Subsistema | Tipo | Qué usa | Lo lista |
|---|---|---|---|
| colonos/animo | Fuerte (visión completa) | Actividad de ocio hecha, duración, sitio, compañía | Sin especificación |
| interfaz/capas-de-informacion | Débil | Actividad y causa para el panel y la lista | Sin especificación |
| partida/guardado | Fuerte | Estado del ocio por colono | Sin especificación |
| produccion/cocina, construccion/edificios, produccion/zonas | Débil (visión completa) | Actividades que habilitan sus lugares | Cocina sin especificación |

**Discrepancia con el mapa de sistemas.** El mapa (fila 39) pone ocio en `Alpha` con dependencias «necesidades, ánimo, edificios, cocina». Por la decisión del usuario del 2026-11-28 el **paseo** entra en el **MVP** y no depende de ánimo ni de cocina; sí depende de trabajo, transporte y caminos. Es propuesta para la principal (`/map-systems`).

## Parámetros (van a data/)
**Validación al arrancar.** Un valor fuera de rango se rechaza, sin recortarlo, con un mensaje que nombra el parámetro y el contexto. Además:
- hay una entrada de contexto por cada franja `libre` y `servicio` de **cada jornada permitida** (la por defecto y las que un edificio puede elegir: `general_<id de franja>`), y `laboral`, `sin_puesto` y `nino`;
- en cada contexto, `radio_min_m` < `radio_max_m`; `parada_min_h` ≤ `parada_max_h`; `preferencia_min` ≤ `preferencia_max`; los umbrales de texto de las preferencias (bajo/medio/alto) están ordenados y dentro de [`preferencia_min`, `preferencia_max`];
- el catálogo de actividades contiene `pasear` y está marcada como actividad por defecto;
- `lado_celda_paseo_m` es múltiplo del lado de sitio del mapa (→ ADR de la rejilla);
- `leisure_nearest_candidates` entero de 1 a 16 (R32) y `leisure_retries_max` entero ≥ 0.

**Contenido**

| Definición | Campos | Valor inicial propuesto |
|---|---|---|
| `actividades_ocio` | `id`, `clases` (general, laboral), `por_defecto` | Solo `pasear` (ambas clases, por defecto) |
| `contextos_paseo` | `id`, `radio_min_m`, `radio_max_m` | Tabla de abajo |
| `rasgos_paseo` | `id`, `peso` | `agua` 2, `verde` 1,5, `vista` 1 |
| `niveles_preferencia` | `bajo_hasta`, `medio_hasta` (para el texto de la ficha) | Los tercios del rango: 0,75 y 1,25 |

La **jornada por defecto** (09:00–18:30) y el tope de jornada `jornada_max_h` (D-B1) no son de este sistema: son de `colonos/necesidades` y `partida/tiempo` y de `colonos/trabajo` (regla 35). El ocio solo exige un contexto por cada franja libre y de servicio que declaren. Parámetros de `data/` (O14, O15): `rutas_max_por_paso` (tope de rutas por paso que calcula transporte; propio de `colonos/transporte`, regla 15, que lo posee; antes `rutas_por_paso_max`) y `factor_ruta_max_paseo` (propuesta: 2, veces la estimación de F4).

**Contextos (P).** Ya no hay probabilidad de salir (O8): solo radios. Desde R25 (2026-12-07) los radios se miden desde el centro de elección (regla 10.1) y, en el ocio general de un adulto, `radio_max_m` es solo un **tope** (R32). **Son valores iniciales propuestos**: SP-6d no distingue en coste entre topes de 100, 200 y 400 m.

| Contexto | `radio_min_m` | `radio_max_m` | Por qué |
|---|---|---|---|
| `general_tarde` | 30 | 250 | La tarde larga y con luz: el paseo bueno del día |
| `general_velada` | 15 | 80 | Oscurece y hace frío: paseo corto junto a casa |
| `general_manana`, `general_mediodia`, `general_cena` (franjas de servicio sin nada que atender: O1 (a)) | 15 | 100 | Ratos sueltos entre servicios |
| `laboral` | 20 | 150 | Junto a la caseta, a la vista (señal en el mundo) |
| `sin_puesto` | 20 | 200 | Como la tarde, algo menos |
| `nino` | 5 | 60 | Cerca de casa |

**Valores**

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `lado_celda_paseo_m` | 32 | 8–128 | Destinos toscos, todos al mismo punto de la celda | Coste de la fase 3 alto; puntos muy juntos | F1, F3; coste |
| `leisure_nearest_candidates` (R32) | 4 | 1–16 (medidos 1, 4 y 16; con 16 el arranque del ocio pasa de 8 ms por paso) | Tramos más largos y pico de rutas más caro | Con 1, el colono va y viene entre dos puntos | F2, F3; coste de rutas |
| `leisure_retries_max` | 2 | 0–5 | Varias búsquedas de ruta seguidas sin salida | Vuelta al primer rechazo | Regla 10; tope de ruta |
| `candidatos_por_eleccion` (laboral y niños) | 6 | 1–16 | Coste por decisión; todos acaban en el mejor sitio | Paseos al azar, sin leer el mundo | F2, F3 |
| `a_base` | 1 | 0,1–5 | El mundo no influye | Solo se va a sitios con rasgos | F1 |
| `peso` de `agua` / `verde` / `vista` | 2 / 1,5 / 1 | 0–5 | Todos al río | El rasgo no se nota | F1 |
| `preferencia_min` / `preferencia_max` | 0,25 / 1,75 | 0–3 | Colonos extremos (nunca al agua) | Todos pasean igual | F1, F3 |
| `desnivel_vista_ref_m` | 12 | 1–50 | Ninguna loma cuenta como mirador | Cualquier bulto es un mirador | F1 |
| `radio_vista_celdas` | 2 | 1–5 | Solo cuentan los grandes relieves | Ruido del terreno | F1 |
| `memoria_destinos` | 4 | 0–10 | Paseos que evitan todo lo conocido | Repetición del mismo sitio | F2 |
| `factor_repetido` | 0,3 | 0–1 | Sin variedad (1 = no evita nada) | Nunca repite (0 = excluye) | F2 |
| `aforo_suave_paseo` | 3 | 0,5–20 | Todos se juntan en el mejor sitio | Nadie coincide (no hay corrillos) | F2 |
| `factor_velocidad_paseo` | 0,75 | 0,3–1 | No se distingue del andar al trabajo | Paseos lentísimos | F4; transporte |
| `factor_rodeo_estimado` | 1,4 | 1–3 | Paseos que vuelven muy pronto | Llegan tarde a cenar o a dormir | F4 |
| `parada_min_h` / `parada_max_h` | 0,1 / 0,5 | 0–2 | Un solo destino por tarde | Nerviosismo: andar sin pararse | F4, F5 |
| `margen_vuelta_h` | 0,25 | 0–1 | Vuelven a casa demasiado pronto | Llegan tarde a lo siguiente | F4 |

`velocidad_base_m_s` no es de este sistema: es de `colonos/transporte` (1,2 m/s; antes provisional de `logistica/caminos`). F4 estima el tiempo con la velocidad de un colono medio (f_vel = 1) y el paseo pasa `factor_velocidad_paseo` a transporte como `f_intencion` (su F1). `[PREGUNTA]` ¿La estimación de F4 debe incluir también la Velocidad efectiva del propio colono (`f_vel`), de modo que un colono lento calcule tramos más cortos? Lo decide el usuario (C-A3); mientras tanto F4 usa el colono medio (ver «Preguntas abiertas», 16).

**Para los modders:** los contextos, los rasgos con sus pesos y el catálogo son datos. Un mod que añada un rasgo de paseo necesita además que el sistema sepa calcularlo (comportamiento; → ADR de mods).

## Requisitos visuales y sonoros
- **El paseo se distingue del trabajo y del servicio** (principio transversal): el paseante anda más despacio (`factor_velocidad_paseo`) y con un andar relajado; en la parada se queda quieto mirando hacia lo que atrae a la celda (hacia el agua si tiene el rasgo agua; hacia fuera de la loma si tiene vista), sin animación de trabajo. En greybox basta con la velocidad y la orientación en la parada (lo fija el art-director).
- **El ocio laboral se ve:** genéricos paseando junto a su caseta en horas de trabajo, cuando el resto de la colonia trabaja. Es la señal en el mundo del aviso de explotación agotada o sin zona (trabajo, regla 24). No lleva icono propio.
- **El ritmo del día:** la tarde con paseos largos hacia el agua y las lomas; la velada con paseos cortos junto a las casas y el resplandor del fuego (necesidades, regla 15).
- **Costumbres visibles:** sin marcas ni iconos; la costumbre es que el mismo colono acabe a menudo en los mismos sitios.
- **Sin marcas en el suelo:** el ocio no dibuja destinos, rutas ni celdas (las marcas son de la obra, no del mundo).
- **Sonido (P, sin especificar):** voces suaves y pasos sobre el camino cerca de la cámara; nunca un indicador único. Lo fija el sound-designer.

## Requisitos de interfaz
Todo es consulta; el jugador no tiene acciones en este sistema. Textos con claves de traducción y plurales.
- **Panel del colono** (`interfaz/capas-de-informacion`): la actividad en texto, «Paseando», «De paseo, parado» o «Esperando a la puerta (tiempo libre)»; en ocio laboral, «Paseando (sin trabajo: sin zona de explotación)» o «(sin trabajo: explotación agotada)», con la causa de trabajo (regla 17). Nada del destino elegido ni de cuánto durará.
- **Lista de colonos:** el valor «en ocio» ya previsto por trabajo; filtrable. El ocio general no tiene columna propia.
- **Resumen de la colonia:** nada nuevo en el MVP.
- **Ficha del colono: preferencias de paseo visibles** (regla 12; O6): tres líneas de texto, «Agua: alta», «Verde: media», «Vista: baja» (nivel por los umbrales de `niveles_preferencia`; nunca solo color ni barra sin texto). Es un rasgo fijo del colono, no un aviso ni una predicción: no dice adónde irá hoy. La costumbre se sigue pudiendo descubrir mirando, y la ficha la confirma.
- **Ficha del colono: jornada** (regla 25): la jornada de su puesto (sus horas de trabajo y su tiempo libre) en texto. La configuración de la jornada de un edificio es del panel del edificio (`construccion/edificios` e interfaz).

📌 Interfaz: el ux-designer incorpora estos textos en `interfaz/capas-de-informacion`.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| `colonos/necesidades` | Regla 5 (horario y franjas `libre`), regla 8 (tiempo libre), reglas 10, 11, 18 y 28 (servicios, urgencia, descanso agotado, destinos), regla 16 (hogar, campamento), regla 12 (edificio de trabajadores como comedor); jornada por edificio (cambio en modo admin por otra sesión) | Reglas 2, 4, 5, 7, 8, 14, 25; requisitos 3 y 13 |
| `colonos/trabajo` | Reglas 14, 17, 24, 27 y 29 (ocio laboral, causa, aviso, recuento, constructores sin obras), regla 20 (ir al puesto), sus preguntas 13 y 14 | Reglas 2, 7, 14, 23; requisito 5 |
| `produccion/zonas` y su propuesta de modelo de trabajo | Decisiones 7 (2026-11-27) y Q5, Q6 (2026-11-28); M5, M6 (edificio de trabajadores) | Origen; regla 7 |
| `partida/tiempo` | Reglas 10 y 12 (determinismo a cualquier velocidad, fases) | Reglas 16, 17, 20 |
| `logistica/caminos` | Regla 8 (zonas conectadas, islas, destinos inalcanzables), F1 (`velocidad_base_m_s`, factores de desplazamiento) | Reglas 10, 13, 14, 24; F4 |
| `agua/hidrologia` | Agua visible por sitio, `profundidad_visible_min_m` | Regla 11; F1 |
| `ecologia/vegetacion` | Cobertura vegetal diaria por celda | Regla 11; F1 |
| `colonos/atributos-y-habilidades` | Azar por clave (Pendiente de arquitectura 2); horas por categoría para los intereses (visión completa) | Regla 17; V3 |
| `colonos/ciclo-de-vida` | Etapas, capacidad laboral 0 en la infancia; tiradas por clave | Regla 3 |
| `interfaz/avisos` | Ningún aviso nuevo; el de trabajo se apoya en la señal del paseo | Regla 23 |
| Borradores `colonist-mood.md`, `cooking.md` | Afinidades, infraestructura social, eventos sociales, taberna, festín | Visión completa |

## Pendiente de arquitectura (→ ADR)
1. **Azar por clave** (con atributos y ciclo de vida): la función H(semilla, colono, día, decisión, propósito, índice), exacta y estable entre plataformas; cómo se codifican los propósitos y los IDs de rasgo para que un mod no desplace las tiradas.
2. **Rejilla de paseo**: relación entre `lado_celda_paseo_m` y el sitio del mapa; estructura de las celdas (rasgos y punto) y su cálculo en la fase 3 a 8 km (unas 62.500 celdas con 32 m, pero O(sitios) en coste: regla 19), con recálculo solo de las celdas que cambian o repartido en varios pasos.
3. **Rutas de paseo**: coste de buscar rutas para todos los paseantes de la escala decidida (500 colonos vivos con margen ×2; decisión del usuario, 2026-11-30) (radio acotado, caché, rutas por la red de caminos); prioridad de intenciones por motivo en transporte (requisito 1); el pico de entrada en ocio (O14: cola de rutas con tope por paso, de transporte; sin salida desfasada, R33) y el tope de ruta (O15: 2× la estimación). **Elección cercana** (R25, R32, regla 10): índice de puntos de paseo por trozo (ADR-0015 D1) y ruta con tope de distancia (ADR-0014). SP-6d midió que el pico del ocio cabe; lo que sigue sin caber en el presupuesto de rutas no es del ocio (ADR-0014, nota posterior).
4. **Zona conectada en O(1)** (requisito 8): cómo publica caminos la zona de un sitio.
5. **Orden de la fase 2**: el ocio después de necesidades y trabajo, antes de emitir comandos; va en el ADR del orden de procesos.
6. **Guardado** del estado del ocio (regla 21) y recálculo de las celdas al cargar.
7. **Tipo numérico** de F1 a F5 (el sorteo con sumas de pesos en orden fijo, exacto en todas las máquinas; el seno, el coseno y la raíz de F3 con resultado idéntico bit a bit o sustituidos por una forma exacta equivalente; F6 ya no existe). Bloquea la implementación de F3.
8. **Catálogo extensible por mods** (visión completa): qué parte de una actividad es dato y qué comportamiento declarable ofrece el sistema.
9. **Jornada por colono:** cómo se guarda y se publica la jornada del día de cada colono (regla 25) sin multiplicar el coste por paso (por ejemplo, un índice de jornada por colono fijado a las 00:00); va en el ADR del horario.

## Preguntas abiertas
**Las dos de la primera `/design-review` (14 y 15) están decididas por el usuario el 2026-11-29 (las recomendadas: O14, O15).** Las 13 primeras están **decididas por el usuario el 2026-11-28**: la opción recomendada en cada una, salvo **O6** (preferencias visibles), **O8** (siempre salen, sin probabilidad) y **O12** (jornada configurable por edificio, el tiempo libre sale de la jornada del puesto), que sustituyen a las opciones listadas. Se conservan las opciones como registro. La jornada de los **genéricos** quedó decidida el 2026-11-29 (J1: una jornada por zona urbana; J2: sin rango de inicio, por defecto 09:00–18:30, con el tope de duración añadido el 2026-11-30, D-B1; J3: el cambio de las 00:00 estrena la jornada ese día).

16. **Decidido por el usuario (2026-11-30): (a), F4 estima con el colono medio.** `f_vel` en la estimación de F4 (C-A3, regla de F4). La velocidad del paseo es `velocidad_base_m_s × factor_velocidad_paseo`, sin la Velocidad efectiva del colono: es la propiedad que usa la ruta (la ruta más rápida no depende de quién camina). Opción descartada: (b) incluir `f_vel(V)` del colono en `t_ida` y `t_vuelta`, más exacto para el viejo y el joven pero con lectura de atributos en cada decisión.

14. **Decidido por el usuario (2026-11-29): (a), O14: lo absorbe transporte con una cola de rutas determinista y un tope de rutas por paso en `data/`.** Pico de entrada en ocio. Con O8, al acabar la jornada por defecto todos los colonos de esa jornada entran en ocio en el mismo paso: con 1.000 colonos, unas 1.000 decisiones (baratas) y 1.000 rutas (caras, de transporte) en un solo paso, y todos salen a la vez por la puerta. (regla 19; requisito 1)
    - **(a, recomendada) Lo absorbe transporte:** requisito a `colonos/transporte` de una cola de rutas determinista (orden por identificador, presupuesto de rutas por paso en `data/`); el colono cuya ruta aún no está calculada espera en su sitio unos pasos. El ocio no cambia: todos deciden en el paso en que entran (O8 intacta), y la espera se ve como un arranque escalonado natural.
    - (b) **Escalonar la salida en el ocio:** al entrar en ocio, cada colono espera en su sitio un retraso de 0 a `retraso_salida_max_pasos` pasos con tirada por clave antes de decidir. Reparte también la concurrencia (ya se ven entre sí) y la salida se ve escalonada, pero añade un estado y un parámetro al MVP.
    - (c) Nada: se acepta el pico y lo mide el spike de transporte.
15. **Decidido por el usuario (2026-11-29): (a), O15: tope de 2× lo estimado (`factor_ruta_max_paseo`).** Ruta real mucho más larga que la estimada. F4 estima con la recta y `factor_rodeo_estimado`; dentro de la zona conectada puede haber rutas mucho más largas (un meandro, un paso vadeable lento: caminos, `factor_vado`), y el colono llegaría tarde a su siguiente franja de forma sistemática (caso 9). (F4; requisito 1)
    - **(a, recomendada) Tope de ruta:** transporte trata como inalcanzable para un `paseo` una ruta cuyo tiempo pase de `factor_ruta_max_paseo` (en `data/`, p. ej. 2) veces la estimación de F4; el ocio descarta ese destino y elige otro en el paso siguiente (o vuelta). El paseo nunca manda a nadie lejos.
    - (b) Sin tope: se acepta llegar tarde (caso 9); el margen de F4 lo hace raro.
    - (c) Que el ocio pida a transporte el tiempo real de ruta antes de elegir (más exacto, pero una ruta por candidato: hasta 6 por decisión).

**Cambios por el pico de rutas (R1, 2026-12-07).** El usuario decidió desfasar por colono la salida al ocio y elegir el tramo sobre un campo local de la casa (ADR-0014 D8). Las dos partes han quedado sustituidas: el campo local por R25 y el desfase del ocio por R33. Impacto: `production/informes/cambios-de-diseno/impacto-2026-12-07-pico-de-rutas-r1.md`.

17. **Sin efecto (R33, 2026-12-07).** Preguntaba el alcance y el valor del desfase de la salida al ocio. El ocio ya no desfasa su salida.
18. **Sin efecto (R25, 2026-12-07).** Preguntaba a qué paseos se aplicaba el campo local de la casa. El campo local se ha quitado.

**Elección cercana (R25, 2026-12-07).** Tras el spike SP-6c (negativo: el campo local de la casa no sirve el primer tramo, que sale del puesto), el colono elige su ocio a distancia aceptable de donde está. El spike SP-6d (parcial) midió que el pico del ocio cabe.

19. **Decidido por el usuario (2026-12-07, R28): la posición al empezar el paseo, fija durante él y guardada** (regla 10). Descartadas: la posición en cada decisión (el colono puede ir derivando) y solo el primer tramo desde el puesto y los siguientes alrededor de casa.
20. **Decidido por el usuario (2026-12-07, R29): solo el ocio general de adultos** (`general_<franja>` y `sin_puesto`); el ocio laboral sigue junto a la caseta (es su señal en el mundo) y los niños, cerca de casa.
21. **Decidido por el usuario (2026-12-07, R32; cierra R30): los 4 puntos de paseo más cercanos** (`leisure_nearest_candidates` = 4) y el radio solo como tope. Los radios de cada contexto siguen como valores iniciales propuestos. El laboral y los niños conservan las tiradas en el anillo con `candidatos_por_eleccion` = 6.
22. `[PREGUNTA]` **Cuánto se mueve un adulto en su ocio** (consecuencia de R28 y R32 juntas, no medida ni vista). Con el centro fijo y los 4 puntos más cercanos, el paseo de un adulto da vueltas entre unos 5 puntos a pocas decenas de metros de donde empezó (con celdas de 32 m, unos 30–80 m): las preferencias (F1) solo eligen entre ellos, la memoria de 4 destinos casi siempre los cubre todos (el factor de novedad deja de distinguir) y bajar al río o subir al cerro solo ocurre si están al lado, en contra de los momentos de «Fantasía del jugador» y de CA-50. SP-6d midió con el centro moviéndose en cada tramo, no fijo. Opciones: (a) mantenerlo y juzgarlo en la captura a 1x; (b) mover el centro al destino anterior en cada tramo (lo medido; cambia R28); (c) subir `leisure_nearest_candidates` (16 pasa de 8 ms por paso); (d) puntos de paseo más separados para los adultos. Hasta decidir, vale R28 y R32.
23. `[PREGUNTA: aplicada la recomendada]` **Factor del tope de distancia** (regla 10). Aplicado: el mismo `factor_ruta_max_paseo` (2) de O15, como propone SP-6d; el spike midió con 1,5 × radio (0 rechazos con los puntos más cercanos). Alternativa: un parámetro propio.

1. **Decidido por el usuario (2026-11-28): (a), sí, con su propio contexto y radio corto. ¿Se pasea también en las franjas de servicio sin nada que atender?** (regla 4)
   - **(a, recomendada) Sí**, con su propio contexto y radio corto: necesidades ya decidió que ese rato «es tiempo libre» (su pregunta 18), y así no hay colonos quietos en casa entre la mañana y el trabajo.
   - (b) No: solo en las franjas `libre`; en las de servicio, en el hogar como hoy.
2. **Decidido por el usuario (2026-11-28): (a), pasea como ocio general anclado a su hogar (`sin_puesto`). ¿Qué hace un adulto sin puesto en una franja de trabajo?** (regla 3)
   - **(a, recomendada) Pasea como ocio general**, anclado a su hogar, con el contexto `sin_puesto`: se ve gente desocupada por el pueblo, que es la señal de que faltan puestos (trabajo, caso 1).
   - (b) Se queda en su hogar, como hoy: solo pasean el ocio general y el laboral del usuario.
   - (c) Ocio laboral anclado al campamento.
3. **Decidido por el usuario (2026-11-28): (a), pasean cerca de su hogar (`nino`). ¿Qué hacen los niños en las franjas de trabajo?** (regla 3)
   - **(a, recomendada) Pasean** cerca de su hogar con el contexto `nino` (radio corto); con la visión completa, juegan.
   - (b) Solo pasean en las franjas libres, como los adultos; en las de trabajo, en casa.
   - (c) En casa siempre (el ocio de niños, en la visión completa).
4. **Decidido por el usuario (2026-11-28): (a), el edificio de trabajadores de su puesto (la caseta) como punto de vuelta; el campamento si es del campamento. ¿Cuál es el ancla del ocio laboral?** (regla 7)
   - **(a, recomendada) El edificio de trabajadores de su puesto** (el campamento si es del campamento): se ve junto a la caseta y en el mismo sitio donde come a mediodía.
   - (b) Su hogar: igual que el ocio general, pero en horas de trabajo.
   - (c) Su zona de explotación asignada, si la hay (agotada); si no, la caseta.
5. **Decidido por el usuario (2026-11-28): (a), agua, verde y vista. ¿Qué rasgos del mundo lee el paseo en el MVP?** (regla 11, F1)
   - **(a, recomendada) Agua, verde y vista**, los tres ya publicados por sistemas aprobados (hidrología, vegetación, terreno): el paseo lee el mundo (D31) y el valle que el jugador hace verde atrae a la gente (pilar 1).
   - (b) Ninguno: destinos uniformes en el anillo. Más barato, pero es vagar al azar.
   - (c) Los tres más los caminos (más peso a las celdas con camino), aunque la ruta ya los sigue por coste.
6. **Decidido por el usuario (2026-11-28): (a) con un cambio: una por rasgo, por clave, fija de por vida y siempre igual con la semilla, pero VISIBLE en la ficha del colono (no oculta). ¿Cómo son las preferencias de cada colono?** (regla 12)
   - **(a, recomendada; la ocultación queda descartada) Una por rasgo, por clave, fija de por vida y no visible**: costumbres estables que se descubren mirando (pilar 5), sin estado que guardar.
   - (b) Sin preferencias: todos ponderan igual el mundo; la variedad viene solo del sorteo.
   - (c) Derivadas de atributos (p. ej. Conocimiento natural → verde) desde el MVP. Da sentido a los atributos, pero adelanta un diseño de intereses que es de la visión completa.
7. **Decidido por el usuario (2026-11-28): (a), redactado como cubrir la necesidad: el descanso Urgente o peor es una necesidad y el colono va a casa a descansar (reglas 2 y 8). ¿Sale a pasear un colono con el descanso Urgente o peor?**
   - **(a, recomendada) No**: se queda en su ancla. Un colono cansado descansa en casa, y se ve.
   - (b) Sí: el paseo no cambia el descanso (necesidades, F1), así que no le cuesta nada.
8. **Decidido por el usuario (2026-11-28): en tiempo de ocio SIEMPRE salen a pasear; el colono no entra en casa en tiempo de ocio salvo para cubrir una necesidad. Se quita la probabilidad por franja (F6 eliminada; regla 8). La opción (a), recomendada, queda descartada. ¿Salen todos o con probabilidad?**
   - (a, recomendada; descartada) Con probabilidad por contexto, con tirada por clave: unos salen y otros no, cada día distinto.
   - (b) Todos salen si cabe un tramo. *Es lo más próximo a lo decidido; sin la condición «si cabe un tramo»: si no cabe, vuelta y espera fuera, junto al ancla.*
9. **Decidido por el usuario (2026-11-28): (a), el ocio es el marco de todas las actividades de tiempo libre; ánimo define condiciones y efectos y es dueño de los elementos decorativos y su deterioro. Hay que cambiar el README de los dos subsistemas (la principal). Frontera con `colonos/animo`: «buscar un sitio agradable», «cuidar plantas» y «decorar»** (V2, V7; README de los dos subsistemas). El paseo del MVP ya es, en la práctica, «buscar un sitio agradable».
   - **(a, recomendada) El ocio es el marco de todas las actividades de tiempo libre** (cuándo, dónde, cuánto, qué deja), incluidas las de ánimo; ánimo define las condiciones de ánimo y los efectos, y es dueño de los elementos decorativos y su deterioro. Cambia el README de los dos (la principal).
   - (b) Mantener la frontera actual: ánimo define y ejecuta sus tres actividades aparte; el ocio el resto, y se coordinan por prioridad.
   - (c) Todo el ocio pasa a ánimo.
10. **Decidido por el usuario (2026-11-28): (a), de la práctica acumulada por categoría más una tirada por clave al nacer. ¿De dónde salen los intereses de ocio?** (V3; visión completa)
    - **(a, recomendada) De la práctica acumulada por categoría** (atributos) más una tirada por clave al nacer: el oficio se nota en el ocio y cambia con los años (B: afinidades no fijas).
    - (b) De los atributos innatos (Creatividad → esculpir; Carisma → socializar).
    - (c) De la familia (herencia de intereses), con ciclo de vida.
11. **Decidido por el usuario (2026-11-28): (a), no en el MVP; sí en la visión completa. ¿Hay ocio laboral para los puestos de proceso detenidos?** (V4)
    - **(a, recomendada) No en el MVP; sí en la visión completa**, cuando `produccion/procesos-y-subproductos` publique «detenido» por puesto: el MVP solo cubre lo que el usuario decidió (genéricos).
    - (b) Sí desde el MVP, con el mismo paseo, para todo puesto sin trabajo.
12. **Decidido por el usuario (2026-11-28): los EDIFICIOS podrán configurar su jornada laboral (de trabajadores y de proceso) y el tiempo libre de cada colono sale de la jornada de su puesto (regla 25; V6). Sustituye a (a) y (b). Aplicado en `colonos/trabajo` (regla 35); `colonos/necesidades` y `partida/tiempo` lo cambia otra sesión en modo admin. ¿Qué acorta la jornada para ganar tiempo libre?** (V6; D31; necesidades, pregunta 1)
    - **(a, recomendada) Se decide al especificar `colonos/animo`**, con estas opciones de partida: (i) una política de la colonia que el jugador elige entre jornadas que el progreso desbloquea (condición, pilar 2); (ii) automática, cuando la producción cubre un margen de reservas (el ejemplo del pilar 2: «mejorando la producción, en vez de ordenar descanso»); (iii) por tecnología o edificios. No afecta al MVP (jornada fija).
    - (b) Decidirlo ya, en esta especificación, por (ii).
13. **Decidido por el usuario (2026-11-28): (a), no por ahora. ¿Hace falta un sistema de cultura o identidad de la colonia?** (V5)
    - **(a, recomendada) No por ahora**: los lugares con nombre y las tradiciones se quedan como huella del ocio y de ánimo; se revisa con `/map-systems` si crecen.
    - (b) Sí: proponer a la principal un subsistema nuevo (`colonos/cultura`) que reciba objetos, eventos y lugares del ocio.
