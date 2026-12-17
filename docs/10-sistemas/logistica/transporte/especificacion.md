---
titulo: Transporte
sistema: logistica/transporte
estado: aprobado
fecha: 2026-11-29
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/colonos/transporte/especificacion.md
  - docs/10-sistemas/logistica/almacenamiento/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/construccion/obras/especificacion.md
  - docs/10-sistemas/produccion/zonas/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/colonos/trabajo/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
---

# Transporte

> **Cambio admin 2026-12-17** (aprobado por el usuario). Los porteadores **no existen desde el principio**: llegan con los organizadores (regla 2b). La capacidad de carga sale del atributo **Cuerpo** (donde este documento dice Fuerza) y la categoría Logística tiene Cuerpo de atributo de referencia (donde dice Resistencia).

## Resumen

Lo que mueve la mercancía de un sitio a otro. Mira lo que hay que mover (montones sin recoger, almacenamientos con exceso o con un destino de más prioridad con hueco, material que pide una obra, traslados y vaciados) y lo reparte entre los **porteadores**, colonos que llevan una carga limitada por su Fuerza: van al origen, cargan, caminan hasta el destino y descargan. En el MVP todo es **a pie**. Animales, carros, caravanas y ferrocarril son fases posteriores y aquí solo se esbozan. El jugador no mueve nada ni ordena a nadie: crea las condiciones (almacenes, prioridades, límites, caminos, una zona de logística) y los porteadores hacen el resto.

> **Referencia rápida** — Capa: `Funcionalidad` · Prioridad: `MVP (a pie)` · Depende de: `colonos/transporte, logistica/almacenamiento, produccion/recursos-y-materiales, produccion/zonas, colonos/trabajo, construccion/obras, colonos/atributos-y-habilidades` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §3 Día a día: «los transportistas unen los almacenes» (en este documento, **porteadores**). El jugador no mueve recursos a mano».
- §4 Logística: transportistas, animales de carga, carros y caminos, con el ferrocarril de vapor como tecnología avanzada. Las caravanas y los viajes por el mapa global son fase posterior (§5).
- §3, límites de stock y prioridades (cumplido por `logistica/almacenamiento`; este subsistema lo ejecuta).
- Borrador: `B: logistics`, `zone-system.md` (§Flujo típico).

## Visión general

**Frontera con `colonos/transporte`** (fijada el 2026-11-29; es la misma tabla que allí): `colonos/transporte` mueve el cuerpo de cualquier colono (intenciones de ir, velocidad, rutas, llegada). Este subsistema decide qué mercancía se mueve, quién la lleva y cuánto, y le pide a ese subsistema solo «ve a tal sitio» con el motivo `acarreo`, diciéndole qué fracción de su capacidad lleva el porteador.

**Frontera con `logistica/almacenamiento`** (propuesta del 2026-11-27, confirmada con ajustes en la regla 1): almacenamiento dice qué quiere y qué sobra (hueco, exceso, prioridad, regla de flujo); transporte dice quién, cuándo, cuánto y por dónde.

**El ciclo de un viaje.** Una **demanda** (una cantidad de un recurso que debe ir de un origen a un destino) se trocea en **viajes**. Un viaje lo hace un porteador libre: va al origen sin carga, carga lo que le cabe (limitado por la masa que aguanta su Fuerza y por el volumen que puede abarcar), va al destino cargado, más despacio, y descarga. Luego toma el siguiente viaje. La capacidad de una colonia para mover cosas sale de cuántos porteadores tiene, de lo que cada uno carga, de lo lejos que está todo y del suelo por el que se camina: es física, y la palanca del jugador es acercar, allanar y trazar caminos.

**Quién acarrea qué en el MVP** (acarreo mixto, decisión del usuario, 2026-11-27, ya aprobada en `colonos/trabajo`, regla 29):
- Los **genéricos de cada dominio** llevan lo suyo desde su zona de explotación a la pila local de su zona urbana: no solo la salida `carga` (los frutos), también **sus propios montones** (lo talado, lo extraído). Es parte de su proceso (recolección, minería) y este subsistema no lo reparte ni lo trata como demanda (C-B1, decisión del usuario, 2026-11-30, opción b). Recolección y minería toman la carga de un viaje de F1 y F2 de este subsistema, como referencia común.
- Los **porteadores**, donde los haya (regla 2b; el campamento no los da, cambio admin 2026-12-17 que manda sobre toda mención posterior al campamento como porteador), llevan todo lo demás: entre almacenamientos, de montones a almacenamientos, material a las obras, traslados y vaciados.

## Fantasía del jugador

Sin ordenar nada, el jugador ve cómo la leña de la pila del bosque baja, a cuestas de unos cuantos colonos, al almacén junto a las casas, cómo un hombre sube con piedra al muro que se levanta y cómo un montón de tierra que quedó suelto desaparece en la pila de material. Si la pila alta está vacía y la baja llena, lo ve en el camino lleno de gente cargada. Si algo no llega, es que hay pocos porteadores, que el camino es malo o que el destino está anegado, y el mundo lo muestra (porteadores cargados detenidos, montones que no se van).

Momento de referencia: el jugador sube la prioridad de la pila junto a las casas; en un día, una fila de colonos con haces de leña empieza a recorrer el sendero, y el sendero se convierte en camino.

## Diseño detallado

### Reglas

1. **Dueño y frontera.** Este subsistema es dueño de: las demandas de transporte, los viajes y su ciclo, la capacidad de carga, los puestos de acarreo, la elección de porteador y de destino entre iguales, y los modos de transporte. **No** es dueño de: qué es un almacenamiento, su hueco, exceso, prioridad y regla de flujo (`logistica/almacenamiento`); las cantidades y reservas (`produccion/recursos-y-materiales`); el movimiento del colono (`colonos/transporte`); el suelo (`logistica/caminos`); el puesto y las horas (`colonos/trabajo`); ni cuándo y qué pide una obra (`construccion/obras`).
   - **Confirmación de la frontera propuesta por almacenamiento** (2026-11-27): se confirma la tabla entera, con estos ajustes:
     1. *Umbrales mínimos de activación* (`logistics.md`): no hay umbral que deje algo sin mover; solo una espera de carga parcial en el flujo (regla 7). Un montón, por pequeño que sea, acaba recogido.
     2. *Alcanzable* (`produccion/recursos-y-materiales`, regla 7): un almacenamiento es alcanzable desde un sitio si `colonos/transporte` da un coste de camino finito (su F4) y no está con agua.
     3. *Entre destinos de la misma prioridad* (regla 6 de almacenamiento): el de menor coste de camino desde el origen (F4 de `colonos/transporte`); si empatan, el de menor identificador.
     4. *Qué sale primero de un exceso de capacidad* (regla 9 de almacenamiento): orden determinista por identificador de recurso y, dentro de cada recurso, de lote.
     5. *Sitio apartado*: este subsistema emite los comandos de apartar sitio (al asignar un viaje, por la cantidad del viaje) y de cancelarlo (si el viaje se cancela o cambia de destino). La llegada lo consume.
     6. *Destino de los traslados y vaciados de obras* (almacenamiento, reglas 13 y 14; terraformación, regla 5): lo fija su dueño; este subsistema solo los ejecuta. Si el destino fijado no es utilizable, se lo devuelve (regla 9).
     7. *Carga que no se puede dejar en ningún sitio*: queda como montón suelto (regla 9), lo que confirma el estado provisional «En tránsito → Suelta» de recursos.
     8. *Tierra y piedra sueltas*: el destino lo decide este subsistema (regla 5, demanda de montón), como acordaron almacenamiento y terraformación.
   - Entregas a consumidores: **no hay entrega a domicilio** en el MVP. La leña y la comida las va a buscar el propio colono a la fuente (`colonos/necesidades`, regla 12); no son demandas de transporte. El **acarreo de agua** para riego es de `agua/riego` (el cántaro; usa `colonos/transporte` con su propio freno como `f_intencion`).
2. **Porteadores y puestos.** Un **porteador** es un colono que ocupa un **puesto de acarreo**.
   - Los puestos de acarreo los publica este subsistema (F4) y los cubre `colonos/trabajo` (`pedido_gen`, T23): los genéricos de las zonas urbanas de dominio logística y los del campamento (regla 29 de trabajo). El puesto tiene la categoría de habilidad **Logística** (atributo de referencia Resistencia: `colonos/atributos-y-habilidades`, datos de `categorias_habilidad`) y un **nivel de prioridad** (regla 5).
   - Un porteador sin viaje que hacer espera en su sitio (la zona de logística o el campamento) y, si no hay demanda, está en ocio como cualquier genérico sin tarea (`colonos/trabajo`, caso 40; `colonos/ocio`).
   - **Jornada del puesto.** Hereda la jornada por defecto de la colonia, como el resto de puestos sin edificio (`colonos/trabajo`, regla 35). Este subsistema no declara jornada propia. (Decisión del usuario, 2026-11-30: pregunta 6.)
   - **Horas de trabajo.** Un porteador trabaja mientras ejecuta su viaje, incluida la ida al origen y la vuelta sin carga: «estar en el sitio» de un puesto de acarreo es «tener un viaje en curso» (este subsistema lo publica a trabajo). Es lo que hace crecer su habilidad de Logística. Un puesto de acarreo **no tiene sitio al que ir** para `colonos/trabajo`: trabajo no emite «ir al puesto» a estos puestos y solo este subsistema manda al porteador (intención `acarreo` al origen o al destino del viaje), sin que dos motivos compitan por él (C-B4, decisión del usuario, 2026-11-30). (Decisión del usuario, 2026-11-30: pregunta 8.)
2b. **Cuándo hay porteadores** (Cambio admin 2026-12-17, decisión del usuario; manda sobre la regla 2, la regla 5 y la Visión general donde supongan porteadores desde el principio).
   - **Sin organizador no hay porteadores.** Cada trabajador lleva lo que produce y va a por lo que necesita: dentro de su zona, entre zonas y hacia las obras (el constructor va a por su piedra). Es parte de su propio trabajo, con la capacidad de carga de F1 y el movimiento de `colonos/transporte`, y le quita tiempo de producir (`colonos/trabajo`, regla 41). El campamento no publica puestos de acarreo.
   - **Una zona con organizador en activo** (`produccion/zonas`, regla 18) publica puestos de acarreo para las demandas **con origen y destino dentro de su alcance**, y los cubre con su propio aforo. Sus productores dejan de acarrear.
   - **Las demandas entre zonas y hacia las obras** pasan a porteadores cuando existe una **zona urbana de dominio logística con organizador en activo**. Hasta entonces las hace el propio trabajador.
   - **Si el organizador deja de estar en activo**, sus puestos de acarreo se retiran: los viajes sin cargar se cancelan, una carga en la mano se termina de llevar, y se vuelve al acarreo propio.
   - El **almacén central** está previsto para más adelante y no está diseñado.
3. **Modos de transporte** (esquema de `data/`, abierto a mods). Un **modo** declara: la carga máxima en masa y en volumen aparente, el factor de velocidad, qué colono o animal lo mueve, qué tipos de camino y de pendiente admite y qué consume. En el MVP existe un solo modo: **`a_pie`**, con un colono que carga a cuestas (F1). Los demás modos son fase posterior (regla 15). Un modo nuevo no cambia las reglas de demandas, viajes y destinos: solo cambian la capacidad y el movimiento.
4. **Capacidad de carga** (F1, F2). Un porteador a pie carga como mucho una masa que depende de su Fuerza efectiva (`carga_ref_kg` con Fuerza 50) y un volumen aparente (el factor de apilado de `logistica/almacenamiento`, regla 7, aplicado a lo que lleva a cuestas).
   - **Un solo lote por viaje:** un recurso, una variante, un origen. No se mezclan recursos en un viaje (MVP).
   - **Fardo × k** (tiempo observable, opción C, decisión del usuario, 2026-11-30): lo que aguanta un porteador (masa y volumen) es el de una carga; el viaje lleva k = `factor_calendario` cargas (un fardo vale k cargas). Lo que el colono lleva a cuestas se ve como una sola carga, con el tamaño según ρ; lo que se entrega vale k. (decisión del usuario, 2026-11-30: el bulto visible no crece k veces; solo cambia lo que vale al descargar). ρ (el freno de la carga) se calcula sobre una carga (el fardo dividido entre k), así que k no frena más al colono.
   - La cantidad de un viaje es lo menor de lo que aguanta (masa y volumen, × k), lo que queda por mover en la demanda, lo que hay en el origen y lo que cabe en el destino (hueco y sitio apartado).
   - Las masas por unidad son las de `produccion/recursos-y-materiales` (físicas, 1600 kg/m³ la tierra, 2600 la piedra, 600 la madera y la leña); la palanca de balance del acarreo es la capacidad de carga, no la masa (decisión de recursos, 2026-11-26).
5. **Demandas de transporte.** Este subsistema recoge, del estado de los demás, estas demandas, con su origen, su destino (o la regla que lo elige), su cantidad y su **nivel** (baja, normal o alta, el de la lista cerrada de trabajo):
   1. **Recogida de montón.** Origen: un montón suelto **que no esté a cargo del acarreo propio de un proceso**: los montones de tala o de extracción los llevan los genéricos de recolección y minería (Visión general; C-B1) y no son demanda mientras la zona de explotación tenga genéricos con puesto cubierto; si no queda ninguno (zona agotada, sin gente), el montón pasa a ser un montón suelto como cualquier otro y esta demanda lo recoge. `[PREGUNTA: aplicada la recomendada]` (ver «Preguntas abiertas», 14). Destino: un almacenamiento con hueco para el recurso (hueco F3 de almacenamiento), de prioridad estrictamente mayor que un montón (los montones cuentan como un nivel por debajo de baja: regla 6 de almacenamiento), el de mayor prioridad y, entre iguales, el de menor coste (regla 1, ajuste 3). Nivel: baja.
   2. **Tierra y piedra sueltas sin almacenamiento que las admita.** Como la recogida, pero si ningún almacenamiento tiene hueco (la `pila_exterior` no las admite: almacenamiento, regla 3), el destino es el acopio con sitio más cercano por coste de camino. Es la regla que almacenamiento y terraformación dejaban a transporte. Nivel: baja.
   3. **Flujo entre almacenamientos.** Origen: lo libre de un almacenamiento. Destino: otro almacenamiento con hueco y prioridad estrictamente mayor (regla de flujo; entre iguales nunca se mueve nada). Nivel: normal, o alto si el destino tiene prioridad alta.
   4. **Exceso.** Origen: el exceso libre de un almacenamiento (por límite o por capacidad: almacenamiento, regla 9). Destino: cualquier otro almacenamiento con hueco, de cualquier prioridad, por menor coste. Si no hay destino, no hay demanda y el exceso se queda (almacenamiento, regla 9). Nivel: normal.
   5. **Entrega a una obra.** Origen: el almacenamiento donde está la reserva que hizo el dueño de la obra (terraformación, caminos, edificios). Destino: el sitio de la obra que declara obras. El material reservado sale en tránsito hacia su consumidor al cargarse y queda **en la obra** al llegar (`construccion/obras`, regla 5). Nivel: el de la obra (su prioridad).
   6. **Traslado o vaciado de obras** (terraformación, reglas 5 y 13; almacenamiento, reglas 8, 13 y 14). Obras lo pide con origen, destino fijado por su dueño y la reserva; se ejecuta como cualquier otra demanda, también con lo reservado y lo comprometido, que viaja con su reserva (recursos, regla 8). El tramo de obras termina cuando este subsistema dice que todo llegó. Nivel: el de la obra.
   - **No se mueve** lo reservado o comprometido salvo en las demandas 5 y 6 (almacenamiento, regla 9), ni nada hacia un almacenamiento con hueco 0 (por ejemplo, uno En retirada), ni nada **fuera** de uno con agua o En preparación. Lo que hay en un almacenamiento En retirada es exceso y **sí sale** (C-B5, decisión del usuario, 2026-11-30; almacenamiento, regla 12).
   - Una demanda existe mientras su condición se cumpla; si desaparece (se baja el límite, el hueco se ocupa, la obra se cancela), los viajes aún sin cargar se cancelan y los ya cargados siguen (regla 9).
   - Quién genera la demanda y cuándo se evalúa es de arquitectura (índice de huecos por recurso y prioridad, recalculado por evento: pendiente de almacenamiento).
6. **Viajes y su ciclo.** Un viaje tiene origen, destino, recurso, cantidad, porteador y estado (Estados). Pasos:
   1. **Asignación.** Se emite el comando de apartar sitio en el destino por la cantidad del viaje (almacenamiento, regla 10) y el porteador recibe la intención `acarreo` hacia el origen.
   2. **Carga.** El porteador llega al origen y carga a la `tasa_carga_kg_s` (F3). Al terminar, la cantidad pasa a **en tránsito** en su mano, mediante la operación de recursos (regla 14 de recursos), que es un comando de la fase 1 (C2, admin 2026-11-30). Si lo libre del origen ya no basta (otro viaje o un consumidor lo tomó), carga lo que hay; si no hay nada, el viaje se cancela y su sitio apartado vuelve.
   3. **Camino.** Va al destino con carga: `colonos/transporte` le aplica el freno de la carga con ρ (F1 de esa especificación).
   4. **Descarga.** Descarga a la misma tasa. La llegada a un almacenamiento consume el sitio apartado; a una obra, queda en la obra. Una llegada rechazada (sin sitio apartado o con menos del que trae: almacenamiento, regla 10) la resuelve la regla 9.
   5. El porteador queda libre y toma el siguiente viaje (regla 7).
   - Un viaje no se parte entre porteadores ni se traspasa en el camino.
7. **Elección de porteador y orden.** Cada paso este subsistema **publica sus puestos de acarreo (F4) al principio de la fase 2, antes de que `colonos/trabajo` asigne**, y **asigna los viajes después de trabajo**, así los puestos no llegan un paso tarde (C-A8, recomendada). Para asignar recorre las demandas **ejecutables** (origen disponible, destino con hueco y alcanzable) por nivel (alta, normal, baja), después por antigüedad (el paso en que nació la demanda) y por identificador. Para cada viaje aún sin porteador asigna el **porteador libre** de menor coste de camino a su origen (F4 de `colonos/transporte`) y, si empatan, el de menor identificador; es una asignación determinista, sin optimización global.
   - **Coste de camino** (nota; R2, 2026-12-07; ADR-0014 D6): es el que publica `colonos/transporte` (su F4), que puede ser el de una ruta casi óptima (hasta un 25 % por encima del mínimo). «Menor coste» compara esos valores publicados; vale igual para el destino entre iguales (regla 1).
   - **Porteador libre:** con puesto cubierto, dentro de su jornada, disponible (necesidades) y sin viaje.
   - **Carga parcial** (F5). En el flujo y el exceso (demandas 3 y 4), un viaje no sale con menos de `fraccion_carga_min_viaje` de la carga que cabría, salvo que la demanda lleve esperando `horas_espera_carga_parcial` (F5). La carga que cabría (`q_cap`) es la de un porteador de referencia (Fuerza 50, `q_ref_d`), porque la espera es anterior a la asignación de porteador. Ni en montones ni en lo de obras hay espera: salen con lo que haya. (Decisión del usuario, 2026-11-30: pregunta 2. Ajuste de la revisión, recomendada aplicada: quitada la condición «ya no vaya a crecer», no comprobable, y fijado `q_cap` con `q_ref_d`.)
   - **Varios porteadores en una demanda.** Hasta `max_porteadores_por_demanda` porteadores a la vez; con más, esperan a que se libere un viaje. (Decisión del usuario, 2026-11-30: pregunta 4.)
8. **Obras** (confirma el contrato provisional de `construccion/obras`, regla 5, y de terraformación). Obras decide cuándo pedir; este subsistema ejecuta y avisa:
   - Un **pedido de entrega** lleva: obra y tramo, recurso, cantidad, la reserva (de dónde sale) y el punto de entrega. Publica a obras la **llegada** (cantidad entregada por pedido) y el fin del pedido.
   - Un **pedido de traslado o vaciado** lleva: origen, destino, lo que se mueve, con su reserva o compromiso. Publica el **fin del traslado** cuando toda la cantidad llegó. El tramo de traslado no lleva horas de obras ni plazas (obras, regla 5).
   - **Sin transporte, el tramo queda Pendiente** (obras, caso 11): si no hay ningún puesto de acarreo cubierto, ni campamento con aforo, los pedidos esperan.
   - Si la obra se cancela, sus viajes sin cargar se cancelan; los ya cargados terminan en el destino que declare el dueño de la obra (terraformación, regla 12: el acopio más cercano).
9. **Cuando algo falla.**
   - **Destino que deja de ser utilizable** (con agua, en retirada, sin hueco por otra carga, en la huella de una obra): el porteador, con la carga en la mano, espera hasta `horas_espera_destino`; pasado ese tiempo, el viaje elige otro destino por la demanda de origen (flujo o exceso: el mejor destino disponible; obras y traslados: pide uno nuevo a su dueño). Su sitio apartado se cancela y se aparta en el nuevo.
   - **Sin ningún destino:** el porteador espera otras `horas_espera_sin_destino`; si sigue sin haber, la deja como **montón suelto** en la celda libre más cercana a su posición (`produccion/recursos-y-materiales`, regla 9; estado «Suelta»). Nada desaparece (pilar 3). Después otro viaje de recogida (demanda 1) la lleva a donde haya sitio. (Decisión del usuario, 2026-11-30: pregunta 7.)
   - **Origen que desaparece o se queda vacío:** se acorta o se cancela el viaje (regla 6, paso 2).
   - **Reserva cancelada durante el viaje** (`produccion/recursos-y-materiales`, regla 8): la cantidad deja de ir a su consumidor y vuelve a lo que era (libre); el viaje continúa hacia el destino que fije el dueño o, en su defecto, hacia el almacenamiento más cercano con hueco.
   - **Destino inalcanzable** (`colonos/transporte`, regla 7): se trata como destino no utilizable.
   - **El porteador muere o pasa a otro puesto con carga:** la carga queda como montón suelto en su celda (pilar 3); su sitio apartado se cancela.
10. **Jornada, necesidades y fin de jornada.**
    - Las necesidades interrumpen al porteador (comer, dormir): la intención de necesidad gana a la de acarreo (`colonos/transporte`, regla 2). **Conserva la carga a cuestas** y retoma su viaje al terminar el servicio: como `colonos/transporte` no recuerda la intención sustituida (su regla 2), este subsistema vuelve a emitir la intención `acarreo` en cuanto el porteador queda libre de la necesidad.
    - **Fin de la jornada** con un viaje en curso: si el destino está a `minutos_acabar_viaje` o menos de camino **con la carga** (`T = C / (f_vel × f_carga)`, con `C` el F4 de `colonos/transporte` y `f_vel` y `f_carga` del propio porteador y su ρ; C-A9, recomendada), lo termina y descarga (esos minutos no suman horas de trabajo: trabajo, regla 15); si no, deja la carga como montón suelto donde está (regla 9) y se va. (Decisión del usuario, 2026-11-30: pregunta 5.)
11. **Lo que se ve en el mundo.** El porteador lleva su carga a cuestas, reconocible por recurso (leña, piedra, tierra) y con tamaño según ρ; el montón sigue siendo del recurso. No hay flechas de flujo ni líneas de ruta ni marcas de «va a llevar»: solo el estado (principio transversal).
12. **Lo que el jugador no puede hacer:** mover recursos, ordenar a un porteador qué llevar o a dónde, ni fijar viajes (almacenamiento, regla 15; Desc §3). Sí puede, como con cualquier puesto, crear una zona de logística y fijar colonos a ella (asignación manual de `colonos/trabajo`, sin ser obligatorio), subir o bajar la prioridad de los almacenamientos y los límites, y trazar caminos.
13. **Ritmo y determinismo.**
    - Corre en la **fase 2, cada paso**, en dos tiempos (regla 7): publica puestos antes de `colonos/trabajo` y asigna viajes después. Sus órdenes (apartar sitio, cargar, descargar, intenciones de ir) son comandos aplicados en la fase 1 del paso siguiente (`partida/tiempo`, regla 12), como en el resto de la simulación. Los traspasos de carga y descarga siguen siendo comandos de la fase 1, como en `partida/tiempo` y recursos (C2, admin 2026-11-30); cada comando de traspaso lleva el **instante** dentro del paso en que se aplica (ADR-0003 D4), y la granularidad frente a viajes más cortos que un paso la resuelven el crédito de tiempo y el viaje encadenado (ADR-0002 D10; ver Pendiente).
    - El tiempo de carga y descarga es del reloj del día (tiempo de mundo, sin escalar con el calendario).
    - Sin azar; los empates, por identificador (porteador, demanda, almacenamiento, celda, recurso). Con el mismo estado y los mismos comandos, los viajes son los mismos.
14. **Guardado.** Una carga en la mano de un porteador y sus viajes en curso (origen, destino, cantidad, sitio apartado, estado) se guardan y se restauran.
15. **Fases posteriores (esbozo, fuera del MVP; sin reglas todavía).** Se listan para que el esquema de modos (regla 3) las admita; cada una exigirá su propia especificación y sus decisiones del usuario:

    | Modo | Qué cambia respecto a pie | Qué exige | Ya fijado en otro sitio |
    |---|---|---|---|
    | Animal de carga | Más carga (del orden de 80–120 kg una mula), algo menos de velocidad, no carga el colono: lo guía; consume pienso y pasto | Animales y su cría (sin especificar); cuidador; admite sendero y camino, no cualquier pendiente | Descripción §4 |
    | Carro | Cientos de kg por viaje, velocidad ligada al camino, límite de pendiente más bajo y ancho mínimo; no va campo a través; pasarelas con carga máxima | Camino compactado o pavimentado («llegan con los carros», `logistica/caminos`); animal de tiro; tipos de camino nuevos | `logistica/caminos` (visión general) |
    | Caravana local | Varios animales o carros con un jefe entre dos puntos del mapa local; viaje largo con descanso | Decisión del usuario: la descripción deja las caravanas inter-regionales fuera (§5); ¿hay caravanas locales? | Descripción §5 |
    | Ferrocarril de vapor | Muy alta capacidad entre estaciones; la última milla, a pie | Carriles (infraestructura como los caminos), locomotora, carbón y agua, estaciones como almacenamientos con muelle; especificación de energía (D7) | Descripción §4 |

### Estados y transiciones

Estados de un **viaje**:

| Estado | Pasa a | Cuando |
|---|---|---|
| Pendiente (demanda ejecutable, sin porteador) | Asignado | Hay porteador libre (regla 7); se aparta sitio en el destino |
| | Esperando | Origen o destino no utilizable, sin ruta o por carga parcial (regla 7) |
| | Cancelado | La demanda desaparece |
| Asignado (el porteador va al origen) | Cargando | Llega al origen |
| | Pendiente | El porteador deja de estar libre (necesidad que dura, fin de jornada, muerte) antes de cargar: el sitio apartado se mantiene o se cancela según el destino siga siendo útil |
| | Cancelado | Nada que cargar, o la demanda desaparece: se cancela el sitio apartado |
| Cargando | En camino | Carga terminada: la cantidad pasa a en tránsito |
| En camino (con carga) | Descargando | Llega al destino |
| | Esperando destino | El destino deja de ser utilizable (regla 9) |
| | Suelto | Sin destino tras la espera, o fin de jornada lejos, o muerte del porteador (regla 9, 10) |
| Esperando destino | En camino | Destino otra vez utilizable, o uno nuevo |
| | Suelto | Pasa `horas_espera_sin_destino` (regla 9) |
| Descargando | Completado | Descarga terminada: sitio apartado consumido o entrega a la obra |
| Completado, Cancelado, Suelto | — | Final |

Estados de un **porteador**: sin puesto, en el puesto sin viaje (en ocio si no hay demanda), con viaje (Asignado, Cargando, En camino o Descargando), interrumpido por una necesidad (conserva la carga) y fuera de jornada.

### Interacción con otros sistemas

| Sistema | Transporte recibe | Transporte da | Dueño de la interfaz |
|---|---|---|---|
| logistica/almacenamiento (aprobada) | Hueco por recurso, exceso, prioridad, regla de flujo, disponibilidad, destino de lo que dejan las plantas y las obras | Comandos de apartar y cancelar sitio, cargas y llegadas | Almacenamiento: qué quiere y qué sobra. Transporte: quién, cuándo, cuánto y por dónde |
| produccion/recursos-y-materiales (aprobada) | Montones sueltos, reservas, masas por unidad, factor de apilado | Operaciones indivisibles de salida, en tránsito, llegada y montón suelto | Recursos: cantidades. Transporte: el movimiento |
| construccion/obras (aprobada) | Pedidos de entrega, traslados y vaciados con su reserva | Llegada y fin de traslado | Obras: cuándo y qué. Transporte: el acarreo |
| mundo/terraformacion (aprobada) | A través de obras: vaciados, traslados de lo que guarda un acopio, plantas retiradas | El movimiento | Terraformación: el destino. Transporte: el viaje |
| produccion/zonas (aprobada) | Zonas urbanas de dominio logística; su aforo y genéricos | Puestos de acarreo por nivel | Zonas: aforo. Transporte: el puesto |
| colonos/trabajo (aprobada) | Porteadores cubiertos, su disponibilidad y su jornada | Puestos de acarreo, «en viaje» como estar en el sitio, categoría Logística | Trabajo: quién ocupa el puesto. Transporte: qué hace |
| colonos/transporte (aprobada) | Posición, llegada, coste de camino, destino inalcanzable | Intención de ir con motivo `acarreo`; fracción de carga ρ | Frontera de la Visión general |
| colonos/atributos-y-habilidades (aprobada) | Fuerza efectiva; categoría Logística | Horas de acarreo, a través de trabajo | Atributos |
| colonos/necesidades (aprobada) | Interrupciones por necesidad | Nada (no hay entrega a domicilio) | Necesidades |
| logistica/caminos (aprobada) | A través de colonos/transporte: el coste del suelo | Nada directo | Caminos |
| produccion/recoleccion, produccion/mineria (aprobadas) | Nada: su acarreo propio (frutos y sus montones) a la pila local es de su proceso | Capacidad de carga (F1, F2) como referencia común de lo que lleva un viaje | Ellos: su proceso. Transporte: la física de la carga |
| partida/tiempo (aprobada) | Fases, comandos, reloj del día | — | Tiempo |

## Fórmulas

### F1. Capacidad de carga de un porteador a pie

La fórmula se define como:

`carga_max_kg = carga_ref_kg × clamp(1 + k_fuerza_carga × (Fuerza − 50), f_carga_min, f_carga_max)`

`ρ = (kg_que_lleva / k) / carga_max_kg` (ρ se calcula sobre **una carga**: el fardo dividido entre k; C-A1, recomendada)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| carga_ref_kg | float | 10–60 | kg | data/ | Carga de un colono con Fuerza 50 (propuesta: 25) |
| Fuerza | float | 1–100 | puntos | calculado | Valor efectivo del atributo Fuerza (atributos, F1; ya con el declive por edad) |
| k_fuerza_carga | float | 0–0,02 | 1/punto | data/ | Pendiente (propuesta: 0,01: de 1 a 100 puntos, de 0,51 a 1,50) |
| f_carga_min, f_carga_max | float | 0,2–1 y 1–2 | — | data/ | Cotas (propuestas: 0,4 y 1,6) |
| kg_que_lleva | float | 0–k × `carga_max_kg` | kg | calculado | Masa del fardo de su viaje actual (F2: k cargas) |
| k | float | > 0 | — | `partida/tiempo` (`factor_calendario`) | Cargas por fardo (F2) |

**Rango de salida:** `carga_max_kg` entre 0,4 × `carga_ref_kg` y 1,6 × `carga_ref_kg`; con los valores propuestos, de 12,75 kg (Fuerza 1) a 37,5 kg (Fuerza 100) y 25 kg con Fuerza 50. ρ entre 0 y 1 (sin dividir entre k, un fardo de 152 kg daría ρ ≈ 6 y `f_carga` negativo).
**Ejemplo:** un colono con Fuerza 80 carga 25 × 1,3 = 32,5 kg; uno de 60 años con Fuerza efectiva 54,6 (el ejemplo de atributos), 25 × 1,046 = 26,2 kg.

### F2. Cantidad de un viaje

La fórmula se define como:

`q = min( k × min(carga_max_kg / masa_por_unidad_kg(r), volumen_max_aparente_m3 / volumen_apilado_m3_por_unidad(r)), q_pendiente, q_origen, q_destino)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| k | float | > 0 (6,0875 con 15 días por estación) | — | `partida/tiempo` (F2, `factor_calendario`) | Cargas por fardo. Sin parámetro nuevo |
| masa_por_unidad_kg(r) | float | > 0 | kg por unidad | data/ de recursos | Masa de una unidad del recurso r |
| volumen_max_aparente_m3 | float | 0,02–0,3 | m³ | data/ | Volumen aparente que abarca un porteador a cuestas (propuesta: 0,08) |
| volumen_apilado_m3_por_unidad(r) | float | ≥ 1 en recursos en m³ | m³ por unidad | data/ de recursos (almacenamiento, regla 7) | Factor de apilado |
| q_pendiente | float | ≥ 0 | unidad de r | calculado | Lo que queda por mover en la demanda |
| q_origen | float | ≥ 0 | unidad de r | calculado | Lo libre (o lo reservado de la entrega) en el origen |
| q_destino | float | ≥ 0 | unidad de r | calculado | El hueco del destino (F3 de almacenamiento), incluido el sitio ya apartado |

**Rango de salida:** de 0 a la capacidad; si es 0 el viaje no existe. Es una cantidad continua en la unidad del recurso.
**Ejemplo (k = 6,0875):** tierra (1600 kg/m³) con `carga_max_kg` = 25: una carga son 25 / 1600 = 0,0156 m³ (15,6 l) y el fardo, 0,0951 m³ (95 l; 152 kg). Madera (600 kg/m³): una carga 25 / 600 = 0,0417 m³; con un factor de apilado de 1,6, el volumen lo limita a 0,08 / 1,6 = 0,05 m³, así que manda la masa; el fardo, 0,254 m³.

### F3. Tiempo de un ciclo y rendimiento

La fórmula se define como:

`T_ciclo = C_vacío + kg / tasa_carga_kg_s + C_cargado + kg / tasa_carga_kg_s`, con `kg` la masa de **una carga** (el fardo de k cargas se carga y descarga a ritmo k, como el trabajo en la opción C: el tiempo de carga no crece)

`rendimiento = q / T_ciclo`, con `q` el fardo de F2 (k veces una carga)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| C_vacío | float | ≥ 0 | s | calculado | Tiempo de viaje del porteador al origen sin carga (F2 de `colonos/transporte` con ρ = 0) |
| C_cargado | float | ≥ 0 | s | calculado | Tiempo de viaje con carga del origen al destino (F2 de `colonos/transporte`, con ρ) |
| tasa_carga_kg_s | float | 0,2–5 | kg/s | data/ | Cuánta masa se carga o descarga por segundo (propuesta: 1) |

**Rango de salida:** `T_ciclo` en s de mundo; el rendimiento, en unidades del recurso por segundo.
**Ejemplo:** tierra, 30 m por camino de tierra (1,5 m/s sin carga; 1,05 m/s con ρ = 1), 25 kg: 20 + 25 + 28,6 + 25 = 98,6 s (el ciclo no cambia) por un fardo de 0,0951 m³ (antes 0,0156): 3,47 m³ por hora y 27,8 m³ por jornada de 8 h (antes 0,57 y 4,5; el fardo y el rendimiento valen ×6,0875). Mover 10 m³ de tierra a 30 m con un porteador cuesta unas 2,9 h (antes 17 h; 105 ciclos); con la tierra a 300 m (ciclo de 536 s), unas 15,6 h (5,4 veces más). Un ciclo de 98,6 s son ~1,6 pasos de 60 s, y a 1,5 m/s un paso son 90 m: la granularidad de arquitectura no cambia con k. Es lo que hace «lenta y costosa» la terraformación (recursos, parámetros); la calibración es del soak.

### F4. Puestos de acarreo que se publican

La fórmula se define como:

`puestos(nivel) = Σ_d min(max_porteadores_por_demanda − asignados_d, viajes_sin_porteador_d)` sobre las demandas ejecutables d de ese nivel

`viajes_sin_porteador_d = ⌈q_pendiente_d / q_ref_d⌉ − viajes_en_curso_d`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| max_porteadores_por_demanda | int | 1–50 | porteadores | data/ | Frente de trabajo de una demanda (propuesta: 8) |
| asignados_d | int | ≥ 0 | porteadores | calculado | Porteadores con viaje de la demanda d |
| q_ref_d | float | > 0 | unidad de r | calculado | Cantidad de un viaje con `carga_ref_kg` (F2 con Fuerza 50) |
| viajes_en_curso_d | int | ≥ 0 | viajes | calculado | Viajes de d asignados |

**Rango de salida:** entero ≥ 0 por nivel; se publica a trabajo (`pedido_gen`).
**Ejemplo:** 1 m³ de madera por mover con `q_ref` = 0,0417 m³: 24 viajes, 3 en curso; `min(8 − 3, 21)` = 5 puestos más.

### F5. Salida de un viaje parcial

La fórmula se define como:

`sale si q ≥ fraccion_carga_min_viaje × q_cap  o  espera ≥ horas_espera_carga_parcial`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| q | float | ≥ 0 | unidad de r | calculado | Lo que hay para este viaje (F2 sin el tope de masa y volumen) |
| q_cap | float | > 0 | unidad de r | calculado | Cantidad máxima de un viaje del porteador de referencia (`q_ref_d`: F2 con Fuerza 50) |
| fraccion_carga_min_viaje | float | 0–1 | — | data/ | Fracción mínima de la carga para salir (propuesta: 0,5) |
| horas_espera_carga_parcial | float | 0–48 | h | data/ | Espera máxima de un viaje parcial (propuesta: 4). Es tiempo de mundo del reloj del día |

**Rango de salida:** sí o no; solo en el flujo y el exceso. Con la fracción 0 no hay espera. Una cantidad menor que el umbral sale siempre tras `horas_espera_carga_parcial`: nada se queda sin mover.
**Ejemplo:** 0,01 m³ de leña por subir de prioridad, `q_cap` = 0,0417: umbral 0,0208; espera hasta que llegue más leña o hasta cumplir 4 h, y sale con lo que haya.

## Casos límite

- **Si un almacenamiento está lleno de lo que el jugador no quiere (límite 0) y no hay destino:** el exceso se queda donde está (almacenamiento, regla 9); no hay demanda.
- **Si el destino tiene hueco para menos de lo que lleva un viaje:** el viaje lleva solo lo que cabe; el resto de la demanda sigue.
- **Si dos viajes quieren el último hueco del destino:** el primero en asignarse aparta el sitio; el otro es Esperando o busca otro destino (el sitio apartado cuenta en el hueco).
- **Si el jugador baja un límite o reduce el almacenamiento con un viaje de camino:** la carga llega y, si sobra, es exceso (almacenamiento, regla 10: nadie camina para nada).
- **Si retira el almacenamiento de destino:** el sitio apartado se cancela y el porteador elige otro destino por la regla 9.
- **Si el origen se queda con agua con un viaje asignado:** el porteador espera (nada sale de un almacenamiento con agua) y no se libera hasta `horas_espera_destino`; después, el viaje se cancela.
- **Si no hay ningún porteador ni campamento con aforo:** las demandas esperan; las obras quedan Pendientes (obras, caso 11). Los porteadores sin demanda están en ocio.
- **Si hay un solo porteador con mucho que mover:** hace los viajes uno a uno por el orden de la regla 7; las demandas bajas esperan a las altas. No se pierde nada.
- **Si el origen y el destino están en la misma celda:** no hay viaje (flujo hacia el mismo almacenamiento, imposible por la regla de flujo).
- **Si un recurso en kg o en piezas (comida, ceniza) tiene una carga mayor que la de m³:** se aplica la misma F2 con su masa por unidad; la comida (1 kg por unidad) lleva `carga_max_kg` unidades.
- **Si el viaje es de más de un día:** sigue al día siguiente; el fin de jornada se resuelve con la regla 10.
- **Si el porteador está con la carga y se anega su camino:** `colonos/transporte` replanifica o lo declara inalcanzable; tras `horas_espera_destino`, la regla 9.
- **Si dos obras piden a la vez el mismo material reservado:** cada una tiene su reserva (recursos, regla 8); los viajes van por nivel y antigüedad.
- **Si el colono con carga cumple años o su Fuerza cambia:** la carga del viaje en curso no cambia; el viaje siguiente usa la nueva Fuerza.
- **Si se desmantela un camino por el que va un porteador:** `colonos/transporte`, regla 3.
- **Si los puestos de acarreo publicados son más que los aforos de logística:** se cubren los de mayor nivel y no se crean porteadores nuevos: el jugador ve montones que no se van y puede crear más aforo en una zona de logística.

## Dependencias

**Dependen de este subsistema:** construccion/obras, produccion/recoleccion y produccion/mineria (F1 y F2 como referencia de carga), produccion/procesos-y-subproductos (sus montones de subproductos, cuando no los lleva un proceso con acarreo propio), produccion/zonas (puestos), colonos/trabajo (puestos de acarreo), mundo/terraformacion y logistica/almacenamiento (ejecutores).

**Este subsistema depende de:**

| Sistema | Tipo | Qué usa | Estado |
|---|---|---|---|
| logistica/almacenamiento | Fuerte | Hueco, exceso, prioridad, flujo, disponibilidad, sitio apartado | Aprobada; frontera confirmada aquí |
| produccion/recursos-y-materiales | Fuerte | Existencias, montones, reservas, masas, operaciones | Aprobada |
| colonos/transporte | Fuerte | Movimiento, coste de camino | Aprobada |
| colonos/trabajo | Fuerte | Cobertura de puestos de acarreo | Aprobada; contratos confirmados aquí |
| produccion/zonas | Fuerte | Dominio logística y aforo | Aprobada |
| construccion/obras | Fuerte | Pedidos | Aprobada |
| colonos/atributos-y-habilidades | Fuerte | Fuerza; categoría Logística | Aprobada |
| partida/tiempo | Fuerte | Fases | Aprobada |

## Parámetros (van a data/)

Valores propuestos; se calibran con el soak.

| Parámetro | Valor inicial | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `carga_ref_kg` | 25 | 10–60 | Mover tierra y piedra es trivial; la distancia no importa | Nada se acarrea; terraformar es inviable | F1; masas de recursos |
| `k_fuerza_carga` | 0,01 | 0–0,02 | Solo cargan los fuertes | La Fuerza no se nota en el acarreo | F1; atributos |
| `f_carga_min` / `f_carga_max` | 0,4 / 1,6 | 0,2–1 / 1–2 | — | — | F1 (cotas) |
| `volumen_max_aparente_m3` | 0,08 | 0,02–0,3 | El volumen no limita nunca | Todo lo voluminoso es lentísimo | F2; factor de apilado |
| `tasa_carga_kg_s` | 1 | 0,2–5 | Cargar es gratis | Cargar domina el ciclo | F3 |
| `max_porteadores_por_demanda` | 8 | 1–50 | Se aglomeran en un origen | Una demanda grande se mueve lentísima | F4 |
| `fraccion_carga_min_viaje` | 0,5 | 0–1 | Esperas largas para el flujo | Viajes casi vacíos | F5 |
| `horas_espera_carga_parcial` | 4 | 0–48 | Un exceso pequeño tarda en moverse | — | F5 |
| `horas_espera_destino` | 6 | 0–48 | Cargas esperando medio día | Cambia de destino a cada anegamiento | Regla 9 |
| `horas_espera_sin_destino` | 4 | 0–48 | La carga espera demasiado antes de dejarse | Se dejan cargas por un descuido | Regla 9 |
| `minutos_acabar_viaje` | 10 | 0–60 | El jugador ve porteadores trabajando de noche | Cargas sueltas cada tarde | Regla 10 |
| `cadencia_<dato>` (por dato del panel) | según el dato (`diaria` o `paso`) | `diaria`, `paso` | — | — | Panel del colono; fijadas al implementar |

**Valores que no son de este subsistema:** masas y factor de apilado (recursos y almacenamiento), `freno_carga_max` y velocidad (`colonos/transporte`), jornada (trabajo), prioridades y límites (almacenamiento).

**Datos:** `modos_de_transporte` (`id`, carga en masa y volumen, factor de velocidad, qué mueve, tipos de camino admitidos, consumo): en el MVP, solo `a_pie`. Los datos no contienen lógica; los mods de datos pueden añadir modos y los de código, comportamientos, solo a través de comandos (`TheGrass.ModApi`).

## Requisitos visuales y sonoros

- **Carga a cuestas:** haz de leña o de troncos, cesta de tierra, cesto de piedra, fardo de residuos; tamaño según ρ; visible a la distancia normal de cámara. Sin carga, nada.
- **Cargar y descargar:** animación breve en el origen y el destino; el montón de la pila crece o baja a la vez.
- **Montón suelto dejado por un porteador:** el mismo montón que cualquier otro.
- **Sin marcas de ruta, flecha de flujo ni indicador de «pendiente de llevar»** (criterio del usuario).
- **Sonoros:** cargar y descargar por material (madera, piedra, tierra) con baja prioridad; los pasos con carga son de `colonos/transporte`. Prioridad y mezcla, de `audio` cuando exista.

## Requisitos de interfaz

- **Panel de una zona de logística y del campamento:** porteadores, sus viajes en curso (qué lleva, de dónde a dónde, en texto y en el mundo al seleccionar), puestos de acarreo vacantes por nivel.
- **Demandas esperando, por motivo:** «sin porteadores», «destino con agua», «sin hueco», «sin ruta», «carga parcial». Es el estado de ahora, sin predicción.
- **Ficha del colono porteador:** lo que lleva y su ρ, y el desglose de su velocidad (de `colonos/transporte`).
- **Resumen de la colonia:** cuántos montones sueltos quedan y cuántos porteadores hay; no es un aviso.
- **Avisos:** los de destino inalcanzable son de caminos; este subsistema no emite avisos propios (cada falla se ve en el mundo).
- **Cadencia y textos** (propuesta 11 de `panel-del-colono.md`, aplicada 2026-11-30): este subsistema declara en `data/` la **cadencia** (`diaria` o `paso`) de cada dato que lee el panel (lo que lleva el porteador y su ρ, su viaje en curso, el motivo de espera de una demanda); es de lectura de la interfaz y no cambia cuándo calcula este subsistema. Los textos («sin porteadores», «destino con agua», «sin hueco», «sin ruta», «carga parcial», «lleva leña a la pila del campamento») son **cadenas traducibles** (claves con argumentos), no texto fijo. Valores de cadencia, al implementar.

## Referencias cruzadas

- `logistica/almacenamiento`: reglas 3, 5, 6, 9, 10, 13 y 14; «Frontera propuesta con `logistica/transporte`».
- `produccion/recursos-y-materiales`: reglas 7, 8 y 9; estados de En tránsito y Suelta; parámetros de masa.
- `construccion/obras`: regla 5 y caso 11. `mundo/terraformacion`: reglas 4, 5, 12 y 13.
- `colonos/trabajo`: reglas 14, 15, 29 y 35; `pedido_gen` (T23). `produccion/zonas`: dominio logística.
- `colonos/transporte`: reglas 2, 7 y 8; F1, F2 y F4.
- Descripción del juego §3, §4 y §5. Pilares 2 y 3. Borradores: `logistics.md`, `zone-system.md`.

## Pendiente de arquitectura (→ ADR)

- **Generación de demandas** sin recorrer todos los almacenamientos en cada paso: índice por recurso y prioridad, recalculado por evento (lo propone almacenamiento) y su ordenación por nivel.
- **Asignación** de porteadores a viajes a escala (unos 500 colonos vivos con margen ×2, cientos de demandas; C4): estructura de datos, coste por paso, presupuesto de CPU, cálculo de «coste de camino al origen» sin una ruta por pareja.
- **Granularidad frente a viajes cortos.** Con `paso_mundo_s` de 60 s y comandos diferidos al paso siguiente, un viaje de 30 m tardaría varios pasos en lugar de 99 s. Decidido (C2, admin 2026-11-30, recomendada aceptada por el usuario): los traspasos de carga y descarga siguen siendo comandos de la fase 1 (como `partida/tiempo` y recursos). Resuelto con el **crédito de tiempo** (C2, admin 2026-11-30, SP-2 y ADR-0002; regla 12 de `partida/tiempo`): los comandos del paso k se aplican en la fase 1 del paso k + 1 y el colono conserva el tiempo de movimiento que le sobró del paso, así que un viaje corto no pierde tiempo (+0 %; solo se retrasa el efecto en el mundo, media de paso/2 y como mucho un paso). Ya no hace falta la excepción para operaciones de un único dueño. Se retira la propuesta de operaciones indivisibles dentro de la fase 2. **Viaje encadenado** (ADR-0002 D10, P13 b, decisión del usuario, 2026-12-01; propagado): el crédito solo quita la pérdida cuando el tramo dura un paso o más; en una cadena de tramos más cortos cada traspaso necesitaría un paso entero. Por eso, en el paso k el colono emite los traspasos siguientes de su viaje (cargar en A, descargar en B…) con su **instante dentro del paso k + 1** (ms desde el inicio de ese paso, calculado con su crédito de tiempo); la fase 1 de k + 1 los aplica en orden de instante (clave de ADR-0003 D4: paso, etapa, instante, origen, emisor, secuencia). Si uno se rechaza, los posteriores del mismo viaje se descartan y el colono replanifica. Sigue cumpliéndose que todo comando de k se aplica en k + 1 y el dueño único. Pérdida esperada en tramos encadenados: 0 % (sin medir; se valida con CA-52 y SimCli).
- **Guardado y carga** de cargas en la mano, sitios apartados y viajes.
- **Modos posteriores:** cómo se integran vehículos y animales en el esquema de modos (entidades, motores, carriles).
- **Orden de procesos de la fase 2:** obras (publica puestos) y este subsistema (publica puestos de acarreo) → trabajo (asigna) → necesidades → colonos/transporte → este subsistema (asigna viajes), con trabajo leyendo la posición como dice `colonos/transporte`. La secuencia exacta es del ADR del orden (C-A8: publicar antes, asignar después).

## Preguntas abiertas

Decididas por el usuario el 2026-11-30 (recomendadas aceptadas las doce).

14. **[PREGUNTA: aplicada la recomendada]** Montón de tala o extracción sin genéricos en su zona (C-B1, regla 5 demanda 1). Con la decisión del usuario (los genéricos llevan sus montones), si la zona se queda sin genéricos con puesto cubierto, el montón pasa a ser un montón suelto y lo recoge la demanda 1. Alternativa: el montón espera hasta que haya genéricos (puede dejar montones eternos, contra «montones siempre visibles y recogibles»).

1. **Decisión del usuario, 2026-11-30.** Frontera con almacenamiento. Confirmada con los ocho ajustes de la regla 1. Alternativa: que el destino de los traslados de obras lo elija transporte y no su dueño.
2. **Decisión del usuario, 2026-11-30.** Carga mínima por viaje. Espera de carga parcial solo en el flujo y el exceso (0,5 de la carga o 4 h), nunca en montones ni en obras. Alternativas: ningún umbral (viajes casi vacíos, más realista y menos eficiente), o umbral fijo de cantidad (el del borrador `logistics.md`; deja pequeñas cantidades sin mover, contra «montones siempre visibles y recogibles»).
3. **Decisión del usuario, 2026-11-30.** Capacidad por masa y volumen, con la Fuerza. F1 y F2. Alternativas: una capacidad fija por colono, o por masa solo (sin volumen: lo voluminoso, como el residuo vegetal, se llevaría de más).
4. **Decisión del usuario, 2026-11-30.** Puestos de acarreo. Uno por viaje pendiente, con un tope por demanda (`max_porteadores_por_demanda`). Alternativas: puestos fijos por zona de logística (más simple, menos físico), o un tope por celdas de acceso al origen.
5. **Decisión del usuario, 2026-11-30.** Fin de jornada con carga. Acaba el viaje si está a 10 minutos o menos; si no, deja la carga como montón. Alternativas: acabar siempre el viaje (horas extra, contra la regla 15 de trabajo), o dormir con la carga a cuestas.
6. **Decisión del usuario, 2026-11-30.** Jornada del puesto de acarreo. La de la colonia por defecto. Alternativa: jornada propia de logística (por ejemplo, turnos continuos), que trabajo ya admite («salvo que obras o transporte declaren otra»).
7. **Decisión del usuario, 2026-11-30.** Carga sin destino. Espera y se deja como montón suelto en la celda libre más cercana (confirma el estado «En tránsito → Suelta» de recursos). Alternativa: vuelve al origen y se reintegra (casi siempre es imposible si el origen se llenó).
8. **Decisión del usuario, 2026-11-30.** Horas de acarreo. Cuenta como trabajo todo el viaje en curso (ida vacía incluida), categoría Logística. Alternativa: solo con carga.
9. **Decisión del usuario, 2026-11-30.** Quién lleva la tierra de un corte a los rellenos de su encargo** (tránsito directo, recursos, regla 9). Se propone a obras y terraformación que sea trabajo de sus constructores dentro del coste de transporte de su tramo (F3 de terraformación), con la capacidad de carga de F1 y F2 como referencia común. Este subsistema solo mueve lo que obras le pide como pedido o traslado. Alternativa: que sean demandas de este subsistema.
10. **Decisión del usuario, 2026-11-30.** Sin entrega a domicilio. El colono va a la fuente de leña y de comida (necesidades, regla 12). Alternativa: demandas de entrega a viviendas, para fases posteriores.
11. **Decisión del usuario, 2026-11-30.** Un solo lote por viaje. Sin mezclar recursos. Alternativa: cargas mixtas (más realista con cestas, complica la reserva y el sitio apartado).
12. **Decisión del usuario, 2026-11-30.** Caravanas locales y modos posteriores. Solo esbozados (regla 15). La pregunta de fondo es si hay caravanas locales o solo entre regiones (Desc §5); la decide el usuario cuando lleguen.
13. **Cerrada (usuario, 2026-11-30): el bulto visible no crece k veces.** Cómo se ve el fardo × k (tiempo observable, 2026-11-30, regla 4). Recomendada: se ve una carga de tamaño normal y solo vale k al descargar. Alternativa: un bulto mayor o un carro visual (presentación; no cambia la simulación).
