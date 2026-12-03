---
titulo: Revisiones — Tiempo de juego
sistema: partida/tiempo
estado: borrador
fecha: 2026-11-26
relacionados:
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/partida/tiempo/pruebas.md
---

# Revisiones — Tiempo de juego

## Cambio admin (2026-12-03): guardado y choques del manifiesto
- Propagación de `partida/guardado` (aprobada el 2026-12-03), propuesta 4: no se guarda en Detenido (caso 13) y dependencia cerrada. Decisiones del usuario; `estado` sin cambios.
- Alineación con el hietograma de ADR-0023 D7: la tormenta entra paso a paso durante su día; el texto del cierre del día ya no dice que hidrología la aplique al cerrar (regla 4, regla 12). La referencia del invariante de F2 (que la aplica entera al empezar el día) no cambia: es una regla de comparación entre calendarios.
- Pruebas: CA-23d (b1) alineado; CA-67 y CA-68 nuevos.

## Cambio admin (2026-12-01): propagación de ADR-0013
P-9: Parámetros nuevos `subpasos_por_dia_natural` = 4 y `R_h` = 20 (técnicos, guardados con la partida; subir n no mejora la precisión). Prueba nueva CA-66. `estado` sin cambios.

## Cambio admin (2026-11-30): revisión cruzada
**C-A11** aplicado: la regla 12 ya no deja pendiente quién escribe la posición del colono; es de `colonos/transporte` (regla 1) y los demás envían comandos de colocación. **IDs duplicados CA-18b/18c/23e**: ya estaban separados en `pruebas.md` (CA-18b/CA-18b2, CA-18c/CA-18c2, CA-23e/CA-23e2); se comprueba que no hay IDs repetidos en la tabla. `estado` sin cambios.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Decisión del usuario tras probar `prototypes/vida-de-un-colono` (fuente: `propuesta-tiempo-observable.md`, marcada como adoptada). Aplicado en modo admin; `estado` sin cambios.
- **Regla 4:** cinco clases. «Reloj del día» pasa a ser lo visible (×1); nueva clase **flujos de la actividad ×k** con k = `factor_calendario` (6,0875), sin parámetro nuevo: producción, consumo, obras, carga por viaje, práctica y desgaste. Opción C: el trabajo se ve a ritmo k; acumulador racional para actos discretos (6 o 7 por acto). Nuevo invariante: el total anual de cada flujo no depende de `dias_por_estacion`. La caducidad de la comida pasa a tasa lenta.
- **`duracion_dia_real_s` 240 → 600.** Derivados: año a 1x 10 h (antes 4 h), a 5x 2 h, a 50x 12 min; 0–16 años a 50x 3,2 h; franjas a 1x (resto 45,18 s/h, trabajo 27,11, noche 2,711); F4: 1x 1,33 / 2,21 / 22,1 pasos/s y 50x 120 (antes 300); andar visible 216 m/s a 1x (21,6 a 0,1x).
- **Regla 7:** nota del modo adaptativo (presentación, `interfaz/camara-y-controles` regla 21). **Pregunta 2:** resuelta en lo esencial (acarreo y riego ×k).
- **Pruebas:** recalculados CA-10, CA-12, CA-26, CA-35b, CA-38, CA-49, CA-55 y CA-56; nuevos CA-57 (acumulador), CA-58 (invariante anual) y CA-59 (acto de trabajo frente a andar).
- **Efecto a vigilar (ADR del bucle de pasos):** con el día de 600 s la latencia acotada exige a 0,1x `paso_mundo_s` ≤ 14,4 s (≤ 12 s por ser divisor de 1.800) o `paso_real_max_s` ≥ 4,167; antes 36 s y 1,667. A 1x el máximo es 79,7 s. `[PREGUNTA: aplicada la recomendada]` en la spec (regla 11 y pregunta 0).
- Incoherencia: §5 D18 de la descripción (la edita el usuario) dice 4 minutos. Las especificaciones de los dueños de cada flujo (necesidades, trabajo, recolección, obras…) son de otras sesiones.

## Cambio admin (2026-11-30): velocidades lentas 0,25x y 0,1x
Decisión del usuario tras probar `prototypes/vida-de-un-colono`. Aplicado en modo admin; `estado` sin cambios. `velocidades` pasa a 0,1 · 0,25 · 1 · 5 · 50 (5 valores, con el 1); 1x es la velocidad de referencia (franjas, reloj, velocidad al cargar), ya no «la primera». Lentas sin franjas (regla existente), luz, parpadeo y atraso sin cambio; F4 no sube (0,6 y 1,5 pasos/s). Efecto a vigilar: la latencia acotada a 0,1x exige `paso_mundo_s` ≤ 36 s o `paso_real_max_s` ≥ 1,667 (→ ADR). Teclas 1 a 5 en `interfaz/camara-y-controles`. Añadidos CA-55 y CA-56. `[PREGUNTA: aplicadas las recomendadas]`: teclas, franjas, reloj y latencia (spec, pregunta 0). Pendiente de propagar: CA-11 a CA-44 y CA-36/38/44 aún citan «1·5·50» (aclarado en la cabecera de pruebas); §5 D18 de la descripción dice «tres velocidades» (la edita el usuario).

## Cambio admin (2026-11-30): conflictos de arquitectura
C3 (aceptada la recomendada): regla 12, nuevo «paso diario diferido»: los estados diarios del día d de hidrología se evalúan en el paso R del día d + 1 (fase 3), con la foto del último paso del día d y la fecha del anuncio. C1: la numeración de fases del agua de ADR-0001 se reinterpreta como subfases de la fase 2 (ADR-0002). Prueba nueva CA-61. Sin cambio de `estado`.

## Cambio aprobado por el usuario (2026-11-28): jornada configurable por edificio
Aplicado por una sesión auxiliar de la principal (modo admin); `estado: aprobado` se mantiene. Solo una nota en la regla 6: la jornada propia que un edificio puede configurar (`colonos/necesidades`, regla 5b) no cambia las franjas de ritmo, que siguen el horario por defecto (pregunta 20 de necesidades, recomendada, abierta). Sin cambios en fórmulas, parámetros ni `pruebas.md`.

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

## Revisión — 2026-11-24 (sexta, sesión independiente) — Verdict: NEEDS REVISION
Modo: full · Tamaño: L · Especialistas: systems-designer, qa-tester, world-builder, ux-designer, technical-artist, technical-director, creative-director (síntesis)
Bloqueos: 4 · Recomendaciones: 8 grupos · Veredicto anterior resuelto: sí (los 6 bloqueos de la quinta)
Resumen: Los arreglos de la quinta se sostienen y todas las cifras cuadran (CA-40 simulado: exacta P = 9,587 y E = 50,207/50,292; Euler 1/64 → 1/128 un 0,35 % y 1/128 → 1/256 un 0,18–0,19 %; CA-52, regla 5, F1–F4, CA-46). Quedan dos contradicciones del sol (el salto desde el horizonte y la luz fija), una ambigüedad de orden en la regla 12 y el CA-28 de hidrología sin propagar.
Hallazgos:
- [BLOQUEO] CA-41b y requisitos visuales (L370–371): la excepción al tope exige los dos soles bajo el horizonte en los dos fotogramas, pero el salto sale del sol que se ve en el horizonte (elevación 0); falta «< 0» o «≤ 0». El escenario (9,6 s a 50x) no llega nunca a la espera en poniente y el control negativo 2 no se ejercita. «Puede retroceder unos grados» está obsoleto.
- [BLOQUEO] Luz fija (L375–376) frente a las reglas del sol: avanzar solo hacia delante hasta media mañana pasa bajo el horizonte con luz de día o espera en poniente para siempre; «media mañana» sin hora.
- [BLOQUEO] Regla 12 (L112): no dice si el paso diario de hidrología y caminos cambia su estado en el paso k o va como comando en k+1; el caso 5 y CA-23d presuponen k.
- [BLOQUEO] Cruce: CA-28 de hidrología (su pruebas.md L98) dice «basta 1/64» frente al CA-40 de tiempo (1/128).
- [RECOMENDADO] Regla 10 y Pendiente de arquitectura: orden rechazada al aplicarse (¿registro?, qué ve el jugador); estado que el guardado necesita para el mismo hash (secuencias, registro, RNG, histéresis, mods con estado); fases de suscriptores.
- [RECOMENDADO] pruebas.md: gancho de test para «durante el paso» (CA-19b, CA-24*, CA-29); CA-19 Detenido con 5x inalcanzable y celdas de la guarda; CA-35c 0,99/0,99 y cifras «fuera de rango»; CA-36b comando acumulativo; CA-41 no discrimina; CA-27 orden de recorrido; CA-52 «profundidad»; margen de CA-40; invariante en el primer día parcial y tormenta que desborda W_max; huecos de cobertura.
- [RECOMENDADO] Parámetros: `umbral_velocidad_real_frac` 0,98 en el ruido de CA-21c; mínimo de 1,4°/s solo con día de 240 s (validación derivada); `filtro_luz_s` = 0 y `luz_minima_noche` = 1 dividen por cero; `luz_minima_noche` 0,02 frente a «a las 6:00 ya se ve».
- [RECOMENDADO] Regla 4: referencia con total 0 (piso); f ∈ [0, 1) racional; «mismo forzamiento» no es el mismo instante natural con 15 días.
- [RECOMENDADO] Sol: espera en poniente al bajar de 50x a 1x (hasta ~159 s); disco y cielo; seguidor en pausa y al cargar; 87 % según la forma de la curva (87–89 %, 80 % con escalón).
- [RECOMENDADO] Interfaz: Pausar en En pausa automática pierde el aviso; mensaje de la guarda ilegible; acción propia del indicador en cámara y controles; Ctrl+Mayús+Z sobre un plano en cola.
- [RECOMENDADO] Hidrología: validar tormentas con `dias_por_estacion` del guardado; pico bajo el caudal base escalado (su pregunta 2); F7 y `k_descarga` con factor 9,13.
- [RECOMENDADO] Arquitectura: coste de un paso diario pesado frente a la interfaz que responde; interpolación de posiciones.
- [MENOR] `paso_mundo_s` y `dias_anio_natural` como float; 2³¹ frente a 64 bits; «más de 9» (9,13); 660 frente a 852 pasos/s; 50 frente a 55 años; CA-30 0,9958; CA-47 circular; CA-40 «la diferencia»; hidrología L93 «la mitad».
Huellas (git hash-object):
- docs/10-sistemas/partida/tiempo/especificacion.md: 342a48adbd61b433f4b940c8347338b503857ea5
- docs/10-sistemas/partida/tiempo/pruebas.md: 06ce226cfe11ce1782de878059da4090543eedc2
- docs/10-sistemas/agua/hidrologia/especificacion.md: 70a8b9379ec6e0831945d9d6a16d4331be5c7d52
- docs/10-sistemas/agua/hidrologia/pruebas.md: 02b748ca396a51b35bc460f98ac6c4bf73ff5f3d
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 778383df806238c0ff20a18d0bb36b0e504fbefb
- docs/10-sistemas/logistica/caminos/especificacion.md: 31164b7a2b2d29ef4b550fe79251ee89d5ad3ca4
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 5374363725992a0829c2d24b5806eb385b29c1b2
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-25 (séptima, sesión independiente) — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: systems-designer, qa-tester, world-builder, ux-designer, technical-artist, technical-director, creative-director (síntesis)
Bloqueos: 3 · Recomendaciones: 6 grupos · Veredicto anterior resuelto: sí (los 4 bloqueos de la sexta)
Resumen: Las cifras y los cruces con hidrología, caminos y generación del mapa cuadran (F1–F4, reglas 3 y 5, CA-06 a CA-46, tránsito de la luz fija en 30 s). Quedan tres bloqueos: la regla 12 no distingue el paso diario interno del suscriptor que emite comandos ni dice qué fecha leen los procesos por paso; el bloque del sol y la luz vuelve a contradecirse con datos válidos y deja CA-41b y CA-41d imposibles; y una orden en cola invalidada al reanudar no tiene regla. El creative-director propone sacar el sol y la luz a una especificación de presentación, porque afinarlo otra vez no converge.
Hallazgos:
- [BLOQUEO] Regla 12 (L110–114): «paso diario» y «suscriptor que emite comandos» sin definir; mods de código sin posición frente a los pasos diarios internos (L427 frente a L428); fecha que leen los procesos por paso (entrada del río) dentro del paso que cierra el día: con la del día nuevo, el pico pierde 1/1440 de volumen. Caminos (L234) exige el orden hidrología → caminos.
- [BLOQUEO] Sol y luz (L362–379), CA-41b, CA-41d: con 100x y día de 60 s el sol que se ve pasa ~18 s de cada 80 días bajo el suelo con luz de día; desactivar la luz fija a mitad del tránsito da 15 s de luz de día con el sol bajo el suelo; CA-41d ±1 % falla con el filtro (desvío 13–18 %); CA-41b sin curva de referencia (salida y puesta) y con ~12 causas; mínimo de 1,4°/s y `luz_minima_noche` 0,02 sin resolver desde la sexta.
- [BLOQUEO] Regla 8 y regla 10: orden en cola que una anterior invalida al reanudar (qué ve el jugador, si entra en el registro); retirar una orden con dependientes. Era recomendado en la sexta.
- [RECOMENDADO] Guardado y determinismo: estado para el mismo hash (RNG, secuencias, estado de sistemas y mods, hash de data/, mods y versiones, guardar en Detenido); orden entre orígenes; RNG inyectado en ModApi; cargar con mods distintos.
- [RECOMENDADO] Rendimiento (→ ADR): paso diario pesado frente a la regla 11; F2 racional desborda int64 hacia 2⁴⁰ pasos; latencia de pausa hasta 15,5 s con datos extremos (validar F1 × `paso_mundo_s` / 3600 ≤ 1 s); tope de pasos por fotograma.
- [RECOMENDADO] Redacción: L58 frente a L53 (primer paso diario 4,5656); L20 falso en el año 1; entrada del río fuera del paso diario; sellado duplicado (regla 10 y L425–426); mecanismo a Pendiente de arquitectura; dominio de f; constantes de validación sin declarar; 660 frente a 852 pasos/s.
- [RECOMENDADO] Interfaz: Pausar en En pausa automática pierde la causa; acción del indicador sin tecla en cámara y controles; mensaje de la guarda efímero; marca «no ha pausado» falsa en pausa; aviso sin pausa sin rastro; «midiendo» en pausa; pantallas de Detenido y error; Ctrl+Mayús+Z sobre un plano en cola; contador de órdenes sin lista.
- [RECOMENDADO] pruebas.md: CA-35b/35c sin fixture exacto ni frontera de 0,03 en coma flotante; CA-18d en una ejecución; CA-07, 01, 08, 10 y 49 sin override de las 00:00 (verificar); CA-28 de hidrología y CA-40 sin recorte a W_max; criterios con varias causas; CA-47 circular; cobertura de llegada cruzada, Δ del primer día, edad del año 1, casos 11 y 15, sol en pausa y carga.
- [RECOMENDADO] Hidrología y caminos: CA-05b y CA-18a de hidrología frente a su F1; relojes de caminos (su L541) abiertos; rescate «al empezar cada día» de caminos fuera de la regla 12.
Huellas (git hash-object):
- docs/10-sistemas/partida/tiempo/especificacion.md: 6ac06a1d962bc665f6fc02485cf8267d354c71e3
- docs/10-sistemas/partida/tiempo/pruebas.md: d090e3cf06d21a01c2d2b71d8a49da0d4ece8d77
- docs/10-sistemas/agua/hidrologia/especificacion.md: 70a8b9379ec6e0831945d9d6a16d4331be5c7d52
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 778383df806238c0ff20a18d0bb36b0e504fbefb
- docs/10-sistemas/logistica/caminos/especificacion.md: 31164b7a2b2d29ef4b550fe79251ee89d5ad3ca4
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 5374363725992a0829c2d24b5806eb385b29c1b2
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-25 (octava, sesión independiente) — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: systems-designer, qa-tester, world-builder, ux-designer, technical-director, creative-director (síntesis)
Bloqueos: 7 · Recomendaciones: 6 grupos · Veredicto anterior resuelto: sí (los 3 bloqueos de la séptima)
Resumen: Las fases de la regla 12 y el traslado de la luz se sostienen; los valores cruzados con hidrología y caminos coinciden y las cifras de la latencia (L113, CA-21e) cuadran. Fallan los bordes de las fases (fase 2 sin orden, rescate de caminos sin fase, clima frente a la fecha en la fase 4, guardado limitado a la fase 4) y varios criterios que los datos propuestos hacen falsos o no verificables.
Hallazgos:
- [BLOQUEO] Regla 12, fase 2 (L121): sin orden fijo; sin él no hay orden total de comandos.
- [BLOQUEO] Regla 12 y caminos (L122, L419; caminos L132, L239): el rescate por paso no cabe en ninguna fase y el reintento «al empezar cada día» no es la fase 3; el rescate mueve colonos frente a «escribe solo su propio estado».
- [BLOQUEO] Regla 12 y caso 5: clima cambia de estación en la fase 3 y la fecha en la fase 5; los mods de la fase 4 ven clima nuevo con fecha vieja.
- [BLOQUEO] L127 y L163 frente a L449: el guardado solo lleva los comandos de la fase 4; los emitidos en las fases 2 y 3 se pierden.
- [BLOQUEO] CA-35 y CA-35c, Parámetros: 900 s da 1,13 s por paso y 60 s a 50x da 1.200 pasos/s; el mínimo 0,25 de `paso_real_max_s` rechaza la propuesta (0,301 s); F1 conserva 928 s/h.
- [BLOQUEO] Interfaz y CA-43d: reloj de 10 en 10 min a 1x cambia ~5,5 veces/s de noche; a 50x la hora entera, 5 veces/s.
- [BLOQUEO] CA-23e (escritura rechazada no observable, 4 causas, comparador sin fijar, sin criterio de fase 3) y CA-23f (ε_v sin definir).
- [RECOMENDADO] Tiempo: fase 6 Simulation/Game; latencia en enteros; primer día sin cierre anterior; origen de suscriptores no mod; factor fijo en el asentamiento; guarda que cuenta desde el primer fotograma visible.
- [RECOMENDADO] Guarda: texto que cambia a «ya puedes reanudar»; solo las acciones que reanudan disparan la guarda; texto redactado para camara-y-controles choca con su L369 y L482.
- [RECOMENDADO] pruebas.md: CA-15f (aviso de O1), CA-18b a CA-18f, CA-21, CA-22, CA-22b NOT ASSESSED, CA-53 binario, fase 6 sin criterio, latencia sin criterio de efecto, carga con otro calendario.
- [RECOMENDADO] ADR: clasificación del estado para el hash; validación pura; hash de control por día; motivo como código; `paso_mundo_s` < 199 s con el día de 240 s.
- [RECOMENDADO] Hidrología: instantánea publicada al final de la fase 3; tormenta sumada a las 24:00. Interfaz: lista de la cola, Pausar en En pausa automática, Detenido, datos no válidos, Supr en Editar.
- [MENOR] L437 desbordamiento (≈ 1,05·10¹⁴ pasos, no 2⁴⁰); `dias_anio_natural` float; L74 luz; «tick»/«paso»; CA-02; CA-51 23:59–00:00; 24:00/24:01; ms frente a s. CA-30 0,9957 es correcto.
Huellas (git hash-object):
- docs/10-sistemas/partida/tiempo/especificacion.md: 2e93bf906fd5da4e99222f7fe5c4045de1cd10e1
- docs/10-sistemas/partida/tiempo/pruebas.md: 1da0a0afb7cdc55bb9a30ffa0eed2af360445033
- docs/10-sistemas/agua/hidrologia/especificacion.md: 16dcc90796899498627a1a5f3b226390e9974ce6
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: b5c85462ad97ca27388bb55159b1a28e9402749d
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: cc8b5888dc94e7d77d3dc73a6965a98f724c8eb7
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 5374363725992a0829c2d24b5806eb385b29c1b2
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-25 (novena, sesión independiente) — Verdict: NEEDS REVISION
Modo: full · Tamaño: S · Especialistas: systems-designer, qa-tester, technical-director, ux-designer, world-builder, creative-director (síntesis)
Bloqueos: 2 · Recomendaciones: 4 grupos · Veredicto anterior resuelto: sí (los 7 bloqueos de la octava)
Resumen: Revisión de confirmación. Los 7 arreglos de la octava cierran sin abrir bloqueos de diseño graves; las cifras nuevas (796,8 s, 199,2 s, 0,625 s, 0,301 s, 1.200 pasos/s, CA-21e, CA-35, CA-35b) y los cruces con hidrología y caminos cuadran, y no quedan restos de «clima en fase 3» ni de «comando en el mismo paso». Quedan un criterio que no aísla su causa y el orden de entrega de la fase 4.
Hallazgos:
- [BLOQUEO] pruebas.md CA-34 (L100) y CA-30(e) (L96): con día de 240 s y `paso_mundo_s` = 1.800 el paso dura 9,04 s y también se rechaza por latencia (regla 11); el test no aísla «no es múltiplo del paso».
- [BLOQUEO] Regla 12, fase 4 (L119, L125): con día, estación y año en el mismo paso y varios suscriptores, no se fija si se entrega por anuncio o por suscriptor; cambia el orden de los comandos y el hash.
- [RECOMENDADO] Regla 12: contador de pasos frente a la fecha en la fase 3 (4,565625 × 1079/1080 si no incluye el paso k); L130 «nadie ve la fecha nueva» falso para la fase 6; L128 «el rescate mueve colonos» frente a «escribe solo su estado»; cambios de estación de suelo, vegetación, cultivos y caminos sin fase; comandos de sistemas y mods que dejan de valer en k + 1; orden total de procesos (el technical-director lo da como bloqueo; L453 lo deja al ADR).
- [RECOMENDADO] Interfaz: a 50x el reloj no da la hora frente a L388 (luz fija); a qué sitio lleva el aviso agrupado; vida del aviso informativo (de interfaz/avisos); formato exacto de `duracion_dia_real_s` y `paso_real_max_s`.
- [RECOMENDADO] pruebas.md: CA-23g nuevo (fase 2 con orden fijo y rescate último); CA-23e(c) y CA-23e2 sin comparador del error; CA-15f(b) sin pausa automática activa en el GIVEN; dato que nombra el rechazo por F4 (CA-32, CA-35); CA-21e frontera exacta y `pasos_por_s_max`; dividir CA-18d, CA-23c, CA-23d (más el cambio de año) y CA-43d (más el truncado a 5x); CA-36b y CA-36c con comando que cambie el hash y comando de fase 3.
- [RECOMENDADO] Hidrología y caminos: «paso hidrológico» sin definir y «se ve desde el paso siguiente» falso para caminos en la fase 3 (hidrología L142, L144); «Cortado y Construido» sin fase (caminos L235).
- [MENOR] 0,30 frente a 0,3012; «796 s» sin condición; Σ mínimo inalcanzable; L442 solo fase 3; tablas L161, L324 y L328; citas a caminos L234 en vez de L239; L124 sin el decaimiento; reloj que retrocede al reanudar; hidrología «ocho revisiones» y «tick» en su L425.
Huellas (git hash-object):
- docs/10-sistemas/partida/tiempo/especificacion.md: 398d327facb18d17edcfad0195b502d4661c9e81
- docs/10-sistemas/partida/tiempo/pruebas.md: 27ff8f565bdb353f04859f7bc71bd2af555fa96b
- docs/10-sistemas/agua/hidrologia/especificacion.md: 7e9e83a6e98f9adec83b3c53c202ae6a8c893823
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 0242369bd78ecae41bd45d790999fd580063f4d8
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: 67c0c0346b7752a202e7cfcbef6ed23911045ee3
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 5374363725992a0829c2d24b5806eb385b29c1b2
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-25 (décima, sesión independiente) — Verdict: NEEDS REVISION
Modo: full · Tamaño: S · Especialistas: systems-designer, qa-tester, technical-director, world-builder, ux-designer, creative-director (síntesis)
Bloqueos: 2 · Recomendaciones: 4 grupos · Veredicto anterior resuelto: sí (los 2 bloqueos de la novena)
Resumen: Revisión de confirmación. CA-30(e) y CA-34 aíslan ya «no es múltiplo del paso» (1,25 s por paso, 40 pasos/s a 50x) y la fase 4 entrega por anuncio y dentro por identificador (CA-23e(e)). No se abre ningún bloqueo de diseño; quedan dos criterios mal escritos y la relación entre el contador y la fecha dentro del paso.
Hallazgos:
- [BLOQUEO] pruebas.md CA-43d(d) (L119): «se elige 5x en pausa» reanuda según la tabla de estados (L142); el criterio es imposible.
- [BLOQUEO] pruebas.md CA-15f(d) (L60): «después vuelve a O1» impone un ciclo que L412 no decide; «orden de cola» no vale para órdenes rechazadas dadas corriendo (L412; trazado L198).
- [RECOMENDADO] Regla 12: el contador cuenta el paso k desde la fase 3 (L125) frente a fecha y hora derivadas del contador (L168, L445); sin regla para los pasos que no cierran el día; sin criterio de lo que lee un paso diario interno (CA-23d(f)).
- [RECOMENDADO] Propagación: caminos no declara el reinicio del aviso por estación (sin año, un corte en primavera del año 2 no avisaría; islas, su L134); orden de suelo, vegetación y cultivos frente a hidrología en la fase 3; extracciones de hidrología en fase 1, fase 2 o F0 (su L142, L144, L139); trazado sin rechazo de órdenes dadas corriendo ni tecla del aviso agrupado.
- [RECOMENDADO] Mods y ADR: mods solo en la fase 4; identificadores únicos entre mods y suscriptores; rechazo atómico y error de emisor fuera del hash.
- [RECOMENDADO] pruebas.md: una causa por test en CA-23d, CA-15f, CA-18d, CA-23g (13:00 sin THEN) y CA-23e(e); CA-23d(e) sin cambio de año; CA-34 primera parte sin `paso_mundo_s`.
- [MENOR] L116 «< 199 s» frente a ≤ 199,2 y divisor de 1.800 (180 s); L409 «si se pulsa una tecla»; dos avisos de rechazo en un fotograma a 50x; reloj de noche a 1x hasta ~27 min atrasado; CA-21e 1,0218; CA-30(g), CA-23h(c), CA-43d(e), CA-36b con dos aserciones; hidrología L315 «nueve revisiones»; «Cortado» con dos sentidos.
Huellas (git hash-object):
- docs/10-sistemas/partida/tiempo/especificacion.md: 500da59118ae8b3ede952be2a401f2af7c9dc004
- docs/10-sistemas/partida/tiempo/pruebas.md: 1cccd572f9f8ee05f0eeb34c5400b8ea6644ef53
- docs/10-sistemas/agua/hidrologia/especificacion.md: f2053869a7a50815a3e22ac606d62335ab7f5cfe
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: f12f9193586711f7bf5d6e50ed6f90ee7e0242a3
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: 537b37e518aa45b6d9c7061fe8f0fd33de574958
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 5374363725992a0829c2d24b5806eb385b29c1b2
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-25 (undécima, sesión independiente) — Verdict: NEEDS REVISION
Modo: full · Tamaño: S · Especialistas: systems-designer, qa-tester, ux-designer, creative-director (síntesis)
Bloqueos: 1 · Recomendaciones: 3 grupos · Veredicto anterior resuelto: sí (los 2 bloqueos de la décima)
Resumen: Revisión de confirmación. CA-43d(d1–d3) y el ciclo de CA-15f(d1–d3) y CA-27 cierran los dos bloqueos de la décima. La regla 12 «Contador y fecha dentro del paso» no se contradice con el resto, y sus cifras (4,565625; 7,86302083; 7,86724826) cuadran. Solo CA-48b choca con ella.
Hallazgos:
- [BLOQUEO] pruebas.md CA-48b (L126): en la fase 2 el paso que termina a las 06:00 del año 2 lee 86.399 pasos (edad 0); el criterio solo vale si la edad se lee entre pasos, y la regla 5 no lo decía.
- [RECOMENDADO] Regla 12: faltan criterios de las fases 1, 4 y del paso de cierre con las fases 2 y 3; la fase 5 sin lectura declarada; la fecha de las fases 3-4 no se deriva del contador (ADR); prohibir la diferencia del contador en procesos por paso; F2 sin remisión.
- [RECOMENDADO] pruebas.md: ciclo con 3 elementos y posiciones distintas, acción en el componente real y regla del «primero» de las causas de la pausa automática (CA-15f(d), CA-27); CA-15f(f) solo con el gancho de L33, sin 50x ni pausa manual en el GIVEN; CA-15f(g) con O3 y O4 sin definir; utilidad de CA-39 que no llega a las 23:59 ni a las 00:00 desde las 6:00 ni fija el cierre anterior; CA-23g(e) con 3 aserciones; CA-27 con un tercer aviso sin GIVEN.
- [RECOMENDADO] Interfaz: salto de precisión del reloj al pausar y reanudar frente al límite de 2 cambios por segundo; contrato de dos avisos de rechazo en un mismo fotograma (apilar); botón con foco por teclado frente a clic durante la guarda.
- [MENOR] CA-21e 1,021 s (no 1,022); L115 796,8 s; L450 «64 bits» frente al tipo del ADR; casos 5 y 18 sin remisión a L125; aserciones múltiples en CA-15f(b1), (e), CA-15g, CA-43d(d3) y CA-23d(b1); «reanuda» sin guarda en CA-16 y CA-18; CA-15e «llegan»; emisores de CA-23h; mensaje de «6,5» en CA-34; reinicio del plazo del texto de la guarda; ciclo con una causa ya resuelta.
Aplicado en la misma sesión (decisiones del usuario, 2026-11-25): la edad se deriva del contador al leerla, entre pasos (regla 5; CA-48b); los cambios de precisión del reloj al pausar y reanudar no cuentan para el límite (Interfaz; CA-43d(e3), (e4)). También: fase 5 en la lectura del final del paso; procesos por paso sin diferencia del contador; remisión de F2; L450 (tipo como propuesta y fecha de las fases 3-4); 796,8 s; CA-21e 1,021; CA-15f(g1–g3) con O3 y O4 definidas; CA-23g(e1–e3); CA-23d(g) (4,561397569 en la fase 2 del cierre del día 1); CA-23e(h) (4,565625 en la fase 4). Quedan como recomendados los demás.
Huellas (git hash-object, antes de aplicar los arreglos):
- docs/10-sistemas/partida/tiempo/especificacion.md: fb6e9eadfa0c2324d3d84e9dafde8183647f3950
- docs/10-sistemas/partida/tiempo/pruebas.md: ddfa3f26b0a49a1bc457b7491d9983fd22576e12
- docs/10-sistemas/agua/hidrologia/especificacion.md: f2053869a7a50815a3e22ac606d62335ab7f5cfe
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 7a46e9dfc6d59e66537928ddf3341bf3c743c071
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: 537b37e518aa45b6d9c7061fe8f0fd33de574958
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 5374363725992a0829c2d24b5806eb385b29c1b2
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-25 (duodécima, sesión independiente) — Verdict: NEEDS REVISION
Modo: full · Tamaño: S · Especialistas: systems-designer, qa-tester, ux-designer, creative-director (síntesis)
Bloqueos: 2 · Recomendaciones: 4 grupos · Veredicto anterior resuelto: sí (el bloqueo de CA-48b de la undécima)
Resumen: Revisión de confirmación. La regla 5 (edad derivada del contador al leerla) cierra el bloqueo de CA-48b y es coherente con la regla 12 y F2; todas las cifras nuevas cuadran. Los dos bloqueos nuevos salen de la regla del reloj al pausar y reanudar (L413), añadida en la undécima.
Hallazgos:
- [BLOQUEO] pruebas.md CA-43d(e3)(e4) (L119): imposible en una ejecución real; a 1x a las 14:47 (franja de trabajo) el texto no pudo cambiar a 14:40 hace 100 ms (~1,26 s), y de día, 100 ms después de un cambio, pausar no cambia el texto.
- [BLOQUEO] Requisitos de interfaz L413 frente a la regla 11 (L114) y el caso 6 (L300): «el texto cambia en el fotograma siguiente a la acción» sin decir qué hora muestra, si la pausa solo hace efecto al terminar el paso en curso (14:47 → 14:48; 23:59 → día siguiente 00:00).
- [RECOMENDADO] Reloj: si un cambio exento reinicia el plazo de 0,5 s; CA-43d(e2) frente a (e3)(e4); pausa automática y cambio de velocidad corriendo sin exención; sincronía reloj, indicador y botones. Desacuerdo: Espacio repetido dentro de la latencia de la pausa (L147, L152), bloqueo para ux-designer, recomendado para creative-director (anterior al arreglo, ≤ 0,301 s, recuperable).
- [RECOMENDADO] Edad: L58-59 la lista entre las tasas con cadencia, contra L70; efectos de la edad (adulto, muerte) sin fase; el requisito no llega a ciclo-de-vida (L335, acciones pendientes); CA-48 y CA-48b circulares con un doble que ya deriva la edad.
- [RECOMENDADO] pruebas.md: CA-48b con la frontera 365,25 en coma flotante (comparación exacta); CA-23e(h) no distingue contador y anuncio el día 1 (medir el día 2: 10,653125 frente a 6,0875); ModApi sin acceso declarado al contador.
- [MENOR] L54, L312, L21 «aplica edad»; L70 desfase solo de los colonos iniciales; L134 cadencias de N pasos en fase 2; CA-48b «hasta el año 2», «paso anterior» y dos aserciones; CA-23d(g) y CA-23g(e2) con dobles fuera del GIVEN; CA-21e franjas ambiguas; ancho del reloj a 50x; pausar sin cambio de texto.
Aplicado en la misma sesión (decisiones del usuario, 2026-11-25): el cambio del reloj se ve en el fotograma en que la acción hace efecto, con la hora del final del paso, a la vez que el indicador y los botones (Interfaz; CA-43d(e8), (e9)); la exención cubre pausar, reanudar, elegir velocidad corriendo y la pausa automática, y reinicia el plazo de 0,5 s (Interfaz; CA-43d(e2) acotado a (a)-(c), (e5)-(e7)); CA-43d(e3)-(e7) pasan a test del formateador con entradas sintéticas; Espacio y las teclas de velocidad actúan sobre el estado pedido, y una pausa anulada no gana a un aviso crítico (Estados; CA-18g). Quedan como recomendados los demás (edad, CA-48b, CA-23e(h), menores).
Huellas (git hash-object, antes de aplicar los arreglos):
- docs/10-sistemas/partida/tiempo/especificacion.md: f919bf7c716c9afca712c48945d35cda09d3f311
- docs/10-sistemas/partida/tiempo/pruebas.md: e2a0ea354dfff21c7478f012c7dcb4cb469b9e83
- docs/10-sistemas/agua/hidrologia/especificacion.md: f2053869a7a50815a3e22ac606d62335ab7f5cfe
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 7a46e9dfc6d59e66537928ddf3341bf3c743c071
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: 537b37e518aa45b6d9c7061fe8f0fd33de574958
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 5374363725992a0829c2d24b5806eb385b29c1b2
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-25 (decimotercera, sesión independiente) — Verdict: NEEDS REVISION
Modo: full · Tamaño: S · Especialistas: systems-designer, qa-tester, ux-designer, creative-director (síntesis)
Bloqueos: 2 · Recomendaciones: 5 · Veredicto anterior resuelto: sí (los dos bloqueos de la duodécima)
Resumen: Revisión de confirmación. El estado pedido es coherente con la tabla de estados, la guarda de la regla 9, el caso 6 y CA-19, y la exención casa con la latencia de un paso. Los dos bloqueos nuevos están en CA-43d, que el propio arreglo dejó en contradicción con L415; se corrigen con texto. El estado pedido dejaba huecos que se cierran con decisiones del usuario.
Hallazgos:
- [BLOQUEO] pruebas.md CA-43d(d)/(d1): «se pausa a 1x a las 14:47 → muestra 14:47» sin resultado único; pulsada durante el paso 14:47–14:48, L415 y (e8) piden 14:48.
- [BLOQUEO] pruebas.md CA-43d(e3)-(e6) «fotograma siguiente» frente a L415 y (e8)(e9) «el fotograma en que hace efecto»: un formateador un fotograma tarde pasa (e3) y falla (e8).
- [RECOMENDADO] Estados L153 y Interfaz L415: lo pedido no se ve hasta que hace efecto (≤ 0,301 s con los valores propuestos, hasta `paso_real_max_s` con datos válidos) y repetir la tecla lo anula. Desacuerdo: bloqueo para ux-designer; recomendado para systems-designer y creative-director (ya anotado en la duodécima, recuperable, L415 decidida por el usuario).
- [RECOMENDADO] Estados: velocidad pendiente y aviso crítico en el mismo paso, con dos destinos en la tabla; botones fuera de L153; cuándo cambia la velocidad elegida (L142, L154).
- [RECOMENDADO] pruebas.md: faltaba la velocidad anulada (3 y luego 1); CA-43d(e8)(e9) no eran test del formateador.
- [MENOR] Ventana de velocidad real (L110): si se reinicia al pulsar o al hacer efecto, y con una acción anulada; CA-18g(a2) sin hora fijada; frontera 23:59 → 00:00 con la pausa pendiente; redacción de CA-19 (cuándo se comprueba en Corriendo) y CA-19b; frontera de fotograma de CA-43d(e7); CA-24 no comprueba el reloj en 00:00.
Aplicado en la misma sesión (decisiones del usuario, 2026-11-25): todas las acciones de pausa y velocidad, por cualquier entrada, actúan sobre el estado pedido; la velocidad elegida cambia al pulsar; con una velocidad pedida y un aviso crítico en el mismo paso gana la pausa automática y la elegida queda en i; los botones marcan lo pedido desde el fotograma de la acción («Pausando…»), y el reloj y el indicador de estado cambian al hacer efecto (Estados L142, L153, nota nueva tras L156; Interfaz L415 y viñeta nueva). pruebas.md: CA-43d(d) con la pausa que hace efecto al terminar el paso de 14:46 a 14:47; (e3)-(e6) «en el fotograma en que recibe el estado»; (e7) con la frontera de fotograma; (e8)-(e10) como test integrado, con la marca de lo pedido; CA-18g con la hora fijada y los casos (d)-(h). Acción pendiente nueva para `interfaz/camara-y-controles` (modo admin). Quedan como menores: la ventana de L110, la frontera 23:59 → 00:00, CA-19, CA-19b y CA-24.
Huellas (git hash-object, antes de aplicar los arreglos):
- docs/10-sistemas/partida/tiempo/especificacion.md: 50dcf7ac24c333de6610e623e0c623d71dd3062c
- docs/10-sistemas/partida/tiempo/pruebas.md: b1c6ab6d7a864332623057b8916148a226c1d888
- docs/10-sistemas/agua/hidrologia/especificacion.md: f2053869a7a50815a3e22ac606d62335ab7f5cfe
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 7a46e9dfc6d59e66537928ddf3341bf3c743c071
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: 537b37e518aa45b6d9c7061fe8f0fd33de574958
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 5374363725992a0829c2d24b5806eb385b29c1b2
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-25 (decimocuarta, sesión independiente) — Verdict: NEEDS REVISION
Modo: full · Tamaño: S · Especialistas: systems-designer, qa-tester, ux-designer, creative-director (síntesis)
Bloqueos: 2 · Recomendaciones: 9 · Veredicto anterior resuelto: sí (los dos bloqueos de CA-43d de la decimotercera)
Resumen: Revisión de confirmación. CA-43d(d)/(d1) tiene resultado único, (e3)-(e6) casan con (e8)(e9), y L157 es coherente con «gana Pausar» y CA-19b. La descripción del juego solo cambió `estado:` a aprobado, sin contenido. Los bloqueos nuevos salen de que L142 cambió el sentido de «velocidad elegida» mientras el resto del documento la seguía usando como velocidad de los pasos; el creative-director propone un único bloque de definiciones (estado efectivo, estado pedido, velocidad elegida) del que salga lo demás.
Hallazgos:
- [BLOQUEO] Requisitos de interfaz L410 («la precisión depende solo de la velocidad elegida») + Estados L142 («cambia al pulsar») frente a L416, CA-18g(h2) y CA-43d(e6): dos implementaciones fieles dan resultados distintos. Lo mismo en la regla 11 (L108-111, «velocidad pedida»: la velocidad real caería al 2 % durante el paso pendiente), L147 y el contrato de datos (L177, L343, L392). Unánime.
- [BLOQUEO] CA-18g(d) frente a L419, L93 y CA-18d(c)(d)(g): no está definido si el botón de pausa alterna (con un «botón Reanudar» que no existe). Desacuerdo: bloqueo para qa-tester y creative-director; recomendado para systems-designer.
- [RECOMENDADO] CA-18g(a2) y CA-43d(e9): «Pausa» está contenido en «Pausando…»; la aserción debe ser sobre el estado efectivo. Desacuerdo: bloqueo para qa-tester, menor para ux-designer; recomendado obligatorio para creative-director.
- [RECOMENDADO] L142 y L154 frente a la guarda (CA-18d(b3)); L416, L417 y L419: el indicador cambia dos veces; «velocidad pedida» en el indicador se confunde con la efectiva; marca de lo pedido cuando gana la pausa automática ((g3)); aserción de la marca de velocidad; CA-18g(c)(g) sin enfriamiento; CA-18g sin instantes de las pulsaciones; CA-43d con entradas sintéticas incompletas y sin tipo de test en (a)-(d).
- [MENOR] CA-43d(e7) frontera en coma flotante; (e10) con dos aserciones y «hasta (e9)»; (e8) «Pausar» sin entrada; aserciones dobles en CA-18g; «igual que (b)»; falta el caso «3, Espacio y X»; «en ningún fotograma» sin límite; L157 «queda en i» redundante; acción pendiente L482 incompleta.
Aplicado en la misma sesión (decisiones del usuario, 2026-11-25): bloque «Definiciones» al principio de Estados (estado efectivo y velocidad efectiva, estado pedido, velocidad elegida aceptada salvo en Detenido y con la guarda, y qué lee cada parte), con remisiones en la tabla (Corriendo a la velocidad efectiva), las notas, la regla 7, la regla 9 (guarda: el botón de pausa no reanuda), la regla 11 y el caso 7 (velocidad efectiva; la ventana se reinicia al hacer efecto, no con una acción anulada: cierra el menor de L110 de la decimotercera), el contrato de datos y los requisitos visuales; el reloj depende del estado y la velocidad efectivos; el botón de pausa solo pausa; el indicador dice «Cambiando a 50x…»; L416-L419 con el doble cambio del indicador y la marca cuando gana la pausa automática; acción pendiente para `interfaz/camara-y-controles` desglosada. pruebas.md: CA-18d con el botón de 5x y (b4); CA-18g reescrito (test integrado, fotogramas fijados, casos (a)-(i), aserciones simples, enfriamiento); CA-21b con la velocidad efectiva; CA-43d con el tipo de test, entradas por fotograma, fotogramas de 20 ms en (e7), (e9) sobre el estado efectivo, (e10a)(e10b), (e11)(e12). Quedan como menores de la decimotercera: la frontera 23:59 → 00:00 con la pausa pendiente, la redacción de CA-19 y CA-19b, y CA-24 en 00:00. Siguiente: decimoquinta revisión, acotada al bloque de Definiciones, sus remisiones, CA-18d, CA-18g y CA-43d.
Huellas (git hash-object, antes de aplicar los arreglos):
- docs/10-sistemas/partida/tiempo/especificacion.md: 5a8ab35c0b841cea2c7558a3ed19f59bf375b7ba
- docs/10-sistemas/partida/tiempo/pruebas.md: c71d653ff77bc7f748ffd8ee06170352bce149bb
- docs/10-sistemas/agua/hidrologia/especificacion.md: f2053869a7a50815a3e22ac606d62335ab7f5cfe
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 7a46e9dfc6d59e66537928ddf3341bf3c743c071
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: 537b37e518aa45b6d9c7061fe8f0fd33de574958
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-25 (decimoquinta, sesión independiente) — Verdict: NEEDS REVISION
Modo: full · Tamaño: S · Especialistas: systems-designer, qa-tester, ux-designer, creative-director (síntesis)
Bloqueos: 4 · Recomendaciones: 5 · Veredicto anterior resuelto: sí (los dos bloqueos de la decimocuarta)
Resumen: Revisión de confirmación. El bloque de Definiciones cierra los dos bloqueos de la decimocuarta; CA-18g (a)-(i), CA-43d (e3)-(e12), la regla 11 con CA-21-21c y «el botón de pausa solo pausa» con la tabla, CA-18g(d), CA-27b y el caso 20 son coherentes. Los bloqueos son remisiones que no se propagaron (F1, F3) y dos huecos de tiempo que salen a la luz al fijar fotogramas en CA-18g. Las dependencias no han cambiado desde la decimocuarta.
Hallazgos:
- [BLOQUEO] F1 L210, F3 L267 y F4 (por F1): v «velocidad elegida» frente a Definiciones (L142, L145, L150) y el caso 4; una implementación fiel a F1 acorta el paso en curso al pulsar y falla CA-29 y CA-18g(f1)(h1)(h2)(h4)(i1)(i3). Desacuerdo: recomendado para systems-designer (las pruebas lo resuelven).
- [BLOQUEO] Estados/regla 9: no se dice en qué fotograma se publica el resultado del paso k (al calcularlo o al terminar su tramo real); con un bucle que calcula al principio, la pausa automática hace efecto en f_k y fallan CA-18g(g2)(g3)(i1)-(i3). Nuevo, visible desde que CA-18g fija fotogramas.
- [BLOQUEO] Regla 9 L93 frente a la fila En pausa (L158): pausa automática, botón de pausa en t + 50 ms (→ En pausa) y Espacio en t + 100 ms; la guarda por tiempo bloquea y la fila En pausa reanuda. Desacuerdo: bloqueo para ux-designer y creative-director; recomendado para systems-designer y la revisión.
- [BLOQUEO] Interfaz L423 («no más de 2 veces por segundo») frente a CA-43d(e2) (≥ 0,5 s entre cambios). Desacuerdo: bloqueo para creative-director; recomendado para qa-tester.
- [RECOMENDADO] Tabla L150-151: «el indicador de estado» lee lo efectivo, pero L427 le hace decir «Pausando…»; el botón de pausa no se prueba (CA-18d sin caso; CA-27b sin entrada); L110 sin prueba (reinicio de la ventana al hacer efecto, no con una acción anulada); «en pausa» sin calificar en trazado y cola (L182, L350, L434); el botón de pausa mudo En pausa.
- [MENOR] L143 no excluía el aviso crítico; velocidad efectiva fuera de Corriendo; «velocidad pedida» sin definir; L162 sin «sobre el estado pedido»; elegir la velocidad efectiva no reinicia la ventana; tres marcas sin distinción sin color; aserciones dobles en CA-18g y CA-43d(e9); CA-18g(c2)(g5) sin enfriamiento fijado; CA-43d(e8)-(e12) sin fotograma; CA-43d(a)-(c) sin estado inicial; (b4) solo en (b); luz y sonido «en pausa» sin calificar.
Aplicado en la misma sesión (decisiones del usuario, 2026-11-25): F1, F3 y F4 con la velocidad efectiva en el bucle y cada valor de `velocidades` en la validación; Definiciones con «Cuándo termina un paso» (el resultado del paso k se publica en el primer fotograma con t ≥ t(f_k) + su duración real; una acción anterior es «en el mismo paso»), el aviso crítico entre las transiciones al terminar el paso, sin velocidad efectiva fuera de Corriendo, la velocidad pedida definida y la tabla con el texto de estado y el de lo pedido del indicador, el sonido y la cola; regla 9 con la publicación del aviso y la guarda por tiempo aunque se pase a En pausa con el botón (fila En pausa con la salvedad); regla 11 remite a «Cuándo termina un paso»; Espacio sobre el estado pedido; elegir la velocidad efectiva no reinicia la ventana; L423 con al menos 0,5 s entre cambios; botón de pausa con ayuda «Reanudar: Espacio o un botón de velocidad» y marcas distinguibles sin color; «estado efectivo» en trazado, ciclo de luz, sonido y cola; acción pendiente de `interfaz/camara-y-controles` con la guarda por tiempo. pruebas.md: CA-18d con (a4)(c4) y los casos (n)(o)(p) del botón de pausa; CA-18g con la publicación al final del tramo, el enfriamiento fijado y aserciones separadas; CA-21d con (c1)(c2) y (e)-(h); CA-27b con el clic en el botón de pausa; CA-43d con el estado inicial de (a)-(c), la tecla en f_k + 4 y (e9b). Siguen anotados los menores de la decimotercera (frontera 23:59 → 00:00, CA-19, CA-19b, CA-24). Siguiente: decimosexta revisión, acotada a «Cuándo termina un paso», la guarda por tiempo, CA-18d(n)-(p), CA-18g y CA-21d(e)-(h).
Huellas (git hash-object, antes de aplicar los arreglos):
- docs/10-sistemas/partida/tiempo/especificacion.md: 2346cef600e4c9c2b07a56c3c704fb00195b47d6
- docs/10-sistemas/partida/tiempo/pruebas.md: c12b9b5a34ad9614a1de19f62a5d3e5f7e973d48
- docs/10-sistemas/agua/hidrologia/especificacion.md: f2053869a7a50815a3e22ac606d62335ab7f5cfe
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 7a46e9dfc6d59e66537928ddf3341bf3c743c071
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: 537b37e518aa45b6d9c7061fe8f0fd33de574958
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-25 (decimosexta, sesión independiente) — Verdict: NEEDS REVISION
Modo: acotado (lo que pide la decimoquinta: «Cuándo termina un paso», guarda por tiempo, CA-18d(n)-(p), CA-18g, CA-21d(e)-(h)) · Tamaño: S · Especialistas: ninguno; revisión directa de la sesión
Bloqueos: 2 · Recomendaciones: 2 · Veredicto anterior resuelto: en lo revisado (Definiciones, Estados, CA-18d, CA-18g y CA-21d son coherentes entre sí). F1, F3 y F4 no se han vuelto a comprobar en esta sesión
Resumen: «Cuándo termina un paso» no define cuándo empieza el paso k+1. Si se toma el primer fotograma tras el fin del paso k como inicio del k+1, a 50x hay un paso por fotograma (unos 10x en lugar de 50x), y eso contradice el lote de varios pasos por fotograma de la regla 11, CA-16 y CA-21. La guarda tampoco dice desde qué instante corre ni con qué instante se mide la pulsación, así que CA-18d(a) y (f) no se pueden decidir a 60 fps.
Hallazgos:
- [BLOQUEO] Estados, «Cuándo termina un paso», y regla 11 (lote de pasos): el inicio del paso k+1 no está definido. Con la lectura de cadena (k+1 empieza al publicarse k), a 50x con fotogramas de 16,7 ms y pasos de 3,33 ms se ejecuta un paso por fotograma: 60 pasos/s en lugar de 300 (CA-21 pide 1.440 pasos en 4,8 s). Corregido: reloj de pasos con s_{k+1} = s_k + d_k, ejecución en el primer fotograma con t ≥ s_k y publicación en el primer fotograma con t ≥ s_k + d_k. El atraso se pierde y no se recupera (regla 11), según el tope de pasos por fotograma (→ ADR).
- [BLOQUEO] Regla 9 (guarda) y CA-18d: «desde que empieza la pausa automática» no fija el instante de inicio (¿detección o publicación?), y la guarda podía medirse con el fotograma que procesa la pulsación. CA-18d(a) (499 ms) y (f) (500 ms) dependen de eso a 60 fps. Corregido: la guarda corre desde t_efecto (publicación del paso que pausa) y se mide con el instante de cada pulsación.
- [RECOMENDADO] Orden dentro de un fotograma: ni la publicación ni la acción de ese fotograma tenían precedencia. Corregido: se publican primero los pasos terminados y luego se procesan las acciones; una acción pertenece al paso cuyo tramo contiene su instante.
- [RECOMENDADO] Regla 11: «el que tocaba avanzar» podía leerse como el tiempo del reloj de pasos y ocultar el atraso. Corregido: la velocidad efectiva por el tiempo real de la ventana.
- Pruebas: nuevo CA-16b (300 pasos en 1 s a 50x, lote de 5 o más por fotograma, y el orden de la pulsación en el fotograma de publicación). CA-18d, CA-18g y CA-21d usan s_k = t(f_k) y t_efecto en lugar de «empieza en el fotograma».
- Verificado sin cambios: CA-18d(a)-(p) frente a Estados y la guarda; CA-18g (0,1807 s a 1x en franja de trabajo = 10,84 fotogramas a 60 fps, publicación en f_k + 11, reloj de 10 min que muestra 14:40 en todo el paso); CA-21d(e)-(h) frente a la ventana.
Aplicado en la misma sesión: reloj de pasos y orden dentro de un fotograma en «Cuándo termina un paso»; guarda desde t_efecto y medida con el instante de la pulsación; regla 11 con la definición de «tocaba avanzar». pruebas.md: CA-16b nuevo; CA-18d, CA-18g y CA-21d con s_k y t_efecto.
Pendiente (propuestas, fuera de la sesión):
- El usuario debe confirmar que el atraso se pierde (la lectura que da la regla 11 «el retraso no se recupera»). Es el único punto nuevo que no viene de una decisión explícita.
- El tope de pasos por fotograma, el reloj de pasos en el paso de ADR: pendiente de arquitectura.
- `interfaz/camara-y-controles` y `interfaz/herramientas-de-trazado` citan «al terminar el paso» y la orden dentro del fotograma. No se han revisado en esta sesión (fuera de mis rutas) y pueden necesitar la misma precisión.
- Menores de la decimotercera (frontera 23:59 → 00:00, CA-19, CA-19b, CA-24): sin cambios; no se han convertido en bloqueo.
Huellas (git hash-object, antes de aplicar los arreglos):
- docs/10-sistemas/partida/tiempo/especificacion.md: 044e82d754d21bf7fe0c76959411c0a135c2af4c
- docs/10-sistemas/partida/tiempo/pruebas.md: 69365a59e21e45b0fd264abac5372c12a8234866
- docs/10-sistemas/agua/hidrologia/especificacion.md: f2053869a7a50815a3e22ac606d62335ab7f5cfe
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 7a46e9dfc6d59e66537928ddf3341bf3c743c071
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: 537b37e518aa45b6d9c7061fe8f0fd33de574958
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-25 (decimoséptima, sesión independiente) — Verdict: NEEDS REVISION
Modo: acotado (lo que pide la decimosexta: reloj de pasos, orden dentro de un fotograma, guarda desde t_efecto, «tocaba avanzar», CA-16b, CA-18d, CA-18g, CA-21d y CA-21c) · Tamaño: S · Especialistas: ninguno; revisión directa de la sesión
Bloqueos: 2 · Recomendaciones: 2 · Veredicto anterior resuelto: sí en lo revisado (CA-16b, CA-18d, CA-18g y CA-21d casan con el orden de fotograma y con t_efecto); los dos bloqueos son de la regla 11, que la decimosexta dejó abierta o mal redactada
Resumen: La regla 11 decía «el retraso no se recupera con ráfagas de pasos», pero el reloj de pasos de «Cuándo termina un paso» recupera en ráfaga cualquier atraso que quepa en el tope por fotograma. El usuario eligió que se recupere dentro del tope; lo que el tope no permite se pierde. «Tocaba avanzar» se leía como velocidad efectiva por tiempo real, que a 1x daría 9,2 de noche y 0,92 en el trabajo; se fija como el tiempo de mundo que F1 asigna a ese tiempo real. Ambos cambios se propagan a CA-22 y CA-21c. La dependencia hidrología cambió en 75c1f84 sin tocar el contrato con tiempo.
Hallazgos:
- [BLOQUEO] Regla 11 y «Cuándo termina un paso» frente a CA-22: «el retraso no se recupera con ráfagas» contradecía el reloj de pasos. Decisión del usuario: se recupera dentro del tope; lo que el tope no permite se pierde. Aplicado en regla 11, en «Cuándo termina un paso» y en CA-22 (el tope es → ADR).
- [BLOQUEO] Regla 11, «tocaba avanzar»: con la velocidad efectiva por el tiempo real (v × tiempo real), el cociente a 1x sería 9,2 de noche y 0,92 en el trabajo, y CA-21c (1 ± 0,02 con franjas) fallaría. Aplicado: tocaba = tiempo de mundo que F1 asigna a ese tiempo real a la velocidad efectiva. Lectura adoptada de F1 y CA-21c; el usuario puede corregirla. Control negativo añadido en CA-21c.
- [RECOMENDADO] «Orden dentro de un fotograma»: «una acción pertenece al paso cuyo tramo contiene su instante» podía leerse con el instante de la pulsación. CA-16b y Definiciones usan el del fotograma en que se procesa, y así es coherente. Aplicado: se dice explícitamente; la guarda sigue con el de la pulsación.
- [RECOMENDADO] Guarda (regla 9): el intervalo no estaba definido y t_efecto no se identificaba con el fotograma de publicación. Aplicado: [t_efecto, t_efecto + guarda), con t_efecto el fotograma de publicación (CA-18d(a)/(f) y CA-21d(e)).
- [MENOR, sin cambio] CA-16b, CA-18g y CA-21d: sin cambios de texto; el instante del fotograma y t_efecto ya casan con los cambios. Los menores de la decimotercera (frontera 23:59 → 00:00, CA-19, CA-19b, CA-24) siguen anotados y no han pasado a bloqueo.
Dependencias: hidrología cambió en 75c1f84 (pregunta 5 nueva sobre el hilo de agua; renumeración de las demás). No cruza con el contrato de tiempo (su regla 17, su CA-28 y su CA-40 siguen igual). Descripción del juego y pilares sin cambios.
Aplicado en la misma sesión (decisión del usuario, 2026-11-25, sobre el atraso; la lectura de «tocaba» y las dos recomendaciones son de la revisión): regla 11 (atraso recuperable dentro del tope; «tocaba avanzar» con F1); «Cuándo termina un paso» (t_efecto; el atraso que el tope no permite se pierde); «Orden dentro de un fotograma» (instante del fotograma); regla 9 (guarda en intervalo semiabierto). pruebas.md: CA-22 (tope de recuperación, el atraso que lo supera se pierde) y CA-21c (control negativo sin F1: 9,2 de noche y 0,92 en el trabajo).
Propuestas fuera de la sesión (rutas de otras sesiones o reservadas a la principal):
- `interfaz/camara-y-controles` (aprobada) y `interfaz/herramientas-de-trazado`: citan «al terminar el paso» y el orden dentro del fotograma; revisar si necesitan el instante del fotograma y t_efecto. Sin cambio de regla en tiempo.
- `docs/10-sistemas/partida/tiempo/revisiones.md` y `pruebas.md` CA-22: el tope de recuperación por fotograma es de `pendiente de arquitectura` (ADR), como ya estaba.
Huellas (git hash-object, antes de aplicar los arreglos):
- docs/10-sistemas/partida/tiempo/especificacion.md: 42c923805b151f2f54597f63ae23c58c2a6fee24
- docs/10-sistemas/partida/tiempo/pruebas.md: 88eb78f83d01f8d8bb88e10ba3e87ab56f884bd4
- docs/10-sistemas/agua/hidrologia/especificacion.md: 8d09999d08995c18a0ae98bc64165de8c0054df6
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 7a46e9dfc6d59e66537928ddf3341bf3c743c071
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: 537b37e518aa45b6d9c7061fe8f0fd33de574958
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-25 (decimoctava, sesión independiente) — Verdict: NEEDS REVISION
Modo: acotado (lo que pide la decimoséptima: regla 11, «Cuándo termina un paso», «Orden dentro de un fotograma», CA-16b, CA-21c, CA-22 y la guarda desde t_efecto) · Tamaño: S · Especialistas: ninguno; revisión directa de la sesión
Bloqueos: 3 (2 corregidos en esta sesión, 1 abierto) · Recomendaciones: 3 · Veredicto anterior resuelto: en lo revisado (CA-16b, CA-18d, CA-18g, CA-21c y el orden dentro del fotograma casan entre sí); el mecanismo del tope de la regla 11 no cerraba
Resumen: El orden dentro del fotograma, la publicación en f_k + 11 de CA-18g, el 0,1807 s de F1, los 300 pasos/s de CA-16b y los 0,904 y 9,2/0,92 de CA-21c cuadran. Fallan dos puntos: el mecanismo de «s se pone en el instante del fotograma» descarta también el atraso que cabe en el tope, contra la decisión confirmada (corregido), y la guarda medida desde el fotograma de publicación deja fuera las pulsaciones de hasta un fotograma antes de él (corregido). Queda abierto un choque entre la pérdida de atraso y el determinismo de la regla 10, CA-20 y CA-21, que requiere decisión del usuario.
Hallazgos:
- [BLOQUEO, corregido] Regla 11 y «Cuándo termina un paso»: el mecanismo descartaba todo el atraso al superar el tope, aunque la decisión confirmada dice que lo que cabe se recupera. Corregido: s se adelanta al primero de los pasos pendientes que cabe en el tope; los anteriores se pierden.
- [BLOQUEO, corregido] Regla 9 (guarda): con t_efecto como fotograma de publicación, una pulsación con instante entre s_k + d_k y ese fotograma se procesa después de la pausa y queda fuera de [t_efecto, …): reanuda sin guarda. Corregido: t_efecto = s_k + d_k (instante); el fotograma queda para la vista y la ventana de velocidad real. CA-18d con el caso (q) nuevo; CA-21d(e) con t_f para el fotograma.
- [BLOQUEO, abierto → [PREGUNTA 5]] Regla 11 frente a regla 10, CA-20 y CA-21: si el atraso perdido depende del equipo, el hash de una partida con atraso no es reproducible; CA-20 (coste inflado) y CA-21 (ningún paso saltado, mismo hash) no pueden cumplirse con la pérdida confirmada. No se reabre la decisión: el usuario elige entre (a) mantener la pérdida y retirar la garantía de hash con atraso, o (b) el reloj espera al equipo. Hasta entonces, no es aprobable.
- [RECOMENDADO] CA-22: «300 pasos más lo que el tope permite» no se puede comprobar sin el tope (pendiente de ADR); fijar un tope de prueba.
- [RECOMENDADO] CA-22: durante la ráfaga de recuperación la velocidad real publicada puede pasar de la efectiva; el criterio «vuelve a 50 (± 1)» no dice si esos valores cuentan.
- [RECOMENDADO] Dependencias: `logistica/caminos` y `interfaz/herramientas-de-trazado` cambiaron desde la decimoséptima (huellas distintas). No se han releído en esta sesión; el cruce de sus citas de «al terminar el paso» queda pendiente.
Aplicado en esta sesión (sin decisión nueva del usuario: implementa la decisión confirmada y la coherencia de la guarda): regla 11 (mecanismo del tope); «Cuándo termina un paso» (t_efecto instante, fotograma de efecto visible); regla 9 (guarda desde s_k + d_k); regla 11 con [PREGUNTA 5]; Preguntas abiertas, pregunta 5. pruebas.md: CA-18d con t_efecto = s_k + d_k y caso (q); CA-21d(e) con t_f.
Pendiente de decisión: [PREGUNTA 5] (ver Preguntas abiertas de la especificación).
Propuestas fuera de la sesión (rutas de otras sesiones): `interfaz/camara-y-controles` (aprobada) y `interfaz/herramientas-de-trazado`: revisar sus citas «al terminar el paso» y la guarda, para que usen el fotograma de efecto visible y el instante s_k + d_k de la guarda.
Huellas (git hash-object, antes de aplicar los arreglos):
- docs/10-sistemas/partida/tiempo/especificacion.md: 0218e272f7ebbf46912e28c51754203a99ebd1f9
- docs/10-sistemas/partida/tiempo/pruebas.md: 4a40750358dadf28ac2ca4f70c68f18b006da0c5
- docs/10-sistemas/agua/hidrologia/especificacion.md: 8d09999d08995c18a0ae98bc64165de8c0054df6
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: c7c61355b5bd230c609abbe63a16edc0ad02c266
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: a0e761a4f248606c29ea1531eb8ca3ae21de046a
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios sin revisión — 2026-11-25 (tras la decimoctava revisión)
Hechos en la sesión principal, con decisiones del usuario.
- **Comprobación de la pregunta 5** (sesión tiempo-r19, solo lectura): el atraso que el tope no permite recuperar no rompe el determinismo. El calendario avanza solo con los pasos ejecutados y el reloj de pasos salta sin ejecutar ninguno, así que la secuencia de pasos es la misma en cualquier equipo; lo que se pierde es tiempo real. CA-20 y CA-21 comparan el hash por tiempo de mundo y no cambian.
- **Decisión del usuario (2026-11-25):** acepta el resultado. La opción (a) de la decimoctava (retirar la garantía de hash con atraso) queda sin efecto. La regla 10, CA-20 y CA-21 se quedan como están.
- **Regla 11:** aclara que lo que se pierde es tiempo real, no pasos, y que la secuencia de pasos es la misma en cualquier equipo. Pregunta 5 cerrada.
- **CA-22:** tope de prueba de 10 pasos por fotograma fijado en el doble (el valor real lo fija el ADR); el atraso que supera el tope se pierde como tiempo real, sin saltar pasos.
- **Velocidad real durante una ráfaga** (recomendado de CA-22): decidido por el usuario (2026-11-25), la velocidad real publicada nunca supera la efectiva; aplicado en la regla 11 y en CA-22.
Siguiente: revisión independiente de estos cambios.

## Revisión — 2026-11-25 (decimonovena, sesión independiente tiempo-r20) — Verdict: NEEDS REVISION → corregida en la sesión
Modo: acotado (los cambios tras la decimoctava: regla 11, «Cuándo termina un paso», «Orden dentro de un fotograma», guarda desde s_k + d_k, CA-16b, CA-18d(q), CA-20, CA-21, CA-21c, CA-22) · Tamaño: S · Especialistas: ninguno; revisión directa de la sesión
Bloqueos: 6 (todos corregidos en esta sesión; 2 con decisión del usuario) · Recomendaciones: 1 (aplicada) · Veredicto anterior resuelto: sí (la pregunta 5 está cerrada y la regla 11, CA-20 y CA-21 son coherentes con ella)
Resumen: La regla 11, la pregunta 5 cerrada, CA-16b, CA-18d(q), CA-20, CA-21 y CA-21c cuadran con el reloj de pasos. Fallaban: «Cuándo termina un paso» seguía diciendo que los pendientes «se pierden» (pasos, contra la regla 11); el reloj de pasos no decía dónde empieza al reanudar, de modo que cada pausa dejaba atraso y una ráfaga; la publicación «en el primer fotograma con t ≥ s_k + d_k» era imposible con atraso, y con ella la guarda y la latencia de pausar; CA-22 no podía detectar una recuperación completa del atraso; y «durante una ráfaga se publica la efectiva» se podía leer como publicar 50 aunque la medida siguiera por debajo.
Hallazgos:
- [BLOQUEO, corregido] «Cuándo termina un paso»: «los pendientes anteriores se pierden» decía pasos, contra la regla 11 («nunca se saltan pasos») y CA-21. Corregido: se pierde el tiempo real de los N − T primeros tramos; el paso k toma el antiguo s_{k+N−T} y sigue siendo el siguiente que se ejecuta.
- [BLOQUEO, corregido] Reloj de pasos sin inicio: con s_{k+1} = s_k + d_k y sin reinicio, al reanudar tras una pausa todo el tiempo de pausa quedaría pendiente: ráfaga hasta el tope, atraso perdido y velocidad real por debajo de 1 tras cada pausa. Corregido: al pasar a Corriendo desde una pausa (también la primera vez y tras cargar), s = t(f) del fotograma en que hace efecto; un cambio de velocidad corriendo no reinicia el reloj. CA-16c(a) nuevo. CA-21d ya lo suponía (s_k = t(f_k)).
- [BLOQUEO, corregido] Publicación con atraso: un paso ejecutado después de s_k + d_k no puede publicarse en «el primer fotograma con t ≥ s_k + d_k», que ya pasó. Corregido: se publica en el fotograma de su ejecución (también en la regla 9).
- [BLOQUEO, corregido con decisión del usuario] Guarda con atraso: desde s_k + d_k, la guarda se podía gastar antes de que la pausa se viera (a 1x con un tope de 10, hasta unos 3 s). Decisión del usuario (2026-11-25): si el paso se publica con atraso, la guarda termina en t_f + guarda; sin atraso no cambia. CA-18d(r) nuevo; (a)-(q) sin cambios.
- [BLOQUEO, corregido con decisión del usuario] Acciones con atraso: con pasos pendientes, la acción pertenecía al paso del tramo que contiene t, todavía sin ejecutar, y la pausa esperaba a los pendientes (latencia de hasta el tope, contra la latencia acotada). Decisión del usuario (2026-11-25): hace efecto tras el último paso ejecutado; los pendientes no se ejecutan y su tiempo real se pierde. Sin atraso no cambia (CA-16b igual). CA-16c(b) nuevo.
- [BLOQUEO, corregido] CA-22: «300 pasos más lo que el tope permite» era 300 + 600 (o 300 + 300), por encima de lo que el propio tope deja ejecutar, así que no detectaba una recuperación completa del atraso. Reescrito con aserciones separadas: ≤ 10 pasos por fotograma, ≤ 311 en el primer segundo tras normalizarse (control negativo: unos 600), sin huecos en los números de paso, y velocidad real publicada ≤ 50.
- [RECOMENDADO, aplicado] Regla 11: «durante una ráfaga se publica la efectiva» se reescribe como el mínimo entre la medida y la efectiva (la decisión del usuario, sin cambio). Se define el tiempo de mundo avanzado con el reloj de pasos (no con la hora publicada), para que el retraso de publicación no mueva la razón de CA-21c en los cambios de franja.
Verificado sin cambios: CA-16b (300 pasos/s, 5 por fotograma), CA-18d(a)-(q) frente a [t_efecto, t_efecto + guarda), CA-20 y CA-21 (hash por tiempo de mundo; 25 ± 1 con medio presupuesto), CA-21c (0,904; 9,2 y 0,92).
Dependencias: `logistica/caminos` e `interfaz/herramientas-de-trazado` cambiaron desde la decimoctava; no citan «al terminar el paso», el fotograma ni la guarda, así que no cruzan con estos cambios. Hidrología, cámara y controles, ciclo de luz, pilares y descripción sin cambios.
Veredicto tras los arreglos: sin bloqueos abiertos en lo revisado; las preguntas 1 a 3 están aplazadas y no bloquean. Como los arreglos son nuevos (dos con decisión del usuario), conviene una lectura independiente corta de «Cuándo termina un paso», la guarda, CA-16c, CA-18d(r) y CA-22 antes de aprobar.
Propuestas fuera de la sesión: `interfaz/camara-y-controles` (aprobada): al propagar la duodécima a decimoquinta, incluir que con atraso la guarda se alarga hasta el fotograma de efecto visible + guarda y que pausar hace efecto tras el último paso ejecutado. Pendiente de arquitectura: el tope de pasos por fotograma y el presupuesto, como ya estaba.
Huellas (git hash-object, antes de aplicar los arreglos):
- docs/10-sistemas/partida/tiempo/especificacion.md: b2d501ef288ce6b54ce9edf1f3e46bfc38b444b4
- docs/10-sistemas/partida/tiempo/pruebas.md: 5e013aa6f9214a7ffd1ccd313558a826c709b380
- docs/10-sistemas/agua/hidrologia/especificacion.md: 8d09999d08995c18a0ae98bc64165de8c0054df6
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: da5d220d9b2ce4275ccbcd18e8fc76407ca60fa3
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: 5c3e789864ccc24c1ea822224488020f37824c78
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-25 (vigésima, sesión independiente tiempo-r21) — Verdict: APPROVED (tras corregir 3 bloqueos de coherencia en la sesión)
Modo: acotado (lo que pide la decimonovena: «Cuándo termina un paso», inicio del reloj de pasos, atraso perdido como tiempo real, guarda con atraso, «Acciones con atraso», CA-16c, CA-18d(r), CA-22; coherencia con la regla 10, CA-20, CA-21 y la velocidad real ≤ efectiva) · Tamaño: S · Especialistas: ninguno; revisión directa de la sesión
Bloqueos: 3 (todos de coherencia o redacción, corregidos en esta sesión; ninguno pide decisión) · Recomendaciones: 2 (1 aplicada; 1 abierta con opciones, no bloquea) · Veredicto anterior resuelto: sí
Resumen: El reloj de pasos, su inicio en t(f) al reanudar, la pérdida de tiempo real (no de pasos) con el tope, la guarda alargada a t_f + guarda, CA-18d(r), CA-21 y CA-22 cuadran entre sí y con la regla 10, CA-20 y CA-21 (el hash se mantiene: la secuencia de pasos no depende del equipo). La velocidad real publicada nunca supera la efectiva (mínimo; CA-22(e)), y CA-16c(a2), CA-21 y CA-21c son compatibles con ese mínimo. Fallaban tres puntos de coherencia en «Acciones con atraso»: el efecto «al publicarse» un paso ya publicado, el reloj de pasos tras cambiar de velocidad con atraso y el orden de ejecución dentro del fotograma, del que depende qué es un paso pendiente.
Hallazgos:
- [BLOQUEO, corregido] «Acciones con atraso» y CA-16c(b1): con pasos pendientes, el tramo del último paso ejecutado ya terminó, así que ese paso ya se ha publicado (en un fotograma anterior o en este, antes de las acciones); «hace efecto al publicarse ese paso» apuntaba a un instante pasado, el mismo tipo de imposibilidad que corrigió la decimonovena. Corregido: el efecto es en el fotograma de la acción, que es su t_f (reglas 9 y 11). Definiciones (estado efectivo), regla 11 y requisitos de interfaz (reloj) lo citan. CA-16c(b1): la pausa hace efecto en F y el último paso publicado es el k − 1.
- [BLOQUEO, corregido] Elegir velocidad con atraso: «los pendientes no se ejecutan; su tiempo real se pierde» chocaba con «un cambio de velocidad corriendo no reinicia el reloj» (s_k = s_{k−1} + d_{k−1} ≤ t seguiría pendiente y se ejecutaría en ráfaga a la velocidad nueva). Corregido como consecuencia directa de la decisión de la decimonovena: con pendientes, el reloj se reinicia en s = t(f) del fotograma de la acción, y el siguiente paso sigue siendo el k (ninguno saltado). CA-16c(c) nuevo.
- [BLOQUEO, corregido] «Orden dentro de un fotograma» no decía cuándo se ejecutan los pasos, y de eso depende qué es «pendiente» al procesar una acción (si las acciones se procesaran antes de ejecutar, a 50x sin sobrecarga todo fotograma tendría pendientes y Pausar perdería sus pasos). Lo suponían ya «Acciones con atraso» («se ejecuta en el primer fotograma con t ≥ s_k») y CA-16b. Corregido: ejecutar (hasta el tope; la pausa automática corta la ráfaga), publicar y procesar acciones, en ese orden.
- [RECOMENDADO, aplicado] Regla 9 (guarda): la frase se había quedado sin estructura («… y cada pulsación medida con su propio instante …, ninguna acción …»). Reescrita en viñetas, sin cambio de contenido. CA-22: errata de puntuación en el GIVEN.
- [RECOMENDADO, abierto; pide decisión, no bloquea] Regla 9 frente a «Orden dentro de un fotograma», sin atraso: una pulsación de Espacio con instante t_p < s_k + d_k que se procesa en el fotograma t_f que publica la pausa automática no es «del mismo paso» (cuenta el instante del fotograma) ni cae en la guarda (cuenta el de la pulsación). Actúa como Reanudar: la pausa automática se publica y se deshace en el mismo fotograma, sin verse, y su enfriamiento queda abierto, aunque el jugador pulsó para pausar. La ventana es de menos de un fotograma (16,7 ms a 60 fps); con atraso no ocurre, porque ese intervalo se procesa en fotogramas anteriores, con el juego corriendo. Opciones: (a) la guarda bloquea también toda pulsación procesada en t_f, sea cual sea su instante (el juego queda en En pausa automática, que es lo que el jugador quería); (b) una pulsación con instante anterior a s_k + d_k cuenta como «del mismo paso» que el k (gana Pausar: En pausa, sin enfriamiento), lo que cambia la regla del instante del fotograma; (c) aceptarlo como está por ser de menos de un fotograma. Propuesta de la revisión: (a), con un caso CA-18d(s).
Verificado sin cambios: el reloj de pasos y su inicio en t(f) (CA-16c(a): sin ráfaga tras la pausa); el mecanismo del tope (s_k pasa al antiguo s_{k+N−T}; nunca hay huecos en los números de paso); CA-18d(r) (t_f = t + 300 ms; t + 600 bloquea, t + 800 reanuda por el intervalo semiabierto); que con atraso una pulsación entre s_k + d_k y t_f se procesa con el juego corriendo, como Pausar, y el paso que habría pausado no se ejecuta, sin contradicción con la guarda; CA-21 (150 pasos/s con medio presupuesto: 25 ± 1; 1.440 pasos sin huecos aunque se pierda tiempo real); CA-22(a) (la recuperación de ≤ 10 pasos en 3 s da una medida de unos 50,6, publicada 50); CA-22(c) (≤ 311: unos 305 esperados); CA-20 (hash por tiempo de mundo, igual con coste inflado y pausas).
Dependencias: hidrología, herramientas-de-trazado y caminos cambiaron desde la decimonovena; ninguna especificación fuera de tiempo cita el reloj de pasos, el atraso, los pasos pendientes, «al terminar el paso» ni `guarda_reanudar_tras_pausa_auto_ms` (búsqueda en docs/10-sistemas/**/especificacion.md), así que no cruzan con lo revisado. Cámara y controles, ciclo de luz, pilares y descripción sin cambios.
Veredicto: sin bloqueos abiertos en lo revisado; la especificación queda lista para que el usuario decida si la aprueba. Las preguntas 1 a 3 están aplazadas y no bloquean; el tope y el presupuesto son del ADR. La recomendación abierta de la guarda (menos de un fotograma) puede decidirse antes o después de aprobar.
Propuestas fuera de la sesión: `interfaz/camara-y-controles` (aprobada), al propagar la duodécima a decimoquinta: además de lo ya anotado en la decimonovena, que con pasos pendientes pausar y cambiar de velocidad hacen efecto en el fotograma de la acción.
Huellas (git hash-object, antes de aplicar los arreglos):
- docs/10-sistemas/partida/tiempo/especificacion.md: 0aa2efa59b186b0b1416be1f9df81ca7dae6f422
- docs/10-sistemas/partida/tiempo/pruebas.md: c9467d54f26ef4c81a5cf18e5948489aa25a9115
- docs/10-sistemas/agua/hidrologia/especificacion.md: 54d436a151f7d3c541b5ea2c0186c15efea3178a
- docs/10-sistemas/agua/hidrologia/pruebas.md: 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 7f5f7080e932445613176a83d9897405c66630af
- docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md: 2b96bb8f7da6f669c325bf878a0ce6ee48d7dd96
- docs/10-sistemas/logistica/caminos/especificacion.md: 2a91e0be373753f2e4dc098eb451ffaafe1ec332
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- prototypes/duracion-del-dia/INFORME.md: e23d67e434c8073022015afc4b9258a477e0db88
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisión y aprobación del usuario — 2026-11-25 (tras la vigésima revisión)
- **Espacio justo antes de una pausa automática** (pendiente de la vigésima): el usuario elige la opción (a). Una pulsación procesada en el fotograma t_f en que la pausa se ve cuenta como dentro de la guarda y no reanuda, aunque su instante sea anterior a t_efecto. Aplicado en la regla 9 y en CA-18d(s).
- **Aprobación:** con la vigésima revisión en APPROVED y esta decisión aplicada, el usuario aprueba la especificación (estado: aprobado). Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin.
- **Pendiente fuera de este documento:** propagar a `interfaz/camara-y-controles` (aprobada) lo acumulado de las revisiones duodécima a vigésima, en modo admin. El tope de pasos por fotograma y el presupuesto, en su ADR.

## Cambios en modo admin — 2026-11-26 (alineaciones con caminos, hidrología y cámara)
Sesión principal en modo admin. Sin /design-review; el estado no cambia. Solo cambian citas y el estado de lo pendiente; ninguna regla cambia.
- Las citas a `logistica/caminos` por número de línea (L132, L234, L235, L239) pasan a citar sección («Cadencias», regla 8 «Rescate», regla 9 «Paso cortado»); las de `interfaz/camara-y-controles` (L163, L369, L482), a su regla 19 y su regla 15.
- La fase 3 (regla 12), Interacción y Dependencias nombran el reinicio por estación del aviso de isla del agua junto al de Cortado (caminos, «Cadencias»).
- Preguntas de `agua/hidrologia`: siguen abiertas solo la 2, la 4, la 5 y la 6; la nota sobre CA-05b y CA-18a se actualiza (el significado de `factor_pico_crecida` está cerrado).
- Caminos ya usa «paso» y no «tick» (comprobado).
- Acciones pendientes: lo acumulado de las revisiones duodécima a vigésima, la guarda de la octava y Ctrl+Tab, Supr y Ctrl+Mayús+Z de la séptima quedan aplicados en `interfaz/camara-y-controles` (mismo día).
- Decisiones de avisos-rev (usuario, 2026-11-26), regla 9: que un aviso pase a crítico (escalada) cuenta como aparición para la pausa automática; el enfriamiento va por la clave de identidad del aviso (`interfaz/avisos`, regla 4), no por el identificador de cada aparición. Interacción y Dependencias ajustadas; CA-18c2 nuevo en `pruebas.md`.

## Cambios en modo admin — 2026-11-26 (propagación de clima)
Sesión principal en modo admin, con las decisiones de `mundo/clima` (borrador, 2026-11-26; su sección Dependencias) y la elección del usuario del factor de lluvia del año (0,6 / 1,4). Sin /design-review; el estado no cambia.
- Regla 12, fase 5: clima cambia en cada paso que cierra el día, no solo con la estación y el año: estación y año nuevos, sorteos de tipo de año y tormentas, tiempo regional del día nuevo y foto del microclima, en el orden de su regla 15. No tiene procesos por paso. Las fases 1 a 4 ven el clima del día que se cierra; la fase 6, el nuevo.
- Interacción y tabla de dependientes: clima usa fecha, estación, año, cambio de día y `dias_por_estacion` (no `factor_calendario`: ninguna fórmula de clima se escala); ya tiene especificación (borrador). Referencias cruzadas y `relacionados` lo añaden.
- pruebas.md: nuevo CA-23i (clima cambia solo en la fase 5 del paso que cierra el día, también un día sin cambio de estación, y nunca como proceso por paso); la nota de dobles dice que clima está en borrador.

## Cambios en modo admin — 2026-11-26 (propagación de ciclo-de-luz)
Sesión principal en modo admin, con lo que deja `interfaz/ciclo-de-luz` (borrador completo, 2026-11-26, sesión luz-ds; su sección Dependencias y sus requisitos de interfaz). Sin /design-review; el estado no cambia. Ninguna regla cambia.
- Dependientes: la fila de `interfaz/ciclo-de-luz` deja de decir «Sin especificación»; está especificada (borrador) y cumple el contrato de requisitos visuales.
- Acciones pendientes: la de la séptima revisión («redactarla con `/design-system` y resolver sus preguntas 2 a 8») y la de la novena («valorar un indicador de fase del día a 50x») quedan resueltas. El indicador queda como mejora de interfaz (ciclo de luz, «Sin indicador propio en pantalla»). Sin cambios en pruebas.md.

## Cambios en modo admin — 2026-11-26 (decisiones del usuario sobre la propagación de recursos y clima)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-26. Sin /design-review; el estado no cambia. Ningún texto de la especificación cambia.
- **Confirmado por el usuario:** en la tabla de dependientes (e Interacción), `mundo/clima` depende de `dias_por_estacion` y no de `factor_calendario` (propagación de clima, commit b54c0b2). La especificación ya lo dice; queda cerrado.

## Cambios en modo admin — 2026-11-26 (decisiones de las segundas revisiones)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-26 sobre las segundas revisiones de `mundo/clima` (decisión 4a), `interfaz/avisos`, `colonos/atributos-y-habilidades` y `produccion/recursos-y-materiales`. Sin /design-review; el estado no cambia.
- Regla 4 (clima 4a): pasa a cuatro clases de procesos. La cuarta, la **muestra por día de juego**, es un valor que se fija una vez por día de juego y vale todo el día; no se escala ni entra en el invariante. Es el tiempo del día de clima (temperatura, viento y humedad). Se acepta que con otro `dias_por_estacion` cambien la duración de las rachas en días naturales y los días de Helada o Calor por estación, que se cuentan en días de juego. Resumen al día.
- Las tormentas son de `mundo/clima` (desde la propagación del 2026-11-26): regla 4 (eventos y «mismo forzamiento»), caso del mínimo de 10 días, Parámetros (validación de `tormentas_por_estacion`), contrato con hidrología e Interacción dejan de atribuírselas a hidrología, que solo aplica su lámina.
- Dependencias: la fila de `interfaz/avisos` deja de decir «sin especificación» (borrador, fija la histéresis y el historial).
- Tabla de dependientes: `colonos/atributos-y-habilidades` (borrador; contador de días naturales, `factor_calendario`, paso diario interno) se separa de `colonos/ciclo-de-vida`, que sigue sin especificación; se añaden `produccion/recursos-y-materiales` (borrador, débil: orden de los comandos y fases del paso) e `interfaz/avisos` (borrador). La fila de clima nombra la muestra por día de juego. Interacción añade recursos.
- Acciones pendientes: la de clima («fase 5») queda aplicada; la de avisos ya no dice «sin especificación».
- Referencias cruzadas (clima: reglas 4 y 6 a 8) y `relacionados` (avisos, atributos, recursos).
- pruebas.md: CA-33 dice quién prueba cada restricción (las tormentas, clima). No se añade criterio para la cuarta clase: la clase de cada proceso la declara y la prueba la especificación que lo tiene (clima).

## Cambios en modo admin — 2026-11-26 (decisiones de las terceras revisiones, 2)
Sesión principal en modo admin, con la decisión recomendada de `interfaz/avisos` (menores, tercera revisión). Sin /design-review; el estado no cambia.
- Regla 12, fase 3: se nombra el reinicio por estación del registro de inundaciones avisadas de `interfaz/avisos` entre las reacciones al cambio de estación; corre después de la evaluación de Inundado de hidrología del paso que cierra la estación, con la estación de la fecha del inicio del paso (avisos, regla 13).
- pruebas.md: CA-23d añade la letra (h), que comprueba ese orden con un doble de avisos y otro de hidrología.

## Cambios en modo admin — 2026-11-27 (decisiones de suelo, vegetación y almacenamiento)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-27 (contrato suelo-vegetación: orden de la fase 3). Sin /design-review; el estado no cambia.
- Regla 12, fase 3: declara el orden de los pasos diarios internos hidrología → suelo → vegetación → cultivos, con un día de retraso en lo que suelo lee de vegetación (cobertura y aporte de materia orgánica del día anterior).
- Interacción y Dependencias: suelo y vegetación figuran como especificados (borrador); cultivos sigue sin especificación.
- pruebas.md: CA-23j (orden y retraso de un día, con dobles).

## Cambio aprobado por el usuario (2026-11-27)
Sesión principal en modo admin, consecuencia de las decisiones del usuario («recomendadas en todas») sobre el borrador de `colonos/necesidades` (su pregunta 1). Sin /design-review; el estado sigue siendo aprobado.
- Pregunta 1 resuelta: la jornada es fija en el MVP; con D31 se recorta siempre por el final de una franja de trabajo y el ocio de esa hora pasa al ritmo de la franja (0,6), como ya aceptaba el caso 9. Aplicado en el caso 9 y en Preguntas abiertas.
- Dependencias: el horario de necesidades pasa de «sin especificación» a borrador, con la validación cruzada con las franjas de tiempo (`dormir` y `trabajo` en límites de franja; límites múltiplos de `paso_mundo_s`).
- Comprobación: las franjas `dormir` (22:00–06:00) y `trabajo` (07:30–12:00 y 13:30–17:00) del horario propuesto por necesidades coinciden con las franjas de `data/` de tiempo.
- Por qué: así lo recomendaba necesidades y el usuario aprobó la opción recomendada.

## Cambio aprobado por el usuario (2026-11-27), pruebas de la propagación de zonas, obras y necesidades
Sesión principal en modo admin, decisión del usuario del 2026-11-27. La especificación no cambia.
- pruebas.md: CA-54 (caso 9, jornada fija y recorte por el final de una franja de trabajo).

## Cambio aprobado por el usuario (2026-11-27), enlace a necesidades
Sesión principal en modo admin, decisión del usuario («recomendadas en todas»). Sin /design-review; el estado sigue siendo aprobado.
- Dependencias, fila de `colonos/necesidades`: «Sin especificación» pasa a enlace (`colonos/necesidades/especificacion.md`, borrador).

## Cambio admin (2026-11-29): excepción a S1 para el agua
Sesión principal en modo admin, decisión del usuario (ADR-0001 D6, D14). Sin /design-review; el estado no cambia.
- Regla 4 (eventos): la tormenta cae repartida en su duración, y durante una tormenta los subpasos del agua de un paso pueden repartirse en varios fotogramas (paso atómico, resultado idéntico, se pierde tiempo real; 10 ms de agua por fotograma). pruebas.md: sin cambios (tiempo no tiene).

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones

Aplicada la propuesta 2 de `opciones-y-mods`: regla 9, nota nueva: abrir el menú de opciones en partida pide Pausar, cerrarlo no reanuda, y no hay opción de velocidad. Criterio nuevo CA-60.

## Cambio admin (2026-11-30): propagación de ADR-0002/0005 y C3
Sesión admin sin ventana, decisión del usuario del 2026-11-30. Regla 12: añadido el crédito de tiempo (C2): el colono conserva el tiempo de movimiento sobrante del paso y los comandos del paso k se aplican en k + 1; sin excepción para operaciones de un único dueño. Criterio nuevo CA-62. C3 (paso diario diferido, CA-61) ya estaba propagado. Sin cambio de `estado`.

## Cambio admin (2026-12-01): propagación de ADR-0002 y ADR-0003
Sesión admin sin ventana, decisiones del usuario del 2026-12-01. Regla 11: excepción de tramos largos (`paso_real_max_s` solo a ≥ 1x; el modo adaptativo ya no exige `paso_mundo_s` ≤ 4 s). Pregunta 0 (d) resuelta. Estados: nuevo apartado de pausa y cambio de velocidad en tramos largos; «ejecutar» pasa a «autorizar». Pendiente de arquitectura: `paso_mundo_s` = 60 en `data/`, guardado con la partida, no parcheable por mods. CA-62 matizado para tramos encadenados (viaje encadenado, pérdida 0 %); criterios nuevos CA-63, CA-64 y CA-65. Sin cambio de `estado`.
