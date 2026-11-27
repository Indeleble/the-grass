---
titulo: Revisiones — Necesidades
sistema: colonos/necesidades
estado: borrador
fecha: 2026-11-27
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Necesidades

## Decisiones del usuario (2026-11-27)
Sesión `aplicar-nec`. El usuario eligió la recomendación en las once decisiones (D1 a D11) de la revisión siguiente (la de abajo). Aplicadas en `especificacion.md` y `pruebas.md`; el estado sigue en borrador y falta la segunda `/design-review`.

| Decisión | Elegido | Dónde queda |
|---|---|---|
| D1 agua escasa | Reparto proporcional de hidrología: misma fracción de lo pedido, sin rechazo | Regla 13, caso 3, CA-30 |
| D2 comida y combustible escasos | Servicio parcial; prioridad al nivel más bajo, desempate por identificador; latencia de un paso, cantidad fija al reservar, liberación, espera sin reintentos | Reglas 12, 21 y 29; casos 3 y 4; CA-22, CA-69 a CA-71 |
| D3 leña al empezar | Pila de ~1 m³ ya almacenada en el campamento (`lena_inicial_campamento_m3`); requisito a `partida/inicio-y-fin` | Requisito 8, Parámetros, CA-76 |
| D4 calor de noche | Fuego de la noche en la velada; el calor no baja durmiendo en el hogar | Reglas 5 y 15, F1, F2, F4, casos 10 y 11, CA-32, CA-45, CA-72 a CA-74 |
| D5 descanso y urgencia | La regla 11 no se aplica al descanso; con el descanso agotado vuelve a casa a dormir hasta superar `umbral_carencia` | Reglas 11 y 18, CA-54, CA-57, CA-58 |
| D6 qué cubre el calor | Etiqueta `combustible` con puntos por unidad (`calor_pts_por_unidad`) | Regla 15, F2, Parámetros, CA-01, CA-47 |
| D7 frontera letal | «Más de» `horas_agotado_letal`, contado en pasos | Regla 19, CA-34 a CA-36, CA-45 |
| D8 mínimo de sueño | Solo la desigualdad del descanso (5,82 h); fuera «menos de 8 h» | Caso 14, validación, CA-26 |
| D9 `m3_max_quema` | 0,01 m³ (60 puntos) | F2, F5, Parámetros, CA-11, CA-65, CA-73 |
| D10 `sin_existencias` | «Sin fuente alcanzable» | Regla 24, caso 1, CA-38 |
| D11 reglas del horario | Las seis del creative-director (servicio empezado se termina; varias necesidades por nivel más bajo; repetición; franja libre con servicio; tabla de destino; duración desde la llegada) | Regla 28, CA-63 a CA-68, CA-77 |

También: requisito de comida a `produccion/recoleccion` o `agricultura/cultivos` (unos 18 kg/día para 12 colonos, primera fuente antes del día 38; requisito 15). `pruebas.md`: reescritos CA-01, 11, 19, 20, 21, 22, 25, 26, 30, 31, 32, 34 a 40, 43, 45, 47, 48 y 50 (los demás, sin cambios) y añadidos CA-51 a CA-81 (reglas 5, 9, 11, 13, 17, 18, 21, 23, 25, 26, 28 y 29; casos 2, 12, 13, 15, 17, 18 y 19); no se renumera.

Dos preguntas nuevas, sin resolver y marcadas como `[PREGUNTA]` en la especificación: 17 (qué combustible si hay varios) y 18 (destino en una franja de servicio sin nada que atender; provisional: el hogar).

Recomendaciones de la revisión que no eran decisiones D y siguen pendientes: lectura de `Tmin_hogar` en la fase 2 del primer paso del día, celda del aporte de agua en el campamento, plazas asignadas a medianoche, identificador de una celda de orilla, validar `umbral_servicio` < 100 y tope por servicio frente al hueco de desgaste, y la nota de decisiones por eventos en el ADR.

## Revisión — 2026-11-27 — Verdict: NEEDS REVISION
Modo: full · Tamaño: L · Especialistas: systems-designer, qa-tester, ai-programmer, economy-designer; síntesis del creative-director
Bloqueos: 8 · Recomendaciones: 14 · Veredicto anterior resuelto: primera
Sesión: `necesidades-rev1`, sin el usuario delante. Las 16 preguntas del documento las decidió el usuario y no se reabren.

Resumen: el diseño respeta los pilares. Los colonos se cuidan solos según el horario y las condiciones del valle, el agua bebida vuelve, la ceniza se queda y quemar es talar. Lo que impide implementar es otra cosa: un choque con hidrología (aprobada), una partida que empieza sin leña que se pueda quemar, y un horario al que le faltan reglas de transición. `pruebas.md` necesita reescribir unos 20 criterios y añadir los que faltan. El núcleo está bien: casi todo son reglas que añadir, no diseño que rehacer.

### Completitud: 10/10 obligatorias, más las dos según el caso (visuales y sonoros, referencias cruzadas)
### Dependencias
Existen: `partida/tiempo`, `produccion/recursos-y-materiales`, `mundo/clima`, `agua/hidrologia`, `logistica/almacenamiento`, `interfaz/avisos`, `mundo/generacion-del-mapa`, `mundo/suelo`, `colonos/atributos-y-habilidades`.
No tienen especificación, como dice el documento: `colonos/ciclo-de-vida`, `colonos/trabajo`, `colonos/transporte`, `construccion/edificios`, `partida/inicio-y-fin`, `interfaz/capas-de-informacion` y `partida/guardado`.

### Cruces con los documentos de main
- Recursos ya incluye `comida` y `ceniza` en su catálogo (regla 12), con la masa de 600 kg/m³. Almacenamiento admite `comida` en `pila_exterior` (regla 2). Avisos tiene los dos tipos nuevos (regla 6). Generación tiene `lena_arranque_min_m3` = 5. Tiempo tiene aplicada la pregunta 1 (caso 9). La fila 10 del mapa de sistemas está completa. Las frases de esta especificación que lo daban por pendiente se han corregido (ver «Corregido en esta revisión»).
- **Conflicto con hidrología (aprobada), caso límite de la línea 325:** cuando el agua no llega para todos, cada extracción recibe la misma fracción de lo que pidió, y el reparto no depende del orden. Esta especificación hace otra cosa: rechaza el comando y gana el colono de menor identificador (regla 12, caso 3 y CA-30). Ver D1.
- Ceniza: coincide con suelo, regla 8 (el montón no cambia el suelo hasta que procesos fije la tasa), y con la decisión de que cualquier cantidad mayor que 0 forma un montón visible.

### Preguntas abiertas: 0 `[PREGUNTA]` (las 16 están resueltas por el usuario)

### Hallazgos
- [BLOQUEO] Regla 12, caso 3 y CA-30 · hidrología: el agua escasa se reparte en proporción y no se rechaza (D1). [revisión]
- [BLOQUEO] Regla 15, requisito 8 y pregunta 13 · arranque: el día 1 de primavera tiene una mínima de 6,2 °C y todos están al raso, así que ya hay frío. La leña de arranque son árboles en pie y no hay leña en ningún almacenamiento. El calor llega a 0 hacia el día 2 y puede haber muertes hacia el día 4 o 5 (D3). [economy-designer]
- [BLOQUEO] Reglas 5, 10 y 11, caso 13 y tabla de actividad · horario: faltan cuatro reglas (D11). Qué pasa con un viaje que cruza el fin de una franja (07:30, 22:00). En qué orden se atienden y encadenan varias necesidades en la misma franja. Si el servicio se repite dentro de la franja con el tope por servicio. Y qué destino tiene el colono en cada franja: hoy las franjas `libre` que cubren algo (`tarde` y `velada`) contradicen «libre: en su hogar». [ai-programmer, systems-designer]
- [BLOQUEO] Regla 11 y regla 18 · descanso: al raso, el descanso está Urgente en horas de trabajo desde el día 8, y la regla 11 mandaría al colono a dormir a media tarde. Además, un colono con el descanso agotado en franja de trabajo no puede dormir y no se dice qué hace (D5). [systems-designer, ai-programmer]
- [BLOQUEO] Reglas 12, 14 y 21 · reservas: falta definir cinco cosas. La latencia de un paso. Que la cantidad se fija al reservar. Que la reserva se libera si el colono aborta o el almacenamiento se retira. Que el agua no se reserva. Y que con existencias escasas el rechazo de todo o nada lleva a reintentos sin fin, y por identificador siempre pierden los mismos colonos (D2). [ai-programmer]
- [BLOQUEO] Parámetros · `duracion_servicio_h` no aparece en ninguna regla: no se sabe cuándo termina el servicio ni cuándo se emite el consumo. Afecta a CA-43. [ai-programmer, qa-tester]
- [BLOQUEO] Regla 19 frente a CA-34: la regla dice «superan» (más de 72 h) y el criterio emite el comando a las 72,0 h (D7). [systems-designer, qa-tester]
- [BLOQUEO] `pruebas.md`: CA-19 y CA-20 no dicen que las decisiones se evalúan en cada paso. CA-22 no da los niveles (y la reserva parcial depende de D2). CA-25 no fija el orden en la fase 3 al demoler. CA-26 contradice el caso 14 (D8). CA-38 contradice la tabla de avisos, que dice «sin fuente alcanzable» donde la regla 24 dice «sin existencias» (D10). CA-50 no da comida al soak, así que la colonia muere hacia el día 38. [qa-tester]
- [RECOMENDADO] Regla 15 y F4 · calor de noche: en las 8 h de sueño no hay servicio. Con plaza, la carencia llega de madrugada con mínimas de −7,7 °C o menos; al raso, desde −1,8 °C. Eso da un aviso crítico con pausa aunque la pila esté llena. El caso 11 (−10 °C) lo oculta (D4). [economy-designer, systems-designer]
- [RECOMENDADO] Regla 15 y F2 · qué cubre el calor, el ID `lena` o la etiqueta `combustible`, cuando F2 está en m³ (D6). [economy-designer]
- [RECOMENDADO] F2 · `m3_max_quema` = 0,02 no limita nunca: 0,02 × 6.000 = 120 puntos, más que el máximo de 100 (D9). [systems-designer]
- [RECOMENDADO] Parámetros · `umbral_servicio` = 100, que el rango admite, provoca viajes para servirse 0. Validar «cantidad > 0» o limitar el rango a 50–99. [systems-designer]
- [RECOMENDADO] Validación · tope por servicio × puntos por unidad debe ser ≥ el desgaste del hueco más largo entre dos franjas que cubren la necesidad. Con los valores propuestos se cumple (agua 40 ≤ 48; comida 22 ≤ 32). [systems-designer]
- [RECOMENDADO] F4 · cuándo se lee `Tmin_hogar`: clima cambia la foto en la fase 5 y la fase 3 de necesidades no la ve. Proponer que se lea en la fase 2 del primer paso del día, que se guarde por colono y que vaya en el guardado. [ai-programmer]
- [RECOMENDADO] Regla 13 · aporte del agua al campamento: el campamento es un punto, y hay que decir en qué celda cae el aporte. El saldo es del sistema, no del colono, así que la muerte no rompe la conservación: conviene decirlo. [ai-programmer]
- [RECOMENDADO] Regla 16 · plazas asignadas a medianoche: una plaza nueva o perdida no cambia el destino del colono hasta la siguiente franja que no sea `dormir`. El efecto sobre el descanso y el calor se evalúa por la plaza. [ai-programmer]
- [RECOMENDADO] Regla 12 · el desempate es por identificador de la fuente: falta definir el identificador de una celda de orilla y cuántos colonos caben en ella. [ai-programmer]
- [RECOMENDADO] F4, calibración: el cálculo usa 3 °C fijos durante 15 días. El año real suma unos 111 °C·día por colono (unos 28 días con frío y la anomalía), que dan unos 3,2 m³ con plaza y 4,8 al raso. Un campamento en hondonada y erial puede doblar o triplicar la cifra. La pregunta 9 (5 m³) no se reabre: la medirá el soak (pregunta 16). [systems-designer, economy-designer]
- [RECOMENDADO] Pendiente de arquitectura: decir que las decisiones se toman en eventos (cambio de franja, cruce de umbral, llegada, rechazo), con el mismo resultado que evaluando paso a paso, y que el ADR de transporte use campos de coste por recurso. [ai-programmer; el creative-director lo deja para el ADR]
- [RECOMENDADO] `pruebas.md`: faltan criterios para las reglas 5, 9, 11 (el colono dormido no se levanta), 13 (fuente Inundada), 17, 18, 21, 23, 25 y 26, y para los casos 2, 12, 13, 15, 17, 18 y 19. CA-31 mide un consumo medio de 1,5 ± 0,05 kg que no se alcanza con el primer día parcial: medirlo en régimen estable. CA-37, CA-39, CA-40, CA-47 y CA-48 necesitan concretarse (ver el informe de qa-tester). [qa-tester]

### Corregido en esta revisión (erratas de una sola lectura)
- Especificación:
  - En la regla 15, la cita de clima pasa de «reglas 10 y 16» a «reglas 10 y 11».
  - En la tabla de Interacción, `leña` pasa a `lena`.
  - El caso 11 dice «la mínima del día baja a −10 °C (frío 20)».
  - La calibración de F4 habla de «la mínima del centro del invierno» y ya no de «la media».
  - El ejemplo de F5 usa una quema posible.
  - El caso 10 da los tiempos exactos.
  - Frases que daban por pendiente lo que main ya tiene: regla 24, requisitos 9 a 12, la tabla de dependencias (recursos, almacenamiento, avisos), la nota del mapa y las preguntas 1, 4, 9 y 11.
- `pruebas.md`:
  - La convención dice que el día de juego cambia a las 00:00.
  - CA-04 y CA-05: edad fija en el arnés y frontera en un solo paso. CA-05 usa `Tmin_hogar` 3 °C con plaza.
  - CA-08: 0,0007 m³. CA-09: con plaza. CA-11: quema posible. CA-16: 70, según F1.
  - CA-24: 13 colonos. CA-31 y CA-32: el signo de la variación de niveles.
  - CA-33: la ceniza de la leña realmente quemada. CA-36: un trago de 1,5 l.
  - CA-44 y CA-45: los tiempos en pasos.

### Desacuerdos entre especialistas
- **Viaje que cruza el fin de una franja.** El ai-programmer propone abortar los viajes que no son urgentes. El creative-director propone terminar el servicio empezado, como en el caso 13. Se decide en D11.
- **Repetir el servicio dentro de una franja.** El ai-programmer propone un servicio por franja y validar que basta. El creative-director propone repetirlo mientras el nivel siga en el umbral de servicio o por debajo y la franja siga abierta. Se decide en D11.
- **`factor_descanso_al_raso` 0,5 (systems-designer).** No se reabre: el usuario decidió 0,6 en la pregunta 2.
- **«La ceniza no se ve crecer» (economy-designer).** Se descarta: el usuario decidió que cualquier cantidad mayor que 0 forma un montón visible y que los escalones solo gradúan el tamaño.
- **Coste a 50x.** El ai-programmer lo considera un bloqueo. El creative-director lo deja para el ADR, con que la especificación diga en qué momentos se decide.

### Consecuencias de decisiones ya tomadas (no se reabren; para que el usuario las conozca)
- Al raso, desde el séptimo anochecer hay carencia de descanso cada tarde (después de las 17:00, así que el rendimiento no cambia). Eso significa un aviso crítico con pausa cada día hasta que haya casas. La salida, si molesta, sería que el aviso crítico fuera solo para las necesidades letales.
- A 3 °C con plaza, el frío mata casi tan deprisa como la sed: unas 96 h frente a 97 h. Lo revisará el soak (pregunta 16).

### Fuera de este sistema (para la principal)
- No hay ninguna fuente de comida especificada en el MVP, así que la colonia muere hacia el día 40. Hace falta un requisito a `agricultura/cultivos` o a `produccion/recoleccion`: unos 18 kg al día para 12 colonos y la primera cosecha antes del día 38.
- Trocear madera en leña debería tener coste de trabajo y un rendimiento menor que 1 (`produccion/procesos-y-subproductos`); si es gratis, la leña casi no pesa.
- El consumo va por día de juego y la vegetación crece por año natural: un mod que cambie `dias_por_estacion` cambia la leña anual. Hay que contrastarlo con vegetación en el soak.
- Que el soto sea sostenible exige entre 70 y 190 chopos en rotación para 12 colonos: el soak debe comprobar que el valle lo tiene.

### Decisiones pendientes para el usuario
- **D1. Agua escasa en una celda.**
  - (a) Adoptar la regla de hidrología: cada colono recibe la misma fracción de lo que pidió y su nivel sube en proporción. **Recomendada:** respeta un documento aprobado y no depende del orden.
  - (b) Pedir a hidrología una excepción para los colonos, lo que obliga a una propagación.
- **D2. Comida o leña escasas.**
  - (a) Servicio parcial: se entrega lo que queda, con prioridad para el nivel más bajo y el identificador como desempate; el colono rechazado espera a que cambien las existencias o la franja. **Recomendada.**
  - (b) Dejarlo como está, todo o nada con el menor identificador: los identificadores altos mueren primero.
  - (c) Rotar la prioridad por día.
- **D3. Leña al empezar.**
  - (a) `partida/inicio-y-fin` da en el campamento una pila pequeña de leña ya en existencias (unos 1 m³, que ajusta el soak), igual que la comida inicial. **Recomendada:** no reabre la pregunta 13, solo dice en qué forma llega.
  - (b) Solo árboles en pie, con riesgo de muertes los primeros días.
  - (c) Bajar `temp_confort_c`.
- **D4. Calor de noche.**
  - (a) Fuego de la noche: en la velada el colono quema también lo que perdería durmiendo, y mientras duerme en su hogar el calor no baja. Se ve un resplandor en la casa o en el campamento. **Recomendada.**
  - (b) Menos desgaste mientras duerme con plaza.
  - (c) Aceptar la carencia y la pausa de madrugada.
- **D5. Descanso y urgencia.**
  - (a) La urgencia de la regla 11 no se aplica al descanso. Con el descanso agotado fuera de la franja de dormir, el colono vuelve a su hogar y duerme hasta superar `umbral_carencia`. **Recomendada.**
  - (b) La urgencia incluye el descanso.
- **D6. Qué cubre el calor.**
  - (a) La etiqueta `combustible`, con puntos por unidad de cada recurso; en el MVP solo la leña. **Recomendada por el creative-director:** coherente con `alimento`.
  - (b) El ID `lena` fijo, como recomienda el economy-designer para el MVP.
- **D7. Frontera letal.**
  - (a) «Más de» `horas_agotado_letal`, como dice la regla 19, con los criterios contados en pasos. **Recomendada.**
  - (b) «Al llegar a», y se cambia la regla.
- **D8. Mínimo de sueño (caso 14).**
  - (a) Solo la desigualdad del descanso (con los valores propuestos, 5,82 h), quitando «menos de 8 h» del caso 14. **Recomendada.**
  - (b) Añadir un parámetro `horas_dormir_min` = 8 con su validación.
- **D9. `m3_max_quema`.**
  - (a) Bajarlo a 0,01 m³ (60 puntos), que obliga a más quemas con frío fuerte. **Recomendada.**
  - (b) Quitar el tope del calor.
- **D10. Condición de `sin_existencias`.**
  - (a) «Sin fuente alcanzable», como en la tabla de avisos (aprobada): cubre también las existencias que nadie puede alcanzar. **Recomendada.**
  - (b) «Sin existencias libres», como en la regla 24, lo que obliga a cambiar avisos.
- **D11. Reglas del horario.** Recomendación del creative-director:
  - (1) Un servicio empezado se termina, y el tiempo que pisa la franja de trabajo no cuenta como trabajado.
  - (2) Varias necesidades se atienden en orden de nivel más bajo, encadenadas sin volver a casa.
  - (3) El servicio se repite mientras el nivel siga en `umbral_servicio` o por debajo y la franja siga abierta.
  - (4) En una franja `libre` que cubre algo, el colono sale a servirse y vuelve a su hogar.
  - (5) Una tabla de destino por actividad: dormir, el hogar; servicio, la fuente; trabajo, el puesto; libre, el hogar.
  - (6) El servicio dura `duracion_servicio_h` desde la llegada, y el comando de consumo se emite al llegar.

  Alternativa del ai-programmer para (1) y (3): abortar los viajes no urgentes al cambiar de franja y un solo servicio por necesidad y franja.

### Huellas (git hash-object; especificación y pruebas, tras las erratas de esta revisión)
- docs/10-sistemas/colonos/necesidades/especificacion.md: e4fecf937d7096e23bc0193ae81c7795ad8385b7
- docs/10-sistemas/colonos/necesidades/pruebas.md: b3a77d0fc329ac4314c5e6fd2f9eac2c487db047
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- .claude/skills/design-review/SKILL.md: 39db36cb7a28ef2f2ba97db7f7cdae5c9bfd93ca
- docs/10-sistemas/partida/tiempo/especificacion.md: d15888237932bea0693d35711d90470507e92349
- docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md: 420c66af44af834ca79610ad6714f8e05139e424
- docs/10-sistemas/mundo/clima/especificacion.md: 6c11f3e1ce8bc19d220ac60c6e4bbe70df57c50f
- docs/10-sistemas/agua/hidrologia/especificacion.md: 167b52d9926c8a57546b722ed32c95345713b96e
- docs/10-sistemas/logistica/almacenamiento/especificacion.md: 51d63339229639612b8ddb4dfc0a759dae1d1dfa
- docs/10-sistemas/interfaz/avisos/especificacion.md: 82e73474de3d315e0d75a896325df62d4efd8601
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: d9ba39f0f0acfac6bbbbb31f67fe8f4e583ae632
- docs/10-sistemas/mundo/suelo/especificacion.md: 4d839fa3a2c94d9dad580a63fd807ea227fb2976
- docs/10-sistemas/ecologia/vegetacion/especificacion.md: 53c55abbdca2b7a41b10d93f4975a2c05e2928e3
