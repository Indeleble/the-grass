---
titulo: Auditoría de jugabilidad (auditoría de diseño, sesión A)
sistema: investigacion
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/analisis-del-juego-actual.md
  - docs/30-investigacion/auditoria-de-diseno/interacciones-entre-sistemas.md
  - docs/30-investigacion/auditoria-de-diseno/riesgos-y-problemas.md
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/revision-cruzada-2026-11-30.md
---

# Auditoría de jugabilidad

Fase 2 del [encargo](encargo.md). Se evalúa la experiencia de quien juega en tres planos, siempre separados:
- **Hoy:** lo que se puede jugar en el commit `90a08267` ([analisis-del-juego-actual.md](analisis-del-juego-actual.md), §4.1).
- **MVP diseñado:** lo que darían las 35 especificaciones aprobadas (`especificacion.md` con `estado: aprobado`) si se construyeran tal cual.
- **Visión:** lo que promete la descripción y depende de sistemas sin especificación.

Sin referencias externas: las comparaciones con otros juegos son de la sesión B. Etiquetas como en el análisis.

## 1. La pregunta central

> ¿Qué decisiones interesantes toma el jugador durante 50 horas y por qué quiere seguir tomándolas?

**Respuesta corta [ANALYSIS].**
- **Hoy:** ninguna. Se traza un camino que nadie usa.
- **MVP diseñado:** las decisiones reales se concentran en el primer año y medio de juego: dónde poner el campamento y las zonas, qué talar, cuánto mijo y cuántos nopales, cuándo abrir la primera acequia. Después, el diseño aprobado no tiene nada que desbloquear: la tecnología, la energía, la reforestación con vivero, la fauna y el estado ecológico no tienen especificación. Con D4 (sin hitos ni victoria), la segunda mitad de esas 50 horas depende de sistemas que hoy son una línea en la descripción. Cuánto tiempo real ocupa ese año y medio depende de la velocidad: unos 18 minutos a 50x y unas 15 horas a 1x (10 min por día × 60 días × 1,5 años, `descripcion-del-juego.md` §5). [HYPOTHESIS] Con un jugador que alterna velocidades, son unas pocas horas; no hay cifra fiable sin un prototipo que mida a qué velocidad se juega.
- **Visión:** la descripción sí contiene un motor para 50 horas, pero no como decisiones, sino como **lento cambio del valle** y **sucesión de generaciones**. Que eso enganche es la hipótesis más importante del proyecto y no se ha probado ([riesgos-y-problemas.md](riesgos-y-problemas.md), R1 y R2).

El cálculo de las horas: a 50x un año dura unos 12 minutos y una generación unas cinco horas (`descripcion-del-juego.md` §5). Con la sucesión natural calibrada a 1-2 estaciones para la herbácea, 3-5 para el matorral, 5-10 años para el bosque joven y 15-30 para el maduro (`ecologia/vegetacion/especificacion.md`, regla 3), un valle tarda entre 1 y 6 horas de juego a 50x en mostrar un bosque. Las 50 horas dan para unas diez generaciones y para la transformación completa del valle varias veces. [ANALYSIS] El ritmo ecológico encaja con una partida larga; lo que falta es qué decide el jugador entre medias.

## 2. Identidad y propuesta de valor

### 2.1. Qué lo diferencia [ANALYSIS]
1. **El agua como material de construcción.** Un río que entra por un borde, crecidas, acuífero, humedad del suelo, acequias y compuertas con física (`agua/hidrologia`, `agua/obras-hidraulicas`, ADR-0001, ADR-0020). Es lo más trabajado del proyecto y lo que mejor sostiene la fantasía «decides dónde va el agua».
2. **El verde que sigue al agua, sin que nadie lo ordene.** La vegetación son plantas individuales que nacen, crecen, se dispersan y mueren según su sitio; la sucesión emerge (`ecologia/vegetacion`, reglas 3, 15, 16). La fantasía elegida por el usuario es «cuidar sitios» (Fantasía del jugador).
3. **El valle como memoria.** Tocones, árboles del difunto, terrazas que quedan, suelo que se lleva con la tierra (`mundo/suelo`, regla «el suelo viaja con la tierra»; D36).
4. **Generaciones con oficio heredable y técnicas que se olvidan** (D40). Es raro en el género y conecta con el pilar 4.
5. **Sin combate ni amenaza externa:** la presión es el clima, el agua y la propia colonia.

### 2.2. Qué es genérico [ANALYSIS]
- Zonas, edificios de trabajadores, almacenes, porteadores, cultivos con rotación: el esqueleto de producción es el habitual de un city builder de supervivencia (`produccion/zonas`, `colonos/trabajo`, `logistica/*`).
- Necesidades de agua, comida, descanso, refugio y calor (`colonos/necesidades`).
- Árbol tecnológico «no lineal, por dominios» que todavía no existe: sin diseño, no se puede saber si será distinto.

### 2.3. Problemas de posicionamiento
- [ANALYSIS] **La identidad depende de lo que aún no se ve.** Los tres primeros diferenciadores son visuales y lentos: hoy no se dibujan ni el agua ni las plantas ([analisis-del-juego-actual.md](analisis-del-juego-actual.md), C7). El jugador de hoy vería un generador de terreno con una herramienta de caminos.
- [ANALYSIS] **«Sandbox puro sin hitos» (D4) y «sin avisos de lo que podría pasar»** (`pilares.md`, principio transversal) quitan dos de las herramientas habituales para dar dirección. Un juego de ritmo lento sin objetivos ni anticipación pide un bucle intrínseco muy fuerte. No es un error de diseño, pero es una apuesta, y no se ha probado.
- [HYPOTHESIS] El argumento de venta más claro sería «convierte un erial en un valle vivo con agua de verdad, y míralo cambiar durante generaciones». Para que funcione, el cambio tiene que verse desde la cámara a la distancia de juego, y eso no se ha comprobado (riesgo R14).

## 3. Bucles por escala

Formato del encargo: qué hace, qué problema resuelve, qué decide, con qué recursos, qué obtiene, qué feedback recibe, qué se abre.

### 3.1. Segundo a segundo
- **Hoy [FACT]:** mover la cámara y trazar caminos con imán, curvas y guías (`interfaz/herramientas-de-trazado`, fichas 038-081).
- **MVP diseñado [PROJECT]:** trazar caminos, canales, zonas y edificios; consultar la ficha de un sitio; observar colonos a 0,1x o 0,25x (`partida/tiempo`; prototipo `vida-de-un-colono`).
- **Valoración [ANALYSIS]:** el trazado es la acción manual principal y está pulido como herramienta de CAD (la revisión cruzada ya lo marcó: D-A9, «fantasía de herramientas de trazado (ingeniero CAD) frente al resto (planificador que observa)»). El riesgo es que la acción más frecuente del juego no tenga relación con su identidad: trazar caminos no es cuidar un valle. La acción segundo a segundo que sí la tendría (trazar una acequia y ver cómo baja el agua) está en la épica aplazada `obras-hidraulicas`, con 0 historias.

### 3.2. Minuto a minuto
- **MVP diseñado [PROJECT]:** delimitar zonas de explotación (tala, recolección, cultivo, extracción, construcción), asignarlas a una zona urbana o al campamento, asignar colonos a mano (D41), fijar límites de stock, dibujar un edificio rectangular, ordenar terraformación.
- **Problema que resuelve:** tener agua, comida, leña y refugio antes de que se acaben.
- **Decisiones:** dónde (cerca del agua o del soto, sobre qué sustrato), cuánto (superficie de campo, número de nopales, ritmo de tala), quién (asignación manual).
- **Feedback:** el mundo (celdas que verdean o amarillean, pilas que suben) y la ficha del sitio; avisos solo de lo que ya ocurre.
- **Valoración [ANALYSIS]:**
  - Hay decisiones espaciales buenas: el sustrato, la distancia al agua y la sombra cambian de verdad el rendimiento (`agricultura/cultivos`, F3; vegetación F3). Son decisiones de lectura del terreno, que es lo propio de este juego.
  - La asignación manual de D41 añade trabajo repetitivo hasta tener organizador, y el organizador no está especificado como sistema (análisis, D6). Si llega tarde, el minuto a minuto del primer año es microgestión.
  - La revisión cruzada contó unos siete sistemas activos en el primer año (D-A5): es una carga de atención alta para un juego que se vende como contemplativo.

### 3.3. Sesión (1 a 3 horas)
- **MVP diseñado [PROJECT]:** el primer año. La nopalera de arranque da comida hasta el día ~191; el mijo hay que sembrarlo en primavera; sin comida, la colonia muere hacia el día 41 si no hubiera nopal; leña para el calor del invierno (`produccion/recoleccion`, F4; `agricultura/cultivos`, Resumen; `revision-cruzada-2026-11-30.md`, E-A1).
- **Valoración [ANALYSIS]:** es la escala mejor diseñada: hay un reloj (estaciones), una amenaza clara (hambre, frío) y decisiones con plazo (sembrar a tiempo, talar antes del invierno). Pero la propia revisión cruzada encontró que se desinfla: el nopal resuelve la comida con 7.613 m² y 275 h/año frente a 73.050 m² de mijo (D-A1), la madera sobra (E-A4), la mano de obra sobra (E-A5) y la comida no se estropea (D-A2). Con esos números, la primera sesión acaba en cuanto el jugador descubre la nopalera.

### 3.4. Desarrollo de la colonia (años 1 a 10, unas 2 horas a 50x)
- **MVP diseñado [PROJECT]:** población que crece (nacimientos y emparejamientos en `colonos/ciclo-de-vida`), oficio que sube de aprendiz a maestro (D40), suelo que mejora o se agota con la rotación (`mundo/suelo`, F3; cultivos), soto que se agota si se tala demasiado (vegetación, regla 14), primeras acequias y riego.
- **Decisiones:** cuánto talar y dónde; rotación y barbecho; a dónde llevar el agua; dónde vivir.
- **Valoración [ANALYSIS]:**
  - El único freno de la población es la carencia (E-A10), un indicador tardío: la colonia crecerá hasta chocar con la comida o la leña, y el jugador lo verá cuando ya falte.
  - No hay nada que se abra: ni edificios nuevos, ni técnicas, ni especies, ni energía. El desarrollo es solo de cantidad (más colonos, más campo, más acequias). El encargo pide comprobar si el progreso desbloquea decisiones o solo números: en el MVP diseñado, solo números.

### 3.5. Evolución de una región (decenas de años)
- **Visión [PROJECT]:** sucesión por estratos, especies húmedas que el ecosistema «merece», bosques funerarios, fauna que vuelve, microclima más fresco (`descripcion-del-juego.md` §3, §4; vegetación, «Momento de referencia»).
- **Valoración [ANALYSIS]:**
  - La vegetación aprobada sí produce sucesión emergente, pero con techo: ocho especies en el MVP, y las húmedas no llegan porque nadie trae sus semillas (análisis, D9). Un valle del MVP puede llegar a soto de ribera, matorral y herbácea verde; no a bosque ni a humedal.
  - El cambio regional no tiene a quién servir: sin estado ecológico, fauna ni efectos sobre el ánimo o la salud, un valle verde y uno pardo solo se distinguen por la leña, la fruta y el rendimiento del campo ([interacciones-entre-sistemas.md](interacciones-entre-sistemas.md)).

### 3.6. Partida completa (50 horas o más)
- **Visión [PROJECT]:** de herramientas de piedra a electricidad temprana, por dominios, con práctica, investigador y a veces un libro de las ruinas; tensión continua entre industrializar (carbón vegetal, vapor) y restaurar (`descripcion-del-juego.md` §3 «Tensión», §7).
- **Valoración [ANALYSIS]:** el arco de 50 horas está dibujado en la visión y vacío en el diseño. Investigación, tecnologías, ruinas, energía (mecánica, vapor, electricidad) y estado ecológico no tienen especificación (`mapa-de-sistemas.md`, filas 27, 33 a 38, 40). La tensión industria-ecología, que es la que daría decisiones «sin solución definitiva», depende entera de `energia/vapor-y-carbon` (Alpha, sin especificación).

## 4. Decisiones y consecuencias

| Decisión (MVP diseñado) | Ventaja | Inconveniente | Plazo | ¿Única solución óptima? |
|---|---|---|---|---|
| Talar el soto junto al campamento | Leña y madera cerca | Las cepas se agotan si se tala a menudo; menos cobertura y humedad junto al agua | Corto y medio | No: el turno de varios años rinde más (vegetación, regla 14). Buena decisión |
| Mijo frente a nopal | Mijo: comida el primer año | Mijo: mucha superficie y trabajo, margen ~10 % (E-A2) | Medio | **Sí, el nopal** (D-A1), salvo el primer año |
| Rotar mijo y lenteja o dejar barbecho | Recupera el suelo | Menos comida ese año | Largo | No, si el suelo pesa de verdad; E-A7 dice que en monocultivo la fertilidad «casi fija»: hay que medirlo |
| Dónde sembrar (sustrato, sombra, agua) | Rendimiento | Distancia | Corto | No: depende del valle. Buena decisión |
| Abrir una acequia | Humedad, verde, cultivos | Trabajo, tierra movida, agua que deja de bajar por el cauce | Medio y largo | No. Es la mejor decisión del diseño, y no tiene épica |
| Terraformar (terrazas, muros) | Campo llano, control del agua | Lento, caro, permanente | Largo | No; irreversible en la práctica |
| Asignar colonos a mano | Control | Atención | Corto | Tarea, no decisión, hasta el organizador |
| Acopiar comida | Seguridad | Ninguno (no se estropea) | — | **Sí, acopiar siempre** (D-A2, E-A6) |

[ANALYSIS] Hay decisiones irreversibles con peso (terraformación, tala de una cepa hasta matarla, extraer suelo), lo que es bueno para un juego de consecuencias. Los dos fallos de equilibrio ya conocidos (nopal y comida que no se estropea) quitan justo las decisiones del primer año, que son las que enseñan el juego.

## 5. Profundidad sistémica
Se trata en detalle en [interacciones-entre-sistemas.md](interacciones-entre-sistemas.md). Resumen [ANALYSIS]:
- **Fuertes y bien diseñadas:** agua ↔ vegetación ↔ suelo ↔ microclima; relieve ↔ agua; cultivos ↔ suelo.
- **Débiles:** ecología → economía (solo leña, madera, fruta y rendimiento), ecología → colonos (ninguna en el MVP: sin ánimo, salud ni estado ecológico), extracción → degradación (sin erosión).
- **Ausentes:** erosión y sedimento, fuego, pastoreo, plagas y polinización, ecología → ánimo y salud, extracción de agua → río aguas abajo como coste visible.

## 6. Progresión

| Eje | MVP diseñado | Visión | Valoración [ANALYSIS] |
|---|---|---|---|
| Tecnológica | Nada | Por dominios, práctica + investigador + libro | Sin diseño: es el eje que más decisiones nuevas abriría y el último del orden de protección (pilar 4) |
| Económica | Más campo, más colonos | Cadenas, energía | Solo crece en cantidad |
| Ecológica | Sucesión hasta soto y matorral | Bosque, humedal, fauna | Real pero con techo bajo; sin semillas nuevas |
| Territorial | Terraformar, caminos, acequias | Puestos avanzados (fuera de alcance) | Buena dentro del valle; el valle es todo el mundo (D1) |
| Social | Oficios aprendiz → maestro; herencia | Rasgos, escuelas, ocio, ánimo | Buena idea; el ánimo y el ocio general están en Vertical slice y Alpha |
| Automatización | Organizador (D41) | Porteadores, carros | El salto de manual a automático es la única «progresión de herramientas» del MVP, y no está especificado aparte |

[ANALYSIS] Objetivos intermedios: D4 prohíbe hitos impuestos. Sin tecnología ni estado ecológico, el jugador no tiene metas propias evidentes que perseguir tras asegurar la comida. Esto no se resuelve añadiendo hitos (lo descarta D4), sino con algo que el jugador quiera conseguir por sí mismo: especies que hay que merecer, técnicas que hay que recuperar, sitios del valle que hay que hacer habitables. Todo eso está en la visión y falta en el diseño.

## 7. Población y gestión

| Aspecto | Diseño | Valoración [ANALYSIS] |
|---|---|---|
| Necesidades | Agua, comida, descanso, refugio, calor (aprobado) | Suficiente para el núcleo |
| Trabajo y especialización | Puestos por zona; oficio en tres niveles (D40) | Profundo; la eficiencia tiene muchos factores (atributos, habilidad, jornada) que el jugador no ve directamente |
| Habilidades y herencia | 4 atributos heredados (Cuerpo, Manos, Cabeza, Salud) | Buen gancho generacional; su efecto debe verse en el mundo, no solo en el panel |
| Organización | Manual hasta organizador (D41) | Riesgo de microgestión si el organizador tarda (R9) |
| Formación | Aprendices con palanca de enseñanza por zona con organizador | Interesante; solo con organizador |
| Relaciones sociales | Emparejamientos; socializar en Alpha | Mínimo en el MVP |
| Generaciones | Ciclo de vida completo | Bien diseñado y ya programado |
| Logística | A pie; cada genérico acarrea lo suyo (C-B1) | Coherente con el inicio; las rutas a escala siguen sin cumplir su presupuesto: SP-6c negativo para el campo de la casa y SP-6d parcial, la jornada entera fuera del criterio 4 de ADR-0014 (R7) |

[ANALYSIS] El nivel de simulación del colono individual aporta valor en dos sitios: el oficio que se pierde si muere el maestro (D40) y la herencia. Aporta poco en la eficiencia detallada por hora, que el jugador no puede leer en el mundo. El riesgo de micromanagement está en la asignación manual del principio, no en la simulación.

## 8. Libertad de construcción

- [PROJECT] Terraformación completa (nivelar, excavar, rellenar, plano inclinado, terrazas, muros verticales), caminos con curvas y pasarelas, acequias con trazado libre, edificios rectangulares (planta libre aplazada, D8).
- [ANALYSIS] La libertad sobre el terreno es excepcional y encaja con el pilar 1: adaptar el asentamiento al relieve y al agua es la forma de construir de este juego. Pero la relación urbanismo-ecología se limita a «lo construido no deja germinar» (vegetación, regla 18) y «el edificio es un obstáculo para el agua» (`construccion/edificios`). No hay razones ecológicas para una forma de asentamiento u otra (sombra, viento, microclima en las casas, huertos junto a la vivienda), y el microclima no lo lee nadie del lado humano en el MVP.
- [ANALYSIS] La evolución visual del asentamiento depende de la planta libre y de la generación procedural de edificios, aplazadas sin nivel (`mapa-de-sistemas.md`, pregunta 1).

## 9. Dificultad y tensión

| Fuente de tensión | Diseño | Anticipable | Comprensible | Solucionable |
|---|---|---|---|---|
| Hambre del primer año | Plazo de 31-41 días sin fuente; hueco de los días 31-76 (E-A1) | Poco: sin avisos de predicción | Sí, si se ve la pila | Sí; el nopal lo resuelve casi siempre |
| Frío del invierno | Leña para el calor mínimo | Por las estaciones | Sí | Sí; la madera y la leña sobran el primer año (E-A3, E-A4); el año 2 está sin calcular |
| Sequía, verano | Humedad que baja, cultivos que amarillean | Por la estación | Sí, en el mundo | Acequias, riego (sin épica) |
| Crecidas | Hidrología, estados Inundado | **No, por diseño** (sin avisos de lo que podría pasar) | Sí, cuando pasa | Muros, terrazas |
| Heladas | Daño a cultivos y plantas | Poco | Celdas negras | Parcial |
| Enfermedad | `colonos/salud` en borrador | — | — | — |
| Degradación ambiental | Mineralización del suelo desnudo; agotamiento de cepas | Lenta | Difícil sin erosión visible | Sí |

[ANALYSIS]
- La regla de «no avisar de lo que podría pasar» es coherente con el tono, pero choca con el criterio del encargo («dificultades anticipables»). Para que sea justa, el mundo tiene que enseñar las señales previas (marcas de crecidas pasadas, nivel del río, el color del campo) de forma legible. Esas señales son responsabilidad de la presentación y están todas sin construir.
- Pasado el primer año, el diseño aprobado no tiene presión creciente: el clima regional es fijo (D14), no hay amenaza externa (D5, D25), la población solo choca con la carencia y la industria no existe. La tensión de medio plazo descansa en sistemas sin especificación.

## 10. Conclusiones de la fase 2
1. [ANALYSIS] El juego que describe la visión tiene una identidad clara y poco común (agua, verde que sigue al agua, generaciones); el diseño aprobado cubre bien el primer año y la física del valle, y casi nada del arco largo.
2. [ANALYSIS] La acción más frecuente que existe (trazar caminos) es la menos ligada a la identidad; la que mejor la expresa (trazar una acequia y ver crecer el verde) no tiene historias.
3. [ANALYSIS] Los desequilibrios ya documentados en noviembre (nopal dominante, comida eterna, madera y mano de obra sobrantes) siguen abiertos «hasta el soak», y el soak no puede correr porque no hay código de esos sistemas.
4. [HYPOTHESIS] La partida de 50 horas solo funciona si la lenta transformación del valle es en sí misma la recompensa, y si hay metas propias (especies, técnicas, sitios) que el jugador quiera perseguir. Ninguna de las dos cosas está probada ni diseñada.
5. [PROPOSAL] Antes de seguir construyendo herramientas, un prototipo jugable y desechable del bucle «agua → verde → comida → colonia», aunque sea en 2D y sin colonos individuales, respondería la pregunta central más barato que cualquier épica. Lo detalla [riesgos-y-problemas.md](riesgos-y-problemas.md), R1.
