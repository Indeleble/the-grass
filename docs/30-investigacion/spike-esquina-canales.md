---
titulo: Spike S-7 — canales de cara en la esquina en diagonal, conducto bajo muro, compuertas, pozos, shadufs y contrato de extracciones del núcleo del agua
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/20-arquitectura/vision-general.md, docs/20-arquitectura/agua-nucleo.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0013-humedad-y-acuifero.md, docs/40-decisiones/adr-0016-geometria-compartida.md, docs/10-sistemas/agua/obras-hidraulicas/especificacion.md, docs/10-sistemas/agua/riego/especificacion.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md, docs/30-investigacion/spike-agua-cfl-local-acequias.md, docs/30-investigacion/spike-humedad-acuifero-b.md]
origen: prototipo S-7 que pide ADR-0020 «Canales de cara y obras hidráulicas en el solver» (vision-general.md, fila 19); sesión en paralelo spike-esquina, sin usuario delante
resultado: "PARCIAL: esquina con escalera 4-conexa y largo corregido (SC) cumple con río y con planificador que vea la cara corta; diagonal D sin ventaja; conducto como enlace con pérdida y salida libre (C3KF) en la banda del orificio; compuerta por ChannelEdits (la media apenas regula); contrato BT de extracciones con traslados, balance 0 y GPU = gemela en enteros; coste del canal disperso +8 a +38 % (no cumple 5 %, núcleo sin optimizar)"
---

# Spike S-7: ¿puede el solver del agua (ADR-0001, rejilla de 2 m de ADR-0008) llevar las obras hidráulicas del MVP —acequia con esquina en diagonal, conducto bajo muro, compuerta, shaduf— y las extracciones con balance 0, CFL estable por cara, determinismo y un coste aceptable a 4 km?

## Pregunta
Una pregunta técnica, en seis partes (orden del encargo; primero lo que puede descartar opciones):
1. **P1 — Esquina en diagonal (TR-agua-016).** Un canal de cara (ADR-0001 D7; `channelWidth`, `channelBed` por cara, ADR-0008 D4) que sigue una línea a 45° o de pendiente 1:2 ¿lleva el caudal sin fugas al campo ni bloqueos, con la llegada y el almacenamiento de una referencia de 0,5 m? Tres representaciones (opciones S, SC y D, abajo). Decide si se enciende el modo diagonal de E2 (ADR-0016).
2. **P2 — Conducto bajo muro (TR-agua-019, regla 13 de obras hidráulicas).** ¿Admite el solver una cara con canal cuya solera queda bajo la cota de una celda de muro, de forma estable, con balance 0 y un caudal físicamente creíble (vaciado de un embalse)? Hoy `conducto_no_admitido` (hallazgo 11 de `revisiones-extension.md`).
3. **P3 — Compuerta (regla 6, F2).** Tres aperturas como `ChannelEdits` de ancho × apertura: ¿balance 0, determinismo y respuesta física (con 0 el agua se acumula y rebosa o rodea)?
4. **P4 — Extracciones y shaduf (TR-agua-020, TR-riego-003).** ¿Qué contrato del núcleo sirve lo que hay, reparte por igual fracción entre quienes piden a la vez (hidrología, casos límite: «misma fracción de lo que pidió»), no crea agua con el shaduf (toma y descarga 4-vecinas, separación 1) y da en la GPU el mismo resultado entero que la gemela?
5. **P5 — Pozos (TR-agua-018, ADR-0013 D6).** Comprobación de que la extracción del acuífero por tramo, diaria, en orden de identificador, con pozo seco e histéresis, cierra el balance sin pasar por el solver.
6. **P6 — Coste y determinismo a 4 km.** Coste por subpaso del núcleo fusionado con canales (búfer denso y disperso) con N acequias; hash entre pasadas, con 1 y 16 hilos en la gemela, con el paso repartido en fotogramas, y GPU frente a gemela.

## Requisitos que lo motivan
| TR | Requisito | Estado en el registro |
|---|---|---|
| TR-agua-015 | Almacenamiento de los canales de cara en la GPU (denso o disperso) | parcial (ADR-0020) |
| TR-agua-016 | Canal de cara en diagonal: corregir el largo en las esquinas | [PREGUNTA] |
| TR-agua-018 | Extracción de los pozos al acuífero | parcial (reloj diario decidido en ADR-0013 D6) |
| TR-agua-019 | Cara con canal bajo una celda más alta (desagüe de fondo) | [PREGUNTA] |
| TR-agua-020 | Extracción mayor que el agua que hay: contrato del núcleo | [PREGUNTA], bloquea la historia de extracciones |
| TR-ohid-001 | Canal por cara y orden estable de `ChannelEdits` | resuelto (ADR-0008 D4); se usa tal cual |
| TR-riego-003 | Extracciones a lámina desde una celda de acequia atendidas en la fase 2 | activo |

## Decisiones que alimenta
ADR-0020 «Canales de cara y obras hidráulicas en el solver» (vision-general, fila 19). De paso: el modo diagonal de E2 (ADR-0016 D5), `conducto_no_admitido` (extensión de trazado), CA-26 de obras hidráulicas y la pregunta de `agua-nucleo.md` §8.

## Restricciones
- **Premisas de `CLAUDE.md`:** `Simulation` en C# puro; RNG con semilla inyectada, sin `DateTime` ni `Random` globales; valores en datos (aquí `sim/canales.params.json`); código del spike desechable, fuera de `src/`.
- **ADR aprobados:** ADR-0001 (P1: rejilla 2D de 2 m, G en GPU con núcleo fusionado y despacho directo; D4 enteros de 0,1 L y balance 0; D7 canal en caras sin bajar la celda; D8 α = 0,85; D11 hash igual en la misma máquina y con el mismo solver, tolerancia entre G y la gemela; D14 10 ms por fotograma; notas: R = 8, `float32` del caudal como única exención de almacén, hash por solver). ADR-0002 (fases; 2a `agua.entradas` ordena `CellDeltas`). ADR-0004 (enteros; `float` solo en el caudal). ADR-0008 (celda de 2 m; caras E y S; índice de cara 2i + d; canal disperso en la CPU; N1). ADR-0013 (acuífero por tramo en el cierre del día, pozos por identificador, D6; infiltración de la lámina, incluidas las acequias). ADR-0016 (E2: cadena 4-conexa; diagonal apagada hasta ADR-0020; un paso en diagonal solo con las cuatro caras de la esquina libres de muro; diagonal = 2828 mm).
- **Especificaciones (aprobadas):** obras hidráulicas (reglas 3, 6, 7, 8, 13; F1–F4), riego, hidrología (regla 12; reparto a igual fracción), extensión de trazado (reglas 35 y causas).
- **Determinismo:** misma máquina, mismo hash (D11). GPU frente a gemela: tolerancia en lo que es `float`; lo entero se compara bit a bit.
- **Máquina (una sola):** portátil x64 i7-13700HX (16 núcleos, 24 hilos), 31,7 GB, NVIDIA GeForce RTX 4070 Laptop GPU (Vulkan), Windows 11 10.0.26300; .NET 8 `Release`; Godot 4.7.2 mono (dispositivo local de `RenderingDevice`, sin render). Ninguna medida se ha repetido en otra máquina: los tiempos valen para esta.
- **Arranque:** encargo de la sesión principal (2026-12-03). Sin usuario delante: los criterios que no vienen de un documento aprobado se aplican con la opción recomendada y se marcan `[PREGUNTA: aplicada la recomendada …]`.
- **Base de spikes:** no se usa `nuevo-spike.ps1`; se copian solo las piezas necesarias de `spike-humedad-acuifero-b` (base v1.1): plantilla del proyecto Godot, `Directory.Build.props`, la función de cara del núcleo fusionado (`GpuIntWaterFused.face`) y el escenario de acequia de P4 (`Acequia.cs`), reescritos para el contrato por cara de ADR-0008. Ver «Piezas copiadas».

## Opciones
### P1 — Esquina en diagonal
El canal de cara es la cadena de celdas que une las caras con canal: cada celda de la cadena guarda una zanja de ancho `w`, largo `ℓ` y fondo `z_c` (el mínimo de las soleras de sus caras con canal), derivada de la tabla de caras (no es estado nuevo). Almacenamiento: `η = z_c + V/(w·ℓ)` mientras cabe en la zanja; por encima, `z + exceso/Δx²` (como P4 del spike de CFL local). Cada cara con canal suma al caudal de superficie un caudal de zanja de ancho `w` con lámina `máx(η) − solera` (agua-nucleo §6).
- **S — escalera 4-conexa sin corrección** (lo que hay; ADR-0016 E2 con la diagonal apagada). `ℓ = Δx` y gradiente sobre `Δx`. Medido en P4 del spike de CFL local: con 1 m, +9 min de llegada a 300 m. La más simple.
- **SC — escalera 4-conexa con largo corregido.** Mismas caras; cada cara de canal lleva su largo `L_f` (2 m en recta, `Δx/√2` = 1,414 m en un tramo en diagonal, derivado de la cadena: una cara está en tramo diagonal si su cadena gira en las dos celdas que la rodean) y cada celda de la cadena, su largo de zanja `ℓ = L_f`. El gradiente del caudal de zanja usa `L_f`. Sin enlaces nuevos en el solver, pero un largo por cara (o derivarlo en el núcleo). Riesgo: el CFL de esas caras es más estricto (`Δt ≤ α·L_f/√(g·h)`).
- **D — enlace en diagonal.** Entre las celdas (x, y) y (x+1, y+1) (o (x−1, y+1)) un enlace solo de canal (sin superficie), con largo `Δx·√2` y ancho `w`. La cadena salta la celda de esquina. Cambia el núcleo: hasta dos enlaces más por celda, el tope del donante pasa de 1/4 a 1/(4 + enlaces diagonales del donante) para que ninguna celda quede en negativo, y un búfer de enlaces. Regla de ADR-0016: solo si las cuatro caras de la esquina están libres de muro.
- **Ganaría:** la que cumpla los criterios de fidelidad y CFL con menos cambio del núcleo. **Se descarta:** fugas al campo, bloqueos (caudal en régimen < 95 %), CFL > 1 o balance ≠ 0.

### P2 — Conducto bajo muro
Escenario: embalse detrás de un muro de cota elevada (ADR-0001 §7), acequia que lo cruza con la solera en el fondo del embalse.
- **C0 — no admitido** (estado actual, `conducto_no_admitido`). El embalse solo sale por coronación.
- **C1 — ranura:** la celda de muro lleva la zanja hasta su cota (canal abierto que corta el muro). Nada nuevo en el solver. Hidráulicamente es un vertedero de ranura, no un conducto cubierto: con el embalse alto deja pasar más que un conducto.
- **C2 — conducto con techo y ranura de Preissmann:** la cara lleva además la altura del conducto `h_cond` (dato de la obra); la lámina del caudal de zanja se limita a `h_cond`; la celda de muro almacena el conducto (`w·ℓ·h_cond`) y, por encima, una ranura fina de ancho `w_s` (técnica estándar para flujo a presión en un solver de lámina libre). Un campo más por cara; riesgo de inestabilidad por el almacenamiento pequeño de la ranura.
- **Referencias analíticas:** C1, vertedero rectangular `Q = C_d·(2/3)·√(2g)·w·H^1,5`; C2, orificio `Q = C_d·A·√(2g·ΔH)`, con `C_d` 0,6–1,0 (banda de la literatura para entradas de conducto corto; análisis propio).

### P3 — Compuerta
Única opción que respeta F2: `ChannelEdits` con `ancho × apertura` (0, `apertura_media` = 0,5, 1) en la fase 1 del paso siguiente. Nada nuevo en el solver. Se mide la respuesta y el determinismo de los cambios a mitad de partida.

### P4 — Extracciones y shaduf (TR-agua-020)
- **A — `CellDeltas` sumados por celda** (agua-nucleo §2 y §8, recomendada aplicada allí): el núcleo recorta en `apply_sources` y anota lo no servido **por trozo**; el shaduf manda su extracción y su aporte en el mismo paso.
- **A′ — como A, con el aporte del shaduf R pasos después** (cuando se sabe lo servido): el agua del cubo queda «en tránsito» R pasos.
- **B — lista de extracciones por entrada** (celda, quien pide, cantidad), ordenada en 2a: el núcleo suma lo pedido por celda, sirve `mín(pedido, agua)` y lo reparte a igual fracción entre las entradas de la celda (resto mayor por orden de entrada, en enteros), escribe lo servido por entrada y la simulación lo lee con el resumen (R pasos) para ajustar el saldo de cada sistema. Aportes sin cambio.
- **B+T — B más traslados** (toma → descarga): el núcleo sirve la toma como en B y suma lo servido a la descarga en el mismo `apply_sources`, antes del primer subpaso. El shaduf no crea agua y no hay agua en tránsito.
- La opción más simple que podría bastar: A′.

### P5 — Pozos
Única opción (ADR-0013 D6 aprobado): acuífero por tramo en `long`, cierre del día, pozos en orden de identificador, `X_pozo = mín(pedido, tope × k)`, lo no servido queda sin servir, pozo seco con histéresis. No toca el solver. Se comprueba, no se compara.

### P6 — Almacenamiento de los canales en la GPU (TR-agua-015)
- **Denso:** por cara, ancho (u16, cm) y solera (u16, cm) empaquetados: 8 B por celda (32 MB a 4 km), como `agua-nucleo.md` §2.
- **Disperso:** un índice por celda (`int32`, 16 MB, −1 sin canal) a una tabla de canales de la celda (zanja y sus caras E y S). Solo pagan memoria las celdas con canal.
- **Sin canales** (núcleo actual) como referencia de coste.

## Métricas y criterios (fijados el 2026-12-03, antes de medir)
| # | Métrica | Unidad | Cómo se mide | Carga | Criterio | Origen del criterio |
|---|---|---|---|---|---|---|
| M1 | Caudal en régimen en los controles frente a 0,5 m | % | `canales diag` (gemela) | ladera de 400 × 400 m; diagonal 45° y 1:2; w = 0,5 y 1 m; Q = 0,03 / 0,06 m³/s; 2 h | ≤ 5 % | S2 del usuario aplicado a la acequia (spike de CFL local, P4) |
| M2 | Llegada t50 al control más lejano frente a 0,5 m | min y % | ídem | ídem | ≤ 10 % del tiempo de la referencia | [PREGUNTA: aplicada la recomendada — 10 %; P4 dejó la llegada como dato y el retraso de 9 min (+27 %) es lo que TR-agua-016 pide corregir] |
| M3 | Volumen almacenado en el canal frente a 0,5 m | % | ídem | ídem | ≤ 10 % | [PREGUNTA: aplicada la recomendada — 10 %, mismo criterio que M2] |
| M4 | Fuga: agua sobre el campo (fuera de la cadena) | m³ | ídem | ídem | ≤ la de la referencia + 0,1 % del volumen entrado | [PREGUNTA: aplicada la recomendada] |
| M5 | Bloqueo | % del caudal de entrada en el último control | ídem | ídem | ≥ 95 % | aclaración de medida (= M1) |
| M6 | Estabilidad: Courant máximo por cara (`(|u| + √(g·h))·Δt / L_f`) con el Δt del planificador | — | todas las pasadas de la gemela | todas | ≤ 1 | [PREGUNTA: aplicada la recomendada — condición CFL clásica; el planificador usa α = 0,85] |
| M7 | Estabilidad: celdas negativas; veces que salta el tope del donante; cambios de signo del caudal del canal por paso en régimen | cuentas | ídem | todas | 0 negativas; el resto, dato | ADR-0001 D4; aclaración de medida |
| M8 | Balance | unidades de 0,1 L | entrado − salido − almacenado (más saldos y tránsito en P4 y P5) | todas | 0 exacto | ADR-0001 D4 |
| M9 | Conducto: tiempo de vaciado al 50 % frente a la banda analítica | % | `canales conducto` | embalse de 20 × 20 m, 1,5 m de agua, muro de 2 m de grueso y +2,5 m; w = 0,5 m; C1 y C2 (h_cond = 0,5 m; w_s = 5 % y 1 % de w) | dentro de la banda C_d 0,6–1,0 | [PREGUNTA: aplicada la recomendada — banda de la literatura, análisis propio] |
| M10 | Conducto: agua sobre la coronación del muro con el embalse por debajo | m³ | ídem | ídem | 0 | aclaración de medida (sin fugas) |
| M11 | Compuerta: caudal con 0 / 0,5 / 1 y rebose con 0 | m³/s, m³ | `canales compuerta` (cambios en los pasos 120, 240 y 360) | acequia recta de 400 m | balance 0; caudal por el canal con 0 = 0; el resto, dato | F2; aclaración de medida |
| M12 | Extracciones: reparto a igual fracción entre quienes piden a la vez a una celda | unidades | `canales extracciones` (gemela y GPU) | 64 celdas, 3 sistemas, demanda > agua; 1.000 pasos | cada entrada recibe ⌊pedido·servido/total⌋ o +1 (resto mayor) | hidrología, casos límite (elección del usuario, 2026-11-21) |
| M13 | Extracciones: balance con saldos y tránsito; el shaduf no crea agua | unidades | ídem | ídem | 0 exacto | ADR-0001 D4; obras, regla 8 |
| M14 | Extracciones: resultado independiente del orden de llegada | hash | ídem, con las entradas barajadas (semilla fija) antes de ordenar | ídem | idéntico | hidrología («no depende del orden de llegada») |
| M15 | Pozos: balance del acuífero; reparto por identificador; pozo seco con histéresis | unidades, cuentas | `canales pozos` | 1 tramo, 6 pozos, 120 días | balance 0; orden respetado; sin parpadeo | ADR-0013 D6; obras, regla 7 |
| M16 | Coste por subpaso a 4 km | ms GPU: mediana y máx. de 3 pasadas | `bench=canales mode=coste` (dispositivo local, todos los trozos despachados, lámina en todo el mapa) | 2000 × 2000 celdas; N = 0, 200 y 2.000 acequias de 100 celdas | sobrecoste de los canales frente al núcleo sin canales ≤ 5 % con N = 2.000 | [PREGUNTA: aplicada la recomendada — 5 % es el umbral de «ganancia significativa» de D15] |
| M17 | Memoria de los canales en la GPU | MB | cuenta de búferes | 4 km y 8 km | dato | aclaración de medida |
| M18 | Determinismo de la gemela | hash | dos pasadas; 1 y 16 hilos | escenarios de M1, M9, M11 | idéntico | ADR-0001 pautas |
| M19 | Determinismo de la GPU | hash | dos pasadas; paso entero frente a repartido en tramos de 7 subpasos | ídem | idéntico | ADR-0001 D6 y D11 |
| M20 | GPU frente a gemela | hash; diferencia de volumen y celdas distintas | ídem | ídem | lo entero (extracciones, traslados): idéntico; la lámina: dato con la tolerancia de D11 | ADR-0001 D11 y nota del 2026-12-02 |

Cambios posteriores a los criterios (ningún umbral se mueve; se anotan antes de repetir la medida):
1. **Arranque de los R primeros pasos (2026-12-03, antes de cualquier medida guardada).** Error de la gemela: los pasos 0 a R − 1 planificaban con lámina 0; se corrige al resumen del estado inicial (agua-nucleo §4). El Courant (M6) se calcula con el caudal ya recortado por el tope del donante y se informa en dos tramos: los 2R primeros pasos (arranque con el resumen retrasado) y el resto (régimen). El criterio ≤ 1 se aplica al régimen; el arranque se informa como dato (ADR-0001 acepta que el tope del donante absorba el retardo).
2. **Opciones nuevas del conducto (C3, C3K, C3KF), tras la primera pasada de C1 y C2.** C1 y C2 oscilan en el almacenamiento pequeño de la celda de muro. Se añaden: **C3** — un enlace de canal que salta la celda de muro (de la celda anterior a la posterior, largo 4 m, techo `h_cond`), sin tocar el muro; **C3K** — C3 con pérdida local `K` = 1,5 (entrada 0,5 + salida 1,0, valores de manual; `C_d = 1/√K` = 0,82) en el denominador semiimplícito; **C3KF** — C3K con salida libre (ningún extremo cuenta por debajo de media altura del conducto en la pendiente, como la carga de un orificio). Mismos criterios M8–M10.
3. **Referencia de 0,5 m y carga «con río» (2026-12-03, tras la primera pasada de P1).** La referencia de 0,5 m arrancando en seco con R = 8 desbordó su propia zanja (w = 0,5 m: no llegó agua al control; resultado guardado en `2026-12-03-linea.txt`). La referencia es la verdad de comparación: se repite con R = 1 (como P4 del spike de CFL local). Las candidatas siguen con R = 8 y se miden con dos cargas: **aislada** (la acequia sola fija el paso: peor caso) y **con río** (el paso lo fija el agua más profunda del mapa, 1,4 m, como en el mapa de 4 km). Los criterios M1–M7 se aplican a las dos.
4. **Referencia alineada con la rejilla (2026-12-03, tras la segunda pasada de P1).** Con R = 1 la referencia en escalera de 0,5 m sigue desbordando con w = 0,5 m (no llega agua: `2026-12-03-linea-r1-conrio.txt`) y pierde un 10 % al campo con w = 1 m a 45°: una escalera de 0,5 m tiene el mismo defecto que se mide (conduce por caras de 0,5 m con la pendiente dividida por √2). Un canal recto debe comportarse igual a cualquier ángulo, así que la verdad de comparación pasa a ser **el mismo canal (ancho, largo, pendiente, zanja, caudal) alineado con la rejilla a 0,5 m**, con R = 1. Los resultados contra la referencia en escalera quedan guardados como dato.

Reglas de medida: `Release`; tiempos de GPU con 30 subpasos de calentamiento y 3 pasadas de 200 subpasos (mediana y máximo de las medianas); misma carga y semilla en todas las opciones; R = 8 con la cola de resúmenes en la gemela (los subpasos del paso k salen de la lámina máxima del paso k − 8); α = 0,85. Lista cerrada: M1–M20, como mucho 3 pasadas cada una. Lo que salga fuera va a «Pendiente».

## Plan
1. Gemela `sim/` (consola .NET, sin Godot): solver de canales de cara con S, SC, D, C1, C2, compuerta por `ChannelEdits`, extracciones A/A′/B/B+T y acuífero de pozos; referencia de 0,5 m con la zanja tallada (mismo solver sin canales).
2. P1 primero (puede descartar S/SC/D), después P2, P3, P4, P5.
3. GPU (`godot/`, dispositivo local): núcleo fusionado con canales (denso, disperso, con y sin enlaces D) y `apply_sources` con B+T; coste a 4 km, hash entre pasadas y frente a la gemela.
4. Un solo script por banco (`scripts/medir-cpu.ps1`, `scripts/medir-gpu.ps1`) que escribe en `resultados/`.
- **Se corta:** render, el regulador de fotogramas, activación dispersa de trozos (el coste se mide con todos los trozos: es el peor caso y el sobrecoste relativo es lo que se compara), infiltración de las acequias (ADR-0013 la resuelve sobre la lámina, igual con y sin canal), 8 km medido (solo la cuenta de memoria), otras máquinas.
- **Tiempo máximo:** el de esta sesión. Si se agota, se cierra con lo medido.
- Código: `prototypes/spike-esquina-canales/` · Salidas: `prototypes/spike-esquina-canales/resultados/`.

## Piezas copiadas y sus defectos conocidos
| Pieza | Origen | Uso aquí | Defectos que se heredan |
|---|---|---|---|
| Plantilla del proyecto Godot (`project.godot`, `main.tscn`, `Directory.Build.props`, csproj) | `spike-humedad-acuifero-b/godot` (base v1.1) | Banco de GPU en dispositivo local | Despacho indirecto inutilizable en 4.7.2 (no se usa) |
| Función de cara del núcleo fusionado (`face`) y su gemela | `GpuIntWaterFused.cs`, `IntWater.cs` | Caudal de superficie | La gemela no es igual bit a bit a G (`pow` frente a `Cbrt`, D11) |
| Escenario de acequia (ladera, referencia de 0,5 m con zanja tallada, controles) | `spike-humedad-acuifero-b/sim/Acequia.cs` (P4 del spike de CFL local) | P1 | La zanja era por celda; aquí se deriva de las caras (ADR-0008 D4) |

## Registro de ejecución
| Fecha | Commit | Comando | Resultado (`resultados/`) | Máquina |
|---|---|---|---|---|
| 2026-12-03 | 9e60c40 | `scripts/medir-cpu.ps1` (linea, conducto, compuerta, fuentes, pozos, det) | `2026-12-03-{linea,conducto,compuerta,fuentes,pozos,det}.txt` | i7-13700HX, 16 hilos; 1 proceso `dotnet` ajeno a la sesión (sin carga medible) |
| 2026-12-03 | 6affebc + `writeonly` corregido (e4578ff) | `scripts/medir-gpu.ps1 -Only equiv` | `2026-12-03-gpu-equiv.txt` | RTX 4070 Laptop, driver 581.57, dispositivo local; la línea de CPU corría a la vez (la equivalencia no mide tiempos) |
| 2026-12-03 | 24fd8a4 | `scripts/medir-cpu.ps1 -Only linea -Tag -r1-conrio` | `2026-12-03-linea-r1-conrio.txt` (referencia en escalera, descartada: cambio 4) | ídem |
| 2026-12-03 | e4578ff | `scripts/medir-gpu.ps1 -Only fuentes` | `2026-12-03-gpu-fuentes.txt` | GPU sola |
| 2026-12-03 | e4578ff | `scripts/medir-gpu.ps1 -Only coste` | `2026-12-03-gpu-coste.txt` | máquina libre (la tanda de CPU ya había terminado); reloj de la GPU tras la medida 2.475 MHz |
| 2026-12-03 | fa6efe5 | `scripts/medir-cpu.ps1 -Only linea -Tag -ref-alineada` | `2026-12-03-linea-ref-alineada.txt` (P1 definitivo) | i7-13700HX |

## Resultados
Todo **M** (medido en esta máquina), salvo lo marcado **E** (cuenta). Archivos en `prototypes/spike-esquina-canales/resultados/`.

### P1 — Esquina en diagonal (`2026-12-03-linea-ref-alineada.txt`)
Ladera de 300 m de acequia, zanja de 0,3 m, pendiente 0,001 a lo largo y 0,01 hacia el campo, 2 h; controles a 75/150/225 m. Referencia: el mismo canal alineado con la rejilla a 0,5 m (cambio 4): t50 en 225 m = 11 min (w = 0,5) y 10 min (w = 1); almacenado 28,7 y 55,8 m³; agua en el campo 0,75 y 1,51 m³. La tabla da el control más lejano (225 m); el caudal en régimen llega al 100 % en **todas** las candidatas (M1 y M5 se cumplen siempre: error ≤ 1,3 %, ninguna bloquea). t50 se mide al minuto: 10 % son 1 min.

| Línea, w | Opción | Carga | Llegada t50 (M2 ≤ 10 %) | Almacenado (M3 ≤ 10 %) | Campo, m³ (M4) | Courant en régimen (M6 ≤ 1) | Subpasos en 2 h | Cumple M1–M7 |
|---|---|---|---|---|---|---|---|---|
| 45°, 0,5 | S | aislada / con río | +55 % / +55 % | +52 % / +50 % | 0 / 0 | 0,87 / 0,37 | 6.981 / 16.800 | no / no |
| | SC | aislada / con río | +55 % / 0 % | +137 % / −3,5 % | **39,8** / 0 | **1,67** / 0,52 | 7.434 / 16.800 | no / **sí** |
| | SC* | aislada / con río | +9 % / 0 % | −2,2 % / −3,7 % | 0 / 0 | 0,89 / 0,37 | 9.489 / 23.760 | **sí / sí** |
| | D | aislada / con río | +9 % / 0 % | −1,6 % / −4,0 % | 0,13 / 0 | 0,63 / 0,26 | 6.776 / 16.800 | **sí / sí** |
| 45°, 1 | S | aislada / con río | +70 % / +70 % | +56 % / +54 % | 0 / 0 | 0,87 / 0,37 | | no / no |
| | SC | aislada / con río | +60 % / +10 % | +97 % / −0,9 % | **53,1** / 0 | **1,70** / 0,51 | | no / **sí** |
| | SC* | aislada / con río | +20 % / +10 % | +0,5 % / −1,1 % | 0 / 0 | 0,89 / 0,37 | | no (t50) / **sí** |
| | D | aislada / con río | +40 % / +10 % | +20 % / −1,4 % | **10,9** / 0 | 0,63 / 0,26 | | no / **sí** |
| 1:2, 0,5 | S | aislada / con río | +45 % / +45 % | +42 % / +40 % | 0 / 0 | 0,88 / 0,37 | | no / no |
| | SC | aislada / con río | +55 % / 0 % | +39 % / −3,7 % | **11,2** / 0 | **1,24** / 0,49 | | no / **sí** |
| | SC* | aislada / con río | +9 % / 0 % | −2,3 % / −3,7 % | 0 / 0 | 0,89 / 0,37 | | **sí / sí** |
| | D | aislada / con río | +18 % / +9 % | +8,6 % / +6,1 % | 0,21 / 0 | 0,88 / 0,37 | | no / **sí** |
| | DC | aislada / con río | +36 % / 0 % | +24 % / −3,8 % | **7,4** / 0 | 0,96 / 0,40 | | no / **sí** |
| 1:2, 1 | S | aislada / con río | +60 % / +60 % | +46 % / +44 % | 0 / 0 | 0,88 / 0,37 | | no / no |
| | SC | aislada / con río | +60 % / +10 % | +40 % / −1,1 % | **20,6** / 0 | **1,22** / 0,49 | | no / **sí** |
| | SC* | aislada / con río | +20 % / +10 % | +0,4 % / −1,1 % | 0 / 0 | 0,89 / 0,37 | 9.015 / 22.560 | no (t50) / **sí** |
| | D | aislada / con río | +60 % / +20 % | +38 % / +9,0 % | **15,1** / 0 | 0,89 / 0,36 | | no / no (t50) |
| | DC | aislada / con río | +50 % / +10 % | +31 % / −1,2 % | **16,7** / 0 | 0,98 / 0,39 | | no / **sí** |

- **S (lo que hay) no cumple en ningún caso:** almacena un 40–56 % más y llega un 45–70 % más tarde que el canal recto. Confirma TR-agua-016 y el +27 % que P4 había visto con 1 m.
- **La corrección del largo arregla la fidelidad** (SC, SC*, DC con río: almacenado −1 a −4 %, llegada 0–10 %).
- **Pero el largo corto exige su CFL.** Con la acequia como agua más profunda (carga aislada) y el planificador de hoy (solo Δx), SC se sale (Courant 1,2–1,7) y desborda al campo 11–53 m³. SC* (el planificador usa el largo más corto) es estable siempre, a cambio de +36 % de subpasos en esa carga y +41 % en la carga con río, **para todo el mapa** (el planificador es global). Con río, SC sin tocar el planificador ya es estable (0,49–0,52): el río fija un Δt que cubre la cara corta mientras la lámina de la acequia sea menor que la mitad de la del cauce, aproximadamente (**E**: √(1,59/0,35) / √2 ≈ 1,5).
- **D (enlace en diagonal) no aporta sobre SC:** a 45° iguala a SC con río, pero en 1:2 sin corregir llega un 20 % tarde (el camino ortogonal + diagonal es un 8 % más largo que la recta) y corregido (DC) da lo mismo que SC. Además, en la carga aislada D y DC desbordan en el arranque (7–17 m³): el tope del donante pasa a 1/6 en las celdas con dos enlaces diagonales y estrangula el canal cuando el Δt es grande. Y exige más núcleo (hasta 6 enlaces por celda, búfer de enlaces, regla de muro en la esquina de ADR-0016).
- **Arranque con el resumen retrasado (dato):** en la carga aislada, los 2R primeros pasos tienen Courant 1,7–3,9 en todas las opciones (la acequia empieza seca y el planificador no lo sabe hasta R pasos después); el tope del donante lo absorbe, sin negativos y con balance 0. Con río no pasa (0 saltos del tope).
- Balance 0 y ninguna celda negativa en las 40 pasadas. Referencia en escalera (descartada, cambio 4) en `2026-12-03-linea.txt` y `2026-12-03-linea-r1-conrio.txt`.

### P2 — Conducto bajo muro (`2026-12-03-conducto.txt`)
Embalse de 60 × 60 m con 1,5 m de agua, muro de 2 m de grueso y +2,5 m, acequia de 0,5 m con la solera en el fondo; aguas abajo, cauce 1 m más bajo. Bandas analíticas de t50 (vaciado al 50 %): ranura (vertedero) 27,5–45,8 min; orificio 44,5–74,2 min (C_d 1,0–0,6).

| Opción | t50 (min) | En la banda (M9) | Oscilación (cambios de signo del caudal del conducto) | Courant máx. canal / superficie / ranura | Agua sobre el muro (m³, M10) | Balance |
|---|---|---|---|---|---|---|
| C0 no admitido | nunca | — (no vacía) | 0 | — / 0,79 / — | 0 | 0 |
| C1 ranura | 56,0 | **no** (más lento que la banda de vertedero) | 1.865 | 1,60 / 1,42 / — | 0,076 | 0 |
| C2 conducto + Preissmann 5 % | 112,4 | **no** (más lento) | 6.275 | 1,53 / 1,44 / 2,78 | 0,161 | 0 |
| C2 conducto + Preissmann 1 % | 119,5 | **no** | 8.866 | 1,53 / 1,44 / 6,39 | 0,244 | 0 |
| C3 enlace sobre el muro | 23,4 | **no** (más rápido que el orificio) | 0 | 1,41 / 1,43 / — | 0,071 | 0 |
| C3K con pérdida K = 1,5 | 37,4 | **no** (más rápido) | 0 | 1,09 / 1,44 / — | 0,074 | 0 |
| **C3KF** con pérdida y salida libre | **56,1** | **sí** (orificio con C_d ≈ 0,8) | **0** | 1,04 / 1,44 / — | 0,075 | 0 |

- C1 y C2 guardan el agua del conducto en la celda de muro (zanja de 0,5 × 2 m): el almacenamiento es tan pequeño que el tope del donante salta en cada subpaso (7,6–12,7 millones de veces) y el caudal oscila; con la ranura de Preissmann el Courant de la onda de presión llega a 2,8–6,4. Vacían 2–2,5 veces más despacio que un orificio real.
- C3 (el conducto como un enlace que salta la celda de muro) no oscila. Sin pérdidas, el método local-inercial (sin término convectivo) sobrestima el caudal; con K de manual y la carga medida sobre media altura del conducto (C3KF), el vaciado cae en la banda del orificio.
- El agua sobre la coronación (0,07–0,24 m³) llega **desde aguas abajo**: el chorro inunda el cauce de salida y moja las celdas de muro vecinas. Con C0 es 0: el embalse no se filtra por el muro en ninguna opción (su lámina, 1,5 m, nunca alcanza los 2,5 m).
- El Courant > 1 de la superficie (1,42–1,44) es del propio embalse al arrancar el vaciado (velocidades de ~3 m/s junto a la toma): el planificador solo mira la lámina (agua-nucleo §4, «a contrastar: si el prototipo añade la velocidad»). Lo absorbe el tope del donante; balance 0 y ninguna celda negativa en todas.

### P3 — Compuerta (`2026-12-03-compuerta.txt`)
Acequia recta de 400 m (w = 0,5 m, 0,03 m³/s), compuerta en 200 m; apertura 1 → 0,5 → 0 → 1 cada 120 pasos.

| Apertura | Caudal en 300 m (últimos 10 pasos) | Lámina aguas arriba sobre la solera | Agua en el campo | Balance |
|---|---|---|---|---|
| 1 | 100,0 % | 0,195 m | 0 | 0 |
| 0,5 | 100,0 % | 0,201 m | 0 | 0 |
| 0 | 94,5 % (rebosa y rodea la cara por la superficie: 98 m³ en la fase) | 0,314 m (zanja de 0,3 m llena) | 112 m³ | 0 |
| 1 | 100,0 % | 0,195 m | 112 m³ (queda en el campo) | 0 |

- La compuerta como `ChannelEdits` (F2) funciona sin nada nuevo en el solver: balance 0, determinista (M18) y física (con 0 el agua se acumula, rebosa y rodea, caso límite 7 de obras).
- **La apertura media casi no regula** (+6 mm de lámina; el caudal pasa entero): estrechar una sola cara de 2 m apenas cambia la conducción de una acequia que gobierna el rozamiento a lo largo de 200 m. Una compuerta real a media apertura es un orificio con pérdida local; si el diseño quiere que «la mitad» regule, la pérdida local de C3K/C3KF aplicada a la cara de la compuerta es la vía (no medida).
- Al reabrir, la cara recupera el caudal de canal que tenía al cerrarse (el estado de la cara no se pone a 0 al cerrar). Igual en la GPU y en la gemela; conviene anularlo en `apply_edits` (detalle de implementación).

### P4 — Extracciones y shaduf (`2026-12-03-fuentes.txt`, `2026-12-03-gpu-fuentes.txt`)
64 celdas, 1.000 pasos; por paso 24 pedidos de colonos, 12 de riego, 8 shadufs (toma y descarga 4-vecinas) y 1–8 lluvias; demanda mayor que el agua (se sirve el 57 %).

| Contrato | Desbalance máx. (agua + saldos + tránsito) | Reparto a igual fracción (M12) | Independiente del orden de llegada (M14) | GPU = gemela (M20) |
|---|---|---|---|---|
| A — `CellDeltas` por celda, recorte por trozo | **4.964.867 unidades** (497 m³ creados en 1.000 pasos) | no se puede atribuir: los 1.000 pasos con recorte tienen ≥ 2 sistemas en el trozo | sí | — |
| B — lista por entrada, lo servido con el resumen; el shaduf entrega R pasos después | **0** | 0 incumplimientos | sí | **idéntico** (serie y paralelo) |
| BT — B + traslados en el mismo `apply_sources` | **0** | 0 incumplimientos | sí | **idéntico** (serie y paralelo) |

- Con A el shaduf crea agua (aporte entero en la descarga aunque la toma se recorte) y el saldo de cada sistema no se puede corregir: el recorte llega por trozo. **A queda descartada por M12 y M13.** A′ (aporte del shaduf R pasos después) necesita saber lo servido por entrada: es B.
- Coste de `apply_sources` sobre la lámina de 4 km (GPU, ms de envío + espera): en serie (una invocación) 1,49 ms con 1.000 entradas y 13,5 ms con 10.000; **en paralelo** (un hilo por celda pedida y otro por entrada, con `atomicAdd` para aportes y traslados) **0,07 y 0,12 ms**, con el mismo hash que la gemela.

### P5 — Pozos (`2026-12-03-pozos.txt`)
1 tramo, 6 pozos, 120 días, rachas de recarga: **balance 0**, 0 incumplimientos del orden por identificador, 7 cambios de estado seco/con agua en 120 días (histéresis de 0,02: sin parpadeo de un día a otro), 81 días secos (los pedidos de la carga superan la recarga a propósito). El solver no interviene (ADR-0013 D6): no hace falta nada en ADR-0020 salvo citarlo.

### P6 — Coste, memoria y determinismo
**Coste a 4 km (M16, `2026-12-03-gpu-coste.txt`):** 2.000 × 2.000 celdas con 5 cm de lámina en todo el mapa, todos los trozos despachados (peor caso, sin activación), Δt fijo de 0,4 s; 3 pasadas de 200 subpasos intercaladas, tras 30 de calentamiento. Acequias de 100 celdas (200 m) en recta E, recta S y escalera a 45°.

| Núcleo | Acequias (celdas con canal) | ms por subpaso, mediana (máx.) | Frente a sin canales | Memoria de canales |
|---|---|---|---|---|
| Sin canales | 0 | 0,754 (0,754) | — | 0 |
| Disperso | 0 | 0,818 (0,818) | **+8,4 %** | 15,3 MB |
| Disperso | 200 (19.934) | 0,836 (0,837) | **+10,8 %** | 20,4 MB |
| Disperso | 2.000 (195.417) | 1,043 (1,044) | **+38,3 %** | 65,9 MB |
| Disperso con enlaces D | 2.000 (165.095) | 1,013 (1,013) | +34,3 % | 58,1 MB |
| Denso | 0 / 200 / 2.000 | 1,215–1,217 | **+61 %** | 106,8 MB |

- **No cumple M16** (≤ 5 % con N = 2.000) tal como está escrito el núcleo del spike. El coste fijo del disperso (+8,4 % sin ninguna acequia) es leer el índice de la celda y de sus vecinas; el variable, los registros de 44 `float` por celda con canal. El denso lee tres palabras por celda en todo el mapa.
- Escala de la carga: N = 200 son 40 km de acequia en 4 km² (más que una colonia del MVP); N = 2.000, 400 km. Las pasadas son muy estables (dispersión < 0,3 %).
- El «sin canales» del spike es un núcleo fusionado sin activación ni trozos: el coste relativo vale; el absoluto no es el de G con el render (S-9).
- Optimizaciones no medidas (a «Pendiente»): una marca por trozo «tiene canales» (rama uniforme: los trozos sin canal pagarían 0), registros empaquetados (agua-nucleo §2: 8 B por celda) y leer el registro de la vecina solo si su bit de canal está puesto.

**Memoria (M17, cuenta):** disperso = índice de 4 B por celda (15 MB a 4 km, 61 MB a 8 km) + 272 B por celda con canal en el formato del spike (52 MB con 200.000 celdas; empaquetado, ~16 B: **E**). Denso empaquetado como agua-nucleo §2: 31 MB a 4 km y 122 MB a 8 km, más 61/244 MB del caudal del canal por cara si se guarda en denso.

**Determinismo de la gemela (M18, `2026-12-03-det.txt`):** D a 45°, SC 1:2, C2 y compuerta: el mismo hash con 16, 16 y 1 hilos.

**GPU (M19, M20, `2026-12-03-gpu-equiv.txt`; dispositivo local, núcleo disperso con los pasos de la gemela):**

| Caso | Hash GPU pasada 1 = 2 = repartida en tramos de 7 subpasos | Celdas distintas de la gemela | Diferencia de volumen | Balance GPU |
|---|---|---|---|---|
| S 45° w = 1 | sí | 171 / 14.017 (máx. 10 unidades) | −1,2·10⁻⁶ | 0 |
| SC* 45° w = 1 | sí | 183 / 14.017 (máx. 7) | 8,9·10⁻⁶ | 0 |
| D 45° w = 1 | sí | 232 / 14.017 (máx. 1.013) | −8,6·10⁻³ | 0 |
| C3KF | sí | 1.516 / 1.830 | 3,1·10⁻³ | 0 |
| C2 (Preissmann 5 %) | sí | 1.767 / 1.830 | −6,1·10⁻³ | 0 |
| Compuerta | sí | 592 / 4.000 | 6,7·10⁻⁶ | 0 |

La GPU es determinista y su resultado no depende del reparto en fotogramas (ADR-0001 D6). Frente a la gemela no es igual bit a bit (`pow` frente a `Cbrt`, D11), como se esperaba; la diferencia crece donde el flujo es caótico (arranque de D con desbordes, vaciado del embalse). Las extracciones y traslados (enteros) sí son idénticos bit a bit.

## Hipótesis
| Hipótesis (origen) | Veredicto | Dato |
|---|---|---|
| En diagonal falta corregir el largo de la zanja en las esquinas (agua-nucleo §6, TR-agua-016) | **CONFIRMADA** | S: +40–56 % de almacenado, +45–70 % de llegada; con el largo corregido, −4 a +0,5 % y 0–10 % |
| El enlace en diagonal (modo diagonal de E2) resuelve mejor la esquina que la escalera (ADR-0016, análisis propio) | **REFUTADA** | Sin corrección falla en 1:2 (+20 % de llegada); corregido (DC) iguala a SC; estrangula el canal en el arranque (tope 1/6) |
| El planificador solo con la lámina máxima y Δx basta para los canales (agua-nucleo §4) | **REFUTADA en la carga aislada, CONFIRMADA con río** | SC aislada: Courant 1,2–1,7 y desbordes; con río 0,49–0,52 |
| Un conducto bajo muro se puede representar con agua en la celda de muro (C1, C2; análisis propio) | **REFUTADA** | Oscila (1.865–8.866 cambios de signo), vacía 2–2,5 veces más despacio; Preissmann con Courant 2,8–6,4 |
| Un conducto como enlace sobre el muro con pérdida local reproduce un orificio (C3KF, propuesta nueva) | **CONFIRMADA** (una geometría) | t50 = 56,1 min, dentro de 44,5–74,2; sin oscilación; balance 0 |
| La compuerta es solo un cambio de ancho del canal (F2) | **CONFIRMADA** (técnica); la apertura media apenas regula | 100 % del caudal con 0,5 y +6 mm de lámina |
| Recortar por celda y anotar lo no servido por trozo basta (agua-nucleo §8, recomendada aplicada) | **REFUTADA** | 497 m³ creados en 1.000 pasos; el recorte no se puede repartir entre sistemas |
| La lista por entrada con traslados (BT) cierra el balance y da en la GPU lo mismo que en la CPU | **CONFIRMADA** | Desbalance 0, 0 incumplimientos de reparto, hash GPU = gemela (serie y paralelo), 0,07–0,12 ms |
| El canal cuesta «un caudal más por cara con canal» (agua-nucleo §6) | **REFUTADA tal como está escrito el núcleo** | +8,4 % sin ninguna acequia (índice), +38 % con 5 % de celdas con canal; denso +61 % |
| GPU igual bit a bit a la gemela en el agua | **REFUTADA, como preveía D11**; **CONFIRMADA** en lo entero | Volumen −8,6·10⁻³ a 8,9·10⁻⁶; extracciones idénticas |

## Conclusión
**Resultado: PARCIAL.** Los datos separan las opciones de P1–P5 con los criterios fijados; P6 (coste) no cumple M16 con el núcleo del spike y faltan las optimizaciones para saber si alguna lo cumple. Una sola máquina (portátil x64, RTX 4070 Laptop): los tiempos valen para ella.

**Revisión de la medición (sin agentes: S-7 no es un R del paquete y el encargo pide no lanzar subagentes).** ¿Es justa? Las opciones de P1 comparten carga, semilla, R y criterio; la referencia se cambió dos veces (cambios 3 y 4, anotados antes de repetir) porque la referencia en escalera tenía el defecto medido: el cambio favorece a todas por igual y los datos antiguos quedan guardados. El conducto añadió opciones tras ver C1/C2 (cambio 2), con los mismos criterios. El coste mide un núcleo sin optimizar en las tres variantes por igual. ¿Se sigue la conclusión de los datos? Sí para P1–P5; en P6 solo se concluye el orden relativo (disperso < denso) y que el coste fijo del índice ya supera el 5 %.

### Recomendación (ordenada por los datos; la elección es del usuario)
**P1, esquina en diagonal:**
1. **SC — escalera 4-conexa con largo corregido** (recomendada). Cumple todo con río y, con la acequia como agua más profunda, si el planificador ve la cara corta. Coste: un largo por cara con canal (`channelLength`, o derivarlo de la cadena al trazar) y que el resumen por trozo lleve la lámina máxima de canal para que el planificador aplique `Δt ≤ α·L_f/√(g·h_canal)` solo cuando la acequia manda (SC*, global, cuesta +36–41 % de subpasos: no conviene como regla fija). **El modo diagonal de E2 (ADR-0016) sigue apagado.**
2. **DC — enlace en diagonal con largo corregido.** Misma fidelidad que SC; más núcleo (enlaces SE/SW, tope 1/(4 + enlaces), regla de muro de ADR-0016) y desbordes de arranque. Solo si la vista o el diseño piden que el agua «corte» la esquina.
3. **S — sin corrección.** Más simple; incumple llegada y almacenado (+45–70 %).

**P2, conducto bajo muro (TR-agua-019):**
1. **C3KF — conducto como enlace que salta la celda de muro**, con techo `h_cond`, pérdida local K (dato de la obra) y carga de salida libre. Cumple la banda del orificio sin oscilar. Coste: un tipo de enlace más (E2/S2 de dos celdas) en el núcleo y su búfer; la celda de muro no se toca. Con él, `conducto_no_admitido` deja de hacer falta y CA-26 se puede probar.
2. **C0 — no admitido** (hoy): el embalse solo sale por coronación; CA-26 «no aplica».
3. Descartadas: C1 (ranura) y C2 (Preissmann): oscilan y vacían a la mitad de velocidad.

**P3, compuerta:** F2 tal cual (ancho × apertura por `ChannelEdits`), con el estado de la cara a 0 al cerrar. **Alternativa** si la apertura media debe regular: pérdida local K(apertura) en la cara de la compuerta (como C3K), sin medir.

**P4, contrato de extracciones (TR-agua-020, TR-riego-003):**
1. **BT — lista canónica por entrada (celda, sistema, quien pide) con traslados**, servida en `apply_sources` en paralelo (un hilo por celda pedida, reparto a igual fracción con resto a las primeras entradas; aportes y traslados con `atomicAdd`); lo servido por entrada vuelve con el resumen (R pasos) y la simulación ajusta el saldo. El shaduf es un traslado (toma → descarga) en el mismo paso: no crea agua y no hay agua en tránsito.
2. **B** — igual, con el shaduf entregando R pasos después (agua en tránsito R pasos, saldo propio). Balance 0, pero el shaduf tarda 8 pasos en verter.
3. Descartada: **A** (la de agua-nucleo §8).

**P5, pozos:** nada nuevo; ADR-0020 cita ADR-0013 D6.

**P6, almacenamiento en la GPU (TR-agua-015):** **disperso** (índice por celda + tabla de celdas con canal; 15 MB + ~16 B por celda con canal empaquetado, **E**) frente a denso (+61 % de coste en todo el mapa). Antes de aprobarlo, medir la marca por trozo y el registro empaquetado (Pendiente 1).

### ADR propuesto
- **Título:** ADR-0020 — Canales de cara y obras hidráulicas en el solver. Transversal (`docs/40-decisiones/`).
- **TR que cubre:** TR-agua-015 (parcial: falta P6 optimizado), 016, 019, 020; TR-ohid-001 (añade `channelLength` y, para conductos, `channelRoof`/`channelLoss` al canal por cara, o un enlace de conducto aparte); TR-riego-003 (extracciones a lámina de una celda de acequia por la lista BT en la fase 2a); TR-agua-018 (solo cita).
- **Alternativas que llevar:** P1 SC / DC / S; P2 C3KF / C0; P3 F2 / F2 + pérdida; P4 BT / B; P6 disperso / denso.
- **Propagaciones que dispara si se elige lo recomendado:** agua-nucleo §2 (entradas: `CellDeltas` pasa a lista por entrada con traslados; resumen con lo servido por entrada y la lámina máxima de canal), §4 (planificador con la cara corta), §6 (canal: largo y conducto), §8 (contrato); ADR-0008 D4 (campos del canal por cara); ADR-0016 E2 (la diagonal sigue apagada; el largo corregido sale de la cadena); obras hidráulicas regla 13 y CA-26; extensión de trazado (`conducto_no_admitido` y hallazgo 11 de `revisiones-extension.md`); hidrología regla 12 (reparto a igual fracción: lo cumple BT).

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — criterios M2, M3, M4, M6, M9 y M16, ver la tabla.]
- [PREGUNTA] ¿Debe la compuerta a media apertura regular de verdad (pérdida local) o basta el ancho × apertura de F2?
- [PREGUNTA] K del conducto (1,5) y la altura del conducto: ¿datos por tipo de obra en `data/`? (obras hidráulicas no los tiene).

## Pendiente (fuera de la lista cerrada)
1. Coste del canal con una marca «tiene canales» por trozo y registros empaquetados; con activación dispersa y con el render (S-9).
2. Planificador con la lámina máxima de canal en el resumen (SC sin SC* global): medir la carga aislada.
3. Conducto C3KF con otras geometrías (muro de 2 celdas, embalse con salida sumergida, varias tomas).
4. Esquinas con giro de 90° y uniones de acequia (3+ caras por celda).
5. El efecto de R = 8 en el arranque de una acequia sin río cerca (desbordes de arranque con D/DC y SC).

## Destino
Escrita el 2026-12-20 (sesión r467, `.claude/rules/spikes.md`). Adoptado por el usuario al aprobar ADR-0020 (2026-12-03). Las filas B van a la épica aplazada `production/epics/obras-hidraulicas.md` (filas OH).

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| E1 | P1: esquina en escalera 4-conexa con largo corregido (SC); campo `channelLength` por cara | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D1 | obras-hidraulicas | ninguna todavía (OH1) | B (epica aplazada: obras-hidraulicas, fila OH1) |
| E2 | P1: el modo diagonal de E2 (ADR-0016) sigue apagado; DC y S descartadas | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` (alternativas de D1 y D2) | obras-hidraulicas | ninguna | D (motivo: el usuario eligió SC al aprobar ADR-0020; DC cuesta más núcleo con la misma fidelidad y S incumple llegada y almacenado) |
| E3 | P1: el resumen por trozo lleva la lámina máxima de canal y el planificador usa la cara corta (SCp, no SC* global) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D4 | obras-hidraulicas | ninguna todavía (OH4) | B (epica aplazada: obras-hidraulicas, fila OH4) |
| E4 | P2: conducto bajo muro C3KF (enlace que salta la celda de muro, techo, pérdida local, salida libre); `conducto_no_admitido` queda solo para un muro de más de una celda o un giro (D5) y CA-26 se puede probar | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D5 | obras-hidraulicas | ninguna todavía (OH5) | B (epica aplazada: obras-hidraulicas, fila OH5) |
| E5 | P2: C0 (no admitido), C1 (ranura) y C2 (Preissmann) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D5 | obras-hidraulicas | ninguna | D (motivo: C1 y C2 oscilan y vacían a la mitad de velocidad; C0 deja CA-26 sin aplicar y el usuario eligió C3KF) |
| E6 | Parámetros del conducto: K = 1,5 (1,0–2,8) y altura 0,5 m (0,2–1) como datos por tipo de obra (pregunta abierta «¿datos por tipo de obra?») | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D5 y D10 | obras-hidraulicas | ninguna todavía (OH5 y OH8) | B (epica aplazada: obras-hidraulicas, filas OH5 y OH8) |
| E7 | P3: compuerta F2 (ancho × apertura) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D6 | obras-hidraulicas | ninguna | D (motivo: sustituida por la compuerta de fondo GR de S-7e; ver `spike-compuerta.md`, Destino) |
| E8 | P4: contrato de extracciones BT (lista por entrada con traslados; el shaduf es un traslado en el mismo paso) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D7 y D8 | hidrologia | 006, 024a, 024 (Hechas) | A |
| E9 | P4: opciones B (shaduf R pasos después) y A (agua-nucleo §8) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D7 | hidrologia | ninguna | D (motivo: BT cierra el balance y el shaduf vierte en el mismo paso; A crea 497 m³ en 1.000 pasos) |
| E10 | P5: pozos, nada nuevo (cita ADR-0013 D6) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D8 | hidrologia | ninguna | N/A (dato de medida: la medida no cambia nada) |
| E11 | P6: formato de canales en la GPU (TF, después TFx; el índice por celda de S-7 queda superado por D3 y la nota de S-7d), marca por trozo, registro empaquetado y presupuesto ≤ 5 % y ≤ 10 %; medir con activación dispersa y render (Pendiente 1) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D3 y «Criterios de validación» 1 y 5 | obras-hidraulicas | ninguna todavía (OH3) | B (epica aplazada: obras-hidraulicas, fila OH3) |
| E12 | Planificador con la lámina máxima de canal en el resumen: medir la carga aislada (Pendiente 2) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D4 | obras-hidraulicas | ninguna todavía (OH4) | B (epica aplazada: obras-hidraulicas, fila OH4) |
| E13 | C3KF con otras geometrías: muro de 2 celdas, embalse con salida sumergida, varias tomas (Pendiente 3); en ADR-0020 solo cruce recto de un muro de una celda | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D5 | obras-hidraulicas | ninguna todavía (OH13) | B (epica aplazada: obras-hidraulicas, fila OH13) |
| E14 | Esquinas con giro de 90° y uniones de acequia con 3+ caras por celda (Pendiente 4) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D1 («sin medir con agua») | obras-hidraulicas | ninguna todavía (OH11) | B (epica aplazada: obras-hidraulicas, fila OH11) |
| E15 | R = 8 en el arranque en seco de una acequia sin río cerca (Pendiente 5) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` «Riesgos» (arranque en seco) | obras-hidraulicas | ninguna todavía (OH12) | B (epica aplazada: obras-hidraulicas, fila OH12) |
| E16 | Interpretaciones técnicas no aisladas: reparto contra el agua del inicio del paso (D7) y zanja con ancho nominal con la compuerta cerrada (D1) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` «Preguntas abiertas» (pendiente técnico) | obras-hidraulicas | ninguna todavía (OH10) | B (epica aplazada: obras-hidraulicas, fila OH10) |
| E17 | GPU igual a la gemela: en lo entero sí, en el agua no (D11); la tolerancia se mantiene | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D9 | obras-hidraulicas | ninguna | N/A (dato de medida ya aplicado en D9) |
| E18 | Propagaciones que dispara lo elegido (agua-nucleo, obras regla 13 y CA-26, `conducto_no_admitido`), ya aplicadas el 2026-12-03 | `docs/20-arquitectura/agua-nucleo.md` (§8, BT); `docs/10-sistemas/agua/obras-hidraulicas/revisiones.md:24-28`; `docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md:153` | obras-hidraulicas | ninguna | N/A (motivo: propagado el 2026-12-03 con esas anclas; ADR-0008 y ADR-0016 ya citan ADR-0020) |
