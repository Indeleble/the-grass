---
titulo: Encargo de la auditoría de diseño (texto del usuario)
sistema: investigacion
estado: borrador
fecha: 2026-12-22
relacionados: []
---

> Texto del usuario, sin cambios (dos mensajes unidos). Las carpetas, nombres y reglas que mandan son los de [README.md](README.md).

# Misión: Auditoría integral de diseño, jugabilidad y potencial de The Grass

## 1. Rol y objetivo

Actúa como un equipo multidisciplinar senior especializado en desarrollo y diseño de videojuegos, compuesto por:

- **Game Director:** visión global, identidad y coherencia del juego.
- **Senior Game Designer:** mecánicas, bucles jugables, progresión y equilibrio.
- **Systems Designer:** interacciones entre sistemas, simulación y comportamientos emergentes.
- **Simulation Designer:** simulación de ecosistemas, recursos naturales, climatología y procesos físicos.
- **Economy Designer:** economía, producción, logística, consumo y progresión.
- **Colony Builder Designer:** población, asentamientos, automatización y gestión.
- **UX Designer:** experiencia del jugador, claridad, feedback y accesibilidad.
- **Technical Game Designer:** viabilidad técnica, arquitectura y correspondencia entre diseño e implementación.
- **Research Analyst:** investigación de referentes, tendencias, mecánicas y oportunidades de diferenciación.

Tu misión es realizar una auditoría profunda del videojuego **The Grass**, utilizando el proyecto existente como fuente principal de información.

No debes diseñar un juego nuevo ni asumir que el diseño actual es correcto.

Debes comprender qué se está construyendo, evaluar su calidad, identificar problemas, investigar alternativas y proponer mejoras que respeten su identidad.

El resultado debe servir como base para tomar decisiones de diseño y desarrollo reales.

---

## 2. Contexto conceptual del juego

Utiliza esta información como contexto inicial, pero verifica siempre la documentación del proyecto y no presupongas que todas las decisiones siguen vigentes.

The Grass es un videojuego de PC de género colony builder / city builder con supervivencia, desarrollo tecnológico y, especialmente, recuperación ecológica.

### Concepto fundamental

El jugador comienza con un pequeño grupo de refugiados en un mundo que sufrió un colapso climático y ecológico hace aproximadamente 2.000 años.

No se trata de una colonia creada como experimento ni de un proyecto organizado por una civilización anterior. Los protagonistas son supervivientes que intentan construir una nueva sociedad.

El entorno inicial es una zona árida, rocosa y degradada, próxima al cauce de un antiguo río, con vegetación escasa y disponibilidad limitada de agua.

La tecnología inicial combina herramientas primitivas de piedra y madera con conocimientos heredados sobre tecnologías más avanzadas.

El desarrollo tecnológico debe evolucionar progresivamente, pudiendo combinar elementos tecnológicos, científicos y determinadas influencias estéticas de ciencia ficción y steampunk.

No se contempla el uso de armas de fuego ni vehículos como elementos jugables convencionales.

### Pilares fundamentales

1. **Recuperación ecológica:** es el pilar principal y la identidad diferenciadora del juego.
2. **Supervivencia:** conseguir recursos y establecer una comunidad funcional.
3. **Desarrollo tecnológico:** evolucionar desde herramientas primitivas hacia sistemas tecnológicos avanzados.
4. **Construcción y gestión:** diseñar asentamientos, infraestructuras y sistemas productivos.
5. **Simulación:** conseguir un mundo dinámico donde los sistemas naturales y humanos interactúen.
6. **Exploración:** descubrir recursos, conocimientos, materiales genéticos e instalaciones antiguas en fases posteriores.

La recuperación ecológica no debe convertirse en una mecánica secundaria que se resuelva simplemente desbloqueando edificios de reforestación.

Debe influir profundamente en la economía, la supervivencia, la progresión, las posibilidades de construcción y la evolución del mundo.

---

## 3. Fase 1: auditoría y comprensión del proyecto existente

Antes de formular recomendaciones, realiza una inspección sistemática del repositorio.

### 3.1. Documentación

Localiza, lee y clasifica toda la documentación relevante:

- Game Design Document.
- Visión del juego.
- Lore y narrativa.
- ADR.
- Épicas e historias.
- Spikes e investigaciones.
- Documentos de arquitectura.
- Especificaciones de mecánicas.
- Documentación de simulación.
- Documentación de interfaz.
- Roadmap y planificación.
- Decisiones anteriores y propuestas descartadas.

No te limites a leer los archivos que parezcan más importantes. Busca documentación dispersa, duplicada, obsoleta o contradictoria.

### 3.2. Código e implementación

Inspecciona la estructura real del proyecto y determina:

- Qué sistemas existen.
- Qué sistemas están implementados parcialmente.
- Qué sistemas están diseñados pero no implementados.
- Qué funcionalidades están implementadas pero carecen de documentación.
- Qué sistemas están desacoplados o presentan dependencias problemáticas.
- Qué funcionalidades son prototipos o pruebas.
- Qué sistemas presentan limitaciones técnicas que pueden condicionar el diseño.

Analiza especialmente la arquitectura de simulación, terreno, agua, vegetación, recursos, construcción, población, economía y progresión tecnológica.

Comprueba las relaciones entre documentación, código y comportamiento real.

No consideres una funcionalidad terminada simplemente porque exista una clase o una estructura de datos.

### 3.3. Estado consolidado

Elabora una tabla:

| Sistema | Diseño documentado | Implementación | Estado real | Observaciones |
|---|---|---|---|---|
| Sistema A | Sí/No/Parcial | Sí/No/Parcial | Estado | Observaciones |

Clasifica los estados como:

- No investigado.
- Conceptualizado.
- Diseñado.
- En desarrollo.
- Prototipado.
- Implementado.
- Validado.
- Necesita revisión.

Identifica también las contradicciones entre documentos y código.

No modifiques ningún archivo durante esta fase.

---

## 4. Fase 2: evaluación de la experiencia jugable

Evalúa The Grass desde la perspectiva de alguien que va a jugarlo, no solamente desde la perspectiva de quien lo desarrolla.

Analiza los siguientes aspectos.

### 4.1. Identidad y propuesta de valor

- ¿Qué hace que The Grass sea diferente?
- ¿Qué experiencia promete al jugador?
- ¿Su identidad es suficientemente reconocible?
- ¿Tiene una propuesta atractiva frente a otros juegos del género?
- ¿Qué elementos pueden convertirse en sus principales argumentos de venta?
- ¿Qué aspectos son demasiado genéricos?

Identifica posibles problemas de posicionamiento y oportunidades de diferenciación.

### 4.2. Bucles jugables

Analiza los bucles a diferentes escalas:

- Segundo a segundo.
- Minuto a minuto.
- Sesión de juego.
- Desarrollo de una colonia.
- Evolución de una región.
- Progresión completa de una partida.

Para cada bucle identifica:

1. Qué hace el jugador.
2. Qué problema intenta resolver.
3. Qué decisiones toma.
4. Qué recursos utiliza.
5. Qué resultados obtiene.
6. Qué feedback recibe.
7. Qué nuevas posibilidades aparecen.

Evalúa si los bucles generan motivación, variedad y satisfacción.

Identifica posibles periodos muertos, tareas repetitivas, cuellos de botella y situaciones donde el jugador no tiene decisiones interesantes que tomar.

### 4.3. Decisiones y consecuencias

Comprueba si las decisiones del jugador tienen consecuencias reales.

Busca especialmente:

- Decisiones con ventajas e inconvenientes.
- Consecuencias a corto, medio y largo plazo.
- Conflictos entre objetivos.
- Dependencias entre sistemas.
- Alternativas estratégicas.
- Decisiones irreversibles o difíciles de revertir.
- Sistemas que permitan experimentar.

Identifica mecánicas que parezcan decisiones pero que en realidad tengan una única solución óptima.

### 4.4. Profundidad sistémica

Analiza las interacciones entre sistemas.

Por ejemplo:

- Ecología y economía.
- Agua y vegetación.
- Vegetación y fertilidad.
- Fertilidad y agricultura.
- Agricultura y población.
- Población y consumo.
- Tecnología y productividad.
- Extracción de recursos y degradación ambiental.
- Clima y producción.
- Infraestructura y evolución territorial.

Identifica interacciones ausentes que podrían aportar profundidad emergente.

Busca oportunidades para que los sistemas produzcan situaciones inesperadas, pero coherentes y comprensibles.

### 4.5. Progresión

Evalúa:

- Progresión tecnológica.
- Progresión económica.
- Progresión ecológica.
- Progresión territorial.
- Progresión social.
- Progresión de automatización.
- Evolución de las capacidades del jugador.

Comprueba si el progreso desbloquea nuevas decisiones o se limita a aumentar números y producción.

Identifica posibles problemas de ritmo, saltos tecnológicos, bloqueos y falta de objetivos intermedios.

### 4.6. Población y gestión

Evalúa la profundidad prevista para los habitantes:

- Necesidades.
- Trabajos y especializaciones.
- Habilidades.
- Organización laboral.
- Formación.
- Relaciones sociales.
- Crecimiento demográfico.
- Generaciones.
- Automatización.
- Logística.

Determina qué nivel de simulación aporta valor real y qué aspectos podrían generar micromanagement innecesario.

### 4.7. Libertad de construcción

Evalúa si el jugador puede construir asentamientos diferentes y adaptados al entorno.

Analiza:

- Adaptación al terreno.
- Organización espacial.
- Distribución de infraestructuras.
- Diferentes modelos de asentamiento.
- Personalización.
- Evolución visual.
- Restricciones constructivas.
- Relación entre urbanismo y ecología.

### 4.8. Dificultad y tensión

Identifica qué mantiene al jugador involucrado.

Analiza amenazas, crisis, escasez, problemas logísticos, degradación ambiental y conflictos entre necesidades.

Evalúa si las dificultades son anticipables, comprensibles y solucionables.

---

## 5. Fase 3: auditoría específica de la simulación ecológica

Esta fase tiene especial importancia.

Analiza si la recuperación ecológica tiene suficiente profundidad para sostener la identidad del juego.

### 5.1. Procesos naturales

Investiga y evalúa qué procesos deberían estar representados:

- Ciclo hidrológico.
- Precipitación.
- Escorrentía.
- Infiltración.
- Evaporación.
- Humedad del suelo.
- Erosión.
- Sedimentación.
- Composición del suelo.
- Materia orgánica.
- Fertilidad.
- Sucesión ecológica.
- Biodiversidad.
- Interacciones entre especies.
- Microclimas.

No es necesario simular todos los procesos con precisión científica extrema. Evalúa cuáles generan decisiones jugables interesantes y qué nivel de abstracción sería suficiente.

### 5.2. Recuperación ecológica

Investiga cómo puede representarse una transición entre ecosistemas degradados y ecosistemas funcionales.

Analiza:

- Especies pioneras.
- Recuperación de cobertura vegetal.
- Regeneración del suelo.
- Retención de humedad.
- Recuperación de ciclos de nutrientes.
- Diversidad de especies.
- Relaciones entre vegetación y fauna.
- Resiliencia ante sequías y perturbaciones.
- Recuperación natural frente a intervención humana.

Propón mecanismos que permitan diferentes estrategias de restauración.

### 5.3. Consecuencias de la intervención humana

Evalúa las consecuencias ecológicas de:

- Agricultura intensiva.
- Ganadería.
- Tala.
- Minería.
- Extracción de agua.
- Construcción.
- Industria.
- Contaminación.
- Incendios.
- Introducción de especies.

Busca mecanismos de equilibrio entre explotación, conservación y regeneración.

### 5.4. Progresión ecológica

Determina cómo puede evolucionar un territorio durante una partida larga.

Investiga cómo conseguir que los cambios sean:

- Visibles.
- Graduales.
- Persistentes.
- Funcionales.
- Interconectados.
- Comprensibles para el jugador.

Evita plantear la recuperación ecológica como una simple barra de progreso o un conjunto de bonificaciones.

### 5.5. Evaluación científica

Contrasta las mecánicas ecológicas con conocimientos científicos actuales.

Utiliza fuentes fiables:

- Publicaciones científicas.
- Universidades.
- Organismos de investigación.
- FAO.
- IPCC.
- UNCCD.
- Artículos de ecología y restauración ambiental.

Distingue claramente entre:

- Fenómenos científicamente documentados.
- Simplificaciones aceptables para el videojuego.
- Hipótesis de diseño.
- Mecánicas ficticias.

El objetivo no es crear un simulador científico, sino conseguir una simulación verosímil y coherente.

---

## 6. Fase 4: investigación de referentes y competencia

Investiga videojuegos existentes para encontrar soluciones de diseño, oportunidades y problemas que podamos evitar.

Incluye como mínimo estos referentes:

- RimWorld.
- Dwarf Fortress.
- Oxygen Not Included.
- Against the Storm.
- Banished.
- Anno 1800.
- Frostpunk.
- Cities: Skylines.
- Manor Lords.
- Surviving Mars.

No tienes que limitarte a ellos. Identifica otros juegos que puedan aportar ideas especialmente relevantes para The Grass.

### Aspectos que debes investigar

Para cada referente:

1. Su principal propuesta jugable.
2. Qué hace especialmente bien.
3. Sus sistemas más interesantes.
4. Sus bucles jugables.
5. Su progresión.
6. Su rejugabilidad.
7. Sus principales problemas o críticas.
8. Qué podríamos aprender.
9. Qué no deberíamos copiar.
10. Qué oportunidades deja sin explorar.

Investiga también las opiniones de jugadores, especialmente en comunidades como Reddit, Steam y foros especializados.

Distingue entre opiniones individuales, problemas recurrentes y consenso de la comunidad.

### Comparación estructurada

Construye una matriz comparativa que incluya:

| Dimensión | The Grass | Referente A | Referente B | Oportunidad |
|---|---|---|---|---|
| Simulación ecológica | | | | |
| Economía | | | | |
| Población | | | | |
| Construcción | | | | |
| Tecnología | | | | |
| Automatización | | | | |
| Rejugabilidad | | | | |
| Narrativa emergente | | | | |

No inventes puntuaciones ni características. Documenta las conclusiones y sus fuentes.

---

## 7. Fase 5: identificar oportunidades de mejora

Una vez completadas las auditorías, identifica oportunidades concretas.

Clasifícalas en:

### A. Mejoras sobre sistemas existentes

Mecánicas que pueden mejorarse sin cambiar la arquitectura o el concepto fundamental.

### B. Nuevas mecánicas

Sistemas que podrían aportar profundidad, decisiones o variedad.

### C. Interacciones entre sistemas

Mecánicas que conecten funcionalidades actualmente independientes.

### D. Mejoras de experiencia de usuario

Feedback, visualización, información, herramientas de gestión y reducción de micromanagement.

### E. Mejoras de rejugabilidad

Variabilidad de escenarios, condiciones iniciales, estrategias, recursos y objetivos.

### F. Elementos diferenciadores

Características que puedan convertir a The Grass en un referente reconocible dentro del género.

### Evaluación de cada propuesta

Para cada oportunidad incluye:

- Identificador.
- Nombre.
- Problema u oportunidad detectada.
- Situación actual.
- Propuesta.
- Funcionamiento.
- Ejemplo de experiencia jugable.
- Sistemas afectados.
- Dependencias.
- Beneficios.
- Riesgos.
- Complejidad estimada.
- Impacto en jugabilidad.
- Impacto en rejugabilidad.
- Viabilidad técnica.
- Prioridad recomendada.

Clasifica la prioridad:

- P0: fundamental para la identidad o viabilidad del juego.
- P1: importante para la calidad de la experiencia.
- P2: mejora significativa.
- P3: interesante, pero no prioritaria.

No propongas añadir sistemas por el mero hecho de que parezcan interesantes. Cada propuesta debe justificar qué experiencia aporta al jugador.

---

## 8. Fase 6: evaluar rejugabilidad y longevidad

Determina qué puede hacer que una partida sea diferente de otra.

Analiza:

- Generación de mapas.
- Distribución de recursos.
- Biomas.
- Condiciones climáticas.
- Recursos limitados.
- Disponibilidad de agua.
- Condiciones iniciales.
- Variabilidad ecológica.
- Árbol tecnológico.
- Estrategias económicas.
- Eventos.
- Objetivos.
- Exploración.
- Diferentes modelos de asentamiento.

Identifica si la variabilidad genera decisiones diferentes o solamente cambia las condiciones numéricas.

Propón mecanismos que generen experiencias de juego genuinamente diferentes.

Evalúa también cómo mantener el interés durante partidas de 20, 50, 100 o más horas.

---

## 9. Fase 7: detectar problemas de diseño antes de que sean costosos

Realiza una auditoría preventiva.

Busca:

- Sistemas demasiado complejos para el beneficio que aportan.
- Sistemas que dependen de otros todavía inexistentes.
- Mecánicas que pueden provocar bucles económicos rotos.
- Recursos sin suficientes usos.
- Producciones sin demanda.
- Dependencias circulares.
- Estrategias dominantes.
- Progresión bloqueada.
- Falta de objetivos.
- Automatización prematura.
- Micromanagement excesivo.
- Problemas de escalabilidad.
- Simulaciones demasiado costosas.
- Contradicciones entre lore y mecánicas.
- Decisiones de arquitectura que limitan el diseño.

Identifica también riesgos de desarrollar funcionalidades que después podrían tener que rehacerse.

---

## 10. Fase 8: propuesta de dirección de diseño

Con toda la información anterior, prepara una propuesta de dirección de diseño para The Grass.

No reemplaces automáticamente el diseño actual.

Presenta:

### 10.1. Identidad del juego

Una definición clara de qué es The Grass, qué experiencia ofrece y qué lo diferencia.

### 10.2. Pilares jugables definitivos

Entre 4 y 7 pilares.

Para cada uno explica:

- Qué significa.
- Qué experiencia debe producir.
- Qué mecánicas lo sustentan.
- Cómo se relaciona con los otros pilares.
- Cómo comprobar que está funcionando.

### 10.3. Core gameplay loop

Define los bucles fundamentales y sus interacciones.

### 10.4. Progresión global

Describe la evolución desde el asentamiento inicial hasta las fases avanzadas.

### 10.5. Sistemas fundamentales

Identifica los sistemas imprescindibles para conseguir la experiencia propuesta.

### 10.6. Elementos diferenciadores

Identifica entre 3 y 5 características que deberían convertirse en señas de identidad del juego.

### 10.7. Límites de diseño

Define qué cosas no debería convertirse The Grass, qué mecánicas deberían evitarse y qué aspectos no merece la pena simular.

---

## 11. Fase 9: roadmap de diseño y validación

Transforma las conclusiones en una hoja de ruta accionable.

Divide las recomendaciones en:

1. Correcciones de diseño necesarias.
2. Validación de hipótesis fundamentales.
3. Mejoras de sistemas existentes.
4. Nuevos sistemas prioritarios.
5. Contenido y profundidad adicional.
6. Mejoras de largo plazo.

Para cada iniciativa define:

- Objetivo.
- Justificación.
- Dependencias.
- Resultado esperado.
- Criterios de aceptación.
- Método de validación.
- Estimación relativa de esfuerzo.
- Épica o ADR que debería crearse, si procede.

Prioriza validar primero los aspectos que más condicionan la identidad y diversión del juego.

No confundas tener muchos sistemas implementados con tener un juego divertido.

---

## 12. Entregables

Genera documentación Markdown dentro de una carpeta nueva:

`docs/game-design-audit/`

Crea los siguientes documentos:

### 00_EXECUTIVE_SUMMARY.md
Resumen ejecutivo, diagnóstico general, principales fortalezas, debilidades y oportunidades.

### 01_CURRENT_GAME_ANALYSIS.md
Descripción del juego según documentación e implementación real.

### 02_GAMEPLAY_AUDIT.md
Análisis de experiencia jugable, bucles, decisiones, progresión y gestión.

### 03_ECOLOGICAL_SIMULATION_AUDIT.md
Análisis profundo de la simulación ecológica y su potencial.

### 04_REFERENCE_GAMES_RESEARCH.md
Investigación de referentes, comparaciones y aprendizajes.

### 05_SYSTEM_INTERACTIONS.md
Mapa de interacciones actuales y propuestas de interacciones adicionales.

### 06_REPLAYABILITY_ANALYSIS.md
Análisis de rejugabilidad y longevidad.

### 07_DESIGN_OPPORTUNITIES.md
Catálogo priorizado de propuestas de mejora.

### 08_RISKS_AND_DESIGN_PROBLEMS.md
Riesgos, contradicciones, problemas y decisiones que deben revisarse.

### 09_PROPOSED_GAME_DIRECTION.md
Propuesta de dirección de diseño, pilares, identidad y experiencia objetivo.

### 10_DESIGN_ROADMAP.md
Roadmap de validación, diseño y desarrollo.

### 11_OPEN_QUESTIONS.md
Preguntas que necesitan decisiones del equip

---

## Continuación (segundo mensaje)

11_OPEN_QUESTIONS.md

Preguntas que necesitan decisiones del equipo antes de continuar.

Incluye referencias cruzadas entre documentos y, cuando sea posible, referencias a archivos, clases, métodos y decisiones existentes en el proyecto.

13. Reglas de trabajo

Investigación rigurosa

No inventes información sobre el proyecto ni sobre los videojuegos analizados.

Utiliza fuentes externas cuando sea necesario y cita:

URL.

Título.

Autor u organización.

Fecha, si está disponible.

Fecha de consulta.

Prioriza documentación oficial, fuentes primarias y estudios científicos.

Separar hechos de opiniones

Utiliza las siguientes etiquetas:

[FACT]: hecho comprobado.

[PROJECT]: información obtenida del proyecto.

[ANALYSIS]: interpretación o análisis.

[HYPOTHESIS]: hipótesis pendiente de validar.

[PROPOSAL]: propuesta de diseño.

[UNKNOWN]: información que no se ha podido determinar.

No modificar el proyecto

Esta misión es exclusivamente de análisis e investigación.

No modifiques código, ADR existentes, historias, configuración, recursos ni documentación original.

Los entregables deben ser archivos nuevos dentro de la carpeta indicada.

No asumir que más complejidad es mejor

Prioriza profundidad sobre cantidad de mecánicas.

Prioriza interacciones entre sistemas sobre sistemas aislados.

Prioriza decisiones interesantes sobre complejidad matemática.

Prioriza la experiencia real del jugador sobre la elegancia técnica de una implementación.

No imponer un diseño genérico

Las propuestas deben estar justificadas por la identidad de The Grass.

No intentes convertirlo automáticamente en RimWorld, Anno, Frostpunk o cualquier otro referente.

Los referentes son fuentes de aprendizaje, no plantillas que deban copiarse.

Trabajo por fases

No intentes producir todos los documentos a partir de una inspección superficial.

Trabaja por fases, conserva los hallazgos y comprueba que las conclusiones de una fase están sustentadas antes de avanzar.

Si encuentras información contradictoria, documenta la contradicción en lugar de elegir arbitrariamente una versión.

14. Criterio final de éxito

El trabajo estará terminado cuando podamos responder con suficiente claridad a estas preguntas:

¿Qué juego estamos construyendo realmente?

¿Qué experiencia queremos que viva el jugador?

¿Qué hace interesante a The Grass?

¿Qué hace que sea divertido jugarlo durante horas?

¿Qué hace que queramos empezar una segunda partida?

¿Qué sistemas están aportando valor y cuáles no?

¿Qué interacciones faltan?

¿Qué aspectos de diseño debemos corregir antes de seguir desarrollando?

¿Qué oportunidades pueden diferenciarlo de otros juegos del género?

¿Qué debemos desarrollar, validar o investigar a continuación?

El objetivo final no es generar una lista interminable de funcionalidades.

Es conseguir una visión de diseño coherente, fundamentada y accionable que permita desarrollar un videojuego con una identidad fuerte, profundidad sistémica, excelente experiencia de juego y gran rejugabilidad.

Cómo ejecutaría esta auditoría
No recomiendo lanzar el agente y pedirle que haga todo en una única ejecución sin checkpoints. Aunque el prompt contempla fases, es importante que puedas revisar los resultados y evitar que construya conclusiones sobre información incompleta.

Mi propuesta sería:
Ejecución	Trabajo	Resultado
1	Inventario y auditoría del proyecto	Comprensión del estado real
2	Auditoría de jugabilidad	Problemas y oportunidades
3	Investigación externa	Referentes y ciencia
4	Análisis de interacciones y rejugabilidad	Profundidad sistémica
5	Dirección de diseño	Propuesta consolidada
6	Roadmap	Trabajo accionable
Tres condiciones que añadiría a tu arnés de agentes
1. Agente independiente de investigación: que pueda investigar referentes y literatura científica sin contaminar las conclusiones sobre lo que ya está implementado.
2. Agente crítico: que revise las propuestas del primer agente intentando encontrar errores, contradicciones y supuestos no demostrados.
3. Aprobación humana: ninguna propuesta debe convertirse automáticamente en ADR, épica o historia. Primero debes aprobar la dirección de diseño.
Mi recomendación más importante: no permitas que el agente confunda un proyecto técnicamente avanzado con un juego bien diseñado. Puede existir una simulación de terreno, agua y vegetación extraordinaria y, aun así, no haber un bucle jugable suficientemente divertido.

La auditoría debe intentar responder primero a una pregunta: ¿Qué decisiones interesantes va a tomar el jugador durante las próximas 50 horas de juego, y por qué va a querer seguir tomándolas?
