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

- **Automático:** tests de la lógica de la cámara (su estado: pivote, distancia, rotación, inclinación), de la selección y de la asignación, con un terreno de prueba y una entrada simulada. No necesitan la simulación más que para leer alturas y objetos.
- **Captura:** lo visual, revisado por el usuario con la lista "qué se mira".
- **Valores:** salvo que se diga otra cosa, los valores iniciales de Parámetros; terreno de prueba llano a 100 m sin agua, en un mapa de 4000 m; vista de 1920 × 1080 píxeles lógicos.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|----|--------------------------------|-------|------|
| **Cámara** | | | |
| CA-01 | GIVEN la cámara en cualquier estado WHEN se lee su estado THEN tiene pivote sobre el terreno, distancia, rotación e inclinación, y cambiar uno con su control no cambia los otros tres | Regla 1 | automático |
| CA-02 | GIVEN la distancia a 200 m WHEN se mantiene W durante 1,0 s THEN el pivote avanza 100 m (± 1) en la dirección de la vista proyectada sobre el terreno; a 20 m, 10 m | Regla 2, F1 | automático |
| CA-03 | GIVEN un punto del terreno bajo el cursor WHEN se arrastra con el botón derecho 200 px THEN ese mismo punto sigue bajo el cursor (± 1 px) al soltar | Regla 2 | automático |
| CA-04 | GIVEN el cursor quieto WHEN se pulsa y suelta el botón derecho moviéndolo 3 px (`umbral_arrastre_px` = 4) THEN se ejecuta "volver" y la cámara no se mueve; con 5 px es un arrastre y no hay "volver" | Reglas 2 y 15 | automático |
| CA-05 | GIVEN `desplazamiento_borde` desactivado WHEN el cursor está a 2 px del borde durante 1 s THEN la cámara no se mueve; activado, se desplaza | Regla 2 | automático |
| CA-06 | GIVEN un arrastre con el botón central que empieza sobre el punto P del terreno WHEN se mueve 100 px en horizontal THEN la rotación cambia 25° (`sensibilidad_orbita_grados_px` = 0,25), P es el nuevo pivote y su posición no cambia | Regla 3 | automático |
| CA-07 | GIVEN la inclinación en 10° WHEN se mantiene F hasta el tope THEN la inclinación se queda en `inclinacion_min_grados` (5°); con R hasta el tope, en 90° | Regla 3 | automático |
| CA-08 | GIVEN la distancia en 100 m WHEN se da un paso de rueda hacia dentro THEN la distancia es 80 m (± 0,01) y el punto bajo el cursor sigue bajo el cursor (± 1 px); hacia fuera, 125 m | Regla 4, F2 | automático |
| CA-09 | GIVEN la distancia en 6 m WHEN se dan 3 pasos hacia dentro THEN la distancia es 5 m (`distancia_min_m`); a 4500 m y 3 pasos hacia fuera, 5000 m | F2 | automático |
| CA-10 | GIVEN el pivote a 10 m del borde del mapa WHEN se desplaza 100 m hacia fuera THEN el pivote queda en el borde | Regla 5 | automático |
| CA-11 | GIVEN la cámara a 3 m sobre el suelo WHEN se acerca hasta la distancia mínima con inclinación de 5° THEN su altura sobre el terreno nunca baja de 1,5 m (`altura_min_sobre_suelo_m`) | Regla 5 | automático |
| CA-12 | GIVEN una loma de 30 m entre la cámara y el pivote WHEN se rota hasta que la loma queda en medio THEN la cámara se acerca al pivote hasta tener la línea de vista libre y nunca queda dentro del terreno | Regla 5 | automático |
| CA-13 | GIVEN un punto con 0,8 m de agua WHEN la cámara se acerca a ras de la superficie THEN queda a ≥ 1,5 m sobre la superficie del agua, no sobre el lecho | Regla 5 | automático |
| CA-14 | GIVEN una partida nueva con el punto de inicio en (1800, 2100) WHEN empieza THEN el pivote está en (1800, 2100), la distancia es 150 m y la inclinación 45° | Regla 6 | automático |
| CA-15 | GIVEN una posición guardada (pivote, distancia, rotación, inclinación) WHEN se carga la partida THEN la cámara tiene esos cuatro valores | Regla 6 | automático |
| CA-16 | GIVEN una petición de llevar la vista a un punto a 1000 m WHEN pasan 0,5 s (`duracion_transicion_s`) THEN el pivote está en el punto, con la misma rotación, inclinación y distancia que antes | Regla 7 | automático |
| CA-17 | GIVEN un vuelo en curso WHEN el jugador pulsa W THEN el vuelo se interrumpe y la cámara queda en estado Libre donde estaba | Regla 7, estados | automático |
| CA-18 | GIVEN un colono seleccionado que camina WHEN se pulsa G y pasan 5 s THEN el pivote está sobre el colono en cada fotograma; al hacer zoom sigue siguiéndolo; al pulsar W, deja de seguirlo | Regla 8, estados | automático |
| CA-19 | GIVEN el juego en pausa WHEN se mantiene W durante 1 s a 200 m THEN el pivote avanza 100 m, igual que sin pausa | Regla 9 | automático |
| CA-20 | GIVEN el cursor sobre el punto (500, 500) del terreno a 100 m de distancia WHEN se piden el punto y los metros por píxel THEN el punto es (500, 500) (± 0,1 m) y los metros por píxel son 0,086 (± 0,002) | Regla 10, F3 | automático |
| CA-21 | GIVEN el cursor sobre el cielo WHEN se pide el punto bajo el cursor THEN la respuesta es "fuera del mapa" | Regla 10, casos límite | automático |
| **Selección** | | | |
| CA-22 | GIVEN ninguna herramienta activa y el cursor sobre una planta WHEN se mira THEN la planta tiene el contorno de resaltado; al salir el cursor, lo pierde | Regla 11 | automático + captura |
| CA-23 | GIVEN un colono sobre un camino sobre una planta WHEN se hace clic 4 veces en el mismo punto THEN se seleccionan, por orden, el colono, el camino, la planta y el sitio, y cada vez se abre la ficha correspondiente | Regla 12 | automático |
| CA-24 | GIVEN un colono seleccionado WHEN se pulsa "volver" THEN no queda nada seleccionado y la ficha se cierra | Regla 13 | automático |
| CA-25 | GIVEN la herramienta de caminos activa WHEN se hace clic sobre un colono THEN no se selecciona el colono; actúa la herramienta | Regla 14 | automático |
| CA-26 | GIVEN el cursor sobre dos colonos WHEN se arrastra una caja con el botón izquierdo THEN no se seleccionan varios: no existe selección múltiple | Regla 12 | automático |
| **Asignación** | | | |
| CA-27 | GIVEN la herramienta de caminos activa en Editar y nada seleccionado fuera de ella WHEN se pulsa Supr con un nodo seleccionado THEN se borra el nodo (Editar), no se cancela ningún encargo (Selección) | Regla 15 | automático |
| CA-28 | GIVEN el campo de altura con foco WHEN se pulsa C THEN la tecla la recibe el campo, que sigue con el foco, y no se abre la herramienta de caminos | Regla 15 | automático |
| CA-29 | GIVEN la asignación por defecto de `data/` WHEN se valida al arrancar THEN cada acción de la tabla de la regla 2 de herramientas de trazado y de la regla 19 tiene al menos una tecla, y no hay ningún conflicto entre contextos activos a la vez | Reglas 16 y 19 | automático |
| CA-30 | GIVEN una asignación de prueba con M en Cámara y en Trazar a la vez WHEN se valida THEN el arranque falla con un mensaje que nombra las dos acciones y la tecla M | Regla 16, casos límite | automático |
| CA-31 | GIVEN una asignación de prueba con M en Trazar y en Editar WHEN se valida THEN es válida, porque esos contextos nunca están activos a la vez | Regla 15 | automático |
| CA-32 | GIVEN una partida del MVP WHEN se recorren todas las acciones con nombre THEN no hay ninguna acción ni pantalla de reasignación, y la asignación activa es idéntica a la de `data/` | Regla 17 | automático |
| CA-33 | GIVEN el modo libre de trazado WHEN se hace un clic sin mantener y luego otro THEN el primero empieza el trazo y el segundo lo termina, con el mismo resultado que mantener pulsado | Regla 18 | automático |
| CA-34 | GIVEN una distribución AZERTY WHEN se pulsa la tecla física que en QWERTY es W THEN la cámara avanza | Casos límite | automático |
| **Casos límite** | | | |
| CA-35 | GIVEN la rueda hacia el cielo WHEN se da un paso hacia dentro THEN la distancia baja hacia el pivote (80 % de la anterior) | Casos límite | automático |
| CA-36 | GIVEN dos peticiones de llevar la vista a A y luego, a mitad de vuelo, a B WHEN termina THEN el pivote está en B | Casos límite | automático |
| CA-37 | GIVEN un colono seguido WHEN muere THEN el seguimiento termina, el estado es Libre y la cámara se queda donde estaba; la selección se suelta | Casos límite | automático |
| CA-38 | GIVEN una terraformación que sube 3 m el terreno bajo la cámara, situada a 1,5 m sobre él WHEN termina el tramo THEN la cámara sube y sigue a ≥ 1,5 m; el pivote conserva su posición horizontal | Casos límite | automático |
| CA-39 | GIVEN W y S pulsadas a la vez WHEN pasa 1 s THEN el pivote no se mueve | Casos límite | automático |
| CA-40 | GIVEN una posición guardada con el pivote fuera del mapa y la distancia en 9000 m WHEN se carga THEN el pivote está en el borde y la distancia en 5000 m | Casos límite | automático |
| CA-41 | GIVEN un arrastre que empieza sobre un panel de la interfaz WHEN se mueve el ratón THEN la cámara no se mueve | Casos límite | automático |
| **Interacción con herramientas de trazado** | | | |
| CA-42 | GIVEN un plano con un problema fuera de la vista WHEN se pulsa Tab THEN la cámara vuela al problema en 0,5 s y lo deja en el centro | Regla 7; herramientas, regla 4 | automático |
| CA-43 | GIVEN la cámara a 10 m y luego a 2000 m de un camino WHEN herramientas de trazado calcula el radio del imán con F3 THEN el radio es 2 m y 5 m (`separacion_nodos_min_m` y `distancia_iman_max_m`) | F3; herramientas, regla 11 y CA-36 | automático |
| CA-44 | GIVEN un nodo arrastrándose en Editar WHEN se rota la cámara con Q THEN el nodo sigue al punto del terreno bajo el cursor | Casos límite | automático |
| **Visual** | | | |
| CA-45 | GIVEN un colono seleccionado y la cámara a 1000 m WHEN se toma una captura en escala de grises THEN se encuentra el colono por su anillo en el suelo (qué se mira: contorno y anillo legibles sin color) | Requisitos visuales | captura |
| CA-46 | GIVEN la cámara a `distancia_max_m` con inclinación de 90° WHEN se toma una captura THEN se ve el mapa de 4 km entero y su borde se distingue (qué se mira: el valle completo y dónde termina lo jugable) | Reglas 4 y 5, requisitos visuales | captura |
| CA-47 | GIVEN cualquier contexto WHEN se pulsa F12 THEN la ayuda lista exactamente las acciones activas y sus teclas, tal como están en `data/` | Requisitos de interfaz | automático |
| CA-48 | GIVEN la cámara rotada 135° WHEN se pulsa B THEN la rotación es 0° (norte arriba) y el pivote no cambia | Requisitos de interfaz | automático |
