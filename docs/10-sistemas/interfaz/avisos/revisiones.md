---
titulo: Revisiones — Avisos
sistema: interfaz/avisos
estado: borrador
fecha: 2026-11-26
relacionados:
  - docs/10-sistemas/interfaz/avisos/especificacion.md
  - docs/10-sistemas/interfaz/avisos/pruebas.md
---

# Revisiones — Avisos

## Cambio admin (2026-12-03): ADR-0020 y ADR-0021
Fuente: ADR-0021 (aprobado el 2026-12-03), «Propagaciones» y D8. De ADR-0020 nada afecta a avisos. Modo admin; `estado` sin cambios.
- Regla 6, `fallo_de_mod`: causas excepción o presupuesto de operaciones, nunca tiempo; determinista; se descartan comandos y avisos de la llamada.
- «Pendiente de arquitectura» (mods): resuelto por ADR-0021.
- Pruebas: CA-110 ajustado; CA-118 nuevo.

## Cambio admin (2026-12-03): guardado y choques del manifiesto
- Propagación de `partida/guardado` (aprobada el 2026-12-03), propuesta 9: cerrada la fila «partida/guardado (sin especificación)» en Dependencias. Decisiones del usuario; `estado` sin cambios.
- Pruebas: los criterios «diferido: `partida/guardado`» pasan a «automático (con guardado)». Sin criterios nuevos.

## Cambio admin (2026-12-03): ADR-0022, ADR-0023 y confirmaciones
Fuente: ADR-0022 (aprobado el 2026-12-03), «Propagaciones». Modo admin; `estado` sin cambios.
- Reparto simulación/presentación (Interacción con otros sistemas); visitar y descartar no son comandos.
- Identidad `AlertKey` e identificador secuencial (regla 4); F2 como predicado en la fase 6, en pasos enteros (regla 13, F2, Cadencias); F3 exacta con enteros.
- Inundaciones: hidrología publica los sitios que entran y salen; «cubrir» es por sitio; sin tope que cambie el comportamiento, 8 MB a 4 km (reglas 13 y 20).
- Guardado: vivos, huellas e inundaciones en la sección de estado; lista e historial en `presentacion`, fuera del hash (regla 20, casos límite).
- Mods: solo sus tipos, emisión en la fase 4 (reglas 3, Interacción).
- «Pendiente de arquitectura» reducido a lo que queda (ADR-0014, 0018, 0021, textos, coste).
- Pruebas: CA-111 a CA-117; CA-88 ya no depende de un ADR.

## Cambio admin (2026-11-30): revisión cruzada
Recomendada confirmada por el usuario el 2026-11-30: identidad de `fallo_de_mod` = mod y día (regla 6, pregunta 24 cerrada). Sin otros hallazgos en avisos ni criterios nuevos en `pruebas.md`. `estado` sin cambios.

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones
Fuente: propuesta 7 de `panel-del-colono.md` y propuestas 5 y 6 de `opciones-y-mods`. Modo admin; `estado` sin cambios.
- `texto_min_px`: anotado que también lo comparten el panel del colono y la lista, y las pantallas de partida (su dueño sigue siendo avisos).
- Enlaces a `partida/opciones-y-mods` (reglas 7, 10, 12 y 13): pausa automática, volumen general y de avisos, reducir movimiento y alto contraste; dependencia de opciones pasa de «sin especificación» a aprobada.
- Tipo nuevo `fallo_de_mod` (regla 6): suceso informativo con el nombre del mod, sin escalada ni pausa automática. `[PREGUNTA: aplicada la recomendada]`: identidad = el mod y el día de juego (pregunta 24).
- Pruebas: CA-110.

## Cambio admin (2026-11-30): propagación de obras hidráulicas, riego y capas
Fuente: `interfaz/capas-de-informacion`, propuesta 5. Parámetros: anotado que `texto_min_px` (dueño: avisos) lo comparte capas. Sin cambio de reglas ni de pruebas. `estado` sin cambio.

## Cambio aprobado por el usuario (2026-11-29): tercer motivo de `edificio_sin_explotacion`
Regla 6: «zona de explotación sin trabajadores» (R27; propuesta de recolección, aprobada el 2026-11-29). Estado, no predicción.

## Cambios sin revisión — 2026-11-26 (respuestas del usuario)
Sesión avisos-d1. Aplica las respuestas del usuario del 2026-11-26 a las 10 preguntas abiertas de la redacción (decisiones cerradas). No hay revisión de diseño todavía y no cambia el estado del documento.
- Pregunta 1 (opción b): solo es crítico, y solo pausa, el `camino_cortado` de un vado o una pasarela que deja colonos aislados. Reglas 6 y 21, Casos límite. Pruebas: CA-07 sin diferir.
- Pregunta 2 (opción a): `destino_inalcanzable` informativo. Regla 6. Pruebas: CA-08 lo incluye.
- Pregunta 3 (opción b): `inundacion` crítica solo si cubre algo de la colonia (camino, obra, acopio o colono). Reglas 6 y 21, Casos límite. Pruebas: CA-66 sin diferir, CA-66c nuevo.
- Pregunta 4 (cambio del usuario): un cauce cortado no se avisa nunca (el cauce no es una entidad; cortarlo puede ser una presa o el agua que se acumula al principio). Se quita `cauce_cortado` del catálogo. Las inundaciones se avisan como mucho una vez por estación: la que comparte algún sitio con otra ya avisada esa estación no se avisa; la lista se borra al cambiar de estación. Reglas 1, 6 y 13, Cadencias, Interacción, Casos límite, Dependencias, Requisitos visuales, Referencias cruzadas, Pendiente de arquitectura. Pruebas: CA-04 ampliado, CA-67 reescrito (sin aviso), CA-66a y CA-66b nuevos.
- Pregunta 5 (cambio del usuario): la isla que crea un Cortado no lleva contorno ni iconos «atrapado»; solo la señal de Cortado. Fantasía del jugador (momento de prueba), reglas 6 y 14, Casos límite. Pruebas: CA-55 reescrito y sin diferir.
- Pregunta 6 (opción a): Mayús+Tab es siempre «siguiente aviso de la colonia», también con herramienta; no cambia nada aprobado. Regla 17. Pruebas: CA-43a nuevo.
- Pregunta 7 (opción a): el historial (últimos 200) y la lista se guardan con la partida. Regla 20, Interacción, Casos límite, Dependencias, Parámetros, Pendiente de arquitectura (queda el formato, los Resueltos en espera y las inundaciones avisadas de la estación). Pruebas: CA-13a nuevo (diferido: `partida/guardado`).
- Pregunta 8 (opción a): un aviso crítico activo se puede descartar; pasa al historial, la marca sigue y no vuelve a la lista si reaparece dentro de su histéresis. Regla 18, Estados, Casos límite. Pruebas: CA-30 y CA-31 reescritos, CA-31 sin diferir.
- Pregunta 9 (opción a): los efectos seguros del plan se quedan en el plano de herramientas; no dan aviso de la colonia. Visión general, Interacción, Casos límite. Pruebas: CA-67a nuevo.
- Pregunta 10 (opción a): un mod puede declarar avisos críticos con la misma validación (señal en el mundo e histéresis). Regla 3, Pendiente de arquitectura. Pruebas: CA-01a nuevo.
- Preguntas abiertas: las diez quedan cerradas con la decisión y la fecha; no queda ninguna `[PREGUNTA]`.

Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/avisos/especificacion.md: 863597b4d12d34d9867bed3e13e50128a0d292e0
- docs/10-sistemas/interfaz/avisos/pruebas.md: a041915c0c1518b46c975fcccd06e9a3780b5347

## Cambios sin revisión — 2026-11-26 (decisiones del usuario sobre los puntos de interpretación de avisos-d1)
Sesión avisos-d2. Aplica dos decisiones cerradas del usuario sobre los puntos que dejó avisos-d1. No hay revisión de diseño y no cambia el estado del documento.
- **Cortado que no aislaba y aísla más tarde.** La isla del agua que publica caminos cuando un colono queda aislado más tarde, mientras el tramo sigue Cortado, se trata como la isla que crea un Cortado: sin contorno ni iconos «atrapado», solo la señal de Cortado. Criterio: isla del agua con algún tramo Cortado en su borde. El aviso `isla` sigue crítico y pausa por su cuenta; su punto de vista es el centro de ese tramo (el de menor identificador si hay varios). La isla del agua sin tramo Cortado sigue con contorno e iconos. Regla 6 (fila `isla`: punto de vista y señal), regla 14 (reescrita en dos puntos), regla 21 (tercer punto, desdoblado), Requisitos visuales («Lo que necesita la vista»), Casos límite (reescrito el del Cortado que aísla más tarde; nuevos: varios tramos Cortados, isla del agua sin Cortado), Preguntas abiertas (nota en la 5). Pruebas: CA-50 acotado, CA-50a, CA-55a y CA-55b nuevos.
- **Inundación que pasa a cubrir algo de la colonia.** Una inundación avisada esa estación (o activa) que solo cubría terreno y pasa a cubrir un camino, una obra, un acopio o un colono se vuelve a avisar como crítica, una sola vez por inundación y estación. Se define la identidad: registro de inundaciones avisadas de la estación, cada una con la unión de sus sitios y la marca «avisada con colonia»; «la misma» si comparte algún sitio con la unión; las que se unen se funden (unión y marca). El aviso informativo anterior termina con «pasó a crítico» y lo sustituye el crítico. Regla 6 (fila `inundacion`: cadencia, identidad y gravedad fijada en la aparición), regla 8 (excepción), regla 13 (punto de la inundación reescrito), regla 21 (tercer punto), Estados (fila nueva), Cadencias, Casos límite (reescritos los dos de la inundación; nuevos: deja de cubrir y vuelve, fusión, agua sobre terreno vacío, crítica que deja de cubrir), Pendiente de arquitectura (identidad y guardado del registro), Preguntas abiertas (nota en la 3). Pruebas: CA-66a y CA-66c reescritos; CA-66d a CA-66j nuevos (CA-66i diferido: `partida/guardado`).
- Interpretaciones propias, para que las confirme el usuario: la gravedad de una `inundacion` se fija en su aparición (la crítica que deja de cubrir algo de la colonia sigue crítica hasta su fin); el aviso informativo anterior pasa al historial con «pasó a crítico» en vez de convivir con el crítico; la isla del agua cuyo tramo Cortado vuelve a Construido pero sigue siendo isla por otro borde pasa a llevar contorno e iconos desde ese paso.

Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/avisos/especificacion.md: 31b7907a7a787f1f01b29555d4c1a010cb10a80e
- docs/10-sistemas/interfaz/avisos/pruebas.md: f04cd662e0a6875f5397cbffde83cf5109e9b2fc

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: L · Especialistas: systems-designer, qa-tester, ux-designer, world-builder; síntesis de creative-director
Bloqueos: 11 · Recomendaciones: 15 · Veredicto anterior resuelto: primera
Resumen: primera revisión independiente (sesión avisos-rev). La especificación respeta los principios del usuario (estado y no predicción, el agua no es una entidad, ningún crítico solo en un panel) y aplica bien las decisiones del 2026-11-26; los fallos están en los bordes: la identidad de la inundación y de la isla en el tiempo, los contratos con caminos y tiempo, y criterios de pruebas que no se podían comprobar. Las tres interpretaciones de avisos-d2 se preguntaron al usuario: (a) se mantiene con orden de informativo; (b) se sustituye por un aviso que escala; (c) no se sostenía físicamente y se sustituye por la herencia del aviso.
Hallazgos:
- [BLOQUEO] Regla 13: la inundación como cálculo sin definir (vecindad, si el cauce une orillas, qué es una publicación, quién publica el fin, coste en 8 km).
- [BLOQUEO] Regla 13: el registro frente a los avisos vivos (fusión con dos avisos vivos, partición, cambio de estación con aviso Activo: reglas 8 y 13 se contradecían; embalse reavisado cada estación).
- [BLOQUEO] Reglas 4, 8 y 21: identidad e identificador confundidos; tiempo enfría «por su identificador» y el reaviso compartía identidad con un aviso activo.
- [BLOQUEO] Regla 14, interpretación (c): al reabrirse el tramo la zona se une con el otro lado; quedaba contorno sin aviso activo y el contador bajaba con atrapados en el mundo.
- [BLOQUEO] Reglas 6 y 13: un tramo que se vuelve a cortar en la estación y ahora aísla no se avisaba (caminos, regla 16: una vez por estación).
- [BLOQUEO] Reglas 6, 14 y 21: caminos (aprobada) no clasifica como isla del agua la que solo tiene un tramo Cortado en su borde (en pasarelas manda el estado del tramo, no el del sitio).
- [BLOQUEO] Regla 6, «cubrir»: un colono que vadea 5 cm de Inundado o una obra trazada sobre agua disparaban una pausa crítica; vados, pasarelas y senderos sin decir.
- [BLOQUEO] Regla 17: Tab volvía a la primera entrada tras cualquier cambio de la lista; a 50x no se llegaba a la tercera.
- [BLOQUEO] Regla 18 / requisitos de interfaz: CA-30 no contaba un crítico descartado y «Carga» exigía que el contador coincidiera con el indicador de tiempo.
- [BLOQUEO] Pruebas: CA-40 falso (F1 usa tiempo real); CA-34 contradecía la regla 10; grupo sin gravedad ni posición definidas; CA-68 no reproducible sin emisores.
- [BLOQUEO] Regla 20: el historial podía expulsar un aviso descartado vivo y romper su histéresis; orden de F2 en el paso sin fijar.
- [RECOMENDADO] Regla 2: gravedad fijada en la aparición escrita solo para la inundación; generalizar.
- [RECOMENDADO] Regla 14: ficha del colono de la isla que crea un corte sin definir; señal por variante en el catálogo.
- [RECOMENDADO] Regla 10: agrupar los avisos del agua por día, no por paso.
- [RECOMENDADO] Acciones con nombre: la lista no tiene tecla (propuesta a cámara y controles); «legible» no es medible.
- [RECOMENDADO] F1: rango de `vida_lista_min_s` (0–600 frente a 10–600); «en pausa ninguna caduca» falso con `vida_lista_dias` = 0; recuento tras una segunda resolución; Δt_real al cargar.
- [RECOMENDADO] Estados: «nuevo» y «visitado» son de la entrada; falta el estado al cargar.
- [RECOMENDADO] F3: empates con coma flotante.
- [RECOMENDADO] Pruebas: fronteras por paso (CA-20, CA-23), sonido no capturable (CA-12, CA-61), juicios semánticos (CA-03, CA-04), diferido mal justificado (CA-45), menor identificador entre categorías (CA-66), coordenadas (CA-49), distancias sin magnitud (CA-52, CA-56), destellos (CA-58), idioma único (CA-62), unos 10 casos límite sin criterio.
- [RECOMENDADO] Visitado: al pedir o al llegar; historial: al aparecer o al salir de la lista.
- [RECOMENDADO] Hidrología (aprobada): no dice si una celda del cauce puede ser Inundado.
- [RECOMENDADO] Casos límite: la isla del agua puede llegar un día antes que la `inundacion` de la misma crecida.
- [RECOMENDADO] Regla 9: si una visita interrumpida cuenta como visitada.
- [RECOMENDADO] Interpretación (a): una crítica que ya no cubre nada estorba arriba de la lista.
- [RECOMENDADO] Interpretación (b): dos entradas confunden; un solo aviso que escala es más simple.
- [RECOMENDADO] Estados de pantalla vacíos (lista y historial) sin definir.
Huellas (git hash-object):
- docs/10-sistemas/interfaz/avisos/especificacion.md: 31b7907a7a787f1f01b29555d4c1a010cb10a80e
- docs/10-sistemas/interfaz/avisos/pruebas.md: f04cd662e0a6875f5397cbffde83cf5109e9b2fc
- docs/10-sistemas/logistica/caminos/especificacion.md: e0818005acd64a819922cb5562f6065f1a79a61a
- docs/10-sistemas/partida/tiempo/especificacion.md: bde5633c452f12fc73c5f3441a1c16987a1375b7
- docs/10-sistemas/agua/hidrologia/especificacion.md: 3be97988ff9e2600711f50254f0da2348822bf2b
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md: 67beacd7d2eec85a2838f080abbf6ab072eb265a
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios tras la revisión — 2026-11-26 (decisiones del usuario)
Sesión avisos-rev. Aplica las decisiones del usuario sobre los hallazgos de la revisión. No cambia el estado del documento; hace falta una re-revisión en otra sesión.
- Interpretación (a): la gravedad se fija en la aparición o la escalada y no baja, para toda variante; la crítica que ya no cumple su condición lo dice en el texto y se ordena como informativa. Reglas 2 y 11, Estados, Casos límite, Requisitos de interfaz. Pruebas: CA-07b, CA-39, CA-59, CA-66m.
- Interpretación (b), sustituida: un solo aviso que escala (misma identidad e identificador), se anuncia, se entrega a tiempo y vuelve a la lista si se había descartado; se quita «pasó a crítico». Reglas 2, 8, 13, 18 y 21, Estados. Pruebas: CA-66c, CA-66g, CA-66i.
- Interpretación (c), sustituida: la isla que sigue tras reabrirse un tramo hereda el aviso que la cubría, sin pausa, con «tramo reabierto; sigue aislada»; contorno e iconos solo si ya no le queda tramo cortado. Regla 14, Estados, Casos límite. Pruebas: CA-55c.
- «Cubrir»: solo lo que queda cubierto porque sus sitios pasan a Inundado; un colono solo si su sitio queda intransitable por el agua; sin pasarelas ni senderos. Regla 13. Pruebas: CA-66k, CA-66l.
- Embalse: al cambiar de estación, las inundaciones de aviso vivo vuelven a entrar en el registro. Regla 13, Cadencias. Pruebas: CA-66n.
- Sin vados (decisión del usuario): `camino_cortado` pasa a ser «tramo cortado por el agua» (pasarela Cortada o camino con algún sitio intransitable por el agua). Resumen, Visión general, Fantasía, reglas 1, 4, 6, 13, 14 y 21, Casos límite. Pruebas: CA-07a, CA-37, CA-55, CA-55a.
- Corte que vuelve a cortarse y ahora aísla: una única escalada a crítico por tramo y estación. Reglas 6, 13 y 21. Pruebas: CA-55d.
- Contador: los críticos de la lista y, aparte, los descartados; el indicador de tiempo usa la misma cuenta. Regla 18, Requisitos de interfaz. Pruebas: CA-30, CA-59.
- Tab: recuerda la última visitada; vuelve a la primera solo si ha aparecido o escalado un crítico; «aviso 3 de 7». Regla 17, Casos límite. Pruebas: CA-41, CA-42, CA-42a, CA-42b.
- Grupos por obra: una línea por tipo con recuento; gravedad y posición por su aviso más grave y activo. Regla 10. Pruebas: CA-34, CA-35, CA-36a.
- Historial al aparecer, con un registro aparte de avisos vivos; visitado al pedir la visita. Reglas 9, 19 y 20, Estados, Pendiente de arquitectura. Pruebas: CA-29a, CA-32, CA-46.
- Agua agrupada por tipo y día. Regla 10. Pruebas: CA-37, CA-38, CA-38a.
- Aclaraciones de la revisión sin decisión de diseño: identificador propio frente a clave de identidad (regla 4); inundación como componente de sitios Inundados, el cauce no une, fusión (sobrevive el de menor identificador) y partición (regla 13); F2 al principio del paso; vida en la lista tras segunda resolución y con `vida_lista_dias` = 0; F3 con orden fijo; estado al cargar; ficha del colono aislado por un corte; señal por variante; orden camino, obra, acopio, colono para el punto de vista de la inundación (P). Pruebas reescritas con fronteras por paso, sonido de oído, pseudo-idioma, CA-13b, CA-20a, CA-39a, CA-46a, CA-49a, CA-66o y CA-68 con registro sintético.
- Preguntas abiertas: se añaden cerradas las 11 a 22.
- Sin aplicar (para la principal o para otra sesión): estados de pantalla vacíos de la lista y el historial; tecla para la lista (cámara y controles); «legible» medible.

Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/avisos/especificacion.md: abac270b8b74fd31f510a9042e130d4adb425bbb
- docs/10-sistemas/interfaz/avisos/pruebas.md: c9da4fe3e6a7ebc6f1ff50e22c82a5e53f5cfecd

## Cambios en modo admin — 2026-11-26 (propagación de ciclo-de-luz)
Sesión principal en modo admin, con lo que deja `interfaz/ciclo-de-luz` (borrador completo, 2026-11-26, sesión luz-ds; su regla 10 y su sección Dependencias). Sin /design-review; el estado no cambia. Las huellas de la entrada anterior ya no corresponden a `especificacion.md`.
- Dependencias: la fila de `interfaz/ciclo-de-luz` deja de decir «No la lista: propuesta en el informe»; ciclo de luz ya la lista. Añade su regla 10 (marcas sin sombreado).
- Requisitos visuales («Se ven de noche») y Referencias cruzadas: citan la regla 10 de ciclo de luz: las marcas de avisos se dibujan sin sombreado y no les afectan la luz ni el tono. Sin cambios en pruebas.md.

## Cambios en modo admin — 2026-11-26 (propagación de luz-rev y clima-rev)
Sesión principal en modo admin, con la regla 10 ampliada de `interfaz/ciclo-de-luz` (luz-rev, decisiones del usuario del 2026-11-26: D2 y D3). De clima-rev no hay nada que propagar aquí. Sin /design-review; el estado no cambia.
- Requisitos visuales: las marcas de esta especificación (contorno de isla, «atrapado», «sin salida», «nadie llega») tampoco llevan niebla ni procesado de pantalla, y como son críticas se ven siempre encima: el agua, el terreno, la vegetación y los edificios no las tapan. Sustituye «por encima del agua y de la vegetación, como la marca de un tramo bajo agua de terraformación», que no es crítica.
- Interacción, Dependencias y Referencias cruzadas: la fila de `interfaz/ciclo-de-luz` recoge la ampliación. Ya estaba en la Referencia rápida y en `relacionados`.
- pruebas.md: CA-52 añade al encuadre de noche una pasarela Cortada con su señal y terreno Inundado junto a agua normal; nuevo CA-52b (siempre encima de un árbol y un edificio, e iguales a mediodía, de noche y con la luz fija).

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: L · Especialistas: systems-designer, qa-tester, ux-designer, world-builder; síntesis de creative-director
Bloqueos: 5 · Recomendaciones: 15 · Veredicto anterior resuelto: sí (9 de 11 del todo; el 2 y el 4 dejan los huecos nuevos de la fusión y de la herencia)
Resumen: segunda revisión independiente (sesión avisos-rev2, sin ventana: las decisiones quedan para el usuario en la principal). Ningún hallazgo rompe un pilar ni los principios del usuario (sin predicciones, el agua no es una entidad, marcas solo de herramienta u obra en curso); la propagación de luz-rev está bien aplicada salvo «nadie llega». Tres bloqueos tocan la identidad del aviso de inundación y de la isla heredada y conviene decidirlos juntos; dos son de teclado.
Hallazgos:
- [BLOQUEO] Regla 13, fusión: sobrevive el aviso de menor identificador sin mirar gravedad ni estado; un informativo puede absorber un crítico Activo (queda la colonia cubierta con solo un informativo) y un Cerrado puede ser el superviviente. [systems-designer, world-builder, qa-tester]
- [BLOQUEO] Regla 14 y Estados, herencia de la isla: no se dice qué clave lleva el aviso heredado; el fin del tramo lo resolvería, el fin de la isla se ignoraría y el tramo cortado en otra estación se emparejaría con él. [systems-designer]
- [BLOQUEO] Regla 13, cambio de estación: el embalse con la marca vuelve a entrar cada estación con toda su unión; una crecida futura que toque esos sitios y cubra la aldea no se avisa nunca (choca con «una vez por identidad y estación», regla 2). [world-builder; systems-designer]
- [BLOQUEO] Regla 17 frente a reglas 9 y 10: Tab recorre entradas y nunca llega al segundo aviso de un grupo; «aviso 3 de 7» cuenta entradas y el contador cuenta avisos. [ux-designer]
- [BLOQUEO] Acciones con nombre, panel con foco: Intro y Supr con condición «hay una entrada seleccionada» caen a otros niveles si no la hay (Supr retira un plano en cola; Intro termina un trazo); no se dice qué entrada queda seleccionada al tomar el foco. [ux-designer]
- [RECOMENDADO] Requisitos visuales: «nadie llega» (aviso informativo) se declara marca crítica «siempre encima»; ciclo de luz, regla 10, solo pone encima las críticas. [revisión; creative-director]
- [RECOMENDADO] Regla 11: falta dónde se ordenan los sucesos (Cerrados al aparecer) en «activos antes que resueltos». [qa-tester]
- [RECOMENDADO] Requisitos de interfaz: el anuncio del crítico no tiene duración ni apilado; «el último aviso que la causó» frente a Ctrl+Tab, que recorre todos. [ux-designer]
- [RECOMENDADO] Historial: sin orden ni forma de devolver a la lista un descarte por error. [ux-designer]
- [RECOMENDADO] Siempre encima detrás de una loma: la marca parece estar en otro sitio; CA-52b no prueba el terreno. [ux-designer]
- [RECOMENDADO] Regla 13, «cubrir» un colono: casi nunca ocurre (el rescate llega antes de la evaluación diaria); el creative-director propone mantener la decisión 14 y decirlo. [world-builder, systems-designer]
- [RECOMENDADO] Reglas 6 y 14: dos tramos que juntos aíslan una zona; cuál es crítico y cuál hereda. [world-builder]
- [RECOMENDADO] Regla 13: orden de varias inundaciones nuevas de una evaluación (decide sus identificadores). [world-builder]
- [RECOMENDADO] Regla 20 y Pendiente de arquitectura: el registro de la estación decide avisos y pausas, pero el diseño solo dice que se guardan la lista y el historial. [world-builder]
- [RECOMENDADO] Estados: falta la vuelta de un crítico ordenado como informativo que vuelve a cumplir su condición. [systems-designer]
- [RECOMENDADO] Regla 13: dos islas de la misma obra en Resuelto en espera y una nueva que comparte sitios con las dos. [systems-designer]
- [RECOMENDADO] Regla 14: punto de vista tras la herencia si la isla sigue por escalones, sin agua en su borde. [systems-designer]
- [RECOMENDADO] Casos límite: corte crítico e inundación crítica del mismo camino en pasos distintos del mismo día dan dos pausas; el agua de tormenta en una hondonada no da aviso. [world-builder]
- [RECOMENDADO] Pruebas: requisitos sin criterio (descartar resueltos, filtro del historial, teclas del panel, aviso de la pausa junto a los controles, escalada que reinicia Tab, grupo del agua mixto, inundación y corte en el mismo paso); CA-36a y visitas repetidas sin vía. [qa-tester]
- [RECOMENDADO] Sin aplicar desde la primera revisión: estados vacíos de lista e historial; «legible» medible. [ux-designer]
- [MENOR] Pendiente de arquitectura: el registro de tramos avisados se describe en avisos y en caminos (dueño: caminos). La palabra «crítico» en un crítico ordenado como informativo. CA-52b: «mismo contraste» debe ser «mismos valores de píxel de la marca». CA-52b sin CA-52a; CA-04 repite a CA-03. [systems-designer, ux-designer, qa-tester]
Correcciones evidentes aplicadas en esta sesión (sin cambio de diseño):
- Cambios sin commit de una ejecución anterior cortada: verificados contra caminos, tiempo, cámara y controles e hidrología, todos ciertos; se conservan (reglas 4, 6, 8, 13, 14 y 21, Interacción, Acciones con nombre, Dependencias).
- Referencias cruzadas de cámara y controles (Ctrl+Tab, º, Mayús+º, contexto 5); preguntas 13 y 17: «propagada a caminos».
- F2: con 0, el aviso se cierra al principio del paso siguiente, no en el mismo (la regla 13 evalúa F2 al principio del paso).
- Regla 6 (`inundacion`) y regla 13: «la misma» y el fin del estado se miden con la unión de sitios, como dice la regla 13 (Identidad, Partición).
- Regla 10: el rótulo del grupo del agua es «Agua: 5 caminos cortados», no «Crecida» (hidrología: no hay avisos de crecida).
- Pruebas: CA-45, CA-55a, CA-55c y CA-55d dejan de estar diferidos; CA-01a, CA-10, CA-11a, CA-19, CA-30, CA-37 (orden de la regla 11), CA-40, CA-49a, CA-52, CA-60, CA-66k («transitables») y CA-68 reescritos medibles; `destaque_nuevo_s` = 3 en Valores.
Huellas (git hash-object):
- docs/10-sistemas/interfaz/avisos/especificacion.md: da0b99d689d01d81d9c14708b3935e04a19b1d78
- docs/10-sistemas/interfaz/avisos/pruebas.md: 880f089b2f90f87779d76e2425fe7c9f2bb0c10a
- docs/10-sistemas/logistica/caminos/especificacion.md: f709d188b495bccc22817ead13bc2af1bdf61068
- docs/10-sistemas/partida/tiempo/especificacion.md: e6010dc8060d3635a2945af981c94d0704425e78
- docs/10-sistemas/agua/hidrologia/especificacion.md: 6d2bfea51cd179422d5f857a02d6d0be64dc0665
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 05894283d0eab3b4f36f689efaba2e9a218e5b44
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2e6fe4f6ff2c7dfc4bdc698bbea4238c04a2f4bb
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisiones del usuario aplicadas — 2026-11-26 (tras la segunda revisión)
Sesión aplicar-rev2, sin ventana. El usuario eligió la opción recomendada en las catorce decisiones, con todos los desempates de la decisión 4 tal como los proponía el informe, y pidió que esta sesión aplicara también los pendientes menores (14a). El estado no cambia.
- **1(a) Fusión:** sobrevive el aviso vivo más grave; si empatan, el de menor identificador; los Cerrados solo aportan sitios y marca (regla 13, Estados, casos límite). CA-69.
- **2(a) Herencia:** el aviso conserva su identificador y su clave pasa a ser la de la isla; el tramo queda libre (regla 14, Estados, casos límite). CA-70.
- **3(a) Embalse:** vuelve a entrar sin la marca y solo con los sitios que siguen Inundados (regla 13, casos límite). CA-66n y CA-68 ajustados.
- **4 Desempates:** dos tramos (regla 6; CA-71); inundaciones nuevas por menor índice de sitio (regla 13; CA-72); crítico ordenado como informativo que vuelve (regla 2, Estados; CA-73); dos islas en espera (regla 13; CA-74); isla heredada sin agua con F3 (regla 14; CA-75); corte e inundación críticos del mismo camino en pasos distintos del mismo día, dos pausas, y se dice así (regla 6; CA-76).
- **5(a) «Cubrir» un colono:** se mantiene la decisión 14, con la nota de que es raro (regla 13). CA-89.
- **6(a) «Nadie llega»:** marca no crítica, con oclusión del terreno, la vegetación y los edificios; se ve de noche (regla 16, requisitos visuales). CA-56.
- **Propagación de ciclo de luz 4(a):** el agua nunca tapa ninguna marca; se quita «sí queda tapada» de los requisitos visuales (Interacción, Dependencias, Referencias cruzadas). CA-52b.
- **7(a) Tab:** recorre avisos, también dentro de los grupos; la posición cuenta avisos (reglas 11 y 17, casos límite). CA-41 a CA-43a ajustados; CA-77 y CA-85.
- **8(a) Panel con foco:** al tomar el foco, la última visitada o la primera; Intro y Supr nunca pasan a otros controles (regla 17, Acciones con nombre). CA-78.
- **9(a) Anuncio:** uno solo agrupado, con `destaque_critico_s` (nuevo, 6 s provisional) (requisitos de interfaz, Parámetros). CA-61 reescrito.
- **10(a) Historial:** del más reciente al más antiguo, con «devolver a la lista» (reglas 18 y 20, Estados de la entrada). CA-79.
- **11(a) Marca detrás de una loma:** la parte tapada, con otro trazo (requisitos visuales). CA-52b y CA-90.
- **12(a) Sucesos:** se ordenan como activos mientras están en la lista (regla 11). CA-80.
- **13(a) Registro de la estación:** se guarda; formato y tope, ADR y spike R-04 (regla 20, Pendiente de arquitectura). CA-88.
- **14(a) Pendientes menores:** estados vacíos de la lista y el historial (CA-81); «legible» con `texto_min_px` (nuevo, lo fija el ux-designer) y contraste 4,5:1 (CA-86); «crítico» en el crítico ordenado como informativo (CA-87); avisos de la pausa junto a los controles, todos sus causantes (CA-84); descartar resueltos (CA-82); filtro del historial (CA-83); escalada que reinicia Tab (CA-42a); vía de las visitas repetidas (CA-09, CA-34, CA-37); CA-04 deja de repetir a CA-03; el registro de tramos avisados es de caminos (Pendiente de arquitectura). No se aplica «el agua de tormenta en una hondonada no da aviso» (casos límite): con hidrología, ese agua puede ser Inundado y dar un aviso informativo; queda para la tercera revisión.
- **Pregunta nueva 23:** embalse con aviso ya crítico que en la estación nueva vuelve a cubrir algo de la colonia: escalada con anuncio y entrega, o solo vuelta a ordenarse como crítico. No se decide aquí.

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: L · Especialistas: systems-designer, qa-tester, ux-designer, world-builder; síntesis de creative-director
Bloqueos: 7 · Recomendaciones: 15 · Veredicto anterior resuelto: sí (los 5 bloqueos de la segunda revisión, en lo esencial; dejan huecos nuevos en el cambio de estación y en el panel con foco)
Resumen: tercera revisión independiente (sesión avisos-rev3, sin ventana: las decisiones quedan para el usuario en la principal). Ningún hallazgo rompe un pilar ni los principios del usuario, y no hace falta replantear el diseño. Lo que falta está en tres sitios: qué pasa con un aviso vivo al cambiar de estación (con la pregunta 23, abierta y sin aplazar), el doble aviso de una misma isla, y el modelo de la lista con foco (selección, grupos y contador).
Hallazgos:
- [BLOQUEO] Pregunta 23 abierta y sin aplazar (regla 13, Cambio de estación). Por sí sola impide APPROVED. [revisión; creative-director]
- [BLOQUEO] Regla 13, Cambio de estación: un aviso de inundación en Resuelto en espera no tiene sitios Inundados y vuelve a entrar con la unión vacía; si el agua vuelve dentro de F2 en la estación nueva, aparición nueva y pausa, con dos entradas para la misma agua. [world-builder, systems-designer]
- [BLOQUEO] Reglas 2, 14 y 21 con caminos (regla 8): un `camino_cortado` crítico que se ordena como informativo porque sus colonos cambian de destino, y la isla que reaparece con el tramo aún cortado, dan a la vez la vuelta a crítico y un aviso `isla` con otra clave que pausa: dos avisos por un suceso. Tampoco se dice si F2 empareja el aviso heredado (tipo `camino_cortado`, clave de isla) con una isla que reaparece. [world-builder, systems-designer]
- [BLOQUEO] Regla 17, panel con foco: la selección mientras la lista cambia (aparece un crítico arriba o caduca la seleccionada) y la que queda tras Supr; Supr puede descartar otro aviso. [ux-designer; systems-designer lo da como recomendado; el creative-director lo desempata como bloqueo]
- [BLOQUEO] Reglas 10, 17 y 18: Intro y Supr sobre un grupo (cada aviso se descarta por su cuenta, pero ↑ ↓ solo llegan a entradas; Intro lleva a la obra y Tab al primer aviso); qué entrada se selecciona al tomar el foco si lo último visitado es un aviso de un grupo. [ux-designer; systems-designer; desempate del creative-director]
- [BLOQUEO] Requisitos de interfaz, contador plegado: un crítico resuelto en la lista no cuenta en ninguno de los dos números, y «aviso i de N» dice contar como el contador. [ux-designer, systems-designer, qa-tester]
- [BLOQUEO] Reglas 2 y 13, «cubrir»: se define como suceso (sitios que pasan a Inundado) y se usa como estado («ya no cubre», «vuelve a cubrir»). [systems-designer]
- [RECOMENDADO] Regla 11: un aviso escalado se ordena por su paso de aparición antiguo; el que acaba de pausar queda por debajo de críticos más recientes y el anuncio y Tab empiezan por otro. [systems-designer]
- [RECOMENDADO] Reglas 10 y 11: un grupo con su crítico resuelto se ordena como informativo activo (CA-36a), pero un crítico resuelto suelto va antes que los informativos activos (CA-39). [qa-tester]
- [RECOMENDADO] Regla 10: la visita del grupo con isla (¿la isla dos veces?); requisitos de interfaz: los causantes de la pausa «siguen hasta que se visitan» (¿uno o todos?). [qa-tester]
- [RECOMENDADO] Regla 6, isla del agua sin tramo cortado: «el sitio intransitable más cercano a la isla» sin punto de medida ni desempate (de caminos, aprobada). [systems-designer]
- [RECOMENDADO] Regla 6, dos tramos que juntos aíslan: caminos (regla 16) reavisa «la primera vez que su corte aísla» por tramo; el de mayor identificador también se reavisa y gasta su marca. Propagación a caminos. [systems-designer]
- [RECOMENDADO] Historial con foco (cámara y controles: el nivel 5 es «lista o historial»): Intro, Supr y «devolver a la lista» sin tecla; cuál tiene el foco con los dos abiertos. «Nuevo» por entrada en un grupo. Controles sin tecla (ficha, descartar resueltos, filtro). [ux-designer]
- [RECOMENDADO] Huecos del tipo de la pregunta 23: un `camino_cortado` vivo que caminos reavisa como el primero de la estación que aísla lo absorbe F2 sin anuncio; en general, F2 absorbe cualquier reaviso de estación nueva. Ampliar la 23 a «aviso vivo al cambiar de estación». [systems-designer, world-builder]
- [RECOMENDADO] Hondonada conectada con el río por una rambla con lámina visible: según hidrología (aprobada) puede ser Inundado metros por encima del río y dar un aviso crítico. [world-builder]
- [RECOMENDADO] Fusión con la marca de un aviso Cerrado y un superviviente vivo informativo: no escala aunque luego cubra un camino; la gravedad que se ve no coincide con «crítico si cubre». [world-builder]
- [RECOMENDADO] Regla 13: varias publicaciones de una evaluación que coinciden con la misma inundación avisada; su orden decide el punto de vista tras escalar. Extender «por su menor índice de sitio». [systems-designer]
- [RECOMENDADO] Cadencias y `partida/tiempo`, regla 12: decir que el reinicio del registro va después de la evaluación de Inundado del paso que cierra la estación. [systems-designer]
- [RECOMENDADO] Pruebas, reglas sin criterio: resalte de los colonos del `camino_cortado` crítico (regla 14), F1 tras una segunda resolución (regla 19), estación por el inicio del paso (regla 13), «no ha pausado: opción desactivada» (regla 21), fichas del colono y del destino, ayuda al pasar el cursor, panel que no tapa los controles de tiempo, visita de un grupo sin isla. [qa-tester]
- [RECOMENDADO] CA-61: el cuarto crítico, en otro paso, da una segunda petición de sonido, y el anuncio lleva su texto (es el primero de la regla 11). [qa-tester]
- [RECOMENDADO] CA-86 queda diferido hasta que el ux-designer fije `texto_min_px`. [qa-tester]
- [MENOR] «isla · N atrapados» con N = 0 y formas de plural; agregación de los iconos «atrapado» a distancia; Ctrl+Supr, Ctrl+Intro y Mayús+Supr llegan a la herramienta con el panel con foco (basta un caso límite); `rescate_fallido` con identidad por paso (F2 no empareja nunca y no se dice cuándo termina); el historial pasa del tope si los vivos o los de la lista superan `historial_max_avisos`; un superviviente descartado de una fusión deja el crítico absorbido solo como «descartado»; Tab: «el que ahora ocupa su lugar» si el último visitado vino del historial; filas `camino_cortado` e `isla` de la regla 6: remitir a la regla 14 para la clave tras la herencia; F2 con un emisor diario (ejemplo). [ux-designer, systems-designer, world-builder]
Desacuerdo entre especialistas: en «cubrir», el systems-designer recomienda «lo que quedó cubierto al pasar a Inundado y sigue Inundado» y el creative-director «cualquier cosa de la colonia sobre sitios Inundados, cada paso». La revisión recomienda la primera: la segunda haría que un colono que entra a pie en agua, o una obra trazada sobre ella, contaran como cubiertos, y eso reabre la decisión 14 del usuario.
Correcciones evidentes aplicadas en esta sesión (sin cambio de diseño):
- Cadencias: las inundaciones de aviso vivo vuelven a entrar «sin la marca y solo con los sitios que siguen Inundados», como dice la regla 13 (decía «con su marca»).
- Casos límite, «Si la lista cambia entre dos Tab»: «aviso» en vez de «entrada» (Tab recorre avisos, regla 17).
- Dependencias, `partida/tiempo`: sus Dependencias ya listan avisos como especificada (decía «aún dice sin especificación»).
- Interacción y Dependencias, `partida/guardado`: añaden los avisos vivos y el registro de inundaciones de la estación, que la regla 20 ya guarda.
- Regla 21: la inundación cuyo aviso ya estaba Cerrado aparece crítica, no escala (regla 13).
- Regla 14: «intransitable por agua sobre el terreno» en vez de «por inundación de terreno» (en caminos, intransitable va por la profundidad del agua, no por el estado Inundado).
- Estados, fila «— → Activo»: la excepción de `inundacion` de la regla 13 («Sin aviso»).
- Casos límite: el agua de tormenta en una hondonada no conectada con el cauce no es Inundado (hidrología, regla 14) y no da aviso. Cierra el pendiente de la 14a; el caso de la rambla queda como recomendación.
- Pruebas: CA-32 (el más antiguo, fuera de la lista), CA-35 (antes de que salgan por F1), CA-42 (el que antes era el tercero), CA-43a (avisos, no entradas), CA-53 (grosor y etiqueta medibles), CA-55d (sin aviso `isla`), CA-64 (solo emite terraformación; paso de aparición), CA-66f (los dos avisos Activos), CA-66n (cuando sus sitios vuelven a pasar a Inundado), CA-77 (gravedades y «1 crítico · 4 avisos»), CA-80 (el resuelto es informativo), CA-82 (tipos distintos en el grupo), CA-86 (diferido hasta fijar `texto_min_px`).
Huellas (git hash-object; especificación y pruebas tras las correcciones evidentes):
- docs/10-sistemas/interfaz/avisos/especificacion.md: 4d1cd5dc34b23b06500fa7d399d9cf875ebefd60
- docs/10-sistemas/interfaz/avisos/pruebas.md: fa8ed02c3d223bf0cc185123072f498e224b1eaa
- docs/10-sistemas/logistica/caminos/especificacion.md: b65d178498137cf8bb7d6baad4ea02907d5f4074
- docs/10-sistemas/partida/tiempo/especificacion.md: 8439c6ecb02b25e1537715617aa44e88e3e5d7b1
- docs/10-sistemas/agua/hidrologia/especificacion.md: 7ee1758ef66b1d11a3e8f835307364ec2a56d828
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 05894283d0eab3b4f36f689efaba2e9a218e5b44
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 699013d2deb22e2b895a67afbc23516cf305773e
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisiones del usuario aplicadas — 2026-11-26 (tras la tercera revisión)
Sesión aplicar-rev3. El usuario eligió la opción recomendada en todas las decisiones, con el desempate del creative-director en la 10. El documento sigue en borrador y no cambia de estado.
1. **Aviso vivo al cambiar de estación (1a).** Un aviso en Resuelto en espera vuelve a entrar sin la marca y con los sitios de su última publicación hasta que F2 lo cierre; si una crecida de la estación nueva vuelve a cubrir algo de la colonia, se anuncia, se entrega a tiempo y puede pausar como una escalada; vale también para el `camino_cortado` vivo. Regla 2 y regla 13 (cambio de estación); casos límite; pregunta 23 «Resuelta»; CA-66n y CA-91.
2. **Doble aviso por la misma isla (2a).** Mientras viva su `camino_cortado`, la isla cuenta como ya avisada y al reaparecer solo vuelve a ordenarse como crítica; el aviso heredado se empareja como isla. Regla 6; CA-92. Propuesta a caminos.
3. **Panel con foco (3a).** La selección sigue al aviso; ↑ y ↓ entran en las líneas de un grupo desplegado; Supr actúa sobre la línea o sobre el grupo en la cabecera; al tomar el foco se selecciona la entrada que contiene el último aviso visitado. Regla 17; CA-78, CA-94 y CA-95.
4. **Historial con foco (4a).** El foco lo tiene el último panel abierto; Supr devuelve el aviso a la lista; «nuevo» por línea; ←/→ entre los botones de la entrada (propuesta a cámara y controles). Regla 17 y requisitos de interfaz; CA-96.
5. **Contador (5a).** El segundo número cuenta todo lo que no es crítico activo, también los resueltos, y N es la suma. Requisitos de interfaz; CA-77 y CA-97.
6. **«Cubrir» (6a).** Lo que quedó cubierto al pasar a Inundado y sigue Inundado. Regla 13; CA-98.
7. **Orden (7a).** Un aviso escalado se ordena por su escalada; un grupo con su crítico resuelto se ordena como un crítico resuelto suelto. Reglas 10 y 11; CA-36a y CA-99.
8. **Dos tramos que juntos aíslan (8a).** Solo se reavisa el tramo cuyo corte completa el aislamiento y solo ese gasta su marca. Regla 6; CA-93. Propuesta a caminos.
9. **Punto de vista de la isla del agua sin tramo cortado (9a).** Se mide desde el punto de F3 y, si empatan, el de menor índice. Regla 6; CA-100. Propuesta a caminos.
10. **Charca conectada con el río por una rambla (10a, creative-director).** Se acepta y es un caso límite; no se propone nada a hidrología. Regla 13; casos límite; CA-101.
11. **Visita del grupo y causantes de la pausa (11a).** La isla se visita una sola vez; cada causante sigue junto a los controles hasta que se visita. Regla 10, regla 17 y requisitos de interfaz; CA-84 y CA-102.
12. **Menores (sí).** Aplicados: con N = 0 se oculta la etiqueta de la isla y los plurales se traducen; los iconos «atrapado» se agregan a distancia; caso límite de Ctrl+Supr, Ctrl+Intro y Mayús+Supr con el panel con foco; fin del `rescate_fallido`; tope del historial cuando los vivos lo superan; reinicio de la estación después de la evaluación de Inundado; orden por menor índice de sitio para las publicaciones de una evaluación; criterios nuevos (CA-91 a CA-105, incluida la lluvia y las nubes que no tapan marcas, propagación de ciclo de luz y clima). No aplicados (el informe no daba recomendación concreta, quedan como menores sin tocar): Tab cuando el último visitado vino del historial; un superviviente descartado de una fusión; remitir a la regla 14 para la clave tras la herencia; F2 con un emisor diario (ejemplo); y los criterios sin cubrir de la lista de recomendados salvo los listados (resalte de colonos del crítico, F1 tras segunda resolución, ayuda al pasar el cursor, panel que no tapa controles de tiempo, visita de un grupo sin isla).
Preguntas abiertas en la especificación: ninguna.
Para la sesión admin (documentos aprobados): caminos (reglas 8 y 16: isla que cuenta como ya avisada mientras viva su `camino_cortado`; reavisar solo el tramo que completa el aislamiento; punto de medida y desempate de la isla del agua sin tramo cortado); `interfaz/camara-y-controles` (←/→ entre botones del historial; Supr en el historial; «el agua, la lluvia y las nubes no tapan ninguna marca»); `interfaz/herramientas-de-trazado` (línea 582: «nadie llega» no es crítica); y `partida/tiempo` (regla 12: el reinicio del registro de avisos va después de la evaluación de Inundado).

## Revisión ligera — 2026-11-26 — Verdict: APPROVED
Modo: lean (re-revisión ligera por decisión del usuario del 2026-11-26) · Sesión avisos-rev4, sin ventana · Revisor único: lectura directa de la especificación, pruebas y las aprobadas de las que depende (sin especialistas: no hacía falta). El estado sigue en `borrador`: lo decide el usuario.
Bloqueos: 0 · Recomendaciones menores: 4 · Veredicto anterior resuelto: sí (7 de 7)
Resumen: los siete bloqueos de la tercera revisión están resueltos y coherentes entre sí. La pregunta 23 está cerrada y aplicada en regla 2, regla 13 (cambio de estación), Estados, casos límite, CA-66n y CA-91; el aviso en Resuelto en espera entra sin marca y con los sitios de su última publicación; la isla y su `camino_cortado` por el mismo corte se resuelven en la regla 6 y CA-92; el modelo del panel con foco (selección que sigue al aviso, grupos, historial) está en la regla 17, CA-94 a CA-96; el contador y «aviso i de N» usan la misma cuenta (CA-77, CA-97: «1 crítico · 4 avisos», N = 5; con 1 + 4 = 5); «cubrir» es un estado (CA-98).
Comprobaciones hechas:
- Cifras: F1 (480 s a 1x, 9,6 s y 60 s reales a 50x, 96 s a 5x) cuadra con el día de 240 s de `partida/tiempo`; F2 (12 h, 25 h), F3 (centro 14; 16, 4, 36), CA-61 (6 s; 5,9 y 6,1 s; cuarto crítico a los 4 s hasta los 10 s), CA-77 y CA-97.
- Aprobadas: caminos (CA-87 a CA-90 y regla 8, ya con la isla y el tramo que completa el aislamiento y el punto de F3), tiempo (regla 12, reinicio tras la evaluación de Inundado), cámara y controles (←/→ en el panel con foco; CA-45c, CA-45d), hidrología y herramientas (marcas sin tapar, «nadie llega» no crítica) coinciden con avisos. Ciclo de luz (borrador) también.
Corrección evidente aplicada: regla 17 (historial con foco) y CA-96 decían que ←/→ eran una propuesta a cámara y controles; ya están asignadas en su contexto 5.
Recomendaciones menores (para la historia correspondiente):
- [MENOR] Camara y controles, contexto 5: dice «Supr: descartarla»; en el historial Supr devuelve el aviso a la lista (regla 17). Para la sesión admin: una línea en esa tabla.
- [MENOR] Regla 17, Tab: no dice qué hace si el último visitado vino del historial y no está en la lista (queda el «aviso que ocupa su lugar» sin sentido); definirlo en la historia de la lista.
- [MENOR] Sin criterio propio todavía: resalte de los colonos del `camino_cortado` crítico, F1 tras una segunda resolución, ayuda al pasar el cursor, panel que no tapa los controles de tiempo y visita de un grupo sin isla (ya anotados en aplicar-rev3).
- [MENOR] Fusión con un superviviente descartado: el crítico absorbido queda solo como «descartado»; fijarlo al implementar la regla 13.
Huellas (git hash-object, tras la corrección):
- docs/10-sistemas/interfaz/avisos/especificacion.md: be8d0348ffa2fdc5964fe6a8021bcd8ff0f73449
- docs/10-sistemas/interfaz/avisos/pruebas.md: 00549bb99f86086973714cc674f4c18ca2e7ec01
- docs/10-sistemas/logistica/caminos/especificacion.md: 7abe2fdf28d3d333736cb1a0221b6483e0428b76
- docs/10-sistemas/partida/tiempo/especificacion.md: e659bacf6a0b0924a43d53bccce063f1c02e0de4
- docs/10-sistemas/agua/hidrologia/especificacion.md: ac4de2bf19d74909cbb41d0de2ef3b58e57d5ebb
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 1065a047e4f3e51e7ecab2b08b39141e86ad5db8
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 885d29cb5df146727dd7a902ce089f333661f288

## Aprobación del usuario — 2026-11-26 (tras la comprobación ligera)
- La comprobación ligera dio APPROVED (sin bloqueos). El usuario aprueba la especificación (estado: aprobado). Su `pruebas.md` sigue en borrador, como en caminos y generación.
- Quedan para la historia de la lista: Tab cuando el último aviso visitado vino del historial, el superviviente descartado de una fusión y los requisitos sin criterio de prueba (ver el registro de la comprobación ligera).
- Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin.

## Cambio aprobado por el usuario (2026-11-27)
Sesión principal en modo admin, consecuencia de las decisiones del usuario («recomendadas en todas») sobre los borradores de `construccion/obras` (pregunta 5) y `colonos/necesidades` (pregunta 11). Sin /design-review; el estado sigue siendo aprobado.
- Catálogo (regla 6): dos tipos nuevos de `colonos/necesidades`, tal como los define su regla 24: `colono_en_carencia` (estado, crítico, con icono con texto sobre cada colono afectado) y `sin_existencias` (estado, informativo).
- Regla 6, «Emisores sin aviso propio»: `construccion/obras` no emite avisos en el MVP; no hay aviso por falta de refugio.
- Regla 7 y Dependencias: necesidades pasa de emisor futuro a emisor del catálogo; obras figura sin aviso propio.
- Por qué: lo proponían las dos especificaciones nuevas y el usuario aprobó las opciones recomendadas.

## Cambio aprobado por el usuario (2026-11-27), decisiones de la propagación de zonas, obras y necesidades
Sesión principal en modo admin, decisión del usuario del 2026-11-27. Sin /design-review; el estado sigue siendo aprobado.
- Confirmado: `colono_en_carencia` y `sin_existencias` usan la regla 13 general (repetición e histéresis), sin cadencia propia.
- pruebas.md: CA-106 (`colono_en_carencia`) y CA-107 (`sin_existencias`).

## Cambio aprobado por el usuario (2026-11-27): modelo de zonas urbanas, explotación y trabajadores
Sesión auxiliar de la principal en modo admin, decisión 7 del usuario sobre `propuesta-modelo-de-trabajo.md`. Sin /design-review; el estado sigue siendo aprobado.
- Catálogo (regla 6): tipo nuevo `edificio_sin_explotacion` (estado, informativo, un aviso por edificio): un edificio de trabajadores sin zona de explotación o con la explotación agotada, con genéricos en ocio. Estado, nunca predicción. La gravedad informativa es (P): el usuario no la fijó.
- Dependencias: `produccion/zonas` pasa a emisor del catálogo.
- pruebas.md: CA-108 (colocado antes de CA-107 por proximidad temática; sin renumerar).

## Cambio aprobado por el usuario (2026-11-28): segunda ronda del modelo de trabajo
Sesión auxiliar de la principal en modo admin, Q4 de la segunda ronda. El estado sigue siendo aprobado.
- Catálogo (regla 6): `edificio_sin_explotacion` con dos motivos (sin zona de explotación, zona agotada), informativo, sin pausa, agrupado por día; se quita la marca (P) de la gravedad.

## Cambio aprobado por el usuario (2026-11-29): aviso de colono fallecido
Sesión auxiliar de la principal en modo admin (decisión de ciclo de vida). El estado sigue siendo aprobado.
- Catálogo (regla 6): tipo nuevo `colono_fallecido` (suceso, informativo, sin pausa, agrupado por día). Dependencias: `colonos/ciclo-de-vida` pasa a emisor.
- pruebas.md: CA-109.
