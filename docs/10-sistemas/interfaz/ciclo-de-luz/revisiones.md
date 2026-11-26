---
titulo: Registro de revisiones — Ciclo de luz
sistema: interfaz/ciclo-de-luz
estado: borrador
fecha: 2026-11-26
relacionados: [./especificacion.md, ./pruebas.md]
---

# Registro de revisiones — Ciclo de luz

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
