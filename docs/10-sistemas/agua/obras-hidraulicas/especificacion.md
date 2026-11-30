---
titulo: Obras hidráulicas
sistema: agua/obras-hidraulicas
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/20-arquitectura/agua-nucleo.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/agua/riego/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/construccion/obras/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
---

# Obras hidráulicas

## Resumen

Lo que la colonia construye para **conducir, regular, extraer y elevar** el agua sin cambiar la forma de las celdas del terreno: **acequias** (canales de 0,5–1 m en las caras de las celdas, D7 del ADR-0001), **compuertas** que las abren o cierran, **pozos** que sacan agua del acuífero y **shadufs** que suben agua a mano a una cota más alta, con el trabajo de un colono. No tienen física propia: cada obra le da a hidrología un dato (un canal en una cara, una extracción) y el agua responde con sus reglas. Los diques y las presas **no** son obras hidráulicas: son muros y rellenos de `mundo/terraformacion`. Cisternas, norias, bombas y tuberías quedan aplazadas (pregunta 1).

> **Referencia rápida** — Capa: `Funcionalidad` · Prioridad: `MVP` (acequia, compuerta, pozo y shaduf) · Depende de: `agua/hidrologia, mundo/terraformacion, construccion/obras, partida/tiempo` · Dependen de él: `agua/riego, colonos/necesidades, interfaz/herramientas-de-trazado, produccion/mineria (desagüe, aplazado)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §4 Terreno y agua: canales, diques, pozos y cisternas; el agua sigue la gravedad y nada sube sin infraestructura; las herramientas de trazado de canales son parte fundamental del juego.
- B: water, «Canales y Acequias», «Embalses y Diques», «Pozos», «Norias y Shadufs», «Cisternas», «Tuberías» (cobertura al final, en «Referencias cruzadas»).
- ADR-0001 (aprobado): D3 (obstáculos de cota elevada), D4 (agua en enteros de 0,1 L), D7 (acequias de 0,5–1 m como canal en las caras), D16; `agua-nucleo.md` §6 (canal de cara) y §8 (`ChannelEdits`).
- `agua/hidrología`, reglas 1, 12 y 15 y F5: la gravedad, las extracciones y aportes, y los pozos aplazados a este documento (W9 a).

## Visión general

El jugador traza una acequia desde el río (o desde un pozo, o desde un shaduf) hasta donde quiere el agua. Los colonos la excavan por tramos (`construccion/obras`); al terminar cada tramo, hidrología recibe el canal de esas caras y el agua que haya en la celda de arranque, si su superficie queda por encima de la solera, empieza a entrar sola. Una compuerta sobre una cara deja pasar todo, la mitad o nada. Un pozo, excavado hasta el agua del subsuelo, deja que los colonos saquen agua del acuífero sin que haya río; si hay demasiados pozos en un tramo, lo vacían. Un shaduf sube agua a mano del río a una acequia más alta, y cada metro que sube cuesta más trabajo.

**Frontera con los vecinos** (decisión de esta especificación; las alternativas, en las preguntas):

| Qué | Dueño | Aquí |
|---|---|---|
| La física del agua: caudal, lámina, infiltración, acuífero, crecidas | `agua/hidrologia` y el solver (ADR-0001) | Solo se le dan canales de cara y extracciones; no se calcula el caudal |
| El relieve: celdas más bajas o más altas, muros, rellenos, zanjas de **2 m o más** | `mundo/terraformacion` | Un dique, una presa, un bancal o un canal de 2 m o más es terraformación; aquí no hay tipo «dique» |
| Qué canal estrecho (< 2 m, menos que la celda) hay en cada cara, con su solera, y compuertas, pozos y shadufs | **esta especificación** | — |
| Cómo se ejecuta la construcción: tramos, colonos, material, orden | `construccion/obras` | Se usa su contrato sin cambiarlo |
| Cómo llega el agua a los cultivos (a mano o por las acequias) | `agua/riego` | Las acequias y los pozos son su infraestructura; el riego no es un objeto |
| Beber y acarrear | `colonos/necesidades` | El pozo y el agua visible son sus fuentes |
| Pasarelas sobre una acequia | `logistica/caminos` | Sin drenaje: sin alcantarillas ni badenes (regla 10) |

Un **canal de 2 m o más** es una excavación de terraformación (zanja, sin marca, como cualquier terreno). Una **acequia** es siempre más estrecha que la celda (D7): subresolución, así que no baja la celda.

## Fantasía del jugador

Traza una línea tenue desde el arroyo hasta el borde del campo, los colonos abren la zanja tramo a tramo y, cuando cierran el último tramo junto al agua, esta entra sola y recorre el surco hasta el campo. Con una compuerta decide cuándo llega y con un pozo, el primer verano sin arroyo, sabe que aún hay agua bajo los pies. Sube agua con un shaduf al bancal alto y ve que cada colono solo da para un huerto: la escala de lo que se puede regar a mano es real.

Momento de referencia: el agua entra en la acequia al terminar el último tramo, sin que nadie la ordene (pilar 2).

## Diseño detallado
### Reglas

1. **Qué es una obra hidráulica.** Un objeto construido sobre el terreno que no cambia la cota de ninguna celda (excepto el pozo, que ocupa una celda). Cuatro tipos en el MVP, declarados en `data/` con sus parámetros e identificadores estables; el contenido de cada tipo es de datos, no de código (`CLAUDE.md`):
   - **Acequia:** una secuencia de caras de celda contiguas con canal.
   - **Compuerta:** un elemento sobre una cara de una acequia.
   - **Pozo:** una excavación vertical en una celda.
   - **Shaduf:** una máquina manual en la orilla, con una celda de toma y una de descarga.
   Los mods de datos pueden añadir tipos de acequia (ancho y profundidad) dentro de los rangos de validación; los de código usan comandos.

2. **El canal vive en las caras (ADR-0001 D7; `agua-nucleo.md` §6).** Cada cara de acequia tiene `ancho` (0,5 o 1 m, según el tipo) y `solera` (cota del fondo). La cota de ninguna celda cambia. El agua del canal es agua de las celdas: no hay almacén aparte. Hidrología recibe el canal como `ChannelEdits` en la fase 1 del paso siguiente al fin del tramo (hidrología, regla 15); no valida ni rechaza por el estado del agua.

3. **Trazado y solera (la herramienta, F1).** El jugador traza una línea de caras 4-conexas o en diagonal (`interfaz/herramientas-de-trazado`; cómo se resuelve la esquina en diagonal es del ADR, pendiente de S-7). Para cada cara, la herramienta propone una solera: desciende desde la celda de arranque con `pendiente_trazado_defecto` por metro y nunca sube (F1). El jugador puede cambiar la pendiente o fijar la solera de un punto. **Física, no reglas:** si el terreno sube, la solera sigue bajando y el corte es más profundo (más coste); si la solera queda por encima de la superficie del agua, el agua no entra; si baja con el terreno, va más rápido. La herramienta enseña el perfil mientras se traza (un cálculo de la herramienta, no una predicción del mundo) y nada más.
   - **Tope constructivo:** una acequia no se puede cavar más honda que `profundidad_max_acequia_m` por debajo del terreno. Es un límite de lo que un surco estrecho aguanta, no una protección: el tramo que lo supera no se puede trazar; el jugador lo evita con un túnel (fuera del MVP) o con una zanja ancha de terraformación.
   - **Ocupación:** una celda con una cara de acequia, o con un pozo o shaduf, queda **ocupada** (no se siembra ni se edifica en ella; las pasarelas sí la cruzan) y no se puede cambiar su columna de estratos mientras esté ocupada (se demuele antes: `construccion/obras`, regla 10). No se puede trazar por una celda con edificio ni con camino de tierra: el agua cruza un camino con una pasarela (`logistica/caminos`, sin drenaje).

4. **Excavación y material (pilar 3).** Cada tramo de acequia es un tramo de obra de tipo excavación: su volumen sale de F1. La tierra sacada **no desaparece**: se deposita como material suelto junto a la acequia, con la misma regla de `mundo/terraformacion` para la tierra de una excavación (su regla de destino del material). Las acequias no necesitan material de entrada. [PREGUNTA: aplicada la recomendada (a): el material excavado va a un montón suelto junto al tramo, como en una zanja de terraformación; alternativa (b): se ignora por ser un volumen mínimo (< 0,5 m³ por cara); alternativa (c): se levanta como bordo pequeño en la cota de la celda.]

5. **Bajo agua.** Un tramo de acequia en celdas con agua visible espera, como cualquier tramo de excavación (`construccion/obras`, regla 7; histéresis de hidrología). La obra se deshace con una demolición (obras, regla 10): la cara pierde el canal en el paso siguiente y la tierra no se recupera.

6. **Compuerta.** Va sobre una cara de acequia ya construida o a la vez que ella, y tiene tres aperturas en datos: cerrada (0), media y abierta (1). Cambiar la apertura es una **orden del jugador, instantánea, sin colono** (no es microgestión obligatoria: la compuerta nace abierta y la acequia funciona sin tocarla); entra en la fase 1 del paso siguiente. El ancho de canal efectivo de la cara es `ancho × apertura` (F2); con 0 cerrada, la cara no tiene canal. Una compuerta no mueve agua: solo cambia el ancho de un canal. Cada tramo de obra de una compuerta pide el material de su tipo en datos. Sin niveles automáticos de lanzamiento: abrir al llenarse un embalse sería una regla de comportamiento del agua que el agua no tiene (pilar 2). [PREGUNTA: aplicada la recomendada (a): apertura manual en tres posiciones; alternativas (b): solo abierta/cerrada; (c): compuerta con nivel de apertura automático por lámina de la cara de aguas arriba, aplazada.]

7. **Pozo.** Una excavación en una celda hasta una profundidad `profundidad_pozo_m` (en datos por tipo) con un tramo de excavación y otro de revestimiento. Al terminar, ofrece un **punto de toma**: los colonos (o `agua/riego`) retiran agua del acuífero del tramo de la celda con un comando de extracción al acuífero (F3). El pozo no genera flujo superficial: el agua extraída la lleva el que la saca.
   - **Pozo seco:** el nivel del agua del subsuelo es más bajo que el fondo del pozo cuando el acuífero de su tramo está por debajo de `nivel_pozo_seco_frac` de su capacidad (V/V_max). Hasta que el acuífero se recupere, no da agua. [PREGUNTA: aplicada la recomendada (a): nivel único por tramo, derivado de V/V_max y común a todos los pozos del tramo; alternativa (b): nivel freático por celda según la cota de la celda y la orilla del cauce (más fiel al terreno, requiere que hidrología lo publique); alternativa (c): profundidad al freático fijada en generación.]
   - **Tope por pozo:** un pozo manual saca como mucho `extraccion_max_pozo_m3_dia` por día natural (F3; la capacidad del cubo y la polea, no del acuífero).
   - **Acuífero compartido:** todos los pozos de un tramo retiran del mismo V. Nunca se retira más de lo que hay; si hay más pedidos que agua, se sirven por el orden fijo de pozos (identificador) y el resto no se sirve.
   - El que pide agua a un pozo es el que tiene el saldo de agua retirada (hidrología, regla 12; W11): el pozo es solo el punto de toma.

8. **Shaduf.** Máquina manual en una celda de orilla con una celda de **toma** (con lámina visible) y una de **descarga**, con una altura máxima de elevación en datos. Un colono con el puesto asignado traslada agua de la toma a la descarga con una extracción y un aporte en la misma celda de descarga (F4). El caudal sale del **trabajo**: la potencia que puede dar un colono, repartida entre los metros que sube el agua (F4), con el tope del cubo. Se opera con un puesto genérico de la zona de cultivo (`produccion/zonas` y `colonos/trabajo`), y el consumo de tiempo del colono es una actividad × k (regla 14). Un shaduf se une con una acequia colocando la descarga en la celda de arranque de la acequia: el agua sube a mano y baja por gravedad. Cuando la toma no tiene lámina visible, la descarga queda más alta que `altura_max_shaduf_m` o falta el operador, el shaduf no funciona (sin aviso propio).
   - **Física:** el agua sube solo a cambio de trabajo (hidrología, regla 1). La altura de elevación h es la diferencia entre la cota de la superficie del agua de la toma y la cota de vertido de la descarga (cota de su terreno más `altura_vertido_m`).

9. **Alcance de las acequias sobre el agua (qué ve la hidrología).** La acequia no reparte, no riega ni mide: lleva el agua porque la superficie libre de una celda queda por encima de la solera de la cara (el cálculo es del solver). El agua de la acequia infiltra en las celdas que la contienen y humedece de lado a sus vecinas con las reglas de hidrología (F2, F7); eso es el riego por gravedad (`agua/riego`). Aquí no se define ningún efecto del agua.

10. **Cruces con caminos.** No hay drenaje (`logistica/caminos`): no se construye acequia bajo un camino de tierra; el agua cruza bajo una **pasarela** y esta no es afectada por la acequia (hidrología, regla 15; el estado del tablero es de caminos).

11. **Sin mantenimiento ni sedimento en el MVP.** Las acequias no se colmatan: en el MVP el agua no erosiona ni deposita (hidrología, regla 18). La colmatación y su limpieza quedan aplazadas con la erosión. [PREGUNTA: aplicada la recomendada (a): sin mantenimiento; alternativa (b): colmatación por el caudal acumulado con una obra de limpieza (B: water, «Mantenimiento»), cuando exista el sedimento.]

12. **Dique y presa: terraformación, sin rotura en el MVP.** Un dique es un muro o un relleno (terraformación, reglas 9 a 11 y 14: se puede levantar bajo el agua); el agua lo rebasa por la coronación o rodea (ADR-0001 §7). Un embalse es lo que el agua hace detrás: no tiene identidad. El borrador pide rotura del dique (D12); sin erosión no hay mecanismo físico, así que se aplaza (regla 11). El jugador puede vaciar un embalse con una compuerta en una acequia bajo el muro (regla 13) o rebajando la coronación con terraformación. [PREGUNTA: aplicada la recomendada (a): dique sin rotura en el MVP; alternativa (b): rotura cuando la altura de la lámina supere la coronación más `margen_rotura_m` según el material del muro, con daño aguas abajo.]

13. **Desagüe de fondo.** Una acequia puede cruzar un muro de terraformación (conducto bajo el muro): la solera de las caras que cruzan el muro puede quedar bajo su coronación, y una compuerta en esa cara es la **toma de un embalse**. Solo con celdas de muro con la cota por encima de la solera: es un conducto cubierto. [PREGUNTA: aplicada la recomendada (a): conducto cubierto permitido, con el comportamiento que decida el solver para una cara con canal bajo una celda más alta (ADR); alternativa (b): sin conductos, la salida de un embalse solo por coronación.]

14. **Relojes y tiempo observable** (`partida/tiempo`, regla 4; hidrología, regla 17; decisión del usuario, 2026-11-30, opción C). El trabajo de los colonos (excavar, operar el shaduf, sacar agua de un pozo) es una **actividad × k** con `factor_calendario`. La capacidad de una máquina o de un pozo (`extraccion_max_pozo_m3_dia`) es una **tasa lenta** por día natural × k. Las obras y sus efectos en caras (canales, compuertas) son estados, sin reloj.

### Estados y transiciones

Se evalúan una vez al día, con la foto del último paso del día (hidrología, estados).

| Obra | Estado | Condición | Pasa a |
|---|---|---|---|
| Acequia | En obra | Algún tramo sin terminar | Operativa |
| Acequia | Operativa | Todos sus tramos terminados | Demolida |
| Compuerta | Abierta / Media / Cerrada | Apertura elegida (regla 6) | Otra apertura por orden |
| Pozo | En obra | Tramos sin terminar | Con agua |
| Pozo | Con agua | V/V_max del tramo ≥ `nivel_pozo_seco_frac` | Seco |
| Pozo | Seco | V/V_max < `nivel_pozo_seco_frac` | Con agua, cuando V/V_max ≥ `nivel_pozo_seco_frac` + `histeresis_pozo_frac` |
| Shaduf | En obra | Tramos sin terminar | En marcha |
| Shaduf | En marcha | Toma con lámina visible, descarga a la altura, operador | Parado |
| Shaduf | Parado | Falta una de esas tres | En marcha |

Los estados son del mundo y se leen: ningún aviso de lo que podría pasar (criterio del usuario, 2026-11-25).

### Interacción con otros sistemas

| Sistema | Entra | Sale | Dueño |
|---|---|---|---|
| `agua/hidrologia` | Canales de cara (`ChannelEdits`), extracciones y aportes por celda, extracciones al acuífero (regla 7) | Lámina, nivel V/V_max del tramo | Hidrología (el agua); aquí (qué se construye) |
| `mundo/terraformacion` | Celdas ocupadas; la tierra excavada; muros y rellenos que forman diques | Orden «no cambiar la columna» mientras esté ocupada | Ellos (relieve); aquí (acequias y pozos) |
| `construccion/obras` | Tramos de acequia, compuerta, pozo y shaduf | Ejecución, estados, demolición | Obras |
| `agua/riego` | Acequias y pozos como infraestructura; el shaduf | Aportes al suelo del campo (el riego retira y devuelve) | Riego |
| `colonos/necesidades` | El pozo y el agua visible como fuentes | Extracciones para beber y su devolución | Necesidades |
| `colonos/trabajo` | Puestos (shaduf, excavación) | Colonos, horas y eficiencia | Trabajo |
| `logistica/caminos` | Pasarelas sobre acequias | Sin drenaje | Caminos |
| `interfaz/herramientas-de-trazado` | Perfil y trazado | Trazado | Herramientas |

## Fórmulas

### F1. Solera y volumen de una acequia

`solera_i = mín(solera_{i−1} − pendiente × L, cota_terreno_i − profundidad_acequia)` · `solera_0 = cota_terreno_0 − profundidad_acequia`
`V_excavado = Σ ancho × (cota_terreno_i − solera_i) × L`

`cota_terreno_i` es la menor de las cotas de las dos celdas de la cara.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `pendiente` | float | 0–0,05 | m/m | data/ (`pendiente_trazado_defecto`) o el jugador | Caída por metro del trazado |
| L | float | > 0 | m | data/ | Largo de una cara (el tamaño de celda, 2 m; la diagonal, corregida por el ADR) |
| `profundidad_acequia` | float | 0,1–1 | m | data/ | Profundidad mínima bajo el terreno |
| `ancho` | float | 0,5–1 | m | data/ por tipo (D7) | Ancho del canal |
| `cota_terreno_i` | float | — | m | calculado | Cota de la cara |
| V_excavado | float | ≥ 0 | m³ | calculado | Volumen que sale de la acequia |

**Rango de salida:** solera ≤ cota del terreno − `profundidad_acequia` en todas las caras y creciente de profundidad con el terreno que sube. Si `cota_terreno_i − solera_i` > `profundidad_max_acequia_m`, el tramo no se puede trazar (regla 3).
**Ejemplo:** 10 caras en llano con pendiente 0,003, ancho 0,5 y profundidad 0,3: L = 2, `solera_i` baja 0,006 por cara; la profundidad es 0,3 a 0,354 m. V = 0,5 × (0,3 + … + 0,354) × 2 ≈ 3,3 m³.

### F2. Ancho efectivo con compuerta

`ancho_efectivo = ancho × apertura`, con `apertura` ∈ {0; `apertura_media`; 1}. Con 0, la cara no tiene canal. Las aperturas viven en `data/` y deben ser 0, algo entre 0 y 1 (ancho mínimo ≥ 0,05 m físicos, validación) y 1.

### F3. Extracción de un pozo y reparto del acuífero

`X_pozo = mín(pedido, extraccion_max_pozo_m3_dia × factor_calendario)` por día de juego y pozo.
`X_tramo = Σ X_pozo` de los pozos del tramo, en orden de identificador, `V ← V + ΣP − D − mín(X_tramo, V + ΣP − D)` en el paso diario (F5 de hidrología con un término de extracción: propuesta a hidrología).

Pozo seco (regla 7): `X_pozo = 0` si V/V_max < `nivel_pozo_seco_frac`.

**Rango de salida:** V nunca baja de 0; X_tramo no pasa del agua que hay.
**Ejemplo:** tramo de 100.000 m³ de capacidad al 30 % (30.000 m³) con 4 pozos de 20 m³/día natural con k ≈ 6,09: X_tramo = 487 m³ por día de juego (80 m³ por día natural); la descarga al cauce con k = 0,01 es 300 m³ por día natural; los pozos retiran el 27 % de ella: el acuífero aguanta pero el arroyo recibe menos (física, sin regla).

### F4. Caudal de un shaduf

`Q = mín(Q_cubo, η × P_colono / (ρ × g × h))` por colono operando, en m³/s; luego × horas de trabajo × k.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `Q_cubo` | float | 0,0001–0,002 | m³/s | data/ | Límite del cubo y la palanca |
| η | float | 0,1–0,8 | — | data/ (`eficiencia_shaduf`) | Rendimiento mecánico |
| `P_colono` | float | 20–120 | W | data/ | Potencia útil sostenida de un colono (ligada a su habilidad: valor base; la habilidad lo ajusta) |
| ρ, g | const | 1000; 9,81 | kg/m³; m/s² | constantes universales | |
| h | float | 0,2–`altura_max_shaduf_m` | m | calculado | Altura de elevación |

**Rango de salida:** Q ≤ `Q_cubo`; con h > `altura_max_shaduf_m`, Q = 0.
**Ejemplo:** η = 0,3, P = 60 W, h = 2 m: Q = 0,3 × 60 / (1000 × 9,81 × 2) = 9,2 × 10⁻⁴ m³/s = 3,3 m³/h, cortado por `Q_cubo` = 5 × 10⁻⁴ m³/s = 1,8 m³/h; en 6 h son 10,8 m³/día natural.
