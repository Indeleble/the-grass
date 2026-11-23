---
titulo: Pruebas — Terraformación
sistema: mundo/terraformacion
estado: borrador
fecha: 2026-11-23
relacionados:
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/agua/hidrologia/pruebas.md
---

# Pruebas — Terraformación

Los nombres entre comillas invertidas son parámetros de `data/` (ver la especificación). Los valores de los ejemplos son los iniciales propuestos.

**Cómo se prueban.**
- **Automático (validación):** en el modo de validación, que aplica los tramos directamente, en el orden mínimo de la regla 3.
- **Automático (doble de obras):** los criterios que necesitan estados de tramo, colonos o transporte usan en el test un doble de `construccion/obras` y de `logistica/transporte` que avanza los tramos y entrega lo pedido cuando el test lo dice. Hasta que existan esas especificaciones, el doble solo cumple lo que dice esta especificación.
- **Tolerancias:** alturas y distancias con la tolerancia de la celda que fije el ADR (→ ADR del spike R-01/R-04/R-06; hasta entonces, 1e-6 m); ángulos, 1e-6°. Los volúmenes del balance son exactos (regla 4).

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN un encargo de allanar en llano sin caminos WHEN termina THEN cada celda del área está a la altura objetivo (± tolerancia) | Regla 1 | automático (validación) |
| CA-02a | GIVEN una excavación de 1 m en limo llano WHEN termina THEN el fondo está a la cota objetivo y el talud de cada borde mide 2,14 m (F4) | Reglas 1 y 8 | automático (validación) |
| CA-02b | GIVEN una elevación de 2 m en llano WHEN termina THEN la cota es la objetivo y el talud de cada borde mide 4,29 m (el menor ángulo de tierra, limo a 25°) aunque el relleno sea de grava | Reglas 1 y 8 (D1) | automático (validación) |
| CA-02c | GIVEN una zanja lineal de 50 m, 2 m de fondo y 1 m de honda en limo llano WHEN termina THEN el corte es de 207 m³ (± 1 m³, sin extremos) | Regla 1, F1 | automático (validación) |
| CA-03 | GIVEN un plano sin confirmar WHEN pasan 1000 pasos THEN el hash del terreno es el inicial | Regla 2 | automático (validación) |
| CA-04 | GIVEN un tramo de 4 × 4 m que termina WHEN se aplica THEN ninguna lectura intermedia de sus celdas muestra una altura entre la inicial y la final, y `agua/hidrologia` recibe la lista de celdas cambiadas en el mismo paso | Regla 3 | automático (validación) |
| CA-05 | GIVEN 100 secuencias de encargos con semilla fija, con cancelaciones, roca y varios sustratos WHEN se cuenta después de cada paso THEN, para cada sustrato y con suelo o sin él, tierra excavada = rellenada + en acopios + reservada + en tránsito, exacto; y la piedra producida = piedra en acopios + gastada en muros + en tránsito | Regla 4, F2 | automático (doble de obras) |
| CA-06 | GIVEN un encargo con corte 300 m³ y relleno 250 m³ en tierra WHEN se ejecuta THEN no pide tierra de fuera y el acopio recibe 50 m³; con corte 250 y relleno 250, el acopio no recibe nada; con corte 249,9, pide 0,1 m³ | Regla 4, F2 | automático (doble de obras) |
| CA-07 | GIVEN un tramo de relleno de 10 m³ y los acopios vacíos WHEN le toca THEN pasa a "esperando tierra" y tras 100 pasos su altura no ha cambiado; al entregar 10 m³ pasa a Pendiente y, al ejecutarse, termina | Regla 4, estados del tramo | automático (doble de obras) |
| CA-08a | GIVEN una llanura con 1 m de limo con suelo sobre grava WHEN se excavan 1,00 m THEN no aflora grava; con 1,01 m, la superficie es grava | Regla 6 | automático (validación) |
| CA-08b | GIVEN grava en la superficie WHEN se rellena con 0,5 m de grava y 1 m de limo con suelo THEN la columna es, de arriba abajo, limo con suelo 1 m, grava 0,5 m, grava del fondo | Regla 6 | automático (validación) |
| CA-09 | GIVEN 0,5 m de limo con suelo rellenados sobre grava (`espesor_capa_m` = 1) WHEN se consulta THEN no hay capa fértil y la tierra conserva la marca "con suelo"; al añadir 0,5 m más de limo con suelo, hay capa fértil de 1 m | Regla 6 (D9) | automático (validación) |
| CA-10 | GIVEN 10 m³ de corte en roca WHEN termina THEN produce 10 m³ de piedra en el acopio y cuesta 10 × 2 × 6 = 120 h; con `factor_trabajo_roca` 2 y 20, 40 h y 400 h; y con solo piedra en el acopio, un relleno queda en "esperando tierra" | Regla 7, F2, F3 | automático (doble de obras) |
| CA-11 | GIVEN F4 WHEN se calcula THEN Δh 0 → 0; limo 25°, Δh 2 en llano → 4,29 m (± 0,01); a 10° → 11,34 m; grava 35° → 2,86 m; roca 90° → 0 sin error numérico | F4 | automático |
| CA-12 | GIVEN F4 en ladera uniforme, limo 25°, Δh 2 WHEN el terreno baja 20° en el sentido del talud THEN 19,5 m (± 0,1); si sube 20°, 2,41 m; si baja 25,00° o 30°, no aterriza y esa parte no es construible sin muro | F4, regla 8 | automático |
| CA-13 | GIVEN un corte de 3 m en 1 m de limo (25°) sobre grava (35°) WHEN se calcula su talud THEN el perfil se quiebra en el cambio de estrato y el ancho es 2,14 + 2,86 = 5,00 m (± 0,01); si el fondo es roca, el ancho es 2,14 m y la parte de roca es vertical | Regla 8 (D1), F4 | automático |
| CA-14 | GIVEN un muro de piedra WHEN sostiene 3,00 m THEN es válido; con 3,01 m, muro de 3 m más talud encima; con madera, 1,50 válido y 1,51 con talud; con 4 m en piedra sobre limo, 1 m de talud de 2,14 m | F5, regla 9 | automático |
| CA-15 | GIVEN 30 m de muro de piedra de 1,5 m WHEN se calcula THEN el material es 22,5 m³ de piedra, el trabajo 180 h y el muro ocupa 0,5 m de espesor en la huella | F5, F3, regla 9 | automático |
| CA-16 | GIVEN un lote de terraza terminado y los mismos encargos confirmados sueltos WHEN se comparan THEN el terreno tiene el mismo hash, y el estado guardado no contiene ningún objeto "terraza" | Regla 10 | automático (validación) |
| CA-17a | GIVEN un encargo cuya huella toca un edificio solo con su talud WHEN se valida THEN no es construible | Regla 11 | automático |
| CA-17b | GIVEN un encargo cuya huella queda a 50,00 m de la entrada del río WHEN se valida THEN es construible; a 49,99 m, no; y lo mismo en la salida | Reglas 8 y 11 | automático |
| CA-17c | GIVEN un camino que atraviesa el área y "respetar caminos" activada WHEN termina el encargo THEN ninguna celda bajo el camino cambia, la obra se ha hecho a los dos lados y cada lado tiene su talud dentro del área, contra el camino | Regla 11 | automático (validación) |
| CA-17d | GIVEN un camino y "respetar caminos" desactivada WHEN termina el tramo que pisa el camino THEN se borra solo la parte del camino bajo la huella, el camino queda partido y no llega material a ningún acopio | Regla 11 | automático (validación) |
| CA-17e | GIVEN el encargo que pide un camino de rasante fija WHEN se ejecuta THEN el camino conserva todos sus tramos | Regla 11 | automático (validación) |
| CA-18 | GIVEN un encargo en curso WHEN se valida otro cuya huella comparte una celda con la suya, también solo por un talud THEN no es construible; si las huellas se tocan sin compartir celda, o el primero ya terminó, sí | Caso límite del solape | automático |
| CA-19 | GIVEN un tramo de corte en ejecución WHEN una de sus celdas tiene 0,07 m de agua (0,05 + 0,02) THEN pasa a Bajo agua; con 0,06 m no cambia; al bajar todas de 0,05 m vuelve a Pendiente con su trabajo hecho | Regla 14 | automático (doble de obras) |
| CA-20 | GIVEN un tramo de relleno con agua sobre él WHEN le toca THEN se ejecuta | Regla 14 (D7) | automático (doble de obras) |
| CA-21 | GIVEN un encargo empezado con un tramo terminado, uno en ejecución y 3 m³ de tierra en tránsito WHEN se cancela THEN el tramo terminado se queda, el otro no cambia de altura, los 3 m³ llegan al acopio, el borde vertical se cierra con talud cortando el lado alto sin pedir tierra, y el encargo pasa por Cerrando a Cancelado; si el lado alto es un tramo de camino construido, el cierre rellena el lado bajo y el camino no cambia | Regla 12, estados | automático (doble de obras) |
| CA-22 | GIVEN un lote de 3 encargos, uno terminado WHEN se cancela uno de los otros THEN los tres quedan cancelados y el terminado conserva su terreno | Reglas 10 y 12 | automático (doble de obras) |
| CA-23 | GIVEN un encargo sin empezar WHEN se cancela THEN el terreno, los acopios y las plantas no cambian | Regla 12, estados | automático (doble de obras) |
| CA-24 | GIVEN 7 plantas en la huella, 3 en el talud, con 3 de leña por planta WHEN se ejecuta THEN las 7 se retiran antes de que cambie su celda, dejan 21 de leña y suman 7 × `horas_retirar_planta` al trabajo | Regla 13, F3 | automático (validación) |
| CA-25 | GIVEN un tramo con 10 m³ de tierra, 5 de roca, 20 de relleno y 8 m² de muro de madera WHEN se calcula su trabajo THEN es 116 h; con todos los volúmenes en 0, 0 h | F3 | automático |
| CA-26 | GIVEN una zanja que une un meandro abandonado con el cauce WHEN obras elige el orden THEN el tramo de la conexión es el último; con el penúltimo terminado no entra agua en el meandro, y tras el último el agua corre hacia él en los pasos que fija hidrología | Regla 3, interacción con hidrología (momento de la Fantasía) | automático (doble de obras) |
| CA-27 | GIVEN un encargo con corte y relleno y el acopio vacío WHEN obras lo ejecuta THEN los cortes van antes que los rellenos que esperan su tierra, la tierra va directa de tramo a tramo y ningún tramo se bloquea; un tramo mixto se ejecuta como corte y luego relleno | Regla 3 (D2), regla 4 | automático (doble de obras) |
| CA-28 | GIVEN un muro suelto WHEN se ejecuta THEN el muro va antes que los tramos que tocan su línea | Reglas 3 y 9 | automático (validación) |
| CA-29 | GIVEN un excedente y ningún acopio WHEN termina el tramo THEN se crea un acopio fuera de la huella, de edificios, de caminos y del agua; con dos acopios a la misma distancia, va al de menor identificador; con un acopio lleno (`capacidad_acopio_m3`), se crea otro al lado | Regla 5 | automático (doble de obras) |
| CA-30 | GIVEN el mismo estado y los mismos comandos WHEN se ejecutan dos veces, con el orden de llegada de los comandos de un mismo paso cambiado THEN el hash del terreno, los acopios y los estados es el mismo; y un encargo enviado por un mod da el mismo resultado que el del jugador | Regla 16 | automático |
| CA-31 | GIVEN un plano inclinado en limo (25°) WHEN su superficie tiene 25,01° en alguna dirección, también en diagonal a la rejilla THEN esa parte no es construible; con 25,00°, sí; y una ladera natural de 30° que el encargo no toca no cuenta | Regla 8 | automático |
| CA-32 | GIVEN un encargo con talud contra un camino con "respetar caminos" WHEN se valida THEN el talud queda dentro del área, se descuenta de lo nivelado y la huella no se amplía | Regla 8 (huella), regla 11 | automático |
| CA-33 | GIVEN un lote de terraza con encargos adyacentes WHEN se valida y se ejecuta THEN no hay solape entre ellos, cada muro va antes que el corte y el relleno de al lado, y el balance de tierra es el del lote | Reglas 4 y 10 | automático (doble de obras) |
| CA-34 | GIVEN un tramo de relleno esperando tierra sin tierra en ningún acopio ni corte pendiente, o un tramo bajo agua más de `dias_atasco_aviso` días WHEN pasa el tiempo THEN el tramo lleva su marca en el mundo desde que entra en ese estado y la colonia recibe el aviso | Regla 15 | automático (doble de obras) |
| CA-35 | GIVEN `data/` con un `angulo_talud_max_grados` de 5, un `factor_trabajo_roca` de 25, un `tamano_tramo_m` que no es múltiplo de la celda o un sustrato duplicado WHEN arranca THEN la validación de datos falla con su motivo | Parámetros | automático (datos) |
| CA-36 | GIVEN un encargo con altura objetivo igual a la actual enviado por el modo de validación WHEN se confirma THEN el trabajo es 0, pasa a Terminado, no crea acopio y hidrología no recibe cambios | Caso límite del encargo nulo | automático (validación) |
| CA-37 | GIVEN una semilla fija y 100 encargos aleatorios durante 365 días WHEN se ejecuta dos veces THEN el hash final es el mismo, el balance de CA-05 se cumple cada día y no hay deriva de memoria ni del coste por paso | Reglas 4 y 16 | soak |
| CA-38 | GIVEN un encargo con corte, relleno y talud, una zanja que pasa la capa, un acopio, un muro de madera y uno de piedra, un tramo bajo agua y uno esperando tierra WHEN el usuario revisa capturas con semilla y cámara fijas, cerca, lejos y en escala de grises THEN se distinguen corte, relleno y talud, la grava que aflora, el acopio, los dos muros y los dos estados, sin depender del color | Requisitos visuales | captura |
