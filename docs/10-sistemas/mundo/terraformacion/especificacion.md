---
titulo: Terraformación
sistema: mundo/terraformacion
estado: aprobado
fecha: 2026-11-26
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
---

# Terraformación

## Resumen

Permite al jugador allanar, excavar, elevar y levantar muros (con atajos para terrazas y planos inclinados) mediante encargos que los colonos ejecutan por tramos. Cada tramo terminado cambia el relieve para siempre y el agua lo sigue. La tierra ni se crea ni se pierde: se excava, se acopia y se rellena con su sustrato y su suelo, estrato a estrato. La roca sale como piedra.

> **Referencia rápida** — Capa: `Funcionalidad` · Prioridad: `MVP (bloque fundacional, completa)` · Depende de: `mundo/generacion-del-mapa, agua/hidrologia, construccion/obras (modo de validación), produccion/recursos-y-materiales, logistica/transporte (contrato confirmado), interfaz/ciclo-de-luz (débil, marcas de noche)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal`

## Origen en la descripción

- §4 Terraformación: allanar, excavar, elevar, terrazas y muros verticales, con trabajo de colonos; lenta, costosa y permanente.
- §4: las herramientas de trazado de caminos, canales y terreno son una parte fundamental del juego.
- Pilar 3 (nada desaparece): toda intervención tiene consecuencias.
- Mapa de sistemas: terraformación completa en el MVP y parte del bloque fundacional (usuario, 2026-11-21).

## Visión general

La terraformación permite al jugador cambiar el relieve del valle de forma permanente: allanar, excavar, elevar, hacer terrazas con muros de contención y abrir zanjas (§4; B: world-generation, "Terraformación"). El jugador no mueve tierra: dibuja el terreno que quiere, con una altura objetivo, y los colonos lo ejecutan con trabajo y herramientas a través de `construccion/obras`. Es lenta, costosa y permanente.

La tierra no aparece ni desaparece (pilar 3; elección del usuario, 2026-11-21). Lo excavado es tierra, o piedra si es roca, y hay que llevarla a algún sitio. Elevar o rellenar consume tierra traída de otra parte. La tierra lleva consigo su sustrato y su suelo: subir la capa fértil de la llanura a una terraza es posible, pero deja más pobre el sitio de donde sale (elección del usuario, 2026-11-21).

Cada cambio de altura entra en vigor en cuanto se termina una parte de la obra, y el agua lo sigue (`agua/hidrologia`, regla 15). Una zanja más baja que el terreno se convierte en cauce, una depresión retiene agua y un terraplén la contiene: es lo que hace la simulación del agua con la forma del terreno, no objetos que cree la obra. Por eso es una de las herramientas centrales del juego.

La tierra suelta no se sostiene en vertical: un talud sin muro se queda con la pendiente que aguanta su material. Las paredes verticales necesitan un muro de contención de madera o piedra, que es parte de la terraformación (elección del usuario, 2026-11-21). La roca sí se sostiene en vertical.

Los canales más estrechos que la resolución del terreno no son terraformación sino `agua/obras-hidraulicas`, que los trata como objetos sobre el terreno. Es la propuesta del análisis R-04/R-06, a confirmar con el spike. En el MVP el agua no erosiona el terreno.

## Fantasía del jugador

El jugador dibuja el terreno que quiere y ve cómo los colonos lo hacen real, tramo a tramo. Lo satisfactorio llega cuando la última parte de una zanja se abre y el agua entra sola, siguiendo el camino que él trazó (pilar 1; pilar 2: no se ordena al agua, se cambia el relieve). La tierra que sale de excavar una hondonada levanta el terraplén de al lado: nada se tira, todo va a algún sitio (pilar 3).

A largo plazo, la terraformación es la firma de la colonia en el paisaje. Una ladera aterrazada, levantada escalón a escalón durante años, con sus muros de piedra y su verde en cada nivel, cuenta desde lejos cuánto trabajo hay detrás y que ese trabajo es permanente (B: world-generation, "Construir terrazas en pendientes").

Momento de referencia: el jugador baja la altura objetivo de una franja de la llanura, los colonos cavan y, al terminar el último tramo, el agua del meandro abandonado vuelve a correr hacia los campos.

## Diseño detallado
### Reglas

1. **Herramientas** (B: world-generation, "Terraformación"):
   - **Allanar:** iguala un área a la altura objetivo.
   - **Excavar:** baja hasta la altura objetivo. Una zanja es una excavación alargada. No es un concepto propio del mundo: al terminar, solo queda el terreno con su forma y sus estratos, como lo deja cualquier otra herramienta (regla 11, "Sin marcas en el terreno").
   - **Elevar:** sube hasta la altura objetivo.
   - **Muro de contención:** una pared vertical en un borde. Un encargo de área puede llevar muro en su borde en vez de talud. Dibujado solo (muro suelto), es un escalón lineal: el mismo encargo incluye el muro y el corte o el relleno de sus dos lados (regla 9). También puede ser un **muro libre**, sin desnivel que sujetar todavía (regla 9a).
   - **Editar muro:** sobre un muro terminado, subirlo, bajarlo, recortarlo, ampliarlo o apilar otro encima (reglas 9b y 9c).
   - **Terrazas (atajo):** sobre una ladera, genera de una vez los encargos de allanar, elevar y muro para una serie de escalones con la altura que elija el jugador. Es solo una forma de dibujar más rápido (regla 10).
   - **Plano inclinado (atajo):** un encargo cuya altura objetivo varía entre dos bordes (`interfaz/herramientas-de-trazado`, F1). Su superficie de tierra cumple la regla 8 como cualquier otra.

   La altura objetivo se toma de un punto del mapa y se ajusta a mano (B: world-generation). En pantalla, allanar y elevar se llaman "nivelar" y "rellenar" (`interfaz/herramientas-de-trazado`, regla 17); en esta especificación, "rellenar" es además la operación de poner tierra en una celda, sea cual sea la herramienta.
2. **Encargo y lote.** Lo que el jugador confirma es un encargo: un área con la altura objetivo de cada punto. Mientras no se confirma es un plano de la herramienta (`interfaz/herramientas-de-trazado`, regla 1), y la simulación no lo conoce. Lo ejecuta `construccion/obras` con colonos. En el modo de validación (ciclo 7 del mapa de sistemas) se aplica directamente, sin colonos, en el orden de la regla 3. Los encargos que genera la herramienta de terrazas forman un **lote** (regla 10).
3. **Por tramos** (orden mínimo: revisión del 2026-11-23, primera; elección del usuario, 2026-11-23).
   - El encargo se divide en tramos de `tamano_tramo_m`, que es un múltiplo entero de la celda del terreno. Un tramo sin cambios no se crea. Un tramo con corte y relleno se trata como dos tramos, primero su corte y después su relleno.
   - Cada tramo terminado cambia la altura de una vez. El cambio se aplica en la fase 1 de un paso y el agua de la fase 2 de ese mismo paso, que es el paso hidrológico siguiente, ya lo ve (`agua/hidrologia`, regla 15; `partida/tiempo`, regla 12; ver "Cadencias").
   - Obras decide el orden de los tramos (quién y cuándo), dentro de este orden mínimo:
     1. Las plantas de un tramo se retiran antes de que cambie (regla 13), los montones sueltos de su huella se trasladan antes (regla 13), y los acopios y los almacenamientos que pisa su huella se vacían antes con su tramo de vaciado (regla 5).
     2. Un muro va antes que los tramos cuyas celdas tocan su línea (regla 9). Excepción: si un muro de piedra espera piedra y hay un corte de roca pendiente de su mismo encargo, lote o grupo de camino, ese corte va antes que el muro, dé o no toda la piedra que el muro pide (revisión del 2026-11-23, segunda y cuarta; elección del usuario). Esta excepción manda sobre el punto 4: un corte que da piedra a un muro nunca es tramo de conexión, pero si al terminar deja entrar agua cuenta como apertura (punto 4) (revisión del 2026-11-23, tercera y cuarta).
     3. Un tramo de relleno solo empieza con su tierra reservada (regla 4). Mientras el encargo, su lote o su grupo de camino tenga tramos de corte pendientes, obras los ejecuta antes que los de relleno que esperan esa tierra.
     4. **Conexión con el agua** (revisión del 2026-11-23, segunda y tercera; elección del usuario, 2026-11-23).
        - Un tramo de conexión es un tramo de corte con alguna celda vecina (también en diagonal) de una celda de agua fuera de la huella del encargo. Celdas de agua son, al confirmar, las del mapa estático del agua que entrega `mundo/generacion-del-mapa` (cauce del río, ramblas, meandros y charca inicial; su regla 7), que es un mapa de celdas por su forma, no de masas de agua; y, durante la obra, también las que tengan agua visible (`profundidad_visible_min_m`, `agua/hidrologia`, regla 6). Un tramo que pasa a ser de conexión ya no deja de serlo; si ya estaba en ejecución, termina sin reordenarse. Un tramo de relleno nunca es de conexión.
        - La conexión es el último de los tramos de corte ejecutables del encargo, lote o grupo de camino, para que el agua no inunde lo que queda por cavar: si los únicos cortes que quedan, además de las conexiones, están Bajo agua (agua dentro del área que solo la conexión puede vaciar, por ejemplo), la conexión va (revisión del 2026-11-23, cuarta). Si hay varias, van al final por identificador. Los rellenos que esperan su tierra van después: se puede rellenar bajo agua (regla 14).
        - **Apertura.** Desde que termina el primer tramo del encargo, lote o grupo que deja entrar agua de fuera de su huella (un tramo de conexión, o el corte de roca del punto 2 si toca agua), sus demás tramos de corte ya no pasan a Bajo agua, y los que lo estaban salen de ese estado: el agua que les llega es la que abrió su propia obra (regla 14; elección del usuario, 2026-11-23; ampliada en la revisión del 2026-11-23, cuarta).
        - **Aviso de conexión** (decisión del usuario, 2026-11-25). Si al validar el plano alguna celda de agua vecina de un tramo que abrirá el agua (un tramo de conexión, o el corte de roca del punto 2) tiene agua visible hoy, el plano avisa de que el agua entrará cuando termine ese tramo, con la apertura: al final de los cortes si es una conexión, y antes del muro si es el corte de roca. No es una predicción: es el efecto seguro del plan del jugador sobre el agua que ya está ahí, como la pasarela borrada (regla 11). No cambia la validez del encargo y, como depende del agua de hoy, es una nota que no cuenta en la revalidación al confirmar (`interfaz/herramientas-de-trazado`, regla 4) (séptima revisión). Un aviso por encargo o lote. Si la celda de agua vecina está seca hoy (una rambla sin agua, por ejemplo), no hay aviso de agua: la conexión solo fija el orden.
   - En el modo de validación, el orden es el mismo, y dentro de cada paso, por identificador de tramo.
4. **Balance de tierra (pilar 3; elección del usuario, 2026-11-21).**
   - Excavar produce tierra, en metros cúbicos. La tierra de un tramo de corte está disponible al terminar ese tramo.
   - Elevar y rellenar consumen tierra.
   - Dentro de un mismo encargo, de un mismo lote de terraza o del grupo de un mismo camino, la tierra excavada va directamente a sus tramos de relleno (elección del usuario, 2026-11-23). Solo el excedente va al **acopio**.
   - **Tierra comprometida** (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23). La tierra de un corte terminado queda comprometida con su encargo, lote o grupo de camino mientras les queden tramos de relleno sin reserva. Al terminar el corte, queda libre en el acopio solo lo que pasa de lo que esos tramos piden todavía; el resto espera en el acopio con sitio más cercano a la obra, o en uno automático junto a ella (regla 5), reservado para ellos: ocupa capacidad y se ve, pero ningún otro encargo puede reservarlo. Queda libre cuando ya no quedan tramos de relleno sin reserva, cuando el encargo se cancela o termina, o cuando sus tramos de relleno llevan `dias_atasco_aviso` días seguidos parados por una causa que no es un corte pendiente de su encargo, lote o grupo (decisión del usuario, 2026-11-23).
   - **Piedra comprometida** (revisión del 2026-11-23, cuarta). La piedra de un corte de roca terminado queda comprometida, de la misma forma, con los muros de piedra de su encargo, lote o grupo de camino que aún no tienen su material reservado; solo lo que pasa de lo que piden queda libre.
   - Si falta tierra, el tramo de relleno espera ("esperando tierra") hasta que se le reserve tierra de un acopio o de otra excavación terminada.
   - **Reserva** (revisión del 2026-11-23, segunda y tercera; elección del usuario, 2026-11-23):
     - un tramo de relleno reserva de una vez todo su volumen, o nada; los tramos que esperan se sirven por orden de identificador;
     - puede juntar varias fuentes: primero la tierra comprometida de su encargo, lote o grupo, por identificador del corte; después los acopios, del más cercano al centro del tramo al más lejano, en línea recta, y si empatan por identificador (regla 5);
     - no toma nada de un acopio con agua (regla 5), tampoco la tierra comprometida que espera en él: se salta, como al dejar el excedente (decisión del usuario, 2026-11-25, pregunta 8, opción a). Si la tierra que falta solo está en acopios con agua, el tramo queda Esperando tierra;
     - qué tierra: en cada celda, los últimos `espesor_capa_m` del relleno (o todo, si es menos) piden tierra con suelo y el resto tierra sin suelo; si del tipo pedido no hay bastante, contando todas las fuentes juntas, se completa con el otro. Dentro de cada grupo, por identificador de sustrato. Las celdas del tramo se sirven en un orden fijo, el mismo en todas las ejecuciones (→ ADR), así que, si la tierra con suelo no alcanza para todas, siempre la reciben las mismas. Así un dique no entierra la tierra fértil si hay otra.
   - Ni se crea ni se pierde tierra. El balance es exacto por sustrato y por tierra con suelo o sin él (→ ADR: unidades de volumen sin error acumulado).
   - El coste de llevar la tierra según la distancia no está en la F3: lo pone `logistica/transporte` (elección del usuario, 2026-11-23) para lo que pide como pedido de entrega, traslado o vaciado (contrato confirmado, su regla 8; aplicado 2026-11-30). **La tierra de un corte a los rellenos del mismo encargo** (tránsito directo, recursos, regla 9) la llevan los **constructores del tramo**, dentro del coste de transporte de su F3, con la capacidad de carga de F1 y F2 de transporte como referencia común (pregunta 9 de transporte).
5. **Acopios** (elección del usuario, 2026-11-23).
   - Un acopio es un montón visible en el suelo que guarda tierra, por sustrato y con suelo o sin él, piedra y la madera de los muros cancelados (regla 12; elección del usuario, 2026-11-23) y, al cancelar una pasarela, la madera de cualquier obra cancelada (`produccion/recursos-y-materiales`, 7a; decisión del usuario, 2026-11-26). Solo guarda materiales de obra: la madera, la leña y el residuo vegetal de las plantas retiradas no van al acopio (regla 13; decisión del usuario, 2026-11-26). Es un almacén, no terreno: no cambia el agua ni el agua lo cambia en el MVP.
   - Lo que guarda forma parte de las existencias de la colonia (`produccion/recursos-y-materiales`): la piedra y la madera de un acopio las puede reservar cualquier obra que las use, no solo los muros (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23).
   - Tiene una capacidad total de `capacidad_acopio_m3`, para todo lo que guarda, también lo comprometido (regla 4).
   - **Coste y retirada** (decisión del usuario, 2026-11-23). Preparar un acopio cuesta `horas_preparar_acopio` de trabajo: el que coloca el jugador es una pequeña obra, y el automático suma ese trabajo al tramo que lo crea. El jugador puede vaciar un acopio (su contenido libre se lleva, con transporte, a los demás acopios por cercanía, o lo reservan los rellenos) y retirar uno vacío y sin reservas, que deja libre su sitio. Así la tierra que sobra tiene un coste y no se guarda gratis (pilar 3).
   - **Dónde se coloca.** El jugador lo coloca donde quiera, salvo sobre un edificio, sobre un almacenamiento de `logistica/almacenamiento` (un acopio no se coloca sobre un almacenamiento; decisión del usuario, 2026-11-27), bajo el tablero de una pasarela o dentro de la huella de un encargo sin terminar (bajo el tablero: simétrico a que la pasarela no pasa sobre acopios por ahora, `logistica/caminos`, regla 9).
     - **Sobre un camino** sí se puede (decisión del usuario, 2026-11-25). Un acopio corta el paso en cualquier sitio, sobre un camino o fuera de él: sus celdas no se pueden recorrer mientras guarde algo, como cualquier obstáculo, y vuelven a recorrerse en cuanto se vacía (`logistica/caminos`, regla 8; decisiones del usuario, 2026-11-25 y 2026-11-26).
     - El camino no se borra, no se parte ni cambia de estado. El plano avisa del acopio colocado sobre un camino como efecto seguro del plan (`acopio_corta_camino`, `interfaz/herramientas-de-trazado`, regla 3).
   - **Acopio pisado por una obra** (decisión del usuario, 2026-11-25; sustituye «hace esa parte no construible, como un edificio»).
     - **Validez.** Un encargo nuevo cuya huella pisa un acopio es construible: la obra lo vacía antes de cambiar esas celdas, como retira las plantas (regla 13).
     - **Tramo de vaciado.** El vaciado es un tramo del encargo y va antes que los tramos cuya huella toca el acopio (regla 3, punto 1).
     - **Adónde va lo que guarda.** Todo lo que guarda, también lo reservado y lo comprometido, se lleva con transporte a los demás acopios por cercanía, y conserva sus reservas. Se salta los acopios con agua y los que estén en la huella de un encargo sin terminar. Lo que no cabe va a uno automático (reglas 4 y 5).
     - **Coste.** El del transporte, como «vaciar acopio».
     - **Con agua.** Mientras el acopio está con agua no sale nada de él. El tramo de vaciado está Bajo agua, con el criterio de lámina de la regla 14 sobre las celdas del acopio, y los tramos que dependen de él esperan.
     - **Al terminar.** Ya vacío, el acopio se retira, también si lo colocó el jugador, y su sitio queda para la obra.
     - Un acopio en la huella de un encargo sin terminar no recibe nada nuevo.
     - Se mantiene que dos encargos no se solapen (casos límite).
   - **Almacenamiento pisado por una obra** (decisión del usuario, 2026-11-27; `logistica/almacenamiento`, regla 14). Un encargo nuevo cuya huella pisa celdas de un almacenamiento (una pila o un almacén de `logistica/almacenamiento`) es construible, como con un acopio: la obra lo vacía antes de cambiar esas celdas, con un **tramo de vaciado** que va antes que los tramos cuya huella toca el almacenamiento (regla 3, punto 1). Lo que el almacenamiento tendría que dejar para caber en las celdas que le quedan, también lo reservado y lo comprometido, se lleva con transporte a otros almacenamientos con hueco, por cercanía y sin los que estén con agua o en huellas; lo que no cabe en ninguno va a la celda libre más cercana como montón. Con agua, el tramo de vaciado está Bajo agua (regla 14) y los tramos que dependen de él esperan. Al terminar el vaciado, esas celdas dejan de ser del almacenamiento (si eran todas, deja de existir). El dueño de lo que se lleva y de dónde cabe es `logistica/almacenamiento`.
   - **Acopio sobre un montón suelto** (propagación de `produccion/recursos-y-materiales`, revisión del 2026-11-26). Se puede colocar un acopio en celdas con montones sueltos. Al prepararlo, absorbe de cada montón, si cabe, solo la tierra y la piedra, que el acopio admite sin dudas de origen (primer punto de esta regla). La madera de un montón nunca la absorbe, porque un montón no guarda su origen (`produccion/recursos-y-materiales`, regla 4; decisión del usuario, 2026-11-26, pregunta 10, opción a); tampoco la leña ni el residuo vegetal. El resto se traslada fuera de sus celdas como cualquier montón de una huella (regla 13), porque no hay montón en una celda con acopio (`produccion/recursos-y-materiales`, regla 9).
   - **Sobre agua** (criterio del usuario, 2026-11-25: el juego valida la física, no el estado del agua). El agua de hoy no impide colocar un acopio: lo que cuenta es la orografía. Un acopio está **con agua** con el mismo criterio de lámina que un tramo bajo agua (regla 14), sobre las celdas de su sitio: entra cuando alguna tiene al menos `profundidad_visible_min_m` + `histeresis_bajo_agua_m` y sale cuando todas bajan de `profundidad_visible_min_m` (séptima revisión: sin histéresis, parpadearía). Mientras está con agua, los colonos no lo preparan ni dejan o sacan nada de él; lo que guarda sigue contando en las existencias de la colonia.
     - **Reservas** (decisión del usuario, 2026-11-25, pregunta 8, opción a). Una reserva nueva (de tierra, regla 4, o de material de un muro, regla 9) se salta los acopios con agua, igual que el excedente: de dónde se toma lo decide la simulación, como dónde pone el acopio automático. Lo que guardan tampoco se reserva a través de las existencias de la colonia. Si lo que falta solo está en acopios con agua, el tramo queda Esperando tierra o Esperando material, con su marca y su aviso (regla 15), y vuelve a reservar cuando el acopio sale de con agua. Una reserva hecha antes de que el acopio pase a con agua se mantiene, y su transporte espera a que el agua se vaya.
     - Lo que hay que dejar en un acopio (excedente, tierra y piedra comprometidas, vaciado, lo devuelto al cancelar y el material de un muro retirado) no va a uno con agua: se salta en el orden de cercanía, como si no tuviera sitio, porque ahí no se puede dejar nada (séptima revisión). Es una consecuencia de la simulación del agua, no un bloqueo.
   - **Celda libre y agua visible** (`produccion/recursos-y-materiales`, regla 9, pregunta 5a; decisión del usuario, 2026-11-26). Para la celda libre, «agua visible» significa una lámina del paso de al menos `profundidad_visible_min_m`: así una celda con un montón con agua nunca cuenta como libre.
   - **Lo que va a un acopio lejano** (recursos 7a; decisión del usuario, 2026-11-26). El excedente y la tierra comprometida que van a un acopio lejano nacen «en tránsito hacia el almacenamiento que declare su dueño», la cuarta manera de nacer de `produccion/recursos-y-materiales`.
   - El excedente va al acopio con sitio libre más cercano al centro del tramo que lo produce, en línea recta; si empatan, al de menor identificador. Si no cabe entero, se reparte por ese mismo orden. Una reserva se toma por el mismo orden de cercanía al tramo que la necesita, sin los acopios con agua, y puede juntar varios acopios (regla 4).
   - Lo que no cabe en ningún acopio va a uno automático nuevo, en el punto libre más cercano al centro del tramo que lo produce que esté fuera de la huella de cualquier encargo sin terminar, de edificios, de caminos y del agua visible (aquí el agua no valida nada: es dónde lo pone la simulación, para que se pueda usar en seguida). Es la única regla de creación (revisión del 2026-11-23, segunda); la tierra y la piedra comprometidas la usan igual (regla 4).
   - Un acopio automático que se queda sin contenido y sin reservas pendientes desaparece; uno colocado por el jugador se queda.
6. **Columna de estratos y suelo** (elección del usuario, 2026-11-21; columna: elección del usuario, 2026-11-23).
   - Cada punto tiene una columna de estratos, de arriba abajo, cada uno con su sustrato, su espesor y si lleva suelo. Al empezar la partida es la que entrega generación (`mundo/generacion-del-mapa`, regla 6): una capa con suelo de `espesor_capa_m` y un fondo sin suelo, que no tiene límite hacia abajo (por ejemplo, limo sobre la grava del antiguo lecho en la llanura). Una capa de roca no lleva suelo (regla 7). Un fondo de tierra sin límite es deliberado: excavarlo solo cuesta trabajo y transporte.
   - Excavar quita estratos desde arriba. Cada metro cúbico conserva su sustrato y su suelo, y así llega al acopio o al relleno. Al excavar más hondo que la capa, aflora el fondo.
   - **Desde arriba, primero lo rellenado** (ADR-0008, D3, opción A; propagación admin 2026-12-01). El techo de la capa de una celda se deriva de su altura y de su pila de rellenos: excavar (un tramo de corte o `extraer_celda` de minería) quita siempre primero la pila rellenada, de arriba abajo, y solo después el material original; nunca se quita material original mientras quede pila encima.
   - Rellenar añade estratos encima, con la tierra traída: primero la que no lleva suelo y encima la que sí, y dentro de cada grupo por orden de identificador de sustrato. Nunca se cambia el sustrato de un metro cúbico.
   - El suelo solo viaja con la tierra de los estratos que lo llevan; sus propiedades son de `mundo/suelo`, que las define: `mo_pct` (materia orgánica) y `ph`, atributos continuos de la tierra con suelo (`produccion/recursos-y-materiales`, regla 4; decisión del usuario, 2026-11-27). Lo excavado queda con lo que hay debajo, que es más pobre.
   - Un relleno de tierra con suelo forma capa fértil solo si la tierra con suelo desde la superficie suma al menos `espesor_capa_m`. Si no llega, la tierra conserva su suelo (vuelve a contar si se completa), pero `mundo/suelo` la trata como sin capa fértil.
7. **Roca (elección del usuario, 2026-11-21).**
   - **Qué es roca** (decisión del usuario, 2026-11-26, segunda revisión de `produccion/recursos-y-materiales`, opción 8a). Un estrato es de roca si su sustrato tiene `tipo` = `roca` en el catálogo de sustratos (`mundo/generacion-del-mapa`, regla 6), nunca por su nombre; los demás son tierra. Todo lo que esta especificación dice de la roca (y de la tierra, incluido el «menor `angulo_talud_max_grados` de tierra») vale para cualquier sustrato de ese tipo, también el que añada un mod. En el MVP, el único sustrato de tipo roca es `roca`.
   - Se excava con más trabajo que la tierra: `factor_trabajo_roca` veces en la roca de un afloramiento que está por encima de su base, y `factor_trabajo_roca_macizo` veces, que es mayor, en la demás roca: la que queda por debajo de la base de un afloramiento, también cuando el afloramiento ha desaparecido, y la de mesetas, colinas y laderas (decisión del usuario, 2026-11-25, quinta revisión; por debajo de la base, decisión del usuario, 2026-11-25, pregunta 5, opción b). Así los afloramientos dan la piedra más barata y finita: al agotarse, la roca de debajo cuesta lo mismo que la de una meseta, y rebajar una meseta en extensión no la abarata (`mundo/generacion-del-mapa`, regla 4 y D4). Qué celdas son de afloramiento y la cota de su base los fija generación y no cambian. En el MVP no exige herramienta; el requisito de herramienta de cantero entra con `produccion/herramientas` (elección del usuario, 2026-11-21).
   - Lo que sale es piedra, un recurso, y no tierra. Va comprometida a los muros de piedra de su encargo, lote o grupo (regla 4) y el resto al acopio (regla 5), de donde se sirven los demás muros de piedra (elección del usuario, 2026-11-23).
   - La piedra no sirve de relleno: sirve para construir, por ejemplo muros.
   - La roca no tiene fondo: se puede seguir excavando (elección del usuario, 2026-11-23), pero cada metro cúbico cuesta más trabajo cuanto más hondo está bajo la referencia de su celda (F3, `incremento_trabajo_roca_por_m`; decisión del usuario, 2026-11-23). En una celda de afloramiento, la referencia es la base del afloramiento, y la roca por encima de ella cuenta con profundidad 0; en las demás, la superficie inicial de la celda (decisiones del usuario, 2026-11-25). La referencia es fija por celda y no cambia con las obras, tampoco cuando el afloramiento desaparece. La base de un afloramiento la expone generación como dato fijo; la superficie inicial de las demás celdas la guarda terraformación al empezar la partida, tomada de la altura que entrega generación, porque esa altura cambia después con cada obra (`mundo/generacion-del-mapa`, "Datos que expone la generación"; alineación pedida por su revisión del 2026-11-25). Así la piedra nunca es gratis: la escasez la pone el trabajo, y los afloramientos de generación son el relieve que da la piedra más barata (`mundo/generacion-del-mapa`, regla 4).
   - Rebajar un afloramiento descuenta de su volumen solo la roca que se quita por encima de su base; excavar por debajo de la base o rellenar encima no lo cambia. Cuando ya no le queda roca por encima de la base, desaparece: deja de ser un afloramiento (su identificador y su volumen), pero su terreno y su roca siguen donde estaban (revisión del 2026-11-25, quinta).
   - La roca se sostiene en vertical. Una pared de roca excavada es una entidad del mundo, como un muro (regla 9), con el material "roca", sin coste de material (elección del usuario, 2026-11-23). Terminada, se trata como un muro terminado: solo impide el encargo que le quita el apoyo (regla 9). Solo es entidad la cara de roca que queda a la vista: la roca que atraviesa un corte a media altura y queda bajo un talud de tierra (F4) no lo es (revisión del 2026-11-23, cuarta).
   - Cortar la roca de una pared no le quita el apoyo: un encargo que, en las celdas que comparte con ella, corta roca (la de su lado alto o la de debajo) la rebaja o la retira, y al terminar cada tramo se recalcula la pared que queda. Así un afloramiento o una cantera se pueden seguir picando en varios encargos (decisión del usuario, 2026-11-25, quinta revisión).
8. **Taludes.** La tierra sin muro no puede tener más pendiente que `angulo_talud_max_grados` de su sustrato. El encargo añade solo el talud necesario en los bordes, y el plano lo muestra con su coste.
   - **Forma del talud** (revisión del 2026-11-23, primera; elección del usuario, 2026-11-23). El talud sale del borde del encargo con su ángulo hasta encontrar el terreno actual (F4).
     - En un corte, cada estrato que atraviesa lleva su propio ángulo: el perfil se quiebra en cada cambio de estrato, y en la roca es vertical.
     - En un relleno, el ángulo es el menor `angulo_talud_max_grados` de los sustratos de tierra definidos en `data/`, sea cual sea la tierra que llegue. Así la huella no cambia después de confirmar. Es una simplificación técnica, no una limitación de juego: la tierra que llegará no se conoce al validar, y el menor ángulo da siempre un talud que se sostiene (decisión del usuario, 2026-11-25: se mantiene como técnico, D4).
     - Si el talud no llega a encontrar el terreno (una ladera tan empinada como el talud o más, o un talud que mediría más de `ancho_talud_max_m`), esa parte no es construible sin muro (revisión del 2026-11-23, segunda: sin ese tope, una ladera casi tan empinada como el talud daría huellas de kilómetros). `ancho_talud_max_m` es un tope técnico, no una regla física: acota el cálculo y el tamaño de la huella (decisión del usuario, 2026-11-25: se mantiene como técnico, D3).
   - **Huella** (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22; precisada en su tercera revisión): hacia el terreno libre, los taludes y muros que añade un encargo quedan fuera del área dibujada. Contra un camino con "respetar caminos" (regla 11) quedan dentro del área, del lado del encargo, y se descuentan de lo que queda nivelado. La huella del encargo es el área más los taludes y muros que quedan fuera, y las restricciones de la regla 11, los acopios y el solape se comprueban con la huella. La huella de un lote de terraza es la unión de las de sus encargos (regla 10).
   - Una superficie nueva de tierra (la del interior de un plano inclinado, por ejemplo) más empinada que `angulo_talud_max_grados` de su sustrato y sin muro no es construible. Su pendiente es la mayor en cualquier dirección, no solo en los ejes de la rejilla. La ladera natural que el encargo no toca no cuenta. Su sustrato es, donde se rellena, el de menor ángulo de tierra, como el talud de relleno; donde se corta, el estrato que queda al descubierto (revisión del 2026-11-23, segunda). Así la validez no cambia después de confirmar.
   - **Cuándo se cumple.** La regla 8 se cumple al terminar el encargo. Mientras dura la obra, entre un tramo terminado y uno sin hacer puede haber un escalón vertical (elección del usuario, 2026-11-23). Al cancelar, ese escalón se cierra con un talud (regla 12).
   - **Consulta de aceptación de una extracción** (decisión del usuario, 2026-11-29, M28 de `produccion/mineria`). Terraformación ofrece una **consulta de solo lectura**: «¿aceptaría `extraer_celda` en esta celda y cuánto bajaría?». Responde sí o no (con el motivo: agua, talud que no aterriza, pared o muro al que quitaría el apoyo) y, si sí, cuántos metros bajaría la celda con las reglas de esta regla y de la 7; no cambia ningún estado, no reserva nada y solo es válida para la vecindad actual de la celda. Minería la usa para elegir celdas y estimar; `extraer_celda` sigue siendo el único comando que cambia el terreno y nunca amplía la huella con taludes: si al aplicarse ya no se acepta, se rechaza.
   - **Plataforma de una unión de caminos en ladera** (decisión del usuario, 2026-11-29, U1 de `logistica/caminos`). El plano de la plataforma de una unión no es horizontal: sigue la pendiente de la ladera, **horizontal de lado y en rampa en el sentido de la ladera** (el plano inclinado de esta regla, párrafo de la superficie nueva). El encargo de la unión lleva ese plano; su pendiente cuenta para `angulo_talud_max_grados` (superficie nueva de tierra) y para `pendiente_max_grados` del camino (caminos, regla 3), y el corte y el relleno que quedan frente al terreno se rigen por `ajuste_terreno_max_m` de caminos (en una ladera plana casi no hay diferencia).
9. **Muros de contención (elección del usuario, 2026-11-21).**
   - Permiten un desnivel vertical de hasta `altura_muro_max_m` según su material (madera o piedra).
   - Un muro es una entidad del mundo, no una altura del terreno: tiene su línea, el lado alto, su material y su estado. Su línea se divide en segmentos de una celda, cada uno con la cota de su base y la de su coronación, porque en ladera el desnivel varía. En planta ocupa las celdas por las que pasa su línea, sea cual sea su espesor: esas celdas forman parte de la huella, y "tocar" un muro es compartir alguna de ellas (revisión del 2026-11-23, cuarta).
   - Cuestan material por metro cuadrado de cara (`material_muro_por_m2`) y trabajo (`horas_muro_m2`), los dos según el material. Donde el desnivel es 0 no hay muro, salvo en un muro libre (regla 9a).
   - **Material** (revisión del 2026-11-23, segunda y tercera; elección del usuario, 2026-11-23). Un tramo de muro reserva su material como un relleno reserva su tierra (regla 4): todo o nada, y si no lo hay espera ("esperando material"). Puede juntar varias fuentes, por este orden: la piedra de un corte de roca de su mismo encargo, lote o grupo de camino, que le llega directamente (regla 3, punto 2); los acopios, por cercanía (regla 5), para gastar primero lo recuperado; y el resto de las existencias de la colonia, que define `produccion/recursos-y-materiales` y lleva `logistica/transporte`. Nunca de un acopio con agua (regla 5, pregunta 8).
   - Se construyen antes que los tramos que tocan su línea (regla 3). Es una simplificación de orden: en un corte, el muro se da por hecho antes de cavar a su lado.
   - Si el desnivel de un borde supera `altura_muro_max_m` del material, el muro se hace de la altura máxima y el resto lleva talud encima, con su coste y su huella (F5). En un corte, ese talud sube desde la coronación hacia el terreno de fuera y forma parte de la huella. En un relleno, el lado alto es el propio encargo: el talud queda dentro del área y se descuenta de lo que queda nivelado, como contra un camino (regla 8; el plano lo muestra como "ajustada"). Ahí no hay terreno que encontrar: el talud sube desde la coronación hasta la altura objetivo con el menor ángulo de tierra (F5). Si no cabe dentro del área o pasaría de `ancho_talud_max_m`, esa parte no es construible (revisión del 2026-11-23, tercera).
   - **Terminados: el apoyo** (decisión del usuario, 2026-11-25; sustituye el bloqueo por contacto del 2026-11-23). Un muro terminado y una pared de roca solo impiden el encargo que les quita el apoyo; los demás pueden tocarlos.
     - **Qué le quita el apoyo a un muro.** Que el encargo corte, en una celda del muro o en una vecina (también en diagonal):
       - por debajo de la cota de la base del segmento del muro en esa zona, por cualquiera de sus lados (lo descalza); o
       - en una celda vecina del lado alto, dejando su cota por debajo de la coronación del segmento del muro en esa zona (le quita la tierra que lo sostiene en pie). Cortar ahí sin bajar de la coronación se puede, también hasta quedar a su misma cota (D65, decisión del usuario, 2026-12-13).
     - **Qué le quita el apoyo a una pared de roca.** Solo cortar tierra por debajo de su base, por ejemplo cuando la roca es un estrato a media altura (F4). Cortar su roca la rebaja o la retira (regla 7).
     - **Rellenar contra ellos** se puede, por cualquiera de sus lados. El relleno se apoya en la cara y no lleva talud contra ella. Si sube el lado alto por encima de la coronación, lo que pasa lleva talud desde la coronación, como en F5.
     - **Validez.** Un encargo que les quita el apoyo no es construible (regla 11), con el motivo `muro_sin_apoyo`.
     - **Excepciones** (no cuentan): los tramos de su propio encargo o lote, que se construyen contra ellos; los encargos del mismo camino; dentro de un nodo, los de un camino que comparte ese nodo (`logistica/caminos`, regla 6).
   - **Demoler** (decisión del usuario, 2026-11-25). El jugador puede encargar la demolición de un muro terminado cuyo encargo no está sin terminar, entero o por segmentos contiguos.
     - **Qué es.** Un encargo de terraformación. Su huella son las celdas del muro y las del talud que lo sustituye.
     - **Trabajo.** `horas_demoler_muro_m2` del material por metro cuadrado de cara (F3).
     - **Material.** Va al acopio, como el del muro sin lados (regla 12).
     - **Si el muro contiene un desnivel:**
       - el encargo incluye el talud que lo sustituye: corta el lado alto con F4 hasta cumplir la regla 8, y su tierra va al acopio;
       - ese corte va antes de retirar el muro;
       - si el talud no aterriza, o pisaría o quitaría el apoyo a algo de la regla 11, la demolición no es construible.
     - **Al terminar** su último tramo, el muro deja de existir.
     - **No es deshacer.** Es otro encargo, con su coste (regla 12).
     - **Con un muro apilado encima**, los segmentos que lo sostienen no se pueden demoler (regla 9c).
     - **Demolición parcial** (D81, 2026-12-14): la que dejaría sin apoyo a los segmentos que quedan se rechaza con `muro_sin_apoyo`; los que quedan siguen sujetando (D75).
   - En el MVP no se deterioran.
9a. **Muro libre y lado que sujeta** (D87 y D88, decisiones del usuario, 2026-12-14).
   - Se puede levantar o subir un muro donde no hay desnivel que sujetar todavía. Sin desnivel, la altura la pide el jugador, mayor que 0 y sin pasar de la máxima del material; por encima, el encargo no es construible (`muro_demasiado_alto`). 
   - **Coronación, a elegir al construir** (D93, decisión del usuario, 2026-12-14):
     - **Sigue el terreno:** cada segmento mide la altura pedida sobre su propia base. Es la opción marcada al empezar a dibujar. [PREGUNTA: aplicada la recomendada]
     - **Plana por arriba:** todos los segmentos tienen la misma coronación, la base más alta de la línea más la altura pedida; en las celdas más bajas el muro es más alto. Si algún segmento pasa del máximo del material, el encargo no es construible (`muro_demasiado_alto`). [PREGUNTA: aplicada la recomendada: la altura pedida se cuenta sobre la base más alta]
     - La elección se guarda con el muro: subir o bajar mueve todos los segmentos por igual, y ampliar un muro plano mantiene su coronación; una celda nueva cuya base quede a esa cota o por encima no se admite, y el máximo del material vale también para ella. [PREGUNTA: aplicada la recomendada]
   - Cuesta material y trabajo por su cara entera (F5), como cualquier muro.
   - **Sujeta por el lado donde luego se rellene.** Mientras ningún lado tiene terreno por encima de su base, el muro no tiene lado alto: solo le quita el apoyo un corte bajo su base. El primer lado cuyo terreno queda por encima de la base pasa a ser el alto y lo sigue siendo mientras lo esté; si los dos lados quedan a la vez, no tiene lado alto hasta que uno quede más alto que el otro. [PREGUNTA: aplicada la recomendada] La alternativa es que el jugador elija el lado al dibujarlo.
   - Se puede rellenar contra cualquiera de sus lados, como contra cualquier muro (regla 9, el apoyo).
9b. **Editar un muro** (D82, D85, D86 y D89, decisiones del usuario, 2026-12-14; sustituye a D76).
   - Elevar un muro deja **un solo muro**: un encargo de muro nuevo sobre las celdas de uno terminado no es construible (`celda_con_muro`); se usa la herramienta de edición, o se apila (regla 9c).
   - La edición es un encargo de terraformación sobre un muro cuyo encargo no está sin terminar, entero o por segmentos contiguos:
     - **Subir:** más altura, con el mismo material (para cambiar de material se apila). Respeta la altura máxima (regla 9c). Se paga **solo lo añadido**, en material y trabajo (D85).
     - **Bajar:** menos altura, mayor que 0; para quitarlo del todo se demuele. Se recupera el material de la parte quitada con la misma regla que al demoler (D86), y cuesta `horas_demoler_muro_m2` por su cara. Si contenía un desnivel por encima de la nueva coronación, lleva el talud que lo sustituye, con las reglas de demoler (regla 9).
     - **Recortar:** acorta el muro quitando segmentos. Es una demolición parcial: mismas reglas, también D81.
     - **Ampliar:** alarga el muro por sus extremos, con su material y su lado alto, en celdas sin otro muro. Cada segmento nuevo mide el desnivel que sujeta o, sin desnivel, la altura pedida. Se paga solo lo nuevo.
   - [PREGUNTA: aplicada la recomendada] «Subir» y «bajar» cambian la altura; «recortar» y «ampliar», la longitud.
   - Cada segmento cambia de una vez al terminar su tramo. **Cancelar a medias** deja lo ya hecho y lo reservado que no se ha usado vuelve al acopio (D89; regla 12).
9c. **Muros apilados** (D82 a D84 y D88, decisiones del usuario, 2026-12-14).
   - Sobre un muro terminado se puede apilar otro, que es un muro aparte, con su material y su altura, cuya base es la coronación del de abajo. Se confirma como un encargo propio: un encargo sigue sin admitir dos muros en una celda. [PREGUNTA: aplicada la recomendada]
   - **No sobresale:** solo ocupa celdas donde el de abajo tiene segmento terminado.
   - **Materiales:** madera sobre piedra, sí; piedra sobre madera, no, con cualquier número de muros entre medias (`piedra_sobre_madera`). Piedra sobre piedra y madera sobre madera, sí. [PREGUNTA: aplicada la recomendada]
   - **Altura, para la pila entera:** en cada celda, la suma de todos los muros no pasa de `altura_muro_max_m` de la piedra, y la suma de las partes de madera no pasa de la de la madera (`muro_demasiado_alto`). Una pila solo de madera no pasa de la de la madera.
   - **Lo de arriba bloquea lo de abajo:** un segmento con otro encima no se puede subir, bajar, recortar ni demoler (`muro_con_carga`) mientras lo de encima exista o esté en un encargo sin terminar. **Hacia los lados si hay sitio:** los segmentos del de abajo sin nada encima se editan como siempre, y el de abajo se puede ampliar por sus extremos. [PREGUNTA: aplicada la recomendada]
   - **La pila sujeta hacia un mismo lado**, el del muro de abajo, y para el apoyo y el talud (regla 9) su coronación es la del muro más alto de la celda.
10. **Las terrazas no son una entidad (elección del usuario, 2026-11-21).** La herramienta de terrazas solo crea encargos normales de allanar, elevar y muro. Los crea como un **lote** (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22):
    - entre sus encargos no cuenta el solape;
    - cada muro va antes que el corte y el relleno de al lado (reglas 3 y 9);
    - comparten el balance de tierra (regla 4);
    - el lote ha empezado cuando ha empezado cualquiera de sus encargos, y termina cuando terminan todos;
    - se cancelan juntos (regla 12).

    Cuando terminan, el mundo no guarda que aquello fue una terraza: solo quedan alturas, estratos, suelo y muros. Que un escalón retenga agua, tenga su propia humedad o su propio microclima sale de la simulación (hidrología, suelo, clima) por su forma plana y su borde, igual que en cualquier otro sitio llano (B: water, "Terrazas", reinterpretado).
11. **Restricciones.**
    - No se terraforma bajo un edificio: si la huella toca uno, hay que demolerlo antes (se mantiene; decisión del usuario, 2026-11-25). Un muro terminado o una pared de roca no impiden trabajar contra ellos: solo el encargo que les quita el apoyo no es construible (regla 9). Un muro se puede demoler con su encargo (regla 9), y una pared de roca se rebaja cortando su roca (regla 7).
    - A la inversa, no se coloca un edificio dentro de la huella de un encargo sin terminar, igual que un acopio (regla 5); lo comprueba `construccion/edificios` (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23).
    - **Obras hidráulicas** (`agua/obras-hidraulicas`, regla 3; propagado 2026-11-30): una celda con pozo o shaduf, o la celda baja de una cara con acequia, no admite siembra ni edificio; las dos celdas de una cara con acequia no admiten cambio de columna mientras la acequia exista (se demuele antes: `construccion/obras`, regla 10). Sin cambio de contrato: es la orden «no cambiar la columna» que ya existía. La tierra que saca la excavación de una acequia (regla 4 de obras) nace como acopio junto al tramo, con la regla 5 de esta especificación.
    - Sobre un camino sí se puede (elección del usuario, 2026-11-22; lo detalla `logistica/caminos`, regla 12):
      - la terraformación que encarga un camino nunca lo borra;
      - con la opción **"respetar caminos"** (que la herramienta activa siempre al abrirse: `interfaz/herramientas-de-trazado`, regla 22), el camino, también si está en obra, es un borde duro: el encargo no cambia el terreno bajo el camino, y los taludes, muros y rampas quedan del lado del encargo. Si el camino atraviesa el área, la obra se hace a los dos lados, cada uno con su talud o muro contra el camino, y solo queda excluida la franja del camino (elección del usuario, 2026-11-22). Contra un camino sin empezar o en obra, el talud se calcula con la rasante prevista del camino, y la huella del encargo del camino (también la de la obra nueva de un tramo En reemplazo) no cuenta como solape: en las celdas que comparten, fuera de la franja, manda este encargo (`logistica/caminos`, regla 12);
      - sin ella, la huella del encargo de un camino sin empezar o en obra, o de la obra nueva de un tramo En reemplazo (`logistica/caminos`, estados), tampoco cuenta como solape, y en las celdas que comparten manda este encargo; el encargo borra solo la parte del camino que pisa su huella (regla 8), al terminar el tramo que la pisa, y el camino se parte (`logistica/caminos`, regla 12; revisión de caminos, 2026-11-23, cuarta). El trabajo del camino borrado se pierde en el MVP (`logistica/caminos`, regla 12; elección del usuario, 2026-11-23); la madera de una pasarela borrada nace entera, como montón suelto, y solo la ya consumida (la de una pasarela terminada) entra como recuperada: la de una pasarela en obra no se ha consumido nunca y no cuenta como entrada (`logistica/caminos`, regla 12). Nace en la celda libre más cercana al centro de la pasarela fuera de la huella de la obra que la borra (`logistica/caminos`, regla 12; decisiones del usuario, 2026-11-26);
      - **encargo del tramo partido** (decisión del usuario, 2026-11-25, pregunta 3, opción a): si el tramo partido estaba en obra, o En reemplazo con el encargo de su obra nueva sin terminar, ese encargo se cancela por la regla 12 (si había empezado, pasa por Cerrando y lo hecho se queda; si no, no deja nada) y cada resto recibe un encargo nuevo para lo que le falta en sus celdas, que no solapa con la obra que lo partió y absorbe los bordes que cubre (regla 12). Si ese encargo nuevo no es construible por otra causa, pasa a Bloqueado (estados); el resto En reemplazo se sigue recorriendo como construido (`logistica/caminos`, estados).
    - **El río es orografía** (decisión del usuario, 2026-11-23, cuarta revisión; sustituye la de la tercera). Ni el río ni ninguna de sus partes están protegidos: su cauce, sus orillas, su entrada y su salida son terreno como cualquier otro. Cortarlos, excavarlos o rellenarlos está permitido, aunque haga de dique, embalse el agua o la deje sin salida: lo decide el jugador, como en `logistica/caminos` (regla 9). El plano no avisa de lo que podría hacer el agua (un dique, un embalse, una crecida): muestra el estado de hoy y el agua responde cuando termina cada tramo (`agua/hidrologia`, regla 15; criterio del usuario, 2026-11-25: se avisa del estado, no de la predicción).
    - **Sin marcas en el terreno** (criterio del usuario, 2026-11-25; revoca la marca persistente de zanja de la decisión T1). El mundo no guarda qué herramienta bajó o subió una celda ni que allí hubo una obra: un encargo terminado o cancelado deja solo alturas, estratos, suelo y las entidades de las reglas 5, 7, 9 y 12 (acopios, muros, paredes de roca y escalones abiertos). Una zanja excavada no es "zanja del jugador": es terreno como cualquier otro, y una pasarela se puede poner sobre ella como en cualquier sitio (`logistica/caminos`, regla 9).
    - Bajo una pasarela construida o en obra, la obra puede cambiar el terreno mientras no lo deje por encima del tablero en ningún punto y no rebaje el terreno bajo ninguno de sus pilares, también los de los extremos (`logistica/caminos`, regla 9: la pasarela cae solo si el tablero corta el terreno o un pilar pierde su apoyo; decisión del usuario, 2026-11-25); si no, la pasarela cuenta como pisada y se borra entera, y el plano avisa de que se pierde la pasarela (revisión de caminos, 2026-11-23, quinta); su madera nace como montón: la de una pasarela construida, como recuperada; la que estaba en la obra de una pasarela en obra, sin contar como entrada, porque nunca se consumió (`logistica/caminos`, regla 12; decisiones del usuario, 2026-11-26). Este aviso se mantiene (decisión del usuario, 2026-11-25) porque no es una predicción: dice el efecto seguro del plan del jugador, lo que hará la propia obra al terminar, como el coste o las plantas que retira (regla 13); el plano no avisa del margen de la pasarela frente a una crecida. Una pasarela sin empezar no se borra: su tramo de camino se vuelve a validar al terminar la obra y, si ya no es construible, el que pasa a Bloqueado es ese tramo de camino, no un encargo de terraformación, y la obra que lo causa sigue su curso (`logistica/caminos`, regla 9 y estados; revisión del 2026-11-25, quinta, y octava de caminos).
    - No hay límite de profundidad ni de altura respecto al terreno original: solo limitan el trabajo y la tierra disponible (elección del usuario, 2026-11-21).
12. **Permanencia y cancelación.** Lo terminado no se deshace. Para volver atrás hay que hacer otro encargo, con su coste.
    - Cancelar un encargo que no ha empezado (`interfaz/herramientas-de-trazado`, regla 6) no deja nada.
    - Cancelar un encargo empezado no deja marca de obra: el terreno queda como lo dejan sus tramos terminados y sus taludes de cierre, y donde no hay cierre posible, un escalón abierto (decisión del usuario, 2026-11-25, pregunta 7, opción a). En concreto:
      - los tramos terminados se quedan;
      - los pendientes se cancelan; el trabajo de un tramo en ejecución se pierde y su altura no cambia;
      - lo reservado que aún no ha salido de su origen vuelve a él, sin moverse: a su acopio, o a la tierra comprometida de su encargo (regla 4), que luego va al acopio. Lo que ya va en camino, también el material de un tramo de muro en ejecución, termina en el acopio más cercano al punto donde esté (regla 5) (revisión del 2026-11-23, tercera);
      - **Muros** (D87, D89 y D92, decisiones del usuario, 2026-12-14; sustituyen la retirada del «muro sin lados» del 2026-11-23). Los tramos de muro terminados se quedan, tengan o no algo hecho a sus lados, porque un muro libre es un muro válido (regla 9a); para quitarlos se demuelen. Lo mismo al cancelar la edición de un muro: cada segmento ya subido, bajado, recortado o ampliado se queda como está, y el material reservado que no se ha usado vuelve al acopio. No hay excepción a "lo terminado no se deshace": los muros que sobren se demuelen (D92);
      - cada borde vertical entre lo hecho y lo no hecho se cierra con un talud de cierre automático, con su trabajo (elección del usuario, 2026-11-23). Los tramos de cierre son tramos del encargo, con sus estados.
        - Un talud de cierre terminado es terreno como cualquier otro: no guarda que vino de una cancelación ni lleva marca (regla 11, "Sin marcas en el terreno").
        - Los cierres se calculan después de devolver lo reservado: primero los que cortan, que entregan su tierra al acopio, y después los que rellenan, cada grupo por orden de identificador de borde (revisión del 2026-11-23, cuarta). Sus tramos siguen el orden mínimo de la regla 3.
        - Un borde con muro terminado, o cuya cara expuesta es toda de roca, no necesita cierre; si encima de la roca hay tierra, el cierre solo hace el talud de esa tierra.
        - El cierre corta el lado alto si no es un tramo terminado (un corte que quedó a medias, por ejemplo). La tierra que produce va al acopio.
        - Si el lado alto es un tramo terminado (un relleno hecho) o un tramo de camino construido o en obra, no se recorta: el cierre rellena el lado bajo (`logistica/caminos`, regla 12; revisión de caminos, 2026-11-23). Reserva toda su tierra al encargarse (regla 4) y nunca espera tierra.
      - **Escalón abierto** (revisión del 2026-11-23, segunda y tercera; elección del usuario, 2026-11-23). Un cierre que no se puede hacer no se encarga, y ese borde queda como escalón abierto:
        - cuando el lado que habría que cortar está bajo agua: alguna de las celdas que cortaría el cierre tiene al menos `profundidad_visible_min_m` + `histeresis_bajo_agua_m` (el criterio de entrada de la regla 14). No es una validación por el agua: es la misma consecuencia que encargar el cierre y abandonarlo en seguida por estar bajo agua, y se resuelve antes para que Cerrando siempre termine; el escalón dice su causa como estado y se cierra con otro encargo (regla 14; séptima revisión);
        - cuando habría que rellenar y no hay tierra que reservar entera;
        - cuando los dos lados son caminos;
        - cuando el talud de cierre no aterriza (regla 8 y F4);
        - cuando el talud pisaría un edificio, un camino o la huella de otro encargo que no sea de su lote ni de su grupo de camino, o le quitaría el apoyo a un muro o a una pared de roca (reglas 9 y 11). Un acopio no es causa: el cierre lo vacía como cualquier obra (regla 5). Si el acopio está con agua, el borde queda como escalón abierto con causa agua.

        Si un tramo de cierre ya encargado queda bajo agua, se abandona y su borde queda igual. Así Cerrando siempre termina.
      - Un escalón abierto es un objeto del mundo: una cara vertical de tierra que se ve como terreno, sin marca de obra. Se puede consultar y dice su causa y su borde. Su marca (icono y patrón con la causa) solo se ve con una herramienta de terreno abierta, porque es información para la obra siguiente (regla 15; criterio del usuario, 2026-11-25). Se avisa al quedar abierto (regla 15). Deja de existir, con su aviso, cuando un encargo posterior deja ese borde sin desnivel vertical o lo cubre con un muro (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23). Un borde está sin desnivel vertical cuando su pendiente no pasa del menor `angulo_talud_max_grados` de tierra. Si otra obra cubre solo parte del borde, el escalón se parte y sigue en el resto. La consulta da la causa vigente, recalculada en ese momento, sin cambiar el estado (revisión del 2026-11-23, cuarta).
      - Mientras dura Cerrando, la huella del encargo es la de sus tramos terminados más la de sus cierres.
      - Si el encargo se cancela por una edición de su camino, o porque una obra ajena parte su camino (un tramo en obra o la obra nueva de un tramo En reemplazo, regla 11) y el resto sigue con un encargo nuevo, los bordes que cubre el encargo nuevo no se cierran: lo nuevo los absorbe (`logistica/caminos`, reglas 11 y 12; revisión del 2026-11-25, quinta). Si después se cancela el encargo nuevo, esos bordes se cierran con los suyos, por esta misma regla.
    - Cancelar un encargo de un lote cancela el lote entero: cada encargo se cancela según lo anterior.
13. **Plantas en la huella (elección del usuario, 2026-11-21).** Las plantas de la huella se retiran antes de que cambie su tramo. Retirarlas cuesta `horas_retirar_planta` por planta (F3). El plano avisa de cuántas hay.
    - **Retirar cuesta lo mismo que talar** (decisión del usuario, 2026-11-26, segunda revisión de `produccion/recursos-y-materiales`, opción 5a). `horas_retirar_planta` es el único parámetro de trabajo por planta, compartido con la tala de `produccion/recoleccion`, que lo usará cuando tenga especificación. Así retirar una planta con una obra nunca sale más barato que talarla, y trazar una obra para cancelarla no es un desbroce barato. Lo que deja la planta es lo mismo en los dos casos (abajo).
    - **Lo que dejan** (pilar 3; propagación de `produccion/recursos-y-materiales`, 2026-11-26, y de su revisión del mismo día). Cada planta retirada da madera, leña y residuo vegetal, tres recursos distintos, en cantidades que dependen del tamaño y del estado de la planta (F11 de `ecologia/vegetacion`; la lista de especies da la de una adulta plena; decisión del usuario, 2026-11-27); cualquiera puede ser 0, nunca los tres (`produccion/recursos-y-materiales`, regla 10).
    - **Dónde quedan** (`produccion/recursos-y-materiales`, regla 9, excepción de las plantas retiradas por una obra; decisión del usuario, 2026-11-26). No quedan en la celda de la planta, que está en la huella. Como el acopio no los admite (regla 5), van en tránsito, con el tramo de traslado de la obra (decisión 6a de la tercera revisión de `produccion/recursos-y-materiales`: no llegan sin coste), al más cercano, en línea recta desde la planta, entre la celda libre más cercana fuera de la huella (celda libre: `produccion/recursos-y-materiales`, regla 9) y un almacenamiento con hueco (`logistica/almacenamiento`, regla 13; decisión del usuario, 2026-11-27); si empatan, el almacenamiento, y lo que no cabe en él va a la celda libre. En la celda libre, si ya tiene un montón, se juntan con él.
    - **Montones sueltos en la huella** (propagación de `produccion/recursos-y-materiales`, 2026-11-26, y de su revisión del mismo día). Antes de que cambie una celda con un montón suelto, la obra lo traslada con un **tramo de traslado**, como trabajo de transporte, adonde fija `logistica/almacenamiento` (su regla 13; decisión del usuario, 2026-11-27): al más cercano entre la celda libre más cercana fuera de la huella, donde sigue como montón suelto, y un almacenamiento con hueco (decisión del usuario, 2026-11-26 para la celda libre). El tramo de traslado va antes que los tramos cuya huella toca el montón (regla 3, punto 1), como el de vaciado de un acopio (regla 5). Si un montón no tiene ninguna celda libre adonde trasladarse, los tramos de la obra que tocan su celda esperan (`produccion/recursos-y-materiales`, pregunta 4; decisión del usuario, 2026-11-26). Un montón no hace el encargo no construible ni corta el paso.
    - **Aviso de zona modificada** (decisión del usuario, 2026-11-27, según la primera revisión de `ecologia/vegetacion`). Cuando un tramo cambia el terreno de una celda que tiene plantas o herbácea (corte, relleno, elevación o muro), terraformación publica el aviso de zona modificada de esa celda: el mismo dato técnico que expone `mundo/generacion-del-mapa` (Datos que expone) para reconstruir la zona, y que `ecologia/vegetacion` lee para que la herbácea de la celda vuelva al suelo (su regla 21). No es un aviso al jugador. Las plantas de la huella ya se han retirado antes (arriba), así que el aviso solo concierne a la herbácea y a lo que nace después.
    - **Montón con agua encima** (decisión del usuario, 2026-11-26; sustituye «la obra espera a que baje el agua»). Su tramo de traslado está Bajo agua, con el criterio de lámina de la regla 14 sobre la celda del montón, igual que el vaciado de un acopio con agua (regla 5). Mientras dura, solo esperan los tramos que dependen de él (los que tocan su celda); los demás tramos del encargo siguen.
14. **Agua sobre un tramo** (revisión del 2026-11-23, primera; elección del usuario, 2026-11-23).
    - Un tramo de corte está **bajo agua** cuando alguna de sus celdas con corte pendiente tiene una lámina de al menos `profundidad_visible_min_m` + `histeresis_bajo_agua_m`, y deja de estarlo cuando todas esas celdas bajan de `profundidad_visible_min_m`, estrictamente (`agua/hidrologia`, regla 6). Las celdas del tramo que no se cortan no cuentan: el tramo de conexión (regla 3) que llega hasta el agua no queda bajo agua por el agua de al lado (revisión del 2026-11-23, segunda). Tampoco pasa a Bajo agua, y sale de él, un tramo de corte cuyo encargo, lote o grupo ya tiene la apertura (regla 3, punto 4). La histéresis evita que el estado parpadee. Se lee la lámina de cada celda en cada paso, no el estado diario de hidrología, y cualquier agua cuenta: también una crecida que cubre celdas con corte pendiente.
    - Bajo agua no se excava, ni se vacía un acopio con agua, ni se traslada un montón suelto con agua encima: su tramo de vaciado o de traslado está Bajo agua mientras el acopio o el montón lo estén (reglas 5 y 13). Rellenar, elevar y levantar muros sí se puede: así se levanta un dique dentro del agua.
    - **Consecuencia, no bloqueo** (criterio del usuario, 2026-11-25: el juego valida la física, no el estado del agua). Bajo agua es lo que la simulación del agua hace sobre el trabajo: los colonos no excavan donde hay agua mientras la haya. No es una validación del plan. La validez de un encargo, al confirmarlo y al revalidarlo (estados, Bloqueado), depende solo de la orografía, las entidades y las huellas (reglas 8, 9 y 11), nunca de la lámina de agua del momento: un corte en un sitio con agua se puede planificar y confirmar, sus tramos esperan Bajo agua y el agua nunca deja un encargo Bloqueado ni lo cancela. El plano muestra el agua de hoy sobre el área como estado ("bajo el agua"), no como causa de no construible.
    - Ninguna masa de agua es una entidad: un río, una charca o un lago son lo que la simulación del agua hace sobre el terreno. Esta especificación solo lee la lámina de cada celda (`agua/hidrologia`, regla 6) y el mapa estático de celdas de generación (regla 3, punto 4), sin nombres para el agua ni avisos sobre lo que haga una masa de agua. Los únicos avisos que tocan el agua son estados de la obra (Bajo agua, acopio con agua, escalón abierto por agua: reglas 5, 12 y 15) y el efecto seguro de la propia obra sobre el agua de hoy (aviso de conexión, regla 3) (séptima revisión).
    - **Criterio compartido** (alineado con `logistica/caminos`, regla 6). La obra de un camino (su superficie o los extremos de una pasarela) espera bajo agua con este mismo criterio de lámina, celda a celda y en cada paso, y su terraformación sigue esta regla. Es la misma consecuencia, no una validación.
    - El cauce no es agua permanente: se puede excavar cuando se seca. Desviar el agua antes de cavar es cosa de otro encargo.
    - El cauce del río es terreno como cualquier otro (regla 11): un tramo que lo corta espera Bajo agua mientras lleve agua visible, como en cualquier cauce, y no hay orilla fija (decisión del usuario, 2026-11-23, cuarta revisión).
15. **Estados críticos** (principio transversal; elección del usuario, 2026-11-23). Un tramo bajo agua, uno esperando tierra y uno esperando material paran ese tramo y los que dependen de él. Se ven en el mundo, sobre el tramo, con un icono y un patrón propio de cada estado, no solo en la ficha; también un encargo en Cerrando y un encargo bloqueado (estados). Son marcas de obra: se ven mientras el encargo existe sin terminar (ver "Requisitos visuales"). Un escalón abierto, que queda sin obra, lleva su marca solo con una herramienta de terreno abierta (regla 12).
    - **Obra de camino parada** (alineado con `logistica/caminos`, regla 6 y Requisitos visuales; séptima revisión). Una obra de camino que espera bajo agua (regla 14, criterio compartido), esperando tierra o esperando material lleva la misma marca de obra parada que un tramo de esta regla, con su icono y patrón por estado, y su aviso si se alarga más de `dias_atasco_aviso`. Es el estado de la obra, no una previsión, y desaparece cuando la obra termina o se cancela.
    - Todos los avisos de esta regla dicen lo que ya pasa (un tramo parado, un escalón que quedó abierto, un encargo que dejó de ser construible), nunca lo que podría pasar (criterio del usuario, 2026-11-25). El agua nunca da el aviso de encargo bloqueado: un tramo con agua es una obra parada (regla 14).
    - Si un tramo sigue en uno de esos estados más de `dias_atasco_aviso` días seguidos, se avisa a la colonia (`interfaz/avisos`). Un tramo que espera tierra no cuenta esos días mientras su encargo, lote o grupo de camino tenga cortes pendientes que puedan dársela: esa espera es la normal del orden de la regla 3 (revisión del 2026-11-23, tercera).
    - Si no hay tierra o material libre que alcance en ningún acopio, en las existencias ni en ningún corte pendiente que pueda llegar, se avisa en el acto, sin esperar los días. Lo que guardan los acopios con agua no cuenta, porque no se puede reservar (regla 5, pregunta 8).
    - Un escalón abierto y un encargo bloqueado se avisan al producirse; un encargo bloqueado, solo la primera vez, no cada vez que vuelve a fallar su validación (como `logistica/caminos`, regla 16). La marca de un encargo bloqueado va sobre su huella y sobre la parte del terreno que lo hace no construible, sin dibujar casillas (D37, 2026-12-13); su ficha dice el motivo, la obra que lo causa y que se resuelve con otro encargo o cancelándolo (revisión del 2026-11-25, quinta).
    - Un aviso por encargo y causa, no uno por tramo.
16. **Determinismo.** Los encargos son comandos (del jugador, de un mod o del modo de validación). No hay azar. Los encargos de un mismo paso se aplican en la fase 1 en el orden total de `partida/tiempo` (regla 10: por origen y número de secuencia, nunca por el orden de llegada), que es su **clave canónica**, y reciben sus identificadores en ese orden (revisión del 2026-11-23, segunda; alineada con `partida/tiempo`, aprobada, en la sexta revisión). Un encargo que ya no es construible por otro aplicado antes en el mismo paso (un solape, por ejemplo) se rechaza sin cambiar el estado, como cualquier comando (`partida/tiempo`, regla 10). Los empates se resuelven por identificador: encargos, tramos, acopios y sustratos. Si varios tramos terminan en el mismo paso, se aplican por orden de identificador y hidrología recibe sus cambios en ese mismo paso. Con el mismo estado y los mismos comandos, el resultado es el mismo.
17. **Fuera del MVP:** erosión por el agua (`agua/hidrologia`, regla 18), deterioro de los muros y agua que aflora al excavar por debajo del nivel del acuífero (`agua/hidrologia`, regla 10).

### Estados y transiciones

El plano sin confirmar es de la herramienta (`interfaz/herramientas-de-trazado`, estados). La simulación solo conoce encargos confirmados.

**Encargo** (y lote, que agrega los de sus encargos: regla 10)

| Estado | Pasa a | Cuándo |
|---|---|---|
| Confirmado sin empezar | Empezado | Primer efecto irreversible: una planta retirada, material gastado, tierra movida o un tramo terminado (lo decide obras; `interfaz/herramientas-de-trazado`, regla 6) |
| Confirmado sin empezar | Terminado | No cambia nada (encargo nulo, solo de un mod o del modo de validación) |
| Confirmado sin empezar | Cancelado | Se cancela: no deja nada |
| Confirmado sin empezar o Empezado | **Bloqueado** | Deja de ser construible. Edificios, acopios y otros encargos no pueden entrar en su huella (regla 11), así que solo pasa por causas de otros sistemas: una obra ajena que cambia celdas que comparte con el encargo, o el encargo nuevo del resto de un camino partido (en obra o En reemplazo; regla 11) que no es construible (`logistica/caminos`, regla 12), o de un mod. El agua nunca es causa: un tramo con agua espera Bajo agua (regla 14). Una pasarela sin empezar cuyo terreno queda por encima del tablero o con un pilar más alto que `altura_pilar_max_m` bloquea su tramo de camino, no un encargo de terraformación (caminos, octava revisión). Se comprueba en el paso en que termina el encargo ajeno, como en caminos. Mientras siga así, lleva su marca, y se avisa la primera vez (regla 15) |
| Bloqueado | El estado del que venía | Se vuelve a validar cada vez que termina o se cancela un encargo con huella en sus celdas; si ya es construible, vuelve (alineado con `logistica/caminos`, regla 12) |
| Bloqueado | Cancelado | Se cancela desde su ficha sin haber empezado: no deja nada |
| Bloqueado | Cerrando | Se cancela desde su ficha habiendo empezado: como Empezado → Cerrando (regla 12) |
| Empezado | Terminado | Todos sus tramos están terminados |
| Empezado | Cerrando | Se cancela: los tramos sin terminar se cancelan (los muros terminados se quedan) y se encargan los taludes de cierre que se pueden hacer (regla 12) |
| Cerrando | Cancelado | Sus tramos de cierre están terminados o abandonados; los bordes sin cierre quedan como escalón abierto |

Un encargo Terminado no cambia de estado aunque se cancele su lote. **Lote:** Empezado cuando empieza cualquiera de sus encargos; Terminado cuando terminan todos; al cancelarlo, cada encargo sin terminar sigue la tabla y el lote queda Cancelado cuando ninguno está en Cerrando.

**Tramo** (también los de cierre, los de muro, los de vaciado y los de traslado de montones)

| Estado | Pasa a | Cuándo |
|---|---|---|
| Pendiente | Esperando tierra | Le toca rellenar y no hay tierra que reservarle entera (regla 4), sin contar los acopios con agua (regla 5). Nunca un tramo de cierre, que reserva al encargarse (regla 12) |
| Esperando tierra | Pendiente | Se le reserva toda su tierra |
| Pendiente | Esperando material | Es de muro y no hay material que reservarle entero (regla 9), sin contar los acopios con agua (regla 5) |
| Esperando material | Pendiente | Se le reserva todo su material |
| Pendiente | En ejecución | Llega el primer colono al sitio del tramo (obras, OB2; si rellena o es de muro, con lo suyo reservado). Asignarle colonos no basta |
| Pendiente o En ejecución | Bajo agua | Es de corte y queda bajo agua (regla 14), es de vaciado y su acopio está con agua (regla 5), o es de traslado y su montón tiene agua encima con el mismo criterio (regla 13) |
| Bajo agua | Pendiente | Deja de estar bajo agua; el trabajo hecho se conserva |
| En ejecución | Terminado | Se completa su trabajo: la altura cambia de una vez |
| Cualquiera menos Terminado | Cancelado | Se cancela su encargo: lo reservado vuelve a su origen o va al acopio (regla 12) |
| Bajo agua (tramo de cierre) | Cancelado | Se abandona: su borde queda como escalón abierto (regla 12) |

**Tramos de un encargo Bloqueado** (decisión del usuario, 2026-11-25, quinta revisión). Mientras el encargo está Bloqueado, sus tramos sin terminar quedan en pausa en el estado en que estaban: obras no les asigna colonos, y uno En ejecución deja de avanzar y conserva su trabajo hecho. Lo reservado y la tierra y la piedra comprometidas se mantienen; para la tierra comprometida, el bloqueo es una causa ajena (regla 4). Un tramo de corte sigue pasando a Bajo agua y saliendo de él, sin avanzar. Al volver al estado anterior, sus tramos sin terminar se recalculan con el terreno actual (F1): lo reservado que sobre vuelve a su origen y lo que falte se reserva de nuevo (regla 4).

**Muro:** cada tramo de muro sigue la tabla de tramos; terminado, es una entidad del mundo que solo cambia o desaparece con un encargo de editar o demoler (reglas 9 y 9b).

**Cadencias** (fases del paso de `partida/tiempo`, regla 12, aprobada; sexta revisión)

| Qué | Cuándo |
|---|---|
| Encargos, cancelaciones, acopios y vaciados (del jugador, de un mod o del modo de validación) | Comandos: en la fase 1 del paso siguiente al que se emiten, en el orden de la regla 16 |
| Cambio de altura de un tramo terminado, y lo que dispara (reservas, tierra y piedra comprometidas, acopios automáticos, caminos borrados) | Entra como comando en la fase 1, por identificador de tramo (regla 16); el agua de la fase 2 de ese paso ya lo ve. En qué paso completa obras el trabajo de un tramo es de obras |
| Revalidación de encargos (paso a Bloqueado y vuelta) | En la fase 1, después de aplicar el tramo con el que termina el encargo ajeno, o su cancelación |
| Bajo agua (regla 14), acopio con agua (regla 5) y montón con agua (regla 13) | Proceso por paso de la fase 2, después de los procesos del agua de hidrología, con la lámina de ese paso. Las reservas de la fase 1 usan el estado con agua que dejó la fase 2 del paso anterior |
| Aviso de conexión (regla 3) | Al validar el plano, con la lámina del último paso; no se recalcula tras confirmar |
| Esperas: `dias_atasco_aviso` (regla 15) y la liberación de la tierra comprometida (regla 4) | Duración en tiempo de mundo (días de juego de 86.400 s, `partida/tiempo`, regla 1), no en días naturales; se comprueba en cada paso |
| Avance de los tramos | Con el trabajo de los colonos (obras) |

### Interacción con otros sistemas

| Sistema | Entra a terraformación | Sale de terraformación | Dueño |
|---|---|---|---|
| mundo/generacion-del-mapa | Altura y columna de estratos iniciales (de la altura inicial sale la referencia fija de F3 en las celdas que no son de afloramiento, que guarda terraformación al empezar la partida); mapa estático del agua (cauce del río, ramblas, meandros y charca inicial); afloramientos y su volumen; qué celdas son de afloramiento y la cota de su base, fijas (F3) | Afloramientos rebajados (descuenta su volumen) | Generación; la referencia guardada, terraformación |
| construccion/obras | Avance de los tramos (trabajo y colonos); si un encargo ha empezado | Encargos, lotes, tramos y su orden mínimo | Terraformación: qué cambia y el orden mínimo. Obras: quién y cuándo |
| agua/hidrologia | Lámina de agua por celda (tramos bajo agua) | Cambios de altura | Terraformación: el cambio. Hidrología: la respuesta |
| mundo/suelo (borrador) | Propiedades del suelo que viajan con la tierra: `mo_pct` y `ph` | Estratos con suelo y su espesor | Suelo |
| produccion/recursos-y-materiales | Catálogo (IDs `tierra`, `piedra`, `madera`, `lena`, `residuos_vegetales` y atributos de la tierra); existencias libres, reservadas y comprometidas de la colonia | Tierra y piedra producidas; madera, leña y residuo vegetal de las plantas retiradas, como montones fuera de la huella (regla 13); tierra, madera y piedra consumidas; lo guardado en acopios, que cuenta en las existencias; montones sueltos trasladados fuera de la huella o absorbidos por un acopio (reglas 5 y 13) | Recursos: catálogo y existencias. Terraformación: acopios y orden de reservas |
| logistica/transporte | Tierra, piedra y material entregados; coste de llevarlos | Pedidos entre tramos, acopios y muros | Transporte |
| logistica/almacenamiento (borrador) | Adónde van la madera, la leña y el residuo vegetal de las plantas retiradas y los montones sueltos de la huella: al más cercano entre la celda libre y un almacenamiento con hueco (su regla 13); qué se lleva al vaciar un almacenamiento pisado (su regla 14) | Madera, leña y residuo vegetal de las plantas retiradas; montones sueltos que hay que sacar de la huella; obras que pisan un almacenamiento, con su tramo de vaciado (regla 5) | Almacenamiento: el destino y qué se lleva. Terraformación: la obra y sus tramos. Hasta que se implemente, quedan como montón suelto en la celda libre más cercana fuera de la huella |
| ecologia/vegetacion | Producto de las plantas retiradas; aviso de zona modificada de las celdas con plantas o herbácea cuyo terreno cambia (regla 13) | Plantas retiradas de la huella | Vegetación |
| logistica/caminos, construccion/edificios | Dónde hay edificios y caminos | Tramos que borran caminos; acopios, que dejan sus celdas sin poder recorrerse mientras guardan algo, sobre un camino o fuera de él (regla 5); huellas de encargos sin terminar, donde no se coloca un edificio (regla 11); el terreno que deja cada tramo, sin marca de qué obra lo hizo (regla 11); criterio de lámina de bajo agua y marca de obra parada, que caminos usa para su obra (reglas 14 y 15) | Ellos |
| interfaz/herramientas-de-trazado | Dibujo del jugador | Validación, plano, coste, balance y estados; marcas de obra mientras la herramienta está abierta o la obra existe | Interfaz (base de trazado) |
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

El total `Σ excedente[s]` dice si sobra o falta tierra. El reparto por tipo sale de la reserva de la regla 4, que es determinista: un tipo puede salir negativo y otro positivo, porque un relleno completa con el otro tipo lo que falta del pedido. El plano lo muestra como previsto, con el estado de los acopios en ese momento: lo que guardan los acopios con agua no cuenta, como en el aviso en el acto de la regla 15 (regla 5, pregunta 8; octava revisión).

**Rango de salida:** excedente positivo va al acopio; negativo es tierra que hay que traer (regla 4). La piedra no rellena (regla 7).
**Ejemplo:** una hondonada excavada de 300 m³ de limo junto a un terraplén de 250 m³ deja 50 m³ de limo al acopio.

### F3. Trabajo de un tramo

La fórmula se define como:

`trabajo = V_corte_tierra × horas_excavar_m3 + Σ_roca (1 + incremento_trabajo_roca_por_m × p) × dV × horas_excavar_m3 × f_roca + V_relleno × horas_rellenar_m3 + A_muro × horas_muro_m2[material] + A_demolido × horas_demoler_muro_m2[material] + n_plantas × horas_retirar_planta`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| horas_excavar_m3 | float | 0,5–8 | h/m³ | data/ | Trabajo por metro cúbico excavado en tierra |
| f_roca | float | — | — | calculado | `factor_trabajo_roca` en una parte por encima de `ref` en una celda de afloramiento (p = 0); `factor_trabajo_roca_macizo` en todas las demás: por debajo de `ref` en una celda de afloramiento y en las celdas que no lo son (regla 7; decisión del usuario, 2026-11-25, pregunta 5, opción b) |
| factor_trabajo_roca | float | 2–20 | — | data/ | Cuántas veces cuesta más que la tierra la roca de un afloramiento por encima de su base |
| factor_trabajo_roca_macizo | float | ≥ `factor_trabajo_roca`, hasta 40 | — | data/ | Lo mismo para la demás roca: la de debajo de la base de un afloramiento, y la de mesetas, colinas y laderas (regla 7; decisiones del usuario, 2026-11-25, quinta revisión y pregunta 5) |
| incremento_trabajo_roca_por_m | float | 0–1 | 1/m | data/ | Cuánto sube el trabajo de la roca por cada metro de profundidad (regla 7) |
| ref | float | — | m | generación (afloramiento); guardado al empezar la partida (demás celdas) | Referencia de profundidad de cada celda, fija y que no cambia con las obras: en una celda de afloramiento, su base, la superficie que tendría el terreno sin él, que expone generación como dato fijo (`mundo/generacion-del-mapa`, regla 4; decisión del usuario, 2026-11-25); en las demás, la superficie inicial de la celda, que terraformación guarda al empezar la partida a partir de la altura que entrega generación, porque la altura que expone generación cambia con las obras (regla 7). Sigue valiendo cuando el afloramiento desaparece (revisión del 2026-11-25, quinta) |
| p, dV | float | ≥ 0 | m, m³ | calculado | Cada parte del corte en roca es la de una celda entre dos cotas, partida en `ref` si la cruza; dV es su volumen y p = max(0, ref − z_centro), con z_centro la cota del centro de la parte. La roca por encima de `ref` cuenta con p = 0: solo `factor_trabajo_roca`, sin incremento (decisión del usuario, 2026-11-25); la de debajo, con `factor_trabajo_roca_macizo` y su p. En la base de un afloramiento el coste salta de un factor al otro: es la escasez de D4. Como el trabajo es lineal en p dentro de cada parte, el centro da el valor exacto y el resultado no depende de cómo se trocee. La suma recorre todo `V_corte_roca` |
| horas_rellenar_m3 | float | 0,2–4 | h/m³ | data/ | Trabajo por metro cúbico rellenado |
| horas_muro_m2[material] | float | 1–20 | h/m² | data/ | Trabajo por metro cuadrado de muro, según el material |
| A_muro | float | ≥ 0 | m² | calculado | Superficie de cara de muro del tramo |
| horas_demoler_muro_m2[material] | float | 0,5–20 | h/m² | data/ | Trabajo de demoler un metro cuadrado de cara de muro, según el material (regla 9) |
| A_demolido | float | ≥ 0 | m² | calculado | Superficie de cara de muro que demuele el tramo |
| horas_retirar_planta | float | 0,1–8 | h | data/ | Trabajo de retirar una planta; el mismo que talarla en `produccion/recoleccion` (regla 13; decisión del usuario, 2026-11-26) |
| n_plantas | int | ≥ 0 | — | calculado | Plantas en la huella del tramo |

**Rango de salida:** ≥ 0 horas de trabajo de un colono. No incluye llevar la tierra (regla 4: lo cobra transporte). Lo que cambie el rendimiento de cada colono (habilidad, herramientas) es de `colonos/trabajo` y `construccion/obras`, no de aquí.
**Tiempo observable (cambio admin, 2026-11-30, opción C):** estas horas son de referencia y siguen en cifras reales (`data/` no cambia); el avance de obras rinde k = `factor_calendario` horas de referencia por hora en el sitio (`construccion/obras`, F2). Por eso una hora de trabajo dura 1/k de hora de mundo (9,9 min con k = 6,0875). Las esperas de reglas 4 y 15 siguen en tiempo de mundo.
**Ejemplos:** la zanja de F1 (207 m³ en tierra, 2 h/m³) cuesta unas 414 horas de referencia: unos 52 días-colono naturales de 8 horas, o unas 68 h en el sitio (8,5 días de juego de un colono con jornada de 8 h) con k = 6,0875. Un tramo con 10 m³ de tierra, 5 m³ de roca de afloramiento por encima de su base, 20 m³ de relleno y 8 m² de muro de madera cuesta 20 + 60 + 20 + 16 = 116 h. Con `incremento_trabajo_roca_por_m` 0,1 y `factor_trabajo_roca_macizo` 12, un metro cúbico de roca entre 10 y 11 m bajo la base de un afloramiento (p = 10,5 en su centro) cuesta 2 × 12 × 2,05 = 49,2 h; una celda de 1 m² de afloramiento con base a 100 m y roca de 103 a 98 m cuesta 3 × 2 × 6 = 36 h por encima de la base más 2 × 2 × 12 × 1,1 = 52,8 h por debajo, 88,8 h; y un metro cúbico de la cima de una meseta (p = 0,5) cuesta 2 × 12 × 1,05 = 25,2 h, lo mismo que el primer metro bajo la base de un afloramiento.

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
**Ejemplos:** 2 m de desnivel en limo a 25° dan 4,29 m de talud en llano; en un relleno sobre una ladera que baja a 20°, 19,5 m; sobre una que sube a 20°, 2,41 m. Sobre una ladera que baja a 30°, no aterriza; sobre una que baja a 24,99°, el ancho pasaría de 9000 m y tampoco aterriza. Con `ancho_talud_max_m` = 50, ese relleno aterriza si la ladera baja 23,08° (49,77 m) y no si baja 23,09° (50,03 m); el límite está en unos 23,089° para ese desnivel de 2 m. Como el ancho crece con Δh, el desnivel máximo que aterriza es `ancho_talud_max_m` × (tan θ − tan θ_terreno): sobre una ladera que baja 20° (la pendiente natural máxima de generación), unos 5,1 m.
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
| material_muro_por_m2[material] | float | 0,05–1 | m³/m² | data/ | Material por metro cuadrado de cara |
| A_muro | float | ≥ 0 | m² | calculado | Suma a lo largo de la línea de longitud × h_muro en cada punto (en ladera, el desnivel varía) |

**Rango de salida:** si `Δh_borde − h_muro` > 0, ese resto lleva talud encima, medido desde la coronación, y el plano lo muestra como un ajuste ("ajustada" en `interfaz/herramientas-de-trazado`, regla 3).
- En un corte sube hacia fuera con F4; si no aterriza, esa parte no es construible.
- En un relleno queda dentro del área (regla 9), con ancho `(Δh_borde − h_muro) / tan(θ_min)`; si no cabe en el área o pasa de `ancho_talud_max_m`, esa parte no es construible.

Donde `Δh_borde` = 0 no hay muro, salvo en un muro libre: ahí `h_muro` es la altura pedida (regla 9a). Al subir o ampliar un muro, `A_muro` y `material` cuentan solo la cara añadida; al bajarlo o recortarlo, la cara quitada es `A_demolido` de F3 (regla 9b). En una pila, el límite es el de la regla 9c.

**Ejemplos:** 30 m de muro de piedra de 1,5 m dan 45 m²; con 0,5 m³/m², son 22,5 m³ de piedra. Con 4 m de desnivel en piedra (máximo 3 m), el muro mide 3 m y encima va 1 m de talud: 2,14 m de ancho en limo. Un relleno de 20 m de desnivel con muro de piedra de 3 m pide 17 / tan 25° = 36,46 m de talud dentro del área: en un área de menos de 36,46 m de fondo, esa parte no es construible.

## Casos límite

- **Si dos encargos se solapan** (sus huellas, regla 8): el segundo no es construible, salvo entre los encargos de un mismo lote de terraza (regla 10) o los de un mismo camino, que forman un grupo: comparten el balance de tierra como un lote, pero se cancelan por tramo (`logistica/caminos`, regla 6; elección del usuario, 2026-11-23). Tampoco solapan, en las celdas de un nodo, los encargos de dos caminos que lo comparten (`logistica/caminos`, regla 6). Hay que cancelar el que está en curso o esperar a que termine (elección del usuario, 2026-11-21). Huellas que se tocan sin compartir ninguna celda no se solapan. Un encargo en Cerrando solapa con su huella reducida (regla 12).
- **Si un encargo no cambia nada** (altura objetivo igual a la actual): trabajo 0, y se da por terminado al confirmarlo. La herramienta no deja confirmarlo (`interfaz/herramientas-de-trazado`, regla 5); este caso queda para encargos de un mod o del modo de validación.
- **Si un tramo de corte está en un cauce (también el del río):** espera bajo agua mientras el cauce lleve agua visible, y se excava cuando se seca (regla 14). El encargo es construible igual; el plano muestra como estado las celdas que hoy están bajo el agua.
- **Si un encargo se planifica donde hoy hay agua:** es construible si la orografía lo permite; sus tramos de corte esperan Bajo agua mientras la haya (regla 14). El agua no lo deja Bloqueado.
- **Si un tramo deja una depresión sin salida:** el agua que llegue se acumula ahí por las reglas de `agua/hidrologia`; terraformación no crea ninguna charca.
- **Si una excavación conecta con agua que ya existe:** el tramo que abre la conexión es el último de los cortes (regla 3), y el agua entra al terminarlo, no antes. Si hoy hay agua junto a la conexión, el plano lo avisa (regla 3, punto 4). Los rellenos que esperan su tierra van después, aunque queden bajo agua. Con varias conexiones (un canal entre el cauce del río y una hondonada con agua, por ejemplo), al terminar la primera el resto de cortes ya no pasa a Bajo agua y se excava con el agua que entró (regla 3, punto 4).
- **Si dentro del área de un corte hay agua que no se va:** sus tramos esperan bajo agua, con su marca y el aviso de la regla 15, hasta que se seque o el jugador cancele; desviar el agua es cosa de otro encargo (regla 14).
- **Si un muro de piedra espera la piedra de un corte de su encargo:** ese corte va antes que el muro (regla 3, punto 2), aunque toque agua y aunque no dé toda la piedra: nunca es tramo de conexión, y si abre agua cuenta como apertura (regla 3, punto 4). Su piedra queda comprometida con el muro (regla 4). Si la piedra no alcanza ni con los acopios y las existencias, el muro queda "esperando material" (reglas 9 y 15).
- **Si un encargo toca un muro terminado o una pared de roca ajenos:** es construible si no les quita el apoyo, y rellenar contra ellos se puede. Si excava bajo su base o, en un muro, junto a su lado alto por debajo de la coronación, no es construible (regla 9). Para quitar un muro hay que demolerlo con su encargo (regla 9).
- **Si el jugador no ha colocado ningún acopio:** se crea uno automático (regla 5).
- **Si la huella de un encargo pisa un acopio:** es construible. La obra lo vacía antes con su tramo de vaciado y lo retira; con el acopio con agua, el vaciado espera Bajo agua (regla 5).
- **Si el jugador coloca un acopio sobre un camino:** se acepta. Sus celdas no se pueden recorrer mientras guarde algo, sin partir el camino (regla 5).
- **Si un acopio se llena:** lo que no cabe va al siguiente más cercano y, si no hay sitio en ninguno, a uno automático nuevo (regla 5).
- **Si se mezcla tierra de distintos sustratos:** cada metro cúbico conserva su sustrato y su suelo; el relleno forma un estrato por tipo, en el orden de la regla 6.
- **Si un muro tendría que ser más alto que su máximo:** el muro se hace de la altura máxima y el resto lleva talud encima, con su coste y su huella (F5).
- **Si el talud no aterriza** (ladera tan empinada como el talud o más): esa parte no es construible sin muro (regla 8).
- **Si se cancela con tierra en camino o reservada:** lo reservado que no ha salido vuelve a su origen, sin moverse; lo que va en camino termina en el acopio más cercano al punto donde esté (regla 12). Cancelar no transporta nada gratis.
- **Si se cancela una terraza después de levantar sus muros y antes de cavar o rellenar a su lado:** esos muros se quedan como muros libres; para quitarlos se demuelen (regla 12).
- **Si se rellena a un lado de un muro libre:** ese pasa a ser su lado alto y desde entonces cortar ahí bajo la coronación le quita el apoyo (regla 9a).
- **Si se quiere editar el muro de abajo de una pila:** solo lo que no tiene nada encima, o ampliarlo por sus extremos (regla 9c).
- **Si se quiere colocar un edificio en la huella de un encargo sin terminar:** no se puede (regla 11).
- **Si se cancela un encargo a medias:** los bordes verticales se cierran con talud, cortando el lado alto sin terminar o rellenando el lado bajo, y lo que queda es terreno sin marca (regla 12; pregunta 7, opción a).
- **Si el jugador coloca un acopio donde hoy hay agua:** se acepta; los colonos no lo preparan ni lo usan mientras esté con agua (regla 5, con la histéresis de la regla 14).
- **Si el acopio más cercano está con agua:** el excedente, lo comprometido, lo vaciado y lo devuelto van al siguiente por cercanía, o a uno automático nuevo (regla 5); lo que ya iba hacia él espera a que el agua se vaya. Una reserva nueva también se lo salta y toma de los siguientes; una hecha antes de que llegara el agua se mantiene y su transporte espera (pregunta 8).
- **Si la única tierra o el único material disponible están en acopios con agua:** el tramo queda Esperando tierra o Esperando material, con su marca y el aviso en el acto de la regla 15, y reserva cuando el acopio sale de con agua. Lo que guarda sigue en las existencias (regla 5; pregunta 8, opción a). Un cierre que tendría que rellenar con esa tierra no se encarga y el borde queda como escalón abierto por falta de tierra (regla 12).
- **Si un cierre no se puede hacer** (bajo agua, sin tierra, entre dos caminos, con un talud que no aterriza, sobre algo que no se puede pisar o quitando el apoyo a un muro o una pared de roca; un acopio, solo si está con agua): el borde queda como escalón abierto, con su aviso, y el encargo termina de cancelarse (regla 12). El escalón se ve como terreno; su marca, solo con una herramienta de terreno abierta. Se puede consultar y desaparece cuando otra obra deja el borde sin desnivel vertical.
- **Si un encargo cierra la entrada o la salida del río:** es construible; el caudal sigue entrando por los puntos de entrada del borde (`agua/hidrologia`, regla 2) y el agua se embalsa donde la orografía la deje (regla 11; `agua/hidrologia`, regla 13).
- **Si se excava roca muy honda:** se puede, pero cada metro cúbico cuesta más (regla 7, F3).
- **Si una tierra comprometida se queda parada:** queda libre tras `dias_atasco_aviso` días de su relleno parado por una causa ajena (regla 4).
- **Si hay colonos sobre un tramo cuando cambia su altura:** se recolocan encima del terreno nuevo. Cómo, lo decide quien los mueve.
- **Si un encargo se queda sin tierra y no hay de dónde traerla:** sus tramos de relleno siguen en "esperando tierra" hasta que la haya, con su marca en el mundo y el aviso de la regla 15. Nada se rellena con tierra inventada.
- **Si el agua sube sobre un tramo de relleno:** sigue (regla 14).
- **Si se rellena en parte una zanja excavada:** queda el terreno que resulta, sin marca (regla 11). Ningún relleno lleva aviso de dique.
- **Si el relleno cruza un cauce, una rambla o un meandro:** es construible y el plano no avisa de lo que hará el agua (regla 11); el agua responde al terminar cada tramo.

## Dependencias

**Terraformación depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (aprobada) | Fuerte | Altura y columna de estratos iniciales; mapa estático del agua; afloramientos; `tipo` tierra o roca de cada sustrato (su regla 6; regla 7) | — |
| agua/hidrologia (aprobada) | Fuerte | Cambios de altura → respuesta; lámina de agua → tramos bajo agua | — |
| partida/tiempo (aprobada) | Fuerte | Fases del paso y orden total de los comandos (reglas 10 y 12); día de juego (regla 1) | — |
| construccion/obras | Fuerte | Ejecuta los tramos dentro del orden mínimo | Especificación en `construccion/obras` (borrador); en modo de validación, aplica directamente, en el orden mínimo (ciclo 7 del mapa de sistemas) |
| produccion/recursos-y-materiales (borrador) | Fuerte | IDs `tierra`, `piedra`, `madera`, `lena` y `residuos_vegetales`; atributos de la tierra; existencias, reservas y compromisos (su F3); montones sueltos y celda libre (su regla 9) | — (en validación, las existencias las fija el escenario: su regla 6c) |
| logistica/transporte | Fuerte | Llevar la tierra, la piedra y el material, con su coste | En validación, se mueven sin transporte ni coste |
| logistica/almacenamiento (borrador) | Débil | Adónde van la madera, la leña y el residuo vegetal de las plantas retiradas y los montones sueltos de la huella: al más cercano entre la celda libre y un almacenamiento con hueco (su regla 13); vaciado de un almacenamiento pisado por una obra (su regla 14; regla 5 de aquí) | Hasta su implementación: montón suelto en la celda libre más cercana fuera de la huella (decisión del usuario, 2026-11-26) |
| mundo/suelo (borrador) | Débil | Propiedades que viajan con la tierra (`mo_pct` y `ph`); capa fértil | Hasta su implementación, solo viajan el sustrato y la marca "con suelo" |
| ecologia/vegetacion (borrador) | Débil | Madera, leña y residuo vegetal por planta retirada, según su tamaño y estado (su F11) | Hasta su implementación: la cantidad de una adulta plena de la lista de especies de `data/` (`mundo/generacion-del-mapa`) |
| logistica/caminos, construccion/edificios | Débil | Restricciones de la regla 11 | — |
| interfaz/avisos | Débil | Avisos de obra parada (regla 15) | Sin aviso; la marca en el mundo basta |
| interfaz/ciclo-de-luz (borrador) | Débil | Garantía de noche para la marca de tramo bajo agua: sin sombreado, sin niebla ni procesado de pantalla; y para todas las marcas de obra, que no las tapan el agua, la lluvia ni las nubes de clima (su regla 10; propagación de luz-rev, 2026-11-26; 9a) | — |

**Dependen de terraformación:** agua/hidrologia (responde a los cambios), mundo/clima (lee el relieve que deja la obra para el microclima: cota, pendiente y orientación), agua/obras-hidraulicas, logistica/caminos, produccion/recoleccion (comparte `horas_retirar_planta` para la tala, regla 13), produccion/zonas, construccion/edificios, mundo/suelo, interfaz/herramientas-de-trazado (base) e interfaz/capas-de-informacion. Generación, hidrología, clima, caminos y herramientas de trazado ya la nombran; los demás tendrán que hacerlo cuando tengan especificación.

## Parámetros (van a data/)

Valores propuestos; se revisan tras el spike y con las especificaciones de obras y trabajo.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `tamano_tramo_m` (múltiplo de la celda) | 4 | 2–16 | El agua cambia a saltos grandes | Muchas ediciones al render (R-06) | Regla 3 |
| `espesor_capa_m` | 1 | 0,3–3 | Raramente aflora el fondo; cuesta mucho hacer capa fértil | Cualquier zanja destruye la capa fértil | Regla 6, suelo |
| `horas_excavar_m3` | 2 | 0,5–8 | Terraformar es inviable | Deja de ser "lenta y costosa" | F3 |
| `horas_rellenar_m3` | 1 | 0,2–4 | Rellenar cuesta más que excavar | — | F3 |
| `factor_trabajo_roca` | 6 | 2–20 | La roca es intocable | Da igual excavar roca o tierra | F3, regla 7 |
| `factor_trabajo_roca_macizo` | 12 | ≥ `factor_trabajo_roca`, hasta 40 | Mesetas, canteras y la roca bajo un afloramiento agotado intocables | Rebajar una meseta o seguir picando bajo un afloramiento da piedra casi al precio del afloramiento (contra D4 de generación) | F3, regla 7 |
| `incremento_trabajo_roca_por_m` | 0,1 | 0–1 | Las canteras hondas son inviables | Piedra sin límite al mismo precio (contra D4 de generación) | F3, regla 7 |
| `horas_muro_m2` (madera / piedra) | 2 / 4 | 1–20 | Nadie hace terrazas | Muros gratis | F3 |
| `horas_demoler_muro_m2` (madera / piedra) | 1 / 2 | 0,5–20 | Nadie demuele un muro | Demoler sale gratis | F3, regla 9 |
| `horas_retirar_planta` (compartido con la tala de `produccion/recoleccion`; decisión del usuario, 2026-11-26) | 1 | 0,1–8 | Nadie terraforma en el bosque ni tala | Tala gratis con cualquier encargo | F3, regla 13; `produccion/recoleccion` (tala) |
| `angulo_talud_max_grados` (grava / arena / limo / arcilla / roca) | 35 / 30 / 25 / 40 / 90 | En tierra, más que `pendiente_natural_max_grados` de generación (su V6) y hasta 89; 90 solo en roca | Paredes de tierra irreales | Taludes enormes | F4, regla 8 |
| `ancho_talud_max_m` | 50 | 10–200 | Huellas enormes en ladera | Laderas suaves que piden muro | F4, regla 8 (tope técnico, D3) |
| `altura_muro_max_m` (madera / piedra) | 1,5 / 3 | 0,5–5 | Muros irreales | Terrazas imposibles en ladera | F5 |
| `material_muro_por_m2` (madera / piedra), en m³ | 0,1 / 0,5 | 0,05–1 | Muros carísimos y gruesos | Muros casi gratis | F5, regla 9 |
| `capacidad_acopio_m3` | 2000 | 200–20000 | Montones enormes | Acopios por todas partes | Regla 5 |
| `horas_preparar_acopio` | 8 | 0–100 | Nadie coloca acopios | Acopios gratis | Regla 5, F3 |
| `histeresis_bajo_agua_m` | 0,02 | 0,01–0,1 | Tramos que siguen parados con poca agua | Tramos que parpadean | Regla 14 |
| `dias_atasco_aviso` | 5 | 1–30 | El jugador se entera tarde | Avisos por esperas normales | Regla 15 |

## Requisitos visuales y sonoros

- **Marcas de obra, no del mundo** (criterio del usuario, 2026-11-25). Las marcas de trabajo (el plano, la huella, los tramos y sus estados, Cerrando, Bloqueado y la marca del escalón abierto) solo se ven mientras una herramienta de terreno está abierta o mientras el encargo existe sin terminar (confirmado sin empezar, Empezado, Bloqueado o Cerrando). Sin obra ni herramienta, se ve el terreno natural tal como lo dejó el trabajo, con sus estratos, sin ninguna marca de "aquí se excavó", "zanja" ni "aquí se terraformó". Un encargo Terminado o Cancelado no deja marca.
- **Objetos del mundo, no marcas.** Se siguen viendo sin obra porque son cosas que existen en el mundo, no avisos: los acopios (montones de tierra y piedra, regla 5), los muros y las paredes de roca (regla 9) y la cara vertical de tierra de un escalón abierto (regla 12), que se ve como terreno.
- **La rejilla nunca se ve** (decisión D37 del usuario, 2026-12-13; cambio admin). El juego se percibe como de diseño y construcción libre: los bordes de lo terraformado y construido siguen la forma que dibujó el jugador, y el avance y las marcas de obra se muestran sobre esa forma, no sobre casillas ni cuadros de tramo. La rejilla y los tramos se quedan como están por debajo, como recurso técnico. Se comprueba con capturas (`pruebas.md`, CA-98). Con una obra a medias, el terreno a la vista avanza siguiendo la forma dibujada, sin cuadros de tramo (D43); el talud que no aterriza (D35) se marca como un trozo del borde de la forma dibujada, sin casilla (D44).
- **Plano:** el terreno objetivo se ve superpuesto y translúcido sobre el actual. Corte, relleno y taludes añadidos se distinguen con rayados o flechas, no solo con color (lo detalla `interfaz/herramientas-de-trazado`).
- **Obra en curso:**
  - los tramos terminados cambian de altura de una vez en la simulación; en la vista, el terreno avanza siguiendo la forma dibujada, sin que se note el corte entre tramos hechos y sin hacer (D43, 2026-12-13); puede suavizar el cambio con una transición corta (el coste de render lo decide el spike R-06);
  - los colonos cavan;
  - los montones de acopio crecen y menguan según su volumen;
  - un tramo bajo agua, uno esperando tierra y uno esperando material llevan en el mundo su icono y su patrón propios (regla 15), sobre la parte que les toca de la forma dibujada, sin cuadro de tramo (D37); la marca de un tramo bajo agua se dibuja por encima del agua y sin sombreado: la luz y el tono del ciclo de luz no le afectan, ni la niebla ni el procesado de pantalla, así que se lee igual de día, de noche y con la luz fija (`interfaz/ciclo-de-luz`, regla 10; propagación de luz-rev, 2026-11-26). No es una marca de estado crítico: como las demás marcas, el terreno, la vegetación y los edificios la pueden tapar;
  - un encargo en Cerrando y un encargo bloqueado llevan también su marca propia (regla 15); al terminar o cancelarse del todo, desaparecen;
  - **ninguna marca de obra de terraformación** (no solo la de tramo bajo agua: también esperando tierra, esperando material, Cerrando, Bloqueado y la del escalón abierto) la tapan el agua, la lluvia ni las nubes de clima; las marcas críticas van encima de las demás, y la parte tapada de una marca crítica se dibuja con un trazo distinto (`interfaz/ciclo-de-luz`, regla 10, 9a; decisión del usuario, 2026-11-26).
- **Con una herramienta de terreno abierta:** además de su plano, cada escalón abierto lleva su marca con su causa (regla 12). El talud que no aterriza se marca en el trozo de borde de la forma dibujada que le toca, nunca con una casilla (D35, D44).
- **Estratos a la vista:** en una zanja que pasa la capa se ve aparecer la grava del fondo, y la roca cortada se ve como roca.
- **Muros y paredes de roca:** se distinguen por material (madera, piedra, roca) con forma o textura propia, no solo con color.
- **Lo que necesita la vista:** altura y estrato superficial de cada punto, y la columna de estratos de las celdas junto a una cara vertical (escalón, muro o pared); el encargo, con sus alturas objetivo, su huella y el estado de cada tramo; los acopios, con el volumen por tipo; los muros y paredes de roca, con su línea, sus cotas y su material; y los escalones abiertos, con su borde y su causa.
- **Sonido:** palas en tierra y picos en roca durante la obra. Lo especifica el sound-designer.

## Requisitos de interfaz

- **Herramientas:** nivelar (allanar), excavar, rellenar (elevar), muro, terrazas y plano inclinado (`interfaz/herramientas-de-trazado`, reglas 17–23). Cada una con:
  - un cuentagotas para tomar la altura objetivo (del lecho o de la superficie del agua) y un ajuste numérico (B: world-generation); la altura se lee también respecto a la superficie del agua de hoy cuando el área la toca;
  - las formas de `interfaz/herramientas-de-trazado`, regla 18;
  - la opción "respetar caminos" (regla 11), activada al abrir la herramienta.
- **Antes de confirmar:** corte, relleno y balance de tierra por sustrato (si sobra o falta), piedra producida, trabajo estimado, material de los muros, plantas que se retirarán, los acopios que la obra vaciará con lo que guardan, y el acopio al que irá el excedente. Cada problema y cada aviso con la clase de la tabla de `interfaz/herramientas-de-trazado`, regla 3. Los avisos dicen el estado de hoy o el efecto seguro de la propia obra (pasarela borrada, regla 11; el agua que hoy está junto a la conexión entrará con la apertura, regla 3; plantas retiradas), nunca lo que podría hacer el agua (regla 11). El agua de hoy sobre el área se muestra como estado y no hace el plano no construible (regla 14).
- **Durante la obra:** progreso por tramos, estados visibles en el mundo y en la ficha ("esperando tierra", "esperando material", "bajo agua", "cerrando" y "bloqueado") y botón de cancelar. La ficha de un encargo bloqueado dice el motivo, la obra que lo causa (y lleva la vista a ella) y cómo se resuelve (regla 15).
- **Columna bloqueada por una acequia** (Cambio admin 2026-11-30, `interfaz/herramientas-de-trazado/extension.md`, propuesta 3): al tocar con una herramienta de terreno la columna de una celda de una cara con acequia, la herramienta dice, en texto traducible, que está **bloqueada por una obra hidráulica** y que se resuelve demoliendo antes la acequia (`agua/obras-hidraulicas`, regla 3). Es el estado de hoy (ya establecido en la regla de las obras hidráulicas de este documento: las dos celdas de la cara no admiten cambio de columna mientras la acequia exista); no cambia ninguna regla.
- **Escalón abierto:** se puede consultar en el mundo (su marca, solo con una herramienta de terreno abierta); dice su causa (agua, sin tierra, entre caminos, talud que no aterriza, lo que pisaría, o el muro o la pared de roca a los que quitaría el apoyo) y que se resuelve con otro encargo (regla 12). La ficha de un lote muestra el progreso de cada escalón.
- **Al cancelar un encargo empezado:** el diálogo dice qué cierre se encargará (metros de borde y trabajo estimado) y qué bordes quedarán como escalón abierto (regla 12), con una consulta que no cambia el estado.
- **Acopios:** se pueden colocar a mano, también sobre un camino, y su ficha dice que corta el paso (regla 5). Su ficha muestra el volumen por sustrato, con suelo o sin él, la piedra y la madera, en texto, y si está con agua, como estado: mientras lo esté no entra ni sale nada y lo que guarda no se reserva (regla 5; octava revisión).
- **Muros:** su ficha muestra el material, las cotas y el estado, y ofrece "demoler muro" si está terminado y su encargo no está sin terminar (regla 9; `interfaz/herramientas-de-trazado`, regla 23). Con las mismas condiciones ofrece subir, bajar, recortar, ampliar y apilar (reglas 9b y 9c); lo que no se puede dice su motivo, por ejemplo que hay otro muro encima. La vista previa muestra lo que se paga o se recupera. Los controles de la herramienta son de `interfaz/herramientas-de-trazado`, que todavía no los describe.

📌 Interfaz: la herramienta de terreno está especificada en `docs/10-sistemas/interfaz/herramientas-de-trazado/`. La ficha del acopio y el aviso de obra parada son de `interfaz/avisos` y de las fichas, que aún no tienen especificación.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| mundo/generacion-del-mapa | Columna de estratos de cada punto (regla 6); altura inicial; mapa estático del agua (regla 7); afloramientos finitos (regla 4); pendiente natural por debajo del menor ángulo de talud de tierra (F4, V6) | Reglas 3, 6, 7, 8 y 14 |
| agua/hidrologia | Respuesta a los cambios de altura (regla 15); `profundidad_visible_min_m` (regla 6); acuífero (regla 10); salida del río (regla 13) | Reglas 3, 11, 14 y 17 |
| logistica/caminos | Caminos como borde duro o borrados en parte (su regla 12); pasarela: tablero que no corta el terreno y pilares con apoyo (regla 9); celdas que no se pueden recorrer bajo un acopio (regla 8); estados Bloqueado y En reemplazo | Reglas 11 y 12; estados |
| partida/tiempo | Fases del paso (regla 12), orden total de los comandos (regla 10), día de juego (regla 1) | Reglas 3 y 16; Cadencias |
| interfaz/herramientas-de-trazado | Plano y estados (reglas 1 y 6), clases de validez (regla 3), subherramientas y formas (17–23), huella (22b) | Reglas 1, 2, 8, 11 y 12; Requisitos de interfaz |
| construccion/obras (`construccion/obras/especificacion.md`, borrador) | Ejecución de los tramos | Reglas 2 y 3 |
| produccion/recursos-y-materiales (borrador) | Tierra, piedra, madera, leña y residuo vegetal (regla 12); existencias, reservas y compromisos (reglas 7 y 8, F3); montones sueltos, celda libre y excepción de las plantas retiradas por una obra (regla 9); madera, leña y residuo vegetal (regla 10); montón con agua en una huella (Casos límite) | Reglas 4, 5, 7, 9, 13 y 14 |
| logistica/transporte (aprobada, 2026-11-30) | Transporte y su coste (pedidos, traslados y vaciados); la tierra corte→relleno es de los constructores | Regla 4 |
| interfaz/ciclo-de-luz (borrador) | Regla 10 (marcas sin sombreado, sin niebla ni procesado de pantalla; ni agua, ni lluvia ni nubes las tapan) | Requisitos visuales (obra en curso) |
| logistica/almacenamiento (borrador) | Destino de la madera, la leña, el residuo vegetal y los montones sueltos (su regla 13); almacenamiento pisado por una obra (su regla 14) | Reglas 5 y 13 |
| mundo/suelo (borrador) | Propiedades del suelo que viajan con la tierra (`mo_pct` y `ph`); capa fértil | Regla 6 |
| ecologia/vegetacion (sin especificación) | Producto de las plantas retiradas | Regla 13 |

## Pendiente de arquitectura (→ ADR)

- **Del spike R-06:** coste de mandar al render cada tramo terminado (datos, malla y colisión); agrupar las ediciones por zona del terreno y por fotograma; dibujar el plano como proyección sobre el terreno.
- **Del spike R-01/R-04/R-06:** la celda (A_celda) y, con ella, el `tamano_tramo_m` razonable y la tolerancia de las comparaciones de pendiente y distancia.
- **Representación de muros y paredes de roca:** entidades sobre la rejilla del terreno y su costura con él, también el muro con talud encima.
- **Representación del escalón vertical de tierra** (el temporal de la regla 8 y el escalón abierto de la regla 12): cara vertical como entidad, o rampa de una celda aceptada; y cómo lo ve hidrología.
- **Mapa estático del agua** que entrega generación (regla 3, punto 4, y regla 14) y **orden fijo de las celdas** de un tramo (regla 4).
- **Referencia fija de F3** en las celdas que no son de afloramiento (regla 7): cómo se guarda la superficie inicial por celda y si va en el guardado o se recalcula desde la semilla al cargar.
- **Guardado e invalidación de las entidades** (muros, paredes de roca, escalones abiertos y acopios), no solo del terreno. Las marcas de obra no se guardan: salen del estado de los encargos sin terminar y de la herramienta abierta (regla 11, "Sin marcas en el terreno").
- **Representación de la columna de estratos** de cada punto.
- **Unidades de volumen** que hagan exacto el balance de tierra.
- **Clave canónica de los comandos de un mismo paso** (regla 16): es el orden total de `partida/tiempo` (regla 10), y su ADR la fija (orden entre orígenes y numeración).
- **Huella del acopio** en planta según su capacidad.
- **Prioridad entre reservas** de las existencias cuando varias obras piden lo mismo (antigüedad o identificador), con `logistica/transporte`.
- **Rango y precisión de la altura** del mundo, porque la roca no tiene fondo.
- **Tope de ediciones del terreno por fotograma** y cálculo incremental del plano fuera del hilo principal. **El cálculo incremental del plano fuera del hilo principal queda resuelto en ADR-0016 D9** (aprobado el 2026-12-02): el plano (celdas de cada tramo, alturas objetivo, volúmenes, taludes y muros) se calcula dentro de la consulta de la vista previa, en un hilo de trabajo, y se reutiliza por tramo cuando ni su geometría ni el terreno que toca han cambiado; el resultado incremental es idéntico al completo. Vale también para la terraformación que pide un camino de rasante fija. El tope de ediciones por fotograma sigue pendiente de su ADR.
- **Frontera con `agua/obras-hidraulicas`:** canales más finos que la celda como objetos sobre el terreno (R-04, R-06).
- **Bordes que siguen la forma dibujada** (D37, 2026-12-13): cómo se suavizan los bordes del terreno, los muros y las marcas para que no se vea la rejilla; dónde se conserva la forma dibujada por el jugador (hoy el encargo se resuelve a celdas); cómo avanza el terreno a la vista con una obra a medias sin enseñar el tramo (D43); cómo se reparte en el borde dibujado la marca de un talud que no aterriza (D44); y cómo casa lo que se ve con lo que la simulación valida y recorre. Sin decidir.
- **Guardado del terreno editado:** semilla más ediciones, o cambios por zona. Lo comparte con `mundo/generacion-del-mapa`.
- **Invalidación** de lo que depende del terreno al cambiar un tramo: plantas, colisión y rutas.

## Preguntas abiertas

Abiertas, con la opción recomendada ya aplicada (cambio admin del 2026-12-14, muros):

- **M7** [PREGUNTA: aplicada la recomendada] Coronación del muro libre (regla 9a): al dibujar viene marcado «sigue el terreno»; la altura de un muro plano se cuenta sobre la base más alta de la línea; al ampliarlo mantiene su coronación.
- **M3** [PREGUNTA: aplicada la recomendada] El lado alto de un muro libre lo fija el primer relleno; con los dos lados a la vez, ninguno (regla 9a). Alternativa: elegirlo al dibujar.
- **M4** [PREGUNTA: aplicada la recomendada] Subir y bajar cambian la altura; recortar y ampliar, la longitud; bajar hasta 0 no se admite (se demuele); subir no cambia el material (regla 9b).
- **M5** [PREGUNTA: aplicada la recomendada] Apilar es un encargo aparte sobre un muro terminado, se admite el mismo material sobre sí mismo y un encargo no admite dos muros en una celda (regla 9c).
- **M6** [PREGUNTA: aplicada la recomendada] «Hacia los lados si hay sitio»: se edita lo que no tiene nada encima y el de abajo se puede ampliar por sus extremos; el de arriba solo se amplía sobre el de abajo (regla 9c).

Cerradas:

- ~~M1~~. Cerrada el 2026-12-14 (D92): al cancelar, los muros ya levantados se quedan; los que sobren se demuelen.
- ~~M2~~. Cerrada el 2026-12-14 (D93): se elige al construir entre seguir el terreno y plana por arriba (regla 9a).

1. ~~Referencia de profundidad del coste de la roca~~ (T-D1). Cerrada el 2026-11-25: en un afloramiento, p se mide desde su base, la superficie que tendría el terreno sin él (`mundo/generacion-del-mapa`, regla 4); aplicado en F3 y la regla 7, con la referencia fija por celda (quinta revisión), y en `pruebas.md` (CA-67, CA-80 a CA-83).
2. ~~Roca por encima de la base de un afloramiento~~ (F3). Cerrada el 2026-11-25 (decisión del usuario): cuenta con p = 0, solo `factor_trabajo_roca`. En `pruebas.md`: CA-80 y CA-82.
3. ~~Encargo de la obra nueva de un camino En reemplazo que se parte~~. Cerrada el 2026-11-25 (decisión del usuario, opción a): el encargo se cancela (pasa por Cerrando y lo hecho se queda) y cada resto recibe un encargo nuevo para lo que le falta, que no solapa con la obra ajena, como con un tramo En obra (`logistica/caminos`, regla 12). Aplicado en la regla 11, la regla 12 y los estados, y en `pruebas.md` (CA-88a a CA-88d) en la sexta revisión.
4. ~~La zanja del jugador como marca persistente por celda~~ (`logistica/caminos`, octava revisión; sexta revisión). Cerrada el 2026-11-25 con la opción a (marca persistente) y revocada el mismo día por el criterio del usuario (sin marcas persistentes ni avisos predictivos): no hay "zanja del jugador" como concepto propio; una zanja cuenta como cauce u hondonada solo por su forma. Retirada de las reglas 1 y 11, "Cadencias", la interacción con caminos y herramientas, los casos límite y "Pendiente de arquitectura"; en `pruebas.md`, CA-64 reescrito y CA-91a a CA-91d retirados (sustituidos por CA-92a a CA-92c).
5. ~~Roca por debajo de la base de un afloramiento~~ (sexta revisión). Cerrada el 2026-11-25 (decisión del usuario, opción b): por debajo de la base paga `factor_trabajo_roca_macizo`, también cuando el afloramiento ha desaparecido; por encima sigue con p = 0 y `factor_trabajo_roca`. Aplicado en la regla 7, F3 y sus ejemplos, los parámetros y en `pruebas.md` (CA-80, CA-81, CA-82, CA-84 y CA-84b).
6. ~~¿Quita la marca de zanja un relleno completo?~~ Cerrada el 2026-11-25 sin decisión propia: deja de tener sentido porque ya no existe la marca de zanja (pregunta 4, revocada). Lo que pedía la opción (c) sale solo: una zanja rellenada deja de ser cauce u hondonada cuando su forma ya no lo es, sin guardar nada por celda.
7. ~~Cancelar una terraformación empezada: ¿cierres o terreno tal cual?~~ Cerrada el 2026-11-25 (decisión del usuario, opción a): se mantienen los taludes de cierre de la regla 12, sin marca; el terreno queda como lo dejan los tramos terminados y los cierres, y donde no hay cierre posible, un escalón abierto. Aplicado en la regla 12 y los casos límite, y en `pruebas.md` (CA-93e).
8. ~~Reservar de un acopio con agua~~ (regla 5; séptima revisión). Cerrada el 2026-11-25 (decisión del usuario, opción a): una reserva nueva se salta los acopios con agua, igual que el excedente; si solo hay tierra (o material) en acopios con agua, el tramo queda Esperando tierra (o Esperando material), con su marca y su aviso, y el aviso en el acto no los cuenta; una reserva hecha antes de que llegue el agua se mantiene y espera. Aplicado en las reglas 4, 5, 9 y 15, los estados del tramo, "Cadencias" y los casos límite, y en `pruebas.md` (CA-93j a CA-93n). Las opciones descartadas, (b) marca de bajo agua sobre el tramo que espera su transporte y (c) sin estado propio, quedan en `revisiones.md`.
9. ~~Reglas que no son física~~. Cerrada el 2026-11-25 (decisiones del usuario: «la única limitación es la física»; preguntas de la propuesta admin resueltas con su opción recomendada, 2026-11-25; acopio transitable en cuanto se vacía y que corta el paso en cualquier sitio, 2026-11-26). Muros y paredes de roca solo bloquean lo que les quita el apoyo, y hay encargo de demoler (reglas 7, 9, 11 y 12); una obra vacía el acopio que pisa, un acopio puede ir sobre un camino y se mantiene que dos encargos no se solapen (regla 5); la pasarela cae solo si el tablero corta el terreno o un pilar pierde su apoyo (regla 11); D3 y D4 se mantienen como técnicos (regla 8); se mantiene "no se terraforma bajo un edificio". D2 (excavar bajo agua somera) queda sin decisión.
10. ~~Madera de un montón y el acopio~~ (propagación de recursos-rev, 2026-11-26). Cerrada el 2026-11-26 (decisión del usuario, opción a): un acopio colocado sobre un montón nunca absorbe su madera; solo absorbe tierra y piedra, y el resto se traslada fuera como cualquier montón de una huella. Aplicado en la regla 5 y en `pruebas.md` (CA-24f, CA-24g). Texto original: El acopio guarda la madera de los muros cancelados y no la de las plantas (regla 5), pero un lote de recursos no guarda su origen (`produccion/recursos-y-materiales`, regla 4). Cuando un acopio se coloca sobre un montón con madera, ¿la absorbe? Opciones: (a) no: el acopio nunca absorbe madera de un montón, que en el MVP solo viene de plantas o de pasarelas recuperadas; (b) sí: «materiales de obra» se lee por recurso, y toda madera es de obra, con lo que la regla 5 deja de distinguir por origen; (c) los lotes de madera guardan su origen (cambio en recursos). Recomendada: (a), que mantiene la decisión de cfa2598 sin tocar recursos.
11. ~~Obra a medias y D37.~~ Cerrada el 2026-12-13 (D43, decisión del usuario, opción a): el terreno a la vista avanza siguiendo la forma dibujada, sin cuadros de tramo; la simulación no cambia.
12. ~~Talud que no aterriza (D35) y D37.~~ Cerrada el 2026-12-13 (D44, decisión del usuario, opción a): se marca un trozo del borde de la forma dibujada, sin casilla.

Las decisiones de las revisiones de diseño primera a cuarta (2026-11-23) están en las reglas y en `revisiones.md`. De la cuarta: roca sin fondo con trabajo creciente con la profundidad (T-D1), acopios con coste, vaciado y retirada (T-D2), el río como orografía sin ninguna protección, tampoco en su entrada y su salida (T-D3), y tierra comprometida que queda libre si se para por una causa ajena (T-D4). De la quinta (2026-11-25): la pared de roca no bloquea a un encargo que solo corta roca en sus celdas (T-D5), `factor_trabajo_roca_macizo` para la roca que no es de afloramiento (T-D6) y tramos en pausa en un encargo Bloqueado (T-D7). Tras la sexta (2026-11-25): roca por debajo de la base de un afloramiento con `factor_trabajo_roca_macizo` (pregunta 5); la zanja del jugador como marca persistente (pregunta 4) se aplicó y quedó revocada ese mismo día por el criterio del usuario: se avisa del estado, no de la predicción, y las marcas son de la obra, no del mundo. Después (2026-11-25, decisiones del usuario): al cancelar se mantienen los cierres sin marca (pregunta 7, opción a); se mantienen el aviso de pasarela borrada (regla 11) y el de conexión, que el agua de hoy entrará con la apertura (regla 3; el momento lo precisó la séptima revisión), porque son el efecto seguro del plan; el agua no es una entidad, y el juego valida la física, no el estado del agua (reglas 5 y 14); una reserva nueva se salta los acopios con agua (pregunta 8, opción a). La referencia de F3 en las celdas que no son de afloramiento es la superficie inicial que terraformación guarda al empezar la partida (regla 7; alineación pedida por la revisión de generación del 2026-11-25).
