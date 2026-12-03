---
titulo: Spike S-7f — estabilidad del núcleo del agua (Courant al reabrir una compuerta y depósito profundo que oscila)
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md, docs/20-arquitectura/agua-nucleo.md, docs/30-investigacion/spike-compuerta.md, docs/30-investigacion/spike-nucleo-canales.md, docs/30-investigacion/spike-acequias-libres.md]
origen: decisión del usuario (2026-12-03) antes de las historias del agua; dos problemas que dejó S-7e («Pendiente» 1 y 2); sesión en paralelo spike-estabilidad-agua, sin usuario delante
resultado: "(pendiente de medir)"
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

## Resultados
(pendiente)

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — umbrales K2, K3, K8, K9 y K10, ver la tabla.]
- [PREGUNTA] Falta un TR de estabilidad del núcleo (sesión principal, `/create-architecture`).
