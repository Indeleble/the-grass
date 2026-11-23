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

Cada cambio de altura entra en vigor en cuanto se termina una parte de la obra, y el agua lo sigue (`agua/hidrologia`, regla 13). Una zanja más baja que el terreno se convierte en cauce, una depresión en charca y un terraplén en dique. Por eso es una de las herramientas centrales del juego.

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
   - Cada tramo terminado cambia la altura de una vez, y hidrología responde en el mismo paso (`agua/hidrologia`, regla 13).
   - Obras decide el orden de los tramos (quién y cuándo), dentro de este orden mínimo:
     1. Las plantas de un tramo se retiran antes de que cambie (regla 13).
     2. Un muro va antes que los tramos cuyas celdas tocan su línea (regla 9).
     3. Un tramo de relleno solo empieza con su tierra reservada (regla 4). Mientras el encargo o su lote tenga tramos de corte pendientes, obras los ejecuta antes que los de relleno que esperan esa tierra.
     4. El tramo que une una excavación con agua que ya existe (cauce, charca o río) va el último del encargo, para que el agua no inunde lo que queda por cavar.
   - En el modo de validación, el orden es el mismo, y dentro de cada paso, por identificador de tramo.
4. **Balance de tierra (pilar 3; elección del usuario, 2026-11-21).**
   - Excavar produce tierra, en metros cúbicos. La tierra de un tramo de corte está disponible al terminar ese tramo.
   - Elevar y rellenar consumen tierra.
   - Dentro de un mismo encargo, o de un mismo lote de terraza, la tierra excavada va directamente a sus tramos de relleno (elección del usuario, 2026-11-23). Solo el excedente va al **acopio**.
   - Si falta tierra, el tramo de relleno espera ("esperando tierra") hasta que se le reserve tierra de un acopio o de otra excavación terminada.
   - Ni se crea ni se pierde tierra. El balance es exacto por sustrato y por tierra con suelo o sin él (→ ADR: unidades de volumen sin error acumulado).
   - El coste de llevar la tierra según la distancia no está en la F3: lo pone `logistica/transporte` (elección del usuario, 2026-11-23).
5. **Acopios** (elección del usuario, 2026-11-23).
   - Un acopio es un montón visible en el suelo que guarda tierra, por sustrato y con suelo o sin él, y piedra. Es un almacén, no terreno: no cambia el agua ni el agua lo cambia en el MVP.
   - Tiene una capacidad de `capacidad_acopio_m3`. Al llenarse, se crea otro al lado.
   - El jugador lo coloca donde quiera, salvo sobre agua visible, sobre un edificio o un camino, o dentro de la huella de un encargo sin terminar. Un acopio dentro de la huella de un encargo nuevo hace esa parte no construible, como un edificio.
   - El excedente va al acopio con sitio libre más cercano al centro del tramo que lo produce, en línea recta; si empatan, al de menor identificador. Una reserva de tierra se toma igual, del acopio más cercano al tramo que la necesita que tenga tierra.
   - Si no hay ningún acopio con sitio, se crea uno automático junto al encargo, en el punto libre más cercano al centro del encargo que esté fuera de su huella, de edificios, de caminos y del agua visible.
6. **Columna de estratos y suelo** (elección del usuario, 2026-11-21; columna: elección del usuario, 2026-11-23).
   - Cada punto tiene una columna de estratos, de arriba abajo, cada uno con su sustrato, su espesor y si lleva suelo. Al empezar la partida es la que entrega generación (`mundo/generacion-del-mapa`, regla 5): una capa con suelo de `espesor_capa_m` y un fondo sin suelo, que no tiene límite hacia abajo (por ejemplo, limo sobre la grava del antiguo lecho en la llanura).
   - Excavar quita estratos desde arriba. Cada metro cúbico conserva su sustrato y su suelo, y así llega al acopio o al relleno. Al excavar más hondo que la capa, aflora el fondo.
   - Rellenar añade estratos encima, con la tierra traída: primero la que no lleva suelo y encima la que sí, y dentro de cada grupo por orden de identificador de sustrato. Nunca se cambia el sustrato de un metro cúbico.
   - El suelo solo viaja con la tierra de los estratos que lo llevan; sus propiedades son de `mundo/suelo`, que las define. Lo excavado queda con lo que hay debajo, que es más pobre.
   - Un relleno de tierra con suelo forma capa fértil solo si la tierra con suelo desde la superficie suma al menos `espesor_capa_m`. Si no llega, la tierra conserva su suelo (vuelve a contar si se completa), pero `mundo/suelo` la trata como sin capa fértil.
7. **Roca (elección del usuario, 2026-11-21).**
   - Se excava con `factor_trabajo_roca` veces más trabajo. En el MVP no exige herramienta; el requisito de herramienta de cantero entra con `produccion/herramientas` (elección del usuario, 2026-11-21).
   - Lo que sale es piedra, un recurso, y no tierra. Va al acopio (regla 5), y de ahí se sirven los muros de piedra (elección del usuario, 2026-11-23).
   - La piedra no sirve de relleno: sirve para construir, por ejemplo muros.
   - La roca no tiene fondo: se puede seguir excavando, al coste de la F3 (elección del usuario, 2026-11-23).
   - La roca se sostiene en vertical. Una pared de roca excavada es una entidad del mundo, como un muro (regla 9), con el material "roca", sin coste de material (elección del usuario, 2026-11-23).
8. **Taludes.** La tierra sin muro no puede tener más pendiente que `angulo_talud_max_grados` de su sustrato. El encargo añade solo el talud necesario en los bordes, y el plano lo muestra con su coste.
   - **Forma del talud** (revisión del 2026-11-23, primera; elección del usuario, 2026-11-23). El talud sale del borde del encargo con su ángulo hasta encontrar el terreno actual (F4).
     - En un corte, cada estrato que atraviesa lleva su propio ángulo: el perfil se quiebra en cada cambio de estrato, y en la roca es vertical.
     - En un relleno, el ángulo es el menor `angulo_talud_max_grados` de los sustratos de tierra definidos en `data/`, sea cual sea la tierra que llegue. Así la huella no cambia después de confirmar.
     - Si el talud no llega a encontrar el terreno (una ladera tan empinada como el talud o más), esa parte no es construible sin muro.
   - **Huella** (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22; precisada en su tercera revisión): hacia el terreno libre, los taludes y muros que añade un encargo quedan fuera del área dibujada. Contra un camino con "respetar caminos" (regla 11) quedan dentro del área, del lado del encargo, y se descuentan de lo que queda nivelado. La huella del encargo es el área más los taludes y muros que quedan fuera, y las restricciones de la regla 11, los acopios y el solape se comprueban con la huella. La huella de un lote de terraza es la unión de las de sus encargos (regla 10).
   - Una superficie nueva de tierra (la del interior de un plano inclinado, por ejemplo) más empinada que `angulo_talud_max_grados` de su sustrato y sin muro no es construible. Su pendiente es la mayor en cualquier dirección, no solo en los ejes de la rejilla. La ladera natural que el encargo no toca no cuenta.
   - **Cuándo se cumple.** La regla 8 se cumple al terminar el encargo. Mientras dura la obra, entre un tramo terminado y uno sin hacer puede haber un escalón vertical (elección del usuario, 2026-11-23). Al cancelar, ese escalón se cierra con un talud (regla 12).
9. **Muros de contención (elección del usuario, 2026-11-21).**
   - Permiten un desnivel vertical de hasta `altura_muro_max_m` según su material (madera o piedra).
   - Un muro es una entidad del mundo, no una altura del terreno: tiene su línea, el lado alto, la cota de su base y la de su coronación, su material y su estado. Ocupa en planta un espesor igual a `material_muro_por_m2` de su material, que forma parte de la huella.
   - Cuestan material por metro cuadrado de cara (`material_muro_por_m2`) y trabajo (`horas_muro_m2`), los dos según el material.
   - Se construyen antes que los tramos que tocan su línea (regla 3). Es una simplificación de orden: en un corte, el muro se da por hecho antes de cavar a su lado.
   - Si el desnivel de un borde supera `altura_muro_max_m` del material, el muro se hace de la altura máxima y el resto lleva talud encima, con su coste y su huella (F5).
   - En el MVP no se deterioran.
10. **Las terrazas no son una entidad (elección del usuario, 2026-11-21).** La herramienta de terrazas solo crea encargos normales de allanar, elevar y muro. Los crea como un **lote** (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22):
    - entre sus encargos no cuenta el solape;
    - cada muro va antes que el corte y el relleno de al lado (reglas 3 y 9);
    - comparten el balance de tierra (regla 4);
    - el lote ha empezado cuando ha empezado cualquiera de sus encargos, y termina cuando terminan todos;
    - se cancelan juntos (regla 12).

    Cuando terminan, el mundo no guarda que aquello fue una terraza: solo quedan alturas, estratos, suelo y muros. Que un escalón retenga agua, tenga su propia humedad o su propio microclima sale de la simulación (hidrología, suelo, clima) por su forma plana y su borde, igual que en cualquier otro sitio llano (B: water, "Terrazas", reinterpretado).
11. **Restricciones.**
    - No se terraforma bajo un edificio: si la huella toca uno, hay que demolerlo antes.
    - Sobre un camino sí se puede (elección del usuario, 2026-11-22; lo detalla `logistica/caminos`, regla 12):
      - la terraformación que encarga un camino nunca lo borra;
      - con la opción **"respetar caminos"** (que la herramienta activa siempre al abrirse: `interfaz/herramientas-de-trazado`, regla 22), el camino, también si está en obra, es un borde duro: el encargo no cambia el terreno bajo el camino, y los taludes, muros y rampas quedan del lado del encargo. Si el camino atraviesa el área, la obra se hace a los dos lados, cada uno con su talud o muro contra el camino, y solo queda excluida la franja del camino (elección del usuario, 2026-11-22);
      - sin ella, el encargo borra solo la parte del camino que pisa su huella (regla 8), al terminar el tramo que la pisa, y el camino se parte. Lo que el camino borrado tenía se pierde en el MVP (`logistica/caminos`, regla 12; elección del usuario, 2026-11-23).
    - No se toca el terreno a menos de `margen_borde_rio_m` de los puntos de entrada y salida del río, medidos en línea recta en planta, para que el agua siga entrando y saliendo del mapa. Se comprueba con la huella (regla 8): a `margen_borde_rio_m` exactos se permite.
    - No hay límite de profundidad ni de altura respecto al terreno original: solo limitan el trabajo y la tierra disponible (elección del usuario, 2026-11-21).
12. **Permanencia y cancelación.** Lo terminado no se deshace. Para volver atrás hay que hacer otro encargo, con su coste.
    - Cancelar un encargo que no ha empezado (`interfaz/herramientas-de-trazado`, regla 6) no deja nada.
    - Cancelar un encargo empezado:
      - los tramos terminados se quedan;
      - los pendientes se cancelan; el trabajo de un tramo en ejecución se pierde y su altura no cambia;
      - la tierra, la piedra y el material reservados o en camino terminan en el acopio;
      - cada borde vertical entre lo hecho y lo no hecho se cierra con un talud de cierre automático, con su trabajo (elección del usuario, 2026-11-23). El cierre siempre se hace cortando el lado alto, del lado que no tiene muro, dentro de la huella, así que nunca espera tierra. La tierra que produce va al acopio. Si el lado alto es un tramo de camino construido, el cierre nunca lo recorta: se hace rellenando el lado bajo, y espera tierra como cualquier relleno (`logistica/caminos`, regla 12; revisión de caminos, 2026-11-23).
    - Cancelar un encargo de un lote cancela el lote entero: cada encargo se cancela según lo anterior.
13. **Plantas en la huella (elección del usuario, 2026-11-21).** Las plantas de la huella se retiran antes de que cambie su tramo y dejan el producto que defina `ecologia/vegetacion`, leña o biomasa (pilar 3). Retirarlas cuesta `horas_retirar_planta` por planta (F3). El plano avisa de cuántas hay.
14. **Agua sobre un tramo** (revisión del 2026-11-23, primera; elección del usuario, 2026-11-23).
    - Un tramo está **bajo agua** cuando alguna de sus celdas tiene una lámina de al menos `profundidad_visible_min_m` + `histeresis_bajo_agua_m`, y deja de estarlo cuando todas bajan de `profundidad_visible_min_m` (`agua/hidrologia`, regla 5). La histéresis evita que el estado parpadee.
    - Bajo agua no se excava. Rellenar, elevar y levantar muros sí se puede: así se levanta un dique en una charca.
    - El cauce no es agua permanente: se puede excavar cuando se seca. Desviar el agua antes de cavar es cosa de otro encargo.
15. **Estados críticos** (principio transversal; elección del usuario, 2026-11-23). Un tramo bajo agua y un tramo esperando tierra paran la obra. Se ven en el mundo, sobre el tramo, con un icono y un patrón propio de cada estado, no solo en la ficha. Si duran más de `dias_atasco_aviso`, o si no hay tierra libre en ningún acopio ni corte pendiente que pueda llegar, se avisa a la colonia (`interfaz/avisos`).
16. **Determinismo.** Los encargos son comandos (del jugador, de un mod o del modo de validación). No hay azar. Los empates se resuelven por identificador: encargos por orden de confirmación, tramos, acopios y sustratos por el suyo. Si varios tramos terminan en el mismo paso, se aplican por orden de identificador y hidrología recibe sus cambios en ese mismo paso. Con el mismo estado y los mismos comandos, el resultado es el mismo.
17. **Fuera del MVP:** erosión por el agua (`agua/hidrologia`, regla 16), deterioro de los muros y agua que aflora al excavar por debajo del nivel del acuífero (`agua/hidrologia`, regla 8).

### Estados y transiciones

El plano sin confirmar es de la herramienta (`interfaz/herramientas-de-trazado`, estados). La simulación solo conoce encargos confirmados.

**Encargo** (y lote, que agrega los de sus encargos: regla 10)

| Estado | Pasa a | Cuándo |
|---|---|---|
| Confirmado sin empezar | Empezado | Primer efecto irreversible: una planta retirada, material gastado, tierra movida o un tramo terminado (lo decide obras; `interfaz/herramientas-de-trazado`, regla 6) |
| Confirmado sin empezar | Terminado | No cambia nada (encargo nulo, solo de un mod o del modo de validación) |
| Confirmado sin empezar | Cancelado | Se cancela: no deja nada |
| Confirmado sin empezar | Lo que decida obras | Deja de ser construible antes de empezar (un edificio nuevo en la huella, por ejemplo) |
| Empezado | Terminado | Todos sus tramos están terminados |
| Empezado | Cerrando | Se cancela: los tramos sin terminar se cancelan y se encargan los taludes de cierre (regla 12) |
| Cerrando | Cancelado | Están hechos los taludes de cierre |

**Tramo**

| Estado | Pasa a | Cuándo |
|---|---|---|
| Pendiente | Esperando tierra | Le toca rellenar y no hay tierra que reservarle |
| Esperando tierra | Pendiente | Se le reserva tierra |
| Pendiente | En ejecución | Obras le asigna colonos (si rellena, con su tierra reservada) |
| Pendiente o En ejecución | Bajo agua | Es de corte y queda bajo agua (regla 14) |
| Bajo agua | Pendiente | Deja de estar bajo agua; el trabajo hecho se conserva |
| En ejecución | Terminado | Se completa su trabajo: la altura cambia de una vez |
| Cualquiera menos Terminado | Cancelado | Se cancela su encargo: lo reservado va al acopio (regla 12) |

### Interacción con otros sistemas

| Sistema | Entra a terraformación | Sale de terraformación | Dueño |
|---|---|---|---|
| mundo/generacion-del-mapa | Altura y columna de estratos iniciales | — | Generación |
| construccion/obras | Avance de los tramos (trabajo y colonos); si un encargo ha empezado | Encargos, lotes, tramos y su orden mínimo | Terraformación: qué cambia y el orden mínimo. Obras: quién y cuándo |
| agua/hidrologia | Lámina de agua por celda (tramos bajo agua) | Cambios de altura | Terraformación: el cambio. Hidrología: la respuesta |
| mundo/suelo | Propiedades del suelo que viajan con la tierra | Estratos con suelo y su espesor | Suelo |
| produccion/recursos-y-materiales | — | Tierra y piedra producidas; tierra, madera y piedra consumidas | Recursos (definición) |
| logistica/transporte | Tierra, piedra y material entregados; coste de llevarlos | Pedidos entre tramos, acopios y muros | Transporte |
| ecologia/vegetacion | Producto de las plantas retiradas | Plantas retiradas de la huella | Vegetación |
| logistica/caminos, construccion/edificios | Dónde hay edificios y caminos | Tramos que borran caminos | Ellos |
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

El total `Σ excedente[s]` dice si sobra o falta tierra; el reparto por tipo sale de qué tierra se reserva para cada relleno (regla 4).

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

`ancho_talud = Δh / (tan(θ) − tan(θ_terreno))` si `tan(θ) > tan(θ_terreno)`; si no, el talud no aterriza.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| Δh | float | ≥ 0 | m | calculado | Desnivel en el borde del encargo |
| θ = angulo_talud_max_grados[sustrato] | float | 10–90 | ° | data/ | Pendiente máxima que aguanta el sustrato (regla 8: por estrato en el corte, la menor de todos en el relleno) |
| θ_terreno | float | −90–90 | ° | calculado | Pendiente del terreno actual hacia fuera del encargo, positiva si va en el mismo sentido que el talud (baja, en un relleno; sube, en un corte) |

Casos:
- **Roca (θ = 90°):** el ancho es 0 por definición; no se calcula con la tangente.
- **Corte que atraviesa varios estratos:** el ancho es la suma de los de cada estrato, cada uno con su espesor y su ángulo.
- **Terreno irregular:** la regla es la de la regla 8 (el talud sigue hasta encontrar el terreno); esta fórmula es su caso de ladera uniforme.

**Rango de salida:** de 0 (roca, o Δh = 0) a cualquier ancho; sin solución cuando el terreno es tan empinado como el talud o más (no construible sin muro). El mínimo de 10° en `data/` evita los anchos desmesurados en llano.
**Ejemplos:** 2 m de desnivel en limo a 25° dan 4,29 m de talud en llano; en un relleno sobre una ladera que baja a 20°, 19,5 m; sobre una que sube a 20°, 2,41 m. Sobre una ladera que baja a 30°, no aterriza.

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
| A_muro | float | ≥ 0 | m² | calculado | Longitud del muro × h_muro |

**Rango de salida:** si `Δh_borde − h_muro` > 0, ese resto lleva talud encima (F4), y el plano lo muestra como un ajuste ("ajustada" en `interfaz/herramientas-de-trazado`, regla 3).
**Ejemplo:** 30 m de muro de piedra de 1,5 m dan 45 m²; con 0,5 m³/m², son 22,5 m³ de piedra. Con 4 m de desnivel en piedra (máximo 3 m), el muro mide 3 m y encima va 1 m de talud.

## Casos límite

- **Si dos encargos se solapan** (sus huellas, regla 8): el segundo no es construible, salvo entre los encargos de un mismo lote de terraza (regla 10). Hay que cancelar el que está en curso o esperar a que termine (elección del usuario, 2026-11-21). Huellas que se tocan sin compartir ninguna celda no se solapan.
- **Si un encargo no cambia nada** (altura objetivo igual a la actual): trabajo 0, y se da por terminado al confirmarlo. La herramienta no deja confirmarlo (`interfaz/herramientas-de-trazado`, regla 5); este caso queda para encargos de un mod o del modo de validación.
- **Si un tramo de corte está en el cauce:** espera bajo agua mientras el cauce lleve agua visible, y se excava cuando se seca (regla 14). El plano avisa de los tramos que están bajo el agua.
- **Si un tramo deja una depresión sin salida:** se convierte en charca por las reglas de `agua/hidrologia`.
- **Si una excavación conecta con agua que ya existe:** el tramo que abre la conexión va el último (regla 3), y el agua entra al terminarlo, no antes.
- **Si el jugador no ha colocado ningún acopio:** se crea uno automático (regla 5).
- **Si un acopio se llena:** se crea otro al lado (regla 5).
- **Si se mezcla tierra de distintos sustratos:** cada metro cúbico conserva su sustrato y su suelo; el relleno forma un estrato por tipo, en el orden de la regla 6.
- **Si un muro tendría que ser más alto que su máximo:** el muro se hace de la altura máxima y el resto lleva talud encima, con su coste y su huella (F5).
- **Si el talud no aterriza** (ladera tan empinada como el talud o más): esa parte no es construible sin muro (regla 8).
- **Si se cancela con tierra en camino o reservada:** la tierra termina en el acopio (regla 12).
- **Si se cancela un encargo a medias:** los bordes verticales se cierran con talud, cortando el lado alto (regla 12).
- **Si el encargo toca el margen de la entrada o la salida del río:** no es construible (regla 11).
- **Si hay colonos sobre un tramo cuando cambia su altura:** se recolocan encima del terreno nuevo. Cómo, lo decide quien los mueve.
- **Si un encargo se queda sin tierra y no hay de dónde traerla:** sus tramos de relleno siguen en "esperando tierra" hasta que la haya, con su marca en el mundo y el aviso de la regla 15. Nada se rellena con tierra inventada.
- **Si el agua sube sobre un tramo de relleno:** sigue (regla 14).

## Dependencias

**Terraformación depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (borrador) | Fuerte | Altura y columna de estratos iniciales | — |
| agua/hidrologia (borrador) | Fuerte | Cambios de altura → respuesta; lámina de agua → tramos bajo agua | — |
| construccion/obras | Fuerte | Ejecuta los tramos dentro del orden mínimo | Modo de validación: aplica directamente, en el orden mínimo (ciclo 7 del mapa de sistemas) |
| produccion/recursos-y-materiales | Fuerte | Tierra, piedra y madera | Provisional: IDs `tierra`, `piedra` y `madera` en `data/` |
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
| `angulo_talud_max_grados` (grava / arena / limo / arcilla / roca) | 35 / 30 / 25 / 40 / 90 | 10–90 | Paredes de tierra irreales | Taludes enormes | F4, regla 8 |
| `altura_muro_max_m` (madera / piedra) | 1,5 / 3 | 0,5–5 | Muros irreales | Terrazas imposibles en ladera | F5 |
| `material_muro_por_m2` (madera / piedra), en m³ | 0,1 / 0,5 | 0,05–1 | Muros carísimos y gruesos | Muros casi gratis | F5, regla 9 |
| `margen_borde_rio_m` | 50 | 20–200 | Mucho terreno intocable | Se puede bloquear la entrada del río | Regla 11 |
| `capacidad_acopio_m3` | 2000 | 200–20000 | Montones enormes | Acopios por todas partes | Regla 5 |
| `histeresis_bajo_agua_m` | 0,02 | 0–0,1 | Tramos que siguen parados con poca agua | Tramos que parpadean | Regla 14 |
| `dias_atasco_aviso` | 5 | 1–30 | El jugador se entera tarde | Avisos por esperas normales | Regla 15 |

## Requisitos visuales y sonoros

- **Plano:** el terreno objetivo se ve superpuesto y translúcido sobre el actual. Corte, relleno y taludes añadidos se distinguen con rayados o flechas, no solo con color (lo detalla `interfaz/herramientas-de-trazado`).
- **Obra en curso:**
  - los tramos terminados cambian de altura de una vez en la simulación; la vista puede suavizar el cambio con una transición corta (el coste de render lo decide el spike R-06);
  - los colonos cavan;
  - los montones de acopio crecen y menguan según su volumen;
  - un tramo bajo agua y uno esperando tierra llevan en el mundo su icono y su patrón propios (regla 15).
- **Estratos a la vista:** en una zanja que pasa la capa se ve aparecer la grava del fondo, y la roca cortada se ve como roca.
- **Muros y paredes de roca:** se distinguen por material (madera, piedra, roca) con forma o textura propia, no solo con color.
- **Lo que necesita la vista:** altura y estrato superficial de cada punto; el encargo, con sus alturas objetivo, su huella y el estado de cada tramo; los acopios, con el volumen por tipo; y los muros y paredes de roca, con su línea, sus cotas y su material.
- **Sonido:** palas en tierra y picos en roca durante la obra. Lo especifica el sound-designer.

## Requisitos de interfaz

- **Herramientas:** nivelar (allanar), excavar, rellenar (elevar), muro, terrazas y plano inclinado (`interfaz/herramientas-de-trazado`, reglas 17–23). Cada una con:
  - un cuentagotas para tomar la altura objetivo (del lecho o de la superficie del agua) y un ajuste numérico (B: world-generation); la altura se lee también respecto a la superficie del agua de hoy cuando el área la toca;
  - las formas de `interfaz/herramientas-de-trazado`, regla 18;
  - la opción "respetar caminos" (regla 11), activada al abrir la herramienta.
- **Antes de confirmar:** corte, relleno y balance de tierra por sustrato (si sobra o falta), piedra producida, trabajo estimado, material de los muros, plantas que se retirarán y el acopio al que irá el excedente. Cada problema y cada aviso con la clase de la tabla de `interfaz/herramientas-de-trazado`, regla 3.
- **Durante la obra:** progreso por tramos, estados visibles en el mundo y en la ficha ("esperando tierra" y "bajo agua") y botón de cancelar. La ficha de un lote muestra el progreso de cada escalón.
- **Acopios:** se pueden colocar a mano (regla 5). Su ficha muestra el volumen por sustrato, con suelo o sin él, y la piedra, en texto.

📌 Interfaz: la herramienta de terreno está especificada en `docs/10-sistemas/interfaz/herramientas-de-trazado/`. La ficha del acopio y el aviso de obra parada son de `interfaz/avisos` y de las fichas, que aún no tienen especificación.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| mundo/generacion-del-mapa | Capa y fondo de cada punto (regla 5); altura inicial | Reglas 6 y 7 |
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
- **Representación de muros y paredes de roca:** entidades sobre la rejilla del terreno y su costura con él.
- **Representación de la columna de estratos** de cada punto.
- **Unidades de volumen** que hagan exacto el balance de tierra.
- **Frontera con `agua/obras-hidraulicas`:** canales más finos que la celda como objetos sobre el terreno (R-04, R-06).
- **Guardado del terreno editado:** semilla más ediciones, o cambios por zona. Lo comparte con `mundo/generacion-del-mapa`.
- **Invalidación** de lo que depende del terreno al cambiar un tramo: plantas, colisión y rutas.

## Preguntas abiertas

Ninguna. Las decisiones de la primera revisión de diseño (2026-11-23) están en las reglas y en `revisiones.md`.
