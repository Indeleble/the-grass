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

## Revisión — 2026-11-24 (tercera, sesión independiente) — Verdict: NEEDS REVISION
Modo: full · Tamaño: L · Especialistas: systems-designer, qa-tester, world-builder, technical-director, ux-designer, technical-artist, creative-director (síntesis)
Bloqueos: 6 · Recomendaciones: 12 · Veredicto anterior resuelto: sí en lo estructural (invariante por proceso, pico como evento, primer día parcial, `hora_inicio_h`, fecha del anuncio, estados, noche independiente de la velocidad); quedan bloqueos de precisión
Resumen: Las decisiones del usuario están bien aplicadas en tiempo y en hidrología, y todas las cifras cuadran recalculadas a mano. Los bloqueos son de precisión, pero dejan criterios que una implementación correcta no cumpliría: la referencia del invariante no es única, la velocidad real cuenta pasos enteros, el tope del sol lo congela de noche a 1x y el filtro de luz desfasa la luz a 50x. Además, el pico puede caer en el primer día parcial y el registro de órdenes no dice qué registra ni en qué orden.
Hallazgos:
- [BLOQUEO] Regla 4, CA-40 (y CA-28 de hidrología): la referencia "subpasos de un día natural como mucho" no es única. Con el doble de grava, la percolación tras una tormenta es de 10 mm con Euler y h = 1, 8,7 mm con h = 0,87 y 4,78 mm con la solución exacta. Falta además W inicial, fórmula literal de percolación, día entero de las tormentas (0,3 × 15 = 4,5) y un piso que actúe.
- [BLOQUEO] Regla 3 frente a hidrología regla 3: el pico puede empezar el día 1 parcial y entregar 285.120 m³ en vez de 311.040.
- [BLOQUEO] Regla 11, CA-21c: con pasos enteros, la velocidad real a 1x oscila entre 0,904 y 1,004 solo por la fase de la ventana.
- [BLOQUEO] Requisitos visuales (sol): a 1x de noche gira 13,8°/s, por encima del tope, y se congela; salta ~120° al amanecer. Transición 5x↔50x sin definir.
- [BLOQUEO] Requisitos visuales (filtro de ~1 s): a 50x mete un desfase de ~3,5 h de mundo y deja la amplitud en un 61 %.
- [BLOQUEO] Regla 10: el registro de órdenes no dice si guarda solo entradas externas, el orden dentro de un paso ni cuándo se sella una orden; pausa y velocidad aparecen como comandos (línea 118 frente a 391).
- [RECOMENDADO] "Paso" con dos sentidos (paso de simulación y paso diario).
- [RECOMENDADO] Espacio por reflejo tras una pausa automática reanuda; guarda de ~500 ms y acciones solo al pulsar.
- [RECOMENDADO] Texto obsoleto: líneas 135-140, 286 y 404 (propagación ya hecha; las preguntas 1 y 2 de hidrología siguen abiertas). camara-y-controles L163 y L491 sin aplicar.
- [RECOMENDADO] Validación de tormentas y `dias_pico_crecida` con dos dueños (tiempo e hidrología).
- [RECOMENDADO] Contador de 64 bits como cifra del ADR; `paso_mundo_s` divisor de 1.800 s; el guardado registra `paso_mundo_s` o versión.
- [RECOMENDADO] Enfriamiento por aviso con frontera exacta; qué se guarda; "el aviso ya se resolvió" inalcanzable en pausa; tres sentidos de "pendiente"; cola de órdenes al guardar; ventana de velocidad real que se vacía.
- [RECOMENDADO] Año 1 con 363,73 días naturales; CA-09 y CA-48 como override de test; CA-22 (305 pasos); cifras de F1 para `franja_min_real_s` = 1; año de 6 cifras en CA-39.
- [RECOMENDADO] CA-41b ± 5 % sobre capturas insostenible; CA-41 por pares; separar CA-23, CA-24 y CA-30; fronteras en CA-18b; método en CA-25; CA-32 sin rama; tolerancia en CA-14; varias órdenes en pausa; control negativo de fecha actual.
- [RECOMENDADO] `luz_minima_noche` sin valor de prueba y con 0 en el rango; tope de giro sobre acimut y elevación.
- [RECOMENDADO] Hidrología: opción (b) de su pregunta 2 inviable; ambigüedad de `factor_pico_crecida` (311.040 o 233.280 m³); restos de "el pico con ese factor" (líneas 129 y 323).
- [RECOMENDADO] Valores propuestos: ocultar 0,95 solo con medida fraccionaria y tope < 1; sol 10°/s solo con seguidor; piso de 1 mm casi inerte.
- [RECOMENDADO] CA-42 queda NOT ASSESSED mientras siga abierta la pregunta 4.
Huellas (git hash-object):
- docs/10-sistemas/partida/tiempo/especificacion.md: 2c946951a2d71b98e95e34d3057410da88008fd5
- docs/10-sistemas/partida/tiempo/pruebas.md: e57888fb8a51bd87e3e3dec67f675694538388a2
- docs/10-sistemas/agua/hidrologia/especificacion.md: 361a87ff6cab8a25789ac0e76f740de313309677
- docs/10-sistemas/agua/hidrologia/pruebas.md: a67c5dee0dca1d754f5d9f86cba599a4ade0502c
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4e15a76fa99cd67f6c8429caf125e600218bed33
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 2f5e8af148224345b780e8024f79624e1c022269
- docs/10-sistemas/logistica/caminos/especificacion.md: 31164b7a2b2d29ef4b550fe79251ee89d5ad3ca4
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 5374363725992a0829c2d24b5806eb385b29c1b2
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-24 (cuarta, sesión independiente) — Verdict: NEEDS REVISION
Modo: full degradado a lean (los seis especialistas se cortaron por el límite de uso; lentes aplicadas por la revisión) · Tamaño: L · Especialistas: ninguno con resultado (síntesis de la revisión)
Bloqueos: 2 · Recomendaciones: 7 · Veredicto anterior resuelto: sí (los seis bloqueos de precisión); el arreglo del sol abre un hueco a 50x
Resumen: Los seis bloqueos de la tercera revisión están resueltos y todas las cifras pedidas cuadran recalculadas a mano (CA-40 con 4,78–4,79 mm por tormenta y 9,586 por estación; CA-46; frontera de CA-30 en 11,0092 h; filtro a 50x con 1,43 h de desfase y 93 % de amplitud; sol a 13,8°/s). Quedan dos huecos que se cierran con decisión: qué sol cuenta para quitar el tope bajo el horizonte (a 50x hay un salto por día) y cuándo entra en el registro una orden en cola, si se guarda y si se puede retirar.
Hallazgos:
- [BLOQUEO] Requisitos visuales (sol, líneas 362–364), CA-41b: "bajo el horizonte" no dice si es el sol objetivo o el mostrado, ni si el seguidor avanza solo hacia delante; a 50x el sol mostrado salta una vez por día y CA-41b no lo detecta.
- [BLOQUEO] Regla 10, Interacción (guardado), herramientas-de-trazado regla 8 y pregunta 2: guardar las órdenes en cola es una "Propuesta" sin decisión ni criterio; no se dice si una orden entra en el registro al sellarse o al aplicarse, y trazado la quiere retirable.
- [RECOMENDADO] CA-40 y CA-28 de hidrología: con Euler, 1/64 → 1/128 cambia un 0,13 %, no < 0,1 %; alinear a `tolerancia_balance_frac` / 10 o nombrar el integrador.
- [RECOMENDADO] CA-21c: el control negativo da 0,904, no "0,9 o menos".
- [RECOMENDADO] Parámetros y CA-30: 11 h 1 min no es exacto en horas decimales; regla de redondeo a segundos enteros o formato hh:mm.
- [RECOMENDADO] CA-52: retraso sin definición medible; la línea 360 ("1 s → 3,5 h") usa el modelo sinusoidal y CA-52, el de la rampa.
- [RECOMENDADO] Hidrología: línea 93 (se recalibran) frente a línea 323 (valen sin recalibrar); CA-05a con "caudal × factor_pico_crecida"; "dos veces" en la línea 313.
- [RECOMENDADO] camara-y-controles (líneas 163 y 491): propagar antes de aprobar tiempo.
- [RECOMENDADO] Regla 4: ⌊f × días⌋ + 1 es el forzamiento de comparación, no cómo se colocan las tormentas en partida.
- [MENOR] CA-26: 661 ± 0,1 % no lo da la franja de 11 h 1 min (660,2); caso 11 "tres valores" frente a cuatro; casos numerados 17, 20, 18, 19; CA-18d sin clic en un botón de velocidad durante la guarda.
- Preguntas abiertas 1 y 2: remiten a otras especificaciones, pero falta que el usuario las aplace de forma explícita para APPROVED.
Huellas (git hash-object):
- docs/10-sistemas/partida/tiempo/especificacion.md: 022ee95cb83a17f3e7584478ab644bd9a25352f3
- docs/10-sistemas/partida/tiempo/pruebas.md: 694fd50aac0958625884660bf6e9a639b856b767
- docs/10-sistemas/agua/hidrologia/especificacion.md: bd2561ec0d9412077266c0e7fb675bad1f9ba203
- docs/10-sistemas/agua/hidrologia/pruebas.md: 7b2d90f312a2dd738c24d35cb91cf748aa4400db
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4e15a76fa99cd67f6c8429caf125e600218bed33
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 918a5ccd7ce2db841107b5a5e8faff6bf387021e
- docs/10-sistemas/logistica/caminos/especificacion.md: 31164b7a2b2d29ef4b550fe79251ee89d5ad3ca4
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 5374363725992a0829c2d24b5806eb385b29c1b2
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-24 (quinta, sesión independiente) — Verdict: NEEDS REVISION
Modo: full · Tamaño: L · Especialistas: systems-designer, qa-tester, world-builder, ux-designer, technical-artist, technical-director, creative-director (síntesis)
Bloqueos: 6 · Recomendaciones: 7 grupos · Veredicto anterior resuelto: sí (los 2 bloqueos y las 7 recomendaciones de la cuarta)
Resumen: Las decisiones del usuario están bien aplicadas y las cifras cuadran (CA-26, CA-30, CA-21c, CA-46, CA-52, F1–F4, totales de CA-40). Quedan bloqueos de precisión: tres criterios que una implementación correcta fallaría (CA-40 con Euler a 1/64, CA-35c, CA-32), comandos pendientes que el guardado pierde, el sol a 50x bajo el horizonte con la hora de día y la acción de Tab frente a cámara (aprobada).
Hallazgos:
- [BLOQUEO] CA-40: con la F3 literal de hidrología (P con la H del inicio del paso), Euler 1/64 → 1/128 cambia un 0,36 % (medido), no 0,13 %; la referencia a 1/64 sale P = 9,655, fuera de 9,59 ± 0,05. Basta 1/128 (frente a 1/256, 0,18 %) o la solución exacta. Por tormenta salen 4,78 y 4,81 mm.
- [BLOQUEO] CA-35c: `umbral_velocidad_real_frac` = 0,99 no se puede aceptar con umbral < ocultar ≤ 0,99.
- [BLOQUEO] CA-32: `1·5·101` da 606 pasos/s, por encima del `pasos_por_s_max` del test, y puede rechazarse por F4 nombrando otro dato.
- [BLOQUEO] Interacción (guardado, líneas 146 y 426): un comando emitido al cerrar el día se aplica en el paso siguiente (regla 12) y se pierde si se guarda en pausa a las 00:00; solo se guarda la cola del jugador.
- [BLOQUEO] Requisitos visuales (sol), CA-41b: a 50x el sol que se ve puede quedar bajo el horizonte con la hora de día (1,4–3,2 s con luz de día); el salto bajo el horizonte retrocede hasta ~13° frente a "nunca retrocede"; unidad del tope sin fijar.
- [BLOQUEO] Requisitos de interfaz (línea 384): "la misma acción que Tab" no lleva al aviso causante (camara-y-controles, líneas 136 y 166).
- [RECOMENDADO] Guardado y orden: contador de pasos e histéresis de avisos en el guardado; orden entre jugador, sistemas y mods; fases de suscriptores; "sin límite" frente a 2³¹; `paso_mundo_s` entero; sellado, secuencia y lote a Pendiente de arquitectura.
- [RECOMENDADO] Sol y luz: pausa y carga del seguidor; sol adelantado tras bajar de 50x; tope mínimo ≥ 1,4; filtro de primer orden con τ; "no llega a oscurecer" (87 %) y umbral de CA-52; validez a 100x; `luz_minima_noche` 0,02 frente a "a las 6:00 se ve"; presupuesto de sombras.
- [RECOMENDADO] CA-40 no detecta el mismo forzamiento (tormentas a 36,5 días naturales); f como fracción entera.
- [RECOMENDADO] pruebas.md: CA-19 (estado dentro de la guarda, teclado y clic), CA-18d encadenado, "durante el paso" en CA-24/24b/24c/29, CA-18b, 21c, 21d, 35b, 41, 41b, 47, 50; cobertura del caso 15, `luz_minima_noche`, interpolación y textos.
- [RECOMENDADO] Regla 5: "un año por año de calendario" vale desde el año 2 (el primer día parcial ya es decisión del usuario).
- [RECOMENDADO] Cruces: línea 150 frente a la pregunta 2 de hidrología abierta; evaporación libre (su pregunta 5); "desde 92 días" (91 da 1,0034); rango 10–90 que es 14–90 con las tormentas propuestas. Fuera de tiempo: CA-05b y CA-18a de hidrología prueban contra su regla 3.
- [RECOMENDADO] Interfaz: orden en cola que falla al reanudar y Ctrl+Mayús+Z sobre un plano en cola; celdas de En pausa automática; mensaje de guarda legible; velocidad real en pausa; "adaptado de WCAG"; avisos sin parpadeo; año de 6 cifras.
Huellas (git hash-object):
- docs/10-sistemas/partida/tiempo/especificacion.md: e9492bf4a056f53ca4862dea18e592e388391bb5
- docs/10-sistemas/partida/tiempo/pruebas.md: 365500deb228acf308dfd00f4e4eb09c0e480238
- docs/10-sistemas/agua/hidrologia/especificacion.md: 70a8b9379ec6e0831945d9d6a16d4331be5c7d52
- docs/10-sistemas/agua/hidrologia/pruebas.md: 02b748ca396a51b35bc460f98ac6c4bf73ff5f3d
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 778383df806238c0ff20a18d0bb36b0e504fbefb
- docs/10-sistemas/logistica/caminos/especificacion.md: 31164b7a2b2d29ef4b550fe79251ee89d5ad3ca4
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 5374363725992a0829c2d24b5806eb385b29c1b2
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445
