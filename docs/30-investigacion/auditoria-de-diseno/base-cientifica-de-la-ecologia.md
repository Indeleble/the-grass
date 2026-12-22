---
titulo: Auditoría de diseño, fase 3. Base científica de la ecología
sistema: investigacion
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/README.md
  - docs/30-investigacion/auditoria-de-diseno/encargo.md
  - docs/30-investigacion/auditoria-de-diseno/juegos-de-referencia.md
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
---

# Base científica de la ecología

Sesión B («por fuera») de la auditoría. Es la parte científica de la fase 3 del encargo (5.1 a 5.5): qué procesos existen, cómo se recupera un ecosistema degradado, qué consecuencias tiene la intervención humana y a qué ritmo cambia un territorio. Cómo lo hace hoy el proyecto (especificaciones, código) es de la sesión A (`ecologia-en-el-proyecto.md`); la síntesis, de la sesión C. Del proyecto solo se ha leído la visión (`descripcion-del-juego.md`, `pilares.md`), para saber qué contrastar.

## Método y límites

- Búsqueda web el 2026-12-22, priorizando FAO, IPCC, UNCCD, USGS, universidades y revistas con revisión por pares. Casi todo se ha leído en los **resúmenes y extractos** que devuelve el buscador, no en el texto completo: las cifras se dan como orden de magnitud y deben comprobarse en el original antes de llevarlas a `data/`.
- Varias fuentes de restauración (UNCCD, IFAD, Mongabay) son divulgativas o de promoción de proyectos; se marcan. Lo que no encontré se dice ([UNKNOWN]).
- Ecosistema de referencia: mediterráneo semiárido con un río casi seco (D10, D37). Muchos estudios son de otras zonas secas (Sahel, suroeste de EE. UU.); se indica cuándo.
- Cada afirmación lleva una clave `[Cn]` que remite a la tabla de fuentes del final.

### Cuatro categorías (pedidas en 5.5)

| Marca | Significa |
|---|---|
| **DOC** | Fenómeno documentado por la ciencia (con fuente). |
| **SIM** | Simplificación aceptable para el juego: deja fuera detalle, pero no contradice lo documentado. |
| **HIP** | Hipótesis de diseño: puede ser verosímil, pero no está demostrado que dé un juego mejor; se valida jugando. |
| **FIC** | Mecánica ficticia: no corresponde a la realidad; aceptable si se elige a sabiendas. |

Se combinan con las etiquetas del encargo: [FACT] para lo DOC con fuente, [ANALYSIS] para la interpretación y [PROJECT] para lo que dice la visión.

---

## 5.1 Procesos naturales

Para cada proceso: lo que está documentado, lo que da decisiones al jugador y un nivel de abstracción que me parece suficiente ([ANALYSIS]; lo decide la sesión C con el usuario).

### Clima y precipitación

- [FACT] DOC. La desertificación retroalimenta el clima a escala regional por el polvo, el albedo y los cambios de vegetación y de flujos de gases (IPCC SRCCL, cap. 3) [C2]. El mismo informe prevé, con confianza media, más erosión hídrica potencial en muchas zonas secas por el cambio climático [C2].
- [FACT] DOC. Entre 1982 y 2015, el uso insostenible del suelo y el cambio climático desertificaron en torno al 6 % de las zonas secas del mundo, mientras el 41 % reverdeció (IPCC AR6, documento transversal de desiertos) [C2].
- [PROJECT] La visión fija el clima regional como parámetro y prohíbe que reforestar cambie la lluvia (D14).
- [ANALYSIS] **SIM**. Las retroalimentaciones documentadas actúan a escala regional; con un mapa de 4 a 8 km, ignorarlas es una simplificación razonable. No encontré una fuente que cuantifique el efecto de la vegetación sobre la lluvia a esa escala [UNKNOWN].

### Escorrentía e infiltración

- [FACT] DOC. Los restos vegetales sobre el suelo lo protegen del sellado y del encostramiento que causa el impacto de las gotas, y eso aumenta la infiltración y reduce la escorrentía; en un ensayo en Brasil la infiltración pasó de 20 a 45 mm/h al dejar de labrar (FAO) [C3].
- [FACT] DOC. En zonas áridas, la vegetación aumenta la infiltración bajo sus manchas y eso crea una retroalimentación positiva entre planta y agua que organiza el paisaje en manchas, rayas o laberintos («tiger bush») [C5].
- [FACT] DOC. Las técnicas tradicionales de captación (zai, medias lunas, cordones de piedra) frenan la escorrentía y retienen humedad; un proyecto en Tahoua (Níger, 1988-1995) restauró cerca de 6.000 ha de tierra muy degradada [C17]. Fuentes de UNCCD e IFAD, de proyecto, no una evaluación independiente.
- [ANALYSIS] Da decisiones: dónde se pierde el agua y dónde se queda. Es el proceso que mejor encaja con las herramientas de trazado del proyecto (terrazas, acequias, diques). Abstracción suficiente: infiltración por celda que depende de la cobertura y de la pendiente.

### Evaporación y humedad del suelo

- [FACT] DOC. Una cubierta de paja reduce la evaporación del suelo de forma muy variable: un 27 % en suelo franco y un 8 % en arenoso en un ensayo [C16]; hasta un 63 % en barbecho de verano según otro estudio citado [C16].
- [FACT] DOC. En un bosque semiárido de pino piñonero y enebro (Nuevo México), el suelo descubierto entre copas llegó a estar 10 °C más caliente que bajo las copas en verano, y se secaba más rápido [C15].
- [FACT] DOC. La capacidad de retener agua aumenta con la materia orgánica: un estudio citado por la FAO da un 3,7 % más de agua disponible por cada 1 % más de materia orgánica [C3].
- [ANALYSIS] Da decisiones: acolchar, dar sombra, plantar en la umbría. Abstracción suficiente: humedad por celda con evaporación modulada por sombra, cobertura y materia orgánica. La visión ya lo plantea como microclima local (D14).

### Agua subterránea y ribera

- [FACT] DOC. En ríos de zonas secas, el agua subterránea sostiene a la vegetación de ribera con independencia de la lluvia local; la cobertura verde cae mucho cuando el nivel freático baja de unos 5 m [C14]. La transpiración enfría la hoja de 1 a 5 °C [C14]. En una ribera semiárida, el calor latente de verano duplicaba el de la ladera [C14].
- [FACT] DOC. Los cauces se secan durante el día cuando la evapotranspiración supera a la entrada de agua subterránea [C14].
- [PROJECT] La visión: las especies húmedas solo prosperan donde el agua y el microclima lo permiten (D24).
- [ANALYSIS] **DOC** para D24. El umbral de unos 5 m de profundidad del agua es un parámetro que el jugador podría leer (y alterar con pozos). [UNKNOWN] si la visión prevé agua subterránea: lo comprueba la sesión A.

### Erosión y sedimentación

- [FACT] DOC. El suelo se forma muy despacio: menos de 0,25 mm al año en climas secos y fríos y más de 1,5 mm en húmedos y cálidos; 1 mm al año equivale a unas 12 t/ha (FAO) [C4]. Los programas de conservación toleran pérdidas de 5 a 12 t/ha al año (unos 0,4 a 1 mm), por encima de lo que se forma en muchos sitios [C4].
- [FACT] DOC. Las crecidas depositan sedimento con nutrientes en la llanura de inundación, y las presas y los diques lo retienen; menos crecidas y menos sedimento aguas abajo pueden frenar la acumulación de nutrientes y de materia orgánica en el suelo [C29].
- [ANALYSIS] Da decisiones fuertes: talar una ladera la erosiona y aterra lo de abajo; un dique protege y empobrece la vega. Encaja con «nada desaparece» (pilar 3): el suelo que se va llega a otro sitio. Abstracción suficiente: transporte de suelo de celda a celda según la escorrentía, la pendiente y la cobertura.

### Composición del suelo, materia orgánica y fertilidad

- [FACT] DOC. Las leguminosas fijan nitrógeno: trébol y veza usados como abono verde aportan de 50 a 370 kg de N por hectárea en sistemas anuales [C28]; otras revisiones dan de 20 a 300 kg/ha al año según especie, clima y manejo [C28].
- [FACT] DOC. El carbono orgánico del suelo se recupera más despacio de lo que se pierde, y la restauración solo recupera una parte de lo perdido en plazos parecidos [C27]. La mayor parte de lo que se recupera llega en la primera fase [C27].
- [ANALYSIS] Da decisiones: rotar, abonar con estiércol o compost, dejar en barbecho. Manor Lords y Farthest Frontier ya juegan con ello (ver `juegos-de-referencia.md`). Abstracción suficiente: materia orgánica y nitrógeno como dos valores por celda, con la textura del sustrato como dato fijo. **SIM**.

### Costras biológicas del suelo

- [FACT] DOC. Las costras de cianobacterias, líquenes y musgos reducen casi siempre la pérdida de sedimento; su efecto sobre la infiltración depende del clima: la reducen en zonas hiperáridas y la aumentan en las semiáridas frías (Belnap, USGS) [C11].
- [FACT] DOC. Su recuperación natural va de menos de 3 años (cianobacterias) a siglos o más (líquenes tras el paso de tanques); los estudios recientes ven recuperaciones más rápidas con intervención [C11].
- [ANALYSIS] Es el primer estrato vivo de un erial. Puede ser invisible para el jugador salvo por el color del suelo; candidato a **SIM** (efecto en erosión sin especie propia).

### Sucesión ecológica

- [FACT] DOC. En campos abandonados del sureste semiárido español (cronosecuencia de 1 a 60 años), la sucesión natural **no llega a bosque** en las condiciones semiáridas estudiadas [C9]. En el interior peninsular, la regeneración natural del bosque es lenta: 2 encinas (*Quercus ilex*) por hectárea y año en campos abandonados tras 46 años (Nava del Conejo, Valdepeñas) [C10]. Con setos plantados sube a 22,7 por hectárea y año, y con posaderos vallados hasta 224 [C10]: apoya la regeneración asistida.
- [FACT] DOC. En el Mediterráneo, la secuencia habitual pasa por pastos anuales, pastos perennes y matorral [C9].
- [PROJECT] La visión: sucesión por estratos medida en años de juego (desc §3, §4).
- [ANALYSIS] **DOC** la secuencia; los plazos reales son de décadas. Que un erial semiárido llegue a bosque **sin ayuda** contradice lo documentado: el bosque necesita agua extra (ribera, umbría, captación). Eso refuerza D24 y da al jugador un papel claro.

### Biodiversidad e interacciones entre especies

- [FACT] DOC. Facilitación: en ambientes mediterráneos con estrés, los arbustos protegen a las plántulas de árboles («plantas nodriza»); quitar el matorral antes de reforestar no es apropiado allí (metaanálisis de *Ecological Applications*, 2004) [C8]. El efecto se mueve entre facilitación y competencia según el estrés [C8].
- [FACT] DOC. Polinización: la visita de polinizadores a los cultivos cae a la mitad a unos 0,6 km del hábitat natural, y la riqueza de especies a unos 1,5 km (23 estudios, 16 cultivos) [C21]. A 1 km de aislamiento, el cuajado de frutos baja de media un 16 % [C21]. La relación con el rendimiento es menos clara que con la visita [C21].
- [FACT] DOC. Dispersión: los posaderos para aves aumentan la lluvia de semillas en tierras degradadas, también en campos abandonados mediterráneos; el establecimiento de plántulas que sigue es más dudoso, y con especies invasoras cerca, los posaderos también las traen [C20].
- [FACT] DOC. Resistencia: en 46 experimentos de pastizal, las comunidades de una o dos especies cambiaron su productividad en torno al 50 % durante sequías o lluvias extremas, frente a un 25 % las de 16 a 32 especies; la diversidad no aceleró la recuperación posterior [C22].
- [PROJECT] La visión: la biodiversidad cercana mejora los cultivos, con un radio que fija la especificación (D26); la fauna llega con la restauración (desc §4).
- [ANALYSIS] **DOC** las tres ideas. Las cifras de distancia de [C21] son una base para el radio de D26. La diversidad como **seguro contra la sequía** (no como bonificación de rendimiento) es la forma más fiel y da una decisión: monocultivo productivo frente a mezcla estable.

### Microclima

- [FACT] DOC. Sombra de copa: hasta 10 °C menos en el suelo en verano y menos evaporación [C15]. Transpiración de ribera: hoja de 1 a 5 °C más fría [C14].
- [ANALYSIS] **DOC** la dirección del efecto y su escala local; es justo lo que D14 permite. Las cifras varían mucho según el sitio.

### Umbrales y cambios bruscos

- [FACT] DOC. Las zonas secas sufren cambios bruscos al aumentar la aridez: en 20 atributos de ecosistemas de todo el mundo, la productividad, la fertilidad del suelo y la cobertura y riqueza de plantas caen bruscamente en tres umbrales sucesivos de aridez (Berdugo et al., *Science*, 2020) [C7].
- [FACT] DOC. En tres ecosistemas áridos mediterráneos (España, Grecia y Marruecos), el tamaño de las manchas de vegetación sigue una ley de potencia que se pierde con el pastoreo; la estructura de manchas podría avisar de una desertificación inminente (Kéfi et al., *Nature*, 2007) [C6], [C5].
- [HIP] DEBATIDO. Podría ser lo más importante para el juego: **el estado del suelo se leería en el dibujo de la vegetación**. Kéfi 2007 lo propone solo como posible señal de aviso, y según un comentario que encontré (no verificado en el original), trabajos posteriores (Maestre y Escudero 2009) ven en la cobertura total un mejor predictor del funcionamiento que el patrón espacial. No hay consenso para adoptar el patrón de manchas como lenguaje visual principal; la cobertura total es la alternativa a valorar. Como estado visible sin panel cumpliría el principio transversal.

---

## 5.2 Recuperación ecológica

### Lo documentado

| Aspecto | Qué se sabe | Fuente |
|---|---|---|
| Especies pioneras y nodrizas | Los arbustos facilitan la entrada de árboles en ambientes mediterráneos con estrés. | [C8] |
| Cobertura vegetal | La cobertura aumenta la infiltración bajo las manchas; la vegetación se autoorganiza en manchas. | [C5] |
| Regeneración del suelo | El suelo se forma a fracciones de milímetro al año; la materia orgánica se recupera más despacio de lo que se pierde. | [C4], [C27] |
| Retención de humedad | Más materia orgánica, más agua disponible; acolchado y sombra reducen la evaporación. | [C3], [C15], [C16] |
| Nutrientes | Leguminosas y abono verde aportan nitrógeno; las crecidas aportan sedimento fértil. | [C28], [C29] |
| Diversidad | Más diversidad, más resistencia a extremos climáticos. | [C22] |
| Vegetación y fauna | Las aves que llegan traen semillas; los polinizadores dependen de la distancia al hábitat. | [C20], [C21] |
| Resiliencia | Hay umbrales: pasado uno, recuperar exige más que volver a la situación previa. | [C6], [C7] |
| Natural frente a humana | En zona semiárida, la sucesión natural no llega a bosque. La regeneración natural asistida en Níger cubrió unos 5 millones de ha, sobre todo a partir de tocones (en torno al 95 % de los árboles), según fuentes de UNCCD y una entrevista divulgativa. Las reforestaciones mediterráneas fallan sobre todo por la sequía tras plantar: supervivencias por debajo del 20 % en cotas bajas en un estudio. | [C9], [C18], [C32] |
| Marco de práctica | Los estándares internacionales de restauración (SER, 2019) miden el avance frente a un ecosistema de referencia con una «rueda de recuperación» de varios atributos, no con un único valor. | [C19] |
| Escala | UNCCD calcula que hasta un 40 % de la tierra del planeta está degradada; su escenario de restauración se apoya en agroforestería, manejo del pastoreo y regeneración natural asistida. | [C1] |

### Estrategias de restauración que la ciencia sostiene

[ANALYSIS] No son propuestas de diseño (eso es de la sesión C): son las técnicas reales que podrían dar estrategias distintas al jugador, cada una con su coste.

| Estrategia | Qué hace en la realidad | Coste o límite documentado | Fuente |
|---|---|---|---|
| Captación de agua (zai, medias lunas, cordones, terrazas) | Retiene escorrentía y humedad | Trabajo; las terrazas abandonadas se derrumban y abren cárcavas | [C17], [C26] |
| Plantas nodriza | Protegen plántulas | Pasan de facilitar a competir según el estrés | [C8] |
| Regeneración natural asistida | Protege lo que rebrota (tocones, semillas) | Depende de que quede banco de tocones o de semillas | [C18] |
| Posaderos y llegada de fauna | Traen semillas | Pocas plántulas sobreviven; también traen invasoras | [C20] |
| Acolchado y materia orgánica | Menos evaporación, más retención | Material que sale de otro sitio (paja, restos) | [C3], [C16] |
| Leguminosas y barbecho | Nitrógeno y recuperación del suelo | Tiempo sin cosecha | [C28] |
| Plantación directa de árboles | Bosque más rápido donde hay agua | Mortalidad alta por sequía tras plantar en zona seca | [C32] |
| Manejo del pastoreo | Evita la fragmentación de manchas | El efecto del pastoreo cambia con el clima | [C6], [C25] |

[ANALYSIS] Que haya varias técnicas reales con costes distintos es lo que permite «diferentes estrategias de restauración» (5.2 del encargo) sin inventar nada.

---

## 5.3 Consecuencias de la intervención humana

| Intervención | Consecuencia documentada | Fuente | Encaje con la visión [PROJECT] |
|---|---|---|---|
| Agricultura intensiva | Pérdida de materia orgánica; la erosión supera a la formación del suelo; la rotación y el abono verde la compensan en parte. | [C4], [C27], [C28] | Ciclo agrícola que se puede romper (desc §4). |
| Riego | En zonas secas, cerca de la mitad del regadío tiene algún grado de salinización; sin drenaje sube el nivel freático y se encharca y saliniza el suelo; el nivel freático debe quedar al menos a unos 2 m (FAO). | [C23] | [UNKNOWN] La visión no menciona la sal. Es un coste del riego documentado y local. |
| Ganadería | El sobrepastoreo fragmenta las manchas de vegetación y se asocia al avance del matorral; su efecto cambia con el clima: mayormente positivo en zonas secas frías y negativo en las cálidas. | [C6], [C25] | Ganado ligado a pastos y cultivos (desc §4). |
| Tala y carbón vegetal | La producción no regulada de carbón vegetal causa deforestación y degradación; la FAO admite que sus estadísticas de leña son casi todas estimadas. | [C30] | Leña y carbón vegetal como único combustible (D35). |
| Minería | En residuos mineros, la vegetación se ve en años pero el suelo funcional y el bosque tardan décadas; los plazos legales de cierre (menos de 10 años en Australia) se quedan cortos. | [C31] | [UNKNOWN] La visión no describe la minería. |
| Extracción de agua | Si el nivel freático baja de unos 5 m, la ribera pierde cobertura; el cauce se seca cuando la evapotranspiración supera la entrada de agua subterránea. | [C14] | Pozos y cisternas (desc §4). |
| Construcción y terrazas | Más de la mitad de los campos abandonados estudiados en una cuenca semiárida española tenían erosión moderada a grave; las terrazas abandonadas se derrumban y abren cárcavas. | [C26] | Terrazas permanentes (desc §4). |
| Industria y humo | [UNKNOWN] No busqué ni encontré fuentes sobre el efecto local del humo de hornos de leña en la vegetación o la salud. | — | Humo y polvo locales (D32). |
| Contaminación del agua | Fuera de alcance por decisión (D12). | — | D12, D13. |
| Incendios | En el Mediterráneo, las plantas se recuperan rebrotando o germinando de un banco de semillas resistente al fuego; los incendios muy seguidos impiden que las germinadoras rehagan su banco; las grandes plantaciones de pino son homogéneas, inflamables y se han perdido por el fuego. | [C24] | [UNKNOWN] La visión no menciona el fuego. |
| Introducción de especies | *Opuntia ficus-indica* está naturalizada en 26 países [C12]. Sus formas espinosas son invasoras declaradas en Sudáfrica, controladas tras 70 años de lucha biológica; Portugal la incluye como invasora [C13]. En España, *Opuntia stricta* está en el Catálogo de especies exóticas invasoras, y una fuente balear incluye *O. maxima* y *O. dillenii* [C13]. La ficha del MITECO de *O. maxima* (catálogo nacional, RD 630/2013) da *O. ficus-indica* como sinónimo y la describe como ampliamente naturalizada en las provincias mediterráneas [C13]: el nopal de D23 es, con ese nombre, una exótica invasora del catálogo español. La cochinilla *Dactylopius opuntiae* ataca a la chumbera en España [C13]. | [C12], [C13] | El nopal naturalizado como especie clave (D23). |

[ANALYSIS] Dos observaciones para la sesión C:
1. **El nopal tiene base sólida como planta de arranque** en suelo seco: metabolismo CAM, que abre los estomas de noche; buena eficiencia en el uso del agua; forraje en zonas secas; tolera suelos degradados; sus palas almacenan hasta 180 t de agua por hectárea (FAO) [C12]. También tiene una cara documentada que la visión no recoge: **invasora** en varios países y con una plaga activa en España [C13]. Puede ser una tensión jugable (planta salvadora que se extiende), no solo un dato. [FACT] DOC. *O. maxima* es sinónimo de *O. ficus-indica* según la ficha del MITECO [C13]: la especie clave de D23 figura en el catálogo español de invasoras.
2. **Riego, salinización y fuego** son consecuencias documentadas, locales y visibles que la visión no menciona. Si el proyecto las descarta, conviene que sea una decisión escrita, como D12.

---

## 5.4 Progresión ecológica

El encargo pide cambios visibles, graduales, persistentes, funcionales, interconectados y comprensibles. Qué dice la ciencia de cada rasgo:

| Rasgo | Base documentada | Fuente | Lectura para el juego [ANALYSIS] |
|---|---|---|---|
| Visible | La vegetación árida se organiza en manchas cuya forma y tamaño cambian con el estado del sistema. | [C5], [C6] | [HIP] DEBATIDO: el dibujo de las manchas como indicador, sin panel; la cobertura total compite como predictor (ver «Umbrales»). |
| Gradual | La materia orgánica, el suelo y la sucesión cambian en décadas; las costras, de años a siglos. | [C4], [C9], [C11], [C27] | Hace falta comprimir el tiempo (ver abajo). |
| Persistente | Hay umbrales y cambios bruscos: cruzado uno, volver atrás cuesta más que haber llegado. | [C6], [C7] | La degradación deja memoria; la restauración también. |
| Funcional | Cobertura → infiltración → humedad → más cobertura; diversidad → resistencia a la sequía. | [C5], [C22] | Cada mejora cambia lo que se puede hacer, no solo un número. |
| Interconectado | Agua subterránea, ribera, microclima, suelo, polinización y dispersión dependen unos de otros. | [C14], [C15], [C20], [C21] | Los efectos cruzan sistemas y distancias (la ladera talada aterra la vega). |
| Comprensible | Los estándares de restauración miden con varios atributos frente a una referencia, no con una nota única. | [C19] | Se puede enseñar el estado por atributos (agua, suelo, cobertura, fauna) sin barra global, como pide el anti-pilar. |

### Escalas de tiempo reales

| Proceso | Ritmo documentado | Fuente |
|---|---|---|
| Formación de suelo | De menos de 0,25 a más de 1,5 mm al año | [C4] |
| Costra biológica | De menos de 3 años a siglos | [C11] |
| Carbono orgánico del suelo | Se recupera más despacio de lo que se pierde, y sobre todo en la primera fase | [C27] |
| Sucesión en campo abandonado semiárido | 60 años sin llegar a bosque | [C9] |
| Encinas en campo abandonado (interior) | 2 por hectárea y año (22,7 con setos; hasta 224 con posaderos) | [C10] |
| Suelo en residuos mineros | Vegetación en años; suelo funcional en décadas | [C31] |
| Regeneración natural asistida (Níger) | Millones de hectáreas en unas dos décadas, según UNCCD | [C18] |

[PROJECT] La visión: un año de juego dura 60 días y a 50x dura unos 12 minutos; una generación, unas cinco horas (desc §5).
[ANALYSIS] **FIC consciente.** Los procesos reales de décadas tendrán que ir más rápido que el calendario del juego, o la restauración no se verá en una partida. Es aceptable si la **proporción** entre procesos se mantiene (el suelo más lento que la cobertura, la cobertura más lenta que la humedad), porque eso da el orden de decisiones correcto. [UNKNOWN] Cuánto se comprime cada proceso en el proyecto: lo comprueba la sesión A.

---

## 5.5 Evaluación científica de lo que promete la visión

| Idea de la visión [PROJECT] | Categoría | Motivo y fuente |
|---|---|---|
| La vegetación cambia suelo, agua y microclima locales (pilar 1, D14) | DOC | Infiltración bajo manchas [C5]; sombra y temperatura del suelo [C15]; transpiración [C14]. |
| Reforestar no cambia la lluvia regional (D14) | SIM | Las retroalimentaciones vegetación-clima son regionales [C2]; a 4-8 km es razonable ignorarlas. |
| Especies húmedas solo con agua y microclima (D24) | DOC | Ribera ligada al nivel freático [C14]; sin agua extra, la sucesión semiárida no llega a bosque [C9]. |
| Nopal naturalizado, especie clave en suelo seco (D23) | DOC con matiz | CAM, eficiencia en el uso del agua, forraje [C12]; invasor en varios países y con plaga en España [C13]; *O. maxima* = *O. ficus-indica*, exótica invasora del catálogo español (MITECO) [C13]. |
| Sucesión por estratos (desc §4) | DOC | Pastos, matorral y después arbolado si hay agua [C9]; nodrizas [C8]. |
| Sucesión en años de juego (desc §3) | FIC consciente | Los ritmos reales son de décadas [C9], [C10]. |
| Biodiversidad cercana mejora cultivos con un radio (D26) | DOC | Caída de la visita a la mitad a unos 0,6 km [C21]. |
| Fauna que llega con la restauración (desc §4) | DOC | Aves y lluvia de semillas [C20]. Que la fauna «aparezca» al alcanzar cierta restauración sería SIM. |
| Parámetros de 0 a 100 por zona derivados de las plantas (D3) | SIM | La práctica de restauración mide por atributos frente a una referencia [C19]; la escala de 0 a 100 es convención. |
| Ciclo agricultura-ganado-suelo que se puede romper (desc §4) | DOC | Leguminosas y barbecho [C28]; sobrepastoreo y fragmentación [C6], [C25]. |
| Talar la ladera aumenta la erosión abajo (pilares, «Cumple») | DOC | Cobertura e infiltración [C3], [C5]; la erosión supera a la formación del suelo [C4]. |
| Un dique retiene agua arriba y seca lo de abajo (pilar 3) | DOC | Presas que retienen sedimento y reducen las crecidas fértiles [C29]. |
| Carbón y vapor, lo más dañino (desc §7) | DOC para el carbón vegetal | Carbón vegetal no regulado y deforestación [C30]. |
| Bosques funerarios con algo de ecología (D28) | SIM | Un árbol vivo tiene los efectos locales de cualquier árbol; el efecto ecológico de los árboles que viven viene de D28 («algo de ecología»); D36 solo fija que el árbol se elige entre especies viables, puede morir y se replanta. [ANALYSIS] Inferencia mía: unir ambos. |
| Sin soluciones mágicas (anti-pilar) | DOC | La restauración real es lenta, parcial y con fracasos [C27], [C32]. |
| Tecnología que no cierra el balance de agua o suelo sin ecosistema (D34) | DOC | El riego sin drenaje saliniza [C23]; los fertilizantes no reponen la materia orgánica [C27] (inferencia mía a partir de esas fuentes). |
| Hay umbrales y la degradación tiene memoria | DOC, **no está en la visión** | [C6], [C7]. Se señala como oportunidad; lo valora la sesión C. |

### Lo que la ciencia sostiene y la visión no recoge

[ANALYSIS] Solo como insumo para la sesión C:
- **Umbrales y cambios bruscos** con memoria [C6], [C7].
- **Dibujo de manchas** como estado visible [C5], [C6] (debatido: la cobertura total puede predecir mejor).
- **Salinización por riego sin drenaje** [C23].
- **Fuego** como perturbación mediterránea con dos estrategias de recuperación [C24].
- **Nopal invasor y cochinilla** [C13].
- **Agua subterránea** como sostén de la ribera, con un umbral de profundidad legible [C14].
- **Fracaso de plantar en seco**: la regeneración natural asistida y las nodrizas funcionan donde la plantación directa falla [C8], [C18], [C32].

## Preguntas abiertas

No se plantean al usuario desde aquí; las recoge la sesión C. Se dejan anotadas:
1. [Cerrada] *O. maxima* = *O. ficus-indica* según la ficha del MITECO [C13]; lo que queda a la sesión C es la tensión jugable de D23 (planta salvadora e invasora).
2. [UNKNOWN] El efecto local del humo de hornos de leña sobre la vegetación o la salud (D32): no busqué fuentes.
3. [UNKNOWN] El efecto de la vegetación sobre la lluvia a escalas de 4 a 8 km: no encontré fuentes.

## Fuentes

Consulta de todas: 2026-12-22. «n. v.» = no visto en el resultado. Salvo que se diga, se ha visto el resumen o el extracto, no el texto completo.

| Clave | Título | Autor u organización | Fecha | URL |
|---|---|---|---|---|
| C1 | Chronic land degradation: UN offers stark warnings and practical remedies in Global Land Outlook 2 | UNCCD | 2022 | https://www.unccd.int/index%2Ephp/news-stories/press-releases/chronic-land-degradation-un-offers-stark-warnings-and-practical |
| C2 | Climate Change and Land (SRCCL), capítulo 3: Desertification; AR6 WGII, Cross-Chapter Paper 3: Deserts, semi-arid areas and desertification | IPCC | 2019; 2022 | https://www.ipcc.ch/site/assets/uploads/sites/4/2020/05/Chapter-3_FINAL.pdf · https://ipcc.ch/report/ar6/wg2/chapter/ccp3 |
| C3 | The importance of soil organic matter (cap. sobre agua del suelo) | FAO | n. v. | https://www.fao.org/4/a0100e/a0100e08.htm |
| C4 | Land evaluation: soil formation and tolerable loss (T0733E); Soil erosion and agricultural sustainability | FAO; Montgomery, PNAS (PMC) | n. v.; 2007 | https://www.fao.org/3/t0733e/T0733E06.htm · https://pmc.ncbi.nlm.nih.gov/articles/PMC1948917 |
| C5 | Self-organized patchiness and catastrophic shifts in ecosystems | Rietkerk, Dekker, de Ruiter, van de Koppel, *Science* 305 | 2004 | https://www.math.utah.edu/~golden/resources/sarah/08_2004_rietkerk.pdf |
| C6 | Spatial vegetation patterns and imminent desertification in Mediterranean arid ecosystems | Kéfi, Rietkerk, Alados et al., *Nature* 449: 213-217 | 2007 | https://ideas.repec.org/a/nat/nature/v449y2007i7159d10.1038_nature06111.html |
| C7 | Global ecosystem thresholds driven by aridity | Berdugo et al. (Maestre, último autor), *Science* 367: 787-790 | 2020 | https://repositori.upf.edu/items/6896c78f-6cb9-4f69-a424-9c895ec10b9c |
| C8 | Applying plant facilitation to forest restoration (metaanálisis) | Gómez-Aparicio, Zamora, Gómez, Hódar, Castro y Baraza, *Ecol. Appl.* 14(4): 1128-1138, DOI 10.1890/03-5084 | 2004 | https://ecologia.ugr.es/sites/dpto/ecologia/public/inline-images/Applying-plant-facilitation.pdf |
| C9 | Old-field succession in semi-arid SE Spain; The dry side (capítulo) | Bonet y Pausas, *Plant Ecology* | 2004; 2007 | https://www.uv.es/jgpausas/papers/BonetPausas2004PlEcol.pdf · https://www.uv.es/jgpausas/papers/BonetPausas2007_theDrySide.pdf |
| C10 | Regeneración natural en cultivos abandonados de la Meseta (título n. v.) | *European Journal of Forest Research* | 2025 | https://link.springer.com/article/10.1007/s10342-025-01816-y |
| C11 | The potential roles of biological soil crusts in dryland hydrologic cycles; Navigating the possibilities and pitfalls of biocrust recovery in a changing climate; estudio de *Frontiers in Microbiology* | Belnap (USGS); USGS / *American Journal of Botany*; *Frontiers* | 2006; 2025; 2023 | https://pubs.usgs.gov/publication/70028986 · https://www.usgs.gov/publications/navigating-possibilities-and-pitfalls-biocrust-recovery-a-changing-climate · https://www.frontiersin.org/journals/microbiology/articles/10.3389/fmicb.2023.1184065/epub |
| C12 | Crop ecology, cultivation and uses of cactus pear (I7628); capítulo sobre *Opuntia* (Y2808E); Cactus pear deserves a place on the menu | FAO e ICARDA; FAO | 2017; n. v.; n. v. | https://www.fao.org/3/i7628ar/i7628ar.pdf · https://www.fao.org/4/Y2808E/y2808e06.htm · https://www.fao.org/newsroom/story/Cactus-pear-deserves-a-place-on-the-menu/en |
| C13 | Revisión sobre control biológico de *Opuntia* (PMC9736447); ficha de *Opuntia ficus-indica* (Portugal); ficha de *Opuntia stricta*; normativa de flora (Baleares); cochinilla silvestre en España | *PMC* (2022); invasoras.pt; MITECO; Govern de les Illes Balears; Universidad Complutense | 2022; n. v.; 2013; n. v.; n. v. | https://pmc.ncbi.nlm.nih.gov/articles/PMC9736447 · https://invasoras.pt/en/node/25584 · https://www.miteco.gob.es:443/content/dam/miteco/es/biodiversidad/temas/conservacion-de-especies/opuntia_stricta_2013_tcm30-69847.pdf · https://www.miteco.gob.es/content/dam/miteco/es/biodiversidad/temas/conservacion-de-especies/opuntia_maxima_2013_tcm30-69846_v2_tcm30-69846.pdf · https://caib.es/sites/proteccioespecies/ca/normativa_flora_resum-53621/ · https://revistas.ucm.es/index.php/AGUC/en/article/view/60474 |
| C14 | Water, energy, and carbon fluxes in dryland riparian ecosystems (tesis); Groundwater regulates interannual variations in evapotranspiration in a riparian semiarid ecosystem | eScholarship (Universidad de California); Missik et al., PNNL | n. v.; 2021 | https://escholarship.org/uc/item/34s146f3 · https://www.pnnl.gov/publications/groundwater-regulates-interannual-variations-evapotranspiration-riparian-semiarid |
| C15 | Effects of woody plants on microclimate in a semiarid woodland | *International Journal of Plant Sciences* (autores n. v.) | n. v. | https://www.journals.uchicago.edu/doi/10.1086/314083 |
| C16 | Estudio de acolchado con nivel freático salino; estudio de *Scientific Reports* sobre trigo de secano | *Hydrology Research*; *Scientific Reports* | 2020; n. v. | https://doaj.org/article/593bdf80a7aa4353bed22a40d0826935 · https://link.springer.com/article/10.1038/srep10725 |
| C17 | Experiencia de captación en Níger (Hassane); Zougmoré et al. sobre prácticas climáticamente inteligentes; To green the Sahel we need big plans and small actions | UNCCD; *Agriculture & Food Security*; IFAD | n. v.; 2014; n. v. | https://www.unccd.int/sites/default/files/library/103_looseleaf_1-2-Hassane.pdf · https://agricultureandfoodsecurity.biomedcentral.com/track/pdf/10.1186/2048-7010-3-16 · https://www.ifad.org/en/w/rural-voices/to-green-the-sahel-we-need-big-plans-and-small-actions |
| C18 | Regeneración en Níger (Toudou); Farmer managed natural regeneration: the fastest way to restore trees to degraded landscapes | UNCCD; Mongabay (divulgativo) | n. v.; 2018 | https://www.unccd.int/sites/default/files/library/101_looseleaf_1-9-Toudou.pdf · https://news.mongabay.com/2018/06/farmer-managed-natural-regeneration-the-fastest-way-to-restore-trees-to-degraded-landscapes/ |
| C19 | International principles and standards for the practice of ecological restoration, 2.ª ed. | Gann, McDonald, Walder et al., Society for Ecological Restoration | 2019 | https://www.unccd.int/sites/default/files/library/1253_standards_2nd_ed_complete_en.pdf |
| C20 | Revisión sistemática sobre posaderos (PMC12166613); La Mantia et al. en *Restoration Ecology*; Freitas et al. en *Web Ecology* | *PMC*; Universidad de Palermo; Copernicus | n. v.; 2019; 2022 | https://pmc.ncbi.nlm.nih.gov/articles/PMC12166613/ · https://iris.unipa.it/retrieve/handle/10447/388231/802796/2019_La%20Mantia_et_al-Restoration_Ecology.pdf · https://we.copernicus.org/articles/22/59/2022/ |
| C21 | Landscape effects on crop pollination services: are there general patterns?; Garibaldi et al. | Ricketts et al., *Ecology Letters*; Garibaldi et al., *Ecology Letters* | 2008; 2011 | https://centaur.reading.ac.uk/9111/ · https://www.uvm.edu/~gundiee/pubpdfs/Garibaldi_2011_Ecology_Letters.pdf |
| C22 | Biodiversity increases the resistance of ecosystem productivity to climate extremes | Isbell et al., *Nature* 526: 574-577 | 2015 | https://www.doi.org/10.1038/NATURE15374 |
| C23 | Documentos de la FAO sobre drenaje y salinización del regadío | FAO | hacia 2000 (según el resultado) | https://www.fao.org/3/x5871e/x5871e02.htm · https://www.fao.org/3/y4263e/y4263e04.htm |
| C24 | Modelo de rebrote y germinación (*New Phytologist*); Lloret et al. en *Plant Ecology*; Pausas et al. sobre pinares mediterráneos | Pausas y Keeley; Lloret et al.; Pausas et al. | 2014; 2003; 2004 | https://www.uv.es/jgpausas/papers/Pausas-Keeley-2014-NewPhytol_resprouting-seeding-model.pdf · https://www.uv.es/jgpausas/papers/Lloret2003PlEcol167.pdf · https://www.uv.es/jgpausas/papers/Pausas2004PlEcol171medpine.pdf |
| C25 | A synthetic review of feedbacks and drivers of shrub–grass interaction in the process of grassland shrub encroachment; Overgrazing is threatening global drylands, study finds | *PMC*; UNSW (nota sobre un estudio de *Science*) | n. v.; 2022 | https://www.ncbi.nlm.nih.gov/pmc/articles/PMC11858901/ · https://www.unsw.edu.au/newsroom/news/2022/11/overgrazing-is-threatening-global-drylands--study-finds |
| C26 | Erosion and terrace failure due to agricultural land abandonment in a semi-arid environment; Llena et al. en *Geoderma* | *Earth Surface Processes and Landforms*; *Geoderma* | 2008; 2024 | https://dare.uva.nl/id/93bfd4c5-0836-452c-bae0-3bfccc07f346 · https://doaj.org/article/a6d312cee1744a87bf6aa3aa94580e13 |
| C27 | Metaanálisis de segundo orden sobre carbono del suelo en ecosistemas restaurados; metaanálisis de *Nature Communications* | Ascenzi et al. (TNO); *Nature Communications* | 2025; 2023 | https://publications.tno.nl/publication/34643762/yrcpx76L/ascenzi-2025-increased.pdf · https://www.nature.com/articles/s41467-023-39338-z |
| C28 | Metaanálisis sobre abono verde (*Agriculture, Ecosystems & Environment* 112); revisión de *Frontiers in Sustainable Food Systems* | USDA ARS; *Frontiers* | 2006; 2021 | https://ars.usda.gov/ARSUserFiles/21904/Others%20PDFs/Agric%20Ecosyst%20Env%20112p58.pdf · https://www.frontiersin.org/articles/10.3389/fsufs.2021.767998/pdf |
| C29 | Nutrient supply to floodplains; Hupp et al., floodplain alteration | Penn State (EARTH 111); USGS | n. v.; 2009 | https://courses.ems.psu.edu/earth111/node/823 · https://water.usgs.gov/nrp/jharvey/pdf/Hupp_etal_2009_floodplain_alteration.pdf |
| C30 | Wood energy (módulo de gestión forestal sostenible); estudio sobre producción mundial de carbón vegetal | FAO; *PMC* | n. v. | https://www.fao.org/sustainable-forest-management-toolbox/modules/wood-energy/3/en · https://pmc.ncbi.nlm.nih.gov/articles/PMC12264136 |
| C31 | Tailings trees: mine site restoration needs time; revisión sobre revegetación de residuos mineros | Curtin University; *PMC* | n. v. | https://www.curtin.edu.au/news/media-release/tailings-trees-mine-site-restoration-needs-time/ · https://pmc.ncbi.nlm.nih.gov/articles/PMC3394655 |
| C32 | Assessing reforestation failure at the project scale; estudio sobre pino laricio en *Trees* | Campo y Orenga, Universitat Politècnica de València; *Trees* | 2021; 2022 | https://riunet.upv.es/bitstream/handle/10251/183575/CampoSegura-OrengaBautista%20-%20Assessing%20reforestation%20failure%20at%20the%20project%20scale%20The%20margin%20for%20....pdf?sequence=3 · https://link.springer.com/article/10.1007/s00468-021-02184-x |

**No leído:** textos completos (solo resúmenes y extractos del buscador); el informe GLO3 de UNCCD (2026), que apareció pero no se abrió; el *Status of the World's Soil Resources* de la FAO, que no apareció.
