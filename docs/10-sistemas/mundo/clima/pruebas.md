---
titulo: Pruebas — Clima
sistema: mundo/clima
estado: borrador
fecha: 2026-11-26
relacionados:
  - ./especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
---

# Pruebas — Clima

Valores por defecto de Parámetros salvo que el criterio diga otra cosa. Las tolerancias de los criterios estadísticos se fijan para que una implementación correcta pase con la semilla de la prueba. Si una tolerancia resulta demasiado estrecha, se ajusta en la revisión del qa-tester, no el diseño. La regla 20 (humo, polvo y calor de la industria) está fuera del MVP y no tiene criterio.

## Clima regional

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo |
|----|--------------------------------|--------------------------------------|------|
| CA-01 | GIVEN dos partidas con la misma semilla y los mismos `data/`, una sin órdenes y otra en la que se planta, se tala y se terraforma WHEN se simulan 10 años THEN el tipo de cada año, los días y la lámina de cada tormenta, la mínima y la máxima regionales y el viento regional de cada día son idénticos en las dos | Reglas 1, 18 y 19; D14 | automático |
| CA-02 | GIVEN un día de tormenta con T_min_reg = −5 °C WHEN hidrología aplica la tormenta THEN todas las celdas del mapa reciben la misma lámina y se suma como agua líquida a la lámina | Regla 2; casos límite (lluvia bajo cero) | automático |
| CA-03 | GIVEN 1.000 semillas distintas WHEN empieza la partida THEN el año 1 es Normal en todas | F1; regla 3 | automático |
| CA-04 | GIVEN `max_anios_secos_seguidos` = 4 WHEN se sortean 10.000 años THEN la fracción de años secos es 0,20 ± 0,015 y la de húmedos, 0,15 ± 0,015 | F1 | automático |
| CA-05 | GIVEN `prob_anio_seco` = 0,5 y `max_anios_secos_seguidos` = 1 WHEN se sortean 10.000 años THEN nunca hay dos años secos seguidos, AND la secuencia de sorteos u_n coincide con la de la misma semilla con `max_anios_secos_seguidos` = 4 (el año forzado a normal consume su sorteo) | F1; casos límite (año seco de más) | automático |
| CA-06 | GIVEN la misma semilla con el año forzado a Normal, Seco y Húmedo WHEN se calcula la primavera THEN la lluvia de la estación es 80, 48 y 112 mm respectivamente (± 0,001 mm), AND la ET0 es 4 mm por día natural en los tres, AND la temperatura y el viento de cada día son iguales en los tres | Reglas 3 y 5; F2 | automático |
| CA-07 | GIVEN 10.000 estaciones sorteadas con N = 6 y v = 0,6 WHEN se reparten las tormentas THEN caen en días distintos de la estación, cada lámina está entre 0,4 × L/N y 1,6 × L/N, y la suma de cada estación es L con un error menor que la unidad discreta del ADR | F2; regla 4 | automático |
| CA-08 | GIVEN el ejemplo de F2 (verano seco, N = 2, v = 0,6, u = (0,8; −0,4)) WHEN se reparte THEN las láminas son 6,37 y 4,43 mm (± 0,01) | F2 | automático |
| CA-09 | GIVEN N = 1 THEN la única tormenta lleva L entera. GIVEN `lluvia_mm_estacion` = 0 con N = 3 THEN todos los días de esa estación son Sin tormenta, AND las tormentas de la estación siguiente son las mismas que con `lluvia_mm_estacion` = 10 (el sorteo se consume). GIVEN N = 0 con `lluvia_mm_estacion` > 0 THEN la validación rechaza los datos con un mensaje que nombra `tormentas_por_estacion` | F2; casos límite (lluvia 0; N = 0) | automático |
| CA-10 | GIVEN `dias_por_estacion` = 10, 15 y 90, con la misma semilla WHEN se sortea una estación THEN el número de tormentas y la lluvia total de la estación son los mismos en los tres (no se escalan con `factor_calendario`) | Regla 4; `partida/tiempo` regla 4 | automático |
| CA-11 | GIVEN la misma semilla WHEN se cambian `escala_viento_ms`, `desviacion_anomalia_c` o `t_min_media_c` THEN el tipo de cada año y los días y láminas de las tormentas no cambian; AND cambiar `prob_anio_seco` no cambia la anomalía ni el viento de ningún día | Regla 18 (flujos separados) | automático |
| CA-12 | GIVEN D = 15 y `desviacion_anomalia_c` = 0 WHEN se calcula el día 8 de primavera THEN T_min_reg = 9,0 y T_max_reg = 22,0 °C; AND el día 1 de primavera, T_min_reg = 6,2 y T_max_reg = 18,73 °C (± 0,01) | F3 | automático |
| CA-13 | GIVEN `desviacion_anomalia_c` = 0 WHEN se recorre un año entero THEN la diferencia de T̄_min o T̄_max entre dos días seguidos (también del último de invierno al primero de primavera) no pasa de 0,74 °C | F3 (sin saltos) | automático |
| CA-14 | GIVEN σ = 2,5, ρ = 0,6 y A_max = 8 WHEN se sortean 100.000 días THEN la desviación típica de A es 2,5 ± 0,1, la autocorrelación entre días seguidos es 0,60 ± 0,02, y \|A\| ≤ 8 todos los días | F4; regla 6 | automático |
| CA-15 | GIVEN σ = 0 THEN A = 0 todos los días. GIVEN ρ = 0 THEN la autocorrelación es 0,00 ± 0,02. GIVEN A(d−1) = −3, z = −0,5, σ = 2,5 y ρ = 0,6 THEN A(d) = −2,8 °C (± 0,01) | F4; casos límite (tope) | automático |
| CA-16 | GIVEN la anomalía de un día recortada a −8 WHEN se calcula el día siguiente THEN parte de −8, no del valor sin recortar | Casos límite (tope de la anomalía) | automático |
| CA-17 | GIVEN λ = 4,5 y k = 2 WHEN se sortean 100.000 días THEN la velocidad media es 3,99 ± 0,05 m/s, ninguna pasa de `viento_max_ms`, y la dirección está siempre en dominante ± 60°. GIVEN u = 0,9 THEN v = 6,83 m/s (± 0,01). GIVEN λ = 0 THEN v = 0 todos los días | F5; regla 7 | automático |
| CA-18 | GIVEN 20 años con semilla fija y un valle con relieve a menos de 500 m sobre la cota de referencia WHEN se calculan las fotos THEN hay al menos un día de Helada en primavera en alguna hondonada, AND ningún sitio está en Helada en los días 6 a 10 del verano | Reglas 6, 9 y 14 (los extremos emergen) | automático |
| CA-19 | GIVEN la API de clima WHEN cualquier sistema la consulta THEN no hay lista de eventos ni dato con nombre de ola de calor, helada o vendaval: solo el clima del día, la estación, el año en curso y la foto | Regla 9 | automático |
| CA-20 | GIVEN un día de tormenta THEN la humedad ambiental regional del día es 95 %; GIVEN un día sin tormenta de verano THEN es 45 % | Regla 8; F8 | automático |

## Microclima local

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo |
|----|--------------------------------|--------------------------------------|------|
| CA-21 | GIVEN un terreno sintético WHEN se calcula F6 THEN: un fondo 15 m por debajo de su media da hond = 0,75 y expo = 0,5; una cresta 60 m por encima da hond = 0 y expo = 1,5 (recortado); una ladera de 30° orientada al sur da sol = 0,5, una al norte −0,5 y el llano 0 | F6 | automático |
| CA-22 | GIVEN el ejemplo de F7 (T_min_reg = 2,2 °C, viento 1,5 m/s, llano con hond = 0,75, sin vegetación ni agua, a la cota de referencia) THEN T_min_loc = 0,1 °C (± 0,01); AND la ladera con cob = 0,6, agua = 0,2 y hond = 0, T_min_loc = 3,4 °C; AND con T_min_reg = 0,2 °C, el llano queda en −1,9 °C y en Helada, y la ladera en 1,4 °C y en Templado | F7; Fantasía (momento de referencia) | automático |
| CA-23 | GIVEN un sitio con cualquier H, relieve y clima del día WHEN su cobertura sube de 0 a 1 THEN T_max_loc nunca sube y T_min_loc nunca baja; AND lo mismo cuando el agua cercana sube de 0 a 1 | F7; regla 11; pilar 1 | automático |
| CA-24 | GIVEN los parámetros por defecto WHEN se calculan 10.000 sitios y días al azar THEN T_min_loc ≤ T_max_loc en todos; AND GIVEN `a_veg_c` = 4 (la suma de los efectos llega a 12) THEN la validación rechaza los datos con un mensaje que nombra la amplitud mínima | F7 (validación); casos límite (`data/` que rompen la amplitud) | automático |
| CA-25 | GIVEN una hondonada con hond = 1 WHEN v_reg ≥ `v_mezcla_ms` THEN la hondonada no cambia la mínima; WHEN v_reg = 0 THEN la baja 4 °C | F7; regla 11; casos límite (viento 0) | automático |
| CA-26 | GIVEN un sitio 100 m por encima de la cota de referencia THEN su mínima y su máxima locales son 0,65 °C más bajas que las de un sitio igual a la cota de referencia | F7 (altitud) | automático |
| CA-27 | GIVEN verano (45 %), agua = 0,2 y cob = 0,6 THEN HR_loc = 58 %; GIVEN un día de tormenta con agua = 1 y cob = 1 THEN HR_loc = 100 (tope) | F8; regla 12 | automático |
| CA-28 | GIVEN v_reg = 6,8 m/s THEN una loma con expo = 1,4 y sin vegetación da 9,52 m/s, y un fondo con expo = 0,5 y cob = 0,8 da 1,77 m/s (± 0,01) | F9; regla 13 | automático |
| CA-29 | GIVEN T_min_loc = 0,0 °C THEN el sitio no está en Helada; GIVEN T_max_loc = 35,0 °C THEN está en Calor; GIVEN datos de prueba con `umbral_calor_c` bajo en que se cumplen las dos THEN está en Helada | Regla 14; Estados; casos límite (umbrales justos) | automático |
| CA-30 | GIVEN un sitio en la esquina del mapa cuyas celdas dentro del mapa en `radio_microclima_m` tienen cobertura 1 THEN su cob es 1, no la fracción que daría contar como 0 lo de fuera del mapa | Casos límite (radio fuera del mapa) | automático |

## Fases, tiempo y determinismo

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo |
|----|--------------------------------|--------------------------------------|------|
| CA-31 | GIVEN que a las 12:00 se planta vegetación junto a un sitio (o se terraforma una hondonada nueva) WHEN se consulta el microclima del sitio el resto del día THEN no cambia; AND tras la fase 5 del paso que cierra el día, la foto nueva refleja el cambio | Reglas 10 y 15; casos límite (cambios a mitad del día; hondonada nueva) | automático |
| CA-32 | GIVEN el paso que cierra el último día de un año WHEN corre THEN en las fases 1 a 4 todos los lectores ven el tipo de año, la estación y el tiempo del día que se cierra (hidrología, en su F0 de la fase 3, aplica la tormenta y el tipo del año que se cierra), AND en la fase 6 ya se ven el año nuevo, sus tormentas de primavera, el tiempo del día 1 y la foto nueva | Regla 15; `partida/tiempo` regla 12; casos límite (año, estación y día en el mismo paso) | automático |
| CA-33 | GIVEN una partida nueva WHEN corre el asentamiento THEN clima no da tormentas y da la ET0 de primavera; AND al terminar existen el año 1 (Normal), las tormentas de su primavera, el tiempo del día 1 y la foto; AND si el día 1 tiene tormenta, hidrología la aplica entera aunque el día sea parcial | Regla 16; casos límite (primer día parcial) | automático |
| CA-34 | GIVEN cualquier partida WHEN la interfaz, una capa o cualquier sistema consultan clima THEN ninguna respuesta contiene datos de un día futuro, las tormentas que quedan en la estación ni el tipo de año (salvo hidrología, que recibe el del año en curso) | Regla 17; casos límite (dato futuro) | automático |
| CA-35 | GIVEN la misma semilla y el mismo registro de órdenes WHEN se juega a 1x, a 50x y con pausas en momentos arbitrarios THEN el hash del estado de clima al cerrar cada día es idéntico | Regla 18; casos límite (pausa y velocidad); `partida/tiempo` regla 10 | automático |
| CA-36 | GIVEN una partida guardada a mitad de una estación WHEN se carga y se simulan 2 años THEN el clima regional y las fotos son idénticos a los de la misma partida sin guardar | Casos límite (guardado) | automático |
| CA-37 | GIVEN un año forzado a Seco WHEN hidrología calcula el caudal de entrada THEN usa el tipo de año que publica clima (verano a 0 m³/s); AND la lluvia que hidrología suma en sus pasos diarios de la estación es igual a la L de clima (± la unidad discreta) | Interacción con `agua/hidrologia` (F1 y regla 4 de hidrología); regla 3 | automático |
| CA-38 | GIVEN cada restricción de validación de Parámetros violada de una en una WHEN arranca el juego THEN rechaza los datos con un mensaje que nombra el parámetro, sin recortarlo | Parámetros (validación); casos límite | automático |
| CA-39 | GIVEN la semilla 42 WHEN se simulan 200 años sin órdenes THEN ningún valor de clima es NaN ni infinito, T_min ≤ T_max en todos los sitios y días, las frecuencias de CA-04 se mantienen, y dos ejecuciones dan el mismo hash | Reglas 1 a 18 (estabilidad) | soak |

## Presentación

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo |
|----|--------------------------------|--------------------------------------|------|
| CA-40 | GIVEN una semilla con una helada de primavera en el llano y una ladera arbolada junto a la charca en Templado WHEN se captura la mañana THEN el llano muestra escarcha (brillo y textura, no solo color) y la ladera no; AND a mediodía la escarcha se ha fundido | Requisitos visuales (Helada); Fantasía | captura |
| CA-41 | GIVEN un día de tormenta precedido de uno sin tormenta WHEN se capturan las 23:00 del día anterior y las 00:30 del día de tormenta THEN a las 23:00 el cielo es el de la estación, sin pista, y a las 00:30 está cubierto y llueve en todo el mapa | Requisitos visuales; regla 17 | captura |
| CA-42 | GIVEN un día con viento local alto en una loma desnuda y bajo en un fondo con bosque WHEN se captura THEN la vegetación se mueve más en la loma y se levanta polvo sobre el suelo desnudo y seco; AND un sitio en Calor muestra reverberación en las horas centrales | Requisitos visuales (viento, Calor) | captura |
| CA-43 | GIVEN la consulta de un sitio y la capa de microclima WHEN el jugador las abre THEN muestran temperatura mínima y máxima local, humedad del aire y viento de hoy, con valores al pasar el cursor, y no muestran el tipo de año ni ningún dato futuro; AND no hay indicador permanente del tiempo | Requisitos de interfaz; regla 17 | captura |
