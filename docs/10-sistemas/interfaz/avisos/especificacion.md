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
- **Los avisos del plano** (`interfaz/herramientas-de-trazado`, reglas 3 a 5): lo que el resumen del plano dice antes de confirmar, también el efecto seguro del plan (la pasarela que se perderá, el agua que entrará con la apertura, «intransitable ahora», el acopio que cortará un camino). Son de la herramienta, salvo que el usuario decida otra cosa (Preguntas abiertas, 9).
- **Cuándo pasa un estado** ni su histéresis física (la de Cortado, la del agua de un sitio): es del emisor.
- **La mecánica de la pausa automática**, su enfriamiento por aviso y la guarda contra el reflejo: son de `partida/tiempo`, regla 9, y aquí solo se citan.
- **Las marcas de obra** (en cola, confirmado sin empezar, obra parada, bloqueado, Cerrando, reemplazo, hueco de un Partido, nodo suelto): son de herramientas, caminos y terraformación.
- **Las fichas** de cada objeto: el aviso enlaza a ellas, no las define.

## Fantasía del jugador

El jugador mira el valle, no una bandeja de mensajes. Cuando algo serio pasa, el juego se detiene un instante, le lleva la mirada al sitio y le deja verlo: el agua que ha subido sobre el vado, los cuatro colonos parados en la plataforma con el contorno de la isla a su alrededor. El aviso no le dice qué hacer ni le reprocha nada; le dice «esto ha pasado, aquí». Lo demás (una obra que espera a que baje el agua, un camino que una excavación ha partido) se anota sin interrumpir y desaparece solo cuando deja de ser verdad.

Momento de juego que sirve de prueba (P): primera primavera a 5x. La crecida corta el vado que une el campamento con la ladera donde trabajan tres colonos. El juego pausa, el indicador dice «Pausa automática: vado cortado, 3 colonos aislados». Ctrl+Tab lleva la vista al vado: la barrera de Cortado, el agua turbia por encima, y al otro lado los tres colonos con el icono «atrapado». El jugador decide esperar a que baje el agua o trazar una pasarela más arriba. Reanuda. Dos días después el agua baja; el aviso pasa a «resuelto» en la lista y desaparece al rato sin que nadie lo toque.

Pilares: el principio transversal (el mundo muestra, el aviso confirma y lleva la vista), el pilar 2 (el jugador responde creando condiciones, no despachando mensajes) y el pilar 5 (los atrapados son personas concretas que se ven en el mundo). Enfoque elegido por esta sesión sin consulta, marcado (P): el usuario puede cambiarlo.

## Diseño detallado

### Reglas

**A. Qué es un aviso**

1. **Aviso de la colonia.** Un aviso dice algo que ya pasa o que acaba de pasar, nunca lo que podría pasar (criterio del usuario, 2026-11-25). Hay dos clases:
   - **de estado**: vale mientras dura un estado del mundo (un tramo Cortado, una isla, una obra parada). El emisor publica su aparición y su fin;
   - **de suceso**: un hecho puntual sin estado que dure (una orden rechazada, un camino partido). El emisor solo publica su aparición.
   Ningún sistema emite avisos de una masa de agua como objeto (charca, lago o río con nombre, «a punto de secarse», «se ha secado», «lago desbordado»): el agua no es una entidad (`agua/hidrologia`, regla 6). Sí puede emitir avisos del estado de sitios o tramos del cauce (Inundado, tramo del cauce cortado).
2. **Gravedad.** Cada tipo de aviso es **crítico** o **informativo**; la gravedad es del tipo, no de cada aviso, salvo las variantes de la regla 6 que dependen de un dato del propio aviso (por ejemplo, un Cortado que aísla colonos).
   - **Crítico:** puede pausar el juego (`partida/tiempo`, regla 9), se anuncia con prominencia (requisitos de interfaz) y su estado tiene **siempre** una señal en el mundo (principio transversal, absoluto para los estados críticos). Un tipo crítico sin señal en el mundo no pasa la validación de datos.
   - **Informativo:** entra en la lista sin interrumpir, no pausa nunca. Si su estado tiene señal en el mundo, el aviso la nombra; si no la tiene (una orden rechazada), el aviso es el único rastro, y por eso no puede ser crítico.
3. **Catálogo en datos.** Los tipos de aviso se declaran en `data/` con un ID de texto estable (D17): clase (estado o suceso), gravedad, emisor, datos que lleva, punto de vista (regla 9), señal en el mundo y textos traducibles. El emisor no puede emitir un tipo que no esté en el catálogo. Un sistema nuevo que quiera avisar propone sus tipos en su especificación y se añaden a la tabla de la regla 6 por el camino normal de cambio de diseño. Un mod de datos puede añadir tipos informativos; si un mod puede añadir tipos críticos y cómo emite un mod de código, → ADR (`TheGrass.ModApi`) y Preguntas abiertas, 10.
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

6. **Tabla de tipos.** Los emisores deciden **cuándo** se emite (su regla, que se cita); esta tabla decide la gravedad, la identidad, adónde lleva la vista y qué se ve en el mundo. Las gravedades marcadas `[PREGUNTA]` llevan la propuesta de esta especificación y su pregunta.

   | ID | Emisor y regla | Clase | Gravedad | Identidad (mismo aviso) | Causa · lo que señala | Punto de vista | Señal en el mundo |
   |---|---|---|---|---|---|---|---|
   | `camino_cortado` | `logistica/caminos`, reglas 9 y 16: un vado o una pasarela pasa a Cortado; solo la primera vez de cada estación | Estado | Informativo; **crítico si aísla colonos** (la isla que crea el agua al cortar se avisa como Cortado, caminos regla 8) [PREGUNTA 1] | El tramo | Agua · el tramo, la profundidad del agua sobre él y, si aísla colonos, la zona aislada y sus colonos con destino fuera | El centro del tramo | Señal de Cortado de caminos (barrera o hito); si aísla colonos, el icono «atrapado» en ellos [PREGUNTA 5] y sin contorno de isla (caminos, regla 8) |
   | `camino_partido` | Caminos, reglas 12 y 16: una obra ajena sin «respetar caminos» parte un camino | Suceso | Informativo | — | La obra · el camino y sus restos | El hueco (el punto medio de la parte pisada) | El hueco en el mundo; su marca de obra, con herramienta abierta o mientras la obra está en ejecución (herramientas, «Cómo se ven…») |
   | `camino_bloqueado` | Caminos, reglas 12 y 16: un tramo (o la obra nueva de uno En reemplazo) pasa a Bloqueado; solo la primera vez | Estado | Informativo | El tramo | La obra que lo causa · el tramo y el motivo | El tramo bloqueado | Marca de obra Bloqueado (herramientas; terraformación, regla 15) |
   | `rescate_fallido` | Caminos, regla 8: los rescates fallidos de un paso, juntos; solo la primera vez por colono | Estado | **Crítico** | El paso de aparición | La obra, el agua o ninguna · los colonos sin salida | El primer colono (menor identificador); repetida, recorre los demás | Icono «atrapado» con el texto «sin salida» en cada colono (regla 15) |
   | `isla` | Caminos, reglas 8 y 16: una zona conectada que no es tierra firme con colonos cuyo destino está fuera; una vez mientras exista; la isla del agua, como mucho una vez por estación | Estado | **Crítico** | La isla (caminos: cambia si se une o se parte); para la histéresis, regla 13 | La obra, el agua o ninguna · la zona, sus colonos atrapados y su número | Con obra: la obra que la causó (decisión del usuario, 2026-11-25). Del agua: el sitio intransitable por el agua más cercano a la isla (caminos, regla 8). Sin causa: la propia isla (F3) | Contorno grueso discontinuo con «isla · N atrapados» e icono «atrapado» en sus colonos (regla 14) |
   | `destino_inalcanzable` | Caminos, reglas 8 y 16: un destino de colonos de tierra firme que está fuera de ella; uno por destino, mientras siga | Estado | Informativo [PREGUNTA 2] | El destino | Ninguna o la obra · el destino y cuántos colonos lo buscan | El destino | Marca «nadie llega» sobre el destino (regla 16) |
   | `obra_parada` | `mundo/terraformacion`, regla 15, y caminos, regla 6: un tramo de terreno o una obra de camino lleva más de `dias_atasco_aviso` días bajo agua, esperando tierra o esperando material; o falta tierra o material en todo el valle (en el acto) | Estado | Informativo | El encargo (o el tramo de camino) y la causa: un aviso por encargo y causa (terraformación, regla 15) | El agua o la falta de existencias · el encargo, sus tramos parados y el motivo | El tramo parado de menor identificador | Marca de obra parada con su icono y patrón (terraformación, regla 15) |
   | `escalon_abierto` | Terraformación, reglas 12 y 15: un borde queda como escalón abierto | Estado | Informativo | El escalón (su borde) | El motivo (agua, sin tierra, entre caminos, talud que no aterriza, lo que pisaría) · el borde | El punto medio del borde | La cara vertical de tierra, que es terreno; su marca, solo con una herramienta de terreno abierta (terraformación, regla 12) |
   | `encargo_bloqueado` | Terraformación, regla 15: un encargo pasa a Bloqueado; solo la primera vez | Estado | Informativo | El encargo | La obra que lo causa · el encargo y el motivo | El encargo bloqueado (la celda de menor índice de las que lo hacen no construible) | Marca de obra Bloqueado sobre su huella y sobre esas celdas (terraformación, regla 15) |
   | `orden_rechazada` | `partida/tiempo`, regla 8: una orden del jugador deja de ser válida al aplicarse; las de un mismo paso, agrupadas | Suceso | Informativo (decisión del usuario, 2026-11-25) | El paso | Tiempo · las órdenes y su motivo | La primera orden en el orden de aplicación; repetida, recorre las demás (tiempo, requisitos de interfaz) | Ninguna: no hay estado |
   | `cauce_cortado` | `agua/hidrologia`, Estados: un tramo del cauce del río pasa de corriente a cortado | Estado | Informativo [PREGUNTA 4] | El tramo del cauce | Agua · el tramo y su punto de corte | El punto de corte (la primera sección aguas arriba de la racha) | Lecho a la vista; el punto de corte se distingue (hidrología, requisitos visuales) |
   | `inundacion` | Hidrología, regla 14 y Estados: sitios que pasan a Inundado | Estado | Informativo; **crítico si cubre algo de la colonia** [PREGUNTA 3] | El conjunto de sitios Inundados conectados; «la misma» si comparte algún sitio, como la isla del agua de caminos [PREGUNTA 4] | Agua · los sitios y lo de la colonia que cubren (caminos, obras, acopios, colonos; más adelante edificios y cultivos) | Lo de la colonia cubierto de menor identificador; si no cubre nada, el sitio Inundado de menor índice | Agua turbia sobre suelo que no es cauce (hidrología, requisitos visuales) |

   El aviso de la colonia que da tiempo al intentar reanudar durante la guarda no es un aviso de este catálogo: es un texto del indicador de tiempo (`partida/tiempo`, regla 9).
7. **Avisos futuros** (sin especificación de su emisor; mapa de sistemas, fila 44). Escasez de agua o comida (`colonos/necesidades`), enfermedad y epidemia (`colonos/salud`), muerte de un colono (`colonos/ciclo-de-vida`), daños por inundación (`construccion/obras`, `construccion/edificios`), plagas (`agricultura`). Cada especificación propone sus tipos con la tabla de la regla 6 y las reglas de esta especificación: estado y no predicción (un colono con sed es un estado; «la comida se acabará en 3 días» es una predicción), señal en el mundo si es crítico, identidad e histéresis. Hasta entonces no forman parte del catálogo.

**C. Ciclo de vida**

8. **Aparición.** Un aviso aparece en el paso en que el emisor lo publica. Si su identidad coincide con un aviso que sigue activo o con uno Resuelto en espera (regla 13), no hay aparición nueva: el aviso existente se actualiza (sus datos y su texto) o vuelve a Activo. Solo una aparición nueva de un aviso crítico cuenta para la pausa automática (`partida/tiempo`, regla 9: «salta por aparición, identificada por el aviso»).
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
    - Se suma a la histéresis física del emisor (la de Cortado con `histeresis_agua_m`, la de Inundado con `histeresis_inundacion_m`) y al enfriamiento de la pausa de tiempo (`enfriamiento_pausa_auto_dias`), que es por aviso y solo decide si una aparición nueva pausa.
14. **Marca de isla y «atrapado»** (decisión del usuario, 2026-11-25: las dibuja esta especificación).
    - **Contorno de isla:** un contorno grueso discontinuo sobre el borde exterior de los sitios de la isla, con la etiqueta «isla · N atrapados», donde N es el número de colonos de la isla cuyo destino está fuera de ella. Se ve sin herramienta, a cualquier distancia y de noche, mientras la zona sea isla. Al cambiar N, la etiqueta cambia; no hay aviso nuevo.
    - La isla que crea el agua al cortar un vado o una pasarela no lleva contorno: solo la señal de Cortado (caminos, regla 8). La isla del agua sin tramo Cortado y la isla sin causa sí lo llevan.
    - **Icono «atrapado»:** sobre cada colono de una isla cuyo destino está fuera, mientras lo esté. Al seleccionarlo, su ficha dice con texto que está atrapado y cuál es su destino.
    - Son avisos de estado, no marcas de obra: no dependen de que haya una herramienta abierta ni una obra en curso, y desaparecen en el paso en que el estado termina (caminos, requisitos visuales).
15. **Colonos sin salida.** Un colono del aviso `rescate_fallido` lleva el icono «atrapado» con el texto «sin salida» mientras no tenga ningún paso de salida. No lleva contorno de isla: un sitio sin salida no es una isla (caminos, regla 8).
16. **Marca «nadie llega»** (decisión del usuario, 2026-11-25: la dibuja esta especificación). Sobre el destino inalcanzable, un icono con el texto «nadie llega», visible sin herramienta, a cualquier distancia y de noche, mientras siga inalcanzable. La ficha del destino dice cuántos colonos lo buscan.

**D. Lista, historial y teclas**

17. **Recorrer los avisos** (`interfaz/camara-y-controles`, regla 19, aprobada).
    - **Tab** (contexto Global): visita la siguiente entrada de la lista en el orden de la regla 11. La primera pulsación tras un cambio de la lista empieza por la primera entrada; las siguientes avanzan y tras la última vuelven a la primera. Con una herramienta abierta y un plano con problemas o avisos del plano, Tab es «siguiente problema» de la herramienta (cámara y controles, regla 15, condición).
    - **Mayús+Tab:** lo mismo que Tab, pero llega siempre a los avisos de la colonia, también con una herramienta abierta (cámara y controles, regla 19; herramientas, Referencias). [PREGUNTA 6] si debe ser «anterior» fuera de las herramientas.
    - **Ctrl+Tab:** visita el aviso que causó la pausa automática y, repetida, sus demás causantes (`partida/tiempo`, requisitos de interfaz; pendiente de aplicar en cámara y controles en modo admin).
    - Sin avisos en la lista, Tab y Mayús+Tab no mueven la cámara y un mensaje breve dice «no hay avisos». Ctrl+Tab sin causa de pausa automática que visitar dice «no hay pausa automática que revisar».
    - Las entradas resueltas también se visitan: el jugador puede ir a ver dónde pasó.
18. **Descartar.** El jugador puede quitar una entrada de la lista (botón en la entrada, o «descartar resueltos» para todas las resueltas). Descartar no resuelve nada: el aviso pasa al historial, la marca del mundo sigue mientras dure el estado y, si es de estado, su fin se sigue anotando en el historial. Un aviso descartado que se resuelve y reaparece después de su histéresis es una aparición nueva. Un aviso crítico activo también se puede descartar [PREGUNTA 8]. Nada obliga a descartar: la lista se vacía sola (regla 19).
19. **Vida en la lista.** Una entrada sale sola de la lista y pasa al historial:
    - un aviso de suceso, cuando se cumple F1 desde su aparición;
    - un aviso de estado, cuando está Cerrado (regla 13) y se cumple F1 desde su resolución;
    - cualquiera, al descartarlo.
    Un aviso de estado activo no sale nunca solo de la lista: dura lo que dura su estado. En pausa no corren los días de juego, así que en pausa ninguna entrada caduca.
20. **Historial.** Todos los avisos, críticos e informativos, quedan en el historial con su fecha de aparición, su fecha de fin si la tiene, su causa, lo que señalaron, si pausaron o no (y si no, por qué: enfriamiento u opción desactivada) y si se descartaron. El historial guarda los últimos `historial_max_avisos`; al pasar, sale el más antiguo. Cubre el historial de avisos críticos de `partida/tiempo` (caso 17), también los que se resuelven antes de que el jugador los mire. Desde el historial se puede visitar cualquier aviso. Si el historial se guarda con la partida, [PREGUNTA 7].

**E. Relación con la pausa automática**

21. **Contrato con `partida/tiempo`** (regla 9, que no se repite aquí):
    - En la fase 6 de cada paso (`partida/tiempo`, regla 12), esta especificación entrega a tiempo las **apariciones nuevas** de avisos críticos del paso, cada una con su identidad. Un aviso que vuelve a Activo desde Resuelto en espera no es una aparición (regla 13). Tiempo decide si pausa (opción activa, enfriamiento por aviso, Pausar en el mismo paso).
    - Tiempo devuelve, por cada aparición crítica, si causó la pausa o no y por qué. La entrada lo muestra: un aviso crítico que no pausó por el enfriamiento lleva la marca «no ha pausado» con la misma prominencia que uno que pausa, salvo que otro aviso pause en ese paso (`partida/tiempo`, regla 9 y caso 17).
    - Una variante crítica (el `camino_cortado` que aísla colonos) cuenta como crítica en su aparición. Un aviso informativo que pasa a cumplir la condición mientras está activo no es una aparición nueva y no pausa. Por ejemplo, un Cortado que ya existía y tras el que un colono queda aislado más tarde (un cambio de destino): el Cortado no vuelve a aparecer, y lo que caminos publica es una isla del agua (su regla 8: isla sin causa en su paso con algún sitio del borde intransitable por el agua), que es crítica y pausa por su cuenta [PREGUNTA 1].
    - Con la pausa automática desactivada (`partida/opciones-y-mods`), los avisos críticos se anuncian igual, con la misma prominencia, y no pausan.
    - Los avisos que ya estaban activos al terminar el asentamiento o al cargar no son apariciones nuevas (`partida/tiempo`, Estados).
    - Los avisos de la primera evaluación de la partida (una isla sin causa en el primer cálculo de zonas, por ejemplo) aparecen en el primer paso tras reanudar y pausan como cualquier otro.

### Estados y transiciones

**Aviso**

| Estado | Pasa a | Cuándo |
|---|---|---|
| — | Activo, nuevo | El emisor lo publica y su identidad no coincide con ningún aviso Activo ni Resuelto en espera (aparición nueva; regla 8) |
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

Un aviso descartado sigue su ciclo (Activo → Resuelto en espera → Cerrado) desde el historial; si vuelve a Activo desde Resuelto en espera, no vuelve a la lista, porque no es una aparición nueva. [PREGUNTA 8] si un aviso crítico descartado que vuelve a Activo debe volver a la lista.

**Cadencias**

| Qué | Cuándo |
|---|---|
| Apariciones, actualizaciones y fines de avisos | Por evento: en el paso en que el emisor los publica (fases 1 a 3 de `partida/tiempo`, regla 12) |
| Entrega de apariciones críticas a tiempo | Fase 6 del paso (`partida/tiempo`, regla 12) |
| Histéresis (F2) | Se comprueba en cada paso, con el tiempo de mundo de tiempo |
| Vida en la lista (F1) | En cada fotograma, con el tiempo de mundo publicado y el reloj real; es de la presentación |
| Marcas de isla, «atrapado» y «nadie llega» | Siguen el estado que publica caminos en cada paso en que cambia (caminos, Cadencias: por evento) |

### Interacción con otros sistemas

Esta especificación es de presentación: no cambia el estado de la simulación ni envía comandos. Lee lo que publican los emisores y pide a la cámara que lleve la vista.

| Sistema | Entra en avisos | Sale de avisos | Dueño de la interfaz |
|---|---|---|---|
| partida/tiempo | Aviso de orden rechazada (regla 8); fecha, hora y tiempo de mundo; por cada aparición crítica, si pausó y por qué; estado efectivo (pausa) | Apariciones nuevas de avisos críticos del paso, con su identidad (regla 21); historial de avisos críticos (caso 17) | Avisos: qué es crítico, su identidad, su histéresis y el historial. Tiempo: la pausa, su enfriamiento y la guarda |
| logistica/caminos | Avisos de Cortado, partido, bloqueado, rescates fallidos, isla y destino inalcanzable, con causa, lo que señalan, sus datos y el fin de cada estado (regla 16); zonas, islas, sus colonos atrapados y destinos inalcanzables, para las marcas | — | Caminos: cuándo se emite y el estado. Avisos: presentación y marcas de isla, «atrapado» y «nadie llega» |
| mundo/terraformacion | Avisos de obra parada (también en el acto), escalón abierto y encargo bloqueado, por encargo y causa, con su fin (regla 15) | — | Terraformación: cuándo. Avisos: presentación |
| agua/hidrologia | Estados por sitio (Inundado) y tramos del cauce cortados con su punto de corte; solo el estado actual | — | Hidrología: el dato. Avisos: los avisos `inundacion` y `cauce_cortado` y su cadencia [PREGUNTA 4] |
| interfaz/camara-y-controles | Asignación de teclas (Tab, Mayús+Tab, Ctrl+Tab); fin del vuelo | Peticiones de llevar la vista (su regla 7); acciones con nombre, contexto y condición (abajo) | Avisos: las acciones. Cámara y controles: la asignación y el vuelo |
| interfaz/herramientas-de-trazado | Ninguna: sus avisos del plano no son de aquí | — | Herramientas |
| interfaz/ciclo-de-luz | Contrato de noche (estados críticos legibles de noche) | Las marcas de esta especificación se ven de noche | Ciclo de luz |
| partida/opciones-y-mods | Opción de pausa automática (de tiempo); volumen y opciones de accesibilidad de los avisos (requisitos de interfaz) | — | Opciones |
| partida/guardado | — | Lo que haya que guardar de avisos (Pendiente de arquitectura; [PREGUNTA 7]) | Guardado |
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
- **Si tras un Cortado que no aislaba colonos queda uno aislado más tarde, mientras sigue Cortado:** el Cortado no vuelve a aparecer ni pausa; caminos publica una isla del agua, que aparece, pausa (si toca) y lleva contorno (regla 21) [PREGUNTA 1].
- **Si se resuelve un aviso que está en un grupo por obra:** solo esa línea pasa a «resuelto»; el grupo sigue en la lista mientras le quede algún aviso.
- **Si una obra causa más avisos que caben en su entrada:** la entrada muestra el recuento por tipo («partió 7 caminos») y la visita los recorre todos.
- **Si en un paso aparecen muchos avisos con la causa agua** (la primera crecida de primavera): una entrada por tipo y paso (regla 10).
- **Si el jugador pulsa Tab durante un arrastre de cámara o con un campo de texto activo:** cámara y controles ignora la petición (su tabla de estados) o el campo se queda la tecla.
- **Si el jugador pulsa Tab mientras la cámara vuela a otro aviso:** manda la última petición; el vuelo cambia de destino sin saltos (cámara y controles, casos límite).
- **Si la lista cambia entre dos Tab** (aparece o sale una entrada): la siguiente pulsación empieza por la primera entrada (regla 17), para que el jugador vea antes lo más grave.
- **Si se carga una partida:** los avisos activos al guardar no son apariciones nuevas y no pausan (`partida/tiempo`, Estados). La lista que se ve al cargar depende de [PREGUNTA 7].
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
| agua/hidrologia (aprobada) | Fuerte (es emisor) | Inundado y tramos del cauce cortados | La lista |
| interfaz/herramientas-de-trazado (aprobada) | Ninguna en esta dirección | Remite a avisos las marcas de isla, «atrapado» y «nadie llega» | La lista como débil |
| interfaz/ciclo-de-luz (borrador) | Débil | Contrato de noche de `partida/tiempo` | No la lista: propuesta en el informe |
| partida/opciones-y-mods (sin especificación) | Débil | Opción de pausa automática; volumen de avisos; opciones de accesibilidad | Provisional |
| partida/guardado (sin especificación) | Débil | Qué se guarda de avisos ([PREGUNTA 7]) | Provisional |
| colonos/necesidades, colonos/salud, colonos/ciclo-de-vida, construccion/obras, construccion/edificios, agricultura (sin especificación) | Débil (emisores futuros) | Sus avisos, con las reglas 3, 4 y 7 | Lo declararán al especificarse (mapa de sistemas, fila 44) |

## Parámetros (van a data/)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `histeresis_resolucion_dias` | 1 (cubre el ciclo de casa y trabajo de un día; 4 min reales a 1x, 4,8 s a 50x) | 0–5 | Un estado que de verdad vuelve tras días no se reavisa ni pausa | Avisos que oscilan reaparecen y, fuera del enfriamiento de tiempo, pausan | F2; `enfriamiento_pausa_auto_dias` de `partida/tiempo` |
| `vida_lista_dias` | 2 | 0–15 | La lista se llena de avisos resueltos y viejos | A 1x y 5x, avisos que salen antes de leerlos | F1 |
| `vida_lista_min_s` | 60 | 10–600 | A 50x la lista guarda avisos de muchos días | A 50x los avisos salen antes de leerlos | F1 |
| `historial_max_avisos` | 200 | 50–2000 | Coste de memoria y de guardado ([PREGUNTA 7]) | Se pierden avisos críticos de hace poco | Regla 20 |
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
- **Señales que no dibuja esta especificación** y que sus avisos nombran: la señal de Cortado (caminos), las marcas de obra (terraformación, herramientas), el agua turbia de Inundado y el lecho del cauce cortado (hidrología).
- **Llegada de la vista:** el pulso de cámara y controles (su requisito visual) y el resalte de lo señalado mientras dura.
- **Lo que necesita la vista:** de caminos, por isla, sus sitios (para el contorno), sus colonos con destino fuera y N; los colonos sin salida; los destinos inalcanzables. De cada aviso, los datos de la regla 4. Del tiempo, la fecha y el estado efectivo.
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
| agua/hidrologia | Regla 6 (el agua no es una entidad); regla 14 y Estados (Inundado, tramo del cauce cortado); requisitos de interfaz (avisos solo del estado actual) | Reglas 1, 6 |
| interfaz/herramientas-de-trazado | Regla 3 (avisos del plano, fuera de aquí; silueta de Ajustada); «Cómo se ven reemplazo, partido e islas»; convención de distancia de las marcas | Visión general; regla 14; requisitos visuales |
| interfaz/camara-y-controles | Regla 7 (llevar la vista, pulso de llegada); regla 15 (contextos y condiciones); regla 19 (Tab y Mayús+Tab); casos límite (dos peticiones seguidas) | Reglas 9, 17; Interacción |
| interfaz/ciclo-de-luz | Contrato de noche y de luz fija | Requisitos visuales |

## Pendiente de arquitectura (→ ADR)

- **Dónde viven los avisos:** la simulación emite sucesos y estados (aparición, actualización, fin) de forma determinista; si la identidad, la histéresis (F2) y la entrega a tiempo de la fase 6 son de la simulación o de la presentación. F2 solo usa tiempo de mundo y puede ser cualquiera de las dos; F1 usa tiempo real y es de la presentación.
- **Identidad de los avisos:** las claves de cada tipo (tramo, encargo, destino, conjunto de sitios) y cómo se compara «comparte algún sitio» sin recorrer islas enteras en cada paso.
- **Guardado:** qué hay que guardar para que al cargar los avisos activos no sean apariciones nuevas (caminos ya guarda los avisos dados), si se guarda el historial ([PREGUNTA 7]) y si se guardan los Resueltos en espera (sin ellos, un aviso que oscila justo al cargar podría pausar una vez).
- **Mods:** cómo declara un mod sus tipos en el catálogo y cómo los emite un mod de código por `TheGrass.ModApi`; si un mod puede declarar tipos críticos ([PREGUNTA 10]).
- **Render:** coste del contorno de islas grandes y de muchos iconos a distancia (convención de herramientas), dentro del presupuesto del spike R-06.
- **Textos:** plantillas traducibles con parámetros (números, nombres de colonos, identificadores de obra).
- **Orden total de emisión** entre emisores de la misma fase, para la regla 11.

## Preguntas abiertas

1. **¿Qué Cortado es crítico?** (regla 6, regla 21, casos límite). Caminos propone Cortado e isla críticos.
   - (a) Todo `camino_cortado` es crítico (propuesta de caminos). Cada primavera pausa la primera crecida, aunque no aísle a nadie.
   - (b) **Recomendada:** solo es crítico el Cortado que aísla colonos (la isla del agua que caminos avisa como Cortado); los demás, informativos. La pausa queda para las personas atrapadas; el vado cortado sigue visible en el mundo y en la lista.
   - (c) Ningún Cortado es crítico; solo la isla.
2. **¿Es crítico el destino inalcanzable?** (regla 6).
   - (a) **Recomendada:** informativo. Nadie está atrapado; el destino lleva «nadie llega» en el mundo; si de él depende la vida de la colonia (agua, comida), lo avisarán necesidades y salud cuando existan.
   - (b) Crítico.
3. **¿Es crítica la inundación?** (regla 6).
   - (a) Siempre informativa: el agua turbia ya se ve.
   - (b) **Recomendada:** crítica solo si cubre algo de la colonia (un camino, una obra, un acopio, un colono; después, edificios y cultivos); informativa si solo cubre terreno.
   - (c) Siempre crítica.
4. **Cadencia de los avisos del agua de hidrología** (regla 6). Hidrología los llama avisos «críticos» del estado actual, pero no fija su cadencia.
   - (a) **Recomendada:** `cauce_cortado`, informativo, como mucho una vez por estación por tramo; `inundacion`, como mucho una vez por estación por conjunto de sitios conectados, sin avisar uno que comparta algún sitio con otro ya avisado en esa estación (la misma regla que la isla del agua de caminos).
   - (b) Cada vez que el estado aparece, solo con la histéresis de F2.
   - (c) Sin aviso de cauce cortado: solo se ve en el mundo y en la capa hídrica.
5. **Iconos «atrapado» en la isla que crea un Cortado** (reglas 6 y 14). Caminos dice que esa isla «no lleva contorno de isla: solo la marca de Cortado».
   - (a) **Recomendada:** sin contorno, pero sus colonos sí llevan el icono «atrapado»: es el estado de cada colono y el principio transversal pide verlo en el mundo.
   - (b) Ni contorno ni iconos: solo la señal de Cortado.
6. **Mayús+Tab** (regla 17). Cámara y controles (aprobada) asigna Tab y Mayús+Tab a «siguiente aviso de la colonia»; herramientas dice que Mayús+Tab llega a la colonia con una herramienta abierta.
   - (a) **Recomendada:** se queda así: Mayús+Tab es siempre «siguiente aviso de la colonia», también con herramienta. No hay «anterior».
   - (b) Mayús+Tab es «aviso anterior» sin herramienta y «siguiente aviso de la colonia» con herramienta (cambia una especificación aprobada).
   - (c) Mayús+Tab es «aviso anterior» siempre, y la colonia con herramienta usa otra tecla (cambia dos aprobadas).
7. **¿Se guarda el historial?** (regla 20; `partida/guardado`).
   - (a) **Recomendada:** sí, los últimos `historial_max_avisos`, con la lista de la entrada; al cargar se ve lo mismo que al guardar.
   - (b) Solo los avisos activos; el historial empieza vacío al cargar.
   - (c) Nada: los activos se reconstruyen con el estado de la simulación y la lista empieza vacía.
8. **Descartar un aviso crítico activo** (regla 18, Estados).
   - (a) **Recomendada:** se puede; va al historial y la marca del mundo sigue. Si vuelve a Activo desde Resuelto en espera, no vuelve a la lista (no es aparición nueva).
   - (b) Se puede, y vuelve a la lista si vuelve a Activo.
   - (c) No se puede descartar mientras esté activo.
9. **¿Avisos de la colonia para el efecto seguro del plan?** (Visión general). Pasarela que se perderá, agua que entrará con la apertura, acopio que corta un camino: hoy son avisos del plano de herramientas, antes de confirmar.
   - (a) **Recomendada:** se quedan en el plano. Cuando pasan, ya los cubren los avisos de estado (el camino partido, la isla que crea el acopio, el sitio Inundado).
   - (b) Además, un aviso informativo de la colonia cuando la obra lo ejecuta.
10. **¿Puede un mod declarar avisos críticos?** (regla 3).
   - (a) **Recomendada:** sí, con la misma validación (señal en el mundo obligatoria y su histéresis), porque los mods de código añaden sistemas.
   - (b) Solo informativos.
