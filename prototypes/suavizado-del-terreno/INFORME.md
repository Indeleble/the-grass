<!--
PROTOTIPO — NO PARA PRODUCCIÓN
Pregunta: ¿se pueden ver rectas las diagonales (zanja, orillas, franjas de arena) sin cambiar las casillas de 2 m y sin engañar sobre lo que la simulación recorre?
Fecha: 2026-12-24
-->
# Prototipo: suavizado del terreno (que la rejilla no se vea)

2026-12-24 · Ruta Godot (proyecto propio en `godot/`, base v1.1) · unas 3 horas · sesión `r744-proto-suavizado`, sin usuario delante.

Origen: capturas `production/informes/capturas/2026-12-24-088c-*` y D37 («la rejilla nunca se ve», `production/informes/decisiones-2026-12-12.md`). Contexto leído: ADR-0017 (D2, D3, D5, D7) y «Bordes que siguen la forma dibujada» de la especificación de terraformación (sin decidir).

## Hipótesis y supuesto arriesgado

- **Hipótesis:** con las mismas casillas de 2 m por debajo, la vista puede enseñar la zanja, las orillas y las franjas de arena con bordes rectos en diagonal; se sabrá si en la captura de una zanja a 45° de una casilla de ancho no se cuenta ningún escalón y si lo que se ve no se aparta de las casillas más de una casilla.
- **Supuesto más arriesgado (probado primero):** que baste con suavizar a partir de las casillas, sin guardar la línea que dibujó el jugador. **Refutado** para lo estrecho (ver resultados).

## Qué se construyó (y qué se cortó)

Una simulación falsa de 128 × 128 casillas de 2 m: un río generado de 3 casillas de ancho con su llanura y su franja de arena (bordes en escalera, como en el juego), y cuatro zanjas dibujadas de una casilla de ancho y 1 m de fondo (a 45°, a 1:2, a 1:5 y media circunferencia; las dos primeras con 0,5 m de agua). Las casillas de cada zanja se tocan por caras, como exige el agua. Sobre esas mismas casillas, cuatro maneras de dibujar:

| Variante | Qué hace | Datos nuevos que necesita |
|---|---|---|
| **Antes** | Lo de hoy: triángulos entre centros de casilla, color mezclado entre casillas, agua por calado de casilla | — |
| **A. Suavizado desde las casillas** | Curva suave (B-spline bicúbica) sobre alturas y colores, en el sombreador. Variante «ancho»: además un desenfoque de 1,5 casillas | Ninguno |
| **B. Bordes desde la línea dibujada** | La zanja se talla y se pinta según la distancia a la línea que trazó el jugador (campo de distancias de 0,25 m, la técnica de los caminos de ADR-0017 D7). El resto, como antes | La línea dibujada, guardada |
| **A+B. Híbrida** | B para lo dibujado y A para lo generado (orillas y arena, que no tienen línea) | La línea dibujada |

En todas menos «antes», el agua se enseña donde su nivel queda por encima del terreno **que se dibuja**: agua y suelo comparten el mismo borde.

**Cortado:** Terrain3D (malla propia de 0,5 m sin niveles de detalle), texturas, sombras, obra a medias (D43), marcas y muros (D44), excavaciones de área (polígonos), cruces de zanjas, zanja que llega al río, anchos menores que la casilla. Nada de eso está probado.

**Capturas:** tomadas con `scripts/capturar.ps1` lanzando el ejecutable de Godot con ventana; están en `capturas/` (22 archivos). Yo he abierto 11 de ellas; las demás se generaron en la misma tanda sin errores pero no las he mirado una a una.

## Capturas (mismo encuadre, antes y después)

Encuadre «zanja» (la de 45°, de cerca):

| Antes | A | A ancho | B | A+B |
|---|---|---|---|---|
| ![](capturas/zanja-0-antes.png) | ![](capturas/zanja-1-A-casillas.png) | ![](capturas/zanja-1b-A-casillas-ancho.png) | ![](capturas/zanja-2-B-linea.png) | ![](capturas/zanja-3c-AB-hibrida-color-ancho.png) |

Encuadre «orilla» (río, llanura y franja de arena):

| Antes | A | B | A+B (alturas y color anchos) | A+B (solo color ancho) |
|---|---|---|---|---|
| ![](capturas/orilla-0-antes.png) | ![](capturas/orilla-1-A-casillas.png) | ![](capturas/orilla-2-B-linea.png) | ![](capturas/orilla-3b-AB-hibrida-ancho.png) | ![](capturas/orilla-3c-AB-hibrida-color-ancho.png) |

Encuadre «general»: `capturas/general-*.png`. B con malla de 0,25 m: `capturas/zanja-2-B-linea-malla025m.png`.

## Resultados

### Lo que se ve

- **A (casillas, sin desenfoque):** la zanja a 45° deja de ser una escalera, pero queda una **banda ondulada** (un bulto por casilla), no una recta. Las orillas y la arena pierden las esquinas pero **se siguen contando los escalones**.
- **A ancho (1,5 casillas):** las franjas de arena y la orilla quedan en curvas limpias, pero **la zanja de una casilla desaparece del todo** (ni surco ni agua). No sirve para lo estrecho.
- **B (línea):** la zanja queda **recta a cualquier ángulo** y la media circunferencia, redonda. Orillas y arena siguen igual que hoy: B no las toca porque no tienen línea.
- **A+B:** zanjas rectas y franjas de arena en curva limpia. La **orilla del río** sigue con escalón suave si solo se suaviza el color (`3c`); queda limpia si también se suavizan las alturas (`3b`), a cambio de que el río se vea más somero de lo que es.
- **Dientes finos de B:** con malla de 0,5 m el borde del agua de la zanja tiene dientes pequeños; con malla de 0,25 m desaparecen (cuesta el doble, ver coste).

### Cuánto se aparta lo que se ve de las casillas (`resultados/fidelidad*.txt`)

Medido en las cuatro zanjas (218 casillas, 872 m² en la simulación; 120 casillas con agua) y en el río (438 casillas con 0,60 m de calado):

| Variante | Fondo de la zanja visto más alto (media / máx.) | Casillas con agua cuyo centro se ve seco | Se ve excavado fuera de las casillas | Casillas excavadas que se ven sin excavar | Calado visto del río |
|---|---|---|---|---|---|
| Antes | 0 / 0 m | 0 de 120 | 427 m² | 4 m² | 0,60 m |
| A | 0,30 / 0,45 m | 0 de 120 | 528 m² | 0 m² | 0,48 m |
| A ancho | 0,70 / 0,85 m | **120 de 120** | 534 m² | 80 m² | 0,21 m |
| B y A+B | 0,32 / 1,02 m | **51 de 120** | 157 m² | 258 m² | 0,60 m (B) · 0,48 m (A+B) · 0,21 m (A+B con alturas anchas) |

Lectura:
- **Hoy ya hay desajuste:** la vista actual enseña excavado medio borde de casilla alrededor (427 m² de más).
- **A no miente sobre dónde, pero sí sobre cuánto:** el fondo se ve 30–45 cm más alto. Con 0,5 m de agua aún se ve; un calado menor que esa subida quedaría tapado por el suelo dibujado (deducido de la cifra; no se capturó un calado menor).
- **B miente en las esquinas de la escalera:** una línea de 2 m en diagonal toca casillas solo por una esquina; la simulación las excava enteras y les pone agua, y la vista no las enseña (51 de 120 casillas mojadas, 258 m²). A 45° la simulación guarda un 40 % más de zanja y de agua de la que se ve. El desajuste total (157 + 258 m²) es del mismo orden que el de hoy (427 m²) y nunca pasa de una casilla, pero es justo el tipo de cosa que pide decidir el usuario (ver preguntas).

### Coste medido

RTX 4070 Laptop, 1600 × 900, mapa de 256 × 256 m entero en pantalla, mediana de 400 fotogramas sin sincronía vertical (`resultados/coste-*.txt`). Tiempo de GPU del fotograma entero (terreno y agua):

| Variante | Malla | GPU, encuadre general | GPU, encuadre zanja |
|---|---|---|---|
| Antes | 2 m (la del juego) | 0,23 ms | 0,28 ms |
| Antes | 0,5 m | 0,53 ms | 0,51 ms |
| A / A ancho | 0,5 m | 0,57 / 0,57 ms | 0,53 / 0,52 ms |
| B | 0,5 m | 0,62 ms | 0,51 ms |
| A+B (las tres) | 0,5 m | 0,60 ms | 0,56 ms |
| B | 0,25 m | 1,24 ms | 1,12 ms |

- **El coste es la malla, no el sombreador:** pasar de 2 m a 0,5 m suma unos 0,3 ms; elegir A, B o A+B suma entre 0 y 0,1 ms, dentro del ruido entre tandas (el reloj de la GPU del portátil varía).
- Preparar los datos en CPU, sin optimizar: campo de distancias de 1024 × 1024 para 35 tramos, 25 ms; alturas «sin zanja» y «fondo» de las 16 384 casillas, 5–9 ms. En el juego iría por teselas como los caminos (ADR-0017 D7 midió 0,045 ms por tesela).
- **No medido:** el coste dentro de Terrain3D ni con sus niveles de detalle. La cifra vale para comparar variantes entre sí, no como presupuesto del juego.

### Qué exigiría cambiar en `src/` (estimación leyendo el código, sin tocarlo)

| | A (casillas) | B (línea) |
|---|---|---|
| Simulación | Nada | **Guardar y publicar la línea dibujada** de cada excavación (hoy el encargo se resuelve a casillas y la línea se pierde); entra en el guardado |
| Sombreador del terreno (`terrain_surface.gdshader`) | Muestreo bicúbico del color y de la altura | Leer un campo de distancias y tallar y pintar con él (ya lo hace para caminos según ADR-0017 D7) |
| Subida de datos (`TerrainBlockImages`, `TerrainUploader`) | Solo para el desenfoque ancho: cada bloque necesita un margen de sus vecinos | Teselas de distancia por trozo, como `RoadTileTextures`; y las alturas «sin zanja» y «fondo» |
| Agua (`water_surface.gdshader`) | Enseñar el agua contra el terreno dibujado, no contra el calado por casilla | Igual |
| Malla | **Más vértices que uno por casilla** cerca de la cámara (0,5 m; 0,25 m para B sin dientes). Con Terrain3D no está comprobado cómo | Igual |
| Lo que se apoya en el suelo | `TerrainHeightSampler` (bilineal) dejaría de coincidir con lo dibujado | Igual |
| Decisiones escritas | — | ADR-0017 D5 dice que la acequia es una malla aparte; tallar en el sombreador es otra vía y pide nota o ADR |

### Qué no resuelve cada una

- **A:** no da rectas: ondas en lo estrecho y escalones suaves en lo ancho; el desenfoque que limpia la arena borra la zanja. Sube el fondo visible.
- **B:** nada de lo generado (orillas, arena). Las casillas de esquina que la simulación excava y la vista no enseña. Qué pasa con la línea si después se excava encima, se rellena o cambia el terreno por otra causa. Excavaciones de área, obra a medias, cruces: sin probar.
- **A+B:** hereda lo de B para lo dibujado; la orilla del río solo queda limpia suavizando también las alturas, y entonces el río se ve más somero (0,21 m de 0,60 m con 3 casillas de ancho; un río más ancho perdería menos, sin medir).

## Observaciones (debrief)

Nadie ha mirado el prototipo: no hay respuestas del usuario. Las frases de «lo que se ve» son mías, a partir de las capturas que abrí.

## Veredicto: PROCEED — A+B adoptado (decisión del usuario, 2026-12-24)

**Zanja estrecha (decisión del usuario, 2026-12-24, tras la segunda vuelta):** «Pasamos a acequias». Una zanja de menos de 2 m es la **acequia de ADR-0020** (canal en las caras, sin bajar la casilla), sin estudio de casillas de 1 m.

Respuesta literal del usuario tras la primera vuelta: «Quiero las dos técnicas e incluso perfeccionarlo y probar a ver si conseguimos zanjas de 0,5 m o ver hasta donde llegamos». La segunda vuelta (más abajo) es ese perfeccionamiento. De ella el usuario ha decidido la zanja estrecha (arriba); las variantes de dibujo (pintada o tallada, ensanchado, orilla) siguen **sin decidir**.

**Recomendación de la primera vuelta (la que el usuario adoptó):** **A+B**. La línea dibujada para todo lo que traza el jugador (misma técnica de campo de distancias que los caminos) y suavizado desde las casillas para lo generado, con el color suavizado ancho y las alturas con la curva suave sin desenfoque. Motivos: es la única que da rectas en la zanja; A sola no cumple D37 y A ancho borra la zanja; el coste lo marca la malla y es igual para todas.

## Qué se aprende para el diseño

- Suavizar casillas no basta para D37 en nada que mida una o dos casillas: **hace falta conservar la línea dibujada**.
- Una zanja «de una casilla» en diagonal ocupa en la simulación un 40 % más que su ancho nominal. Mientras la vista la enseñe recta y de 2 m, habrá casillas con agua que no se ven.
- El agua debe recortarse contra el terreno que se dibuja; si se recorta contra las casillas, vuelve la escalera aunque el suelo esté liso.
- Lo ancho y generado (arena) admite un suavizado amplio sin engaño apreciable (el borde se mueve menos de una casilla); lo que tiene fondo y agua (río) no, porque pierde calado a la vista.

## Preguntas abiertas

- Resuelta: A+B (usuario, 2026-12-24).
- `[PREGUNTA]` Casillas de esquina: ¿se acepta que la simulación tenga agua en casillas que la vista no enseña (hasta una casilla), se ensancha lo que se ve en las diagonales, o se cambia cómo se pasa la línea a casillas? Es diseño de terraformación, no de dibujo.
- `[PREGUNTA]` Orilla del río: ¿color suave y escalón leve (`3c`), u orilla limpia y río que se ve más somero (`3b`)? Otra vía sin probar: que el generador publique el contorno del río y de la arena como una línea más.
- `[PREGUNTA]` ¿La línea dibujada se guarda para siempre con el terreno, y qué la borra (rellenar, excavar encima, erosión)?
- `[PREGUNTA]` Cómo conseguir más vértices cerca de la cámara con Terrain3D 1.1.0: pregunta técnica, pide `/spike` antes de cualquier historia.

## Segunda vuelta (2026-12-24): A+B perfeccionado y zanjas estrechas

Unas 3 horas más, misma sesión, sin usuario delante. Capturas en `capturas/v2/` (69) y medidas en `resultados/v2/`; las de la primera vuelta no se han tocado. **He abierto 15 de las 69 capturas**; el resto salió de la misma tanda sin errores, sin mirarlas una a una. De las que cito, no he abierto la versión final de `p1-borde-2`, `p1-orilla-1`, `p1-zanja-1`, las dos `…-0-antes` ni las de 1,5 m: de las dos primeras vi una prueba previa con la misma configuración salvo el perfil redondeado de la zanja. Se repiten con `scripts/capturar-v2.ps1`.

Decisiones del usuario que recoge esta vuelta:
- **A+B adoptado** (cita en el veredicto).
- **Orden de preferencia para la zanja estrecha** (transmitida por la sesión principal el 2026-12-24, literal): «Si no funciona para las acequias creo que se contemplaba otra técnica en la que no se excava realmente el terreno y se usa solo una malla que es capaz de simular el transporte de agua pero primero intentar excavar terreno y después si no los trucos que mantengan la simulación y un aspecto visual aceptable».

### 1. Qué se ha perfeccionado («A+B v2»)

| Defecto de la primera vuelta | Qué se ha cambiado | Resultado |
|---|---|---|
| Dientes finos en el borde del agua | El agua se pinta en el propio sombreador del terreno, píxel a píxel, con la misma fórmula del suelo. Antes eran dos mallas que se cruzaban y el borde dependía de la malla | Borde del agua **recto**. Comparar `p1-borde-0-primera-vuelta.png` con `p1-borde-2-v2-pintada-malla2.png` |
| Escalón leve de la orilla y río más somero | El río ya no se suaviza desenfocando alturas. Se desenfoca la **mancha de casillas de cauce** y la orilla se pone donde esa mancha vale la mitad; a un lado tierra lisa, al otro el fondo real | Orilla en curva limpia y **calado visto 0,56 m de 0,60 m** (antes 0,48 con escalón, o 0,21 con orilla limpia). Ver `p1-orilla-1-v2-tallada-malla05.png` frente a `orilla-3c-…png` de la primera vuelta |
| Agua de las casillas de esquina que no se ve | Opción «ensanchada»: la zanja en diagonal se dibuja tan ancha como su escalera de casillas (hasta 2,8 m a 45°) | Se ve el **103 % de lo excavado y el 85 % del agua** (sin ensanchar, 75 % y 64 %; hoy el juego enseña el 56 % del agua). El centro de las casillas de esquina queda justo en el borde del agua, no dentro. Ver `p1-zanja-4-v2-ensanchada.png` |
| (nuevo) Sombreado | El relieve de la zanja se calcula por píxel, no por vértice | La zanja se lee como zanja aunque la malla no tenga vértices dentro |

Necesita un dato que la primera vuelta no pedía: saber qué casillas son **cauce** (aquí, las que el generador hizo río). `[PREGUNTA]` si la partida ya lo publica o hay que deducirlo.

**Hallazgo principal: con v2 la malla fina deja de hacer falta para que se vea bien.** Hay dos maneras de dibujar la zanja:
- **Pintada** (malla de 2 m, la del juego hoy; la malla no se hunde, la zanja es color, sombreado y agua por píxel): bordes rectos a cualquier ancho y distancia. No tiene relieve real: con la cámara muy rasante no se vería el hueco (no capturado a ras de suelo).
- **Tallada** (la malla se hunde de verdad): tiene relieve, pero el borde de la orilla sale con **festones** de cerca con malla de 0,5 m y de 0,25 m (`p1-borde-1…` y `p1-borde-3…`), y por debajo de 2 m de ancho se rompe (ver punto 2).

Esto rebaja el riesgo de Terrain3D: la versión pintada solo exige cambiar el sombreador, no añadir vértices. **No lo he comprobado sobre Terrain3D** (no se puede sin montar el complemento con datos reales o tocar `src/`); sigue siendo un riesgo, ahora menor, y lo cierra un `/spike` corto.

### 2. Zanjas estrechas: hasta dónde se llega

Escena nueva con cuatro casos (diagonal a 45°, quiebro, cruce y llegada al río), todos con agua, en anchos de 2, 1,5, 1 y 0,5 m. Por debajo sigue habiendo casillas de 2 m excavadas enteras, como hoy. Encuadres: `normal` (150 m, la distancia inicial de la cámara del juego), `media` (80 m) y cuatro de cerca (22–30 m).

**Qué se ve:**

| Ancho | Pintada, malla 2 m | Tallada, malla 0,5 m | Tallada, malla 0,25 m |
|---|---|---|---|
| 2 m | Recta | Recta, festón leve de cerca (`p2-c-cruce-w2-tallada-malla05.png`) | sin capturar a este ancho en la escena 2 |
| 1,5 m y 1 m | 1 m: recta, quiebro limpio (`p2-c-quiebro-w1-pintada-malla2.png`). 1,5 m: capturada, sin mirar | sin mirar | sin mirar |
| 0,5 m | **Recta de cerca y a media distancia** (`p2-c-diagonal-w05-…`, `p2-c-cruce-w05-…`, `p2-media-w05-…`). A 150 m es una línea de 1–2 píxeles que se ve **punteada** (`p2-normal-w05-pintada-malla2.png`) | **Rota: zigzag** (`p2-c-diagonal-w05-tallada-malla05.png`) | **Sigue en zigzag** (`p2-c-diagonal-w05-tallada-malla025.png`) |

- A 150 m la de 1 m también se ve fina y algo punteada en algún tramo (`p2-normal-w1-pintada-malla2.png`); es falta de píxeles, no de técnica: pide un grosor mínimo en pantalla o un suavizado de bordes, sin probar.
- La llegada al río funciona (`p2-c-rio-w05-pintada-malla2.png`); el agua de la zanja se mete un poco río adentro como una raya más clara. Defecto menor, sin arreglar.
- Tallar en la malla del terreno una zanja más estrecha que unas 4 veces el paso de la malla no funciona. Para relieve real en lo estrecho haría falta una malla que siga la línea, que es justo lo que ya dice ADR-0017 D5.

**(a) Que se VEA de 0,5 m con casillas de 2 m: cuánto engaña.** Medido en la escena (250 casillas excavadas enteras, 1.000 m³ de tierra y 518 m³ de agua en la simulación; `resultados/v2/fidelidad-escena2-*.txt`):

| Ancho que se ve | Tierra que se ve excavada | Agua que se ve | La simulación excava y guarda |
|---|---|---|---|
| 2 m | 75 % | 64 % | 1,3 y 1,6 veces lo que se ve |
| 1,5 m | 56 % | 48 % | 1,8 y 2,1 veces |
| 1 m | 38 % | 32 % | 2,7 y 3,1 veces |
| **0,5 m** | **20 %** | **17 %** | **5 y 6 veces** |

En llano: una zanja que se ve de 0,5 m sobre casillas de 2 m **cuesta excavar cinco veces más de lo que parece, guarda seis veces más agua, y el agua corre por ella como por un canal de 2 m** (más lenta y más cantidad de la que el dibujo promete; ADR-0001 midió que una acequia tallada en la casilla llega un 40–80 % más tarde y almacena 1,4–1,8 veces más). Además ocupa la casilla entera para sembrar o construir aunque se vea un hilo. Es un engaño grande; no lo recomiendo como solución, solo como apaño temporal.

**(b) Qué haría falta para que la simulación la trate de verdad como de 0,5 m.** En el orden que pide el usuario. Los costes son **estimaciones mías a partir de los ADR, no medidas** de este prototipo:

1. **Excavar de verdad con casillas más finas en todo el mapa.** Con casilla de 1 m: 4 veces más casillas (16 millones en 4 km) y el agua unas 8 veces más cara (4 de casillas por 2 de pasos más cortos). Con 0,5 m: 16 veces más casillas (64 millones) y el agua unas 64 veces más cara. Toca ADR-0008 D1 (casilla de 2 m, aprobado), el presupuesto del agua de ADR-0001, memoria, guardado y todo lo que cuenta casillas. Riesgo: muy alto; el agua ya va justa en tormenta con 2 m. La vista no cambia: sería la misma técnica A+B a otra escala.
2. **Excavar de verdad solo donde hay zanja** (rejilla fina local dentro de las casillas afectadas). Sin precedente en el proyecto: dos resoluciones en el agua, en el guardado y en el dibujo. Coste sin estimar con seriedad; riesgo alto. Pediría un `/spike` propio.
3. **Excavar la tierra justa y llevar el agua por un canal dentro de la casilla.** La casilla no baja entera; se cobra solo el volumen de una zanja de 0,5 m y el agua va por un canal estrecho en los bordes de la casilla. La parte del agua **ya está decidida y medida**: es la acequia de ADR-0001 D7 y ADR-0020 (canal de 0,5 o 1 m en las caras, error ≤ 1,3 % frente al canal real, coste +1,4 a +3 % con 40 km de acequias). Lo que faltaría decidir es si trazarla mueve tierra y cuesta trabajo como una excavación `[PREGUNTA]`.
4. **La acequia tal como está prevista** (ADR-0020 y ADR-0017 D5): no se excava el terreno; canal en las caras para el agua y una malla aparte, o la zanja pintada de este prototipo, para verla. Tiene épica e historias (`production/epics/obras-hidraulicas.md`, 001–017) y un prototipo de aspecto sin construir (`prototypes/aspecto-acequia/`), del que esta vuelta adelanta parte.

**Recomendación (sin decidir):** la zanja de menos de 2 m **ya existe en el diseño y se llama acequia**; no hace falta inventar nada. Propongo la 3 (que es la 4 más cobrar la tierra movida), con la zanja excavada de terraformación en 2 m o más. Si el usuario quiere agotar antes la vía de excavar de verdad, lo honrado es un `/spike` que mida el agua con casilla de 1 m antes de tocar ningún ADR; mi previsión es que no cabe en el presupuesto.

### 3. Coste por ancho

Misma máquina y método que la primera vuelta (RTX 4070 Laptop, 1600 × 900, mediana de 400 fotogramas, tiempo de GPU del fotograma entero), escena 2:

| Variante | Malla | A 150 m | De cerca |
|---|---|---|---|
| Antes (el juego hoy) | 2 m | 0,26 ms | 0,28 ms |
| A+B de la primera vuelta | 0,5 m | 0,68 ms | 0,54 ms |
| **v2 pintada** | **2 m** | **0,42 ms** | **0,45 ms** |
| v2 tallada | 0,5 m | 0,92 ms | 0,81 ms |
| v2 tallada sin sombreado por píxel | 0,5 m | 0,77 ms | 0,68 ms |
| v2 tallada | 0,25 m | 1,98 ms | 1,71 ms |

- **El ancho no cambia el coste:** 2 m y 0,5 m dan lo mismo (0,415 y 0,417 ms). Lo que cuesta es la malla.
- La v2 pintada cuesta 0,16 ms más que el juego de hoy y **menos que la A+B de la primera vuelta**, porque no necesita malla fina.
- Campo de distancias: a 0,25 m por punto basta para 0,5 m de ancho (se capturó también a 0,125 m; no he abierto esas dos capturas para comparar).
- No medido: dentro de Terrain3D, ni con texturas, sombras o antialiasing.

### Qué mirar en cada captura (`capturas/v2/`)

| Captura | Qué mirar |
|---|---|
| `p1-borde-0-primera-vuelta.png` → `p1-borde-2-v2-pintada-malla2.png` | El borde del agua: de dientes a recto |
| `p1-borde-1-v2-tallada-malla05.png`, `p1-borde-3-v2-tallada-malla025.png` | Los festones de la orilla cuando la malla se hunde de verdad |
| `p1-orilla-1-…` y `p1-orilla-2-…` frente a `../orilla-3c-…png` | La orilla del río sin escalones y con su fondo; ¿gusta la orilla tan redondeada? |
| `p1-zanja-4-v2-ensanchada.png` frente a `p1-zanja-1-…` | La zanja diagonal más ancha para enseñar toda el agua: ¿se acepta que una zanja «de 2 m» se vea de 2,8 m en diagonal? |
| `p2-normal-w2…`, `w15`, `w1`, `w05` (pintada) | Los cuatro anchos a la distancia normal: hasta cuál se lee como zanja |
| `p2-c-diagonal-w05-pintada-malla2.png` frente a `…-tallada-malla05.png` | 0,5 m pintada (recta) frente a tallada (zigzag) |
| `p2-c-cruce-w05-…`, `p2-c-quiebro-w1-…`, `p2-c-rio-w05-…` (pintadas) | Cruce, quiebro y llegada al río |
| `p2-normal-0-antes.png`, `p2-c-diagonal-0-antes.png` | La misma escena dibujada como hoy |

### Preguntas para el usuario (segunda vuelta)

- `[PREGUNTA: aplicada la recomendada, pintada]` ¿Vale la zanja **pintada** (sin relieve real, bordes perfectos, malla de hoy), o se quiere relieve de verdad aunque exija una malla propia a lo largo de la línea?
- `[PREGUNTA]` Casillas de esquina: ¿ensanchar la zanja en diagonal para enseñar toda el agua (se ve hasta 2,8 m), o dejarla de 2 m y aceptar que se ve el 64 % del agua?
- Resuelta: zanja de menos de 2 m = acequia de ADR-0020, sin `/spike` de casillas de 1 m (usuario, 2026-12-24: «Pasamos a acequias»).
- `[PREGUNTA]` Si es acequia: ¿trazarla mueve tierra y cuesta trabajo como una excavación? Hoy ADR-0020 no baja la casilla.
- `[PREGUNTA]` ¿Vale la orilla del río tan redondeada, y publica ya la partida qué casillas son cauce?
- `[PREGUNTA]` A 150 m una zanja de 0,5 m es un hilo punteado: ¿grosor mínimo en pantalla, o se acepta que de lejos casi no se vea?
- Siguen abiertas de la primera vuelta: si la línea dibujada se guarda para siempre y qué la borra; y el `/spike` de Terrain3D (ahora solo para comprobar el sombreador, no la malla fina).

## Destino

A+B adoptado y zanja estrecha = acequia (usuario, 2026-12-24). **El Destino no está completo:** S1–S6 y S8 no tienen historia ni épica aplazada que les corresponda (`render-del-terreno-y-camara` está Lista y `terraformacion` Congelada; no hay ninguna aplazada de suavizado del terreno). Quedan como «Sin destino» hasta que la principal decida dónde van.

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| S1 | Lo dibujado se enseña a partir de la línea dibujada, con campo de distancias por teselas | `docs/40-decisiones/adr-0017-render-del-terreno.md` D5 y D7 (nota o ADR nuevo); `docs/10-sistemas/mundo/terraformacion/especificacion.md:621` «Bordes que siguen la forma dibujada» | `production/epics/render-del-terreno-y-camara.md` | — | Sin destino (adoptada; falta épica aplazada o historia) |
| S2 | La simulación guarda y publica la línea dibujada de cada excavación | `docs/10-sistemas/mundo/terraformacion/especificacion.md:621` | `production/epics/terraformacion.md` | — | Sin destino (adoptada; falta épica aplazada o historia) |
| S3 | Lo generado se suaviza desde las casillas: color ancho; el cauce, por la mancha de casillas de cauce desenfocada (v2), no desenfocando alturas | `docs/40-decisiones/adr-0017-render-del-terreno.md` D3 (pintura del terreno) | `production/epics/render-del-terreno-y-camara.md` | — | Sin destino (adoptada; falta épica aplazada o historia) |
| S4 | El agua comparte borde con el terreno dibujado; en v2 se pinta por píxel con la misma fórmula del suelo | `docs/40-decisiones/adr-0017-render-del-terreno.md` D5; render del agua | `production/epics/render-del-terreno-y-camara.md` | — | Sin destino (adoptada; falta épica aplazada o historia) |
| S5 | Parámetros propuestos para `data/` (presentación): desenfoque del color 1,5 casillas; desenfoque de la mancha de cauce 1,2 casillas y media anchura de orilla 0,12; fondo y boca de la zanja al 35 % y 65 % de su ancho a cada lado del eje; campo de distancias a 0,25 m | `docs/40-decisiones/adr-0017-render-del-terreno.md` D3 y D7 | `production/epics/render-del-terreno-y-camara.md` | — | Sin destino (`[PREGUNTA]` valores orientativos) |
| S6 | Casillas de esquina: ensanchar lo dibujado en diagonal o aceptar agua que no se ve | `docs/10-sistemas/mundo/terraformacion/especificacion.md:621` | `production/epics/terraformacion.md` | — | Sin destino (`[PREGUNTA]`; solo afecta ya a zanjas de 2 m o más) |
| S7 | Suavizado solo desde las casillas (A sola) como solución de D37 | — | — | — | D — motivo: no da rectas y el desenfoque que limpia la arena borra la zanja de una casilla |
| S8 | Más vértices cerca de la cámara con Terrain3D | `docs/40-decisiones/adr-0017-render-del-terreno.md` D6 | `production/epics/render-del-terreno-y-camara.md` | — | Sin destino (`[PREGUNTA]` pintada o tallada en zanjas de 2 m o más; la pintada no pide más vértices, solo un `/spike` corto del sombreador sobre Terrain3D) |
| S9 | Zanja pintada por píxel (color, sombreado y agua) en lugar de hundir la malla | `docs/40-decisiones/adr-0017-render-del-terreno.md` D5 (hoy dice malla aparte: pide nota o ADR); para la acequia es la opción A de `prototypes/aspecto-acequia/README.md` | `production/epics/obras-hidraulicas.md` | — | B — épica aplazada: obras-hidraulicas (fila AA; `[PREGUNTA]` pintada o malla, sin decidir) |
| S10 | La zanja de menos de 2 m es la acequia de ADR-0020 (canal en las caras), no una excavación de casillas | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D1 y D2; `docs/40-decisiones/adr-0001-metodo-del-agua.md` D7 | `production/epics/obras-hidraulicas.md` | 001, 003–006, 009, 012–017 (la 017, ver la acequia y su agua, bloqueada por `prototypes/aspecto-acequia/`) | A (usuario, 2026-12-24: «Pasamos a acequias») |
| S11 | Excavar de verdad con casillas más finas (1 m o 0,5 m) | `docs/40-decisiones/adr-0008-rejilla-del-terreno.md` D1 | — | — | D — motivo: el usuario pasa a acequias sin estudio de casillas de 1 m (2026-12-24) |
| S12 | Tallar en la malla del terreno zanjas de menos de 2 m | — | — | — | D — motivo: zigzag con malla de 0,5 m y de 0,25 m (capturas `p2-c-diagonal-w05-tallada-*`) |

## Notas para la principal

- Base copiada: v1.1 (`BASE-VERSION.txt`). Se quitó `TerrainView.cs` de la copia. Sin propuestas de cambio para `prototypes/base/`.
- **No se ha editado `prototypes/indice.md`:** falta la fila de `suavizado-del-terreno` (veredicto PROCEED, A+B adoptado por el usuario el 2026-12-24; Destino incompleto).
- `prototypes/aspecto-acequia/` (sin construir, bloquea la historia 017 de obras hidráulicas): esta segunda vuelta responde solo en parte (pintada, la de 0,5 y 1 m se ve recta de cerca y a media distancia; tallada en la malla del terreno no), sin probar curvas de radio 2 m ni agua por celda con escalones, y sin juicio del usuario: la 017 sigue bloqueada.
- Repetir las capturas: `pwsh -NoProfile -File prototypes\suavizado-del-terreno\scripts\capturar.ps1` (primera vuelta, unos 2 minutos) y `…\scripts\capturar-v2.ps1` (segunda, unos 6 minutos). Abren ventanas de Godot y las cierran solas.
