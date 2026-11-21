
> **Nota de actualización (2026-11-21).** Borrador de entrada. Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. En este archivo:
> - El ecosistema no determina cuánta lluvia cae (D14): el clima es regional; la vegetación solo cambia el microclima local (humedad, temperatura, evaporación y viento a ras de suelo).
> - «Escala del Mapa y Credibilidad Ecológica» queda resuelta por D1 y D14: mapa local de 4 a 8 km; reforestar cambia el valle, no el clima.
> - El radio de polinización lo fija la especificación de `ecologia/fauna` (D26).
> - La fauna no ataca (D29).
> - **Añadido el 2026-11-21 (tarde).** «Concepto Central»: la ecología no es una «mecánica de victoria informal» ni el «hito central» del mid-game: el juego es sandbox sin hitos (D4). El inicio no es un «planeta muerto», sino un erial con manantial en un mundo con ecosistemas supervivientes (D10, lore 1.3.3).
> - No existe una «contaminación residual» del colapso (D32). El humo y el polvo son condiciones locales; los residuos no recogidos se acumulan in situ (D33).
> - El combustible es leña y carbón vegetal; el carbón mineral es ampliación futura (D35).
> - «Bosques Funerarios»: sin bonus plano de biodiversidad; el efecto sale de los árboles vivos. La especie se elige entre las viables para el sitio; el árbol puede morir, y el sitio queda marcado y se puede replantar (D36).

## Concepto Central

La ecología no es un sistema de decoración — es **la mecánica de victoria informal del juego**. El estado del ecosistema determina cuánta lluvia cae, qué recursos son renovables, qué tan saludables están los colonos, cuánto puede crecer la colonia a largo plazo, y — de forma directa — la **esperanza de vida** de la población (ver `medicine.md`).

Un entorno ecológico degradado no es solo estéticamente árido: es activamente dañino. La contaminación residual del colapso civilizatorio, los suelos empobrecidos y el aire cargado de polvo contribuyen a la esperanza de vida inicial de ~55 años. A medida que el ecosistema se restaura, esa cifra mejora.

El punto de partida es un planeta muerto. El destino es un ecosistema vivo. Todo lo que el jugador construye, cultiva o explora puede acercarlo o alejarlo de ese objetivo. La tensión entre progreso industrial y restauración ecológica es el motor del conflicto central del juego.

Tres principios rigen el sistema:
1. **Los ecosistemas son procesos, no estados.** Un bioma no aparece de golpe — emerge de una sucesión de etapas donde cada una hace posible la siguiente.
2. **Retroalimentación positiva y negativa son simétricas.** Restaurar retroalimenta la restauración. Destruir retroalimenta la destrucción.
3. **El jugador no puede controlar el ecosistema directamente — solo crear las condiciones.** Las plantas crecen o mueren según los parámetros de su entorno.

---

## Parámetros del Ecosistema

El estado ecológico de cada zona del mapa se describe mediante cinco parámetros. Cada parámetro opera en escala 0–100 y tiene efectos directos en gameplay.

### 1. Cobertura Vegetal (0–100%)
Porcentaje de la superficie de la zona con vegetación establecida (de cualquier estrato).

| Rango | Efecto en pluviometría local | Efecto visual |
|---|---|---|
| 0–10% | Sin influencia. Lluvia mínima según tendencia regional | Suelo árido, polvoriento |
| 10–30% | +10% probabilidad de lluvia | Manchas de vegetación dispersas |
| 30–60% | +25% probabilidad de lluvia | Paisaje semiverde |
| 60–85% | +45% probabilidad de lluvia | Paisaje claramente verde |
| 85–100% | +60% probabilidad de lluvia. Dosel cerrado | Bosque denso, sombra visible |

La cobertura vegetal es la **métrica de progreso más visible** del juego — su evolución es literal en la pantalla.

### 2. Biodiversidad (0–100)
Número relativo de especies distintas presentes, normalizado por el potencial máximo del bioma de la zona.

| Rango | Efecto |
|---|---|
| 0–20 | Sin beneficio. Ecosistema frágil — una plaga elimina toda la cobertura de ese tipo |
| 20–50 | Resiliencia básica. Reducción de propagación de plagas |
| 50–80 | Alta resiliencia. Fauna auxiliar establece. Rendimiento agrícola adyacente +10% |
| 80–100 | Ecosistema maduro. Autorregulación. Fauna rara discoverable. +20% rendimiento agrícola |

Alta biodiversidad hace el ecosistema **resistente a perturbaciones**. Un monocultivo forestal tiene cobertura alta pero biodiversidad baja — vulnerable.

### 3. Humedad del Suelo (0–100)
Combinación de lluvia acumulada, infiltración del sistema hídrico, y retención por la vegetación existente.

| Rango | Efecto |
|---|---|
| 0–15 | Solo plantas xerófilas pueden establecerse. Sin agricultura posible |
| 15–35 | Plantas adaptadas a sequía. Agricultura básica con irrigación |
| 35–65 | Rango óptimo para la mayoría de cultivos y árboles |
| 65–85 | Suelo húmedo permanente. Bioma de ribera posible. Riesgo de hongos |
| 85–100 | Saturación. Solo plantas de humedal. Posible encharcamiento |

La humedad del suelo es el puente entre la simulación hídrica y la ecología.

### 4. Salud del Suelo (0–100)
Calidad de la capa fértil: contenido orgánico, vida microbiana, estructura. Se degrada con la explotación intensiva y se recupera con prácticas regenerativas.

| Rango | Efecto en agricultura | Efecto en reforestación |
|---|---|---|
| 0–20 | Sin rendimiento. Las plantas no arraigan | Sin establecimiento posible |
| 20–40 | Rendimiento agrícola −40%. Tasa de crecimiento de plántulas −60% | |
| 40–70 | Rango normal | Tasa de crecimiento normal |
| 70–90 | +20% rendimiento agrícola | Plántulas se establecen más rápido |
| 90–100 | +40% rendimiento. Calidad de cosecha mejorada | Sucesión acelerada |

**Factores que dañan la salud del suelo:**
- Agricultura intensiva sin rotación (+1 año continuado → −5 por estación)
- Roza y quema repetida en el mismo terreno
- Sobrepastoreo (ganadería mal gestionada)
- Deforestación sin replantar

**Factores que recuperan la salud del suelo:**
- Compostaje aplicado (+10–20 por ciclo)
- Barbecho (sin cultivo 1–2 estaciones → +8 por estación)
- Rotación de cultivos
- Plantas fijadoras de nitrógeno (leguminosas, alisos)
- Ganadería regenerativa bien gestionada
- Vermicultura (más rápida que el compost clásico)

### 5. Temperatura Local (−40 a +60 °C, relativo a la media regional)
Desviación de temperatura respecto a la media regional de la zona.

**Factores que aumentan la temperatura local:**
- Suelo árido sin cobertura (acumula calor)
- Actividad industrial (hornos, motores de vapor)
- Carbón (CO₂ local → calor adicional)

**Factores que reducen la temperatura local:**
- Cobertura vegetal densa (sombra + evapotranspiración)
- Agua superficial (evaporación enfría)
- Edificios con cubierta vegetal (tecnología avanzada)

La temperatura afecta qué especies pueden establecerse y el confort de los colonos (ver `colonist-mood.md`).

### Nota sobre simplificación del modelo
El modelo ecológico actual se mantiene deliberadamente simple (escala 0–100 por parámetro) para evitar simulaciones “micro” y capas físicas profundas. Las ideas de `docs/agricultura-ideas.txt` que hablan de NPK explícito o detalles bioquímicos se consideran un mecanismo futuro o una abstracción que se traduce a `Salud del Suelo` y otros parámetros ecológicos.

---

## Estratos Vegetales y Sucesión Ecológica

El ecosistema se construye por estratos. Cada estrato modifica el microclima, el suelo y la disponibilidad de luz para el siguiente.

### Los Cinco Estratos

```
Estrato 5 — Dosel arbóreo maduro   (árboles >10 m, copa cerrada)
Estrato 4 — Árboles de bajo porte  (4–10 m, copas abiertas)
Estrato 3 — Arbustos               (0.5–4 m)
Estrato 2 — Herbáceas              (0–0.5 m, cubiertas del suelo)
Estrato 1 — Suelo desnudo          (estado inicial)
```

La sucesión es **unidireccional por defecto** — los estratos superiores requieren que los inferiores estén establecidos — pero puede acelerarse con intervención activa del jugador.

### Condiciones de Transición

| Transición | Condición mínima | Tiempo natural | Con vivero |
|---|---|---|---|
| Suelo → Herbáceas | Humedad suelo >15, Salud suelo >20 | 1–2 estaciones | Inmediata (siembra) |
| Herbáceas → Arbustos | Cobertura herbácea >30%, Humedad >25 | 3–5 estaciones | 1–2 estaciones |
| Arbustos → Árboles bajos | Cobertura arbustiva >40%, Salud suelo >40 | 5–10 años | 2–4 años |
| Árboles bajos → Dosel maduro | Cobertura arbórea >50%, Biodiversidad >40 | 15–30 años | 8–15 años |

Los viveros permiten **saltarse la espera de germinación natural** plantando directamente plántulas en el estrato deseado. Sin vivero, el jugador depende de la colonización natural (lenta) o de semillas sembradas directamente.

### Regresión del Ecosistema

Un ecosistema puede **retroceder** de estratos si las condiciones cambian:
- **Tala masiva:** elimina el dosel; los estratos inferiores pueden mantenerse si no se arrasan.
- **Sequía prolongada:** reduce la humedad por debajo del umbral → las plantas mueren por estrato de más a menos tolerante.
- **Sobrepastoreo:** elimina el estrato herbáceo → sin él, los arbustos no se regeneran.
- **Fuego:** resetea a suelo desnudo en la zona quemada (ceniza mejora temporalmente la salud del suelo).

---

## Catálogo de Especies

### Árboles

Las especies de árboles tienen triple rol: ecológico (sucesión, biodiversidad), económico (madera, frutos) y climático (cobertura, evapotranspiración).

#### Árboles del Oasis Inicial (garantizados al inicio)

| Especie | Estrato | Rol ecológico | Recurso económico | Condiciones |
|---|---|---|---|---|
| **Álamo / Chopo** | Bajo–medio (8–15m) | Pionero de ribera, crece muy rápido, fija riberas | Madera ligera (baja durabilidad), leña | Humedad alta (>40), aguanta calor |
| **Sauce** | Bajo (4–8m) | Estabilizador de márgenes hídricos, muy rápido | Madera flexible, carbón, medicina (corteza) | Humedad >50, cerca de agua |
| **Tamarisco** | Arbusto–bajo (2–5m) | Tolera salinidad y extrema sequedad, colonizador de eriales | Leña dura | Humedad <30, suelos salinos tolerados |

#### Árboles Descubribles por Exploración

| Especie | Bioma de origen | Rol ecológico | Recurso económico | Condiciones ideales |
|---|---|---|---|---|
| **Encina** | Matorral árido, bosque seco | Árbol clave de la sucesión mediterránea. Longevísimo. Bellota para ganadería | Madera muy dura, leña, carbón vegetal premium | Humedad 25–55, resistente a sequía estival |
| **Algarrobo** | Matorral árido–semiárido | Fijador de nitrógeno, tolera suelos pobres | Algarroba (alimento ganadero y humano), madera dura | Humedad 20–45, suelos pobres OK |
| **Pino** | Altiplano, estepa | Colonizador de suelos rocosos y pobres, crea mantillo ácido | Madera ligera, resina, piñones | Amplia tolerancia de humedad, altitud |
| **Haya** | Bosque templado–húmedo | Dosel cerrado, alta biodiversidad asociada, suelo muy rico | Madera equilibrada, hayucos (ganadería) | Humedad >50, temperatura moderada |
| **Roble** | Bosque templado | El árbol de mayor biodiversidad asociada. Símbolo del ecosistema maduro | Madera de máxima calidad, bellota, corteza (tanino), agallas | Humedad 40–70, suelo profundo |
| **Aliso** | Ribera | Fijador de nitrógeno activo, único árbol que mejora el suelo directamente | Madera resistente al agua (pilotes, barcas), corteza | Humedad >65, junto a agua |
| **Morera** | Zonas templadas | Alta producción de biomasa, fruto comestible | Madera, fruto, hoja (cría de gusano de seda — tecnología avanzada) | Humedad 35–65 |
| **Olivo** | Semiárido mediterráneo | Longevo y resiliente. Poco suelo necesario | Aceite (alimento + combustible + medicina), madera dura, fruto | Humedad 20–45, suelos pobres OK |
| **Otros (TBD)** | Variable | — | — | — |

> **Nota de diseño:** El catálogo de árboles se amplía con el desarrollo del juego. Cada árbol descubrible añade una capa de estrategia a la reforestación — el jugador que encuentra un aliso tiene una ventaja significativa en restauración de suelo.

### Arbustos y Plantas de Reforestación

| Especie | Estrato | Función ecológica | Condiciones |
|---|---|---|---|
| **Retama** | Arbusto (1–3m) | Fijadora de nitrógeno, pionera de suelos degradados, coloniza eriales | Humedad 15–40, suelos pobres |
| **Romero** | Arbusto bajo (0.5–1.5m) | Cubre suelo, aromática, polinizadores | Humedad 15–35, seco |
| **Espino albar** | Arbusto–árbol bajo (2–5m) | Protege plantones de herbívoros (espinoso), alta biodiversidad de aves | Humedad 30–60 |
| **Lavanda** | Herbácea–arbusto bajo | Polinizadores, medicina, antiplagas naturales | Humedad 15–30, secano |
| **Tomillo** | Herbácea | Cubre suelo árido, polinizadores, medicina | Humedad 10–30 |
| **Junco** | Herbácea acuática | Estabiliza márgenes de agua, purificación | Humedad >70 |

### Plantas Especiales: Fijadoras de Nitrógeno

Las fijadoras de nitrógeno merecen categoría propia porque son la herramienta más potente de restauración del suelo. Cuando están establecidas en una zona, la salud del suelo recupera +3 adicionales por estación (acumulable con otras prácticas).

| Especie | Tipo | Usos adicionales |
|---|---|---|
| **Retama** | Arbusto | Biomasa, leña |
| **Algarrobo** | Árbol | Alimento, madera |
| **Aliso** | Árbol | Madera resistente al agua |
| **Trébol** (cultivable) | Herbácea | Forraje excelente, rotación de cultivos |
| **Alfalfa** (cultivable) | Herbácea | Forraje de máxima calidad |

---

## Mecánicas de Reforestación

### Viveros

El vivero es la infraestructura central de reforestación activa.

**Función:** Germinar semillas de especies arbóreas y arbustivas en condiciones controladas, producir plántulas listas para trasplante.

**Estructura como zona:**
- Subzona de bancal de germinación (semillas → plántulas en maceta/tiesto)
- Subzona de pila de compost (nutrientes para el sustrato)
- Opcional: edificio de trabajadores (con techo → protege del calor extremo y acelera crecimiento)

**Proceso:**
```
Semilla / esqueje [obtenido en exploración o de planta establecida]
  ↓ siembra en sustrato (compost + tierra buena)
  ↓ riego controlado (3–6 semanas simuladas según especie)
Plántula [lista para trasplantar]
  ↓ plantación en zona objetivo del mapa
Árbol / arbusto joven [establecido, crece autónomamente]
  ↓ maduración (años simulados)
Árbol / arbusto maduro [recurso maderable + contribución ecológica plena]
```

**Obtención de semillas:**
- Expediciones: la fuente principal de nuevas especies.
- Árboles maduros del oasis o zonas reforestadas: producen semillas estacionalmente.
- Frutos recogidos antes del consumo: conservan viabilidad si se secan y almacenan correctamente.

**Viabilidad de semillas:**
- Las semillas son permanentes si se almacenan en condiciones secas (no se deterioran como los alimentos).
- Sin almacén específico de semillas, pueden confundirse con otros materiales o perderse en el granero general — el jugador debe designar un espacio.

**Escala:**
- 1 bancal de germinación (4×4 m) = 4–8 plántulas por ciclo, según especie.
- El tamaño del vivero determina cuántas plántulas produce en paralelo.
- Los viveros grandes necesitan más agua, lo que crea tensión con el riego de cultivos.

### Plantación en el Mapa

Las plántulas del vivero se llevan al mapa y se plantan en zonas objetivo mediante **trabajadores reforestadores** (asignados desde la zona vivero o desde una zona de reforestación dedicada).

**Mecánica de plantación:**
- El jugador delimita un área de reforestación y elige qué especie plantar.
- Los trabajadores llevan plántulas del vivero y las plantan en la zona.
- La planta se establece si las condiciones del suelo son compatibles con la especie.
- Si las condiciones son insuficientes (humedad, salud del suelo), la plántula muere — el jugador lo ve en la zona.

**Densidad de plantación:**
- Árboles: 1 unidad por 4 m² (spacing necesario para crecimiento adulto).
- Arbustos: 1 unidad por 1–2 m².
- Herbáceas: siembra directa por área, no por unidad.

**Crecimiento autónomo:**
- Una vez establecido, el árbol/arbusto crece por sí solo sin intervención del jugador.
- El tiempo de maduración depende de la especie y de las condiciones del entorno.
- Los árboles maduros producen semillas que se dispersan naturalmente a zonas adyacentes (propagación pasiva).

### Compostaje

El compostaje convierte subproductos orgánicos en enmienda para el suelo. Es la forma más accesible de mejorar la salud del suelo desde el early game.

**Subproductos válidos para compostaje:**

| Subproducto | Fuente | Aporte |
|---|---|---|
| Serrín | Aserrado | Fibra, carbono |
| Virutas / astillas | Carpintería | Fibra |
| Ceniza | Hornos, cocina | Potasio, cal |
| Estiércol | Ganadería | Nitrógeno, microorganismos |
| Paja | Cereales | Fibra, carbono |
| Alimento podrido | Despensa | Nitrógeno, agua |
| Restos de cocina | Cocina | Nitrógeno |
| Corteza | Tala | Fibra |

**Proceso:**
```
Subproductos orgánicos
  ↓ acumulación en subzona de compostaje (mínimo 50 unidades mixtas)
  ↓ tiempo de descomposición (3–6 estaciones)
Compost maduro [material aplicable al suelo]
  ↓ aplicación manual en zona objetivo (1 unidad de compost / 4 m²)
Mejora de salud del suelo [+10–20 por aplicación]
```

**Vermicultura (tecnología media):**
- Requiere lombriz de tierra (puede encontrarse en expedición o aparecer en suelo húmedo).
- Produce compost más rápido (1–2 estaciones vs. 3–6) y de mayor calidad (+25 vs. +10–20).
- Necesita un edificio específico (lombricera) con temperatura y humedad controladas.

### Biomas Objetivo y Compatibilidad de Especies

Cada zona del mapa tiene un **bioma potencial** asignado en la generación del mundo. Este bioma determina qué especies pueden establecerse a largo plazo con plena eficiencia ecológica.

Plantar especies del bioma correcto:
- Produce una sucesión más rápida (las especies están adaptadas).
- Genera mayor biodiversidad (las especies se complementan).
- Necesita menos riego a largo plazo (están adaptadas a la pluviometría del bioma).

Plantar especies fuera de su bioma óptimo:
- Es posible con más esfuerzo (más riego, más compost).
- El crecimiento es más lento y el árbol adulto tendrá menos impacto ecológico.
- Puede ser necesario en fases tempranas cuando no se dispone de las especies ideales.

| Bioma potencial | Especies clave de referencia |
|---|---|
| Oasis / Ribera | Sauce, Álamo, Aliso, Junco |
| Matorral árido | Encina, Tamarisco, Retama, Romero, Lavanda |
| Estepa herbácea | Pino, Espino albar, Trébol, Alfalfa |
| Bosque seco mediterráneo | Encina, Algarrobo, Olivo, Espino albar |
| Bosque templado | Roble, Haya, Aliso, Morera |
| Altiplano rocoso | Pino, Lavanda, Tomillo |

---

## La Dicotomía Ecológica: Carbón y Vapor

El motor de carbón y las infraestructuras de vapor son la tecnología más transformadora del juego — y la más peligrosa para el ecosistema.

### Impactos del Carbón / Vapor

| Efecto | Mecánica |
|---|---|
| **Demanda de combustible** | Un motor de carbón consume carbón vegetal o mineral continuamente. Esto presiona hacia más tala o minería |
| **Calor residual** | Las instalaciones de vapor aumentan la temperatura local de la zona (+5–15°C) |
| **Partículas y humo** | Zonas industriales con vapor tienen penalización a la salud de colonos adyacentes y reducen la esperanza de vida de la colonia (ver `medicine.md`) |
| **Deforestación inducida** | La demanda de carbón vegetal solo puede satisfacerse talando — si se tala más rápido de lo que crece, el bosque colapsa |
| **Reducción de pluviometría** | A escala regional, la deforestación combinada con emisiones reduce la lluvia — retroalimentación negativa |

### La Decisión que Nunca Termina

El jugador no elige carbón "una vez" — elige continuamente cuánto carbón usa, qué zonas industrializa y qué tan deprisa restaura en paralelo. No hay penalización automática por usar carbón — hay consecuencias sistémicas graduales que el jugador puede mitigar si gestiona activamente el equilibrio.

**Estrategias de mitigación posibles:**
- Reforestación activa en zonas separadas de la industria.
- Pasar a molinos de agua donde sea posible (no consume combustible).
- Usar carbón mineral (de yacimientos) en lugar de carbón vegetal.
- Reducir producción en épocas de bajo viento → dar respiro al bosque.

Esta tensión no tiene solución definitiva — es el corazón del diseño.

---

## Bosques Funerarios

Los rituales de enterramiento conectan la vida y la muerte de los colonos con el ecosistema (ver `colonist-mood.md` para el efecto en moral).

**Mecánica ecológica:**
- Al morir un colono, se planta un árbol sobre su tumba (si hay plántula disponible en el vivero más cercano).
- El árbol crece como cualquier otro árbol: contribuye a la cobertura vegetal y la biodiversidad de la zona.
- Los cementerios con muchos árboles se convierten gradualmente en **bosques funerarios** — zonas con alta cobertura vegetal emergida de los rituales.
- El bosque funerario tiene un bonus adicional de biodiversidad (+10) respecto a un bosque plantado de forma regular, porque las especies plantadas tienden a ser más variadas (cada familia planta lo que tiene disponible en ese momento).

**Gestión:**
- El jugador delimita una zona de cementerio.
- Las plántulas se toman del vivero más cercano. Sin plántula disponible, el árbol no se planta y los familiares del fallecido sufren la penalización moral correspondiente.
- El jugador no elige qué especie se planta — se usa la disponible, lo que crea bosques funerarios con variedad natural.

---

## Fauna Auxiliar y Biodiversidad Animal

La fauna no es solo recurso cinegético — algunas especies tienen rol ecológico activo.

### Fauna que aparece con la reforestación

A medida que el ecosistema mejora, fauna silvestre se establece autónomamente en el mapa. El jugador no la introduce directamente — llega si las condiciones están dadas.

| Especie | Condición de llegada | Efecto ecológico |
|---|---|---|
| **Insectos polinizadores** | Cobertura herbácea >20%, plantas floríferas presentes | +15% rendimiento de cultivos adyacentes |
| **Aves insectívoras** | Arbustos >30%, biodiversidad >30 | Reducción natural de plagas en cultivos y bosque |
| **Aves dispersoras de semillas** | Árboles maduros con fruto, biodiversidad >50 | Propagación pasiva de especies a zonas adyacentes sin interacción del jugador |
| **Fauna mayor** (ciervos, jabalíes) | Dosel >50%, biodiversidad >60 | Fuente de caza, pero también comprimen el suelo si se concentran |
| **Depredadores** (rapaces, zorros) | Biodiversidad >70 | Regulan la fauna mayor; sin ellos, la fauna mayor puede sobrepastorear |

La cadena trófica se autoregula si el ecosistema alcanza suficiente madurez. Si el jugador elimina activamente a los depredadores (por recursos), puede desestabilizar el equilibrio.

### Fauna Auxiliar en Agricultura

Los polinizadores y aves insectívoras solo tienen efecto en cultivos si hay **ecosistema natural en radio suficiente** (~50 m). Esto crea un incentivo directo para reforestar cerca de los campos de cultivo, no solo en zonas alejadas.

---

## Dominio Tecnológico: Ecología

> **Nota:** Este dominio ya está en `tech-catalog.md` como **Dominio 11: Ecología**. Se define aquí porque su contenido depende de la mecánica del presente documento.


## Escala del Mapa y Credibilidad Ecológica

> **Nota de diseño crítica.** El sistema ecológico solo es creíble si el mapa local jugable es lo suficientemente grande.

Para que reforestar el 50% del mapa tenga un efecto climático visible (más lluvia, mayor humedad, ciclo hídrico cambiado), el área de juego debe representar una escala territorial real significativa. Reforestar 5 hectáreas no cambia el clima; reforestar decenas o cientos de kilómetros cuadrados sí.

El mid-game del juego tiene como hito central conseguir ese cambio ecológico. Si el mapa es demasiado pequeño, el efecto nunca será creíble y la mecánica pierde sentido.

**Implicación técnica:** El tamaño mínimo del mapa local no lo decide el rendimiento técnico de forma aislada — lo decide el rendimiento técnico *en relación a la escala ecológica mínima necesaria*. Si el motor no puede simular un mapa suficientemente grande con la granularidad por celda prevista, habrá que revisar qué parámetros se simulan por celda y cuáles se agrupan por chunk.

Esta es una de las decisiones técnicas más importantes del proyecto y debe resolverse en el prototipado temprano.

---