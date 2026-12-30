---
titulo: Recursos y materiales
sistema: produccion/recursos-y-materiales
estado: aprobado
fecha: 2026-12-30
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md, ./revisiones.md]
---

# Recursos y materiales

> **Cambio admin 2026-12-30** (decisión del usuario del 2026-12-30: «la comida se estropea» y «el nopal tiene dos caras»; `production/informes/cambios-de-diseno/impacto-2026-12-30-comida-y-nopal.md`). La comida se deteriora con una vida media (reglas 2, 11, 12 y 14). Vale para cuando entren plantas y colonos: el MVP sigue siendo solo hierba. Datos y código, pendientes en `production/epics/comida-y-nopal.md`. Las cifras nuevas son cuentas de papel, sin medir en el juego.

## Resumen
Catálogo único de los recursos del juego, en `data/` y con IDs estables. Fija tres reglas para todos los sistemas:
- la conservación: nada entra ni sale sin un proceso;
- las existencias de la colonia: lo almacenado, libre, reservado o comprometido;
- las variantes por atributos.

Define los recursos del MVP (tierra, piedra, madera, leña y residuo vegetal, en m³ de volumen real, y los mínimos que define `colonos/necesidades`: comida, en kg, y ceniza, en m³) y los montones sueltos de lo que no tiene sitio.

> **Referencia rápida** — Capa: `Base` · Prioridad: `MVP` · Depende de: `partida/tiempo (débil), agua/hidrologia (débil)` · Pilares: `Pilar 3. Nada desaparece; Pilar 1. El ecosistema es la infraestructura; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción
- §4 Transversal técnico y D17: el contenido va en `data/` con IDs de texto estables, y admite mods de datos.
- §4 Zonas y producción: «Cada proceso deja subproductos con destino. El almacenamiento es local y global.»
- §7 Punto de partida: piedra, madera, fibras, cerámica. D20: ruinas con material reciclable. D21: chatarra en frío. D35: leña y carbón vegetal como únicos combustibles. D33: residuos que se acumulan donde se producen.
- Pilar 3 «Nada desaparece» y el anti-pilar «Sin recursos que aparezcan sin origen ni ciclos».
- Árbol de sistemas: subsistema creado en la revisión del árbol (C-6, 2026-11-21) como catálogo único.

## Visión general
Recursos y materiales es el catálogo único de todo lo que la colonia puede tener, mover, gastar o desechar: materias primas, productos, subproductos, residuos y combustibles. Cada recurso tiene un ID de texto estable, unas etiquetas de uso, una unidad y unas propiedades, y está definido en `data/`. Los demás subsistemas lo citan; no definen recursos por su cuenta (D17).

Además del catálogo, fija tres reglas para todo el juego:
- **Conservación.** Ningún recurso aparece ni desaparece sin un proceso que lo explique (pilar 3).
- **Existencias de la colonia.** Qué cuenta como «lo que hay», que es lo que consultan las obras, los planos y los procesos.
- **Variantes.** Cómo una misma materia puede tener variantes, como la tierra por sustrato y con suelo o sin él.

El jugador no maneja los recursos directamente (Desc §3: no mueve recursos a mano). Los ve en el mundo, en montones, acopios y almacenes, y los consulta en los paneles. Sin este subsistema cada sistema inventaría sus propios materiales, el pilar 3 no se podría comprobar y los mods no tendrían un sitio donde añadir contenido.

Esta especificación define el esquema, las reglas y los recursos que ya usan las especificaciones aprobadas: tierra, piedra, madera y leña, más el residuo vegetal de las plantas sin madera (revisión del 2026-11-26). Los demás recursos de los borradores quedan en un inventario sin propiedades. Los definirá, con este mismo esquema, el subsistema que los produzca o los use (elección del usuario, 2026-11-26).

## Fantasía del jugador
El jugador nota los recursos; no los maneja (Visión general). La fantasía es que **todo viene de algún sitio y va a alguno** (pilar 3).

El montón de piedra junto a la terraza recién levantada tiene detrás un afloramiento rebajado. La pasarela sobre el arroyo es madera que antes era soto de ribera. La ceniza del hogar se queda junto a él hasta que alguien la recoge. El jugador no necesita un registro para saber de dónde salió cada cosa: lo ve en el valle (principio transversal).

La escasez también se lee en el paisaje. El primer invierno, la pila de leña baja, porque los colonos se calientan con ella (calor mínimo en el MVP, `colonos/necesidades`; decisión del usuario, 2026-11-26), y la ribera se ve más clara. El jugador entiende que la madera es el bosque, y que quemar es talar (D35), antes de mirar ningún número (pilar 1). Los paneles confirman lo que el mundo ya sugiere: cuánto hay, dónde está y cuánto falta para una obra.

Lo que el jugador nunca debe sentir es que un material aparece en un almacén sin que nada lo haya producido o traído, o que un residuo se esfuma porque nadie lo recogió (pilar 3, D33).

## Diseño detallado
### Reglas
1. **Qué es un recurso.** Cada recurso se define en `data/` con:
   - un ID de texto estable (D17);
   - un nombre visible traducible;
   - una unidad;
   - una masa por unidad;
   - sus etiquetas de uso (puede no tener ninguna);
   - sus atributos;
   - opcionalmente, su deterioro.

   Los mods de datos añaden recursos con el mismo esquema. Un ID nunca se renombra ni se reutiliza.
2. **Validación al arrancar.** Se rechazan los datos en estos casos:
   - una unidad fuera del conjunto cerrado;
   - una masa por unidad ≤ 0, o distinta de 1 en un recurso que se mide en kg;
   - una etiqueta o un atributo no declarados;
   - un valor de atributo fuera de los que declara su recurso;
   - una referencia de otros datos (especies, procesos, obras) a un ID que no existe;
   - un deterioro con vida media (en días naturales, regla 11) ≤ 0, sin recurso de destino, con un destino que no existe, con un destino que se mide en piezas, sin un valor para cada atributo discreto del destino, o que forma un ciclo (A caduca a B y B a A, o A a sí mismo);
   - un sustrato del catálogo de generación sin su propiedad `tipo` (`tierra` | `roca`) (regla 4; la valida también generación, su regla 6);
   - una especie que no da nada al talarla o retirarla (una obra puede retirar cualquier planta: terraformación, regla 13): de madera, leña y residuo vegetal por planta, al menos una cantidad tiene que ser > 0 (regla 10).
3. **Unidades** (elección del usuario, 2026-11-26).
   - Cada recurso declara una sola unidad: m³, kg, l o pieza.
   - Los m³ son volumen real, sin esponjamiento: un metro cúbico excavado es un metro cúbico en el acopio y en el relleno, como ya supone el balance exacto de terraformación (regla 4).
   - Las piezas son enteras.
   - Una cantidad nunca es negativa: una salida mayor que lo que hay se rechaza sin cambios. Sumar o restar cantidades no crea ni pierde nada (→ ADR: cantidades exactas).
4. **Atributos y variantes** (elección del usuario, 2026-11-26).
   - Un recurso declara sus atributos. Los **discretos** tienen una lista cerrada de valores y separan variantes, como el sustrato de la tierra. Los **continuos** tienen un rango y, al juntarse dos cantidades, se mezclan con la media ponderada por cantidad (F1).
   - Un **lote** es una cantidad de un recurso con un valor para cada atributo, en un sitio. Un **sitio** es un almacenamiento, un montón suelto, una carga en tránsito o una obra. Dos lotes con los mismos valores discretos en el mismo almacenamiento o el mismo montón son uno solo. Las cargas en tránsito y las obras no juntan sus lotes con los de otras.
   - Un lote no guarda su origen: solo su recurso, sus valores de atributo y su sitio. Si un almacenamiento admite algo según de dónde viene (el acopio, la madera de los muros y no la de las plantas: terraformación, regla 5), lo decide su dueño por la entrada o la devolución que recibe (regla 6), no por el lote (segunda revisión, 2026-11-26: terraformación ya lo cita así).
   - Quien pide un recurso puede fijar valores discretos (terraformación pide tierra con suelo o sin él) o aceptar cualquiera. Las reservas se hacen por variante discreta. Cuando haya atributos continuos, su valor se fija al entregar.
   - En el MVP, la tierra con suelo lleva dos atributos continuos, `mo_pct` (materia orgánica) y `ph`, con el rango que define `mundo/suelo` (decisión del usuario, 2026-11-27; sustituye al «atributo `suelo`»), y se mezclan con la media ponderada por cantidad (F1). Los demás atributos del MVP son discretos.
   - Los valores de `sustrato` de la tierra no se repiten aquí: son los sustratos del catálogo de `mundo/generacion-del-mapa` (regla 6) con `tipo` = `tierra`. Cada sustrato declara en ese catálogo su propiedad **`tipo`** (`tierra` | `roca`), y qué sustrato es roca lo dice esa propiedad, nunca el nombre: un sustrato de tipo roca añadido por un mod (granito) sale como `piedra`, y uno de tipo tierra amplía los valores de la tierra (decisión del usuario, 2026-11-26, tras la segunda revisión; ya en generación, regla 6, y terraformación, regla 7).
5. **Etiquetas de uso** (elección del usuario, 2026-11-26).
   - Un recurso puede tener varias etiquetas: construcción, combustible, relleno, alimento, enmienda, forraje, `compostable`… La lista está en `data/` y los mods la amplían.
   - «Subproducto» y «residuo» no son etiquetas, sino el papel que tiene un recurso en un proceso concreto, y los define `produccion/procesos-y-subproductos`. El serrín es subproducto del aserrado y materia prima del compost.
6. **Conservación** (pilar 3).
   - Un recurso solo **entra** al juego de cuatro maneras:
     - (a) **extraído** del mundo por el sistema dueño de ese cambio: excavar o picar (terraformación), retirar o talar plantas (vegetación y recolección), cosechar…;
     - (b) **producido** por un proceso que consume otros recursos («producido por un proceso»; su dueño es `procesos-y-subproductos`), o por el deterioro de otro recurso (regla 11);
     - (c) **inicial**: las existencias de un escenario de validación o, cuando existan, las reservas iniciales de `partida/inicio-y-fin`. Solo antes del primer paso de la partida, y cuentan como entradas en F4;
     - (d) **recuperado** al demoler, retirar o borrar una construcción, por su sistema dueño: el material de un muro demolido o sin lados (terraformación, reglas 9 y 12), la madera consumida de una pasarela borrada o desmantelada (decisiones del usuario, 2026-11-26; `logistica/caminos`, reglas 11 y 12) y, más adelante, el material de las ruinas (D20). Solo se recupera lo que antes salió como consumido: lo que aún estaba en obra no ha salido y no es una entrada; pasa a montón (Estados; decisión del usuario, 2026-11-26, tras la segunda revisión).
   - Solo **sale** de tres maneras:
     - **consumido** por una obra, un proceso o una necesidad que lo declare (un muro, una pasarela, la leña del calor). «Consumido por un proceso» es un tipo de salida propio, cuyo dueño es `procesos-y-subproductos` (ADR: registro de dueños); al empezar el ciclo pasa a P (F4);
     - **devuelto al mundo** en una forma de la lista cerrada de `data/`. En el MVP hay dos: terreno (rellenos y elevaciones de terraformación) y `atmosfera` (vapor de agua y gases que un proceso pierde; `procesos-y-subproductos`, regla 3). Otras, como la enmienda del suelo, las añade su sistema a esa lista;
     - **transformado** por deterioro (regla 11): sale el recurso que caduca y entra su destino.
   - Cualquier otro cambio es un error.
   - **Flujos de la actividad × k** (Cambio admin 2026-11-30, tiempo observable, opción C; k = `factor_calendario`, 6,0875). Lo que la actividad de los colonos saca o mete del mundo (extracción, consumo, producción de un proceso, carga por viaje, avance de obra) se mide en cantidades del mundo ya × k; las cantidades naturales de `data/` (rendimiento, ración, carga) no cambian. **Una planta, un bloque o una pieza entrega lo que dice su definición: no se multiplica por k** (sería madera de la nada); lo que escala es la cadencia (el acto dura 1/k) y lo que se mueve por viaje o por ración. Cuando una cantidad × k no es entera (unidades discretas, piezas), un **acumulador racional por acto** reparte las unidades de forma exacta y determinista (6 en la mayoría de los actos y 7 en uno de cada ~11,4 con k = 6,0875), sin deriva ni resto perdido; su tipo es del ADR (como F2 de `partida/tiempo`). Los recursos continuos (kg, m³, l) se escalan sin acumulador. La conservación (F4) no cambia: cada unidad sigue teniendo un comando y un tipo.
   - Toda entrada y toda salida llega como un comando o un evento del sistema dueño, también desde un mod, y lleva su **tipo** (de los de arriba) y el sistema que la emite. Se rechaza si le falta el tipo o si ese sistema no es dueño de ese tipo de cambio para ese recurso (→ ADR: registro de dueños). Nunca se escribe directamente sobre las existencias. Recursos comprueba lo que se declara; que la excavación haya ocurrido de verdad lo garantiza el sistema dueño.
7. **Existencias de la colonia** (elección del usuario, 2026-11-26).
   - Son la suma de lo guardado en cualquier almacenamiento: los acopios de `mundo/terraformacion` y los almacenes y subzonas de almacenamiento de `logistica/almacenamiento` y `produccion/zonas`. Se cuentan por recurso y por variante, y se dividen en **libre**, **reservado** y **comprometido**.
   - **Comprometido** es lo que un grupo guarda para sí: la tierra y la piedra comprometidas de terraformación (regla 4), con su encargo, lote o grupo de camino. Ocupa sitio y se ve, solo lo puede reservar su grupo y, si se cancela esa reserva, vuelve a comprometido.
   - No cuentan lo que va en tránsito, lo que ya está en una obra ni los montones sueltos, aunque sigue existiendo.
   - Un almacenamiento que su dueño marca como **no disponible** (por ejemplo, un acopio con agua: terraformación, regla 5) sigue contando, pero lo que guarda no se reserva.
   - Las existencias son de toda la colonia. Si un almacenamiento es alcanzable desde una obra lo decide `logistica/transporte`.
8. **Reservas.**
   - Un consumidor puede reservar una cantidad reservable (F3), que pasa a reservada. Nunca se reserva más de lo reservable.
   - Un grupo reserva su propio comprometido sin que pase por libre: ningún otro consumidor puede tomarlo entre medias.
   - Quién va primero, si la reserva es de todo o nada y de qué almacenamiento se toma lo decide cada consumidor (por ejemplo, terraformación, reglas 4 y 5).
   - Cancelar una reserva devuelve la cantidad a lo que era antes (libre o comprometida) en el almacenamiento donde esté la cantidad. Si la cantidad va de viaje, la cancelación se aplica cuando llega a un almacenamiento (el que declare quien la lleva; por ejemplo, el acopio más cercano al cancelar una obra: terraformación, regla 12). Igual si se cancela o se libera un compromiso durante el viaje (terraformación, regla 4).
   - Una cantidad reservada o comprometida que su dueño traslada a otro almacenamiento conserva su reserva o su compromiso durante el viaje y al llegar. Mientras viaja cuenta en tránsito, no en las existencias. En el MVP solo lo hace el acopio, o el almacenamiento, que pisa una obra y se lleva todo lo que guarda (terraformación, regla 5; `logistica/almacenamiento`, regla 14); el vaciado que pide el jugador solo lleva lo libre (tercera revisión, 2026-11-26).
   - Si una cantidad reservada o comprometida se pierde por deterioro (regla 11), la reserva o el compromiso bajan en la misma cantidad y su consumidor o su grupo vuelven a reservar. El destino nace libre.
   - **Variantes sin fijar.** Una reserva que fija solo algunos valores discretos (tierra de limo, con suelo o sin él) cuenta con todas las variantes que coinciden en esos valores (F3). Qué variantes toma, como de qué almacenamiento, lo decide el consumidor (segunda revisión, 2026-11-26).
9. **Dónde nace lo nuevo y montones sueltos** (elección del usuario, 2026-11-26).
   - Lo que entra o se deja nace en su sitio o en tránsito, nunca en un almacenamiento lejano sin que nada lo lleve (hay cuatro maneras):
     - en el almacenamiento del propio sitio, si su dueño lo declara: el acopio de la obra que lo produce (terraformación, reglas 4 y 5) o el almacén de su edificio o zona (la zona urbana del trabajador que produce; una zona de explotación no tiene almacén; decisión del usuario, 2026-11-27, modelo de trabajo);
     - en tránsito directo a su consumidor (la tierra de un corte que va a los rellenos de su encargo: terraformación, regla 4);
     - en tránsito hacia el almacenamiento que declare su dueño (cuarta manera, abajo);
     - si no, como **montón suelto** en la celda donde se produce. Por ejemplo, la leña de una planta talada, o un residuo que nadie recoge (D33).
     - Si solo cabe una parte en el almacenamiento del sitio, lo que no cabe nace como montón suelto en la celda donde se produce, con el mismo criterio (segunda revisión, 2026-11-26).
     - **Cuarta manera, en tránsito hacia el almacenamiento que declare su dueño** (pregunta 7, resuelta; decisión del usuario, 2026-11-26, tras la tercera revisión). Terraformación manda el excedente y la tierra comprometida al acopio con sitio más cercano (su regla 5), que puede no ser el de la obra y estar lejos: eso nace en tránsito hacia ese acopio, y no en él, como ya hace el vaciado de un acopio. Vale para todo lo que su dueño envía a un almacenamiento que no es el propio sitio.
   - **Excepción, plantas retiradas por una obra** (decisión del usuario, 2026-11-26). Lo que deja una planta retirada de la huella de una obra no queda en su celda ni va al acopio, que solo guarda materiales de obra (terraformación, reglas 5 y 13). Va adonde fija `logistica/almacenamiento`, regla 13 (decisión del usuario, 2026-11-27): al más cercano, en línea recta desde la planta, entre la celda libre más cercana fuera de la huella y un almacenamiento con hueco. Nace **en tránsito** (cuarta manera, arriba) y la obra lo lleva con su tramo de traslado, con su coste de transporte, aunque la celda libre esté lejos (decisión del usuario, 2026-11-26, tras la tercera revisión; antes llegaba sin coste). Aplicado en `mundo/terraformacion`, regla 13.
   - **Excepción, pasarela borrada o desmantelada** (decisiones del usuario, 2026-11-26; `logistica/caminos`, reglas 11 y 12). Su madera recuperada, junto con la que aún estaba en obra (que pasa a suelta sin ser una entrada), queda entera como un solo montón en la celda libre más cercana al centro de la pasarela fuera de la huella de la obra que la borra o del desmantelamiento. Las celdas bajo su tablero valen al borrarla y no al desmantelarla (abajo, pregunta 6).
     - **Borrar una pasarela con una obra mínima** (por ejemplo, rebajar un pilar) recuperaría toda su madera sin el trabajo de desmantelar. Decisión del usuario, 2026-11-26, tras la tercera revisión: el tramo que la borra suma el trabajo de desmantelar (F5 de `logistica/caminos`). Propuesta a caminos y a terraformación (documentos aprobados: la hace la sesión admin).
     - **Cancelar una pasarela:** su madera vuelve a un acopio que solo admite la de los muros. Decisión del usuario, 2026-11-26, tras la tercera revisión: se propone a `mundo/terraformacion` que el acopio admita la madera de cualquier obra cancelada (documento aprobado: la hace la sesión admin).
   - **Celda libre:** el criterio del acopio automático (terraformación, regla 5: fuera de la huella de cualquier encargo sin terminar, de edificios, de caminos y del agua visible), y fuera de las celdas con acopio y de las celdas de un almacenamiento (decisión del usuario, 2026-11-27; `logistica/almacenamiento`). La más cercana se mide en línea recta desde el punto de origen (la celda donde se produce, la de la planta, el centro de la pasarela o la del montón que se traslada), como el acopio automático. Si empatan, la de menor identificador. Si ya tiene un montón, se junta con él.
     - **Agua visible** en este criterio es la lámina del paso ≥ `profundidad_visible_min_m` de hidrología, como el pivote de la cámara (pregunta 5, resuelta; decisión del usuario, 2026-11-26, tras la tercera revisión). Así una celda con un montón con agua nunca es libre (con la histéresis, un montón con agua siempre tiene lámina ≥ ese mínimo). Se propone la misma aclaración a la regla 5 de terraformación (documento aprobado: la hace la sesión admin).
     - **Pasarela borrada por una obra** (pregunta 6, resuelta; decisión del usuario, 2026-11-26, tras la tercera revisión): la celda libre se busca después de borrar la pasarela, y las celdas bajo su tablero valen si no tienen agua. Es la lectura literal de `logistica/caminos`, regla 12; al desmantelarla, en cambio, se excluyen.
   - **Sin límite de distancia** (decisión del usuario, 2026-11-26, tras la segunda revisión). La búsqueda de la celda libre más cercana no tiene radio máximo. Si en todo el mapa no queda ninguna, el montón se queda en su celda de origen.
     - Si esa celda de origen está en la huella de una obra (una planta retirada sin ninguna celda libre en el mapa), el montón se queda ahí y los tramos de la obra que tocan esa celda esperan, como con un montón Bajo agua, hasta que el montón se pueda trasladar o deje de existir (decisión del usuario, 2026-11-26; cierra la pregunta 4).
   - Hay como mucho un montón por celda, y puede tener varios recursos y variantes. No hay montón en una celda con acopio ni en una celda de un almacenamiento (`logistica/almacenamiento`; decisión del usuario, 2026-11-27).
   - Un montón se ve, no cuenta en las existencias y no corta el paso. Es un almacén suelto, no terreno: no cambia el agua (no desplaza lámina, no frena el flujo, no cambia la infiltración) ni, en el MVP, el agua lo cambia ni lo mueve, igual que un acopio (terraformación, regla 5).
   - Sigue ahí hasta que `logistica/transporte` lo lleva a un almacenamiento.
   - **El residuo de una tala que queda en un montón se pudre** (decisión del usuario, 2026-11-27, según la primera revisión de `ecologia/vegetacion`). La parte de `residuos_vegetales` de un montón se descompone y devuelve su materia orgánica al suelo de la celda. La tasa es un parámetro de `ecologia/vegetacion`, no de recursos. Para recursos no es un deterioro (regla 11): lo hace el sistema dueño y solo vale para el residuo en un montón, no para el guardado en un almacenamiento. Sale como **devuelto al mundo**, en una forma de la lista cerrada de `data/` que añade vegetación (regla 6), y F4 cuadra con esa salida. El montón que llega a 0 deja de existir (Casos límite).
   - Los efectos de un residuo acumulado (higiene, suelo, plagas, ánimo) son de `produccion/procesos-y-subproductos`, que según el mapa es el dueño de D33.
10. **Madera, leña y residuo vegetal** (elección del usuario, 2026-11-26; cierra el problema 11).
    - Son recursos distintos. La **madera** son los troncos que sirven para construir. La **leña** son las ramas y la madera menuda, y es combustible. El **residuo vegetal** es la biomasa que no sirve ni para construir ni para quemar: matorral y hojas.
    - Una planta talada o retirada da los tres, en cantidades que dependen del tamaño y del estado de la planta, según `ecologia/vegetacion` (su F11; la lista de especies da la cantidad de una adulta plena). Cualquiera puede ser 0, nunca los tres (regla 2). Las xerófilas, que no dan madera en el MVP (`mundo/generacion-del-mapa`, regla 8), dan residuo vegetal (decisión del usuario, 2026-11-26).
    - Talar y retirar una planta de la misma especie dan lo mismo y cuestan el mismo trabajo: un solo parámetro, `horas_retirar_planta`, el mismo para todas las especies, que comparten `produccion/recoleccion` y `mundo/terraformacion` (decisión del usuario, 2026-11-26, tras la segunda revisión; así lo define terraformación, aprobada). Solo cambia quién hace el trabajo.
    - **El residuo vegetal no tiene sumidero en el MVP** y podría llenar el almacenamiento y desplazar la leña. Requisito para `logistica/almacenamiento` (decisión del usuario, 2026-11-26, tras la tercera revisión): prioridad o filtro por recurso en los almacenamientos, para que el residuo no desplace a la leña ni a la madera.
    - **Factor de apilado de la leña y la madera** (capacidad de los almacenes y tamaño de las pilas): su dueño es `logistica/almacenamiento` (decisión del usuario, 2026-11-26, tras la tercera revisión). Aquí no se define.
    - La madera se puede trocear y convertir en leña mediante un proceso de `produccion/procesos-y-subproductos`. La leña nunca se convierte en madera.
    - La madera no lleva la etiqueta combustible: para quemarla, primero se trocea (elección del usuario, 2026-11-26). Así quemar siempre pasa por la leña, y la tensión de D35 se lee en una sola pila.
11. **Deterioro** (elección del usuario, 2026-11-26).
    - El esquema admite una vida media opcional, en días naturales: el tiempo en que se estropea la mitad de lo guardado al aire libre. Cada día de juego se estropea la fracción 1 − 0,5^(`factor_calendario` / (vida media × factor de la condición de guarda)). El factor lo da `logistica/almacenamiento` (regla 11). No hay lotes ni fechas de caducidad.
    - Al estropearse, un recurso no desaparece: se convierte en el recurso que declare su definición, como un residuo orgánico (pilar 3). La cantidad del destino es la que conserva la masa (F2). Es una salida del recurso que caduca y una entrada de su destino (regla 6).
    - **Dónde nace el destino** (decisión del usuario, 2026-11-26, tras la segunda revisión). El recurso en que se convierte nace **libre en el mismo sitio** que el original: en un almacenamiento, libre en él; en un montón, en ese montón; en tránsito, en la misma carga. No hereda la reserva ni el compromiso del original: los de este bajan en la cantidad perdida, y su consumidor o su grupo vuelven a reservar (regla 8). Lo que está en obra lo declara el dueño de la obra.
    - **Deterioro en una carga en tránsito** (fuera del MVP; decisión del usuario, 2026-11-26, tras la tercera revisión): el destino lo decide `logistica/transporte`. Aquí solo se garantiza la conservación de la masa (F2, F4).
    - El deterioro declara los valores de los atributos discretos de su destino, y el destino no puede medirse en piezas (la cantidad que conserva la masa no tiene por qué ser entera). La validación lo exige (regla 2).
    - Se deterioran los tres alimentos de la regla 12, y su destino es `residuos_vegetales`. Los demás recursos no se deterioran.
    - Vidas medias al aire libre (cifras de papel; grano al aire libre y tuna seca, supuestos): `comida` 1.460 días naturales, `prickly_pear_fruit` 10, `dried_prickly_pear` 365.
    - Se ve: fruta pocha en el montón y residuo junto a la pila. Ni aviso ni cuenta atrás.
12. **Recursos del MVP.**

    | ID | Unidad | Etiquetas | Atributos discretos | Origen | Destino |
    |---|---|---|---|---|---|
    | `tierra` | m³ | relleno | `sustrato` (los del catálogo de generación con `tipo` = `tierra`: hoy grava, arena, limo, arcilla); `suelo` (con, sin); si es con suelo, los continuos `mo_pct` y `ph` (de `mundo/suelo`) | Excavar (terraformación) | Rellenos y elevaciones (terraformación) |
    | `piedra` | m³ | construcción | — | Picar roca (terraformación) | Muros de piedra (terraformación, caminos) |
    | `madera` | m³ | construcción | — | Plantas taladas o retiradas; muros y pasarelas recuperados | Pasarelas y muros de madera (caminos, terraformación) |
    | `lena` | m³ | combustible | — | Plantas taladas o retiradas; trocear madera | Calor mínimo de `colonos/necesidades` en el MVP (decisión del usuario, 2026-11-26); más adelante, cocina y procesos |
    | `residuos_vegetales` | m³ | `compostable` | — | Plantas taladas o retiradas (también las xerófilas, que no dan madera) | En un montón se pudre y vuelve al suelo (regla 9); en un almacenamiento, su sumidero es Compostar (`procesos-y-subproductos`) |
    | `comida` | kg (masa 1) | alimento | — | `agricultura/cultivos` (el grano de mijo y lenteja es `comida`, directo, sin molienda; la semilla también es `comida`); existencias iniciales de `partida/inicio-y-fin` | Necesidad de comida de `colonos/necesidades`; al estropearse, `residuos_vegetales` |
    | `prickly_pear_fruit` (tuna fresca) | kg (masa 1) | alimento | — | Recolección y plantaciones de nopal | Necesidad de comida; al estropearse, `residuos_vegetales`; secar |
    | `dried_prickly_pear` (tuna seca) | kg (masa 1) | alimento | — | Secar (`produccion/cocina`, sin especificación) | Necesidad de comida; al estropearse, `residuos_vegetales` |
    | `ceniza` | m³ | enmienda | — | Quemar leña (calor mínimo de `colonos/necesidades`) | Enmienda del suelo (`mundo/suelo`); sin sumidero en el MVP |
    | `serrin` | m³ | `compostable` | — | Trocear madera (`procesos-y-subproductos`) | Compostar |
    | `compost` | m³ | enmienda | — | Compostar (`procesos-y-subproductos`) | Enmienda del suelo (`mundo/suelo`); sin sumidero hasta que suelo la aplique, como la `ceniza` |

    - `comida` y `ceniza` los define `colonos/necesidades` como recursos mínimos del MVP (cambio aprobado por el usuario, 2026-11-27, con su pregunta 5). `comida` es el grano. Cualquier recurso con la etiqueta `alimento` cubre el hambre, con su valor por kilo (`colonos/necesidades`, regla 27); `colonos/nutricion` añadirá otros sin tocar estos.
    - **Quemar leña es un solo comando** (necesidades, regla 15 y F5): sale la leña, consumida por una necesidad, y entra la ceniza, producida por un proceso que consume leña (regla 6 b). Es una sola operación indivisible (regla 14).
    - **La ceniza queda en montón suelto**, en la celda libre más cercana al punto donde se quema (regla 9); no se guarda en un almacenamiento en el MVP (ningún tipo la admite) y, como montón suelto, no cuenta en las existencias. Sin almacenamiento ni reserva en el MVP (aceptado por el usuario, 2026-11-27): su uso llegará con procesos o el compost.
    - **Masa de la ceniza:** 600 kg/m³, provisional hasta el soak (decisión del usuario, 2026-11-27; tabla de parámetros).

    - La roca excavada nunca es tierra: sale como `piedra` (terraformación, regla 7). Es roca todo sustrato con `tipo` = `roca` en el catálogo de generación, no por su nombre (regla 4). Los sustratos de la tierra son los de `tipo` = `tierra`; hoy, los cinco menos `roca`, el único de tipo roca.
    - La grava, la arena y la arcilla que se sacan de una cantera, de un pozo o de un depósito no son recursos aparte: son `tierra` con ese sustrato, normalmente sin suelo (elección del usuario, 2026-11-26). Un proceso que pida arcilla pide `tierra` con `sustrato` = arcilla.
    - Quemar leña deja `ceniza`. La define con este esquema quien queme: `colonos/necesidades` en el MVP (inventario). La `ceniza` lleva la etiqueta `enmienda` (decisión del usuario, 2026-11-27; la ficha de enmienda, con su efecto en `mo_pct` y `ph`, es de `mundo/suelo`).
13. **Lo que el jugador no puede hacer:** crear ni borrar recursos, ni moverlos a mano (Desc §3). Actúa con zonas, obras, almacenamientos y prioridades, y los colonos mueven los recursos.
14. **Ritmo.** Lo único que avanza por día en este subsistema es el deterioro. Las existencias cambian por comando: lo que piden los comandos emitidos en el paso k se aplica en la fase 1 del paso k + 1, en el orden total de los comandos de `partida/tiempo` (sus reglas 10 y 12), nunca dentro de la fase del sistema que causa el cambio (tercera revisión, 2026-11-26: la redacción anterior contradecía la regla 12 de tiempo). El deterioro avanza una vez por día de juego, con la vida media en días naturales (regla 11).
    - **Operaciones indivisibles** (decisión del usuario, 2026-11-26, tras la segunda revisión; la tercera revisión la extiende a entradas y salidas, la única lectura compatible con `partida/tiempo`). Cada traspaso de una cantidad entre E, T, O y S (de un almacenamiento al transporte, del transporte a una obra o a otro almacenamiento, de un montón al transporte…) es **una sola operación indivisible** de recursos: sale de un sitio y entra en el otro a la vez, aunque los dos sitios sean de sistemas distintos. Igual cada entrada y cada salida (regla 6): el acumulado de F4 y la cantidad de su sitio cambian a la vez, en la misma operación. Así F4 cuadra al final de cada fase y nada se cuenta dos veces. Quién guarda el estado de cada sitio lo decide un ADR.
    - Si al aplicarse un comando su operación ya no es posible (la obra de destino se canceló antes en la misma fase 1, o la cantidad ya no está), se rechaza sin cambios, como una salida mayor que lo que hay (regla 3): la cantidad sigue en su sitio y el emisor lo resuelve. No es un fallo de F4.

### Estados y transiciones
Estados de una cantidad de recurso:

| Estado | ¿Cuenta en existencias? | Pasa a | Cuando |
|---|---|---|---|
| Libre (en un almacenamiento) | Sí | Reservada | Un consumidor la reserva |
| | | En tránsito | El dueño del almacenamiento la traslada a otro (vaciar un acopio) |
| | | Otro recurso | Caduca (regla 11) |
| | | Suelta | El almacenamiento se destruye con contenido (fuera del MVP; Casos límite) |
| Comprometida | Sí, como comprometida | Reservada | Su grupo la reserva (regla 8) |
| | | Libre | Su grupo ya no la necesita, se cancela o se atasca (terraformación, regla 4) |
| | | En tránsito, comprometida | Una obra pisa su acopio y su dueño lo vacía (terraformación, regla 5); el vaciado que pide el jugador no la mueve |
| | | Otro recurso, libre | Caduca (regla 11): el compromiso baja en esa cantidad |
| | | Suelta | El almacenamiento se destruye con contenido: el compromiso se cancela (fuera del MVP; Casos límite) |
| Reservada | Sí, como reservada | Libre o comprometida | Se cancela o se libera la reserva (vuelve a lo que era) |
| | | En tránsito, hacia su consumidor | Transporte la saca para entregarla |
| | | En tránsito, reservada | Una obra pisa su acopio y su dueño lo vacía: conserva la reserva (terraformación, regla 5) |
| | | En obra o consumida | En el modo de validación, sin transporte (terraformación, regla 2) |
| | | Otro recurso, libre | Caduca (regla 11): la reserva baja en esa cantidad |
| | | Suelta | El almacenamiento se destruye con contenido: la reserva se cancela (fuera del MVP; Casos límite) |
| En tránsito | No (cuenta en T) | En obra o consumida | Se entrega a su consumidor |
| | | Libre, reservada o comprometida | Llega a un almacenamiento, con lo que llevaba, salvo la reserva o el compromiso que se hayan cancelado durante el viaje, que vuelven a lo que eran antes (regla 8) |
| | | Suelta | Quien la lleva no puede dejarla en ningún sitio (confirmado por `logistica/transporte`, regla 9: queda como montón suelto en la celda libre más cercana, 2026-11-30) |
| | | Otro recurso, en la misma carga | Caduca (regla 11): sin reserva |
| Suelta (montón) | No (cuenta en S) | En tránsito | Transporte la recoge, o una obra la traslada fuera de su huella |
| | | Otro recurso, en el mismo montón | Caduca (regla 11) |
| | | Libre | Se prepara un acopio sobre su celda: absorbe, si cabe, solo la tierra y la piedra; el resto pasa a tránsito y se traslada como un montón de una huella (terraformación, regla 5) |
| En obra | No (cuenta en O) | Consumida o devuelta | A medida que avanza la obra o al terminar, según declare su dueño |
| | | En tránsito | La obra se cancela y devuelve lo no gastado al acopio más cercano (terraformación, regla 12) |
| | | Suelta | La construcción se borra estando en obra (pasarela pisada): la madera que estaba en obra pasa a montón sin contar como entrada, porque nunca salió (decisión del usuario, 2026-11-26, tras la segunda revisión) |
| Consumida | No (ya no es un recurso) | Libre, en tránsito o suelta, como entrada recuperada | Se demuele, se retira, se desmantela o se borra la construcción (regla 6d): solo lo consumido entra como recuperado y nace según la regla 9 |

Las cantidades nuevas (extraídas, producidas, iniciales o recuperadas) nacen como libres o comprometidas en el almacenamiento del sitio, en tránsito hacia su consumidor o sueltas (regla 9). En el modo de validación, sin transporte, la tierra de un corte que va a los rellenos de su encargo puede nacer directamente en obra o consumida, porque el encargo se aplica directamente (terraformación, regla 2); su dueño lo declara, y F4 cuadra igual. «Recuperada» no es un estado sino un tipo de entrada (regla 6d): por eso no tiene fila propia (segunda revisión, 2026-11-26).

### Interacción con otros sistemas
Todo cambio llega como comando o evento. Ningún sistema escribe en las existencias de otro.

| Sistema | Entra a recursos | Sale de recursos | Dueño de la interfaz |
|---|---|---|---|
| mundo/terraformacion (aprobada) | Tierra y piedra extraídas, con lo comprometido; material de muros demolidos o sin lados (recuperado); madera, leña y residuo de las plantas retiradas; consumos de tierra, piedra y madera; los acopios como almacenamientos, y cuáles están con agua | Catálogo (IDs `tierra`, `piedra`, `madera`, atributos); existencias libres, reservadas y comprometidas | Recursos: catálogo y existencias. Terraformación: acopios, compromisos y orden de reservas |
| logistica/caminos (aprobada) | Madera consumida por las pasarelas; madera recuperada al borrar o desmantelar una pasarela (sus reglas 11 y 12), y la que estaba en obra, que pasa a montón sin ser una entrada | ID `madera` y existencias | Recursos |
| mundo/generacion-del-mapa (aprobada) | Catálogo de sustratos y su `tipo` (`tierra` o `roca`), del que salen los valores de `sustrato` de la tierra (regla 4) | Unidad de la madera (m³); la leña no es madera; IDs `madera`, `lena` y `residuos_vegetales` para la lista de especies y `lena_arranque_min_m3` | Recursos (catálogo de recursos); generación (catálogo de sustratos y `lena_arranque_min_m3`) |
| agua/hidrologia (aprobada) | Lámina de agua por celda, para los montones (Casos límite) | Nada: un montón no cambia el agua | Hidrología |
| ecologia/vegetacion | Madera, leña y residuo vegetal por planta (lista de especies) | IDs `madera`, `lena` y `residuos_vegetales` | Vegetación: cantidades por planta |
| colonos/necesidades | Leña consumida por el calor; ceniza producida | ID `lena`; existencias | Necesidades |
| logistica/almacenamiento, produccion/zonas | Almacenamientos, su contenido y disponibilidad; condiciones de guarda | Qué se puede guardar (unidad, masa) | Almacenamiento |
| logistica/transporte | Cantidades en tránsito, recogida de montones | Masa por unidad; montones sueltos | Transporte |
| construccion/obras | Consumos de obra; devoluciones al cancelar; traslado de los montones de su huella | Existencias | Obras |
| produccion/procesos-y-subproductos | Conversiones (madera → leña), subproductos y residuos | Catálogo, etiquetas | Procesos: papeles y efectos de los residuos |
| mundo/suelo (borrador) | Los atributos continuos de la tierra con suelo, `mo_pct` y `ph`, con su rango; recursos con etiqueta `enmienda` (la `ceniza`) y su ficha | Atributos `mo_pct` y `ph` (mezcla por media ponderada, F1); etiqueta `enmienda` en `ceniza`; cantidad realmente aplicada de una enmienda | Suelo (rangos y fichas de enmienda); recursos (catálogo y mezcla) |
| interfaz/herramientas-de-trazado y paneles | — | Existencias por recurso y variante | Interfaz |
| partida/inicio-y-fin (fuera del MVP) | Reservas iniciales | Catálogo | Inicio y fin |

### Inventario de los borradores (sin definir)
Recursos que aparecen en los borradores. Tienen un ID propuesto, pero ni unidad ni propiedades: los definirá con este esquema el subsistema indicado. La grava, la arena y la arcilla no están: son `tierra` (regla 12). `residuos_vegetales` ya está definido (regla 12).

| ID propuesto | Recurso | Borrador | Lo definirá |
|---|---|---|---|
| `ceniza` | Lo que deja quemar leña (ya definida en la regla 12, 2026-11-27) | D33, D35 | colonos/necesidades (calor, MVP); después, procesos |
| `piedra_labrada` | Piedra trabajada | zone-system §Flujos; world-generation §Ruinas | produccion/procesos-y-subproductos |
| `chatarra`, `vidrio` | Material de ruinas | world-generation §Ruinas; D20, D21 | ruinas (fuera del MVP) |
| `metal_en_bruto`, `escoria` | Fundición | zone-system §Subproductos | procesos (con tecnología) |
| `tablas`, `serrin`, `astillas`, `virutas` | Madera procesada | zone-system §Subproductos | procesos |
| `carbon_vegetal` | Combustible | D35 | procesos |
| `paja`, `estiercol`, `compost`, `humus` | Ciclo del suelo | zone-system §Subproductos y §Ciclos | procesos, agricultura |
| `ceramica`, `fragmentos_arcilla` | Alfarería | zone-system §Subproductos | procesos |
| `leche`, `cuajada`, `queso`, `yogur` | Leche | agriculture §Productos animales | ganadería, cocina |
| `carne`, `carne_cocinada`, `carne_ahumada`, `cecina`, `conserva_en_grasa` | Carne | agriculture §Productos animales; cooking §Conservas | ganadería, cocina |
| `lana_sucia`, `lana_limpia`, `hilo_lana`, `tejido_lana`, `cuero`, `cuero_tratado` | Textil | agriculture §Productos animales; zone-system §Flujos | ganadería, procesos |
| `miel`, `cera` | Colmena | agriculture §Productos animales; cooking §Conservas | ganadería |
| `pan_seco`, `fruta_seca`, `aceitunas_salmuera`, `encurtidos` | Conservas | cooking §Conservas | cocina |
| `harina`, `aceite` | Procesado agrícola | zone-system §Flujos | procesos, cocina |
| `plantulas` | Vivero | zone-system §Ciclos | reforestación |

## Fórmulas

### F1. Mezcla de un atributo continuo
La fórmula `a_mezcla` se define como:

`a_mezcla = Σ (q_i × a_i) / Σ q_i`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| q_i | cantidad exacta | > 0 | unidad del recurso | calculado | Cantidad de cada lote que se junta |
| a_i | float | [a_min, a_max] del atributo | la del atributo | calculado | Valor del atributo en cada lote |
| a_min, a_max | float | — | la del atributo | data/ | Rango que declara el atributo |

**Rango de salida:** entre el menor y el mayor de los a_i, y por tanto dentro de [a_min, a_max]. Se aplica a una lista de uno o más lotes; con una lista vacía no hay lote y no se calcula.
**Exactitud:** un lote guarda Σ q y Σ q·a, que se suman sin error al juntar. `a_mezcla` solo se calcula al leerlo, así que Σ q·a se conserva exactamente aunque la división no dé un número exacto (→ ADR: cantidades exactas).
**Ejemplo:** 3 m³ de tierra de limo con suelo, con `mo_pct` 4, más 1 m³ con `mo_pct` 8: (3×4 + 1×8) / 4 = 5. El `ph` se mezcla igual, con la media aritmética como aproximación (decisión del usuario, 2026-11-27).

### F2. Masa de una cantidad
La fórmula `masa` se define como:

`masa = q × masa_por_unidad_kg[r]`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| q | cantidad exacta (entera si es pieza) | ≥ 0 | unidad del recurso | calculado | Cantidad |
| masa_por_unidad_kg[r] | decimal exacto (el ADR de cantidades exactas fija el tipo; sin float) | > 0; exactamente 1 si la unidad es kg (regla 2) | kg/m³, kg/l, kg/pieza o kg/kg | data/ | Masa por unidad del recurso; una sola por recurso, sin variar con sus atributos (elección del usuario, 2026-11-26) |

**Rango de salida:** ≥ 0 kg, sin cota superior: crece con la cantidad. Cuánta masa lleva un colono lo limita `logistica/transporte`.
**Nota (propuesta 8 de procesos, 2026-11-30):** la masa por unidad es decimal exacto, no float, para que la conservación por masa de un proceso con entradas de masa distinta sea exacta (`procesos-y-subproductos`, regla 3).
**Ejemplo:** 2 m³ de piedra × 2600 kg/m³ = 5200 kg. 0,15 m³ de madera (un metro de tablero de pasarela) × 600 kg/m³ = 90 kg.

### F3. Existencias
La fórmula se define como:

`E(r,v) = Σ_s q_s(r,v)` · `E_libre(r,v) = E(r,v) − R(r,v) − C(r,v)` · `E_reservable(r,v) = Σ_{s disponible} (q_s(r,v) − R_s(r,v) − C_s(r,v))` · `E_reservable(r,v,g) = E_reservable(r,v) + Σ_{s disponible} C_s(r,v,g)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| q_s(r,v) | cantidad exacta | ≥ 0 | unidad del recurso | calculado | Cantidad del recurso r, variante v, guardada en el almacenamiento s |
| R_s(r,v), R(r,v) | cantidad exacta | ≥ 0 | unidad del recurso | calculado | Reservado sobre lo guardado en s y en total. Lo reservado en tránsito no está aquí: cuenta en T (regla 8) |
| C_s(r,v), C(r,v) | cantidad exacta | ≥ 0; R_s + C_s ≤ q_s | unidad del recurso | calculado | Comprometido (regla 7) en s y en total, y C_s(r,v,g) el de un grupo g |

**Rango de salida:** 0 ≤ E_reservable(r,v) ≤ E_libre(r,v) ≤ E(r,v). Para un consumidor del grupo g, E_reservable(r,v,g) ≤ E(r,v). «Disponible» es lo que marca el dueño del almacenamiento (regla 7). Una variante sin valores fijados suma todas las variantes del recurso; una con algunos valores fijados, todas las que coinciden en ellos (regla 8).
**Ejemplo:** el acopio A tiene 10 m³ de piedra, 3 de ellos reservados, y el acopio B, que está con agua, tiene 5 m³. E = 15, E_libre = 12, E_reservable = 7. Si además 2 de los 7 libres de A están comprometidos con el lote L: E_libre = 10, E_reservable = 5 para cualquiera y 7 para L.

### F4. Conservación (invariante)
Se define como, para cada recurso r y cada variante v:

`Σ entradas(r,v) − Σ salidas(r,v) = E(r,v) + T(r,v) + O(r,v) + S(r,v) + P(r,v)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| entradas, salidas | cantidad exacta | ≥ 0 | unidad del recurso | calculado | Acumuladas desde el inicio de la partida, con su tipo (regla 6) |
| E, T, O, S | cantidad exacta | ≥ 0 | unidad del recurso | calculado | En almacenamientos, en tránsito (también lo reservado o comprometido que viaja), en obra y en montones sueltos |
| P | cantidad exacta | ≥ 0 | unidad del recurso | calculado | En proceso: consumido por un proceso cuyo ciclo no ha cerrado, o madurando |

**Cuándo se comprueba:** al final de cada fase del paso. Lo que consume un proceso es una salida al empezar el ciclo y pasa a P; al cerrar el ciclo, P baja y lo producido entra. Un ciclo se cierra en una sola operación (`procesos-y-subproductos`, regla 4). Un lote en maduración que se destruye devuelve a montones las entradas consumidas, por recurso (P baja, S sube; propuesta 8 de procesos). En el MVP ninguna cantidad cambia de variante: nunca se cambia el sustrato de un metro cúbico y el suelo viaja con su tierra (terraformación, regla 6). Si algún sistema lo necesita más adelante, tendrá que declarar cómo con los tipos de la regla 6 (segunda revisión, 2026-11-26: la frase anterior no tenía tipo de entrada ni de salida).
**Rango de salida:** la igualdad es exacta (regla 3, → ADR). Si falla, es un error. No se ajusta ningún valor para que cuadre.
**Ejemplo:** se han excavado 120 m³ de tierra de limo con suelo y se han rellenado 80. Hay 30 m³ en acopios, 4 en tránsito, 6 en un tramo en obra y 0 sueltos. 120 − 80 = 30 + 4 + 6 + 0.

## Casos límite
**Cantidades y reservas**
- **Si un consumidor pide reservar más de lo reservable (F3):** no se reserva más de lo reservable. Si se queda con una parte o no reserva nada lo decide él (terraformación reserva todo o nada).
- **Si dos consumidores reservan la misma cantidad en el mismo paso:** se atienden en el orden determinista de la regla 14. El segundo solo ve lo que dejó el primero.
- **Si se pide una variante que no hay (tierra con suelo cuando solo hay sin suelo):** para esa variante, lo reservable es 0. Si se completa con otra variante lo decide el consumidor (terraformación, regla 4).
- **Si una cantidad llega a 0:** el lote deja de existir. Un montón suelto sin nada desaparece. Un almacenamiento vacío sigue existiendo, y lo que pase con él lo decide su dueño.
- **Si llega una salida mayor que lo que hay:** se rechaza sin cambios (regla 3).
- **Si unos datos piden una fracción de un recurso que se cuenta en piezas:** es un error de los datos, que la validación rechaza al arrancar (reglas 2 y 3).

**Almacenamientos**
- **Si un almacenamiento pasa a no disponible con reservas hechas** (un acopio que queda con agua): las reservas se mantienen y su transporte espera. No se hacen reservas nuevas sobre él (terraformación, regla 5, generalizada a cualquier almacenamiento).
- **Si un almacenamiento se vacía con reservas o compromisos:** el vaciado que pide el jugador solo lleva lo libre, y lo reservado y lo comprometido se quedan (terraformación, regla 5). Cuando una obra pisa un acopio, se lleva todo, y lo reservado y lo comprometido viajan con su reserva y llegan con ella (regla 8). E_libre nunca baja de 0.
- **Si un almacenamiento deja de existir con contenido:** solo se puede retirar uno vacío y sin reservas (terraformación, regla 5). Si en el futuro algo lo destruye con contenido (por ejemplo, un edificio derribado, fuera del MVP), lo que guardaba queda como montón suelto en sus celdas y sus reservas y compromisos se cancelan, porque lo suelto no se reserva (regla 7). Nunca desaparece (pilar 3). Cómo se reparte entre sus celdas lo decidirá quien lo destruya (segunda revisión, 2026-11-26).

**Montones sueltos**
- **Si se produce un recurso en una celda que ya tiene un montón:** se junta con él, porque hay un montón por celda (regla 9). No hay tope de cantidad por celda; el aspecto sí tiene un escalón máximo (Requisitos visuales).
- **Si un montón queda en la huella de una obra que va a cambiar su celda:** antes de cambiarla, la obra lo traslada con un tramo de traslado, como trabajo de transporte, adonde fija `logistica/almacenamiento` (su regla 13; decisión del usuario, 2026-11-27): al más cercano entre la celda libre más cercana fuera de la huella y un almacenamiento con hueco (regla 9; terraformación, regla 13). Es como hace con las plantas (elección del usuario, 2026-11-26).
- **Si se prepara un acopio sobre un montón:** el acopio absorbe, si cabe, solo la tierra y la piedra del montón; nunca su madera (un lote no guarda su origen, regla 4), ni su leña ni su residuo vegetal. El resto se traslada como un montón de una huella (terraformación, regla 5), porque no hay montón en una celda con acopio (regla 9).
- **Si ese montón tiene agua encima:** su traslado es un tramo Bajo agua, con el criterio de lámina de terraformación (regla 14) sobre su celda, como el vaciado de un acopio con agua (terraformación, regla 5). Mientras dura, solo esperan los tramos que dependen de él (decisión del usuario, 2026-11-26).
- **Si un montón tiene agua encima fuera de una huella:** el mismo criterio de lámina que un acopio con agua (terraformación, reglas 5 y 14). Mientras dura, nadie lo recoge ni deja nada en él: lo que se produzca en esa celda va a la celda libre más cercana. Sigue existiendo y no se mueve (elección del usuario, 2026-11-26). Un montón en un sitio que queda bajo agua para siempre (un embalse) se queda ahí: es una consecuencia aceptada. También lo es que, mientras siga con agua, los tramos de una obra que tocan su celda esperan, también un relleno o un dique, porque su traslado va antes y está Bajo agua (terraformación, reglas 13 y 14).
- **Si un montón de una huella no tiene ninguna celda libre adonde ir:** se queda en su celda y los tramos de la obra que tocan esa celda esperan, como con un montón Bajo agua; el resto de la obra sigue. En cuanto aparece una celda libre (o `logistica/transporte` lo recoge), se traslada y esos tramos siguen (regla 9; decisión del usuario, 2026-11-26).
- **Si no queda ninguna celda libre en el mapa y la celda de origen tiene un montón con agua** (o es el centro de una pasarela sobre el cauce): lo nuevo se queda en su celda de origen, como dice la regla 9 sin excepción, y se junta con ese montón, que sigue sin recogerse mientras tenga agua. Es un caso extremo y una consecuencia aceptada (tercera revisión, 2026-11-26).
- **Si un montón está sobre un camino:** no corta el paso (regla 9; caminos, regla 8) y el camino no cambia.

**Conservación y datos**
- **Si F4 no cuadra:** es un error de la simulación. Se registra y no se corrige ningún valor para que cuadre. Los tests y el soak lo comprueban.
- **Si se demuele un muro o se retira uno sin lados** (terraformación, reglas 9 y 12): su material entra como recuperado (regla 6d) y nace en el acopio, como dice terraformación.
- **Si se borra una pasarela en obra o terminada, o se desmantela una terminada** (caminos, reglas 9, 11 y 12): su madera no se pierde. La consumida entra como recuperada; la que ya estaba en obra (O), que nunca salió, pasa a suelta sin contar como entrada; las dos quedan en el mismo montón según la regla 9 (excepción de la pasarela). La reservada que aún no había llegado vuelve como al cancelar (terraformación, regla 12). En el mundo se ve lo mismo que si toda entrara como recuperada, y F4 no la cuenta dos veces (decisión del usuario, 2026-11-26, tras la segunda revisión; ya recogido en caminos, regla 12: solo la madera ya consumida entra como recuperada, la que estaba en la obra pasa a montón sin contar como entrada).
- **Si un mod define un ID que ya existe:** la validación lo rechaza. Si un mod puede sustituir la definición de otro lo decidirá el ADR de mods (→ ADR).
- **Si un guardado cita un ID que ya no existe** (se quitó un mod): lo decide el ADR de guardado y mods, porque el guardado registra los mods y sus versiones (CLAUDE.md; → ADR).

**Economía**
- **El sumidero de la leña en el MVP** es el calor mínimo de `colonos/necesidades`, que la consume con el frío del clima y deja ceniza (decisión del usuario, 2026-11-26; ya en el mapa de sistemas; `colonos/necesidades` lo especificará). Mientras no esté especificado, la leña se acumula en almacenamientos o montones.
- **El circuito de la madera y la leña en el MVP** (decisión del usuario, 2026-11-26, tras la segunda revisión). Lo que dejan las plantas y las pasarelas nace como montón, que no se reserva, y el acopio no lo admite. Para que la leña llegue al calor y la madera a las pasarelas, `logistica/almacenamiento` guarda en el MVP madera, leña y residuo vegetal: es una dependencia del circuito, no del catálogo, que sigue siendo Base. `logistica/transporte` lleva los montones a ese almacenamiento (regla 9) y desde allí se reservan (regla 8).
- **Rebrote** (decisión del usuario, 2026-11-26, tras la segunda revisión). Sin crecimiento ni rebrote de la vegetación, la leña sería una cantidad fija y el calor un temporizador. Se exige en el MVP que la vegetación crezca o rebrote (`ecologia/vegetacion` y el mapa de sistemas; pilar 3: los recursos naturales se regeneran cuando corresponde).
- **Leña para el primer invierno** (decisión del usuario, 2026-11-26, tras la segunda revisión): la generación del mapa garantiza también que la leña de las plantas de arranque sume al menos `lena_arranque_min_m3`, como ya hace con la madera (`madera_arranque_min_m3`): ya en `mundo/generacion-del-mapa` (regla 8, V21), con valor provisional hasta que el calor mínimo de `colonos/necesidades` fije cuánta pide el primer invierno.
- **El residuo vegetal y la ceniza no tienen sumidero en el MVP** (segunda revisión, 2026-11-26): se acumulan a la vista hasta que exista el compost (procesos), coherente con D33: no se borran. Excepción (decisión del usuario, 2026-11-27): el residuo vegetal que queda en un montón se pudre y vuelve al suelo (regla 9), así que no se borra: se transforma en materia orgánica del suelo. `logistica/almacenamiento` dirá dónde se guardan; `colonos/necesidades` fija cuánta ceniza deja cada m³ de leña; el soak sigue E y S por recurso para ver cuánto crecen.
- **Fuentes y sumideros del MVP** (resumen de la regla 12 y de esta sección; los ritmos los fijarán vegetación y necesidades):

  | Recurso | Entra por | Sale por | Balance |
  |---|---|---|---|
  | `tierra` | Excavar | Rellenar y elevar | Exacto (terraformación) |
  | `piedra` | Picar roca; muros recuperados | Muros de piedra | Lo pide la obra |
  | `madera` | Plantas taladas o retiradas; muros y pasarelas recuperados | Muros y pasarelas; trocear a leña (irreversible) | Lo pide la obra |
  | `lena` | Plantas taladas o retiradas, con rebrote; trocear madera | Calor mínimo | Depende del rebrote y del frío |
  | `residuos_vegetales` | Plantas taladas o retiradas | En un montón, su pudrición (vegetación); en un almacenamiento, ninguno | En un almacenamiento crece siempre |
  | `ceniza` (la define necesidades) | Calor mínimo | Ninguno | Crece siempre |
  | `comida` (la define necesidades) | `agricultura/cultivos` (grano; la semilla es `comida`) y `produccion/recoleccion`; existencias iniciales | Necesidad de comida | Lo pide el hambre; sin fuente que produzca, se acaba (necesidades, pregunta 13) |
- **Si se trocea toda la madera:** no se puede deshacer (regla 10). Para construir otra vez hace falta talar, y esa tensión con el bosque es la que se busca (D35).
- **Retirar en vez de talar:** retirar plantas con una obra da lo mismo que talarlas (regla 10). Para que encargar una obra mínima sobre un soto, o trazarla y cancelarla, no sea una tala barata, el trabajo por planta es **un solo parámetro**, `horas_retirar_planta`, que comparten la retirada de `mundo/terraformacion` y la tala de `produccion/recoleccion` (decisión del usuario, 2026-11-26, tras la segunda revisión; ya en terraformación, regla 13 y Parámetros; recolección lo usará cuando tenga especificación).
- **Estrategias degeneradas:** mover recursos entre almacenamientos no crea nada y cuesta trabajo y transporte. Mezclar no sube el total de un atributo continuo (F1 conserva Σ q·a). Trocear madera es irreversible. Recuperar una construcción no da más de lo que costó. Que una conversión no cree masa lo decide `produccion/procesos-y-subproductos`.

## Dependencias

**Recursos y materiales depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| partida/tiempo (aprobada) | Débil | Orden de los comandos y fases del paso, en los que caen las entradas, las salidas y las reservas (regla 14). Día de juego, para el deterioro cuando exista | — |
| agua/hidrologia (aprobada) | Débil | Lámina de agua por celda, para el criterio de lámina de los montones (Casos límite) | — |
| mundo/generacion-del-mapa (aprobada) | Débil (datos compartidos) | Catálogo de sustratos y su `tipo`, del que salen los valores de `sustrato` de la tierra y qué excavación es piedra (reglas 2, 4 y 12) | — |
| mundo/terraformacion (aprobada) | Débil (criterios compartidos) | Criterio de lámina (su regla 14, `histeresis_bajo_agua_m`) para los montones con agua, y criterio del acopio automático (su regla 5) para la celda libre (regla 9) | — |

Por lo demás no depende de nada: es Base (mapa de sistemas). Las dos dependencias de datos y criterios compartidos no cambian su capa: recursos cita esos datos y criterios en vez de copiarlos (tercera revisión, 2026-11-26). Las reglas que tocan almacenamientos, transporte y obras definen qué necesita recursos de ellos, pero el catálogo y la conservación funcionan sin ellos. En validación, las existencias iniciales las fija el escenario (regla 6c).

El **circuito** de la madera y la leña del MVP (de la planta al calor y a las pasarelas) sí depende de `logistica/almacenamiento`, que en el MVP guarda madera, leña y residuo vegetal, y de `logistica/transporte`, que lleva los montones hasta allí (Casos límite, Economía; decisión del usuario, 2026-11-26, tras la segunda revisión). Es una dependencia del circuito, no del catálogo.

**Dependen de recursos y materiales:**

| Sistema | Tipo | Qué usa | Estado | ¿Lo lista? |
|---|---|---|---|---|
| mundo/terraformacion | Fuerte | IDs `tierra`, `piedra`, `madera`; atributos de la tierra; existencias, reservas y compromisos; acopios como almacenamientos | Aprobada | Sí (propagado el 2026-11-26): madera, leña y residuo vegetal por planta retirada (su regla 13); el acopio solo guarda materiales de obra y lo que dejan las plantas va fuera de la huella (sus reglas 5 y 13); tramo de traslado de los montones de la huella, Bajo agua con agua encima (reglas 13 y 14); acopio sobre un montón (regla 5). También propagado ya (comprobación de recursos-rev4, 2026-11-26): los tramos que tocan la celda de un montón sin celda libre esperan (su regla 13), la madera de una pasarela borrada en obra no entra como recuperada (su regla 11), el acopio admite la madera de cualquier obra cancelada y el agua visible de la celda libre (su regla 5). **Falta propagar:** que lo que deja una planta retirada nace en tránsito y la obra lo lleva con su tramo de traslado, con coste de transporte (su regla 13 dice aún «directamente como montón suelto»; decisión 6 de la tercera revisión) |
| logistica/caminos | Débil | ID `madera`; existencias; entrada recuperada, dónde nace y celda libre (reglas 6d y 9) | Aprobada | Sí (propagado el 2026-11-26): la madera de una pasarela borrada o desmantelada vuelve como recuperada y nace entera en la celda libre más cercana a su centro (sus reglas 11 y 12); solo la ya consumida entra como recuperada y la que estaba en la obra pasa a montón sin contar como entrada (su regla 12; propagado en modo admin, 2026-11-26) |
| mundo/generacion-del-mapa | Débil | Unidad de la madera (m³); la leña no es madera; catálogo de sustratos con su propiedad `tipo` (`tierra` o `roca`); leña de arranque | Aprobada | Sí (propagado el 2026-11-26): madera, leña y residuo vegetal por planta en la lista de especies; xerófilas con 0 de madera y residuo vegetal > 0, que una obra puede retirar (su regla 8); `tipo` de cada sustrato (su regla 6); `lena_arranque_min_m3` (su regla 8, V21) |
| partida/tiempo | Débil | Orden de los comandos y fases del paso (regla 14); día de juego, para el deterioro cuando exista | Aprobada | Sí (propagado en modo admin, 2026-11-26) |
| agua/hidrologia | Débil | Nada: lee recursos solo para saber que un montón no cambia el agua | Aprobada | Sí (propagado el 2026-11-26: su caso límite de acopios y montones) |
| interfaz/herramientas-de-trazado | Débil | Existencias, para el resumen del plano | Aprobada | Sí (propagado el 2026-11-26) |
| colonos/necesidades | Fuerte en el MVP | Consumo de leña por el calor mínimo, ceniza (la define, con cuánta deja cada m³ de leña); comida y ceniza, que define (regla 12) | Borrador (`colonos/necesidades`), que lista a recursos | Sí. El mapa ya recoge el calor mínimo y su dependencia de `mundo/clima` (decisión del usuario, 2026-11-26) |
| ecologia/vegetacion | Fuerte | IDs `madera`, `lena` y `residuos_vegetales`; cantidades por planta. Requisito del MVP: la vegetación crece o rebrota (Economía; decisión del usuario del 2026-11-26) | Sin especificación | Tendrá que listarlo |
| produccion/recoleccion | Fuerte | IDs de lo que se tala, se pica o se cosecha; la grava, la arena y la arcilla son `tierra` (regla 12); mismo rendimiento y el mismo parámetro de trabajo por planta que retirar (regla 10) | Sin especificación | Ídem |
| logistica/almacenamiento, produccion/zonas | Fuerte | Catálogo, unidad, masa, existencias, disponibilidad, deterioro. Requisito del MVP: guardar madera, leña y residuo vegetal (Economía; decisión del usuario del 2026-11-26) | `logistica/almacenamiento/especificacion.md` (aprobada); `produccion/zonas/especificacion.md` (borrador) | Ídem |
| logistica/transporte | Fuerte | Masa (F2), estados en tránsito y suelto, recogida de montones | Sin especificación | Ídem |
| construccion/obras | Fuerte | Reservas, consumos, devoluciones y recuperaciones; traslado de montones de su huella | `construccion/obras/especificacion.md` (borrador) | Ídem |
| produccion/procesos-y-subproductos | Fuerte | Catálogo y esquema; conversión de madera en leña (y que la leña nunca dé madera); papeles de subproducto y residuo; efectos de los montones de residuos (D33); destino del residuo vegetal (compost) | Sin especificación | Ídem |
| mundo/suelo (borrador) | Débil | Atributos continuos `mo_pct` y `ph` de la tierra con suelo; etiqueta `enmienda` en `ceniza` | Especificada en borrador | Propagado en modo admin (2026-11-27) |
| partida/inicio-y-fin, colonos/nutricion, produccion/herramientas, progresion/tecnologias, produccion/cocina, agricultura/ganaderia | Fuerte para su contenido | Esquema del catálogo, para definir sus recursos (inventario) | Sin especificación | Ídem |
| partida/opciones-y-mods, guardado | Débil | IDs estables; recursos añadidos por mods | Sin especificación | Ídem |

## Parámetros (van a data/)

Masas en volumen real, sin esponjamiento (regla 3). Son valores de carga para el transporte, no densidades físicas: suelo e hidrología no las usan para porosidad ni retención, que van por sustrato. Tierra: densidad típica de un suelo en su sitio (1300–1900 según sustrato y compactación), una sola por recurso. Piedra: roca maciza (caliza unos 2500, granito unos 2700). Madera y leña: madera de ribera (chopo, sauce), unos 450–550 seca al aire y unos 800 verde; valor intermedio mientras no se simule el secado. Residuo vegetal: biomasa verde y menuda medida en volumen sólido, como la madera; la biomasa verde ronda 700–1000 kg/m³ (estimación de la segunda revisión, sin fuente; decisión del usuario, 2026-11-26: se mantiene el volumen sólido y se sube la masa). Las masas son físicas: la palanca de balance del acarreo es la capacidad de carga de `logistica/transporte`, no la masa (segunda revisión, 2026-11-26). Los rangos seguros se ciñen a los rangos físicos de este mismo texto (decisión del usuario, 2026-11-26, tras la tercera revisión): tierra 1300–1900; piedra 2500–2700; madera y leña 450–800; residuo vegetal 700–1000.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `masa_por_unidad_kg` de `tierra` (kg/m³) | 1600 | 1300–1900 | Mover tierra es lentísimo; terraformar, inviable | Acarrear tierra sale casi gratis; contra «lenta y costosa» | F2; capacidad de carga de `logistica/transporte`; F3 de terraformación |
| `masa_por_unidad_kg` de `piedra` (kg/m³) | 2600 | 2500–2700 | Los muros de piedra lejos del afloramiento no se hacen | La distancia al afloramiento no importa (contra `distancia_afloramiento_inicio_max_m` de generación) | F2; transporte |
| `masa_por_unidad_kg` de `madera` (kg/m³) | 600 | 450–800 | Pasarelas lejanas carísimas de acarrear | Acarrear madera es trivial | F2; transporte |
| `masa_por_unidad_kg` de `lena` (kg/m³) | 600 | 450–800 | La leña lejana no compensa: se tala junto al campamento | Talar lejos sale gratis; la presión sobre el bosque cercano desaparece | F2; transporte; D35 |
| `masa_por_unidad_kg` de `residuos_vegetales` (kg/m³) | 800 (provisional, dentro de 700–1000) | 700–1000 | Retirar matorral lejos de un almacén deja montones por todas partes | Recoger el residuo no cuesta nada | F2; transporte |
| `masa_por_unidad_kg` de `ceniza` (kg/m³) | 600 (provisional hasta el soak; decisión del usuario, 2026-11-27) | 400–900 | Transportar ceniza pesa demasiado | Acarrear ceniza sale gratis | F2; transporte |
| `masa_por_unidad_kg` de `serrin` (kg/m³) | 600 (provisional; cambio admin 2026-11-30) | 450–800 | Acarrear serrín pesa demasiado | Acarrear serrín sale gratis | F2; transporte; F1 de procesos |
| `masa_por_unidad_kg` de `compost` (kg/m³) | 800 (provisional; cambio admin 2026-11-30) | 600–1000 | Acarrear compost pesa demasiado | Acarrear compost sale gratis | F2; transporte; F1 de procesos |
| `escalones_monton_m3` (escalones de tamaño del aspecto de un montón de recursos en m³) | 1, 10 | cada escalón 0,1–100, crecientes | Todos los montones se ven pequeños | Todos se ven grandes; no se lee cuánto hay | Requisitos visuales |

**Sin umbral mínimo de montón** (decisión del usuario, 2026-11-27: «cualquier cosa, por mínima que sea, ya forma montón, para que el jugador siempre tenga feedback visual de lo que ocurre»). Para todos los recursos, cualquier cantidad > 0 suelta forma un montón visible. Los escalones solo gradúan su tamaño (el pequeño empieza en cualquier cantidad > 0), nunca deciden si hay montón. Un recurso que se mida en kg, l o piezas declarará sus propios escalones de tamaño en su unidad al definirse; los cinco recursos originales van en m³. `comida` (kg) y la ceniza (m³) declararán los suyos al definirse; hasta entonces, el escalón pequeño.

**Contenido en `data/` (sin rango de balance):** la definición de los recursos del MVP (regla 12, incluidos `comida` y `ceniza`: ID, nombre, unidad, etiquetas, atributos discretos y sus valores; `masa_por_unidad_kg` como decimal exacto, con 1 si la unidad es kg), la lista de etiquetas de uso (construcción, combustible, relleno, `alimento`, `enmienda` y `compostable`) y la lista de formas de devolución al mundo (`terreno` y `atmosfera`). El rango `a_min`–`a_max` de cada atributo continuo lo pondrá quien lo defina (`mundo/suelo`).

**Parámetros de otras especificaciones que se enlazan y no se duplican:** `material_muro_por_m2`, `capacidad_acopio_m3` y `horas_retirar_planta` (terraformación), `madera_tablero_m3_por_m` y `madera_pilares_m3_por_m2` (caminos), `madera_arranque_min_m3` y `lena_arranque_min_m3` (generación), `profundidad_visible_min_m` (hidrología) e `histeresis_bajo_agua_m` (terraformación), que forman el criterio de lámina de terraformación, y la madera, la leña y el residuo vegetal por planta (lista de especies, `ecologia/vegetacion`).

**Para el modder:** puede añadir recursos, etiquetas, formas de devolución y atributos, y ajustar las masas. Las unidades son un conjunto cerrado: un mod no crea unidades nuevas.

## Requisitos visuales y sonoros
- **Montones sueltos (regla 9).** Se ven en su celda y se lee qué contienen y aproximadamente cuánto, sin abrir ningún panel (principio transversal). Mientras se use greybox:
  - madera, troncos;
  - leña, haz de ramas;
  - residuo vegetal, ramaje verde y pardo, sin forma de haz;
  - piedra, bloques grises;
  - tierra, un cono del color de su sustrato, el mismo que usa el terreno para ese sustrato.

  **No hay cantidad mínima para que exista un montón**: cualquier cantidad > 0 se ve (decisión del usuario, 2026-11-27). El tamaño crece con la cantidad por escalones, no de forma continua: tres tamaños, con los escalones de `escalones_monton_m3`; el último es el máximo. Una cantidad igual a un escalón ya tiene el tamaño siguiente: con 1 y 10, menos de 1 m³ es el pequeño, de 1 a menos de 10 el mediano, y 10 o más el grande (segunda revisión, 2026-11-26). Si un montón tiene varios recursos, o tierra de varios sustratos, se ve una pila por recurso y, en la tierra, por sustrato.
- **Almacenamientos.** Es un requisito para `logistica/almacenamiento` y `mundo/terraformacion` (acopios). El contenido de un almacenamiento se ve en proporción a lo que guarda, por recurso. La pila de leña que baja en invierno (Fantasía) tiene que leerse desde la cámara normal.
- **Datos que necesita la vista:** por montón y por almacenamiento, la lista de (recurso, variante, cantidad). Por recurso, su aspecto, que se declara en `data/` como referencia a un recurso visual. Un mod de recursos puede dar el suyo (→ ADR: cómo se enlazan los datos con los recursos visuales).
- **Presupuesto.** Al despejar un soto pueden quedar cientos de montones, y tienen que verse sin caída de rendimiento. La técnica y la cifra máxima se fijan con el presupuesto de render (→ ADR).
- **Sonido:** no tiene sonidos propios. El de cargar, soltar o apilar es de transporte y de obras.

## Requisitos de interfaz
- **Existencias de la colonia** (regla 7, F3). Por recurso, y desplegadas por variante:
  - el total, lo libre, lo reservado y lo comprometido;
  - lo que está en almacenamientos no disponibles (con agua), señalado con texto y no solo con color;
  - en una línea aparte, informativa, lo que hay en montones sueltos (S), que no cuenta ni se reserva. Así el jugador no cree perdido lo que está en un montón.

  Las variantes de la tierra se nombran con texto, como «limo, con suelo».
- **Ficha de un montón suelto:** qué contiene y cuánto. Si tiene agua encima, se indica que no se puede recoger.
- **Resumen del plano** (`interfaz/herramientas-de-trazado`, regla 5). Usa lo reservable (F3) de cada recurso que pide el plano. Ese resumen y su aviso de «falta» no bloquean, ya existen y no se tocan.
- **Sin avisos propios.** La falta de material es estado de la obra («esperando material»: terraformación, regla 15), y un montón suelto no es crítico. Los efectos de los residuos los avisará quien los defina (procesos).
- **Unidades visibles:** m³ con un decimal, kg, l, y piezas enteras. Cómo se redondea y qué se muestra cuando las partes redondeadas no suman el total lo fija el ux-designer.

📌 Interfaz: el ux-designer debe especificar el panel de existencias y la ficha del montón en `docs/10-sistemas/interfaz/` antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| mundo/terraformacion | Regla 2 (modo de validación); regla 4 (balance exacto, tierra y piedra comprometidas, reserva todo o nada, con suelo o sin él); regla 5 (acopios, con agua, vaciado del jugador y del acopio pisado, acopio automático); regla 6 (el suelo viaja con su tierra); regla 7 (la roca sale como piedra); regla 9 (demoler muros); regla 12 (devolución al cancelar, muro sin lados); regla 13 (plantas retiradas, `horas_retirar_planta`, traslado de los montones de la huella); reglas 14 y 15 (criterio de lámina, esperando material) | Reglas 3, 6–10, 12; Estados; F4; Casos límite |
| logistica/caminos | Regla 8 (un montón suelto no corta el paso); F5 y regla 9 (madera de las pasarelas, `madera_tablero_m3_por_m`, `madera_pilares_m3_por_m2`; la pasarela se construye de una vez); reglas 11 y 12 (madera de una pasarela desmantelada o borrada, y dónde nace) | Reglas 6, 9, 12; Casos límite; Parámetros |
| mundo/generacion-del-mapa | Regla 6 (catálogo de sustratos y su `tipo`); regla 8 y V21 (madera de arranque en m³, la leña no cuenta; leña de arranque; xerófilas sin madera); `madera_arranque_min_m3`, `lena_arranque_min_m3`, `distancia_afloramiento_inicio_max_m` | Reglas 2, 4, 10, 12; Economía; Parámetros |
| agua/hidrologia | Lámina de agua por celda | Casos límite (montones) |
| interfaz/herramientas-de-trazado | Regla 5 (resumen del plano frente a lo que hay) | Requisitos de interfaz |
| partida/tiempo | Orden de los comandos y fases del paso | Regla 14; Casos límite |

## Pendiente de arquitectura (→ ADR)
- **Traspasos indivisibles** (regla 14). Quién guarda el estado de cada sitio (almacenamiento, tránsito, obra, montón) y cómo se aplica cada traspaso como una sola operación en la fase 1 del paso siguiente.
- **Cantidades exactas.** Cómo se representan las cantidades para que sumar y restar no acumulen error y F4 cuadre exactamente; F1 guarda Σ q y Σ q·a (F1). Ya lo pide terraformación (regla 4). Cuando existan, también: cómo se redondea la cantidad del destino de un deterioro (q × masa del original / masa del destino, regla 11) y cómo se reparte Σ q·a al partir un lote con atributos continuos, de modo que cada parte conserve el valor medio y la suma se conserve exactamente (tercera revisión, 2026-11-26; fuera del MVP).
- **Cadencia del deterioro.** En qué proceso de `partida/tiempo` avanza el deterioro (por día de juego, regla 14) y cómo llega como comando si el sitio es de otro sistema (fuera del MVP).
- **Formato y validación del catálogo.** El formato de los IDs (ASCII, sin tildes: `lena`), el esquema de `data/` y cómo se convierte en estructuras tipadas al arrancar (regla 2).
- **Registro de dueños.** Cómo se declara qué sistema es dueño de cada tipo de entrada y salida para cada recurso, también para los mods (regla 6).
- **Mods.** Si un mod puede sustituir la definición de un recurso de otro y qué pasa con un guardado que cita un ID que ya no existe (Casos límite).
- **Registro de entradas y salidas.** Cómo se lleva la cuenta de F4 por recurso, variante y tipo para los tests y el soak sin coste en partida.
- **Recursos visuales.** Cómo enlaza un recurso de `data/` con su aspecto (icono, pila), la técnica para dibujar cientos de montones y su presupuesto.

## Preguntas abiertas
De la segunda revisión (2026-11-26, `revisiones.md`). El usuario eligió la opción recomendada en las diez decisiones (aplicadas en la sesión aplicar-rev2):
1. ~~Traspasos y fases~~. **Resuelta (usuario, 2026-11-26):** cada traspaso es una sola operación indivisible, aplicada en la fase 1 en el orden de tiempo; quién guarda el estado, ADR (regla 14).
2. ~~Madera en obra de una pasarela borrada~~. **Resuelta (usuario, 2026-11-26):** pasa a montón sin contar como entrada; solo la consumida se recupera (Estados, regla 6d, regla 9, Casos límite). Ya recogido en caminos, regla 12 (modo admin).
3. ~~Cómo llegan la madera y la leña a sus consumidores en el MVP~~. **Resuelta (usuario, 2026-11-26):** `logistica/almacenamiento` guarda en el MVP madera, leña y residuo vegetal, como dependencia del circuito (Economía, Dependencias).
- Además: rebrote exigido en el MVP; un solo parámetro de trabajo por planta; `lena_arranque_min_m3` en generación; volumen sólido y masa del residuo vegetal subida a 800; propiedad `tipo` (`tierra` o `roca`) por sustrato; búsqueda de celda libre sin límite y, si no hay, la celda de origen; el destino de un deterioro nace libre en el mismo sitio, con sus valores fijados y sin piezas.

Abierta tras aplicar las decisiones:
4. ~~Montón sin celda libre en la huella de una obra~~. **Resuelta (usuario, 2026-11-26):** el montón se queda en su celda de origen y los tramos de la obra que tocan esa celda esperan, como con un montón Bajo agua (regla 9, Casos límite). CA-32b.

De la tercera revisión (2026-11-26, `revisiones.md`), sin decidir:
5. **Resuelta (usuario, 2026-11-26).** Agua visible en la celda libre (regla 9): opción (a), la lámina del paso ≥ `profundidad_visible_min_m`; una celda con un montón con agua nunca es libre; se propone la misma aclaración a la regla 5 de terraformación.
6. **Resuelta (usuario, 2026-11-26).** Celdas bajo el tablero de una pasarela borrada (regla 9): opción (a), la celda libre se busca después de borrar la pasarela y esas celdas valen si no tienen agua; es la lectura literal de caminos.
7. **Resuelta (usuario, 2026-11-26).** Excedente y tierra comprometida que van a un acopio lejano (regla 9): opción (a), una cuarta manera de nacer, «en tránsito hacia el almacenamiento que declare su dueño».

Decisiones 4 a 11 de la tercera revisión (usuario, 2026-11-26, la recomendada en todas; no eran preguntas de la especificación): (4) borrar una pasarela suma el trabajo de desmantelar; (5) el residuo vegetal, con prioridad o filtro por recurso como requisito de `logistica/almacenamiento`; (6) lo de una planta retirada nace en tránsito y la obra lo lleva; (7) el acopio admite la madera de cualquier obra cancelada (propuesta a terraformación); (8) CA-26j comprueba que la colonia inicial sostiene un ritmo de tala; (9) el factor de apilado es de `logistica/almacenamiento`; (10) rangos de las masas ceñidos a los físicos del texto; (11) el destino de un deterioro en tránsito lo decide `logistica/transporte`. Ninguna pregunta abierta.

Decisiones del usuario del 2026-11-26:
- alcance (esquema + MVP + inventario);
- enfoque doble;
- fantasía A + B;
- leña y madera, dos recursos, con troceado en un solo sentido y solo la leña se quema;
- unidad por recurso, con m³ de volumen real;
- existencias = lo almacenado;
- variantes por atributos discretos y continuos;
- etiquetas de uso;
- deterioro opcional, sin deterioro en el MVP (superado el 2026-12-30: los alimentos se deterioran);
- masa por unidad, una por recurso;
- montón suelto en su sitio, que no corta el paso, que traslada la obra y que no se recoge con agua;
- grava, arena y arcilla = `tierra`.

Decisiones de la primera revisión (2026-11-26, `revisiones.md`):
- el sumidero de la leña en el MVP es un calor mínimo en `colonos/necesidades` (propuesta para el mapa);
- lo que una planta da sin madera es residuo vegetal, quinto recurso del MVP;
- la madera de una pasarela borrada vuelve como recuperada (propuesta para caminos);
- un montón con agua en la huella de una obra se traslada como un tramo Bajo agua, y lo que dejan las plantas retiradas por una obra sale fuera de la huella.

### Cambio admin 2026-12-30: preguntas abiertas
- `[PREGUNTA: aplicada la recomendada — en tránsito y en obra la comida se estropea como al aire libre, y el residuo sigue en la misma carga (regla 11); `logistica/transporte` decide adónde va]` La regla 11 dejaba el deterioro en tránsito fuera del MVP.
- `[PREGUNTA: aplicada la recomendada — el secadero llega con una especificación mínima de `produccion/cocina`]` Proceso `dry_prickly_pear`: 1 kg de tuna fresca da 0,2 kg de seca y 0,8 kg de agua al aire, 0,10 h de referencia por kg fresco y 6 días naturales (todo supuesto). Hasta que exista, `dried_prickly_pear` no tiene origen.
