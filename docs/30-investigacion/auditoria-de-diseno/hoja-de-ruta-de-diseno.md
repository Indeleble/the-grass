---
titulo: Hoja de ruta de diseño (auditoría de diseño, sesión C)
sistema: investigacion
estado: borrador
fecha: 2026-12-29
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/direccion-de-diseno-propuesta.md
  - docs/30-investigacion/auditoria-de-diseno/oportunidades-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/riesgos-y-problemas.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
  - docs/30-investigacion/auditoria-de-diseno/rejugabilidad.md
---

# Hoja de ruta de diseño

Fase 9 del [encargo](encargo.md). Ordena **trabajo de diseño y de validación**, no de programación. Todo es [PROPOSAL]: ninguna iniciativa se convierte en ADR, épica ni historia sin tu aprobación; la línea «Si se aprueba, pediría» solo dice qué documento haría falta entonces.

Dos reglas de lectura:
- **No depende del estado actual del juego.** El orden sale de qué condiciona más la identidad y la diversión, no de lo que hay construido. Tu orden de trabajo técnico (agua, zanja y presa, prueba de la ecología) no se toca: esto corre al lado, sobre papel, salvo donde se dice.
- **Casi todo empieza por una pregunta.** Cada iniciativa indica qué [pregunta](preguntas-abiertas.md) la desbloquea. Las `O-…` son del [catálogo](oportunidades-de-diseno.md) y las `R…` de [riesgos-y-problemas.md](riesgos-y-problemas.md).

Esfuerzo relativo: **S** (una sesión de diseño), **M** (una especificación o un cambio a una aprobada), **L** (varias especificaciones o mucho contenido).

## Orden propuesto

| Paso | Qué | Iniciativas |
|---|---|---|
| 1 | Responder las preguntas 1 a 6 | — |
| 2 | Escribir el arco de la partida y corregir el primer año sobre papel | N1, C1, C2, V4 |
| 3 | Completar la ecología en sus cuatro conexiones | C3, C4, N2, N4, N5 |
| 4 | Hacer legible lo anterior | M2, M3, V2, V5 |
| 5 | Comprobar la hipótesis central cuando haya base técnica | V1, V3 |
| 6 | Contenido, variedad y tramo tardío | resto |

## 1. Correcciones de diseño necesarias

### C1. La comida se estropea · S-M · pregunta 7
- **Objetivo y porqué:** que acopiar tenga coste y el verano vuelva a apretar (O-A1; R4).
- **Depende de:** necesidades, almacenamiento. **Resultado:** regla de deterioro por alimento y por sitio de guardado.
- **Aceptación y validación:** en la cuenta del primer año, guardar todo deja de ser siempre lo mejor; se comprueba en V4.
- **Si se aprueba, pediría:** cambio formal a necesidades y almacenamiento (aprobadas).

### C2. El nopal deja de ser la única respuesta · S · pregunta 8
- **Objetivo y porqué:** que mijo, lenteja y nopal sean una elección (O-A2; R4).
- **Depende de:** vegetación, recolección, cultivos. **Resultado:** números revisados y, si se acepta, la regla de expansión y plaga.
- **Aceptación y validación:** ningún alimento cubre solo el año con menos de la mitad de terreno y trabajo que los demás; V4.
- **Si se aprueba, pediría:** cambio formal a recolección y vegetación.

### C3. Dar soporte al ejemplo del pilar 1 · M · pregunta 2
- **Objetivo y porqué:** que talar una ladera dañe lo de abajo, o retirar el ejemplo del pilar (O-C1; R5).
- **Depende de:** suelo, hidrología. **Resultado:** regla del lavado con su destino.
- **Aceptación y validación:** un caso de prueba escrito: ladera talada, tres años de lluvia, la ladera pierde y la vega gana; la cuenta de materia orgánica cuadra.
- **Si se aprueba, pediría:** cambio formal a suelo; revisar si afecta a algún ADR del agua.

### C4. El suelo vivo retiene agua · S · pregunta 4
- **Objetivo y porqué:** cerrar el círculo suelo → agua → vida (O-A3).
- **Depende de:** suelo, hidrología. **Resultado:** un factor con techo en la retención.
- **Aceptación y validación:** dos bancales iguales salvo en materia orgánica: el rico aguanta verde más días de verano, sin crecer sin límite.
- **Si se aprueba, pediría:** cambio formal a suelo e hidrología.

### C5. Textos aprobados que se contradicen · S
- **Objetivo y porqué:** que quien lea una sección suelta no construya lo contrario de lo decidido (R15): asignación automática y manual en `colonos/trabajo`, nota antigua en `pilares.md`.
- **Resultado:** secciones reescritas. **Aceptación:** ninguna regla depende de «esta sección manda sobre las demás».
- **Si se aprueba, pediría:** edición en modo admin por la sesión principal.

### C6. Dejar por escrito lo que queda fuera · S · preguntas 15 y 16
- **Objetivo y porqué:** sal del riego, fuego, y los tres choques entre el encargo y la visión (R11), para que no reaparezcan.
- **Resultado:** tres o cuatro decisiones numeradas. **Si se aprueba, pediría:** que tú las dictes; la principal las anota en la visión.

## 2. Validación de hipótesis fundamentales

### V1. El cambio lento del valle engancha, y las puertas bastan · M · pregunta 14
- **Objetivo y porqué:** es la hipótesis de la que depende todo (R1 a R3). Ningún referente la ha probado.
- **Depende de:** la prueba técnica de la ecología y N1. **Resultado:** saber si un jugador sigue cuando la comida está asegurada, y qué persigue.
- **Aceptación y validación:** prototipo desechable sobre lo que salga de la prueba técnica. Señales a mirar: si el jugador se fija una meta propia sin que nadie se la dé; si vuelve a un sitio para ver cómo ha cambiado; cuándo deja de jugar y por qué.
- **Si se aprueba, pediría:** un prototipo de diseño, fuera del código del juego.

### V2. El cambio se lee desde la cámara · S · pregunta 18
- **Objetivo y porqué:** si erial, primer verde y soto no se distinguen a la distancia de juego, la recompensa no existe (R14).
- **Resultado:** saber si basta la cobertura o hace falta ayuda (color del suelo, densidad).
- **Aceptación y validación:** tres vistas del mismo sitio en tres estados; alguien que no conoce el juego las ordena sin dudar.
- **Si se aprueba, pediría:** incluirlo en la prueba técnica de la ecología o en un prototipo de aspecto.

### V3. Ninguna forma de restaurar domina · M
- **Objetivo y porqué:** que llevar agua no sea siempre la respuesta ([auditoría ecológica](auditoria-de-simulacion-ecologica.md), 3.2).
- **Depende de:** N5, C4. **Resultado:** tabla de cuándo gana cada técnica.
- **Aceptación y validación:** en al menos tres tipos de sitio (junto al río, ladera alta, llano pobre) la mejor técnica es distinta. Primero con cuentas; después en la prueba de la ecología.

### V4. Los números del primer y segundo año · S
- **Objetivo y porqué:** los desequilibrios de la revisión cruzada (nopal, madera, mano de obra, leña del año 2) se pueden resolver sin código (R4).
- **Resultado:** una hoja de cálculo del primer bienio con las correcciones C1 y C2.
- **Aceptación y validación:** hay al menos dos planes viables distintos y ninguno deja la mitad de la gente sin nada que hacer.

### V5. El jugador entiende la causa · S
- **Objetivo y porqué:** profundidad que no se entiende parece azar ([ecología en el proyecto](ecologia-en-el-proyecto.md), conclusión 6).
- **Depende de:** M2, M3. **Aceptación y validación:** sobre un caso dibujado en papel (planta muerta, sitio y su ficha), una persona ajena dice la causa correcta.

## 3. Mejoras de sistemas ya diseñados

### M1. El organizador con diseño propio · M · pregunta 12
- **Objetivo y porqué:** que organizar sea algo que se construye y llegue antes de que pese la asignación a mano (O-D3; R9).
- **Resultado:** especificación propia, separada de trabajo. **Aceptación:** las acciones de asignación por hora no crecen con la población.
- **Si se aprueba, pediría:** especificación nueva y cambio formal a trabajo.

### M2. Catálogo de señales del mundo · M · pregunta 10
- **Objetivo y porqué:** que no avisar sea justo (O-D1; R12).
- **Resultado:** por cada amenaza, qué rastro deja lo ya ocurrido y qué especificación lo aporta.
- **Aceptación:** ninguna amenaza sin al menos un rastro visible; ningún rastro que sea un pronóstico.

### M3. La ficha del sitio cuenta la causa · S
- **Objetivo y porqué:** O-D2. **Depende de:** capas de información, vegetación.
- **Resultado:** qué dice la ficha y en qué orden. **Validación:** V5.

### M4. Usos para la madera y cuenta completa de la quema · S
- **Objetivo y porqué:** O-A4; pilar 3. **Aceptación:** en V4 la madera no sobra y la masa quemada cuadra.

### M5. El agua tomada arriba se nota abajo · S
- **Objetivo y porqué:** O-C5. **Resultado:** comprobar con cuentas y en la prueba de zanja y presa que varias tomas secan lo de abajo de forma visible; si no, proponer el ajuste.

## 4. Nuevos sistemas prioritarios

### N1. El arco de la partida · S · preguntas 1 y 6
- **Objetivo y porqué:** un documento corto que diga qué se abre en cada tramo y por qué el jugador lo quiere (R3). Es la pieza que da sentido a todas las demás.
- **Resultado:** la tabla de la [dirección propuesta](direccion-de-diseno-propuesta.md), sección 4, desarrollada y aprobada por ti.
- **Aceptación:** cada tramo tiene una pregunta nueva para el jugador y al menos una decisión sin respuesta única.
- **Si se aprueba, pediría:** documento de progresión global en la visión o en sistemas.

### N2. Semillas y reforestación · M · pregunta 3
- **Objetivo y porqué:** dar camino a las especies que hay que merecer (O-B1; R6).
- **Depende de:** vegetación, generación del mapa. **Resultado:** especificación de reforestación.
- **Aceptación:** una especie exigente puede establecerse sin exploración, y puede perderse para siempre.
- **Si se aprueba, pediría:** especificación nueva; cambio formal a vegetación y generación.

### N3. Lo que da cada hábitat, y las técnicas que lo usan · L · pregunta 1
- **Objetivo y porqué:** el valle abre puertas (O-C2, O-F2). Es contenido más que sistema.
- **Depende de:** N1, recursos, procesos. **Resultado:** catálogo de materiales por hábitat y primera lista de técnicas con su material y su oficio.
- **Aceptación:** cada hábitat da al menos tres cosas útiles; ninguna técnica se abre solo por tiempo o población.
- **Si se aprueba, pediría:** especificación de tecnologías e investigación, hoy sin escribir.

### N4. Lavado de ladera · M
- Es C3 cuando pasa de decisión a regla completa; se lista aquí porque añade un proceso.

### N5. Estudio de permacultura aplicado al valle · M · pregunta 5
- **Objetivo y porqué:** tu meta de medio plazo; convertir sus principios en reglas físicas y en muy pocas herramientas (O-B2, O-B3).
- **Depende de:** terraformación, vegetación, microclima. **Resultado:** informe con fuentes y lista de reglas propuestas (nodrizas, acolchado, obras pequeñas de captación).
- **Aceptación:** cada técnica propuesta sale de una regla del mundo y tiene un sitio donde gana (V3).
- **Si se aprueba, pediría:** investigación con fuentes; después, cambios formales.

## 5. Contenido y profundidad adicional

### K1. Tipos de valle · M · pregunta 9
- **Objetivo y porqué:** O-E1. **Aceptación:** cada tipo pide un plan inicial distinto y conserva el inicio garantizado.

### K2. Clima elegible · S · pregunta 9
- **Objetivo y porqué:** O-E2. **Aceptación:** dos mandos; ninguno hace la partida imposible ni trivial.

### K3. Herencia de cada valle · M
- **Objetivo y porqué:** O-E3. **Depende de:** N2, N3.

### K4. Catálogo de especies por hábitat · L
- **Objetivo y porqué:** más especies con sitio propio, incluidas las que hacen de nodriza. **Depende de:** tu estudio de sequía por especie y N2.

### K5. El microclima para las personas · M · pregunta 11
- **Objetivo y porqué:** O-C3. **Depende de:** ánimo y salud. **Aceptación:** existe una razón visible para preferir vivir a la sombra y junto al agua.

## 6. Mejoras de largo plazo

| Id | Iniciativa | Porqué | Depende de | Esfuerzo |
|---|---|---|---|---|
| L1 | Fauna con dos oficios (O-C4) | Razón para setos y mezcla; pregunta 13 | N2, cultivos | M |
| L2 | Industria que se paga en el valle (O-F3) | La tensión del tramo «Elegir» | Energía, N3, C3 | L |
| L3 | El paisaje como crónica (O-F1) | Narrativa sin texto | Guardado | M |
| L4 | Ganadería ligada al suelo | Barbecho con ganado, pastoreo que rompe cobertura | Suelo, C3 | L |
| L5 | Fuego (O-B4) | Solo si la pregunta 15 lo recupera | Vegetación, clima | L |
| L6 | Colonos con recorrido estimado fuera de cámara | Solo si la investigación técnica lo exige; pregunta 17 | Medidas de rutas | M |

## Qué responde esta auditoría al criterio final del encargo

| Pregunta del encargo (§14) | Dónde está la respuesta |
|---|---|
| Qué juego se construye y qué experiencia ofrece | [Dirección](direccion-de-diseno-propuesta.md), 1 |
| Qué lo hace interesante y diferente | Dirección, 6; [referentes](juegos-de-referencia.md), matriz |
| Qué lo hace divertido durante horas | Dirección, 3; [rejugabilidad](rejugabilidad.md), 4 (hipótesis V1) |
| Por qué empezar una segunda partida | Rejugabilidad, 5 |
| Qué sistemas aportan valor y cuáles no | Dirección, 5 y 7; [auditoría ecológica](auditoria-de-simulacion-ecologica.md), 2 |
| Qué interacciones faltan | Auditoría ecológica, 7; [catálogo](oportunidades-de-diseno.md), C |
| Qué corregir antes de seguir diseñando | Sección 1 de este documento |
| Qué desarrollar, validar o investigar | Tabla «Orden propuesto» |

## Preguntas abiertas
Todas en [preguntas-abiertas.md](preguntas-abiertas.md). Sin las respuestas 1 a 6, los pasos 2 y 3 no pueden empezar.
