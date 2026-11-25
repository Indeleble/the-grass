---
titulo: Pruebas — Hidrología
sistema: agua/hidrologia
estado: borrador
fecha: 2026-11-24
relacionados:
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md
---

# Pruebas — Hidrología

Convenciones:
- Los nombres entre comillas invertidas son parámetros de `data/` (ver la especificación).
- **Datos de prueba:** los tests de Lógica usan un `data/` de prueba fijo, no el real, para que un retoque de balance no rompa los tests. Los de Integración y Soak usan el real.
- **Mapas a mano:** rejillas pequeñas (por ejemplo 16 × 16) con alturas en múltiplos de 0,25 m, un único sustrato salvo que se diga otra cosa y los parámetros del criterio. Lo que no se prueba se anula: lluvia, ET0, vegetación y entrada de río a 0.
- **Tolerancias:** volúmenes con ε_v = 1 × 10⁻⁹ × el volumen total de agua del escenario; alturas con ε_h = 1 × 10⁻⁶ m; humedad con ε_H = 1 × 10⁻⁶ %. Hasta que el ADR fije la aritmética.
- **Unidades:** 1 día = 86.400 s; 1 mm sobre una celda = área de la celda / 1000 m³.
- **Año de prueba:** 4 estaciones de `dias_por_estacion` días. Los tipos de año se fuerzan con la secuencia de prueba (por ejemplo, `prob_anio_seco` = 1) o con un doble del sorteo.
- **Reloj:** los tests de Lógica inyectan `factor_calendario` = 1, así que un día de juego es un día natural, y los días de los criterios son naturales salvo que se diga "de juego". Solo los criterios de la regla 17 (CA-28 a CA-32) usan otro valor.
- **Semillas:** las de la lista fija de `mundo/generacion-del-mapa/pruebas.md`.
- **Tipos:** Lógica (automático), Integración (automático, con generación u otro sistema o su doble), Datos (validación al arrancar), Soak (fuera de la suite normal), Benchmark y Captura (revisión del usuario).

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo |
|----|--------------------------------|--------------------------------------|------|
| CA-01a | GIVEN una rampa de 16 × 1 celdas con un volumen V0 en la celda alta WHEN pasan los pasos hasta que el agua se detiene THEN ningún flujo ha ido hacia una celda de superficie más alta, y el volumen está en la celda más baja (± ε_v) | Regla 1 | Lógica |
| CA-01b | GIVEN una lámina irregular sobre terreno plano WHEN pasa el tiempo THEN la superficie queda horizontal (± ε_h) y el agua se detiene | Regla 1 | Lógica |
| CA-02a | GIVEN un mapa a mano con río, lluvia, evaporación, vegetación y acuífero, en un año normal, uno seco y uno húmedo (uno por test) WHEN se simula cada día THEN entradas − salidas − cambio del agua guardada = 0 (± ε_v) cada día, contando río, lluvia, evaporación libre y del suelo, consumo de las plantas, extracciones y salida | Pilar 3 (reglas 2 a 13) | Lógica |
| CA-02b | GIVEN el escenario de CA-02a WHEN se mira cada compartimento (superficie, suelo, acuífero) por separado THEN el balance de cada uno cierra con sus transferencias internas (infiltración, percolación, descarga, humedad lateral) (± ε_v) | F0 a F7 | Lógica |
| CA-03a | GIVEN `prob_anio_seco` = 1 WHEN se sortea el año 1 THEN es normal | Regla 2 | Lógica |
| CA-03b | GIVEN un año seco forzado WHEN se calcula F1 THEN el caudal de verano es 0 y el de las otras estaciones es `caudal_entrada_m3s` × `factor_anio_seco` | F1 | Lógica |
| CA-03c | GIVEN un año húmedo forzado WHEN se calcula F1 THEN el caudal de cada estación es `caudal_entrada_m3s` × `factor_anio_humedo` | F1 | Lógica |
| CA-03d | GIVEN la misma semilla dos veces y otra semilla WHEN se generan 100 tipos de año THEN las dos primeras secuencias son idénticas y la tercera es distinta | Regla 2 | Lógica |
| CA-04 | GIVEN `prob_anio_seco` = 1 y `max_anios_secos_seguidos` = 1, 2 y 4 (uno por test) WHEN se sortean 20 años THEN la secuencia es exactamente la esperada (con 2: normal, seco, seco, normal, seco, seco, normal…) | Caso límite de años secos | Lógica |
| CA-05a | GIVEN una primavera de prueba WHEN se recorren sus días THEN hay exactamente `dias_pico_crecida` días seguidos con el aporte del pico (un evento en cifras reales, sin `factor_calendario`; su valor es la pregunta abierta 2), todos dentro de la estación y ninguno el día 1; y con la misma semilla, en los mismos días. Con 100 semillas y `dias_pico_crecida` = 14 con 15 días por estación (el único inicio posible es el día 2), el pico empieza siempre el día 2 | Regla 3, F1 | Lógica |
| CA-05b | GIVEN un año húmedo forzado WHEN llega el pico THEN el caudal es `caudal_entrada_m3s[primavera]` × `factor_anio_humedo` × `factor_pico_crecida` | Regla 3, F1 | Lógica |
| CA-06a | GIVEN una estación de prueba WHEN se suman sus tormentas THEN son `tormentas_por_estacion` días con lluvia, suman `lluvia_mm_estacion` (± ε) y cada una está dentro de ± `variacion_tormenta` del reparto igual | Regla 4 | Lógica |
| CA-06b | GIVEN el mismo valle con y sin vegetación, y con y sin terraformación WHEN se simula un año THEN la lluvia total que cae es idéntica | Regla 4, D14 | Lógica |
| CA-07a | GIVEN una ladera de roca a mano con una tormenta de 20 mm WHEN pasa el día THEN el agua que llega a la rambla de abajo es la lluvia sobre la ladera menos lo infiltrado (± ε_v), y la rambla lleva agua | Reglas 4 y 5 | Lógica |
| CA-07b | GIVEN un lecho seco a mano al que llega agua WHEN pasa el tiempo THEN vuelve a llevarla, sin regla especial | Regla 6 | Lógica |
| CA-08a | GIVEN una cuenca a mano con dos labios de distinta altura WHEN se llena por encima de su capacidad THEN el exceso sale por el labio más bajo y el volumen guardado es la capacidad (± ε_v) | Regla 6 | Lógica |
| CA-08b | GIVEN una cuenca a mano con dos labios a la misma altura WHEN desborda THEN sale por el primero en el orden fijo de celdas | Regla 6 | Lógica |
| CA-08c | GIVEN láminas de 0,049, 0,05 y 0,051 m (una por test) WHEN se evalúa el estado del día THEN son Seco o Húmedo, Con agua y Con agua | Regla 6, estados | Lógica |
| CA-09a | GIVEN limo con W = 100, W_max = 180, cobertura 0,5, `mejora_veg` 0,5 y una tormenta de 70 mm WHEN se calcula F2 THEN I = 62,5 mm y el exceso del día es 7,5 mm (± ε) | F2 (ejemplo) | Lógica |
| CA-09b | GIVEN W = W_max WHEN llega una tormenta THEN I = 0 y toda la lluvia es exceso | F2 (hueco) | Lógica |
| CA-09c | GIVEN una lámina de 2 mm y capacidad y hueco mayores WHEN se calcula F2 THEN I = 2 mm | F2 (lámina) | Lógica |
| CA-09d | GIVEN `factor_infiltracion_camino` = 0, 0,5 y 1 (uno por test) con lámina y hueco de sobra WHEN se calcula F2 THEN I es 0, la mitad de la capacidad sin camino y la capacidad sin camino | F2, contrato con caminos | Lógica |
| CA-09e | GIVEN una capa activa de 0,5 m de grava sobre 0,5 m de arcilla (con `espesor_capa_m` = 1) WHEN se calcula k_capa THEN es 1 / (0,5/500 + 0,5/10) mm/día (± ε), y W_max = 40 × 0,5 + 200 × 0,5 = 120 mm | Regla 7, F2, F3 | Lógica |
| CA-10a | GIVEN el escenario de F3 (limo, W = 150, ET0 = 4, sombra 0,4, cobertura 0,5, T_plantas = 2, `f_transpiracion_max` 0,8, k_perc 20, H_campo 50) WHEN se calcula el día THEN E = 2,67, T = 0,53, P = 13,3 y W = 133,5 mm (± 0,01) | F3 (ejemplo) | Lógica |
| CA-10b | GIVEN W = 3 mm y E_suelo + T_plantas = 10 mm WHEN se calcula el día THEN W = 0 y las salidas suman 3 mm | F3 (sin recortes) | Lógica |
| CA-10c | GIVEN dos sitios iguales, uno con cobertura 0 y otro con cobertura 1, y cualquier T_plantas pedido WHEN se simula un año sin acuífero lleno THEN la percolación anual del sitio con vegetación es ≥ la del desnudo | F3 (garantía del pilar 1) | Lógica |
| CA-10d | GIVEN H ≤ `humedad_campo_pct` WHEN se calcula el día THEN P = 0 | F3 | Lógica |
| CA-10e | GIVEN el acuífero del tramo lleno WHEN se calcula el día THEN P = 0 y el agua se queda en el suelo | F3, regla 10 | Lógica |
| CA-11 | GIVEN una charca permanente a mano en limo, sin lluvia ni ET0, con H inicial 0 WHEN pasan 30 días naturales THEN los sitios a ≤ `alcance_humedad_lateral_m` tienen H ≥ `humedad_seco_max_pct` y los que están a 3 × esa distancia, no; y el volumen total se conserva | F7, regla 9 (calibración de `k_lateral_mm_dia`) | Lógica |
| CA-12 | GIVEN un muro a mano entre una charca y un suelo seco WHEN pasan 30 días naturales THEN el suelo del otro lado no recibe humedad lateral ni agua por debajo del muro | F7, regla 15 | Lógica |
| CA-13a | GIVEN una charca en verano con ET0 = 7, sombra 0,4 y orilla al 50 % WHEN pasa el día THEN pierde 5,6 mm (± ε) | F4 (ejemplo) | Lógica |
| CA-13b | GIVEN una lámina de 1 mm con E_libre de 5,6 WHEN pasa el día THEN la lámina queda en 0, no negativa | F4, regla 11 | Lógica |
| CA-13c | GIVEN H = 0 sin lámina WHEN se calcula la evaporación THEN E_suelo = 0 | F4 | Lógica |
| CA-14a | GIVEN un tramo de acuífero con V = 100.000 m³ y k = 0,01 WHEN pasa el día sin percolación THEN descarga 1.000 m³ (± ε_v), repartidos a partes iguales entre las celdas del cauce y de la charca del tramo | F5 (ejemplo), regla 10 | Lógica |
| CA-14b | GIVEN V = 50 m³ y extracciones de pozo de 80 m³ WHEN pasa el día THEN se entregan 50 − D y V = 0 | F5 | Lógica |
| CA-14c | GIVEN un valle a mano de 2 km WHEN se asignan los tramos THEN hay 4 tramos de `longitud_zona_acuifero_m` = 500 y cada sitio pertenece al tramo de su punto del cauce más cercano | Regla 10 | Lógica |
| CA-15a | GIVEN 10 m³ disponibles y peticiones de 8 y 12 m³ WHEN se extrae THEN se entregan 4 y 6 m³ | Caso límite del reparto | Lógica |
| CA-15b | GIVEN tres peticiones WHEN se permutan en las 6 órdenes posibles THEN las entregas son idénticas | Caso límite del reparto (determinismo) | Lógica |
| CA-15c | GIVEN 0 m³ disponibles o ninguna petición WHEN se extrae THEN cada petición recibe 0 y no hay error | Caso límite del reparto | Lógica |
| CA-16a | GIVEN una pendiente hacia cada borde que no es de salida (uno por test) WHEN pasa el tiempo THEN no sale agua por ese borde y el volumen se conserva | Regla 13 | Lógica |
| CA-16b | GIVEN una celda de ladera en el borde aguas abajo WHEN le llega agua THEN no sale por ella; y por las celdas de salida, el agua que llega sale sin remansarse (la lámina en la salida no crece en régimen estacionario) | Regla 13 | Lógica |
| CA-17a | GIVEN un valle a mano con un cauce y una llanura, y un pico que supera la orilla en 0,3 m con `margen_inundacion_m` = 0,2 WHEN se evalúa el día THEN los sitios de la llanura con agua conectada al cauce están Inundado y el cauce no | Regla 14, estados | Lógica |
| CA-17b | GIVEN el escenario de CA-17a WHEN la superficie baja a la orilla + 0,17 y luego a la orilla + 0,14 (con `histeresis_inundacion_m` = 0,05) THEN el primer día siguen Inundado y el segundo pasan a Con agua, Húmedo o Seco según su lámina y su humedad | Regla 14, estados | Lógica |
| CA-17c | GIVEN un dique a mano que embalsa el cauce por encima de la orilla + margen WHEN se llena THEN lo que cubre por encima de ese nivel está Inundado | Regla 14, caso límite del dique | Lógica |
| CA-18a | GIVEN un valle a mano WHEN termina el asentamiento THEN cada celda del mapa estático del agua tiene un nivel de crecida ordinaria igual a la superficie estacionaria con caudal de primavera × `factor_pico_crecida` (± ε_h) | F6 | Lógica |
| CA-18b | GIVEN un dique construido tras el asentamiento WHEN pasa el pico de un año normal THEN el nivel de crecida de las celdas aguas arriba sube a la cota más alta observada | F6 | Lógica |
| CA-18c | GIVEN las semillas de prueba y generación WHEN termina el asentamiento THEN el nivel de crecida ordinaria junto al punto de inicio es ≤ h_rellano_min | F6, contrato con generación | Integración |
| CA-19a | GIVEN dos tramos de terraformación que cambian la altura en el mismo paso WHEN se aplican en los dos órdenes de llegada THEN el estado del agua tras el paso siguiente es idéntico y la masa se conserva | Regla 15 (varios cambios) | Lógica |
| CA-19b | GIVEN un cambio de altura en el paso t WHEN se simula THEN el agua responde en el paso t + 1, no antes ni después | Regla 15 | Lógica |
| CA-19c | GIVEN una charca de 1 m con una celda rellenada hasta por encima del agua WHEN se aplica THEN la lámina de la charca sube lo que ocupaba esa celda (± ε_v) y no se pierde agua | Regla 15 (relleno bajo agua) | Lógica |
| CA-19d | GIVEN una celda con suelo húmedo que se corta WHEN se aplica THEN el agua de lo cortado pasa a la lámina de la celda | Regla 15 (corte) | Lógica |
| CA-19e | GIVEN un escalón vertical de 2 m con agua arriba WHEN pasa el tiempo THEN el agua cae a la celda baja y no queda retenida arriba | Regla 15 (escalón) | Lógica |
| CA-19f | GIVEN un muro de 1 m con agua a 0,5 m a un lado y luego a 1,2 m WHEN pasa el tiempo THEN en el primer caso no pasa agua y en el segundo desborda por encima de la coronación | Regla 15 (muros) | Lógica |
| CA-19g | GIVEN una pasarela sobre un cauce y una crecida que llega a su tablero WHEN se evalúa THEN el agua pasa por debajo mientras no llega, y al llegar el tablero queda marcado como inundado | Regla 15 (pasarelas) | Lógica |
| CA-20a | GIVEN un cauce a mano con entrada y acuífero 0 WHEN la entrada es 0 THEN tras secarse, el tramo con ≥ `longitud_corte_min_m` sin lámina está cortado y su punto de corte es su primera celda aguas arriba | Estados (cortado) | Lógica |
| CA-20b | GIVEN un cauce con una sola celda seca de menos de `longitud_corte_min_m` WHEN se evalúa THEN el tramo sigue corriente | Estados (cortado) | Lógica |
| CA-20c | GIVEN un cauce de grava con entrada pequeña y acuífero vacío WHEN pasa el verano THEN el agua que pierde por su lecho entra en el acuífero de su tramo (± ε_v) y aguas abajo puede quedar cortado | Caso límite del cauce que pierde agua | Lógica |
| CA-21a | GIVEN un mapa a mano que converge WHEN se asienta THEN termina por estabilidad, tras `dias_estables_asentamiento` días seguidos con variación < umbral | Regla 16 | Lógica |
| CA-21b | GIVEN un doble que nunca converge WHEN se asienta THEN termina exactamente a `dias_max_asentamiento` | Regla 16, caso límite | Lógica |
| CA-21c | GIVEN un mapa sin agua superficial WHEN se asienta THEN termina por `umbral_asentamiento_min_m3` | Caso límite del asentamiento sin agua | Lógica |
| CA-21d | GIVEN las semillas de prueba y generación WHEN termina el asentamiento THEN cada celda del cauce del río y de la charca tiene lámina ≥ `profundidad_visible_min_m`, y los sitios a ≤ `alcance_humedad_lateral_m` del cauce están Húmedo o Con agua | Regla 16 | Integración |
| CA-22a | GIVEN la misma semilla y las mismas órdenes WHEN se simula 1 año dos veces en el mismo equipo, en procesos distintos THEN el hash del agua (superficie, suelo, acuífero, días sin lámina y nivel de crecida) es idéntico | Regla 17 | Lógica |
| CA-22b | GIVEN la misma partida con 1 y con 4 pasos por fotograma WHEN se simula 1 año en el mismo equipo THEN el hash del agua es idéntico | Regla 17, caso límite de la velocidad | Integración |
| CA-22c | GIVEN una partida en pausa WHEN pasan 100 fotogramas THEN el hash no cambia | Caso límite de la pausa | Integración |
| CA-22d | GIVEN una partida guardada a mitad de año WHEN se carga y se continúa THEN el hash al final del año es el mismo que sin guardar | Regla 17 (guardado, → ADR) | Integración |
| CA-23a | GIVEN un valle a mano con acuífero inicial bajo, la misma secuencia de años (1 a 3 normales, 4 seco) y cobertura 0,6 en laderas y ribera frente a 0 WHEN llega el verano del año 4 THEN el acuífero al empezar el verano es mayor con vegetación | Pilar 1 (F2, F3, F5) | Integración |
| CA-23b | GIVEN el escenario de CA-23a WHEN se mide el caudal en las celdas de salida durante el verano del año 4 THEN es al menos un 10 % mayor con vegetación | Pilar 1 | Integración |
| CA-23c | GIVEN los datos por defecto, generación con una semilla de prueba y el año 2 forzado seco WHEN se simula sin vegetación nueva THEN algún tramo del cauce aguas abajo queda cortado ≥ 1 día en verano; y con cobertura 0,6 en laderas y ribera del tramo de la colonia, ese tramo no se corta | Momento de referencia (calibración de `capacidad_acuifero_m3_por_ha`, `k_descarga_dia`, `nivel_acuifero_inicial_frac` y `k_percolacion_mm_dia`) | Soak |
| CA-24 | GIVEN cada restricción de la validación de datos y cada parámetro fuera de rango (un test por caso) WHEN arranca el juego THEN se rechaza con un mensaje que nombra el parámetro o la restricción; y en el límite exacto se acepta | Parámetros (validación) | Datos |
| CA-25 | GIVEN 10 años sin colonos y 3 semillas de prueba WHEN se ejecuta /soak-test THEN el balance de CA-02a cierra cada día, no hay NaN, infinitos, láminas negativas ni H fuera de 0–100, y dos ejecuciones dan el mismo hash | Soak | Soak |
| CA-26 | GIVEN un valle de 4 km en el equipo de referencia (provisional: gama media) WHEN se mide la mediana de 5 asentamientos THEN el tiempo y el coste por tick quedan registrados (el umbral lo fija el ADR) | Pendiente de arquitectura | Benchmark |
| CA-27 | GIVEN las tomas fijas de abajo WHEN el usuario revisa cada captura THEN marca sí en cada elemento de su lista | Requisitos visuales y sonoros | Captura |
| CA-28 | GIVEN un cubo de suelo, un acuífero y una celda con lámina, cada uno aislado, con el mismo forzamiento (como mucho 5 tormentas por estación, para que valga con 10 días; la de fracción f, en el día ⌊f × `dias_por_estacion`⌋ + 1; sin pico y con la entrada del río dada) y `dias_por_estacion` = 10, 15 y 90 WHEN pasa una estación en pasos diarios con la solución del ADR THEN la evaporación, la percolación, la descarga del acuífero y la humedad lateral de cada ejecución se apartan de la referencia (la solución convergida: subpasos tan finos que partirlos por la mitad cambia cada total menos de `tolerancia_balance_frac` / 10; en el cubo de grava de CA-40 de tiempo, con Euler explícito, basta 1/128 de día natural: frente a 1/256 cambia un 0,18 %, mientras que 1/64 frente a 1/128 cambia un 0,36 % y no basta) como máximo `tolerancia_balance_frac` × máx(|total de referencia|, piso del test de la pregunta abierta 4); la lluvia total es idéntica en las tres (± ε_v); y el volumen que entra por el río es el mismo en las tres ejecuciones (± ε_v) | Regla 17 (invariante por proceso); `partida/tiempo`, regla 4 | Lógica |
| CA-28b | GIVEN el valle de prueba entero, los tipos de año forzados, sin pico, como mucho 5 tormentas por estación (para que los datos valgan con 10 días) y `dias_por_estacion` = 10, 15 y 90 WHEN pasa un año de juego THEN se registran los totales de evaporación, percolación, lámina visible y días de tramo cortado de cada ejecución (no hay umbral: lo fija el spike R-04). Es la medida de cuánto cambia el valle entero, que no es invariante | Regla 17 (el valle entero no es invariante); pregunta abierta 5 | Benchmark |
| CA-29 | GIVEN el ejemplo de F2 (limo, W = 100, tormenta de 70 mm) WHEN pasa el día con `dias_por_estacion` = 15 y con 90 THEN I = 62,5 mm y el exceso es 7,5 mm en los dos (± ε): la tormenta no se escala con `factor_calendario` | F2, regla 17 (eventos) | Lógica |
| CA-30 | GIVEN un verano normal con `caudal_entrada_m3s` = 0,03 WHEN pasa un día de juego THEN el volumen que entra por el borde es 15.778,8 m³ (± ε_v) con `dias_por_estacion` = 15 (`factor_calendario` 6,0875) y 2.592 m³ con `factor_calendario` = 1 | F1, regla 2 (tasa lenta) | Lógica |
| CA-31 | GIVEN un mapa a mano con `factor_calendario` = 6,0875 y otro con 1 WHEN se asienta cada uno THEN el del factor 6,0875 usa el caudal base de primavera por día de juego × 6,0875 desde el primer día del asentamiento, y los dos terminan por estabilidad; el primer día de la partida aplica (24 − `hora_inicio_h`) / 24 de las tasas lentas (0,75 × 6,0875 = 4,565625 días naturales con `hora_inicio_h` = 6) y su tormenta, entera (± ε_v) | Regla 16; F0; `partida/tiempo`, regla 3 | Lógica |
| CA-32 | GIVEN el último día de primavera con una tormenta y un doble de tiempo que cierra el día con la fecha del anuncio y la actual ya en verano WHEN se ejecuta el paso diario THEN la evaporación usa la ET0 de primavera, la tormenta es la del día 15 de primavera, y el mismo caso al cerrar el invierno usa el tipo de año que se cierra (± ε) | F0 (fecha del anuncio); `partida/tiempo`, regla 12 | Lógica |
| CA-33 | GIVEN `tormentas_por_estacion` = 7 con `dias_por_estacion` = 14 y con 13, y 5 con 10 y 6 con 10; y `dias_pico_crecida` = 9 y 10 con `dias_por_estacion` = 10, y 0 WHEN arranca el juego THEN 7 con 14 se acepta, 7 con 13 se rechaza nombrando los dos, 5 con 10 se acepta y 6 con 10 se rechaza; `dias_pico_crecida` = 9 con 10 se acepta, y 10 con 10 y 0 se rechazan nombrándolo. Hidrología es la dueña de estas validaciones; el CA-33 de tiempo solo prueba el rango de `dias_por_estacion` | Parámetros (validación); regla 3 (pico nunca el día 1); `partida/tiempo`, F2 | Datos |

**Tomas fijas de CA-27** (semillas "valle-1" a "valle-3"; 1920 × 1080; rotación 0°; equipo de referencia; tipos de año forzados):

| Toma | Momento | Cámara | Lista de comprobación |
|---|---|---|---|
| A | Año 1, primavera, día 10 (antes del pico) | Pivote en el punto de inicio, `distancia_inicial_m` | Lámina del cauce con borde fundido; flujo con dirección legible; suelo húmedo junto al agua; charca llena |
| B | Año 1, durante el pico | Igual que A | Agua extendida por el lecho seco; se distingue del cauce normal |
| C | Año 2 forzado seco, verano, día 80 | Igual que A | Charca reducida con franja de barro; arcilla con grietas; tramo cortado con su punto de corte; lecho a la vista |
| D | Igual que C | A `distancia_lectura_hilo_m` | Se distingue un tramo con agua de uno cortado |
| E | Año húmedo forzado, durante el pico | Media distancia sobre la llanura | Agua inundada sobre suelo que no es cauce, con la vegetación asomando; se distingue de la charca permanente |
| F | Un dique, un muro y una pasarela con agua | Cerca | Sin agua dentro del muro; agua que cae por un escalón; agua bajo el tablero |

Fuera de esta lista: los avisos y la capa hídrica se prueban cuando exista su especificación de interfaz.
