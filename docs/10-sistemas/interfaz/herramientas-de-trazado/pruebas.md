---
titulo: Pruebas — Herramientas de trazado
sistema: interfaz/herramientas-de-trazado
estado: borrador
fecha: 2026-11-22
relacionados:
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/logistica/caminos/pruebas.md
  - docs/10-sistemas/mundo/terraformacion/pruebas.md
---

# Pruebas — Herramientas de trazado (base)

Solo cubren la base (caminos y terreno). Las reglas de construcción se prueban en las pruebas de `logistica/caminos` y `mundo/terraformacion`; aquí se prueba que la herramienta las muestra, las respeta y envía los comandos correctos.

- **Automático:** tests de la lógica de la herramienta (estado, modelo de vista, comandos enviados) y de la consulta de vista previa. Los motivos se comprueban por su código, no por el texto traducido. Lo que depende de la cámara usa una cámara falsa con una escala fija en metros por píxel.
- **Captura:** lo puramente visual, revisado por el usuario con la lista "qué se mira" de cada caso.
- **Obras:** mientras `construccion/obras` no exista, los criterios que necesitan el estado de una obra (empezada o no, en obra) usan un doble de test del puerto de obras. El modo de validación tiene sus propios criterios (CA-14 y CA-15).
- **Valores:** salvo que se diga otra cosa, los valores iniciales de `data/` de esta especificación, de caminos y de terraformación, sobre terreno llano de grava sin agua ni plantas.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|----|--------------------------------|-------|------|
| **Plano y estados** | | | |
| CA-01 | GIVEN un plano de caminos de 3 puntos WHEN se inspecciona la simulación THEN su hash de estado es igual al de antes de dibujar y se han enviado 0 comandos | Regla 1 | automático |
| CA-02 | GIVEN un plano de caminos terminado con 3 puntos WHEN se hace clic en terreno libre THEN el plano tiene un segundo trazo y sigue habiendo 1 plano de caminos | Regla 1, estados | automático |
| CA-03 | GIVEN un plano de caminos y otro de terreno sin confirmar WHEN se cambia de una herramienta a otra y se vuelve THEN los dos planos siguen intactos, con su historial, sin ningún diálogo, y el selector marca la herramienta con plano pendiente | Regla 7 | automático |
| CA-04 | GIVEN un plano sin confirmar WHEN se guarda a mano o se sale de la partida THEN aparece un diálogo con exactamente confirmar, descartar y seguir | Regla 7 | automático |
| CA-05 | GIVEN un plano sin confirmar WHEN salta el autoguardado THEN no aparece ningún diálogo y el archivo guardado no contiene el plano; al cargarlo, la herramienta no tiene plano | Regla 7, casos límite | automático |
| CA-06 | GIVEN un plano con un tramo recto de 20 m de 100 a 101 m WHEN el último punto se mueve a 102 m THEN la pendiente mostrada pasa de 2,86° a 5,71° | Regla 1 | automático |
| CA-07 | GIVEN un plano WHEN el cursor se mueve sin cambiar de punto de terreno ni de enganche THEN no se lanza ninguna consulta nueva | Regla 1 | automático |
| CA-08 | GIVEN un plano terminado WHEN se hace clic sobre uno de sus nodos THEN queda seleccionado (estado "Plano con nodo seleccionado") y no se añade ningún punto | Regla 12, estados | automático |
| CA-09 | GIVEN un trazo de un solo punto WHEN se termina THEN ese trazo se descarta sin preguntar; con un área de 3 m² (`area_min_m2` = 4), también | Casos límite | automático |
| **Validez y confirmación** | | | |
| CA-10 | GIVEN una curva de radio 3 m con `radio_curva_min_m` = 5 WHEN se dibuja THEN esa parte es "ajustada" con radio ≥ 5,00 m, la forma original de radio 3 m como silueta y el motivo "radio mínimo"; con radio 5,00 m es "construible" | Regla 3 | automático |
| CA-11 | GIVEN `pendiente_max_grados` = 15 y rasante fija sin límite WHEN un tramo tiene 20° THEN es "no construible" con el motivo "pendiente máxima"; con 15,0° es "construible" | Regla 3 | automático |
| CA-12 | GIVEN cada causa de la tabla de la regla 3 WHEN aparece en un plano THEN la parte tiene la clase de la tabla, y cada clase tiene una forma o patrón y un icono además del color | Regla 3 | automático |
| CA-13 | GIVEN un plano con 2 partes no construibles A (tramo 1) y B (tramo 3) y 1 aviso WHEN se pulsa "siguiente problema" 3 veces THEN la vista va a A, B y A; el botón dice "2 problemas" y "1 aviso"; pulsar confirmar no envía nada y lleva a A | Regla 4 | automático |
| CA-14 | GIVEN un plano sin partes no construibles, con 1 aviso, y la validez igual a la mostrada WHEN se confirma THEN se envía exactamente un comando con todos los nodos, alturas y cruces del plano, y la herramienta queda sin plano | Regla 4, estados | automático |
| CA-15 | GIVEN un plano válido a la vista WHEN el agua cambia la validez de un cruce entre la última vista y la confirmación THEN no se envía nada, la vista se actualiza y la diferencia se marca | Regla 4, casos límite | automático |
| CA-16 | GIVEN 100 m de camino de tierra de 2 m más una pasarela de 10 m a 1 m de altura (110 m de trazo) WHEN se dibuja THEN el resumen muestra 150 h (± 0,01) y 2,0 m³ de madera (± 0,001), igual que la F5 de caminos con la misma entrada; con la pasarela a 3 m, 170 h y 3,0 m³ | Regla 5 | automático |
| CA-17 | GIVEN el CA-16 con 0,5 m³ de madera en la colonia WHEN se dibuja THEN el resumen muestra "necesita 2,0 m³, hay 0,5 m³", el plano tiene un aviso y se puede confirmar | Regla 5, casos límite | automático |
| CA-18 | GIVEN un excavar de 10 × 10 m a 95 m sobre un terreno a 90 m WHEN se dibuja THEN el resumen dice "este plano no cambia nada" y no se puede confirmar | Regla 5 | automático |
| **Deshacer, cancelar, pausa y validación** | | | |
| CA-19 | GIVEN un plano de 5 puntos WHEN se deshace 2 veces y se rehace 1 THEN quedan 4 puntos; si después se coloca un punto, rehacer ya no hace nada | Regla 6 | automático |
| CA-20 | GIVEN un trazo libre de 30 puntos WHEN se deshace 1 vez THEN desaparece el trazo entero | Regla 6 | automático |
| CA-21 | GIVEN un plano A confirmado sin empezar y un plano B en curso WHEN se pulsa "deshacer paso" THEN solo cambia B; y "cancelar último plano confirmado" muestra la longitud de A y envía su cancelación | Regla 6 | automático (doble de obras) |
| CA-22 | GIVEN un plano confirmado con una planta ya retirada WHEN se mira la herramienta THEN "cancelar último plano confirmado" no se ofrece y la ficha ofrece cancelar con el texto "lo hecho se queda" | Regla 6 | automático (doble de obras) |
| CA-23 | GIVEN un plano confirmado con un colono asignado y en camino, sin efectos irreversibles WHEN se cancela THEN la cancelación se envía y se acepta | Regla 6 | automático (doble de obras) |
| CA-24 | GIVEN una cancelación enviada que la simulación rechaza porque el plano acaba de empezar WHEN llega el rechazo THEN se muestra "ya ha empezado: cancélalo desde su ficha; lo hecho se queda" | Regla 6, casos límite | automático (doble de obras) |
| CA-25 | GIVEN el juego en pausa y obras activo WHEN se traza y se confirma un plano THEN el comando se acepta y el plano no empieza hasta reanudar | Regla 8 | automático (doble de obras) |
| CA-26 | GIVEN el modo de validación WHEN se confirma un plano THEN se aplica en el tick siguiente y no se ofrece cancelarlo | Regla 8 | automático |
| CA-27 | GIVEN el modo de validación y el juego en pausa WHEN se confirma un plano THEN el estado no cambia hasta reanudar, y en el primer tick tras reanudar está aplicado | Regla 8 | automático |
| **Opciones y acciones** | | | |
| CA-28 | GIVEN la herramienta de caminos con rasante fija y 2,5 m de ancho WHEN se cierra y se vuelve a abrir THEN conserva esas opciones | Regla 9 | automático |
| CA-29 | GIVEN "respetar caminos" desactivada en la herramienta de terreno WHEN se cierra y se vuelve a abrir THEN está activada | Reglas 9 y 22 | automático |
| CA-30 | GIVEN la asignación por defecto de `data/` WHEN se carga THEN cada acción de la tabla de la regla 2 tiene una asignación, y las de mantener pulsado o arrastrar tienen alternativa de teclado | Regla 2 | automático |
| CA-31 | GIVEN un trazo a medias WHEN se cambia la tecla de "colocar punto" THEN el siguiente punto se coloca con la tecla nueva y el trazo sigue | Casos límite | automático |
| CA-32 | GIVEN un nodo seleccionado de un plano con 3 puntos WHEN se pulsa "volver" 3 veces THEN primero se suelta el nodo, después se quita el último punto y después se pide descartar el plano | Regla 2 | automático |
| CA-33 | GIVEN el selector de tipo en el MVP WHEN se abre THEN solo ofrece camino de tierra | Regla 10 | automático |
| CA-34 | GIVEN el campo de altura con foco WHEN se escribe "120,5", se pulsa una tecla de acción y luego Intro THEN la acción no se ejecuta y la altura es 120,50; con "120.5" también; con Esc vuelve al valor anterior y el plano sigue | Requisitos de interfaz | automático |
| **Herramienta de caminos** | | | |
| CA-35 | GIVEN la subherramienta Trazar y un camino existente WHEN se hace clic sobre él THEN se empieza un trazo con unión en T; con Editar, el mismo clic lo selecciona; con Sendero, marca un punto si hay sendero | Regla 10 | automático |
| CA-36 | GIVEN `distancia_iman_px` = 12 y `distancia_iman_max_m` = 5 WHEN la cámara falsa da 0,1, 0,25 y 1 m/px THEN el radio del imán es 2 m (`separacion_nodos_min_m`), 3 m y 5 m | Regla 11 | automático |
| CA-37 | GIVEN 0,25 m/px y un nodo WHEN el cursor está a 11 px THEN se pega; a 13 px, no | Regla 11 | automático |
| CA-38 | GIVEN un nodo a 2,5 m y un tramo a 1 m del cursor, los dos dentro del radio WHEN se mueve el cursor THEN gana el nodo | Regla 11 | automático |
| CA-39 | GIVEN el cursor dentro del radio de un nodo WHEN se mantiene "suspender imán" THEN no se pega | Regla 11 | automático |
| CA-39b | GIVEN la herramienta de caminos recién abierta WHEN se mira la opción de imán THEN está activada; si se desactiva, se cierra la herramienta y se vuelve a abrir, vuelve a estar activada | Reglas 9 y 11 | automático |
| CA-39c | GIVEN el imán activado y el cursor a 1 m de un tramo, dentro del radio WHEN se hace clic THEN el nodo nuevo está sobre el tramo y se crea la unión en T, sin ningún paso más; con el imán desactivado, el nodo queda en la posición del cursor y no hay unión | Regla 11 | automático |
| CA-39d | GIVEN un trazo con su último nodo colocado WHEN el cursor se mueve por 20 posiciones, con y sin enganche, y en cada una se hace clic en una copia del plano THEN en las 20 el camino fantasma coincide con el tramo creado por el clic: geometría dentro de `tolerancia_geometrica_m`, la misma unión, la misma pendiente y la misma clase de validez | Regla 11 | automático |
| CA-39e | GIVEN un camino fantasma WHEN se toma una captura THEN se distingue de los tramos ya colocados y muestra su marca de validez (qué se mira: contorno distinto, validez legible en escala de grises) | Requisitos visuales | captura |
| CA-40 | GIVEN el cursor enganchado a un tramo, a un cruce, a un nodo de 3 ramas, al extremo de un camino y al primer nodo del propio trazo WHEN se mira el anuncio THEN dice "unión en T", "cruce en X", "unión a nodo (3 → 4 ramas)", "prolongar camino" y "cerrar anillo" | Regla 11 | automático |
| CA-41 | GIVEN un nodo seleccionado en rasante fija, con su vecino a 120 m y a 30 m WHEN se escribe 123,0 THEN el nodo está a 123,00 m y el tramo muestra 5,71° (10,0 %); con el cuentagotas sobre un punto a 121,5 m, 121,50 m | Regla 12 | automático |
| CA-42 | GIVEN un nodo de unión con un camino existente WHEN se escribe otra altura THEN la altura no cambia, porque manda la del camino existente (`logistica/caminos`, regla 1) | Regla 12 | automático |
| CA-43 | GIVEN el cuentagotas sobre un lecho a 118,00 m con 0,70 m de agua WHEN se toma la altura THEN toma 118,00 y muestra 118,70; con el modificador de superficie, toma 118,70 etiquetada "superficie del agua, hoy" | Casos límite | automático |
| CA-44 | GIVEN un trazo que cruza un cauce WHEN el agua tiene 0,50 m THEN se propone un vado; con 0,51 m, una pasarela; el botón del cruce lo cambia; el cruce tiene el aviso de nivel estacional | Regla 13 | automático |
| CA-45 | GIVEN un cruce cambiado a mano a vado con 0,3 m de agua WHEN el agua sube a 0,6 m THEN sigue siendo un vado, ahora con el aviso "nacerá Cortado", y no vuelve a proponerse pasarela | Regla 13 | automático |
| CA-46 | GIVEN `holgura_pasarela_m` = 0,2 y la pasarela entre 0,5 y 4 m WHEN el agua tiene 0,3, 0,1 y 0,8 m THEN se proponen 0,5, 0,5 y 1,0 m sin aviso | F2 | automático |
| CA-47 | GIVEN la misma configuración WHEN el agua tiene 3,9 m THEN se proponen 4 m con "margen escaso: 0,1 m"; con 4,0 m y 4,5 m, 4 m con "nacerá Cortada"; en los tres casos el plano se puede confirmar | F2 | automático |
| CA-48 | GIVEN `luz_pasarela_max_m` = 15 WHEN un cruce oblicuo deja 16 m de trazo dentro del cauce THEN la pasarela es no construible con el motivo "luz máxima" | Regla 13 | automático |
| CA-49 | GIVEN una pasarela con accesos en rasante fija WHEN se sube su altura de 1 a 3 m THEN las pendientes y los cortes de los accesos se recalculan y se muestran | Regla 13 | automático |
| CA-50 | GIVEN un sendero recto de 8 celdas WHEN se marcan sus dos extremos THEN el plano pasa por todas las celdas con sendero; con un quiebro de 90°, todas sus curvas tienen radio ≥ 5 m | Regla 14 | automático |
| CA-51 | GIVEN dos puntos sobre senderos con un hueco de 3 celdas sin sendero WHEN se convierten THEN el hueco es un tramo recto marcado como hueco en la ficha | Casos límite | automático |
| CA-52 | GIVEN un camino construido WHEN se añade un nodo, se borra un nodo, se divide el camino o se borra un segmento THEN el plano de edición solo contiene los tramos afectados y su coste; tras dividir hay dos caminos que comparten el nodo | Regla 15 | automático |
| CA-53 | GIVEN dos nodos sueltos de un camino partido WHEN se arrastra uno sobre el otro THEN el plano de edición los reúne en un nodo | Regla 15 | automático |
| CA-54 | GIVEN un tramo en obra WHEN se confirma una edición que lo toca THEN antes aparece una confirmación aparte que explica que lo pendiente se cancela | Regla 15 | automático (doble de obras) |
| CA-55 | GIVEN un vado Cortado con 0,7 m de agua WHEN el cursor pasa por encima THEN la ficha muestra tipo, ancho, pendiente, "Cortado" y "agua 0,7 m sobre el vado" | Regla 16 | automático |
| **Herramienta de terreno** | | | |
| CA-56 | GIVEN la herramienta de terreno WHEN se abre THEN ofrece las 6 subherramientas, y la tabla de formas es: nivelar, excavar, rellenar y plano inclinado en área y lineal; terraza solo en área; muro solo lineal | Reglas 17 y 18 | automático |
| CA-57 | GIVEN un área con puntos a 99, 100 y 101 m y objetivo 100 m WHEN se previsualiza con excavar, rellenar y nivelar THEN cambian, respectivamente, solo el de 101; solo el de 99; los dos; el de 100 no cambia nunca | Regla 19 | automático |
| CA-58 | GIVEN una altura objetivo de 120,00 m WHEN se pulsa 3 veces subir THEN es 120,75 m (`paso_altura_m` = 0,25) | Regla 19 | automático |
| CA-59 | GIVEN una zanja lineal de 40 m ladera abajo, de 120 a 116 m, con 1 m de profundidad relativa y pendiente de fondo siguiendo el terreno WHEN se previsualiza THEN el fondo está 1,00 m por debajo del terreno en cada vértice | Regla 19 | automático |
| CA-60 | GIVEN un plano inclinado con bordes paralelos de 120 y 123 m a 30 m WHEN se calcula THEN h a 10 m del inicio es 121,00 m (± 0,01), ningún punto pasa de 120 ni de 123, y se muestra 5,71° (10,0 %) | F1, regla 20 | automático |
| CA-61 | GIVEN un borde inicial de (0,0) a (0,20) a 120 m y uno final de (30,0) a (40,20) a 123 m WHEN se calcula en (10,0) THEN d_ini = 10, d_fin = 20 y h = 121,00 m (± 0,01) | F1 | automático |
| CA-62 | GIVEN `separacion_bordes_min_m` = 2 WHEN el segundo borde se coloca a 1,99 m del primero THEN no se coloca; a 2,00 m, sí | F1 | automático |
| CA-63 | GIVEN un plano inclinado en limo (`angulo_talud_max_grados` = 25) WHEN su pendiente es 30° THEN esa parte es no construible con el motivo "talud"; con 24°, construible | Regla 20 | automático |
| CA-64 | GIVEN una ladera uniforme de 6 m de desnivel y escalón de 2 m con muro de piedra WHEN se previsualiza THEN hay 3 escalones; sus bordes siguen las curvas de nivel; el corte y el relleno difieren menos de un 5 %; al confirmar se envían encargos normales de allanar, elevar y muro y ninguna entidad "terraza" | Regla 21 | automático |
| CA-65 | GIVEN una ladera de 5 m de desnivel y escalón de 2 m WHEN se previsualiza THEN hay 2 escalones de 2 m y uno de 1 m | Regla 21 | automático |
| CA-66 | GIVEN escalón de 2 m WHEN el área tiene 1,9 m de desnivel THEN no se puede confirmar, con "no hay desnivel para escalones"; con 2,0 m, 1 escalón | Regla 21 | automático |
| CA-67 | GIVEN muro de madera (`altura_muro_max_m` = 1,5) WHEN se pide una terraza con escalón de 2 m THEN no se acepta ese valor (máximo 1,5 m con madera) | Regla 21 | automático |
| CA-68 | GIVEN un nivelar que toca un camino, con "respetar caminos" activada WHEN se previsualiza THEN el terreno bajo el camino y al otro lado no cambia y se raya como excluido, y los taludes quedan del lado de la obra | Regla 22 | automático + captura |
| CA-69 | GIVEN el CA-68 con un camino en obra en lugar de construido WHEN se previsualiza THEN se respeta igual | Regla 22 | automático |
| CA-70 | GIVEN un nivelar junto a un camino con solo 1 m de lado de obra y un talud que necesita 4,3 m WHEN se previsualiza THEN esa parte es no construible | Regla 22 | automático |
| CA-71 | GIVEN "respetar caminos" desactivada y 12 m de camino bajo el área WHEN se previsualiza y se confirma THEN el plano raya 12,0 m (± 0,1) y antes de enviar pide la confirmación "se perderán 12 m de camino" | Regla 22 | automático |
| CA-72 | GIVEN un muro suelto de piedra con cota 101 a un lado y 99 al otro WHEN se previsualiza THEN es un solo encargo con el muro y el corte o relleno de los dos lados | Regla 23 | automático |
| CA-73 | GIVEN muro de madera con un desnivel de 1,5 m WHEN se previsualiza THEN no hay talud; con 1,6 m, el plano añade el talud encima y la parte es "ajustada" | Regla 23 | automático |
| CA-74 | GIVEN un encargo con excedente de tierra y sin acopios WHEN se previsualiza THEN el plano muestra dónde se creará el acopio automático | Regla 24 | automático + captura |
| CA-75 | GIVEN un encargo con excedente y un acopio colocado a mano WHEN se previsualiza THEN una línea va del encargo a ese acopio | Regla 24 | automático + captura |
| CA-76 | GIVEN un encargo que solapa otro, uno dentro del margen del río y uno bajo un edificio WHEN se dibujan THEN cada uno es no construible con su motivo | Reglas 3 y 25 | automático |
| CA-77 | GIVEN un encargo con un tramo bajo el agua, uno al que le falta tierra y un muro con talud añadido WHEN se dibujan THEN el primero y el segundo tienen aviso y el tercero es "ajustada", y todos se pueden confirmar | Reglas 3 y 25 | automático |
| CA-78 | GIVEN un encargo confirmado WHEN se selecciona THEN la ficha ofrece cancelar y no editar, y muestra el progreso por tramos | Regla 26 | automático (doble de obras) |
| **Casos límite** | | | |
| CA-79 | GIVEN el cursor fuera del mapa WHEN se hace clic THEN no se coloca punto y el cursor cambia de forma | Casos límite | automático |
| CA-80 | GIVEN un camino y un encargo en el mismo punto WHEN se hace clic de selección con la herramienta de terreno THEN se selecciona el encargo; con la de caminos (Editar), el camino | Casos límite | automático |
| CA-81 | GIVEN un plano inclinado con los dos bordes a 100 m WHEN se previsualiza THEN es válido y su altura objetivo es 100 m en todos los puntos | Casos límite | automático |
| CA-82 | GIVEN un plano de caminos y uno de terreno sin confirmar que se solapan WHEN se confirma el de caminos y después el de terreno THEN el primero se acepta y el segundo muestra el conflicto de solape | Casos límite | automático |
| **Rendimiento** | | | |
| CA-83 | GIVEN la semilla 42, un plano de caminos de 1 km con 40 nodos y 200 movimientos de cursor WHEN se mide la consulta de vista previa THEN el percentil 95 es menor de 100 ms en la máquina de referencia (objetivo provisional, → ADR; no bloquea la integración continua) | Requisitos visuales (respuesta) | automático (rendimiento) |

## Matriz de uniones (requisito del usuario, 2026-11-22)

Cada caso se prueba de dos formas:
- **automático:** el resultado esperado de la tabla y los invariantes;
- **captura:** una muestra por caso, en la que se mira que no haya huecos, solapes, saltos de altura ni zonas más oscuras en la unión.

**Invariantes**, que se comprueban en todas las variantes, también en las pendientes de límites:
- **I1.** El resultado es una red válida o "no construible" con un motivo. Nunca una excepción, un valor no numérico ni una geometría degenerada.
- **I2.** Cada extremo de tramo coincide con un nodo, a menos de `tolerancia_geometrica_m`.
- **I3.** No hay dos tramos que se solapen sin compartir un nodo.
- **I4.** La altura es continua en cada nodo.
- **I5.** No hay dos nodos a menos de `separacion_nodos_min_m`.
- **I6.** Toda curva tiene radio ≥ `radio_curva_min_m`.
- **I7.** El mismo estado y el mismo plano dan el mismo hash de red.
- **I8.** Trazar A y luego B da la misma red que B y luego A.

**Pendiente de límites:** el resultado de estas variantes depende del ángulo mínimo, de las ramas máximas, de la distancia mínima entre uniones o de la forma de la unión entre anchos distintos (`[PREGUNTA]` aplazada por el usuario). Hasta que se decidan, solo se comprueban los invariantes.

| ID | Caso | Variante | Resultado esperado |
|----|------|----------|--------------------|
| CU-01 | T a mitad de un tramo recto | 90° | Limpia: nodo de 3 ramas |
| | | 60°, 30°, 15° y 5° | Pendiente de límites |
| CU-02 | X entre dos tramos rectos | 90° | Limpia: nodo de 4 ramas |
| | | 45°, 15° y 5° | Pendiente de límites |
| CU-03 | Unión sobre una curva | Interior y exterior, con radio ≥ 2 × `radio_curva_min_m` | Limpia |
| | | Cerca del radio mínimo | Pendiente de límites |
| CU-04 | Unión en un nodo existente | Nodo de 2 o de 3 ramas, más una nueva | Limpia: 3 o 4 ramas |
| | | Nodo de 4 o de 5 ramas, más una nueva | Pendiente de límites |
| CU-05 | Prolongación desde un extremo | En línea, con quiebro de 90°, 45° y 10°, y en curva tangente | Limpia: el extremo pasa a nodo de 2 ramas |
| CU-06 | Casi paralelos | Bandas que se solapan sin cruzarse | No construible: "solape" |
| | | Bandas separadas por una franja menor que un ancho | Pendiente de límites |
| CU-07 | Uniones próximas | Dos T a 1 m | No construible: separación de nodos |
| | | Dos T a 3 y 10 m; una T y una X a 2 m; tres uniones en 5 m | Pendiente de límites |
| CU-08 | Unión junto a una curva cerrada | A menos de un radio mínimo de la curva | Pendiente de límites |
| CU-09 | Unión y cruce de cauce | Sobre el tablero de una pasarela o dentro de un vado | No construible: "unión sobre un cruce" |
| | | A 1 m de un vado o de una pasarela | No construible: separación de nodos |
| | | A 5 m | Pendiente de límites |
| CU-10 | Ramas distintas | Alturas iguales | Limpia |
| | | Desnivel con el que el tramo nuevo cabe en la pendiente máxima | Ajustada: altura de unión |
| | | Desnivel con el que no cabe | No construible, sin nodo (`logistica/caminos`, casos límite) |
| | | Rama en "seguir el terreno" y rama en rasante fija | Limpia, con I4 |
| | | Anchos 1,5 y 4 m | Pendiente de límites (forma de la unión) |
| CU-11 | Cruce consigo mismo y anillos | Lazo libre amplio | Limpia: nodo X en el cruce |
| | | Último punto sobre el primer nodo | Limpia: anillo cerrado, sin X |
| | | Lazo pequeño o cruce agudo | Pendiente de límites |
| CU-12 | Edición de uniones | Mover 5 m un nodo de 4 ramas sin cruzar nada | Plano de edición con los 4 tramos |
| | | Borrar una rama de un nodo de 3, con las otras dos iguales | El nodo desaparece y sus dos tramos se unen |
| | | Borrar una rama de un nodo de 3, con las otras dos de distinto ancho | El nodo se queda con 2 ramas |
| | | Borrar un nodo de unión entero | Se borran los tramos que llegan a él |
| | | Dividir un tramo a 1 m de una unión | No construible: separación de nodos |
| CU-13 | Trazar encima de un camino | Coincidencia total y parcial, mismo ancho | Se reutiliza la parte coincidente, marcada y sin coste |
| | | Coincidencia con otro ancho | Esa parte es una edición del ancho del camino existente |
| CU-14 | Pasar exactamente por un nodo | Trazo recto que atraviesa un nodo de 2 ramas | Limpia: nodo de 4 ramas, sin nodos nuevos a su lado |
| CU-15 | Un trazo cruza varios caminos | Tres caminos paralelos separados 10 m | Limpia: 3 uniones |
| | | Dos caminos separados 1,5 m | No construible: separación de nodos |
| CU-16 | Unión con un camino en otro estado | En obra, Cortado y con un nodo suelto | Limpia en los tres; con el nodo suelto, se reúne |
| CU-17 | Mover un nodo hasta cruzar otro camino | Un tramo del nodo movido cruza un camino a 90° | El plano de edición incluye la X nueva |
| CU-18 | Terraformación sin "respetar caminos" sobre un nodo de 3 ramas | El área cubre el nodo | El nodo se borra y cada rama queda con un nodo suelto en el borde del área |
| CU-19 | Orden y persistencia | A luego B frente a B luego A | Mismo hash (I8) |
| | | Guardar y cargar una red con uniones de 3 y 4 ramas | Misma topología y mismo hash |
| | | Cancelar un plano confirmado que creó una T sobre un camino existente | El camino existente vuelve a su nodo y sus tramos originales |
