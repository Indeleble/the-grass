---
titulo: Trazabilidad de los borradores de visión
sistema: sistemas
estado: borrador
fecha: 2026-11-27
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/borradores/
  - docs/00-vision/lore.md
  - docs/30-investigacion/sintesis-borradores-2026-11-20.md
---

# Trazabilidad de los borradores

Cada sección de los borradores de `docs/00-vision/borradores/` y del lore tiene un destino: un subsistema de `10-sistemas/`, `aplazado`, `descartado` o `contexto`. Si una sección va a varios subsistemas, el primero es el principal. Donde un borrador choca con la descripción del juego, manda la descripción (decisiones D#).

Estados: `pendiente` (va a un subsistema aún sin especificar), `incluido` (lo marca `/design-system` cuando la especificación lo cubre), `aplazado`, `descartado`, `contexto`. Las filas no se borran.

Creado por `/desglosar-vision` el 2026-11-21 con el árbol aprobado por el usuario. Decisiones del usuario de ese día que cambian destinos: el ánimo básico entra en el núcleo y la decoración autónoma va a `colonos/animo`; el desarrollo de atributos en la infancia se aplaza; la vivienda va dentro de `construccion/edificios`; el guardado tiene especificación propia.

Actualizado el 2026-11-21 (tarde) con las correcciones de `docs/30-investigacion/revision-arbol-sistemas-2026-11-21.md` (C-2 a C-10; M-1, M-2, M-3, M-7) y la tercera ronda de decisiones (D30 a D36):
- Subsistemas nuevos: `produccion/recursos-y-materiales` (catálogo de recursos, C-6), `interfaz/ayuda` (enseñar el juego, C-7; ningún borrador tiene una sección propia para él) y `colonos/ocio` (D31). Después, `partida/opciones-y-mods` (M-6), que tampoco tiene sección en los borradores.
- Tiempo libre (C-10): `colonos/necesidades` es dueño del reparto del día y del hueco libre; `colonos/animo` define las actividades autónomas sobre el entorno (decorar, buscar un sitio agradable, cuidar plantas); `colonos/ocio` define el resto (ocio por oficio o interés, socializar, eventos sociales).
- Los eventos sociales, el festín de cosecha y la taberna como lugar de ocio dejan de estar aplazados y pasan a `colonos/ocio` (D31).

| Borrador | Sección | Destino | Estado | Nota |
|---|---|---|---|---|
| agriculture.md | ## Concepto Central | agricultura/cultivos, agricultura/ganaderia | pendiente | |
| agriculture.md | ## Ciclo Agrícola Estacional | agricultura/cultivos, mundo/clima | pendiente | clima: incluido (temperatura, lluvia, heladas y sequía: reglas 3, 4, 6, 11 y 14; F2, F3 y F7, 2026-11-26); calendario, crecimiento, plagas, hongos y rangos, aplazados a agricultura/cultivos |
| agriculture.md | ### Efectos de cada estación en los cultivos | agricultura/cultivos | pendiente | |
| agriculture.md | ## Agricultura | agricultura/cultivos | pendiente | |
| agriculture.md | ### Ciclo de Cultivo | agricultura/cultivos | pendiente | |
| agriculture.md | ### Rendimiento y Calidad de la Cosecha | agricultura/cultivos, colonos/trabajo | pendiente | C13: unificar la fórmula de eficiencia en colonos/trabajo |
| agriculture.md | ### Catálogo de Cultivos | agricultura/cultivos | pendiente | nopal (D23); recolección (borrador 2026-11-27): la tuna silvestre del nopal como primera comida |
| agriculture.md | ### Gestión del Suelo | mundo/suelo, agricultura/cultivos | pendiente | suelo: parcial (borrador 2026-11-27): enmiendas incluidas (regla 8, F4, fichas; la «salud» pasa a materia orgánica); rotación, monocultivo y barbecho, aplazados a cultivos (publican su aporte, regla 7) |
| agriculture.md | ### Irrigación | agua/riego | pendiente | |
| agriculture.md | ### Plagas y Enfermedades de Cultivos | agricultura/cultivos, ecologia/fauna | pendiente | |
| agriculture.md | ## Ganadería | agricultura/ganaderia | pendiente | |
| agriculture.md | ### Animales Disponibles | agricultura/ganaderia | pendiente | polinización de la abeja: radio lo fija ecologia/fauna (D26); sin fauna hostil (D29) |
| agriculture.md | ### Mecánicas de Manejo del Ganado | agricultura/ganaderia | pendiente | |
| agriculture.md | ### Ganadería Regenerativa | agricultura/ganaderia, mundo/suelo | pendiente | suelo: estiércol como enmienda, incluido (fichas); compactación por pastoreo, ±salud y humedad que baja, aplazados a ganadería (regla 12 de suelo) |
| agriculture.md | ### Productos Animales y Cadenas de Procesado | agricultura/ganaderia, produccion/procesos-y-subproductos, produccion/recursos-y-materiales | pendiente | C-6: los productos van al catálogo; recursos-y-materiales: incluido (inventario sin definir; los definirá el subsistema que lo produzca, 2026-11-26) |
| agriculture.md | ## Integración Agricultura–Ganadería: El Ciclo Cerrado | agricultura/cultivos, agricultura/ganaderia | pendiente | |
| agriculture.md | ## Zonas Agrícolas: Estructura Típica | agricultura/cultivos, produccion/zonas | pendiente | |
| agriculture.md | ### Huerto / Bancales (early–mid game) | agricultura/cultivos | pendiente | |
| agriculture.md | ### Granja Mixta (mid–late game) | agricultura/ganaderia | pendiente | |
| agriculture.md | ## Colono Especializado: El Agricultor / Ganadero | colonos/trabajo | pendiente | M-1: solo la habilidad base de la categoría (D9); la especialización se aplaza |
| colonist-attributes.md | ## Concepto Central | colonos/atributos-y-habilidades | incluido | atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ## Atributos | colonos/atributos-y-habilidades | incluido | atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ### Atributos físicos | colonos/atributos-y-habilidades | incluido | atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ### Atributos mentales | colonos/atributos-y-habilidades | incluido | atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ### Atributos sociales | colonos/atributos-y-habilidades | incluido | atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ## Escala y Valores | colonos/atributos-y-habilidades | incluido | atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ### Rangos orientativos | colonos/atributos-y-habilidades | incluido | atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ## Desarrollo de Atributos | colonos/atributos-y-habilidades | incluido | atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ### Reglas de desarrollo | colonos/atributos-y-habilidades | incluido | M-1: el crecimiento con la práctica y el efecto de la edad son núcleo (D9); el desarrollo durante la infancia se aplaza (ver «Sistema de Educación»); atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ### Herencia | colonos/atributos-y-habilidades | incluido | núcleo (D9); atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ## Atributos y Puestos de Trabajo | colonos/trabajo | incluido | trabajo (borrador 2026-11-27): puestos con categoría y atributos principal y secundario |
| colonist-attributes.md | ### Efecto en la eficiencia | colonos/trabajo | incluido | C13: trabajo (borrador 2026-11-27) unifica la fórmula de eficiencia (F1, F2) |
| colonist-attributes.md | ## Afinidad y Satisfacción Laboral | aplazado (D9) | aplazado | afinidades |
| colonist-attributes.md | ## Visibilidad para el Jugador | colonos/atributos-y-habilidades | incluido | atributos-y-habilidades (2026-11-26): panel de zona solo informativo; afinidad aplazada |
| colonist-attributes.md | ## Techo Genético | aplazado (D9) | aplazado | |
| colonist-attributes.md | ## Rasgos | aplazado (D9) | aplazado | |
| colonist-attributes.md | ### Rasgos innatos (al nacer) | aplazado (D9) | aplazado | |
| colonist-attributes.md | ### Rasgos adquiridos (por experiencia) | aplazado (D9) | aplazado | |
| colonist-attributes.md | ## Vista de Colonos | colonos/atributos-y-habilidades | incluido | sección de interfaz de la especificación; atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ### Vista de lista (funcional) | colonos/atributos-y-habilidades | incluido | atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ### Vista de tarjetas (visual) | colonos/atributos-y-habilidades | aplazado | aplazada al vertical slice (decisión del usuario, 2026-11-26) |
| colonist-attributes.md | ## Ciclo de Vida | colonos/ciclo-de-vida | pendiente | |
| colonist-attributes.md | ## Sistema de Habilidades | colonos/atributos-y-habilidades | incluido | solo la habilidad base (D9); atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ### Estructura: Habilidad Base + Especialización | colonos/atributos-y-habilidades | incluido | M-1: la habilidad base por categoría es núcleo; las especializaciones y sus umbrales de acceso se aplazan (D9); atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ### Fórmulas de Eficiencia | colonos/trabajo | incluido | C13: trabajo (borrador 2026-11-27) unifica la fórmula de eficiencia; M-1: solo la fórmula sin especialización es núcleo |
| colonist-attributes.md | ### Curva de Aprendizaje por Edad | colonos/atributos-y-habilidades | incluido | M-1: la curva aplica a la habilidad base (núcleo); los ejemplos de especialización se aplazan (D9); atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ### Escala de Habilidades | colonos/atributos-y-habilidades | incluido | atributos-y-habilidades (2026-11-26) |
| colonist-attributes.md | ### Decaimiento por Desuso | colonos/atributos-y-habilidades | incluido | atributos-y-habilidades (2026-11-26): solo la habilidad base |
| colonist-attributes.md | ## Sistema de Educación | aplazado (D9) | aplazado | educación completa |
| colonist-attributes.md | ### Desarrollo de atributos durante la infancia: simulación por entorno | aplazado (D9) | aplazado | decisión del usuario, 2026-11-21 |
| colonist-attributes.md | ### Zona de Educación | aplazado (D9) | aplazado | |
| colonist-attributes.md | ### El Profesor | aplazado (D9) | aplazado | |
| colonist-attributes.md | ### Aprendiz (14–15 años) | aplazado (D9) | aplazado | |
| colonist-mood.md | ## Concepto Central | colonos/animo | pendiente | ánimo básico en el núcleo (D30) |
| colonist-mood.md | ## Estados de Ánimo | colonos/animo | pendiente | |
| colonist-mood.md | ## Factores que Afectan al Ánimo | colonos/animo | pendiente | |
| colonist-mood.md | ### Positivos | colonos/animo | pendiente | |
| colonist-mood.md | ### Negativos | colonos/animo | pendiente | |
| colonist-mood.md | ### Influencia estacional | colonos/animo | pendiente | |
| colonist-mood.md | ## Personalidad y Tareas | aplazado (D9) | aplazado | afinidades |
| colonist-mood.md | ### Efectos de la afinidad | aplazado (D9) | aplazado | |
| colonist-mood.md | ### Afinidades posibles (preliminar) | aplazado (D9) | aplazado | la afinidad laboral se aplaza; los intereses de ocio (D31) los define colonos/ocio, que puede partir de estas categorías |
| colonist-mood.md | ## Decoración Autónoma | colonos/animo | pendiente | D30, D31: actividad autónoma del núcleo, entra por fases; deja huella y nunca exige atención |
| colonist-mood.md | ### Condición de activación | colonos/animo | pendiente | |
| colonist-mood.md | ### Proceso | colonos/animo | pendiente | |
| colonist-mood.md | ### Tipos de elementos decorativos autónomos | colonos/animo | pendiente | |
| colonist-mood.md | ### Coherencia con el colono | colonos/animo | pendiente | |
| colonist-mood.md | ### Efectos de la decoración en el entorno | colonos/animo | pendiente | |
| colonist-mood.md | ## Decoración por el Jugador | colonos/animo | pendiente | |
| colonist-mood.md | ## Visibilidad para el Jugador | colonos/animo | pendiente | |
| colonist-mood.md | ### Iconos en el mundo | colonos/animo | pendiente | |
| colonist-mood.md | ### Panel de colono (al hacer clic) | colonos/animo, colonos/atributos-y-habilidades | pendiente | atributos y habilidades: incluido (2026-11-26); afinidad aplazada |
| colonist-mood.md | ## Efecto del Ánimo en el Rendimiento | colonos/animo, colonos/trabajo | pendiente | |
| colonist-mood.md | ### Lado negativo (Triste y Angustiado): lineal | colonos/animo | pendiente | |
| colonist-mood.md | ### Lado positivo (Contento y Feliz): por umbral | colonos/animo | pendiente | |
| colonist-mood.md | ## Intervención del Jugador | colonos/animo | pendiente | |
| colonist-mood.md | ### Directa | colonos/animo | pendiente | C-2: choca con §9 (sin microgestión) y el pilar 2; «descanso» individual y «reasignar a tarea preferida» (que depende de afinidades aplazadas) no se adoptan; el tiempo libre se gana con eficiencia (D31) |
| colonist-mood.md | ### Indirecta (mejora de condiciones) | colonos/animo, colonos/ocio | aplazado (visión completa de colonos/ocio) | la infraestructura social es de colonos/ocio |
| colonist-mood.md | ## Eventos Sociales | colonos/ocio | aplazado (visión completa de colonos/ocio) | D31 (antes aplazado por D9); el «Velatorio del árbol» se coordina con colonos/ciclo-de-vida |
| colonist-mood.md | ## Deterioro de Decoraciones | colonos/animo | pendiente | va con la decoración autónoma |
| colonist-mood.md | ## Colono Angustiado: Sin Abandono | colonos/animo | pendiente | |
| cooking.md | ## Concepto Central | produccion/cocina, colonos/nutricion | pendiente | |
| cooking.md | ## Categorías de Nutrientes | colonos/nutricion | pendiente | |
| cooking.md | ### El Bonus de Variedad | colonos/nutricion | pendiente | |
| cooking.md | ## Dieta Semanal y Deficiencias | colonos/nutricion | pendiente | C15: cifras distintas en medicine.md |
| cooking.md | ### Carencias por categoría prolongada | colonos/nutricion, colonos/salud | pendiente | salud (2026-12-09): aplazado con nutrición (enfermedades por carencia, Alpha) |
| cooking.md | ## Sistema de Recetas | produccion/cocina | pendiente | |
| cooking.md | ### Cómo funcionan las recetas | produccion/cocina | pendiente | |
| cooking.md | ### Descubrimiento de Recetas | produccion/cocina | pendiente | |
| cooking.md | ## Catálogo de Recetas (base) | produccion/cocina | pendiente | |
| cooking.md | ### Recetas de Energía | produccion/cocina | pendiente | |
| cooking.md | ### Recetas con Proteína | produccion/cocina | pendiente | |
| cooking.md | ### Recetas Completas (todas las categorías) | produccion/cocina | pendiente | |
| cooking.md | ### Conservas y Elaborados (sin receta de cocina activa) | produccion/cocina, produccion/procesos-y-subproductos, produccion/recursos-y-materiales | pendiente | C-6; recursos-y-materiales: incluido (inventario sin definir; los definirá el subsistema que lo produzca, 2026-11-26) |
| cooking.md | ## Fermentación | produccion/cocina | pendiente | |
| cooking.md | ### Fermentación Láctica | produccion/cocina | pendiente | |
| cooking.md | ### Fermentación Alcohólica | produccion/cocina | pendiente | |
| cooking.md | ## La Taberna | colonos/ocio, produccion/cocina | aplazado (visión completa de colonos/ocio) | D31: lugar de ocio; la cocina la abastece |
| cooking.md | ### Estructura como zona | produccion/cocina, colonos/ocio | aplazado (visión completa de colonos/ocio) | |
| cooking.md | ### Mecánica de suministro | produccion/cocina, colonos/ocio | aplazado (visión completa de colonos/ocio) | los eventos sociales en la taberna van a colonos/ocio (D31) |
| cooking.md | ### La Taberna sin Alcohol: Infusiones y Caldos | produccion/cocina, colonos/ocio | aplazado (visión completa de colonos/ocio) | |
| cooking.md | ## Infraestructura de Cocina | produccion/cocina | pendiente | |
| cooking.md | ### Zona de Cocina Básica (early game) | produccion/cocina | pendiente | |
| cooking.md | ### Cocina Completa (mid game) | produccion/cocina | pendiente | |
| cooking.md | ### Separación entre Cocina y Taberna | produccion/cocina | pendiente | |
| cooking.md | ## El Cocinero | produccion/cocina, colonos/trabajo | pendiente | |
| cooking.md | ## Alimentos Especiales y Eventos | produccion/cocina | pendiente | |
| cooking.md | ### Festín de Cosecha | colonos/ocio, produccion/cocina | aplazado (visión completa de colonos/ocio) | evento social (D31; antes aplazado por D9) |
| cooking.md | ### Alimentos Medicinales | colonos/salud, produccion/cocina | pendiente | salud (2026-12-09): aplazado (alimentos con efecto medicinal habitual, con cocina y nutrición) |
| cooking.md | ## Notas de Implementación Futura | descartado (descripción §9) | descartado | adicciones al alcohol fuera de alcance |
| descripcion-propuesta.md | # The Grass: propuesta de descripción del juego | contexto | contexto | copia de la descripción; la fuente es descripcion-del-juego.md |
| descripcion-propuesta.md | ## 1. Premisa y fantasía | contexto | contexto | |
| descripcion-propuesta.md | ## 2. Pilares (candidatos) | contexto | contexto | |
| descripcion-propuesta.md | ## 3. Bucle principal | contexto | contexto | |
| descripcion-propuesta.md | ## 4. Sistemas núcleo | contexto | contexto | |
| descripcion-propuesta.md | ## 5. Mundo y escala | contexto | contexto | |
| descripcion-propuesta.md | ## 6. Colonos y población | contexto | contexto | |
| descripcion-propuesta.md | ## 7. Progresión y energía | contexto | contexto | |
| descripcion-propuesta.md | ## 8. Tono, estética y referencias | contexto | contexto | |
| descripcion-propuesta.md | ## 9. Lo que el juego no es | contexto | contexto | |
| descripcion-propuesta.md | ## 10. Preguntas abiertas | contexto | contexto | |
| ecology.md | ## Concepto Central | ecologia/estado-ecologico | pendiente | la lluvia no depende de la vegetación (D14). C-4: no hay «victoria informal» ni «hito» (D4); el inicio es un erial con manantial, no un «planeta muerto» (D10). C-3: sin «contaminación residual» (D32); humo y polvo, locales |
| ecology.md | ## Parámetros del Ecosistema | ecologia/estado-ecologico | pendiente | modelo híbrido (D3) |
| ecology.md | ### 1. Cobertura Vegetal (0–100%) | ecologia/vegetacion, ecologia/estado-ecologico | pendiente | sin efecto en la lluvia (D14); vegetación: incluido (F7, cobertura por celda con los cultivos según su fase; borrador 2026-11-27); el parámetro por zona, pendiente para estado-ecologico |
| ecology.md | ### 2. Biodiversidad (0–100) | ecologia/fauna, ecologia/estado-ecologico | pendiente | |
| ecology.md | ### 3. Humedad del Suelo (0–100) | mundo/suelo | incluido | suelo (borrador 2026-11-27): dato de hidrología que suelo lee y publica (reglas 7 y 11); los tramos y sus efectos son de vegetación y cultivos |
| ecology.md | ### 4. Salud del Suelo (0–100) | mundo/suelo | incluido | suelo (borrador 2026-11-27): F2, derivada de materia orgánica y pH; los tramos de efecto en rendimiento y reforestación, aplazados a cultivos y vegetación; calibración, pregunta 11 de suelo |
| ecology.md | ### 5. Temperatura Local (−40 a +60 °C, relativo a la media regional) | mundo/clima | incluido | microclima (D14); mundo/clima: F7 (2026-11-26); calor de la industria aplazado (regla 20); cubiertas vegetales, a construccion/edificios y progresion/tecnologias (edificios, borrador 2026-11-27: aplazadas); confort, a colonos/necesidades o colonos/animo; rango −40/+60 y calor por CO₂ local, descartados por el usuario (2026-11-26) |
| ecology.md | ### Nota sobre simplificación del modelo | ecologia/estado-ecologico | pendiente | |
| ecology.md | ## Estratos Vegetales y Sucesión Ecológica | ecologia/vegetacion | incluido | vegetación (borrador 2026-11-27): sin estratos ni etapas como entidades (D38); la sucesión sale de las condiciones de cada especie |
| ecology.md | ### Los Cinco Estratos | ecologia/vegetacion | incluido | vegetación: la luz que cada estrato deja al siguiente es la sombra de F3 |
| ecology.md | ### Condiciones de Transición | ecologia/vegetacion | incluido | vegetación: suelo → herbácea (F8) y preparación del sitio por unas especies para otras |
| ecology.md | ### Regresión del Ecosistema | ecologia/vegetacion | pendiente | vegetación: mortalidad por estrés, muerte en pie y descomposición, incluidas; el fuego, fuera del MVP (decisión del usuario, 2026-11-27, pregunta 8) |
| ecology.md | ## Catálogo de Especies | ecologia/vegetacion | incluido | vegetación: chopo, sauce, taray, retama, romero, tomillo, nopal, junco y herbácea (pregunta 3); valores sin fuente, a calibrar con el soak |
| ecology.md | ### Árboles | ecologia/vegetacion | incluido | especies húmedas solo en su microhábitat (D24); vegetación: sin semillas de fuera del valle en el MVP (pregunta 9) |
| ecology.md | #### Árboles del Oasis Inicial (garantizados al inicio) | ecologia/vegetacion, mundo/generacion-del-mapa | incluido | especies húmedas solo en su microhábitat (D24); vegetación: especies del MVP del catálogo (borrador 2026-11-27); sin garantías especiales: el inicio es un erial con manantial (D10) |
| ecology.md | #### Árboles Descubribles por Exploración | aplazado (D22) | aplazado | vegetación: sin semillas de fuera del valle en el MVP (pregunta 9) |
| ecology.md | ### Arbustos y Plantas de Reforestación | ecologia/vegetacion | incluido | vegetación: arbustos del MVP incluidos; la plantación por zonas es de reforestación |
| ecology.md | ### Plantas Especiales: Fijadoras de Nitrógeno | ecologia/vegetacion, mundo/suelo | incluido | vegetación: la retama actúa con `factor_aporte_fijadora` en su aporte (F10); suelo: sin nitrógeno explícito (pregunta 2), el «+3 de salud» se calibra con ese factor |
| ecology.md | ## Mecánicas de Reforestación | ecologia/reforestacion | pendiente | |
| ecology.md | ### Viveros | ecologia/reforestacion | pendiente | |
| ecology.md | ### Plantación en el Mapa | ecologia/reforestacion | pendiente | |
| ecology.md | ### Compostaje | mundo/suelo, produccion/procesos-y-subproductos | pendiente | residuos no recogidos: se acumulan in situ (D33); suelo: fichas de compost, humus, estiércol y ceniza incluidas (F4; borrador 2026-11-27); el proceso y la vermicultura, pendientes para procesos |
| ecology.md | ### Biomas Objetivo y Compatibilidad de Especies | ecologia/vegetacion | incluido | C14 cerrada para vegetación por D38: los biomas no son entidades; la compatibilidad es la viabilidad de cada especie en cada sitio (F3; borrador 2026-11-27) |
| ecology.md | ## La Dicotomía Ecológica: Carbón y Vapor | energia/vapor-y-carbon | pendiente | leña y carbón vegetal; el mineral, ampliación futura (D35) |
| ecology.md | ### Impactos del Carbón / Vapor | energia/vapor-y-carbon, colonos/salud | pendiente | impacto local (D14); humo local (D32); cenizas in situ (D33). salud (2026-12-09): el humo y el polvo entran como `aire_local` (F2, contrato provisional sin dueño); el resto, con energía |
| ecology.md | ### La Decisión que Nunca Termina | energia/vapor-y-carbon | pendiente | |
| ecology.md | ## Bosques Funerarios | colonos/ciclo-de-vida, ecologia/reforestacion | pendiente | detalle (D15, D28). C-9: sin «+10 de biodiversidad» plano, el efecto sale de los árboles vivos; especie viable, puede morir, sitio marcado y replantable (D36) |
| ecology.md | ## Fauna Auxiliar y Biodiversidad Animal | ecologia/fauna | pendiente | |
| ecology.md | ### Fauna que aparece con la reforestación | ecologia/fauna | pendiente | |
| ecology.md | ### Fauna Auxiliar en Agricultura | ecologia/fauna, agricultura/cultivos | pendiente | radio de polinización (D26) |
| ecology.md | ## Dominio Tecnológico: Ecología | progresion/tecnologias | pendiente | |
| ecology.md | ## Escala del Mapa y Credibilidad Ecológica | descartado (D1, D14) | descartado | resuelto en la descripción §5 |
| exploration.md | ### Mapa local jugable | mundo/generacion-del-mapa | incluido | Visión general; las expediciones siguen aplazadas (D22) |
| exploration.md | ### Mapa global hexagonal | aplazado (D1) | aplazado | |
| exploration.md | ## Concepto Central | aplazado (D22) | aplazado | |
| exploration.md | ## Expediciones | aplazado (D22) | aplazado | |
| exploration.md | ### Qué es una expedición | aplazado (D22) | aplazado | |
| exploration.md | ### Control durante la expedición | aplazado (D22) | aplazado | |
| exploration.md | ### Notificaciones durante la expedición | aplazado (D22) | aplazado | |
| exploration.md | ### Velocidad de movimiento | aplazado (D22) | aplazado | |
| exploration.md | ### Provisiones | aplazado (D22) | aplazado | |
| exploration.md | ## Lo que se Puede Encontrar | aplazado (D22) | aplazado | |
| exploration.md | ### Recursos naturales | aplazado (D22) | aplazado | |
| exploration.md | ### Especies biológicas | aplazado (D22) | aplazado | |
| exploration.md | ### Documentación | progresion/ruinas | pendiente | solo lo que hay en las ruinas del mapa local (D20) |
| exploration.md | ### Ruinas | progresion/ruinas | pendiente | |
| exploration.md | ### Objetos únicos | progresion/ruinas | pendiente | nunca tecnología funcional (D20) |
| exploration.md | ## Ruinas | progresion/ruinas | pendiente | |
| exploration.md | ### Ruinas Menores (procedurales) | progresion/ruinas, mundo/generacion-del-mapa | pendiente | generación: aplazado, fuera del MVP (regla 11); queda pendiente para ruinas |
| exploration.md | ### Ruinas Mayores (predefinidas con variaciones) | progresion/ruinas | pendiente | C11: nada que funcione (D20) |
| exploration.md | ## Puestos Avanzados | aplazado (D1) | aplazado | |
| exploration.md | ### Establecimiento | aplazado (D1) | aplazado | |
| exploration.md | ### Crecimiento del Puesto Avanzado | aplazado (D1) | aplazado | |
| exploration.md | ### Autonomía vs. dependencia | aplazado (D1) | aplazado | |
| exploration.md | ## El Explorador como Colono | aplazado (D22) | aplazado | |
| exploration.md | ### Atributos relevantes | aplazado (D22) | aplazado | |
| exploration.md | ### Rasgo adquirido: Veterano Explorador | aplazado (D22) | aplazado | |
| exploration.md | ### El explorador no es solo útil fuera | aplazado (D22) | aplazado | |
| exploration.md | ## Riesgos de Expedición | aplazado (D22) | aplazado | |
| exploration.md | ### Accidentes | aplazado (D22) | aplazado | |
| exploration.md | ### Muerte de un explorador | aplazado (D22) | aplazado | |
| exploration.md | ## Otros Grupos Humanos | aplazado (D25) | aplazado | |
| exploration.md | ### Actitud del grupo | aplazado (D25) | aplazado | |
| exploration.md | ### Lo que pueden tener | aplazado (D25) | aplazado | |
| exploration.md | ### Implementación inicial | aplazado (D25) | aplazado | |
| exploration.md | ## Eventos Aleatorios de Expedición | aplazado (D22) | aplazado | |
| exploration.md | ### Estructura del evento | aplazado (D22) | aplazado | |
| exploration.md | ### Tipos de eventos (catálogo inicial, no exhaustivo) | aplazado (D22) | aplazado | |
| exploration.md | ## Cartografía | aplazado (D22) | aplazado | |
| exploration.md | ## Notas de Implementación Futura | aplazado (D22) | aplazado | |
| logistics.md | ## Concepto Central | logistica/transporte | pendiente | |
| logistics.md | ## Tres Escalas de Logística | logistica/transporte | pendiente | la escala 3 se aplaza (D1) |
| logistics.md | ## Escala 1: Intra-zona | logistica/transporte, produccion/zonas | pendiente | |
| logistics.md | ## Escala 2: Inter-zona (dentro del mapa local) | logistica/transporte | pendiente | |
| logistics.md | ### Los Transportistas | logistica/transporte | pendiente | |
| logistics.md | ### Modos de Transporte (progresión) | logistica/transporte, agricultura/ganaderia | pendiente | caravanas locales y ferrocarril de vapor sí (§4) |
| logistics.md | ## Infraestructura de Transporte | logistica/caminos | incluido | Visión general |
| logistics.md | ### Caminos | logistica/caminos, interfaz/herramientas-de-trazado, construccion/obras | pendiente | "MUY IMPORTANTE": la herramienta de trazado. caminos: incluido (sendero y tierra, reglas 5 y 6; modos libre, recto y curva, regla 2; características 1–9, reglas 1–4, 10, 12 y requisitos visuales; característica 10, a arquitectura); compactado y pavimentado aplazados por el usuario; mantenimiento y vehículos aplazados. herramientas-de-trazado (base): incluido (características 1, 2, 3, 4, 5, 8 y 9, reglas 3 y 10–17 y catálogo de uniones; característica 10, a arquitectura; modos alternables, regla 10). Queda pendiente para obras (ejecución) |
| logistics.md | ## Escala 3: Inter-región (Mapa Global) | aplazado (D1) | aplazado | |
| logistics.md | ### Caravanas de larga distancia | aplazado (D1) | aplazado | |
| logistics.md | ### Rutas fijas | aplazado (D1) | aplazado | |
| logistics.md | ### Infraestructura en el mapa global (avanzado) | aplazado (D1) | aplazado | |
| logistics.md | ## Notas de Implementación Futura | descartado (descripción §9) | descartado | comercio fuera de alcance |
| medicine.md | ## Concepto Central | colonos/salud | incluido | salud: Visión general (borrador 2026-12-09) |
| medicine.md | ## Dos Conceptos de Salud | colonos/salud | incluido | salud: Reglas 1 y 7, Estados |
| medicine.md | ### Atributo Salud (1–100) — capacidad innata | colonos/atributos-y-habilidades, colonos/salud | incluido | atributos: incluido en la parte de atributos (Salud efectiva, 2026-11-26); salud lo lee (F2) |
| medicine.md | ### Estado de Salud Actual — condición día a día | colonos/salud | incluido | salud: Reglas 1 y 7, Estados; los porcentajes de rendimiento pasan a datos por gravedad |
| medicine.md | ## Factores de Riesgo | colonos/salud | incluido | salud: Reglas 4, F2 |
| medicine.md | ### Lo que aumenta el riesgo de enfermar | colonos/salud, construccion/edificios | incluido | edificios: incluido (borrador 2026-11-27, regla 9: publica superficie, plazas y ocupación; el efecto es de salud); hacinamiento → vivienda. C-3: el «agua de fuente contaminada» no existe (D12, D13); queda la falta de acceso al agua. Residuos acumulados y humo o polvo locales sí (D32, D33). salud (2026-12-09): dieta, hacinamiento, higiene, aire y frío en F2; aplazados la zoonosis y la baja biodiversidad con plagas |
| medicine.md | ### Lo que reduce el riesgo de enfermar | colonos/salud | incluido | salud: dieta, letrina, Salud alta y temperatura (F2); aplazados los alimentos medicinales habituales y el entorno verde |
| medicine.md | ## Tipos de Afecciones | colonos/salud | incluido | salud: catálogo de seis en datos (Regla 2, Parámetros) |
| medicine.md | ### Lesiones (traumáticas) | colonos/salud | incluido | salud: `wound`, `burn`, `fracture` (la herida profunda y la hemorragia son las gravedades grave y crítica de `wound`); aplazada la luxación |
| medicine.md | ### Enfermedades Infecciosas | colonos/salud | incluido | C-3: la infección gastrointestinal viene de alimento en mal estado o higiene local, no de agua contaminada (D12, D13). salud: tres infecciosas; infección de herida como complicación (Regla 5); el brote es efecto del contagio |
| medicine.md | ### Enfermedades Crónicas y Ocupacionales | colonos/salud | aplazado | Alpha, con nutrición y herramientas |
| medicine.md | ### Enfermedades por Carencia Nutricional | colonos/salud, colonos/nutricion | aplazado | C15; con `colonos/nutricion` |
| medicine.md | ## Propagación y Epidemias | colonos/salud | incluido | salud: Regla 9, F5 |
| medicine.md | ### Cuarentena | colonos/salud | incluido | C-2: la cuarentena por colono roza §9 (sin microgestión); la especificación prefiere una política por zona o edificio (pilar 2) y deja lo individual como excepción. salud: Regla 10, política por edificio o zona |
| medicine.md | ### Escenario de epidemia | colonos/salud | incluido | salud: aviso de brote informativo al superar el umbral (estado actual, no predicción) |
| medicine.md | ## Infraestructura Médica | colonos/salud | incluido | salud: sin infraestructura, letrina e higiene; enfermería y hospital aplazados |
| medicine.md | ### Sin infraestructura (early game) | colonos/salud | incluido | salud: descansan en casa (Regla 8) |
| medicine.md | ### Zona de enfermería (mid early game) | colonos/salud | aplazado | Alpha (mapa de sistemas) |
| medicine.md | ### Hospital (mid-late game) | colonos/salud | aplazado | Visión completa (mapa de sistemas) |
| medicine.md | ### Letrina e Higiene | colonos/salud | incluido | sin agua contaminada (D13). salud: Reglas 4 y 11, F2; aplazadas la fosa séptica y el desagüe |
| medicine.md | ## Herboristería y Plantas Medicinales | colonos/salud | incluido | salud: recurso `remedy` y proceso de preparación, simplificado |
| medicine.md | ### Plantas disponibles en el oasis inicial | colonos/salud, ecologia/vegetacion | incluido | vegetación: las especies del MVP (tomillo, romero, etc.) existen como plantas; su uso medicinal es de colonos/salud (2026-12-09: materia prima de `remedy`, sin efecto propio por planta) |
| medicine.md | ### Plantas descubribles en expedición | aplazado (D22) | aplazado | M-7: la amapola (MD-12) roza las adicciones fuera de alcance (§9); si vuelve, sin mecánica de adicción |
| medicine.md | ### Preparación de remedios | colonos/salud | incluido | salud: un proceso, un recurso `remedy`; infusión, cataplasma y tintura aplazadas |
| medicine.md | ## El Médico | colonos/salud, colonos/trabajo | aplazado | Alpha, con la enfermería |
| medicine.md | ## Relación con Otros Sistemas | colonos/salud | incluido | agua: D13; exploración: D22. salud: Interacción con otros sistemas |
| medicine.md | ## Decisiones de Diseño Tomadas | colonos/salud | incluido | lo que choque con D5 o D13 lo decide la descripción. M-7: MD-12 amapola, sin adicciones (§9): descartada. MD-09 herbario y MD-13 expediciones: aplazadas (D22) |
| medicine.md | ## Demografía y Esperanza de Vida | colonos/ciclo-de-vida | pendiente | de ciclo de vida (esperanza de vida emergente, regla 11); salud solo aporta las causas |
| medicine.md | ### Punto de Partida | colonos/ciclo-de-vida, partida/inicio-y-fin | pendiente | 12 colonos. C-3: la esperanza de vida inicial no se explica por «contaminación residual» (D32) |
| medicine.md | ### Factores que Determinan la Esperanza de Vida | colonos/ciclo-de-vida | pendiente | C-3: se quita la «contaminación residual»; el entorno actúa por humo y polvo locales, higiene y residuos (D32, D33) |
| medicine.md | ### Rango de Juego | colonos/ciclo-de-vida | pendiente | |
| medicine.md | ### Ciclo de Vida Individual | colonos/ciclo-de-vida | pendiente | |
| medicine.md | ### Visibilidad para el Jugador | colonos/ciclo-de-vida | pendiente | |
| medicine.md | ### Nacimientos | colonos/ciclo-de-vida | pendiente | |
| medicine.md | ### Dinámicas Generacionales | colonos/ciclo-de-vida | pendiente | |
| tech-catalog.md | ## Notas de Uso | progresion/tecnologias | pendiente | C8: IDs de texto (D17) |
| tech-catalog.md | ## Dominio 1: Madera | progresion/tecnologias | pendiente | |
| tech-catalog.md | ## Dominio 2: Piedra | progresion/tecnologias | pendiente | |
| tech-catalog.md | ## Dominio 3: Arcilla y Cerámica | progresion/tecnologias | pendiente | |
| tech-catalog.md | ## Dominio 4: Metal | progresion/tecnologias | pendiente | conocer ≠ fabricar (D21) |
| tech-catalog.md | ## Dominio 5: Fibra y Textil | progresion/tecnologias | pendiente | |
| tech-catalog.md | ## Dominio 6: Agricultura | progresion/tecnologias | pendiente | |
| tech-catalog.md | ## Dominio 7: Ganadería | progresion/tecnologias | pendiente | |
| tech-catalog.md | ## Dominio 8: Medicina | progresion/tecnologias | pendiente | C8: colisión MD-06/MD-07 |
| tech-catalog.md | ## Dominio 9: Construcción | progresion/tecnologias | pendiente | |
| tech-catalog.md | ## Dominio 10: Exploración | aplazado (D22) | aplazado | |
| tech-catalog.md | ## Dominio 11: Ecología | progresion/tecnologias | pendiente | |
| tech-catalog.md | ## Resumen de Criterio de Desbloqueo | progresion/investigacion | pendiente | |
| tech-catalog.md | ## Nota sobre Herramientas Cruzadas | progresion/tecnologias, produccion/herramientas | pendiente | |
| tech-tree.md | ## Concepto Central | progresion/investigacion | pendiente | |
| tech-tree.md | ## Los Dos Tipos de Progreso | progresion/investigacion | pendiente | |
| tech-tree.md | ### Mejoras incrementales (práctica sola) | progresion/investigacion | pendiente | |
| tech-tree.md | ### Avances cualitativos (práctica + investigador) | progresion/investigacion | pendiente | |
| tech-tree.md | ## Los Investigadores | progresion/investigacion | pendiente | |
| tech-tree.md | ### Perfil | progresion/investigacion | pendiente | |
| tech-tree.md | ### Jornada partida | progresion/investigacion | pendiente | |
| tech-tree.md | ### Múltiples investigadores por dominio | progresion/investigacion | pendiente | |
| tech-tree.md | ### Continuidad institucional | progresion/investigacion | pendiente | |
| tech-tree.md | ## La Biblioteca | progresion/investigacion | pendiente | |
| tech-tree.md | ### Función dual | progresion/investigacion | pendiente | |
| tech-tree.md | ### Capacidad | progresion/investigacion | pendiente | |
| tech-tree.md | ### Los libros | progresion/investigacion, progresion/ruinas | pendiente | |
| tech-tree.md | ### Efecto en los colonos | progresion/investigacion | pendiente | |
| tech-tree.md | ## Dominios Tecnológicos | progresion/investigacion, progresion/tecnologias | pendiente | C7: 10 u 11 dominios; faltan energía, química básica y electricidad (D27) |
| tech-tree.md | ### Libertad dentro del dominio | progresion/investigacion | pendiente | |
| tech-tree.md | ## Ejemplo de Flujo Completo | progresion/investigacion | pendiente | |
| tech-tree.md | ## Visibilidad para el Jugador | progresion/investigacion, interfaz/ayuda | pendiente | C-7: explicar qué falta para un avance |
| tech-tree.md | ### Panel del dominio | progresion/investigacion | pendiente | |
| tech-tree.md | ## Pendiente: Catálogo de Tecnologías por Dominio | progresion/tecnologias | pendiente | |
| tools.md | ## Concepto Central | produccion/herramientas | pendiente | |
| tools.md | ## Ciclo de Vida de una Herramienta | produccion/herramientas | pendiente | |
| tools.md | ### Durabilidad y reparación | produccion/herramientas | pendiente | |
| tools.md | ## Propiedad y Almacenamiento | produccion/herramientas, logistica/almacenamiento | pendiente | almacenamiento: solo como extensibilidad (esquema de tipos por datos; borrador 2026-11-27); el almacén de herramientas, pendiente para herramientas y edificios |
| tools.md | ### Sin herramienta disponible | produccion/herramientas | pendiente | |
| tools.md | ## Especialización: Una Herramienta por Tarea | produccion/herramientas | pendiente | |
| tools.md | ### Categorías y herramientas por trabajo | produccion/herramientas | pendiente | |
| tools.md | #### Madera | produccion/herramientas, produccion/recoleccion | pendiente | recolección: `talar` incluido (borrador 2026-11-27); la herramienta, para herramientas |
| tools.md | #### Piedra y minería | produccion/herramientas, produccion/mineria | pendiente | la extracción, para minería (borrador 2026-11-27); la herramienta, para herramientas |
| tools.md | #### Agricultura | produccion/herramientas, agricultura/cultivos | pendiente | |
| tools.md | #### Ganadería | produccion/herramientas, agricultura/ganaderia | pendiente | |
| tools.md | #### Construcción | produccion/herramientas, construccion/obras | pendiente | |
| tools.md | #### Artesanía y manufactura | produccion/herramientas, produccion/procesos-y-subproductos | pendiente | |
| tools.md | #### Caza y exploración | produccion/herramientas | pendiente | la exploración está aplazada (D22); la caza no tiene subsistema propio |
| tools.md | #### Medicina | produccion/herramientas, colonos/salud | pendiente | salud (2026-12-09): aplazado (instrumental médico, con la enfermería en Alpha) |
| tools.md | ## Evolución Tecnológica: Material × Diseño | produccion/herramientas, progresion/tecnologias | pendiente | |
| tools.md | ### Tiers de material | produccion/herramientas | pendiente | |
| tools.md | ### Tiers de diseño (desbloqueados por árbol tecnológico) | produccion/herramientas | pendiente | |
| tools.md | ### Calidad total | produccion/herramientas | pendiente | |
| tools.md | ## Fabricación de Herramientas | produccion/herramientas | pendiente | |
| tools.md | ### Puestos de fabricación y capacidades | produccion/herramientas | pendiente | |
| tools.md | ### Materiales necesarios (ejemplos) | produccion/herramientas | pendiente | |
| tools.md | ### El rol del artesano | produccion/herramientas, colonos/trabajo | pendiente | |
| tools.md | ## Herramientas y el Early Game (Bootstrapping) | produccion/herramientas | pendiente | |
| tools.md | ## Integración con Otros Sistemas | produccion/herramientas | pendiente | |
| tools.md | ### Eficiencia de zona (ver `zone-system.md`) | produccion/herramientas, colonos/trabajo | pendiente | C13: trabajo (borrador 2026-11-27) unifica la eficiencia; herramientas, pendiente |
| tools.md | ### Almacén de herramientas (ver `construccion/edificios`) | produccion/herramientas, construccion/edificios | pendiente | antes citaba `building-system.md`, que no existe; edificios (borrador 2026-11-27): aplazado a `produccion/herramientas`, fuera del MVP |
| tools.md | ### Atributos del colono (ver `colonist-attributes.md`) | produccion/herramientas, colonos/trabajo | pendiente | |
| tools.md | ## Herramientas en Expediciones | aplazado (D22) | aplazado | |
| tools.md | ## Herramientas del Mundo Antiguo (Ruinas) | progresion/ruinas, produccion/herramientas | pendiente | C11: nunca tecnología funcional (D20) |
| tools.md | ## Equipamiento Animal (Subsistema) | agricultura/ganaderia, logistica/transporte | pendiente | |
| tools.md | ## Reparación de Herramientas | produccion/herramientas | pendiente | |
| tools.md | ### Flujo de reparación | produccion/herramientas | pendiente | |
| water.md | ## Concepto Central | agua/hidrologia | incluido | Visión general; reglas 1 y 13; el "manantial garantizado", sustituido por D37 |
| water.md | ## Dinámica de expansión lejana (objetivo de mecánica) | agua/hidrologia, agua/obras-hidraulicas | pendiente | hidrología: incluido (reglas 5 y 13); conducir el agua queda pendiente para obras-hidraulicas |
| water.md | ## El modelo dinámico del agua | agua/hidrologia | incluido | Reglas 1 y 5 (H-01) |
| water.md | ### Manantial del oasis (garantizado al inicio) | agua/hidrologia, mundo/generacion-del-mapa | descartado | D37: no hay manantial; lo sustituye un antiguo río con caudal mínimo |
| water.md | ### El flujo sigue el terreno | agua/hidrologia | incluido | Reglas 1 y 13 |
| water.md | ### La acumulación es emergente | agua/hidrologia | incluido | Regla 5; V_min pasa a `profundidad_visible_min_m` |
| water.md | ### Qué puede pasar con el agua con el tiempo | agua/hidrologia | incluido | Reglas 5, 9 y 13; "deforestar la cuenca baja el manantial" pasa a la recarga del acuífero (F5, D37); traer agua de otro sitio, a obras-hidraulicas |
| water.md | ## Cómo el jugador interactúa con el agua | agua/hidrologia, agua/obras-hidraulicas | pendiente | hidrología: incluido (regla 10 y reparto proporcional); queda pendiente para obras-hidraulicas |
| water.md | ### Crecer un foco de agua existente | agua/hidrologia, agua/obras-hidraulicas | pendiente | hidrología: incluido (F4 sombra, F5 recarga); el dique y el canal quedan pendientes para obras-hidraulicas |
| water.md | ### Encontrar nuevas fuentes de agua | agua/hidrologia, agua/obras-hidraulicas | pendiente | hidrología: exploración aplazada (D22), "la lluvia sube al reforestar" descartado (D14); pozos pendientes para obras-hidraulicas |
| water.md | ### Redirigir el flujo | agua/obras-hidraulicas, mundo/terraformacion | pendiente | terraformación: incluido (Visión general, regla 3: una zanja actúa de canal); los canales construidos quedan pendientes para obras-hidraulicas |
| water.md | ### Reducir o consumir el agua | agua/hidrologia, agua/riego | pendiente | hidrología: incluido (regla 10, casos límite); queda pendiente para riego |
| water.md | ## Fuentes de Agua | agua/hidrologia | incluido | Visión general: río (D37), lluvia y acuífero |
| water.md | ### Manantiales (fuentes subterráneas) | agua/hidrologia | descartado | D37; su recarga y agotamiento pasan al acuífero (regla 8, F5) |
| water.md | ### Lluvia | mundo/clima, agua/hidrologia | incluido | la reforestación no cambia la lluvia (D14); hidrología: incluido (regla 3); clima: incluido (regla 2 y tipo de año, 2026-11-26); lo modificable por reforestación, descartado (D14) |
| water.md | ### Pozos | agua/obras-hidraulicas | pendiente | |
| water.md | ## Cuerpos de Agua | agua/hidrologia | incluido | Regla 5, estados |
| water.md | ### Ríos | agua/hidrologia | incluido | Desbordes (D12, regla 12); cauce cortado y lecho visible (estados, requisitos visuales) |
| water.md | ### Lagos y Charcas | agua/hidrologia, ecologia/vegetacion | incluido | Regla 5; la ribera de las orillas es de vegetación: incluido (`cobertura_orilla`, `radio_orilla_m`; borrador 2026-11-27) |
| water.md | ### Lechos Secos | agua/hidrologia, mundo/generacion-del-mapa | incluido | generación: reglas 4 y 5 (el lecho es de grava y la arcilla va a los meandros); hidrología: reactivación sin regla especial (regla 5) |
| water.md | ### Mar Seco | mundo/generacion-del-mapa | descartado | el usuario (2026-11-21): no es un rasgo de un antiguo río |
| water.md | ## Agua → Humedad → Bioma → Vegetación | mundo/suelo, ecologia/vegetacion | incluido | suelo: humedad incluida, bioma aplazado (pregunta 13: una etiqueta sería de estado-ecologico); vegetación: viabilidad por humedad (F1–F3), sin biomas (D38); borradores 2026-11-27 |
| water.md | ## El Ciclo del Agua | agua/hidrologia, mundo/clima | incluido | hidrología: incluido (reglas 3 a 9); clima: incluido (lluvia, 2026-11-26); «menos viento en el suelo», cubierto por la sombra de hidrología; transpiración y lluvia descartadas (D14); manantiales descartados (D37) |
| water.md | ### Balances Estacionales | agua/hidrologia, mundo/clima | incluido | hidrología: incluido (F1 y parámetros por estación, con el río en lugar de los manantiales); clima: incluido (`lluvia_mm_estacion`, `et0_mm_dia`, 2026-11-26) |
| water.md | ## El Agua como Recurso de Consumo | colonos/necesidades, agua/obras-hidraulicas | pendiente | |
| water.md | ### Fuentes de agua potable | colonos/necesidades, agua/obras-hidraulicas | pendiente | |
| water.md | ### Gestión de la necesidad de agua | colonos/necesidades | pendiente | |
| water.md | ## Infraestructura Hídrica | agua/obras-hidraulicas | pendiente | |
| water.md | ### Canales y Acequias | agua/obras-hidraulicas, interfaz/herramientas-de-trazado | pendiente | |
| water.md | ### Embalses y Diques | agua/obras-hidraulicas | pendiente | rotura e inundación (D12) |
| water.md | ### Terrazas | mundo/terraformacion, agua/obras-hidraulicas | incluido | terraformación: reglas 9 y 10 (muro de madera o piedra; retención por simulación); no son entidad, así que no queda nada para obras-hidraulicas |
| water.md | ### Cisternas | agua/obras-hidraulicas | pendiente | |
| water.md | ### Norias y Shadufs | agua/obras-hidraulicas | pendiente | |
| water.md | ### Tuberías | agua/obras-hidraulicas | pendiente | |
| water.md | ## Riego Agrícola | agua/riego | pendiente | |
| water.md | ### Cómo se irriga un campo | agua/riego | pendiente | |
| water.md | ### Acequias de campo (irrigación interna) | agua/riego | pendiente | |
| water.md | ### Eficiencia del riego | agua/riego | pendiente | |
| water.md | ## Molinos de Agua | energia/mecanica, agua/obras-hidraulicas | pendiente | M-2: la obra (azud, caz) es de obras-hidraulicas |
| water.md | ## Efectos sobre la Ecología | mundo/suelo, ecologia/vegetacion | pendiente | suelo: sin cambio, los efectos sobre infiltración y evaporación son de hidrología (regla 11); vegetación: incluido (consumo de agua F9, `mejora_veg`, `sombra_veg`, `sombra_orilla`); borradores 2026-11-27 |
| water.md | ## Visibilidad para el Jugador | agua/hidrologia | incluido | Requisitos visuales y sonoros, requisitos de interfaz |
| water.md | ### Lo que se ve sin herramientas | agua/hidrologia | incluido | Requisitos visuales y sonoros |
| water.md | ### Overlay hídrico | interfaz/capas-de-informacion | pendiente | |
| water.md | ## Relación con Otros Sistemas | agua/hidrologia | incluido | Interacción con otros sistemas |
| water.md | ## Decisiones de Diseño Tomadas | agua/hidrologia, agua/obras-hidraulicas, agua/riego | pendiente | H-16 anulada por D14; H-19 anulada por D12; hidrología: H-01, H-02b, H-17, H-18 y H-21 incluidas, H-02 a H-04 descartadas (D37), H-20 descartada (D12); el resto, pendiente para obras-hidraulicas y riego |
| water.md | ## Notas de Implementación Futura | descartado (D12) | descartado | contaminación del agua |
| world-generation.md | ## Concepto Central | mundo/generacion-del-mapa | incluido | Visión general y Fantasía; "prácticamente infinito" anulado por D1; el manantial, por D37 |
| world-generation.md | ## Estructura del Mundo | mundo/generacion-del-mapa | incluido | Visión general |
| world-generation.md | ### Escala | mundo/generacion-del-mapa | incluido | Visión general (1:1, 4 km en el MVP); la unidad mínima, a Pendiente de arquitectura |
| world-generation.md | ### Punto de inicio garantizado | mundo/generacion-del-mapa, partida/inicio-y-fin | pendiente | generación: incluido (reglas 3, 7, 8 y 9; el manantial, sustituido por D37); queda pendiente para inicio-y-fin |
| world-generation.md | ## Sistema de Biomas | mundo/generacion-del-mapa, ecologia/vegetacion | incluido | C14 cerrada por D38: los biomas no son entidades; generación: descartado; vegetación: sin biomas, la vegetación está o no según las condiciones del sitio (borrador 2026-11-27) |
| world-generation.md | ### Biomas del mundo | mundo/generacion-del-mapa, ecologia/vegetacion | incluido | D38; generación: descartado; vegetación: los umbrales de humedad de la tabla pasan a los rangos por especie (`h_min_pct`, `h_max_pct`; borrador 2026-11-27) |
| world-generation.md | ## Simulación Hídrica (integrada en el terreno) | agua/hidrologia | incluido | Reglas 3 a 9; las "zonas de alta infiltración" salen del sustrato (F2); "lluvia según cobertura" descartado (D14) |
| world-generation.md | ## Terraformación | mundo/terraformacion | incluido | Visión general; reglas 1, 2, 9 y 12; requisitos de interfaz |
| world-generation.md | ### Nivelar / aplanar zonas | mundo/terraformacion | incluido | Regla 1 (allanar); F3; el efecto sobre el agua en hidrología (regla 13) |
| world-generation.md | ### Cavar canales y acequias | mundo/terraformacion, agua/obras-hidraulicas | pendiente | terraformación: incluido (la zanja, regla 1); coste en herramientas aplazado a produccion/herramientas; bifurcaciones y compuertas pendientes para obras-hidraulicas; ribera, para vegetación |
| world-generation.md | ### Construir terrazas en pendientes | mundo/terraformacion | incluido | Reglas 1, 9 y 10; Fantasía. Terraza como entidad: descartado por el usuario (2026-11-21); humedad y microclima por simulación |
| world-generation.md | ## Recursos en Superficie | produccion/recoleccion, mundo/generacion-del-mapa, produccion/recursos-y-materiales | incluido | recolección (borrador 2026-11-27): plantas, tala y frutos (D23, D29, D33, D35); caza y pesca, aplazadas a fauna (D29); el subsuelo, a `produccion/mineria`; C-6; sin carbón mineral (D35); generación: incluido (reglas 3, 5 y 6); recursos-y-materiales: incluido (piedra, madera, leña y tierra con su sustrato: grava, arena y arcilla son `tierra`, regla 12; resto en el inventario, 2026-11-26) |
| world-generation.md | ### Canteras de piedra | produccion/mineria, mundo/generacion-del-mapa | pendiente | generación: incluido como afloramientos (reglas 3 y 6); cómo se agota, para minería (borrador 2026-11-27; decisión del usuario: no es de recolección ni de terraformación) |
| world-generation.md | ### Depósitos de arcilla | produccion/mineria, mundo/generacion-del-mapa | pendiente | generación: incluido como sustrato de los meandros (regla 5); su extracción, para minería (borrador 2026-11-27) |
| world-generation.md | ### Depósitos metálicos | produccion/recoleccion, mundo/generacion-del-mapa | pendiente | D21; generación: aplazado, fuera del MVP (regla 11) |
| world-generation.md | ### Ruinas del mundo antiguo | progresion/ruinas, mundo/generacion-del-mapa | pendiente | D20; generación: aplazado, fuera del MVP (regla 11) |
| zone-system.md | # Sistema de Zonas, Subzonas y Flujos de Producción | produccion/zonas | incluido | zonas (borrador 2026-11-27): contenedor e índice; la función sale del contenido |
| zone-system.md | ## Concepto Central | produccion/zonas | incluido | zonas (borrador 2026-11-27) |
| zone-system.md | ## Jerarquía: Zona → Subzona / Edificio | produccion/zonas, construccion/edificios | pendiente | zonas: incluido (borrador 2026-11-27); el edificio en sí, para edificios |
| zone-system.md | ### Zona | produccion/zonas | incluido | zonas (borrador 2026-11-27) |
| zone-system.md | ### Subzona | produccion/zonas | incluido | zonas (borrador 2026-11-27) |
| zone-system.md | ### Edificio | construccion/edificios, produccion/zonas | incluido | zonas: su papel dentro de la zona (borrador 2026-11-27); edificios (borrador 2026-11-27): estructura cerrada, huella rectangular, etapas |
| zone-system.md | ## Capacidad de Trabajadores | produccion/zonas, construccion/edificios | incluido | zonas: F1 = floor(m²/4), solo edificios terminados (borrador 2026-11-27); edificios (borrador 2026-11-27): tamaño mínimo 4×4 m y `m2_por_plaza` por tipo |
| zone-system.md | ### Fórmula base | produccion/zonas | incluido | zonas (borrador 2026-11-27): F1 |
| zone-system.md | ## Cómo Abre el Jugador el Editor de Zona | produccion/zonas, interfaz/herramientas-de-trazado | pendiente | M-2; zonas: requisitos de interfaz incluidos (borrador 2026-11-27); la extensión de trazado, pendiente |
| zone-system.md | ## Funcionalidad Emergente | produccion/zonas | incluido | zonas (borrador 2026-11-27): suma de capacidades y procesos operativos; sin sugerencias de qué añadir (sin predicciones) |
| zone-system.md | ### Ejemplo completo: Zona maderera | produccion/zonas | incluido | zonas (borrador 2026-11-27) |
| zone-system.md | ## Flujos de Producción y Subproductos | produccion/procesos-y-subproductos | pendiente | |
| zone-system.md | ### Principio | produccion/procesos-y-subproductos | pendiente | |
| zone-system.md | ### Subproductos y su valor | produccion/procesos-y-subproductos, produccion/recursos-y-materiales | pendiente | C-6; residuos no recogidos se acumulan in situ (D33); recursos-y-materiales: incluido (inventario sin definir; los definirá el subsistema que lo produzca, 2026-11-26); montón suelto de residuos (regla 9) |
| zone-system.md | ### Captura de subproductos | produccion/procesos-y-subproductos | pendiente | |
| zone-system.md | ### Ejemplo de red: del serrín al compost | produccion/procesos-y-subproductos, mundo/suelo | pendiente | suelo: la aplicación del compost al campo, incluida (regla 8; borrador 2026-11-27); el resto de la red, para procesos |
| zone-system.md | ## Escala Física de las Subzonas | produccion/zonas | incluido | zonas (borrador 2026-11-27); superficie mínima de pila_exterior, pregunta 9 |
| zone-system.md | ## Capacidad y Eficiencia | produccion/zonas, colonos/trabajo | incluido | C13: zonas (F1, F2) y trabajo (borrador 2026-11-27, eficiencia unificada) |
| zone-system.md | ## Flujos de Producción a Diseñar | produccion/procesos-y-subproductos | pendiente | |
| zone-system.md | ### Madera | produccion/recoleccion, produccion/procesos-y-subproductos | pendiente | recolección: incluido (borrador 2026-11-27, `talar`); el procesado, para procesos |
| zone-system.md | ### Piedra y minerales | produccion/mineria, produccion/procesos-y-subproductos | pendiente | la extracción, para minería (borrador 2026-11-27; antes en recolección); el procesado, para procesos |
| zone-system.md | ### Agricultura | agricultura/cultivos | pendiente | |
| zone-system.md | ### Ganadería | agricultura/ganaderia | pendiente | |
| zone-system.md | ### Ciclos ecológicos | produccion/procesos-y-subproductos, mundo/suelo | pendiente | suelo: define el efecto en el suelo de compost y humus (borrador 2026-11-27); su producción como recursos, para procesos |
| zone-system.md | ## Asignación de Trabajadores | colonos/trabajo | incluido | trabajo (borrador 2026-11-27): asignación automática por encaje |
| zone-system.md | ### Priorización por atributos | colonos/trabajo | incluido | trabajo (borrador 2026-11-27): idoneidad y prioridad |
| zone-system.md | ### Proceso de asignación automática | colonos/trabajo | incluido | trabajo (borrador 2026-11-27): cobertura voraz por parejas (F4) |
| zone-system.md | ## Distribución Interna de Trabajadores | colonos/trabajo | incluido | trabajo (borrador 2026-11-27): reparto entre procesos |
| zone-system.md | ### Ajuste manual (opcional) | colonos/trabajo | pendiente | |
| zone-system.md | ## Almacenamiento: Local y Global | logistica/almacenamiento | incluido | almacenamiento (borrador 2026-11-27): regla 4, misma mecánica y distinta prioridad por defecto; contrato con zonas confirmado por produccion/zonas (2026-11-27). «Sin almacén de serrín, el serrín se pierde»: descartado por el pilar 3 (queda como montón suelto, recursos regla 9) |
| zone-system.md | ### Almacenamiento local (dentro de la zona) | logistica/almacenamiento | incluido | almacenamiento: nace en él lo que produce su zona; prioridad por defecto baja (pregunta 5) |
| zone-system.md | ### Almacenamiento global (almacenes centrales de la colonia) | logistica/almacenamiento | incluido | almacenamiento: prioridad por defecto normal (pregunta 5) |
| zone-system.md | ### Flujo típico | logistica/almacenamiento, logistica/transporte | pendiente | almacenamiento: la regla de flujo (de menos prioridad a más; el exceso a cualquiera) incluida; quién, cuándo y por dónde, pendiente para transporte (frontera propuesta) |
| zone-system.md | ## Transportistas | logistica/transporte | pendiente | |
| zone-system.md | ### Responsabilidades | logistica/transporte | pendiente | |
| zone-system.md | ### Sin transportistas, el flujo se rompe | logistica/transporte | pendiente | |
| zone-system.md | ## Prioridades de Producción | produccion/procesos-y-subproductos | pendiente | |
| zone-system.md | ### 1. Prioridad por proceso | produccion/procesos-y-subproductos | pendiente | |
| zone-system.md | ### 2. Límites de stock | logistica/almacenamiento | incluido | almacenamiento (borrador 2026-11-27): un solo mecanismo, el límite por recurso (0 = filtro; regla 5) |
| lore.md | # THE GRASS | contexto | contexto | |
| lore.md | ## Biblia del universo y fundamentos de diseño | contexto | contexto | |
| lore.md | # 1. Concepto general | contexto | contexto | |
| lore.md | ## 1.1. Premisa | contexto | contexto | resumido en la descripción §1 |
| lore.md | ## 1.2. Identidad del juego | contexto | contexto | |
| lore.md | ## 1.3. Principios canónicos | contexto | contexto | resumido en la descripción §1 |
| lore.md | # 2. Historia del mundo | contexto | contexto | |
| lore.md | ## 2.1. La Era de la Abundancia | contexto | contexto | |
| lore.md | ## 2.2. La Gran Alteración | contexto | contexto | |
| lore.md | ## 2.3. La Fragmentación | contexto | contexto | |
| lore.md | ## 2.4. La Era de los Refugios | contexto | contexto | |
| lore.md | ## 2.5. La Larga Ausencia | contexto | contexto | |
| lore.md | # 3. El mundo actual | contexto | contexto | |
| lore.md | ## 3.1. Estado general del planeta | contexto | contexto | |
| lore.md | ## 3.2. Las ruinas de la antigua civilización | contexto | contexto | orienta progresion/ruinas |
| lore.md | ## 3.3. Presencia humana | contexto | contexto | otros grupos aplazados (D25) |
| lore.md | # 4. Los protagonistas | contexto | contexto | |
| lore.md | ## 4.1. Origen | contexto | contexto | |
| lore.md | ## 4.2. Conocimientos heredados | progresion/tecnologias | pendiente | conocer ≠ fabricar (D21) |
| lore.md | ## 4.3. Motivación | contexto | contexto | |
| lore.md | # 5. El territorio inicial: el Valle de las Aguas Dormidas | contexto | contexto | |
| lore.md | ## 5.1. Descripción | contexto | contexto | |
| lore.md | ## 5.2. Características iniciales | mundo/generacion-del-mapa, agua/hidrologia, ecologia/vegetacion | incluido | estado inicial (D10, D37); generación: incluido (reglas 4, 5 y 8), formaciones minerales aplazadas (regla 11); hidrología: incluido (acuífero, escorrentía, caudal limitado, zonas de infiltración); vegetación: incluido (plantas de arranque: condición de colocación F4 y edades de colocación adulto; borrador 2026-11-27) |
| lore.md | ## 5.3. Identidad ambiental | contexto | contexto | |
| lore.md | # 6. La regeneración ecológica | contexto | contexto | |
| lore.md | ## 6.1. Principio fundamental | contexto | contexto | pilar 1 |
| lore.md | ## 6.2. Procesos fundamentales | ecologia/estado-ecologico, ecologia/vegetacion, mundo/suelo, agua/hidrologia, mundo/clima | pendiente | C-8; hidrología: incluido (procesos del agua); clima: incluido (reglas 3 a 14, 2026-11-26); suelo (borrador 2026-11-27): composición (sustrato), materia orgánica, fertilidad, humedad y retención incluidas, erosión y compactación aplazadas (regla 12), actividad biológica aplazada; vegetación (borrador 2026-11-27): germinación, crecimiento, competencia, mortalidad, dispersión, consumo de agua y biomasa incluidos; estado-ecologico, pendiente |
| lore.md | ## 6.3. Sucesión ecológica | ecologia/vegetacion | incluido | vegetación (borrador 2026-11-27): la sucesión emerge de las condiciones por especie, sin etapas como entidades (D38) |
| lore.md | ## 6.4. Relaciones ecológicas | ecologia/fauna, ecologia/vegetacion | pendiente | vegetación (borrador 2026-11-27): competencia por luz y agua, preparación del sitio y relación con suelo y agua, incluidas; polinización y fauna, pendientes para fauna |
| lore.md | ## 6.5. Intervención humana | ecologia/reforestacion | pendiente | M-3: «introducir microorganismos» solo como prácticas sin biotecnología (compost, estiércol, inóculo de suelo sano); nada de cultivos de laboratorio (D6) |
| lore.md | # 7. Desarrollo tecnológico | contexto | contexto | |
| lore.md | ## 7.1. Filosofía | progresion/investigacion | pendiente | |
| lore.md | ## 7.2. Etapas tecnológicas | progresion/tecnologias | pendiente | etapas V y VI fuera (D6, D27) |
| lore.md | ## 7.3. Estética tecnológica | contexto | contexto | art-director |
| lore.md | # 8. Exploración y arqueología | aplazado (D22) | aplazado | |
| lore.md | ## 8.1. El mundo desconocido | aplazado (D22) | aplazado | |
| lore.md | ## 8.2. Descubrimientos tecnológicos | progresion/ruinas | pendiente | libros sí, tecnología funcional no (D20) |
| lore.md | ## 8.3. Instalaciones científicas | aplazado (D22) | aplazado | C-5: corregido (antes «descartado» sin decisión que lo respaldara); su contenido no puede dar tecnología funcional (D20) |
| lore.md | ## 8.4. Material biológico | progresion/ruinas | pendiente | C-5: solo semillas halladas en ruinas del mapa local (D20); la recuperación de especies extinguidas queda fuera (D6) y el resto se aplaza con la exploración (D22) |
| lore.md | # 9. Filosofía y conflicto | contexto | contexto | |
| lore.md | # 11. Dirección artística | contexto | contexto | art-director |
| lore.md | ## 11.1. Tono | contexto | contexto | |
| lore.md | ## 11.2. Paisaje | contexto | contexto | |
| lore.md | ## 11.3. Arquitectura | contexto | contexto | orienta construccion/edificios |
| lore.md | ## 11.4. Tecnología visual | contexto | contexto | |
| lore.md | # 12. Principios de diseño para los agentes de desarrollo | contexto | contexto | |
| lore.md | ## 12.1. Reglas generales | contexto | contexto | pilares.md |
| lore.md | ## 12.2. Sistemas prioritarios | contexto | contexto | orden para /map-systems |
| lore.md | ## 12.3. Criterios de aceptación del diseño ecológico | ecologia/estado-ecologico, ecologia/vegetacion, ecologia/fauna, ecologia/reforestacion, agua/hidrologia, mundo/suelo, mundo/clima | pendiente | C-8: se aplican a toda la simulación ambiental (lore 12.2, prioridad 1); hidrología: cumplidos; clima: cumplido (2026-11-26); suelo y vegetación: pendiente, se comprueban con el soak al implementar (CA-11 de suelo; calibración de la pregunta 20 de vegetación); el resto, pendiente |
| lore.md | ## 12.4. Restricciones narrativas | contexto | contexto | |
| lore.md | # 13. Resumen canónico | contexto | contexto | |
| lore.md | # 14. Declaración final de diseño | contexto | contexto | |

## Transversal (→ 20-arquitectura, para el technical-director)

Determinismo y semilla; rejilla del terreno compartida (R-01, R-04, R-06); render del terreno y de la vegetación (R-06, R-02); escala de cientos de colonos y pathfinding; formato del guardado; registro de contenido, IDs y esquemas de `data/`; mods (R-07); generación procedural común.

## Preguntas abiertas

- C14: cerrada por D38 (los biomas no son entidades; emergen de las condiciones de cada sitio). Aplicada en `mundo/generacion-del-mapa` y, desde el 2026-11-27, en `ecologia/vegetacion` (borrador).
- C13 y C15: fórmulas de eficiencia y cifras de carencias distintas entre borradores. Se unifican en `colonos/trabajo` y `colonos/nutricion`.
- D36: ¿quién elige el lugar del árbol del difunto (el jugador, la familia, una regla)? Se decide en `colonos/ciclo-de-vida`.
