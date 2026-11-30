---
titulo: Revisiones — Recolección
sistema: produccion/recoleccion
estado: borrador
fecha: 2026-11-28
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Recolección

## Cambio admin (2026-11-30): propagación de cultivos/transporte
Fuente: `agricultura/cultivos` (propuesta 3, pregunta 13; aprobada). `estado: aprobado` se mantiene. Frontera de la plantación (nopal plantado en zona `cultivo`, con F1 y F2 de recolección) añadida en la regla de arranque del campamento; botón del campamento (R27) con la tercera opción `cultivo`; filas de dependencia de agricultura/cultivos puestas al día. Sin cambio de fórmulas.

## Cambio admin (2026-11-30): casos de prueba de la propagación de cultivos/transporte
`pruebas.md`: añadidos CA-65 y CA-66 (frontera de la plantación: el nopal plantado en zona `cultivo` lo cosecha cultivos con F1 y F2 de recolección; parada por hueco; sin solapes) y CA-67 (botón del campamento con la opción `cultivo`, R27); CA-61 actualizado a las tres opciones y cobertura al día. Sin cambio de la especificación ni de `estado`.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Fuente: `partida/tiempo/propuesta-tiempo-observable.md`. `estado: aprobado` se mantiene. Nota de escala en la regla 12; F2 (horas naturales, carga y horas × k; tala = 9,9 min de reloj), F3 (capacidad × k), F4 (comida 3.287 kg, `H_puente` 5.040 kg, `N_min` 841, **nopalera de arranque 974** = 160 × k, mismo colchón del 16 % y hambre desde el día 191), F4b (plazos en días sin cambio), F5 (leña × k: 17,8–63,3 m³; 59–287 talas; leña en pie ~42,6 m³, 213 chopos; pila inicial 6,09 m³; límites de pila 24,4 y 36,5 m³), requisito a cultivos (109,6 kg/día) y nota de escala con CI-08 a CI-10 en pruebas. `[PREGUNTA: aplicada la recomendada — más nopales de arranque, no un k menor]`. Efectos en otras rutas (generación del mapa, inicio y fin: tratados en esta misma sesión; vegetación: 213 chopos de arranque, a revisar `plantas_arranque_max`).

## Aprobación (2026-11-29)
Aprobada por el usuario tras la segunda revisión (APPROVED). Pendiente en otros documentos: los límites de la pila del campamento en `partida/inicio-y-fin` (sin especificación; anotados en el mapa de sistemas).

## Revisión 2 — 2026-11-29 — Verdict: APPROVED
Modo: lean (sesión en paralelo `rev2-recoleccion`, sin especialistas ni usuario) · Veredicto anterior resuelto: sí (NEEDS REVISION de 2026-11-28)
Bloqueos: 0 · Menores: 2 (corregidos)

Comprobado por secciones contra `production/informes/decisiones/2026-11-29-revisiones-y-prototipos.md` (R21–R27: las recomendadas):
- **R21 (leña del año 1):** F5 rehecha con todos los días de frío; coincide con la calibración de `colonos/necesidades` (regla 12: 2,93 / 4,39 y 4,73 / 7,10 m³) y con `lena_arranque_min_m3` = 7 en generación (V21, 40 × 0,2 = 8 ≥ 7; V16 sigue cumplida con 14 m³).
- **R22:** exclusión por etiqueta `difunto` en la regla 4, con CA-62.
- **R23:** desmantelar (la asignación desaparece, coherente con zonas, regla 15) y anegar (*Sin aforo*, se conserva) separados en los casos límite.
- **R24:** límites del campamento 4,0 y 6,0 m³ en F5 y regla 9; propuesta a inicio y fin aún no aplicada.
- **R25–R27:** reflejadas en reglas 3, 6, 9, CA-61 y CA-63 de `pruebas.md`.

Menores corregidos: la regla 13 decía «hoy 5 m³» de leña de arranque (ahora 7); «Propagaciones» no distinguía lo ya aplicado de lo pendiente.

Pendiente (no bloquea): propuestas a `partida/inicio-y-fin` (límites de pila, R24) y a `interfaz/avisos` (tercer motivo, R27); los restos de «área» y las citas M*/FM* de la primera revisión siguen como recomendaciones menores.

**Propuesta: pasar la especificación a `aprobado`** (decisión del usuario).

## Revisión — 2026-11-28 — Verdict: NEEDS REVISION
Modo: full ligera (sesión en paralelo `rev-recoleccion`, sin el usuario delante) · Tamaño: L · Especialistas: economy-designer, systems-designer (sin creative-director: la síntesis la hace la revisión)
Bloqueos: 4 · Recomendaciones: 8 · Veredicto anterior resuelto: primera

Resumen: la aritmética de la comida es correcta: el puente de 828 kg, N_min 138, la nopalera de 160, los días de hambre 123 y 191 y la tabla de plazos de F4b con el campamento de 12 (reparto 6/6, caseta de 4, `ef` 0,5) están recalculados y cuadran. No hay cadenas sin salida: el residuo y la fruta caída vuelven al suelo.

Bloquean cuatro cosas:
- la leña, porque el frío consume desde el día 1 y no solo en invierno;
- los árboles de difuntos, que la regla 4 no excluye;
- el desmantelamiento, que contradice la regla 15 de zonas (aprobada);
- la falta de un límite por defecto de leña y madera, que deja el soto de arranque a merced de tres días de tala.

Los errores de una sola lectura están corregidos en esta misma revisión.

### Hallazgos
- [BLOQUEO] Regla 13, F5, CI-06 y tabla 3 de `pruebas.md` `[economy-designer]`:
  - Necesidades F4 da frío con `Tmin` < `temp_confort_c` = 10, y la mínima de primavera de clima es de 6,2 °C el día 1. Salen unos 0,11 m³/día con plaza y 0,16 m³/día al raso para 12 colonos, así que el metro cúbico inicial dura unos 6 a 9 días.
  - F5 resta 1 m³ que en invierno ya no existe y no cuenta ni la primavera ni el otoño. La conclusión «leña del primer invierno cubierta» queda sin demostrar.
  - La primera tala entra en la primera semana, así que el reparto 6/6 de F4b pasa a ser el caso normal.
  - CI-06 tampoco se puede cumplir: con 8 m³ aparentes caben unos 6 chopos, porque cada chopo ocupa 1,0 m³ aparente con madera y leña.
  - → Pregunta 21.
- [BLOQUEO] Regla 4 `[systems-designer, revisión]`:
  - Los árboles de difuntos se pueden talar. `colonos/ciclo-de-vida` (reglas 19 y 22) dice que no se talan, y sus especies funerarias incluyen el chopo y el taray.
  - El no solape del Bosque no basta: los árboles siguen en pie si el Bosque se reduce o se borra.
  - → Pregunta 22.
- [BLOQUEO] Casos límite «Edificio», CA-40 y CA-58 `[systems-designer]`:
  - Zonas (aprobada, regla 15) dice que al desmantelar el edificio la asignación desaparece. Aquí la zona «queda sin zona urbana asignada con aforo».
  - Los colonos aparecen a la vez como «quedan libres» y como «pierden el puesto».
  - Desmantelar y anegar están mezclados.
  - → Pregunta 23.
- [BLOQUEO] Regla 9 y casos límite (balance del arranque) `[economy-designer]`:
  - `pila_exterior` trae madera y leña sin límite, así que el regulador de la regla 9 está apagado por defecto: 12 genéricos talan los 25 chopos de arranque en unos tres días.
  - El tamaño y los límites de la pila del campamento no los fija nadie.
  - → Pregunta 24.
- [RECOMENDADO] Regla 9: el hueco «menos lo pendiente» cuenta dos veces lo que ya tiene sitio apartado (F3 de almacenamiento) y deja contando para siempre un montón que nunca llega. → Pregunta 25. `[economy-designer]`
- [RECOMENDADO] Regla 3, regla 6 y CA-48: cuando se agota la zona a media franja, unas partes mandan a ocio y otras dejan al colono sin objetivo. → Pregunta 26. `[systems-designer]`
- [RECOMENDADO] Regla 3, CA-61 y FM6 `[systems-designer, economy-designer]`:
  - «Crear zona» desde el campamento no tiene tipo fijado, porque el campamento no tiene dominio.
  - Si el campamento pierde aforo durante la ventana de fruta, su zona pasa a *Sin aforo* sin ningún aviso.
  - → Pregunta 27.
- [RECOMENDADO] Citas a zonas: zonas está aprobada con el modelo ya dentro, pero el texto sigue citando M*/FM* de la propuesta y llama «propuesta» a las reglas 7, 10, 12, 14 y 15. Se ha añadido una tabla de equivalencias en «Marcas». Queda pendiente de la revisión:
  - sustituir las citas una a una;
  - quitar las filas de Propuestas a zonas que ya están cubiertas (regla 10 y tipos de explotación);
  - quitar «propuesta» de la tabla de interacción. `[systems-designer]`
- [RECOMENDADO] Parámetros: `m2_por_trabajador`, `recolectores_por_planta`, `aforo_inicial_campamento`, `dominio` y `superficie_minima_m2` son de zonas o de inicio y fin, no de recolección. Hay que moverlos a «Leídos de zonas». El rango del aforo no coincide: aquí 0–24, en zonas 6–24. `[systems-designer]`
- [RECOMENDADO] Tabla de estados `[systems-designer]`:
  - faltan las transiciones Yendo/Trabajando → En espera y Sin objetivo → En ocio;
  - en talar, Trabajando pasa directamente a Sin objetivo;
  - no dice si la reserva y las horas hechas se conservan al acabar la franja o al cubrir una necesidad.
- [RECOMENDADO] F2/F4b: el viaje de ida al puesto al empezar la franja no cuenta como horas (trabajo, caso 19). Hay que decirlo, o como optimismo conocido o restándolo. Además, la zona de 2.000 m² con 160 nopales necesita que V22 fije una densidad compatible con `nopalera_radio_m`. `[systems-designer, economy-designer]`
- [RECOMENDADO] Restos del modelo antiguo:
  - la especificación habla de «área» en la regla 14, la validación y el pendiente de arquitectura;
  - `pruebas.md` los arrastra en CA-03, 08, 17, 23 («el equipo talar»), 24, 39 («sin ancla»), 42 y 43 y en CI-07 y CI-10;
  - CI-08 usa un «dominio mixto» que no existe (solo el campamento explota los dos tipos);
  - CA-45 pide a la validación que reconozca «extraer del subsuelo», algo que la validación no sabe;
  - CA-60 prueba el paseo de `colonos/ocio` y debería ir a integración. `[systems-designer]`

### Corregido en esta revisión (errores de una sola lectura)
- Referencia rápida y «Marcas»:
  - zonas, aprobada con el modelo;
  - edificios, ciclo de vida y ocio, en borrador;
  - tabla de equivalencias M*/FM* → reglas y fórmulas de zonas.
- Talar es la regla 21 de vegetación, no la 14, que es el rebrote: corregido en la regla 2, la regla 4 y las referencias cruzadas.
- A `talar` se le añade el secundario Resistencia (pregunta 14) y se le quita la marca «(P)» a las categorías.
- Primer estado de los procesos de explotación: *Sin zona asignada*, como en zonas (regla 7). Corregido en la regla 10, en los casos límite y en CA-25 y CA-49.
- El ocio es fuera de casa (`colonos/ocio`, regla 8), no «en su hogar».
- El aviso `edificio_sin_explotacion` ya existe en avisos (aprobada) y lo emite zonas. Corregido en la regla 10, la regla 16, la tabla de interacción y Propuestas.
- F3: `jornada_h` es la jornada del puesto (trabajo, regla 35; necesidades, regla 5b; O12). Vale 8 h en el campamento y en los ejemplos.
- Regla 13: son 25 chopos de arranque, no 40, y su tala supone del 40 al 72 % del soto. La madera de arranque suma 10 m³; los 6 m³ son el mínimo de V16.
- F4b: «antes del día *d*» se define como «a más tardar al empezar el día *d*». La regla 12 habla de días de trabajo, no de margen.
- `pruebas.md`:
  - las preguntas 19 y 20 constan como decididas;
  - la lista [M] llega hasta CA-61;
  - CI-07: se talan 10 chopos, no 15, porque la pila ya tiene 1 m³;
  - CA-54: trabajan los 12 genéricos con `cap` = 20;
  - CA-44 y CA-45, y CA-58, vuelven a su orden;
  - se quita la línea en blanco que cortaba la tabla CI;
  - la cobertura incluye CA-02, CA-45, CA-61, CI-09, CI-10 y CI-13, y se une la fila repetida de la regla 7.
- Se añaden las marcas [PREGUNTA 21–23] en la regla 4, la regla 13, la tabla 3, CI-06, CA-40 y CA-58.

### Decisiones pendientes para el usuario
Las opciones completas están en la especificación, «Preguntas abiertas», 21 a 27.

| N.º | Decisión | Opciones | Recomendada |
|---|---|---|---|
| 21 | Leña del año 1 (bloquea) | (a) rehacer F5 con todos los días con frío y proponer revisión a necesidades y generación (V21); (b) solo invierno, con la tala del día 1 obligatoria; (c) umbral de frío más alto en necesidades | (a) |
| 22 | Árboles de difuntos (bloquea) | (a) excluirlos por la etiqueta `difunto`, vivos, muertos en pie o tocón; (b) solo por el no solape | (a) |
| 23 | Desmantelar o anegar (bloquea) | (a) desmantelar: la asignación desaparece (zonas, regla 15) y hay cambio forzado; anegar: *Sin aforo*, la asignación se conserva y vuelve sola; (b) anegar igual que desmantelar (hay que propagar a zonas) | (a) |
| 24 | Límite por defecto en la pila del campamento (bloquea) | (a) límites iniciales de leña y madera en `partida/inicio-y-fin`; (b) sin límite; (c) límite de madera por defecto en `pila_exterior` (cambio a almacenamiento) | (a) |
| 25 | Hueco «menos lo pendiente» | (a) deja de contar al apartarse el sitio y solo cuenta con una pila que lo admita; (b) al ADR tal cual | (a) |
| 26 | Zona agotada a media franja | (a) sin objetivo hasta la franja siguiente y ocio si entonces `cap` = 0; (b) ocio inmediato | (a) |
| 27 | «Crear zona» del campamento y aforo perdido | (a) el botón elige `tala` o `recoleccion`, y se propone a avisos un motivo «zona de explotación sin trabajadores»; (b) dos botones fijos y sin aviso nuevo | (a) |

### Propuestas para la sesión principal (documentos compartidos o aprobados)
- `colonos/necesidades` (aprobada): su calibración de la leña solo cuenta el invierno, aunque su F4 da frío desde el día 1 (pregunta 21).
- `mundo/generacion-del-mapa` (aprobada): revisar V21 (`lena_arranque_min_m3` = 5) con la leña del año 1; V22 de la nopalera necesita una densidad.
- `partida/inicio-y-fin`: tamaño y límites de la pila del campamento (pregunta 24).
- `interfaz/avisos` (aprobada): un posible motivo nuevo para `edificio_sin_explotacion`, «zona sin trabajadores» (pregunta 27).
- `colonos/ciclo-de-vida` (borrador): confirmar la etiqueta `difunto` como criterio de exclusión de la tala (pregunta 22).

### Huellas (git hash-object, antes de las correcciones)
- docs/10-sistemas/produccion/recoleccion/especificacion.md: 1428c690e2733b8b249a3b37fd58178d17abc577
- docs/10-sistemas/produccion/recoleccion/pruebas.md: 54d5dda381b96f174cadb14d7a19a60b535e8094
- docs/10-sistemas/colonos/necesidades/especificacion.md: d65bbd0cb65884617d43061c2f4f9576e14dc42a
- docs/10-sistemas/ecologia/vegetacion/especificacion.md: 67f8cefff99c10b78611e560bb24a03659ddf020
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: d9ba39f0f0acfac6bbbbb31f67fe8f4e583ae632
- docs/10-sistemas/produccion/zonas/especificacion.md: a2c3651f7872f74ca5f416f969569bc353374b06
- docs/10-sistemas/logistica/almacenamiento/especificacion.md: 53bfa28dec6b57999576961d5374e7ebeeab5160
- docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md: d3d0deab3c920afa27c12c9b54aa4f491e684477
- docs/00-vision/pilares.md: 63d7fb265adb3a3a60249ef0ec4602b4b7f34861
- docs/00-vision/descripcion-del-juego.md: 8f4f9faeebf6072be14a9f89ae3b1ea5ba06faad
- .claude/skills/design-review/SKILL.md: 39db36cb7a28ef2f2ba97db7f7cdae5c9bfd93ca

## Cambio admin (2026-11-30): revisión cruzada
- **C-B1 (decisión del usuario, opción (b)):** regla 8: el propio leñador lleva el montón de la tala a la pila de su zona urbana (viajes con F1/F2 de logística; cuentan como horas del puesto); Dependencias, Requisitos y Propuestas ajustados.
- **C-A2:** `carga_max_kg` viene de F1 de `logistica/transporte` (25 con Fuerza 50); los ejemplos de F2/F3/F4b siguen con 20 kg como cota (diferencia < 0,5 % en `h_kg`); se recalcularán en el soak.
- **E-B1 (decisión del usuario, (a)):** la fruta del nopal es de `ecologia/vegetacion` (regla 28, F13) y la nopalera de arranque de `mundo/generacion-del-mapa` (regla 8, V23, V24, tope propio); aquí quedan como citas con su dueño. F1 de recolección pasa a consumir `disponible(d)`.
- **E-B2:** `lena_arranque_min_m3` = 7 natural; texto de la regla 13 y de las Propuestas actualizado.
- **F5 («primeras 15 talas» frente a 92):** corregido a 92 con k (24,4 − 6,09) / 0,2; las 15 son la escala natural.
- **E-A3:** balance de leña de los años 2+ calculado en la regla 13 (~9,4 m³/año de leña de las cepas frente a 17,8–43,2); `[PREGUNTA: aplicada la recomendada …]`.
- Estados de dependencias obsoletos (transporte, trabajo, edificios, ciclo de vida, ocio, cultivos) puestos a «aprobada».
- pruebas.md: CA-68 (acarreo propio del leñador), CA-69 (92 talas); CI-09 y las pruebas de hueco con «leñador» en lugar de «transportista».
