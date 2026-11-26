---
titulo: Revisiones — Recursos y materiales
sistema: produccion/recursos-y-materiales
estado: borrador
fecha: 2026-11-26
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Recursos y materiales

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: economy-designer, systems-designer, world-builder, qa-tester; síntesis de creative-director
Bloqueos: 10 · Recomendaciones: 17 · Veredicto anterior resuelto: primera
Resumen: el modelo central (catálogo, conservación, existencias, montones) se sostiene. La conservación tenía huecos frente a terraformación y caminos aprobadas (material recuperado, tierra comprometida, reservas que viajan, pasarela borrada en obra), la Fantasía prometía un sumidero de leña que el MVP no tenía y la regla 10 chocaba con las xerófilas de generación. Revisada en la misma sesión con las decisiones del usuario; la versión revisada necesita otra revisión.

Hallazgos:
- [BLOQUEO] Fantasía y Casos límite: en el MVP nadie quema leña (necesidades solo comida, cocina en vertical slice). → Calor mínimo en `colonos/necesidades` (usuario); propuesta para el mapa.
- [BLOQUEO] Regla 6: falta la entrada «recuperado» (muro demolido o sin lados, terraformación reglas 9 y 12). → Entrada (d).
- [BLOQUEO] F3 y Estados: la tierra comprometida no cabía. → C separado de R; estado Comprometida.
- [BLOQUEO] Regla 8: reservas que viajan al vaciar un acopio daban E_libre < 0. → Viajan en T con su reserva.
- [BLOQUEO] Regla 9 y Estados: lo producido lejos aparecía libre en un almacén sin transporte. → Nace en su sitio.
- [BLOQUEO] Estados: faltaban transiciones (corte a relleno, modo de validación, cancelación vía tránsito, destrucción, deterioro). → Tabla completada.
- [BLOQUEO] Casos límite: pasarela borrada en obra rompía F4 (caminos l.198). → Vuelve como recuperada (usuario); propuesta para caminos.
- [BLOQUEO] Regla 10 contra generación l.128 (xerófilas sin madera). → Cualquier cantidad puede ser 0; residuo vegetal, quinto recurso (usuario).
- [BLOQUEO] Casos límite: un montón con agua en una huella paraba un relleno bajo agua. → Tramo Bajo agua; las plantas retiradas dejan su producto fuera de la huella (usuario).
- [BLOQUEO] pruebas.md: CA-11, 18, 20, 21, 23, 24, 06/F1 y 09 no comprobables tal como estaban. → Reescritos; separados propios, integración y captura.
- [RECOMENDADO] Aplicados: celda libre definida; reservar sobre lo reservable; F4 por variante y cuándo se comprueba; montones en el panel; sustratos de la tierra derivados del catálogo; el montón no cambia el agua; MultiMesh fuera (→ ADR); hidrología en dependencias; «cinco menos la roca»; F1 guarda Σq·a; masa 1 para kg; tipo de origen en cada entrada; escenario solo antes del paso 0; deterioro como salida y entrada con destino obligatorio; retirar = talar en rendimiento; escalones del montón en `data/`.
- [RECOMENDADO] No aplicados (pendientes): factor de apilado de la leña y la madera para la capacidad de almacenes y el tamaño de las pilas (economy R3); la masa de salida de una conversión no supera la de entrada (systems R2, a decidir en procesos); tabla de fuentes y sumideros del MVP y si la vegetación rebrota en el MVP (economy R6).

Huellas (git hash-object, de lo leído para la revisión, antes de revisar):
- docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md: fb72dcb47938449e276592f62f74e97748d2351f
- docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md: 0194cb5db7bf32d45ad9fa41581fb061c53b21bc
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 7a3bc118a87b7d7dd441a3033a07a4b37ff6dbb5
- docs/10-sistemas/logistica/caminos/especificacion.md: bfea309166d056de3f9ac8615269743588b88bb4
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 84dc1536e01c93fd22e20ec650256147c35e4299
- docs/10-sistemas/agua/hidrologia/especificacion.md: be90f242adeb94baa1f7ed68ba9e7aea0ab3d0a4
- docs/10-sistemas/mapa-de-sistemas.md: 18d41b4fcc483b49311542cce708f449da73be33
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29
