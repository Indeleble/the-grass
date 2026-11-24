---
titulo: Revisiones — Tiempo de juego
sistema: partida/tiempo
estado: borrador
fecha: 2026-11-24
relacionados:
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/partida/tiempo/pruebas.md
---

# Revisiones — Tiempo de juego

## Revisión — 2026-11-24 — Verdict: NEEDS REVISION
Modo: full · Tamaño: L · Especialistas: systems-designer, qa-tester, world-builder, ai-programmer, ux-designer, technical-artist, creative-director (síntesis)
Bloqueos: 8 · Recomendaciones: 5 · Veredicto anterior resuelto: primera
Resumen: La estructura (franjas, estados, velocidades, pausa) se sostiene, pero la regla 4 es falsa tal como está escrita: cambiar `dias_por_estacion` cambia los balances del agua (río en reloj del día frente a acuífero en reloj natural, pasos diarios no lineales, eventos escalados como tasas). La escala de la partida no responde a lo que pedía el prototipo (unos 50x para ver generaciones). Faltan transiciones, el contrato de la pausa automática, la definición de "mismas órdenes" y de velocidad real, y hay cifras y criterios de pruebas.md que fallarían con una implementación correcta.
Hallazgos:
- [BLOQUEO] Reglas 4 y F2: el balance anual depende de `dias_por_estacion` (río a 86.400 s por día de juego frente a acuífero ×6,09; ET0 de 42,6 mm por paso por encima de W_max de la grava; F7 inestable; tormentas y pico son eventos; riego de colonos a 1/6 de la demanda). Hace falta una tercera categoría (tasas, eventos, flujos) y cerrar el contrato con hidrología (su línea 304 frente a su pregunta 1).
- [BLOQUEO] Regla 7 y Fantasía: velocidad máxima 25x sin responder al prototipo (~50x) ni a la duración de una partida en horas reales (generación 2,6 h, bosque maduro 3,2 h a 25x).
- [BLOQUEO] Estados: faltan carga → En pausa, comandos en Detenido, error de validación; "velocidad anterior" tras cargar se contradice (tabla, interacción con guardado, caso 9).
- [BLOQUEO] Regla 9: pausa automática sin contrato de disparo (flanco por ID de aviso o nivel); un aviso persistente re-pausa en bucle.
- [BLOQUEO] Regla 10: "las mismas órdenes" sin definir; una orden es (paso, comando) y las dadas en pausa se aplican en el primer paso tras reanudar.
- [BLOQUEO] Regla 12 y casos 5 y 12: cierre del día con pasos que cruzan las 24:00; nadie dispara el paso diario durante el asentamiento.
- [BLOQUEO] Fórmulas y validación: F4/CA-14 da 1.383,3 pasos/s, no 1.389; rango de F1 hasta ~616 s/h, no 1.875; F3 solo para días enteros y tabla con rango 1–100; franjas de 0 h aceptadas; pesos como razón máx/mín; `hora_inicio_h` = 5 cae de noche; mínimo de `dias_por_estacion` incompatible con las tormentas de hidrología. Regla 11 sin definición de velocidad real ni criterio de coste.
- [BLOQUEO] pruebas.md: CA-10 (órdenes por paso, reloj y RNG de test), CA-13 (no comprobable), CA-17 (agrupa casos, sin fronteras), CA-20 (tolerancia inexistente), faltan órdenes en pausa y tabla de transiciones.
- [RECOMENDADO] Requisitos visuales: umbral medible de fotosensibilidad (≤ 3 destellos/s, opción de fijar la luz); rampas de luz frente a la franja de noche; el ciclo de luz no es coste cero (sombras).
- [RECOMENDADO] Interfaz: pausa distinguida por texto; qué hacen Espacio y 1/2/3 en pausa (camara-y-controles).
- [RECOMENDADO] Duración del día fija todo el año: declararla.
- [RECOMENDADO] Dependencias desactualizadas: líneas 95, 214, 219, 221, 246 y 290.
- [RECOMENDADO] pruebas.md: fronteras en CA-02 y CA-04 a CA-07, caso 11 (año 100.000), umbrales en CA-21 y CA-22, dividir CA-03, CA-04, CA-08 y CA-09.
Huellas (git hash-object):
- docs/10-sistemas/partida/tiempo/especificacion.md: f62500c11a0820decb5ad23c575fcbce81c8fd2a
- docs/10-sistemas/partida/tiempo/pruebas.md: faadddb1dbd64e0f1387d5a4676c97454291b08e
- docs/10-sistemas/agua/hidrologia/especificacion.md: 1c921b6832f211cc8338691172b2dc91efbb6d08
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4e15a76fa99cd67f6c8429caf125e600218bed33
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: a6398f36ed4572d2b3fb932e78247f80bd96245b
- docs/10-sistemas/logistica/caminos/especificacion.md: efd5e0d629c42bd12d54466c679ba7f7b9a6b43b
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-24 (re-revisión) — Verdict: NEEDS REVISION
Modo: full · Tamaño: L · Especialistas: systems-designer, qa-tester, world-builder, technical-director, ux-designer, technical-artist, creative-director (síntesis)
Bloqueos: 7 · Recomendaciones: 8 · Veredicto anterior resuelto: en parte (50x, cierre a las 24:00 y contrato de la pausa automática resueltos; regla 4, estados, órdenes, validación y pruebas.md, en parte)
Resumen: La reescritura se sostiene en estructura (tres clases, 1·5·50, estados, pausa por aparición) y todas las cifras cuadran recalculadas a mano. Pero el invariante de la regla 4 no se puede cumplir ni probar para el valle entero (referencia, piso absoluto, forzamiento, agua superficial sin escalar, pico escalado), falta el primer día parcial, la validación de `hora_inicio_h` no tiene solución con todas las franjas a peso 1, el anuncio de cambio de día deja leer la estación equivocada y la tabla de estados no está completa.
Hallazgos:
- [BLOQUEO] Regla 4, F2, CA-40: el invariante y el 2 % no tienen referencia, piso absoluto ni el mismo forzamiento; solo se sostiene por proceso. CA-40 duplica CA-28 de hidrología con otros días y es tautológico con un doble.
- [BLOQUEO] Regla 4: "el pico no se escala" contradice F1 de hidrología (caudal base × factor × pico).
- [BLOQUEO] Regla 3, F2, regla 5: primer día parcial (días naturales, contador, edad) y factor de las tasas lentas durante el asentamiento sin definir.
- [BLOQUEO] Validación de `hora_inicio_h` (caso 14, Parámetros): con todas las franjas a peso 1 (CA-20) no valida nada; a las 6:00 la luz es mínima.
- [BLOQUEO] Regla 12 y caso 5: el anuncio lleva el día cerrado pero la fecha ya es la nueva; hidrología leería la ET0 y el tipo de año del día siguiente.
- [BLOQUEO] Estados: faltan celdas (Detenido × aviso, Corriendo × Reanudar, opción desactivada, pausa manual y aviso en el mismo paso, avisos activos al terminar el asentamiento); CA-19 no se puede cerrar.
- [BLOQUEO] Requisitos visuales (línea 301): la amplitud de la noche depende de la velocidad y salta al cambiarla.
- [RECOMENDADO] Redacción: F1 con p(f,v) en el denominador; franjas [inicio, fin) y múltiplos de `paso_mundo_s`; regla 10 limitada al registro de órdenes con paso; Espacio alterna; texto obsoleto (líneas 92, 112, 252, 321, 349–353; caminos 541).
- [RECOMENDADO] Pausa automática: re-pausa en bucle si `interfaz/avisos` no tiene histéresis; CA-18 lo da por bueno.
- [RECOMENDADO] Velocidad real: histéresis del umbral y reinicio de la ventana. Franja mínima: duración real a 1x en lugar de 0,5 h.
- [RECOMENDADO] Mínimo de 10 días: `tormentas_por_estacion` ≤ días/2.
- [RECOMENDADO] Sol a 50x (75°/s) con tope de velocidad angular; CA-41 sin definición de transición; CA-42 como [PREGUNTA].
- [RECOMENDADO] Pendiente de arquitectura: contador de 64 bits, `pasos_por_s_max` constante, F2 entera, corte del lote en el paso del aviso, órdenes de suscriptores al paso siguiente.
- [RECOMENDADO] Guardado: registrar franjas, duración del día y días por estación; pantalla de Detenido; marca de orden pendiente en pausa.
- [RECOMENDADO] pruebas.md: CA-15/24/29 (paso de la orden), CA-22, CA-34, CA-35, CA-07b con tope, CA-16 a 50x, cobertura de eventos, edad, regla 2 y regla 11 a 1x.
Huellas (git hash-object):
- docs/10-sistemas/partida/tiempo/especificacion.md: c592a028204c3b9a5e55186e1d904baed19aa772
- docs/10-sistemas/partida/tiempo/pruebas.md: 11901833471b2be7a336aea55ac1056eab54f4bb
- docs/10-sistemas/agua/hidrologia/especificacion.md: c2947d362157732f9332afdc0d01e7b81cd4d399
- docs/10-sistemas/agua/hidrologia/pruebas.md: b1c2fa5c92c78d2ab10bb0508aa1b39125e5dadb
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4e15a76fa99cd67f6c8429caf125e600218bed33
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: a6398f36ed4572d2b3fb932e78247f80bd96245b
- docs/10-sistemas/logistica/caminos/especificacion.md: f8762eb7f4bce81fe19a7cc8173cc7487c3eb21b
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445
