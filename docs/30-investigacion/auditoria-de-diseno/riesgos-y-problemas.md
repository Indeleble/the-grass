---
titulo: Riesgos y problemas de diseño (auditoría de diseño, sesión A)
sistema: investigacion
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/analisis-del-juego-actual.md
  - docs/30-investigacion/auditoria-de-diseno/auditoria-de-jugabilidad.md
  - docs/30-investigacion/auditoria-de-diseno/interacciones-entre-sistemas.md
  - docs/30-investigacion/auditoria-de-diseno/ecologia-en-el-proyecto.md
  - docs/10-sistemas/revision-cruzada-2026-11-30.md
---

# Riesgos y problemas de diseño

Fase 7 del [encargo](encargo.md): problemas que conviene ver antes de que salgan caros. Cada riesgo lleva la evidencia del proyecto, por qué importa, la señal temprana que lo confirmaría y, si procede, una dirección de mitigación marcada [PROPOSAL]. Ninguna propuesta es una decisión: la dirección la fija el usuario tras la sesión C.

Gravedad: **Alta** (condiciona la identidad o la viabilidad del juego), **Media** (calidad de la experiencia), **Baja** (pulido o deuda conocida).

## 1. Resumen

| Id | Riesgo | Gravedad | Categoría del encargo |
|---|---|---|---|
| R1 | El bucle jugable no se ha probado y el esfuerzo va a herramientas | Alta | Riesgo de rehacer; falta de objetivos |
| R2 | Ningún prototipo pregunta si es divertido | Alta | Validación |
| R3 | El arco de 50 horas no tiene diseño | Alta | Progresión bloqueada; falta de objetivos |
| R4 | Estrategias dominantes y recursos sobrantes ya detectados | Alta | Estrategias dominantes; recursos sin uso |
| R5 | La degradación no se propaga fuera del sitio | Alta | Pilar 1 |
| R6 | Techo de la sucesión: las especies que hay que merecer no llegan | Media | Sistemas que dependen de inexistentes |
| R7 | Colonos en movimiento a escala sin solución técnica | Alta | Escalabilidad; arquitectura que limita el diseño |
| R8 | Coste de la simulación frente al ritmo de 50x | Media | Simulaciones costosas |
| R9 | Microgestión del arranque (D41) sin organizador diseñado | Media | Micromanagement |
| R10 | Dependencias diferidas que obligarán a reabrir lo aprobado | Media | Dependencias circulares; rehacer |
| R11 | Contradicciones entre encargo, lore y visión | Baja | Lore y mecánicas |
| R12 | Sin avisos de predicción y sin señales construidas: dificultad injusta | Media | Dificultad |
| R13 | Coste del proceso frente al avance del juego | Media | Rehacer |
| R14 | El cambio del valle quizá no se lea a la distancia de juego | Media | Legibilidad |
| R15 | Documentos aprobados que se contradicen por parches | Baja | Contradicciones |

## 2. Riesgos

### R1. El bucle jugable no se ha probado y el esfuerzo va a herramientas (Alta)
- **Evidencia [FACT].** 789 fichas de historia; 125 de herramientas de trazado, 81 de terraformación, 67 de hidrología, 65 de render y 50 de caminos; 0 de vegetación, suelo, clima, cultivos, zonas, trabajo o edificios (`production/stories/`; [análisis](analisis-del-juego-actual.md) §4.3). El jugador hoy solo traza caminos que nadie usa (§4.1).
- **Por qué importa [ANALYSIS].** El encargo lo dice: «no confundas tener muchos sistemas implementados con tener un juego divertido». Cada herramienta pulida antes de saber qué hace el jugador con ella puede tener que rehacerse: el imán, las curvas y las guías de caminos (fichas 042-081) se diseñaron para un jugador que todavía no existe, y los caminos no tienen valor de juego hasta que haya colonos que anden.
- **Señal temprana.** Si el primer bucle jugable cambia lo que se pide a los caminos (por ejemplo, que basten senderos que aparecen con el uso), parte del trabajo de trazado se pierde.
- **[PROPOSAL]** Un prototipo desechable del bucle «agua → verde → comida → colonia» (`/prototype`, fuera de `src/`), con colonos agregados o abstractos, sin render final, que responda: ¿llevar agua y ver crecer el valle es una decisión que apetece repetir?, ¿cuánto dura el interés sin tecnología? Y, mientras, congelar el pulido de herramientas a lo que pida ese prototipo.

### R2. Ningún prototipo pregunta si es divertido (Alta)
- **Evidencia [PROJECT].** Los cinco prototipos de diseño (`prototypes/indice.md`) prueban la duración del día, la pausa automática, la geometría de uniones, la alineación del trazado y la observación de un colono. Los 33 spikes son técnicos.
- **Por qué importa [ANALYSIS].** La arquitectura (rejilla, agua en GPU, rutas, determinismo) se ha derivado de especificaciones cuyo atractivo no se ha medido. Si el bucle central cambia, cambia lo que la arquitectura debe sostener.
- **[PROPOSAL]** Igual que R1. Las preguntas falsables podrían ser: tiempo hasta la primera decisión que el jugador recuerda; número de decisiones distintas en la primera hora; si el jugador entiende por qué murió una planta sin la ficha.

### R3. El arco de 50 horas no tiene diseño (Alta)
- **Evidencia [PROJECT].** Sin especificación: investigación, tecnologías, ruinas, energía (tres subsistemas), estado ecológico, reforestación, fauna, ganadería, ánimo, nutrición, cocina, herramientas (`mapa-de-sistemas.md`, filas 25 a 40). D4: sin hitos ni victoria.
- **Por qué importa [ANALYSIS].** Con D4 y sin progresión, el juego no tiene metas tras asegurar la comida ([jugabilidad](auditoria-de-jugabilidad.md) §3.4-3.6). La tensión industria-ecología, la más prometedora de la visión, vive entera en `energia/vapor-y-carbon` (Alpha).
- **Señal temprana.** En un prototipo, el jugador para cuando la comida está asegurada.
- **[PROPOSAL]** Diseñar el arco antes que el detalle: un documento corto de progresión global (qué se abre, por qué el jugador lo quiere, cómo encaja con D4) antes de especificar nuevos subsistemas de producción.

### R4. Estrategias dominantes y recursos sobrantes ya detectados (Alta)
- **Evidencia [PROJECT].** `revision-cruzada-2026-11-30.md`: el nopal domina la comida (D-A1: 7.613 m² y 275 h/año frente a 73.050 m² de mijo); la comida no se estropea y comer es su único sumidero (D-A2, E-A6); la madera sobra (E-A4: ~74 m³ frente a 0,96 m³ por edificio); la mano de obra sobra (E-A5); 588 kg de cada m³ de leña quemada desaparecen (E-A8); la leña del año 2 sin calcular (E-A3). El usuario aceptó medirlo «con el soak» (decisiones del 2026-11-30).
- **Por qué importa [ANALYSIS].** El soak necesita código que no existe ni tiene épica. Mientras, las especificaciones siguen aprobadas con los desequilibrios, y quien construya sobre ellas construirá un primer año sin tensión.
- **[PROPOSAL]** Resolverlos en el prototipo de R1 o con una hoja de cálculo del primer año (sin código), antes de crear las épicas de cultivos y recolección.

### R5. La degradación no se propaga fuera del sitio (Alta)
- **Evidencia [PROJECT].** La degradación en el sitio existe y se ve: la tala repetida o secar la orilla agotan las cepas y el soto queda en tocones (`ecologia/vegetacion/especificacion.md:58`, regla 14 en `:103`); retirar una planta con la obra la quita con su raíz (`:126`); y como no llegan semillas de fuera (`:109`), extinguir una especie del valle es irreversible. Lo que falta es la degradación **fuera del sitio**: sin erosión ni sedimento (`mundo/suelo:96`, aplazados sin fase y no descartados), sin fuego, sin pastoreo, sin industria; el ejemplo del propio pilar 1 («talar la ladera … aumenta la erosión justo debajo») queda sin soporte, como reconoce suelo ([ecología](ecologia-en-el-proyecto.md) §2, §4).
- **Por qué importa [ANALYSIS].** El pilar 1 necesita que las malas decisiones dejen huella también donde no se ha actuado; si talar arriba no daña lo de abajo, el valle se cuida sitio a sitio y no como sistema. El encargo pide un equilibrio entre explotación, conservación y regeneración: sin degradación no hay equilibrio que buscar.
- **[PROPOSAL]** Evaluar en la sesión C una degradación mínima y visible (la opción (b) que suelo ya describió: lavado de materia orgánica del suelo desnudo en pendiente, sin transporte de sedimento) y si basta para el pilar 1.

### R6. Techo de la sucesión (Media)
- **Evidencia [PROJECT].** Las especies húmedas y de bosque seco están en el catálogo sin semillas en el valle; solo llegarían con reforestación o exploración, sin especificación y aplazada (D22) (vegetación, reglas 2 y 16).
- **Por qué importa [ANALYSIS].** «El ecosistema tiene que merecerlas» (D24) es una de las metas propias más claras que podría tener el jugador, y no se puede cumplir.
- **[PROPOSAL]** Decidir en qué fase llegan semillas nuevas (vivero, recolección de semillas, aves que las traen con la cobertura) antes de cerrar el MVP jugable.

### R7. Colonos en movimiento a escala sin solución técnica (Alta)
- **Evidencia [PROJECT].** SP-6c fue negativo para una pieza concreta, el campo local de la casa con 350-400 casas: p99 de rutas de 60-67 ms con 4 hilos (42 con 16, 150 con 1) frente a 3 ms, un factor de 14 a 50, y memoria a 8 km un 23-29 % por encima (`docs/30-investigacion/spike-rutas-c.md:163,166`). SP-6d, posterior, es **parcial**: elegir el ocio cerca del colono cabe (≤ 7,7 ms en su ventana), pero la jornada entera sigue sin cumplir el criterio 4 de ADR-0014 (p99 normal de 37-40 ms con 4 hilos) por picos que no son de ocio (`spike-rutas-d.md:8,161`). La asignación con coste de camino ya tiene ADR aprobado (ADR-0028). Las rutas quedan limitadas a 4 km hasta medirlas (`rendimiento.md:67`). La épica `rutas-y-transporte-de-colonos` está aplazada con 0 historias.
- **Por qué importa [ANALYSIS].** D2 (cientos de colonos individuales) es parte del pilar 5, y el MVP necesita 500 vivos (`rendimiento.md`). Necesidades, trabajo, obras, recolección y cultivos dependen de que se muevan. Si la solución técnica exige reducir colonos o agregarlos, cambia el diseño de población.
- **[PROPOSAL]** Llevar la pregunta al prototipo de R1: ¿qué aporta al juego el colono individual que anda, frente a un colono con desplazamiento estimado? Si la respuesta es «poco salvo verlos», se puede simplificar la ruta sin tocar el pilar 5.

### R8. Coste de la simulación frente al ritmo de 50x (Media)
- **Evidencia [PROJECT].** Una tormenta baja la velocidad a 0,3x-1,2x (S-7); agua y humedad caben en estiaje (≤ 5,6 ms por fotograma); cierre del día en 50 ms; vegetación, suelo, clima y cultivos sin medir (`rendimiento.md`, «Presupuestos medidos»).
- **Por qué importa [ANALYSIS].** El ritmo de 50 horas depende de 50x (un año en 12 minutos). Si la lluvia o 10⁶ plantas lo frenan, la sucesión, que es el progreso del juego, se hace lenta justo cuando más cambia el valle.
- **Señal temprana.** El primer soak con lluvia y vegetación no alcanza 50x sostenido.
- **[PROPOSAL]** Medir pronto un año con lluvia y una vegetación sintética de 10⁶ plantas en el paso diario.

### R9. Microgestión del arranque sin organizador diseñado (Media)
- **Evidencia [PROJECT].** D41: el jugador asigna a mano hasta tener una oficina con organizador; el organizador son las reglas 36-43 de `colonos/trabajo` (cambio admin del 2026-12-17). La revisión cruzada contó unos siete sistemas activos el primer año (D-A5).
- **Por qué importa [ANALYSIS].** El anti-pilar es «sin microgestión que crezca con la colonia»; si el organizador llega tarde o cuesta mucho, el primer tramo de partida (el que decide si un jugador sigue) es el más pesado.
- **[PROPOSAL]** Medir en el prototipo de R1 el número de acciones de asignación por hora de juego antes y después del organizador.

### R10. Dependencias diferidas que obligarán a reabrir lo aprobado (Media)
- **Evidencia [PROJECT].** Tecnologías se diseña al final y «cada subsistema declara qué contenido requiere qué tecnología» (`mapa-de-sistemas.md`, ciclo 6); la materia orgánica en la hidráulica, aplazada con propagación a hidrología (suelo, regla 11); cultivos deja propuestas a especificaciones aprobadas (cultivos, «Propuestas a especificaciones aprobadas»).
- **Por qué importa [ANALYSIS].** Cada una exige `/propagate-design-change` sobre documentos aprobados, y algunas sobre código ya hecho (hidrología). El coste crece con cada épica construida antes.
- **[PROPOSAL]** Listar los contratos que la progresión y la ecología tardía necesitan de los sistemas ya construidos (agua, terraformación, caminos) y dejarlos abiertos ahora, mientras es barato.

### R11. Contradicciones entre encargo, lore y visión (Baja)
- **Evidencia [PROJECT].** Exploración como pilar 6 (`encargo.md:57-64`) frente a D22; steampunk (`encargo.md:53`) frente al anti-pilar solarpunk; «sin vehículos» (`encargo.md:55`) frente a carros y ferrocarril de vapor ([análisis](analisis-del-juego-actual.md) §6.3). El lore pide intervenciones sin especificación (erosión, humedales, microorganismos, corredores, §6.2 D2).
- **[PROPOSAL]** Que el usuario fije cuál manda antes de la sesión C.

### R12. Sin avisos de predicción y sin señales construidas (Media)
- **Evidencia [PROJECT].** Se avisa del estado, nunca de lo que podría pasar (`pilares.md`, principio transversal); las crecidas y los años secos no se anuncian (`mundo/clima`, Fantasía). La ficha del sitio, las capas de información y los avisos están retrasados tras el hito (`production/estado.md`).
- **Por qué importa [ANALYSIS].** La regla es coherente con el tono, pero solo es justa si el mundo enseña señales previas legibles (nivel del río, marcas de crecida, color del campo). El encargo pide dificultades anticipables; hoy no hay ninguna señal construida.
- **[PROPOSAL]** Listar, por amenaza (hambre, frío, crecida, sequía, helada), qué señal del mundo la anticipa y quién la dibuja.

### R13. Coste del proceso frente al avance del juego (Media)
- **Evidencia [FACT].** Unas 140.000 líneas de documentación y 155.000 de tests para 93.000 de código; 43 fichas partidas; revisión independiente por rama; índices que se quedan atrás (`production/estado.md` sin actualizar desde el 2026-12-16; índice de épicas que suma 582 frente a 789).
- **Por qué importa [ANALYSIS].** No es un problema de diseño en sí, pero decide cuántos bucles de diseño se pueden probar al año. Un proceso pensado para código de producción encarece los prototipos que más faltan.
- **[PROPOSAL]** Un carril ligero para prototipos de diseño (ya previsto en CLAUDE.md: «se descartan y no pasan a `src/`»), sin TDD ni revisión independiente, para validar R1 a R4.

### R14. El cambio del valle quizá no se lea a la distancia de juego (Media)
- **Evidencia [PROJECT].** Mapa de 4 km con celdas de 2 m; las capturas de render más recientes muestran un valle pardo sin plantas ni agua; el usuario aparcó el relieve porque el valle «parece plano» hasta tener color por sustrato y texturas (memoria `project_relieve_aparcado`; `production/informes/rendimiento/diagnostico-relieve-2026-12-19.md`). Instancias de plantas y superficie del agua sin construir.
- **Por qué importa [ANALYSIS].** La recompensa del juego es ver el valle cambiar. [HYPOTHESIS] A la distancia habitual de cámara, una herbácea que verdea en celdas de 2 m y matas dispersas pueden no leerse.
- **[PROPOSAL]** Una captura de prueba con vegetación sintética en tres estados (erial, primer verde, soto) antes de la épica de render de instancias.

### R15. Documentos aprobados que se contradicen por parches (Baja)
- **Evidencia [PROJECT].** `colonos/trabajo` dice automático en A-F y manual en G, que «manda sobre cualquier otra parte» (líneas 24, 27, 87); `pilares.md` mantiene una nota del 2026-11-27 contraria a D41 (línea 278); vegetación nombra «mundo/suelo (borrador)» en su tabla de dependencias (línea 520).
- **Por qué importa [ANALYSIS].** Quien implemente leyendo una sección suelta construirá lo contrario de lo decidido.
- **[PROPOSAL]** Reescribir las secciones afectadas cuando se cree la épica de trabajo (lo hace la principal en modo admin).

## 3. Lista de comprobación del encargo

| Busca el encargo | Encontrado | Dónde |
|---|---|---|
| Sistemas demasiado complejos para lo que aportan | Sí, probable: la herramienta de trazado (curvas, imán, guías) para caminos sin uso; la eficiencia por hora del colono, invisible al jugador | R1; [jugabilidad](auditoria-de-jugabilidad.md) §7 |
| Sistemas que dependen de otros inexistentes | Sí: casi todo el MVP depende del transporte de colonos; la sucesión, de la reforestación | R6, R7 |
| Bucles económicos rotos | Sí: comida sin sumidero ni deterioro | R4 |
| Recursos sin suficientes usos | Sí: madera; ceniza y compost con un solo uso | R4 |
| Producciones sin demanda | Sí: madera; masa de la quema que desaparece (E-A8) | R4 |
| Dependencias circulares | Resueltas en datos (orden de fases); abiertas en diseño: tecnologías ↔ todo | R10 |
| Estrategias dominantes | Sí: nopal; acopiar. [HYPOTHESIS] Llevar agua como dominante para restaurar, sin medir | R4; [ecología](ecologia-en-el-proyecto.md) §3.3 |
| Progresión bloqueada | Sí: no existe progresión | R3 |
| Falta de objetivos | Sí, tras el primer año | R3 |
| Automatización prematura | No; el riesgo es el contrario (tardía) | R9 |
| Micromanagement excesivo | Posible al principio | R9 |
| Problemas de escalabilidad | Sí: rutas | R7 |
| Simulaciones demasiado costosas | Posible: tormentas, vegetación sin medir | R8 |
| Contradicciones lore-mecánicas | Pocas y menores | R11 |
| Arquitectura que limita el diseño | Hidráulica fija por sustrato; rutas limitadas a 4 km; celda única de 2 m (sin erosión fina) | R7, R10 |
| Funcionalidades que podrían rehacerse | Sí: herramientas de caminos; ficha y capas antes de saber qué necesita leer el jugador | R1 |

## 4. Orden sugerido para mirar estos riesgos
[ANALYSIS] Por lo que cuesta no saberlo: R1 y R2 primero (una sola pieza de trabajo los cubre), después R3 y R4 (diseño sobre papel), luego R5 y R7 (deciden cuánto se simula y a quién). El resto puede esperar a la sesión C.
