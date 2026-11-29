---
titulo: Caminos
sistema: logistica/caminos
estado: aprobado
fecha: 2026-11-26
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
---

# Caminos

## Resumen

La red de caminos y el efecto del terreno en el desplazamiento. Los senderos nacen solos del desgaste por uso. Los caminos de tierra los traza el jugador con una herramienta versátil (recta, libre o en curva; siguiendo el terreno o con rasante fija) y los construyen los colonos, con la terraformación que haga falta. Los cauces se cruzan como decida el jugador (pasarela, terraplén o un camino que sigue el terreno), y los caminos infiltran menos agua.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP (bloque fundacional)` · Depende de: `mundo/generacion-del-mapa, mundo/terraformacion, agua/hidrologia, construccion/obras (modo de validación), ecologia/vegetacion (provisional), produccion/recursos-y-materiales, interfaz/ciclo-de-luz (débil, señales de noche)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §4 Logística: transportistas, animales de carga, carros y caminos.
- §4 Terraformación: las herramientas de trazado de caminos, canales y terreno son una parte fundamental del juego.
- §3 Día a día: el jugador traza caminos.
- Mapa de sistemas: transporte a pie en el MVP; caminos es dueño del efecto del terreno y de los caminos en el desplazamiento.

## Visión general

Los caminos son la red por la que se mueven los colonos, y después los animales y los carros. Este subsistema define qué es un camino: una serie de nodos unidos por tramos, con un ancho, un tipo y sus cruces con otros caminos. También define cómo se forma o se construye y cuánto acelera o frena el desplazamiento. Y es el dueño del efecto del terreno en el movimiento de todo el juego: la pendiente, la superficie, el agua que se vadea y la vegetación densa (mapa de sistemas, dueños transversales). Cómo se calcula cada ruta es de arquitectura.

**Dos modos de trazado** (elección del usuario, 2026-11-21):
- **Seguir el terreno.** El camino se apoya sobre el relieve, con un perfil suavizado para que no salga abollado. Su límite es físico: ningún punto puede superar la pendiente máxima que permite recorrerlo su tipo de camino. Si la supera, esa parte no se puede construir así y la herramienta lo indica.
- **Rasante fija.** La inclinación de cada tramo la fijan los dos nodos que lo delimitan, los dos clics del jugador. El tramo resultante es una rampa recta y uniforme entre ellos. El camino encarga a `mundo/terraformacion` todo lo necesario para que sea construible: cortes, rellenos, taludes y, si hace falta, muros.

En los dos modos, el jugador puede fijar límites de pendiente para que la herramienta no supere el ángulo que elija.

**Continuidad (B: logistics, "Construcción de caminos", características 2, 5 y 7).** El camino resuelve solo las intersecciones, los cruces en T y en X y las uniones con caminos existentes. Nunca rompe la continuidad visual: sin huecos, sin solapes y sin saltos de altura entre tramos. Sus bordes se integran con el terreno y la vegetación de alrededor.

En el MVP hay dos tipos de camino:
- **Sendero.** Nace solo donde los colonos pasan muchas veces y se borra si dejan de pasar (B: logistics, "Tipos de camino"; elección del usuario, 2026-11-21). Se ve como un desgaste del terreno de debajo, con algunas piedras en los bordes (elección del usuario). Muestra en el mundo por dónde se mueve la colonia y sugiere dónde merece la pena construir. **El jugador no traza senderos:** los convierte en camino (pilar 2; elección del usuario, 2026-11-22).
- **Camino de tierra.** El jugador lo traza y los colonos lo construyen, con trabajo. Su superficie no gasta materiales; las pasarelas gastan madera, y los muros que encargue a terraformación, el material del muro.

El camino compactado y el pavimentado llegan con los carros (elección del usuario, 2026-11-21).

Al construirse, el camino retira las plantas de su superficie. Infiltra menos agua que el terreno de alrededor y por eso, sobre limo o arcilla, se embarra antes (pilar 1; elección del usuario, 2026-11-21 y 2026-11-22). Un cauce, un barranco o cualquier otro sitio se cruzan como decida el jugador: por un camino que sigue el terreno y se cruza a pie mientras el agua es poca; por una pasarela de madera sobre pilares, cuya altura elige él y que puede construir antes que el camino; o con un terraplén de rasante fija. Que el terraplén haga de dique, o que el agua pase por encima del camino, es consecuencia de su decisión, y el jugador lo ve cuando pasa: no hay avisos de lo que podría pasar, solo del estado que ya existe (elección del usuario, 2026-11-22 y 2026-11-23; criterio del usuario, 2026-11-25). El juego valida la física, no el estado del agua: lo que la orografía permite se puede trazar y confirmar aunque ahora haya agua, y si la hay donde hay que trabajar, los colonos no pueden trabajar allí mientras dure. Es una consecuencia de la simulación, no un bloqueo del juego (principio del usuario, 2026-11-25). El agua no es una entidad: caminos no trata ninguna charca, río o lago como objeto; lee la profundidad del agua en cada sitio y la forma del terreno.

La herramienta para dibujar caminos tiene que ser muy versátil y resolver la mayoría de situaciones (B: logistics, "MUY IMPORTANTE"; usuario). Su interfaz es de `interfaz/herramientas-de-trazado`. Aquí se define lo que produce y las reglas que respeta.

## Fantasía del jugador

Al principio no hay caminos: hay colonos que van y vienen entre el campamento, el agua y la leña. A las pocas semanas, el suelo lo cuenta. Unas franjas gastadas con piedras apartadas a los lados marcan las rutas reales de la colonia (principio transversal). El jugador las lee y decide cuál merece convertirse en camino. No mueve a nadie: hace que moverse sea más fácil por donde le conviene (pilar 2).

Cuando traza, la herramienta está de su lado. En modo "seguir el terreno", el camino se pega al relieve y avisa donde es demasiado empinado. En modo "rasante fija", el jugador marca dos puntos y obtiene una rampa limpia, y el juego encarga los cortes, rellenos y muros que hagan falta. Los cruces se resuelven solos y nada se rompe a la vista. Una red bien trazada parece haber crecido con el valle (B: logistics, "Construcción de caminos", características 6 y 7).

Momento de referencia: el jugador sustituye el sendero que serpentea por la ladera por una rampa de rasante fija hasta la primera terraza, y los colonos empiezan a subir por ella en la mitad de tiempo.

## Diseño detallado
### Reglas

1. **Red.**
   - Un camino es una serie de nodos unidos por tramos. Cada tramo tiene tipo, ancho, modo en planta y modo en alzado.
   - Dos nodos no pueden estar a menos de `separacion_nodos_min_m` (a esa distancia exacta, sí).
   - Cuando un camino nuevo toca o cruza otro, se crea solo un nodo de unión (T o X).
   - **Cerca de un nodo** (revisión del 2026-11-23, segunda; lo muestra `interfaz/herramientas-de-trazado`, regla 11):
     - un trazo que pasa a menos de `separacion_nodos_min_m` de un nodo, sin terminar allí, se une a ese nodo y se desvía hasta él (ajustado);
     - un nodo nuevo a menos de `separacion_nodos_min_m` de otro que no es el suyo, sin unirse a él, no es construible;
     - una unión sobre un tramo existente a menos de `separacion_nodos_min_m` de uno de sus nodos se hace en ese nodo.
   - **Junto a un camino:** un trazo que va a lo largo de un camino existente con su eje a menos de `separacion_nodos_min_m` del eje del otro reutiliza esa parte, que no cuesta nada (si cambia el ancho o el tipo, es una edición). Si va más lejos pero sus superficies se tocan, es un solape y no es construible.
   - Un anillo (un camino que se cierra sobre sí mismo) necesita al menos tres nodos; si no, no es construible.
   - **Límites de las uniones** (decisión del usuario, 2026-11-29; prototipo `prototypes/geometria-uniones/`, enfoque C). La forma de la unión es determinista y de la simulación: el contorno de un polígono (una plataforma con esquinas redondeadas y una tira por rama) que se convierte en campo de distancias con signo para pintarla, y que da las celdas que ocupa y su huella; el shader solo pinta. Los valores iniciales de `data/` son los provisionales del prototipo: ángulo mínimo entre ramas `union_angulo_min_grados` = 30 (20 si el ancho de las dos ramas es ≤ 3 m); número máximo de ramas `union_ramas_max` = 5; distancia mínima entre dos uniones `union_distancia_min_m` = `Rnuc_a + Rnuc_b` (radios de sus núcleos; unos 10 m con ramas de 4 m y 8 m con 1,5 m); sin límite en la razón de anchos dentro de `ancho_min_m`–`ancho_max_m`; `union_radio_esquina_m` = 2, `union_tangente_max_m` = 3 y `union_rampa_m` = 8. Una unión que incumple un límite no es construible, salvo la distancia (regla siguiente).
   - **Uniones cercanas** (decisión del usuario, 2026-11-29, U2): dos uniones a menos de `union_distancia_min_m` **se fusionan en una unión compuesta**: un solo polígono y una sola plataforma para las ramas de las dos. La unión compuesta cumple los mismos límites (ramas totales ≤ `union_ramas_max`; si no, no es construible). `separacion_nodos_min_m` sigue valiendo entre nodos; las uniones fusionadas conservan sus nodos.
   - **Plataforma en ladera** (decisión del usuario, 2026-11-29, U1): la plataforma de una unión no es horizontal: sigue la pendiente de la ladera, **horizontal de lado y en rampa en el sentido de la ladera** (terraformación, regla 8). Su pendiente no supera `pendiente_max_grados` del tipo, y la diferencia con el terreno de la regla 3 se mide contra ese plano inclinado, no contra uno horizontal: así una unión X de 3 m en una ladera de 10° no necesita 1,06 m de corte (con plataforma horizontal solo cabía hasta ~4,7°) y `ajuste_terreno_max_m` no choca. La rampa de rasante hacia el perfil del terreno mide `union_rampa_m` por tramo.
   - **Prioridad de alturas en un plano** (de más a menos): la de un nodo existente al que se une (o la del tramo existente en ese punto, si la unión cae dentro de un tramo); la que escribe el jugador; la del ajuste por límite (regla 4); la del terreno donde se hace clic. Así nunca hay saltos entre tramos.
   - Un ajuste de altura solo cambia los tramos del plano que se está dibujando, nunca los ya construidos, y el plano muestra la altura ajustada junto a la original.
2. **Modos en planta** (cómo va el camino visto desde arriba; B: logistics, característica 1; elección del usuario, 2026-11-21). Se combinan libremente con los dos modos en alzado.
   - **Recto:** cada clic es un nodo, y el tramo entre dos nodos es una recta.
   - **Libre:** a mano alzada. Produce trazados orgánicos que se suavizan solos en curvas (B: logistics, "Modo libre").
   - **Curva:** la curva sale tangente al tramo anterior y termina donde el jugador hace clic, así que la unión siempre es suave. Con una tecla cambia a curva de tres puntos (inicio, punto de control y final), para la primera curva de un camino o para curvas libres.
   - **Radio mínimo:** ninguna curva, de ningún modo, puede ser más cerrada que `radio_curva_min_m` de su tipo. Si el jugador la dibuja más cerrada, la herramienta la abre hasta ese radio y lo muestra.
3. **Modo en alzado "seguir el terreno".**
   - El tramo sigue un perfil longitudinal: el del terreno a lo largo del eje del camino, muestreado cada `separacion_nodos_min_m` / 4 y suavizado sobre `longitud_suavizado_m`.
   - La pendiente del perfil, medida en el sentido del tramo (F2), no puede superar `min(pendiente_max_grados[tipo], límite del jugador)`.
   - De lado, la superficie del camino es horizontal.
   - La diferencia entre la superficie del camino y el terreno se encarga a terraformación como pequeños cortes y rellenos, y en ningún punto puede pasar de `ajuste_terreno_max_m`. Cuenta todo: el suavizado, el aplanado lateral (en una ladera de pendiente lateral θ, la mitad del ancho × tan θ) y la diferencia entre la altura de un nodo impuesta (por una unión o escrita) y el terreno. Los taludes de esos cortes y rellenos no cuentan para el ajuste, pero sí para la huella (`mundo/terraformacion`, regla 8).
   - La parte de un tramo que no cumple estas condiciones queda marcada como no construible en el plano.
4. **Modo en alzado "rasante fija".**
   - La altura de cada nodo es la del terreno donde se hace clic, o la que el jugador escriba (con la prioridad de la regla 1).
   - El tramo es una rampa de pendiente uniforme entre sus dos nodos, también a lo largo de una curva. De lado, su superficie es horizontal.
   - El camino encarga a `mundo/terraformacion` los cortes, rellenos, taludes y muros que hagan falta. Se rigen por las reglas y fórmulas de terraformación.
   - **Muros automáticos** (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23). Donde el talud de un encargo del camino no aterriza (terraformación, regla 8 y F4), el encargo lleva muro en ese borde, del material `material_muro_camino` de `data/`, que el jugador puede cambiar en el plano. El plano muestra el muro, su material y su coste. Si ni con muro es construible (el talud que va encima no aterriza: terraformación, F5), esa parte no es construible.
   - Si el jugador ha fijado un límite de pendiente, la herramienta ajusta la altura del segundo nodo para no superarlo (F3) y lo muestra.
   - Sin límite, una rampa más empinada que el máximo de su tipo no es construible.
5. **Política del plano (elección del usuario, 2026-11-22).**
   - Lo geométrico se ajusta solo y se muestra: el radio mínimo (regla 2), el límite de pendiente (regla 4), la altura de las uniones y el desvío hacia un nodo cercano (regla 1).
   - Lo que no se puede resolver así se marca como no construible, con su motivo, sin depender solo del color.
   - **Un plano con algún tramo no construible no se puede confirmar.** El jugador lo corrige o lo descarta.
6. **Construcción.**
   - El jugador confirma el plano y `construccion/obras` lo ejecuta. Caminos le pide como preferencia el orden desde el origen hacia el destino (B: logistics, "Construcción de caminos"), pero el orden lo decide obras, dentro del orden mínimo de `mundo/terraformacion` (regla 3). Si un tramo se termina fuera de orden, la continuidad de la regla 1 se garantiza al terminar el camino entero.
   - Cada tramo de camino que necesita terraformación la encarga como **un encargo propio** (revisión del 2026-11-23, segunda). En cada tramo, primero se termina su encargo y después la superficie.
   - **Grupo del camino** (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23). Los encargos de los tramos de un mismo camino forman un grupo (`mundo/terraformacion`, casos límite del solape):
     - no se solapan entre sí; si dos comparten celdas junto a un nodo, cada celda es del encargo de menor identificador;
     - comparten el balance de tierra, como un lote de terraza (terraformación, regla 4);
     - sus muros terminados no bloquean los encargos del mismo camino (terraformación, regla 9);
     - se cancelan por tramo, no juntos;
     - "mismo camino" es la serie de tramos de la regla 1; una unión con otro camino no los junta, y al partirse (regla 12) o dividirse (regla 11), cada resto forma su propio grupo;
     - **celdas de un nodo** (revisión del 2026-11-23, cuarta; elección del usuario, 2026-11-23): cuando los encargos de dos grupos distintos comparten celdas en un nodo (tras una unión, una división o un partido), esas celdas cuentan para los dos grupos: no hay solape entre esos encargos y, dentro del nodo, los muros terminados de uno no bloquean al otro. Cada celda compartida es del encargo de menor identificador.
   - Se retiran las plantas de la superficie, que dejan su producto y cuestan su trabajo (F5).
   - Un tramo en obra se recorre como el terreno real que tenga en ese momento, con los escalones que deje la obra (`mundo/terraformacion`, regla 8), sin el efecto del camino.
   - **Agua donde hay que trabajar** (principio del usuario, 2026-11-25: el juego valida la física, no el estado del agua). La validación de un plano nunca mira el agua del momento: solo la orografía (la forma del terreno y el mapa estático del agua). Si al ejecutarse hay agua donde hay que trabajar, los colonos no pueden trabajar allí mientras la haya, y el tramo espera **bajo agua**:
     - la terraformación de su encargo sigue `mundo/terraformacion`, regla 14 (los cortes esperan bajo agua; los rellenos y los muros se pueden hacer);
     - la superficie de un camino no avanza mientras alguna de sus celdas está bajo agua;
     - una pasarela no empieza ni avanza mientras alguna celda de sus dos extremos está bajo agua: para ella, el sitio donde hay que trabajar son sus extremos. El agua que corre bajo el tablero no la para: una pasarela se construye sobre el agua; y un agua que llegara al tablero cubriría antes sus extremos (decisión del usuario, 2026-11-25);
     - "bajo agua" usa el mismo criterio de lámina que `mundo/terraformacion`, regla 14, aplicado a las celdas de trabajo del tramo (la superficie de un camino; los dos extremos de una pasarela): el tramo pasa a esperar cuando alguna de ellas tiene una lámina de al menos `profundidad_visible_min_m` + `histeresis_bajo_agua_m`, y deja de esperar cuando todas bajan de `profundidad_visible_min_m`, estrictamente. La lámina se lee en cada paso de la simulación (décima revisión);
     - el tramo no cambia de estado por esperar (sigue Confirmado sin empezar, En obra o, si es la obra nueva de un tramo En reemplazo, En reemplazo) y sigue solo cuando baja el agua, con lo hecho conservado. No es un bloqueo ni hay aviso previo; la espera se ve como cualquier obra parada (abajo).
   - Una obra de camino parada (bajo agua, esperando tierra o material) se ve en el mundo, y se avisa si se alarga, como en `mundo/terraformacion`, regla 15: es el estado de la obra, no una previsión.
   - En el modo de validación (ciclo 7 del mapa de sistemas) se aplica directamente.
7. **Senderos emergentes.**
   - El sendero no es un objeto de la red: es el desgaste del suelo de cada sitio. Un sitio es una celda de la rejilla del terreno (→ ADR).
   - Cada vez que la ruta de un colono entra en un sitio suma una travesía a su uso. Cada día el uso decae un `decaimiento_uso_dia` (F4).
   - Al superar `umbral_sendero` aparece el sendero, y desaparece al bajar de `umbral_borrado_sendero`, que es más bajo.
   - El uso se registra también bajo un camino construido, aunque allí no se vea. Al desmantelar el camino, el desgaste aflora como sendero si el sitio ya era sendero (F4: estado con histéresis).
   - En un sitio con agua visible (`profundidad_visible_min_m` de hidrología) el uso no crece.
   - El sendero acelera el paso, así que atrae más tránsito: es un bucle positivo deliberado. Lo frenan el número de colonos, el decaimiento y la pendiente.
   - El jugador convierte un sendero en camino con la herramienta.
8. **Desplazamiento.** Caminos es dueño del efecto del terreno (mapa de sistemas; F1).
   - La velocidad de un colono depende de la superficie (tipo de camino, o sustrato si no hay camino), de la pendiente en el sentido de la marcha, del agua que pisa y de la vegetación densa. Ir y volver pueden costar distinto.
   - La transitabilidad y el coste se dan **por paso** entre dos sitios vecinos y en su sentido, no por sitio (revisión del 2026-11-23, segunda; la vecindad → ADR). Un paso con una pendiente por encima de `pendiente_max_transitable_grados` no se puede dar; por debajo, la pendiente solo modula la velocidad (Tobler). Un sendero no exime de la pendiente.
   - **Pendiente de un paso** (revisión del 2026-11-23, tercera): se mide con la cota de la superficie por la que se camina, la del camino o el tablero si los hay y la del terreno si no. La exención del límite de pendiente solo vale cuando los dos sitios son del mismo camino construido, o de dos tramos unidos por un nodo.
   - Un paso que cruza un muro terminado o una pared de roca (`mundo/terraformacion`, reglas 7 y 9) no se puede dar, salvo por un camino construido que pase por encima (revisión del 2026-11-23, tercera).
   - **Acopio** (decisión del usuario, 2026-11-25: es consecuencia, no prohibición; confirmada para cualquier sitio el mismo día). Un paso hacia una celda ocupada por un acopio (`mundo/terraformacion`, regla 5), sobre un camino o fuera de él, no se puede dar mientras el acopio esté allí: el montón corta el paso. Un camino bajo un acopio sigue existiendo y no cambia de estado; cuando el acopio se vacía, sus celdas vuelven a recorrerse. Dónde se puede poner un acopio es de `mundo/terraformacion`.
   - **Montón suelto** (propagación de `produccion/recursos-y-materiales`, 2026-11-26). Un montón suelto (`produccion/recursos-y-materiales`, regla 9) no es un acopio ni un almacenamiento: no corta el paso, ni sobre un camino ni fuera de él, y el camino no cambia (su caso límite «Si un montón está sobre un camino»).
   - **Pila de un almacenamiento** (decisión del usuario, 2026-11-27; `logistica/almacenamiento`, pregunta 2). La pila exterior de un almacenamiento no corta el paso, como un montón suelto: no cambia ninguna celda intransitable ni dispara el recálculo de zonas.
   - **Obra que pisa un almacenamiento** (decisión del usuario, 2026-11-27; `logistica/almacenamiento`, regla 14). La obra de un camino (o un encargo de terraformación de su grupo) cuya huella pisa celdas de un almacenamiento es construible, como si pisara un acopio: la obra vacía antes esas celdas con un tramo de vaciado (`mundo/terraformacion`, regla 5, «Almacenamiento pisado por una obra»), que va antes que los tramos que las tocan, y con agua queda Bajo agua. No es una causa de «no construible».
   - Fuera de las pasarelas, un sitio con agua más profunda que `profundidad_vadeable_max_m` no se puede recorrer, y vuelve a poder recorrerse cuando baja a `profundidad_vadeable_max_m` − `histeresis_agua_m` o menos, para que las rutas no oscilen (revisión del 2026-11-23, quinta). En una pasarela manda el estado del tramo (regla 9).
   - Un sitio con camino de tierra, o sobre limo o arcilla, se embarra cuando no puede absorber el agua que le llega (F1). Como un camino infiltra menos, sobre limo o arcilla se embarra antes que el terreno de alrededor (pilar 1; B: logistics, "barro en lluvia"). Una pasarela no se embarra.
   - **Cruzar una pasarela** (revisión del 2026-11-23, tercera). Una pasarela solo se entra y se sale por sus dos extremos. Un colono entra al pisar el primer sitio del tramo y sale al pisar el primero de fuera, por cualquiera de los dos extremos; parar dentro no lo saca. Al entrar queda fijado su factor de agua, que conserva hasta salir aunque el tramo pase a Cortado. Para planificar rutas solo cuenta el estado del tramo, nunca el colono. Ningún destino ni parada voluntaria cae dentro de una pasarela.
   - **Rescate** (revisión del 2026-11-23, tercera y cuarta).
     - Si un colono queda en un sitio sin ningún paso de salida que se pueda dar (una obra, un camino borrado, un acopio, el agua), pasa al sitio más cercano en línea recta, en planta y de centro a centro, que tenga algún paso de salida que se pueda dar, no esté dentro de una pasarela y esté en la misma zona conectada que su destino (o, si no tiene destino, en la mayor zona conectada a su alcance); si empatan, al de menor índice. Desde su sitio nuevo replanifica (decisión del usuario, 2026-11-23, quinta revisión). Si hay sitios con salida a su alcance pero ninguno en la zona de su destino, el colono no se mueve y queda en una isla (abajo). Un sitio sin ningún paso de salida no se evalúa como isla: primero va el rescate; si el rescate falla porque no hay ningún sitio con salida a `radio_rescate_max_m` o menos, solo se da el aviso de rescate fallido, no el de isla (octava revisión, 2026-11-25).
     - Se evalúa en cada paso de la simulación, como último proceso por paso (fase 2 de `partida/tiempo`, regla 12), después de los cambios de la fase 1 y del agua de ese paso, para los colonos que en ese paso pasan a no tener ninguna salida. El rescate cambia la posición de un colono, que no es de caminos: es una orden que se aplica en la fase 1 del paso siguiente (`partida/tiempo`, regla 12; quién escribe la posición lo declara `colonos`, acción pendiente). Si al aplicarse el sitio ya no tiene salida, la orden se descarta y el colono espera al reintento diario. Si no hay ningún sitio con salida a `radio_rescate_max_m` o menos, el colono se queda y lo vuelve a intentar en el reintento diario, que corre al cerrar cada día (fase 3, después de hidrología; su orden también se aplica en el paso siguiente); el aviso de rescate fallido sale solo la primera vez.
     - No se aplica a un colono que cruza una pasarela Cortada; sí si el tramo se borra con él dentro.
     - **Islas** (elección del usuario, 2026-11-23; definida en la revisión del 2026-11-23, quinta). Una **zona conectada** es un conjunto de sitios unidos por pasos que se pueden dar en los dos sentidos. Una **isla** es una zona conectada con algún colono dentro cuyo destino está fuera de ella, que no es la **tierra firme**: la zona conectada más grande del mapa (si empatan, la de menor índice de sitio). Ejemplos de isla: una plataforma rodeada de escalones, una orilla aislada por una zanja. Así, la tierra firme nunca es isla, aunque algún colono suyo tenga su destino en una isla; en cambio, una zona que no es tierra firme es isla si algún colono suyo tiene el destino fuera de ella, esté donde esté ese destino. Sus colonos no se rescatan: es consecuencia de la obra o del agua (pilar 3). Un aviso de isla vale mientras la zona siga siendo isla; si deja de serlo, o una obra la une o la parte, la zona resultante es otra isla y vuelve a avisar, aunque conserve el menor índice de sitio (el índice no identifica una isla). Criterio de tierra firme: elección del usuario, 2026-11-25 (séptima revisión). Se avisa una vez mientras exista con colonos, y el aviso lleva la vista a la obra que la causó (decisión del usuario, 2026-11-25; sus marcas las dibuja `interfaz/avisos`), salvo la isla del agua y la isla sin causa, abajo; si deja de ser isla y vuelve a serlo, se avisa de nuevo. **Isla del agua con un tramo cortado en su borde** (decisiones del usuario, 2026-11-25 y 2026-11-26; `interfaz/avisos`, reglas 6, 14 y 21). Un tramo está **cortado por el agua** cuando es una pasarela Cortada (regla 9) o un tramo de camino con algún sitio intransitable por el agua (arriba, con su histéresis). Una isla del agua con algún tramo cortado por el agua en su borde no lleva contorno de isla ni iconos «atrapado» en sus colonos: solo se ve la señal de Cortado de ese tramo (requisitos visuales). Vale para la que crea el corte, que se avisa como el corte del tramo, solo la primera vez de cada estación (regla 16), y para la que aparece más tarde mientras el tramo sigue cortado (por ejemplo, porque un colono cambia de destino; «Isla sin causa en su paso», abajo), que se avisa como isla. Su aviso es crítico y lleva la vista al tramo cortado por el agua de su borde de menor identificador. **Isla del agua sin tramo cortado en su borde** (decisión del usuario, 2026-11-25, octava revisión): si la aísla el agua sin ningún tramo cortado por el agua en su borde (una crecida en terreno abierto), lleva el aviso de isla normal, con contorno e iconos, que lleva la vista al sitio intransitable por el agua más cercano a la isla, medido desde el punto de F3 de `interfaz/avisos` y, si empatan, el de menor índice de sitio (decisión del usuario, 2026-11-26; avisos-rev3, 9a), como mucho una vez por estación (la estación es la de la fecha del inicio del paso, como en Cortado). **Qué isla del agua es «la misma»** (decisión del usuario, 2026-11-25, tras la novena revisión): una isla del agua nueva no se avisa si comparte algún sitio con una isla del agua ya avisada en esa estación; si no comparte ninguno, se avisa. El reinicio por estación (Cadencias) borra la lista de islas del agua avisadas. **Una isla, un solo aviso mientras viva su corte** (decisión del usuario, 2026-11-26; avisos-rev3, 2a): mientras viva el `camino_cortado` que la aísla, esa isla cuenta como ya avisada; si reaparece (por ejemplo, porque un colono cambia de destino), no se avisa de nuevo ni pausa otra vez: solo vuelve a ordenarse como crítica, y el aviso heredado se empareja como isla. **Dos tramos que juntos aíslan una zona** (avisos-rev3, 8a): solo se reavisa el tramo cuyo corte completa el aislamiento, y solo ese gasta su marca de aviso (regla 16). **Causa de una isla:** de las obras que terminan o se cancelan en el paso en que se forma, y de los tramos que se borran o se desmantelan en él, la que cambia algún paso entre la isla y el resto del mapa; una obra que termina en otra parte del mapa no cuenta (novena revisión). Si son varias, la de menor identificador; si en ese paso hay a la vez una de ellas y un cambio del agua, manda la obra. Si no hay ninguna y algún sitio del borde de la isla cambia su estado de agua en ese paso, o alguna pasarela de su borde pasa a Cortado, la causa es el agua. Una pasarela Cortada en el borde de una isla cuenta como intransitable por el agua: esa isla es una isla del agua (decisión del usuario, 2026-11-26; en una pasarela manda el estado del tramo, no el del sitio). **Isla que sigue tras reabrirse un tramo** (decisión del usuario, 2026-11-26; `interfaz/avisos`, regla 14): si un tramo cortado por el agua del borde de una isla se reabre y la zona sigue siendo isla (por otro corte o por el terreno), es la misma isla, aunque la zona haya cambiado (excepción a «la zona resultante es otra isla», que vale para las obras): caminos publica que hereda el aviso que la cubría, sin aviso nuevo ni pausa. Lleva contorno e iconos «atrapado» solo si ya no le queda ningún tramo cortado por el agua en su borde. **Isla sin causa en su paso** (decisión del usuario, 2026-11-25, tras la novena revisión): si la isla aparece sin obra ni cambio del agua en ese paso (un colono de una zona que ya estaba separada cambia su destino, o la primera evaluación de la partida):
       - si algún sitio de su borde es intransitable por el agua (estado de agua de un sitio) o es de una pasarela Cortada, se trata como isla del agua: su causa es el agua y se avisa como mucho una vez por estación, con la misma regla de «la misma» isla del agua. Si tiene algún tramo cortado por el agua en su borde, no lleva contorno ni iconos y la vista va al de menor identificador (arriba; decisión del usuario, 2026-11-26); si no, la vista va al sitio intransitable por el agua más cercano a la isla, con la medida de arriba (punto de F3; empate, menor índice);
       - si no, lleva el aviso de isla sin causa, con la vista en la propia isla, una vez mientras exista con colonos, como cualquier otra isla que no es del agua.
       - El **borde de una isla** son los sitios de fuera de ella vecinos de alguno de los suyos (la vecindad → ADR). Es el mismo borde que decide si la causa de una isla es el agua.
       - Sus colonos con destino fuera de ella llevan en el mundo la marca "atrapado" (principio transversal), salvo en la isla del agua con un tramo cortado por el agua en su borde, que solo lleva la señal de Cortado (arriba). **Destino inalcanzable** (decisión del usuario, 2026-11-25, octava revisión): el destino de algún colono de tierra firme que está fuera de la tierra firme. Se avisa aparte, uno por destino, mientras siga inalcanzable; si deja de serlo y vuelve a serlo, se avisa de nuevo. Los colonos de una isla no lo generan: solo dan el aviso de isla. Detectarlo es parte del contrato de "no hay ruta" (→ ADR). Decidido (usuario, 2026-11-25; precisado con el criterio de tierra firme, confirmado por el usuario el mismo día): la tierra firme no es isla aunque tenga colonos con destino fuera de ella; ese destino solo se avisa como inalcanzable. Decidido (usuario, 2026-11-25): si la zona de una isla se une a otra o se parte, la zona resultante es una isla distinta y vuelve a avisar, aunque conserve el menor índice de la original.
     - Los rescates fallidos de un mismo paso se avisan juntos, en un solo aviso.
   - Los animales y los carros tendrán sus propias tablas cuando lleguen.
9. **Cruzar: pasarela o terraplén (elección del usuario, 2026-11-21, 2026-11-22 y 2026-11-23; sin vados: decisión del usuario, 2026-11-26).**
   - **Decide el jugador** (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23). Para cruzar un cauce, un barranco o cualquier otro sitio, el jugador elige una pasarela, un camino de rasante fija con su terraplén o un camino que sigue el terreno y baja y sube con él. La herramienta no detecta cauces: el jugador elige la pasarela con su subherramienta o cambiando el tipo de un tramo (`interfaz/herramientas-de-trazado`, regla 13; decisión del usuario, 2026-11-26). **No hay vados** (decisión del usuario, 2026-11-26): el vado daba por hecho que el lecho del río es una entidad, y el cauce es orografía. Un camino que cruza el agua es un camino normal: se recorre a pie mientras el agua no pasa de `profundidad_vadeable_max_m` y es intransitable por encima (regla 8). **Una pasarela se puede trazar en cualquier sitio** (decisión del usuario, 2026-11-25, reglas que no son física: deja sin efecto la decisión C-D4 del 2026-11-23, que la limitaba a un cauce del mapa estático del agua o a una hondonada). La limitan solo sus reglas físicas, abajo, y el coste (F5). Ninguna regla de caminos protege los cauces: cuenta solo la forma del terreno, no el agua. Que un terraplén haga de dique, o que el agua cruce por encima del camino y lo haga intransitable mientras dure (regla 8), es consecuencia de su decisión. No hay excepciones: el río y su cauce, con su entrada y su salida, son orografía y se pueden cortar o rellenar como cualquier terreno (`mundo/terraformacion`, regla 11; decisión del usuario, 2026-11-23).
   - **Aviso de agua: solo el estado actual** (revisión del 2026-11-23, quinta; criterio del usuario, 2026-11-25).
     - **Agua profunda:** "intransitable ahora" cuando un camino (no una pasarela) pasa por sitios con agua más profunda que `profundidad_vadeable_max_m`; es construible y no impide confirmar (decisión del usuario, 2026-11-23). Es el estado actual de esos sitios (regla 8), no una previsión.
     - **Pasarela con agua por encima de su umbral al trazar** (decisión B del usuario, 2026-11-25): el plano solo muestra la profundidad actual del agua como dato, sin aviso. El tramo es construible y se puede confirmar; si al ejecutarse hay agua donde hay que trabajar, espera bajo agua (regla 6).
     - **Sin avisos predictivos.** El plano no avisa de lo que podría pasar: ni de que un relleno pueda hacer de dique, ni de que una crecida pueda cubrir el camino o el tablero, ni del margen de una pasarela sobre el agua, ni de que una pasarela vaya a terminar Cortada. Si el agua se embalsa contra un terraplén o corta un paso, el jugador lo ve en el mundo cuando pasa, y entonces sí hay aviso del estado (Cortado, intransitable, isla; reglas 8 y 16). El mundo puede sorprenderle (criterio del usuario, 2026-11-25; sustituye los avisos de dique y de crecida de la quinta revisión).
   - **Pasarela:** un tablero de madera sobre pilares de madera. Para el agua, los pilares no cuentan: la pasarela no corta el flujo. Sus límites son físicos (decisiones del usuario, 2026-11-25, reglas que no son física): el tablero no corta el terreno, cada vano y cada pilar caben en lo que da la madera, y el tablero no es más empinado que un camino de tierra.
     - **Tablero** (decisión del usuario, 2026-11-25: puede ir inclinado; antes, siempre horizontal). El tablero es una rampa recta entre las cotas de sus dos extremos, de pendiente uniforme y horizontal de lado, como un tramo de rasante fija (regla 4). Su pendiente no puede pasar de `min(pendiente_max_grados[tierra], límite del jugador)` (F2): con límite del jugador, la herramienta ajusta la cota del segundo extremo (F3) y lo muestra; sin límite, un tablero más empinado no es construible. Se recorre como un camino de tierra (regla 8).
     - **Altura** (elección del usuario, 2026-11-23; ajustada el 2026-11-25). El jugador elige la altura del tablero sobre el terreno de cada extremo (la misma en los dos, salvo que las separe), de 0 a `altura_pilar_max_m`. La cota de cada extremo es esa altura más la de su terreno, salvo que mande la altura de una unión (regla 1). Todas las alturas de la pasarela se miden sobre el terreno natural, el de antes de sus accesos. Para un tablero horizontal entre extremos a distinta cota, el jugador da más altura al extremo bajo o fija el límite de pendiente en 0° (F3).
     - **El tablero no corta el terreno** (decisión del usuario, 2026-11-25). En toda su longitud y todo su ancho, el tablero queda a la cota del terreno o por encima; si el terreno lo atraviesa en algún punto (una loma entre los extremos, por ejemplo), no es construible. No hay holgura mínima: se quita `altura_pasarela_min_m` como condición de existencia. Donde el tablero deja menos de `altura_libre_min_m`, lo de debajo queda cortado para quien pasa por debajo (abajo). El grosor del tablero no cuenta en el MVP (simplificación técnica, no regla de juego).
     - **Altura de los pilares** (dudosa D1 de la lista de reglas que no son física, 2026-11-25: el rango de altura se justifica desde el material). Ningún pilar mide más de `altura_pilar_max_m` desde el terreno natural de su celda hasta el tablero: es el largo de un pilar de madera de una pieza que los colonos levantan sin otra estructura; más alto ya es un puente, fuera del MVP. Si alguno pasa, no es construible. Sustituye al rango `altura_pasarela_min_m`–`altura_pasarela_max_m`: el mínimo no tenía razón material (la holgura ya no existe) y el máximo se medía en los extremos, no donde el pilar es más alto. Los pilares se cobran por su altura real hasta el terreno (F5), así que una pasarela sobre un barranco hondo cuesta más que sobre llano.
     - **Sin largo máximo** (decisión del usuario, 2026-11-25; quita `luz_pasarela_max_m`). Con un pilar cada `separacion_pilares_m` como mucho, el largo total no tiene límite físico: lo limitan el coste (F5) y la altura de los pilares.
     - **Bajo el tablero** (revisión del 2026-11-23, cuarta; elección del usuario, 2026-11-23): el terreno de debajo, también el lecho seco, se sigue recorriendo como terreno si entre él y el tablero quedan al menos `altura_libre_min_m`; si no, para quien va por el terreno esas celdas son una pared. Los pilares no son pared. Al tablero solo se sube por sus extremos. Cada celda bajo un tablero tiene así dos superficies, con su uso cada una (→ ADR).
     - **Sobre caminos, edificios y acopios** (decisión del usuario, 2026-11-25; sustituye la de la quinta revisión del 2026-11-23). Una pasarela puede pasar sobre un camino existente si deja al menos `altura_libre_min_m` entre el tablero y la superficie del camino en toda la franja que cruza, para que pasen personas; si deja menos, no es construible. El camino de debajo sigue transitable. Por ahora no puede pasar sobre edificios ni acopios: si su tablero cruza alguno, no es construible. Es la misma configuración vista desde el otro lado: un camino nuevo que pasa bajo una pasarela existente no es construible si el tablero le deja menos de `altura_libre_min_m` o si cruza la celda de un pilar. Los tramos que se unen a los extremos de la pasarela (sus accesos) no cuentan ni para la altura libre ni para los pilares (novena revisión).
     - **Posición de los pilares** (decisión del usuario, 2026-11-25, octava revisión; ajustada el mismo día: un pilar nunca queda sobre un camino). Los pilares fijos son uno en cada extremo del tablero y, a cada lado de la franja de cada camino que el tablero cruza, uno en el punto del eje más cercano a esa franja cuya celda no es del camino (decisión del usuario, 2026-11-25: la herramienta calcula los pilares para respetar el camino de debajo). Entre cada dos pilares fijos consecutivos van los mínimos necesarios para que ninguna separación entre pilares consecutivos pase de `separacion_pilares_m`, repartidos a distancias iguales a lo largo del eje. Todos van centrados en el ancho del tablero. Así ningún pilar cae sobre un camino, aunque los contiguos queden más juntos que `separacion_pilares_m`. El vano sobre un camino (entre los dos pilares fijos que flanquean su franja) tampoco puede pasar de `separacion_pilares_m`, porque la madera no da más: si pasa, la pasarela no es construible. Así, un camino cuya franja a lo largo del eje es más ancha que `separacion_pilares_m` no se salva con una pasarela (decisión del usuario, 2026-11-25: es la física del material). Cada pilar ocupa la celda de su punto; si el punto cae en el borde entre celdas, la de menor índice (novena revisión). Es determinista y la vista dibuja exactamente esos pilares. La madera y el trabajo de los pilares siguen siendo los de F5 (hueco real), no dependen de su número.
     - **Madera** (revisión del 2026-11-23, cuarta). Una pasarela reserva toda su madera o nada, como el material de un muro (`mundo/terraformacion`, regla 9), y si no la hay espera ("esperando material"). Se construye de una vez: hasta terminarla no hay tablero, y si se cancela antes, su madera vuelve como en `mundo/terraformacion`, regla 12.
     - **Obras bajo el tablero** (decisión del usuario, 2026-11-23, quinta revisión; ajustada el 2026-11-25: la pasarela solo cae si pierde un apoyo). Con la opción "respetar caminos", una terraformación ajena no cambia el terreno bajo el tablero (regla 12; decisión del usuario, 2026-11-25, tras la novena revisión), así que lo que sigue solo se aplica sin esa opción. Una terraformación ajena sin esa opción puede cambiar el terreno bajo una pasarela construida; al terminar, se recalcula qué celdas de debajo son pared (`altura_libre_min_m`). La pasarela solo se pierde, entera (regla 12), en dos casos:
       - **cae**, si la obra rebaja el terreno de la celda de un pilar: el pilar se apoya en ese terreno y queda sin apoyo (decisión del usuario, 2026-11-25);
       - **queda pisada**, si la obra deja el terreno por encima del tablero en algún punto: el tablero no corta el terreno, y una obra que lo entierra lo pisa como pisa cualquier camino (regla 12).
       En los dos casos, el plano de esa obra avisa de que se pierde la pasarela; su madera se recupera entera, como montón suelto en la celda libre más cercana al centro de la pasarela fuera de la huella de esa obra (regla 12; decisiones del usuario, 2026-11-26). Este aviso se mantiene: es el efecto seguro del plan del jugador, no una predicción (decisión D del usuario, 2026-11-25). Subir el terreno bajo el tablero sin llegar a él, o rebajarlo fuera de las celdas de los pilares, no la tira. Una pasarela confirmada sin empezar o en obra (sin tablero ni pilares todavía) se vuelve a validar al terminar una obra ajena que cambie celdas bajo su tablero: si el terreno queda por encima del tablero o algún pilar pasa de `altura_pilar_max_m`, pasa a Bloqueado (regla 12).
     - **Extremos** (decisión del usuario, 2026-11-25: sin orilla seca). Los dos extremos del tablero son nodos y van donde haya terreno que sostenga su pilar, también dentro de una forma del mapa estático del agua (el cauce, una rambla, un meandro o la depresión de la charca inicial; por ejemplo, en la unión de la charca con el cauce). No hay condición propia sobre dónde caen: los limitan solo las reglas físicas de la pasarela (tablero que no corta el terreno, pendiente del tablero, altura de los pilares, pilares fuera de caminos, altura libre sobre caminos) y las de la red (no hay uniones sobre un tablero). Ni el mapa estático del agua ni el agua del momento cuentan para validarlos: si hay agua en un extremo, la pasarela se puede trazar y confirmar, y la obra espera bajo agua como cualquier otra (regla 6). Esto quita la regla de la «orilla seca» (octava revisión y alineación con generación, 2026-11-25) y deja sin efecto, como ya se hizo antes, la decisión C-D3 (b) del 2026-11-23, que exigía "sin agua visible al trazar". Los tramos que se unen a ellos toman su altura (regla 1), se tratan como rasante fija y su terraformación es el acceso: si se trazan con la pasarela, su coste se muestra junto a ella.
     - **Pasarela suelta** (elección del usuario, 2026-11-23). El jugador puede construir una pasarela sola, como un camino de un tramo, y unir los caminos a sus extremos después. Hasta entonces, el escalón entre sus extremos y el terreno se recorre como el terreno real (regla 8).
     - Los accesos pueden hacer de terraplén y retener agua como cualquier relleno (elección del usuario, 2026-11-23), sin aviso previo (criterio del usuario, 2026-11-25).
   - **Paso cortado** (revisión del 2026-11-23, segunda). El estado del tramo de cruce lo decide la mayor profundidad del agua sobre él:
     - una pasarela se corta cuando, en alguna celda bajo el tablero, la superficie del agua (la cota que publica hidrología) pasa de la cota más baja del tablero sobre esa celda, y se reabre cuando en todas baja a esa cota − `histeresis_agua_m` o menos (con el tablero inclinado, la cota cambia a lo largo de él; decisión del usuario, 2026-11-25);
     - en el MVP no hay daños.
   - Mientras una pasarela no está cortada, su tablero se recorre como camino de tierra, sin efecto del agua. Un paso cortado no se puede empezar a cruzar, pero un colono que ya había entrado en el tramo antes del corte sigue con el factor de agua que tenía hasta salir (regla 8).
   - No hay uniones sobre el tablero de una pasarela: la red solo se une fuera de ellos (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22). Un cruce a distinto nivel queda fuera del MVP (regla 15), salvo una pasarela sobre un camino con altura libre suficiente (arriba; decisión del usuario, 2026-11-25). Una pasarela no pasa sobre otra pasarela.
   - El plano muestra la profundidad actual del agua como dato (estado, no previsión), sin aviso por ella en las pasarelas (decisión B del usuario, 2026-11-25). No muestra márgenes ni niveles de crecida (criterio del usuario, 2026-11-25). Ninguna validación de las pasarelas lee el agua del momento: el cauce del mapa estático del agua es forma del terreno.
   - **Garantía de cruce** (decisión del usuario, 2026-11-25: sin largo máximo de la pasarela, la garantía ya no depende de él). Cualquier cauce o rambla se puede cruzar con una pasarela: como no tiene largo máximo y los pilares no cuentan para el agua, salva cualquier ancho apoyando pilares dentro del cauce si hace falta. Solo la limitan sus reglas físicas (arriba), que dependen de la forma del terreno y no del ancho: la altura de los pilares sobre el fondo y la pendiente del tablero entre las orillas. Con los rangos de `mundo/generacion-del-mapa` (`profundidad_cauce_m` hasta 2 m y `profundidad_rambla_m` hasta 3 m, con orillas llanas) y `altura_pilar_max_m` de al menos 3 m, un tablero a ras de las dos orillas siempre cabe. Ya no hay condición de datos entre `ancho_cauce_m` o `ancho_rambla_max_m` y la pasarela (se quita la de la revisión del 2026-11-23, cuarta). El jugador puede poner los extremos fuera del cauce o dentro de él o de otra forma del mapa estático del agua (arriba). Que las orillas admitan accesos es de generación (`mundo/generacion-del-mapa`, reglas 2 y 4).
   - Los puentes (pilares de piedra, más luz) están fuera del MVP.
10. **Agua (elección del usuario, 2026-11-21).** En cada sitio, la infiltración se multiplica por `factor_infiltracion_camino`: el del camino construido si lo hay; si no, el del sendero si el sitio tiene sendero (regla 7); si no, 1. Una pasarela y un tramo en obra no aportan factor propio: no cambian la infiltración del sitio, que usa el del sendero si lo tiene y, si no, 1 (así el sendero del lecho bajo un tablero conserva su efecto; octava revisión). Es el contrato con `agua/hidrologia`, que lo aplica en su F2.
11. **Edición** (B: logistics, característica 8).
    - Se pueden mover, añadir y eliminar nodos, cambiar el ancho o el tipo, dividir un camino y eliminar segmentos sin rehacer el resto.
    - Cambiar algo ya construido es un plano nuevo solo para lo que cambia (los tramos que tocan los nodos movidos, sean dos o los de una unión), con su coste y las mismas reglas. Si es de rasante fija, la terraformación ya hecha se queda (es permanente) y se encarga solo la nueva.
    - Un tramo construido que se reemplaza sigue recorriéndose como construido hasta que la obra nueva sustituye su superficie.
    - Editar un tramo en obra pide confirmación: su encargo se cancela (`mundo/terraformacion`, regla 12) y se planifica lo nuevo, en el mismo comando. Lo ya hecho y la tierra acopiada se quedan. El encargo nuevo entra en el grupo del camino (regla 6), así que no solapa con el que se cierra, y los cierres de los bordes que cubre lo nuevo no se encargan: lo nuevo los absorbe (revisión del 2026-11-23, tercera; elección del usuario, 2026-11-23). Una unión nueva sobre un tramo en obra lo parte, así que cuenta como editarlo (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22).
    - Eliminar un tramo lo desmantela. Su desgaste se queda como sendero, que se borra con el tiempo si nadie lo usa.
    - **Desmantelar una pasarela terminada** (decisión del usuario, 2026-11-26; deja sin efecto la elección del 2026-11-23 «borrada o desmantelada, su madera se pierde»). El jugador puede eliminar una pasarela terminada. Desmantelarla es una obra y cuesta trabajo (F5, `fraccion_trabajo_desmantelar_pasarela`). Al terminar esa obra, la pasarela desaparece entera y toda su madera entra como **recuperada** (`produccion/recursos-y-materiales`, regla 6, entrada d) y nace entera, como montón suelto, en la celda libre más cercana al centro de la pasarela fuera de la huella del desmantelamiento, que son las celdas bajo su tablero, como la de una pasarela borrada (regla 12). Eliminar una pasarela sin empezar o en obra cancela su encargo y su madera vuelve como al cancelar (regla 9, madera).
      - **Mientras se desmantela** (decisiones del usuario, 2026-11-26). La pasarela está **Desmantelando** (estados) y se sigue recorriendo como construida hasta que termina el desmantelamiento, igual que al construirla, que se abre de una vez: su tablero se cruza como un camino de tierra y, como el de una construida, se corta y se reabre con el agua (regla 9). Al terminar, desaparece de una vez; un colono que siga dentro se rescata como en cualquier tramo que se borra con él dentro (regla 8). Mientras dura, lleva la marca de obra «desmantelando» (requisitos visuales).
      - **Cancelar el desmantelamiento** (decisión del usuario, 2026-11-27; `construccion/obras`, pregunta 6, opción recomendada). Se puede cancelar desde su ficha. No se ha deshecho nada, así que la pasarela vuelve a **Construido** o, si el agua la tiene cortada, a **Cortado**, y el trabajo hecho se pierde. Sus **celdas de trabajo** para la espera bajo agua (regla 6) son sus **dos extremos**, como al construirla: el agua que corre bajo el tablero no la para.
12. **Terreno.** Caminos nunca cambia la altura por su cuenta: todo cambio pasa por terraformación.
    - La terraformación que encarga un camino nunca lo borra. El talud de cierre de un encargo cancelado nunca recorta un tramo de camino construido ni en obra (`mundo/terraformacion`, regla 12).
    - **Obra de terraformación ajena con la opción "respetar caminos"** (elección del usuario, 2026-11-22): el camino es un borde duro, también si está en obra (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22). La obra no cambia el terreno de la franja del camino, que es su ancho. En una pasarela, construida, en obra o sin empezar, la franja incluye el terreno bajo su tablero, en todo su largo y todo su ancho: la obra no lo cambia (decisión del usuario, 2026-11-25, tras la novena revisión). El camino conserva su posición y su altura. Si el camino atraviesa el área de la obra, la obra se hace a los dos lados, cada uno con su talud o muro contra el camino (`mundo/terraformacion`, regla 11; `interfaz/herramientas-de-trazado`, regla 22). Contra un camino sin empezar o en obra, el talud de la obra ajena se calcula con la rasante prevista del camino, y la huella del encargo del camino (también la del encargo de la obra nueva de un tramo En reemplazo) no cuenta como solape para ella: en las celdas que comparten, fuera de la franja, manda la obra ajena (revisión del 2026-11-23, tercera; En reemplazo: decisión del usuario, 2026-11-25, tras la novena revisión).
    - **Sin esa opción:** la huella del encargo de un camino sin empezar o en obra, o del encargo de la obra nueva de un tramo En reemplazo, tampoco cuenta como solape para la obra ajena, y en las celdas que comparten manda la obra ajena (revisión del 2026-11-23, cuarta; En reemplazo: decisión del usuario, 2026-11-25, tras la novena revisión). La obra borra solo la parte del camino que pisa su huella (`mundo/terraformacion`, regla 8), al terminar el tramo de obra que la pisa:
      - el tramo pisado se parte; cada resto es un camino aparte, como al dividir (regla 11), y queda con un **nodo suelto** en el borde de la obra. Lo borrado ocupa todo el ancho del camino, aunque la huella solo pise un lado, y nunca menos de `separacion_nodos_min_m` a lo largo del eje, así que dos nodos sueltos nunca quedan más cerca (revisión del 2026-11-23, tercera);
      - si la parte pisada incluye un nodo de unión, el nodo se borra y cada rama queda con un nodo suelto;
      - si la obra se come el extremo de un camino, el nuevo extremo es un nodo suelto; si se come el camino entero, desaparece;
      - un resto más corto que `separacion_nodos_min_m` se borra también;
      - una pasarela pisada se borra entera; una pasarela se borra entera también cuando una obra bajo su tablero deja el terreno por encima del tablero o rebaja la celda de un pilar (regla 9, obras bajo el tablero);
      - cada resto conserva el estado del tramo original; si estaba en obra, su encargo se cancela (`mundo/terraformacion`, regla 12) y el resto sigue En obra con un encargo nuevo para lo que le falta, que no solapa con la obra ajena que lo partió. Si ese encargo no es construible por otra causa, el resto pasa a Bloqueado (estados), con su marca y su aviso (revisión del 2026-11-23, tercera y cuarta);
      - si estaba En reemplazo, el encargo de su obra nueva se trata igual: se cancela (`mundo/terraformacion`, regla 12) y cada resto sigue En reemplazo con un encargo nuevo para lo que le falta de su parte, que no solapa con la obra ajena (decisión del usuario, 2026-11-25: opción a de la pregunta 3 de `mundo/terraformacion`). Si ese encargo no es construible por otra causa, la obra nueva pasa a Bloqueado, con su marca y su aviso, y el resto se sigue recorriendo como construido (estados);
      - los identificadores nuevos se asignan en el orden del camino, desde su primer nodo;
      - el trabajo del camino borrado se pierde en el MVP (elección del usuario, 2026-11-23);
      - **trabajo de desmantelar** (decisión del usuario, 2026-11-26; recursos-rev3, 4a): el tramo de la obra que borra una pasarela terminada suma el trabajo de desmantelarla (F5), aunque sea una obra mínima (por ejemplo, rebajar un pilar); así no se recupera toda su madera sin ese trabajo;
      - **madera de una pasarela borrada** (decisión del usuario, 2026-11-26, en la revisión de `produccion/recursos-y-materiales`; sustituye «la madera de una pasarela se pierde»). Si la pasarela borrada estaba en obra o terminada, su madera no se pierde. Solo la ya consumida entra como **recuperada** (`produccion/recursos-y-materiales`, regla 6, entrada d): la de una pasarela terminada (la pasarela se construye de una vez, así que la consume al terminarse; regla 9, madera). La que ya estaba en la obra de una pasarela en obra no se ha consumido nunca: pasa a montón suelto **sin contar como entrada**, porque ya había entrado en el juego (decisión del usuario, 2026-11-26, en la segunda revisión de recursos: así no se cuenta dos veces). La reservada que aún no había llegado vuelve como al cancelar (`mundo/terraformacion`, regla 12). Esa madera, recuperada o no, nace como dice la regla 9 de recursos para las plantas retiradas por una obra: no hay almacenamiento en la pasarela ni consumidor al que vaya directamente, así que nace entero, como un solo montón suelto, en la celda libre más cercana al centro de la pasarela fuera de la huella de la obra que la borra (decisión del usuario, 2026-11-26: no deja montones bajo el agua del cauce). Qué deja al eliminarse cualquier otra construcción se decidirá más adelante;
      - se avisa a la colonia (regla 16); en el mundo queda el hueco, sin marca propia fuera de la herramienta.
    - **Encargo que deja de ser construible** (revisión del 2026-11-23, quinta). Al terminar una obra ajena que comparte celdas con el encargo de un camino sin empezar o en obra, o con el de la obra nueva de un tramo En reemplazo (con la opción o sin ella), ese encargo se vuelve a validar; si ya no es construible (un talud que no aterriza, un muro que no cabe), su tramo pasa a Bloqueado o, si estaba En reemplazo, su obra nueva pasa a Bloqueado y el tramo se sigue recorriendo como construido (estados). Un tramo Bloqueado se vuelve a validar cada vez que termina o se cancela un encargo con huella en sus celdas.
    - Un **nodo suelto** es solo el que deja así una obra; un extremo cualquiera de un camino no lo es. Lo es hasta que se reúne con otro nodo suelto, se une a otro camino, se prolonga o se borra (`interfaz/herramientas-de-trazado`, regla 15). Su marca es de la herramienta, no del mundo: solo se ve con la herramienta de caminos abierta. Sin ella, el camino partido termina donde lo cortó la obra y el hueco se lee en el terreno, sin marca (criterio del usuario, 2026-11-25).
    - **Reunir** dos nodos sueltos crea un tramo nuevo entre ellos, sobre el hueco, con las reglas y el coste de cualquier tramo; no mueve ni rehace los tramos construidos (elección del usuario, 2026-11-23).
13. **Ancho:** configurable entre `ancho_min_m` y `ancho_max_m` de su tipo. En el MVP el ancho solo cambia el coste y la vista; su efecto en la circulación llega con los carros. La validación de datos exige `radio_curva_min_m` > `ancho_max_m` / 2 en cada tipo (con la igualdad, el borde interior acabaría en punta), para que el borde interior de una curva no se cruce consigo mismo.
14. **Determinismo.** Los planos y las ediciones son comandos. No hay azar. Los empates se resuelven por identificador. Las travesías de un día se cuentan como un total por sitio y se suman después de decaer el uso acumulado (F4), así que el orden de los colonos no cambia el resultado. Una travesía es un paso completado hacia un sitio distinto; el rescate no cuenta. Con el mismo estado y los mismos comandos, la red y el desgaste son los mismos.
15. **Fuera del MVP:**
    - caminos compactado y pavimentado (elección del usuario, 2026-11-21);
    - tablas de animales y carros;
    - mantenimiento y desgaste de los caminos construidos;
    - puentes;
    - cruces a distinto nivel, salvo una pasarela sobre un camino (regla 9; decisión del usuario, 2026-11-25);
    - recuperar material al eliminar una construcción, salvo la madera de una pasarela borrada por una obra (regla 12) o desmantelada por el jugador (regla 11; decisiones del usuario, 2026-11-26).
16. **Avisos.** Un tramo que pasa a cortado por el agua (regla 8): una pasarela que pasa a Cortado o un tramo de camino que pasa a tener algún sitio intransitable por el agua, con la señal de Cortado (barrera o hito) sobre ese tramo (requisitos visuales; decisión del usuario, 2026-11-26), un camino partido por una obra, un tramo que se bloquea (la primera vez, no cada vez que vuelve a fallar su validación), los rescates fallidos de un paso (juntos), cada isla y cada destino inalcanzable (regla 8) se avisan a la colonia (`interfaz/avisos`). Un tramo que se corta y se reabre con las estaciones solo se avisa la primera vez de cada estación, salvo una vez más: la primera vez en esa estación que su corte aísla colonos se vuelve a avisar, aunque ya se hubiera avisado esa estación, y ese aviso es crítico (`interfaz/avisos`, reglas 6, 13 y 21: escala; decisión del usuario, 2026-11-26). Una isla del agua (también la isla sin causa en su paso con algún sitio de su borde intransitable por el agua) se avisa como mucho una vez por estación: no se avisa si comparte algún sitio con una isla del agua ya avisada en esa estación (regla 8). La obra nueva de un tramo En reemplazo que se bloquea se avisa como un tramo que se bloquea. Cada aviso lleva su causa (la obra o el agua; la isla sin causa en su paso y sin agua en su borde no lleva ninguna, y su vista va a la propia isla) y lo que señala (tramo, zona y sus colonos, o destino). Los avisos de un mismo paso se emiten en orden: por tipo (Cortado, partido, bloqueado, rescates fallidos, isla, destino inalcanzable) y, dentro de cada tipo, por menor identificador o menor índice de sitio.

### Estados y transiciones

El plano sin confirmar es de la herramienta (`interfaz/herramientas-de-trazado`, estados). La simulación solo conoce lo confirmado.

**Tramo de camino**

| Estado | Pasa a | Cuándo |
|---|---|---|
| Confirmado sin empezar | Empezado (en obra) | Primer efecto irreversible: una planta retirada, material gastado, tierra movida o un tramo de obra terminado (lo decide obras; `interfaz/herramientas-de-trazado`, regla 6) |
| Confirmado sin empezar | Cancelado | "Cancelar último plano confirmado", cancelar desde su ficha o editarlo (regla 11; lo nuevo es otro plano): no deja nada |
| Confirmado sin empezar | Bloqueado | Su encargo deja de ser construible: una obra ajena cambió celdas que comparte con él, o el terreno bajo el tablero de una pasarela queda por encima de él o le alarga un pilar por encima de `altura_pilar_max_m` (regla 12; regla 9) (`mundo/terraformacion`, estados) |
| En obra | Bloqueado | Su encargo deja de ser construible: el resto de un tramo partido cuyo encargo nuevo no es construible, o una obra ajena que cambió celdas que comparte con él (regla 12); en una pasarela en obra, lo mismo que sin empezar: el terreno bajo su tablero queda por encima de él o le alarga un pilar por encima de `altura_pilar_max_m` (regla 9) |
| Bloqueado | El estado del que venía | Se vuelve a validar cada vez que termina o se cancela un encargo con huella en sus celdas, y ya es construible |
| Bloqueado | Cancelado | El jugador lo cancela desde su ficha o lo edita (regla 11) sin haber empezado: no deja nada |
| Bloqueado | Cancelado, con su encargo en Cerrando | El jugador lo cancela desde su ficha o lo edita (regla 11) habiendo empezado: lo hecho se queda y su encargo pasa por Cerrando (`mundo/terraformacion`, regla 12) |
| En obra | Construido | Terminan su encargo de terraformación y su superficie |
| En obra | Cancelado | El jugador lo edita, lo elimina o lo cancela desde su ficha: lo hecho se queda y su encargo pasa por "cerrando" (`mundo/terraformacion`, regla 12) |
| Construido | Cortado | Pasarela: el agua pasa de su umbral (regla 9) |
| Cortado | Construido | El agua baja `histeresis_agua_m` por debajo del umbral |
| Construido o Cortado | En reemplazo | Se confirma una edición que lo cambia: se sigue recorriendo como construido |
| En reemplazo | — (sustituido) | La obra nueva sustituye su superficie |
| En reemplazo | Construido o Cortado | Se cancela la obra nueva antes de sustituir la superficie (lo que esa obra ya hizo se queda). Una pasarela vuelve a Cortado si en ese momento estaba cortada (mientras está En reemplazo se corta y se reabre con el agua, abajo); si no, a Construido |
| Cualquiera menos Cancelado, Desmantelado, Partido o En reemplazo | Partido | Una terraformación ajena sin "respetar caminos" pisa una parte: la parte pisada desaparece y los restos siguen la regla 12 (una pasarela se borra entera) |
| En reemplazo | Partido | Lo mismo: el tramo original pasa a Partido y sus restos siguen En reemplazo (regla 12) |
| Construido, Cortado o En reemplazo | Desmantelado | El jugador elimina un tramo que no es pasarela: queda el desgaste; si estaba En reemplazo, su obra nueva se cancela |
| Construido, Cortado o En reemplazo | Desmantelando | El jugador elimina una pasarela terminada: se encarga su desmantelamiento (regla 11; decisión del usuario, 2026-11-26); si estaba En reemplazo, su obra nueva se cancela. Se sigue recorriendo como construida y lleva su marca de obra |
| Desmantelando | Desmantelado | Termina el desmantelamiento: la pasarela desaparece de una vez, queda el desgaste y su madera entra como recuperada (regla 11) |

Una pasarela no termina con el agua por encima de su umbral: con agua donde hay que trabajar, su obra espera bajo agua (regla 6). Si el agua sube justo después de terminar, pasa de Construido a Cortado como cualquier otro (principio del usuario, 2026-11-25; sustituye la fila "En obra → Cortado"). La espera bajo agua no es un estado del tramo: es una obra parada, como en `mundo/terraformacion`, regla 15.

Mientras está En reemplazo, una pasarela se corta y se reabre con el agua como una construida, sin salir de ese estado. Si la obra nueva de un tramo En reemplazo deja de ser construible, la obra pasa a Bloqueado y el tramo se sigue recorriendo como construido. Si una obra ajena parte un tramo En reemplazo, el tramo original pasa a Partido y cada resto queda En reemplazo, con un encargo nuevo para lo que le falta de su parte de la obra nueva (regla 12; decisión del usuario, 2026-11-25; séptima revisión y opción a de `mundo/terraformacion`). Partido, Cancelado, Desmantelado y sustituido son estados finales.

Mientras está Desmantelando, una pasarela se sigue recorriendo como construida (decisión del usuario, 2026-11-26) y, como En reemplazo, se corta y se reabre con el agua sin salir de ese estado; el Cortado se ve con su señal, además de la marca «desmantelando». Si una obra ajena sin «respetar caminos» la borra mientras se desmantela, pasa a Partido como cualquier pasarela (se borra entera), su desmantelamiento se cancela y su madera nace una sola vez, como la de una pasarela borrada (regla 12).

**Desgaste de un sitio:** sin desgaste → sendero al superar `umbral_sendero`; sendero → sin desgaste al bajar de `umbral_borrado_sendero`.

**Barro de un sitio:** seco → embarrado cuando el exceso de agua del día supera `exceso_barro_mm` en un camino de tierra o sobre limo o arcilla (F1); embarrado → seco tras `dias_secado_barro` días de juego seguidos sin superarlo (F4, reloj).

**Agua de un sitio** (fuera de las pasarelas; regla 8): transitable → intransitable cuando el agua pasa de `profundidad_vadeable_max_m`; intransitable → transitable cuando baja a `profundidad_vadeable_max_m` − `histeresis_agua_m` o menos. Se guarda por sitio.

**Zonas, islas y destinos inalcanzables** (regla 8; octava revisión): se recalculan por evento, solo en los pasos en que cambia algún paso que se puede dar (una obra que termina o se cancela, un tramo que se borra, Cortado o Construido, un sitio que cambia su estado de agua, un acopio que ocupa o deja libres celdas) o el destino de un colono.

**Cadencias**

| Qué | Cuándo avanza |
|---|---|
| Uso, decaimiento y sendero (F4) | Una vez por día de juego (sin `factor_calendario`; F4, reloj) |
| Barro | Una vez por día de juego (sin `factor_calendario`), tras la humedad del suelo (hidrología, F3) |
| Cortado y Construido; agua de un sitio | Con el reloj hidrológico, al cruzar los umbrales (fase 2, antes del rescate) |
| Zonas, islas y destinos inalcanzables | Por evento (arriba), en la fase 2, justo antes del rescate: después de todos los demás procesos por paso (Cortado y Construido, el agua de los sitios y los que terminan obras) |
| Reinicio del aviso de Cortado y del de isla del agua por estación (se borra la lista de islas del agua avisadas) | Fase 3, al cambiar la estación (`partida/tiempo`, regla 12) |
| Obra | Con el trabajo de los colonos (obras) |
| Espera bajo agua de una obra de camino (regla 6) | En cada paso de la simulación, con la lámina de cada celda de trabajo, como `mundo/terraformacion`, regla 14 |
| Planos y ediciones | Por comando |

Los procesos de "una vez por día de juego" (uso, decaimiento, sendero, barro y el reintento diario del rescate) son pasos diarios internos: corren en la fase 3 del paso que cierra el día, después del paso diario de hidrología y con la fecha del anuncio (`partida/tiempo`, regla 12), y leen lo que hidrología acaba de escribir en esa misma fase. Cortado y Construido es un proceso por paso de la fase 2: corre después de los del agua de hidrología, con su instantánea de ese paso y con la fecha del inicio del paso, que decide de qué estación es un aviso de Cortado o de isla del agua (regla 16). El cálculo de zonas, islas y destinos inalcanzables va justo antes del rescate, después de todos los demás procesos por paso (Cortado y Construido, el agua y los que terminan obras), porque los usa (novena revisión), y el rescate por paso (regla 8) es el último proceso por paso de la fase 2, después de los dos (novena revisión de `partida/tiempo`, 2026-11-25; octava de caminos). Un cambio de destino que colonos aplique en la fase 1 de un paso cuenta en ese mismo paso (propuesta a `colonos`).

### Interacción con otros sistemas

| Sistema | Entra a caminos | Sale de caminos | Dueño |
|---|---|---|---|
| mundo/generacion-del-mapa | Terreno, sustrato, trazado del cauce y de las ramblas | — | Generación |
| mundo/terraformacion | Encargos ejecutados; partes de tramo que borra; celdas ocupadas por acopios (regla 8) | Un encargo por tramo, en el grupo del camino; muros automáticos; bordes duros ("respetar caminos") | Terraformación: el terreno. Caminos: lo que pide y sus bordes |
| agua/hidrologia | Profundidad y cota del agua por sitio (estado del agua, Cortado, espera bajo agua de la obra; en el plano, solo como dato y para el aviso de estado "intransitable ahora", nunca para validarlo); exceso de agua del día (lo que no se infiltró, F2) | `factor_infiltracion_camino` por sitio | Hidrología: el agua (solo publica su cota y su profundidad, sin estado del tablero). Caminos: su factor y el estado del tablero, que es el Cortado de la pasarela (regla 9; decisión W6 del usuario, 2026-11-25) |
| construccion/obras | Avance de los tramos y de los desmantelamientos; si un plano ha empezado | Encargos de camino; desmantelamiento de pasarelas (regla 11); orden preferido | Obras |
| colonos, logistica/transporte | Travesías de los colonos (uso) | Factores de desplazamiento por paso; pasos intransitables; rescate | Caminos (los factores) |
| ecologia/vegetacion | Densidad de vegetación; producto de las plantas retiradas | Plantas retiradas | Vegetación |
| produccion/recursos-y-materiales | ID `madera`; existencias (lo reservable, su F3) | Madera consumida por las pasarelas; madera recuperada de una pasarela terminada que se borra (regla 12) o se desmantela (regla 11); madera de una pasarela en obra borrada, que pasa a montón sin contar como entrada (regla 12) | Recursos |
| interfaz/herramientas-de-trazado | El dibujo del jugador | Validación, ajustes, avisos y coste | Interfaz |
| interfaz/avisos | — | Tramo cortado, camino partido, tramo bloqueado, rescates fallidos, islas, destinos inalcanzables; cada uno con su causa y lo que señala (regla 16) | Avisos (también las marcas de isla, "atrapado" y destino inalcanzable) |
| Arquitectura (rutas) | — | Red y coste de desplazamiento por paso y sentido | ADR |

## Fórmulas

### F1. Velocidad de un colono

La fórmula se define como (por paso entre dos sitios, en su sentido):

`v = v_base × f_superficie × f_pendiente × f_agua × f_veg`

`f_pendiente = exp(−3,5 × |s + 0,05|) / exp(−3,5 × 0,05)` si `|s| ≤ tan(pendiente_max_transitable_grados)` o los dos sitios del paso son del mismo camino construido o de tramos unidos por un nodo; si no, el paso es intransitable (función de senderismo de Tobler, 1993, normalizada para que en llano valga 1)

`f_veg = 1 − freno_veg_max × densidad`

`exceso = agua_disponible − I` (de hidrología, F2); hay barro si el exceso del día supera `exceso_barro_mm` en un camino de tierra o sobre limo o arcilla, y dura hasta `dias_secado_barro` días de juego seguidos sin superarlo (F4, reloj). Una pasarela no se embarra

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| v_base | float | 0,5–2 | m/s | data/ | Velocidad a pie en llano (`velocidad_base_m_s`; provisional hasta que colonos defina la suya) |
| f_superficie | float | 0,06–1,8 | — | data/ | `factor_superficie_camino[tipo]` si hay camino o sendero (un tablero de pasarela cuenta como camino de tierra); si no hay camino, `factor_superficie_sustrato[sustrato]` del sitio; por `factor_barro` si hay barro |
| s | float | — | m/m | calculado | Pendiente del paso en el sentido de la marcha (positiva cuesta arriba), con la cota de la superficie por la que se camina en los dos sitios: camino o tablero si los hay, terreno si no (regla 8) |
| 3,5 y 0,05 | float | — | — | constante universal | Coeficientes empíricos de Tobler (1993) |
| f_agua | float | 0–1 | — | calculado | Fuera de las pasarelas: 1 con agua por debajo de `profundidad_visible_min_m` (hidrología); `factor_vado` mientras el sitio es transitable por su estado de agua (hasta `profundidad_vadeable_max_m`); 0 mientras es intransitable (por encima, y hasta que baja a `profundidad_vadeable_max_m` − `histeresis_agua_m`; estados). En una pasarela: 1 si no está cortada, 0 si lo está (salvo el colono que ya estaba dentro) |
| freno_veg_max | float | 0–0,5 | — | data/ | Freno máximo de la vegetación densa |
| densidad | float | 0–1 | — | calculado | Densidad de vegetación del sitio (de `ecologia/vegetacion`) |
| agua_disponible, I | float | ≥ 0 | mm/día | calculado | Lluvia más lámina, e infiltración del día (hidrología, F2) |

**Rango de salida:** 0 (intransitable: agua profunda, paso cortado, pendiente fuera de camino, muro, pared de roca o acopio; regla 8) o positiva. Con los valores iniciales, el máximo es 1,2 × 1,25 × 1,19 ≈ 1,79 m/s, en camino de tierra y bajada del 5 %. Con los extremos de los rangos seguros, 2 × 1,8 × 1,19 ≈ 4,3 m/s. La vegetación frena como mucho a la mitad.
**Ejemplos:**
- Camino de tierra con una subida del 10 %: f_pendiente = exp(−0,525) / exp(−0,175) ≈ 0,705, y v = 1,2 × 1,25 × 0,705 ≈ 1,06 m/s. En bajada del 10 %: f_pendiente = exp(−0,175) / exp(−0,175) = 1, y v = 1,50 m/s.
- Ladera de grava sin camino al 20 %: f_pendiente ≈ 0,497, y v = 1,2 × 0,9 × 0,497 ≈ 0,54 m/s, la mitad.
- Camino de tierra embarrado en llano: 1,2 × 1,25 × 0,6 = 0,90 m/s, por debajo de la grava sin camino (1,08 m/s). Es intencionado: con barro, el atajo campo a través puede compensar.

### F2. Pendiente de un tramo

La fórmula se define como:

- Rasante fija: `pendiente = atan(|h₂ − h₁| / L_planta)`. El tablero de una pasarela usa la misma fórmula, con las cotas de sus dos extremos y el tipo camino de tierra (regla 9; decisión del usuario, 2026-11-25)
- Seguir el terreno: la pendiente máxima del perfil suavizado (regla 3), medida en el sentido del eje del tramo entre puntos consecutivos del muestreo
- Condición: `pendiente ≤ min(pendiente_max_grados[tipo], límite del jugador)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h₁, h₂ | float | — | m | calculado | Altura de los dos nodos |
| L_planta | float | ≥ `separacion_nodos_min_m` | m | calculado | Longitud del tramo vista desde arriba, también a lo largo de una curva |
| pendiente_max_grados[tipo] | float | 5–30 | ° | data/ | Pendiente máxima del tipo; la validación de datos exige que no sea mayor que `pendiente_max_transitable_grados` |
| longitud_suavizado_m | float | 2–30 | m | data/ | Longitud sobre la que se suaviza el perfil |

**Rango de salida:** de 0 a menos de 90°; se cumple o no la condición. Un camino que va por una curva de nivel tiene pendiente 0 aunque la ladera sea empinada.
**Ejemplo:** 4 m de desnivel en 50 m dan 4,57°.

### F3. Ajuste con límite (regla 4)

La fórmula se define como:

`h₂' = h₁ ± tan(límite) × L_planta` (solo si la pendiente supera el límite)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| límite | float | 0–`pendiente_max_grados[tipo]` | ° | calculado | Límite que fija el jugador en la herramienta |

**Rango de salida:** la nueva altura del segundo nodo, con la misma dirección (sube o baja) que la del clic. Con límite 0, el tramo queda horizontal. Si el segundo nodo es una unión o tiene altura escrita, manda esa altura (regla 1) y, si así se pasa del límite, el tramo no es construible. La altura original del clic se guarda, para recalcular al editar.
**Ejemplo:** con un límite de 8° en 50 m, la diferencia de altura máxima es de 7,03 m.

### F4. Uso y sendero

La fórmula se define como:

`uso' = uso × (1 − decaimiento_uso_dia) + travesias_del_dia`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| uso | float | ≥ 0 | travesías | calculado | Uso acumulado del sitio |
| decaimiento_uso_dia | float | 0,01–0,5 | 1/día de juego | data/ | Fracción del uso que se olvida cada día de juego, sin `factor_calendario` |
| travesias_del_dia | int | ≥ 0 | travesías | calculado | Veces que la ruta de un colono ha entrado en el sitio ese día de juego |
| umbral_sendero, umbral_borrado_sendero | float | > 0 | travesías | data/ | Aparece por encima del primero; se borra por debajo del segundo. La validación de datos exige que el segundo sea menor |

**Reloj** (decisión del usuario, 2026-11-25, la misma que para la franja de barro de `agua/hidrologia`, su W10): F4 y el secado del barro (`dias_secado_barro`) cuentan días de juego, sin escalar por `factor_calendario`; en las clases de `partida/tiempo`, regla 4, van con el reloj del día, como esa franja. Con 0,05, un sendero tiene una constante de tiempo de unos 20 días de juego, sea cual sea `dias_por_estacion`; con el día de 4 min reales de `partida/tiempo` son unos 80 min reales a velocidad 1 y 1,6 min a 50x.

**Rango de salida:** ≥ 0. En equilibrio, `uso = travesías diarias / decaimiento_uso_dia`, al que se llega sin superarlo. Para que salga un sendero hacen falta más de `umbral_sendero × decaimiento_uso_dia` travesías diarias sostenidas.
**Ejemplo:** (días de juego) con 0,05 de decaimiento y un umbral de 100, 5 travesías diarias no bastan (el uso tiende a 100 sin pasarlo). Con 6, `uso = 120 × (1 − 0,95ⁿ)` es 99,02 el día 34 y supera 100 el día 35 (100,07). Sin uso, un sendero de 100 baja de 40 el día 18.
**Extremo:** con decaimiento 0 nunca se borraría un sendero; por eso el mínimo es mayor que 0.

### F5. Trabajo y madera de construcción

Las fórmulas se definen como:

`trabajo = área × horas_camino_m2[tipo] + n_plantas × horas_retirar_planta + trabajo_terraformacion + L_pasarela × horas_pasarela_m + A_pilares × horas_pilares_m2`

`madera = L_pasarela × madera_tablero_m3_por_m + A_pilares × madera_pilares_m3_por_m2`

`A_pilares = ∫ (cota_tablero(x) − terreno(x)) dx`, a lo largo de la pasarela, sobre el terreno natural (revisión del 2026-11-23, cuarta y quinta: se cobra el hueco real; con el tablero inclinado, su cota cambia con x, decisión del usuario, 2026-11-25)

`trabajo_desmantelar = fraccion_trabajo_desmantelar_pasarela × (L_pasarela × horas_pasarela_m + A_pilares × horas_pilares_m2)`, para desmantelar una pasarela terminada (regla 11; decisión del usuario, 2026-11-26). No gasta madera: la devuelve entera.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| área | float | ≥ 0 | m² | calculado | Superficie del camino sin contar las pasarelas |
| horas_camino_m2[tipo] | float | 0,1–4 | h/m² | data/ | Trabajo de superficie por tipo |
| n_plantas | int | ≥ 0 | — | calculado | Plantas en la superficie del camino que no están ya en la huella de su terraformación |
| horas_retirar_planta | float | 0,1–8 | h | data/ | De `mundo/terraformacion` (el mismo parámetro) |
| trabajo_terraformacion | float | ≥ 0 | h | calculado | F3 de `mundo/terraformacion` para los encargos del camino, accesos de las pasarelas incluidos |
| L_pasarela | float | ≥ 0 (sin máximo; decisión del usuario, 2026-11-25) | m | calculado | Longitud de cada pasarela |
| A_pilares | float | ≥ 0 | m² | calculado | Superficie de pilares: altura real del tablero sobre el terreno natural de debajo (≥ 0 porque el tablero no corta el terreno, regla 9) |
| cota_tablero(x), terreno(x) | float | — | m | calculado | Cota del tablero (una rampa recta entre las cotas de sus extremos, cada una la altura elegida por el jugador, de 0 a `altura_pilar_max_m`, más su terreno; regla 9) y del terreno bajo cada punto de la pasarela |
| horas_pasarela_m | float | 1–20 | h/m | data/ | Trabajo del tablero por metro |
| horas_pilares_m2 | float | 0,2–10 | h/m² | data/ | Trabajo de pilares por metro de pasarela y metro de altura |
| madera_tablero_m3_por_m | float | 0,05–1 | m³/m | data/ | Madera del tablero por metro |
| madera_pilares_m3_por_m2 | float | 0,01–0,5 | m³/m² | data/ | Madera de pilares por metro de pasarela y metro de altura |
| fraccion_trabajo_desmantelar_pasarela | float | 0,1–1 (provisional) | — | data/ | Parte del trabajo de tablero y pilares que cuesta desmantelar una pasarela terminada |

**Rango de salida:** ≥ 0 horas de trabajo de un colono y ≥ 0 m³ de madera. En el MVP la pasarela cuesta lo mismo con cualquier ancho. Los muros que encargue el camino gastan su material según `mundo/terraformacion` (F5).
**Ejemplo:** 100 m de camino de tierra de 2 m de ancho, sin plantas, con 0,5 h/m², son 100 h. Una pasarela de 10 m a 1 m de altura en sus dos extremos sobre un cauce seco de fondo llano, a la cota de sus orillas (A_pilares = 10 m²) suma 10 × 4 + 10 × 1 = 50 h y 10 × 0,15 + 10 × 0,05 = 2,0 m³ de madera, más la terraformación de sus accesos. A 3 m de altura serían 70 h y 3,0 m³. Sobre un barranco de 12 m de luz cuyo fondo queda de media 6 m por debajo de los extremos, a 0,5 m de altura en los dos (A_pilares = 12 × 6,5 = 78 m²): 12 × 4 + 78 × 1 = 126 h y 12 × 0,15 + 78 × 0,05 = 5,7 m³ (construible si ningún pilar pasa de `altura_pilar_max_m`, regla 9). Una pasarela larga no tiene más límite que este coste y la altura de sus pilares: 40 m a 1 m sobre llano son 200 h y 8,0 m³. Desmantelar la pasarela de 10 m a 1 m, con `fraccion_trabajo_desmantelar_pasarela` 0,5, cuesta 0,5 × 50 = 25 h y devuelve 2,0 m³ de madera.

## Casos límite

- **Si un camino nuevo cruza otro a distinta altura:** el nodo de unión toma la altura del camino existente y la rasante del nuevo se recalcula (regla 1). Si así se pasa de su pendiente máxima, no se puede cruzar a nivel: el tramo no es construible y no se crea el nodo. Los cruces a distinto nivel quedan fuera del MVP.
- **Si una curva se dibuja más cerrada que su radio mínimo:** la herramienta la abre hasta `radio_curva_min_m` y lo muestra.
- **Si un camino cruza un cauce o un barranco (regla 9):** el jugador elige pasarela, terraplén de rasante fija o seguir el terreno (sin vados: regla 9). No hay aviso de dique: si el relleno retiene agua o el agua pasa por encima, el jugador lo ve cuando pasa, y ese paso es intransitable mientras dure (regla 8).
- **Si un camino que sigue el terreno cruza un lecho con orillas más empinadas que `pendiente_max_grados`:** esa parte no es construible, como en cualquier ladera; el jugador usa una pasarela o un terraplén (reglas 3 y 9).
- **Si una pasarela se construye suelta:** sus extremos quedan como nodos; los caminos que se unen después toman su altura y hacen de accesos (regla 9).
- **Si una pasarela cruza un barranco hondo:** sus pilares se cobran por la altura real hasta el fondo (F5); si algún pilar pasaría de `altura_pilar_max_m`, no es construible (regla 9). Si el terreno entre los extremos sube por encima del tablero, tampoco: el tablero no corta el terreno. Si solo se acerca, es construible, y bajo el tablero queda una pared donde no hay `altura_libre_min_m` (regla 9).
- **Si un colono camina por el lecho bajo una pasarela:** pasa por debajo si la altura libre llega a `altura_libre_min_m`; si no, el tablero es una pared para él (regla 9).
- **Si una obra deja a colonos en una isla:** no se les rescata; se avisa una vez por isla, con la vista en la obra (regla 8).
- **Si el agua aísla una zona con colonos:** si lo hace cortando un tramo (una pasarela Cortada o un camino con algún sitio intransitable por el agua), se avisa el corte del tramo y en el mundo solo se ve su señal de Cortado; si no hay ningún tramo cortado por el agua en su borde, se da el aviso de isla con la vista en el sitio intransitable por el agua más cercano, una vez por estación; una isla del agua que comparte algún sitio con otra ya avisada esa estación no se avisa (regla 8).
- **Si una isla aparece sin obra ni cambio del agua en su paso** (un cambio de destino, la primera evaluación de la partida): con algún sitio de su borde intransitable por el agua o de una pasarela Cortada, se avisa como isla del agua; si además tiene algún tramo cortado por el agua en su borde (la isla que creó un corte y que aparece más tarde, mientras el tramo sigue cortado), su aviso es crítico, lleva la vista al tramo cortado de menor identificador y en el mundo solo se ve la señal de Cortado, sin contorno ni iconos «atrapado» (decisiones del usuario, 2026-11-26). Sin agua en su borde, se avisa una vez mientras exista, con la vista en la propia isla (regla 8).
- **Si un colono se queda sin ninguna salida y su destino está fuera:** primero se intenta el rescate; ese sitio solo no es una isla (regla 8).
- **Si un pilar de una pasarela pasa de `altura_pilar_max_m` o su tablero de la pendiente máxima del camino de tierra:** no es construible, y el plano lo avisa. Con límite de pendiente del jugador, la herramienta ajusta la cota del segundo extremo (F3).
- **Si una pasarela es muy larga:** no hay largo máximo (decisión del usuario, 2026-11-25). Cuesta más (F5). Un cruce en oblicuo es solo más largo.
- **Si el jugador quiere una pasarela en llano, lejos de cualquier cauce:** puede; los limitan solo sus reglas físicas y el coste (regla 9; decisión del usuario, 2026-11-25, que deja sin efecto C-D4 del 2026-11-23).
- **Si una unión cae sobre el tablero de una pasarela:** no es construible (regla 9).
- **Si el ancho pedido está fuera de rango:** la herramienta no deja salir de `ancho_min_m`–`ancho_max_m`.
- **Si solo parte de un tramo "siguiendo el terreno" es demasiado empinada:** solo esa parte se marca como no construible, y el plano no se puede confirmar hasta corregirla. El jugador puede pasarla a rasante fija o cambiar el trazado.
- **Si un camino ancho en "seguir el terreno" cruza una ladera:** con `ajuste_terreno_max_m` = 0,5, uno de 4 m solo es construible en pendientes laterales de hasta unos 14°; uno de 1,5 m, hasta unos 33,7° (regla 3).
- **Si un tramo se solapa con otro sin compartir nodos:** no es construible, y el plano lo avisa.
- **Si el límite que fija el jugador es mayor que el máximo del tipo:** se usa el del tipo. Si es menor, se usa el del jugador.
- **Si una terraformación ajena borra parte de un tramo:** el tramo se parte y se avisa a la colonia del camino partido. Los nodos sueltos siguen ahí y se pueden reunir; su marca solo se ve con la herramienta de caminos abierta (regla 12).
- **Si se desmantela un camino con rasante fija:** los cortes y rellenos que hizo terraformación se quedan, porque son permanentes. Solo desaparece la superficie.
- **Si se desmantela una pasarela terminada:** está Desmantelando y se sigue cruzando, con su marca de obra, hasta que termina el desmantelamiento; entonces desaparece de una vez y su madera nace entera fuera de las celdas bajo su tablero (regla 11; decisiones del usuario, 2026-11-26).
- **Si se edita un tramo que está en obra:** se pide confirmación; su encargo se cancela y se planifica lo nuevo. Lo ya hecho se queda.
- **Si un colono está cruzando una pasarela cuando se corta:** termina de cruzar con el factor de agua que tenía al entrar, por cualquiera de los dos extremos, y no se le rescata. Nadie empieza a cruzar un paso cortado (regla 8).
- **Si el agua oscila alrededor del umbral de una pasarela o de un sitio:** la histéresis (`histeresis_agua_m`) evita que el tramo cambie de estado a cada subida y bajada.
- **Si se traza una pasarela con el agua por encima de su umbral:** es construible y se puede confirmar; el plano solo muestra la profundidad actual como dato, sin aviso (regla 9; decisión B del usuario, 2026-11-25). Al ejecutarse, mientras haya agua donde hay que trabajar, la obra espera bajo agua con su marca de obra parada, y sigue cuando baja (regla 6). Si el agua sube justo después de terminar, pasa a Cortado y entonces se avisa del Cortado (regla 16).
- **Si se traza una pasarela con el río crecido y agua en un extremo:** es construible y se puede confirmar, se tenga el agua que se tenga. La pasarela no empieza mientras algún extremo esté bajo agua, y empieza sola cuando baja (reglas 6 y 9; principio del usuario, 2026-11-25).
- **Si un extremo de pasarela cae dentro de una forma del mapa estático del agua** (el cauce, una rambla, un meandro o la depresión de la charca inicial; por ejemplo, en la unión de la charca con el cauce): es construible si cumple las reglas físicas de la pasarela; no hay orilla seca. Si ahí hay agua, la obra espera bajo agua, y si el agua no baja nunca de la lámina de espera, no empieza nunca: es la física y el jugador lo ve (reglas 6 y 9; decisión del usuario, 2026-11-25).
- **Barro y lluvia:** la lluvia la da `mundo/clima` (borrador), con sus tormentas, a través de la lámina que aplica `agua/hidrologia`. Fuera de las tormentas casi nunca se supera `exceso_barro_mm`, así que el barro aparece sobre todo en los días de tormenta y donde hay lámina de agua sobre el terreno (cambio en modo admin, 2026-11-26: sustituye a la «lluvia media fija de `data/` sin clima»).
- **Si un camino va sobre grava o arena:** casi nunca se embarra, porque esos sustratos infiltran mucho aun con el factor del camino.
- **Si un camino está bajo agua visible:** ahí no crece el uso ni se forma sendero (regla 7).
- **Si el agua cubre un camino que no es pasarela:** sus sitios con agua por encima de `profundidad_vadeable_max_m` son intransitables mientras dure (F1); el tramo no cambia de estado, pero está cortado por el agua para los avisos y lleva la señal de Cortado (regla 8). Por debajo de ese umbral se cruza a pie, más despacio (`factor_vado`, F1). Buscar otra ruta es cosa de la arquitectura de rutas.
- **Si el sitio de un colono se vuelve intransitable:** se aplica el rescate de la regla 8.
- **Si una obra rellena o rebaja bajo una pasarela:** con "respetar caminos", no puede: el terreno bajo el tablero es parte de la franja (regla 12). Sin esa opción, la pasarela sigue mientras el terreno no pase por encima del tablero y no se rebaje la celda de ningún pilar; si pasa una de las dos cosas, se borra entera, avisado en el plano de la obra (regla 9), y su madera nace como montón: recuperada si estaba terminada; si estaba en obra, la que había en la obra, sin contar como entrada (regla 12).
- **Si se traza una pasarela sobre un camino:** es construible si le deja al menos `altura_libre_min_m` y el vano sobre él no pasa de `separacion_pilares_m`; la herramienta pone los pilares a los lados del camino, nunca encima, y el camino sigue transitable (regla 9). Si se traza sobre un edificio o un acopio, no es construible, a ninguna altura (decisión del usuario, 2026-11-25).
- **Si se traza un camino bajo una pasarela:** no es construible donde el tablero le deja menos de `altura_libre_min_m` ni donde cruza la celda de un pilar (regla 9).
- **Si se deja un acopio sobre un camino o fuera de él:** sus celdas no se pueden recorrer mientras esté; un camino debajo sigue y no cambia de estado. Si así se aísla una zona con colonos, es una isla como cualquier otra (regla 8; decisión del usuario, 2026-11-25).
- **Si una obra de camino pisa un almacenamiento, o se deja una pila sobre un camino:** la obra es construible y vacía antes las celdas pisadas con su tramo de vaciado; la pila no corta el paso y el camino debajo no cambia (regla 8; decisión del usuario, 2026-11-27).
- **Si una obra ajena deja sin apoyo el talud del encargo de un camino:** ese tramo pasa a Bloqueado hasta que vuelva a ser construible o se cancele (regla 12).
- [PREGUNTA] **Si los colonos cruzan campos de cultivo:** ¿el desgaste se aplica igual o los campos lo impiden? Se decide con `produccion/zonas`.

## Dependencias

**Caminos depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (borrador) | Fuerte | Terreno, sustrato, trazado del cauce y de las ramblas; mapa estático del agua; orillas con acceso. La garantía de cruce ya no usa `ancho_cauce_m` ni `ancho_rambla_max_m` (regla 9; decisión del usuario, 2026-11-25) | — |
| mundo/terraformacion (aprobada) | Fuerte | Un encargo por tramo y grupo del camino; muros; bordes duros ("respetar caminos"); partes de tramo borradas; celdas ocupadas por acopios (regla 8); `horas_retirar_planta` | — |
| agua/hidrologia (aprobada) | Fuerte | Profundidad y cota del agua; exceso de agua del día (F2). Hidrología no tiene estado «inundado» del tablero de una pasarela: publica solo la cota del agua, y el estado del tablero es el Cortado de caminos (regla 9; decisión W6 del usuario, 2026-11-25). Caminos ya no lee el nivel de crecida ordinaria por celda (F6): solo lo usaba para el aviso de crecida, retirado con el criterio del usuario del 2026-11-25. Hidrología lo sigue necesitando para su contrato con generación (rellano del punto de inicio) | — |
| construccion/obras | Fuerte | Ejecuta los tramos | Modo de validación: aplica directamente (ciclo 7 del mapa de sistemas) |
| ecologia/vegetacion (borrador) | Débil | Densidad de vegetación; plantas retiradas; efecto del sendero sobre las plantas | Hasta su implementación: densidad 0, leña por planta en `data/` y sin efecto del sendero |
| produccion/recursos-y-materiales (borrador) | Débil | ID `madera` (m³ de volumen real) y existencias, para la madera de las pasarelas; entrada «recuperado» (su regla 6d), dónde nace y celda libre (su regla 9), para la madera de una pasarela borrada o desmantelada (la de una pasarela en obra borrada pasa a montón sin contar como entrada; regla 12); los montones sueltos no cortan el paso (su regla 9) | — |
| logistica/almacenamiento (borrador) | Débil | La pila de un almacenamiento no corta el paso (su pregunta 2; regla 8); una obra de camino que pisa un almacenamiento es construible, con su tramo de vaciado (su regla 14; regla 8) | Hasta su implementación, sin almacenamientos que pisar |
| mundo/clima (borrador) | Débil | Lluvia y tormentas, que llegan como lámina de agua a través de hidrología (barro, Casos límite) | — |
| interfaz/avisos | Fuerte para islas y destinos; débil para el resto | Avisos de tramo cortado, camino partido, tramo bloqueado, rescates fallidos, islas y destinos inalcanzables; marcas de isla, "atrapado" y destino inalcanzable en el mundo | Cortado, partido y bloqueado tienen su señal en el mundo (la del Cortado, el hueco del partido y la marca de obra del bloqueado) y bastan sin aviso. Islas y destinos inalcanzables no tienen señal sin `interfaz/avisos`: no se implementan hasta que tenga especificación (principio transversal; octava revisión) |
| interfaz/ciclo-de-luz (borrador) | Débil | Garantía de noche (su regla 10): la señal de Cortado, que es crítica, sin sombreado, sin niebla ni procesado de pantalla y siempre encima; las marcas de obra de caminos («en cola», «confirmado, sin empezar», obra parada, Bloqueado, «desmantelando»), sin sombreado y con oclusión (propagación de luz-rev, 2026-11-26) | — |
| partida/tiempo (aprobada) | Fuerte | Cambio de día, que dispara el uso, el decaimiento, el sendero, el barro y el reintento diario del rescate como pasos diarios internos, después de hidrología (regla 12 de tiempo, fase 3); el rescate por paso, último proceso de la fase 2 | — |

**Dependen de caminos:** logistica/transporte, colonos/trabajo y colonos/necesidades (al desplazarse), produccion/zonas, construccion/obras, agua/hidrologia (`factor_infiltracion_camino`), mundo/terraformacion ("respetar caminos"), interfaz/herramientas-de-trazado (base), interfaz/capas-de-informacion y la arquitectura de rutas. Hidrología, terraformación y herramientas de trazado ya la nombran; los demás tendrán que hacerlo cuando tengan especificación.

## Parámetros (van a data/)

Valores propuestos; se revisan con las especificaciones de colonos y transporte.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `velocidad_base_m_s` (provisional) | 1,2 | 0,5–2 | Las distancias no importan | Todo queda lejos | F1 |
| `factor_superficie_camino` (sendero / tierra) | 1,10 / 1,25 | 1–1,8 | Construir caminos es obligatorio | Los caminos no merecen la pena | F1 (B: logistics, "Tipos de camino") |
| `factor_superficie_sustrato` (grava / arena / limo / arcilla / roca) | 0,9 / 0,7 / 0,9 / 0,85 / 0,8 | 0,3–1 | — | El campo a través es impracticable | F1 |
| `pendiente_max_transitable_grados` | 30 | 20–45 | Se suben acantilados | Las laderas son muros | F1, regla 8 |
| `exceso_barro_mm` | 2 | 0,5–20 | Nunca hay barro | Barro casi siempre | F1, hidrología F2 |
| `dias_secado_barro` (días de juego, sin escalar) | 2 | 1–10 | El barro dura semanas | El barro no se nota | F1 |
| `factor_barro` | 0,6 | 0,2–1 | La lluvia no se nota | La lluvia paraliza la colonia | F1 |
| `profundidad_vadeable_max_m` | 0,5 | 0,2–1 | Se cruza cualquier río | El arroyo es una barrera | Reglas 8 y 9 |
| `factor_vado` (factor de vadear: cruzar a pie agua somera, por debajo de `profundidad_vadeable_max_m`; ya no hay vados, el nombre se conserva) | 0,4 | 0,1–0,8 | Vadear es gratis | — | F1 |
| `histeresis_agua_m` | 0,05 | 0,01–0,1; menor que `profundidad_vadeable_max_m` | Pasos cortados mucho tiempo | Los tramos parpadean | Regla 9, estados |
| `freno_veg_max` | 0,3 | 0–0,5 | El matorral es un muro | La vegetación no se nota | F1 |
| `pendiente_max_grados` (tierra) | 15 (se mantiene: decisión del usuario, 2026-11-25) | 5–30; ≤ `pendiente_max_transitable_grados` | Caminos irreales | Casi nada es construible | F2; también el tablero de una pasarela (regla 9) |
| `radio_curva_min_m` (tierra) | 3 (antes 5; revisado el 2026-11-25 para el MVP a pie: abajo) | 1–50; > `ancho_max_m` / 2 | Curvas imposibles en ladera | Zigzags irreales | Reglas 2 y 13 |
| `separacion_nodos_min_m` | 2 | 0,5–10 | Trazados toscos | Pendientes absurdas en tramos mínimos | Reglas 1 y 3, F2 |
| `longitud_suavizado_m` | 8 | 2–30 | El camino se separa del relieve | Camino abollado | Regla 3, F2 |
| `ajuste_terreno_max_m` | 0,5 | 0–2 | Terraformación escondida | Seguir el terreno no sirve en ladera | Regla 3 |
| `union_angulo_min_grados` | 30 (20 con ancho de las dos ramas ≤ 3 m) | 15–60 | Uniones casi paralelas con núcleos enormes | Nada se une en ángulos agudos | Regla 1 (límites de las uniones) |
| `union_ramas_max` | 5 | 3–7 | Uniones que se leen como plaza | Solo T y X | Regla 1 |
| `union_distancia_min_m` | `Rnuc_a + Rnuc_b` (≈ 10 m con 4 m; 8 m con 1,5 m) | calculado; mínimo `separacion_nodos_min_m` | Muchas uniones compuestas | Plataformas solapadas | Regla 1 (uniones cercanas) |
| `union_radio_esquina_m` / `union_tangente_max_m` | 2 / 3 | 1–`radio_curva_min_m` / 1–6 | Núcleos largos en esquinas agudas | Esquinas con aristas | Regla 1 |
| `union_rampa_m` | 8 | 2–20 | Rasante con saltos | Rampas largas que se separan del relieve | Regla 1 (plataforma en ladera) |
| `ancho_min_m` / `ancho_max_m` (tierra) | 1,5 / 4 | 0,5–6; el primero ≤ el segundo | — | — | Regla 13 |
| `horas_camino_m2` (tierra) | 0,5 | 0,1–4 | Nadie construye caminos | Caminos gratis | F5 |
| `altura_pilar_max_m` (sustituye a `altura_pasarela_min_m` y `altura_pasarela_max_m`; decisión del usuario, 2026-11-25, dudosa D1) | 8 | 3–15 | Pilares de madera más altos que un tronco de una pieza; la pasarela hace de puente | Muchos barrancos y cauces hondos no se cruzan con pasarela | Regla 9 (altura de los pilares y de los extremos), F5 |
| `material_muro_camino` | madera | madera / piedra (de `mundo/terraformacion`) | — | — | Regla 4 |
| `altura_libre_min_m` | 2 (decisión del usuario, 2026-11-25: para que pasen personas) | 1,5–3 | Casi nunca se pasa bajo una pasarela ni una pasarela sobre un camino | Se pasa agachado bajo cualquier tablero | Regla 9 (bajo el tablero; pasarela sobre un camino) |
| `radio_rescate_max_m` | 20 | 5–100 | Rescates que llevan lejos | Colonos que se quedan atrapados | Regla 8 |
| `separacion_pilares_m` (vano máximo de un tablero de madera) | 3 | 1–10 | Tableros con vanos irreales | Bosque de pilares; los caminos anchos no caben bajo un vano | Regla 9 (posición de los pilares; vano sobre un camino) |
| `madera_tablero_m3_por_m` | 0,15 | 0,05–1 | Pasarelas carísimas | — | F5 |
| `madera_pilares_m3_por_m2` | 0,05 | 0,01–0,5 | Solo pasarelas bajas | La altura sale gratis | F5 |
| `horas_pasarela_m` | 4 | 1–20 | — | — | F5 |
| `horas_pilares_m2` | 1 | 0,2–10 | Solo pasarelas bajas | La altura sale gratis | F5 |
| `fraccion_trabajo_desmantelar_pasarela` (provisional, pendiente de fijar en `data/`; decisión del usuario, 2026-11-26) | 0,5 | 0,1–1 | Desmantelar cuesta tanto como construir; nadie recupera madera | Recuperar la madera sale casi gratis | F5, regla 11 |
| `factor_infiltracion_camino` (sendero / tierra) | 0,7 / 0,5 | 0–1 | Los caminos no afectan al agua | Escorrentía exagerada | Regla 10, hidrología F2 |
| `decaimiento_uso_dia` (por día de juego, sin escalar) | 0,05 | 0,01–0,5 | Senderos efímeros | Senderos eternos | F4 |
| `umbral_sendero` / `umbral_borrado_sendero` | 100 / 40 | 10–1000; el segundo menor | No salen senderos | Senderos por todas partes | F4 |

**Radio mínimo del camino de tierra** (decisión del usuario, 2026-11-25: el radio mínimo se mantiene por tipo y se revisa el valor a pie). Pasa de 5 a 3 m. En el MVP solo se va a pie, y una persona no tiene radio de giro: el único límite físico es la geometría del propio camino, que el borde interior de la curva no se cruce consigo mismo (regla 13: más de `ancho_max_m` / 2 = 2 m). Con 3 m, el borde interior de un camino de 4 m conserva 1 m de radio y no acaba en punta, y los zigzags de una ladera entre terrazas caben en menos sitio. Cuando lleguen los carros, sus tipos de camino tendrán su propio radio (regla 15).

**Parámetros retirados el 2026-11-25** (decisiones del usuario sobre las reglas que no son física): `profundidad_hondonada_min_m` (vado y pasarela en cualquier sitio), `luz_pasarela_max_m` (sin largo máximo de la pasarela), `longitud_vado_max_m` (sin largo máximo del vado) y `altura_pasarela_min_m` / `altura_pasarela_max_m` (sin holgura mínima; los sustituye `altura_pilar_max_m`). Con ellos se van sus condiciones de la validación de datos: la garantía de cruce frente a `luz_pasarela_max_m` y `histeresis_agua_m` < `altura_pasarela_min_m`.

## Requisitos visuales y sonoros

- **Sendero:** desgaste del terreno de debajo, con algunas piedras en los bordes (elección del usuario, 2026-11-21). Solo se pinta donde el sitio está en estado sendero, y se desvanece de forma gradual: su intensidad es `(uso − umbral_borrado_sendero) / (umbral_sendero − umbral_borrado_sendero)`, entre 0 y 1 (revisión del 2026-11-23, tercera). Bajo un camino o una pasarela no se pinta. Las piedras son solo vista: salen de la semilla y del sitio, no se guardan.
- **Camino de tierra:**
  - bordes irregulares, con variación natural y textura de la propia tierra (B: logistics, característica 6); la irregularidad es solo de la vista: el ancho del camino es el del dato;
  - "Los caminos no deberían parecer bandas geométricas artificiales" (lo juzga el usuario en captura);
  - cuando se embarra, se nota.
- **Continuidad:** las uniones, los cruces y los tramos curvos se ven sin huecos, solapes ni saltos. Los bordes se funden con la vegetación y el suelo de alrededor (B: logistics, característica 7). El camino nunca se ve flotando ni enterrado: sus bordes apoyan en el terreno o en un talud.
- **Obra:** se ve avanzar tramo a tramo. Un tramo confirmado sin empezar se ve con la marca "en cola" mientras su orden espera y "confirmado, sin empezar" hasta que la obra empieza (`interfaz/herramientas-de-trazado`, regla 8). Una obra parada (también bajo agua, regla 6) y un tramo bloqueado llevan la marca de `mundo/terraformacion`, regla 15. Son marcas de obra: se ven mientras la obra existe, también con la herramienta cerrada y aunque aún no haya empezado (decisión C del usuario, 2026-11-25), y desaparecen cuando la obra termina o se cancela. Una pasarela que se desmantela (regla 11) lleva la marca de obra **«desmantelando»**, con icono y texto, que se distingue sin color de «en cola», «confirmado, sin empezar», obra parada y Bloqueado; la pasarela se sigue dibujando debajo como construida, porque se sigue recorriendo. Se ve mientras dura el desmantelamiento, también con la herramienta cerrada, y desaparece con la pasarela cuando termina (decisión del usuario, 2026-11-26). La dibuja `interfaz/herramientas-de-trazado` y la forma concreta la propone el art-director. Como todas las marcas de obra, se dibujan sin sombreado: la luz y el tono del ciclo de luz no les afectan, ni la niebla ni el procesado de pantalla (`interfaz/ciclo-de-luz`, regla 10). No son marcas de estado crítico: el terreno, la vegetación y los edificios las pueden tapar. Sin obra queda el terreno natural, con lo ocurrido a la vista (cortes, rellenos, capas), sin ninguna marca de "aquí hubo obra" (criterio del usuario, 2026-11-25).
- **Pasarela:** tablero y pilares de madera, visibles sobre el agua, con los pilares exactamente donde los pone la regla 9; la altura de los pilares se lee. **Camino con agua somera:** se ven los colonos cruzando con el agua por las piernas.
- **Estados críticos en el mundo (principio transversal):** un tramo Cortado lleva una señal propia (una barrera o un hito), visible también de lejos y sin depender del color ni del nivel del agua, porque dentro de la histéresis el agua no basta para leerlo (revisión del 2026-11-23, tercera); la señal se mantiene: es aviso del estado actual (decisión A del usuario, 2026-11-25). Como es una señal de estado crítico, se dibuja sin sombreado (la luz y el tono del ciclo de luz no le afectan, ni la niebla ni el procesado de pantalla) y siempre encima: el terreno, la vegetación y los edificios no la tapan, así que se lee igual de día, de noche y con la luz fija (`interfaz/ciclo-de-luz`, regla 10; propagación de luz-rev, 2026-11-26). Ninguna marca de caminos, de estado crítico o de obra, la tapan el agua, la lluvia ni las nubes de clima; las críticas van encima de las demás, y la parte tapada de una marca crítica se dibuja con un trazo distinto (ciclo de luz, regla 10, 9a; decisión del usuario, 2026-11-26); un camino partido se lee por el hueco que deja en el mundo, sin marca propia; los nodos sueltos solo se marcan con la herramienta de caminos abierta (regla 12; criterio del usuario, 2026-11-25); un tramo no construible del plano se marca con forma o rayado, no solo con color. Un tramo de camino con algún sitio intransitable por el agua lleva la misma señal de Cortado mientras lo esté (está cortado por el agua, regla 8; `interfaz/avisos`, `camino_cortado`). Las marcas de colonos atrapados y de destino inalcanzable son avisos del estado actual, no marcas de obra, y se quedan mientras dure ese estado. La isla del agua con algún tramo cortado por el agua en su borde, la que crea el corte y la que aparece más tarde por un cambio de destino, no lleva contorno ni iconos «atrapado»: solo la señal de Cortado (regla 8; decisiones del usuario, 2026-11-26).
- **Lo que necesita la vista:** nodos (y cuáles son sueltos), tramos (forma, ancho, tipo, rasante y estado, con el progreso de la obra), pasarelas (altura), el uso de cada sitio, el barro y el agua visible.
- **Coste de render de una red grande:** → ADR (B: logistics, característica 10).
- **Sonido:** pasos que cambian según la superficie (tierra, grava, barro o agua). Lo especifica el sound-designer.

## Requisitos de interfaz

- **Herramienta de caminos** (`interfaz/herramientas-de-trazado`, reglas 10–16):
  - modos en planta: recto, libre y curva (la curva, tangente con clic final, o de tres puntos con una tecla);
  - modos en alzado: seguir el terreno o rasante fija, con la altura escrita a mano en un nodo;
  - límite de pendiente configurable;
  - tipo y ancho (en el MVP, solo camino de tierra);
  - pasarela en un tramo, en cualquier sitio, y la altura de cada extremo de la pasarela (el tablero puede ir inclinado; regla 9);
  - construir una pasarela suelta, para unir caminos a ella después (regla 9; elección del usuario, 2026-11-23);
  - el material de los muros automáticos (regla 4);
  - convertir un sendero en camino.
- **Mientras se dibuja:** el resumen del plano de `interfaz/herramientas-de-trazado` (regla 5): trabajo, madera y material de los muros con lo que hay, balance de tierra, plantas que se retirarán, y cada problema y aviso con la clase de su regla 3. Además:
  - pendiente de cada tramo;
  - ajustes automáticos (radio, límite, altura de unión, desvío a un nodo), con el valor original;
  - cortes y rellenos previstos;
  - pasarelas, con la profundidad actual del agua, la altura del tablero sobre el terreno de sus extremos y el coste de los accesos; sin márgenes, niveles de crecida ni avisos predictivos (regla 9);
  - el aviso "intransitable ahora" de un camino que pasa por agua profunda (regla 9).
- **Edición:** mover, añadir y borrar nodos, dividir un camino, borrar segmentos, reunir nodos sueltos y cambiar tipo o ancho (B: logistics, característica 8). Confirmación al editar un tramo en obra.
- **Consulta de un tramo:** tipo, ancho, pendiente, estado y su motivo (por ejemplo, "cortado: agua 0,7 m sobre el tablero"). Al pasar el cursor o al seleccionarlo.
- **Consulta de un sitio:** velocidad relativa (`v / v_base`) en cada sentido, con el desglose de los factores en texto ("×0,6 barro, ×0,7 pendiente 10 %"), el motivo si es intransitable y el uso como fracción de `umbral_sendero`.
- **Avisos:** tramo cortado, camino partido por una terraformación, tramo bloqueado, rescates fallidos, islas y destinos inalcanzables (regla 16). En el mundo, la marca de destino inalcanzable se lee «nadie llega» (`interfaz/herramientas-de-trazado`).
- **Requisito del usuario:** la herramienta tiene que ser muy versátil y resolver la mayoría de situaciones.

📌 Interfaz: la herramienta está especificada en `docs/10-sistemas/interfaz/herramientas-de-trazado/`. La consulta de un sitio es la acción "consultar un sitio" de esa especificación (regla 16).

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| mundo/generacion-del-mapa | Sustrato, mapa estático del agua; orillas con acceso (reglas 2 y 4); toda la tierra natural transitable (F4, V7) | Reglas 8 y 9 |
| mundo/terraformacion | Encargos; F3 (trabajo), F4 y F5 (taludes y muros); regla 3 (orden mínimo); regla 5 (acopios); regla 8 (huella, escalones en obra); regla 11 (caminos; el río como orografía); regla 12 (cancelación y cierre); regla 14 (bajo agua, `histeresis_bajo_agua_m`); regla 15 (obra parada); `horas_retirar_planta` | Reglas 3, 4, 6, 9, 11 y 12; F5 |
| agua/hidrologia | F2 (infiltración y exceso de agua), profundidad del agua, `profundidad_visible_min_m` | Reglas 7, 8, 9 y 10; F1 |
| interfaz/herramientas-de-trazado | Plano y estados (reglas 1, 6 y 8), resumen (regla 5), clases (regla 3), trazar y editar (reglas 11 y 15) | Reglas 1, 5, 11 y 12; Requisitos de interfaz |
| construccion/obras (`construccion/obras/especificacion.md`, borrador) | Ejecución y orden de los tramos | Regla 6 |
| ecologia/vegetacion (sin especificación) | Densidad; producto de las plantas retiradas; efecto del sendero | Reglas 6 y 7; F1 |
| produccion/recursos-y-materiales (borrador) | ID `madera` y unidad (reglas 3 y 12); existencias y reservas (reglas 7 y 8, F3); entrada «recuperado» (regla 6d); dónde nace lo nuevo y montones sueltos que no cortan el paso (regla 9) | Reglas 8, 9 y 12; F5 |
| interfaz/ciclo-de-luz (borrador) | Regla 10 (marcas sin sombreado, sin niebla ni procesado de pantalla; las críticas, siempre encima) | Requisitos visuales (obra; estados críticos) |

## Pendiente de arquitectura (→ ADR)

- **Rutas** con cientos de colonos (D2):
  - algoritmo y cómo usa el coste de desplazamiento de cada paso;
  - vecindad de la rejilla (4 u 8 vecinos, o más) y su sesgo;
  - coste distinto en cada sentido;
  - pasos intransitables;
  - campo a través además de la red;
  - invalidación de rutas: cambios que obligan a replanificar (intransitable, cortado, partido, obra, acopio) y cambios que solo cuentan en la siguiente planificación (barro, sendero, vegetación);
  - contrato de "no hay ruta": detectar islas y destinos inalcanzables sin explorar todo el mapa (componentes conexas, caché negativa), y qué hace el colono entonces (revisión del 2026-11-23, cuarta);
  - coste de recalcular las zonas por evento en un mapa de 8 km (unir es barato; partir la tierra firme puede recorrer casi todo el mapa): conectividad incremental o por sectores y su presupuesto por paso (octava revisión);
  - geometría del paso: de qué sitio se leen los factores, pendiente en diagonal con su distancia real, muro como arista y diagonal por una esquina de muro;
  - dos superficies en las celdas bajo un tablero (regla 9), y el cruce de una pasarela como paso especial entre sus extremos.
- **Representación de la red:** nodos, tramos y curvas (tipo de curva y muestreo).
- **Pilares junto a un camino** (regla 9): cómo se busca, con la rejilla de celdas, el punto del eje más cercano a la franja de un camino cuya celda no es del camino, y su tolerancia.
- **Malla del camino:**
  - generación y actualización localizada tras una edición o una terraformación, igual a regenerarla desde cero;
  - uniones T y X y costuras entre trozos;
  - relación con el terreno (malla superpuesta, deformación o calco);
  - fundido de bordes;
  - LOD.

  Depende del spike R-06 (B: logistics, característica 10).
- **Desgaste:**
  - registro del uso de cada sitio a escala del mapa, denso o disperso (decaimiento perezoso);
  - resolución frente al ancho de un sendero;
  - cómo se pinta;
  - piedras de los bordes, deterministas con semilla.
- **Determinismo:** orden de aplicación de comandos, y `exp` de Tobler igual en todos los equipos (por ejemplo, tabla por pendiente).
- **Guardado** de la red, el uso, el barro, el estado de agua de cada sitio, la espera bajo agua de cada obra de camino (por su histéresis), los estados, los avisos ya dados (islas, destinos, Cortado por estación y los sitios de las islas del agua avisadas en la estación) y los colonos que están cruzando un paso cortado.

## Preguntas abiertas

- **Reloj de `decaimiento_uso_dia` y de `dias_secado_barro`** (F4 y barro; `partida/tiempo`, regla 4): cerrada por decisión del usuario (2026-11-25): la franja de barro de `agua/hidrologia` (su pregunta 3) se cuenta en días de juego, y caminos hace lo mismo: los dos parámetros van por día de juego, sin `factor_calendario`. Aplicado en F4 (reloj), en el barro de un sitio, en Parámetros y en CA-24 y CA-34 (y la nota de los días en `pruebas.md`). Ya no es pregunta abierta.
- [PREGUNTA] Desgaste sobre campos de cultivo (Casos límite): se decide con `produccion/zonas`. **Aplazada por el usuario (2026-11-22)** a la especificación de zonas; no bloquea la aprobación de caminos.
- **Resuelta (usuario, 2026-11-29): límites de las uniones (regla 1).** Enfoque C (híbrido: forma de polígono en la simulación, campo de distancias para pintar) con los límites provisionales de `prototypes/geometria-uniones/README.md` como valores iniciales de `data/`; dos uniones a menos de la distancia mínima se fusionan en una unión compuesta (U2); la plataforma de una unión en ladera sigue la pendiente (U1). Aspecto aprobado por el usuario (K8, 2026-11-29: PROCEED definitivo del prototipo); los valores se ajustan al desarrollar la herramienta.
- Islas (regla 8): resueltas el 2026-11-25 y, en la séptima revisión, con el criterio de tierra firme (la zona conectada más grande; empate, menor índice). En la octava (2026-11-25), el usuario decidió también la isla del agua sin tramo Cortado, el destino inalcanzable (desde tierra firme), la posición de los pilares y el nombre "orilla seca" para los extremos de pasarela (regla quitada después: sin orilla seca, decisión del usuario, 2026-11-25). Ya no son pregunta abierta.
- **Regla 12 frente a terraformación** (quinta revisión de terraformación, 2026-11-25): cerrada por decisión del usuario (2026-11-25, tras la novena revisión): (a) la exención de solape se aplica también al encargo de la obra nueva de un tramo En reemplazo; (b) «respetar caminos» protege el terreno bajo el tablero de una pasarela. Aplicado en las reglas 9 y 12 y en CA-50c, CA-50d y CA-66b. Ya no es pregunta abierta.
- **Isla sin causa en su paso** (regla 8; novena revisión): cerrada por decisión del usuario (2026-11-25, tras la novena revisión): si algún sitio de su borde es intransitable por el agua, se trata como isla del agua (vista al sitio intransitable por el agua más cercano, una vez por estación); si no, aviso de isla con la vista en la propia isla, una vez mientras exista. Aplicado en las reglas 8 y 16 y en CA-53x y CA-53y. Ya no es pregunta abierta.
- **Preguntas A-D del criterio sin marcas ni avisos predictivos** (sesión caminos-cri, 2026-11-25): cerradas por decisión del usuario (2026-11-25). A: la señal de Cortado en el mundo se mantiene, como aviso del estado actual (requisitos visuales). B: al trazar un vado o una pasarela con el agua por encima de su umbral, el plano solo muestra la profundidad actual como dato, sin aviso (regla 9, casos límite). C: las marcas "en cola" y "confirmado, sin empezar" se ven mientras la obra existe (requisitos visuales). D: el aviso de que una obra ajena borrará una pasarela y su madera se mantiene, porque es el efecto seguro del plan del jugador (regla 9). Ya no son preguntas abiertas.
- **Extremos de pasarela y agua del momento** (principio del usuario, 2026-11-25: el juego valida la física, no el estado del agua): los extremos de una pasarela no se validan por el agua; con agua donde hay que trabajar, la obra espera bajo agua (reglas 6 y 9). Deja sin efecto la decisión C-D3 (b) del 2026-11-23. El agua que corre bajo el tablero no para una pasarela; solo la para un extremo bajo agua (decisión del usuario, 2026-11-25). Después, el usuario quitó también la regla de la «orilla seca» (2026-11-25): un extremo va donde haya terreno que lo sostenga, también dentro de una forma del mapa estático del agua. Ya no es pregunta abierta.
- **Unión de la charca con el cauce** (observación de la undécima revisión: una pasarela perpendicular al cauce donde llega la conexión de la charca tenía un extremo fuera de orilla seca y no era construible): cerrada por la decisión del usuario de quitar la orilla seca (2026-11-25). Ahí la pasarela es construible si cumple las reglas físicas; con agua en ese extremo, espera bajo agua (regla 9). Generación no tiene que excluir ese tramo de su garantía. Ya no es pregunta abierta.
- **Reglas que no son física** (lista de la sesión reglas-fis; decisiones del usuario, 2026-11-25, con el principio «la limitación en principio es ajustarse más o menos a las leyes de la física»): cerradas y aplicadas.
  - 1: vado y pasarela en cualquier sitio; deja sin efecto C-D4 del 2026-11-23 y retira la hondonada y `profundidad_hondonada_min_m` (regla 9).
  - 4: sin largo máximo de la pasarela (`luz_pasarela_max_m`); la garantía de cruce deja de depender de él (regla 9, F5).
  - 5: pasarela sobre un camino con `altura_libre_min_m` = 2 m libres; pilares calculados para no caer nunca sobre el camino; por ahora, nunca sobre edificios ni acopios (regla 9).
  - 6: el tablero no corta el terreno; la pasarela solo cae si pierde un apoyo; sin holgura mínima (`altura_pasarela_min_m`) (regla 9, regla 12, estados). La dudosa D1 se resuelve sustituyendo el rango de altura por `altura_pilar_max_m`, justificado desde el material (regla 9, Parámetros); ver el informe de la sesión caminos-reg.
  - 7: sin largo máximo del vado (`longitud_vado_max_m`) (regla 9).
  - 8: un acopio sobre un camino hace intransitables sus celdas; el usuario lo confirmó después para cualquier sitio (regla 8).
  - 9: la pendiente máxima del camino de tierra se queda en 15°.
  - 11: el radio mínimo se mantiene por tipo; el del camino de tierra pasa de 5 a 3 m (Parámetros, con su razón).
  - 12: el tablero puede ir inclinado hasta la pendiente máxima del camino de tierra (regla 9, F2, F5).
  - Se mantienen 10 (sin cruces a distinto nivel en el MVP, salvo la pasarela sobre un camino), 13 (sin uniones sobre el tablero ni en un vado), 14 (caminos paralelos que se tocan son solape) y 16 (el jugador no traza senderos).
  Ya no son pregunta abierta.
- **Vano sobre un camino ancho** (regla 9; consecuencia de la decisión 5 del 2026-11-25): cerrada por decisión del usuario (2026-11-25, opción a; también P-H2 (a) de la propuesta admin): el vano sobre un camino no pasa de `separacion_pilares_m`, y un camino cuya franja a lo largo del eje es más ancha no se salva con una pasarela. Con los valores iniciales (`separacion_pilares_m` 3, `ancho_max_m` 4), un camino de más de unos 3 m no se cruza con una pasarela, y en oblicuo el límite baja. Revisable cuando se pruebe la herramienta. Aplicado en la regla 9 y en CA-62j. Ya no es pregunta abierta.
- **Acopio fuera de un camino** (regla 8; decisión 8 del 2026-11-25): cerrada por decisión del usuario (2026-11-25, opción a): un acopio corta el paso en cualquier sitio, sobre un camino o fuera de él. Aplicado en la regla 8, en Estados (zonas), en los casos límite y en CA-83 y CA-85. Queda alinear `mundo/terraformacion`, regla 5 (propuesta). Ya no es pregunta abierta.
- **Qué isla del agua es «la misma»** (regla 8; novena revisión): cerrada por decisión del usuario (2026-11-25, tras la novena revisión): una isla del agua nueva no se avisa si comparte algún sitio con una isla del agua ya avisada esa estación. Aplicado en las reglas 8 y 16, en Cadencias y en CA-53s y CA-53z. Ya no es pregunta abierta.
- **Sin vados e isla de un corte** (decisiones del usuario, 2026-11-26, en la revisión de diseño de `interfaz/avisos`, propagadas en modo admin el mismo día): el vado deja de existir (regla 9): un camino que cruza el agua es un camino normal, que se cruza a pie mientras el agua no pasa de `profundidad_vadeable_max_m`. `factor_vado` se queda como factor de vadear agua somera. Un tramo está cortado por el agua si es una pasarela Cortada o un tramo de camino con algún sitio intransitable por el agua; la isla del agua con alguno en su borde, también la que aparece más tarde por un cambio de destino, no lleva contorno ni iconos «atrapado», solo la señal de Cortado, y su aviso, crítico, lleva la vista al de menor identificador (regla 8, casos límite, requisitos visuales). Ya no son pregunta abierta.
- **Dónde nace la madera de una pasarela borrada** (regla 12; propagación de recursos-rev, 2026-11-26): cerrada por decisión del usuario (2026-11-26, opción a): entera, como un montón suelto, en la celda libre más cercana al centro de la pasarela fuera de la huella de la obra que la borra, como las plantas retiradas. Aplicado en las reglas 9 y 12 y en CA-62o (antes el primero de los dos CA-62f; renumerado el 2026-11-26) y CA-62l. Ya no es pregunta abierta. Planteamiento original: la regla 9 de recursos dice «montón suelto en la celda donde se produce», pero una pasarela ocupa muchas celdas, a menudo sobre agua, y lo que la borra es una obra cuya huella la pisa. Opciones: (a) entera, en la celda libre más cercana al centro de la pasarela fuera de la huella de la obra que la borra (fuera del agua visible y de caminos), como las plantas retiradas por una obra (excepción de la regla 9 de recursos); (b) repartida a partes iguales entre las celdas de sus pilares, donde estaba; (c) a partes iguales en las celdas libres más cercanas a cada extremo. Recomendada: (a), coherente con la excepción de las plantas y que no deja montones bajo el agua del cauce.
- **Madera de una pasarela que el jugador elimina** (regla 11, «eliminar un tramo lo desmantela»): cerrada por decisión del usuario (2026-11-26, opción a): el jugador puede desmantelar una pasarela terminada; es una obra que cuesta trabajo (F5, `fraccion_trabajo_desmantelar_pasarela`, provisional) y su madera se recupera entera, naciendo como la de una pasarela borrada respecto a la huella del desmantelamiento. Deja sin efecto la elección del 2026-11-23 («borrada o desmantelada se pierde»). Aplicado en las reglas 11 y 15, F5, los parámetros y CA-62m y CA-62n. Ya no es pregunta abierta. Planteamiento original: la decisión del 2026-11-26 habla de la pasarela borrada por una obra; si el jugador elimina una pasarela terminada, su madera tampoco puede desaparecer sin romper F4 de recursos. Opciones: (a) desmantelarla es un trabajo y su madera vuelve como recuperada, igual que la borrada; (b) no se puede eliminar una pasarela en el MVP; (c) se recupera solo una parte y el resto se convierte en residuo vegetal (recursos no lo prevé hoy). Recomendada: (a).
- **Pasarela mientras se desmantela** (regla 11, estados, requisitos visuales): cerrada por decisiones del usuario (2026-11-26, las recomendadas): se sigue recorriendo hasta que termina el desmantelamiento, igual que al construirla, que se abre de una vez; está en un estado nuevo, **Desmantelando**, con su marca de obra «desmantelando», que solo existe mientras dura la obra y se dibuja sin sombreado. Aplicado en la regla 11, Estados (filas nuevas y nota), Interacción, Casos límite, Requisitos visuales y CA-62p a CA-62t y CA-78. Ya no es pregunta abierta.
- **Cancelar un desmantelamiento y su espera bajo agua** (regla 11; aparece al aplicar el estado Desmantelando, 2026-11-26): cerrada por decisión del usuario (2026-11-27, las recomendadas, (1a) y (2a), `construccion/obras` pregunta 6): se puede cancelar, la pasarela vuelve a Construido o Cortado y el trabajo se pierde; sus celdas de trabajo son los dos extremos. Aplicado en la regla 11. Ya no es pregunta abierta. Planteamiento original: (1) ¿Se puede cancelar un desmantelamiento? Opciones: (a) sí, desde su ficha: la pasarela vuelve a Construido o, si está cortada, a Cortado, entera, y el trabajo hecho se pierde; (b) no: una vez encargado, termina. Recomendada: (a), como la cancelación de la obra nueva de un tramo En reemplazo. (2) ¿Cuáles son sus celdas de trabajo para la espera bajo agua (regla 6)? Opciones: (a) sus dos extremos, como al construirla; (b) todas las celdas bajo su tablero. Recomendada: (a), coherente con la construcción (el agua que corre bajo el tablero no la para).
