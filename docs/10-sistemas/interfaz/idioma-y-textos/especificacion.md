---
titulo: Idioma y textos
sistema: interfaz/idioma-y-textos
estado: aprobado
fecha: 2026-12-08
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/40-decisiones/adr-0027-traduccion.md
  - docs/40-decisiones/adr-0026-identificadores-en-ingles.md
  - docs/40-decisiones/adr-0022-avisos.md
  - docs/10-sistemas/interfaz/avisos/especificacion.md
  - docs/10-sistemas/partida/opciones-y-mods/especificacion.md
  - docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md
  - docs/10-sistemas/interfaz/capas-de-informacion/panel-del-colono.md
  - production/informes/decisiones-2026-12-05.md
---

# Idioma y textos

## Resumen
El juego sale con **inglés** (texto de referencia y respaldo) y **español**, y admite más idiomas por mods. Esta especificación fija lo que el jugador **ve y hace** con los idiomas y los textos: cómo elige idioma, qué ve cuando falta una traducción, el estilo de cada idioma, cómo se nombra a los colonos en las frases, el formato visible de números, fecha, hora y unidades, y cuánto texto más largo debe aguantar cada pantalla. La mecánica (archivos PO, frases ICU, respaldo por clave, capas de mods) la decide [ADR-0027](../../../40-decisiones/adr-0027-traduccion.md) y no se repite aquí.

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP` · Depende de: `partida/opciones-y-mods`, `interfaz/avisos`, `colonos/ciclo-de-vida` · Pilares: ninguno directo (soporte transversal: ningún pilar se cumple si el jugador no entiende lo que lee)

## Origen en la descripción
La descripción del juego no trata el idioma. Este subsistema nace de decisiones del usuario del 2026-12-05 y 2026-12-06, registradas en `production/informes/decisiones-2026-12-05.md`: I3 (inglés de referencia y respaldo, más español), I4 (documentos de diseño en español), T1 a T11 y N1 a N12 (formato y mecánica del sistema, ADR-0027), la quinta y la sexta ronda (sexo de los colonos y concordancia) y las respuestas de la sesión de diseño de esta especificación (2026-12-06), marcadas «(D)».

## Visión general
**Qué es.** El conjunto de reglas visibles para el jugador sobre en qué idioma se le habla y cómo suenan los textos del juego: interfaz, nombres y descripciones de contenido, avisos y motivos, estados del gestor de mods, nombres de estación y formato de fecha y hora.

**Cómo interactúa el jugador.** Elige idioma en el menú de opciones y el cambio es inmediato. El resto es pasivo: lee. No hay acciones nuevas durante la partida.

**Qué perdería el juego sin él.** Cada historia de interfaz escribiría literales en un idioma y no habría criterio común de estilo, de concordancia con los colonos ni de qué mostrar cuando falta una traducción.

**Alcance.** Capa de **Presentación**: la simulación no maneja textos (ADR-0027 D5). No define la mecánica técnica ni el contenido de las traducciones concretas (se escriben con el contenido de cada sistema).

## Fantasía del jugador
No aplica: subsistema transversal. El jugador no lo nota cuando funciona: lee la partida en su idioma, con la misma claridad en ambos, y los colonos hablan de sí mismos con naturalidad (cada uno concuerda con su sexo). Lo nota cuando falla: un texto en otro idioma, una clave a la vista o una pantalla que se rompe con frases largas.

## Diseño detallado
### Reglas
1. **Idiomas del MVP (D, I3):** inglés (`en`, referencia y respaldo) y español (`es`). Un mod de datos puede añadir idiomas (ADR-0027 D6); el juego no distingue los suyos de los de un mod en la interfaz.
2. **Elegir idioma (D).** Un selector **Idioma** en Opciones, sección **Juego** (`partida/opciones-y-mods`). Lista los idiomas instalados, cada uno **escrito en su propio nombre** («English», «Español»; el nombre sale del archivo del idioma). El cambio es **inmediato**, sin reiniciar (T7), se guarda en el archivo de ajustes del jugador (por instalación, no en la partida) y no cambia el resultado de la simulación (ni el hash de estado ni el de datos). El botón **Restablecer** de la sección Juego devuelve el idioma al de la regla 3 (el del sistema, o inglés) y borra el ajuste guardado (decisión del usuario, 2026-12-06, pregunta 9).
3. **Idioma por defecto (D).** Si el ajuste no existe (primer arranque), se usa el idioma del sistema si el juego lo tiene; si no, inglés. **No hay pregunta de idioma al arrancar.** Orden de coincidencia: primero **exacta con región** (`pt_BR` si existe), después **por idioma sin región** (`es_MX` → `es`), después inglés (decisión del usuario, 2026-12-06, pregunta 10). El código de la carpeta de un idioma se normaliza a BCP 47 (`pt_BR` → `pt-BR`) antes de crear su cultura (spike de motor, 2026-12-06).
4. **Texto que falta (D).** Una clave con `msgstr` vacío o marcada `#, fuzzy` cuenta como ausente (ADR-0027 D3). Si el idioma activo no tiene la clave, se muestra el texto en el siguiente idioma de respaldo y, en último caso, en inglés, **sin marca visible**. El hueco queda en el diagnóstico y en el gestor de mods si es de un mod. Si falta también en inglés, se muestra `[[clave]]` y se anota un diagnóstico; nunca texto vacío ni excepción.
5. **Variante y trato (D).** Inglés **británico** (colour, metre, centre). Español **neutro, con tuteo al jugador** («Elige una opción»), sin regionalismos.
6. **Estilo común** (decisión del usuario, 2026-12-06):
   - Mayúscula solo inicial en etiquetas, botones, títulos y encabezados («Opciones del juego», no «Opciones Del Juego»).
   - Sin punto final en etiquetas, botones y descripciones emergentes de una línea; con punto en frases completas de avisos y motivos.
   - Comillas «…» en español y “…” en inglés. Un apóstrofo real se escribe `'` en inglés; en una frase ICU, `''` (ADR-0027 D4).
   - Entre el número y su unidad, un espacio que no se parte: «12 m», «3.5 kg» (punto decimal en todos los idiomas, regla 9).
   - Nada de abreviaturas inventadas: las únicas son los símbolos de unidad.
7. **Colonos en las frases (D, N1 y N12).**
   - Todo texto que nombre a **un** colono concuerda con su **sexo** (`female`, `male`): «Elena ha muerto» / «Marcos ha muerto», «Pedro está cansado» / «Marta está cansada». Un colono con nombre de la lista neutra concuerda también por su sexo, como los demás.
   - Un texto sobre **varios** colonos, que pueden ser de ambos sexos, se redacta **sin género**: se admite el sustantivo «colonos» (masculino plural genérico), pero **ningún adjetivo ni participio concertado con él**: «Han muerto 3 colonos» o «Fallecimientos: 3», nunca «Colonos fallecidos: 3» (decisión del usuario, 2026-12-06, pregunta 7). La plantilla de grupo no usa `X_sex`; un grupo de un solo colono usa también la plantilla de grupo.
   - La rama `other` se usa solo cuando el sexo del colono no se puede obtener (colono no identificado, dato ausente). Su redacción también evita la concordancia.
   - **Los nombres propios no se traducen ni se declinan** (D1 de ADR-0027): se insertan tal cual como parámetro, sean de la lista de mujer, de hombre o neutra.
   - El panel del colono muestra el **sexo** («Sexo: mujer» / «Sex: female») y **no la orientación** (D, S5). **No existe ninguna clave de texto que mencione la orientación** (el panel y las frases solo leen el sexo); que el nombre de la lista neutra deje ver la orientación es una consecuencia ya aceptada de `ciclo-de-vida` (regla 12b), no un texto de este sistema.
8. **Contenido con género.** Todo nombre de contenido que pueda ser parámetro de una frase declara su género por idioma (`<clave>.gender`, ADR-0027 D5): en español, masculino o femenino («la leña», «el mijo»); en inglés no hay género. Caso especial «el agua»: es femenina pero lleva «el» por empezar con «a» tónica, y la plantilla solo ve el género, no el nombre. **Por eso las frases con un nombre de contenido no llevan artículo** («Agua agotada», «{resource}: agotada»); el artículo, donde haga falta, va en el propio nombre o en una clave `<clave>.article` (decisión del usuario, 2026-12-06, pregunta 6). Un nombre que cambia un mod y no repite su género **hereda el anterior** y se anota en el diagnóstico (N7).
9. **Números y cantidades (D).** Igual en todos los idiomas: punto decimal y coma de miles («1,234.5»), con los decimales que enseña cada pantalla. Los plurales los resuelve la frase («1 colono», «3 colonos»; «1 settler», «3 settlers»). Cantidades grandes: completas con separadores, sin notación abreviada.
10. **Unidades (D, T8).** Solo métricas, con símbolos SI sin traducir (`m`, `m³`, `kg`, `L`); el nombre de una unidad no SI («piezas», «días») es una clave con plural. Sin opción imperial.
11. **Fecha y hora del mundo (D).** Hora de 24 h en ambos idiomas («14:30»). Fecha como día de la estación y estación («Día 12, Primavera» / «Day 12, Spring»), y con hora «Día 12, Primavera · 14:30». **El año no sale en la fecha corta**; sí en el panel de calendario o de partida («Año 3» / «Year 3», pregunta 8, decisión del usuario, 2026-12-06). Los nombres de estación y la palabra «día» son claves del idioma. No dependen del formato del sistema operativo.
12. **Maquetación (D).** Cada pantalla y cada control debe seguir siendo legible con **+40 %** de texto respecto al inglés (parámetro `text_growth_margin_pct`). Un texto que no cabe se **ajusta a más líneas** si el control lo permite, y si no se **recorta con puntos suspensivos** y su texto completo sale en una descripción emergente; nunca se superpone a otro control ni se sale de la pantalla. Se comprueba con un **pseudoidioma de prueba** (no visible para el jugador) que alarga cada texto en ese porcentaje.
13. **Tipografía (D).** La del juego cubre **alfabeto latino con acentos** (inglés, español y otros idiomas latinos, y los nombres de las tres listas de colonos). Otros alfabetos son cosa de un mod que traiga su tipografía. Los idiomas que se escriben de derecha a izquierda quedan **fuera del MVP** (decisión del usuario, 2026-12-06).
14. **Fallos de textos en mods (D).** Un mod de textos con un archivo mal formado, una entrada que se descarta o un nombre sin género heredado se muestra en el **gestor de mods** con una **marca de advertencia** en su fila y el detalle al pasar el cursor. En el juego se usa el texto de respaldo, sin diálogos ni mensajes que interrumpan.
15. **Idioma guardado que ya no existe** (el mod que lo traía está desactivado o borrado): se usa el idioma por defecto (regla 3), sin borrar el ajuste guardado; al volver a instalarlo, vuelve ese idioma. El selector muestra los idiomas disponibles (decisión del usuario, 2026-12-06).
16. **Errores técnicos** (carga de datos, mods, excepciones, diagnósticos) **no se traducen** y salen en inglés (ADR-0026 R8). Nunca se muestra un ID de contenido como si fuera un texto del juego.

### Estados y transiciones
Cada texto pasa por esta resolución, en este orden, hasta que una clave existe (ADR-0027 D3). Es una cadena de respaldo, no un estado persistente:

| Paso | Qué se mira | Si falta |
|---|---|---|
| 1 | Idioma activo | Paso 2 |
| 2 | Su idioma de respaldo declarado (`language.fallback`), si lo hay | Paso 3 |
| 3 | Inglés (`en`) | Paso 4 |
| 4 | `[[clave]]` y diagnóstico | — |

El idioma activo cambia por una acción del jugador (regla 2) o al cargar el ajuste (regla 3 o 15). El cambio recompone las pantallas abiertas, el historial de avisos y los textos de la lista de colonos al instante, conservando el foco y el desplazamiento.

### Interacción con otros sistemas
| Sistema | Qué entra | Qué sale | Dueño de la interfaz |
|---|---|---|---|
| `partida/opciones-y-mods` | El ajuste de idioma; la lista de mods y su estado | La fila **Idioma** de la sección Juego; la marca de advertencia de textos por mod | Opciones y mods posee la pantalla y el archivo de ajustes; idioma y textos, el contenido de la fila y de la marca |
| `interfaz/avisos` | Tipo, parámetros y causa de cada aviso | Textos de título, cuerpo y motivo en el idioma activo; recomposición del historial al cambiar de idioma | Avisos (qué se avisa); idioma y textos (cómo se dice) |
| `colonos/ciclo-de-vida` | Nombre y sexo de cada colono (los de la ficha; la orientación **no** entra en este subsistema, `ciclo-de-vida` solo le entrega el sexo) | El sexo, para la concordancia y el panel | Ciclo de vida (los datos); idioma y textos (el uso en frases) |
| `interfaz/capas-de-informacion` (panel del colono) | Datos del colono | Etiquetas y estados en el idioma activo; «Sexo» | Capas de información |
| `partida/tiempo` | Estación, día y hora del mundo | El formato visible (regla 11) y los nombres de estación | Tiempo (los valores); idioma y textos (cómo se escriben) |
| Todas las especificaciones con textos | Nombre y descripción de su contenido; motivos y actividades | Claves de texto (`<tabla>.<id>.name`, `…description`) en el idioma activo | Cada sistema escribe su contenido; idioma y textos fija el estilo |

La simulación no recibe nada de este subsistema: no hay comandos, y el idioma no entra en el hash ni en el guardado.

## Fórmulas
Una sola, para el pseudoidioma de prueba:

La longitud del pseudotexto se define con aritmética entera (el cociente con decimales de coma flotante daría `ceil(10 × 1,4)` = 15 por 14,000000000000002):

`longitud_pseudo = (longitud × (100 + text_growth_margin_pct) + 99) div 100`   (división entera, equivale al techo)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `longitud` | int | 0–∞ | caracteres | calculado | Longitud del texto en inglés |
| `text_growth_margin_pct` | int | 0–200 | % | data/ | Crecimiento máximo de texto que cada pantalla debe aguantar |
| `longitud_pseudo` | int | 0–∞ | caracteres | calculado | Longitud del texto del pseudoidioma |

**Rango de salida:** igual o mayor que la longitud original; con margen 0 no cambia el texto.
**Ejemplo:** «Colonos fallecidos» (18 caracteres) con margen 40 → (18 × 140 + 99) div 100 = 26 caracteres. Frontera: 10 caracteres con margen 40 → 14 (no 15).

## Casos límite
1. **Si falta una clave en el idioma activo y existe en inglés:** se muestra la del inglés, sin marca; diagnóstico (regla 4).
2. **Si falta también en inglés:** `[[clave]]` y diagnóstico; nunca vacío ni excepción (regla 4).
3. **Si el `language.fallback` de un idioma forma un ciclo (A → B → A):** el idioma de **el mod que cierra el ciclo** se marca con error y su aportación al respaldo se ignora; **los idiomas del juego base nunca se rechazan por culpa de un mod**. Si el ciclo está solo en idiomas del juego base, es un error de datos del juego. El motivo aparece en el diagnóstico y en la fila del mod (decisión del usuario, 2026-12-06, pregunta 11).
4. **Si un archivo de idioma no tiene nombre o cabecera válidos:** ese idioma no se ofrece; advertencia en el gestor de mods.
5. **Si dos mods definen el mismo idioma:** se funden por clave y gana el último en el orden de carga (T5).
6. **Si un mod cambia un nombre sin repetir su género:** hereda el anterior; advertencia en su fila (regla 14).
7. **Si una entrada de un mod tiene un error de significado (hueco ausente, plural sin `other`):** se descarta y se usa el texto anterior; advertencia (regla 14). Si el archivo está mal formado, el mod entero queda con advertencia.
8. **Si el colono de una frase no tiene sexo disponible:** rama `other`, redacción sin concordancia (regla 7).
9. **Si el texto trata de un grupo de colonos de ambos sexos:** redacción sin género (regla 7); nunca la rama de un colono.
10. **Si el nombre propio de un colono lleva apóstrofos o llaves (por ejemplo O'Neil):** se inserta tal cual, nunca se interpreta como parte de la frase.
11. **Si un nombre propio es muy largo:** se recorta con puntos suspensivos y su texto completo sale en la descripción emergente; en las listas, no se parte en dos líneas.
12. **Si un texto de un mod pasa del margen de crecimiento:** se recorta como la regla 12; no es un error de carga.
13. **Si el jugador cambia de idioma con un diálogo o un aviso abierto:** se recompone al instante y el diálogo conserva su foco; el historial de avisos se recompone (ADR-0027 D10).
14. **Si el idioma del sistema no está disponible:** se usa el inglés (regla 3).
15. **Si el idioma guardado ya no existe:** regla 15.
16. **Si una plantilla de un mod usa un parámetro que el juego no le pasa:** esa plantilla se descarta como las del caso 7 y se usa el texto anterior.
17. **Si los metadatos de idioma de un mod son erróneos o incompatibles** (géneros, categorías de plural, separadores, respaldo): se descartan, quedan los del juego base, advertencia en su fila (regla 14) y el juego siempre arranca. En un idioma del juego, un mod solo puede **añadir** géneros o categorías de plural: no puede quitarlos ni dar géneros a un idioma que no los tiene. Un respaldo erróneo devuelve el del juego base. Con varios mods, un valor erróneo deja el último válido anterior. Si los separadores en vigor quedan iguales entre sí, los de todos los mods de ese par vuelven a los del juego base. Un idioma que solo traen mods y no tiene metadatos válidos no se ofrece (caso 4). *(Añadido el 2026-12-08, decisión del usuario al cerrar textos-traducibles 024; ADR-0027, nota del 2026-12-08.)*

## Dependencias
| Especificación | Fuerza | Interfaz | Aprobada |
|---|---|---|---|
| `partida/opciones-y-mods` | Fuerte | El ajuste de idioma y la fila de textos del gestor de mods | Sí |
| `interfaz/avisos` | Fuerte | Textos de avisos, motivos y actividades; recomposición del historial | Sí |
| `colonos/ciclo-de-vida` | Fuerte | Sexo, nombre y listas de nombres de cada colono | Sí (con el cambio de sexo y orientación del 2026-12-06) |
| `interfaz/capas-de-informacion` | Débil | Etiquetas del panel del colono y de las capas | Sí |
| `partida/tiempo` | Débil | Estación, día y hora para el formato visible | Sí |
| ADR-0027 (traducción) y ADR-0026 (identificadores) | Fuerte | Mecánica de claves, PO, ICU y respaldo | Sí |

Debe ser bidireccional: `ciclo-de-vida` ya lista este subsistema en sus requisitos para otros sistemas (sexo para la concordancia). `partida/opciones-y-mods`, `interfaz/avisos` y `partida/tiempo` lo nombran desde la propagación del 2026-12-06 (pregunta 5, resuelta).

## Parámetros (van a data/)
| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `text_growth_margin_pct` | 40 | 20–100 | Pantallas más anchas de lo necesario y recortes tempranos | Textos traducidos que se cortan o se solapan | Regla 12; pseudoidioma |

`en` como idioma de referencia y respaldo final **no es un parámetro**: es fijo por ADR-0027 D3 y CLAUDE.md («inglés es el idioma de referencia y de respaldo»); la versión anterior lo listaba como `reference_language` con «cualquier idioma completo», lo que contradecía la regla 4 (corregido en la revisión de diseño de 2026-12-06).

El modder no cambia este parámetro: es del juego. Un mod cambia **textos**, no reglas de estilo. Los demás valores (nombre del idioma, separadores) viven en el archivo de cada idioma (ADR-0027, `language.po`); en el MVP los separadores son los mismos en `en` y `es` (regla 9).

## Requisitos visuales y sonoros
- **Tipografía:** latino con acentos (regla 13); altura mínima de letra y contraste: los de `interfaz/avisos` (`texto_min_px`, WCAG AA); no hay texto dentro de imágenes (todo texto es una clave).
- **Maquetación:** reglas 12 y casos 11 y 12. Los controles de ancho fijo usan descripción emergente para el texto completo.
- **Pseudoidioma:** solo en pruebas y en una captura revisada por el usuario; no es un idioma del jugador.
- **Audio:** no aplica (no hay voces ni textos en audio en el MVP).

## Requisitos de interfaz
- **Selector de idioma:** una fila en Opciones → Juego, con el nombre propio de cada idioma, aplicación inmediata y navegable por teclado y mando (como el resto de opciones).
- **Gestor de mods:** marca de advertencia en la fila del mod con el detalle de los fallos de textos al pasar el cursor.
- **Panel del colono:** línea «Sexo» (regla 7).
- 📌 Interfaz: el ux-designer debe especificar la fila del selector y la marca de advertencia en `docs/10-sistemas/interfaz/` y en `partida/opciones-y-mods` antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| `partida/opciones-y-mods` | Sección Juego de las opciones; archivo de ajustes del jugador; gestor de mods | Reglas 3, 5, 6 y 14 a 19 |
| `interfaz/avisos` | Plantillas traducibles y `texto_min_px` | Reglas de textos y accesibilidad |
| `colonos/ciclo-de-vida` | Sexo, nombre y tres listas | Reglas 1, 12, 12b y 25; requisitos para otros sistemas |
| `interfaz/capas-de-informacion/panel-del-colono.md` | Identidad del colono | Regla 6 |
| ADR-0027 | Claves, PO, ICU, respaldo, concordancia (D5), mods (D6), historial (D10) | D1 a D10 |
| ADR-0026 | Errores técnicos en inglés; claves en inglés | R8 |

## Pendiente de arquitectura (→ ADR)
Ya decidido en ADR-0027; queda por comprobar en el motor y el exportado (ADR-0027, «Compatibilidad con el motor»): carga de PO desde fuera de `res://`, traducción automática de controles creados en código, `CultureInfo` y la librería ICU en el juego exportado, y qué traducción gana entre dos del mismo idioma cargadas por separado. Sin preguntas nuevas de implementación.

## Glosario del jugador
Redactado por Claude por decisión del usuario y aceptado tal cual el 2026-12-06 («recomendadas»). Son los términos que ve el jugador, no los identificadores técnicos (esos están en `docs/20-arquitectura/glosario-de-identificadores.md`). Inglés británico. «Género» es el del español (`m`, `f`); el inglés no tiene. Un término de un sistema que aún no se escribe se confirma al escribir su contenido.

| Español | English | Género (es) | Nota |
|---|---|---|---|
| colono / colona | settler | m / f | Concuerda con el sexo del colono (regla 7); «colonos» para un grupo |
| campamento | camp | m | El primer hogar, antes de las viviendas |
| vivienda | dwelling | f | La casa de los colonos |
| hogar | home | m | Dónde vive cada colono |
| pareja | partner / couple | f | «Pareja» para el vínculo; «partner» para el colono, «couple» para las dos personas |
| luto | mourning | m | Tras perder a la pareja |
| embarazada | pregnant | f (adj.) | Estado del panel; concuerda con el sexo |
| fallecido / fallecida | deceased | adj. | En avisos y panel |
| sexo | sex | m | «Mujer» / «Hombre»: female / male |
| edad | age | f | En años enteros |
| necesidad | need | f | Calor, agua, comida… |
| jornada | workday | f | Horas de trabajo de un edificio |
| leña | firewood | f | Combustible |
| ceniza | ash | f | Lo que deja quemar leña |
| comida | food | f | Recurso |
| agua | water | f (el) | Ver regla 8 |
| mijo | millet | m | Cultivo |
| lenteja | lentil | f | Cultivo |
| nopal | prickly pear (nopal) | m | Cultivo |
| cultivo | crop | m | Campo sembrado |
| cosecha | harvest | f | |
| suelo | soil | m | Capa de información |
| acequia | irrigation ditch | f | Canal de riego |
| compuerta | sluice gate | f | |
| pozo | well | m | |
| montón | pile | m | Cantidad suelta de un recurso |
| almacén | storehouse | m | Donde se guardan recursos |
| zona | zone | f | |
| obra | worksite | f | Donde se construye |
| puesto (de trabajo) | post | m | Plaza de un edificio |
| caseta | hut | f | Aforo de una zona |
| camino | road | m | |
| paseo | walk | m | Actividad de ocio |
| viaje | trip | m | Transporte |
| aviso | alert | m | |
| estación | season | f | Primavera, Verano, Otoño, Invierno: Spring, Summer, Autumn, Winter |
| día | day | m | «Día 12, Primavera» / «Day 12, Spring» |
| hora | time | f | 24 h |
| inundado / anegado | flooded / waterlogged | adj. | «Bajo agua»: underwater |
| valle | valley | m | El mapa de la partida |
| partida | game | f | La partida guardada o en curso; «saved game» para el archivo |

## Preguntas abiertas
Las preguntas 1 a 4 de la primera versión (estilo común, idioma guardado que ya no existe, coincidencia del idioma del sistema por idioma sin región, idiomas de derecha a izquierda fuera del MVP) y la revisión del glosario las respondió el usuario el 2026-12-06 con «recomendadas»: quedan decididas y no hay nada abierto de ellas. Quedaba una tarea, no una decisión (hecha):

5. **Propagación a otras especificaciones aprobadas** (Dependencias): `partida/opciones-y-mods`, `interfaz/avisos` y `partida/tiempo` nombran este subsistema. Resuelta: se propagó el 2026-12-06, tras la aprobación. Ya no hay nada abierto.

Las preguntas 6 a 11, de la revisión de diseño independiente de 2026-12-06 (detalle en `revisiones.md`), las respondió el usuario el mismo día con la primera opción de cada una (la recomendada): «el agua» sin artículo en las frases (6), grupos con «colonos» sin adjetivos concertados (7), año solo en calendario y partida (8), «Restablecer» devuelve el idioma por defecto (9), coincidencia exacta y luego sin región (10) y el mod que cierra un ciclo de respaldo se ignora (11). Ya no hay nada abierto de ellas. Ver las reglas 2, 3, 7, 8 y 11 y el caso 3.
