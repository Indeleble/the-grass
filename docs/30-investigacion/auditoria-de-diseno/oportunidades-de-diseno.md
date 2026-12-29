---
titulo: Oportunidades de diseño (auditoría de diseño, sesión C)
sistema: investigacion
estado: borrador
fecha: 2026-12-29
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/auditoria-de-jugabilidad.md
  - docs/30-investigacion/auditoria-de-diseno/interacciones-entre-sistemas.md
  - docs/30-investigacion/auditoria-de-diseno/auditoria-de-simulacion-ecologica.md
  - docs/30-investigacion/auditoria-de-diseno/juegos-de-referencia.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
---

# Oportunidades de diseño

Fase 5 del [encargo](encargo.md). Catálogo de propuestas, todas [PROPOSAL]: ninguna está aprobada ni se convierte en ADR, épica o historia. Salen de los huecos que señalaron A y B; aquí no se repite la evidencia, se enlaza.

**Cómo leer cada ficha.** «Diseño actual» es lo que dicen la visión y las especificaciones aprobadas, no lo construido. La última línea resume: complejidad (S, M, L), impacto en jugabilidad y en rejugabilidad (alto, medio, bajo) y viabilidad técnica, que es una estimación sin medir [HYPOTHESIS]. Prioridad: **P0** fundamental para la identidad, **P1** importante, **P2** mejora significativa, **P3** interesante.

**Las cinco P0:** O-C2, O-C1, O-B1, O-A3 y O-D1. Juntas cierran las cuatro conexiones que faltan ([auditoría ecológica](auditoria-de-simulacion-ecologica.md), 7) y la legibilidad.

## A. Mejoras sobre sistemas ya diseñados

### O-A1. Comida que se estropea · P1
- **Detectado / diseño actual:** la comida no caduca; acopiar siempre es lo correcto y el verano no aprieta (revisión cruzada D-A2, E-A6).
- **Propuesta:** cada alimento dura un tiempo según dónde se guarde; secar, ahumar o una despensa fresca lo alargan.
- **Ejemplo:** la fruta del nopal de otoño no llega a primavera salvo seca; una bodega excavada en la umbría conserva el doble que un cobertizo al sol.
- **Afecta a / depende de:** necesidades, almacenamiento, procesos, cocina, microclima.
- **Beneficios / riesgos:** devuelve la tensión estacional y da uso al frescor; riesgo de contabilidad pesada si hay muchas clases de comida.
- **Valoración:** M · jugabilidad alta · rejugabilidad baja · viabilidad alta.

### O-A2. El nopal, planta de dos caras · P1
- **Detectado / diseño actual:** domina la comida con una décima parte del terreno (D-A1); en la realidad es invasora y tiene plaga propia ([base científica](base-cientifica-de-la-ecologia.md), 5.3).
- **Propuesta:** tras ajustar sus números, el nopal se extiende solo por lo seco y ocupa el sitio de otras pioneras; un nopalar grande y único es vulnerable a la cochinilla.
- **Ejemplo:** el nopalar que salvó a la primera generación cubre veinte años después la ladera donde la tercera quiere encinas.
- **Afecta a / depende de:** vegetación, recolección; la plaga pide un mínimo de O-C4.
- **Beneficios / riesgos:** una decisión con cola larga; riesgo de castigar al jugador novato si la plaga llega pronto.
- **Valoración:** S-M · jugabilidad media · rejugabilidad media · viabilidad alta.

### O-A3. Suelo vivo que retiene agua · P0
- **Detectado / diseño actual:** la materia orgánica no cambia el agua del suelo (suelo, regla 11); la ciencia sí lo documenta.
- **Propuesta:** la retención de cada celda sube un poco con su materia orgánica. Sin sistema nuevo: un factor en una fórmula ya existente.
- **Ejemplo:** el bancal acolchado y abonado durante diez años aguanta verde dos semanas más de verano que el de al lado.
- **Afecta a / depende de:** suelo, hidrología (ambas aprobadas: cambio por su camino formal).
- **Beneficios / riesgos:** cierra el círculo que hace que restaurar se refuerce; riesgo de bucle desbocado si el factor es grande: debe tener techo.
- **Valoración:** S · jugabilidad alta · rejugabilidad media · viabilidad alta (coste de reabrir dos especificaciones).

### O-A4. Destino para la madera y para lo que se quema · P2
- **Detectado / diseño actual:** la madera sobra y parte de la masa quemada no aparece (E-A4, E-A8).
- **Propuesta:** más usos que compitan por la misma madera (pasarelas, compuertas, entibado, carbón, mantenimiento) y que el resto de la quema sea ceniza y humo con destino.
- **Ejemplo:** el invierno frío obliga a elegir entre reparar la compuerta o quemar los tablones.
- **Afecta a / depende de:** procesos, obras, edificios, obras hidráulicas.
- **Beneficios / riesgos:** el pilar 3 se cumple en la cuenta; riesgo bajo.
- **Valoración:** S · jugabilidad media · rejugabilidad baja · viabilidad alta.

## B. Mecánicas nuevas

### O-B1. Semillas como recurso · P0
- **Detectado / diseño actual:** las especies de D24 no tienen por dónde llegar; plantar es un comando de validación (vegetación, reglas 2, 16, 29).
- **Propuesta:** la semilla de cada especie se recoge de ejemplares adultos. El generador deja unos pocos ejemplares viejos de especies exigentes en los mejores rincones. Un vivero cría plántulas; sembrar donde no toca las mata, como ya dice la regla.
- **Ejemplo:** el jugador descubre tres alisos en un barranco húmedo; cuidarlos y multiplicarlos es su proyecto de la década.
- **Afecta a / depende de:** vegetación, generación del mapa, zonas, reforestación (sin especificación).
- **Beneficios / riesgos:** da metas propias sin hitos y hace irrepetible cada valle; riesgo: perder los últimos ejemplares cierra una puerta para siempre (coherente, pero duro).
- **Valoración:** M · jugabilidad alta · rejugabilidad alta · viabilidad alta.

### O-B2. Plantas nodriza y regeneración protegida · P1
- **Detectado / diseño actual:** entre plantas solo hay competencia por luz y espacio; la ciencia documenta que el arbusto protege a la plántula en clima seco.
- **Propuesta:** una plántula a la sombra parcial de un arbusto pierde menos agua y sufre menos calor; cuando crece, compite con él. Sale casi entera del microclima ya diseñado.
- **Ejemplo:** las encinas sembradas en claro mueren el primer verano; las sembradas entre retamas, no.
- **Afecta a / depende de:** vegetación, microclima.
- **Beneficios / riesgos:** el matorral deja de ser un estorbo que desbrozar y pasa a ser una herramienta; riesgo: que no se entienda sin O-D2.
- **Valoración:** S · jugabilidad alta · rejugabilidad media · viabilidad alta.

### O-B3. Retener la lluvia en la ladera · P1
- **Detectado / diseño actual:** casi toda la restauración depende de traer agua del río; lejos y por encima del cauce no hay técnica.
- **Propuesta:** obras pequeñas de tierra y piedra (medias lunas, cordones, hoyos de siembra) hechas con la terraformación existente a escala menuda, más acolchado con restos vegetales que reduce la evaporación.
- **Ejemplo:** una ladera con cuarenta medias lunas verdea tras la primera tormenta sin una gota del río.
- **Afecta a / depende de:** terraformación, hidrología, suelo, herramientas de trazado (un patrón repetido, no cuarenta trazos).
- **Beneficios / riesgos:** segunda estrategia real de restauración y puerta natural a la permacultura; riesgo de microgestión si cada pieza se coloca a mano.
- **Valoración:** M · jugabilidad alta · rejugabilidad alta · viabilidad media (obras menores que la celda de 2 m).

### O-B4. Fuego · P3
- **Detectado / diseño actual:** fuera; es la perturbación mediterránea típica.
- **Propuesta:** aplazarlo con una decisión escrita. Si entra, que sea por la leña y el matorral seco acumulados, con rebrote después.
- **Afecta a / depende de:** vegetación, clima, edificios.
- **Beneficios / riesgos:** tensión de largo plazo que crece con el éxito; riesgo alto de frustración sin avisos previos.
- **Valoración:** L · jugabilidad media · rejugabilidad media · viabilidad media.

### O-B5. Sal del riego · P3
- **Propuesta:** descartarla por escrito, como la contaminación del agua. Es real, pero invisible y exige una capa más por celda.
- **Valoración:** M · jugabilidad baja · rejugabilidad baja · viabilidad alta.

## C. Interacciones entre sistemas

### O-C1. El suelo desnudo en pendiente se lava · P0
- **Detectado / diseño actual:** erosión aplazada; el ejemplo del pilar 1 sin soporte (suelo, regla 12; riesgo R5).
- **Propuesta:** con cada lluvia, una celda en pendiente y sin cobertura pierde materia orgánica en proporción a la escorrentía; lo perdido se suma a las celdas donde el agua se remansa. El relieve no cambia.
- **Ejemplo:** tras talar el pinar de la ladera, la huerta de abajo mejora dos años (recibe el suelo) y la ladera queda pelada para una generación.
- **Afecta a / depende de:** suelo, hidrología, vegetación, terraformación (terrazas y setos como defensa).
- **Beneficios / riesgos:** el valle se cuida como un todo; riesgo: efecto lento y poco visible si no cambia el color del suelo.
- **Valoración:** M · jugabilidad alta · rejugabilidad media · viabilidad alta (usa el flujo que ya se calcula).

### O-C2. El valle abre puertas · P0
- **Detectado / diseño actual:** el valle da cantidades; ningún estado del ecosistema cambia lo que la colonia puede hacer ([interacciones](interacciones-entre-sistemas.md), 3).
- **Propuesta:** materiales, plantas útiles y animales que solo existen en ciertos hábitats, y técnicas que los necesitan. Sin lista de desbloqueos: si hay mimbre, alguien puede hacer cestos; si hay caña, techos mejores.
- **Ejemplo:** la colonia no puede hacer compuertas estancas hasta tener madera dura, que solo da un bosque que tarda una generación.
- **Afecta a / depende de:** recursos, procesos, tecnologías (sin especificación), vegetación. La tabla de hábitats está en la [auditoría ecológica](auditoria-de-simulacion-ecologica.md), 5.2.
- **Beneficios / riesgos:** responde a la pregunta central y une los pilares 1 y 4; riesgo: convertirse en un árbol de desbloqueos disfrazado si cada hábitat da una sola cosa.
- **Valoración:** L (es contenido, no sistema) · jugabilidad alta · rejugabilidad alta · viabilidad alta.

### O-C3. El microclima también es para las personas · P1
- **Detectado / diseño actual:** el microclima solo lo leen las plantas y la leña del invierno.
- **Propuesta:** el calor del verano cansa; la sombra y el agua cercana alivian. Descanso, ánimo y conservación de la comida leen la temperatura local.
- **Ejemplo:** el barrio bajo los chopos duerme mejor en agosto que el de la solana.
- **Afecta a / depende de:** necesidades, ánimo y salud (sin especificación), edificios, ocio.
- **Beneficios / riesgos:** razones ecológicas para la forma del asentamiento; riesgo: otro factor invisible si no se ve en el comportamiento de los colonos.
- **Valoración:** M · jugabilidad media · rejugabilidad media · viabilidad alta.

### O-C4. Fauna con dos oficios · P2
- **Detectado / diseño actual:** fauna sin diseño; D26 pide que la biodiversidad cercana mejore los cultivos.
- **Propuesta:** solo dos papeles: polinizadores que dependen de la distancia al matorral, y aves que traen semillas donde hay posaderos. Sin animales individuales.
- **Ejemplo:** el frutal aislado en mitad del regadío cuaja peor que el que tiene un seto a cien metros.
- **Afecta a / depende de:** vegetación, cultivos, O-B1.
- **Beneficios / riesgos:** razón para dejar setos y mezclar; riesgo: bonificación plana si no se ve.
- **Valoración:** M · jugabilidad media · rejugabilidad media · viabilidad alta.

### O-C5. El agua que tomas arriba falta abajo, y se nota · P1
- **Detectado / diseño actual:** probablemente emerge ya de la conservación del agua; sin comprobar que se lea.
- **Propuesta:** no añade reglas. Garantiza que cada toma deje rastro visible aguas abajo (orilla que retrocede, soto que amarillea) y que el diseño de las tomas haga visible cuánto se lleva cada una.
- **Ejemplo:** la tercera acequia seca en agosto la charca de la que bebía el poblado viejo.
- **Afecta a / depende de:** hidrología, obras hidráulicas, O-D1.
- **Beneficios / riesgos:** el dilema de Frostpunk puesto en el territorio; sin riesgo de diseño.
- **Valoración:** S · jugabilidad alta · rejugabilidad media · viabilidad alta.

## D. Experiencia de usuario

### O-D1. Señales del mundo · P0
- **Detectado / diseño actual:** no se avisa de lo que va a pasar; las señales que harían justa esa regla no están listadas (riesgo R12).
- **Propuesta:** un catálogo por amenaza (hambre, frío, crecida, sequía, helada, agotamiento del suelo) con el rastro físico que deja **lo ya ocurrido**: restos de la última crecida, nivel de la pila, color por rodales. Nunca marcas de herramienta ni pronósticos.
- **Ejemplo:** la línea de ramas secas a media ladera dice hasta dónde llegó el agua hace tres años.
- **Afecta a / depende de:** todas las especificaciones con amenaza; presentación.
- **Beneficios / riesgos:** convierte la sorpresa en aprendizaje; riesgo: que una señal demasiado clara sea un aviso disfrazado.
- **Valoración:** M · jugabilidad alta · rejugabilidad baja · viabilidad alta.

### O-D2. Poder leer la causa · P1
- **Detectado / diseño actual:** muchas causas lentas y cruzadas; la ficha del sitio da «la causa del estrés del día».
- **Propuesta:** que la ficha cuente la historia corta del sitio (qué le falta y desde cuándo) y que la cobertura sea el lenguaje visual principal del estado.
- **Afecta a / depende de:** capas de información, vegetación.
- **Beneficios / riesgos:** sin esto, la profundidad parece azar; riesgo de panel con demasiados números.
- **Valoración:** M · jugabilidad alta · rejugabilidad baja · viabilidad alta.

### O-D3. El organizador como algo que se construye · P1
- **Detectado / diseño actual:** asignación manual hasta tener organizador (D41), definido como ocho reglas dentro de trabajo.
- **Propuesta:** especificación propia; el primer organizador llega pronto y barato, y los siguientes amplían lo que la colonia hace sola (turnos, aprendices, reparto).
- **Afecta a / depende de:** trabajo, zonas, transporte.
- **Beneficios / riesgos:** la automatización como progreso visible; riesgo: si llega tarde, microgestión.
- **Valoración:** M · jugabilidad alta · rejugabilidad baja · viabilidad alta.

## E. Rejugabilidad
Detalle en [rejugabilidad.md](rejugabilidad.md).

### O-E1. Valles con carácter · P1
- **Propuesta:** el generador produce tipos de valle que piden estrategias distintas (garganta estrecha, vega ancha, valle de manantiales, valle de ramblas). El jugador puede elegir o dejarlo al azar.
- **Afecta a / depende de:** generación del mapa, inicio de partida (D11, D19).
- **Valoración:** M · jugabilidad media · rejugabilidad alta · viabilidad alta.

### O-E2. Clima elegible · P2
- **Propuesta:** elegir la severidad y la irregularidad del clima regional al crear la partida. Sustituye a los «narradores» de RimWorld sin inyectar eventos.
- **Afecta a / depende de:** clima, inicio de partida.
- **Valoración:** S · jugabilidad media · rejugabilidad alta · viabilidad alta.

### O-E3. Herencia distinta en cada valle · P2
- **Propuesta:** qué especies viejas sobreviven (O-B1), qué libros y restos guardan las ruinas y qué huellas dejó el antiguo río cambian con la semilla, de modo que cada valle tiene puertas fáciles y puertas difíciles.
- **Afecta a / depende de:** generación, ruinas, tecnologías.
- **Valoración:** M · jugabilidad media · rejugabilidad alta · viabilidad alta.

## F. Elementos diferenciadores

### O-F1. El paisaje como crónica · P2
- **Propuesta:** que lo hecho por cada generación quede legible sin texto: bosques funerarios, terrazas viejas, el cauce que se movió. Como mucho, una vista de «el valle hace N años» para comparar.
- **Afecta a / depende de:** guardado, presentación, ciclo de vida.
- **Valoración:** M · jugabilidad media · rejugabilidad media · viabilidad media.

### O-F2. Técnicas que se pueden perder · P1
- **Detectado / diseño actual:** ya decidido (D40); las técnicas no están definidas.
- **Propuesta:** definirlas junto con O-C2: cada técnica necesita un material del valle y un maestro vivo. Perderla debe verse (la compuerta que ya nadie sabe reparar).
- **Afecta a / depende de:** atributos y habilidades, tecnologías.
- **Valoración:** M · jugabilidad alta · rejugabilidad media · viabilidad alta.

### O-F3. Industria que se paga en el valle · P1 (tardía)
- **Detectado / diseño actual:** la tensión industria-restauración está en la visión y depende de la energía, sin especificación.
- **Propuesta:** que el carbón y el vapor consuman leña del propio valle a un ritmo que ningún bosque joven sostiene, y que su fruto (bombas, sierras) sirva también para restaurar. Dilema sin respuesta fija.
- **Afecta a / depende de:** energía, vegetación, O-C1.
- **Valoración:** L · jugabilidad alta · rejugabilidad alta · viabilidad media.

## Preguntas abiertas
Las P0 y casi todas las P1 dependen de una decisión tuya: preguntas 1 a 13 de [preguntas-abiertas.md](preguntas-abiertas.md). O-C5, O-D2, O-F2 y O-F3 no la necesitan: siguen de lo ya decidido en la visión.
