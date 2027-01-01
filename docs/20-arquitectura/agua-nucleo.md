---
titulo: Diseño técnico del núcleo del agua
sistema: transversal
estado: borrador
fecha: 2026-12-13
relacionados: [docs/30-investigacion/spike-estabilidad-agua.md, docs/30-investigacion/spike-remedio-agua.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md, docs/30-investigacion/spike-esquina-canales.md, docs/30-investigacion/spike-coste-canales.md, docs/30-investigacion/spike-acequias-libres.md, docs/40-decisiones/adr-0023-microclima.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0013-humedad-y-acuifero.md, docs/30-investigacion/spike-humedad-acuifero-b.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/30-investigacion/sintesis-agua.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/30-investigacion/spike-agua-optimizacion-tormenta.md, docs/30-investigacion/spike-agua-cfl-local-acequias.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/construccion/edificios/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md]
origen: sesión en paralelo adr-agua (sin usuario delante)
---

# Diseño técnico del núcleo del agua

> **Actualizado 2026-12-01 (rejilla):** `bedElevation` pasa de `float32` en metros a `int32` en la unidad de altura de ADR-0008 D2 (0,1 mm); ver §2.
>
> **Actualizado 2026-12-01 con SP-2..5 y ADR-0002..0007:** §5 y §8 recogen las subfases 2a–2c y la simulación hasta R pasos por delante del agua (ADR-0002 D3 y D7, P2, en borrador con decisiones confirmadas); la pregunta 3 queda cerrada por C3 (paso diario diferido, ADR-0002 D5).

> **Actualizado 2026-12-02 con ADR-0009, 0012, 0013 y SP-1b/7b/9:** R pasa de 3 a **8** pasos (notas posteriores de ADR-0001 y ADR-0002); §13 nueva con la humedad del suelo y el acuífero (ADR-0013); §2, §3, §4, §9, §10 y §11 completadas; el estado que se guarda lo fija ADR-0012. Donde este documento y un ADR difieran, manda el ADR.

> **Actualizado 2026-12-02 (2) con la revisión de arquitectura:** §2, el caudal por cara (`flow`) queda en `float32` **solo como almacén**, única exención a la prohibición de `float` de ADR-0004 (decisión del usuario, 2026-12-02; TR-agua-023); §11, alcance del hash por solver (TR-determinismo-006); ajustes de render del adaptador de GPU por fijar (TR-agua-022).

> **Actualizado 2026-12-03 con ADR-0023 (aprobado):** contrato de la lluvia de una tormenta (D7) en §2, §8 y §12.

> **Actualizado 2026-12-03 con ADR-0020 (aprobado):** canales y obras hidráulicas en §2, §3, §4, §6 y §8 (el contrato de extracciones BT sustituye al anterior); cerradas las preguntas 2, 5 y 6.

> **Actualizado 2026-12-03 con S-7d y S-7e (notas posteriores de ADR-0020):** §2, §3 y §6 recogen el núcleo TFx (bit «extendida») y la compuerta de fondo GR. S-7f (Courant al reabrir y oscilación del depósito profundo), en curso, antes de las historias del agua.
>
> **Actualizado 2026-12-04 con S-7f y S-7g (notas posteriores de ADR-0001 y ADR-0020):** remedio de estabilidad en §3 (difusión θ en la superficie), §4 (`α_sup` en el planificador), §10 (coste por paso) y §11 (referencia de la tormenta).
>
> **Actualizado 2026-12-12 (decisiones del usuario D19 y D20):** §2, el resto por cara es el mismo entero de coma fija en GPU y gemela; §3, los trozos solo se activan por agua sobre `lamina_minima`.
>
> **Actualizado 2026-12-14 (decisiones del usuario D71 y D80):** la GPU ya no es obligatoria para jugar. Donde este documento diga «GPU obligatoria» (TR-agua-014 incluido): sin una tarjeta capaz, el juego avisa y calcula el agua en el procesador, con la gemela (nota de ADR-0001).

Concreta el ADR-0001 (aprobado) y, para la humedad, el ADR-0013: cómo es por dentro el solver del agua, igual en la GPU y en su gemela de CPU. No decide nada que los ADR no decidan.

## 1. Alcance y origen de cada dato
- **Dentro:** el estado, los núcleos y su orden, los subpasos, el reparto en fotogramas, los canales de cara, los obstáculos, la entrada de comandos, la publicación, los presupuestos y las pruebas.
- **Fuera:** las reglas de infiltración, evaporación, humedad y acuífero (hidrología, F0–F7; su reparto entre solver y CPU está resumido en §13); la vista; el formato del guardado (ADR-0012); las bandas de caminos.
- **Cifras:** todas vienen de `sintesis-agua.md` y de las fichas S-4, S-5 y S-7. **M** = medido, **E** = estimado.
- **Aviso.** Esta sesión leyó las conclusiones y los hallazgos de los spikes, no el código de los prototipos. Las fichas fijan el método, las unidades, el retardo, el tope del donante, el trozo de 16×16 y las listas de capacidad fija. La forma exacta de las fórmulas y de los buffers es una propuesta coherente con ellas, marcada **(a contrastar)**. Si el prototipo `fused` medido difiere, manda el prototipo: es el que tiene las medidas.

## 2. Estructuras de datos
Mapa de 4 km: 2000 × 2000 celdas de 2 m (4 M de celdas, 8 M de caras) y 125 × 125 trozos de 16 × 16 celdas (15 625). El de 8 km multiplica todo por 4.

### Por celda
| Campo | Tipo | Unidad | Notas |
|---|---|---|---|
| `water` | entero de 32 bits | 0,1 L | El agua de la celda. Con `A_celda` = 4 m², una unidad son 0,025 mm de lámina. Dos copias (lectura y escritura). 16 MB cada una: es la «lámina completa» |
| `bedElevation` | `int32` (decisión del usuario, 2026-12-01; ADR-0008 D2) | 0,1 mm | Cota efectiva: terreno más obstáculo (§7). Mismo entero que entrega la rejilla; el solver lo convierte a su formato interno. Mismo tamaño que `float32` (16 MB a 4 km). Solo cambia en la fase 1 |

### Por cara
Cada celda guarda sus caras este y sur; las caras oeste y norte son las de sus vecinas.

| Campo | Tipo | Unidad | Notas |
|---|---|---|---|
| `flow` | `float32`, solo como almacén (decisión del usuario, 2026-12-02; TR-agua-023) | m²/s (caudal por metro de cara) | Estado del método. Dos copias. No es una cantidad conservada: lo conservado es `water`. Ver «Exención de `float`» abajo. |
| `remainder` | entero de 32 bits, coma fija de 2⁻³⁰ unidades, **el mismo en la GPU y en la gemela** (D20 del 2026-12-12) | fracción de una unidad de 0,1 L | El agua que la cara debe y aún no ha movido; pasa de un subpaso al siguiente y de un paso al siguiente, y se pone a 0 cuando actúa el tope del donante o la cara está seca. **Es estado: se guarda y entra en el hash** (D9 del 2026-12-12; ADR-0001 D16). No hay conversión entre formatos; el núcleo de GPU medido lo llevaba en `float` y debe pasar al entero (historias de hidrología 029b y 029c) |

Los canales no son campos densos de cada cara: son una **tabla dispersa de clave natural por índice de cara** (`2i + d`), estado de la rejilla (ADR-0008 D4; ADR-0020 D1). **Hay canal mientras existe la fila**, también con la compuerta cerrada.

| Campo de la fila | Tipo | Unidad | Notas |
|---|---|---|---|
| `channelWidth` | `ushort` | cm | Ancho **nominal** del tipo (50 o 100) |
| `channelBed` | `int32` | 0,1 mm bajo la cota de la cara | Solera (ADR-0008 D4) |
| `channelLength` | `ushort` | mm | `L_k`, la parte uniforme `T/n` del largo del trazo; 2000 en recta alineada |
| `opening` | `ushort` | milésimas (0–1000) | Apertura de la compuerta; 1000 sin compuerta |
| `conduit` | marca | — | Una de las dos caras de un conducto bajo muro (§6) |

El solver guarda además el caudal de canal de la cara y el del enlace de conducto, en `float32` de almacén (ADR-0020 D9; ver la exención, abajo).

**Exención de `float` (revisión de arquitectura del 2026-12-02, conflicto 1; notas posteriores de ADR-0001 y ADR-0004).** ADR-0004 prohíbe `float` en `Simulation`. El caudal por cara es la **única exención**, nominal y cerrada:
- Cubre también el **caudal de canal** y el del **enlace de conducto**, dentro de los tipos ya exentos (ADR-0020 D9; notas posteriores de ADR-0001 y ADR-0004).
- Vale solo como **almacén** en los tipos de estado de `TheGrass.Simulation.Water` (el `WaterState` y lo que se exporta al hash y al guardado: ADR-0001 D13 y D16, ADR-0012 D4). El test de arquitectura la admite por una lista de tipos por nombre; ampliar esa lista exige una decisión del usuario.
- Nada más queda exento: ningún cálculo, parámetro ni local en `float`, ni `MathF`. La gemela calcula en `double` con `DetMath` y redondea a `float32` al guardar el caudal.
- En el hash y en el guardado el caudal entra por sus bits (`float32`), como dice ADR-0012.
- El resumen `maxDepth` (abajo) no tiene exención: si vive en `Simulation`, va en entero de 0,1 mm.

### Por trozo (16 × 16 celdas)
| Campo | Tipo | Notas |
|---|---|---|
| `active` | bit | Si el trozo se calcula en este tramo de subpasos (§3) |
| Resumen: `maxDepth` | entero en 0,1 mm en lo que llega a `Simulation` (la exención de `float` solo cubre `flow`); el solver de GPU debe dar el mismo resumen entero que la gemela para el mismo estado (D42) | Lámina máxima del trozo al acabar el paso |
| Resumen: `volume` | entero de 64 bits | Suma de `water`: para el balance y para los demás sistemas |
| Resumen: `wetCells` | entero de 16 bits | Celdas con lámina |
| Resumen: `maxChannelDepth` | entero en 0,1 mm | La mayor lámina sobre el fondo de zanja entre las celdas con zanja del trozo (§4) |
| Marca «tiene canales» y registros | GPU: 48 B por trozo y un registro de 16 B por celda con canal, más 8 B de caudal de canal (formato TF; PF de recambio) | Marca si hay una celda con registro a ≤ 2 celdas del trozo, y lleva el bit «extendida» (hay una celda extendida a ≤ 2 celdas; TFx). Un trozo sin marca ejecuta el núcleo sin canales (ADR-0020 D3 y nota de S-7d) |

Lo servido por cada entrada de extracción o traslado vuelve con el resumen del paso, en el orden de entrada; `clippedExtraction` ya no existe (§8).

El resumen completo ocupa ~0,3 MB a 4 km (**E**).

### Entradas de un paso (`WaterStepInput`)
| Lista | Contenido | Orden |
|---|---|---|
| `ElevationEdits` | (celda, cota efectiva nueva) | Por índice de celda; una entrada por celda |
| `ChannelEdits` | (cara, ancho, solera, largo, apertura, marca de conducto), o borrado de la fila | Por índice de cara |
| `Withdrawals` | (celda, sistema, quien pide, unidades) | Celda, ordinal del sistema, identificador de quien pide |
| `Transfers` | (celda de toma, celda de descarga, sistema, quien pide, unidades) | El mismo, por la celda de toma |
| `Deposits` | (celda, unidades), ya sumados por celda | Celda |
| `Rain` | unidades por celda en este paso, por región de clima. En tormenta, lo que se vierte a la lámina es la **lluvia pendiente** de cada celda (§13), dentro de esta misma entrada | — |
| `SoilStepInput` | subpaso de humedad si toca, pasada de tormenta, trozos sucios de capas del suelo, aportes de riego, factores y descarga por tramo, petición de la foto de H (§13) | Estable, en enteros |

La lluvia llega ya en enteros. La simulación guarda el resto fraccionario por región y lo suma al paso siguiente: así no se pierde agua al redondear. En las tormentas no hace falta ese resto: el contrato siguiente es exacto.

**Contrato de lluvia de una tormenta (ADR-0023 D7).**
- En 2a, `agua.entradas` pide a clima la lluvia del paso k (`IRainSource.TryGetStormStep`, función pura de su estado y de k). Sin tormenta, nada.
- Con tormenta, clima da la lámina total L (entero en la unidad mínima de lámina), la fracción acumulada antes y después del paso, F(j − 1) y F(j), en Q16, y la marca de primer paso. F(0) = 0 y F(D) = 65 536, con D la duración en pasos (60 a 180).
- La lluvia del paso es ⌊L × F(j) / 65 536⌋ − ⌊L × F(j − 1) / 65 536⌋: la suma de los pasos es L exacta. Nunca lámina × fracción en `double`.
- En el primer paso el núcleo hace la pasada de infiltración; el exceso de cada celda se vierte con la misma F (§13; ADR-0013 D4).
- La forma son pesos enteros de `data/` (`hietograma_pesos`); en el MVP, uniforme. La validación exige duración ≥ 1 h con α > 0,7 y que ningún paso lleve más de la mitad de la lámina.
- Clima no entrega nada de una tormenta fuera de su día y nunca escribe la entrada del agua.

### Parámetros (`data/agua/`)
`retardo_lectura_pasos` (R = 8; parámetro técnico, el guardado lo conserva), `alpha_cfl` (0,85), `cfl_channel_factor` (0,8), `factor_cfl_2d` (0,7), `theta_difusion` (0,9), `lado_trozo_celdas` (16), `cadencia_activacion_subpasos`, `subpasos_minimos`, `rugosidad` (por tipo de suelo, de hidrología), `lamina_minima`, `presupuesto_gpu_ms_por_fotograma` (4), `dias_asentamiento_explicito`. Las constantes físicas (g) van en el código, con comentario.

### Memoria (4 km, **E**, cuenta propia)
`water` 2 × 16 MB + `flow` 2 × 32 MB + `bedElevation` 16 MB ≈ 112 MB de GPU, más el resto por cara (unos 32 MB a 4 km y 128 MB a 8 km con una copia; **E**, D9 del 2026-12-12), más los canales: **0,7 / 1,3 / 6,7 MB** con 0 / 200 / 2.000 acequias a 4 km y 27 MB a 8 km con 8.000 (medido en S-7b, **M**; sustituye los 32 MB densos). A 8 km, ~0,5 GB. La humedad añade +100–130 MB de GPU empaquetada (**E**; 320 MB sin empaquetar en el prototipo, **M**) y +8 MB en la CPU (foto de H).

## 3. Orden de los núcleos en un paso
Un paso del mundo k tiene N subpasos (§4). Todos los despachos son directos.

| Momento | Núcleo | Qué hace |
|---|---|---|
| Subpaso 0, una vez | `apply_edits` | Escribe `ElevationEdits` y `ChannelEdits`. El agua de la celda no cambia: si la cota sube, sube su superficie y saldrá por las caras. Al pasar una apertura a 0, pone a 0 el caudal de canal de la cara |
| Subpaso 0, una vez | `apply_sources` | Sirve `Withdrawals` y `Transfers` (reparto BT, §8), suma lo servido a las descargas y después `Deposits` y `Rain`. Los productos y totales de 64 bits van **emulados** con dos palabras de 32 (D41; no se exige `shaderInt64`), y lo que llega a una misma celda (varios traslados, aporte y río) se escribe en una **pasada agrupada por destino**, nunca con dos escrituras paralelas a la celda. Presupuesto ≤ 0,15 ms con 10.000 entradas (medido 0,12) |
| Cada `cadencia_activacion` subpasos, empezando en el 0 | `activate` | Marca activo cada trozo con **agua por encima de `lamina_minima`** (ver abajo) y, de sus ocho vecinos, **solo aquellos a los que esa agua puede llegar antes de la siguiente activación** (D103, ver abajo). Los trozos con entradas conservan su bloque 3 × 3, y los de **celdas de salida** cuentan como ellos: se calculan siempre, en los dos solvers (D42). La lista tiene capacidad fija: todos los trozos |
| Cada subpaso | `step_fused` | Un solo núcleo que, para cada celda de un trozo activo, calcula el caudal de sus cuatro caras y actualiza su agua y sus caudales este y sur. Lee la copia vieja y escribe la nueva; después se intercambian |
| Tras el último subpaso, una vez | `summarize` | Calcula el resumen por trozo y lanza su lectura asíncrona. Si hay una lámina completa pedida, lanza también esa lectura |

**Salida del río (D30, D42).** Las celdas de salida se vacían tras cada subpaso, después de aplicar sus movimientos. En la GPU, cada celda de salida acumula lo retirado en **dos palabras de 32 bits** que solo escribe ella (sin atómicas); la CPU las suma al leer el resumen. La marca de celda de salida llega con las entradas de cada paso.

**Películas sin movimiento (D19 del 2026-12-12; historia de hidrología 040, antes de la 029).** Un trozo cuenta como «con agua» solo si alguna celda supera `lamina_minima`, con la misma comparación que usa el caudal de la cara. Donde toda el agua está por debajo no se calcula el movimiento: el agua se conserva tal cual, y la infiltración y la evaporación actúan también ahí.

**Activar solo hacia donde el agua puede llegar (D103 del 2026-12-12; historia de hidrología 044).** El agua cruza como mucho una cara por subpaso, y solo entre celdas vecinas en cruz. Sea `alcance` = máx(`cadencia_activacion_subpasos`, 2). Un trozo vecino se activa por el agua de un trozo si **una misma celda** de este con lámina por encima de `lamina_minima` está a una distancia en celdas (suma de filas y columnas) de como mucho `alcance` de alguna celda del vecino:
- vecino de un lado: la celda está en las `alcance` columnas (o filas) pegadas a ese lado;
- vecino en diagonal: la distancia en columnas más la distancia en filas hasta su esquina no pasa de `alcance`.

El resultado es **idéntico bit a bit** al de calcular el bloque 3 × 3 y al de calcular todos los trozos: lo que se deja de calcular son caras sin movimiento. El mínimo de 2 es por la difusión θ (§ siguiente), que lee el caudal de la cara anterior, hasta dos celdas más allá del agua. La gemela y la GPU aplican la misma regla y eligen los mismos trozos. Los canales con enlaces que saltan celdas (conductos, ADR-0020) tienen que multiplicar el `alcance` por el salto máximo cuando se programen.

### `step_fused`, por dentro
1. **Caudal de cada cara**, a partir del estado viejo: pendiente de la superficie libre entre las dos celdas, lámina en la cara y fricción semiimplícita (el caudal nuevo se divide por 1 + término de fricción). Si la cara tiene canal, se suma el caudal del canal, y el enlace de conducto salta la celda de muro (§6). Un trozo sin marca ejecuta exactamente el núcleo sin canales. **Número de enlaces (TFx, nota de S-7d en ADR-0020):** en un trozo marcado sin el bit «extendida» cada celda recorre solo los enlaces E y S (y sus entrantes); con el bit, los seis. El bit se mantiene junto con la marca, también al editar canales: una celda extendida sin bit perdería sus enlaces diagonales o de conducto.
   **Difusión θ en la superficie (nota de ADR-0001 del 2026-12-04):** el numerador del caudal de superficie es `θ·q + (1 − θ)·(q_ant + q_sig)/2 − g·h·Δt·S`, con `q_ant` y `q_sig` los caudales viejos de las caras vecinas en la misma dirección (en el borde, el propio) y `theta_difusion` = 0,9 en `data/`. Son dos lecturas más de `q` por cara de superficie, solo con θ < 1; sin rama por lámina (`th_h` no se usa). El caudal de canal y el del conducto no la llevan.
2. **De caudal a unidades enteras, con acarreo entero en los dos solvers (D40):** el movimiento (caudal × ancho × Δt, en unidades de 0,1 L) se separa en entero y fracción; solo la fracción pasa a 2⁻³⁰ y se suma al resto en enteros de 32 bits; la unidad de acarreo se redondea hacia cero. El resto nunca pasa por coma flotante. Cambia el hash de la gemela; renovar la línea base del soak pide permiso (D18).
3. **Tope del donante:** una cara no saca más de 1/4 del agua vieja de la celda que da (división entera). Con cuatro caras, una celda nunca queda en negativo. En las dos celdas de un enlace de conducto el tope pasa a 1/5 (**a contrastar** con el prototipo).
   **En las celdas con zanja (nota de ADR-0020 del 2026-12-31; obras-hidraulicas 054)** este tope se sustituye: una cara con canal saca como mucho 1/n del agua que hay en la zanja más 1/4 de la que está por encima del terreno (n, las caras con canal por las que pasa agua: ni compuertas cerradas ni bordes del mapa), y una cara sin canal, como mucho 1/4 de la de encima del terreno. Con n = 0 el agua de la zanja no sale. La suma nunca pasa del agua de la celda. El 1/5 del conducto parte de la regla anterior y hay que rehacerlo con este reparto antes de programarlo.
4. **Agua nueva** = agua vieja + entradas − salidas, en enteros.

Regla que hace exacto el balance: **las dos celdas de una cara calculan el mismo entero**. El caudal de una cara se calcula siempre en la misma orientación (de oeste a este, de norte a sur) y con las mismas operaciones en el mismo orden, lo evalúe la celda que lo evalúe. Así el resultado no depende del orden de las celdas ni del número de hilos.

## 4. Número de subpasos con el resumen del paso k − R
Lo calcula la simulación en CPU (`WaterSubstepPlanner`), no el solver.

1. `h_max` = el mayor `maxDepth` de los trozos del resumen del paso k − R.
2. Δt = `alpha_cfl` × `factor_cfl_2d` × `lado_celda` / √(g × `h_max`), es decir, `α_sup` = 0,85 × 0,7 = 0,595 (notas de ADR-0001 del 2026-12-04 y del 2026-12-12; el factor es solo de la superficie; con θ = 0,9 el límite 2D es √(θ/2) = 0,671). No lleva la velocidad: S-7f descartó añadirla.
3. N₁ = techo(duración del paso / Δt), con el mínimo `subpasos_minimos`.
4. **Planificador SCp (ADR-0020 D4):** N₂ se calcula igual, pero con `alpha_cfl` × `cfl_channel_factor` (0,8; nota de ADR-0020 del 2026-12-29), con **el largo de cara de canal más corto** de la tabla de caras (en cm) y el mayor `maxChannelDepth` del resumen k − R; sin canales, N₂ = 0. N = máx(N₁, N₂). Es global, no por trozo. Con la cara más corta (1,414 m) cuesta hasta +36 a +41 % de subpasos solo cuando una acequia es el agua más profunda del mapa; con río, 0.

Reglas:
- Solo entran el resumen k − R, la tabla de caras y los parámetros. Ni el reloj ni los fps.
- Si el resumen k − R no ha llegado, se espera. R = **8**. Con R = 3 no hubo ninguna espera en S-4 (**M**; con R = 1, en la mitad de los fotogramas), pero con el render en el dispositivo principal R = 3 pierde un 25 % del tiempo real a 50x y R = 8, un 0,07 % (SP-7b, **M**). Los demás sistemas ven el agua con 8 pasos de retardo.
- **Pasos 0 a R − 1** de una partida nueva: se usa el resumen del estado inicial, que la generación calcula al acabar el asentamiento.
- **Al cargar:** el guardado trae los R resúmenes pendientes. Sin ellos, los primeros pasos tendrían otros subpasos y otro hash.
- Lo que absorbe el retardo es el tope del donante: si la lámina creció en esos R pasos, el paso sigue siendo estable y conserva el agua. El coste es de fidelidad y está medido **con R = 3**: en la tormenta, +4,9 % en el pico de la primera cara; en el cauce, nada (S-4, **M**). Con R = 8 se revalida en la primera historia del agua.
- α = 0,85 cumple el hidrograma y las tormentas de 1 y 3 h, y no la tormenta en un solo paso (11,0 %). Entre 0,75 y 0,85 el error no es monótono: no hay término medio seguro (S-7, **M**). Medido **sin** el remedio de estabilidad.
- **Remedio de estabilidad (S-7f, S-7g, **M**):** `factor_cfl_2d` sube N₁ un 25 % cuando manda el agua de superficie; en total, +13 a +24 % de subpasos (S-7f) y +22 a +29 % en la tormenta y el hidrograma de S-4 (S-7g). Esas cifras son con 0,8; con 0,7 (D12, 2026-12-12) hay además +13 a +15 % de subpasos. N₂ (canal) no cambia.
- La gemela aplica el mismo retardo, aunque podría leer al instante.

## 5. Reparto de un paso en varios fotogramas
Excepción a S1 solo para el agua (ADR-0001, D6). Sin medir todavía: es la primera medida pendiente (horas).

**Mecánica.** `BeginStep(k, entradas, N)` fija el paso. En cada fotograma, quien llama pide `Advance(m)` y el solver ejecuta como mucho m subpasos. El paso k + 1 no empieza hasta que `Advance` devuelve 0. Un paso normal cabe en una sola llamada; uno de tormenta se reparte.

**Quién elige m.** El anfitrión (`src/Game`), con el coste por subpaso del fotograma anterior y `presupuesto_gpu_ms_por_fotograma`. Depende del reloj, y puede: no cambia el resultado.

**Por qué el resultado es idéntico:**
1. N se fija antes de empezar y no se recalcula.
2. `apply_edits` y `apply_sources` corren una vez, en el subpaso 0.
3. `activate` se dispara por el índice del subpaso dentro del paso, no dentro del fotograma.
4. `summarize` corre una vez, tras el subpaso N − 1.
5. Entre dos tramos nadie escribe en los buffers. Los comandos que llegan a mitad esperan a la fase 1 del paso k + 1.
6. La secuencia de despachos y sus argumentos es la misma con cualquier reparto; solo cambia en qué fotograma se envía cada uno.

**Para el mundo, el paso sigue siendo atómico, con la matización de ADR-0002 D7 (P2, decisión del usuario, 2026-12-01):** el agua de cada paso se ejecuta entera (no se parte) y el paso k solo necesita el resumen del paso k − R, así que la simulación puede ir **hasta R pasos por delante del agua**: el reloj del mundo y los demás sistemas no avanzan más de R pasos respecto al solver. Esperar al final del agua de cada paso limitaría a un paso por fotograma (60 pasos/s, menos que los 120 de 50x). Si el resumen k − R no ha llegado, la simulación espera en 2b. Las llamadas a `BeginStep`/`Advance(m)` las hace el hilo principal, que recibe las peticiones por la cola del agua (C5) y reparte `m` dentro del presupuesto de ADR-0001 D14. Se pierde tiempo real, no pasos (decisión del atraso de `partida/tiempo`).

**Cuenta (**E**, cuenta propia):** con 4 ms por fotograma y α = 0,85, un paso de tormenta del 100 % (126 ms) ocupa ~32 fotogramas: ~1,9 pasos por segundo, ~0,3x.

**La vista** puede dibujar la lámina a medio paso (es la misma textura) o la del último paso completo. Lo decide el contrato con la vista (TR-agua-006).

## 6. Canal de cara (acequias de 0,5–1 m)
Lo fija ADR-0020; la geometría del trazo (E2, ida y vuelta, reparto `L_k`) está en su D2.
- Una acequia no baja la celda. Es de **trazado libre**: una escalera de caras 4-conexa en la que cada cara lleva la **parte uniforme del largo del trazo**, `L_k = ⌊T·(k+1)/n⌋ − ⌊T·k/n⌋` mm (suma `T` exacta; sin largo mínimo ni fusión de caras). El enlace en diagonal sigue apagado.
- En `step_fused`, la cara con canal suma un segundo caudal: el de una sección rectangular del ancho del canal, con la solera en `channelBed` y la misma superficie libre de las dos celdas; la compuerta limita su altura (más abajo). El almacenamiento de la zanja usa el ancho nominal, también con la compuerta cerrada (**a contrastar**).
- **Zanja de una celda (derivada):** fondo = la solera más baja de sus caras con canal; superficie en planta = ½ · Σ (ancho × largo) de ellas, o ancho × largo de su única cara en un extremo; en los dos casos, **nunca más que la superficie de la celda** (nota de ADR-0020 del 2026-12-31; obras-hidraulicas 055). Las uniones de tres o más caras, **sin medir con agua**.
- El agua del canal es agua de las celdas: no hay un almacén aparte. El tope del donante se aplica a la suma de los dos caudales de la cara; en las celdas con zanja, con el reparto de §3, punto 3 (n viaja en los bits 29 a 31 de la palabra de los largos del registro de la celda).
- **Compuerta (D6, nota de S-7e; GR, compuerta de fondo):** la apertura, por `ChannelEdits`, limita la lámina que conduce la cara a `apertura × profundidad_acequia_m`, con la pérdida local `perdida_compuerta` (2,7; 2,0–4,0) y salida libre, solo mientras la hoja toca el agua; si no, canal abierto. El ancho no cambia; con 0, por el canal no pasa agua. Usa el registro extendido (la marca de salida libre gana el valor «compuerta»). A media altura pasa el 82–90 % del caudal de una toma (**M**); +0,2–0,55 % de coste. Compuerta en una cara de conducto: [PREGUNTA] en la nota de ADR-0020. El Courant de la reapertura (1,02–1,21) era la oscilación del depósito: con el remedio de §3 y §4 queda en ≤ 0,97 (S-7g, **M**).
- **Conducto bajo muro (D5, C3KF):** admitido solo en cruce recto de un muro de una celda. Es un enlace de A a B que salta la celda de muro M, de largo 2 × `lado_celda`, con techo (altura del conducto), pérdida local K y salida libre; ancho, el menor de los efectivos de sus dos caras. M no guarda agua ni cambia su cota. K = 1,5 (1,0–2,8) y altura 0,5 m (0,2–1) por tipo de acequia en `data/`. Si se demuele el muro, queda canal abierto. Un muro más grueso o un giro: `conducto_no_admitido`.
- **Formato (D3):** estado canónico, la tabla dispersa en la CPU; en la GPU, TF (marca por trozo y registro de 16 B) con una sola cuantización para gemela y GPU (ancho en cm, solera y fondo en 0,1 mm, largo en cm; decodificación `precise`). El formato del búfer no cambia el resultado.
- **Coste:** sobrecoste ≤ 5 % sin acequias y con 200 (medido +1,4 a +1,6 % TF; gemela, +1,7 a +2,3 % sin acequias); con 2.000, **criterio ≤ 10 %**, que **cumple TFx: +2,9 %** (S-7d, **M**; TF, +10,8 %), con el mismo hash. Sin acequias TFx midió +1,4 % (0,6 puntos sobre TF, probable ruido): se repite en la historia.
- Medido: S-7 P4 (caudal en régimen con error ≤ 1,3 %), S-7b y S-7c (rectas a cualquier ángulo y arcos). Un primer llenado en seco con R = 8 y 1 m de ancho llega un 20 % tarde (aceptado como dato).
- Quién crea los canales y con qué anchos: `agua/obras-hidraulicas`.

## 7. Obstáculos de cota elevada
- El solver solo conoce `bedElevation`, la cota efectiva de la celda. La simulación la calcula: cota del terreno más lo que suben los cimientos y los muros (`construccion/edificios`, regla 10). Al demoler, vuelve a la del terreno.
- El agua rodea el obstáculo o lo rebasa si sube lo bastante. No hay celdas prohibidas ni aberturas.
- Un muro, un pretil o una presa del jugador son lo mismo: celdas con la cota subida. Los bancales son terreno.
- El agua que había en la celda se queda en ella y sale por las caras en los subpasos siguientes. Balance 0.
- Coste (S-5 P3, **M**): ≤ 0,1 ms con hasta 10 000 celdas editadas. Lo que cuesta es la física: una presa que corta el valle sube el pico un 8 %.

## 8. Entrada de comandos en la fase 1
Orden del paso (`partida/tiempo`, regla 12; subfases de ADR-0002 D3): fase 1 comandos; fase 2 con las subfases **2a `agua.entradas`** (cierra las listas `Withdrawals`, `Transfers` y `Deposits` con lo pedido desde el 2a anterior, en orden canónico y en enteros, y añade la lluvia del paso y las ediciones de la fase 1), **2b `agua.paso`** (calcula N con el resumen k − R y envía la petición del paso k) y **2c `agua.publicacion`** (publica el resumen k − R y, si toca, pide la lámina o da por usable la pedida en p, a partir de p + R). Los demás procesos de la fase 2 leen lo publicado en 2c. Las «fase 4» y «fase 5» de abajo y de ADR-0001 son 2b y 2c: es solo nombre.

1. **Fase 1.** Los comandos de terraformación y de edificios cambian el terreno y las obras en la simulación. Esta recalcula la cota efectiva de las celdas tocadas y las mete en `ElevationEdits`; los canales, en `ChannelEdits` (el conducto bajo muro, con su marca; §6). Las extracciones de pozos al acuífero son diarias (F3 de `obras-hidraulicas`; F5 de hidrología) y no pasan por el solver: se aplican en la CPU en el cierre del día, tramo a tramo y pozos en orden de identificador (ADR-0013 D6). Hidrología aplica las de lámina al empezar el paso siguiente.
2. **Fases 2 y 3 del paso k − 1 y 2a del paso k.** Los sistemas piden extracciones, traslados y depósitos. La simulación los ordena en 2a en las tres listas de §2; las extracciones y los traslados **no se suman por celda**. `mundo/clima` da la lluvia del paso (contrato de §2; ADR-0023 D7).
3. **2b (antes «fase 4»).** `BeginStep(k, entradas, N)` y `Advance`, atendidos por el hilo principal desde la cola del agua.
4. **2c (antes «fase 5»).** La simulación publica (§9) el resumen k − R.

Reglas:
- Las listas tienen capacidad fija. Si un paso trae más ediciones, se aplican en varios lotes dentro del subpaso 0, en el mismo orden.
- Un trozo con ediciones o entradas se marca activo.
- No se recalcula nada global al editar: ni el mapa ni las listas.

**Contrato de extracciones (BT, ADR-0020 D7; sustituye el anterior).** En `apply_sources`, antes del primer subpaso:
1. Por celda con peticiones (extracciones y tomas juntas): servido = mín(pedido total, agua de la celda al empezar el paso, antes de lluvia, aportes y descargas) (así lo hace la gemela, historia 006).
2. Reparto a igual fracción: cada entrada recibe ⌊su pedido × servido / pedido⌋ (producto en 64 bits); las unidades sobrantes, una a cada entrada en orden canónico. Nadie recibe más de lo que pidió ni difiere en más de 0,1 L de su fracción.
3. Lo servido de cada traslado se suma a su celda de descarga en el mismo `apply_sources` (el shaduf es un traslado: no crea agua).
4. Se suman lluvia y depósitos.
- Lo servido por entrada vuelve con el resumen del paso (R pasos después), en el mismo orden; la simulación ajusta entonces el saldo de cada sistema (hidrología, regla 12). El saldo del shaduf se cierra en el acto.
- Si un paso trae más entradas que la capacidad, se aplican en lotes en el subpaso 0, cortando solo entre celdas.
- Las peticiones sin respuesta (hasta R pasos) son estado de la simulación y se guardan con las entradas acumuladas.
- En la GPU, `apply_sources` hace las cuentas de 64 bits emuladas (D41) y agrupa por celda de destino en una pasada aparte: idéntico bit a bit a la gemela (historia 029d).

## 9. Publicación a los demás sistemas
Ningún sistema lee el solver. La simulación publica dos cosas, cada una con su número de paso:

| Qué | Cuándo | Retardo | Tamaño (4 km) | Para qué |
|---|---|---|---|---|
| **Resumen por trozo** | Cada paso | R pasos | ~0,3 MB (**E**) | Subpasos, balance, avisos, activación de otros sistemas, extracciones no servidas |
| **Lámina completa** (`water` de todas las celdas) | Bajo petición o con cadencia en datos | 1 fotograma tras pedirla (**M**), sin bloquear | 16 MB | Estados diarios de hidrología (la foto del último paso del día), bandas de caminos, capa hídrica y consulta, guardado |
| **Foto de H** (humedad, `uint16` por celda) y sumas de percolación por trozo | Una vez al día, pedida en p − R_h (R_h = 20) | 1 fotograma (1–4 pasos), siempre asíncrona (**M**, SP-7b) | 8 MB + 61 KB | Suelo, vegetación y cultivos en el cierre del día; acuífero; capa Humedad (ADR-0013 D8) |

- La lámina publicada es inmutable. Quien la lee sabe de qué paso es.
- Para que el resultado no dependa de cuándo llega, la simulación empieza a usar una lámina pedida en el paso p a partir de un paso fijo (p + R), nunca «cuando llegue». Si no ha llegado, espera.
- El paso diario evalúa los estados con la foto del último paso del día (hidrología, W4): la pide en ese paso y evalúa R pasos después. **[PREGUNTA: aplicada la recomendada]** A confirmar con `partida/tiempo`.
- Cadencias, bandas con histéresis para caminos y versión por trozo para la vista: ADR-0010 D9 y D10 (TR-agua-005 y TR-agua-006).
- La vista dibuja desde las texturas del solver de GPU, sin pasar por la CPU y sin escribir en ellas.
- **Guardado (ADR-0012 D2):** en una frontera de paso se exporta el estado completo del solver (lámina y caudales por cara, lectura bloqueante), los R = 8 resúmenes pendientes, las láminas pedidas pendientes, las entradas acumuladas y el estado de la humedad (§13). La parada que añade la lectura de la GPU no está medida (8–9 ms citados para la lámina).

## 10. Presupuestos medidos
Máquina de referencia (i7-13700HX, RTX 4070 Laptop), valle de 4 km, con el render a la vez, 60 fps de tope. Presupuesto: 4 ms de GPU por fotograma, lectura incluida.

| Escenario | ms de GPU por paso | Velocidad que cabe | Fuente |
|---|---|---|---|
| Estiaje | 0,96 | 41x | S-4 **M** |
| Primavera | 2,8–3,9 | 10–14x | S-4 **M** |
| Pico, α = 0,7 | 3,1–4,1 | 9,8–12,8x | S-4, S-5 **M** |
| Pico, α = 0,85 | 3,69 | ~10,8x | S-7 **M** |
| Tormenta 100 / 25 / 5 %, α = 0,85 | 126 / 79 / 32,5 | ~0,3 / 0,5 / 1,2x | S-7 **M** |
| Edición de hasta 10 000 celdas | ≤ 0,1 | — | S-5 **M** |
| Lectura del resumen (R = 3, sin render en el principal) | 0 esperas | — | S-4 **M** |
| A 50x con render, dispositivo principal | R = 3: 25 % de tiempo real perdido; R = 8: 0,07 % | — | SP-7b **M** |
| Subpaso de humedad, 4 km | 0,9–1,5 (máx. 1,71); presupuesto ≤ 2,5 | — | SP-7b **M** |
| Agua + humedad por fotograma a 50x (estiaje) | ≤ 5,6 de los 10 de ADR-0001 D14 | — | SP-7b **M** |
| Lectura de la lámina completa | 1 fotograma, sin subir el fotograma | — | S-4 **M** |
| Remedio de estabilidad, donde manda la superficie | **+17 a +28 % por paso** (8 km: −0,8 a −4,5 % por subpaso y +22 a +29 % de subpasos; 4 km con 2.000 acequias: +4,4 % por subpaso) | — | S-7f, S-7g **M** |

- Las cifras de pico, estiaje y tormenta de la tabla (S-4, S-5, S-7, S-9) se midieron **sin** el remedio de estabilidad.

- El pico es ~70 % cálculo y ~30 % despachos. Ninguna palanca exacta lo baja de ~3,7 ms.
- GPU total del fotograma en el pico: 4,7–6,1 ms (escena ligera) y 8,5 ms (pesada), de 16,7.
- El reloj de la GPU varía de 1080 a 2475 MHz con la carga: una cifra en ms solo vale para la carga a la que se midió. El ADR de tiempo y presupuesto tiene que fijarla.
- GPU mínima (**E**): RTX 3060 ~8–12x y RX 6600 ~5,5–8x en el pico.
- 8 km (**E**): pico ~5–6x; tormenta ~0,06x.
- Gemela, 16 hilos, 250 ms por segundo real (**M**): 1,0x / 0,27x / 0,23x; tormenta 0,01–0,05x.
- Generación: asentamiento no explícito 0,61 s (**M**); un día de G en estiaje ~1,4 s (**E**).

## 11. Qué se prueba con la gemela
La gemela (`CpuWaterSolver`) es la referencia de `dotnet test`, SimCli y /soak-test. Son tests de lógica, con mapas pequeños salvo los de fidelidad.

| Qué | Criterio |
|---|---|
| Balance | Agua total + entradas − salidas = exactamente 0 en todos los pasos, con lluvia, extracciones, ediciones de cota y canales |
| Sin negativos | Ninguna celda bajo 0, tampoco con la lámina creciendo durante el retardo |
| Simetría de la cara | Las dos celdas de una cara calculan el mismo entero |
| Hilos | Mismo hash con 1 y con 16 hilos |
| Reparto | Mismo hash con `Advance(N)` y con `Advance(1)` N veces, y con cualquier troceado |
| Retardo | El paso k usa el resumen k − R; los pasos 0 a R − 1 usan el inicial |
| Guardar y cargar | Exportar, cargar y seguir da el mismo hash que no parar |
| Activación | Con la activación dispersa y con todo activo, el mismo resultado (D42; historias 040 y 029b) |
| Obstáculos | El agua rodea y rebasa; subir la cota de una celda con agua conserva el agua |
| Canal de cara | Los criterios de validación de ADR-0020: rectas, arcos, giros y uniones (caudal ≤ 5 %, llegada y almacenado ≤ 10 %, balance 0), vaciado por conducto, `L_k` suma `T`, hash igual entre formatos y con 1 y 16 hilos |
| Extracciones | Balance 0; cada entrada recibe su fracción ± 1 unidad; mismo resultado con las entradas barajadas; GPU = gemela bit a bit |
| Fidelidad | Hidrograma: IoU ≥ 0,9 y pico ≤ 5 % frente a la 2D de 0,5 m (en la meseta se acepta IoU 0,86 con el remedio). Tormenta de S-4 (en un paso): frente a la 2D de 0,5 m en coma flotante, IoU y volumen como criterio y el pico como dato (nota de ADR-0001 del 2026-12-04). Tormentas de 1 y 3 h: pico ≤ 5 % frente a la 2D de 2 m, sin medir con el remedio; se revisa al programar el agua (nota de ADR-0001 del 2026-12-04) |
| Datos | La validación rechaza α > 0,7 con un hietograma de menos de 1 h |
| Soak | Hash por día sin regresiones con semilla fija |
| Humedad | GPU y gemela con la misma entrada dan el mismo hash (sin tolerancia); balance exactamente 0 con riego, edición de columna, tormenta, descarga y pozos (ADR-0013) |

La gemela del agua superficial prototipada usa `float` y `MathF.Cbrt`, que ADR-0004 prohíbe en `Simulation`: se reescribe con `double` y `DetMath` y su hash entre equipos se mide (ADR-0002 P11). Lo único que queda en `float32` es el caudal guardado (§2).

**Alcance del hash, por solver (decisión del usuario, 2026-12-02; TR-determinismo-006):** con `CpuWaterSolver`, el objetivo es el mismo hash en todos los equipos para toda la partida, pendiente de medir (P11); con el solver de GPU, el mismo hash solo en la misma máquina y con el mismo solver durante toda la partida, y entre máquinas o entre GPU y gemela, la tolerancia de ADR-0001 D11. SimCli, los tests y el soak usan la gemela.

**Lo que la gemela no prueba** y necesita Godot con ventana (prueba de integración, fuera de `dotnet test`):
- GPU frente a gemela dentro de la tolerancia (medido: volumen ≤ 1,5e-7, IoU ≥ 0,998), vigilando la bajada del hidrograma.
- Mismo hash de la GPU en dos ejecuciones, con y sin render, y con el paso repartido.
- Los milisegundos.

## 12. TR nuevos que faltan (propuesta para la sesión principal)
Registrados por la sesión principal (2026-11-29): la propuesta 011 ya existía como TR-agua-011 (obstáculos dinámicos, de edificios) y no se duplica; 012–014 entran con su número.

| Propuesta | Requisito | Origen |
|---|---|---|
| TR-agua-011 | Obstáculos del agua como cota elevada por celda: editables en la fase 1, por cientos y sin recalcular el mapa, conservando el agua | `construccion/edificios`, regla 10; S-5 P3 |
| TR-agua-012 | Canales más finos que la celda (acequias de 0,5–1 m) como canal de cara, con su ancho y su solera | Hidrología, Pendiente («canales finos por debajo de la celda»); S-7 P4; futura `agua/obras-hidraulicas` |
| TR-agua-013 | El paso del agua puede repartirse en varios fotogramas con resultado idéntico (excepción a S1) | Decisión del usuario del 2026-11-29; `partida/tiempo` |
| TR-agua-014 | GPU con compute obligatoria; el solver de GPU vive fuera de `src/Simulation`, detrás de una interfaz, con gemela en CPU | Decisión del usuario del 2026-11-29; `CLAUDE.md`, Arquitectura |

Además:
- TR-agua-001 y TR-agua-003 pueden salir de `[PREGUNTA]` cuando se apruebe el ADR.
- `mundo/clima` necesita el hietograma de diseño (lluvia repartida en 1–3 h, nunca en un paso): hecho (ADR-0023 D7, propagado a `mundo/clima` el 2026-12-03; TR-clima-007).

## Preguntas abiertas
1. **[PREGUNTA]** Contrastar con el código del prototipo `fused` todo lo marcado **(a contrastar)**: tope del donante de un conducto y almacenamiento de la zanja (la fórmula del caudal, el resumen y la activación quedaron decididos con la gemela y D19, D40 y D42; el tipo de `flow` quedó decidido el 2026-12-02: `float32` de almacén, §2), fórmula de Δt. Lo hace quien escriba las historias, antes de la primera.
2. Cerrada (ADR-0020 D7, 2026-12-03): contrato BT (§8).
3. Cerrada (conflicto C3 resuelto, ADR-0002 D5; propagada a `partida/tiempo` el 2026-11-30): el paso diario de hidrología evalúa con la foto del último paso del día, R pasos después, como paso diario diferido en la fase 3 del paso p + R (§9).
4. Cerrada (usuario, 2026-11-29; ADR-0001 D14): 10 ms por fotograma durante la tormenta repartida, en datos. Medido en S-9.
5. Cerrada (ADR-0020 D3, 2026-12-03): marca por trozo y registro empaquetado TF.
6. Cerrada (ADR-0020 D2, 2026-12-03): largo uniforme `T/n` y planificador SCp (§4, §6).
7. Del ADR-0001 quedan abiertas: duración del soak con la gemela, días de G en el asentamiento (ADR-0009 D13: se fijan midiendo con ventana) y la tolerancia con obstáculos. Cerradas: A1 con `TheGrass.WaterGpu` y guardado de los caudales (D13, D16).
8. **[PREGUNTA]** Humedad (ADR-0013, criterios que no bloquean): evaporación libre de la charca con 10 y 15 días por estación, coste del vertido de la lluvia pendiente fundido en la entrada de lluvia y recarga bajo lámina sobre grava; suma de percolación en trozos que pisan dos tramos.
9. **[PREGUNTA]** Revalidar con R = 8 el pico de la tormenta (4,9 % medido con R = 3).
10. **[PREGUNTA]** Adaptador de GPU (TR-agua-022; revisión del 2026-12-02, M1 a M3): modelo de hilos de render y si hace falta `RenderingServer.CallOnRenderThread`, driver fijado en el proyecto, tamaño del búfer de transferencia para la lámina de 16 MB y la foto de H de 8 MB, e hilo en que llega la retrollamada de `BufferGetDataAsync`. Sin verificar en Godot 4.7.2; se fija y se comprueba al arrancar en la primera historia del agua.
11. Cerrada (usuario, 2026-12-04). Las tormentas repartidas en 1 y 3 h siguen frente a la 2D de 2 m; la referencia se revisa al programar el agua, cuando se midan con el remedio de estabilidad (§11; nota de ADR-0001 del 2026-12-04).

## 13. Humedad del suelo y acuífero (ADR-0013)
- **Dónde:** F2, F3, F4 y F7 en sombreadores del mismo dispositivo y cola que el agua, densos (todo el mapa), en **aritmética entera** de 32 bits (fracciones Q16). La gemela en `Simulation` es la misma aritmética rama a rama. El acuífero (F5) vive en la CPU.
- **Cuándo (A1, subpasos repartidos en el día):** `subpasos_por_dia_natural` = **4**, N = ⌈4 k⌉ subpasos por día de juego repartidos entre los 1.440 pasos; como mucho uno por paso, dentro de la petición del agua de la subfase 2b, tras sus subpasos de agua. El calendario sale solo del número de paso, N y R_h. El último subpaso del día corre en p − **R_h** (R_h = **20**, en `data/`) y en ese paso se piden la foto de H y las sumas de percolación; el cierre las usa y, si no han llegado, espera. Suelo, vegetación y cultivos no se difieren.
- **Unidad fina:** `W_f` en `uint32` en unidades f = 0,1 L / 65 536, más un resto por celda (`uint16`). Todo lo que cruza entre lámina, suelo, acuífero y aportes va en 0,1 L enteros; balance exactamente 0. La percolación se mueve en múltiplos de 4.096 f.
- **Cubo exponencial (D5):** con los coeficientes fijados al inicio del subpaso, W decae de forma exponencial. En la GPU, **dos tablas enteras Q16, φ(x) = (1 − e^−x)/x y ψ(x) = (x − 1 + e^−x)/x²** (paso 2⁻⁸ en x ∈ [0, 16), interpolación lineal; error ≤ 2,3·10⁻⁵), generadas al arrancar en `Simulation` con `DetMath.Exp` y con vector dorado. F7 va explícita, después. No se suben los subpasos para ganar precisión: el error crece con n.
- **Infiltración en dos clases (D4):** la de la tormenta es un evento (pasada del núcleo al empezar, I = mín(lluvia, capacidad, hueco); el exceso queda como lluvia pendiente y se vierte según el hietograma, fundido en la entrada de lluvia del agua); la de la lámina que ya hay es una tasa lenta (× k) en cada subpaso.
- **Acuífero (D6):** V por tramo en `long`; en el cierre, solución exacta con factores de `DetMath` aplicados en enteros, y después los pozos en orden de identificador. La descarga D no entra de golpe: se vierte como aporte igual en cada paso del día siguiente. Tope del hueco: factor por tramo sobre la percolación (sin medir).
- **F7 (D7):** cada cara con el estado del inicio del subpaso, limitada a un cuarto del agua cedible y a un cuarto del hueco; las caras cerradas llegan como máscara (sin medir).
- **Lectura (D8):** foto de H, nunca bloqueante; riego decide con la foto más una capa dispersa de aportes en la CPU. Ningún sistema lee W del solver.
- **Interfaz (D2, D9; nombres propuestos):** `SoilStepInput` dentro de `WaterStepInput` y `TryTakeMoisture` / `WaitMoisture` en `IWaterSolver`. El adaptador no lee `data/` ni decide subpasos.
- **Estado, hash y guardado (D10):** `W_f`, resto, lluvia pendiente, descarga pendiente y resto por tramo, V, percolación en curso, aportes dispersos y última foto de H con su paso (formato: ADR-0012).
