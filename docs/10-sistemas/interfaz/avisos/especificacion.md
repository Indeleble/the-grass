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

Los avisos de la colonia: lo que los sistemas de la simulación dicen al jugador cuando algo **ya pasa** (un vado cortado, colonos atrapados en una isla, una obra parada). Esta especificación fija el catálogo de avisos (quién los emite, cuáles son críticos, qué datos llevan y adónde llevan la vista), su ciclo de vida (aparece, se agrupa, se visita, se descarta, se resuelve solo), la lista y el historial, las marcas de estado que dibuja en el mundo (isla, «atrapado», «nadie llega») y el contrato con la pausa automática de `partida/tiempo`. No decide cuándo pasa un estado: eso es del sistema que lo emite. Un aviso nunca es el único sitio donde se ve un estado crítico: el mundo lo muestra antes, y el aviso lleva la vista allí.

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

Sin avisos, un jugador a 50x no se enteraría de que cuatro colonos han quedado atrapados en una plataforma, ni de que la crecida de primavera ha cortado el único vado hacia el campo. Con avisos que predicen, o que viven solo en un panel, el juego dejaría de mostrarse en el mundo y pasaría a jugarse en una bandeja de entrada. Este subsistema está entre esos dos extremos.

Qué **no** es de esta especificación:
- **Los avisos del plano** (`interfaz/herramientas-de-trazado`, reglas 3 a 5): lo que el resumen del plano dice antes de confirmar, también el efecto seguro del plan (la pasarela que se perderá, el agua que entrará con la apertura, «intransitable ahora», el acopio que cortará un camino). Se quedan solo en el plano de la herramienta y no dan aviso de la colonia, ni antes ni cuando la obra los ejecuta (decisión del usuario, 2026-11-26; Preguntas abiertas, 9). Cuando pasan, los cubren los avisos de estado del catálogo si los hay (el camino partido, la isla, el sitio Inundado).
- **Cuándo pasa un estado** ni su histéresis física (la de Cortado, la del agua de un sitio): es del emisor.
- **La mecánica de la pausa automática**, su enfriamiento por aviso y la guarda contra el reflejo: son de `partida/tiempo`, regla 9, y aquí solo se citan.
- **Las marcas de obra** (en cola, confirmado sin empezar, obra parada, bloqueado, Cerrando, reemplazo, hueco de un Partido, nodo suelto): son de herramientas, caminos y terraformación.
- **Las fichas** de cada objeto: el aviso enlaza a ellas, no las define.

## Fantasía del jugador

El jugador mira el valle, no una bandeja de mensajes. Cuando algo serio pasa, el juego se detiene un instante, le lleva la mirada al sitio y le deja verlo: el agua que ha subido sobre el vado, los cuatro colonos parados en la plataforma con el contorno de la isla a su alrededor. El aviso no le dice qué hacer ni le reprocha nada; le dice «esto ha pasado, aquí». Lo demás (una obra que espera a que baje el agua, un camino que una excavación ha partido) se anota sin interrumpir y desaparece solo cuando deja de ser verdad.

Momento de juego que sirve de prueba (P): primera primavera a 5x. La crecida corta el vado que une el campamento con la ladera donde trabajan tres colonos. El juego pausa, el indicador dice «Pausa automática: vado cortado, 3 colonos aislados». Ctrl+Tab lleva la vista al vado: la barrera de Cortado y el agua turbia por encima; al otro lado, la ladera donde trabajan los tres colonos. La señal de Cortado basta: esos colonos no llevan icono ni contorno (regla 14). El jugador decide esperar a que baje el agua o trazar una pasarela más arriba. Reanuda. Dos días después el agua baja; el aviso pasa a «resuelto» en la lista y desaparece al rato sin que nadie lo toque.

Pilares: el principio transversal (el mundo muestra, el aviso confirma y lleva la vista), el pilar 2 (el jugador responde creando condiciones, no despachando mensajes) y el pilar 5 (los atrapados son personas concretas que se ven en el mundo). Enfoque elegido por esta sesión sin consulta, marcado (P): el usuario puede cambiarlo.

## Diseño detallado

### Reglas

**A. Qué es un aviso**

1. **Aviso de la colonia.** Un aviso dice algo que ya pasa o que acaba de pasar, nunca lo que podría pasar (criterio del usuario, 2026-11-25). Hay dos clases:
   - **de estado**: vale mientras dura un estado del mundo (un tramo Cortado, una isla, una obra parada). El emisor publica su aparición y su fin;
   - **de suceso**: un hecho puntual sin estado que dure (una orden rechazada, un camino partido). El emisor solo publica su aparición.
   Ningún sistema emite avisos de una masa de agua como objeto (charca, lago o río con nombre, «a punto de secarse», «se ha secado», «lago desbordado»): el agua no es una entidad (`agua/hidrologia`, regla 6). Sí hay avisos del estado de los sitios (Inundado). Un cauce cortado no se avisa nunca: el cauce no es una entidad sino la consecuencia de la orografía y el agua, y cortarlo puede ser intencionado (una presa) o normal (el agua que se acumula al principio de la partida) (decisión del usuario, 2026-11-26; Preguntas abiertas, 4). Se ve en el mundo, con el lecho a la vista (hidrología).
2. **Gravedad.** Cada tipo de aviso es **crítico** o **informativo**; la gravedad es del tipo, no de cada aviso, salvo las variantes de la regla 6 que dependen de un dato del propio aviso (por ejemplo, un Cortado que aísla colonos).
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
   - un **texto** generado con la plantilla del tipo y esos datos («Vado cortado: agua 0,7 m sobre el vado · 3 colonos aislados»).
5. **Avisos del estado, nunca de la predicción.** Esta especificación no admite en el catálogo ningún tipo predictivo (crecida, dique, margen de una pasarela, «se cortará», «se inundará», «se secará»). No propone excepciones. Si un sistema futuro las necesita, las plantea como pregunta y las decide el usuario (criterio del usuario, 2026-11-25).

**B. Catálogo**

6. **Tabla de tipos.** Los emisores deciden **cuándo** se emite (su regla, que se cita); esta tabla decide la gravedad, la identidad, adónde lleva la vista y qué se ve en el mundo. Las gravedades de `camino_cortado`, `destino_inalcanzable` e `inundacion`, y la cadencia de `inundacion`, son decisiones del usuario del 2026-11-26 (Preguntas abiertas, 1 a 4).

   | ID | Emisor y regla | Clase | Gravedad | Identidad (mismo aviso) | Causa · lo que señala | Punto de vista | Señal en el mundo |
   |---|---|---|---|---|---|---|---|
   | `camino_cortado` | `logistica/caminos`, reglas 9 y 16: un vado o una pasarela pasa a Cortado; solo la primera vez de cada estación | Estado | Informativo; **crítico solo si aísla colonos** (la isla que crea el agua al cortar se avisa como Cortado, caminos regla 8; decisión del usuario, 2026-11-26) | El tramo | Agua · el tramo, la profundidad del agua sobre él y, si aísla colonos, la zona aislada y sus colonos con destino fuera | El centro del tramo | Solo la señal de Cortado de caminos (barrera o hito); aunque aísle colonos, ni contorno de isla ni icono «atrapado» (caminos, regla 8; decisión del usuario, 2026-11-26) |
   | `camino_partido` | Caminos, reglas 12 y 16: una obra ajena sin «respetar caminos» parte un camino | Suceso | Informativo | — | La obra · el camino y sus restos | El hueco (el punto medio de la parte pisada) | El hueco en el mundo; su marca de obra, con herramienta abierta o mientras la obra está en ejecución (herramientas, «Cómo se ven…») |
   | `camino_bloqueado` | Caminos, reglas 12 y 16: un tramo (o la obra nueva de uno En reemplazo) pasa a Bloqueado; solo la primera vez | Estado | Informativo | El tramo | La obra que lo causa · el tramo y el motivo | El tramo bloqueado | Marca de obra Bloqueado (herramientas; terraformación, regla 15) |
   | `rescate_fallido` | Caminos, regla 8: los rescates fallidos de un paso, juntos; solo la primera vez por colono | Estado | **Crítico** | El paso de aparición | La obra, el agua o ninguna · los colonos sin salida | El primer colono (menor identificador); repetida, recorre los demás | Icono «atrapado» con el texto «sin salida» en cada colono (regla 15) |
   | `isla` | Caminos, reglas 8 y 16: una zona conectada que no es tierra firme con colonos cuyo destino está fuera; una vez mientras exista; la isla del agua, como mucho una vez por estación | Estado | **Crítico** | La isla (caminos: cambia si se une o se parte); para la histéresis, regla 13 | La obra, el agua o ninguna · la zona, sus colonos atrapados y su número | Con obra: la obra que la causó (decisión del usuario, 2026-11-25). Del agua con algún tramo Cortado en su borde: el centro de ese tramo; con varios, el de menor identificador (decisión del usuario, 2026-11-26). Del agua sin tramo Cortado en su borde: el sitio intransitable por el agua más cercano a la isla (caminos, regla 8). Sin causa: la propia isla (F3) | Contorno grueso discontinuo con «isla · N atrapados» e icono «atrapado» en sus colonos (regla 14). La isla del agua con algún tramo Cortado en su borde, solo la señal de Cortado de ese tramo: ni contorno ni iconos (regla 14; decisión del usuario, 2026-11-26) |
   | `destino_inalcanzable` | Caminos, reglas 8 y 16: un destino de colonos de tierra firme que está fuera de ella; uno por destino, mientras siga | Estado | Informativo (decisión del usuario, 2026-11-26) | El destino | Ninguna o la obra · el destino y cuántos colonos lo buscan | El destino | Marca «nadie llega» sobre el destino (regla 16) |
   | `obra_parada` | `mundo/terraformacion`, regla 15, y caminos, regla 6: un tramo de terreno o una obra de camino lleva más de `dias_atasco_aviso` días bajo agua, esperando tierra o esperando material; o falta tierra o material en todo el valle (en el acto) | Estado | Informativo | El encargo (o el tramo de camino) y la causa: un aviso por encargo y causa (terraformación, regla 15) | El agua o la falta de existencias · el encargo, sus tramos parados y el motivo | El tramo parado de menor identificador | Marca de obra parada con su icono y patrón (terraformación, regla 15) |
   | `escalon_abierto` | Terraformación, reglas 12 y 15: un borde queda como escalón abierto | Estado | Informativo | El escalón (su borde) | El motivo (agua, sin tierra, entre caminos, talud que no aterriza, lo que pisaría) · el borde | El punto medio del borde | La cara vertical de tierra, que es terreno; su marca, solo con una herramienta de terreno abierta (terraformación, regla 12) |
   | `encargo_bloqueado` | Terraformación, regla 15: un encargo pasa a Bloqueado; solo la primera vez | Estado | Informativo | El encargo | La obra que lo causa · el encargo y el motivo | El encargo bloqueado (la celda de menor índice de las que lo hacen no construible) | Marca de obra Bloqueado sobre su huella y sobre esas celdas (terraformación, regla 15) |
   | `orden_rechazada` | `partida/tiempo`, regla 8: una orden del jugador deja de ser válida al aplicarse; las de un mismo paso, agrupadas | Suceso | Informativo (decisión del usuario, 2026-11-25) | El paso | Tiempo · las órdenes y su motivo | La primera orden en el orden de aplicación; repetida, recorre las demás (tiempo, requisitos de interfaz) | Ninguna: no hay estado |
   | `inundacion` | Hidrología, regla 14 y Estados: sitios que pasan a Inundado. Como mucho una vez por estación, salvo un único reaviso crítico: no se avisa una inundación que es «la misma» que otra ya avisada en esa estación, excepto la primera vez que esa inundación, avisada solo con terreno, pasa a cubrir algo de la colonia (regla 13; decisiones del usuario, 2026-11-26) | Estado | Informativo; **crítico solo si cubre algo de la colonia**: un camino, una obra, un acopio o un colono (decisión del usuario, 2026-11-26). La gravedad se fija en la aparición | La inundación de la estación (regla 13): el conjunto de sitios Inundados conectados, que es «la misma» que una ya avisada si comparte algún sitio con ella | Agua · los sitios y lo de la colonia que cubren (caminos, obras, acopios, colonos; lo que añadan los sistemas futuros, por la regla 7) | Lo de la colonia cubierto de menor identificador; si no cubre nada, el sitio Inundado de menor índice | Agua turbia sobre suelo que no es cauce (hidrología, requisitos visuales) |

   No hay tipo de aviso de tramo del cauce cortado (regla 1; decisión del usuario, 2026-11-26).

   El aviso de la colonia que da tiempo al intentar reanudar durante la guarda no es un aviso de este catálogo: es un texto del indicador de tiempo (`partida/tiempo`, regla 9).
7. **Avisos futuros** (sin especificación de su emisor; mapa de sistemas, fila 44). Escasez de agua o comida (`colonos/necesidades`), enfermedad y epidemia (`colonos/salud`), muerte de un colono (`colonos/ciclo-de-vida`), daños por inundación (`construccion/obras`, `construccion/edificios`), plagas (`agricultura`). Cada especificación propone sus tipos con la tabla de la regla 6 y las reglas de esta especificación: estado y no predicción (un colono con sed es un estado; «la comida se acabará en 3 días» es una predicción), señal en el mundo si es crítico, identidad e histéresis. Hasta entonces no forman parte del catálogo.

**C. Ciclo de vida**

8. **Aparición.** Un aviso aparece en el paso en que el emisor lo publica. Si su identidad coincide con un aviso que sigue activo o con uno Resuelto en espera (regla 13), no hay aparición nueva: el aviso existente se actualiza (sus datos y su texto) o vuelve a Activo. La única excepción es el reaviso crítico de una inundación (regla 13). Solo una aparición nueva de un aviso crítico cuenta para la pausa automática (`partida/tiempo`, regla 9: «salta por aparición, identificada por el aviso»).
9. **Punto de vista y visita.**
   - Cada aviso tiene un punto de vista (regla 6), que se calcula al aparecer y no se mueve después, aunque la obra termine o se cancele: la vista va adonde estaba, y el texto dice el estado actual de la obra («obra terminada»).
   - **Visitar** un aviso es pedir a `interfaz/camara-y-controles` (regla 7) que lleve la vista a su punto de vista. Al llegar, el punto se marca un momento (el pulso de cámara y controles) y lo señalado se resalta mientras dura el pulso.
   - Un aviso que señala varias cosas (los colonos de un rescate fallido, las órdenes de un paso, los avisos de un grupo) tiene una visita que, repetida, las recorre en su orden y tras la última vuelve a la primera, como el indicador de la pausa automática (`partida/tiempo`, requisitos de interfaz).
   - Un aviso queda **visitado** cuando el jugador lo visita por cualquier vía (Tab, Mayús+Tab, Ctrl+Tab o el botón de su entrada). Visitado solo cambia su presentación (deja de ser «nuevo»), nunca su vida.
10. **Agrupación.** La lista no repite lo que tiene la misma causa:
    - **Por obra.** Los avisos cuya causa es la misma obra (un encargo, un camino o un lote) forman un grupo con una sola entrada: «Excavación 12: aisló a 4 colonos, partió 2 caminos, bloqueó 1 tramo». El grupo dura mientras alguno de sus avisos sigue en la lista; un aviso nuevo de esa obra en otro paso entra en el grupo. La visita del grupo lleva primero a la obra (el punto de vista de su aviso de isla si lo tiene, si no el del primero) y, repetida, recorre sus avisos en el orden de la regla 11. La gravedad del grupo es la mayor de sus avisos. Agrupar no cambia la identidad de cada aviso: cada uno aparece, pausa, se resuelve y se descarta por su cuenta.
    - **Por paso, con la causa agua.** Los avisos del mismo tipo y con la causa agua que aparecen en el mismo paso forman una entrada («Crecida: 3 vados cortados»), con el mismo recorrido. Así la primera crecida de primavera da una entrada, no diez.
    - **Ya agrupados por su emisor:** las órdenes rechazadas de un paso (tiempo) y los rescates fallidos de un paso (caminos) son un solo aviso.
    - Un grupo que tiene algún aviso crítico activo se ve como crítico.
11. **Orden.** La lista se ordena por: (1) gravedad, críticos primero; (2) activos antes que resueltos; (3) paso de aparición, el más reciente primero; (4) dentro del mismo paso, el orden de emisión, que es el de las fases del paso (`partida/tiempo`, regla 12) y, dentro de cada emisor, el que declara su especificación (caminos, regla 16: por tipo y por menor identificador o índice). Tab recorre la lista en este orden (regla 17). El orden es determinista: no depende del fotograma ni de la velocidad.
12. **Resolución.** Un aviso de estado se resuelve solo, cuando su emisor publica el fin del estado (el tramo vuelve a Construido, la zona deja de ser isla, la obra reanuda, termina o se cancela). Ningún aviso se resuelve porque el jugador lo mire o lo descarte. Al resolverse pasa a **Resuelto en espera** (regla 13): su entrada dice «resuelto» con la fecha, y la marca del estado en el mundo desaparece en el mismo paso, porque el estado ya no existe.
13. **Histéresis de los avisos** (encargo de `partida/tiempo`, regla 9: «interfaz/avisos debe dar histéresis a sus avisos críticos»). Un aviso Resuelto en espera que su emisor vuelve a publicar antes de `histeresis_resolucion_dias` días de juego (F2) es el mismo aviso: vuelve a Activo sin aparición nueva, así que no vuelve a pausar ni a anunciarse. Pasado ese plazo, el aviso queda **Cerrado** y una nueva publicación es una aparición nueva.
    - Se aplica a todos los avisos de estado, críticos e informativos.
    - Para una isla, «el mismo aviso» es una isla nueva con la misma causa (la misma obra, el agua o ninguna) que comparte algún sitio con la resuelta. Con otra obra como causa es otra isla y se avisa (caminos, regla 8: si una obra la une o la parte, es otra isla). Así no se reavisa la isla que aparece y desaparece cada día porque sus colonos cambian de destino entre la casa y el trabajo.
    - **Inundación, una vez por estación, con un único reaviso crítico** (decisiones del usuario, 2026-11-26). Además de lo anterior, rige el registro de **inundaciones avisadas** de la estación:
      - **Identidad.** Cada inundación avisada guarda la unión de todos los sitios que ha tenido Inundados en la estación y una marca **«avisada con colonia»**. Una publicación de `inundacion` (un conjunto de sitios Inundados conectados) es «la misma» que una inundación avisada si comparte algún sitio con esa unión. Si comparte sitios con varias, esas se funden en una sola: la unión de sus sitios y la marca, si alguna la tenía. Los sitios de la publicación se añaden a la unión. Así el criterio solo depende de los sitios y del orden de los pasos, y es determinista.
      - **Inundación nueva.** Si no es la misma que ninguna avisada, es una aparición nueva, crítica si cubre algo de la colonia e informativa si no (regla 6). Entra en el registro, con la marca si es crítica.
      - **Reaviso crítico.** Si es la misma que una avisada **sin** la marca y ahora cubre algo de la colonia (un camino, una obra, un acopio o un colono), es una aparición nueva crítica: entra en la lista como nueva, se anuncia, se entrega a tiempo y pausa según `partida/tiempo`, regla 9, aunque su aviso anterior siga Activo o en Resuelto en espera, o se haya descartado. Es un estado nuevo que ya ha ocurrido y afecta a la colonia. El aviso anterior, informativo, termina en ese paso (pasa al historial con la nota «pasó a crítico») y el nuevo lleva su punto de vista en lo de la colonia cubierto (regla 6). La inundación recibe la marca: solo hay un reaviso crítico por inundación y estación.
      - **Sin aviso.** En los demás casos (es la misma que una avisada con la marca, o sigue sin cubrir nada de la colonia) no es una aparición: no entra en la lista ni en el historial, no se entrega a tiempo y no pausa. Si su aviso sigue Activo o en Resuelto en espera, se actualiza como cualquier otro (regla 8). Así no se reavisa el agua que sube y baja sobre terreno vacío, ni la inundación que deja de cubrir algo de la colonia y lo vuelve a cubrir en la misma estación. El agua turbia sigue viéndose en el mundo.
      - La estación es la de la fecha del inicio del paso, y al cambiar de estación se borra el registro (la misma regla que la isla del agua de caminos, regla 8).
    - Se suma a la histéresis física del emisor (la de Cortado con `histeresis_agua_m`, la de Inundado con `histeresis_inundacion_m`) y al enfriamiento de la pausa de tiempo (`enfriamiento_pausa_auto_dias`), que es por aviso y solo decide si una aparición nueva pausa.
14. **Marca de isla y «atrapado»** (decisión del usuario, 2026-11-25: las dibuja esta especificación).
    - **Contorno de isla:** un contorno grueso discontinuo sobre el borde exterior de los sitios de la isla, con la etiqueta «isla · N atrapados», donde N es el número de colonos de la isla cuyo destino está fuera de ella. Se ve sin herramienta, a cualquier distancia y de noche, mientras la zona sea isla. Al cambiar N, la etiqueta cambia; no hay aviso nuevo.
    - **Isla que crea un Cortado.** Una isla del agua que tiene en su borde algún tramo Cortado no lleva contorno ni iconos «atrapado» en sus colonos: solo se ve la señal de Cortado (caminos, regla 8; decisiones del usuario, 2026-11-26). La causa es la misma, el agua que cortó el vado o la pasarela, tanto si la isla aparece al cortarse el tramo (se avisa como `camino_cortado`) como si aparece más tarde, mientras el tramo sigue Cortado, porque un colono pasa a tener el destino fuera (se avisa como `isla`, regla 21). El criterio es solo ese: isla con causa el agua y algún tramo Cortado en su borde. Si el tramo deja de estar Cortado y la zona sigue siendo isla del agua por otro borde intransitable, desde ese paso lleva contorno e iconos.
    - La isla del agua sin tramo Cortado en su borde (su borde es intransitable por inundación, no por un vado o una pasarela), la isla con obra como causa y la isla sin causa sí llevan contorno e iconos.
    - **Icono «atrapado»:** sobre cada colono de una isla cuyo destino está fuera, mientras lo esté, salvo en la isla que crea un Cortado (punto anterior). Al seleccionarlo, su ficha dice con texto que está atrapado y cuál es su destino.
    - Son avisos de estado, no marcas de obra: no dependen de que haya una herramienta abierta ni una obra en curso, y desaparecen en el paso en que el estado termina (caminos, requisitos visuales).
15. **Colonos sin salida.** Un colono del aviso `rescate_fallido` lleva el icono «atrapado» con el texto «sin salida» mientras no tenga ningún paso de salida. No lleva contorno de isla: un sitio sin salida no es una isla (caminos, regla 8).
16. **Marca «nadie llega»** (decisión del usuario, 2026-11-25: la dibuja esta especificación). Sobre el destino inalcanzable, un icono con el texto «nadie llega», visible sin herramienta, a cualquier distancia y de noche, mientras siga inalcanzable. La ficha del destino dice cuántos colonos lo buscan.

**D. Lista, historial y teclas**

17. **Recorrer los avisos** (`interfaz/camara-y-controles`, regla 19, aprobada).
    - **Tab** (contexto Global): visita la siguiente entrada de la lista en el orden de la regla 11. La primera pulsación tras un cambio de la lista empieza por la primera entrada; las siguientes avanzan y tras la última vuelven a la primera. Con una herramienta abierta y un plano con problemas o avisos del plano, Tab es «siguiente problema» de la herramienta (cámara y controles, regla 15, condición).
    - **Mayús+Tab:** es siempre «siguiente aviso de la colonia», también con una herramienta abierta; no hay «aviso anterior» (cámara y controles, regla 19; herramientas, Referencias; decisión del usuario, 2026-11-26, que no cambia nada aprobado).
    - **Ctrl+Tab:** visita el aviso que causó la pausa automática y, repetida, sus demás causantes (`partida/tiempo`, requisitos de interfaz; pendiente de aplicar en cámara y controles en modo admin).
    - Sin avisos en la lista, Tab y Mayús+Tab no mueven la cámara y un mensaje breve dice «no hay avisos». Ctrl+Tab sin causa de pausa automática que visitar dice «no hay pausa automática que revisar».
    - Las entradas resueltas también se visitan: el jugador puede ir a ver dónde pasó.
18. **Descartar.** El jugador puede quitar una entrada de la lista (botón en la entrada, o «descartar resueltos» para todas las resueltas). Descartar no resuelve nada: el aviso pasa al historial, la marca del mundo sigue mientras dure el estado y, si es de estado, su fin se sigue anotando en el historial. Un aviso descartado que vuelve a Activo dentro de su histéresis (regla 13) no vuelve a la lista: no es una aparición nueva. Si se resuelve y reaparece después de su histéresis, es una aparición nueva y entra en la lista. Un aviso crítico activo también se puede descartar, con las mismas consecuencias: pasa al historial, la marca del mundo sigue y no vuelve a la lista si reaparece dentro de su histéresis (decisión del usuario, 2026-11-26). Nada obliga a descartar: la lista se vacía sola (regla 19).
19. **Vida en la lista.** Una entrada sale sola de la lista y pasa al historial:
    - un aviso de suceso, cuando se cumple F1 desde su aparición;
    - un aviso de estado, cuando está Cerrado (regla 13) y se cumple F1 desde su resolución;
    - cualquiera, al descartarlo.
    Un aviso de estado activo no sale nunca solo de la lista: dura lo que dura su estado. En pausa no corren los días de juego, así que en pausa ninguna entrada caduca.
20. **Historial.** Todos los avisos, críticos e informativos, quedan en el historial con su fecha de aparición, su fecha de fin si la tiene, su causa, lo que señalaron, si pausaron o no (y si no, por qué: enfriamiento u opción desactivada) y si se descartaron. El historial guarda los últimos `historial_max_avisos`; al pasar, sale el más antiguo. Cubre el historial de avisos críticos de `partida/tiempo` (caso 17), también los que se resuelven antes de que el jugador los mire. Desde el historial se puede visitar cualquier aviso. El historial (los últimos `historial_max_avisos`) y la lista se guardan con la partida: al cargar se ve lo mismo que al guardar (decisión del usuario, 2026-11-26). Qué más hace falta guardar es de arquitectura (Pendiente de arquitectura).

**E. Relación con la pausa automática**

21. **Contrato con `partida/tiempo`** (regla 9, que no se repite aquí):
    - En la fase 6 de cada paso (`partida/tiempo`, regla 12), esta especificación entrega a tiempo las **apariciones nuevas** de avisos críticos del paso, cada una con su identidad. Un aviso que vuelve a Activo desde Resuelto en espera no es una aparición (regla 13). Tiempo decide si pausa (opción activa, enfriamiento por aviso, Pausar en el mismo paso).
    - Tiempo devuelve, por cada aparición crítica, si causó la pausa o no y por qué. La entrada lo muestra: un aviso crítico que no pausó por el enfriamiento lleva la marca «no ha pausado» con la misma prominencia que uno que pausa, salvo que otro aviso pause en ese paso (`partida/tiempo`, regla 9 y caso 17).
    - Una variante crítica (el `camino_cortado` que aísla colonos, la `inundacion` que cubre algo de la colonia) cuenta como crítica en su aparición.
      - **Cortado que aísla más tarde.** Un `camino_cortado` informativo tras el que un colono queda aislado más tarde, mientras el tramo sigue Cortado (por ejemplo, porque cambia de destino), no vuelve a aparecer ni pasa a crítico. Lo que caminos publica es una isla del agua (su regla 8: isla sin causa en su paso con algún sitio del borde intransitable por el agua). Ese aviso `isla` es crítico y pausa por su cuenta, porque no hay otra señal de que hay colonos aislados. Su punto de vista es el tramo Cortado de su borde (el de menor identificador si hay varios), y en el mundo solo se ve la señal de Cortado, sin contorno ni iconos «atrapado» (reglas 6 y 14; decisión del usuario, 2026-11-26).
      - **Inundación que pasa a cubrir algo de la colonia.** Una inundación avisada esa estación (o activa) que solo cubría terreno y pasa a cubrir un camino, una obra, un acopio o un colono es una aparición nueva crítica y se entrega a tiempo: los avisos son del estado ya ocurrido, y este es nuevo y afecta a la colonia. Ocurre una sola vez por inundación y estación (regla 13; decisión del usuario, 2026-11-26).
    - Con la pausa automática desactivada (`partida/opciones-y-mods`), los avisos críticos se anuncian igual, con la misma prominencia, y no pausan.
    - Los avisos que ya estaban activos al terminar el asentamiento o al cargar no son apariciones nuevas (`partida/tiempo`, Estados).
    - Los avisos de la primera evaluación de la partida (una isla sin causa en el primer cálculo de zonas, por ejemplo) aparecen en el primer paso tras reanudar y pausan como cualquier otro.

### Estados y transiciones

**Aviso**

| Estado | Pasa a | Cuándo |
|---|---|---|
| — | Activo, nuevo | El emisor lo publica y su identidad no coincide con ningún aviso Activo ni Resuelto en espera (aparición nueva; regla 8); o reaviso crítico de una inundación (regla 13) |
| Activo o Resuelto en espera (`inundacion` informativa) | Cerrado, en el historial con «pasó a crítico» | Reaviso crítico de su inundación en ese paso (regla 13): lo sustituye un aviso crítico nuevo |
| Activo, nuevo | Activo, visitado | El jugador lo visita (regla 9) |
| Activo (nuevo o visitado) | Activo (igual) | El emisor publica datos nuevos del mismo aviso (N atrapados, profundidad): se actualizan su texto y su marca |
| Activo (estado) | Resuelto en espera | El emisor publica el fin del estado (regla 12) |
| Resuelto en espera | Activo (conserva si estaba visitado) | El emisor lo vuelve a publicar antes de `histeresis_resolucion_dias` (F2; regla 13): sin aparición nueva |
| Resuelto en espera | Cerrado | Se cumple F2 |
| Activo (suceso) | Cerrado | En el mismo paso de su aparición: un suceso no tiene estado que dure; su entrada sigue en la lista por F1 |

**Entrada de la lista** (independiente del estado del aviso)

| Estado | Pasa a | Cuándo |
|---|---|---|
| En la lista | En el historial | El jugador la descarta (regla 18), o el aviso está Cerrado y se cumple F1 (regla 19) |
| En el historial | — | Sale al superar `historial_max_avisos` (el más antiguo) |

Un aviso descartado sigue su ciclo (Activo → Resuelto en espera → Cerrado) desde el historial; si vuelve a Activo desde Resuelto en espera, no vuelve a la lista, porque no es una aparición nueva. Vale también para un aviso crítico (regla 18; decisión del usuario, 2026-11-26).

**Cadencias**

| Qué | Cuándo |
|---|---|
| Apariciones, actualizaciones y fines de avisos | Por evento: en el paso en que el emisor los publica (fases 1 a 3 de `partida/tiempo`, regla 12) |
| Entrega de apariciones críticas a tiempo | Fase 6 del paso (`partida/tiempo`, regla 12) |
| Histéresis (F2) | Se comprueba en cada paso, con el tiempo de mundo de tiempo |
| Reinicio del registro de inundaciones avisadas, con sus marcas «avisada con colonia» (regla 13) | Al cambiar la estación (la de la fecha del inicio del paso), como el reinicio de la isla del agua de caminos |
| Vida en la lista (F1) | En cada fotograma, con el tiempo de mundo publicado y el reloj real; es de la presentación |
| Marcas de isla, «atrapado» y «nadie llega» | Siguen el estado que publica caminos en cada paso en que cambia (caminos, Cadencias: por evento) |

### Interacción con otros sistemas

Esta especificación es de presentación: no cambia el estado de la simulación ni envía comandos. Lee lo que publican los emisores y pide a la cámara que lleve la vista.

| Sistema | Entra en avisos | Sale de avisos | Dueño de la interfaz |
|---|---|---|---|
| partida/tiempo | Aviso de orden rechazada (regla 8); fecha, hora y tiempo de mundo; por cada aparición crítica, si pausó y por qué; estado efectivo (pausa) | Apariciones nuevas de avisos críticos del paso, con su identidad (regla 21); historial de avisos críticos (caso 17) | Avisos: qué es crítico, su identidad, su histéresis y el historial. Tiempo: la pausa, su enfriamiento y la guarda |
| logistica/caminos | Avisos de Cortado, partido, bloqueado, rescates fallidos, isla y destino inalcanzable, con causa, lo que señalan, sus datos y el fin de cada estado (regla 16); zonas, islas, sus colonos atrapados y destinos inalcanzables, para las marcas | — | Caminos: cuándo se emite y el estado. Avisos: presentación y marcas de isla, «atrapado» y «nadie llega» |
| mundo/terraformacion | Avisos de obra parada (también en el acto), escalón abierto y encargo bloqueado, por encargo y causa, con su fin (regla 15) | — | Terraformación: cuándo. Avisos: presentación |
| agua/hidrologia | Estados por sitio (Inundado); solo el estado actual. El tramo del cauce cortado no se lee: no se avisa (regla 1) | — | Hidrología: el dato. Avisos: el aviso `inundacion`, su gravedad y su cadencia por estación (reglas 6 y 13) |
| interfaz/camara-y-controles | Asignación de teclas (Tab, Mayús+Tab, Ctrl+Tab); fin del vuelo | Peticiones de llevar la vista (su regla 7); acciones con nombre, contexto y condición (abajo) | Avisos: las acciones. Cámara y controles: la asignación y el vuelo |
| interfaz/herramientas-de-trazado | Ninguna: sus avisos del plano, también los efectos seguros del plan, no dan aviso de la colonia (Visión general) | — | Herramientas |
| interfaz/ciclo-de-luz | Contrato de noche (estados críticos legibles de noche) | Las marcas de esta especificación se ven de noche | Ciclo de luz |
| partida/opciones-y-mods | Opción de pausa automática (de tiempo); volumen y opciones de accesibilidad de los avisos (requisitos de interfaz) | — | Opciones |
| partida/guardado | — | La lista y el historial (los últimos `historial_max_avisos`; regla 20) y lo demás que fije la arquitectura (Pendiente de arquitectura) | Guardado |
| Sistemas futuros (necesidades, salud, ciclo de vida, construcción, agricultura) y mods | Sus avisos, con el contrato de las reglas 3, 4 y 7 | — | Cada emisor: cuándo. Avisos: presentación |

**Acciones con nombre** (para `interfaz/camara-y-controles`, regla 15):

| Acción | Contexto (nivel) | Condición | Tecla propuesta |
|---|---|---|---|
| Siguiente aviso de la colonia | Global (1) | — (sin avisos, mensaje) | Tab (ya asignada) |
| Siguiente aviso de la colonia, también con herramienta | Global (1) | — | Mayús+Tab (ya asignada) |
| Aviso de la pausa automática | Global (1) | — (sin causa, mensaje) | Ctrl+Tab (pendiente de aplicar en cámara) |
| Abrir o plegar la lista de avisos | Global (1) | — | Sin tecla propia en el MVP; botón en pantalla (P) |
| Visitar, descartar entrada · descartar resueltos · abrir historial | Panel de avisos (no modal) | Hay una entrada seleccionada · hay resueltas · — | Clic en sus botones |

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

**Rango de salida:** verdadero o falso. Con las dos a 0, la entrada sale en el primer fotograma. Las dos condiciones a la vez hacen que a 1x mande la de días y a 50x la de segundos reales: así un aviso no desaparece a 50x antes de que dé tiempo a leerlo, ni se queda horas a 1x. En pausa Δt_mundo no avanza: ninguna entrada caduca en pausa.
**Ejemplo:** `vida_lista_dias` = 2, `vida_lista_min_s` = 60. A 1x un día dura 240 s reales: 2 días son 480 s; la entrada sale a los 480 s reales (8 min). A 50x un día dura 4,8 s: 2 días son 9,6 s, pero manda el mínimo real; sale a los 60 s reales, unos 12,5 días de juego después. A 5x (48 s por día): 2 días son 96 s ≥ 60; sale a los 96 s.

### F2. Histéresis de resolución

La fórmula `cerrado` se define como:

`cerrado = (t_mundo − t_fin) ≥ histeresis_resolucion_dias × 86400`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| t_mundo | float | ≥ 0 | s de mundo | calculado | Tiempo de mundo al final del paso actual (`partida/tiempo`) |
| t_fin | float | ≤ t_mundo | s de mundo | calculado | Tiempo de mundo del final del paso en que el emisor publicó el fin del estado |
| histeresis_resolucion_dias | float | 0–5 | días de juego | data/ | Plazo durante el que una nueva publicación es el mismo aviso |
| 86400 | int | — | s/día | constante universal | Segundos de un día de juego |

**Rango de salida:** verdadero o falso; se evalúa en cada paso. Con 0, un aviso se cierra en el mismo paso en que se resuelve y no hay histéresis (los avisos que oscilan pausarían cada vez que vuelven, salvo el enfriamiento de tiempo). Se mide en tiempo de mundo, no real: la histéresis es del mundo y no depende de la velocidad, y como solo se compara en pasos, es determinista.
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

**Rango de salida:** un sitio de la isla. Se elige el sitio más cercano al centro de masas, y no el centro mismo, porque en una isla con forma de media luna el centro cae fuera. n ≥ 1 siempre (una isla tiene sitios), así que no hay división por cero.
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
- **Si tras un Cortado que no aislaba colonos queda uno aislado más tarde, mientras sigue Cortado:** el Cortado no vuelve a aparecer ni pasa a crítico; caminos publica una isla del agua con ese tramo Cortado en su borde. El aviso `isla` aparece, es crítico y pausa (si toca), con la vista en el tramo Cortado; en el mundo solo se ve la señal de Cortado, sin contorno ni iconos «atrapado» (reglas 6, 14 y 21).
- **Si esa isla tiene varios tramos Cortados en su borde:** la vista va al de menor identificador (regla 6).
- **Si un vado Cortado aísla colonos:** el `camino_cortado` es crítico y pausa (si toca), pero en el mundo solo se ve la señal de Cortado: ni contorno de isla ni iconos «atrapado» (regla 14).
- **Si el agua aísla una zona sin cortar ningún vado ni pasarela** (su borde es intransitable por inundación): el aviso `isla` lleva contorno e iconos «atrapado» y la vista va al sitio intransitable más cercano (reglas 6 y 14).
- **Si una crecida inunda en la misma estación sitios de una inundación ya avisada:** es la misma inundación (regla 13). Si la avisada solo cubría terreno y esta cubre algo de la colonia, se vuelve a avisar como crítica y pausa (si toca), una sola vez. Si la avisada ya cubría algo de la colonia, o esta solo cubre terreno, no hay aviso; el agua turbia se ve en el mundo. En la estación siguiente se vuelve a avisar.
- **Si una inundación activa que solo cubría terreno pasa a cubrir un camino:** reaviso crítico: aparición nueva, crítica, que se entrega a tiempo; el aviso informativo pasa al historial con «pasó a crítico» (reglas 13 y 21).
- **Si esa inundación deja de cubrir el camino y lo vuelve a cubrir en la misma estación:** no hay aviso; el aviso crítico, si sigue activo, se actualiza (regla 13).
- **Si dos inundaciones avisadas en la estación se unen**, una con la marca «avisada con colonia» y otra sin ella: se funden en una con la marca; aunque la parte que solo cubría terreno pase a cubrir algo de la colonia, no hay reaviso (regla 13).
- **Si el agua sube y baja sobre terreno vacío varias veces en la estación:** un solo aviso informativo (regla 13).
- **Si una inundación crítica deja de cubrir algo de la colonia sin dejar de estar Inundada:** sigue crítica hasta su fin, porque la gravedad se fija en la aparición (regla 6); el texto se actualiza.
- **Si el jugador corta un cauce con una presa, o el agua lo corta al acumularse al principio de la partida:** no hay aviso; un cauce cortado no se avisa nunca (regla 1).
- **Si una obra ejecuta un efecto seguro del plan** (pierde una pasarela, deja entrar agua, un acopio corta un camino): no hay aviso propio de la colonia; solo los avisos de estado que resulten (Visión general).
- **Si se resuelve un aviso que está en un grupo por obra:** solo esa línea pasa a «resuelto»; el grupo sigue en la lista mientras le quede algún aviso.
- **Si una obra causa más avisos que caben en su entrada:** la entrada muestra el recuento por tipo («partió 7 caminos») y la visita los recorre todos.
- **Si en un paso aparecen muchos avisos con la causa agua** (la primera crecida de primavera): una entrada por tipo y paso (regla 10).
- **Si el jugador pulsa Tab durante un arrastre de cámara o con un campo de texto activo:** cámara y controles ignora la petición (su tabla de estados) o el campo se queda la tecla.
- **Si el jugador pulsa Tab mientras la cámara vuela a otro aviso:** manda la última petición; el vuelo cambia de destino sin saltos (cámara y controles, casos límite).
- **Si la lista cambia entre dos Tab** (aparece o sale una entrada): la siguiente pulsación empieza por la primera entrada (regla 17), para que el jugador vea antes lo más grave.
- **Si se carga una partida:** los avisos activos al guardar no son apariciones nuevas y no pausan (`partida/tiempo`, Estados). La lista y el historial se ven como al guardar (regla 20).
- **Si el jugador descarta un aviso crítico activo:** sale de la lista, pasa al historial y su marca sigue en el mundo; si se resuelve y reaparece dentro de su histéresis, no vuelve a la lista ni pausa (regla 18).
- **Si el juego está en pausa y un emisor publica un aviso:** en pausa no corren pasos, así que solo puede venir de algo fuera de la simulación (ninguno en el MVP). Tiempo lo cubre (su caso 1): se muestra sin cambiar el estado.
- **Si el historial está lleno:** sale el más antiguo, aunque fuera crítico. Un aviso activo nunca sale de la lista por esto.
- **Si la pausa automática está desactivada y aparecen avisos críticos a 50x:** se anuncian con su prominencia y su sonido; los del mismo paso, con un solo sonido.

## Dependencias

| Especificación | Tipo | Interfaz | Lado contrario |
|---|---|---|---|
| partida/tiempo (aprobada) | Fuerte | Fecha, tiempo de mundo y estado efectivo; aviso de orden rechazada; pausa automática (regla 9) | La lista como débil hacia avisos: «sin avisos, no hay pausa automática. Al especificarla debe fijar la histéresis y el historial». Hecho en las reglas 13 y 20 |
| interfaz/camara-y-controles (aprobada) | Fuerte | Llevar la vista (regla 7); asignación de Tab, Mayús+Tab y Ctrl+Tab (regla 19) | La lista. Falta declarar las acciones de avisos de la tabla de Interacción (propuesta en el informe) |
| logistica/caminos (aprobada) | Fuerte | Avisos de la regla 16 y estado de islas, atrapados y destinos para las marcas | La lista: fuerte para islas y destinos, débil para el resto |
| mundo/terraformacion (aprobada) | Fuerte (es emisor) | Avisos de la regla 15 | La lista como débil («la marca en el mundo basta»), coherente: sus avisos son informativos |
| agua/hidrologia (aprobada) | Fuerte (es emisor) | Inundado (el tramo del cauce cortado no se avisa) | La lista. Aún nombra el aviso de tramo cortado: quitarlo está pendiente en modo admin |
| interfaz/herramientas-de-trazado (aprobada) | Ninguna en esta dirección | Remite a avisos las marcas de isla, «atrapado» y «nadie llega» | La lista como débil |
| interfaz/ciclo-de-luz (borrador) | Débil | Contrato de noche de `partida/tiempo` | No la lista: propuesta en el informe |
| partida/opciones-y-mods (sin especificación) | Débil | Opción de pausa automática; volumen de avisos; opciones de accesibilidad | Provisional |
| partida/guardado (sin especificación) | Débil | La lista y el historial (regla 20) | Provisional |
| colonos/necesidades, colonos/salud, colonos/ciclo-de-vida, construccion/obras, construccion/edificios, agricultura (sin especificación) | Débil (emisores futuros) | Sus avisos, con las reglas 3, 4 y 7 | Lo declararán al especificarse (mapa de sistemas, fila 44) |

## Parámetros (van a data/)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `histeresis_resolucion_dias` | 1 (cubre el ciclo de casa y trabajo de un día; 4 min reales a 1x, 4,8 s a 50x) | 0–5 | Un estado que de verdad vuelve tras días no se reavisa ni pausa | Avisos que oscilan reaparecen y, fuera del enfriamiento de tiempo, pausan | F2; `enfriamiento_pausa_auto_dias` de `partida/tiempo` |
| `vida_lista_dias` | 2 | 0–15 | La lista se llena de avisos resueltos y viejos | A 1x y 5x, avisos que salen antes de leerlos | F1 |
| `vida_lista_min_s` | 60 | 10–600 | A 50x la lista guarda avisos de muchos días | A 50x los avisos salen antes de leerlos | F1 |
| `historial_max_avisos` | 200 | 50–2000 | Coste de memoria y de guardado (el historial se guarda; regla 20) | Se pierden avisos críticos de hace poco | Regla 20 |
| `destaque_nuevo_s` | 3 | 1–10 | El destaque de un aviso informativo nuevo distrae | Un aviso nuevo pasa sin que se note | Requisitos de interfaz |

El catálogo de tipos (regla 3) también está en `data/`: un registro por tipo con su ID, clase, gravedad (y la condición de la variante crítica), emisor, datos, punto de vista, señal en el mundo, icono y textos. Los modders lo querrán ampliar (regla 3).

## Requisitos visuales y sonoros

Mientras se use greybox, esto describe qué debe leerse, no el arte final.

- **Marcas de estado que dibuja esta especificación** (reglas 14 a 16): contorno de isla, icono «atrapado» (con «sin salida» para el rescate fallido) y «nadie llega».
  - Se distinguen sin color: el contorno de isla es **grueso y discontinuo con etiqueta**; los iconos llevan forma propia y texto. El contorno de isla no se debe confundir con la silueta discontinua de una parte Ajustada del plano (`interfaz/herramientas-de-trazado`, regla 3): la de Ajustada es fina, sin etiqueta y solo con una herramienta abierta; la de isla es gruesa, con etiqueta y se ve siempre. La forma concreta la propone el art-director.
  - Siguen la convención de herramientas para la distancia: a lo lejos, cuando un patrón ya no se lee, se cambia por un contorno grueso más el icono, con tamaños mínimos en píxeles.
  - Se ven de noche: cumplen el contrato de `partida/tiempo` (requisitos visuales) que recoge `interfaz/ciclo-de-luz`: los estados críticos se distinguen de noche y con la luz fija.
  - No destellan más de 3 veces por segundo; el pulso de llegada de la cámara tampoco.
  - Se dibujan por encima del agua y de la vegetación, como la marca de un tramo bajo agua de terraformación.
- **Señales que no dibuja esta especificación** y que sus avisos nombran: la señal de Cortado (caminos), las marcas de obra (terraformación, herramientas), el agua turbia de Inundado (hidrología).
- **Llegada de la vista:** el pulso de cámara y controles (su requisito visual) y el resalte de lo señalado mientras dura.
- **Lo que necesita la vista:** de caminos, por isla, sus sitios (para el contorno), su causa y los tramos Cortados de su borde (la isla del agua con alguno no lleva contorno ni iconos; regla 14), sus colonos con destino fuera y N; los colonos sin salida; los destinos inalcanzables. De cada aviso, los datos de la regla 4. Del tiempo, la fecha y el estado efectivo.
- **Coste:** el contorno de una isla grande y muchos iconos «atrapado» deben caber en el presupuesto de la presentación; → ADR de render.
- **Sonido:** un aviso crítico nuevo tiene un sonido propio y claro, uno solo por paso aunque aparezcan varios; los informativos, ninguno o uno muy discreto (P). Ningún sonido es la única señal de un aviso. En pausa automática el ambiente se atenúa (tiempo). Lo especifica el sound-designer.

## Requisitos de interfaz

- **Lista de avisos:** un panel plegable en un borde de la pantalla, que no tapa los controles de tiempo. Plegado, muestra dos contadores con texto: avisos críticos activos y avisos informativos en la lista («2 críticos · 5 avisos»). Desplegado, una entrada por aviso o grupo, en el orden de la regla 11:
  - icono del tipo (forma, no solo color) y la palabra «crítico» en los críticos;
  - el texto con la causa y lo que señala, y la fecha (año, estación, día; la hora solo si la tiene el aviso);
  - el estado: «nuevo», sin marca si está visitado, «resuelto» con su fecha; y, en un crítico que no pausó, «no ha pausado» con su motivo (enfriamiento u opción desactivada);
  - en un grupo, una línea por aviso, plegable;
  - botones: ir (visitar), ficha de lo señalado (si tiene) y descartar.
  - Un botón «descartar resueltos» y otro para abrir el historial.
- **Aparición:**
  - un **aviso crítico** nuevo se anuncia junto a los controles de tiempo con su texto (en la jerarquía de `partida/tiempo`: primero el estado y la causa de la pausa automática) y con su sonido. Si pausa, el indicador de tiempo dice qué aviso la causó y Ctrl+Tab lo visita;
  - un **aviso informativo** nuevo entra en la lista y destaca su entrada y el contador durante `destaque_nuevo_s`; no abre la lista, no mueve la cámara, no pide nada (D31, pilar 2).
- **Tras una pausa automática** (tiempo, requisitos de interfaz): el último aviso que la causó sigue accesible junto a los controles hasta que se visita o hay otra pausa automática; si ya se ha resuelto, lo dice.
- **Historial:** una lista con filtro por tipo y por gravedad, con la misma información que la entrada más la fecha de fin, si pausó y si se descartó. Desde él se visita cualquier aviso.
- **Carga:** el indicador de tiempo dice cuántos avisos críticos están activos (tiempo, requisitos de interfaz); el contador de la lista coincide.
- **Accesibilidad:** nada solo por color (forma, icono y texto en todo); texto legible a la distancia normal de juego; todos los textos traducibles, también los que llevan números; cada acción con un control en pantalla además de su tecla; sin destellos de más de 3 por segundo; el sonido nunca es la única señal. Una opción para reducir el movimiento (pulsos y destaques) es de `partida/opciones-y-mods` (P).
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
| interfaz/camara-y-controles | Regla 7 (llevar la vista, pulso de llegada); regla 15 (contextos y condiciones); regla 19 (Tab y Mayús+Tab); casos límite (dos peticiones seguidas) | Reglas 9, 17; Interacción |
| interfaz/ciclo-de-luz | Contrato de noche y de luz fija | Requisitos visuales |

## Pendiente de arquitectura (→ ADR)

- **Dónde viven los avisos:** la simulación emite sucesos y estados (aparición, actualización, fin) de forma determinista; si la identidad, la histéresis (F2) y la entrega a tiempo de la fase 6 son de la simulación o de la presentación. F2 solo usa tiempo de mundo y puede ser cualquiera de las dos; F1 usa tiempo real y es de la presentación.
- **Identidad de los avisos:** las claves de cada tipo (tramo, encargo, destino, conjunto de sitios) y cómo se compara «comparte algún sitio» sin recorrer islas enteras en cada paso. Para la inundación, cómo se guarda el registro de la estación (la unión de sitios de cada inundación avisada, su marca «avisada con colonia» y la fusión; regla 13) sin que crezca sin límite en una estación con mucha agua.
- **Guardado:** la lista y los últimos `historial_max_avisos` del historial se guardan (regla 20, decidido). Falta decidir el formato y qué más hay que guardar para que al cargar los avisos activos no sean apariciones nuevas (caminos ya guarda los avisos dados): los Resueltos en espera (sin ellos, un aviso que oscila justo al cargar podría pausar una vez) y el registro de inundaciones avisadas en la estación, con sus marcas «avisada con colonia» (regla 13; sin él, una inundación de la misma estación se avisaría otra vez tras cargar, o se repetiría su reaviso crítico).
- **Mods:** cómo declara un mod sus tipos en el catálogo (también críticos, con la validación de la regla 2; regla 3, decidido) y cómo los emite un mod de código por `TheGrass.ModApi`.
- **Render:** coste del contorno de islas grandes y de muchos iconos a distancia (convención de herramientas), dentro del presupuesto del spike R-06.
- **Textos:** plantillas traducibles con parámetros (números, nombres de colonos, identificadores de obra).
- **Orden total de emisión** entre emisores de la misma fase, para la regla 11.

## Preguntas abiertas

No queda ninguna abierta. Las diez que dejó la redacción las cerró el usuario el 2026-11-26; se conservan para la trazabilidad.

1. **¿Qué Cortado es crítico?** (regla 6, regla 21, casos límite): cerrada por decisión del usuario (2026-11-26), opción b: solo es crítico (y solo pausa) el Cortado de un vado o una pasarela que deja colonos aislados; los demás, informativos. Aplicado en las reglas 6 y 21 y en Casos límite. Ya no es pregunta abierta.
2. **¿Es crítico el destino inalcanzable?** (regla 6): cerrada por decisión del usuario (2026-11-26), opción a: informativo. Aplicado en la regla 6. Ya no es pregunta abierta.
3. **¿Es crítica la inundación?** (regla 6): cerrada por decisión del usuario (2026-11-26), opción b: pausa solo si cubre algo de la colonia (un camino, una obra, un acopio o un colono); informativa si solo cubre terreno. Aplicado en las reglas 6 y 21 y en Casos límite. Ya no es pregunta abierta. Completada por otra decisión del usuario (2026-11-26): una inundación avisada esa estación (o activa) que solo cubría terreno y pasa a cubrir algo de la colonia se vuelve a avisar como crítica, una sola vez por inundación y estación. Aplicado en las reglas 6, 8, 13 y 21, Estados, Cadencias, Casos límite y Pendiente de arquitectura.
4. **Cadencia de los avisos del agua de hidrología** (regla 6): cerrada por decisión del usuario (2026-11-26), con un cambio sobre las opciones: un cauce cortado no se avisa nunca, porque el cauce no es una entidad sino la consecuencia de la orografía y el agua, y cortarlo puede ser intencionado (una presa) o normal al acumularse el agua al principio de la partida; se quita del catálogo el aviso de tramo del cauce cortado. Las inundaciones se avisan como mucho una vez por estación: una inundación que comparte algún sitio con otra ya avisada en esa estación no se vuelve a avisar. Aplicado en las reglas 1, 6 y 13, Cadencias, Interacción, Casos límite, Dependencias, Requisitos visuales, Referencias cruzadas y Pendiente de arquitectura. Ya no es pregunta abierta.
5. **Iconos «atrapado» en la isla que crea un Cortado** (reglas 6 y 14): cerrada por decisión del usuario (2026-11-26), opción b: los colonos de esa isla no llevan el icono «atrapado» ni hay contorno de isla; solo se ve la señal de Cortado. Aplicado en Fantasía del jugador, reglas 6 y 14 y Casos límite. Ya no es pregunta abierta. Completada por otra decisión del usuario (2026-11-26): vale también para la isla del agua que aparece más tarde, mientras el tramo sigue Cortado (criterio: isla del agua con algún tramo Cortado en su borde); su aviso `isla` sigue siendo crítico y pausa por su cuenta, con la vista en ese tramo (el de menor identificador). Aplicado en las reglas 6, 14 y 21, Requisitos visuales y Casos límite.
6. **Mayús+Tab** (regla 17): cerrada por decisión del usuario (2026-11-26), opción a: Mayús+Tab es siempre «siguiente aviso de la colonia», también con una herramienta abierta; no hay «anterior» y no cambia nada aprobado. Aplicado en la regla 17. Ya no es pregunta abierta.
7. **¿Se guarda el historial?** (regla 20; `partida/guardado`): cerrada por decisión del usuario (2026-11-26), opción a: el historial se guarda con la partida (los últimos `historial_max_avisos`, 200) junto con la lista; al cargar se ve lo mismo que al guardar. Aplicado en la regla 20, Interacción, Casos límite, Dependencias, Parámetros y Pendiente de arquitectura. Ya no es pregunta abierta.
8. **Descartar un aviso crítico activo** (regla 18, Estados): cerrada por decisión del usuario (2026-11-26), opción a: se puede; pasa al historial, la marca del mundo sigue y no vuelve a la lista si reaparece dentro de su histéresis. Aplicado en la regla 18, Estados y Casos límite. Ya no es pregunta abierta.
9. **¿Avisos de la colonia para el efecto seguro del plan?** (Visión general): cerrada por decisión del usuario (2026-11-26), opción a: la pasarela que se perderá, el agua que entrará con la apertura y el acopio que corta un camino se quedan solo en el plano de herramientas; no dan aviso de la colonia. Aplicado en Visión general, Interacción y Casos límite. Ya no es pregunta abierta.
10. **¿Puede un mod declarar avisos críticos?** (regla 3): cerrada por decisión del usuario (2026-11-26), opción a: sí, con la misma validación (señal en el mundo obligatoria e histéresis). Aplicado en la regla 3 y en Pendiente de arquitectura. Ya no es pregunta abierta.
