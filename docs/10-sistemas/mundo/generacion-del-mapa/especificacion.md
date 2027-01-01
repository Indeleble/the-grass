---
titulo: Generación del mapa
sistema: mundo/generacion-del-mapa
estado: aprobado
fecha: 2026-12-30
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/agua/hidrologia/
  - docs/10-sistemas/mundo/terraformacion/
  - docs/10-sistemas/logistica/caminos/
  - docs/10-sistemas/interfaz/camara-y-controles/
  - docs/10-sistemas/produccion/recursos-y-materiales/
---

# Generación del mapa

> **Cambio admin 2026-12-30** (decisión del usuario del 2026-12-30: «la comida se estropea» y «el nopal tiene dos caras»; `production/informes/cambios-de-diseno/impacto-2026-12-30-comida-y-nopal.md`). La nopalera de arranque pasa de 974 a 1.200 plantas (regla 8, V23, parámetros). Vale para cuando entren plantas y colonos: el MVP sigue siendo solo hierba. Datos y código, pendientes en `production/epics/comida-y-nopal.md`. Las cifras nuevas son cuentas de papel, sin medir en el juego.

## Resumen

Crea con una semilla el valle de 4 km que cruza un antiguo río casi seco: relieve, columna de estratos, mapa estático del agua, afloramientos de roca, vegetación inicial y un punto de inicio viable y centrado. Nunca falla con datos validados: primero fija el cauce y la zona de juego, genera el relieve alrededor sin tocarlos y lo remata con correcciones deterministas y acotadas. Después entrega el terreno a hidrología, que asienta el agua en el cauce y en la depresión de la charca antes de la primera imagen, y desde ahí el terreno es de terraformación. Generación crea formas del terreno, nunca masas de agua: el agua que hay la pone la simulación de hidrología (criterio del usuario, 2026-11-25: el agua no es una entidad).

> **Referencia rápida** — Capa: `Base` · Prioridad: `MVP (bloque fundacional)` · Depende de: `agua/hidrologia (ciclo 1), ecologia/vegetacion (contrato provisional), partida/inicio-y-fin (débil), mundo/terraformacion y logistica/caminos (parámetros compartidos)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §1: el valle es casi un erial; solo las orillas del antiguo río tienen humedad y algo de vida (D10, D37).
- §4 Terreno y agua: mapa procedural con semilla; los cuerpos de agua emergen de la simulación.
- §5: mapa local único (D1), inicio garantizado (D39), estado inicial (D10, D37) e inicio configurable (D19).
- D38: los biomas no son entidades del mapa.
- Lore 5.1 a 5.3: el Valle de las Aguas Dormidas.
- Requisitos de otras especificaciones: `mundo/terraformacion` (columna de estratos, mapa estático del agua, puntos de entrada y salida del río, pendiente natural frente al talud), `logistica/caminos` (trazado del cauce y de las ramblas, orillas con acceso; desde el 2026-11-25 ya no pide un ancho máximo para la pasarela) y `agua/hidrologia` (terreno, cauce, bordes y punto de inicio).

## Visión general

La generación del mapa crea el valle donde empieza la partida a partir de una semilla. Es un mapa local rectangular, a escala 1:1, de 4 km de lado en el MVP; en la versión completa, el jugador elige entre 4 y 8 km (D1, D19). El mapa cruza un antiguo valle fluvial cuyo río hoy solo lleva un caudal mínimo: entra por un borde, pasa cerca del centro y sale por el opuesto (D37).

El generador deja:
- el relieve: laderas y mesetas en los márgenes, terrazas fluviales, el lecho seco con el cauce actual dentro, meandros abandonados y la llanura aluvial;
- la columna de estratos de cada punto: una capa y un fondo, de roca, grava, arena, limo o arcilla;
- el mapa estático del agua: las celdas de las formas del terreno que recogen el agua (el cauce del río, las ramblas, los meandros abandonados y la depresión de la charca inicial), sin agua;
- los afloramientos de roca, de donde se pica la piedra, cada uno con un volumen finito;
- la vegetación inicial: la de arranque junto al inicio y la charca, una franja escasa de ribera a lo largo del cauce y de la charca, y arbustos dispersos en el resto (en el MVP, ninguna planta individual: regla 8);
- el punto de inicio.

Después entrega el terreno a hidrología, que lo simula hasta que el agua se asienta (el arroyo en el cauce y la charca en su depresión), antes de que el jugador vea la primera imagen. La charca, el arroyo y lo que se encharque después no son objetos del juego: son lo que la simulación del agua hace sobre estas formas.

Es a la vez capa interna y paisaje visible. Es el estado inicial del que parten agua, suelo, vegetación y construcción, y es lo primero que el jugador lee. El jugador solo interviene al elegir la semilla, y el tamaño cuando exista; lo que cambie después lo cambia la terraformación, no el generador. La misma semilla da siempre el mismo valle. Sin este subsistema no hay partida. Sin los rasgos del antiguo río, el jugador perdería su mejor pista para trazar canales: el lecho seco ya está en el punto bajo correcto (B: water, "Lechos secos").

## Fantasía del jugador

El jugador no usa la generación: la lee. Al abrir la partida ve un valle seco y ocre. Por el fondo corre un hilo de agua, dentro de un lecho de grava mucho más ancho que él, flanqueado por terrazas escalonadas y por la curva vacía de algún meandro antiguo. Sin que nadie se lo explique, entiende que aquí hubo un río y que el agua podría volver a ocupar esos huecos (pilar 1; transversal: el estado se ve en el mundo). Junto al cauce, cerca del centro, hay un rellano con algo de verde y una charca al pie: un sitio donde quedarse (lore 4.3). El valle está hecho para que, años después, el jugador compare y vea lo que cambió (lore 5.3).

Momento de referencia: la primera vez que el jugador traza un canal siguiendo el lecho seco y el agua lo recorre sin rodeos, porque el relieve ya estaba ahí.

## Diseño detallado
### Reglas

**El generador nunca falla** (decisión del usuario, 2026-11-21; precisada en la revisión del 2026-11-23): con datos que pasan la validación al arrancar, toda semilla da un valle jugable. Las garantías se cumplen **por construcción, más un remate determinista y acotado**: primero se fijan las piezas que tienen que existir (el esqueleto), después se genera el relieve alrededor sin tocarlas y al final el remate corrige el terreno de fuera de las piezas en un orden fijo. No hay comprobación con reintento, ni error al generar. Lo que los datos no permiten lo rechaza la validación al arrancar (F4).

Se aplican en este orden.

1. **Entrada.** Semilla de texto, tamaño del mapa (`tamano_mapa_m`, 4 km de lado en el MVP) y los datos activos, incluidos los mods. La semilla se normaliza a Unicode NFC y se le quitan los espacios en blanco del principio y del final (elección del usuario, 2026-11-25): cualquier otra diferencia, mayúsculas incluidas, da otra semilla. **Quién normaliza** (decisión del usuario, 2026-12-01, SP-1b): la interfaz (`Game`) normaliza y recorta la cadena **antes** de pasarla a la simulación, que solo recibe bytes UTF-8 ya normalizados (sin normalización dependiente de la plataforma dentro de `Simulation`). La función de recorte y NFC es una sola, en el ensamblado de presentación sin Godot (ADR-0011) que `Game` y SimCli comparten; el guardado lleva el texto normalizado y la reproducibilidad entre equipos se define sobre él (ADR-0009 D7). CA-15a se prueba en la capa de entrada. La generación **no impone longitud máxima** a la semilla: el límite (`semilla_max_caracteres`, 64) es del campo de la pantalla de creación (`partida/inicio-y-fin/pantallas.md`). Con la misma semilla, el mismo tamaño y los mismos datos, el valle es idéntico (CLAUDE.md: simulación determinista).
2. **Esqueleto: el río (D37).** Lo primero que se traza es el cauce. **Eje del valle y cauce** (ADR-0009 D2, aprobado el 2026-12-01): el eje del valle es una curva suave; el cauce hace meandros dentro del lecho seco alrededor de él, y en la curva del inicio coincide con el eje. **Sobre el eje del valle** se miden: la distancia al centro del mapa, la curva del inicio (y su radio), el eje del lecho (el lecho seco expone el eje del valle como su polilínea), `w_inicio` (F4) y las alturas de las terrazas (regla 3). **Sobre el cauce** se miden: la sinuosidad, F2 en cada paso, las orillas llanas, el ancho del cauce y el mapa estático del agua. Donde las viñetas siguientes dicen «eje del cauce» y se trata de una de las primeras medidas, se lee «eje del valle»:
   - entra por un punto de un borde y sale por un punto del borde opuesto, los dos a `distancia_esquina_rio_min_m` o más de las esquinas;
   - su eje pasa a `distancia_cauce_centro_max_m` o menos del centro del mapa (con 0, pasa a menos de media diagonal de celda del punto central, con la tolerancia de la rejilla del ADR). Se mide sobre el eje porque `w_inicio` también se mide desde el eje (F4, V1);
   - **curva del inicio** (decisión del usuario G1, 2026-11-25): el punto del eje del valle más cercano al centro del mapa está en una curva (**«en una curva» = radio de curvatura ≤ `tec_radio_curva_inicio_max_m` = 3000 m en ese vértice**; decisión del usuario, 2026-12-01, ADR-0009 D2), y la orilla exterior de esa curva es la del punto de inicio (regla 3). Allí el borde exterior del lecho seco queda a `ancho_lecho_seco_m` / 2 o menos del eje del cauce. En esa orilla, la llanura aluvial se estrecha hasta 0 y el escarpe de la primera terraza llega al lecho seco (regla 4). Ese escarpe sube `altura_llanura_sobre_cauce_m` + `altura_escalon_terraza_m` − `profundidad_cauce_m` desde el lecho, y su ancho no pasa de `escarpe_lecho` (F4). La curva y su escarpe son piezas;
   - sus primeros y últimos `tramo_recto_borde_rio_m` van rectos y perpendiculares al borde, para que el cauce no vuelva a acercarse al punto de entrada o de salida;
   - su longitud no pasa de `sinuosidad_max` veces la distancia en línea recta entre la entrada y la salida;
   - tiene un ancho constante `ancho_cauce_m` y su fondo queda `profundidad_cauce_m` por debajo del lecho seco que lo rodea;
   - **sección de las orillas** (Cambio admin 2026-12-12, decisión del usuario D5: en un canal profundo las orillas se abren en talud hacia fuera): al borde del cauce hay una pared de una sola celda, de la altura máxima que no pasa de `pendiente_natural_max_grados` (con el margen de redondeo de la rejilla, un valor técnico; unos 0,65 m con 20° y celda de 2 m). Si `profundidad_cauce_m` supera esa altura, el resto se salva con un talud hacia fuera, fuera del ancho del cauce, desde la cabeza de la pared hasta el nivel del lecho seco, con pendiente que no pasa de `pendiente_orilla_cruce_max_grados` (unas 3 celdas por lado para 1 m de hondo con 5°). El talud es lecho seco (grava), no cauce: no entra en `ancho_cauce_m` ni en el mapa estático del agua. Las paredes de la conexión de la charca (regla 3) llevan la misma sección, y la boca de cada rambla (regla 4) la sigue: su lecho llega al cauce sin un escalón más alto que esa pared. Con los valores propuestos (0,5 m) no hay talud. `[PREGUNTA: aplicada la recomendada — pared de una celda y talud con la pendiente de cruce]`;
   - se talla imponiendo el descenso continuo aguas abajo (F2) desde la salida, que es la cota más baja del cauce;
   - el cauce, el lecho y cada rambla exponen su eje como polilínea ordenada de aguas arriba abajo; las distancias y los pares consecutivos se miden sobre ella (elección del usuario, 2026-11-25);
   - a lo largo del cauce, el lecho seco que lo rodea es llano: en cada orilla, hasta `separacion_nodos_min_m` (de `logistica/caminos`), la pendiente no pasa de `pendiente_orilla_cruce_max_grados`. La única excepción es la boca de la conexión de la charca (regla 3): allí la orilla de ese lado son el fondo y las paredes de la conexión, que tienen la sección de las paredes de un cauce (viñeta «sección de las orillas»), no la de una orilla llana. Es una excepción de forma, que se mantiene por decisión del usuario (2026-11-25): los accesos a una pasarela o a un camino que cruza el cauce se hacen a uno u otro lado de la boca;
   - **sin garantía de cruce por el largo de la pasarela** (decisión del usuario, 2026-11-25: `logistica/caminos` quita el largo máximo de la pasarela; con pilares cada `separacion_pilares_m`, cualquier cauce o rambla se puede cruzar con una pasarela): generación no acota el ancho del cauce ni el de las ramblas para que quepa una pasarela, y no garantiza el cruce por su forma. Lo que sí da es la orilla llana de la viñeta anterior, para los accesos. Que una pasarela se pueda construir en un sitio lo decide `logistica/caminos` con la física (terreno que sostenga sus extremos y sus pilares), no el mapa estático del agua ni el agua que haya.
3. **Esqueleto: la zona de juego (D39).** Antes de generar el resto del relieve, el generador fija la zona de inicio:
   - **Terrazas.** (**Referencia = eje del valle**, decisión del usuario, 2026-12-01, SP-1b opción (b): donde esta viñeta y las siguientes dicen «cauce más cercano» o «punto del cauce más cercano», se lee «eje del valle». El eje del valle es una curva suave y separada del cauce; el cauce hace meandros dentro del lecho seco, con ondas de 40–80 m y una sinuosidad ≈ 1,26, y la amplitud queda dentro del lecho. La pendiente del valle se fija por el paso más oblicuo del cauce, no por la sinuosidad media, para que el cauce cumpla F2 en cada paso. Las alturas de las terrazas se miden sobre ese eje, y la altura de la llanura sobre el cauce no cambia. El valle baja unos 4,6–4,9 m en 4 km en vez de ~2,2 m.) Las terrazas fluviales se miden sobre el cauce local y siguen su pendiente: la terraza k (de 1 a `niveles_terraza`) está a `altura_llanura_sobre_cauce_m` + k × `altura_escalon_terraza_m` sobre el punto del cauce más cercano. Cada una tiene un ancho `ancho_terraza_m`. Esta geometría vale en todo el valle, en las dos orillas, y no solo junto al rellano (decisión del usuario G5, 2026-11-25): las terrazas y sus escarpes se generan así con su propio detalle local, sin el ruido del relieve (regla 4). No son piezas: el remate las puede tocar (regla 5), y las celdas que toca quedan en el registro de correcciones; las garantías de esta viñeta no se exigen en esas celdas. Donde el valle llega a un borde lateral del mapa, las terrazas y sus escarpes se cortan con él (F4, V5 y V13), y sus garantías se miden dentro del mapa. Su altura se mide en cualquier punto del borde superior de su escarpe, sobre el cauce más cercano a ese punto (elección del usuario, 2026-11-25). El resto de su superficie tiene una caída transversal neta hacia el escarpe de `pendiente_drenaje_min_grados` (elección del usuario, 2026-11-25; caída neta fijada por la decisión del usuario G2, 2026-11-25): su borde interior queda `ancho_terraza_m` × tan(`pendiente_drenaje_min_grados`) por encima del borde superior de su escarpe, menos que `altura_escalon_terraza_m` (V20), así que drena sin que el escarpe siguiente desaparezca ni se invierta. `pendiente_terraza_max_grados` solo acota el detalle local de la superficie: su pendiente máxima (F1 de la zona). La referencia de altura es el cauce más cercano (elección del usuario, 2026-11-25), (el escalón entre meandros que señaló la revisión del 2026-11-25 no existe con la referencia en el eje del valle: 0 escalones en 100 semillas, frente a 1.237 con la referencia en el cauce con meandros; cerrada con ADR-0009 D2). Entre dos niveles hay un escarpe con una pendiente entre `pendiente_escarpe_min_grados` y `pendiente_natural_max_grados`.
   - **Punto de inicio.** Solo se buscan puntos en la orilla exterior de una curva del cauce, donde el escarpe llega al lecho (elección del usuario, 2026-11-25): la curva del inicio, que fija el esqueleto del río (regla 2; decisión del usuario G1, 2026-11-25). Es el punto de la primera terraza, en la orilla exterior de esa curva, más cercano al centro del mapa en el que cabe entero el rellano con su franja de fundido (`radio_inicio_llano_m` + `ancho_fundido_remate_m` sin salir de la terraza). En esa orilla siempre hay un punto válido a `w_inicio` del eje, así que el elegido queda a `distancia_inicio_centro_max_m` o menos del centro (F4, V1). Si el centro queda del lado de esa orilla, el elegido puede estar más adentro de la terraza, hasta `w_inicio_max` del eje (F4, V9). Está por encima de la llanura de inundación: el campamento no se inunda en una crecida normal, aunque los campos de la llanura sí pueden (D12; elección del usuario, 2026-11-21). La curva del inicio es el vértice de una oscilación del eje del valle, en su punto más cercano al centro del mapa; allí el cauce coincide con el eje en `tec_cauce_recto_apice_m` (200 m) y la llanura baja a ancho 0 en la orilla exterior en `tec_transicion_llanura_m` (900 m) (ADR-0009 D2; antes `[PREGUNTA]`, cerrada).
   - **Rellano.** Se allana un rellano de radio `radio_inicio_llano_m`, que es una pieza. Tiene la misma caída transversal neta hacia el escarpe de la terraza que el resto de las terrazas, `pendiente_drenaje_min_grados` (P3; decisión del usuario G2, 2026-11-25). `pendiente_inicio_max_grados` solo acota su detalle local: su pendiente máxima (F1 de la zona) no pasa de ese valor. En cada celda hay un vecino más bajo hacia el escarpe con F1 ≥ `pendiente_drenaje_min_grados`, para que no encharque (elección del usuario, 2026-11-25). Su punto más bajo está a `altura_terraza_inicio_min_m` o más sobre el cauce (F3). La franja de fundido no es pieza: la corrige el remate (regla 5), que también puede tocar el resto de la terraza 1, como cualquier terraza (elección del usuario, 2026-11-25; decisión del usuario G5, 2026-11-25).
   - **Charca inicial.** Se talla el meandro de la charca en el lecho seco o en la llanura al pie del escarpe de la primera terraza (decisión del usuario G1, 2026-11-25), con su celda más cercana al punto de inicio a `distancia_charca_inicio_max_m` o menos de él (V9). Lo que genera es una forma del terreno: una depresión curva cuyo fondo queda `profundidad_charca_m` por debajo del fondo del cauce, unida al cauce por una conexión del mismo ancho y fondo que el cauce. Generación no pone agua en ella. Como su fondo está por debajo del cauce, la simulación de hidrología la llena con cualquier caudal que entre (D37: el arroyo y la charca existen al empezar). «Charca inicial» nombra esa depresión; el agua que haya en ella cada día es estado de hidrología. Es el único meandro conectado; los demás son abandonados (regla 4).
   - **Afloramiento de inicio.** Se coloca en la ladera más cercana al punto de inicio, en cualquier orilla, un afloramiento de roca con un volumen de `volumen_afloramiento_inicio_min_m3` o más, a `distancia_afloramiento_inicio_max_m` o menos del punto de inicio.
   - **Accesos.** Como toda la tierra natural queda por debajo de `pendiente_natural_max_grados`, y ese valor no pasa de `pendiente_max_transitable_grados` (F4), desde el rellano se llega a pie al cauce, a la charca y al pie del afloramiento sin cruzar roca: ninguna pendiente natural deja el rellano aislado. Qué zona es tierra firme y qué es una isla con el agua de cada momento lo decide `logistica/caminos` (regla 8); generación solo garantiza que la pendiente del terreno no aísla el rellano.
4. **Relieve alrededor del esqueleto**, del centro hacia fuera (B: world-generation; lore 5.2). El ruido del relieve nunca modifica las piezas de las reglas 2 y 3 (el cauce con su orilla llana, la curva del inicio con el escarpe de la primera terraza que llega al lecho, el rellano, la charca y su conexión, el afloramiento de inicio). Tampoco se aplica sobre las terrazas y sus escarpes, en todo el valle, aunque no son piezas (decisión del usuario G5, 2026-11-25; sustituye a «las terrazas en la zona del rellano», que no estaba definido). De la terraza 1 solo son piezas el rellano y su escarpe en la curva del inicio; el resto es terraza como las demás:
   - el cauce actual, estrecho y con meandros, dentro del lecho seco;
   - el lecho seco, de ancho `ancho_lecho_seco_m`, plano y de grava (B: water, "Lechos secos");
   - la llanura aluvial, de hasta `ancho_llanura_aluvial_m` a cada lado del lecho seco (es un ancho máximo: en la orilla exterior de la curva del inicio se estrecha hasta 0, regla 2; decisión del usuario G1, 2026-11-25), de limo, con una franja de arena de `ancho_franja_arena_m` junto al lecho. En ella hay `meandros_abandonados` meandros abandonados (sin contar el de la charca): depresiones en arco de radio `radio_meandro_m` y ancho `ancho_meandro_m`, de `profundidad_meandro_m` bajo la llanura que las rodea (elección del usuario, 2026-11-25), sin salida o con la salida por encima de la orilla del cauce (el lecho seco que lo rodea, `profundidad_cauce_m` sobre su fondo), de modo que el agua que corre dentro del cauce no entra en ellos. Son formas del terreno, secas al generarse: si la lluvia o una crecida llevan agua hasta ellas, la simulación de hidrología la acumula ahí;
   - de 1 a 3 niveles de terrazas fluviales, en las dos orillas y a lo largo de todo el valle, con la geometría de la regla 3 y su propio detalle local (dentro de `pendiente_terraza_max_grados`), sin ruido del relieve (decisión del usuario G5, 2026-11-25). Las ramblas las atraviesan (prioridad de formas, regla 6);
   - las laderas erosionadas, de `ancho_ladera_min_m` de ancho o más, con pendiente de tierra hasta `pendiente_natural_max_grados`. Donde el relieve de las laderas pide más pendiente, el terreno es de roca (regla 6);
   - `ramblas_laterales` ramblas: afluentes secos que bajan por las laderas y las terrazas hasta el lecho seco y llevan agua cuando llueve (elección del usuario, 2026-11-21). Cada una tiene un ancho de `ancho_rambla_max_m` o menos y un fondo `profundidad_rambla_m` por debajo de la superficie a cada lado, medida a media anchura (elección del usuario, 2026-11-25); desciende de forma continua hasta el lecho con al menos `pendiente_rambla_min` (F2 aplicada a la rambla) y se reparte entre las dos orillas según la semilla. Las ramblas se desvían para pasar a `distancia_rambla_rellano_min_m` o más del borde de la franja de fundido del rellano. Cada rambla tiene al menos un tramo de `tramo_cruce_min_m` cuyas orillas cumplen lo mismo que las del cauce (regla 2): orillas llanas para los accesos a una pasarela o a un camino que cruza el cauce. No es el único sitio por donde se cruza: dónde se puede construir una pasarela lo decide `logistica/caminos`, que no limita el largo de la pasarela (regla 2);
   - las mesetas y colinas de los márgenes;
   - los demás afloramientos de roca en laderas y colinas, a razón de `afloramientos_por_km2`, de donde se pica la piedra (elección del usuario, 2026-11-21).
   - Al final de esta regla, el relieve libre (lo que no es pieza) se recorta a `altura_max_m`: lo que el ruido pida por encima queda en esa cota, y el recorte se anota en el registro de correcciones (elección del usuario, 2026-11-25). Las piezas ya quedan por debajo por V4 y V18, así que el recorte no las toca, y el remate nunca sube una celda por encima de un punto de desagüe que ya está por debajo de ese máximo.

   Un **afloramiento** es un relieve de roca que sobresale del terreno de alrededor. Esa superficie, la que tendría el terreno sin él, es su **base**. Su volumen es la roca que hay por encima de la base, entre `volumen_afloramiento_min_m3` y `volumen_afloramiento_max_m3` (el de inicio, al menos `volumen_afloramiento_inicio_min_m3`). Es finito: picarlo lo rebaja hasta el terreno de alrededor, y cuando se agota desaparece (pilar 3; decisión del usuario, 2026-11-23). La base es la referencia del coste de la roca por profundidad en `mundo/terraformacion` (T-D1, decisión del usuario, 2026-11-25). Picar la demás roca (la de debajo de la base y la de mesetas, colinas y laderas) cuesta `factor_trabajo_roca_macizo` de terraformación (su regla 7 y F3), así que la piedra barata sigue siendo la de los afloramientos (D4).
5. **Remate** (decisión del usuario, 2026-11-23). Corrige el terreno de fuera de las piezas en este orden fijo. Las salidas del drenaje son el cauce, la charca y los meandros (elección del usuario, 2026-11-25):
   1. **Fundido:** el relieve se une a cada pieza, el rellano incluido, en una franja de `ancho_fundido_remate_m` que queda fuera de ella. El fundido allana solo las formas grandes y conserva el detalle fino del ruido, para que la corrección no se lea como una mancha lisa. No supera `pendiente_natural_max_grados`. Lo hace la rampa de la máscara del ruido (`tec_rampa_mascara_m`, que cabe en `ancho_fundido_remate_m`); no hay una pasada aparte, y el resultado no cambia (ADR-0009 D4). CA-26 sigue pidiendo captura.
   2. **Drenaje** (en el MVP se **rellenan las depresiones**, opción D0; decisión del usuario, 2026-12-01, SP-1b: la rotura de salida, medida sin protecciones, rompió terrazas, escarpes y meandros; el relleno toca ~25 % del mapa y ~56 % de las mesetas, subida media 3,2 m; la rotura limitada a mesetas y laderas queda como alternativa no medida): toda depresión sin salida que no sea un meandro abandonado ni la charca se rellena hasta su punto de desagüe, con `pendiente_drenaje_min_grados` hacia él, punto a punto: cada celda tiene un vecino más bajo con esa pendiente (elección del usuario, 2026-11-25). Así la llanura, las terrazas y las laderas drenan al cauce, y no quedan depresiones sin salida fuera de las previstas donde la simulación del agua forme charcas. Solo sube el terreno.
   3. **Pendientes:** toda superficie de tierra que supere `pendiente_natural_max_grados` pasa a ser roca (se marca para la regla 6), sin cambiar su altura.

   El remate sí puede tocar las terrazas y sus escarpes, que no son piezas: el fundido junto a una pieza (el rellano, la charca, la curva del inicio) y el drenaje donde su detalle local o el encuentro con la ladera dejan una depresión sin salida. Cada celda que toca queda en el registro, y ahí no se exigen las garantías numéricas de las terrazas (regla 3; decisión del usuario G5, 2026-11-25). Que la ladera no deje una depresión sobre la última terraza lo cubre el drenaje, no la geometría de las terrazas.

   El remate nunca toca las celdas de las piezas, y ninguna corrección deshace una anterior: el fundido no crea depresiones que el drenaje no recoja, y el drenaje y el marcado de roca no cambian la pendiente de las piezas. Termina siempre y es determinista. Guarda un registro de correcciones (tipo, zona y celdas tocadas) que se puede consultar.
6. **Columna de estratos.** Cada punto recibe una columna con una capa y un fondo, cada uno de uno de los cinco sustratos del proyecto (roca, grava, arena, limo y arcilla; unificados el 2026-11-21), según su forma del valle:

   | Forma del valle | Capa | Fondo |
   |---|---|---|
   | Cauce, conexión de la charca, lecho seco y ramblas | grava | grava |
   | Llanura aluvial | limo (arena en la franja junto al lecho) | grava |
   | Terrazas fluviales y sus escarpes | limo | grava |
   | Meandros abandonados y charca | arcilla | limo |
   | Laderas | grava | roca |
   | Mesetas, colinas, afloramientos y tierra marcada como roca (regla 5) | roca | roca |

   - **Tierra o roca** (decisión del usuario, 2026-11-26, segunda revisión de `produccion/recursos-y-materiales`, opción 8a). Cada sustrato del catálogo de `data/` declara si es **tierra** o **roca** con una propiedad propia (`tipo`: `tierra` | `roca`), obligatoria y validada al arrancar. Hoy solo `roca` es de tipo roca; grava, arena, limo y arcilla son tierra. Quien necesite saber si un sustrato es roca (recursos, terraformación, esta especificación) usa esa propiedad y nunca el nombre: un sustrato de roca añadido por un mod (por ejemplo, granito) se trata como roca. La propiedad `tipo` va en la ficha del sustrato junto a sus propiedades hidráulicas (`k_infiltracion_mm_dia`, `retencion_mm_por_m`, `k_percolacion_mm_dia`, `k_lateral_mm_dia` y `humedad_campo_pct`), que son de `mundo/suelo` y de las que lee `agua/hidrologia` (decisión del usuario, 2026-11-27). En esta especificación, «roca» como sustrato de una columna significa cualquier sustrato de tipo roca; el generador del MVP coloca solo `roca`.
   - Donde coinciden varias formas, manda la primera de esta lista: cauce, conexión de la charca, charca, meandros abandonados, ramblas, afloramientos, lecho seco, llanura, terrazas, laderas y mesetas.
   - La capa de tierra tiene un espesor vertical de `espesor_capa_m` (parámetro de `mundo/terraformacion`, compartido), igual en todo el mapa y paralelo a la superficie: en una ladera, el estrato sigue la pendiente (lo que supone terraformación en su F4). Lleva suelo. El fondo de tierra no tiene límite hacia abajo y no lleva suelo.
   - La roca nunca lleva suelo. Donde la capa es roca, la columna es un único estrato de roca sin límite hacia abajo.
   - El fondo es lo que aflora al excavar más hondo que la capa (`mundo/terraformacion`, regla 6). Este subsistema no define el suelo: `mundo/suelo` deriva la fertilidad del sustrato y de la marca de suelo.
7. **Mapa estático del agua.** El generador entrega, y nunca cambia después, el conjunto fijo de celdas de cada forma del terreno destinada al agua: el cauce, las ramblas, los meandros abandonados y la depresión de la charca inicial. Son lechos y depresiones, no masas de agua: el mapa no dice si hay agua ni cuánta, y no crea ningún objeto de agua (criterio del usuario, 2026-11-25: el agua no es una entidad). Las formas son:
   - **cauce del río:** las celdas del cauce de `ancho_cauce_m`, no las del lecho seco. Es orografía como cualquier otra: el jugador puede cortarlo o rellenarlo (`mundo/terraformacion`, regla 11);
   - **ramblas:** las celdas de cada rambla;
   - **meandros:** las de cada meandro abandonado (depresión seca al generarse);
   - **charca inicial:** las de la depresión de la charca y su conexión con el cauce;
   - **puntos de entrada y salida del río:** las celdas del borde que ocupa el cauce al entrar y al salir. El agua entra por las de entrada (`agua/hidrologia`, regla 2) y solo sale del mapa por las de salida (`agua/hidrologia`, regla 13). Como el remate drena el terreno hacia el cauce, junto a ese borde no queda una depresión sin salida donde el agua se embalse.

   Es el mapa que usan terraformación (conexiones) e hidrología. Caminos no lo usa para decidir dónde se admite una pasarela (decisión del usuario, 2026-11-25: se quita «vado y pasarela solo en cauce u hondonada»). Describe la forma del terreno de origen, no predice el agua: el agua que hay cada día la da hidrología, no este mapa, y generación no lo ofrece para avisar de lo que el agua podría hacer (criterio del usuario, 2026-11-25: se avisa del estado, no de la predicción).

   **Extremos de una pasarela** (decisión del usuario, 2026-11-25; principio del usuario, 2026-11-25: las reglas solo impiden lo que impide la física): este mapa no condiciona dónde van los extremos de una pasarela. Un extremo va donde haya terreno que lo sostenga; las formas del mapa son terreno como cualquier otro. Generación ya no define una «orilla seca» ni una garantía de cruce por la luz de la pasarela (regla 2). Tampoco mira el agua que haya: si hay agua donde va la obra, los colonos no pueden construir allí mientras la haya: la obra espera bajo agua (`logistica/caminos`, reglas 6 y 9); eso es estado del mundo, no una condición del trazado.
8. **Vegetación inicial.** **En el MVP el generador no coloca plantas individuales** (cambio admin 2026-12-24, decisión del usuario: «Para MVP solo hierba»): ni de arranque, ni nopalera, ni dispersas, ni de ribera, y no se exigen V16, V21, V23 ni V24. Lo que sigue en esta regla es para cuando entren árboles, arbustos y matas. [PREGUNTA] La leña, la madera y la comida puente de arranque quedan sin origen (`ecologia/vegetacion`, pregunta 32). Cada planta tiene especie, posición y edad (dentro del rango de edades de su especie). Solo se usan especies que `ecologia/vegetacion` considere viables en ese sitio, según su condición de colocación (F4 de vegetación: sustrato admitido y banda de distancia al agua; D24, D38). Las especies de arranque se colocan con edad adulta: el rango de edades de colocación de las que pueden ser de arranque empieza en una edad con tamaño ≥ `s_madurez`, así que cada una da la cantidad entera de la lista (vegetación, regla 27 y F11; decisión del usuario, 2026-11-27).
   - **De arranque:** dentro de la unión de los dos discos de radio `radio_vegetacion_arranque_m`, centrados en el punto de inicio y en la celda de la charca inicial más cercana al punto de inicio (elección del usuario, 2026-11-25; centro de la charca: decisión del usuario G3, 2026-11-25; si dos celdas empatan, se aplica el desempate del punto de inicio, Casos límite), solo como ayuda de inicio (B: world-generation, "Punto de inicio garantizado"). Se colocan plantas de la especie viable de mayor madera por planta de la zona (elección del usuario, 2026-11-25; así V16 se cumple tal cual) hasta que la madera que dan sume `madera_arranque_min_m3`, sin pasar de `plantas_arranque_max` ni de `densidad_arranque_max_por_ha` en la zona de arranque (D10: sigue pareciendo casi un erial). La madera de cada planta la da la lista de especies (decisión del usuario, 2026-11-23), que también da su leña y su residuo vegetal, los tres en m³ (`produccion/recursos-y-materiales`, regla 10; propagaciones del 2026-11-26). La madera y la leña cuentan por separado: la leña no cuenta como madera (elección del usuario, 2026-11-25).
     - **Leña para el primer invierno** (decisión del usuario, 2026-11-26, segunda revisión de `produccion/recursos-y-materiales`, opción 6a). El arranque garantiza también leña: si, al llegar a `madera_arranque_min_m3`, la leña de las plantas de arranque no suma `lena_arranque_min_m3`, se siguen colocando plantas de la misma especie hasta que la sume, con los mismos topes (`plantas_arranque_max`, `densidad_arranque_max_por_ha`). Lo comprueba V21. Cuánta leña pide el primer invierno lo fija el calor mínimo de `colonos/necesidades`: con la leña del año 1 (R21), 12 colonos piden 2,93 m³ con plaza y 4,39 m³ al raso con la mínima media, y 4,73 / 7,10 m³ con −2 °C de microclima (caso de diseño al raso); el valor es **7 m³** (cambio aprobado por el usuario, 2026-11-29; era 5 con el cálculo del primer invierno). **Unidades naturales (decisión del usuario, 2026-11-30, E-B2 (a)):** `data/` guarda `lena_arranque_min_m3` = 7 en unidades naturales, sin k; k = `factor_calendario` = 6,0875 se aplica solo cuando la simulación retira o avanza (el consumo de leña se retira × k), así que lo que hay que **colocar en el mundo** es 7 × k ≈ **42,6 m³** (unos 213 chopos de 0,2 m³, que dan ~85 m³ de madera) y V21 multiplica por k. Por eso `plantas_arranque_max` (240) y `radio_vegetacion_arranque_m` (300) son los de ese mundo (`[PREGUNTA: aplicada la recomendada — 240 plantas y radio 300 m, densidad sin cambio; 213 chopos en 28 ha siguen siendo 7,5 por ha, un erial para D10]`); son cuentas y distancias de mundo, no tasas, y no se vuelven a multiplicar. Las cifras de leña del año 1 de esta regla (2,93 a 7,10 m³) son naturales; en el mundo, × k = 17,8 a 43,2 m³. `madera_arranque_min_m3` (6) sigue siendo un mínimo: 213 chopos dan ~85 m³ de madera. Sigue siendo provisional hasta calibrarlo con el soak.
   - **Nopalera de arranque** (decisión del usuario, 2026-11-30, E-B1 (a); la pedía `produccion/recoleccion`, F4). Además de las plantas de arranque, el generador coloca un conjunto propio: `nopalera_plantas_min` nopales **adultos** (edad de colocación con S ≥ `s_madurez`, vegetación regla 27) dentro de `nopalera_radio_m` del punto de inicio, **solo en celdas viables para el nopal** (F4 de vegetación: sustrato admitido y banda de agua), sin pasar de `nopalera_plantas_max`. **No cuentan para `plantas_arranque_max` ni para `densidad_arranque_max_por_ha`** (tienen tope propio), y sí respetan `distancia_min_m` de la especie. Colocación determinista (**N5**, decisión del usuario, 2026-12-01, SP-1b): celdas candidatas ordenadas por distancia al punto de inicio y luego por fila y columna, **excluyendo el rellano y su franja de fundido**, con un **tope de `densidad_nopalera_max_por_ha` (60 plantas/ha)** (hallazgo: ordenada solo por distancia daba 615 plantas/ha; V24); medido con 974 (hay que repetirlo con 1.200): 974 colocados en 100 de 100 semillas, mediana 155 m del inicio, 0 % en el rellano y su fundido; cumple V23 y V24; con el flujo de aleatoriedad de la vegetación de arranque. Cuánta fruta da cada nopal es de `ecologia/vegetacion` (regla 28, F13). Lo valida V23; lo que no cabe es un error de datos, no de la semilla (Casos límite). Valores en unidades naturales por planta (6 kg de fruta) y cuenta de mundo: 1.200 nopales (decisión del usuario, 2026-12-30; antes 974 = 160 × k) (`[PREGUNTA: aplicada la recomendada — tope propio nopalera_plantas_max = 1.500, ~1,5 × el mínimo, para que la nopalera no parezca una plantación; ¿se mantiene?]`).
     - Las reservas iniciales quedan fuera del MVP (elección del usuario, 2026-11-25).
   - **Dispersa:** arbustos xerófilos muy escasos en el resto del mapa, con una densidad de `xerofilas_dispersas_por_ha` medida sobre la superficie donde hay alguna especie viable (lore 5.2; elección del usuario, 2026-11-21). El valle sigue siendo casi un erial (D10). Las xerófilas no dan madera ni se talan en el MVP; su uso queda para una fase posterior (elección del usuario, 2026-11-25). En la lista de especies tienen 0 de madera y un residuo vegetal mayor que 0 (decisión del usuario, 2026-11-26; `produccion/recursos-y-materiales`, regla 10). Que no se talen no impide retirarlas: una obra las retira de su huella como a cualquier planta y dejan lo que diga la lista (`mundo/terraformacion`, regla 13).
   - **Ribera:** franja escasa de especies de ribera de clima seco a lo largo del cauce y de la charca, con los parámetros `ancho_ribera_m` y `densidad_ribera_por_ha` (elección del usuario, 2026-11-25; valores 6 m y 10 plantas/ha). Su viabilidad se mide solo contra las celdas del cauce y de la charca del mapa estático, las formas por las que el esqueleto hace pasar el arroyo (el cauce y la depresión de la charca, unida a él y más honda), nunca contra ramblas ni meandros (D24, D10). Generación no consulta el agua de hidrología para colocarla. Es un conjunto propio: no cuenta para la madera, el número ni la densidad de la zona de arranque, ni para las xerófilas dispersas (elección del usuario, 2026-11-25).
9. **Asentamiento del agua.** El generador entrega a `agua/hidrologia` el terreno, la columna de estratos, el mapa estático del agua y el punto de inicio. Hidrología lo simula hasta que el agua se estabiliza o hasta `dias_max_asentamiento`, con el calendario detenido durante la generación y el asentamiento (`partida/tiempo`, regla 3), y la partida empieza con el agua como esté (`agua/hidrologia`, regla 16 y casos límite; decisión del usuario, 2026-11-23). El jugador no ve esa fase (D37). Cuánta agua entra por el borde lo define hidrología.
10. **Fuera del MVP:** ruinas (D20), yacimientos metálicos (D21) y tamaños de 4 a 8 km (D19). El generador deja previsto dónde se añadirán: nuevas fases que no cambian el resultado de las anteriores con la misma semilla.

### Estados y transiciones

| Estado | Pasa a | Cuándo |
|---|---|---|
| Sin generar | Esqueleto | El jugador confirma la semilla al crear la partida (los datos ya están validados al arrancar) |
| Esqueleto | Relieve | Están fijados el cauce y la zona de juego (reglas 2 y 3) |
| Relieve | Remate | Termina la regla 4 |
| Remate | Estratos y vegetación | Terminan las tres correcciones de la regla 5, que siempre terminan |
| Estratos y vegetación | Asentando agua | Terminan las reglas 6 a 8 |
| Asentando agua | Listo | Hidrología da el agua por estable o llega a `dias_max_asentamiento` (regla 9) |
| Cualquiera menos Listo | Cancelado | El jugador cancela la creación de la partida mientras se genera. No queda nada del valle a medias |
| Listo | — | El generador no vuelve a ejecutarse sobre ese valle. El terreno pasa a terraformación y a la simulación |

Es determinista y se hace de una vez, antes de la partida: ni por tick ni por día. El estado actual se expone para el indicador de progreso.

### Interacción con otros sistemas

| Sistema | Qué recibe de generación | Qué devuelve | Dueño de la interfaz |
|---|---|---|---|
| agua/hidrologia | Altura, columna de estratos, mapa estático del agua (con puntos de entrada y salida), punto de inicio y rellano (para su F6) | Agua asentada sobre el terreno (estado de hidrología, no objetos de agua). El nivel de crecida ordinaria que hidrología calcula una vez al terminar el asentamiento solo sirve a su F6 (contrato F3); generación no lo lee | Generación: terreno y mapa estático. Hidrología: caudal y asentamiento |
| mundo/suelo (borrador) | Columna de estratos (sustrato, con su `tipo` y sus propiedades hidráulicas, y marca de suelo) | — | Suelo |
| ecologia/vegetacion (borrador) | Plantas iniciales (de arranque adultas, de ribera y dispersas) | La condición de colocación de cada especie (F4 de vegetación) y cuánta madera, cuánta leña y cuánto residuo vegetal da cada una adulta plena; el rango de edades de colocación | Vegetación |
| mundo/terraformacion | Altura y columna de estratos como estado editable inicial (de la altura inicial, terraformación guarda al empezar la partida la referencia fija de su F3 en las celdas que no son de afloramiento); mapa estático del agua; afloramientos, con qué celdas son de afloramiento y la cota de su base, fijas (referencia de su F3) | `espesor_capa_m` y `angulo_talud_max_grados` (para la validación); afloramientos rebajados | Terraformación |
| logistica/caminos | Terreno, sustrato y forma del valle: el cauce y las ramblas, con sus orillas llanas para los accesos (reglas 2 y 4). El mapa estático del agua no condiciona dónde va una pasarela, ni sus extremos (regla 7) | `separacion_nodos_min_m`, `pendiente_max_transitable_grados` y `pendiente_max_grados` (para la validación) | Caminos |
| produccion/recoleccion | Afloramientos de roca (celdas y volumen) y columna de estratos | — | Recolección |
| partida/inicio-y-fin | Punto de inicio | Semilla y tamaño | Inicio-y-fin |
| interfaz/camara-y-controles | `tamano_mapa_m`, punto de inicio y altura del terreno | — | Cámara y controles |
| mundo/clima | Cota, pendiente y orientación del relieve; punto de inicio al terminar la generación (su cota de referencia); `pendiente_natural_max_grados` (V22) | — | Clima (lo que deriva del relieve) |
| produccion/recursos-y-materiales, mundo/terraformacion | El tipo tierra o roca de cada sustrato (regla 6) | — | Generación (el catálogo de sustratos) |

El generador no envía comandos: crea el estado inicial antes de que la partida exista. Todo cambio posterior llega por comandos de otros sistemas.

**Datos que expone la generación** (el formato y la granularidad → ADR del spike R-01, R-04 y R-06):

| Dato | Por | Cambia después | Quién lo mantiene después |
|---|---|---|---|
| Altura | Punto | Sí | Terraformación |
| Columna de estratos (sustrato, espesor, marca de suelo) | Punto | Sí | Terraformación |
| Forma del valle (regla 6, con la prioridad entre formas; terrazas con su nivel) | Punto | No | Nadie: es el dato de origen |
| Mapa estático del agua y puntos de entrada y salida (regla 7) | Celda | No | Nadie |
| Afloramientos (identificador y volumen) | Afloramiento | Sí (al picarlos o rebajarlos) | Aplazado hasta `produccion/recoleccion`: recolección o terraformación (decisión del usuario G4, 2026-11-25) |
| Celdas de afloramiento y cota de su base (la superficie que tendría el terreno sin él, regla 4) | Celda | No: siguen fijas aunque el afloramiento se agote | Nadie: es la referencia de profundidad de `mundo/terraformacion` (F3) |
| Plantas (especie, posición, edad) | Planta | Sí | Vegetación |
| Identificador estable por planta y por afloramiento (elección del usuario, 2026-11-25) | Planta, afloramiento | No | Nadie |
| Línea central ordenada del cauce, lecho y ramblas (polilínea; elección del usuario, 2026-11-25) | Cauce, lecho o rambla (forma del terreno) | No | Nadie |
| Aviso de zona modificada, para reconstruir solo el trozo afectado (elección del usuario, 2026-11-25) | Zona | Sí | Terraformación |
| Punto de inicio y rellano | Valle | No | Nadie |
| Registro de correcciones del remate | Valle | No | Nadie |
| Semilla, tamaño y estado de la generación | Valle | No | Nadie |

## Fórmulas

Especificación de intención (decisión del usuario, 2026-11-21): solo se formulan las condiciones que el generador garantiza y las que exige la validación de datos. Las cifras son propuestas. La resolución de celda la fija el ADR del spike conjunto R-01, R-04 y R-06, así que todo se expresa en metros, sin depender de la celda. Las distancias se miden en planta, en línea recta, entre centros de celda.

### F1. Pendiente local

La fórmula pendiente_grados se define como:

`pendiente_grados = atan(|h_a − h_b| / d_ab) × 180 / π`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h_a, h_b | float | 0 a `altura_max_m` | m | calculado | Altura de dos puntos vecinos |
| d_ab | float | > 0 | m | calculado | Distancia horizontal entre ellos (la da la rejilla y su vecindad, → ADR) |
| 180 / π | float | — | °/rad | constante universal | Conversión de radianes a grados |

**Rango de salida:** de 0 a menos de 90°. d_ab nunca es 0, porque los puntos son distintos.
**Ejemplo:** 0,5 m de desnivel en 10 m dan 2,9°.
**Uso:** "la pendiente de una zona" es siempre la mayor F1 entre puntos vecinos de esa zona, nunca una media. Para un mínimo (drenaje, escarpe, rellano), la comprobación es punto a punto: cada celda tiene un vecino más bajo con F1 ≥ el mínimo (elección del usuario, 2026-11-25).

### F2. Descenso continuo de un cauce (reglas 2 y 4)

La condición descenso_cauce se define como:

`h(i+1) ≤ h(i) − p_min × d(i, i+1)`, para cada par de puntos consecutivos del cauce, de la entrada a la salida; en una rambla, desde su cabecera hasta el lecho seco.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h(i) | float | 0 a `altura_max_m` | m | calculado | Altura del fondo en el punto i |
| d(i, i+1) | float | > 0 | m | calculado | Distancia a lo largo del cauce, no en línea recta |
| p_min | float | 0,0002 a 0,02 | m/m | data/ | `pendiente_cauce_min` en el cauce del río; `pendiente_rambla_min` en una rambla |

**Rango de salida:** siempre se cumple: se impone al tallar el cauce desde la salida hacia arriba (regla 2) y al trazar cada rambla (regla 4), y el remate no toca las piezas (regla 5). La cota de entrada del río es la de salida más `pendiente_cauce_min` por la longitud del cauce, y la validación garantiza que cabe en `altura_max_m` (F4, V4).
**Ejemplo:** con 0,0005, un cauce de 6 km (sinuosidad 1,5 en un mapa de 4 km) baja al menos 3 m.
**Extremos:**
- 0 permite tramos llanos, donde el agua se estanca. Por eso el mínimo es mayor que 0.
- Un valor muy alto da un torrente en línea recta que no forma meandros.

### F3. Campamento a salvo de crecidas (regla 3)

La condición inicio_seco se define como:

`h_rellano_min ≥ h_cauce_cercano + altura_terraza_inicio_min_m`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h_rellano_min | float | 0 a `altura_max_m` | m | calculado | Altura del punto más bajo del rellano de inicio |
| h_cauce_cercano | float | 0 a `altura_max_m` | m | calculado | Altura del fondo del cauce en su punto más cercano al punto de inicio |
| altura_terraza_inicio_min_m | float | 1 a 10 | m | data/ | Margen sobre el cauce |

**Rango de salida:** siempre se cumple: la primera terraza ya está a esa altura o más (F4, V3) y el rellano se allana sin bajar de ella (regla 3).
**Ejemplo:** con un margen de 3 m, si el cauce está a 120 m, el punto más bajo del rellano tiene que estar a 123 m o más.
**Contrato:** el margen tiene que superar la subida del agua en una crecida ordinaria, y esa la define `agua/hidrologia` (su regla 14 y F6). Esa comprobación queda en las pruebas de hidrología.

### F4. Restricciones entre parámetros (validación de datos)

La validación al arrancar el juego comprueba cada parámetro dentro de su rango seguro y estas restricciones. Si alguna falla, el juego no arranca con esos datos y el mensaje nombra la restricción y los parámetros con sus valores. En cada una, la igualdad se acepta, salvo en V6, donde un talud apoyado justo en su límite no se considera seguro (elección del usuario, 2026-11-25), y en V20, donde un escarpe de altura 0 ya no es un escalón (decisión del usuario G2, 2026-11-25).

Valores derivados que usan:
- `ancho_escarpe = altura_escalon_terraza_m / tan(pendiente_escarpe_min_grados)`: el escarpe entre dos terrazas más ancho posible.
- `escarpe_lecho = (altura_llanura_sobre_cauce_m + altura_escalon_terraza_m − profundidad_cauce_m) / tan(pendiente_escarpe_min_grados)`: el escarpe más ancho posible de la primera terraza en la curva del inicio, donde llega al lecho seco (regla 2; decisión del usuario G1, 2026-11-25).
- `w_inicio = ancho_lecho_seco_m / 2 + escarpe_lecho + radio_inicio_llano_m + ancho_fundido_remate_m`: la distancia del eje del cauce, en la curva del inicio, a la que su orilla exterior siempre tiene un punto válido para el inicio (el más cercano al cauce en que cabe el rellano con su fundido).
- `w_inicio_max = ancho_lecho_seco_m / 2 + escarpe_lecho + ancho_terraza_m − radio_inicio_llano_m − ancho_fundido_remate_m`: la mayor distancia del eje del cauce al punto de inicio. Se alcanza cuando el centro del mapa queda del lado de la orilla exterior y el punto más cercano a él está más adentro de la terraza 1 que `w_inicio`.

| ID | Restricción | Por qué |
|---|---|---|
| V1 | `distancia_inicio_centro_max_m` ≥ `distancia_cauce_centro_max_m` + `w_inicio` (decisión del usuario G1, 2026-11-25) | El punto de inicio queda siempre a esa distancia del centro o menos (D39): la orilla exterior de la curva del inicio, en el punto del eje del cauce más cercano al centro, tiene un punto válido a `w_inicio` del eje, aunque esa orilla sea la opuesta al centro, y el elegido está igual de cerca del centro o más |
| V2 | `ancho_terraza_m` ≥ 2 × (`radio_inicio_llano_m` + `ancho_fundido_remate_m`) | El rellano con su fundido cabe en la primera terraza |
| V3 | `altura_llanura_sobre_cauce_m` + `altura_escalon_terraza_m` ≥ `altura_terraza_inicio_min_m` | La primera terraza cumple F3 sin terraplén |
| V4 | `altura_max_m` ≥ `pendiente_cauce_min` × `sinuosidad_max` × √2 × `tamano_mapa_m` + `altura_llanura_sobre_cauce_m` + `niveles_terraza` × `altura_escalon_terraza_m` + `ancho_terraza_m` × tan(`pendiente_drenaje_min_grados`) | El descenso del cauce y las terrazas caben en el desnivel total, incluido el borde interior de la última terraza, que queda la caída neta por encima del borde de su escarpe (regla 3; corregida en generacion-v2: sin ese término, con `niveles_terraza` = 1, el rellano, que es pieza, podía quedar por encima de `altura_max_m`) |
| V5 | `tamano_mapa_m` / 2 ≥ `distancia_cauce_centro_max_m` + `ancho_lecho_seco_m` / 2 + `ancho_llanura_aluvial_m` + `niveles_terraza` × (`ancho_escarpe` + `ancho_terraza_m`) + `ancho_ladera_min_m` | El valle cabe en el mapa por los dos lados en la perpendicular que pasa por el punto del cauce más cercano al centro. Lejos del centro el cauce puede acercarse a un borde lateral (la entrada o la salida pueden estar a `tamano_mapa_m` / 2 − `distancia_esquina_rio_min_m` del punto medio de su borde: 1400 m con los valores propuestos), y allí las terrazas y laderas de ese lado se cortan con el borde (regla 3; V13 solo protege el lecho y la llanura). En la orilla exterior de la curva del inicio no hay llanura, y `escarpe_lecho` − `ancho_escarpe` (como mucho (3 − 0,2) / tan 8° = 19,9 m en los rangos seguros) es menor que el menor `ancho_llanura_aluvial_m` (100 m): esa orilla también cabe |
| V6 | `pendiente_escarpe_min_grados` ≤ `pendiente_natural_max_grados` < el menor `angulo_talud_max_grados` de los sustratos de tierra (`mundo/terraformacion`) | Un talud de tierra puede apoyarse en cualquier pendiente natural |
| V7 | `pendiente_natural_max_grados` ≤ `pendiente_max_transitable_grados` (`logistica/caminos`) | Toda la tierra natural es transitable: ninguna pendiente natural aísla el rellano |
| V8 | `pendiente_drenaje_min_grados` ≤ `pendiente_inicio_max_grados` y `pendiente_drenaje_min_grados` ≤ `pendiente_terraza_max_grados` (elección del usuario, 2026-11-25) | El rellano y las terrazas drenan sin dejar de ser llanos |
| V9 | `distancia_charca_inicio_max_m` ≥ `escarpe_lecho` + `ancho_terraza_m` − `radio_inicio_llano_m` − `ancho_fundido_remate_m` (decisión del usuario G1, 2026-11-25; corregida en generacion-v para el inicio más adentro de la terraza, `w_inicio_max`) | La charca cabe en el lecho seco al pie del escarpe de la primera terraza, en la curva del inicio, también cuando el punto de inicio está en el borde interior de la terraza 1 |
| V10 | `distancia_afloramiento_inicio_max_m` ≥ `niveles_terraza` × (`ancho_terraza_m` + `ancho_escarpe`) | La ladera más cercana está al alcance |
| V11 | Retirada (decisión del usuario, 2026-11-25: `logistica/caminos` quita `luz_pasarela_max_m`). Se conserva el número para no renumerar las demás | Ataba el ancho del cauce y de las ramblas al largo máximo de la pasarela. Sin ese largo, cualquier cauce o rambla se cruza con una pasarela (pilares cada `separacion_pilares_m`), y no queda nada que validar |
| V12 | `pendiente_orilla_cruce_max_grados` ≤ `pendiente_max_grados` de tierra (`logistica/caminos`) | Las orillas del tramo de cruce admiten accesos |
| V13 | `distancia_esquina_rio_min_m` ≥ `ancho_lecho_seco_m` / 2 + `ancho_llanura_aluvial_m` | El lecho y la llanura no se cortan con un borde lateral al entrar o salir |
| V14 | `ancho_cauce_m` ≥ 1,5 celdas (3 m con la celda de 2 m de ADR-0008) con el lecho siempre descendente, y `ancho_rambla_max_m` ≥ 2 celdas (4 m) (decisión del usuario, 2026-12-01; medido en `docs/30-investigacion/spike-agua-metodo-unico.md`) | El cauce existe como zona de celdas, con orilla a cada lado y sin tramos llanos ni contrapendientes en el lecho |
| V15 | `plantas_arranque_max` ≤ `densidad_arranque_max_por_ha` × π × `radio_vegetacion_arranque_m`² / 10 000 | La ayuda de inicio no parece un bosque (D10) |
| V16 | Con las especies de arranque viables en la zona de arranque (limo de terraza y arcilla de la charca; el disco del inicio, en el caso más lejano, a `w_inicio_max` del eje del cauce), `plantas_arranque_max` × la mayor madera por planta ≥ `madera_arranque_min_m3` | El objetivo de madera de arranque es alcanzable |
| V17 | `volumen_afloramiento_min_m3` ≤ `volumen_afloramiento_inicio_min_m3` ≤ `volumen_afloramiento_max_m3` | El afloramiento de inicio es un afloramiento posible |
| V18 | La cota mínima de salida, max(`profundidad_charca_m`, `profundidad_meandro_m` − `altura_llanura_sobre_cauce_m`), más el desnivel de V4, cabe en `altura_max_m` | Ninguna cota junto a la salida queda bajo 0 (elección del usuario, 2026-11-25) |
| V19 | Retirada (Cambio admin 2026-12-12, D5). Se conserva el número para no renumerar las demás `[PREGUNTA: aplicada la recomendada — retirarla]` | Exigía que las paredes del cauce cupieran dentro de su ancho; con la sección de la regla 2 la pared es de una celda y el resto se abre hacia fuera, así que no queda nada que validar |
| V20 | `ancho_terraza_m` × tan(`pendiente_drenaje_min_grados`) < `altura_escalon_terraza_m` (decisión del usuario G2, 2026-11-25) | Con la caída neta de la terraza, su borde interior queda por debajo del borde superior del escarpe siguiente: el escarpe no desaparece ni se invierte |
| V21 | Con la especie de arranque de V16 (la viable de mayor madera por planta en la zona de arranque, en el mismo caso más lejano), `plantas_arranque_max` × su leña por planta ≥ `lena_arranque_min_m3` × `factor_calendario` (decisión del usuario, 2026-11-26, recursos 6a; k aplicado aquí y no en `data/`, E-B2, 2026-11-30: 240 × 0,2 = 48 ≥ 7 × 6,0875 = 42,6) | El arranque garantiza leña para el primer invierno |
| V22 | `pendiente_solana_ref_grados` (`mundo/clima`) ≤ `pendiente_natural_max_grados` (decisión del usuario, 2026-11-26, clima 8a; la valida clima, su dueño) | La solana plena de clima se alcanza en las laderas naturales más empinadas |
| V23 | `nopalera_plantas_min` × `comida_kg_adulta` del nopal (vegetación, regla 28) ≥ `H_puente` de `produccion/recoleccion` (F4: 828 kg naturales) × `factor_calendario`, y `nopalera_plantas_min` ≤ `nopalera_plantas_max` (decisión del usuario, 2026-11-30, E-B1 (a)): 1.200 × 6 = 7.200 ≥ 828 × 6,0875 = 5.040 (sin contar pérdidas: recolección, F4) | La nopalera de arranque da el puente de comida hasta la primera cosecha |
| V24 | `nopalera_plantas_max` ≤ `densidad_nopalera_max_por_ha` × (π × `nopalera_radio_m`² − π × (`radio_inicio_llano_m` + `ancho_fundido_remate_m`)²) / 10 000 (el área sin el rellano y su franja de fundido; ADR-0009 D10), y en la zona de arranque hay al menos `nopalera_plantas_min` celdas viables para el nopal (con su `distancia_min_m`) | La nopalera cabe en su radio y en celdas viables; si no, error de datos al arrancar, no de la semilla |

**Ejemplo con los valores propuestos:** `ancho_escarpe` = 4 / tan 12° = 18,8 m; `escarpe_lecho` = (1 + 4 − 0,5) / tan 12° = 21,2 m; `w_inicio` = 60 + 21,2 + 60 + 30 = 171,2 m; `w_inicio_max` = 60 + 21,2 + 250 − 60 − 30 = 241,2 m. V1: 400 + 171,2 = 571,2 ≤ 600. V2: 250 ≥ 180. V3: 5 ≥ 3. V4: 0,0005 × 1,5 × 1,414 × 4000 + 1 + 2 × 4 + 250 × tan 0,3° = 14,6 ≤ 150. V5: 400 + 60 + 250 + 2 × 268,8 + 200 = 1447,6 ≤ 2000. V6: 12 ≤ 20 < 25. V7: 20 ≤ 30. V8: 0,3 ≤ 3 y 0,3 ≤ 2. V9: 21,2 + 250 − 60 − 30 = 181,2 ≤ 500. V10: 2 × 268,8 = 537,6 ≤ 800. V12: 5 ≤ 15. V13: 60 + 250 = 310 ≤ 600. V15: 240 ≤ 15 × π × 300² / 10 000 = 424. V17: 300 ≤ 800 ≤ 2000. V18: max(1; 0,5) + 14,6 = 15,6 ≤ 150. V20: 250 × tan 0,3° = 1,31 < 4. Todas se cumplen; V11 y V19 están retiradas, V14: 3 ≥ 1,5 × 2 = 3 y 8 ≥ 4 (celda de 2 m, ADR-0008), V16 y V21 a la lista de especies y V22 a `pendiente_solana_ref_grados` de clima (con 20°, cumple si ese valor es ≤ 20°).
**Revisión con ADR-0009 (2026-12-01).** *F2 y V4/V18:* la pendiente del valle es `pendiente_cauce_min` dividida por el coseno del mayor ángulo entre el cauce y el eje del valle (cos ≈ 0,45), de modo que **cada paso** del cauce cumple F2 y no solo la media; el valle baja 4,6–4,9 m en 4 km. V4 y V18 no cambian de fórmula: su cota (14,6 m con los valores propuestos, que usa `sinuosidad_max` y √2) sigue cubriendo esa caída con holgura (4,9 ≤ 14,6; V18: max(1; 0,5) + 4,9 ≤ 150). V24 con el área sin el rellano: 60 × (π × 300² − π × 90²) / 10 000 = 60 × 25,7 ha = 1.544 ≥ `nopalera_plantas_max` = 1.500 (antes 1.696 con el disco entero; el margen es estrecho: sube `densidad_nopalera_max_por_ha` o baja el tope si se agranda el rellano). *Validaciones nuevas (D14, en el bloque `tec_*` de `data/`; cambiar cualquiera sube la versión del generador):* V25 `tec_radio_curva_min_m` ≥ semiancho del valle (`ancho_lecho_seco_m` / 2 + `ancho_llanura_aluvial_m` + `niveles_terraza` × (`ancho_escarpe` + `ancho_terraza_m`)); V26 la amplitud del cauce es > 0 con `separacion_nodos_min_m` + `tec_cauce_margen_m` dentro del lecho seco; V27 `tec_rampa_mascara_m` ≤ `ancho_fundido_remate_m`; V28 la nopalera cabe fuera del rellano y su fundido con el tope de densidad (es V24).

**Ejemplos rechazados:** `distancia_inicio_centro_max_m` = 500 incumple V1 (571,2 > 500). `ancho_terraza_m` = 600 con `pendiente_drenaje_min_grados` = 0,5 incumple V20 (600 × tan 0,5° = 5,24 ≥ 4).

Las demás distancias de las reglas 2 y 3 son límites directos, sin fórmula: se miden y se comparan con ≤. Están en Parámetros.

## Casos límite

- **Si la semilla llega vacía:** no puede pasar. `partida/inicio-y-fin` (dueño de la pantalla de creación y de la semilla propuesta) propone una semilla aleatoria visible, que el jugador puede cambiar, así que el generador siempre recibe un texto; la simulación no admite semilla vacía y, si llegara una, la repone `src/Game` antes de llamarla (Cambio admin 2026-11-29). Se usa tal cual, quitando solo los espacios en blanco del principio y del final (regla 1).
- **Si dos puntos candidatos a inicio están igual de cerca del centro:** gana el de menor distancia exacta en metros al centro; si empatan, el de menor fila y, después, el de menor columna, contadas desde la esquina fija de la rejilla (elección del usuario, 2026-11-25). Así siempre se resuelve igual.
- **Si una rambla iba a cruzar el rellano de inicio:** se desvía al generarla (regla 4) para pasar a `distancia_rambla_rellano_min_m` o más, porque una crecida repentina lo inundaría. Desviada, sigue cumpliendo F2.
- **Si el ruido del relieve rompe una garantía:** no puede, porque nunca toca las piezas ni las terrazas con sus escarpes (regla 4; decisión del usuario G5, 2026-11-25). Lo que deja fuera de ellas (bordes bruscos, hondonadas, laderas demasiado empinadas) lo corrige el remate (regla 5). Nunca se reintenta ni se devuelve un error.
- **Si los parámetros de `data/` son incompatibles entre sí:** el error salta al validar los datos al arrancar el juego, nunca al generar (F4). Protege también frente a un mod mal hecho.
- **Si vegetación no tiene ninguna especie viable en un sitio:** ahí no se coloca planta, nunca se fuerza. Si con las especies viables no se llega a `madera_arranque_min_m3` o a `lena_arranque_min_m3`, es un error de los datos y no de la semilla: lo rechaza la validación al arrancar (V16, V21). Igual si no caben `nopalera_plantas_min` nopales viables en `nopalera_radio_m` (V23, V24).
- **Si un mod cambia los parámetros:** la misma semilla da otro valle. Es lo esperado, y el guardado registra los mods y sus versiones (CLAUDE.md).
- **Si el tamaño pedido no es 4 km en el MVP:** se rechaza al crear la partida.
- **Si el agua no llega a estabilizarse:** hidrología corta el asentamiento al llegar a `dias_max_asentamiento` y la partida empieza con el agua como esté (regla 9). Como la depresión de la charca está por debajo del fondo del cauce y unida a él, el agua que la simulación hace correr por el cauce llega a ella aunque el asentamiento se corte.
- **Si el afloramiento más cercano está en la otra orilla:** es válido. No se garantiza que el río se vadee: `profundidad_cauce_m` puede superar `profundidad_vadeable_max_m` de `logistica/caminos`, y con el agua de cada momento el río puede no cruzarse a pie. Está bien: el mundo puede sorprender (criterio del usuario, 2026-11-25; sustituye a la elección del 2026-11-21 de que el río se vadea). El cauce y cualquier rambla se pueden cruzar con una pasarela cuando el jugador la construya, si cumple las reglas físicas de `logistica/caminos` (regla 9), que no limita su largo (pilares cada `separacion_pilares_m`; decisión del usuario, 2026-11-25); generación no lo garantiza con ninguna restricción propia, y da orillas llanas para los accesos (reglas 2 y 4). La madera de arranque alcanza para una pasarela corta (regla 8). Si el agua corta el paso en algún momento, es estado del mundo y lo decide `logistica/caminos`.
- **Si el río va crecido y el agua cubre las orillas donde irían los extremos de la pasarela:** la pasarela se puede trazar igual: sus extremos van donde haya terreno que los sostenga, y el agua no cambia el terreno (regla 7; decisión del usuario, 2026-11-25). Las orillas llanas de la regla 2 tampoco cambian con el agua. Mientras haya agua donde va la obra, los colonos no pueden construir allí; cuando baje, sí. No hay aviso previo: el jugador ve el agua.
- **Si un afloramiento se agota:** desaparece (regla 4). El generador no repone afloramientos; quedan los demás del mapa.
- **Si el jugador cancela mientras se genera:** la generación pasa a Cancelado y no queda nada; una nueva creación empieza de cero.
- **Si el cauce, al serpentear, se acerca a otro tramo de sí mismo:** los meandros quedan dentro del lecho seco y la longitud está acotada por `sinuosidad_max`. Dos tramos del cauce nunca se tocan.

## Dependencias

**Generación depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| agua/hidrologia (aprobada) | Fuerte (ciclo 1 del mapa de sistemas) | Generación entrega terreno, estratos, mapa estático del agua y punto de inicio; hidrología asienta el agua | — |
| ecologia/vegetacion (borrador) | Fuerte para la regla 8 | Condición de colocación de cada especie (F4 de vegetación: sustrato y distancia al agua del mapa estático); rango de edades (de arranque, adulto); madera, leña y residuo vegetal por planta adulta plena | La lista de especies es de vegetación y va a `data/`; hasta su implementación, una lista con condiciones simples de sustrato y distancia al agua, rango de edades y madera, leña y residuo vegetal por planta (m³ cada uno; cualquiera puede ser 0, nunca los tres; las xerófilas, 0 de madera y residuo vegetal > 0; `produccion/recursos-y-materiales`, reglas 2 y 10) |
| mundo/suelo (borrador) | Débil | La columna de estratos con la propiedad `tipo` del sustrato (tierra o roca) junto a sus propiedades hidráulicas (`k_infiltracion_mm_dia`, `retencion_mm_por_m`, `k_percolacion_mm_dia`, `k_lateral_mm_dia` y `humedad_campo_pct`), de suelo | — |
| mundo/terraformacion (aprobada) | Débil (parámetros compartidos) | `espesor_capa_m`, `angulo_talud_max_grados` | — |
| logistica/caminos (borrador) | Débil (parámetros compartidos) | `separacion_nodos_min_m`, `pendiente_max_transitable_grados`, `pendiente_max_grados` | — |
| produccion/recursos-y-materiales (borrador) | Débil | Unidad de la madera, la leña y el residuo vegetal (m³, volumen real); son tres recursos (`madera`, `lena`, `residuos_vegetales`), y ni la leña ni el residuo vegetal son madera (su regla 10); validación de la lista de especies (su regla 2) | — |
| partida/inicio-y-fin (`docs/10-sistemas/partida/inicio-y-fin/especificacion.md`, borrador; Cambio admin 2026-11-29: la pantalla de creación y la semilla propuesta tienen dueño en inicio-y-fin; la simulación no admite semilla vacía y la repone `src/Game`) | Débil en el MVP | Semilla y tamaño | Las reservas iniciales (combustible, comida y madera) quedan fuera del MVP y se configurarán después (elección del usuario, 2026-11-25). Para validar, la semilla se pasa directamente (por ejemplo, desde SimCli) |

**Dependen de generación:** agua/hidrologia, mundo/suelo y ecologia/vegetacion (ya especificados, en borrador, y nombran a generación en sus dependencias), mundo/terraformacion, logistica/caminos, produccion/zonas, construccion/obras, produccion/recoleccion, partida/inicio-y-fin, interfaz/camara-y-controles (límites del mapa), mundo/clima (relieve y cota del punto de inicio, para el microclima; `pendiente_natural_max_grados`, para su validación de `pendiente_solana_ref_grados`, V22), produccion/recursos-y-materiales (el tipo tierra o roca de cada sustrato, regla 6) y, en el futuro, progresion/ruinas. Hidrología, terraformación, caminos, cámara y controles, clima y recursos ya tienen especificación y nombran a generación en sus dependencias; los demás tendrán que nombrarla cuando la tengan.

## Parámetros (van a data/)

Valores propuestos para un mapa de 4 km. Se revisan tras el spike conjunto R-01, R-04 y R-06. Las restricciones entre ellos están en F4.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `tamano_mapa_m` (de partida, no de balance) | 4000 | 4000 (MVP); 4000–8000 después | Más allá de unos 8 km hace falta doble precisión (R-01) | Fuera de D1 | Todo; V4, V5 |
| `altura_max_m` (desnivel total) | 150 | 60–400 | Valle encajonado, laderas de roca | Valle plano, sin terrazas legibles | V4, laderas |
| `distancia_cauce_centro_max_m` | 400 | 0–1000 | El río y el inicio acaban cerca del borde | Todos los valles iguales | Regla 2, V1, V5 |
| `distancia_esquina_rio_min_m` | 600 | 300–1500 | El río entra siempre por el centro del borde | El valle se corta con un borde lateral | Regla 2, V13 |
| `tramo_recto_borde_rio_m` | 50 | 20–200 | El cauce no serpentea cerca de los bordes | El cauce vuelve hacia el punto de entrada o de salida | Regla 2 |
| `sinuosidad_max` | 1,5 | 1,0–2,5 | El cauce serpentea mucho y baja mucho | Cauce recto | Regla 2, F2, V4 |
| `pendiente_cauce_min` | 0,0005 | 0,0002–0,005 | Torrente recto, sin meandros | El agua se estanca | F2, V4, hidrología |
| `ancho_cauce_m` | 3 | 1–10 (V14 exige ≥ 3 m con la celda de 2 m) | Deja de leerse como "caudal mínimo" | No se ve | Hidrología, render, V14 |
| `profundidad_cauce_m` | 0,5 | 0,2–2 | Zanja que corta el lecho | El agua se sale del cauce con poco caudal | Regla 2, hidrología, V1 y V9 (`escarpe_lecho`). Sin restricción con `profundidad_vadeable_max_m` de caminos: puede superarla (caso límite de la otra orilla) |
| `pendiente_orilla_cruce_max_grados` | 5 | 1–15 | Orillas sin accesos | Lecho artificialmente plano | Regla 2, V12 |
| `tramo_cruce_min_m` | 20 | 10–100 | Ramblas con orillas llanas en todo su recorrido | Cruce difícil de encontrar | Regla 4 |
| `ancho_lecho_seco_m` | 120 | 60–300 | El lecho se come la llanura | Se pierde la lectura de "aquí hubo un río" | Fantasía del jugador, V1, V5; hidrología (`tolerancia_orilla_m`, W7) |
| `ancho_llanura_aluvial_m` (máximo a cada lado del lecho; 0 en la orilla exterior de la curva del inicio) | 250 | 100–600 | El valle no cabe (V5) | Poca tierra cultivable | Cultivos, crecidas, V5, V13 |
| `altura_llanura_sobre_cauce_m` | 1 | 0,5–3 | La llanura no se inunda nunca | La llanura se inunda cada primavera | Regla 3, V3, V4, V1 y V9 (`escarpe_lecho`) |
| `ancho_franja_arena_m` | 20 | 0–60 | — | Sin arena en el valle | Regla 6 |
| `niveles_terraza` | 2 | 1–3 | — | Con 0 no hay inicio seguro (fuera de rango) | Regla 3, V4, V5, V10 |
| `altura_escalon_terraza_m` | 4 | 2–8 | Terrazas muy altas | No protege de crecidas; el escarpe desaparece (V20) | F3, V1 y V9 (`escarpe_lecho`), V3, V4, V20 |
| `ancho_terraza_m` | 250 | 150–600 | El valle no cabe (V5); el escarpe siguiente desaparece (V20) | El rellano no cabe (V2) | Regla 3, V2, V4, V5, V9 (`w_inicio_max`), V10, V20 |
| `pendiente_terraza_max_grados` (solo detalle local; la caída neta es `pendiente_drenaje_min_grados`) | 2 | 1–4 | La terraza deja de leerse como llano | Terraza artificial | Regla 3, V8 |
| `pendiente_escarpe_min_grados` | 12 | 8–20 | Escarpes que piden muro | El borde de la terraza no se lee | Regla 3, V1 y V9 (`escarpe_lecho`), V6 |
| `pendiente_natural_max_grados` | 20 | 10–24 | Los taludes no se apoyan (V6) | Laderas de roca por todas partes | Reglas 3, 4 y 5, V6, V7; V22: `pendiente_solana_ref_grados` de `mundo/clima` ≤ este valor (lo valida clima; decisión del usuario, 2026-11-26, clima 8a) |
| `pendiente_drenaje_min_grados` (también caída neta de terrazas y rellano) | 0,3 | 0,1–1 | Rellano y terrazas inclinados; el escarpe siguiente desaparece (V20) | Charcas espurias | Reglas 3 y 5, V4, V8, V20 |
| `ancho_ladera_min_m` | 200 | 100–600 | El valle no cabe (V5) | Mesetas pegadas a las terrazas | Regla 4, V5 |
| `meandros_abandonados` (además del de la charca) | 2 | 0–5 | Llanura llena de charcas | Llanura sin depresiones que encharcar | Regla 4 |
| `profundidad_meandro_m` | 1,5 | 0,5–3 | Hoyos en la llanura | No se leen | Regla 4 |
| `radio_meandro_m` (elección del usuario, 2026-11-25) | 45 | 30–60 | Meandros que ocupan la llanura | Meandros que no se leen | Regla 4 |
| `ancho_meandro_m` (elección del usuario, 2026-11-25) | 6 | 3–12 | Meandros anchos y confusos con el cauce | Meandros que no se leen | Regla 4 |
| `profundidad_charca_m` | 1 | 0,3–3 | Depresión honda difícil de bordear | El agua de la depresión desaparece en el primer verano | Regla 3, hidrología |
| `ramblas_laterales` | 6 | 2–12 | Laderas troceadas, poco llano | Escorrentía concentrada en el río | Regla 4, hidrología |
| `ancho_rambla_max_m` | 8 | 2–11 (por legibilidad, decisión del usuario, 2026-11-25; el tope ya no viene de V11, retirada) | Deja de leerse como surco de grava que baja al lecho (Requisitos visuales) | No se leen | Regla 4, V14 |
| `profundidad_rambla_m` (elección del usuario, 2026-11-25) | 1 | 0,5–3 | Barranco | Surco sin lectura | Regla 4 |
| `pendiente_rambla_min` | 0,002 | 0,001–0,02 | Ramblas rectas | Ramblas que encharcan | F2, regla 4 |
| `distancia_rambla_rellano_min_m` | 30 | 10–100 | Desvíos largos | Crecida repentina junto al campamento | Regla 4 |
| `distancia_charca_inicio_max_m` | 500 | 150–1000 | Agua lejos del campamento | Todos los inicios se parecen (V9) | Regla 3, V9 |
| `distancia_afloramiento_inicio_max_m` (provisional: se fija midiendo con SimCli el acarreo del primer muro de piedra) | 800 | 400–1500 | Piedra muy lejos al empezar | Incumple V10 | Regla 3, V10, recolección |
| `volumen_afloramiento_min_m3` / `volumen_afloramiento_max_m3` | 300 / 2000 | 50–10 000 | La piedra sobra | Afloramientos que se agotan enseguida | Regla 4, V17 |
| `volumen_afloramiento_inicio_min_m3` | 800 | 100–5000 | — | La piedra del inicio se agota antes de llegar a otra | Regla 3, V17 |
| `afloramientos_por_km2` | 1,5 | 0,3–5 | La piedra deja de ser escasa | Ningún segundo afloramiento al alcance | Regla 4 |
| `pendiente_inicio_max_grados` (solo detalle local del rellano) | 3 | 1–6 | Rellano incómodo para construir | El remate allana mucho y se nota | Regla 3, F1, V8, edificios |
| `radio_inicio_llano_m` | 60 | 30–150 | Mucho terreno allanado: el remate se nota | Sin sitio para el campamento | Regla 3, V1, V2, V9 |
| `distancia_inicio_centro_max_m` | 600 | 400–1500 | Inicio cerca del borde | Incumple V1 | V1, D39 |
| `altura_terraza_inicio_min_m` | 3 | 1–10 | Inicio lejos del agua | Se inunda en crecidas | F3, V3, hidrología |
| `ancho_fundido_remate_m` | 30 | 10–100 | La corrección deforma demasiado terreno alrededor | La corrección se nota como un corte | Regla 5, V1, V2, V9 |
| `madera_arranque_min_m3` (propuesta: una pasarela de 10 m y un muro de madera de 30 m²) | 6 | 2–30 | El inicio deja de pedir madera | Ni la primera pasarela | Regla 8, V16 |
| `lena_arranque_min_m3` (provisional, pendiente de fijar en `data/` con el calor mínimo de `colonos/necesidades`; decisión del usuario, 2026-11-26, recursos 6a; subido de 3 a 5 por decisión del usuario, 2026-11-27, con el calor mínimo de `colonos/necesidades`; subido de 5 a 7 por decisión del usuario, 2026-11-29, con la leña del año 1, R21: 35 chopos) | **7** (unidades naturales; decisión del usuario, 2026-11-30, E-B2 (a): V21 multiplica por k; el 42,6 del Cambio admin anterior era el valor ya multiplicado) | 0–30 | El primer invierno deja de pedir leña; más plantas junto al inicio | El primer invierno empieza sin leña | Regla 8, V21; `colonos/necesidades` |
| `plantas_arranque_max` (sin cambio el 2026-11-29: cubre los 35 chopos de la leña de arranque) | 240 (antes 40; Cambio admin 2026-11-30: 213 chopos de la leña de arranque × k; cuenta de mundo, no se multiplica otra vez; no incluye la nopalera) | 10–720 (antes 10–120) | Ayuda que tapa el erial | No se llega a la madera ni a la leña de arranque (V16, V21) | Regla 8, V15, V16, V21 |
| `densidad_arranque_max_por_ha` | 15 | 5–40 | Bosque junto al inicio (D10) | Se diluye la ayuda | Regla 8, V15 |
| `nopalera_plantas_min` (E-B1, 2026-11-30; decisión del usuario, 2026-12-30, antes 974 = 160 × k; la pedía recolección) | 1.200 | 841–3.287 | Una plantación junto al inicio | El puente de comida no llega a la primera cosecha (V23) | Regla 8 (nopalera), V23, V24; recolección F4 |
| `nopalera_plantas_max` (tope propio, fuera de `plantas_arranque_max`; `[PREGUNTA: aplicada la recomendada — 1.500]`) | 1.500 | `nopalera_plantas_min`–4.000 | La nopalera parece una plantación | No cabe el mínimo (V23) | Regla 8, V23, V24 |
| `nopalera_radio_m` (la pedía recolección) | 300 | 100–600 | Nopales lejos del campamento | No caben (V24) | Regla 8, V24 |
| `densidad_nopalera_max_por_ha` (`[PREGUNTA: aplicada la recomendada — 60 por ha; con 300 m caben 1.544 fuera del rellano y su fundido]`) | 60 | 20–150 | Mancha de cactus artificial | No cabe el máximo (V24) | V24 |
| `radio_vegetacion_arranque_m` | 300 (antes 150; Cambio admin 2026-11-30: V15 con 240 plantas a 15 por ha exige ≥ 22,6 ha) | 50–400 | Se diluye la ayuda | Mancha artificial | Regla 8, V15 |
| `xerofilas_dispersas_por_ha` | 2 | 0–10 | Deja de ser un erial | Paisaje muerto, contra lore 5.3 | Regla 8 |
| `ancho_ribera_m` (elección del usuario, 2026-11-25) | 6 | 2–12 | La ribera tapa el cauce | Orillas peladas (§1, §5) | Regla 8 |
| `densidad_ribera_por_ha` (elección del usuario, 2026-11-25) | 10 | 2–25 | Bosque en la orilla (D10) | Orillas sin vida (§1, §5) | Regla 8 |
| `distancia_lectura_hilo_m` (render) | 800 | 400–1500 | Coste de render del agua a distancia | El hilo deja de verse pronto | Requisitos visuales |

Se usan sin duplicarlos: `espesor_capa_m` y `angulo_talud_max_grados` (`mundo/terraformacion`); `separacion_nodos_min_m`, `pendiente_max_transitable_grados` y `pendiente_max_grados` (`logistica/caminos`); `dias_max_asentamiento` (`agua/hidrologia`).

La lista de especies de arranque y dispersas, con sus condiciones, su rango de edades y su madera, su leña y su residuo vegetal por planta (m³ cada uno), es el contrato provisional con `ecologia/vegetacion` (ver Dependencias). Va a `data/`, pero es de vegetación y aquí solo se enlaza.

## Requisitos visuales y sonoros

- **Qué tiene que leerse con greybox, sin depender solo del color.** Cada sustrato lleva una señal que no es de color (la fija el art-director y la hace el godot-shaders-specialist):

  | Sustrato o forma | Señal de color | Señal sin color |
  |---|---|---|
  | Grava (lecho, ramblas, laderas) | clara | grano grueso; el lecho, plano y ancho |
  | Arena | clara y cálida | lisa, con ondas |
  | Limo (llanura y terrazas) | ocre | liso |
  | Arcilla (meandros secos) | más oscura | polígonos de grietas |
  | Arcilla de la depresión de la charca | la de la arcilla; el agua que haya encima la pinta `agua/hidrologia` | lámina de agua, si la simulación la ha llenado |
  | Roca (mesetas, afloramientos) | gris | facetas y pendiente fuerte |

- **El hilo de agua dentro del lecho** es el contraste central (lore 5.3). La garantía de lectura a distancia pasa a hidrología y render (elección del usuario, 2026-11-25); generación entrega la línea central del cauce. Más lejos, el cauce se lee por el lecho de grava, que tiene `ancho_lecho_seco_m` (decisión del usuario, 2026-11-23).
- **Las terrazas** se leen como escalones: superficie casi llana (hasta `pendiente_terraza_max_grados`) y escarpe de `pendiente_escarpe_min_grados` o más, con el quiebro de pendiente en el borde. **Las ramblas**, como surcos de grava que bajan al lecho.
- **El remate** no se lee como una mancha lisa ni como un corte: el fundido conserva el detalle fino del relieve (regla 5).
- **Vegetación inicial:** una mancha verde escasa junto al inicio y la charca, una franja escasa de ribera a lo largo del cauce y arbustos sueltos en el resto. Tiene que parecer casi un erial (D10).
- **Lo que necesita la vista:** los datos de la tabla "Datos que expone la generación". El agua la entrega `agua/hidrologia`.
- **Presupuesto de render del terreno:** pendiente del spike R-06 (→ ADR).
- **Sonido:** la generación no suena. El sonido ambiente del río o del viento depende del agua y del clima, aunque usa la posición del cauce que expone este subsistema.

## Requisitos de interfaz

- **Al crear la partida:**
  - campo de semilla editable, con una semilla aleatoria propuesta y un botón para pedir otra;
  - tamaño del mapa visible, fijo en 4 km en el MVP;
  - progreso mientras se genera (el estado de la generación), con la opción de cancelar.

  No hay mensaje de semilla no válida: toda semilla da un valle (Reglas).
- **En partida:** la semilla se puede consultar y copiar, para compartir o reproducir un valle.
- **Al empezar:** la cámara arranca centrada en el punto de inicio (`interfaz/camara-y-controles`, regla 6).

📌 Interfaz: el ux-designer debe especificar estas pantallas en `docs/10-sistemas/interfaz/` antes de las historias. La pantalla de creación es de `partida/inicio-y-fin`.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| agua/hidrologia (aprobada) | Caudal que entra por el borde (regla 2), pico de crecida (regla 3), descarga del acuífero en las celdas del cauce y de la charca del mapa estático (regla 10), salida solo por las celdas de salida (regla 13), crecida ordinaria y nivel de crecida (regla 14, F6), cota de orilla (fondo más `profundidad_cauce_m`) y `tolerancia_orilla_m`, propuesta como `ancho_lecho_seco_m` / 2 (regla 14, W7), secciones sobre la línea central del cauce, asentamiento y `dias_max_asentamiento` (regla 16) | Reglas 2, 7 y 9, F3, Parámetros |
| mundo/terraformacion (aprobada) | `espesor_capa_m`, fondo que aflora (regla 6), talud y `angulo_talud_max_grados` (regla 8, F4), el río como orografía (regla 11), afloramientos rebajados (regla 7) | Reglas 4, 6 y 7, F4 (V6) |
| logistica/caminos (borrador) | `separacion_nodos_min_m` y pasarela sin largo máximo, con pilares cada `separacion_pilares_m` (regla 9), `pendiente_max_transitable_grados` e islas (regla 8), `pendiente_max_grados`, obra que espera bajo agua (reglas 6 y 9), pasarela en cualquier sitio, sin vados (regla 9) | Reglas 2, 3, 4 y 7, F4 (V7, V12), casos límite de la otra orilla y del río crecido |
| partida/tiempo (aprobada) | Calendario detenido durante la generación y el asentamiento; la partida empieza en primavera y queda En pausa al terminar (regla 3) | Regla 9 |
| interfaz/camara-y-controles (aprobada) | Cámara centrada en el punto de inicio, límites del mapa | Requisitos de interfaz |
| ecologia/vegetacion (borrador) | Condición de colocación (F4), rango de edades de arranque adultas, y madera, leña y residuo vegetal por planta | Regla 8 |
| mundo/suelo (borrador) | Suelo derivado del sustrato y de la marca de suelo; `tipo` y propiedades hidráulicas del sustrato | Regla 6 |
| produccion/recoleccion (sin especificación) | Uso de afloramientos y su volumen | Reglas 3 y 4 |
| produccion/recursos-y-materiales (borrador) | Unidad de la madera, la leña y el residuo vegetal (m³); tres recursos (reglas 3, 10 y 12); validación de la lista de especies (regla 2) | Regla 8 |
| partida/inicio-y-fin (borrador, enlazada; Cambio admin 2026-11-29) | Semilla, tamaño y pantalla de creación (dueño: inicio-y-fin) | Regla 1, Requisitos de interfaz |

## Pendiente de arquitectura (→ ADR)

- **Del spike conjunto R-01, R-04 y R-06:**
  - resolución de celda y rejilla compartida con el agua (fija V14);
  - resolución vertical de la altura: el paso mínimo representable tiene que ser bastante menor que `pendiente_cauce_min` × celda, o F2 se formula por tramos de longitud mínima;
  - tiempo de generación real en 4 km. Objetivo del usuario (2026-11-21): **hasta 60 s**, medidos por fases (generación, remate, asentamiento del agua y construcción de la vista) en un equipo de referencia que fija el ADR (elección del usuario, 2026-11-25); el objetivo de carga de partida va en un ADR aparte;
  - hipótesis a medir: la infiltración en la grava del cauce podría comerse el caudal de verano;
  - doble precisión por encima de unos 8 km.
- **Cerrado por ADR-0009 (aprobado el 2026-12-01):** técnica del esqueleto (D1, D2, D4, D5), formato de los datos expuestos y ganchos de prueba (D11), determinismo: ruido en C# puro, hash de la semilla sobre el texto normalizado por la interfaz, subsemillas por fase, orden independiente de los hilos y comparaciones con tangentes (D6, D7), generación en segundo plano con progreso y cancelación (D12), registro de correcciones y regeneración por trozo (D8), apertura del meandro (200°) y de la charca (150°) y curva del inicio (D2), presupuesto de 60 s por fases (D13) y parámetros `tec_*` en datos (D14). Lo que sigue abierto de las viñetas de abajo es lo no cerrado por el ADR: render del terreno (R-06), mods de rasgos del valle, guardado (ADR-0012) y los números con ventana (días de G, Terrain3D).
- **Técnica del esqueleto (spike R-01; resuelta por ADR-0009):** cómo se talla el cauce con descenso impuesto, cómo se enmascara el ruido en las piezas y en las terrazas con sus escarpes (decisión del usuario G5, 2026-11-25), cómo se hacen el fundido con detalle fino y el drenaje. Referencia: mapgen4 y los ríos de Red Blob Games (paquete, R-01).
- **Formato de los datos expuestos:** campos, máscaras o polilíneas para el mapa estático del agua y la forma del valle; el registro de correcciones; un gancho de pruebas para forzar correcciones del remate y otro para sustituir el ruido del relieve (CA-05g).
- **Del render del terreno (R-06):** Terrain3D o sistema propio; cómo se pintan la capa y el fondo en un talud excavado; LOD del terreno por trozos sin costuras con la inclinación de F7 de la cámara; instanciado y distancia de corte de las plantas y los afloramientos; la mancha de arranque vista de lejos.
- **Determinismo:**
  - ruido en C# puro, sin Godot;
  - hash estable de la semilla de texto, con su normalización Unicode;
  - subsemillas por fase;
  - el mismo resultado sea cual sea el orden en que se generen las partes del mapa;
  - sin funciones trascendentes en las comparaciones (comparar tangentes precalculadas en lugar de ángulos).
- **Generación en segundo plano** con indicador de progreso y cancelación.
- **Guardado:** semilla más ediciones, o cambios por zona. Lo comparte con `mundo/terraformacion`. El agua asentada no entra en el hash del valle (hidrología admite tolerancia entre equipos).
- **Mods:** cómo un mod de datos añade sustratos o rasgos del valle.
- **Apertura del arco del meandro** (decisión del usuario, 2026-11-25): la fija el ADR de la técnica del esqueleto (spike R-01), junto con el radio y el ancho ya definidos.
- **Curva del inicio** (decisión del usuario G1, 2026-11-25): cómo se traza en la rejilla (forma, apertura y longitud en la que la terraza 1 llega al lecho, que tiene que dar cabida al rellano con su fundido) la fija el ADR de la técnica del esqueleto (spike R-01).

## Preguntas abiertas

Decididas en la revisión del 2026-11-25 (el usuario): inicio en la orilla exterior de una curva; ribera a cargo del generador (6 m y 10 plantas/ha); terrazas con caída hacia el cauce y altura en el borde del escarpe, referida al cauce más cercano; V6 con «<» y V8 con «≤»; salidas del drenaje en cauce, charca y meandros; cota mínima de salida (V18); paredes del cauce (V19); pendientes mínimas punto a punto; pieza = rellano con su fundido; solo madera, la leña no cuenta; semilla en NFC; zona de arranque = unión de dos discos; xerófilas fuera del MVP; densidad esperada ±20 % con recuento ≥ 100; contrato de datos de la vista completo; 60 s por fases con la vista; eje como polilínea; desempate en metros y luego fila y columna; meandros y ramblas con los valores propuestos; reservas iniciales fuera del MVP; hilo de agua a hidrología y render.

Abiertas (todas [PREGUNTA]):
- ~~Para hidrología (hallazgo 7 de SP-1b): caudal de primavera × k = 1,83 m³/s frente al cauce de 3 × 0,5 m.~~ Cerrada el 2026-12-01 (decisión del usuario): se acepta que el río se desborde en primavera; no se ajustan caudal, k ni la sección del cauce. Ver pregunta 17 de `agua/hidrologia`. El coeficiente de Manning del asentamiento queda como `n_manning_asentamiento` = 0,035 en hidrología (pregunta 18).
- [PREGUNTA: aplicada la recomendada — captura de la lectura visual de (b) en una sesión con ventana; ADR-0009 ya está aprobado, la captura queda como criterio de validación 6 del ADR]
- [Cerrada 2026-12-01, ADR-0009 D2] Curva del inicio: «en una curva» = radio ≤ 3000 m en el vértice del eje del valle (decisión del usuario).
- [Cerrada 2026-12-01, SP-1b] Escalones entre meandros: con la referencia en el eje del valle (regla 3) hay 0 escalones en 100 semillas. Texto anterior, conservado: el usuario acepta la referencia del cauce más cercano con este riesgo. Medir con SimCli. Con G5 las garantías de las terrazas valen en todo el valle, así que la medición tiene que mirar también CA-05c y CA-05d lejos del rellano: el remate no corrige un escalón que no sea depresión. No bloquea la aprobación mientras quede anotada así (indicación de la sesión principal, 2026-11-25). Si la medición encuentra escalones que incumplen CA-05c o CA-05d, el cambio de la referencia de altura pide una decisión del usuario y pasa por `/propagate-design-change` si la especificación ya está aprobada.
- Madera de arranque: 6 m³ se mantienen sin leña, y la pasarela y el muro gastan casi todo. Las reservas iniciales llegarán después; revisar cuando se decidan. (economía)
- Propagación pendiente en hidrología: la garantía de lectura del hilo a distancia ya está recogida como su pregunta abierta 5; cuando la cierre, `distancia_lectura_hilo_m` pasa a ella. (La de terraformación, la base del afloramiento, ya está aplicada en su T-D1.)

Decidida por el usuario el 2026-11-25 sobre el bloqueo de la revisión generacion-v (sesión generacion-d2):
- ~~Alcance de las garantías de las terrazas~~. Cerrada con la decisión G5 (opción a): las terrazas y sus escarpes siguen la geometría de la regla 3 en todo el valle, con su propio detalle local; el ruido del relieve no se les aplica (regla 4) y el remate sí puede tocarlas (regla 5). «Las terrazas en la zona del rellano» sale de la lista de piezas: de la terraza 1 solo son piezas el rellano y su escarpe en la curva del inicio. CA-05c, CA-05d y CA-05f excluyen las celdas anotadas en el registro de correcciones; la cláusula de que la ladera empiece por encima de la última terraza sale de CA-05f (la cubre el drenaje, CA-12e). CA-05g nuevo comprueba que el ruido no llega a las terrazas. V1–V20 sin cambios.
- La corrección de V9 con `w_inicio_max` (generacion-v) se mantiene: la regla del punto de inicio no cambia (decisión del usuario, 2026-11-25).

Cerrado en la revisión independiente generacion-v (2026-11-25), sin decisión nueva: la mención de `factor_trabajo_roca_macizo` junto a D4 se añade a la definición de afloramiento (regla 4), como ya lo fija terraformación.

Aplazada de forma explícita (no bloquea la aprobación):
- Quién mantiene el volumen de los afloramientos, recolección o terraformación: se decide en `produccion/recoleccion` (decisión del usuario G4, 2026-11-25). Mientras, la tabla «Datos que expone la generación» lo deja aplazado.

Decididas por el usuario el 2026-11-25 sobre los bloqueos de la revisión de generacion-r5 (sesión generacion-dec):
- ~~Inicio en la curva exterior frente a V1 y V9~~ (B1). Cerrada con la decisión G1 (opción a): la curva del inicio es parte del esqueleto del río (regla 2); en su orilla exterior la llanura se estrecha hasta 0 (la regla 4 trata `ancho_llanura_aluvial_m` como máximo); la charca va en el lecho seco o en la llanura al pie del escarpe (regla 3). F4 usa `escarpe_lecho`; V1 = `distancia_cauce_centro_max_m` + `w_inicio` (571,2 ≤ 600) y V9 usa `escarpe_lecho` (111,2 ≤ 500; corregida en generacion-v con `w_inicio_max`: 181,2 ≤ 500). Pruebas: CA-05e, CA-07a, CA-09b.
- ~~Caída de las terrazas frente al escalón~~ (B2). Cerrada con la decisión G2 (opción a): la caída neta de terrazas y rellano es `pendiente_drenaje_min_grados`; `pendiente_terraza_max_grados` y `pendiente_inicio_max_grados` solo acotan el detalle local; V20 nueva (1,31 < 4). Pruebas: CA-05f, CA-09a, CA-20.
- ~~Centro del disco de arranque de la charca~~ (B3). Cerrada con la decisión G3 (opción a): la celda de la charca más cercana al punto de inicio (regla 8). Pruebas: CA-11b.
- ~~Afloramientos para terraformación~~ (G4, en parte). Se exponen, fijas durante la partida, qué celdas son de afloramiento y la cota de su base, como ya da por hecho terraformación (su Interacción y la referencia `ref` de su F3). Pruebas: CA-08d.

Cerrado por el criterio del usuario del 2026-11-25 (sesión generacion-cri): se avisa del estado, no de la predicción, y el mundo puede sorprender.
- ~~El río se vadea~~ (recomendación de generacion-r5, opción c). No se garantiza: `profundidad_cauce_m` puede superar `profundidad_vadeable_max_m`. Sigue garantizado el cruce con pasarela (V11, reglas 2 y 4), que no depende del vadeo. Caso límite de la otra orilla; pruebas CA-12d y CA-27. (V11 quedó retirada el mismo día: ver el bloque de la sesión generacion-reg.)
- El mapa estático del agua ya no se ofrece a caminos para el aviso de dique (regla 7, Interacción). F3 sigue usando la crecida ordinaria: es una garantía del mundo, no un aviso.

Cerrado por la decisión del usuario del 2026-11-25 (sesión generacion-c2; principios: el agua no es una entidad y el juego valida la física, no el estado del agua):
- ~~Orilla seca con el río crecido~~ (pregunta de generacion-cri: si el agua cubre las orillas, ¿se sostiene la garantía de cruce?). La pasarela se puede trazar aunque haya agua; la orilla seca se define solo por la forma del terreno y el mapa estático; si hay agua, los colonos no pueden construir mientras la haya. Regla 7, V11, caso límite del río crecido; pruebas CA-12d y CA-28.
  (La «orilla seca» quedó sin efecto el mismo día: ver el bloque de la sesión generacion-fis; V11 y la garantía de cruce, en el de la sesión generacion-reg.)
- Generación no trata ninguna masa de agua como entidad: la charca inicial, los meandros abandonados, el cauce y las ramblas son formas del terreno (depresiones y lechos) que llena la simulación de hidrología. Redacción alineada en Resumen, Visión general, reglas 3, 4, 5, 7 y 8, Interacción, Datos que expone, Requisitos visuales y Casos límite, sin cambiar V1–V20 ni el contrato del asentamiento. La salida de los meandros abandonados, que se medía contra «el agua del cauce», se mide contra la orilla del cauce (forma). Pruebas: CA-07a, CA-07c, CA-12a, CA-12e y CA-28.

Cerrado por la decisión del usuario del 2026-11-25 (sesión generacion-fis; principio: las reglas solo impiden lo que impide la física):
- ~~Orilla seca~~. Se retira como concepto que condiciona dónde van los extremos de una pasarela: un extremo va donde haya terreno que lo sostenga (regla 7). La garantía de cruce se expresa con la luz y el terreno de las dos orillas (reglas 2 y 4). V11 pasa a `ancho_cauce_m` ≤ `luz_pasarela_max_m` y `ancho_rambla_max_m` ≤ `luz_pasarela_max_m` (3 ≤ 15 y 8 ≤ 15); el margen de 2 × `separacion_nodos_min_m` desaparece. La excepción de la unión con la conexión de la charca ya no afecta al cruce; queda solo para la orilla llana, porque allí la orilla de ese lado son las paredes de la conexión (regla 2). V1–V20 se siguen cumpliendo con los valores propuestos. Pruebas: CA-12a, CA-12d, CA-27 y CA-28. (V11 y la garantía de cruce quedaron retiradas el mismo día: ver el bloque siguiente.)

Cerrado por la decisión del usuario del 2026-11-25 (sesión generacion-reg; `logistica/caminos` quita `luz_pasarela_max_m` y «vado y pasarela solo en cauce u hondonada»):
- ~~Garantía de cruce por el largo de la pasarela~~. Con pilares cada `separacion_pilares_m`, cualquier cauce o rambla se cruza con una pasarela, así que generación ya no acota el ancho del cauce ni de las ramblas por la pasarela. V11 queda retirada (sin renumerar las demás); las reglas 2 y 4 conservan las orillas llanas y el tramo de cruce de las ramblas como accesos. La excepción de la boca de la conexión de la charca sigue, por forma del terreno, solo para la orilla llana. La regla 7 ya no dice que caminos use el mapa estático del agua para saber dónde se admite un vado o una pasarela. V1–V20 se siguen cumpliendo con los valores propuestos (V11 sin efecto). Pruebas: CA-12d, CA-20, CA-27 y CA-28.
- ~~Rango de `ancho_rambla_max_m`~~ (abierta por generacion-reg: el tope de 11 m salía de V11, 15 − 2 × 2). Cerrada con la decisión del usuario del 2026-11-25 (opción a, comunicada a la revisión generacion-v3): se queda en 2–11 m por legibilidad, para que la rambla se lea como surco de grava que baja al lecho (Requisitos visuales). No cambia ningún valor.

Decisión del usuario D5 (2026-12-12, Cambio admin): las orillas del canal profundo se abren en talud hacia fuera, sin relajar CA-12f ni CA-07b. El detalle de la sección (regla 2) y la retirada de V19 son la recomendada aplicada. `[PREGUNTA]` abierta: con los extremos de los rangos (2 m de hondo, `pendiente_orilla_cruce_max_grados` = 1°) el talud mediría decenas de metros y puede no caber en un `ancho_lecho_seco_m` de 60 m; comprobar al implementar con CA-23 (recomendada: si no cabe, restricción nueva de validación, a decidir por el usuario).

Cerrado en otras sesiones:
- Cerrado en la sesión «generacion-mapa» (2026-11-25), con el usuario: P4 (altura de la terraza sobre el cauce más cercano), P5 (igualdad aceptada en V8; V6 con «<»), P6 (D5 se mantiene; la garantía de lectura del hilo es de hidrología y render), P7 (1,5 afloramientos/km²), P8 (xerófilas no se talan en el MVP), P9 (densidad esperada, ±20 %, recuento ≥ 100), P10 (semilla en NFC y recortada), P11 (zona de arranque = unión de dos discos). Rangos: `ancho_ribera_m` 2–12 m, `densidad_ribera_por_ha` 2–25, `ancho_meandro_m` 3–12 m, `profundidad_rambla_m` 0,5–3 m. Pruebas: CA-05c y CA-05d con la referencia y la pendiente mínima punto a punto; CA-11c con la madera de arranque (sin leña).

Decididas en la revisión de generacion-r4 (2026-11-25, con el usuario): la ribera es un conjunto propio, fuera de la madera, el número y la densidad de arranque y de las dispersas; la madera de arranque se coloca con la especie viable de mayor madera por planta, de modo que V16 se cumple tal cual; los meandros son arcos de radio `radio_meandro_m` y ancho `ancho_meandro_m`, con `profundidad_meandro_m` bajo la llanura; la rambla tiene `profundidad_rambla_m` bajo la superficie a cada lado, a media anchura; el escarpe se comprueba punto a punto, como el drenaje. La apertura del arco del meandro, que quedó abierta, la fija después el ADR de la técnica del esqueleto (decisión del usuario, 2026-11-25; ver Pendiente de arquitectura).

Cerrado en la revisión de `/design-review` del 2026-11-25 (sesión generacion-r3), con el usuario: la franja de fundido del rellano queda fuera de la pieza y la corrige el remate; el rellano drena con caída hacia el escarpe, como las terrazas (P3); el relieve libre se recorta a `altura_max_m` antes del remate.

Decisiones de la revisión del 2026-11-23: remate explícito y acotado (D1), llanura medida por lado (D2), pendiente natural por debajo del talud de tierra (D3), afloramientos finitos (D4), hilo legible hasta `distancia_lectura_hilo_m` (D5), objetivo de madera de arranque (D6), charca tallada por debajo del cauce y salida por las celdas del cauce (D7), y agua como esté si no se estabiliza (D8). La unidad de la madera queda para `produccion/recursos-y-materiales`, y no impide implementar con la madera por planta en m³.

### Cambio admin 2026-12-30: preguntas abiertas
- `[PREGUNTA: aplicada la recomendada — V23 sigue comparando la cosecha bruta con `H_puente` sin pérdidas; que el puente se cumpla secando y con despensa se comprueba en el soak, no al arrancar]` La propuesta pedía revisar `H_puente` en recolección para contar las pérdidas, sin fijar una cifra.
