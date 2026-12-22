---
titulo: La ecología en el proyecto (auditoría de diseño, sesión A)
sistema: investigacion
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/interacciones-entre-sistemas.md
  - docs/30-investigacion/auditoria-de-diseno/auditoria-de-jugabilidad.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/mundo/suelo/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
---

# La ecología en el proyecto

Parte de proyecto de la fase 3 del [encargo](encargo.md): qué procesos ecológicos tiene The Grass en sus documentos y en su código, con qué abstracción, y qué estrategias de restauración y de degradación permiten. **No** contrasta con la ciencia: eso es de la sesión B (`base-cientifica-de-la-ecologia.md`), y la síntesis, de la C. Etiquetas como en el [análisis](analisis-del-juego-actual.md).

## 1. Qué promete la visión
- [PROJECT] Pilar 1: «Lo que la colonia puede hacer depende de agua, suelo y vegetación simulados, y lo que hace los transforma», con efectos locales visibles y sin indicadores globales (`pilares.md`).
- [PROJECT] Modelo híbrido (D3): datos por planta o especie y parámetros derivados de 0 a 100 por zona (humedad, salud del suelo, cobertura, biodiversidad, temperatura local) (`descripcion-del-juego.md` §4).
- [PROJECT] Escala (D14): «reforestar cambia el valle», no el clima regional.
- [PROJECT] El lore lista los procesos que quiere ver (agua, suelo, vegetación, biodiversidad, clima), una sucesión en siete pasos y una red de relaciones entre especies (`lore.md` §6.2-6.4), y pide «diversidad de hábitats» antes que «cobertura total» (§6.3).

## 2. Procesos naturales: diseño y código

Lista del §5.1 del encargo. «Abstracción» describe cómo lo modela la especificación aprobada.

| Proceso | Especificado | Abstracción | Código | Fuente |
|---|---|---|---|---|
| Ciclo hidrológico | Sí | Conservación estricta del agua en el valle; río, lluvia, suelo, acuífero, evaporación | Parcial (sin lluvia) | `agua/hidrologia`, Resumen y regla 17 |
| Precipitación | Sí | Tipo de año sorteado; tormentas por estación, repartidas por pasos; regional (D14) | No (`AbsentRain`) | `mundo/clima` F1, F2; ADR-0023 |
| Escorrentía | Sí | Flujo superficial por caras en rejilla de 2 m (aguas someras simplificadas) | Sí | ADR-0001; `src/Simulation/Water/SurfaceFlux.cs` |
| Infiltración | Sí | Por sustrato, por camino y mejorada por la cobertura (`mejora_veg`) | Sí (la parte del sustrato y camino) | hidrología F2; `Infiltration.cs` |
| Evaporación | Sí | De lámina libre; transpiración por especie con `kc` (FAO-56 simplificado) | Parcial (lámina sí; plantas no) | hidrología F4; vegetación F9; `OpenWaterEvaporation.cs` |
| Humedad del suelo | Sí | Cubo por celda, percolación al acuífero, humedad lateral | Sí | hidrología F3, F7; `SoilBucket.cs`, `LateralMoisture.cs` |
| Acuífero | Sí | Depósito lineal por tramo del valle que devuelve al cauce | Sí | hidrología F5; ADR-0013; `Aquifer.cs` |
| Erosión | **No en el MVP**; aplazada sin fase («sigue siendo deseable para más adelante y no se descarta») | — | No | `mundo/suelo:96`; `agua/hidrologia:116` |
| Sedimentación | **No en el MVP**; aplazada sin fase, como la erosión | — | No | ídem |
| Composición del suelo | Sí | Columna de estratos por sustrato (grava, arena, limo, arcilla, roca) fijada en la generación | Sí | `mundo/generacion-del-mapa`; `StrataAssignment.cs` |
| Materia orgánica | Sí | % por estrato; aporte de la vegetación, enmiendas; mineralización más rápida en suelo desnudo | No | suelo F3, F4 |
| Fertilidad | Sí | Salud 0-100 = f(MO, pH); frena el crecimiento, no mata | No | suelo F2; vegetación F3 |
| Nutrientes (N, P) | **No**: sin nutrientes explícitos; las fijadoras «incluidas en su valor» de aporte | — | No | suelo, Resumen; vegetación, tabla de interacción |
| Sucesión ecológica | Sí, emergente | Sin biomas ni etapas asignadas (D38): sombra, materia orgánica, cobertura y agua preparan el sitio | No | vegetación, regla 3 |
| Biodiversidad | **No** | El parámetro 0-100 de D3 no tiene dueño especificado (estado ecológico sin especificación) | No | `mapa-de-sistemas.md`, fila 27 |
| Interacciones entre especies | Parcial | Solo competencia por luz (sombra) y espacio (distancia mínima); sin polinización, plagas, herbívoros | No | vegetación, reglas 5, 7, 16 |
| Fauna | **No** | Alpha | No | `mapa-de-sistemas.md`, fila 36 |
| Microclima | Sí | Celdas de 8 m: temperatura, humedad ambiental y viento a ras de suelo por relieve, cobertura y agua | No | `mundo/clima` F6-F9; ADR-0023 |
| Fuego | **No en el MVP** | — | No | vegetación, regla 5 |
| Crecidas | Sí | Pico de primavera; estados Inundado | Sí | hidrología F1, F6 |

[ANALYSIS] Lo que el proyecto ha elegido modelar con más detalle (agua, plantas individuales, microclima) es justo lo que se ve y lo que el jugador puede cambiar con sus herramientas. Lo que ha dejado fuera (erosión, nutrientes, biodiversidad, fauna, fuego) es lo que da **consecuencias negativas fuera del sitio** y **variedad de especies**. El ecosistema sí se puede romper donde se actúa, y de forma visible: talar demasiado a menudo o secar la orilla agota las cepas y el soto se convierte en tocones (`ecologia/vegetacion/especificacion.md:58`, regla 14 en `:103`); retirar una planta con una obra la quita con su raíz (`:126`); y como no llegan semillas de fuera del valle (`:109`), **extinguir una especie del valle es irreversible**. Lo que falta es la degradación que se propaga: lo que se hace en un sitio no daña otro (sin erosión ladera abajo ni sedimento en el cauce).

## 3. Cómo se recupera un valle en este diseño

### 3.1. La cadena diseñada
[PROJECT] De `ecologia/vegetacion` (Fantasía y reglas 3, 15, 16) y `mundo/suelo` (F3):
1. Llega agua a un sitio (río, crecida, acequia, riego).
2. Sube la humedad del suelo; la herbácea espontánea verdea porque hay banco de semillas en toda la tierra (regla 15).
3. La herbácea y las plantas aportan materia orgánica; la salud del suelo sube despacio.
4. Las adultas cercanas dispersan semillas una vez al año; germinan donde la especie tiene viabilidad (regla 16).
5. Las leñosas dan sombra y cobertura: el microclima se suaviza y la evaporación baja; otras especies, más exigentes, pasan a ser viables.

### 3.2. Lo que la frena o la limita
- [PROJECT] **Techo de especies.** Ocho especies en el MVP más la herbácea. Las húmedas (haya, roble, aliso, morera) y las del bosque seco (encina, algarrobo, olivo, pino, espino) están en el catálogo como datos «sin colocar», y no llegan semillas de fuera del valle (vegetación, regla 2 y regla 16). [ANALYSIS] Sin reforestación, el valle del MVP no pasa de soto de ribera, matorral y herbácea.
- [PROJECT] **La materia orgánica no cambia el agua.** La hidráulica es fija por sustrato; un suelo recuperado no retiene más agua (suelo, regla 11; aplazado a Vertical slice con ganadería). [ANALYSIS] Se pierde uno de los bucles de refuerzo más intuitivos de la restauración («suelo vivo retiene agua → más vida»). La vegetación sí mejora la infiltración por su cobertura (`mejora_veg`).
- [PROJECT] **La vegetación no mejora el suelo más allá de la materia orgánica:** sin nutrientes ni fijadoras con efecto propio.
- [PROJECT] **Sin intervenciones de restauración especificadas** salvo plantar plántulas una a una (vegetación, regla 29, que en el MVP se manda desde SimCli, no desde el juego) y llevar agua. Viveros, setos, barreras, cubiertas de suelo, compost a gran escala y siembra de pioneras no tienen especificación (reforestación sin especificación).

### 3.3. Estrategias de restauración que el diseño permite
| Estrategia | Posible en el MVP diseñado | Observación [ANALYSIS] |
|---|---|---|
| Llevar agua (acequias, riego, retener crecidas con muros y terrazas) | Sí | Es la estrategia principal y la más fiel al pilar 1 |
| Dejar de talar y esperar (recuperación natural) | Sí | Funciona por el rebrote y la dispersión; lenta |
| Plantar a mano | No desde el juego | La regla 29 la limita a un comando que, en el MVP, se envía desde SimCli para validar (`vegetacion/especificacion.md:149`, `:525`): no es una estrategia del jugador hasta que reforestación tenga herramienta |
| Mejorar el suelo con enmiendas | Sí, en campos (`abonar`) | Solo ceniza y compost en la zona de cultivo |
| Sombra para preparar especies exigentes | Emergente | Interesante y sin explicar al jugador |
| Elegir especies pioneras por sitio | No | Sin vivero ni semillas como recurso |

[ANALYSIS] Hay estrategias distintas del agua: dejar de talar y esperar, enmendar los campos y dar sombra a las especies exigentes no dependen de llevarla. [HYPOTHESIS] Llevar agua puede ser la dominante, porque es la única que actúa rápido y fuera de los campos; no se ha medido y depende de cifras sin soak. El encargo pide «diferentes estrategias de restauración»: si la hipótesis se confirma, la elección sería sobre todo dónde llevar el agua.

## 4. Consecuencias de la intervención humana (estado del diseño)

| Intervención (§5.3 del encargo) | Diseño en el proyecto | Visible | Etiqueta |
|---|---|---|---|
| Agricultura intensiva | Monocultivo baja la materia orgánica; E-A7 calcula que casi no cambia | Lento | [PROJECT] |
| Ganadería | Sin especificación | — | [PROJECT] |
| Tala | Agota cepas; menos cobertura y materia orgánica | Sí (tocones, cepas muertas) | [PROJECT] |
| Minería | Se lleva el suelo y la capa | Sí (hoyo) | [PROJECT] |
| Extracción de agua | Pozos vacían el acuífero del tramo; acequias desvían el cauce | Pozo seco; [UNKNOWN] aguas abajo | [PROJECT] |
| Construcción | Ocupa sitios; nada germina | Sí | [PROJECT] |
| Industria | Sin especificación (energía en Alpha) | — | [PROJECT] |
| Contaminación | Excluida (D12, D32): humo y polvo locales en Vertical slice | — | [PROJECT] |
| Incendios | Fuera del MVP | — | [PROJECT] |
| Introducción de especies | Plantar no comprueba viabilidad: la planta muere si no le sirve el sitio | Sí | [PROJECT] |

[ANALYSIS] La explotación más fuerte que el MVP permite (tala) se autorregula por el rebrote y el agotamiento de la cepa, que es un buen diseño. Lo que falta es una explotación que **degrade hacia fuera** del sitio: hoy talar perjudica a la planta talada y a su celda, no a la ladera de abajo ni al río.

## 5. Progresión ecológica a lo largo de una partida

Criterios del §5.4 del encargo, aplicados al diseño:

| Criterio | ¿Lo cumple el diseño? | Comentario [ANALYSIS] |
|---|---|---|
| Visible | En el diseño sí; en el código no | Plantas individuales, herbácea que verdea y se agosta, tocones. Depende del render de instancias (aplazado) y de que se distinga a la distancia de la cámara ([UNKNOWN] sin medir) |
| Gradual | Sí | Tasas lentas por día natural; sucesión en años |
| Persistente | Sí | Tocones, suelo que guarda materia orgánica, terrazas |
| Funcional | A medias | Cambia leña, fruta, rendimiento y humedad; no abre posibilidades |
| Interconectado | Sí, dentro de la naturaleza | Agua, suelo, plantas y microclima se leen unos a otros |
| Comprensible | [UNKNOWN] | Es el punto débil probable: muchas causas lentas y cruzadas (humedad con memoria, viabilidad continua, sombra, salud del suelo) sin avisos de predicción. Lo que explica la causa es la ficha del sitio («causa del estrés del día», vegetación, tabla de interacción), retrasada tras el hito |

[ANALYSIS] La forma de evitar «una barra de progreso» está bien resuelta en el diseño: no hay índice global y el progreso es el paisaje. El riesgo opuesto es que el progreso sea **invisible e incomprensible**: si el jugador no entiende por qué un chopo murió o por qué la terraza ya admite taray, la recuperación se percibirá como azar.

## 6. La ecología frente a la economía y la supervivencia
[PROJECT] La ecología alimenta a la colonia por cuatro vías: leña y madera, fruta del nopal, rendimiento de los cultivos y agua de beber ([interacciones-entre-sistemas.md](interacciones-entre-sistemas.md), §3).

[ANALYSIS]
- En el primer año, la ecología **sí** es supervivencia: la nopalera de arranque y el soto son la comida y el calor iniciales (`produccion/recoleccion`, F4; generación, regla 8).
- Después, la ecología es **rendimiento**: más humedad y mejor suelo dan más cosecha y más leña. Eso es una bonificación, aunque sea física y local; el encargo pide evitar que la recuperación sea «un conjunto de bonificaciones».
- No condiciona la **construcción** (salvo el agua y el relieve) ni la **progresión** (no existe). El pilar 1 queda cumplido en el primer año y debilitado después.

## 7. Escala técnica y límites que condicionan el diseño ecológico
- [PROJECT] Celda de 2 m para agua y suelo; 2000² celdas a 4 km (ADR-0008). Microclima en celdas de 8 m (ADR-0023). Plantas individuales: el spike de guardado midió con 10⁶ plantas a 4 km (`rendimiento.md`, SP-9). [ANALYSIS] El presupuesto deja margen para muchas plantas; la incógnita es el coste diario de vegetación con 10⁶ individuos, sin medir.
- [PROJECT] Cierre del día en 50 ms de simulación (`rendimiento.md:51`). Vegetación, suelo y cultivos corren en el paso diario: a 50x el día cierra cada 12 s reales. [HYPOTHESIS] Cabe, pero ningún spike ha medido la vegetación.
- [PROJECT] La tormenta de agua cuesta 0,3x a 1,2x de velocidad (S-7, `rendimiento.md`). [ANALYSIS] Si la lluvia baja la velocidad máxima durante las tormentas, la sucesión «en años» se nota más lenta justo cuando el valle cambia más.

## 8. Conclusiones
1. [ANALYSIS] El proyecto tiene una base ecológica seria y coherente en agua, plantas y microclima, muy por encima de lo habitual en el género en el plano del diseño.
2. [ANALYSIS] Le faltan las piezas que darían **variedad de estrategias** (especies que traer, formas de restaurar) y **consecuencias negativas que se propaguen fuera del sitio** (erosión, sedimento, fuego, degradación aguas abajo). La degradación en el sitio sí existe y se ve: cepas agotadas que quedan en tocones y especies que, una vez perdidas en el valle, no vuelven (§2).
3. [ANALYSIS] La recuperación del suelo no retroalimenta el agua en el MVP; es el bucle de refuerzo que más se echaría en falta.
4. [ANALYSIS] Biodiversidad y fauna, que el lore pone en el centro, no tienen diseño.
5. [FACT] Nada de la ecología viva (vegetación, suelo, microclima) tiene código; solo el agua del río y la colocación inicial de plantas.
6. [HYPOTHESIS] El mayor riesgo de la ecología no es su profundidad sino su **legibilidad**: si el jugador no entiende por qué cambia el valle, la profundidad no se traduce en decisiones.
