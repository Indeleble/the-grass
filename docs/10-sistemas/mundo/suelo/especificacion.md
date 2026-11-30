---
titulo: Suelo
sistema: mundo/suelo
estado: aprobado
fecha: 2026-11-27
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
---

# Suelo

## Resumen

El suelo es la capa fértil del valle: la parte de la columna de estratos que lleva vida. Cada sitio con capa fértil guarda dos propiedades que cambian despacio, la **materia orgánica** y el **pH**, y de ellas sale la **salud del suelo** (de 0 a 100, D3), que leen la vegetación, los cultivos y el estado ecológico. La materia orgánica sube con lo que la vegetación le devuelve y con las enmiendas que los colonos aplican (compost, humus, estiércol, ceniza), y baja con la mineralización, más rápida en suelo desnudo. El suelo viaja con la tierra: lo que se excava se lleva su materia orgánica y su pH, y el sitio de donde sale queda más pobre. Suelo no maneja el agua: la humedad la fija hidrología y suelo la lee; lo que suelo aporta a hidrología son las propiedades hidráulicas de cada sustrato (infiltración, retención, percolación). En el MVP no hay erosión, compactación ni nutrientes explícitos.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `mundo/generacion-del-mapa, mundo/terraformacion, agua/hidrologia (humedad), ecologia/vegetacion (cobertura y aporte de materia orgánica; contrato provisional), partida/tiempo, produccion/recursos-y-materiales (débil: enmiendas y atributos de la tierra)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 3. Nada desaparece; Pilar 2. Condiciones, no órdenes; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §4 Suelo y ecología (D3, B: ecology, lore 6): modelo híbrido; de plantas, agua y suelo reales se derivan parámetros de 0 a 100 por zona (humedad, salud del suelo, cobertura, biodiversidad, temperatura local). Compostaje y sucesión se apoyan en ese modelo.
- §4 Agricultura y ganadería (B: agriculture): un solo ciclo cerrado en el que los subproductos de cultivos y ganado restauran el suelo; se puede romper y degradarlo todo.
- §3 Largo plazo: «agua, humedad y salud del suelo, vegetación…»; la sucesión se mide en años de juego.
- §4 Clima y estaciones (D14): la vegetación cambia el suelo, el agua y el microclima local, no la lluvia.
- D10 (el valle empieza casi erial), D33 (los residuos no recogidos tienen efectos sobre el suelo), D34 (la tecnología no cierra el balance de suelo sin ecosistema).
- Paquete R-05 (respuestas del usuario, v0.5): propiedades iniciales del suelo, materia orgánica y pH además de la humedad; el jugador modifica el suelo con compost y otros aportes; cada aporte es un dato en `data/` con su efecto sobre materia orgánica y pH.
- Requisitos de otras especificaciones: `agua/hidrologia` (propiedades hidráulicas por sustrato), `mundo/terraformacion` (regla 6: el suelo viaja con la tierra; capa fértil), `mundo/generacion-del-mapa` (regla 6: marca de suelo), `produccion/recursos-y-materiales` (regla 4: atributos continuos de la tierra).

## Visión general

Suelo es capa interna y efecto visible a la vez. Interna: un estado por sitio (materia orgánica y pH de la capa fértil) y una salud derivada que los demás sistemas leen. Visible: el color y la textura del suelo, y lo que crece encima, cuentan su estado (principio transversal).

Cuatro ideas lo organizan:
- **El suelo es lo que la columna de estratos lleva consigo.** Generación pone una capa con suelo sobre un fondo sin suelo; terraformación la corta, la mueve y la rellena sin perderla (suelo viaja con la tierra). Suelo define qué propiedades viajan y qué significan.
- **Despacio y por sitio.** La materia orgánica y el pH cambian en estaciones y años, no en días, y cada sitio tiene los suyos (pilar 1: efecto local, no indicador global).
- **Lo que el jugador hace deja huella.** Dejar el suelo desnudo lo empobrece; la vegetación lo enriquece; el compost, el estiércol y la ceniza lo mejoran, con un tope: un fertilizante no sustituye a la vegetación ni al agua (D34).
- **El agua no es de suelo.** La humedad la calcula hidrología; suelo la lee y le da a cambio las propiedades hidráulicas por sustrato.

Sin suelo no hay agricultura ni sucesión: la vegetación y los cultivos no arraigan en un sitio sin capa fértil, y rinden según su salud. El jugador no maneja el suelo directamente: pone causas (plantar, cubrir, rotar, enmendar) y el suelo responde (pilar 2).

## Fantasía del jugador

El jugador no ve un número de «salud del suelo»: ve la tierra. El erial del principio es un suelo claro, polvoriento y suelto; tras unos años de ribera plantada y de compost aplicado en el bancal, la tierra se oscurece, se vuelve granulosa y aguanta cultivos que antes no prendían. Si deja un campo desnudo y sin descanso, lo ve palidecer y rendir menos.

Momento de referencia: el primer otoño en que el bancal que lleva tres años recibiendo compost y rotaciones da una cosecha buena, y junto a él el trozo que se dejó pelado sigue pálido y no deja crecer nada. La diferencia está en el suelo, no en la lluvia (pilares 1 y 3: el ciclo se cierra y el jugador puede romperlo). Puede consultar los valores en la capa de suelo, pero el juego se lee en la tierra.

## Diseño detallado
### Reglas

1. **Qué es suelo.** Suelo es la tierra de los estratos marcados «con suelo» en la columna (`mundo/terraformacion`, regla 6). La roca nunca lleva suelo (`mundo/generacion-del-mapa`, regla 6) y el fondo de tierra tampoco. Suelo lee la marca, nunca el nombre del sustrato; la propiedad `tipo` (`tierra` | `roca`) del catálogo solo sirve para saber qué sustratos exigen las propiedades de la regla 2 (validación de datos).

2. **Propiedades por sustrato (catálogo en `data/`).** Cada sustrato declara, además de lo que declara generación:
   - **Hidráulicas** (todos, incluida la roca): `k_infiltracion_mm_dia`, `retencion_mm_por_m`, `k_percolacion_mm_dia`, `k_lateral_mm_dia` y `humedad_campo_pct`. Son las que lee hidrología (su F2, F3 y F7). Esta especificación **adopta con los mismos valores** los que hidrología tenía como provisionales (Parámetros), y `humedad_campo_pct` pasa a ser **por sustrato** (50 en todos; decisión del usuario, 2026-11-27, pregunta 12). Cambiarlos es una propagación a hidrología.
   - **Químicas** (los de `tipo` = `tierra`): `ph_base` (el pH natural de ese sustrato, al que el suelo vuelve) y `mo_inicial_pct` (materia orgánica con la que arranca la partida).

3. **Propiedades por estrato con suelo** (viajan con la tierra, regla 9):
   - `mo_pct`: materia orgánica, en % de la masa del suelo, de 0 a `mo_max_pct`.
   - `ph`: pH, de `ph_min` a `ph_max`.
   Quien excava lleva el valor del estrato; quien rellena crea el estrato con el valor del lote. Al juntar lotes se mezclan por media ponderada por cantidad (`produccion/recursos-y-materiales`, F1). La granularidad exacta del guardado (por estrato o por columna) es del ADR.

4. **Valor de un sitio.** Para lo que se lee (salud, capa de información, vegetación), `MO` y `pH` de un sitio son la media, ponderada por espesor, de los estratos con suelo dentro de su capa activa (los primeros `espesor_capa_m`, `mundo/terraformacion`, regla 6). Es la misma capa activa que usa hidrología (regla 7).

5. **Capa fértil.** Un sitio tiene **capa fértil** cuando la tierra con suelo, contada desde la superficie sin interrupción, suma al menos `espesor_capa_m` (`mundo/terraformacion`, regla 6). Si no llega, la tierra conserva su suelo (sus valores siguen existiendo y cuentan si se completa), pero para suelo el sitio **no tiene capa fértil**: su salud es 0 y la vegetación y los cultivos no arraigan (qué especies toleran qué es de vegetación). Cualquier cambio de la columna (corte, relleno) recalcula la capa fértil en el paso diario siguiente.

6. **Salud del suelo (0–100, D3).** Es un valor **derivado**, no guardado: sale de la materia orgánica y del pH del sitio (F2) y es 0 sin capa fértil. Es el parámetro que consultan el jugador, cultivos, vegetación y estado ecológico. Los efectos de cada tramo de salud (rendimiento, establecimiento de plántulas) son de cultivos y vegetación, que leen el valor y fijan sus umbrales (B: ecology §4, tabla de efectos). Suelo publica además `MO` y `pH` en bruto, porque cada especie tiene su propio pH preferido.

7. **Materia orgánica: dinámica** (F3). Cada día de juego, en cada sitio con estratos con suelo:
   - **Sube** con el **aporte de la vegetación** y con las enmiendas (regla 8). La subida se frena al acercarse a `mo_max_pct`. El aporte son los **kg de materia orgánica por celda y paso** (el total del paso de vegetación, no una tasa por día; decisión del usuario, 2026-11-27, tras la primera revisión, ver pregunta 15) que publica vegetación (hojarasca, planta muerta y herbácea que se pudren; en los cultivos y el ganado puede ser menor o negativo según su manejo). Suelo lo convierte a su `mo_pct` (F3, `aporte_paso`) con la masa de los estratos con suelo de la capa activa de la celda, de modo que los kg se conserven. Es la unidad de vegetación y el contrato vale entre los dos borradores hasta que se aprueben (regla 15). Como se publica el total y no una tasa, el desfase entre los días naturales del paso de vegetación y los del paso de suelo (por ejemplo, el primer día parcial) ya no crea ni destruye masa.
   - **Fijadoras de nitrógeno:** suelo no guarda nitrógeno (pregunta 2, decidida). Las fijadoras actúan por un aporte mayor que publica vegetación (su `factor_aporte_fijadora`); suelo no lee «presencia de fijadoras».
   - Un aporte sobre un sitio sin tierra con suelo en su capa activa no se aplica (suelo no se crea: regla 9), y en un sitio con agua visible no se aplica ese día (regla 7, último punto). Simplificación declarada: esa parte del flujo de vegetación no llega al suelo.
   - **Baja** con la mineralización, proporcional a la materia orgánica y a la humedad del suelo (sin agua, no se descompone), y mayor cuanto más desnudo está el sitio (`k_desnudo`).
   - Es una **tasa lenta** (`partida/tiempo`, regla 4): se aplica por día natural × `factor_calendario`.
   - Un sitio con **agua visible** (estado Con agua o Inundado de hidrología, el mismo criterio que usan clima y vegetación) no cambia su materia orgánica ese día: se congela. Su cobertura cuenta 0, como en hidrología y clima.

8. **Enmiendas** (comando; R-05). Aplicar una enmienda es un comando `AplicarEnmienda(sitio, recurso, cantidad)` que envían los colonos al ejecutar el trabajo de una zona (agricultura, jardín) o, en el futuro, un mod. Es un **evento** (`partida/tiempo`, regla 4) que se resuelve en la fase 1 del paso (`partida/tiempo`, regla 12).
   - Cada recurso con la etiqueta `enmienda` (`produccion/recursos-y-materiales`, regla 5) tiene una ficha en `data/` con su `efecto_mo_pct`, su `efecto_ph` y su `dosis_ref` (F4). Sin valores en el código.
   - Suelo devuelve la **cantidad realmente aplicada**; solo esa se consume. Lo que no se aplica (por el tope de dosis o por rechazo) no se consume ni se destruye: sigue en el almacén o en la carga del colono (pilar 3).
   - Se rechaza, sin cambios, el comando sobre un sitio sin suelo en su capa activa o con agua visible.
   - **Montón de ceniza o de residuo vegetal sin recoger** (D33; decisión del usuario, 2026-11-27, pregunta 7): aplica su enmienda de forma pasiva y lenta al suelo bajo él, con la misma ficha. Suelo pone el efecto; la tasa y la regla del montón son de `procesos-y-subproductos` (procesos no fija esa tasa: en el MVP la ceniza y el residuo en montón no cambian el suelo; el compost y la ceniza llegan al suelo por la tarea `abonar` de la zona `cultivo` y este comando, D-A4/E-A7, revisión cruzada 2026-11-30, `[PREGUNTA: aplicada la recomendada]`). No hay contaminación global (D32).
   - **No cambia la humedad:** el agua del compost mojado o del riego entra por el aporte de hidrología (su regla 12), no por suelo.

9. **El suelo viaja con la tierra** (`mundo/terraformacion`, regla 6; recursos, regla 4). La tierra «con suelo» es un recurso con dos atributos continuos, `mo_pct` y `ph`, cuyo rango declara esta especificación. Excavar saca estratos con sus valores; el relleno crea estratos con los valores del lote, en el orden de terraformación (sin suelo primero, con suelo encima). La materia orgánica total (Σ volumen × `mo_pct`) se conserva al mover tierra, y el sitio donde se excavó queda con lo que hay debajo, que es más pobre: no hay forma de crear suelo moviendo tierra.

10. **pH: dinámica** (F5). El pH solo cambia por enmiendas (regla 8) y vuelve despacio a `ph_base` de su sustrato (tasa lenta). Un exceso de ceniza o de cal lo sube y baja la salud (F2): consecuencia local, no un aviso.

11. **Lo que suelo da a hidrología.** Las propiedades hidráulicas de la regla 2, por sustrato y fijas durante la partida. En el MVP **la materia orgánica no cambia la hidráulica** (ni la retención ni la infiltración): lo que hace la vegetación en el agua sale de `mejora_veg` y `sombra_veg` de hidrología. Que la materia orgánica y la compactación entren en F2 y F3 queda aplazado a la Vertical slice con ganadería (decisión del usuario, 2026-11-27, pregunta 3): exigirá propagación a hidrología (aprobada).

12. **Aplazado de forma explícita** (no se diseña aquí):
    - **Erosión y deposición:** hidrología no erosiona y suelo tampoco en el MVP (elección del usuario, 2026-11-21; confirmada para suelo el 2026-11-27, pregunta 4): el suelo desnudo se empobrece solo por mineralización (F3, `k_desnudo`). **El ejemplo del pilar 1 «talar la ladera sube la erosión justo debajo» queda sin soporte en el MVP**; sigue siendo deseable para más adelante y no se descarta.
    - **Compactación** por pastoreo y tránsito: llega con `agricultura/ganaderia` (Vertical slice).
    - **Nutrientes explícitos** (nitrógeno, fósforo, potasio), salinidad y nivel freático: R-05 los cita como ampliaciones; B: ecology los lleva a «salud del suelo». Las fijadoras de nitrógeno actúan por su aporte de materia orgánica mayor (vegetación; decisión del usuario, 2026-11-27, pregunta 2).
    - **Temperatura en la mineralización:** la mineralización no usa la temperatura local de clima (decisión del usuario, 2026-11-27, pregunta 8).
    - **Maduración del estiércol fresco y la vermicultura:** de `produccion/procesos-y-subproductos`.

13. **Sin avisos.** Suelo no avisa de nada: ni de «suelo agotándose» ni de lo que podría pasar (principio transversal). El suelo pobre se ve en el mundo y en la capa de suelo.

14. **Determinismo.** Suelo no usa números aleatorios. El estado es función del inicio, de las órdenes y de lo que leen de hidrología y vegetación; mismo resultado a cualquier velocidad de juego (la integración de las tasas lentas es del ADR de `partida/tiempo`, regla 4).

15. **Contrato con vegetación** (el mismo texto, por los dos lados; requisitos S1 a S6 de `ecologia/vegetacion`). Vigente entre los dos borradores:
    - **S1 · Fertilidad.** Suelo publica por celda la **salud del suelo** (0–100, regla 6), que vegetación lee como su «fertilidad» (F3 de vegetación) con el significado de la regla 6. Vegetación lee además `MO` y `pH` en bruto; en el MVP no usa tolerancias de pH por especie (actúan por la salud).
    - **S2 · Aporte.** Vegetación publica por celda, en el cierre de su paso diario, el aporte de materia orgánica en **kg por celda y paso** (el total del paso: `aporte_mo` de F10 de vegetación, sin dividir por Δ; decisión del usuario, 2026-11-27, pregunta 15). Suelo lo lee con un día de retraso y lo convierte (F3) sin multiplicarlo por días. La unidad es la de vegetación.
    - **S2b · Coeficientes de los dos lados.** Los coeficientes que dependen de los dos se calibran juntos con un criterio conjunto de soak (CA-11d): `k_mineralizacion` y `k_desnudo` (suelo), y `hojarasca_kg_m2_anio`, `anios_descomposicion_*` y `factor_aporte_fijadora` (vegetación). Ninguno se cambia sin repasar el otro lado.
    - **S3 · Fijadoras.** No hay lectura de presencia: las fijadoras publican más aporte (`factor_aporte_fijadora` de vegetación).
    - **S4 · Herbácea de una celda terraformada.** Vegetación la entrega entera como aporte de esa celda en ese paso (regla 7 de aquí aplica si queda tierra con suelo); no viaja con la tierra.
    - **S5 · Orden.** En la fase 3: hidrología → suelo → vegetación → cultivos. Suelo lee la humedad del cierre de hoy y el aporte y la cobertura del cierre de ayer; vegetación y cultivos leen la salud que suelo cerró hoy.
    - **S6 · pH y salinidad.** Suelo modela pH (regla 10); salinidad no. Tolerancia por especie al pH: aplazada (en vegetación, pregunta 21).

### Estados y transiciones

El suelo no tiene estados enumerados propios, salvo si el sitio tiene capa fértil. La salud se agrupa en tramos solo para presentación (la capa y la consulta), no para reglas.

| Estado | Condición | Pasa a |
|---|---|---|
| Sin capa fértil | Sitio con roca en su capa activa, o con tierra con suelo desde la superficie por debajo de `espesor_capa_m` | Con capa fértil, al completarse el relleno con suelo (regla 5) |
| Con capa fértil | Tierra con suelo desde la superficie ≥ `espesor_capa_m` | Sin capa fértil, al excavar por debajo de ese espesor, al cubrirla con tierra sin suelo o con una obra que cambie la columna |

Los valores de `MO` y `pH` no «pasan» a otro estado: cambian de forma continua (reglas 7 y 10).

**Orden del paso diario de suelo** (fase 3 de `partida/tiempo`, regla 12; decisión del usuario, 2026-11-27, pregunta 9; declararlo en `partida/tiempo` es propagación):
1. Se recalculan capa fértil, `MO` y `pH` del sitio con los cambios de columna de la fase 1.
2. Se aplica F3 (materia orgánica) con la humedad que hidrología cerró en esta misma fase 3 (corre **antes**) y con el aporte y la cobertura que vegetación publicó en el cierre del día anterior.
3. Se aplica F5 (retorno del pH).
4. Se cierra la salud (F2), que vegetación y cultivos leen en sus pasos de esta fase, que corren **después**.

Suelo no lee nada de lo que vegetación publica en el mismo paso: la lectura lleva un día de retraso, y no hay ciclo dentro del paso (mapa de sistemas, ciclo 3).

### Interacción con otros sistemas

| Sistema | Entra a suelo | Sale de suelo | Dueño |
|---|---|---|---|
| mundo/generacion-del-mapa | Columna de estratos, marca de suelo, catálogo de sustratos y su `tipo` | `mo_inicial_pct` y `ph_base` por sustrato (para la columna inicial) | Generación: la columna y el catálogo; suelo: las propiedades de la regla 2 |
| mundo/terraformacion | Cambios de la columna (corte, relleno), espesor de la capa fértil | Atributos `mo_pct` y `ph` de la tierra con suelo; capa fértil por sitio | Terraformación (el cambio); suelo (qué viaja y qué es capa fértil) |
| agua/hidrologia | Humedad del suelo por sitio y estado Con agua o Inundado, cerrados en la fase 3 | Propiedades hidráulicas por sustrato | Hidrología (humedad); suelo (propiedades) |
| ecologia/vegetacion | Aporte de materia orgánica (kg por celda y paso, el total) y cobertura por sitio (cierre del día anterior) | `MO`, `pH`, salud (que vegetación lee como fertilidad) y capa fértil por sitio | Vegetación (aporte, cobertura, viabilidad); suelo (estado). Contrato de la regla 15 |
| agricultura/cultivos, agricultura/ganaderia | Su aporte (rotación, barbecho, estiércol, extracción) por el mismo canal que vegetación, o comandos de enmienda | `MO`, `pH`, salud | Ellos (su aporte y los efectos de la salud); suelo (estado) |
| produccion/recursos-y-materiales | Recursos con etiqueta `enmienda`; atributos continuos de la tierra | Cantidad realmente aplicada de una enmienda; rango de `mo_pct` y `ph` | Recursos (el catálogo); suelo (la ficha de enmienda y los rangos) |
| produccion/procesos-y-subproductos | Compost, humus y estiércol maduro como recursos con etiqueta `enmienda`; efectos de los residuos acumulados (D33) | Fichas de enmienda (`data/`) | Procesos (la producción y D33); suelo (el efecto en el suelo) |
| mundo/clima | — | Nada en el MVP (el microclima solo lee humedad y cobertura) | Clima |
| interfaz/capas-de-informacion | — | `MO`, `pH`, salud, humedad, capa fértil y sustrato por sitio | Suelo (el dato) |
| partida/tiempo | Fecha, cambio de día, `factor_calendario`, fases del paso | — | Tiempo |

## Fórmulas

Las tasas lentas están por día natural y se aplican × `factor_calendario` por día de juego (`partida/tiempo`, regla 4). Los valores iniciales son propuestas para calibrar con el soak y con vegetación (Parámetros). Ningún paso saca un valor de su rango.

### F1. Valor de un sitio y capa fértil

`MO = Σ(e_i × mo_i) / Σ e_i` y `pH = Σ(e_i × ph_i) / Σ e_i` sobre los estratos con suelo de la capa activa; `fértil = (Σ e_suelo_contiguo ≥ espesor_capa_m)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| e_i | float | > 0 | m | calculado | Espesor de cada estrato con suelo dentro de la capa activa |
| mo_i, ph_i | float | `0–mo_max_pct`, `ph_min–ph_max` | %, — | calculado | Valores del estrato |
| e_suelo_contiguo | float | ≥ 0 | m | calculado | Espesor de tierra con suelo desde la superficie sin interrupción |
| espesor_capa_m | float | 0,3–3 | m | data/ (de `mundo/terraformacion`) | Espesor de la capa activa y de la capa fértil |

**Rango de salida:** `MO` y `pH` dentro del rango de sus estratos; sin estratos con suelo en la capa activa no hay valor (salud 0). El pH se promedia aritméticamente (simplificación: el pH es logarítmico; se acepta para un mezclado de tierra a escala de juego).
**Ejemplo:** capa activa de 1 m con 0,6 m de limo con suelo (MO 2, pH 7,5) sobre 0,4 m de limo con suelo traído (MO 1, pH 8): MO = (0,6×2 + 0,4×1)/1 = 1,6; pH = 7,7; capa fértil, porque 1 m ≥ 1 m. Con 0,7 m de capa con suelo y 0,3 m de grava sin suelo debajo: no hay capa fértil.

### F2. Salud del suelo

La fórmula S se define como:

`S = 100 × f_mo × f_ph × fértil`, con `f_mo = min(1, MO / mo_optima_pct)` y `f_ph = clamp((ph − ph_limite_min) / (ph_optimo_min − ph_limite_min), 0, 1)` si ph < ph_optimo_min, 1 entre `ph_optimo_min` y `ph_optimo_max`, `clamp((ph_limite_max − ph) / (ph_limite_max − ph_optimo_max), 0, 1)` si ph > ph_optimo_max

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| MO | float | 0–`mo_max_pct` | % | calculado | F1 |
| pH | float | `ph_min`–`ph_max` | — | calculado | F1 |
| mo_optima_pct | float | 0,5–`mo_max_pct` | % | data/ | Materia orgánica a partir de la cual no sube la salud |
| ph_optimo_min, ph_optimo_max | float | 5–9 | — | data/ | Franja de pH sin penalización general |
| ph_limite_min, ph_limite_max | float | 3,5–10 | — | data/ | pH al que la salud llega a 0 |
| fértil | 0 o 1 | — | — | calculado | F1 (regla 5) |

**Rango de salida:** de 0 a 100. Sin capa fértil, 0. Con MO = 0, 0. `f_mo` sube lineal hasta `mo_optima_pct` y se queda en 1 (más materia orgánica no sube la salud: no hay fertilidad sin tope). Es multiplicativa: cualquiera de los dos factores a 0 anula la salud.
**Ejemplo:** limo de inicio (MO 0,8; pH 7,5): f_mo = 0,2, f_ph = 1, S = 20. Con MO 3 y pH 8,5: f_mo = 0,75, f_ph = (9,5 − 8,5)/(9,5 − 8) = 0,667, S = 50.

### F3. Materia orgánica diaria

La fórmula MO' se define como:

`aporte_paso = aporte_kg_paso × 100 / (área × e_suelo × densidad_suelo_kg_m3)` (conversión de los kg por celda y paso a % de la masa de los estratos con suelo de la capa activa; `e_suelo` = Σ e_i de F1, el espesor de tierra con suelo dentro de la capa activa; así el aporte en kg se conserva aunque el suelo ocupe solo parte de la capa activa; decisión del usuario, 2026-11-27, pregunta 14)

`MO' = clamp(MO + aporte_paso × (1 − MO / mo_max_pct) − k_mineralizacion × MO × (1 + k_desnudo × (1 − cob)) × H / 100 × días_naturales, 0, mo_max_pct)`, con `días_naturales = factor_calendario` (en el primer día parcial, la fracción de `partida/tiempo`, regla 3). El aporte es un total del paso y no se multiplica por días; la pérdida es una tasa y sí. Cada estrato con suelo de la capa activa recibe el mismo cambio en puntos de %, y la suma de lo que ganan, en kg, es `aporte_kg_paso`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| MO | float | 0–`mo_max_pct` | % | calculado | Materia orgánica de un estrato con suelo, al empezar el paso |
| aporte_kg_paso | float | −2–10 por celda | kg por celda y paso | calculado (vegetación, cierre de ayer) | Aporte total del paso de vegetación, cultivos y ganado (regla 15, S2). Puede ser negativo (extracción de un cultivo). El rango es el realista de vegetación (la hojarasca de una celda bajo un chopo da unos 0,1 kg por paso; una planta muerta grande, unos 0,6; decisión del usuario, 2026-11-27, pregunta 14). Un evento puntual, como la herbácea entera de una celda terraformada (hasta 0,3 kg/m² × área), puede pasar de 10 sin incumplir nada: el `clamp` de MO protege el rango |
| aporte_paso | float | −0,01–0,05 (derivado) | % por paso | calculado | El anterior convertido a % de la masa de los estratos con suelo. Es un **valor derivado**: su rango sale del de kg con el área y el espesor, no se valida por separado (decisión del usuario, 2026-11-27, pregunta 14) |
| área | float | > 0 | m² | calculado | Área de la celda (→ ADR: resolución de la rejilla) |
| e_suelo | float | > 0 | m | calculado | Σ e_i de F1: espesor de tierra con suelo dentro de la capa activa |
| densidad_suelo_kg_m3 | float | 800–1800 | kg/m³ | data/ | Densidad aparente del suelo de la capa activa; valor técnico para convertir masa a % |
| mo_max_pct | float | 5–25 | % | data/ | Tope físico de la materia orgánica |
| k_mineralizacion | float | 0–0,0005 | 1/día natural | data/ | Fracción de la materia orgánica que se mineraliza por día con el suelo húmedo y cubierto. Bajada de 0,0004 a 0,00005 (≈ 1,8 % por año con H = 100 y cobertura plena) para que la materia orgánica que devuelve la vegetación no la pierda la mineralización (decisión del usuario, 2026-11-27, pregunta 16) |
| k_desnudo | float | 0–3 | — | data/ | Cuánto más rápido se mineraliza un suelo sin cobertura |
| cob | float | 0–1 | — | calculado (vegetación) | Cobertura del sitio; 0 con agua visible (misma regla que hidrología y clima) |
| H | float | 0–100 | % | calculado (hidrología) | Humedad del suelo del sitio, la del cierre de hoy |
| días_naturales | float | 0,59–9,13 | días | calculado | `factor_calendario` (`partida/tiempo`, F2); el primer día parcial (regla 3) lo reduce hasta (24 − 10)/24 × 1,01 |

**Rango de salida:** de 0 a `mo_max_pct`, sin recortes salvo el `clamp`. Con aporte = 0 y cobertura 0, decae hacia 0. Con aporte y suelo húmedo, se acerca al equilibrio `a (1 − MO/mo_max) = k_min × MO × (1 + k_desnudo (1 − cob)) × H/100`, con `a` el aporte por día natural; es menor que `mo_max_pct`. Con H = 0 no hay mineralización (sin agua no se descompone) y la materia orgánica solo sube. Un sitio con agua visible no se calcula (regla 7).
**Es una tasa (la pérdida):** con `factor_calendario` de 6,09 el paso explícito se aparta del balance continuo por el término de pérdida (`k × 6,09` ≈ 0,0003 con los valores propuestos, muy pequeño); el invariante por proceso de `partida/tiempo` (regla 4) se cumple con holgura, y cómo se integra (explícito o con la solución exacta) es del ADR. El aporte es un total del paso y conserva la masa por construcción.
**Conversión del aporte (ejemplo):** vegetación publica 0,5 kg por paso en una celda de 16 m² con 1 m de suelo en la capa activa (`e_suelo` = 1) y `densidad_suelo_kg_m3` 1300: aporte_paso = 0,5 × 100 / (16 × 1 × 1300) = 0,0024 %. Con 0,5 m de suelo y 0,5 m de grava sin suelo en la capa activa (`e_suelo` = 0,5), los mismos 0,5 kg dan 0,0048 %: la materia orgánica en kg que gana la celda es la misma (conservación).
**Ejemplo** (un paso de un día natural, `factor_calendario` 1): limo con MO = 2 %, cob = 0,5, H = 50, aporte_paso = 0,0015 % (0,312 kg en esa celda), `mo_max_pct` 12, `k_mineralizacion` 0,00005, `k_desnudo` 1: subida = 0,0015 × (1 − 2/12) = 0,00125; pérdida = 0,00005 × 2 × 1,5 × 0,5 = 0,000075; neto = +0,001175. Sin cobertura y sin aporte con H = 50, la pérdida es 0,0001: el suelo desnudo pierde 0,0001 por día natural, unos 0,036 puntos al año.
**Aporte realista y equilibrio de referencia.** Un soto (hojarasca de vegetación de unos 0,4 kg por m² y año bajo la copa) da a una celda de 16 m² unos 0,0175 kg por día natural, es decir `a` = 8,4 × 10⁻⁵ % por día natural. Con `mo_max_pct` 12, `k_mineralizacion` 0,00005, `k_desnudo` 1 y H = 40: cob = 1 → equilibrio ≈ 3,1 % (8,4 × 10⁻⁵ / (8,4 × 10⁻⁵ / 12 + 2 × 10⁻⁵), salud ≈ 78); cob = 0,5 → ≈ 2,3 % (salud ≈ 57); sin aporte, el suelo tiende a 0. Constante de tiempo ≈ 100 años naturales: desde MO = 0,8 se llega a ≈ 1,55 % en 40 años con cob = 1. **Con la vegetación sola el erial tarda décadas en ser fértil, no los unos 10 años del objetivo de la pregunta 11; los 10 años solo salen con enmiendas (pregunta 17, resuelta el 2026-11-27 con la opción (a): se mantiene lo realista; en el MVP la única enmienda es la ceniza, así que el suelo mejora despacio hasta que lleguen el compost y los procesos).** El soto ya no empobrece el suelo: con la bajada de `k_mineralizacion` el aporte supera a la pérdida (con el valor anterior, 0,0004, la pérdida lo superaba y el soto moría de pobreza en décadas).

### F4. Enmienda aplicada

La fórmula de una enmienda se define como:

`dosis_frac = min(cantidad / (área × dosis_ref), dosis_max_frac)` · `cantidad_aplicada = dosis_frac × área × dosis_ref` · `MO' = MO + efecto_mo_pct × dosis_frac × (1 − MO / mo_max_pct)` · `pH' = clamp(pH + efecto_ph × dosis_frac, ph_min, ph_max)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| cantidad | float | ≥ 0 | unidad del recurso | comando | Cantidad que se intenta aplicar en el sitio |
| área | float | > 0 | m² | calculado | Área del sitio (→ ADR: resolución de la rejilla) |
| dosis_ref | float | > 0 | unidad del recurso por m² | data/ | Dosis normal del recurso (B: ecology, compost: 1 unidad por 4 m² = 0,25) |
| dosis_max_frac | float | 1–4 | — | data/ | Tope de dosis por aplicación, en veces `dosis_ref` |
| efecto_mo_pct | float | 0–3 | puntos de % | data/ | Subida de materia orgánica con una dosis de referencia en un suelo con MO = 0 |
| efecto_ph | float | −1–1 | puntos de pH | data/ | Cambio de pH con una dosis de referencia (la ceniza lo sube) |

**Rango de salida:** `cantidad_aplicada` de 0 a `dosis_max_frac × área × dosis_ref`, siempre ≤ `cantidad`. La subida de materia orgánica se frena al acercarse a `mo_max_pct` (no sube más allá), así que aplicar enmienda a un suelo ya rico casi no hace nada; el pH no se frena y se puede pasar de la franja buena (consecuencia buscada, D34). El cambio se reparte igual (en puntos) entre los estratos con suelo de la capa activa.
**Ejemplo:** compost (`efecto_mo_pct` 0,6, `dosis_ref` 0,25 por m²) en un sitio de 10 m² con MO = 1: se piden 1,25 unidades, `dosis_frac` = 1,25/(10 × 0,25) = 0,5, `cantidad_aplicada` 1,25, MO' = 1 + 0,6 × 0,5 × (1 − 1/12) = 1,275 (la salud sube de 25 a 31,9). Si se piden 20 unidades con `dosis_max_frac` 2: `dosis_frac` 2, se aplican 5 y las otras 15 no se consumen.
**Calibración (objetivo de B: agriculture, «Enmiendas al suelo»):** en un suelo con MO en torno a 1 % y a la pendiente de F2 (1 punto de salud = 0,04 puntos de MO), una dosis de referencia de compost sube la salud unos 10–20 puntos, el humus 20–30, el estiércol compostado 12–15, la ceniza 4–6 y el polvo de hueso 5 (Parámetros).

### F5. Retorno del pH

La fórmula se define como:

`pH' = ph_base + (pH − ph_base) × exp(−k_retorno_ph × días_naturales)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| ph_base | float | `ph_min`–`ph_max` | — | data/ | pH natural del sustrato del estrato |
| k_retorno_ph | float | 0–0,02 | 1/día natural | data/ | Velocidad con la que el pH vuelve a su base (tamponamiento del suelo) |

**Rango de salida:** entre `pH` y `ph_base`, sin sobrepasar la base. Con `k_retorno_ph` = 0, el pH no vuelve nunca (una enmienda dura para siempre). Se usa la solución exacta del depósito lineal, que no oscila con ningún `factor_calendario`.
**Ejemplo:** ceniza que dejó pH 8,1 sobre una base de 7,8, tras 100 días naturales con `k_retorno_ph` 0,002: 7,8 + 0,3 × e^(−0,2) = 8,05. A los 700 días: 7,87.

## Casos límite

- **Si el sitio es roca, o la capa activa no tiene tierra con suelo:** no hay `MO` ni `pH`; la salud es 0 y la capa fértil es falsa. Rechaza las enmiendas (regla 8).
- **Si el relleno con suelo queda por debajo de `espesor_capa_m`:** conserva sus valores, pero el sitio no tiene capa fértil hasta completarla (regla 5). Un relleno sin suelo encima la entierra: vuelve a no tener capa fértil.
- **Si se excava la capa fértil:** la tierra con suelo sale con sus `mo_pct` y `ph` y la columna queda con el fondo, sin suelo. El sitio pierde capa fértil y su salud pasa a 0. El suelo no se crea: rellenar con tierra sin suelo no lo devuelve (regla 9).
- **Si se rellena con tierra con suelo de varios orígenes:** cada estrato conserva sus valores; los lotes que se juntan en el mismo almacén o carga se mezclan por media ponderada (recursos, F1). La materia orgánica total se conserva.
- **Si MO = `mo_max_pct`:** F3 no sube más (el aporte se multiplica por 0) y F4 no sube más; solo baja por la mineralización.
- **Si MO = 0:** salud 0; F3 solo puede subir (la pérdida es proporcional a MO).
- **Si el sitio está bajo agua visible (Con agua o Inundado):** `MO` y `pH` no cambian ese día y se rechazan enmiendas; las tasas lentas no «se acumulan» para recuperarlas (no hay deuda). Al dejar de haber agua, sigue desde donde estaba.
- **Si H = 0:** no hay mineralización (F3); la salud no cambia por la humedad, que solo afecta al ritmo.
- **Si una enmienda pide más de `dosis_max_frac`:** se aplica el tope y se consume solo eso (F4). Aplicar enmienda repetidas veces en el mismo día se resuelve en el orden de la clave canónica de los comandos (→ ADR) y cada aplicación ve el valor que dejó la anterior.
- **Si se aplica ceniza hasta superar `ph_optimo_max`:** la salud baja por f_ph. Es el efecto de pasarse; no hay aviso. El pH vuelve a su base despacio (F5).
- **Si se aplica una enmienda a un suelo con MO = `mo_optima_pct` o más:** la salud no sube (F2); el efecto sobre `MO` sigue frenado por F4. El jugador puede malgastar recursos: es su decisión.
- **Si el aporte de vegetación es negativo (cultivo que extrae):** F3 resta; `MO` nunca baja de 0 (`clamp`).
- **Si vegetación publica aporte en un sitio sin tierra con suelo en su capa activa, o con agua visible:** no se aplica y no se acumula (regla 7; simplificación declarada). No se crea suelo.
- **Si llegan dos cambios de columna y una enmienda en el mismo paso:** primero los cambios de columna (clave canónica de terraformación), después las enmiendas (clave canónica de los comandos), y el paso diario recalcula con el resultado. No depende del orden de llegada.
- **Si un mod añade un sustrato de tierra sin `ph_base`, `mo_inicial_pct` o alguna propiedad hidráulica:** la validación de datos lo rechaza al arrancar, con un mensaje que nombra el sustrato y la propiedad. Un sustrato de tipo roca solo necesita las hidráulicas.
- **Si un mod añade un recurso de enmienda sin ficha:** el recurso no es aplicable; la validación avisa de la etiqueta sin ficha.
- **Si la partida está en pausa o va a otra velocidad:** en pausa no avanza nada; mismo resultado a cualquier velocidad en el mismo equipo (regla 14).
- **Si un mod cambia los parámetros:** el suelo cambia, y el guardado registra el mod (CLAUDE.md).

## Dependencias

**Suelo depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (aprobada) | Fuerte | Columna de estratos con marca de suelo, catálogo de sustratos y su propiedad `tipo` (regla 6) | — |
| mundo/terraformacion (aprobada) | Fuerte | Cambios de columna; regla 6 (suelo viaja con la tierra, capa fértil) | — |
| agua/hidrologia (aprobada) | Fuerte | Humedad del suelo y estado Con agua o Inundado por sitio, cerrados en la fase 3 | — |
| ecologia/vegetacion (borrador) | Fuerte | Cobertura y aporte de materia orgánica en kg por celda y paso (el total) por sitio (cierre del día anterior); misma cobertura que usan hidrología y clima (regla 15) | Contrato provisional entre borradores hasta que vegetación se apruebe |
| partida/tiempo (aprobado) | Fuerte | Cambio de día, `factor_calendario`, clases de procesos (regla 4) y fases del paso (regla 12) | — |
| produccion/recursos-y-materiales (aprobada) | Débil | Recursos con etiqueta `enmienda`; atributos continuos de la tierra (regla 4, F1) | — |
| produccion/procesos-y-subproductos | Débil | Compost, humus y estiércol maduro como enmiendas; efecto de los residuos acumulados (D33) | Aprobada: `compost` (compostar) y `ceniza`; los aplica la tarea `abonar` de `agricultura/cultivos` con `AplicarEnmienda` |

**Dependen de suelo:** agua/hidrologia (las propiedades hidráulicas, que ya cita como provisionales), ecologia/vegetacion (salud, `MO`, `pH`, capa fértil), agricultura/cultivos y agricultura/ganaderia (salud; su aporte vuelve a suelo), agua/riego (según el mapa de sistemas; suelo no define lo que riego lee de hidrología), ecologia/estado-ecologico (parámetros por zona derivados de la salud y la humedad), interfaz/capas-de-informacion (la capa de suelo), mundo/terraformacion y produccion/recursos-y-materiales (los atributos de la tierra con suelo), produccion/procesos-y-subproductos (la ficha de enmienda), y mundo/clima (débil: sin lectura en el MVP). Hidrología, generación, terraformación y recursos ya nombran a suelo; los demás tendrán que hacerlo.

## Parámetros (van a data/)

La carpeta `data/suelo/` o el lugar de las propiedades por sustrato (en la ficha del sustrato de generación o en un archivo propio de suelo con el ID del sustrato) lo decide el ADR de datos; esta especificación solo fija los nombres, unidades y rangos. Las tasas lentas son por día natural.

La validación de datos al arrancar comprueba el rango de cada parámetro, que todo sustrato de `tipo` = `tierra` tenga las propiedades hidráulicas y las químicas y que uno de `tipo` = `roca` tenga las hidráulicas, y estas restricciones: `ph_limite_min` < `ph_optimo_min` ≤ `ph_optimo_max` < `ph_limite_max`; `ph_min` ≤ `ph_limite_min` y `ph_limite_max` ≤ `ph_max`; `mo_optima_pct` ≤ `mo_max_pct`; `mo_inicial_pct` ≤ `mo_max_pct`; `retencion_mm_por_m` × `espesor_capa_m` ≥ 5 mm (de hidrología); y que toda enmienda con la etiqueta activa tenga `dosis_ref` > 0 (la `ceniza`, la única del MVP, la tiene: 0,25 por m²; pregunta 18). Un valor fuera de rango se rechaza, no se recorta, con un mensaje que nombra el parámetro.

**Propiedades hidráulicas por sustrato.** Valores de hidrología adoptados tal cual (calibrados con hidrología, que los recalibra tras el spike R-04, su regla 17). Pasan de «provisional, de suelo» a «de suelo».

| Parámetro | Valor inicial propuesto (grava / arena / limo / arcilla / roca) | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `k_infiltracion_mm_dia` | 500 / 300 / 50 / 10 / 1 | 1–1000 | Nada escurre | Todo escurre | Hidrología F2 |
| `retencion_mm_por_m` | 40 / 60 / 180 / 200 / 5 | 5–300 | La humedad no baja nunca | Se seca en un día | Hidrología F3 |
| `k_percolacion_mm_dia` | 20 / 15 / 5 / 1 / 0,5 | 0,1–200 | El cauce se pierde por su lecho | El acuífero no se recarga | Hidrología F3 |
| `k_lateral_mm_dia` | 10 / 10 / 10 / 5 / 0 | 0–50 | El riego deja de hacer falta | Solo se humedece el borde del agua | Hidrología F7 |
| `humedad_campo_pct` | 50 / 50 / 50 / 50 / 50 | 20–90 | Casi nunca percola | Percola hasta secarse | Hidrología F3 (por sustrato desde 2026-11-27, pregunta 12; con 50 en todos no cambia el comportamiento) |

**Propiedades químicas por sustrato** (propuestas para un mediterráneo semiárido sobre materiales calcáreos).

| Parámetro | Valor inicial propuesto (grava / arena / limo / arcilla) | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `ph_base` | 7,8 / 7,2 / 7,5 / 7,6 | 4–9,5 | Suelo alcalino: la ceniza lo pasa pronto de la franja buena | Suelo ácido: sin sentido en este valle | F2, F5 |
| `mo_inicial_pct` | 0,1 / 0,3 / 0,8 / 1,0 | 0–`mo_max_pct` | El erial arranca fértil (D10) | Sin vida al empezar | F2, F3, regla 3 |

**Globales de suelo.**

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `mo_max_pct` | 12 | 5–25 | Fertilidad sin tope | El suelo no puede ser rico | F3, F4 |
| `mo_optima_pct` | 4 | 0,5–`mo_max_pct` | Salud casi siempre baja | Salud 100 con cualquier cosa | F2 |
| `ph_optimo_min` / `ph_optimo_max` | 6 / 8 | 5–9 | Franja demasiado ancha | Solo el pH ideal rinde | F2 |
| `ph_limite_min` / `ph_limite_max` | 4,5 / 9,5 | 3,5–10 | Un pH extremo no penaliza | Penaliza casi siempre | F2 |
| `ph_min` / `ph_max` (límites físicos del dato) | 3,5 / 10 | — | — | — | F4, rango del atributo `ph` |
| `k_mineralizacion` | 0,00005 | 0–0,0005 | El suelo no guarda materia orgánica y el soto se empobrece (con 0,0004 el aporte realista de vegetación no la compensaba) | La materia orgánica no se pierde nunca | F3; hojarasca y `factor_aporte_fijadora` de vegetación (CA-11d) |
| `k_desnudo` | 1 | 0–3 | El suelo desnudo se agota en meses | Dejar el suelo pelado no cuesta | F3 |
| `k_retorno_ph` | 0,002 | 0–0,02 | Las enmiendas de pH no duran | Duran para siempre | F5 |
| `densidad_suelo_kg_m3` | 1300 | 800–1800 | La materia orgánica de la vegetación pesa poco en el %: plantar casi no mejora el suelo | La vegetación enriquece de golpe | F3 (conversión del aporte) |
| `dosis_max_frac` | 2 | 1–4 | Se tira todo el stock en un sitio | Hay que aplicar muchas veces | F4 |

**Fichas de enmienda** (propuestas; convertidas de B: agriculture «Enmiendas al suelo», a 1 punto de salud = 0,04 puntos de MO; los recursos no existentes en el MVP son contenido de `procesos-y-subproductos`). En el MVP llevan la etiqueta `enmienda` la `ceniza` (decisión del usuario, 2026-11-27, pregunta 5) y el `compost` (cambio admin 2026-11-30, `procesos-y-subproductos`). La unidad de cada recurso y la `dosis_ref` definitiva de los demás dependen de esa especificación (pregunta 6, decidida: valores de B: agriculture traducidos a materia orgánica; contrato provisional con procesos).

| Enmienda (recurso) | `efecto_mo_pct` | `efecto_ph` | `dosis_ref` | Origen |
|---|---|---|---|---|
| `compost` | 0,6 | 0 | 0,25 por m² (B: 1 unidad por 4 m²) | Compostar (`procesos-y-subproductos`, MVP; cambio admin 2026-11-30). Recurso del MVP en m³ (masa 800 kg/m³) con etiqueta `enmienda`; nace como montón junto a la `compostera` y se aplica desde un almacenamiento (`pila_exterior`), con el esquema de la `ceniza`. Sin sumidero hasta que suelo lo aplique |
| `humus` | 1,0 | 0 | 0,25 por m² | Vermicultura (tecnología media) |
| `estiercol_compostado` | 0,55 | 0 | 0,25 por m² | Compostaje de estiércol |
| `estiercol` (fresco) | 0,26 | 0 | por fijar | Ganadería (maduración: procesos) |
| `ceniza` | 0,2 | +0,3 | **0,25 por m² (provisional; decisión del usuario, 2026-11-27, pregunta 18)** | Hornos y cocina; recurso del MVP (`colonos/necesidades`). Se calibra con el soak y con lo que `colonos/necesidades` fije de cuánta ceniza deja la leña |
| `polvo_hueso` | 0,2 | 0 | por fijar | Procesado de huesos |

Todos estos valores se ajustan con el soak y con las especificaciones de vegetación y cultivos. El modder puede añadir sustratos y enmiendas con sus fichas (datos, no lógica).

## Requisitos visuales y sonoros

El jugador lee el suelo en el suelo (principio transversal). Mientras se use greybox y Kenney, lo que debe leerse es:

- **Salud y materia orgánica del suelo:** el tono del suelo va de claro y polvoriento (MO baja) a oscuro y granuloso (MO alta), mezclado con el color del sustrato. La señal **sin color** es la textura: polvo suelto y fino en el suelo pobre, grumos y rastros de materia orgánica en el rico. La fija el art-director; la hace el godot-shaders-specialist.
- **Sin capa fértil:** el sustrato de debajo se ve tal cual (grava, arena, arcilla o roca), sin mezcla de tierra oscura.
- **Con agua:** hidrología manda en el aspecto del suelo húmedo y mojado (su señal, gradiente según H); suelo no la duplica. Suelo oscurece, hidrología moja.
- **pH:** no se ve en el mundo. Se ve en lo que crece (vegetación) y en la capa de suelo. Una enmienda recién aplicada deja una marca visible en la obra del colono mientras dura la acción, no una marca persistente (principio transversal: las marcas de trabajo son de la obra).
- **Qué necesita la vista:** por sitio, `MO` (para el tono), capa fértil y sustrato; el tono se interpola entre pasos (→ ADR). `pH` y salud solo para la capa y la consulta.
- **Presupuesto de render:** una textura de datos por sitio (MO y capa fértil), actualizada por paso diario: barato. → ADR (rejilla del terreno).
- **Sonido:** no aplica al estado. Aplicar una enmienda suena como un gesto del colono (palear, esparcir); lo especifica el sound-designer cuando exista el trabajo en zonas.

## Requisitos de interfaz

- **Capa de suelo** (de `interfaz/capas-de-informacion`, MVP «agua y suelo»; B: water, «Overlay hídrico», sentido análogo): materia orgánica, salud (0–100), pH, humedad, capa fértil y sustrato. No depende solo del color: al pasar el cursor se ven los valores. Los parámetros por zona (D3) son una consulta, no el juego.
- **Consulta de un sitio:** sustrato de la capa activa, capa fértil sí o no, `MO`, `pH`, salud, humedad y sus últimos aportes.
- **Acciones del jugador:** ninguna directa sobre el suelo. Las enmiendas las aplican los colonos al ejecutar el trabajo de las zonas (agricultura, jardín); la política (qué enmienda y dónde) es de zonas y agricultura (pilar 2).
- **Avisos:** ninguno (regla 13).

📌 Interfaz: el ux-designer debe especificar la capa de suelo y la consulta en `docs/10-sistemas/interfaz/` antes de las historias.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| agua/hidrologia (aprobada) | Humedad del suelo y estado Con agua o Inundado (reglas 8 y 14; F3); capa activa y `espesor_capa_m` (regla 7); propiedades hidráulicas provisionales y su tabla de Parámetros (F2, F3, F7); orden de la fase 3 (F0) | Reglas 2, 6, 7, 11 y 12; F3; Parámetros |
| mundo/terraformacion (aprobada) | Columna de estratos y suelo (regla 6); capa fértil con `espesor_capa_m`; suelo viaja con la tierra | Reglas 3, 5 y 9; F1; Casos límite |
| mundo/generacion-del-mapa (aprobada) | Columna con marca de suelo y catálogo de sustratos con `tipo` (regla 6); «mundo/suelo deriva la fertilidad del sustrato y de la marca de suelo» | Reglas 1 y 2; Parámetros |
| mundo/clima (aprobada) | Regla 11: cobertura con agua visible = 0; misma cobertura que hidrología | Regla 7; F3 |
| produccion/recursos-y-materiales (aprobada) | Regla 4 (atributos continuos de la tierra) y F1 (mezcla); etiqueta `enmienda` (regla 5); `ceniza` y `residuos_vegetales` del catálogo | Reglas 8 y 9; F1, F4 |
| partida/tiempo (aprobado) | Clases de procesos (regla 4), fases del paso (regla 12), `factor_calendario` (F2), primer día parcial (regla 3) | Reglas 7, 8 y 14; F3, F5 |
| ecologia/vegetacion (borrador) | Cobertura y aporte de materia orgánica por sitio (kg por celda y paso, el total); fertilidad = salud | Reglas 6, 7 y 15; F2, F3 |
| agricultura/cultivos, agricultura/ganaderia (sin especificación) | Aporte, extracción y rotación; efectos de la salud | Reglas 7 y 12 |

## Pendiente de arquitectura (→ ADR)

- **Almacenamiento del estado:** `mo_pct` y `ph` por estrato con suelo o por columna, con la media de F1 al leer; rejilla de capas del terreno compartida con agua (paquete, `rejilla-del-terreno.md`); guardado del estado del suelo.
- **Integración de las tasas lentas** de F3 y F5 con `factor_calendario` (solución exacta o subpasos), de acuerdo con el ADR de `partida/tiempo` (regla 4).
- **Orden del paso diario de suelo** dentro de la fase 3 y cómo se reúne con el de hidrología, vegetación y cultivos (orden parcial declarado por cada sistema, `partida/tiempo`, regla 12).
- **Datos:** dónde viven las propiedades por sustrato (ficha del sustrato compartida o archivo de suelo) y las fichas de enmienda; validación al arrancar; mods de datos.
- **Cantidades de las enmiendas y de `mo_pct`:** exactitud y tipo numérico, junto con las cantidades exactas de recursos (recursos, F1 y «Exactitud»).
- **Comandos:** `AplicarEnmienda` con clave canónica y respuesta de la cantidad realmente aplicada.
- **Coste:** actualización diaria de todo el mapa con capa fértil; activación dispersa por zonas coherente con hidrología.
- **Viabilidad con Godot 4.7:** no comprobada contra la documentación de Godot; es simulación pura (`src/Simulation`), sin Godot.

## Preguntas abiertas

Cerrada, **decisión del usuario, 2026-11-30** (revisión cruzada, D-A4/E-A7): las enmiendas (compost y ceniza, desde la pila local) las aplica en el MVP la tarea `abonar` de la zona `cultivo` (`agricultura/cultivos`, `horas_abonar_m2` = 0,02 provisional); el comando de la regla 8 no cambia.

**Las 13 preguntas de la redacción y las 5 de la revisión (14 a 16, 18 y 19) y la 17 están resueltas por el usuario el 2026-11-27, con la opción recomendada en todas; no queda ninguna abierta** (se conservan numeradas porque otros documentos las citan). El texto de cada una queda como registro de las opciones; la decisión está aplicada en las reglas. Resumen:
1. Suelo guarda la materia orgánica; vegetación, cultivos y ganado publican el aporte (kg por celda y paso, el total; regla 15 y pregunta 15).
2. Dos propiedades, `mo_pct` y `ph`; sin nutrientes explícitos; las fijadoras actúan por más aporte.
3. Sin efecto hidráulico de la materia orgánica ni de la compactación en el MVP.
4. **Sin erosión en el MVP**; el suelo desnudo se empobrece por mineralización. El ejemplo del pilar 1 «talar la ladera sube la erosión» queda sin soporte en el MVP y sigue siendo deseable más adelante.
5. Dos atributos continuos, `mo_pct` y `ph`, con media aritmética del pH; propagar a recursos (un solo atributo `suelo` pasa a dos); la etiqueta `enmienda` va a la ceniza.
6. Fichas de enmienda y `dosis_ref` como están; las unidades de los recursos aún inexistentes son contrato provisional con `procesos-y-subproductos`.
7. Un montón de ceniza o de residuo vegetal aplica su enmienda de forma pasiva y lenta al suelo bajo él con la misma ficha (suelo pone el efecto; procesos, la tasa). **Provisional**: depende de `procesos-y-subproductos`, sin especificar.
8. Sin temperatura en la mineralización.
9. Orden de la fase 3: hidrología → suelo → vegetación → cultivos; propagar a `partida/tiempo`.
10. MO y pH iniciales uniformes por sustrato, sin bonus cerca del agua.
11. Valores de calibración como propuestas, a calibrar con el soak y con vegetación (ver nota de F3 sobre la magnitud del aporte).
12. Suelo adopta las propiedades hidráulicas de hidrología; `humedad_campo_pct` por sustrato (50 en todos).
13. Sin biomas en suelo; una etiqueta de bioma sería de `ecologia/estado-ecologico`.

Decisiones tomadas tras la primera `/design-review` (2026-11-27), con la opción recomendada en las tres, más las que vienen de la revisión de vegetación:
14. **Resuelta (usuario, 2026-11-27, tras la primera revisión): reparto del aporte cuando el suelo ocupa solo parte de la capa activa** (F3). El aporte en kg se convierte con la masa de los estratos con suelo de la capa activa (`e_suelo`), de modo que se conserva. Descartada: usar la masa de la capa activa entera (diluía el aporte).
15. **Resuelta (usuario, 2026-11-27, tras la primera revisión de vegetación; decisión 4a): unidad del aporte** (regla 7, S2). El contrato publica **kg por celda y paso, el total**, no una tasa por día natural: suelo lo suma sin multiplicarlo por días. Evita que el desfase entre el Δ de vegetación y el de suelo cree un 33 % de masa entre el día 1 y el día 2. Descartada: publicar también el Δ.
16. **Resuelta (usuario, 2026-11-27, tras la primera revisión de vegetación; decisión 2a): `k_mineralizacion` y `factor_aporte_fijadora`.** `k_mineralizacion` baja de 0,0004 a 0,00005 (rango 0–0,0005) y el `factor_aporte_fijadora` de vegetación amplía su rango (1–10, valor inicial 3). Se calibran juntos con el criterio conjunto de soak CA-11d. Descartadas: subir la hojarasca; dejarlo al soak.
17. **Resuelta (usuario, 2026-11-27): ritmo de recuperación del suelo, opción (a).** Se mantiene el aporte realista; el objetivo de pasar de erial a fértil en unos 10 años solo vale con enmiendas, y con vegetación sola tarda décadas. **Consecuencia:** en el MVP la única enmienda es la ceniza, así que el suelo mejora despacio hasta que lleguen el compost y los procesos (`procesos-y-subproductos`). Descartadas (b) y (c). Texto original de la pregunta, como registro: con el aporte realista de vegetación (unos 0,4 kg por m² y año bajo copa) y `k_mineralizacion` 0,00005, el erial tarda **décadas** en ser fértil con vegetación sola (≈ 1,55 % de MO tras 40 años con cobertura plena, salud ≈ 39), no los unos 10 años del objetivo de la pregunta 11; con compost cada 2 años sí se llega a salud > 70 en 10 años (CA-11b). Opciones: (a) mantener lo realista: el objetivo de 10 años pasa a valer solo con enmiendas, y con vegetación sola son décadas; (b) subir el aporte efectivo (hojarasca, `factor_aporte_fijadora` hasta 10) hasta acercarse a 10 años, con un aporte poco realista; (c) bajar `densidad_suelo_kg_m3` o `espesor_capa_m` efectivo para el cálculo. No se elige aquí.
18. **Resuelta (usuario, 2026-11-27, tras la primera revisión): `dosis_ref` de la ceniza.** 0,25 por m² provisional, como el compost, a calibrar con el soak y con lo que `colonos/necesidades` fije. Descartadas: esperar a necesidades; quitar la etiqueta `enmienda` a la ceniza.
19. **Resuelta (usuario, 2026-11-27, tras la primera revisión): rango de `aporte`.** El de % queda como **derivado** (−0,01–0,05 % por paso) y el de kg baja al realista de vegetación (−2–10 por celda y paso). Descartadas: quitar el rango de % o subirlo a −0,03–0,25.

1. **Resuelta (usuario, 2026-11-27): dueño de la materia orgánica** (reglas 3 y 7; mapa de sistemas, ciclo 3). El mapa dice que «la vegetación publica cobertura y materia orgánica; suelo y clima solo la leen». Este borrador lo interpreta así: **suelo guarda la materia orgánica** (el stock, R-05: propiedad inicial del suelo) y **vegetación, cultivos y ganado publican el aporte diario** (flujo, puede ser negativo). La alternativa: que vegetación guarde la materia orgánica y suelo solo la lea. Recomendación: la primera, porque la materia orgánica viaja con la tierra al excavar (terraformación, regla 6) y eso solo lo puede hacer quien guarda el stock.
2. **Resuelta (usuario, 2026-11-27): qué propiedades guarda el suelo** (reglas 3 y 6). El borrador guarda `mo_pct` y `ph` (las de R-05) y deriva la salud (0–100, D3). Opciones: (a) esas dos (recomendado); (b) añadir un nutriente explícito (nitrógeno), que da sentido a las fijadoras y a la rotación, a costa de otra propiedad por estrato y otra fórmula. B: ecology lleva NPK a «salud del suelo» y la fija a futuro. Con (a), las fijadoras actúan con un aporte de materia orgánica mayor (vegetación) y la rotación y el monocultivo, con el aporte negativo o positivo de cultivos.
3. **Resuelta (usuario, 2026-11-27): efecto hidráulico de la materia orgánica y la compactación** (regla 11). El borrador no los incluye en el MVP: la hidráulica es fija por sustrato y la vegetación afecta al agua por `mejora_veg` y `sombra_veg`. Opciones: (a) no en el MVP, aplazar a la Vertical slice con ganadería (recomendado); (b) una retención y una infiltración efectivas con la materia orgánica en hidrología F2 y F3, lo que exige `/propagate-design-change` sobre hidrología (aprobada) y complica su invariante de la regla 17.
4. **Resuelta (usuario, 2026-11-27): erosión** (regla 12). Hidrología no erosiona en el MVP (2026-11-21). El pilar 1 usa como ejemplo «talar la ladera sube la erosión justo debajo». Opciones: (a) sin erosión en el MVP, y el suelo desnudo solo se empobrece por mineralización (recomendado: F3 ya lo hace con `k_desnudo`); (b) un lavado de materia orgánica del suelo desnudo en pendiente, que sería una erosión simplificada sin transporte de sedimento. No se toca la hidrología aprobada.
5. **Resuelta (usuario, 2026-11-27): mezcla del pH y atributos de la tierra** (reglas 3 y 9; F1). La tierra con suelo lleva dos atributos continuos, `mo_pct` y `ph`, y recursos los mezcla con la media ponderada. El pH es logarítmico; la media aritmética es una aproximación. Además, recursos habla de un solo «atributo `suelo`» (Interacción, `produccion/recursos-y-materiales`): hay que actualizarlo a dos atributos. Propuesta: aceptar la aproximación y propagar el cambio a recursos.
6. **Resuelta (usuario, 2026-11-27): unidades y fichas de las enmiendas** (regla 8; F4 y Parámetros). La `dosis_ref` está en «unidad del recurso por m²» porque los recursos compost, humus, estiércol y polvo de hueso no existen en el MVP y sus unidades las fijará `produccion/procesos-y-subproductos`. Los valores salen de B: agriculture traducidos a materia orgánica (1 punto de salud = 0,04 puntos de MO); la maduración del estiércol fresco y la humedad del compost quedan fuera.
7. **Resuelta (usuario, 2026-11-27; contrato provisional con procesos): residuos acumulados bajo un montón** (regla 8; D33). D33 dice que los residuos no recogidos tienen efectos sobre el suelo, y recursos y mapa lo asignan a `procesos-y-subproductos`. Propuesta: un montón de ceniza o de residuo vegetal aplica su enmienda de forma pasiva y lenta al suelo bajo él, con la misma ficha de enmienda (suelo pone el efecto; procesos, la tasa). Hay que decidir si el suelo bajo un montón se enriquece, se empobrece o se contamina (D32: no hay contaminación global; sí efectos locales).
8. **Resuelta (usuario, 2026-11-27): temperatura en la mineralización** (regla 7; F3). El borrador no usa la temperatura local de clima: la mineralización depende solo de la humedad y de la cobertura. Opciones: (a) no en el MVP (recomendado); (b) factor de temperatura, que añade una lectura de clima (el mapa ya cuenta a suelo entre los consumidores de la temperatura local).
9. **Resuelta (usuario, 2026-11-27): orden del paso diario** (Estados y transiciones). Propuesta: hidrología → suelo → vegetación → cultivos, con la lectura de vegetación a suelo con un día de retraso. Hay que declararlo en `partida/tiempo` (regla 12), que reúne el orden parcial de cada sistema.
10. **Resuelta (usuario, 2026-11-27): materia orgánica y pH iniciales** (regla 2; Parámetros). El borrador los da por sustrato (`mo_inicial_pct`, `ph_base`): el erial empieza con salud entre 2,5 (grava) y 25 (arcilla), y las orillas del antiguo río (D10) lo mejoran por la vegetación inicial, no por un bonus del suelo. Opciones: (a) uniforme por sustrato (recomendado, sin bonus); (b) un bonus de materia orgánica cerca del agua o de la charca inicial, que habría que colocar en generación.
11. **Resuelta (usuario, 2026-11-27): valores de calibración.** `mo_optima_pct`, `k_mineralizacion`, `k_desnudo`, `aporte_mo_pct_dia`, los efectos de las enmiendas y las franjas de pH son propuestas. Se calibran con vegetación y cultivos (cuánta salud necesitan, cuántos años debe tardar el erial en ser fértil) y con el soak. Objetivo de partida: del erial (salud ≈ 20) a fértil (salud ≈ 70+) en unos 10 años de juego con vegetación y compost; sin vegetación y sin enmiendas, que no llegue a ser fértil.
12. **Resuelta (usuario, 2026-11-27): propiedades hidráulicas.** Suelo adopta los valores de hidrología tal cual, y pasa `humedad_campo_pct` de un valor global a uno por sustrato (con 50 en todos, sin cambio de comportamiento). Si se acepta, hidrología marca «provisional, de suelo» como «de suelo» (propagación menor, F3). Si se quiere que `humedad_campo_pct` siga global, se quita de la ficha del sustrato.
13. **Resuelta (usuario, 2026-11-27): bioma.** La cadena «agua → humedad → bioma → vegetación» (B: water) nombra un bioma que cambia (erial, fértil, ribera). El borrador no define biomas en suelo: la viabilidad de cada especie la decide vegetación con la humedad, la salud, el pH y la capa fértil. Si se quiere una etiqueta de bioma, es de `ecologia/estado-ecologico`.
