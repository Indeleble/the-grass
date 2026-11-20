---
titulo: Síntesis de los borradores de visión
sistema: vision
estado: borrador
fecha: 2026-11-20
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/borradores/
  - docs/00-vision/lore.md
---

# Síntesis de los borradores de The Grass (creative-director, 2026-11-20)

> **Nota de conservación.** Copia literal del informe que creative-director escribió el 2026-11-20 en una carpeta temporal. Se guarda aquí como análisis, no como decisión. Es anterior a las respuestas del usuario: donde choque con `descripcion-del-juego.md` (decisiones D1 a D29), manda la descripción. Sigue siendo útil por la lista de contradicciones (§2), los catálogos (§3) y el destino de cada borrador (§6).

Fuente: `docs/00-vision/borradores/` (15 .md). El PDF de referencias visuales NO se pudo leer (falta poppler/pdftoppm).
Notación: (B: archivo) = lo dicen los borradores · (P) = propuesta del agente · [PREGUNTA] = sin decidir.

---

## 1. Síntesis

**Qué juego describen:** city/colony builder de simulación ecológica. Una comunidad de refugiados, 2.000 años después del colapso, repone agua, suelo, vegetación y biodiversidad en un valle semiárido porque su supervivencia depende de ello (B: Lore 1.1, 6.1).

- **Fantasía (P):** ser el artífice de un sistema vivo. Decides dónde va el agua y qué se planta; ves el resultado en el paisaje y en las generaciones que viven de él.
- **Bucle (B):** agua → humedad y salud del suelo → vegetación, cultivos y ganado → alimento y materiales (zonas + transportistas) → población sana que nace, aprende, hereda y muere → tecnología (práctica + investigación + libros) → más capacidad de transformar agua y suelo. Tensión: industria (carbón/vapor) contra ecología. Exploración aporta semillas, especies, libros y recursos.
- **Escala (B):** mapa local 1 celda = 1 m + mapa global hexagonal abstracto; 12 colonos de 16-45 años; esperanza de vida ~55; sucesión ecológica de 15-30 años. Juego de décadas y generaciones.
- **Tono (B: Lore 11, 7.3):** postapocalíptico, contemplativo, misterioso, esperanzador; más solarpunk que steampunk; sin enemigos ni armas como mecánica central.

**Pilares candidatos**

| # | Pilar | Apoyo | Prueba de diseño |
|---|---|---|---|
| 1 | El ecosistema es la infraestructura | Lore 6.1; ecology; water | Entre indicador global y efecto local, lo local |
| 2 | Condiciones, no órdenes | logistics; ecology; colonist-mood; agriculture | Entre "plantar bosque" y crear las condiciones, las condiciones |
| 3 | Nada desaparece: ciclos cerrados y consecuencias | zone-system; agriculture; Lore 12.1.8-9 | Entre proceso limpio y subproducto útil, el subproducto |
| 4 | Conocimiento recuperado, no regalado | tech-tree; Lore 7.1, 8.2 | Entre puntos y práctica+material+investigador+libro, lo segundo |
| 5 | Una comunidad de generaciones | colonist-attributes; medicine; ecology; colonist-mood | Entre colono intercambiable e individuo con trayectoria, el individuo |

Transversal: el estado se ve en el mundo. Anti-pilares: sin combate central; sin solución tecnológica que sustituya al ecosistema; sin indicadores ecológicos globales; sin microgestión; sin árbol lineal por edades; sin física de fluidos real.

---

## 2. Mapa de conceptos

### Sistemas y relaciones (resumen)
- **Mundo:** generación del mapa; biomas emergentes; terraformación; agua (manantial, gravedad, canales, diques, pozos, riego); clima y estaciones (sin documento); suelo 0-100; ecología (5 parámetros, estratos, sucesión, especies, viveros, compost, fauna, bosques funerarios, dicotomía carbón/vapor).
- **Producción:** zonas + subzonas + edificios procedurales (capacidad m²/4, subproductos, prioridades, stock); agricultura y ganadería en ciclo cerrado (nopal especial); cocina y nutrición (5 categorías, recetas, fermentación); herramientas (material × diseño, durabilidad).
- **Logística:** 3 escalas, 5 modos (a pie → ferrocarril), 4 tipos de camino.
- **Colonos:** 11 atributos, herencia, rasgos, habilidades, educación; ánimo (5 estados, decoración); medicina y demografía.
- **Progreso:** tecnología = práctica + investigador + libro; ~95 tecnologías en 11 dominios.
- **Exploración:** expediciones, ruinas, puestos avanzados, otros grupos, cartografía.

Relaciones clave: vegetación ↔ agua (bucle positivo); agua → suelo → bioma → especies; compost/ganado → suelo → rendimiento; biodiversidad → menos plagas, más polinización; dieta → ánimo, salud, atributos; carbón/vapor → humo → salud y deforestación; muerte → árbol → bosque funerario; práctica → investigación → tecnología → edificios/procesos/herramientas; exploración → semillas, libros, recursos.

### Contradicciones y huecos
| # | Hallazgo | Archivos |
|---|---|---|
| C1 | Escala del mundo: "prácticamente infinito" vs mapa local + global hexagonal vs 4-8 km (R-01); ecology pide decenas-cientos de km² | world-generation, exploration, ecology, R-01 |
| C2 | Estado inicial: mosaico de ecosistemas (Lore) vs "planeta muerto"/"erial salvo el manantial"; "Valle de las Aguas Dormidas" vs "oasis" | Lore, ecology, world-generation |
| C3 | Crecidas "no" vs inundaciones "sí" (R-04); contaminación del agua "no" vs letrinas que contaminan | water, medicine, R-04 |
| C4 | Ecología simple 0-100 vs red de especies (Lore) vs materia orgánica y pH (R-05) | ecology, Lore, R-05 |
| C5 | Radio de polinización 1-2 km vs ~50 m | agriculture, ecology |
| C6 | Puestos avanzados con interfaz de colonia en hexágonos abstractos sin mapa jugable | exploration |
| C7 | 10 vs 11 dominios; tecnologías de libro ocultas vs visibles bloqueadas; cuarentena; faltan energía, química, electricidad | tech-tree, tech-catalog, medicine, Lore |
| C8 | IDs numéricos y colisión MD-06/MD-07; CLAUDE.md exige IDs de texto | medicine, tech-catalog, water, exploration |
| C9 | Referencias rotas: "migrado a Unreal", documentos inexistentes, ritual del árbol sin definir, Lore §10 vacío | varios |
| C10 | Sin enemigos (Lore) vs fauna hostil y grupos agresivos | Lore, exploration, agriculture |
| C11 | Ruinas anecdóticas sin tecnología funcional vs hospitales, herramientas tier 5+ | Lore, exploration, tools |
| C12 | Conocen metalurgia (Lore) vs fundición bloqueada; regla "conceptual ≠ industrial" sin escribir | Lore, tech-catalog, tools |
| C13 | Tres fórmulas distintas de eficiencia | zone-system, colonist-attributes, agriculture |
| C14 | Biomas emergentes vs asignados en generación; listas distintas | world-generation, ecology |
| C15 | Cifras de carencias y penalización de monocultivo distintas | cooking, medicine, agriculture, ecology |
| C16 | Sin duración de día/año ni velocidades; viento citado sin sistema | varios |
| C17 | Nopal: interés especial pero sin catálogo; especie americana entre mediterráneas | agriculture |

### Fusiones propuestas (P)
S1 viajes por el mapa global (expediciones + caravanas + puestos) · S2 catálogo único de procesos/recetas · S3 catálogo único de especies vegetales con etiquetas · S4 una especificación de eficiencia de puesto · S5 red única de almacenes y transporte · S6 herramienta única de infraestructura lineal · S7 unificar afinidad y nutrición; diferir techo genético, rasgos adquiridos, 38 especializaciones y educación completa.

### Sistemas que faltan (P)
M1 IA de colonos y rutina · M2 tiempo y calendario · M3 clima y fenómenos · M4 construcción · M5 energía · M6 vivienda y confort · M7 recursos naturales y recolección · M8 eventos y alertas · M9 información e interfaz · M10 muerte y ritual del árbol · M11 objetivo y fin de partida · M12 transversales técnicos (→ 20-arquitectura) · M13 menores: fuego, comercio, diplomacia.

---

## 3. Catálogos de contenido

| Catálogo | Madurez | Relaciones |
|---|---|---|
| Especies vegetales | Alta (falta nopal y datos de árboles) | produce → recurso; vive en → bioma; trata → afección |
| Animales | Alta domésticos; Baja silvestres | produce → recurso; consume → forraje |
| Recursos / ítems | Baja (materials.md no existe) | entrada/salida de procesos; carga |
| Materiales y calidad | Media herramientas; Baja construcción | herramientas, edificios |
| Procesos / recetas | Media (cocina completa) | consume recursos; requiere edificio y herramienta |
| Edificios, subzonas, activos | Media subzonas; Baja edificios | desbloqueado por tecnología; aloja procesos |
| Infraestructura lineal y agua | Media-Alta | tecnología; materiales y trabajo |
| Herramientas y equipamiento animal | Alta | usada por puestos; fabricada en procesos |
| Tecnologías | Media (provisional; "desbloquea" en texto libre) | desbloquea edificios, procesos, herramientas, especies |
| Libros y hallazgos | Baja | libro → tecnología; ruina → contiene |
| Afecciones y remedios | Media-Alta | remedio → planta + preparación |
| Atributos, habilidades, rasgos, afinidades | Alta | puesto → atributo |
| Puestos de trabajo | Media (hay que crearlo) | une procesos, atributos, herramientas |
| Necesidades, ánimo, decoración, eventos sociales | Alta | ánimo → rendimiento |
| Biomas, suelo y enmiendas | Media | bioma → especies; enmienda ← compost |
| Estaciones, clima, eventos de expedición | Baja | cultivos, ánimo, agua |
| Grupos humanos y puntos de interés | Baja | expediciones |

Riesgo principal: "desbloquea", "requiere" y "usos" están en texto libre. Hay que pasarlos a referencias por ID de texto estable.

---

## 4. Lore

- **Va a la descripción (resumido):** premisa (§1.1), identidad (§1.2), los 10 principios en corto (§1.3), valle inicial (§5), filosofía (§9), tono (§14), restricciones de §12.4 como "fuera de alcance".
- **Queda aparte:** historia (§2), presencia humana (§3.3), protagonistas (§4) como biblia narrativa; dirección artística (§11) para art-director; §12.1 y §12.4 a pilares.md y glosario.
- §12.2 sirve de prioridad para /map-systems: ambiente → ecología → supervivencia → economía → construcción y tecnología → exploración.

---

## 5. Propuesta de descripción

Omitida en esta copia: su versión revisada es la base de `docs/00-vision/descripcion-del-juego.md`.

---

## 6. Plan de gestión de los borradores

| Archivo | Destino propuesto |
|---|---|
| The_Grass_Lore.md | Absorber lo indicado en §4; el resto como biblia aparte; §11 → art-director; §12.1 y §12.4 → pilares.md |
| The_Grass_Referencias_Visuales.pdf | A docs/90-referencias/ para art-director. Sin leer todavía |
| world-generation.md | Entrada de mundo/generacion-del-mapa, biomas, terraformacion. Spike R-01 con R-04. Resolver C1, C2, C14 |
| water.md | Entrada de mundo/agua (el más maduro). Spike R-04. Resolver C3 |
| ecology.md | Entrada de mundo/ecologia, mundo/suelo (R-05), agricultura/reforestacion. Spike R-02. Resolver C4, C5 |
| agriculture.md | Entrada de agricultura/cultivos y ganaderia. Catálogos: especies, animales, enmiendas |
| zone-system.md | Entrada de produccion/zonas-y-subzonas y almacenamiento. Quitar "Unreal". Flujos → catálogo de procesos |
| logistics.md | Entrada de logistica/transporte y construccion/infraestructura-lineal (S5, S6) |
| tools.md | Entrada de produccion/herramientas. Catálogo de herramientas |
| cooking.md | Entrada de colonos/nutricion y produccion/cocina. Catálogo de recetas |
| colonist-attributes.md | Entrada de colonos/atributos-y-habilidades, educacion, ciclo-de-vida |
| colonist-mood.md | Entrada de colonos/animo (S7) |
| medicine.md | Entrada de colonos/salud y demografia. Catálogo de afecciones. Resolver C3, C8, C15 |
| tech-tree.md | Entrada de progresion/investigacion. Resolver C7 |
| tech-catalog.md | Catálogo futuro de data/ tras reordenar IDs y dominios |
| exploration.md | Entrada de exploracion/* (S1). Resolver C6, C10, C11 |

---

## 7. Preguntas

Las 15 preguntas de este informe están respondidas: ver las decisiones D1 a D29 en `docs/00-vision/descripcion-del-juego.md`. Solo sigue abierta la duración del año y las velocidades, que se decidirán con un prototipo.
