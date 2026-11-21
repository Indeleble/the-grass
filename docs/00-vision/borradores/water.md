> **Nota de actualización (2026-11-21).** Borrador de entrada. Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. En este archivo:
> - La lluvia no aumenta al reforestar (D14): el clima es regional; la vegetación solo cambia el microclima local. Afecta a «Encontrar nuevas fuentes de agua», «Lluvia» y H-16.
> - Los ríos sí desbordan y hay inundaciones (D12). H-19 queda anulada.
> - La exploración se aplaza (D22): los manantiales adicionales no se descubren explorando por ahora.
> - Los códigos M13b, M14 y «MVP actual» son de una planificación anterior y no tienen equivalente en el proyecto.

## Concepto Central

El agua es **la mecánica estructural más importante del mapa**. Determina dónde puede haber vida, dónde puede cultivarse, dónde puede construirse un molino y qué zonas del planeta pueden reforestarse.

El planeta está casi muerto precisamente porque el agua no fluye bien. El oasis inicial existe porque hay un manantial activo. La tarea del jugador, en parte, es devolver el agua a zonas que la perdieron.

Tres principios rigen el sistema:

1. **El agua sigue la gravedad, siempre.** Nada en el sistema viola esto. Toda la infraestructura hídrica que construye el jugador trabaja con la gravedad, no contra ella.
2. **Lo que el jugador ve es lo que la simulación calcula.** Los cuerpos de agua (arroyo, charca, lago) son consecuencia del estado simulado. No hay meshes de tamaño fijo desacoplados de la física.
3. **El arranque jugable requiere al menos un manantial garantizado** (hoy: oasis en generación). A **largo plazo**, pueden existir **más manantiales** (mapa / exploración) y **orígenes nuevos por simulación** (p. ej. tras subir la pluviometría). Todo lo demás — recorridos, charcas, tamaños, sequías — debe seguir emergiendo del balance hídrico, no de meshes fijos.

---

## Dinámica de expansión lejana (objetivo de mecánica)

Bucle que el juego debe poder soportar cuando M13b y sistemas afines estén implementados:

1. El jugador elige **reforestar o cultivar** una zona **alejada** del núcleo inicial.
2. Localiza una **cuenca** natural o **excava** con terraformación un hueco con capacidad de almacenamiento.
3. **Conduce agua** (canal, tubo, bomba) desde un manantial, lluvia acumulada u otro cuerpo.
4. Se forma una **charca o depósito** (volumen **S**); la **humedad** se propaga en el suelo alrededor.
5. La zona se vuelve viable para **cultivos** (M14) o **árboles** según ecología y reglas de riego.

Este flujo une agua simulada, terraformación, logística de colonos e infraestructura. Detalle arquitectónico: pendiente de la arquitectura del agua (R-04 del paquete de arranque).

---

## El modelo dinámico del agua

El sistema no simula fluidos reales (demasiado costoso computacionalmente). Usa un modelo simplificado de **fuentes → flujo → acumulación** que produce comportamientos coherentes con la física a nivel de decisiones de juego.

### Manantial del oasis (garantizado al inicio)

En el **MVP actual**, el manantial del oasis tiene posición derivada de la **generación** del mapa y de la topología D8. Tiene:

- **Posición** — coherente con el relieve y el sumidero de la partida.
- **Caudal efectivo** — modulado por tick, bioma y evaporación en la simulación oasis.

**Visión a largo plazo:** además de este origen, habrá **otros manantiales** (exploración / datos de mundo) y **focos nuevos** ligados a **lluvia y subsuelo** (M13b). Nada de lo que viene **después** del origen (cauce, charcas lejanas, embalses) debe depender de un único mesh predefinido: emerge del **flujo y el balance**.

### El flujo sigue el terreno

Desde el manantial, el agua desciende celda a celda hacia los vecinos más bajos del heightmap. Si hay un canal construido por el jugador, el canal redefine el camino porque está más bajo que el terreno adyacente. El flujo no sabe si sigue un cauce natural o un canal artificial — solo sabe que va hacia donde la altitud baja.

El resultado es un arroyo o río cuyo recorrido real lo determina la topografía (o los canales que el jugador excava).

### La acumulación es emergente

Cuando el flujo llega a una depresión del heightmap y no tiene salida suficiente, el agua se acumula. La acumulación se mide como un **volumen almacenado S** que crece o mengua cada tick según un balance:

```
S(t+1) = S(t)
	   + entradas:  caudal del arroyo / afluentes
					lluvia sobre la superficie
					desborde de otro cuerpo aguas arriba
	   − salidas:   evaporación (mayor sin vegetación)
					infiltración al suelo
					extracción manual por colonos
					salida por canal construido
					consumo de molino / bomba
```

**La charca o lago es visible solo si S supera un umbral mínimo (V_min).** Por debajo del umbral, el suelo está húmedo pero no hay superficie de agua visible. Por encima, el radio y la profundidad aparente de la charca derivan de S y de la geometría de la depresión — no de un tamaño predefinido.

S tiene un máximo geométrico: cuando la depresión se llena, el agua desborda por el punto más bajo hacia el siguiente tramo o depresión.

### Qué puede pasar con el agua con el tiempo

| Situación | Resultado |
|---|---|
| Manantial con caudal constante, sin extracción | La charca crece hasta llenar la depresión y desborda |
| Verano: caudal cae, evaporación sube | La charca mengua o desaparece si S < V_min |
| El jugador excava un canal de salida | El agua fluye por el canal; S se estabiliza a un nivel menor |
| El jugador trae agua de otro manantial por canal | S crece; charca puede convertirse en lago |
| Deforestación de la cuenca del manantial | Caudal cae estacionalmente hasta agotarse; arroyo y charca desaparecen |
| Reforestación: más vegetación | Más infiltración → más recarga subterránea → más caudal → agua vuelve |

---

## Cómo el jugador interactúa con el agua

El agua no es un recurso estático que se "tiene o no se tiene". El jugador puede activamente crecer, redirigir, almacenar o consumir el agua disponible.

### Crecer un foco de agua existente

- **Traer más agua por canal:** un canal desde un segundo manantial o desde una zona con más lluvia aumenta S del cuerpo receptor.
- **Reducir la evaporación:** plantar vegetación alrededor de una charca reduce las pérdidas. Una charca con árboles en la orilla conserva más agua en verano.
- **Construir un dique:** si hay un paso por donde el agua escapa, cerrarlo con un dique hace que S crezca hasta que la depresión se llene — convertir una charca en un lago.
- **Reforestar la cuenca del manantial:** aumenta la infiltración → recarga el acuífero → aumenta el caudal del manantial → más agua en el sistema.

### Encontrar nuevas fuentes de agua

- **Exploración:** los manantiales adicionales del mapa se descubren explorando. Encontrar uno es un hallazgo de primer orden que cambia la estrategia de la colonia.
- **Pozos:** en zonas sin acceso a flujo superficial, los pozos acceden al acuífero subterráneo. Tienen tasa de extracción máxima; demasiados pozos juntos agotan el nivel freático local.
- **Lluvia:** no controlable directamente, pero la reforestación aumenta la probabilidad de lluvia local. Con suficiente vegetación, el agua empieza a llegar sin infraestructura de transporte.

### Redirigir el flujo

- **Canales:** el jugador puede cambiar completamente el camino del agua. Un canal que cruza una divisoria de aguas lleva el agua a una cuenca que antes no recibía nada.
- **Terraformación:** excavar o elevar terreno modifica los gradientes que el flujo sigue. Una zanja bien trazada actúa como canal sin necesidad de construir nada encima.

### Reducir o consumir el agua

- **Extracción directa:** colonos en el manantial o la orilla llenan cántaros. El agua extraída sale de S.
- **Riego:** las acequias de campo reducen S del canal del que se alimentan; el agua pasa al suelo de los cultivos como humedad.
- **Molino de agua:** usa la energía cinética del flujo; no consume el agua pero reduce el caudal aguas abajo.
- **Bomba de vapor:** extrae agua de S para elevarla a otro nivel. Tiene mayor caudal que cualquier solución manual.

En la **red global** (M13b), bombas y tuberías son **aristas** que consumen trabajo/energía y trasladan caudal entre nodos según reglas de presión y pendiente; el agua sigue gobernada por el mismo **balance** descrito en «La acumulación es emergente».

---

## Fuentes de Agua

### Manantiales (fuentes subterráneas)

Los manantiales son el origen principal del agua superficial y el **único elemento verdaderamente predefinido** de la generación. Todo lo demás — el recorrido del arroyo, el tamaño de la charca, la extensión de la zona húmeda — emerge de la simulación.

El **manantial inicial** está garantizado en generación (posición coherente con el relieve, ladera con descenso hacia una depresión). **Otros manantiales** pueden existir en datos de mundo o **activarse** cuando la simulación (pluviometría, recarga subterránea) lo permita (**M13b**).

- Cada manantial tiene un **caudal base** (litros simulados por tick) que determina cuánto río puede alimentar.
- El caudal varía estacionalmente: mayor en primavera (recarga subterránea), menor en verano.
- Un manantial puede agotarse si la recarga subterránea es insuficiente — esto ocurre si la cobertura vegetal de su cuenca captadora cae a cero durante múltiples años (deforestación masiva aguas arriba).
- Más manantiales se descubren en exploración — encontrar uno es un hallazgo de primer orden.

### Lluvia

La lluvia es la segunda fuente de agua y la única modificable por el jugador (indirectamente, mediante la reforestación).

- Aporta agua distribuida sobre el área de la zona de lluvia, no concentrada en un punto.
- Su frecuencia e intensidad depende de la cobertura vegetal local y la tendencia climática regional (ver `world-generation.md` — Pluviometría).
- Al inicio del juego la lluvia es escasa o casi inexistente en la mayoría del mapa.
- Con suficiente reforestación, las lluvias aumentan — agua que antes había que traer por canal empieza a llegar sola.

### Pozos

Los pozos acceden al agua subterránea de forma directa, sin necesidad de que haya flujo superficial.

- Se construyen excavando hasta el nivel freático (la profundidad varía por zona — determinada en la generación).
- Cada pozo tiene una **tasa de extracción máxima** diaria: no se puede sacar más agua de la que el acuífero repone.
- Múltiples pozos en la misma zona comparten el mismo acuífero — demasiados pozos juntos pueden agotar el nivel freático local.
- El pozo no genera flujo superficial: el agua extraída la transportan los colonos en cántaros o va directamente a una cisterna.
- Son la solución del early game en zonas sin acceso a río o manantial.

---

## Cuerpos de Agua

### Ríos

Un río es una secuencia de celdas con flujo continuo desde un manantial hacia una zona baja. Se forma naturalmente siguiendo el heightmap.

- Su anchura y profundidad visual dependen del caudal acumulado: los ríos se hacen más grandes conforme reciben afluentes o más lluvia.
- Los ríos son fuente directa de agua potable y de riego para las celdas adyacentes.
- Un río seco (caudal cero) deja un lecho visible — importante señal de que algo ha fallado aguas arriba.

### Lagos y Charcas

Se forman cuando el flujo llena una depresión del heightmap hasta que el agua desborda por el punto más bajo.

- Su tamaño depende del caudal de entrada y la geometría de la depresión.
- Son reservas naturales de agua — actúan como buffer ante variaciones estacionales.
- Las orillas generan automáticamente bioma de ribera (ver `ecology.md`).
- Un lago puede vaciarse si el caudal de entrada cae por debajo de la evaporación.

### Lechos Secos

Las zonas que fueron ríos o lagos en el pasado del planeta aparecen como lechos secos: terreno plano, arcilloso, con textura distinta. Si el jugador consigue hacer llegar agua a un lecho seco, este se reactiva.

Los lechos secos son pistas visuales — el jugador experimentado los usa para planificar canales, ya que el terreno ya está en el punto bajo correcto.

### Mar Seco

Las zonas de altitud mínima del mapa son lechos de mar seco: planicies de sal sin posibilidad de agricultura. Si en el endgame extremo se restaura el ciclo hídrico del planeta, estas zonas podrían eventualmente llenarse de nuevo — fuera del scope actual.

---

## Agua → Humedad → Bioma → Vegetación

Este es el bucle fundamental del juego. El agua no solo es un recurso — es el **motor de la vida** en el mapa.

```
AGUA (manantial, lluvia, canal)
  ↓ flujo superficial + infiltración
HUMEDAD DEL SUELO (sim_humidity en SimCell)
  ↓ si humedad > umbral por bioma
BIOMA CAMBIA (erial → húmedo/fértil → ribera)
  ↓ bioma + salud del suelo habilitan
VEGETACIÓN puede establecerse (ecología, M14+)
  ↓ vegetación aumenta
MÁS LLUVIA LOCAL + más infiltración + más recarga del manantial
  ↓ retroalimentación positiva
MÁS AGUA
```

**Consecuencia directa:** lo que el jugador llama "oasis" es el resultado visible de este bucle. No es una zona predefinida en el mapa — es donde el bucle está activo. Si el jugador lleva agua a cualquier otra zona árida y la mantiene, ese lugar también se convierte en "oasis". Si el manantial original se agota, la zona vuelve a ser erial.

Esta propiedad es la base de toda la mecánica central del juego: expansión hídrica → expansión ecológica → expansión de la colonia.

---

## El Ciclo del Agua

```
LLUVIA
  ↓ cae sobre el terreno
  ├── ESCORRENTÍA → fluye cuesta abajo → ríos, charcas
  └── INFILTRACIÓN → pasa al suelo → humedad del suelo
						  ↓
				  RECARGA del acuífero subterráneo
						  ↓
				  MANANTIALES (sale de nuevo a superficie)

AGUA SUPERFICIAL (ríos, charcas)
  ├── EVAPORACIÓN → pérdida al aire (más rápida sin sombra vegetal)
  ├── INFILTRACIÓN → humedad del suelo adyacente
  └── FLUJO → sigue bajando hacia zonas más bajas

VEGETACIÓN
  ↓ aumenta infiltración (raíces abren el suelo)
  ↓ reduce evaporación (sombra, menos viento en el suelo)
  ↓ transpira agua → aumenta humedad atmosférica local → más lluvia
```

### Balances Estacionales

| Estación | Manantiales | Lluvia | Evaporación | Efecto neto |
|---|---|---|---|---|
| **Primavera** | Caudal alto (recarga invernal) | Media–alta | Baja | Ríos llenos, recarga de embalses |
| **Verano** | Caudal bajo–medio | Mínima | Máxima | Riesgo de sequía sin infraestructura |
| **Otoño** | Caudal recuperándose | Media | Media | Transición estable |
| **Invierno** | Caudal bajo pero estable | Variable | Mínima | Agua se acumula, menos se evapora |

El **verano** es la estación crítica para la gestión hídrica. Sin embalses construidos o canales que traigan agua de manantiales más altos, las zonas agrícolas pueden secarse.

---

## El Agua como Recurso de Consumo

Los colonos necesitan beber agua todos los días. Es una necesidad básica con penalización severa si no se cubre.

### Fuentes de agua potable

| Fuente | Disponibilidad | Distancia máxima eficiente |
|---|---|---|
| **Manantial / río / charca** | Directa — el colono bebe al llegar | ~50 m del puesto de trabajo o vivienda |
| **Pozo** | El colono saca agua con un cubo | ~30 m |
| **Cisterna** | Almacenamiento construido. El colono lleva agua desde la fuente | Donde esté la cisterna |
| **Fuente pública** | Infraestructura construida conectada a cisterna o tubería | Punto fijo en la colonia |
| **Tubería con grifo** | Tecnología avanzada. Agua disponible en el punto de consumo | Sin desplazamiento necesario |

### Gestión de la necesidad de agua

- Sin fuente de agua a distancia razonable, el colono dedica tiempo a desplazarse a buscarla — tiempo que no trabaja.
- Con fuentes bien distribuidas por la colonia, el colono bebe casi sin coste de tiempo.
- Una cisterna central bien abastecida puede alimentar fuentes en distintos puntos de la colonia.
- En verano, la demanda de agua sube (más evaporación corporal, más calor).

---

## Infraestructura Hídrica

### Canales y Acequias

Los canales son celdas excavadas por el jugador que crean rutas artificiales para el agua. Son la herramienta más versátil del sistema hídrico.

**Principio:** Un canal es simplemente terreno rebajado. El agua lo sigue porque está más bajo que las celdas adyacentes.

**Construcción:**
- El jugador traza el recorrido del canal (herramienta de trazado libre o en línea recta).
- Los colonos excavan la ruta: coste de trabajo proporcional a la longitud y profundidad.
- El canal debe tener pendiente continua hacia el destino — el jugador no puede hacer el agua subir sin infraestructura adicional.

**Tipos:**

| Tipo | Anchura | Capacidad de caudal | Coste | Tecnología |
|---|---|---|---|---|
| **Acequia** | 0.5–1 m | Baja. Suficiente para riego de campos pequeños | Bajo | Base |
| **Canal** | 1–3 m | Media. Alimenta campos grandes o molinos | Medio | Práctica |
| **Canal principal** | 3–5 m | Alta. Puede alimentar poblaciones enteras | Alto | Investigador |

**Efectos secundarios:**
- Las riberas de los canales generan bioma de ribera en las celdas adyacentes.
- Un canal que llega a una zona árida puede transformarla en tierra cultivable en pocas estaciones.
- Un canal mal trazado que lleva el agua lejos de donde se necesita puede secar zonas que antes recibían riego natural.

**Mantenimiento:**
Los canales acumulan sedimento con el tiempo. Sin limpieza periódica, el caudal se reduce gradualmente hasta bloquearse. Un canal sin limpiar durante varios años puede perder hasta el 80% de su capacidad. La zona de canal tiene que tener colonos asignados a mantenimiento o el jugador debe acordarse de limpiarlos manualmente. El ritmo de sedimentación depende de la cantidad de agua que pasa y del tipo de terreno por el que discurre (los canales en arcilla se obstruyen más rápido que los en roca).

**Compuertas:**
Tecnología media. Permiten controlar el flujo en puntos concretos del canal — abrir o cerrar el paso de agua. Esenciales para gestionar la distribución cuando hay varios canales derivados del mismo río.

### Embalses y Diques

Un embalse es una depresión natural o excavada, sellada con un dique, que almacena agua en época húmeda para liberarla en época seca.

**Construcción del dique:**
- El jugador designa el punto de corte de un valle o depresión.
- Los colonos construyen el muro de contención: tierra compactada, piedra o adobe según tecnología disponible.
- Materiales más resistentes → mayor altura máxima del dique → mayor capacidad de almacenamiento.

**Funcionamiento:**
- El agua fluye al embalse naturalmente desde el río aguas arriba hasta llenarlo.
- El jugador configura el **nivel de lanzamiento**: cuando el embalse alcanza X%, se abre la compuerta de salida y el agua fluye hacia el canal de distribución.
- Sin compuerta de salida, el embalse desborda por el punto más bajo del dique cuando se llena.

**Capacidad:** proporcional al volumen de la depresión sellada (largo × ancho × profundidad media).

**Riesgo:** Si el dique falla (materiales de baja calidad + embalse lleno), se produce una rotura — el agua se libera rápidamente aguas abajo. Daña construcciones en el camino del flujo. Los materiales de mejor calidad reducen este riesgo.

### Terrazas

Las terrazas son escalones planos excavados en una pendiente. Su efecto hídrico es la retención de agua en cada nivel.

- El agua que llegaría a la terraza por lluvia o riego se queda en ese escalón en lugar de escurrir cuesta abajo.
- Cada terraza tiene su propia humedad del suelo, independiente de las terrazas por encima y por debajo.
- Requieren un muro de contención (madera, piedra) para mantener la tierra del escalón en su sitio.
- Son la forma de hacer agricultura de regadío en terreno inclinado sin necesidad de nivelar todo el terreno.

### Cisternas

Una cisterna es un depósito construido de almacenamiento de agua. No genera flujo — almacena agua traída desde otra fuente.

- Se construye en cualquier ubicación (no depende del terreno).
- Los colonos la llenan transportando agua en cántaros desde el manantial, río o pozo más cercano.
- Con tecnología de tuberías, la cisterna puede llenarse por gravedad desde un punto más alto sin intervención manual.
- Funciona como buffer de agua potable para la colonia: si el río se seca temporalmente, la cisterna mantiene el suministro.

**Capacidad:** proporcional al tamaño de la estructura construida.

### Norias y Shadufs

Para elevar agua desde un nivel bajo a uno más alto (contra la gravedad), el jugador necesita maquinaria:

| Dispositivo | Tecnología | Funcionamiento | Capacidad |
|---|---|---|---|
| **Shaduf** | Media | Palanca con contrapeso. Un colono opera manualmente | Baja. Suficiente para un huerto pequeño |
| **Noria de tracción animal** | Media | Rueda de cangilones movida por un animal en círculo | Media. Puede llenar una cisterna o regar campos |
| **Noria hidráulica** | Avanzada | La corriente del río mueve la rueda de cangilones sola | Media-alta. Funciona sin colonos una vez construida |
| **Bomba de vapor** | Avanzada | Eleva agua con motor de vapor. Mucho mayor caudal | Alta. Permite infraestructura urbana de agua |

### Tuberías

Tecnología avanzada. Permiten transportar agua a presión a través de canalizaciones cerradas.

- Requieren un punto de entrada más alto que el punto de salida (principio de vasos comunicantes) o una bomba.
- Eliminan la necesidad de canales abiertos en zonas urbanas densas.
- El jugador puede construir una red de distribución con puntos de consumo (fuentes, abrevaderos, riegos).
- Materiales: barro cocido (tecnología media, frágil), piedra perforada (resistente), metal (avanzado, máxima durabilidad y presión).

---

## Riego Agrícola

El riego es el puente entre la infraestructura hídrica y la producción agrícola.

### Cómo se irriga un campo

Una celda de bancal de cultivo se considera **irrigada** si su humedad del suelo supera el umbral mínimo de la especie cultivada. Esto ocurre cuando:

1. **Lluvia natural** cae en cantidad suficiente (raro en el early game).
2. **Adyacencia a río o canal** — las celdas a menos de 2 m de un cuerpo de agua con flujo se humedecen por infiltración lateral.
3. **Acequia de campo** — el jugador excava pequeñas acequias dentro del propio campo, que distribuyen el agua del canal principal por toda su superficie.
4. **Riego manual** — colonos transportan agua en cántaros y la aplican. Muy lento, solo viable para huertos muy pequeños.

### Acequias de campo (irrigación interna)

Las acequias de campo son surcos excavados dentro de la zona agrícola, más estrechos que los canales:

```
Canal principal (3 m)
  ↓ entra al campo
Acequia de campo (0.3–0.5 m)
  ↓ se ramifica entre los bancales
Humedad del suelo en bancales adyacentes → cultivo irrigado
```

Sin acequias de campo, solo las celdas inmediatamente adyacentes al canal principal reciben riego suficiente. Los bancales más alejados se quedan secos aunque el canal esté a 10 m.

### Eficiencia del riego

| Sistema | Eficiencia hídrica | Coste de trabajo |
|---|---|---|
| Riego manual (cántaros) | Baja (mucha pérdida por evaporación en transporte) | Alto |
| Acequia de campo + gravedad | Media | Bajo una vez construida |
| Terraza con retención | Alta (el agua no se escurre) | Medio (construcción inicial) |
| Tubería con distribución controlada | Muy alta | Bajo operacional, alto de construcción |

---

## Molinos de Agua

Los molinos de agua usan la energía cinética del flujo de un río o canal para mover maquinaria.

**Requisitos:**
- El molino debe construirse en la orilla de una celda con flujo activo.
- El caudal mínimo para operar varía según el tipo de molino (definido en el tech-catalog).
- Mayor caudal = mayor potencia disponible.

**Tipos de molino hidráulico:**

| Tipo | Tecnología | Uso | Caudal mínimo |
|---|---|---|---|
| **Molino harinero** | Media | Muele grano. 50–150 kg/hora | Bajo |
| **Molino de leva** | Avanzada | Mueve mazas para forja o prensa | Medio |
| **Rueda hidráulica general** | Avanzada | Transmite potencia a cualquier maquinaria conectada | Medio–alto |

Un río con poco caudal puede alimentar un molino harinero pero no uno de leva. La decisión de dónde construir infraestructura que aumente el caudal (embalse que regula el flujo, canal que concentra varios afluentes) tiene implicaciones directas en la capacidad energética.

---

## Efectos sobre la Ecología

El sistema hídrico y el ecológico son mutuamente dependientes:

| Acción hídrica | Efecto ecológico |
|---|---|
| Canal llega a zona árida | Humedad sube → posible colonización vegetal → bioma de ribera |
| Deforestación de cuenca | Infiltración cae → manantiales pierden caudal → ríos se reducen |
| Vegetación densa junto al río | Evaporación reducida → más agua llega aguas abajo |
| Embalse construido | Crea lago artificial → ribera en todo el perímetro → alta biodiversidad local |
| Sobreexplotación de acuífero | Nivel freático baja → pozos se agotan → manantiales reducen caudal |

El ciclo de retroalimentación más importante del juego cruza estos dos sistemas: más vegetación → más infiltración → más recarga de acuíferos → más caudal en manantiales → más agua disponible → más vegetación posible.

---

## Visibilidad para el Jugador

### Lo que se ve sin herramientas

- El agua superficial es siempre visible (ríos, charcas, canales llenos).
- El suelo húmedo tiene textura y color distintos al suelo seco.
- Las plantas en zonas bien irrigadas se ven más densas y verdes.
- Un río que pierde caudal se estrecha progresivamente y puede desaparecer.

### Overlay hídrico

El jugador puede activar una **capa de visualización hídrica** que muestra:
- La humedad del suelo por celda (gradiente de color: azul oscuro = muy húmedo, ocre = seco).
- El flujo de agua (flechas o animación de dirección).
- Las zonas de captación de cada manantial (qué área de terreno recarga ese acuífero).

Este overlay es la herramienta de planificación de infraestructura hídrica. Sin él, el jugador trabaja "a ojo" viendo el terreno.

---

## Relación con Otros Sistemas

| Sistema | Relación |
|---|---|
| **Generación del mundo** (`world-generation.md`) | El heightmap define el flujo. Los manantiales se predefinenen la generación |
| **Ecología** (`ecology.md`) | Humedad del suelo = parámetro compartido. Vegetación modifica infiltración y evaporación |
| **Agricultura** (`agriculture.md`) | El riego es la aplicación directa del sistema hídrico a los cultivos |
| **Cocina** (`cooking.md`) | El agua potable es un recurso de consumo diario de los colonos |
| **Energía** (sin doc aún) | Los molinos de agua son la segunda fuente de energía mecánica del juego |
| **Construcción** (`docs/10-sistemas/construccion/edificios`) | Diques, cisternas, tuberías son estructuras construidas con el editor de edificios |

---

## Decisiones de Diseño Tomadas

| # | Decisión | Elección |
|---|---|---|
| H-01 | Nivel de simulación | Fuentes → flujo por gravedad → balance de volumen en cuencas. No física de fluidos real. |
| H-02 | Solo los manantiales son predefinidos | Solo su posición se fija en generación (garantía de gameplay). El recorrido, la acumulación y el tamaño de los cuerpos de agua son emergentes. |
| H-02b | Cuerpos de agua emergentes | Charcas y lagos son consecuencia del volumen S acumulado. Aparecen solo si S ≥ V_min. Su tamaño deriva de S y la geometría, no de un objeto de tamaño fijo. |
| H-03 | Fuentes de agua | Manantiales (posición predefinida, caudal variable), lluvia (indirectamente controlable), pozos (acceso al acuífero) |
| H-04 | Manantiales | Caudal variable estacionalmente. Pueden agotarse por deforestación masiva de su cuenca |
| H-05 | Pozos | Acceden al acuífero local. Tasa máxima de extracción. Sobreexplotación agota el nivel freático |
| H-06 | Canales | Tres tamaños (acequia / canal / canal principal). Requieren pendiente continua hacia el destino |
| H-07 | Compuertas | Tecnología media. Permiten controlar el flujo en puntos del canal |
| H-08 | Embalses | Almacenan agua en depresión sellada con dique. Riesgo de rotura si el dique falla |
| H-09 | Terrazas | Retienen agua en cada escalón. Eficiencia hídrica alta para agricultura en pendiente |
| H-10 | Cisternas | Almacenamiento construido en cualquier ubicación. Se llenan por transporte manual o tubería |
| H-11 | Elevación de agua | Shaduf (manual), noria animal, noria hidráulica, bomba de vapor |
| H-12 | Tuberías | Tecnología avanzada. Materiales: barro cocido → piedra → metal |
| H-13 | Riego de campo | Las celdas a <2 m de un canal se humedecen por infiltración. Más lejos requiere acequias de campo |
| H-14 | Molinos hidráulicos | Requieren caudal mínimo. Mayor caudal = mayor potencia |
| H-15 | Overlay hídrico | Capa de visualización activable. Muestra humedad, flujo y cuencas de captación |
| H-16 | Lluvia | No controlable directamente. Aumenta indirectamente con la reforestación |
| H-17 | Lechos secos | Zonas áridas que fueron ríos/lagos. Si llega agua, se reactivan |
| H-18 | Retroalimentación vegetación-agua | Más vegetación → más infiltración → más recarga → más manantial → más vegetación |
| H-19 | Crecidas | No — los ríos no desbordan ni anegan zonas |
| H-20 | Contaminación del agua | No en scope inicial. Contemplado para fases avanzadas |
| H-21 | Congelación del agua | No — el agua fluye independientemente de la temperatura |
| H-22 | Mantenimiento de canales | Sí — el sedimento se acumula con el tiempo y reduce el caudal. Requiere limpieza periódica por colonos |

---

## Notas de Implementación Futura

- **Contaminación del agua:** Mecánica contemplada para fases avanzadas. No está en el scope inicial.

---

*Este documento es parte del GDD vivo de The Grass. Se actualiza conforme se toman decisiones de diseño.*
