---
titulo: Cámara y controles
sistema: interfaz/camara-y-controles
estado: aprobado
fecha: 2026-11-26
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md
  - docs/10-sistemas/partida/guardado/especificacion.md
---

# Cámara y controles

## Resumen

La cámara de órbita libre con la que el jugador recorre el valle de 4 km, desde el valle entero hasta un colono a ras de suelo; la selección de un objeto con un clic; y la asignación de teclas y botones a todas las acciones del juego, por contextos y validada desde `data/`. Es solo presentación: no cambia el estado de la simulación.

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP` · Depende de: `mundo/generacion-del-mapa, agua/hidrologia (débil), sistemas con ficha (débil), partida/guardado (débil), interfaz/ciclo-de-luz (débil)` · Pilares: `Principio transversal. El estado del mundo se ve en el mundo; Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes`

## Origen en la descripción

- §1, D1: mapa local de 4 a 8 km. La cámara tiene que abarcar esa escala.
- §2, principio transversal: el estado del mundo se lee en el mundo, así que hay que poder acercarse a mirarlo.
- §4: las herramientas de trazado son una parte fundamental del juego; aquí se asignan sus acciones.
- Mapa de sistemas: orden 6, MVP, Presentación. README del subsistema: "cámara, selección y atajos".
- Requisitos de otras especificaciones: `mundo/generacion-del-mapa` (cámara centrada en el punto de inicio, límites del mapa) e `interfaz/herramientas-de-trazado` (regla 2 y su 📌 de requisitos de interfaz).

## Visión general

La cámara y los controles son la forma en que el jugador mira el valle y actúa sobre él. El subsistema abarca tres cosas:
- **Cámara:** una órbita totalmente libre (elección del usuario, 2026-11-22). El jugador desplaza, rota, inclina y acerca la vista por separado, desde el valle entero hasta un colono a ras de suelo. Así puede leer el estado del mundo en el propio mundo (principio transversal): el verde de una ribera, el agua que cruza un camino, un colono cansado. Los únicos límites son los bordes del mapa, el terreno y el agua, y cuando uno de ellos obliga a corregir la vista, la corrección es suave y la cámara vuelve sola a lo que el jugador pidió.
- **Selección:** un clic sobre algo del mundo (un colono, una planta, un camino, un encargo…) lo selecciona y abre su ficha. Qué muestra cada ficha lo decide su sistema; aquí se decide cómo se selecciona.
- **Asignación de acciones:** todas las acciones del juego tienen nombre, y cada una tiene asignada una tecla o un botón de ratón, o un botón en pantalla. Incluye las de las herramientas de trazado y los atajos globales (pausa, velocidad, capas). La asignación por defecto vive en `data/`. El jugador podrá cambiarla cuando llegue `partida/opciones-y-mods`; en el MVP usa la asignación por defecto (regla 17).

En el MVP se juega con ratón y teclado; el mando queda fuera (elección del usuario, 2026-11-22).

La cámara y los controles son solo presentación: no cambian el estado de la simulación ni su determinismo. Las acciones que sí lo cambian (confirmar un plano, cancelar un encargo) las envía su sistema como comandos. Los atajos globales solo se asignan aquí; lo que hacen es de sus sistemas.

Sin este subsistema, el jugador no puede ver ni tocar el juego. Es la puerta de todo lo demás.

## Fantasía del jugador

El jugador usa la cámara directamente y todo el tiempo. Lo que debe sentir: **del valle al colono, sin cortes** (elección del usuario, 2026-11-22). Girando la rueda se aleja hasta ver el valle (dónde verdea, por dónde corre el agua, dónde se han abierto caminos), entero hasta donde llega la distancia máxima (F4), y con otro gesto se acerca hasta un colono que cruza el arroyo con el agua por las piernas. La cámara nunca estorba a esa curiosidad. No hay vistas bloqueadas, ni saltos de escala, ni paneles que sustituyan a mirar. El estado del mundo se lee en el mundo (principio transversal), y los efectos son locales y visibles (pilar 1): para saber por qué un campo amarillea, el jugador baja a mirarlo.

Momento de referencia: tras un verano seco, el jugador se aleja y ve una mancha parda junto a la acequia. Se acerca sin soltar el ratón, rodea la ladera y descubre que la terraza de arriba desvía el agua. Gira para ver el perfil y traza la corrección allí mismo.

## Diseño detallado
### Reglas

**A. Cámara**

1. **Estado de la cámara.** Cuatro valores (órbita libre):
   - el **pivote**, el punto del suelo visible en el centro de la vista (donde el eje de la cámara corta el suelo): el terreno o, donde hay agua visible (al menos `profundidad_visible_min_m` de hidrología), su superficie. Su posición horizontal cambia al desplazar; su altura se deriva del suelo en cada momento, suavizada;
   - la **distancia** al pivote;
   - la **rotación** alrededor de la vertical (0° = norte arriba; crece en el sentido de las agujas del reloj vista desde arriba);
   - la **inclinación**, de casi horizontal a cenital.

   Cada valor tiene un **valor deseado**, el que fija el jugador con sus controles, y un **valor efectivo**, el que se ve. Son iguales salvo cuando un límite de la regla 5 obliga a corregir la vista. Cada control cambia los valores que su regla declara: las teclas cambian uno solo; la órbita y el zoom alrededor del cursor (reglas 3 y 4) cambian además el pivote y la distancia, porque mantienen fijo en la pantalla el punto agarrado (revisión del 2026-11-22).
2. **Desplazar.** Mueve el pivote en horizontal.
   - Con el teclado (W, A, S, D o las flechas), en la dirección de la rotación (W hacia donde mira la cámara en planta), con la velocidad de F1. Dos direcciones a la vez forman una diagonal de la misma velocidad; dos teclas de la misma dirección (W y ↑) no suman, y dos opuestas se anulan.
   - Arrastrar con el botón derecho "agarra" el suelo: el punto que estaba bajo el cursor se queda bajo el cursor (elección del usuario, 2026-11-22). El arrastre se mide sobre un plano horizontal a la altura del punto agarrado. Si el cursor queda por encima del horizonte de ese plano o en un ángulo rasante (regla 10), el pivote deja de moverse hasta que vuelva. Si el arrastre empieza sin punto bajo el cursor (cielo o fuera del mapa), no desplaza.
   - Un movimiento del ratón con el botón pulsado menor que `umbral_arrastre_px` es un clic; igual o mayor, es un arrastre. Un clic derecho sigue siendo "volver".
   - Llevar el cursor al borde de la pantalla (a `margen_borde_px` o menos) desplaza la cámara solo si el jugador activa esa opción; por defecto está desactivada (elección del usuario, 2026-11-22).
3. **Orbitar.**
   - Arrastrar con el botón central rota (movimiento horizontal) e inclina (movimiento vertical) alrededor del punto P del suelo donde empezó el arrastre (elección del usuario, 2026-11-22). Es un giro rígido de la cámara alrededor de P: P se queda bajo el mismo píxel, la cámara no salta, y el pivote (el centro de la vista) y la distancia se recalculan. Mientras se orbita, la marca se dibuja en P. Si el giro dejara el pivote fuera del mapa, se recorta al borde.
   - Si el arrastre empieza sin punto bajo el cursor (cielo, fuera del mapa o ángulo rasante), se orbita alrededor del pivote actual.
   - Mientras se sigue algo (regla 8), se orbita siempre alrededor de lo seguido.
   - Con el teclado, Q y E rotan y R y F inclinan, alrededor del pivote.
   - La inclinación deseada va de `inclinacion_min_grados` a 90° (cenital).
4. **Zoom.**
   - La rueda acerca o aleja hacia el punto del suelo bajo el cursor, que se queda bajo el cursor (elección del usuario, 2026-11-22). La nueva distancia sale de F2. En llano la proporción es exacta; con relieve manda que el punto se quede bajo el cursor y la proporción es aproximada.
   - Sin punto bajo el cursor, o mientras se sigue algo, el zoom va hacia el pivote.
   - Con el teclado, + y − (también los del teclado numérico) acercan o alejan hacia el pivote.
   - Cada paso cambia la distancia deseada en una proporción fija (F2), entre `distancia_min_m` y `distancia_max_m` (F4). Así el zoom se siente igual de cerca que de lejos. Los pasos pueden ser fraccionarios (ruedas de alta resolución, touchpad).
5. **Límites.**
   - El pivote nunca sale del mapa (`tamano_mapa_m`, de `mundo/generacion-del-mapa`).
   - La cámara nunca queda a menos de `altura_min_sobre_suelo_m` sobre el terreno o sobre la superficie del agua que tiene debajo, ni bajo el agua.
   - El terreno no se interpone entre la cámara y el pivote.
   - A gran distancia, la inclinación efectiva tiende a la de F7, para que la vista lejana muestre el valle y no solo el horizonte (revisión del 2026-11-22). Es un límite **suave** (revisión del 2026-11-22, tercera): la inclinación efectiva se acerca a la de F7 con el mismo movimiento suave de la vuelta, en los dos sentidos, así que un paso de zoom no la hace saltar.
   - **Corrección** (elección del usuario, 2026-11-22; revisión del 2026-11-22). Si los valores deseados incumplen uno de los tres primeros límites (pivote, altura sobre el suelo o el agua, terreno interpuesto), la cámara corrige primero la inclinación efectiva: la sube hasta cumplirlos (F5). Si ni a 90° basta, acerca la distancia efectiva, nunca por debajo de `distancia_min_m`. Esos tres límites son **duros**: la cámara nunca queda bajo el suelo, bajo el agua ni por debajo de `altura_min_sobre_suelo_m`, ni un solo fotograma, así que la corrección actúa en el mismo fotograma en que hace falta.
   - **Prioridad y orden** (revisión del 2026-11-22, tercera). Los límites duros mandan sobre mantener un punto bajo el cursor (reglas 3 y 4): mientras uno actúa, el punto agarrado puede desplazarse en la pantalla. En cada fotograma, primero los controles cambian los valores deseados; después se calculan los efectivos (límites duros y F7); por último se deriva el pivote (regla 1).
   - **Vuelta.** Cuando un límite duro deja de actuar, la inclinación y la distancia efectivas vuelven a las deseadas (o a la de F7, si es mayor) con un movimiento suave, sin rebote, que termina en `tiempo_suavizado_s` y es igual con cualquier tasa de fotogramas. Para no oscilar al rodear una loma, la vuelta por el terreno interpuesto no empieza mientras la línea de vista con una inclinación `histeresis_vista_grados` menor que la deseada (o 0°, si sale negativa) corte el terreno en algún punto que no sea el pivote. La altura mínima no lleva histéresis: F5 cambia de forma continua con la distancia.
   - Mientras un límite duro actúa, un indicador discreto dice "vista limitada por el suelo". Mientras F7 mantiene la inclinación efectiva por encima de la deseada, dice "vista limitada por la distancia".
   - F1 usa la distancia efectiva. Un control que se aleja del límite (subir la inclinación con R o el arrastre central, o alejarse con el zoom cuando la distancia está acortada) parte del valor efectivo, así que no hay zona muerta. Un control que va hacia el límite (bajar la inclinación con F) cambia solo el valor deseado; el efectivo no cambia mientras el límite actúe. Así la cámara siempre vuelve a lo último que pidió el jugador (revisión del 2026-11-22, tercera).
6. **Inicio y carga.**
   - Al empezar una partida, el pivote está en el punto de inicio (`mundo/generacion-del-mapa`, requisitos de interfaz), con `distancia_inicial_m`, `inclinacion_inicial_grados` y `rotacion_inicial_grados`.
   - Al cargar una partida, la cámara vuelve a la posición guardada: los cuatro valores deseados (elección del usuario, 2026-11-22; `partida/guardado`, regla 25; cambio admin 2026-12-03). Si alguno queda fuera de su rango, se recorta a él; los valores efectivos los calcula después la regla 5. Con los datos de presentación dañados se entra con la cámara por defecto, la de una partida nueva (`partida/guardado`, caso 13).
7. **Llevar la vista a un punto** (elección del usuario, 2026-11-22).
   - Es un servicio que usan otros sistemas: siguiente problema, avisos, y el botón «Ir a» de la ficha del colono y de la lista de colonos (`interfaz/capas-de-informacion/panel-del-colono.md`, reglas 3 y 14), que es la misma petición que la de un aviso: no sigue al colono ni cambia la selección del mundo.
   - La cámara vuela al punto conservando la rotación, la inclinación y la distancia deseadas. El vuelo es breve y su duración crece con el recorrido (F6).
   - **Con «Reducir movimiento» activo** (`partida/opciones-y-mods`, regla 12; cambio admin 2026-11-30) el salto es **directo**: la vista llega al destino en el mismo fotograma, sin deslizamiento y sin estado En vuelo. Vale para la petición de llevar la vista (avisos, «Ir a») y para el acercamiento de «seguir» (regla 8), que desde ese fotograma acompaña al colono. El pulso de llegada se mantiene, atenuado como fija la opción. La brújula (B) sigue su giro propio. Es opción del jugador: no entra en la simulación ni en el hash.
   - Si el jugador mueve la cámara durante el vuelo (desplazar, orbitar, rotar, inclinar o hacer zoom, con ratón o teclado), el vuelo se interrumpe donde está.
8. **Seguir** (elección del usuario, 2026-11-22).
   - Con un colono o un animal seleccionado que no es el que ya se sigue, la acción "seguir" (G) lleva la vista hasta él con un vuelo de F6 (conservando la rotación, la inclinación y la distancia deseadas; el destino se actualiza con su posición mientras dura) y, desde que llega, el pivote lo acompaña (revisión del 2026-11-22, tercera). Si mientras se sigue a uno se selecciona otro y se pulsa G, se pasa a seguir al nuevo, con el mismo vuelo (revisión del 2026-11-22).
   - La acción "dejar de seguir" (G, o el botón del indicador) es del contexto Cámara y actúa siempre que se esté siguiendo: sin nada seleccionado, con lo seguido aún seleccionado, con otra cosa que no es un colono ni un animal seleccionada o con una herramienta activa. Como "seguir" solo actúa con otro colono o animal, en esos casos G cae al nivel 2 (regla 15).
   - Mientras se sigue, también durante el vuelo hasta lo seguido, orbitar y hacer zoom actúan alrededor de lo seguido, sin usar el cursor (reglas 3 y 4), y no interrumpen el vuelo.
   - Desplazar la cámara (teclado o arrastre derecho), dejar de seguir, que llegue una petición de llevar la vista o que lo seguido desaparezca terminan el seguimiento.
   - Seleccionar otra cosa o "volver" sueltan la selección, pero no terminan el seguimiento: el indicador "Siguiendo a …" sigue a la vista.
   - Al seguir a un colono, el **modo adaptativo** (regla 21) frena el reloj mientras anda, para verlo a `n_adaptativo` veces lo real.
9. **Tiempo real.** La cámara se mueve igual en pausa y a cualquier velocidad de juego. No usa el tiempo de la simulación.
10. **Servicios para otros sistemas.**
    - El **punto del suelo bajo el cursor**, o "fuera del mapa" si el rayo no toca el mapa, toca el cielo o llega al suelo con un ángulo menor que `angulo_rasante_min_grados`.
    - La **proyección** de un punto del mundo a la pantalla. El imán de las herramientas de trazado la usa para medir en píxeles de pantalla (`interfaz/herramientas-de-trazado`, regla 11).
    - Los **metros por píxel** en un punto (F3), para el detalle a distancia y la legibilidad (requisitos visuales), y para que las herramientas de trazado no creen uniones desde demasiado lejos (`metros_por_pixel_max_trazado`, su regla 11).
    - (→ ADR: proyección.)

**B. Selección**

11. **Resaltado.** Sin herramienta activa, lo que se seleccionaría con un clic se resalta al pasar el cursor, con un contorno y no solo con color.
12. **Clic.**
    - Un clic izquierdo selecciona lo que hay bajo el cursor y abre su ficha. Qué muestra la ficha lo decide el sistema dueño. Un objeto se puede seleccionar si está a `radio_seleccion_min_px` o menos del cursor, aunque en pantalla mida menos.
    - Si hay varias cosas superpuestas, un clic más en el mismo punto (sin que el cursor se haya movido `umbral_arrastre_px` o más desde el primero) pasa a la siguiente, en este orden: colonos y animales, edificios, obras y encargos, caminos, plantas y, por último, el sitio (la ficha del terreno). Después del sitio vuelve al primero. Si el cursor se mueve, el recorrido empieza de nuevo.
    - Solo se selecciona una cosa a la vez; no hay selección por caja (elección del usuario, 2026-11-22; pilar 2, sin microgestión). Arrastrar con el botón izquierdo sin herramienta no hace nada.
13. **Soltar.** "Volver", o un clic fuera del mapa o en el cielo, suelta la selección y cierra la ficha.
14. **Con una herramienta activa**, el clic izquierdo es de la herramienta y el contexto Selección está apagado: la selección general no actúa y se suelta al activar la herramienta. Las herramientas tienen su propia selección (`interfaz/herramientas-de-trazado`, regla 15).

**C. Asignación de acciones**

15. **Contextos y niveles** (elección del usuario, 2026-11-22).
    - Cada acción pertenece a un contexto, y cada contexto a un nivel:

      | Nivel | Contextos |
      |---|---|
      | 1 | Global |
      | 2 | Cámara |
      | 3 | Selección (solo sin herramienta); Herramientas (común) y Terreno, o Herramientas (común) y Zonas (herramienta de zonas), o Herramientas (común) sola con la herramienta de caminos, de acequias o de edificios |
      | 4 | La subherramienta activa: Trazar, Editar, Sendero o Pasarela; nivelar, excavar, rellenar, plano inclinado, terraza o muro; Acequia, Compuerta, Pozo o Shaduf; Zona urbana, Zona de explotación, Subzona o Bosque de difuntos; Colocar (edificios) (extensión de trazado, regla 28) |
      | 5 | Panel de avisos con foco (lista o historial de `interfaz/avisos`; no modal); Lista de colonos con foco (`panel-del-colono.md`, regla 3; no modal) |
      | Exclusivo | Campo de texto; diálogo o panel modal; pantallas de partida (creación y final; `partida/inicio-y-fin/pantallas.md`) |

    - **Valor de una guía de alineación** (decisión del usuario, 2026-11-29, A4): al pulsar J en Trazar se abre un campo de texto propio y exclusivo (como «N: escribir altura»), de modo que las cifras no chocan con 1 2 3 4 5 de velocidad; Intro aplica y Esc revierte. Vale igual en la subherramienta Acequia (cambio admin 2026-12-03).
    - Los contextos activos a la vez forman un **perfil**, y los perfiles se declaran en `data/`: sin herramienta (Global, Cámara, Selección); herramienta de caminos (Global, Cámara, Herramientas, una subherramienta de caminos); herramienta de terreno (Global, Cámara, Herramientas, Terreno, una subherramienta de terreno); herramienta de acequias (Global, Cámara, Herramientas, una subherramienta de acequias); herramienta de zonas (Global, Cámara, Herramientas, Zonas, una subherramienta de zonas); herramienta de edificios (Global, Cámara, Herramientas, Colocar); campo de texto (solo él); pantallas de partida (solo ellas).
    - Con un campo de texto activo, solo actúan las teclas del campo (Intro, Esc, Tab). Esc no pasa a "volver". Un clic fuera del campo solo le quita el foco (aplica el valor si es válido) y no hace nada más.
    - Con un diálogo o un panel modal abierto (diálogos de las herramientas, ayuda de controles, menú de pausa y diálogos de `partida/guardado`), solo actúan los suyos: Intro acepta, Esc o clic derecho cierra o cancela, y un clic fuera no hace nada. La cámara no se mueve.
    - **Modales de guardado** (`partida/guardado`, reglas 8 y 23; cambio admin 2026-12-03). El diálogo «Guardar como…» y la lista de partidas son paneles modales con acciones propias, con nombre en `data/`. En «Guardar como…»: Intro = «Guardar», Esc = «Cancelar». En la lista de partidas: Intro o doble clic cargan la entrada seleccionada y Supr la borra (con su confirmación, en la que «Cancelar» tiene el foco); Esc la cierra.
    - **Pantallas de partida** (creación y final; `partida/inicio-y-fin/pantallas.md`, regla 10; cambio admin 2026-11-30). Son pantallas completas con contexto exclusivo propio, como un diálogo: no actúan los atajos globales de la partida (pausa, velocidad, capas, herramientas, avisos, F12) ni la cámara. Solo actúan Tab y Mayús+Tab (recorrer controles, con el foco siempre visible), Intro y Esc, que resuelve cada pantalla: en el campo de la semilla, Intro = «Crear» y Esc revierte el texto; fuera del campo, Esc = «Volver» (en el final, «Seguir observando»). Con una pantalla de partida abierta no hay pausa de tiempo que gestionar: el tiempo está Detenido (creación) o lo gobierna el final (inicio y fin).
    - **Lista de colonos con foco** (`panel-del-colono.md`, regla 3; cambio admin 2026-11-30). La lista toma el foco al abrirla con `lista_colonos_alternar` o con un clic en ella, y lo suelta con Esc, con un clic en el mundo o al plegarla. Mientras lo tiene, su contexto (nivel 5) está en el perfil y tapa con sus teclas a las de los niveles de debajo: ↑ ↓ recorren las filas, Intro muestra la ficha del colono de la fila (sin seleccionarlo en el mundo) y Esc devuelve el foco al mundo sin cerrar la lista. Las demás teclas siguen la búsqueda por niveles. No es modal: la cámara se mueve con el ratón y la simulación sigue. (decisión del usuario, 2026-11-30: solo un panel tiene el foco a la vez: al dárselo a la lista de colonos, el panel de avisos lo pierde, y al revés).
    - **Panel de avisos con foco** (decisión del usuario, 2026-11-26). El panel de avisos toma el foco al abrirlo con su tecla (º o Mayús+º) o al hacer clic en él, y lo suelta con Esc, con un clic en el mundo o al plegarlo. Mientras lo tiene, su contexto (nivel 5) está en el perfil y tapa con sus teclas (↑ ↓, Intro, Supr, Esc) a las de los niveles de debajo; las demás teclas siguen la búsqueda por niveles, así que Espacio, Tab o C funcionan igual. No es modal: la cámara se mueve con el ratón y la simulación sigue.
    - Si no, una entrada busca su acción del nivel de mayor número al de menor (del 5 al 1), y la primera que la tiene y puede actuar se la queda. Así una acción de un nivel superior **tapa** a la de uno inferior con la misma entrada.
    - Dentro de un nivel y un perfil, cada asignación es de una sola acción. Cuando un mismo gesto hace cosas distintas según lo que hay bajo el cursor, es una sola acción que decide por dentro (por ejemplo, "clic en Editar": seleccionar, o añadir un nodo sobre un tramo del camino ya seleccionado).
    - Una misma acción puede estar en varios contextos (por ejemplo, "volver"): cada uno resuelve su parte con su condición, y no cuenta como conflicto.
    - Una acción puede tener una **condición** (por ejemplo, "plano con problemas"). Si no se cumple, la búsqueda sigue hacia abajo. Así Tab lleva al siguiente problema del plano cuando lo hay y, si no, al siguiente aviso.
    - **"Volver"** (Esc o clic derecho). Con un diálogo o un panel modal abierto, lo cierra: es la acción del contexto exclusivo, no de la búsqueda por niveles. Si no, es una sola acción que cada nivel resuelve con su condición, del 4 al 1: primero la cadena de la herramienta (`interfaz/herramientas-de-trazado`, regla 2b), que es la que fija el orden entre soltar lo seleccionado, cancelar el gesto en curso, deshacer puntos y salir; y, en Global, suelta la selección y cierra la ficha. Sin nada de eso, abre el **menú de pausa**, la puerta en partida al menú de opciones (`partida/opciones-y-mods`, reglas 1 y 2: abrirlo pide Pausar al tiempo y cerrarlo no reanuda; cambio admin 2026-11-30). El menú de pausa en sí (sus entradas, su orden y lo que pasa al salir) se detalla en `partida/guardado`, reglas 1 y 18 (cambio admin 2026-12-03); con él abierto actúa como un panel modal (Esc lo cierra). Durante un arrastre, solo Esc puede cancelarlo: un clic derecho no hace nada, porque hay un solo gesto de ratón a la vez (tabla de gestos). Con una herramienta activa, el clic derecho tiene un alcance menor que Esc: cancela un gesto armado, suelta lo seleccionado y deshace el último punto del trazo en curso, pero nunca sale de la herramienta (`interfaz/herramientas-de-trazado`, regla 2b; cambio admin 2026-12-22, decisión del usuario que sustituye la del 2026-11-22, tercera revisión de herramientas).
    - **Identidad de una asignación:** la entrada (tecla, botón o rueda), los modificadores exactos (Ctrl y Mayús) y el gesto. R y Ctrl+R son asignaciones distintas; con Ctrl o Mayús pulsado, la rueda no hace zoom. Las teclas de movimiento (W A S D, flechas, Q E R F) ignoran los modificadores, para poder moverse mientras se ajusta algo, salvo cuando el perfil tiene una acción con esa tecla física y esos modificadores exactos: entonces la entrada es de esa acción, aunque su condición no se cumpla, y nunca cae al movimiento (por ejemplo, Ctrl+R en Terreno, o Ctrl+Z en AZERTY, que está en la tecla física de W) (revisión del 2026-11-22, tercera).
    - **Gestos** (revisión del 2026-11-22):

      | Gesto | Cuándo ocurre |
      |---|---|
      | Pulsar | Al bajar la tecla, sin repetición |
      | Mantener | Estado mientras la tecla está pulsada; termina al soltarla o al perder el foco la ventana |
      | Clic | Al soltar el botón, si desde la pulsación el cursor nunca se movió `umbral_arrastre_px` o más |
      | Arrastre | Desde que el cursor llega a `umbral_arrastre_px`; empieza en el punto de la pulsación y ya no vuelve a ser clic |
      | Doble clic | Segunda pulsación antes de `intervalo_doble_clic_s` y a menos de `umbral_arrastre_px` de la primera; el primer clic ya actuó como clic |
      | Rueda | Cada paso, también fraccionario |

      Los modificadores se leen al pulsar. Si el perfil no tiene acción que pueda actuar (con su condición cumplida) para un doble clic, cuenta como un clic más. Con una herramienta activa, si no la tiene para un arrastre del botón izquierdo (la condición se evalúa al pulsar), al soltar cuenta como un clic en el punto de la pulsación. Sin herramienta, un arrastre izquierdo no hace nada (regla 12; revisión del 2026-11-22, tercera). Un gesto de ratón a la vez: un botón nuevo durante un arrastre no hace nada; la rueda y el teclado sí actúan.
    - **Alt** no es un modificador: mantenerlo (suspender el imán) es un estado, y los clics actúan igual con él pulsado.
16. **Asignación por defecto en `data/`.** Se valida al arrancar:
    - cada acción tiene al menos una asignación o un botón en pantalla;
    - en un mismo perfil no hay dos acciones del mismo nivel con la misma asignación. Que una acción tape a otra de un nivel inferior está permitido (regla 15).

    Si la asignación base falla, el juego no arranca y dice qué acción y qué asignación fallan. Si falla la de un mod, sus acciones en conflicto se quedan sin tecla, el juego lo avisa al arrancar y lo anota en el registro de mods (elección del usuario, 2026-11-22). Una acción de un mod tampoco puede tapar una tecla de la base en otro nivel: se queda sin tecla y se avisa igual (revisión del 2026-11-22). Entre dos mods en conflicto, los dos se quedan sin esa tecla. Un mod declara el contexto de cada acción dentro de los perfiles existentes.
17. **Sin reasignación en el MVP** (elección del usuario, 2026-11-22). El jugador usa la asignación por defecto. La reasignación llegará con `partida/opciones-y-mods`. Las acciones se resuelven por su nombre en cada entrada, así que un cambio de asignación actuaría desde la entrada siguiente.
18. **Alternativas a mantener pulsado y a arrastrar** (accesibilidad; `interfaz/herramientas-de-trazado`, reglas 2 y 2c): el primer clic arma el gesto y el segundo lo termina (trazo libre, rectángulo); para mover un nodo, M lo arma y un clic lo deja. Orbitar y desplazar tienen teclas propias. Suspender el imán (mantener) tiene la alternativa de alternar el imán.
19. **Asignación por defecto propuesta.** La tabla completa va en Parámetros (→ `data/`). Resumen:

    | Contexto (nivel) | Teclas |
    |---|---|
    | Global (1) | Espacio: pausar o reanudar (alterna sobre el estado pedido de `partida/tiempo`: dos pulsaciones antes de que la pausa haga efecto se anulan; actúa al pulsar, sin repetición de tecla) · 1 2 3 4 5: velocidades, de la más lenta a la más rápida, una tecla por valor de `velocidades` (0,1x, 0,25x, 1x, 5x, 50x; cambio admin 2026-11-30; `[PREGUNTA: aplicada la recomendada: teclas 1 a 5 en el orden de la lista, así 3 es 1x; alternativa: conservar 1 2 3 para 1x, 5x y 50x y dar otras teclas a las lentas]`) (las define `partida/tiempo`; actúan sobre el estado pedido y cambian la velocidad elegida al aceptarse, salvo en Detenido y durante la guarda; en pausa reanudan a esa velocidad; corriendo, pausar y cambiar de velocidad hacen efecto al terminar el paso en curso o, con pasos pendientes, en el fotograma de la acción: `partida/tiempo`, Estados, «Acciones con atraso»; tras una pausa automática, durante la guarda de `partida/tiempo`, regla 9, que se alarga si el paso se publica con atraso, ninguna acción de teclado que reanude actúa: ni Espacio, ni 1 2 3, ni la activación por teclado de un botón de pausa o de velocidad; solo reanuda un clic de puntero. Las demás teclas funcionan) · C: herramienta de caminos · T: herramienta de terreno · L: capas (abrir o plegar el selector de capas) · `capa_alternar_<capa>` (una por capa del catálogo), `capa_vista_siguiente`, `capa_vista_anterior` y `capa_ninguna` (regla 5 de `interfaz/capas-de-informacion`; cada una con su botón en el selector, regla 16; (decisión del usuario, 2026-11-30: sus teclas por defecto se fijan en `data/` al diseñar la tabla de Parámetros, sin tapar ninguna de esta tabla; hasta entonces actúan por el botón del selector y por L)) · `lista_colonos_alternar`: abrir o cerrar la lista de colonos (con foco al abrirla; `panel-del-colono.md`, regla 3) · «Atrás» y «Adelante» del historial de fichas de colono (condición: ficha de colono abierta e historial no vacío en esa dirección; `panel-del-colono.md`, regla 14) · `elegir_herramienta_<acequias|zonas|edificios>` (extensión de trazado, regla 28; una por herramienta, con su botón) ((decisión del usuario, 2026-11-30: las teclas por defecto de `lista_colonos_alternar`, «Atrás», «Adelante» y de las tres herramientas nuevas se fijan en `data/` al diseñar la tabla de Parámetros, sin tapar ninguna de esta tabla; hasta entonces actúan por su botón en pantalla)) · Tab y Mayús+Tab: llevar la vista al siguiente aviso de la colonia · º: abrir o plegar la lista de avisos · Mayús+º: abrir o cerrar el historial de avisos (`interfaz/avisos`, regla 17 y acciones con nombre; decisión del usuario, 2026-11-26) · Ctrl+Tab: llevar la vista al aviso que causó la pausa automática (si fueron varios, los recorre solo a ellos; `partida/tiempo`, requisitos de interfaz; `interfaz/avisos`) · B: norte arriba · F12: ayuda de controles · Ctrl+S: `guardar_rapido` (guardar; `partida/guardado`, regla 7; condición: hay una partida en la que se puede guardar; cambio admin 2026-12-03) · Esc o clic derecho: volver (soltar la selección y cerrar la ficha) |
    | Cámara (2) | W A S D o flechas: desplazar · arrastre derecho: desplazar · Q E: rotar · R F: inclinar · arrastre central: orbitar · rueda, + − (y las del teclado numérico): zoom · G (siguiendo): dejar de seguir · Mayús+G (siguiendo a un colono): alternar el ritmo adaptativo (regla 21) |
    | Selección (3) | clic: seleccionar y recorrer lo superpuesto · G (colono o animal seleccionado que no es el seguido): seguir · Supr, una sola acción con dos ramas según lo seleccionado: encargo o camino sin terminar ya aplicado, abrir el diálogo de cancelarlo; plano en cola, retirar su orden sin diálogo (`interfaz/herramientas-de-trazado`, regla 8) · Mayús+clic: consultar el sitio bajo el cursor (abre su ficha sin pasar por el recorrido de la regla 12) |
    | Herramientas, común (3) | clic (subherramienta de dibujo): colocar punto · doble clic: terminar trazo (el segundo clic del doble clic no coloca otro punto) · Intro o Ctrl+Intro: confirmar (también un segundo clic, no doble, sobre el último punto colocado; `interfaz/herramientas-de-trazado`, regla 4; cambio admin 2026-12-22) · Ctrl+Supr: descartar · Ctrl+Z / Ctrl+Y: deshacer / rehacer paso · Ctrl+Mayús+Z: sobre el último plano confirmado con la herramienta activa, retirarlo si está en cola (sin diálogo) o cancelarlo si ya se aplicó y no ha empezado (con diálogo); si ha empezado, no actúa · F1–F6: elegir la subherramienta n de la herramienta activa (también las de acequias, zonas y edificios: F1 Acequia, F2 Compuerta, F3 Pozo, F4 Shaduf; F1 Zona urbana, F2 Zona de explotación, F3 Subzona, F4 Bosque de difuntos; F1 Colocar) · Con la herramienta de acequias, en Herramientas: pendiente (escribir con N, subir y bajar un paso con AvPág RePág) y solera de un punto (escribir, cuentagotas P), con las condiciones de la regla 28 de la extensión · P: cuentagotas (Mayús+P: superficie del agua) · N: escribir altura · AvPág RePág: subir y bajar un paso · Ctrl+rueda o Ctrl+AvPág/RePág: ancho · Tab (plano con problemas o avisos): siguiente problema y, si no hay, siguiente aviso del plano · Esc: volver (regla 2b de herramientas) · clic derecho: volver sin salir (cancela el gesto armado, suelta lo seleccionado y deshace el último punto del trazo en curso) |
    | Terreno (3) | Ctrl+R: respetar caminos · Ins: colocar acopio · O: forma · U: borde · Ctrl+clic (encargo o muro terminado bajo el cursor): seleccionarlo y abrir su ficha (la del muro ofrece «demoler muro») |
    | Trazar (4) | M: modo en planta · X: curva de tres puntos · H: modo en alzado · Mayús+rueda o Mayús+AvPág/RePág: límite de pendiente · I: alternar imán · Alt (mantener): suspender imán · Z: guía paralela (alterna) · Y: guía perpendicular (alterna) · K: bloquear o soltar la guía (ángulo o distancia) · J: escribir el valor de la guía (abre un campo de texto propio, exclusivo) · Mayús (mantener): guía de ángulo por pasos (decisión del usuario, 2026-11-29, A4 de `interfaz/herramientas-de-trazado`; Z, Y y Mayús no chocan con Ctrl+Z / Ctrl+Y, que llevan Ctrl; Mayús+rueda sigue siendo el límite de pendiente) · Ctrl+clic (nodo del plano o construido bajo el cursor): seleccionar nodo · arrastre izquierdo, o clic y clic (en modo libre): trazo libre · clic (gesto armado): completarlo · Esc o clic derecho: volver (primero suelta la guía y el bloqueo; después cancela el gesto armado y suelta lo seleccionado; el resto, en Herramientas) |
    | Editar (4) | clic: clic en Editar (selecciona, por orden: nodo, segmento del camino seleccionado, otro camino o pasarela; en vacío, suelta) · Ctrl+clic (tramo del camino seleccionado): añadir nodo · arrastre desde un nodo, o M y clic: mover nodo (soltarlo sobre otro nodo suelto lo reúne) · Supr: borrar nodo (sobre un nodo de un plano en cola no borra el nodo: retira el plano entero, sin diálogo; `interfaz/herramientas-de-trazado`, regla 8) · Mayús+Supr: borrar segmento · K: dividir · V: cambiar el tipo del tramo seleccionado (camino o pasarela) · J: reunir con… (nodo suelto seleccionado; el clic siguiente sobre otro nodo suelto lo elige) · clic (gesto armado): completarlo · Esc o clic derecho: volver (cancelar el gesto armado, soltar lo seleccionado) |
    | Zonas (3) | Forma (rectángulo, polígono): acción con condición «sin trazo en curso»; en la herramienta de edificios solo rectángulo y sin acción (extensión de trazado, regla 28) |
    | Acequia (4) | clic: colocar punto de acequia · doble clic: terminar trazo · Intro: confirmar (contexto Herramientas) · M: modo en planta (recto, libre, curva) · X: curva de tres puntos · arrastre izquierdo, o clic y clic (en modo libre): trazo libre · clic (gesto armado): completarlo · I: alternar imán · Alt (mantener): suspender imán · Z: guía paralela (alterna) · Y: guía perpendicular (alterna) · K: bloquear o soltar la guía (ángulo o distancia) · J: escribir el valor de la guía (abre un campo de texto propio, exclusivo) · Mayús (mantener): guía de ángulo por pasos · a nivel (poner o quitar; condición: hay un trazo de acequia en curso o seleccionado; con su botón en pantalla, sin tecla por ahora; decisión del usuario, 2026-12-31) · pared (poner o quitar; con su botón en pantalla, sin tecla por ahora; decisión del usuario, 2026-12-31) · tipo de acequia (tierra, piedra, o los de `data/`) · Esc o clic derecho: volver (primero suelta la guía y el bloqueo; después cancela el gesto armado y suelta lo seleccionado). Mismas teclas y condiciones que en Trazar (extensión de trazado, reglas 28 y 30; decisión del usuario, 2026-12-03); sin modo en alzado ni límite de pendiente: la pendiente de la acequia es la de Herramientas (3) |
    | Compuerta, Pozo, Shaduf (4) | clic: colocar compuerta · colocar pozo · colocar toma y descarga del shaduf (dos clics armados: el primero arma el segundo) · clic (gesto armado): completarlo · Esc o clic derecho: volver |
    | Zona urbana, Zona de explotación, Subzona, Bosque de difuntos (4) | clic (forma polígono): colocar punto de polígono · arrastre izquierdo, o clic y clic (forma rectángulo): rectángulo · clic (gesto armado): completarlo · Esc o clic derecho: volver |
    | Subherramientas de terreno (4) | arrastre izquierdo, o clic y clic (forma rectángulo): rectángulo · clic (gesto armado): completarlo · Esc o clic derecho: volver (cancelar el gesto armado, soltar lo seleccionado) |
    | Sendero (4) | clic: marcar punto de sendero |
    | Pasarela (4) | clic: marcar un extremo (el primero arma el segundo) · I: alternar imán · Alt (mantener): suspender imán · clic (gesto armado): completarlo · Esc o clic derecho: volver (cancelar el gesto armado, soltar lo seleccionado) |
    | Panel de avisos con foco (5) | ↑ ↓: seleccionar la entrada anterior o siguiente · ← →: moverse entre los botones de la entrada seleccionada (`interfaz/avisos`, decisión 4a; decisión del usuario, 2026-11-26) · Intro: visitar la entrada seleccionada · Supr: descartarla; en el historial, devolver el aviso a la lista si se puede (`interfaz/avisos`, reglas 18 y 20; decisión 4a de la tercera revisión de avisos) · Esc: devolver el foco al mundo sin cerrar el panel |
    | Lista de colonos con foco (5) | ↑ ↓: recorrer las filas · Intro: mostrar la ficha del colono de la fila (sin seleccionarlo en el mundo) · Esc: devolver el foco al mundo sin cerrar la lista (`panel-del-colono.md`, regla 3; cambio admin 2026-11-30) |
    | Campo de texto (exclusivo) | Intro: aplicar · Esc: revertir · Tab: siguiente campo |
    | «Guardar como…» (exclusivo) | Intro: «Guardar» · Esc: «Cancelar» (`partida/guardado`, regla 8) |
    | Lista de partidas (exclusivo) | Intro o doble clic: cargar · Supr: borrar · Esc: cerrar (`partida/guardado`, regla 23) |
    | Pantallas de partida (exclusivo) | Tab y Mayús+Tab: recorrer controles · Intro: «Crear» en el campo de la semilla (o activar el control con foco) · Esc: revertir el texto (en el campo) o «Volver» (fuera del campo; en el final, «Seguir observando») (`partida/inicio-y-fin/pantallas.md`, regla 10) |

    "Elegir la subherramienta n" es una sola acción con un número: con la herramienta de caminos, F1 es Trazar, F2 Editar, F3 Sendero, F4 Pasarela; con la de terreno, F1 es nivelar.
20. **Distribuciones de teclado** (elección del usuario, 2026-11-22).
    - Las teclas de movimiento (W A S D, Q E R F) se asignan por su posición física, para que caigan en el mismo sitio en QWERTY, AZERTY u otras.
    - Las demás letras (C, T, L, G, I, P, N, M, X, H, K, O, U, V, B, J y las combinaciones con Ctrl, entre ellas Ctrl+S) se asignan por su letra, para que el nombre se pueda recordar: Ctrl+Z es Z en cualquier distribución.
    - Los dígitos, + y −, las teclas F, Intro, Supr, Ins, Tab, AvPág y RePág, y º (la tecla de debajo de Esc) se asignan por su posición física, sin contar el Mayús que algunas distribuciones necesitan para escribirlas.
    - El MVP garantiza QWERTY, AZERTY y QWERTZ: la validación de arranque comprueba que en ellas no coinciden, en la misma tecla física y con los mismos modificadores, una asignación por posición y otra por letra (W y Ctrl+Z no coinciden: la regla 15 resuelve cuál actúa). Las tablas de esas tres distribuciones (tecla física → letra) van en `data/` (revisión del 2026-11-22, tercera). Otras distribuciones (Dvorak, Colemak) funcionan sin garantía; si coinciden, gana la asignada por posición (revisión del 2026-11-22).
    - La ayuda de controles y las indicaciones de los controles muestran el nombre de la tecla en la distribución del jugador.
21. **Modo adaptativo al seguir a un colono** (decisión del usuario, 2026-11-30, tiempo observable; opción C de `partida/tiempo`, regla 4). Con el día de 600 s, a 1x un colono andando se ve a ~216 m/s; el modo adaptativo frena el reloj mientras el colono seguido anda, para verlo a `n_adaptativo` veces lo real, y vuelve a la velocidad elegida cuando se para.
    - **Cuándo actúa.** Solo con el modo activado, en estado Siguiendo (con el vuelo ya terminado: regla 8), con el seguido un **colono** (no un animal) y con el juego Corriendo. Al empezar el seguimiento el modo está activado si `modo_adaptativo_por_defecto` es sí (`[PREGUNTA: aplicada la recomendada: activado por defecto, porque es lo que pidió el usuario al seguir a un colono; se desactiva con Mayús+G o con el interruptor del indicador]`). El estado del modo se recuerda entre seguimientos de la misma partida y no se guarda en la simulación.
    - **Qué hace.** Mientras el colono seguido **anda** (estado de movimiento que lee de la simulación, sin escribirla), la **velocidad efectiva de presentación** pasa a ser la menor entre la elegida y la que da `n_adaptativo` segundos de mundo por segundo real (F8). Con N = 4, el colono se ve a 6 m/s (4 × 1,5 m/s) en vez de 216 m/s a 1x. Cuando el colono se para (trabaja, come, duerme, espera, llega), la velocidad vuelve a la elegida. Los cambios se suavizan durante `transicion_adaptativo_s` reales, para que la luz y la cámara no den un tirón.
    - **Qué no hace.** No cambia la velocidad **elegida**: los botones y las teclas 1 a 5 siguen marcando la elegida, y el indicador de tiempo muestra además la velocidad en curso («Adaptativo ×4» mientras frena). No usa un número de pasos distinto ni escribe en la simulación: solo cambia cuántos pasos se hacen por segundo real, como las franjas de `partida/tiempo` (regla 6), así que **el resultado no cambia** con el modo activado o no (la misma garantía de su regla 10). Pausar sigue pausando; la pausa automática, su guarda y el atraso no cambian.
    - **Cómo se activa y se ve.** Mayús+G, o el interruptor «Ritmo adaptativo» del indicador de «Siguiendo» (requisitos de interfaz), lo alternan; la acción es del contexto Cámara y actúa solo siguiendo (como «dejar de seguir», no choca con G: la identidad lleva el modificador). Mientras frena, el indicador de «Siguiendo» muestra «Ritmo adaptativo ×N», y el reloj de la interfaz sigue la hora real de mundo. El tiempo de las otras partes de la interfaz (avisos, pausa automática) no cambia.
    - **Atraso y velocidad real.** Mientras frena, la velocidad efectiva que usa `partida/tiempo` (Estados, Definiciones; regla 11) es la adaptativa: el indicador de velocidad real compara con ella.
    - **Límite técnico.** La latencia acotada de `partida/tiempo` (regla 11) ya no se exige en este modo (ADR-0002 D9, decisión del usuario, propagada el 2026-12-01): `paso_mundo_s` = 60 s y, con N = 4, un paso dura 15 s reales, un **tramo largo** (excepción de `partida/tiempo`, regla 11). Pausar hace efecto en el fotograma de la acción y congela la interpolación; entrar y salir del modo reescala la fracción restante del tramo con la d de la velocidad nueva. El modo adaptativo deja de exigir `n_adaptativo` × `paso_real_max_s` ≥ `paso_mundo_s` y ya no se desactiva por esa validación.

### Estados y transiciones

**Cámara**

| Estado | Pasa a | Cuándo |
|---|---|---|
| Libre | Arrastrando | Empieza un arrastre con el botón derecho o el central (regla 2, umbral) |
| Arrastrando | Libre | Se suelta el botón, o la ventana pierde el foco |
| Libre | Siguiendo | "Seguir", con un colono o un animal seleccionado: la vista vuela hasta él (F6) y, desde que llega, lo acompaña |
| En vuelo | Siguiendo | "Seguir": el vuelo cambia de destino a lo seguido, desde donde está |
| Siguiendo | Orbitando lo seguido | Empieza un arrastre con el botón central |
| Orbitando lo seguido | Siguiendo | Se suelta el botón, o la ventana pierde el foco |
| Siguiendo | Arrastrando | Empieza un arrastre con el botón derecho (termina el seguimiento) |
| Siguiendo | Libre | Desplazar con el teclado, "dejar de seguir", o lo seguido desaparece |
| Siguiendo | Siguiendo | "Seguir" con otro colono o animal seleccionado: pasa a seguir al nuevo, con un vuelo hasta él |
| Siguiendo (modo adaptativo activo) | Siguiendo, frenando | El colono seguido empieza a andar con el juego Corriendo: la velocidad efectiva baja a la adaptativa (regla 21) |
| Siguiendo, frenando | Siguiendo (modo adaptativo activo) | El colono se para, se alterna el modo, se pausa, se deja de seguir o se sigue a un animal: vuelve la velocidad elegida |
| Orbitando lo seguido | Libre | Lo seguido desaparece (termina también la órbita) |
| Orbitando lo seguido | Orbitando lo seguido | Llega una petición de llevar la vista: se ignora mientras dura el arrastre |
| Libre o Siguiendo | En vuelo | Otro sistema pide llevar la vista a un punto (termina el seguimiento) |
| En vuelo | En vuelo | Llega otra petición: el vuelo cambia de destino desde donde está |
| En vuelo | Libre | Termina el vuelo |
| En vuelo | Libre o Arrastrando | El jugador mueve la cámara: el vuelo se interrumpe donde está |
| Arrastrando | Arrastrando | Llega una petición de llevar la vista: se ignora mientras dura el arrastre |

Hacer zoom y rotar o inclinar con el teclado no cambian el estado. La corrección de la regla 5 actúa en cualquier estado. El giro de la brújula (B) no es un vuelo de la regla 7: no cambia el estado (requisitos de interfaz).

**Selección:** nada seleccionado → seleccionado con un clic sobre algo; seleccionado → lo siguiente superpuesto, con otro clic en el mismo punto (después del sitio, el primero); seleccionado → nada seleccionado, con "volver", con un clic fuera del mapa o en el cielo, al desaparecer lo seleccionado o al activar una herramienta.

### Interacción con otros sistemas

| Sistema | Entra a cámara y controles | Sale de cámara y controles | Dueño |
|---|---|---|---|
| mundo/generacion-del-mapa | Tamaño del mapa, punto de inicio, altura del terreno | — | Generación |
| agua/hidrologia | Cota y profundidad del agua (pivote, altura mínima) | — | Hidrología |
| interfaz/herramientas-de-trazado | Su lista de acciones con nombre y sus condiciones; peticiones de llevar la vista | Teclas de cada acción; punto bajo el cursor, proyección a pantalla y metros por píxel | Herramientas: las acciones. Cámara y controles: la asignación |
| interfaz/avisos, interfaz/capas-de-informacion | Peticiones de llevar la vista; sus acciones | Teclas de sus acciones | Ellos: las acciones. Aquí: la asignación |
| partida/tiempo | Sus acciones (pausa, velocidades); la velocidad elegida y el estado Corriendo | Teclas de esas acciones; la velocidad efectiva de presentación del modo adaptativo (regla 21, F8), que tiempo aplica solo a cuántos pasos se hacen por segundo real | Tiempo |
| colonos/transporte | Si el colono seguido anda y su velocidad de andar (lectura) | — | Transporte |
| Sistemas con ficha (colonos, vegetación, caminos, terraformación, obras…) | Qué objeto hay en un punto y su ficha | El objeto seleccionado | Cada sistema: su ficha |
| partida/guardado | Posición guardada; detalle del menú de pausa y de sus modales | Valores deseados de la cámara; Esc, contextos exclusivos y `guardar_rapido` | Guardado: el menú de pausa y qué hacen sus acciones. Aquí: qué se guarda de la cámara y la asignación |
| partida/opciones-y-mods | «Reducir movimiento» (regla 12: saltos directos, regla 7); el menú de opciones, al que da paso el menú de pausa (reglas 1 y 2); (futuro) reasignación, sensibilidad, inversión de ejes, desplazamiento por el borde; acciones de los mods | Avisos de conflicto de los mods; la orden de abrir el menú de pausa (Esc sin nada que soltar) | Opciones |
| interfaz/capas-de-informacion (panel del colono y lista) | Sus acciones con nombre (`lista_colonos_alternar`, «Atrás», «Adelante»), su contexto con foco y la petición de llevar la vista desde «Ir a» | Teclas de sus acciones | Ellos: las acciones. Aquí: la asignación |
| partida/inicio-y-fin (pantallas) | Su contexto exclusivo de pantallas de partida | Su asignación (Tab, Intro, Esc) | Pantallas: el comportamiento. Aquí: el contexto |

Nada de esto cambia el estado de la simulación. Seleccionar y mover la cámara no son comandos.

## Fórmulas

Valores iniciales propuestos para un mapa de 4 km; se ajustan con playtest.

### F1. Velocidad de desplazamiento con el teclado

La fórmula v_desplazamiento se define como:

`v_desplazamiento = factor_desplazamiento_s × distancia_efectiva`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| factor_desplazamiento_s | float | 0,2–2 | 1/s | data/ | Fracción de la distancia que se recorre por segundo |
| distancia_efectiva | float | `distancia_min_m`–`distancia_max_m` | m | calculado | Distancia actual de la cámara al pivote (regla 5) |

**Rango de salida:** con 0,5 y una distancia entre 5 y 6369 m, de 2,5 m/s (paso de un colono) a unos 3185 m/s (el valle de 4 km se cruza en 1,3 s). Nunca vale 0, porque `distancia_min_m` es mayor que 0 y la corrección nunca baja de ella.
**Ejemplo:** a 200 m del pivote, 100 m/s.

### F2. Paso de zoom

La fórmula distancia_deseada' se define como:

`distancia_deseada' = clamp(distancia_efectiva × factor_zoom^(−pasos), distancia_min_m, distancia_max_m)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| factor_zoom | float | 1,05–2 | — | data/ | Proporción por paso de rueda o pulsación |
| pasos | float | — | pasos | calculado | Positivo al acercar y negativo al alejar; fraccionario con ruedas de alta resolución. Se acumulan los de un fotograma |
| distancia_min_m | float | ver Parámetros | m | data/ | Límite inferior de la distancia |
| distancia_max_m | float | ver F4 | m | calculado | Límite superior de la distancia |

**Rango de salida:** de `distancia_min_m` a `distancia_max_m`. Con 1,25, ir de 5 a 6369 m son 33 pasos de rueda (el último, recortado). El valor 1 dejaría el zoom sin efecto; por eso el mínimo del rango es 1,05. Tras un recorte el zoom no es reversible (6 → 5 → 6,25), y es aceptable.
**Ejemplo:** a 100 m, un paso hacia dentro deja la cámara a 80 m y uno hacia fuera a 125 m.

### F3. Metros por píxel en un punto

La fórmula m_px se define como:

`m_px = 2 × z_punto × tan(campo_vision_grados / 2) / alto_vista_px`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| z_punto | float | > 0 | m | calculado | Profundidad del punto: su distancia a la cámara medida a lo largo de la dirección de la vista |
| campo_vision_grados | float | 30–90 | ° | data/ | Campo de visión vertical de la cámara |
| alto_vista_px | int | > 0 | px | calculado | Alto de la vista del mundo en píxeles lógicos (escala de la interfaz) |

Es geometría de una cámara en perspectiva (constante universal). Da la escala perpendicular a la vista; sobre un suelo inclinado respecto a la vista, un píxel cubre más metros en profundidad. Por eso el imán de las herramientas mide en la pantalla con la proyección (regla 10) y no con F3. Sin punto bajo el cursor, F3 no se calcula.
**Rango de salida:** > 0. Con 50° y 1080 px: a 10 m, 0,0086 m/px; a 2000 m, 1,73 m/px; con 30°, 0,0496 m/px a 100 m; con 90°, 0,185 m/px a 100 m.
**Ejemplo:** a 100 m, 0,086 m/px.

### F4. Distancia máxima

La fórmula distancia_max_m se define como:

`distancia_max_m = min(distancia_max_tope_m, margen_vista_completa × tamano_mapa_m × √2 / (2 × tan(campo_vision_min_grados / 2)))`

Si el segundo término pasa del tope, manda el tope y el valle entero no cabe en la vista cenital: se ve hasta donde llega el tope (elección del usuario, 2026-11-22, tercera revisión). Con los valores iniciales pasa con el mapa de 8 km y un campo de visión mínimo por debajo de unos 43° (por ejemplo, 30° en 16:9, o 50° en una ventana vertical 9:16).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| margen_vista_completa | float | 1–1,2 | — | data/ | Holgura para ver el borde del mapa alrededor del valle |
| tamano_mapa_m | float | 4000–8000 | m | data/ (generación) | Lado del mapa |
| campo_vision_min_grados | float | > 0 | ° | calculado | El menor de los campos de visión vertical y horizontal de la vista (con una ventana estrecha, el horizontal) |
| distancia_max_tope_m | float | ver Parámetros | m | data/ | Tope absoluto, para ventanas estrechas o campos de visión pequeños |

`√2` es la diagonal del cuadrado (constante universal): así el valle entero cabe en la vista cenital con cualquier rotación (elección del usuario, 2026-11-22). Al cambiar el tamaño de la ventana, el recorte actúa sobre la distancia efectiva; la deseada y la guardada no cambian.
**Rango de salida:** de unos 2828 m (90°, margen 1 y 4 km) a `distancia_max_tope_m`. Con 50° en vertical, 16:9 y margen 1,05: 6369 m para 4 km y 12 738 m para 8 km. Con 30°: 11 084 m para 4 km y 22 168 m para 8 km, que el tope deja en 15 000 m; con 90°, 2970 m. Con 30° y una ventana vertical 9:16, unos 19 700 m: lo recorta el tope. El coste de render a esa distancia es del spike R-06; lo que se dibuja llega hasta `distancia_vision_m`, y lo que queda más lejos se pierde en la niebla.
**Ejemplo:** mapa de 4000 m, 50°, 1,05: 6369 m.

### F5. Inclinación efectiva mínima sobre suelo llano

La fórmula se define como:

`inclinacion_efectiva_min = max(inclinacion_min_grados, asen(min(1, altura_min_sobre_suelo_m / distancia_efectiva)))`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| inclinacion_min_grados | float | 0–30 | ° | data/ | Inclinación deseada mínima |
| altura_min_sobre_suelo_m | float | 0,5–5 | m | data/ | Altura mínima de la cámara sobre el suelo |
| distancia_efectiva | float | ≥ `distancia_min_m` | m | calculado | Distancia actual al pivote |

Es el caso de suelo llano; con relieve, agua u oclusión la regla 5 sube la inclinación hasta cumplir los límites, y F5 es su mínimo.
**Rango de salida:** de `inclinacion_min_grados` a 90°. Con los valores iniciales: a 5 m, 17,5°; a partir de 17,2 m, 5°.
**Ejemplo:** a 10 m, 8,6°.

### F6. Duración del vuelo

La fórmula t_vuelo se define como:

`t_vuelo = duracion_vuelo_min_s + (duracion_vuelo_max_s − duracion_vuelo_min_s) × min(1, recorrido / distancia_vuelo_ref_m)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| duracion_vuelo_min_s, duracion_vuelo_max_s | float | 0,1–2 | s | data/ | Duraciones de un vuelo corto y de uno largo |
| recorrido | float | ≥ 0 | m | calculado | Distancia horizontal del pivote al destino |
| distancia_vuelo_ref_m | float | 500–8000 | m | data/ | Recorrido a partir del cual el vuelo dura lo máximo |

**Rango de salida:** de 0,3 s a 1,0 s. Un recorrido de 0 m dura `duracion_vuelo_min_s`.
**Ejemplo:** 1000 m con 0,3, 1,0 y 2000 m: 0,65 s.

### F7. Inclinación mínima a distancia

La fórmula se define como:

`inclinacion_min_distancia = inclinacion_min_grados + (inclinacion_min_lejos_grados − inclinacion_min_grados) × clamp((distancia_efectiva − distancia_inclinacion_ref_m) / (distancia_inclinacion_lejos_m − distancia_inclinacion_ref_m), 0, 1)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| inclinacion_min_lejos_grados | float | ≥ `inclinacion_min_grados`; ≤ 90 | ° | data/ | Inclinación mínima a `distancia_inclinacion_lejos_m` y más lejos |
| distancia_inclinacion_ref_m | float | < `distancia_inclinacion_lejos_m` | m | data/ | Distancia a partir de la cual la inclinación mínima empieza a crecer |
| distancia_inclinacion_lejos_m | float | > `distancia_inclinacion_ref_m` | m | data/ | Distancia a la que la inclinación mínima llega a `inclinacion_min_lejos_grados` |
| distancia_efectiva | float | ≥ `distancia_min_m` | m | calculado | Distancia actual al pivote |

Las dos distancias son parámetros propios y no dependen de F4, así que cambiar la ventana o el campo de visión no mueve la curva (revisión del 2026-11-22, tercera). Si `distancia_max_m` queda por debajo de `distancia_inclinacion_lejos_m`, la inclinación mínima no llega a `inclinacion_min_lejos_grados`, y es aceptable. F7 es un límite suave (regla 5): la inclinación efectiva se acerca a su valor en `tiempo_suavizado_s`.
**Rango de salida:** de `inclinacion_min_grados` a `inclinacion_min_lejos_grados`. Lejos, la vista no puede quedar casi horizontal: se ve el valle y no solo el horizonte, y el coste de render queda acotado (revisión del 2026-11-22). Valores provisionales hasta el spike R-06.
**Ejemplo:** con 5°, 30°, 1000 m y 6000 m: a 1000 m, 5°; a 3500 m, 17,5°; a 6000 m y más, 30°. Un paso de zoom de 3000 a 3750 m mueve el objetivo de 15° a 18,75°, y la inclinación efectiva lo alcanza suavemente.

Rotar e inclinar con el teclado y orbitar arrastrando son velocidades simples (grados por segundo o por píxel): van como parámetros, sin fórmula propia.

### F8. Ritmo adaptativo de presentación
`ritmo_adaptativo = n_adaptativo` (segundos de mundo por segundo real), y la velocidad efectiva mientras frena es `min(ritmo_elegido, ritmo_adaptativo)`, donde `ritmo_elegido` son los segundos de mundo por segundo real de la velocidad elegida (`86.400 × v / duracion_dia_real_s`, o su valor por franja a 1x: `3.600 / seg_por_hora`, F1 de `partida/tiempo`). El colono andando a `velocidad_andar` (1,5 m/s de mundo, de `colonos/transporte`) se ve a `n_adaptativo × velocidad_andar` m/s reales, porque cada segundo real avanzan `n_adaptativo` s de mundo.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| n_adaptativo | float | 1–20 | s de mundo por s real | data/ | Cuántas veces lo real se ve al colono andando |
| velocidad_andar | float | > 0 | m/s de mundo | data/ (transporte) | Velocidad de andar del colono |
| duracion_dia_real_s | float | 60–900 | s reales | data/ (`partida/tiempo`) | Día entero a 1x |

**Rango de salida:** de 1 a 20 s de mundo por s real; como velocidad, `n_adaptativo` × `duracion_dia_real_s` / 86.400 veces 1x (0,0278x con N = 4 y 600 s).

**Ejemplo (N = 4, día de 600 s, 1,5 m/s):** el colono se ve a 6 m/s (a 1x se vería a 216 m/s; a 0,1x, a 21,6 m/s). Un trayecto de 600 m dura 400 s de mundo: 2,8 s reales a 1x, 27,8 s a 0,1x y 100 s con el modo adaptativo. Al parar, la velocidad vuelve a la elegida: el resto del día (trabajo, comida, sueño) pasa al ritmo de la velocidad elegida.

## Casos límite

- **Si la rueda acerca hacia un punto fuera del mapa, hacia el cielo o en ángulo rasante:** el zoom va hacia el pivote, como con el teclado.
- **Si un arrastre de orbitar o desplazar empieza sin punto bajo el cursor:** orbitar usa el pivote actual; desplazar no hace nada (reglas 2 y 3).
- **Si el pivote llega al borde del mapa:** se detiene en el borde; si el movimiento es diagonal, sigue deslizando por el borde en el otro eje. La cámara puede seguir rotando e inclinándose para mirar hacia fuera, donde se ve el entorno del mapa, pero no se puede trazar ni seleccionar fuera.
- **Si la distancia deseada y la inclinación deseada dejarían la cámara bajo la altura mínima** (por ejemplo, 5 m y 5°): la inclinación efectiva sube a la de F5 (17,5°); al alejarse, vuelve a la deseada (regla 5).
- **Si una loma se interpone al rotar:** la inclinación efectiva sube hasta ver el pivote; al pasar la loma, vuelve con histéresis, sin oscilar.
- **Si ni a 90° se ve el pivote** (un edificio o una planta altos sobre él; el terreno, que es un campo de alturas, no puede taparlo a 90°): la distancia efectiva baja, nunca por debajo de `distancia_min_m`.
- **Si la superficie del agua sube bajo la cámara o bajo el pivote:** la cámara sube con ella en el mismo fotograma (límite duro, regla 5) y el pivote la sigue suavizado; la cámara nunca queda bajo el agua.
- **Si una terraformación sube o baja el terreno bajo la cámara o el pivote:** el pivote conserva su posición horizontal y su altura sigue al suelo; si el terreno sube, la cámara sube en el mismo fotograma; si baja, vuelve suavemente (regla 5).
- **Si la ventana se minimiza o su alto es 0:** la cámara y las consultas se congelan hasta que vuelve.
- **Si se pide llevar la vista a un punto fuera del mapa:** el punto se recorta al borde.
- **Si llegan dos peticiones de llevar la vista seguidas:** manda la última; el vuelo cambia de destino desde donde está, sin saltos.
- **Si lo seguido entra en un edificio o queda oculto:** se sigue su posición. Si desaparece del mundo (muere o se retira), el seguimiento termina, la cámara se queda donde estaba y, si estaba seleccionado, la selección se suelta.
- **Si lo seleccionado desaparece:** la selección se suelta y la ficha se cierra.
- **Si el clic cae fuera del mapa o en el cielo:** no selecciona nada y suelta la selección.
- **Si un arrastre empieza sobre un control de la interfaz:** es del control, no de la cámara.
- **Si la ventana pierde el foco con un botón o una tecla pulsados:** se sueltan todos (fin del arrastre, del desplazamiento y de "suspender imán").
- **Si un control de la interfaz tiene el foco del teclado:** las teclas de acción siguen yendo al juego, salvo en un campo de texto (→ ADR: foco).
- **Si se pulsan a la vez dos teclas de desplazamiento opuestas (W y S):** se anulan. W y ↑ juntas no suman.
- **Si se mueve la cámara mientras se arrastra un nodo o se dibuja en modo libre:** la herramienta sigue usando el punto del suelo bajo el cursor (regla 10), así que el trazo sigue al cursor sobre el terreno nuevo.
- **Si la validación de la asignación base encuentra una acción sin asignación ni botón, o un conflicto:** el juego no arranca y dice qué acción y qué asignación (regla 16).
- **Si un mod añade una acción con una asignación en conflicto:** la acción del mod se queda sin tecla y se avisa al arrancar (regla 16).
- **Si la posición guardada queda fuera de los límites al cargar** (por ejemplo, con otra versión de los datos): se recorta a los límites (regla 6).
- **Si el juego está en pausa:** la cámara, la selección y los atajos funcionan igual (regla 9).
- **Si el jugador usa otra distribución de teclado (por ejemplo, AZERTY):** las teclas de movimiento van por posición y las demás por letra (regla 20).
- **Con «Reducir movimiento» y una petición de llevar la vista durante un arrastre:** se ignora igual que sin la opción (regla 7); fuera del arrastre, la vista salta directa.
- **Con la lista de colonos con foco y un clic en el mundo:** la lista suelta el foco y el clic actúa como siempre (regla 15).
- **Esc sin nada que soltar con el tiempo Detenido (pantallas de partida):** no abre el menú de pausa; lo resuelve la pantalla (regla 15).
- **Resolución por debajo de `resolucion_min_soporte_px`:** sin garantía de composición; el juego arranca y las pantallas no bajan de `texto_min_px`.

## Dependencias

**Cámara y controles depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (borrador) | Fuerte | Tamaño del mapa, punto de inicio, altura del terreno | — |
| agua/hidrologia (borrador) | Débil | Cota y profundidad del agua (pivote, altura mínima) | — |
| Sistemas con ficha (colonos, vegetación, caminos, terraformación, obras…) | Débil | Qué objeto hay en un punto; su ficha | Sin ficha: se selecciona y se muestra su nombre |
| partida/guardado (aprobada) | Débil | Guardar y cargar la posición de la cámara; menú de pausa; acción `guardar_rapido` | — |
| interfaz/ciclo-de-luz (borrador) | Débil | Garantía de noche para el pulso de llegada, la selección y el resalte: sin sombreado, sin niebla ni procesado de pantalla (su regla 10; propagación de luz-rev, 2026-11-26) | — |

**Dependen de cámara y controles:**
- `interfaz/herramientas-de-trazado` (borrador): asignación de sus acciones, llevar la vista, punto bajo el cursor y proyección a pantalla;
- `interfaz/avisos` e `interfaz/capas-de-informacion`: llevar la vista y asignación de sus acciones;
- `partida/tiempo`: asignación de pausa y velocidades;
- `partida/opciones-y-mods`: «reducir movimiento» (saltos directos), el menú de pausa como puerta a las opciones y, más adelante, la pantalla de reasignación, las opciones de cámara y las acciones de los mods;
- `interfaz/capas-de-informacion` (panel del colono y lista) y `partida/inicio-y-fin` (pantallas): sus acciones y contextos.

Generación y herramientas de trazado ya la nombran. Hidrología no: es una dependencia débil de lectura, y se añadirá cuando se toque hidrología. Los sistemas sin especificación tendrán que nombrarla cuando la tengan.

## Parámetros (van a data/)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `factor_desplazamiento_s` | 0,5 | 0,2–2 | La vista salta y se pierde el sitio | Cruzar el valle es lento | F1 |
| `factor_zoom` | 1,25 | 1,05–2 | Saltos de escala bruscos | Decenas de pasos para alejarse | F2 |
| `distancia_min_m` | 5 | 2–20 | No se ve de cerca a un colono | La cámara entra en los objetos | F2, F5, regla 5 |
| `margen_vista_completa` | 1,05 | 1–1,2 | Coste de render sin necesidad | El borde del valle no se ve | F4 |
| `distancia_inicial_m` | 150 | 20–1000 | El inicio no se distingue | No se ve el entorno del campamento | Regla 6 |
| `inclinacion_min_grados` | 5 | 0–30 | No se puede mirar a ras de suelo | Horizonte vacío | Regla 3, F5 |
| `inclinacion_inicial_grados` | 45 | 20–90 | Vista de mapa, se pierde el relieve | Se ve poco terreno | Regla 6 |
| `rotacion_inicial_grados` | 0 (norte arriba) | 0–360 | — | — | Regla 6 |
| `altura_min_sobre_suelo_m` | 1,5 | 0,5–5 | No se ve a la altura de un colono | La cámara roza el suelo | Regla 5, F5 |
| `tiempo_suavizado_s` | 0,3 | 0,1–1 | La cámara tarda en apartarse del terreno | Correcciones bruscas | Regla 5 |
| `histeresis_vista_grados` | 2 | 0,5–5 | Tarda en volver tras una loma | Oscila al rodear una loma | Regla 5 |
| `campo_vision_grados` | 50 | 30–90 | Deformación en los bordes | Efecto de teleobjetivo, poco contexto | F3, F4 |
| `velocidad_rotacion_grados_s` | 90 | 30–360 | Giro incontrolable | Rotar es tedioso | Regla 3 |
| `velocidad_inclinacion_grados_s` | 60 | 20–180 | Giro incontrolable | Inclinar es tedioso | Regla 3 |
| `sensibilidad_orbita_grados_px` | 0,25 | 0,05–1 | Pequeños gestos giran mucho | Hay que arrastrar media pantalla | Regla 3 |
| `umbral_arrastre_px` | 4 | 2–15 | Los arrastres cortos se toman por clics | Un clic tembloroso se toma por arrastre | Reglas 2, 12 y 15 |
| `intervalo_doble_clic_s` | 0,4 | 0,2–0,8 | Dos clics lentos se toman por doble clic | Cuesta hacer un doble clic | Regla 15 |
| `distancia_max_tope_m` | 15 000 | 5000–25 000 | Coste de render sin control | El valle entero no cabe con más configuraciones (F4) | F4 |
| `distancia_vision_m` | 20 000 *(provisional, spike R-06)* | ≥ `distancia_max_tope_m` | Coste de render | Se corta el valle al fondo | F4, requisitos visuales |
| `inclinacion_min_lejos_grados` | 30 *(provisional, spike R-06)* | `inclinacion_min_grados`–90 | Lejos solo se ve desde arriba | Horizonte vacío y coste de render | F7 |
| `distancia_inclinacion_ref_m` | 1000 *(provisional, spike R-06)* | 100–5000; < `distancia_inclinacion_lejos_m` | Se pierde la vista rasante a media distancia | La inclinación mínima crece demasiado cerca | F7 |
| `distancia_inclinacion_lejos_m` | 6000 *(provisional, spike R-06)* | 1000–15 000; > `distancia_inclinacion_ref_m` | La vista lejana se acerca al horizonte | La inclinación crece de golpe con poca distancia | F7 |
| `tamano_min_marca_px` | 12 *(provisional, con el arte)* | 6–32 | La marca tapa lo que señala | No se encuentra lo seleccionado | Requisitos visuales |
| `angulo_rasante_min_grados` | 2 | 0,5–10 | Se pierde el punto bajo el cursor cerca del horizonte | Saltos de kilómetros al agarrar el horizonte | Reglas 2, 3, 4 y 10 |
| `radio_seleccion_min_px` | 8 | 4–20 | Se selecciona lo que no se apuntaba | Lo lejano no se puede seleccionar | Regla 12 |
| `duracion_vuelo_min_s` / `duracion_vuelo_max_s` | 0,3 / 1,0 | 0,1–2 | Esperar a la cámara | Salto que desorienta | Regla 7, F6 |
| `distancia_vuelo_ref_m` | 2000 | 500–8000 | Vuelos cortos lentos | Todos los vuelos duran lo máximo | F6 |
| `n_adaptativo` | 4 (decisión del usuario, 2026-11-30) | 1–20; con el límite de latencia de la regla 21 | El seguido se ve demasiado deprisa para leer su día | Andar se ve a ritmo real o más lento: el modo aburre y exige un paso de mundo más fino | Regla 21, F8; `partida/tiempo` regla 11 |
| `modo_adaptativo_por_defecto` | sí | sí / no | — | — | Regla 21 |
| `transicion_adaptativo_s` | 0,5 *(provisional, con el prototipo)* | 0–2 | Tarda en frenar o en volver | Tirón de luz y cámara al cambiar | Regla 21 |
| `resolucion_min_soporte_px` | 1280 × 720 *(decisión del usuario, 2026-11-30)* | 960×540–1920×1080 | Se exige demasiado: capturas y diseño de pantallas a una resolución que pocos equipos necesitan | Los paneles no caben a resoluciones habituales o el texto baja de `texto_min_px` | Requisitos de interfaz; `partida/inicio-y-fin/pantallas.md` (verificación, PA-23); `interfaz/avisos` (`texto_min_px`) |
| `desplazamiento_borde` | desactivado | sí / no | — | — | Regla 2 |
| `margen_borde_px` | 8 | 2–40 | Se desplaza sin querer | Cuesta activarlo | Regla 2 |
| Perfiles de contextos | Los de la regla 15 | Cada contexto en algún perfil | — | — | Reglas 15 y 16 |
| Asignación por defecto de acciones | Tabla de la regla 19 | Sin conflictos en un mismo nivel de un perfil (regla 16) | — | — | Reglas 15–20 |

**Validación al arrancar** (revisión del 2026-11-22): `altura_min_sobre_suelo_m` ≤ 0,5 × `distancia_min_m` (así F5 nunca pasa de 30° en el mínimo); `inclinacion_min_grados` ≤ `inclinacion_inicial_grados` y ≤ `inclinacion_min_lejos_grados`; `distancia_inicial_m` entre `distancia_min_m` y `distancia_max_m`; `distancia_inicial_m` × sen(`inclinacion_inicial_grados`) ≥ `altura_min_sobre_suelo_m`; `duracion_vuelo_min_s` ≤ `duracion_vuelo_max_s`; `distancia_vision_m` ≥ `distancia_max_tope_m`; `distancia_inclinacion_ref_m` < `distancia_inclinacion_lejos_m`; `inclinacion_inicial_grados` ≥ F7 a `distancia_inicial_m` (revisión del 2026-11-22, tercera). Como `distancia_max_m` depende de la ventana, la comprobación de `distancia_inicial_m` se hace contra el menor valor posible de F4 (unos 2828 m con un mapa de 4 km). Si algo falla, el juego no arranca y dice qué parámetro.

`distancia_max_m` no es un parámetro: sale de F4. Se usan sin duplicarlos `tamano_mapa_m` (`mundo/generacion-del-mapa`), `profundidad_visible_min_m` (`agua/hidrologia`) y `distancia_iman_px` (`interfaz/herramientas-de-trazado`).

La sensibilidad, el desplazamiento por el borde y el campo de visión son candidatos a opciones del jugador cuando llegue `partida/opciones-y-mods`. La asignación por defecto es la que más interesa a los mods: un mod que añade acciones añade sus teclas a `data/`, con la validación de la regla 16.

## Requisitos visuales y sonoros

- **Resaltado al pasar el cursor** (regla 11): un contorno alrededor de lo que se seleccionaría, que se lea sobre cualquier terreno y no dependa solo del color. Su grosor es constante en píxeles.
- **Seleccionado:** un contorno más marcado que el del resaltado, más una marca en el suelo (un anillo bajo un colono o una planta) para encontrarlo al alejarse. La marca nunca mide menos de `tamano_min_marca_px` en pantalla.
- **Siguiendo:** un indicador fijo en pantalla ("Siguiendo a …") con la forma de salir de ese modo.
- **Llevar la vista:** el vuelo se ve continuo, sin cortes. Al llegar, el punto de destino se marca un momento (un pulso en el suelo).
- **Pivote:** mientras se orbita, se ve una marca discreta en el pivote, para saber alrededor de qué se gira.
- **Corrección de la cámara** (regla 5): la vuelta y F7, suaves; la corrección por el suelo y el agua sigue al terreno en el mismo fotograma, sin saltos salvo que el terreno cambie de golpe.
- **Sin saltos de escala:** al acercar y alejar no se ven cambios bruscos de detalle (cambios de nivel de detalle sin saltos perceptibles).
- **Legible a distancia:** a cualquier distancia se distinguen el color del estado de la vegetación (la mancha parda junto a la acequia), los caminos y el río. Caminos y río nunca miden menos de 1 o 2 píxeles de ancho [valor al definir el arte].
- **La cámara nunca se sumerge:** no hay vista bajo el agua.
- **Cerca del borde del mapa:** fuera del mapa se ve el entorno (terreno de relleno y niebla a distancia, → ADR), y el borde se distingue para saber dónde termina lo jugable.
- **Lo que necesita la vista:** la altura del terreno y la cota del agua bajo la cámara y bajo el pivote; qué objeto hay bajo el cursor (con el radio de la regla 12); la posición de lo seguido en cada fotograma.
- **Rendimiento:** ver el valle a `distancia_max_m` (F4) depende del LOD del terreno, la vegetación y los caminos (→ ADR, spike R-06). Equipo de referencia provisional: gama media actual, 1080p y 60 fps (elección del usuario, 2026-11-22). El caso que se mide es el peor: `distancia_max_m` con la inclinación de F7. Lo que se ve a cada distancia se decide en píxeles de pantalla, no en metros.
- **Lejos:** lo dibujado llega hasta `distancia_vision_m`, con niebla al final. Alrededor del pivote la niebla no resta legibilidad; cerca del tope, el fondo del valle puede quedar en la niebla (F4, elección del usuario, 2026-11-22, tercera revisión).
- **Indicadores "vista limitada por el suelo" y "vista limitada por la distancia"** (regla 5): discretos, solo mientras el límite actúa.
- **Sin sombreado** (`interfaz/ciclo-de-luz`, regla 10; propagación de luz-rev, 2026-11-26). El pulso de llegada, el contorno y la marca de lo seleccionado y el resaltado al pasar el cursor se dibujan sin sombreado: la luz y el tono del ciclo de luz no les afectan, ni la niebla ni el procesado de pantalla, así que se leen igual de día, de noche y con la luz fija. Tampoco las tapan el agua, la lluvia ni las nubes de clima (ciclo de luz, regla 10, 9a; decisión del usuario, 2026-11-26): las marcas críticas van encima de las demás, y la parte tapada de una marca crítica se dibuja con un trazo distinto.
- **Sonido:** un clic de selección discreto. El sonido ambiente cambia con la distancia de la cámara (de cerca, el río y los colonos; de lejos, el viento). Lo especifica el sound-designer.

## Requisitos de interfaz

- **Ayuda de controles:** una lista de las acciones que pueden actuar en el perfil activo, con el nombre de su tecla en la distribución del jugador (regla 20), que se abre con una tecla (F12) y sale de la asignación de `data/`, así nunca queda desactualizada. Una acción tapada por otra (regla 15) no aparece. Cada control de la interfaz muestra su atajo al pasar el cursor (`interfaz/herramientas-de-trazado`, requisitos de interfaz).
- **Indicador de "Siguiendo"** con su botón para dejar de seguir (también G) y, si lo seguido es un colono, el interruptor «Ritmo adaptativo» (también Mayús+G), que muestra «Ritmo adaptativo ×N» mientras frena y su estado (activado o no) por texto, no solo por color (regla 21).
- **Brújula**, que al pulsarla (o con B) pone el norte arriba (rotación 0°) con un giro de `duracion_vuelo_min_s` por el camino más corto. Con rotación libre, ayuda a no perderse. No es un vuelo de la regla 7: solo cambia la rotación, no mueve el pivote, no termina el seguimiento y se interrumpe, como un vuelo, si el jugador mueve la cámara (revisión del 2026-11-22, tercera).
- **Ficha de lo seleccionado:** un sitio fijo en pantalla donde se abre. Si hay cosas superpuestas, dice cuál es de cuántas ("2 de 4"). Su contenido es de cada sistema.
- **Avisos de mods** (regla 16): al arrancar, qué acciones de qué mod se han quedado sin tecla.
- **Accesibilidad:** nada solo por color; todo arrastre o mantener tiene alternativa (regla 18); textos traducibles, también los nombres de las teclas.
- **Opciones futuras** (`partida/opciones-y-mods`): reasignación, sensibilidad, invertir ejes y desplazamiento por el borde (la reasignación sigue aplazada).
- **Resolución mínima de soporte** (`resolucion_min_soporte_px`, ver Parámetros): 1280×720 píxeles lógicos. Es la resolución a la que deben caber, sin tapar el centro del encuadre, la ficha, el panel del colono, la lista, el selector de capas, los avisos y las pantallas de partida, con `texto_min_px` de `interfaz/avisos`. Por debajo no hay garantía. (decisión del usuario, 2026-11-30: 1280×720 como mínimo de soporte) (hallazgo 9 de la revisión de `pantallas.md`; sus capturas de verificación y PA-23 la usan).
- **Menú de pausa** (regla 15, «Volver»; entradas en `partida/guardado`, regla 1): panel modal que abre Esc sin nada que soltar y da paso al menú de opciones; con «Reducir movimiento» y el resto de opciones de `partida/opciones-y-mods`.

📌 Interfaz: `partida/opciones-y-mods` debe especificar la pantalla de reasignación y las opciones de cámara cuando llegue su turno; `interfaz/avisos` y `interfaz/capas-de-informacion` deben declarar sus acciones con nombre, su contexto y sus condiciones para añadirlas a la asignación. `interfaz/herramientas-de-trazado` ya declara sus acciones con contexto y condición (su regla 2) y su imán usa la proyección a pantalla (regla 10). Fuera del MVP, a valorar más adelante: un botón "Seleccionar" alternativo a Ctrl+clic y una tecla "ir al campamento" (revisión del 2026-11-22).

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| mundo/generacion-del-mapa | `tamano_mapa_m`; punto de inicio; requisitos de interfaz (cámara al empezar) | Reglas 5 y 6; F4 |
| agua/hidrologia | Cota y profundidad del agua; `profundidad_visible_min_m` | Reglas 1 y 5 |
| interfaz/ciclo-de-luz (borrador) | Regla 10 (lo de interfaz en el mundo, sin sombreado, sin niebla ni procesado de pantalla) | Requisitos visuales («Sin sombreado») |
| interfaz/herramientas-de-trazado | Regla 2 (acciones con contexto y condición) y 2b (cadena de "volver"); reglas 10–12, 17 y 26 (clic y Ctrl+clic); regla 11 (imán: `distancia_iman_px`, medido en la pantalla; guías de alineación); regla 4 (siguiente problema y avisos del plano); extensión, reglas 28, 30 y 32 (acciones de la subherramienta Acequia) | Reglas 7, 10, 15 y 19 |

## Pendiente de arquitectura (→ ADR)

- **Proyección y picking:** punto del suelo bajo el cursor, proyección de puntos del mundo a la pantalla y metros por píxel (F3), compartidos con el imán de las herramientas de trazado. Requisitos: se consultan por píxel, con la cámara efectiva del fotograma, y son estables dentro de él; la proyección dice si el punto está delante de la cámara; el picking va contra la rejilla de alturas, no contra la física.
- **Entrada:** reconocedor de gestos de la regla 15 con tiempo inyectado, resolución por niveles y condiciones, contexto modal, captura del gesto hasta soltar, pérdida de foco y la cámara y la interfaz activas en pausa. Rayo contra el terreno hasta `distancia_max_m`; selección con `radio_seleccion_min_px` contra el índice espacial de la simulación.
- **Asignación de acciones:** formato en `data/` (acciones, contextos, perfiles, condiciones) y su validación al arrancar; identidad de una asignación con modificadores exactos y gestos (clic, doble clic, arrastre, mantener), que el sistema de entrada de Godot no da por sí solo; teclas por posición física o por letra y el nombre de la tecla en la distribución del jugador; acciones añadidas por mods. Godot 4.7 permite cambiar el `InputMap` en tiempo de ejecución, pero no lo guarda: la persistencia es nuestra (comprobado en la documentación de Godot 4.7).
- **Foco de la interfaz:** que los controles con foco no se queden con Espacio, Intro, Tab o las flechas, y cómo gana y pierde el foco un campo de texto.
- **Cámara y terreno:** valores deseados y efectivos, corrección y vuelta suaves con terreno y agua que cambian; lectura de la cota del agua bajo la cámara y el pivote, suavizada.
- **Interpolación de lo seguido** entre ticks de la simulación, para que seguir no vaya a tirones. Con el modo adaptativo (regla 21) un paso de 60 s de mundo son 15 s reales y el colono avanza 90 m por paso: la interpolación o un paso más fino son imprescindibles.
- **Modo adaptativo:** quién calcula la velocidad efectiva de presentación (F8) y cómo se lee el estado «anda» del colono sin escribir la simulación; la relación con `paso_mundo_s`: resuelta por ADR-0002 D9 (tramo largo reescalable; ya no hay límite de 4 s).
- **Render a `distancia_max_m`:** LOD del valle entero sin saltos visibles, planos de recorte cercano y lejano según la distancia (sin parpadeo de caminos y agua sobre el terreno), niebla y `distancia_vision_m`, terreno de relleno fuera del mapa (spike R-06).
- **Tests de la presentación:** la lógica de la cámara, la selección y la asignación se diseña sin depender de Godot para que se pueda probar de forma automática. Dónde viven esos tests lo decide un ADR.
- **Guardado** de los valores deseados de la cámara en la parte de presentación del guardado.

## Preguntas abiertas

1. **[PREGUNTA: aplicada la recomendada — modo adaptativo activado por defecto, con Mayús+G e interruptor en el indicador]** (regla 21; cambio admin 2026-11-30).
2. **Resuelta por ADR-0002 D9 (2026-12-01, propagada)** (regla 21): el modo adaptativo no exige `paso_mundo_s` ≤ 4 s; es un tramo largo con pausa inmediata y cambio de velocidad sobre la fracción restante. Planteamiento previo: la latencia acotada valía también con el modo adaptativo y con N = 4 exigía `paso_mundo_s` ≤ 4 s.

3. ~~Teclas por defecto de las acciones nuevas~~. Cerrada el 2026-11-30, decisión del usuario: fijadas en `data/` sin tapar la tabla; hasta entonces, por botón (regla 19).
4. ~~Panel con foco~~. Cerrada el 2026-11-30, decisión del usuario: solo un panel con foco a la vez entre avisos y lista de colonos (regla 15).
5. ~~Resolución mínima de soporte~~. Cerrada el 2026-11-30, decisión del usuario: 1280×720 (Requisitos de interfaz; Parámetros).

Lo demás no es de diseño. Lo provisional va marcado en el texto: los avisos (`interfaz/avisos`), los tamaños mínimos en píxeles de la marca de selección, los caminos y el río (se fijan con el arte), los valores de F7, `distancia_vision_m` y el equipo de referencia (spike R-06). El menú de pausa y la cámara guardada ya no son provisionales (`partida/guardado`; cambio admin 2026-12-03). Lo técnico está en "Pendiente de arquitectura".
