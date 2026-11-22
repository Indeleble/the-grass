---
titulo: Pruebas — Cámara y controles
sistema: interfaz/camara-y-controles
estado: borrador
fecha: 2026-11-22
relacionados:
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md
---

# Pruebas — Cámara y controles

- **Automático:** tests de la lógica de la cámara (valores deseados y efectivos: pivote, distancia, rotación, inclinación), de la selección y de la asignación, con un terreno de prueba, un proveedor de agua falso y una entrada simulada (teclas con su código físico y su letra). La lógica se diseña sin depender de Godot; dónde viven estos tests lo decide un ADR (especificación, Pendiente de arquitectura).
- **Captura:** lo visual, revisado por el usuario con la lista "qué se mira".
- **Diferido:** depende de una especificación que aún no existe; se activa cuando exista.
- **Valores:** salvo que se diga otra cosa, los valores iniciales de Parámetros; terreno de prueba llano con cota 100 m y sin agua, en un mapa de 4000 × 4000 m con coordenadas de 0 a 4000; vista de 1920 × 1080 píxeles lógicos; `distancia_max_m` = 6369 m (F4). Las referencias a criterios de otra especificación llevan su ruta.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|----|--------------------------------|-------|------|
| **Cámara** | | | |
| CA-01 | GIVEN la cámara en llano, sin agua, a 100 m y 45° de inclinación WHEN se cambia con su control solo el pivote, solo la distancia, solo la rotación o solo la inclinación THEN los otros tres valores no cambian, y los efectivos son iguales a los deseados | Regla 1 | automático |
| CA-02 | GIVEN la distancia a 200 m y la rotación a 0° WHEN se mantiene W durante 1,0 s THEN el pivote avanza 100 m (± 1) hacia el norte; a 20 m, 10 m; con la rotación a 90°, avanza hacia el este | Regla 2, F1 | automático |
| CA-02b | GIVEN la distancia a 200 m WHEN se mantienen W y D durante 1,0 s THEN el pivote avanza 100 m (± 1) en diagonal; con W y ↑, 100 m (± 1) hacia delante | Regla 2 | automático |
| CA-03 | GIVEN un punto del terreno bajo el cursor WHEN se arrastra con el botón derecho 200 px THEN ese mismo punto sigue bajo el cursor (± 1 px) al soltar | Regla 2 | automático |
| CA-03b | GIVEN un arrastre con el botón derecho que empieza sobre el cielo WHEN se mueve 200 px THEN el pivote no cambia; GIVEN un arrastre que empieza sobre el terreno WHEN el cursor sube por encima del horizonte THEN el pivote deja de moverse | Regla 2 | automático |
| CA-04 | GIVEN el cursor quieto WHEN se pulsa y suelta el botón derecho moviéndolo 3 px (`umbral_arrastre_px` = 4) THEN se ejecuta "volver" y la cámara no se mueve; con 4 px, es un arrastre y no hay "volver" | Reglas 2 y 19 | automático |
| CA-05 | GIVEN `desplazamiento_borde` desactivado WHEN el cursor está a 2 px del borde durante 1 s THEN la cámara no se mueve; activado, a 8 px del borde el pivote se desplaza a la velocidad de F1 y a 9 px no se mueve | Regla 2 | automático |
| CA-06 | GIVEN un arrastre con el botón central que empieza sobre el punto P del terreno WHEN se mueve 100 px en horizontal THEN la rotación cambia 25° (`sensibilidad_orbita_grados_px` = 0,25), P es el nuevo pivote, su posición no cambia y la cámara no salta al empezar (la distancia es la que había de la cámara a P) | Regla 3 | automático |
| CA-06b | GIVEN un arrastre con el botón central que empieza sobre el cielo WHEN se mueve 100 px THEN la rotación cambia 25° alrededor del pivote anterior, que no cambia | Regla 3 | automático |
| CA-07 | GIVEN la inclinación en 10° WHEN se mantiene F hasta el tope THEN la inclinación deseada queda en `inclinacion_min_grados` (5°); con R hasta el tope, en 90°. Q durante 1 s cambia la rotación −90° y E, +90° (± 1) | Regla 3 | automático |
| CA-08 | GIVEN la distancia en 100 m, en llano WHEN se da un paso de rueda hacia dentro con el cursor sobre el punto P THEN la distancia es 80 m (± 0,01) y P sigue bajo el cursor (± 1 px); hacia fuera, 125 m | Regla 4, F2 | automático |
| CA-08b | GIVEN una ladera bajo el cursor WHEN se da un paso de rueda hacia dentro THEN el punto bajo el cursor sigue bajo el cursor (± 1 px) y la distancia queda entre 75 y 85 m | Regla 4 | automático |
| CA-09 | GIVEN la distancia en 6 m WHEN se dan 3 pasos hacia dentro THEN la distancia es 5 m (`distancia_min_m`); a 6000 m y 1 paso hacia fuera, 6369 m (± 1, F4) | F2, F4 | automático |
| CA-09b | GIVEN la distancia en 100 m WHEN llegan 0,5 pasos hacia dentro (rueda de alta resolución) THEN la distancia es 89,44 m (± 0,01) | F2 | automático |
| CA-10 | GIVEN el pivote a 10 m del borde este WHEN se desplaza 100 m hacia el este THEN el pivote queda en el borde; con un desplazamiento diagonal noreste, queda en el borde este y avanza hacia el norte | Regla 5, casos límite | automático |
| CA-11 | GIVEN la distancia deseada en 5 m y la inclinación deseada en 5°, en llano WHEN pasa `tiempo_suavizado_s` THEN la inclinación efectiva es 17,5° (± 0,1, F5), la altura de la cámara sobre el suelo es ≥ 1,5 m y la inclinación deseada sigue en 5°; al alejar a 20 m, la inclinación efectiva vuelve a 5° | Reglas 1 y 5, F5 | automático |
| CA-11b | GIVEN cualquier secuencia de entradas de cámara sobre el terreno de prueba con relieve WHEN se recorre fotograma a fotograma THEN la altura de la cámara sobre el suelo nunca baja de 1,5 m (− 0,01) y la distancia efectiva nunca baja de 5 m | Regla 5 | automático |
| CA-12 | GIVEN una loma de 30 m entre el pivote y la cámara al rotar, a 200 m y 10° WHEN se rota 180° a velocidad constante THEN la inclinación efectiva sube hasta ver el pivote (la línea de vista nunca corta el terreno), la distancia efectiva no cambia, la inclinación efectiva cambia de sentido como mucho dos veces (subir y bajar) y al final vuelve a 10° | Regla 5 | automático |
| CA-12b | GIVEN un saliente sobre el pivote que tapa la vista incluso a 90° WHEN se corrige la vista THEN la distancia efectiva baja hasta ver el pivote, sin bajar de 5 m | Regla 5 | automático |
| CA-13 | GIVEN un punto con 0,8 m de agua WHEN la cámara se acerca a ras de la superficie THEN queda a ≥ 1,5 m sobre la superficie del agua, no sobre el lecho, y el pivote está en la superficie | Reglas 1 y 5 | automático |
| CA-13b | GIVEN la cámara a 1,5 m sobre el agua WHEN la superficie sube 1 m en 0,1 s (proveedor falso) THEN la cámara nunca queda bajo la superficie y, pasado `tiempo_suavizado_s`, está a ≥ 1,5 m sobre ella | Regla 5, casos límite | automático |
| CA-14 | GIVEN una partida nueva con el punto de inicio en (1800, 2100) WHEN empieza THEN el pivote está en (1800, 2100), la distancia es 150 m, la inclinación 45° y la rotación 0° | Regla 6 | automático |
| CA-15 | GIVEN una posición guardada (los cuatro valores deseados) WHEN se carga la partida THEN la cámara tiene esos cuatro valores | Regla 6 | diferido (`partida/guardado`) |
| CA-16 | GIVEN una petición de llevar la vista a un punto a 1000 m WHEN pasan 0,65 s (± 0,02, F6) THEN el pivote está en el punto (± 0,1 m), con la misma rotación, inclinación y distancia deseadas que antes; a 0 m, el vuelo dura 0,3 s; a 3000 m, 1,0 s | Regla 7, F6 | automático |
| CA-17 | GIVEN un vuelo en curso WHEN el jugador pulsa W, o Q, o da un paso de rueda, o empieza un arrastre central THEN en cada caso el vuelo se interrumpe y el pivote queda en la posición de ese fotograma | Regla 7, estados | automático |
| CA-18 | GIVEN un colono seleccionado que camina WHEN se pulsa G y pasan 5 s mientras se pulsan + tres veces, Q y un paso de rueda con el cursor sobre otro punto THEN el pivote está sobre el colono (± 0,1 m) en cada fotograma y el estado es Siguiendo | Reglas 4 y 8 | automático |
| CA-18b | GIVEN un colono seguido WHEN se arrastra con el botón central empezando sobre otro punto THEN la rotación cambia alrededor del colono, el pivote sigue sobre él y, al soltar, el estado es Siguiendo | Reglas 3 y 8, estados | automático |
| CA-18c | GIVEN un colono seguido WHEN se pulsa W, o se arrastra con el botón derecho, o se pulsa G THEN en cada caso el seguimiento termina | Regla 8, estados | automático |
| CA-18d | GIVEN una planta seleccionada, o nada WHEN se pulsa G THEN no se sigue nada y el estado no cambia | Regla 8 | automático |
| CA-18e | GIVEN un colono seguido WHEN se pulsa "volver", o se selecciona otra cosa THEN la selección cambia pero el estado sigue en Siguiendo; WHEN llega una petición de llevar la vista THEN termina el seguimiento y el estado es En vuelo | Regla 8, estados | automático |
| CA-19 | GIVEN el juego en pausa, y otra vez a la velocidad más alta WHEN se mantiene W durante 1 s a 200 m THEN el pivote avanza 100 m (± 1) en los dos casos; en pausa, un clic selecciona y G sigue, con el reloj de la simulación parado | Regla 9 | automático |
| CA-20 | GIVEN el cursor en el centro de la vista sobre el punto (500, 500) del terreno, a 100 m WHEN se piden el punto y los metros por píxel THEN el punto es (500, 500) (± 0,1 m) y los metros por píxel son 0,086 (± 0,002); con el campo de visión a 30°, 0,0496 (± 0,001); a 90°, 0,185 (± 0,002) | Regla 10, F3 | automático |
| CA-21 | GIVEN el cursor sobre el cielo, o sobre el terreno con el rayo a 1° del suelo (`angulo_rasante_min_grados` = 2) WHEN se pide el punto bajo el cursor THEN la respuesta es "fuera del mapa" | Regla 10, casos límite | automático |
| **Selección** | | | |
| CA-22 | GIVEN ninguna herramienta activa y el cursor sobre una planta WHEN se mueve el cursor THEN la planta queda marcada como resaltada; al salir el cursor, deja de estarlo; con la herramienta de caminos activa, nada se resalta | Reglas 11 y 14 | automático |
| CA-22b | GIVEN una planta resaltada WHEN se toma una captura THEN tiene un contorno visible sobre hierba, roca y agua (qué se mira: contorno legible sin color) | Regla 11, requisitos visuales | captura |
| CA-23 | GIVEN un colono sobre un camino sobre una planta WHEN se hace clic 5 veces en el mismo punto, con clics separados (no dobles) THEN se seleccionan, por orden, el colono, el camino, la planta, el sitio y otra vez el colono; cada vez se abre la ficha correspondiente (o su nombre, si su sistema aún no tiene ficha) | Regla 12 | automático |
| CA-23b | GIVEN el colono seleccionado por el primer clic WHEN se mueve el cursor 5 px y se vuelve a hacer clic sobre el colono THEN se selecciona el colono otra vez (el recorrido empieza de nuevo) | Regla 12 | automático |
| CA-23c | GIVEN un colono a 1000 m de la cámara, que en pantalla mide 2 px WHEN se hace clic a 6 px de él THEN se selecciona (`radio_seleccion_min_px` = 8); a 10 px, no | Regla 12 | automático |
| CA-24 | GIVEN un colono seleccionado WHEN se pulsa "volver", o se hace clic en el cielo, o se activa una herramienta, o el colono desaparece THEN en cada caso no queda nada seleccionado y la ficha se cierra; un clic sobre un panel de la interfaz no la suelta | Reglas 13 y 14, casos límite | automático |
| CA-25 | GIVEN la herramienta de caminos activa WHEN se hace clic sobre un colono THEN la herramienta recibe el punto del suelo bajo el cursor y la selección general no cambia | Regla 14 | automático |
| CA-26 | GIVEN cualquier secuencia de entradas sin herramienta (clics, arrastres izquierdos, Ctrl+clic, Mayús+clic) sobre varios colonos WHEN termina THEN el número de cosas seleccionadas es 0 o 1, y un arrastre izquierdo no cambia la selección | Regla 12 | automático |
| **Asignación** | | | |
| CA-27 | GIVEN la herramienta de caminos en Editar con un nodo seleccionado WHEN se pulsa Supr THEN se borra el nodo; GIVEN sin herramienta y un encargo seleccionado WHEN se pulsa Supr THEN se envía la cancelación del encargo | Reglas 14, 15 y 19 | automático |
| CA-27b | GIVEN un resolutor con una acción de nivel 4 y otra de nivel 1 en la misma tecla, en el mismo perfil WHEN se pulsa la tecla THEN actúa la de nivel 4; si su condición no se cumple, actúa la de nivel 1 | Regla 15 | automático |
| CA-27c | GIVEN un plano con 2 problemas WHEN se pulsa Tab THEN la vista va al primer problema; GIVEN sin plano y con un aviso pendiente WHEN se pulsa Tab THEN la vista va al aviso | Regla 15 | automático |
| CA-27d | GIVEN la herramienta de caminos con un plano de 3 puntos y un nodo seleccionado WHEN se pulsa Esc cuatro veces THEN se sigue la cadena de "volver" de herramientas (soltar el nodo, quitar el punto, pedir descartar, salir); con la herramienta cerrada y un colono seleccionado, Esc suelta la selección | Regla 15 | automático |
| CA-28 | GIVEN el campo de altura con foco WHEN se pulsan C, Espacio y 1 THEN las recibe el campo: no se abre la herramienta, el juego no se pausa y la velocidad no cambia; Intro aplica, Esc revierte sin pasar a "volver" y Tab pasa al siguiente campo | Regla 15 | automático |
| CA-28b | GIVEN el modo Terreno WHEN se pulsa Ctrl+R THEN se alterna "respetar caminos" y la inclinación no cambia; WHEN se da un paso de rueda con Ctrl THEN cambia el ancho y la distancia no cambia; con Mayús en Trazar, cambia el límite de pendiente y la distancia no cambia | Regla 15 | automático |
| CA-28c | GIVEN el cursor dentro del radio del imán WHEN se mantiene Alt y se hace clic THEN se coloca el punto sin enganche | Regla 15 | automático |
| CA-29 | GIVEN la asignación por defecto de `data/` WHEN se valida THEN cada acción de la tabla de la regla 2 de `interfaz/herramientas-de-trazado` y de la regla 19 tiene al menos una asignación o un botón | Reglas 16 y 19 | automático |
| CA-29b | GIVEN la asignación por defecto y los perfiles de `data/` WHEN se valida THEN en ningún perfil hay dos acciones del mismo nivel con la misma asignación (entrada, modificadores y gesto) | Reglas 15 y 16 | automático |
| CA-30 | GIVEN una asignación base de prueba con M en Herramientas (común) y en Terreno, que son del mismo nivel y del mismo perfil WHEN se valida THEN el arranque falla con un mensaje que nombra las dos acciones y la tecla M | Regla 16, casos límite | automático |
| CA-30b | GIVEN una asignación base de prueba con una acción sin asignación ni botón, o con un contexto o una tecla desconocidos WHEN se valida THEN el arranque falla y el mensaje nombra la acción | Regla 16 | automático |
| CA-30c | GIVEN un mod que añade una acción con la tecla G en Selección WHEN arranca el juego THEN el juego arranca, la acción del mod no tiene tecla, G sigue siendo "seguir" y hay un aviso que nombra el mod y la acción | Regla 16 | automático |
| CA-31 | GIVEN una asignación de prueba con M en Trazar y en Editar WHEN se valida THEN es válida, porque esos contextos nunca están en el mismo perfil | Reglas 15 y 16 | automático |
| CA-32 | GIVEN una partida del MVP WHEN se compara la asignación activa con la de `data/` THEN son iguales registro a registro | Regla 17 | automático |
| CA-32b | GIVEN el menú de opciones del MVP WHEN se abre THEN no hay pantalla de reasignación (qué se mira: ausencia de la opción) | Regla 17 | captura |
| CA-33 | GIVEN el modo libre de trazado, el rectángulo de la herramienta de terreno y mover un nodo en Editar WHEN se hace un clic sin mantener y luego otro THEN en cada caso el primero empieza y el segundo termina, con el mismo resultado que mantener pulsado o arrastrar | Regla 18 | automático |
| CA-33b | GIVEN un trazo en curso WHEN se hace doble clic THEN el trazo termina y no hay dos puntos en el mismo sitio | Regla 19 | automático |
| CA-34 | GIVEN una entrada simulada con código físico W y letra Z (AZERTY) WHEN se pulsa THEN la cámara avanza; GIVEN Ctrl con la tecla de letra Z (código físico W) WHEN se pulsa THEN se deshace un paso; con Ctrl y la tecla de código físico Z y letra W, no se deshace nada | Regla 20 | automático |
| CA-34b | GIVEN la distribución AZERTY WHEN se abre la ayuda THEN "desplazar adelante" aparece con el nombre "Z" | Regla 20, requisitos de interfaz | automático |
| **Casos límite** | | | |
| CA-35 | GIVEN la rueda con el cursor en el cielo WHEN se da un paso hacia dentro THEN la distancia baja hacia el pivote al 80 % de la anterior y el pivote no cambia | Casos límite | automático |
| CA-36 | GIVEN una petición de llevar la vista a A y, a mitad de vuelo, otra a B WHEN termina THEN el pivote está en B, y entre fotogramas consecutivos nunca se mueve más que en el fotograma más rápido del vuelo a A | Casos límite | automático |
| CA-36b | GIVEN una petición de llevar la vista a (5000, 2000) WHEN termina THEN el pivote está en (4000, 2000) | Casos límite | automático |
| CA-37 | GIVEN un colono seguido y seleccionado WHEN muere, y en otra prueba se retira THEN el seguimiento termina, el estado es Libre, la cámara se queda donde estaba y la selección se suelta | Casos límite | automático |
| CA-38 | GIVEN una terraformación que sube 3 m el terreno bajo la cámara, situada a 1,5 m sobre él WHEN termina el tramo y pasa `tiempo_suavizado_s` THEN la cámara está a ≥ 1,5 m sobre el terreno nuevo y nunca estuvo dentro de él; el pivote conserva su posición horizontal; si el terreno baja 3 m, el pivote baja con él | Casos límite | automático |
| CA-39 | GIVEN W y S pulsadas a la vez WHEN pasa 1 s THEN el pivote no se mueve; con A y D, tampoco | Casos límite | automático |
| CA-40 | GIVEN valores fuera de límites (pivote en (5000, 2000), distancia 9000 m, inclinación 2°) WHEN se recortan, como al cargar THEN el pivote está en (4000, 2000), la distancia en 6369 m (± 1) y la inclinación en 5° | Reglas 5 y 6, casos límite | automático |
| CA-41 | GIVEN un arrastre que empieza sobre un panel de la interfaz WHEN se mueve el ratón THEN la cámara no se mueve | Casos límite | automático |
| CA-41b | GIVEN un arrastre con el botón derecho en curso, o Alt mantenido WHEN la ventana pierde el foco THEN el estado vuelve a Libre y el imán deja de estar suspendido | Casos límite, estados | automático |
| CA-41c | GIVEN el pivote en el borde del mapa WHEN se rota para mirar hacia fuera y se hace clic fuera del mapa THEN la rotación cambia, no se selecciona nada y la herramienta activa no coloca punto | Casos límite | automático |
| CA-41d | GIVEN la misma semilla en dos partidas, una con 100 entradas de cámara y selección y otra sin ellas WHEN se avanzan los mismos ticks THEN el hash del estado de la simulación es igual | Visión general | automático |
| **Interacción con herramientas de trazado** | | | |
| CA-42 | GIVEN un plano con un problema fuera de la vista WHEN se pulsa Tab THEN la cámara vuela al problema en el tiempo de F6 y el pivote queda sobre él (± 0,1 m) | Regla 7; herramientas, regla 4 | automático |
| CA-43 | GIVEN un punto del mundo visible WHEN se proyecta a la pantalla y se pide el punto bajo el cursor en ese píxel THEN se obtiene el mismo punto (± 0,1 m a 100 m) | Regla 10 | automático |
| CA-44 | GIVEN un nodo arrastrándose en Editar WHEN se rota la cámara con Q THEN el nodo se mueve más de 0,1 m y está sobre el punto del suelo bajo el cursor; igual dibujando en modo libre y al dar un paso de rueda | Casos límite | automático |
| **Visual e interfaz** | | | |
| CA-45 | GIVEN un colono seleccionado y la cámara a 1000 m WHEN se toma una captura en escala de grises THEN se encuentra el colono por su anillo en el suelo (qué se mira: contorno y anillo legibles sin color, anillo de al menos el tamaño mínimo en píxeles) | Requisitos visuales | captura |
| CA-46 | GIVEN la cámara a `distancia_max_m` (6369 m), 90° de inclinación, 45° de rotación y el pivote en (2000, 2000) WHEN se proyectan las cuatro esquinas del mapa THEN las cuatro caen dentro de la vista | F4, regla 4 | automático |
| CA-46b | GIVEN la cámara de CA-46 WHEN se toma una captura THEN se ve el valle entero y su borde se distingue (qué se mira: el valle completo y dónde termina lo jugable) | Requisitos visuales | captura |
| CA-46c | GIVEN un barrido de zoom de 5 m a 6369 m sobre el valle WHEN se graba THEN no se ven cambios bruscos de detalle, y la vegetación seca, los caminos y el río se distinguen a cualquier distancia (qué se mira: sin saltos de escala; legible a distancia) | Requisitos visuales | captura |
| CA-47 | GIVEN cada perfil WHEN se pulsa F12 THEN la ayuda lista exactamente las acciones que pueden actuar y sus teclas, tal como están en `data/`, sin las tapadas | Requisitos de interfaz | automático |
| CA-48 | GIVEN la cámara rotada 135° WHEN se pulsa B, o la brújula THEN, en `duracion_vuelo_min_s`, la rotación es 0° (norte arriba) y el pivote, la distancia y la inclinación no cambian | Requisitos de interfaz | automático |
