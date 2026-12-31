---
titulo: Herramientas de trazado — extensión (acequias, zonas y edificios)
sistema: interfaz/herramientas-de-trazado
estado: aprobado
fecha: 2026-11-30
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas-extension.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/revisiones-extension.md
  - docs/10-sistemas/agua/obras-hidraulicas/especificacion.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
  - docs/10-sistemas/agua/riego/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/produccion/zonas/especificacion.md
  - docs/10-sistemas/construccion/edificios/especificacion.md
  - docs/10-sistemas/construccion/obras/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md
  - docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
---

# Herramientas de trazado — extensión (acequias, zonas y edificios)

Parte del orden 25 de `especificacion.md` (la base: caminos y terreno, aprobada). Esta extensión es un **documento aparte en borrador** (decisión del usuario, 2026-11-30): **no edita la base**. Reutiliza sus reglas comunes (plano, acciones con nombre, validez a la vista, confirmar, resumen, deshacer y cancelar, cambiar de herramienta, pausa y cola, opciones recordadas: reglas 1–9) y solo define lo que cambia en cada herramienta. Las reglas se numeran desde la 27, a continuación de las 26 de la base. Lo que la base tendría que cambiar va a «Propuestas a especificaciones aprobadas».

## Resumen

Tres herramientas nuevas con las que el jugador dibuja sobre el valle lo que los colonos construirán o la forma en que se organiza la colonia: **acequias** (con compuertas, pozos y shadufs), **zonas** (urbanas, de explotación, subzonas y Bosque de difuntos) y **edificios** (rectangulares en el MVP). Funcionan como las de la base: un plano con vista previa en vivo, coste y problemas, y solo pasa a obra o a comandos al confirmarlo. Aquí se define la interacción y la respuesta al jugador; las reglas de lo que se construye o se delimita son de `agua/obras-hidraulicas`, `produccion/zonas` y `construccion/edificios`.

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP (extensión, orden 25)` · Depende de: `interfaz/herramientas-de-trazado (base), agua/obras-hidraulicas, agua/riego, agua/hidrologia, produccion/zonas, construccion/edificios, construccion/obras, mundo/terraformacion, logistica/caminos, interfaz/camara-y-controles, interfaz/capas-de-informacion (débil), interfaz/ciclo-de-luz (débil), produccion/recursos-y-materiales (débil)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §4 Terreno y agua: «las herramientas de trazado de canales son parte fundamental del juego» (B: water, «Canales y Acequias»).
- B: zone-system, «Cómo Abre el Jugador el Editor de Zona», «Escala física de las subzonas»: delimitar, ampliar, reducir y borrar zonas y subzonas.
- Mapa de sistemas: extensión en el orden 25, tras `agua/obras-hidraulicas`, `produccion/zonas` y `construccion/edificios`.
- Peticiones de esas tres especificaciones (sus «Requisitos de interfaz»), recogidas aquí.

## Visión general

La base tiene dos herramientas (caminos, terreno). La extensión añade tres, cada una con su plano, sus controles y su confirmación (regla 27):

| Herramienta | Subherramientas | Qué produce al confirmar |
|---|---|---|
| **Acequias** | Acequia, Compuerta, Pozo, Shaduf | Obras hidráulicas: tramos de obra (`construccion/obras`) |
| **Zonas** | Zona urbana, Zona de explotación, Subzona, Bosque de difuntos; modos delimitar, ampliar, reducir y borrar | Comandos de zona (sin obra, sin coste, sin tiempo) |
| **Edificios** | Colocar (elige el tipo) | Un encargo de obra por edificio |

Igual que en la base, el jugador no cava ni construye: dibuja una propuesta y la herramienta le enseña lo que costará y lo que no se puede hacer. La herramienta es presentación: lee el estado y envía comandos; la validación la hace la simulación con las reglas de cada dueño, sin duplicarlas.

Lo que **no** hace la extensión: las fichas y paneles (de acequia, compuerta, pozo, shaduf, edificio, zona, zona de explotación) son de sus dueños y se abren sin herramienta; la apertura de una compuerta se cambia en su ficha (`agua/obras-hidraulicas`, regla 6); demoler, continuar un edificio Inacabado y los cupos de trabajadores están en fichas y paneles, no en la herramienta (reglas 40 y 46).

## Fantasía del jugador

Trazar una acequia es esbozar un surco desde la toma hasta el campo: el jugador pulsa un punto en el río y otro en el bancal, y ve el perfil de la solera, plana o con la pendiente que haya elegido, el surco más hondo donde el terreno sube, la tierra que sacará acumulada al lado y la franja que la humedad lateral alcanzará junto al surco. Nada le dice si va a funcionar: ve el dato de hoy y decide (pilar 2). Delimitar una zona es pintar sobre el suelo una condición, sin coste ni obra; colocar un edificio es dibujar su planta dentro de una zona y ver cuánta gente empleará, qué material pide y cuántas horas.

Momento de referencia: el jugador activa la herramienta de acequias, marca la orilla del río y un bancal a 40 m, y sube la pendiente de 0 a 0,002 para que el agua corra más deprisa; el perfil muestra que la solera queda a 0,9 m del terreno en una loma, y al añadir un segundo punto para rodearla la profundidad baja y el volumen de tierra baja con ella. Confirma sabiendo lo que ha elegido.

D-A9 (revisión cruzada, 2026-11-30; recomendada del informe): la pendiente y el resto de cifras son una opción para quien las quiere. **Trazar sin cifras es el camino por defecto**: con dos puntos y el perfil a la vista se construye una acequia, una zona o un edificio sin escribir ningún número, como en la base (`especificacion.md`, Visión general).

## Diseño detallado
### Reglas

Las teclas, contextos, niveles, perfiles y asignación por defecto son de `interfaz/camara-y-controles` (reglas 15–19); aquí se declaran las acciones, su contexto y su condición, como en la base.

**G. Comunes a las tres herramientas nuevas**

27. **Herramientas, plano y selector.**
    - El selector de herramienta pasa de dos a cinco: caminos, terreno, **acequias**, **zonas**, **edificios**. Cada una tiene **un solo plano** (base, regla 1), conserva su plano al salir (regla 7 de la base) y el selector marca la que tiene un plano pendiente.
    - Un plano de acequias acumula acequias, compuertas, pozos y shadufs (las cuatro subherramientas lo comparten, como las de caminos: base, regla 10). Un plano de zonas acumula cambios de zonas, subzonas y Bosque de difuntos. Un plano de edificios acumula edificios.
    - Valen sin cambios, para las tres: la regla 1 (el plano no cambia nada), 2 y 2b–2c (acciones con nombre, «volver» y gestos armados), 3 (cuatro estados de validez, la clase más grave gana, todos los motivos), 4 (confirmar con contador de problemas y avisos, «siguiente problema», revalidación contra la instantánea; confirmar con un trazo en curso lo termina), 5 (resumen fijo; «este plano no cambia nada» es un problema), 6 (deshacer paso y rehacer paso, y cancelar el último plano confirmado cuando exista obra), 7 (cambiar de herramienta y salir; guardar con planos pendientes; un plano sin confirmar solo se ve con una herramienta de trazado abierta), 8 (pausa, cola, retirar una orden en cola, orden rechazada al aplicarse, «plano que vuelve») y 9 (opciones recordadas).
    - La revalidación de la regla 4 ignora, además de las notas de agua y existencias de la base, el **nivel del acuífero, la lámina de la toma de un shaduf y la profundidad del agua en una celda de acequia** (datos de hoy, regla 29), y de la zona de explotación las celdas que hoy no cuentan (regla 38).
    - **Un solo comando atómico por plano** en acequias y en zonas; **un comando por edificio, en el mismo paso**, en edificios (regla 46). Todos con posiciones en metros, identificadores y las elecciones literales del jugador (solera por cara, tipo, ancho, hondo y toma, celdas); lo que lleva además el de acequias por el trazado libre (curva, caras y largos) es pendiente de ADR-0020 / S-7c. (decisión del usuario, 2026-11-30: un plano de acequias o de zonas es un solo comando y se rechaza entero; el de edificios son N comandos independientes en el mismo paso, y si uno se rechaza al aplicarse solo vuelve ese al plano)

28. **Acciones nuevas** (se suman a las de la tabla de la regla 2 de la base; contextos de `interfaz/camara-y-controles`, regla 15; las teclas, de su asignación):

    | Acción | Contexto (nivel) | Condición |
    |---|---|---|
    | Elegir herramienta (acequias, zonas, edificios) | Global (1) | — |
    | Elegir subherramienta (Acequia, Compuerta, Pozo, Shaduf · Zona urbana, Zona de explotación, Subzona, Bosque de difuntos · Colocar) | Herramientas (3) | Existe en la herramienta activa |
    | Colocar punto de acequia · Terminar trazo | Acequia (4) · Herramientas (3) | Subherramienta Acequia · trazo con al menos un punto |
    | Modo en planta de la acequia: recto · libre · curva (tangente o de tres puntos) | Acequia (4) | — |
    | Trazo libre (arrastre izquierdo) · Armar trazo libre (clic) | Acequia (4) | Modo libre (regla 2c de la base) |
    | Alternar imán · Suspender imán (mantener) | Acequia (4) | — |
    | Guías de alineación: paralela, perpendicular, ángulo por pasos, valor escrito y bloqueado (las de la base, regla 11) | Acequia (4) | Las condiciones de la base, regla 11 |
    | Pendiente (escribir, subir y bajar un paso) · Solera de un punto (escribir, cuentagotas) | Herramientas (3) | Acequia, con un trazo en curso o seleccionado · un punto del trazo seleccionado |
    | A nivel (poner o quitar, con botón; decisión del usuario, 2026-12-31) | Acequia (4) | Hay un trazo de acequia en curso o seleccionado |
    | Ancho · Hondo · Toma de la acequia (escribir, subir y bajar un paso, con botones) | Herramientas (3) | Subherramienta Acequia; valen para lo que se trace después o para el trazo seleccionado |
    | Pared (poner o quitar, con botón; decisión del usuario, 2026-12-31) | Acequia (4) | Vale para lo que se trace después o para el trazo seleccionado |
    | Tipo de acequia (los de `data/`) | Acequia (4) | Hay más de un tipo (el juego trae dos, tierra y piedra; los mods pueden añadir otros; decisión del usuario, 2026-12-31) |
    | Colocar compuerta · Colocar pozo · Colocar toma y descarga de un shaduf (dos clics armados) | Compuerta (4) · Pozo (4) · Shaduf (4) | La subherramienta activa |
    | Dibujar la forma de zona: colocar punto de polígono · rectángulo (arrastre o dos clics armados) | Zona urbana, Zona de explotación, Subzona, Bosque de difuntos (4) | Forma polígono · forma rectángulo |
    | Forma (rectángulo, polígono) | Zonas (3) | Sin trazo en curso; en Edificios solo rectángulo, sin acción |
    | Modo: delimitar · ampliar · reducir | Zonas (3) | Ampliar y reducir con una zona o subzona seleccionada |
    | Seleccionar zona o subzona (Ctrl+clic) | Zonas (3) | Hay una zona o subzona bajo el cursor |
    | Borrar zona o retirar subzona | Zonas (3) | La zona seleccionada no contiene subzonas ni edificios; la subzona, si su dueño lo admite (regla 32) |
    | Retirar todo el contenido | Zonas (3) | Una zona seleccionada con subzonas |
    | Tipo de zona, tipo de subzona, nombre | Zonas (3) | Zona o subzona seleccionada o en delimitación |
    | Asignar a edificio · Quitar asignación | Zona de explotación (4) | Una zona de explotación seleccionada y un edificio de trabajadores compatible (o el campamento) bajo el cursor · una zona asignada |
    | Tipo de edificio (paleta) | Edificios (3) | — |
    | Rectángulo (arrastre o dos clics armados) · Medidas (escribir ancho y largo, en celdas) · Orientar la puerta (clic opcional) | Colocar (4) | Hay tipo elegido · rectángulo dibujado · rectángulo dibujado |
    | Copiar condiciones de una zona a otra | — | **Aplazada** («Partes aplazadas») |

    Las acciones de la regla 2 de la base que valen sin cambios en las nuevas herramientas son: confirmar, descartar, deshacer, rehacer, «volver», completar el gesto armado, siguiente problema, cancelar el último plano confirmado y retirar orden en cola. Todo control en pantalla tiene su alternativa a mantener pulsado o arrastrar (`interfaz/camara-y-controles`, regla 18): el rectángulo se arma con dos clics (regla 2c de la base).

29. **Datos de hoy, no predicciones.** Cada herramienta muestra como **dato** lo que ya hay (la lámina de agua de hoy en una celda, el nivel del acuífero de un tramo, las plantas que la obra retirará) y nunca lo que podría pasar (criterio del usuario, 2026-11-25). Un dato no cambia la clase de una parte ni cuenta en la revalidación. No hay avisos de crecidas, de «el agua no entrará», de pozo que se secaría ni de shaduf que no funcionaría.

30. **Imán y guías: se reutilizan los de la base.** El **imán** de la base (regla 11; `distancia_iman_px`, `distancia_iman_max_m`) se reutiliza con otros objetivos: en acequias, al trazo (la curva) de una acequia existente o del plano (para empalmar), a la celda de descarga de un shaduf y a la celda de una compuerta; en zonas y edificios, al borde de la zona, de un edificio o de un camino (para que quede alineado), sin pisar nada. Alternar y suspender el imán son las acciones de la base. (decisión del usuario, 2026-11-30: imán de la base con objetivos nuevos)
    - **Zonas y edificios:** la rejilla manda (celdas y rectángulos alineados con ella), así que no tienen guías de ángulo.
    - **Acequias:** tienen la misma libertad de trazado que los caminos, con la geometría en milímetros de ADR-0016 (D2 y D3). Valen las **guías de alineación** de la base (regla 11: paralela, perpendicular, ángulo por pasos, valor escrito o bloqueado), con su prioridad, su referencia del ángulo, sus líneas y su forma de soltarlas. Son solo de interfaz. Los tramos que sirven de referencia a las guías son los de acequias (existentes o del plano) y los de caminos, para poder llevar una acequia junto a un camino. (decisiones del usuario, 2026-12-03: la herramienta de acequias tiene la misma libertad que la de caminos, y los caminos sirven de referencia)

**H. Herramienta de acequias** (reglas de construcción: `agua/obras-hidraulicas`; humedad: `agua/riego`, regla 9)

31. **Subherramientas y plano.** Acequia, Compuerta, Pozo y Shaduf comparten el plano de acequias (regla 27). Se recuerdan entre trazos el tipo de acequia, el ancho, el hondo, la altura de la toma, la pendiente y el modo en planta (regla 9 de la base; ancho, hondo y toma: decisión del usuario, 2026-12-29). (decisión del usuario, 2026-11-30: Acequia, Compuerta, Pozo y Shaduf son subherramientas de una sola herramienta con un plano compartido)

32. **Acequia: trazar** (`obras-hidraulicas`, reglas 2–5; F1).
    - **Lo que el jugador dibuja es una curva libre**, con la misma libertad que un camino (base, reglas 10 y 11; ADR-0016 D3): **puntos de control** sobre el terreno (clic o toque) en modo **recto** o **curva** (tangente o de tres puntos), o **trazo libre** (arrastre, o dos clics armados) suavizado con `tolerancia_trazo_libre_m`. El resultado son rectas y arcos tangentes, en milímetros, con imán y guías (regla 30) y con el fantasma de la base (regla 11: la forma ya suavizada y ajustada que crearía el clic). No se pintan caras una a una. (decisión del usuario, 2026-12-03; sustituye la del 2026-11-30, según la cual la herramienta unía los puntos con la secuencia de caras más próxima a la recta)
    - **Radio mínimo por tipo de acequia** (`radio_curva_min_acequia_m`, de `agua/obras-hidraulicas`): como en caminos, un arco más cerrado se abre hasta el radio mínimo y la parte queda «ajustada» (`radio_curva_min`, decisión del usuario, 2026-12-03) sobre la silueta original discontinua. Al cambiar el tipo de lo ya trazado, se vuelve a aplicar el del tipo nuevo. Valor: 2 m en los dos tipos del juego, con cualquier ancho; rango de datos 2–50 m (ADR-0020, D2; decisión del usuario, 2026-12-03).
    - **Cómo la ve el agua:** la curva se resuelve a una **cadena 4-conexa de caras de celda** (en escalera) en la que cada cara lleva una **parte igual `T/n` del largo del trazo** (E2; `obras-hidraulicas`, F1; ADR-0020, D2). **La malla visible sigue la curva; el agua se mueve por las celdas.** El enlace en diagonal sigue apagado. Una acequia con soleras fijadas en puntos intermedios es un solo trazo; un cambio de tipo, de ancho o de hondo la parte en trazos distintos. (decisión del usuario, 2026-12-03; ancho y hondo, 2026-12-29)
    - **La acequia no tiene sentido:** el fondo lo decide el terreno (parte de la punta más alta; `obras-hidraulicas`, regla 3 y F1) y el agua va hacia donde haya hueco. Se puede retomar por cualquier punta sin que cambie esta regla (decisión del usuario, 2026-12-31). El agua que lleva la acequia es la de hoy en las celdas; la herramienta no la dibuja corriendo.
    - **Ancho y hondo** (`obras-hidraulicas`, regla 3; decisión del usuario, 2026-12-29): de 0,2 a 1 m cada uno, con botones en pasos de `paso_ancho_acequia_m` y `paso_profundidad_acequia_m` y con el mismo campo numérico que las alturas; por defecto, 0,5 × 0,5 m. Se aplican a lo que se traza desde ese momento y se cambian en lo ya trazado seleccionándolo (regla 6 de la base). El **tipo** solo se elige si `data/` trae más de uno: el juego trae dos, de tierra y de piedra, y un mod puede añadir otros dentro de los rangos de validación (decisión del usuario, 2026-12-31).
    - **Toma** (`obras-hidraulicas`, regla 3; decisión del usuario, 2026-12-29): otro par de botones, en pasos de `paso_toma_acequia_m`, sube o baja solo la solera de la cara del lado alto. Mientras el jugador no la toca, es igual al hondo y lo sigue. Hay dos excepciones (decisión del usuario, 2026-12-31): la acequia que empieza al partir un trazo por un cambio de ancho o de hondo, que en el punto que comparten no queda más alta que la anterior y, si hace falta, queda más honda que el hondo elegido; y la que continúa por una punta una acequia ya construida, que iguala su fondo con el de ella en la unión. Una rama a media acequia sigue con su propio hondo.
    - **A nivel** (`obras-hidraulicas`, regla 3 y F1; decisión del usuario, 2026-12-31): un botón que pone todo el fondo a la cota más baja, sin toma ni pendiente. Con pared, a la de la punta más baja, y la pared salva la hondonada de en medio hasta su máximo (decisión del usuario, 2026-12-31). Sale ya puesto si la acequia solo se abre a un río o a una zanja por su punta baja, y el jugador lo cambia cuando quiera. Si algún corte pasa del tope constructivo, no se puede trazar, como cualquier otra.
    - **Boca:** si el trazo empieza o acaba dentro de una zanja excavada o del cauce, se recorta en la orilla, y el fantasma ya lo muestra recortado. **Si cruza el hueco, el plano lleva dos acequias**, cada una con sus soleras; las opciones de tamaño son las mismas, y la toma ajustada vale solo para la que tiene la punta alta del trazo (decisión del usuario, 2026-12-31).
    - **Pendiente** (`obras-hidraulicas`, regla 3; F1): propuesta `pendiente_trazado_defecto`, que es 0 (fondo plano; decisión del usuario, 2026-12-29); el jugador la escribe o la sube y baja en pasos de `paso_pendiente_trazado_m_por_m`, con el rango de datos (0–0,05) y el mismo campo numérico que las alturas (Requisitos de interfaz de la base: foco, Intro, Esc, coma y punto). Es una opción del trazo: baja desde el lado alto y la solera nunca sube en esa dirección.
    - **Pared** (`obras-hidraulicas`, regla 3; decisión del usuario, 2026-12-31): opción del trazo, apagada por defecto. El perfil la dibuja sobre el terreno, y el resumen suma su piedra y su tierra. Si pasa del máximo, el tramo es `ditch_wall_too_high`.
    - **Fijar la solera de un punto** (regla 3): con un punto del trazo seleccionado, se escribe su cota o se toma con el **cuentagotas** de la base (reglas 12 y 19: lecho por defecto, superficie del agua con el modificador). El resto del trazo recalcula la solera desde ese punto con la pendiente. Lo fijado no puede subir respecto al punto vecino del lado alto (decisión del usuario, 2026-12-31): si lo hace, la parte queda con la solera de ese punto y se ve «ajustada» con su motivo `solera_no_sube` (la silueta original discontinua).
    - **Perfil de solera** (regla 36): en vivo mientras se traza.
    - **Empalmar:** el primer punto sobre una acequia existente (o del plano) arranca una **rama**; un punto final sobre ella cierra un nodo de unión (casos límite 14 de obras hidráulicas: dos caras de la misma celda). Un trazo no puede usar una cara que ya tiene canal. La rama es otro trazo, con su propio largo T; la celda común la comparten sin compartir cara (ADR-0020, D2). La malla de cada zanja sigue su trazo.
    - **Tierra excavada** (`obras-hidraulicas`, regla 4): se dibuja una línea del tramo al **acopio** junto a la acequia donde irá el montón, como el acopio de la base (regla 24) y se cuenta en el resumen.
    - **Demoler una acequia** no es una acción de la herramienta: se hace desde su ficha (`construccion/obras`, regla 10). Editar nodos (mover, añadir o borrar), tanto en una acequia del plano como en una construida, queda aplazado («Partes aplazadas»; decisión del usuario, 2026-12-03): en el plano se selecciona un punto (su solera) o un trazo (tipo, ancho, hondo, toma y pendiente), y para cambiar la forma se deshace o se vuelve a trazar.

33. **Compuerta** (`obras-hidraulicas`, regla 6; F2). Con la subherramienta Compuerta, un clic sobre una cara de una **acequia construida o de una del mismo plano** coloca una compuerta; el clic se resuelve a la cara más cercana. A través de la acequia nace abierta; en el borde, cerrada. Se ve en la cara con su icono. Una cara admite una compuerta: un segundo clic sobre una cara con compuerta, o lejos de una acequia, **se rechaza** con un mensaje («la cara ya tiene compuerta», «aquí no hay acequia»). Sobre el borde de una acequia coloca una **compuerta de borde** hacia ese lado (nace cerrada; decisión del usuario, 2026-12-31). Cambiar la apertura (cerrada, media, abierta) **no es de la herramienta**: es una orden de su ficha. Quitar una compuerta construida, sin tocar la acequia, también (decisión del usuario, 2026-12-31). El resumen muestra el material de su tipo y el trabajo; si la acequia aún no está construida, la compuerta es un tramo posterior de la misma obra (casos límite 8).

34. **Pozo** (`obras-hidraulicas`, regla 7; F3). Un clic sobre una celda coloca un pozo. **Se rechaza** el clic (mensaje) sobre una celda con edificio, camino de tierra, acopio, otra obra hidráulica o encargo sin terminar, porque no hay celda libre. El resumen muestra: profundidad (`profundidad_pozo_m`), material y trabajo por tramo (excavación y revestimiento) y, como **dato**, el tramo de acuífero al que quedará asignado y su nivel de hoy (V/V_max), sin ninguna clase ni aviso («este pozo se secaría» sería una predicción: regla 29). Un pozo en una celda sin acuífero propio se asigna al tramo del cauce más cercano (casos límite 10 de obras hidráulicas); la herramienta lo dice. (decisión del usuario, 2026-11-30: el nivel del acuífero del tramo se muestra como dato de hoy, sin clase de validez ni aviso)

35. **Shaduf** (`obras-hidraulicas`, regla 8; F4). Con la subherramienta Shaduf se marcan **dos celdas en dos clics armados** (regla 2c de la base): la **toma** (una celda de orilla) y la **descarga**. Mientras el primer clic está armado, el cursor lo dice. Reglas de la herramienta:
    - La toma y la descarga son celdas **4-vecinas** entre sí: el segundo clic sobre otra celda se rechaza («toma y descarga deben ser vecinas»). (decisión del usuario, 2026-11-30: la separación entre toma y descarga no está fijada por obras hidráulicas; mientras no la fije, 4-vecinas, y se propone el parámetro a obras hidráulicas)
    - Ninguna de las dos puede estar bajo un edificio, un camino de tierra, un acopio, otra obra hidráulica ni un encargo sin terminar: clic rechazado con su causa. **Excepción:** la descarga sí puede estar en la celda de una punta de una acequia (existente o del plano), que es la forma de unirlos (siguiente punto); esa celda no la rechaza la ocupación de la cara.
    - Se muestra como **dato** la altura de elevación h (cota de la superficie del agua de la toma de hoy menos la cota de vertido de la descarga: F4), `altura_max_shaduf_m` y la lámina de hoy en la toma. Que h pase del máximo o que la toma no tenga lámina **no cambia la clase** ni avisa: el shaduf se construye igual y simplemente no funciona hasta que se cumpla (`obras-hidraulicas`, regla 8: sin aviso propio). (decisión del usuario, 2026-11-30: lo que hoy impediría que funcione se muestra como dato y no como problema ni aviso, porque el agua cambia y la obra existe aun parada)
    - **Unirlo a una acequia:** colocar la descarga en la celda de una punta de una acequia (existente o del plano) basta (regla 8); el imán (regla 30) ayuda a hacerlo. La herramienta lo resalta como «descarga en la punta de la acequia X».

36. **Perfil de solera y humedad lateral** (Requisitos visuales y de interfaz).
    - **Perfil:** un gráfico fijo, junto al resumen, con el eje a lo largo del trazo (metros) y la cota en vertical: el terreno, la solera, la **profundidad bajo el terreno** en cada cara (con el hondo elegido y `profundidad_max_acequia_m` como líneas de referencia) y, como **dato**, la superficie del agua de hoy en las dos puntas y en las caras que tengan lámina. La pendiente de cada tramo y la profundidad máxima se leen en texto. No se dibuja ninguna línea de «hasta dónde llegaría el agua».
    - **Humedad lateral** (`agua/riego`, regla 9): junto a la línea trazada se ve una banda translúcida del ancho de `alcance_humedad_lateral_m` (de `agua/hidrologia`) a cada lado, **solo mientras la herramienta de acequias está abierta** y con el texto «alcance de la humedad lateral: N m». Es un dato de hidrología, no una predicción del mundo. Se muestra con cualquier tipo de acequia. Al terminar o salir no queda ninguna marca de riego. (decisión del usuario, 2026-11-30: la banda se muestra para cualquier acequia; riego solo la nombra para la de campo, pero el dato de hidrología no depende del tipo)
    - **Celdas ocupadas** (N1; `obras-hidraulicas`, regla 3): en cada cara se marca con el patrón de «ocupada» la **celda de menor cota** (en empate, la de menor índice; en una boca, la de tierra), que no se podrá sembrar ni edificar mientras exista la acequia; la otra celda de la cara no se marca. Las dos celdas de la cara quedan además bloqueadas para terraformar, salvo para levantar un muro (`obras-hidraulicas`, caso 25; decisión del usuario, 2026-12-31), y la herramienta de terreno lo dirá (propuesta 3).

**Causas que añade la herramienta de acequias a la tabla de la regla 3 de la base:**

| Causa | Clase | Fuente |
|---|---|---|
| Tramo con la solera a más de `profundidad_max_acequia_m` bajo el terreno (`profundidad_max_acequia`) | No construible | Obras hidráulicas, regla 3 y F1 |
| Pared más alta que `max_ditch_wall_height_m` (`ditch_wall_too_high`) | No construible | Obras hidráulicas, regla 3 y F1; decisión del usuario, 2026-12-31 |
| Cara en una celda con edificio, camino de tierra, pozo o shaduf (`cara_ocupada`); otra acequia no la causa: dos acequias comparten celda pero no cara (`cara_con_canal`) | No construible | Obras hidráulicas, regla 3 y 10 |
| Cara que ya tiene canal, propio o de otra acequia del plano (`cara_con_canal`) | No construible | Obras hidráulicas, casos límite 14 |
| Acequia que atraviesa, con la solera bajo la coronación, un muro de terraformación de más de una celda de grueso, o que gira dentro del muro (`conducto_no_admitido`) | No construible | Obras hidráulicas, regla 13; ADR-0020, D5; decisión del usuario, 2026-12-31 |
| Cruce recto de un muro de una celda de grueso con el borde de la acequia bajo la coronación (conducto cubierto; la compuerta de cualquiera de sus dos caras es la toma de un embalse) | Construible (dato: «conducto bajo el muro») | Obras hidráulicas, regla 13; decisiones del usuario, 2026-11-30, 2026-12-03 y 2026-12-31 |
| Cruce recto de un muro de una celda en el que el borde de la acequia llega a la coronación y la solera queda por debajo | Construible (dato: «el muro se abre») | Obras hidráulicas, regla 13; decisión del usuario, 2026-12-31 |
| Acequia que corre por encima de un muro, con la solera a la altura de la coronación o más alta, sin límite de celdas ni de giros | Construible | Obras hidráulicas, reglas 3 y 13; decisión del usuario, 2026-12-31 |
| Solera fijada por el jugador que sube respecto al punto vecino del lado alto | Ajustada | Esta extensión, regla 32 |
| Curva más cerrada que el radio mínimo del tipo de acequia (`radio_curva_min`) | Ajustada | Esta extensión, regla 32; obras, regla 3 |
| Tramo de excavación (acequia, pozo) en celdas que hoy tienen al menos `profundidad_bajo_agua_min_m` de agua (0,05 m; no el umbral del agua visible): «la obra esperará bajo agua» (`tramo_bajo_agua`) | Construible con aviso (nota: no cuenta en la revalidación) | Obras hidráulicas, regla 5; obras, regla 7 |
| Pozo o shaduf sobre celda con edificio, camino, acopio, otra obra o encargo sin terminar | Clic rechazado (no entra en el plano) | Esta extensión, reglas 34 y 35 |
| Compuerta lejos de una acequia o donde ya hay compuerta | Clic rechazado | Esta extensión, regla 33; decisión del usuario, 2026-12-31 |
| Material insuficiente (pozo, compuerta, pared, revestimiento) | Construible con aviso (nota) | Esta extensión, regla 27; base, regla 3 |
| Plano de acequias que no cambia nada | No construible (del plano entero) | Base, regla 5 |

Una cara sobre un camino con **pasarela** no es causa: el agua cruza bajo la pasarela y esta no se ve afectada (`obras-hidraulicas`, regla 10). Cruzar un río o un cauce tampoco es causa: es orografía; la herramienta puede mostrar la profundidad como dato (regla 29), nunca prohibir ni avisar. La solera sobre el agua de sus puntas tampoco lleva aviso (casos límite 1 de obras hidráulicas: el surco se ve seco).

**I. Herramienta de zonas** (reglas de dominio: `produccion/zonas`)

37. **Subherramientas, modos y plano** (`produccion/zonas`, reglas 1–5, 11, 14, 15 y 17).
    - **Zona urbana**, **Zona de explotación**, **Subzona** y **Bosque de difuntos** son subherramientas que comparten el plano de zonas. Cada una tiene una **paleta** de tipos de `data/` (zona urbana: tipos con color, patrón y texto, ordenados por su orden de paleta; zona de explotación: `tala`, `recoleccion`, `extraccion` y `cultivo`; subzona: los tipos de subzona, ordenados por la etiqueta de la zona; Bosque de difuntos: su único tipo). Las paletas se leen de datos, no de código.
    - **Modo:** delimitar (zona o subzona nueva), **ampliar** y **reducir** (sobre la zona o subzona seleccionada con Ctrl+clic). La forma es un **rectángulo** (arrastre o dos clics) o un **polígono** de puntos (la acción de la base, «cambiar forma»); las celdas son las que tienen el **centro dentro** de la forma (regla de resolución: ADR). (decisión del usuario, 2026-11-30: la forma libre es un polígono, como el de terreno de la base, y no un pincel de celdas; la regla de las celdas parcialmente cubiertas es del ADR)
    - **Nombre y tipo:** campos de texto y paleta, aplicados a la zona seleccionada o a la que se delimita. Cambiar nombre o tipo no tiene condiciones físicas (regla 4 de zonas).
    - La herramienta **no tiene coste ni trabajo**: una zona es una delimitación, no una obra (zonas, regla 1). El resumen cuenta celdas y m², y, en subzonas con obra de preparación, las horas que declara su dueño como dato (regla 41).

38. **Validación del plano de zonas** (la hacen zonas y el dueño de cada subzona; la herramienta la muestra). Las **celdas inválidas** se marcan una a una con su causa y la parte (la zona o subzona) queda **no construible** con todos los motivos: las celdas no se recortan solas (zonas rechaza el comando, regla 5; se evita un resultado distinto del dibujado). (decisión del usuario, 2026-11-30: celdas inválidas marcadas y parte no construible; no se recortan automáticamente)

    | Causa | Clase | Fuente |
    |---|---|---|
    | Celdas de la zona o ampliación **no contiguas** (4 vecinos, no la diagonal) al delimitar o ampliar (`zona_no_contigua`); igual en la subzona | No construible | Zonas, reglas 1 y 3 |
    | Celda que ya es de **otra zona urbana**, o de otra zona de explotación, o de un Bosque de difuntos (`celda_de_otra_zona`; el Bosque no solapa ninguna zona) | No construible | Zonas, reglas 1, 14 y 17 |
    | Reducir una zona quitando celdas con una **subzona** o un **edificio** (`celda_con_contenido`), con la lista de las celdas | No construible | Zonas, regla 4 |
    | Reducir una zona hasta 0 celdas (`zona_vacia`): se usa «borrar». En una subzona, reducir y retirar son de su dueño (regla 41), no de esta causa | No construible | Zonas, regla 4 (D7) |
    | Borrar una zona que contiene subzonas o edificios: la acción se ve desactivada y dice qué contiene (`zona_con_contenido`); ofrece «retirar todo el contenido» (subzonas); los edificios se desmantelan con obras | Acción desactivada | Zonas, regla 4 |
    | Subzona con celdas fuera de su zona, con una celda de otra subzona, o sobre un edificio (`subzona_fuera`, `subzona_solapa`, `subzona_sobre_edificio`) | No construible | Zonas, reglas 3 y 5 |
    | Subzona con una celda con muros o tejado (no exterior) (`celda_no_exterior`) | No construible | Zonas, regla 3 |
    | Subzona por debajo de `superficie_minima_m2` de su tipo, **solo al delimitar** (`superficie_minima`) | No construible | Zonas, regla 3 (D8) |
    | Restricción de colocación propia del tipo de subzona (por ejemplo, las de almacenamiento, regla 8): su código y su celda | No construible | Dueño del tipo (zonas, regla 5) |
    | Asignar una zona de explotación a un edificio de una zona urbana cuyo dominio no la explota (`asignacion_incompatible`) | Clic rechazado | Zonas, regla 15 |
    | Cambiar el tipo (dominio) de una zona urbana con trabajadores: los genéricos pierden su puesto en ese paso (`N`) y se **deshacen** las asignaciones de zonas de explotación incompatibles (`M`) | Construible con aviso (efecto seguro del plan: dice lo que el cambio hace por sí mismo, no lo que podría pasar) | Zonas, regla 2; decisión del usuario, 2026-11-30 |
    | Plano de zonas que no cambia nada | No construible (del plano entero) | Base, regla 5 |

    **No hay causa de agua, de pendiente, de vegetación, de camino ni de montón:** zonas no valida el estado físico (regla 1 de zonas; principio transversal). Una zona sobre un río o un camino es válida. Las celdas bajo un edificio, una pila o una obra hidráulica (pozo, shaduf, o la celda de menor cota de una cara con acequia) **conservan la zona**, pero para una zona de explotación **no cuentan** mientras estén ocupadas; la vista las marca con el patrón «no cuenta ahora» (es un dato de hoy, no una causa: zonas, regla 14).

39. **Resumen del plano de zonas.** Por cada zona o subzona del plano: tipo, celdas y m² (los de la zona de explotación, descontadas las que hoy no cuentan), contigüidad (sí/no), y, si es de explotación, la **capacidad por tamaño** (F4 de zonas, el límite de tamaño: `m2_por_trabajador`) como dato. La capacidad por contenido y el aforo están en el panel de la zona, no en la herramienta. Sin coste ni material. Al ampliar o reducir se muestran las celdas que se añaden y se quitan.

40. **Zonas de explotación: asignar y «crear zona»** (`produccion/zonas`, reglas 14–16).
    - **Asignar a edificio:** con una zona de explotación seleccionada, la acción «asignar a edificio» es un gesto armado (regla 2c de la base) que pide un clic sobre un edificio de trabajadores **compatible** o sobre el campamento; resalta los compatibles. Los clics sobre un edificio incompatible se rechazan con el motivo. «Quitar asignación» la deshace. Las asignaciones son comandos del plano y se confirman con él. Sin asignación la zona no se trabaja: lo dice el panel, no la herramienta.
    - **Casillas y prioridad** (casillas de `extraccion`, prioridad baja, normal, alta): son del panel de la zona de explotación; la herramienta no las duplica. (decisión del usuario, 2026-11-30: casillas y prioridad en el panel de la zona; la herramienta solo delimita y asigna)
    - **«Crear zona»:** el botón de la ficha de un edificio de trabajadores o del campamento abre la herramienta de zonas con la subherramienta de explotación y la asignación a ese edificio ya puesta en el plano; el campamento ofrece los tres tipos de su botón (`tala`, `recoleccion`, `cultivo`; zonas, regla 16). Nada se crea hasta confirmar.

41. **Subzonas: retirar y reducir** (`produccion/zonas`, regla 4; contrato con almacenamiento, regla 12). Reducir o retirar una subzona la ejecuta su dueño: la herramienta solo emite el comando y muestra las celdas «en retirada» con el patrón propio del almacenamiento; no calcula su preparación ni su retirada. «Retirar todo el contenido» emite un comando de retirada por subzona. Al delimitar un tipo con obra de preparación, el resumen muestra lo que declara su dueño (por ejemplo, las horas de preparación) solo como dato (zonas, requisitos de interfaz).

42. **Zonas: sin obra, pausa y cola** (decisión del usuario, 2026-11-30).
    - No hay «cancelar el último plano confirmado» para zonas ya aplicadas: no hay obra que cancelar. Se deshace lo confirmado con la edición contraria (ampliar/reducir, borrar). La acción aparece en su sitio de la regla 2 de la base y está **desactivada** con el motivo «las zonas no tienen obra» cuando el último plano ya se aplicó; si sigue en cola, la misma acción lo **retira** (base, reglas 6 y 8).
    - Con el juego en pausa se puede delimitar y confirmar; los comandos se aplican en la fase 1 del paso siguiente (zonas, regla 11; `partida/tiempo`, reglas 8 y 10). El plano confirmado en cola se ve con la marca «en cola» **solo con alguna herramienta de trazado abierta o la capa de zonas** (no hay obra que la mantenga: la marca de obra de la base no aplica) y se puede retirar con la regla 8 de la base. Una orden rechazada al aplicarse (dos zonas que quieren la misma celda en el mismo paso: gana la primera en el orden) vuelve como plano.
    - No hay «confirmado sin empezar», ni Bloqueado, ni Cerrando: una zona aplicada es inmediata.

43. **Contornos visibles** (`produccion/zonas`, requisitos visuales; `interfaz/capas-de-informacion`, regla 6). Al abrir la herramienta de zonas se ven los contornos y etiquetas de las zonas existentes sin activar la capa Zonas (lo pide la herramienta, no la capa). Fuera de ella y sin capa, **no hay contorno persistente**: «el mundo cuenta la zona, los límites no». Un clic dentro de una zona, con la herramienta o la capa abiertas, abre su panel (zonas, regla 12): el panel es de zonas; la herramienta solo lo abre.

**J. Herramienta de edificios** (reglas de construcción: `construccion/edificios`)

44. **Colocar un edificio** (`construccion/edificios`, regla 3).
    - Se elige el **tipo** en la paleta (de `data/`, ordenada por la etiqueta de la zona) y se dibuja la **huella**: un **rectángulo alineado con la rejilla**, de una sola planta (arrastre, o dos clics armados). Se pueden escribir las medidas en celdas (campo numérico). La planta libre queda aplazada («Partes aplazadas»). Sin rotación: el rectángulo ya es de ancho × largo.
    - **Orientar la puerta** (opcional): con la huella dibujada, un clic en un borde fija la puerta; sin clic, la que proponga el tipo. No hay forma de reorientarla después (edificios, decisión 9 b): la herramienta lo dice en el cursor.
    - El plano de edificios acumula varios; cada edificio es un trazo. Un trazo que se solapa con otro del mismo plano es no construible (`edificios_se_solapan`).
    - La **huella** se ve con la zona urbana bajo ella (su nombre y tipo) y los límites de las zonas urbanas se muestran al abrir la herramienta, para dibujar dentro de una sola zona. (decisión del usuario, 2026-11-30: al abrir la herramienta de edificios se ven los contornos de las zonas urbanas (no los de explotación), igual que la de zonas; se propone a capas de información)

45. **Vista previa y resumen del edificio** (`edificios`, requisitos de interfaz; F1, F3, F4).
    - Por edificio: superficie `A`, y lo que daría según su tipo, **como dato**: **aforo** (trabajadores), **plazas de vivienda** o **puestos de proceso**; material y horas **por etapa** (F4); desnivel de la huella y volumen del zócalo (F3).
    - Las **plantas que se retirarán** y los **montones que se trasladarán** se señalan en el mundo como en el plano de terraformación (base, regla 5 y marcas del encargo): son parte del resumen, no avisos. Lo mismo para el material insuficiente.
    - **Sin avisos de agua:** con agua en la huella se construye cuando baje (`edificios`, regla 3 y casos límite 5): el edificio espera Bajo agua. Se puede dibujar sobre el cauce del río: es orografía. Tampoco hay aviso por la vegetación, la fertilidad ni por cómo el edificio cambiará el curso del agua.
    - Cuando el tipo es de trabajadores, el resumen dice que da puestos genéricos solo si la zona urbana tiene dominio (zonas, regla 8) como dato, y el **aviso del validador** de zonas (tamaño mínimo menor que `m2_por_plaza`) no es de la herramienta.

**Causas que añade la herramienta de edificios** (sus fuentes son `construccion/edificios`, regla 3, y `produccion/zonas`, regla 6; la herramienta marca la celda y su causa):

| Causa | Clase | Fuente |
|---|---|---|
| Celda fuera de la zona urbana, o huella a caballo de dos zonas, o sobre suelo sin zona (`huella_fuera_de_zona`) | No construible | Edificios, regla 3; zonas, regla 6 |
| Huella sobre una subzona, un almacenamiento o un acopio, sobre la huella de un encargo sin terminar, sobre otro edificio, o sobre un camino, una pasarela bajo su tablero, un muro o una pared de roca (`huella_ocupada`, con la causa) | No construible | Edificios, regla 3 |
| Rectángulo con superficie menor que `superficie_min_m2` o lado fuera de `lado_min_m` y `lado_max_m` de su tipo (`medida_tipo`) | No construible | Edificios, regla 3 (decisión 7) |
| Desnivel de la huella mayor que `desnivel_max_huella_m` (`desnivel_huella`) | No construible | Edificios, regla 4 |
| Solape con otro edificio del mismo plano | No construible | Esta extensión, regla 44 |
| Material insuficiente | Construible con aviso (nota: no cuenta en la revalidación) | Base, regla 3 |
| Plano que no cambia nada | No construible | Base, regla 5 |

Colocar un edificio **nunca se rechaza por una zona de explotación**: sus celdas dejan de contar para ella mientras estén ocupadas (zonas, regla 14), y la herramienta lo muestra como el dato «las celdas bajo el edificio no contarán para la zona de explotación X». El agua, los montones y las plantas no son causa.

46. **Edificios: confirmar, cancelar, demoler y continuar** (`edificios`, reglas 3, 5, 12 y 15).
    - Confirmar envía **un comando de colocar por edificio**, con tipo, huella en celdas, zona y puerta (regla 27; los rechazos y el orden, en los casos límite). Al aplicarse nace Proyectado y se crea su encargo de obra, confirmado, de prioridad normal.
    - **Cancelar el último plano confirmado:** la acción de la base (regla 6), mientras el encargo no haya empezado; si no, su control se ve desactivado con el motivo. Cancelar un edificio empezado, **demoler**, y **continuar** un Inacabado se hacen desde su **ficha** (con el diálogo de lo que se recupera y las horas: `edificios`, F6), no con la herramienta: la herramienta no abre diálogos de demolición. (decisión del usuario, 2026-11-30: demoler y continuar son de la ficha del edificio, que ya los pide edificios; la herramienta solo coloca)
    - En el modo de validación (sin `construccion/obras`), el plano confirmado se aplica en el paso siguiente y no se puede cancelar (regla 8 de la base).
    - La marca «en cola» y «confirmado, sin empezar» de la base valen para los edificios, y «Bloqueado» solo si el dueño de la obra lo declara. Edificios no lo declara hoy: terraformación no puede pisar la huella de un encargo sin terminar (regla 11) y, si otro edificio quiere las mismas celdas, el que pierde en el orden se rechaza al aplicarse y vuelve como plano.

### Estados y transiciones

Cada herramienta nueva tiene los estados de la base (Sin plano, Dibujando, Plano, Seleccionando, Armado, Confirmando; base, «Estados de cada herramienta»), con estas diferencias:

| Herramienta | Diferencias |
|---|---|
| Acequias | «Dibujando» es el trazo de acequia, o el primer clic armado de un shaduf; «Seleccionando» es un punto del trazo (para su solera) o un trazo (para su tipo y pendiente). Compuerta y Pozo son un clic: pasan directamente de Plano a Plano |
| Zonas | «Dibujando» es el rectángulo o polígono en curso; «Seleccionando» es una zona o subzona (modo ampliar y reducir, borrar, tipo, nombre, asignar). Sin «Moviendo» (no hay nodos que mover) |
| Edificios | «Dibujando» es el rectángulo en curso; «Seleccionando» es un edificio del plano para cambiar medidas o puerta. Sin «Moviendo»: se redibuja |

**Plano confirmado** (lo guarda la simulación; la herramienta solo lo muestra):

| Herramienta | Estados que ve la herramienta |
|---|---|
| Acequias, edificios | Los de la base: En cola → Confirmado sin empezar → Empezado → Construido; Cancelado; Bloqueado (otra obra ajena deja el plano no construible antes de empezar). Para obras hidráulicas, los estados propios de cada obra (acequia: En obra, Operativa, Demolida; compuerta: Abierta, Media, Cerrada, Demolida; pozo: En obra, Con agua, Seco; shaduf: En obra, En marcha, Parado) son de `obras-hidraulicas`, se leen y se muestran en su ficha, y no los cambia la herramienta |
| Zonas | Solo En cola (hasta aplicarse, retirarse o rechazarse) y aplicado. No hay obra |

Un pozo Seco o un shaduf Parado **no son un estado de la herramienta ni llevan aviso** (`obras-hidraulicas`, estados; criterio del usuario): se ve en el mundo y en la ficha.

### Interacción con otros sistemas

| Sistema | Entra a la herramienta | Sale de la herramienta | Dueño |
|---|---|---|---|
| agua/obras-hidraulicas | Validación de la acequia, compuerta, pozo y shaduf; F1 (solera y volumen); F2, F3, F4; coste; ocupación de celdas; estados | Comandos: plano de acequias, compuertas, pozos y shadufs; cancelar | Obras hidráulicas: las reglas. Herramienta: cómo se muestran |
| agua/riego | `alcance_humedad_lateral_m` para la banda de la regla 36 | — | Riego (no impone nada; la herramienta lo enseña) |
| agua/hidrologia | Superficie del agua y lámina por celda de hoy; nivel V/V_max del tramo de acuífero; tramo de acuífero de una celda; `alcance_humedad_lateral_m`; `profundidad_visible_min_m`. No detecta cruces ni trata el agua como entidad | — | Hidrología |
| produccion/zonas | Validación de zonas, subzonas, explotación y Bosque; celdas inválidas y su causa; compatibilidad de asignaciones; capacidad por tamaño; tipos de `data/` | Comandos: delimitar, ampliar, reducir, borrar, etiquetar, asignar y retirar | Zonas |
| construccion/edificios | Validación de la huella y causas; tipos y paleta; aforo, plazas, puestos; costes por etapa; zócalo y desnivel | Comando de colocar (con puerta); cancelar | Edificios: la validación. Herramienta: el dibujo |
| construccion/obras | Si un plano ha empezado; aceptar o rechazar una cancelación; estado de tramos | — | Obras |
| mundo/terraformacion | Muros (conducto bajo el muro), huellas de encargo sin terminar, plantas y montones de la huella, acopio | Orden de no cambiar la columna de las dos celdas de una cara, salvo para un muro (propuesta 3) | Terraformación |
| logistica/caminos | Camino de tierra y pasarelas en celdas y caras | — | Caminos |
| interfaz/camara-y-controles | Teclas por acción y contexto; punto del suelo bajo el cursor; proyección | Lista de acciones nuevas | Cámara: la asignación. Herramienta: las acciones |
| interfaz/capas-de-informacion | Capas bajo la herramienta (regla 6 de capas); contorno de zonas (regla 43) | — | Capas |
| produccion/recursos-y-materiales | Existencias y lo reservable; IDs y unidades | — | Recursos |
| interfaz/avisos | Los avisos propios de zonas (edificio de trabajadores sin zona de explotación o agotada) y de obras | — | Avisos |
| interfaz/ciclo-de-luz | Marcas sin sombreado (regla 10 de ciclo de luz) | — | Ciclo de luz |

La herramienta es presentación: lee el estado y envía comandos. La validación y los costes de la vista previa los calcula la simulación (→ ADR: consulta sin cambiar el estado, ya abierto en la base).

## Fórmulas

Las reglas numéricas de construcción son de `agua/obras-hidraulicas` (F1–F4), `construccion/edificios` (F1–F6) y `produccion/zonas` (F1–F6) y se citan, no se repiten. Aquí solo hay dos cálculos propios, ambos de resolución:

### E1. Celdas de una forma de zona

`celdas(forma) = { c : centro(c) ∈ forma }` para un rectángulo o un polígono; la forma sin ninguna celda se descarta sin preguntar. Se ve en vivo y es lo que se envía (celdas, no la forma). La regla exacta de una celda cortada por el borde la fija ADR-0016 D5 (aprobado el 2026-12-02): cuenta el centro de la celda y, si cae justo sobre un borde, entra en el izquierdo o el superior y no en el derecho o el inferior, de modo que dos formas adyacentes nunca comparten ni dejan celdas.

### E2. Caras de un trazo de acequia

`caras(trazo)` = la secuencia de caras de una **cadena 4-conexa de celdas** que sigue la **curva** del trazo (rectas y arcos, regla 32), contada desde el lado alto, se haya dibujado en un sentido o en el otro: las caras son las que separan cada dos celdas consecutivas (ADR-0016 D5, aprobado el 2026-12-02, para el recorrido entre celdas), y **cada una de las n caras lleva una parte igual `T/n` del largo T del trazo**, que es la L de F1 de obras hidráulicas (ADR-0020, D2; decisión del usuario, 2026-12-03). No hay largo mínimo ni fusión de caras; si el trazo vuelve por la cara que acaba de cruzar, esa excursión no deja caras y su largo sigue contando en T. Resolución en la herramienta y misma que la simulación (el fantasma y la validación usan el mismo cálculo). **El enlace en diagonal sigue apagado:** una esquina se resuelve con sus dos caras.
## Casos límite

- **Trazo de acequia de un solo punto o sin caras** (por ejemplo, los dos puntos en la misma celda): se descarta sin preguntar al terminarlo, como un trazo de la base.
- **Curva libre cuya cadena vuelve a pasar por una cara que ya usa:** `cara_con_canal` en la segunda pasada (salvo la vuelta inmediata por la cara recién cruzada, que no deja caras; ver `caras(trazo)` en Fórmulas); si solo comparte la celda, es un nodo de unión.
- **Trazo de acequia que cruza una pasarela:** válido (el agua pasa bajo ella). **Que cruza un camino de tierra:** `cara_ocupada`, no construible (sin drenaje).
- **Trazo que atraviesa un río, un cauce o una zanja excavada:** válido; quedan dos acequias, una que vierte en el hueco y otra que sale de él (regla 32, boca); el perfil muestra la lámina de hoy como dato. El agua no es causa (regla 29).
- **Trazo con la solera sobre el agua de sus puntas:** válido y sin aviso; el surco se verá seco.
- **Cambia el agua mientras se dibuja:** la vista previa se recalcula con el estado actual; el agua cambia datos y notas, nunca la clase (regla 3 de la base).
- **Un edificio, camino o acopio aparece sobre una cara del plano antes de confirmar:** la revalidación (regla 4 de la base) detecta `cara_ocupada` y no se envía.
- **Dos acequias del mismo plano que se cruzan:** comparten la celda, no la cara: es un nodo de unión; si comparten cara, `cara_con_canal` en la segunda.
- **Shaduf con la toma sin lámina o con h sobre el máximo:** se coloca; se ve parado cuando se construya. Sin aviso (regla 35).
- **Pozo en una celda ya sembrada o con plantas:** válido; las plantas se retiran (el resumen las cuenta).
- **Compuerta en una cara de una acequia que se desmantela antes de aplicarse:** el comando se rechaza al aplicarse y el plano vuelve con el motivo.
- **Zona con una sola celda:** válida; con ninguna, se descarta. Las zonas no tienen superficie mínima (solo las subzonas, al delimitar).
- **Ampliar una zona con celdas de otra zona urbana:** las celdas se marcan `celda_de_otra_zona`; la parte es no construible; el jugador reduce la forma. No hay recorte automático.
- **Reducir una zona a trozos no contiguos:** válido (la contigüidad solo se exige al delimitar o ampliar).
- **Borrar una zona con contenido:** la acción está desactivada con lo que contiene; «retirar todo el contenido» solo retira subzonas, y los edificios se desmantelan con obras. Es un camino de dos pasos, no un diálogo único.
- **Edificio dibujado sobre el cauce, con agua o con plantas:** válido; el resumen cuenta las plantas y el edificio espera Bajo agua si procede. Sin aviso.
- **Edificio que cruza el borde de dos zonas urbanas:** `huella_fuera_de_zona`, con la celda que cae fuera.
- **Dos edificios de planos distintos que quieren la misma celda en el mismo paso:** gana el primero en el orden de `partida/tiempo`; el otro se rechaza al aplicarse y vuelve como plano.
- **Dos acciones sobre el mismo objeto del plano** (por ejemplo, cambiar el tipo y borrar una zona): la última entra como un paso nuevo de deshacer (regla 6 de la base).
- **Sin colonos o sin obras (modo de validación):** acequias y edificios se aplican en el paso siguiente y no se cancelan (regla 8 de la base).

## Dependencias

**La extensión depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| herramientas-de-trazado, base (aprobada) | Fuerte | Reglas comunes 1–9, tabla de validez, estados | — |
| agua/obras-hidraulicas (aprobada) | Fuerte | Reglas, F1–F4, validación y estados | — |
| produccion/zonas (aprobada) | Fuerte | Reglas, validación, tipos y comandos | — |
| construccion/edificios (aprobada) | Fuerte | Regla 3, F1–F6, tipos, validación | — |
| construccion/obras (aprobada) | Débil | Si un plano ha empezado; rechazo de cancelación | Modo de validación (base, regla 8) |
| agua/hidrologia (aprobada) | Débil | Lámina y superficie, nivel del acuífero, `alcance_humedad_lateral_m`, tramo | — |
| agua/riego (aprobada) | Débil | Regla 9 | — |
| mundo/terraformacion (aprobada) | Débil | Muros, plantas, montones, huellas | — |
| logistica/caminos (aprobada) | Débil | Camino y pasarelas en celdas y caras | — |
| interfaz/camara-y-controles (aprobada) | Fuerte | Acciones, contextos, proyección | — |
| interfaz/capas-de-informacion (aprobada) | Débil | Capas bajo la herramienta; contorno de zonas | Sin capa: solo la vista previa |
| interfaz/ciclo-de-luz (borrador) | Débil | Marcas sin sombreado | — |
| produccion/recursos-y-materiales (aprobada) | Débil | Existencias y lo reservable | — |
| interfaz/avisos (borrador) | Débil | Avisos de zonas y obras | — |

**Dependen de la extensión:** `interfaz/ayuda`. Obras hidráulicas, zonas y edificios ya la nombran como su extensión.

## Parámetros (van a data/)

La extensión añade cuatro, los pasos de los botones de la acequia; todos los demás son de otras especificaciones y se enlazan.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `paso_pendiente_trazado_m_por_m` | 0,001 | 0,0001–0,01 | Ajuste grueso de la pendiente | Muchos pasos para cambiarla | Regla 32; `pendiente_trazado_defecto` (rango 0–0,05) |
| `paso_ancho_acequia_m` | 0,1 | 0,01–0,2 | Pocos anchos entre 0,2 y 1 m | Muchos pasos para cambiarlo | Regla 32; rango de ancho del tipo |
| `paso_profundidad_acequia_m` | 0,1 | 0,01–0,2 | Pocos hondos entre 0,2 y 1 m | Muchos pasos para cambiarlo | Regla 32; rango de hondo del tipo |
| `paso_toma_acequia_m` | 0,05 | 0,01–0,2 | No se afina cuánta agua entra | Muchos pasos para cambiarla | Regla 32; `profundidad_toma_min_m` |

Se usan sin duplicarlos los de la base (`distancia_iman_px`, `distancia_iman_max_m`, `paso_altura_m`, `area_min_m2`, `tolerancia_geometrica_m`, `tolerancia_trazo_libre_m`, `paso_angulo_grados`, `paso_distancia_guia_m`, `captura_angulo_automatica_grados`, `longitud_visible_guia_m`, `activacion_automatica_perpendicular`, `metros_por_pixel_max_trazado`), de `agua/obras-hidraulicas` (`radio_curva_min_acequia_m`, por tipo: 2 m, rango 2–50 m; `pendiente_trazado_defecto`, los mínimos, máximos y valores por defecto de ancho y hondo, `profundidad_toma_min_m`, `profundidad_max_acequia_m`, `profundidad_pozo_m`, `nivel_pozo_seco_frac` (solo como dato de la ficha, nunca como causa), `altura_max_shaduf_m`, `altura_vertido_m`, `apertura_media`), de `agua/hidrologia` (`alcance_humedad_lateral_m`, `profundidad_visible_min_m`), de `produccion/zonas` (`m2_por_trabajador`, `superficie_minima_m2`, `m2_por_plaza`) y de `construccion/edificios` (`m2_por_plaza_vivienda`, `superficie_min_m2`, `lado_min_m`, `lado_max_m`, `desnivel_max_huella_m`).

## Requisitos visuales y sonoros

Mientras se use greybox, lo que cuenta es que se lea. Valen todos los requisitos de la base (plano translúcido, validez sin depender del color, patrones a escala de pantalla, respuesta, marcas de obra y no del mundo, sin sombreado, agua y nubes no tapan las marcas). Además:

- **Acequia en plano:** una banda del ancho elegido que **sigue la curva** dibujada (no la escalera de caras), sin flecha de sentido, con el icono de la compuerta si la hay y la **zona que ocupa** con su patrón (regla 36), siguiendo esa misma curva y sin casillas (D45). La humedad lateral, como banda translúcida más ancha y con su texto, solo con la herramienta abierta. El perfil no es una marca del mundo.
- **Pozo y shaduf en plano:** un icono propio por tipo en la celda (brocal; palanca) y, para el shaduf, una flecha de toma a descarga. La altura de elevación y la lámina de hoy en la toma son datos en texto.
- **Montón de tierra excavada:** la línea de la regla 32 al acopio previsto.
- **La rejilla nunca se ve** (D37, D45; 2026-12-13): contornos de zonas, sitios no válidos o excluidos, huellas y acequias siguen la forma dibujada, con los colores fundidos entre sí; nunca se dibujan casillas. La simulación sigue trabajando con celdas (causas, recuentos y reglas no cambian).
- **Zonas:** cada tipo de zona y de subzona con color, **patrón y texto**, nunca solo color; las zonas de explotación con patrón distinto del de las urbanas para leer las dos capas a la vez; el Bosque de difuntos con el suyo; las celdas «en retirada» con el patrón del almacenamiento; las celdas inválidas con rayado de no construible, icono de prohibido y su causa; las celdas que hoy no cuentan para una zona de explotación con su patrón propio, sin icono de prohibido. Todo en greybox: rectángulos y bordes.
- **Edificio en plano:** la huella con el icono de su tipo, la puerta marcada, el zócalo y las plantas y montones señalados como en terraformación, y la zona urbana a la que pertenece. Las celdas inválidas rayadas con su causa.
- **Marcas de obra, no del mundo:** «en cola» y «confirmado, sin empezar» de acequias y edificios se ven mientras la obra existe (base, regla 8); el plano de zonas en cola, solo con una herramienta abierta o la capa de zonas (regla 42). **Sin marcas persistentes de riego, de contorno de zona ni de plano** fuera de la herramienta y de la obra en curso.
- **Sin sombreado** (`interfaz/ciclo-de-luz`, regla 10): todo lo que dibujan las tres herramientas se dibuja sin sombreado, con oclusión (las no críticas), y no lo tapan el agua, la lluvia ni las nubes.
- **Lo que necesita la vista:** caras del trazo con solera, terreno, profundidad y ocupación; perfil muestreado; geometría de compuerta, pozo y shaduf; celdas de cada forma con su clase y causa; contornos de zonas con tipo y patrón; huellas con su clase, causa y datos (aforo, plazas, etapas, zócalo); plantas y montones de la huella; costes, existencias y balance; lámina y nivel de acuífero de hoy como dato. Todo lo calcula la simulación.
- **Respuesta:** como la base: geometría del fantasma en el mismo fotograma; validación y costes asíncronos con «calculando». Las celdas de una forma se recalculan al cambiar de celda bajo el cursor, no por fotograma.
- **Sonido:** colocar un punto de acequia, una compuerta, un pozo o un shaduf, delimitar una zona, colocar un edificio, una celda inválida, confirmar y deshacer, cada uno distinto y discreto; ninguno es la única señal. Lo especifica el sound-designer.

## Requisitos de interfaz

- **Selector de herramienta** con cinco herramientas y la marca de plano pendiente (regla 27). Dentro de cada una, subherramientas y opciones con el valor actual a la vista: ancho, hondo, toma y pendiente de la acequia (con botones), modo en planta, imán y guías; forma, modo, tipo y nombre en zonas; tipo y medidas en edificios.
- **Resumen del plano** fijo (regla 5 de la base) con estados vacío, calculando, error, lleno, y **botón de confirmar** con contador de problemas y avisos y «siguiente problema». Contenido por herramienta: acequias (longitud, caras, tierra excavada, profundidad máxima, material, trabajo, datos de hoy), zonas (celdas y m², contigüidad, capacidad por tamaño) y edificios (superficie, aforo/plazas/puestos, material y horas por etapa, zócalo, plantas y montones).
- **Perfil de solera** fijo junto al resumen, con los datos de las caras en texto (regla 36).
- **Campo numérico** de pendiente, ancho, hondo, toma, solera, medidas en celdas y nombre (las reglas de la base: foco, Intro, Esc, coma o punto).
- **Paletas** de tipos con color, patrón y texto (zonas y edificios) y de acequia, si hay más de un tipo.
- **Fichas** (de sus dueños): acequia, compuerta (con las tres aperturas y «quitar»), pozo, shaduf, edificio (demoler, continuar, cancelar, «crear zona»), zona y zona de explotación (paneles). La herramienta no las duplica y las abre con la selección o con un clic sin herramienta.
- **Diálogos:** los de la base (guardar con planos pendientes, descartar, cancelar un plano empezado). Ninguno nuevo en la extensión: el diálogo de demoler es de la ficha del edificio.
- **Mensajes breves** para los clics rechazados (regla 2 de la base y casos límite).
- Cada control muestra su acción y su atajo; cada acción tiene un control en pantalla. Todos los textos se pueden traducir, también los motivos con parámetros. Nada solo por color; alternativa a mantener pulsado (regla 28).

## Referencias cruzadas

| Especificación | Qué se usa | Sección |
|---|---|---|
| herramientas-de-trazado (base) | Reglas 1–9; 10 y 11 (modos en planta, imán, guías, fantasma); tabla de la regla 3; estados; requisitos visuales | Reglas 27–46 |
| ADR-0016 (aprobado) | D2, D3 (milímetros, trazos, curvas), D5 (E1, E2) | Reglas 30 y 32; E1, E2 |
| ADR-0020 (aprobado) | D2 (trazo a caras, reparto `T/n`, radio mínimo, comando), D5 (conducto) | Reglas 32; causas; E2 |
| agua/obras-hidraulicas | Reglas 1–8, 10, 13; F1–F4; casos límite 1, 8, 10, 14; parámetros | Reglas 31–36; causas; casos límite |
| agua/riego | Regla 9 (`alcance_humedad_lateral_m`); regla 2 (la celda baja ocupada) | Regla 36 |
| agua/hidrologia | `alcance_humedad_lateral_m`, `profundidad_visible_min_m`; nivel V/V_max; tramo de acuífero | Reglas 34–36 |
| produccion/zonas | Reglas 1–6, 11–17; F4; requisitos de interfaz | Reglas 37–43 |
| construccion/edificios | Reglas 3, 4, 5, 6, 12, 15; F1, F3, F4; requisitos de interfaz | Reglas 44–46 |
| construccion/obras | Regla 7 (bajo agua), regla 10 (demolición); si empezó | Reglas 27, 46 |
| mundo/terraformacion | Regla 5 (acopio), 11 (huellas), plantas y montones; conducto bajo muro | Reglas 32, 45 |
| interfaz/capas-de-informacion | Regla 6 (capas con herramienta), regla 7 (marcas) | Regla 43; interacción |
| interfaz/ciclo-de-luz | Regla 10 | Requisitos visuales |
| interfaz/camara-y-controles | Reglas 10, 15–19 | Regla 28 |

## Pendiente de arquitectura (→ ADR)

- **Resolución del trazo a caras** (E2): la herramienta usa el mismo cálculo que la simulación para el fantasma. El trazo libre, las rectas y los arcos son los de **ADR-0016 D3**; la cadena 4-conexa, **ADR-0016 D5** (enlace en diagonal apagado). **Resuelto en ADR-0020 D2:** el reparto `T/n`, giros y uniones, el radio mínimo, y que el comando de acequias lleva el trazo, el tipo, la pendiente, las soleras fijadas y la lista de caras resuelta (el manejador la comprueba).
- **Resolución de celdas de una forma** (E1) con el tamaño de celda del ADR del terreno. **Resuelto en ADR-0016 D5:** centro de la celda con regla de borde fija; el comando de zona lleva las celdas por tramos de fila.
- **Consulta de la vista previa** para tres tipos de plano más: una consulta pura por herramienta, con la misma coalescencia y marca «calculando» que la base. El perfil de solera y la lista de celdas inválidas son parte del resultado. **Resuelto en ADR-0016 D7 y D8:** la misma consulta que la base, con un evaluador por dueño del plano; el plano de acequias lleva en el comando la lista de caras ya resuelta, desde el lado alto (ADR-0020, nota del 2026-12-31).
- **Un plano de zonas o de acequias como un solo comando** frente a N comandos de edificios (regla 27): cómo se sella en la cola de `partida/tiempo`.
- **Comando de zona con celdas** (no con la forma): tamaño del comando en mapas grandes.
- **Dibujo de contornos de zonas** (malla, rejilla o textura de índice) y su presupuesto: es de zonas (→ ADR).
- **Forma dibujada a la vista** (D45, 2026-12-13): hoy el comando de zona lleva celdas (ADR-0016 D5) y no la forma; dónde se conserva la forma para dibujar contornos, sitios no válidos y acequias sin casillas, y cómo se funden los colores. Sin decidir.
- **Presentación y sus tests:** dónde viven el estado de cada herramienta, el historial y el modelo de vista (la pregunta ya abierta en la base; carpeta o proyecto nuevo: lo decide el usuario).

## Propuestas a especificaciones aprobadas

Esta extensión **no edita** ninguna aprobada. Lo que haría falta, para la principal (`/propagate-design-change`):

1. **`interfaz/herramientas-de-trazado` (base):** (a) la tabla de dependencias y la sección «Extensión» pasan a apuntar a este documento; (b) la regla 7 y los requisitos de interfaz hablan de «dos herramientas»: pasar a «las herramientas de trazado» cuando se apruebe la extensión; (c) la regla 4 (revalidación) debe incluir el nivel del acuífero, la lámina de la toma del shaduf y la profundidad del agua en una celda de acequia entre las notas de hoy. Sin cambio hasta que se apruebe la extensión.
2. **`interfaz/capas-de-informacion`, regla 6:** que la herramienta de edificios muestre al abrirse los contornos de las zonas urbanas, como la de zonas (regla 43).
3. **`mundo/terraformacion` (herramienta de terreno) y la base:** que la herramienta de terreno diga, al tocar la columna de una celda de una cara con acequia, que está bloqueada por una obra hidráulica (`obras-hidraulicas`, regla 3: se demuele antes). La base no lo nombra hoy.
4. **`agua/obras-hidraulicas`:** (a) fijar la separación máxima entre toma y descarga de un shaduf (regla 35); (b) decir si el pozo, la compuerta y el shaduf deben ocupar celda libre para colocarse (reglas 3 y 6 lo dan por hecho), cuál de las dos celdas de un shaduf queda ocupada (regla 3 solo habla de «la celda con un shaduf»), si la toma debe ser una celda de orilla (regla 8) o basta que la herramienta la deje colocar donde quiera, y que la descarga puede estar en la celda de arranque de una acequia sin chocar con la ocupación; (c) nombrar esta extensión como suya.
5. **`produccion/zonas`:** el «aviso del validador» (tamaño mínimo menor que `m2_por_plaza`) no es de la herramienta; zonas lo deja en su validación al arrancar.
6. **`interfaz/camara-y-controles`:** las acciones nuevas de la regla 28 (contextos y asignación por defecto). Aplicada: las de 2026-11-30 y, el 2026-12-03, las del trazado libre de la subherramienta Acequia (su regla 19).
7. **Mapa de sistemas y README:** la fila de la extensión pasa de `[Por diseñar]` a borrador; lo hace la principal.

## Partes aplazadas

- **Editar una acequia construida** (mover nodos, dividir, cambiar tipo): la acequia se demuele y se vuelve a trazar. Aplazado hasta que el playtest lo pida.
- **Editar nodos de una acequia del plano** (mover, añadir o borrar, como «Editar» de caminos): por ahora no (decisión del usuario, 2026-12-03).
- **Planta libre de edificios** (huellas no rectangulares): aplazada por edificios (D8); la regla 44 usa `huella` sin asumir rectángulo en el comando.
- **Copiar condiciones de una pila o zona a otra** (zonas, requisitos de interfaz; (P) en zonas): aplazado.
- **Túneles y cisternas** (obras hidráulicas, aplazados).
- **Reorientar la puerta de un edificio** después de colocarlo: no existe comando (edificios, decisión 9 b).
- **Pantalla global de trabajo:** no hay en el MVP (zonas).
- **Edición de zonas desde la capa:** la capa de zonas es solo de consulta.

## Preguntas abiertas

1. ~~¿Un cruce de muro con la solera **sobre** su coronación sigue siendo `conducto_no_admitido`?~~ Cerrada el 2026-12-31 (decisión del usuario): no. Con pared, la acequia puede correr por encima de un muro.
2. ~~¿La D37 alcanza a los planos que no son obra de terreno?~~ Cerrada el 2026-12-13 (D45, decisión del usuario, opción a): zonas, sitios no válidos y acequias siguen la forma dibujada, con los colores fundidos; la simulación sigue con celdas.
3. ~~Si el trazo cruza un hueco y salen dos acequias, ¿la toma ajustada vale también para la segunda?~~ Cerrada el 2026-12-31 (decisión del usuario): vale solo para la que tiene la punta alta del trazo; la otra toma a su hondo (regla 32).

Cerradas el 2026-12-29 (decisiones del usuario; [propuesta](../../../30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md)): ancho, hondo y toma con botones, pendiente 0 por defecto y dos acequias al cruzar un hueco (reglas 28, 31 y 32).

Cerrada con ADR-0020 (decisión del usuario, 2026-12-03): `radio_curva_min_acequia_m` = 2 m, rango 2–50 m (regla 32; Parámetros).

Cerradas por decisión del usuario el 2026-12-03: los tramos de camino sirven de referencia a las guías al trazar una acequia (regla 30); el código de causa `radio_curva_min`, en la clase «ajustada» (regla 32 y tabla de causas); y editar nodos de una acequia del plano, por ahora no («Partes aplazadas»).

El usuario aceptó las 16 decisiones recomendadas el 2026-11-30 (reglas 27, 30, 31, 32, 34, 35 ×2, 36, 37, 38 ×2, 40, 42, 44, 46 y la tabla de causas de acequias); constan como «decisión del usuario, 2026-11-30» en el texto. La decisión del 2026-12-03 (trazado libre) sustituye la parte de las reglas 30 y 32 que afectaba a la forma del trazo de acequia.
