---
titulo: Revisiones — Hidrología
sistema: agua/hidrologia
estado: borrador
fecha: 2026-11-26
relacionados:
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/agua/hidrologia/pruebas.md
---

# Revisiones — Hidrología

## Cambio admin (2026-12-29): acequias, infiltración y desagüe de los extremos
Decisiones del usuario (2026-12-29). Modo admin; `estado` sin cambios.
- F2: la lámina que cabe en una acequia infiltra por la superficie que moja, no por la celda entera. CA-48 nuevo. La aplica obras hidráulicas 033.
- Regla 15: el extremo de una acequia que toca terreno más bajo que su fondo desagua por él. La regla es de `agua/obras-hidraulicas` (regla 3); la aplica su historia 046.

## Cambio admin (2026-12-03): ADR-0020 y ADR-0021
Fuente: ADR-0020 (aprobado el 2026-12-03), D7 y «Migración». De ADR-0021 nada afecta a hidrología. Modo admin; `estado` sin cambios.
- Regla 12: el pendiente queda resuelto por D7 (reparto contra el agua del inicio del paso; saldo ajustado cuando vuelve lo servido; traslado cerrado en el acto; peticiones sin respuesta en el guardado). Casos límite y «Pendiente de arquitectura» ajustados.
- Pruebas: CA-15h (extracción y aporte) ajustado porque el aporte ya no puede usar en el mismo paso el saldo de esa extracción; CA-15k nuevo. ID duplicado corregido: el CA-15h de los pozos (F5) pasa a CA-15j.

## Cambio admin (2026-12-03): ADR-0022, ADR-0023 y confirmaciones
Fuente: «Propagaciones» de ADR-0022 y ADR-0023 (aprobados el 2026-12-03). Modo admin; `estado` sin cambios.
- La lluvia de cada paso se pide a clima en la subfase 2a según el hietograma (regla 4, F0 paso 1, orden de la fase 2, Interacción, Dependencias). Se quita la frase heredada «la tormenta del día se suma al cerrarlo».
- El agua visible que lee el microclima es la del último paso diario diferido (Interacción).
- Publica los sitios que entran y salen de Inundado, en orden de índice (Estados, Interacción, Pendiente de arquitectura).
- Pruebas: CA-07a, CA-32 y CA-34 corregidos; nuevos CA-46 y CA-47.

## Cambio admin (2026-12-01): crecida anual y Manning
Pregunta 17 cerrada (decisión del usuario, 2026-12-01): se acepta la crecida anual de primavera; nuevo caso límite «Crecida anual de primavera» (comportamiento esperado, sin aviso previo). Pregunta 18 cerrada: parámetro `n_manning_asentamiento` = 0,035 s/m^⅓, rango 0,02–0,06, añadido a Parámetros; fuente: `prototypes/spike-agua-metodo-unico/config/params.json` (`manning_n`, heredado por los demás spikes del agua) y `spike-generacion` S-ne; sin calibración medida, `[PREGUNTA: aplicada la recomendada — 0,035]`. Sin cambio de reglas ni de criterios; `pruebas.md` intacto. `estado` sin cambios.

## Cambio admin (2026-12-01): propagación de ADR-0013
P-1 a P-7 de ADR-0013 (humedad y acuífero, aprobado el 2026-12-01): subpasos repartidos en el día para los pasos 2–5 y descarga del acuífero como caudal del día siguiente (regla 17, F0); dos clases de infiltración (F2, regla 17); nota C3 corregida (pasos 2–5 en el solver, cierre con la H pedida R_h pasos antes, sin A2); F4 y regla 11 «en el mismo subpaso»; F7 por cara con límites de un cuarto; tope del hueco del acuífero por factor de tramo (F3, F5); piso de 5 mm y CA-28 con n = 4. Preguntas 4 y 6 actualizadas (6 cerrada); añadidas las preguntas 17 (caudal de primavera × k frente al cauce, hallazgo 7 de generación) y 18 (Manning del asentamiento no explícito). Pruebas: CA-28 y CA-34 corregidos, nuevos CA-28c y CA-41 a CA-45. `estado` sin cambios.

## Cambio admin (2026-11-30): conflictos de arquitectura
C3 (aceptada la recomendada; `agua-nucleo.md`, pregunta 3): el paso 7 del paso diario (estados, tramos cortados, días sin lámina) del día d se evalúa en el paso R del día d + 1, como paso diario diferido declarado (F0; `partida/tiempo`, regla 12). C1: la numeración de fases de ADR-0001 se reinterpreta como subfases de la fase 2 (ADR-0002); nota en ADR-0001. Prueba nueva CA-34. Sin cambio de `estado`.

## Cambio admin (2026-11-30): propagación de obras hidráulicas, riego y capas
F5 incluye las extracciones de pozos (`X_tramo`, paso diario, F3 de obras); regla 12 y Dependencias actualizadas (enlaces a riego y obras); la capa Acuífero declara cadencia diaria; añadido CA-15h. Sin cambio de `estado`. Decisión aplicada: las extracciones a lámina siguen en la fase 1 (la propuesta de riego decía fase 2, en contradicción con la regla 15 y `partida/tiempo`; `[PREGUNTA: aplicada la recomendada …]` en la regla 12).

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Regla 17: el consumo, acarreo y riego a mano de los colonos pasan de «reloj del día, sin escalar» a flujo de actividad × k (`factor_calendario`); los aportes de vuelta también ×k. Regla 14 (relojes): cierra la pregunta 2 de `partida/tiempo`. El método del agua no se toca. `estado` sin cambios.

## Cambio aprobado por el usuario (2026-11-29): el edificio como obstáculo de cota elevada
Interacción, fila de edificios y obras: la huella del edificio aporta una cota de superficie por celda (cimientos, muros; vuelve al terreno al demoler); el agua rodea o rebasa; TR de obstáculos dinámicos al spike y ADR del agua. Pendiente (no aplicado): humedad lateral e infiltración bajo la huella y casos límite (crecida que rebasa, edificio que corta un cauce).

## Cambios sin revisión — 2026-11-23 (antes de la primera revisión)
Por la primera revisión de `mundo/generacion-del-mapa` (ver su `revisiones.md`, decisión D7), con aprobación del usuario:
- Regla 11: el agua sale del mapa solo por los puntos de salida del río (las celdas del borde aguas abajo que ocupa el cauce), no por todo el borde; generación drena el terreno hacia el cauce.
- Interacción, Dependencias y Referencias cruzadas: generación entrega la columna de estratos, el mapa estático del agua (con puntos de entrada y salida) y el punto de inicio.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/agua/hidrologia/especificacion.md: bd3be21b661c3985dd6763723d5d6e59e8f28d55
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: f023d46b9dd90e2daf974d5d2aa1a94ba7e0ddfb

## Revisión — 2026-11-23 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: world-builder, systems-designer, technical-artist, qa-tester, ai-programmer (desplazamiento y escala); síntesis: creative-director
Bloqueos: 10 · Recomendaciones: ~35 · Veredicto anterior resuelto: primera
Resumen: la estructura sirve y ningún pilar se rompe en el concepto, pero las fórmulas no garantizaban el bucle del pilar 1, la lluvia media nunca escurría, las crecidas no podían emerger ni calcularse, los estados no eran computables, los recortes creaban o borraban agua, el acuífero estaba mal dimensionado y faltaba el contrato con terraformación. Se revisó en la misma sesión con las decisiones H-D1–H-D8 del usuario (todas las recomendadas). Aviso: la regla 11 y tres tablas se habían alineado en esta misma sesión por la revisión de generación. La versión revisada necesita una revisión independiente.
Hallazgos:
- [BLOQUEO] F2/F3: la vegetación no subía la recarga; consumo de plantas sin tope; CA-10 por casualidad. → H-D1: I limitada por el hueco, percolación continua con `k_percolacion_mm_dia` y `humedad_campo_pct`, `f_transpiracion_max` (garantía del pilar 1), CA-10c y CA-23.
- [BLOQUEO] Lluvia media diaria menor que la infiltración: sin escorrentía, ramblas secas, sin barro. → H-D2: regla 4, tormentas por estación (`lluvia_mm_estacion`, `tormentas_por_estacion`, `variacion_tormenta`).
- [BLOQUEO] Crecidas sin hidrograma ni "lluvia máxima"; F6 incalculable; el pico no desbordaba. → H-D3: regla 3 (`factor_pico_crecida`, `dias_pico_crecida`); F6 con nivel de crecida por celda y `h_rellano_min`.
- [BLOQUEO] Estados: Inundado sin referencia, cortado sin definir, "supera" frente a "≥", parpadeo; nivel de crecida por cauce pedido por caminos. → H-D4: regla 14 (`margen_inundacion_m`, `histeresis_inundacion_m`); evaluación diaria con ≥; `longitud_corte_min_m` y punto de corte; nivel de crecida ordinaria expuesto.
- [BLOQUEO] Conservación: recortes en F3 y F5, extracciones sin límite, humedad lateral sin fuente, `agua_disponible` mezclaba stock y flujo, CA-01/CA-02 erróneos. → F0 (orden del día), F3 y F5 sin recortes, F4 (suelo o agua libre), F7 humedad lateral conservativa (H-D7), CA-02 diario y por compartimento.
- [BLOQUEO] Cauce de grava y acuífero: percolación no separada, acuífero mal dimensionado, ejemplo de F5 erróneo, zonas sin tamaño. → H-D5: tramos de `longitud_zona_acuifero_m`, descarga en cauce y charca del tramo; H-D8: el cauce pierde por su lecho y puede cortarse; `nivel_acuifero_inicial_frac` 0,3; calibración en CA-23c.
- [BLOQUEO] Contrato con terraformación: sustrato de una columna cambiante, varios cambios por paso, escalones, muros, pasarelas, agua desplazada. → Regla 7 (capa activa) y regla 15 (H-D6 y el resto).
- [BLOQUEO] Unidades y tiempo: 99 mm en un año de 120 días; m³/s frente a día. → Regla 17 (86.400 s), `dias_por_estacion` 90 provisional, conversiones, lista de validaciones.
- [BLOQUEO] pruebas.md: criterios mezclados, CA-17 tautológico, CA-19 contra la regla 15, sin convenciones. → Reescrito: convenciones, CA-01 a CA-27 con subcriterios, tomas fijas.
- [BLOQUEO] Requisitos visuales cualitativos; agua frente a obras. → Tabla estado → señal sin color, borde fundido, días sin lámina (franja de barro), muros, escalones y pasarelas.
- [RECOMENDADO] Aplicado: año 1 normal con sorteo consumido; flujo de números aleatorios propio; desempate de labios; salida libre; humedad inicial del suelo y calendario detenido en el asentamiento; umbral mínimo absoluto; nombres con unidad; cita a caminos regla 10.
- [RECOMENDADO] A "Pendiente de arquitectura": orden de fases del tick e instantánea; publicación para caminos (bandas con histéresis, lista de cambios) y para la vista (versión por trozo, interpolación); suma de extracciones en orden estable; LOD y coste; hipótesis de capacidad del cauce y de pérdida por el lecho.
- [RECOMENDADO] Sin aplicar: velocidad del flujo para caminos; emisores de sonido por tramo; umbral de dibujo separado del de estado; "a punto de secarse" (interfaz).
Decisiones del usuario (2026-11-23): H-D1 infiltración limitada por el hueco, percolación continua y tope al consumo; H-D2 lluvia en tormentas; H-D3 pico de crecida; H-D4 Inundado por margen sobre la orilla; H-D5 acuífero por tramos de unos 500 m; H-D6 agua desplazada que sube la lámina conectada; H-D7 humedad lateral conservativa; H-D8 el cauce puede cortarse por su propia pérdida.
Huellas (git hash-object):
- docs/10-sistemas/agua/hidrologia/especificacion.md (revisada por los especialistas): bd3be21b661c3985dd6763723d5d6e59e8f28d55
- docs/10-sistemas/agua/hidrologia/pruebas.md (revisada por los especialistas): 2bcfce412015ba3512ca5137262256fd38bcefc9
- docs/10-sistemas/agua/hidrologia/especificacion.md (revisada): c0e2890d7e66eb83458f1266bef79cd3939787d1
- docs/10-sistemas/agua/hidrologia/pruebas.md (revisada): 6ca94e115ee69077f87cae934b795999487197b4
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (leída: f023d46b…; tras alinear): 4fc3ad8e118d2774f7c714fa1d2349896b2e1b37
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída: 141a9215…; tras alinear): 73301069b0d061269f038de6d75eb12cad41d9cc
- docs/10-sistemas/logistica/caminos/especificacion.md (leída: ee06c3d4…; tras alinear): f46191d44fbdca145d64c87395cd1895257b4cb1
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-25 — Verdict: NEEDS REVISION (segunda revisión, sesión independiente hidrologia-r2)
Modo: full · Tamaño: M · Especialistas: world-builder, systems-designer, qa-tester, technical-artist; síntesis: creative-director
Bloqueos: 5 de decisión (más ~20 de redacción y coherencia, corregidos en la sesión) · Recomendaciones: ~25 · Veredicto anterior resuelto: sí (los 10 bloqueos del 2026-11-23 siguen resueltos; los nuevos salen de los cambios posteriores y de una lectura más fina)
Resumen: la estructura, los pilares y el contrato con `partida/tiempo` (aprobada) se sostienen: fecha del anuncio, primer día parcial, pico nunca el día 1, fases y ejemplos con `factor_calendario` 6,0875 cuadran. Quedan cinco decisiones de diseño, dos de ellas contra el pilar 3 (el acuífero durante el asentamiento y el agua del riego y del molino), además del significado del pico y del instante en que se evalúan los estados. La sesión corrigió la redacción y la coherencia sin cambiar ninguna decisión del usuario y añadió las decisiones pendientes como preguntas 8 a 13.
Hallazgos:
- [BLOQUEO] Pregunta 2 (significado): F1 y su ejemplo leen el pico como aporte extra y CA-05b/CA-18a como caudal total; F6 (contrato con generación) depende de ello. Bloquea el significado, no el número (del spike). Desacuerdo: el world-builder lo dejaba al spike. Incluye el pico en año seco (pregunta 11).
- [BLOQUEO] Pregunta 8 (nueva): el acuífero durante el asentamiento (activo, fijo o congelado); congelado sin recibir rompe la conservación.
- [BLOQUEO] Pregunta 9 (nueva): riego y acarreo solo retiran agua y el molino la destruye (pilar 3); falta un comando de aporte.
- [BLOQUEO] Pregunta 10 (nueva): los estados se evalúan tras los golpes diarios (42,6 mm de evaporación frente a 50 mm visibles) y "lo que se ve nunca contradice el estado diario" es incumplible. Desacuerdo entre el technical-artist (coinciden al cerrar el día) y el world-builder (evaluar con la instantánea del último paso, antes del paso diario); el creative-director prefiere el instante del world-builder con la regla de dibujo del technical-artist.
- [BLOQUEO] Pregunta 1: no depende del spike y CA-21 no se puede escribir sin ella; recomendación unánime: días de juego sin escalar y umbrales por día natural.
- [BLOQUEO, corregido] Coherencia: tiempo citado como borrador; pregunta "5" por 6 en la regla 17 y CA-28b; "aviso de dique" por aviso de crecida (7a); F2 sin las excepciones de la regla 10 de caminos (7c); regla 2 "puede llegar a 0".
- [BLOQUEO, corregido] F3 dejaba percolar por debajo de la capacidad de campo (contra la regla 8): el término pasa a max(0, W − E − T − W_campo); ejemplo con tres decimales.
- [BLOQUEO, corregido] pruebas.md: toma A (el día 10 podía caer en el pico), toma C (día 80 inexistente con 15 días), toma E (año 1 siempre normal), CA-10a (cifras fuera de ± 0,01), CA-14b (sin k), CA-05b/CA-18a condicionados a la pregunta 2, CA-32 (estado imposible con la regla 12 de tiempo).
- [RECOMENDADO, corregido] Garantía del pilar 1 enunciada sobre la referencia convergida y exigida al ADR; F7 conservativa con varios vecinos y `agua_a` en mm; F5 escrita como tasa (el paso explícito se aparta un 3 %); rango de W_max frente a `espesor_capa_m` (0,3–3 m); f ∈ [0, 1); rangos y ejemplos de F3 y F4 por día natural; ejemplo de F5 con la superficie del tramo; convención de reloj; CA-03a/CA-04 con `prob_anio_humedo` = 0; CA-07a, CA-17b (fronteras), CA-21a; nuevos CA-10f y CA-20d.
- [RECOMENDADO] Decisiones menores como preguntas: corte frente a columna cambiada (12); pozos, muro en la entrada del río y definición de "tramo del cauce" (13); orilla en meandros (añadido a la 7d).
- [RECOMENDADO] Sin aplicar: pregunta 5 (producto 1D del hilo: línea central, mojado coherente con corriente/cortado, ancho mojado, cota y caudal; la garantía visual a R-04/R-06; no bloquea); 7b (la cota la expone hidrología y el estado del tablero es de caminos); datos de la vista con su cadencia (cota de superficie, vector de flujo, caudal por tramo, caída por escalón); reparto a prorrata del hueco del acuífero; descarga sobre celdas rellenadas; CA-23b (10 % sin base), CA-26 (objetivo de 60 s), CA-31 partido, CA-11 con datos reales, CA-18b (bajada), CA-19b/c/d con cifras, criterios de F7 con números, de la columna cambiada y de la charca aislada.
- Para otros documentos: `mundo/terraformacion` regla 16 ("recibe en ese mismo paso" frente a la fase 1 del paso siguiente; clave canónica de encargos frente al identificador de tramos); `partida/tiempo` (aprobada) l.535 llama "pregunta 5" a la de la lámina permanente (es la 6) y dice "preguntas 1 a 5".
Huellas (git hash-object):
- docs/10-sistemas/agua/hidrologia/especificacion.md (revisada por los especialistas): 54d436a151f7d3c541b5ea2c0186c15efea3178a
- docs/10-sistemas/agua/hidrologia/pruebas.md (revisada por los especialistas): 76207780ea300b9d5431c3a39b864eaae9f03f04
- docs/10-sistemas/agua/hidrologia/especificacion.md (tras las correcciones): a225bf76c528d73496f25a253988e58d57cb1399
- docs/10-sistemas/agua/hidrologia/pruebas.md (tras las correcciones): 1dd6601e75c54def953f9ec355a048443075dce4
- docs/10-sistemas/partida/tiempo/especificacion.md (aprobada): bde5633c452f12fc73c5f3441a1c16987a1375b7
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: d246fffe264815548b5df110cd06cd33fca5b9a0
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 641e6420f5ff665c7acfe00f6336c8bfcaa92ad5
- docs/10-sistemas/logistica/caminos/especificacion.md: 2a91e0be373753f2e4dc098eb451ffaafe1ec332
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios sin revisión — 2026-11-25 (decisiones tras la segunda)
Sesión hidrologia-dec. Aplica las decisiones del usuario sobre las preguntas de la segunda revisión; no reabre ninguna ni cambia el estado.
- W1 (pregunta 2, significado, y pregunta 11): el pico es un aporte extra de `factor_pico_crecida` × `caudal_entrada_m3s[primavera]`, en cifras reales y sin `factor_calendario`, sumado al caudal base escalado, con el factor del año (también `factor_anio_seco`). Regla 3, F1 (fórmula de `aporte_pico`, variables, rango, ejemplo con año seco: 0,6 m³/s y 155.520 m³; 1,66 / 1,44 / ~5 veces el base con 15 / 10 / 90 días), F6 inicial, Parámetros. La pregunta 2 queda abierta solo para el número (spike R-04); la 11, cerrada. Pruebas: CA-05a, CA-05b reescrito con cifras, CA-05c nuevo (normal y seco con 10, 15 y 90 días), CA-18a y CA-18c.
- W2 (pregunta 8, opción a): acuífero fijo en su nivel inicial durante el asentamiento (descarga y absorbe hasta el hueco fijo); el asentamiento no conserva el agua y CA-02 cuenta desde el inicio de la partida. Resumen, regla 16, F5, Casos límite. Pruebas: CA-02a y CA-21e nuevo.
- W3 (pregunta 9): comando de aporte (lámina o suelo, con el exceso del suelo a la lámina), limitado al saldo de agua retirada y no devuelta de cada sistema, en la fase 2 justo después de las extracciones; el molino solo lee el caudal. Visión general, regla 12, F0, Interacción (fila de energía/mecánica separada), Casos límite, Pendiente de arquitectura. Pruebas: CA-02a, CA-15d a CA-15h nuevos.
- W4 (pregunta 10): estados, tramos cortados, días sin lámina y nivel de crecida con la foto del último paso del día (instantánea de la fase 2 del paso que cierra el día), antes de los cambios del paso diario; la lámina se dibuja por paso con el mismo umbral y las señales de estado con el último estado diario. Regla 17, Estados y transiciones, F0 paso 7, F6 (cota observada en las fotos), Casos límite, Requisitos visuales, Pendiente de arquitectura; la pregunta 6 se ajusta (el golpe diario aún cuenta al día siguiente). Pruebas: CA-08d y CA-08e nuevos, CA-20d, nota de CA-27, CA-28b.
- W5 (pregunta 1): `dias_max_asentamiento`, `dias_estables_asentamiento`, `umbral_asentamiento_frac_dia` (y `umbral_asentamiento_min_m3`) en días de juego sin escalar. Regla 16, regla 17, Parámetros, Dependencias. Pruebas: CA-21a y CA-21b reescritos, CA-21f nuevo, convención de reloj.
- Interpretaciones que conviene confirmar en la próxima revisión: el saldo por sistema del aporte y su recorte al saldo (W3, lectura de "siempre de agua retirada antes"); la humedad de la foto es la del paso diario anterior (W4); el nivel de crecida se observa en las fotos diarias (W4); `umbral_asentamiento_min_m3` también por día de juego (W5).
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/agua/hidrologia/especificacion.md: 9e3f7c4ee4c5570f42ee68bdc251cbe187f74815
- docs/10-sistemas/agua/hidrologia/pruebas.md: a8064d036e81a8f44b986069f1ef60a77065a98d
- docs/10-sistemas/partida/tiempo/especificacion.md (aprobada, leída): bde5633c452f12fc73c5f3441a1c16987a1375b7

## Cambios sin revisión — 2026-11-25 (criterio sin avisos predictivos)
Sesión hidrologia-cri. Aplica el criterio del usuario del 2026-11-25 (cerrado): se avisa del estado, no de la predicción; no hay "zanja del jugador" como concepto propio. No cambia el estado del documento.
- Regla 14: el nivel de crecida ordinaria pasa a ser un dato interno para las garantías de generación (rellano de inicio, F6); ya no alimenta el aviso de crecida de `logistica/caminos` ni la altura propuesta de las pasarelas, y nunca se muestra ni se avisa.
- Origen en la descripción: caminos ya no pide el nivel de crecida.
- Interacción: generación recibe el nivel de crecida inicial (dueño: hidrología); la fila de caminos pierde el nivel de crecida y el aviso de crecida; la de interfaz deja explícito que solo publica el estado actual.
- F6: dato interno; se quita "no incluye una obra que se está trazando" (era de la vista previa de la herramienta de trazado); la actualización en cada pico queda como [PREGUNTA] sin lector (pregunta 14 nueva).
- Dependencias y Referencias cruzadas: generación como único lector del nivel de crecida; caminos sin el aviso de crecida (regla 9) y sin la regla 14.
- Requisitos de interfaz: avisos críticos solo del estado actual; "charca a punto de secarse" (predicción) pasa a "charca que se ha secado"; sin avisos de crecida, de dique ni de nivel de crecida.
- Pregunta 7: (a) y (d) quedan sin efecto; sigue abierta (b); la orilla en los meandros se mantiene como problema del estado Inundado, sin relación con los avisos.
- Pruebas: CA-18b condicionado a la pregunta 14; CA-18d nuevo (no se publica el nivel de crecida ni otra previsión; marcas solo cuando el agua llega); CA-22a con la nota de la pregunta 14; tomas sin marcas del nivel de crecida; los avisos solo del estado actual.
- Se mantienen: estados Inundado y Cortado, tableros inundados de pasarelas, aviso crítico de agua, sonido de la crecida y `longitud_corte_min_m` (todo estado actual).
- Interpretación que conviene confirmar: "charca a punto de secarse" se trató como aviso predictivo.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/agua/hidrologia/especificacion.md: bad90e30a8342fcc273926437b078f109cb64f1f
- docs/10-sistemas/agua/hidrologia/pruebas.md: aaf250df0d4314669c65d65e5771bf6160fad000

## Cambios sin revisión — 2026-11-25 (el agua no es una entidad; crecida solo inicial)
Sesión hidrologia-c2. Aplica los principios del usuario del 2026-11-25 (cerrados; `production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md`): se avisa del estado, no de la predicción; el agua no es una entidad; el juego valida la física, no el estado del agua. Y la decisión del usuario sobre la pregunta 14 (opción a). No cambia el estado del documento.
- Visión general y regla 6: la depresión es una forma del terreno (conjunto de celdas bajo su borde); charca o lago son el conjunto de celdas con agua visible de una depresión, sin identidad, nombre, ciclo de vida ni avisos propios. El agua solo tiene estado por celda y por tramo del cauce. El desbordamiento se expresa por el punto más bajo del borde de la depresión.
- Regla 10 y F5: la descarga del acuífero va a las celdas del tramo que el mapa estático del agua marca como cauce o charca inicial (la depresión del meandro y su conexión de generación, regla 7), tengan agua o no.
- Regla 15: hidrología no valida ni rechaza un cambio de terreno por el estado del agua.
- Requisitos de interfaz: se quita el aviso "charca que se ha secado" (y queda explícito que no hay avisos de una masa de agua como objeto); quedan tramo cortado e Inundado. Interacción: la fila de interfaz no publica estados de charcas ni lagos.
- Casos límite: el "aviso crítico de agua" deja de ser de hidrología; si los colonos se quedan sin agua, es de `colonos/necesidades` e `interfaz/avisos`. La depresión que se vacía o la que crea la terraformación no son sucesos ni objetos. Relleno o muro "en celdas con agua conectadas".
- Pregunta 14 (opción a), cerrada: el nivel de crecida ordinaria se calcula solo al terminar el asentamiento; se quitan F6 "Después", el nivel en F0 paso 7, su guardado y su presencia en el estado de la partida. Reglas 14 y 16, F6, Interacción, Dependencias, Pendiente de arquitectura.
- Pruebas: CA-14a y CA-21d con las celdas del mapa estático; CA-18b retirado; CA-18e nuevo (no se publica la depresión como objeto ni el suceso de secarse); CA-18f nuevo (el nivel de crecida no cambia el guardado ni el hash); CA-19c con celdas conectadas; CA-22a sin el nivel de crecida; nota de avisos sin "charca que se ha secado".
- Se mantienen como lenguaje descriptivo, no como objetos: "charca" y "lago" en la Fantasía, los ejemplos de F4, los mapas a mano de las pruebas y las listas de las tomas de CA-27.
- Interpretación que conviene confirmar: los estados por tramo del cauce (corriente o cortado) y su aviso de tramo cortado no tratan el río como entidad, porque el tramo es del cauce (terreno y mapa estático), no del agua.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/agua/hidrologia/especificacion.md: f6366f16b8d4a0cc75fbabcf6ef8c4ec8b5fc3f6
- docs/10-sistemas/agua/hidrologia/pruebas.md: 40080cad491004ab00f82522e8eb9229d07361a2

## Revisión — 2026-11-25 — Verdict: NEEDS REVISION (tercera revisión, sesión independiente hidrologia-v)
Modo: lean (lentes aplicadas por la sesión, sin especialistas) · Tamaño: M · Especialistas: ninguno
Bloqueos: 7 de decisión (preguntas abiertas que no dependen del spike R-04) más 3 de redacción y coherencia, corregidos en la sesión · Recomendaciones: 6 · Veredicto anterior resuelto: sí (los cinco bloqueos de decisión de la segunda revisión quedaron cerrados con W1-W5 y están bien aplicados)
Resumen: los cambios desde la segunda revisión (W1-W5, sin avisos predictivos, el agua no es una entidad, crecida solo inicial) están aplicados con coherencia en reglas, fórmulas, estados, interfaz y pruebas, y cuadran con `partida/tiempo` (aprobada), generación (F3, asentamiento, charca inicial como depresión), caminos y terraformación. Las cifras de F1, CA-05b, CA-05c, CA-08d y F5 se recomprobaron. No queda nada estructural: lo que impide aprobar son preguntas abiertas que afectan a reglas y criterios y que no dependen del spike R-04 (3, 7b, 7-orilla, 12, 13a-c), más la nueva 15. Si el usuario las decide o las aplaza de forma explícita, la especificación queda lista para aprobar.
Interpretaciones de hidrologia-dec: se confirman el saldo por sistema (con la pregunta 15 para el traspaso entre sistemas), la humedad del paso diario anterior en los estados (coherente con `partida/tiempo`, regla 12) y `umbral_asentamiento_min_m3` por día de juego. La del nivel de crecida "observado en las fotos diarias" quedó sin efecto con la pregunta 14 (a): F6 es un estacionario calculado una vez. La de hidrologia-c2 (el tramo cortado es del cauce) la confirmó el usuario.
Hallazgos:
- [BLOQUEO, corregido] Regla 6: "el agua solo tiene estado por celda y por tramo del cauce" contradecía el acuífero por tramo y el saldo por sistema; y citaba `pilares.md` para un criterio que aún está en la propuesta del 2026-11-25 sin aplicar. Reescrito y cita corregida.
- [BLOQUEO, corregido] F6: el régimen estacionario no decía con qué condiciones (suelo, acuífero, ET0) ni que no cambia el agua de la partida. Ahora: copia del valle asentado, condiciones del asentamiento (acuífero fijo), y el método al ADR. CA-18a lo comprueba. A confirmar por el usuario.
- [BLOQUEO, corregido] Regla 15 (el juego valida la física) sin criterio: CA-19h nuevo.
- [BLOQUEO] Pregunta 7 (b): el tablero "inundado" de hidrología ("llega", sin histéresis) y el Cortado de caminos ("pasa de", con `histeresis_agua_m`) son dos estados del mismo tablero. Anotado en la pregunta.
- [BLOQUEO] Pregunta 7 (orilla en meandros), 12 (corte), 13 (a pozos, b entrada cerrada, c "tramo del cauce" y corte por sección), 3 (reloj de la franja de barro, que caminos espera): afectan a reglas o criterios y no dependen de R-04.
- [BLOQUEO] Pregunta 15 (nueva): saldo del aporte cuando un sistema retira y otro devuelve.
- [RECOMENDADO] Regla 14: "un cauce del mapa estático" no dice si cuenta la orilla de ramblas, meandros y charca inicial (la profundidad citada es la del cauce del río).
- [RECOMENDADO] CA-19b: "un cambio en el paso t" no distingue el paso en que llega el comando del paso en cuya fase 1 se aplica.
- [RECOMENDADO] Las preguntas 2, 4, 5 y 6 dependen del spike R-04 y no bloquean la revisión de diseño; la 6 sigue siendo la de más riesgo para el estado Cortado.
- Para otros documentos: `partida/tiempo` (aprobada) l.531 y l.535 siguen con las preguntas de hidrología antiguas (CA-05b/CA-18a ya alineados; "preguntas 1 a 5"); `logistica/caminos` l.441 cita `partida/tiempo (borrador)`; `docs/00-vision/pilares.md` aún sin los criterios de la propuesta del 2026-11-25, que hidrología ya cita.
Huellas (git hash-object):
- docs/10-sistemas/agua/hidrologia/especificacion.md (revisada): f6366f16b8d4a0cc75fbabcf6ef8c4ec8b5fc3f6
- docs/10-sistemas/agua/hidrologia/pruebas.md (revisada): 40080cad491004ab00f82522e8eb9229d07361a2
- docs/10-sistemas/agua/hidrologia/especificacion.md (tras las correcciones): fe396ce39a757336d2e37a84b3d846698147e597
- docs/10-sistemas/agua/hidrologia/pruebas.md (tras las correcciones): 817c160be4c5d90e2b7fcda7a22ed3d61dabd4e2
- docs/10-sistemas/partida/tiempo/especificacion.md (aprobada): bde5633c452f12fc73c5f3441a1c16987a1375b7
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 31b232e6e5a954cbdc2df101b14f096623300965
- docs/10-sistemas/mundo/terraformacion/especificacion.md: d7eb585e1d49aa406ec6edc36ff2b2b5d4bed325
- docs/10-sistemas/logistica/caminos/especificacion.md: 121e79c9ca626707e72a11a70d0308621df307c6
- production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md: 67beacd7d2eec85a2838f080abbf6ab072eb265a
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios sin revisión — 2026-11-25 (decisiones tras la tercera)
Sesión hidrologia-d2. Aplica las decisiones del usuario del 2026-11-25 sobre las preguntas de la tercera revisión, todas la opción recomendada. No reabre los principios ni las decisiones anteriores ni cambia el estado del documento. Siguen abiertas, sin bloquear, las preguntas 2, 4, 5 y 6 (spike R-04).
- W6 (pregunta 7 b): hidrología publica solo la cota de la superficie del agua; el estado del tablero de una pasarela es el Cortado de `logistica/caminos` (su regla 9). Se quita el tablero "inundado" de la regla 15, Interacción (construcción y caminos) y Casos límite; Referencias cruzadas. Pruebas: CA-18d y CA-19g reescritos.
- W7 (pregunta 7, orilla en los meandros): la cota de orilla de un sitio es la más alta entre los puntos del cauce cercanos. Regla 14, Casos límite y parámetro nuevo `tolerancia_orilla_m` (60 m, rango 0–300). Pruebas: CA-17d nuevo.
- W8 (pregunta 12, opción a): el agua del suelo cortado llena primero el hueco de la nueva capa activa y solo el exceso pasa a la lámina, como con una columna cambiada. Regla 15 y Casos límite. Pruebas: CA-19d reescrito con cifras (limo sobre limo y sobre grava).
- W9 (pregunta 13): (a) los pozos se aplazan a `agua/obras-hidraulicas`: el acuífero no atiende extracciones (regla 12, F0 paso 6, F5 sin X, Dependencias); CA-14b retirado. (b) Una celda de entrada cerrada por un muro, una pared de roca o un relleno recibe el caudal por su superficie, y el agua sigue la gravedad (regla 2, Casos límite; terraformación, regla 11); CA-16c nuevo. (c) El tramo del cauce es el mismo tramo fijo que el del acuífero; una sección está sin agua si ninguna de sus celdas tiene lámina visible, y el corte se mide a lo largo de la línea central (Estados y transiciones, Parámetros, Requisitos visuales). Pruebas: CA-20a y CA-20b reescritos, CA-20f nuevo.
- W10 (pregunta 3): `dias_franja_barro` en días de juego sin escalar. Regla 17, Estados, Parámetros, Requisitos visuales, Dependencias (tiempo). Pruebas: CA-20d sin la nota de la pregunta, CA-20e nuevo y convención de reloj.
- W11 (pregunta 15, opción a): saldo por sistema sin traspaso; `agua/riego` y `colonos/necesidades` declararán que devuelven el agua con el mismo sistema que la retiró. Regla 12, Interacción, Casos límite, Dependencias. Pruebas: CA-15f (cita) y CA-15i nuevo.
- W12: confirmada la corrección de F6 de la tercera revisión (copia del valle asentado; el agua inicial no cambia). F6 lo cita; CA-18a ya lo comprueba.
- Se cierran las preguntas 3, 7, 12, 13 y 15 con su decisión y fecha, y se añaden W6–W12 al párrafo de decisiones.
- Interpretaciones que conviene confirmar en la próxima revisión: (1) "puntos del cauce cercanos" (W7) son los que no están más lejos que el más cercano más `tolerancia_orilla_m`, un parámetro nuevo con valor propuesto de la mitad de `ancho_lecho_seco_m`; (2) "como los del acuífero" (W9 c) se lee como los mismos tramos, no solo del mismo tipo; (3) una racha de corte se mide sobre el cauce entero y corta todos los tramos que toca, con su punto de corte en la primera sección aguas arriba; (4) la sección del cauce se toma en cada punto de la línea central que entrega generación; (5) la entrada cerrada vale también para un relleno, no solo para muros y paredes; (6) el corte conserva el agua total de la celda (lo que queda más lo cortado), sin suponer cómo se reparte en la columna.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/agua/hidrologia/especificacion.md: 59aa39863352aa7cfe92bf514b8602b24dc7d570
- docs/10-sistemas/agua/hidrologia/pruebas.md: 548cfbc95ea0981320287b4039ae459f843f051a
- docs/10-sistemas/partida/tiempo/especificacion.md (aprobada, leída): bde5633c452f12fc73c5f3441a1c16987a1375b7
- docs/10-sistemas/logistica/caminos/especificacion.md (leída): 1c841b016a7c0a7841cf07a58c43b1304cfb283a
- docs/10-sistemas/mundo/terraformacion/especificacion.md (leída): 3f34f06622fe2dd573f313706fb7a58386a724c5
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md (leída): 7a6056f356b610904e24f64c32b83fd03e4312c1

## Revisión — 2026-11-25 — Verdict: APPROVED (cuarta revisión, verificación acotada, sesión independiente hidrologia-v2)
Modo: lean acotado (sin especialistas; revisa los cambios W6-W12 y sus cruces) · Tamaño: M · Especialistas: ninguno
Bloqueos: 0 · Recomendaciones: 3 · Veredicto anterior resuelto: sí (los bloqueos de decisión de la tercera revisión quedaron cerrados con W6-W12, bien aplicados en reglas, estados, casos límite, parámetros, preguntas y pruebas)
Resumen: W6-W12 están aplicados con coherencia y cuadran con `logistica/caminos` (regla 9: Cortado de la pasarela con `histeresis_agua_m`; regla 10; barro y su reloj en días de juego), `mundo/terraformacion` (regla 11: el río es orografía y la entrada se puede cerrar; regla 16 y fases), `mundo/generacion-del-mapa` (`ancho_lecho_seco_m` = 120, línea central del cauce, regla 7) y `partida/tiempo` (aprobada, sin cambios desde la tercera). Se recomprobaron las cifras de CA-17d, CA-19d, CA-20e y CA-08d. Las cuatro interpretaciones vigentes no causan problemas con los valores por defecto. Quedan abiertas solo las preguntas 2, 4, 5 y 6, que dependen del spike R-04 y no afectan a lo que se aprueba ahora. La especificación queda lista para aprobar.
Hallazgos:
- [CORREGIDO] CA-19b: "un cambio en el paso t … responde en t + 1" contradecía CA-19h, terraformación (regla 3/cadencias) y F0, donde el cambio se aplica en la fase 1 y el agua de la fase 2 del mismo paso ya lo ve. Reescrito con las fases.
- [CORREGIDO] CA-20f: "un único punto de corte, en el tramo 2" suponía una numeración no dicha; ahora numerados de aguas arriba a aguas abajo.
- [CORREGIDO] Pregunta 3: la pregunta de caminos sobre su reloj ya está cerrada en `logistica/caminos` (mismo reloj); preguntas 14 y 15 reordenadas; sangría suelta en Estados y transiciones.
- [RECOMENDADO] Regla 14 y `tolerancia_orilla_m`: en un tramo recto, la tolerancia también mete en la orilla puntos del mismo cauce aguas arriba, más altos en `pendiente_cauce_min` × distancia. Con los valores por defecto son unos 0,035 m (0,0005 × 70 m), muy por debajo de `margen_inundacion_m`; en el extremo de los rangos (0,005 × 300 m) es 1,5 m y la inundación dejaría de contar. Propuesta de restricción de validación, a decidir por el usuario.
- [RECOMENDADO] Regla 14: sigue sin decir si la orilla de ramblas, meandros abandonados y charca inicial cuenta como "cauce" (su profundidad no la da la regla 2 de generación). Arrastrado de la tercera revisión; a decidir por el usuario.
- [RECOMENDADO] Las preguntas 2, 4, 5 y 6 dependen del spike R-04; la 6 sigue siendo la de más riesgo para el estado Cortado y su aviso.
- Detalle menor: en `pruebas.md` algunos ID van fuera de orden (CA-15i antes de CA-15g, CA-17d antes de CA-17c, CA-20f antes de CA-20c); se dejan para no mover filas.
- Para otros documentos: `mundo/terraformacion`, caso límite "Si un encargo cierra la entrada o la salida del río", cita solo la regla 13 de hidrología; conviene citar también la 2 (entrada cerrada, W9 b). Siguen pendientes las de la tercera revisión (`partida/tiempo` l.531 y l.535; `logistica/caminos` cita tiempo en borrador; `pilares.md` sin el criterio del agua que no es una entidad).
Huellas (git hash-object):
- docs/10-sistemas/agua/hidrologia/especificacion.md (revisada): 59aa39863352aa7cfe92bf514b8602b24dc7d570
- docs/10-sistemas/agua/hidrologia/pruebas.md (revisada): 548cfbc95ea0981320287b4039ae459f843f051a
- docs/10-sistemas/agua/hidrologia/especificacion.md (tras las correcciones): 63c7fcc29c57b68c92bd3276663b7368a92cf511
- docs/10-sistemas/agua/hidrologia/pruebas.md (tras las correcciones): 9b1550744546e21cca9f36e03bd3edade75e1d85
- docs/10-sistemas/partida/tiempo/especificacion.md (aprobada): bde5633c452f12fc73c5f3441a1c16987a1375b7
- docs/10-sistemas/logistica/caminos/especificacion.md: 6660da31189c07b2f84330033bc4aec765502877
- docs/10-sistemas/mundo/terraformacion/especificacion.md: df7fc610cc7e446096cca5ae386f206fc49fd30c
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 7a4fb0f26cd07483fbe0d39337eae05d65a9ae32
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md: 67beacd7d2eec85a2838f080abbf6ab072eb265a
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisiones y aprobación del usuario — 2026-11-25 (tras la cuarta revisión)
- **`tolerancia_orilla_m` con la pendiente** (recomendación 1 de la cuarta): opción (a). Nueva restricción de validación: `pendiente_cauce_min` × `tolerancia_orilla_m` < `margen_inundacion_m` − `histeresis_inundacion_m`. El margen elegido (el margen menos la histéresis) es lectura de la sesión principal sobre «una fracción del margen».
- **Qué cauce cuenta para la inundación** (recomendación 2): opción (a). En el MVP solo cuenta el cauce del río; ramblas, meandros abandonados y la depresión de la charca no se usan como orilla (regla 14).
- **Aprobación:** con la cuarta revisión en «lista para aprobar» y estas dos decisiones aplicadas en la sesión principal, el usuario aprueba la especificación (estado: aprobado). Las preguntas 2, 4, 5 y 6 dependen del spike R-04. Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin.

## Cambios en modo admin — 2026-11-26 (sin aviso de tramo cortado; inundación alineada con interfaz/avisos)
Sesión principal en modo admin. Sin /design-review; el estado no cambia.
- **El tramo del cauce cortado no se avisa nunca** (decisión del usuario, 2026-11-26: un cauce no es una entidad, es orografía más agua; cortarlo para una presa o al acumularse el agua es normal). Se quita de los requisitos de interfaz, de la fila de `interfaz/avisos` en Interacción y de la nota de `pruebas.md`; el caso límite del cauce que se seca lo dice. El estado interno corriente/cortado se queda: lo usan la vista, la capa hídrica y las pruebas del cauce. Deja sin efecto la interpretación confirmada en la segunda revisión («los estados por tramo del cauce y su aviso de tramo cortado no tratan el río como entidad»): el estado se queda, el aviso no.
- **Inundación** (`interfaz/avisos`, reglas 6 y 13): como mucho una vez por estación; crítica solo si cubre algo de la colonia (camino, obra, acopio o colono); una inundación ya avisada que pasa de cubrir solo terreno a cubrir algo de la colonia escala a crítica una sola vez por inundación y estación.
- El criterio «el agua no es una entidad» ya está aplicado en `docs/00-vision/pilares.md` (cita actualizada); `logistica/caminos` figura como aprobada.
- `pruebas.md`: nota de avisos ajustada; CA-18g nuevo (no se publica el tramo cortado para avisos).
- Sin vados (decisión del usuario, 2026-11-26): F2 ya no nombra el vado entre lo que no aporta factor de infiltración.
- Regla 14 y Estados (petición de avisos-rev, 2026-11-26): una celda del cauce del río nunca está Inundado; con agua está Con agua. Es lo que ya fijaba CA-17a; ahora lo dice el texto.

## Cambios en modo admin — 2026-11-26 (propagación de clima)
Sesión principal en modo admin, con las decisiones de `mundo/clima` (borrador, 2026-11-26; su sección Dependencias) y la elección del usuario del factor de lluvia del año (0,6 / 1,4). Sin /design-review; el estado no cambia.
- Clima deja de ser contrato provisional: Referencia rápida, Interacción (fila propia de clima y de tiempo), Dependencias y Referencias cruzadas; `relacionados` lo añade.
- Regla 2: el tipo de año lo sortea clima con su propio flujo; hidrología lee el del año en curso. El factor del caudal por tipo de año (`factor_anio_seco`, `factor_anio_humedo`) sigue aquí. El año 1 normal lo garantiza clima.
- Regla 4: las tormentas las sortea clima con su propio flujo y le da a hidrología la del día. La lluvia de la estación es `lluvia_mm_estacion` × el factor de lluvia del año (`factor_lluvia_anio_seco` 0,6, `factor_lluvia_anio_humedo` 1,4): ya no es siempre la de un año normal.
- F1, fila `tipo_año`: origen `mundo/clima`. F4, fila ET0: origen `mundo/clima`.
- Parámetros: `prob_anio_seco`, `prob_anio_humedo`, `max_anios_secos_seguidos`, `lluvia_mm_estacion`, `tormentas_por_estacion`, `variacion_tormenta` y `et0_mm_dia` salen de la tabla y se enlazan a clima, con los dos factores de lluvia nuevos. La restricción `prob_anio_seco` + `prob_anio_humedo` ≤ 1 pasa a clima; `tormentas_por_estacion` ≤ `dias_por_estacion` / 2 se sigue comprobando aquí (y en clima).
- Casos límite, año seco tras otro: el sorteo es de clima; en un año seco baja también la lluvia.
- Comprobado: la garantía del pilar 1 (F2, F3), el invariante por proceso (regla 17) y las restricciones de validación no dependen de que la lluvia de la estación sea fija; los ~300 mm anuales de Parámetros son los de un año normal.
- pruebas.md: CA-03a pasa a probar que hidrología usa el tipo que publica clima sin sortearlo; CA-03d y CA-04 retirados (los cubren CA-01, CA-03 a CA-05 y CA-11 de clima; la secuencia exacta de CA-04 se propone a clima); CA-06a pasa a probar la lluvia aplicada con el factor del año (80, 48 y 112 mm); CA-33 anota que `tormentas_por_estacion` es de clima.

## Cambios en modo admin — 2026-11-26 (propagación de recursos-rev)
Sesión principal en modo admin, con la primera revisión de `produccion/recursos-y-materiales` (NEEDS REVISION, decisiones del usuario del 2026-11-26; commit bd852d0). Sin /design-review; el estado no cambia.
- Casos límite: nuevo caso; los montones sueltos, como los acopios, no cambian el agua (no desplazan lámina, no frenan el flujo ni cambian la infiltración) y en el MVP el agua no los mueve. Hidrología solo publica la lámina de su celda.
- Interacción: nueva fila `produccion/recursos-y-materiales` (lámina por celda para los montones). «Dependen de hidrología»: recursos, débil, y ya la nombra en sus dependencias.
- Sin cambios en el agua ni en pruebas.md: no cambia ningún proceso; el criterio de lámina de los montones lo prueba recursos.

## Cambios en modo admin — 2026-11-26 (propagación de luz-rev y clima-rev)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-26 en la revisión de `interfaz/ciclo-de-luz` (luz-rev: regla 10 ampliada) y en la de `mundo/clima` (clima-rev). Sin /design-review; el estado no cambia.
- De luz-rev. Requisitos visuales, punto nuevo «De noche»: el agua se distingue del terreno de noche y con la luz fija, y el agua turbia de Inundado se distingue de noche del agua normal; el reflejo del cielo es aspecto, no la garantía. Referencia rápida, Dependencias y Referencias cruzadas: añade `interfaz/ciclo-de-luz` (débil); `relacionados` lo añade.
- De clima-rev. Regla 8: la evaporación depende de la ET0 de la estación y de la sombra de la vegetación; del microclima solo cuenta esa sombra, que calcula hidrología (clima, regla 5). Sustituye «depende de la estación y del microclima».
- De clima-rev. F2 y F4 (variables), Dependencias y Referencias cruzadas: la cobertura incluye los cultivos según su fase y vale 0 en los sitios con agua visible; es la misma que usa clima (su regla 11).
- De clima-rev. Pendiente de arquitectura (spike R-04): la recalibración de los parámetros con el factor de lluvia del año.
- pruebas.md: tomas nuevas G (A de noche y con la luz fija: el agua se distingue del terreno sin depender del reflejo) y H (E de noche: Inundado se distingue del agua normal) en CA-27.
- Comprobado sin cambios: con cobertura 0 en un sitio con agua visible, F2 y F4 siguen dentro de rango y la garantía del pilar 1 no cambia (compara sitios con el mismo forzamiento).

## Cambios en modo admin — 2026-11-26 (decisiones de las segundas revisiones)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-26 sobre la segunda revisión de `mundo/clima` (decisión 14 y dependientes que no la nombraban) y la cuarta clase de procesos de `partida/tiempo` (clima 4a). Sin /design-review; el estado no cambia. Ningún número ni fórmula cambia.
- F2 y F4 (variable cobertura): «agua visible» es el estado Con agua o Inundado del sitio ese día (clima 14). Vegetación publica la cobertura de las plantas, y quien la lee la pone a 0 en esos sitios: clima al leerla (clima 14) e hidrología en sus F2 a F4, como ya decía su definición.
- Dependencias: generación, terraformación y caminos figuraban como borrador y están aprobadas. La fila de tiempo dice que hidrología usa tres de las cuatro clases de la regla 4; la cuarta, la muestra por día de juego, es del tiempo del día de clima. La regla 17 y Referencias cruzadas, igual.
- «Dependen de hidrología»: añade `mundo/clima` (débil, microclima: estado Con agua o Inundado del día y humedad del suelo, cerrados en la fase 3), que ya nombra a hidrología.
- pruebas.md: sin cambios; la lectura del «agua visible» por clima la prueba clima.

## Cambios en modo admin — 2026-11-26 (decisiones de las terceras revisiones)
Sesión principal en modo admin, con las decisiones del usuario sobre las terceras revisiones (avisos-rev3, decisión 10a: sin cambios en el agua). Sin /design-review; el estado no cambia.
- Interacción, fila de `mundo/clima`: «Lámina y humedad del suelo» pasa a «Estado (Con agua o Inundado) y humedad del suelo», como ya dicen las reglas.
- Nada más: la charca conectada con el río por una rambla se acepta como caso límite de avisos y no se propone nada a hidrología. Sin cambios en pruebas.md.

## Cambios en modo admin — 2026-11-27 (decisiones de suelo, vegetación y almacenamiento)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-27 (opción recomendada en todas las preguntas de `mundo/suelo`, `ecologia/vegetacion` y `logistica/almacenamiento`; suelo P12, vegetación P10a y P11). Sin /design-review; el estado no cambia.
- `mejora_veg`, `sombra_veg` y `sombra_orilla` pasan de dueño a vegetación con los mismos valores; aquí quedan enlazados (F2, F4, Parámetros, Interacción, Dependencias).
- Define `cobertura_orilla` (F4): media de la cobertura publicada en las celdas sin agua visible a `radio_orilla_m` o menos. `radio_orilla_m` es un parámetro nuevo de hidrología; su valor (4 m) es una propuesta por calibrar: pregunta abierta 16 con opciones.
- Las propiedades hidráulicas por sustrato pasan de «provisional, de suelo» a «de suelo». `humedad_campo_pct` pasa a ser por sustrato (50 en todos; sin cambio de comportamiento). F3: `W_campo` es la suma ponderada por la retención de cada estrato y `H_campo = 100 × W_campo / W_max` (forma elegida por coherencia con `W_max`; con valores iguales es `humedad_campo_pct`).
- La materia orgánica no cambia la hidráulica en el MVP (regla 7). La cobertura que se lee incluye lo que publica vegetación, con los cultivos sumados en un solo T_plantas (F3).
- pruebas.md: CA-10g (capacidad de campo por sustrato), CA-13d (`cobertura_orilla`) y CA-13e (materia orgánica sin efecto); CA-10d cita H_campo.

## Decisiones del usuario aplicadas — 2026-11-27 (preguntas nuevas de suelo, vegetación y almacenamiento)
Sesión principal en modo admin; el estado no cambia (aprobada).
- **Pregunta 16 cerrada, opción (a):** `radio_orilla_m` = 4 m, provisional, por calibrar con el spike R-04 y CA-13. Actualizadas la pregunta, la fila de `radio_orilla_m` en Parámetros y su descripción en F4.
- **Confirmada** la combinación de `humedad_campo_pct` por sustrato en una capa mixta: suma ponderada por la retención de cada estrato (`W_campo`, `H_campo = 100 × W_campo / W_max`); con 50 en todos no cambia nada. Ya estaba escrita en F3 y la cubre CA-10g.
- pruebas.md: sin cambios.
- Preguntas abiertas de hidrología tras el cambio: 4 (2, 4, 5 y 6).

## Cambio admin (2026-11-29): tormenta repartida en su duración y humedad/acuífero
Sesión principal en modo admin, decisión del usuario (ADR-0001 D6 y D8). Sin /design-review; el estado no cambia.
- Regla 4, F0 (paso 1) y F2: la tormenta ya no es «un día de juego» repartido sin más; cae en un día durante la duración que da clima (1–3 h, variable) y la lluvia entra repartida. Sumas exactas por estación intactas.
- Pendiente de arquitectura: humedad y acuífero, opción más optimizada, previsiblemente en GPU junto al agua (dirección del usuario).
- pruebas.md: CA-07b.

## Cambio admin (2026-12-23): caudal de entrada a una quinta parte
Sesión principal en modo admin, decisión del usuario (`production/informes/decisiones-2026-12-23-caudal.md`). `estado: aprobado` se mantiene.
- `caudal_entrada_m3s` (primavera / verano / otoño / invierno): de 0,3 / 0,03 / 0,1 / 0,15 a 0,06 / 0,006 / 0,02 / 0,03. Actualizados Parámetros, los ejemplos de F1 (verano, pico y base de primavera; el factor 1,66 del pico sobre el base no cambia) y la pregunta 17.
- pruebas.md: CA-30 (verano: 3.155,76 m³ con 15 días y 518,4 m³ con `factor_calendario` = 1).
- Informe: `production/informes/cambios-de-diseno/cambio-caudal-2026-12-23.md`.
