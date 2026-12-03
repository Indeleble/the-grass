---
titulo: Revisiones — Opciones y mods
sistema: partida/opciones-y-mods
estado: borrador
fecha: 2026-11-30
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Opciones y mods

## Cambio admin (2026-12-03): ADR-0020 y ADR-0021
Fuente: `docs/40-decisiones/adr-0021-modapi-y-mods.md` («Propagaciones», «Decisión del usuario»). De ADR-0020 nada afecta a este subsistema. Modo admin; `estado` sin cambios.
- Regla 21: «tiempo excedido» pasa a «presupuesto de operaciones excedido»; se descartan comandos y avisos de la llamada, sin suspensión; el tiempo es solo un dato en el gestor; «mod sin respuesta».
- Regla 20: caso «misma versión, contenido distinto» (huella): avisa y deja entrar. Regla 19: huella de ADR-0021 D9.
- Regla 16: un `.pck` actualizado vale al reiniciar. Regla 18: scripts y librerías nativas en un `.pck`, rechazados. Regla 22: aviso de reloj, azar o coma flotante en el detalle.
- Parámetros de D8 (10.000, 1.000.000, 2 ms, 10 s); requisitos de interfaz y pendiente de arquitectura ajustados.
- Pruebas: CA-38 y CA-39 ajustados; CA-61 a CA-67 nuevos.

## Cambio admin (2026-12-03): guardado y choques del manifiesto
- Propagación de `partida/guardado` (aprobada el 2026-12-03), propuestas 1 y 7. Decisiones del usuario; no cambia `estado`.
- Regla 26 nueva: opción «Guardado automático» en «Juego» (parámetro de guardado). Entra en la parte MVP.
- Regla 20: dos rechazos más («versión anterior que ya no se admite» y «no se puede leer este archivo»); con la presentación dañada, además de la cámara por defecto, se rehace la lista de avisos y el historial empieza vacío.
- `partida/guardado` deja de figurar «sin especificación» (regla 19, interacciones, dependencias).
- Pruebas: CA-57 cuenta seis casos; CA-58 a CA-60 nuevos; nota de dependencia actualizada.

## Cambio admin (2026-12-02): propagación de ADR-0012
Fuente: `docs/40-decisiones/adr-0012-guardado-y-carga.md` (D3, D6, D10–D14; «Propagaciones necesarias»). Modo admin; `estado` sin cambios.
- Regla 19: huella por mod (ID, versión, huella de contenido que fije ADR-0021), orden de carga y hash de `data/` del conjunto; formato en ADR-0012.
- Regla 20: cuatro casos de carga rechazada (versión más nueva, archivo dañado, ID ausente sin alias, valle no reconstruible) con mensaje llano y detalle plegado; excepción de las secciones fuera del hash; una versión menor distinta de un mod puede bloquear; aviso si cambia el hash de `data/` con los mismos mods.
- Interacción, requisitos de interfaz, referencias y pendiente de arquitectura: ajustados.
- Pruebas: CA-49 a CA-57; CA-38 y notas ajustados.

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones
Fuente: propuesta 8 de `panel-del-colono.md` (y `pantallas.md`, que ya cita la paleta). Modo admin; `estado` sin cambios.
- Regla 10: alto contraste también para el panel del colono, la lista de colonos y las pantallas de creación y de final.
- Regla 12: reducir movimiento también para las transiciones del panel del colono, el plegado de sus secciones y la lista; resalte de fila y enlace como contorno estático.
- Pruebas: CA-48.

## Aprobación (2026-11-30)
El usuario aprueba la especificación y sus pruebas (decisiones recomendadas aceptadas; aprobación tras la revisión lean APPROVED).

## Revisión — 2026-11-30 — Verdict: APPROVED
Modo lean, sin especialistas, sesión distinta de la que escribió. Decisiones: las 11 recomendadas aceptadas por el usuario el 2026-11-30 y cerradas en el texto; «Preguntas abiertas» vacía. Coherencia comprobada con capas de información (propuesta 3), tiempo, ciclo de luz, cámara y controles, avisos, clima y CLAUDE.md «Datos y mods» (ModApi con versión, mods envían comandos, guardado registra mods y versiones): sin bloqueos.
- Bloqueantes: ninguno.
- [CORREGIDO] Regla 21 usa un aviso informativo de «fallo de un mod» que no está entre los tipos aprobados de avisos: se añade la propuesta 6 a avisos.
- [CORREGIDO] La tabla de interacción decía que la pantalla de creación recibía mods; `pantallas.md` (D19) dice que no los ofrece. Aclarado en regla 16 y en la tabla, con enlace en vez de duplicar; propuesta 7 al borrador de pantallas.
- [CORREGIDO] F1 fijaba el versionado de ModApi aunque va a ADR: marcada como intención de diseño pendiente del ADR.
- [CORREGIDO] «AA (7:1)» era incorrecto (AA es 4,5:1; 7:1 es el umbral de alto contraste): spec y CA-27.
- [CORREGIDO] CA-17 («mismo fotograma») no era comprobable de forma robusta: «antes del fotograma siguiente».
- [CORREGIDO] Sin criterio para las reglas 1 y 22: añadidos CA-46 y CA-47.
- [PENDIENTE] (menor) Los valores de `contraste_*`, `factor_delta_cvd_alto` y volúmenes son provisionales hasta capturas del ux-designer y art-director; el texto exacto de los mensajes lo fija el ux-designer.
- [PENDIENTE] (menor) CA-03, CA-37 y CA-38 dependen de `partida/guardado` (sin especificación).
- [PENDIENTE] (menor) Frontera MVP / VS clara; la cabecera dice «Vertical slice (parte MVP)», aceptable. Propuestas 1–7 a la principal.

## 2026-11-30 — Primer borrador (sesión en paralelo `opciones-mods`, sin usuario)
- Especificación y pruebas en borrador; sin `/design-review`.
- 11 decisiones aplicadas como recomendadas, repetidas en «Preguntas abiertas» de la especificación.
- Propuestas a especificaciones aprobadas (las lleva la sesión principal): ver la sección de la especificación (capas de información propuesta 3, tiempo, ciclo de luz, cámara y controles, avisos y clima).
- Parte MVP: opciones que piden las aprobadas. El gestor de mods completo y el registro en el guardado quedan en Vertical slice.
