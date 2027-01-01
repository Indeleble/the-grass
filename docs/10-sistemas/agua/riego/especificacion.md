---
titulo: Riego
sistema: agua/riego
estado: aprobado
fecha: 2026-11-30
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/agua/obras-hidraulicas/especificacion.md
  - docs/10-sistemas/agricultura/cultivos/especificacion.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
---

# Riego

## Resumen

Cómo llega el agua a los campos. Hay dos caminos y ninguno es un objeto nuevo del mundo. **Por gravedad:** una acequia (`agua/obras-hidraulicas`) lleva agua junto al cultivo y es hidrología quien la infiltra y la reparte de lado; riego no añade reglas, solo fija el criterio de lectura y lo que pide a la herramienta de trazado. **A mano:** los colonos de la zona de cultivo sacan agua de una fuente con un cántaro y la vierten en las celdas sembradas cuya humedad cae por debajo de lo que su cultivo necesita; es la tarea «regar a mano», con cifras físicas por día natural × k. El riego nunca crea agua: la retira de un sitio y la aporta a otro, y el mismo sistema devuelve lo que retiró (W11 de hidrología).

> **Referencia rápida** — Capa: `Funcionalidad` · Prioridad: `MVP` · Depende de: `agua/hidrologia, agua/obras-hidraulicas, agricultura/cultivos, ecologia/vegetacion, colonos/trabajo, partida/tiempo` · Dependen de él: `agricultura/cultivos (lee H más alta), interfaz/capas-de-informacion` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §4 Terreno y agua (riego) y Agricultura y ganadería: el riego es el puente entre el agua y la producción.
- B: water, «Riego Agrícola» (cómo se irriga un campo, acequias de campo, eficiencia); trazabilidad: `agua/riego` pendiente.
- `agricultura/cultivos`, decisión 20: el MVP de cultivos es de secano y el riego se aplazó aquí; cultivos solo lee la humedad `H`.
- `agua/hidrologia`, reglas 12 (extracción y aporte con saldo por sistema, W11) y 17 (flujos de actividad × k) y F7 (humedad lateral).
- `partida/tiempo`, pregunta 2: el reparto fino de lo que mueve un colono lo fija esta especificación con cifras reales.

## Visión general

El riego no tiene estado propio en el mundo: no hay «campo regado» ni «red de riego» como objetos. Lo que existe son tres cosas ya definidas en otros sitios y una tarea nueva:

- **Acequias y pozos** (`agua/obras-hidraulicas`): la infraestructura.
- **Infiltración y humedad lateral** (`agua/hidrologia`, F2 y F7): lo que hace el agua de una acequia con el suelo junto a ella.
- **Humedad `H` y viabilidad** (`ecologia/vegetacion`, F2; `agricultura/cultivos`): lo que el cultivo necesita y lo que lee.
- **La tarea «regar a mano»** (esta especificación): el único comportamiento nuevo.

**Frontera con los vecinos:**

| Qué | Dueño | Aquí |
|---|---|---|
| Física del agua y del suelo (infiltración, lámina, humedad lateral) | `agua/hidrologia` | Solo se piden extracciones y aportes |
| Construir acequias, compuertas, pozos y shadufs | `agua/obras-hidraulicas` | Se usan como fuente y como canal |
| Qué humedad necesita cada especie | `ecologia/vegetacion` (`h_min_pct`, `h_max_pct`, `margen_humedad_pct`) | Se leen; no se duplican |
| Cuándo y dónde se siembra y cosecha | `agricultura/cultivos` | El riego no siembra |
| Quién trabaja, con qué horario y prioridad | `colonos/trabajo` | El riego a mano es un trabajo genérico de la zona de cultivo |
| Relieve que retiene agua (terrazas, bancales) | `mundo/terraformacion` | No hay riego por terrazas propio: es terreno |

## Fantasía del jugador

Dos formas de sentir el agua en el campo. La primera, a mano: los colonos van y vienen con cántaros y el jugador ve cuánto cuesta cada celda verde; un huerto sí, el campo de mijo no. La segunda, por gravedad: una acequia llega al borde y, sin que nadie cargue agua, una franja de tierra oscura crece a su lado y el cultivo se levanta. Aprende a sentir cuándo una acequia llega y cuándo hace falta otra: la humedad se ve en el suelo.

Momento de referencia: la primera acequia de campo termina y, unas jornadas después, el suelo junto a ella ennegrece y el cultivo en esa franja sale del estrés, mientras el resto del campo sigue seco.

## Diseño detallado
### Reglas

1. **El riego no es un objeto.** No hay entidad de riego, red ni parcela regada. Toda la infraestructura es de `agua/obras-hidraulicas` y toda la física, de `agua/hidrologia`. Un campo recibe agua por **gravedad** (regla 2), **a mano** (reglas 3 a 6) o por la lluvia (hidrología).

2. **Riego por gravedad: emerge.** Una acequia con agua tiene lámina visible en las celdas que la contienen; esas celdas infiltran según su suelo (hidrología, F2) y humedecen de lado a sus vecinas (F7) hasta `alcance_humedad_lateral_m` (objetivo de calibración, 2 m con los valores por defecto). Una acequia de campo (de 0,5 m, `obras-hidraulicas`) en cada franja de celdas es la forma de repartir el agua por el campo. Más adelante, también los surcos que preparan los colonos (`agricultura/cultivos`, regla 5; decisión del usuario, 2026-12-31). Nada de esto lo calcula riego: las celdas cultivadas junto a la acequia suben de humedad y las lejanas no (B: water, «Sin acequias de campo, solo las celdas adyacentes al canal reciben riego suficiente»).
   - **A manta** (decisión del usuario, 2026-12-31): una compuerta de borde (`obras-hidraulicas`, regla 6) deja salir el agua sobre el campo, que la infiltra celda a celda. El jugador la abre y la cierra. Transportar e infiltrar son los dos fines de una acequia.
   - **La celda baja de una cara con acequia está ocupada** (`obras-hidraulicas`, regla 3 y N1): no se siembra en ella, así que el agua de la acequia no la anega como cultivo. La otra celda de la cara no queda ocupada por esa cara: se puede sembrar si no es la baja de ninguna otra, y recibe la humedad lateral.
   - **Trazos curvos** (trazado libre, decisión del usuario, 2026-12-03; `obras-hidraulicas`, reglas 2 y 3). La acequia ocupa las celdas de su **escalera de caras**, no las que pise la curva que se ve: de cada cara de la cadena, la de menor cota (en empate, la de menor índice). Una celda que toca varias caras (giros, uniones) queda ocupada si es la baja de alguna, y cuenta una sola vez. La humedad lateral nace de las celdas de la escalera que tienen lámina y pasa a sus vecinas por F7, a los dos lados y también en los giros; riego no mide distancias a la curva dibujada. `[PREGUNTA: aplicada la recomendada, N1 sin cambios: una celda de la cadena que no es la baja de ninguna de sus caras (un extremo, un alto del terreno) no queda ocupada, aunque la zanja visible la cruce]`. La cadena de un arco es la de las caras que cruza su polilínea, y cada cara lleva la parte uniforme `T/n` del largo del trazo (ADR-0020, D2); con ese largo y el ancho se calcula la superficie de la zanja de cada celda, de la que sale su lámina (D1).
   - **Consecuencia de diseño:** la separación útil entre acequias de campo es del orden del alcance de la humedad lateral. La herramienta de trazado puede enseñarlo mientras se traza (regla 9); riego no lo impone.

3. **Regar a mano: la tarea.** Un trabajo genérico de la zona de cultivo (`produccion/zonas`, dominio agrícola; `colonos/trabajo`). El colono que lo tiene: elige una celda sembrada con humedad baja (regla 4), toma agua de la fuente más cercana (regla 5), la lleva en un cántaro y la vierte (regla 6). Es automático por zona, sin que el jugador marque celdas ni turnos; el jugador solo decide si una zona permite regar a mano (por defecto sí) y el cupo de colonos con la asignación manual de `colonos/trabajo`. La prioridad de la tarea frente a escardar, sembrar y cosechar la fija el nivel de prioridad de la zona (`colonos/trabajo`, regla 5). Decisión del usuario, 2026-11-30 (pregunta 1, opción a): riego a mano automático por zona; descartados: celdas pintadas y turnos por parcela. Prioridad frente a otras tareas: la de la zona (pregunta 6).

4. **Cuándo se riega una celda.** Una celda con cultivo sembrado necesita agua cuando su humedad `H` baja de `h_min_pct + margen_humedad_pct` de la especie (vegetación, F2; son datos de la especie, no de riego). Se riega hasta `H_obj = mín(H_campo, h_max_pct)` de la especie: más agua que la capacidad de campo percola y se pierde para la celda (hidrología, F3). Tiene prioridad la celda con menor `H` relativa a su `h_min_pct`; si hay empate, el orden fijo de celdas (determinismo). No se riega una celda sin cultivo, una celda perdida, ni una celda con agua visible. **Vista de humedad (P-8, ADR-0013 D8; 2026-12-01):** `H` es la de la **vista de humedad**, no la del solver: la foto diaria de H más los aportes al suelo hechos desde el paso de esa foto (capa dispersa de hidrología, que se vacía al llegar la foto siguiente). Así una celda ya regada hoy no se vuelve a regar aunque la foto aún no la refleje. Decisión del usuario, 2026-11-30 (pregunta 2, opción a): umbral y objetivo de la especie; descartado el umbral único. Aclaración de la revisión: H y `H_obj` son porcentaje de `W_max`, como en `ecologia/vegetacion`; el último viaje puede ser parcial (la dosis nunca pasa del hueco).

5. **De dónde se toma el agua.** De las fuentes que la colonia puede alcanzar andando: un **pozo** con agua (`obras-hidraulicas`, regla 7), o la **lámina visible** de una celda del valle (hidrología, regla 12: la extracción retira de una celda concreta). Una celda de acequia con lámina visible vale: su extracción es una entrada corriente de la lista del agua, como la de cualquier celda, y la lista se cierra en `agua.entradas` (subfase 2a; ADR-0020, D7). Se elige la más cercana por camino, dentro de `radio_toma_m`, sin preferencia de tipo (en empate de distancia, el pozo y luego el orden fijo de celdas); un pozo en estado Seco no es fuente. Si no hay ninguna, la tarea no se hace: el colono pasa a otro trabajo del genérico y no hay aviso propio. Las cisternas, aplazadas en `obras-hidraulicas`, no son fuente en el MVP. Decisión del usuario, 2026-11-30 (pregunta 3, opción a): pozo o lámina visible; descartada la cisterna hasta que exista.

6. **Verter el agua (aporte).** El riego retira agua de la fuente con una extracción y la devuelve a la celda destino con un **aporte al suelo** (hidrología, regla 12): llena el hueco de la capa activa (W_max − W) y, si sobra, el exceso pasa a la lámina de la celda. **El aporte se aplica en el paso siguiente** (P-8, ADR-0013 D9): llena el hueco y el exceso pasa a la lámina en 0,1 L enteros; mientras tanto la celda cuenta como regada en la vista de humedad (regla 4). La dosis de cada viaje es la del cántaro (F1) y nunca más que lo que falta para `H_obj`. El saldo de agua retirada es del sistema riego: lo devuelve él mismo (W11 de hidrología). **Saldo diferido** (ADR-0020 D7; hidrología, regla 12): lo servido a una extracción se conoce unos pasos de agua después y el saldo se ajusta entonces; el aporte de un cántaro no se emite antes, ni en el mismo paso que su extracción, y lleva la cantidad servida. Si el colono llega a la celda antes de conocerse lo servido, **espera** a conocerlo para verter (decisión del usuario, 2026-12-03). Si el agua de un cántaro no se vierte (el colono muere, el cultivo se pierde), su agua vuelve a la celda más cercana como aporte del mismo sistema, en cuanto se conozca lo servido: nada desaparece (pilar 3).

7. **Eficiencia: sale de la física.** El borrador pide una tabla de eficiencias (manual baja, gravedad media, terraza alta, tubería muy alta). No hay parámetro de eficiencia: lo que se pierde es lo que la física del agua hace con ella. A mano, casi todo el agua queda en el suelo de la celda (se vierte directamente); por gravedad, parte infiltra por el trayecto y parte evapora de la lámina, según el suelo y la estación (hidrología, F2 y F4); en una terraza, el muro estanco la retiene (terraformación). No se publica ninguna métrica de eficiencia: lo que el jugador ve es el suelo, la franja húmeda y el cultivo (principio transversal; sin predicciones). Decisión del usuario, 2026-11-30 (pregunta 4, opción a): sin parámetro ni métrica de eficiencia; descartado el indicador en la ficha.

8. **Relojes** (`partida/tiempo`, regla 4; hidrología, regla 17; decisión del usuario, 2026-11-30, opción C). Regar a mano es un **flujo de actividad × k** con `factor_calendario`: un colono mueve k veces más agua por día de juego. Lo que pide una planta es una tasa lenta (hidrología, F3). La cifra de lo que un colono puede regar (F2) está en cifras reales por día natural.

9. **Herramienta de trazado.** Al trazar una acequia de campo, la herramienta enseña el alcance de la humedad lateral junto a la línea trazada (la curva que se ve; extensión de trazado, regla 36), tomado de hidrología (`alcance_humedad_lateral_m`), y nada más: sin predicción del mundo (criterio del usuario). La banda es una distancia de referencia, no el mapa de las celdas que se humedecerán: la humedad nace de la escalera de caras (regla 2) y puede no coincidir con su borde. Fuera de la herramienta no hay marca de riego.

10. **Qué no hace riego.** No crea ni destruye agua, no construye ni excava, no siembra ni cosecha, no decide el horario de un colono, no calcula la humedad. El riego automático por compuertas y temporizadores, el goteo y la aspersión, las tuberías y las norias quedan fuera del MVP.

### Estados y transiciones

Riego no tiene estados propios. Para lectura, una celda de cultivo tiene el estado de hidrología (Con agua, Inundado, Húmedo, Seco) y, respecto al cultivo, se **lee** como en `agricultura/cultivos` y `ecologia/vegetacion` (estrés, viabilidad). La tarea «regar a mano» de un colono pasa por: sin fuente → buscar celda → ir a la fuente → cargar → ir a la celda → verter, y vuelve a empezar. Sin estado persistente fuera del propio colono (`colonos/trabajo`).

### Interacción con otros sistemas

| Sistema | Entra | Sale | Dueño |
|---|---|---|---|
| `agua/hidrologia` | Humedad `H`, lámina, alcance lateral | Extracciones y aportes por celda (regla 6) | Hidrología (el agua); riego (la tarea) |
| `agua/obras-hidraulicas` | Acequias, pozos, shaduf | Nada | Obras hidráulicas |
| `agricultura/cultivos` | Celdas sembradas y su especie | Subida de `H` (por el aporte) | Cultivos (siembra); riego (el agua) |
| `ecologia/vegetacion` | `h_min_pct`, `h_max_pct`, `margen_humedad_pct` | Nada | Vegetación |
| `colonos/trabajo` | Puestos genéricos, horas, prioridad | Tarea «regar a mano» | Trabajo |
| `colonos/necesidades` | Nada | Nada (beber es suyo) | Necesidades |
| `interfaz/herramientas-de-trazado` | — | Alcance de humedad lateral al trazar | Herramientas |

## Fórmulas

### F1. Dosis de un cántaro y de una celda

`dosis_celda_m3 = máx(0, H_obj − H) / 100 × W_max / 1000 × área_celda` · `viajes = ⌈ dosis_celda_m3 / volumen_cantaro_m3 ⌉`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `H_obj` | float | 0–100 | % | calculado | `mín(H_campo, h_max_pct)` (regla 4) |
| H | float | 0–100 | % | hidrología | Humedad de la celda |
| W_max | float | ≥ 5 | mm | hidrología | Retención de la capa activa |
| `área_celda` | float | 4 | m² | constante del mapa | 2 m × 2 m |
| `volumen_cantaro_m3` | float | 0,005–0,03 | m³ | data/ | Capacidad del cántaro (15 L por defecto) |
| `dosis_celda_m3` | float | ≥ 0 | m³ | calculado | Agua que falta hasta `H_obj` |

**Rango de salida:** la dosis nunca pasa del hueco (W_max − W): sale 0 si H ≥ H_obj.
**Ejemplo:** limo (W_max = 180 mm), H = 30 %, H_obj = 50 %: (20/100) × 180 / 1000 × 4 = 0,144 m³ = 144 L; con cántaro de 15 L, 10 viajes.

### F2. Lo que riega un colono

`t_ciclo = 2 × d / v + t_llenado + t_vertido` · `volumen_dia_nat = ⌊horas_trabajo × 3600 / t_ciclo⌋ × volumen_cantaro_m3` · `área_regable_ha = volumen_dia_nat / (ET0_dia_mm × 10)` (en régimen, para mantener el suelo)

Por día de juego, el colono mueve `volumen_dia_nat × factor_calendario` (regla 8).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| d | float | 1–`radio_toma_m` | m | calculado | Distancia media de la fuente al campo |
| v | float | — | m/s | `colonos/transporte` (F: `velocidad_base × f_vel × f_carga × f_intencion`; con cántaro lleno, `f_intencion` = `factor_velocidad_con_carga` de riego; sin carga, 1) | Velocidad del colono |
| `t_llenado`, `t_vertido` | float | 5–120 | s | data/ | Tiempo de llenar y de verter |
| `horas_trabajo` | float | 0–`horas_jornada` | h | `colonos/trabajo` | Horas de riego del colono |
| ET0 | float | 0–10 | mm/día natural | `mundo/clima` | Demanda de referencia; 10 mm sobre 1 ha son 100 m³ |

**Rango de salida:** `área_regable_ha` ≥ 0; sin fuente, 0.
**Ejemplo** (v = 1,2 m/s con cántaro, d = 40 m, t_llenado 15 s, t_vertido 10 s): t_ciclo = 66,7 + 25 = 91,7 s; en 6 h son 235 viajes = 3,5 m³ por día natural; con ET0 de 5 mm/día mantiene unos 0,07 ha (700 m²) y de 4 mm unos 0,09 ha. Con 7,3 ha de mijo para 12 colonos (cultivos), regar a mano no es viable: hacen falta acequias.

## Casos límite

1. **Sin fuente a `radio_toma_m`:** no se riega; el colono hace otra cosa del genérico. Sin aviso.
2. **Fuente con menos agua de la que se pide:** hidrología sirve lo que hay (regla 12); el cántaro llega con menos y el aporte es el servido. Sin pérdida.
3. **Verano con el cauce cortado y sin pozo:** no hay fuente: el riego a mano se detiene por física.
4. **Acequia de campo que no llega a una celda:** la celda no sube de humedad; no hay regla de «tramo sin riego». Con riego a mano, esa celda sí se atiende.
5. **Celda sembrada con agua visible** (acequia que desborda, crecida): no se riega; el cultivo sufre anegamiento por sus propias reglas (cultivos, F3).
6. **Celda perdida o sin cultivo:** no se riega.
7. **Muchos colonos y pocas celdas con déficit:** los colonos se reparten por el orden fijo de celdas; una celda no recibe dos cántaros a la vez más allá de su hueco.
8. **Colono interrumpido (noche, enfermedad, muerte):** el cántaro se vierte en la celda más cercana como aporte del mismo sistema (regla 6); si aún no se conoce lo servido, el aporte se emite cuando se conoce. Nada desaparece.
9. **Cántaro vertido en una celda saturada:** el exceso pasa a la lámina de la celda (hidrología, regla 12) y sigue la gravedad.
10. **Cultivo que no usa riego** (secano, nopal): su `h_min_pct` bajo evita regarlo a menudo; no hay regla especial.
11. **Mismas órdenes y semilla:** mismo resultado a cualquier velocidad (hidrología, regla 17).
12. **Guardar y cargar con un colono con el cántaro lleno:** el trabajo de colonos restaura la tarea; el agua llevada es parte de su estado (agua retirada aún sin aportar, saldo del sistema).
13. **Zona de cultivo con riego a mano desactivado:** ningún colono riega; solo lo hacen las acequias y la lluvia.
14. **Acequia curva o en ángulo junto a un campo:** las celdas ocupadas y el origen de la humedad forman una escalera aunque la zanja se vea curva (regla 2); no hay enlace en diagonal ni humedad propia de la curva.

## Dependencias

| Sistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| `agua/hidrologia` (aprobada) | Fuerte | Extracciones y aportes, saldo por sistema, `H`, `W_max`, `H_campo`, alcance lateral | Aprobada |
| `agua/obras-hidraulicas` (aprobada) | Fuerte | Acequias y pozos como infraestructura; celdas ocupadas | Aprobada |
| `ecologia/vegetacion` (aprobada) | Fuerte | `h_min_pct`, `h_max_pct`, `margen_humedad_pct` por especie | Aprobada |
| `agricultura/cultivos` (aprobada) | Fuerte | Celdas sembradas, especie, celda perdida | Aprobada |
| `colonos/trabajo` (aprobada) | Fuerte | Tarea genérica de zona de cultivo, horas, prioridad | Aprobada |
| `produccion/zonas` (aprobada) | Débil | Dominio agrícola de la zona | Aprobada |
| `partida/tiempo` (aprobada) | Fuerte | `factor_calendario`, regla 4 | Aprobada |
| `mundo/clima` (aprobada) | Débil | ET0 | Aprobada |
| `colonos/transporte` (aprobada) | Débil | Velocidad del colono: riego pasa la carga del cántaro como `f_intencion` (`factor_velocidad_con_carga`) solo con el cántaro lleno; la fracción de carga ρ de transporte es 0 para riego (no declara masa) | Decisión del usuario, 2026-11-30, C-B2 (a): se retira `colonos/movimiento` (no existe) |

Dependen de este: `agricultura/cultivos` (regla 13: cultivos no cambia) e `interfaz/capas-de-informacion`.

## Parámetros (van a data/)

Rutas propuestas bajo `data/agua/riego/`.

| Parámetro | Valor inicial | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `volumen_cantaro_m3` | 0,015 | 0,005–0,03 | Un colono riega un campo | Riego a mano imposible | F1, F2 |
| `t_llenado_s`, `t_vertido_s` | 15, 10 | 5–120 | Riego lento | Instantáneo | F2 |
| `factor_velocidad_con_carga` (se pasa a `colonos/transporte` como `f_intencion`, solo con el cántaro lleno) | 0,85 | 0,3–1 (el `f_intencion` de transporte admite 0,1–1) | — | Viajes lentos | F2; `colonos/transporte`, F1 |
| `radio_toma_m` | 80 | 10–300 | Colonos que pierden la jornada andando | Sin fuente utilizable | Regla 5 |
| `riego_a_mano_por_defecto` (por zona) | verdadero | — | — | — | Regla 3 |

Los umbrales de humedad no son de riego: salen de `h_min_pct`, `h_max_pct` y `margen_humedad_pct` de cada especie (`ecologia/vegetacion`) y de `H_campo` (`agua/hidrologia`). La validación rechaza un valor fuera de rango, con un mensaje que nombra el parámetro.

## Requisitos visuales y sonoros

- Se ve el suelo: franja oscura junto a la acequia y celdas verdes tras el cántaro. Sin etiquetas ni marcas de riego (principio transversal).
- Colonos con el cántaro a la cabeza o al hombro, que se ve vacío o lleno; el vertido deja un círculo húmedo.
- Sonido: agua al verter el cántaro, pasos con peso; nada de avisos.

## Requisitos de interfaz

- La ficha de la zona de cultivo permite activar o desactivar el riego a mano y fijar cupos (`colonos/trabajo`).
- La herramienta de trazado muestra el alcance de la humedad lateral junto a la acequia de campo (regla 9).
- La capa de suelo y agua (`interfaz/capas-de-informacion`) ya muestra la humedad; este sistema no añade capa.

## Referencias cruzadas

**Cobertura de B: water** (`trazabilidad-borradores.md`; filas «Riego Agrícola», «Cómo se irriga un campo», «Acequias de campo», «Eficiencia del riego», «Reducir o consumir el agua»):

| Punto del borrador | Estado | Dónde |
|---|---|---|
| Irrigada si la humedad supera el umbral de la especie | Incluido (umbral de la especie) | Regla 4 |
| Lluvia natural | Es de hidrología | — |
| Adyacencia a río o canal (2 m) | Incluido: humedad lateral de hidrología | Regla 2 |
| Acequia de campo (0,3–0,5 m) | Incluido con 0,5 m (rango D7); 0,3 m descartado por el ADR | Regla 2 |
| Riego manual con cántaros | Incluido (tarea) | Reglas 3 a 6, F1 y F2 |
| Eficiencia (manual, gravedad, terraza, tubería) | Sale de la física, sin tabla; tuberías aplazadas | Regla 7 |
| Reducir o consumir el agua | Extracción y aporte con saldo por sistema | Regla 6 |

**Mod y guardado:** datos por mods de datos; los de código, con comandos; las tareas en curso se guardan con sus colonos.

## Pendiente de arquitectura (→ ADR)

- Orden fijo de celdas y de colonos al repartir las tareas de riego en el mismo paso (determinismo).
- Cómo se guarda el agua llevada por un colono entre pasos. El saldo del sistema y las peticiones aún sin respuesta ya los resuelve ADR-0020 (D7).

Resuelto por ADR-0020: las extracciones desde una celda de acequia son entradas corrientes de la lista, que se cierra en `agua.entradas` (2a; D7); la cadena de caras de un arco y el largo por cara `T/n` (D2).

## Preguntas abiertas

Una abierta (cambio admin 2026-12-03). La espera del colono que llega antes de conocerse lo servido quedó confirmada (decisión del usuario, 2026-12-03; regla 6).

- `[PREGUNTA: aplicada la recomendada, N1 sin cambios]` ¿Debe quedar ocupada toda celda de la cadena de una acequia, aunque no sea la baja de ninguna de sus caras (un extremo, un alto del terreno)? Aplicado: no; solo la baja de cada cara (regla 2). Cambiarlo toca `obras-hidraulicas`, regla 3.

Decisiones del usuario, 2026-11-30 (aceptó todas las recomendadas):

1. **Riego a mano automático por zona** (regla 3).
2. **Umbral y objetivo por especie** (regla 4).
3. **Fuentes de toma** (regla 5): pozo o lámina visible.
4. **Sin parámetro ni métrica de eficiencia** (regla 7).
5. **Velocidad con cántaro** (dependencia con movimiento): factor propio en datos de riego.
6. **Prioridad de la tarea** frente a otras del genérico: la de la zona.
7. **Celdas con acequia ocupadas** (regla 2; decisión 10 de `obras-hidraulicas`, concretada en su N1).

**Pendientes técnicos (no son preguntas):** orden fijo de celdas y colonos; guardado del agua llevada (ver «Pendiente de arquitectura»); calibración en el soak del reparto riego a mano / acequias.
