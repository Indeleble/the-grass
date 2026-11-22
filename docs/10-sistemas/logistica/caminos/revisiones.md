---
titulo: Revisiones — Caminos
sistema: logistica/caminos
estado: borrador
fecha: 2026-11-22
relacionados:
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/logistica/caminos/pruebas.md
---

# Revisiones — Caminos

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
