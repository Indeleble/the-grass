---
titulo: Panel del colono y lista de colonos
sistema: interfaz/capas-de-informacion
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md
  - docs/10-sistemas/interfaz/capas-de-informacion/pruebas-panel-del-colono.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - docs/10-sistemas/colonos/trabajo/especificacion.md
  - docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md
  - docs/10-sistemas/colonos/ocio/especificacion.md
  - docs/10-sistemas/colonos/transporte/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/interfaz/avisos/especificacion.md
---

# Panel del colono y lista de colonos

## Resumen

Dos pantallas de **consulta** sobre los colonos: el **panel del colono** (la ficha de uno: quién es, qué hace ahora, cómo está, en qué trabaja, de quién es familia, qué sabe hacer) y la **lista de colonos** (todos, como filas, para responder preguntas de la colonia: «¿quién no tiene puesto?», «¿quién sabe de piedra?», «¿hay relevo?»). Con ellas va un **resumen de la colonia** de una línea de cifras. Este documento es dueño de **cómo se muestra** y **cómo se navega**; cada dato es de su sistema (atributos, necesidades, trabajo, ciclo de vida, ocio, transporte) y no se redefine aquí. Solo muestran el **estado actual**: ninguna predicción, ninguna recomendación y ningún aviso. Las únicas acciones son opcionales y son las que otros sistemas ya definen (asignación manual, replantar el árbol de un difunto, seguir). Es el documento de la regla 23 de `especificacion.md` de esta carpeta (decisión del usuario, 2026-11-26, confirmada el 2026-11-30).

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP (panel, lista y resumen); aplazada: vista por oficio, tarjetas, ánimo y afinidad` · Depende de: `colonos/atributos-y-habilidades, colonos/necesidades, colonos/trabajo, colonos/ciclo-de-vida, colonos/ocio, colonos/transporte (datos); partida/tiempo (calendario, día de 600 s); interfaz/camara-y-controles (selección, seguir, teclas); interfaz/capas-de-informacion/especificacion (reglas comunes de presentación); débil: interfaz/avisos, partida/opciones-y-mods` · Pilares: `Principio transversal. El estado del mundo se ve en el mundo; Pilar 2. Condiciones, no órdenes; el mundo sorprende`

## Origen en la descripción

- Pilares y principio transversal: el estado de un colono se ve primero en el mundo (carencia, andar, edad); el panel **lee con más precisión** (un número, una causa en texto), no sustituye al mundo.
- Criterios del usuario (2026-11-25 a 2026-11-30): solo el estado actual, sin predicciones ni previsiones; nada se impone al jugador; asignación automática como norma y manual como opción (modelo de zonas B); sin microgestión obligatoria.
- Decisión del usuario (2026-11-26, confirmada el 2026-11-30): el panel y la lista son de `interfaz/capas-de-informacion`, sin `interfaz/panel-del-colono`.
- Requisitos de interfaz de las especificaciones aprobadas de colonos (atributos, necesidades, trabajo, ciclo de vida, ocio y transporte): se recogen en la tabla de «Referencias cruzadas».
- `[PREGUNTA: la descripción del juego no habla del panel; no se ha buscado más origen que los pilares y las especificaciones. Sin acción.]`

## Visión general

Un clic sobre un colono abre su ficha en un borde de la pantalla. Arriba, lo esencial (nombre, edad, qué está haciendo); debajo, secciones plegables: cómo van sus cuatro necesidades, en qué puesto trabaja y por qué, de quién es familia, sus atributos y sus habilidades. Cada número va con su texto y su causa («sed ×0,6»), y cada enlace (padre, pareja, hogar, puesto) lleva a otra ficha o al sitio. La lista es una tabla de todos los colonos —vivos y, si se pide, fallecidos— que se ordena y se filtra para contestar una pregunta y se cierra. Nada de esto gasta tiempo de partida ni exige una acción: el juego funciona aunque el jugador no abra nunca ninguna.

## Fantasía del jugador

Un cronista de la colonia. Conoce a cada colono por lo que ha vivido (de quién es hijo, qué ha practicado, por qué la mejor carpintera trabaja hoy en el campo) y, con la lista, puede preguntar a toda la colonia sin que la colonia le conteste lo que va a pasar. Si un maestro muere, lo descubre en el árbol y en un ritmo más lento en su puesto; la lista le dice, de forma simple, qué se ha perdido.

## Diseño detallado

### Reglas

1. **Qué son.** Pantallas de **datos de colonos**, de solo lectura con tres acciones opcionales (regla 14). No son capas del mapa (no pintan celdas) y **no son una capa**: no se rigen por las reglas 3 a 6 de `especificacion.md` (catálogo, vistas, orden de dibujo), pero **sí por las comunes de presentación**: solo estado actual (regla 2), nunca solo color y texto mínimo (regla 19), sin marcas ni avisos propios, sin microgestión (regla 22) y datos y mods (regla 21). Lo que se muestra de un colono lo publica su sistema por consulta a la simulación; `src/Game` lee y envía comandos, nunca escribe estado. Qué colono se muestra, qué secciones están plegadas, la ordenación y los filtros de la lista son **preferencia de sesión**: no se guardan en la partida `[PREGUNTA: aplicada la recomendada: igual que la capa activa de la regla 1 de especificacion.md]`.

2. **Solo el estado actual (regla de oro).** Se muestra lo que ya es, o lo que ya pasó, en el último paso publicado. **No se muestra**, aunque el dato exista: tiempo hasta una carencia o hasta llegar, «se agotará», fecha de parto o de vejez, años que le quedan, esperanza de vida, destino de ocio elegido o cuánto durará, hora de llegada de un colono, rendimiento esperado, «mejor candidato» o «recomendado» para un puesto, puntuación de idoneidad de puestos que no ocupa, ni ninguna tendencia (flechas, «mejora», «empeora»). Un valor que depende de la edad se muestra con la edad **de ahora**, nunca con una proyección. Los **enlaces** y los textos de causa son estado («sed ×0,6» es lo que pesa hoy). El ánimo y la afinidad quedan aplazados por D9 de atributos y no aparecen (Partes aplazadas).

3. **Cómo se abren.**
   - **Panel:** al **seleccionar** un colono con un clic (`interfaz/camara-y-controles`, regla 12) la ficha se abre con él; «volver», o un clic fuera, suelta la selección y la cierra (regla 13 de cámara). También se abre **sin selección del mundo** al elegir una fila de la lista, un enlace de familia o el enlace de otra ficha; es el único modo de abrir la ficha de un **fallecido**, que ya no tiene cuerpo en el mundo. Un colono mostrado sin selección del mundo se cierra con el botón «Cerrar» de la ficha.
   - **Lista:** acción con nombre `lista_colonos_alternar` (la abre o la cierra), con tecla por defecto en `data/` (asignación de `interfaz/camara-y-controles`, regla 17) y con un botón «Colonos» en pantalla (nada solo con la tecla). Contexto: «partida en curso, sin diálogo modal»; funciona **en pausa y a cualquier velocidad** y **con o sin herramienta activa** (con herramienta activa la selección general está apagada, y la lista y el panel funcionan igual, pero una fila **no selecciona** en el mundo: solo muestra la ficha). Abrirlas no pausa ni cambia la velocidad.
   - **Foco:** `lista_colonos_alternar` mueve el foco a la lista; Esc lo devuelve al mundo sin cerrarla (como el panel de avisos).
   `[PREGUNTA: aplicada la recomendada: la ficha de un colono mostrado sin selección es independiente de la selección del mundo; con herramienta activa solo consulta.]`

4. **Dónde van.** El panel se acopla a un borde lateral y la lista es una ventana no modal acoplable al otro borde, o flotante; ninguna tapa los **controles de tiempo**, la **lista de avisos**, el **selector de capas** ni la **leyenda** (regla 10 de capas) ni cambia la altura de nada de lo anterior. Si no caben a la vez, la lista tiene prioridad sobre la ficha solo cuando el jugador la acaba de abrir; el panel no se cierra solo `[PREGUNTA: aplicada la recomendada: ancho y posición los fija el ux-designer con captura]`. Las dos pantallas se pueden **abrir a la vez** (la fila elegida en la lista es la ficha del panel).

5. **Secciones del panel, en este orden.** Cada sección es plegable (estado de plegado en la preferencia de sesión) y tiene un título con texto; con el panel abierto por primera vez están desplegadas las tres primeras. Las que no tienen datos se muestran con su estado vacío (regla 20), no se esconden, salvo las de un fallecido (regla 13).

   | # | Sección | Dueño del dato | Regla |
   |---|---|---|---|
   | 1 | Identidad y estado | ciclo de vida | 6 |
   | 2 | Ahora | necesidades, ocio, transporte | 7 |
   | 3 | Necesidades | necesidades | 8 |
   | 4 | Trabajo | trabajo | 9 |
   | 5 | Familia | ciclo de vida | 10 |
   | 6 | Atributos | atributos | 11 |
   | 7 | Habilidades | atributos | 12 |

   El orden se declara en `data/` (un mod de datos puede añadir una sección a la lista solo si un sistema publica el dato: regla 21).

6. **Identidad y estado.** Nombre, edad en años enteros, etapa en texto y estado: **Vivo**, o **Fallecido** con la fecha, la edad al morir y la causa (todo de `colonos/ciclo-de-vida`). Si está **embarazada**, «Embarazada» como estado, **sin fecha de parto** (ciclo de vida, regla 25). La fecha se escribe con el calendario de `partida/tiempo` («Primavera, año 3, día 7»), nunca como contador interno. Botones de la cabecera: «Seguir» (regla 14), «Cerrar».

7. **Ahora.** Lo que hace en este momento, en texto, con la causa:
   - **Actividad** de necesidades («Trabajando», «Durmiendo», «Yendo a beber», «Comiendo»…) y, en ocio, la de `colonos/ocio` («Paseando», «De paseo, parado», «Esperando a la puerta (tiempo libre)»; en ocio laboral, «Paseando (sin trabajo: sin zona de explotación)» o «(sin trabajo: explotación agotada)» con la causa de trabajo). **Nada del destino de ocio elegido ni de cuánto durará.**
   - **Desplazamiento** (`colonos/transporte`): el motivo y el destino actuales en texto («va al puesto de talar», «pasea cerca de casa»), su **velocidad actual en m/s** con el desglose de F1 de transporte («×1,12 Velocidad, ×0,70 carga, ×1,25 camino»), y si está **parado** o **inalcanzable**. Sin predicción de llegada.
   - **Hogar** (edificio o «Al raso»), con enlace al edificio, y la **temperatura mínima local de hoy** en su hogar (de clima, solo hoy; sin previsión).
   Una actividad que cambia en menos de un instante no parpadea: ver la regla 18.

8. **Necesidades.** Las cuatro necesidades con nivel, **cada una con número entero, barra y estado en texto** (Cubierta, Urgente, En carencia, Agotada) y el orden fijo de `data/` (el mismo que la lista). El **refugio**: «Vivienda» con el edificio, o «Al raso» (estado del colono, no un aviso: la falta de refugio no avisa). Ninguna proyección («tiempo hasta», «se agotará»: regla 20 de necesidades). Una necesidad en carencia lleva además el texto de la carencia («sed», «hambre», «agotamiento», «frío»), igual que el icono del mundo.

9. **Trabajo.** (`colonos/trabajo`, regla 23: nada de esto hace falta para que la colonia funcione.)
   - **Puesto actual:** origen, categoría y sitio, con enlace al sitio; o **la razón de no tener puesto** («sin puesto», «en ocio», «fijado», «fijado, sin plaza»).
   - **Motivo** de la asignación (regla 17 de trabajo): por qué está donde está (`[PREGUNTA: aplicada la recomendada: se enseña el texto que trabajo publica, sin reinterpretarlo ni ordenar candidatos]`), para que el jugador entienda por qué la mejor carpintera trabaja en el campo.
   - **Días en el puesto**, **idoneidad** y **eficiencia** con el desglose de F2 de trabajo: cada factor con su causa en texto («sed ×0,6»), nunca solo color, y las **horas de hoy**.
   - **Jornada de su puesto:** sus horas de trabajo y su tiempo libre, en texto, con la hora en que rige.
   - **Asignación manual** (plegada dentro de la sección): estado actual de la fijación y de las exclusiones; acciones de la regla 14. Una exclusión se ve aquí y en el panel del destino (trabajo, regla 32).
   El panel de **zona**, de **edificio**, de **obra** y de **explotación** son de `produccion/zonas`, trabajo y obras; este documento solo les enlaza (el puesto lleva a su panel).

10. **Familia.** Padres, pareja e hijos, **enlazados, también los fallecidos** (atributos, requisito 9; ciclo de vida). Un enlace abre la ficha del otro colono sin mover la cámara ni cambiar la selección del mundo (regla 3) y añade al historial del panel (regla 14). Un padre fallecido se escribe con «Fallecido» y no se oculta. Sin pareja, sin hijos o con un solo padre registrado: texto («Sin pareja», «Sin hijos», «Padre: no consta»); no se inventa.

11. **Atributos.** Los diez atributos **agrupados en físicos, mentales y sociales** (los grupos y los atributos añadidos por mods salen de `data/`), cada uno con **valor efectivo entero (la parte entera) y barra**, nunca solo color.
    - **Desglose** al pasar el puntero o con el foco del teclado (también con un botón «Ver desglose» por atributo, para quien no tiene puntero), siempre en **partes enteras que suman exactamente el valor mostrado**: innato ⌊i⌋, práctica ⌊i+g⌋ − ⌊i⌋, edad = ⌊valor efectivo⌋ − ⌊i+g⌋ (0 o negativo); si el clamp sube el valor a 1, el desglose dice «mínimo» (atributos, Requisitos de interfaz).
    - Número, barra y desglose salen **de una sola lectura** del valor efectivo (se evalúa al leer; atributos, regla 12): nunca se calculan por separado en la interfaz.
    - El efecto de las partes enteras (un ±1 por un efecto real menor) está aceptado por el usuario (atributos); el panel no lo corrige ni lo explica con otro texto.

12. **Habilidades.** Las habilidades base que se han practicado o son de oficio previo, **de mayor a menor**, con número, barra y estado de práctica en texto, sin color ni glifo (atributos, Requisitos de interfaz):
    - «Practicando» (horas hoy o el último día cerrado);
    - «Sin practicar desde hace N días» y, desde un año, «Sin practicar desde ‹estación› del año A»;
    - «Oficio previo» y «Oficio previo · sin practicar desde hace N días / desde ‹estación› del año A».
    Con plurales de traducción («hace 1 día», «hace 3 días»). Un colono que nunca ha trabajado y no tiene oficio previo muestra «Aún no ha trabajado». El panel **no dice que se ha practicado algo que no ha pasado en la partida**.

13. **Fallecidos.** La ficha de un difunto está **congelada en el momento de la muerte**: Identidad (con fecha, edad y causa), Familia, Atributos (con el desglose congelado) y Habilidades (**sin estado de práctica**; atributos, pregunta 9), más **su árbol** (el estado: vivo, muerto, tocón, sin árbol, pendiente; «sin árbol: pendiente» es un estado, nunca un aviso) con enlace al árbol y, en él, «replantar» (regla 14). Las secciones Ahora, Necesidades y Trabajo **no se muestran** (no aplican; no hay «último puesto» ni «última actividad» en el MVP `[PREGUNTA: aplicada la recomendada: no se consultan los datos de vida de un fallecido más allá de los que ciclo de vida y atributos publican]`). El botón «Seguir» está desactivado con el texto «Fallecido: no tiene cuerpo».

14. **Acciones del panel y de la lista.** Todo es consulta salvo estas acciones, **todas opcionales y definidas por su sistema dueño**; el panel solo las muestra y las envía como **comandos** (un mod, o el panel, nunca modifica el estado directamente):
    - **Seguir** (G sobre el colono seleccionado, o botón «Seguir» de la ficha): es la acción de cámara (regla 8); no es un comando de simulación. Con un colono mostrado sin selección del mundo, el botón «Ir a» lleva la vista hasta él (la petición de «llevar la vista» de cámara, regla 8) sin seguirlo.
    - **Asignación manual** (`colonos/trabajo`, reglas 31 a 34), en la sección plegada de Trabajo: «Fijar a…», «Quitar de este puesto» (crea una **exclusión**) y «Quitar exclusión». «Fijar a…» abre una lista de destinos válidos (nombre del edificio o de la zona de explotación) y, para un destino inválido, dice **en texto por qué** no se puede (aforo, capacidad, dominio) en vez de ocultarlo. El resultado se ve **en cuanto trabajo lo aplique**, recortado a lo posible (trabajo, regla 34): el panel muestra el estado real («fijado, sin plaza») y no promete.
    - **Replantar** (`colonos/ciclo-de-vida`, regla 22), en la ficha de un difunto, sobre su árbol muerto o su tocón: se registra como orden y se aplica con la validación de ciclo de vida; el panel muestra el estado resultante.
    - **Historial:** botones «Atrás» y «Adelante» del panel (los colonos visitados por enlaces o por la lista en esta sesión, hasta `historial_panel_max`).
    Ninguna acción es necesaria (regla 22). La jornada de la zona urbana o del edificio **no se fija aquí**: es del panel de zona (trabajo, regla 35).
    `[PREGUNTA: aplicada la recomendada: «Fijar a…» con selector de destinos en lista, no un modo de clic sobre el mapa, para no crear una herramienta nueva.]`

15. **La lista de colonos.** Una tabla con una fila por colono. Por defecto muestra solo los **vivos**; el filtro de estado puede añadir los **fallecidos** (regla 16). **Columnas del MVP** (el orden y la anchura salen de `data/`):

    | Columna | Valor | Dato de |
    |---|---|---|
    | Nombre | Nombre (enlace a la ficha) | ciclo de vida |
    | Edad | Años enteros | ciclo de vida |
    | Etapa | Texto | ciclo de vida |
    | Pareja | Nombre o «—» | ciclo de vida |
    | Actividad | Texto de la actividad de «Ahora» (regla 7) | necesidades, ocio |
    | Puesto | Origen y categoría, o «sin puesto», «en ocio», «fijado», «fijado, sin plaza» | trabajo |
    | Necesidad más baja | Necesidad, nivel y estado (F1) | necesidades |

    Además, el jugador **añade como máximo `columnas_extra_max` columnas** de un atributo o de una habilidad (con su valor efectivo entero y barra pequeña) para preguntar («¿quién sabe de piedra?»). Los fallecidos muestran en las columnas que no les aplican «—». La columna «Actividad» de un fallecido dice «Fallecido». El ocio general **no tiene columna propia** (ocio: «en ocio» es un valor de Puesto). `[PREGUNTA: aplicada la recomendada: la columna «Actividad» se incluye por ser el dato más preguntado; si el ux-designer ve ruido, es la primera que se quita.]`

16. **Orden y filtros.**
    - **Orden:** por cualquier columna visible (ascendente o descendente; botón de la cabecera, también con teclado y con un control de texto «Ordenar por»). Un orden de números es numérico y uno de texto, alfabético de la lengua activa; los valores vacíos van **al final** en los dos sentidos; el desempate es siempre el **identificador del colono** (orden estable, sin azar). Un solo criterio de orden a la vez en el MVP.
    - **Filtros** (varios a la vez, **todos se aplican con Y**; varios valores dentro de un mismo filtro, con O): **estado** (Vivos —por defecto—, Fallecidos, Todos); **etapa**; **puesto** (los valores de la columna Puesto); **necesidad** (necesidad y estado, p. ej. «En carencia de sed»); **categoría de habilidad o atributo y rango de valor**; **texto** en el nombre.
    - Los filtros activos se escriben en una línea («Filtros: Vivos · Etapa Adulto · Puesto sin puesto») con un botón «Quitar filtros» y se cuenta «Mostrando N de M» (con plurales).
    - Un filtro por rango de valor usa los mismos enteros que se muestran (el efectivo entero), no el real interno.

17. **Selección desde la lista.** Una fila elegida (clic, o Intro con foco) **muestra la ficha** en el panel. Si el colono está vivo y no hay herramienta activa, además **lo selecciona en el mundo** (resaltado con contorno, regla 11 de cámara) **sin mover la cámara**; «Ir a» (doble clic o botón) lleva la vista. Con herramienta activa o con un fallecido, solo muestra la ficha. Una fila de la lista **no** es una selección por caja: se elige **una** a la vez (cámara, regla 12). Si el colono mostrado muere mientras se lo mira, la ficha pasa a ser la de un fallecido en el siguiente paso publicado; no se cierra.

18. **Frescura y refresco.** Cada dato muestra lo último publicado por su sistema, con su **cadencia** declarada en `data/` por su dueño (`diaria` o `paso`), y los campos diarios dicen «Datos de hoy» cuando la sección los mezcla con otros (atributos, habilidades y puesto: cadencia diaria; necesidades, actividad y velocidad: «Ahora»). El valor del panel y de la lista sale **del mismo paso publicado** en todos los campos. El **refresco visual** está limitado a `refresco_panel_hz` (provisional 2): el texto de una actividad, de un destino o de una velocidad nunca cambia más veces por segundo, para no parpadear a 5x o 50x ni con el día de 600 s; un valor que cambia se resalta con un **contorno estático**, nunca con parpadeo, y se omite con «reducir movimiento». En pausa no hay paso nuevo: la ficha muestra el último. A 1x un día dura 600 s y un colono andando va a ~216 m/s en pantalla: la velocidad del panel es la **real de mundo** en m/s, no la de pantalla. El **modo adaptativo** de la cámara no cambia lo que dice la ficha.

19. **Accesibilidad.** Las de la regla 11 de `especificacion.md`: **nunca solo color** (barras con número y estado en texto; estados con texto e icono distinto en forma y luminosidad), texto de al menos `texto_min_px` y contraste AA de 4,5:1 (F2) con fondo propio, **sin destellos** de más de 3 por segundo y sin movimiento obligatorio, textos traducibles también los que llevan número y los plurales. Además: toda acción con control en pantalla; el panel y la lista se **recorren con foco de teclado** (Tab entre secciones, flechas dentro de la lista y de las barras, Intro para abrir, Esc para volver al mundo); cada atributo y habilidad es un elemento enfocable cuyo desglose se lee con el foco; la lista expone cada fila como texto completo («Ana, 34 años, adulta, trabajando de leñadora, sed: Urgente») `[PREGUNTA: aplicada la recomendada: el lector de pantalla no es un requisito del MVP, pero la estructura de texto completo ya lo permite]`. Los colores de las barras y de los estados usan la paleta por defecto de capas (validada, F3) y la alternativa de «alto contraste» cuando exista.

20. **Sin datos y estados vacíos.** Un campo sin dato se escribe con una frase, no con un hueco ni un cero inventado: «Sin puesto», «Aún no ha trabajado», «Sin pareja», «Sin hijos», «Al raso», «Sin árbol: pendiente», «No consta». Un valor desconocido no se rellena con el del vecino ni con una media. Cuando la simulación aún no ha publicado ningún paso (inicio de partida), la ficha dice «Sin datos aún».

21. **Datos y mods.** El orden y los títulos de las secciones, las columnas y su orden, los grupos de atributos, los estados de necesidad y los textos viven en `data/`, con IDs estables de texto y claves de traducción, validados al arrancar (toda columna y sección declara su dato, su tipo —número, texto, enlace— y su texto traducible). Los atributos y las categorías de habilidad que añade un mod de datos aparecen **solos** en la ficha, en la lista y en los filtros, sin código. Un mod de código añade una sección o una columna por `TheGrass.ModApi` publicando valores y textos por colono; pasa las mismas reglas (2, 19 y 20): una sección sin texto traducible o sin estado vacío no arranca. Un mod **no** puede mostrar predicciones: el dato que publique se trata como estado actual (→ ADR).

22. **Sin microgestión.** Ninguna decisión del juego exige abrir un panel o la lista, y ninguno pide una acción («asigna a este colono»). Las acciones de la regla 14 son opcionales y **ninguna aparece como pendiente, urgente ni recomendada**; no hay notificaciones de «colonos sin puesto» ni contadores en rojo. Abrir, cambiar de ficha o cerrar es un solo gesto.

23. **Resumen de la colonia.** Una franja de cifras en la cabecera de la lista (visible también plegada a una línea), pedida por necesidades, ciclo de vida y trabajo («Requisitos de interfaz»). **No es un panel de datos del mundo** (regla «Sin panel global» de capas): es solo contar **colonos**, **existencias** y **consumo de ayer** ya publicados. Contiene, cada cifra con unidad y texto:
    - **Colonos** por etapa; **sin plaza** (necesidades); colonos **en carencia por necesidad**.
    - **Trabajo:** con puesto, libres y no asignables; **puestos vacantes** (trabajo).
    - **Ayer:** nacimientos y muertes de ayer, **edad media al morir** de los fallecidos (todo pasado; ciclo de vida).
    - **Existencias** de comida y leña (de recursos) y **consumo de ayer** de agua, comida y leña (necesidades).
    **No hay** «días de comida», esperanza de vida proyectada, «próximos nacimientos» ni ninguna tendencia (reglas 2 y 20 de necesidades, 25 de ciclo de vida). Cada cifra enlaza a la lista filtrada que la explica (p. ej. «En carencia de sed: 3» abre la lista con ese filtro).

### Fórmulas

La interfaz no calcula nada de simulación. Solo ordena, filtra y resume lo publicado; todo límite viene de `data/`.

**F1. Necesidad más baja de un colono.** Entre sus necesidades con nivel, la de **mayor gravedad de estado** (Agotada > En carencia > Urgente > Cubierta); entre las de igual estado, la de **menor nivel entero**; si aún empatan, la primera del orden fijo de `data/` (`orden_necesidades`). El resultado es un triple (necesidad, nivel, estado); un fallecido no tiene (→ «—»). `[PREGUNTA: aplicada la recomendada: se ordena por gravedad del estado primero porque los niveles de necesidades distintas pueden no ser comparables.]`

**F2. Contraste de texto** (WCAG 2.1 AA): la F4 de `especificacion.md`, `(L_claro + 0,05) / (L_oscuro + 0,05) ≥ 4,5` entre el texto y su fondo propio, en el panel, en la lista, en la cabecera de la ordenación y en el resumen.

**F3. Orden de la lista.** Clave principal `k(c)` según la columna y el sentido; los vacíos al final; el desempate por identificador:

```
a antes que b  ⇔  (k(a), id(a)) < (k(b), id(b))   con k vacío > cualquier valor
```

La ordenación es estable y su resultado depende solo del estado publicado y del criterio; no hay azar en la presentación.

**F4. Filtros.** `visible(c) = AND sobre cada filtro f activo de ( OR sobre los valores de f ) (c)`. «Mostrando N de M»: `N` = filas visibles, `M` = colonos del filtro de estado (vivos, fallecidos o ambos).

**F5. Suma del desglose de un atributo.** `innato + práctica + edad = valor mostrado` (en partes enteras, sin excepciones; con «mínimo» cuando el clamp actúa). Es una **invariante de presentación** que el panel comprueba con una sola lectura del valor efectivo.

**F6. Frecuencia de refresco.** Con `refresco_panel_hz = h`, el contenido visible de un campo cambia como máximo cada `1/h` s de reloj real; el valor publicado más reciente se muestra al cumplirse el intervalo (nunca se encola ni se muestra un valor antiguo).

## Casos límite

1. **Colono que muere mientras su ficha está abierta:** la ficha pasa a la de un fallecido en el siguiente paso publicado (regla 17); las secciones Ahora, Necesidades y Trabajo desaparecen; no hay aviso.
2. **Ficha de un fallecido sin cuerpo y herramienta activa:** se puede mostrar desde la lista; «Seguir» desactivado con texto (regla 13).
3. **Seleccionar un colono con una herramienta activa:** la selección general está apagada (cámara, regla 14); se abre desde la lista o desde un enlace como consulta, sin seleccionarlo.
4. **Enlace de familia a un colono que no existe (dato corrupto):** el texto «No consta» y no se rompe la ficha (regla 20); el hash de la simulación no cambia.
5. **Colonos iniciales con oficio previo y sin práctica:** muestran «Oficio previo»; un niño de 16 años o menos no tiene oficio previo ni habilidades: «Aún no ha trabajado» (regla 12).
6. **Un colono sin puesto porque no hay zona de explotación o por exclusión:** «sin puesto» más la razón en texto, ninguna recomendación («sin puesto» no es «pendiente»; regla 22).
7. **Una fijación manual recortada por aforo o capacidad:** «fijado, sin plaza» y la causa; el valor fijado se conserva y se aplica cuando se pueda (trabajo, reglas 33 y 34).
8. **Cientos de colonos y miles de fallecidos tras siglos de partida:** la lista se **virtualiza** (solo pinta las filas visibles) y la ordenación y los filtros no bloquean un fotograma; los fallecidos solo cuestan al pedirlos (regla 15; → ADR).
9. **Dos colonos con el mismo nombre:** el desempate de la lista y el texto «(2)» en el historial salen del identificador; la ficha lleva siempre la edad junto al nombre (no se confunden).
10. **Un atributo o una categoría añadidos por un mod:** aparecen en la ficha, en la lista y en los filtros sin cambiar el código (regla 21). Con la mitad del juego sin mod, no aparecen huecos.
11. **Valor efectivo cerca de un entero y su desglose:** el desglose es el de las partes enteras (F5), aunque «−1 por la edad» venga de un efecto real mucho menor (atributos; decisión del usuario).
12. **Pausa:** la ficha muestra el último paso; no cambia nada hasta reanudar (regla 18).
13. **Velocidad 50x:** las actividades cambian muy deprisa, pero el texto del panel respeta `refresco_panel_hz` y no hay destellos (F6, regla 18).
14. **Partida recién cargada:** no hay ficha ni lista abiertas ni filtros (regla 1: preferencia de sesión); el panel dice «Sin datos aún» hasta el primer paso publicado.
15. **Colono con cuerpo bajo un edificio o dentro de una obra:** la ficha lo muestra igual; «Ir a» lleva la vista a su posición.
16. **Más filtros que filas:** el resultado vacío dice «Ningún colono con estos filtros» y ofrece «Quitar filtros»; no es un error.
17. **Dos fichas en historial al borrar un fallecido:** los fallecidos no se borran en el MVP; si el dato desapareciera, el enlace dice «No consta» (caso 4).
18. **Luz de noche o con luz fija:** las pantallas se dibujan con su propia luminosidad y siguen siendo legibles a cualquier hora del ciclo de luz (`interfaz/ciclo-de-luz`).
19. **Mod que declara una sección sin texto traducible o sin estado vacío:** el juego no arranca; el mensaje nombra el mod y la sección (regla 21).
20. **Colono embarazada:** «Embarazada» sin fecha de parto (regla 6); un hijo que nace aparece en Familia en cuanto lo publica ciclo de vida, no antes.

## Dependencias

| Sistema | Qué recibe la pantalla | Qué entrega la pantalla | Dueño |
|---|---|---|---|
| colonos/atributos-y-habilidades (aprobada) | Valores efectivos, innatos, ganancias, factor de edad, habilidades por categoría, último día de práctica, horas de hoy, fecha de inicio | Nada | Atributos (el dato) |
| colonos/necesidades (aprobada) | Niveles y estados de las cuatro necesidades, refugio, actividad, hogar, temperatura mínima de hoy, sin plaza, carencias, consumo de ayer | Nada | Necesidades |
| colonos/trabajo (aprobada) | Puesto, motivo, días, idoneidad, eficiencia con desglose, horas de hoy, jornada, fijaciones y exclusiones, resumen | Comandos de asignación manual (fijar, quitar, quitar exclusión) | Trabajo (el dato y las reglas) |
| colonos/ciclo-de-vida (aprobada) | Nombre, edad, etapa, estado, causa, padres, pareja e hijos, embarazo, árbol del difunto, resumen de ayer | Comando «replantar» | Ciclo de vida |
| colonos/ocio (aprobada) | Actividad de ocio en texto, causa de trabajo en ocio laboral | Nada | Ocio |
| colonos/transporte (aprobada) | Motivo y destino, velocidad con desglose, parado o inalcanzable | Nada | Transporte |
| produccion/recursos-y-materiales (aprobada) | Existencias de comida y leña | Nada | Recursos |
| partida/tiempo (aprobada) | Calendario (estación, año, día), día de 600 s | Nada | Tiempo |
| mundo/clima (aprobada) | Temperatura mínima local de hoy | Nada | Clima |
| interfaz/camara-y-controles (aprobada) | Selección, seguir, llevar la vista, asignación de teclas, cursor de teclado | Las acciones de la regla 3 y sus controles | Cámara: la asignación; aquí: las acciones |
| interfaz/capas-de-informacion (especificacion.md, aprobada) | Reglas comunes de presentación y `texto_min_px` | Nada | Capas |
| interfaz/avisos (aprobada) | `texto_min_px` (dueño) y las marcas del mundo (icono de carencia) | Nada | Avisos |
| produccion/zonas, construccion/obras (aprobadas) | Los paneles de destino, a los que enlaza el puesto | Nada | Zonas y obras |
| partida/opciones-y-mods (sin especificación) | Paleta «alto contraste», «reducir movimiento» | Nada | Opciones |

## Parámetros (van a data/)

| Parámetro | Valor inicial | Rango seguro | Si es demasiado alto | Si es demasiado bajo | Usado en |
|---|---|---|---|---|---|
| `refresco_panel_hz` | 2 (provisional) | 1–4 | El texto cambia deprisa y fatiga | Un cambio tarda en verse | Regla 18, F6 |
| `historial_panel_max` | 10 (provisional) | 5–30 | Memoria y ruido de enlaces | Se pierde el camino | Regla 14 |
| `columnas_extra_max` | 3 (provisional) | 1–6 | Tabla ilegible | Menos preguntas posibles | Regla 15 |
| `orden_secciones_panel` | Tabla de la regla 5 | — | — | — | Regla 5 |
| `columnas_lista` y su orden | Tabla de la regla 15 | — | — | — | Regla 15 |
| `orden_necesidades` | agua, comida, descanso, calor | — | — | — | Regla 8, F1 |
| `texto_min_px` | El de `interfaz/avisos` (un solo dueño) | — | — | El texto no se lee | Regla 19 |
| `contraste_texto_min` | 4,5 (WCAG 2.1 AA; constante universal) | — | — | — | F2 |
| Teclas por defecto de `lista_colonos_alternar` y de «Atrás / Adelante» | Las fija `interfaz/camara-y-controles` en `data/` | — | — | — | Reglas 3, 14 |
| Ancho y posición del panel y de la lista | Los fija el ux-designer con captura | — | Tapa el mundo | Texto ilegible | Regla 4 |
| Textos, claves de traducción, iconos y plurales | `data/` con claves de traducción | — | — | — | Regla 21 |

## Requisitos visuales y sonoros

- **Cómo se pintan:** paneles con **fondo propio** (F2), con luminosidad propia y legibles a cualquier hora de luz; barras con número y estado escrito al lado; el estado de práctica y el de necesidad con **icono distinto en forma** y luminosidad además del color.
- **Marcas en el mundo:** ninguna propia. El **resaltado de la selección** (contorno) es de cámara, el icono de carencia es de necesidades y avisos; el panel no dibuja marcas sobre los colonos, ni sobre los árboles funerarios.
- **Edad visible y andar:** en el mundo (ciclo de vida y transporte); el panel solo los lee con más precisión.
- **Un valor que cambia** se resalta con contorno estático y sin parpadeo (regla 18).
- **Sin animación obligatoria**; toda animación respeta «reducir movimiento».
- **Sonido:** ninguno propio. Abrir o cerrar puede llevar el clic de interfaz de `interfaz/camara-y-controles` (no es una señal).

## Requisitos de interfaz

- **Panel del colono** (reglas 5 a 14): acoplado a un borde, con cabecera (nombre, edad, etapa, estado, «Seguir»/«Ir a», «Atrás», «Adelante», «Cerrar»), siete secciones plegables y desglose accesible por foco.
- **Lista de colonos** (reglas 15 a 17): tabla con cabecera ordenable, línea de filtros y recuento, columnas extra a elegir, resumen plegable (regla 23).
- **Acciones con nombre** (`lista_colonos_alternar`, «Atrás», «Adelante»; «Seguir» ya existe) con contexto, condición y control en pantalla, para añadirlas a la asignación de `interfaz/camara-y-controles`.
- **Ayuda:** cada control muestra su acción y su tecla al pasar el cursor.
- **Sin avisos propios, sin marcas propias, sin panel global del mundo** (reglas 1, 2 y 23).
- 📌 Interfaz: esta especificación **es** la de estas pantallas; el diseño visual (ancho, jerarquía, iconos) lo fija el ux-designer con captura, y la paleta de alto contraste y «reducir movimiento» faltan en `partida/opciones-y-mods`.

## Partes aplazadas

Fuera del MVP (nada del MVP depende de ellas):

- **Vista agregada por oficio** (atributos, pregunta 6): colonos por tramo de nivel y edad del mejor de cada categoría, para leer el relevo. `[PREGUNTA: aplicada la recomendada: aplazada a Alpha; en el MVP la misma pregunta se contesta con la lista (columna de la habilidad, orden descendente y filtro por rango, incluidos los fallecidos). Si el usuario la quiere en el MVP, es una pestaña «Por oficio» de la lista con cifras de estado, nunca de predicción.]`
- **Vista de tarjetas** (atributos): aplazada al vertical slice (elección del usuario, 2026-11-26).
- **Ánimo y afinidad** (D9 de atributos): aplazados con su sistema.
- **Ordenación por varios criterios** y **vistas guardadas** de la lista: no se piden.
- **Último puesto y última actividad de un fallecido:** no los publica ningún sistema (regla 13).
- **Lector de pantalla** completo: el MVP deja la estructura de texto preparada (regla 19).

## Referencias cruzadas

| Especificación | Qué se usa | Sección |
|---|---|---|
| colonos/atributos-y-habilidades | Panel (atributos, desglose, habilidades y su estado), lista ordenable y filtrable, datos que lee la vista, fallecidos, panel de zona (no es de aquí) | Requisitos de interfaz; preguntas 6, 7 y 9 |
| colonos/necesidades | Cuatro necesidades, refugio, actividad y hogar, temperatura, lista, resumen | Requisitos de interfaz |
| colonos/trabajo | Puesto, motivo, idoneidad, eficiencia, jornada, valores de lista, resumen; asignación manual (31 a 34) | Requisitos de interfaz; reglas 17, 31 a 34 |
| colonos/ciclo-de-vida | Identidad, familia (también fallecidos), embarazo, árbol del difunto, replantar, lista, resumen | Requisitos de interfaz; reglas 22 y 25 |
| colonos/ocio | Actividad en texto, causa de trabajo en ocio laboral, valor «en ocio» | Requisitos de interfaz |
| colonos/transporte | Motivo y destino, velocidad con desglose, parado o inalcanzable | Requisitos de interfaz |
| partida/tiempo | Calendario, día de 600 s | Reglas 3 y 4 |
| interfaz/camara-y-controles | Selección, seguir, llevar la vista, teclas, cursor de teclado, modo adaptativo | Reglas 8, 12, 13, 14, 17 y 21 |
| interfaz/capas-de-informacion (especificacion.md) | Reglas comunes de presentación: solo estado, nunca solo color, accesibilidad, `texto_min_px`, sin microgestión | Reglas 2, 7, 11, 21 y 23 |
| interfaz/avisos | `texto_min_px`, marcas del mundo | Requisitos de interfaz |

## Pendiente de arquitectura (→ ADR)

- Contrato de lectura por colono: cómo `src/Game` lee los datos de cientos de colonos (y de miles de fallecidos) sin copiar el estado entero cada fotograma, y cómo se evalúa «al leer» el valor efectivo sin cambiar el hash.
- Virtualización de la lista, ordenación y filtros sin bloquear el fotograma; coste con fallecidos acumulados (caso 8).
- Esquema de datos de secciones, columnas, filtros y textos, y cómo un mod de datos o de código por `TheGrass.ModApi` añade atributos, categorías, secciones o columnas.
- Cómo se envían los comandos de asignación manual y de «replantar» y cómo vuelve el estado real (regla 14).
- Cadencia de lectura y limitación de refresco (F6) en la interfaz de Godot.

## Propuestas a especificaciones aprobadas (no se editan aquí; las lleva la sesión principal)

1. **`interfaz/camara-y-controles`:** añadir a su asignación por defecto las acciones `lista_colonos_alternar`, «Atrás» y «Adelante» (regla 3 y 14) y el contexto «Lista de colonos con foco»: ↑ ↓ para recorrer filas, Intro para mostrar la ficha, Esc para devolver el foco al mundo sin cerrarla. Confirmar que existe la «petición de llevar la vista» desde la lista como la de un aviso («Ir a»).
2. **`interfaz/capas-de-informacion/especificacion.md`:** la regla 23 pasa de «pendiente de redactar» a «ver `panel-del-colono.md`», y el resumen de la colonia deja de figurar en «Sin panel global» como de necesidades (lo muestra la lista, regla 23 de este documento). Índices: README del subsistema.
3. **`colonos/trabajo`:** (a) aclarar el texto «fijar aquí» de la ficha del colono (regla 14: «Fijar a…» con selector de destinos); (b) publicar el **texto del motivo de asignación** (regla 17) como cadena traducible por colono para la ficha y la lista, y los destinos válidos o inválidos con la causa en texto.
4. **`colonos/necesidades`:** confirmar el **orden de gravedad de estados** (Agotada > En carencia > Urgente > Cubierta) y el de las cuatro necesidades para F1; confirmar si «colonos sin plaza» del resumen es sin vivienda.
5. **`colonos/atributos-y-habilidades`:** su pregunta 6 queda **aplazada a Alpha** (vista por oficio) y los fallecidos **sí** se consultan en la lista (filtro de estado), con sus habilidades congeladas.
6. **`colonos/ciclo-de-vida`:** confirmar que publica por colono los padres y la pareja **también de los fallecidos**, el nombre y un identificador estable para el desempate de la lista.
7. **`interfaz/avisos`:** anotar que `texto_min_px` se comparte también con el panel del colono y la lista (su dueño sigue siendo avisos).
8. **`partida/opciones-y-mods`:** «reducir movimiento» y la paleta de alto contraste también para estas pantallas.
9. **Índices (principal):** `mapa-de-sistemas.md` y el README de este subsistema (panel del colono y lista, borrador).

## Decisiones aplicadas como recomendadas (a confirmar por el usuario)

Cada una está marcada en el texto con `[PREGUNTA: aplicada la recomendada …]`:

1. **Preferencia de sesión** (regla 1): la ficha, el plegado, el orden y los filtros no se guardan en la partida.
2. **Ficha independiente de la selección del mundo** (regla 3): la lista y los enlaces abren la ficha sin seleccionar; con herramienta activa solo consulta.
3. **Posición y tamaño** (regla 4): panel lateral y lista acoplable, sin tapar tiempo, avisos, selector ni leyenda; medidas con captura.
4. **Motivo de trabajo** (regla 9): se enseña el texto que publica trabajo, sin reinterpretarlo.
5. **Fallecidos** (regla 13): solo se consulta lo que ciclo de vida y atributos publican; sin último puesto ni última actividad.
6. **Asignación manual** (regla 14): «Fijar a…» con selector de destinos en lista, sin modo nuevo de clic sobre el mapa.
7. **Columna «Actividad»** (regla 15): se incluye; es la primera que se quita si hay ruido.
8. **Necesidad más baja** (F1): gravedad del estado primero, luego nivel, luego orden fijo.
9. **Lector de pantalla** (regla 19): no es requisito del MVP; la estructura de texto completo ya lo permite.
10. **Vista por oficio** (Partes aplazadas): aplazada a Alpha; el MVP lo cubre con la lista y sus filtros.
11. **Resumen de la colonia** (regla 23): vive en la cabecera de la lista, con cada cifra enlazada a la lista filtrada.
12. **Refresco limitado** (regla 18): `refresco_panel_hz` provisional 2; resalte con contorno estático.

## Preguntas abiertas

Todas se han aplicado con la opción recomendada; el usuario las confirma o cambia en la revisión.

1. **[PREGUNTA: aplicada la recomendada]** Preferencia de sesión para la ficha, el plegado, el orden y los filtros (regla 1).
2. **[PREGUNTA: aplicada la recomendada]** Una ficha puede mostrarse sin seleccionar al colono en el mundo; con herramienta activa solo consulta (regla 3).
3. **[PREGUNTA: aplicada la recomendada]** Ancho y posición del panel y de la lista: los fija el ux-designer con captura (regla 4).
4. **[PREGUNTA: aplicada la recomendada]** El motivo de la asignación es el texto que publica trabajo (regla 9).
5. **[PREGUNTA: aplicada la recomendada]** Un fallecido no muestra último puesto ni última actividad (regla 13).
6. **[PREGUNTA: aplicada la recomendada]** «Fijar a…» abre un selector de destinos, sin modo nuevo de clic en el mapa (regla 14).
7. **[PREGUNTA: aplicada la recomendada]** La columna «Actividad» entra en la lista del MVP (regla 15).
8. **[PREGUNTA: aplicada la recomendada]** Gravedad de estado como primer criterio de «necesidad más baja» (F1).
9. **[PREGUNTA: aplicada la recomendada]** Lector de pantalla no obligatorio en el MVP (regla 19).
10. **[PREGUNTA: aplicada la recomendada]** Vista por oficio aplazada a Alpha; los fallecidos se consultan en la lista desde el MVP (Partes aplazadas).
11. **[PREGUNTA: aplicada la recomendada]** Resumen de la colonia en la cabecera de la lista (regla 23).
12. **[PREGUNTA: aplicada la recomendada]** `refresco_panel_hz` = 2 y resalte con contorno estático (regla 18).
13. **[PREGUNTA]** La descripción del juego no habla del panel ni de la lista: ¿hay algún requisito del usuario que no esté en las especificaciones de colonos? (se deja abierta, sin cambio de reglas).
