---
titulo: Revisiones — Cámara y controles
sistema: interfaz/camara-y-controles
estado: borrador
fecha: 2026-11-26
relacionados:
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/pruebas.md
---

# Revisiones — Cámara y controles

## Cambio admin (2026-12-03): restos de acequias libres
- Fuente: `interfaz/herramientas-de-trazado/extension.md`, reglas 28 y 30 (decisiones del usuario, 2026-12-03). Modo admin; `estado` sin cambios.
- Regla 19, fila Acequia (4): modo en planta (M), curva de tres puntos (X), trazo libre y gesto armado, imán (I, Alt) y guías (Z, Y, K, J, Mayús), con las teclas y la cadena de "volver" de Trazar. Sin modo en alzado ni límite de pendiente.
- Regla 15: el campo del valor de guía (J) vale también en Acequia. Referencias cruzadas actualizadas.
- Pruebas: CA-57 a CA-60.
- Visto y sin tocar: en `pruebas.md` ya estaban repetidos los IDs CA-27j y CA-49.

## Cambio admin (2026-12-03): guardado y choques del manifiesto
- Propagación de `partida/guardado` (aprobada el 2026-12-03), propuestas 2 y 8. Decisiones del usuario; `estado` sin cambios.
- Regla 6: la cámara guardada deja de ser provisional; con la presentación dañada, cámara por defecto.
- Regla 15: el menú de pausa se detalla en guardado (reglas 1 y 18); «Guardar como…» y la lista de partidas son modales con acciones propias (Intro y doble clic cargan, Supr borra).
- Reglas 19 y 20: acción `guardar_rapido` (Ctrl+S, Global, por letra). Interacciones, dependencias y preguntas actualizadas.
- Pruebas: CA-15 deja de estar diferido; CA-54 a CA-56 nuevos.

## Cambio admin (2026-11-30): revisión cruzada
Recomendadas confirmadas por el usuario el 2026-11-30 y convertidas en «decisión del usuario»: resolución mínima 1280×720 (Parámetros y Requisitos de interfaz), teclas por defecto de las acciones nuevas en `data/`, un solo panel con foco a la vez (regla 15). Cerradas las preguntas abiertas 3, 4 y 5; siguen abiertas la 1 y la 2 (modo adaptativo y latencia; no figuraban entre las confirmadas) y la de las teclas 1 a 5 de la regla 19. Sin criterios nuevos en `pruebas.md`. `estado` sin cambios.

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones
Fuente: propuesta 1 de `panel-del-colono.md`, 7 de `pantallas.md`, 6 de `extension.md`, 4 de `opciones-y-mods` y hallazgo 9 de pantallas. Modo admin; `estado` sin cambios.
- **Panel del colono:** acciones `lista_colonos_alternar`, «Atrás» y «Adelante» (Global, regla 19); contexto «Lista de colonos con foco» (nivel 5, ↑ ↓, Intro, Esc; regla 15 y fila de la tabla); la petición de llevar la vista de «Ir a» es la misma que la de un aviso (regla 7).
- **Pantallas:** contexto exclusivo «pantallas de partida» (regla 15, tabla y fila).
- **Extensión:** acciones de la regla 28 (herramientas de acequias, zonas y edificios; contexto Zonas y subherramientas de nivel 4; perfiles nuevos).
- **Opciones:** Esc sin nada que soltar abre el menú de pausa, puerta al menú de opciones (pausa; cerrar no reanuda); «Reducir movimiento» = saltos directos (regla 7). La reasignación sigue aplazada.
- **Resolución mínima de soporte** (hallazgo 9): `resolucion_min_soporte_px` = 1280×720, **decisión aplicada la recomendada, 2026-11-30, por confirmar**.
- `[PREGUNTA: aplicada la recomendada]`: teclas por defecto de las acciones nuevas en `data/` (por botón hasta entonces); un solo panel con foco a la vez (avisos o lista de colonos); resolución 1280×720.
- Pruebas: CA-53 a CA-53h.

## Cambio admin (2026-11-30): propagación de obras hidráulicas, riego y capas
Fuente: `interfaz/capas-de-informacion`, propuesta 1. Regla 19 (contexto Global): acciones `capa_alternar_<capa>`, `capa_vista_siguiente`, `capa_vista_anterior`, `capa_ninguna`; CA-49 valida su existencia. Sus teclas quedan por fijar en `data/` (`[PREGUNTA: aplicada la recomendada …]` en la regla 19). `estado` sin cambio.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Decisión del usuario (fuente: `partida/tiempo/propuesta-tiempo-observable.md`). Aplicado en modo admin; `estado` sin cambios.
- **Regla 21 nueva, modo adaptativo al seguir a un colono:** mientras anda, el reloj se frena para verlo a `n_adaptativo` veces lo real (4 por defecto; 6 m/s con 1,5 m/s) y vuelve a la velocidad elegida al pararse (F8: mínimo de la elegida y N s de mundo por s real). Se activa con Mayús+G o con el interruptor del indicador de «Siguiendo»; activado por defecto. Presentación: no cambia el resultado (misma garantía que las franjas).
- Parámetros nuevos: `n_adaptativo` = 4, `modo_adaptativo_por_defecto` = sí, `transicion_adaptativo_s` = 0,5 (provisional). Estados (dos filas), tabla de teclas, indicador, interacción con tiempo y transporte, y pendiente de arquitectura.
- Pruebas: CA-19b a CA-19f.
- `[PREGUNTA: aplicadas las recomendadas]`: activado por defecto; la latencia acotada vale también en el modo. **Incoherencia a resolver en el ADR del bucle de pasos:** con N = 4 y `paso_real_max_s` = 1 hace falta `paso_mundo_s` ≤ 4 s (con 60 s un paso dura 15 s reales y el colono salta 90 m por paso); la spec lo valida al arrancar y desactiva el modo si no se cumple.

## Cambio admin (2026-11-30): teclas de las velocidades lentas
Decisión del usuario: `partida/tiempo` añade 0,25x y 0,1x. Las teclas de velocidad pasan de 1 2 3 a 1 2 3 4 5, en el orden de `velocidades` (0,1x, 0,25x, 1x, 5x, 50x): `[PREGUNTA: aplicada la recomendada]` (alternativa: conservar 1 2 3 para 1x, 5x y 50x). Tocados: acción global (regla 19), cita de J y CA-52 y CA-27i; añadido CA-27j. Sin cambios de parámetros. `estado` sin cambios.

## Revisión — 2026-11-22 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: ux-designer, ui-programmer, systems-designer, technical-artist, qa-tester; síntesis del creative-director
Bloqueos: 7 · Recomendaciones: 10 grupos · Veredicto anterior resuelto: primera
Resumen: Primera revisión. Sin choques con los pilares; cuatro puntos chocaban con la fantasía "del valle al colono, sin cortes" (salto por oclusión, seguir frente al pivote bajo el cursor, vuelo fijo, `distancia_max`). Los bloqueos nacían de dos raíces: la asignación de acciones sin modelo formal y los límites de la cámara sin valores deseados y efectivos. Se revisó en la misma sesión (opción A) con las opciones recomendadas D1–D13, aceptadas por el usuario. La versión revisada necesita una nueva revisión independiente.
Hallazgos:
- [BLOQUEO] Regla 15 (prioridad) frente a regla 16 (sin la misma tecla en contextos activos a la vez); sin tabla de contextos que coexisten; Supr y CA-27. → Niveles 1–4 y campo de texto exclusivo, perfiles en `data/`, una acción de nivel superior tapa a la inferior, acciones con condición; la regla 16 solo rechaza duplicados del mismo nivel en un perfil.
- [BLOQUEO] Sin regla de modificadores ni gestos (Ctrl+R frente a R, Ctrl/Mayús+rueda frente al zoom, Alt mantenido + clic, clic frente a arrastre derecho). → Identidad = entrada + modificadores exactos + gesto; mantener es un estado.
- [BLOQUEO] "Volver" y Tab ambiguos entre contextos. → "Volver" como una acción con cadena por niveles; Tab: siguiente problema del plano si lo hay, si no siguiente aviso.
- [BLOQUEO] Seguir frente a orbitar y zoom al cursor (reglas 3, 4 y 8; CA-18); transiciones que faltaban. → Mientras se sigue, órbita y zoom alrededor de lo seguido; tabla de estados completa (Orbitando lo seguido, vuelo frente a arrastre, pérdida de foco).
- [BLOQUEO] Altura mínima incumplible (5 m y 5° dan 0,44 m) y oclusión con saltos de miles de metros; CA-01. → Valores deseados y efectivos; primero sube la inclinación (F5), después la distancia sin bajar de `distancia_min_m`; corrección y vuelta suaves con histéresis.
- [BLOQUEO] `distancia_max_m` = 5000 no abarca el valle girado ni el mapa de 8 km; CA-46. → F4: derivada del mapa y del campo de visión (6369 m en 4 km; 12 738 m en 8 km); coste al spike R-06.
- [BLOQUEO] Un mod con tecla en conflicto impedía arrancar; cobertura incompleta de la regla 2 de herramientas (Sendero, F1–F6, Supr, V). → Fallo duro solo con la base; acciones del mod sin tecla y aviso; tabla de la regla 19 completada.
- [RECOMENDADO] F3 no sirve para el imán por el escorzo. → El imán mide en la pantalla con la proyección (regla 10); F3 para detalle y legibilidad, con profundidad z.
- [RECOMENDADO] Vuelo fijo de 0,5 s. → F6, de 0,3 a 1,0 s según el recorrido.
- [RECOMENDADO] Selección: recorrido sin fin definido, doble clic, arrastre izquierdo, objetos lejanos. → Cíclico, reinicio al mover, `radio_seleccion_min_px`, arrastre izquierdo sin efecto.
- [RECOMENDADO] Distribuciones de teclado. → Regla 20: movimiento por posición física, el resto por letra; la ayuda muestra la tecla local.
- [RECOMENDADO] Cursor en el cielo o rasante; pivote, terreno y agua cambiantes. → `angulo_rasante_min_grados`; pivote sobre el suelo visible; la cámara nunca se sumerge.
- [RECOMENDADO] Rotación inicial "con el río de lado" sin definir. → `rotacion_inicial_grados` = 0.
- [RECOMENDADO] Legibilidad a distancia y saltos de LOD. → Requisitos visuales y CA-46c.
- [RECOMENDADO] Horizonte, planos de recorte, foco de la interfaz, interpolación de lo seguido y dónde viven los tests de presentación. → Pendiente de arquitectura.
- [RECOMENDADO] `pruebas.md`: criterios con ausencias, sin fronteras o dependientes del guardado. → Rehecho; CA-15 diferido (`partida/guardado`).
- [RECOMENDADO] "Preguntas abiertas: Ninguna" ocultaba decisiones. → Resueltas con D1–D13; lo provisional, marcado.
- Desacuerdos: ninguno entre especialistas; el creative-director rebajó a recomendado la rotación inicial, el cursor rasante, el horizonte, los tests de presentación y el guardado.
- Pendiente para `interfaz/herramientas-de-trazado`: el "Siempre" de "cancelar encargo o camino seleccionado" (regla 2), el imán medido en la pantalla (regla 11, CA-36/37), su CA-31 y el caso límite de cambiar la asignación a mitad de un trazo, y declarar las condiciones de sus acciones. Para `mundo/generacion-del-mapa`: su línea 199 dice que cámara y controles no tiene especificación.
Huellas (git hash-object, tras la revisión):
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 36a512054b737445f9e12f7f9cf2bea3f42c6cae
- docs/10-sistemas/interfaz/camara-y-controles/pruebas.md: a8e9f8afbbbd3b5b1b0ec5b03793a62c9681c527
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 966e39a4cfeaca21e14b09657f967c566daf3abc
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md: 715fc5224cafbcbfdd1074ad814d793bf3ce7e8d
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: d269227ad5a061363ea8db7b40bc1c0c9fe49eb8
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-22 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: ux-designer, ui-programmer, systems-designer, technical-artist, qa-tester; síntesis del creative-director
Bloqueos: 6 · Recomendaciones: 9 grupos · Veredicto anterior resuelto: parcial (seguir y mods resueltos; 5 parciales)
Resumen: Primera revisión independiente de la versión revisada, cruzada con herramientas de trazado tras su segunda revisión (commit 603ac64). Sin choques con los pilares; F1–F6 correctas salvo "32 pasos" (son 33). Los bloqueos eran contradicciones internas (órbita al cursor frente a la regla 1; "nunca" frente a "suave"), el validador de la regla 16 frente a la propia tabla, gestos sin definir, las peticiones de herramientas sin recoger y G sin poder dejar de seguir. Se revisó en la misma sesión (opción A) con las 10 decisiones recomendadas, aceptadas por el usuario.
Hallazgos:
- [BLOQUEO] Regla 1 y 3: órbita al cursor con el pivote como cuarto valor obligaba a saltar. → Pivote = centro de la vista; órbita = giro rígido alrededor de P, que no se mueve en pantalla; regla 1 reescrita; CA-01, CA-06, CA-08c.
- [BLOQUEO] Regla 5: suavizado frente a "nunca". → Límites duros en el mismo fotograma; solo la vuelta es suave, sin rebote, independiente de la tasa de fotogramas; histéresis sobre la línea de vista deseada; CA-11 a CA-11d, CA-13b, CA-38.
- [BLOQUEO] Regla 16 frente a Editar (clic y M) y "volver" en dos niveles; "nivel más alto" ambiguo. → Una asignación = una acción por nivel con despacho interno ("clic en Editar"); reunir al soltar un nodo sobre otro; una acción en varios contextos no es conflicto; del 4 al 1 (decisión 1).
- [BLOQUEO] Gestos sin definir y Alt contradictorio. → Tabla de gestos, `intervalo_doble_clic_s`, degradación a clic, modificadores al pulsar, Alt solo estado, el movimiento ignora modificadores.
- [BLOQUEO] Peticiones de herramientas sin recoger. → Regla 19: Ctrl+clic en Trazar y Terreno, Tab con problemas o avisos del plano y Mayús+Tab para la colonia (decisión 2), O y U e imán en sus contextos, clic de Editar, arrastres de trazo libre y rectángulo, Supr con diálogo; CA-27c a CA-27g.
- [BLOQUEO] G no dejaba de seguir sin selección o con herramienta. → "Dejar de seguir" en Cámara; G con otro colono pasa a seguirlo (decisión 5); CA-18d, CA-18f, CA-18g.
- [RECOMENDADO] Validaciones cruzadas (F5 insatisfacible con los rangos). → Validación al arrancar; CA-30e.
- [RECOMENDADO] Contexto modal y Esc sin nada que soltar. → Contexto exclusivo de diálogo o panel; Esc sin nada no hace nada, menú diferido (decisión 6); CA-27e.
- [RECOMENDADO] F4 acotaba la distancia, no lo que se ve. → `distancia_max_tope_m`, `distancia_vision_m`, F7 (inclinación mínima creciente con la distancia), recorte por ventana sobre la efectiva; valores provisionales hasta R-06 (decisión 3); equipo de referencia gama media, 1080p y 60 fps (decisión 4); CA-46d a CA-46f.
- [RECOMENDADO] Inclinación con zona muerta. → Los controles parten del efectivo; indicador "vista limitada por el suelo".
- [RECOMENDADO] Distribuciones y teclas sin clasificar. → Dígitos, +/− y teclas especiales por posición; QWERTY, AZERTY y QWERTZ garantizadas (decisión 7); CA-34c.
- [RECOMENDADO] Mods que tapan teclas base. → No se permite (decisión 10); CA-30d.
- [RECOMENDADO] Campo de texto. → Un clic fuera solo le quita el foco.
- [RECOMENDADO] Proyección, entrada y render. → Pendiente de arquitectura ampliado (consulta por píxel con la cámara efectiva, picking sobre la rejilla, reconocedor de gestos); LOD en píxeles y niebla en requisitos visuales.
- [RECOMENDADO] Criterios: CA-36 insatisfacible, CA-32 tautológico, CA-32b sin menú, CA-12b con saliente imposible en un campo de alturas, CA-47 con condiciones. → Reescritos o diferidos.
- Diferido fuera del MVP: botón "Seleccionar" y tecla "ir al campamento" (decisiones 8 y 9). Va aparte, en un ADR: el proyecto de lógica de presentación y sus tests.
- Sin aplicar (recomendaciones menores): objetos que tapan el pivote, color de la vegetación agregado a distancia, ancho mínimo en píxeles de caminos y río, relleno fuera del mapa sin dueño, tope de velocidad de F1, signos de los ejes, más fronteras de qa (CA-09, 16, 21, 23b/c, 43) y criterios visuales medibles.
- Herramientas de trazado actualizada a la vez (regla 2: imán en Trazar, forma y borde en Terreno, clic de Editar, niveles de "volver").
Huellas (git hash-object, tras la revisión):
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: e4e460957de617742092de67eb32afca744fff4e
- docs/10-sistemas/interfaz/camara-y-controles/pruebas.md: 547ae09026f8e9655f62ccb517e5680fc6224e93
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: cbfafdcb97086d71d25d554025426943323e2b60
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: d269227ad5a061363ea8db7b40bc1c0c9fe49eb8
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-22 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: M · Especialistas: ux-designer, ui-programmer, systems-designer, technical-artist, qa-tester; síntesis del creative-director
Bloqueos: 8 · Recomendaciones: 8 grupos · Veredicto anterior resuelto: sí (los 6 bloqueos de la segunda quedan resueltos; salen 8 nuevos de la interacción entre ellos)
Resumen: Primera revisión independiente de la versión revisada tras la segunda (commit f8f9b03), en una sesión nueva. Sin choques con los pilares; F1–F6 correctas. Los bloqueos salían de cómo interactúan F4, F7, el tope y la distancia de visión, de la resolución por niveles (G, AZERTY) y de dos contradicciones internas (arrastre izquierdo, histéresis). Se revisó en la misma sesión (opción A) con cuatro decisiones del usuario; el resto, arreglos de redacción. Según el creative-director, tras esto basta una verificación acotada a B1–B8, no una cuarta revisión completa.
Hallazgos:
- [BLOQUEO] Regla 8/19: G "seguir" (nivel 3) tapaba "dejar de seguir" (nivel 2) con lo seguido aún seleccionado; CA-18c/f no pasaban. → "Seguir" solo con otro colono o animal; CA-18h.
- [BLOQUEO] Regla 12 frente a 15 y CA-26 frente a CA-28e (arrastre izquierdo sin herramienta). → No hace nada (decisión del usuario); la degradación a clic solo en herramientas, condición evaluada al pulsar.
- [BLOQUEO] Regla 5: histéresis incumplible (la línea de vista nace en el suelo), CA-40 contra F7, F7 dura con saltos de inclinación al hacer zoom, sin prioridad entre límites duros y el punto agarrado, controles que machacaban el deseado. → F7 suave en ambos sentidos (decisión del usuario); duros solo suelo y agua; orden deseados → efectivos → pivote; `histeresis_vista_grados` solo para la loma; indicadores "por el suelo" y "por la distancia"; regla 6 recorta deseados; CA-11c/d/e, CA-12, CA-40.
- [BLOQUEO] F7 anclada a `distancia_max_m` (dinámica): división por 0 o curva invertida, rangos contradictorios. → `distancia_inclinacion_lejos_m` propio (decisión del usuario), validado; CA-46e.
- [BLOQUEO] F4: con 8 km y 30° pide 22 168 m frente al tope de 15 000; el rango del tope contradecía su validación; la visión no llegaba a la esquina opuesta; la fantasía prometía el valle entero con un gesto. → El valle se ve hasta el tope, sin acción "ver el valle" (decisión del usuario); fantasía y F4 reescritas; niebla al fondo aceptada; CA-46d.
- [BLOQUEO] Regla 20: en AZERTY Ctrl+Z (por letra) está en la tecla física de W y las teclas de movimiento ignoraban modificadores; la validación no arrancaba. → Movimiento ignora modificadores salvo acción con esa combinación exacta, aunque su condición no se cumpla; "coincidir" incluye modificadores; tablas de distribución en `data/`; CA-34.
- [BLOQUEO] Regla 15, "volver": el diálogo no es de la búsqueda por niveles; el clic derecho no puede cancelar un arrastre. → Cerrar modal es del contexto exclusivo; el orden de la cadena es el de herramientas 2b; durante un arrastre solo Esc.
- [BLOQUEO] Brújula: un "vuelo" que cambiaba la rotación contra la regla 7. → Giro por el camino más corto, no es vuelo, no termina el seguimiento; CA-48.
- [RECOMENDADO] G salta o vuela. → Vuela con F6 (decisión del usuario); tabla de estados y CA-18.
- [RECOMENDADO] Validación de arranque incompleta. → Visión ≥ tope, ref < lejos, inicial ≥ F7, `distancia_inicial_m` contra el peor caso de F4 (2828 m); CA-30e con una fila por regla.
- [RECOMENDADO] Sin aplicar: tabla de estados (petición perdida durante un arrastre, desplazamiento por el borde); Tab/Mayús+Tab ("aviso del plano" frente a "alerta de la colonia", respuesta sin avisos); contexto modal (cerrar F12, teclas mantenidas, edición nativa del campo de texto, ¿corre el juego con un diálogo abierto?); caso de medida de R-06 (8 km, pivote en esquina, F7), orden de recortes, niebla y planos de recorte; renombrar F1–F7 por las teclas F; pivote derivado que salta y su altura suavizada; + y − por carácter; refuerzos de qa (CA-17, 27f, 27g, 46d, 06, 03b, 04, 08b, 13, 23, 16, 32) y colisión de IDs CA-32 con herramientas.
- Desacuerdos: TA daba la distancia de visión como bloqueo aparte (dentro de B5); ui-programmer daba como bloqueo los estados armados y la degradación de gestos (recomendado aquí; van a herramientas); qa daba la oclusión por objetos como bloqueo (ya anotada por el usuario como no bloqueante).
- Para `interfaz/herramientas-de-trazado`: despacho del "clic en Editar" (orden; seleccionar segmento inalcanzable; mover un nodo sin seleccionar; M), reunir (nodo suelto, radio, respuesta), orden de 2b con un gesto en curso, estados armados (P, M, clic-clic), O/U (ciclo; "modo área" frente a "forma rectángulo"), casos negativos de Ctrl+clic, doble clic de terminar trazo.
Huellas (git hash-object, tras la revisión):
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 3713d650322d44c898a8936f10d9e357d57afdc5
- docs/10-sistemas/interfaz/camara-y-controles/pruebas.md: 8088d9f119b41061539089e31f019df3e4f596f2
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: cbfafdcb97086d71d25d554025426943323e2b60
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 920dbf26542db7452fd9d1e1edd3c541a92e6882
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Verificación acotada — 2026-11-23 — Verdict: APPROVED (B1–B8 resueltos)
Modo: lean, sin especialistas, acotada a los bloqueos de la tercera revisión (decisión del usuario).
- B1 (G seguir / dejar de seguir): regla 8 y tabla de la regla 19. Resuelto.
- B2 (arrastre izquierdo sin herramienta): regla 12 y tabla de gestos de la regla 15. Resuelto.
- B3 (histéresis, F7 suave, prioridad de límites, orden de cálculo, indicadores): regla 5 y regla 6. Resuelto.
- B4 (F7 con `distancia_inclinacion_lejos_m` propio): F7. Resuelto.
- B5 (F4 con tope; sin acción "ver el valle"): F4. Resuelto.
- B6 (AZERTY, modificadores de las teclas de movimiento): reglas 15 y 20. Resuelto.
- B7 ("volver": contexto exclusivo; el clic derecho no cancela un arrastre): regla 15. Resuelto.
- B8 (brújula no es vuelo): requisitos de interfaz y estados. Resuelto.
- Cambios que le hizo después la tercera revisión de herramientas (reglas 10, 15, 18 y 19): sin contradicciones.
- Encaje con `logistica/caminos` y `mundo/terraformacion` revisadas el 2026-11-23: sin contradicciones (avisos y obra parada usan "llevar la vista"; los perfiles cubren las acciones de terreno).
- [MENOR] El Resumen (l.18) habla del "valle de 4 km"; el proyecto contempla mapas de 4 a 8 km.
- Siguen sin aplicar las recomendaciones de la tercera revisión (no bloquean).
Huellas (git hash-object):
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 1cdf103ff23bb4a4d09a788d3797e7acccf0352d
- docs/10-sistemas/interfaz/camara-y-controles/pruebas.md: 26434d7c8d83a4a8c186ccba3d81e169c18f5ae3
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: f664e86014549c7b6e08b04f3ac76e5d84922594
- docs/10-sistemas/logistica/caminos/especificacion.md: 39a52be5614fb993142c717a2232c922ef8fd74a
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 65fa46045ea3cff3a5020da3e136c2309702b655

## Cambio aprobado aplicado en modo admin — 2026-11-23
Origen: informe de impacto `production/informes/cambios-de-diseno/impacto-2026-11-23-camara-y-controles.md`, aprobado con `/propagate-design-change` el 2026-11-23. Lo originan los commits `28a365b` (alineación de herramientas de trazado con terraformación y caminos) y `3e2ec3f` (propagación a cámara y controles).
Cambios aplicados en `especificacion.md`:
- Regla 15, nivel 4: añadido Pasarela.
- Regla 19, línea de "Elegir la subherramienta n": con la herramienta de caminos, F1 Trazar, F2 Editar, F3 Sendero y F4 Pasarela.
- Regla 19, Selección: Mayús+clic para consultar un sitio.
- Regla 19, Trazar: V cambia entre camino, vado y pasarela.
- Regla 19, Editar: la selección incluye vado, pasarela o cruce marcado; V cambia el tipo del tramo seleccionado; J, reunir con….
- Regla 19, nueva fila Pasarela (4) tras Sendero.
- Regla 20: J añadida a las letras que se asignan por su letra.

Cambios en `pruebas.md`: CA-47 (perfil con Pasarela y Mayús+clic en la ayuda), CA-29b y CA-31 (validación con el contexto Pasarela) y tres criterios nuevos: CA-49 (F4 y Pasarela), CA-50 (J y reunir con…) y CA-51 (Mayús+clic y consultar un sitio).

Decisiones del usuario (2026-11-23):
- J para "reunir con…".
- Mayús+clic para "consultar un sitio".
- "Material de los muros" solo como botón en pantalla, no como tecla.

Validación de la regla 19 tras el cambio: en ningún perfil hay dos acciones del mismo nivel con la misma asignación. I y Alt aparecen en Trazar y en Pasarela, pero son subherramientas distintas de la herramienta de caminos y ningún perfil las contiene a la vez. J solo está en Editar, y Mayús+clic solo en Selección. En QWERTY, AZERTY y QWERTZ, ninguna letra asignada por letra (incluida J) cae en la tecla física de una asignación por posición (W A S D Q E R F) con los mismos modificadores.

Huellas (git hash-object, tras la edición):
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4e15a76fa99cd67f6c8429caf125e600218bed33
- docs/10-sistemas/interfaz/camara-y-controles/pruebas.md: 0f36fb4daf1c6be3894a05a5fb8144364423bed9

## Cambios en modo admin — 2026-11-26 (lo pendiente de herramientas y de partida/tiempo)
Sesión principal en modo admin. Sin /design-review; el estado no cambia. Regla 19 (asignación por defecto) y nivel 4 de la regla 15:
- **Global:** Espacio alterna sobre el estado pedido de `partida/tiempo` (dos pulsaciones antes del efecto se anulan); 1 2 3 actúan sobre el estado pedido y cambian la velocidad elegida al aceptarse, salvo en Detenido y en la guarda; corriendo, pausar y cambiar de velocidad hacen efecto al terminar el paso o, con pasos pendientes, en el fotograma de la acción; la guarda contra el reflejo se alarga si el paso se publica con atraso, y durante ella ninguna acción de teclado que reanude actúa (texto del informe de la octava revisión de tiempo, que sustituye al de la séptima); **Ctrl+Tab** lleva la vista al aviso que causó la pausa automática (no choca con ninguna otra asignación de `docs/`). Revisiones duodécima a vigésima de `partida/tiempo`.
- **Selección:** Supr es una sola acción con dos ramas (cancelar un encargo o camino aplicado, con diálogo; retirar un plano en cola, sin diálogo).
- **Herramientas, común:** Ctrl+Mayús+Z retira el último plano confirmado si está en cola, abre el diálogo de cancelar si está aplicado sin empezar, y no actúa si ha empezado.
- **Editar:** Supr sobre un nodo de un plano en cola retira el plano entero (pregunta 6 de herramientas); el clic ya no selecciona «cruces marcados».
- **Vados y pasarelas sin detección** (decisión del usuario, 2026-11-26, en `interfaz/herramientas-de-trazado`): se quita V en Trazar (cambiar el tipo del cruce); V queda en Editar. Nueva subherramienta **Vado** (F5) con la misma fila que Pasarela.
- **Terreno:** Ctrl+clic selecciona también un muro terminado, cuya ficha ofrece «demoler muro».
- `pruebas.md`: CA-49 (F5 Vado; V no actúa en Trazar) y CA-29b ajustados; nuevos CA-27h (Supr y Ctrl+Mayús+Z sobre planos en cola), CA-27i (Ctrl+Tab y guarda) y CA-27j (estado pedido).
Pendiente fuera de este documento: la tabla completa de la asignación en `data/`, cuando exista.

## Cambios en modo admin — 2026-11-26 (sin vados)
Decisión del usuario (2026-11-26): el vado deja de existir. Se retiran la subherramienta Vado (F5) y su fila de la regla 19 que la entrada anterior había añadido; V en Editar cambia el tipo entre camino y pasarela; el resumen ya no habla del agua de un vado. `pruebas.md`: CA-49 y CA-29b sin Vado.
- Decisiones de avisos-rev (usuario, 2026-11-26): se declaran las acciones de `interfaz/avisos` en la regla 19. **º** (la tecla de debajo de Esc, por posición física) abre o pliega la lista de avisos y **Mayús+º** abre o cierra el historial. Contexto nuevo **Panel de avisos con foco** (nivel 5, no modal): ↑ ↓ seleccionan, Intro visita, Supr descarta y Esc devuelve el foco al mundo sin cerrar el panel; las demás teclas siguen por niveles. Regla 15 (tabla de niveles y búsqueda del 5 al 1), regla 19 y regla 20. CA-27k nuevo.

## Cambios en modo admin — 2026-11-26 (propagación de luz-rev y clima-rev)
Sesión principal en modo admin, con la regla 10 ampliada de `interfaz/ciclo-de-luz` (luz-rev, decisiones del usuario del 2026-11-26). De clima-rev no hay nada que propagar aquí. Sin /design-review; el estado no cambia.
- Requisitos visuales, punto nuevo «Sin sombreado»: el pulso de llegada, el contorno y la marca de lo seleccionado y el resaltado se dibujan sin sombreado: no les afectan la luz, el tono, la niebla ni el procesado de pantalla.
- Referencia rápida, Dependencias y Referencias cruzadas: añade `interfaz/ciclo-de-luz` (débil); `relacionados` lo añade.
- pruebas.md: nuevo CA-45b (captura de esas marcas a mediodía, de noche y con la luz fija).

## Cambios en modo admin — 2026-11-26 (decisiones de las terceras revisiones)
Sesión principal en modo admin, con las decisiones del usuario sobre las terceras revisiones (luz-rev3 9a y avisos-rev3 4a). Sin /design-review; el estado no cambia.
- Controles, panel de avisos con foco: ← → mueven entre los botones de la entrada seleccionada.
- Requisitos visuales, «Sin sombreado»: el agua, la lluvia y las nubes de clima no tapan esas marcas; las críticas van encima y su parte tapada lleva trazo distinto.
- pruebas.md: CA-45c (marcas bajo agua, lluvia y nubes) y CA-45d (← → entre botones) nuevos.

## Cambios en modo admin — 2026-11-26 (decisiones de las terceras revisiones, 3)
Sesión principal en modo admin. Sin /design-review; el estado no cambia.
- Controles, panel de avisos con foco: Supr, en el historial, devuelve el aviso a la lista si se puede (avisos, decisión 4a de la tercera revisión; reglas 18 y 20).
- pruebas.md: CA-27l nuevo (Supr en el historial).

## Cambio aprobado por el usuario (2026-11-29): teclas de las guías de alineación
Sesión auxiliar de la principal en modo admin (A4 de `interfaz/herramientas-de-trazado`). El estado sigue siendo aprobado.
- **Regla 19 (Trazar) y regla 15:** teclas Z, Y, K, J y Mayús (mantener) para las guías; J abre un campo de texto propio exclusivo, sin choque con 1 2 3; Esc suelta primero la guía.
- pruebas.md: CA-52.

## Cambio admin (2026-11-29): guías de alineación confirmadas por el usuario
Sesión principal en modo admin. El usuario probó `prototypes/alineacion-trazado` (PROCEED definitivo: tiempo, comprensión y ruido visual OK). La especificación no cambia: las teclas Z, Y, K, J y Mayús (reglas 15 y 19) y el campo de texto de J quedan confirmados. No había [PREGUNTA] que cerrar. El estado sigue siendo aprobado.

## Cambio admin (2026-12-01): propagación de ADR-0002
Sesión admin sin ventana. Regla 21, «Límite técnico»: el modo adaptativo ya no exige `paso_mundo_s` ≤ 4 s (excepción de tramos largos, ADR-0002 D9). Sin cambio de `estado`.
