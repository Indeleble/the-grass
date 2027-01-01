---
titulo: Auditoría de la simulación ecológica (auditoría de diseño, sesión C)
sistema: investigacion
estado: borrador
fecha: 2026-12-29
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/ecologia-en-el-proyecto.md
  - docs/30-investigacion/auditoria-de-diseno/base-cientifica-de-la-ecologia.md
  - docs/30-investigacion/auditoria-de-diseno/oportunidades-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/mundo/suelo/especificacion.md
---

# Auditoría de la simulación ecológica

Fase 3 del [encargo](encargo.md), síntesis. Cruza lo que el diseño contiene ([ecologia-en-el-proyecto.md](ecologia-en-el-proyecto.md), sesión A) con lo que dice la ciencia ([base-cientifica-de-la-ecologia.md](base-cientifica-de-la-ecologia.md), sesión B) y da un veredicto por proceso. No repite sus tablas ni sus fuentes: las claves `[Cn]` son las de B. Se juzga el **diseño** (visión y especificaciones), no lo construido. Salvo que se marque otra cosa, los veredictos son [ANALYSIS] y las recomendaciones [PROPOSAL]; las referencias `O-…` son del [catálogo](oportunidades-de-diseno.md).

## 1. La pregunta de la fase

> ¿Tiene la recuperación ecológica profundidad suficiente para sostener la identidad del juego?

**Respuesta.** En lo natural, sí: agua, suelo, plantas individuales y microclima forman un sistema cerrado, verosímil y con sucesión que emerge sin etapas impuestas. En lo jugable, todavía no: la restauración tiene casi un solo gesto (llevar agua), un techo bajo de especies, ninguna consecuencia que salga del sitio donde se actúa y ningún efecto sobre lo que la colonia **puede** hacer. No falta detalle físico; faltan **cuatro conexiones** (sección 7).

Criterio usado para cada proceso, tomado del encargo: no se simula por ser real, sino si da al jugador una decisión que se ve en el mundo.

## 2. Procesos naturales: veredicto

«Diseño» resume la columna de A; «Ciencia» la de B. Veredictos: **Bien** (el nivel actual basta), **Ajustar** (existe, cambiar algo), **Añadir** (falta y paga su coste), **Fuera** (no paga su coste; dejarlo escrito).

| Proceso | Diseño | Ciencia | Veredicto | Motivo |
|---|---|---|---|---|
| Ciclo del agua, escorrentía, crecidas | Completo, con conservación | DOC | **Bien** | Es la presión física legible del juego, como el calor en Frostpunk ([referentes](juegos-de-referencia.md), aprendizaje 4) |
| Precipitación y tipo de año | Regional, sorteada | SIM razonable a 4-8 km [C2] | **Bien** | D14 es defendible; la variedad entre años es fuente de rejugabilidad ([rejugabilidad.md](rejugabilidad.md)) |
| Infiltración | Por sustrato y cobertura | DOC [C3], [C5] | **Bien** | Ya contiene el círculo planta → agua → planta |
| Evaporación y sombra | Lámina, transpiración, sombra | DOC [C15], [C16] | **Ajustar** | Falta el acolchado: restos sobre el suelo que reducen la evaporación. Es barato y da una técnica (O-B3) |
| Humedad del suelo | Cubo por celda con memoria | DOC | **Ajustar** | La materia orgánica debería subir la retención [C3]; hoy aplazado (suelo, regla 11) (O-A3) |
| Acuífero y ribera | Depósito por tramo | DOC [C14] | **Bien** | El umbral de profundidad a partir del cual la ribera sufre es un dato que el jugador puede aprender a leer en los pozos |
| Erosión y sedimento | Aplazados sin fase | DOC [C4], [C29] | **Añadir, mínimo** | Sin ellos el daño no viaja y el pilar 1 pierde su ejemplo (O-C1) |
| Composición del suelo | Estratos fijos | SIM | **Bien** | — |
| Materia orgánica y fertilidad | Sí; salud 0-100 | DOC [C27] | **Bien** | Respeta que se recupera más despacio de lo que se pierde |
| Nutrientes (nitrógeno) | No; las fijadoras «incluidas» en su aporte | DOC [C28]; B sugiere dos valores | **Bien** así | Un segundo número por celda no da una decisión distinta de «rotar y dejar barbecho», que ya existe. Reabrir solo si la ganadería lo pide |
| Costras del suelo | No | DOC [C11] | **Fuera** como sistema | Pueden ser el color del erial y un factor del lavado (O-C1), sin especie propia |
| Sucesión | Emergente, sin etapas | DOC la secuencia [C9]; FIC el ritmo | **Bien**, con un matiz | Ver sección 3: en semiárido no se llega a bosque sin agua extra |
| Interacciones entre especies | Solo sombra y espacio | DOC facilitación [C8] | **Añadir** | La planta nodriza: una plántula sobrevive mejor al abrigo de un arbusto (O-B2) |
| Biodiversidad | Parámetro sin dueño (D3) | DOC como resistencia [C22] | **Ajustar** | Sin número: la mezcla amortigua la sequía ([pregunta 13](preguntas-abiertas.md)) |
| Fauna | Sin diseño | DOC [C20], [C21] | **Añadir, tarde** | Solo dos papeles útiles: polinizar y traer semillas (O-C4) |
| Microclima | Celdas de 8 m | DOC [C14], [C15] | **Ajustar** | Que lo lean también las personas (O-C3) |
| Fuego | Fuera | DOC [C24] | **Fuera por ahora**, por escrito | [Pregunta 15](preguntas-abiertas.md) |
| Salinización | No mencionada | DOC [C23] | **Fuera**, por escrito | Capa invisible; choca con «el estado se ve en el mundo» |
| Umbrales y cambios bruscos | No en la visión | DOC [C6], [C7] | **Ya emergen** | Una cepa agotada o una especie perdida no vuelven: el diseño ya tiene memoria. Basta con no suavizarla |

[ANALYSIS] El balance es bueno: de diecinueve procesos, ocho están bien, cuatro piden un ajuste, tres piden añadirse (dos en versión mínima o tardía), tres se descartan con motivo y uno ya emerge de las reglas. La simulación no necesita más anchura sino mejores puentes.

## 3. La recuperación: lo que dice la ciencia frente a lo que deja hacer el diseño

### 3.1. Tres hallazgos que cambian el diseño
1. **En semiárido, sin ayuda no se llega a bosque** [C9]. Sesenta años de abandono no dan bosque; con setos y posaderos la entrada de encinas se multiplica por diez y por cien [C10]. Consecuencia: la espera sola tiene techo, y por encima de ese techo todo lo que haya es obra del jugador. Es exactamente el papel que D24 quiere dar («hay que merecerlas») y hoy no tiene mecanismo.
2. **Plantar en seco fracasa; proteger lo que rebrota funciona** [C18], [C32]. La forma real de reforestar zonas secas no es el vivero masivo, sino cuidar tocones y plántulas y darles abrigo [C8]. El diseño ya tiene el rebrote de cepa (vegetación, regla 14): le falta el abrigo.
3. **Hay al menos ocho técnicas reales con costes distintos** (tabla de B, 5.2). El diseño aprobado permite bien dos (llevar agua, dejar de talar) y a medias otras dos (enmendar campos, sombra emergente).

### 3.2. Estrategias de restauración propuestas
Cada una es una combinación de reglas físicas, no un edificio. La columna «Cuándo gana» es lo que impide que una domine.

| Estrategia | Qué hace el jugador | Coste | Cuándo gana | Base | Oportunidad |
|---|---|---|---|---|---|
| Llevar agua | Acequia, presa, riego | Obra; el agua falta en otro sitio | Junto al cauce y por debajo de él | DOC | Ya en el diseño |
| Retener la lluvia en la ladera | Medias lunas, cordones de piedra, terrazas | Trabajo repartido; mantenimiento | Lejos y por encima del río, donde no llega una acequia | DOC [C17] | O-B3 |
| Esperar y proteger | Dejar de talar, apartar el paso | Tiempo; renunciar a leña | Donde aún quedan cepas y semillas | DOC [C18] | Ya en el diseño |
| Abrigar | Plantar o dejar arbustos pioneros y sembrar a su sombra | Dos tiempos: primero la nodriza | Sitios secos donde la plántula sola muere | DOC [C8] | O-B2 |
| Hacer suelo | Acolchar con restos, compost, leguminosas | Material que sale de otro sitio | Suelos pobres con algo de agua | DOC [C3], [C16], [C28] | O-A3, O-B3 |
| Traer especies | Recoger semilla, vivero, posaderos | Encontrar la fuente; mortalidad | Cuando el sitio ya está preparado | DOC [C20] | O-B1 |

[HYPOTHESIS] Con estas seis, «dónde llevar el agua» deja de ser la única pregunta: en cada ladera hay una técnica mejor que las otras según su altura respecto al río, su suelo y lo que queda vivo. Si aun así llevar agua domina, se verá en la prueba de números ([hoja de ruta](hoja-de-ruta-de-diseno.md), V3).

[ANALYSIS] Tu meta de estudiar permacultura y agricultura sintrópica cabe aquí sin sistema nuevo: sus principios (estratos, cobertura permanente del suelo, captar el agua donde cae, sucesión dirigida) son las filas 2, 4 y 5 de la tabla.

## 4. Consecuencias de la intervención humana

Se añade a la tabla de A (sección 4) solo el veredicto.

| Intervención | Lo que falta en el diseño | Veredicto |
|---|---|---|
| Tala | Que dañe ladera abajo | Lo cubre O-C1. La tala con rebrote ya es la mejor presión diseñada |
| Agricultura | Que el monocultivo pese de verdad (E-A7 calcula que apenas cambia) | Revisar números; con O-A3 un suelo agotado también retiene menos agua |
| Extracción de agua | Que se note aguas abajo | Probablemente ya emerge del agua simulada; hay que hacerlo legible (O-C5) |
| Terrazas | En la realidad, abandonadas se derrumban [C26] | [PROPOSAL] menor: una terraza sin cuidado se degrada despacio. Da sentido a mantener lo construido; valorar con O-C1 |
| Ganadería | Sin diseño | Cuando se diseñe: el pastoreo en barbecho recupera el suelo más rápido ([referentes](juegos-de-referencia.md), Manor Lords) y el exceso rompe la cobertura [C6] |
| Carbón y vapor | Sin diseño | Es la tensión de largo plazo (O-F3): su coste debe pagarse en leña del propio valle |
| Introducción de especies | Plantar sin comprobar viabilidad | Bien como está. El nopal como invasora es la excepción interesante (O-A2) |
| Contaminación, sal | Excluidas o no mencionadas | Fuera |

[ANALYSIS] El equilibrio que pide el encargo entre explotar, conservar y regenerar existe ya en la tala. Con el lavado de ladera se extiende al conjunto del valle: explotar arriba cuesta abajo.

## 5. Progresión ecológica a lo largo de una partida

### 5.1. Los seis criterios del encargo, tras las propuestas

| Criterio | Diseño aprobado (A, sección 5) | Con las propuestas |
|---|---|---|
| Visible | Sí | Igual; la cobertura como lenguaje principal ([pregunta 18](preguntas-abiertas.md)) |
| Gradual | Sí | Igual |
| Persistente | Sí | Más: el lavado deja laderas peladas y vegas engordadas |
| Funcional | A medias: cambia cantidades | Sí: cada hábitat abre materiales, especies y oficios (O-C2) |
| Interconectado | Dentro de la naturaleza | También entre sitios (O-C1, O-C5) y con las personas (O-C3) |
| Comprensible | Dudoso | Depende de las señales y de poder leer la causa (O-D1, O-D2) |

### 5.2. Escalera de hábitats
[PROPOSAL] No son etapas que el juego asigne (D38 lo prohíbe): son nombres para lo que el jugador ve cuando las reglas han hecho su trabajo. Sirven para pensar qué abre cada uno.

| Hábitat | Qué lo hace posible | Tiempo orientativo (vegetación, regla 3) | Qué podría abrir |
|---|---|---|---|
| Erial | Punto de partida | — | Piedra, arcilla, nopal |
| Herbazal | Algo de humedad | 1-2 estaciones | Pasto, acolchado, primeros polinizadores |
| Matorral | Herbazal estable | 3-5 estaciones | Leña menuda, plantas útiles, abrigo para plántulas |
| Soto de ribera | Agua cerca todo el año | Años | Madera, mimbre, sombra, aves |
| Bosque seco | Matorral como nodriza, suelo hecho | 5-10 años | Madera dura, fruto seco, carbón de calidad |
| Bosque húmedo, humedal | Agua retenida y microclima fresco | 15-30 años | Las especies de D24, caña, fauna de agua, frescor en verano |

### 5.3. El tiempo
[ANALYSIS] Comprimir décadas en años de juego es una ficción elegida a sabiendas (B, 5.4) y es correcta si se respeta el **orden**: la humedad responde en días, la hierba en estaciones, el matorral en años, el suelo y el bosque en generaciones. Ese orden es el que hace que el jugador actúe primero sobre el agua y deje el suelo como obra de fondo. Conviene escribirlo como regla de calibración para todos los parámetros ecológicos.

## 6. Evaluación científica, en resumen

B clasifica dieciocho ideas de la visión (5.5). El resultado, con lo que añade esta síntesis:

| Categoría | Qué cae aquí | Acción |
|---|---|---|
| Documentado | Casi todo: efectos locales de la vegetación, especies húmedas ligadas al agua, sucesión por estratos, polinización por distancia, tala y erosión, dique que seca lo de abajo | Ninguna |
| Simplificación aceptable | Lluvia regional fija, parámetros de 0 a 100, fauna que «llega» | Ninguna |
| Ficción consciente | Sucesión en años en vez de décadas | Mantener el orden entre procesos (5.3) |
| Documentado y ausente | Bosque que no llega solo, nodrizas, fracaso de plantar en seco, suelo que retiene agua, nopal invasor | Propuestas O-B1, O-B2, O-A3, O-A2 |
| Documentado y descartable | Sal del riego, fuego, costras, nitrógeno aparte | Decisión escrita ([pregunta 15](preguntas-abiertas.md)) |
| Hipótesis de diseño | Que leer el valle sin paneles sea suficiente; que varias técnicas eviten una dominante | Validar ([hoja de ruta](hoja-de-ruta-de-diseno.md)) |

[ANALYSIS] No he encontrado en el diseño ninguna mecánica ecológica que contradiga lo documentado. El único punto donde la visión es más optimista que la ciencia es la recuperación espontánea: conviene que el bosque no llegue solo.

Límite de esta evaluación: B leyó sobre todo resúmenes de las fuentes; las cifras son órdenes de magnitud y habría que comprobarlas en el original antes de usarlas como valores.

## 7. Las cuatro conexiones que faltan

1. **Del sitio al sitio de al lado.** Lavado de ladera y agua que falta aguas abajo (O-C1, O-C5).
2. **Del suelo al agua.** Suelo vivo que retiene más (O-A3).
3. **De unas plantas a otras.** Nodrizas y semillas que hay que conseguir (O-B1, O-B2).
4. **Del valle a lo que la colonia puede hacer.** Hábitats que abren materiales, oficios y sitios donde vivir mejor (O-C2, O-C3).

Con ellas la recuperación deja de ser un rendimiento que sube y pasa a ser lo que el encargo pide: algo que influye en la economía, la supervivencia, la progresión y la forma de construir.

## Preguntas abiertas
Las de esta fase son la 2, 3, 4, 5, 13, 15 y 18 de [preguntas-abiertas.md](preguntas-abiertas.md).
