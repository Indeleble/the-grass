# Revisiones — Riego

## Cambio admin (2026-12-03): fase de las extracciones y decisiones confirmadas
Decisiones del usuario; ADR-0020 D1, D2 y D7. Modo admin; `estado` sin cambios.
- Regla 5 y «Pendiente de arquitectura»: las extracciones desde una celda de acequia son entradas corrientes de la lista de D7, cerrada en `agua.entradas` (2a). Dejan de estar pendientes.
- Regla 2 y «Pendiente de arquitectura»: quitado «pendiente de ADR-0020» sobre la cadena de un arco y el largo `T/n` (D2).
- Regla 6: confirmado que el colono que llega antes de conocerse lo servido espera para verter; pregunta cerrada.
- La otra decisión confirmada (si el colono muere antes de la respuesta, el agua servida va a la celda de su hogar) es del agua de beber, de `colonos/necesidades`; riego no la cita y el caso 8 (cántaro: celda más cercana) no cambia.

## Cambio admin (2026-12-03): saldo diferido de extracciones
ADR-0020 D7 (hidrología, regla 12 y CA-15h). Modo admin; `estado` sin cambios.
- Regla 6 y caso 8: el aporte de un cántaro se emite solo cuando se conoce lo servido a su extracción, nunca en el mismo paso.
- Pruebas: CA-34 nuevo. «Pendiente de arquitectura»: el saldo y las peticiones sin respuesta quedan resueltos por D7.
- Pregunta abierta nueva (recomendada aplicada): el colono espera junto a la celda si llega antes que la respuesta.

## Cambio admin (2026-12-03): restos de acequias libres
Trazado libre de acequias (decisiones del usuario, 2026-12-03). Modo admin; `estado` sin cambios.
- Regla 2: la acequia ocupa las celdas de su escalera de caras (la baja de cada cara, N1) y la humedad lateral nace de ellas; precisada la frase de la «celda alta». Caso límite 14.
- Regla 9: la banda de la herramienta sigue la curva y es una distancia de referencia.
- Pruebas: CA-24 precisado; CA-32 y CA-33 nuevos. La cadena de un arco y el largo por cara (T/n): pendiente de ADR-0020.
- Pregunta abierta nueva (recomendada aplicada): si una celda de la cadena que no es la baja de ninguna cara debe quedar ocupada.

## Cambio admin (2026-12-01): propagación de ADR-0013
P-8: regla 4 (riego decide con la vista de humedad: foto de H más aportes desde la foto) y regla 6 (el aporte se aplica en el paso siguiente). Prueba nueva CA-31. `estado` sin cambios.

## Aprobación (2026-11-30)
El usuario aprueba la especificación y sus pruebas.

## Revisión — 2026-11-30 — Verdict: APPROVED (con correcciones aplicadas en borrador)

Modo: lean (primera revisión; sin especialistas por ahorro de tokens) · Tamaño: M · Especialistas: ninguno · Revisión independiente: sí · Bloqueos: 0 · Recomendaciones: 4 · Veredicto anterior resuelto: primera

Resumen: sistema pequeño y bien acotado (no es un objeto; una tarea de colono sobre la física de hidrología). Las cifras de F1 y F2 se comprueban a mano y el agua se conserva (extracción y aporte del mismo sistema). Se corrigió una contradicción en la regla 5 y se aclararon unidades y tipografía.

Completitud: 11/11 obligatorias. Dependencias: todas existen (`agua/obras-hidraulicas` aún en borrador; `colonos/movimiento` citada como dato externo con factor propio).

Decisiones del usuario (2026-11-30): aceptó todas las recomendadas (riego 12–16, que cubren las 7 preguntas de la lista; en el texto se citan con la numeración de la propia especificación); «Preguntas abiertas» vaciada.

Hallazgos:
- [CORREGIDO] Regla 5: decía «en este orden» (pozo, luego lámina) y a la vez «la más cercana»; CA-09 comprueba la más cercana. Ahora: la más cercana, sin preferencia de tipo; empate: pozo y luego orden de celdas; un pozo Seco no es fuente (CA-27, CA-28).
- [CORREGIDO] Regla 2: «una celda con acequia está ocupada» se concreta con N1 de obras (la celda baja de la cara); la alta se puede sembrar.
- [CORREGIDO] F2: `volumen_dia_nat` usa ⌊viajes⌋ (235,6 → 235; 235 × 0,015 = 3,5 m³ verificado; 0,07 ha a 5 mm y 0,088 ha a 4 mm verificados). Frontera horas = 0 (CA-26).
- [CORREGIDO] F1: último viaje parcial (144 L = 9 viajes de 15 L + 9 L; la fórmula daba 10 viajes) y H, H_obj en % de W_max (CA-29).
- [CORREGIDO] `volumen_canataro_m3` → `volumen_cantaro_m3`.
- [CORREGIDO] CA-23 era subjetivo («crecen más rápido»); ahora mide: ≤ 42 m³/día natural, ≤ 12 % de 365 m³ de demanda.
- [RECOMENDADO] Con k ≈ 6,09 un colono mueve ≈ 21 m³ por día de juego: el pozo (tope `extraccion_max_pozo_m3_dia` × k = 122 m³) soporta ≈ 5 colonos regando de él en la misma jornada; al regar un campo grande, el acuífero del tramo se vacía por el reparto de F3 de obras. Es física, no regla; el soak debe calibrar `extraccion_max_pozo_m3_dia`, `volumen_cantaro_m3` y el número de pozos.
- [RECOMENDADO] Separación útil entre acequias de campo ≈ alcance lateral (2 m = una celda): con N1 una acequia cada tres celdas deja 2/3 sembrable; comprobar en el prototipo S-7 que el alcance lateral de hidrología (F7) da ese reparto.
- [RECOMENDADO] `factor_velocidad_con_carga` multiplica la velocidad de `colonos/movimiento`; si cambia el modelo de carga, pasa a ser dato de movimiento (decisión ya tomada: de riego).
- [RECOMENDADO] Guardado del agua llevada: el saldo del sistema riego se conserva entre pasos (ya en Pendiente de arquitectura); añadir su serialización a la historia.

Cruces: hidrología regla 12 (extracción/aporte, W11), regla 17 y F7 coherentes; `agricultura/cultivos` decisión 20 (solo lee H) coherente; tiempo regla 4 coherente (actividad × k, tasa lenta en la planta). Conservación: cada cántaro devuelve lo que retiró (casos 8, 12; CA-14, CA-16, CA-22).

### Propuestas a documentos aprobados (para aplicar en admin)
1. `docs/10-sistemas/agricultura/cultivos/especificacion.md`, decisión 20 («el MVP de cultivos es de secano y el riego se aplazó»): añadir al final «El riego está especificado en `agua/riego` (borrador, 2026-11-30); cultivos solo lee `H`, sin cambios.» (referencia cruzada, sin cambio de reglas).
2. `docs/10-sistemas/agua/hidrologia/especificacion.md`, Interacción/Dependencias: sustituir «`agua/riego`, `colonos/necesidades` (futuras)» o equivalente por el enlace a `agua/riego/especificacion.md` y a `agua/obras-hidraulicas/especificacion.md`; mantener W11 sin cambios. Añadir a las dependientes de la regla 12: «las extracciones a lámina desde una celda de acequia se atienden en la fase 2 del paso» (Pendiente de arquitectura de riego).
3. `docs/10-sistemas/colonos/trabajo/especificacion.md`: en la lista de tareas genéricas de la zona de cultivo, añadir «regar a mano (`agua/riego`, reglas 3 a 6)», con prioridad la de la zona (regla 5) y posibilidad de desactivarla por zona (`riego_a_mano_por_defecto`).
4. `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md`: sin cambio de capa (riego no añade); solo anotar que la herramienta de trazado de acequias de campo muestra `alcance_humedad_lateral_m` (regla 9 de riego).

Huellas (git hash-object):
- docs/10-sistemas/agua/riego/especificacion.md: 7a22015b8fabe0ecc6a6f85666dfe24a0dc95cdb
- docs/10-sistemas/agua/riego/pruebas.md: fa2730eb1d3fcef5538ff1dfbfa311cb405eba21
- docs/10-sistemas/agua/obras-hidraulicas/especificacion.md: 0d683c4a6857ad1d15f3657442452f7e3eb859d0
- docs/10-sistemas/agua/hidrologia/especificacion.md: 90e32d718c886c2fb5a8dd54ba2f91f9429909d1
- .claude/skills/design-review/SKILL.md: 2309d98c9c53d4c085aa81026d1efbbf3315c78b

## Cambio admin (2026-11-30): revisión cruzada
- **C-B2 (decisión del usuario, (a)):** riego cita `colonos/transporte` (F de velocidad) en lugar de `colonos/movimiento`; el factor del cántaro se pasa como `f_intencion` solo con el cántaro lleno; Dependencias y Parámetros ajustados; `agua/obras-hidraulicas` pasa a «aprobada» en la tabla.
- pruebas.md: CA-30.
