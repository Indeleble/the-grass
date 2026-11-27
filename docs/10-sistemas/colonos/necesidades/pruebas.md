---
titulo: Pruebas — Necesidades
sistema: colonos/necesidades
estado: borrador
fecha: 2026-11-27
relacionados: [./especificacion.md]
---

# Pruebas — Necesidades

Con los valores propuestos en «Parámetros» de la especificación, salvo que el criterio diga otros. Las cifras salen de las fórmulas F1 a F6.

Convenciones:
- «Arnés» es un test que ejecuta este sistema directamente, con colonos, fuentes y clima de entrada, sin trabajo, transporte, ciclo de vida ni edificios, que todavía no tienen especificación. El colono llega a su fuente en el mismo paso en que decide ir, y la temperatura mínima de cada día es un dato de entrada.
- Los pasos son de `paso_mundo_s` = 60 s (`dt_h` = 0,016667 h), y los días empiezan a las 06:00 con el horario de la regla 5, salvo que se diga otra cosa. «Día completo» no es el primer día parcial.
- Las igualdades «exactas» se comprueban con ± 1e-9, o con exactitud si el tipo numérico del ADR lo permite.
- «Justo por debajo» y «justo por encima»: ± 0,001 en los reales.
- Los criterios que necesitan transporte, trabajo, ciclo de vida, edificios o inicio y fin se ejecutan en el arnés hasta que existan esas especificaciones: CA-16, CA-21 a CA-25, CA-34 a CA-36, CA-41 a CA-43 y CA-48 quedan pendientes de ellas para su versión final.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN los `data/` propuestos WHEN se cargan THEN hay cuatro necesidades con nivel (agua, comida, descanso, calor) y la condición refugio, con IDs de texto estables, y el horario tiene las ocho franjas de la regla 5 | Reglas 1 y 5; Parámetros | automático |
| CA-02 | GIVEN un adulto con agua 100 WHEN pasan 24 h sin servirse THEN el agua vale 4 (± 1e-6); con comida 100 y las mismas 24 h, 52 | Regla 3, F1 | automático |
| CA-03 | GIVEN un adulto con agua 100 WHEN pasa un paso de 60 s THEN el agua baja 0,066667 (± 1e-6); y con 60 pasos consecutivos baja 4 (± 1e-6): el resultado no depende de partir la hora en pasos | F1 | automático |
| CA-04 | GIVEN un niño de 13,999 años y un adulto de 14,0 años, los dos con comida 100 WHEN pasan 24 h sin servirse THEN la del niño vale 76 y la del adulto, 52 | F1, `factor_consumo_nino`, `edad_adulta_anios` | automático |
| CA-05 | GIVEN un niño de 13,999 años con descanso 100 y calor con frío 7 °C WHEN pasan 16 h despierto y 24 h THEN su descanso vale 36 y su calor baja igual que el de un adulto (4,2 puntos por hora): el factor del niño solo toca agua y comida | F1, caso 9 | automático |
| CA-06 | GIVEN un adulto con agua 60 en una fuente de agua visible WHEN bebe THEN toma 1,25 l (± 1e-9), y su agua vale 100 al aplicarse el comando | F2 | automático |
| CA-07 | GIVEN un adulto con comida 70 y otro con comida 40 WHEN comen THEN el primero consume 0,9375 kg y su nivel pasa a 100, y el segundo, 1 kg (el tope de `kg_max_comida`) y su nivel pasa a 72 | F2 | automático |
| CA-08 | GIVEN un colono con plaza, `Tmin_hogar` = 3 °C y calor 100 WHEN pasa 1 h THEN el calor baja 4,2 (± 1e-9); y para volver a 100 quema 0,007 m³ de leña | F4, F2 | automático |
| CA-09 | GIVEN `Tmin_hogar` = 10 °C WHEN pasa 1 h THEN el calor no baja; con 9 °C baja 0,6; con 12 °C, 0 | F4, caso 12 | automático |
| CA-10 | GIVEN un colono sin plaza WHEN pasa 1 h con 3 °C THEN el calor baja 6,3; con −5 °C, 13,5 | F4, `factor_calor_al_raso` | automático |
| CA-11 | GIVEN una quema de 0,0168 m³ de leña WHEN se aplica THEN salen 0,0168 m³ de `lena` y entran 0,000336 m³ de `ceniza` en la misma operación, y la ceniza queda en un montón en la celda libre más cercana al punto de quema | Regla 15, F5; recursos, regla 6 | automático |
| CA-12 | GIVEN el umbral de urgencia 30 y el de carencia 15 WHEN un nivel vale 30,001; 30; 15,001; 15; 0,001 y 0 THEN su estado es Cubierta, Urgente, Urgente, En carencia, En carencia y Agotada | Regla 3, Estados | automático |
| CA-13 | GIVEN agua 15, comida 10 y descanso 5 WHEN se calcula el rendimiento THEN vale 0,6; con solo el descanso en 10, 0,7; con todos por encima de 15, 1 | F3 | automático |
| CA-14 | GIVEN un adulto con descanso 100 que está 16 h despierto (06:00–22:00) WHEN llega la franja `noche` THEN su descanso vale 36 | F1 | automático |
| CA-15 | GIVEN descanso 36 y plaza de vivienda, en el hogar durante 8 h de `noche` WHEN termina la franja THEN el descanso vale 100 (36 + 100, acotado) | F2, regla 16 | automático |
| CA-16 | GIVEN el mismo colono que llega a su hogar a las 02:00 (4 h tarde) WHEN termina la franja THEN su descanso vale 86 (36 + 4 × 12,5) | Estados («llega tarde»), caso 6 | automático |
| CA-17 | GIVEN descanso 36 y sin plaza WHEN duerme 8 h THEN vale 96 (36 + 8 × 12,5 × 0,6) | F2, `factor_descanso_al_raso` | automático |
| CA-18 | GIVEN un colono sin plaza que empieza con descanso 100 a las 06:00 del día 1 WHEN pasan los días THEN a las 06:00 del día 7 vale 76, a las 22:00 del día 6, 16 (sin carencia) y a las 21:15 del día 7 entra En carencia | Regla 16 (campamento al raso, decidido), F1, F2 | automático |
| CA-19 | GIVEN la franja `mediodia` (cubre agua y comida) y un colono con comida 90 WHEN empieza la franja THEN acude a comer; con comida 91 no acude | Regla 10, `umbral_servicio` | automático |
| CA-20 | GIVEN un colono en `trabajo_manana` con agua 30 y una fuente alcanzable WHEN corre el paso THEN interrumpe el trabajo para beber y vuelve a su puesto; con agua 31 no lo interrumpe | Regla 11, `umbral_urgente` | automático |
| CA-21 | GIVEN un colono con comida 30 y sin existencias de comida en la colonia WHEN pasan 2 h THEN no se mueve a ninguna parte, trabaja o hace lo que le toca, y su comida baja 4 | Regla 10, caso 1 | automático |
| CA-22 | GIVEN dos colonos (identificadores 3 y 7) que piden a la vez lo último de la comida libre (0,9375 kg, que cubre una sola ración) WHEN se aplican los comandos THEN el colono 3 consume y el 7 queda rechazado sin cambios, y en el paso siguiente el 7 elige otra fuente o sigue sin servirse | Regla 12, caso 3 | automático |
| CA-23 | GIVEN un colono con hambre y dos almacenamientos con comida a igual coste de camino WHEN elige THEN toma el de menor identificador; con el coste distinto, el de menor coste | Regla 12 | automático |
| CA-24 | GIVEN 3 viviendas de 4 plazas y 12 colonos sin plaza WHEN se asignan en el paso diario THEN los 12 tienen plaza, por identificador de colono; un colono 13 queda al raso | Regla 16 | automático |
| CA-25 | GIVEN los 12 con plaza y una vivienda nueva de 4 plazas WHEN se asigna THEN nadie pierde la plaza que tiene y el colono 13 recibe una; al demolerse una vivienda, sus 4 colonos pasan a sin plaza en el paso diario siguiente | Regla 16, caso 5 | automático |
| CA-26 | GIVEN un horario que (a) deja 23 h cubiertas, (b) solapa dos franjas, (c) no tiene franja `dormir`, (d) tiene un límite que no es múltiplo de `paso_mundo_s`, (e) tiene `dormir` de 4 h con el descanso propuesto, (f) tiene `umbral_urgente` ≤ `umbral_carencia` WHEN se validan THEN cada uno se rechaza con un mensaje que nombra la franja o el parámetro | Parámetros, caso 14 | automático |
| CA-27 | GIVEN el horario propuesto WHEN se calcula la jornada vigente THEN vale 8 h (4,5 + 3,5), igual que `jornada_referencia_h` de atributos, y el tiempo libre vale 4 h (2 + 2) | Reglas 7 y 8 | automático |
| CA-28 | GIVEN el horario propuesto y las franjas propuestas de `partida/tiempo` WHEN se validan juntos THEN los límites de `dormir` y `trabajo` coinciden con los de tiempo; si se mueve el fin de `trabajo_tarde` a 16:00 sin mover la franja de tiempo, se rechaza | Regla 6 | automático |
| CA-29 | GIVEN un adulto que bebe 3 l a lo largo de un día completo WHEN se cierra el día THEN hay extracciones por 3,0 l (± 1e-6) y, en el paso diario, un aporte de 3,0 l a la celda de su hogar emitido por este mismo sistema | Regla 13; hidrología, W11 | automático |
| CA-30 | GIVEN una extracción de agua que hidrología rechaza porque no queda lámina en la celda WHEN se aplica el comando THEN el nivel no cambia, la cantidad no se crea, y el colono vuelve a elegir fuente en el paso siguiente | Regla 12, caso 4 | automático |
| CA-31 | GIVEN 12 adultos, un almacenamiento con 540 kg de comida y 10 días completos sin producir WHEN termina THEN la comida consumida más la variación de niveles equivale al desgaste: Σ consumido = (Σ desgaste − Σ Δnivel) / 32 (± 1e-6 kg); y el consumo medio es de 1,5 kg por colono y día (± 0,05) | F6, regla 23 | automático |
| CA-32 | GIVEN 12 colonos con plaza, `Tmin_hogar` = 3 °C durante 15 días y leña de sobra WHEN termina THEN la leña consumida más la variación de niveles de calor / 6.000 vale 3,024 m³ (± 1e-6); con los 12 al raso, 4,536 m³ | F4 (calibración) | automático |
| CA-33 | GIVEN la quema de CA-32 WHEN termina THEN hay 0,06048 m³ de ceniza (con plaza) en montones, la ceniza no cuenta en las existencias de la colonia, y F4 de recursos cuadra: entradas − salidas = existencias + tránsito + obras + sueltas | Regla 15, F5; recursos | automático |
| CA-34 | GIVEN un adulto con agua 0 desde el instante t0 WHEN pasan 71,99 h THEN no hay comando de muerte; a las 72,0 h este sistema emite a ciclo de vida el comando de muerte por privación con la necesidad `agua` | Regla 19 | automático |
| CA-35 | GIVEN un colono con comida 0 WHEN pasan 191,99 h y 192 h THEN a las 192 h se emite el comando; GIVEN un colono con descanso 0 durante 500 h THEN no se emite ninguno (`letal` = no) | Regla 19 | automático |
| CA-36 | GIVEN un colono con agua 0 durante 40 h que bebe y vuelve a 100 WHEN vuelve a 0 THEN sus horas de agotamiento empiezan en 0 | Regla 19 | automático |
| CA-37 | GIVEN un colono que pasa a En carencia de comida WHEN termina el paso THEN aparece el aviso `colono_en_carencia` crítico con identidad `comida`, con pausa automática y con icono con el texto «hambre» sobre el colono; con un segundo colono en carencia, el texto dice «2 colonos» y no hay segunda pausa; cuando todos superan el umbral, el aviso pasa a Resuelto en espera | Regla 24; avisos, reglas 2, 8, 12 y 13 | automático (arnés con avisos) |
| CA-38 | GIVEN un colono con comida Urgente y sin existencias libres de comida WHEN termina el paso THEN aparece `sin_existencias` informativo para la comida, sin pausa; con existencias libres, no aparece; con comida Cubierta y sin existencias, no aparece | Regla 24, caso 1 | automático |
| CA-39 | GIVEN todos los textos de aviso, de panel y de resumen de este sistema WHEN se comprueban THEN ninguno contiene una predicción («se acabará», «quedan N días», «para N días», «en N horas»), y ninguna plantilla recibe como dato un cálculo de tiempo futuro | Regla 20 | automático (análisis de plantillas) |
| CA-40 | GIVEN la misma semilla, el mismo registro de comandos y los colonos procesados en el orden de ID y en otro orden WHEN se simulan 20 días THEN el estado y el hash son idénticos; y a 1x, 5x y 50x también | Regla 22; tiempo, regla 10 | automático |
| CA-41 | GIVEN un colono recién nacido WHEN nace THEN tiene los cuatro niveles en 100, y su plaza es la de sus padres si ciclo de vida publica la familia (en el arnés, la declarada) | Caso 8 | automático |
| CA-42 | GIVEN un colono con reservas pendientes que muere WHEN se aplica la muerte THEN sus niveles se congelan, su plaza se libera, y sus reservas se cancelan sin cambiar las existencias | Caso 7 | automático |
| CA-43 | GIVEN un colono que interrumpe su trabajo 0,4 h para beber WHEN trabajo cuenta sus horas THEN esas 0,4 h no cuentan como trabajadas y su puesto no cambia; y GIVEN descanso agotado (0) THEN no está disponible para el puesto hasta que supera 15 durmiendo | Reglas 11 y 18; requisitos 1 a 4 | automático |
| CA-44 | GIVEN `Tmin_hogar` = −10 °C con plaza y calor 100 WHEN pasan 8,33 h sin servirse THEN llega a 0 (12 puntos por hora); el colono atiende la necesidad más de una vez al día mientras haya leña | Caso 11, F4 | automático |
| CA-45 | GIVEN un colono con plaza, `Tmin_hogar` = 3 °C, calor 100 y sin leña en la colonia WHEN pasan 23,8 h THEN el calor es 0, y a las 95,8 h (23,8 + 72) se emite el comando de muerte; al raso, a las 87,9 h | Caso 10, regla 19 | automático |
| CA-46 | GIVEN un colono que empieza a las 08:00 en el primer día parcial WHEN corre THEN sigue la franja `trabajo_manana` desde las 08:00 con todos los niveles en 100 | Caso 16 | automático |
| CA-47 | GIVEN un mod que añade una necesidad con nivel que se cubre con un recurso `alimento` adicional WHEN se carga THEN el colono la sirve con la misma regla 10, y un recurso con la etiqueta `alimento` cubre la comida | Reglas 1 y 27 | automático |
| CA-48 | GIVEN el valle con agua, almacenamientos, viviendas y caminos construidos WHEN se mira un día a 1x THEN los colonos salen de casa, beben en la orilla, comen donde está la comida y vuelven al anochecer; los colonos al raso se ven tumbados junto al campamento; el icono de carencia con texto se ve a la distancia normal de cámara y de noche; la pila de leña baja con el frío y la ceniza se ve junto a ella | Requisitos visuales; regla 24 | captura, con revisión del usuario |
| CA-49 | GIVEN el panel del colono y el resumen de la colonia WHEN se consultan THEN muestran los niveles (número y barra), el estado en texto, el hogar o «Al raso», la mínima de hoy y el consumo de ayer; no muestran ningún tiempo hasta agotarse; y ninguna información depende solo del color | Requisitos de interfaz; regla 20 | captura, con revisión del usuario |
| CA-50 | GIVEN una colonia de 12 colonos, la semilla fija de los soak y 20 años de juego con el invierno y el verano de cada año WHEN termina THEN F4 de recursos cuadra para `comida`, `lena` y `ceniza`; ningún nivel sale de 0–100; la ceniza solo crece; no hay dos ejecuciones con hash distinto; y se anota cuánta leña y comida salieron por año para la calibración conjunta | Regla 23, casos 20 y 21; calibración conjunta con el soak (decidido) | soak |
