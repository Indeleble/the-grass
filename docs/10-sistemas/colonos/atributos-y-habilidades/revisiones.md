---
titulo: Registro de revisiones — Atributos y habilidades
sistema: colonos/atributos-y-habilidades
estado: borrador
fecha: 2026-11-26
relacionados: [./especificacion.md, ./pruebas.md]
---

# Registro de revisiones — Atributos y habilidades

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: systems-designer, qa-tester, ai-programmer, ux-designer; creative-director (síntesis)
Bloqueos: 9 · Recomendaciones: ~30 · Veredicto anterior resuelto: primera
Resumen: Estructura completa y coherente con `partida/tiempo`. Fallaban afirmaciones que las propias fórmulas desmienten (regla 9, freno de la herencia, estados), cinco criterios que no se podían comprobar, y una fantasía (oficio, relevo, visibilidad) que dependía de trabajo y de otros sistemas sin pedírselo. Revisada en la misma sesión con las decisiones del usuario (todas las recomendadas); queda pendiente una re-revisión.
Hallazgos:
- [BLOQUEO] Regla 9: «maestro solo desde joven» es falso con F4 (80/80 desde los 30 llega a 93,6). → Reescrita: camino normal, no exclusivo.
- [BLOQUEO] Estados: faltaba Sin trabajar → Fallecido; «el declive no le toca» era falso; el Fallecido no congelaba la edad. → Corregido; edad al morir en F1.
- [BLOQUEO] F1: tramo leve sin suelo (factor negativo y discontinuo con parámetros en rango). → Suelo `factor_edad_min` en los dos tramos.
- [BLOQUEO] F3: el freno no se cumplía en los extremos (innato medio 91). → Validación h × f ≤ 0,25, `heredabilidad` hasta 0,8 y freno con G(innato).
- [BLOQUEO] F4: calibración con el principal fijo, presentada como real. → Columnas «fijos» y «real».
- [BLOQUEO] pruebas.md: CA-09, CA-16, CA-24, CA-25 y CA-29 no se podían comprobar. → Reescritos con cifras; CA-29 aplazado con la [PREGUNTA 1].
- [BLOQUEO] Requisitos a `colonos/trabajo` (habilidad en la asignación, estabilidad, sin rotación degenerada, puesto y motivo; aprendices como [PREGUNTA 4]). → Nueva subsección «Requisitos para otros sistemas».
- [BLOQUEO] Efectos visibles solo descritos, sin dueño de la Velocidad efectiva. → Requisitos 6 a 8 y [PREGUNTA 5].
- [BLOQUEO] [PREGUNTA] 1–3 abiertas. → Aplazadas de forma explícita por el usuario.
- [RECOMENDADO] F3: herencia poco visible en una familia (correlación 0,25). → h 0,7, σ 13, f 0,3 (decisión del usuario).
- [RECOMENDADO] F7: oficio previo sin ganancia de atributo. → Ganancia de la vida previa en el atributo de referencia (decisión del usuario).
- [RECOMENDADO] Interfaz: tendencia ↑/↓ con ventana indefinida. → Texto «Practicando / Sin practicar desde hace N días» (decisión del usuario); desglose que suma lo mostrado; estados vacíos; accesibilidad.
- [RECOMENDADO] Paso diario: foto del día para todos los Δ; horas entregadas por trabajo por (categoría, principal, secundario). → Aplicado.
- [RECOMENDADO] Arquitectura: azar por clave, desuso en forma cerrada, valor efectivo constante en el día. → En «Pendiente de arquitectura».
- [RECOMENDADO] pruebas.md: 19 criterios nuevos (CA-38 a CA-56) y tolerancias.
- [RECOMENDADO] Interfaz: vista agregada por oficio y fallecidos consultables. → [PREGUNTA 6] para la especificación de interfaz.
Huellas (git hash-object, versiones revisadas):
- docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md: 9b4d76e757c4f73ab26927cfb0af4934f3cb3a28
- docs/10-sistemas/colonos/atributos-y-habilidades/pruebas.md: 6fa632327ffd9d14a33c0553aace8ef025a14802
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- docs/10-sistemas/partida/tiempo/especificacion.md: 3fb1d64a5000bbc0dced6467b8265f3c2172e702
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios de la sesión principal — 2026-11-26
- [PREGUNTA 6]: cita a `interfaz/capas-de-informacion` como dueña del panel y de la lista de colonos (decisión del usuario).
- [PREGUNTA 5] resuelta por el usuario: el desplazamiento de colonos es de un subsistema nuevo, `colonos/transporte`, que lee la Velocidad efectiva (requisito 7). Actualizados Interacción, Requisitos para otros sistemas, Dependencias y la respuesta visual.
