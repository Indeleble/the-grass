# Auditoría de diseño

Encargo del usuario: [encargo.md](encargo.md). Plan aprobado el 2026-12-22. Lo que sigue manda sobre el encargo si chocan.

## Sesiones

| Sesión | Fases del encargo | Documentos |
|---|---|---|
| A, por dentro | 1, 2, la parte de proyecto de 3 y 7 | `analisis-del-juego-actual.md`, `auditoria-de-jugabilidad.md`, `interacciones-entre-sistemas.md`, `riesgos-y-problemas.md`, `ecologia-en-el-proyecto.md` |
| B, por fuera | 4 y la base científica de 3 | `juegos-de-referencia.md`, `base-cientifica-de-la-ecologia.md` |
| C, síntesis (después de que el usuario lea A y B) | 3, 5, 6, 8, 9 y preguntas | `auditoria-de-simulacion-ecologica.md`, `oportunidades-de-diseno.md`, `rejugabilidad.md`, `direccion-de-diseno-propuesta.md`, `hoja-de-ruta-de-diseno.md`, `preguntas-abiertas.md`, `resumen-ejecutivo.md` |

Paso 2 de la hoja de ruta (2026-12-30, borradores): [arco de la partida](../../10-sistemas/arco-de-la-partida.md), [comida que se estropea](paso-2-comida-que-se-estropea.md), [nopal](paso-2-nopal.md) y [números de los dos primeros años](paso-2-numeros-del-primer-ano.md).

Paso 3 (2026-12-31, borradores): [lavado de ladera](paso-3-lavado-de-ladera.md), [suelo que retiene agua](paso-3-suelo-que-retiene-agua.md), [agua guardada](paso-3-agua-guardada.md), [semillas y reforestación](paso-3-semillas-y-reforestacion.md) y [permacultura del valle](paso-3-permacultura-del-valle.md).

Respuestas del usuario al paso 3 (2026-12-31, sin aplicar aún a documentos aprobados): (1) la tierra desnuda se sella y el agua corre, 10 mm por tormenta desnuda y 40 cubierta, midiendo el coste; (2) los árboles de ribera beben del agua que infiltran las presas; (3) se puede forrar una balsa con arcilla apisonada al rellenar; (4) los arbustos protegen a los arbolitos con una regla propia (la planta recién nacida sufre más la sed a pleno sol); (5) una especie se puede perder si muere su último adulto; solo las aves o una ruina la devuelven; (6) los árboles viejos se encuentran mirando el valle (grandes y distintos); (7) las especies de cada valle cambian por partida, cuatro o cinco; (8) se puede sembrar sin vivero, prendiendo mucho menos; (9) acolchar es un trabajo que se pide pintando una zona; (10) las ramas y la hierba seca protegen la tierra de la lluvia igual que la planta viva; (11) una ladera pelada se nota en unos tres años, con el ritmo en `data/` para ajustarlo al balancear jugando; (12) la tierra fértil que llega al río se va, salvo la que se posa tras una presa o en una charca y se recupera excavando; (13) primero solo la zanja a nivel; las medias lunas, después, si se echan en falta; (14) el suelo rico guarda más agua y además deja correr menos lluvia; (15) retiene lo real (unos 7 litros por m² y punto de materia orgánica); (16) ninguna obra de ladera da verde en pleno verano: hace falta río, agua guardada o árboles de raíz honda; (17) el fondo de presas y charcas se ciega con barro más adelante, cuando funcione el lavado; (18) el depósito cubierto para beber sigue aplazado. Con esto las 18 preguntas del paso 3 están contestadas (todas, la opción recomendada).

Repasadas el 2027-01-01, con las mismas respuestas y estos matices, que mandan: cada árbol bebe en un radio que crece con su edad y tamaño; las balsas se sellan con una herramienta que detecta la hondonada bajo el cursor, marca la zona y enseña horas y material; acolchar es un ajuste de la zona de plantación (se activa o no).

Paso 4 (2027-01-01, borradores): [rastros del valle](paso-4-rastros-del-valle.md), [ficha del sitio](paso-4-ficha-del-sitio.md) y [lectura desde la cámara](paso-4-lectura-desde-la-camara.md).

## Reglas
- Todo en español, cabecera YAML y `estado: borrador`. Nombres sin tildes ni eñes, sin prefijos numéricos.
- Solo se escribe en esta carpeta. No se tocan la visión, documentos aprobados, ADR, historias, código ni datos. Nada se convierte en ADR, épica ni historia sin aprobación del usuario.
- Etiquetas del encargo: [FACT], [PROJECT], [ANALYSIS], [HYPOTHESIS], [PROPOSAL], [UNKNOWN].
- Cada afirmación sobre el proyecto cita su archivo; cada una sobre otro juego o sobre ciencia, su fuente (URL, título, autor, fecha, fecha de consulta). Lo que no se encuentre se dice.
- Las búsquedas en internet no llevan textos del proyecto ni datos personales.
- Una funcionalidad no está terminada porque exista una clase: se mira si el jugador puede usarla en el juego.
- La pregunta central: qué decisiones interesantes toma el jugador durante 50 horas y por qué quiere seguir tomándolas.

## Lectura del usuario (2026-12-29)
Leídos `riesgos-y-problemas.md`, `auditoria-de-jugabilidad.md` y `juegos-de-referencia.md`: conforme con todo, **salvo** lo que se apoya en lo que el juego hace hoy. El juego está en fase de investigación técnica (hasta dónde se puede llegar) y casi no hace nada todavía: esa parte no se aplica ni se convierte en trabajo. Vale también para la parte C.

<!-- indice:inicio -->
| Documento o carpeta | Estado | Fecha | Preguntas abiertas |
|---|---|---|---|
| [Análisis del juego actual (auditoría de diseño, sesión A)](analisis-del-juego-actual.md) | borrador | 2026-12-22 | — |
| [Auditoría de jugabilidad (auditoría de diseño, sesión A)](auditoria-de-jugabilidad.md) | borrador | 2026-12-22 | — |
| [Auditoría de la simulación ecológica (auditoría de diseño, sesión C)](auditoria-de-simulacion-ecologica.md) | borrador | 2026-12-29 | — |
| [Auditoría de diseño, fase 3. Base científica de la ecología](base-cientifica-de-la-ecologia.md) | borrador | 2026-12-22 | — |
| [Dirección de diseño propuesta (auditoría de diseño, sesión C)](direccion-de-diseno-propuesta.md) | borrador | 2026-12-29 | — |
| [La ecología en el proyecto (auditoría de diseño, sesión A)](ecologia-en-el-proyecto.md) | borrador | 2026-12-22 | — |
| [Encargo de la auditoría de diseño (texto del usuario)](encargo.md) | borrador | 2026-12-22 | — |
| [Hoja de ruta de diseño (auditoría de diseño, sesión C)](hoja-de-ruta-de-diseno.md) | borrador | 2026-12-29 | — |
| [Interacciones entre sistemas (auditoría de diseño, sesión A)](interacciones-entre-sistemas.md) | borrador | 2026-12-22 | — |
| [Auditoría de diseño, fase 4. Juegos de referencia](juegos-de-referencia.md) | borrador | 2026-12-22 | — |
| [Oportunidades de diseño (auditoría de diseño, sesión C)](oportunidades-de-diseno.md) | borrador | 2026-12-29 | — |
| [Paso 2, la comida se estropea (C1)](paso-2-comida-que-se-estropea.md) | borrador | 2026-12-30 | — |
| [Paso 2, el nopal de dos caras (C2)](paso-2-nopal.md) | borrador | 2026-12-30 | — |
| [Paso 2, los números del primer y segundo año (V4)](paso-2-numeros-del-primer-ano.md) | borrador | 2026-12-30 | — |
| [Paso 3, guardar el agua; presas, charcas y zanjas (C4 y N5)](paso-3-agua-guardada.md) | borrador | 2026-12-31 | — |
| [Paso 3, la lluvia lava la ladera desnuda (C3 y N4)](paso-3-lavado-de-ladera.md) | borrador | 2026-12-31 | — |
| [Paso 3, la permacultura aplicada al valle (N5)](paso-3-permacultura-del-valle.md) | borrador | 2026-12-31 | — |
| [Paso 3, semillas y reforestación (N2)](paso-3-semillas-y-reforestacion.md) | borrador | 2026-12-31 | — |
| [Paso 3, el suelo vivo retiene agua (C4)](paso-3-suelo-que-retiene-agua.md) | borrador | 2026-12-31 | — |
| [Preguntas abiertas (auditoría de diseño, sesión C)](preguntas-abiertas.md) | borrador | 2026-12-29 | — |
| [Rejugabilidad y longevidad (auditoría de diseño, sesión C)](rejugabilidad.md) | borrador | 2026-12-29 | — |
| [Resumen ejecutivo (auditoría de diseño, sesión C)](resumen-ejecutivo.md) | borrador | 2026-12-29 | — |
| [Riesgos y problemas de diseño (auditoría de diseño, sesión A)](riesgos-y-problemas.md) | borrador | 2026-12-22 | — |
<!-- indice:fin -->
