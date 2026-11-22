---
titulo: Herramientas de trazado
sistema: interfaz/herramientas-de-trazado
estado: borrador
fecha: 2026-11-22
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/revisiones.md
---

# Herramientas de trazado

Esta especificación tiene dos partes (mapa de sistemas): la **base** (orden 5: caminos y terreno), que es la que se diseña ahora, y la **extensión** (orden 25: canales, zonas y edificios), que queda `[Por diseñar]` hasta que existan sus especificaciones.

## Resumen

Las dos herramientas de la base con las que el jugador dibuja caminos y cambios de terreno. Se dibuja un plano sobre el valle, con vista previa en vivo de pendientes, ajustes, cortes y rellenos, cruces de cauce, uniones, coste y problemas, y solo pasa a obra al confirmarlo. Es fluida por defecto y precisa cuando se pide. Esta especificación define la interacción y la respuesta al jugador; las reglas de construcción son de caminos y terraformación.

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP (base; extensión en el orden 25)` · Depende de: `logistica/caminos, mundo/terraformacion, interfaz/camara-y-controles, agua/hidrologia, construccion/obras (modo de validación)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §4 Terraformación: "Las herramientas de trazado de caminos, canales y terreno son una parte fundamental del juego".
- §3 Día a día: el jugador traza caminos.
- B: logistics, "Construcción de caminos" ("MUY IMPORTANTE"): dibujo por puntos de control, modos alternables, geometría inteligente, intersecciones automáticas y edición posterior.
- B: world-generation, "Terraformación": herramientas seleccionables para allanar, excavar y subir terreno.
- Mapa de sistemas: base en el orden 5 y extensión en el orden 25.

## Visión general

Las herramientas de trazado son la forma en que el jugador dibuja sobre el valle lo que quiere que los colonos construyan. La base tiene dos herramientas separadas (elección del usuario, 2026-11-22):
- **Herramienta de caminos:** traza, convierte y edita caminos de tierra.
- **Herramienta de terreno:** nivelar, excavar, rellenar, plano inclinado, terraza y muro.

Cada una tiene sus propios controles, su propio plano y su propia confirmación. El jugador no mueve tierra ni coloca caminos: dibuja un **plano**, una propuesta que se ve sobre el terreno sin cambiar nada. La herramienta le muestra mientras dibuja lo que costará y lo que no se puede hacer, y el plano solo pasa a obra cuando lo confirma (pilar 2: el jugador fija condiciones y los colonos ejecutan).

Esta especificación define solo la interacción, la vista previa y la respuesta al jugador. Las reglas de lo que se construye (pendientes, radios, cortes, balance de tierra, cruces de cauce) son de `logistica/caminos` y `mundo/terraformacion`: aquí se citan y no se repiten. Cuando un camino de rasante fija necesita terraformación, la herramienta de caminos la muestra en su propio plano (cortes, rellenos, taludes y muros), sin pasar por la herramienta de terreno.

Plano inclinado, terraza y muro suelto son atajos: crean encargos normales de terraformación con la altura objetivo de cada punto ya calculada (`mundo/terraformacion`, reglas 1, 2 y 10).

Sin estas herramientas, el bloque fundacional no se puede jugar. Son la parte del juego que el usuario marca como "MUY IMPORTANTE" (B: logistics, "Construcción de caminos"; descripción §4).

## Fantasía del jugador

Por defecto, trazar es fluido, como esbozar: un gesto a mano alzada se convierte en un camino que abraza la ladera, las curvas se suavizan y los cruces se resuelven solos (B: logistics, características 1, 2 y 5). Cuando el jugador quiere precisión, la tiene en la misma herramienta: escribe alturas, fija un límite de pendiente o toma la cota de un punto con el cuentagotas (elección del usuario, 2026-11-22). En las dos capas la herramienta enseña siempre el coste y los límites antes de comprometer un solo día de trabajo. Lo que se confirma es lo que se construye, sin sorpresas (principio transversal). El jugador decide las condiciones y los colonos hacen el trabajo (pilar 2).

Momento de referencia: el jugador dibuja de un gesto un camino desde el campamento hasta la primera terraza. Selecciona el último nodo, escribe la cota exacta del rellano y ve cómo la rampa se ajusta y el plano pasa de "muro de 2 m" a "sin muro" al bajarla medio metro. Confirma sabiendo lo que ha elegido.

## Diseño detallado
### Reglas

Las teclas, los contextos, los niveles, los perfiles y la asignación por defecto son de `interfaz/camara-y-controles` (reglas 15–19). Aquí se declaran las acciones, su contexto y su condición.

**A. Comunes a las dos herramientas**

1. **Plano.**
   - Lo que se dibuja es un plano: se ve sobre el terreno y no cambia nada.
   - Hay un solo plano activo por herramienta (elección del usuario, 2026-11-22), y puede tener varios trazos. En la herramienta de caminos, Trazar, Editar y Sendero comparten ese plano (regla 10).
   - La vista previa se recalcula cuando cambia el punto resuelto bajo el cursor (regla 11), una opción o el estado del mundo. El punto resuelto también cambia si la cámara se mueve con el cursor quieto.
2. **Acciones con nombre.** Cada acción pertenece a un contexto de `interfaz/camara-y-controles` (regla 15) y puede tener una condición. Si la condición no se cumple, la acción no actúa y la entrada pasa al nivel inferior. Un control en pantalla con la condición sin cumplir se ve desactivado y dice por qué. Las acciones que se hacen manteniendo pulsado o arrastrando tienen la alternativa de `interfaz/camara-y-controles`, regla 18 (accesibilidad).

   | Acción | Contexto (nivel) | Condición |
   |---|---|---|
   | Elegir herramienta (caminos, terreno) | Global (1) | — |
   | Elegir subherramienta n (Trazar, Editar, Sendero; nivelar, excavar, rellenar, plano inclinado, terraza, muro) | Herramientas (3) | Existe la subherramienta n en la herramienta activa |
   | Colocar punto | Herramientas (3) | Subherramienta de dibujo (Trazar o cualquiera de terreno) |
   | Terminar trazo | Herramientas (3) | Trazo con puntos |
   | Confirmar · Descartar | Herramientas (3) | Plano con contenido |
   | Deshacer paso · Rehacer paso | Herramientas (3) | Hay algo que deshacer · que rehacer |
   | Cancelar último plano confirmado | Herramientas (3) | Existe un plano confirmado con esta herramienta que no ha empezado |
   | Siguiente problema | Herramientas (3) | El plano tiene algún problema o algún aviso (regla 4) |
   | Alternar imán · Suspender imán (mantener) | Herramientas (3) | Subherramienta Trazar |
   | Cuentagotas (lecho o superficie del agua) · Escribir altura · Subir y bajar un paso | Herramientas (3) | Nodo, borde u objetivo seleccionado o en entrada (reglas 12, 19, 20, 23) |
   | Ancho | Herramientas (3) | Trazar, Editar con algo seleccionado o forma lineal de terreno |
   | Cambiar forma (polígono, rectángulo, lineal) · Borde (talud o muro) | Herramientas (3) | Herramienta de terreno |
   | Volver | Herramientas (3) y Trazar/Editar (4) | La cadena de la regla 2b |
   | Alternar "respetar caminos" · Colocar acopio · Seleccionar encargo (Ctrl+clic) | Terreno (3) | — · — · Hay un encargo bajo el cursor |
   | Modo en planta · Curva de tres puntos · Modo en alzado · Límite de pendiente | Trazar (4) | — |
   | Seleccionar nodo del plano (Ctrl+clic) | Trazar (4) | Hay un nodo del plano bajo el cursor |
   | Cambiar tipo de cruce | Trazar y Editar (4) | Hay un cruce bajo el cursor o seleccionado |
   | Seleccionar · Mover nodo · Añadir nodo · Borrar nodo · Borrar segmento · Dividir · Reunir nodos | Editar (4) | — · nodo seleccionado · camino seleccionado · nodo seleccionado · segmento seleccionado · nodo seleccionado · nodo suelto seleccionado |
   | Marcar punto de sendero | Sendero (4) | — |
   | Cancelar encargo o camino seleccionado | Selección (3), solo sin herramienta | Lo seleccionado es un encargo o un camino sin terminar |

   **2b. Volver** (Esc o clic derecho; elección del usuario, 2026-11-22). Se resuelve del nivel más específico al más general (`interfaz/camara-y-controles`, regla 15). La primera condición que se cumple actúa:
   1. Hay un nodo, borde, objetivo o algo seleccionado (nivel 4): lo suelta.
   2. Hay un gesto en curso (arrastre, cuentagotas armado, segundo punto de una curva de tres puntos o de un rectángulo): lo cancela.
   3. El trazo en curso tiene puntos: deshace su último punto. Se repite con cada pulsación hasta vaciar el trazo. Es un paso de deshacer, así que se puede rehacer.
   4. Si no: sale de la herramienta. El plano se conserva (regla 7). Descartar es siempre una acción aparte.

   Sin herramienta activa, "volver" es el de Global (soltar la selección y cerrar la ficha).
3. **Validez a la vista.** Cada parte del plano (tramo, unión, cruce o tramo de encargo) está en uno de cuatro estados:
   - **Construible.**
   - **Ajustada:** se dibuja sobre la forma original del jugador, que queda como silueta discontinua, con una etiqueta que dice qué se ha ajustado y por qué.
   - **Construible con aviso:** se puede confirmar, pero hay algo que el jugador debe saber. Se ve con un triángulo y el motivo en texto.
   - **No construible:** se ve con rayado, un icono de prohibido y su motivo en texto. Nunca depende solo del color.

   Si una parte tiene varias causas, su estado es el más grave (no construible > con aviso > ajustada > construible) y muestra todos los motivos. La clase de cada causa la fija la especificación dueña; la herramienta la muestra:

   | Causa | Clase | Fuente |
   |---|---|---|
   | Curva más cerrada que el radio mínimo; altura de unión | Ajustada | Caminos, reglas 1, 2 y 4 |
   | Rampa de rasante fija sobre el límite del jugador, con el segundo nodo libre | Ajustada | Caminos, regla 4 y F3 |
   | Pendiente sobre el límite del jugador en "seguir el terreno", o en rasante fija con el segundo nodo de unión o con altura escrita | No construible | Caminos, regla 3 y F3 |
   | Tramo más empinado que el máximo de su tipo; solape de tramos sin nodo; unión imposible; pasarela fuera de luz o de altura; vado más largo que `longitud_vado_max_m` | No construible | Caminos, reglas 3–5 y 9, casos límite |
   | Unión sobre el tablero de una pasarela o dentro de un vado | No construible | Caminos, regla 9 |
   | Tramo de camino con terraformación dentro de `margen_borde_rio_m` | No construible | Caminos, regla 12 |
   | Relleno o talud de un plano de caminos dentro de un cauce o rambla | No construible | Caminos, regla 9 ("un camino nunca rellena un cauce") |
   | Huella de un encargo (regla 22b) dentro del margen del río o bajo un edificio | No construible | Terraformación, reglas 8 y 11 |
   | Huella de un encargo que solapa otro encargo | No construible | Terraformación, casos límite (los encargos de un mismo lote de terraza no cuentan: regla 10) |
   | Superficie nueva de tierra más empinada que `angulo_talud_max_grados` de su sustrato, sin muro | No construible | Terraformación, regla 8 |
   | Talud que no cabe del lado de la obra con "respetar caminos" | No construible | Esta especificación, regla 22; terraformación, regla 11 |
   | Terraza sin desnivel para un escalón; plataforma con ancho llano útil menor que `ancho_llano_min_m`; terraza con un cauce o rambla dentro | No construible | Esta especificación, regla 21 |
   | Plano que no cambia nada | No construible (del plano entero) | Esta especificación, regla 5 |
   | Tramo de encargo bajo el agua; tierra que falta | Construible con aviso | Terraformación, casos límite |
   | Tramo de zanja cuyo fondo queda sobre el terreno ("tramo sin excavar") | Construible con aviso | Esta especificación, regla 19 |
   | Madera, piedra u otro material insuficiente | Construible con aviso | Esta especificación, casos límite (la espera es de obras) |
   | Muro más alto que su máximo, con talud añadido encima | Ajustada | Terraformación, casos límite y F5 |
   | Pasarela con margen escaso; vado o pasarela que nacerá Cortado | Construible con aviso | F2; caminos, regla 9 y estados |
   | Cruce de cauce o rambla en un plano de caminos | Construible con aviso ("el nivel cambia con las estaciones") | Caminos, regla 9 |
   | Encargo de terreno que corta o rellena un cauce o rambla | Construible con aviso ("el agua del cauce se redistribuirá") | Hidrología (el terreno hace de dique) |

4. **Confirmar.**
   - Solo se puede confirmar si nada es no construible (`logistica/caminos`, regla 5; tabla de la regla 3).
   - El botón de confirmar está siempre activo. Si hay partes no construibles, dice cuántas son ("3 problemas") y, al pulsarlo, lleva la vista a la primera y la explica, sin enviar nada. Los avisos se cuentan aparte ("2 avisos") y no impiden confirmar.
   - Confirmar con un trazo en curso lo termina primero (como "terminar trazo") y después confirma.
   - **Siguiente problema** recorre las partes no construibles en el orden en que se crearon los trazos y, dentro de cada trazo, del primer al último punto, y vuelve a empezar. Si no hay ninguna, recorre las partes con aviso en el mismo orden. Una parte continua cuenta como una, y la vista va a su primer punto.
   - Si la consulta de la vista previa está "calculando" (regla 11), confirmar espera a un resultado del estado actual.
   - Al confirmar, el plano se valida otra vez con el estado de ese momento. Se compara con lo que el jugador tenía a la vista la clase y los motivos de cada parte y el coste necesario (trabajo y material necesario). Si algo de eso es distinto, no se envía: la vista se actualiza y se marca la diferencia para que confirme de nuevo. Las existencias (lo que hay en la colonia) se actualizan sin impedir la confirmación.
   - Confirmar envía un comando a la simulación con las elecciones literales del jugador (geometría, alturas, tipo y altura de cada cruce), en metros y con identificadores. La herramienta nunca cambia el estado directamente.
5. **Resumen del plano.** Mientras se dibuja, un resumen fijo muestra:
   - el coste: trabajo, y cada material con lo que necesita y lo que hay ("madera: necesita 2,0 m³, hay 0,5 m³");
   - el balance de tierra por sustrato y la piedra producida;
   - las plantas que se retirarán;
   - el número de problemas y de avisos.

   Si el plano no cambia nada (por ejemplo, excavar por debajo de un terreno que ya está más bajo), el resumen dice "este plano no cambia nada" y cuenta como un problema (regla 3), aunque terraformación aceptaría un encargo sin cambios. Sin plano, el resumen está vacío; mientras calcula, muestra el resultado anterior marcado "calculando".
6. **Deshacer y cancelar** (elección del usuario, 2026-11-22).
   - **Deshacer paso y rehacer paso** solo actúan sobre el plano en curso de la herramienta activa. Un paso es: un punto colocado, un trazo libre entero, terminar un trazo, una altura escrita o ajustada, un cambio de opción, un arrastre o una edición. Activar o suspender el imán, seleccionar y cambiar de subherramienta no son pasos. Un paso nuevo borra lo que se podía rehacer. Con el plano vacío, deshacer no hace nada.
   - Una opción (modo, ancho, límite, borde, material) se aplica a lo que se dibuja desde ese momento. Para cambiar lo ya dibujado se selecciona y se cambia (regla 15).
   - Un paso enlazado con algo del mundo guarda su posición en metros y su identificador. Si al rehacerlo ese objeto ya no existe, el punto queda en su posición sin enlace y se revalida.
   - **Cancelar último plano confirmado** es una acción aparte de cada herramienta: cancela el último plano confirmado con esa herramienta. Su botón dice qué cancela ("Cancelar camino confirmado, 120 m"). Solo se ofrece mientras ese plano no haya empezado.
   - Un plano ha **empezado** cuando tiene algún efecto irreversible: una planta retirada, material gastado, tierra movida o un tramo terminado. Un colono asignado o en camino no cuenta. Lo decide `construccion/obras`; la herramienta envía el comando y la simulación lo puede rechazar con su motivo.
   - Después de empezar solo cabe cancelar el encargo o el camino desde su ficha, y lo hecho se queda (`mundo/terraformacion`, regla 12; `logistica/caminos`, regla 11). El diálogo de cancelar lo recuerda. La ficha se abre sin herramienta (selección general), en Editar al seleccionar un camino o en la herramienta de terreno con Ctrl+clic sobre un encargo (regla 26).
   - Una edición confirmada que canceló obra pendiente (regla 15) no se puede cancelar con esta acción: lo pendiente ya se perdió.
   - En el modo de validación (regla 8) no hay cancelación de lo confirmado.
7. **Cambiar de herramienta y salir.**
   - Al cambiar de herramienta o salir de ella, cada una conserva su plano sin confirmar. El selector marca la herramienta que tiene un plano pendiente.
   - Un plano pendiente de una herramienta que no está activa se sigue viendo en el mundo, tenue y con la marca "pendiente", y no se puede tocar hasta volver a esa herramienta (elección del usuario, 2026-11-22).
   - "Descartar" pide confirmación si el plano tiene contenido.
   - Al guardar a mano o salir de la partida con algún plano sin confirmar, se pregunta una sola vez por todos los planos pendientes: confirmar los que no tengan problemas, descartarlos o seguir dibujando (que cancela el guardado o la salida).
   - El autoguardado no pregunta y no guarda los planos sin confirmar.
8. **Pausa** (elección del usuario, 2026-11-22).
   - Con el juego en pausa se puede trazar, editar, confirmar y cancelar. La obra empieza al reanudar.
   - **Modo de validación** (sin `construccion/obras`): el plano confirmado se aplica en el tick siguiente de la simulación; en pausa, al reanudar. No se puede cancelar.
   - Un plano confirmado que aún no se ha aplicado o no ha empezado se ve en el mundo con la marca "confirmado, pendiente".
9. **Opciones recordadas.** Cada herramienta recuerda sus últimas opciones (subherramienta, modo, límite, ancho, forma, borde y material del muro) mientras dura la partida; no se guardan. El imán (regla 11) y "respetar caminos" (regla 22) se activan cada vez que se abre la herramienta después de salir de ella; cambiar a la otra herramienta y volver no los toca (elección del usuario, 2026-11-22).

**B. Herramienta de caminos** (reglas de construcción: `logistica/caminos`)

10. **Subherramientas y opciones.** Las tres comparten el plano de caminos: lo que se traza, se edita o se convierte se acumula en él hasta confirmar.
    - **Trazar** (por defecto): dibuja caminos nuevos. Opciones: modo en planta (recto, libre o curva; en curva, tangente o de tres puntos), modo en alzado (seguir el terreno o rasante fija), límite de pendiente (sin límite o un valor), imán a nodos y tramos (activado por defecto; regla 11), ancho y tipo. En el MVP el tipo solo ofrece camino de tierra (`logistica/caminos`, Visión general).
    - **Editar:** selecciona y cambia lo construido, lo confirmado y lo que hay en el plano (regla 15).
    - **Sendero:** convierte un sendero en camino (regla 14).

    En Trazar, el clic coloca un punto (enganchado por el imán) y Ctrl+clic selecciona un nodo del plano. En Editar, el clic selecciona. En Sendero, el clic marca un punto. El cursor cambia de forma según lo que hará.
11. **Trazar.**
    - El primer clic empieza el trazo, sobre el terreno, sobre un nodo o sobre un camino existente.
    - **Punto resuelto.** En cada fotograma, la herramienta toma el punto del suelo bajo el cursor (`interfaz/camara-y-controles`, regla 10) y le aplica el imán. Si no hay punto bajo el cursor (fuera del mapa, cielo o ángulo rasante), no hay imán, ni fantasma, ni se coloca punto. El clic usa el punto resuelto de ese instante.
    - **Imán** (elección del usuario, 2026-11-22). Es una opción, "imán a nodos y tramos", activada por defecto y siempre activada al abrir la herramienta. Cerca de un nodo o de un camino (del mundo o del propio plano), el cursor se pega a él y el clic enlaza automáticamente, sin ningún paso más:
      - Un candidato (un nodo, o el punto de un tramo más cercano al cursor) engancha si su distancia en pantalla al cursor es como mucho `distancia_iman_px` y su distancia en el suelo como mucho `distancia_iman_max_m`, o si su distancia en el suelo es como mucho `separacion_nodos_min_m`. La distancia en pantalla se mide con la proyección de la cámara (`interfaz/camara-y-controles`, regla 10), con cada candidato a su cota.
      - Si el punto de enganche sobre un tramo queda a menos de `separacion_nodos_min_m` de un nodo, engancha a ese nodo.
      - Entre varios candidatos: un nodo gana a un tramo; después, el más cercano en pantalla; después, el de identificador menor.
      - El último nodo del trazo en curso no es candidato. Un clic a menos de `separacion_nodos_min_m` de él no coloca punto y lo dice.
      - Mientras se mantiene "suspender imán", no se pega a nada (para trazar junto a un camino sin unirse). Con la opción desactivada, el clic coloca el punto donde está el cursor; si cae dentro de la banda de un camino, sigue creándose la unión (`logistica/caminos`, regla 1).
    - **Clic sobre lo propio.** Con el plano terminado, un clic enganchado al extremo de un trazo lo prolonga (vuelve a Dibujando), un clic enganchado a un nodo intermedio o a un tramo propio empieza un trazo nuevo unido a él. Para seleccionar un nodo del plano sin enlazar se usa Ctrl+clic (regla 12).
    - **Camino fantasma** (elección del usuario, 2026-11-22). Mientras se traza, desde el último nodo hasta el punto resuelto se ve el camino que crearía el clic: su forma ya suavizada y ajustada, su ancho, su pendiente, su unión con lo que tenga el imán, lo que cambia en el camino existente y en el tramo anterior del trazo (en curva y en libre), y su validez. La geometría se actualiza en cada fotograma y es exactamente la del clic. La validez y el coste salen de la consulta de la vista previa (Requisitos visuales, respuesta): mientras no llega el resultado del punto actual, se ven los del anterior marcados "calculando". En modo libre, el fantasma es el trazo que se va dibujando.
    - **Anuncio antes del clic:** el punto de enganche se marca y un texto con icono dice qué pasará: "unión en T", "cruce en X", "unión a nodo (3 → 4 ramas)", "prolongar camino", "cerrar anillo" o "no se puede unir aquí", con su motivo. El fantasma marca también las uniones que crea por el camino.
    - Cada clic añade un nodo. En modo libre se dibuja manteniendo pulsado; el trazo se suaviza antes de buscar sus uniones (→ ADR). "Terminar trazo" cierra el trazo.
    - **Uniones especiales:**
      - Un trazo que pasa a menos de `separacion_nodos_min_m` de un nodo existente se une a ese nodo; no crea uniones nuevas a su lado.
      - Un trazo que va a lo largo de un camino existente, con su eje a menos de `separacion_nodos_min_m` del eje del camino, reutiliza esa parte, que se marca y no cuesta nada. Si el ancho o el tipo es distinto, esa parte es una edición del camino existente. Si va más lejos pero sus bandas se tocan, es un solape (no construible).
      - Un trazo que cruza varios caminos crea una unión en cada cruce. Los tramos que quedan entre uniones cumplen las mismas reglas que cualquier tramo.
      - No hay uniones sobre el tablero de una pasarela ni dentro de un vado (regla 3).
12. **Alzado.**
    - En rasante fija, cada nodo muestra su cota.
    - Con un nodo seleccionado (Ctrl+clic en Trazar, o clic en Editar), del plano o de lo construido, se puede escribir su altura o tomarla con el cuentagotas de cualquier punto del mapa. La altura de un nodo de unión con un camino existente no se puede cambiar: el campo lo dice ("manda el camino existente", `logistica/caminos`, regla 1).
    - En cada tramo se ve su pendiente y, si la hay, la altura ajustada junto a la original (`logistica/caminos`, regla 1).
13. **Cruce de cauces.**
    - Cuando el trazo cruza un cauce o una rambla (`logistica/caminos`, regla 9), la herramienta crea sola el tramo de cruce: la parte del trazo que está dentro del cauce.
    - Cuando el tramo de cruce entra en el plano, propone un vado si la profundidad actual es como mucho `profundidad_vadeable_max_m`, y una pasarela si no. La propuesta queda fija: si el agua cambia después, solo cambia su validez, no el tipo (elección del usuario, 2026-11-22).
    - El jugador lo cambia con el botón que aparece sobre el cruce.
    - Un vado más largo que `longitud_vado_max_m` no es construible (`logistica/caminos`, regla 9).
    - En una pasarela ajusta la altura arrastrando o escribiendo. La propuesta inicial sale de la F2.
    - Si el tramo de cruce es más largo que `luz_pasarela_max_m` (un cruce oblicuo o un trazo que sigue el cauce), la pasarela no es construible (`logistica/caminos`, casos límite) y el motivo lo dice.
    - El cruce muestra la profundidad actual del agua, la altura de la orilla más baja, la altura del tablero sobre el agua, la madera y el aviso de que el nivel cambia con las estaciones.
    - Los tramos de acceso de una pasarela son rasante fija (`logistica/caminos`, regla 9): al cambiar su altura, el plano recalcula y muestra sus pendientes y sus cortes.
14. **Convertir un sendero** (elección del usuario, 2026-11-22). Con la subherramienta Sendero se marcan dos puntos sobre senderos. La herramienta añade al plano un trazo que sigue el desgaste entre ellos, con las reglas de caminos ya aplicadas, y se edita como cualquier trazo. Un clic fuera de un sendero no marca nada y lo dice.
15. **Editar** (B: logistics, característica 8), con la subherramienta Editar.
    - Se edita lo construido, lo confirmado y lo que ya está en el plano. Al seleccionar un camino aparecen sus nodos y su ficha (con el botón de cancelar si está en obra).
    - Se puede:
      - mover un nodo arrastrando;
      - añadir un nodo con clic sobre un tramo del camino seleccionado (el camino sigue siendo uno);
      - borrar un nodo: si tiene dos ramas, sus vecinos se unen con un tramo; si es un nodo de unión, se borran los tramos que llegan a él;
      - dividir el camino en un nodo (quedan dos caminos que comparten ese nodo);
      - borrar un segmento;
      - cambiar el ancho o el tipo de lo seleccionado;
      - reunir dos nodos sueltos arrastrando uno sobre otro;
      - cambiar el tipo de cruce de un vado o una pasarela.
    - Las ediciones se acumulan en el plano de caminos hasta confirmar, con su coste (`logistica/caminos`, regla 11): los tramos que llegan a los nodos tocados y los que se crean o se parten por cruces nuevos.
    - Si al borrar una rama un nodo queda con dos ramas del mismo tipo y ancho, el nodo desaparece y los dos tramos se unen. Si son distintos, el nodo se queda.
    - Si toca un tramo en obra (también al crear una unión sobre él), al confirmar se pide confirmación aparte y se explica que lo pendiente de ese tramo se cancela.
16. **Consulta.** Al pasar el cursor sobre un tramo se ve una ficha con tipo, ancho, pendiente, estado y motivo (por ejemplo, "cortado: agua 0,7 m sobre el vado").

**C. Herramienta de terreno** (reglas de construcción: `mundo/terraformacion`)

17. **Subherramientas:** nivelar (allanar), excavar, rellenar (elevar), plano inclinado, terraza y muro (`mundo/terraformacion`, regla 1; B: world-generation, "Terraformación"; elección del usuario, 2026-11-22). En la herramienta de terreno el clic siempre dibuja, también sobre un camino o un encargo existente.
18. **Forma.**
    - Nivelar, excavar, rellenar y plano inclinado se dibujan en modo área (un polígono por clics, o un rectángulo arrastrando) o en modo lineal (una polilínea con ancho entre `ancho_trazo_min_m` y `ancho_trazo_max_m`).
    - Terraza se dibuja en modo área. Muro se dibuja en modo lineal.
    - **Borde:** en modo área, el jugador elige si el borde del encargo lleva talud o muro (madera o piedra) (`mundo/terraformacion`, reglas 8 y 9).
    - Mientras se dibuja, el área o la polilínea se cierra o se prolonga hasta el punto bajo el cursor (área fantasma).
19. **Altura objetivo.**
    - En modo área, una cota única. Se toma con el cuentagotas y se ajusta escribiéndola o a pasos de `paso_altura_m`.
    - En modo lineal, por defecto, una profundidad o altura relativa al terreno del primer vértice y una pendiente de fondo desde él, para que una zanja pueda bajar por la ladera. Como opción, una cota escrita en cada vértice. El ancho del trazo es el del fondo; los taludes quedan fuera, en la huella (regla 22b). Donde el fondo queda por encima del terreno, ese tramo no se excava y lleva el aviso "tramo sin excavar" (elección del usuario, 2026-11-22).
    - Se muestra como cota absoluta y como diferencia con el terreno: la mínima y la máxima dentro del área.
    - Lo que cambia cada subherramienta lo define `mundo/terraformacion` (regla 1 y F1).
20. **Plano inclinado** (elección del usuario, 2026-11-22).
    - En modo área, la entrada es: el área; el borde inicial (un segmento, dos clics); su cota; el borde final; su cota. El campo de altura apunta en cada momento al borde que se está definiendo. Las rectas de los dos bordes no pueden cortarse dentro del área.
    - En modo lineal, los bordes son el principio y el final de la polilínea, cada uno con su cota.
    - La altura objetivo de cada punto sale de la F1. Más allá de cada borde, la cota es la de ese borde.
    - Se ve su pendiente máxima real. Si la superficie de tierra queda más empinada que `angulo_talud_max_grados` de su sustrato, esa parte no es construible (`mundo/terraformacion`, regla 8).
21. **Terraza** (elección del usuario, 2026-11-22).
    - Sobre una ladera, el jugador dibuja el área y elige la altura de escalón (o el número de escalones) y el borde: muro (madera o piedra) o talud.
    - Un **escalón** es un salto de altura con la plataforma que queda encima. La altura de escalón va de `altura_escalon_min_m` a `altura_escalon_max_m` y, con muro, nunca pasa de `altura_muro_max_m` del material. Con "número de escalones", la altura resultante (desnivel ÷ número) se valida igual.
    - **Generación:** los bordes de los escalones siguen las curvas de nivel del terreno dentro del área, suavizadas. La cota del primer escalón se elige para que el corte y el relleno de tierra (sin contar la roca, que no rellena: `mundo/terraformacion`, regla 7) se equilibren lo más posible. Si el desnivel no es múltiplo de la altura de escalón, el escalón más alto es parcial; si ese resto es menor que `altura_escalon_min_m`, no hay escalón parcial y el resto queda en el terreno natural.
    - Hace falta al menos un escalón completo: si el desnivel del área es menor que la altura de escalón, el plano no es construible, con el motivo "no hay desnivel para escalones".
    - En el MVP la terraza solo se hace en laderas que la admiten: no es construible si el área contiene un cauce o una rambla, ni la plataforma de un escalón cuyo ancho llano útil (lo que queda llano tras su talud o su muro) sea menor que `ancho_llano_min_m`, con su motivo.
    - La herramienta genera los encargos de allanar, elevar y muro (`mundo/terraformacion`, regla 10) como un **lote**: entre ellos no hay solape, el muro de cada escalón va antes que el corte y el relleno de al lado (`mundo/terraformacion`, regla 9), y se cancelan juntos. La vista previa muestra cada escalón, su borde y su ancho llano útil.
22. **Respetar caminos.**
    - Viene activada siempre al abrir la herramienta (elección del usuario, 2026-11-22). Los caminos, también los que están en obra, hacen de borde duro (`logistica/caminos`, regla 12; `mundo/terraformacion`, regla 11).
    - Si un camino atraviesa el área, la obra se hace a los dos lados, cada uno con su talud o muro contra el camino (elección del usuario, 2026-11-22). Solo queda excluida la franja del camino, que se raya como "excluida".
    - Si un talud no cabe entre la obra y el camino, esa parte no es construible.
    - Al desactivarla, el plano raya las partes de camino que se perderían y dice cuántos metros son. Al confirmar, se pide una confirmación aparte: "se perderán N m de camino; no se recuperan".

    **22b. Huella** (elección del usuario, 2026-11-22). La huella de un encargo es su polígono más los taludes y muros que añade, que quedan fuera del polígono dibujado. El margen del río, los edificios, el solape, "respetar caminos" y la pérdida de camino se validan con la huella. Petición a terraformación para que lo fije en su regla 8.
23. **Muro suelto.**
    - Es un escalón lineal. La entrada es: la línea del muro; la cota de un lado; la cota del otro, o "terreno natural" para el lado que se queda a la altura del terreno. El campo de altura apunta al lado que se está definiendo.
    - Genera en un mismo encargo el muro y el corte o el relleno de sus dos lados (`mundo/terraformacion`, reglas 1 y 9). Cada lado ocupa la mitad del ancho del trazo, y su borde exterior lleva talud hasta el terreno, que forma parte de la huella (regla 22b; elección del usuario, 2026-11-22).
    - Si el desnivel supera `altura_muro_max_m` del material, el plano añade el talud encima y lo muestra (`mundo/terraformacion`, casos límite).
24. **Acopios.**
    - La acción "colocar acopio" pone un acopio a mano.
    - El plano señala a qué acopio irá el excedente. Si no hay ninguno, muestra dónde se creará el automático (`mundo/terraformacion`, casos límite).
25. **Avisos y problemas del plano:** los de la tabla de la regla 3 (solape, margen del río, bajo un edificio, tramos bajo el agua, muro demasiado alto, tierra que falta, cauces), cada uno con su clase.
26. **Encargos confirmados.** No se editan; se cancelan (`mundo/terraformacion`, regla 12). Con la herramienta de terreno, Ctrl+clic sobre un encargo lo selecciona y abre su ficha; sin herramienta, se selecciona con un clic. La ficha muestra el progreso por tramos, los estados "esperando tierra" e "inundado" y el botón de cancelar.

### Estados y transiciones

Estados de cada herramienta (cada una tiene los suyos y su propio plano; en caminos, el plano lo comparten sus tres subherramientas):

| Estado | Pasa a | Cuándo |
|---|---|---|
| Sin plano | Dibujando | Colocar punto o marcar punto de sendero |
| Sin plano o Plano | Seleccionando | En Editar, clic sobre un camino o un nodo; en terreno, Ctrl+clic sobre un encargo |
| Dibujando | Dibujando | Colocar punto; "volver" o deshacer con más de un punto en el trazo |
| Dibujando | Plano | "Terminar trazo" con un trazo válido; o el trazo queda vacío ("volver", deshacer o un trazo de un solo punto o un área menor que `area_min_m2` al terminar) y hay otros trazos |
| Dibujando | Sin plano | El trazo queda vacío y no hay otros trazos |
| Dibujando | Sin plano | Confirmar: termina el trazo y confirma (regla 4) |
| Plano | Dibujando | Colocar punto (trazo nuevo, o prolongar un extremo: regla 11) |
| Plano | Plano con nodo seleccionado | Ctrl+clic sobre un nodo del plano (Trazar) o selección de un borde u objetivo (terreno) |
| Plano con nodo seleccionado | Plano | "Volver" |
| Plano con nodo seleccionado | Dibujando | Colocar punto (suelta el nodo) |
| Seleccionando | Plano | Mueve, añade, borra, divide, reúne o cambia algo (la edición entra en el plano) |
| Seleccionando | Sin plano o Plano | "Volver" (vuelve al estado anterior a la selección) |
| Plano (o Dibujando) | Sin plano | Confirmar, sin nada no construible y sin diferencias con lo visto (regla 4) |
| Plano (o Dibujando) | Plano | Confirmar con problemas, o con diferencias tras revalidar: no se envía y la vista va al problema o marca la diferencia |
| Cualquiera con plano | Sin plano | Descartar, aceptado en su confirmación (regla 7) |
| Cualquiera | Fuera de la herramienta | "Volver" sin nada más que hacer (regla 2b); el plano se conserva |

Cambiar de herramienta o salir de ella no cambia el plano de ninguna de las dos (regla 7). Cambiar de subherramienta suelta la selección y cancela el gesto en curso; el plano no cambia.

**Plano confirmado** (lo guarda la simulación; la herramienta solo lo muestra):

| Estado | Pasa a | Cuándo |
|---|---|---|
| Confirmado sin empezar | Cancelado | "Cancelar último plano confirmado" o cancelar desde su ficha |
| Confirmado sin empezar | Empezado | Primer efecto irreversible (regla 6) |
| Confirmado sin empezar | Lo que decida obras | Deja de ser construible antes de empezar (casos límite) |
| Empezado | Cancelado (lo hecho se queda) | Cancelar desde su ficha |
| Empezado | Terminado | Obras lo termina |

### Interacción con otros sistemas

| Sistema | Entra a la herramienta | Sale de la herramienta | Dueño |
|---|---|---|---|
| logistica/caminos | Validación del plano, ajustes, costes, red y estados, uso (senderos) | Comandos: plano, edición, cancelar | Caminos: las reglas. Herramienta: cómo se muestran |
| mundo/terraformacion | Validación, balance, coste, avisos, estados de tramos | Comandos: encargo, lote de terraza, acopio, cancelar | Terraformación |
| agua/hidrologia | Profundidad actual del agua, cota de su superficie, cauces y ramblas | — | Hidrología |
| construccion/obras | Si un plano ha empezado; aceptación o rechazo de una cancelación | — | Obras |
| interfaz/camara-y-controles | Teclas de cada acción y su resolución por contexto; punto del suelo bajo el cursor; proyección a pantalla; llevar la vista a un punto | Lista de acciones con su contexto y su condición; peticiones de llevar la vista | Cámara y controles: la asignación. Herramienta: sus acciones |
| interfaz/capas-de-informacion | (Opcional) capa de pendiente o de agua mientras se traza | — | Capas |

La herramienta es presentación: lee el estado y envía comandos. La validación y los costes de la vista previa los calcula la simulación con las reglas de caminos y terraformación, sin duplicarlas (→ ADR: consulta sin cambiar el estado).

### Extensión: canales, zonas y edificios (orden 25)
[Por diseñar] Se diseña cuando existan las especificaciones de `agua/obras-hidraulicas`, `produccion/zonas` y `construccion/edificios` (B: water "Canales y Acequias"; B: zone-system "Cómo Abre el Jugador el Editor de Zona").

## Fórmulas

Las reglas numéricas de construcción son de `logistica/caminos` (F2–F5) y `mundo/terraformacion` (F1–F5) y se citan, no se repiten. Aquí solo están los cálculos propios de la herramienta.

### F1. Altura objetivo de un plano inclinado

La fórmula h(p) se define como:

`h(p) = h_inicio + (h_fin − h_inicio) × t(p)`

- En modo área: `t(p) = 0` si `s_ini(p) ≤ 0`; `t(p) = 1` si `s_fin(p) ≤ 0`; si no, `t(p) = s_ini(p) / (s_ini(p) + s_fin(p))`.
- En modo lineal: `t(p) = s(p) / L`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h_inicio, h_fin | float | — | m | calculado | Cotas de los bordes inicial y final (cuentagotas o escritas) |
| s_ini(p) | float | — | m | calculado | Distancia en planta de p a la recta del borde inicial, positiva hacia el borde final |
| s_fin(p) | float | — | m | calculado | Distancia en planta de p a la recta del borde final, positiva hacia el borde inicial |
| s(p), L | float | 0–L; L ≥ `separacion_bordes_min_m` | m | calculado | Modo lineal: posición de p proyectada sobre el eje de la polilínea, medida a lo largo del eje desde el principio, y longitud del eje |
| separación de los bordes | float | ≥ `separacion_bordes_min_m` | m | calculado | Distancia mínima entre los dos segmentos de borde, que la herramienta exige al colocar el segundo |

**Rango de salida:** entre h_inicio y h_fin, sin extrapolar: fuera de la franja entre los bordes, la cota es la del borde más cercano en ese sentido. Las rectas de los bordes no se cortan dentro del área (regla 20), así que dentro de la franja `s_ini + s_fin > 0`. Con bordes no paralelos la pendiente varía; la que se muestra y se valida es la máxima real.
**Ejemplo:** bordes paralelos de 120 m a 123 m a 30 m de distancia: a 10 m del inicio, s_ini = 10 y s_fin = 20, así que h = 121 m; la pendiente es atan(3/30) = 5,7° (10 %). A 5 m por detrás del borde inicial, h = 120 m.

La pendiente se muestra en grados y en porcentaje: `pendiente_% = 100 × tan(pendiente_grados)` (conversión matemática, constante universal). Por encima de 85° solo se muestra en grados.

### F2. Altura propuesta de una pasarela

La fórmula altura_propuesta se define como:

`altura_propuesta = min(altura_pasarela_max_m, max(altura_pasarela_min_m, profundidad_actual + holgura_pasarela_m, altura_orilla))`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| profundidad_actual | float | ≥ 0 | m | calculado | Agua sobre el punto más bajo del lecho que cruza, ahora (`agua/hidrologia`). La altura de la pasarela se mide sobre ese mismo punto (`logistica/caminos`, regla 9) |
| altura_orilla | float | ≥ 0 | m | calculado | Cota de la más baja de las dos orillas donde el trazo cruza, menos la cota de ese punto del lecho. Con ella el tablero queda a ras de la orilla y los accesos no tienen que cavar |
| holgura_pasarela_m | float | 0,1–1; > `histeresis_agua_m`; ≤ `altura_pasarela_max_m` − `altura_pasarela_min_m` | m | data/ | Margen sobre el agua actual en la propuesta |
| altura_pasarela_min_m, altura_pasarela_max_m | float | min < max | m | data/ | Rango de altura, de `logistica/caminos` |

**Rango de salida:** de `altura_pasarela_min_m` a `altura_pasarela_max_m`. Avisos de margen del cruce (construible con aviso, regla 3), además del aviso estacional que lleva todo cruce:
- `profundidad_actual + holgura_pasarela_m ≤ altura_propuesta`: sin aviso de margen.
- `profundidad_actual < altura_propuesta < profundidad_actual + holgura_pasarela_m`: "margen escaso: X m sobre el agua".
- `profundidad_actual ≥ altura_propuesta`: "el tablero quedará bajo el agua actual: nacerá Cortada". Caminos permite construirla y estará Cortada mientras el agua llegue al tablero (`logistica/caminos`, regla 9 y estados).

Las comparaciones se hacen con `tolerancia_geometrica_m`.
**Ejemplo:** con `holgura_pasarela_m` = 0,2, el rango de 0,5 a 4 m y las orillas a 0,5 m o menos sobre el lecho: con 0,3 m de agua, 0,5 m sin aviso de margen; con 0,1 m, el mínimo, 0,5 m; con 0,8 m, 1,0 m; con 3,8 m, 4 m sin aviso de margen; con 3,9 m, 4 m y "margen escaso: 0,1 m"; con 4,5 m, 4 m y "nacerá Cortada". En una rambla seca con la orilla más baja a 3 m sobre el lecho, 3,0 m; con 5 m, el máximo, 4 m.

## Casos límite

- **Si se termina un trazo con un solo punto, o un área con superficie menor que `area_min_m2`:** ese trazo se descarta sin preguntar.
- **Si no hay punto bajo el cursor** (fuera del mapa, cielo o ángulo rasante; `interfaz/camara-y-controles`, regla 10): no se coloca punto y el cursor lo indica con forma, no solo con color.
- **Si un clic se rechaza** (a menos de `separacion_nodos_min_m` del último nodo, segundo borde a menos de `separacion_bordes_min_m`, fuera de un sendero en Sendero): no se coloca nada y un mensaje breve dice por qué.
- **Si el estado cambia mientras se dibuja** (sube el agua, termina otra obra o aparece un sendero): la vista previa se recalcula con el estado actual y la validez puede cambiar. Al confirmar se revalida (regla 4).
- **Si un plano confirmado deja de ser construible antes de empezar** (por ejemplo, otra obra cambia el terreno): lo resuelve `construccion/obras`. La herramienta lo muestra en la ficha del plano.
- **Si el jugador cancela justo cuando el plano acaba de empezar:** la simulación rechaza la cancelación y la herramienta muestra su motivo: "ya ha empezado: cancélalo desde su ficha; lo hecho se queda".
- **Si un plano de caminos y uno de terreno sin confirmar se solapan:** cada uno se valida contra lo confirmado, no contra el otro plano. El conflicto aparece al confirmar el segundo: su revalidación (regla 4) lo encuentra, con las reglas de solape de cada especificación.
- **Si se hace clic sobre un camino y un encargo a la vez:** en Editar se selecciona el camino; en la herramienta de terreno el clic dibuja y Ctrl+clic selecciona el encargo.
- **Si el cuentagotas toma la altura de un punto con agua** (profundidad de al menos `profundidad_visible_min_m` de hidrología): por defecto toma la del lecho y muestra también la de la superficie. Con el modificador de superficie toma la de la superficie, etiquetada "superficie del agua, hoy".
- **Si el cuentagotas toma la altura sobre un acopio o sobre un encargo pendiente:** toma la del terreno actual de debajo, porque el acopio no es terreno y el encargo aún no está hecho (`mundo/terraformacion`, casos límite).
- **Si se escribe una altura muy por encima o por debajo del terreno:** se acepta, porque terraformación no pone límite (`mundo/terraformacion`, regla 11). El coste y los taludes lo hacen evidente. El campo solo rechaza lo que no es un número.
- **Si el trazo libre se cruza consigo mismo:** se crea un nodo X, como con otro camino (`logistica/caminos`, regla 1).
- **Si el último punto de un trazo engancha con su primer nodo:** el trazo cierra un anillo. Un anillo necesita al menos tres nodos.
- **Si los dos puntos de "convertir un sendero" no están unidos por desgaste continuo:** la propuesta sigue el desgaste donde lo hay, une los huecos con tramos rectos y los señala.
- **Si el sendero sigue un cauce o una rambla:** la parte dentro del cauce es un tramo de cruce, con su límite de luz (regla 13).
- **Si un plano inclinado tiene los dos bordes a la misma altura:** es válido y equivale a nivelar.
- **Si no hay madera, piedra o tierra suficiente:** el plano lo avisa, pero no bloquea. Es un recurso que puede llegar después, y la espera la gestiona obras.
- **Si se guarda a mano o se sale de la partida con un plano sin confirmar:** se pregunta antes (regla 7). Los planos sin confirmar no se guardan, porque son estado de la interfaz.
- **Si se cambia de herramienta con un plano a medias y se vuelve:** el plano sigue igual, con su historial de pasos.
- **Diferido a `partida/opciones-y-mods`:** cambiar la asignación de teclas a mitad de un trazo. En el MVP no hay reasignación (`interfaz/camara-y-controles`, regla 17); las acciones se resuelven por su nombre en cada entrada.

## Dependencias

**Herramientas de trazado depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| logistica/caminos (borrador) | Fuerte | Reglas y validación del plano, ajustes, costes, red, estados, senderos; recibe los comandos de caminos | — |
| mundo/terraformacion (borrador) | Fuerte | Validación, balance, coste, avisos y estados de los encargos; recibe los comandos de terreno | — |
| interfaz/camara-y-controles (borrador) | Fuerte | Asignación y resolución de las acciones por contexto y condición; punto del suelo bajo el cursor; proyección a pantalla; llevar la vista a un punto | — |
| agua/hidrologia (borrador) | Débil | Profundidad del agua, cota de su superficie, cauces y ramblas (cruces, cuentagotas, avisos) | — |
| construccion/obras | Débil | Si un plano ha empezado (efecto irreversible, regla 6); aceptar o rechazar una cancelación | Modo de validación: se aplica en el tick siguiente y no se cancela (regla 8) |
| interfaz/capas-de-informacion | Débil | Capa de pendiente o de agua mientras se traza | Sin capa: la herramienta muestra solo su propia vista previa |
| interfaz/avisos | Débil | Avisos de Cortado y de camino partido (los emite caminos) | — |

**Dependen de herramientas de trazado:**
- la extensión (orden 25): `agua/obras-hidraulicas`, `produccion/zonas` y `construccion/edificios`;
- `interfaz/ayuda`.

Caminos, terraformación y cámara y controles ya la nombran. Hidrología no la nombra entre sus dependientes: es una dependencia débil de lectura, y se añadirá cuando se toque hidrología.

Caminos (regla 9: longitud del vado y uniones sobre cruces; regla 11: unión sobre un tramo en obra) y terraformación (regla 8: huella y talud no construible; regla 10: lote de terraza; F5; requisitos de interfaz) recogen lo que esta especificación necesitaba (revisión del 2026-11-22).

**Peticiones a otras especificaciones** (no bloquean esta):
- `agua/hidrologia`: un nivel de referencia de crecida por cauce, para mostrar "ahora X m · crecida habitual Y m" en los cruces.
- `interfaz/camara-y-controles` (se recogen en su segunda revisión): asignar Ctrl+clic a "seleccionar nodo del plano" (Trazar) y a "seleccionar encargo" (Terreno); condición de Tab "plano con problemas o avisos"; condiciones de forma y borde (O, U) solo con la herramienta de terreno; cadena de "volver" de la regla 2b.

## Parámetros (van a data/)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `distancia_iman_px` | 12 | 4–40 | Imposible trazar cerca de un camino sin unirse | Cuesta acertar en un nodo | Regla 11 |
| `distancia_iman_max_m` | 5 | 2–20; ≥ `separacion_nodos_min_m` | Con zoom lejano se engancha a caminos lejanos | Con zoom lejano no se acierta | Regla 11 |
| `paso_altura_m` | 0,25 | 0,05–1 | Ajuste grueso | Muchos pasos para cambiar 1 m | Regla 19 |
| `separacion_bordes_min_m` | 2 | 0,5–10 | No se pueden hacer planos inclinados cortos | Bordes casi encima uno del otro | F1 |
| `holgura_pasarela_m` | 0,2 | 0,1–1; > `histeresis_agua_m`; ≤ `altura_pasarela_max_m` − `altura_pasarela_min_m` | Pasarelas propuestas más caras de lo necesario | La propuesta se corta con cualquier subida | F2 |
| `ancho_trazo_min_m` / `ancho_trazo_max_m` | 1 / 20 | 0,5–50; el mínimo ≥ lado de la celda (→ ADR) | — | Zanjas más finas que la celda del terreno | Regla 18 |
| `altura_escalon_min_m` / `altura_escalon_max_m` | 0,5 / 3 | 0,2–5; min ≤ max; min ≤ `altura_muro_max_m` de cada material | Escalones irreales | Terrazas con cientos de escalones | Regla 21 |
| `ancho_llano_min_m` | 2 | 1–10 | Pocas laderas admiten terraza | Plataformas inútiles | Regla 21 |
| `area_min_m2` | 4 | 1–50 | No se pueden hacer encargos pequeños | Encargos degenerados por un clic doble | Casos límite |
| `tolerancia_geometrica_m` | 0,001 | 0,0001–0,01 | Puntos distintos tratados como iguales | Falsos solapes por redondeo | Uniones (Requisitos visuales), F2 |

Se usan sin duplicarlos los parámetros de `logistica/caminos` (`profundidad_vadeable_max_m`, `altura_pasarela_min_m`, `altura_pasarela_max_m`, `luz_pasarela_max_m`, `longitud_vado_max_m`, `histeresis_agua_m`, `radio_curva_min_m`, `separacion_nodos_min_m`…), de `mundo/terraformacion` (`altura_muro_max_m`, `angulo_talud_max_grados`, `margen_borde_rio_m`…), de `agua/hidrologia` (`profundidad_visible_min_m`) y de `interfaz/camara-y-controles` (asignación por defecto, `umbral_arrastre_px`).

`distancia_iman_px` está en píxeles de pantalla para que el imán se sienta igual con cualquier zoom, y sus topes en metros evitan nodos demasiado juntos o enganches lejanos. Con zoom muy cercano el mínimo en metros manda y el imán se ve más grande que 12 px; el anillo del imán se dibuja con su radio real. En el MVP no se puede cambiar desde el juego (no hay opciones: `interfaz/camara-y-controles`, regla 17); un modder sí, en `data/`.

## Requisitos visuales y sonoros

Mientras se use greybox, lo que cuenta es que se lea; el arte final llegará después.

- **Plano sobre el terreno.** Es translúcido y no se confunde con lo construido.
  - Un camino en plano se ve como una banda de su ancho real con sus nodos. La simulación entrega tramos y uniones como polígonos que no se solapan: cada zona tiene un solo dueño (un tramo o una unión). Se rellenan con una transparencia constante y un solo borde por polígono, de modo que las uniones no se ven más oscuras que los tramos y no hay huecos.
  - Un encargo de terreno se ve como la superficie objetivo superpuesta (`mundo/terraformacion`, requisitos visuales), sin parpadeo donde coincide con el terreno actual. Lo que queda bajo el terreno actual se sigue viendo por su contorno y su rayado de corte.
- **Validez sin depender del color** (regla 3):
  - construible: contorno continuo;
  - ajustada: la forma original como silueta discontinua, con la etiqueta del ajuste;
  - construible con aviso: contorno continuo con un triángulo y el motivo en texto;
  - no construible: rayado diagonal, un icono de prohibido y el motivo en texto. En una unión se raya el polígono de la unión.
  - Las clases se distinguen en escala de grises.
- **Cortes y rellenos:** los cortes con rayado y flechas hacia abajo, los rellenos con punteado y flechas hacia arriba. Los taludes y muros añadidos se ven con su forma, y un talud no construible con el rayado de no construible. Lo excluido por "respetar caminos" se ve con su propio rayado. Si se superponen patrones, gana el de la clase más grave.
- **Patrones a escala de pantalla:** rayados, punteados, chevrones y contornos tienen un tamaño y un grosor mínimos en píxeles. Con la vista lejana, cuando un patrón ya no se lee, se sustituye por un contorno grueso y el icono. Es la única excepción a "lo dibujado es lo validado": se ensancha el trazo en pantalla, no la geometría.
- **Pendiente:** marcas en forma de chevrón que apuntan cuesta arriba y cuyo número crece con la pendiente, para leerla de un vistazo sin números, y una leyenda breve. La etiqueta numérica se ve siempre en los tramos ajustados o con problema, y en los demás al pasar el cursor o al acercar la vista (para no saturar el plano).
- **Cruces de cauce:** un icono distinto para vado y para pasarela, con su botón de cambio. En la pasarela se dibuja el nivel actual del agua bajo el tablero propuesto; si el tablero queda bajo el agua, el tablero se dibuja por encima y el solape se marca sin depender del color.
- **Camino fantasma:** forma parte del mismo dibujo que el plano (mismos polígonos, sin relleno propio encima), con el borde animado o más tenue para distinguirlo de lo ya colocado, y con la misma marca de validez que tendrá al hacer clic. Mientras calcula, la marca de validez se ve atenuada con "calculando".
- **Imán y uniones:** antes del clic, el punto de enganche se marca con un anillo del radio real del imán y el anuncio de la regla 11 (icono y texto).
- **Uniones, cruces e intersecciones (requisito del usuario, 2026-11-22).** Son el punto de mayor riesgo de la herramienta. Antes del clic, la vista previa muestra cómo quedará cada unión, incluido lo que cambia del camino existente, y cualquier unión que no se pueda resolver se marca como no construible con su motivo. La unión de la vista previa es la misma que se construye. El catálogo mínimo que se tiene que validar es este:
  - **Tipo:** T y X; unión en un nodo existente o a mitad de un tramo; unión sobre una curva; prolongación desde el extremo de un camino; cierre de un anillo; camino que se cruza consigo mismo; trazo que pasa por un nodo o cerca de él; trazo que va por encima de un camino existente; trazo que cruza varios caminos.
  - **Ángulo:** desde perpendicular hasta muy agudo, incluidos los tramos casi paralelos que se solapan sin llegar a cruzarse.
  - **Número de ramas en un mismo nodo:** 3, 4, 5 o más.
  - **Proximidad:** dos o más uniones o cruces muy cerca entre sí, una unión a menos de `separacion_nodos_min_m` de un nodo, una unión junto a una curva cerrada y una unión junto a un vado o una pasarela o sobre ellos.
  - **Diferencias entre ramas:** anchos distintos, alturas distintas (`logistica/caminos`, regla 1) y modos en alzado distintos.
  - **Estado de lo existente:** unión con un camino en obra, junto a un cruce Cortado o con un nodo suelto.
  - **Edición:** mover un nodo de unión (también hasta crear cruces nuevos), borrar una rama de un nodo con varias, borrar un nodo de unión entero, dividir un tramo junto a una unión, y una terraformación sin "respetar caminos" que parte un nodo de tres o más ramas.
  - **Orden y persistencia:** trazar A y luego B da la misma topología que B y luego A; guardar y cargar conserva las uniones; cancelar un plano con uniones devuelve a los nodos existentes sus ramas.

  [PREGUNTA] Faltan los límites de las uniones, que son de `logistica/caminos`: el ángulo mínimo, el número máximo de ramas en un nodo, la distancia mínima entre dos uniones y la forma de la unión entre ramas de distinto ancho. Se decidirán cuando corresponda (usuario, 2026-11-22).
- **Edición:** asideros en los nodos; el seleccionado se distingue por forma y tamaño.
- **Respetar caminos desactivada:** las partes de camino que se perderían, rayadas.
- **Acopio:** una línea del encargo al acopio que recibirá el excedente.
- **Plano confirmado pendiente:** una marca en el mundo hasta que empieza o se aplica (regla 8).
- **Lo que necesita la vista:**
  - la geometría del plano y del camino fantasma, con los polígonos de cada tramo y de cada unión, con su cota y un identificador estable;
  - la clase de cada parte y sus motivos;
  - la forma original y la ajustada;
  - corte y relleno de cada punto;
  - costes, existencias y balance;
  - profundidad del agua en los cruces.

  Todo lo calcula la simulación (Interacción con otros sistemas).
- **Respuesta:** la vista previa sigue al cursor sin retraso perceptible. Objetivo propuesto: el punto resuelto y la geometría del fantasma en el mismo fotograma (unos 16 ms); la validación y los costes de un plano de 1 km en menos de 100 ms, mostrando mientras tanto el resultado anterior marcado como "calculando" (→ ADR). Al mover el cursor solo se redibuja lo que cambia.
- **Sonido:** colocar un nodo, engancharse a una unión, aparición de una parte no construible, confirmar, deshacer y descartar, cada uno con un sonido distinto y discreto; ninguno es la única señal de algo. Lo especifica el sound-designer.

## Requisitos de interfaz

- **Selector de herramienta:** caminos y terreno, con la marca de plano pendiente (regla 7). Dentro de cada una, sus subherramientas y opciones (reglas 10 y 17–23) con el valor actual a la vista.
- **Resumen del plano** fijo en pantalla (regla 5), con sus estados vacío, calculando y lleno, y el **botón de confirmar** con el contador de problemas y de avisos y "siguiente problema" (regla 4).
- **Campo numérico de altura** para nodos, alturas objetivo, bordes, lados del muro y pasarelas (reglas 12, 13, 19, 20 y 23), con la cota absoluta y la diferencia con el terreno. La altura de una pasarela se escribe sobre el lecho.
  - Mientras tiene el foco, solo actúan sus teclas (`interfaz/camara-y-controles`, regla 15). Solo admite dígitos, signo y separador decimal.
  - Intro aplica el valor y Esc lo revierte, sin descartar el plano; los dos sueltan el foco. Un clic fuera aplica el valor si es válido y si no lo revierte.
  - Un valor que no es un número se rechaza con un mensaje (texto e icono) y el campo conserva el foco.
  - Acepta coma y punto decimal.
  - La vista previa se recalcula al aplicar el valor.
- **Fichas** de tramo (regla 16), de camino seleccionado (regla 15) y de encargo (regla 26).
- **Diálogos:** guardar o salir de la partida con planos sin confirmar (regla 7), descartar un plano con contenido (regla 7), editar un tramo en obra (regla 15), desactivar "respetar caminos" al confirmar (regla 22) y cancelar un plano empezado (regla 6).
- **Mensajes breves** para los clics rechazados (casos límite).
- Cada control muestra su acción y su atajo al pasar el cursor. Cada acción de la regla 2 tiene un control en pantalla, también las que usan teclas que no todos los teclados tienen. Todos los textos se pueden traducir, también los motivos con números.
- **Accesibilidad:** nada solo por color, texto legible a la distancia normal de juego, imán que se puede desactivar y alternativa a mantener pulsado y arrastrar (`interfaz/camara-y-controles`, regla 18).

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| logistica/caminos | Reglas 1–5 (red, modos, prioridad de alturas, política del plano), 9, 11, 12 y 15; F2–F5; casos límite; `profundidad_vadeable_max_m`, `altura_pasarela_min_m`, `altura_pasarela_max_m`, `luz_pasarela_max_m`, `longitud_vado_max_m`, `histeresis_agua_m`, `separacion_nodos_min_m`; requisitos de interfaz | Reglas 3, 4, 10–16 y 22; F2 |
| mundo/terraformacion | Reglas 1, 2, 7–12; F1–F5; casos límite (solape, acopios, muro con talud, encargo sin cambios); `altura_muro_max_m`, `angulo_talud_max_grados`, `margen_borde_rio_m`; requisitos de interfaz | Reglas 3, 5 y 17–26; F1 |
| agua/hidrologia | Profundidad del agua, cota de su superficie, cauces y ramblas; `profundidad_visible_min_m` | Reglas 3, 13 y 21; F2; casos límite |
| interfaz/camara-y-controles | Reglas 10 (punto bajo el cursor, proyección), 14 (selección con herramienta activa), 15–19 (contextos, niveles, condiciones, "volver", asignación, sin reasignación, alternativas); `umbral_arrastre_px` | Reglas 1, 2, 9, 11, 12 y 26; casos límite; requisitos de interfaz |
| construccion/obras (sin especificación) | Si un plano ha empezado; rechazo de una cancelación | Reglas 6 y 8 |

## Pendiente de arquitectura (→ ADR)

- **Consulta de la vista previa:** cómo pide la presentación a la simulación la validación y los costes de un plano sin cambiar el estado ni duplicar las reglas. Requisitos: es pura; devuelve la versión del estado sobre la que se calculó; los motivos son un código estable con parámetros (para traducirlos y probarlos); hay una sola consulta en vuelo y gana la última; se descartan los resultados de otro plano, otro punto resuelto u otra versión del estado; en qué hilo se calcula y cómo llega el resultado al hilo principal; qué se ve si falla. Objetivos de la sección de respuesta.
- **Confirmación atómica:** el comando lleva la huella de lo que el jugador vio (clase, motivos y coste necesario) y la simulación lo rechaza de forma atómica, con el resultado nuevo, si no coincide (regla 4).
- **Geometría de uniones robusta**, con una batería de tests automática propia: generación de casos del catálogo de uniones, `tolerancia_geometrica_m`, casos degenerados y cálculo en doble precisión (requisito del usuario, 2026-11-22). La simulación calcula los polígonos de tramos y uniones como una partición sin solape, con cota e identificador estable, y la presentación solo los dibuja, para que lo validado y lo dibujado sean lo mismo. El fantasma usa el mismo cálculo.
- **Precisión:** las posiciones pasan de la presentación a la simulación en doble precisión y en una sola dirección.
- **Historial de pasos** del plano en la presentación, y la cancelación de un plano confirmado como comando que la simulación puede rechazar.
- **Comandos en pausa:** en qué tick se aplican los comandos aceptados en pausa (determinismo, repetición y guardado).
- **Ajuste del trazo libre** a curvas suaves (el algoritmo, con el radio mínimo de caminos), antes de buscar uniones.
- **Imán con la proyección:** el punto resuelto y las distancias en pantalla se calculan con la proyección de `interfaz/camara-y-controles` (regla 10); el comando lleva siempre posiciones en metros e identificadores, nunca píxeles.
- **Dibujo de la vista previa:** malla dinámica o proyección sobre el terreno, actualización incremental y su presupuesto de render.
- **Lógica de presentación y sus tests:** dónde viven el estado de la herramienta, el historial, el imán y el modelo de vista para probarlos sin Godot. Es una carpeta o un proyecto nuevo: lo decide el usuario.

## Preguntas abiertas

1. [PREGUNTA] Límites de las uniones: ángulo mínimo, número máximo de ramas en un nodo, distancia mínima entre dos uniones y forma de la unión entre ramas de distinto ancho (Requisitos visuales y sonoros). Son de `logistica/caminos`, que la repite. **Aplazada por el usuario (2026-11-22)** "para cuando corresponda", junto con el sistema de validación extenso de uniones; no bloquea esta especificación. Los criterios de `pruebas.md` que dependen de ellos están marcados "pendiente de límites".
