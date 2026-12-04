---
titulo: Spike S-7g — validar el remedio de S-7f (factor_cfl_2d 0,8 y θ 0,9 en la superficie) en el hidrograma y la tormenta de S-4, el coste a 8 km, el conducto C3KF y la compuerta GR
sistema: transversal
estado: borrador
fecha: 2026-12-04
relacionados: [docs/30-investigacion/spike-estabilidad-agua.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/30-investigacion/spike-esquina-canales.md, docs/30-investigacion/spike-compuerta.md, docs/30-investigacion/spike-nucleo-canales.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md, docs/20-arquitectura/agua-nucleo.md]
origen: decisión del usuario (2026-12-04) de adoptar el remedio de S-7f aceptando su coste, con validación previa de lo que S-7f dejó sin medir («Pendiente» 1–3); sesión en paralelo spike-remedio-agua, sin usuario delante
resultado: "pendiente"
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

## Resultados
(pendiente)

## Conclusión
(pendiente)

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — `th_h` = 0,10 m.]
- [PREGUNTA: aplicada la recomendada — V2, V4, V5, C1 y H3, ver la tabla.]
- [PREGUNTA] Falta un TR de estabilidad del núcleo (sesión principal, `/create-architecture`).

## Pendiente (fuera de la lista cerrada)
