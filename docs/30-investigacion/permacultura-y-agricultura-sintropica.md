---
titulo: Permacultura y agricultura sintrópica en The Grass
sistema: investigacion
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/mundo/suelo/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/agua/obras-hidraulicas/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/30-investigacion/auditoria-de-diseno/base-cientifica-de-la-ecologia.md
---

# Permacultura y agricultura sintrópica en The Grass

Encargo de medio y largo plazo: qué principios de la permacultura (Mollison y Holmgren) y de la agricultura sintrópica (Ernst Götsch) puede reproducir la simulación sola y cuáles serían herramientas del jugador, y qué hay que tener en cuenta **ya** en la ecología para no cerrarles la puerta. La meta del MVP deja la permacultura «a futuro»; este documento no propone adelantarla, solo no bloquearla.

No repite la base científica de la auditoría (`base-cientifica-de-la-ecologia.md`: sucesión semiárida, nodrizas, captación de agua, acolchado, umbrales); la cita donde hace falta.

**Etiquetas.** [DOC] documentado en literatura científica revisada · [MOV] lo afirma el movimiento o sus practicantes, sin comprobación independiente encontrada · [PROYECTO] lo que ya dicen las especificaciones · [PROPOSAL] propuesta de diseño, sin decidir. Varias fuentes se leyeron solo en resumen o fragmento: se indica en la lista de fuentes.

## 1. Qué son, en breve

- **Permacultura.** Nace con *Permaculture One* (Mollison y Holmgren, 1978) [F1]. Holmgren la ordena en tres éticas (cuidar la tierra, cuidar a las personas, reparto justo) y doce principios de diseño, el primero «observar e interactuar» [F1], [F2]. Es un marco de diseño, no una técnica: junta prácticas conocidas (captación de agua, policultivo perenne, acolchado, zonas según la frecuencia de uso).
- **Agricultura sintrópica** (Götsch; también «agroforestería sucesional» o «dinámica») [F3], [F4]. Organiza el cultivo por **estratos** (bajo, medio, alto, emergente) y por **sucesión** (especies «placenta» anuales y bianuales, secundarias, clímax, transicionales) plantadas juntas en **consorcios** que ocupan casi todos los estratos [F5]. La **poda** es «el combustible»: corta, deja lo cortado en el suelo y acelera la sucesión [F5]. Götsch advierte que podar siempre lo mismo deja el sitio atascado en la fase placenta («aborto» del bosque) [F5].
- **Línea clave** (*keyline*, P. A. Yeomans, 1954): arado y canales ligeramente fuera de nivel para llevar el agua de las vaguadas a las lomas [F6].

## 2. Qué dice la evidencia

| Principio o práctica | Evidencia | Grado |
|---|---|---|
| Permacultura como conjunto | Revisión de Ferguson y Lovell: sus principios complementan y amplían los de la agroecología, pero la práctica está aislada de la investigación y sus textos «quitan importancia» a la complejidad, los retos y los riesgos para el productor [F2]. | [DOC] la revisión; [MOV] la mayoría de sus resultados |
| Agricultura sintrópica | Jacobi et al. (2025, *Personal View*, 67 estudios): el conocimiento científico es **escaso**, sobre todo fuera del trópico; 62 de 67 estudios (92,5 %) dan efectos positivos, sobre todo ecológicos, con la productividad mixta, y la revisión avisa de un posible sesgo de selección; obstáculos: mucha mano de obra, mucho conocimiento, faltan herramientas [F7]. No encontré ensayos controlados independientes del método tal cual [F3]. | [DOC] escaso; [MOV] los resultados de la finca de Götsch |
| Microclima de bosque | Un sistema sintrópico medido frente a un bosque tropical vecino: **más** temperatura y luz y **menos** humedad, por tener menos estratos [F8]. | [DOC], un solo estudio |
| Poda intensa y materia orgánica | En cacao, densidad inicial alta y poda rigurosa aumentan el carbono del suelo sin abonos [F9]; los restos de poda cubren N y K pero no P [F10]. La agroforestería en general sube la materia orgánica (≈ +65 % en suelos mediterráneos, metaanálisis) [F11]. El «cortar y dejar» aislado apenas tiene estudios. | [DOC] en trópico; extrapolar a un erial seco es [MOV] |
| Asociaciones (policultivo) | Metaanálisis global: los cultivos intercalados ahorran un 16–29 % de tierra y un 19–36 % de abono frente al monocultivo [F12]; LER medio 1,2–1,3 [F12]. | [DOC] sólido para pares de anuales; para consorcios de muchos estratos, [MOV] |
| Acolchado | Metaanálisis en maíz y trigo: sube el rendimiento y la eficiencia del uso del agua y del nitrógeno (no mide la humedad del suelo); el efecto **no** depende de la materia orgánica del suelo, sino del cultivo, del material (plástico > paja) y de la temperatura [F13]. No he encontrado fuente de que mal aplicado reste. | [DOC] |
| Zanjas a nivel y microcuencas | Metaanálisis de captación *in situ* en África subsahariana (81 publicaciones; resumen: +71 % de rendimiento; las cifras de +59 % de humedad, −53 % de escorrentía y −59 % de pérdida de suelo no se pudieron verificar sin el texto completo) [F14]. Terrazas de piedra y caballones a nivel: −80 % y −73 % de escorrentía en un sitio árido [F15]. Sin mantenimiento se **llenan de sedimento** [F16]. La zanja a nivel «de permacultura» (*swale*) como tal casi no tiene ensayos agrícolas [F17]. | [DOC] la familia; [MOV] el *swale* concreto |
| Línea clave | Sin estudios revisados que confirmen sus efectos en el carbono del suelo; un ensayo en Vermont no encontró cambios (fuente secundaria) [F6], [F18]. | [MOV] |
| Presas pequeñas (azudes de retención) | Retienen la mitad del sedimento de pequeñas cuencas semiáridas y se llenan en pocos años [F19]; reducen la erosión y recargan el acuífero, pero muchos proyectos fallan por mala obra o falta de mantenimiento; faltan evaluaciones a largo plazo [F19], [F20]. | [DOC] |
| Terrazas | Retienen agua y suelo mientras se cuidan; **abandonadas** se erosionan, abren tubos y cárcavas y sus muros caen; la vegetación frena la erosión superficial pero no el derrumbe del muro [F21]. | [DOC] |

**Lectura.** Lo que mejor se sostiene (cobertura, acolchado, captación a nivel, asociaciones, materia orgánica por la vegetación) ya es ciencia corriente de suelos y agua; lo propio de cada movimiento (la poda como motor, la línea clave, el consorcio de todos los estratos) es lo menos probado. Para un erial semiárido conviene recordar que la sucesión natural no llega a bosque sin agua extra (`base-cientifica-de-la-ecologia.md`, «Sucesión ecológica»): es justo el hueco que dejan al jugador las técnicas de agua.

## 3. Lo que ya está en el proyecto

[PROYECTO] Para no repetirlo:
- **Sucesión emergente** sin biomas asignados: cada especie tiene sus condiciones y los estratos cambian las del siguiente por sombra, materia orgánica, cobertura y agua (vegetación, regla 3).
- **Estratos y luz**: sombra de las copas más altas, atenuada por `tolerancia_sombra` (vegetación, regla 7).
- **Cobertura e infiltración**: la cobertura multiplica la capacidad de infiltración (`mejora_veg`) y reduce la evaporación (`sombra_veg`) (hidrología, F2 y F3).
- **Materia orgánica** por hojarasca y residuo de las plantas; el suelo desnudo se empobrece más deprisa (`k_desnudo`); el compost y otras enmiendas, con tope (suelo, reglas 7 y 8).
- **Terrazas** (atajo de terraformación), **zanjas de 2 m o más** (terraformación) y **acequias de 0,5–1 m** (obras hidráulicas).
- **Fuera del MVP**: erosión y deposición, poda y leña muerta (irá a `produccion/recoleccion`), fuego, pastoreo, polinización.
- **La materia orgánica no cambia las propiedades hidráulicas** en el MVP (hidrología, tabla de interacción con `mundo/suelo`).

## 4. Propuestas por principio

Cada fila dice quién lo haría: **sola** (la simulación, por reglas generales) o **jugador** (herramienta u orden), y qué sistema lo soporta. Horizonte: **M** compatible con lo que hay o con un dato; **L** necesita un sistema o regla nueva.

| Principio | [PROPOSAL] | Quién | Sistema que lo soporta | H |
|---|---|---|---|---|
| Sucesión | Seguir emergente. Los tiempos de Götsch (placenta ≤ 2 años, secundarias, clímax) sirven como objetivos de calibración, igual que los del borrador de ecología. | Sola | ecologia/vegetacion | M |
| Estratos | Ya cubierto por la luz. Añadir, cuando haya cultivos leñosos, que un cultivo pueda vivir **bajo** una copa con su propia tolerancia a la sombra. | Sola | vegetacion + cultivos | M |
| Cobertura del suelo | Que la **cobertura muerta** (biomasa seca de la herbácea, restos dejados en el suelo) cuente en `k_desnudo` y en la evaporación, no solo la verde. | Sola | suelo, hidrología | M |
| Acolchado | Orden «cubrir» con paja, restos o leña menuda: recurso que pasa a cobertura muerta de la celda y se descompone en materia orgánica. | Jugador | produccion (recurso) + suelo | M |
| Poda y materia orgánica | Orden «podar» con dos destinos: llevarse la madera (recolección) o **dejarla en el sitio** (aporte de materia orgánica y cobertura muerta). La planta pierde tamaño y rebrota (ya existe el rebrote por tala). Podar demasiado a menudo agota la cepa, como la tala (`dano_tala`): reproduce el «aborto» de Götsch sin regla nueva. | Jugador | recoleccion + vegetacion + suelo | M |
| Fijadoras de nitrógeno | Ya: actúan por un aporte de materia orgánica mayor. | Sola | vegetacion | — |
| Asociaciones y consorcios | Plantar en una misma zona especies de varios estratos y etapas (un «consorcio» como plantilla de plantación en `data/`). El beneficio debe salir de las reglas (luz, agua, materia orgánica, microclima), no de una bonificación por mezcla. La diversidad como seguro frente a la sequía (auditoría, «Biodiversidad») encaja aquí. | Jugador | vegetacion + cultivos + interfaz | L |
| Nodrizas | Ya emerge en parte: la sombra baja la temperatura local y la evaporación. Comprobar en calibración que un arbusto mejora la supervivencia de un plantón a su lado en verano. | Sola | vegetacion + clima | M |
| Zanja a nivel (*swale*) | Una acequia de 0,5–1 m **a nivel y cerrada** (sin entrada ni salida) ya debería retener la escorrentía e infiltrarla. Hace falta que la herramienta de trazado sepa **ajustarse a la curva de nivel** y que se pueda trazar una acequia sin fuente. | Jugador | obras-hidraulicas + interfaz/herramientas-de-trazado | M |
| Línea clave | La misma herramienta con una pendiente pequeña elegida por el jugador. Sin efecto propio en el suelo: solo lo que haga el agua (su base es [MOV]). | Jugador | ídem | M |
| Terrazas | Ya existen. A largo plazo: el muro sin mantener se degrada y cae, y una terraza abandonada abre cárcava (requiere erosión). | Jugador / sola | terraformacion + erosión futura | L |
| Presas pequeñas | Un muro bajo de piedra en una rambla (terraformación). Su efecto real depende de **sedimento y erosión**: retiene la tierra que baja y se llena. Sin erosión solo embalsa agua. | Jugador | terraformacion + erosión futura | L |
| Retención de agua por el suelo | Que la materia orgánica suba la **retención** (`retencion_mm_por_m`) y la infiltración del sustrato: es el bucle «suelo vivo, más agua» del que viven todas estas técnicas. | Sola | suelo + hidrología | M |
| Zonas (frecuencia de uso) | No como regla: ya sale de las distancias que recorren los colonos. Como mucho, una capa de información. | — | logistica | — |

## 5. Lo que hay que tener en cuenta ya (para no cerrar la puerta)

No piden trabajo en el MVP; piden que el diseño de la ecología no lo impida:
1. **Retención y materia orgánica.** Dejar previsto en el contrato suelo → hidrología que `retencion_mm_por_m` e infiltración puedan depender de `mo_pct` (con coeficiente 0 en el MVP). Es el cambio de mayor efecto en todo el documento y hoy está cerrado por escrito.
2. **Cobertura viva y muerta separadas.** La cobertura que publica vegetación debería distinguir la verde de la muerta (hojarasca, biomasa seca, acolchado), para que acolchado y poda tengan dónde caer sin tocar el contrato.
3. **El residuo puede quedarse en el suelo.** El destino de la madera de una tala o poda no debe ser solo «recurso al almacén»: dejarla en la celda tiene que poder convertirse en aporte de materia orgánica (vegetación F10 y F11, suelo F3).
4. **Varias especies y un cultivo por celda.** Los consorcios necesitan que plantas individuales, herbácea y cultivo convivan en la misma celda con su luz y su agua. Comprobar que la especificación de cultivos no lo impide.
5. **Exceso de agua por celda.** Hidrología ya publica lo que no se infiltró (para el barro de caminos). Mantenerlo: es lo que leerá la erosión, sin la cual presas y terrazas pierden la mitad de su sentido.
6. **Acequia sin fuente y trazado a nivel.** Que nada en obras hidráulicas exija que una acequia nazca de un cauce, y que las herramientas de trazado puedan mostrar o seguir curvas de nivel.
7. **Las obras envejecen.** Si algún día muros y zanjas se degradan sin mantenimiento (lo documentado), el estado de una obra debe poder guardar su desgaste. No hace falta ahora; sí no asumir que una obra terminada es eterna.

## 6. Preguntas para el usuario

1. [PREGUNTA] ¿La permacultura entra como **estilo de juego posible** que sale de las reglas generales (recomendado por los pilares 1 y 2), o como **rama tecnológica** con herramientas propias?
2. [PREGUNTA] ¿Se abre ya la puerta del punto 5.1 (materia orgánica → retención) en el contrato de suelo, aunque valga 0 en el MVP?
3. [PREGUNTA] ¿La poda, cuando llegue, va con recolección (como está escrito) o con vegetación, dado que su efecto principal sería en el suelo?
4. [PREGUNTA] ¿La zanja a nivel es una acequia (≤ 1 m) o una zanja de terraformación (≥ 2 m)? La primera es más barata y más fiel a la escala de un *swale*.
5. [PREGUNTA] ¿Se adelanta la erosión en el plan de largo plazo? Presas pequeñas y terrazas abandonadas dependen de ella.
6. [PREGUNTA] ¿Se cuenta la evidencia débil (línea clave, poda como motor) como mecánica, o solo lo que tiene base [DOC]? Recomendado: mecánicas que salgan del agua y la materia orgánica, sin efectos propios para lo [MOV].

## Preguntas abiertas

Las seis de la sección 6.

## Fuentes

Consultadas el 2026-12-22. «Resumen» indica que solo se leyó el resumen o un fragmento, no el texto completo.

- [F1] Wikipedia, «Permaculture» y «David Holmgren» (colaborativa, consultada en su versión de 2026). https://en.wikipedia.org/wiki/Permaculture · https://en.wikipedia.org/wiki/David_Holmgren. Holmgren, D. (2002), *Permaculture: Principles and Pathways Beyond Sustainability* (citado por las anteriores).
- [F2] Ferguson, R. S. y Lovell, S. T. (2014). «Permaculture for agroecology: design, movement, practice, and worldview. A review». *Agronomy for Sustainable Development* 34(2), 251–274. doi:10.1007/s13593-013-0181-6. https://ideals.illinois.edu/items/91238/bitstreams/237298/data.pdf (resumen).
- [F3] Wikipedia, «Syntropic agriculture» y «Ernst Götsch» (colaborativa; afirmaciones marcadas «cita requerida»). https://en.wikipedia.org/wiki/Syntropic_agriculture · https://en.wikipedia.org/wiki/Ernst_G%C3%B6tsch
- [F4] Mongabay (2020-07). «In syntropic agriculture, farmers stop fighting nature and learn to embrace it». https://news.mongabay.com/2020/07/in-syntropic-agriculture-farmers-stop-fighting-nature-and-learn-to-embrace-it/ (divulgación).
- [F5] Wikifarmer, «What is Syntropic Farming, and how can farmers benefit» (autor del sector, s. f.). https://wikifarmer.com/library/en/article/what-is-syntropic-farming-and-how-farmer-can-benefit-from-it · Agenda Götsch (sitio oficial). https://agendagotsch.com/en/?p=14030 (resumen; [MOV]).
- [F6] Wikipedia, «Keyline design». https://en.wikipedia.org/wiki/Keyline_design · Resilience.org (2015-11-10), «Growing Topsoil». https://www.resilience.org/stories/2015-11-10/growing-topsoil/
- [F7] Jacobi, J. et al. (2025). «Syntropic farming systems for reconciling productivity, ecosystem functions, and restoration». *The Lancet Planetary Health* 9(4), e314–e325. doi:10.1016/S2542-5196(25)00047-6. https://orgprints.org/id/eprint/55809/ (resumen).
- [F8] Pereira, S. M., Hoffman, M. R. y Salemi, L. F. (2024). «Are syntropic agroforestry systems microclimatically similar to tropical forests?». Preprint Research Square (2024-04); *Journal of Forest and Environmental Science* 41(1), 137–143. https://repositorio.unb.br/handle/10482/50938 (resumen).
- [F9] Krause et al. (2025). *Agriculture, Ecosystems & Environment* 393, 109820. https://orgprints.org/id/eprint/56574/1/krause-etal-2025-AgricultureEcosystemsEnvironment-Vol393-No109820-p1-13.pdf (resumen).
- [F10] Morales Belpaire et al. (2025). Restos de poda y nutrientes en cacao, *Plant and Soil*. https://orgprints.org/id/eprint/57449/ (resumen).
- [F11] Metaanálisis de agroforestería y materia orgánica (2023). *Plant and Soil*. doi:10.1007/s11104-023-06385-w. https://link.springer.com/article/10.1007/s11104-023-06385-w (resumen).
- [F12] Li, C. et al. (2020). «Syndromes of production in intercropping impact yield gains». *Nature Plants*. doi:10.1038/s41477-020-0680-9. https://www.nature.com/articles/s41477-020-0680-9 (resumen; autor principal confirmado: Li, C.).
- [F13] Qin, W., Hu, C. y Oenema, O. (2015). Metaanálisis de acolchado en maíz y trigo. *Scientific Reports* 5, 16210. https://pmc.ncbi.nlm.nih.gov/articles/PMC4653642/
- [F14] Lakew Tefera et al. (2024). Metaanálisis de captación de agua *in situ* en África subsahariana. *Sustainability* 16(15), 6427. https://www.mdpi.com/2071-1050/16/15/6427 (resumen).
- [F15] «The Effect of Water Harvesting Techniques on Runoff, Sedimentation, and Soil Properties» (2009). FAO AGRIS. https://agris.fao.org/search/fr/records/65df49e07c7033e84bed49e3 (resumen).
- [F16] UNCCD, «Microcatchment rainwater harvesting» (s. f.). https://www.unccd.int/land-and-life/sds/toolbox/microcatchment-rainwater-harvesting
- [F17] Búsqueda sin resultado: no encontré ensayos de campo de *swales* agrícolas a nivel (sí de cunetas de carretera, contexto distinto).
- [F18] On Pasture (2013-06-24). Ensayo de arado de línea clave en Vermont (fuente secundaria, no verificada en el original). https://onpasture.com/2013/06/24/keyline-plowing-gets-you-522720-worms-for-280
- [F19] Efecto de los azudes en escorrentía y sedimento en pequeñas cuencas semiáridas (Arizona). https://experts.arizona.edu/en/publications/effect-of-check-dams-on-runoff-sediment-yield-and-retention-on-sm/ (resumen).
- [F20] Lucas-Borja, M. E. et al. (2021). «Check dams worldwide: objectives, functions, effectiveness and undesired effects». *CATENA*. https://hal.archives-ouvertes.fr/hal-03224592 (resumen).
- [F21] Moreno de las Heras et al. (2018), EGU2018-6733. https://meetingorganizer.copernicus.org/EGU2018/EGU2018-6733.pdf · «Erosion and terrace failure due to agricultural land abandonment in a semi-arid environment» (cuenca del Cárcavo). https://dare.uva.nl/record/1/293203 (resúmenes).
