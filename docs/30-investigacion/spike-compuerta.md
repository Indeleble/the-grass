---
titulo: Spike S-7e — pérdida local de la compuerta según la apertura
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md, docs/30-investigacion/spike-esquina-canales.md, docs/30-investigacion/spike-acequias-libres.md, docs/30-investigacion/spike-coste-canales.md, docs/10-sistemas/agua/obras-hidraulicas/especificacion.md, docs/20-arquitectura/agua-nucleo.md]
origen: ADR-0020, pregunta 4 (decisión del usuario 2026-12-03, mini-spike antes de la historia de compuertas); sesión en paralelo spike-compuerta, sin usuario delante
resultado: "CONCLUYENTE: F2 no regula (media 96 % del caudal, +5,5 mm); GK y GR dentro de la banda del orificio a media apertura (S1) y de la subida de lámina (S2), balance 0, hash igual en gemela y GPU; GR +0,2–0,55 % de coste; reapertura con Courant 1,02–1,21 en las tres. Recomendada GR (compuerta de fondo, C3KF en la cara)"
---

# Spike S-7e: ¿puede una pérdida local según la apertura, en la cara de la compuerta, hacer que la compuerta del solver del agua (ADR-0001, ADR-0020) regule de forma creíble frente a una compuerta de fondo analítica, estable, con balance 0, determinista y sin coste apreciable?

## Pregunta
Hoy (ADR-0020 D6, F2) la compuerta estrecha el canal de la cara: ancho × apertura. S-7 P3 midió que a media apertura pasa el 100 % del caudal y la lámina aguas arriba sube 6 mm: casi no regula. Se pregunta si una **pérdida local K según la apertura** en la cara (como la del conducto C3KF, ADR-0020 D5) da:
1. una relación caudal/apertura creíble frente a una referencia analítica de compuerta de fondo (orificio);
2. una subida de lámina aguas arriba visible y del orden de la analítica cuando el caudal que llega es fijo;
3. estabilidad (Courant con el planificador SCp), balance 0 y el mismo hash (gemela con 1 y 16 hilos; GPU entre pasadas y con el paso repartido);
4. un coste despreciable frente al núcleo TF;
5. qué parámetros van a `data/` y con qué rango.

## Requisitos que lo motivan
| TR | Requisito | Estado |
|---|---|---|
| TR-ohid-001 | Canal por cara y orden estable de `ChannelEdits` (apertura incluida) | resuelto (ADR-0008 D4, ADR-0020 D1); aquí se añade, si se adopta, la pérdida por cara |
| — | Obras hidráulicas, regla 6 y F2 (compuerta de tres aperturas) | aprobada; `[PREGUNTA] falta un TR propio de la respuesta hidráulica de la compuerta` para la sesión principal |

## Decisiones que alimenta
ADR-0020 D6 (nota posterior) y, si se elige, un cambio de F2 en obras hidráulicas (propagación). La pregunta de diseño (¿qué espera el jugador de «media»?) no es de este spike: se informa lo que da la física y el usuario decide.

## Restricciones
- `CLAUDE.md`: código de spike desechable, fuera de `src/`; parámetros en `sim/canales.params.json`; sin `Random` ni `DateTime`.
- ADR aprobados: ADR-0001 (rejilla de 2 m, local-inercial, enteros de 0,1 L, α = 0,85, R = 8, `float32` del caudal), ADR-0020 (canal de cara con largo, `opening` en milésimas, registro extendido con techo y pérdida, C3KF, SCp, `apply_edits` en la fase 1). Lo que se mida no cambia el formato: el registro extendido ya tiene techo, pérdida y la marca de salida libre.
- Obras hidráulicas, regla 6: tres aperturas en datos (0, `apertura_media`, 1), orden instantánea; «una compuerta no mueve agua». Caso límite 7: cerrada, el agua se acumula, rebosa y rodea.
- Máquina (una sola): portátil i7-13700HX (16 núcleos, 24 hilos), 31,7 GB, RTX 4070 Laptop (Vulkan), Windows 11 10.0.26300, .NET 8 `Release`, Godot 4.7.2 mono (dispositivo local). Otra sesión (S-7d) puede estar midiendo: cada resultado lleva el estado de la máquina antes y después (`scripts/estado-maquina.ps1`) y se repite si había carga.
- Sin usuario delante: lo no decidido se aplica con la recomendada y se marca `[PREGUNTA: aplicada la recomendada …]`.
- Base: no se usa `nuevo-spike.ps1`; se copia entero `prototypes/spike-acequias-libres/` (S-7c, que a su vez parte de S-7 y S-7b: gemela, núcleo TF en la GPU, script de estado de la máquina). Defectos heredados: la gemela no es igual bit a bit a la GPU (`cbrt` frente a `pow`, D11); al cerrar una compuerta el caudal de la cara no se pone a 0 (ADR-0020 D1 lo pide en `apply_edits`; aquí igual en todas las opciones, no se corrige).

## Opciones
Las tres se expresan con lo que ya tiene el registro extendido (ancho, techo `H`, pérdida `K`, salida libre `F`):
- **F2 — ancho × apertura** (lo aprobado, referencia). Sin pérdida.
- **GK — pérdida K(apertura) con el ancho entero.** La cara conserva el ancho; la pérdida `K` en el denominador semiimplícito (como C3K) sale de una tabla por apertura en datos. Tabla inicial (análisis propio): Borda-Carnot de una contracción de fracción de área `r` = apertura con contracción de vena `C_c` = 0,61, `K = (1/(C_c·r) − 1)²`: 0,1 → 236,9; 0,25 → 30,9; 0,5 → 5,19; 0,75 → 1,41; 0,9 → 0,675; 1 → 0 (sin hoja en el agua). Es la propuesta literal del encargo («K por apertura»). Se referencia a la velocidad de la sección llena: regula menos cuando la lámina baja.
- **GR — compuerta de fondo: techo = apertura × profundidad de la acequia, pérdida constante y salida libre** (C3KF aplicado a la cara). La hoja sube: la lámina que conduce la cara se limita a `a = apertura × profundidad_acequia_m`; con `K` = `perdida_compuerta` y salida libre, el régimen da la ley del orificio `Q = C_d·w·a·√(2g·ΔH)` con `C_d = 1/√K`. **La pérdida y la salida libre solo actúan si la hoja toca el agua** (lámina > `a`); si no, la cara es canal abierto. Valor inicial `K` = 2,7 (`C_d` = 0,61, compuerta de arista viva; análisis propio). Cambia F2 (ancho × apertura → altura × apertura), y la marca `F` necesita un valor más («compuerta») para la regla «solo si toca».
- La más simple que podría bastar: GK (un número por apertura, nada más en el núcleo).

**Referencia analítica** (análisis propio, ecuaciones de manual de compuerta de fondo; mismo rozamiento que el solver, canal ancho `q = h^{5/3}·S^{1/2}/n`):
- Compuerta de altura `a`, ancho `w`. Libre si el calado normal aguas abajo es menor que el conjugado del chorro contraído (`C_c·a`, `C_c` = 0,61): `Q = C_d·w·a·√(2g·H₁)`. Si no, sumergida: `Q = C_d·w·a·√(2g·(H₁ − y₂))` con `y₂` el calado normal de `Q`. Si `a` ≥ la lámina, la compuerta no toca el agua: canal sin compuerta.
- Banda: `C_d` 0,5–0,7 [PREGUNTA: aplicada la recomendada — banda de manual de compuerta de fondo libre y sumergida, como la banda del orificio de M9 en S-7].

## Escenarios
- **S1 — toma desde un depósito de nivel casi fijo.** Depósito de 8 × 20 m (fondo 0,5 m bajo la solera) con aporte de 0,1 m³/s y aliviadero de 20 m (celdas sumidero con la coronación a solera + 0,22 m); compuerta en la cara depósito → acequia; acequia recta de 400 m (w = 0,5 m, zanja 0,3 m, pendiente 0,001) que acaba en un sumidero. Aperturas 1 → 0,9 → 0,75 → 0,5 → 0,25 → 0,1 → 0 → 1, 120 pasos (2 h) cada una. Se mide el caudal en el control de 300 m y el nivel del depósito (para la referencia) en los 10 últimos pasos de cada fase. Es el caso en que la apertura reparte caudal: el depósito tiene carga y el sobrante se va por el aliviadero.
- **S2 — acequia con caudal fijo** (el de S-7 P3: 400 m, w = 0,5 m, 0,03 m³/s, compuerta en 200 m). Mismas aperturas. Con caudal fijo la conservación obliga a que pase todo salvo lo que rebose: lo que cambia es la lámina aguas arriba (y el rebose si no cabe).
- **S1-K** — S1 solo a media apertura con GR y `K` = 2,0 / 2,7 / 4,0 (`C_d` 0,71 / 0,61 / 0,5) para el rango en datos.

## Métricas y criterios (fijados el 2026-12-03, antes de medir)
| # | Métrica | Unidad | Cómo | Criterio | Origen |
|---|---|---|---|---|---|
| G1 | S1: caudal a media apertura frente a la banda analítica con el nivel medido del depósito | m³/s | `canales gate --which s1` | dentro de [Q_ref(C_d 0,5), Q_ref(C_d 0,7)] | [PREGUNTA: aplicada la recomendada — banda de manual] |
| G2 | S1: curva Q(apertura) | m³/s y % de Q(1) | ídem | estrictamente decreciente al cerrar; con 0, caudal del canal 0 | encargo («relación creíble»); obras, regla 6 |
| G3 | S1: aperturas 0,1 / 0,25 / 0,75 / 0,9 frente a la banda | — | ídem | dato (cuántas dentro) | aclaración de medida |
| G4 | S2: subida de lámina aguas arriba a media apertura frente a la analítica | m | `canales gate --which s2` | dentro de la banda C_d 0,5–0,7 | [PREGUNTA: aplicada la recomendada] |
| G5 | S2: % del caudal que pasa por la compuerta en régimen; agua en el campo | %, m³ | ídem | dato | aclaración (conservación) |
| G6 | Courant máximo del canal tras 2R pasos, planificador SCp sin suelo de río (peor caso) | — | ídem | ≤ 1 | S-7 M6 |
| G7 | Celdas negativas; cambios de signo del caudal de la cara de la compuerta en los 60 últimos pasos de cada fase abierta | cuentas | ídem | 0 y 0 | ADR-0001 D4; [PREGUNTA: aplicada la recomendada — «sin oscilar» como C3KF] |
| G8 | Balance | 0,1 L | entrado − salido − almacenado | 0 exacto | ADR-0001 D4 |
| G9 | Hash de la gemela | — | `canales gate --which det`: S1 y S2 con GK y GR; 16, 16 y 1 hilos | idéntico | ADR-0001; ADR-0020 D9 |
| G10 | Hash de la GPU; GPU frente a gemela | hash; volumen | `bench=canales mode=gate`: S7 y TF, pasada 1 = 2 = repartida en 7 | idéntico; volumen: dato (D11) | ADR-0001 D6, D11 |
| G11 | Coste de la GPU a 4 km, TF | ms por subpaso, mediana (máx.) de 3 pasadas | `bench=canales mode=gatecoste`: 200 y 2.000 acequias, sin compuertas y con una compuerta GR media por acequia | sobrecoste ≤ 1 % frente a TF sin compuertas [PREGUNTA: aplicada la recomendada — el presupuesto de ADR-0020 D3 ya va justo] | ADR-0020 D3 |
| G12 | Coste de la gemela | ms por paso | S1 | dato | — |
| G13 | Rango de `perdida_compuerta` (GR) | — | S1-K | dato: el que mantiene G1 | aclaración |

Cambios posteriores a los criterios (ningún umbral se mueve; anotados antes de guardar ninguna medida):
1. **S1 sin aliviadero (prueba de humo).** El depósito con aporte y aliviadero (celdas sumidero) oscila: el núcleo local-inercial amplifica un tablero de ajedrez en el agua quieta y profunda del depósito (0,72 m), con cientos de miles de topes del donante, y el nivel baja 20 cm; un depósito grande de 100 × 100 m también oscila. No es la compuerta (pasa con la compuerta abierta). S1 pasa a un **depósito de nivel fijo**: 3 × 10 celdas con el fondo a solera − 0,1 m y la lámina a solera + 0,22 m, que la gemela repone tras cada subpaso (lo repuesto entra en el balance como aporte). Es una condición de contorno solo de la gemela: **G10 (GPU) se mide con S2**. La oscilación del depósito va a «Pendiente».
2. **Caudal de la cara a 0 al cerrar** (ADR-0020 D1, aprobado) en la gemela y en la GPU, para las tres opciones.
3. **Referencia de S2 que no cabe en la zanja:** con apertura 0,1 la subida analítica (0,42–0,82 m) supera la zanja; se informa como «rebosa en la referencia» y se compara si el modelo rebosa, no la subida.

Lista cerrada: G1–G13, como mucho 3 pasadas cada una. `Release`; mismas cargas y aperturas para las tres opciones. Lo que salga fuera va a «Pendiente».

## Plan
1. Gemela (`sim/`): marca de compuerta por cara (la pérdida y la salida libre solo si la hoja toca el agua; la celda no hereda el techo), S1, S2, S1-K, la referencia analítica y el hash.
2. GPU (`godot/`): la misma marca (valor 2 en `F`), equivalencia y coste con compuertas.
3. `scripts/medir-cpu.ps1` y `scripts/medir-gpu.ps1`: una sola tanda cada uno, con el estado de la máquina.
- **Se corta:** render, la animación de la hoja, compuertas en acequias en diagonal o con conducto, varias compuertas en serie, otras máquinas.
- **Tiempo máximo:** el de esta sesión.
- Código: `prototypes/spike-compuerta/` · Salidas: `prototypes/spike-compuerta/resultados/`.

## Registro de ejecución
| Fecha | Commit | Comando | Resultado | Máquina |
|---|---|---|---|---|
| 2026-12-03 | 9512621 | `scripts/medir-cpu.ps1` (s1, s2, sk, det) | `2026-12-03-cpu-{s1,s2,sk,det}.txt` | i7-13700HX, 16 hilos; libre (carga 0–5 %, ningún otro `dotnet`/Godot) |
| 2026-12-03 | 4d8025a | `scripts/medir-gpu.ps1` (gate, gatecoste) | `2026-12-03-gpu-{gate,gatecoste}.txt` | RTX 4070 Laptop, dispositivo local; libre (GPU 0 % antes; reloj tras la medida 2.475 MHz) |

Ninguna medida se repitió: la máquina estaba libre en todas (S-7d no medía).

## Resultados
Todo **M** (medido en esta máquina). Archivos en `prototypes/spike-compuerta/resultados/`. Acequia de 0,5 m, zanja de 0,3 m, pendiente 0,001.

### S1 — toma desde un depósito de nivel fijo (`2026-12-03-cpu-s1.txt`; carga 0,22 m sobre la solera)
Caudal en el control (m³/s, media de los 10 últimos pasos de cada fase) y, entre paréntesis, % del Q(1) de cada opción. Referencia: compuerta de fondo de altura `a` = apertura × 0,3 m con el mismo rozamiento (`C_d` 0,5–0,7; entre paréntesis, % del canal abierto con `C_d` 0,61). Q(1) del modelo 0,0363 frente a 0,0348 analítico (+4 %, igual en las tres).

| Apertura | Referencia | F2 | GK | GR |
|---|---|---|---|---|
| 0,9 | abierta (100 %; la hoja no toca) | 0,0361 (99,7) | 0,0353 (97,4) | 0,0363 (**100**) |
| 0,75 | abierta (100 %) | 0,0358 (98,9) | 0,0344 (94,9) | 0,0363 (**100**) |
| **0,5 (G1)** | **0,0285–0,0314** (87,1) | 0,0348 (95,9) **fuera** | **0,0308 (85,1) dentro** | **0,0298 (82,1) dentro** |
| 0,25 | 0,0208–0,0247 (66,5) | 0,0307 (84,6) fuera | 0,0215 (59,4) dentro | 0,0206 (56,9) fuera por −1 % |
| 0,1 | 0,0111–0,0143 (37,1) | 0,0206 (57,0) fuera | 0,0108 (29,7) fuera por −3 % | 0,0085 (23,5) fuera por −24 % |
| 0 | 0 | 0,0001 | 0,0001 | 0,0001 |

- **G2:** F2 y GK, estrictamente decrecientes. GR, **plana en 1 / 0,9 / 0,75** (la hoja queda por encima del agua: canal abierto) y decreciente después, **igual que la referencia**; el criterio literal («estrictamente») no se cumple, la forma sí.
- **G3** (dentro de la banda o del 100 % de la referencia, 4 aperturas): F2 0/4; GK 1/4 (0,25; regula de más a 0,75 y 0,9, donde una hoja real no toca el agua); GR 2/4 (0,75 y 0,9 exactos; 0,25 en el borde).
- GR a 0,1 (`a` = 3 cm) se queda corto: la cara de 2 m conduce a 3 cm de lámina con rozamiento de Manning en todo su largo, una pérdida que una compuerta real (contracción corta) no tiene.

### S2 — caudal fijo de 0,03 m³/s (`2026-12-03-cpu-s2.txt`)
Pasa el 100 % en las tres mientras cabe (conservación). Lo que regula es la lámina aguas arriba (0,195 m abierta).

| Apertura | Subida de referencia (`C_d` 0,7–0,5) | F2 | GK | GR |
|---|---|---|---|---|
| **0,5 (G4)** | **0,017–0,033 m** | 0,0055 **fuera** | **0,020 dentro** | **0,025 dentro** |
| 0,25 | 0,067–0,131 m | 0,021 fuera | 0,076 dentro | 0,111 dentro (lámina 0,306: rebosa 6,5 m³) |
| 0,1 | 0,42–0,82 m: **rebosa** | 0,071, no rebosa | rebosa (52 m³) | rebosa (93 m³) |
| 0 | rebosa y rodea | rebosa (114 m³) | rebosa (167 m³) | rebosa (209 m³) |

(El campo acumula de una fase a la siguiente: el rebose de la fase 0 incluye el de 0,1.)

### S1-K — rango de `perdida_compuerta` (GR, media apertura; `2026-12-03-cpu-sk.txt`)
| K | `C_d` = 1/√K | Q | Frente a su propia referencia | En la banda (G1) |
|---|---|---|---|---|
| 2,0 | 0,71 | 0,0308 | −2,0 % | sí |
| 2,7 | 0,61 | 0,0298 | −1,7 % | sí |
| 4,0 | 0,50 | 0,0281 | −1,3 % | no (borde: 0,0285) |

El modelo da la ley del orificio con `C_d` ≈ 1/√K con un sesgo de −1,3 a −2 % (el rozamiento de la cara).

### Estabilidad, balance, determinismo y coste
| Métrica | F2 | GK | GR |
|---|---|---|---|
| G6 Courant del canal tras 2R, en régimen (fases sin cambio) | 0,76–1,90 (**1,09–1,90 en la cara estrecha** a 0,25 y 0,1) | ≤ 0,91 | ≤ 0,93 |
| G6 Courant en la fase de reapertura (0 → 1, cara de la compuerta) | 1,21 (S1) / 1,02 (S2) | 1,21 / 1,02 | 1,21 / 1,02 |
| G7 celdas negativas; cambios de signo en la cara (60 últimos pasos) | 0; 0 | 0; 0 | 0; 0 |
| G8 balance (S1, S2, S1-K) | 0 | 0 | 0 |
| G9 hash de la gemela 16/16/1 hilos (S1, S2) | — | idéntico | idéntico |
| G10 GPU pasada 1 = 2 = repartida en 7 (S2; S7 y TF) | idéntico (S7) | idéntico (S7 y TF) | idéntico (S7 y TF) |
| G10 GPU frente a gemela (volumen) | −6,6·10⁻⁷ | 0 a 1,5·10⁻⁶ | 0 |
| G11 coste GPU 4 km, TF, una compuerta por acequia | — | no medido (misma rama que GR, sin techo) | **+0,20 %** (200) / **+0,55 %** (2.000) |
| G12 gemela, ms por paso (S1) | 3,3 | 2,7 | 2,7 |

- El Courant > 1 de la reapertura es de las tres opciones (F2 incluida): al abrir de golpe con 12 cm de desnivel la velocidad sube antes de que el planificador (que solo mira la lámina) la vea; lo absorbe el tope del donante, sin negativos ni oscilación. Es el mismo «a contrastar» de `agua-nucleo.md` §4 que el conducto (Courant 1,42).
- F2 empeora el Courant al estrechar: a 0,1 la cara de 5 cm de ancho lleva el caudal entero.
- GPU (G11): TF sin compuertas +1,0 % (200) y +12,6 % (2.000) frente al núcleo sin canales, como en S-7c; las 2.000 compuertas son 2.000 celdas con registro extendido. 

## Hipótesis
| Hipótesis (origen) | Veredicto | Dato |
|---|---|---|
| Con F2 la media casi no regula (S-7 P3) | **CONFIRMADA** | S1: 95,9 % del caudal (referencia 87 %); S2: +5,5 mm (referencia 17–33 mm) |
| Una pérdida K por apertura (GK) hace que la compuerta regule como una de fondo (encargo, análisis propio) | **CONFIRMADA en 0,25–0,5**; regula de más donde la hoja no toca | S1 0,5 y 0,25 dentro; 0,75/0,9: −5 % y −2,6 % frente a 100 % |
| C3KF aplicado a la cara (GR) reproduce el orificio (propuesta nueva, de S-7 D5) | **CONFIRMADA hasta 0,25**; corto a 0,1 | −1,3 a −2 % frente a su `C_d`; a 0,1 −34 % frente a `C_d` 0,61 |
| El coste es despreciable (el registro extendido ya existe) | **CONFIRMADA** | +0,20 / +0,55 % frente a TF |
| SCp basta para la estabilidad de la compuerta | **CONFIRMADA en régimen; REFUTADA en la reapertura** (las tres opciones) | ≤ 0,93 en régimen; 1,02–1,21 al reabrir |

## Conclusión
**Resultado: CONCLUYENTE** para la pregunta: F2 no cumple G1 ni G4; GK y GR los cumplen, con balance 0, sin oscilar, deterministas en la gemela y en la GPU, y GR con +0,2–0,55 % de coste. G6 no lo cumple ninguna opción en el transitorio de reapertura (no lo causa la pérdida). Una sola máquina; una geometría de acequia (0,5 m, zanja 0,3 m).

**Lo que da la física (para la pregunta de diseño).** Una compuerta de fondo a media altura **no deja pasar la mitad**: desde una toma con 22 cm de carga pasa el 82–90 % del caudal (referencia; GR 82 %, GK 85 %), y con caudal fijo sube la lámina 2–3 cm. Para que pase ≈ la mitad hace falta ≈ un cuarto de altura (57–59 % a 0,25). Lo que el jugador ve: con F2 nada; con GK o GR, menos agua aguas abajo en una toma y la lámina que sube aguas arriba, y a apertura pequeña el agua rebosa y rodea (caso límite 7).

**Revisión de la medición (sin agentes, por el encargo).** ¿Es justa? Las tres opciones comparten escenario, aperturas, planificador y referencia; la referencia es independiente del solver salvo la ley de rozamiento, que se toma del propio solver a propósito (lo que se compara es la compuerta, no el canal). GR se calibra con un solo número de manual (`C_d` 0,61), no con S1; GK con una fórmula de manual sin ajuste. El cambio de S1 (depósito de nivel fijo) se anotó antes de guardar ninguna medida y es igual para las tres. ¿Se sigue la conclusión de los datos? Sí para G1, G4 y el coste; el orden GR/GK es por G3 y por cómo se generaliza, y lo decide el usuario.

### Recomendación (ordenada por los datos; la elección es del usuario)
1. **GR — compuerta de fondo** (recomendada). La hoja limita la lámina de la cara a `apertura × profundidad_acequia_m`; pérdida `perdida_compuerta` y salida libre, solo mientras la hoja toca el agua. Da el orificio con un solo número físico, no regula cuando la hoja queda por encima del agua, cumple G1 y G4 y es C3KF (ADR-0020 D5) aplicado a una cara: techo, K y salida libre ya están en el registro extendido. Coste: una rama más en el núcleo (la marca de salida libre gana un valor «compuerta»), +0,2–0,55 % con 200–2.000 compuertas. Riesgo: corto en aperturas muy pequeñas (≤ 0,1); no cambia el MVP (tres posiciones).
2. **GK — K(apertura) con el ancho entero.** Lo más simple (un número de pérdida por posición, sin rama nueva). Cumple G1 y G4 y es la mejor a 0,1–0,25; pero regula también donde una hoja real no tocaría el agua y su apertura es relativa a la lámina, no a la zanja. Con tres posiciones basta un número: `perdida_compuerta_media` (5,19 para 0,5).
3. **F2 — tal cual.** No cumple G1 ni G4; además estrecha la cara y sube el Courant a 1,1–1,9 en aperturas pequeñas.

**Parámetros a `data/agua/obras-hidraulicas/` (por tipo de compuerta o de acequia):**
- Con GR: `perdida_compuerta` = 2,7 (rango 2,0–4,0, `C_d` 0,71–0,50; medido 2,0–2,7 dentro de la banda, 4,0 en el borde). `apertura_media` (ya existe, 0,5; rango 0,1–0,9) pasa a ser fracción de la altura de la zanja. La altura de la hoja sale de `profundidad_acequia_m` (ya existe): nada más.
- Con GK: `perdida_compuerta_media` = 5,19 (rango sin medir fuera de 0,5; sale de `(1/(0,61·apertura_media) − 1)²`).
- Valores técnicos internos (código, con comentario): la marca «compuerta» del registro y la regla «solo si toca».

### Propuesta de nota para ADR-0020 D6 (modo admin, si el usuario elige GR)
> Nota (S-7e, 2026-12-03). La compuerta se modela como **compuerta de fondo** en la cara (C3KF aplicado a una cara): la apertura limita la lámina que conduce la cara a `apertura × profundidad_acequia_m`, con la pérdida local `perdida_compuerta` (dato, 2,7; rango 2,0–4,0) y salida libre, **solo mientras la hoja toca el agua**; si no, la cara es canal abierto. El ancho de la cara no cambia salvo cerrada (0: sin canal, como D1). El registro extendido de D3 lleva techo, pérdida y la marca de salida libre con un valor más («compuerta»). Medido: a media apertura la toma pasa 0,0298 m³/s, el 82 % de su caudal abierto (referencia de orificio 0,0285–0,0314, el 82–90 % del abierto) y con caudal fijo la lámina sube 2,5 cm (referencia 1,7–3,3); balance 0; hash igual en gemela y GPU; +0,2–0,55 % de coste con 200–2.000 compuertas. Sustituye a «F2 tal cual» de este apartado.

### Propuesta de cambio en obras hidráulicas (vía `/propagate-design-change`)
- **Regla 6:** «Una compuerta no mueve agua: solo cambia el ancho de un canal» → «…: solo cambia por dónde pasa el agua: la hoja sube y baja dentro de la acequia». Cerrada (0), la cara no tiene canal (sin cambio).
- **F2:** `ancho_efectivo = ancho × apertura` → **altura de la hoja** `= apertura × profundidad_acequia_m`; mientras el agua está por encima de la hoja, el paso es un orificio (`Q ≈ C_d·ancho·altura·√(2g·Δh)`, `C_d = 1/√perdida_compuerta`); con la hoja por encima del agua, la compuerta no frena.
- **Parámetros:** añadir `perdida_compuerta` (2,7; 2,0–4,0); `apertura_media` cambia de sentido (fracción de altura), mismo valor y rango.
- **Lo que espera el jugador:** «media» no es la mitad del caudal: frena la toma (≈ 82–90 % con la carga medida) y sube la lámina aguas arriba; las aperturas pequeñas hacen rebosar y rodear (caso límite 7, sin cambio).
- `pruebas.md`: un criterio nuevo de respuesta de la compuerta (S1 a media apertura dentro de la banda del orificio).

### ADR propuesto
No hace falta un ADR nuevo: nota posterior a ADR-0020 D6 (modo admin) y, si cambia F2, propagación a obras hidráulicas. TR: TR-ohid-001 (añade la marca de compuerta) y `[PREGUNTA]` un TR de la respuesta de la compuerta.

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — criterios G1, G4, G7 y G11, ver la tabla.]
- [PREGUNTA: aplicada la recomendada — **GR**] ¿Compuerta de fondo (GR), K por apertura (GK) o F2 tal cual?
- [PREGUNTA: aplicada la recomendada — **mantener `apertura_media` = 0,5**; si se quiere que «media» deje pasar ≈ la mitad desde una toma, 0,25] ¿Qué debe significar «media» para el jugador?
- [PREGUNTA] Falta un TR de la respuesta hidráulica de la compuerta (para `/create-architecture`, sesión principal).

## Pendiente (fuera de la lista cerrada)
1. **Depósito profundo con aporte o aliviadero que oscila** (prueba de humo de S1): tablero de ajedrez creciente en agua quieta de 0,3–0,7 m con el núcleo local-inercial, con cientos de miles de topes del donante. No es de la compuerta, pero afecta a embalses y tomas del MVP: medirlo aparte (¿falta difusión θ de de Almeida?).
2. **Courant de la reapertura** (1,02–1,21, todas las opciones): el planificador no ve la velocidad (`agua-nucleo.md` §4). Se revisa con la historia de compuertas o del conducto.
3. GR en aperturas ≤ 0,1: quitar el rozamiento de la cara bajo la hoja (la contracción es corta) si hiciera falta más allá del MVP.
4. Otras geometrías (acequia de 1 m, zanjas de 0,1–1 m), varias compuertas en serie, compuerta en una cara de largo `T/n` ≠ 2 m: sin medir.
5. Mejora para la base (propuesta para la principal): la marca `GateFace`/`Gate` y la regla «solo si toca» en `Solver.cs` y `GpuCanal.cs`; el caudal a 0 al cerrar (D1) en las dos.

## Destino
Escrita el 2026-12-20 (sesión r467, `.claude/rules/spikes.md`). Adoptado por el usuario el 2026-12-03 (nota de ADR-0020 D6: compuerta de fondo GR). Las filas B van a la épica aplazada `production/epics/obras-hidraulicas.md` (filas OH).

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| G1 | GR: la apertura limita la lámina a `apertura × profundidad_acequia_m`, con pérdida local y salida libre solo mientras la hoja toca el agua; cerrada, caudal 0 | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D6 y nota del 2026-12-03 (S-7e) | obras-hidraulicas | ninguna todavía (OH7) | B (epica aplazada: obras-hidraulicas, fila OH7) |
| G2 | `perdida_compuerta` = 2,7 (2,0–4,0) como dato por tipo de compuerta o acequia | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D10 | obras-hidraulicas | ninguna todavía (OH7 y OH8) | B (epica aplazada: obras-hidraulicas, filas OH7 y OH8) |
| G3 | `apertura_media` = 0,5 (0,1–0,9) cambia de sentido: fracción de la altura de la zanja | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D6 | obras-hidraulicas | ninguna todavía (OH7) | B (epica aplazada: obras-hidraulicas, fila OH7) |
| G4 | Registro extendido de D3 con la marca de salida libre con un valor «compuerta» (valor técnico interno, con comentario en el código) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D3 | obras-hidraulicas | ninguna todavía (OH7) | B (epica aplazada: obras-hidraulicas, fila OH7) |
| G5 | Opciones GK (K por apertura, `perdida_compuerta_media` 5,19) y F2 tal cual | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D6 | obras-hidraulicas | ninguna | D (motivo: el usuario eligió GR; F2 incumple los criterios G1 y G4 de «Métricas y criterios» y GK regula donde la hoja no toca el agua) |
| G6 | Con la compuerta en una cara de conducto solo abierta o cerrada (TR-ohid-003) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D6 («compuerta en una cara de conducto») | obras-hidraulicas | ninguna todavía (OH7) | B (epica aplazada: obras-hidraulicas, fila OH7) |
| G7 | Cambio en obras hidráulicas (regla 6, F2, `perdida_compuerta`, CA-11 reescrito, CA-47 nuevo), ya propagado el 2026-12-03 (cambio admin) | `docs/10-sistemas/agua/obras-hidraulicas/especificacion.md` (regla 6, F2) y `pruebas.md` (CA-11, CA-47); `revisiones.md:9-15` | obras-hidraulicas | ninguna todavía (OH7) | B (epica aplazada: obras-hidraulicas, fila OH7) |
| G8 | TR de la respuesta hidráulica de la compuerta: ya existe, TR-ohid-003, `resuelto` por ADR-0020 D6 con la nota de S-7e | `docs/20-arquitectura/requisitos-tecnicos.md` (TR-ohid-003) | obras-hidraulicas | ninguna | N/A (motivo: TR-ohid-003 ya registrado; TR-ohid-001 añade solo la marca) |
| G9 | Depósito profundo con aporte o aliviadero que oscila (tablero de ajedrez): medido y corregido en S-7f/S-7g con `factor_cfl_2d` y `theta_difusion` | `docs/40-decisiones/adr-0001-metodo-del-agua.md` (nota del 2026-12-04, estabilidad); `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` (nota del 2026-12-04, S-7f y S-7g) | hidrologia | 031 (hidrología, `data/water/core/core.jsonc`, TR-agua-024) | A (historia 031 de hidrología) |
| G10 | Courant de la reapertura 1,02–1,21 | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` (nota del 2026-12-04, S-7f y S-7g) | obras-hidraulicas | ninguna | D (motivo: era la oscilación del depósito, no la velocidad de la compuerta; corregida con la nota de ADR-0020 del 2026-12-04) |
| G11 | GR en aperturas ≤ 0,1 (quitar el rozamiento bajo la hoja) y otras geometrías: acequia de 1 m, zanjas 0,1–1 m, compuertas en serie, cara de largo ≠ 2 m | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D6 | obras-hidraulicas | ninguna todavía (OH13) | B (epica aplazada: obras-hidraulicas, fila OH13) |
| G12 | Rama «compuerta» y regla «solo si toca» en `Solver.cs` y `GpuCanal.cs`; caudal a 0 al cerrar (D1) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D1 y D6 | obras-hidraulicas | ninguna todavía (OH7) | B (epica aplazada: obras-hidraulicas, fila OH7) |
| G13 | Aperturas de MVP: tres posiciones (cerrada, media, abierta); `apertura_media` 0,25 si se quiere que «media» deje pasar ≈ la mitad | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D6 | obras-hidraulicas | ninguna | D (motivo: decisión del usuario del 2026-12-03, nota de S-7e de ADR-0020: `apertura_media` = 0,5 = hoja a media altura, no la mitad del caudal; `especificacion.md:175`) |
