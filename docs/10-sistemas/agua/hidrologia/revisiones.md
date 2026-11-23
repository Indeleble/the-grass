---
titulo: Revisiones — Hidrología
sistema: agua/hidrologia
estado: borrador
fecha: 2026-11-23
relacionados:
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/agua/hidrologia/pruebas.md
---

# Revisiones — Hidrología

## Cambios sin revisión — 2026-11-23 (antes de la primera revisión)
Por la primera revisión de `mundo/generacion-del-mapa` (ver su `revisiones.md`, decisión D7), con aprobación del usuario:
- Regla 11: el agua sale del mapa solo por los puntos de salida del río (las celdas del borde aguas abajo que ocupa el cauce), no por todo el borde; generación drena el terreno hacia el cauce.
- Interacción, Dependencias y Referencias cruzadas: generación entrega la columna de estratos, el mapa estático del agua (con puntos de entrada y salida) y el punto de inicio.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/agua/hidrologia/especificacion.md: bd3be21b661c3985dd6763723d5d6e59e8f28d55
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: f023d46b9dd90e2daf974d5d2aa1a94ba7e0ddfb

## Revisión — 2026-11-23 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: world-builder, systems-designer, technical-artist, qa-tester, ai-programmer (desplazamiento y escala); síntesis: creative-director
Bloqueos: 10 · Recomendaciones: ~35 · Veredicto anterior resuelto: primera
Resumen: la estructura sirve y ningún pilar se rompe en el concepto, pero las fórmulas no garantizaban el bucle del pilar 1, la lluvia media nunca escurría, las crecidas no podían emerger ni calcularse, los estados no eran computables, los recortes creaban o borraban agua, el acuífero estaba mal dimensionado y faltaba el contrato con terraformación. Se revisó en la misma sesión con las decisiones H-D1–H-D8 del usuario (todas las recomendadas). Aviso: la regla 11 y tres tablas se habían alineado en esta misma sesión por la revisión de generación. La versión revisada necesita una revisión independiente.
Hallazgos:
- [BLOQUEO] F2/F3: la vegetación no subía la recarga; consumo de plantas sin tope; CA-10 por casualidad. → H-D1: I limitada por el hueco, percolación continua con `k_percolacion_mm_dia` y `humedad_campo_pct`, `f_transpiracion_max` (garantía del pilar 1), CA-10c y CA-23.
- [BLOQUEO] Lluvia media diaria menor que la infiltración: sin escorrentía, ramblas secas, sin barro. → H-D2: regla 4, tormentas por estación (`lluvia_mm_estacion`, `tormentas_por_estacion`, `variacion_tormenta`).
- [BLOQUEO] Crecidas sin hidrograma ni "lluvia máxima"; F6 incalculable; el pico no desbordaba. → H-D3: regla 3 (`factor_pico_crecida`, `dias_pico_crecida`); F6 con nivel de crecida por celda y `h_rellano_min`.
- [BLOQUEO] Estados: Inundado sin referencia, cortado sin definir, "supera" frente a "≥", parpadeo; nivel de crecida por cauce pedido por caminos. → H-D4: regla 14 (`margen_inundacion_m`, `histeresis_inundacion_m`); evaluación diaria con ≥; `longitud_corte_min_m` y punto de corte; nivel de crecida ordinaria expuesto.
- [BLOQUEO] Conservación: recortes en F3 y F5, extracciones sin límite, humedad lateral sin fuente, `agua_disponible` mezclaba stock y flujo, CA-01/CA-02 erróneos. → F0 (orden del día), F3 y F5 sin recortes, F4 (suelo o agua libre), F7 humedad lateral conservativa (H-D7), CA-02 diario y por compartimento.
- [BLOQUEO] Cauce de grava y acuífero: percolación no separada, acuífero mal dimensionado, ejemplo de F5 erróneo, zonas sin tamaño. → H-D5: tramos de `longitud_zona_acuifero_m`, descarga en cauce y charca del tramo; H-D8: el cauce pierde por su lecho y puede cortarse; `nivel_acuifero_inicial_frac` 0,3; calibración en CA-23c.
- [BLOQUEO] Contrato con terraformación: sustrato de una columna cambiante, varios cambios por paso, escalones, muros, pasarelas, agua desplazada. → Regla 7 (capa activa) y regla 15 (H-D6 y el resto).
- [BLOQUEO] Unidades y tiempo: 99 mm en un año de 120 días; m³/s frente a día. → Regla 17 (86.400 s), `dias_por_estacion` 90 provisional, conversiones, lista de validaciones.
- [BLOQUEO] pruebas.md: criterios mezclados, CA-17 tautológico, CA-19 contra la regla 15, sin convenciones. → Reescrito: convenciones, CA-01 a CA-27 con subcriterios, tomas fijas.
- [BLOQUEO] Requisitos visuales cualitativos; agua frente a obras. → Tabla estado → señal sin color, borde fundido, días sin lámina (franja de barro), muros, escalones y pasarelas.
- [RECOMENDADO] Aplicado: año 1 normal con sorteo consumido; flujo de números aleatorios propio; desempate de labios; salida libre; humedad inicial del suelo y calendario detenido en el asentamiento; umbral mínimo absoluto; nombres con unidad; cita a caminos regla 10.
- [RECOMENDADO] A "Pendiente de arquitectura": orden de fases del tick e instantánea; publicación para caminos (bandas con histéresis, lista de cambios) y para la vista (versión por trozo, interpolación); suma de extracciones en orden estable; LOD y coste; hipótesis de capacidad del cauce y de pérdida por el lecho.
- [RECOMENDADO] Sin aplicar: velocidad del flujo para caminos; emisores de sonido por tramo; umbral de dibujo separado del de estado; "a punto de secarse" (interfaz).
Decisiones del usuario (2026-11-23): H-D1 infiltración limitada por el hueco, percolación continua y tope al consumo; H-D2 lluvia en tormentas; H-D3 pico de crecida; H-D4 Inundado por margen sobre la orilla; H-D5 acuífero por tramos de unos 500 m; H-D6 agua desplazada que sube la lámina conectada; H-D7 humedad lateral conservativa; H-D8 el cauce puede cortarse por su propia pérdida.
Huellas (git hash-object):
- docs/10-sistemas/agua/hidrologia/especificacion.md (revisada por los especialistas): bd3be21b661c3985dd6763723d5d6e59e8f28d55
- docs/10-sistemas/agua/hidrologia/pruebas.md (revisada por los especialistas): 2bcfce412015ba3512ca5137262256fd38bcefc9
- docs/10-sistemas/agua/hidrologia/especificacion.md (revisada): c0e2890d7e66eb83458f1266bef79cd3939787d1
- docs/10-sistemas/agua/hidrologia/pruebas.md (revisada): 6ca94e115ee69077f87cae934b795999487197b4
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (leída: f023d46b…; tras alinear): 4fc3ad8e118d2774f7c714fa1d2349896b2e1b37
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída: 141a9215…; tras alinear): 73301069b0d061269f038de6d75eb12cad41d9cc
- docs/10-sistemas/logistica/caminos/especificacion.md (leída: ee06c3d4…; tras alinear): f46191d44fbdca145d64c87395cd1895257b4cb1
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445
