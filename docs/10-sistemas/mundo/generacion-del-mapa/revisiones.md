---
titulo: Revisiones — Generación del mapa
sistema: mundo/generacion-del-mapa
estado: borrador
fecha: 2026-11-23
relacionados:
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md
---

# Revisiones — Generación del mapa

## Revisión — 2026-11-23 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: world-builder, systems-designer, technical-artist, qa-tester, economy-designer (recursos iniciales); síntesis: creative-director
Bloqueos: 14 · Recomendaciones: ~40 · Veredicto anterior resuelto: primera
Resumen: la estructura es sana y ningún pilar se rompe. Fallaban la coherencia del remate con "nunca falla", la geometría (los valores por defecto incumplían su propia validación), las pendientes frente al talud de terraformación, lo que piden las especificaciones dependientes (estratos, mapa estático del agua, entrada y salida, ramblas, cruce), la charca, los afloramientos, la madera de arranque, el contrato con la vista y casi todos los criterios. Se revisó en la misma sesión con las decisiones D1–D8 del usuario (todas las recomendadas). La versión revisada necesita una revisión independiente.
Hallazgos:
- [BLOQUEO] Reglas 4 y 9: el remate contradecía "el ruido no toca las piezas", sin orden, podía romper otra garantía e iba después de sustrato y vegetación. → D1: regla 5, antes de estratos y vegetación; fundido, drenaje y pendientes en orden fijo; nunca toca piezas; registro de correcciones; estados "Estratos y vegetación" y "Cancelado".
- [BLOQUEO] Regla 7, F3 y parámetros: los valores por defecto incumplían la validación (≈ 760 m frente a 600); faltaban ancho de terraza y altura de la llanura; F3 con altura media; caso límite y CA-23 distintos. → D2: llanura por lado (250 m); `ancho_terraza_m`, `altura_llanura_sobre_cauce_m`; terrazas sobre el cauce local; F3 con el punto más bajo; F4 con V1–V17.
- [BLOQUEO] Pendientes sin acotar frente al talud de terraformación y sin drenaje. → D3: `pendiente_natural_max_grados` = 20 (< 25° y ≤ 30°), escarpe 12–20°, `pendiente_drenaje_min_grados`, tierra más empinada → roca.
- [BLOQUEO] F2 sin cota (sinuosidad) ni cota de entrada; `distancia_cauce_centro_max_m` = 0 insatisfacible. → `sinuosidad_max`, tallado desde la salida, V4, ≤ en lugar de "a menos de"; F2 también en ramblas.
- [BLOQUEO] Estratos: sin `espesor_capa_m`, roca con suelo, marca de suelo sin asignar, cita a "regla 5". → Regla 6 con `espesor_capa_m` vertical y paralelo a la ladera, roca sin suelo y estrato único, prioridad entre formas, cita a la regla 6.
- [BLOQUEO] Salida hacia hidrología: sin mapa estático del agua ni entrada y salida; borde aguas abajo; charca "abandonada conectada" sin agua garantizada. → D7: regla 7; charca tallada `profundidad_charca_m` bajo el cauce; salida solo por las celdas del cauce.
- [BLOQUEO] Ramblas y accesos: sin ancho máximo, descenso ni holgura; garantía de cruce y orillas sin dueño; rellano que podía ser isla. → `ancho_rambla_max_m`, `pendiente_rambla_min`, `distancia_rambla_rellano_min_m`, orillas llanas del cauce y tramo de cruce por rambla, V7, V11, V12.
- [BLOQUEO] Afloramientos sin definición, volumen ni densidad; regla 3 frente a regla 6. → D4: finitos (volumen por encima del terreno), `afloramientos_por_km2`, el de inicio en la ladera más cercana con volumen mínimo, V10, V17.
- [BLOQUEO] Madera de arranque sin cantidad. → D6: `madera_arranque_min_m3`, `plantas_arranque_max`, `densidad_arranque_max_por_ha`, V15, V16; madera por planta en la lista de especies.
- [BLOQUEO] Contrato de datos con la vista y forma del valle no expuesta. → Tabla "Datos que expone la generación".
- [BLOQUEO] Hilo de 3 m sub-píxel desde lejos; lectura por color. → D5: `distancia_lectura_hilo_m` = 800; tabla sustrato → señal sin color.
- [BLOQUEO] pruebas.md: CA-05, 11, 12, 14, 19, 20, 21, 22 y 23 no comprobables; sin criterios de estados, regla 6, mapa del agua, entrada y salida, parámetros. → Reescrito: CA-01 a CA-26 con subcriterios, tomas fijas, una prueba por restricción, barrido en soak y 60 s en benchmark.
- [BLOQUEO] Vegetación: humedad circular, mancha lejos del cauce, puede salir 0, densidad contra D10. → Zona de arranque = inicio y charca; objetivo de madera; topes; sin humedad en la dependencia.
- [BLOQUEO] Texto desfasado (referencias cruzadas, dependencias). → Al día.
- [RECOMENDADO] Aplicado: empate por clave entera; registro y gancho del remate; F1 en [0, 90); semilla que distingue mayúsculas; hipótesis de infiltración del cauce al spike; agua fuera del hash; cancelación.
- [RECOMENDADO] Sin aplicar: unidad de la madera y grava y arcilla como recursos (`produccion/recursos-y-materiales`); medir con SimCli el acarreo del primer muro de piedra para fijar `distancia_afloramiento_inicio_max_m`; métrica de salud del inicio.
- [RECOMENDADO] Pendiente de otros documentos: terraformación (el fondo de roca sin límite da piedra ilimitada por excavación, frente a D4); hidrología (regla 11 alineada; comprobar su F6 con la charca y la salida nuevas).
Decisiones del usuario (2026-11-23): D1 remate explícito y acotado; D2 llanura por lado y valores por defecto ajustados; D3 pendiente natural por debajo del talud de tierra; D4 afloramientos finitos; D5 hilo legible hasta 800 m; D6 objetivo de madera de arranque; D7 charca tallada bajo el cauce y salida por las celdas del cauce; D8 agua como esté si no se estabiliza.
Huellas (git hash-object):
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (revisada por los especialistas): 920dbf26542db7452fd9d1e1edd3c541a92e6882
- docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md (revisada por los especialistas): 46c1dd361bae62f3e5ac3cf2ff2b4a83c43e8f28
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (revisada): f023d46b9dd90e2daf974d5d2aa1a94ba7e0ddfb
- docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md (revisada): 559c7db89510169475cc080dbe748557ecb6e185
- docs/10-sistemas/agua/hidrologia/especificacion.md (leída: 82b36bd1…; tras alinear): bd3be21b661c3985dd6763723d5d6e59e8f28d55
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída: ae583059…; tras alinear): 141a92158f084939ee00999bbd385d67921e1911
- docs/10-sistemas/logistica/caminos/especificacion.md (leída: 5200e610…; tras alinear): ee06c3d4394cac165ac92b4b5c2f40e20d82606a
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4e15a76fa99cd67f6c8429caf125e600218bed33
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Cambios sin revisión — 2026-11-23 (tras la primera revisión de hidrología)
Por la primera revisión de `agua/hidrologia` (ver su `revisiones.md`), con aprobación del usuario:
- Citas a hidrología con su numeración nueva: salida (regla 13), crecida ordinaria y nivel de crecida (regla 14, F6), asentamiento (regla 16); se añade el pico de crecida (regla 3) en Referencias cruzadas.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 4fc3ad8e118d2774f7c714fa1d2349896b2e1b37
- docs/10-sistemas/agua/hidrologia/especificacion.md: c0e2890d7e66eb83458f1266bef79cd3939787d1

## Cambios sin revisión — 2026-11-23 (tras la cuarta revisión de terraformación)
Por la cuarta revisión de `mundo/terraformacion` (ver su `revisiones.md`, decisiones T-D1 y T-D3 del usuario), con aprobación del usuario:
- Regla 2: el tramo recto junto a los bordes usa un parámetro propio, `tramo_recto_borde_rio_m` (50), en lugar de `margen_borde_rio_m`, que desaparece; las orillas llanas se garantizan en todo el cauce.
- Regla 7: el cauce del río es orografía que el jugador puede cortar o rellenar; sin orilla fija.
- Interacción, Dependencias, Parámetros y Referencias cruzadas: sin `margen_borde_rio_m`; terraformación descuenta el volumen de los afloramientos que rebaja.
- pruebas.md: CA-03c y CA-12d sin el margen.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: e3c30ec6647003a27aa4f02ef9f1fe91a6ed55dc
- docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md: 84be25facbe1fdb357769ac09c5d1af336cd00f5
- docs/10-sistemas/mundo/terraformacion/especificacion.md: f5d7ccd528b87aa4f75893b4f9a23d3416fdc7b4
