---
titulo: Spike S-7f — estabilidad del núcleo del agua (Courant al reabrir una compuerta y depósito profundo que oscila)
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md, docs/20-arquitectura/agua-nucleo.md, docs/30-investigacion/spike-compuerta.md, docs/30-investigacion/spike-nucleo-canales.md, docs/30-investigacion/spike-acequias-libres.md]
origen: decisión del usuario (2026-12-03) antes de las historias del agua; dos problemas que dejó S-7e («Pendiente» 1 y 2); sesión en paralelo spike-estabilidad-agua, sin usuario delante
resultado: "PARCIAL — dos causas (límite de Courant 2D del esquema y oscilación sostenida por los movimientos enteros); Rα ×0,8 + θ 0,9 las quita y deja la reapertura de GR/GK ≤ 1; incumple K8 con 2.000 acequias (+4,4 %) y K9 (+13–24 % de subpasos)"
---

# Spike S-7f: ¿qué cambio del núcleo local-inercial (ADR-0001) o del planificador SCp (ADR-0020 D4) deja el Courant ≤ 1 al reabrir una compuerta y quita la oscilación de un depósito de agua quieta y profunda, con balance 0, el mismo hash y un coste ≤ 3 % sobre el núcleo TFx?

## Pregunta
Dos partes, con la misma gemela y la misma GPU:
1. **Reapertura (parte B).** S-7e midió Courant 1,02–1,21 al pasar una compuerta de 0 a 1 (F2, GK y GR, S1 y S2). SCp calcula los subpasos con la lámina del resumen k − R; no ve la velocidad. ¿Qué opción lo deja ≤ 1 sin cambiar la respuesta de la compuerta y sin subpasos de más en régimen?
2. **Depósito (parte A).** Un depósito de agua quieta y profunda (0,3–0,7 m) con aporte o aliviadero crece en tablero de ajedrez, con cientos de miles de topes del donante, y pierde 20 cm de nivel (S-7e, prueba de humo de S1). ¿Cuál es la causa (paso, amortiguación, fricción con h grande, término de inercia) y qué remedio la quita, con qué efecto en la conservación, el hash y el coste?

## Requisitos que lo motivan
| TR | Requisito | Estado |
|---|---|---|
| TR-agua-016 | Canal en caras con el largo corregido; planificador SCp | resuelto por ADR-0020 D4; aquí, su Courant en el transitorio |
| — | Estabilidad del núcleo en embalses y tomas (obras hidráulicas, embalse y compuerta) | `[PREGUNTA] falta un TR de estabilidad del núcleo (Courant ≤ 1, sin oscilación numérica) para /create-architecture` |

## Decisiones que alimenta
Notas posteriores a ADR-0001 (D8 α, `step_fused` de `agua-nucleo.md` §3, §4 «a contrastar: si el prototipo añade la velocidad») y a ADR-0020 (D4 planificador, D5/D6 conducto y compuerta). No cambia el formato de datos ni de estado salvo lo que diga la recomendación.

## Restricciones
- `CLAUDE.md`: código desechable fuera de `src/`; parámetros en `sim/canales.params.json`; sin `Random` ni `DateTime`.
- ADR aprobados: ADR-0001 (rejilla de 2 m, local-inercial con fricción semiimplícita, enteros de 0,1 L, tope del donante, α = 0,85, R = 8, `float32` del caudal, D11 hash en la misma máquina y tolerancia GPU–gemela, D15 «≥ 5 % es significativo»); ADR-0020 (SCp, TF + TFx de S-7d, C3KF, GR de S-7e). Una opción que cambie α o el planificador cambia un número aprobado: se mide y se dice.
- Máquina (una sola): portátil i7-13700HX (16 núcleos, 24 hilos), 31,7 GB, RTX 4070 Laptop (Vulkan), Windows 11 10.0.26300, .NET 8 `Release`, Godot 4.7.2 mono (dispositivo local). Estado antes y después de cada tanda con `scripts/estado-maquina.ps1`; si hay otro `dotnet`/Godot ajeno con carga, CPU > 20 % o GPU > 10 % antes, se repite una vez y, si sigue, se marca **posiblemente contaminada**.
- Sin usuario delante: lo no decidido se aplica con la recomendada y se marca `[PREGUNTA: aplicada la recomendada …]`.
- Base: se copia entero `prototypes/spike-compuerta/` (S-7e, commit 7852b6c; parte de S-7c, S-7b, S-7 y la base v1.1); el original no se toca. Del núcleo TFx de S-7d (`prototypes/spike-nucleo-canales/`) se copia solo la opción XL (bit «extendida» del trozo) para medir el coste sobre TFx. Defectos heredados: gemela ≠ GPU bit a bit (`cbrt` frente a `pow`, D11); la gemela de este prototipo calcula en `float` (la de producción en `double` con `DetMath`, nota de ADR-0001 del 2026-12-02): lo que se mide es el esquema, no la aritmética.

## Análisis previo (análisis propio; hipótesis que el spike confirma o refuta)
- **H1 — el depósito es el límite de Courant 2D del esquema.** El núcleo es adelante-atrás en una rejilla escalonada: el caudal nuevo sale de la lámina vieja y la lámina nueva del caudal nuevo. Para la onda lineal (fricción ≈ 0, que es lo que pasa en agua quieta y profunda: el término de fricción va con |q|/h^{7/3}) el factor de amplificación del modo de tablero de ajedrez es estable solo si `C² (sen²(kx·Δx/2) + sen²(ky·Δx/2)) ≤ 1`: en 1D, C ≤ 1; **en 2D, C ≤ 1/√2 ≈ 0,707**. El planificador usa α = 0,85 con la lámina k − R más un margen (`1,1·h + 0,05`): con un depósito de 0,7 m como agua más profunda del mapa, **C ≈ 0,79 > 0,707** (en un depósito de 2 m, 0,81). Predicción: estable con α ≤ 0,75 (C 0,69) e inestable con 0,80 y 0,85; estable en un depósito de una celda de ancho (1D) con α = 0,85; estable si el agua más profunda es otra (río de 1,4 m, con el depósito de 0,7 m: C 0,58). La fricción no lo arregla (no amortigua cuando q → 0) y el término de inercia es el que hace la onda: sin él el esquema es otro.
- **H2 — la reapertura es velocidad, no lámina.** Al abrir con Δη ≈ 12 cm, u ≈ √(2gΔη) ≈ 1,5 m/s en la cara mientras SCp dimensiona con √(gh). Un resumen con velocidad llega R pasos tarde (el pico es inmediato); el planificador sí conoce la edición en el paso en que se aplica (estado de la CPU).

## Opciones (lista cerrada)
**Parte A — depósito** (todas con α = 0,85 salvo Rα):
- **A0** — el núcleo tal cual (referencia).
- **Rθ — difusión θ de de Almeida et al. (2012)** en el caudal de superficie: numerador `θ·q + (1 − θ)·(q_ant + q_sig)/2 − g·h·Δt·S`, con `q_ant` y `q_sig` los caudales viejos de las caras vecinas en la misma dirección (la de antes y la de después en x para las caras este; en y para las sur). θ = 0,9 / 0,8 / 0,7. Fuente: de Almeida, Bates, Freer y Souvignet (2012), *Improving the stability of a simple formulation of the shallow water equations for 2-D flood modeling*, WRR, <https://eprints.soton.ac.uk/356385/2/WRR_2012.pdf>; implementado en Wflow (<https://deltares.github.io/Wflow.jl/dev/model_docs/routing/local-inertial.html>). Solo superficie: el canal es una cadena 1D (C ≤ 1 basta) y su vecino «en la misma dirección» no está definido en un giro.
- **Rf — fricción implícita completa** (q nuevo en el término de fricción, la raíz de la cuadrática) frente a la semiimplícita de hoy. Predicción por H1: no cambia nada.
- **Rα — planificador 2D:** N₁ (superficie, `lado_celda`) con α/√2 = 0,60; N₂ (canal, 1D) sin cambio. Coste: +41 % de subpasos siempre que el agua de superficie más profunda mande.

**Parte B — reapertura** (sobre GR, GK y F2; con SCp):
- **C0** — SCp tal cual (referencia).
- **CV — el resumen lleva la velocidad:** además de la lámina, la mayor `|q|/h + √(gh)` de superficie y de canal del paso k − R (con el margen relativo de 0,1); N = máx(N₁, N₂, N₃, N₄). Es la opción «a contrastar» de `agua-nucleo.md` §4.
- **CE — el planificador ve la edición:** en el paso en que una `ChannelEdit` sube una apertura (o crea ancho) y en los R − 1 siguientes, N₂ × (1 + √2) (cota de la velocidad √(2gΔη) con Δη ≤ h). Determinista: la edición es estado de la CPU.
- **CL — limitador de Courant en la cara:** tras el caudal inercial, `|q| ≤ h·máx(0, β·L/Δt − √(gh))` con β = 1, en todas las caras (superficie y canal). Garantiza C ≤ 1 en la cara salvo que √(gh)·Δt/L ya pase de 1 (eso es del planificador). Análisis propio.
- **CF — limitador de Froude** (Coulthard et al. 2013, CAESAR-Lisflood, doi 10.1002/esp.3478; el de Wflow, misma URL): `|q|/h ≤ Fr·√(gh)`, Fr = 1. De la literatura; no garantiza C ≤ 1 (C ≤ 2·√(gh)·Δt/L) y frena el chorro bajo la compuerta, que es supercrítico.
- **CS — subpasos locales en la cara:** **descartada antes de construir** (análisis propio): exige iterar la cara con la lámina de sus dos celdas actualizada dentro del subpaso, lo que rompe la regla de `agua-nucleo.md` §3 («las dos celdas de una cara calculan el mismo entero» con el estado viejo) y el núcleo fusionado de un despacho por subpaso; en la GPU sería un bucle divergente por hilo. Va a «Pendiente» si ninguna otra cumple.

## Escenarios
- **DA — depósito con aporte y aliviadero:** 40 × 40 m (20 × 20 celdas) de fondo plano a cota 0, muro de 3 m alrededor, lámina inicial 0,70 m; aporte de 0,1 m³/s en una celda del lado oeste; aliviadero de 20 m (10 celdas sumidero en el muro este con la coronación a 0,70 m). 4 h (240 pasos).
- **DQ — depósito cerrado con un bache:** el mismo sin aporte ni aliviadero; una celda central con 1 cm más. 4 h.
- **D1D** — DA de una celda de ancho (1 × 20 celdas de agua): el caso 1D.
- **DA-2m / DA-0,3m** — DA con 2 m y 0,3 m de lámina (coronación a la misma altura).
- **DA-n** — DA con n = 0,105 (× 3).
- **DR** — DA con un «río» de 1,4 m en otra parte del mapa (5 celdas aisladas por muro): el agua más profunda no es el depósito.
- **S1, S2** de S-7e (F2, GK, GR; aperturas 1 → 0,9 → 0,75 → 0,5 → 0,25 → 0,1 → 0 → 1) para la parte B; **S-7c** (`libre --which rectas` y `arcos`), **S-7b/S-7** (`linea`, `conducto`, `compuerta`) para la regresión.

## Métricas y criterios (fijados el 2026-12-03, antes de medir)
| # | Métrica | Unidad | Cómo | Criterio | Origen |
|---|---|---|---|---|---|
| K1 | Courant máximo tras 2R pasos, canal y superficie, todas las fases | — | `canales gate --which s1|s2 --rem …`; `libre --which rectas|arcos --rem …` | **≤ 1,00** en S1 y S2 (F2, GK, GR) y en los casos SCp de S-7c | encargo; S-7 M6 |
| K2 | Depósito: amplitud = máx \|η_i − η̄\| en la última hora (celdas de agua del depósito) | mm | `canales estab --which …` | **≤ 5 mm** en DA, DQ, DA-2m, DA-0,3m | [PREGUNTA: aplicada la recomendada — 5 mm: por debajo de la carga del aliviadero (≈ 2 cm) y de lo que se ve en una celda de 2 m; la resolución es 0,025 mm] |
| K3 | Depósito: amortiguación = energía E = Σ(η_i − η̄)² máxima de la última hora frente a la de la segunda hora | cociente | ídem | **≤ 1** (no crece) | [PREGUNTA: aplicada la recomendada — «no crece»; el valor se informa] |
| K4 | Depósito: topes del donante en las celdas del depósito tras 2R; nivel medio de DA frente al de A0 estable (α 0,70) | cuentas; mm | ídem | 0 topes; nivel: dato | S-7e (síntoma) |
| K5 | Balance; celdas negativas | 0,1 L | ídem en todos | 0 exacto; 0 | ADR-0001 D4 |
| K6 | Hash de la gemela con 16, 16 y 1 hilos | — | `canales estab --which det --rem …` (DA, DQ, S1-GR, S2-GR) | idéntico | ADR-0001 |
| K7 | GPU: pasada 1 = 2 = repartida en 7; volumen GPU frente a gemela | hash; relativo | `bench=canales mode=estab` (DA, DQ, S2-GR) | idéntico; volumen: dato (D11) | ADR-0001 D6, D11 |
| K8 | Coste en la GPU a 4 km (cargas de S-7d: 0, 200 dispersa, 200 agrupada, 2.000 acequias) | ms por subpaso, mediana (máx.) de 3 pasadas | `bench=canales mode=estabcoste` | **≤ +3 % sobre TFx** sin remedio, en las cuatro cargas | [PREGUNTA: aplicada la recomendada — 3 %: con 2.000 acequias TFx queda en +2,9 % y +3 lo deja en ≈ +6 %, dentro del ≤ 10 % de ADR-0020 D3, y por debajo del 5 % que ADR-0001 D15 llama significativo] |
| K9 | Subpasos del planificador frente a C0 | % | gemela, S1, S2, DA | **0 % en régimen** (fases sin edición en los últimos R pasos); en los R pasos tras reabrir: dato | [PREGUNTA: aplicada la recomendada — los subpasos de más se pagan en todo el mapa] |
| K10 | Sin regresión | — | `gate s1/s2`, `linea`, `conducto`, `compuerta`, `libre rectas/arcos` con y sin el remedio elegido | G1 y G4 de S-7e siguen dentro de la banda; ningún criterio que cumplía S-7b/S-7c deja de cumplir; caudal en control y almacenado cambian ≤ 1 % | [PREGUNTA: aplicada la recomendada — 1 %] |
| K11 | Coste de la gemela | ms por paso | S1, DA | dato | — |

**Lista de medidas (cerrada; como mucho 3 pasadas cada una):**
1. Aislamiento (A): DQ y DA con α 0,60 / 0,70 / 0,75 / 0,80 / 0,85; D1D, DA-n, DR, DA-2m, DA-0,3m con α 0,85.
2. Remedios del depósito (A): Rθ (0,9 / 0,8 / 0,7), Rf y Rα en DQ, DA, DA-2m, DA-0,3m.
3. Reapertura (B): C0, CV, CE, CL, CF en S1 y S2 (F2, GK, GR).
4. La combinación elegida (la mejor de A + la mejor de B por los criterios): K1 en S-7c, K6, K10.
5. GPU: K7 y K8 con la combinación elegida (y cada remedio por separado si la combinación no cumple K8).

## Plan
1. Gemela (`sim/`): remedios con un interruptor (`--rem theta=…,cl=…,cf=…,fi=…,pa=…,pv=…,pe=…`), escenarios DA/DQ/…, métricas del depósito; planificador CV/CE.
2. `scripts/medir-cpu.ps1`: tandas 1–4 de una vez.
3. GPU (`godot/`): XL de S-7d (TFx), el remedio elegido en el núcleo, `mode=estab` y `mode=estabcoste`; `scripts/medir-gpu.ps1`.
- **Se corta:** render, otras máquinas, 8 km, tormentas e hidrograma de S-4 con el remedio (van a «Pendiente» si el remedio toca la superficie), enlaces en diagonal.
- **Tiempo máximo:** el de esta sesión.
- Código: `prototypes/spike-estabilidad-agua/` · Salidas: `prototypes/spike-estabilidad-agua/resultados/`.

## Registro de ejecución
| Fecha | Commit | Comando | Resultado | Máquina |
|---|---|---|---|---|
| 2026-12-04 | fda1e40 | `scripts/medir-cpu.ps1` (t1-replica, t2, t3, t4 con CL) | `resultados/2026-12-04-cpu-*.txt` | CPU 0–13 % antes, sin otros `dotnet`/Godot |
| 2026-12-04 | fda1e40 | `medir-cpu.ps1 -Only t1-iso` (repetida: la primera no corrió por un fallo del script) | `…-cpu-t1-iso.txt` | ídem |
| 2026-12-04 | fda1e40 | `medir-cpu.ps1 -Only t4-combinacion` (combinación sin CL) | `…-cpu-t4-combinacion.txt` | ídem; **K11 posiblemente contaminado**: una corrida de diagnóstico (`libre rectas`) se solapó 09:14–09:35 |
| 2026-12-04 | 23bf170 + corrección | `scripts/medir-gpu.ps1` (estab-sin, estab-con, estabcoste) | `…-gpu-*.txt`; la primera tanda (`*-v1-theta-en-canal.txt`) se descarta: el GLSL aplicaba θ también al caudal del canal | CPU 1–16 %, GPU 0–1 % antes |

**Cambios en cómo se mide (los criterios no cambian):**
- Se añadió una **réplica de diagnóstico** del núcleo de superficie (`estab --which replica`: doble precisión, sin muros ni tope, enteros sí/no, θ) para separar el esquema de los enteros. No estaba en la lista; es aislamiento de la tanda 1.
- Se añadió **DA-0,1m** (lámina de 10 cm) como dato, fuera de la lista.
- La tanda 4 se midió con la combinación **sin CL** (`pa=0.8,theta=0.9`), porque la tanda 3 descartó CL (ver B). La variante con CL queda en `…-t4-combinacion-con-cl.txt`.
- K10 se lee con `scripts/comparar.py` (mismo comando sin remedio y con él, línea a línea).
- La variante θ con lámina mínima (`th_h`) quedó programada en la gemela y la GPU, pero **no se midió**: no hizo falta (el vertido al campo lo causaba CL, no θ).

## Resultados

### A — Depósito: aislamiento (tanda 1)
| Caso (α) | Amplitud última hora (mm) | E última/segunda hora | Topes del donante tras 2R | Nivel medio frente a coronación (mm) |
|---|---|---|---|---|
| DQ 0,60 / 0,70 / 0,75 / 0,80 / 0,85 | 940 / 725 / 700 / 1.009 / 969 | 1,13 / 0,97 / 0,39 / 1,01 / 1,00 | 0,2–9,8 M | — |
| DA 0,60 / 0,70 / 0,75 / 0,80 / 0,85 | 660 / 641 / 609 / 906 / 651 | 1,18 / 1,07 / 1,12 / 1,07 / 0,98 | 0,2–6,6 M | −44 / −85 / −94 / −149 / **−247** |
| D1D, DA-n, DR, DA-2m, DA-0,3m (0,85) | 421 / 598 / 624 / 1.787 / 391 | ≈ 1 | 33 k – 11,8 M | −38 / −228 / −96 / −857 / −50 |
| DQ1D con α 0,30 y 0,10 (diagnóstico) | 67 / 60 | 1,06 / 0,90 | 0 | — |

Todas fallan, incluso con α 0,10 y en 1D: **H1 se refuta como causa única.** La réplica (`…-t1-replica.txt`) separa dos causas:

| Réplica 20 × 20 (o 20 × 1), 4 h | Amplitud (mm) |
|---|---|
| coma flotante, α 0,85 | **NaN** (explota) |
| coma flotante, α 0,75 / 0,70 / 0,60 / 0,30 | 1,7–2,8 / 1,2–1,8 / 1,1–1,8 / 0,9–1,5 (estable) |
| coma flotante, 1D, α 0,85 | 1,9–4,7 (estable) |
| **enteros de 0,1 L**, α 0,30 | **100–184** (ciclo límite) |
| enteros, 1D, α 0,85 | crece hasta NaN a los 70 min |
| enteros, α 0,60, θ 0,9 / 0,8 | 0,7–1,0 / 0,2–0,6 |
| coma flotante, α 0,85, θ 0,9 / 0,7 | NaN |

1. **Límite de Courant 2D (H1, confirmada como una de las dos causas).** El esquema adelante-atrás explota en 2D con α 0,85 y es estable con α ≤ 0,75 (C real ≈ 0,69 ≤ 1/√2), y en 1D con 0,85. θ no lo arregla.
2. **Los movimientos enteros con resto sostienen la oscilación (causa nueva, análisis propio).** Con agua profunda la fricción no amortigua (va con |q|/h^{7/3} y q → 0) y el esquema es neutro. El resto por cara retrasa hasta 1 unidad lo que se mueve frente a lo que dice q: ese retraso hace de amortiguación negativa y mantiene un ciclo límite de 10–20 cm con cualquier α. La amplitud no baja con una unidad 100 veces menor en el núcleo completo (`--unit 0.001`: 1.046 mm), porque el tope del donante satura la amplitud cuando ya ha crecido. La fricción implícita (Rf) no cambia nada (tanda 2), como predecía H1.
- El «nivel que baja 20 cm» de S-7e es esta oscilación: el aliviadero solo descarga en las crestas (DA: −247 mm).

### A — Remedios (tanda 2, α 0,85; `…-t2-remedios.txt`)
| Remedio | DQ amp (mm) / E | DA amp / E / nivel (mm) | DA-2m amp / E | DA-0,3m amp / E | Topes |
|---|---|---|---|---|---|
| Rθ 0,9 / 0,8 / 0,7 | 774 / 700 / 700 | 618 / 489 / 484 | 1.142 / 1.021 / 804 | 457 / 444 / 443 | millones |
| Rf | 977 | 719 | 1.679 | 418 | millones |
| Rα 1/√2 (α 0,60) | 843 / 1,13 | 674 / 1,34 | 1.695 | 310 | 0,1–0,5 M |
| Rα ×0,88 + θ 0,9 | 700 | 558 | 1.098 | 1,5 / 1,07 | millones salvo 0,3 m |
| **Rα 1/√2 + θ 0,9** | **1,2 / 1,07** | **1,1 / 0,95 / +21,7** | **1,0 / 1,00** | **1,7 / 0,98** | **0** |
| **Rα ×0,8 (α 0,68) + θ 0,9** | **1,4 / 0,94** | **1,0 / 0,98 / +21,7** | **0,8 / 0,99** | **1,5 / 0,90** | **0** |
| ídem: D1D / DR / DA-n / DA-0,1m | 0,12 / 1,2 / 1,0 / 4,0 mm; E 0,86 / 1,03 / 1,04 / 1,00 | | | | 0 |

- Ningún remedio solo basta: hacen falta **los dos**, Rα para el límite 2D y θ para los enteros.
- **Con Rα ×0,8 + θ 0,9 se cumplen K2–K5 en DA, DQ, DA-2m y DA-0,3m:** amplitud ≤ 1,5 mm (umbral 5), E ≤ 0,99, 0 topes, balance 0 y ninguna celda negativa. El nivel de DA queda 21,7 mm sobre la coronación, que es la carga del aliviadero; con A0 bajaba 247 mm. ×0,88 (α 0,75) no basta: el margen del planificador es fino.
- En los casos fuera de K3 (DR, DA-n, DA-0,1m), E queda en 1,00–1,04 con amplitudes de 1–4 mm: es el ruido estacionario de los enteros. No crece.

### B — Reapertura (tanda 3; `…-t3-reapertura.txt`)
Courant máximo del canal tras 2R, en todas las fases:

| Opción | S1 F2 / GK / GR | S2 F2 / GK / GR | Superficie S1 / S2 | Mayor cambio de Q_control |
|---|---|---|---|---|
| C0 | 1,41 / 1,21 / 1,21 | 1,90 / 1,02 / 1,02 | 0,75 / 0,84–1,24 | — |
| CV | 1,21 / 1,21 / 1,21 | 1,14 / 0,96 / 0,88 | 0,75 / 0,96–1,06 | 5,6 % |
| CE | 1,41 / 1,21 / 1,21 | 1,90 / 0,91 / 0,93 | 0,75 / 0,85–1,24 | 6,0 % |
| CL | 1,00 / 1,00 / 1,00 | 1,00 / 1,00 / 1,00 | 0,75 / 1,00 | **51,9 %** (F2 con 0,1: 0,0206 → 0,0099) |
| CF | 1,24 / 1,21 / 1,21 | 1,71 / 1,02 / 1,02 | 0,75 / 1,21–1,26 | 21,4 % |
| **Rα ×0,8 + θ 0,9 (de A)** | 1,14 / **0,97 / 0,97** | 1,52 / **0,83 / 0,83** | **0,60 / 0,55–0,59** | 5,3 %¹ |
| Rα ×0,8 + θ 0,9 + CL | 1,00 / 0,97 / 0,97 | 1,00 / 0,83 / 0,83 | 0,60 / 0,58 | 21,8 % (F2) |

¹ El 5,3 % es la fase de reapertura de S2-GK: con C0 da 0,0285 y con el remedio 0,0300, que es el caudal de entrada. El resto de fases de GK y GR no cambian (≤ 0,1 %), y G1/G4 de S-7e siguen igual (dentro o fuera de la banda, como antes).

- **H2 se refuta.** El pico de 1,21 de S1 está en la cara del depósito con el canal (celda 2,5) y es **la oscilación del depósito de S1** (6 × 20 m, Courant de superficie 0,75 > 0,707, 50 k topes), no la velocidad de la compuerta. Por eso CV y CE, que miran la compuerta, no lo bajan, y el remedio del depósito sí.
- CL deja el Courant en 1,00 por construcción, pero ahoga el chorro de F2 y en la tanda 4 saca agua al campo (S-7c aislada: PASS → FAIL[M4] en 25 casos; compuerta: 11,6 m³ en el campo con la apertura 1). **Se descarta CL.** CF tampoco baja el pico.
- F2 sigue por encima de 1 (1,14 / 1,52) con aperturas de 0,25 y 0,1 en régimen. No es la reapertura: es el chorro de F2. F2 no es la opción elegida (S-7e recomienda GR).

### Combinación elegida: Rα ×0,8 + Rθ 0,9 (tanda 4; `…-t4-combinacion.txt`)
- **K1 en S-7c:** Courant del canal en régimen ≤ 0,99 (S, U, EM, EMf; aislada y con río); en superficie, ≤ 0,47.
- **K6:** hash de la gemela idéntico con 16, 16 y 1 hilos en DA, DQ, S1-GR y S2-GR, con y sin remedio. Balance 0.
- **K10 (`scripts/comparar.py`):**
  - S-7c: **25 FAIL[M2] → PASS**, 1 FAIL[M2,M3] → FAIL[M3] y **1 PASS → FAIL[M2,M3,M4]** (`recta-45 w=0.5 EMf [aislada]`; EMf no es la recomendada de S-7c). El caudal en régimen no cambia (0,0 %). En arcos, lo almacenado cambia ≤ 2,2 %.
  - S-7b `linea`: todos los cambios de más de 1 % van hacia la referencia. Por ejemplo, SC aislada a 45°: caudal 0,0304/0,0285/0,0269 → 0,0300 en los tres controles y agua en el campo 39,8 → 10,4 m³; D aislada: campo 10,9–16,7 → 0 m³. Las opciones elegidas de S-7b no cambian más del 1 %.
  - S-7 `conducto`: cambia mucho porque **el embalse de 60 × 60 m × 1,5 m también oscilaba** (C3KF: 6,1 M topes; Courant de superficie 1,44). Con el remedio, C3KF pasa de un caudal punta de 2,20 a 0,935 m³/s (el orificio de manual da ≈ 0,8) y de 6,1 M a 0,25 M topes; Courant 0,93/0,66; t50 de 56 a 59 min.
  - `compuerta`: caudal y almacenado ≤ 0,1 %; Courant tras 2R 1,04 → 0,84.
  - Lectura: K10 se incumple al pie de la letra (cambios > 1 %), pero todos van hacia la referencia salvo el caso de EMf.
- **K9 (subpasos frente a C0, en régimen):** +24 % en S1 (68.160 → 84.480), +23 % en S2-GR y +13 % en DA. Es el coste de Rα: N₁ de superficie sube 1/0,8 = +25 % cuando manda el agua de superficie. **K9 (0 %) no se cumple.**
- **K11 (gemela, ms por paso):** S1-GR 2,92 → 3,73; DA 5,36 → 4,15 (sin topes). Dato.

### GPU (dispositivo local, RTX 4070 Laptop; `…-gpu-estab-*.txt`, `…-gpu-estabcoste.txt`)
- **K7:** pasada 1 = 2 = repartida en 7 en DA, DQ y S2-GR, con y sin remedio. Volumen de la GPU frente a la gemela: 0 / 0 / 4·10⁻⁷ con remedio. Sin remedio, DA da −7,9·10⁻³, porque el caos amplifica la diferencia `cbrt`/`pow`. Gemela ≠ GPU bit a bit, como ya se sabía (D11).
- **K8 (ms por subpaso, mediana de 3 × 200; dos tandas, la segunda con el núcleo corregido):**

| Carga 4 km | TFx | +θ | +CL | +θ+CL |
|---|---|---|---|---|
| N0 | 0,764 | −3,7 % | −0,1 % | −3,7 % |
| N200 dispersa | 0,762 | −2,4 % | −0,1 % | −2,6 % |
| N200 agrupada | 0,770 | −3,4 % | −0,1 % | −3,7 % |
| N2000 | 0,787 | **+4,4 %** (1.ª tanda: +4,8 %) | −0,5 % | +3,6 % |

θ lee dos caudales viejos más por cara de superficie. Abarata tres cargas, probablemente por el código que genera el compilador (no se ha investigado), y encarece la de 2.000 acequias en +4,4 %. **K8 (≤ +3 %) se cumple en tres cargas y se incumple en N2000.** Rα no cambia el coste por subpaso: cambia el número de subpasos (K9).

## Conclusión
**Veredicto: PARCIAL.** La causa está aislada y hay un remedio que cumple los criterios de estabilidad (K1 en GR/GK y S-7c, K2–K7), pero incumple dos de coste: K8 con 2.000 acequias (+4,4 %) y K9 (+13–24 % de subpasos en régimen). Las dos incumplen por poco, y la decisión de pagarlas es del usuario. Una sola máquina.

### Recomendación (ordenada por los datos; la elección es del usuario)
1. **Rα ×0,8 + Rθ 0,9 (recomendada).** Es la única combinación medida que quita la oscilación (≤ 1,5 mm, 0 topes, el nivel del aliviadero correcto) y deja el Courant ≤ 1 en GR/GK y S-7c. Corrige de paso el embalse de S-7 y la reapertura de S-7e. Cuesta +25 % de subpasos donde manda el agua de superficie y hasta +4,4 % por subpaso con 2.000 acequias.
2. **Rα 1/√2 + Rθ 0,9.** Cumple igual, con más margen (es el límite analítico), pero cuesta +41 % de subpasos.
3. **Sin remedio.** Los embalses, depósitos y tomas oscilan 0,3–1,8 m y pierden nivel: no vale para obras hidráulicas.
- **CL, CF, CV y CE no se recomiendan:** no bajan el pico, o lo bajan cambiando el caudal y vertiendo agua al campo.

### Propuesta de nota para ADR-0001 (modo admin; la elección es del usuario)
> **Nota (2026-12-04, S-7f):** el núcleo local-inercial tiene dos inestabilidades en agua quieta y profunda. (1) Courant 2D: el planificador de superficie usa `α_sup = α · factor_cfl_2d` (`factor_cfl_2d` = 0,8 en datos; α sigue siendo 0,85); el del canal (cadena 1D) no cambia. (2) Los movimientos enteros con resto sostienen un ciclo límite: el caudal de superficie lleva la difusión θ de de Almeida et al. (2012), con `θ = 0,9` en datos y numerador `θ·q + (1 − θ)·(q_ant + q_sig)/2 − g·h·Δt·S` (caudales viejos de las caras vecinas en la misma dirección; en el borde, el propio). No se aplica al canal. Balance 0 y hash sin cambios. Coste: +25 % de subpasos donde manda la superficie y hasta +4,4 % por subpaso (S-7f).

`agua-nucleo.md` §3 (`step_fused`: dos lecturas más de `q` por cara de superficie) y §4 (planificador: N₁ con `α_sup`; la opción «a contrastar» de la velocidad se cierra: no hace falta).

### Propuesta de nota para ADR-0020 D4 (modo admin)
> **Nota (2026-12-04, S-7f):** el Courant > 1 al reabrir (S-7e) era la oscilación del depósito, no la velocidad de la compuerta. Con la nota de ADR-0001 (S-7f), GR/GK quedan en ≤ 0,97. SCp no cambia: no lleva la velocidad (CV) ni ve la edición (CE).

### ADR propuesto
Ninguno nuevo: son notas a ADR-0001 y ADR-0020, más dos parámetros en datos (`factor_cfl_2d`, `theta_difusion`).

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — umbrales K2, K3, K8, K9 y K10, ver la tabla.]
- [PREGUNTA] Falta un TR de estabilidad del núcleo (sesión principal, `/create-architecture`).
- [PREGUNTA: aplicada la recomendada — Rα ×0,8 + θ 0,9 frente a 1/√2 + θ 0,9: ×0,8 cumple con 16 % menos de subpasos; ×0,88 ya no cumple, así que el margen es fino. Si se quiere margen, 1/√2.]
- [PREGUNTA: aplicada la recomendada — aceptar K8 = +4,4 % con 2.000 acequias: queda por debajo del 5 % de ADR-0001 D15 y del 10 % de ADR-0020 D3, y las otras tres cargas abaratan. Se puede recuperar leyendo `q` de la tesela y su halo en memoria compartida (como SH de S-7d).]
- [PREGUNTA: aplicada la recomendada — aceptar K9 (+25 % de subpasos de superficie): sin Rα el esquema explota en 2D; es el precio del límite de Courant 2D, que no se puede evitar.]
- [PREGUNTA: aplicada la recomendada — dejar F2 fuera del criterio K1: su Courant > 1 es del chorro en régimen, no de la reapertura, y F2 no es la opción elegida en S-7e.]

## Pendiente (fuera de la lista cerrada)
1. **Hidrograma y tormenta de S-4 con el remedio:** θ y α_sup tocan la superficie, así que hay que medir que la escorrentía y la llegada de la crecida no cambian más de lo admitido. Es lo primero antes de adoptarlo.
2. **Coste a 8 km y en la tormenta** con Rα (subpasos) y θ (por subpaso); θ en memoria compartida si K8 importa.
3. Variante `th_h` (θ solo con lámina ≥ h): programada, sin medir. Solo hace falta si la tormenta de S-4 muestra que θ cambia la lámina fina.
4. Otras máquinas (D11).

## Destino
Escrita el 2026-12-20 (sesión r439, `.claude/rules/spikes.md`). Adoptado por el usuario el 2026-12-04 tras S-7g (notas de ADR-0001 y ADR-0020 de esa fecha). Historias de `production/stories/hidrologia/` salvo que se diga otra cosa.

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| E1 | Rα: el planificador de superficie usa `α_sup = α · factor_cfl_2d`; 0,8 el 2026-12-04, **0,7** desde el 2026-12-12 (D12: la opción 2 de esta ficha, con más margen) | `docs/40-decisiones/adr-0001-metodo-del-agua.md` notas del 2026-12-04 y del 2026-12-12; `data/water/core/core.jsonc` (`cfl_surface_factor`) | hidrologia | 001, 003, 031 | A |
| E2 | Rθ: difusión θ = 0,9 en el caudal de superficie, no en el canal | `docs/40-decisiones/adr-0001-metodo-del-agua.md` nota del 2026-12-04; `core.jsonc` (`diffusion_theta`) | hidrologia | 001, 004 (gemela), 029b (GPU) | A |
| E3 | TR de estabilidad del núcleo (antes `[PREGUNTA]`) | `docs/20-arquitectura/requisitos-tecnicos.md:452` (TR-agua-024, resuelto) | hidrologia | 001, 003, 031 | A |
| E4 | El Courant > 1 al reabrir una compuerta era la oscilación del depósito; SCp del canal no cambia | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` nota «2026-12-04: S-7f y S-7g» | obras-hidraulicas | ninguna todavía (OH7) | B (epica aplazada: obras-hidraulicas, fila OH7) |
| E5 | Aceptar K8 (+4,4 % por subpaso con 2.000 acequias) y K9 (+13–24 % de subpasos) | `docs/40-decisiones/adr-0001-metodo-del-agua.md` nota del 2026-12-04, «Coste aceptado» | hidrologia | ninguna (coste aceptado) | N/A |
| E6 | Remedios CL, CF, CV y CE | `docs/40-decisiones/adr-0001-metodo-del-agua.md` nota del 2026-12-04 | — | ninguna | D (motivo: descartados por medida: no bajan el pico o cambian el caudal y vierten agua al campo) |
