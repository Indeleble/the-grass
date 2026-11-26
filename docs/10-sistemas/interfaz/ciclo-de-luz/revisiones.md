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
