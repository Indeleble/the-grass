# Revisiones — Idioma y textos

## Revisión — 2026-12-06 — Verdict: NEEDS REVISION
Modo: lean (sesión en paralelo `revision-idioma`, sin usuario delante, sin especialistas; primera revisión, independiente: el revisor no escribió la especificación) · Tamaño: M · Veredicto anterior resuelto: primera
Bloqueos: 3 (preguntas 6, 7 y 8) · Recomendaciones: 7 · Correcciones mecánicas aplicadas: 8

Resumen: la especificación respeta ADR-0027 (no duplica la mecánica de PO, ICU y respaldo) y las decisiones del usuario. Los bloqueos son decisiones de diseño que impiden escribir las frases sin adivinar: «el agua» (la regla 8 no se puede implementar con lo que ve la plantilla), qué es «sin género» en un grupo mixto, y el año de la fecha. Hay además una contradicción interna sobre el separador decimal y una fórmula con error de redondeo, ya corregidas.

Cruces con `data/`, dependencias y ADRs: `data/` solo contiene `partida/`: sin conflictos con `text_growth_margin_pct`. En `interfaz/avisos` no hay parámetro homónimo; `texto_min_px` se cita bien (su dueño es avisos). Dependencias: las cinco especificaciones y los ADR existen. Bidireccionalidad: solo `colonos/ciclo-de-vida` (línea 185) nombra este subsistema; `opciones-y-mods`, `avisos` y `tiempo` no (pregunta 5, ya abierta).

### Correcciones mecánicas aplicadas (en la especificación y `pruebas.md`)
- [MECÁNICO] Regla 6 («3,5 kg») contradecía la regla 9 (punto decimal en todos los idiomas, decisión del usuario) y CA-17. Corregido a «3.5 kg».
- [MECÁNICO] Fórmula: `ceil(longitud × (1 + pct/100))` con coma flotante da 15 para 10 caracteres con margen 40 (14,000000000000002). Reescrita con aritmética entera: `(longitud × (100 + pct) + 99) div 100`, con el ejemplo de frontera.
- [MECÁNICO] Parámetro `reference_language` («cualquier idioma completo») contradecía la regla 4, ADR-0027 D3 y CLAUDE.md (`en` es el respaldo final). Retirado como parámetro; queda fijo. La frase de Parámetros que decía que el formato de número vive «en cada idioma» contradecía la regla 9: matizada.
- [MECÁNICO] Interacción con otros sistemas: la tabla decía que `ciclo-de-vida` entrega «orientación»; solo entrega el sexo (su línea 185) y la regla 7 prohíbe usarla. Quitada.
- [MECÁNICO] Regla 4: una clave vacía o `#, fuzzy` cuenta como ausente (ADR-0027 D3, D8); no estaba. CA-05 actualizado.
- [MECÁNICO] Regla 11 no definía la unión de fecha y hora que CA-18 comprueba («Día 12, Primavera · 14:30»). Añadida.
- [MECÁNICO] CA-10 citaba el caso 16 (parámetro que el juego no entrega) sin comprobarlo. Añadido al GIVEN.

## Hallazgos

### Bloqueos (decisión de diseño; no resueltos)
- **[BLOQUEO] Regla 8 (género de «el agua») — pregunta 6.** La regla dice que la plantilla «elige la forma» del artículo. Pero ADR-0027 D5 solo entrega a la plantilla `{resource}` y `{resource_gender}`; una plantilla genérica no distingue «agua» de «leña», así que no puede escribir «el» solo para una. Con `feminine` sale «la agua»; escribir «el» para todo femenino rompe «la leña». La propia D5 (Límites) ofrece dos salidas —un valor propio en `language.genders` o redactar sin artículo— y la regla 8 no elige ninguna, aunque dice haberlo resuelto. Además la concordancia del adjetivo sí es femenina («el agua limpia»): un valor `feminine_el` obliga a que cada `select` tenga la rama o caiga en masculino. Ningún criterio de `pruebas.md` cubre la regla 8 (CA-09 solo cubre la herencia de género de un mod).
  Opciones: (a) recomendada: frases sin artículo con nombres de contenido, y el artículo, si hace falta, dentro del nombre o en una clave `<key>.article`; (b) tercer género `feminine_el`; (c) frases por ID con excepción para el agua. Añadir tras decidir un CA que componga «agua» y «leña» en `es` y compruebe artículo y concordancia.
- **[BLOQUEO] Regla 7, caso 9, CA-13 (grupos mixtos sin género) — pregunta 7.** La regla pide «sin género» y pone como ejemplos «Colonos fallecidos: 3» (plural masculino genérico con adjetivo concertado) y «Han muerto 3 colonos». El glosario fija «colonos» para el grupo. O el masculino genérico vale (entonces «sin género» solo significa «no usar la rama de un colono») o no (entonces los ejemplos fallan). CA-13 («ninguna concordancia de género con ningún colono») no se puede automatizar sin un criterio: ¿se busca por lista de terminaciones, por ramas `X_sex` ausentes? Tampoco está dicho qué ocurre con un aviso agrupado de **un** colono («Ha muerto 1 colono»): ¿plantilla de grupo o de colono?
  Opciones: (a) recomendada: sustantivo «colonos» admitido, sin adjetivos ni participios concertados con él; la comprobación automática es estructural (la plantilla de grupo no usa `X_sex` ni `X_gender` de un colono y pasa por `plural` con `other`); un grupo de 1 usa la plantilla de grupo; (b) evitar también el sustantivo («personas»); (c) formas dobles.
- **[BLOQUEO] Regla 11 (el año) — pregunta 8.** `partida/tiempo` regla 2 define la fecha como (año, estación, día, hora) y ADR-0027 D4 prevé `{year}`, pero la regla 11 y el glosario no dicen si se muestra. Cada historia lo decidiría por su cuenta. Opciones: (a) recomendada: no en la fecha corta, sí en el panel de partida («Año 3»); (b) siempre; (c) nunca.

### Recomendaciones
- **[RECOMENDADO] Regla 7 y neutra (coincidencia por sexo con nombre neutro).** Coherente con ADR-0027 D5 y con la 12b de ciclo-de-vida; CA-12 la cubre. Pero 12b dice que un nombre neutro delata que el colono no es heterosexual: la regla 7 y CA-16 afirman que la orientación «no aparece en ningún texto», y no es verificable ni cierto del todo. Reescribir CA-16 como comprobación medible: ningún modelo de vista del panel ni clave de `en`/`es` contiene la orientación ni sus valores (`heterosexual`, `homosexual`, `bisexual`). Anotar en la regla 7 que el nombre neutro la deja intuible (ya está decidido en ciclo-de-vida; solo evitar la promesa absoluta).
- **[RECOMENDADO] Regla 2 y `opciones-y-mods` regla 5 — pregunta 9.** «Restablecer» por sección afecta a Juego: no está dicho qué hace con el idioma, cuyo valor por defecto no vive en `data/` sino en el sistema (regla 3). Recomendada: vuelve al de la regla 3 y borra el ajuste.
- **[RECOMENDADO] Regla 3 — pregunta 10.** «Por idioma, sin región» no dice qué pasa con un mod que trae `pt_BR` y un sistema `pt-BR` (ADR-0027 admite códigos con región). Recomendada: exacto primero, después sin región, después `en`.
- **[RECOMENDADO] Caso 3 y CA-07 — pregunta 11.** Un mod puede cerrar un ciclo con `es` o `en` y dejar sin idioma al jugador; ADR-0027 D9 dice que un error en el juego base bloquea el arranque. Recomendada: el mod con error se marca y su aportación se ignora; los idiomas del juego base no se rechazan.
- **[RECOMENDADO] Pseudoidioma (regla 12, CA-20).** No dice si alarga los valores de parámetro (nombres, números) ni solo el texto literal, ni cómo conserva las llaves ICU. Fijarlo en la historia: solo el texto literal de la plantilla, sin tocar `{…}`. CA-20 dice «automático» sin decir qué se mide (tamaño mínimo del control frente al texto): definir la medición en la historia o dejarlo como captura.
- **[RECOMENDADO] Cobertura de `pruebas.md`.** Sin criterio: regla 6 (estilo: mayúscula inicial, punto final, comillas; solo se prueba el espacio de unidad), regla 8 (ver el bloqueo), regla 5 en español (tuteo y neutralidad solo son revisables por una persona: decirlo), caso 4 (archivo de idioma sin nombre), regla 12 («ajuste a más líneas» frente a «recorte con puntos suspensivos»), regla 2 (el idioma se guarda en el archivo de ajustes y no en la partida; CA-26 lo toca de pasada). CA-30 se puede comprobar por simulación de entrada, no solo con captura.
- **[RECOMENDADO] Propuestas a otras especificaciones (para la principal).** `opciones-y-mods`: reglas 17 y 22 no citan idiomas ni la marca de advertencia de textos (que es un hecho de carga, no del manifiesto como las demás marcas de la regla 22); `interfaz/avisos` y `partida/tiempo`: nombrar este subsistema. Falta decidir dónde vive `text_growth_margin_pct` en `data/` (ahora solo existe `data/partida`).

### Detalles menores
- Glosario: «Género (es)» usa `m`/`f`; los valores técnicos son `masculine`/`feminine` (ADR-0027 D5). Citar los técnicos en la regla 8.
- La regla 7 pone «Colonos fallecidos: 3» como ejemplo válido: depende de la pregunta 7.
- «Rango seguro» de `text_growth_margin_pct` (20–100) y rango de la variable (0–200) difieren; es coherente (uno es validación, otro seguridad) pero conviene decirlo en una frase.
- Caso 13 y CA-29 repiten el historial de avisos; CA-02 también lo comprueba: se puede quitar la repetición.
- La regla 15 («el selector muestra los idiomas disponibles») no dice qué fila aparece seleccionada cuando el ajuste guardado no existe: la del idioma efectivo.

### Preguntas nuevas (todas copiadas en «Preguntas abiertas» de la especificación)
6. «El agua»: (a) sin artículo en las frases y artículo en el nombre o `.article`; (b) `feminine_el`; (c) excepción por ID.
7. Grupos mixtos: (a) «colonos» sin adjetivo concertado, plantilla de grupo para 1 también; (b) «personas»; (c) formas dobles.
8. Año en la fecha: (a) solo en el panel de partida; (b) siempre; (c) nunca.
9. Restablecer en Juego: (a) vuelve al idioma por defecto y borra el ajuste; (b) no toca el idioma; (c) inglés.
10. Región: (a) exacta, luego sin región, luego `en`; (b) solo sin región.
11. Ciclo creado por un mod: (a) se ignora el mod, el juego base no se rechaza; (b) se rechazan todos los del ciclo.

Huellas (git hash-object, tras las correcciones mecánicas):
- docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md: 1787821c4c61ebd6604b734959b8d8da46281d8a
- docs/10-sistemas/interfaz/idioma-y-textos/pruebas.md: a071bd0d3924c70425308521e09c0bc46c49c937
- docs/40-decisiones/adr-0027-traduccion.md: c8473db7ffa3e6dca60d9356fa94cb0316761a3a
- docs/00-vision/pilares.md: 63d7fb265adb3a3a60249ef0ec4602b4b7f34861
- .claude/skills/design-review/SKILL.md: 2309d98c9c53d4c085aa81026d1efbbf3315c78b
