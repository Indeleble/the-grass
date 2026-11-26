---
titulo: Avisos
sistema: interfaz/avisos
estado: borrador
fecha: 2026-11-26
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md
---

# Avisos

## Resumen

Los avisos de la colonia: lo que los sistemas de la simulación dicen al jugador cuando algo **ya pasa** (un camino cortado por el agua, colonos atrapados en una isla, una obra parada). Esta especificación fija el catálogo de avisos (quién los emite, cuáles son críticos, qué datos llevan y adónde llevan la vista), su ciclo de vida (aparece, se agrupa, se visita, se descarta, se resuelve solo), la lista y el historial, las marcas de estado que dibuja en el mundo (isla, «atrapado», «nadie llega») y el contrato con la pausa automática de `partida/tiempo`. No decide cuándo pasa un estado: eso es del sistema que lo emite. Un aviso nunca es el único sitio donde se ve un estado crítico: el mundo lo muestra antes, y el aviso lleva la vista allí.

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP (críticos)` · Depende de: `partida/tiempo, interfaz/camara-y-controles, logistica/caminos, mundo/terraformacion, agua/hidrologia (emisores); débil: interfaz/ciclo-de-luz, partida/opciones-y-mods, partida/guardado` · Pilares: `Principio transversal. El estado del mundo se ve en el mundo; Pilar 2. Condiciones, no órdenes; Pilar 5. Una comunidad de generaciones`

## Origen en la descripción

- §2, Transversal: «el estado del mundo se ve en el mundo, antes que en un panel». Los pilares lo hacen absoluto para los estados críticos: ningún estado crítico existe solo en un panel (`pilares.md`, principio transversal).
- §3, Estacional: «Crecidas, sequías y desbordes forman parte del año (D12)». El aviso llega cuando el agua ya ha cortado o inundado algo, no antes.
- §4, Medicina y salud: «Riesgo ambiental, enfermedad y accidentes son las amenazas del juego». Son los avisos futuros de salud y ciclo de vida (mapa de sistemas, fila 44).
- §6 y §9: «El jugador no microgestiona colonos individuales»; D31: «toda actividad autónoma […] nunca exige la atención del jugador». Un aviso informa; no pide una decisión ni obliga a vaciar una bandeja.
- §5, Tiempo: «Hay pausa y tres velocidades». La pausa automática por aviso crítico es de `partida/tiempo` (regla 9); qué es crítico lo decide esta especificación.
- Criterios del usuario del 2026-11-25 (`propuesta-pilares-2026-11-25.md`): se avisa del estado, no de la predicción; las marcas de trabajo son de la obra, no del mundo; el agua no es una entidad; el juego valida la física, no el estado del agua.

El README del subsistema añade «escasez, enfermedad, muertes, crecidas, roturas». En esta versión solo hay emisores especificados para el bloque fundacional (caminos, terraformación, hidrología) y para tiempo; los demás entran en el catálogo cuando se especifique su sistema (regla 3).

## Visión general

Un aviso es un mensaje de la colonia sobre un **estado actual** del mundo o sobre un **suceso** que acaba de ocurrir (una orden rechazada, un camino partido). Lo emite un sistema (caminos, terraformación, hidrología, tiempo y, más adelante, colonos, salud, construcción y los mods). Esta especificación decide cómo se presenta: si es crítico (y entonces puede pausar el juego, con la mecánica de `partida/tiempo`), cómo se agrupa, cuánto tiempo sigue en la lista, qué marca lleva en el mundo y adónde lleva la vista.

El jugador lo usa de forma pasiva y activa a la vez. Pasiva: los avisos llegan solos y se van solos cuando el estado se resuelve; nunca hay que despacharlos. Activa: con Tab (o un clic en la lista) la cámara vuela al sitio del aviso, y desde allí el jugador ve el problema en el mundo y decide si hace algo (trazar otro camino, cancelar una obra) o lo deja estar.

Sin avisos, un jugador a 50x no se enteraría de que cuatro colonos han quedado atrapados en una plataforma, ni de que la crecida de primavera ha cortado el único camino hacia el campo. Con avisos que predicen, o que viven solo en un panel, el juego dejaría de mostrarse en el mundo y pasaría a jugarse en una bandeja de entrada. Este subsistema está entre esos dos extremos.

Qué **no** es de esta especificación:
- **Los avisos del plano** (`interfaz/herramientas-de-trazado`, reglas 3 a 5): lo que el resumen del plano dice antes de confirmar, también el efecto seguro del plan (la pasarela que se perderá, el agua que entrará con la apertura, «intransitable ahora», el acopio que cortará un camino). Se quedan solo en el plano de la herramienta y no dan aviso de la colonia, ni antes ni cuando la obra los ejecuta (decisión del usuario, 2026-11-26; Preguntas abiertas, 9). Cuando pasan, los cubren los avisos de estado del catálogo si los hay (el camino partido, la isla, el sitio Inundado).
- **Cuándo pasa un estado** ni su histéresis física (la de Cortado, la del agua de un sitio): es del emisor.
- **La mecánica de la pausa automática**, su enfriamiento por aviso y la guarda contra el reflejo: son de `partida/tiempo`, regla 9, y aquí solo se citan.
- **Las marcas de obra** (en cola, confirmado sin empezar, obra parada, bloqueado, Cerrando, reemplazo, hueco de un Partido, nodo suelto): son de herramientas, caminos y terraformación.
- **Las fichas** de cada objeto: el aviso enlaza a ellas, no las define.

## Fantasía del jugador

El jugador mira el valle, no una bandeja de mensajes. Cuando algo serio pasa, el juego se detiene un instante, le lleva la mirada al sitio y le deja verlo: el agua que ha subido sobre el camino del arroyo, los cuatro colonos parados en la plataforma con el contorno de la isla a su alrededor. El aviso no le dice qué hacer ni le reprocha nada; le dice «esto ha pasado, aquí». Lo demás (una obra que espera a que baje el agua, un camino que una excavación ha partido) se anota sin interrumpir y desaparece solo cuando deja de ser verdad.

Momento de juego que sirve de prueba (P): primera primavera a 5x. La crecida cubre el camino que cruza el arroyo y une el campamento con la ladera donde trabajan tres colonos. El juego pausa, el indicador dice «Pausa automática: camino cortado por el agua, 3 colonos aislados». Ctrl+Tab lleva la vista al tramo: la señal de Cortado y el agua turbia por encima; al otro lado, la ladera donde trabajan los tres colonos. La señal de Cortado basta: esos colonos no llevan icono ni contorno (regla 14). El jugador decide esperar a que baje el agua o trazar una pasarela más arriba. Reanuda. Dos días después el agua baja; el aviso pasa a «resuelto» en la lista y desaparece al rato sin que nadie lo toque.

Pilares: el principio transversal (el mundo muestra, el aviso confirma y lleva la vista), el pilar 2 (el jugador responde creando condiciones, no despachando mensajes) y el pilar 5 (los atrapados son personas concretas que se ven en el mundo). Enfoque elegido por esta sesión sin consulta, marcado (P): el usuario puede cambiarlo.

## Diseño detallado

### Reglas

**A. Qué es un aviso**

1. **Aviso de la colonia.** Un aviso dice algo que ya pasa o que acaba de pasar, nunca lo que podría pasar (criterio del usuario, 2026-11-25). Hay dos clases:
   - **de estado**: vale mientras dura un estado del mundo (un tramo cortado por el agua, una isla, una obra parada). El emisor publica su aparición y su fin;
   - **de suceso**: un hecho puntual sin estado que dure (una orden rechazada, un camino partido). El emisor solo publica su aparición.
   Ningún sistema emite avisos de una masa de agua como objeto (charca, lago o río con nombre, «a punto de secarse», «se ha secado», «lago desbordado»): el agua no es una entidad (`agua/hidrologia`, regla 6). Sí hay avisos del estado de los sitios (Inundado). Un cauce cortado no se avisa nunca: el cauce no es una entidad sino la consecuencia de la orografía y el agua, y cortarlo puede ser intencionado (una presa) o normal (el agua que se acumula al principio de la partida) (decisión del usuario, 2026-11-26; Preguntas abiertas, 4). Se ve en el mundo, con el lecho a la vista (hidrología).
2. **Gravedad.** Cada tipo de aviso es **crítico** o **informativo**; la gravedad es del tipo, no de cada aviso, salvo las variantes de la regla 6 que dependen de un dato del propio aviso (por ejemplo, un camino cortado que aísla colonos).
   - **Gravedad fijada** (decisiones del usuario, 2026-11-26, revisión de diseño). La gravedad de una variante se fija cuando el aviso aparece o escala, y no baja después: si la condición crítica deja de cumplirse sin que termine el estado (la inundación ya no cubre nada de la colonia, los colonos dejan de estar aislados), el aviso sigue siendo crítico (no se reavisa ni pausa de nuevo), su texto lo dice («ya no cubre nada de la colonia», «ya no aísla a nadie») y en la lista se ordena como informativo (regla 11). Si después vuelve a cumplir su condición crítica, vuelve a ordenarse como crítico, sin anuncio, sin entregarse a tiempo y sin volver a «nuevo» (decisión del usuario, 2026-11-26, tras la segunda revisión).
   - **Escalada.** Un aviso informativo de una variante que pasa a cumplir la condición crítica **escala**: es el mismo aviso, con la misma identidad, que sube a crítico; se anuncia como crítico nuevo, vuelve a la lista como «nuevo» si se había descartado y se entrega a tiempo como una aparición crítica (regla 21). Solo escalan los tipos que lo declaran en la regla 13 (`inundacion` y `camino_cortado`), y como mucho una vez por identidad y estación.
   - **Crítico:** puede pausar el juego (`partida/tiempo`, regla 9), se anuncia con prominencia (requisitos de interfaz) y su estado tiene **siempre** una señal en el mundo (principio transversal, absoluto para los estados críticos). Un tipo crítico sin señal en el mundo no pasa la validación de datos.
   - **Informativo:** entra en la lista sin interrumpir, no pausa nunca. Si su estado tiene señal en el mundo, el aviso la nombra; si no la tiene (una orden rechazada), el aviso es el único rastro, y por eso no puede ser crítico.
3. **Catálogo en datos.** Los tipos de aviso se declaran en `data/` con un ID de texto estable (D17): clase (estado o suceso), gravedad, emisor, datos que lleva, punto de vista (regla 9), señal en el mundo y textos traducibles. El emisor no puede emitir un tipo que no esté en el catálogo. Un sistema nuevo que quiera avisar propone sus tipos en su especificación y se añaden a la tabla de la regla 6 por el camino normal de cambio de diseño. Un mod puede declarar tipos informativos y también críticos, con la misma validación que los del juego: un tipo crítico sin señal en el mundo no valida, y su aviso de estado tiene la histéresis de la regla 13 (decisión del usuario, 2026-11-26; Preguntas abiertas, 10). Cómo declara un mod sus tipos y cómo los emite un mod de código, → ADR (`TheGrass.ModApi`).
4. **Datos de cada aviso** (encargo de `logistica/caminos`, regla 16, y de herramientas). Todo aviso lleva:
   - **tipo** (ID del catálogo) y **gravedad** efectiva;
   - **identidad**: lo que dice si dos emisiones son el mismo aviso (regla 6, columna «Identidad»);
   - **causa**: la obra (con su identificador), el agua, otro sistema o ninguna (la isla sin causa de caminos);
   - **lo que señala**: el tramo, el encargo, la zona y sus colonos, el destino, el sitio o los sitios;
   - **punto de vista**: el punto al que lleva la vista (regla 9), calculado y guardado en el momento de la aparición;
   - **paso de aparición** y fecha (año, estación, día y hora), y, si es de estado, el paso y la fecha de su fin;
   - un **texto** generado con la plantilla del tipo y esos datos («Camino cortado por el agua: 0,7 m sobre el camino · 3 colonos aislados»).
   - Además de su **identidad** (la clave que empareja las publicaciones del emisor), cada aviso tiene un **identificador** propio que no se repite; una escalada conserva los dos. A `partida/tiempo` se le entrega la clave de identidad, que es la que lleva su enfriamiento (`partida/tiempo`, regla 9; cómo se representa, Pendiente de arquitectura).
5. **Avisos del estado, nunca de la predicción.** Esta especificación no admite en el catálogo ningún tipo predictivo (crecida, dique, margen de una pasarela, «se cortará», «se inundará», «se secará»). No propone excepciones. Si un sistema futuro las necesita, las plantea como pregunta y las decide el usuario (criterio del usuario, 2026-11-25).

**B. Catálogo**

6. **Tabla de tipos.** Los emisores deciden **cuándo** se emite (su regla, que se cita); esta tabla decide la gravedad, la identidad, adónde lleva la vista y qué se ve en el mundo. Las gravedades de `camino_cortado`, `destino_inalcanzable` e `inundacion`, y la cadencia de `inundacion`, son decisiones del usuario del 2026-11-26 (Preguntas abiertas, 1 a 4). **Sin vados** (decisión del usuario, 2026-11-26, revisión de diseño): el vado deja de existir, porque da por hecho que el lecho del río es una entidad y el cauce es orografía. Un camino que cruza el agua es un camino normal; el jugador hace caminos o pasarelas. Caminos (aprobada) ya lo recoge (su regla 9, propagación en modo admin del 2026-11-26).

   | ID | Emisor y regla | Clase | Gravedad | Identidad (mismo aviso) | Causa · lo que señala | Punto de vista | Señal en el mundo |
   |---|---|---|---|---|---|---|---|
   | `camino_cortado` | `logistica/caminos`, reglas 8, 9 y 16: un tramo **queda cortado por el agua**: una pasarela pasa a Cortado, o un tramo de camino pasa a tener algún sitio intransitable por el agua (caminos, regla 8, con su histéresis). Solo la primera vez de cada estación, salvo un único reaviso crítico (regla 13) | Estado | Informativo; **crítico solo si aísla colonos** (la isla que crea el agua al cortar se avisa como este aviso, caminos regla 8; decisión del usuario, 2026-11-26). Escala (regla 2) la primera vez en la estación que un corte del tramo aísla colonos | El tramo | Agua · el tramo, la profundidad del agua sobre él y, si aísla colonos, la zona aislada y sus colonos con destino fuera | El centro del tramo | Solo la señal de Cortado de caminos (barrera o hito) sobre el tramo, también en un camino que no es pasarela (caminos, regla 16 y requisitos visuales); aunque aísle colonos, ni contorno de isla ni icono «atrapado» (regla 14; decisión del usuario, 2026-11-26) |
   | `camino_partido` | Caminos, reglas 12 y 16: una obra ajena sin «respetar caminos» parte un camino | Suceso | Informativo | — | La obra · el camino y sus restos | El hueco (el punto medio de la parte pisada) | El hueco en el mundo; su marca de obra, con herramienta abierta o mientras la obra está en ejecución (herramientas, «Cómo se ven…») |
   | `camino_bloqueado` | Caminos, reglas 12 y 16: un tramo (o la obra nueva de uno En reemplazo) pasa a Bloqueado; solo la primera vez | Estado | Informativo | El tramo | La obra que lo causa · el tramo y el motivo | El tramo bloqueado | Marca de obra Bloqueado (herramientas; terraformación, regla 15) |
   | `rescate_fallido` | Caminos, regla 8: los rescates fallidos de un paso, juntos; solo la primera vez por colono | Estado | **Crítico** | El paso de aparición | La obra, el agua o ninguna · los colonos sin salida | El primer colono (menor identificador); repetida, recorre los demás | Icono «atrapado» con el texto «sin salida» en cada colono (regla 15) |
   | `isla` | Caminos, reglas 8 y 16: una zona conectada que no es tierra firme con colonos cuyo destino está fuera; una vez mientras exista; la isla del agua, como mucho una vez por estación | Estado | **Crítico** | La isla (caminos: cambia si se une o se parte); para la histéresis, regla 13 | La obra, el agua o ninguna · la zona, sus colonos atrapados y su número | Con obra: la obra que la causó (decisión del usuario, 2026-11-25). Del agua con algún tramo cortado por el agua en su borde: el centro de ese tramo; con varios, el de menor identificador (decisión del usuario, 2026-11-26). Del agua sin tramo cortado en su borde: el sitio intransitable por el agua más cercano a la isla (caminos, regla 8). Sin causa: la propia isla (F3) | Contorno grueso discontinuo con «isla · N atrapados» e icono «atrapado» en sus colonos (regla 14). La isla del agua con algún tramo cortado por el agua en su borde, solo la señal de Cortado de ese tramo: ni contorno ni iconos (regla 14; decisión del usuario, 2026-11-26). El catálogo declara la señal de cada variante (regla 3) |
   | `destino_inalcanzable` | Caminos, reglas 8 y 16: un destino de colonos de tierra firme que está fuera de ella; uno por destino, mientras siga | Estado | Informativo (decisión del usuario, 2026-11-26) | El destino | Ninguna o la obra · el destino y cuántos colonos lo buscan | El destino | Marca «nadie llega» sobre el destino (regla 16) |
   | `obra_parada` | `mundo/terraformacion`, regla 15, y caminos, regla 6: un tramo de terreno o una obra de camino lleva más de `dias_atasco_aviso` días bajo agua, esperando tierra o esperando material; o falta tierra o material en todo el valle (en el acto) | Estado | Informativo | El encargo (o el tramo de camino) y la causa: un aviso por encargo y causa (terraformación, regla 15) | El agua o la falta de existencias · el encargo, sus tramos parados y el motivo | El tramo parado de menor identificador | Marca de obra parada con su icono y patrón (terraformación, regla 15) |
   | `escalon_abierto` | Terraformación, reglas 12 y 15: un borde queda como escalón abierto | Estado | Informativo | El escalón (su borde) | El motivo (agua, sin tierra, entre caminos, talud que no aterriza, lo que pisaría) · el borde | El punto medio del borde | La cara vertical de tierra, que es terreno; su marca, solo con una herramienta de terreno abierta (terraformación, regla 12) |
   | `encargo_bloqueado` | Terraformación, regla 15: un encargo pasa a Bloqueado; solo la primera vez | Estado | Informativo | El encargo | La obra que lo causa · el encargo y el motivo | El encargo bloqueado (la celda de menor índice de las que lo hacen no construible) | Marca de obra Bloqueado sobre su huella y sobre esas celdas (terraformación, regla 15) |
   | `orden_rechazada` | `partida/tiempo`, regla 8: una orden del jugador deja de ser válida al aplicarse; las de un mismo paso, agrupadas | Suceso | Informativo (decisión del usuario, 2026-11-25) | El paso | Tiempo · las órdenes y su motivo | La primera orden en el orden de aplicación; repetida, recorre las demás (tiempo, requisitos de interfaz) | Ninguna: no hay estado |
   | `inundacion` | Hidrología, regla 14 y Estados: sitios que pasan a Inundado. Como mucho una vez por estación, salvo una única escalada a crítica: no se avisa una inundación que es «la misma» que otra ya avisada en esa estación, excepto la primera vez que esa inundación, avisada solo con terreno, pasa a cubrir algo de la colonia (regla 13; decisiones del usuario, 2026-11-26) | Estado | Informativo; **crítico solo si cubre algo de la colonia**: un camino, una obra, un acopio o un colono, con el sentido de «cubrir» de la regla 13 (decisiones del usuario, 2026-11-26). La gravedad se fija en la aparición o en la escalada (regla 2) | La inundación de la estación (regla 13): el conjunto de sitios Inundados conectados, que es «la misma» que una ya avisada si comparte algún sitio con su unión (regla 13) | Agua · los sitios y lo de la colonia que cubren (caminos, obras, acopios, colonos; lo que añadan los sistemas futuros, por la regla 7) | Lo de la colonia cubierto: el primero en el orden camino, obra, acopio, colono (P) y, dentro de cada uno, el de menor identificador; si no cubre nada, el sitio Inundado de menor índice. Al escalar, pasa a lo de la colonia cubierto | Agua turbia sobre suelo que no es cauce (hidrología, requisitos visuales) |

   No hay tipo de aviso de tramo del cauce cortado (regla 1; decisión del usuario, 2026-11-26).

   Un camino bajo una inundación puede dar en el mismo paso una `inundacion` crítica (cubre el camino) y un `camino_cortado` (el agua lo hace intransitable): son dos estados distintos y dos avisos; si los dos son críticos, una sola pausa (`partida/tiempo`, caso 2). Si llegan en pasos distintos del mismo día (caminos mira el agua en cada paso; hidrología evalúa Inundado una vez al día), son dos pausas, una por clave, y se acepta así (decisión del usuario, 2026-11-26, tras la segunda revisión).

   **Dos tramos que juntos aíslan una zona** (decisión del usuario, 2026-11-26, tras la segunda revisión): si en el mismo paso se cortan varios tramos y solo juntos aíslan colonos, es crítico (y es el que hereda la isla, regla 14) el `camino_cortado` del tramo de menor identificador; los demás son informativos.

   El aviso de la colonia que da tiempo al intentar reanudar durante la guarda no es un aviso de este catálogo: es un texto del indicador de tiempo (`partida/tiempo`, regla 9).
7. **Avisos futuros** (sin especificación de su emisor; mapa de sistemas, fila 44). Escasez de agua o comida (`colonos/necesidades`), enfermedad y epidemia (`colonos/salud`), muerte de un colono (`colonos/ciclo-de-vida`), daños por inundación (`construccion/obras`, `construccion/edificios`), plagas (`agricultura`). Cada especificación propone sus tipos con la tabla de la regla 6 y las reglas de esta especificación: estado y no predicción (un colono con sed es un estado; «la comida se acabará en 3 días» es una predicción), señal en el mundo si es crítico, identidad e histéresis. Hasta entonces no forman parte del catálogo.

**C. Ciclo de vida**

8. **Aparición.** Un aviso aparece en el paso en que el emisor lo publica. Si su identidad coincide con un aviso que sigue activo o con uno Resuelto en espera (regla 13), no hay aparición nueva: el aviso existente se actualiza (sus datos y su texto) o vuelve a Activo; si además cumple la condición de su escalada (regla 13), escala (regla 2). Solo una aparición nueva de un aviso crítico, o una escalada, cuenta para la pausa automática (`partida/tiempo`, regla 9: «salta por aparición, identificada por el aviso»; la escalada cuenta como una aparición, con el mismo enfriamiento).
9. **Punto de vista y visita.**
   - Cada aviso tiene un punto de vista (regla 6), que se calcula al aparecer (y otra vez al escalar o al heredarlo una isla, reglas 13 y 14) y no se mueve después, aunque la obra termine o se cancele: la vista va adonde estaba, y el texto dice el estado actual de la obra («obra terminada»).
   - **Visitar** un aviso es pedir a `interfaz/camara-y-controles` (regla 7) que lleve la vista a su punto de vista. Al llegar, el punto se marca un momento (el pulso de cámara y controles) y lo señalado se resalta mientras dura el pulso.
   - Un aviso que señala varias cosas (los colonos de un rescate fallido, las órdenes de un paso, los avisos de un grupo) tiene una visita que, repetida, las recorre en su orden y tras la última vuelve a la primera, como el indicador de la pausa automática (`partida/tiempo`, requisitos de interfaz).
   - Un aviso queda **visitado** cuando el jugador pide visitarlo por cualquier vía (Tab, Mayús+Tab, Ctrl+Tab o el botón de su entrada), aunque el vuelo se interrumpa o lo sustituya otra visita (decisión del usuario, 2026-11-26, revisión de diseño). Visitado solo cambia su presentación (deja de ser «nuevo»), nunca su vida. «Nuevo» y «visitado» son de la entrada, no del estado del aviso; una escalada vuelve a poner la entrada en «nuevo».
10. **Agrupación.** La lista no repite lo que tiene la misma causa:
    - **Por obra.** Los avisos cuya causa es la misma obra (un encargo, un camino o un lote) forman un grupo con una sola entrada y **una línea por tipo** con su recuento: «Excavación 12: aisló a 4 colonos · partió 2 caminos · bloqueó 1 tramo» (decisión del usuario, 2026-11-26, revisión de diseño). El grupo dura mientras alguno de sus avisos sigue en la lista; un aviso nuevo de esa obra en otro paso entra en el grupo. La visita del grupo lleva primero a la obra (el punto de vista de su aviso de isla si lo tiene, si no el del primero) y, repetida, recorre todos sus avisos en el orden de la regla 11. Agrupar no cambia la identidad de cada aviso: cada uno aparece, pausa, se resuelve y se descarta por su cuenta.
    - **Por día, con la causa agua.** Los avisos del mismo tipo y con la causa agua que aparecen en el mismo día de juego forman una entrada («Agua: 5 caminos cortados»), con el mismo recorrido (decisión del usuario, 2026-11-26, revisión de diseño). Así la primera crecida de primavera da una entrada, no diez, aunque corte los caminos en pasos distintos. Es solo presentación: cada aviso conserva su identidad, su pausa y su fin.
    - **Ya agrupados por su emisor:** las órdenes rechazadas de un paso (tiempo) y los rescates fallidos de un paso (caminos) son un solo aviso.
    - **Gravedad y posición de un grupo.** Un grupo se ve como crítico si tiene algún aviso crítico activo que no esté ordenado como informativo (regla 2); si su crítico se resuelve, baja a la gravedad de lo que le queda activo. Para el orden de la regla 11 cuenta su aviso más grave y activo y, dentro de eso, su aparición más reciente.
11. **Orden.** La lista se ordena por: (1) gravedad, críticos primero (un crítico cuya condición crítica ya no se cumple se ordena como informativo, regla 2); (2) activos antes que resueltos (un aviso de suceso, que está Cerrado desde su aparición, se ordena como activo mientras sigue en la lista; decisión del usuario, 2026-11-26, tras la segunda revisión); (3) paso de aparición, el más reciente primero; (4) dentro del mismo paso, el orden de emisión, que es el de las fases del paso (`partida/tiempo`, regla 12) y, dentro de cada emisor, el que declara su especificación (caminos, regla 16: por tipo y por menor identificador o índice). Dentro de un grupo, sus avisos siguen el mismo orden. Tab recorre los avisos de la lista en este orden (regla 17). El orden es determinista: no depende del fotograma ni de la velocidad.
12. **Resolución.** Un aviso de estado se resuelve solo, cuando su emisor publica el fin del estado (el tramo vuelve a Construido, la zona deja de ser isla, la obra reanuda, termina o se cancela). Ningún aviso se resuelve porque el jugador lo mire o lo descarte. Al resolverse pasa a **Resuelto en espera** (regla 13): su entrada dice «resuelto» con la fecha, y la marca del estado en el mundo desaparece en el mismo paso, porque el estado ya no existe.
13. **Histéresis de los avisos** (encargo de `partida/tiempo`, regla 9: «interfaz/avisos debe dar histéresis a sus avisos críticos»). Un aviso Resuelto en espera que su emisor vuelve a publicar antes de `histeresis_resolucion_dias` días de juego (F2) es el mismo aviso: vuelve a Activo sin aparición nueva, así que no vuelve a pausar ni a anunciarse. Pasado ese plazo, el aviso queda **Cerrado** y una nueva publicación es una aparición nueva.
    - Se aplica a todos los avisos de estado, críticos e informativos.
    - Para una isla, «el mismo aviso» es una isla nueva con la misma causa (la misma obra, el agua o ninguna) que comparte algún sitio con la resuelta. Con otra obra como causa es otra isla y se avisa (caminos, regla 8: si una obra la une o la parte, es otra isla). Así no se reavisa la isla que aparece y desaparece cada día porque sus colonos cambian de destino entre la casa y el trabajo. Si la isla nueva es «la misma» que varias en Resuelto en espera (por ejemplo, dos islas de la misma obra), vuelve a Activo la de menor identificador; las demás siguen en espera hasta cerrarse por F2 (decisión del usuario, 2026-11-26, tras la segunda revisión).
    - **Inundación, una vez por estación, con una única escalada a crítica** (decisiones del usuario, 2026-11-26). Además de lo anterior, rige el registro de **inundaciones avisadas** de la estación. Es una clave de los avisos, no un estado del mundo: el agua no es una entidad (regla 1).
      - **Qué se publica.** Hidrología publica el estado de cada sitio. Una publicación de `inundacion` es la componente de sitios Inundados conectados que contiene algún sitio que pasa a Inundado en esa evaluación: la conexión es solo entre sitios Inundados (un sitio Con agua del cauce no une dos orillas), con la vecindad de caminos (→ ADR). Su estado termina cuando ninguno de los sitios de su unión (abajo, «Identidad») sigue Inundado. Calcular las componentes es de la simulación, solo a partir de los sitios que cambian (Pendiente de arquitectura).
      - **Cubrir** (decisión del usuario, 2026-11-26, revisión de diseño, que precisa la de la pregunta 3). Algo de la colonia queda cubierto cuando sus sitios **pasan** a Inundado en esa evaluación, no cuando la colonia se mueve hacia el agua: un colono que entra a pie en un sitio Inundado, o una obra que el jugador traza sobre agua, no cubren nada. Un colono cuenta solo si su sitio pasa a Inundado y queda intransitable por el agua (caminos, regla 8), en la evaluación de hidrología. No cuentan las pasarelas (manda su Cortado, `camino_cortado`) ni los senderos. Que un colono cuente es raro: caminos mira el agua en cada paso y su rescate suele sacarlo antes de la evaluación diaria de Inundado. Se mantiene igual (decisión del usuario, 2026-11-26, tras la segunda revisión, que confirma la pregunta 14).
      - **Identidad.** Cada inundación avisada guarda la unión de todos los sitios que ha tenido Inundados en la estación, su aviso y una marca **«avisada con colonia»**. Una publicación es «la misma» que una inundación avisada si comparte algún sitio con esa unión. Los sitios de la publicación se añaden a la unión. Así el criterio solo depende de los sitios y del orden de los pasos, y es determinista.
      - **Fusión.** Si una publicación comparte sitios con varias inundaciones avisadas, esas se funden en una sola: la unión de sus sitios y la marca, si alguna la tenía. Sobrevive el aviso **vivo** (Activo o Resuelto en espera) **más grave** y, si empatan, el de menor identificador; se actualiza. Los demás avisos vivos se resuelven en ese paso con la nota «se unió a» el superviviente. Los avisos Cerrados no sobreviven nunca: solo aportan sus sitios y su marca. Si ninguno está vivo, la inundación fundida queda en el registro sin aviso vivo (decisión del usuario, 2026-11-26, tras la segunda revisión). Así un informativo no absorbe nunca un crítico que sigue activo.
      - **Partición.** Si una inundación avisada se parte en varias componentes, todas siguen siendo «la misma» (comparten sitios con su unión) y su aviso sigue mientras alguna tenga sitios Inundados.
      - **Inundación nueva.** Si no es la misma que ninguna avisada, es una aparición nueva, crítica si cubre algo de la colonia e informativa si no (regla 6). Entra en el registro, con la marca si es crítica. Si una misma evaluación da varias inundaciones nuevas, se tratan (y reciben su identificador) en el orden de su menor índice de sitio (decisión del usuario, 2026-11-26, tras la segunda revisión).
      - **Escalada** (decisión del usuario, 2026-11-26, revisión de diseño: un solo aviso que escala, no dos). Si es la misma que una avisada **sin** la marca y ahora cubre algo de la colonia, su aviso escala a crítico (regla 2): se anuncia, se entrega a tiempo y pausa según `partida/tiempo`, regla 9, tanto si estaba Activo como en Resuelto en espera (vuelve a Activo) o descartado (vuelve a la lista como nuevo). Si su aviso ya estaba Cerrado, es una aparición nueva crítica. Su punto de vista pasa a lo de la colonia cubierto (regla 6). La inundación recibe la marca: solo hay una escalada por inundación y estación.
      - **Sin aviso.** En los demás casos (es la misma que una avisada con la marca, o sigue sin cubrir nada de la colonia) no es una aparición: no entra en la lista ni en el historial, no se entrega a tiempo y no pausa. Si su aviso sigue Activo o en Resuelto en espera, se actualiza como cualquier otro (regla 8). Así no se reavisa el agua que sube y baja sobre terreno vacío, ni la inundación que deja de cubrir algo de la colonia y lo vuelve a cubrir en la misma estación. El agua turbia sigue viéndose en el mundo.
      - **Cambio de estación.** La estación es la de la fecha del inicio del paso. Al cambiar de estación se borra el registro, salvo las inundaciones cuyo aviso sigue vivo (Activo o Resuelto en espera), que vuelven a entrar **sin la marca** y solo con los sitios que siguen Inundados (decisión del usuario, 2026-11-26, tras la segunda revisión; antes volvían con toda su unión y su marca). Así un embalse que el jugador mantiene (Inundado permanente) no se reavisa cada estación, porque sus sitios no pasan a Inundado; una crecida de la estación nueva que toque esos sitios y cubra algo de la colonia sí se avisa, una vez («una vez por identidad y estación», regla 2); y una inundación de otra estación que ya terminó se avisa de nuevo.
        - [PREGUNTA] Si el aviso que vuelve a entrar ya es crítico (fijado en otra estación, quizá ordenado como informativo) y una crecida de la estación nueva hace que cubra algo de la colonia, no está dicho si eso es una escalada que se anuncia y se entrega a tiempo (y puede pausar) o solo la vuelta a ordenarse como crítico sin anuncio (regla 2). La escalada de la regla 2 solo está definida de informativo a crítico (pregunta 23).
    - **Camino cortado, una vez por estación, con una única escalada a crítico** (decisión del usuario, 2026-11-26, revisión de diseño; caminos, regla 16). Caminos publica el corte de un tramo la primera vez de cada estación y, además, la primera vez en la estación que un corte de ese tramo aísla colonos. Si el tramo ya se avisó esa estación como informativo y un corte nuevo (tras reabrirse) aísla colonos, su aviso escala a crítico (regla 2) si sigue vivo, o es una aparición nueva crítica si está Cerrado. Así no quedan colonos aislados sin aviso porque el primer corte de la estación no aislaba a nadie. Lo que no cambia (decisión del usuario, 2026-11-26): si el tramo sigue cortado y un colono queda aislado más tarde, no escala el corte: aparece un aviso `isla` (regla 21).
    - Se suma a la histéresis física del emisor (la de un tramo cortado y la de un sitio intransitable con `histeresis_agua_m`, la de Inundado con `histeresis_inundacion_m`) y al enfriamiento de la pausa de tiempo (`enfriamiento_pausa_auto_dias`), que va por la clave de identidad del aviso (regla 4) y solo decide si una aparición nueva o una escalada pausa.
    - F2 se evalúa al principio de cada paso, antes de las publicaciones de sus fases 1 a 3: un aviso que cumple el plazo justo en ese paso ya está Cerrado cuando llega la publicación.
14. **Marca de isla y «atrapado»** (decisión del usuario, 2026-11-25: las dibuja esta especificación).
    - **Contorno de isla:** un contorno grueso discontinuo sobre el borde exterior de los sitios de la isla, con la etiqueta «isla · N atrapados», donde N es el número de colonos de la isla cuyo destino está fuera de ella. Se ve sin herramienta, a cualquier distancia y de noche, mientras la zona sea isla. Al cambiar N, la etiqueta cambia; no hay aviso nuevo.
    - **Isla que crea un corte.** Una isla del agua que tiene en su borde algún tramo cortado por el agua (una pasarela Cortada o un tramo de camino con algún sitio intransitable por el agua) no lleva contorno ni iconos «atrapado» en sus colonos: solo se ve la señal de Cortado (caminos, regla 8; decisiones del usuario, 2026-11-26). La causa es la misma, el agua que cortó el camino o la pasarela, tanto si la isla aparece al cortarse el tramo (se avisa como `camino_cortado`) como si aparece más tarde, mientras el tramo sigue cortado, porque un colono pasa a tener el destino fuera (se avisa como `isla`, regla 21). El criterio es solo ese: isla con causa el agua y algún tramo cortado por el agua en su borde. Caminos trata como isla del agua la que tiene una pasarela Cortada en su borde (su regla 8: en una pasarela manda el estado del tramo, no el del sitio).
    - **La isla que sigue tras reabrirse el tramo** (decisión del usuario, 2026-11-26, revisión de diseño). Al reabrirse un tramo cortado, la zona se une con la del otro lado: si allí está la tierra firme, deja de ser isla y su aviso se resuelve; si no, la zona resultante sigue siendo isla. Esa isla **hereda** el aviso que cubría la anterior (`camino_cortado` crítico o `isla`): sigue Activo y crítico, sin aparición nueva ni pausa; su texto dice «tramo reabierto; sigue aislada»; su punto de vista pasa al de una isla del agua (regla 6) y, si ya no le queda ningún tramo cortado en su borde, desde ese paso lleva contorno e iconos. Caminos publica esa continuidad (su regla 8, «Isla que sigue tras reabrirse un tramo»).
      - **Clave del aviso heredado** (decisión del usuario, 2026-11-26, tras la segunda revisión). El aviso conserva su identificador, pero su clave de identidad pasa a ser la de la isla: desde ese paso se resuelve con el fin de la isla, no con el del tramo, y el tramo queda libre. Un corte posterior de ese tramo es otro `camino_cortado`, con su cadencia por estación (regla 13).
      - **Punto de vista sin agua en el borde.** Si la isla heredada sigue aislada solo por escalones u otro terreno, sin agua en su borde, su punto de vista se calcula con F3, como una isla sin causa (decisión del usuario, 2026-11-26, tras la segunda revisión).
    - La isla del agua sin tramo cortado en su borde (su borde es intransitable por agua sobre el terreno, no por un tramo de camino ni una pasarela), la isla con obra como causa y la isla sin causa sí llevan contorno e iconos.
    - **Icono «atrapado»:** sobre cada colono de una isla cuyo destino está fuera, mientras lo esté, salvo en la isla que crea un corte (punto anterior). Al seleccionarlo, su ficha dice con texto que está atrapado y cuál es su destino. En la isla que crea un corte, la ficha del colono dice con texto «aislado: <tramo> cortado por el agua · destino <destino>», sin icono en el mundo; la visita repetida de su aviso recorre esos colonos y los resalta solo durante el pulso de llegada.
    - Son avisos de estado, no marcas de obra: no dependen de que haya una herramienta abierta ni una obra en curso, y desaparecen en el paso en que el estado termina (caminos, requisitos visuales).
15. **Colonos sin salida.** Un colono del aviso `rescate_fallido` lleva el icono «atrapado» con el texto «sin salida» mientras no tenga ningún paso de salida. No lleva contorno de isla: un sitio sin salida no es una isla (caminos, regla 8).
16. **Marca «nadie llega»** (decisión del usuario, 2026-11-25: la dibuja esta especificación). Sobre el destino inalcanzable, un icono con el texto «nadie llega», visible sin herramienta, a cualquier distancia y de noche, mientras siga inalcanzable. La ficha del destino dice cuántos colonos lo buscan. Como su aviso es informativo, es una marca no crítica: el terreno, la vegetación y los edificios la pueden tapar; el agua no (decisión del usuario, 2026-11-26, tras la segunda revisión; `interfaz/ciclo-de-luz`, regla 10).

**D. Lista, historial y teclas**

17. **Recorrer los avisos** (`interfaz/camara-y-controles`, regla 19, aprobada).
    - **Tab** (contexto Global): visita el siguiente **aviso** de la lista, no la siguiente entrada: entra en los grupos y recorre cada uno de sus avisos (decisión del usuario, 2026-11-26, tras la segunda revisión; antes recorría entradas). El orden es el de la regla 11: las entradas en su orden y, dentro de un grupo, sus avisos en ese mismo orden. Tab recuerda el último aviso visitado y va al que lo sigue en el orden actual; si ese aviso ya no está en la lista, va al que ahora ocupa su lugar; tras el último vuelve al primero. Solo empieza por el primero si desde la pulsación anterior ha aparecido o ha escalado un aviso crítico, o si aún no se ha visitado ninguno (decisión del usuario, 2026-11-26, revisión de diseño). Actualizar un texto o cambiar el orden no reinicia nada. Al visitar, un texto breve dice la posición contando avisos, como el contador de la lista («aviso 3 de 7»).
    - El botón «ir» de un grupo, en cambio, lleva primero a la obra y, repetido, recorre los avisos del grupo (regla 10). Con una herramienta abierta y un plano con problemas o avisos del plano, Tab es «siguiente problema» de la herramienta (cámara y controles, regla 15, condición).
    - **Mayús+Tab:** es siempre «siguiente aviso de la colonia», también con una herramienta abierta; no hay «aviso anterior» (cámara y controles, regla 19; herramientas, Referencias; decisión del usuario, 2026-11-26, que no cambia nada aprobado).
    - **Ctrl+Tab:** visita el aviso que causó la pausa automática y, repetida, sus demás causantes (`partida/tiempo`, requisitos de interfaz; cámara y controles, regla 19).
    - Sin avisos en la lista, Tab y Mayús+Tab no mueven la cámara y un mensaje breve dice «no hay avisos». Ctrl+Tab sin causa de pausa automática que visitar dice «no hay pausa automática que revisar».
    - Las entradas resueltas también se visitan: el jugador puede ir a ver dónde pasó.
    - **Panel de avisos con foco** (contexto 5 de cámara y controles; decisión del usuario, 2026-11-26, tras la segunda revisión). Al tomar el foco queda seleccionada la última entrada visitada, si sigue en la lista, o si no la primera. Mientras el panel tiene el foco, Intro y Supr son siempre del panel y nunca pasan a otros controles (no terminan un trazo ni retiran un plano en cola): con la lista vacía no hacen nada. ↑ y ↓ mueven la selección; Esc devuelve el foco al mundo.
18. **Descartar.** El jugador puede quitar una entrada de la lista (botón en la entrada, o «descartar resueltos» para todas las resueltas). Descartar no resuelve nada: el aviso pasa al historial, la marca del mundo sigue mientras dure el estado y, si es de estado, su fin se sigue anotando en el historial. Un aviso descartado que vuelve a Activo dentro de su histéresis (regla 13) no vuelve a la lista: no es una aparición nueva. Si se resuelve y reaparece después de su histéresis, es una aparición nueva y entra en la lista. Un aviso crítico activo también se puede descartar, con las mismas consecuencias: pasa al historial, la marca del mundo sigue y no vuelve a la lista si reaparece dentro de su histéresis (decisión del usuario, 2026-11-26). Un aviso descartado vuelve a la lista solo por su escalada a crítico (regla 13) o porque el jugador lo devuelve desde el historial (regla 20). Un crítico activo descartado no cuenta como crítico de la lista, pero el contador lo nombra aparte (requisitos de interfaz). Nada obliga a descartar: la lista se vacía sola (regla 19).
19. **Vida en la lista.** Una entrada sale sola de la lista (el aviso ya está en el historial desde su aparición, regla 20):
    - un aviso de suceso, cuando se cumple F1 desde su aparición;
    - un aviso de estado, cuando está Cerrado (regla 13) y se cumple F1 desde su resolución;
    - cualquiera, al descartarlo.
    Un aviso de estado activo no sale nunca solo de la lista: dura lo que dura su estado. En pausa no corren los días de juego, así que, con `vida_lista_dias` > 0, en pausa ninguna entrada caduca. Si un aviso vuelve a Activo y se resuelve otra vez, F1 vuelve a contar desde la última resolución. La vida efectiva de un aviso de estado resuelto en la lista es la mayor de F2 y F1.
20. **Historial.** Todos los avisos, críticos e informativos, entran en el historial al aparecer (decisión del usuario, 2026-11-26, revisión de diseño), y allí se anotan después su escalada, su fin y si se descartaron. La lista es la vista de los recientes. Los avisos vivos (Activos y Resueltos en espera) se siguen en un registro aparte, de modo que el límite del historial nunca expulsa un aviso vivo ni rompe su histéresis. Cada entrada del historial lleva su fecha de aparición, su fecha de fin si la tiene, su causa, lo que señalaron, si pausaron o no (y si no, por qué: enfriamiento u opción desactivada) y si se descartaron. El historial guarda los últimos `historial_max_avisos`; al pasar, sale el más antiguo que ya no está vivo ni en la lista. Cubre el historial de avisos críticos de `partida/tiempo` (caso 17), también los que se resuelven antes de que el jugador los mire. Desde el historial se puede visitar cualquier aviso.
    - **Orden y devolución** (decisión del usuario, 2026-11-26, tras la segunda revisión). El historial va del aviso más reciente al más antiguo, por su paso de aparición (y, dentro del paso, por el orden de emisión de la regla 11). Un aviso descartado que sigue vivo (Activo o Resuelto en espera) tiene en el historial un botón «devolver a la lista»: vuelve a la lista en su lugar del orden de la regla 11, como visitado, y vuelve a contar en el contador. Así se deshace un descarte por error.
    - **Guardado.** El historial (los últimos `historial_max_avisos`) y la lista se guardan con la partida: al cargar se ve lo mismo que al guardar (decisión del usuario, 2026-11-26). También se guardan los registros de la estación (las inundaciones avisadas con su unión y su marca, y los avisos vivos), porque deciden qué se avisa y qué pausa: tras cargar no se reavisa lo que ya se avisó (decisión del usuario, 2026-11-26, tras la segunda revisión). El formato y el tope de memoria del registro los decide un ADR, y se miden en el spike R-04 (Pendiente de arquitectura).

**E. Relación con la pausa automática**

21. **Contrato con `partida/tiempo`** (regla 9, que no se repite aquí):
    - En la fase 6 de cada paso (`partida/tiempo`, regla 12), esta especificación entrega a tiempo las **apariciones nuevas** de avisos críticos del paso y las **escaladas** (regla 2), cada una con su clave de identidad (regla 4). Un aviso que vuelve a Activo desde Resuelto en espera sin escalar no es una aparición (regla 13). Tiempo decide si pausa (opción activa, enfriamiento por clave, Pausar en el mismo paso).
    - Tiempo devuelve, por cada aparición crítica, si causó la pausa o no y por qué. La entrada lo muestra: un aviso crítico que no pausó por el enfriamiento lleva la marca «no ha pausado» con la misma prominencia que uno que pausa, salvo que otro aviso pause en ese paso (`partida/tiempo`, regla 9 y caso 17).
    - Una variante crítica (el `camino_cortado` que aísla colonos, la `inundacion` que cubre algo de la colonia) cuenta como crítica en su aparición o en su escalada.
      - **Corte que aísla más tarde.** Un `camino_cortado` informativo tras el que un colono queda aislado más tarde, mientras el tramo sigue cortado (por ejemplo, porque cambia de destino), no vuelve a aparecer ni escala. Lo que caminos publica es una isla del agua (su regla 8: isla sin causa en su paso con algún sitio del borde intransitable por el agua; también con una pasarela Cortada en el borde). Ese aviso `isla` es crítico y pausa por su cuenta, porque no hay otra señal de que hay colonos aislados. Su punto de vista es el tramo cortado de su borde (el de menor identificador si hay varios), y en el mundo solo se ve la señal de Cortado, sin contorno ni iconos «atrapado» (reglas 6 y 14; decisión del usuario, 2026-11-26).
      - **Tramo que se vuelve a cortar y ahora aísla.** El `camino_cortado` escala, o aparece crítico si estaba Cerrado (regla 13), y se entrega a tiempo.
      - **Inundación que pasa a cubrir algo de la colonia.** Una inundación avisada esa estación (o activa) que solo cubría terreno y pasa a cubrir un camino, una obra, un acopio o un colono escala a crítica (o aparece crítica, si su aviso ya estaba Cerrado; regla 13) y se entrega a tiempo: los avisos son del estado ya ocurrido, y este es nuevo y afecta a la colonia. Ocurre una sola vez por inundación y estación (regla 13; decisiones del usuario, 2026-11-26).
    - Con la pausa automática desactivada (`partida/opciones-y-mods`), los avisos críticos se anuncian igual, con la misma prominencia, y no pausan.
    - Los avisos que ya estaban activos al terminar el asentamiento o al cargar no son apariciones nuevas (`partida/tiempo`, Estados).
    - Los avisos de la primera evaluación de la partida (una isla sin causa en el primer cálculo de zonas, por ejemplo) aparecen en el primer paso tras reanudar y pausan como cualquier otro.

### Estados y transiciones

**Aviso**

| Estado | Pasa a | Cuándo |
|---|---|---|
| — | Activo | El emisor lo publica y su identidad no coincide con ningún aviso Activo ni Resuelto en espera (aparición nueva; regla 8). Excepción, `inundacion`: si es la misma que una inundación del registro de la estación, solo es aparición en los casos de la regla 13 (aviso Cerrado y escalada); si no, no lo es («Sin aviso») |
| Activo o Resuelto en espera, informativo (`inundacion`, `camino_cortado`) | Activo, crítico | Escalada (reglas 2 y 13): se entrega a tiempo como una aparición; su entrada vuelve a «nuevo» y, si estaba descartada, a la lista |
| Activo, crítico | Activo, crítico ordenado como informativo | Su condición crítica deja de cumplirse sin que termine el estado (regla 2): el texto lo dice |
| Activo, crítico ordenado como informativo | Activo, crítico | Vuelve a cumplir su condición crítica (regla 2): sin anuncio, sin entrega a tiempo y sin volver a «nuevo» |
| Activo (`camino_cortado` o `isla` de una isla) | Activo, heredado por la isla resultante | El tramo se reabre y la zona sigue siendo isla (regla 14): sin aparición ni pausa; conserva su identificador y su clave pasa a ser la de la isla |
| Activo o Resuelto en espera (`inundacion`) | Resuelto en espera, con «se unió a» | Su inundación se funde con otra y su aviso no es el superviviente: el vivo más grave y, si empatan, el de menor identificador (regla 13) |
| Activo (nuevo o visitado) | Activo (igual) | El emisor publica datos nuevos del mismo aviso (N atrapados, profundidad): se actualizan su texto y su marca |
| Activo (estado) | Resuelto en espera | El emisor publica el fin del estado (regla 12) |
| Resuelto en espera | Activo (conserva si estaba visitado) | El emisor lo vuelve a publicar antes de `histeresis_resolucion_dias` (F2; regla 13): sin aparición nueva |
| Resuelto en espera | Cerrado | Se cumple F2 |
| Activo (suceso) | Cerrado | En el mismo paso de su aparición: un suceso no tiene estado que dure; su entrada sigue en la lista por F1 |
| Cualquiera | El mismo, al cargar | Se carga en el estado guardado, con su entrada («nuevo» o visitada); no es una aparición (regla 21) |

**Entrada de la lista** (independiente del estado del aviso)

| Estado | Pasa a | Cuándo |
|---|---|---|
| — | En la lista, nueva (y en el historial) | El aviso aparece (reglas 8 y 20) |
| En la lista, nueva | En la lista, visitada | El jugador pide visitarla (regla 9) |
| En la lista, visitada | En la lista, nueva | El aviso escala (regla 2) |
| En la lista | Fuera de la lista (sigue en el historial) | El jugador la descarta (regla 18), o el aviso está Cerrado y se cumple F1 (regla 19) |
| Fuera de la lista, descartada | En la lista, nueva | El aviso escala (reglas 2 y 18) |
| Fuera de la lista, descartada (aviso vivo) | En la lista, visitada | El jugador la devuelve desde el historial (regla 20) |
| En el historial | — | Sale al superar `historial_max_avisos` (el más antiguo), salvo que el aviso siga vivo o en la lista |

Un aviso descartado sigue su ciclo (Activo → Resuelto en espera → Cerrado) en el registro de vivos y se anota en el historial; si vuelve a Activo desde Resuelto en espera, no vuelve a la lista, porque no es una aparición nueva; solo vuelve si escala o si el jugador lo devuelve desde el historial. Vale también para un aviso crítico (regla 18; decisión del usuario, 2026-11-26).

**Cadencias**

| Qué | Cuándo |
|---|---|
| Apariciones, actualizaciones y fines de avisos | Por evento: en el paso en que el emisor los publica (fases 1 a 3 de `partida/tiempo`, regla 12) |
| Entrega de apariciones y escaladas críticas a tiempo | Fase 6 del paso (`partida/tiempo`, regla 12) |
| Histéresis (F2) | Al principio de cada paso, antes de las publicaciones, con el tiempo de mundo de tiempo (regla 13) |
| Inundaciones (componentes, identidad, escalada) | En la evaluación de Inundado de hidrología (una vez al día, fase 3), solo a partir de los sitios que cambian |
| Reinicio del registro de inundaciones avisadas (regla 13) | Al cambiar la estación (la de la fecha del inicio del paso), en el mismo punto de la fase 3 que el reinicio por estación de caminos; las de aviso vivo vuelven a entrar sin la marca y solo con los sitios que siguen Inundados |
| Vida en la lista (F1) | En cada fotograma, con el tiempo de mundo publicado y el reloj real; es de la presentación |
| Marcas de isla, «atrapado» y «nadie llega» | Siguen el estado que publica caminos en cada paso en que cambia (caminos, Cadencias: por evento) |

### Interacción con otros sistemas

Esta especificación es de presentación: no cambia el estado de la simulación ni envía comandos. Lee lo que publican los emisores y pide a la cámara que lleve la vista. Lo que tiene que ser determinista (las componentes de inundación y su registro, la identidad, F2 y la entrega a tiempo) no cambia el estado del mundo; si vive en la simulación o en la presentación lo decide un ADR (Pendiente de arquitectura).

| Sistema | Entra en avisos | Sale de avisos | Dueño de la interfaz |
|---|---|---|---|
| partida/tiempo | Aviso de orden rechazada (regla 8); fecha, hora y tiempo de mundo; por cada aparición crítica, si pausó y por qué; estado efectivo (pausa) | Apariciones nuevas y escaladas de avisos críticos del paso, con su clave de identidad (reglas 4 y 21); historial de avisos críticos (caso 17) | Avisos: qué es crítico, su identidad, su histéresis y el historial. Tiempo: la pausa, su enfriamiento y la guarda |
| logistica/caminos | Avisos de tramo cortado por el agua (pasarela Cortada o camino con algún sitio intransitable por el agua), partido, bloqueado, rescates fallidos, isla y destino inalcanzable, con causa, lo que señalan, sus datos y el fin de cada estado (regla 16); zonas, islas, sus colonos atrapados, los tramos cortados de su borde y destinos inalcanzables, para las marcas; la continuidad de una isla que sigue tras reabrirse un tramo (regla 14); sitios intransitables por el agua, para «cubrir» (regla 13) | — | Caminos: cuándo se emite y el estado. Avisos: presentación y marcas de isla, «atrapado» y «nadie llega» |
| mundo/terraformacion | Avisos de obra parada (también en el acto), escalón abierto y encargo bloqueado, por encargo y causa, con su fin (regla 15) | — | Terraformación: cuándo. Avisos: presentación |
| agua/hidrologia | Estados por sitio (Inundado); solo el estado actual. El tramo del cauce cortado no se lee: no se avisa (regla 1) | — | Hidrología: el dato. Avisos: el aviso `inundacion`, su gravedad y su cadencia por estación (reglas 6 y 13) |
| interfaz/camara-y-controles | Asignación de teclas (Tab, Mayús+Tab, Ctrl+Tab, º, Mayús+º y las del panel de avisos con foco); fin del vuelo | Peticiones de llevar la vista (su regla 7); acciones con nombre, contexto y condición (abajo) | Avisos: las acciones. Cámara y controles: la asignación y el vuelo |
| interfaz/herramientas-de-trazado | Ninguna: sus avisos del plano, también los efectos seguros del plan, no dan aviso de la colonia (Visión general) | — | Herramientas |
| interfaz/ciclo-de-luz | Contrato de noche (estados críticos legibles de noche; su regla 10) | Las marcas de esta especificación se ven de noche; las críticas, siempre encima; el agua no tapa ninguna | Ciclo de luz |
| partida/opciones-y-mods | Opción de pausa automática (de tiempo); volumen y opciones de accesibilidad de los avisos (requisitos de interfaz) | — | Opciones |
| partida/guardado | — | La lista, el historial (los últimos `historial_max_avisos`), los avisos vivos y el registro de inundaciones avisadas de la estación (regla 20); su formato, la arquitectura (Pendiente de arquitectura) | Guardado |
| Sistemas futuros (necesidades, salud, ciclo de vida, construcción, agricultura) y mods | Sus avisos, con el contrato de las reglas 3, 4 y 7 | — | Cada emisor: cuándo. Avisos: presentación |

**Acciones con nombre** (para `interfaz/camara-y-controles`, regla 15; su asignación ya está en cámara y controles, regla 19 y tabla del contexto 5):

| Acción | Contexto (nivel) | Condición | Tecla propuesta |
|---|---|---|---|
| Siguiente aviso de la colonia | Global (1) | — (sin avisos, mensaje) | Tab (ya asignada) |
| Siguiente aviso de la colonia, también con herramienta | Global (1) | — | Mayús+Tab (ya asignada) |
| Aviso de la pausa automática | Global (1) | — (sin causa, mensaje) | Ctrl+Tab (ya asignada) |
| Abrir o plegar la lista de avisos | Global (1) | — | º (ya asignada), y su botón en pantalla |
| Abrir o cerrar el historial de avisos | Global (1) | — | Mayús+º (ya asignada), y su botón en pantalla |
| Seleccionar la entrada anterior o siguiente · visitar la entrada seleccionada · descartarla · devolver el foco al mundo | Panel de avisos con foco (5; no modal) | Ninguna: con el foco, Intro y Supr son siempre del panel y no caen a otros niveles; con la lista vacía no hacen nada (regla 17). Al tomar el foco hay siempre una entrada seleccionada si la lista no está vacía | ↑ ↓ · Intro · Supr · Esc (ya asignadas), y clic en sus botones |
| Descartar resueltos | Panel de avisos (no modal) | Hay resueltas | Clic en su botón |

## Fórmulas

### F1. Vida de una entrada en la lista

La fórmula `sale_de_la_lista` se define como:

`sale_de_la_lista = (Δt_mundo ≥ vida_lista_dias × 86400) Y (Δt_real ≥ vida_lista_min_s)`

contadas desde la aparición (suceso) o desde la resolución (estado, cuando además está Cerrado; regla 19).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| Δt_mundo | float | ≥ 0 | s de mundo | calculado | Tiempo de mundo transcurrido (`partida/tiempo`), que no avanza en pausa |
| Δt_real | float | ≥ 0 | s reales | calculado | Tiempo real transcurrido, en cualquier estado (también en pausa) |
| vida_lista_dias | float | 0–15 | días de juego | data/ | Días de juego mínimos en la lista |
| vida_lista_min_s | float | 0–600 | s reales | data/ | Segundos reales mínimos en la lista |
| 86400 | int | — | s/día | constante universal | Segundos de un día de juego (`partida/tiempo`, regla 1) |

**Rango de salida:** verdadero o falso. Con las dos a 0, la entrada sale en el primer fotograma. Las dos condiciones a la vez hacen que a 1x mande la de días y a 50x la de segundos reales: así un aviso no desaparece a 50x antes de que dé tiempo a leerlo, ni se queda horas a 1x. En pausa Δt_mundo no avanza: con `vida_lista_dias` > 0, ninguna entrada caduca en pausa. El rango de las variables (0–600 s) incluye los extremos que se prueban; el rango seguro para jugar está en Parámetros. Δt_mundo avanza por pasos, así que la condición de días se cumple en el primer paso en que Δt_mundo llega al plazo. Al cargar, Δt_real vuelve a contar desde la carga (P).
**Ejemplo:** `vida_lista_dias` = 2, `vida_lista_min_s` = 60. A 1x un día dura 240 s reales: 2 días son 480 s; la entrada sale a los 480 s reales (8 min). A 50x un día dura 4,8 s: 2 días son 9,6 s, pero manda el mínimo real; sale a los 60 s reales, unos 12,5 días de juego después. A 5x (48 s por día): 2 días son 96 s ≥ 60; sale a los 96 s.

### F2. Histéresis de resolución

La fórmula `cerrado` se define como:

`cerrado = (t_mundo − t_fin) ≥ histeresis_resolucion_dias × 86400`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| t_mundo | float | ≥ 0 | s de mundo | calculado | Tiempo de mundo al inicio del paso actual (`partida/tiempo`); F2 se evalúa antes de las publicaciones del paso (regla 13) |
| t_fin | float | ≤ t_mundo | s de mundo | calculado | Tiempo de mundo del final del paso en que el emisor publicó el fin del estado |
| histeresis_resolucion_dias | float | 0–5 | días de juego | data/ | Plazo durante el que una nueva publicación es el mismo aviso |
| 86400 | int | — | s/día | constante universal | Segundos de un día de juego |

**Rango de salida:** verdadero o falso; se evalúa en cada paso. Con 0, un aviso se cierra al principio del paso siguiente al de su resolución, antes de sus publicaciones (regla 13), y no hay histéresis (los avisos que oscilan pausarían cada vez que vuelven, salvo el enfriamiento de tiempo). Se mide en tiempo de mundo, no real: la histéresis es del mundo y no depende de la velocidad, y como solo se compara en pasos, es determinista.
**Ejemplo:** `histeresis_resolucion_dias` = 1. Una isla sin causa se resuelve a las 19:00 del día 3 (sus colonos vuelven a tener el destino dentro) y reaparece a las 7:00 del día 4: han pasado 12 h < 24 h, es el mismo aviso, no pausa. Si reaparece a las 20:00 del día 4 (25 h), es una aparición nueva y pausa si no está en el enfriamiento de tiempo (2 días desde la última pausa que causó).

### F3. Punto de vista de una isla sin causa

La fórmula `punto_isla` se define como:

`punto_isla = argmin_{s ∈ isla} ( (x_s − x̄)² + (y_s − ȳ)² )`, con `x̄ = (1/n) Σ x_s`, `ȳ = (1/n) Σ y_s`; empate: el sitio de menor índice.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| s | — | sitios de la isla | — | calculado | Cada sitio de la isla (caminos, regla 8) |
| x_s, y_s | float | 0–tamaño del mapa | m | calculado | Centro del sitio en planta |
| n | int | ≥ 1 | sitios | calculado | Número de sitios de la isla |

**Rango de salida:** un sitio de la isla. Para que el empate sea determinista, las sumas y las distancias se calculan en un orden fijo (por índice de sitio) o con aritmética exacta (→ ADR). Se elige el sitio más cercano al centro de masas, y no el centro mismo, porque en una isla con forma de media luna el centro cae fuera. n ≥ 1 siempre (una isla tiene sitios), así que no hay división por cero.
**Ejemplo:** isla de tres sitios en (10, 10), (12, 10) y (20, 10): centro (14, 10); distancias al cuadrado 16, 4 y 36; el punto de vista es (12, 10).

## Casos límite

- **Si en un paso aparecen varios avisos críticos:** todos entran en la lista; tiempo hace una sola pausa (su caso 2) y Ctrl+Tab los recorre en el orden de la regla 11.
- **Si un aviso crítico aparece y su estado termina antes de que el jugador lo mire:** queda en la lista como «resuelto» hasta cumplir F1 tras su cierre, y siempre en el historial (`partida/tiempo`, caso 17). Si causó una pausa, el indicador de tiempo dice que ya se ha resuelto.
- **Si un emisor publica el fin de un aviso que no está activo** (ya cerrado, o nunca apareció por no ser aparición nueva): se ignora. Es un error del emisor que no cambia nada visible; se registra para depurar.
- **Si un emisor publica un tipo que no está en el catálogo:** no aparece y se registra como error del emisor. Lo evita la validación de datos al arrancar.
- **Si un tipo crítico no declara señal en el mundo:** los datos no validan y la partida no arranca, con un mensaje que nombra el tipo (regla 2).
- **Si la obra causante ya no existe al visitar el aviso** (terminó o se canceló): la vista va al punto guardado al aparecer, y el texto dice «obra terminada» o «obra cancelada» (regla 9).
- **Si lo señalado desaparece** (un colono muere, un tramo se borra): el emisor publica el fin del estado, o lo actualiza (un colono menos en la isla). Si un colono de un aviso de varios ya no existe, la visita lo salta.
- **Si una isla cambia de colonos o de N sin dejar de ser isla:** se actualizan la etiqueta y la entrada; no hay aviso nuevo (regla 14).
- **Si una isla se parte o se une con otra por una obra:** caminos la publica como isla nueva con otra causa; la histéresis no la junta con la anterior (regla 13), así que aparece y pausa.
- **Si una isla aparece y desaparece cada día por los cambios de destino de sus colonos:** la histéresis de F2 la mantiene como el mismo aviso; pausa solo la primera vez (regla 13).
- **Si la isla del agua reaparece en la misma estación compartiendo sitios:** caminos no la publica (su regla 8); no hay nada que hacer aquí.
- **Si tras un corte que no aislaba colonos queda uno aislado más tarde, mientras el tramo sigue cortado:** el `camino_cortado` no vuelve a aparecer ni escala; caminos publica una isla del agua con ese tramo cortado en su borde. El aviso `isla` aparece, es crítico y pausa (si toca), con la vista en el tramo; en el mundo solo se ve la señal de Cortado, sin contorno ni iconos «atrapado»; la ficha de cada colono dice que está aislado y por qué tramo (reglas 6, 14 y 21).
- **Si esa isla tiene varios tramos cortados en su borde:** la vista va al de menor identificador (regla 6).
- **Si un tramo cortado por el agua aísla colonos:** el `camino_cortado` es crítico y pausa (si toca), pero en el mundo solo se ve la señal de Cortado: ni contorno de isla ni iconos «atrapado» (regla 14).
- **Si un tramo se corta sin aislar, se reabre y se vuelve a cortar en la misma estación aislando colonos:** su `camino_cortado` escala a crítico (o aparece crítico si ya estaba Cerrado) y pausa (si toca); una sola vez por tramo y estación (regla 13).
- **Si se reabre un tramo cortado que aislaba colonos:** si la zona se une con la tierra firme, deja de ser isla y su aviso se resuelve. Si la zona resultante sigue siendo isla, hereda el aviso: sigue Activo y crítico, sin pausa, con el texto «tramo reabierto; sigue aislada»; si ya no le queda ningún tramo cortado en su borde, desde ese paso lleva contorno e iconos (regla 14). El aviso conserva su identificador y su clave pasa a ser la de la isla: se resuelve con el fin de la isla, y un corte posterior del tramo es otro `camino_cortado`. Si la isla sigue aislada solo por escalones, sin agua en su borde, su punto de vista sale de F3.
- **Si varios tramos se cortan en el mismo paso y solo juntos aíslan colonos:** es crítico, y hereda la isla, el `camino_cortado` del tramo de menor identificador; los demás son informativos (regla 6).
- **Si el corte crítico de un camino y la inundación crítica que lo cubre llegan en pasos distintos del mismo día:** son dos claves y dos pausas (si las deja el enfriamiento de tiempo); se acepta así (regla 6).
- **Si un crítico ordenado como informativo vuelve a cumplir su condición:** vuelve a ordenarse como crítico, sin anuncio ni pausa (regla 2).
- **Si una isla nueva es «la misma» que dos islas en Resuelto en espera:** vuelve a Activo la de menor identificador (regla 13).
- **Si el agua aísla una zona sin cortar ningún tramo de camino ni pasarela** (su borde es terreno intransitable por el agua): el aviso `isla` lleva contorno e iconos «atrapado» y la vista va al sitio intransitable más cercano (reglas 6 y 14).
- **Si la misma crecida da en días distintos un aviso `isla` del agua y una `inundacion` crítica:** caminos mira el agua de cada sitio en cada paso e hidrología evalúa Inundado una vez al día, así que la isla puede llegar antes. Son dos estados distintos; cada uno pausa si toca, con el enfriamiento de tiempo.
- **Si una crecida inunda en la misma estación sitios de una inundación ya avisada:** es la misma inundación (regla 13). Si la avisada solo cubría terreno y esta cubre algo de la colonia, su aviso escala a crítico y pausa (si toca), una sola vez. Si la avisada ya cubría algo de la colonia, o esta solo cubre terreno, no hay aviso; el agua turbia se ve en el mundo. En la estación siguiente se vuelve a avisar, salvo que su aviso siga vivo (regla 13).
- **Si una inundación activa que solo cubría terreno pasa a cubrir un camino:** escalada: el mismo aviso sube a crítico, se anuncia, se entrega a tiempo y su vista pasa al camino; no hay una segunda entrada (reglas 2, 13 y 21).
- **Si un colono entra a pie en un sitio ya Inundado, o el jugador traza una obra sobre agua:** no cubre nada; no hay escalada (regla 13, «cubrir»).
- **Si el agua desborda sobre una pasarela o un sendero:** no cuentan como cubiertos; la pasarela tiene su Cortado (`camino_cortado`).
- **Si esa inundación deja de cubrir el camino y lo vuelve a cubrir en la misma estación:** no hay aviso; el aviso crítico, si sigue activo, se actualiza (regla 13).
- **Si dos inundaciones avisadas en la estación se unen**, una con la marca «avisada con colonia» y otra sin ella: se funden en una con la marca; sobrevive el aviso vivo más grave (si empatan, el de menor identificador) y el otro, si está vivo, se resuelve con «se unió a»; un aviso Cerrado nunca sobrevive. Aunque la parte que solo cubría terreno pase a cubrir algo de la colonia, no hay escalada (regla 13).
- **Si una inundación informativa activa se une con una crítica activa:** sobrevive la crítica, aunque la informativa tenga menor identificador (regla 13).
- **Si una evaluación da varias inundaciones nuevas:** se tratan en el orden de su menor índice de sitio, que decide sus identificadores y su orden en la lista (regla 13).
- **Si una inundación avisada se parte:** sus partes siguen siendo la misma inundación y su aviso sigue mientras alguna tenga sitios Inundados (regla 13).
- **Si el agua sube y baja sobre terreno vacío varias veces en la estación:** un solo aviso informativo (regla 13).
- **Si una inundación crítica deja de cubrir algo de la colonia sin dejar de estar Inundada** (una crecida de toda la primavera): sigue crítica hasta su fin, sin reaviso; el texto dice «ya no cubre nada de la colonia» y en la lista se ordena como informativa (regla 2).
- **Si el jugador mantiene un embalse (Inundado permanente) de una estación a la siguiente:** su aviso sigue vivo, así que su inundación vuelve a entrar en el registro sin la marca y solo con los sitios que siguen Inundados. No se reavisa, porque sus sitios no pasan a Inundado (regla 13). Si una crecida de la estación nueva toca esos sitios y cubre algo de la colonia, su aviso escala (si era informativo), una vez; si ya era crítico, queda la pregunta 23. Si su aviso ya se había cerrado, la estación nueva lo avisa una vez más.
- **Si una tormenta deja agua en una hondonada que no está conectada con el cauce del río:** ese agua no es Inundado (`agua/hidrologia`, regla 14: Inundado exige agua visible conectada con el cauce), así que no hay aviso; se ve en el mundo como agua.
- **Si el jugador corta un cauce con una presa, o el agua lo corta al acumularse al principio de la partida:** no hay aviso; un cauce cortado no se avisa nunca (regla 1).
- **Si una obra ejecuta un efecto seguro del plan** (pierde una pasarela, deja entrar agua, un acopio corta un camino): no hay aviso propio de la colonia; solo los avisos de estado que resulten (Visión general).
- **Si se resuelve un aviso que está en un grupo por obra:** solo esa línea pasa a «resuelto»; el grupo sigue en la lista mientras le quede algún aviso.
- **Si una obra causa más avisos que caben en su entrada:** la entrada muestra el recuento por tipo («partió 7 caminos») y la visita los recorre todos.
- **Si en un día aparecen muchos avisos con la causa agua** (la primera crecida de primavera), en el mismo paso o en pasos distintos: una entrada por tipo y día (regla 10).
- **Si el jugador pulsa Tab durante un arrastre de cámara o con un campo de texto activo:** cámara y controles ignora la petición (su tabla de estados) o el campo se queda la tecla.
- **Si el jugador pulsa Tab mientras la cámara vuela a otro aviso:** manda la última petición; el vuelo cambia de destino sin saltos (cámara y controles, casos límite). Los dos avisos quedan visitados (regla 9).
- **Si la lista cambia entre dos Tab** (aparece o sale una entrada, cambia un texto o el orden): la siguiente pulsación va al aviso que sigue al último visitado en el orden actual. Solo empieza por el primero si desde la pulsación anterior ha aparecido o ha escalado un aviso crítico, para que el jugador vea antes lo más grave (regla 17).
- **Si el último aviso visitado ya no está en la lista** (caducó o se descartó): Tab va al que ahora ocupa su lugar (regla 17).
- **Si la lista tiene un grupo con varios avisos:** Tab entra en el grupo y visita cada uno; la posición cuenta avisos, no entradas (regla 17).
- **Si el panel de avisos tiene el foco y la lista está vacía:** Intro y Supr no hacen nada; no terminan un trazo ni retiran un plano en cola (regla 17).
- **Si el jugador descarta por error un aviso que sigue vivo:** lo devuelve a la lista desde el historial (regla 20).
- **Si aparecen varios críticos seguidos:** un solo anuncio agrupado, que vuelve a contar `destaque_critico_s` con cada uno (requisitos de interfaz).
- **Si una marca crítica queda detrás de una loma:** la parte tapada se dibuja con otro trazo (requisitos visuales).
- **Si se carga una partida:** los avisos activos al guardar no son apariciones nuevas y no pausan (`partida/tiempo`, Estados). La lista y el historial se ven como al guardar (regla 20).
- **Si el jugador descarta un aviso crítico activo:** sale de la lista, queda en el historial como descartado y su marca sigue en el mundo; si se resuelve y reaparece dentro de su histéresis, no vuelve a la lista ni pausa (regla 18). El contador plegado lo nombra aparte («1 crítico · 5 avisos (1 crítico descartado)») y el indicador de tiempo usa la misma cuenta (requisitos de interfaz).
- **Si se descarta un aviso informativo que después escala:** vuelve a la lista como nuevo y crítico (reglas 2 y 18).
- **Si el juego está en pausa y un emisor publica un aviso:** en pausa no corren pasos, así que solo puede venir de algo fuera de la simulación (ninguno en el MVP). Tiempo lo cubre (su caso 1): se muestra sin cambiar el estado.
- **Si el historial está lleno:** sale el más antiguo que ya no está vivo ni en la lista, aunque fuera crítico. Un aviso vivo o en la lista nunca sale por esto: se sigue en el registro de vivos (regla 20).
- **Si la pausa automática está desactivada y aparecen avisos críticos a 50x:** se anuncian con su prominencia y su sonido; los del mismo paso, con un solo sonido.

## Dependencias

| Especificación | Tipo | Interfaz | Lado contrario |
|---|---|---|---|
| partida/tiempo (aprobada) | Fuerte | Fecha, tiempo de mundo y estado efectivo; aviso de orden rechazada; pausa automática (regla 9) | La lista como débil hacia avisos: «sin avisos, no hay pausa automática. Al especificarla debe fijar la histéresis y el historial». Hecho en las reglas 13 y 20. Ya recoge que la escalada cuenta como aparición para la pausa y que el enfriamiento va por la clave de identidad (su regla 9). Sus Dependencias ya la listan como especificada (borrador, 2026-11-26) |
| interfaz/camara-y-controles (aprobada) | Fuerte | Llevar la vista (regla 7); asignación de Tab, Mayús+Tab, Ctrl+Tab, º y Mayús+º (regla 19) y del panel de avisos con foco (contexto 5) | La lista y ya asigna las acciones de la tabla de Interacción |
| logistica/caminos (aprobada) | Fuerte | Avisos de la regla 16 y estado de islas, atrapados y destinos para las marcas | La lista: fuerte para islas y destinos, débil para el resto. Ya recoge (propagación en modo admin del 2026-11-26): sin vados; tramo cortado por el agua también en un camino, con su señal; pasarela Cortada en el borde = isla del agua; reaviso del corte que pasa a aislar (regla 16); continuidad de la isla tras reabrirse un tramo (regla 8) |
| mundo/terraformacion (aprobada) | Fuerte (es emisor) | Avisos de la regla 15 | La lista como débil («la marca en el mundo basta»), coherente: sus avisos son informativos |
| agua/hidrologia (aprobada) | Fuerte (es emisor) | Inundado (el tramo del cauce cortado no se avisa) | La lista. Ya dice que el tramo del cauce cortado no se avisa nunca (requisitos de interfaz) y que una celda del cauce nunca está Inundado (Estados; la regla 13 tampoco la usa para unir orillas) |
| interfaz/herramientas-de-trazado (aprobada) | Ninguna en esta dirección | Remite a avisos las marcas de isla, «atrapado» y «nadie llega» | La lista como débil |
| interfaz/ciclo-de-luz (borrador) | Débil | Contrato de noche de `partida/tiempo`; el aspecto de sus marcas no depende de la luz, el tono, la niebla ni la hora; las críticas, siempre encima; «nadie llega», con oclusión; el agua no tapa ninguna (su regla 10, con las decisiones del 2026-11-26 tras la segunda revisión) | La lista (sus Dependencias y Referencias cruzadas, 2026-11-26) |
| partida/opciones-y-mods (sin especificación) | Débil | Opción de pausa automática; volumen de avisos; opciones de accesibilidad | Provisional |
| partida/guardado (sin especificación) | Débil | La lista, el historial, los avisos vivos y el registro de inundaciones avisadas de la estación (regla 20) | Provisional |
| colonos/necesidades, colonos/salud, colonos/ciclo-de-vida, construccion/obras, construccion/edificios, agricultura (sin especificación) | Débil (emisores futuros) | Sus avisos, con las reglas 3, 4 y 7 | Lo declararán al especificarse (mapa de sistemas, fila 44) |

## Parámetros (van a data/)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `histeresis_resolucion_dias` | 1 (cubre el ciclo de casa y trabajo de un día; 4 min reales a 1x, 4,8 s a 50x) | 0–5 | Un estado que de verdad vuelve tras días no se reavisa ni pausa | Avisos que oscilan reaparecen y, fuera del enfriamiento de tiempo, pausan | F2; `enfriamiento_pausa_auto_dias` de `partida/tiempo` |
| `vida_lista_dias` | 2 | 0–15 | La lista se llena de avisos resueltos y viejos | A 1x y 5x, avisos que salen antes de leerlos | F1 |
| `vida_lista_min_s` | 60 | 10–600 | A 50x la lista guarda avisos de muchos días | A 50x los avisos salen antes de leerlos | F1 |
| `historial_max_avisos` | 200 | 50–2000 | Coste de memoria y de guardado (el historial se guarda; regla 20) | Se pierden avisos críticos de hace poco | Regla 20 |
| `destaque_nuevo_s` | 3 | 1–10 | El destaque de un aviso informativo nuevo distrae | Un aviso nuevo pasa sin que se note | Requisitos de interfaz |
| `destaque_critico_s` (nuevo) | 6 (provisional; lo ajusta el ux-designer con captura) | 2–20 | El anuncio tapa los controles de tiempo demasiado rato | El anuncio de un crítico pasa sin que se lea | Requisitos de interfaz (anuncio agrupado) |
| `texto_min_px` (nuevo) | Lo fija el ux-designer con captura | — | — | El texto de las entradas y los iconos no se lee | Requisitos de interfaz (accesibilidad) |

El catálogo de tipos (regla 3) también está en `data/`: un registro por tipo con su ID, clase, gravedad (y la condición de la variante crítica), emisor, datos, punto de vista, señal en el mundo, icono y textos. Los modders lo querrán ampliar (regla 3).

## Requisitos visuales y sonoros

Mientras se use greybox, esto describe qué debe leerse, no el arte final.

- **Marcas de estado que dibuja esta especificación** (reglas 14 a 16): contorno de isla, icono «atrapado» (con «sin salida» para el rescate fallido) y «nadie llega».
  - Se distinguen sin color: el contorno de isla es **grueso y discontinuo con etiqueta**; los iconos llevan forma propia y texto. El contorno de isla no se debe confundir con la silueta discontinua de una parte Ajustada del plano (`interfaz/herramientas-de-trazado`, regla 3): la de Ajustada es fina, sin etiqueta y solo con una herramienta abierta; la de isla es gruesa, con etiqueta y se ve siempre. La forma concreta la propone el art-director.
  - Siguen la convención de herramientas para la distancia: a lo lejos, cuando un patrón ya no se lee, se cambia por un contorno grueso más el icono, con tamaños mínimos en píxeles.
  - Se ven de noche: cumplen el contrato de `partida/tiempo` (requisitos visuales) que recoge `interfaz/ciclo-de-luz`: los estados críticos se distinguen de noche y con la luz fija. Las marcas de esta especificación se dibujan sin sombreado: su aspecto no depende de la luz, el tono, la niebla ni la hora (`interfaz/ciclo-de-luz`, regla 10; requisito de aspecto, decisión del usuario del 2026-11-26).
  - No destellan más de 3 veces por segundo; el pulso de llegada de la cámara tampoco.
  - **Qué las tapa** (`interfaz/ciclo-de-luz`, regla 10; decisiones del usuario, 2026-11-26):
    - el contorno de isla y los iconos «atrapado» (también «sin salida») son marcas de estados críticos y se ven **siempre encima**: el agua, el terreno, la vegetación y los edificios no los tapan;
    - «nadie llega» es una marca no crítica (su aviso es informativo): el terreno, la vegetación y los edificios la pueden tapar;
    - **el agua nunca tapa ninguna marca,** crítica o no (decisión del usuario tras la segunda revisión de ciclo de luz; antes, las no críticas «sí quedaban tapadas» por el agua). Así se lee sobre el agua, por ejemplo, la marca de tramo bajo agua de terraformación.
  - **Marca crítica detrás de una loma** (decisión del usuario, 2026-11-26, tras la segunda revisión): la parte de una marca siempre encima que el terreno taparía se dibuja con un trazo distinto del de la parte visible, para que no parezca estar sobre la ladera más cercana. El trazo lo propone el art-director; no depende solo del color.
- **Señales que no dibuja esta especificación** y que sus avisos nombran: la señal de Cortado (caminos), las marcas de obra (terraformación, herramientas), el agua turbia de Inundado (hidrología).
- **Llegada de la vista:** el pulso de cámara y controles (su requisito visual) y el resalte de lo señalado mientras dura.
- **Lo que necesita la vista:** de caminos, por isla, sus sitios (para el contorno), su causa y los tramos cortados por el agua de su borde (la isla del agua con alguno no lleva contorno ni iconos; regla 14), sus colonos con destino fuera y N; los colonos sin salida; los destinos inalcanzables. De cada aviso, los datos de la regla 4. Del tiempo, la fecha y el estado efectivo.
- **Coste:** el contorno de una isla grande y muchos iconos «atrapado» deben caber en el presupuesto de la presentación; → ADR de render.
- **Sonido:** un aviso crítico nuevo tiene un sonido propio y claro, uno solo por paso aunque aparezcan varios; los informativos, ninguno o uno muy discreto (P). Ningún sonido es la única señal de un aviso. En pausa automática el ambiente se atenúa (tiempo). Lo especifica el sound-designer.

## Requisitos de interfaz

- **Lista de avisos:** un panel plegable en un borde de la pantalla, que no tapa los controles de tiempo. Plegado, muestra dos contadores con texto: avisos críticos activos en la lista (sin los que se ordenan como informativos, regla 2) y avisos informativos en la lista, contando cada aviso de un grupo («2 críticos · 5 avisos»). Si hay críticos activos descartados, lo añade aparte: «2 críticos · 5 avisos (1 crítico descartado)» (decisión del usuario, 2026-11-26, revisión de diseño). Desplegado, una entrada por aviso o grupo, en el orden de la regla 11:
  - icono del tipo (forma, no solo color) y la palabra «crítico» en los críticos, también en un crítico ordenado como informativo (sigue siendo crítico, regla 2), junto a su texto «ya no cubre nada de la colonia» o «ya no aísla a nadie»;
  - el texto con la causa y lo que señala, y la fecha (año, estación, día; la hora solo si la tiene el aviso);
  - el estado: «nuevo», sin marca si está visitado, «resuelto» con su fecha; y, en un crítico que no pausó, «no ha pausado» con su motivo (enfriamiento u opción desactivada);
  - en un grupo, una línea por tipo con su recuento, plegable (regla 10);
  - en un aviso escalado, una línea con su estado anterior y su fecha («avisada como terreno el día 4»);
  - botones: ir (visitar), ficha de lo señalado (si tiene) y descartar.
  - Un botón «descartar resueltos» y otro para abrir el historial.
- **Aparición:**
  - un **aviso crítico** nuevo se anuncia junto a los controles de tiempo con su texto (en la jerarquía de `partida/tiempo`: primero el estado y la causa de la pausa automática) y con su sonido. Si pausa, el indicador de tiempo dice qué aviso la causó y Ctrl+Tab lo visita;
  - **un solo anuncio agrupado** (decisión del usuario, 2026-11-26, tras la segunda revisión): si hay más de un crítico que anunciar, el anuncio los agrupa con su número («3 avisos críticos») y el texto del primero en el orden de la regla 11. Dura `destaque_critico_s` reales; un crítico que aparece mientras dura se suma al anuncio y la duración vuelve a empezar. No hay pila de anuncios;
  - un **aviso informativo** nuevo entra en la lista y destaca su entrada y el contador durante `destaque_nuevo_s`; no abre la lista, no mueve la cámara, no pide nada (D31, pilar 2).
- **Tras una pausa automática** (tiempo, requisitos de interfaz): los avisos que la causaron siguen accesibles junto a los controles, con su número, hasta que se visitan o hay otra pausa automática; Ctrl+Tab los recorre todos. Si alguno ya se ha resuelto, lo dice.
- **Historial:** una lista del más reciente al más antiguo (regla 20), con filtro por tipo y por gravedad, con la misma información que la entrada más la fecha de fin, si pausó y si se descartó. Desde él se visita cualquier aviso, y un descartado que sigue vivo se devuelve a la lista con «devolver a la lista».
- **Estados vacíos:** la lista sin avisos, desplegada, dice «No hay avisos» y el contador plegado, «0 avisos»; el historial sin avisos dice «Aún no hay avisos en el historial»; con un filtro que no deja ninguno, «Ningún aviso con este filtro», y un botón para quitar el filtro.
- **Carga:** el indicador de tiempo dice cuántos avisos críticos están activos (tiempo, requisitos de interfaz) con la misma cuenta que el contador de la lista: los de la lista y, aparte, los descartados.
- **Accesibilidad:** nada solo por color (forma, icono y texto en todo); texto legible: con una altura de letra de al menos `texto_min_px` píxeles lógicos (a la escala de interfaz por defecto) y el contraste de texto de WCAG 2.1 AA (4,5:1) sobre su fondo; todos los textos traducibles, también los que llevan números; cada acción con un control en pantalla además de su tecla; sin destellos de más de 3 por segundo; el sonido nunca es la única señal. Una opción para reducir el movimiento (pulsos y destaques) es de `partida/opciones-y-mods` (P).
- **Ayuda:** cada control muestra su acción y su tecla al pasar el cursor.

📌 Interfaz: el ux-designer debe concretar con capturas el panel de la lista, el historial y el anuncio del aviso crítico junto a los controles de tiempo antes de las historias. El art-director propone la forma del contorno de isla y de los iconos «atrapado» y «nadie llega».

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| partida/tiempo | Regla 9 (pausa automática, enfriamiento por aviso, guarda); regla 8 (orden rechazada); regla 12 (fases del paso, fase 6); Estados (avisos activos al cargar); caso 17 (historial); requisitos de interfaz (indicador, Ctrl+Tab, aviso agrupado); `enfriamiento_pausa_auto_dias` | Reglas 13, 17, 19-21; F1, F2 |
| logistica/caminos | Regla 8 (islas, tierra firme, isla del agua, isla sin causa, destino inalcanzable, rescate); regla 9 (Cortado); regla 12 (partido, bloqueado); regla 16 (avisos, orden de emisión); requisitos visuales (marcas de estado) | Reglas 6, 11, 13-16 |
| mundo/terraformacion | Regla 12 (escalón abierto); regla 15 (estados críticos, un aviso por encargo y causa, `dias_atasco_aviso`, aviso en el acto) | Regla 6 |
| agua/hidrologia | Regla 6 (el agua no es una entidad); regla 14 y Estados (Inundado; el tramo del cauce cortado no se avisa); requisitos de interfaz (avisos solo del estado actual) | Reglas 1, 6, 13 |
| interfaz/herramientas-de-trazado | Regla 3 (avisos del plano, fuera de aquí; silueta de Ajustada); «Cómo se ven reemplazo, partido e islas»; convención de distancia de las marcas | Visión general; regla 14; requisitos visuales |
| interfaz/camara-y-controles | Regla 7 (llevar la vista, pulso de llegada); regla 15 (contextos y condiciones); regla 19 (Tab, Mayús+Tab, Ctrl+Tab, º y Mayús+º; contexto 5, panel de avisos con foco); casos límite (dos peticiones seguidas) | Reglas 9, 17; Interacción |
| interfaz/ciclo-de-luz | Contrato de noche y de luz fija; regla 10 (aspecto de las marcas independiente de la luz, el tono, la niebla y la hora; las críticas, siempre encima; el agua no tapa ninguna marca) | Regla 16; requisitos visuales |

## Pendiente de arquitectura (→ ADR)

- **Dónde viven los avisos:** la simulación emite sucesos y estados (aparición, actualización, fin) de forma determinista; si la identidad, la histéresis (F2) y la entrega a tiempo de la fase 6 son de la simulación o de la presentación. F2 solo usa tiempo de mundo y puede ser cualquiera de las dos; F1 usa tiempo real y es de la presentación.
- **Identidad de los avisos:** las claves de cada tipo (tramo, encargo, destino, conjunto de sitios), el identificador propio de cada aviso (regla 4) y cómo se compara «comparte algún sitio» sin recorrer islas enteras en cada paso. Para la inundación: la vecindad (la de caminos), el cálculo de las componentes solo a partir de los sitios que cambian a Inundado, y el registro de la estación (la unión de sitios de cada inundación avisada, su aviso, su marca «avisada con colonia», la fusión y la partición; regla 13), por ejemplo como unión-búsqueda con una etiqueta por sitio, acotado por el número de sitios del mapa (8 km). Para el corte de un tramo, el registro de tramos avisados de la estación con su marca «avisado aislando» es de caminos (dueño; su regla 16).
- **Registro de avisos vivos:** los Activos y Resueltos en espera se siguen aparte del historial (regla 20), para que el límite del historial no rompa su histéresis.
- **Guardado:** la lista, los últimos `historial_max_avisos` del historial, los avisos vivos (también los Resueltos en espera) y el registro de inundaciones avisadas de la estación, con su unión y su marca «avisada con colonia», se guardan (regla 20, decidido; el registro, decisión del usuario del 2026-11-26 tras la segunda revisión). Falta decidir el formato y el tope de memoria del registro, que se miden en el spike R-04. El registro de tramos cortados avisados con su marca «avisado aislando» es de caminos (su regla 16), que lo guarda; avisos solo lo lee.
- **Mods:** cómo declara un mod sus tipos en el catálogo (también críticos, con la validación de la regla 2; regla 3, decidido) y cómo los emite un mod de código por `TheGrass.ModApi`.
- **Render:** coste del contorno de islas grandes y de muchos iconos a distancia (convención de herramientas), dentro del presupuesto del spike R-06.
- **Textos:** plantillas traducibles con parámetros (números, nombres de colonos, identificadores de obra).
- **Orden total de emisión** entre emisores de la misma fase, para la regla 11.

## Preguntas abiertas

Una abierta, la 23 (al final). Las diez que dejó la redacción las cerró el usuario el 2026-11-26; se conservan para la trazabilidad. Las decisiones de la primera revisión de diseño (2026-11-26) van en las 11 a 22.

1. **¿Qué Cortado es crítico?** (regla 6, regla 21, casos límite): cerrada por decisión del usuario (2026-11-26), opción b: solo es crítico (y solo pausa) el Cortado de un vado o una pasarela que deja colonos aislados; los demás, informativos. Aplicado en las reglas 6 y 21 y en Casos límite. Ya no es pregunta abierta. Sin vados desde la revisión de diseño: vale para todo tramo cortado por el agua (pregunta 16).
2. **¿Es crítico el destino inalcanzable?** (regla 6): cerrada por decisión del usuario (2026-11-26), opción a: informativo. Aplicado en la regla 6. Ya no es pregunta abierta.
3. **¿Es crítica la inundación?** (regla 6): cerrada por decisión del usuario (2026-11-26), opción b: pausa solo si cubre algo de la colonia (un camino, una obra, un acopio o un colono); informativa si solo cubre terreno. Aplicado en las reglas 6 y 21 y en Casos límite. Ya no es pregunta abierta. Completada por otra decisión del usuario (2026-11-26): una inundación avisada esa estación (o activa) que solo cubría terreno y pasa a cubrir algo de la colonia se vuelve a avisar como crítica, una sola vez por inundación y estación. Aplicado en las reglas 6, 8, 13 y 21, Estados, Cadencias, Casos límite y Pendiente de arquitectura. Desde la revisión de diseño, ese reaviso es una escalada del mismo aviso (pregunta 12) y «cubrir» se precisa en la pregunta 14.
4. **Cadencia de los avisos del agua de hidrología** (regla 6): cerrada por decisión del usuario (2026-11-26), con un cambio sobre las opciones: un cauce cortado no se avisa nunca, porque el cauce no es una entidad sino la consecuencia de la orografía y el agua, y cortarlo puede ser intencionado (una presa) o normal al acumularse el agua al principio de la partida; se quita del catálogo el aviso de tramo del cauce cortado. Las inundaciones se avisan como mucho una vez por estación: una inundación que comparte algún sitio con otra ya avisada en esa estación no se vuelve a avisar. Aplicado en las reglas 1, 6 y 13, Cadencias, Interacción, Casos límite, Dependencias, Requisitos visuales, Referencias cruzadas y Pendiente de arquitectura. Ya no es pregunta abierta.
5. **Iconos «atrapado» en la isla que crea un Cortado** (reglas 6 y 14): cerrada por decisión del usuario (2026-11-26), opción b: los colonos de esa isla no llevan el icono «atrapado» ni hay contorno de isla; solo se ve la señal de Cortado. Aplicado en Fantasía del jugador, reglas 6 y 14 y Casos límite. Ya no es pregunta abierta. Completada por otra decisión del usuario (2026-11-26): vale también para la isla del agua que aparece más tarde, mientras el tramo sigue Cortado (criterio: isla del agua con algún tramo Cortado en su borde); su aviso `isla` sigue siendo crítico y pausa por su cuenta, con la vista en ese tramo (el de menor identificador). Aplicado en las reglas 6, 14 y 21, Requisitos visuales y Casos límite.
6. **Mayús+Tab** (regla 17): cerrada por decisión del usuario (2026-11-26), opción a: Mayús+Tab es siempre «siguiente aviso de la colonia», también con una herramienta abierta; no hay «anterior» y no cambia nada aprobado. Aplicado en la regla 17. Ya no es pregunta abierta.
7. **¿Se guarda el historial?** (regla 20; `partida/guardado`): cerrada por decisión del usuario (2026-11-26), opción a: el historial se guarda con la partida (los últimos `historial_max_avisos`, 200) junto con la lista; al cargar se ve lo mismo que al guardar. Aplicado en la regla 20, Interacción, Casos límite, Dependencias, Parámetros y Pendiente de arquitectura. Ya no es pregunta abierta.
8. **Descartar un aviso crítico activo** (regla 18, Estados): cerrada por decisión del usuario (2026-11-26), opción a: se puede; pasa al historial, la marca del mundo sigue y no vuelve a la lista si reaparece dentro de su histéresis. Aplicado en la regla 18, Estados y Casos límite. Ya no es pregunta abierta.
9. **¿Avisos de la colonia para el efecto seguro del plan?** (Visión general): cerrada por decisión del usuario (2026-11-26), opción a: la pasarela que se perderá, el agua que entrará con la apertura y el acopio que corta un camino se quedan solo en el plano de herramientas; no dan aviso de la colonia. Aplicado en Visión general, Interacción y Casos límite. Ya no es pregunta abierta.
10. **¿Puede un mod declarar avisos críticos?** (regla 3): cerrada por decisión del usuario (2026-11-26), opción a: sí, con la misma validación (señal en el mundo obligatoria e histéresis). Aplicado en la regla 3 y en Pendiente de arquitectura. Ya no es pregunta abierta.
11. **Crítica que deja de cumplir su condición** (interpretación de avisos-d2): cerrada por el usuario (2026-11-26, revisión de diseño): la gravedad se fija en la aparición o la escalada y no baja; el texto lo dice y se ordena como informativa. Generalizado a toda variante. Regla 2, regla 11, Estados, Casos límite, Requisitos de interfaz.
12. **Inundación que pasa a crítica** (interpretación de avisos-d2): cerrada por el usuario (2026-11-26, revisión de diseño): un solo aviso que escala, no dos entradas con «pasó a crítico». Reglas 2, 8, 13, 18 y 21, Estados.
13. **Isla que sigue tras reabrirse el tramo** (interpretación de avisos-d2): cerrada por el usuario (2026-11-26, revisión de diseño): hereda el aviso que la cubría, sin pausa, con «tramo reabierto; sigue aislada»; contorno e iconos si ya no le queda tramo cortado. Regla 14, Estados, Casos límite. Propagada a caminos (su regla 8; modo admin, 2026-11-26).
14. **Qué es «cubrir»** (precisa la pregunta 3): cerrada por el usuario (2026-11-26, revisión de diseño): solo lo que queda cubierto porque sus sitios pasan a Inundado; un colono solo si su sitio queda intransitable por el agua; sin pasarelas ni senderos. Regla 13, Casos límite.
15. **Embalse permanente:** cerrada por el usuario (2026-11-26, revisión de diseño): al cambiar de estación, las inundaciones de aviso vivo vuelven a entrar en el registro; no se reavisa. Regla 13, Cadencias, Casos límite.
16. **Sin vados:** decisión del usuario (2026-11-26, revisión de diseño): el vado deja de existir (da por hecho que el lecho es una entidad); un camino que cruza el agua es un camino normal, y `camino_cortado` pasa a ser «tramo cortado por el agua» (pasarela Cortada o camino con algún sitio intransitable por el agua), con lo ya decidido. Reglas 6, 13, 14 y 21, Fantasía, Casos límite. Propagación a caminos, herramientas de trazado y terraformación (informe).
17. **Corte que vuelve a cortarse y ahora aísla:** cerrada por el usuario (2026-11-26, revisión de diseño): una única escalada a crítico por tramo y estación. Reglas 6, 13 y 21. Propagada a caminos (su regla 16; modo admin, 2026-11-26).
18. **Contador con críticos descartados:** cerrada por el usuario (2026-11-26, revisión de diseño): cuenta los de la lista y nombra aparte los descartados; el indicador de tiempo usa la misma cuenta. Regla 18, Requisitos de interfaz.
19. **Tab:** cerrada por el usuario (2026-11-26, revisión de diseño): recuerda la última visitada; vuelve a la primera solo si ha aparecido o escalado un crítico; «aviso 3 de 7». Regla 17, Casos límite.
20. **Grupos por obra:** cerrada por el usuario (2026-11-26, revisión de diseño): una línea por tipo con recuento; posición y gravedad por su aviso más grave y activo. Regla 10, Requisitos de interfaz.
21. **Historial y visitado:** cerrada por el usuario (2026-11-26, revisión de diseño): el aviso entra en el historial al aparecer, con un registro aparte de vivos; queda visitado al pedir la visita. Reglas 9, 19 y 20, Estados.
22. **Agrupación del agua:** cerrada por el usuario (2026-11-26, revisión de diseño): por tipo y día de juego, no por paso. Regla 10, Casos límite.

Decisiones del usuario sobre la segunda revisión (2026-11-26, sesión avisos-rev2; aplicadas en la sesión aplicar-rev2, registro en `revisiones.md`). Eligió la opción recomendada en todas:
- **Fusión:** sobrevive el aviso vivo más grave y, si empatan, el de menor identificador; los Cerrados solo aportan sitios y marca (regla 13).
- **Herencia de la isla:** conserva el identificador; su clave pasa a ser la de la isla y el tramo queda libre (regla 14).
- **Embalse:** al cambiar de estación vuelve a entrar sin la marca y solo con los sitios que siguen Inundados (regla 13).
- **Desempates:** dos tramos que juntos aíslan, el de menor identificador; inundaciones nuevas por su menor índice de sitio; el crítico ordenado como informativo que vuelve a cumplir su condición, sin anuncio; dos islas en espera, la de menor identificador; isla heredada sin agua en su borde, F3; corte e inundación críticos del mismo camino en pasos distintos del mismo día, dos pausas (reglas 2, 6, 13 y 14).
- **«Cubrir» un colono:** se mantiene la pregunta 14, con una nota de que es raro (regla 13).
- **«Nadie llega»:** marca no crítica, con oclusión del terreno; se ve de noche (regla 16). Y, por la decisión 4(a) de ciclo de luz, el agua nunca tapa ninguna marca (requisitos visuales).
- **Tab:** recorre avisos, no entradas; la posición cuenta avisos (regla 17).
- **Panel con foco:** entrada seleccionada al tomar el foco; Intro y Supr nunca pasan a otros controles (regla 17, Acciones).
- **Anuncio crítico:** uno solo agrupado, con `destaque_critico_s` (requisitos de interfaz).
- **Historial:** del más reciente al más antiguo, con «devolver a la lista» (regla 20).
- **Marca detrás de una loma:** la parte tapada, con otro trazo (requisitos visuales).
- **Sucesos:** se ordenan como activos mientras están en la lista (regla 11).
- **Registro de la estación:** se guarda; formato y tope, ADR y spike R-04 (regla 20).
- **Pendientes menores:** estados vacíos, «legible» con `texto_min_px` y contraste AA, «crítico» en el crítico ordenado como informativo, aviso de la pausa junto a los controles, dueño del registro de tramos (caminos).

Abierta tras aplicar las decisiones:
23. [PREGUNTA] **Embalse con aviso ya crítico en la estación nueva** (regla 13, Cambio de estación): si su inundación vuelve a cubrir algo de la colonia por una crecida, ¿se anuncia y se entrega a tiempo como una escalada (puede pausar) o solo vuelve a ordenarse como crítico sin anuncio (regla 2)?
