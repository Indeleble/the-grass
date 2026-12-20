---
titulo: Spike S-7g — validar el remedio de S-7f (factor_cfl_2d 0,8 y θ 0,9 en la superficie) en el hidrograma y la tormenta de S-4, el coste a 8 km, el conducto C3KF y la compuerta GR
sistema: transversal
estado: borrador
fecha: 2026-12-04
relacionados: [docs/30-investigacion/spike-estabilidad-agua.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/30-investigacion/spike-esquina-canales.md, docs/30-investigacion/spike-compuerta.md, docs/30-investigacion/spike-nucleo-canales.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md, docs/20-arquitectura/agua-nucleo.md]
origen: decisión del usuario (2026-12-04) de adoptar el remedio de S-7f aceptando su coste, con validación previa de lo que S-7f dejó sin medir («Pendiente» 1–3); sesión en paralelo spike-remedio-agua, sin usuario delante
resultado: "PARCIAL — C3KF (t50 59 min) y GR (G1, G4, Courant ≤ 0,97) cumplen; a 8 km θ cuesta −0,8 a −4,5 % por subpaso (por paso, +17–28 % con los subpasos); hash y balance cumplen; th_h no aporta. θ incumple la IoU de la meseta del hidrograma (0,86) y la tormenta frente a int, pero int vacía los charcos (−57 % de volumen frente a la 2D de 0,5 m); frente a 0,5 m el remedio es la única variante con IoU ≥ 0,9 (volumen −11 %)"
---

# Spike S-7g: ¿el remedio de S-7f (`factor_cfl_2d` = 0,8 en el planificador de superficie y θ = 0,9 de de Almeida en el caudal de superficie) mantiene el hidrograma y la tormenta de S-4, el conducto C3KF y la compuerta GR dentro de sus criterios originales, y cuánto cuesta a 8 km?

## Pregunta
El usuario adoptó el remedio de S-7f (2026-12-04). Antes de cerrarlo en ADR-0001 y ADR-0020, cuatro partes:
1. **Hidrograma y tormenta de S-4** (`spike-agua-render-paso-local.md`): con el remedio, ¿siguen en sus criterios (pico, extensión, llegada, volumen y conservación)?
2. **Coste a 8 km** en la GPU (TFx de S-7d), sin acequias, con 200 y con 2.000.
3. **Conducto C3KF** (S-7: vaciado frente a la banda del orificio 44,5–74,2 min) y **compuerta GR** (S-7e: G1 y G4 a media apertura) repetidos con el remedio, porque sus embalses oscilaban.
4. **Variante `th_h`** (θ solo en caras con lámina ≥ `th_h`): ¿cumple igual y abarata?

## Requisitos que lo motivan
| TR | Requisito | Estado |
|---|---|---|
| TR-agua-004, TR-agua-009 | Tormenta y fidelidad del agua 2D (los de S-4) | ya cubiertos por ADR-0001; aquí, con el remedio |
| TR-agua-016 | Canal en caras; planificador SCp (ADR-0020 D4) | conducto y compuerta con el remedio |
| — | Estabilidad del núcleo | `[PREGUNTA] falta un TR de estabilidad del núcleo (lo dejó S-7f para /create-architecture)` |

## Decisiones que alimenta
Las notas propuestas por S-7f para ADR-0001 (D8 α, planificador; `step_fused`) y ADR-0020 (D4), y `agua-nucleo.md` §3–§4. No es un ADR nuevo.

## Restricciones
- Las de S-7f: código desechable fuera de `src/`, parámetros en archivos de la carpeta, sin `Random` ni `DateTime` en la simulación, gemela en `float` (lo que se mide es el esquema), D11 (GPU ≠ gemela bit a bit; tolerancia).
- ADR-0001 (α 0,85, R = 8, 0,1 L, tope del donante, fricción semiimplícita), ADR-0020 (SCp, TFx, C3KF, GR).
- Máquina (una): portátil i7-13700HX (16 núcleos, 24 hilos), 31,7 GB, RTX 4070 Laptop (Vulkan), Windows 11 10.0.26300, .NET 8 `Release`, Godot 4.7.2 mono (dispositivo local, sin render). Estado antes y después de cada tanda con `scripts/estado-maquina.ps1`; con otro `dotnet`/Godot ajeno, CPU > 20 % o GPU > 10 % antes, la tanda se marca **posiblemente contaminada**.
- Sin usuario delante: lo no decidido se aplica con la recomendada y se marca `[PREGUNTA: aplicada la recomendada …]`.
- **Base:** se copia entero `prototypes/spike-estabilidad-agua/` (S-7f, commit a4b881d: `sim/`, `godot/`, `scripts/`); el original no se toca. Como la gemela de S-7f no tiene el valle de S-4, se copia también **la gemela del valle de S-4** (`prototypes/spike-agua-render-paso-local/sim/` → `valle/`, con su referencia de 0,5 m en caché) y se le añade el remedio con la misma expresión que `CanalWater.Inertial` de S-7f (θ con los caudales viejos de las caras vecinas en la misma dirección; en el borde, el propio). Defectos heredados de S-4: la escorrentía es una fracción, no infiltración; la tormenta cae entera en un paso (el caso extremo).

## Opciones (lista cerrada)
Sobre la gemela del valle (`valle/`), todas con pasos de 60 s:
- **int** — la referencia de S-4 tal cual (α 0,7, retardo 1). Es contra lo que S-4 midió la tormenta.
- **a0** — el núcleo de ADR-0001 sin remedio: α 0,85, R = 8, subpasos pares (como el núcleo fusionado de la GPU).
- **rem** — a0 + remedio: planificador con α · 0,8 (= 0,68) y θ 0,9 en todas las caras mojadas.
- **remh** — rem con θ solo en las caras con lámina ≥ `th_h` = **0,10 m** `[PREGUNTA: aplicada la recomendada — 0,10 m: por encima de la escorrentía de la tormenta y de la lámina de 5 cm del mapa de coste, y por debajo de los depósitos que oscilaban (≥ 0,3 m); DA-0,1m se mide como borde]`.

Sobre la gemela de canales (`sim/`) y la GPU (`godot/`): `none`, `rem` (`pa=0.8,theta=0.9`) y `remh` (`pa=0.8,theta=0.9,th_h=0.1`).

## Métricas y criterios (fijados el 2026-12-04, antes de medir)
| # | Métrica | Unidad | Cómo | Criterio | Origen |
|---|---|---|---|---|---|
| V1 | Hidrograma (1 km, crecida de 4 h) frente a la 2D de 0,5 m: error del pico en las caras de 248/496/752 m; IoU de la extensión > 5 cm en la meseta | %, — | `fid --methods a0,rem,remh` | **pico ≤ 5 %, IoU ≥ 0,9** | S-4 (S2 del usuario) |
| V2 | Hidrograma: llegada t50 frente a la referencia | min | ídem | **≤ máx(2 min, 5 %)** | [PREGUNTA: aplicada la recomendada — la misma tolerancia relativa que el pico; S-4 no fijó una] |
| V3 | Tormenta (20 mm en un paso, escorrentía 100 %, 1 km, 3 h) frente a la 2D de 2 m de S-4 (`int`): error del pico en las caras de 248/496/752/992 m; IoU > 5 cm a 1 h | %, — | `tormenta-fid --ref int --methods a0,rem,remh` | **pico ≤ 5 %, IoU ≥ 0,9** | S-4 (S2) |
| V4 | Tormenta: minuto del pico frente a `int` | min | ídem | **≤ máx(2 min, 5 %)** | [PREGUNTA: aplicada la recomendada, como V2] |
| V5 | Volumen al final (hidrograma y tormenta) frente a la referencia; balance | %; 0,1 L | ídem | **\|Δ\| ≤ 1 %; balance 0 exacto** | [PREGUNTA: aplicada la recomendada — 1 %; los candidatos que cumplían en S-4 quedaron en ≤ 0,3 %]; ADR-0001 D4 |
| V6 | Efecto del remedio solo: rem y remh frente a a0 | % | `fid --ref a0`, `tormenta-fid --ref a0` | dato | — |
| V7 | Subpasos totales de rem frente a a0 (hidrograma y tormenta) | % | ídem (`substeps_total`) | dato (S-7f: +13–24 %) | K9 de S-7f, aceptado por el usuario |
| V8 | Hash de la gemela del valle con 16, 16, 8 y 1 hilos | — | `det --methods a0,rem,remh` | **idéntico**; balance 0 | ADR-0001 |
| C1 | Coste en la GPU a 8 km (4.000² celdas; 0, 200 y 2.000 acequias): ms por subpaso de TFx+θ y TFx+θ_h frente a TFx | %, mediana (máx.) de 3 × 200 | `bench=canales mode=remcoste8` | **≤ +5 %** | [PREGUNTA: aplicada la recomendada — el usuario aceptó +4,4 % a 4 km; 5 % es lo que ADR-0001 D15 llama significativo] |
| C2 | Coste por paso con el remedio = ms por subpaso × subpasos (V7) | % | cálculo | dato | — |
| C3 | Hash de la GPU a 8 km entre pasadas (dos instancias y una repartida en 7, TFx+θ); de la GPU en DA, DQ y S2-GR con rem y remh | — | `remcoste8`; `bench=canales mode=estab` | **idéntico**; balance 0 | ADR-0001 D6 |
| K1 | Conducto C3KF (embalse de 60 × 60 m, 1,5 m): t50 de vaciado | min | `conducto --rem …` | **dentro de 44,5–74,2** | S-7 (banda del orificio, C_d 1,0–0,6) |
| K2 | C3KF: cambios de signo en la cara del conducto; celdas negativas; balance | cuentas; 0,1 L | ídem | **0; 0; 0** | S-7 |
| K3 | C3KF: caudal punta, topes del donante, Courant (canal y superficie) | m³/s; cuentas; — | ídem | dato (orificio de manual ≈ 0,8 m³/s) | S-7f |
| G1 | Compuerta GR, S1 (toma desde depósito), media apertura: caudal | m³/s | `gate --which s1 --rem …` | **0,0285–0,0314** | S-7e G1 |
| G4 | GR, S2 (caudal fijo 0,03), media apertura: subida de lámina aguas arriba | m | `gate --which s2 --rem …` | **0,017–0,033** | S-7e G4 |
| G6 | GR: Courant del canal tras 2R, todas las fases (S1 y S2) | — | ídem | **≤ 1,00** | S-7e G6; K1 de S-7f |
| G7 | GR: celdas negativas; cambios de signo en la cara de la compuerta (60 últimos pasos de cada fase abierta); balance | cuentas | ídem | **0; 0; 0** | S-7e G7, G8 |
| G3 | GR: aperturas 0,1 / 0,25 / 0,75 / 0,9 frente a la referencia | — | ídem | dato | S-7e G3 |
| H1 | `th_h`: depósitos DQ, DA, DA-2m, DA-0,3m con remh (K2–K5 de S-7f); DA-0,1m como borde | mm; cociente; cuentas | `estab --which set --rem remh`; `estab --which one --name DA-0.1m` | **amplitud ≤ 5 mm, E ≤ 1, 0 topes, balance 0** (DA-0,1m: dato) | S-7f K2–K5 |
| H2 | `th_h`: hash de la gemela de canales (DA, DQ, S1-GR, S2-GR; 16, 16, 1 hilos) | — | `estab --which det --rem remh` | **idéntico** | S-7f K6 |
| H3 | `th_h`: ¿abarata? | % | C1 | dato: mejora si TFx+θ_h queda ≥ 1 punto por debajo de TFx+θ en N2000 | [PREGUNTA: aplicada la recomendada — 1 punto: por encima del ruido entre pasadas de S-7d/S-7f] |

**Lista de medidas (cerrada; como mucho 3 pasadas cada una):**
1. Valle (CPU): `fid` (a0, rem, remh frente a 0,5 m); `fid --ref a0` (rem, remh); `tormenta-fid --ref int` (a0, rem, remh); `tormenta-fid --ref a0` (rem, remh); `det` (a0, rem, remh).
2. Canales (CPU): `conducto`, `gate --which s1`, `gate --which s2` con none, rem y remh; `estab --which set` y `--which det` con remh; `estab --which one --name DA-0.1m` con rem y remh.
3. GPU: `remcoste8` (8 km, 0/200/2.000, 3 pasadas × 200 subpasos, y hash entre pasadas); `estab` con rem y con remh.

## Plan
1. Copiar S-7f y la gemela del valle de S-4; remedio en `valle/IntWater.cs` (`a0`, `rem`, `remh`); modo `remcoste8` en `godot/Bench.cs`.
2. `scripts/medir-cpu.ps1` (tandas 1 y 2) y `scripts/medir-gpu.ps1` (tanda 3): un lanzamiento cada una, salidas en `resultados/`.
- **Se corta:** render, otras máquinas, la tormenta repartida en horas (S9 de S-4), la tormenta a 4 km (coste de la gemela), el retardo R = 3 frente a 8 por separado.
- **Tiempo máximo:** el de esta sesión.
- Código: `prototypes/spike-remedio-agua/` · Salidas: `prototypes/spike-remedio-agua/resultados/`.

## Registro de ejecución
| Fecha | Commit | Comando | Resultado | Máquina |
|---|---|---|---|---|
| 2026-12-04 | 593ff27 | `scripts/medir-cpu.ps1` (t1-valle, t2-canales) | `resultados/2026-12-04-cpu-t1-valle.txt`, `…-t2-canales.txt` | CPU 2–10 %, GPU 0 %, sin otros `dotnet`/Godot |
| 2026-12-04 | 5a7d6a6 + `remt` | `medir-cpu.ps1 -Only t3-diag` | `…-cpu-t3-diag.txt` | CPU 0–13 %, sin otros |
| 2026-12-04 | 5ee79e1 | `scripts/medir-gpu.ps1` (estab-rem, estab-remh, remcoste8) | `…-gpu-*.txt` | CPU 0–7 %, GPU 0 % antes, sin otros |

**Cambio en cómo se mide (los criterios no cambian):** la tanda t1 mostró que la tormenta fallaba frente a `int` y que `int` y `a0` dejaban la mitad de agua que `rem`. Para saber cuál está bien se añadió **t3-diag (aislamiento, fuera de la lista):** la tormenta frente a la 2D de **0,5 m en coma flotante** (`RefWater` de S-4, paso adaptativo; la misma referencia que el hidrograma) y cada mitad del remedio por separado: **rema** (solo el planificador, α · 0,8) y **remt** (solo θ, α 0,85).

## Resultados
Todo **M** en esta máquina. Gemela en `float`; balance 0 exacto en todas las ejecuciones (valle, canales y GPU).

### 1. Hidrograma de S-4 (crecida, 1 km, frente a la 2D de 0,5 m; `…-t1-valle.txt`, `…-t3-diag.txt`)
| Variante | Pico 248/496/752 m | t50 (ref. 56/76/101 min) | IoU meseta (> 5 cm) | IoU tras la recesión | Subpasos totales | ¿V1/V2? |
|---|---|---|---|---|---|---|
| a0 (ADR-0001 sin remedio) | 0,0 / 0,1 / 0,2 % | 57 / 77 / 104 | **0,929** | 0,430 | 32.794 | cumple |
| **rem** | 0,0 / 0,2 / 0,4 % | 55 / 74 / 102 | **0,862** | **0,782** | 42.258 (**+28,9 %**) | **V1 falla (IoU)**; V2 cumple |
| remh | 0,0 / 0,2 / 0,4 % | 54 / 74 / 102 | 0,861 | 0,775 | 42.282 | ídem |
| rema (solo planificador) | 0,0 / 0,1 / 0,2 % | 57 / 77 / 104 | 0,929 | 0,429 | 40.534 (+23,6 %) | cumple |
| remt (solo θ) | 0,1 / 0,1 / 0,4 % | 55 / 74 / 102 | 0,864 | 0,767 | 34.050 (+3,8 %) | V1 falla |

- El pico y la llegada no cambian (≤ 0,4 %, ≤ 3 min). **La IoU de la meseta baja de 0,929 a 0,862 y la causa es θ** (remt igual; rema no cambia nada): con θ hay un 8 % más de celdas con más de 5 cm en la meseta (19.441 frente a 18.038; la referencia tiene 16.750).
- A la vez, **tras la recesión la IoU sube de 0,43 a 0,78**: sin θ, el núcleo vacía los charcos de la llanura que la referencia conserva (a0 deja 3.982 celdas mojadas; la referencia, 9.259).
- V5 (volumen del hidrograma): **NO MEDIDO** — `fid` no escribe el volumen final; el balance es 0.

### 2. Tormenta de S-4 (20 mm en un paso, escorrentía 100 %, 1 km, 3 h)
Frente a `int` (la referencia de S-4, α 0,7; `…-t1-valle.txt`):

| Variante | Pico 248/496/752/992 m | Minuto del pico (int 25/23/38/2) | IoU 1 h (> 5 cm) | Volumen a 3 h (int 2.246 m³) | ¿V3/V4/V5? |
|---|---|---|---|---|---|
| a0 | +9,9 / +6,4 / +0,3 / **−11,6 %** | 23 / 21 / 43 / **49** | 0,951 | 2.276 (+1,3 %) | falla (pico) |
| **rem** | −6,6 / **−11,1** / −11,0 / −9,4 % | 26 / 24 / 41 / 2 | **0,868** | **4.585 (+104 %)** | **falla** (pico, IoU, volumen; llegada a 752 m: +3 min) |
| remh | −6,7 / −11,2 / −11,1 / −9,4 % | 26 / 24 / 41 / 2 | 0,869 | 4.850 | falla |

Frente a la 2D de **0,5 m en coma flotante** (aislamiento, `…-t3-diag.txt`; volumen de la referencia a 3 h: **5.168 m³**):

| Variante | Error del pico 248/496/752/992 m | IoU 1 h (> 5 cm) | IoU al final (> 5 cm) | Volumen a 3 h | Subpasos |
|---|---|---|---|---|---|
| int (S-4) | −1,7 / +21,0 / +26,0 / −8,1 % | 0,809 | 0,188 | 2.246 (**−57 %**) | 21.706 |
| a0 | +8,0 / +28,7 / +26,3 / −18,8 % | 0,849 | 0,188 | 2.276 (**−56 %**) | 18.244 |
| **rem** | −8,2 / +7,5 / +12,1 / −16,7 % | **0,931** | **0,536** | 4.585 (**−11 %**) | 22.260 (+22,0 % frente a a0) |
| rema | +4,1 / +29,5 / +28,4 / −10,1 % | 0,847 | 0,188 | 2.261 | 23.538 |
| remt | −7,5 / +9,5 / +13,2 / −20,4 % | 0,928 | 0,512 | 4.500 | 17.956 |

- **La referencia de S-4 (`int`) está contaminada por la oscilación de S-7f:** como el depósito DA (que bajaba 247 mm), los charcos y las vaguadas de la llanura se vacían por el ciclo límite de los enteros. `int` y `a0` pierden el 56–57 % del agua que la 2D fina conserva a las 3 h; con θ (rem, remt), el 11 %. Por eso rem «falla» frente a `int`: lo que cambia es que retiene el agua donde la referencia fina también la retiene.
- **Frente a la referencia fina, rem es mejor que int y a0 en todo**: IoU 1 h 0,931 (cumple ≥ 0,9; int 0,809 y a0 0,849 no), volumen −11 % (frente a −56 %), error máximo del pico 16,7 % (frente a 26–29 %). **Ninguna variante de 2 m cumple el pico ≤ 5 % frente a 0,5 m** (es la resolución del terreno: S-4 eligió por eso la 2D de 2 m como referencia de la tormenta).
- θ es lo que cambia la tormenta (remt ≈ rem); el planificador solo (rema) apenas.
- Dato fuera de la pregunta: **a0 (α 0,85 con R = 8, el núcleo aprobado) ya incumple la tormenta frente a `int`** (−11,6 % en la cara de 992 m, pico 47 min tarde); rema no (−10,1 % pero a su minuto). ADR-0001 dejó la tormenta con R = 8 «a revalidar en la primera historia del agua».

### 3. Conducto C3KF y compuerta GR (`…-t2-canales.txt`)
| Métrica | Sin remedio | rem | remh | Criterio |
|---|---|---|---|---|
| K1 C3KF t50 | 56,1 min | **59,0** | 59,0 | 44,5–74,2 → **cumple** |
| K2 C3KF cambios de signo; negativas; balance | 0; 0; 0 | **0; 0; 0** | 0; 0; 0 | cumple |
| K3 C3KF caudal punta; topes; Courant canal / superficie | 2,20 m³/s; 6,1 M; 1,04 / 1,44 | 0,935 m³/s; 0,25 M; 0,93 / 0,66 | 0,935; 0,25 M; 0,93 / 0,66 | dato (orificio ≈ 0,8) |
| G1 GR S1 media apertura | 0,0298 | **0,0298** | 0,0298 | 0,0285–0,0314 → **cumple** |
| G4 GR S2 media apertura, subida | 0,0249 m | **0,0248 m** | 0,0248 m | 0,017–0,033 → **cumple** |
| G6 GR Courant del canal tras 2R (S1 / S2) | 1,21 / 1,02 | **0,97 / 0,83** | 0,97 / 0,83 | ≤ 1 → **cumple** |
| G7 negativas; cambios de signo; balance | 0; 0; 0 | 0; 0; 0 | 0; 0; 0 | cumple |
| G3 aperturas 0,1 / 0,25 / 0,75 / 0,9 | 0,0085 / 0,0206 / 0,0363 / 0,0363 | idénticas | idénticas | dato (como S-7e: 0,75 y 0,9 exactas, 0,25 en el borde, 0,1 corta) |

C3KF y GR siguen dentro de sus referencias con el remedio. El t50 de C3KF casi no cambia (56 → 59 min), aunque el caudal punta cae de 2,2 a 0,94 m³/s (el de antes era la oscilación del embalse). GR da el mismo caudal y la misma subida con y sin remedio: su depósito de 22 cm oscilaba poco.

### 4. Coste a 8 km en la GPU (`…-gpu-remcoste8.txt`; RTX 4070 Laptop, 3 × 200 subpasos)
| Carga 8 km | sin canal | TFx | TFx+θ | TFx+θ_h | ¿C1? |
|---|---|---|---|---|---|
| N0 | 3,016 | 3,055 | 2,919 (**−4,5 %**) | 2,924 (−4,3 %) | cumple |
| N200 | 3,007 | 3,051 | 2,927 (**−4,1 %**) | 2,925 (−4,1 %) | cumple |
| N2000 | 3,003 | 3,033 | 3,007 (**−0,8 %**) | 3,017 (−0,5 %) | cumple |

(ms por subpaso, mediana; el máximo está a ≤ 0,01 ms). Pasadas con una dispersión ≤ 0,3 %.
- **C1 cumple:** a 8 km θ no encarece en ninguna carga (a 4 km, S-7f midió +4,4 % con 2.000 acequias). Como en S-7f, la variante con θ abarata, probablemente por el código que genera el compilador (no se ha investigado).
- **C2 (coste por paso):** ms por subpaso −0,8 a −4,5 % × subpasos +22 % (tormenta) a +29 % (hidrograma) ⇒ **+17 a +28 % por paso** donde manda el agua de superficie. Lo pone el planificador (rema +24 % de subpasos en el hidrograma); θ añade +4 % en el hidrograma (retiene agua más honda).
- **C3:** el hash de la GPU a 8 km es idéntico en dos instancias y en la repartida en 7 (N0, N200 y N2000), con balance 0. En DA, DQ y S2-GR con rem y remh, pasada 1 = 2 = repartida en 7; volumen frente a la gemela 0 a 1,2·10⁻⁶ (D11).

### 5. Variante `th_h` (0,10 m)
- **H1:** cumple en los depósitos: amplitud 1,0–1,5 mm, E 0,94–1,00, 0 topes, nivel de DA 21,7 mm sobre la coronación (= rem). DA-0,1m: 4,0 mm, E 1,00 (= rem, 3,99 mm). **H2:** hash idéntico con 16, 16 y 1 hilos.
- En el valle da lo mismo que rem (hidrograma IoU 0,861; tormenta 0,869): las caras con más de 10 cm son las que cambian el resultado, así que `th_h` no protege la llanura.
- **H3: no abarata** (N2000: −0,5 % frente a −0,8 % de θ; dentro del ruido).

### Hipótesis
| Hipótesis | Estado | Dato |
|---|---|---|
| El remedio no cambia la escorrentía ni la llegada de la crecida (S-7f, «Pendiente» 1) | **REFUTADA en parte**: el pico y la llegada no cambian (≤ 0,4 % y ≤ 3 min), pero sí el agua que queda en la llanura y en las vaguadas | §1, §2 |
| La referencia `int` de S-4 vale para juzgar la tormenta | **REFUTADA**: pierde el 57 % del agua que conserva la 2D fina, por el ciclo límite de los enteros | §2 |
| `th_h` abarata o protege la lámina fina | **REFUTADA** | §4, §5 |
| El remedio arregla C3KF y GR | **CONFIRMADA** | §3 |

## Conclusión
**Veredicto: PARCIAL.** C3KF, GR, coste a 8 km, hash y balance cumplen. Hay dos fallos al pie de la letra y los dos los causa θ: la IoU de la meseta del hidrograma (0,862 < 0,9) y la tormenta frente a `int` (pico −11 %, IoU 0,868, volumen +104 %). El aislamiento frente a la referencia fina muestra que el criterio de la tormenta se fijó contra una referencia contaminada por la misma oscilación que el remedio quita. Frente a la 2D de 0,5 m, el remedio mejora a `int` y a `a0` en extensión, volumen y pico, y es la única variante que cumple IoU ≥ 0,9. La meseta del hidrograma es la única métrica medida contra la referencia fina en la que empeora (0,929 → 0,862), y a cambio la recesión mejora de 0,43 a 0,78. Una sola máquina.

### Recomendación (ordenada por los datos; la elección es del usuario)
1. **Mantener el remedio de S-7f (`factor_cfl_2d` 0,8 + θ 0,9 en la superficie), sin `th_h` (recomendada).** Quita la oscilación y con ella el vaciado artificial de charcos, vaguadas y embalses, cumple C3KF/GR, y a 8 km no encarece el subpaso. Coste real: +17 a +28 % por paso donde manda la superficie. Hay que cambiar el criterio de la tormenta a la referencia fina (ver «Preguntas abiertas») y aceptar la meseta del hidrograma en 0,86.
2. **Solo el planificador (rema).** No cambia el hidrograma ni la tormenta frente a `int`, pero deja el ciclo límite de los enteros (S-7f: los depósitos oscilan 0,3–1,7 m con Rα solo): no sirve para obras hidráulicas.
3. **Sin remedio.** Ya incumple la tormenta frente a `int` con R = 8 (§2) y vacía los charcos.
- `th_h` no se recomienda: no abarata ni cambia el resultado. El parámetro sobra.

### Texto propuesto para las notas (modo admin; parte del de S-7f)
**ADR-0001** (nota posterior):
> **Nota (2026-12-04, S-7f y S-7g):** el núcleo local-inercial tiene dos inestabilidades en agua quieta y honda. (1) Courant 2D: el planificador de superficie usa `α_sup = α · factor_cfl_2d` (`factor_cfl_2d` = 0,8 en datos; α sigue en 0,85); el del canal (cadena 1D) no cambia. (2) Los movimientos enteros con resto sostienen un ciclo límite que vacía depósitos, charcos y vaguadas: el caudal de superficie lleva la difusión θ de de Almeida et al. (2012), con `θ = 0,9` en datos y numerador `θ·q + (1 − θ)·(q_ant + q_sig)/2 − g·h·Δt·S` (caudales viejos de las caras vecinas en la misma dirección; en el borde, el propio). θ se aplica en todas las caras de superficie mojadas, sin lámina mínima, y no en el canal. Balance 0 y hash sin cambios (gemela con 1 y N hilos; GPU entre pasadas, a 8 km incluido). Coste: +22–29 % de subpasos donde manda la superficie; por subpaso, −4,5 a +4,4 % según la carga (S-7f a 4 km, S-7g a 8 km): **+17 a +28 % por paso**. Fidelidad (S-7g): crecida igual en pico y llegada; frente a la 2D de 0,5 m, la tormenta conserva el agua de las vaguadas (volumen −11 % frente a −56 % sin remedio, IoU 0,93). La meseta del hidrograma queda en IoU 0,86. **La tormenta se valida frente a la 2D fina, no frente a la gemela de 2 m sin remedio** (que oscilaba).

**ADR-0020** (nota a D4–D6):
> **Nota (2026-12-04, S-7f y S-7g):** el Courant > 1 al reabrir (S-7e) era la oscilación del depósito, no la velocidad de la compuerta. Con la nota de ADR-0001, GR queda en Courant ≤ 0,97 (S1) y 0,83 (S2), con G1 (0,0298 m³/s) y G4 (0,025 m) dentro de su banda, y C3KF vacía el embalse con t50 = 59 min (banda del orificio 44,5–74,2), sin cambios de signo y con un caudal punta de 0,94 m³/s (antes 2,2, que era la oscilación). SCp no cambia.

**`agua-nucleo.md`:** §3 (`step_fused`: dos lecturas más de `q` por cara de superficie, solo con θ < 1; sin rama por lámina); §4 (planificador: N₁ con `α_sup`; se cierra la opción «a contrastar» de la velocidad); tabla de cifras: añadir el coste por paso con el remedio (+17 a +28 %) y anotar que las cifras de la tormenta de S-4 se midieron sin remedio.

### ADR propuesto
Ninguno nuevo: las notas de arriba y un parámetro en datos (`factor_cfl_2d`, `theta_difusion`; `th_h` no).

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — `th_h` = 0,10 m para medir la variante; resultado: no se adopta.]
- [PREGUNTA: aplicada la recomendada — V2, V4, V5, C1 y H3, ver la tabla.]
- [PREGUNTA: aplicada la recomendada — **la tormenta se valida frente a la 2D de 0,5 m en coma flotante**, con IoU 1 h ≥ 0,9 y volumen como criterios, y el pico como dato: ninguna variante de 2 m baja del 16 % de error del pico frente a 0,5 m, y `int` ya no vale como referencia. Cambia el criterio S2 de S-4 y lo decide el usuario.]
- [PREGUNTA: aplicada la recomendada — **aceptar la IoU 0,86 de la meseta del hidrograma** (< 0,9): pico y llegada iguales, recesión 0,43 → 0,78. Alternativa: averiguar antes por qué θ moja un 8 % más de llanura en la meseta (ver «Pendiente»).]
- [PREGUNTA] Falta un TR de estabilidad del núcleo (sesión principal, `/create-architecture`).

## Revisión (sin agentes: el prompt pide no lanzar subagentes)
- **¿La medición es justa?** Misma gemela, semilla, terreno, caudales, máscara de lluvia y salidas que S-4. El remedio es la misma expresión que la gemela de canales de S-7f (S-7f ya comparó esa gemela con la GPU). Desigualdades: (1) el valle se mide solo en la gemela (CPU); la GPU solo mide el coste y el hash. (2) `a0` usa subpasos pares y R = 8, como el núcleo fusionado, e `int` no, porque es la referencia de S-4 tal cual. (3) El mapa de coste tiene una lámina de 5 cm, por debajo de `th_h`, así que TFx+θ_h casi no aplica θ y aun así cuesta lo mismo que TFx+θ.
- **¿La conclusión se sigue de los datos?** Sí en C3KF/GR, coste y hash. En la tormenta, que `int` esté contaminada se infiere de su volumen frente a la referencia fina en coma flotante (−57 %) y de S-7f (el ciclo límite vacía depósitos). No se midió celda a celda dónde está el agua que falta.

## Pendiente (fuera de la lista cerrada)
1. Por qué θ moja un 8 % más de celdas en la meseta del hidrograma (¿charcos de la llanura llenados en la subida que la referencia fina tampoco vacía?, ¿difusión del frente?). Mapa de diferencias celda a celda frente a la 0,5 m.
2. La tormenta con R = 8 y α 0,85 (a0) incumple frente a `int` en la cara de 992 m (pico 47 min tarde): revisar con la revalidación de R = 8 de ADR-0001.
3. Tormenta repartida en horas (S9 de S-4) y tormenta a 4 km con el remedio, en la GPU.
4. Otras máquinas (D11).

## Destino
Escrita el 2026-12-20 (sesión r439, `.claude/rules/spikes.md`). Adoptado por el usuario el 2026-12-04 (notas de ADR-0001 y ADR-0020). Historias de `production/stories/hidrologia/` salvo que se diga otra cosa. Las tormentas repartidas (M6) van al bloque «Pendiente» de la épica de hidrología (abierta), fila HP1.

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| M1 | Mantener el remedio de S-7f (`factor_cfl_2d` + θ en la superficie), validado aquí | `docs/40-decisiones/adr-0001-metodo-del-agua.md` nota del 2026-12-04; `data/water/core/core.jsonc` | hidrologia | 001, 004, 029b, 031 | A |
| M2 | Variante `th_h` (θ solo con lámina ≥ h) | `docs/40-decisiones/adr-0001-metodo-del-agua.md` nota del 2026-12-04 | — | ninguna | D (motivo: no abarata ni cambia el resultado; el parámetro sobra) |
| M3 | La tormenta de S-4 se valida frente a la 2D de 0,5 m en coma flotante, no frente a `int` | `docs/40-decisiones/adr-0001-metodo-del-agua.md` nota del 2026-12-04, «Validación» | hidrologia | ninguna (criterio de validación del spike, ya aplicado: IoU 0,93 a 1 h) | N/A |
| M4 | Aceptar la IoU 0,86 de la meseta del hidrograma | `docs/40-decisiones/adr-0001-metodo-del-agua.md` nota del 2026-12-04, «Hidrograma» | hidrologia | ninguna (desviación aceptada) | N/A |
| M5 | C3KF y compuerta GR con el remedio: Courant ≤ 0,97, t50 = 59 min, caudal punta 0,94 m³/s | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` nota «2026-12-04: S-7f y S-7g» | obras-hidraulicas | ninguna todavía (OH5, OH7) | B (epica aplazada: obras-hidraulicas, filas OH5 y OH7) |
| M6 | Tormentas repartidas en 1 y 3 h: siguen frente a la 2D de 2 m (pico ≤ 5 %) y la referencia se revisa al programar el agua, cuando se midan con el remedio; con ellas, la tormenta con R = 8 y la tormenta a 4 km en la GPU (Pendientes 2 y 3) | `docs/40-decisiones/adr-0001-metodo-del-agua.md` «Criterios de validación» y segunda nota del 2026-12-04 (decisión del usuario) | hidrologia | ninguna todavía (fila HP1 del bloque «Pendiente») | B (epica aplazada: hidrologia — épica abierta, fila pendiente HP1) |
| M7 | Pendientes 1 (por qué θ moja un 8 % más en la meseta) y 4 (otras máquinas) | `docs/40-decisiones/adr-0001-metodo-del-agua.md` nota del 2026-12-04, «Hidrograma», y nota del 2026-12-07 (R3) | — | ninguna | D (motivo: la 1 la cerró el usuario al aceptar la IoU 0,86 (M4); la 4 depende de tener otro equipo, que ADR-0001 deja como referencia provisional, no de una historia) |
