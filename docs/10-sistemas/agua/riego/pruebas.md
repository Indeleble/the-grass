---
titulo: Pruebas — Riego
sistema: agua/riego
estado: aprobado
fecha: 2026-11-30
relacionados: [./especificacion.md]
---

# Pruebas — Riego

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|----|--------------------------------|-------|------|
| CA-01 | GIVEN el estado del mundo WHEN se lista lo que riego guarda THEN no hay objetos de riego, redes ni parcelas: solo tareas de colonos | Regla 1 | automático |
| CA-02 | GIVEN una acequia con agua junto a celdas cultivadas WHEN pasan días THEN la humedad sube en las celdas dentro del alcance lateral y no en las lejanas, sin ninguna orden de riego | Regla 2 | automático (gemela) |
| CA-03 | GIVEN una celda con acequia WHEN la zona de cultivo siembra THEN la celda ocupada no se siembra | Regla 2 | automático |
| CA-04 | GIVEN una zona con riego a mano activo y una celda sembrada con H < `h_min_pct` + `margen_humedad_pct` WHEN hay un colono libre del genérico THEN toma agua y la riega | Reglas 3 y 4 | automático |
| CA-05 | GIVEN la zona con riego a mano desactivado WHEN pasan días THEN nadie riega | Regla 3, caso 13 | automático |
| CA-06 | GIVEN dos especies con umbrales distintos WHEN H es igual THEN solo se riega la que está por debajo de su umbral | Regla 4 | automático |
| CA-07 | GIVEN celdas sin cultivo, perdidas o con agua visible WHEN se buscan celdas THEN no se riegan | Regla 4, casos 5 y 6 | automático |
| CA-08 | GIVEN dos celdas con déficit distinto WHEN se elige THEN va primero la de menor H relativa a su `h_min_pct`; en empate, el orden fijo de celdas | Regla 4 | automático |
| CA-09 | GIVEN un pozo con agua y una lámina visible a distinta distancia WHEN se elige la fuente THEN se toma la más cercana por camino dentro de `radio_toma_m` | Regla 5 | automático |
| CA-10 | GIVEN ninguna fuente a `radio_toma_m` WHEN el colono busca THEN no riega, pasa a otro trabajo y no hay aviso | Regla 5, caso 1 | automático |
| CA-11 | GIVEN verano con cauce cortado y sin pozo WHEN se pide riego THEN no hay riego | Caso 3 | automático |
| CA-12 | GIVEN limo (W_max 180), H = 30, H_obj = 50, cántaro de 15 L WHEN se calcula la dosis THEN son 0,144 m³ y 10 viajes | F1 | automático |
| CA-13 | GIVEN H ≥ H_obj WHEN se calcula la dosis THEN es 0 | F1 | automático |
| CA-14 | GIVEN un viaje WHEN se vierte THEN el aporte llena el hueco (W_max − W) y el exceso pasa a la lámina; el volumen retirado es igual al aportado | Regla 6 | automático |
| CA-15 | GIVEN el saldo de agua retirada por riego WHEN otro sistema intenta devolverla THEN aporta 0 (W11 de hidrología) | Regla 6 | automático |
| CA-16 | GIVEN un colono con el cántaro lleno que muere o se va de noche WHEN ocurre THEN el agua se aporta a la celda más cercana desde el mismo sistema | Regla 6, caso 8 | automático |
| CA-17 | GIVEN v = 1,2 m/s, d = 40 m, t_llenado 15 s, t_vertido 10 s, 6 h WHEN se calcula THEN t_ciclo ≈ 91,7 s y ≈ 3,5 m³ por día natural | F2 | automático |
| CA-18 | GIVEN ET0 = 5 mm/día WHEN se calcula el área regable de un colono THEN ≈ 0,07 ha | F2 | automático |
| CA-19 | GIVEN k = `factor_calendario` WHEN un colono riega un día de juego THEN mueve k veces el volumen por día natural | Regla 8 | automático |
| CA-20 | GIVEN un lote de agua que no hay en la fuente WHEN se pide THEN se sirve lo que hay y el aporte es el servido | Caso 2 | automático |
| CA-21 | GIVEN la misma semilla y las mismas órdenes WHEN se repite a cualquier velocidad THEN el hash es igual | Caso 11 | soak |
| CA-22 | GIVEN guardar y cargar con un colono con el cántaro lleno WHEN se continúa THEN el hash es igual y el saldo se conserva | Caso 12 | automático |
| CA-23 | GIVEN 12 colonos regando 6 h y 7,3 ha de mijo con ET0 = 5 mm/día natural WHEN solo hay riego a mano THEN el volumen regado por día natural es ≤ 12 × 3,5 = 42 m³ y cubre ≤ 12 % de la demanda (365 m³) | F2 | soak |
| CA-26 | GIVEN horas_trabajo = 0, o d = `radio_toma_m` con `t_llenado` y `t_vertido` mínimos WHEN se calcula F2 THEN volumen = 0 en el primero y el número de viajes es entero (⌊·⌋) en el segundo | F2, fronteras | automático |
| CA-27 | GIVEN un pozo en estado Seco y una lámina visible más lejana WHEN se elige la fuente THEN se toma la lámina | Regla 5 | automático |
| CA-28 | GIVEN dos fuentes a igual distancia, un pozo y una lámina WHEN se elige THEN gana el pozo; con dos láminas, el orden fijo de celdas | Regla 5 | automático |
| CA-31 | GIVEN una celda regada hace un paso (aporte pendiente de aplicar) y una foto de H anterior al riego, con H bajo el umbral en la foto WHEN riego decide de nuevo THEN decide con la vista de humedad (foto más aportes desde la foto), cuenta la celda como regada y no la vuelve a regar; el aporte llega al suelo en el paso siguiente y la vista se vacía al llegar la foto siguiente | Reglas 4 y 6; ADR-0013 D8, D9; P-8 | automático |
| CA-29 | GIVEN el cántaro de una dosis que no es múltiplo de 15 L (144 L) WHEN se riega THEN el último viaje vierte 9 L y la suma aportada es 144 L | F1, regla 6 | automático |
| CA-34 | GIVEN un colono junto a la fuente y a la celda, con un doble de hidrología que devuelve lo servido R pasos después y sirve 9 L de 15 L pedidos WHEN carga y llega a la celda antes de la respuesta THEN no emite ningún aporte en el paso de la extracción ni antes de conocer lo servido, espera, y después aporta 9 L; si muere durante la espera, el aporte de 9 L se emite igualmente al conocerse lo servido | Regla 6, caso 8; hidrología, regla 12 y CA-15h; ADR-0020 D7 | automático |
| CA-24 | GIVEN la herramienta de trazado de una acequia de campo WHEN se traza, en recta o en curva, THEN muestra el alcance lateral de hidrología junto a la curva dibujada y no deja ninguna marca al terminar | Regla 9 | captura |
| CA-25 | GIVEN un campo regado por una acequia WHEN se captura THEN se ve la franja húmeda junto a la acequia y el cultivo recuperado, sin etiquetas | Requisitos visuales | captura |
| CA-30 | GIVEN un doble de `colonos/transporte` con `velocidad_base × f_vel` = 1,2 m/s y `factor_velocidad_con_carga` = 0,85 WHEN el colono va de la fuente al campo con el cántaro lleno THEN la intención de riego pasa `f_intencion` = 0,85 (velocidad 1,02 m/s) y ρ = 0 (riego no declara masa); en el viaje de vuelta sin cántaro `f_intencion` = 1 (1,2 m/s); riego no consulta ningún sistema `colonos/movimiento` | F2; Dependencias (C-B2, 2026-11-30) | automático |
| CA-32 | GIVEN una acequia curva y otra a 45°, dadas como cadena de caras de prueba, sobre cotas de prueba con empates, un giro y un alto del terreno WHEN están construidas y la zona de cultivo siembra THEN las celdas ocupadas son exactamente la de menor cota de cada cara (en empate, la de menor índice), contadas una vez, y no se siembran; las demás, también las que la curva visible pise, no quedan ocupadas por la acequia | Regla 2, caso 14; obras, regla 3 | automático |
| CA-33 | GIVEN la acequia curva de CA-32 con lámina en sus celdas, sin lluvia WHEN pasan días THEN sube la humedad en celdas vecinas a la escalera, a los dos lados y en el giro, sin ninguna orden de riego; GIVEN dos curvas distintas que dan la misma cadena de caras y los mismos largos THEN la humedad de todas las celdas es igual | Regla 2, caso 14 | automático (gemela) |
