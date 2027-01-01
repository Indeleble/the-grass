---
titulo: The Grass, descripción del juego
sistema: vision
estado: aprobado
fecha: 2026-11-20
relacionados:
  - docs/00-vision/lore.md
  - docs/00-vision/borradores/
  - docs/00-vision/pilares.md
---

# The Grass: descripción del juego

Es del usuario. Partió de la propuesta del creative-director (`borradores/descripcion-propuesta.md`, 2026-11-20) y crece con las decisiones del usuario (D1 en adelante).

**Leyenda de marcas**
- `(B: archivo)`: sale de los borradores o del lore del usuario.
- `(D#)`: sale de una decisión del usuario del 2026-11-20 (D1 a D18, listadas abajo).
- `(P)`: propuesta del creative-director, que no está en los borradores ni en las decisiones. Revisar con especial atención.
- `[PREGUNTA N]`: sin decidir. Todas se recogen en la sección 10.

**Decisiones del usuario (referencia)**
D1 mapa local de 4-8 km, global como ampliación futura. D2 hasta unos cientos de colonos individuales. D3 ecología híbrida. D4 sandbox sin hitos. D5 sin combate. D6 tecnología hasta la electricidad. D7 energía: humana, animal, hidráulica, viento, vapor/carbón, electricidad. D8 edificios de planta libre. D9 colonos: núcleo primero. D10 mediterráneo semiárido, erial salvo el entorno del río (D37). D11 inicio configurable. D12 inundaciones sí, contaminación del agua no. D13 letrinas sin agua contaminada. D14 clima regional como parámetro. D15 el ritual del árbol es un detalle. D16 lore resumido aquí. D17 IDs de texto estables. D18 año y velocidades por prototipo.

Segunda ronda (2026-11-20): D19 al crear la partida se configuran la semilla y el tamaño del mapa (dentro de 4-8 km). D20 las ruinas dan material reciclable, libros y alguna herramienta o semilla, nunca tecnología que funcione. D21 conocer no es saber fabricar: reconocen el metal y reutilizan chatarra en frío; fundir exige investigarlo. D22 la exploración se aplaza a fases más avanzadas del desarrollo. D23 el nopal está naturalizado en el valle y es una especie clave para empezar en suelo seco. D24 las especies de clima húmedo solo prosperan donde el agua y el microclima lo permiten. D25 sin otros grupos humanos en esta versión. D26 el radio de polinización lo fija la especificación de ecología. D27 techo tecnológico: electricidad temprana más química básica, sin motores ni industria química pesada. D28 ritual: un árbol por difunto, con bosques funerarios que dan algo de ánimo y ecología. D29 fauna ecológica con caza y pesca, sin ataques.

Tercera ronda (2026-11-21): D30 un ánimo básico entra en el núcleo de la primera versión, pensado para ampliarse después; según su ánimo y su tiempo libre, los colonos actúan por su cuenta. D31 el tiempo libre es un eje de progreso: al principio casi todo es trabajo y una buena gestión reduce las horas necesarias; el tiempo libre se llena de ocio ligado al oficio, la especialidad o los intereses del colono, de socializar y de nuevas formas de ocio que se van abriendo, y el mundo se llena de lo que los colonos crean (decorar, buscar un sitio agradable, cuidar plantas). Toda actividad autónoma deja huella en el mundo o lee el mundo, y nunca exige la atención del jugador. Reabre en parte D9: entra por fases. D32 el humo y el polvo son condiciones locales (cerca del horno, del erial, del camino), no un indicador global; no existe una "contaminación residual" del colapso. D33 los residuos que nadie recoge se acumulan donde se producen y tienen efectos por higiene, suelo, plagas y ánimo. D34 la tecnología mejora el rendimiento, pero no cierra el balance de agua o de suelo sin ecosistema, y siempre cuesta energía, agua, material o trabajo. D35 el único carbón es el vegetal, junto con la leña; el carbón mineral queda como ampliación futura. D36 el árbol del difunto se elige entre especies viables para el sitio; puede morir, y entonces el lugar queda marcado y se puede replantar. Quién elige el lugar se decide en la especificación de ciclo de vida.

Cuarta ronda (2026-11-21): D37 no hay manantial. El mapa lo cruza un antiguo río que hoy solo lleva un caudal mínimo: entra por un borde del mapa y sale por otro. El arroyo y la charca ya existen al empezar. El valle conserva los rasgos del antiguo río: lecho seco, terrazas fluviales, meandros abandonados, llanura aluvial y sedimentos. Sustituye al manantial de D10 y de los borradores. D38 los biomas no son entidades del mapa: la vegetación está o no está según las condiciones de cada sitio. D39 el generador elige el punto de inicio, que es viable para la vida y está más o menos centrado en el mapa.

Quinta ronda (2026-12-17): D40 los atributos se heredan de padre y madre y no crecen trabajando; lo que crece es el oficio, en tres niveles (aprendiz, oficial, maestro), y la maestría abre técnicas que se duermen si nadie vivo sabe ejercerlas. D41 al principio el jugador asigna a las personas a mano y cada trabajador acarrea lo suyo; una oficina con organizador automatiza la asignación y trae los porteadores de su zona.

Sexta ronda (2026-12-22): D42 los principios de la permacultura y de la agricultura sintrópica se estudian y se aplican al juego a medio y largo plazo, en la simulación o como acciones del jugador.

**Nota sobre fuentes.** El PDF de referencias visuales (`borradores/The_Grass_Referencias_Visuales.pdf`) no se ha podido leer todavía. La sección de estética no lo incorpora.

---

## 1. Premisa y fantasía

The Grass es un colony builder de simulación ecológica, supervivencia, progresión tecnológica y exploración (B: lore 1.2). Han pasado unos 2.000 años desde el colapso de la civilización industrial. La humanidad sobrevivió, pero perdió la capacidad de mantener una sociedad tecnológica; el planeta es habitable, aunque hay grandes extensiones degradadas, áridas y erosionadas (B: lore 1.1).

Un grupo pequeño de refugiados, tras generaciones de desplazamientos, encuentra un antiguo valle fluvial semiárido donde aún mana agua y se asienta (B: lore 1.1, 5). No son científicos ni una misión de restauración. Son gente que necesita un hogar. Conservan fragmentos de conocimiento heredado: saben que existieron los metales, la electricidad y los motores, pero no tienen los medios para reproducirlos (B: lore 4.2).

El valle es, al principio, casi un erial. Solo las orillas del antiguo río, que hoy lleva un caudal mínimo, tienen humedad y algo de vida (D10, D37, B: world-generation). Los colonos descubren que su supervivencia depende de recuperar el agua, el suelo, la vegetación y la biodiversidad. La regeneración no es una misión impuesta: nace de la necesidad (B: lore 1.1, 4.3).

**Fantasía central (P):** ser el artífice de un sistema vivo. Decides dónde va el agua, qué se planta y cuánto se toma. Un valle seco vuelve a funcionar por lo que hiciste, y lo ves en el paisaje y en las generaciones que viven de él.

**El arco de la partida:** el valle abre las puertas: cada ambiente que se recupera trae materiales, plantas y oficios nuevos, y construir un sitio bonito acompaña a sobrevivir y restaurar desde el primer día (`docs/10-sistemas/arco-de-la-partida.md`).

**Idea central del lore:** el planeta no necesita volver a ser como era; necesita volver a funcionar como un sistema vivo (B: lore 13).

**Sin objetivo impuesto (D4).** El juego es un sandbox puro: no hay hitos, escenarios ni victoria. La medida del progreso no es cuánto territorio, máquinas o población tienes, sino qué clase de mundo eres capaz de sostener (B: lore 14); eso es una filosofía de diseño, no una meta que el juego compruebe. Fracasar es la extinción de la colonia (D4).

**Lo esencial del lore (D16).** Diez principios canónicos, en corto (B: lore 1.3):
1. Han pasado unos 2.000 años desde el colapso.
2. La humanidad está extremadamente dispersa.
3. El mundo no está muerto: hay ecosistemas supervivientes, muchos degradados.
4. La colonia nace por necesidad, no por un proyecto científico.
5. La tecnología antigua es conocimiento fragmentado, ruinas y restos.
6. La tecnología puede progresar mucho; en este juego, hasta la electricidad (D6).
7. La regeneración ecológica es el núcleo de la experiencia.
8. El paisaje cambia por procesos naturales y por decisiones del jugador.
9. Ninguna tecnología sustituye a la recuperación de los ecosistemas.
10. La nueva civilización no pretende repetir el modelo que causó el colapso.

La historia del mundo, las ruinas, los protagonistas y el territorio inicial en detalle siguen en `docs/00-vision/lore.md`. El valle inicial se llama el Valle de las Aguas Dormidas (B: lore 5). "Oasis" es el nombre coloquial que los colonos dan a la zona fértil junto al cauce, no un bioma ni una entidad del mapa (B: world-generation).

## 2. Pilares (candidatos)

Son candidatos. Los pilares definitivos los escribe el usuario o los propone el creative-director en `pilares.md`. Las pruebas de diseño son (P).

1. **El ecosistema es la infraestructura** (B: lore 6.1, ecology, water). Lo que la colonia puede hacer depende de agua, suelo y vegetación simulados, y lo que hace los transforma. Ajustado a D14: la vegetación cambia el suelo, el agua y el microclima local, no la lluvia regional.
   - Prueba (P): entre un indicador global y un efecto local visible en el terreno, se elige el efecto local.
2. **Condiciones, no órdenes** (B: logistics, ecology, colonist-mood, agriculture). El jugador diseña redes, zonas, prioridades e instituciones; colonos y naturaleza responden. Al principio organiza él a las personas y después construye lo que hace que se organicen solas (D41). No se ordena "que haya bosque": se crean las condiciones.
   - Prueba (P): entre dar una orden directa y crear las condiciones para que ocurra, se eligen las condiciones.
3. **Nada desaparece** (B: zone-system, agriculture, lore 12.1). Todo proceso deja subproductos con destino y toda intervención tiene consecuencias.
   - Prueba (P): entre un proceso limpio y uno que deja un subproducto aprovechable, se elige el subproducto.
4. **Conocimiento recuperado, no regalado** (B: tech-tree, lore 7). La tecnología exige práctica, material, energía e investigación; a veces, un libro hallado.
   - Prueba (P): entre desbloquear con puntos y exigir práctica, material, investigador y libro, se elige lo segundo.
5. **Una comunidad de generaciones** (B: colonist-attributes, medicine). Los colonos son individuos que nacen, aprenden, heredan y mueren (D2).
   - Prueba (P): entre un colono intercambiable y un individuo con trayectoria, se elige el individuo.

**Transversal:** el estado del mundo se ve en el mundo (B: lore 12.1.12, colonist-mood), antes que en un panel.

## 3. Bucle principal

- **Día a día (B: zone-system, agriculture).** El jugador delimita zonas, traza caminos y canales, dibuja edificios y fija prioridades y límites de stock. Al principio el jugador asigna a los colonos a edificios y zonas, y cada uno acarrea lo suyo. Con oficinas y organizadores, los colonos se asignan solos y aparecen los transportistas (D41). El jugador no mueve recursos a mano.
- **Estacional (B: agriculture, water).** Las estaciones estructuran el trabajo del campo y el balance del agua. El verano es la estación crítica. Crecidas, sequías y desbordes forman parte del año (D12).
- **Largo plazo (B: water, ecology).** Agua, humedad y salud del suelo, vegetación, cultivos y ganado, alimento y materiales, población sana, tecnología, y de nuevo más capacidad de transformar agua y suelo. La sucesión ecológica se mide en años de juego, no en días.
- **Generacional (B: colonist-attributes, medicine).** Los colonos crecen, aprenden, heredan rasgos de sus padres, envejecen y mueren. Una colonia que no cuida a sus jóvenes puede colapsar. La muerte se vincula al ecosistema por el ritual del árbol y los bosques funerarios, que son un detalle de ambiente y no la identidad del juego (D15, B: ecology, colonist-mood).
- **Tensión (B: ecology).** La industria (carbón, vapor) acelera el progreso y presiona al ecosistema: combustible que sale de talar, humo que daña la salud, calor local. No hay solución definitiva; el jugador decide continuamente cuánto industrializa y cuánto restaura. Con D14, la tensión es local: deforestar y quemar degrada el suelo, el agua, el aire y el microclima del valle, pero no cambia la lluvia regional (P).
- **Fracaso (D4).** La partida termina solo si la colonia se extingue. No hay otra condición de fin.

## 4. Sistemas núcleo

Resumen de visión. Las reglas, fórmulas y cifras van a las especificaciones por sistema.

- **Terreno y agua (B: world-generation, water).** Mapa procedural con semilla. El agua sigue la gravedad: el antiguo río, el flujo, charcas, canales, diques, pozos, cisternas, riego, molinos. Los cuerpos de agua emergen de la simulación y no son objetos de tamaño fijo. Las inundaciones y los desbordes de ríos y diques existen (D12); la contaminación del agua no (D12). No se simula física de fluidos real: un modelo simplificado y creíble (B: water, world-generation).
- **Terraformación (B: world-generation).** Allanar, excavar, elevar, terrazas y muros verticales, con trabajo de colonos. Es lenta, costosa y permanente. Las herramientas de trazado de caminos, canales y terreno son una parte fundamental del juego (B: logistics "MUY IMPORTANTE", world-generation).
- **Clima y estaciones (D14).** El clima es regional y entra como parámetro. La vegetación solo cambia el microclima local: humedad, temperatura, evaporación y viento a ras de suelo. Reforestar no cambia la lluvia. Las estaciones y el viento tienen que simularse (D7). Esto sustituye lo que decían `ecology.md` y `water.md` sobre cobertura vegetal y pluviometría.
- **Suelo y ecología (D3, B: ecology, lore 6).** Modelo híbrido: hay datos por planta o especie y de ahí se derivan parámetros de 0 a 100 por zona (humedad, salud del suelo, cobertura, biodiversidad, temperatura local). La sucesión por estratos, los viveros, el compostaje y la fauna que llega con la reforestación se apoyan en ese modelo. El detalle de qué se simula por especie y qué se deriva se concreta en la especificación de ecología.
- **Flora y fauna reales (D10).** Flora mediterránea semiárida real, con el nopal naturalizado (D23). Las especies de clima húmedo (haya, roble, aliso, morera) solo prosperan donde el agua y el microclima lo permiten: ribera, umbrías, zonas restauradas. El ecosistema tiene que merecerlas (D24). La fauna llega con la restauración: polinizadores, plagas, herbívoros y aves. Se puede cazar y pescar; los accidentes con animales son raros y no hay ataques (D29). La biodiversidad cercana mejora los cultivos; el radio de polinización lo fija la especificación (D26).
- **Zonas y producción (B: zone-system).** El jugador delimita zonas; su función emerge de las subzonas y edificios que contiene. Las zonas urbanas tienen un dominio; las zonas de explotación marcan dónde se trabaja el mundo y las explotan los edificios de trabajadores asignados (decisión del usuario, 2026-11-28). Cada proceso deja subproductos con destino. El almacenamiento es local y global.
- **Edificios (D8).** Planta libre dibujada por el jugador; el juego genera muros, tejado y aspecto. El tamaño condiciona la capacidad de trabajo (B: zone-system). Los detalles del editor y de la generación procedural se resuelven en su especificación.
- **Agricultura y ganadería (B: agriculture).** Un solo ciclo cerrado: los cultivos dependen de suelo y agua, el ganado de cultivos y pastos, y los subproductos de ambos restauran el suelo. Se puede romper el ciclo y degradarlo todo. El nopal está naturalizado en el valle y es una especie clave para empezar en suelo seco: alimento, forraje, agua y setos (D23, B: agriculture).
- **Permacultura y agricultura sintrópica (D42, medio y largo plazo).** Guían cómo evoluciona la ecología y la agricultura del juego. Se busca que la simulación reproduzca sus principios o que el jugador pueda aplicarlos:
  - **De la permacultura:** diseñar con el terreno y el agua, frenándola, repartiéndola e infiltrándola (zanjas a nivel, terrazas, pequeñas presas); que cada elemento cumpla varias funciones y cada necesidad tenga varios apoyos; cerrar ciclos, de modo que el subproducto de uno alimente a otro; ordenar el asentamiento según la frecuencia con que se atiende cada lugar; asociar plantas y animales que se ayudan.
  - **De la agricultura sintrópica:** plantar consorcios en estratos (bajo, medio, alto y emergente) pensando en la sucesión, con especies pioneras que preparan el sitio para las siguientes; mantener el suelo siempre cubierto; podar y dejar la materia en el suelo para alimentarlo; que el sistema gane fertilidad y agua con el tiempo en vez de agotarse.
  Cuáles de estos principios se simulan, cuáles son acciones del jugador y con qué detalle se estudia antes de especificarlo.
- **Cocina y nutrición (B: cooking).** La variedad de la dieta importa; la cocina transforma, no inventa. Incluye conservación y fermentación.
- **Herramientas (B: tools).** El material y el diseño definen la calidad; se gastan, se reparan y se pierden.
- **Logística (B: logistics).** Transportistas, animales de carga, carros y caminos, con el ferrocarril de vapor como tecnología avanzada. Los modos a escala del mapa global quedan fuera (sección 5).
- **Medicina y salud (B: medicine, D5, D13).** Riesgo ambiental, enfermedad y accidentes son las amenazas del juego. Prevención (dieta, higiene, hacinamiento, entorno) y atención (herboristería, enfermería, cuarentena). Las letrinas dan saneamiento sin agua: afectan a la salud por higiene local, sin simular agua contaminada (D13).
- **Energía (D7).** Humana, animal, hidráulica, viento (molinos, que exige simular el viento), vapor y carbón, y electricidad. Cada fuente tiene su coste y su impacto sobre el ecosistema. El detalle va a la especificación de energía, que hoy no existe en los borradores.
- **Progreso tecnológico (B: tech-tree, D6).** No lineal, por dominios. Los avances salen de la práctica acumulada más un investigador, y algunos requieren un libro de las ruinas. El límite de esta versión es la electricidad (D6). Los contenidos se definen por ID de texto estable (D17).
- **Ruinas (D20).** Dan material reciclable (chatarra, piedra labrada), libros que permiten investigar y, de vez en cuando, una herramienta o una semilla. Nunca tecnología que funcione.
- **Exploración (D22).** Aplazada a fases más avanzadas del desarrollo. Lo que escribiste en `exploration.md` se conserva para entonces.
- **Colonos (D2, D9).** Ver sección 6.
- **Transversal técnico.** Mundo determinista por semilla, guardado, contenido en `data/` con IDs de texto estables, y mods de datos, de recursos y de código (CLAUDE.md, D17). Esto va a `20-arquitectura/`, no aquí.

## 5. Mundo y escala

- **Mapa local, único en esta versión (D1).** Un mapa local procedural de 4 a 8 km, rectangular, con escala 1:1 en el espacio (B: world-generation). El mapa global hexagonal queda como ampliación futura, no forma parte de este juego.
- **Qué queda fuera.** Los puestos avanzados, las caravanas, los viajes por el mapa global (D1), la exploración (D22) y otros grupos humanos (D25) pasan a fases posteriores.
- **Inicio garantizado (B: world-generation, D39).** El generador elige un punto de inicio viable y más o menos centrado: terreno llano junto al cauce del antiguo río (D37), con una vegetación mínima de arranque, solo como ayuda de inicio. El arroyo y la charca ya existen al empezar; después, su recorrido y su tamaño los decide la simulación.
- **Estado inicial (D10, D37).** Casi un erial, salvo las orillas del antiguo río. El paisaje inicial debe permitir apreciar los cambios (B: lore 5.3).
- **Escala ecológica (D1, D14).** Con un mapa de 4 a 8 km y un clima regional, la lección del mapa no es "reforestar cambia el clima" sino "reforestar cambia el valle": suelo, agua, microclima y vida. La nota de `ecology.md` sobre escala del mapa queda resuelta por D14.
- **Tiempo (D18).** Estaciones, años, generaciones. Un día de juego dura 10 minutos reales a velocidad 1, con la noche acelerada y el trabajo algo reducido; una estación tiene 15 días y un año, 60. Hay pausa y cinco velocidades (0,1x, 0,25x, 1x, 5x y 50x): las lentas sirven para observar a los colonos (a 0,1x un día dura 100 minutos); a 50x un año dura unos 12 minutos y una generación, unas cinco horas. La edad avanza con el calendario. El detalle está en `partida/tiempo`.
- **Inicio configurable (D11, D19).** Al crear la partida, el jugador elige la semilla y el tamaño del mapa, dentro de 4 a 8 km. Lo demás (colonos, recursos, dureza del entorno) es fijo por ahora.

## 6. Colonos y población

- **Escala (D2).** Hasta unos cientos de colonos, cada uno simulado como individuo, con nombre, edad, familia y trayectoria. La viabilidad técnica de esa escala es una cuestión de arquitectura (→ ADR).
- **Inicio.** Un grupo pequeño: los borradores hablan de 12 colonos de entre 16 y 45 años, con atributos aleatorios (B: colonist-attributes, medicine). No es configurable por ahora (D19).
- **Núcleo de la primera versión (D9).** Atributos, habilidad base, edad y herencia. Los atributos se heredan de padre y madre y marcan lo rápido que se aprende. Lo que crece con la práctica es el oficio: aprendiz, oficial y maestro. La maestría abre técnicas, que solo se pueden ejercer mientras viva alguien con el nivel (D40).
- **Necesidades y trabajo.** Un colono necesita agua, comida, descanso, refugio y calor, y trabaja en los puestos que generan las zonas. En una zona con organizador se asigna automáticamente al puesto que mejor encaja (B: zone-system); sin organizador, lo asigna el jugador a un edificio o a una zona, y ahí se queda hasta que lo cambie (D41).
- **Ciclo de vida (B: colonist-attributes, medicine).** Infancia, adolescencia, adultez, madurez, vejez y muerte probabilística. Los niños consumen y no trabajan. Hay nacimientos y emparejamientos. La esperanza de vida es una estadística emergente de las condiciones de la colonia, no un número fijo.
- **Ánimo, tiempo libre y ocio (D30, D31).** Un ánimo básico forma parte del núcleo y se amplía por fases. Con tiempo libre y buen ánimo, los colonos decoran su entorno, buscan sitios agradables, cuidan plantas, socializan y practican formas de ocio que se van abriendo. Ganar tiempo libre es una forma de progreso. Toda actividad autónoma deja huella o lee el mundo y nunca exige atención del jugador.
- **Documentado para después (D9).** Techo genético, rasgos innatos y adquiridos, especializaciones, educación completa y escuelas, y afinidades. Siguen en `colonist-attributes.md` y `colonist-mood.md`; no son parte del núcleo inicial. Hay que decidir cuándo entran (P), ya que el pilar 5 los toca de cerca. El ánimo con decoración autónoma y los eventos sociales ya no están aquí: ver D30 y D31.
- **Muerte y duelo (D15).** Los colonos mueren y la colonia lo nota. Por cada difunto se planta un árbol en el lugar que se elija. Con el tiempo forman bosques funerarios que dan algo de ánimo y de ecología, sin más mecánica (D15, D28).

## 7. Progresión y energía

- **Punto de partida (B: lore 7.2).** Piedra, madera, fibras, cerámica, herramientas manuales, agricultura básica, construcción elemental y captación de agua.
- **Hasta la electricidad (D6).** Metalurgia, hidráulica, mecánica, vapor y electricidad. Los saltos de capacidad exigen práctica acumulada, un investigador, y a veces un libro de las ruinas (B: tech-tree). La tecnología no basta por sí sola: necesita capacidad material y energética (B: lore 7.1).
- **No lineal (B: lore 7.2).** No hay árbol lineal por edades; el jugador elige su camino.
- **Más allá de la electricidad.** La biotecnología, la ingeniería genética, la recuperación de especies extinguidas y la tecnología regenerativa avanzada (lore etapas V y VI) quedan como horizonte del lore, fuera de esta versión (D6). La única excepción (decisión del usuario, 2027-01-01) es una biotecnología sencilla de materiales: unos pocos materiales orgánicos y básicos, como alternativas más o menos ecológicas para construir. El techo es la electricidad temprana: dinamos movidas por agua, viento o vapor, líneas sencillas, luz, bombeo y talleres. A eso se suma la química básica: cal, jabón, tintes, fertilizantes simples y destilación. Sin motores de combustión ni industria química pesada (D27).
- **Energía (D7).** Humana, animal, hidráulica, viento, vapor y carbón, y electricidad. Esta lista es de la visión; la especificación define cómo funciona cada una. Los molinos de viento exigen simular el viento.
- **Dicotomía carbón y vapor (B: ecology).** El carbón y el vapor son lo más transformador y lo más dañino para el ecosistema. Alternativas como la hidráulica y el viento existen y tienen sus propios límites.
- **Conocimiento conceptual no es industrial (B: lore 4.2).** Los colonos saben que algo existió, pero no pueden fabricarlo. En el metal: lo reconocen y reutilizan la chatarra en frío, pero fundir exige investigarlo (D21). La regla vale para toda la tecnología.

## 8. Tono, estética y referencias

- **Tono (B: lore 11.1, 14).** Postapocalíptico, contemplativo, misterioso y esperanzador. No es un mundo oscuro, violento ni militarizado. El contraste es entre las huellas de una civilización desaparecida y la capacidad de la naturaleza de seguir adelante.
- **Paisaje (B: lore 11.2, D10).** Mediterráneo semiárido: ocres, naranjas, marrones, grises rocosos y un verde muy escaso, con pequeñas zonas húmedas. La recuperación introduce herbáceas, matorral, ribera, bosque abierto y humedales.
- **Arquitectura y tecnología (B: lore 7.3, 11.3, 11.4).** Orgánica y funcional. Más cercana al solarpunk que al steampunk victoriano: reparable, modular, integrada con la naturaleza. Nada de decoración mecánica sin justificación.
- **Procedural y legible.** El estado de la colonia y del ecosistema se ve en el mundo (colonos, plantas, agua). El nopal se genera de forma procedural también en lo visual (B: agriculture).
- **Referencias (CLAUDE.md).** Workers & Resources: Soviet Republic, Banished, SimCity. Lo que aporta cada una (P): de Workers & Resources, las cadenas de producción y la logística y la energía como sistema a diseñar; de Banished, la supervivencia con estaciones y una comunidad pequeña; de SimCity, la zonificación y la gestión de un asentamiento que crece.
- **Referencias visuales.** El PDF `The_Grass_Referencias_Visuales.pdf` está pendiente de lectura. La dirección de arte concreta es trabajo del art-director cuando pueda leerlo.

## 9. Lo que el juego no es

**Anti-pilares**
- Sin combate ni guerra como mecánica (D5, B: lore 12.1.11). Las amenazas son el riesgo ambiental, la enfermedad y los accidentes.
- Sin solución tecnológica que sustituya al ecosistema (B: lore 1.3.9, 12.1.10).
- Sin indicadores ecológicos globales que sustituyan a la simulación (B: lore 12.1.4). Los parámetros derivados existen por zona y se pueden consultar, pero no son el juego.
- Sin objetivo impuesto, hitos ni victoria (D4): sandbox puro.
- Sin soluciones mágicas que regeneren el ecosistema de golpe (B: lore 12.1.3, 12.4).
- Sin microgestión de colonos individuales que crezca con la colonia: lo que al principio se hace a mano se delega construyendo organización (B: colonist-mood, D41).
- Sin árbol tecnológico lineal por edades (B: lore 7).
- Sin física de fluidos real (B: water H-01).
- Sin que reforestar cambie la lluvia regional (D14).

**Fuera de alcance (por ahora)**
- Mapa global hexagonal, puestos avanzados, caravanas inter-regionales y ferrocarril entre regiones (D1; ampliación futura).
- Exploración (D22) y otros grupos humanos (D25), aplazados a fases más avanzadas del desarrollo.
- Motores de combustión e industria química pesada (D27).
- Tecnología funcional sacada de las ruinas (D20).
- Contaminación del agua (D12) y congelación del agua (B: water H-21).
- Combate, fauna hostil como mecánica y grupos agresivos (D5).
- Comercio y diplomacia (B: logistics, exploration "futuro").
- Adicciones al alcohol (B: cooking "futuro").
- Biotecnología y ciencia ficción avanzada (D6). Sí entra una biotecnología sencilla de materiales (ver «Progresión y energía», 2027-01-01).
- Minijuegos de resolución de eventos o de diplomacia (B: exploration "futuro").

**Restricciones narrativas (B: lore 12.4).** No hay misión secreta que explique la llegada al valle, ni instalación científica bajo la colonia, ni IA que dirija a los refugiados, ni organización superviviente que controle el asentamiento, ni dispositivo que regenere el planeta, ni vehículos modernos funcionales desde el inicio, ni armas de fuego como progresión habitual, ni explicación sobrenatural del colapso.

## 10. Preguntas abiertas

1. **Tiempo.** Cerrada el 2026-11-24 por el prototipo de D18 (PROCEED): ver §5.

Las preguntas 2 a 12 de la primera versión de esta propuesta se cerraron el 2026-11-20 (D19 a D29).
