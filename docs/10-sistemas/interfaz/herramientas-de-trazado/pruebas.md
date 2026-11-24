---
titulo: Pruebas — Herramientas de trazado
sistema: interfaz/herramientas-de-trazado
estado: borrador
fecha: 2026-11-23
relacionados:
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/logistica/caminos/pruebas.md
  - docs/10-sistemas/mundo/terraformacion/pruebas.md
  - docs/10-sistemas/interfaz/camara-y-controles/pruebas.md
---

# Pruebas — Herramientas de trazado (base)

Solo cubren la base (caminos y terreno). Las reglas de construcción se prueban en las pruebas de `logistica/caminos` y `mundo/terraformacion`; la asignación de teclas y su resolución por contexto, en las de `interfaz/camara-y-controles`. Aquí se prueba que la herramienta declara sus acciones, muestra las reglas, las respeta y envía los comandos correctos.

- **Automático:** tests de la lógica de la herramienta (estado, historial, imán, modelo de vista, comandos enviados) y de la consulta de vista previa. Los motivos, anuncios y estados se comprueban por su código y sus parámetros, no por el texto traducido.
- **Proyección:** lo que depende de la cámara usa una proyección falsa de `interfaz/camara-y-controles` (regla 10) con parámetros fijos: cenital con una escala dada en metros por píxel, salvo que el criterio diga otra cosa (por ejemplo, anisótropa).
- **Consulta:** los criterios de "calculando" usan un puerto de consulta falso cuyo resultado se entrega cuando el test lo indica.
- **Captura:** lo puramente visual, revisado por el usuario con la lista "qué se mira" de cada caso.
- **Obras:** mientras `construccion/obras` no exista, los criterios que necesitan el estado de una obra (empezada o no, en obra) usan un doble de test del puerto de obras. El modo de validación tiene sus propios criterios (CA-26 y CA-27).
- **Valores:** salvo que se diga otra cosa, los valores iniciales de `data/` de esta especificación, de caminos, de terraformación y de cámara, sobre terreno llano de grava a 100,00 m, sin agua ni plantas. Las fronteras en grados o en metros se comprueban con `tolerancia_geometrica_m` o con 0,01° de margen.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|----|--------------------------------|-------|------|
| **Plano y estados** | | | |
| CA-01 | GIVEN un plano de caminos de 3 puntos WHEN se inspecciona la simulación THEN su hash de estado es igual al de antes de dibujar y se han enviado 0 comandos | Regla 1 | automático |
| CA-02 | GIVEN un plano de caminos terminado con 3 puntos WHEN se hace clic en terreno libre, lejos de todo imán THEN el plano tiene un segundo trazo y sigue habiendo 1 plano de caminos | Regla 1, estados | automático |
| CA-02b | GIVEN un trazo en Trazar WHEN se cambia a Editar y se mueve un nodo de ese trazo, y después a Sendero y se convierte un sendero THEN hay 1 plano de caminos con las tres cosas; al confirmar se envía 1 comando | Reglas 1, 10 y 15 | automático |
| CA-03 | GIVEN un plano de caminos y otro de terreno sin confirmar WHEN se cambia de una herramienta a otra y se vuelve THEN los dos planos son iguales a los de antes | Regla 7 | automático |
| CA-03b | GIVEN el CA-03 WHEN se deshacen 2 pasos tras volver THEN el plano es el mismo que si se hubieran deshecho antes de cambiar (historial intacto) | Regla 7 | automático |
| CA-03c | GIVEN el CA-03 WHEN se cambia de herramienta THEN no aparece ningún diálogo y el selector marca la herramienta con plano pendiente | Regla 7 | automático |
| CA-03d | GIVEN un plano de caminos pendiente y la herramienta de terreno activa WHEN se mira el mundo y se hace clic sobre el plano de caminos THEN se ve con la marca "pendiente" y el clic no lo cambia (dibuja en terreno) | Regla 7 | automático + captura (qué se mira: el plano tenue y su marca) |
| CA-04 | GIVEN un plano de caminos y otro de terreno sin confirmar WHEN se guarda a mano THEN aparece 1 diálogo con confirmar, descartar y seguir; "seguir" no guarda y no cambia ningún plano | Regla 7 | automático |
| CA-04b | GIVEN el CA-04 con el plano de terreno con 1 problema WHEN se elige confirmar THEN se confirma solo el de caminos y el de terreno sigue pendiente con su problema a la vista | Regla 7 | automático |
| CA-05 | GIVEN un plano sin confirmar WHEN salta el autoguardado THEN no aparece ningún diálogo y el archivo es idéntico al de guardar sin plano; al cargarlo, la herramienta no tiene plano | Regla 7, casos límite | automático |
| CA-06 | GIVEN un plano con un tramo recto de 20 m de 100 a 101 m WHEN el último punto se mueve a 102 m THEN la pendiente mostrada pasa de 2,86° a 5,71° | Regla 1 | automático |
| CA-07 | GIVEN el cursor en P WHEN llegan 10 movimientos de ratón que dan el mismo punto resuelto THEN se lanzan 0 consultas; WHEN el punto resuelto pasa a P′ THEN 1; WHEN cambia una opción THEN 1; WHEN la cámara se mueve con el cursor quieto y cambia el punto bajo el cursor THEN 1 | Reglas 1 y 11 | automático |
| CA-07b | GIVEN un plano a la vista WHEN sube el agua de un cruce del plano THEN se lanza 1 consulta y la vista muestra la validez nueva | Casos límite | automático |
| CA-08 | GIVEN un plano terminado WHEN se hace Ctrl+clic sobre uno de sus nodos THEN queda seleccionado (estado Seleccionando) y no se añade ningún punto; igual sobre un nodo de un camino construido | Reglas 11 y 12, estados | automático |
| CA-08c | GIVEN Trazar sin nodo bajo el cursor, la herramienta de terreno sin encargo bajo el cursor, o Sendero WHEN se hace Ctrl+clic THEN no se coloca punto, no cambia la selección y, en Trazar y en terreno, un mensaje breve dice por qué (una fila por caso) | Regla 2 | automático |
| CA-08b | GIVEN un plano terminado con un trazo de 3 nodos WHEN se hace clic (sin Ctrl) en su último nodo THEN el trazo se prolonga desde él (estado Dibujando, 3 nodos); WHEN se hace clic en su nodo central THEN empieza un trazo nuevo unido a él (nodo de 3 ramas) | Regla 11, estados | automático |
| CA-09 | GIVEN un trazo de un solo punto y ningún otro trazo WHEN se termina THEN se descarta sin preguntar y el estado es Sin plano | Casos límite, estados | automático |
| CA-09b | GIVEN un área de 3,99 m² y otra de 4,00 m² (`area_min_m2` = 4) WHEN se terminan THEN la primera se descarta y la segunda se conserva | Casos límite | automático |
| CA-09c | GIVEN un plano con un trazo terminado y un trazo nuevo de un solo punto WHEN se termina el nuevo THEN se descarta y el estado es Plano, con el primer trazo intacto | Estados | automático |
| CA-09d | GIVEN un trazo en curso de 3 puntos WHEN se pulsa confirmar, sin problemas THEN el trazo se termina y se envía 1 comando con 3 nodos | Regla 4, estados | automático |
| **Validez y confirmación** | | | |
| CA-10 | GIVEN una curva de radio 3 m con `radio_curva_min_m` = 5 WHEN se dibuja THEN esa parte es "ajustada" con radio ≥ 5,00 m, la forma original de radio 3 m como silueta y el motivo `radio_minimo`; con radio 5,00 m es "construible" | Regla 3 | automático |
| CA-11 | GIVEN `pendiente_max_grados` = 15 y rasante fija sin límite WHEN un tramo de 20 m tiene 15,01° THEN es "no construible" con el motivo `pendiente_max`; con 14,99° es "construible" | Regla 3 | automático |
| CA-11b | GIVEN rasante fija con límite de 8°, un tramo de 50 m y el terreno del segundo nodo 10 m más alto WHEN el segundo nodo está libre THEN es "ajustada" con el nodo a 7,03 m (± 0,01) sobre el primero; WHEN el segundo nodo es una unión con un camino existente THEN es "no construible" con el motivo `limite_jugador` | Regla 3 | automático |
| CA-11c | GIVEN "seguir el terreno" con límite de 8° WHEN el perfil suavizado tiene 10° en una parte THEN esa parte es "no construible" con el motivo `limite_jugador` y el resto es construible | Regla 3 | automático |
| CA-12 | GIVEN cada causa de la tabla de la regla 3, una por caso WHEN aparece en un plano THEN la parte tiene la clase de la tabla y su código de motivo | Regla 3 | automático (parametrizado) |
| CA-12b | GIVEN una parte de cada clase WHEN se mira su representación THEN cada clase tiene una combinación distinta de contorno, patrón e icono (construible: contorno continuo; ajustada: silueta discontinua y etiqueta; con aviso: triángulo; no construible: rayado e icono de prohibido) | Regla 3, requisitos visuales | automático + captura (qué se mira: las cuatro se distinguen en escala de grises) |
| CA-12c | GIVEN una parte con un ajuste de radio y falta de madera WHEN se dibuja THEN su clase es "con aviso" y muestra los dos motivos | Regla 3 | automático |
| CA-13 | GIVEN un plano con 2 partes no construibles A (trazo 1, tramo 1) y B (trazo 1, tramo 3) y 1 aviso WHEN se pulsa "siguiente problema" 3 veces THEN la vista va a A, B y A | Regla 4 | automático |
| CA-13b | GIVEN el CA-13 WHEN se mira el botón THEN problemas = 2 y avisos = 1; con 0, 1 y 2 de cada uno el texto concuerda en número | Regla 4 | automático |
| CA-13c | GIVEN el CA-13 WHEN se pulsa confirmar THEN no se envía nada y la vista va a A | Regla 4 | automático |
| CA-13d | GIVEN 3 tramos seguidos no construibles en el trazo 2 y 1 en el trazo 1 WHEN se cuentan THEN problemas = 2 y el primero es el del trazo 1 | Regla 4 | automático |
| CA-13e | GIVEN un plano con 0 problemas y 2 avisos WHEN se pulsa "siguiente problema" 3 veces THEN la vista va al aviso 1, al 2 y al 1 | Regla 4 | automático |
| CA-14 | GIVEN un plano sin partes no construibles, con 1 aviso, y la validez igual a la mostrada WHEN se confirma THEN se envía exactamente un comando con la geometría literal del jugador (radio 3 m sin ajustar), sus alturas y cruces, en metros y con identificadores y sin ningún valor en píxeles, y la herramienta queda sin plano | Regla 4, estados | automático |
| CA-15 | GIVEN un plano válido a la vista WHEN entre la última vista y la confirmación cambia (a) la clase de un cruce por el agua, (b) el coste necesario o (c) el código de motivo de una parte THEN no se envía nada, la vista va a la primera diferencia y la marca, y el mensaje sigue hasta la siguiente confirmación; WHEN se confirma otra vez sin más cambios THEN se envía; WHEN solo cambia el número dentro de un motivo ("margen escaso: 0,7 m" → "0,8 m") THEN se envía a la primera | Regla 4, casos límite | automático (parametrizado) |
| CA-15b | GIVEN un plano válido con el aviso "madera: necesita 2,0 m³, hay 0,5 m³" WHEN las existencias pasan a 0,8 m³ antes de confirmar THEN el comando se envía y el resumen muestra 0,8 | Regla 4 | automático |
| CA-15c | GIVEN un plano con la vista "calculando" (consulta falsa sin entregar) WHEN se pulsa confirmar THEN el estado es Confirmando, el botón dice "comprobando…" y no se envía nada; al llegar el resultado de la instantánea, se muestra y no se envía (la vista estaba calculando); WHEN se confirma otra vez sin cambios THEN se envía; GIVEN la consulta falsa que falla WHEN se confirma THEN no se envía y se ve "no se ha podido comprobar el plano" | Reglas 4 y 11 | automático |
| CA-16 | GIVEN 100 m de camino de tierra de 2 m más una pasarela de 10 m a 1 m de altura sobre la orilla más alta (110 m de trazo; sin la terraformación de los accesos, que la F5 de caminos suma aparte) WHEN se dibuja THEN el resumen muestra 150 h (± 0,01) y 2,0 m³ de madera (± 0,001), igual que la F5 de caminos con la misma entrada; con la pasarela a 3 m, 170 h y 3,0 m³ | Regla 5 | automático |
| CA-17 | GIVEN el CA-16 con 0,5 m³ de madera en la colonia WHEN se dibuja THEN el resumen tiene la línea (madera, necesita 2,0, hay 0,5), el plano contiene `material_insuficiente` y `nivel_estacional` (2 avisos) y se puede confirmar; con 2,0 m³, solo `nivel_estacional`; con 1,999 m³, vuelve `material_insuficiente` | Regla 5, casos límite | automático |
| CA-17b | GIVEN el CA-17 a la vista con 0,5 m³ de madera WHEN al pulsar confirmar la colonia ya tiene 2,0 m³ (o el agua cambia el margen de la pasarela de "sin aviso" a "margen escaso") THEN la revalidación no rebota y el comando se envía; y si en cambio una parte pasa a no construible, no se envía y la vista va a ella | Regla 4 (revalidación) | automático |
| CA-17c | GIVEN un nivelar que corta 10 m³ de grava y 2 m³ de roca y retira 3 plantas WHEN se dibuja THEN el resumen muestra el balance por sustrato, la piedra producida y 3 plantas, con los valores de las pruebas de terraformación para la misma entrada | Regla 5 | automático |
| CA-18 | GIVEN un excavar de 10 × 10 m con cota objetivo 95,00 sobre terreno llano a 90,00 WHEN se dibuja THEN el resumen dice "este plano no cambia nada", el botón cuenta 1 problema y confirmar no envía nada; con objetivo 90,00, igual; con 89,99, cambia y se puede confirmar | Reglas 3 y 5 | automático |
| **Deshacer, cancelar, pausa y validación** | | | |
| CA-19 | GIVEN un plano de 5 puntos WHEN se deshace 2 veces y se rehace 1 THEN quedan 4 puntos; si después se coloca un punto, rehacer ya no hace nada | Regla 6 | automático |
| CA-19b | GIVEN un plano WHEN se hace, por separado, cada paso de la regla 6 (punto, trazo libre, terminar trazo, altura, opción, arrastre, edición) y se deshace 1 vez THEN el plano vuelve al estado anterior a ese paso; activar el imán, seleccionar y cambiar de subherramienta no se deshacen | Regla 6 | automático (parametrizado) |
| CA-19c | GIVEN el plano vacío WHEN se deshace THEN no pasa nada | Regla 6 | automático |
| CA-19d | GIVEN un punto enlazado a un nodo del mundo, deshecho WHEN ese nodo desaparece del mundo y se rehace THEN el punto vuelve a su posición en metros, sin enlace, y se revalida | Regla 6 | automático |
| CA-20 | GIVEN un trazo libre de 30 puntos WHEN se deshace 1 vez THEN desaparece el trazo entero | Regla 6 | automático |
| CA-20b | GIVEN un trazo de ancho 2 m WHEN se cambia el ancho a 3 m y se colocan 2 puntos más THEN los tramos anteriores siguen de 2 m y los nuevos son de 3 m | Regla 6 | automático |
| CA-21 | GIVEN un plano de caminos A confirmado sin empezar y un plano B en curso WHEN se pulsa "deshacer paso" THEN solo cambia B | Regla 6 | automático (doble de obras) |
| CA-21b | GIVEN el CA-21 WHEN se pulsa "cancelar último plano confirmado" con la herramienta de caminos THEN abre un diálogo con la longitud de A y, al aceptarlo, envía su cancelación (al rechazarlo, nada); con la herramienta de terreno, sin planos de terreno confirmados, no se ofrece | Regla 6 | automático (doble de obras) |
| CA-22 | GIVEN un plano confirmado con una planta ya retirada WHEN se mira la herramienta THEN "cancelar último plano confirmado" no se ofrece | Regla 6 | automático (doble de obras) |
| CA-22b | GIVEN el CA-22 WHEN se abre su ficha (en Editar, al seleccionar el camino) THEN ofrece cancelar con el texto `lo_hecho_se_queda` | Reglas 6 y 15 | automático (doble de obras) |
| CA-23 | GIVEN un plano confirmado con un colono asignado y en camino, sin efectos irreversibles WHEN se cancela THEN la cancelación se envía y se acepta | Regla 6 | automático (doble de obras) |
| CA-24 | GIVEN una cancelación enviada que la simulación rechaza porque el plano acaba de empezar WHEN llega el rechazo THEN se muestra el motivo `ya_empezado` | Regla 6, casos límite | automático (doble de obras) |
| CA-24b | GIVEN un encargo sin terminar WHEN, sin herramienta, se selecciona y se pulsa Supr THEN se abre el diálogo de cancelarlo y, al aceptarlo, se envía su cancelación (al rechazarlo, nada); WHEN la herramienta de terreno está activa y se pulsa Supr THEN no se envía nada; WHEN se hace Ctrl+clic sobre él THEN se abre su ficha con el botón de cancelar | Reglas 2, 6 y 26 | automático (doble de obras) |
| CA-25 | GIVEN el juego en pausa y obras activo WHEN se traza y se confirma un plano THEN el comando se acepta, el plano se ve "en cola" y no empieza hasta reanudar; tras reanudar, mientras la obra no ha empezado, se ve "confirmado, sin empezar" | Regla 8 | automático (doble de obras; tick de aplicación pendiente de ADR) |
| CA-26 | GIVEN el modo de validación WHEN se confirma un plano THEN se aplica en el tick siguiente y no se ofrece cancelarlo | Regla 8 | automático |
| CA-27 | GIVEN el modo de validación y el juego en pausa WHEN se confirma un plano THEN el estado no cambia hasta reanudar, y en el primer tick tras reanudar está aplicado | Regla 8 | automático |
| **Opciones y acciones** | | | |
| CA-28 | GIVEN la herramienta de caminos con cada opción recordada cambiada (subherramienta, modo en planta, modo en alzado, límite, ancho; en terreno: forma, borde, material) WHEN se sale de la herramienta y se vuelve a abrir THEN conserva todas | Regla 9 | automático (parametrizado) |
| CA-29 | GIVEN el imán (caminos) o "respetar caminos" (terreno) desactivado WHEN se sale de la herramienta y se vuelve a abrir THEN está activado; WHEN en lugar de salir se cambia a la otra herramienta y se vuelve THEN sigue desactivado | Reglas 9, 11 y 22 | automático (parametrizado) |
| CA-30 | GIVEN la tabla de acciones de la regla 2 con su contexto y su condición WHEN se compara con la asignación de `data/` de cámara y controles THEN cada acción existe allí con ese contexto y esa condición | Regla 2 | automático |
| CA-30b | GIVEN la herramienta WHEN se inspeccionan sus entradas THEN solo consume nombres de acción y no referencia ninguna tecla ni botón | Regla 2 (cámara, regla 17) | automático (arquitectura) |
| CA-30c | GIVEN Editar sin nada seleccionado WHEN se hace clic en terreno vacío THEN no se coloca ningún punto (la condición de "colocar punto" no se cumple) | Regla 2 | automático |
| CA-31 | *Diferido a `partida/opciones-y-mods`:* cambiar la asignación a mitad de un trazo. No se puede ejecutar en el MVP (cámara, regla 17). | Casos límite | — |
| CA-32 | GIVEN Trazar con un trazo en curso de 3 puntos, sin otros trazos, y un nodo seleccionado WHEN se pulsa "volver" 5 veces THEN se suelta el nodo; se quita el punto 3; el 2; el 1 (Sin plano); y se sale de la herramienta | Regla 2b, estados | automático |
| CA-32b | GIVEN un plano terminado con 2 trazos y nada seleccionado WHEN se pulsa "volver" THEN se sale de la herramienta sin diálogo; al volver a abrirla, el plano está igual | Reglas 2b y 7 | automático |
| CA-32c | GIVEN un trazo de 2 puntos, un nodo seleccionado y el cuentagotas armado WHEN se pulsa Esc 3 veces THEN la 1.ª desarma el cuentagotas (el nodo sigue seleccionado), la 2.ª suelta el nodo y la 3.ª quita el punto 2 | Reglas 2b y 2c | automático |
| CA-32e | GIVEN un trazo de 2 puntos y un nodo seleccionado WHEN se hace clic derecho 3 veces (moviendo 3 px cada vez) THEN el 1.º suelta el nodo y los otros dos no hacen nada: el trazo sigue con 2 puntos y la herramienta sigue activa; con Esc, quitarían puntos | Regla 2b | automático |
| CA-32f | GIVEN Editar con un nodo arrastrándose WHEN se pulsa Esc THEN el arrastre se cancela, el nodo vuelve a su posición, sigue seleccionado y no hay paso de deshacer; WHEN en su lugar se hace clic derecho THEN no pasa nada y el arrastre sigue | Reglas 2b y 15; cámara, regla 15 | automático |
| CA-32d | GIVEN un plano con contenido WHEN se pulsa "descartar" THEN se pide confirmación; al aceptarla, Sin plano; al rechazarla, el plano sigue | Regla 7 | automático |
| CA-33 | GIVEN el selector de tipo en el MVP WHEN se abre THEN las opciones ofrecidas son exactamente {camino de tierra} | Regla 10 | automático |
| CA-34 | GIVEN el campo de altura con foco WHEN se escribe "120,5" e Intro THEN la altura es 120,50 y el campo suelta el foco; con "120.5", igual; con "−5", −5,00 | Requisitos de interfaz | automático |
| CA-34b | GIVEN el campo con foco WHEN se pulsan C, Espacio y Ctrl+Z THEN ninguna acción se ejecuta y el texto no cambia (solo admite dígitos, signo y separador) | Requisitos de interfaz | automático |
| CA-34c | GIVEN el campo con foco y el valor 100 WHEN se escribe "", "1,2,3" o se pega una cadena de 400 dígitos y se pulsa Intro THEN se rechaza con un mensaje, el campo conserva el foco y el valor sigue en 100; WHEN se pulsa Esc THEN vuelve a 100, suelta el foco y el plano sigue | Requisitos de interfaz | automático |
| CA-34d | GIVEN un nodo sobre terreno a 100 m WHEN se escribe 5000 THEN se acepta y el resumen muestra su coste y sus taludes | Casos límite | automático |
| **Herramienta de caminos** | | | |
| CA-35 | GIVEN Trazar y un camino existente WHEN se hace clic sobre él THEN se empieza un trazo con unión en T | Regla 10 | automático |
| CA-35b | GIVEN Editar y el mismo camino WHEN se hace clic sobre él THEN queda seleccionado y se ven sus nodos y su ficha | Reglas 10 y 15 | automático |
| CA-35c | GIVEN Sendero WHEN se hace clic sobre un sendero THEN se marca un punto; fuera de un sendero, no se marca nada y aparece el motivo `sin_sendero` | Reglas 10 y 14 | automático |
| CA-36 | GIVEN proyección cenital de 0,25 m/px y un nodo WHEN el cursor está a 11, 12 y 13 px THEN engancha, engancha y no engancha | Regla 11 | automático |
| CA-36b | GIVEN proyección cenital de 0,10 m/px WHEN el nodo está a 1,9 m (19 px) THEN engancha por el mínimo en metros; a 2,1 m (21 px), no | Regla 11 | automático |
| CA-36c | GIVEN proyección cenital de 1 m/px WHEN el nodo está a 4,9 m (4,9 px) THEN engancha; a 5,1 m (5,1 px), no, por el máximo en metros | Regla 11 | automático |
| CA-36d | GIVEN una proyección anisótropa de 0,25 m/px en horizontal y 0,5 m/px en vertical WHEN un nodo está a 4 m en horizontal (16 px) y otro a 4 m en vertical (8 px) THEN el primero no engancha y el segundo sí | Regla 11 | automático |
| CA-37 | GIVEN el cursor sin punto bajo él (cielo) WHEN se hace clic THEN no hay imán, ni fantasma, ni punto | Regla 11 | automático |
| CA-38 | GIVEN 0,25 m/px, un nodo a 2,5 m y un tramo a 1 m del cursor, los dos dentro del radio WHEN se resuelve el imán THEN gana el nodo; con dos nodos a 1,0 y 1,5 m, el de 1,0; con dos nodos a la misma distancia, el de identificador menor | Regla 11 | automático |
| CA-38b | GIVEN 0,10 m/px, un nodo N en (0,0) de un camino recto sobre el eje x y el cursor en (1,9; 1,5) WHEN se resuelve el imán THEN el enganche es N (el pie sobre el tramo quedaría a 1,9 m de N) | Regla 11, I5 | automático |
| CA-38c | GIVEN un trazo en curso cuyo último nodo está en P WHEN se hace clic a 1,9 m de P THEN no se coloca punto y aparece el motivo `separacion_nodos`; a 2,0 m, sí | Regla 11, casos límite | automático |
| CA-39 | GIVEN el cursor dentro del radio de un nodo WHEN se mantiene "suspender imán" THEN no se pega | Regla 11 | automático |
| CA-39b | GIVEN la herramienta de caminos recién abierta WHEN se mira la opción de imán THEN está activada | Reglas 9 y 11 | automático |
| CA-39c | GIVEN un camino de 1,5 m de ancho, 0,25 m/px y el cursor a 1,0 m de su eje (fuera de su banda) WHEN se hace clic con el imán activado THEN el nodo nuevo está sobre el eje y se crea la unión en T; con el imán desactivado, el nodo queda en la posición del cursor y no hay unión | Regla 11 | automático |
| CA-39f | GIVEN el imán desactivado WHEN se hace clic sobre el eje de un camino THEN se crea la unión en T | Regla 11 | automático |
| CA-39d | GIVEN un trazo con su último nodo colocado, en cada modo en planta (recto, curva tangente, tres puntos, libre) y en cada modo en alzado WHEN el cursor pasa por 20 posiciones, con y sin enganche, y en cada una se hace clic en una copia del plano y se consulta THEN el fantasma coincide con el resultado de la consulta tras el clic: mismos polígonos (también los del tramo anterior y los del camino existente que cambian), la misma unión, la misma pendiente y la misma clase | Regla 11 | automático (modo libre pendiente del ADR de suavizado) |
| CA-39e | GIVEN un camino fantasma construible, uno no construible y uno enganchado WHEN se toma una captura THEN se distinguen de los tramos ya colocados y muestran su marca de validez (qué se mira: contorno distinto, validez legible en escala de grises, sin zonas más oscuras donde el fantasma toca el plano) | Requisitos visuales | captura |
| CA-39g | GIVEN la consulta falsa sin entregar WHEN el cursor se mueve THEN la geometría del fantasma se actualiza en el mismo fotograma, se ve el icono y el texto "calculando" y no hay motivos ni iconos de prohibido sobre la geometría nueva; GIVEN una consulta falsa que tarda 3 fotogramas WHEN el cursor se mueve sin parar durante 60 fotogramas THEN se lanzan consultas solo cuando termina la anterior (nunca dos a la vez), cada una con el último punto, y llegan al menos 15 resultados; WHEN el cursor se para THEN el resultado del punto final llega en como mucho 2 consultas | Regla 11, requisitos visuales | automático |
| CA-39i | GIVEN una consulta falsa que falla WHEN se mueve el cursor THEN la vista muestra "no se ha podido comprobar el plano" con icono, la validez queda desconocida y el resumen está en su estado de error | Regla 11, requisitos de interfaz | automático |
| CA-39j | GIVEN Trazar con un camino bajo el cursor y la cámara a una distancia con 1,2 m por píxel en ese punto (`metros_por_pixel_max_trazado` = 1) WHEN se hace clic THEN no se coloca punto, no se crea unión y el anuncio dice "acércate para unir"; sobre terreno libre a esa distancia, el punto se coloca; con 0,9 m por píxel, se une | Regla 11 | automático |
| CA-39h | GIVEN la consulta "calculando" WHEN se hace clic THEN se coloca el punto resuelto de ese instante sin esperar | Regla 11 | automático |
| CA-40 | GIVEN el cursor enganchado a un tramo, a un nodo de 3 ramas, al extremo de un camino y al primer nodo del propio trazo (con 3 nodos o más) WHEN se mira el anuncio THEN es `union_T`, `union_nodo{3→4}`, `prolongar` y `cerrar_anillo` | Regla 11 | automático |
| CA-40b | GIVEN un fantasma que atraviesa 2 tramos existentes WHEN se mira THEN marca 2 uniones `cruce_X` | Regla 11 | automático |
| CA-40c | GIVEN el cursor enganchado al tablero de una pasarela WHEN se mira el anuncio THEN es `no_se_puede_unir` con el motivo `union_sobre_cruce` | Reglas 3 y 11 | automático |
| CA-41 | GIVEN un nodo seleccionado en rasante fija, cuyo vecino está a 120,00 m de cota y a 30 m de distancia WHEN se escribe 123,0 THEN el nodo está a 123,00 m y el tramo muestra 5,71° (10,0 %); con el cuentagotas sobre un punto a 121,5 m, 121,50 m | Regla 12 | automático |
| CA-42 | GIVEN un nodo de unión con un camino existente WHEN se intenta escribir otra altura THEN la altura no cambia y aparece el motivo `manda_camino_existente` | Regla 12 | automático |
| CA-43 | GIVEN el cuentagotas sobre un lecho a 118,00 m con 0,70 m de agua WHEN se toma la altura THEN toma 118,00 y muestra 118,70; con el modificador de superficie, toma 118,70 etiquetada "superficie del agua, hoy" | Casos límite | automático |
| CA-43b | GIVEN el cuentagotas sobre 0,04 m de agua y sobre 0,05 m (`profundidad_visible_min_m` = 0,05) WHEN se toma la altura THEN en el primero solo hay lecho; en el segundo, lecho y superficie | Casos límite | automático |
| CA-43c | GIVEN el cuentagotas sobre un acopio y sobre un encargo pendiente WHEN se toma la altura THEN en los dos toma el terreno actual de debajo | Casos límite | automático |
| CA-44 | GIVEN un trazo en rasante fija que cruza una rambla, con 0,2 m y con 0,8 m de agua WHEN se dibuja THEN en los dos casos el cruce queda marcado como camino (sin propuesta por el agua), con el botón de tres opciones, y su relleno lleva el aviso `relleno_dique`; una charca que no es cauce trazado ni zanja no se marca como cruce | Regla 13; caminos, regla 9 | automático |
| CA-44b | GIVEN el CA-44 WHEN se pulsa el botón del cruce THEN pasa a vado, a pasarela y otra vez a camino; el vado y la pasarela llevan el aviso de nivel estacional y el camino no | Regla 13 | automático |
| CA-45 | GIVEN un cruce cambiado a mano a vado con 0,3 m de agua WHEN el agua sube a 0,6 m THEN sigue siendo un vado, ahora con el aviso "nacerá Cortado" | Regla 13 | automático |
| CA-45b | GIVEN un vado sobre un lecho con una orilla de 16° en el sentido del tramo (`pendiente_max_grados` = 15) WHEN se dibuja THEN esa parte es no construible con su motivo; con 15°, construible | Reglas 3 y 13 | automático |
| CA-45c | GIVEN la subherramienta Pasarela WHEN se marcan dos extremos a 12 m y se escribe 1 m de altura THEN el plano tiene un camino de un solo tramo de tipo pasarela, con el tablero horizontal 1 m sobre el más alto de los dos terrenos; WHEN, confirmada, se traza con Trazar un camino hasta un extremo THEN el imán engancha a ese nodo y el tramo nuevo toma la cota del tablero | Regla 10 (Pasarela); caminos, regla 9 | automático |
| CA-45d | GIVEN un relleno de camino de 1,00 m sobre llano sin cauce WHEN se dibuja THEN no tiene aviso de dique; con 1,01 m (`altura_relleno_aviso_m` = 1), sí, y se puede confirmar | Regla 3 | automático |
| CA-45e | GIVEN un camino de rasante fija sobre una ladera de 30° en limo WHEN se dibuja THEN el borde lleva muro del material elegido en Trazar, la parte es "ajustada" con el motivo del muro añadido, y al cambiar el material cambia el coste del resumen | Reglas 3 y 10; caminos, regla 4 | automático |
| CA-46 | GIVEN `holgura_pasarela_m` = 0,2, la pasarela entre 0,5 y 4 m, el lecho a 99,0 y las dos orillas a 99,5 WHEN el agua tiene 0,3, 0,1, 0,8, 1,5 y 4,3 m THEN se proponen 0,5, 0,5, 0,5, 1,2 y 4,0 m sin aviso de margen | F2 | automático |
| CA-47 | GIVEN la misma configuración WHEN el agua tiene 4,4 m THEN se proponen 4 m con "margen escaso: 0,1 m"; con 4,5 m, 4 m con "margen escaso: 0,0 m"; con 4,6 m, 4 m con "nacerá Cortada"; en los tres casos el plano se puede confirmar | F2 | automático |
| CA-46b | GIVEN una rambla seca con una orilla a 1 m y la otra a 3 m sobre el lecho WHEN se cruza y el cruce se cambia a pasarela THEN se propone una pasarela de 0,5 m sobre la orilla más alta (tablero horizontal a 3,5 m sobre el lecho); el cruce muestra la altura del terreno de los dos extremos; y el acceso de la orilla baja lleva relleno, con su coste en el plano | F2, regla 13 | automático |
| CA-47b | GIVEN una pasarela WHEN se escribe 0,49, 0,50, 4,00 y 4,01 m THEN la primera y la última son no construibles con el motivo `altura_pasarela`; las otras, construibles | Reglas 3 y 13 | automático |
| CA-48 | GIVEN `luz_pasarela_max_m` = 15, `separacion_nodos_min_m` = 2 y `longitud_vado_max_m` = 20 WHEN un cruce perpendicular deja 11,00 m de trazo dentro del cauce y se elige pasarela THEN sus extremos quedan a 2,00 m de cada borde y la luz es 15,00 m: construible; con 11,01 m dentro del cauce, luz 15,01 m, no construible con el motivo `luz_maxima`; si se cambia a vado, construible con aviso | Regla 13 (extremos de la pasarela) | automático |
| CA-48b | GIVEN un cruce con agua visible en el punto donde caería un extremo (a 2 m del borde del cauce) WHEN se elige pasarela THEN no es construible con el motivo `extremo_fuera_de_tierra_firme`; y con una loma entre los extremos que dejaría el tablero a solo 0,3 m (menos que `altura_pasarela_min_m` = 0,5), F2 sube la propuesta hasta dejar `altura_pasarela_min_m` sobre la loma y, si eso pasa de `altura_pasarela_max_m`, no es construible con el motivo `tablero_toca_terreno` | Regla 13, F2, regla 3 | automático |
| CA-48c | GIVEN dos caminos que comparten un nodo, uno con un muro terminado dentro del nodo WHEN se dibuja una edición del otro cuya huella comparte celdas del nodo con ese muro y con el encargo del primero THEN no hay `solape` ni `muro_en_huella` en esas celdas; fuera del nodo, sí | Regla 3 (excepción de nodo) | automático (consulta) |
| CA-48d | GIVEN un encargo cancelado que dejó un escalón abierto por "sin tierra" WHEN se consulta un sitio de su borde THEN la ficha muestra el escalón con la causa `sin_tierra` y su borde resaltado; y un tramo de camino bloqueado muestra en su ficha el motivo, un enlace a la obra que lo impide y el botón de cancelar | Reglas 16 y 26, estados del plano confirmado | automático |
| CA-48e | GIVEN `longitud_vado_max_m` = 15 WHEN un vado deja 15,00 m dentro del cauce THEN es construible con aviso; con 15,01 m, no construible con el motivo `longitud_vado` | Regla 13 | automático |
| CA-48f | GIVEN una hondonada marcada como cruce con pasarela, con sus dos nodos en tierra firme WHEN se dibuja THEN los extremos de la pasarela son esos dos nodos y la luz se mide entre ellos | Regla 13 (hondonada) | automático (consulta) |
| CA-17d | GIVEN un plano de camino a la vista con el aviso "se inundará en crecidas ordinarias" o "intransitable ahora" WHEN al pulsar confirmar ese aviso aparece o desaparece por el agua THEN la revalidación no rebota y el comando se envía | Regla 4 (revalidación) | automático |
| CA-87 | GIVEN un acopio con contenido y otro vacío sin reservas WHEN se abren sus fichas THEN "retirar acopio" está desactivada con su motivo en el primero y activa en el segundo; y "vaciar acopio" está activa en el primero | Regla 24 | automático |
| CA-49 | GIVEN un cauce de 10 m con el lecho a 99,00 y las orillas a 100,00, y un acceso de 20 m desde 100,00 WHEN la pasarela está a 0,5 m THEN el tablero está a 100,50 y el acceso tiene 1,43° y relleno > 0; WHEN se sube a 2 m THEN el tablero está a 102,00 y el acceso tiene 5,71° | Regla 13 | automático |
| CA-50 | GIVEN un sendero recto de 8 celdas WHEN se marcan sus dos extremos THEN el trazo pasa por todas las celdas con sendero | Regla 14 | automático |
| CA-50b | GIVEN un sendero con un quiebro de 90° WHEN se marcan sus extremos THEN todas las curvas tienen radio ≥ 5 m y el trazo pasa por todas las celdas con sendero a más de 5 m del quiebro | Regla 14 | automático |
| CA-51 | GIVEN dos puntos sobre senderos con un hueco de 3 celdas sin sendero WHEN se convierten THEN el hueco es un tramo recto con la marca `hueco` y longitud de 3 celdas | Casos límite | automático |
| CA-52 | GIVEN un camino A–B–C–D en línea, con nodos cada 20 m WHEN se borra B THEN el plano retira A–B y B–C y añade A–C, con el coste de A–C | Regla 15 | automático |
| CA-52b | GIVEN el mismo camino, seleccionado WHEN se hace Ctrl+clic en el tramo B–C a 10 m de B THEN el plano tiene B–X y X–C, y sigue siendo un camino; con Ctrl+clic a 1,9 m de B, se rechaza con el motivo `separacion_nodos`; con un clic sin Ctrl a 1,9 m de B, se selecciona B; con Ctrl+clic sobre otro camino no seleccionado, no pasa nada y un mensaje lo dice | Regla 15 | automático |
| CA-52e | GIVEN el mismo camino, sin nada seleccionado WHEN se hace clic en el tramo B–C, otra vez clic en el mismo punto y después Mayús+Supr THEN el 1.er clic selecciona el camino, el 2.º el segmento B–C y Mayús+Supr lo borra (CA-52d); un doble clic da lo mismo que los dos clics; un clic en vacío suelta la selección | Regla 15 (clic en Editar) | automático |
| CA-52c | GIVEN el mismo camino WHEN se divide en C THEN hay dos caminos (A–B–C y C–D) que comparten C | Regla 15 | automático |
| CA-52d | GIVEN el mismo camino WHEN se borra el segmento B–C THEN el plano solo retira B–C, y B y C quedan como extremos | Regla 15 | automático |
| CA-53 | GIVEN dos nodos sueltos de un camino partido por una obra, el izquierdo a 99 m y el derecho a 100 m WHEN se arrastra el izquierdo, sin seleccionarlo antes, hasta dentro del radio del imán del derecho THEN mientras se mueve se anuncia "reunir"; al soltar, el plano añade un tramo nuevo entre los dos nodos (de 99 m a 100 m), el nodo arrastrado vuelve a su sitio y los tramos construidos no cambian; si se suelta fuera del radio, el nodo queda movido y no se reúnen | Regla 15 | automático |
| CA-53b | GIVEN un nodo suelto WHEN se arrastra sobre el extremo ordinario de otro camino THEN se anuncia "no se puede reunir", y al soltar se rechaza con `destino_no_suelto` y el nodo vuelve a su sitio | Regla 15 | automático |
| CA-53d | GIVEN dos nodos sueltos y un extremo ordinario WHEN se selecciona un nodo suelto y se pulsa "reunir con…" THEN se resaltan solo los otros nodos sueltos y el gesto queda armado; el clic sobre el otro suelto añade el mismo tramo que en CA-53; el clic sobre el extremo ordinario se rechaza con `destino_no_suelto`; Esc cancela el gesto | Reglas 2c y 15 | automático |
| CA-53e | GIVEN un plano que, sin "respetar caminos", pisa 4 m de un camino con una pasarela de 10 m (2,0 m³ de madera) y un nodo de unión WHEN se confirma THEN el diálogo aparte desglosa los metros de camino, 1 pasarela con 2,0 m³ de madera y 1 nodo de unión que se pierden | Regla 22; caminos, regla 12 | automático |
| CA-53c | GIVEN un nodo no seleccionado en Editar WHEN se arrastra 10 m THEN queda seleccionado y movido 10 m en un solo gesto (un paso de deshacer); GIVEN un nodo seleccionado WHEN se pulsa M, se mueve el cursor 10 m y se hace clic THEN el mismo resultado; con M y Esc, el nodo vuelve a su sitio | Reglas 2c y 15 | automático |
| CA-54 | GIVEN un tramo en obra WHEN se confirma una edición que lo toca, o una unión sobre él THEN antes aparece una confirmación aparte que explica que lo pendiente se cancela; aceptar envía 1 comando y rechazar no envía ninguno; con un tramo terminado, no aparece | Regla 15 | automático (doble de obras) |
| CA-55 | GIVEN un vado Cortado con 0,7 m de agua WHEN el cursor pasa por encima THEN la ficha muestra tipo, ancho, pendiente, el estado `cortado` y el motivo `agua_sobre_vado` (0,7) | Regla 16 | automático |
| CA-55b | GIVEN sin herramienta, un sitio de camino de tierra embarrado con una subida del 10 % WHEN se consulta el sitio THEN su ficha muestra la velocidad relativa de cada sentido con los códigos de sus factores (barro, pendiente), y el uso como barra y fracción; en un sitio intransitable, su motivo; con una herramienta activa, la acción no actúa | Regla 16 (consultar un sitio) | automático |
| **Herramienta de terreno** | | | |
| CA-56 | GIVEN la herramienta de terreno WHEN se abre THEN ofrece las 6 subherramientas | Regla 17 | automático |
| CA-56b | GIVEN cada subherramienta de terreno WHEN se mira la forma THEN nivelar, excavar, rellenar y plano inclinado admiten área y lineal; terraza solo área; muro solo lineal | Regla 18 | automático |
| CA-56c | GIVEN la herramienta de terreno sin plano WHEN se hace clic sobre un camino y sobre un encargo existentes THEN en los dos se empieza un área (no se selecciona nada) | Regla 17 | automático |
| CA-57 | GIVEN un área con celdas a 99, 100 y 101 m y objetivo 100 m WHEN se previsualiza con excavar, rellenar y nivelar THEN cambian, respectivamente, solo la de 101; solo la de 99; las dos; la de 100 no cambia nunca | Regla 19 | automático |
| CA-58 | GIVEN una altura objetivo de 120,00 m WHEN se pulsa 3 veces subir THEN es 120,75 m (`paso_altura_m` = 0,25); 3 veces bajar, 120,00 | Regla 19 | automático |
| CA-59 | GIVEN una ladera plana que baja de 120 a 116 m en 40 m y una zanja lineal sobre ella con vértices cada 10 m, 1 m de profundidad relativa y pendiente de fondo que sigue el terreno WHEN se previsualiza THEN el fondo está 1,00 m (± 0,001) por debajo del terreno en los 5 vértices y en los puntos medios | Regla 19 | automático |
| CA-59b | GIVEN una zanja lineal con ancho 1,5 m WHEN se reduce el ancho con Ctrl+rueda hasta pasar del mínimo THEN se detiene en 1,00 m; desde 19,5 m, aumentándolo, se detiene en 20,00 m | Regla 18 | automático |
| CA-59d | GIVEN la herramienta de terreno en nivelar, sin trazo en curso WHEN se pulsa O tres veces THEN la forma pasa a rectángulo, lineal y polígono; en muro, O no cambia nada (solo lineal); WHEN se pulsa U THEN el borde alterna entre talud y muro; con un trazo en curso, O y U no hacen nada | Regla 18 | automático |
| CA-59c | GIVEN una zanja de 1 m de profundidad en el primer vértice, con fondo horizontal, que cruza una vaguada 2 m más baja WHEN se previsualiza THEN el tramo de la vaguada no se excava y lleva el aviso `tramo_sin_excavar`; los taludes quedan fuera del ancho del trazo | Regla 19 | automático |
| CA-60 | GIVEN un plano inclinado con bordes paralelos de 120 y 123 m a 30 m WHEN se calcula a 10 m del inicio THEN h = 121,00 m (± 0,01) | F1, regla 20 | automático |
| CA-60b | GIVEN el CA-60 WHEN se calcula en todos los puntos del área THEN ninguno pasa de 120 ni de 123, y se muestran 5,71° (10,0 %) | F1, regla 20 | automático |
| CA-60c | GIVEN el CA-60 con el área 5 m más allá de cada borde y 10 m más allá de sus extremos laterales WHEN se calcula THEN detrás del borde inicial h = 120,00; detrás del final, 123,00; en (10, 30), 121,00 | F1 | automático |
| CA-61 | GIVEN un borde inicial de (0,0) a (0,20) a 120 m y uno final de (30,0) a (40,20) a 123 m WHEN se calcula en (10,0) THEN s_ini = 10,00, s_fin = 17,89 y h = 121,08 m (± 0,01); la pendiente mostrada es la máxima del área | F1 | automático |
| CA-61b | GIVEN un área y un borde inicial WHEN se coloca un borde final cuya recta corta la del inicial dentro del área THEN no se coloca y aparece el motivo `bordes_se_cortan` | F1, regla 20 | automático |
| CA-61c | GIVEN un plano inclinado lineal en U con un eje de 60 m, de 100 a 106 m WHEN se calcula a 20 m del principio a lo largo del eje THEN h = 102,00 m (± 0,01) | F1 | automático |
| CA-62 | GIVEN `separacion_bordes_min_m` = 2 WHEN el segundo borde se coloca a 1,99 m del primero (en su punto más cercano) THEN no se coloca y aparece el motivo `separacion_bordes`; a 2,00 m, sí | F1 | automático |
| CA-63 | GIVEN un plano inclinado en limo (`angulo_talud_max_grados` = 25) WHEN su pendiente es 25,01° THEN esa parte es no construible con el motivo `talud`; con 25,00°, construible | Regla 20 | automático |
| CA-64 | GIVEN una ladera plana de 30 × 40 m que sube 6 m, escalón de 2 m y muro de piedra WHEN se previsualiza THEN hay 3 escalones | Regla 21 | automático |
| CA-64b | GIVEN el CA-64 WHEN se mira cada vértice de borde de escalón THEN la diferencia entre el terreno y la cota de su escalón es ≤ 0,05 m | Regla 21 | automático |
| CA-64c | GIVEN el CA-64 WHEN se calcula el balance THEN el corte y el relleno de tierra difieren menos de un 5 % | Regla 21 | automático |
| CA-64d | GIVEN el CA-64 WHEN se confirma THEN se envía un lote de encargos normales de allanar, elevar y muro, sin ninguna entidad "terraza" y sin solape entre ellos; cada muro va antes que el corte y el relleno de al lado | Regla 21 | automático |
| CA-64e | GIVEN el lote del CA-64 confirmado WHEN se cancela uno de sus encargos THEN se cancela el lote entero; WHEN se hace Ctrl+clic sobre uno de sus encargos THEN se selecciona el lote ("terraza de N escalones") | Regla 21 | automático (doble de obras) |
| CA-64f | GIVEN un área de terraza cuya huella (el talud del escalón más bajo) entra 1 m en una rambla que queda fuera del área dibujada WHEN se previsualiza THEN el plano es no construible por el cauce; con la rambla a 1 m de la huella, construible | Reglas 21 y 22b | automático |
| CA-64g | GIVEN una ladera de pendiente uniforme entre las cotas 100 y 107 m dentro del área, escalón de 2 m WHEN se genera la terraza THEN `c_0` está entre 98 y 100 m, las cotas son `c_0 + 2k`, el resultado es el mismo en dos ejecuciones y, si dos `c_0` equilibran igual, se elige el más bajo | Regla 21 | automático |
| CA-65 | GIVEN una ladera de 5 m de desnivel y escalón de 2 m WHEN se previsualiza THEN hay 2 escalones de 2 m y, encima, uno parcial de 1 m | Regla 21 | automático |
| CA-65b | GIVEN una ladera de 4,3 m y escalón de 2 m (`altura_escalon_min_m` = 0,5) WHEN se previsualiza THEN hay 2 escalones de 2 m y ningún parcial | Regla 21 | automático |
| CA-66 | GIVEN escalón de 2 m WHEN el área tiene 1,99 m de desnivel THEN el plano es no construible con el motivo `sin_desnivel`; con 2,00 m, 1 escalón | Regla 21 | automático |
| CA-67 | GIVEN muro de madera (`altura_muro_max_m` = 1,5) WHEN se pide una terraza con escalón de 1,50 m THEN se acepta; con 1,51 m, no, con el motivo `altura_muro` | Regla 21 | automático |
| CA-67b | GIVEN escalón entre 0,5 y 3 m WHEN se piden 0,49, 0,50, 3,00 y 3,01 m THEN se aceptan solo 0,50 y 3,00; con "2 escalones" sobre 7 m de desnivel (3,5 m cada uno), no se acepta | Regla 21 | automático |
| CA-67c | GIVEN una terraza cuya área contiene una rambla WHEN se previsualiza THEN es no construible con el motivo `cauce_en_terraza` | Regla 21 | automático |
| CA-67d | GIVEN una ladera que sube 6 m en 8 m, escalón de 2 m y borde de talud en grava (talud de 2,86 m por escalón) WHEN se previsualiza THEN las plataformas son no construibles con el motivo `ancho_llano` (`ancho_llano_min_m` = 2) | Regla 21 | automático |
| CA-68 | GIVEN un camino de 2 m de ancho de este a oeste por y = 0 y un nivelar a 101 m sobre terreno a 100 m que cubre x ∈ [0, 20], y ∈ [−10, 10], con "respetar caminos" activada WHEN se previsualiza THEN cambian los dos lados; la franja \|y\| ≤ 1 no cambia y se marca como excluida; cada lado lleva su talud contra el camino | Regla 22 | automático + captura (qué se mira: la franja excluida rayada y los dos taludes con su forma) |
| CA-69 | GIVEN el CA-68 con el camino en obra en lugar de construido WHEN se previsualiza THEN el plano es idéntico al del CA-68 | Regla 22 | automático |
| CA-70 | GIVEN un nivelar en grava (35°) que deja 3 m de desnivel contra un camino (talud de 3 / tan 35° = 4,2845 m), dentro del área dibujada (regla 22b) WHEN el espacio entre la parte nivelada y el camino es de 4,2835 m THEN esa parte es no construible con el motivo `talud_no_cabe`; con 4,2855 m, construible, y la huella no pasa del área dibujada por ese lado | Reglas 22 y 22b | automático |
| CA-71 | GIVEN "respetar caminos" desactivada y 12 m de camino bajo el área WHEN se previsualiza THEN el plano raya 12,0 m (± 0,1) de camino | Regla 22 | automático |
| CA-71b | GIVEN el CA-71 WHEN se confirma THEN antes de enviar se pide la confirmación con N = 12; aceptar envía 1 comando, rechazar ninguno; con 0 m de camino bajo el área, no se pide | Regla 22 | automático |
| CA-71c | GIVEN un nivelar cuyo talud llega hasta la entrada del río WHEN se previsualiza THEN es construible: el río no tiene margen (`mundo/terraformacion`, regla 11) | Regla 22b | automático |
| CA-72 | GIVEN un muro suelto de piedra sobre terreno a 100 m, con cota 101 a un lado y 99 al otro WHEN se previsualiza THEN es un solo encargo con el muro, 1 m de relleno a un lado y 1 m de corte al otro | Regla 23 | automático |
| CA-72b | GIVEN un muro suelto con una cota de 101 a un lado y "terreno natural" al otro WHEN se previsualiza THEN el segundo lado no cambia | Regla 23 | automático |
| CA-72c | GIVEN el CA-72 con un trazo de 6 m de ancho WHEN se previsualiza THEN cada lado ocupa 3 m desde la línea del muro y su borde exterior lleva talud hasta el terreno, dentro de la huella | Regla 23 | automático |
| CA-73 | GIVEN muro de madera con un desnivel de 1,5 m WHEN se previsualiza THEN no hay talud; con 1,6 m, el plano añade un talud de 0,1 m encima y la parte es "ajustada" | Regla 23 | automático |
| CA-74 | GIVEN un encargo con excedente de tierra y sin acopios WHEN se previsualiza THEN el plano muestra dónde se creará el acopio automático | Regla 24 | automático + captura (qué se mira: la marca del acopio y su línea) |
| CA-75 | GIVEN un encargo con excedente y un acopio colocado a mano WHEN se previsualiza THEN una línea va del encargo a ese acopio (el que elige terraformación) | Regla 24 | automático + captura (qué se mira: la línea) |
| CA-76 | GIVEN un encargo que solapa otro y uno bajo un edificio WHEN se dibujan THEN cada uno es no construible con su motivo | Reglas 3 y 25 | automático (parametrizado) |
| CA-77 | GIVEN un encargo con un tramo bajo el agua, uno al que le falta tierra y un muro con talud añadido WHEN se dibujan THEN el primero y el segundo tienen aviso y el tercero es "ajustada", y todos se pueden confirmar | Reglas 3 y 25 | automático |
| CA-77b | GIVEN un relleno que cruza una rambla seca WHEN se dibuja THEN tiene el aviso `cauce_redistribuye` y se puede confirmar | Reglas 3 y 25 | automático |
| CA-78 | GIVEN un encargo confirmado WHEN se abre su ficha THEN ofrece cancelar y no editar, y muestra el progreso por tramos | Regla 26 | automático (doble de obras) |
| CA-78b | GIVEN un encargo con un tramo esperando tierra, otro bajo agua y un muro esperando material WHEN se abre su ficha THEN muestra los tres estados | Regla 26 | automático (doble de obras) |
| CA-78c | GIVEN un encargo empezado con un borde vertical cuyo lado alto está bajo agua y otro que se puede cerrar WHEN se pulsa cancelar en su ficha THEN el diálogo dice los metros, el trabajo y la tierra del cierre previsto y que el primer borde quedará como escalón abierto (bajo agua); al aceptarlo, la ficha muestra "cerrando" con el progreso del cierre y el botón de cancelar desactivado con `ya_cerrando`; al terminar el cierre, el encargo está Cancelado y la ficha muestra el escalón abierto | Reglas 6 y 26, estados del plano confirmado | automático (doble de obras) |
| CA-78d | GIVEN un encargo de excavar cuyo corte entra en el cauce del río, otro que conecta con una charca, uno cuya huella toca un muro terminado ajeno y un acopio colocado sobre un camino WHEN se dibujan o se colocan THEN el primero es construible (el río es orografía), el segundo construible con aviso (`conexion_agua`), el tercero no construible (`muro_en_huella`) y el acopio se rechaza con su motivo sin entrar en el plano | Reglas 3 y 24 | automático |
| CA-78e | GIVEN un plano de terreno con un tramo cuyo aviso "bajo el agua" estaba a la vista WHEN el agua baja entre la vista y la instantánea y el aviso desaparece THEN la confirmación se envía (ese aviso no cuenta para la revalidación) | Regla 4 | automático |
| **Casos límite** | | | |
| CA-79 | GIVEN el cursor fuera del mapa, sobre el cielo o con ángulo rasante WHEN se hace clic THEN no se coloca punto y el cursor cambia de forma | Casos límite | automático (parametrizado) |
| CA-80 | GIVEN un camino y un encargo en el mismo punto WHEN se hace clic en Editar THEN se selecciona el camino; con la herramienta de terreno, el clic empieza un área y Ctrl+clic selecciona el encargo | Casos límite | automático |
| CA-81 | GIVEN terreno llano a 98 m y un plano inclinado con los dos bordes a 100 m WHEN se previsualiza THEN es válido y su altura objetivo es 100 m en todos los puntos; sobre terreno llano a 100 m, no construible ("este plano no cambia nada", regla 5) | Casos límite, regla 5 | automático |
| CA-81b | GIVEN un área de 30 × 30 m WHEN el segundo borde de un plano inclinado se coloca de modo que su recta corta a la del primero dentro del área, o a 1 m de ella (`separacion_bordes_min_m` = 2) THEN se rechaza con `bordes_se_cortan`; a 3 m, se acepta. GIVEN un plano inclinado lineal en L con 4 m de ancho WHEN se calcula h en un punto del interior del quiebro equidistante de las dos ramas THEN toma la menor s; para un punto 2 m antes del principio y 2 m después del final del eje, h es la del borde inicial y la del final | Regla 20, F1 | automático |
| CA-82 | GIVEN un camino de rasante fija sin confirmar cuyos cortes ocupan una zona Z, y un nivelar sin confirmar que solapa Z WHEN se confirma el de caminos y después el de terreno THEN el primero se envía; el segundo se revalida, no se envía y marca la diferencia: ahora es no construible con el motivo `solape` | Casos límite, regla 4 | automático |
| **Rendimiento** | | | |
| CA-83 | GIVEN la semilla 42, un plano de caminos de 1 km con 40 nodos y 200 movimientos de cursor WHEN se mide la consulta de vista previa THEN el percentil 95 es menor de 100 ms en la máquina de referencia | Requisitos visuales (respuesta) | medición fuera de la integración continua (benchmark; objetivo provisional y máquina de referencia → ADR) |

## Matriz de uniones (requisito del usuario, 2026-11-22)

Cada caso se prueba de dos formas, salvo que la fila diga otra cosa:
- **automático:** el resultado esperado de la tabla y los invariantes;
- **captura:** una por caso, con su primera variante, desde una cámara cenital fija a 30 m. Se mide en la imagen (1920 × 1080, escala de interfaz 1): a 3 px o más de cualquier borde, el color de la unión no difiere más de 2/255 del interior de un tramo, y entre tramo y unión no hay píxeles sin cubrir, sin contar el píxel de borde suavizado. En los no construibles se mira además que el rayado cubra solo el polígono de la unión, con su icono y su motivo. Los casos de orden y persistencia (CU-19) son solo automáticos.

**Escenario base:** terreno llano de grava a 100,00 m. Camino existente recto de (0,0) a (60,0), de 2,00 m de ancho, en rasante fija a 100,00 m, con nodos solo en sus extremos. El trazo nuevo es recto, de 20 m, del mismo ancho y modo, con el imán suspendido salvo que la fila diga otra cosa. Cada fila da lo que cambia respecto a este escenario.

**"Limpia"** significa: construible, sin avisos ni ajustes, con la topología indicada (nodos, tramos y ramas por nodo) y los invariantes en verde.

**Invariantes**, que se comprueban en todas las variantes, también en las pendientes de límites. Si el resultado es "no construible", solo se exige I1:
- **I1.** El resultado es una red válida o "no construible" con un código de motivo. Nunca una excepción, un valor no numérico ni una geometría degenerada (un tramo más corto que `tolerancia_geometrica_m` o un polígono de área ≤ `tolerancia_geometrica_m`²).
- **I2.** Cada extremo de tramo coincide con un nodo, a menos de `tolerancia_geometrica_m`.
- **I3.** No hay dos tramos que se solapen o se corten sin compartir un nodo.
- **I4.** La altura es continua en cada nodo.
- **I5.** No hay dos nodos a menos de `separacion_nodos_min_m`, salvo los nodos sueltos de ramas distintas que deja una terraformación al borrar un nodo de unión (`logistica/caminos`, regla 12; CU-18). Los dos nodos sueltos de un mismo tramo partido nunca quedan más cerca.
- **I6.** Toda curva tiene radio ≥ `radio_curva_min_m`; un quiebro se redondea con ese radio.
- **I7.** El mismo estado y el mismo plano dan el mismo hash de red, calculado sobre la topología y la geometría canónicas (sin identificadores), con las coordenadas cuantizadas a `tolerancia_geometrica_m`.
- **I8.** Trazar A y luego B da la misma topología y la misma geometría en planta que B y luego A. Las alturas y los anchos siguen la prioridad de `logistica/caminos`, regla 1 (manda lo existente), así que pueden depender del orden.
- **I9.** Los polígonos de tramos y uniones de un plano son disjuntos salvo en sus bordes (el área de la intersección de dos de ellos es ≤ `tolerancia_geometrica_m` × la suma de sus perímetros) y su unión es la unión de las bandas de los tramos y de los polígonos de unión (diferencia simétrica de área ≤ el mismo límite). La forma de la unión entre anchos distintos queda pendiente de límites.
- **I10.** Girar el caso 17° o 90°, o trasladarlo a (3900, 3900), da la misma topología, la misma clase y los mismos motivos, y la misma geometría tras deshacer la transformación (± `tolerancia_geometrica_m`).

**Pendiente de límites:** el resultado de estas variantes depende del ángulo mínimo, de las ramas máximas, de la distancia mínima entre uniones o de la forma de la unión entre anchos distintos (`[PREGUNTA]` aplazada por el usuario). Hasta que se decidan, solo se comprueban los invariantes. Los casos "Limpia" dan por hecho solo que un nodo de 3 ramas con ángulos de 90° o más está dentro de los límites; todo lo que pase de eso (4 ramas o más, ángulos menores) es pendiente de límites (revisión del 2026-11-22, tercera).

| ID | Caso | Variante | Resultado esperado |
|----|------|----------|--------------------|
| CU-01 | T a mitad de un tramo recto | 90°: trazo de (30,20) a (30,0) | Limpia: nodo de 3 ramas en (30,0); 3 tramos |
| | | 60°, 30°, 15° y 5°, terminando en (30,0) | Pendiente de límites |
| CU-02 | X entre dos tramos rectos | 90°: trazo de (30,−10) a (30,10) | Pendiente de límites (supone un máximo de al menos 4 ramas); con él, Limpia: nodo de 4 ramas en (30,0); 4 tramos |
| | | 45°, 15° y 5° | Pendiente de límites |
| CU-03 | Unión sobre una curva | Curva de radio 10 m; trazo a 90° de la tangente, por el interior y por el exterior | Limpia: nodo de 3 ramas |
| | | Curva de radio 5,5 m | Pendiente de límites |
| CU-04 | Unión en un nodo existente, con el imán activo | Nodo de 2 ramas en línea en (30,0), rama nueva a 90° | Limpia: 3 ramas |
| | | Nodo de 3 o más ramas, más una nueva; o rama nueva a menos de 90° de otra | Pendiente de límites |
| CU-05 | Prolongación desde un extremo | En línea y en curva tangente, desde (60,0) | Limpia: el extremo pasa a nodo de 2 ramas |
| | | Con quiebro de 90° y de 45° | Ajustada: curva de radio mínimo en el quiebro (I6) |
| | | Con quiebro de 170° (vuelve casi por encima) | Pendiente de límites |
| CU-06 | Casi paralelos | Trazo de 4 m de ancho paralelo al camino, con su eje a 2,5 m | No construible: `solape` |
| | | Eje a 2,1 m con 2 m de ancho (franja libre de 0,1 m) | Pendiente de límites |
| CU-07 | Uniones próximas | Dos T a 1 m, con el imán suspendido: en (30,0) y (31,0) | No construible: `separacion_nodos` (el extremo del segundo trazo queda a menos de 2 m del nodo del primero sin enganche, regla 11). Con el imán activo, el segundo engancha al nodo (30,0) |
| | | Dos T a 3 y a 10 m; una T y una X a 2 m; tres uniones en 5 m | Pendiente de límites |
| CU-08 | Unión junto a una curva cerrada | A menos de un radio mínimo del final de una curva | Pendiente de límites |
| CU-09 | Unión y cruce de cauce | Sobre el tablero de una pasarela (entre sus extremos) y dentro de un vado | No construible: `union_sobre_cruce`. En el nodo extremo de la pasarela, la unión se permite y el camino que llega toma la cota del tablero (regla 10, CA-45c) |
| | | A 1 m de un vado o de una pasarela | No construible: `separacion_nodos` |
| | | A 5 m | Pendiente de límites |
| | | Unión en tierra a 30 m de un vado Cortado | Limpia: nodo de 3 ramas; el vado sigue Cortado |
| CU-10 | Ramas distintas | Alturas iguales | Limpia |
| | | Trazo de 20 m en rasante fija hacia un punto 5,35 m más alto | Ajustada: altura de unión |
| | | Hacia un punto 5,37 m más alto (20 × tan 15° = 5,36) | No construible, sin nodo (`logistica/caminos`, casos límite) |
| | | Rama en "seguir el terreno" y rama en rasante fija, con \|altura del nodo − terreno\| ≤ `ajuste_terreno_max_m` | Limpia, con I4 |
| | | Igual, con la diferencia mayor que `ajuste_terreno_max_m` | No construible: `ajuste_terreno` |
| | | Anchos 1,5 y 4 m | Pendiente de límites (forma de la unión) |
| CU-11 | Cruce consigo mismo y anillos | Trazo en modo recto con un lazo de 20 × 20 m que se cruza a 90° | Ajustada: nodo X en el cruce y los quiebros redondeados con el radio mínimo (I6) |
| | | Último punto enganchado al primer nodo (imán activo), con 4 nodos en modo curva | Limpia: anillo cerrado, sin X |
| | | Anillo con 3 nodos (el primero no se cuenta dos veces) | Construible (Ajustada si tiene quiebros) |
| | | Anillo con 2 nodos | No construible: `anillo_minimo` (un anillo necesita 3 nodos) |
| | | Lazo pequeño o cruce agudo | Pendiente de límites |
| CU-12 | Edición de uniones | Mover 5 m un nodo de 3 ramas sin cruzar nada, conservando ángulos de 90° o más | Plano con los 3 tramos cambiados (con un nodo de 4 ramas, pendiente de límites) |
| | | Mover el nodo dejando dos ramas a menos de 45° | Pendiente de límites |
| | | Borrar una rama de un nodo de 3, con las otras dos alineadas, del mismo ancho y tipo | El nodo desaparece y sus dos tramos se unen |
| | | Borrar una rama de un nodo de 3, con las otras dos de distinto ancho | El nodo se queda con 2 ramas; la forma de la unión, pendiente de límites |
| | | Borrar un nodo de unión entero | Se borran los tramos que llegan a él |
| | | Dividir un tramo a 1,99 m y a 2,00 m de una unión | 1,99: no construible, `separacion_nodos`; 2,00: limpia |
| CU-13 | Trazar encima de un camino | Trazo a lo largo del eje, con desvío de 0, 1,0 y 1,99 m, del mismo ancho, coincidencia total y parcial, en los dos sentidos | Se reutiliza la parte coincidente, marcada y sin coste; en la parcial, sus extremos son nodos de 3 ramas |
| | | Desvío de 2,00 m (± `tolerancia_geometrica_m`), mismo ancho de 2 m | No construible: `solape` (las bandas se tocan) |
| | | Coincidencia con otro ancho | Esa parte es una edición del ancho del camino existente; la forma de la unión, pendiente de límites |
| CU-14 | Pasar por un nodo | Trazo recto perpendicular a una rama de un nodo de 2 ramas, que pasa a 0, 1,0 y 1,99 m del nodo | Se une al nodo, sin nodos nuevos: a 0 m, Limpia; a 1,0 y 1,99 m, Ajustada (el trazo se desvía hasta el nodo). Con 4 ramas: pendiente de límites |
| | | A 2,00 m y a 2,01 m del nodo | X nueva sobre la rama a esa distancia del nodo (pendiente de límites por las 4 ramas) |
| | | Trazo que pasa casi paralelo a una rama | Pendiente de límites |
| CU-15 | Un trazo cruza varios caminos | Tres caminos paralelos separados 50 m | Limpia: 3 uniones X |
| | | Separados 10 m | Pendiente de límites |
| | | Dos caminos de 1 m de ancho con los ejes a 1,5 m | No construible: `separacion_nodos` |
| CU-16 | Unión con un camino en otro estado | T sobre un tramo en obra | Pide la confirmación aparte de la regla 15; al aceptarla, nodo de 3 ramas y lo pendiente de ese tramo cancelado |
| | | Prolongación desde el extremo de un camino en obra | Pide la misma confirmación |
| | | En Trazar, clic con el imán a 1 m de un nodo suelto | Se une a él (prolonga desde el nodo suelto, que deja de serlo); reunir dos nodos sueltos es de Editar (CA-53) |
| CU-17 | Mover un nodo hasta cruzar otro camino | Un tramo del nodo movido cruza un camino a 90° | El plano incluye la X nueva, los tramos del nodo movido y las dos mitades del camino cruzado |
| | | Soltar el nodo a 1 m del otro camino, con el imán activado | Se engancha y se une a él |
| CU-18 | Terraformación sin "respetar caminos" sobre un nodo de 3 ramas | El área cubre el nodo | El plano muestra las 3 ramas cortadas con su nodo suelto en el borde de la huella, los metros que se pierden y el nodo de unión en el desglose de pérdidas; los nodos sueltos de ramas distintas pueden quedar a menos de `separacion_nodos_min_m` (excepción de I5) |
| | | El área pisa 1 m del interior de un tramo | Se borran 2,00 m (`separacion_nodos_min_m`) y los dos nodos sueltos quedan a 2,00 m |
| CU-19 | Orden y persistencia | A luego B frente a B luego A, con alturas y anchos iguales | Mismo hash (I7, I8) |
| | | Guardar y cargar una red con uniones de 3 y 4 ramas | Misma topología y mismo hash |
| | | Cancelar un plano confirmado que creó una T sobre un camino existente | El hash de la red es el de antes de confirmar |
| CU-20 | Casos degenerados | Trazo de longitud 0; puntos duplicados; trazo colineal con un tramo y solapado con él | I1: resultado válido o no construible con motivo, nunca una excepción |

**Dependen también de la [PREGUNTA] aplazada:** el polígono de la unión en las capturas de las variantes "pendiente de límites", y el anuncio `union_nodo{n→n+1}` cuando se pase del máximo de ramas.
