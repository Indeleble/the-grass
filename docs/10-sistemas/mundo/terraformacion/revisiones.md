---
titulo: Revisiones — Terraformación
sistema: mundo/terraformacion
estado: borrador
fecha: 2026-11-23
relacionados:
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/pruebas.md
---

# Revisiones — Terraformación

Primera revisión de diseño: 2026-11-23 (abajo, después de los cambios sin revisión que la precedieron).

## Cambios sin revisión — 2026-11-22
Por las revisiones segunda y tercera de `interfaz/herramientas-de-trazado` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 8: huella (los taludes y muros que añade un encargo hacia el terreno libre quedan fuera del área; contra un camino con "respetar caminos", dentro y descontados de lo nivelado; la huella de un lote de terraza es la unión de las de sus encargos); una superficie nueva de tierra más empinada que `angulo_talud_max_grados` sin muro no es construible.
- Regla 10: la terraza como lote (sin solape entre sus encargos, muro antes que corte y relleno, se cancelan juntos).
- Regla 11: sin "respetar caminos", el encargo borra la parte del camino que pisa su huella; el margen del río se comprueba con la huella.
- F5 "ajustada", casos límite de solape y de encargo nulo, formas por herramienta; `pruebas.md`: CA-24 a CA-26.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/terraformacion/especificacion.md: ba89bc800e2b20c67f5e55612bcfc2c9c26d9b00
- docs/10-sistemas/mundo/terraformacion/pruebas.md: 087a38c86d625142c2c7a0dafe6e6a226a3cb2f5

## Revisión — 2026-11-23 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: world-builder, systems-designer, economy-designer, ux-designer, technical-artist, qa-tester; síntesis: creative-director
Bloqueos: 11 · Recomendaciones: 14 · Veredicto anterior resuelto: primera
Resumen: el diseño sirve a los pilares 1, 2 y 3, pero F4 solo valía en llano, el sustrato del talud y la estratigrafía rompían la huella y la conservación por sustrato, el tramo atómico podía bloquearse con la tierra y los estados no casaban con la herramienta. Se revisó en la misma sesión con las decisiones D1–D12 del usuario (todas las recomendadas). La versión revisada necesita una revisión independiente.
Hallazgos:
- [BLOQUEO] F4: solo valía en llano; en ladera el talud puede no aterrizar (huella infinita); roca 90° sin caso especial. → F4 con la pendiente del terreno y "no aterriza = no construible sin muro".
- [BLOQUEO] Regla 8: sustrato del talud indefinido en cortes de varios estratos y en rellenos. → D1: perfil por estrato en el corte; en el relleno, el menor ángulo de tierra de `data/`.
- [BLOQUEO] Reglas 5-6: "capa + fondo" y "sustrato mayoritario" re-etiquetaban tierra. → D9: columna de estratos con suelo; capa fértil desde `espesor_capa_m`.
- [BLOQUEO] Regla 3: tramo mixto autobloqueado y orden de obras. → D2: orden mínimo (plantas, muro, corte antes que relleno, conexión con el agua al final: D8) y entrega directa.
- [BLOQUEO] Estados: encargo desalineado con la herramienta, lote sin estado, tramo sin Cancelado ni agua desde Pendiente, terreno intermedio contra la regla 8. → Estados nuevos (Cerrando), regla 8 al terminar, talud de cierre al cancelar (D3).
- [BLOQUEO] Regla 11: contradecía la regla 22 de herramientas (obra a los dos lados del camino). → Alineada; opción activada por defecto; material del camino borrado al acopio.
- [BLOQUEO] Principio transversal: obra parada solo visible en la ficha. → D5: regla 15, marca en el mundo y aviso.
- [BLOQUEO] pruebas.md: criterios no ejecutables en validación, CA-14 contradictorio, CA-13 de hidrología, CA-09 sin sistema, "exacto" con float. → Reescrito (CA-01 a CA-38, doble de obras, tolerancias, datos, soak).
- [BLOQUEO] Muros y roca vertical no caben en altura por celda. → Entidades (D4); representación → ADR.
- [BLOQUEO] F5: muro > máximo indeterminado; F3 y F5 sin indexar por material. → Muro máximo + talud encima.
- [BLOQUEO] Preguntas abiertas mal anotadas. → Cerradas con las decisiones.
- [RECOMENDADO] "Inundado" → "Bajo agua", umbral de hidrología e histéresis; rellenar bajo agua permitido (D7). Aplicado.
- [RECOMENDADO] Acopios: capacidad, colocación, más cercano con desempate, piedra (D11, D12). Aplicado.
- [RECOMENDADO] Plantas en la huella y `horas_retirar_planta`; acarreo cobrado por transporte (D10); ejemplos de F1/F3 con taludes; desempates por identificador; tramo múltiplo de la celda. Aplicado.
- [RECOMENDADO] El talud sale más barato que el muro: aceptado como decisión de espacio (D6).
- [RECOMENDADO] Pendiente de otros documentos: `logistica/caminos` regla 12 (material recuperado al acopio); `interfaz/herramientas-de-trazado` regla 3 (causas "talud que no aterriza" y "acopio en la huella") y regla 26 ("inundado" → "bajo agua").
Decisiones del usuario (2026-11-23): D1 talud por estrato / relleno con el menor ángulo; D2 corte antes que relleno con entrega directa; D3 regla 8 al terminar y talud de cierre al cancelar; D4 pared de roca como entidad; D5 estados críticos con marca y aviso; D6 talud más barato aceptado; D7 rellenar bajo agua permitido; D8 conexión con el agua al final; D9 columna de estratos y capa fértil mínima; D10 acarreo en transporte; D11 piedra al acopio y roca sin fondo; D12 acopio con capacidad.
Huellas (git hash-object):
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada): 4f1f3b72e133acc779a6d514db93a1b90ab824d0
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada): 83599627a1d2ada634872da9b8f671df2cb1dedf
- docs/10-sistemas/mundo/terraformacion/especificacion.md (revisada por los especialistas): ba89bc800e2b20c67f5e55612bcfc2c9c26d9b00
- docs/10-sistemas/mundo/terraformacion/pruebas.md (revisada por los especialistas): 087a38c86d625142c2c7a0dafe6e6a226a3cb2f5
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 920dbf26542db7452fd9d1e1edd3c541a92e6882
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/10-sistemas/logistica/caminos/especificacion.md: bcba6df3774920914eba6b069823f64c54f508c9
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 04c79fe8cd4922f51d007250ecbcbae9c2e09ca8
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Cambios sin revisión — 2026-11-23
Por la segunda revisión de `logistica/caminos` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 11: lo que tenía un camino borrado se pierde en el MVP (antes: "al acopio").
- Regla 12: el talud de cierre nunca recorta un tramo de camino construido; si el lado alto es un camino, rellena el lado bajo.
- Interacción con otros sistemas y `pruebas.md` (CA-17d, CA-21) ajustados.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 65fa46045ea3cff3a5020da3e136c2309702b655
- docs/10-sistemas/mundo/terraformacion/pruebas.md: fafcfd920ec0cd9bdbf35e9aef2644d612482763
