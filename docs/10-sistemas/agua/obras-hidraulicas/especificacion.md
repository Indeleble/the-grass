---
titulo: Obras hidráulicas
sistema: agua/obras-hidraulicas
estado: aprobado
fecha: 2026-11-30
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
  - docs/20-arquitectura/agua-nucleo.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/agua/riego/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/construccion/obras/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
---

# Obras hidráulicas

## Resumen

Lo que la colonia construye para **conducir, regular, extraer y elevar** el agua sin cambiar la forma de las celdas del terreno: **acequias** (canales de 0,2–1 m de ancho y de hondo en las caras de las celdas, D7 del ADR-0001), **compuertas** que las abren o cierran, **pozos** que sacan agua del acuífero y **shadufs** que suben agua a mano a una cota más alta, con el trabajo de un colono. No tienen física propia: cada obra le da a hidrología un dato (un canal en una cara, una extracción) y el agua responde con sus reglas. Los diques y las presas **no** son obras hidráulicas: son muros y rellenos de `mundo/terraformacion`. Cisternas, norias, bombas y tuberías quedan aplazadas (pregunta 1).

> **Referencia rápida** — Capa: `Funcionalidad` · Prioridad: `MVP` (acequia, compuerta, pozo y shaduf) · Depende de: `agua/hidrologia, mundo/terraformacion, construccion/obras, partida/tiempo` · Dependen de él: `agua/riego, colonos/necesidades, interfaz/herramientas-de-trazado, produccion/mineria (desagüe, aplazado)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §4 Terreno y agua: canales, diques, pozos y cisternas; el agua sigue la gravedad y nada sube sin infraestructura; las herramientas de trazado de canales son parte fundamental del juego.
- B: water, «Canales y Acequias», «Embalses y Diques», «Pozos», «Norias y Shadufs», «Cisternas», «Tuberías» (cobertura al final, en «Referencias cruzadas»).
- ADR-0001 (aprobado): D3 (obstáculos de cota elevada), D4 (agua en enteros de 0,1 L), D7 (acequias de 0,2–1 m como canal en las caras; nota del 2026-12-29), D16; `agua-nucleo.md` §6 (canal de cara) y §8 (`ChannelEdits`).
- `agua/hidrología`, reglas 1, 12 y 15 y F5: la gravedad, las extracciones y aportes, y los pozos aplazados a este documento (W9 a).

## Visión general

El jugador traza una acequia desde el río (o desde un pozo, o desde un shaduf) hasta donde quiere el agua. Los colonos la excavan por tramos (`construccion/obras`); al terminar cada tramo, hidrología recibe el canal de esas caras y el agua que haya en cualquiera de sus puntas, si su superficie queda por encima de la solera, empieza a entrar sola. Una compuerta sobre una cara deja pasar todo, la mitad o nada. Un pozo, excavado hasta el agua del subsuelo, deja que los colonos saquen agua del acuífero sin que haya río; si hay demasiados pozos en un tramo, lo vacían. Un shaduf sube agua a mano del río a una acequia más alta, y cada metro que sube cuesta más trabajo.

**Frontera con los vecinos** (decisión de esta especificación; las alternativas, en las preguntas):

| Qué | Dueño | Aquí |
|---|---|---|
| La física del agua: caudal, lámina, infiltración, acuífero, crecidas | `agua/hidrologia` y el solver (ADR-0001) | Solo se le dan canales de cara y extracciones; no se calcula el caudal |
| El relieve: celdas más bajas o más altas, muros, rellenos, zanjas de **2 m o más** | `mundo/terraformacion` | Un dique, una presa, un bancal o un canal de 2 m o más es terraformación; aquí no hay tipo «dique» |
| Qué canal estrecho (acequia de 0,2 a 1 m, D7; menos que la celda) hay en cada cara, con su solera, y compuertas, pozos y shadufs | **esta especificación** | — No existe un canal intermedio entre 1 m y la celda de 2 m: o es acequia (≤ 1 m) o es zanja de terraformación |
| Cómo se ejecuta la construcción: tramos, colonos, material, orden | `construccion/obras` | Se usa su contrato sin cambiarlo |
| Cómo llega el agua a los cultivos (a mano o por las acequias) | `agua/riego` | Las acequias y los pozos son su infraestructura; el riego no es un objeto |
| Beber y acarrear | `colonos/necesidades` | El pozo y el agua visible son sus fuentes |
| Pasarelas sobre una acequia | `logistica/caminos` | Sin drenaje: sin alcantarillas ni badenes (regla 10) |

Un **canal de 2 m o más** es una excavación de terraformación (zanja, sin marca, como cualquier terreno). Una **acequia** es siempre más estrecha que la celda (D7): subresolución, así que no baja la celda.

## Fantasía del jugador

Traza una línea tenue desde el arroyo hasta el borde del campo, los colonos abren la zanja tramo a tramo y, cuando cierran el último tramo junto al agua, esta entra sola y recorre el surco hasta el campo. Con una compuerta decide cuándo llega y con un pozo, el primer verano sin arroyo, sabe que aún hay agua bajo los pies. Sube agua con un shaduf al bancal alto y ve que cada colono solo da para un huerto: la escala de lo que se puede regar a mano es real.

Momento de referencia: el agua entra en la acequia al terminar el último tramo, sin que nadie la ordene (pilar 2).

## Diseño detallado
### Reglas

1. **Qué es una obra hidráulica.** Un objeto construido sobre el terreno que no cambia la cota de ninguna celda (excepto el pozo, que ocupa una celda). Cuatro tipos en el MVP, declarados en `data/` con sus parámetros e identificadores estables; el contenido de cada tipo es de datos, no de código (`CLAUDE.md`):
   - **Acequia:** una curva libre trazada por el jugador, que para el agua es una secuencia de caras de celda contiguas con canal (reglas 2 y 3). Puede llevar **pared** donde el terreno queda por debajo (regla 3; decisión del usuario, 2026-12-31).
   - **Compuerta:** un elemento que se coloca **a través** de la acequia, para frenar el agua, o **en su borde**, para sacarla al campo (decisión del usuario, 2026-12-31).
   - **Pozo:** una excavación vertical en una celda.
   - **Shaduf:** una máquina manual en la orilla, con una celda de toma y una de descarga.
   El juego trae dos tipos: de **tierra** y de **piedra**. La de piedra pierde menos agua por el camino, a cambio de piedra y trabajo; la de tierra infiltra más y cría verde en su orilla (decisión del usuario, 2026-12-31). El ancho y el hondo los elige el jugador (regla 3). Los mods de datos pueden añadir tipos de acequia (rangos de ancho y de hondo) dentro de los rangos de validación; los de código usan comandos.

2. **El canal vive en las caras (ADR-0001 D7; `agua-nucleo.md` §6).** Cada cara de acequia tiene `ancho` (de 0,2 a 1 m, elegido por el jugador dentro del rango de su tipo), `solera` (cota del fondo) y **largo** L: una parte igual `T/n` del largo T del trazo entre sus n caras (F1; ADR-0020, D2). **La obra visible sigue la curva trazada; el agua se mueve por las celdas.** La cota de ninguna celda cambia. El agua del canal es agua de las celdas: no hay almacén aparte. Hidrología recibe el canal como `ChannelEdits` en la fase 1 del paso siguiente al fin del tramo (hidrología, regla 15); no valida ni rechaza por el estado del agua.

3. **Trazado y solera (la herramienta, F1).** El jugador traza una **curva libre**, con la misma libertad que un camino (puntos, rectas y arcos tangentes, trazo libre suavizado, guías: `interfaz/herramientas-de-trazado/extension.md`, reglas 30 y 32; geometría en milímetros de ADR-0016), con el **radio mínimo de curva de su tipo** (`radio_curva_min_acequia_m`). La curva se resuelve a una cadena 4-conexa de caras (en escalera) en la que cada cara lleva una **parte igual `T/n` del largo del trazo**, sin largo mínimo ni fusión de caras (para el cálculo del agua, una cara más corta que 1 m cuenta como 1 m: ADR-0020, nota del 2026-12-29); el enlace en diagonal sigue apagado (el cálculo es de ADR-0020, D2). Un trazo se reparte entero: una acequia con **soleras fijadas en puntos intermedios es un solo trazo** (las soleras fijadas son alturas de sus puntos y F1 corre entre ellas); solo un tipo, un ancho o un hondo distinto es otro trazo. (decisión del usuario, 2026-12-03; ancho y hondo, 2026-12-29) Para cada cara, la herramienta propone una solera: parte de la punta con el terreno más alto (en empate, la que menos excave; después, la de menor índice), baja hacia la otra con la pendiente elegida por metro de trazo y nunca sube en esa dirección (F1). No depende de por dónde se empezó a dibujar. **A nivel** (un botón), todo el fondo queda a la cota más baja (con pared, a la de la punta más baja); sale ya puesto si la acequia solo se abre a un río o a una zanja por su punta baja, y el jugador lo cambia cuando quiera. El agua corre hacia donde su superficie baja, en cualquiera de los dos sentidos (decisión del usuario, 2026-12-31). Sin pared, además baja con el terreno. Con pared, solo baja con la pendiente (decisión del usuario, 2026-12-31). La pendiente por defecto es 0 (`pendiente_trazado_defecto`): **fondo plano**, y el jugador la inclina con botones (decisión del usuario, 2026-12-29). También puede fijar la solera de un punto. **Física, no reglas:** con fondo plano el agua se mueve por la pendiente de su propia superficie, más despacio cuanto más larga es la acequia; si el terreno sube, la solera no sube con él y el corte es más profundo (más coste); si la solera queda por encima de la superficie del agua, el agua no entra; si baja con el terreno, va más rápido. La herramienta enseña el perfil mientras se traza (un cálculo de la herramienta, no una predicción del mundo) y nada más.
   - **Ancho, hondo y toma** (decisión del usuario, 2026-12-29). El jugador elige con botones el ancho y el hondo, cada uno de 0,2 a 1 m (por defecto, 0,5 × 0,5 m). El hondo se mide **desde el terreno por el que corre la acequia**. **Boca:** donde la acequia se abre a un hueco (una zanja excavada o el cauce) cuenta el terreno de la orilla, no el fondo del hueco. No hay regla que permita o prohíba tomar agua: entra si la superficie del origen queda por encima de la solera en la boca, y entra más cuanto más la supere. El trazo se recorta en la boca: no se excava acequia dentro del hueco. **Si el trazo cruza un hueco, son dos acequias:** la primera vierte en él y la segunda recibe cuando el agua del hueco llega a su solera. Con los botones «toma» el jugador sube o baja solo la solera de la cara del lado alto (de `profundidad_toma_min_m` al tope constructivo; por defecto, igual al hondo, con dos excepciones: la acequia que nace de un cambio de ancho o de hondo, que en el punto que comparten no queda más alta que la anterior, y la que continúa por una punta una acequia ya construida; decisión del usuario, 2026-12-31): más alta, deja un umbral en esa punta; más baja, hunde toda la acequia, porque la solera nunca sube desde ahí. A nivel, la toma no se usa.
   - **Continuar una acequia construida** (decisión del usuario, 2026-12-31). Si la acequia nueva sigue por una punta a una ya construida, iguala su fondo con el de la vieja en la unión, sin escalón que corte el paso en un sentido. Una rama a media acequia sigue con su propio hondo.
   - **Desagüe de los extremos** (decisión del usuario, 2026-12-29). Una acequia desagua hacia cualquier terreno más bajo que su fondo, **natural o excavado**: ladera, valle, cauce, zanja, explanada o bancal. Si una celda que toca el extremo tiene el terreno (o el muro que lleve encima) por debajo de la solera, ese lado está **abierto** y el agua sale a la altura del fondo, sin tener que subir hasta el terreno. Si está a la altura de la solera o más alta, hace de tapón y el agua solo sale al rebosar.
     - **Qué celdas cuentan:** las que comparten un lado con la última celda de la acequia; ni las diagonales ni las que están a una celda de distancia. Vale para los dos extremos, y para la celda de una esquina hacia sus lados de fuera. En un tramo recto la pared aguanta aunque la ladera baje al lado. Solo se abre donde el jugador coloca una compuerta de borde (regla 6; decisión del usuario, 2026-12-31). Donde sigue otra acequia manda su canal, y una boca ya está abierta por su cara. `[PREGUNTA: aplicada la recomendada: esquina es un giro de verdad; los escalones con los que la rejilla representa una diagonal o una curva abierta no cuentan, o una acequia en diagonal por una ladera perdería agua en cada celda]`
     - **Es física, no obra:** se mira en cada momento, así que excavar junto al extremo lo abre y rellenar o levantar un muro lo tapa. No ocupa ni bloquea la celda de fuera, no hay aviso ni prohibición: allanar o tapar es cosa del jugador.
     - No cambia la boca ni el recorte del trazo: la acequia sigue corriendo por explanadas, bancales y hondonadas, y solo se corta en una zanja o en el cauce.
   - **Pared** (opcional; la activa el jugador; decisión del usuario, 2026-12-31). Donde el terreno queda por debajo del borde de la acequia, se levanta pared hasta ese borde en vez de hundir el fondo. El borde pasa como mucho `max_ditch_wall_height_m` (1 m) del suelo; si hace falta más, el tramo no se puede trazar. Para ir más alta, la acequia corre sobre la coronación de un muro, a lo largo de las celdas que haga falta: el límite de una celda de la regla 13 vale al atravesar un muro, no al correr por encima (decisión del usuario, 2026-12-31). La pared gasta piedra y tierra. En el MVP hay una sola pared genérica; las formas y los materiales realistas llegan después. El agua sale por los extremos como en cualquier acequia, pero **no por las esquinas con pared**. La celda con pared queda ocupada y corta el paso como un muro. **A nivel con pared,** el fondo va a la altura de la punta más baja y la pared salva la hondonada de en medio, hasta su máximo (decisión del usuario, 2026-12-31).
   - **Tope constructivo:** una acequia no se puede cavar más honda que `profundidad_max_acequia_m` por debajo del terreno (1,5 m; decisión del usuario, 2026-12-29). Con fondo plano solo se nota donde el terreno sube; con pendiente, limita también el largo en llano: `(tope − hondo) / pendiente`. Es un límite de lo que un surco estrecho aguanta, no una protección: el tramo que lo supera no se puede trazar; el jugador lo evita con un túnel (fuera del MVP) o con una zanja ancha de terraformación.
   - **Ocupación:** una celda con un pozo o shaduf, o la celda de **menor cota** de una cara con acequia (en empate, la de menor índice; en una boca, la de tierra), queda **ocupada** (no se siembra ni se edifica en ella; las pasarelas sí la cruzan). Las **dos** celdas de una cara con acequia quedan bloqueadas para cambiar su columna de estratos mientras la acequia exista (se demuele antes: `construccion/obras`, regla 10), salvo para levantar un muro (caso 25; decisión del usuario, 2026-12-31). No se puede trazar por una celda con edificio ni con camino de tierra: el agua cruza un camino con una pasarela (`logistica/caminos`, sin drenaje). Tampoco se traza una acequia sobre un acopio (decisión del usuario, 2027-01-01). (Decisión del usuario, 2026-11-30, N1: una cara con acequia ocupa solo su celda baja para sembrar y edificar, y bloquea la columna de las dos.) Decisión del usuario, 2026-11-30: solera por pendiente descendente con tope de profundidad (pregunta 4), celdas ocupadas (10) y sin acequia bajo camino (13). La revisión (2026-11-30) solo concreta qué celda de la cara es la ocupada.
   - **Quién ocupa celda libre** (Cambio admin 2026-11-30, `interfaz/herramientas-de-trazado/extension.md`, propuesta 4b): el **pozo** y el **shaduf** se colocan solo en **celdas libres** (sin edificio, camino de tierra, acopio, otra obra hidráulica ni encargo sin terminar) y las ocupan; la **compuerta** no ocupa celda propia: va sobre una cara de acequia, o en un lado sin canal de su celda si es de borde (regla 6), y le vale la ocupación de la acequia. Del shaduf queda ocupada la celda de **descarga**: la máquina está donde se entrega el agua; la toma, con lámina, no se siembra ni se edifica de por sí. **Excepción:** si la descarga es la **celda de una punta de una acequia** (regla 8), no choca con la ocupación de esa cara: la celda cuenta una sola vez como ocupada. (decisión del usuario, 2026-11-30: el shaduf ocupa la celda de descarga)

4. **Excavación y material (pilar 3).** Cada tramo de acequia es un tramo de obra de tipo excavación: su volumen sale de F1, con el largo de cada cara. La tierra sacada **no desaparece**: se deposita como material suelto junto a la acequia, con la misma regla de `mundo/terraformacion` para el excedente de una excavación: el **acopio**. Sin pared, las acequias de tierra no necesitan material; las de piedra gastan la piedra de su revestimiento (`bed_stone_m3_per_m2`, por tipo). La pared gasta piedra y tierra por metro cuadrado de cara; la tierra sale primero de lo excavado en la propia acequia (decisión del usuario, 2026-12-31). Decisión del usuario, 2026-11-30 (pregunta 9, opción a): el material excavado va a un montón suelto junto al tramo, como en una zanja de terraformación; descartadas: ignorarlo (< 0,5 m³ por cara) y levantar un bordo.

5. **Bajo agua.** Un tramo de acequia en celdas con agua visible espera, como cualquier tramo de excavación (`construccion/obras`, regla 7; histéresis de hidrología). La obra se deshace con una demolición (obras, regla 10): la cara pierde el canal en el paso siguiente y la tierra no se recupera.

6. **Compuerta.** Va sobre una cara de acequia ya construida o a la vez que ella, y tiene tres aperturas en datos: cerrada (0), media y abierta (1). Cambiar la apertura es una **orden del jugador, instantánea, sin colono** (no es microgestión obligatoria: la compuerta nace abierta y la acequia funciona sin tocarla); entra en la fase 1 del paso siguiente. La compuerta es de **fondo**: la hoja sube y baja dentro de la acequia y la apertura fija su altura (F2); el ancho del canal no cambia. Con 0 (cerrada), por el canal de la cara no pasa agua, pero la cara sigue siendo de acequia (ADR-0020, D1). La posición media no es la mitad del caudal: frena una toma (pasa el 82–90 % con la carga medida) y sube la lámina aguas arriba (ADR-0020, nota de S-7e; decisión del usuario, 2026-12-03). En todo este documento, **aguas arriba** es el lado con el agua más alta en ese momento (decisión del usuario, 2026-12-31). Una compuerta no mueve agua: solo cambia por dónde pasa. Cada tramo de obra de una compuerta pide el material de su tipo en datos. Sin niveles automáticos de lanzamiento: abrir al llenarse un embalse sería una regla de comportamiento del agua que el agua no tiene (pilar 2). Decisión del usuario, 2026-11-30 (pregunta 5, opción a): apertura manual en tres posiciones; descartadas: solo abierta/cerrada y la automática por lámina.
   - **Compuerta de borde (riego a manta).** (decisión del usuario, 2026-12-31) Va en un lado sin canal de una celda con acequia. Abierta, el agua sale hacia ese lado a la altura del fondo de la acequia, como en un extremo abierto. Solo sale si el agua está más alta que el campo: hace falta que la acequia vaya alta (con pared) o cerrar aguas abajo una compuerta que suba el nivel. Tiene las mismas aperturas, pero **nace cerrada**.
   - **Quitar una compuerta.** Se puede quitar sola, desde su ficha, sin tocar la acequia (decisión del usuario, 2026-12-31). Es una demolición (`construccion/obras`, regla 10) y vale desde el paso siguiente. Si era de borde, el borde queda cerrado; en una punta o una esquina vuelve a valer el desagüe de los extremos (regla 3), como si la compuerta nunca hubiera estado (decisión del usuario, 2026-12-31). Si iba a través, la cara queda como canal abierto, o como conducto abierto si está bajo un muro.

7. **Pozo.** Una excavación en una celda hasta una profundidad `profundidad_pozo_m` (en datos por tipo) con un tramo de excavación y otro de revestimiento. Al terminar, ofrece un **punto de toma**: los colonos (o `agua/riego`) retiran agua del acuífero del tramo de la celda con un comando de extracción al acuífero (F3). El pozo no genera flujo superficial: el agua extraída la lleva el que la saca.
   - **Pozo seco:** el nivel del agua del subsuelo es más bajo que el fondo del pozo cuando el acuífero de su tramo está por debajo de `nivel_pozo_seco_frac` de su capacidad (V/V_max), con la histéresis de los estados. Hasta que el acuífero se recupere, no da agua. Decisión del usuario, 2026-11-30 (pregunta 7, opción a): nivel único por tramo, derivado de V/V_max y común a todos los pozos del tramo; descartados: nivel freático por celda y profundidad fijada en generación.
   - **Tope por pozo:** un pozo manual saca como mucho `extraccion_max_pozo_m3_dia` por día natural (F3; la capacidad del cubo y la polea, no del acuífero).
   - **Acuífero compartido:** todos los pozos de un tramo retiran del mismo V. Nunca se retira más de lo que hay; si hay más pedidos que agua, se sirven por el orden fijo de pozos (identificador) y el resto no se sirve.
   - El que pide agua a un pozo es el que tiene el saldo de agua retirada (hidrología, regla 12; W11): el pozo es solo el punto de toma.

8. **Shaduf.** Máquina manual en una celda de orilla con una celda de **toma** (con lámina visible) y una de **descarga**, con una altura máxima de elevación en datos. Un colono con el puesto asignado traslada agua de la toma a la descarga con una extracción en la celda de toma y un aporte a la lámina de la celda de descarga (F4); ambos comandos son del mismo sistema (obras hidráulicas), así que el saldo de agua retirada se cierra en el acto (hidrología, regla 12; W11). El caudal sale del **trabajo**: la potencia que puede dar un colono, repartida entre los metros que sube el agua (F4), con el tope del cubo. Se opera con un puesto genérico de la zona de cultivo (`produccion/zonas` y `colonos/trabajo`), y el consumo de tiempo del colono es una actividad × k (regla 14). Un shaduf se une con una acequia colocando la descarga en la celda de una punta de la acequia: el agua sube a mano y baja por gravedad. Cuando la toma no tiene lámina visible, la descarga queda más alta que `altura_max_shaduf_m` o falta el operador, el shaduf no funciona (sin aviso propio).
   - Decisión del usuario, 2026-11-30 (pregunta 8 y alcance del MVP, pregunta 1): caudal por trabajo físico (F4); descartado: caudal fijo por colono.
   - **Separación toma–descarga y toma de orilla** (Cambio admin 2026-11-30, `interfaz/herramientas-de-trazado/extension.md`, regla 35 y propuesta 4): la toma y la descarga están a como mucho `separacion_max_toma_descarga_celdas` celdas (por defecto 1: son **4-vecinas**); más lejos no se construye. La toma **no tiene que ser una celda de orilla**: la herramienta deja colocarla donde quiera, y un shaduf cuya toma no tiene lámina visible se construye igual y no funciona (sin aviso propio; extensión, regla 35). (decisión del usuario, 2026-11-30: separación 4-vecinas como parámetro de datos y toma sin exigir orilla)
   - **Herramienta:** el trazado de acequias y la colocación de pozo, compuerta y shaduf son la **extensión de trazado** (`interfaz/herramientas-de-trazado/extension.md`), que esta especificación nombra como suya: la herramienta no añade reglas de obra, solo las aplica (cadenas traducibles para causas y datos mostrados).
   - **Física:** el agua sube solo a cambio de trabajo (hidrología, regla 1). La altura de elevación h es la diferencia entre la cota de la superficie del agua de la toma y la cota de vertido de la descarga (cota de su terreno más `altura_vertido_m`).

9. **Alcance de las acequias sobre el agua (qué ve la hidrología).** La acequia no reparte, no riega ni mide: lleva el agua porque la superficie libre de una celda queda por encima de la solera de la cara (el cálculo es del solver, que cuenta también el roce de las paredes: una acequia estrecha y honda lleva bastante menos que una ancha de la misma sección; decisión del usuario, 2026-12-29). Ejemplo: canal excavado de 1 m con 0,5 m de agua; una acequia de 0,50 m de hondo no toma de él, y una de 0,51 m, sí. El agua de la acequia infiltra en las celdas que la contienen y humedece de lado a sus vecinas con las reglas de hidrología (F2, F7); eso es el riego por gravedad (`agua/riego`). Aquí no se define ningún efecto del agua.

10. **Cruces con caminos.** No hay drenaje (`logistica/caminos`): no se construye acequia bajo un camino de tierra; el agua cruza bajo una **pasarela** y esta no es afectada por la acequia (hidrología, regla 15; el estado del tablero es de caminos).

11. **Sin mantenimiento ni sedimento en el MVP.** Las acequias no se colmatan: en el MVP el agua no erosiona ni deposita (hidrología, regla 18). La colmatación y su limpieza quedan aplazadas con la erosión. Decisión del usuario, 2026-11-30 (pregunta 11, opción a): sin mantenimiento; la colmatación con obra de limpieza (B: water, «Mantenimiento») queda para cuando exista el sedimento.

12. **Dique y presa: terraformación, sin rotura en el MVP.** Un dique es un muro o un relleno (terraformación, reglas 9 a 11 y 14: se puede levantar bajo el agua); el agua lo rebasa por la coronación o rodea (ADR-0001 §7). Un embalse es lo que el agua hace detrás: no tiene identidad. El borrador pide rotura del dique (D12); sin erosión no hay mecanismo físico, así que se aplaza (regla 11). El jugador puede vaciar un embalse con una compuerta en una acequia bajo el muro (regla 13) o rebajando la coronación con terraformación. Decisión del usuario, 2026-11-30 (pregunta 2, opción a): dique sin rotura en el MVP; descartada la rotura por material con daño aguas abajo.

13. **Desagüe de fondo.** Una acequia puede cruzar un muro de terraformación (conducto bajo el muro): la solera de las caras que cruzan el muro puede quedar bajo su coronación, y una compuerta en esa cara es la **toma de un embalse**. Solo con celdas de muro con la cota por encima de la solera: es un conducto cubierto. Eso vale cuando el borde de la acequia queda por debajo de la coronación (una presa). Si llega a ella (un bancal), el muro **se abre solo en esa celda** y el agua cae al lado bajo. El muro sigue siendo el mismo y sujeta la tierra a los lados. Al quitar la acequia, el hueco se cierra (decisión del usuario, 2026-12-31). Decisión del usuario, 2026-11-30 (pregunta 6, opción a): conducto cubierto permitido. **Alcance** (ADR-0020, D5; decisión del usuario, 2026-12-03): para atravesar un muro solo se admite el **cruce recto de un muro de una celda de grueso** (dos caras seguidas y alineadas, una a cada lado de la celda de muro); un muro más grueso o un giro dentro del muro no se pueden trazar. Correr por encima, con el fondo a la altura de la coronación o más alto, no es atravesarlo: ahí no hay límite de celdas ni de giros (decisión del usuario, 2026-12-31). El conducto solo lleva lámina hasta `altura_conducto_m`, tiene una pérdida de carga propia (`perdida_local_conducto`) y no guarda agua en la celda de muro; una compuerta en cualquiera de sus dos caras es la toma, y ahí está **solo abierta o cerrada**: en el MVP no se ofrece la posición media en una cara de conducto, hasta medirla (caso límite 19; decisión del usuario, 2026-12-03). Si se **demuele el muro**, esas dos caras pasan a ser canal abierto: la zanja ya estaba cavada debajo.

14. **Relojes y tiempo observable** (`partida/tiempo`, regla 4; hidrología, regla 17; decisión del usuario, 2026-11-30, opción C). El trabajo de los colonos (excavar, operar el shaduf, sacar agua de un pozo) es una **actividad × k** con `factor_calendario`. La capacidad de una máquina o de un pozo (`extraccion_max_pozo_m3_dia`) es una **tasa lenta** por día natural × k. Las obras y sus efectos en caras (canales, compuertas) son estados, sin reloj.

### Estados y transiciones

Se evalúan una vez al día, con la foto del último paso del día (hidrología, estados).

| Obra | Estado | Condición | Pasa a |
|---|---|---|---|
| Acequia | En obra | Algún tramo sin terminar | Operativa |
| Acequia | Operativa | Demolición terminada (`construccion/obras`, regla 10) | Demolida |
| Compuerta | Abierta / Media / Cerrada (la de borde nace cerrada; decisión del usuario, 2026-12-31) | Apertura elegida (regla 6) | Otra apertura por orden |
| Compuerta | Abierta / Media / Cerrada | Se quita, sola o con su acequia (regla 6 y caso 8; decisión del usuario, 2026-12-31) | Demolida |
| Pozo | En obra | Tramos sin terminar | Con agua |
| Pozo | Con agua | V/V_max del tramo < `nivel_pozo_seco_frac` | Seco |
| Pozo | Seco | V/V_max < `nivel_pozo_seco_frac` | Con agua, cuando V/V_max ≥ `nivel_pozo_seco_frac` + `histeresis_pozo_frac` |
| Shaduf | En obra | Tramos sin terminar | En marcha |
| Shaduf | En marcha | Falta una de tres: toma con lámina visible, descarga a la altura, operador | Parado |
| Shaduf | Parado | Se cumplen las tres | En marcha |

Los estados son del mundo y se leen: ningún aviso de lo que podría pasar (criterio del usuario, 2026-11-25).

### Interacción con otros sistemas

| Sistema | Entra | Sale | Dueño |
|---|---|---|---|
| `agua/hidrologia` | Canales de cara (`ChannelEdits`), extracciones y aportes por celda, extracciones al acuífero (regla 7) | Lámina, nivel V/V_max del tramo | Hidrología (el agua); aquí (qué se construye) |
| `mundo/terraformacion` | Celdas ocupadas; la tierra excavada; muros y rellenos que forman diques | Orden «no cambiar la columna» mientras esté ocupada (salvo un muro sobre una acequia, caso 25) | Ellos (relieve); aquí (acequias y pozos) |
| `construccion/obras` | Tramos de acequia, compuerta, pozo y shaduf | Ejecución, estados, demolición | Obras |
| `agua/riego` | Acequias y pozos como infraestructura; el shaduf | Aportes al suelo del campo (el riego retira y devuelve) | Riego |
| `colonos/necesidades` | El pozo y el agua visible como fuentes | Extracciones para beber y su devolución | Necesidades |
| `colonos/trabajo` | Puestos (shaduf, excavación) | Colonos, horas y eficiencia | Trabajo |
| `logistica/caminos` | Pasarelas sobre acequias | Sin drenaje | Caminos |
| `interfaz/herramientas-de-trazado` | Perfil y trazado | Trazado | Herramientas |

## Fórmulas

### F1. Solera y volumen de una acequia

`solera_i = mín(solera_{i−1} − pendiente × L_i, cota_terreno_i − profundidad_acequia)` · `solera_0 = cota_terreno_0 − profundidad_acequia`
La cara 0 es la del lado alto (regla 3) y las demás se cuentan desde ella. A nivel, `solera_i = mín(cota_terreno) − profundidad_acequia` en todas las caras; con pared, el mínimo es solo el de las dos puntas: `mín(cota_terreno_0, cota_terreno_última)` (decisión del usuario, 2026-12-31).
Con pared (decisión del usuario, 2026-12-31): `solera_i = solera_{i−1} − pendiente × L_i` y `pared_i = máx(0, solera_i + profundidad_acequia − cota_terreno_i)`, con `pared_i ≤ max_ditch_wall_height_m`.
`V_excavado = Σ ancho × máx(0, cota_terreno_i − solera_i) × L_i`

`cota_terreno_i` es la menor de las cotas de las dos celdas de la cara; **en una boca (regla 3), la de la celda de tierra**. Con la toma ajustada, `solera_0 = cota_terreno_0 − profundidad_toma`; las demás caras no cambian de fórmula. Con pendiente 0, la solera es plana mientras el terreno no baja.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `pendiente` | float | 0–0,05 | m/m | data/ (`pendiente_trazado_defecto`) o el jugador | Caída por metro del trazado |
| L_i | entero | > 0 | mm | calculado | Parte igual del largo del trazo: `L_k = ⌊T·(k+1)/n⌋ − ⌊T·k/n⌋`, con k de 0 a n−1; la suma de los L es T exacto. Vale el tamaño de celda (2 m) en recta alineada con la rejilla y 1,414 m en una recta a 45° de centro a centro (ADR-0020, D2) |
| T | entero | > 0 | mm | calculado | Largo del trazo entero, curvas incluidas |
| n | entero | ≥ 1 | caras | calculado | Número de caras de la cadena del trazo |
| `profundidad_acequia` | float | 0,2–1 | m | el jugador, dentro del rango del tipo | El hondo elegido: profundidad mínima bajo el terreno |
| `profundidad_toma` | float | `profundidad_toma_min_m`–`profundidad_max_acequia_m` | m | el jugador (por defecto, `profundidad_acequia`; en la acequia que nace de un corte, la que haga falta para no quedar más alta que la anterior en el punto que comparten; en la que continúa una construida, la que iguale los fondos en la unión; decisión del usuario, 2026-12-31) | Hondo de la cara del lado alto; a nivel no se usa |
| `ancho` | float | 0,2–1 | m | el jugador, dentro del rango del tipo (D7) | Ancho del canal |
| `cota_terreno_i` | float | — | m | calculado | Cota de la cara |
| V_excavado | float | ≥ 0 | m³ | calculado | Volumen que sale de la acequia |

**Rango de salida:** solera ≤ cota del terreno − `profundidad_acequia` en todas las caras (salvo la del lado alto, si la toma se ha subido o si iguala el fondo de una acequia construida) y creciente de profundidad con el terreno que sube. Con pared, la solera puede quedar por encima del terreno (decisión del usuario, 2026-12-31). Si `cota_terreno_i − solera_i` > `profundidad_max_acequia_m`, el tramo no se puede trazar (regla 3).
**Ejemplo con los valores por defecto:** 10 caras en llano, en recta alineada con la rejilla (20 m), pendiente 0, ancho 0,5 y hondo 0,5: todas las soleras a 0,5 m bajo el terreno y V = 0,5 × 0,5 × 20 = 5 m³. Con esos valores el largo en llano no tiene tope; puede atravesar un lomo de hasta 1 m por encima de su punta alta (1,5 − 0,5). A nivel, el metro se cuenta desde el punto más bajo del terreno (con pared, desde la punta más baja).
**Ejemplo a nivel** (decisión del usuario, 2026-12-31): del río, con la orilla a 10,00 m y el agua a 9,60, a un campo a 10,50, con hondo 0,5. Con el terreno, el fondo va de 10,00 en el campo a 9,50 en el río y el agua no llega. A nivel, queda a 9,50 entero, con 1 m de corte en el campo, y llega.
**Ejemplo a nivel con pared** (decisión del usuario, 2026-12-31): el mismo trazo, con una hondonada a 9,40 en medio. Con pared, el fondo sigue a 9,50 y la hondonada lleva 0,60 m de pared. Sin pared, el fondo baja a 8,90 y el corte en el campo sería de 1,60 m: no se puede trazar.
**Ejemplo de la boca:** terreno a 10,00 m y zanja de 1 m de hondo (fondo a 9,00) con 0,5 m de agua (superficie a 9,50). Con hondo 0,3 la solera es 9,70 y no entra agua; con 0,50, 9,50 y tampoco; con 0,51 entra con 1 cm de lámina; con 0,60, con 10 cm: unos 5 L/s en una acequia plana de 0,5 m de ancho y 50 m de largo que desagua libre, y unos 4 L/s si mide 100 m (con pendiente 0,003 serían unos 13 L/s, a cualquier largo). `[cálculo, sin medir]`
**Ejemplo con pendiente:** 10 caras en llano, en recta alineada con la rejilla, con pendiente 0,003, ancho 0,5 y profundidad 0,3: L = 2, `solera_i` baja 0,006 por cara; la profundidad es 0,3 a 0,354 m. V = 0,5 × (0,3 + … + 0,354) × 2 ≈ 3,3 m³.

### F2. Altura de la hoja de una compuerta

`altura_hoja = apertura × profundidad_acequia`, con `apertura` ∈ {0; `apertura_media`; 1}, medida desde la solera; `profundidad_acequia` es el hondo elegido de la acequia. Mientras la lámina de la cara está por encima de la hoja, el paso por debajo es un orificio: `Q ≈ C_d × ancho × altura_hoja × √(2 × g × Δh)`, con `C_d = 1/√perdida_compuerta` y salida libre. Con la hoja por encima del agua (y siempre con apertura 1) la compuerta no frena: la cara es canal abierto. Con 0, por el canal de la cara no pasa agua; la cara sigue siendo de acequia (ADR-0020, D1). La fórmula describe el resultado esperado; el caudal lo calcula el solver.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `apertura` | float | 0; 0,1–0,9; 1 | — | data/ (`apertura_media`) | Fracción de la altura de la zanja |
| `profundidad_acequia` | float | 0,2–1 | m | el jugador | La misma de F1: el hondo elegido |
| `perdida_compuerta` | float | 2,0–4,0 | — | data/ | Pérdida local bajo la hoja (`C_d` 0,71–0,50) |
| Δh | float | ≥ 0 | m | calculado | Desnivel de la superficie libre entre los dos lados |

**Ejemplo (spike S-7e):** acequia de 0,5 m, zanja de 0,3 m, `apertura_media` = 0,5: la hoja queda a 0,15 m. Desde una toma con 0,22 m de carga pasa el 82–90 % del caudal abierto; con un caudal fijo de 0,03 m³/s la lámina aguas arriba sube 2–3 cm. A un cuarto de altura pasa algo menos del 60–70 %. Las aperturas pequeñas hacen rebosar y rodear (caso límite 7).

**Nota (ADR-0020, D1 y nota posterior de S-7e; decisión del usuario, 2026-12-03):** compuerta de fondo (GR); sustituye al ancho efectivo `ancho × apertura`, que no regulaba. Con apertura 0 la cara sigue contando como cara con canal (ocupación, regla 3; caso límite 14; bloqueo de columna, N1). `apertura_media` = 0,5 es la hoja a media altura: lo físico, no «la mitad del caudal».

### F3. Extracción de un pozo y reparto del acuífero

`X_pozo = mín(pedido, extraccion_max_pozo_m3_dia × factor_calendario)` por día de juego y pozo.
`X_tramo = Σ X_pozo` de los pozos del tramo, en orden de identificador, `V ← V + ΣP − D − mín(X_tramo, máx(0, V + ΣP − D))` en el paso diario (F5 de hidrología con un término de extracción: propuesta a hidrología).

Pozo seco (regla 7): `X_pozo = 0` mientras el pozo esté en estado Seco (V/V_max < `nivel_pozo_seco_frac`, con la histéresis de los estados; no se compara con el umbral crudo).

**Rango de salida:** V nunca baja de 0; X_tramo no pasa del agua que hay.
**Ejemplo:** tramo de 100.000 m³ de capacidad al 30 % (30.000 m³) con 4 pozos de 20 m³/día natural con k ≈ 6,09: X_tramo = 487 m³ por día de juego (80 m³ por día natural); la descarga al cauce con `k_descarga` = 0,01 es 300 m³ por día natural (no confundir `k_descarga` con el factor k del tiempo observable); los pozos retiran el 27 % de ella: el acuífero aguanta pero el arroyo recibe menos (física, sin regla).

### F4. Caudal de un shaduf

`Q = mín(Q_cubo, η × P_colono / (ρ × g × h))` por colono operando, en m³/s; luego × horas de trabajo × k.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `Q_cubo` | float | 0,0001–0,002 | m³/s | data/ | Límite del cubo y la palanca |
| η | float | 0,1–0,8 | — | data/ (`eficiencia_shaduf`) | Rendimiento mecánico |
| `P_colono` | float | 20–120 | W | data/ | Potencia útil sostenida de un colono (ligada a su habilidad: valor base; la habilidad lo ajusta) |
| ρ, g | const | 1000; 9,81 | kg/m³; m/s² | constantes universales | |
| h | float | 0,2–`altura_max_shaduf_m` | m | calculado | Altura de elevación |

**Rango de salida:** Q ≤ `Q_cubo`; con h > `altura_max_shaduf_m`, Q = 0.
**Ejemplo:** η = 0,3, P = 60 W, h = 2 m: Q = 0,3 × 60 / (1000 × 9,81 × 2) = 9,2 × 10⁻⁴ m³/s = 3,3 m³/h, cortado por `Q_cubo` = 5 × 10⁻⁴ m³/s = 1,8 m³/h; en 6 h son 10,8 m³/día natural.
**Valores de frontera (revisión, 2026-11-30):** con los valores por defecto el término de trabajo solo manda si h > η·P/(ρ·g·`Q_cubo`) = 18 / (9,81 × 0,5) ≈ 3,67 m, por encima de `altura_max_shaduf_m` (2,5): a efectos prácticos el cubo manda siempre y la altura solo corta (Q = 0 por encima del máximo). Con h = 0,2 m, Q = `Q_cubo`; con P = 20 W, η = 0,1 y h = 2,5 m el término de trabajo da 8,2·10⁻⁵ m³/s (manda el trabajo). Es coherente, pero conviene que la calibración del soak decida si `P_colono_w`/η deben bajar para que la altura cuente dentro del rango útil (pendiente técnico, no pregunta). P es potencia mecánica útil del colono; η aplica una sola vez.

## Casos límite

1. **Acequia con la solera por encima del agua de sus puntas:** el agua no entra; la obra existe y no hace nada. Sin aviso: se ve que el surco está seco (pilar 2). Es el caso normal de una acequia poco honda junto al río del valle, cuyo cauce tiene 0,5 m de hondo y lleva pocos centímetros de agua: para tomar de él hacen falta unos 0,5 m de hondo o una presa que suba el agua (decisión del usuario, 2026-12-29). El río lleva 14 cm en primavera y 3,5 en verano (medido, 2026-12-31): toma desde 0,4 m de hondo en primavera y 0,5 en verano; la de 0,3 no.
2. **Acequia sin salida (la solera final es un mínimo local y ninguna celda que toque el extremo está más baja que ella; si la hay, caso 23):** el agua se acumula en las celdas del final, infiltra y forma una charca, o rebosa por donde la geometría lo deje. Sin regla especial (hidrología, regla 6).
3. **Acequia que llega al río aguas abajo:** el agua vuelve al cauce. Nada se pierde.
4. **Acequia que toma del río en verano con el cauce cortado:** no entra agua porque no hay lámina (hidrología, estados). No hay protección ni aviso predictivo.
5. **Terraformación pide cambiar una celda ocupada:** se rechaza el comando; el jugador demuele antes la obra (regla 3). La excepción es levantar un muro sobre una acequia (caso 25; decisión del usuario, 2026-12-31). Si el cambio llega en el mismo paso que la demolición, vale el orden canónico de hidrología, regla 15.
6. **Crecida sobre una acequia:** el agua la cubre como cualquier celda; la acequia no se daña (sin daños de agua en el MVP; los daños, si los hay, son de construcción).
7. **Compuerta cerrada en una cara con agua aguas arriba:** el agua se acumula aguas arriba y, si sube, rebasa o rodea la cara por sus celdas, como con un obstáculo (ADR-0001, §7).
8. **Compuerta sobre una cara cuya acequia se demuele:** la compuerta se demuele con ella (misma obra, tramo posterior). Al revés no: quitar una compuerta no toca su acequia (regla 6; decisión del usuario, 2026-12-31).
9. **Más pedidos al acuífero que agua:** se sirven por el orden de identificador de pozo y el resto queda sin servir (regla 7); el saldo del que pidió lo ajusta hidrología (`agua-nucleo.md` §8).
10. **Pozo en una celda sin acuífero propio** (fuera de tramo): se asigna al tramo del punto del cauce más cercano, como cualquier sitio (hidrología, regla 10).
11. **Shaduf con toma bajo `profundidad_visible_min_m`:** parado; no hay agua que subir.
12. **Operador del shaduf ausente de noche:** el shaduf no trabaja fuera del horario del colono (sin aviso, igual que obras, caso 3).
13. **Guardado y carga:** las obras se guardan con sus tramos; los canales de cara y las aperturas son parte del estado del agua (ADR-0001 D16) y se restauran con el mismo hash.
14. **Dos acequias comparten una cara:** no se traza la segunda; la cara ya tiene canal, aunque las dos curvas dibujadas no se toquen o sea la misma curva la que vuelve a pasar. Dos acequias que se cruzan comparten la celda, pero no la cara: un nodo de unión es un punto donde dos caras de la misma celda tienen canal.
15. **Mod con una acequia más ancha que la celda:** la validación de datos lo rechaza con un mensaje que nombra el parámetro.
16. **Partida sin colonos:** las obras a medias se quedan paradas; los pozos y acequias terminados siguen siendo físicos; el shaduf no funciona.
17. **Velocidad del juego y pausa:** no cambian el resultado (`partida/tiempo`, regla 10).
18. **Esquinas, diagonales y curvas:** el agua pasa por la escalera de caras (dos caras en cada esquina), sin enlace en diagonal; la zanja que se ve sigue la curva. El reparto `T/n` corrige la distancia de más de la escalera (regla 3). Los giros no tienen trato especial y no hay largo mínimo. Si el trazo vuelve por la cara que acaba de cruzar, esa excursión no deja caras, pero su largo cuenta en T. Una acequia que nace de otra es otro trazo con su propio T; la celda común la comparten (uniones de tres o más caras: sin medir con agua, criterio en `pruebas.md`) (ADR-0020, D1 y D2).
19. **Compuerta en una cara de conducto bajo muro:** solo tiene las posiciones abierta y cerrada; la media no se ofrece y una orden que la pida se rechaza sin cambiar la apertura. Cerrada, el conducto no lleva agua. Si se demuele el muro, la cara pasa a canal abierto (regla 13) y la compuerta vuelve a tener las tres posiciones (decisión del usuario, 2026-12-03).
20. **Hondonada natural en el trazo:** es terreno por el que corre la acequia, no un hueco: la solera, contada desde el lado alto, baja con ella y no vuelve a subir, así que desde ahí hasta la punta baja el corte es más hondo y el fondo queda desigual. A nivel, todo el fondo queda a la altura de la hondonada (decisión del usuario, 2026-12-31). Si supera el tope constructivo, el tramo no se puede trazar. Con pared, la acequia cruza la hondonada a su altura mientras la pared no pase del máximo, también a nivel (decisión del usuario, 2026-12-31).
21. **Acequia que nace de otra acequia:** no es una boca: la rama lleva su propio hondo desde el terreno, salvo si continúa por una punta una acequia construida, que iguala su fondo (regla 3; decisión del usuario, 2026-12-31). Si su solera queda por encima del agua de la principal, no recibe; si llega más alta que la principal, cae en ella.
22. **Acequia que vierte en una zanja:** el agua cae desde su solera. Si el agua de la zanja sube por encima de esa solera, remansa la acequia.
23. **Acequia que acaba en una ladera o al borde de un valle:** si la celda que toca su extremo está más baja que la solera, el agua se derrama por ella y sigue la gravedad; la acequia no llega a llenarse. Con una ladera suave, en la que esa celda no baja de la solera, primero se llena y luego rebosa. Sin aviso (decisión del usuario, 2026-12-29).
24. **Excavar o rellenar junto al extremo de una acequia ya hecha:** se permite, porque esa celda no está bloqueada. Al bajar de la solera, la acequia empieza a vaciarse por ahí; al rellenar hasta la solera o más, se cierra. Si el agua de fuera sube por encima de la solera, entra en la acequia por ese extremo.
25. **Muro levantado sobre una acequia ya hecha:** se permite y la acequia sigue pasando, abierta o cubierta según la regla 13. Si el cruce no cabe en esa regla (muro más grueso o giro dentro), el muro no se puede construir ahí (decisión del usuario, 2026-12-31).

## Dependencias

| Sistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| `agua/hidrologia` (aprobada) | Fuerte | Canales por cara; extracciones y aportes; extracción al acuífero (propuesta de cambio, regla 7 y F3); nivel V/V_max del tramo | Aprobada; la extracción al acuífero necesita propagación |
| `mundo/terraformacion` (aprobada) | Fuerte | Ocupación de celdas; destino de la tierra excavada; muros como diques | Aprobada |
| `construccion/obras` (aprobada) | Fuerte | Tramos de excavación, revestimiento, compuerta y máquina | Aprobada; este documento usa su contrato |
| `partida/tiempo` (aprobada) | Fuerte | `factor_calendario`; reglas de reloj | Aprobada |
| `produccion/recursos-y-materiales` (aprobada) | Débil | Material de revestimiento (pozo y acequia de piedra), de la pared y de la compuerta | Aprobada |
| `colonos/trabajo` y `colonos/atributos-y-habilidades` | Débil | Puesto de shaduf y potencia ligada a la habilidad | Aprobadas |
| `logistica/caminos` (aprobada) | Débil | Pasarelas sobre acequias; sin drenaje | Aprobada |
| ADR-0001 y `agua-nucleo.md` | Fuerte | Canal de cara; `ChannelEdits` | Aprobado |

Dependen de este: `agua/riego`, `colonos/necesidades` (pozo), `interfaz/herramientas-de-trazado` (extensión de orden 25), `produccion/mineria` (desagüe, aplazado).

## Parámetros (van a data/)

Valores iniciales propuestos; rutas propuestas bajo `data/agua/obras-hidraulicas/` (la carpeta se crea con la primera historia, previa aprobación).

| Parámetro | Valor inicial | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `ancho_min_acequia_m` / `ancho_max_acequia_m` (por tipo de acequia) | 0,2 / 1 | 0,2–1 (D7) | Deja de ser subresolución | Fuera del rango medido | F1, solver |
| `ancho_defecto_acequia_m` | 0,5 | entre los dos anteriores | — | — | F1 |
| `profundidad_min_acequia_m` / `profundidad_elegible_max_acequia_m` (por tipo) | 0,2 / 1 | 0,2–1 | Coste de excavar alto; más subpasos del agua | La acequia casi no lleva | F1 |
| `profundidad_defecto_acequia_m` | 0,5 | entre los dos anteriores | Coste de excavar alto | No toma del río del valle sin presa | F1 |
| `bed_infiltration_factor` (por tipo de acequia; decisión del usuario, 2026-12-31) | tierra 1; piedra 0,2 [supuesto] | 0–1 | La de piedra pierde como la de tierra | La acequia no moja su orilla | Hidrología, F2 (acequias) |
| `bed_stone_m3_per_m2` (piedra por m² de fondo y paredes, por tipo de acequia; decisión del usuario, 2026-12-31) | tierra 0; piedra, por fijar en la historia de datos | por fijar | La acequia de piedra es carísima | La de piedra sale casi gratis | Regla 4 |
| `profundidad_toma_min_m` | 0,05 | 0,05–0,2 | No deja tomar solo lo que sobra | La toma queda a ras del terreno | Regla 3, F1 |
| `profundidad_max_acequia_m` | 1,5 | 0,5–3 | Surcos que se hunden | Imposible cortar lomas | Regla 3 |
| `max_ditch_wall_height_m` (decisión del usuario, 2026-12-31) | 1 | 0,2–1 [supuesto el rango] | Acequias elevadas sin muro debajo | No se cruza ninguna hondonada | Regla 3 (pared), F1 |
| `ditch_wall_stone_m3_per_m2` / `ditch_wall_earth_m3_per_m2` (decisión del usuario, 2026-12-31) | por fijar en la historia de datos | por fijar | Pared carísima | Pared casi gratis | Regla 4 |
| `pendiente_trazado_defecto` | 0 | 0–0,05 | El agua corre demasiado y el corte crece con el largo | 0 es válido: el agua corre por la pendiente de su superficie | F1 |
| `radio_curva_min_acequia_m` (por tipo de acequia) | 2 | 2–50 | No se pueden trazar curvas cerradas | Por debajo de 2 m no hay medida de que el agua siga bien la escalera | Regla 3; extensión de trazado, regla 32; `radio_curva_min_m` de caminos |
| `perdida_local_conducto` (por tipo de acequia) | 1,5 | 1,0–2,8 | El embalse se vacía muy despacio | Se vacía más deprisa de lo medido | Regla 13 |
| `altura_conducto_m` (por tipo de acequia) | 0,5 | 0,2–1 (sin medir fuera de 0,5) | Sin medida | El conducto casi no lleva | Regla 13 |
| `apertura_media` (fracción de la altura de la zanja) | 0,5 | 0,1–0,9 | Casi abierta: la hoja apenas toca el agua | Casi cerrada; con ≤ 0,1 el modelo frena un 24 % más que la banda del orificio | F2; el hondo elegido |
| `perdida_compuerta` | 2,7 | 2,0–4,0 | La compuerta frena de más (4,0 queda en el borde de la banda medida) | Frena menos | F2 |
| `profundidad_pozo_m` | 6 | 2–30 | Excavar cuesta mucho | Solo da agua con acuífero casi lleno | Regla 7 |
| `extraccion_max_pozo_m3_dia` (por día natural) | 20 | 1–200 | Un pozo agota un tramo | El pozo no sirve para regar | F3, k |
| `nivel_pozo_seco_frac` | 0,05 | 0–0,5 | Pozos secos con el acuífero casi lleno | Nunca se secan | Regla 7 |
| `histeresis_pozo_frac` | 0,02 | 0–0,2 | Estado que tarda en volver | Parpadea | Estados |
| `altura_max_shaduf_m` | 2,5 | 0,5–5 | Shaduf que sube demasiado | Inútil | F4 |
| `altura_vertido_m` | 0,3 | 0–1 | — | — | Regla 8 |
| `separacion_max_toma_descarga_celdas` (distancia 4-conexa) | 1 | ≥ 1 | Cubo y descarga lejos (más caminar) | — (1 = vecinas, el mínimo) | Regla 8; extensión de trazado, regla 35 |
| `Q_cubo` (shaduf) | 0,0005 | 0,0001–0,002 | Un shaduf riega demasiado | Nunca sirve | F4 |
| `eficiencia_shaduf` η | 0,3 | 0,1–0,8 | El trabajo no cuenta | La altura mata el caudal | F4 |
| `P_colono_w` | 60 | 20–120 | Sin límite por altura | Casi nada sube | F4, atributos |
| Material de pozo y compuerta (ids de `recursos-y-materiales`) | — | — | — | — | Regla 7 (decisión 12: se declara en el tipo; los ids se fijan al crear `data/`) |

La validación al arrancar rechaza (no recorta) un valor fuera de rango con un mensaje que nombra el parámetro; `apertura_media` y `perdida_compuerta` dentro de su rango; en cada tipo, mínimo ≤ valor por defecto ≤ máximo (ancho y hondo) y `profundidad_elegible_max_acequia_m` ≤ `profundidad_max_acequia_m`.

## Requisitos visuales y sonoros

- El jugador lee la obra en el mundo: surco con su tierra al lado, compuerta con su posición visible, brocal del pozo, palanca del shaduf; sin etiquetas flotantes (principio transversal).
- Marcas solo mientras la herramienta o la obra están en curso (criterio del usuario): perfil de solera y alcance de la humedad lateral junto al trazado (`alcance_humedad_lateral_m`, regla del riego).
- Sonido: agua corriendo por el surco, cuerda y cubo del pozo, chirrido del shaduf, compuerta que se mueve; sin sonidos de aviso. Detalle: `audio`.

## Requisitos de interfaz

- Herramienta de trazado de acequias con perfil de solera, ancho, hondo, toma y pendiente con botones y tope de profundidad, compuertas, pozos y shadufs: extensión de `interfaz/herramientas-de-trazado` (orden 25).
- La compuerta se acciona desde su ficha (tres posiciones; en una cara de conducto, solo abierta y cerrada, caso límite 19) y desde ella se quita (regla 6); capa de agua y suelo sin cambios (`interfaz/capas-de-informacion`).
- Sin avisos propios de las obras (coherente con hidrología).

## Referencias cruzadas

**Cobertura de B: water** (`trazabilidad-borradores.md`):

| Punto del borrador | Estado | Dónde |
|---|---|---|
| Canales y Acequias (principio, construcción, pendiente continua) | Incluido; «pendiente continua» sustituida por física (regla 3) | Reglas 2 y 3 |
| Tipos: acequia 0,5–1 m; canal 1–3 m; principal 3–5 m | Incluido solo la acequia; canales de 2 m o más son terraformación | Visión general |
| Efectos: ribera, zona árida cultivable, canal mal trazado seca | Emergen de hidrología y vegetación; sin regla propia | Regla 9 |
| Mantenimiento del sedimento | Aplazado con la erosión | Regla 11 |
| Compuertas | Incluido (tres aperturas, sin automatismo) | Regla 6 |
| Embalses y diques; nivel de lanzamiento; rotura | Dique = terraformación; nivel de lanzamiento descartado; rotura aplazada | Reglas 6 y 12 |
| Pozos | Incluido (acuífero compartido, tope por pozo) | Regla 7 |
| Cisternas | Aplazado | Pregunta 1 |
| Norias, shaduf, bomba de vapor | Shaduf incluido; noria animal, noria hidráulica y bomba aplazadas (`energia/mecanica`, ganadería) | Regla 8 |
| Tuberías | Aplazado | Pregunta 1 |
| Molinos de agua (azud, caz) | Aplazado a `energia/mecanica` (M-2): el azud es un muro y el caz, una acequia | Reglas 2 y 12 |
| Fuentes de agua potable (pozo, cisterna, fuente pública) | Pozo incluido; el resto aplazado | Regla 7 |
| Cavar canales y acequias (world-generation) | Incluido | Reglas 2 a 5 |

**Mod y guardado:** tipos de obras por datos; los mods de código actúan con comandos. El guardado incluye canales, aperturas y tramos.

## Pendiente de arquitectura (→ ADR)

Resuelto por **ADR-0020** (aprobado el 2026-12-03): trazado libre (reparto `T/n`, radio mínimo, qué se guarda), representación del canal por cara y orden de `ChannelEdits`, conducto bajo muro, compuerta, extracciones y traslado del shaduf, y pozos fuera del solver.

Sigue pendiente:
- **Carga de estrés exigida:** con 2.000 acequias (400 km en 4 km²) el sobrecoste del paso del agua es ≤ 10 % (decisión del usuario, 2026-12-03). **Se cumple** con el núcleo TFx (+2,9 %, spike S-7d; nota de ADR-0020). La medida sin acequias se repite en la historia.
- **Courant al reabrir una compuerta y oscilación de un depósito profundo:** spike **S-7f** (en curso), antes de las historias del agua.
- Extracción al acuífero: comando y orden en el paso diario (F0, F5).
- Aplicación de la ocupación de celdas (regla 3) entre simulación y terraformación.

## Preguntas abiertas

1. `[PREGUNTA: aplicada la recomendada]` ¿Qué es una esquina para el desagüe de los extremos (regla 3)? Se aplica que solo un giro de verdad; los escalones de una diagonal o de una curva abierta no cuentan (2026-12-29).

La compuerta en una cara de un conducto bajo muro quedó cerrada (decisión del usuario, 2026-12-03): solo abierta o cerrada hasta medirla; en el MVP no se ofrece la posición media (regla 13, caso límite 19).

**Tamaño libre y toma (decisiones del usuario, 2026-12-29; [propuesta y cuentas](../../../30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md)).** Ancho y hondo libres de 0,2 a 1 m, por defecto 0,5 × 0,5; el hondo se mide desde el terreno por el que corre; botones «toma» desde la primera versión; roce de las paredes en el agua; sin pendiente por defecto; corte máximo de 1,5 m; al cruzar una zanja quedan dos acequias. Sustituyen a los dos tipos de 0,5 y 1 m, al hondo de 0,3 m, a la pendiente de 0,003 y al tope de 1,2 m de las decisiones 3 y 4 de abajo.

El valor y el rango de `radio_curva_min_acequia_m` quedaron cerrados con ADR-0020 (decisión del usuario, 2026-12-03): 2 m en los dos tipos, rango 2–50 m.

**N4 (decisión del usuario, 2026-12-03).** La acequia se traza con la misma libertad que un camino; el agua la ve como escalera de caras con el largo del trazo repartido a partes iguales, `T/n` (reglas 1–3, F1; ADR-0020).

Decisiones del usuario, 2026-11-30 (aceptó todas las recomendadas, 1–13):

1. **Alcance del MVP:** acequia, compuerta, pozo y shaduf; cisterna, noria, bomba, tuberías y mantenimiento, aplazados.
2. **Dique sin rotura** (regla 12).
3. **Frontera por ancho:** acequia ≤ 1 m en obras (D7); zanja de celda (2 m), terraformación; acequia de campo de 0,5 m.
4. **Trazado:** solera por pendiente descendente y tope de profundidad (regla 3).
5. **Compuerta manual de tres aperturas** (regla 6).
6. **Desagüe de fondo permitido** (regla 13), sujeto al solver.
7. **Nivel del pozo por V/V_max del tramo** (regla 7).
8. **Shaduf por trabajo físico** (F4).
9. **Tierra excavada en un montón junto al tramo** (regla 4).
10. **Celdas con acequia, pozo o shaduf ocupadas** (regla 3); qué celda de una cara, ver N1.
11. **Sin mantenimiento en el MVP** (regla 11).
12. **Material de revestimiento del pozo y de la compuerta:** se declara en el tipo; ids al crear `data/`.
13. **Acequia no bajo camino de tierra** (reglas 3 y 10).

**Pendientes técnicos (no son preguntas):** repetir sin acequias la medida de TFx (S-7d); Courant al reabrir y oscilación del depósito profundo (S-7f, en curso); orden y reloj de la extracción al acuífero frente a «extracciones al empezar el paso» de hidrología (reglas 7 y F3); calibración de `P_colono_w`, η y `Q_cubo` en el soak.

**Decisión nueva de la revisión del 2026-11-30 (confirmada por el usuario):**
- **N1 (cerrada, usuario, 2026-11-30).** Qué celda ocupa una cara con acequia: solo la de menor cota para sembrar y edificar, y ambas bloquean su columna (regla 3).

**Decisiones de la extensión de trazado (aplicadas en admin el 2026-11-30 y confirmadas por el usuario el 2026-11-30):**
- **N2 (cerrada, usuario, 2026-11-30).** El shaduf ocupa la celda de descarga; pozo y shaduf piden celda libre; la compuerta no ocupa celda propia; la descarga en la celda de arranque de una acequia no choca con la ocupación (regla 3).
- **N3 (cerrada, usuario, 2026-11-30).** Separación toma–descarga: `separacion_max_toma_descarga_celdas` = 1 (4-vecinas); la toma no tiene que ser de orilla (regla 8).
