---
titulo: Resumen ejecutivo (auditoría de diseño, sesión C)
sistema: investigacion
estado: borrador
fecha: 2026-12-29
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/README.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
  - docs/30-investigacion/auditoria-de-diseno/direccion-de-diseno-propuesta.md
  - docs/30-investigacion/auditoria-de-diseno/oportunidades-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/hoja-de-ruta-de-diseno.md
---

# Resumen ejecutivo

Síntesis de la auditoría (sesión C). Se razona solo sobre el **diseño**: la visión, las especificaciones aprobadas, la ecología y los juegos de referencia. Lo que el juego hace hoy no cuenta aquí, porque está en fase de investigación técnica ([README](README.md), «Lectura del usuario»). Todo lo que sigue es análisis o propuesta: nada está decidido ni pasa a ser trabajo sin tu aprobación.

## Diagnóstico en una frase

El diseño tiene una identidad fuerte y poco común, y una naturaleza muy bien pensada; lo que le falta es decidir **qué quiere conseguir el jugador cuando la colonia ya no pasa hambre**.

## Lo que ya es fuerte

1. **Una idea que nadie más tiene entera.** Llevar el agua, ver que el verde la sigue y vivir de lo que el valle da. Ningún juego de los quince estudiados une agua, suelo, plantas y supervivencia sitio a sitio ([juegos-de-referencia.md](juegos-de-referencia.md), aprendizaje 3).
2. **Una naturaleza coherente y con base científica.** Casi todo lo que promete la visión está documentado por la ciencia o es una simplificación razonable ([base-cientifica-de-la-ecologia.md](base-cientifica-de-la-ecologia.md), 5.5). Agua, suelo, plantas y microclima se influyen entre sí sin trucos.
3. **El progreso es el paisaje, no una barra.** Sin indicadores globales, lo que se ha hecho queda a la vista: terrazas, tocones, bosques funerarios.
4. **Personas con oficio y herencia.** Las técnicas que se pierden si muere el maestro no aparecen en ningún referente.
5. **Buenas decisiones sobre el terreno:** dónde sembrar, cuánto talar, dónde abrir una acequia. Ninguna tiene una única respuesta correcta.

## Lo que falta en el diseño

1. **El tramo largo de la partida.** Las especificaciones aprobadas cubren bien el primer año. Después no hay nada nuevo que conseguir: tecnología, energía, especies nuevas, fauna y estado ecológico son una línea en la visión. Los juegos parecidos sin objetivo (Banished, Timberborn, Manor Lords) reciben siempre la misma crítica: cuando la colonia está a salvo, se acaba el interés.
2. **El valle da cantidades, no posibilidades.** Un valle más verde da más leña y más cosecha, pero no permite hacer nada que antes no se pudiera. El pilar 1 promete lo segundo.
3. **El daño no viaja.** Talar una ladera perjudica a esa ladera, no a lo que hay debajo. El ejemplo del propio pilar 1 (la erosión ladera abajo) no tiene reglas que lo sostengan. Sin eso, el valle se cuida trozo a trozo y no como un todo.
4. **Casi una sola forma de restaurar:** llevar agua. La ciencia ofrece al menos ocho técnicas reales con costes distintos (plantas que protegen a otras, captar la lluvia en la ladera, acolchar, proteger lo que rebrota…) y varias coinciden con la permacultura que quieres estudiar.
5. **Las especies que «hay que merecer» no tienen por dónde llegar.** Es la meta más natural del juego y no tiene camino.
6. **El primer año tiene respuestas únicas:** el nopal resuelve la comida y la comida no se estropea, así que acopiar siempre es lo correcto. Ya se sabía desde noviembre; sigue pendiente.
7. **Poca diferencia entre una partida y otra:** solo cambian la semilla y el tamaño del mapa.
8. **Entender por qué pasan las cosas.** Sin avisos de lo que va a pasar (decisión tuya, coherente con el tono), el mundo tiene que enseñar sus señales, y esas señales están sin diseñar.

## La dirección que propongo

No cambia los cinco pilares ni el sandbox sin victoria. Los completa en tres puntos ([direccion-de-diseno-propuesta.md](direccion-de-diseno-propuesta.md)):

1. **El valle abre puertas.** Cada tipo de lugar recuperado (herbazal, matorral, soto, bosque de ribera, humedal) da materiales, plantas, animales y sitios que antes no existían, y con ellos oficios y técnicas nuevas. Las metas salen del valle, no de una lista de hitos.
2. **El valle se puede romper entero.** Una forma mínima de erosión: el suelo desnudo en pendiente pierde su parte fértil con la lluvia, y esa parte llega abajo. Da sentido a terrazas, setos y a no talar donde no se debe.
3. **Varias maneras de restaurar.** Semillas como recurso, plantas nodriza, captación de lluvia en ladera y suelo vivo que retiene más agua. Todas con respaldo científico y todas visibles en el paisaje.

Con eso, la respuesta a «¿qué decide el jugador durante 50 horas?» pasa a ser: **qué parte del valle hacer habitable ahora, con qué técnica, para conseguir qué, y a costa de qué otro sitio**. El detalle por horas está en [rejugabilidad.md](rejugabilidad.md).

## Lo que conviene no hacer

- Convertir la restauración en barras o porcentajes (lo que hace Surviving Mars).
- Añadir amenazas de fuera o un narrador de eventos para crear tensión.
- Exigir cálculo o menús para entender el valle (el coste de Oxygen Not Included y Dwarf Fortress).
- Añadir sistemas porque existen en la realidad: la sal del riego y el fuego son reales, pero hoy no pagan su complejidad. Propongo dejar esa decisión por escrito.

## Qué necesito de ti

Dieciocho preguntas en [preguntas-abiertas.md](preguntas-abiertas.md), ordenadas por importancia y con una opción recomendada cada una. Las cinco primeras deciden casi todo lo demás:

1. Qué mantiene el interés cuando la colonia ya está a salvo.
2. Si el daño debe viajar ladera abajo (erosión mínima).
3. Cómo llegan al valle las especies nuevas.
4. Si un suelo recuperado debe retener más agua.
5. Si la permacultura entra como reglas de la naturaleza o como herramientas.

## Dónde está cada cosa

| Documento | Qué contiene |
|---|---|
| [preguntas-abiertas.md](preguntas-abiertas.md) | Las decisiones que necesito, una a una |
| [direccion-de-diseno-propuesta.md](direccion-de-diseno-propuesta.md) | Identidad, pilares, bucles, progresión y límites |
| [auditoria-de-simulacion-ecologica.md](auditoria-de-simulacion-ecologica.md) | Qué procesos naturales merecen estar y con cuánto detalle |
| [oportunidades-de-diseno.md](oportunidades-de-diseno.md) | Catálogo de propuestas con prioridad |
| [rejugabilidad.md](rejugabilidad.md) | Qué hace distinta una partida y cómo aguantar 100 horas |
| [hoja-de-ruta-de-diseno.md](hoja-de-ruta-de-diseno.md) | En qué orden diseñar y validar |
