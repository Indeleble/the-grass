# Revisiones — Capas de información

## Cambio admin (2026-12-03): guardado y choques del manifiesto
- Restos de ADR-0023 (aprobado el 2026-12-03): «por sitio» en la consulta de clima es la celda de microclima de 8 m (D1). Decisiones del usuario; `estado` sin cambios. Sin criterios nuevos (la consulta se prueba en herramientas de trazado, CA-96).

## Aprobación (2026-11-30)
El usuario aprueba la especificación y sus pruebas.

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones
Fuente: propuesta 2 de `panel-del-colono.md`, propuesta 2 de `extension.md` y propuesta 1 de `opciones-y-mods`. Modo admin; `estado` sin cambios.
- Regla 23: de «pendiente de redactar» a «ver `panel-del-colono.md`»; decisión 9 actualizada.
- «Sin panel global»: el resumen de la colonia lo muestra la cabecera de la lista (regla 23 del panel), no necesidades.
- Regla 6: la herramienta de edificios muestra los contornos de las zonas urbanas al abrirse, como la de zonas.
- Regla 11 y 📌: «sin especificación; P» sustituido por las reglas 10, 11 y 12 de `partida/opciones-y-mods`; propuesta 3 marcada [APLICADA]; referencias cruzadas.
- Pruebas: CA-59 actualizado; CA-63 y CA-64 nuevos; CA-37 apunta a opciones.
- Pendiente solo de la principal: índices (README, mapa de sistemas).

## Cambio admin (2026-12-01): propagación de ADR-0008 y ADR-0010
Regla 13: añadido el refresco de la lámina de agua a `capa_agua_refresco_hz` (provisional 2, solo con la capa del agua activa; ADR-0010 P5). Parámetro nuevo en la tabla y criterio CA-65. `estado` sin cambios.

## Cambio admin (2026-11-30): propagación de obras hidráulicas, riego y capas
Propuestas 1, 2, 4 y 5 de la especificación aplicadas en cámara y controles, herramientas de trazado, ciclo de luz y avisos (marcadas «[APLICADA]»). La cadencia `diaria` del Acuífero la declara hidrología. Pendientes: la 3 (`partida/opciones-y-mods`, sin especificación) y la 6 (índices, de la principal). Riego no añade capa; la nota sobre `alcance_humedad_lateral_m` quedó en herramientas de trazado, que es donde vive la herramienta de acequias. Sin cambio de `estado` (sin cambio de reglas).

## Revisión — 2026-11-30 — Verdict: APPROVED

Modo: lean · Tamaño: M · Especialistas: ninguno (revisión independiente de la sesión `rev-capas`; sin subagentes por ahorro de tokens)
Bloqueos: 0 · Recomendaciones: 4 · Veredicto anterior resuelto: primera
Resumen: la especificación está completa (todas las secciones obligatorias, 11 decisiones del usuario del 2026-11-30 integradas y sin preguntas abiertas) y respeta «solo estado actual». Se corrigió una incoherencia de cadencia (Estado y Humedad son diarios en hidrología, no de paso corto), la referencia al panel del colono y parámetros que faltaban. Quedan recomendaciones menores y propuestas a aprobados.

Completitud: 11/11 obligatorias (Resumen, Origen, Visión, Diseño, Fórmulas, Casos límite, Dependencias, Parámetros, Preguntas abiertas, Requisitos visuales/interfaz, Referencias cruzadas) + `pruebas.md` (62 criterios).
Dependencias: las 12 existen salvo `partida/opciones-y-mods` (sin especificación, declarada como débil y con comportamiento por defecto definido).

Correcciones aplicadas (sin decisión):
- [CORREGIDO] Regla 13: Agua/Estado y Humedad pasan a cadencia diaria («Datos de hoy») según `agua/hidrologia` (estados evaluados una vez al día con la foto del último paso); Profundidad y Flujo siguen «Ahora»; cada vista declara `cadencia` en `data/` (nuevo parámetro). CA-57 reescrito con el caso del cauce que se corta a media jornada.
- [CORREGIDO] Regla 23 y README: el panel del colono y la lista siguen en esta carpeta (decisión del usuario, 2026-11-30); pendiente de redactar, no pregunta.
- [CORREGIDO] Parámetros: añadido `duracion_fundido_capa_s` (usado en Requisitos visuales pero ausente) y corregido el «usado en» de `opacidad_capa`.
- [CORREGIDO] CA-62 nuevo: textos del cursor y leyenda sin tendencia, previsión ni recomendación.
- [CORREGIDO] Marcas `[PREGUNTA: aplicada…]` convertidas en «decisión del usuario, 2026-11-30»; «Preguntas abiertas» vacía.

Hallazgos que quedan:
- [RECOMENDADO] Reglas 5 y 11: acciones y accesibilidad dependen de `partida/opciones-y-mods` (alto contraste, patrón, reducir movimiento), sin especificación; hasta entonces rige el comportamiento por defecto. Escribirla pronto.
- [RECOMENDADO] Regla 19, Acuífero: su cadencia (diaria o de paso) la debe declarar hidrología; anotarlo en la próxima propagación de hidrología.
- [RECOMENDADO] Regla 8 y herramientas-de-trazado (regla 16, «consultar un sitio»): confirmar en la historia que el cuadro del cursor y la ficha no se pisan con el cursor de teclado.
- [RECOMENDADO] Regla 11/F3: `delta_color_min_cvd`, `celdas_min_px_capa` y `limites_clase` se fijan con captura; quedan como tareas del ux-designer en la historia.

Cruces: «solo estado actual» ✓ (reglas 2, 17, 18, 19 sin tendencias); dueño del dato ✓ (cada capa lee, no escribe); accesibilidad nunca solo color ✓ (patrón, luminosidad, texto al cursor); camara-y-controles ✓ (acciones por nombre, asignación en `data/`, regla 17 sin reasignación en el MVP); herramientas-de-trazado ✓ (vista previa encima, ficha separada); ciclo-de-luz ✓ (luminosidad propia; propuesta de mención en su regla 10); avisos ✓ (marcas de avisos independientes; `texto_min_px` compartido).

Propuestas a aprobados (para la sesión principal en modo admin; también en la sección «Propuestas» de la especificación):
1. `camara-y-controles`: añadir `capa_alternar_<capa>`, `capa_vista_siguiente`, `capa_vista_anterior`, `capa_ninguna` a su asignación por defecto.
2. `herramientas-de-trazado`: la «capa de pendiente o de agua mientras se traza» (líneas ~423 y ~513) queda resuelta como «las capas del catálogo, sin capa de pendiente».
3. `ciclo-de-luz`: regla 10, incluir relleno, leyenda y cuadro del cursor con luminosidad propia.
4. `avisos`: anotar que `texto_min_px` se comparte con capas.
5. `partida/opciones-y-mods`: especificar alto contraste, patrón y reducir movimiento.
6. Índices: README de este subsistema (sin «cuencas», con cultivos y caminos, panel del colono pendiente aquí) y `mapa-de-sistemas.md`.

Huellas (git hash-object, tras las correcciones):
- docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md: 54818040dca183029e45a41acec406ca3be00847
- docs/10-sistemas/interfaz/capas-de-informacion/pruebas.md: 1343d64e4c0f523cedba370ab099f54ce8f7cf1c
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 7bf1899fdbafb06dff0f079528f6f2ae7107c76e
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: d9cf98791d5dff53edfa9dc5739d109984753a63
- docs/10-sistemas/interfaz/avisos/especificacion.md: 73fde85a0303e6f3982bfab915638df88de60749
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: cb0aac49a4878ad43bf760da5fa6033e3cc4c1b0
- docs/10-sistemas/agua/hidrologia/especificacion.md: 90e32d718c886c2fb5a8dd54ba2f91f9429909d1
- docs/10-sistemas/mundo/clima/especificacion.md: f256e255d65938ade6a91d8568a3cf4f66024a1f
- docs/10-sistemas/logistica/caminos/especificacion.md: 74aee751039491ebac7486e97f812db43f2fa51d
- docs/10-sistemas/agricultura/cultivos/especificacion.md: 65873ed3ebede291ce19ddb2f5c8c2a1237dea65
- docs/00-vision/pilares.md: 63d7fb265adb3a3a60249ef0ec4602b4b7f34861
- docs/00-vision/descripcion-del-juego.md: 5a783d8f8cc0fbc0bf3e9270f8987d4be5ebeba9
- .claude/skills/design-review/SKILL.md: 2309d98c9c53d4c085aa81026d1efbbf3315c78b
