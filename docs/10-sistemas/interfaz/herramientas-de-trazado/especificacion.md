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
  - docs/10-sistemas/interfaz/herramientas-de-trazado/revisiones.md
---

# Herramientas de trazado

Esta especificación tiene dos partes (mapa de sistemas): la **base** (orden 5: caminos y terreno), que es la que se diseña ahora, y la **extensión** (orden 25: canales, zonas y edificios), que queda `[Por diseñar]` hasta que existan sus especificaciones.

## Resumen

Las dos herramientas de la base con las que el jugador dibuja caminos y cambios de terreno. Se dibuja un plano sobre el valle, con vista previa en vivo de pendientes, ajustes, cortes y rellenos, cruces de cauce, uniones, coste y problemas, y solo pasa a obra al confirmarlo. Es fluida por defecto y precisa cuando se pide. Esta especificación define la interacción y la respuesta al jugador; las reglas de construcción son de caminos y terraformación.

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP (base; extensión en el orden 25)` · Depende de: `logistica/caminos, mundo/terraformacion, interfaz/camara-y-controles (provisional), agua/hidrologia, construccion/obras (modo de validación)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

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

Momento de referencia: el jugador dibuja de un gesto un camino desde el campamento hasta la primera terraza. Entra en el último nodo, escribe la cota exacta del rellano y ve cómo la rampa se ajusta y el plano pasa de "muro de 2 m" a "sin muro" al bajarla medio metro. Confirma sabiendo lo que ha elegido.

## Diseño detallado
### Reglas

Lo marcado *[provisional]* depende de `interfaz/camara-y-controles`, que aún no tiene especificación.

**A. Comunes a las dos herramientas**

1. **Plano.**
   - Lo que se dibuja es un plano: se ve sobre el terreno y no cambia nada.
   - Hay un solo plano activo por herramienta (elección del usuario, 2026-11-22), y puede tener varios trazos. Con un plano terminado, un clic en terreno libre empieza un trazo nuevo del mismo plano.
   - La vista previa se recalcula cuando cambia el punto bajo el cursor, su enganche (regla 11) o una opción.
2. **Acciones con nombre.** Las teclas y los botones los asigna `interfaz/camara-y-controles`. *[Provisional]*: hasta entonces, una asignación por defecto en `data/`. Cada acción es un gesto de ratón o una tecla, y las que se hacen manteniendo pulsado o arrastrando tienen una alternativa de teclado (accesibilidad).

   | Grupo | Acciones | Dónde se usan |
   |---|---|---|
   | Herramientas | elegir herramienta (caminos, terreno), elegir subherramienta (Trazar, Editar, Sendero; nivelar, excavar, rellenar, plano inclinado, terraza, muro) | Siempre |
   | Dibujo | colocar punto, terminar trazo, alternar imán, suspender imán (mientras se mantiene), cambiar modo en planta, alternar curva de tres puntos, cambiar modo en alzado, cambiar forma (polígono, rectángulo, lineal), límite de pendiente, ancho, borde (talud o muro) | Plano en curso |
   | Alturas | cuentagotas (lecho o superficie del agua), escribir altura, subir y bajar un paso | Nodo, borde u objetivo seleccionado |
   | Plano | confirmar, descartar, deshacer paso, rehacer paso, siguiente problema | Plano en curso |
   | Edición | seleccionar, mover nodo, añadir nodo, borrar nodo, borrar segmento, dividir, reunir nodos, cambiar tipo de cruce | Subherramienta Editar |
   | Sendero | marcar punto de sendero | Subherramienta Sendero |
   | Terreno | alternar "respetar caminos", colocar acopio | Herramienta de terreno |
   | Obras | cancelar último plano confirmado, cancelar encargo o camino seleccionado | Siempre |
   | Salida | volver (Esc o clic derecho): primero suelta lo seleccionado, después deshace el último punto del trazo, después pide descartar el plano y por último sale de la herramienta | Siempre |
   | Vista | llevar la vista al siguiente problema | Plano con problemas |

3. **Validez a la vista.** Cada parte del plano (tramo, unión, cruce o tramo de encargo) está en uno de cuatro estados:
   - **Construible.**
   - **Ajustada:** se dibuja sobre la forma original del jugador, que queda como silueta discontinua, con una etiqueta que dice qué se ha ajustado y por qué (radio mínimo, límite de pendiente, altura de unión: `logistica/caminos`, reglas 1, 2 y 4).
   - **Construible con aviso:** se puede confirmar, pero hay algo que el jugador debe saber. Se ve con un triángulo y el motivo en texto.
   - **No construible:** se ve con rayado, un icono de prohibido y su motivo en texto. Nunca depende solo del color.

   La clase de cada causa la fija la especificación dueña; la herramienta la muestra:

   | Causa | Clase | Fuente |
   |---|---|---|
   | Curva más cerrada que el radio mínimo; pendiente sobre el límite del jugador; altura de unión | Ajustada | Caminos, reglas 1, 2 y 4 |
   | Tramo más empinado que el máximo de su tipo; solape de tramos sin nodo; unión imposible; pasarela fuera de luz o de altura | No construible | Caminos, reglas 3–5 y 9, casos límite |
   | Unión sobre el tablero de una pasarela o dentro de un vado | No construible | Esta especificación, regla 11 (cruce a distinto nivel fuera del MVP: caminos, regla 15) |
   | Tramo de camino con terraformación dentro de `margen_borde_rio_m` | No construible | Caminos, regla 12 |
   | Encargo dentro del margen del río | No construible | Terraformación, regla 11 |
   | Encargo bajo un edificio | No construible | Terraformación, regla 11 |
   | Encargo que solapa otro | No construible | Terraformación, casos límite |
   | Superficie de tierra más empinada que `angulo_talud_max_grados` sin muro | No construible | Terraformación, regla 8 |
   | Terraza sin desnivel para un escalón | No construible | Esta especificación, regla 21 |
   | Tramo de encargo bajo el agua; tierra que falta; madera, piedra o material insuficiente | Construible con aviso | Terraformación, casos límite; caminos, F5 |
   | Muro más alto que su máximo, con talud añadido encima | Ajustada | Terraformación, casos límite |
   | Pasarela con margen escaso; vado o pasarela que nacerá Cortado | Construible con aviso | F2; caminos, regla 9 y estados |
   | Cruce de cauce o rambla en un plano de caminos o de terreno | Construible con aviso ("el nivel cambia con las estaciones") | Caminos, regla 9 |

4. **Confirmar.**
   - Solo se puede confirmar si nada es no construible (`logistica/caminos`, regla 5; tabla de la regla 3).
   - El botón de confirmar está siempre activo. Si hay partes no construibles, dice cuántas son ("3 problemas") y, al pulsarlo, lleva la vista a la primera y la explica, sin enviar nada. Los avisos se cuentan aparte ("2 avisos") y no impiden confirmar.
   - "Siguiente problema" recorre las partes no construibles en el orden del trazo, del primero al último punto, y vuelve a empezar. Una parte no construible continua cuenta como un problema.
   - Al confirmar, el plano se valida otra vez con el estado de ese momento. Si el resultado (validez, coste o avisos) es distinto del que el jugador tenía a la vista, no se envía: la vista se actualiza y se marca la diferencia para que confirme de nuevo.
   - Confirmar envía un comando a la simulación con las elecciones literales del jugador (geometría, alturas, tipo y altura de cada cruce). La herramienta nunca cambia el estado directamente.
5. **Resumen del plano.** Mientras se dibuja, un resumen fijo muestra:
   - el coste: trabajo, y cada material con lo que necesita y lo que hay ("madera: necesita 2,0 m³, hay 0,5 m³");
   - el balance de tierra por sustrato y la piedra producida;
   - las plantas que se retirarán;
   - el número de problemas y de avisos.

   Si el plano no cambia nada (por ejemplo, excavar por debajo de un terreno que ya está más bajo), el resumen dice "este plano no cambia nada" y no se puede confirmar.
6. **Deshacer y cancelar** (elección del usuario, 2026-11-22; revisión del 2026-11-22).
   - **Deshacer paso y rehacer paso** solo actúan sobre el plano en curso de la herramienta activa. Un paso es: un punto colocado, un trazo libre entero, una altura escrita o ajustada, un cambio de opción o un arrastre. Un paso nuevo borra lo que se podía rehacer. Con el plano vacío, deshacer no hace nada.
   - **Cancelar último plano confirmado** es una acción aparte. Su botón dice qué cancela ("Cancelar camino confirmado, 120 m"). Solo se ofrece mientras ese plano no haya empezado.
   - Un plano ha **empezado** cuando tiene algún efecto irreversible: una planta retirada, material gastado, tierra movida o un tramo terminado. Un colono asignado o en camino no cuenta. Lo decide `construccion/obras`; la herramienta envía el comando y la simulación lo puede rechazar con su motivo.
   - Después de empezar solo cabe cancelar el encargo o el camino desde su ficha, y lo hecho se queda (`mundo/terraformacion`, regla 12; `logistica/caminos`, regla 11). El diálogo de cancelar lo recuerda.
   - Una edición confirmada que canceló obra pendiente (regla 15) no se puede cancelar con esta acción: lo pendiente ya se perdió.
   - En el modo de validación (regla 8) no hay cancelación de lo confirmado.
7. **Cambiar de herramienta y salir.**
   - Al cambiar de herramienta, cada una conserva su plano sin confirmar. El selector marca la herramienta que tiene un plano pendiente.
   - Al guardar a mano o salir de la partida con algún plano sin confirmar, se pregunta: confirmar, descartar o seguir dibujando.
   - El autoguardado no pregunta y no guarda los planos sin confirmar.
8. **Pausa** (elección del usuario, 2026-11-22).
   - Con el juego en pausa se puede trazar, editar, confirmar y cancelar. La obra empieza al reanudar.
   - **Modo de validación** (sin `construccion/obras`): el plano confirmado se aplica en el tick siguiente de la simulación; en pausa, al reanudar. No se puede cancelar.
9. **Opciones recordadas.** Cada herramienta recuerda sus últimas opciones (subherramienta, modo, límite, ancho, forma, borde y material del muro) mientras dura la partida, salvo el imán (regla 11) y "respetar caminos" (regla 22), que siempre se abren activados (elección del usuario, 2026-11-22).

**B. Herramienta de caminos** (reglas de construcción: `logistica/caminos`)

10. **Subherramientas y opciones.**
    - **Trazar** (por defecto): dibuja caminos nuevos. Opciones: modo en planta (recto, libre o curva; en curva, tangente o de tres puntos), modo en alzado (seguir el terreno o rasante fija), límite de pendiente (sin límite o un valor), imán a nodos y tramos (activado por defecto; regla 11), ancho y tipo. En el MVP el tipo solo ofrece camino de tierra (`logistica/caminos`, Visión general).
    - **Editar:** selecciona y cambia lo construido o confirmado (regla 15).
    - **Sendero:** convierte un sendero en camino (regla 14).

    Así cada clic tiene un solo significado en cada subherramienta, y el cursor cambia de forma según lo que hará.
11. **Trazar.**
    - El primer clic empieza el trazo, sobre el terreno, sobre un nodo o sobre un camino existente.
    - **Imán** (elección del usuario, 2026-11-22). Es una opción, "imán a nodos y tramos", activada por defecto y siempre activada al abrir la herramienta. Actúa de forma dinámica mientras se dibuja: cerca de un nodo o de un camino (del mundo o del propio plano), el cursor se pega a él y el clic enlaza automáticamente con él, sin ningún paso más. Con la opción desactivada, el clic coloca el punto donde está el cursor; si cae sobre un camino, sigue creándose la unión (`logistica/caminos`, regla 1). El radio es `distancia_iman_px` en pantalla, pero nunca menor que `separacion_nodos_min_m` ni mayor que `distancia_iman_max_m` en el terreno. Dentro del radio, un nodo gana a un tramo; entre dos del mismo tipo, el más cercano. Mientras se mantiene "suspender imán", no se pega a nada (para trazar junto a un camino sin unirse).
    - **Camino fantasma** (elección del usuario, 2026-11-22). Mientras se traza, desde el último nodo hasta el cursor se ve el camino que crearía el clic: su forma ya suavizada y ajustada, su ancho, su pendiente, su unión con lo que tenga el imán y su validez. Se actualiza con cada movimiento del cursor, y lo que muestra es exactamente lo que ocurre al hacer clic. En modo libre, el fantasma es el trazo que se va dibujando.
    - **Anuncio antes del clic:** el punto de enganche se marca y un texto con icono dice qué pasará: "unión en T", "cruce en X", "unión a nodo (3 → 4 ramas)", "prolongar camino" o "cerrar anillo".
    - Cada clic añade un nodo. En modo libre se dibuja manteniendo pulsado; el trazo se suaviza antes de buscar sus uniones (→ ADR). "Terminar trazo" cierra el trazo.
    - **Uniones especiales:**
      - Un trazo que pasa exactamente por un nodo existente se une a ese nodo; no crea uniones nuevas a su lado.
      - Un trazo que pasa por encima de un camino existente reutiliza la parte que coincide, que se marca y no cuesta nada. Si el ancho o el tipo es distinto, esa parte es una edición del camino existente.
      - Un trazo que cruza varios caminos crea una unión en cada cruce. Los tramos que quedan entre uniones cumplen las mismas reglas que cualquier tramo.
      - No hay uniones sobre el tablero de una pasarela ni dentro de un vado (regla 3).
12. **Alzado.**
    - En rasante fija, cada nodo muestra su cota.
    - Con un nodo seleccionado, del plano en curso o de lo construido, se puede escribir su altura o tomarla con el cuentagotas de cualquier punto del mapa. Un clic sobre un nodo del propio plano lo selecciona; un clic en terreno libre sigue trazando.
    - En cada tramo se ve su pendiente y, si la hay, la altura ajustada junto a la original (`logistica/caminos`, regla 1).
13. **Cruce de cauces.**
    - Cuando el trazo cruza un cauce o una rambla (`logistica/caminos`, regla 9), la herramienta crea sola el tramo de cruce: la parte del trazo que está dentro del cauce.
    - Propone un vado si la profundidad actual es como mucho `profundidad_vadeable_max_m`, y una pasarela si no.
    - El jugador lo cambia con el botón que aparece sobre el cruce. Desde ese momento la elección es suya: si el agua cambia, solo cambia su validez, no la propuesta.
    - En una pasarela ajusta la altura arrastrando o escribiendo. La propuesta inicial sale de la F2.
    - Si el tramo de cruce es más largo que `luz_pasarela_max_m` (un cruce oblicuo o un trazo que sigue el cauce), la pasarela no es construible (`logistica/caminos`, casos límite) y el motivo lo dice.
    - El cruce muestra la profundidad actual del agua, la altura del tablero sobre ella, la madera y el aviso de que el nivel cambia con las estaciones.
    - Los tramos de acceso de una pasarela son rasante fija (`logistica/caminos`, regla 9): al cambiar su altura, el plano recalcula y muestra sus pendientes y sus cortes.
14. **Convertir un sendero** (elección del usuario, 2026-11-22). Con la subherramienta Sendero se marcan dos puntos sobre senderos. La herramienta propone un plano que sigue el desgaste entre ellos, con las reglas de caminos ya aplicadas, y se edita como cualquier plano.
15. **Editar lo construido** (B: logistics, característica 8), con la subherramienta Editar.
    - Al seleccionar un camino aparecen sus nodos.
    - Se puede:
      - mover un nodo arrastrando;
      - añadir un nodo con clic sobre un tramo (el camino sigue siendo uno);
      - borrar un nodo: si tiene dos ramas, sus vecinos se unen con un tramo; si es un nodo de unión, se borran los tramos que llegan a él;
      - dividir el camino en un nodo (quedan dos caminos que comparten ese nodo);
      - borrar un segmento;
      - cambiar el ancho o el tipo de lo seleccionado;
      - reunir dos nodos sueltos arrastrando uno sobre otro;
      - cambiar el tipo de cruce de un vado o una pasarela.
    - Cada edición es un plano solo con lo que cambia, con su coste (`logistica/caminos`, regla 11): los tramos que llegan a los nodos tocados y los que se crean o se parten por cruces nuevos.
    - Si al borrar una rama un nodo queda con dos ramas del mismo tipo y ancho, el nodo desaparece y los dos tramos se unen. Si son distintos, el nodo se queda.
    - Si toca un tramo en obra, al confirmar se pide confirmación aparte y se explica que lo pendiente se cancela.
16. **Consulta.** Al pasar el cursor sobre un tramo se ve una ficha con tipo, ancho, pendiente, estado y motivo (por ejemplo, "cortado: agua 0,7 m sobre el vado").

**C. Herramienta de terreno** (reglas de construcción: `mundo/terraformacion`)

17. **Subherramientas:** nivelar (allanar), excavar, rellenar (elevar), plano inclinado, terraza y muro (`mundo/terraformacion`, regla 1; B: world-generation, "Terraformación"; elección del usuario, 2026-11-22).
18. **Forma.**
    - Nivelar, excavar, rellenar y plano inclinado se dibujan en modo área (un polígono por clics, o un rectángulo arrastrando) o en modo lineal (una polilínea con ancho entre `ancho_trazo_min_m` y `ancho_trazo_max_m`).
    - Terraza se dibuja en modo área. Muro se dibuja en modo lineal.
    - **Borde:** en modo área, el jugador elige si el borde del encargo lleva talud o muro (madera o piedra) (`mundo/terraformacion`, reglas 8 y 9).
19. **Altura objetivo.**
    - En modo área, una cota única. Se toma con el cuentagotas y se ajusta escribiéndola o a pasos de `paso_altura_m`.
    - En modo lineal, por defecto, una profundidad o altura relativa al terreno y una pendiente de fondo, para que una zanja pueda bajar por la ladera. Como opción, una cota escrita en cada vértice.
    - Se muestra como cota absoluta y como diferencia con el terreno: la mínima y la máxima dentro del área.
    - Lo que cambia cada subherramienta lo define `mundo/terraformacion` (regla 1 y F1).
20. **Plano inclinado.**
    - El jugador marca un borde inicial y uno final, cada uno con su altura. La altura objetivo de cada punto se interpola entre los dos (F1).
    - Se ve su pendiente. Si la superficie de tierra queda más empinada que `angulo_talud_max_grados` de su sustrato, esa parte no es construible (`mundo/terraformacion`, regla 8).
21. **Terraza.**
    - Sobre una ladera, el jugador dibuja el área y elige la altura de escalón (o el número de escalones) y el borde: muro (madera o piedra) o talud.
    - La altura de escalón va de `altura_escalon_min_m` a `altura_escalon_max_m` y, con muro, nunca pasa de `altura_muro_max_m` del material.
    - **Generación:** los bordes de los escalones siguen las curvas de nivel del terreno dentro del área, suavizadas. La cota del primer escalón se elige para que el corte y el relleno de la terraza se equilibren lo más posible. Si el desnivel no es múltiplo de la altura de escalón, el último escalón es parcial.
    - Si el desnivel del área es menor que un escalón, no se puede confirmar, con el motivo "no hay desnivel para escalones".
    - La herramienta genera los encargos de allanar, elevar y muro (`mundo/terraformacion`, regla 10). La vista previa muestra cada escalón, su borde y su ancho llano útil.
22. **Respetar caminos.**
    - Viene activada siempre (elección del usuario, 2026-11-22). Los caminos, también los que están en obra, hacen de borde duro (`logistica/caminos`, regla 12; `mundo/terraformacion`, regla 11).
    - El plano raya como "excluida" la parte del área que no cambia por estar bajo el camino o al otro lado, y muestra los taludes del lado de la obra. Si un talud no cabe del lado de la obra, esa parte no es construible.
    - Al desactivarla, el plano raya las partes de camino que se perderían y dice cuántos metros son. Al confirmar, se pide una confirmación aparte: "se perderán N m de camino; no se recuperan".
23. **Muro suelto.**
    - Es un escalón lineal: el jugador traza la línea del muro y da la cota de cada lado (o una cota y el lado que queda a la altura natural del terreno).
    - Genera en un mismo encargo el muro y el corte o el relleno de sus dos lados (`mundo/terraformacion`, reglas 1 y 9).
    - Si el desnivel supera `altura_muro_max_m` del material, el plano añade el talud encima y lo muestra (`mundo/terraformacion`, casos límite).
24. **Acopios.**
    - La acción "colocar acopio" pone un acopio a mano.
    - El plano señala a qué acopio irá el excedente. Si no hay ninguno, muestra dónde se creará el automático (`mundo/terraformacion`, casos límite).
25. **Avisos y problemas del plano:** los de la tabla de la regla 3 (solape, margen del río, bajo un edificio, tramos bajo el agua, muro demasiado alto, tierra que falta, cruce de cauce), cada uno con su clase.
26. **Encargos confirmados.** No se editan; se cancelan (`mundo/terraformacion`, regla 12). La ficha del encargo muestra el progreso por tramos, los estados "esperando tierra" e "inundado" y el botón de cancelar.

### Estados y transiciones

Estados de cada herramienta (cada una tiene los suyos y su propio plano):

| Estado | Pasa a | Cuándo |
|---|---|---|
| Sin plano | Dibujando | El jugador coloca el primer punto |
| Sin plano | Seleccionando | Con Editar, o con la herramienta de terreno, clic sobre un camino o un encargo existente |
| Dibujando | Plano | "Terminar trazo" con un trazo válido |
| Dibujando | Sin plano | "Terminar trazo" con un trazo de un solo punto o un área sin superficie, si no hay otros trazos |
| Plano | Dibujando | Clic en terreno libre (trazo nuevo del mismo plano) |
| Plano | Plano con nodo seleccionado | Clic sobre un nodo del propio plano |
| Plano con nodo seleccionado | Plano | Volver, o clic en terreno libre |
| Seleccionando | Plano de edición | Mueve, añade, borra, divide o reúne algo (solo caminos) |
| Seleccionando | Sin plano | Volver |
| Plano o Plano de edición | Sin plano | Confirmar, sin nada no construible y sin cambios respecto a lo visto (regla 4) |
| Plano o Plano de edición | Sin plano | Descartar |

Cambiar de herramienta no cambia el estado de ninguna de las dos (regla 7).

**Plano confirmado** (lo guarda la simulación; la herramienta solo lo muestra):

| Estado | Pasa a | Cuándo |
|---|---|---|
| Confirmado sin empezar | Cancelado | "Cancelar último plano confirmado" o cancelar desde su ficha |
| Confirmado sin empezar | Empezado | Primer efecto irreversible (regla 6) |
| Empezado | Cancelado (lo hecho se queda) | Cancelar desde su ficha |

### Interacción con otros sistemas

| Sistema | Entra a la herramienta | Sale de la herramienta | Dueño |
|---|---|---|---|
| logistica/caminos | Validación del plano, ajustes, costes, red y estados, uso (senderos) | Comandos: plano, edición, cancelar | Caminos: las reglas. Herramienta: cómo se muestran |
| mundo/terraformacion | Validación, balance, coste, avisos, estados de tramos | Comandos: encargo, acopio, cancelar | Terraformación |
| agua/hidrologia | Profundidad actual del agua y cota de su superficie | — | Hidrología |
| construccion/obras | Si un plano ha empezado; aceptación o rechazo de una cancelación | — | Obras |
| interfaz/camara-y-controles | Teclas y botones de cada acción; llevar la vista a un punto | — | Cámara y controles *[provisional]* |
| interfaz/capas-de-informacion | (Opcional) capa de pendiente o de agua mientras se traza | — | Capas |

La herramienta es presentación: lee el estado y envía comandos. La validación y los costes de la vista previa los calcula la simulación con las reglas de caminos y terraformación, sin duplicarlas (→ ADR: consulta sin cambiar el estado).

### Extensión: canales, zonas y edificios (orden 25)
[Por diseñar] Se diseña cuando existan las especificaciones de `agua/obras-hidraulicas`, `produccion/zonas` y `construccion/edificios` (B: water "Canales y Acequias"; B: zone-system "Cómo Abre el Jugador el Editor de Zona").

## Fórmulas

Las reglas numéricas de construcción son de `logistica/caminos` (F2–F5) y `mundo/terraformacion` (F1–F5) y se citan, no se repiten. Aquí solo están los cálculos propios de la herramienta.

### F1. Altura objetivo de un plano inclinado

La fórmula h(p) se define como:

`h(p) = h_inicio + (h_fin − h_inicio) × t(p)`, con `t(p) = d_ini(p) / (d_ini(p) + d_fin(p))`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h_inicio, h_fin | float | — | m | calculado | Alturas de los bordes inicial y final (cuentagotas o escritas) |
| d_ini(p), d_fin(p) | float | ≥ 0 | m | calculado | Distancia mínima en planta del punto p al borde inicial y al final. En modo lineal se mide a lo largo de la polilínea |
| separación de los bordes | float | ≥ `separacion_bordes_min_m` | m | calculado | Distancia mínima entre los dos bordes, que la herramienta exige al colocar el segundo |

**Rango de salida:** entre h_inicio y h_fin, sin extrapolar. Como los bordes nunca están a menos de `separacion_bordes_min_m`, `d_ini + d_fin` nunca es 0. Funciona igual con bordes paralelos, no paralelos o en modo lineal curvo.
**Ejemplo:** bordes paralelos de 120 m a 123 m a 30 m de distancia: a 10 m del inicio, d_ini = 10 y d_fin = 20, así que h = 121 m; la pendiente es atan(3/30) = 5,7° (10 %).

La pendiente se muestra en grados y en porcentaje: `pendiente_% = 100 × tan(pendiente_grados)` (conversión matemática, constante universal). Por encima de 85° solo se muestra en grados.

### F2. Altura propuesta de una pasarela

La fórmula altura_propuesta se define como:

`altura_propuesta = min(altura_pasarela_max_m, max(altura_pasarela_min_m, profundidad_actual + holgura_pasarela_m))`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| profundidad_actual | float | ≥ 0 | m | calculado | Agua sobre el punto más bajo del lecho que cruza, ahora (`agua/hidrologia`). La altura de la pasarela se mide sobre ese mismo punto (`logistica/caminos`, regla 9) |
| holgura_pasarela_m | float | 0,1–1; > `histeresis_agua_m` | m | data/ | Margen sobre el agua actual en la propuesta |
| altura_pasarela_min_m, altura_pasarela_max_m | float | — | m | data/ | Rango de altura, de `logistica/caminos` |

**Rango de salida:** de `altura_pasarela_min_m` a `altura_pasarela_max_m`. Avisos del cruce (construible con aviso, regla 3):
- `profundidad_actual + holgura_pasarela_m ≤ altura_propuesta`: sin aviso.
- `profundidad_actual < altura_propuesta < profundidad_actual + holgura_pasarela_m`: "margen escaso: X m sobre el agua".
- `profundidad_actual ≥ altura_propuesta`: "el tablero quedará bajo el agua actual: nacerá Cortada". Caminos permite construirla y estará Cortada mientras el agua llegue al tablero (`logistica/caminos`, regla 9 y estados).

**Ejemplo:** con `holgura_pasarela_m` = 0,2 y el rango de 0,5 a 4 m: con 0,3 m de agua, 0,5 m sin aviso; con 0,1 m, el mínimo, 0,5 m; con 0,8 m, 1,0 m; con 3,9 m, 4 m y "margen escaso: 0,1 m"; con 4,5 m, 4 m y "nacerá Cortada".

## Casos límite

- **Si se termina un trazo con un solo punto, o un área con superficie menor que `area_min_m2`:** ese trazo se descarta sin preguntar.
- **Si el cursor sale del mapa:** no se coloca punto y el cursor lo indica con forma, no solo con color.
- **Si el estado cambia mientras se dibuja** (sube el agua, termina otra obra o aparece un sendero): la vista previa se recalcula con el estado actual y la validez puede cambiar. Al confirmar se revalida (regla 4).
- **Si un plano confirmado deja de ser construible antes de empezar** (por ejemplo, otra obra cambia el terreno): lo resuelve `construccion/obras`. La herramienta lo muestra en la ficha del plano.
- **Si el jugador cancela justo cuando el plano acaba de empezar:** la simulación rechaza la cancelación y la herramienta muestra su motivo: "ya ha empezado: cancélalo desde su ficha; lo hecho se queda".
- **Si un plano de caminos y uno de terreno sin confirmar se solapan:** cada uno se valida contra lo confirmado, no contra el otro plano. El conflicto aparece al confirmar el segundo, con las reglas de solape de cada especificación.
- **Si un clic de selección cae sobre un camino y un encargo a la vez:** se selecciona el objeto de la herramienta activa.
- **Si el cuentagotas toma la altura de un punto con agua** (profundidad de al menos `profundidad_visible_min_m` de hidrología): por defecto toma la del lecho y muestra también la de la superficie. Con el modificador de superficie toma la de la superficie, etiquetada "superficie del agua, hoy".
- **Si el cuentagotas toma la altura sobre un acopio:** toma la del terreno de debajo, porque el acopio no es terreno (`mundo/terraformacion`, casos límite).
- **Si se escribe una altura muy por encima o por debajo del terreno:** se acepta, porque terraformación no pone límite (`mundo/terraformacion`, regla 11). El coste y los taludes lo hacen evidente. El campo solo rechaza lo que no es un número.
- **Si el trazo libre se cruza consigo mismo:** se crea un nodo X, como con otro camino (`logistica/caminos`, regla 1).
- **Si el último punto de un trazo cae en el imán de su primer nodo:** el trazo cierra un anillo.
- **Si los dos puntos de "convertir un sendero" no están unidos por desgaste continuo:** la propuesta sigue el desgaste donde lo hay, une los huecos con tramos rectos y los señala.
- **Si el sendero sigue un cauce o una rambla:** la parte dentro del cauce es un tramo de cruce, con su límite de luz (regla 13).
- **Si un plano inclinado tiene los dos bordes a la misma altura:** es válido y equivale a nivelar.
- **Si no hay madera, piedra o tierra suficiente:** el plano lo avisa, pero no bloquea. Es un recurso que puede llegar después, y la espera la gestiona obras.
- **Si se guarda a mano o se sale de la partida con un plano sin confirmar:** se pregunta antes (regla 7). Los planos sin confirmar no se guardan, porque son estado de la interfaz.
- **Si se cambia la asignación de teclas a mitad de un trazo:** el trazo sigue con la nueva asignación.
- **Si se cambia de herramienta con un plano a medias y se vuelve:** el plano sigue igual, con su historial de pasos.

## Dependencias

**Herramientas de trazado depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| logistica/caminos (borrador) | Fuerte | Reglas y validación del plano, ajustes, costes, red, estados, senderos; recibe los comandos de caminos | — |
| mundo/terraformacion (borrador) | Fuerte | Validación, balance, coste, avisos y estados de los encargos; recibe los comandos de terreno | — |
| interfaz/camara-y-controles | Fuerte | Teclas y botones de cada acción con nombre; llevar la vista a un punto | *Provisional:* asignación por defecto en `data/` (regla 2) |
| agua/hidrologia (borrador) | Débil | Profundidad del agua y cota de su superficie (cruces, cuentagotas) | — |
| construccion/obras | Débil | Si un plano ha empezado (efecto irreversible, regla 6); aceptar o rechazar una cancelación | Modo de validación: se aplica en el tick siguiente y no se cancela (regla 8) |
| interfaz/capas-de-informacion | Débil | Capa de pendiente o de agua mientras se traza | Sin capa: la herramienta muestra solo su propia vista previa |
| interfaz/avisos | Débil | Avisos de Cortado y de camino partido (los emite caminos) | — |

**Dependen de herramientas de trazado:**
- la extensión (orden 25): `agua/obras-hidraulicas`, `produccion/zonas` y `construccion/edificios`;
- `interfaz/ayuda`.

Caminos y terraformación ya la nombran. Hidrología no la nombra entre sus dependientes: es una dependencia débil de lectura, y se añadirá cuando se toque hidrología. Petición a hidrología para entonces (no bloquea): un nivel de referencia de crecida por cauce, para mostrar "ahora X m · crecida habitual Y m" en los cruces.

## Parámetros (van a data/)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `distancia_iman_px` | 12 | 4–40 | Imposible trazar cerca de un camino sin unirse | Cuesta acertar en un nodo | Regla 11 |
| `distancia_iman_max_m` | 5 | 2–20; ≥ `separacion_nodos_min_m` | Con zoom lejano se engancha a caminos lejanos | Con zoom lejano no se acierta | Regla 11 |
| `paso_altura_m` | 0,25 | 0,05–1 | Ajuste grueso | Muchos pasos para cambiar 1 m | Regla 19 |
| `separacion_bordes_min_m` | 2 | 0,5–10 | No se pueden hacer planos inclinados cortos | Bordes casi encima uno del otro | F1 |
| `holgura_pasarela_m` | 0,2 | 0,1–1; > `histeresis_agua_m` | Pasarelas propuestas más caras de lo necesario | La propuesta se corta con cualquier subida | F2 |
| `ancho_trazo_min_m` / `ancho_trazo_max_m` | 1 / 20 | 0,5–50; el mínimo ≥ lado de la celda (→ ADR) | — | Zanjas más finas que la celda del terreno | Regla 18 |
| `altura_escalon_min_m` / `altura_escalon_max_m` | 0,5 / 3 | 0,2–5 | Escalones irreales | Terrazas con cientos de escalones | Regla 21 |
| `area_min_m2` | 4 | 1–50 | No se pueden hacer encargos pequeños | Encargos degenerados por un clic doble | Casos límite |
| `tolerancia_geometrica_m` | 0,001 | 0,0001–0,01 | Huecos visibles en las uniones | Falsos solapes por redondeo | Requisitos visuales (uniones) |
| Asignación por defecto de acciones *(provisional)* | — | — | — | — | Regla 2; la sustituye `interfaz/camara-y-controles` |

Se usan sin duplicarlos los parámetros de `logistica/caminos` (`profundidad_vadeable_max_m`, `altura_pasarela_min_m`, `altura_pasarela_max_m`, `luz_pasarela_max_m`, `histeresis_agua_m`, `radio_curva_min_m`, `separacion_nodos_min_m`…), de `mundo/terraformacion` (`altura_muro_max_m`, `angulo_talud_max_grados`, `margen_borde_rio_m`…) y de `agua/hidrologia` (`profundidad_visible_min_m`).

`distancia_iman_px` está en píxeles de pantalla para que el imán se sienta igual con cualquier zoom, y sus límites en metros evitan nodos demasiado juntos o enganches lejanos. Un modder o el jugador podrían querer cambiarlo (accesibilidad).

## Requisitos visuales y sonoros

Mientras se use greybox, lo que cuenta es que se lea; el arte final llegará después.

- **Plano sobre el terreno.** Es translúcido y no se confunde con lo construido.
  - Un camino en plano se ve como una banda de su ancho real con sus nodos. Todo el plano se dibuja como un contorno único, de modo que las uniones no se ven más oscuras que los tramos.
  - Un encargo de terreno se ve como la superficie objetivo superpuesta (`mundo/terraformacion`, requisitos visuales). Lo que queda bajo el terreno actual sigue viéndose por su contorno.
- **Validez sin depender del color** (regla 3):
  - construible: contorno continuo;
  - ajustada: la forma original como silueta discontinua, con la etiqueta del ajuste;
  - construible con aviso: contorno continuo con un triángulo y el motivo en texto;
  - no construible: rayado diagonal, un icono de prohibido y el motivo en texto. En una unión se raya su polígono entero.
- **Cortes y rellenos:** los cortes con rayado y flechas hacia abajo, los rellenos con punteado y flechas hacia arriba. Los taludes y muros añadidos se ven con su forma. Lo excluido por "respetar caminos" se ve con su propio rayado.
- **Pendiente:** marcas en forma de chevrón cuyo número crece con la pendiente, para leerla de un vistazo sin números, y una leyenda breve. La etiqueta numérica se ve siempre en los tramos ajustados o con problema, y en los demás al pasar el cursor o al acercar la vista (para no saturar el plano).
- **Cruces de cauce:** un icono distinto para vado y para pasarela, con su botón de cambio. En la pasarela se dibuja el nivel actual del agua bajo el tablero propuesto.
- **Camino fantasma:** translúcido como el resto del plano, pero distinguible de lo ya colocado (por ejemplo, contorno animado o más tenue), con la misma marca de validez que tendrá al hacer clic.
- **Imán y uniones:** antes del clic, el punto de enganche se marca con un anillo y el anuncio de la regla 11 (icono y texto).
- **Uniones, cruces e intersecciones (requisito del usuario, 2026-11-22).** Son el punto de mayor riesgo de la herramienta. Antes del clic, la vista previa muestra cómo quedará cada unión, incluido lo que cambia del camino existente, y cualquier unión que no se pueda resolver se marca como no construible con su motivo. La unión de la vista previa es la misma que se construye. El catálogo mínimo que se tiene que validar es este:
  - **Tipo:** T y X; unión en un nodo existente o a mitad de un tramo; unión sobre una curva; prolongación desde el extremo de un camino; cierre de un anillo; camino que se cruza consigo mismo; trazo que pasa exactamente por un nodo; trazo que va por encima de un camino existente; trazo que cruza varios caminos.
  - **Ángulo:** desde perpendicular hasta muy agudo, incluidos los tramos casi paralelos que se solapan sin llegar a cruzarse.
  - **Número de ramas en un mismo nodo:** 3, 4, 5 o más.
  - **Proximidad:** dos o más uniones o cruces muy cerca entre sí, una unión a menos de `separacion_nodos_min_m` de un nodo, una unión junto a una curva cerrada y una unión junto a un vado o una pasarela o sobre ellos.
  - **Diferencias entre ramas:** anchos distintos, alturas distintas (`logistica/caminos`, regla 1) y modos en alzado distintos.
  - **Estado de lo existente:** unión con un camino en obra, Cortado o con un nodo suelto.
  - **Edición:** mover un nodo de unión (también hasta crear cruces nuevos), borrar una rama de un nodo con varias, borrar un nodo de unión entero, dividir un tramo junto a una unión, y una terraformación sin "respetar caminos" que parte un nodo de tres o más ramas.
  - **Orden y persistencia:** trazar A y luego B da la misma red que B y luego A; guardar y cargar conserva las uniones; cancelar un plano con uniones devuelve a los nodos existentes sus ramas.

  [PREGUNTA] Faltan los límites de las uniones, que son de `logistica/caminos`: el ángulo mínimo, el número máximo de ramas en un nodo, la distancia mínima entre dos uniones y la forma de la unión entre ramas de distinto ancho. Se decidirán cuando corresponda (usuario, 2026-11-22).
- **Edición:** asideros en los nodos; el seleccionado se distingue por forma y tamaño.
- **Respetar caminos desactivada:** las partes de camino que se perderían, rayadas.
- **Acopio:** una línea del encargo al acopio que recibirá el excedente.
- **Lo que necesita la vista:**
  - la geometría del plano y del camino fantasma, con los contornos de cada tramo y de cada unión;
  - la clase de cada parte y su motivo;
  - la forma original y la ajustada;
  - corte y relleno de cada punto;
  - costes, existencias y balance;
  - profundidad del agua en los cruces.

  Todo lo calcula la simulación (Interacción con otros sistemas).
- **Respuesta:** la vista previa sigue al cursor sin retraso perceptible. Objetivo propuesto: la geometría que sigue al cursor en un fotograma (unos 16 ms); la validación y los costes de un plano de 1 km en menos de 100 ms, mostrando mientras tanto el resultado anterior marcado como "calculando" (→ ADR).
- **Sonido:** colocar un nodo, engancharse a una unión, aparición de una parte no construible, confirmar, deshacer y descartar, cada uno con un sonido distinto y discreto. Lo especifica el sound-designer.

## Requisitos de interfaz

- **Selector de herramienta:** caminos y terreno, con la marca de plano pendiente (regla 7). Dentro de cada una, sus subherramientas y opciones (reglas 10 y 17–23) con el valor actual a la vista.
- **Resumen del plano** fijo en pantalla (regla 5), y el **botón de confirmar** con el contador de problemas y de avisos y "siguiente problema" (regla 4).
- **Campo numérico de altura** para nodos, alturas objetivo y pasarelas (reglas 12, 13 y 19), con la cota absoluta y la diferencia con el terreno.
  - Mientras tiene el foco, las teclas de las acciones no actúan.
  - Intro aplica el valor y Esc lo revierte, sin descartar el plano.
  - Acepta coma y punto decimal.
  - La vista previa se recalcula al aplicar el valor.
- **Fichas** de tramo (regla 16) y de encargo (regla 26).
- **Diálogos:** guardar o salir con planos sin confirmar (regla 7), editar un tramo en obra (regla 15), desactivar "respetar caminos" al confirmar (regla 22) y cancelar un plano empezado (regla 6).
- Cada control muestra su acción y su atajo al pasar el cursor. Todos los textos se pueden traducir, también los motivos con números.
- **Accesibilidad:** nada solo por color, texto legible a la distancia normal de juego, imán configurable y alternativa de teclado a mantener pulsado y arrastrar.

📌 Interfaz: `interfaz/camara-y-controles` debe asignar las teclas y botones de las acciones con nombre de la tabla de la regla 2, incluida la de llevar la vista a un problema.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| logistica/caminos | Reglas 1–5 (red, modos, prioridad de alturas, política del plano), 9, 11, 12 y 15; F2–F5; casos límite; `profundidad_vadeable_max_m`, `altura_pasarela_min_m`, `altura_pasarela_max_m`, `luz_pasarela_max_m`, `histeresis_agua_m`, `separacion_nodos_min_m`; requisitos de interfaz | Reglas 3, 4, 10–16 y 22; F2 |
| mundo/terraformacion | Reglas 1, 2, 8–12; F1–F5; casos límite (solape, acopios, muro con talud); `altura_muro_max_m`, `angulo_talud_max_grados`, `margen_borde_rio_m`; requisitos de interfaz | Reglas 3 y 17–26; F1 |
| agua/hidrologia | Profundidad del agua y cota de su superficie; `profundidad_visible_min_m` | Regla 13; F2; casos límite |
| construccion/obras (sin especificación) | Si un plano ha empezado; rechazo de una cancelación | Reglas 6 y 8 |
| interfaz/camara-y-controles (sin especificación) | Asignación de acciones; llevar la vista a un punto | Reglas 2 y 4 |

## Pendiente de arquitectura (→ ADR)

- **Consulta de la vista previa:** cómo pide la presentación a la simulación la validación y los costes de un plano sin cambiar el estado ni duplicar las reglas. Requisitos: es pura; devuelve la versión del estado sobre la que se calculó; los motivos son un código estable con parámetros (para traducirlos y probarlos); los resultados obsoletos se descartan. Objetivos de la sección de respuesta.
- **Geometría de uniones robusta**, con una batería de tests automática propia: generación de casos del catálogo de uniones, `tolerancia_geometrica_m`, casos degenerados y cálculo en doble precisión (requisito del usuario, 2026-11-22). La simulación calcula los contornos de tramos y uniones, y la presentación solo los dibuja, para que lo validado y lo dibujado sean lo mismo.
- **Historial de pasos** del plano en la presentación, y la cancelación de un plano confirmado como comando que la simulación puede rechazar.
- **Comandos en pausa:** en qué tick se aplican los comandos aceptados en pausa (determinismo, repetición y guardado).
- **Ajuste del trazo libre** a curvas suaves (el algoritmo, con el radio mínimo de caminos), antes de buscar uniones.
- **Proyección del imán:** conversión de `distancia_iman_px` a metros con la cámara; el comando lleva siempre posiciones en metros e identificadores, nunca píxeles.
- **Asignación de acciones** en `data/` hasta que exista `interfaz/camara-y-controles`.

## Preguntas abiertas

1. [PREGUNTA] Límites de las uniones: ángulo mínimo, número máximo de ramas en un nodo, distancia mínima entre dos uniones y forma de la unión entre ramas de distinto ancho (Requisitos visuales y sonoros). Son de `logistica/caminos`, que la repite. **Aplazada por el usuario (2026-11-22)** "para cuando corresponda", junto con el sistema de validación extenso de uniones; no bloquea esta especificación. Los criterios de `pruebas.md` que dependen de ellos están marcados "pendiente de límites".
