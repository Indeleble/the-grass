---
titulo: Rejugabilidad y longevidad (auditoría de diseño, sesión C)
sistema: investigacion
estado: borrador
fecha: 2026-12-29
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/juegos-de-referencia.md
  - docs/30-investigacion/auditoria-de-diseno/auditoria-de-jugabilidad.md
  - docs/30-investigacion/auditoria-de-diseno/oportunidades-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/direccion-de-diseno-propuesta.md
  - docs/00-vision/descripcion-del-juego.md
---

# Rejugabilidad y longevidad

Fase 6 del [encargo](encargo.md). Dos preguntas distintas: qué hace que una **segunda partida** sea otra experiencia, y qué mantiene el interés **dentro de una partida** de 20, 50 o 100 horas. Se razona sobre el diseño (visión y especificaciones). Las propuestas `O-…` son del [catálogo](oportunidades-de-diseno.md).

## 1. Diagnóstico

[PROJECT] La visión deja elegir la semilla y el tamaño del mapa; el número de colonos, el clima y el punto de inicio no son configurables por ahora (D11, D19; `descripcion-del-juego.md` §5, §6).

[ANALYSIS] Eso no significa que todas las partidas sean iguales: un valle generado con agua y relieve simulados ya cambia dónde se puede vivir y regar. Pero la variación actual es sobre todo **de forma**, no **de estrategia**: en cualquier valle la respuesta es la misma (asentarse junto al cauce, nopal, acequia). La sesión B lo señaló comparando con los juegos que sí se rejuegan, que cambian las condiciones que deciden la estrategia ([juegos-de-referencia.md](juegos-de-referencia.md), aprendizaje 10).

[ANALYSIS] The Grass no puede rejugarse como Against the Storm (partidas cortas repetidas) ni como RimWorld (narrador de amenazas): su partida es larga y sin amenaza exterior. Su rejugabilidad tiene que salir de **dos sitios**: valles que piden planes distintos, y una partida con tantos caminos posibles que nadie los recorra todos en una.

## 2. Fuentes de variedad: ¿cambian decisiones o solo números?

Lista del encargo (§8). «Hoy» es el diseño aprobado.

| Fuente | En el diseño | ¿Cambia decisiones? | Propuesta |
|---|---|---|---|
| Generación de mapas | Valle fluvial con semilla; rasgos del antiguo río (D37) | Poco: cambia la forma, no el plan | Tipos de valle (O-E1) |
| Distribución de recursos | Sustratos y estratos por generación | Sí, en lo local: dónde sembrar, dónde sacar piedra | Que algún recurso clave falte en cada valle y obligue a sustituirlo |
| Biomas | Uno: semiárido mediterráneo (D10) | No | No añadir biomas: es identidad. La variedad va dentro del bioma (umbría, solana, vega, rambla) |
| Condiciones climáticas | Tipo de año sorteado; clima regional fijo (D14) | Sí dentro de la partida (años secos); no entre partidas | Severidad e irregularidad elegibles (O-E2) |
| Recursos limitados | Piedra y metal de ruinas; cepas que se agotan | Sí | Bien |
| Disponibilidad de agua | Un río que baja en verano; acuífero | Es la variable que más decide | Que el generador la varíe de verdad: caudal, manantiales, profundidad del acuífero (O-E1) |
| Condiciones iniciales | 12 colonos, nopalera y soto de arranque | No: siempre iguales | Variar edades y oficios del grupo; más adelante, elegir qué saben |
| Variabilidad ecológica | Ocho especies siempre presentes | No | Qué especies viejas sobreviven en cada valle (O-B1, O-E3) |
| Árbol tecnológico | Sin diseño; «no lineal, por dominios» | — | Que el orden lo marque el valle: qué materiales da antes (O-C2) |
| Estrategias económicas | Nopal domina; una sola vía | No | Equilibrar el primer año (O-A1, O-A2); varias formas de restaurar |
| Eventos | Ninguno inyectado; crecidas, sequías y heladas salen del clima | Sí, y sin guion | Bien. No añadir narrador |
| Objetivos | Ninguno (D4) | — | Metas que nacen del valle (O-C2, O-B1) |
| Exploración | Aplazada (D22) | — | Dentro del valle: rincones con ejemplares viejos y ruinas hacen de exploración local |
| Modelos de asentamiento | Libertad de trazado y terraformación | Poco: no hay razones para una forma u otra | Microclima para las personas (O-C3) y lavado de ladera (O-C1) dan razones |

[ANALYSIS] De catorce fuentes, cinco cambian decisiones de verdad en el diseño aprobado (recursos locales, clima dentro de la partida, recursos limitados, agua y eventos naturales). Las demás cambian números o están vacías. Lo bueno: casi todas se pueden activar con contenido y generación, sin sistemas nuevos.

## 3. Propuestas

### 3.1. Valles con carácter (O-E1)
[PROPOSAL] El generador ya crea un valle fluvial. La propuesta es que sus parámetros se agrupen en tipos reconocibles, cada uno con un problema principal distinto:

| Tipo de valle | Problema principal | Estrategia que pide |
|---|---|---|
| Vega ancha | Mucho llano, río lejos de las laderas; crecidas que lo cubren todo | Acequias largas, defensas contra la crecida, mucho campo |
| Garganta | Poco llano, mucha pendiente, sombra | Terrazas, captación en ladera, asentamiento en altura |
| Valle de manantiales | Río pobre, agua que brota en puntos dispersos | Varios núcleos pequeños, pozos, cuidar el acuífero |
| Valle de ramblas | Agua solo con las tormentas, y de golpe | Retener cada avenida: diques, balsas, medias lunas |

[HYPOTHESIS] Cuatro tipos bastan para que la segunda partida no repita el plan de la primera. Hay que comprobar que el generador puede producirlos sin perder el «inicio garantizado» (D39) ni tu principio de que siempre hay un mínimo de agua y unos pocos árboles resistentes.

### 3.2. Clima elegible (O-E2)
[PROPOSAL] Dos mandos al crear la partida: cuánto llueve de media y cómo de irregular es de un año a otro. Cumple el papel de los narradores de RimWorld (el jugador elige el ritmo de la presión) sin inyectar eventos y sin tocar D14: el clima sigue siendo regional y fijo durante la partida.

### 3.3. Herencia de cada valle (O-E3)
[PROPOSAL] La semilla decide también qué queda del pasado: qué especies exigentes sobreviven y dónde, qué guardan las ruinas, qué huellas dejó el río. Así en un valle el bosque húmedo es alcanzable pronto y la metalurgia tarde, y en otro al revés. Es la versión de The Grass de las «regiones desiguales» de Manor Lords.

### 3.4. Lo que no propongo
- **Biomas distintos.** Diluyen la identidad y multiplican el contenido.
- **Narrador de eventos o amenazas externas.** Contradice D5 y el tono.
- **Progreso que se lleva de una partida a otra.** Es de otro género.
- **Escenarios con objetivo.** D4. Si algún día se quieren, que sean valles con una situación de partida difícil, no con una condición de victoria.

## 4. Longevidad dentro de una partida

### 4.1. El problema
[ANALYSIS] Los juegos sin objetivo más parecidos se critican por lo mismo: cuando la supervivencia está resuelta, no queda nada ([juegos-de-referencia.md](juegos-de-referencia.md), aprendizaje 1). La auditoría de jugabilidad encontró ese mismo hueco en el diseño aprobado a partir del segundo año ([auditoria-de-jugabilidad.md](auditoria-de-jugabilidad.md), 3.4 a 3.6). La visión responde con tres ideas (industria contra restauración, tiempo libre como progreso, generaciones) que no tienen todavía reglas.

### 4.2. Qué sostiene cada tramo
[PROPOSAL] Una partida larga necesita que en cada tramo haya una pregunta nueva, no más cantidad de lo mismo. Las horas son orientativas [HYPOTHESIS]: dependen de a qué velocidad se juegue, y la visión da 12 minutos por año a la velocidad máxima.

| Tramo | Años de juego | Pregunta del jugador | Qué lo sostiene | Depende de |
|---|---|---|---|---|
| Asentarse (0-5 h) | 1-2 | ¿Llegamos al segundo invierno? | Agua, comida, leña, refugio con plazos | Diseño aprobado, con O-A1 y O-A2 |
| Arraigar (5-20 h) | 2-15 | ¿Dónde llevo el agua y qué ladera trabajo? | Acequias, presas, terrazas, captación; el suelo empieza a responder; primer organizador | O-B3, O-A3, O-D3 |
| Extender (20-50 h) | 15-60 | ¿Qué hábitat levanto y para conseguir qué? | Semillas, nodrizas, hábitats que abren materiales y técnicas; segunda y tercera generación | O-B1, O-B2, O-C2, O-F2 |
| Elegir (50-100 h) | 60-150 | ¿Cuánta industria aguanta este valle? | Carbón y vapor que piden más leña de la que el bosque joven da; herramientas potentes para restaurar | O-F3, energía |
| Legar (100 h o más) | 150 o más | ¿Qué valle dejamos? | Tiempo libre, bosques funerarios, cuidar lo conseguido frente a años malos, repoblar lo perdido | O-F1, ánimo, ocio |

### 4.3. Lo que evita que se apague
1. **La presión no desaparece, cambia de sitio.** El agua de verano sigue siendo finita: cada mejora la reparte de otra manera (O-C5). Más población y más verde piden más agua.
2. **El éxito crea deberes.** Un valle restaurado tiene más que perder: suelo que se lava si se tala mal, especies que se pueden extinguir, técnicas que mueren con su maestro.
3. **Siempre hay una puerta a una generación de distancia.** El bosque húmedo tarda entre quince y treinta años (vegetación, regla 3): quien lo empieza no lo ve, lo ven sus hijos. Es el gancho generacional convertido en plan.
4. **El jugador puede dejar de hacer.** Con organizadores, lo rutinario se delega y la atención queda libre para la pregunta nueva del tramo.

[HYPOTHESIS] Que esto baste para 100 horas no se puede afirmar sobre el papel. Es la hipótesis principal de la [hoja de ruta](hoja-de-ruta-de-diseno.md) (V1).

## 5. Qué hace empezar una segunda partida
[ANALYSIS] Con lo propuesto, tres motivos:
- **Otro valle, otro problema** (garganta después de vega).
- **Otro camino:** en la primera partida se restauró con agua del río; en la segunda se prueba la ladera, o se evita el carbón.
- **Hacerlo mejor:** las decisiones irreversibles de la primera (la ladera lavada, los alisos perdidos) son lecciones que piden revancha.

## Preguntas abiertas
La 9 (qué cambia de una partida a otra) y la 1 (qué mantiene el interés) de [preguntas-abiertas.md](preguntas-abiertas.md).
