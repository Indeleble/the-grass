---
titulo: Pantallas de idioma y textos
sistema: interfaz/idioma-y-textos
estado: borrador
fecha: 2026-12-08
relacionados: [docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md, docs/10-sistemas/partida/opciones-y-mods/especificacion.md, docs/10-sistemas/partida/inicio-y-fin/pantallas.md, docs/10-sistemas/interfaz/capas-de-informacion/panel-del-colono.md, docs/10-sistemas/interfaz/avisos/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/40-decisiones/adr-0027-traduccion.md, docs/40-decisiones/adr-0026-identificadores-en-ingles.md]
---

# Pantallas de idioma y textos

## Resumen
Define lo que el jugador **ve y toca** en los cinco puntos donde `idioma-y-textos` llega a la interfaz: (1) la fila **Idioma** de Opciones → Juego; (2) la **marca de advertencia de textos** de un mod en el gestor y su descripción emergente; (3) la línea **Sexo** del panel del colono; (4) el **texto recortado** con puntos suspensivos y su descripción emergente; (5) el **calendario** con «Año N». Es un documento aparte dentro del subsistema (como `partida/inicio-y-fin/pantallas.md`): **las reglas son de `especificacion.md`** y de `partida/opciones-y-mods`; aquí solo se fijan contenido, textos, estados y accesibilidad. Borrador de la lente ux-designer; no cambia ninguna especificación aprobada.

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP` · Depende de: `interfaz/idioma-y-textos (reglas), partida/opciones-y-mods (reglas 4, 5, 15, 16, 17, 22, 27), colonos/ciclo-de-vida (sexo), interfaz/capas-de-informacion (panel del colono), partida/tiempo (fecha), interfaz/avisos (texto_min_px)` · Pilares: ninguno directo (soporte transversal)

## Origen en la descripción
La descripción no trata el idioma. Origen: `idioma-y-textos/especificacion.md` (aprobada el 2026-12-06), reglas 2, 3, 7, 11, 12, 14 y 15 y casos 3, 4, 6, 7, 11, 12 y 16; y `opciones-y-mods`, reglas 5, 17, 22 y 27.

## Visión general
Cinco piezas pequeñas, sin pantalla propia salvo el calendario:
- **Fila Idioma:** un selector, una acción, efecto al instante.
- **Marca de advertencia:** un hecho sobre un mod, nunca un diálogo.
- **Línea Sexo:** una línea más en la identidad del colono.
- **Recorte:** el comportamiento de cualquier texto que no cabe.
- **Calendario:** un popover con el año, la estación, el día y la hora.

Todas son presentación (`src/Game`): leen estados que ya existen (idioma activo, estado de textos de cada mod, sexo del colono, fecha) y la única acción que envían es guardar el idioma en el archivo de ajustes. Nada entra en el hash ni en el guardado de la partida.

## Fantasía del jugador
Cambia de idioma y todo cambia a la vez, sin reiniciar y sin perder dónde estaba. Si un mod de textos va mal, lo ve **si lo busca**, no se lo imponen: la partida sigue en su idioma con el respaldo. Lee a sus colonos con naturalidad, y un nombre largo nunca rompe la pantalla.

## Diseño detallado

### Convenciones de este documento
- **Claves:** `ui.<screen>.<element>` en inglés (ADR-0027 D2). Los textos de las tablas son el contenido por defecto de `data/locale/en/` y `data/locale/es/`.
- **Estilo** (especificación, reglas 5 y 6): inglés británico; español neutro con tuteo; mayúscula solo inicial; sin punto final en etiquetas, botones y descripciones de una línea; comillas «…» en español y “…” en inglés; entre número y unidad, espacio que no se parte.
- **Accesibilidad común** (no se redefine; rigen `capas-de-informacion`, regla 11, y `avisos`): texto ≥ `texto_min_px` y contraste WCAG 2.1 AA (4,5:1) sobre fondo propio; **nada solo por color** (todo estado lleva forma, icono o texto además del color); foco de teclado siempre visible; todo operable con teclado y ratón, y con mando donde exista (en el MVP el mando queda fuera en las pantallas de partida, `camara-y-controles`; `idioma-y-textos` pide que el selector lo admita como el resto de opciones, así que se especifica aquí).
- **Maquetación:** cada pantalla aguanta **+40 %** de texto (`text_growth_margin_pct`, regla 12) y se prueba con el pseudoidioma.

---

### 1. Fila «Idioma» (Opciones → Juego)

**Dónde.** Primera fila de la sección **Juego** (`opciones-y-mods`, regla 27). Va la primera para que un jugador que no entiende el idioma actual la encuentre por posición. Es una fila de formulario como las demás: etiqueta a la izquierda, control a la derecha.

**Contenido exacto**

| Elemento | Clave | English | Español |
|---|---|---|---|
| Etiqueta de la fila | `ui.options.game.language.label` | Language | Idioma |
| Descripción emergente de la fila | `ui.options.game.language.tooltip` | Choose the language of the game's text | Elige el idioma de los textos del juego |
| Entradas de la lista | — (no es una clave del juego) | El nombre propio que trae el archivo de cada idioma: «English», «Español», … | igual |
| Marca de la entrada elegida | — | Icono ✓ (más negrita) | igual |
| Sección y botón de la sección | `ui.options.game.title`, `ui.options.game.reset` | Game · Reset | Juego · Restablecer |

**Lista de idiomas.** Los instalados, también los de mods **activos** (regla 27). Orden: primero los del juego base (English, Español), después los de mods en el orden de carga. Cada entrada se escribe **en su propio nombre y en su propia tipografía**; el nombre **no** se traduce, es el mismo en todos los idiomas de la interfaz. Si dos idiomas tienen el mismo nombre, se añade el código entre paréntesis para distinguirlos: «Español (es-MX)». Un idioma solo aparece si su archivo tiene nombre y cabecera válidos (especificación, caso 4).

**Estados del control**

| Estado | Qué se ve | Cómo se llega |
|---|---|---|
| Sin foco | Caja con el nombre del idioma activo y una flecha ▾ a la derecha | Estado normal |
| Cursor encima | Fondo algo más claro y descripción emergente de la fila (tras el retardo habitual) | Ratón |
| Con foco | Contorno de foco visible (grosor ≥ 2 px, contraste ≥ 3:1 con su entorno) | Tab / Mayús+Tab, mando |
| Abierto | Lista bajo la caja (o encima si no cabe), con la entrada activa resaltada con fondo **y** un marco; la elegida lleva ✓ y negrita | Clic, Intro, Espacio, Alt+↓, botón A del mando |
| Entrada resaltada | Fondo de resalte + marco; no es lo mismo que elegida | Ratón encima, ↑ ↓ |
| Aplicando | No hay estado visible: el cambio es inmediato; la fila y el resto de la pantalla se recomponen en el mismo fotograma lógico | Elegir una entrada |

**Interacción**
1. **Elegir** (clic en una entrada, Intro o Espacio con una resaltada, A en el mando): se aplica **al instante**, la lista se cierra, el **foco se queda en el selector** y la pantalla se recompone en el nuevo idioma conservando el desplazamiento (especificación, «Estados y transiciones»). No hay botón «Aplicar», ni confirmación, ni aviso de «idioma cambiado»: el propio texto cambiando es la confirmación. Resaltar una entrada (↑ ↓) **no** aplica nada.
2. **Cerrar sin cambiar:** Esc, B en el mando o clic fuera. El foco vuelve al selector y no cambia nada.
3. **Teclado:** Tab y Mayús+Tab entran y salen de la fila como de cualquier otra. Con el selector abierto: ↑ ↓ mueven el resalte, Inicio y Fin saltan al primero y al último, escribir letras salta a la siguiente entrada cuyo nombre empieza por ellas, Intro o Espacio eligen. Con la lista larga (muchos mods), la lista se desplaza y mantiene visible la entrada resaltada.
4. **Mando:** D-pad o stick arriba/abajo mueven el resalte, A elige, B cierra. La navegación entre filas sigue la del resto de opciones.
5. **«Restablecer»** (`ui.options.game.reset`) devuelve las opciones de Juego a su valor de fábrica y **también** el idioma al por defecto (especificación, regla 2) y borra el ajuste guardado. Pide la confirmación de la sección (`opciones-y-mods`, regla 5):

| Elemento | Clave | English | Español |
|---|---|---|---|
| Título del diálogo | `ui.options.game.reset_dialog.title` | Reset game options | Restablecer opciones del juego |
| Cuerpo | `ui.options.game.reset_dialog.body` | This returns every option in this section to its default, including the language. | Esto devuelve todas las opciones de esta sección a su valor de fábrica, incluido el idioma. |
| Botones | `ui.common.cancel`, `ui.options.game.reset_dialog.confirm` | Cancel · Reset | Cancelar · Restablecer |

El foco inicial del diálogo es «Cancelar»; Esc = Cancelar. Si el idioma por defecto es distinto del activo, la pantalla se recompone al confirmar y el foco vuelve al botón «Restablecer» de la sección.

**Casos límite**
- **Un solo idioma disponible** (el español no está instalado, por ejemplo): el selector se muestra igual con una sola entrada; no se oculta ni se deshabilita (un control que desaparece se lee peor).
- **Idioma guardado que ya no existe** (especificación, regla 15): el selector muestra el idioma por defecto como elegido y **no** avisa ni borra el ajuste; al reinstalar el mod, vuelve el idioma guardado y el selector lo marca.
- **Un mod que trae el idioma activo se desactiva** (en el menú principal, gestor de mods): al volver a Juego, el selector muestra el idioma por defecto; la pantalla ya se recompuso al desactivarlo.
- **Nombre de idioma muy largo:** se recorta con puntos suspensivos (sección 4); la descripción emergente lleva el nombre completo. El código se añade solo en caso de nombres repetidos.
- **Nombre con caracteres que la tipografía no cubre** (regla 13: fuera del latino con acentos sin mod de tipografía): se muestra lo que la tipografía permita; la entrada sigue siendo elegible. [PREGUNTA: aplicada la recomendada, ver «Preguntas abiertas», 3]
- **Cambio con la fila en un diálogo o con un aviso abierto:** se recompone todo al instante (especificación, caso 13).
- **Fallo al guardar el ajuste:** el idioma sigue cambiado en la sesión; el aviso del archivo de ajustes es el de `opciones-y-mods`, caso 1 (no se redefine aquí).
- **Menú en partida:** el mismo selector (regla 1 de opciones), el tiempo ya está en pausa por abrir el menú.

---

### 2. Marca de advertencia de textos de un mod (gestor de mods)

**Dónde.** En la fila del mod, junto a las demás marcas de compatibilidad (`opciones-y-mods`, regla 22: «sin alto contraste», «añade teclas», «ejecuta código»…). Solo aparece si el mod aporta textos o idiomas **y** tiene al menos un fallo de textos. Es una **advertencia, no un estado**: el mod sigue Activo y el jugador puede dejarlo así. En partida (gestor en lectura, regla 16) la marca se ve igual.

**La marca.** Un icono de triángulo con «!» (forma, no solo color: ámbar con borde oscuro) **y** el texto corto al lado. Tamaño de letra ≥ `texto_min_px`.

| Elemento | Clave | English | Español |
|---|---|---|---|
| Texto de la marca | `ui.mods.text_warning.badge` | Text warning | Aviso de textos |
| Título de la descripción emergente | `ui.mods.text_warning.title` | Text problems in this mod | Fallos de textos de este mod |
| Pie con consecuencia | `ui.mods.text_warning.footer` | The game uses fallback text; nothing else changes | El juego usa el texto de respaldo; nada más cambia |
| Línea de resumen por tipo | véase la tabla de tipos | | |
| Cuando hay más líneas de las visibles | `ui.mods.text_warning.more` | `{count, plural, one {and # more} other {and # more}}` | `{count, plural, one {y # más} other {y # más}}` |

**Tipos de fallo y su línea.** Una línea por fallo, agrupadas por tipo en este orden (el más grave primero). Los datos técnicos (ruta del archivo, clave, código de idioma) son identificadores y se muestran **literales, en letra monoespaciada, sin traducir** (especificación, regla 16: lo técnico sale en inglés; nunca un ID como si fuera texto del juego, por eso van aparte, tras dos puntos).

| # | Tipo (caso de la especificación) | Clave | English | Español |
|---|---|---|---|---|
| 1 | Archivo mal formado (reglas 14, caso 7) | `ui.mods.text_warning.malformed_file` | Malformed file: `{file}` | Archivo mal formado: `{file}` |
| 2 | Idioma no ofrecido por nombre o cabecera inválidos (caso 4) | `ui.mods.text_warning.language_not_offered` | Language not offered, invalid name or header: `{file}` | Idioma no ofrecido, nombre o cabecera no válidos: `{file}` |
| 3 | Ciclo de respaldo (caso 3) | `ui.mods.text_warning.fallback_cycle` | Fallback loop in language `{language}`; its fallback is ignored | Ciclo de respaldo en el idioma `{language}`; se ignora su respaldo |
| 4 | Entrada descartada (casos 7 y 16) | `ui.mods.text_warning.discarded_entry` | Entry discarded: `{key}` ({reason}) | Entrada descartada: `{key}` ({reason}) |
| 5 | Nombre sin género, hereda el anterior (caso 6) | `ui.mods.text_warning.gender_inherited` | Name without gender, keeps the previous one: `{key}` | Nombre sin género, conserva el anterior: `{key}` |

Motivos de una entrada descartada (`{reason}`):

| Motivo | Clave | English | Español |
|---|---|---|---|
| Hueco ausente en la frase | `ui.mods.text_warning.reason.missing_slot` | a required slot is missing | falta un hueco obligatorio |
| Plural sin forma `other` | `ui.mods.text_warning.reason.plural_without_other` | plural without the “other” form | plural sin la forma «other» |
| Parámetro que el juego no pasa | `ui.mods.text_warning.reason.unknown_parameter` | the game does not provide this parameter | el juego no pasa este parámetro |

(Las comillas del motivo de plural cambian por idioma: “other” en inglés, «other» en español; «other» es el nombre técnico de la forma y no se traduce.)

**La descripción emergente**
- **Cuándo sale:** al pasar el cursor por la marca **o por la fila**, y al **tener el foco de teclado** en la fila del mod (no solo con ratón). Se cierra con Esc, al mover el cursor o al perder el foco. Además, el **detalle del mod** (regla 22) repite la misma lista de forma permanente mientras la fila está seleccionada, para que no dependa de una descripción emergente (propuesta a `opciones-y-mods`, ver «Propuestas»).
- **Forma:** fondo propio opaco, contraste AA, ancho máximo fijo y las líneas **se ajustan a varias líneas, nunca se recortan** (la descripción es el sitio donde el texto completo se lee). Se coloca sin salirse de la pantalla ni tapar la fila del mod.
- **Contenido:** título, la lista de fallos agrupada por tipo (cada línea de un tipo, con una viñeta ●; los tipos separados) y el pie. Con más de `mod_text_warning_max_lines` líneas (dato, valor propuesto 8) se muestran las primeras y una línea final «y N más»; la lista completa está en el detalle del mod.
- **Sin dos mensajes iguales:** varios fallos del mismo tipo y clave no se repiten.

**Estados de la fila** (de este aspecto)

| Estado del mod | Marca |
|---|---|
| Sin textos, o con textos sin fallos | Ninguna |
| Con uno o más fallos | «Aviso de textos» |
| Con fallos pero **Con error** o **Incompatible** por otra causa | Ambas marcas; la de textos no sustituye al estado |
| Desactivado | Ninguna: los fallos se detectan al validar al activar o al arrancar (regla 18); un mod desactivado no se valida [PREGUNTA: aplicada la recomendada, ver «Preguntas abiertas», 4] |

**Casos límite**
- **Mod con 40 fallos de entrada:** la descripción muestra las primeras `mod_text_warning_max_lines` y «y N más»; la fila lleva una sola marca.
- **Ruta o clave muy larga:** se parte en varias líneas en la descripción; en el detalle del mod, igual (nunca recorte de datos técnicos aquí).
- **Mod cuyo único fallo es el ciclo de respaldo:** el mod sigue activo y su idioma sigue disponible en el selector, con su respaldo ignorado; el texto de la línea dice «se ignora su respaldo». [PREGUNTA: aplicada la recomendada, ver «Preguntas abiertas», 2]
- **El mismo fallo en partida:** no hay diálogo ni aviso (especificación, regla 14); solo la marca, vista desde el gestor.
- **Cambio de idioma con la descripción abierta:** se recompone al instante (los datos técnicos no cambian).

---

### 3. Línea «Sexo» del panel del colono

**Dónde.** En el bloque **Identidad y estado** (`panel-del-colono.md`, regla 6), en este orden: nombre, **sexo**, edad, etapa, estado. Es una línea de solo lectura, etiqueta y valor, con el mismo estilo que «Edad». No se muestra orientación y **no existe ninguna clave que la mencione** (especificación, regla 7).

| Elemento | Clave | English | Español |
|---|---|---|---|
| Etiqueta | `ui.colonist_panel.identity.sex.label` | Sex | Sexo |
| Valor, mujer | `ui.colonist_panel.identity.sex.female` | female | mujer |
| Valor, hombre | `ui.colonist_panel.identity.sex.male` | male | hombre |
| Valor, dato no disponible | `ui.colonist_panel.identity.sex.unknown` | not available | sin datos |

Se lee «Sexo: mujer» / «Sex: female». La etiqueta y el valor son dos textos (el valor en minúscula, como en el glosario), nunca uno compuesto.

**Estados:** siempre visible mientras el colono exista; igual en un **fallecido** (el sexo es un dato permanente de la ficha). Con el sexo no obtenible (especificación, regla 7, rama `other`), muestra «sin datos» / «not available» (texto, no solo un guion).

**Textos del panel que concuerdan con el sexo** (especificación, regla 7; plantilla con `{sex, select, female {…} male {…} other {…}}`):

| Elemento | Clave | English | Español (mujer / hombre / other) |
|---|---|---|---|
| Estado fallecido | `ui.colonist_panel.status.deceased` | Deceased | Fallecida / Fallecido / Fallecimiento registrado |
| Estado embarazada | `ui.colonist_panel.status.pregnant` | Pregnant | Embarazada (solo existe para mujeres; sin rama de hombre) |

La línea de fallecimiento («Fallecida el Año 3 · Día 7, Primavera, a los 42 años, de …») sigue la plantilla de ciclo de vida y el formato de fecha de la sección 5. Los nombres propios entran tal cual como parámetro, sin traducir ni declinar (regla 7); un nombre largo no rompe la línea: ver sección 4.

**Accesibilidad.** El sexo se dice con **palabra**, no con icono ni color. La línea no distingue por tono de color entre mujer y hombre.

**Casos límite:** nombre con apóstrofo o llaves (O'Neil) se muestra literal (caso 10); cambio de idioma con el panel abierto, se recompone y conserva el desplazamiento y el foco.

---

### 4. Texto recortado con puntos suspensivos y su descripción emergente

Se aplica cuando un texto no cabe en su control aun con **+40 %** (especificación, regla 12 y casos 11 y 12). Orden de preferencia, de mejor a peor, para cada control:
1. **Que quepa.** El control crece o se ajusta a más líneas si su diseño lo permite (botones, títulos, cuerpos de diálogo, etiquetas de formulario, descripciones). **Prohibido** bajar el texto por debajo de `texto_min_px` para que quepa.
2. **Más líneas** hasta el máximo de líneas del control.
3. **Recorte con puntos suspensivos**, solo en controles de ancho fijo y **una línea**: nombres en listas, nombres de idioma en el selector, filas de la lista de mods, celdas de tabla.

**Aspecto del recorte**
- Se corta en un límite de carácter completo (nunca a mitad de un par de sustitución ni de un carácter con acento combinado) y se añade **un solo carácter «…»** (U+2026) al final, **sin espacio antes**, de modo que el conjunto quepa.
- El texto recortado conserva siempre su comienzo; en una ruta o nombre propio el comienzo es lo que identifica. Un texto con parte numérica o de unidad esencial («12 m») no se recorta por en medio de la unidad: se recorta el texto que la precede.
- El recorte no cambia el color ni el estilo, pero el control **recortado se distingue por el propio «…»** (una señal de texto, no de color).

**Descripción emergente del texto completo**
- Contiene **exactamente el texto completo**, nada más (sin título, sin consejos), en el idioma activo; ajustado a varias líneas, con ancho máximo, fondo propio y contraste AA, sin salirse de la pantalla.
- **Cuándo sale:** al pasar el cursor tras el retardo habitual de las descripciones emergentes, y **al recibir el foco de teclado o de mando** el control (o su fila). Solo existe si el texto está **realmente recortado**; un texto que cabe no la lleva.
- **Alternativa sin descripción emergente:** un texto recortado dentro de algo que no recibe foco (etiqueta suelta) debe tener su texto completo en otra parte accesible (el detalle de la fila, el panel del colono o el pie de la pantalla). Ningún recorte deja el texto inaccesible a quien usa teclado o mando.
- Se cierra con Esc, al mover el cursor o al perder el foco. Se recompone al cambiar el idioma con ella abierta.

| Elemento | Clave | Nota |
|---|---|---|
| Recorte | — (no es texto) | El «…» lo añade el control, no el idioma |
| Texto completo | el de cada control | La descripción emergente reutiliza la clave del texto; no hay clave nueva |

**Casos límite**
- **Nombre del último colono en la pantalla de final:** se parte en dos líneas, no se recorta (`inicio-y-fin/pantallas.md`, caso 11): es el caso 1 de preferencia, no el 3.
- **Nombres en listas** (colonos, mods, idiomas): una sola línea, nunca partida (especificación, caso 11).
- **Texto de un mod que supera el margen:** se recorta igual; no es error de carga (especificación, caso 12).
- **Texto de solo «…»** (control demasiado estrecho): un control no puede ser tan estrecho que no muestre al menos 3 caracteres más el «…»; es defecto de maquetación y lo detecta la prueba del pseudoidioma.
- **Escala de texto grande:** primero más líneas o paneles que pasan de lateral a inferior (patrón de `inicio-y-fin/pantallas.md`, caso 12); el recorte es el último recurso.

---

### 5. Calendario: «Año N»

**Contexto.** La fecha corta del indicador de la interfaz es «Día 12, Primavera» (con hora, «Día 12, Primavera · 14:30») y **no lleva año** (especificación, regla 11). El **año** sale en el calendario. La especificación habla de «panel de calendario o de partida», pero ninguna especificación aprobada lo define: aquí se propone un **popover mínimo** y el formato largo de fecha que usan los demás sitios con año. [PREGUNTA: aplicada la recomendada, ver «Preguntas abiertas», 1]

> **Nota 2026-12-08 (admin, decisión del usuario: valen las claves del código, textos-traducibles 013).** La tabla se alinea con `WorldDateFormatter`: `ui.calendar.date`, `date_time`, `time` y `year`. Desaparecen `date_short`, `date_short_time`, `date_long` y `date_long_time`: hay **una sola forma de fecha** (sin año) y una de fecha con hora. Donde este documento dice «fecha corta» se lee `date`; donde dice «fecha larga» o «formato largo» (también en «Propuestas», 2, y «Preguntas abiertas», 1) se lee el texto `ui.calendar.year` **y** el texto `date` (o `date_time`), como dos textos, sin clave combinada. Las estaciones usan las claves de contenido que pide el código (`seasons.<id>.name`).
> [PREGUNTA: aplicada la recomendada — sin forma larga combinada: la regla 11 de la especificación y `partida/tiempo` no la exigen; los sitios con año enseñan año y fecha como dos textos. Alternativa: añadir una clave `ui.calendar.date_year` si se quieren en una sola frase ordenable por idioma.]

**Fechas** (el año sale en el calendario, el panel de final, el rótulo «Partida terminada», la muerte en el panel del colono y las ranuras de guardado):

| Elemento | Clave | English | Español |
|---|---|---|---|
| Año | `ui.calendar.year` | `Year {year}` | `Año {year}` |
| Fecha | `ui.calendar.date` | `Day {day}, {season}` | `Día {day}, {season}` |
| Fecha con hora | `ui.calendar.date_time` | `Day {day}, {season} · {time}` | `Día {day}, {season} · {time}` |
| Hora | `ui.calendar.time` | `{hour}:{minute}` | `{hour}:{minute}` |
| Estaciones | `seasons.<id>.name` | Spring, Summer, Autumn, Winter | Primavera, Verano, Otoño, Invierno |

`{year}` y `{day}` son enteros **sin separador de miles** (un año es un ordinal, no una cantidad: «Año 1234»; ver «Preguntas abiertas», 5). `{time}` es siempre 24 h («14:30»). El formato no depende del sistema operativo.

**El popover del calendario**
- **Cómo se abre:** clic, Intro o A del mando sobre el indicador de fecha y hora de la interfaz (sin tecla propia en el MVP). Se cierra con el mismo gesto, Esc, B o un clic fuera. No es modal, **no pausa** y no cambia la velocidad.
- **Contenido, de arriba abajo** (solo lectura):
  1. **Año** en tamaño mayor: «Año 3» / «Year 3».
  2. **Fecha**: «Día 12, Primavera» y la hora, «14:30».
  3. **Las cuatro estaciones** en fila, en su orden, la actual marcada con un **marco y una marca ▲ encima, además del color**; cada una con su nombre escrito.
- No muestra cuántos días quedan, qué viene ni valoraciones (nada que se anticipe, como en `inicio-y-fin/pantallas.md`, regla 20). No hay botones.
- **Foco:** el indicador es focusable; al abrir, el foco pasa al popover (como un panel modal ligero) y al cerrar vuelve al indicador.

**Estados:** cerrado (solo el indicador con la fecha corta), abierto. En la partida **Terminada** el indicador sigue contando la fecha y el rótulo de `inicio-y-fin/pantallas.md` (regla 15) usa la fecha larga. Sin partida (menús), no hay indicador.

**Casos límite**
- **Año muy grande (partida de miles de años):** el número se muestra completo; el popover se ensancha o el texto se ajusta en dos líneas antes de recortarse.
- **Cambio de idioma con el popover abierto:** se recompone al instante con los mismos valores.
- **Tiempo Detenido** (creación): no hay indicador ni popover.
- **Estación o día fuera de lo conocido** (dato corrupto): `[[clave]]` y diagnóstico (especificación, regla 4); nunca vacío.

---

## Estados y transiciones
No hay máquina de estados nueva. Transversal a las cinco piezas: el idioma activo cambia por la fila (sección 1) o al cargar el ajuste, y **todo** lo visible se recompone sin perder foco ni desplazamiento (especificación, «Estados y transiciones»).

## Interacción con otros sistemas
| Sistema | Qué usa este documento | Dueño de la pantalla |
|---|---|---|
| `partida/opciones-y-mods` | Sección Juego, «Restablecer», gestor de mods y sus marcas | Opciones y mods la pantalla; aquí el contenido de la fila y de la marca |
| `colonos/ciclo-de-vida` | Sexo del colono | Capas de información (panel); aquí la línea y sus textos |
| `partida/tiempo` | Estación, día, hora, año | Tiempo (valores); aquí el formato y el popover |
| `interfaz/avisos` | `texto_min_px`, tono del texto | Avisos |
| `partida/inicio-y-fin` | Pantalla de final y rótulo con fecha | Inicio y fin; ver propuestas |

## Fórmulas
No hay fórmulas propias. La del pseudoidioma es de la especificación (F única).

## Casos límite
Los de cada pieza están en su sección. Generales:
1. **Texto ausente en el idioma activo:** el de respaldo, sin marca (regla 4). Si falta también en inglés, `[[clave]]`; nunca vacío.
2. **Idioma con textos más cortos que el inglés:** nada que hacer; los controles no se estrechan para eso.
3. **Pseudoidioma:** solo en pruebas y en una captura revisada por el usuario; no aparece en el selector.

## Dependencias
| Especificación | Fuerza | Interfaz | Aprobada |
|---|---|---|---|
| `interfaz/idioma-y-textos/especificacion.md` | Fuerte | Reglas 2, 3, 7, 11, 12, 14, 15 | Sí |
| `partida/opciones-y-mods` | Fuerte | Reglas 4, 5, 16, 17, 22, 27 | Sí |
| `colonos/ciclo-de-vida` | Fuerte | Sexo | Sí |
| `interfaz/capas-de-informacion/panel-del-colono.md` | Débil | Identidad y estado | Sí |
| `partida/tiempo` | Débil | Fecha y hora | Sí |
| `interfaz/avisos` | Débil | `texto_min_px` | Sí |

## Parámetros (van a data/)
Los de esta sección son de presentación y propuestos; los pone la sesión principal en `data/` cuando haya historia.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `mod_text_warning_max_lines` (nuevo) | 8 | 4–20 | La descripción emergente se vuelve un muro | Se ve poco y todo cae en «y N más» | Sección 2 |
| `text_growth_margin_pct` (existente) | 40 | 20–100 | Recortes tempranos | Textos que se cortan o solapan | Sección 4 |
| `texto_min_px` (existente, de avisos) | — | — | — | Texto ilegible | Todas |

El retardo de las descripciones emergentes es el general de la interfaz; si no existe, se propone `tooltip_delay_ms` (no se inventa aquí el valor).

## Requisitos visuales y sonoros
- Tipografía: latino con acentos (regla 13). Los puntos suspensivos son el carácter «…», no tres puntos.
- Iconos: triángulo de advertencia, ✓ de elegido, ▾ de desplegable, ▲ de estación actual. Cada uno va acompañado de texto o de forma distinta del color.
- Sonido: ninguno.
- Capturas: la fila abierta en los dos idiomas, la descripción emergente de una marca con los cinco tipos, el panel del colono con las tres variantes de sexo, un nombre recortado con su descripción y el calendario con el pseudoidioma.

## Requisitos de interfaz
- Todo texto es una clave (`ui.<screen>.<element>`); ningún literal en código ni en datos de simulación (CLAUDE.md, ADR-0027).
- Cada control con texto variable es probado con el pseudoidioma (+40 %) sin solapes ni salidas de pantalla.
- Selector, marca, popover y descripciones se operan con teclado y, donde exista, con mando.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| `interfaz/idioma-y-textos/especificacion.md` | Todas las reglas citadas | Reglas 2 a 4, 7, 11, 12, 14, 15; casos 3, 4, 6, 7, 11, 12, 16 |
| `partida/opciones-y-mods` | Selector, marcas, «Restablecer» | Reglas 4, 5, 16, 17, 22, 27 |
| `partida/inicio-y-fin/pantallas.md` | Modelo del documento; fecha del final y del rótulo | Reglas 13 y 15 |
| `interfaz/capas-de-informacion/panel-del-colono.md` | Línea de sexo, fecha de fallecimiento | Regla 6 |

## Propuestas a especificaciones aprobadas (no se editan aquí; las lleva la sesión principal)
1. **`partida/opciones-y-mods`, regla 22:** que el **detalle del mod** liste también los fallos de textos de la sección 2 (el detalle ya existe para el aviso de reloj y azar), para que no dependan de una descripción emergente (accesibilidad). Y precisar que la marca solo aparece en mods activos.
2. **`partida/inicio-y-fin/pantallas.md` (reglas 13.2 y 15) y `panel-del-colono.md` (regla 6):** hoy escriben «Año N, estación, día D» y «Primavera, año 3, día 7»; la regla 11 de idioma y textos fija otro orden. Unificar con el formato largo de la sección 5 («Año 3 · Día 7, Primavera»).
3. **`partida/tiempo`:** nombrar el indicador de fecha y hora y el popover de calendario como interfaz propia o derivada (hoy ninguna especificación lo define).
4. **`pruebas.md` de este subsistema:** añadir los «Criterios propuestos» de abajo.

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada, 2026-12-08] Sin forma larga de fecha combinada (ver la nota de la sección 5).

Las ocho preguntas (calendario como popover del indicador de fecha, mod con ciclo de respaldo activo con advertencia, glifos de mods tal cual, marca solo en mods activos, año sin separador, orden base y luego mods, selector en la primera fila de Juego y «Sexo: sin datos») las respondió el usuario el 2026-12-06 con la primera opción de cada una, la recomendada ya aplicada en el texto. Quedan decididas.

1. **[PREGUNTA: aplicada la recomendada]** ¿Qué es el «panel de calendario o de partida» de la regla 11? Opciones: **(A, recomendada)** un popover mínimo al pulsar el indicador de fecha, con año, estación, día, hora y las cuatro estaciones, más el formato largo «Año 3 · Día 12, Primavera» en los sitios que ya sacan año (final, rótulo, panel del colono, ranuras); (B) no crear popover y que «Año N» salga solo en esos sitios; (C) un panel de partida mayor con estadísticas (más alcance, no recomendado).
2. **[PREGUNTA: aplicada la recomendada]** Un mod que cierra un ciclo de respaldo (caso 3: «se marca con error» en su fila): ¿sigue activo con la marca de advertencia o pasa al estado **Con error**? Opciones: **(A, recomendada)** sigue activo, con marca de advertencia (coherente con `opciones-y-mods`, regla 22, que lo lista bajo la marca de advertencia); su idioma sigue ofrecido y solo se ignora su respaldo; (B) pasa a **Con error** y se desactiva (contradice «nunca se rechazan por culpa de un mod»).
3. **[PREGUNTA: aplicada la recomendada]** Nombre de idioma de un mod con glifos que la tipografía no cubre: **(A, recomendada)** se muestra tal cual y la entrada sigue siendo elegible, y el mod trae su tipografía (regla 13); (B) añadir «(código)» tras el nombre cuando falten glifos.
4. **[PREGUNTA: aplicada la recomendada]** ¿La marca de textos se ve en mods desactivados? **(A, recomendada)** No: solo en activos (se validan al activar o arrancar; regla 18); (B) validar también los desactivados al abrir el gestor (más coste y trabajo para el mismo dato).
5. **[PREGUNTA: aplicada la recomendada]** Separador de miles en el año («Año 1,234» o «Año 1234»): **(A, recomendada)** sin separador (el año es un ordinal); (B) con separador como las cantidades (regla 9).
6. **[PREGUNTA: aplicada la recomendada]** Orden del selector de idiomas: **(A, recomendada)** juego base primero, después mods en orden de carga; (B) alfabético por nombre propio; (C) por código.
7. **[PREGUNTA: aplicada la recomendada]** Acceso al selector si el jugador no entiende el idioma actual: **(A, recomendada)** fila primera de la sección Juego, sin duplicar la etiqueta; (B) añadir «Language» fijo en inglés junto a la etiqueta cuando el idioma activo no sea inglés (texto sin traducir, rompe la regla de «todo texto es una clave»).
8. **[PREGUNTA: aplicada la recomendada]** Sexo no disponible en el panel del colono: **(A, recomendada)** «Sexo: sin datos» / «Sex: not available»; (B) ocultar la línea (un dato que desaparece se lee peor).

---

## Criterios propuestos
Para añadir a `pruebas.md` de este subsistema (no se editan aquí). Formato: dado/cuando/entonces. Los marcados «UI» se comprueban con captura y revisión del usuario; el resto, con test automatizado donde sea lógica (formato, plantilla, recorte).

**Fila Idioma**
- **CP-01 (UI).** Dado Opciones → Juego, entonces la primera fila es «Idioma» / «Language» y su selector muestra el nombre propio del idioma activo.
- **CP-02.** Dado el selector abierto con `en`, `es` y un idioma de mod, entonces las entradas se escriben con el nombre que trae cada archivo y no con el idioma de la interfaz; la activa lleva ✓ además de resalte.
- **CP-03.** Dado un idioma elegido, cuando se confirma, entonces la pantalla se recompone al instante sin reiniciar, el foco queda en el selector, el desplazamiento se conserva y el ajuste se escribe en el archivo de ajustes y no en la partida ni en el hash.
- **CP-04.** Dado el selector abierto, cuando se resalta una entrada con ↑ ↓ sin confirmar y se pulsa Esc, entonces no cambia el idioma ni el ajuste y el foco vuelve al selector.
- **CP-05.** Dado el selector, cuando se usa solo el teclado (Tab, Intro/Espacio, ↑ ↓, Inicio, Fin, letras, Esc), entonces se puede abrir, recorrer, elegir y cerrar; igual con el mando (D-pad, A, B) donde exista.
- **CP-06.** Dado «Restablecer» en Juego, cuando se confirma, entonces el idioma pasa al por defecto (el del sistema si existe, si no inglés), el ajuste guardado se borra y el foco vuelve al botón; cuando se cancela, no cambia nada. El foco inicial del diálogo es «Cancelar».
- **CP-07.** Dado un idioma guardado cuyo mod está desactivado, entonces el selector marca el idioma por defecto, el ajuste guardado se conserva y al reactivar el mod vuelve ese idioma.
- **CP-08.** Dado el nombre de idioma más largo con +40 %, entonces se recorta con «…» y su descripción emergente lleva el nombre completo; dos idiomas con el mismo nombre se distinguen con el código entre paréntesis.

**Marca de advertencia de mod**
- **CP-09.** Dado un mod con un archivo de textos mal formado, entonces su fila lleva «Aviso de textos» (icono y texto) y su descripción emergente lista «Archivo mal formado: `<archivo>`».
- **CP-10.** Dado un mod con, respectivamente, una entrada descartada (con su motivo), un nombre sin género heredado, un ciclo de respaldo y un idioma con cabecera inválida, entonces la descripción lista cada tipo con su línea de la sección 2 y los datos técnicos literales sin traducir.
- **CP-11.** Dado un mod sin fallos de textos, o sin textos, entonces no lleva marca.
- **CP-12.** Dado un mod con más de `mod_text_warning_max_lines` fallos, entonces la descripción muestra esas líneas y «y N más»; los fallos repetidos no se duplican.
- **CP-13.** Dado un mod con la marca, cuando la fila recibe el foco de teclado, entonces sale la descripción; al pulsar Esc se cierra.
- **CP-14.** Dado un mod con la marca durante una partida, entonces no aparece ningún diálogo ni aviso y los textos con fallo usan el texto de respaldo.
- **CP-15.** Dado un mod con ciclo de respaldo, entonces permanece activo, su idioma se ofrece en el selector y el respaldo del idioma se ignora.

**Sexo y concordancia**
- **CP-16.** Dado un colono mujer, uno hombre y uno sin sexo disponible, entonces el panel muestra «Sexo: mujer», «Sexo: hombre» y «Sexo: sin datos» (y «Sex: female / male / not available» en inglés).
- **CP-17.** Dado un colono fallecido de cada sexo, entonces el estado dice «Fallecida» o «Fallecido» según el sexo; con sexo no disponible, «Fallecimiento registrado».
- **CP-18.** Dado todo el conjunto de claves de texto, entonces ninguna clave menciona la orientación.
- **CP-19.** Dado un colono con nombre «O'Neil» o con llaves, entonces el panel lo muestra literal.

**Recorte**
- **CP-20.** Dado un texto de una línea que no cabe en un control de ancho fijo con +40 %, entonces termina en un solo «…», sin cortar un carácter compuesto, sin salirse de su control ni solaparse con otro, y el tamaño de letra no baja de `texto_min_px`.
- **CP-21.** Dado un texto recortado, cuando el cursor o el foco están en él, entonces la descripción emergente muestra exactamente el texto completo; un texto que cabe no lleva descripción.
- **CP-22.** Dado un texto recortado en un elemento sin foco, entonces su texto completo está accesible en otro lugar de la pantalla.
- **CP-23.** Dado el nombre del último colono en el panel de final, entonces se parte en dos líneas y no se recorta.
- **CP-24.** Dado el pseudoidioma (+40 %, `longitud_pseudo = (longitud × (100 + text_growth_margin_pct) + 99) div 100`), entonces ninguna de las cinco piezas rompe la maquetación.

**Calendario**
- **CP-25.** Dado «Día 12, Primavera» a las 14:30, entonces la fecha corta es «Día 12, Primavera» y con hora «Día 12, Primavera · 14:30» (en inglés «Day 12, Spring · 14:30»); la fecha corta no contiene el año.
- **CP-26.** Dado el popover abierto en el año 3, entonces muestra «Año 3» / «Year 3», la fecha, la hora en 24 h y las cuatro estaciones con la actual marcada con marco y ▲, además del color.
- **CP-27.** Dado el popover, entonces se abre y cierra con teclado y mando, el foco vuelve al indicador, no pausa ni cambia la velocidad y no muestra días restantes ni previsiones.
- **CP-28.** Dado un año de cuatro cifras, entonces se muestra sin separador de miles («Año 1234»).
- **CP-29.** Dado el cambio de idioma con el popover abierto, entonces se recompone al instante con los mismos valores.
- **CP-30.** Dado cualquier pieza, entonces el texto cumple WCAG 2.1 AA, ningún estado se dice solo con color y el foco es visible.
