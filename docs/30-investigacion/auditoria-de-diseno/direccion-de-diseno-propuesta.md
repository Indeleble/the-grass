---
titulo: Dirección de diseño propuesta (auditoría de diseño, sesión C)
sistema: investigacion
estado: borrador
fecha: 2026-12-29
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/30-investigacion/auditoria-de-diseno/resumen-ejecutivo.md
  - docs/30-investigacion/auditoria-de-diseno/oportunidades-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/rejugabilidad.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
---

# Dirección de diseño propuesta

Fase 8 del [encargo](encargo.md). Todo el documento es [PROPOSAL]: no sustituye a la visión ni a los pilares aprobados, y no cambia ninguno. Dice qué mantendría, qué completaría y dónde pondría los límites. Las decisiones que necesita están en [preguntas-abiertas.md](preguntas-abiertas.md); las referencias `O-…` son del [catálogo](oportunidades-de-diseno.md).

Donde el encargo y la visión aprobada chocan (exploración como pilar, steampunk, vehículos), se ha seguido la visión (pregunta 16).

## 1. Identidad

**Qué es.** The Grass es un juego de colonia sobre hacer habitable un valle seco. Un grupo de refugiados se asienta junto a un río casi agotado; el jugador decide a dónde va el agua, qué se planta y cuánto se toma, y el valle responde despacio y a la vista. La colonia vive de lo que el valle es capaz de sostener, y eso cambia con cada generación.

**Qué experiencia ofrece.** La de un hortelano con siglos por delante: leer el terreno, intervenir poco y bien, esperar, y ver que lo hecho permanece. La satisfacción no viene de crecer, sino de que un sitio que era polvo dé sombra.

**Qué lo diferencia.** Tres cosas juntas que ningún referente estudiado reúne ([juegos-de-referencia.md](juegos-de-referencia.md), matriz):
- restaurar es la forma de sobrevivir, no un adorno ni un objetivo aparte (lo que le falta a Terra Nil);
- el progreso se ve en el paisaje y no en indicadores (lo contrario de Surviving Mars);
- quien empieza una obra no siempre la ve acabada: la partida se mide en generaciones.

**Una frase.** *Lleva el agua, cuida el suelo, y deja a tus nietos un valle mejor que el que encontraste.*

## 2. Pilares

Mantengo los cinco pilares aprobados y el principio transversal, en su orden de protección (1 > 3 > 2 > 5 > 4). Propongo completar tres con una cláusula y no añadir ninguno. Cada fila de «Cómo comprobarlo» es una pregunta que una revisión de diseño o una prueba con jugadores puede responder con sí o no.

### Pilar 1. El ecosistema es la infraestructura
- **Qué significa.** Agua, suelo y vegetación simulados deciden lo que la colonia puede hacer, y lo que hace los transforma.
- **Experiencia.** Mirar una ladera y ver un plan.
- **Mecánicas.** Hidrología, suelo, vegetación individual, microclima, terraformación, acequias y presas.
- **Cláusulas que propongo.** (a) *El valle abre puertas:* un lugar recuperado permite cosas nuevas, no solo más cantidad (O-C2, O-B1). (b) *El valle es uno:* lo que se hace en un sitio llega a otro (O-C1, O-C5).
- **Relación.** Da el material al pilar 4 y el escenario al 5; el 3 es su contabilidad.
- **Cómo comprobarlo.** ¿Hay algo que la colonia solo puede hacer porque un sitio ha mejorado? ¿Puede el jugador nombrar un daño que causó lejos de donde actuó?

### Pilar 3. Nada desaparece
- **Qué significa.** Todo lo que se toma sale de algún sitio y todo lo que sobra va a algún sitio.
- **Experiencia.** Ningún atajo sale gratis; ningún residuo es solo basura.
- **Mecánicas.** Conservación del agua, subproductos con destino, suelo que viaja con la tierra, tocones.
- **Cláusula que propongo.** Aplicarlo también al suelo que se lava (llega abajo) y a la masa de lo que se quema (O-C1, O-A4).
- **Relación.** Hace justo al pilar 1 y da coste a la industria del 4.
- **Cómo comprobarlo.** En cualquier cadena, ¿se puede seguir cada kilo hasta un lugar del mapa?

### Pilar 2. Condiciones, no órdenes
- **Qué significa.** El jugador prepara el sitio y las reglas; plantas y personas responden.
- **Experiencia.** Diseñar y observar, no empujar.
- **Mecánicas.** Zonas, trazado de caminos y canales, prioridades, organizadores (D41).
- **Cláusula que propongo.** Extenderlo a la restauración: no hay edificios que reforestan, hay condiciones que el jugador crea (sombra, abrigo, humedad, semilla) (pregunta 5).
- **Relación.** Es la forma de actuar sobre el pilar 1 y la defensa contra la microgestión.
- **Cómo comprobarlo.** ¿Crece el número de acciones por hora con el tamaño de la colonia? No debería.

### Pilar 5. Una comunidad de generaciones
- **Qué significa.** Personas con nombre que heredan, aprenden un oficio y mueren.
- **Experiencia.** Apego, y la sensación de trabajar para otros.
- **Mecánicas.** Ciclo de vida, atributos heredados, oficio en tres niveles, árbol del difunto.
- **Sin cambios.** Solo pide que sus efectos se vean: la técnica perdida, el aprendiz que ya es maestro (O-F2).
- **Relación.** Pone el reloj largo a los pilares 1 y 4.
- **Cómo comprobarlo.** ¿Recuerda el jugador a alguien por lo que hizo en el valle?

### Pilar 4. Conocimiento recuperado, no regalado
- **Qué significa.** Se sabe que las cosas existieron; hacerlas exige práctica, materiales, alguien que investigue y a veces un libro.
- **Experiencia.** Cada técnica es una conquista que se puede perder.
- **Mecánicas.** Práctica acumulada, investigador, ruinas, techo en la electricidad temprana.
- **Cláusula que propongo.** Que el material de cada técnica salga del valle recuperado: así la tecnología no es un árbol aparte, sino otra consecuencia de restaurar (O-C2).
- **Relación.** Depende del 1 para el material y del 5 para la memoria.
- **Cómo comprobarlo.** ¿Cambia el orden en que se recuperan las técnicas de un valle a otro?

### Principio transversal. El estado del mundo se ve en el mundo
- Se mantiene, con su regla de no avisar de lo que podría pasar. Pide una obligación a cambio: un catálogo de rastros físicos de lo ya ocurrido (O-D1) y poder leer la causa en la ficha del sitio (O-D2).
- **Cómo comprobarlo.** ¿Puede un jugador explicar por qué murió una planta sin abrir ningún panel?

## 3. Bucles fundamentales

### 3.1. El bucle central
1. **Leer** el sitio: agua, pendiente, suelo, qué crece ya.
2. **Intervenir:** mover agua o tierra, dar sombra o abrigo, sembrar, dejar de tocar.
3. **Esperar** y hacer otra cosa.
4. **Ver** la respuesta en el paisaje.
5. **Vivir de ello:** comida, materiales, sitios mejores.
6. **Lo conseguido abre lo siguiente:** un material, una especie, una técnica, un rincón que ahora admite algo más exigente. Vuelta al 1, en otro sitio o con otra ambición.

El paso 6 es el que falta en el diseño aprobado y el que convierte la cadena de la visión («agua → suelo → vegetación → comida → población → tecnología») en una sucesión de decisiones.

### 3.2. Por escalas

| Escala | Qué hace el jugador | Por qué apetece repetirlo |
|---|---|---|
| Segundos | Trazar una acequia, una terraza, un camino | El trazo se adapta al terreno y el agua responde al momento |
| Minutos | Delimitar zonas, repartir gente, mirar cómo baja el agua | Cada sitio es distinto: no hay plantilla |
| Estación | Sembrar a tiempo, guardar para el verano, reparar tras la crecida | El calendario pone plazos sin que nadie los anuncie |
| Años | Elegir qué ladera trabajar y con qué técnica | Se ve el resultado de lo que se hizo hace años |
| Generación | Empezar lo que tardará décadas; formar a quien lo continúe | Lo irreversible pesa; lo logrado queda |

### 3.3. Las tensiones que lo mantienen vivo
- **Agua de verano:** siempre finita; cada uso se la quita a otro.
- **Tomar o dejar:** leña hoy o bosque mañana; campo hoy o suelo mañana.
- **Arriba y abajo:** lo que conviene a la ladera puede dañar a la vega, y al revés.
- **Manos y oficio:** pocas personas, y las que saben tardan en formarse.
- **Industria o paciencia:** en el tramo tardío, hacer más rápido con máquinas que comen bosque.

Ninguna viene de fuera ni necesita guion.

## 4. Progresión global

Sin hitos (D4): los tramos son lo que suele ocurrir, no niveles. El detalle por horas está en [rejugabilidad.md](rejugabilidad.md), 4.2.

| Tramo | El valle | La colonia | Lo que se abre |
|---|---|---|---|
| Asentarse | Un hilo de agua, soto ralo, nopal | Doce personas, todo a mano | Sobrevivir al primer año |
| Arraigar | Primeras acequias y presas; hierba donde llega el agua | Primer organizador, oficios que suben | Regadío, terrazas, captación en ladera |
| Extender | Matorral y soto que avanzan; suelo que responde | Segunda generación, maestros | Semillas, vivero, materiales de cada hábitat, técnicas nuevas |
| Elegir | Bosque joven; primeras zonas frescas en verano | Cientos de personas, talleres | Energía mecánica, carbón, vapor: más capacidad a cambio de bosque |
| Legar | Bosque maduro y humedal donde se ha merecido | Tiempo libre, bosques funerarios | Cuidar, repoblar, embellecer; electricidad temprana |

Tres escaleras suben a la vez y se necesitan: la del **valle** (hábitats), la del **saber** (técnicas) y la de la **comunidad** (organización y tiempo libre). Ninguna se puede subir sola: esa dependencia es la progresión.

## 5. Sistemas fundamentales

| Grupo | Sistemas | Papel |
|---|---|---|
| Imprescindibles para la identidad | Hidrología y obras hidráulicas; suelo; vegetación; clima y microclima; terraformación; herramientas de trazado | Son el juego |
| Imprescindibles para que haya partida | Necesidades, trabajo y organizador, ciclo de vida, cultivos, recolección, almacenamiento, edificios | Dan la presión y las manos |
| Imprescindibles para el tramo largo | Semillas y reforestación; materiales por hábitat; oficios y técnicas; investigación | Dan las metas |
| Importantes, más tarde | Ánimo y ocio; fauna (dos papeles); ganadería; energía | Dan la tensión tardía y el tiempo libre |
| Soporte | Ficha del sitio, señales, capas de información | Hacen legible todo lo anterior |

[ANALYSIS] El tercer grupo es el que hoy no tiene especificación y el que más pesa en la pregunta central. No pide simulación nueva: pide contenido y reglas sobre lo ya diseñado.

## 6. Señas de identidad

1. **El agua se construye.** Acequias, presas y terrazas con agua que se comporta como agua.
2. **El verde sigue al agua, y no se ordena.** Nadie coloca un bosque: se le prepara el sitio.
3. **El valle recuerda.** Lo bueno y lo malo quedan a la vista durante generaciones.
4. **El saber vive en personas.** Una técnica existe mientras viva quien la domina.
5. **El valle abre puertas.** Lo que se puede hacer depende de lo que se ha sabido recuperar.

## 7. Límites

### Lo que The Grass no debería ser
- Un juego de barras de restauración o de porcentaje de valle recuperado.
- Un constructor de cadenas de producción con la naturaleza de fondo.
- Un juego de amenazas externas, combate o eventos lanzados por un narrador.
- Un rompecabezas con solución (Terra Nil) ni un simulador que exija cálculo (Oxygen Not Included).
- Un juego contemplativo sin presión: restaurar tiene que seguir siendo necesario.

### Mecánicas a evitar
- Edificios que restauran por radio de efecto.
- Desbloqueos por población o por tiempo.
- Bonificaciones planas («+10 % de cosecha junto al bosque») en lugar de causas físicas.
- Avisos de lo que va a pasar y marcas permanentes de lo que hizo el jugador.
- Cualquier tarea que crezca en clics con el tamaño de la colonia.

### Lo que no merece simularse
- Lluvia que cambia por reforestar (D14), contaminación del agua (D12), sal del riego.
- Nutrientes por separado, costras del suelo como especie, animales uno a uno.
- Transporte de tierra por erosión que cambie el relieve: basta el lavado de lo fértil.
- La eficiencia del colono hora a hora más allá de lo que se pueda ver en el mundo.
- Más biomas: un solo clima, con mucha variedad dentro.

## Preguntas abiertas
Esta dirección depende sobre todo de las preguntas 1 a 6 de [preguntas-abiertas.md](preguntas-abiertas.md). Si la respuesta a la 1 no es «el valle abre puertas», las secciones 3.1, 4 y 6 hay que rehacerlas.
