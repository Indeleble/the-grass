---
titulo: Revisiones — Edificios
sistema: construccion/edificios
estado: borrador
fecha: 2026-11-29
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Edificios

## Cambio admin (2026-11-30): costes, lados y superficie del aserradero
`estado: aprobado` se mantiene. Parámetros (edificios de proceso): `superficie_min_m2` 24, `lado_min_m` 4, `lado_max_m` 12, coeficientes de obra y de demolición iguales a los de `edificio_de_trabajadores`; ejemplo 4 × 6 m: 114 h, 4 m³ de piedra, 12 de tierra, 1,36 de madera, 209 pasos con k = 6,0875. Cierra la pregunta del cambio anterior. `[PREGUNTA: aplicada la recomendada — mismos coeficientes que la caseta y mínimo 24 m²; valores provisionales hasta el soak]`. Prueba: CA-118. Pendiente de la principal: la fila de `aserradero` en `data/tipos_de_edificio` cuando exista.

## Cambio admin (2026-11-30): propagación de procesos y subproductos
Fuente: `produccion/procesos-y-subproductos`, propuesta 4. `estado: aprobado` se mantiene. Catálogo del MVP (regla 1) y Parámetros: tipo `aserradero`, función `proceso`, `puestos_proceso` = 2. Costes, lados y superficie mínima, sin fijar. `[PREGUNTA: aplicada la recomendada — sin columna en la tabla de tipos hasta que el usuario fije costes, lados y superficie del aserradero]`. Prueba: CA-117.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Las horas por unidad siguen en cifras reales; el factor k = `factor_calendario` entra en el avance de obras (F2). Ejemplo de F4 y CA-27 recalculados: 22 h de referencia por colono = 3,61 h en sitio = 219 pasos (60, 119 y 40) en lugar de 1.320. Jornada y producción de los edificios de proceso: sus flujos × k los fija `produccion/procesos-y-subproductos` (fuera de mis rutas; nota para la principal). `estado` sin cambios.

## Aprobación (2026-11-29)
Aprobada por el usuario tras la segunda revisión (APPROVED).

## Revisión — 2026-11-29 — Verdict: APPROVED
Modo: lean, sin especialistas (sesión en paralelo `rev2-edificios`, sin usuario delante) · Tamaño: L · Veredicto anterior: NEEDS REVISION (resuelto)
Bloqueos: 0 · Recomendaciones: 0 · Menores: 3 arreglados, 2 abiertos
Resumen: Los tres bloqueos de la revisión anterior están resueltos con las decisiones E20–E23 del usuario y son coherentes con necesidades (regla 5b), trabajo (regla 35; J1–J3) y obras (reglas 7 y 12): jornada por edificio (regla 8, CA-113 a CA-115), huella más anillo (regla 6, caso 15), puerta (regla 9, E22) y despeje celda a celda (regla 6, E23). Se comprobó el registro de decisiones `2026-11-29-revisiones-y-prototipos.md`. La celda de 1 m sigue sin decidir (ADR) y no bloquea. Se propone al usuario aprobarla.

Arreglados en la revisión (errores de una sola lectura):
- Preguntas abiertas: la cabecera decía que las 20 a 23 seguían abiertas; están decididas.
- Regla 8, jornada: hablaba de «inicio y duración» y de un horario «de `data/`», mientras necesidades guarda inicio y fin (`jornada_defecto_inicio/fin`) y la duración en horas de trabajo; ahora remite a necesidades como dueña y no la duplica.
- Regla 10: decía «la misma mecánica que un muro» sin indicar que difiere en infiltración y humedad lateral (hidrología, regla 9); añadido.
- pruebas.md: la cabecera decía defecto 09:00–18:00; es 09:00–18:30; corregido.

Menores abiertos:
- Regla 8, cambio de jornada: rige desde el día siguiente, mientras J3 solo fija el orden del cambio de puesto a las 00:00 [PREGUNTA: aplicada la recomendada (el cambio de jornada de un edificio rige desde el día siguiente)]. Ya marcada en la regla 8 y en CA-114.
- Pendientes de la revisión anterior sin decisión de diseño: umbrales de CA-73 y CA-91, medidas de CA-52 y CA-49, CA-58 redundante con CA-57, criterios que prueban a otros sistemas y el aviso de `fraccion_trabajo_demoler` = 0. Van a la fase de historias (qa-plan).

Huellas (git hash-object):
- docs/10-sistemas/construccion/edificios/especificacion.md: 70660c38a611f86be5e47d174473221b8ac248ee
- docs/10-sistemas/construccion/edificios/pruebas.md: 4bab80c46253187ea7a97c8511ad723da6b63188

## Revisión — 2026-11-28 — Verdict: NEEDS REVISION
Modo: full ligero (sesión en paralelo `rev-edificios`, sin usuario delante) · Tamaño: L · Especialistas: systems-designer, qa-tester
Bloqueos: 3 (más 1 arreglado en la revisión) · Recomendaciones: 9 · Veredicto anterior resuelto: primera
Resumen: La aritmética de F1–F7 y de los criterios cuadra. Falta incorporar la jornada configurable por edificio (decisión O12), que necesidades, trabajo y ocio ya ponen a cargo de edificios. Quedan también dos huecos del agua y de la puerta que piden decisión. Los errores de una sola lectura se arreglaron en la propia revisión: F7 marcaba Anegado en laderas secas, el adobe creaba tierra de la nada, había referencias desfasadas a obras y zonas, y en pruebas.md faltaban criterios. Las cuatro decisiones quedan en las preguntas 20 a 23 de la especificación. No se reabre ninguna decisión del usuario.

Hallazgos:
- [BLOQUEO, arreglado] F7 [systems-designer]: `cota_agua(c)` vale la cota del terreno si no hay agua. Por eso, en ladera, las celdas del anillo cuesta arriba sumaban terreno. Un edificio con 2 m de desnivel quedaba Anegado para siempre estando seco. Arreglado: `max(0, cota_agua − max(cota_suelo, cota_terreno))` y CA-108.
- [BLOQUEO] Regla 8 y regla 15, jornada por edificio [systems-designer, qa-tester]: necesidades (regla 5b), trabajo (regla 35) y ocio (regla 25) dan a edificios la configuración de la jornada. Aquí no hay ni estado, ni comando, ni ficha, ni guardado. → Pregunta 20.
- [BLOQUEO] Regla 6 y caso 15, obras con el edificio rodeado de agua [systems-designer]: con cimientos la huella está elevada y su lámina es 0, así que el tejado y la demolición avanzan con el edificio Anegado. → Pregunta 21.
- [BLOQUEO] Regla 9, puerta [qa-tester]: no dice qué celda del lado es la puerta ni qué pasa si su exterior está ocupada; CA-43 y CA-44 la suponen. → Pregunta 22.
- [RECOMENDADO] Regla 6, montón bajo agua [qa-tester]: la viñeta «Montones» y la viñeta «Agua» se contradicen sobre qué espera. → Pregunta 23.
- [RECOMENDADO, arreglado] F6 [systems-designer]: «el adobe se deshace en tierra suelta reutilizable» creaba tierra sin entrada declarada (recursos, regla 6). Frase quitada; la decisión 14 se mantiene.
- [RECOMENDADO, arreglado] Dependencias, Interacción y Propuestas [revisión, systems-designer]: obras figuraba como borrador y está aprobada. El modelo de trabajo figuraba como «pendiente de propagar» y ya está en zonas (reglas 6, 8, 14 y F1). La excepción del comedor figuraba como «propuesta».
- [RECOMENDADO, arreglado] Propuestas [systems-designer]: zonas, regla 7 cuenta el elemento ancla con «terminado» y necesidades, regla 16 publica las viviendas «terminadas»; con la decisión 15 debe ser «funcional» (CA-76). Añadido a sus propuestas.
- [RECOMENDADO, arreglado] Reglas 14 y 15 [qa-tester]: «orientar» aparecía como comando suelto, pero la decisión 9 (b) solo permite elegir el lado al colocar. Ahora va dentro del comando de colocar.
- [RECOMENDADO, arreglado] Regla 2 y regla 12 [systems-designer, qa-tester]: el aviso por `histeresis_anegado_m` = 0 pasa a la lista de validación; la demolición cita la subida del aforo del campamento (zonas, regla 16); `f_edificio` de trabajo vale 1 en el MVP.
- [RECOMENDADO, arreglado] pruebas.md [qa-tester]:
  - Cabecera: decía que las preguntas 18 y 19 estaban abiertas, el rango era «CA-92 a CA-103» y las etiquetas eran Q9/Q15; corregido.
  - Orden de los criterios corregido.
  - CA-05 no se podía montar y CA-07 contradecía a CA-05: reescritos.
  - CA-78 ofrecía demoler en un edificio Proyectado: corregido.
  - Completados: CA-06 (tres rechazos), CA-03, CA-47 y CA-48 (fronteras), CA-26 (3 × 3 de vivienda, demolición), CA-40 (ejemplo), CA-17, CA-30, CA-51 y CA-57 (medibles), CA-100, CA-14 y CA-65.
  - Nuevos: CA-106 a CA-112, para el anillo con obstáculo, el anillo vacío, la ladera seca y los casos 14, 4b, 8e y regla 4.
- [RECOMENDADO] Celda de 1 m [systems-designer, qa-tester]: queda señalada, sin decidir, en Preguntas abiertas y en la cabecera de pruebas.md. La vivienda de 3 × 3 y 9 m², el 3 × 3 de F2 y F5, las fronteras de 15,9 y 11,9 m², el ancho del anillo de F7 y la cota por celda de F3 dependen del ADR de la celda. Cuando exista, la validación debería rechazar lados que no se alcancen con celdas enteras.
- [RECOMENDADO] Regla 10 [revisión]: dice «la misma mecánica que un muro de terraformación», pero en hidrología (regla 15) los muros no infiltran ni dejan pasar humedad lateral, y edificios dice que la infiltración no cambia. Ya va como propuesta (3) a hidrología; conviene que la regla diga explícitamente que en eso difiere del muro.
- [RECOMENDADO] pruebas.md, para las historias [qa-tester]:
  - CA-73 y CA-91 necesitan un número de edificios (p. ej. 300) y un umbral de deriva (p. ej. coste del día 100 ≤ 1,1 × el del día 10).
  - CA-52 necesita medidas: flujo 0 por la huella y lámina interior 0.
  - CA-49 necesita un GIVEN bien formado y el rechazo de `histeresis_anegado_m` mayor que el umbral.
  - CA-58 es redundante con CA-57.
  - Varios criterios prueban a otros sistemas (zonas: CA-67, 76, 92, 95, 97, 102; trabajo: CA-45, 104; necesidades: CA-41, 50, 101; obras: CA-28, 31; hidrología: la parte de volumen de CA-52, 85, 86, 88 y 91): reducirlos a lo que edificios publica o moverlos.
- [MENOR] Parámetros [systems-designer]: `fraccion_trabajo_demoler` = 0 está dentro de la validación y daría una demolición de 0 h; añadir un aviso. Regla 5.1: citar el traslado de lo que dejan las plantas, que nace en tránsito (almacenamiento, regla 13).

Huellas (git hash-object):
- docs/10-sistemas/construccion/edificios/especificacion.md: 64609a0fc69abd3f0b02dc5277a0afb5620039fc (tras los arreglos; antes 0f5b226b80904c69396908f9b7828b225a7c1a96)
- docs/10-sistemas/construccion/edificios/pruebas.md: 82b9a874d787a7c26d14bfc4fdcdcf156c5106fb (tras los arreglos; antes 21c0b39a9fad2ec80df138e4b49a0e418688514c)
- docs/10-sistemas/produccion/zonas/especificacion.md: a2c3651f7872f74ca5f416f969569bc353374b06
- docs/10-sistemas/construccion/obras/especificacion.md: 460d9e5f24c7ce2480f5e81bef0ddca3962494e3
- docs/10-sistemas/agua/hidrologia/especificacion.md: 167b52d9926c8a57546b722ed32c95345713b96e
- docs/10-sistemas/colonos/necesidades/especificacion.md: d65bbd0cb65884617d43061c2f4f9576e14dc42a
- docs/10-sistemas/colonos/trabajo/especificacion.md: 4851b89f76bbe4fdc93719e57910f215a68fe864
- docs/10-sistemas/colonos/ocio/especificacion.md: dc833fd6bea039fafa3d7ab2fea88bada6ef5a57
- docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md: d3d0deab3c920afa27c12c9b54aa4f491e684477
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 5e92c0f9ac3a145ed272a303ee888bbb74cf5309
- docs/10-sistemas/logistica/almacenamiento/especificacion.md: 53bfa28dec6b57999576961d5374e7ebeeab5160
- docs/10-sistemas/logistica/caminos/especificacion.md: 5203d23a6c090f46b975cce7eb457535647946d9
- docs/00-vision/pilares.md: 63d7fb265adb3a3a60249ef0ec4602b4b7f34861
- docs/00-vision/descripcion-del-juego.md: 8f4f9faeebf6072be14a9f89ae3b1ea5ba06faad
- .claude/skills/design-review/SKILL.md: 39db36cb7a28ef2f2ba97db7f7cdae5c9bfd93ca
