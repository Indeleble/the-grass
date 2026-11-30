---
titulo: Registro de revisiones — Ciclo de luz
sistema: interfaz/ciclo-de-luz
estado: borrador
fecha: 2026-11-26
relacionados: [./especificacion.md, ./pruebas.md]
---

# Registro de revisiones — Ciclo de luz

## Cambio admin (2026-11-30): propagación de obras hidráulicas, riego y capas
Fuente: `interfaz/capas-de-informacion`, propuesta 4. Regla 10: nuevo punto «Capas de información» (relleno, leyenda y cuadro del cursor con luminosidad propia). Prueba por captura CA-89. `estado` sin cambio.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Decisión del usuario (fuente: `partida/tiempo/propuesta-tiempo-observable.md`). Aplicado en modo admin; `estado` sin cambios. La luz sigue la hora (×1): no cambia ninguna regla. Solo cambian las cifras que dependen de `duracion_dia_real_s` 240 → 600:
- F2: ω_1x máximo 0,553°/s (antes 1,38); a 5x, 3°/s (el sol ya no se queda atrás a 5x) y a 50x, 30°/s. Con tope 1°/s los datos propuestos ya validan (con 0,5 se rechazan).
- Tránsito de vuelta a 1x, como mucho ~38 s (antes 42); caso 6: 26 s; caso 7: 35 s; caso 9: la hora alcanza al sol en menos de 18 s (antes 6 s); caso 19: el tránsito termina a los ~18 s porque la hora sigue de noche (06:11) cuando el sol llega a la puesta.
- Caso 21 (espera en poniente a 1x): hasta ~432 s (antes 173 s). **Efecto a vigilar:** 7 minutos sin luz directa ni sombras; `[PREGUNTA: aplicada la recomendada]` (pregunta 0).
- Caso 2 (50x): día de 12 s (antes 4,8); sombras 19,1–31,1 s, en régimen 24 s. F3: a 50x el filtro de 0,3 s retrasa 0,6 h de mundo (antes 1,5 h) y conserva el 98,8 % de la componente diaria; la noche dura 4 s reales a 50x (antes 1,6 s), así que el parpadeo a 50x mejora.
- Pasos por segundo a 1x de día: 1,3 a 2,2 (antes 3,3 a 5,5).
- Pruebas: recalculados CA-76, CA-82, CA-86 y el caso de las 14:27. **Pendiente** (technical-artist): el porcentaje de noche y la amplitud con la curva real a 50x (CA-52) y la captura del amanecer a 50x.
- La descripción (§5 D18) dice aún «4 minutos»; la edita el usuario.

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: systems-designer, qa-tester, ux-designer, technical-artist, creative-director (síntesis)
Bloqueos: 5 · Recomendaciones: 22 · Veredicto anterior resuelto: primera
Resumen: El diseño de base se sostiene: curva con suelo, filtro, sol con tope y solo hacia delante, luz fija con tránsito. Pero la salida y la puesta caen a mitad de rampa, así que hay luz de día con el sol bajo el horizonte y el salto de poniente a levante se ve. La regla 10 no cubre todas las señales críticas, y dos criterios fallarían con una implementación correcta. El usuario decidió D1–D5 y pidió revisar en esta misma sesión (luz-rev).
Hallazgos:
- [BLOQUEO] Regla 7, CA-41d, CA-41e: con la curva propuesta (salida 06:45 y puesta 19:30, curva 0,5), el objetivo es > 0 con el sol que se ve bajo el horizonte entre 19:30 y 22:00 y entre 06:00 y 06:45.
- [BLOQUEO] Regla 6.3 y caso 2: el salto de poniente a levante se ve (luz 0,55 a las 19:30; sombras rasantes con luz plena en la espera a 50x).
- [BLOQUEO] Regla 10: no cubre las señales críticas del mundo que no dibujan avisos ni herramientas (Cortado, Inundado) ni lo de interfaz dibujado en el mundo.
- [BLOQUEO] CA-62: F3 solo es independiente de los fps con el objetivo constante; en una rampa a 50x la diferencia ronda un 2,5–4 %.
- [BLOQUEO] CA-41: el control negativo (diente de ±0,15) queda por debajo de 0,1 tras el filtro y no se detecta.
- [RECOMENDADO] Render: reparto de L entre luz directa, ambiente y cielo; cielo, niebla y ambiente que siguen a la luz; el tono como color de luz, no como filtro de pantalla; marcas sin niebla ni postproceso; elevación mínima de sombra; agua de noche que no dependa solo del reflejo.
- [RECOMENDADO] Curva y tono: interpolación lineal y cíclica; tono por hora normalizado, filtrado y con la misma hora que la luz; h(θ) mod 24.
- [RECOMENDADO] F4: escalón del fin del tránsito por «los dos de noche»; el 0,5 del enfriamiento como margen, no como cuenta; ventana definida; validar que las rampas caen en franjas de peso 1.
- [RECOMENDADO] Pruebas: dividir CA-41b, CA-42 y CA-58; CA-41f «exactamente 5»; CA-41c con contador sobre la captura; CA-50 en rampas; faltan criterios de la tabla de estados, enfriamiento en interfaz, caso 13, regla 12 y exposición fija.
- [RECOMENDADO] Interfaz: «se aplica al reanudar» en pausa; la ayuda avisa de la noche del tránsito; el enfriamiento ignora la pulsación sin deshabilitar la casilla.
- [RECOMENDADO] Dependencias: la fila de herramientas-de-trazado está desfasada (ya lista el ciclo de luz).
- [MENOR] Caso 6: 15:06, no 14:40. Caso 2: entre 21 y 26 s. Tránsito de vuelta: hasta unos 42 s. Caso 11 frente a la regla 9 (D4).
Decisiones del usuario (2026-11-26): D1 atenuar la luz directa cerca del horizonte; D2 ampliar la regla 10 a todo lo crítico y a la interfaz en el mundo; D3 marcas críticas siempre encima; D4 Fija también en Detenido; D5 cargar y avisar si el guardado no pasa F2.
Huellas (git hash-object):
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 427b14e49d20ffc4fed276c335aa6ed6c530c034
- docs/10-sistemas/interfaz/ciclo-de-luz/pruebas.md: 7524134edf3e1edcb4ed56df34d59e19310bfe1a
- docs/10-sistemas/partida/tiempo/especificacion.md: e6010dc8060d3635a2945af981c94d0704425e78
- docs/10-sistemas/interfaz/avisos/especificacion.md: b7563e806b2735c84b64780adb9b0a55a395eeaa
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 8330f9ac39507749a9f8af14d8b29f4974e501be
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 6ce27b09dc87f1f509e0e09b6ff45e3e25a4a0b5
- docs/10-sistemas/agua/hidrologia/especificacion.md: 3c621cc8a3313b86021df5f8b08f5f68bbc046d6
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: systems-designer, qa-tester, ux-designer, technical-artist, creative-director (síntesis)
Bloqueos: 5 · Recomendaciones: 21 · Veredicto anterior resuelto: sí (los 5 bloqueos de la primera, con D1–D5; no se reabren)
Resumen: Sesión independiente (luz-rev2), sin ventana. D1–D5 están bien recogidas y los seis dependientes (caminos, terraformación, hidrología, cámara, herramientas y avisos) ya recogen la regla 10 ampliada. Pero el orden «primero avanza, después salta» rompía la espera en levante y el fin del Tránsito de vuelta, siete criterios fallaban con una implementación correcta, y quedan dos bloqueos de diseño: el día cubierto que pide `mundo/clima` y qué es L. Las correcciones de una sola lectura están aplicadas (abajo); las decisiones, en las preguntas 9 a 15 de la especificación.
Hallazgos:
- [BLOQUEO] Reglas 6.1 y 6.3 [systems-designer, revisión]: con la hora de noche y el sol esperando en θ = 0 (que es día), 6.1 lo avanzaba y subía por el arco de día; el salto pasaba al sol de la hora contra «nunca lo pasa». **Corregido.**
- [BLOQUEO] Regla 7, fin del Tránsito de vuelta [systems-designer]: «los dos de noche» no se cumplía con el sol en θ = 0, así que activar y desactivar en pausa de madrugada daba un arco de día con luz plena. **Corregido** (la hora de noche y el visto en el horizonte o por debajo; comprobación antes y después de avanzar).
- [BLOQUEO] Pruebas [qa-tester, revisión]: CA-41b, CA-50, CA-54 (vi), CA-57, CA-70, CA-71 y CA-72 fallaban con una implementación correcta. **Corregidos.**
- [BLOQUEO] Interacción, regla 3 [ux-designer, technical-artist, creative-director]: `mundo/clima` (borrador, requisitos visuales y su CA-41) dice que le dice al ciclo de luz si el día está cubierto; aquí no hay esa entrada. Decisión pendiente (pregunta 9).
- [BLOQUEO] Definiciones y regla 13 [technical-artist]: L como luminancia de una superficie llana no cuadra con la luz direccional (energía × sen(e) sobre lo llano: 0,17 a 10°, 0,82 a 55°); caben dos implementaciones. Decisión pendiente (pregunta 10).
- [RECOMENDADO] Regla 7 [systems-designer]: activar a las 02:00 a 1x y desactivar 1 s después deja ~18 s de día de madrugada con el sol sobre el horizonte. Decisión pendiente (pregunta 11).
- [RECOMENDADO] Regla 10 [ux-designer, creative-director]: el agua frente a las marcas no críticas (avisos frente a terraformación CA-38b). Decisión pendiente (pregunta 12).
- [RECOMENDADO] Regla 10 y CA-42b [technical-artist]: «sin niebla ni procesado» exige una pasada aparte; ± 2/255 no se comprueba con resplandor o TAA. Decisión pendiente (pregunta 13).
- [RECOMENDADO] F1 y F2 [systems-designer]: rangos cruzados (luz directa inerte con elevación máxima 10 y mínima de luz directa 30); tirón con tope 90 y fotograma de 2 s salta 180°. Decisión pendiente (pregunta 14).
- [RECOMENDADO] Interfaz [ux-designer]: si el menú de opciones pausa; dueño y texto llano del mensaje al cargar; aviso de que los colonos siguen el reloj con la luz fija; «un momento»; tolerancia de luminancia 1. Decisión pendiente (pregunta 15).
- [RECOMENDADO] Estados [systems-designer]: sin orden dentro del fotograma entre el cambio de la opción y las transiciones. **Corregido.**
- [RECOMENDADO] F4 [systems-designer]: no enumeraba los escalones de activar en las esperas (±0,45) ni el paso directo a Fija de noche (+0,9). **Corregido**, y CA-41f los cubre.
- [RECOMENDADO] Regla 13 y F1 [technical-artist]: la dirección de la sombra es la de la luz directa. **Corregido.**
- [RECOMENDADO] Regla 2 [technical-artist, qa-tester]: el producto de tonos de luminancia 1 no la conserva. **Corregido** (producto renormalizado).
- [RECOMENDADO] Regla 10 [ux-designer]: el agua no tapa las marcas críticas, como en avisos. **Corregido.**
- [RECOMENDADO] Requisitos de interfaz [ux-designer]: la ayuda fijaba «10:00» aunque `hora_luz_fija` es moddable. **Corregido** (y CA-74).
- [RECOMENDADO] Pruebas [qa-tester]: arranques no reproducibles en CA-41c, CA-41f, CA-60, CA-67 y CA-42 a 50x; CA-42b sin fase de animación ni tonos; CA-55 sin fronteras aceptadas; CA-56 no medible; CA-73 sin pulsación ignorada; CA-75 compara la captura entera. **Corregidos.**
- [RECOMENDADO] Cobertura [qa-tester]: caso 7 y máximo de 42 s, fin del Tránsito de vuelta desde levante, pausa automática y Detenido, azimut. **Añadidos** CA-76 a CA-79; el escalón al terminar el Tránsito de vuelta, en CA-67 (c).
- [MENOR] Caso 2: la vuelta a 50x dura 19,1–23,9 s (19,2 s en régimen), no 21–26 s. **Corregido.**
- [MENOR] F3 y caso 3: a 100x con un día de 60 s la noche llega al 69 % (con la definición de CA-52), no al 31 %. **Corregido.**
- [MENOR] Caso 9: fin del tránsito con la nueva condición. Dependencias: la fila de caminos no nombraba sus marcas de obra. CA-63: el control negativo no salta nunca. CA-52: punto medio 0,55. CA-68 (a): la opción no vive en el guardado. **Corregidos.**
Correcciones aplicadas por la sesión (una sola lectura, sin cambiar el diseño): reglas 2, 6.3, 7 y 10; regla 13 (dirección); Estados (fin del tránsito y orden del fotograma); F1 (elevación de luz y sombra); F3; F4 (escalones); casos 2, 3 y 9; fila de caminos; ayuda de la casilla; preguntas abiertas 9 a 15. En pruebas: CA-41b, CA-41c, CA-41f, CA-42, CA-42b, CA-50, CA-52, CA-54, CA-55, CA-56, CA-57, CA-60, CA-63, CA-67, CA-68, CA-70 a CA-75; nuevos CA-76 a CA-79. Commits `683fd09` y `34d9d31`.
Huellas (git hash-object; especificación y pruebas, antes → después de las correcciones):
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2e6fe4f6ff2c7dfc4bdc698bbea4238c04a2f4bb → 6644d837bc95946cb79c7b81e4e4f39263f7c9b6
- docs/10-sistemas/interfaz/ciclo-de-luz/pruebas.md: 26c44d579585f6c141857e4b5dcab2859c094ad4 → 1d152864a886cc98bc19f43d48290e925bb36677
- docs/10-sistemas/partida/tiempo/especificacion.md: e6010dc8060d3635a2945af981c94d0704425e78
- docs/10-sistemas/interfaz/avisos/especificacion.md: b24777552a2f41fb022863aee061652f847b7baf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 9a1e18a5266f2b9c4c819bb069624e6fc337c6ae
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 05894283d0eab3b4f36f689efaba2e9a218e5b44
- docs/10-sistemas/agua/hidrologia/especificacion.md: 6d2bfea51cd179422d5f857a02d6d0be64dc0665
- docs/10-sistemas/logistica/caminos/especificacion.md: f709d188b495bccc22817ead13bc2af1bdf61068
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 2a802b586d2b0844dfd3af0a257001011d979815
- docs/10-sistemas/mundo/clima/especificacion.md: 933166aae8448ff8b8b5bfae7e353f92329787b6
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisiones del usuario aplicadas — 2026-11-26 (tras la segunda revisión)
Sesión aplicar-rev2, sin ventana. El usuario eligió la opción recomendada en las siete decisiones; las preguntas 9 a 15 quedan resueltas. El estado no cambia.
- **1(a) Día cubierto** (pregunta 9; la misma decisión que la 3(a) de `mundo/clima`): regla 14 nueva. La luz directa pasa a ambiente, sin sombras ni bajar la luz total; respeta `luz_minima_noche`, el filtro y los destellos; también con la luz fija; sin relámpagos visuales. Regla 3, regla 13, caso 20, requisitos visuales, Interacción, Dependencias (clima, débil), Referencias cruzadas, cabecera y Pendiente de arquitectura.
- **2(a) Qué es L** (pregunta 10): L es la intensidad de las fuentes; la captura decide (Definiciones).
- **3(a) Tránsito de vuelta de madrugada** (pregunta 11): aceptado y documentado (regla 7, caso 19 nuevo).
- **4(a) El agua nunca tapa ninguna marca** (pregunta 12): regla 10, Interacción, Dependencias y Referencias cruzadas. Propagado a `interfaz/avisos` en esta misma sesión.
- **5(a) Requisito de aspecto** (pregunta 13): regla 10 y requisitos visuales; el cómo, en Pendiente de arquitectura; CA-42b compara el interior de la máscara sin bordes.
- **6(a) Rangos y tirones** (pregunta 14): validación de las elevaciones mínimas frente a la máxima; Δt acotado con `delta_fotograma_max_s` (nuevo, 0,1 s provisional, rango 0,02–0,25) en F2 y F3; caso 12.
- **7(a) Interfaz** (pregunta 15): si el menú pausa, de opciones-y-mods, con la ayuda que anticipa el tránsito (caso 18); mensaje al cargar de opciones-y-mods con frase llana (regla 9); la ayuda dice que los colonos siguen el reloj; «un momento» todo el enfriamiento; luminancia de los tonos ± 0,1 % (regla 2, validación).
- **Pruebas:** se ajustan CA-42b, CA-55, CA-60, CA-68, CA-70, CA-73 y CA-74; nuevos CA-80 (reparto con día cubierto), CA-81 (captura del día cubierto) y CA-82 (caso 19).
- **Pregunta nueva 16:** cómo cambia el reparto al empezar o acabar un día cubierto con el sol sobre el horizonte (de golpe a las 00:00 o con la fracción de luz directa filtrada). No se decide aquí.

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: systems-designer, qa-tester, ux-designer, technical-artist, creative-director (síntesis)
Bloqueos: 5 de diseño (más 3 de pruebas y orden del fotograma, ya corregidos) · Recomendaciones: 21 · Veredicto anterior resuelto: sí (los 5 bloqueos de la segunda: orden del fotograma, fin del Tránsito de vuelta, criterios que fallaban, día cubierto y qué es L; no se reabren)
Resumen: Sesión independiente (luz-rev3), sin ventana. Las cifras de F1 a F4, de los casos y de los criterios cuadran con las franjas de tiempo, y la regla 14 es coherente con las reglas 3, 4, 5, 11 y 13. Lo que cambió en tiempo y clima desde la segunda revisión no choca con nada. Quedan cinco decisiones cortas y locales (preguntas 16 a 20); ninguna rompe un pilar ni una decisión tomada. Las correcciones de una sola lectura están aplicadas (abajo).
Hallazgos:
- [BLOQUEO] Estados y regla 8 [systems-designer]: el orden del fotograma no decía qué pasa fuera de Corriendo; en pausa, desactivar con el sol bajo el horizonte terminaba el tránsito y saltaba, contra «quedan congelados» y CA-77. **Corregido** (fuera de Corriendo solo se aplica el cambio; CA-58 c).
- [BLOQUEO] CA-50 [systems-designer, qa-tester]: fallaba con una implementación correcta en el fotograma del cambio desde 50x (0,05 a las 06:30). **Corregido** (cota de pendiente de CA-72 en ese fotograma).
- [BLOQUEO] CA-55 [qa-tester, systems-designer]: el día de 900 s lo rechaza tiempo (máximo 796,8 s con las franjas propuestas). **Corregido** (600 s).
- [BLOQUEO] Regla 14 [creative-director]: pregunta 16 abierta y sin aplazar. Decisión pendiente.
- [BLOQUEO] Regla 1, regla 7, F1 y validación [systems-designer]: con `salida_sol` = 07:30 o `puesta_sol` = 17:00 (validan) el crepúsculo es 1 y hay luz de día con el sol bajo el suelo; rangos fijos o según la curva. Decisión pendiente (pregunta 17).
- [BLOQUEO] F2, F3 y Parámetros [systems-designer]: `delta_fotograma_max_s` mínimo 0,02 < 1/30 s rompe F2 y CA-62 a 30 fps. Decisión pendiente (pregunta 18).
- [BLOQUEO] Reglas 1 y 13, F4 [technical-artist, qa-tester]: el color del cielo no está normalizado y puede cambiar la luminancia sin que F4 lo cuente. La hora y el filtro, **corregidos** (regla 2); la luminancia, decisión pendiente (pregunta 19).
- [BLOQUEO] Regla 14 [ux-designer, technical-artist, creative-director]: sin luz directa (día cubierto, espera en poniente) el relieve no se lee, contra el principio transversal y el pilar 1. Decisión pendiente (pregunta 20).
- [RECOMENDADO] Regla 6.2 y caso 1 [systems-designer]: volver a 1x durante una espera en poniente con la hora de día la mantiene hasta unos 173 s sin luz directa. Texto **corregido** («sombras largas» contradecía la regla 13; el caso 1 no lo contemplaba); la duración, decisión pendiente (aceptar).
- [RECOMENDADO] Regla 9 [systems-designer]: al cargar, rampas fuera de franjas de peso 1 del calendario guardado. Decisión pendiente (cargar y avisar, como D5).
- [RECOMENDADO] Requisitos visuales y CA-41c [technical-artist, qa-tester]: escala y área de la luminancia de pantalla para la captura de fotosensibilidad. Decisión pendiente.
- [RECOMENDADO] Regla 10 [ux-designer]: entre marcas, las críticas encima; lluvia y nubes de clima sobre las marcas no críticas; trazo distinto de la parte tapada de una marca crítica fuera de avisos. Decisión pendiente.
- [RECOMENDADO] Requisitos de interfaz [ux-designer]: «un momento» y «se aplica al reanudar» a la vez; dos cambios en pausa; cambio desde el menú principal; la ayuda no avisa de la vuelta. Decisión pendiente (de opciones-y-mods).
- [RECOMENDADO] Regla 13 [technical-artist]: lo llano se oscurece al aparecer la luz directa (≈ 0,5 a 10° frente a 1 todo ambiente); faltan capturas del amanecer a 1x y de la llegada a poniente a 50x. Decisión pendiente (capturas y ajuste del art-director, sin reabrir la decisión 10).
- [RECOMENDADO] Render [technical-artist]: titileo de las sombras al girar (al ADR; escalonar la dirección choca con la hora de la vista); resplandor que no se pueda excluir de las marcas; Coste lista técnicas que van a Pendiente; faltan en Pendiente la iluminación global, la captura a 60 fps fijos y el reparto ambiente/cielo; CA-42 sin distancia de cámara; CA-71 sin los dos horizontes; CA-75 sin la degradación concreta.
- [RECOMENDADO] Regla 13 [technical-artist]: el disco, el halo y el brillo del sol en el agua no seguían a la luz directa (el sol esperando en levante se dibujaría toda la noche). **Corregido.**
- [RECOMENDADO] Dependencias [ux-designer]: «el agua no tapa ninguna» no está en caminos, herramientas ni cámara; terraformación solo garantiza su marca de tramo bajo agua; herramientas llama crítica a «nadie llega» contra avisos. Tabla **corregida** (pendiente de propagar); la propagación es de la principal.
- [RECOMENDADO] Pruebas [qa-tester]: sin criterio para activar en el fotograma en que termina el Tránsito de vuelta (**CA-83 nuevo**); CA-60 débil; frontera del enfriamiento en coma flotante; CA-54 sin control de p_min_día; CA-67 (a) sin arranque y letras mezcladas; CA-68 (c) no automatizable; CA-70 sin dirección. **Corregidos.** Quedan: CA-41f con el peor caso de datos válidos, CA-41f (e) frágil, interpolación cíclica por las 00:00, CA-42b con vegetación y edificios.
- [MENOR] Definiciones (pasos por segundo 3,3 a 5,5), regla 3 (el objetivo no depende de la velocidad; la luz filtrada sí se retrasa), regla 13 (d(e) y la elevación de sombra), regla 9 (filtros del tono y del cielo al cargar), F2 (rango con tope alto), F4 (extremos en meseta), ejemplo del mensaje al cargar, 📌 de la casilla. **Corregidos.** CA-41, CA-41b, CA-41e, CA-53, CA-62, CA-69 y CA-82 (37 s). **Corregidos.** Quedan: tono de estación en Fija y en qué punto de la estación cae cada tono; tirón dentro del enfriamiento.
Correcciones aplicadas por la sesión (una sola lectura, sin cambiar el diseño): Definiciones; reglas 2, 3, 6.2, 9 y 13; Estados (orden fuera de Corriendo); F2; F4; caso 1; fila de herramientas, cámara, caminos y terraformación en Dependencias; requisitos de interfaz (📌); preguntas 17 a 20. En pruebas: reglas comunes (reloj entero, IDs, pregunta 16), CA-41, CA-41b, CA-41e, CA-50, CA-53, CA-54, CA-55, CA-58, CA-60, CA-62, CA-67, CA-68, CA-69, CA-70, CA-82 y CA-83 nuevo. Commits `90c4570` y `52b0fb1`.
Huellas (git hash-object; especificación y pruebas, antes → después de las correcciones):
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 699013d2deb22e2b895a67afbc23516cf305773e → 06e11316cd4161f0afcc780d5a7a520759a1be31
- docs/10-sistemas/interfaz/ciclo-de-luz/pruebas.md: f16fa4c54022af31ecb7ee7cca29f08d4eadf3c6 → f7383a03fba0a837aa8801eaebe7645788d0faa5
- docs/10-sistemas/partida/tiempo/especificacion.md: 8439c6ecb02b25e1537715617aa44e88e3e5d7b1
- docs/10-sistemas/interfaz/avisos/especificacion.md: 02e3d8743eef59eb35dcacdcb7517ad963f6e480
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: f522ec4049c02f2b4608e7ae7ab6f0f281724301
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 05894283d0eab3b4f36f689efaba2e9a218e5b44
- docs/10-sistemas/agua/hidrologia/especificacion.md: 7ee1758ef66b1d11a3e8f835307364ec2a56d828
- docs/10-sistemas/logistica/caminos/especificacion.md: b65d178498137cf8bb7d6baad4ea02907d5f4074
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 4e7e5bec3307a0323f6d979f057d00af74dab441
- docs/10-sistemas/mundo/clima/especificacion.md: ddcc8983817e23d7b400bf37ed41fc10c3062e34
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisiones del usuario aplicadas — 2026-11-26 (tras la tercera revisión)
Sesión aplicar-rev3. El usuario eligió la opción recomendada en todas las decisiones. El documento sigue en borrador y no cambia de estado.
1. **Pregunta 16 (1a).** La fracción de luz directa pasa por el filtro al empezar o acabar un día cubierto, sin escalón (regla 14, caso 20; CA-84).
2. **Pregunta 17 (2a).** Rangos fijos 06:00–07:30 y 17:00–22:00; salida y puesta estrictamente dentro de las rampas; `hora_luz_fija` dentro del arco de día (regla 1, F1, Parámetros y validación; CA-54, CA-55, CA-85).
3. **Pregunta 18 (3a).** Mínimo de `delta_fotograma_max_s` = 0,05 (1 / fps mínimos del ADR de render) (F2, Parámetros; CA-55).
4. **Pregunta 19 (4a).** El color del cielo se normaliza a luminancia 1, como los tonos (regla 2, validación; CA-55, CA-87).
5. **Pregunta 20 (5a).** Requisito de que el relieve y los cauces se leen sin luz directa, con captura (regla 13, regla 14; CA-81 y pasada de día cubierto en CA-42); la hora se lee en el reloj en la meseta de un día cubierto.
6. **Espera en poniente a 1x (6a).** Se acepta y se documenta, hasta unos 173 s sin luz directa (caso 21; CA-86).
7. **Rampas sin peso 1 al cargar (7a).** Cargar y avisar, como D5 (regla 9, caso 17; CA-68 d).
8. **Captura de fotosensibilidad (8a).** Luminancia relativa de la pantalla con umbral absoluto de 0,1 y rejilla de cuartos de pantalla (requisitos visuales; CA-41c).
9. **Regla 10 y marcas (9a).** La lluvia y las nubes de clima no tapan ninguna marca; las críticas van encima; la parte tapada de una marca crítica se dibuja con trazo distinto, en todos los sistemas (regla 10 y 14, Dependencias; CA-42b). Es la misma propagación que se hace en `mundo/clima` e `interfaz/avisos`.
10. **Textos de la casilla (10a).** «un momento» y «se aplica al reanudar» a la vez; «se aplica al cargar» en el menú principal (requisitos de interfaz; CA-73). Los decide `partida/opciones-y-mods`.
11. **Amanecer a 50x (11a).** Capturas del amanecer y de la llegada a poniente a 50x; el art-director ajusta `d(e)` y `fraccion_luz_directa` (requisitos visuales; CA-88).
12. **Render.** El titileo de las sombras pasa al ADR de render (Pendiente de arquitectura, requisitos visuales); el resplandor se quita o su umbral queda por encima de la luz máxima (exposición fija; CA-42b, CA-75).
Preguntas abiertas en la especificación: ninguna (la 16 a la 20 quedan «Resuelta»).
Pendiente para la sesión admin (documentos aprobados, no se tocan aquí): propagar «el agua, la lluvia y las nubes no tapan ninguna marca, las críticas encima y trazo distinto de la parte tapada» a `logistica/caminos`, `interfaz/herramientas-de-trazado`, `interfaz/camara-y-controles` y `mundo/terraformacion` (esta última, además, solo garantiza su marca de tramo bajo agua), y corregir en `herramientas-de-trazado` (línea 582) que «nadie llega» no es crítica según `interfaz/avisos`. Sin decidir (recomendaciones sin decisión de esta ronda): mover las técnicas de «Coste» a «Pendiente de arquitectura», completar esa sección (iluminación global, captura a 60 fps fijos, reparto ambiente/cielo), fijar la distancia de cámara en CA-42 y probar en CA-41f el peor caso de datos válidos.

## Re-revisión ligera — 2026-11-26 — Verdict: APPROVED
Modo: lean (por decisión del usuario) · Sesión luz-rev4, sin ventana · Especialistas: ninguno adicional; comprobación directa de la especificación y de pruebas.md (creative-director y especialista de dominio no hicieron falta: no quedó ningún bloqueo que arbitrar) · Bloqueos: 0 · Veredicto anterior resuelto: sí (los 8 bloqueos de la tercera revisión)
Resumen: Los bloqueos de la tercera revisión están resueltos: orden fuera de Corriendo (Estados; CA-58 c), CA-50, día de 600 s en CA-55, pregunta 16 (regla 14, CA-84), rangos de salida y puesta (regla 1, F1, CA-85), mínimo de `delta_fotograma_max_s` 0,05 (F2, Parámetros, CA-55), color del cielo normalizado (regla 2, CA-87) y relieve sin luz directa (reglas 13 y 14, CA-81). Las decisiones aplicadas después son coherentes entre sí y con `interfaz/avisos` (críticas encima, «nadie llega» tapable, trazo distinto en la loma) y `mundo/clima` (día cubierto, lluvia y nubes sin tapar marcas). Las cifras cuadran: escalones de F4 (0,45 / 0,55 / 0,9), θ_puesta de 142,5° a 240°, tránsitos de 36 s y unos 42 s, caso 7 (330° / 8,6° ≈ 38 s), caso 12 (1° y 9°), caso 3 (1,67 destellos/s), CA-41c (sol en poniente a 5,25 s; hora a 18:15 de otro día y puesta 0,25 s después) y CA-54.
Correcciones de una sola lectura aplicadas (sin cambiar el diseño):
- Regla 10: «la parte tapada de una marca crítica» decía «por otro elemento», lo que chocaba con «siempre encima»; ahora dice que es la parte que el terreno, la vegetación o los edificios taparían (como la marca detrás de una loma de `interfaz/avisos`).
- CA-55: aceptar `elevacion_sol_max_grados` = 10 con `elevacion_luz_directa_min_grados` = 10 (el valor propuesto) lo rechaza la validación cruzada; el criterio indica que hay que bajar los mínimos para ese caso.
Recomendaciones menores para la historia correspondiente (sin decidir, ya listadas en la tercera revisión): mover las técnicas de «Coste» a «Pendiente de arquitectura» y completar esa sección (iluminación global, captura a 60 fps fijos, reparto ambiente/cielo); fijar la distancia de cámara en CA-42; probar en CA-41f el peor caso de datos válidos, su apartado (e), la interpolación cíclica por las 00:00 y CA-42b con vegetación y edificios; decidir el tono de estación en Fija y en qué punto de la estación cae cada tono, y el tirón dentro del enfriamiento. El valor de 173 s del caso 21 no se ha recalculado con las franjas completas de tiempo: confírmese al implementar CA-86.
Pendiente de la sesión admin (no es de este documento): propagar a `logistica/caminos`, `interfaz/herramientas-de-trazado`, `interfaz/camara-y-controles` y `mundo/terraformacion` la regla «el agua, la lluvia y las nubes no tapan ninguna marca; críticas encima; trazo distinto de la parte tapada», y corregir «nadie llega» como no crítica en herramientas.
El `estado:` sigue en `borrador`; lo decide el usuario.
Huellas (git hash-object, después de las correcciones):
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: ec261de8d9520bddb04d4b536df34e54c835d66c
- docs/10-sistemas/interfaz/ciclo-de-luz/pruebas.md: 5db601480ac305f9b38c1592b25f260cd055f699

## Aprobación del usuario — 2026-11-26 (tras la comprobación ligera)
- La comprobación ligera dio APPROVED (sin bloqueos). El usuario aprueba la especificación (estado: aprobado). Su `pruebas.md` sigue en borrador, como en caminos y generación.
- Quedan para la historia y el art-director: capturas del suelo de `luz_minima_noche`, de `elevacion_sol_max_grados` y de los tonos; completar «Pendiente de arquitectura»; confirmar el valor de 173 s del caso 21 al implementar CA-86.
- Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin.

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones
Fuente: propuesta 3 de `partida/opciones-y-mods`. Modo admin; `estado` sin cambios.
- El menú de opciones **sí** pausa (opciones, regla 2: cerrarlo no reanuda): cerradas la pregunta del caso 18 y la línea de Requisitos de interfaz.
- Textos: casilla «Luz fija» y sus frases («un momento», «se aplica al reanudar», «se aplica al cargar») y mensaje al cargar («La luz empieza en su sitio; el sol no hace tránsito», con detalle plegado) fijados en la regla 9 de opciones; dependencia de opciones pasa a especificada.
- Pruebas: CA-90.
