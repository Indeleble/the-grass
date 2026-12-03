---
titulo: Revisiones — Ocio
sistema: colonos/ocio
estado: borrador
fecha: 2026-11-28
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Ocio

## Cambio admin (2026-12-03): ADR-0022, ADR-0023 y confirmaciones
«Miles de colonos» y «miles de paseantes» se sustituyen por la escala decidida: 500 colonos vivos con margen ×2 (decisión del usuario, 2026-11-30). Sin cambio de reglas ni de pruebas. `estado` sin cambios.

## Cambio admin (2026-11-30): restos de la revisión cruzada
Sesión adm-rc-restos. Confirmación del usuario (2026-11-30): pregunta 16 (`f_vel` en F4) pasa de `[PREGUNTA]` a decisión del usuario, opción (a), F4 con el colono medio; se quita de las preguntas abiertas (ya no queda ninguna) y se actualiza el texto de las marcas. `estado` sin cambios.

## Cambio admin (2026-11-30): revisión cruzada
Fuente: `docs/10-sistemas/revision-cruzada-2026-11-30.md`. `estado` sin cambios.
- **C-B3:** la cola de rutas es la regla 15 de `colonos/transporte`; el parámetro pasa a `rutas_max_por_paso` (antes `rutas_por_paso_max`); regla 19 (O14).
- **C-A3:** `velocidad_base_m_s` es de `colonos/transporte`; cifra de 50x corregida a 120 pasos/s (día de 600 s). `[PREGUNTA: aplicada la recomendada — F4 estima con el colono medio]`, `f_vel` en F4 decidido por el usuario (pregunta 16).
- **D-B1:** jornada con tope `jornada_max_h` (sustituye al «sin límites» J2); casos 27 y 28 ajustados.
- Estados de dependencias actualizados (trabajo, edificios, inicio-y-fin, ciclo de vida: aprobadas).
- Pruebas: CA-71 y CA-72.

## Cambio admin (2026-11-30): propagación de cultivos/transporte
Fuente: `colonos/transporte` (regla 2; revisiones). `estado: aprobado` se mantiene. Contrato con `colonos/transporte` confirmado (reglas 13 y 14): el motivo de la intención de paseo es `ocio` en transporte; se anota la equivalencia con el «motivo `paseo`» de este documento. `[PREGUNTA: aplicada la recomendada — mantener «paseo» como nombre de la actividad y `ocio` como motivo de transporte]`.

## Aprobación (2026-11-29)
Aprobada por el usuario tras la segunda revisión (APPROVED).

## Revisión — 2026-11-29 — Verdict: APPROVED
Modo: lean (segunda revisión, sin especialistas, sesión paralela `rev2-ocio`) · Tamaño: M
Bloqueos: 0 · Recomendaciones: 0 · Veredicto anterior resuelto: sí (NEEDS REVISION → los 4 bloqueos estaban arreglados y las preguntas 14 y 15 decididas)

Resumen: los 4 bloqueos de la revisión anterior siguen arreglados; O14 y O15 están aplicadas de forma coherente (regla 19, caso 29, parámetros `rutas_por_paso_max` y `factor_ruta_max_paseo`, pendiente 3, CA-66 y CA-67). Las decisiones J1–J3 de `production/informes/decisiones/2026-11-29-revisiones-y-prototipos.md` están recogidas (regla 25, casos 25, 27 y 28, CA-68 a CA-70) y son coherentes con necesidades (reglas 5 y 5b) y trabajo (regla 21). Solo había restos de una lectura:
- [MENOR, arreglado] Regla 3, regla 25 y CA-69 hacían que sin puesto y niños usaran la jornada por defecto de edificio (09:00–18:30); necesidades (regla 5b) dice que su horario es el de la regla 5 (libre desde las 17:00) y no cambia. Corregidos.
- [MENOR, arreglado] CA-55: el colono con la jornada por defecto de edificio entra en ocio a las 18:30 con `t_restante` 0,5 h, no a las 17:00 con 2 h. CA-68: 04:00 + 12 h + 1,5 h de comida = libre desde las 17:30, no las 16:00.
- [MENOR, arreglado] Texto obsoleto de las marcas (`[PREGUNTA 18]`/`19` ya decididas) y un `**` suelto en la pregunta 15.
Propuesta: pasar la especificación a `aprobado` (decisión del usuario). Los menores pendientes de la revisión anterior (CA-03 y CA-57 a mover a otros sistemas; visión completa en el MVP) no bloquean.

Huellas (git hash-object, tras los arreglos):
- docs/10-sistemas/colonos/ocio/especificacion.md: af7ffc4e3789be49296952e0c8a49c78cdc18b99
- docs/10-sistemas/colonos/ocio/pruebas.md: 4a713aed6467be05af2b2ed3b678f154b1b0603b

## Revisión — 2026-11-28 — Verdict: NEEDS REVISION
Modo: ligera (primera revisión, en sesión paralela `rev-ocio`, distinta de la que escribió el documento) · Tamaño: M · Especialistas: ai-programmer, qa-tester
Bloqueos: 4 (arreglados en la revisión) + 2 decisiones pendientes · Recomendaciones: 7 · Veredicto anterior resuelto: primera

Resumen: el diseño del paseo es coherente con las decisiones del usuario (MVP = paseo, siempre fuera en ocio, preferencias visibles, jornada por edificio) y con necesidades (regla 5b: la `tarde` absorbe la diferencia de jornada, así que los contextos por nombre de franja bastan), tiempo, caminos, hidrología y vegetación. Había dos fallos de determinismo y varias contradicciones de paso entre reglas, estados y criterios: se han arreglado en el documento. Quedan dos decisiones sobre el coste de las rutas (`[PREGUNTA 14]` y `[PREGUNTA 15]`); con ellas decididas se puede aprobar sin otra revisión completa.

Hallazgos:
- [BLOQUEO, arreglado] Regla 17, F3, regla 21: la clave «día + número de decisión del día» repetía claves, porque el contador se ponía a cero en la fase 3, después de las decisiones de la fase 2 del paso del cambio de día. Ahora la clave usa el **número de paso** (una decisión por colono y paso como máximo), sin contador que guardar ni reiniciar. [ai-programmer]
- [BLOQUEO, arreglado como requisito de ADR] F3: el seno, el coseno, la raíz y las sumas de pesos no dan el mismo resultado bit a bit en todos los equipos (`partida/tiempo`, regla 11). Se ha añadido a Pendiente de arquitectura 7, que bloquea la implementación de F3 y admite una forma exacta equivalente que conserve la distribución (CA-20). [ai-programmer]
- [BLOQUEO, arreglado] Reglas 7, 8 y 16, tabla de Estados, CA-01, CA-05, CA-11 y CA-33: no estaba claro en qué paso se decide. Se unifica así: Decidiendo es transitorio, el ocio decide en el paso en que ve el cambio (entra en ocio, acaba el servicio o pierde el ancla) y transporte aplica la intención en la fase 1 del paso siguiente. Se añade la transición «el ancla desaparece». [qa-tester, ai-programmer]
- [BLOQUEO, arreglado] CA-43 usaba `probabilidad_paseo`, que ya no existe (O8). Se reescribe contra un arnés con «En el ancla» para todos. [qa-tester]
- [PREGUNTA 14, para el usuario] Pico de entrada en ocio a las 17:00: 1.000 decisiones y 1.000 rutas en un paso. [ai-programmer]
- [PREGUNTA 15, para el usuario] Ruta real mucho más larga que la estimación de F4 (meandro, `factor_vado` de caminos): falta un tope. [ai-programmer]
- [RECOMENDADO, aplicado] Regla 18 y caso 12: la concurrencia no reparte a los que entran en ocio en el mismo paso. Se corrige el caso 12 y se define cómo se construye `n(g)` y cómo se reconstruye al cargar (reglas 18 y 21). [ai-programmer]
- [RECOMENDADO, aplicado] Requisito 3: necesidades no debe emitir destino por actividad mientras el colono está en ocio, porque su intención ganaría siempre. Regla 16: el ocio corre después del andar de transporte. [ai-programmer]
- [RECOMENDADO, aplicado] Regla 19 y Pendiente 2: el coste de la fase 3 es O(sitios), no O(celdas). [ai-programmer]
- [RECOMENDADO, aplicado] Regla 25: forma de la jornada según necesidades 5b, y dependencia de la `[PREGUNTA 19]` de necesidades y la `[PREGUNTA 18]` de trabajo solo para el ocio laboral de los genéricos. [ai-programmer, revisión]
- [RECOMENDADO, aplicado] pruebas.md: criterios medibles en CA-47 (el destino puede estar a 105,3 m del hogar en el contexto `nino`), CA-52, CA-55 (jornada corta recalculada con necesidades 5b: libre desde las 15:00), CA-56, CA-58, CA-44, CA-49 y CA-49b, CA-53 (H fija y fronteras), CA-54, CA-23, CA-29 (u = 5/6), CA-13b. Criterios nuevos: CA-60 a CA-65 (muerte y concurrencia, caseta demolida, rasgos estables durante el día, elección del ancla laboral, contenido del guardado, necesidades no emite destino en ocio). [qa-tester]
- [RECOMENDADO, propuesta] CA-03 y CA-57 comprueban reglas de trabajo y de necesidades: se marcan como integración y se propone moverlos a las pruebas de esos sistemas (la principal o sus sesiones). [qa-tester]
- [RECOMENDADO, sin aplicar] Visión completa en el MVP: la tabla `actividades_ocio` con `clases` y `por_defecto`, la frase sobre mods de la regla 6 y el caso 20 son de la visión completa. Es barato y evita rehacer cuando crezca el catálogo; se deja como está y la historia puede limitarlo a `pasear` fijo si lo prefiere. [ai-programmer]
- [MENOR, aplicado] Fantasía: tres frases contradecían O8 («unos vuelven a casa»), O6 («no es un rasgo que el juego le enseñe en un panel») y el MVP sin estaciones («el invierno corto»). Pendiente de arquitectura: numeración 7-9-8 corregida. pruebas.md: «F1 a F6» corregido a «F1 a F5». [revisión]

Huellas (git hash-object, tras los arreglos de esta revisión):
- docs/10-sistemas/colonos/ocio/especificacion.md: 76213fb37ff0290be00d2e4177075f4f92fad28e
- docs/10-sistemas/colonos/ocio/pruebas.md: 608b74e1d15685637111c0547822a857b794c0c2
- docs/10-sistemas/colonos/necesidades/especificacion.md: d65bbd0cb65884617d43061c2f4f9576e14dc42a
- docs/10-sistemas/colonos/trabajo/especificacion.md: 4851b89f76bbe4fdc93719e57910f215a68fe864
- docs/10-sistemas/partida/tiempo/especificacion.md: a682ad0526be14e33560767e484e01950135d8e8
- docs/10-sistemas/logistica/caminos/especificacion.md: 5203d23a6c090f46b975cce7eb457535647946d9
- docs/10-sistemas/agua/hidrologia/especificacion.md: 167b52d9926c8a57546b722ed32c95345713b96e
- docs/10-sistemas/ecologia/vegetacion/especificacion.md: 67f8cefff99c10b78611e560bb24a03659ddf020
- .claude/skills/design-review/SKILL.md: 39db36cb7a28ef2f2ba97db7f7cdae5c9bfd93ca
