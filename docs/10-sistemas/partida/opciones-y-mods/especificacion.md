---
titulo: Opciones y mods
sistema: partida/opciones-y-mods
estado: aprobado
fecha: 2026-12-07
relacionados: [docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md, docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/partida/inicio-y-fin/especificacion.md, docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md, docs/10-sistemas/interfaz/avisos/especificacion.md, docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md, docs/10-sistemas/interfaz/camara-y-controles/especificacion.md, docs/10-sistemas/mundo/clima/especificacion.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0021-modapi-y-mods.md, docs/10-sistemas/partida/guardado/especificacion.md, docs/40-decisiones/adr-0019-luz-sombras-y-entorno.md]
---

# Opciones y mods

## Resumen
Lo que el jugador ajusta fuera de la simulación: un **menú de opciones** (juego, controles, accesibilidad, gráficos, sonido) y un **gestor de mods** que lista, activa, ordena y comprueba los mods de datos, de recursos y de código. Las opciones son del jugador, no de la partida: no cambian el resultado de la simulación y no entran en el hash de estado. Los mods sí son de la partida: un guardado registra qué mods y qué versiones se usaron, y al cargar se comparan con los instalados. En el MVP entra solo lo que las especificaciones aprobadas ya piden a este subsistema (pausa automática, luz fija, alto contraste, patrón de las capas, reducir movimiento, volumen de los avisos, objetivo de fotogramas y el menú que los aloja); el resto queda en «Partes aplazadas».

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `Vertical slice (parte MVP: opciones que piden las aprobadas)` · Depende de: `partida/tiempo, interfaz/capas-de-informacion, interfaz/avisos, interfaz/ciclo-de-luz, interfaz/camara-y-controles, mundo/clima; débil: partida/guardado, partida/inicio-y-fin, produccion/recursos-y-materiales` · Pilares: `Condiciones, no órdenes; el estado del mundo se ve en el mundo (principio transversal)`

## Origen en la descripción
- Implícito (hallazgo M-6 de la revisión del árbol; aceptado por el usuario en `/map-systems`, 2026-11-21). Lo piden §4 «Transversal técnico» (mods de datos, de recursos y de código) y CLAUDE.md «Datos y mods»: los mods de código solo referencian `TheGrass.ModApi`; un mod envía comandos y no modifica el estado; un guardado registra los mods y sus versiones.
- §5 «Tiempo»: pausa y velocidades. La opción de pausa automática y la de luz fija las piden `partida/tiempo` y `interfaz/ciclo-de-luz`.
- Accesibilidad: `interfaz/capas-de-informacion` (regla 11), `interfaz/avisos`, `mundo/clima` e `interfaz/ciclo-de-luz` piden alto contraste, patrón, «reducir movimiento» y volumen.

## Visión general
Este subsistema es una **pantalla y un archivo de ajustes**; no simula nada. Cada opción es un interruptor, un selector o un deslizador que otro sistema **lee** para decidir cómo se muestra o cómo se presenta algo. Quien posee la regla es el sistema que la usa (tiempo posee la pausa automática, ciclo de luz posee el tránsito de la luz fija); este subsistema posee **dónde se cambia, qué dice la casilla, cuál es el valor por defecto y dónde se guarda**.

El gestor de mods es la otra mitad: dice qué mods hay, cuáles están activos, en qué orden se cargan y si son compatibles con esta versión del juego y entre sí. Es lo que el jugador ve; el formato de los mods, su carga y el aislamiento de los de código van a arquitectura (R-07).

## Fantasía del jugador
Abre el menú y lo deja a su gusto sin que el valle se entere: más contraste, menos movimiento, la luz quieta, avisos más bajos. Si instala un mod, lo ve en una lista clara, sabe qué toca (datos, recursos o código), en qué orden se carga y qué pasa al cargar una partida hecha con otros mods. Nada se hace a escondidas.

## Diseño detallado
### Reglas
1. **Dónde se abre.** El menú de opciones se abre desde el menú principal y, en partida, desde el menú de pausa (Esc sin nada que soltar; `interfaz/camara-y-controles`, que lo deja provisional). Es el mismo menú en los dos sitios; en el menú principal no hay partida en marcha. (Decisión del usuario, 2026-11-30: un solo menú, dos entradas; el menú de pausa en sí es de camara-y-controles.)
2. **El menú en partida pausa el tiempo.** Abrir el menú en partida pide a `partida/tiempo` pasar a En pausa (Pausar); cerrarlo **no** reanuda: el jugador reanuda como siempre. Así todo cambio hecho desde el menú es un cambio en pausa (ciclo de luz, caso 18), y no se aplican pausas automáticas ni guardas durante él. (Decisión del usuario, 2026-11-30: el menú pausa; cerrar no reanuda.)
3. **Las opciones son del jugador, no de la partida.** Se guardan en un archivo de ajustes del jugador (por instalación) y valen para todas las partidas. No se guardan con la partida, no entran en el hash de estado y no cambian el resultado de la simulación con la misma semilla. Excepción: los **mods activos** (regla 14), que sí se registran en el guardado.
4. **Aplicación inmediata.** Cada opción se aplica al cambiarla, en el menú principal y en partida, salvo que su dueño diga otra cosa (la luz fija se aplica al reanudar; regla 9). El menú se puede usar con ratón, teclado y mando, y todo texto es traducible.
5. **Valores por defecto en `data/`.** El valor inicial de cada opción vive en `data/` (parámetros). Un botón «Restablecer» por sección devuelve sus opciones al valor por defecto, con confirmación. En la sección «Juego», «Restablecer» también devuelve el **Idioma** al por defecto y borra el ajuste guardado (regla 27; `interfaz/idioma-y-textos`, regla 2).
6. **Las opciones se leen por nombre.** Cada opción tiene un identificador estable de texto; un mod puede registrar opciones propias (regla 17), con el mismo formato. Un valor guardado que ya no existe (opción retirada) se ignora sin error; una opción nueva toma su valor por defecto.
7. **Pausa automática** (la regla es de `partida/tiempo`, regla 9). Interruptor «Pausar al aparecer un aviso crítico», activo por defecto. Desactivado, los avisos críticos se anuncian igual y con la misma prominencia, y no pausan (`interfaz/avisos`, sección E). Se puede cambiar en cualquier momento.
8. **Velocidad.** No hay opción de velocidad inicial ni de velocidades personalizadas: las velocidades (0,1x, 0,25x, 1x, 5x, 50x) y la de arranque (1x) son de `partida/tiempo`. Las teclas de velocidad se reasignan como cualquier acción (regla 15). El modo «Ritmo adaptativo» (`interfaz/camara-y-controles`, regla 21) conserva su interruptor propio, que también se ofrece en el menú, en «Juego». (Decisión del usuario, 2026-11-30: sin opción de velocidad; el ritmo adaptativo se refleja en el menú.)
9. **Luz fija** (la regla es de `interfaz/ciclo-de-luz`, reglas 8 y 9). Casilla «Luz fija», desactivada por defecto. Decisiones de este subsistema, pedidas por ciclo de luz:
   - La casilla muestra el estado actual y, si ciclo de luz publica que está en enfriamiento, «un momento» con el tiempo que le queda (`enfriamiento_luz_fija_s`, dueño ciclo de luz). Mientras tanto no acepta cambios.
   - Con un cambio hecho en pausa dice «se aplica al reanudar»; si coincide con el enfriamiento, muestra las dos frases a la vez («un momento» y «se aplica al reanudar»). En el menú principal, sin partida en marcha, dice «se aplica al cargar».
   - El jugador no elige la hora de la luz fija (ciclo de luz, regla 12).
   - **Mensaje al cargar** (ciclo de luz, regla 9): si ciclo de luz publica al cargar que la luz empieza fija o sin transitorio, este subsistema muestra una frase llana («La luz empieza en su sitio; el sol no hace tránsito») con un detalle técnico plegado; sin avisos ni órdenes. El texto exacto lo fija el ux-designer. (Decisión del usuario, 2026-11-30: frase llana más detalle plegado; la condición de mostrarlo es la que publique ciclo de luz.)
10. **Alto contraste** (propuesta 3 de `interfaz/capas-de-informacion`). Selector «Paleta» con dos valores: «Por defecto» y «Alto contraste».
    - Alto contraste cambia **la paleta de la interfaz y de las vistas de las capas de información**: texto, fondos de leyenda y cuadro del cursor, marcas de avisos e iconos y las clases de cada vista de relleno y de contorno. También rige para **el panel del colono y la lista de colonos** (`interfaz/capas-de-informacion/panel-del-colono.md`: texto, fondos, barras y símbolos de estado, filas resaltadas y contornos de foco) y para las pantallas de creación y de final (`partida/inicio-y-fin/pantallas.md`) (propuesta 8 del panel del colono; cambio admin 2026-11-30). **No cambia** los colores del mundo (terreno, agua, vegetación, colonos, luz): el estado del mundo se ve en el mundo (principio transversal).
    - Requisitos mínimos (los fija con captura el ux-designer; aquí, los umbrales): contraste de texto de al menos `contraste_texto_alto_min` (7:1, WCAG 2.1 AAA) y de los símbolos y bordes de al menos `contraste_simbolo_alto_min` (3:1); dos clases contiguas de una vista se distinguen en protanopia, deuteranopia y tritanopia con una diferencia de color mayor que la de la paleta por defecto (`delta_color_min_cvd` del valor por defecto, ×`factor_delta_cvd_alto`); cada clase sigue llevando su patrón y su texto (nunca solo color).
    - Se aplica al instante, también con el juego corriendo, y no cambia ninguna lectura: toda la información que hay en la paleta por defecto está en la de alto contraste.
    - Un mod que añade vistas, avisos o iconos tiene que aportar la variante de alto contraste o queda marcado «sin alto contraste» en el gestor (regla 22) y usa la paleta por defecto.
11. **Patrón de las capas.** Interruptor «Mostrar patrones en las vistas de capas», activo por defecto (decisión del usuario, 2026-11-30, en capas de información). Desactivado, las clases se siguen distinguiendo por luminosidad y el cuadro del cursor da el texto; con la paleta de alto contraste el patrón sigue la opción. La casilla describe lo que hace, sin recomendaciones.
12. **Reducir movimiento.** Interruptor, desactivado por defecto, que atenúa el movimiento **de presentación** que no es información. Cada señal tiene su versión fija con la opción activa (la fija el art-director con captura, y las señales se siguen leyendo; `mundo/clima`):
    - lluvia, reverberación, polvo y movimiento de la vegetación con el viento (clima);
    - transiciones animadas de la interfaz (paneles, leyenda, indicadores), incluidas las del panel del colono, el plegado de sus secciones y la lista de colonos (propuesta 8 del panel del colono; el resalte de la fila y del enlace es un contorno estático con o sin la opción);
    - flechas de flujo de las capas (ya estáticas en el MVP) y cualquier animación futura;
    - saltos de cámara a un aviso o a un colono (se hacen directos, sin deslizamiento). (Decisión del usuario, 2026-11-30: la cámara salta sin deslizar con la opción activa; se lleva a camara-y-controles como propuesta.)
    No afecta a la simulación: los colonos, el agua y los árboles se mueven igual. El filtro contra el parpadeo y el límite de 3 destellos por segundo (WCAG) rigen siempre, con o sin la opción.
13. **Sonido.** Deslizadores de volumen: **general**, **avisos**, **ambiente** y **música** (cuando exista), y un interruptor «Silenciar». Ningún sonido es la única señal de un aviso (`interfaz/avisos`), así que silenciar no oculta información. Cada volumen es el valor que fija el jugador, sin mínimo forzado. (Decisión del usuario, 2026-11-30: cuatro volúmenes y silenciar; sin mínimo forzado.) En el MVP solo existen **general** y **avisos**.
14. **Gestor de mods: la lista.** Muestra para cada mod instalado: nombre, autor, versión, **tipo** (datos, recursos o código; puede ser varios), versión de `TheGrass.ModApi` que exige, estado (Activo, Desactivado, Con error, Incompatible), y su descripción. Los mods se descubren en la carpeta de mods del jugador (la ruta es de arquitectura). El jugador puede abrir el detalle de un mod: qué IDs de contenido añade o cambia, qué acciones o teclas registra, qué opciones registra y qué mods necesita.
15. **Activar, desactivar y ordenar.** El jugador activa o desactiva cada mod con un interruptor y los **ordena** arrastrando (o con subir/bajar, para teclado y mando). El orden es el de carga: un mod posterior puede sobreescribir los datos de uno anterior (F2). La lista activa y su orden se guardan en el archivo de ajustes del jugador **y** se registran en cada guardado (regla 19).
16. **Cuándo se cambian los mods.** Solo desde el menú principal, sin partida en marcha: los cambios valen para la partida que se cree o se cargue después. La pantalla de creación no ofrece mods ni parámetros (`partida/inicio-y-fin/pantallas.md`, D19): crea con los mods activos en ese momento, que se ven en el gestor. En partida el gestor se ve en modo de lectura (qué mods tiene esa partida) y no deja cambiarlos. Si cambia el `.pck` de un mod que ya se montó desde que se abrió el juego (mod actualizado sin cerrarlo), el gestor dice que ese cambio vale al reiniciar el juego (ADR-0021, D10). (Decisión del usuario, 2026-11-30: mods solo editables en el menú principal; en partida, solo lectura.)
17. **Qué puede aportar un mod que el jugador ve.** Contenido en `data/` (edificios, cultivos, recursos, materiales; con IDs estables de texto: `produccion/recursos-y-materiales`), acciones y teclas (con la validación de conflictos de `interfaz/camara-y-controles`, regla 16), opciones propias (regla 6) y variantes de paleta (regla 10). Un mod no modifica el estado: **envía comandos** como el jugador (CLAUDE.md). El gestor no ofrece nada que permita a un mod tocar el estado.
18. **Validación al activar.** Al activar un mod, o al arrancar con mods activos, se valida: (1) su manifiesto y su versión de ModApi (F1); (2) sus dependencias (otros mods necesarios y su orden); (3) sus datos contra el esquema de `data/` (CLAUDE.md: los datos se validan al arrancar); (4) los conflictos con otros mods activos (misma ID de contenido definida dos veces, misma tecla en el mismo contexto). Un mod cuyo `.pck` lleva scripts (`.gd`, `.gdc`, `.cs`, `.gdextension`) o librerías nativas se rechaza: queda **Con error**, con la ruta que falla (ADR-0021, D10). Un mod que no pasa queda **Con error** o **Incompatible** y no se activa; el detalle dice qué falla y dónde, en llano. Los datos base inválidos bloquean crear partida (`partida/inicio-y-fin`, regla 4.1).
19. **Qué registra un guardado.** El guardado registra, por cada mod activo, su **ID estable**, su **versión** y su **huella de contenido**, además del **orden de carga** (CLAUDE.md; ADR-0012, D3). La huella por mod la fija ADR-0021 (D9): una huella de los bytes de los archivos que el juego carga del mod, así que cualquier cambio en ellos, aunque sea un comentario, la cambia. Para el conjunto cargado, el guardado anota además el hash de `data/`. El formato del archivo es de ADR-0012; las ranuras, los metadatos y el resto de la gestión de guardados son de `partida/guardado`. Aquí solo se fija **qué ve el jugador** al cargar (regla 20).
20. **Cargar una partida con mods distintos o que no se puede cargar** (el jugador ve estos casos antes de entrar; son condiciones, no órdenes). Primero, los mods:
    | Caso | Qué dice el diálogo | Qué puede elegir el jugador |
    |---|---|---|
    | Mismos mods, mismas versiones y mismas huellas | Nada | Entrar |
    | Falta un mod que usó la partida | «Falta el mod X versión Y» | Cancelar. No se puede entrar |
    | Mod instalado con versión distinta, mismo mayor | «X: la partida usó la versión A; está instalada la B» | Entrar con la instalada (queda anotada en el guardado al volver a guardar) o cancelar |
    | Mod instalado con la misma versión y contenido distinto (huella; ADR-0021, D9) | «X: el contenido del mod ha cambiado desde que se guardó» | Entrar con el instalado (queda anotado en el guardado al volver a guardar) o cancelar |
    | Mod instalado con otro mayor | «X: versión incompatible» | Cancelar |
    | Hay mods activos que la partida no usó | «Estos mods activos no estaban en la partida: …» | Entrar **sin ellos** (se desactivan para esa partida y no cambian el ajuste del jugador) o cancelar |
    | Orden de carga distinto | «El orden de carga es otro» | Entrar con el orden de la partida |
    | Mod con error o incompatible con esta versión del juego | El detalle de la regla 18 | Cancelar |
    En todos los casos se usa el orden y el conjunto de mods **del guardado**, salvo la versión instalada del mismo mayor. (Decisión del usuario, 2026-11-30: falta o mayor distinto bloquea; versión menor distinta avisa y deja; extras se ignoran para esa partida.)

    Si con los mismos mods el hash de `data/` difiere del guardado (versión menor distinta de un mod o datos del juego actualizados), se avisa y se puede entrar o cancelar; al entrar rigen los valores actuales y el guardado siguiente anota el hash y las versiones nuevas (ADR-0012, D3 y D12).

    Segundo, el propio guardado. Estos seis casos **rechazan la carga** antes de entrar; la partida en curso, si la hay, no se toca y no existe la carga parcial (ADR-0012, D6, D10, D11, D13 y D14):
    | Caso | Qué dice el mensaje | Detalle plegado | Qué puede elegir el jugador |
    |---|---|---|---|
    | Guardado de una versión más nueva del juego (formato del archivo o de una de sus secciones) | «Esta partida se guardó con una versión más nueva del juego» | Versión del juego del guardado, y formato o sección que no se reconoce | Cancelar |
    | Archivo dañado o truncado (cabecera, índice o un bloque que no coincide con su xxHash64; también una importación que no valida o un hash final distinto) | «El archivo de esta partida está dañado» | Sección afectada, si se puede saber, y comprobación que falló | Cancelar |
    | Falta contenido: un ID del guardado no existe con los mods cargados y no tiene alias de migración | «Falta contenido que esta partida usa» | Lista de los IDs que faltan y sistema que usa cada uno | Cancelar |
    | Valle no reconstruible: la versión del generador o el hash del valle difieren y el guardado no lleva instantánea de respaldo | «El valle de esta partida no se puede reconstruir con esta versión» | Versión del generador y hash del valle, guardados y actuales | Cancelar |
    | Guardado de una versión anterior que ya no se admite (`partida/guardado`, regla 25) | «Esta partida se guardó con una versión anterior que ya no se puede cargar» | Versión del juego del guardado | Cancelar |
    | El archivo ya no está o no se puede leer: borrado o movido desde fuera, o sin permiso (`partida/guardado`, regla 25) | «No se puede leer este archivo» | Causa | Cancelar |

    - Un ID renombrado con alias de migración no es «falta contenido». No se inventa un sustituto ni se borra nada.
    - Si la versión del generador o el hash del valle difieren pero hay instantánea de respaldo, el valle se carga de ella.
    - Un daño que solo afecta a lo que no cambia la simulación no rechaza la carga: con los datos de presentación dañados se entra con la cámara por defecto, la lista de avisos se rehace con los avisos vivos (como visitados) y el historial empieza vacío (`partida/guardado`, caso 13; ADR-0022, D6); con el registro de órdenes dañado se entra con el registro vacío desde ese momento y se dice.
    - Una **versión menor distinta de un mod**, o un contenido distinto con la misma versión, se admite en general (tabla de mods), pero **bloquea la carga** si deja un ID ausente o cambia el valle sin que haya instantánea de respaldo: entonces rige el caso correspondiente de esta tabla, aunque el jugador ya haya elegido entrar con lo instalado.
    - Cada mensaje es una frase llana con el detalle técnico plegado, como el mensaje al cargar de la regla 9; describe lo que ocurre, sin predicciones ni órdenes. El texto exacto lo fija el ux-designer.
21. **Estado de los mods en partida.** Mientras corre la partida, el gestor muestra los mods activos y su versión; no hay enciende/apaga. Si un mod de código falla en ejecución (excepción o presupuesto de operaciones excedido), el fallo se presenta como un aviso informativo con el nombre del mod (nunca como crítico ni como pausa automática; tipo `fallo_de_mod` de `interfaz/avisos`), y los comandos y avisos de esa llamada se descartan sin cambiar el estado. No hay suspensión: el mod recibe la llamada siguiente con normalidad. El **tiempo** que tarda un mod no descarta nada ni genera avisos: es un dato que el gestor muestra junto a cada mod activo, como hechos (llamadas, fallos del día, tiempo máximo y medio, y llamadas por encima de `aviso_tiempo_llamada_ms`). Si un paso lleva más de `mod_sin_respuesta_s` dentro de una llamada a un mod, el juego lo dice con el nombre del mod y ofrece cerrar el juego. (Decisión del usuario, 2026-11-30: fallo de un mod = aviso informativo, comandos descartados; ADR-0021, D8, decisión del usuario del 2026-12-03.)
22. **Marcas de compatibilidad en la lista.** Cada mod muestra, si aplica: «sin alto contraste» (regla 10), «añade teclas» (regla 17), «cambia contenido existente» (sobreescribe IDs de otro mod o del juego), «ejecuta código» y «requiere: …». Son hechos del manifiesto, no valoraciones. Además, si la inspección del ensamblado de un mod de código lo detecta, el **detalle del mod** avisa: «usa reloj, azar o coma flotante propios: su partida puede no reproducirse igual». Es un aviso, no bloquea la activación (ADR-0021, D3). Además, si un mod aporta textos o idiomas y tiene fallos de textos (archivo mal formado, entrada descartada, nombre sin género heredado, ciclo de respaldo), su fila lleva una **marca de advertencia** y el detalle de esos fallos sale al pasar el cursor; en la partida se usa el texto de respaldo, sin diálogos (`interfaz/idioma-y-textos`, regla 14 y casos 3, 4, 6, 7 y 16).
23. **Confianza en mods de código.** Los mods de código ejecutan ensamblados C#. Al activar uno por primera vez, el gestor muestra una confirmación que dice qué es («este mod ejecuta código en tu equipo») y qué referencia (solo `TheGrass.ModApi`). Sin confirmar, no se activa. Sin lista de «seguros»: el juego no certifica mods. (Decisión del usuario, 2026-11-30: confirmación una vez por mod y versión mayor.)
24. **Controles** (en el MVP, solo lectura). Una sección muestra la asignación por defecto, agrupada por contexto, con la tecla de cada acción (de `data/`). **Reasignar** (cambiar una tecla o un botón) es de la fase posterior; mientras no exista, no hay pantalla de reasignación (`camara-y-controles`, regla 17; CA-32b). Su diseño, ya decidido, para cuando llegue: una acción, una asignación por contexto; un conflicto se muestra y no se aplica; las acciones se resuelven por su nombre en cada entrada, así que un cambio actúa desde la entrada siguiente; cambiar a mitad de un trazo no cancela el trazo (herramientas de trazado, caso diferido).
25. **Gráficos** (aplazado, con las líneas ya fijadas, salvo el objetivo de fotogramas de la regla 28, que abre la sección en el MVP). Calidad de las sombras, distancia de visión, resolución de render, pantalla completa, VSync y límite de fotogramas. Los valores de calidad no pueden cambiar lo que el jugador **lee** (los estados críticos, el agua y los colonos se ven con cualquier calidad; `interfaz/ciclo-de-luz`, regla 10). Dependen del spike R-06 (equipo de referencia).
26. **Guardado automático** (la regla es de `partida/guardado`, reglas 13 a 16). Interruptor «Guardado automático» en la sección «Juego», activado por defecto (`autoguardado_activo_defecto`, dueño guardado). Es una opción del jugador (regla 3): no se guarda con la partida. Desactivarlo no borra los automáticos que ya existen. En el MVP no se eligen aquí el intervalo ni el número de ranuras.
27. **Idioma** (la regla es de `interfaz/idioma-y-textos`, reglas 2, 3 y 15). Fila «Idioma» en la sección «Juego»: un selector con los idiomas instalados, cada uno escrito en su propio nombre («English», «Español»), también los que traen los mods activos. El cambio es inmediato (regla 4), se guarda en el archivo de ajustes del jugador (regla 3: por instalación, fuera de la partida y del hash) y no cambia el resultado de la simulación. Sin ajuste guardado rige el idioma por defecto de idioma-y-textos (regla 3). Si el idioma guardado ya no existe, se usa el por defecto sin borrar el ajuste (regla 15 de idioma-y-textos). «Restablecer» de la sección devuelve el idioma al por defecto y borra el ajuste guardado.
28. **Objetivo de fotogramas** (decisiones del usuario, 2026-12-07, R18 y R24; lo piden ADR-0017 D11 y ADR-0019 D6). Fila «Objetivo de fotogramas» en la sección «Gráficos», desde el MVP: un selector con **30 o 60** fps. En el primer arranque, sin ajuste guardado, el juego **mide unos segundos de fotogramas** y propone el valor según esa medida; si no se puede medir, propone **60** (`target_fps_default`). El jugador lo puede cambiar cuando quiera y el cambio es inmediato (regla 4). «Restablecer» de «Gráficos» vuelve al **valor detectado** en ese primer arranque, o a 60 si no hay ninguno. De él salen los umbrales de la degradación del render (ADR-0019 D6) y el presupuesto del agua por fotograma (R16): en un equipo débil el agua va más lenta, pero se pierde tiempo real, no pasos, así que el resultado de la simulación no cambia (regla 3). No es el límite de fotogramas de la regla 25.

### Estados y transiciones
Estado de una opción: **Valor por defecto** → **Valor del jugador** (al cambiarla) → **Valor por defecto** (al restablecer). Casilla especial de la luz fija: Libre → En enfriamiento (tras aceptar un cambio) → Libre (pasado `enfriamiento_luz_fija_s`), con la marca «se aplica al reanudar/cargar» mientras haya un cambio sin aplicar.

Estado de un mod: **Desactivado** ↔ **Activo** (solo en el menú principal), con dos estados de bloqueo: **Con error** (falla la validación de datos o de manifiesto) e **Incompatible** (versión de ModApi o conflicto). De Con error o Incompatible se vuelve a Desactivado cuando el jugador corrige o actualiza el mod y se revalida.

### Interacción con otros sistemas
| Sistema | Qué lee de aquí | Qué da aquí |
|---|---|---|
| partida/tiempo | Opción de pausa automática; orden de Pausar al abrir el menú | Estado de tiempo; enfriamiento de la pausa |
| interfaz/ciclo-de-luz | Opción de luz fija; textos de la casilla; mensaje al cargar | Si la casilla está en enfriamiento y cuánto le queda; la condición del mensaje |
| interfaz/capas-de-informacion | Paleta, patrón y reducir movimiento | Listas de clases y de paletas por vista; `delta_color_min_cvd` |
| Render y agua (ADR-0019 D6; ADR-0017 D11) | Objetivo de fotogramas (regla 28) | — |
| interfaz/avisos | Volumen de los avisos, pausa automática | Aviso informativo del fallo de un mod |
| interfaz/camara-y-controles | Asignación por defecto (lectura); opciones de cámara (aplazadas) | Acciones y teclas de los mods; validación de conflictos |
| mundo/clima | Reducir movimiento | Lista de señales de movimiento |
| partida/inicio-y-fin (pantallas.md) | Mods activos al crear la partida; la creación no los elige | Pantalla de creación y menú principal (enlace, sin duplicar) |
| partida/guardado | Registro de mods, versiones y huellas al guardar y al cargar; opción «Guardado automático» | Gestión de los guardados y momento en que se abren los diálogos de carga (el formato es de ADR-0012) |

## Fórmulas
### F1. Compatibilidad de versión con ModApi
Intención de diseño: la política definitiva de versionado de `TheGrass.ModApi` la fija el ADR (ver «Pendiente de arquitectura»); esta fórmula es lo que el jugador debe poder esperar. Un mod declara `modapi_min` y `modapi_max_excl`. Con `V` la versión de ModApi del juego (MAYOR.MENOR.PARCHE): **compatible** si `modapi_min ≤ V < modapi_max_excl`; **incompatible** si no. Sin `modapi_max_excl`, se toma `modapi_min.mayor + 1`. El mayor distinto es siempre incompatible; el menor y el parche posteriores a `modapi_min` son compatibles (versionado semántico: ModApi solo añade en menores).
**Ejemplo:** V = 1.3.0; mod con min 1.1.0 y sin max → rango [1.1.0, 2.0.0) → compatible. Mod con min 2.0.0 → incompatible. V = 1.0.0 con mod con min 1.1.0 → incompatible (el mod pide más de lo que hay).

### F2. Orden de carga y sobreescritura
El orden es una lista `o₁ … oₙ` de los mods activos. Se **respeta primero** las dependencias (`A requiere B` ⇒ B antes que A); en lo demás manda el orden que el jugador fijó. Si el orden del jugador viola una dependencia, el gestor lo corrige moviendo el mínimo de mods (el dependiente se coloca justo después de su dependencia) y lo dice. Si hay un ciclo de dependencias, ambos quedan Incompatibles. Para una misma ID, el valor final es el del **último** mod que la define; el gestor lo marca «cambia contenido existente» (regla 22).
**Ejemplo:** activos [C, A, B], A requiere B ⇒ orden efectivo [C, B, A].

### F3. Contraste (alto contraste)
Razón de contraste WCAG 2.1: `(L₁ + 0,05) / (L₂ + 0,05)` con `L₁ ≥ L₂` luminancias relativas (0–1). Texto en alto contraste: razón ≥ `contraste_texto_alto_min`; símbolos y bordes: ≥ `contraste_simbolo_alto_min`.
**Ejemplo:** blanco (L = 1) sobre gris con L = 0,0 ⇒ 21:1; blanco sobre gris oscuro L = 0,0425 ⇒ 1,05 / 0,0925 ≈ 11,4:1 (cumple 7:1); blanco sobre gris L = 0,2 ⇒ 1,05 / 0,25 = 4,2:1 (no cumple 7:1; sí cumpliría el 3:1 de símbolos).

## Casos límite
1. **Archivo de ajustes ausente, ilegible o de otra versión:** se usan los valores por defecto y se dice «No se pudieron leer tus ajustes; se usan los de fábrica»; el archivo roto no se borra. Un valor fuera de rango se lleva al valor por defecto de esa opción.
2. **Cambiar la luz fija dos veces en menos de `enfriamiento_luz_fija_s`:** el segundo cambio no se acepta y la casilla lo dice con «un momento» (regla 9; ciclo de luz, caso 8).
3. **Cambiar la luz fija en el menú principal:** dice «se aplica al cargar» y no hay enfriamiento visible hasta que haya partida.
4. **Alto contraste con un mod que no aporta variante:** ese contenido usa la paleta por defecto y el gestor lo marca (regla 22); no se bloquea nada.
5. **Mod con la misma ID que el juego base:** se marca «cambia contenido existente»; no es error. Dos mods que definen la misma ID y el mismo orden relativo ambiguo: manda el orden del jugador (F2).
6. **Tecla de un mod que choca con otra:** el mod queda Incompatible con ese conflicto nombrado (regla 18). El jugador no puede aceptarlo desde aquí en el MVP.
7. **Desactivar un mod del que depende otro activo:** el gestor lo impide y dice cuál depende de él (regla 18).
8. **Eliminar un mod instalado con una partida guardada que lo usa:** la lista deja de mostrarlo; al cargar la partida, aplica la fila «Falta un mod» de la regla 20.
9. **Cargar una partida de una versión del juego con otro ModApi mayor:** los mods de código y de datos se revalidan (F1); los incompatibles bloquean la carga con el motivo.
10. **Volumen en cero:** los avisos críticos siguen anunciándose con su texto y marca; el sonido no es la única señal.
11. **Abrir el menú con una pausa automática en curso:** el estado sigue siendo En pausa automática; al cerrar el menú se conserva, junto con la guarda y los causantes del indicador (tiempo, regla 9).
12. **Abrir el menú con el tiempo Detenido (creación):** no pide ninguna pausa; no hay partida jugable.
13. **Mensaje al cargar con luz fija y archivo de ajustes con luz fija activa pero la partida no la tiene:** gana el ajuste del jugador (es una opción del jugador, regla 3); el mensaje de la regla 9 informa.
14. **Teclas de las opciones (accesibilidad) con el foco en el menú:** Tab y Mayús+Tab recorren los controles; Esc cierra el diálogo sin deshacer los cambios ya aplicados (cada cambio es inmediato; regla 4).
15. **Dos jugadores en el mismo equipo:** un solo archivo de ajustes por instalación; los perfiles múltiples quedan fuera del MVP.

## Dependencias
| Sistema | Tipo | Qué usa este subsistema | Qué le da | Estado |
|---|---|---|---|---|
| partida/tiempo | Fuerte | Pausar al abrir el menú; la regla de la pausa automática | Opción de pausa automática y de luz fija | Aprobada |
| interfaz/capas-de-informacion | Fuerte | Reglas 10, 11 y 12 de accesibilidad | Paleta, patrón y reducir movimiento (propuesta 3) | Aprobada |
| interfaz/avisos | Fuerte | Pausa automática desactivada; aviso informativo de fallo de mod | Volumen de avisos | Aprobada |
| interfaz/ciclo-de-luz | Fuerte | Enfriamiento y condición del mensaje; reglas 8 y 9 | Casilla de luz fija, textos y mensaje al cargar | Aprobada |
| interfaz/camara-y-controles | Débil | Asignación por defecto; menú de Esc; reglas 16 y 17 | Reasignación (aplazada); menú de opciones | Aprobada |
| mundo/clima | Débil | Lista de señales de movimiento | Opción reducir movimiento | Aprobada |
| partida/inicio-y-fin | Débil | Mods activos al crear | — | Aprobada |
| produccion/recursos-y-materiales | Débil | IDs estables; recursos añadidos por mods | — | Aprobada |
| colonos/atributos-y-habilidades | Débil | Listas y parámetros que los mods pueden cambiar | — | Aprobada |
| partida/guardado | Débil | Regla de la opción «Guardado automático»; metadatos, lista y momento de la carga | Registro de mods y versiones; qué ve el jugador al cargar; opción en «Juego» | Aprobada |
| interfaz/idioma-y-textos | Fuerte | Contenido de la fila «Idioma» y de la marca de advertencia de textos por mod (reglas 2, 3, 14 y 15) | Pantalla de opciones, archivo de ajustes del jugador, lista de mods e idiomas que traen | Aprobada |
| interfaz (pantallas de menú) | Débil | — | Pantalla de opciones y de mods | Sin especificación |

## Parámetros (van a data/)
Todo valor de balance o de diseño vive en `data/`. Los valores iniciales de las opciones son los **por defecto**. Provisionales hasta el ux-designer y las capturas.

| Parámetro | Valor inicial | Rango | Si es alto | Si es bajo | Se usa en |
|---|---|---|---|---|---|
| `pausa_auto_defecto` | verdadero | bool | — | — | Regla 7 |
| `luz_fija_defecto` | falso | bool | — | — | Regla 9 |
| `patron_capas_defecto` | verdadero | bool | — | — | Regla 11 |
| `paleta_defecto` | `defecto` | `defecto` / `alto_contraste` | — | — | Regla 10 |
| `reducir_movimiento_defecto` | falso | bool | — | — | Regla 12 |
| `target_fps_default` (R24) | 60 | 30 / 60 | Menos margen en equipos débiles | Imagen menos fluida | Regla 28 (solo si no se puede medir) |
| `volumen_general_defecto` | 0,8 | 0–1 | Más fuerte | Más bajo | Regla 13 |
| `volumen_avisos_defecto` | 0,8 | 0–1 | Más fuerte | Más bajo | Regla 13 |
| `volumen_ambiente_defecto` | 0,6 | 0–1 | Más fuerte | Más bajo | Regla 13 (aplazado) |
| `contraste_texto_alto_min` | 7,0 | 4,5–21 | Más legible, menos paleta | Menos contraste | Regla 10; F3 |
| `contraste_simbolo_alto_min` | 3,0 | 3–21 | Más contraste | Símbolos poco visibles | Regla 10; F3 |
| `factor_delta_cvd_alto` | 1,5 | ≥ 1 | Clases muy separadas | Clases próximas | Regla 10 |
| `modapi_version` | la de `TheGrass.ModApi` | MAYOR.MENOR.PARCHE | — | — | F1 (es un valor técnico interno, fijado por el código) |
| `presupuesto_operaciones_por_llamada` | 10.000 | > 0 | Un mod hace más antes de fallar; el paso puede tardar más | Fallan mods que hacen trabajo normal | Regla 21 |
| `presupuesto_operaciones_inicio` | 1.000.000 | > 0 | El arranque de un mod puede tardar más | Mods que no llegan a inicializarse | Regla 21 (inicialización del mod) |
| `aviso_tiempo_llamada_ms` | 2 | > 0 | Menos llamadas contadas como lentas | Más llamadas contadas | Regla 21 (solo dato del gestor) |
| `mod_sin_respuesta_s` | 10 | > 0 | Se tarda más en decir que un mod no responde | Se dice antes, también con pasos lentos legítimos | Regla 21 |

Los cuatro parámetros de mods son técnicos, viven en `data/partida/mods`, y un mod no los puede cambiar (ADR-0021, D8). Los dos presupuestos de operaciones influyen en el resultado y entran en el hash de `data/`; los dos de tiempo, no. Valores iniciales, a calibrar en el vertical slice.

De otros sistemas (solo referencia): `autoguardado_activo_defecto` (guardado); `enfriamiento_luz_fija_s`, `hora_luz_fija` (ciclo de luz); `enfriamiento_pausa_auto_dias`, `guarda_reanudar_tras_pausa_auto_ms` (tiempo); `texto_min_px`, `delta_color_min_cvd` (avisos y capas); asignación de acciones por defecto (camara-y-controles).

Validación: los cuatro parámetros de mods, mayores que 0; volúmenes en 0–1; `contraste_texto_alto_min` ≥ 4,5; `paleta_defecto` ∈ {`defecto`, `alto_contraste`}; `target_fps_default` ∈ {30, 60}; cada opción de un mod con su identificador único y su valor por defecto en rango.

## Requisitos visuales y sonoros
- La paleta de alto contraste tiene una captura aprobada por el art-director para cada vista de capa, la leyenda, el cuadro del cursor y las marcas de avisos, en las tres simulaciones de daltonismo.
- Cada señal de movimiento de «reducir movimiento» tiene su versión fija, con captura (clima, interfaz, cámara).
- Sonido del menú: ninguno propio; los deslizadores de volumen de avisos y general reproducen, al soltarlos, un aviso de muestra (no crítico real) para oírlo. Lo especifica el sound-designer.

## Requisitos de interfaz
📌 El ux-designer debe especificar en `docs/10-sistemas/interfaz/`:
- **Menú de opciones** con secciones: Juego, Controles, Accesibilidad, Gráficos (en el MVP solo «Objetivo de fotogramas», regla 28; el resto aplazado), Sonido, Mods. Navegable por teclado y mando; «Restablecer» por sección; cada cambio inmediato.
- **Selector de idioma** en «Juego» (regla 27) y **marca de advertencia de textos** por mod con el detalle al pasar el cursor (regla 22), navegables por teclado y mando.
- **Casilla de la luz fija** con los textos «un momento», «se aplica al reanudar» y «se aplica al cargar», y el mensaje al cargar (regla 9).
- **Gestor de mods:** lista con estado, tipo y marcas; detalle (con el aviso de reloj, azar o coma flotante, regla 22); interruptor y orden (arrastrar o subir/bajar); aviso de que un `.pck` actualizado vale al reiniciar (regla 16); en partida, las cifras de llamadas, fallos y tiempos y el aviso de mod sin respuesta (regla 21); confirmación de mod de código; diálogo de carga con mods distintos y mensajes de carga rechazada (regla 20).
- **Texto** de al menos `texto_min_px` y contraste WCAG AA (4,5:1; con alto contraste, `contraste_texto_alto_min`); todo traducible.

## Referencias cruzadas
- tiempo: regla 9 (pausa automática), regla 7 (velocidades), requisitos de interfaz (Pausar).
- ciclo de luz: reglas 8, 9 y 12; caso 8 y caso 18; textos de la casilla (decisión del usuario, 2026-11-26).
- capas de información: regla 11 y propuesta 3. Avisos: sección E. Clima: «reducir movimiento».
- ADR-0012 (guardado y carga): D3, D6 y D10 a D14 (reglas 19 y 20).
- idioma y textos (`interfaz/idioma-y-textos`): reglas 2, 3, 14 y 15; CA-01, CA-09, CA-10 y CA-32.
- cámara y controles: reglas 16, 17 y 21; CA-32b. Inicio y fin: reglas 4.1 y 13. CLAUDE.md: «Datos y mods».

## Propuestas a especificaciones aprobadas (no se editan aquí; las lleva la sesión principal)
1. **`interfaz/capas-de-informacion` (propuesta 3):** sustituir «sin especificación; P» por una referencia a las reglas 10, 11 y 12 de este subsistema.
2. **`partida/tiempo`:** anotar que abrir el menú de opciones en partida pide Pausar y que cerrarlo no reanuda (regla 2); que no hay opción de velocidad (regla 8).
3. **`interfaz/ciclo-de-luz`:** cerrar la pregunta de si el menú pausa (sí) y los textos de la casilla y el mensaje al cargar (regla 9).
4. **`interfaz/camara-y-controles`:** anotar el menú de pausa como puerta al menú de opciones y que «reducir movimiento» vuelve directos los saltos de cámara (regla 12); la reasignación sigue aplazada.
5. **`interfaz/avisos` y `mundo/clima`:** enlazar las opciones de pausa automática, volumen y «reducir movimiento» a este subsistema.
6. **`interfaz/avisos`:** añadir a la lista de tipos (regla 13) un tipo informativo «fallo de un mod» con el nombre del mod, sin escalada, sin pausa automática (regla 21 de este subsistema).
7. **Borrador `partida/inicio-y-fin/pantallas.md` (otra sesión):** su dependencia con este subsistema pasa de «En redacción» a «Borrador», y su línea de aplazados «selección de mods en la creación» se resuelve aquí: los mods se gestionan en el menú principal (regla 16), no en la creación.

## Partes aplazadas
- **MVP** (imprescindible: lo que piden las aprobadas): menú de opciones con pausa (reglas 1–5); pausa automática (7); guardado automático (26); luz fija con sus textos y mensaje (9); alto contraste (10); patrón (11); reducir movimiento (12); volumen general y de avisos (13); controles en solo lectura (24); restablecer (5); objetivo de fotogramas, en la sección «Gráficos» (28).
- **Vertical slice** (prioridad del mapa): gestor de mods completo (14–23), registro de mods en el guardado y diálogo de carga (19–20), volúmenes de ambiente y música, y archivo de ajustes con diagnóstico (caso 1).
- **Aplazado** (sin fecha): reasignación de teclas y opciones de cámara (sensibilidad, invertir ejes, borde, campo de visión), el resto de gráficos (25), perfiles de jugador, escala de la interfaz y tamaño del texto del jugador, perfiles de mods (conjuntos guardados) y sincronización con una tienda de mods.
- En el MVP, sin gestor de mods: la partida se crea con los datos base y sin mods. (Decisión del usuario, 2026-11-30: sin gestor en el MVP; el soporte técnico de mods lo decide arquitectura.)

## Pendiente de arquitectura (→ ADR)
- Formato y ubicación del archivo de ajustes del jugador y su lectura sin Godot en el código de sesión; qué es presentación (`src/Game`) y qué cruza a `Simulation` (nada: las opciones no entran en el hash).
- `TheGrass.ModApi` (contenido, versionado y compatibilidad), manifiesto, descubrimiento, carga, orden (F2), aislamiento, límites y descarga de ensamblados de código, `.pck` y huella de contenido por mod: fijados en ADR-0021 (aprobado el 2026-12-03). No hay límite de memoria por mod.
- El registro de mods, las versiones y la compatibilidad entre versiones en el guardado están fijados en ADR-0012.
- Registro de opciones y de acciones de los mods con identificadores estables, y su validación al arrancar.
- Medida del primer arranque (regla 28): cuántos segundos, qué se dibuja mientras se mide y con qué margen se propone 60 o 30 (valores en `data/`); lo fija la primera historia que la implemente, midiendo.

## Preguntas abiertas
Ninguna. La de la regla 28 (objetivo de fotogramas) la cerró el usuario el 2026-12-07 (R24; cambio admin).

Las 11 decisiones que se habían aplicado como recomendadas (reglas 1, 2, 8, 9, 12, 13, 16, 20, 21, 23 y «Partes aplazadas») las aceptó el usuario el 2026-11-30 y están registradas en su texto.
