---
titulo: Spike S-7 — canales de cara en la esquina en diagonal, conducto bajo muro, compuertas, pozos, shadufs y contrato de extracciones del núcleo del agua
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/20-arquitectura/vision-general.md, docs/20-arquitectura/agua-nucleo.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0013-humedad-y-acuifero.md, docs/40-decisiones/adr-0016-geometria-compartida.md, docs/10-sistemas/agua/obras-hidraulicas/especificacion.md, docs/10-sistemas/agua/riego/especificacion.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md, docs/30-investigacion/spike-agua-cfl-local-acequias.md, docs/30-investigacion/spike-humedad-acuifero-b.md]
origen: prototipo S-7 que pide ADR-0020 «Canales de cara y obras hidráulicas en el solver» (vision-general.md, fila 19); sesión en paralelo spike-esquina, sin usuario delante
resultado: "en curso"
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

## Resultados
(pendiente)

## Hipótesis
(pendiente)

## Conclusión
(pendiente)

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — criterios M2, M3, M4, M6, M9 y M16, ver la tabla.]
