---
titulo: Revisiones — Caminos
sistema: logistica/caminos
estado: borrador
fecha: 2026-11-26
relacionados:
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/logistica/caminos/pruebas.md
---

# Revisiones — Caminos

## Cambio admin (2026-12-03): guardado y choques del manifiesto
- Restos de ADR-0022 (aprobado el 2026-12-03), «Propagaciones»: caminos entrega la huella de la isla en su fin y la etiqueta de zona por sitio (D4), y su vecindad sirve a las inundaciones (D5). Decisiones del usuario; `estado` sin cambios.
- «Estados y transiciones», interacción con avisos y «Pendiente de arquitectura» (depende de ADR-0014). Criterio nuevo CA-99.

## Cambio admin (2026-12-02): ADR-0016 y revisión de arquitectura
Fuentes: ADR-0016 (geometría compartida, aprobado el 2026-12-02), sección «Propagaciones», y `docs/20-arquitectura/revision-arquitectura-2026-12-02.md`, decisión 4 del usuario. Modo admin; `estado` sin cambios.
- **Barro con la humedad del mismo día** (decisión del usuario, 2026-12-02): el barro lee la foto de humedad del día que cierra (ADR-0013 D2), no la del día anterior. Corregidas la fila «Barro» de Cadencias y el párrafo «Paso diario diferido (C3)»; el reintento diario del rescate sigue leyendo los estados y tramos cortados del día anterior. CA-96 corregido.
- **Huella del camino en celdas** (regla 1; decisión del usuario, 2026-12-02): centros dentro de los polígonos más las celdas que cruza el eje. Criterio nuevo CA-98.
- **Forma de los trazos** (regla 2): rectas y arcos de circunferencia; la orden de construir lleva los trazos canónicos, no las muestras del cursor.
- «Pendiente de arquitectura»: representación de la red y pilares junto a un camino, resueltos en ADR-0016 (D3, D4, D10); las primitivas del paso las confirma ADR-0014.

## Cambio admin (2026-12-01): propagación de ADR-0008 y ADR-0010
Regla 8, tabla de cadencias y parámetros: caminos confirma `cadencia_lamina_caminos_pasos` (provisional 15 pasos, `data/agua/`; ADR-0010 P8) para leer la lámina de las bandas con histéresis de los sitios y publica a rutas solo la lista de sitios que cambian de banda. La espera bajo agua de obras sigue por paso. Nuevo criterio CA-97. `estado` sin cambios.

## Cambio admin (2026-11-30): propagación de cultivos/transporte
Fuente: `colonos/transporte` (regla 1, pregunta 8; aprobada). `estado: aprobado` se mantiene. `velocidad_base_m_s` pasa a `colonos/transporte` (deja de ser «provisional»); caminos publica φ = v / v_base por paso; el rescate es un comando de colocación a `colonos/transporte`.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
F5: aclarado que las horas son de referencia en cifras reales y que el avance de obras las rinde ×k (`factor_calendario`); el material no se multiplica. Ejemplo de 100 m de camino: 16,4 h en sitio con k = 6,0875. Las pruebas (cálculo de horas de referencia: 50, 126 y 25 h) no cambian. `estado` sin cambios.

## Revisión — 2026-11-22 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: M · Especialistas: world-builder, systems-designer, ux-designer, technical-artist, ai-programmer, qa-tester; síntesis del creative-director
Bloqueos: 10 · Recomendaciones: 14 · Veredicto anterior resuelto: primera
Resumen: Sin choque de fondo con la descripción ni con los pilares. Los bloqueos eran números mal calculados (F1, F4), huecos de definición (pendiente longitudinal, cruce de cauces, pasarela, unidad de borrado) y contradicciones internas (política del plano, orden de obra). Se revisó en la misma sesión (opción A) con las decisiones del usuario: altura de pasarela elegida por el jugador, con pilares; plano no confirmable con tramos no construibles; opción "respetar caminos" en la terraformación. La versión revisada necesita una nueva revisión independiente.
Hallazgos:
- [BLOQUEO] F1: ejemplos con Tobler sin normalizar (1,06 y 0,54 m/s, no 0,89 y 0,44); máximo 1,79 m/s. → Corregido.
- [BLOQUEO] F4: con 5 pasos/día el equilibrio es el umbral y nunca se supera; "paso" frente a "colono por día"; "sitio" sin definir. → Travesías, celda (→ ADR), ejemplo con 6/día.
- [BLOQUEO] Pendiente: F2 usaba la pendiente local en cualquier dirección; sin máximo transitable fuera de camino; `ajuste_transversal_max_m` ambiguo. → Pendiente a lo largo del eje, `pendiente_max_transitable_grados`, `ajuste_terreno_max_m`.
- [BLOQUEO] Agua: relleno de ramblas secas (dique); pasarela sin nivel de referencia frente a la crecida ordinaria (hidrología F6); vado/pasarela en rasante fija; sin histéresis. → Cauce por geometría, pasarela con altura y pilares, histéresis, garantía de cruce.
- [BLOQUEO] Regla 11 de terraformación: autoborrado y unidad de borrado. → Exención propia, "respetar caminos", partición del tramo.
- [BLOQUEO] Política del plano: "no deja" frente a "la abre"; confirmación parcial. → Regla 5 nueva.
- [BLOQUEO] Estados y avisos: transiciones faltantes, estados críticos sin presencia en el mundo. → Completados, con cadencias.
- [BLOQUEO] Suavizado longitudinal sin dueño. → Perfil suavizado (regla 3).
- [BLOQUEO] Rasante fija: orden de obra frente a terraformación regla 3; prioridad de alturas. → Orden preferido; prioridad en la regla 1.
- [BLOQUEO] Rango de `f_superficie` (0,3–1,5 frente a 0,06–1,8). → Corregido.
- [RECOMENDADO] Barro contra infiltración (pilar 1). → Barro por exceso de agua (hidrología F2).
- [RECOMENDADO] Sendero trazable. → No trazable; quitados sus parámetros de trazado.
- [RECOMENDADO] Infiltración del sendero y prioridad camino > sendero. → Regla 10.
- [RECOMENDADO] Separación mínima de nodos, radio ≥ ancho/2, doble cómputo de la pasarela en F5. → Corregidos.
- [RECOMENDADO] Coste anisótropo, intransitables, invalidación de rutas, determinismo, malla, LOD, registro del uso, guardado. → "Pendiente de arquitectura".
- [RECOMENDADO] Pruebas: criterios mezclados, sin tolerancias y huecos (pasarela, F2, F5, ancho, edición en obra, guardado). → `pruebas.md` rehecho (57 criterios).
- [RECOMENDADO] Desgaste sobre cultivos. → `[PREGUNTA]` aplazada por el usuario a `produccion/zonas`.
- Desacuerdo: el world-builder dio por buena F1 sin calcular; el cálculo de los otros tres prevaleció.
- Decisiones del revisor, a confirmar: un tramo en obra se recorre como terreno sin camino; un colono que ya cruza un vado cortado termina de cruzar.
- Dependencias actualizadas: hidrología (exceso de agua del día en su tabla de interacción) y terraformación (regla 11, "respetar caminos").
Huellas (git hash-object, tras la revisión):
- docs/10-sistemas/logistica/caminos/especificacion.md: ad3109af69895f77054d9dfc7352dbc4247246be
- docs/10-sistemas/logistica/caminos/pruebas.md: 1dd99f325bb6c7ff523a30308c1f8eddf1bbd0b9
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: d269227ad5a061363ea8db7b40bc1c0c9fe49eb8
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 71f14b87f6fb9fc28ca4c71c8122cd32900a7330
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Cambios sin revisión — 2026-11-22
Por la segunda revisión de `interfaz/herramientas-de-trazado` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 9: `longitud_vado_max_m` (15 m) y garantía de cruce también por vado; no hay uniones sobre el tablero de una pasarela ni dentro de un vado.
- Regla 11: una unión nueva sobre un tramo en obra cuenta como editarlo.
- Casos límite y Parámetros actualizados; `pruebas.md`: CA-20 ampliado, CA-40b, CA-40c y CA-48b nuevos.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/logistica/caminos/especificacion.md: ccc92f226a9f8203ff3801eadf852f20ea8d26b9
- docs/10-sistemas/logistica/caminos/pruebas.md: aded289032119d73bb0776222ffd1e6ee4437e25

## Cambios sin revisión — 2026-11-22 (segunda tanda)
Por la tercera revisión de `interfaz/herramientas-de-trazado` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 12: sin "respetar caminos", la obra borra la parte del camino que pisa su huella (`mundo/terraformacion`, regla 8); un nodo suelto es solo el que deja así una obra, se marca hasta que se reúne o se borra.
- Pendiente: la versión revisada en la primera revisión, más estas dos tandas de cambios, necesita un `/design-review` completo e independiente en una sesión nueva (decisión del usuario, 2026-11-22).
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/logistica/caminos/especificacion.md: bcba6df3774920914eba6b069823f64c54f508c9
- docs/10-sistemas/logistica/caminos/pruebas.md: aded289032119d73bb0776222ffd1e6ee4437e25

## Revisión — 2026-11-23 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: M · Especialistas: systems-designer, world-builder, ai-programmer, economy-designer, ux-designer, technical-artist, qa-tester; síntesis: creative-director
Bloqueos: 10 · Recomendaciones: 12 · Veredicto anterior resuelto: sí (los 10 bloqueos de la primera siguen resueltos; los nuevos vienen de los cambios sin revisión y del encaje con terraformación revisada)
Resumen: primera revisión independiente de la versión revisada. Sin choque con pilares; dos contradicciones reales (regla 12 frente a terraformación y herramientas; F1 frente al estado Cortado), estados desalineados con herramientas y terraformación, nodo suelto sin ciclo de vida, huella y accesos de pasarela sobre cauces, y `pruebas.md` con tabla rota y fronteras erróneas. Se revisó en la misma sesión con las decisiones del usuario. Necesita una revisión independiente más.
Hallazgos:
- [BLOQUEO] Regla 12: "ni al otro lado" contra terraformación r.11 y herramientas r.22; CA-50 lo fijaba. → A los dos lados; franja = ancho del camino.
- [BLOQUEO] F1 / regla 9: dos fuentes de verdad del agua; pasarela sin exención; "termina de cruzar" imposible. → El estado del tramo manda en vado y pasarela; el colono que ya cruza sigue hasta salir.
- [BLOQUEO] Histéresis sin acotar (0,3 ≥ 0,2) y comparadores distintos. → Rango 0,01–0,1, validación, comparador único.
- [BLOQUEO] Estados desalineados con herramientas y terraformación; "Borrado (en parte)" inestable; reemplazo sin transición. → Tabla nueva; un encargo por tramo; cierre que no recorta caminos.
- [BLOQUEO] Nodo suelto y reunir. → Reunir crea un tramo sobre el hueco; casos de T, extremo, resto corto e IDs.
- [BLOQUEO] Huella de la terraformación del camino sobre cauces. → No construible fuera del cruce.
- [BLOQUEO] Accesos de pasarela (dique y coste oculto). → Altura sobre la orilla más alta, coste de accesos en el plano, aviso de dique.
- [BLOQUEO] "Cauce" incompleto. → Incluye meandros, charcas y zanjas del jugador; ramblas pendientes de generación.
- [BLOQUEO] Pendiente por sitio y colono atrapado. → Transitabilidad por paso y sentido; rescate.
- [BLOQUEO] pruebas.md (tabla rota, CA-20, 24, 27, 41, 47, 50, 51, fronteras). → Reescrito (CA-01 a CA-59).
- [RECOMENDADO] Plantas en F5; barro solo en limo y arcilla; vado y obra sin factor de infiltración; condición lateral en ladera; muestreo de F2; F3 con límite 0; definiciones que cita herramientas (desvío, reutilización, anillo, ajuste en el nodo); avisos (regla 16); consulta de sitio; ancho reservado para carros; vecindad e invalidación de rutas → ADR. Aplicado.
- [RECOMENDADO] Retorno económico de un camino (~3.450 días con 4 travesías/día): cuestión de balance, sin cambio.
- Decisiones del revisor anterior: confirmadas (tramo en obra = terreno real con sus escalones; colono que ya cruza termina, también en pasarela).
- Preguntas aplazadas: límites de uniones (bloquea la aprobación: regla 1, nodos de unión borrados y reunidos, pruebas de uniones); desgaste sobre cultivos (solo un caso límite).
Decisiones del usuario (2026-11-23): accesos de pasarela aceptados y mostrados; un canal o zanja del jugador es cauce; la madera de una pasarela borrada o desmantelada se pierde en el MVP (qué deja eliminar cualquier construcción se decidirá durante el desarrollo); arreglos del creative-director aceptados (franja = ancho, encargo por tramo, cierre sin recortar caminos, reunir sobre el hueco, rescate, decisiones del revisor confirmadas).
Pendiente de otros documentos: `mundo/generacion-del-mapa` (ancho máximo de ramblas); `agua/hidrologia` (nivel de crecida por cauce); `interfaz/herramientas-de-trazado` (acción de consulta de sitio; F2 de la pasarela sobre la orilla más alta).
Huellas (git hash-object):
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada): 39a52be5614fb993142c717a2232c922ef8fd74a
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada): c45efce24c9e64cf999d7f80bda5a0e8614466a5
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada por los especialistas): bcba6df3774920914eba6b069823f64c54f508c9
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada por los especialistas): aded289032119d73bb0776222ffd1e6ee4437e25
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 65fa46045ea3cff3a5020da3e136c2309702b655
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 920dbf26542db7452fd9d1e1edd3c541a92e6882
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 04c79fe8cd4922f51d007250ecbcbae9c2e09ca8
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-23 (tercera) — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: systems-designer, world-builder, ai-programmer, economy-designer, ux-designer, technical-artist, qa-tester; síntesis: creative-director
Bloqueos: 8 · Recomendaciones: 14 · Veredicto anterior resuelto: sí en su enunciado (los 10); cinco dejaban residuo (vado y tramo de cruce, partido, cauce, rescate, criterios)
Resumen: sin choque con los pilares; fallaban la definición del vado y la garantía de cruce, el grupo de encargos de un camino (solape, muros propios, edición en obra), los muros del camino, la definición de cauce, el camino partido, el desplazamiento (colono que cruza, rescate, exención de pendiente, muros) y el Cortado invisible en la histéresis. Se revisó en la misma sesión con las decisiones del usuario; la de cauce cambia el diseño: se elimina la protección de cauces y decide el jugador. Necesita una revisión independiente más; la [PREGUNTA] de uniones sigue impidiendo aprobar.
Hallazgos:
- [BLOQUEO] Regla 9 / F1: vado sin superficie ni pendiente definidas, inconstruible con orillas empinadas; garantía de cruce falsa para el vado; s medida con el terreno bajo el tablero; cota del tablero indefinida. → Vado solo donde el lecho cumple la pendiente (garantía solo con pasarela); s con la superficie transitable; tablero horizontal sobre el terreno más alto de sus extremos.
- [BLOQUEO] Regla 6: grupo de solape citado por terraformación sin definir; muros propios que bloquean; edición en obra contra su propio cierre. → Grupo del camino (sin solape, balance compartido, muros propios no bloquean, cierres absorbidos, cancelación por tramo).
- [BLOQUEO] Regla 4: "si hace falta, muros" sin dueño. → Muros automáticos con `material_muro_camino`, cambiable en el plano.
- [BLOQUEO] Regla 9: cauce no implementable (charcos, crecidas, zanjas rellenadas). → Se elimina la protección: decide el jugador (vado, pasarela, terraplén o seguir el terreno), con aviso de dique; pasarela suelta.
- [BLOQUEO] Regla 12: partido "conserva estado" contra "vuelve a sin empezar"; hueco menor que la separación de nodos; lado parcial. → Resto sigue En obra con encargo nuevo; borrado de todo el ancho y al menos `separacion_nodos_min_m`.
- [BLOQUEO] Regla 8: colono que cruza sin definir (f_agua dependía del colono); rescate por sitio en vez de por salidas; exención de pendiente ambigua; muros transitables. → Entrada y salida por extremos y factor fijado; rescate por falta de salidas, con `radio_rescate_max_m`; exención solo entre sitios del mismo camino; muro o pared = paso imposible.
- [BLOQUEO] Requisitos visuales: Cortado invisible dentro de la histéresis. → Señal propia.
- [BLOQUEO] Regla 14 contra F4 y pruebas.md (CA-26, 27, 39, 41, 44, 53, 56). → Regla 14 alineada con F4; criterios reescritos; CA-32b/c, 33c, 35, 36, 36b/c, 39a/c/d, 48c, 49, 49b, 50b, 51e, 53a/b/c nuevos o reescritos.
- [RECOMENDADO] Sendero pintado solo en estado sendero, con intensidad entre umbrales. Aplicado. En reemplazo → Construido al cancelar. Aplicado.
- [RECOMENDADO] Sin aplicar: retorno del camino frente al sendero (~39.500 pasadas; objetivo con SimCli); accesos que dominan el coste de la pasarela (altura mínima dominante; `altura_acceso_max_m`); vado o pasarela decidido por el mapa sin clima; orden de la pasarela (madera tras accesos); ancho decorativo; tala barata.
- [RECOMENDADO] Sin aplicar: orden de fases del tick; invalidación de rutas; escala del uso (disperso y decaimiento perezoso); Tobler cuantizado; coste por paso bajo demanda; núcleo del suavizado (→ ADR).
- [RECOMENDADO] Sin aplicar: progreso de la obra por longitud; parámetros visuales a `data/`; LOD sin grietas; "lo que necesita la vista" ampliado; presupuesto de render.
- [RECOMENDADO] Sin aplicar: tabla de estados (Cortado → En reemplazo, edición de un tramo sin empezar); comparadores en entero; suavizado en tramos cortos; validaciones de datos; empates del desvío; huella de la superficie del camino frente a edificios, acopios y muros.
- [RECOMENDADO] Sin aplicar (pruebas): criterios aún mezclados (CA-03, 04, 05b/c, 09, 10, 16, 20, 21, 30, 31, 34, 40e, 42, 48, 51); CA-12 y 13 dependen del suavizado; guardado.
- [RECOMENDADO] Pendiente de otros documentos: `interfaz/herramientas-de-trazado` (subherramienta o acción "construir pasarela suelta"; material de muro; aviso de dique en la tabla de la regla 3 en lugar de "relleno dentro de un cauce: no construible" y "cruce de cauce"; Cerrando y escalón abierto; diálogo de cancelar con el cierre previsto y pérdidas en cadena; "Reunir con…"; consulta de sitio); `agua/hidrologia` (F2 cita "caminos, regla 9": es la 10; nivel de crecida por cauce); `mundo/generacion-del-mapa` (ancho máximo de ramblas).
Decisiones del usuario (2026-11-23, tercera): vado solo donde quepa; muros automáticos; grupo del camino; se elimina "un camino nunca rellena un cauce": cuenta la forma del terreno, no el agua, y decide el jugador; opción de construir una pasarela suelta para unir caminos después.
Dependen de las [PREGUNTA] aplazadas: uniones → regla 1, nodos de unión borrados y reunidos, CA-01 a 05d, 16b, 40c/d, 45, 51b/c y 57 (aplazada de forma explícita por el usuario el 2026-11-23: se fijará al desarrollar la herramienta; ya no impide aprobar); cultivos → regla 7 y F4 (qué sitios cuentan), sin criterios aún.
Huellas (git hash-object):
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada por los especialistas): 39a52be5614fb993142c717a2232c922ef8fd74a
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada por los especialistas): c45efce24c9e64cf999d7f80bda5a0e8614466a5
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada, con el aplazamiento de uniones): 75d595d15db8309fb0dfc57b5213ba3e4e332c90
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada): d6f4222e430cb6b3d71ee8cbac1b18d7c61f292e
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída: 79cd5055…; tras los cambios coordinados): 6214625bccf290c4b1c37f4d35da4bcbd3ceb3b0
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 920dbf26542db7452fd9d1e1edd3c541a92e6882
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: f13a7927b00da45f3b87e8186a0df76ebf0451d3
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Cambios sin revisión — 2026-11-23 (tras la tercera revisión)
Por la tercera revisión de `mundo/terraformacion` (ver su `revisiones.md`, bloqueo de alineación entre documentos), con aprobación del usuario:
- Regla 9: única excepción a "decide el jugador": el cauce del río no se corta (terraformación, regla 14); un camino que lo necesitaría cortar no es construible en esa parte, y quedan el relleno, el vado o la pasarela.
- Regla 12: el talud de cierre tampoco recorta un tramo de camino en obra (antes: solo "construido").
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/logistica/caminos/especificacion.md: b8d1505f4ffe190f712a6c5c9c5fee9ca4f9e2ec
- docs/10-sistemas/mundo/terraformacion/especificacion.md: ff66580568f536a2533508961e73ca2f2abc99f3

## Revisión — 2026-11-23 (cuarta) — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: M · Especialistas: systems-designer, world-builder, ai-programmer, economy-designer, ux-designer, technical-artist, qa-tester; síntesis: creative-director
Bloqueos: 7 · Recomendaciones: ~30 · Veredicto anterior resuelto: parcialmente (4 de 8 resueltos; 4 a medias)
Resumen: sin choque con los pilares. Fallaban el coste y la geometría de la pasarela (pilares cobrados por la altura elegida, que anulaba la decisión de cruce), qué hay bajo el tablero, el resto partido sin salida, la exención de solape sin "respetar caminos", los grupos que comparten nodo, el rescate y los criterios. Se revisó en la misma sesión con las decisiones H1–H3 del usuario (todas las recomendadas). Aviso: las reglas 9 y 12 tenían dos frases alineadas en esta misma sesión (tras la tercera revisión de terraformación). La versión revisada necesita una revisión independiente.
Hallazgos:
- [BLOQUEO] Regla 9 y F5: pilares por la altura elegida (un barranco de 6 m salía más barato que cualquier otra opción); tablero que podía atravesar el terreno; "tierra firme" y "hondonada" sin definir; garantía de cruce sin sitio para los extremos. → Pilares por altura real (`A_pilares`), tablero al menos `altura_pasarela_min_m` sobre el terreno, tierra firme definida, garantía con `ancho_cauce_m` + 2 × `separacion_nodos_min_m`, la hondonada se cruza marcando vado o pasarela a mano.
- [BLOQUEO] Regla 8/9: el terreno bajo el tablero (el lecho seco quedaba cerrado). → H1: se pasa por debajo con `altura_libre_min_m` (nuevo, 2 m); si no, pared; dos superficies por celda (→ ADR).
- [BLOQUEO] Estados: el resto partido iba a una fila de "Confirmado sin empezar" y no salía. → Estado Bloqueado (desde sin empezar y En obra), revalidación al terminar la obra que lo impide, cancelar desde la ficha; Partido desde cualquier estado vivo; Desmantelado desde En reemplazo.
- [BLOQUEO] Regla 12: sin "respetar caminos", la obra ajena solapaba con el encargo del camino en obra (partido inalcanzable). → La exención vale también sin la opción (y en terraformación, regla 11).
- [BLOQUEO] Regla 6: grupos distintos que comparten celdas en un nodo, con muros que se bloqueaban. → H2: las celdas del nodo cuentan para los dos grupos (también en terraformación: solape y regla 9).
- [BLOQUEO] Regla 8 (rescate): pasos frente a metros, destino dentro de un vado, aviso por colono, "una vez por paso" frente a reintento diario, islas. → Distancia en línea recta, sin vados ni pasarelas como destino, evaluación por paso y reintento diario, avisos agrupados; H3: islas sin rescate, con aviso por isla.
- [BLOQUEO] pruebas.md: CA-12 y CA-13 dependían del suavizado; CA-39c usaba un estado prohibido; reglas nuevas sin criterio. → CA-12, 13, 20, 39c, 40, 42, 51d, 53a, 53c reescritos; CA-53d y CA-60 a CA-69 nuevos.
- [RECOMENDADO] Aplicado: madera de la pasarela todo o nada, construida de una vez, devuelta al cancelar; avisos de tramo bloqueado, rescates e islas; lecho del vado = su franja; "Pendiente de arquitectura" con el contrato de "no hay ruta", la geometría del paso y las dos superficies.
- [RECOMENDADO] Sin aplicar: aviso de dique por condición hidráulica (W1; choca con "sin protección de cauces", decidirlo el usuario); el vado seco es más lento que el terreno (S4); coste del muro automático y madera sin productor en el MVP (¿leña = madera?); tierra comprometida al dividir o partir el grupo y reserva por cercanía dentro del grupo; pérdida de una pasarela borrada mostrada antes de confirmar; pasarela suelta con accesos imposibles; muros automáticos que quedan tras desmantelar; exención de pendiente sin cota (S12); superficie sin terraformación sobre edificios, acopios o muros (S13); nodos sueltos de una unión borrada demasiado cerca (S14); tramos no contiguos del mismo camino; terraformación regla 11 frente a "respetar caminos" que cambia el encargo del camino tras confirmar (S11); UX (botón de cruce con 4 opciones y "camino" sobre el río; aviso de dique sin señal; sendero casi invisible en estado sendero; material del muro en Editar; texto de Cortado; Mayús+clic con la herramienta activa; selección de encargos del camino); agua suelta sin histéresis; acceso de obra; render (rejilla e interpolación del sendero, costura muro-talud, LOD de Cortado, pilares modulares, semilla de bordes); pruebas (CA-32 y CA-49 mezclados, CA-49b medible, fronteras del partido, estación sin clima, CA-56 en operaciones, CA-20 un caso por parámetro).
- [RECOMENDADO] Pendiente de otros documentos: generación (orillas que admitan accesos en algún punto de cada cauce; mapa estático del agua); herramientas (pasarela que no toca el terreno y su coste por altura real en el resumen; estado Bloqueado; avisos de isla y rescate).
Decisiones del usuario (2026-11-23, cuarta): H1 altura libre mínima bajo el tablero; H2 celdas del nodo comunes a los dos grupos; H3 islas sin rescate, con aviso.
Dependen de las [PREGUNTA] aplazadas: uniones → regla 1, nodos de unión borrados y reunidos, CA-01, 02, 04, 05, 05b–d, 16b, 36c, 40c/d, 45, 48b, 51b/c y 57; cultivos → regla 7, F4, CA-24 a 28, 47 y el hash de CA-56. Ninguna impide aprobar.
Huellas (git hash-object):
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada por los especialistas): b8d1505f4ffe190f712a6c5c9c5fee9ca4f9e2ec
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada por los especialistas): d6f4222e430cb6b3d71ee8cbac1b18d7c61f292e
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada): 5200e610ee823e4a84af9936d705d46d9f219fcb
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada): ac019467da39bfe294c52d5625766a0039b1cf56
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída: ff665805…; tras alinear): ae583059d87c144a23675447cafddc60eb8d19f2
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 920dbf26542db7452fd9d1e1edd3c541a92e6882
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 504adde2b94b91f4fc45038312f636fc1dfebe9a
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4e15a76fa99cd67f6c8429caf125e600218bed33
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Cambios sin revisión — 2026-11-23 (tras la primera revisión de generación)
Por la primera revisión de `mundo/generacion-del-mapa` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 9 (garantía de cruce): generación garantiza orillas con acceso a lo largo del cauce del río y en un tramo de cada rambla; las ramblas usan `ancho_rambla_max_m` (generación, F4, V11). Se quitan los dos "pendiente" de generación.
- Dependencias y Referencias cruzadas: `ancho_rambla_max_m`, mapa estático del agua y tierra natural transitable (generación, V7).
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/logistica/caminos/especificacion.md: ee06c3d4394cac165ac92b4b5c2f40e20d82606a
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: f023d46b9dd90e2daf974d5d2aa1a94ba7e0ddfb

## Cambios sin revisión — 2026-11-23 (tras la primera revisión de hidrología)
Por la primera revisión de `agua/hidrologia` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 9 (aviso de dique): la frase condicional "cuando hidrología exponga el nivel de crecida por cauce" pasa a citar el nivel de crecida ordinaria que hidrología ya expone por celda del mapa estático del agua (su regla 14 y F6). No es la recomendación W1 (aviso por condición hidráulica), que sigue pendiente de decisión del usuario.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/logistica/caminos/especificacion.md: f46191d44fbdca145d64c87395cd1895257b4cb1
- docs/10-sistemas/agua/hidrologia/especificacion.md: c0e2890d7e66eb83458f1266bef79cd3939787d1

## Cambios sin revisión — 2026-11-23 (tras la cuarta revisión de terraformación)
Por la cuarta revisión de `mundo/terraformacion` (ver su `revisiones.md`, decisión T-D3 del usuario: el río es orografía, sin ninguna protección), con aprobación del usuario:
- Regla 9: se quita la excepción "el cauce del río no se corta"; no hay excepciones.
- Regla 9 (garantía de cruce): se quita la salvedad del margen del río.
- Regla 12: se quita el bullet de `margen_borde_rio_m` (tramo no construible junto a la entrada o la salida).
- Referencias cruzadas: regla 11 de terraformación como "el río como orografía".
- pruebas.md: CA-52 y CA-64 reescritos (construibles).
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/logistica/caminos/especificacion.md: 58193ba6dece569078971c58c562822885c3ba49
- docs/10-sistemas/logistica/caminos/pruebas.md: 19fbb6367eff36e5c462437e2a27d785a88a9a1f
- docs/10-sistemas/mundo/terraformacion/especificacion.md: f5d7ccd528b87aa4f75893b4f9a23d3416fdc7b4

## Revisión — 2026-11-23 (quinta) — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: M-L · Especialistas: systems-designer, world-builder, ai-programmer, economy-designer, ux-designer, technical-artist, qa-tester; síntesis: creative-director
Bloqueos: 8 · Recomendaciones: ~30 · Veredicto anterior resuelto: parcialmente (1 de 7 resuelto, exención de solape; 6 a medias)
Resumen: sin choque con los pilares y fórmulas correctas (F1–F5 recalculadas). Con el río como orografía (T-D3) aparecían casos sin regla (obras bajo una pasarela), y faltaban pasarelas bajas sobre obras, el encargo que se queda sin apoyo, la tabla de Bloqueado alineada con terraformación, la definición de isla, la hondonada, los avisos de agua y varios criterios no medibles. Se revisó en la misma sesión con C-D1 y C-D3 elegidas por el usuario (opción b) y el resto recomendadas. Necesita una sexta revisión independiente, centrada en islas, Bloqueado, obras bajo el tablero y hondonada. Las [PREGUNTA] de uniones y cultivos siguen aplazadas.
Hallazgos:
- [BLOQUEO] Regla 9 y 12: obras ajenas bajo una pasarela sin regla. → C-D1 (b): se permite mientras quede `altura_pasarela_min_m` y no rebaje los extremos; si no, la pasarela cuenta como pisada y se borra, con aviso en el plano de la obra.
- [BLOQUEO] Regla 9: pasarela baja sobre camino, vado, edificio o acopio. → No construible bajo `altura_libre_min_m`; pilares sin colisión.
- [BLOQUEO] Regla 12: encargo sin empezar o en obra sin apoyo tras una obra ajena exenta. → Revalidación al terminar la obra ajena; Bloqueado; exención también sin empezar.
- [BLOQUEO] Estados: Bloqueado desalineado con terraformación, sin disparador, filas que faltaban. → Entrada desde sin empezar o en obra; revalidación con cualquier encargo con huella en sus celdas; cancelar → Cancelado o Cerrando; editar; En reemplazo × Cortado; estados finales; aviso solo la primera vez.
- [BLOQUEO] Regla 8: islas sin definición ni identidad. → Zona conectada, identidad por menor índice, aviso que lleva la vista, marca "atrapado", islas por agua por estación, destino inalcanzable aparte.
- [BLOQUEO] Regla 9: hondonada sin definición; vado en llano. → `profundidad_hondonada_min_m`; vado y pasarela solo en cauce, zanja u hondonada.
- [BLOQUEO] Regla 9: aviso de dique a cualquier camino que cruza; nivel de crecida solo en celdas estáticas. → Avisos de agua: dique solo con relleno o superficie elevada en un cauce (no vado ni tablero); crecida con la celda estática más cercana; "intransitable ahora". W1 descartado.
- [BLOQUEO] pruebas.md: CA-40e imposible, CA-67/49 sin geometría, CA-13 disyuntivo, CA-53a/c/d y CA-51d mezclados, faltaban criterios. → Cabecera con convenciones y celdas del nodo; CA-13a/b, 39c/e, 40e, 51d–i, 53a/c–l, 60/60b, 61/61b/61c, 62/62b–d, 67/67b, 69/69b y CA-70 a CA-74.
- [RECOMENDADO] Aplicado: rescate en la zona conectada del destino (C-D5); A_pilares por hueco real (C-D6); camino por agua profunda con aviso (C-D7); histéresis del agua en terreno abierto; "tick" en vez de "paso"; alturas sobre el terreno natural y tablero en todo su ancho; restos del alineado (nivel de crecida, avisos).
- [RECOMENDADO] Sin aplicar: tierra firme sin agua visible se mantiene (C-D3 b, decisión del usuario); accesos que flotan en la pasarela suelta; madera sin productor y reparto entre muros y pasarelas (leña = madera); camino de tierra frente a sendero (SimCli); pasarela en obra visible; madera de una pasarela borrada en obra; acopios automáticos en el plano del camino; grupos visibles; garantía de generación sobre distancia entre tramos del cauce; unión en extremo de pasarela (uniones); validación de `longitud_suavizado_m`; "Pendiente de arquitectura" (cola de replanificación, LOD de marcas, hash de malla, presupuesto, tamaño de mapa y colonos).
Decisiones del usuario (2026-11-23, quinta): C-D1 (b) obras bajo una pasarela con holgura; C-D2 pasarela baja sobre obras no construible; C-D3 (b) tierra firme sigue exigiendo sin agua visible al trazar; C-D4 hondonada definida, vado y pasarela solo en cauce, zanja u hondonada; C-D5 rescate en la zona del destino; C-D6 pilares por hueco real; C-D7 agua profunda con aviso; C-D8 W1 no se hace.
Dependen de las [PREGUNTA] aplazadas: uniones → CA-01 a 05d, 16b, 36c, 40c/d, 45, 48b, 51b/c, 57, 60b, 67 (escenario), parte de 49, uniones sobre el tablero, unión en extremo de pasarela, malla de nodos T/X; cultivos → regla 7, F4, CA-24 a 28, 47 y el hash de CA-56. Ninguna impide aprobar.
Huellas (git hash-object):
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada por los especialistas): 58193ba6dece569078971c58c562822885c3ba49
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada por los especialistas): 19fbb6367eff36e5c462437e2a27d785a88a9a1f
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada): 9e23e4e7ac925d715ad383b8cfddd47ed804b9eb
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada): 0377d27bc3f58276c6e011a6fa9e4e040dc6b782
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída: f5d7ccd5…; tras alinear): f9924ce119663cfa87d0d68c34e285dc0b46ee10
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (leída: 9d7cefa5…; tras alinear): a4f7ca305494598db487b477872351dcf9047834
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: e3c30ec6647003a27aa4f02ef9f1fe91a6ed55dc
- docs/10-sistemas/agua/hidrologia/especificacion.md: c0e2890d7e66eb83458f1266bef79cd3939787d1
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4e15a76fa99cd67f6c8429caf125e600218bed33
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-25 (sexta) — Verdict: NEEDS REVISION (revisada en la misma sesión; sesión independiente caminos-r6)
Modo: design-review · Alcance: islas, Bloqueado, obras bajo una pasarela (C-D1), pasarela baja (C-D2), hondonada (C-D4), criterios nuevos de la quinta y regla 8 (rescate) frente al reloj de pasos de `partida/tiempo`.
Bloqueos: 4 corregidos aquí, 1 pregunta abierta para el usuario, 1 bloqueo cruzado con terraformación · Recomendaciones: 3 aplicadas, 4 propuestas a otros documentos
Resumen: sin choque con pilares ni con C-D1 a C-D8 (no reabiertas). Las fórmulas siguen bien (F1 a F5 recalculadas; CA-16, 24, 26, 29, 30, 31, 42 y 61c comprobados). Las obras bajo una pasarela y la pasarela baja están cubiertas, con dos huecos: la pasarela confirmada sin empezar no se revalidaba y los pilares podían caer sobre un camino. Falla la definición de isla: la zona de un colono de tierra firme con destino en una isla queda marcada como isla, y eso es un destino inalcanzable. Además, el rescate escribía la posición de un colono desde la fase 2, y partida/tiempo exige que eso vaya como orden.
Hallazgos:
- [BLOQUEO] Islas (regla 8): la definición etiqueta como isla la zona de un colono cuyo destino está en otra zona, sea atrapado o no. La identidad por menor índice cambia al unir o partir zonas. → **Pendiente de decisión del usuario**: [PREGUNTA] nueva en la regla 8 y en Preguntas abiertas (bloquea la aprobación). Sin test de la tierra firme; se añadirá con la decisión.
- [BLOQUEO] Estado Bloqueado frente a terraformación: su regla de estados solo admite Bloqueado por el resto de un camino partido o por un mod; caminos pide además la obra ajena (regla 12) y la revalidación con cualquier encargo con huella en sus celdas, y terraformación revalida solo "la obra que lo impedía". Avisos: caminos "la primera vez"; terraformación "un aviso por encargo y causa". → Caminos mantiene su texto (decisión de la quinta revisión) y lo deja explícito en la tabla; **propuesta a `mundo/terraformacion`** (sección de estados) para que la alinee. Bloquea hasta entonces.
- [BLOQUEO, corregido] Regla 8, rescate (línea del "último proceso por paso"): el rescate cambia la posición de un colono, y `partida/tiempo` regla 12 dice que lo que escribe otro sistema va como comando aplicado en la fase 1 del paso siguiente. Además "acaban de quedarse" no estaba definido. → El rescate es una orden que se aplica en la fase 1 del paso siguiente; quién escribe la posición lo declara `colonos` (acción pendiente); una orden que ya no sirve se descarta y espera al reintento diario. CA-53a, CA-53j y CA-53n ajustados. Comprobado sin cambio: el orden dentro de un fotograma (`partida/tiempo`, decimosexta) no afecta al rescate, porque una acción del jugador en el fotograma de un paso k es un comando para k+1.
- [BLOQUEO, corregido] Pasarela confirmada sin empezar: la holgura bajo su tablero solo se revalidaba si estaba construida o en obra. → Revalidación al terminar una obra ajena que cambie celdas bajo su tablero; Bloqueado (regla 9, estados). CA-62e nuevo.
- [BLOQUEO, corregido] Pilares sobre obras: la regla de pasarela baja no decía que los pilares no pueden caer sobre un camino, vado, edificio o acopio (quinta: "pilares sin colisión", no llegó al texto). → Regla 9. CA-62f nuevo.
- [BLOQUEO, corregido] Vado y pasarela "solo en cauce, zanja u hondonada": no había criterio de cruce. → Se fija: el tramo tiene que cruzar alguna celda de cauce, zanja u hondonada (lectura de esta revisión, a confirmar). CA-75 nuevo.
- [RECOMENDADO, corregido] Cadencias: el reinicio del aviso de Cortado por estación lo asigna `partida/tiempo` (regla 12, fase 3) a caminos y no estaba en la tabla. → Fila nueva.
- [RECOMENDADO, corregido] pruebas.md: CA-51e aparecía dos veces (la segunda pasa a CA-51j); CA-51b contaba "3 nodos sueltos" donde son cuatro (tres de la unión y el nuevo extremo).
- [RECOMENDADO, corregido] Pendiente de un camino de rasante fija de 1,5 m: "unos 34°" → "unos 33,7°" (0,5 = 0,75 · tan θ).
- [RECOMENDADO, propuesta] `interfaz/avisos`: partida/tiempo regla 9 deja a avisos decidir qué avisos son críticos (pausan). Caminos debe proponer cuáles (Cortado, isla).
- [RECOMENDADO, propuesta] `interfaz/herramientas-de-trazado`: códigos de consulta para pasarela sin empezar revalidada, pilar sobre obra y cruce sin cauce; el aviso de Bloqueado.
- [RECOMENDADO, propuesta] `colonos` (sin especificación): dueño de la posición al rescatar y de la orden de movimiento.
- [RECOMENDADO, sin aplicar] "En reemplazo" partido por una obra ajena: no dice qué pasa con la obra nueva; "Bloqueado" editado sin empezar: la fila de Cerrando sugiere que siempre hay Cerrando.
Decisiones del usuario: ninguna nueva en esta sesión. Pendiente: decisión sobre islas (regla 8, [PREGUNTA]).
Dependen de las [PREGUNTA] aplazadas: uniones (sin cambio); cultivos (sin cambio); islas (nueva).
Huellas (git hash-object, tras esta revisión):
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada): 8716fd14a63152a1bad8f2c7ff8057062eb119a2
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada): 9fb242022222b649f0d490c910600b522fb928fe
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída; propuesta pendiente): 481d1cad55b1235cb6a7a3ee21f067d9bbe7a900
- docs/10-sistemas/partida/tiempo/especificacion.md (leída): 42c923805b151f2f54597f63ae23c58c2a6fee24
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (leída): 7a46e9dfc6d59e66537928ddf3341bf3c743c071
- docs/10-sistemas/agua/hidrologia/especificacion.md (leída): 8d09999d08995c18a0ae98bc64165de8c0054df6
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (leída): 5e4591caacbcc5675eb6153271aac1143e456f24

## Revisión — 2026-11-25 (séptima) — Verdict: NEEDS REVISION (corregida en la misma sesión; necesita una revisión independiente más)
Modo: lean (lentes aplicadas por la sesión, sin especialistas) · Tamaño: M · Revisión completa de `design-review`, sesión independiente caminos-r7 (no escribió la especificación).
Bloqueos: 4 corregidos · 1 propuesta pendiente a otro documento · Recomendaciones: 4 · Veredicto anterior resuelto: parcialmente (islas, sí; herencia de En reemplazo y hondonada, no)
Resumen: sin choque con pilares ni con C-D1 a C-D8 ni con las decisiones de hoy. Fallaban la definición de isla (la frase decía lo contrario de la decisión de hoy), la identidad de la isla por índice, la herencia de En reemplazo (la tabla decía Partido y el texto, que el resto sigue En reemplazo; sin criterio de prueba) y la condición de hondonada (regla 9 hablaba de celdas, la definición y CA-73 de tramos). Se corrigió con las decisiones del usuario del 2026-11-25: tierra firme = zona conectada más grande (empate, menor índice); original Partido y restos En reemplazo; hondonada es propiedad del tramo.
Hallazgos:
- [BLOQUEO, corregido] Regla 8: la definición de isla marcaba como isla a tierra firme cuando un colono tiene destino en una isla. → Criterio de tierra firme (zona más grande; empate, menor índice). CA-53o ajustado al criterio.
- [BLOQUEO, corregido] Regla 8: la identidad de una isla por menor índice contradecía "una isla distinta vuelve a avisar". → El índice no identifica una isla; la identidad es la zona resultante.
- [BLOQUEO, corregido] Regla 12 y tabla de estados: En reemplazo → Partido frente a "se sigue en En reemplazo". Sin criterio de prueba. → El original pasa a Partido; cada resto queda En reemplazo con la parte de su obra nueva que le corresponde. Fila nueva; CA-51k nuevo.
- [BLOQUEO, corregido] Regla 9: "celda de hondonada" frente a hondonada como propiedad del tramo (CA-73). → La condición de hondonada es del tramo; CA-75 con caso positivo de hondonada.
- [BLOQUEO, propuesta] Estados, Bloqueado frente a `mundo/terraformacion` (arrastrado de la sexta): la terraformación no menciona En reemplazo ni Partido. Propuesta a `mundo/terraformacion`; bloquea hasta que se alinee.
- [RECOMENDADO, sin aplicar] CA-53d y CA-53l: no dice si el destino de la plataforma está en tierra firme; si lo está, debe dar aviso de destino inalcanzable también.
- [RECOMENDADO, sin aplicar] "Tierra firme" aparece en la regla 9 (extremos de pasarela) y en CA-53m; con el criterio nuevo ya está definida por la regla 8, pero conviene citarla allí.
- [RECOMENDADO, sin aplicar] Avisos de "destino que nadie alcanza" (regla 16) y "destino inalcanzable" (CA-53l): mismo concepto con dos nombres.
- [RECOMENDADO, sin aplicar] CA-40e: "a 1,00 m" con `altura_relleno_aviso_m` = 1: aclarar "más de 1,00 m".
Decisiones del usuario (2026-11-25, séptima): tierra firme = zona conectada más grande, empate por menor índice; herencia de En reemplazo: original Partido, restos En reemplazo; hondonada: condición del tramo.
Dependen de las [PREGUNTA] aplazadas: uniones (sin cambio); cultivos (sin cambio). Islas: sin preguntas abiertas.
Pendiente de otros documentos: `mundo/terraformacion` (estados: Bloqueado y En reemplazo/Partido); `interfaz/herramientas-de-trazado` (estados En reemplazo y Partido, si los muestra).
Huellas (git hash-object, tras esta revisión):
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada): f89ea0e0a23c36633946f9e6ca50474601b5eb06
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada): 11e10518d455f7394771e62cfd2744f48754d091
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída): b16b1b8a98de59d3d978e103ca1f25ba402770fa
- docs/10-sistemas/partida/tiempo/especificacion.md (leída): 0218e272f7ebbf46912e28c51754203a99ebd1f9
- docs/10-sistemas/agua/hidrologia/especificacion.md (leída): 8d09999d08995c18a0ae98bc64165de8c0054df6
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (leída): 304c391436a20696ae43256abe58d22d7f5047da
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (leída): c7c61355b5bd230c609abbe63a16edc0ad02c266
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-25 (octava) — Verdict: NEEDS REVISION (corregida en la misma sesión; sesión independiente caminos-r8)
Modo: full · Tamaño: M · Especialistas: systems-designer, world-builder, ai-programmer, ux-designer, economy-designer, technical-artist, qa-tester; síntesis: creative-director
Bloqueos: 8 (corregidos; 3 con decisión del usuario y 1 de nombre) · Recomendaciones: ~40 (12 aplicadas) · Veredicto anterior resuelto: sí (los recomendados de la séptima, CA-53d, CA-53l, CA-40e y "tierra firme", aplicados; Bloqueado ya alineado por terraformación)
Resumen: sin choque con pilares, descripción ni con C-D1 a C-D8 y las decisiones del 2026-11-25. Las fórmulas están bien (F1 a F5 y los criterios numéricos recalculados). Los fallos se concentraban en la regla 8: una isla de un solo sitio anulaba el rescate, no se decía cuándo se evalúan las islas, la isla del agua sin tramo Cortado no tenía aviso, el destino inalcanzable contradecía CA-53m y "tierra firme" tenía dos sentidos. Además, los pilares no tenían posición y dos criterios eran imposibles. Se corrigió con las decisiones del usuario.
Hallazgos:
- [BLOQUEO, corregido] Regla 8 y 9: "tierra firme" con dos definiciones. → Tierra firme = zona conectada más grande (regla 8); los extremos de pasarela pasan a "orilla seca" (decisión del usuario). Propagar a herramientas-de-trazado (l.158, CA-48f) y generación (l.119, l.150, V11).
- [BLOQUEO, corregido] Regla 8: un colono sin salida forma una isla de un sitio y no se rescataba. → Primero el rescate; un sitio sin salidas no se evalúa como isla; rescate fallido por radio da solo su aviso. CA-53v.
- [BLOQUEO, corregido] Cadencias: no decía cuándo se evalúan zonas, islas y destinos. → Por evento, fase 2, tras Cortado/Construido y el agua de los sitios, antes del rescate. Zona conectada en los dos sentidos.
- [BLOQUEO, corregido] Regla 8: isla del agua sin tramo Cortado, sin aviso; causa sin regla. → Decisión del usuario: aviso de isla normal con la vista en el sitio inundado más cercano, una vez por estación. Causa: la obra del paso (menor identificador); con obra y agua, la obra. CA-53s, 53t, 53u.
- [BLOQUEO, corregido] Regla 8 frente a CA-53m: destino inalcanzable. → Decisión del usuario: destino de algún colono de tierra firme fuera de ella; uno por destino, vuelve a avisar si deja de serlo y vuelve a serlo. CA-53l y CA-53r. Un solo nombre, "destino inalcanzable".
- [BLOQUEO, corregido] Regla 9: pilares sin posición (CA-62f no calculable). → Decisión del usuario: uno en cada extremo y los mínimos para no pasar de `separacion_pilares_m` (nuevo, 3 m; 1–10), a distancias iguales, centrados. CA-62f y CA-62g.
- [BLOQUEO, corregido] pruebas.md: CA-62e (cancelar una obra terminada) y CA-53k (entrar andando en una isla) imposibles. → Reescritos.
- [BLOQUEO, corregido] Dependencias: "la señal en el mundo basta" con avisos, falso para islas y destinos. → Fuerte para islas y destinos: no se implementan hasta que `interfaz/avisos` tenga especificación.
- [RECOMENDADO, corregido] En reemplazo cancelado vuelve a Construido o Cortado; Bloqueado o sin empezar editado → Cancelado sin Cerrando si no había empezado; regla 10 (vado, pasarela y obra no anulan el sendero); barro de la regla 8 igual que F1; estado de agua de un sitio con histéresis (estados, F1, guardado); regla 16 con causa, orden determinista y aviso de la obra nueva bloqueada; ejemplo de F5 y convención "sobre llano" en pruebas (C-D4); CA-40e separado (CA-40f); CA-53d separado (53q, 53r) y completado; CA-53o con tierra firme; CA-53f en metros; CA-73 con frontera exacta; CA-76 a CA-82 (En reemplazo, reinicio de Cortado por estación, Bloqueado una vez, Bloqueado editado); coste de zonas a Pendiente de arquitectura.
- [RECOMENDADO, sin aplicar] Economía (medir con SimCli): el vado siempre sale peor que un camino por el cauce; el camino en llano apenas compensa frente al sendero (~600 días a 50 travesías); sendero ≤ tierra en validación; coste de una edición (Δárea); tala barata con un camino cancelado; reserva de madera de pasarelas grandes frente a muros (obras).
- [RECOMENDADO, sin aplicar] Fórmulas y datos: "/4" del muestreo como parámetro y validación con `longitud_suavizado_m`; `ajuste_terreno_max_m` mínimo 0,1; rango de `umbral_sendero × decaimiento_uso_dia` y rango propio de `umbral_borrado_sendero`; travesía "entra" frente a "paso completado"; tolerancia de umbrales en coma flotante (→ ADR); cota inferior de F1; colono sin destino ("mayor zona a su alcance" sin definir); exención de pendiente en En reemplazo.
- [RECOMENDADO, sin aplicar] Visual: sendero que aparece de golpe y en escalera de rejilla; irregularidad de bordes dentro de la huella; parámetros visuales en data/; presupuesto de render y CA de rendimiento; "la altura de los pilares se lee" y "cuando se embarra, se nota" sin criterio; vado con agua por las piernas depende de colonos.
- [RECOMENDADO, sin aplicar] Mundo: garantía de cruce con desborde de primavera (medir en R-04); aviso de crecida con "la celda más cercana"; V11 en celdas; franja de una pasarela con "respetar caminos"; pasarela Bloqueada sin encargo (es del tramo).
- [DESACUERDO] world-builder: la zanja del jugador bloquea (nadie la entrega). creative-director: propuesta a terraformación, no bloquea caminos. Se queda como propuesta.
Decisiones del usuario (2026-11-25, octava): isla del agua sin tramo Cortado → aviso de isla con vista al sitio inundado más cercano, una vez por estación; destino inalcanzable → desde tierra firme; pilares → fijos por `separacion_pilares_m`; "tierra firme" queda para la zona más grande y los extremos de pasarela pasan a "orilla seca".
Dependen de las [PREGUNTA] aplazadas: uniones y cultivos (sin cambio); reloj del desgaste (abierta, no bloquea).
Pendiente de otros documentos: `mundo/terraformacion` (zanja del jugador como marca persistente por celda; pregunta 3, encargo de En reemplazo partido; pasarela fuera de las causas de Bloqueado del encargo); `interfaz/herramientas-de-trazado` y `mundo/generacion-del-mapa` ("orilla seca"); `agua/hidrologia` (nivel de crecida para el aviso de crecida, no de dique; Cortado de caminos como fuente del tablero inundado; excepciones de la regla 10); `interfaz/avisos` (marcas, datos de cada aviso, agrupación por obra); `colonos` (momento del cambio de destino; destino con varios accesos).
Huellas (git hash-object):
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada por los especialistas): 5c3e789864ccc24c1ea822224488020f37824c78
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada por los especialistas): ec82a3b19baa703e00015f8c2956597a8ec8046e
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada): 52818c5af3fac384c06153609e2f79c474549e24
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada): c418760200ebe4e8f8540a8812c5df12ddccb3c1
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída): e3be7e53a5275ace4de6b15e5cbc6c22a9601c2b
- docs/10-sistemas/partida/tiempo/especificacion.md (leída): b2d501ef288ce6b54ce9edf1f3e46bfc38b444b4
- docs/10-sistemas/agua/hidrologia/especificacion.md (leída): 8d09999d08995c18a0ae98bc64165de8c0054df6
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (leída): 9f9a42a006c8f39ffef8e843bb29bed41f528ac4
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (leída): da5d220d9b2ce4275ccbcd18e8fc76407ca60fa3
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-25 (novena) — Verdict: NEEDS REVISION (redacción corregida en la sesión; faltan 2 decisiones nuevas y 2 preguntas abiertas; sesión independiente caminos-r9)
Modo: lean (lentes aplicadas por la sesión; desde la octava, que fue full, solo había cambiado una línea) · Tamaño: M · Especialistas: ninguno
Bloqueos: 7 (5 corregidos; 2 piden decisión del usuario) · Recomendaciones: 6 · Veredicto anterior resuelto: sí (los 8 bloqueos de la octava están bien aplicados; «orilla seca» ya propagado a herramientas-de-trazado y generación)
Resumen: sin choque con pilares, descripción, C-D1 a C-D8 ni las decisiones del 2026-11-25; coherente con `partida/tiempo` aprobada (fases, rescate como último proceso de la fase 2, órdenes en la fase 1 del paso siguiente). Fórmulas F1 a F5 y CA-11, 16, 24, 26, 29-31, 53f, 60, 62g recalculados sin error. Los fallos estaban en la causa de una isla (cualquier obra del mapa, y sin caso para un colono que cambia de destino), en la identidad de la isla del agua para «una vez por estación», en los pilares sobre los propios accesos, en la herencia de En reemplazo frente a la decisión de terraformación y en el momento del reintento del rescate en las pruebas.
Hallazgos:
- [BLOQUEO, corregido] Regla 8, causa de una isla: contaba cualquier obra que terminase en el paso, aunque estuviera en otra parte del mapa, y no contaba el tramo desmantelado o borrado. → Solo la obra o el tramo que cambia algún paso entre la isla y el resto; el agua solo si cambia un sitio del borde. CA-53w nuevo.
- [BLOQUEO, decisión] Regla 8: una isla que aparece sin obra ni agua en su paso (un colono de una zona ya separada cambia su destino; la primera evaluación de la partida, por ejemplo con el río partiendo el mapa) no tiene causa ni vista. [PREGUNTA] nueva.
- [BLOQUEO, decisión] Regla 8 y 16: «isla del agua, como mucho una vez por estación» necesita una identidad que el índice no da. [PREGUNTA] nueva.
- [BLOQUEO, corregido] Regla 9: el pilar de un extremo cae siempre sobre el camino que se une allí, así que una pasarela unida a un camino existente no era construible. → Los accesos no cuentan para la holgura ni para los pilares. CA-62h. Desempate de celda en el borde (menor índice), CA-62i.
- [BLOQUEO, corregido] Regla 12 y estados: «la parte de su obra nueva sigue con él» frente a la decisión del usuario en `mundo/terraformacion` (pregunta 3, opción a: el encargo se cancela y cada resto recibe uno nuevo). → Alineado; obra nueva no construible → Bloqueado y el resto sigue En reemplazo. CA-51k ampliado, CA-51l nuevo.
- [BLOQUEO, corregido] Cadencias: las zonas iban «después de Cortado y antes del rescate», sin orden respecto a los procesos que terminan obras. → Justo antes del rescate, después de todos los demás procesos por paso. La estación de la isla del agua es la de la fecha del inicio del paso, como Cortado.
- [BLOQUEO, corregido] pruebas.md, CA-53c y CA-53j: «al empezar cada día» contradecía el reintento «al cerrar cada día» (fase 3). → Corregido; convención «tick» = paso de la simulación, para no confundirlo con el paso entre sitios.
- [RECOMENDADO, sin aplicar] Isla de Cortado (CA-53t): «solo la marca de Cortado» no dice si sus colonos llevan «atrapado»; una isla cerrada por agua en terreno abierto con un tramo ya Cortado de antes se lee como isla del agua (conviene decirlo).
- [RECOMENDADO, sin aplicar] «Paso» significa paso de la simulación y paso entre sitios en la misma regla (l. 233: «los pasos en que cambia algún paso»); valorar «paso de la simulación» en todo el texto.
- [RECOMENDADO, propuesta] `partida/tiempo` (aprobada): sus referencias a líneas de caminos (L132, L234, L235, L239) se han desplazado; mejor citar secciones. Su fase 3 y su fila de dependencias nombran solo el reinicio del aviso de Cortado; falta el de isla del agua.
- [RECOMENDADO, propuesta] `mundo/terraformacion`: ya dice que la obra nueva de un tramo En reemplazo no cuenta como solape, que es la opción «sí» de la [PREGUNTA] (a) de la regla 12 de caminos; el usuario solo tiene que confirmarla.
- [RECOMENDADO] Las [PREGUNTA] del reloj del desgaste (F4, barro) y de la regla 12 frente a terraformación afectan a reglas y criterios: impiden la aprobación salvo que el usuario las decida o las aplace de forma explícita.
- [RECOMENDADO, sin aplicar] Las recomendaciones de la octava sin aplicar (economía, datos, visual, mundo) siguen en pie; ninguna bloquea.
Decisiones del usuario: ninguna nueva en esta sesión (lanzada sin ventana).
Dependen de las [PREGUNTA] aplazadas: uniones y cultivos (sin cambio). Abiertas sin aplazar: reloj del desgaste; regla 12 frente a terraformación; isla sin causa; identidad de la isla del agua.
Huellas (git hash-object):
- docs/10-sistemas/logistica/caminos/especificacion.md (leída): 2a91e0be373753f2e4dc098eb451ffaafe1ec332
- docs/10-sistemas/logistica/caminos/pruebas.md (leída): c418760200ebe4e8f8540a8812c5df12ddccb3c1
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada): eeeaa2a441d1e24eb1b17222724580be958250e0
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada): 54cbc627ae13329d2c778e4c21f796a662e2aadf
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída): 641e6420f5ff665c7acfe00f6336c8bfcaa92ad5
- docs/10-sistemas/partida/tiempo/especificacion.md (leída, aprobada): bde5633c452f12fc73c5f3441a1c16987a1375b7
- docs/10-sistemas/agua/hidrologia/especificacion.md: 54d436a151f7d3c541b5ea2c0186c15efea3178a
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (leída): d246fffe264815548b5df110cd06cd33fca5b9a0
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (leída): 7f5f7080e932445613176a83d9897405c66630af
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios sin revisión — 2026-11-25 (decisiones tras la novena)
Sesión en paralelo caminos-dec. Aplica las decisiones del usuario del 2026-11-25 sobre las cuatro preguntas que dejó la novena revisión. Sin /design-review propia; el estado no cambia.
- C1, isla sin causa en su paso (regla 8, regla 16, casos límite): si algún sitio de su borde es intransitable por el agua, es isla del agua (causa el agua, vista al sitio inundado más cercano, una vez por estación); si no, aviso de isla sin causa, con la vista en la propia isla, una vez mientras exista. Se define el **borde de una isla** (los sitios de fuera vecinos de alguno de los suyos; vecindad → ADR), que ya usaba la causa del agua. CA-53x y CA-53y nuevos. [PREGUNTA] cerrada.
- C2, «la misma» isla del agua (regla 8, regla 16, Cadencias, guardado): una isla del agua nueva se calla si comparte algún sitio con una isla del agua ya avisada esa estación; el reinicio por estación borra la lista; el guardado incluye esos sitios. CA-53s precisado, CA-53z nuevo. [PREGUNTA] cerrada.
- C3, reloj del desgaste: aplazado de forma explícita hasta la pregunta 3 de `agua/hidrologia`; no bloquea la aprobación. Nota en pruebas.md: CA-24 a CA-27b y CA-34 cuentan en días de ese reloj. La [PREGUNTA] sigue abierta, marcada como aplazada.
- C4, regla 12 frente a terraformación: (a) la exención de solape, con la opción y sin ella, vale también para el encargo de la obra nueva de un tramo En reemplazo, y ese encargo se vuelve a validar al terminar una obra ajena que comparte celdas (si falla, la obra nueva pasa a Bloqueado); (b) con «respetar caminos», la franja de una pasarela incluye el terreno bajo su tablero, así que «obras bajo el tablero» (regla 9) y su caso límite solo se aplican sin la opción. CA-50c, CA-50d y CA-66b nuevos; CA-62d y CA-62e precisados «sin respetar caminos». [PREGUNTA] cerrada.
Pendiente de otros documentos: `mundo/terraformacion` (franja de una pasarela con «respetar caminos» en su regla 11; su párrafo de obras bajo una pasarela solo sin la opción); `interfaz/herramientas-de-trazado` (regla 22: mostrar el terreno bajo el tablero como protegido); `partida/tiempo` (aprobada: el reinicio por estación incluye el de isla del agua, ya pedido en la novena); `interfaz/avisos` (aviso de isla sin causa con vista en la isla; identidad de la isla del agua por sitios compartidos); `agua/hidrologia` (pregunta 3, que ahora decide también el reloj del desgaste).

## Cambios sin revisión — 2026-11-25 (criterio sin marcas ni avisos predictivos)
Sesión en paralelo caminos-cri. Aplica el criterio de diseño del usuario del 2026-11-25: se avisa del estado, no de la predicción; las marcas de trabajo son de la obra (solo con la herramienta abierta o la obra en ejecución); no hay «zanja del jugador». Sin /design-review propia; el estado no cambia.
- Avisos predictivos retirados (regla 9, visión general, pasarela, casos límite): fuera el aviso de dique ("el relleno puede hacer de dique", también en los accesos de una pasarela) y el de crecida ("se inundará en crecidas ordinarias"). El plano ya no muestra la altura del tablero sobre el agua (margen) ni niveles de crecida; muestra la profundidad actual. Un vado o una pasarela que nacería con el agua por encima de su umbral ya no se avisa antes de confirmar: al terminar queda Cortado y se avisa del Cortado. Se queda "intransitable ahora" (estado actual). Parámetro `altura_relleno_aviso_m` eliminado.
- «Zanja del jugador» retirada (regla 9, casos límite, tabla de interacción y dependencias con terraformación): vados y pasarelas solo en un cauce del mapa estático del agua o en una hondonada; una zanja excavada cuenta solo si su forma hace del tramo una hondonada. Caminos ya no lee las zanjas excavadas de terraformación.
- Marcas (regla 12, requisitos visuales, casos límite): el nodo suelto solo se marca con la herramienta de caminos abierta; el camino partido se lee por su hueco, sin marca propia. Las marcas de obra (confirmado pendiente, obra parada, bloqueado) desaparecen al terminar o cancelarse la obra. Se quedan, como avisos del estado actual, la señal de Cortado, "atrapado", el contorno de isla y "nadie llega".
- Dependencias con hidrología: caminos ya no lee el nivel de crecida ordinaria por celda (F6); solo lo usaba para el aviso de crecida.
- pruebas.md: CA-35, CA-40e, CA-52, CA-64 y CA-70 comprueban que no hay aviso; CA-71 pasa a "vado que nace con el agua por encima: sin aviso previo, Cortado al terminar"; CA-75 sin zanja y CA-75b nuevo (zanja que solo cuenta como hondonada); CA-59 sin marca de nodos sueltos y CA-59b nuevo (marcas solo con la herramienta); nota de "sobre llano" sin zanja.
Pendiente de otros documentos: `interfaz/herramientas-de-trazado` (avisos de dique, crecida, margen escaso y "nacerá Cortada"; propuesta de altura y `holgura_pasarela_m` contra la crecida ordinaria; "el nivel cambia con las estaciones"; dibujo del nivel de crecida en el cruce; marca persistente de nodo suelto; zanja del jugador en `cota_crecida`); `mundo/terraformacion` (zanjas excavadas que exponía para el aviso de dique; marcas de obra tras terminar); `agua/hidrologia` (regla 14: el nivel por celda ya no lo usa caminos); `interfaz/avisos` (sin marca de nodo suelto ni de partido fuera de la herramienta).

## Cambios sin revisión — 2026-11-25 (respuestas A-D y validación por la física)
Sesión en paralelo caminos-c2. Aplica las respuestas del usuario (2026-11-25) a las preguntas A-D que dejó la entrada anterior y el principio «el juego valida la física, no el estado del agua» (`production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md`). Sin /design-review propia; el estado no cambia.
- A, señal de Cortado: se mantiene como aviso del estado actual (requisitos visuales; CA-59 la cita).
- B, vado o pasarela con el agua por encima de su umbral al trazar: el plano solo muestra la profundidad actual como dato, sin aviso (regla 9, casos límite; CA-71 reescrito).
- C, marcas de obra sin empezar: "en cola" y "confirmado, sin empezar" se ven mientras la obra existe, también con la herramienta cerrada (requisitos visuales; nombres alineados con `interfaz/herramientas-de-trazado`, regla 8, en lugar de "confirmado, pendiente"; CA-59c nuevo).
- D, aviso de que una obra ajena borrará una pasarela y su madera: se mantiene, porque es el efecto seguro del plan del jugador (regla 9; CA-62d lo cita).
- Validación por la física (visión general, regla 6, regla 9, estados, cadencias, casos límite, interacción, referencias): la validación de un plano nunca lee el agua del momento. La orilla seca se valida solo por la orografía (fuera de los cauces del mapa estático del agua): **deja sin efecto la decisión C-D3 (b) del 2026-11-23** («tierra firme sin agua visible al trazar»). Con agua donde hay que trabajar, la obra espera **bajo agua** con el criterio de lámina de `mundo/terraformacion`, regla 14: la terraformación sigue esa regla; la superficie de un camino o un vado no avanza; una pasarela no empieza ni avanza con un extremo bajo agua. El tramo no cambia de estado por esperar; se ve con la marca de obra parada (terraformación, regla 15), sin aviso previo. Se quita la fila de estados "En obra → Cortado" (un vado o una pasarela ya no terminan con el agua por encima; si sube justo después, Construido → Cortado). CA-39b reescrito; CA-69 sin "sin agua visible"; CA-69c, CA-69d, CA-69e, CA-69f y CA-71b nuevos; convención "agua del momento" en pruebas.md.
- Lectura de esta sesión, a confirmar por el usuario: el agua que corre bajo el tablero no para una pasarela (si la parase, una pasarela sobre un río con agua permanente nunca se construiría y la garantía de cruce dejaría de valer). CA-69e depende de ella.
- El agua no es una entidad: revisado; caminos no trata ninguna masa de agua como objeto con nombre ni avisos. Retocadas dos frases ("charcas, inundación" → lámina de agua sobre el terreno; "una crecida inunda" → "el agua cubre"). El cauce del mapa estático se nombra solo como forma del terreno. La isla del agua es una zona de colonos aislada, no una masa de agua.
- Se queda, como aviso del estado actual: "intransitable ahora" en un camino que no es vado ni pasarela (C-D7).
Pendiente de otros documentos: `interfaz/herramientas-de-trazado` (tabla de la regla 3: "extremo de pasarela fuera de orilla seca (sobre un cauce o con agua visible)" → solo "sobre un cauce"; mostrar la profundidad como dato sin aviso en vados y pasarelas; espera bajo agua de una obra de camino entre las marcas de obra); `mundo/terraformacion` (regla 15: la espera bajo agua de la superficie de un camino usa su marca; regla 14: si el principio pide que tampoco se rellene bajo agua, es decisión del usuario); `mundo/generacion-del-mapa` (sin cambio: su mapa estático y V11 ya son de forma); `agua/hidrologia` (sin cambio; caminos lee la lámina por celda en cada tick para la espera bajo agua).
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/logistica/caminos/especificacion.md: 121e79c9ca626707e72a11a70d0308621df307c6
- docs/10-sistemas/logistica/caminos/pruebas.md: 04cd3ed2a58a87ad68396a98c5a3e356954cebd1

## Revisión — 2026-11-25 (décima) — Verdict: APPROVED (tras corregir en la sesión 3 bloqueos de redacción y coherencia; sesión independiente caminos-v)
Modo: lean (lentes aplicadas por la sesión; revisa las tres entradas «Cambios sin revisión» posteriores a la novena) · Tamaño: M · Especialistas: ninguno
Bloqueos: 3 (corregidos) · Recomendaciones: 5 · Veredicto anterior resuelto: sí (las 4 decisiones pendientes de la novena están aplicadas: C1 y C2 en las reglas 8 y 16, C3 aplazada de forma explícita, C4 en las reglas 9 y 12)
Resumen: C1-C4, el criterio sin marcas ni avisos predictivos, las respuestas A-D y la validación por la física están bien aplicados y son coherentes con los cuatro principios del 2026-11-25 (estado y no predicción; marcas de la obra; el agua no es una entidad; se valida la física) y con `partida/tiempo` aprobada (fases sin cambio; tiempo no ha cambiado desde la novena). Ningún texto lee el agua del momento para validar, no queda ningún aviso predictivo, ni marca fuera de la obra o de un estado actual, ni masa de agua con identidad. Los fallos eran de redacción: la histéresis «celda a celda» de la espera bajo agua no era la de terraformación, la decisión del agua bajo el tablero seguía «a confirmar» y la convención del agua del momento en pruebas chocaba con la clase «construible con aviso».
Hallazgos:
- [BLOQUEO, corregido] Regla 6, espera bajo agua: decía «el mismo criterio que terraformación, regla 14 … celda a celda», pero la regla 14 es por tramo (entra si alguna celda llega a `profundidad_visible_min_m` + `histeresis_bajo_agua_m`; sale cuando todas bajan de `profundidad_visible_min_m`). Con histéresis por celda, una celda entre los dos valores que nunca entró no retiene el tramo, y con la de terraformación sí. → Por tramo, sobre sus celdas de trabajo (superficie de un camino o un vado; los dos extremos de una pasarela), leída en cada paso de la simulación. CA-69f ampliado con el caso que distingue los dos criterios; Cadencias y guardado (la espera bajo agua tiene estado por su histéresis) alineados.
- [BLOQUEO, corregido] Regla 6, Preguntas abiertas y CA-69e: «el agua bajo el tablero no para una pasarela» seguía como lectura «a confirmar por el usuario». → Decisión del usuario (2026-11-25): solo la para un extremo bajo agua. Se dice además que para una pasarela el sitio donde hay que trabajar son sus extremos.
- [BLOQUEO, corregido] pruebas.md, convención «Agua del momento»: «la clase … es la misma con cualquier doble de hidrología» choca con que «intransitable ahora» es de clase «construible con aviso» (`interfaz/herramientas-de-trazado`, regla 3). → Lo invariante es lo que decide si se puede confirmar (no construible y ajustada, con sus códigos) y el coste; «intransitable ahora» no cambia si se puede confirmar. Interacción con hidrología precisada igual.
- [RECOMENDADO, corregido] Regla 6: la obra nueva de un tramo En reemplazo también espera bajo agua sin cambiar de estado. Dependencias: `partida/tiempo` figuraba como borrador; está aprobada.
- [RECOMENDADO, decisión, no bloquea] Regla 6 con el vado: su superficie espera con más de `profundidad_visible_min_m` en alguna celda, así que un vado sobre un cauce que nunca baja de esa lámina (el río con su caudal mínimo de verano, si su lámina no baja de 0,05 m) no se termina nunca: queda como obra parada, con su aviso de atasco. Es coherente con el principio cerrado; se plantea por si no es la intención. Opciones: (a) dejarlo así y medir en R-04 si el río baja de la lámina visible en verano (recomendada: es la física y el jugador lo ve); (b) para la superficie de un vado, esperar solo por encima de `profundidad_vadeable_max_m` (si se puede cruzar, se puede construir).
- [RECOMENDADO, propuesta] `interfaz/herramientas-de-trazado`, regla 3 (l. 158): «si se termina con el agua por encima, nace Cortado» contradice caminos (un vado o una pasarela no terminan con el agua por encima de su umbral: esperan bajo agua; estados). Y su l. 160 dice que los avisos de agua de hoy «no cambian la clase», mientras su fila de «intransitable ahora» le da la clase «construible con aviso»: conviene decir que no cambia si se puede confirmar.
- [RECOMENDADO, propuesta] `partida/tiempo` (aprobada): sigue citando líneas de caminos (L132, L234, L235, L239) y su fase 3 nombra solo el reinicio del aviso de Cortado, no el de isla del agua (ya pedido en la novena).
- [RECOMENDADO, sin aplicar] Las recomendaciones de la octava sin aplicar (economía, datos, visual, mundo) y las de la novena (isla de Cortado y «atrapado»; «paso» con dos sentidos en la regla 8) siguen en pie; ninguna bloquea.
Decisiones del usuario: ninguna nueva en esta sesión (lanzada sin ventana).
Preguntas abiertas: 3, todas aplazadas de forma explícita por el usuario (reloj del desgaste, campos de cultivo, límites de las uniones); ninguna impide la aprobación.
Huellas (git hash-object):
- docs/10-sistemas/logistica/caminos/especificacion.md (leída): 121e79c9ca626707e72a11a70d0308621df307c6
- docs/10-sistemas/logistica/caminos/pruebas.md (leída): 04cd3ed2a58a87ad68396a98c5a3e356954cebd1
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada): 1c841b016a7c0a7841cf07a58c43b1304cfb283a
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada): f9ccaf75f8e369cac7d794414e703432a26193d1
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída, reglas 14 y 15): d7eb585e1d49aa406ec6edc36ff2b2b5d4bed325
- docs/10-sistemas/partida/tiempo/especificacion.md (leída, aprobada): bde5633c452f12fc73c5f3441a1c16987a1375b7
- docs/10-sistemas/agua/hidrologia/especificacion.md (leída, caudal mínimo y el agua no es una entidad): f6366f16b8d4a0cc75fbabcf6ef8c4ec8b5fc3f6
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (leída, regla 3): b16f1bcde7b79a419f6fe2109e1357c2b51794dd
- production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md: 67beacd7d2eec85a2838f080abbf6ab072eb265a
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisión del usuario — 2026-11-25 (tras la décima revisión)
- **Vado sobre un cauce que nunca baja de la lámina de espera** (decisión que no bloqueaba de la décima): opción (a). Se deja así: la obra del vado espera mientras alguna de sus celdas tenga agua por encima del criterio de la regla 14 de terraformación, aunque eso haga que en un cauce con agua permanente no se termine nunca. Es la física y el jugador lo ve. Se mide en el spike R-04 si el río baja de esa lámina en verano. Sin cambios en la especificación.

## Cambios sin revisión — 2026-11-25 (reloj del desgaste y alineaciones)
Sesión caminos-d2. Sin /design-review; el estado no cambia.
- **Reloj del desgaste (C3, aplazado hasta la pregunta 3 de hidrología):** el usuario decidió (2026-11-25) que la franja de barro de `agua/hidrologia` se cuenta en días de juego; caminos aplica lo mismo: `decaimiento_uso_dia` y `dias_secado_barro` van por día de juego, sin `factor_calendario`. Nuevo bloque «Reloj» en F4 (con la constante de tiempo de 20 días de juego); unidad de `decaimiento_uso_dia` en 1/día de juego; barro de un sitio, F1, Cadencias y Parámetros en días de juego. [PREGUNTA] cerrada en Preguntas abiertas. En `pruebas.md`, la nota «Días del desgaste y del barro» pasa a días de juego, y CA-24 y CA-34 comprueban además que el resultado no cambia con `dias_por_estacion` 15 o 30.
- **Orilla seca (alineación pedida por generacion-v):** regla 9 y casos límite: fuera de las formas del mapa estático del agua (cauce, ramblas, meandros y la depresión de la charca inicial), no solo fuera de los cauces. En `pruebas.md`: la nota de islas y CA-69c alineadas; CA-69g nuevo (un extremo en cada forma no es construible; en la primera celda fuera, sí).
- **Estado del tablero (decisión W6 del usuario sobre hidrología):** hidrología publica solo la cota del agua y no tiene estado «inundado» del tablero; el estado del tablero es el Cortado de caminos. Dicho en la regla 9 (la cota que publica hidrología), en Interacción y en Dependencias. «Sitio inundado» de los casos límite y de Preguntas abiertas pasa a «sitio intransitable por el agua», el término de la regla 8.
- **Terminología:** la regla 6 y Cadencias ya decían «paso»; en `pruebas.md`, «tick» pasa a «paso» en todos los criterios, con la convención reescrita (el paso de la simulación frente al paso entre sitios). `partida/tiempo` ya figuraba como aprobada en Dependencias; la convención de pruebas la cita como aprobada.
Preguntas abiertas: 2, aplazadas de forma explícita por el usuario (campos de cultivo, límites de las uniones).

## Revisión — 2026-11-25 (undécima) — Verdict: APPROVED (tras corregir en la sesión 1 bloqueo de redacción; sesión independiente caminos-v2)
Modo: lean, acotado (sin especialistas; revisa solo la entrada «Cambios sin revisión — 2026-11-25 (reloj del desgaste y alineaciones)», diff a9ea160..de58982) · Tamaño: M · Especialistas: ninguno
Bloqueos: 1 (corregido) · Recomendaciones: 3 · Veredicto anterior resuelto: sí (décima APPROVED; C3 cerrada por decisión del usuario)
Resumen: los cuatro cambios están bien aplicados y son coherentes con `agua/hidrologia` (W6: solo publica la cota y la profundidad, el estado del tablero es el Cortado de caminos; W10: la franja de barro en días de juego sin escalar), con `partida/tiempo` aprobada (regla 4, F2: el día dura 4 min reales, sin depender de `dias_por_estacion`) y con `mundo/generacion-del-mapa`, regla 7 (las cuatro formas del mapa estático del agua y la orilla seca). No queda «tick» en la especificación ni en `pruebas.md`, ni «inundado» en caminos, ni «fuera de los cauces». CA-24, CA-34 y CA-69g son comprobables por sí solos. El fallo era de redacción: el bloque «Reloj» partía la tabla de variables de F4.
Hallazgos:
- [BLOQUEO, corregido] F4: el párrafo «Reloj» estaba entre dos filas de la tabla de variables, de modo que la fila `umbral_sendero, umbral_borrado_sendero` quedaba fuera de la tabla (Markdown roto: la variable perdía tipo, rango, unidad y origen). → Fila devuelta a la tabla y el párrafo, después.
- [RECOMENDADO, corregido] F4, «Reloj»: «con 15 días por estación son 80 min reales» condicionaba la cifra a `dias_por_estacion`, pero el día de juego dura 4 min reales sea cual sea (`partida/tiempo`, D18 y F2). → «con el día de 4 min reales de `partida/tiempo`». Se dice además la clase de la regla 4 de tiempo (reloj del día, sin escalar, como la franja de barro de hidrología) y se cita W10; «20 días» pasa a «unos 20» (1/0,05; la constante exacta de 0,95ⁿ es 19,5).
- [RECOMENDADO, propuesta] `interfaz/herramientas-de-trazado` (aprobada), regla 3, l. 157: «extremo de pasarela fuera de orilla seca (dentro de un cauce del mapa estático del agua, regla 13)» se ha quedado más estrecho que caminos (regla 9: cualquiera de las cuatro formas). La clase y su dueño (caminos) no cambian; conviene alinear el paréntesis con /propagate-design-change.
- [RECOMENDADO, observación, no bloquea] Garantía de cruce y charca inicial: la forma «charca inicial» incluye su conexión con el cauce (`mundo/generacion-del-mapa`, regla 7), así que una pasarela perpendicular al cauce justo donde llega la conexión tiene un extremo fuera de orilla seca y no es construible, aunque la regla 9 de caminos diga que generación garantiza accesos «a lo largo de todo el cauce». El cauce sigue cruzándose en cualquier otro punto, y la interpretación vigente (la garantía cubre cauce y ramblas, no meandros ni charca) no causa un problema real. Opciones: (a) dejarlo así (recomendada); (b) que generación diga en sus reglas 2 y 4 que la garantía excluye el tramo del cauce donde llega la conexión de la charca.
Decisiones del usuario: ninguna nueva en esta sesión (lanzada sin ventana).
Preguntas abiertas: 2, aplazadas de forma explícita por el usuario (campos de cultivo, límites de las uniones); ninguna impide la aprobación.
Huellas (git hash-object):
- docs/10-sistemas/logistica/caminos/especificacion.md (leída): 6660da31189c07b2f84330033bc4aec765502877
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada): c5b97b7d65f0b516159bfdae7f2f13abaa753a91
- docs/10-sistemas/logistica/caminos/pruebas.md (leída, sin cambios): 2f6c818eaccd0bcd7eb00b7941cb291faf8f30ac
- docs/10-sistemas/agua/hidrologia/especificacion.md (leída, W6, W10, Interacción): 59aa39863352aa7cfe92bf514b8602b24dc7d570
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (leída, aprobada, regla 3): 5674c7e136e05bfa7bde47034333eb2ce2099d42
- docs/10-sistemas/partida/tiempo/especificacion.md (leída, aprobada, regla 4 y F2): bde5633c452f12fc73c5f3441a1c16987a1375b7
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (leída, regla 7): 7a4fb0f26cd07483fbe0d39337eae05d65a9ae32
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios sin revisión — 2026-11-25 (sin orilla seca)
Sesión en paralelo caminos-fis. Aplica la decisión del usuario (2026-11-25) de quitar la regla de la «orilla seca» de los extremos de una pasarela, bajo el principio «la limitación en principio es ajustarse más o menos a las leyes de la física». Sin /design-review; el estado no cambia.
- Regla 9, extremos: un extremo de pasarela va donde haya terreno que sostenga su pilar, también dentro de una forma del mapa estático del agua (cauce, rambla, meandro o depresión de la charca inicial; por ejemplo, en la unión de la charca con el cauce). Solo lo limitan las reglas físicas de la pasarela (luz máxima, altura sobre el terreno, holgura, pilares sin colisión) y las de la red (sin uniones sobre el tablero ni dentro de un vado). Con agua en un extremo, se traza y se confirma, y la obra espera bajo agua (regla 6). Desaparece el código de motivo de orilla seca.
- Regla 9, garantía de cruce: la validación de datos (`ancho_cauce_m` / `ancho_rambla_max_m` + 2 × `separacion_nodos_min_m` ≤ `luz_pasarela_max_m`) se mantiene, con otro porqué: que una pasarela perpendicular pueda salvar todo el cauce con sus extremos y sus accesos fuera de él, sin apoyar nada en él. Ya no es una condición sobre los extremos.
- Casos límite: el del río crecido ya no habla de orilla seca; nuevo caso «extremo dentro de una forma del mapa estático del agua» (construible; con agua, espera bajo agua; si el agua no baja nunca, no empieza nunca).
- Preguntas abiertas: la de islas anota que la orilla seca se quitó después; la de «orilla seca y agua del momento» pasa a «extremos de pasarela y agua del momento»; nueva entrada cerrada: **esta decisión cierra la duda de la unión de la charca con el cauce de la undécima revisión** (su opción (b) ya no hace falta: generación no tiene que excluir ese tramo de su garantía).
- `pruebas.md`: nota de islas sin definición de orilla seca; CA-40c y CA-62h sin «en orilla seca»; CA-69c sin «fuera de las formas»; CA-69g invertido (un extremo en cada forma, con el de la charca en su unión con el cauce, es construible y da la misma consulta que fuera de la forma); CA-69h nuevo (con el extremo en la depresión de la charca bajo agua, la obra espera y empieza sola cuando baja).
- No se toca C-D4 («vado y pasarela solo en cauce u hondonada»), que otra sesión está listando para el usuario. No choca con este cambio: C-D4 mira el tramo, no sus extremos.
Pendiente de otros documentos: `interfaz/herramientas-de-trazado` (aprobada: regla 3, fila «extremo de pasarela fuera de orilla seca»; l. 161, 246 y 393; pruebas l. 155 y CA-48f); `mundo/generacion-del-mapa` (regla 7 y l. 122, 124, 155, V11, casos límite l. 286-287, pregunta cerrada l. 471; pruebas CA-12d y l. 68 y 96): la orilla seca deja de existir y V11 pasa a «se cruzan con una pasarela que salva todo el cauce».

## Cambios sin revisión — 2026-11-25 (reglas que no son física)
Sesión en paralelo caminos-reg. Aplica las decisiones del usuario (2026-11-25) sobre la lista de reglas que no son física de la sesión reglas-fis, bajo el principio «la limitación en principio es ajustarse más o menos a las leyes de la física». Sin /design-review; el estado no cambia.
- **1. Vado y pasarela en cualquier sitio** (regla 9, casos límite): deja sin efecto C-D4 del 2026-11-23. Desaparecen la definición de hondonada, `profundidad_hondonada_min_m` y la «zanja del jugador». La regla 9 pasa a llamarse «Cruzar: vado, pasarela o terraplén».
- **4. Sin largo máximo de la pasarela**: se quita `luz_pasarela_max_m`. La garantía de cruce pasa a ser física: cualquier cauce o rambla se cruza con pilares, también apoyados dentro del cauce. Se quita la condición de datos `ancho_cauce_m` / `ancho_rambla_max_m` + 2 × `separacion_nodos_min_m` ≤ `luz_pasarela_max_m`. F5 añade el ejemplo de 40 m.
- **5. Pasarela sobre un camino**: es construible si deja `altura_libre_min_m` = 2 m sobre un camino o un vado. Los pilares fijos van en los extremos y a cada lado de la franja de cada camino cruzado, y entre ellos los mínimos para no pasar de `separacion_pilares_m`, así que los contiguos pueden quedar más juntos. La pasarela sigue sin poder ir sobre edificios ni acopios, a ninguna altura. Lo simétrico: un camino nuevo bajo una pasarela no es construible si le quedan menos de 2 m o si cruza la celda de un pilar. El vano sobre un camino no pasa de `separacion_pilares_m`: queda como [PREGUNTA], porque con los valores iniciales un camino de 4 m no cabe. Se añade que una pasarela no pasa sobre otra.
- **6. El tablero no corta el terreno; la pasarela solo cae si pierde un apoyo**: se quita la holgura mínima (`altura_pasarela_min_m`). Sin «respetar caminos», una obra bajo una pasarela construida solo la borra si rebaja la celda de un pilar (cae) o si deja el terreno por encima del tablero (la pisa). En los dos casos se mantiene el aviso D. Una pasarela sin empezar o en obra pasa a Bloqueado si el terreno queda por encima del tablero o si un pilar pasa de su altura máxima. **Dudosa D1**: el rango `altura_pasarela_min_m`–`altura_pasarela_max_m` (0,5–4 m sobre el extremo más alto) se sustituye por `altura_pilar_max_m` = 8 m. Es la altura máxima de cualquier pilar, justificada por el material (un pilar de madera de una pieza). El mínimo no tenía razón material. La altura se elige por extremo, de 0 a `altura_pilar_max_m`. El grosor del tablero no cuenta en el MVP: es una simplificación técnica.
- **7. Sin largo máximo del vado**: se quita `longitud_vado_max_m`.
- **8. Acopio sobre un camino** (regla 8): sus celdas son intransitables mientras está allí; el camino no cambia de estado. Queda como [PREGUNTA] si un acopio fuera de un camino también es intransitable.
- **9.** La pendiente máxima del camino de tierra se queda en 15° (anotado en Parámetros).
- **11. Radio mínimo** (Parámetros): se mantiene por tipo. El del camino de tierra pasa de 5 a 3 m: a pie no hay radio de giro, y el límite geométrico es de más de 2 m (regla 13).
- **12. Tablero inclinado**: el tablero es una rampa recta entre sus extremos, con una pendiente de hasta `pendiente_max_grados` del camino de tierra y el ajuste F3 si el jugador pone un límite (F2, F5). Un tablero inclinado se corta cuando el agua pasa de la cota más baja del tablero sobre alguna celda.
- Se mantienen 10 (con la excepción de la pasarela sobre un camino), 13, 14 y 16.
- Estados (Bloqueado), regla 12 (pasarela borrada), regla 15 (cruces a distinto nivel), Dependencias, Referencias cruzadas, Requisitos de interfaz (altura por extremo) y Pendiente de arquitectura (pilares junto a un camino, en la rejilla) se ajustan a lo anterior. Preguntas abiertas: una entrada cerrada con las decisiones y dos [PREGUNTA] nuevas (vano sobre un camino ancho; acopio fuera de un camino).
- `pruebas.md`: notas «sobre llano», «alturas de una pasarela» y «criterios retirados». Se reescriben CA-20, CA-32c, CA-38, CA-40, CA-61, CA-61b, CA-62c, CA-62d, CA-62e, CA-62f, CA-69, CA-69g y CA-75. Se retiran CA-40b, CA-69b, CA-73 y CA-75b. Son nuevos CA-38b, CA-40g, CA-40h, CA-40i, CA-62j, CA-62k, CA-83 y CA-84.
Pendiente de otros documentos (propuestas en el informe de la sesión): `interfaz/herramientas-de-trazado` (aprobada: regla 3, filas de pasarela y vado; regla 13, oferta en hondonadas; altura por extremo; pilares calculados sobre un camino), `mundo/generacion-del-mapa` (V11 y los parámetros compartidos `luz_pasarela_max_m`; «celdas de cauce donde se admite un vado o una pasarela»), `mundo/terraformacion` (aprobada: obras bajo una pasarela y acopio sobre un camino).

## Confirmación del usuario — 2026-11-25 (decisiones de caminos-reg)
El usuario confirmó las decisiones que la sesión caminos-reg había tomado como «decisiones mías» y no se reabren: el tablero no corta el terreno y puede ir inclinado hasta la pendiente de su camino; la pasarela cae solo si pierde un apoyo; pasarela sobre un camino con al menos 2 m libres (`altura_libre_min_m`) y pilares recolocados, nunca sobre edificios ni acopios; `altura_pilar_max_m` = 8 m, con la altura elegida por extremo; un camino nuevo bajo una pasarela necesita 2 m y no puede pasar por la celda de un pilar; un camino más ancho que `separacion_pilares_m` no se salva con pasarela (cierra la [PREGUNTA] del vano, opción a); un acopio corta el paso en cualquier sitio (cierra la [PREGUNTA] del acopio fuera de un camino, opción a); pendiente máxima del camino de tierra 15°; radio mínimo de tierra 3 m. También: sin orilla seca; vado y pasarela en cualquier sitio (C-D4 sin efecto); sin largo máximo de pasarela ni de vado.

## Revisión — 2026-11-26 (duodécima) — Verdict: APPROVED (tras corregir en la sesión 2 bloqueos de coherencia y cerrar 2 preguntas con las decisiones del usuario; sesión independiente caminos-v3)
Modo: lean (lentes aplicadas por la sesión, sin especialistas; revisión completa de especificación y pruebas, con foco en las entradas «sin orilla seca» y «reglas que no son física») · Tamaño: L · Especialistas: ninguno
Bloqueos: 2 (corregidos) · Recomendaciones: 9 (6 corregidas, 3 propuestas o decisiones que no bloquean) · Veredicto anterior resuelto: sí (undécima APPROVED; las dos tandas posteriores quedan revisadas)
Resumen: las dos tandas aplican bien las decisiones del 2026-11-25 y los cinco principios (solo la física limita; avisos del estado; marcas de obra; el agua no es una entidad; se valida la física). La regla 9, F2, F3, F5, los estados, los parámetros retirados y los criterios nuevos o reescritos son coherentes entre sí y con `mundo/generacion-del-mapa` (V11 retirada, sin garantía de cruce propia), `agua/hidrologia` (aprobada: solo publica la cota; el estado del tablero es el Cortado de caminos), `partida/tiempo` (aprobada, sin cambios) y la propuesta admin para herramientas y terraformación (P-H1, P-H2, P-H3, P-H5 y P-T6 coinciden con caminos). Se han comprobado las cifras de F2, F3 y F5 y de CA-38b, CA-40, CA-40g, CA-40i, CA-42, CA-61 y CA-62f/g. La regla del acopio estaba a medias: no recalculaba las zonas y se limitaba a los caminos.
Hallazgos:
- [BLOQUEO, corregido] Regla 8 y Estados (zonas): un acopio que ocupa o deja libres celdas cambia pasos que se pueden dar, pero no estaba en la lista de eventos que recalculan zonas, islas y destinos; una zona aislada por un acopio no se habría detectado. → Añadido a la lista de eventos, a los casos límite, a la invalidación de rutas (Pendiente de arquitectura), al rescate y a F1 (rango de salida). CA-85 nuevo.
- [BLOQUEO, corregido] Regla 9, posición de los pilares: «el vano sobre un camino no pasa de `separacion_pilares_m`» y «si la franja es más ancha, no es construible» eran dos condiciones distintas (con la rejilla, el vano entre los pilares que flanquean la franja puede ser mayor que la franja). → La condición es el vano; la franja más ancha es su consecuencia. Cerrada la [PREGUNTA] del vano con la decisión del usuario (a). CA-62j fija la posición de la franja en la rejilla.
- [RECOMENDADO, corregido] Regla 8: [PREGUNTA] del acopio fuera de un camino cerrada con la decisión del usuario (a): corta el paso en cualquier sitio. CA-83b nuevo; Interacción, Dependencias y Referencias cruzadas citan los acopios de terraformación (regla 5).
- [RECOMENDADO, corregido] Estados: la fila En obra → Bloqueado no recogía la pasarela en obra cuyo terreno queda por encima del tablero o le alarga un pilar (la regla 9 sí lo decía).
- [RECOMENDADO, corregido] Regla 9, garantía de cruce: «cualquier cauce o rambla se cruza» dependía de la altura de los pilares sin decir que se cumple; con los rangos de generación (cauce hasta 2 m, ramblas hasta 3 m de hondo) y `altura_pilar_max_m` ≥ 3, un tablero a ras de las orillas siempre cabe. Dicho.
- [RECOMENDADO, corregido] Dependencias: terraformación e hidrología figuraban como borrador; están aprobadas.
- [RECOMENDADO, corregido] pruebas.md: CA-62c sin ancho del camino (el vano podía decidir el resultado); CA-40 sin largo en el caso inclinado; CA-08 con el radio antiguo de 5 m.
- [RECOMENDADO, decisión, no bloquea] Acopio vacío: caminos (regla 8, CA-83) lo hace transitable al vaciarse; la propuesta admin (terraformación, CA-94f) dice «al retirar el acopio vacío». Opciones: (a) transitable al vaciarse, porque sin montón no hay obstáculo (recomendada); (b) intransitable hasta retirarlo.
- [RECOMENDADO, decisión, no bloquea] Causa de una isla que crea un acopio: (a) la obra que lo coloca o lo llena, con la vista en el acopio (recomendada); (b) isla sin causa, con la vista en la isla (lo que da hoy el texto si el acopio no aparece al terminar una obra).
- [RECOMENDADO, propuesta] Propuesta admin, CA-45f de herramientas: «con el eje en x = 4,5, pilares a 0, 3, 6 y 9 m y sin ajuste» choca con la regla 9 de caminos (los pilares fijos flanquean siempre la franja de cada camino cruzado). Alinear CA-45f con caminos (recomendado) o cambiar caminos a «pilares regulares, recolocados solo si caen en el camino». Además: terraformación, regla 5 y CA-94f, «esas celdas del camino» → sus celdas, en cualquier sitio; terraformación l. 152 (aprobada) aún cita la hondonada de caminos.
Decisiones del usuario: las anotadas arriba (confirmación de caminos-reg), recibidas en el encargo de la sesión.
Preguntas abiertas: 2, aplazadas de forma explícita por el usuario (campos de cultivo, límites de las uniones); ninguna impide la aprobación.
Huellas (git hash-object):
- docs/10-sistemas/logistica/caminos/especificacion.md (leída): e3ae0688071d56b69848c11e5cc091a64ad5439c
- docs/10-sistemas/logistica/caminos/pruebas.md (leída): bfc93f3a241344d605a9e95e18fdeda9d075d454
- docs/10-sistemas/logistica/caminos/especificacion.md (revisada): 4f64cdf6adaffa60a6e566244d1f0c44bad94195
- docs/10-sistemas/logistica/caminos/pruebas.md (revisada): d6e1f70918bed6dc75aadaa9c148185f23577710
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (leída: reglas 2, 4 y 7, V11, Parámetros): 95c009e7e100ec557bfa6055f1a2a54d890b2b6f
- docs/10-sistemas/agua/hidrologia/especificacion.md (leída, aprobada: pasarelas, Interacción): 3be97988ff9e2600711f50254f0da2348822bf2b
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída, aprobada: regla 5): 9b203b035182581bab926ba69a0b7407882fb51d
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (aprobada, sin cambios desde la undécima): 5674c7e136e05bfa7bde47034333eb2ce2099d42
- docs/10-sistemas/partida/tiempo/especificacion.md (aprobada, sin cambios): bde5633c452f12fc73c5f3441a1c16987a1375b7
- production/informes/cambios-de-diseno/propuesta-admin-2026-11-25.md: ddea56cfc1ae80bf36665b7d04a9b817b0e37c68
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisiones y aprobación del usuario — 2026-11-26 (tras la duodécima revisión)
- **Acopio vacío** (decisión 1 de la duodécima): opción (a). Sus celdas son transitables en cuanto se vacía; sin montón no hay obstáculo. Es lo que ya dice la especificación; la propuesta admin de terraformación (CA-94f) se alinea.
- **Isla creada por un acopio** (decisión 2): opción (a). La causa es la obra que lo coloca o lo llena, y el aviso lleva la vista al acopio. Pendiente de reflejar donde haga falta en una próxima edición, por `/propagate-design-change`.
- **Pilares bajo una pasarela** (decisión 3): opción (a). Se mantiene la regla 9 (un pilar a cada lado del camino de debajo); se corrige CA-45f de la propuesta admin de herramientas.
- **Aprobación:** con la duodécima revisión en «lista para aprobar», el usuario aprueba la especificación (estado: aprobado). Siguen aplazadas las preguntas de campos de cultivo y de límites de las uniones. Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin.

## Cambios en modo admin — 2026-11-26 (isla de un corte; sin vados)
Sesión principal en modo admin. Sin /design-review; el estado no cambia.
- **Isla del agua con un tramo cortado en su borde** (decisiones del usuario, 2026-11-26; `interfaz/avisos`, reglas 6, 14 y 21): un tramo está cortado por el agua si es una pasarela Cortada o un tramo de camino con algún sitio intransitable por el agua (criterio de avisos, elegido por el usuario). La isla del agua con alguno en su borde, la que crea el corte y la que aparece más tarde por un cambio de destino, no lleva contorno ni iconos «atrapado», solo la señal de Cortado; su aviso es crítico y lleva la vista al de menor identificador. Regla 8 (islas, isla sin causa en su paso, marca «atrapado»), regla 16, casos límite y requisitos visuales (la señal de Cortado también en un camino con un sitio intransitable por el agua). CA-53s, CA-53t y CA-59 reescritos; CA-53t2 nuevo.
- **Sin vados** (decisión del usuario, 2026-11-26, tomada en la revisión de diseño de `interfaz/avisos` y propagada aquí por su indicación): el vado deja de existir. Un camino que cruza el agua es un camino normal: se cruza a pie mientras el agua no pasa de `profundidad_vadeable_max_m` y es intransitable por encima. Se quitan de la regla 9 el vado, su corte y su `factor_vado` como superficie, y de las reglas 6, 8, 10 y 12, F1, estados, casos límite, requisitos y Pendiente de arquitectura. `factor_vado` se queda como factor de vadear agua somera, con el nombre de antes; `profundidad_vadeable_max_m` sigue siendo el umbral de cruzar a pie. La herramienta ya no detecta cauces (regla 9, decisión del usuario del mismo día en `interfaz/herramientas-de-trazado`). En `pruebas.md`, los criterios del vado pasan a la pasarela o al camino que sigue el terreno (CA-28, CA-33 a CA-33c, CA-35, CA-36b, CA-37, CA-39a a CA-39e, CA-40d, CA-51b, CA-53g, CA-53w, CA-62c, CA-70, CA-71, CA-71b, CA-74, CA-75, CA-76b, CA-79, CA-80); CA-40h se retira.
- Preguntas abiertas: entrada nueva «Sin vados e isla de un corte», cerrada.
Pendiente fuera de este documento: `mundo/generacion-del-mapa`, `interfaz/herramientas-de-trazado`, `interfaz/camara-y-controles` y el registro TR quitan el vado (misma sesión). Sigue pendiente reflejar que la causa de una isla creada por un acopio es la obra que lo coloca o lo llena (decisión 2 de la duodécima).

## Cambios en modo admin — 2026-11-26 (decisiones de avisos-rev)
Sesión principal en modo admin, con las decisiones del usuario de la revisión avisos-rev (`interfaz/avisos/revisiones.md`). Sin /design-review.
- Regla 16: el aviso de «tramo cortado por el agua» vale también para un tramo de camino con algún sitio intransitable por el agua, con la señal de Cortado sobre el tramo; un tramo ya avisado en la estación se vuelve a avisar, como crítico, la primera vez en esa estación que su corte aísla colonos (una sola vez). CA-80b.
- Regla 8: una pasarela Cortada en el borde de una isla cuenta como intransitable por el agua (isla del agua; también como causa). La isla que sigue tras reabrirse un tramo es la misma: caminos publica que hereda el aviso, sin aviso nuevo; contorno e iconos solo si ya no le queda tramo cortado. CA-53t3 y CA-53t4.

## Cambios en modo admin — 2026-11-26 (propagación de recursos-y-materiales)
Sesión principal en modo admin, con las decisiones de `produccion/recursos-y-materiales` (borrador, 2026-11-26; su sección Dependencias). Sin /design-review; el estado no cambia.
- Referencia rápida y Dependencias: `produccion/recursos-y-materiales` deja de ser provisional; Interacción, Dependencias y Referencias cruzadas con el ID `madera`, las existencias (F3) y los montones sueltos; `relacionados` lo añade.
- Regla 8: nueva viñeta «Montón suelto»: no es un acopio, no corta el paso y el camino no cambia. Comprobado que no choca con el acopio, que sí lo corta: son objetos distintos (un acopio es un almacenamiento de terraformación; un montón suelto, lo que no tiene sitio en ninguno).
- pruebas.md: nuevo CA-83c (un montón suelto no corta el paso ni recalcula las zonas).

## Cambios en modo admin — 2026-11-26 (propagación de recursos-rev)
Sesión principal en modo admin, con la primera revisión de `produccion/recursos-y-materiales` (NEEDS REVISION, decisiones del usuario del 2026-11-26; commit bd852d0). Sin /design-review; el estado no cambia. Ya estaba aplicado (admin2): recursos sin «provisional» en la Referencia rápida y Dependencias.
- Regla 12 (decisión del usuario): la madera de una pasarela borrada, en obra o terminada, ya no se pierde: la que estaba en la obra y la de la pasarela terminada entran como recuperadas (entrada d de recursos), y la reservada que no había llegado vuelve como al cancelar. Nace donde dice la regla 9 de recursos, como montón suelto. Lo que se sigue perdiendo es el trabajo. Sustituye la elección del 2026-11-23 («se pierde en el MVP») para la madera de una pasarela borrada.
- Regla 9 (obras bajo el tablero) y Casos límite: el aviso del plano dice que se pierde la pasarela; su madera se recupera. Regla 15: la recuperación de material sigue fuera del MVP, salvo esta madera.
- Interacción, Dependencias y Referencias cruzadas: madera recuperada, entrada d y regla 9 de recursos.
- pruebas.md: CA-62d sin «y su madera»; nuevo CA-62f (madera recuperada de una pasarela terminada y de una en obra; F4 cuadra).
- Sin decidir (dos `[PREGUNTA]` nuevas en Preguntas abiertas, con opciones): en qué celda o celdas nace la madera de una pasarela borrada, y qué pasa con la madera de una pasarela que el jugador elimina (la elección del 2026-11-23 decía «borrada o desmantelada se pierde»; la decisión nueva solo habla de borrada).
- Pendiente fuera de este documento: `interfaz/herramientas-de-trazado` (aprobada) dice todavía que se pierde la madera de una pasarela destruida por una edición (regla 22, l.140 y l.275; CA-53e); depende de la segunda pregunta.

## Cambios en modo admin — 2026-11-26 (decisiones del usuario sobre las preguntas de admin5)
Sesión principal en modo admin, con las opciones recomendadas que el usuario aceptó el 2026-11-26. Sin /design-review; el estado no cambia.
- Dónde nace la madera de una pasarela borrada (opción a): entera, como un solo montón suelto, en la celda libre más cercana al centro de la pasarela fuera de la huella de la obra que la borra, como las plantas retiradas (regla 9 de recursos). Reglas 9 y 12; pregunta cerrada.
- Madera de una pasarela que el jugador elimina (opción a): el jugador puede desmantelar una pasarela terminada; es una obra que cuesta trabajo y su madera se recupera entera (entrada d de recursos), naciendo como la de una pasarela borrada respecto a la huella del desmantelamiento (las celdas bajo su tablero). Eliminar una pasarela sin empezar o en obra cancela su encargo y la madera vuelve como al cancelar. Deja sin efecto la elección del 2026-11-23 («borrada o desmantelada se pierde»). Regla 11 (viñeta nueva), regla 15, Interacción y Dependencias; pregunta cerrada.
- F5: `trabajo_desmantelar = fraccion_trabajo_desmantelar_pasarela × (L_pasarela × horas_pasarela_m + A_pilares × horas_pilares_m2)`, con ejemplo (25 h para la pasarela de 10 m a 1 m). Parámetro nuevo `fraccion_trabajo_desmantelar_pasarela`, 0,5 (0,1–1), **provisional** hasta fijarlo en `data/`.
- pruebas.md: CA-62f (el de la madera recuperada) comprueba la celda del montón; nuevos CA-62l (celda libre más cercana al centro, fuera de la huella y del agua, empate por identificador), CA-62m (desmantelar: trabajo, madera recuperada y dónde nace) y CA-62n (eliminar una pasarela sin empezar o en obra cancela, sin desmantelamiento).
- Sin decidir (no aplicado, en el informe a la principal): si una pasarela se sigue recorriendo mientras se desmantela. Observado y no corregido: pruebas.md tiene dos CA-62f (el de la madera recuperada y el de los pilares sobre un camino); renumerar afecta a referencias de otros documentos (terraformación, CA-87b).

## Cambios en modo admin — 2026-11-26 (decisiones del usuario sobre el desmantelamiento)
Sesión principal en modo admin, con las opciones recomendadas que el usuario aceptó el 2026-11-26 sobre lo que dejó la tanda admin6 (d1a6c94..249c956). Sin /design-review; el estado no cambia.
- Regla 11, nueva viñeta «Mientras se desmantela»: una pasarela que se desmantela se sigue recorriendo como construida hasta que termina el desmantelamiento, igual que al construirla, que se abre de una vez; se corta y se reabre con el agua como una construida; al terminar desaparece de una vez y un colono que siga dentro se rescata (regla 8).
- Estados: estado nuevo **Desmantelando**. Filas nuevas Construido, Cortado o En reemplazo → Desmantelando (eliminar una pasarela terminada) y Desmantelando → Desmantelado (termina el desmantelamiento); la fila → Desmantelado queda para los tramos que no son pasarela. Nota: Desmantelando se corta con el agua sin salir del estado, como En reemplazo, y una obra ajena que la borra la pasa a Partido (la fila «Cualquiera menos…» ya lo incluía), con el desmantelamiento cancelado y la madera recuperada una sola vez (regla 12).
- Requisitos visuales («Obra»): marca de obra «desmantelando», con icono y texto, distinguible sin color; solo mientras dura la obra; la dibuja `interfaz/herramientas-de-trazado`. Las marcas de obra se dibujan sin sombreado (`interfaz/ciclo-de-luz`, regla 10).
- Interacción (obras) y Casos límite: el desmantelamiento de pasarelas.
- Renumeración: el CA-62f de la madera recuperada pasa a **CA-62o**, el primer número libre; el CA-62f de los pilares sobre un camino conserva el suyo (lo cita CA-62h). Citas actualizadas: Preguntas abiertas («Dónde nace la madera…») y `mundo/terraformacion/pruebas.md` (CA-87b). Las entradas anteriores de este registro se dejan como estaban.
- pruebas.md: nuevos CA-62p (se recorre mientras se desmantela; desaparece y recalcula zonas al terminar), CA-62q (Desmantelando con agua), CA-62r (colono dentro al terminar: rescate), CA-62s (obra ajena que la borra mientras se desmantela: Partido, madera una sola vez) y CA-62t (captura de la marca, sin color e igual en las tres luces); CA-78 con el caso de la pasarela En reemplazo.
- Sin decidir: si un desmantelamiento se puede cancelar y cuáles son sus celdas de trabajo para la espera bajo agua. `[PREGUNTA]` en la regla 11 y en Preguntas abiertas, con opciones y recomendación.

## Cambios en modo admin — 2026-11-26 (propagación de luz-rev y clima-rev)
Sesión principal en modo admin, con la regla 10 ampliada de `interfaz/ciclo-de-luz` (luz-rev, decisiones del usuario del 2026-11-26: D2 todo lo crítico y lo de interfaz en el mundo; D3 las marcas críticas, siempre encima). De clima-rev no hay nada que propagar aquí. Sin /design-review; el estado no cambia.
- Requisitos visuales (estados críticos): la señal de Cortado, que es crítica, se dibuja sin sombreado, sin niebla ni procesado de pantalla, y siempre encima: el terreno, la vegetación y los edificios no la tapan. Ya cubría el tramo de camino cortado por el agua, que lleva la misma señal.
- Requisitos visuales (obra): las marcas de obra, que ya decían «sin sombreado» desde la entrada anterior, tampoco llevan niebla ni procesado de pantalla; no son críticas y quedan con oclusión (también en Dependencias).
- Referencia rápida, Dependencias y Referencias cruzadas: añade `interfaz/ciclo-de-luz` (débil); `relacionados` lo añade.
- pruebas.md: nuevo CA-59d (captura de la señal de Cortado a mediodía, de noche y con la luz fija, y por encima de un árbol y un edificio).

## Cambios en modo admin — 2026-11-26 (decisiones de las segundas revisiones)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-26 sobre las segundas revisiones de `produccion/recursos-y-materiales` (decisión 2a) y `mundo/clima` (dependientes que no la nombraban). Sin /design-review; el estado no cambia.
- Regla 12 (madera de una pasarela borrada; recursos 2a): solo la madera ya consumida entra como recuperada, que es la de una pasarela terminada (se consume al terminarse, regla 9). La que estaba en la obra de una pasarela en obra pasa a montón suelto sin contar como entrada, porque nunca salió de las existencias; así no se cuenta dos veces. La reservada que no había llegado vuelve como al cancelar, como antes. Dónde nace no cambia.
- Interacción (fila de recursos), Casos límite (obra bajo una pasarela) y Dependencias (recursos): la misma distinción.
- Casos límite: la «lluvia media fija de `data/` (sin clima)» pasa a citar a `mundo/clima`, que da la lluvia y las tormentas a través de la lámina de hidrología.
- Dependencias: nueva fila `mundo/clima` (borrador, débil); `relacionados` lo añade.
- pruebas.md: CA-62o, el caso de la pasarela en obra: sus 0,8 m³ pasan a montón sin entrada recuperada y F4 cuadra sin doble recuento. CA-62m, CA-62n y CA-62s no cambian (la madera de una pasarela terminada o desmantelada sigue siendo recuperada).

## Cambios en modo admin — 2026-11-26 (decisiones de las terceras revisiones)
Sesión principal en modo admin, con las decisiones del usuario sobre las terceras revisiones (recursos-rev3, avisos-rev3 y luz-rev3). Sin /design-review; el estado no cambia.
- Regla 12: «porque ya estaba en las existencias» pasa a «porque ya había entrado en el juego» (recursos-rev3, 6a y 4 a 11).
- Regla 12, lista de la obra ajena: el tramo que borra una pasarela terminada suma el trabajo de desmantelar (F5), aunque sea una obra mínima (recursos 4a).
- Regla 8, islas (avisos 2a, 8a y 9a): mientras viva su `camino_cortado`, la isla cuenta como ya avisada y al reaparecer solo vuelve a ordenarse como crítica (el aviso heredado se empareja como isla); con dos tramos que juntos aíslan solo se reavisa el que completa el aislamiento; el sitio intransitable más cercano de la isla del agua sin tramo cortado se mide desde el punto de F3 y, si empatan, el de menor índice. No se ha tocado nada más de lo que avisos-rev3 pide propagar.
- Requisitos visuales: las marcas no las tapan el agua, la lluvia ni las nubes; las críticas van encima y su parte tapada lleva trazo distinto (luz 9a).
- pruebas.md: CA-86 a CA-90 nuevos.

## Cambios en modo admin — 2026-11-27 (decisiones de suelo, vegetación y almacenamiento)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-27 sobre `logistica/almacenamiento` (opciones recomendadas). Sin /design-review; el estado no cambia.
- Regla 8: la pila de un almacenamiento no corta el paso (como un montón suelto), y una obra de camino que pisa un almacenamiento es construible, con su tramo de vaciado (terraformación, regla 5). Casos límite y Dependencias, igual; vegetación figura como borrador.
- pruebas.md: CA-91 (la pila no corta el paso) y CA-92 (obra que pisa un almacenamiento, con y sin agua).

## Cambio aprobado por el usuario (2026-11-27)
Sesión principal en modo admin, consecuencia de las decisiones del usuario («recomendadas en todas») sobre el borrador de `construccion/obras` (su pregunta 6). Sin /design-review; el estado sigue siendo aprobado.
- Regla 11: cerrada la [PREGUNTA] del desmantelamiento de pasarela. Se puede cancelar; no se ha deshecho nada, así que la pasarela vuelve a Construido o Cortado según el agua y el trabajo hecho se pierde. Sus celdas de trabajo, para la espera bajo agua (regla 6), son los dos extremos, como al construirla.
- Los «sin especificación» de `construccion/obras` pasan a enlace.
- Por qué: obras lo recomendaba y el usuario lo aprobó.

## Cambio aprobado por el usuario (2026-11-27), pruebas de la propagación de zonas, obras y necesidades
Sesión principal en modo admin, decisión del usuario del 2026-11-27. La especificación no cambia.
- pruebas.md: CA-93 (cancelar el desmantelamiento de una pasarela: vuelve a Construido o Cortado y el trabajo se pierde).

## Cambio aprobado por el usuario (2026-11-29): límites de las uniones, fusión y plataforma en ladera
Sesión auxiliar de la principal en modo admin, según el prototipo `geometria-uniones` (enfoque C) y U1, U2. El estado sigue siendo aprobado.
- **Regla 1:** se cierra la pregunta de los límites con los valores provisionales del prototipo como iniciales de `data/`; uniones cercanas → unión compuesta (U2); plataforma en ladera horizontal de lado y en rampa (U1), que no choca con `ajuste_terreno_max_m` porque se mide contra el plano inclinado. **Parámetros:** `union_angulo_min_grados`, `union_ramas_max`, `union_distancia_min_m`, `union_radio_esquina_m`, `union_tangente_max_m`, `union_rampa_m`. **Preguntas abiertas:** la de los límites queda resuelta.
- pruebas.md: CA-94 y CA-95.

## Cambio admin (2026-11-29): aspecto de las uniones aprobado (K8)
Sesión principal en modo admin. El usuario probó `prototypes/geometria-uniones` y aprueba el aspecto: PROCEED definitivo con el enfoque C.
- **Regla 1 y Preguntas abiertas:** la nota «Falta la valoración estética (K8)» pasa a «aspecto aprobado»; los valores siguen siendo los iniciales de `data/` y se ajustan al desarrollar. El estado sigue siendo aprobado.

## Cambio admin (2026-11-29): los límites de las uniones son provisionales
Sesión admin de la principal, decisión del usuario.
- **Regla 1:** nota explícita de que los límites de las uniones salen del prototipo, pueden cambiar durante el desarrollo, viven en `data/` y las pruebas los citan por parámetro. Sin cambio de valores. El estado sigue siendo aprobado.

## Cambio admin (2026-11-30): propagación de ADR-0002/0005 y C3
Sesión admin sin ventana, decisión del usuario del 2026-11-30. «Cadencias»: los pasos diarios de caminos que leen estados y tramos cortados de hidrología leen los del día anterior hasta que se evalúan en el paso R del día siguiente (paso diario diferido, C3). Criterio nuevo CA-96. Sin cambio de `estado`.
