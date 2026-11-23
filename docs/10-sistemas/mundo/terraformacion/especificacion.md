---
titulo: Terraformación
sistema: mundo/terraformacion
estado: borrador
fecha: 2026-11-23
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
---

# Terraformación

## Resumen

Permite al jugador allanar, excavar, elevar y levantar muros (con atajos para terrazas y planos inclinados) mediante encargos que los colonos ejecutan por tramos. Cada tramo terminado cambia el relieve para siempre y el agua lo sigue. La tierra ni se crea ni se pierde: se excava, se acopia y se rellena con su sustrato y su suelo, estrato a estrato. La roca sale como piedra.

> **Referencia rápida** — Capa: `Funcionalidad` · Prioridad: `MVP (bloque fundacional, completa)` · Depende de: `mundo/generacion-del-mapa, agua/hidrologia, construccion/obras (modo de validación), produccion/recursos-y-materiales y logistica/transporte (provisional)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal`

## Origen en la descripción

- §4 Terraformación: allanar, excavar, elevar, terrazas y muros verticales, con trabajo de colonos; lenta, costosa y permanente.
- §4: las herramientas de trazado de caminos, canales y terreno son una parte fundamental del juego.
- Pilar 3 (nada desaparece): toda intervención tiene consecuencias.
- Mapa de sistemas: terraformación completa en el MVP y parte del bloque fundacional (usuario, 2026-11-21).

## Visión general

La terraformación permite al jugador cambiar el relieve del valle de forma permanente: allanar, excavar, elevar, hacer terrazas con muros de contención y abrir zanjas (§4; B: world-generation, "Terraformación"). El jugador no mueve tierra: dibuja el terreno que quiere, con una altura objetivo, y los colonos lo ejecutan con trabajo y herramientas a través de `construccion/obras`. Es lenta, costosa y permanente.

La tierra no aparece ni desaparece (pilar 3; elección del usuario, 2026-11-21). Lo excavado es tierra, o piedra si es roca, y hay que llevarla a algún sitio. Elevar o rellenar consume tierra traída de otra parte. La tierra lleva consigo su sustrato y su suelo: subir la capa fértil de la llanura a una terraza es posible, pero deja más pobre el sitio de donde sale (elección del usuario, 2026-11-21).

Cada cambio de altura entra en vigor en cuanto se termina una parte de la obra, y el agua lo sigue (`agua/hidrologia`, regla 15). Una zanja más baja que el terreno se convierte en cauce, una depresión en charca y un terraplén en dique. Por eso es una de las herramientas centrales del juego.

La tierra suelta no se sostiene en vertical: un talud sin muro se queda con la pendiente que aguanta su material. Las paredes verticales necesitan un muro de contención de madera o piedra, que es parte de la terraformación (elección del usuario, 2026-11-21). La roca sí se sostiene en vertical.

Los canales más estrechos que la resolución del terreno no son terraformación sino `agua/obras-hidraulicas`, que los trata como objetos sobre el terreno. Es la propuesta del análisis R-04/R-06, a confirmar con el spike. En el MVP el agua no erosiona el terreno.

## Fantasía del jugador

El jugador dibuja el terreno que quiere y ve cómo los colonos lo hacen real, tramo a tramo. Lo satisfactorio llega cuando la última parte de una zanja se abre y el agua entra sola, siguiendo el camino que él trazó (pilar 1; pilar 2: no se ordena al agua, se cambia el relieve). La tierra que sale de excavar una charca levanta el dique de al lado: nada se tira, todo va a algún sitio (pilar 3).

A largo plazo, la terraformación es la firma de la colonia en el paisaje. Una ladera aterrazada, levantada escalón a escalón durante años, con sus muros de piedra y su verde en cada nivel, cuenta desde lejos cuánto trabajo hay detrás y que ese trabajo es permanente (B: world-generation, "Construir terrazas en pendientes").

Momento de referencia: el jugador baja la altura objetivo de una franja de la llanura, los colonos cavan y, al terminar el último tramo, el agua del meandro abandonado vuelve a correr hacia los campos.

## Diseño detallado
### Reglas

1. **Herramientas** (B: world-generation, "Terraformación"):
   - **Allanar:** iguala un área a la altura objetivo.
   - **Excavar:** baja hasta la altura objetivo. Una zanja es una excavación alargada.
   - **Elevar:** sube hasta la altura objetivo.
   - **Muro de contención:** una pared vertical en un borde. Un encargo de área puede llevar muro en su borde en vez de talud. Dibujado solo (muro suelto), es un escalón lineal: el mismo encargo incluye el muro y el corte o el relleno de sus dos lados (regla 9).
   - **Terrazas (atajo):** sobre una ladera, genera de una vez los encargos de allanar, elevar y muro para una serie de escalones con la altura que elija el jugador. Es solo una forma de dibujar más rápido (regla 10).
   - **Plano inclinado (atajo):** un encargo cuya altura objetivo varía entre dos bordes (`interfaz/herramientas-de-trazado`, F1). Su superficie de tierra cumple la regla 8 como cualquier otra.

   La altura objetivo se toma de un punto del mapa y se ajusta a mano (B: world-generation). En pantalla, allanar y elevar se llaman "nivelar" y "rellenar" (`interfaz/herramientas-de-trazado`, regla 17); en esta especificación, "rellenar" es además la operación de poner tierra en una celda, sea cual sea la herramienta.
2. **Encargo y lote.** Lo que el jugador confirma es un encargo: un área con la altura objetivo de cada punto. Mientras no se confirma es un plano de la herramienta (`interfaz/herramientas-de-trazado`, regla 1), y la simulación no lo conoce. Lo ejecuta `construccion/obras` con colonos. En el modo de validación (ciclo 7 del mapa de sistemas) se aplica directamente, sin colonos, en el orden de la regla 3. Los encargos que genera la herramienta de terrazas forman un **lote** (regla 10).
3. **Por tramos** (orden mínimo: revisión del 2026-11-23, primera; elección del usuario, 2026-11-23).
   - El encargo se divide en tramos de `tamano_tramo_m`, que es un múltiplo entero de la celda del terreno. Un tramo sin cambios no se crea. Un tramo con corte y relleno se trata como dos tramos, primero su corte y después su relleno.
   - Cada tramo terminado cambia la altura de una vez, y hidrología responde en el mismo paso (`agua/hidrologia`, regla 15).
   - Obras decide el orden de los tramos (quién y cuándo), dentro de este orden mínimo:
     1. Las plantas de un tramo se retiran antes de que cambie (regla 13).
     2. Un muro va antes que los tramos cuyas celdas tocan su línea (regla 9). Excepción: si un muro de piedra espera piedra y la tiene un corte de roca de su mismo encargo, lote o grupo de camino, ese corte va antes que el muro (revisión del 2026-11-23, segunda; elección del usuario). Esta excepción manda sobre el punto 4: un corte que da piedra a un muro nunca es tramo de conexión (revisión del 2026-11-23, tercera).
     3. Un tramo de relleno solo empieza con su tierra reservada (regla 4). Mientras el encargo, su lote o su grupo de camino tenga tramos de corte pendientes, obras los ejecuta antes que los de relleno que esperan esa tierra.
     4. **Conexión con el agua** (revisión del 2026-11-23, segunda y tercera; elección del usuario, 2026-11-23).
        - Un tramo de conexión es un tramo de corte con alguna celda vecina (también en diagonal) de una celda de agua fuera de la huella del encargo. Celdas de agua son, al confirmar, las del mapa estático del agua que entrega `mundo/generacion-del-mapa` (cauce del río, cauces, ramblas, meandros y charcas iniciales); y, durante la obra, también las que tengan agua visible (`profundidad_visible_min_m`, `agua/hidrologia`, regla 6). Un tramo que pasa a ser de conexión ya no deja de serlo. Un tramo de relleno nunca es de conexión.
        - La conexión es el último de los tramos de corte del encargo, lote o grupo de camino, para que el agua no inunde lo que queda por cavar; si hay varios, van al final por identificador. Los rellenos que esperan su tierra van después: se puede rellenar bajo agua (regla 14).
        - Desde que termina el primer tramo de conexión, los demás tramos de conexión del mismo encargo, lote o grupo ya no pasan a Bajo agua: el agua que les llega es la que abrió su propia obra (regla 14; elección del usuario, 2026-11-23).
   - En el modo de validación, el orden es el mismo, y dentro de cada paso, por identificador de tramo.
4. **Balance de tierra (pilar 3; elección del usuario, 2026-11-21).**
   - Excavar produce tierra, en metros cúbicos. La tierra de un tramo de corte está disponible al terminar ese tramo.
   - Elevar y rellenar consumen tierra.
   - Dentro de un mismo encargo, de un mismo lote de terraza o del grupo de un mismo camino, la tierra excavada va directamente a sus tramos de relleno (elección del usuario, 2026-11-23). Solo el excedente va al **acopio**.
   - **Tierra comprometida** (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23). La tierra de un corte terminado queda comprometida con su encargo, lote o grupo de camino mientras les queden tramos de relleno sin reserva. Al terminar el corte, va al acopio solo lo que pasa de lo que esos tramos piden todavía; el resto espera junto a la obra, y ningún otro encargo puede reservarlo. Cuando ya no quedan tramos de relleno sin reserva (o el encargo se cancela o termina), lo que quede comprometido va al acopio.
   - Si falta tierra, el tramo de relleno espera ("esperando tierra") hasta que se le reserve tierra de un acopio o de otra excavación terminada.
   - **Reserva** (revisión del 2026-11-23, segunda y tercera; elección del usuario, 2026-11-23):
     - un tramo de relleno reserva de una vez todo su volumen, o nada; los tramos que esperan se sirven por orden de identificador;
     - puede juntar varias fuentes: primero la tierra comprometida de su encargo, lote o grupo, por identificador del corte; después los acopios, del más cercano al centro del tramo al más lejano, en línea recta, y si empatan por identificador (regla 5);
     - qué tierra: en cada celda, los últimos `espesor_capa_m` del relleno (o todo, si es menos) piden tierra con suelo y el resto tierra sin suelo; si del tipo pedido no hay bastante, se completa con el otro. Dentro de cada grupo, por identificador de sustrato. Las celdas del tramo se sirven en un orden fijo, el mismo en todas las ejecuciones (→ ADR), así que, si la tierra con suelo no alcanza para todas, siempre la reciben las mismas. Así un dique no entierra la tierra fértil si hay otra.
   - Ni se crea ni se pierde tierra. El balance es exacto por sustrato y por tierra con suelo o sin él (→ ADR: unidades de volumen sin error acumulado).
   - El coste de llevar la tierra según la distancia no está en la F3: lo pone `logistica/transporte` (elección del usuario, 2026-11-23).
5. **Acopios** (elección del usuario, 2026-11-23).
   - Un acopio es un montón visible en el suelo que guarda tierra, por sustrato y con suelo o sin él, piedra y la madera de los muros cancelados (regla 12; elección del usuario, 2026-11-23). Es un almacén, no terreno: no cambia el agua ni el agua lo cambia en el MVP.
   - Lo que guarda forma parte de las existencias de la colonia (`produccion/recursos-y-materiales`): la piedra y la madera de un acopio las puede reservar cualquier obra que las use, no solo los muros (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23).
   - Tiene una capacidad total de `capacidad_acopio_m3`, para todo lo que guarda.
   - El jugador lo coloca donde quiera, salvo sobre agua visible, sobre un edificio o un camino, o dentro de la huella de un encargo sin terminar. Un acopio dentro de la huella de un encargo nuevo hace esa parte no construible, como un edificio.
   - El excedente va al acopio con sitio libre más cercano al centro del tramo que lo produce, en línea recta; si empatan, al de menor identificador. Si no cabe entero, se reparte por ese mismo orden. Una reserva se toma por el mismo orden de cercanía al tramo que la necesita y puede juntar varios acopios (regla 4).
   - Lo que no cabe en ningún acopio va a uno automático nuevo, en el punto libre más cercano al centro del tramo que lo produce que esté fuera de la huella de cualquier encargo sin terminar, de edificios, de caminos y del agua visible. Es la única regla de creación (revisión del 2026-11-23, segunda).
   - Un acopio automático que se queda sin contenido y sin reservas pendientes desaparece; uno colocado por el jugador se queda.
6. **Columna de estratos y suelo** (elección del usuario, 2026-11-21; columna: elección del usuario, 2026-11-23).
   - Cada punto tiene una columna de estratos, de arriba abajo, cada uno con su sustrato, su espesor y si lleva suelo. Al empezar la partida es la que entrega generación (`mundo/generacion-del-mapa`, regla 6): una capa con suelo de `espesor_capa_m` y un fondo sin suelo, que no tiene límite hacia abajo (por ejemplo, limo sobre la grava del antiguo lecho en la llanura). Una capa de roca no lleva suelo (regla 7). Un fondo de tierra sin límite es deliberado: excavarlo solo cuesta trabajo y transporte.
   - Excavar quita estratos desde arriba. Cada metro cúbico conserva su sustrato y su suelo, y así llega al acopio o al relleno. Al excavar más hondo que la capa, aflora el fondo.
   - Rellenar añade estratos encima, con la tierra traída: primero la que no lleva suelo y encima la que sí, y dentro de cada grupo por orden de identificador de sustrato. Nunca se cambia el sustrato de un metro cúbico.
   - El suelo solo viaja con la tierra de los estratos que lo llevan; sus propiedades son de `mundo/suelo`, que las define. Lo excavado queda con lo que hay debajo, que es más pobre.
   - Un relleno de tierra con suelo forma capa fértil solo si la tierra con suelo desde la superficie suma al menos `espesor_capa_m`. Si no llega, la tierra conserva su suelo (vuelve a contar si se completa), pero `mundo/suelo` la trata como sin capa fértil.
7. **Roca (elección del usuario, 2026-11-21).**
   - Se excava con `factor_trabajo_roca` veces más trabajo. En el MVP no exige herramienta; el requisito de herramienta de cantero entra con `produccion/herramientas` (elección del usuario, 2026-11-21).
   - Lo que sale es piedra, un recurso, y no tierra. Va al acopio (regla 5), y de ahí se sirven los muros de piedra (elección del usuario, 2026-11-23).
   - La piedra no sirve de relleno: sirve para construir, por ejemplo muros.
   - La roca no tiene fondo: se puede seguir excavando, al coste de la F3 (elección del usuario, 2026-11-23).
   - La roca se sostiene en vertical. Una pared de roca excavada es una entidad del mundo, como un muro (regla 9), con el material "roca", sin coste de material (elección del usuario, 2026-11-23). Terminada, bloquea como un muro terminado (regla 9).
8. **Taludes.** La tierra sin muro no puede tener más pendiente que `angulo_talud_max_grados` de su sustrato. El encargo añade solo el talud necesario en los bordes, y el plano lo muestra con su coste.
   - **Forma del talud** (revisión del 2026-11-23, primera; elección del usuario, 2026-11-23). El talud sale del borde del encargo con su ángulo hasta encontrar el terreno actual (F4).
     - En un corte, cada estrato que atraviesa lleva su propio ángulo: el perfil se quiebra en cada cambio de estrato, y en la roca es vertical.
     - En un relleno, el ángulo es el menor `angulo_talud_max_grados` de los sustratos de tierra definidos en `data/`, sea cual sea la tierra que llegue. Así la huella no cambia después de confirmar.
     - Si el talud no llega a encontrar el terreno (una ladera tan empinada como el talud o más, o un talud que mediría más de `ancho_talud_max_m`), esa parte no es construible sin muro (revisión del 2026-11-23, segunda: sin ese tope, una ladera casi tan empinada como el talud daría huellas de kilómetros).
   - **Huella** (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22; precisada en su tercera revisión): hacia el terreno libre, los taludes y muros que añade un encargo quedan fuera del área dibujada. Contra un camino con "respetar caminos" (regla 11) quedan dentro del área, del lado del encargo, y se descuentan de lo que queda nivelado. La huella del encargo es el área más los taludes y muros que quedan fuera, y las restricciones de la regla 11, los acopios y el solape se comprueban con la huella. La huella de un lote de terraza es la unión de las de sus encargos (regla 10).
   - Una superficie nueva de tierra (la del interior de un plano inclinado, por ejemplo) más empinada que `angulo_talud_max_grados` de su sustrato y sin muro no es construible. Su pendiente es la mayor en cualquier dirección, no solo en los ejes de la rejilla. La ladera natural que el encargo no toca no cuenta. Su sustrato es, donde se rellena, el de menor ángulo de tierra, como el talud de relleno; donde se corta, el estrato que queda al descubierto (revisión del 2026-11-23, segunda). Así la validez no cambia después de confirmar.
   - **Cuándo se cumple.** La regla 8 se cumple al terminar el encargo. Mientras dura la obra, entre un tramo terminado y uno sin hacer puede haber un escalón vertical (elección del usuario, 2026-11-23). Al cancelar, ese escalón se cierra con un talud (regla 12).
9. **Muros de contención (elección del usuario, 2026-11-21).**
   - Permiten un desnivel vertical de hasta `altura_muro_max_m` según su material (madera o piedra).
   - Un muro es una entidad del mundo, no una altura del terreno: tiene su línea, el lado alto, la cota de su base y la de su coronación, su material y su estado. Ocupa en planta un espesor igual a `material_muro_por_m2` de su material, que forma parte de la huella.
   - Cuestan material por metro cuadrado de cara (`material_muro_por_m2`) y trabajo (`horas_muro_m2`), los dos según el material. Donde el desnivel es 0 no hay muro.
   - **Material** (revisión del 2026-11-23, segunda y tercera; elección del usuario, 2026-11-23). Un tramo de muro reserva su material como un relleno reserva su tierra (regla 4): todo o nada, y si no lo hay espera ("esperando material"). Puede juntar varias fuentes, por este orden: la piedra de un corte de roca de su mismo encargo, lote o grupo de camino, que le llega directamente (regla 3, punto 2); los acopios, por cercanía (regla 5), para gastar primero lo recuperado; y el resto de las existencias de la colonia, que define `produccion/recursos-y-materiales` y lleva `logistica/transporte`.
   - Se construyen antes que los tramos que tocan su línea (regla 3). Es una simplificación de orden: en un corte, el muro se da por hecho antes de cavar a su lado.
   - Si el desnivel de un borde supera `altura_muro_max_m` del material, el muro se hace de la altura máxima y el resto lleva talud encima, con su coste y su huella (F5). En un corte, ese talud sube desde la coronación hacia el terreno de fuera y forma parte de la huella. En un relleno, el lado alto es el propio encargo: el talud queda dentro del área y se descuenta de lo que queda nivelado, como contra un camino (regla 8; el plano lo muestra como "ajustada"). Ahí no hay terreno que encontrar: el talud sube desde la coronación hasta la altura objetivo con el menor ángulo de tierra (F5). Si no cabe dentro del área o pasaría de `ancho_talud_max_m`, esa parte no es construible (revisión del 2026-11-23, tercera).
   - **Terminados** (elección del usuario, 2026-11-23). Un muro terminado, y una pared de roca, bloquean como un edificio: un encargo cuya huella los toca (comparte alguna celda con el espesor del muro o con la pared) no es construible (regla 11). No cuentan los tramos de su propio encargo o lote, que se construyen contra ellos, ni los encargos del mismo camino, ni, dentro de un nodo, los de un camino que comparte ese nodo (`logistica/caminos`, regla 6). En el MVP no se demuelen.
   - En el MVP no se deterioran.
10. **Las terrazas no son una entidad (elección del usuario, 2026-11-21).** La herramienta de terrazas solo crea encargos normales de allanar, elevar y muro. Los crea como un **lote** (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22):
    - entre sus encargos no cuenta el solape;
    - cada muro va antes que el corte y el relleno de al lado (reglas 3 y 9);
    - comparten el balance de tierra (regla 4);
    - el lote ha empezado cuando ha empezado cualquiera de sus encargos, y termina cuando terminan todos;
    - se cancelan juntos (regla 12).

    Cuando terminan, el mundo no guarda que aquello fue una terraza: solo quedan alturas, estratos, suelo y muros. Que un escalón retenga agua, tenga su propia humedad o su propio microclima sale de la simulación (hidrología, suelo, clima) por su forma plana y su borde, igual que en cualquier otro sitio llano (B: water, "Terrazas", reinterpretado).
11. **Restricciones.**
    - No se terraforma bajo un edificio: si la huella toca uno, hay que demolerlo antes. Lo mismo con un muro terminado o una pared de roca, que en el MVP no se demuelen (regla 9).
    - A la inversa, no se coloca un edificio dentro de la huella de un encargo sin terminar, igual que un acopio (regla 5); lo comprueba `construccion/edificios` (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23).
    - Sobre un camino sí se puede (elección del usuario, 2026-11-22; lo detalla `logistica/caminos`, regla 12):
      - la terraformación que encarga un camino nunca lo borra;
      - con la opción **"respetar caminos"** (que la herramienta activa siempre al abrirse: `interfaz/herramientas-de-trazado`, regla 22), el camino, también si está en obra, es un borde duro: el encargo no cambia el terreno bajo el camino, y los taludes, muros y rampas quedan del lado del encargo. Si el camino atraviesa el área, la obra se hace a los dos lados, cada uno con su talud o muro contra el camino, y solo queda excluida la franja del camino (elección del usuario, 2026-11-22). Contra un camino en obra, el talud se calcula con la rasante prevista del camino, y la huella del encargo del camino no cuenta como solape: en las celdas que comparten, fuera de la franja, manda este encargo (`logistica/caminos`, regla 12);
      - sin ella, la huella del encargo de un camino en obra tampoco cuenta como solape, y en las celdas que comparten manda este encargo; el encargo borra solo la parte del camino que pisa su huella (regla 8), al terminar el tramo que la pisa, y el camino se parte (`logistica/caminos`, regla 12; revisión de caminos, 2026-11-23, cuarta). Lo que el camino borrado tenía se pierde en el MVP (`logistica/caminos`, regla 12; elección del usuario, 2026-11-23).
    - No se toca el terreno a menos de `margen_borde_rio_m` de los puntos de entrada y salida del río, medidos en línea recta en planta. Se comprueba con la huella (regla 8): a `margen_borde_rio_m` exactos se permite.
    - Fuera de ese margen, rellenar sobre el cauce del río está permitido, aunque haga de dique y el agua se embalse: lo decide el jugador, como en `logistica/caminos` (regla 9). El plano lo avisa como dique cuando el relleno cruza el cauce del río, una rambla, un meandro o una zanja del jugador (`interfaz/herramientas-de-trazado`, regla 3; revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23).
    - No hay límite de profundidad ni de altura respecto al terreno original: solo limitan el trabajo y la tierra disponible (elección del usuario, 2026-11-21).
12. **Permanencia y cancelación.** Lo terminado no se deshace. Para volver atrás hay que hacer otro encargo, con su coste.
    - Cancelar un encargo que no ha empezado (`interfaz/herramientas-de-trazado`, regla 6) no deja nada.
    - Cancelar un encargo empezado:
      - los tramos terminados se quedan;
      - los pendientes se cancelan; el trabajo de un tramo en ejecución se pierde y su altura no cambia;
      - lo reservado que aún no ha salido de su origen vuelve a él, sin moverse: a su acopio, o a la tierra comprometida de su encargo (regla 4), que luego va al acopio. Lo que ya va en camino, también el material de un tramo de muro en ejecución, termina en el acopio más cercano al punto donde esté (regla 5) (revisión del 2026-11-23, tercera);
      - **Muro sin lados** (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23). Un muro terminado sin ningún tramo terminado a sus lados se retira y su material va al acopio, porque no sostiene nada. Es la única excepción a "lo terminado no se deshace". Un muro con algún lado hecho se queda;
      - cada borde vertical entre lo hecho y lo no hecho se cierra con un talud de cierre automático, con su trabajo (elección del usuario, 2026-11-23). Los tramos de cierre son tramos del encargo, con sus estados.
        - Los cierres se calculan después de devolver lo reservado, por orden de identificador de borde.
        - Un borde con muro terminado, o cuyo lado alto es roca, no necesita cierre.
        - El cierre corta el lado alto si no es un tramo terminado (un corte que quedó a medias, por ejemplo). La tierra que produce va al acopio.
        - Si el lado alto es un tramo terminado (un relleno hecho) o un tramo de camino construido o en obra, no se recorta: el cierre rellena el lado bajo (`logistica/caminos`, regla 12; revisión de caminos, 2026-11-23). Reserva toda su tierra al encargarse (regla 4) y nunca espera tierra.
      - **Escalón abierto** (revisión del 2026-11-23, segunda y tercera; elección del usuario, 2026-11-23). Un cierre que no se puede hacer no se encarga, y ese borde queda como escalón abierto:
        - cuando el lado que habría que cortar está bajo agua (regla 14) o es cauce del río;
        - cuando habría que rellenar y no hay tierra que reservar entera;
        - cuando los dos lados son caminos;
        - cuando el talud de cierre no aterriza (regla 8 y F4);
        - cuando el talud pisaría un edificio, un camino, un muro, una pared de roca, un acopio, la huella de otro encargo que no sea de su lote ni de su grupo de camino, o el margen del río (regla 11).

        Si un tramo de cierre ya encargado queda bajo agua, se abandona y su borde queda igual. Así Cerrando siempre termina.
      - Un escalón abierto es un objeto del mundo: se puede consultar y dice su causa y su borde. Lleva su marca en el mundo y se avisa al quedar abierto (regla 15). Deja de existir, con su marca y su aviso, cuando un encargo posterior deja ese borde sin desnivel vertical o lo cubre con un muro (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23).
      - Mientras dura Cerrando, la huella del encargo es la de sus tramos terminados más la de sus cierres.
      - Si el encargo se cancela por una edición de su camino, los bordes que cubre el encargo nuevo no se cierran: lo nuevo los absorbe (`logistica/caminos`, regla 11). Si después se cancela el encargo nuevo, esos bordes se cierran con los suyos, por esta misma regla.
    - Cancelar un encargo de un lote cancela el lote entero: cada encargo se cancela según lo anterior.
13. **Plantas en la huella (elección del usuario, 2026-11-21).** Las plantas de la huella se retiran antes de que cambie su tramo y dejan el producto que defina `ecologia/vegetacion`, leña o biomasa (pilar 3). Retirarlas cuesta `horas_retirar_planta` por planta (F3). El plano avisa de cuántas hay.
14. **Agua sobre un tramo** (revisión del 2026-11-23, primera; elección del usuario, 2026-11-23).
    - Un tramo de corte está **bajo agua** cuando alguna de sus celdas con corte pendiente tiene una lámina de al menos `profundidad_visible_min_m` + `histeresis_bajo_agua_m`, y deja de estarlo cuando todas esas celdas bajan de `profundidad_visible_min_m`, estrictamente (`agua/hidrologia`, regla 6). Las celdas del tramo que no se cortan no cuentan: el tramo de conexión (regla 3) que llega hasta la orilla no queda bajo agua por el agua de al lado (revisión del 2026-11-23, segunda). Tampoco pasa a Bajo agua un tramo de conexión cuando ya terminó otra conexión de su encargo, lote o grupo (regla 3, punto 4). La histéresis evita que el estado parpadee.
    - Bajo agua no se excava. Rellenar, elevar y levantar muros sí se puede: así se levanta un dique en una charca.
    - El cauce no es agua permanente: se puede excavar cuando se seca. Desviar el agua antes de cavar es cosa de otro encargo.
    - El río no se corta: cortar celdas del cauce del río que traza `mundo/generacion-del-mapa` en su mapa estático del agua no es construible, lleve agua o no ese día. Su orilla son las celdas vecinas de ese cauce que quedan fuera de él, así que no se mueve con el caudal. Una conexión con el río llega hasta su orilla (elección del usuario, 2026-11-23; revisión del 2026-11-23, tercera).
15. **Estados críticos** (principio transversal; elección del usuario, 2026-11-23). Un tramo bajo agua, uno esperando tierra y uno esperando material paran ese tramo y los que dependen de él. Se ven en el mundo, sobre el tramo, con un icono y un patrón propio de cada estado, no solo en la ficha; también un encargo en Cerrando, un encargo bloqueado (estados) y un escalón abierto (regla 12).
    - Si un tramo sigue en uno de esos estados más de `dias_atasco_aviso` días seguidos, se avisa a la colonia (`interfaz/avisos`). Un tramo que espera tierra no cuenta esos días mientras su encargo, lote o grupo de camino tenga cortes pendientes que puedan dársela: esa espera es la normal del orden de la regla 3 (revisión del 2026-11-23, tercera).
    - Si no hay tierra o material libre que alcance en ningún acopio, en las existencias ni en ningún corte pendiente que pueda llegar, se avisa en el acto, sin esperar los días.
    - Un escalón abierto y un encargo bloqueado se avisan al producirse.
    - Un aviso por encargo y causa, no uno por tramo.
16. **Determinismo.** Los encargos son comandos (del jugador, de un mod o del modo de validación). No hay azar. Los encargos de un mismo paso se ordenan por una clave canónica que no depende del orden en que llegan sus comandos (→ ADR), y reciben sus identificadores en ese orden (revisión del 2026-11-23, segunda). Los empates se resuelven por identificador: encargos, tramos, acopios y sustratos. Si varios tramos terminan en el mismo paso, se aplican por orden de identificador y hidrología recibe sus cambios en ese mismo paso. Con el mismo estado y los mismos comandos, el resultado es el mismo.
17. **Fuera del MVP:** erosión por el agua (`agua/hidrologia`, regla 18), deterioro de los muros y agua que aflora al excavar por debajo del nivel del acuífero (`agua/hidrologia`, regla 10).

### Estados y transiciones

El plano sin confirmar es de la herramienta (`interfaz/herramientas-de-trazado`, estados). La simulación solo conoce encargos confirmados.

**Encargo** (y lote, que agrega los de sus encargos: regla 10)

| Estado | Pasa a | Cuándo |
|---|---|---|
| Confirmado sin empezar | Empezado | Primer efecto irreversible: una planta retirada, material gastado, tierra movida o un tramo terminado (lo decide obras; `interfaz/herramientas-de-trazado`, regla 6) |
| Confirmado sin empezar | Terminado | No cambia nada (encargo nulo, solo de un mod o del modo de validación) |
| Confirmado sin empezar | Cancelado | Se cancela: no deja nada |
| Confirmado sin empezar | Lo que decida obras, como **bloqueado** | Deja de ser construible antes de empezar. Edificios, acopios y otros encargos no pueden entrar en su huella (regla 11), así que solo pasa por causas de otros sistemas (el resto de un camino partido: `logistica/caminos`, regla 12) o de un mod. Mientras siga así, lleva su marca y se avisa (regla 15); se vuelve a validar cuando termina o se cancela la obra que lo impide, y se puede cancelar desde su ficha |
| Empezado | Terminado | Todos sus tramos están terminados |
| Empezado | Cerrando | Se cancela: los tramos sin terminar se cancelan, se retiran los muros sin lados y se encargan los taludes de cierre que se pueden hacer (regla 12) |
| Cerrando | Cancelado | Sus tramos de cierre están terminados o abandonados; los bordes sin cierre quedan como escalón abierto |

Un encargo Terminado no cambia de estado aunque se cancele su lote. **Lote:** Empezado cuando empieza cualquiera de sus encargos; Terminado cuando terminan todos; al cancelarlo, cada encargo sin terminar sigue la tabla y el lote queda Cancelado cuando ninguno está en Cerrando.

**Tramo** (también los de cierre y los de muro)

| Estado | Pasa a | Cuándo |
|---|---|---|
| Pendiente | Esperando tierra | Le toca rellenar y no hay tierra que reservarle entera (regla 4). Nunca un tramo de cierre, que reserva al encargarse (regla 12) |
| Esperando tierra | Pendiente | Se le reserva toda su tierra |
| Pendiente | Esperando material | Es de muro y no hay material que reservarle entero (regla 9) |
| Esperando material | Pendiente | Se le reserva todo su material |
| Pendiente | En ejecución | Obras le asigna colonos (si rellena o es de muro, con lo suyo reservado) |
| Pendiente o En ejecución | Bajo agua | Es de corte y queda bajo agua (regla 14) |
| Bajo agua | Pendiente | Deja de estar bajo agua; el trabajo hecho se conserva |
| En ejecución | Terminado | Se completa su trabajo: la altura cambia de una vez |
| Cualquiera menos Terminado | Cancelado | Se cancela su encargo: lo reservado vuelve a su origen o va al acopio (regla 12) |
| Bajo agua (tramo de cierre) | Cancelado | Se abandona: su borde queda como escalón abierto (regla 12) |

### Interacción con otros sistemas

| Sistema | Entra a terraformación | Sale de terraformación | Dueño |
|---|---|---|---|
| mundo/generacion-del-mapa | Altura y columna de estratos iniciales; mapa estático del agua (cauce del río, cauces, ramblas, meandros y charcas iniciales) y puntos de entrada y salida del río | — | Generación |
| construccion/obras | Avance de los tramos (trabajo y colonos); si un encargo ha empezado | Encargos, lotes, tramos y su orden mínimo | Terraformación: qué cambia y el orden mínimo. Obras: quién y cuándo |
| agua/hidrologia | Lámina de agua por celda (tramos bajo agua) | Cambios de altura | Terraformación: el cambio. Hidrología: la respuesta |
| mundo/suelo | Propiedades del suelo que viajan con la tierra | Estratos con suelo y su espesor | Suelo |
| produccion/recursos-y-materiales | Existencias de madera y piedra de la colonia | Tierra y piedra producidas; tierra, madera y piedra consumidas; lo guardado en acopios, que cuenta en las existencias | Recursos (definición) || logistica/transporte | Tierra, piedra y material entregados; coste de llevarlos | Pedidos entre tramos, acopios y muros | Transporte |
| ecologia/vegetacion | Producto de las plantas retiradas | Plantas retiradas de la huella | Vegetación |
| logistica/caminos, construccion/edificios | Dónde hay edificios y caminos | Tramos que borran caminos; huellas de encargos sin terminar, donde no se coloca un edificio (regla 11) | Ellos |
| interfaz/herramientas-de-trazado | Dibujo del jugador | Validación, plano, coste, balance y estados | Interfaz (base de trazado) |
| interfaz/avisos | — | Avisos de obra parada (regla 15) | Avisos |

## Fórmulas

Simplificación deliberada: no hay esponjamiento. 1 m³ excavado es 1 m³ de relleno, para que el balance de tierra sea exacto y legible. La celda (A_celda) la fija el ADR del spike R-01/R-04/R-06.

### F1. Volúmenes de un tramo

La fórmula se define como:

`V_corte = Σ max(0, h − h_objetivo) × A_celda` · `V_relleno = Σ max(0, h_objetivo − h) × A_celda`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h | float | — | m | calculado | Altura actual de cada celda del tramo |
| h_objetivo | float | — | m | calculado | Altura objetivo del encargo en esa celda, con el talud de F4 |
| A_celda | float | > 0 | m² | calculado | Superficie de una celda (→ ADR) |
| V_corte, V_relleno | float | ≥ 0 | m³ | calculado | Volumen a quitar y a poner |

El corte se reparte por los estratos que atraviesa: cada parte con su sustrato y su suelo. `V_corte_tierra` es lo que está en tierra y `V_corte_roca` lo que está en roca.

**Rango de salida:** de 0 al volumen del tramo; nunca negativo.
**Ejemplo:** una zanja de 50 m con fondo de 2 m de ancho, 1 m de honda, en limo llano: el fondo da 100 m³ y los dos taludes de 2,14 m otros 107 m³, en total unos 207 m³ (sin contar los extremos).

### F2. Balance de tierra del encargo o del lote

La fórmula se define como:

`excedente[s] = V_corte_tierra[s] − V_relleno[s]` · `piedra_producida = V_corte_roca`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| s | — | — | — | calculado | Sustrato y si lleva suelo |
| V_corte_tierra[s] | float | ≥ 0 | m³ | calculado | Suma de F1 en tierra de ese tipo, de todos los tramos del encargo o lote |
| V_corte_roca | float | ≥ 0 | m³ | calculado | Suma de F1 en roca |
| V_relleno[s] | float | ≥ 0 | m³ | calculado | Relleno hecho con tierra de ese tipo |

El total `Σ excedente[s]` dice si sobra o falta tierra. El reparto por tipo sale de la reserva de la regla 4, que es determinista: un tipo puede salir negativo y otro positivo, porque un relleno completa con el otro tipo lo que falta del pedido. El plano lo muestra como previsto, con el estado de los acopios en ese momento.

**Rango de salida:** excedente positivo va al acopio; negativo es tierra que hay que traer (regla 4). La piedra no rellena (regla 7).
**Ejemplo:** una charca de 300 m³ de limo junto a un dique de 250 m³ deja 50 m³ de limo al acopio.

### F3. Trabajo de un tramo

La fórmula se define como:

`trabajo = V_corte_tierra × horas_excavar_m3 + V_corte_roca × horas_excavar_m3 × factor_trabajo_roca + V_relleno × horas_rellenar_m3 + A_muro × horas_muro_m2[material] + n_plantas × horas_retirar_planta`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| horas_excavar_m3 | float | 0,5–8 | h/m³ | data/ | Trabajo por metro cúbico excavado en tierra |
| factor_trabajo_roca | float | 2–20 | — | data/ | Cuántas veces cuesta más la roca |
| horas_rellenar_m3 | float | 0,2–4 | h/m³ | data/ | Trabajo por metro cúbico rellenado |
| horas_muro_m2[material] | float | 1–20 | h/m² | data/ | Trabajo por metro cuadrado de muro, según el material |
| A_muro | float | ≥ 0 | m² | calculado | Superficie de cara de muro del tramo |
| horas_retirar_planta | float | 0,1–8 | h | data/ | Trabajo de retirar una planta |
| n_plantas | int | ≥ 0 | — | calculado | Plantas en la huella del tramo |

**Rango de salida:** ≥ 0 horas de trabajo de un colono. No incluye llevar la tierra (regla 4: lo cobra transporte). Lo que cambie el rendimiento de cada colono (habilidad, herramientas) es de `colonos/trabajo` y `construccion/obras`, no de aquí.
**Ejemplos:** la zanja de F1 (207 m³ en tierra, 2 h/m³) cuesta unas 414 horas, unos 52 días-colono de 8 horas. Un tramo con 10 m³ de tierra, 5 m³ de roca, 20 m³ de relleno y 8 m² de muro de madera cuesta 20 + 60 + 20 + 16 = 116 h.

### F4. Talud sin muro

La fórmula se define como (sobre una ladera uniforme, en la dirección perpendicular al borde):

`ancho_talud = Δh / (tan(θ) − tan(θ_terreno))` si `tan(θ) > tan(θ_terreno)` y el resultado no pasa de `ancho_talud_max_m`; si no, el talud no aterriza.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| Δh | float | ≥ 0 | m | calculado | Desnivel en el borde del encargo |
| θ = angulo_talud_max_grados[sustrato] | float | 10–90 | ° | data/ | Pendiente máxima que aguanta el sustrato (regla 8: por estrato en el corte, la menor de todos en el relleno) |
| θ_terreno | float | (−90, 90), abierto | ° | calculado | Pendiente del terreno actual hacia fuera del encargo, positiva si va en el mismo sentido que el talud (baja, en un relleno; sube, en un corte) |
| ancho_talud_max_m | float | 10–200 | m | data/ | Ancho máximo de un talud; por encima, no aterriza |

Casos:
- **Roca (θ = 90°):** el ancho es 0 por definición; no se calcula con la tangente.
- **Corte que atraviesa varios estratos:** el ancho es la suma de los de cada estrato, `Σ t_i / (tan(θ_i) − tan(θ_terreno))`, con `t_i` el espesor vertical del estrato dentro del corte en el borde (`Σ t_i = Δh`). Vale cuando los estratos son paralelos a la ladera, con su espesor medido en vertical, como los entrega generación: en cada estrato, el talud sube respecto al límite del estrato siguiente a razón de `tan(θ_i) − tan(θ_terreno)`, así que la altura que gana el terreno ya está descontada (revisión del 2026-11-23, tercera). Si algún estrato de tierra no cumple `tan(θ_i) > tan(θ_terreno)`, el talud no sale nunca de ese estrato y no aterriza.
- **Terreno irregular o estratos no paralelos** (tras otras obras, por ejemplo): manda la regla 8. El talud sale del borde y, en cada punto, sube con el ángulo del estrato que atraviesa a esa altura en esa columna, hasta encontrar el terreno; si no lo encuentra antes de `ancho_talud_max_m`, no aterriza. Esta fórmula es su caso de ladera uniforme.
- **Relleno con muro** (el talud que va encima de un muro en un relleno, regla 9): está dentro del área y no busca el terreno; su ancho es `(Δh − h_muro) / tan(θ_min)`, con θ_min el menor ángulo de tierra (F5).

**Rango de salida:** de 0 (roca, o Δh = 0) a `ancho_talud_max_m`; sin solución cuando el terreno es tan empinado como el talud o más, o cuando el ancho pasaría del máximo (no construible sin muro). El mínimo de 10° en `data/` evita los anchos desmesurados en llano.
**Ejemplos:** 2 m de desnivel en limo a 25° dan 4,29 m de talud en llano; en un relleno sobre una ladera que baja a 20°, 19,5 m; sobre una que sube a 20°, 2,41 m. Sobre una ladera que baja a 30°, no aterriza; sobre una que baja a 24,99°, el ancho pasaría de 9000 m y tampoco aterriza. Con `ancho_talud_max_m` = 50, ese relleno aterriza si la ladera baja 23,08° (49,77 m) y no si baja 23,09° (50,03 m); el límite está en unos 23,089°.
Un corte de 3 m (1 m de limo a 25° sobre grava a 35°) en una ladera que sube 20°: 2 / (0,7002 − 0,3640) = 5,95 m en la grava más 1 / (0,4663 − 0,3640) = 9,77 m en el limo, 15,72 m en total. En llano, con 1 m de limo, 1 m de roca y 1 m de grava de arriba abajo: 1,43 m en la grava, 0 en la roca (una pared de roca de 1 m a media altura) y 2,14 m en el limo, 3,57 m en total.

### F5. Muro

La fórmula se define como:

`h_muro = min(Δh_borde, altura_muro_max_m[material])` · `material = A_muro × material_muro_por_m2[material]`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| Δh_borde | float | ≥ 0 | m | calculado | Desnivel del borde |
| h_muro | float | ≥ 0 | m | calculado | Altura del muro |
| altura_muro_max_m[material] | float | 0,5–5 | m | data/ | Altura máxima por material (madera, piedra) |
| material_muro_por_m2[material] | float | 0,05–1 | m³/m² | data/ | Material por metro cuadrado de cara; es también su espesor en planta (regla 9) |
| A_muro | float | ≥ 0 | m² | calculado | Suma a lo largo de la línea de longitud × h_muro en cada punto (en ladera, el desnivel varía) |

**Rango de salida:** si `Δh_borde − h_muro` > 0, ese resto lleva talud encima, medido desde la coronación, y el plano lo muestra como un ajuste ("ajustada" en `interfaz/herramientas-de-trazado`, regla 3).
- En un corte sube hacia fuera con F4; si no aterriza, esa parte no es construible.
- En un relleno queda dentro del área (regla 9), con ancho `(Δh_borde − h_muro) / tan(θ_min)`; si no cabe en el área o pasa de `ancho_talud_max_m`, esa parte no es construible.

Donde `Δh_borde` = 0 no hay muro.
**Ejemplos:** 30 m de muro de piedra de 1,5 m dan 45 m²; con 0,5 m³/m², son 22,5 m³ de piedra. Con 4 m de desnivel en piedra (máximo 3 m), el muro mide 3 m y encima va 1 m de talud: 2,14 m de ancho en limo. Un relleno de 20 m con muro de piedra de 3 m pide 17 / tan 25° = 36,46 m de talud dentro del área: en un área de menos de 36,46 m de fondo, esa parte no es construible.

## Casos límite

- **Si dos encargos se solapan** (sus huellas, regla 8): el segundo no es construible, salvo entre los encargos de un mismo lote de terraza (regla 10) o los de un mismo camino, que forman un grupo: comparten el balance de tierra como un lote, pero se cancelan por tramo (`logistica/caminos`, regla 6; elección del usuario, 2026-11-23). Tampoco solapan, en las celdas de un nodo, los encargos de dos caminos que lo comparten (`logistica/caminos`, regla 6). Hay que cancelar el que está en curso o esperar a que termine (elección del usuario, 2026-11-21). Huellas que se tocan sin compartir ninguna celda no se solapan. Un encargo en Cerrando solapa con su huella reducida (regla 12).
- **Si un encargo no cambia nada** (altura objetivo igual a la actual): trabajo 0, y se da por terminado al confirmarlo. La herramienta no deja confirmarlo (`interfaz/herramientas-de-trazado`, regla 5); este caso queda para encargos de un mod o del modo de validación.
- **Si un tramo de corte está en un cauce que no es el del río:** espera bajo agua mientras el cauce lleve agua visible, y se excava cuando se seca (regla 14). El plano avisa de los tramos que están bajo el agua.
- **Si un tramo deja una depresión sin salida:** se convierte en charca por las reglas de `agua/hidrologia`.
- **Si una excavación conecta con agua que ya existe:** el tramo que abre la conexión es el último de los cortes (regla 3), y el agua entra al terminarlo, no antes. Los rellenos que esperan su tierra van después, aunque queden bajo agua. Una conexión con el río llega hasta su orilla (regla 14). Con varias conexiones (un canal entre el río y una charca, por ejemplo), al terminar la primera las demás ya no pasan a Bajo agua y se excavan con el agua que entró (regla 3, punto 4).
- **Si una charca que no se seca queda dentro del área de un corte:** sus tramos esperan bajo agua, con su marca y el aviso de la regla 15, hasta que se seque o el jugador cancele; desviar el agua es cosa de otro encargo (regla 14).
- **Si un muro de piedra espera la piedra de un corte de su encargo:** ese corte va antes que el muro (regla 3, punto 2), aunque toque agua: nunca es tramo de conexión. Si la piedra no alcanza ni con los acopios y las existencias, el muro queda "esperando material" (reglas 9 y 15).
- **Si la huella de un encargo toca un muro terminado o una pared de roca ajenos:** no es construible (regla 9).
- **Si el jugador no ha colocado ningún acopio:** se crea uno automático (regla 5).
- **Si un acopio se llena:** lo que no cabe va al siguiente más cercano y, si no hay sitio en ninguno, a uno automático nuevo (regla 5).
- **Si se mezcla tierra de distintos sustratos:** cada metro cúbico conserva su sustrato y su suelo; el relleno forma un estrato por tipo, en el orden de la regla 6.
- **Si un muro tendría que ser más alto que su máximo:** el muro se hace de la altura máxima y el resto lleva talud encima, con su coste y su huella (F5).
- **Si el talud no aterriza** (ladera tan empinada como el talud o más): esa parte no es construible sin muro (regla 8).
- **Si se cancela con tierra en camino o reservada:** lo reservado que no ha salido vuelve a su origen, sin moverse; lo que va en camino termina en el acopio más cercano al punto donde esté (regla 12). Cancelar no transporta nada gratis.
- **Si se cancela una terraza después de levantar sus muros y antes de cavar o rellenar a su lado:** esos muros se retiran y su material va al acopio (regla 12, muro sin lados).
- **Si se quiere colocar un edificio en la huella de un encargo sin terminar:** no se puede (regla 11).
- **Si se cancela un encargo a medias:** los bordes verticales se cierran con talud, cortando el lado alto sin terminar o rellenando el lado bajo (regla 12).
- **Si un cierre no se puede hacer** (bajo agua o en el cauce del río, sin tierra, entre dos caminos, con un talud que no aterriza o sobre algo que no se puede pisar, también un acopio): el borde queda como escalón abierto, con su marca y su aviso, y el encargo termina de cancelarse (regla 12). El escalón se puede consultar y desaparece cuando otra obra deja el borde sin desnivel vertical.
- **Si el encargo toca el margen de la entrada o la salida del río:** no es construible (regla 11).
- **Si hay colonos sobre un tramo cuando cambia su altura:** se recolocan encima del terreno nuevo. Cómo, lo decide quien los mueve.
- **Si un encargo se queda sin tierra y no hay de dónde traerla:** sus tramos de relleno siguen en "esperando tierra" hasta que la haya, con su marca en el mundo y el aviso de la regla 15. Nada se rellena con tierra inventada.
- **Si el agua sube sobre un tramo de relleno:** sigue (regla 14).

## Dependencias

**Terraformación depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (borrador) | Fuerte | Altura y columna de estratos iniciales; mapa estático del agua y puntos de entrada y salida del río | — |
| agua/hidrologia (borrador) | Fuerte | Cambios de altura → respuesta; lámina de agua → tramos bajo agua | — |
| construccion/obras | Fuerte | Ejecuta los tramos dentro del orden mínimo | Modo de validación: aplica directamente, en el orden mínimo (ciclo 7 del mapa de sistemas) |
| produccion/recursos-y-materiales | Fuerte | Tierra, piedra y madera; existencias de la colonia | Provisional: IDs `tierra`, `piedra` y `madera` en `data/`; en validación, las existencias son las que fija el escenario |
| logistica/transporte | Fuerte | Llevar la tierra, la piedra y el material, con su coste | En validación, se mueven sin transporte ni coste |
| mundo/suelo | Débil | Propiedades que viajan con la tierra; capa fértil | Hasta que exista, solo viajan el sustrato y la marca "con suelo" |
| ecologia/vegetacion | Débil | Producto de las plantas retiradas | Provisional: leña por planta en `data/` |
| logistica/caminos, construccion/edificios | Débil | Restricciones de la regla 11 | — |
| interfaz/avisos | Débil | Avisos de obra parada (regla 15) | Sin aviso; la marca en el mundo basta |

**Dependen de terraformación:** agua/hidrologia (responde a los cambios), agua/obras-hidraulicas, logistica/caminos, produccion/zonas, construccion/edificios, mundo/suelo, interfaz/herramientas-de-trazado (base) e interfaz/capas-de-informacion. Generación, hidrología, caminos y herramientas de trazado ya la nombran; los demás tendrán que hacerlo cuando tengan especificación.

## Parámetros (van a data/)

Valores propuestos; se revisan tras el spike y con las especificaciones de obras y trabajo.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `tamano_tramo_m` (múltiplo de la celda) | 4 | 2–16 | El agua cambia a saltos grandes | Muchas ediciones al render (R-06) | Regla 3 |
| `espesor_capa_m` | 1 | 0,3–3 | Raramente aflora el fondo; cuesta mucho hacer capa fértil | Cualquier zanja destruye la capa fértil | Regla 6, suelo |
| `horas_excavar_m3` | 2 | 0,5–8 | Terraformar es inviable | Deja de ser "lenta y costosa" | F3 |
| `horas_rellenar_m3` | 1 | 0,2–4 | Rellenar cuesta más que excavar | — | F3 |
| `factor_trabajo_roca` | 6 | 2–20 | La roca es intocable | Da igual excavar roca o tierra | F3, regla 7 |
| `horas_muro_m2` (madera / piedra) | 2 / 4 | 1–20 | Nadie hace terrazas | Muros gratis | F3 |
| `horas_retirar_planta` | 1 | 0,1–8 | Nadie terraforma en el bosque | Tala gratis con cualquier encargo | F3, regla 13 |
| `angulo_talud_max_grados` (grava / arena / limo / arcilla / roca) | 35 / 30 / 25 / 40 / 90 | 10–89 en tierra; 90 solo en roca | Paredes de tierra irreales | Taludes enormes | F4, regla 8 |
| `ancho_talud_max_m` | 50 | 10–200 | Huellas enormes en ladera | Laderas suaves que piden muro | F4, regla 8 |
| `altura_muro_max_m` (madera / piedra) | 1,5 / 3 | 0,5–5 | Muros irreales | Terrazas imposibles en ladera | F5 |
| `material_muro_por_m2` (madera / piedra), en m³ | 0,1 / 0,5 | 0,05–1 | Muros carísimos y gruesos | Muros casi gratis | F5, regla 9 |
| `margen_borde_rio_m` | 50 | 20–200 | Mucho terreno intocable | Se puede bloquear la entrada del río | Regla 11 |
| `capacidad_acopio_m3` | 2000 | 200–20000 | Montones enormes | Acopios por todas partes | Regla 5 |
| `histeresis_bajo_agua_m` | 0,02 | 0,01–0,1 | Tramos que siguen parados con poca agua | Tramos que parpadean | Regla 14 |
| `dias_atasco_aviso` | 5 | 1–30 | El jugador se entera tarde | Avisos por esperas normales | Regla 15 |

## Requisitos visuales y sonoros

- **Plano:** el terreno objetivo se ve superpuesto y translúcido sobre el actual. Corte, relleno y taludes añadidos se distinguen con rayados o flechas, no solo con color (lo detalla `interfaz/herramientas-de-trazado`).
- **Obra en curso:**
  - los tramos terminados cambian de altura de una vez en la simulación; la vista puede suavizar el cambio con una transición corta (el coste de render lo decide el spike R-06);
  - los colonos cavan;
  - los montones de acopio crecen y menguan según su volumen;
  - un tramo bajo agua, uno esperando tierra y uno esperando material llevan en el mundo su icono y su patrón propios (regla 15); la marca de un tramo bajo agua se dibuja por encima del agua;
  - un encargo en Cerrando, un encargo bloqueado y un escalón abierto llevan también su marca propia (reglas 12 y 15).
- **Estratos a la vista:** en una zanja que pasa la capa se ve aparecer la grava del fondo, y la roca cortada se ve como roca.
- **Muros y paredes de roca:** se distinguen por material (madera, piedra, roca) con forma o textura propia, no solo con color.
- **Lo que necesita la vista:** altura y estrato superficial de cada punto; el encargo, con sus alturas objetivo, su huella y el estado de cada tramo; los acopios, con el volumen por tipo; los muros y paredes de roca, con su línea, sus cotas y su material; y los escalones abiertos, con su borde y su causa.
- **Sonido:** palas en tierra y picos en roca durante la obra. Lo especifica el sound-designer.

## Requisitos de interfaz

- **Herramientas:** nivelar (allanar), excavar, rellenar (elevar), muro, terrazas y plano inclinado (`interfaz/herramientas-de-trazado`, reglas 17–23). Cada una con:
  - un cuentagotas para tomar la altura objetivo (del lecho o de la superficie del agua) y un ajuste numérico (B: world-generation); la altura se lee también respecto a la superficie del agua de hoy cuando el área la toca;
  - las formas de `interfaz/herramientas-de-trazado`, regla 18;
  - la opción "respetar caminos" (regla 11), activada al abrir la herramienta.
- **Antes de confirmar:** corte, relleno y balance de tierra por sustrato (si sobra o falta), piedra producida, trabajo estimado, material de los muros, plantas que se retirarán y el acopio al que irá el excedente. Cada problema y cada aviso con la clase de la tabla de `interfaz/herramientas-de-trazado`, regla 3.
- **Durante la obra:** progreso por tramos, estados visibles en el mundo y en la ficha ("esperando tierra", "esperando material", "bajo agua", "cerrando" y "bloqueado") y botón de cancelar.
- **Escalón abierto:** se puede consultar en el mundo; dice su causa (agua, cauce del río, sin tierra, entre caminos, talud que no aterriza o lo que pisaría) y que se resuelve con otro encargo (regla 12). La ficha de un lote muestra el progreso de cada escalón.
- **Al cancelar un encargo empezado:** el diálogo dice qué cierre se encargará (metros de borde y trabajo estimado) y qué bordes quedarán como escalón abierto (regla 12), con una consulta que no cambia el estado.
- **Acopios:** se pueden colocar a mano (regla 5). Su ficha muestra el volumen por sustrato, con suelo o sin él, y la piedra, en texto.

📌 Interfaz: la herramienta de terreno está especificada en `docs/10-sistemas/interfaz/herramientas-de-trazado/`. La ficha del acopio y el aviso de obra parada son de `interfaz/avisos` y de las fichas, que aún no tienen especificación.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| mundo/generacion-del-mapa | Columna de estratos de cada punto (regla 6); altura inicial; mapa estático del agua y puntos de entrada y salida del río (regla 7); pendiente natural por debajo del menor ángulo de talud de tierra (F4, V6) | Reglas 3, 6, 7, 11 y 14 |
| agua/hidrologia | Respuesta a los cambios de altura (regla 13); `profundidad_visible_min_m` (regla 5); acuífero (regla 8) | Reglas 3, 14 y 17 |
| logistica/caminos | Caminos como borde duro o borrados en parte (su regla 12) | Regla 11 |
| interfaz/herramientas-de-trazado | Plano y estados (reglas 1 y 6), clases de validez (regla 3), subherramientas y formas (17–23), huella (22b) | Reglas 1, 2, 8, 11 y 12; Requisitos de interfaz |
| construccion/obras (sin especificación) | Ejecución de los tramos | Reglas 2 y 3 |
| produccion/recursos-y-materiales (sin especificación) | Tierra, piedra y madera | Reglas 4, 7 y 9 |
| logistica/transporte (sin especificación) | Transporte y su coste | Regla 4 |
| mundo/suelo (sin especificación) | Propiedades del suelo que viajan con la tierra; capa fértil | Regla 6 |
| ecologia/vegetacion (sin especificación) | Producto de las plantas retiradas | Regla 13 |

## Pendiente de arquitectura (→ ADR)

- **Del spike R-06:** coste de mandar al render cada tramo terminado (datos, malla y colisión); agrupar las ediciones por zona del terreno y por fotograma; dibujar el plano como proyección sobre el terreno.
- **Del spike R-01/R-04/R-06:** la celda (A_celda) y, con ella, el `tamano_tramo_m` razonable y la tolerancia de las comparaciones de pendiente y distancia.
- **Representación de muros y paredes de roca:** entidades sobre la rejilla del terreno y su costura con él, también el muro con talud encima.
- **Representación del escalón vertical de tierra** (el temporal de la regla 8 y el escalón abierto de la regla 12): cara vertical como entidad, o rampa de una celda aceptada; y cómo lo ve hidrología.
- **Mapa estático del agua** que entrega generación (regla 3, punto 4, y regla 14) y **orden fijo de las celdas** de un tramo (regla 4).
- **Guardado e invalidación de las entidades** (muros, paredes de roca, escalones abiertos, acopios y marcas), no solo del terreno.
- **Representación de la columna de estratos** de cada punto.
- **Unidades de volumen** que hagan exacto el balance de tierra.
- **Clave canónica de los comandos de un mismo paso** (regla 16), para que el orden de llegada no cambie los identificadores.
- **Huella del acopio** en planta según su capacidad.
- **Frontera con `agua/obras-hidraulicas`:** canales más finos que la celda como objetos sobre el terreno (R-04, R-06).
- **Guardado del terreno editado:** semilla más ediciones, o cambios por zona. Lo comparte con `mundo/generacion-del-mapa`.
- **Invalidación** de lo que depende del terreno al cambiar un tramo: plantas, colisión y rutas.

## Preguntas abiertas

Ninguna. Las decisiones de las revisiones de diseño primera, segunda y tercera (2026-11-23) están en las reglas y en `revisiones.md`.
