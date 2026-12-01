---
titulo: Hidrología
sistema: agua/hidrologia
estado: aprobado
fecha: 2026-11-26
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
  - docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md
---

# Hidrología

## Resumen

Simula todo el agua del valle de forma continua: el río que entra por el borde, con años secos y húmedos y un pico de crecida cada primavera; la lluvia, que cae en tormentas; el agua superficial, que sigue la gravedad y forma charcas y crecidas; la humedad del suelo, que leen suelo, vegetación y cultivos; y un acuífero por tramos del valle que devuelve al cauce lo que se infiltró. Desde que empieza la partida, el agua nunca se crea ni se pierde dentro del valle (el asentamiento inicial es la única excepción, regla 16). El jugador no la maneja: cambia el terreno y la vegetación, y el agua responde. La única forma de tener más agua es retenerla (D14).

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP (bloque fundacional)` · Depende de: `mundo/generacion-del-mapa, mundo/clima, partida/tiempo, mundo/suelo y ecologia/vegetacion (especificados, en borrador), mundo/terraformacion y logistica/caminos (contratos), interfaz/ciclo-de-luz (débil, vista de noche)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §3 Estacional: el verano es la estación crítica; crecidas, sequías y desbordes forman parte del año.
- §4 Terreno y agua: el agua sigue la gravedad, los cuerpos de agua emergen, hay inundaciones y no hay contaminación (D12); modelo simplificado y creíble.
- §4 Clima y estaciones: clima regional como parámetro; la vegetación solo cambia el microclima (D14).
- D34: la tecnología no cierra el balance de agua sin ecosistema. D37: el antiguo río con caudal mínimo.
- §9 Anti-pilares: sin física de fluidos real; sin congelación del agua.
- Lore 6.2 (agua): precipitación, escorrentía, infiltración, retención, evaporación, acuíferos, caudales y humedales.
- Requisitos de otras especificaciones: `logistica/caminos` (`factor_infiltracion_camino`, profundidad y exceso de agua), `mundo/terraformacion` (estrato superficial, varios cambios en un mismo paso, escalones, muros, agua desplazada, lámina para "bajo agua") y `mundo/generacion-del-mapa` (terreno, columna de estratos, mapa estático del agua, puntos de entrada y salida).

## Visión general

La hidrología simula todo el agua del valle de forma continua, en todo el mapa y no solo cerca de la cámara (R-04). No es física de fluidos (B: water H-01): es un balance de agua que sigue la gravedad sobre el terreno, con cinco partes que se pasan agua entre sí:
- **El río que entra por el borde aguas arriba** (D37), con un caudal que cambia con las estaciones, un pico de crecida cada primavera y veranos que pueden cortarlo. Lo que sale por el borde aguas abajo se pierde.
- **El agua superficial:** la lluvia de las tormentas y el río bajan por la pendiente, se acumulan en las depresiones del terreno, donde se ven como charcas y lagos, desbordan por el punto más bajo de la depresión cuando se llena y crecen en las crecidas (D12). Una charca, un lago o el río no son objetos del juego: son lo que el agua de cada celda hace sobre el terreno, sin tamaño fijo, nombre ni identidad propia; su forma sale del agua que guardan las celdas y de la geometría del terreno (B: water H-02b; criterio del usuario, 2026-11-25).
- **La humedad del suelo** de cada sitio: la infiltración la sube; la evaporación, el consumo de las plantas y la percolación la bajan. Hidrología la calcula; suelo, vegetación y cultivos la leen.
- **El acuífero:** un depósito por tramo del valle que recarga la percolación y descarga despacio en el cauce. Es el caudal base que mantiene el arroyo cuando no llueve.
- **Las salidas:** evaporación, consumo (colonos, riego) y la salida aguas abajo. El agua regada o acarreada vuelve al valle con un aporte (regla 12).

El jugador no maneja la hidrología directamente. Cambia el terreno (terraformación, canales, diques) y la vegetación, y el agua responde: un canal más bajo que el terreno lleva el agua porque el flujo no distingue lo natural de lo construido (B: water, "El flujo sigue el terreno"). Con la lluvia regional fija (D14), la única forma de tener más agua en el valle es retenerla: la vegetación hace que el suelo admita más agua en las tormentas y pierda menos por evaporación, ese agua percola al acuífero y el acuífero la devuelve al río meses después. Ese es el bucle del pilar 1, y las fórmulas lo garantizan (F2 y F3).

Sin hidrología no hay juego: el agua decide dónde hay vida, dónde se cultiva y dónde se puede vivir. En el MVP el agua no erosiona ni deposita sedimento; queda para más adelante (elección del usuario, 2026-11-21).

## Fantasía del jugador

El jugador no toca el agua: la lee y la prepara. En primavera el arroyo baja lleno, y unos días crece y se extiende por el lecho de grava; las charcas de los meandros brillan. Tras una tormenta de otoño, las ramblas bajan con agua un par de días. En verano la charca se encoge, el borde de barro queda al aire y algunos años el río deja de correr en algún tramo. Lo que el jugador hizo antes (un dique, una charca excavada, vegetación junto al agua) decide si la colonia pasa el verano con holgura o mirando el lecho seco (§3; pilar 2: condiciones, no órdenes).

La recompensa llega con los años. Después de reforestar las laderas y la ribera, el arroyo aguanta un verano entero que antes lo habría cortado. No ha llovido más (D14): el valle ha aprendido a guardar el agua, que se infiltró en las tormentas y vuelve al cauce desde el acuífero (pilar 1). El jugador lo ve en el mundo y no en un número (principio transversal).

Momento de referencia: el primer verano en que el jugador comprueba que el agua sigue corriendo junto a la ribera que plantó, mientras aguas arriba, donde no plantó, el lecho está seco.

## Diseño detallado
### Reglas

1. **Gravedad (B: water H-01).** El agua superficial solo va hacia donde su superficie queda más baja (terreno más lámina de agua). Nada la sube, salvo obras que gasten trabajo o energía (`agua/obras-hidraulicas`, más adelante).
2. **Entrada por el borde (D37).** El caudal entra por los puntos de entrada del río (`mundo/generacion-del-mapa`, regla 7). Es el `caudal_entrada_m3s` de la estación por el factor del tipo de año, más el pico de primavera (F1). Es una tasa lenta: `caudal_entrada_m3s` es el caudal por día natural, y su volumen por día de juego va multiplicado por `factor_calendario` (`partida/tiempo`, regla 4). Es alto en primavera, medio en otoño e invierno y bajo en verano (B: water, "Balances estacionales", con el río en lugar de los manantiales). El tipo de año (normal, seco o húmedo) lo sortea `mundo/clima` con su propio flujo de números aleatorios (su regla 3 y F1; propagación del 2026-11-26), y hidrología solo lee el del año en curso; el factor del caudal de cada tipo de año (`factor_anio_seco`, `factor_anio_humedo`) sigue siendo de hidrología. En un año seco, el caudal de verano es 0 (elección del usuario, 2026-11-21; F1). **El primer año nunca es seco** (elección del usuario, 2026-11-21): clima lo da siempre normal.
   - **Entrada cerrada** (decisión del usuario W9 b, 2026-11-25). Si un muro, una pared de roca o un relleno ocupa una celda de entrada (`mundo/terraformacion`, regla 11), el caudal sigue entrando por esa celda, sobre su superficie (la coronación del muro o de la pared, o el terreno nuevo), y desde ahí sigue la gravedad (regla 1): cae a las celdas vecinas más bajas del mapa o se embalsa donde la orografía lo deje. El volumen que entra no cambia, y no hay regla especial para la obra.
3. **Pico de crecida** (decisión del usuario, 2026-11-23). Cada primavera, durante `dias_pico_crecida` días de juego seguidos, entra un **aporte extra** de `factor_pico_crecida` veces el caudal natural de primavera (`caudal_entrada_m3s[primavera]`, sin `factor_calendario`), que se suma al caudal base escalado (decisión del usuario W1, 2026-11-25; F1). Es un evento en cifras reales: ni su duración ni su volumen se escalan con `factor_calendario`, y no es un multiplicador del caudal escalado (decisión del usuario, 2026-11-24; `partida/tiempo`, regla 4). El valor de `factor_pico_crecida` lo calibra el spike R-04 (pregunta abierta 2). Empieza en un día de la primavera sorteado con la semilla, entre el segundo y el último que deja el pico entero dentro de la estación. Nunca empieza el día 1, porque el primer día de la partida es parcial y el pico no entraría entero (decisión del usuario, 2026-11-24; `partida/tiempo`, regla 3). El aporte lleva el factor del año: `factor_anio_humedo` en un año húmedo y `factor_anio_seco` en uno seco (decisión del usuario W1, 2026-11-25). El pico de un año normal es la **crecida ordinaria**; el de un año húmedo, la **extraordinaria**.
4. **Lluvia en tormentas** (decisión del usuario, 2026-11-23). La lluvia cae sobre todo el mapa, también sobre el agua, en tormentas que caen en un día de juego y duran lo que dice clima (1–3 h por ahora, variable; decisión del usuario, 2026-11-29; ADR-0001 D6): la lluvia entra repartida en esa duración (hietograma), nunca en un solo paso ni repartida en todo el día. Son eventos: no se escalan con `factor_calendario` (`partida/tiempo`, regla 4). Las tormentas son de `mundo/clima` (su regla 4 y F2; propagación del 2026-11-26): clima sortea con su propio flujo los días de las `tormentas_por_estacion` tormentas de cada estación y su reparto, y le da a hidrología la tormenta del día y su lámina, solo el día en que cae. La lluvia de la estación es `lluvia_mm_estacion` × el factor de lluvia del tipo de año (`factor_lluvia_anio_seco` 0,6 en año seco, 1 en año normal, `factor_lluvia_anio_humedo` 1,4 en año húmedo; elección del usuario, 2026-11-26), y la suma de sus tormentas es siempre esa lluvia, exacta. Los días sin tormenta no llueve. La lluvia nunca cambia por lo que haga el jugador (D14).
5. **Escorrentía.** El agua que el suelo no admite (F2) se queda en la superficie, baja por la pendiente y se concentra en las ramblas y en el cauce.
6. **Acumulación (B: water, "La acumulación es emergente").** Una depresión es una forma del terreno: un conjunto de celdas cuya cota queda por debajo de su borde. El agua que llega a sus celdas se queda en ellas, y cada celda se ve con agua cuando su lámina alcanza `profundidad_visible_min_m` (≥); lo que el jugador llama charca o lago es el conjunto de celdas con agua visible de una depresión. Cuando el agua de la depresión llega a la cota de su borde, desborda por el punto más bajo de ese borde; si hay dos puntos igual de bajos, desborda por el primero en el orden fijo de celdas (→ ADR). Un lecho seco o un meandro abandonado al que llega agua vuelve a llevarla, sin regla especial (B: water H-17).
   - **El agua no es una entidad** (decisión del usuario, 2026-11-25; criterio del principio transversal, aplicado en `docs/00-vision/pilares.md` el 2026-11-26). El agua que se ve (lámina) y la del suelo solo tienen estado por celda (lámina, humedad, estado y días sin lámina), y el cauce del río, por tramo (corriente o cortado). Los demás datos de hidrología no son masas de agua: el acuífero es un depósito por tramo del valle (regla 10) y el saldo de agua retirada es por sistema (regla 12). Una charca, un lago o el río no tienen identidad, nombre ni ciclo de vida (no "nacen" ni "se secan" como objetos) y no llevan avisos propios. El jugador lee el estado de la orografía y del agua y decide.
7. **Suelo e infiltración.** Cada sitio tiene una **capa activa**: los primeros `espesor_capa_m` de su columna de estratos (`mundo/terraformacion`, regla 6), sean de uno o de varios sustratos. Su capacidad de infiltrar, su retención, su percolación y su capacidad de campo salen de esos estratos (F2 y F3), así que cambian cuando la terraformación cambia la columna. La materia orgánica del suelo (`mo_pct`, de `mundo/suelo`) no cambia la hidráulica en el MVP: solo cuenta el sustrato. El agua pasa al suelo según la capa activa (grava y arena mucho, limo medio, arcilla poco, roca casi nada) y según la vegetación, que la aumenta; nunca entra más agua de la que cabe (decisión del usuario, 2026-11-23).
8. **Humedad del suelo (de 0 a 100, D3).**
   - Sube con la infiltración y con el agua que llega de lado.
   - Baja con la evaporación, que depende de la ET0 de la estación (`mundo/clima`, regla 5) y de la sombra de la vegetación, que la reduce (F4). Del microclima, lo único que cuenta en la evaporación es esa sombra, y la calcula hidrología, no clima (clima, regla 5; propagación de clima-rev, 2026-11-26).
   - Baja también con lo que consumen las plantas, que es dato de vegetación, y que nunca pasa de una parte de la evaporación que su sombra ahorra (F3).
   - Por encima de la capacidad de campo, el agua percola de forma continua al acuífero de su tramo, al ritmo que deja el estrato de debajo de la capa activa (F3).
9. **Humedad lateral** (decisión del usuario, 2026-11-23). El agua del suelo y de la lámina pasa de lado entre sitios vecinos, de más húmedo a menos húmedo, y sale del agua que tiene el sitio de origen (F7). Con los valores por defecto, junto a un agua permanente el suelo se humedece hasta unos `alcance_humedad_lateral_m` (B: world-generation, "Simulación hídrica"; B: water H-13). No pasa a través de muros, paredes de roca ni escalones verticales (regla 15).
10. **Acuífero (elección del usuario, 2026-11-21; zonas, decisión del usuario, 2026-11-23).** Es un depósito por zona amplia del mapa: el valle se divide en tramos de `longitud_zona_acuifero_m` a lo largo del cauce del río, y cada sitio pertenece al tramo de su punto del cauce más cercano. Lo recarga la percolación de sus sitios. Descarga despacio, y más cuanto más lleno está, en las celdas de su tramo que el mapa estático del agua marca como cauce del río o como charca inicial (la depresión del meandro y su conexión, `mundo/generacion-del-mapa`, regla 7: un conjunto fijo de celdas del terreno, tengan agua o no), repartida a partes iguales entre ellas en el orden fijo de celdas. Tiene un tope: lleno, ya no admite percolación, el suelo se satura y el agua sigue por la superficie. En el futuro expone el nivel freático para los pozos (`agua/obras-hidraulicas`).
11. **Evaporación del agua libre:** según la estación, reducida por la vegetación de la orilla, y nunca más agua de la que hay en la lámina (B: water, "Crecer un foco de agua existente"). Un sitio con lámina solo evapora como agua libre; uno sin lámina, como suelo (F4), según tenga lámina en ese subpaso (P-4, 2026-12-01).
12. **Consumo y aporte** (aporte y molino: decisión del usuario W3, 2026-11-25).
    - **Extracción:** beber, regar o acarrear son comandos de otros sistemas que retiran agua de un sitio concreto: la lámina de una celda. Nunca se retira más de la que hay. El acuífero atiende las extracciones de pozos en el paso diario, con el reparto por identificador de pozo (`agua/obras-hidraulicas`, regla 7; F5); las extracciones a lámina siguen en la fase 1 del paso, como el resto de comandos. [PREGUNTA: aplicada la recomendada — la propuesta decía «fase 2» para las extracciones a lámina desde acequia, pero esta especificación y `partida/tiempo` (regla 12) las aplican en la fase 1; se mantiene la fase 1 y el ADR fija el reloj del pozo (diario) frente a las del paso.] Las extracciones de un paso se aplican todas al empezar el paso hidrológico siguiente, sobre el agua que hay en ese momento (casos límite: reparto).
    - **Aporte:** el agua regada o acarreada vuelve al valle con un comando de aporte, que suma agua a la lámina o al suelo de un sitio concreto. Solo se aporta agua retirada antes: hidrología lleva, por cada sistema que extrae, el agua que ha retirado y aún no ha devuelto, y un aporte nunca pasa de ese saldo (si lo pide, se aporta el saldo, como una extracción que pide más de lo que hay). El saldo es por sistema y no se traspasa: el agua la devuelve el mismo sistema que la retiró, y las especificaciones de `agua/riego` y `colonos/necesidades` declararán que devuelven el agua al mismo sistema que la retiró (decisión del usuario W11, 2026-11-25). Si otro sistema la intenta devolver, su saldo es 0 y no aporta nada (casos límite). Un aporte al suelo llena el hueco de la capa activa (W_max − W) y el exceso pasa a la lámina de la celda. Los aportes de un paso se aplican en la misma fase que las extracciones, justo después de ellas, en el orden fijo de celdas (→ ADR).
    - **Molino:** mover un molino no retira agua. El molino solo lee el caudal del sitio (`energia/mecanica`), y el agua sigue su camino.
    - **Relojes:** el consumo de los colonos es un flujo de actividad × k y la demanda de agua de las plantas es una tasa lenta: ambos van por día natural × `factor_calendario`, así que lo que un colono puede acarrear frente a lo que pide un cultivo queda en cifras reales (cierra la pregunta abierta 2 de `partida/tiempo`; tiempo observable, 2026-11-30).
13. **Salida.** El agua sale del mapa solo por los puntos de salida del río: las celdas del borde aguas abajo que ocupa el cauce (`mundo/generacion-del-mapa`, regla 7). En ellas sale libremente, sin remansarse. El resto de los bordes no deja pasar agua; generación drena el terreno hacia el cauce para que no se forme un lago contra el borde.
14. **Crecidas e inundación (D12; decisión del usuario, 2026-11-23).** Emergen del pico de primavera (regla 3) y de las tormentas, sin guion.
    - Un sitio está **inundado** cuando tiene agua visible conectada con el cauce del río y la superficie de ese agua supera en más de `margen_inundacion_m` la cota de orilla de ese cauce junto al sitio. La cota de orilla de un punto del cauce es su fondo más su profundidad (`mundo/generacion-del-mapa`, regla 2), y la del sitio es **la más alta entre los puntos del cauce cercanos** (decisión del usuario W7, 2026-11-25): los de ese cauce cuya distancia al sitio no pasa de la del punto más cercano más `tolerancia_orilla_m`. Así, entre dos lazos de un meandro manda la orilla del lazo de aguas arriba, más alta, y un sitio no se marca Inundado por estar más cerca del lazo de aguas abajo. Deja de estarlo cuando la superficie baja de esa cota más `margen_inundacion_m` − `histeresis_inundacion_m`. Un dique que embalsa el río también inunda lo que cubre. En el MVP solo cuenta el cauce del río, el único con profundidad definida; las ramblas, los meandros abandonados y la depresión de la charca no se usan como orilla (decisión del usuario, 2026-11-25). Una celda del cauce del río (mapa estático del agua) nunca está Inundado: con agua está Con agua, aunque la crecida pase por encima de la orilla; Inundado es solo para el suelo que no es cauce (CA-17a; precisado el 2026-11-26 a petición de `interfaz/avisos`, que no usa el cauce para unir orillas).
    - La crecida ordinaria no puede subir el agua junto al punto de inicio por encima del rellano (F6): es el contrato F3 con generación. Las extraordinarias pueden llegar al campamento.
    - Hidrología calcula una sola vez, al terminar el asentamiento, en cada celda del mapa estático del agua el **nivel de crecida ordinaria** (F6): la cota que alcanza el agua con la crecida ordinaria. Solo sirve para la garantía de generación (el rellano de inicio, F6); no se actualiza durante la partida, no forma parte de su estado ni del guardado (decisión del usuario, 2026-11-25: pregunta abierta 14, opción a). No alimenta ningún aviso ni ninguna propuesta al jugador: el jugador no recibe avisos de lo que podría pasar, sino del estado actual (Inundado, tramo cortado), y descubre cuánto crece el río cuando lo ve (criterio del usuario, 2026-11-25).
    - Hidrología marca qué sitios se inundan y con qué profundidad; los daños, si los hay, son de construcción y leen la profundidad.
15. **Respuesta al terreno y contrato con terraformación.** Cualquier cambio de altura (terraformación, canales, diques) entra en vigor en el siguiente paso hidrológico, y el agua se redistribuye con estas mismas reglas. La simulación no distingue lo natural de lo construido (B: water, "El flujo sigue el terreno"). Hidrología no valida ni rechaza un cambio por el estado del agua: lo aplica y el agua responde (el juego valida la física, no el estado del agua; decisión del usuario, 2026-11-25).
    - **Varios cambios en un mismo paso:** se aplican todos juntos al empezar el paso hidrológico siguiente, en el orden de su clave canónica (`mundo/terraformacion`, regla 16). El resultado no depende del orden de llegada.
    - **Relleno bajo agua** (decisión del usuario, 2026-11-23): el agua de la lámina que ocupa el relleno sube la lámina de las celdas de agua conectadas con ella, en el orden fijo de celdas; si no hay ninguna, queda como lámina sobre el relleno y sigue la gravedad. Nunca se pierde.
    - **Corte** (decisión del usuario W8, 2026-11-25): igual que con una columna cambiada. El agua del suelo de lo que se corta se queda en la celda: llena primero el hueco de la nueva capa activa (regla 7), con el agua que ya guarda lo que queda, y solo el exceso sobre su retención (W_max) pasa a la lámina de la celda.
    - **Columna cambiada:** la capa activa se recalcula (regla 7); si el agua del suelo pasa de la nueva retención, el exceso pasa a la lámina de la celda.
    - **Escalón vertical** (abierto o bajo agua): es un salto de cota entre celdas vecinas; el agua cae por él hacia la celda baja sin límite de pendiente.
    - **Muros y paredes de roca:** sus celdas son estancas. Cuentan con la cota de su coronación, no infiltran y no dejan pasar humedad lateral; el agua que llega por encima de la coronación desborda.
    - **Pasarelas** (`logistica/caminos`): el agua las ignora y pasa por debajo. Hidrología solo publica la cota de la superficie del agua en las celdas bajo el tablero, como en cualquier otra celda, y no tiene un estado propio del tablero: el estado del tablero es el Cortado de `logistica/caminos` (su regla 9, con su histéresis), y los daños, si los hay, son de construcción (decisión del usuario W6, 2026-11-25).
16. **Asentamiento inicial.** La partida empieza en primavera (elección del usuario, 2026-11-21), antes del pico. Tras la generación, el valle se simula con las condiciones de primavera sin pico ni tormentas, con el calendario detenido, hasta que el volumen total de agua superficial y del suelo varíe menos de `umbral_asentamiento_frac_dia` (con un mínimo absoluto de `umbral_asentamiento_min_m3`) durante `dias_estables_asentamiento` días seguidos, o hasta `dias_max_asentamiento`. Las tasas lentas del asentamiento usan ya `factor_calendario`, para que el agua asentada sea la del mismo régimen que la partida (decisión del usuario, 2026-11-24; `partida/tiempo`, regla 3). La partida empieza con el agua como esté (decisión del usuario, 2026-11-23; generación, regla 9).
    - **Reloj del asentamiento** (decisión del usuario W5, 2026-11-25). `dias_max_asentamiento`, `dias_estables_asentamiento` y `umbral_asentamiento_frac_dia` se cuentan en días de juego sin escalar: un día de asentamiento es un día de juego entero (86.400 s de mundo, con su paso diario), cualquiera que sea `dias_por_estacion`, y la variación del umbral es la de un día de juego. Son un criterio de convergencia, no un periodo físico. Como cada día de juego aplica `factor_calendario` días naturales de tasas lentas, con 15 días por estación los 365 días de `dias_max_asentamiento` son unos 2.222 días naturales, y el umbral relativo es más exigente que con 90 días (se acepta).
    - **Suelo:** empieza con `humedad_suelo_inicial_pct` y se simula durante el asentamiento, así que las orillas ya están húmedas al empezar.
    - **Acuífero** (decisión del usuario W2, 2026-11-25). No se simula hasta llenarse: cada tramo empieza en `nivel_acuifero_inicial_frac`, porque llenarlo de verdad llevaría años de juego. Durante el asentamiento su nivel queda fijo en ese valor inicial: recibe la percolación de sus sitios hasta el hueco que deja ese nivel (F3) y descarga en el cauce lo que da F5 con ese nivel, pero ni lo uno ni lo otro cambia V.
    - **Conservación:** por eso el asentamiento es una fase que no conserva el agua: el acuífero hace de fuente y de sumidero. El balance del pilar 3 (CA-02) se cuenta desde el inicio de la partida, con el agua asentada como estado inicial.
    - Al terminar se calcula el nivel de crecida ordinaria (F6), la única vez que se calcula (pregunta abierta 14, opción a).
17. **Ritmos, unidades y determinismo.** El agua superficial avanza con el reloj hidrológico (→ ADR); la humedad del suelo y la humedad lateral, con **subpasos fijos repartidos en el día** (`subpasos_por_dia_natural`, `partida/tiempo`; ADR-0013 D2; propagación P-1, 2026-12-01) y el orden 2–5 de F0 dentro de cada subpaso; el acuífero y los estados, con paso diario (R-05), en el orden de F0. La descarga del acuífero del día d entra como caudal, igual en cada paso del día siguiente (F5). Un día de juego son siempre 86.400 s de mundo, sea cual sea su duración real (D18): los caudales en m³/s se convierten con ese valor. Hidrología usa tres de las clases de procesos de `partida/tiempo`, regla 4 (la cuarta, la muestra por día de juego, es del tiempo del día de clima y no la usa), y cada parámetro es de una (decisión del usuario, 2026-11-24):
    - **Reloj del día:** el paso diario y el agua superficial, sin escalar.
    - **Flujos de actividad × k** (tiempo observable, opción C, decisión del usuario, 2026-11-30): las extracciones de agua de los colonos (consumo, acarreo y riego a mano) se multiplican por k = `factor_calendario` (por día natural × k, como las tasas lentas), igual que la producción y el consumo de comida. Los aportes de vuelta al valle (regla 12) devuelven lo retirado, también ×k. El método del agua no cambia: solo la cantidad que piden esos comandos.
    - **Tasas lentas,** por día natural y multiplicadas por `factor_calendario` (`partida/tiempo`, F2; ≈ 6,09 con 15 días por estación): `caudal_entrada_m3s`, `et0_mm_dia`, `k_percolacion_mm_dia`, `k_lateral_mm_dia`, `k_descarga_dia`, el consumo de las plantas y la infiltración de la lámina que ya hay (charcas, cauce, acequias y escorrentía sobre suelo permeable: `k_infiltracion_mm_dia` × `factor_calendario`; F2; ADR-0013 D4, P-2).
    - **Eventos,** en días de juego y sin escalar: las tormentas (con `lluvia_mm_estacion`; su infiltración es un evento sobre la lluvia de la tormenta, F2) y el pico de crecida (`dias_pico_crecida`).
    - **Invariante, por proceso** (`partida/tiempo`, regla 4). Con el mismo forzamiento (la misma entrada y las tormentas en los mismos días: la de fracción f, con 0 ≤ f < 1, en el día ⌊f × `dias_por_estacion`⌋ + 1), el total de una estación de cada tasa lenta aplicada en pasos diarios no se aparta del de la referencia en más de `tolerancia_balance_frac` × máx(|total de referencia|, piso absoluto). La referencia es la solución convergida: la misma tasa con subpasos tan finos que partirlos por la mitad cambia el total menos de `tolerancia_balance_frac` / 10 (decisión del usuario, 2026-11-24). Cómo se consigue es del ADR, y el piso de cada magnitud es la pregunta abierta 4. Los valores de Parámetros se calibraron con un cubo diario explícito; frente a la referencia convergida, la percolación de la grava puede salir la mitad (CA-40 de tiempo), así que se recalibran tras el spike R-04.
    - **El valle entero no es invariante.** El agua superficial va con el reloj del día: su área mojada, lo que evapora y lo que pierde por el lecho cambian con el caudal por día de juego. Cuánto cambia con `dias_por_estacion` lo mide el spike R-04.
    - **Asentamiento:** sus días son días de juego sin escalar (regla 16; decisión del usuario W5, 2026-11-25).
    - **Franja de barro:** `dias_franja_barro` se cuenta en días de juego sin escalar, con el reloj del día: el contador de días sin lámina sube 1 por cierre de día, cualquiera que sea `dias_por_estacion` (decisión del usuario W10, 2026-11-25). La clase de la lámina permanente es la pregunta abierta 6.
    - Los mm se convierten en m³ con el área de la celda. Los estados se evalúan una vez al día, en el paso diario, con la foto del último paso del día (decisión del usuario W4, 2026-11-25; F0, paso 7).
    - Misma semilla y mismas órdenes en los mismos pasos dan el mismo agua en el mismo equipo, a cualquier velocidad de juego. Entre equipos distintos se admite una pequeña tolerancia (respuesta del usuario en R-04).
18. **Fuera del MVP:** erosión y sedimento (elección del usuario, 2026-11-21), contaminación (D12) y congelación (B: water H-21).

### Estados y transiciones

Se evalúan una vez al día, en el paso 7 de F0, con la **foto del último paso del día**: la instantánea que deja la fase 2 del paso que cierra el día (`partida/tiempo`, regla 12), antes de los cambios del paso diario (decisión del usuario W4, 2026-11-25). La lámina, la cota de la superficie y la humedad que cuentan son las de esa foto; la humedad es la que dejó el paso diario anterior, porque solo cambia en el paso diario. Lo que cambia el paso diario de hoy (la tormenta, la evaporación, la infiltración, la descarga) cuenta en la foto de mañana. Para cada sitio vale el primero que se cumple, de arriba abajo.

| Estado | Condición | Pasa a |
|---|---|---|
| Inundado | Agua visible por encima de la orilla de su cauce más `margen_inundacion_m`, en una celda que no es del cauce del río (regla 14) | Con agua, Húmedo o Seco, cuando la superficie baja de la orilla más `margen_inundacion_m` − `histeresis_inundacion_m` (según la lámina y la humedad que queden) |
| Con agua | Lámina ≥ `profundidad_visible_min_m` (cauce, charca, lago) | Inundado; Húmedo o Seco, al bajar la lámina del umbral |
| Húmedo | Sin lámina visible y humedad ≥ `humedad_seco_max_pct` | Con agua o Inundado, cuando le llega agua; Seco, al bajar la humedad |
| Seco | Sin lámina visible y humedad < `humedad_seco_max_pct` | Húmedo, Con agua o Inundado, cuando le llega agua |

Cada tramo del cauce del río está además **corriente** o **cortado** (decisión del usuario W9 c, 2026-11-25):
- **Tramo del cauce:** un tramo fijo, el mismo que el del acuífero (regla 10): la parte del cauce del río, según el mapa estático del agua, que cae en cada tramo de `longitud_zona_acuifero_m` a lo largo del cauce. Es del terreno y del mapa estático, no del agua: no depende de dónde haya agua ni cambia durante la partida (regla 6).
- **Sección:** en cada punto de la línea central del cauce (`mundo/generacion-del-mapa`), las celdas del cauce que la cruzan de orilla a orilla. Una sección está **sin agua** cuando ninguna de sus celdas tiene lámina visible.
- **Corte:** una racha de corte son al menos `longitud_corte_min_m` seguidos, medidos a lo largo de la línea central, de secciones sin agua. Un tramo está cortado cuando contiene alguna sección de una racha de corte; la racha se mide sobre el cauce entero, así que una que cruza el límite entre dos tramos corta los dos. El punto de corte es la primera sección aguas arriba de cada racha.
- Es la señal del verano seco.

Además, cada celda guarda los días de juego que lleva sin lámina visible desde la última vez que la tuvo (para la franja de barro; W10).

### Interacción con otros sistemas

| Sistema | Entra a hidrología | Sale de hidrología | Dueño |
|---|---|---|---|
| mundo/generacion-del-mapa | Terreno, columna de estratos, mapa estático del agua (con puntos de entrada y salida) y punto de inicio | Agua asentada; nivel de crecida ordinaria, calculado una vez al terminar el asentamiento, por celda del mapa estático del agua (F6), para el contrato del rellano de inicio | Generación: terreno y rellano. Hidrología: asentamiento y nivel de crecida |
| mundo/clima | Tipo de año en curso; la tormenta del día y su lámina, solo el día en que cae; ET0 de la estación (`et0_mm_dia`) | Estado (Con agua o Inundado) y humedad del suelo por sitio, cerrados en la fase 3 (para el microclima) | Clima (los sorteos y los valores); hidrología (cómo los aplica) |
| partida/tiempo | Fecha, estación, cambio de día, fases del paso, `factor_calendario` | — | Tiempo |
| mundo/suelo (borrador) | Propiedades hidráulicas por sustrato (`k_infiltracion_mm_dia`, `retencion_mm_por_m`, `k_percolacion_mm_dia`, `k_lateral_mm_dia` y `humedad_campo_pct`), de suelo; la materia orgánica no las cambia en el MVP | Humedad del suelo, estado por celda | Suelo (las propiedades por sustrato); hidrología (la humedad) |
| ecologia/vegetacion (borrador) | Cobertura publicada por celda (cultivos incluidos, según su fase), T_plantas por celda (cultivos sumados en un solo T_plantas), `mejora_veg`, `sombra_veg` y `sombra_orilla` | Humedad del suelo, estado por celda (Con agua o Inundado), agua cercana | Vegetación (cobertura, consumo y los tres coeficientes); hidrología (la humedad, el tope del consumo y `cobertura_orilla`) |
| mundo/terraformacion, agua/obras-hidraulicas (`especificacion.md`) | Cambios de terreno y de columna, muros y paredes (comandos); extracciones de pozos al acuífero en el paso diario (F5) | Lámina por celda (tramos bajo agua); redistribución del agua | Ellos (el cambio); hidrología (la respuesta) |
| produccion/recursos-y-materiales | — (los montones sueltos, como los acopios de terraformación, no cambian el agua) | Lámina por celda (montón con agua: nadie lo recoge ni deja nada en él) | Hidrología (la lámina); recursos (el montón) |
| [agua/riego](../riego/especificacion.md), colonos/necesidades | Extracciones y aportes del agua retirada antes por el mismo sistema (comandos, regla 12; W11) | Agua disponible por sitio; saldo de agua retirada sin devolver, por sistema | Hidrología |
| energia/mecanica | — (el molino no retira agua, regla 12) | Caudal por sitio | Hidrología (el dato); energía (lo que hace con él) |
| construccion/edificios, construccion/obras | **El edificio es obstáculo del agua con la mecánica de muro/relleno** (regla 15): su huella aporta una **cota de superficie por celda** que sube con los cimientos (`cota_suelo`) y los muros (`cota_suelo + altura_muro_m`) y vuelve al terreno al demoler; el agua rodea o rebasa la coronación, la lluvia sobre la huella escurre a las vecinas y el agua desplazada nunca se pierde (aprobado 2026-11-29 con `construccion/edificios`). Las cotas cambian en tiempo de juego (TR: obstáculos dinámicos en el agua 2D; entra en el spike y el ADR del agua) | Sitios inundados y su profundidad; cota de la superficie del agua por celda (también bajo los tableros de las pasarelas y el anillo exterior del edificio, para Anegado) | Hidrología (el dato); construcción (los daños) |
| logistica/caminos | `factor_infiltracion_camino` por sitio; pasarelas | Profundidad y cota de la superficie del agua por celda (con la cota bajo el tablero, caminos decide el Cortado de una pasarela, su regla 9; W6); exceso de agua del día por sitio (lo que no se infiltró, F2), para el barro | Hidrología (el dato); caminos (su factor, el barro y el estado del tablero) |
| interfaz/capas-de-informacion, interfaz/avisos | — | Humedad, profundidad, flujo, acuífero por tramo, estados por celda; a capas, también los tramos cortados, que no se avisan (solo el estado actual; nunca el nivel de crecida ordinaria ni otra previsión, ni un estado de una charca o un lago como objeto) | Hidrología (el dato) |

## Fórmulas

Especificación de intención (decisión del usuario, 2026-11-21): se formulan los balances, no el método numérico. Cómo se mueve el agua superficial celda a celda (tuberías virtuales, LISFLOOD-FP u otro) es del ADR del spike R-04. Los modelos de suelo simplifican el balance de "cubo" de FAO-56 (Allen et al., 1998). Las tasas lentas de F1 a F7 y de Parámetros son por día natural (regla 17) y están calibradas con estaciones de 90 días, donde un día de juego es casi un día natural (`factor_calendario` ≈ 1,01); con los 15 días de `partida/tiempo` se aplican multiplicadas por `factor_calendario`. Los eventos (tormentas y pico) son por día de juego. El pico es un aporte extra sobre el caudal base escalado (W1, 2026-11-25), y su valor está por calibrar (pregunta abierta 2). Ningún paso crea ni destruye agua: cada salida está limitada al agua que hay, y cada entrada al hueco que queda.

### F0. Orden del paso diario

**Subpasos (P-1, ADR-0013 D2; 2026-12-01).** Los pasos 2 a 5 no son un bloque diario: corren en **subpasos fijos repartidos de forma uniforme entre los pasos del día** (`subpasos_por_dia_natural` por día natural, N = ⌈n × `factor_calendario`⌉ por día de juego; como mucho uno por paso de mundo, dentro de la petición del agua de ese paso), con el orden 2–5 dentro de cada subpaso. Cada subpaso integra el tiempo transcurrido desde el anterior y usa la fecha del inicio de su paso. Los pasos 1 (la lluvia, en su hietograma), 6 (acuífero) y 7 siguen su reloj; la descarga D del paso 6 del día d no entra de golpe: se vierte en las celdas de cauce del tramo como aporte igual en cada paso del día d + 1.

Cada día de juego, en cada sitio y en el orden fijo de celdas (→ ADR). Las tasas lentas de los pasos 3 a 6 se aplican por día natural × `factor_calendario`. El paso es un paso diario interno: corre en la fase 3 del paso que cierra el día, antes que los de caminos, y usa **la fecha del anuncio** (`partida/tiempo`, regla 12): la ET0, la tormenta y el tipo de año son los de la estación y el día que se cierran, también en su último día. El primer día de la partida es parcial (de `hora_inicio_h` a las 24:00): aplica (24 − `hora_inicio_h`) / 24 días de juego de tasas lentas y su tormenta cae entera (`partida/tiempo`, regla 3):
1. La lluvia de la tormenta del día, si la hay, se suma a la lámina (regla 4), repartida en la duración de la tormenta (1–3 h; clima, regla 4) y no de una vez; el total es exacto (2026-11-29).
2. Infiltración (F2): pasa de la lámina al suelo.
3. Evaporación y consumo de las plantas (F4 y F3), limitados al agua que hay.
4. Percolación (F3): pasa del suelo al acuífero del tramo, si cabe.
5. Humedad lateral (F7).
6. Acuífero (F5): suma la percolación y descarga en el cauce del tramo (los pozos están aplazados a `agua/obras-hidraulicas`, regla 12).
7. Estados, tramos cortados y días sin lámina, evaluados con la foto del último paso del día (la instantánea de la fase 2 de este mismo paso), no con el agua que dejan los pasos 1 a 6 (decisión del usuario W4, 2026-11-25; Estados y transiciones).

**Paso diario diferido (C3, admin 2026-11-30; recomendada aceptada por el usuario).** Con el núcleo del agua en la GPU, la foto del último paso del día llega R pasos después (ADR-0001), de modo que el paso 7 no puede leerla en la fase 3 del paso que cierra el día. Los estados diarios del día d (paso 7) se evalúan en el paso R del día d + 1, como paso diario diferido declarado (`partida/tiempo`, regla 12), con la foto del último paso del día d y la fecha del anuncio del día d. **Corrección P-3 (ADR-0013, 2026-12-01):** los pasos 2 a 5 corren en el solver junto al agua (subpasos) y el cierre del día lee la H pedida R_h pasos antes (`R_h` = 20, `partida/tiempo`); solo el paso 7 es diferido. Suelo, vegetación y cultivos leen en el cierre la H de su día, sin diferirse (ADR-0002 D5 no cambia; sin variante A2). Los pasos diarios de caminos que leen estados o tramos cortados leen los del día anterior hasta que se evalúan (orden: ADR del orden de procesos).

Entre dos pasos diarios, el agua superficial se mueve con el reloj hidrológico: un **paso hidrológico** es la parte de agua de cada paso de simulación (fase 2 de `partida/tiempo`, regla 12); si el agua superficial necesita subpasos dentro de él, es del ADR. Las extracciones y los cambios de terreno llegan como comandos y se aplican en la fase 1 de cada paso de simulación (reglas 12 y 15; `partida/tiempo`, regla 12); el agua de la fase 2 ya los ve.

Los procesos por paso del agua corren en la fase 2 de `partida/tiempo` (regla 12), con la fecha y la hora del inicio del paso, en este orden: extracciones (retiran el agua de las que están activas tras la fase 1), aportes (regla 12), agua superficial (con la entrada del río y el pico de F1, con la estación del inicio del paso) e instantánea. Los colonos que andan leen la instantánea del paso anterior; los procesos por paso de caminos que van detrás en la fase 2 (Cortado y Construido, y el rescate, el último) leen la de este paso. Lo que cambia el paso diario (la lámina de la tormenta, los tramos cortados, los estados) lo ven en la misma fase 3 los pasos diarios internos que corren después (los de caminos: barro y reintento del rescate), y el resto de procesos desde el paso siguiente: la tormenta del día se suma al cerrarlo, y el agua superficial la mueve a partir del primer paso del día nuevo (octava y novena revisión de `partida/tiempo`, 2026-11-25).

### F1. Caudal de entrada

La fórmula Q_entrada se define como:

`Q_entrada = caudal_entrada_m3s[e] × factor(e, tipo_año) × factor_calendario + aporte_pico(día)`, con `aporte_pico(día) = caudal_entrada_m3s[primavera] × factor(primavera, tipo_año) × factor_pico_crecida` en los días del pico y 0 el resto

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| caudal_entrada_m3s[e] | float | 0–2 | m³/s | data/ | Caudal de un año normal en la estación e, por día natural (su volumen por día de juego va × `factor_calendario`) |
| factor(e, tipo_año) | float | 0–2,5 | — | calculado | 1 en año normal; `factor_anio_seco` fuera del verano y 0 en verano en año seco; `factor_anio_humedo` en año húmedo |
| tipo_año | enum | normal, seco, húmedo | — | `mundo/clima` | El del año en curso, que sortea clima con su flujo propio (su regla 3 y F1, con `prob_anio_seco`, `prob_anio_humedo` y `max_anios_secos_seguidos`); el año 1 es siempre normal |
| factor_calendario | float | 1,01–9,13 | — | calculado | `partida/tiempo`, F2. Solo escala el caudal base, no el pico |
| factor(primavera, tipo_año) | float | 0,2–2,5 | — | calculado | El factor del año en primavera: 1 en año normal, `factor_anio_seco` en año seco y `factor_anio_humedo` en año húmedo (W1, 2026-11-25) |
| factor_pico_crecida | float | 1–10 | — | data/ | Veces el caudal natural de primavera que entra como aporte extra durante el pico. Valor provisional: lo calibra el spike R-04 (pregunta abierta 2) |
| aporte_pico(día) | float | ≥ 0 | m³/s | calculado | Aporte extra del evento del pico (regla 3) en los `dias_pico_crecida` días del pico de primavera; 0 el resto. Es un evento en cifras reales: no lleva `factor_calendario`, y se suma al caudal base escalado (decisión del usuario W1, 2026-11-25) |

**Rango de salida:** de 0 al caudal base escalado más el aporte del pico. En los días del pico, Q_entrada = `caudal_entrada_m3s[primavera]` × factor(primavera, tipo_año) × (`factor_calendario` + `factor_pico_crecida`); su máximo, en un año húmedo, depende del valor de `factor_pico_crecida` que fije el spike R-04 (pregunta abierta 2).
**Ejemplos:** verano normal: 0,03 m³/s por día natural, es decir, 2.592 m³ por día natural y unos 15.779 m³ por día de juego (× `factor_calendario` 6,0875 con 15 días por estación). Verano seco: 0. El aporte del pico en cifras reales, de un año normal, es 0,3 × 4 = 1,2 m³/s durante 3 días de juego, es decir 311.040 m³; el de un año húmedo, 0,3 × 1,6 × 4 = 1,92 m³/s (497.664 m³); el de un año seco, 0,3 × 0,5 × 4 = 0,6 m³/s (155.520 m³). Con 15 días por estación, el caudal base de primavera de un año normal es 0,3 × 6,0875 = 1,826 m³/s en tiempo de mundo, y durante el pico el río lleva 1,826 + 1,2 = 3,026 m³/s, 1,66 veces el base (a 10 días por estación, 1,44 veces; a 90, unas 5 veces). El aporte es el mismo con cualquier `dias_por_estacion`; lo que cambia es el caudal base sobre el que se suma.

### F2. Infiltración diaria

La fórmula I se define como:

`I = min(lámina, capacidad, hueco)`, con `capacidad = k_capa × factor_infiltracion_camino × (1 + mejora_veg × cobertura)` y `hueco = W_max − W`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| lámina | float | ≥ 0 | mm | calculado | Agua sobre el sitio al empezar el paso 2 de F0 (incluida la lluvia del día) |
| k_capa | float | 1–1000 | mm/día | calculado | Capacidad de infiltración de la capa activa: `espesor_capa_m / Σ(e_i / k_infiltracion_mm_dia[sustrato_i])` sobre sus estratos (el más impermeable manda) |
| factor_infiltracion_camino | float | 0–1 | — | data/ (de caminos) | El que da caminos para el sitio (`logistica/caminos`, regla 10): el del camino construido; si no hay, el del sendero; si no, 1. Una pasarela y un tramo en obra no aportan factor propio (cuenta el del sendero o 1). 0 es un camino impermeable |
| mejora_veg | float | 0–1 | — | data/ | Cuánto aumenta la infiltración la vegetación (dueño: `ecologia/vegetacion`, con el mismo valor) |
| cobertura | float | 0–1 | — | calculado | Cobertura vegetal del sitio (la que publica vegetación, que incluye los cultivos según su fase); 0 en un sitio con agua visible (la misma que usa `mundo/clima`, su regla 11; propagación de clima-rev, 2026-11-26). El agua visible es el estado Con agua o Inundado del sitio ese día (decisión del usuario, 2026-11-26, segunda revisión de clima); vegetación publica la cobertura de las plantas y quien la lee la pone a 0 en esos sitios: clima, al leerla, e hidrología, en sus F2 a F4 |
| W, W_max | float | ≥ 0 | mm | calculado | F3 |

**Dos clases de infiltración (P-2, ADR-0013 D4; 2026-12-01).**
- **Infiltración de la tormenta (evento, sin k).** En el primer paso de una tormenta, por celda: `I = min(lluvia de la tormenta, capacidad, hueco)` con el hueco de ese momento; I se suma a W y el exceso queda como lluvia pendiente de la celda, que los pasos de agua de la tormenta vierten en la lámina según el hietograma, con reparto entero de suma exacta. A la lámina solo va el exceso. `capacidad` no se multiplica por `factor_calendario` (`partida/tiempo`, regla 4). Es la que aplica el ejemplo de abajo.
- **Infiltración de la lámina que ya hay (tasa lenta, × k).** En cada subpaso, una celda con lámina infiltra `min(lámina, capacidad × Δt, hueco)`, con `capacidad` por día natural × `factor_calendario`. Cubre charcas, cauce, acequias y el agua que escurre sobre suelo permeable; recarga y percolación van con el mismo reloj.

**Rango de salida:** de 0 a la menor de las tres. Lo que no se infiltra es el **exceso de agua del día** del sitio, que sigue por la superficie (escorrentía) y que lee caminos para el barro.
**Ejemplo:** limo (50 mm/día) con `mejora_veg` 0,5 y cobertura 0,5, W = 100 de W_max = 180 y una tormenta de 70 mm: capacidad 62,5, hueco 80, I = 62,5; escurren 7,5 mm. Sin vegetación, la capacidad sería 50 e infiltraría 50: escurrirían 20 mm.

### F3. Agua del suelo (cubo)

Las fórmulas se definen como:

`E_real = min(E_suelo, W)` · `T_real = min(T_plantas, f_transpiracion_max × ahorro_sombra, W − E_real)` · `P = min(max(0, W − E_real − T_real − W_campo), k_perc × max(0, H − H_campo) / (100 − H_campo), hueco_acuifero)` · `W ← W − E_real − T_real − P` · `H = 100 × W / W_max`

con `W_max = Σ(retencion_mm_por_m[sustrato_i] × e_i)` sobre los estratos de la capa activa, `W_campo = Σ(humedad_campo_pct[sustrato_i] / 100 × retencion_mm_por_m[sustrato_i] × e_i)`, `H_campo = 100 × W_campo / W_max` (con un solo sustrato, o con el mismo valor en todos, es `humedad_campo_pct`; la percolación nunca deja el suelo por debajo de la capacidad de campo, regla 8) y `ahorro_sombra = ET0[e] × sombra_veg × cobertura × H / 100`. La H de E, T y P es la del principio del paso.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| W | float | 0–W_max | mm | calculado | Agua guardada en la capa activa |
| W_max | float | ≥ 5 | mm | calculado | Retención de la capa activa. La validación de datos exige que nunca baje de 5 mm, incluso en roca, con el `espesor_capa_m` cargado. Su máximo es el mayor `retencion_mm_por_m` × `espesor_capa_m` (900 mm con los rangos de suelo y terraformación) |
| e_i | float | > 0 | m | calculado | Espesor de cada estrato dentro de la capa activa (suman `espesor_capa_m`) |
| E_suelo | float | ≥ 0 | mm/día | calculado | F4 |
| T_plantas | float | ≥ 0 | mm/día | calculado | Consumo que piden las plantas del sitio (de vegetación), con los cultivos sumados en un solo T_plantas |
| f_transpiracion_max | float | 0–1 | — | data/ | Parte máxima del ahorro de la sombra que las plantas pueden consumir |
| k_perc | float | 0,1–200 | mm/día | data/ | `k_percolacion_mm_dia` del estrato justo debajo de la capa activa |
| H_campo | float | 0–90 | % | data/ | Capacidad de campo de la capa activa, de `humedad_campo_pct` por sustrato (de suelo), ponderada por la retención de cada estrato (arriba): por debajo, el suelo no percola |
| hueco_acuifero | float | ≥ 0 | mm | calculado | Lo que cabe aún en el acuífero del tramo (F5), en mm sobre la celda. **Desde P-6 (ADR-0013 D6, 2026-12-01)** no se evalúa celda a celda: un factor por tramo (Q16), fijado en el cierre del día con el hueco de ese momento, escala la percolación del día siguiente; si aun así ΣP supera el hueco, el exceso sale ese mismo día como descarga (F5) |
| P | float | ≥ 0 | mm/día | calculado | Percolación al acuífero |
| H | float | 0–100 | % | calculado | Humedad del suelo, el dato que leen suelo, vegetación y cultivos |

**Rango de salida:** W de 0 a W_max y H de 0 a 100, sin recortes: ninguna salida pasa del agua que hay. E, T y P son tasas lentas: en un día de juego se aplican por día natural × `factor_calendario`. Si un tope de capacidad (W_max, el hueco del acuífero) recorta el resultado de un paso, manda el invariante de `partida/tiempo` (regla 4) y cómo se resuelve es del ADR.
**Garantía del pilar 1:** como las plantas nunca consumen más que `f_transpiracion_max` (< 1) veces la evaporación que su sombra ahorra, con la misma humedad un sitio con vegetación pierde menos agua del suelo que el mismo sitio desnudo; y como además admite más agua en las tormentas (F2), su suelo guarda al menos lo mismo y percola al menos lo mismo. Más vegetación nunca da menos recarga. La garantía se enuncia sobre la referencia convergida de la regla 17 (el balance continuo conserva el orden entre los dos sitios), para dos sitios con el mismo forzamiento y sin humedad lateral entre ellos; el método del paso diario (→ ADR) debe conservar ese orden, y lo comprueba CA-10c. Un paso explícito con `factor_calendario` puede romperlo (42,6 mm de ET0 en un día de juego vacían una capa de grava de 40 mm).
**Ejemplo** (por día natural, `factor_calendario` = 1): limo con W_max = 180, W = 150 (H = 83,3), ET0 = 4, `sombra_veg` 0,4, cobertura 0,5: E_suelo = 4 × 0,8 × 0,833 = 2,667; ahorro_sombra = 4 × 0,2 × 0,833 = 0,667; con T_plantas = 2 y `f_transpiracion_max` 0,8, T_real = 0,533. Con `k_perc` de grava 20, H_campo 50 (W_campo = 90) y el acuífero con hueco: P = min(150 − 2,667 − 0,533 − 90; 20 × 33,33 / 50) = 13,333 mm. W queda en 133,467 (H = 74,1).

### F4. Evaporación

Las fórmulas se definen como:

`E_suelo = ET0[e] × (1 − sombra_veg × cobertura) × H / 100` (sitios sin lámina)
`E_libre = min(lámina, ET0[e] × (1 − sombra_orilla × cobertura_orilla))` (sitios con lámina)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| ET0[e] = `et0_mm_dia`[e] | float | 0–10 | mm/día | `mundo/clima` | Demanda de evaporación de la estación (clima, regla 5); tasa lenta, por día natural |
| sombra_veg, sombra_orilla | float | 0–0,8 | — | data/ | Cuánto reduce la evaporación la vegetación (dueño: `ecologia/vegetacion`, con los mismos valores) |
| cobertura | float | 0–1 | — | calculado | Cobertura vegetal del sitio, la que publica vegetación (cultivos según su fase); la de un sitio con agua visible es 0 (F2; `mundo/clima`, regla 11; agua visible: estado Con agua o Inundado del día) |
| cobertura_orilla | float | 0–1 | — | calculado | Media de la cobertura publicada (con la regla de agua visible ya aplicada: 0 en las celdas con agua visible) en las celdas sin agua visible a `radio_orilla_m` o menos de la celda con lámina (decisión del usuario, 2026-11-27; propuesta de vegetación, pregunta 11). Parámetro de hidrología. Sin celdas sin agua visible en ese radio, vale 0 |
| radio_orilla_m | float | 1–20 | m | data/ | Radio con el que se mide la orilla (parámetro nuevo de hidrología; 4 m provisional, por calibrar con el spike R-04 y CA-13; pregunta 16, cerrada) |
| H | float | 0–100 | % | calculado | F3 |
| lámina | float | ≥ 0 | mm | calculado | Agua sobre el sitio |

**Rango de salida:** de 0 a ET0 por día natural (× `factor_calendario` por día de juego). Un sitio evapora como suelo o como agua libre, nunca las dos cosas en el mismo subpaso (P-4, ADR-0013 D12; la evaporación libre se aplica en cada subpaso como tasa lenta, no como golpe diario). Un suelo seco casi no evapora. El tope de 0,8 en la sombra impide que la vegetación anule la evaporación (D34: nada cierra el balance gratis).
**Ejemplo:** charca en verano (ET0 = 7) con la orilla al 50 % y `sombra_orilla` 0,4: 7 × 0,8 = 5,6 mm por día natural (34,1 mm por día de juego con 15 días por estación).

### F5. Acuífero (depósito lineal por tramo)

Las fórmulas se definen como:

`D = k_descarga × V` · `V ← V + Σ P − D`

Extracciones de pozos (`agua/obras-hidraulicas`, F3): `V ← V + ΣP − D − mín(X_tramo, máx(0, V + ΣP − D))` en el paso diario; `X_tramo` es la suma de lo servido a los pozos del tramo en orden de identificador.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| V | float | 0–V_max | m³ | calculado | Agua del acuífero de un tramo |
| V_max | float | > 0 | m³ | calculado | `capacidad_acuifero_m3_por_ha` × superficie del tramo en ha |
| Σ P | float | ≥ 0 | m³/día | calculado | Percolación de los sitios del tramo (F3), ya limitada por el hueco: V nunca pasa de V_max |
| k_descarga = `k_descarga_dia` | float | 0,001–0,05 | 1/día natural | data/ | Fracción del acuífero que descarga cada día natural (tasa lenta: el rango vale para el valor natural, no para el aplicado por día de juego) |
| X_tramo | float | ≥ 0 | m³ | calculado | Agua servida a los pozos del tramo en el paso diario (`agua/obras-hidraulicas`, F3) |
| D | float | ≥ 0 | m³/día | calculado | Descarga, repartida en las celdas del tramo que el mapa estático del agua marca como cauce del río o charca inicial (regla 10) |

**Rango de salida:** V de 0 a V_max, sin recortes: la descarga es una fracción de V.
**Tope del hueco y descarga como caudal (P-6, ADR-0013 D6; 2026-12-01).** V nunca pasa de V_max y no se pierde agua: el tope de la percolación es un factor por tramo del inicio del día (ver F3) y el exceso de ΣP sobre el hueco sale ese mismo día como descarga. La descarga D del día se vierte en las celdas de cauce del tramo como un aporte igual en cada paso del día siguiente (0,1 L enteros, resto por tramo), no de golpe.
**Durante el asentamiento** (regla 16; W2, 2026-11-25): V queda fijo en `nivel_acuifero_inicial_frac` × V_max. D se calcula con ese V, Σ P se limita al hueco que deja (V_max − V), y ninguna de las dos cambia V.
**Es una tasa:** `dV/dt = Σ P − k_descarga × V` por día natural. En un día de juego se aplican `factor_calendario` días naturales, y cómo (solución exacta del depósito lineal u otra) es del ADR de la regla 17: el paso explícito k × `factor_calendario` se aparta de la referencia un 3 % con los valores por defecto (0,0609 frente a 1 − e^−0,0609 = 0,0591) y un 25 % con k = 0,05 y 10 días por estación, por encima de `tolerancia_balance_frac`.
**Extremos:**
- Con k_descarga = 0, el acuífero nunca devuelve agua y el bucle del pilar 1 muere. Por eso el mínimo es mayor que 0.
- Con valores altos, devuelve el agua enseguida y no sirve de reserva para el verano.

**Ejemplo:** con k = 0,01, un tramo con 100.000 m³ (lleno, con 500 m³/ha, si mide 200 ha: 500 m de cauce por 4 km de valle; uno de 50 ha guarda como mucho 25.000 m³ y aporta la cuarta parte) aporta 1.000 m³ por día natural (0,012 m³/s) a su cauce, el 39 % del caudal de verano de un año normal (2.592 m³ por día natural). La relación es la misma con cualquier `dias_por_estacion`, porque río y acuífero son tasas lentas. Sumados todos los tramos, el acuífero sostiene el arroyo en verano o deja que se corte según lo lleno que esté (calibración en CA-10).

### F6. Crecida ordinaria: nivel por celda y contrato F3 con generación

El nivel de crecida ordinaria de cada celda del mapa estático del agua es la cota de la superficie del agua en esa celda con la crecida ordinaria (regla 3, año normal). Es un dato interno: solo lo usa el contrato con generación (abajo) y nunca se muestra ni se avisa al jugador (regla 14; criterio del usuario, 2026-11-25). Se calcula una sola vez, al terminar el asentamiento: es la superficie que alcanza el agua en régimen estacionario con el Q_entrada de F1 en un día de pico de un año normal (el caudal base de primavera escalado más el aporte extra del pico, regla 3; W1, 2026-11-25) y sin tormentas. Se calcula sobre una copia del valle asentado, con las mismas condiciones que el asentamiento (regla 16: primavera, calendario detenido y acuífero fijo en su nivel inicial); la partida empieza con el agua asentada, no con la de esa copia (corrección de la tercera revisión, confirmada por el usuario W12, 2026-11-25). Cómo se llega al régimen estacionario dentro del tiempo de generación es del ADR. Como el caudal base va escalado y el aporte no, este nivel depende de `dias_por_estacion`. No se actualiza en los picos de la partida ni sigue los cambios de terreno, y no se guarda (decisión del usuario, 2026-11-25: pregunta abierta 14, opción a).

La condición del contrato con generación se define como:

`nivel_crecida_inicio ≤ h_rellano_min`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| nivel_crecida_inicio | float | — | m | calculado | Nivel de crecida ordinaria (calculado al terminar el asentamiento) de la celda del cauce más cercana al punto de inicio |
| h_rellano_min | float | — | m | calculado | Cota del punto más bajo del rellano de inicio (`mundo/generacion-del-mapa`, F3) |

**Rango de salida:** se cumple o no se cumple. Como el rellano está a `altura_terraza_inicio_min_m` o más sobre el fondo del cauce, se cumple si la crecida ordinaria sube menos que ese margen. Si no se cumple, el ajuste es del caudal, del pico o de la geometría del cauce, y lo detectan las pruebas.

### F7. Humedad lateral

La fórmula q (agua que pasa de un sitio a a un vecino b cada día) se define como:

`q = min(agua_a, hueco_b, k_lateral × (H_a − H_b) / 100)`, solo si H_a > H_b

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| H_a, H_b | float | 0–100 | % | calculado | Humedad de cada sitio; un sitio con lámina cuenta como 100 |
| agua_a | float | ≥ 0 | mm | calculado | Lámina de a si la tiene; si no, `max(0, W_a − humedad_seco_max_pct / 100 × W_max_a)`. Se descuenta pareja a pareja: lo que a ya ha cedido a otros vecinos en este paso no vuelve a estar disponible |
| hueco_b | float | ≥ 0 | mm | calculado | W_max − W de b |
| k_lateral = `k_lateral_mm_dia`[sustrato de la capa activa de b] | float | 0–50 | mm/día | data/ | Facilidad con que el agua entra de lado |

**Rango de salida:** de 0 a la menor de las tres. El agua sale de a y entra en b: no se crea. **Por cara (P-5, ADR-0013 D7; 2026-12-01):** cada cara calcula q con el estado del inicio del subpaso y lo limita a **un cuarto** del agua cedible de a y a un cuarto del hueco de b (cuatro vecinos: la suma nunca pasa de lo que hay ni de lo que cabe). Las dos celdas de la cara calculan el mismo entero: balance 0 y resultado independiente del orden. Quien da desde la lámina da 0,1 L enteros. (Sustituye el «pareja a pareja en el orden fijo de celdas» anterior; `agua_a` ya no se descuenta pareja a pareja.) Es una tasa lenta: con `factor_calendario`, un paso explícito puede oscilar en grava y arena (k × 6,09 ≈ 61 mm frente a una W_max de 40), y cómo se evita es del ADR de la regla 17. No se calcula a través de muros, paredes de roca ni escalones verticales (regla 15). Los vecinos y el orden son los de la rejilla (→ ADR).
**Calibración:** con los valores por defecto, junto a un agua permanente, sin lluvia y tras 30 días naturales, el suelo supera `humedad_seco_max_pct` hasta `alcance_humedad_lateral_m` y no a tres veces esa distancia (CA-11).

## Casos límite

- **Si un año seco sigue a otro:** puede pasar, pero nunca hay más de `max_anios_secos_seguidos` seguidos. Si el sorteo da uno más, ese año es normal (elección del usuario, 2026-11-21) y su sorteo se consume igualmente, para que la secuencia posterior no cambie. El sorteo es de `mundo/clima` (su F1); hidrología aplica el tipo que recibe. En un año seco baja también la lluvia de todas las estaciones (× `factor_lluvia_anio_seco`, regla 4), así que el verano seco llega con menos agua en el suelo y en el acuífero.
- **Si el borde da 0 y el acuífero está vacío:** el cauce se corta y las celdas de las depresiones pierden su lámina por evaporación hasta quedar secas. Hidrología no avisa de ello: el tramo cortado es un estado del cauce, que no se avisa nunca (decisión del usuario, 2026-11-26), y una depresión que se queda sin agua no es un suceso, solo celdas que pasan a Húmedo o Seco (regla 6). La colonia puede quedarse sin agua y extinguirse (D4); lo que les pasa a los colonos (y su aviso, si lo hay) es de `colonos/necesidades` e `interfaz/avisos`.
- **Si el cauce pierde agua por su lecho:** la grava del cauce percola al acuífero de su tramo (F3), así que en verano el arroyo puede cortarse aguas abajo aunque entre agua por el borde, si el acuífero no lo sostiene (decisión del usuario, 2026-11-23). Lo que se pierde no desaparece: vuelve al cauce desde el acuífero.
- **Si se pide más agua de la que hay:** se entrega la que hay. El sistema que la pidió recibe menos y decide qué hacer.
- **Si un sistema aporta más agua de la que retiró y no ha devuelto:** se aporta solo ese saldo; el agua nunca se crea (regla 12). Un aporte al suelo lleno pasa entero a la lámina.
- **Si un sistema devuelve agua que retiró otro:** su saldo es 0 y no aporta nada; el saldo del que la retiró no cambia. Por eso riego y colonos devuelven el agua con el mismo sistema que la retiró (regla 12; W11).
- **Si un muro, una pared de roca o un relleno cierra una celda de entrada del río:** el caudal entra igual, sobre la superficie de la celda, y sigue la gravedad (regla 2; W9 b); si la obra cierra también el paso aguas abajo, el agua se embalsa hasta desbordar por el punto más bajo.
- **Si un molino está en un tramo seco:** lee caudal 0; nunca retira agua (regla 12).
- **Si varias extracciones piden a la vez al mismo sitio y no hay para todas:** cada una recibe la misma fracción de lo que pidió (elección del usuario, 2026-11-21). Si no hay agua o nadie pide nada, cada una recibe 0. El reparto es determinista: no depende del orden de llegada (→ ADR: orden estable y cantidades discretas).
- **Si la terraformación crea una depresión sin salida:** sus celdas guardan la lluvia y la escorrentía que les llegan y se ven con agua cuando su lámina pasa del umbral, por las mismas reglas (regla 6). No nace ningún objeto "charca".
- **Si un dique o un terraplén corta el cauce entero:** el agua sube aguas arriba hasta desbordar por el punto más bajo, y lo que cubre por encima de la orilla queda inundado (regla 14).
- **Si hay un acopio o un montón suelto en una celda, también con agua encima:** no cambian el agua. Son almacenes, no terreno (`mundo/terraformacion`, regla 5; `produccion/recursos-y-materiales`, regla 9): no desplazan lámina, no frenan el flujo ni cambian la infiltración, y en el MVP el agua tampoco los mueve ni los cambia. Hidrología solo publica la lámina de su celda, con la que su dueño decide si están con agua (propagación de recursos-rev, 2026-11-26).
- **Si se rellena bajo agua o se levanta un muro en celdas con agua:** el agua desplazada sube la lámina de las celdas con agua conectadas; nunca se pierde (regla 15).
- **Si el acuífero de un tramo está lleno y sigue llegando agua:** deja de admitir percolación; el suelo se satura y el agua sigue por la superficie hacia el cauce.
- **Si una crecida extraordinaria llega al campamento:** está permitido. La garantía de generación solo cubre la crecida ordinaria (F6).
- **Si la superficie del agua llega al tablero de una pasarela:** hidrología no marca el tablero: publica la cota del agua bajo él, y el estado del tablero es el Cortado de `logistica/caminos` (regla 15; W6); los daños son de construcción.
- **Si se corta suelo húmedo:** su agua llena primero el hueco de la nueva capa activa y solo el exceso pasa a la lámina; nunca se pierde (regla 15; W8).
- **Si un sitio queda entre dos lazos de un meandro:** su orilla es la más alta de los puntos del cauce cercanos, la del lazo de aguas arriba si cae dentro de `tolerancia_orilla_m` (regla 14; W7).
- **Si el asentamiento no se estabiliza:** se corta al llegar a `dias_max_asentamiento` y la partida empieza con el agua como esté. Como la generación, nunca falla.
- **Si no hay nada de agua superficial durante el asentamiento:** el umbral relativo no sirve; manda `umbral_asentamiento_min_m3`.
- **Si durante el asentamiento el suelo percola más de lo que cabe en el acuífero:** el acuífero solo admite el hueco que deja su nivel inicial fijo, y el resto se queda en el suelo, como con un acuífero lleno (regla 16; F5).
- **Si una evaporación diaria grande vacía la lámina visible de un tramo:** el estado de hoy no la ve, porque se evalúa con la foto del último paso; cuenta en la foto de mañana si el agua superficial no ha repuesto la lámina antes (W4; pregunta abierta 6).
- **Si la humedad llega a 0:** E_suelo = 0 y el sitio se queda seco hasta que le llegue agua.
- **Si una lámina queda justo en el umbral visible:** el estado se evalúa una vez al día, así que no parpadea entre pasos. La lámina dibujada sí puede aparecer y desaparecer entre pasos, porque sigue cada paso (Requisitos visuales); al cerrar el día coincide con el estado. Terraformación usa su propia histéresis para "bajo agua" (su regla 14).
- **Si la partida está en pausa o va a otra velocidad:** en pausa no avanza nada. Con la misma semilla y las mismas órdenes en los mismos pasos, la velocidad no cambia el resultado en el mismo equipo; cómo se garantiza es del ADR.
- **Si un mod cambia los parámetros:** el agua cambia, y el guardado registra el mod (CLAUDE.md).

## Dependencias

**Hidrología depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (aprobada) | Fuerte | Terreno, columna de estratos, mapa estático del agua (con puntos de entrada y salida), punto de inicio y rellano (F6: el nivel de crecida ordinaria, calculado al terminar el asentamiento, garantiza el rellano de inicio); celdas de la charca inicial (regla 10) | — |
| mundo/clima (borrador) | Fuerte | Tipo de año en curso (su regla 3, F1); la tormenta del día y su lámina (su regla 4, F2); ET0 de la estación (su regla 5); en el asentamiento, la ET0 de primavera sin tormentas (su regla 16) | — |
| partida/tiempo (aprobado, 2026-11-25) | Fuerte | Fecha, estación, cambio de día, calendario detenido durante el asentamiento, `dias_por_estacion` (15; mínimo 10), `factor_calendario`, las clases de procesos (regla 4: hidrología usa el reloj del día, las tasas lentas y los eventos; la cuarta, la muestra por día de juego, es del tiempo del día de clima) y las fases del paso (regla 12) | — (contrato aprobado; de él dependen las preguntas abiertas 2 (el valor del pico), 4 y 6 de esta especificación; la 1 y la 3 se cerraron el 2026-11-25) |
| mundo/suelo (borrador) | Fuerte | `k_infiltracion_mm_dia`, `retencion_mm_por_m`, `k_percolacion_mm_dia`, `k_lateral_mm_dia` y `humedad_campo_pct` por sustrato, todas de suelo (decisión del usuario, 2026-11-27; suelo adopta los valores de aquí). La materia orgánica no las cambia en el MVP | — (los valores de `data/` son los de Parámetros) |
| ecologia/vegetacion (borrador) | Débil | Cobertura, T_plantas, `mejora_veg`, `sombra_veg` y `sombra_orilla` (de vegetación desde 2026-11-27, con los mismos valores). La cobertura que se lee es la que publica vegetación, con los cultivos según su fase y sumados en un solo T_plantas; vale 0 en los sitios con agua visible y es la misma que usa `mundo/clima` (su regla 11). `cobertura_orilla` la define hidrología (F4) | Provisional hasta que vegetación se implemente: coeficientes fijos en `data/`, con la cobertura de las plantas iniciales |
| interfaz/ciclo-de-luz (borrador) | Débil | Garantía de noche (su regla 10): el agua se distingue del terreno de noche y con la luz fija, y el agua turbia de Inundado se distingue de noche del agua normal; que la lámina refleje el cielo es aspecto, no la garantía. La luz ambiente y el cielo que refleja la lámina son suyos (propagación de luz-rev, 2026-11-26) | — |
| mundo/terraformacion (aprobada), agua/obras-hidraulicas | Débil | Cambios de terreno y de columna, muros y paredes (comandos); clave canónica de un mismo paso. Los pozos (extracción del acuífero) se especificarán en `agua/obras-hidraulicas` (regla 12; W9 a) | Para validar, los cambios se aplican directamente (ciclo 7 del mapa de sistemas); sin pozos |
| logistica/caminos (aprobada) | Débil | `factor_infiltracion_camino` por sitio (F2); pasarelas | — |

**Dependen de hidrología:** mundo/generacion-del-mapa (asentamiento y nivel de crecida ordinaria, el único lector de ese nivel, que solo existe al terminar el asentamiento), mundo/clima (débil, para el microclima: el estado Con agua o Inundado del día, que es su «agua visible», y la humedad del suelo, cerrados en la fase 3), mundo/suelo, ecologia/vegetacion, agricultura/cultivos, agua/riego, agua/obras-hidraulicas, mundo/terraformacion, logistica/caminos, produccion/recursos-y-materiales (débil: lámina por celda para los montones sueltos), colonos/necesidades, energia/mecanica, construccion/edificios y construccion/obras (inundación), interfaz/capas-de-informacion e interfaz/avisos. Generación, terraformación, caminos, clima y recursos y materiales ya nombran a hidrología en sus dependencias; los demás tendrán que hacerlo cuando tengan especificación. `agua/riego` y `colonos/necesidades` declararán además que devuelven el agua con el mismo sistema que la retiró (regla 12; W11).

## Parámetros (van a data/)

Propuestas para un mediterráneo semiárido de unos 300 mm de lluvia al año, calibradas para estaciones de 90 días, donde un día de juego es casi un día natural. Con los 15 días por estación de `partida/tiempo`, las tasas lentas se aplican por día natural × `factor_calendario` y los eventos, por día de juego (regla 17), así que no hace falta reescribirlos por día de juego. Aun así, se calibraron con un cubo diario explícito y se recalibran frente a la referencia convergida tras el spike R-04 (regla 17); el valor del pico, un aporte extra sobre el caudal base escalado (W1, 2026-11-25), está por calibrar (pregunta abierta 2). Se revisan tras el spike R-04 y con las especificaciones de clima, suelo y vegetación.

La validación de datos al arrancar comprueba el rango de cada parámetro, que las cuatro estaciones y los cinco sustratos tengan valor en cada tabla, y estas restricciones: `factor_anio_seco` < 1 < `factor_anio_humedo`; algún `caudal_entrada_m3s` > 0; `dias_pico_crecida` ≤ `dias_por_estacion` − 1 (el pico no empieza el día 1, regla 3); `tormentas_por_estacion` (de `mundo/clima`, que también la comprueba) ≤ `dias_por_estacion` / 2 (decisión del usuario, 2026-11-24: con las propuestas, hasta 7 tormentas, exige `dias_por_estacion` ≥ 14); `dias_estables_asentamiento` < `dias_max_asentamiento`; `histeresis_inundacion_m` < `margen_inundacion_m`; `pendiente_cauce_min` (`mundo/generacion-del-mapa`) × `tolerancia_orilla_m` < `margen_inundacion_m` − `histeresis_inundacion_m`, para que la orilla de un punto aguas arriba nunca impida marcar una inundación real (decisión del usuario, 2026-11-25); y `retencion_mm_por_m` × `espesor_capa_m` ≥ 5 mm en todos los sustratos. Un valor fuera de rango se rechaza, no se recorta, con un mensaje que nombra el parámetro.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `caudal_entrada_m3s` (primavera / verano / otoño / invierno) | 0,3 / 0,03 / 0,1 / 0,15 | 0–2 | Deja de ser un "caudal mínimo"; crecidas sobre el campamento (F6) | No se ve arroyo | F1, F6 |
| `factor_anio_seco` | 0,5 | 0,2–0,9 | Los años secos no se notan | Primaveras secas encadenadas | F1 |
| `factor_anio_humedo` | 1,6 | 1,1–2,5 | Crecidas extraordinarias muy dañinas | Sin años de alivio | F1, regla 3 |
| `factor_pico_crecida` (aporte extra en veces el caudal natural de primavera, con el factor del año; cifras reales, sin escalar; valor provisional hasta el spike R-04, pregunta 2) | 4 | 1–10 | El pico inunda la llanura cada año (F6) | Sin crecidas | Regla 3, F1, F6 |
| `dias_pico_crecida` (días de juego, sin escalar) | 3 | 1–14 (y ≤ `dias_por_estacion` − 1) | La crecida dura media primavera | Pico que no llega a extenderse | Regla 3 |
| `k_infiltracion_mm_dia` (grava / arena / limo / arcilla / roca) | 500 / 300 / 50 / 10 / 1 | 1–1000 | Nada escurre | Todo escurre | F2 (de suelo) |
| `retencion_mm_por_m` (grava / arena / limo / arcilla / roca) | 40 / 60 / 180 / 200 / 5 | 5–300 | La humedad no baja nunca | Se seca en un día | F3 (de suelo) |
| `k_percolacion_mm_dia` (grava / arena / limo / arcilla / roca) | 20 / 15 / 5 / 1 / 0,5 | 0,1–200 | El cauce se pierde por su lecho; el suelo no guarda agua | El acuífero no se recarga | F3, regla 8 (de suelo) |
| `humedad_campo_pct` (grava / arena / limo / arcilla / roca; por sustrato desde 2026-11-27) | 50 / 50 / 50 / 50 / 50 | 20–90 | Casi nunca percola | Percola hasta secarse | F3 (de suelo; con 50 en todos, el comportamiento no cambia) |
| `k_lateral_mm_dia` (grava / arena / limo / arcilla / roca) | 10 / 10 / 10 / 5 / 0 | 0–50 | El riego deja de hacer falta | Solo el borde del agua se humedece | F7 (de suelo; calibrar con CA-11) |
| `alcance_humedad_lateral_m` (objetivo de calibración) | 2 | 1–10 | — | — | F7, CA-11 (B: water H-13) |
| `mejora_veg` (dueño: vegetación desde 2026-11-27, mismo valor; aquí solo se enlaza) | 0,5 | 0–1 | La vegetación es una solución mágica | Plantar no cambia el agua (rompe el pilar 1) | F2 |
| `sombra_veg`, `sombra_orilla` (dueño: vegetación desde 2026-11-27, mismo valor; aquí solo se enlaza) | 0,4 | 0–0,8 | Anula la evaporación (D34) | Plantar en la orilla no ayuda | F3, F4 |
| `radio_orilla_m` (parámetro nuevo; 4 m provisional por calibrar con R-04 y CA-13, pregunta 16 cerrada) | 4 | 1–20 | La orilla promedia vegetación lejana y la sombra de la orilla deja de depender de lo plantado junto al agua | Solo cuenta la celda vecina: casi nunca hay cobertura en la orilla | F4 (`cobertura_orilla`) |
| `f_transpiracion_max` | 0,8 | 0–0,95 | La vegetación casi no ahorra agua | Las plantas no pueden beber | F3 (garantía del pilar 1) |
| `profundidad_visible_min_m` | 0,05 | 0,01–0,2 | Charcas reales invisibles | Charcos por todas partes | Regla 6, estados, terraformación |
| `humedad_seco_max_pct` | 15 | 5–30 | Casi todo "seco" | Casi nada "seco" | Estados (B: world-generation, "Erial: humedad < 15"), F7 |
| `margen_inundacion_m` | 0,2 | 0,05–1 | Crecidas que no cuentan como inundación | Cualquier agua junto al cauce es inundación | Regla 14 |
| `histeresis_inundacion_m` | 0,05 | 0–0,5 | El estado tarda en irse | Parpadea | Regla 14 |
| `tolerancia_orilla_m` (cuánto más lejos que el más cercano puede estar un punto del cauce para contar como cercano) | 60 (la mitad de `ancho_lecho_seco_m` de generación) | 0–300 | La orilla sale de tramos lejanos, aguas arriba, y una crecida real no cuenta como inundación | Vuelve el fallo entre dos lazos de un meandro | Regla 14 (W7) |
| `longitud_corte_min_m` (a lo largo de la línea central del cauce) | 20 | 5–200 | Cortes reales sin aviso | Avisos por una barra seca | Estados (W9 c) |
| `longitud_zona_acuifero_m` | 500 | 200–2000 | Plantar aguas abajo no cambia el caudal local | Acuíferos diminutos y erráticos | Regla 10; tramos del cauce (estados, W9 c) |
| `capacidad_acuifero_m3_por_ha` | 500 | 100–5000 | El arroyo no se corta nunca | El acuífero no amortigua | F5 |
| `k_descarga_dia` | 0,01 | 0,001–0,05 | Sin reserva para el verano | Recarga que nunca vuelve | F5 |
| `nivel_acuifero_inicial_frac` (fracción de V_max) | 0,3 | 0–1 | El primer verano es demasiado fácil | Sin reserva al empezar | Regla 16, CA-10 |
| `humedad_suelo_inicial_pct` | 10 | 0–60 | El erial empieza húmedo (D10) | — | Regla 16 |
| `umbral_asentamiento_frac_dia` (por día de juego, sin escalar) | 0,01 | 0,001–0,05 | Agua sin asentar al empezar | Asentamiento lento | Regla 16 |
| `umbral_asentamiento_min_m3` (por día de juego) | 1 | 0,01–100 | — | Nunca se estabiliza sin agua | Regla 16 |
| `dias_estables_asentamiento` (días de juego, sin escalar) | 5 | 1–30 | Asentamiento lento | Falsas estabilidades | Regla 16 |
| `dias_max_asentamiento` (días de juego, sin escalar) | 365 | 30–1000 | Generación lenta (objetivo de 60 s, → ADR) | Agua sin asentar | Regla 16, generación |
| `dias_franja_barro` (días de juego, sin escalar; W10) | 10 | 1–60 | Barro que no se va | La franja no se ve | Requisitos visuales |
| `dias_por_estacion` | Se define en `partida/tiempo` (15); aquí no se duplica | 10–90 | Lo fija tiempo | Lo fija tiempo | Las restricciones de validación de arriba; reglas 3 y 4 |

**Parámetros de `mundo/clima` que se enlazan y no se duplican** (propagación del 2026-11-26; pasan a clima con los mismos valores): `prob_anio_seco`, `prob_anio_humedo` y `max_anios_secos_seguidos` (tipo de año, clima F1); `lluvia_mm_estacion`, `tormentas_por_estacion`, `variacion_tormenta`, `factor_lluvia_anio_seco` (0,6) y `factor_lluvia_anio_humedo` (1,4) (tormentas y lluvia de la estación, clima F2), y `et0_mm_dia` (clima, regla 5; aquí, en F3 y F4, como tasa lenta). Sus rangos y su validación son de clima; `tormentas_por_estacion` ≤ `dias_por_estacion` / 2 se comprueba también aquí.

## Requisitos visuales y sonoros

- **Lo que se dibuja lee siempre el estado real** (B: water, "Concepto central", principio 2).
  - El ancho y la profundidad aparentes del cauce siguen el caudal.
  - Un río que pierde caudal se estrecha y deja el lecho a la vista (B: water, "Ríos").
- **Cada estado se lee sin depender solo del color** (la señal la fija el art-director; la hace el godot-shaders-specialist):

  | Estado | Señal de color | Señal sin color |
  |---|---|---|
  | Seco | claro | superficie mate; la arcilla, con grietas |
  | Húmedo | más oscuro, en gradiente según H | brillo leve; sin grietas |
  | Con agua | — | lámina con reflejo; el flujo mueve su superficie |
  | Inundado | más turbia | lámina sobre suelo que no es cauce, con la vegetación y los objetos asomando |
  | Franja de barro | oscura | brillo húmedo en las celdas que perdieron la lámina hace `dias_franja_barro` días de juego o menos (W10) |
  | Tramo cortado | — | lecho a la vista entre dos tramos con agua; el punto de corte se distingue |

- **De noche** (`interfaz/ciclo-de-luz`, regla 10; propagación de luz-rev, 2026-11-26). El agua se distingue del terreno de noche y con la luz fija, y el agua turbia de Inundado se distingue de noche del agua normal (es un estado crítico que es el propio mundo). El reflejo del cielo en la lámina es aspecto, no la garantía: de noche el cielo es oscuro, así que la lectura no puede depender solo del reflejo. Se comprueba con captura (tomas G y H de CA-27).
- **Borde del agua:** la lámina aparece al alcanzar `profundidad_visible_min_m` y se funde en el borde, sin un corte duro.
- **Lámina por paso, señales por día** (decisión del usuario W4, 2026-11-25). La lámina se dibuja paso a paso, con la profundidad de cada paso y el mismo umbral `profundidad_visible_min_m` que los estados. Las señales de estado (franja de barro, grietas, Inundado, tramo cortado y su punto de corte) se dibujan con el último estado diario. Así lo que se ve no contradice el estado diario: el estado se evalúa con la foto del último paso del día, que es la misma lámina que se dibuja en ese paso, de modo que al cerrar cada día una celda muestra lámina si y solo si su estado es Con agua o Inundado.
- **Flujo:** su dirección y velocidad se leen en la superficie del agua (técnica de flow map, R-04). El agua quieta se ve quieta.
- **Agua frente a obras:** no se dibuja agua dentro de un muro ni de una pared de roca; el agua que cae por un escalón vertical se ve caer; bajo una pasarela el agua pasa por debajo del tablero.
- **Lo que necesita la vista:** en cada sitio, profundidad, velocidad del flujo, humedad, estado y días sin lámina; por tramo del cauce, si está cortado y sus puntos de corte; por tramo del acuífero, su nivel. El agua se dibuja suavemente entre pasos (la interpolación es de presentación, → ADR).
- **Presupuesto de render del agua:** → ADR (R-04, R-06).
- **Sonido:** el arroyo suena cerca del cauce, con un volumen que sigue el caudal, y la crecida suena más. Cuando el cauce se corta, el silencio es la señal. Lo especifica el sound-designer.

## Requisitos de interfaz

- **Capa hídrica** (de `interfaz/capas-de-informacion`; B: water, "Overlay hídrico"): humedad del suelo, profundidad, dirección del flujo, estado y nivel del acuífero por tramo. Cadencia que hidrología declara (capas, regla 13): la vista **Acuífero** es `diaria` (V cambia en el paso diario, F5); Profundidad y Flujo son de `paso`; Estado y Humedad, `diaria` (el estado se evalúa una vez al día). [PREGUNTA: aplicada la recomendada — cadencias deducidas de la propia especificación] Sustituye a las "zonas de captación de cada manantial", que dejan de existir con D37. No depende solo del color: al pasar el cursor se ven los valores.
- **Consulta de un sitio:** humedad, agua, sustrato de la capa activa y estado.
- **Avisos** (de `interfaz/avisos`): solo del estado actual, nunca de lo que podría pasar (criterio del usuario, 2026-11-25). El único aviso del agua de hidrología es la inundación (sitios que pasan a Inundado), como mucho una vez por estación. Es crítica solo si cubre algo de la colonia (un camino, una obra, un acopio o un colono); si solo cubre terreno, es informativa. Una inundación ya avisada esa estación que pasa de cubrir solo terreno a cubrir algo de la colonia escala a crítica, una sola vez por inundación y estación (`interfaz/avisos`, reglas 6 y 13; decisiones del usuario, 2026-11-26). **El tramo del cauce cortado no se avisa nunca** (decisión del usuario, 2026-11-26): un cauce no es una entidad, es orografía más agua, y cortarlo para una presa o al acumularse el agua es normal; el tramo cortado sigue siendo un estado del cauce que se ve en el mundo y en la capa hídrica. No hay avisos de crecida, de dique ni de nivel de crecida: el jugador descubre cuánto crece el río cuando lo ve. Tampoco hay avisos de una masa de agua como objeto ("charca a punto de secarse", "charca que se ha secado", "lago desbordado"): el agua no es una entidad (regla 6; decisión del usuario, 2026-11-25), y el jugador lo lee en el mundo y en la capa hídrica.

📌 Interfaz: el ux-designer debe especificar la capa hídrica y los avisos en `docs/10-sistemas/interfaz/` antes de las historias.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| mundo/generacion-del-mapa (borrador) | Terreno, columna de estratos, mapa estático del agua y puntos de entrada y salida (reglas 6 y 7); profundidad del cauce (regla 2); línea central del cauce (secciones del corte, W9 c); `ancho_lecho_seco_m` (valor propuesto de `tolerancia_orilla_m`, W7); rellano y `altura_terraza_inicio_min_m` (F3) | Reglas 2, 7, 10, 13, 14 y 16; estados; F6 |
| mundo/terraformacion (borrador) | `espesor_capa_m` y columna de estratos (regla 6); clave canónica de un mismo paso (regla 16); bajo agua y su histéresis (regla 14); muros y paredes | Reglas 7 y 15 |
| logistica/caminos (aprobada) | `factor_infiltracion_camino` y sus excepciones (regla 10); pasarelas y su estado Cortado, dueño del estado del tablero (regla 9) | F2, regla 15 |
| mundo/clima (borrador) | Tipo de año (regla 3, F1); tormentas y lluvia de la estación con el factor del año (regla 4, F2); ET0 (regla 5); asentamiento (regla 16); fase 5 (regla 15) | Reglas 2, 4 y 16; F0, F1 y F4 |
| partida/tiempo (aprobado) | Estaciones, día de juego, calendario detenido, primer día parcial (regla 3), `factor_calendario` (F2), las clases de procesos y el invariante (regla 4) y las fases del paso con la fecha del anuncio (regla 12) | Reglas 2, 3, 4, 16 y 17; F0, F1, F2, F3, F5 y F7 |
| mundo/suelo (borrador) | Infiltración, retención, percolación, humedad lateral y capacidad de campo por sustrato (de suelo) | F2, F3, F7 |
| ecologia/vegetacion (borrador) | Cobertura (con los cultivos según su fase; 0 con agua visible), mejora de la infiltración, sombra y consumo (T_plantas con los cultivos sumados); orden de la fase 3: hidrología → suelo → vegetación → cultivos (`partida/tiempo`) | F2, F3, F4 |
| interfaz/ciclo-de-luz (borrador) | Regla 10 (legibilidad de noche: agua frente a terreno, Inundado frente a agua normal; el reflejo es aspecto) | Requisitos visuales («De noche») |

## Pendiente de arquitectura (→ ADR)

- **Humedad y acuífero (dirección del usuario, 2026-11-29):** la opción más optimizada, previsiblemente en GPU junto al agua (ADR futuro; ADR-0001).

Del spike R-04 (junto con R-01 y R-06):
- **Simulación del agua superficial:**
  - método del agua superficial y orden fijo de celdas;
  - estrategia por niveles de detalle (red 1D en todo el mapa y 2D local) o una sola rejilla;
  - resolución del agua frente a la del terreno, y área de celda para las conversiones;
  - reloj hidrológico;
  - CPU o GPU, con referencia en CPU para los tests y /soak-test;
  - activación dispersa por zonas, coherente con lo que leen otros sistemas;
  - canales finos por debajo de la celda, junto con `agua/obras-hidraulicas`;
  - hipótesis a medir: capacidad del cauce frente al pico, pérdida del cauce por su lecho y calibración del acuífero (CA-10);
  - recalibración de los parámetros de hidrología con el factor de lluvia del año (`factor_lluvia_anio_seco` y `factor_lluvia_anio_humedo` de `mundo/clima`, su F2): la calibración se hizo con la lluvia fija de la estación (propagación de clima-rev, 2026-11-26).
- **Publicación del estado:**
  - orden de las fases del paso (comandos, extracciones, aportes, agua, instantánea; `partida/tiempo`, regla 12) y lectura de la instantánea anterior por el desplazamiento de colonos;
  - conservar la foto del último paso del día hasta que el paso diario evalúe con ella los estados (W4);
  - cadencia y forma de lo que lee caminos (bandas de transitabilidad con histéresis, lista de sitios que cambian) para no invalidar rutas en masa;
  - contrato con la vista: resolución, versión por trozo, interpolación entre pasos, pausa y velocidades altas;
  - lectura de valores para la capa hídrica y la consulta.
- **Determinismo:** suma de extracciones y aportes en orden estable y con cantidades discretas, y el saldo de agua retirada por sistema (regla 12), que va en el guardado; flujo de números aleatorios propio de hidrología; mismo resultado a cualquier velocidad de juego.
- **Tasas de varios días naturales en un paso diario:** cómo se aplican (solución exacta, subpasos u otra) para que el balance de una estación no cambie con `dias_por_estacion` más de `tolerancia_balance_frac` (`partida/tiempo`, regla 4). Afecta a los topes de capacidad de F3 y a la estabilidad de F7. Se decide con el spike R-04 y el ADR de tiempo.
- **Otras decisiones:**
  - guardado del estado del agua (incluidos los días sin lámina; el nivel de crecida no se guarda, regla 14);
  - asentamiento y cálculo del nivel de crecida dentro de los 60 s de generación (objetivo del usuario);
  - presupuesto de coste por tick del agua, la humedad y el acuífero, y nivel de detalle del agua a distancia.

## Preguntas abiertas

1. ~~Reloj de los días del asentamiento~~ (regla 16). Cerrada el 2026-11-25 (decisión del usuario W5): `dias_max_asentamiento`, `dias_estables_asentamiento` y `umbral_asentamiento_frac_dia` se cuentan como días de juego sin escalar; las tasas lentas del asentamiento siguen usando `factor_calendario` (2026-11-24). Aplicado en las reglas 16 y 17 y en Parámetros, y en `pruebas.md` (CA-21a a CA-21c y CA-21f).
2. **[PREGUNTA] Valor del pico de crecida** (reglas 2 y 3; F1 y F6; `mundo/generacion-del-mapa`, F3). ~~Significado~~ cerrado el 2026-11-25 (decisión del usuario W1): el pico es un aporte extra de `factor_pico_crecida` × el caudal natural de primavera, en cifras reales y sin `factor_calendario`, que se suma al caudal base escalado; lleva `factor_anio_humedo` en un año húmedo y `factor_anio_seco` en uno seco. Aplicado en la regla 3, F1 y F6, y en `pruebas.md` (CA-05a a CA-05c y CA-18a). Queda el número, que da el spike R-04: con los valores propuestos (4 y 3 días) el río sube durante el pico a 1,66 veces el caudal base con 15 días por estación, a 1,44 con 10 y a unas 5 con 90; si se quiere más carácter, se recalibran `factor_pico_crecida` o `dias_pico_crecida`. Con el número fijado hay que volver a comprobar la crecida ordinaria (F6) y el rellano de inicio (CA-18c) con 10, 15 y 90 días por estación.
3. ~~Reloj de `dias_franja_barro`~~ (Requisitos visuales). Cerrada el 2026-11-25 (decisión del usuario W10): la franja de barro se cuenta en días de juego sin escalar. Aplicado en la regla 17, Estados y transiciones, Parámetros y Requisitos visuales, y en `pruebas.md` (CA-20d y CA-20e). La pregunta de caminos sobre `decaimiento_uso_dia` y `dias_secado_barro`, aplazada hasta esta, la cerró `logistica/caminos` con el mismo reloj (días de juego sin escalar; su F4).
4. **[PREGUNTA] Piso absoluto del invariante** (regla 17; `partida/tiempo`, regla 4 y CA-40). El invariante por proceso compara con `tolerancia_balance_frac` × máx(|total de referencia|, piso absoluto): un 2 % relativo no vale para totales casi nulos, como la percolación de verano. Hay que fijar el piso de cada magnitud (evaporación, percolación, descarga del acuífero, humedad lateral) en mm por celda, o en m³ por tramo del acuífero. El CA-40 de tiempo usa 5 mm con un doble de grava (un piso de 1 mm casi no actuaba). Se decide con el spike R-04, que mide también cuánto cambia el valle entero con `dias_por_estacion`. **Actualización (P-7, ADR-0013; 2026-12-01):** piso de 5 mm por celda y estación (el usado en SP-7 y SP-7b) y CA-28 con n = 4; sigue abierto para totales por tramo del acuífero.
5. **[PREGUNTA] Garantía de lectura del hilo de agua a distancia** (`mundo/generacion-del-mapa`, decisión del usuario P6, 2026-11-25; parámetro `distancia_lectura_hilo_m`, 800 m). Generación pasa esa garantía a hidrología y render y entrega la línea central del cauce. Esta especificación no la recoge todavía: falta el requisito (qué hilo debe verse hasta qué distancia, con qué agua) y su criterio en `pruebas.md`. Pendiente de la decisión de render (R-04, R-06).
6. **[PREGUNTA] Clase de la lámina permanente y evaporación libre** (reglas 11 y 17; F0, F2 y F4). La regla 17 asigna `k_infiltracion_mm_dia` a la lámina de la tormenta (evento), pero F0 infiltra cada día toda la lámina: charcas, cauce y residuo de días anteriores. No dice a qué clase pertenece la pérdida de una lámina permanente por su lecho (con limo, 50 mm/día sin escalar dependería de `dias_por_estacion`). Propuesta del world-builder: tasa lenta para la lámina permanente y evento solo para la de la tormenta. Además, la evaporación libre de verano (7 mm × `factor_calendario` = 42,6 mm por paso con 15 días, 64 mm con 10) iguala o supera la lámina visible de un arroyo de verano (`profundidad_visible_min_m` = 50 mm). Desde la decisión W4 (2026-11-25) los estados se evalúan con la foto del último paso del día, antes de ese golpe, pero el golpe sigue vaciando la lámina, y si el agua superficial no la repone, la foto del día siguiente la ve seca: el estado Cortado y su aviso aún pueden depender de `dias_por_estacion`. Hay que decidir si la evaporación libre va como flujo en el reloj hidrológico y no como golpe diario. Se decide con el spike R-04. **Primera mitad cerrada (P-2, ADR-0013 D4; 2026-12-01):** tasa lenta × k para la lámina que ya hay y evento sobre la lluvia para la tormenta (F2). **Segunda mitad cerrada (P-4, D12):** la evaporación libre se aplica en cada subpaso como tasa lenta; ya no es un golpe diario (con la foto de H y la lámina visible por paso, el estado Cortado ya no depende del golpe).

7. ~~Alineación con la octava revisión de caminos y orilla en los meandros~~ (reglas 14 y 15, F2). Cerrada el 2026-11-25. (c) se aplicó en la segunda revisión como corrección de coherencia; (a) y (d) quedaron sin efecto por el criterio del usuario del 2026-11-25 (sin avisos predictivos; caminos no lee el nivel de crecida). (b), decisión del usuario W6: hidrología publica solo la cota del agua, y el estado del tablero de una pasarela es el Cortado de `logistica/caminos` (su regla 9, con `histeresis_agua_m`); se quita el estado "inundado" propio del tablero. Aplicado en la regla 15, Interacción, Casos límite y Referencias cruzadas, y en `pruebas.md` (CA-18d y CA-19g). Orilla en los meandros, decisión del usuario W7: la orilla de un sitio es la más alta entre los puntos del cauce cercanos (los que no están más lejos que el más cercano más `tolerancia_orilla_m`). Aplicado en la regla 14, Casos límite y Parámetros, y en `pruebas.md` (CA-17d).
8. ~~El acuífero durante el asentamiento~~ (regla 16). Cerrada el 2026-11-25 (decisión del usuario W2, opción a): el acuífero queda fijo en su nivel inicial, descarga y absorbe sin cambiar de nivel, y el asentamiento es una fase que no conserva el agua; la conservación (CA-02) cuenta desde el inicio de la partida. Aplicado en el Resumen, la regla 16, F5 y Casos límite, y en `pruebas.md` (CA-21e).
9. ~~Agua que vuelve al valle: riego, acarreo y molino~~ (regla 12 e Interacción). Cerrada el 2026-11-25 (decisión del usuario W3, opción a): el agua vuelve al valle con un comando de aporte, solo de agua retirada antes; el molino solo lee el caudal y no retira agua. Aplicado en la regla 12, F0, Interacción, Casos límite y Pendiente de arquitectura, y en `pruebas.md` (CA-02a y CA-15d a CA-15h).
10. ~~Cuándo se evalúan los estados y qué se dibuja~~ (reglas 6 y 17, F0 paso 7, Requisitos visuales). Cerrada el 2026-11-25 (decisión del usuario W4: muestreo a, dibujo a): los estados se evalúan con la foto del último paso del día, antes de los cambios del paso diario, y la lámina se dibuja paso a paso con el mismo umbral, con las señales de estado del último estado diario, de modo que lo que se ve no contradiga el estado diario. Aplicado en la regla 17, Estados y transiciones, F0, F6, Casos límite y Requisitos visuales, y en `pruebas.md` (CA-08d, CA-08e, CA-20d y las tomas de CA-27). Lo que el golpe diario aún hace al día siguiente sigue en la pregunta 6.
11. ~~Pico de crecida en un año seco~~ (regla 3, F1). Cerrada el 2026-11-25 (decisión del usuario W1, opción a): el aporte del pico lleva `factor_anio_seco`. Aplicado en la regla 3 y F1, y en `pruebas.md` (CA-05c).
12. ~~Agua del suelo al cortar~~ (regla 15). Cerrada el 2026-11-25 (decisión del usuario W8, opción a): el agua del suelo cortado llena primero la nueva capa activa y solo el exceso pasa a la lámina, igual que con una columna cambiada. Aplicado en la regla 15 y Casos límite, y en `pruebas.md` (CA-19d).
13. ~~Pozos, entrada del río cerrada y "tramo del cauce"~~ (reglas 2, 10 y 12, estados, F0 y F5). Cerrada el 2026-11-25 (decisión del usuario W9). (a) Los pozos se aplazan de forma explícita a `agua/obras-hidraulicas`: el acuífero no atiende extracciones en esta especificación (regla 12, F0 paso 6, F5, Dependencias; `pruebas.md`, CA-14b retirado). (b) Si un muro, una pared de roca o un relleno cierra una celda de entrada, el caudal entra por la superficie de la celda (la coronación del muro) y sigue la gravedad, en línea con la regla 11 de `mundo/terraformacion` (regla 2 y Casos límite; `pruebas.md`, CA-16c). (c) El tramo del cauce es un tramo fijo del cauce, el mismo que el del acuífero, y el corte se mide a lo largo de la línea central con toda la sección sin agua (Estados y transiciones, Parámetros; `pruebas.md`, CA-20a, CA-20b y CA-20f).
14. ~~Actualización del nivel de crecida durante la partida~~ (regla 14, F6, F0 paso 7). Cerrada el 2026-11-25 (decisión del usuario, opción a): el nivel de crecida ordinaria se calcula solo al terminar el asentamiento, para la garantía del rellano de generación, y no se actualiza en cada pico. Aplicado en las reglas 14 y 16, F0 (paso 7), F6 (sin "Después"), Interacción, Dependencias y Pendiente de arquitectura (no se guarda), y en `pruebas.md` (CA-18b retirado; el nivel sale del hash de CA-22a).
15. ~~Saldo del aporte entre sistemas~~ (regla 12). Cerrada el 2026-11-25 (decisión del usuario W11, opción a): saldo por sistema, sin traspaso; las especificaciones de `agua/riego` y `colonos/necesidades` declararán que devuelven el agua al mismo sistema que la retiró. Aplicado en la regla 12, Interacción, Casos límite y Dependencias, y en `pruebas.md` (CA-15f y CA-15i).
16. ~~Valor de `radio_orilla_m`~~ (F4; Parámetros). Cerrada el 2026-11-27 (decisión del usuario, opción a): `radio_orilla_m` = 4 m, provisional, por calibrar con el spike R-04 y CA-13. Confirmado también que `humedad_campo_pct` por sustrato se combina en una capa mixta como suma ponderada por la retención de cada estrato (`W_campo`, `H_campo = 100 × W_campo / W_max`, F3), lo que no cambia nada con 50 en todos los sustratos.
17. **[PREGUNTA] Caudal de primavera frente al cauce** (F1, F6; hallazgo 7 de generación, SP-1b; `mundo/generacion-del-mapa`). El caudal de primavera × k = 1,83 m³/s da un calado estimado de ~0,48 m con la nueva pendiente del valle (0,58 m con la anterior) frente a los 0,5 m del cauce de 3 m de ancho; la crecida ordinaria queda al límite del cauce y puede desbordar en una lámina fina. Decidir: ajustar el caudal (`caudal_entrada_m3s`), la sección (`ancho_cauce_m`, `profundidad_cauce_m`) o aceptar la crecida. Afecta al contrato F6 y a CA-18c; no medido.
18. **[PREGUNTA] Coeficiente de Manning del asentamiento** (F6, regla 16). El coeficiente de rugosidad que usa el cálculo del régimen estacionario del asentamiento y del nivel de crecida (y del calado de la pregunta 17) no está explícito en esta especificación: no está en Parámetros. Decidir si es un parámetro de `data/` de hidrología (con su valor y rango) o un valor técnico del solver (ADR-0001).

Decisiones de la revisión del 2026-11-23: infiltración limitada por el hueco del suelo, percolación continua y tope al consumo de las plantas (H-D1), lluvia en tormentas (H-D2), pico de crecida cada primavera (H-D3), inundación por margen sobre la orilla del cauce (H-D4), acuífero por tramos del valle (H-D5), agua desplazada que sube la lámina conectada (H-D6), humedad lateral que conserva el agua (H-D7) y cauce que puede cortarse por su propia pérdida (H-D8). La duración de las estaciones (15 días) la fijó el prototipo de D18 y es de `partida/tiempo`. Decisión del usuario, 2026-11-24 (revisión de `partida/tiempo`): tres clases de procesos, con el volumen del río como tasa lenta y las tormentas y el pico como eventos en días de juego (regla 17). Segunda revisión del mismo día: el pico es un evento en cifras reales y no un multiplicador del caudal escalado; el asentamiento usa `factor_calendario` desde el primer paso; el paso diario usa la fecha del anuncio; el invariante es por proceso; y `tormentas_por_estacion` no pasa de la mitad de `dias_por_estacion`. Decisiones del usuario tras la segunda revisión (2026-11-25): el pico es un aporte extra con el factor del año, también el seco (W1); el acuífero queda fijo durante un asentamiento que no conserva el agua (W2); el agua vuelve con un comando de aporte y el molino solo lee el caudal (W3); los estados se evalúan con la foto del último paso del día y la lámina se dibuja por paso (W4); y los días del asentamiento son días de juego sin escalar (W5). Decisiones del usuario tras la tercera revisión (2026-11-25): el estado del tablero de una pasarela es el Cortado de caminos y hidrología solo publica la cota del agua (W6); la orilla es la más alta entre los puntos del cauce cercanos (W7); el agua del suelo cortado llena primero la nueva capa activa (W8); los pozos se aplazan a `agua/obras-hidraulicas`, una entrada cerrada recibe el caudal por su superficie y el tramo del cauce es un tramo fijo con el corte medido a lo largo del eje (W9); la franja de barro se cuenta en días de juego (W10); el saldo del aporte es por sistema (W11); y el nivel de crecida se calcula sobre una copia del valle asentado (W12).
