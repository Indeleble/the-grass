---
titulo: Pruebas — Obras hidráulicas
sistema: agua/obras-hidraulicas
estado: aprobado
fecha: 2026-11-30
relacionados: [./especificacion.md]
---

# Pruebas — Obras hidráulicas

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|----|--------------------------------|-------|------|
| CA-01 | GIVEN una acequia terminada en 10 caras WHEN se lee el terreno THEN ninguna celda cambió de cota y cada cara tiene `ancho` y `solera` | Regla 2 | automático |
| CA-02 | GIVEN un tramo de acequia que termina en el paso n WHEN llega el paso n+1 THEN `ChannelEdits` lo lleva en la fase 1; en n no hay canal | Regla 2 | automático |
| CA-03 | GIVEN terreno llano, recta alineada con la rejilla, pendiente 0,003, profundidad 0,3, L = 2 WHEN se traza THEN la solera baja 0,006 por cara | Regla 3, F1 | automático |
| CA-04 | GIVEN terreno que sube 0,5 m en 4 caras WHEN se traza THEN la solera no sube y la profundidad crece; V sale de F1 | F1 | automático |
| CA-05 | GIVEN un corte que supera `profundidad_max_acequia_m` WHEN se traza THEN el tramo se rechaza y los anteriores se conservan | Regla 3 | automático |
| CA-06 | GIVEN una celda con acequia WHEN terraformación pide cambiar su columna THEN se rechaza; tras demoler, se acepta | Regla 3, caso 5 | automático |
| CA-07 | GIVEN una celda con edificio o camino de tierra WHEN se traza una acequia por ella THEN se rechaza; sobre una pasarela, el agua pasa por debajo | Reglas 3 y 10 | automático |
| CA-08 | GIVEN V_excavado de un tramo WHEN termina THEN aparece un montón suelto de ese volumen junto al tramo (conservación) | Regla 4 | automático |
| CA-09 | GIVEN un tramo con agua visible WHEN se intenta construir THEN espera, y reanuda al bajar de `profundidad_visible_min_m` | Regla 5 | automático |
| CA-10 | GIVEN una acequia cuya solera en la boca queda bajo la superficie del agua del río WHEN termina el último tramo THEN entra agua y llega al final, también con el fondo plano; con la solera por encima, no entra | Reglas 2 y 3, casos 1 y 4 | automático (gemela) |
| CA-11 | GIVEN una compuerta WHEN se pone en 0, media y 1 THEN la altura de la hoja es 0, `apertura_media` × el hondo elegido y sin hoja, el ancho del canal no cambia, y vale desde el paso siguiente; con 0 no pasa agua por el canal | Regla 6, F2 | automático |
| CA-12 | GIVEN una compuerta cerrada con agua aguas arriba WHEN pasan pasos THEN el agua se acumula y, al rebasar, sigue por las celdas; el balance es 0 | Caso 7 | automático |
| CA-13 | GIVEN un pozo terminado y V/V_max ≥ `nivel_pozo_seco_frac` WHEN se pide agua THEN se sirve hasta `extraccion_max_pozo_m3_dia × factor_calendario` | Regla 7, F3 | automático |
| CA-14 | GIVEN V/V_max < `nivel_pozo_seco_frac` WHEN se pide agua THEN no se sirve nada; el pozo vuelve a dar tras superar `nivel_pozo_seco_frac` + `histeresis_pozo_frac` | Reglas 7, estados | automático |
| CA-15 | GIVEN 4 pozos en un tramo y V insuficiente WHEN piden THEN se sirven por identificador, V no baja de 0 y la suma servida es igual a lo retirado de V | Caso 9, F3 | automático |
| CA-16 | GIVEN el mismo agua retirada de un pozo y devuelta WHEN el que la devuelve no es el que la retiró THEN el saldo es 0 y no aporta (regla 12 de hidrología) | Regla 7 | automático |
| CA-17 | GIVEN una acequia que toma del río WHEN llega el verano con cauce cortado THEN no entra agua y no hay aviso | Caso 4 | automático |
| CA-18 | GIVEN h = 2 m, η = 0,3, P = 60 W WHEN opera un shaduf THEN Q = mín(`Q_cubo`, 9,2·10⁻⁴ m³/s) | F4 | automático |
| CA-19 | GIVEN h > `altura_max_shaduf_m` WHEN se opera THEN Q = 0 | F4 | automático |
| CA-20 | GIVEN la descarga de un shaduf en la celda de arranque de una acequia más alta WHEN opera un colono THEN el agua sube a mano y la acequia la lleva por gravedad | Regla 8 | automático |
| CA-21 | GIVEN toma sin lámina visible, o sin operador, o de noche WHEN pasa un paso THEN el shaduf no mueve agua ni da aviso | Regla 8, casos 11 y 12 | automático |
| CA-22 | GIVEN k = `factor_calendario` WHEN opera un colono un día de juego THEN mueve k veces el volumen por día natural | Regla 14 | automático |
| CA-23 | GIVEN la misma semilla y las mismas órdenes WHEN se repite la partida con cualquier velocidad THEN el hash es igual | Caso 17 | soak |
| CA-24 | GIVEN guardar y cargar con canales, aperturas y tramos a medias WHEN se continúa THEN el hash es igual | Caso 13 | automático |
| CA-25 | GIVEN un mod con una acequia de ancho > celda WHEN se carga THEN la validación lo rechaza nombrando el parámetro | Caso 15 | automático |
| CA-26 | GIVEN un muro de terraformación de una celda de grueso, cruzado en recto por una acequia bajo su coronación, con compuerta WHEN se abre THEN el embalse se vacía por el conducto, el tiempo en perder la mitad queda dentro de la banda del orificio y la celda de muro no tiene agua | Regla 13; ADR-0020 D5 | automático |
| CA-27 | GIVEN una acequia terminada WHEN se captura THEN se ve el surco, el montón de tierra y el agua en movimiento; sin etiquetas | Requisitos visuales | captura |
| CA-28 | GIVEN la herramienta de trazado activa WHEN se mueve el ratón THEN muestra el perfil de solera y desaparece al terminar | Reglas 3, interfaz | captura |
| CA-29 | GIVEN η = 0,1, P = 20 W, h = 2,5 m, `Q_cubo` = 5·10⁻⁴ WHEN opera un shaduf THEN Q = 8,2·10⁻⁵ m³/s (manda el trabajo); con h = 0,2 m y valores por defecto, Q = `Q_cubo` (manda el cubo) | F4, fronteras | automático |
| CA-30 | GIVEN los valores por defecto WHEN h = 3,67 m (mayor que `altura_max_shaduf_m`) THEN Q = 0 aunque el término de trabajo no se anule | F4 | automático |
| CA-31 | GIVEN un tramo con V/V_max justo en `nivel_pozo_seco_frac` − 0,001 y luego en `nivel_pozo_seco_frac` + `histeresis_pozo_frac` − 0,001 y en + 0,001 WHEN se evalúa el día THEN pasa a Seco, sigue Seco y vuelve a Con agua, respectivamente | Estados, F3 | automático |
| CA-32 | GIVEN V + ΣP − D = 0 WHEN piden 4 pozos THEN X_tramo = 0 y V = 0 (sin valores negativos) | F3 | automático |
| CA-33 | GIVEN una cara con acequia entre una celda alta y una baja WHEN se siembra o edifica THEN la celda baja se rechaza y la alta se acepta; la terraformación de cualquiera de las dos columnas se rechaza | Regla 3, N1 | automático |
| CA-34 | GIVEN un shaduf en marcha WHEN pasa un día THEN el agua retirada de la toma es igual a la aportada a la descarga y el saldo del sistema obras hidráulicas queda en 0 | Regla 8 | automático |
| CA-35 | GIVEN una acequia ordenada demoler WHEN termina la demolición THEN pasa a Demolida y sus compuertas con ella; mientras tanto, sigue Operativa | Estados, caso 8 | automático |
| CA-36 | GIVEN un shaduf con toma y descarga a distancia 1 (4-vecinas) y otro con la descarga a distancia 2 con `separacion_max_toma_descarga_celdas` = 1 WHEN se ordena construir ambos THEN el primero se acepta y el segundo se rechaza con la causa en texto; con el parámetro en 2 se acepta el segundo; una toma sin lámina visible se acepta igual (no funciona, sin aviso) | Regla 8 (separación, toma sin orilla); cambio admin 2026-11-30 | automático |
| CA-37 | GIVEN una celda con edificio, camino, acopio, otra obra o encargo sin terminar WHEN se ordena un pozo o un shaduf sobre ella THEN se rechaza; sobre una celda libre se acepta y queda ocupada (el shaduf, la celda de descarga); una compuerta sobre una cara de acequia no ocupa otra celda | Regla 3 (quién ocupa celda libre); cambio admin 2026-11-30 | automático |
| CA-38 | GIVEN un shaduf cuya descarga está en la celda de arranque de una acequia (existente o del plano) WHEN se ordena construirlo THEN se acepta sin chocar con la ocupación de la cara y la celda cuenta una sola vez como ocupada; si esa celda tuviera edificio o camino, se rechaza | Regla 3 (excepción); regla 8; cambio admin 2026-11-30 | automático |
| CA-39 | GIVEN una acequia trazada en recta a 45° por centros de celda, en llano, con pendiente 0,003 WHEN se construye THEN las caras forman una cadena 4-conexa sin enlace en diagonal, cada cara tiene un largo de `T/n` ± 1 mm (1,414 m con el trazo de centro a centro), la solera baja 0,0042 m (± 0,0001) entre caras y V_excavado usa esos largos | Reglas 2 y 3, F1; ADR-0020 D2 | automático |
| CA-40 | GIVEN un tipo de acequia sin `radio_curva_min_acequia_m` en `data/`, o con un valor fuera de 2–50 m (1,9 o 51) WHEN se carga THEN la validación lo rechaza nombrando el parámetro; con 2 y con 50 se acepta | Regla 3, Parámetros; ADR-0020 D2 | automático |
| CA-41 | GIVEN una acequia de trazado curvo terminada WHEN se captura THEN la zanja visible sigue la curva, sin escalones, y el agua que lleva está en las celdas de su cadena | Regla 2; cambio admin 2026-12-03 | captura (qué se mira: la zanja lisa y dónde está el agua) |
| CA-42 | GIVEN trazos con rectas de varios ángulos, arcos, giros e ida y vuelta, y uno con una solera fijada en un punto intermedio WHEN se resuelven THEN la suma de los largos de cara es T exacto, cada cara mide `T/n` ± 1 mm, no hay fusión de caras y la acequia con la solera fijada es un solo trazo | Reglas 2 y 3, F1, caso 18; ADR-0020 D2 | automático |
| CA-43 | GIVEN un muro de dos celdas de grueso, o un trazo que gira dentro del muro WHEN se traza la acequia por él THEN se rechaza; y GIVEN un conducto admitido WHEN se demuele el muro THEN sus dos caras quedan como canal abierto | Regla 13; ADR-0020 D5 | automático |
| CA-44 | GIVEN un tipo de acequia con `perdida_local_conducto` fuera de 1,0–2,8 o `altura_conducto_m` fuera de 0,2–1 WHEN se carga THEN la validación lo rechaza nombrando el parámetro | Parámetros; ADR-0020 D5 | automático |
| CA-45 | GIVEN una unión de tres caras y una acequia que nace de otra, con agua WHEN corren los pasos de referencia THEN el balance es 0, el caudal difiere ≤ 5 %, la llegada y el almacenado ≤ 10 % y no hay celdas negativas | Caso 18; ADR-0020, criterios 2 y 3 | automático (gemela) |
| CA-46 | GIVEN 2.000 acequias (400 km en 4 km²) WHEN se mide el paso del agua frente al núcleo sin canales THEN el sobrecoste es ≤ 10 % en la GPU y en la gemela | Pendiente de arquitectura (carga de estrés); ADR-0020 D3 y nota de S-7d | medición (cumplida en S-7d con TFx, +2,9 % en la GPU; se repite en la historia de acequias, también sin acequias) |
| CA-47 | GIVEN una toma desde un depósito de nivel fijo (0,22 m sobre la solera), acequia de 0,5 m con zanja de 0,3 m y pendiente 0,001, `perdida_compuerta` = 2,7 WHEN la compuerta está a `apertura_media` = 0,5 y el caudal llega a régimen THEN el caudal está dentro de la banda del orificio de altura 0,15 m (`C_d` 0,5–0,7: 0,0285–0,0314 m³/s) y el balance es 0; GIVEN una apertura que deja la hoja por encima de la lámina THEN el caudal es el de canal abierto | Regla 6, F2; ADR-0020, nota de S-7e | automático (gemela) |
| CA-48 | GIVEN una compuerta en una cara de conducto bajo muro WHEN se ordena la posición media THEN la orden se rechaza y la apertura no cambia; con abierta y cerrada se acepta, y cerrada no pasa agua por el conducto; GIVEN que se demuele el muro THEN la posición media se acepta | Regla 13, caso 19; ADR-0020, nota de la compuerta en conducto | automático |
| CA-49 | GIVEN terreno llano a 10,00 m y una zanja excavada de 1 m con 0,5 m de agua (superficie a 9,50) WHEN sale de ella una acequia de hondo 0,30, 0,50, 0,51 o 0,60 m THEN la solera de la boca es 9,70, 9,50, 9,49 o 9,40; con 0,30 y 0,50 no entra ni una unidad de agua, y con 0,51 y 0,60 sí | Regla 3 (boca), F1, caso 1 | automático (gemela) |
| CA-50 | GIVEN el río del valle (cauce de 0,5 m con pocos centímetros de agua) WHEN se traza desde él una acequia de 0,3 m de hondo y otra de 0,5 m THEN la primera no recibe agua y la segunda sí | Regla 3 (boca), caso 1 | automático (gemela) |
| CA-51 | GIVEN una acequia plana de 0,3 m de hondo y 20 caras en llano que acaba en una zanja de 1 m WHEN se traza THEN su última solera queda a 9,70, igual que las demás, y no a 0,3 m bajo el fondo de la zanja; WHEN corre el agua con la zanja a 0,3 m THEN cae en ella sin remansar; con la zanja por encima de 9,70, la remansa | Regla 3 (boca), F1, caso 22 | automático (gemela) |
| CA-52 | GIVEN un trazo que cruza una zanja de 1 m WHEN se confirma con hondo 0,3 THEN hay dos acequias en el mismo plano, ninguna con caras dentro de la zanja, y la segunda no recibe agua hasta que la zanja tiene 0,70 m | Regla 3 (cruce de un hueco) | automático |
| CA-53 | GIVEN una orden con ancho o hondo de 0,19 o 1,01 m, o con la toma fuera de su rango WHEN se manda THEN se rechaza con su causa; con 0,20 y 1,00 se acepta. GIVEN un tipo con el mínimo por encima del valor por defecto o del máximo WHEN se carga THEN la validación lo rechaza nombrando el parámetro | Regla 3, Parámetros | automático |
| CA-54 | GIVEN los valores por defecto y terreno llano WHEN se traza una acequia de cualquier largo THEN todas las soleras son iguales y no hay tope de largo; con pendiente 0,003 y hondo 1 m se aceptan 84 caras de 2 m y la 85 se rechaza | Regla 3 (pendiente, tope), F1 | automático |
| CA-55 | GIVEN una acequia plana, seca y con salida libre, con aporte constante en su cabecera WHEN pasa el tiempo THEN el agua llega al final, el caudal de régimen es el aporte ± 5 % y la superficie baja hacia la salida | Regla 3 (fondo plano) | automático (gemela) |
| CA-56 | GIVEN una toma subida a 0,1 m y otra bajada a 0,8 m en una acequia de 0,5 m de hondo WHEN se traza en llano THEN en la primera solo cambia la solera de la primera cara; en la segunda, todas quedan a 0,8 m | Regla 3 (toma), F1 | automático |
| CA-57 | GIVEN acequias de 0,2 × 0,2, 0,5 × 0,3, 1 × 1 y 0,2 × 1 m con pendiente 0,003 WHEN el caudal llega a régimen THEN la altura del agua difiere ≤ 10 % de la de Manning contando fondo y paredes | Regla 9 (roce de las paredes) | automático (gemela) |
