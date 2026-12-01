---
titulo: Revisiones — Minería
sistema: produccion/mineria
estado: borrador
fecha: 2026-11-28
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Minería

## Cambio admin (2026-12-01): propagación de ADR-0008 y ADR-0010
Regla 5 (qué sale de un tajo): «estrato superior» aclarado como desde arriba, primero la pila de rellenos y después el material original (ADR-0008 D3, opción A; coherente con terraformación, regla 6). Nuevo criterio CA-66. `estado` sin cambios.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
F1: las horas por tajo siguen de referencia; el colono rinde k = `factor_calendario` por hora en sitio (el tajo de arcilla dura 4,9 min de mundo). F3: `cap_dia` × k (4 plazas: arcilla 97,4 m³/día de juego, roca de afloramiento 16,2; 9 genéricos: 219 y 36,5). F4 (frente de 200 m³: 2,05 días de juego). Pruebas CA-25 y CA-26 recalculadas; CA-19 a CA-21 y CA-27 no cambian (horas de referencia). `estado` sin cambios.

## Aprobación (2026-11-29)
Aprobada por el usuario tras la segunda revisión (APPROVED).

## Revisión — 2026-11-29 — Verdict: APPROVED
Modo: lean (sesión en paralelo `rev2-mineria`, sin especialistas ni usuario delante) · Tamaño: L · Veredicto anterior resuelto: sí (NEEDS REVISION del 2026-11-28)
Bloqueos: 0 · Menores: 2 de redacción arreglados + los pendientes de la primera revisión

Comprobado: (1) los tres bloqueos de decisión (M28, M29, M30) están aplicados en reglas 1, 4, 7, 9, 10 y 11, F2 (ilustrativa), Casos límite y Preguntas (cerradas, ninguna abierta); (2) la consulta de solo lectura de `extraer_celda` existe en terraformación, regla 8 (sin ampliar huella; si al aplicarse ya no se acepta, se rechaza), y es lo que minería usa; (3) la marca de pila como local del campamento existe en zonas, regla 16, y en almacenamiento, regla 4; (4) el montón nace en el borde, así que ni el agua ni la regla 10 lo atascan; (5) las decisiones de `2026-11-29-revisiones-y-prototipos.md` (M28–M30) coinciden con la especificación; (6) pruebas.md cubre M28, M29 y M30 (CA y CI). Sin contradicciones nuevas.

Arreglado en esta sesión:
- [MENOR, arreglado] Regla 1 (campamento), regla 4 y Propuestas decían «propuesta» o «delimitar» para lo que ya está aplicado: ahora citan terraformación regla 8, zonas regla 16 y almacenamiento regla 4, y hablan de «marcar» una pila.
- [MENOR, arreglado] Cabecera de marcas y Preguntas abiertas decían que 28–30 seguían abiertas: están cerradas.

Pendiente, no bloquea (de la primera revisión): el tipo `pila_de_material` sigue siendo propuesta a almacenamiento (la marca de campamento ya está, el tipo no); requisito de transporte por `carga_max_kg`; CA-01 por partir y casos límite sin criterio (menores de pruebas).

### Decisiones pendientes para el usuario
1. **Aprobar la especificación y pruebas** (`estado: aprobado`; solo el usuario) o pedir otra ronda. Recomendada: aprobar. Al aprobar, la principal debe propagar a almacenamiento el tipo `pila_de_material` y a atributos la categoría Minería, y añadir la fila en el mapa de sistemas.

## Revisión — 2026-11-28 — Verdict: NEEDS REVISION
Modo: full ligera (sesión en paralelo `rev-mineria`, sin el usuario delante) · Tamaño: L · Especialistas: world-builder, qa-tester
Bloqueos: 3 que piden decisión (preguntas 28, 29 y 30) + 9 de una sola lectura, ya arreglados · Recomendaciones: 3 · Veredicto anterior resuelto: primera

Resumen: la especificación está completa (todas las secciones obligatorias), coherente con el modelo de zonas decidido y con la frontera `extraer_celda`, y su aritmética base (F1, F3, F4, F5, F6) cuadra. Bloquean tres cosas que no se arreglan sin decidir: el talud que calcula minería no es el que valida terraformación y puede atascar el frente; el montón nace dentro del hueco y, bajo agua, para la zona urbana entera; y el campamento no tiene dónde guardar piedra ni tierra. Los errores de una sola lectura (citas, cifras de los criterios, formato de tablas, física del agua mal descrita) se han arreglado en esta sesión. No se reabrió ninguna decisión del usuario.

Hallazgos:
- [BLOQUEO] Regla 4 y F2 [world-builder]: el talud de minería (ángulo de la propia celda, 4 vecinas, roca sin límite) no coincide con el de terraformación (ángulo del estrato expuesto de la vecina, cualquier dirección, apoyo de paredes de roca: sus reglas 8 y 9, F4). Una celda rechazada por terraformación sigue elegible y, por ser la de mayor cota, se vuelve a elegir: el frente se atasca. → Pregunta 28.
- [BLOQUEO] Regla 9 y regla 10 [world-builder]: el montón nace en la celda del frente, dentro del hueco; si se inunda no se recoge y, al contar como hueco ocupado, para la zona urbana entera (sin bombeo en el MVP, quizá para siempre). El siguiente tajo de la celda tiene que apartar el montón sin regla de quién ni cuánto cuesta. → Pregunta 29.
- [BLOQUEO] Regla 11, CA-58, CI-08 [revisión]: el almacenamiento local del campamento es la pila inicial de comida y leña (zonas, regla 16), que no admite piedra ni tierra; la zona de extracción asignada al campamento queda siempre «sin hueco». Cadena sin salida. → Pregunta 30.
- [BLOQUEO, arreglado] pruebas, CA-13 [qa-tester]: con la vecina 0,5 m más alta solo cabían 0,077 m; reescrito con las vecinas a la misma cota.
- [BLOQUEO, arreglado] pruebas, CA-25 y CA-26 [qa-tester]: «9 plazas» imposible en 200 m² (`cap_tamano` = 8) y con un edificio de 16 m²; pasan a 8 plazas: 6,25 días y 53,3 m³.
- [BLOQUEO, arreglado] pruebas, CA-25 y F4 [qa-tester]: el talud del borde dejaba ~23,7 m³ sin sacar; el escenario B pasa a un resalte (fuera de la zona, a la cota del limo) y F4 lo aclara.
- [BLOQUEO, arreglado] pruebas, CA-27 [qa-tester]: una celda sola no baja 10 m (talud); reescrito como celda declarada a 10 m con vecinas a su cota; roca con p = 1: 6,6 h.
- [BLOQUEO, arreglado] pruebas, CA-42 [qa-tester]: asignaba la zona urbana de minería al campamento como «otro dominio»; reescrito con dos zonas de extracción.
- [BLOQUEO, arreglado] pruebas, CA-12 [qa-tester]: histéresis sin umbral; añadido `histeresis_bajo_agua_m` = 0,02 y la secuencia con entrada en 0,04 y salida en 0,02.
- [BLOQUEO, arreglado] pruebas, CI-01 [qa-tester]: ≥ 80 m³ en 30 días era la cota de F3 sin viaje; ahora a 100 m, entre 75 y 80 m³, con transportistas suficientes.
- [BLOQUEO, arreglado] pruebas, formato [qa-tester]: CA-58 (columna de menos), CA-62 (de más) y línea en blanco que partía la tabla de integración.
- [BLOQUEO, arreglado] Regla 6 y Estados [world-builder]: «la reserva se libera si deja de ser elegible» contradecía «bajo agua espera y no se pierde»; ahora el agua deja la tarea En espera con reserva y horas; la memoria de la histéresis es de terraformación; `histeresis_bajo_agua_m` añadido a los compartidos.
- [RECOMENDADO, arreglado] Reglas 12 y 13, Fantasía, casos límite [world-builder]: la charca inicial está casi siempre bajo agua (acuífero) y no se vacía quitando arcilla; el ejemplo pasa a un meandro abandonado. El «límite del agua» de la grava sin tope no existe en el MVP (terraformación, regla 17): limita el talud. La zanja solo desagua si hay terreno más bajo.
- [RECOMENDADO, arreglado] Citas [world-builder, revisión]: suelo es la regla 6 de terraformación (no la 15 ni la 3); «el agua sigue el relieve» es la regla 15 de hidrología; afloramiento de inicio, regla 3 de generación; «el camino no se parte» es la pregunta 13 (terraformación lo permite sin «respetar caminos»); estado *Sin zona asignada* con el nombre de zonas; F1 parte el tajo que cruza `ref`; F2 de ejemplo con arena (el limo aguanta 25° y no es de minería); F3 usa la jornada del edificio (trabajo, regla 35).
- [RECOMENDADO, arreglado] pruebas [qa-tester]: CA-07 (frase rota), CA-16 (bancos medibles), CA-17 (ocio, demanda antes y después de reservar, zona de 100 m²), CA-37 (unidades del hueco), CA-39 (sin depender del método del agua; la infiltración pasa a CI-03), CI-03 medible, CI-04 y CI-09 («no deriva» → ≤ 10 % entre los días 11-20 y 111-120), CA-55 (aforo 8), cobertura (CA-55, CA-58, CA-59, CA-62; regla 15 hasta CA-44).
- [RECOMENDADO, pendiente] Transporte [revisión]: con `carga_max_kg` = 20, cada tajo de roca son 33 viajes y 4 mineros de arcilla generan ~1280 viajes al día; el ritmo real de la cantera lo pondrá el transporte (y la regla 10 lo frenará). No bloquea minería: es un requisito fuerte para `logistica/transporte` (carretillas, carros) y para el balance del soak.
- [MENOR, pendiente] pruebas: CA-01 junta 11 casos (partirlo y añadir las fronteras `volumen_apilado` = 1,0 y `profundidad_tajo_m` = 0,1); casos límite sin criterio (pila Con agua o En retirada con montones en camino, hueco rellenado por terraformación, madera de plantas a la pila de recolección, anegado que conserva horas en CA-41). La validación `profundidad_tajo_m` ≤ `espesor_capa_m` se mantiene (protege arcilla y arena). La pregunta 26 cita «arcilla sobre roca», que no aparece en ninguna columna de generación (los casos reales son grava sobre roca y limo sobre grava); CA-57 lo declara con el doble y vale como prueba.

### Decisiones pendientes para el usuario
1. **Pregunta 28. ¿Quién dice si el talud deja bajar una celda?** (a, recomendada) Una consulta de solo lectura a terraformación («¿aceptaría `extraer_celda` aquí y cuánto?»), y `extraer_celda` nunca amplía la huella con taludes; F2 queda como ilustración. (b) Corregir F2 para que copie la regla de terraformación. (c) (a) o (b) y, además, la celda rechazada queda no elegible hasta que cambie su vecindad.
2. **Pregunta 29. ¿Dónde nace el montón de un tajo?** (a, recomendada) En la celda libre más cercana fuera de las celdas elegibles de la zona (el borde). (b) En la celda, pero bajo agua deja de contar como hueco ocupado. (c) Las dos.
3. **Pregunta 30. ¿Dónde guarda el campamento lo que extrae?** (a, recomendada) El jugador puede delimitar una `pila_de_material` como local del campamento (propuesta a zonas, regla 16, y a almacenamiento). (b) Va a cualquier almacenamiento con hueco (excepción a la regla 9). (c) El campamento no extrae: se quita de la regla 11, CA-58 y CI-08.

Huellas (git hash-object, tras los arreglos de esta sesión):
- docs/10-sistemas/produccion/mineria/especificacion.md: 2feb1dc962bf2ab3b7b49b40bde65754213a7264
- docs/10-sistemas/produccion/mineria/pruebas.md: 4349750c9ab89004e47187eeafb820ea2172ff50
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 5e92c0f9ac3a145ed272a303ee888bbb74cf5309
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: d9ba39f0f0acfac6bbbbb31f67fe8f4e583ae632
- docs/10-sistemas/agua/hidrologia/especificacion.md: 167b52d9926c8a57546b722ed32c95345713b96e
- docs/10-sistemas/produccion/zonas/especificacion.md: a2c3651f7872f74ca5f416f969569bc353374b06
- docs/10-sistemas/logistica/almacenamiento/especificacion.md: 53bfa28dec6b57999576961d5374e7ebeeab5160
- docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md: d3d0deab3c920afa27c12c9b54aa4f491e684477
- docs/10-sistemas/colonos/trabajo/especificacion.md: 4851b89f76bbe4fdc93719e57910f215a68fe864
- docs/10-sistemas/construccion/edificios/especificacion.md: 0f5b226b80904c69396908f9b7828b225a7c1a96
- docs/10-sistemas/produccion/recoleccion/especificacion.md: 1428c690e2733b8b249a3b37fd58178d17abc577
- docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md: 8a2d2857482d4bc4633567cff7c3b807811e9595
- docs/00-vision/pilares.md: 63d7fb265adb3a3a60249ef0ec4602b4b7f34861
- docs/00-vision/descripcion-del-juego.md: 8f4f9faeebf6072be14a9f89ae3b1ea5ba06faad
- .claude/skills/design-review/SKILL.md: 39db36cb7a28ef2f2ba97db7f7cdae5c9bfd93ca

## Cambio admin (2026-11-30): revisión cruzada
- **C-B1 (decisión del usuario, opción (b)):** el propio genérico lleva sus montones a la pila de su zona urbana. Cambian Visión general (pasos 3 y 4), regla 8 (viaje y acarreo cuentan como horas del puesto), regla 9, casos límite (acarreo retrasado; plantas con madera), Interacción, Requisitos a otros sistemas y Dependencias. El rastro [RECOMENDADO, pendiente] de transporte (33 viajes) queda resuelto.
- **C-A2:** minería lee F1/F2 de `logistica/transporte` (sin `carga_max_kg` propio); CA-33 recalculado: Fuerza 50 → 25 kg × k = 152,2 kg por viaje → 5 viajes (antes 33). CA-55 aclarado.
- **C-A7:** paso 3 alineado con la regla 9 (el montón nace en la celda libre más cercana fuera de las elegibles).
- Estados «sin especificación» de transporte corregidos a «aprobadas».
