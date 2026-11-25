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

## Revisión — 2026-11-25 — Verdict: NEEDS REVISION
Modo: full · Tamaño: L · Especialistas: world-builder, systems-designer, qa-tester, technical-artist, economy-designer; síntesis: creative-director
Bloqueos: 13 · Recomendaciones: 9 · Veredicto anterior resuelto: no (la revisión del 2026-11-23 se aplicó a una versión anterior; esta es revisión completa)
Resumen: la idea sirve a la fantasía y ningún pilar se rompe, pero "nunca falla por construcción" no se sostiene donde las piezas tocan el relieve: terrazas planas frente al drenaje, rellano como cubeta, fundido dentro de piezas, remate sin salidas definidas, cotas negativas, sección de cauce imposible y madera de arranque sin garantía. pruebas.md tiene unos 20 criterios no comprobables y F4 se contradice con V6 y V8.
Decisiones del usuario (2026-11-25): P1 inicio en la orilla exterior de una curva del río (queda "junto al cauce" de la descripción); P2 la ribera la coloca el generador; P3 las terrazas nacen con caída hacia el cauce.
Hallazgos:
- [BLOQUEO] §5 y Fantasía, regla 3: "junto al cauce" frente a la primera terraza a ~400 m. → P1 resuelta: inicio en la curva.
- [BLOQUEO] §1, §5, regla 8: orillas peladas, sin vegetación de ribera. → P2 resuelta: franja de ribera escasa a cargo del generador; viabilidad contra agua permanente.
- [BLOQUEO] Regla 3, regla 5.2, V8, CA-05c: terraza plana frente al drenaje mínimo; con 1° invierte escarpes. → P3 resuelta: caída transversal hacia el escarpe.
- [BLOQUEO] Regla 3, regla 5: rellano puede quedar como cubeta; su franja de fundido cae dentro de una pieza. Falta acotar la zona del rellano.
- [BLOQUEO] Regla 5 (remate) y "nunca falla": salidas sin definir, mesetas planas por encima de altura_max_m, fundido que no salva 20° con 10,9 m de desnivel, drenaje que borra el detalle de CA-26.
- [BLOQUEO] F2, V4: cotas negativas cerca de la salida (charca y meandro).
- [BLOQUEO] Regla 2, regla 4: sección del cauce imposible con pendiente natural válida; las ramblas no tienen profundidad.
- [BLOQUEO] F1 y CA-05d, CA-09a: una pendiente mínima se cumple con un solo par de celdas empinado.
- [BLOQUEO] Regla 8, V16: la madera de arranque no está garantizada (menor madera por planta, arcilla bajo el agua).
- [BLOQUEO] F4: igualdad aceptada frente a "<" en V6 y V8; V1, V5 y V9 con peores casos sin cubrir; V1, V4 y V5 dependen de tamano_mapa_m; V14 sin celda; V16 sin especies.
- [BLOQUEO] Casos límite, regla 1, CA-14, CA-03e: desempate del inicio en celdas, contra "todo en metros"; centro indefinido con número par de celdas; normalización de la semilla contradicha (regla 1 frente al ADR).
- [BLOQUEO] pruebas.md: unos 20 criterios no comprobables (CA-03c, 03d, 05a, 05c, 05d, 07b, 08a, 08b, 09a, 11b, 11d, 12e–h, 13a, 13c, 14, 15a, 16, 18c, 19, 24, 26); ningún CA demuestra que una garantía falla cuando debe; ε = 1e-6 m no es representable en float32 a 150 m.
- [BLOQUEO] Eje del cauce, lecho y ramblas sin definir; meandros sin ancho ni radio; referencia de profundidad (fondo o lecho) ambigua. [world-builder]
- [RECOMENDADO] Contrato con la vista: vértices o centros de celda, línea central del cauce, identificador estable por planta y afloramiento, aviso de zona modificada. [technical-artist G3]
- [RECOMENDADO] Hilo de agua a 800 m no garantizable por generación: 4 px de frente, LOD que tapa la zanja. La garantía sería de hidrología o render. [technical-artist G1; D5 del usuario]
- [RECOMENDADO] Señales sin color del lecho seco y las terrazas a distancia de LOD. [technical-artist G2]
- [RECOMENDADO] Presupuesto de 60 s: por fases, con la construcción de la vista y equipo de referencia. Cargar partida no debe regenerar sin decirlo. [technical-artist G4]
- [RECOMENDADO] Madera de arranque: la pasarela y el muro gastan casi todo el margen; decidir si la leña cuenta; medir con SimCli. Madera por edad de la planta, no fija por especie. `afloramientos_por_km2` ambiguo. [economy-designer]
- [RECOMENDADO] Charca: surco recto de ~300 m, se lee como zanja; con la curva debe ser brazo muerto. [world-builder]
- [RECOMENDADO] Ramblas que entran en meandros o en la charca: definir qué pasa. Ramblas y agua efímera no cuentan como agua permanente para vegetación (D24). [world-builder]
- [RECOMENDADO] Dependencias: partida/inicio-y-fin pasa a dependencia fuerte (reservas iniciales); ecologia/vegetacion, mundo/suelo, produccion/recoleccion y produccion/recursos-y-materiales sin especificación; ADR del spike R-01/R-04/R-06 sin escribir (docs/20-arquitectura vacío).
- [DETALLE] Regla 3 y parámetro niveles_terraza: el rango "Con 0…" confunde.
Preguntas abiertas pendientes: P4 altura de referencia de la terraza (sale de P3 y del eje); P5 igualdad en F4 (recomendado: aceptar igualdad en V8 y mantener "<" en V6); P6 ¿se reabre D5?; P7 escasez de piedra; P8 ¿xerófilas talables?; P9 densidad exacta o esperada; P10 NFC o tal cual; P11 zona de arranque como unión de discos.
Huellas (git hash-object):
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: e3c30ec6647003a27aa4f02ef9f1fe91a6ed55dc
- docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md: 84be25facbe1fdb357769ac09c5d1af336cd00f5
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/10-sistemas/agua/hidrologia/especificacion.md: f2053869a7a50815a3e22ac606d62335ab7f5cfe
- docs/10-sistemas/mundo/terraformacion/especificacion.md: f9924ce119663cfa87d0d68c34e285dc0b46ee10
- docs/10-sistemas/logistica/caminos/especificacion.md: 537b37e518aa45b6d9c7061fe8f0fd33de574958
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios sin revisión — 2026-11-25 (sesión «generacion-mapa»)
Pendientes de la revisión del 2026-11-25, resueltos en una sesión en paralelo. Sin `/design-review`: la revisión la hará otra sesión.
- Rangos de los valores que tenían `[PREGUNTA: rango]` (propuestos, a revisar con SimCli): `ancho_ribera_m` 2–12 m; `densidad_ribera_por_ha` 2–25; `ancho_meandro_m` 3–12 m; `profundidad_rambla_m` 0,5–3 m. Tabla de parámetros.
- CA-05c: la altura de cada terraza se mide sobre el cauce más cercano (P4, elección del usuario). Se quita la referencia abierta.
- CA-05d: la pendiente mínima de drenaje es punto a punto (F1, «Uso»): en cada celda de la superficie de la terraza, fuera del escarpe, hay un vecino más bajo hacia el escarpe con F1 ≥ `pendiente_drenaje_min_grados`. Ya no se cumple con un solo par de celdas empinado.
- CA-11c: la madera de arranque es la suma de la madera por planta de la lista de especies (sin leña); el recuento se detiene al alcanzar `madera_arranque_min_m3`; la densidad se mide sobre la unión de los dos discos.
- Preguntas P4 a P11 resueltas con el usuario, con la opción recomendada en todas: P4 cauce más cercano; P5 igualdad en V8 y «<» en V6; P6 D5 se mantiene; P7 1,5 afloramientos/km²; P8 xerófilas no se talan en el MVP; P9 densidad esperada ±20 %; P10 semilla en NFC y recortada; P11 zona de arranque = unión de dos discos. Registro en «Preguntas abiertas» de la especificación.
- Quedan como [PREGUNTA]: curva exterior en la rejilla (ADR), escalón de terraza entre meandros (medir con SimCli), madera de arranque frente a la economía, y las propagaciones a hidrología y terraformación.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 5e4591caacbcc5675eb6153271aac1143e456f24
- docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md: 7a6c241f1de0fe2429a9830c7bab3b914ceb7d53

## Revisión — 2026-11-25 — Verdict: NEEDS REVISION (corregida en la misma sesión; falta revisión independiente)
Modo: lean (sin subagentes; lentes aplicadas por la sesión) · Tamaño: M · Especialistas: ninguno · Sesión: generacion-r3 (`/design-review`, sin escribir la especificación sin decisión del usuario)
Bloqueos: 8 (todos corregidos aquí) · Recomendaciones: 5 · Veredicto anterior resuelto: parcial (ver abajo)
Resumen: la revisión se centra en lo que cambió desde el 2026-11-25 (rangos nuevos, CA-05c/05d, CA-11c, P4–P11), pero el documento cambió, así que se leyó entero. Los bloqueos de la revisión anterior de P1 a P3 (inicio, ribera, terrazas con caída) y de la pendiente mínima punto a punto quedan resueltos. Fallaban tres cosas: el rellano (franja de fundido dentro y fuera de la pieza, y sin dirección de drenaje), el relieve sin tope en `altura_max_m` y los criterios CA-20, CA-26, CA-03e, CA-09a y CA-19, que contradecían la especificación o usaban un valor que no existe. Con tres decisiones del usuario (fundido fuera de la pieza, rellano con caída hacia el escarpe, recorte a `altura_max_m`) y las correcciones de texto se cierran. La versión corregida necesita una revisión independiente.
Hallazgos:
- [BLOQUEO] Regla 3 y regla 5.1: la franja de fundido del rellano era pieza (regla 3) y se corregía fuera de ella (regla 5.1). → Decisión: fuera de la pieza; el rellano es un disco de `radio_inicio_llano_m`; el remate corrige la franja. Regla 5.1 y CA-13d ajustados.
- [BLOQUEO] Regla 3: el rellano, pieza sin dirección de drenaje, podía quedar como cubeta; CA-09a medía su pendiente mínima como rango. → Decisión: caída transversal hacia el escarpe, como las terrazas (P3); pendiente máxima ≤ `pendiente_inicio_max_grados` y mínimo punto a punto (CA-09a).
- [BLOQUEO] Regla 4 y F1/F2: el relieve libre no tenía tope en `altura_max_m` (mesetas por encima del máximo). → Decisión: recorte a `altura_max_m` antes del remate; no toca piezas (V4, V18); CA-13e nuevo.
- [BLOQUEO] CA-26: pedía pendiente ≤ `pendiente_natural_max_grados` en toda la franja, pero la regla 5.3 deja las celdas de roca más empinadas. → CA-26 mide solo tierra; «detalle fino» = > ε.
- [BLOQUEO] CA-20: cubría V1–V17 (faltaban V18 y V19, añadidas tras P-decisiones) y aceptaba la igualdad en V6, contra P5 («<» en V6). → V1–V19; V6 rechaza la igualdad.
- [BLOQUEO] CA-03e: «la celda del centro» no existe con un número par de celdas (punto abierto de la revisión del 2026-11-25). → «a menos de media diagonal de celda del punto central»; regla 2 ajustada igual.
- [BLOQUEO] CA-19a y CA-19b: usaban `profundidad_visible_min_m`, que no está en Parámetros; es de `agua/hidrologia` (regla 6). → Etiquetado como parámetro de hidrología.
- [BLOQUEO] ε = 1 × 10⁻⁶ m no es representable en float32 a 150 m (resolución ≈ 1,5 × 10⁻⁵ m). → Propuesta 1 × 10⁻⁴ m en pruebas.md; el ADR la fija.
- [RECOMENDADO] CA-11: la ribera (`ancho_ribera_m`, `densidad_ribera_por_ha`, P-decisión del 2026-11-25) no tenía criterio. → CA-11g nuevo (distancia al agua permanente, sin justificar por ramblas ni meandros, densidad ±20 %).
- [RECOMENDADO] CA-08b: «redondeado según el ADR» → round() al entero más cercano.
- [RECOMENDADO] Sin criterio: `ancho_meandro_m` (3–12 m), `radio_meandro_m` y `profundidad_rambla_m` (0,5–3 m), con rangos nuevos del 2026-11-25. Pendiente de criterio propio.
- [RECOMENDADO] CA-24: «equipo de referencia (provisional: gama media)» depende del ADR; no es comprobable hasta que lo fije.
- [RECOMENDADO] Propagación: la pregunta T-D1 de `mundo/terraformacion` dice que generación fija que el sobrecoste de roca se mide desde la base del afloramiento. La base ya está implícita en la regla 4 (la superficie que tendría el terreno sin él); falta citarla en terraformación.
- [RECOMENDADO] `agua/hidrologia` y `mundo/terraformacion` cambiaron tras el 2026-11-25 (commit 75c1f84). Solo se han cruzado sus citas a generación (regla 2, 6, 7, 13, 14, 16; F3); no se ha releído su contenido completo.
- [PREGUNTA, no bloquea] Curva exterior en la rejilla (ADR); escalón de terraza entre meandros (SimCli); madera de arranque frente a la economía. Siguen abiertas, como acordó el usuario.
Decisiones del usuario (2026-11-25, `/design-review`): D-F1 franja de fundido del rellano fuera de la pieza; D-F2 rellano con caída hacia el escarpe; D-F3 relieve libre recortado a `altura_max_m`.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 304c391436a20696ae43256abe58d22d7f5047da
- docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md: 5c91592f14bb825e180639e0e6637ba682ca554a
- docs/10-sistemas/agua/hidrologia/especificacion.md (leída, solo citas): 8d09999d08995c18a0ae98bc64165de8c0054df6
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída, solo citas): 481d1cad55b1235cb6a7a3ee21f067d9bbe7a900
- docs/10-sistemas/logistica/caminos/especificacion.md (leída): 537b37e518aa45b6d9c7061fe8f0fd33de574958
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-25 — Verdict: NEEDS REVISION (corregida en generacion-r4; falta revisión independiente)
Modo: lean (sin subagentes; lentes aplicadas por la sesión) · Tamaño: M · Especialistas: ninguno · Sesión: generacion-r4 (`/design-review` independiente sobre la versión de generacion-r3)
Bloqueos: 6 (corregidos aquí, 4 con decisiones del usuario) · Recomendaciones: 4 · Veredicto anterior resuelto: parcial (P1–P11 y D1–D8 no reabiertos)
Resumen: la versión corregida cierra el núcleo (inicio, ribera de la curva, terrazas con caída, pendiente mínima punto a punto en drenaje y rellano, P4–P11). Quedaban huecos de criterio: parámetros de meandro y rambla sin regla ni CA, escarpe medido con máximo frente a «Uso», altura de la terraza fuera de sitio para k ≥ 2, la madera de arranque sin especie definida (V16 no se sostenía) y la ribera sin conjunto propio (CA-11b y CA-11d chocaban). Con cuatro decisiones del usuario y las correcciones de texto se cierran. La versión corregida necesita revisión independiente antes de aprobar.
Hallazgos:
- [BLOQUEO] Regla 4, Parámetros, pruebas: `radio_meandro_m`, `ancho_meandro_m` y `profundidad_rambla_m` no los usaba ninguna regla y no tenían CA. → Decisión: meandro en arco de radio `radio_meandro_m` y ancho `ancho_meandro_m`, con `profundidad_meandro_m` bajo la llanura; rambla con `profundidad_rambla_m` bajo la superficie, a media anchura. CA-07d y CA-07e nuevos. Apertura del arco como [PREGUNTA].
- [BLOQUEO] CA-05d: el escarpe se medía con la mayor F1 de la zona, pero «Uso» lo lista entre los mínimos punto a punto. → Decisión: punto a punto.
- [BLOQUEO] Regla 3, CA-05c: «dentro de la zona del rellano» no existe para k ≥ 2 (el rellano solo está en la terraza 1). → Corrección: altura en cualquier punto del borde superior del escarpe, sobre el cauce más cercano a ese punto.
- [BLOQUEO] Regla 8, V16, CA-11c: la regla no decía qué especie se coloca, y V16 usa la mayor madera por planta. → Decisión: especie viable de mayor madera por planta; CA-11c lo comprueba.
- [BLOQUEO] Regla 8, CA-11b, CA-11d: la ribera «iba en la lista de arranque» pero se coloca fuera de la zona. → Decisión: conjunto propio, fuera de la madera, el número y la densidad de arranque y de las dispersas; CA-11d excluye la ribera.
- [BLOQUEO] Regla 4, terraformación T-D1: la base del afloramiento estaba implícita y no citada. → Corrección: definida como «base» (la superficie que tendría el terreno sin él) y citada para el coste de roca de terraformación (T-D1, decisión del usuario de 2026-11-25).
- [RECOMENDADO] CA-11g: sin guarda de recuento; «ninguna se justifica solo por una rambla» no era comprobable. → Reescrito: distancia a una celda del cauce o de la charca; ±20 % solo con recuento ≥ 100 (propuesta, misma guarda que CA-11d).
- [RECOMENDADO] Propagación a `mundo/terraformacion`: su T-D1 debe citar la base del afloramiento (ahora citada en generación). Pendiente de /propagate-design-change.
- [RECOMENDADO] Propagación a `agua/hidrologia`: la garantía de lectura del hilo a distancia sigue en P6 (hidrología y render).
- [DETALLE] Dependencias sin especificación (`ecologia/vegetacion`, `mundo/suelo`, `produccion/recoleccion`, `produccion/recursos-y-materiales`, `partida/inicio-y-fin`): existen carpeta y README; correcto como «sin especificación», no son referencias rotas. `data/` no existe en el repositorio.
Decisiones del usuario (2026-11-25, generacion-r4): ribera como conjunto propio; madera de arranque con la especie de mayor madera; meandros en arco con radio y ancho; rambla con profundidad a media anchura; escarpe punto a punto.
Preguntas abiertas nuevas: apertura del arco del meandro (¿la fija el ADR?).
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 7f14fc3be68983ba8118d3dd43a581a02d6c8a33
- docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md: 59f86dc609fb1633286e0896ef257b6c25b65114
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/10-sistemas/agua/hidrologia/especificacion.md (leída, solo citas): 8d09999d08995c18a0ae98bc64165de8c0054df6
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída, solo citas): b16b1b8a98de59d3d978e103ca1f25ba402770fa
- docs/10-sistemas/logistica/caminos/especificacion.md (leída, solo citas): a0e761a4f248606c29ea1531eb8ca3ae21de046a
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-25 — Verdict: NEEDS REVISION (independiente; quedan 3 bloqueos que piden decisión del usuario)
Modo: lean (sin subagentes; lentes aplicadas por la sesión) · Tamaño: M · Especialistas: ninguno · Sesión: generacion-r5 (`/design-review` independiente sobre la versión de generacion-r4 y los cambios posteriores de la principal)
Bloqueos: 4 (1 de coherencia corregido aquí; 3 piden decisión) · Recomendaciones: 6 (4 corregidas aquí) · Veredicto anterior resuelto: sí (los 6 bloqueos de generacion-r4 están bien cerrados; P1–P11, D1–D8 y las decisiones de generacion-r3 y r4 no se reabren)
Resumen: revisión completa (la especificación cambió desde r4). Los cambios de la principal son correctos: «orilla seca» coincide con la regla 9 de caminos, la apertura del arco está en Pendiente de arquitectura y la pregunta de afloramientos recoge lo que ya fija terraformación. Los valores por defecto cumplen V1–V19 tal como están escritas. Pero la geometría de la zona de inicio no se sostiene en tres puntos: el inicio en la curva exterior (P1) rompe las premisas de V1 y V9; la caída de las terrazas puede superar el escalón; y el disco de arranque de la charca no tiene centro. Los tres piden decisión del usuario.
Hallazgos:
- [BLOQUEO, decisión] Regla 3 (inicio en la curva exterior) frente a V1, V9, `ancho_escarpe` y la regla 4. (i) V1 supone que el inicio es el punto de la terraza 1 más cercano al centro. Pero la curva exterior puede estar en la orilla opuesta al centro: con llanura, 400 + 418,8 = 818,8 m > 600. O puede estar lejos a lo largo del río, y nada acota esa distancia. (ii) «Donde el escarpe llega al lecho» quiere decir que allí no hay llanura, contra la regla 4 (llanura de `ancho_llanura_aluvial_m` a cada lado). Ese escarpe mide 1 + 4 − 0,5 = 4,5 m (21,2 m de ancho frente a los 18,8 de `ancho_escarpe`). (iii) La charca va «en la llanura, al pie de la primera terraza», y puede no haber llanura cerca: V9 no la garantiza. Opciones: (a) [recomendada] la curva exterior es parte del esqueleto: el cauce se traza de modo que su punto más cercano al centro está en la orilla exterior de una curva; allí la llanura se estrecha hasta 0 (`ancho_llanura_aluvial_m` pasa a ser el ancho máximo); la charca puede tallarse en el lecho seco o en la llanura al pie del escarpe; F4 usa `escarpe_lecho` = (`altura_llanura_sobre_cauce_m` + `altura_escalon_terraza_m` − `profundidad_cauce_m`) / tan(`pendiente_escarpe_min_grados`) y V1 = `distancia_cauce_centro_max_m` + `ancho_lecho_seco_m`/2 + `escarpe_lecho` + `radio_inicio_llano_m` + `ancho_fundido_remate_m` (400 + 60 + 21,2 + 90 = 571,2 ≤ 600 con los valores propuestos); (b) la curva exterior conserva un ancho de llanura mínimo, con un parámetro nuevo `ancho_llanura_inicio_min_m`; V1 y V9 se recalculan, y con los valores propuestos habría que subir `distancia_inicio_centro_max_m` o exigir la curva del lado del centro; (c) dejarlo al ADR de la curva exterior. No recomendada: «nunca falla» (CA-09b, CA-07a) no se puede comprobar hasta entonces.
- [BLOQUEO, decisión] Regla 3 (terrazas): la caída transversal va de `pendiente_drenaje_min_grados` a `pendiente_terraza_max_grados`, así que el borde interior de la terraza sube `ancho_terraza_m` × tan(caída) sobre el borde de su escarpe: 1,31 m con 0,3° y 8,7 m con 2°, frente a un escalón de 4 m. Con el rango de datos (600 m y 0,3°, escalón de 2 m) ni la caída mínima cabe. El escarpe siguiente puede desaparecer o invertirse (CA-05b, CA-05d). Lo mismo con el rellano (hasta 3° en 120 m, 6,3 m). Opciones: (a) [recomendada] la caída neta de terrazas y rellano es `pendiente_drenaje_min_grados`; `pendiente_terraza_max_grados` y `pendiente_inicio_max_grados` solo acotan el detalle local; V20 nueva: `ancho_terraza_m` × tan(`pendiente_drenaje_min_grados`) < `altura_escalon_terraza_m` (con los valores propuestos, 1,31 < 4); (b) la caída se elige por semilla en el rango, con V20 sobre `pendiente_terraza_max_grados`. Exige bajar los valores propuestos (con 250 m, `pendiente_terraza_max_grados` ≤ 0,9°); (c) el escalón se mide entre el borde interior de una terraza y el borde del escarpe siguiente, con un escarpe de al menos una altura mínima (parámetro nuevo).
- [BLOQUEO, decisión] Regla 8, CA-11b, CA-11c: el disco de arranque se centra «en la charca inicial», que es una depresión curva sin punto definido. Opciones: (a) [recomendada] la celda de la charca más cercana al punto de inicio (la zona de arranque queda continua con el rellano); (b) el centroide de las celdas de la charca; (c) el punto medio de la conexión con el cauce.
- [BLOQUEO, corregido] Regla 3 (accesos) y V7: «el rellano nunca es una isla (caminos, regla 8)». En la octava revisión de caminos, una isla es una zona con colonos que no es la tierra firme (la mayor zona conectada) y depende del agua. Generación solo garantiza que ninguna pendiente natural aísla el rellano. → Redacción alineada.
- [RECOMENDADO, corregido] Interacción, Visión general y Requisitos visuales: faltaba la ribera (conjunto propio, decisión de generacion-r4). → Añadida.
- [RECOMENDADO, corregido] `partida/tiempo` (aprobada): el calendario detenido durante la generación y el asentamiento (regla 3) no se citaba. → Regla 9 y Referencias cruzadas.
- [RECOMENDADO, corregido] pruebas.md: CA-11b decía «a ≤ radio de la unión de los discos» (admitía plantas a 2 radios); CA-24 no incluía la construcción de la vista; CA-07d seguía llamando pregunta abierta a la apertura del arco. → Corregidos. En Preguntas abiertas, la apertura del arco pasa a cerrada y lo cerrado sale de la lista de abiertas.
- [RECOMENDADO, decisión] Caso límite «el río se vadea»: no está garantizado. `profundidad_cauce_m` (0,2–2) puede superar `profundidad_vadeable_max_m` de caminos (0,2–1), y entonces el río con agua parte el mapa y el afloramiento de la otra orilla queda fuera de la zona del rellano. Opciones: (a) V20/V21 `profundidad_cauce_m` ≤ `profundidad_vadeable_max_m`; (b) el afloramiento de inicio va en la orilla del rellano; (c) aceptarlo (la pasarela de la madera de arranque lo cubre) y quitar «se vadea» del caso límite.
- [RECOMENDADO] Afloramientos (pregunta abierta, sin decidir aquí): la tabla «Datos que expone» dice que el volumen lo mantiene recolección, y terraformación (regla 7, Interacción) lo descuenta y fija qué celdas son de afloramiento y la cota de su base. Es la única pregunta abierta que toca el contrato de datos: hay que cerrarla o aplazarla de forma explícita antes de aprobar.
- [RECOMENDADO] `distancia_lectura_hilo_m` sigue en Parámetros de generación, aunque la garantía pasó a hidrología y render (P6) y solo la usa la toma B de CA-25. Cuando hidrología recoja su pregunta 5, el parámetro debería pasar a ella.
- [DETALLE] Hidrología, pregunta 2 (composición del pico): si cambia la crecida ordinaria, hay que volver a comprobar el margen de F3 (`altura_terraza_inicio_min_m` = 3).
Cruces: V1–V19 recalculadas con los valores propuestos (todas se cumplen tal como están escritas). Citas a hidrología (reglas 2, 3, 6, 13, 14 y 16; F6), terraformación (reglas 6, 7, 8 y 11; F4; `angulo_talud_max_grados` 35/30/25/40), caminos (reglas 8 y 9; `separacion_nodos_min_m` 2, `luz_pasarela_max_m` 15, `pendiente_max_transitable_grados` 30, `pendiente_max_grados` 15, «orilla seca») y tiempo (regla 3): sin conflictos de valor. No existe data/.
Huellas (git hash-object):
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (revisada): d246fffe264815548b5df110cd06cd33fca5b9a0; tras las correcciones: 17e22cad15efe38e5f3c03dcac6b3cd3ca42cf66
- docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md (revisada): 59f86dc609fb1633286e0896ef257b6c25b65114; tras las correcciones: 84d26722b6391ff0586961ebdad49b07ae919b2c
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/10-sistemas/agua/hidrologia/especificacion.md (leída, citas y parámetros): 54d436a151f7d3c541b5ea2c0186c15efea3178a
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída, citas y parámetros): 641e6420f5ff665c7acfe00f6336c8bfcaa92ad5
- docs/10-sistemas/logistica/caminos/especificacion.md (leída, reglas 8 y 9 y parámetros): 2a91e0be373753f2e4dc098eb451ffaafe1ec332
- docs/10-sistemas/partida/tiempo/especificacion.md (aprobada; leída, regla 3 y casos límite): bde5633c452f12fc73c5f3441a1c16987a1375b7
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios sin revisión — 2026-11-25 (decisiones tras generacion-r5)
Sesión: generacion-dec. Aplica las decisiones del usuario G1–G4 (2026-11-25) sobre los bloqueos B1–B3 de generacion-r5 y la pregunta de afloramientos. Sin `/design-review` de este trabajo: falta una revisión independiente.
- **G1 (B1, opción a).** Regla 2: viñeta nueva «curva del inicio»: el punto del cauce más cercano al centro está en una curva; su orilla exterior es la del inicio; allí el borde exterior del lecho queda a ≤ `ancho_lecho_seco_m` / 2 del eje del cauce (premisa de la V1 propuesta, escrita de forma explícita), la llanura se estrecha hasta 0 y el escarpe de la terraza 1 llega al lecho; la curva y ese escarpe son piezas (también en la lista de piezas de la regla 4). Regla 3: el punto de inicio se busca en la orilla exterior de esa curva; se retira la [PREGUNTA] de V1 y V9, y la de «cómo se detecta la curva» pasa a «cómo se traza» (ADR de la técnica del esqueleto, añadido a Pendiente de arquitectura). La charca va en el lecho seco o en la llanura al pie del escarpe. Regla 4: `ancho_llanura_aluvial_m` es un ancho máximo. F4: derivado nuevo `escarpe_lecho`; `w_inicio` se mide desde el eje del cauce en la curva, sin llanura (171,2 m); V1 = `distancia_cauce_centro_max_m` + `w_inicio` (571,2 ≤ 600); V9 usa `escarpe_lecho` (111,2 ≤ 500); V5 explica por qué la orilla de la curva también cabe; el ejemplo rechazado de V1 pasa de 400 a 500 (571,2 > 500). V10, V13 y V16 se mantienen (acotan por exceso). Parámetros: «Interactúa con» de `profundidad_cauce_m`, `altura_llanura_sobre_cauce_m`, `altura_escalon_terraza_m` y `pendiente_escarpe_min_grados`; `ancho_llanura_aluvial_m` deja de afectar a V1. Pruebas: CA-05e nuevo; CA-07a con la charca en el lecho o la llanura.
- **G2 (B2, opción a).** Regla 3: la caída neta de terrazas y rellano es `pendiente_drenaje_min_grados`; `pendiente_terraza_max_grados` y `pendiente_inicio_max_grados` solo acotan el detalle local. Se retira la [PREGUNTA]. F4: V20 nueva, `ancho_terraza_m` × tan(`pendiente_drenaje_min_grados`) < `altura_escalon_terraza_m`, con «<» (la igualdad se rechaza, como en V6); ejemplo 1,31 < 4 y ejemplo rechazado (600 m y 0,5°: 5,24 ≥ 4). Parámetros: V20 en los afectados. Pruebas: CA-05f nuevo, CA-09a con la caída neta del rellano, CA-20 de V1 a V20 con V20 estricta.
- **G3 (B3, opción a).** Regla 8: el disco de la charca se centra en su celda más cercana al punto de inicio; si dos empatan, se aplica el desempate del punto de inicio (añadido para que sea determinista). Pruebas: CA-11b.
- **G4.** Quién mantiene el volumen de los afloramientos queda aplazado de forma explícita hasta `produccion/recoleccion` y no bloquea la aprobación (Preguntas abiertas y tabla «Datos que expone»). Como terraformación ya lo da por hecho (su Interacción y `ref` en su F3), se exponen, fijas, las celdas de afloramiento y la cota de su base: fila nueva en «Datos que expone» y en la Interacción con terraformación. Sigue abierta la mención de `factor_trabajo_roca_macizo` junto a D4. Pruebas: CA-08d nuevo.
- Preguntas abiertas: B1–B3 cerradas citando G1–G3; sección nueva «Aplazada de forma explícita» con G4.
- Sin tocar: el campo `estado:`, `data/` (no existe) y las especificaciones de otros sistemas.

## Cambios sin revisión — 2026-11-25 (criterio sin avisos predictivos y vadeo)
Sesión: generacion-cri. Aplica el criterio de diseño del usuario (2026-11-25): se avisa del estado, no de la predicción; el mundo puede sorprender; las marcas de trabajo son de la obra. Resuelve la recomendación de generacion-r5 sobre el vadeo con la opción (c). Sin `/design-review` de este trabajo: falta una revisión independiente.
- **Vadeo (generacion-r5, opción c).** Caso límite «afloramiento en la otra orilla»: se quita que el río siempre se vadea (sustituye a la elección del 2026-11-21). `profundidad_cauce_m` puede superar `profundidad_vadeable_max_m` de caminos, y está bien. Se deja escrito lo que sí se garantiza: el cruce con pasarela del cauce y de las ramblas (V11, orillas llanas de las reglas 2 y 4), que es una condición de forma sobre el terreno y el mapa estático, sin depender de la profundidad ni del vadeo; la madera de arranque alcanza para una pasarela. Comprobado: V11 solo usa `ancho_cauce_m`, `ancho_rambla_max_m`, `separacion_nodos_min_m` y `luz_pasarela_max_m`; la regla 9 de caminos define la orilla seca por el mapa estático y el agua visible al trazar, y dice que el vado no da la garantía. V11 añade esa aclaración en «Por qué»; `profundidad_cauce_m` en Parámetros anota que no tiene restricción con el vadeo.
- **Aviso de dique.** Regla 7 e Interacción con caminos: el mapa estático del agua ya no se ofrece para el aviso de dique; queda para la orilla seca y para saber en qué celdas se admite un vado o una pasarela. La regla 7 dice que el mapa describe la forma de origen y no predice el agua.
- **Se mantiene** F3 y su contrato con la crecida ordinaria de hidrología, `altura_terraza_inicio_min_m`, el desvío de las ramblas lejos del rellano y `distancia_rambla_rellano_min_m`: son garantías del mundo, no avisos. «Aviso de zona modificada» (Datos que expone) es técnico, para la vista; no es un aviso al jugador.
- Preguntas abiertas: entrada nueva «Cerrado por el criterio del usuario del 2026-11-25».
- Pruebas: CA-12d comprueba también el segmento de V11 con los extremos fuera del mapa estático del agua, sin usar la profundidad del agua; CA-27 nuevo (cauce más hondo que lo vadeable: la validación lo acepta y se mantiene la garantía de cruce).
- Sin tocar: el campo `estado:`, `data/` (no existe) y las especificaciones de otros sistemas.

## Cambios sin revisión — 2026-11-25 (el agua no es una entidad; orilla seca)
Sesión: generacion-c2. Aplica los principios del usuario del 2026-11-25 (`production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md`): se avisa del estado, no de la predicción; el agua no es una entidad; el juego valida la física, no el estado del agua. Sin `/design-review` de este trabajo: falta una revisión independiente.
- **Orilla seca con el río crecido** (pregunta de generacion-cri; decisión del usuario, 2026-11-25). Regla 7: párrafo nuevo «Orilla seca»: se define solo por la forma del terreno y el mapa estático (celdas fuera de las del mapa estático del agua), sin mirar el agua; la pasarela se traza aunque haya agua; si la hay, los colonos no construyen allí mientras la haya. V11 («Por qué»), Interacción con caminos y el caso límite de la otra orilla lo citan. Caso límite nuevo «río crecido que cubre las orillas». Cerrada en Preguntas abiertas.
- **El agua no es una entidad.** Redacción alineada sin cambiar las garantías de forma: Resumen y Visión general (generación crea formas; el agua la pone hidrología; el mapa estático son celdas de formas, sin agua); regla 3 (la charca inicial es una depresión que generación no llena; el agua es estado de hidrología); regla 4 (los meandros abandonados son depresiones secas al generarse); regla 5 (el drenaje evita depresiones sin salida no previstas, no «charcas»); regla 7 (formas que recogen el agua, no cuerpos de agua; el borde de salida sin depresión donde el agua se embalse); regla 8 (la ribera se mide contra las celdas del cauce y la charca del mapa estático, no contra el agua de hidrología); Interacción con hidrología («agua asentada sobre el terreno»); Datos que expone (la polilínea es de una forma, no de un cuerpo de agua); Requisitos visuales (arcilla de la depresión, con lámina solo si la simulación la llena); caso límite del asentamiento cortado.
- **Salida de los meandros abandonados** (regla 4): decía «por encima del agua del cauce», que depende del agua. Pasa a «por encima de la orilla del cauce (el lecho seco, `profundidad_cauce_m` sobre su fondo)», que es la forma equivalente. No toca V1–V20 (V18 usa `profundidad_meandro_m`, no la salida). Pruebas: CA-07c lo comprueba.
- **Se mantiene:** V1–V20, F1–F4, las piezas, el contrato del asentamiento con hidrología (regla 9, CA-19a–c) y F3 con la crecida ordinaria.
- Pruebas: CA-07a (depresión de la charca, sin mirar el agua), CA-07c (desagüe de los meandros), CA-12a (el mapa estático no lleva datos de agua), CA-12d (orilla seca), CA-12e (depresiones), CA-28 nuevo (río crecido con un doble de hidrología: la garantía de cruce, el mapa estático y el hash no cambian; ningún objeto de agua expuesto). Nota de «Fuera de esta lista»: no construir con agua se prueba en caminos.
- Sin tocar: el campo `estado:`, `data/` (no existe) y las especificaciones de otros sistemas.

## Revisión — 2026-11-25 — Verdict: NEEDS REVISION (independiente; 1 bloqueo pide decisión del usuario)
Modo: lean (sin subagentes; lentes aplicadas por la sesión) · Tamaño: M · Especialistas: ninguno · Sesión: generacion-v (`/design-review` independiente de los tres bloques «Cambios sin revisión» del 2026-11-25)
Bloqueos: 4 (3 de coherencia corregidos aquí; 1 pide decisión) · Recomendaciones: 5 (3 corregidas aquí) · Veredicto anterior resuelto: sí (los 3 bloqueos de decisión de generacion-r5 están bien cerrados con G1–G3; G4, el vadeo, la orilla seca y la salida de los meandros no se reabren)
Resumen: revisión completa, porque la especificación cambió desde r5. G1–G4, el criterio sin avisos predictivos, el agua como no-entidad y la orilla seca están bien aplicados y son coherentes con los principios del usuario, con hidrología (asentamiento, crecida calculada una sola vez, regla 10 con la charca como celdas fijas), con terraformación (base y `ref` de los afloramientos), con caminos (orilla seca por la forma, V11) y con tiempo. Al recalcular V1–V20 aparece un hueco de G1: si el centro queda del lado de la orilla exterior, el punto de inicio puede estar más adentro de la terraza 1 que `w_inicio`, y entonces V9 y CA-05e fallan con datos válidos. Está corregido sin tocar la regla. Queda un bloqueo anterior a este trabajo que nadie había visto: hasta dónde valen las garantías de las terrazas.
Hallazgos:
- [BLOQUEO, corregido] F4 (V9, `w_inicio`), regla 3, CA-05e: `w_inicio` se presentaba como la mayor distancia del eje al inicio. Pero el inicio es el punto de la terraza 1 más cercano al centro, y si el centro queda del lado de la orilla exterior, ese punto puede estar hasta `w_inicio_max` = `ancho_lecho_seco_m`/2 + `escarpe_lecho` + `ancho_terraza_m` − `radio_inicio_llano_m` − `ancho_fundido_remate_m` (241,2 m). En la frontera de V9 (111,2), la charca, al pie del escarpe, quedaría a 181,2 m: la generación fallaría. → `w_inicio` pasa a ser la distancia a la que siempre hay un punto válido (V1 se sostiene tal cual), se añade el derivado `w_inicio_max`, V9 pasa a `escarpe_lecho` + `ancho_terraza_m` − `radio_inicio_llano_m` − `ancho_fundido_remate_m` (181,2 ≤ 500) y CA-05e y V16 usan `w_inicio_max`. Si el usuario prefiere otra salida, la alternativa es cambiar la regla: el inicio siempre a `w_inicio` del eje, en la perpendicular del punto más cercano al centro, y no el punto de la terraza más cercano al centro.
- [BLOQUEO, corregido] Regla 2, V1, CA-03b: la distancia al centro se medía a una celda del cauce, mientras que `w_inicio` se mide desde el eje. En la igualdad de V1, el inicio podía pasarse en `ancho_cauce_m`/2. → La regla 2 y CA-03b miden sobre el eje (polilínea), igual que la curva del inicio y CA-05e.
- [BLOQUEO, corregido] Regla 2, CA-12a, CA-12d: la orilla llana «a lo largo del cauce» y el segmento de V11 con los extremos fuera del mapa estático no pueden cumplirse donde la conexión de la charca (que es una pieza y está en el mapa estático) se une al cauce. → Excepción explícita en la unión; el cruce se hace a uno u otro lado.
- [BLOQUEO, decisión] Regla 3, regla 4 (lista de piezas), CA-05c, CA-05d, CA-05f: el alcance de las garantías de las terrazas. Las piezas incluyen «las terrazas en la zona del rellano», que no se define. La regla 3 (decisión D-F1) dice que el resto de la terraza 1 lo corrige el remate. Sin embargo, CA-05c, CA-05d y CA-05f exigen altura, caída y escarpe exactos en «cada terraza», en cualquier punto, y nada impide que el ruido o el remate los cambien fuera de las piezas. CA-05f exige además que la ladera empiece por encima del borde interior de la última terraza, sin una regla que lo garantice. Opciones: (a) [recomendada] las terrazas y sus escarpes se generan en todo el valle con la geometría de la regla 3 y su propio detalle local (dentro de `pendiente_terraza_max_grados`); el ruido del relieve no se aplica sobre ellas; el remate sí las puede tocar (fundido junto a las piezas, drenaje), y CA-05c, CA-05d y CA-05f excluyen las celdas anotadas en el registro de correcciones. La cláusula de la ladera sale de CA-05f, porque la cubre el drenaje (CA-12e). (b) Las garantías valen solo en la zona del rellano, definida como las terrazas y escarpes a menos de `radio_vegetacion_arranque_m` (u otro parámetro nuevo) del punto de inicio; fuera, las terrazas son relieve legible sin garantía numérica, y los CA se limitan a esa zona. (c) Todas las terrazas y escarpes son piezas en todo el valle (el remate no las toca). Choca con D-F1 (el resto de la terraza 1 lo corrige el remate) y deja terrazas de aspecto artificial; no se recomienda.
- [RECOMENDADO, corregido] Regla 7: alineación pedida, «conjunto fijo de celdas de cada forma del terreno destinada al agua (cauce, ramblas, meandros abandonados y depresión de la charca inicial)». Además, la ribera ya no se justifica por «donde el agua corre todo el año» (era una predicción), sino por la forma: el cauce y la depresión de la charca unida a él. Y `profundidad_charca_m` deja de decir «se seca». No queda ningún texto que trate la charca o el río como un objeto con estado (lo comprobé con grep: «cuerpo» solo aparece en la cita de §4 de la descripción).
- [RECOMENDADO, corregido] Pregunta abierta de afloramientos: la mención de `factor_trabajo_roca_macizo` junto a D4 se añade a la regla 4 tal como la fija terraformación, y la pregunta se cierra. La propagación a terraformación (base, T-D1) ya está aplicada allí; la del hilo queda como pregunta 5 de hidrología.
- [RECOMENDADO, corregido] Interacción con hidrología: hidrología dice que devuelve el nivel de crecida ordinaria para el contrato del rellano. → La tabla lo recoge: solo sirve a su F6 y generación no lo lee (la dependencia queda bidireccional).
- [RECOMENDADO, propuesta a caminos] La regla 9 de caminos define la orilla seca como «celdas fuera de los cauces del mapa estático del agua». Generación la define fuera de todas las formas del mapa (también meandros y charca). Conviene que caminos diga «fuera de las formas del mapa estático del agua».
- [RECOMENDADO, propuesta a terraformación] `ref` en las celdas que no son de afloramiento es «la superficie inicial de la celda», y su origen es «generación». Generación expone la altura, pero esa altura cambia. Terraformación tiene que guardar la superficie inicial al empezar la partida, o generación tiene que exponer una referencia fija para todas las celdas. Lo decide terraformación.
Cruces: V1–V20 recalculadas con los valores propuestos (V1 571,2 ≤ 600; V2 250 ≥ 180; V3 5 ≥ 3; V4 13,2 ≤ 150; V5 1447,6 ≤ 2000 y su nota (19,9 < 100); V6 12 ≤ 20 < 25; V7 20 ≤ 30; V8; V9 corregida 181,2 ≤ 500; V10 537,6 ≤ 800; V11 7 y 12 ≤ 15; V12 5 ≤ 15; V13 310 ≤ 600; V15 40 ≤ 106; V17; V18 14,2 ≤ 150; V19 2,75 ≤ 3; V20 1,31 < 4; V14 y V16 esperan al ADR y a la lista de especies). Hidrología (reglas 2, 6, 10, 13, 14 y 16; F6; `dias_max_asentamiento` 365; `profundidad_visible_min_m` 0,05), terraformación (reglas 7 y 11; F3 `ref`; `espesor_capa_m` 1; `angulo_talud_max_grados` 35/30/25/40), caminos (reglas 8 y 9; `separacion_nodos_min_m` 2, `luz_pasarela_max_m` 15, `pendiente_max_transitable_grados` 30, `pendiente_max_grados` 15, `profundidad_vadeable_max_m` 0,5) y tiempo (regla 3, sin cambios desde r5): no hay conflictos de valor. `data/` no existe.
Huellas (git hash-object):
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (revisada): 31b232e6e5a954cbdc2df101b14f096623300965; tras las correcciones: 7a6056f356b610904e24f64c32b83fd03e4312c1
- docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md (revisada): a78ff1d453971bcd4f53f67003dbe9d882f2e170; tras las correcciones: 6e38f14ab24ab42cf0017ba62001316034d79f58
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md: 67beacd7d2eec85a2838f080abbf6ab072eb265a
- docs/10-sistemas/agua/hidrologia/especificacion.md (leída: reglas 2, 6, 10, 13, 14 y 16, F6, Interacción y parámetros): f6366f16b8d4a0cc75fbabcf6ef8c4ec8b5fc3f6
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída: citas, F3 y parámetros): d7eb585e1d49aa406ec6edc36ff2b2b5d4bed325
- docs/10-sistemas/logistica/caminos/especificacion.md (leída: regla 9, Dependencias y parámetros): 121e79c9ca626707e72a11a70d0308621df307c6
- docs/10-sistemas/partida/tiempo/especificacion.md (aprobada; sin cambios desde r5): bde5633c452f12fc73c5f3441a1c16987a1375b7
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29
