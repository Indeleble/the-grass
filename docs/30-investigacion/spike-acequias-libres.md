---
titulo: Spike S-7c — acequias con trazado libre (rectas a cualquier ángulo y arcos) como escalera de caras con el largo real del trazo
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/30-investigacion/spike-esquina-canales.md, docs/30-investigacion/spike-coste-canales.md, docs/20-arquitectura/agua-nucleo.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0016-geometria-compartida.md, docs/10-sistemas/agua/obras-hidraulicas/especificacion.md, docs/10-sistemas/agua/obras-hidraulicas/pruebas.md, docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md]
origen: decisión del usuario (2026-12-03) de trazar las acequias con la misma libertad que los caminos; último dato antes de ADR-0020; sesión en paralelo spike-acequias-libres, sin usuario delante
resultado: "SUFICIENTE para ADR-0020: el largo uniforme por trazo (U = T/n, el SC de S-7 generalizado) cumple los criterios de S-7 en rectas de 0–45°, arcos de R = 2–50 m, giro y trazo mixto, con balance 0, SCp estable y mismo hash; el largo exacto por celda (EM/EMf) y por primitiva (UP) desbordan en la carga aislada; el agua no pide radio mínimo (propuesta 2 m, rango 2–50 m); el trazo es el estado y las caras se derivan (69 ms para 2.000 acequias con 1 hilo); regla nueva de ida y vuelta en E2"
---

# Spike S-7c: ¿puede la escalera 4-conexa de caras con el largo real del trazo en cada cara (SC de S-7, generalizada) llevar el agua de una acequia trazada a cualquier ángulo y en arco con la fidelidad de S-7 frente al mismo canal alineado, con balance 0, CFL estable con el planificador SCp y el mismo hash, y desde qué radio?

## Pregunta
Lista cerrada del encargo (2026-12-03):
1. **Rectas a 0°, 5°, 10°, 22,5°, 30°, 37° y 45°** (y 45° por centros de celda, CA-39): almacenamiento, llegada y caudal frente al mismo canal alineado con la rejilla, con el largo real por cara. ¿Cumplen los criterios de S-7 a todos los ángulos?
2. **Arcos de 2 a 50 m de radio:** ¿desde qué radio deja de representarse bien? Valor y rango de `radio_curva_min_acequia_m` por tipo (0,5 y 1 m de ancho).
3. **Reparto del largo:** algoritmo exacto y determinista (enteros, mm) de rectas y arcos a caras con su largo; extremos, uniones y giros; caras muy cortas (¿se funden?, ¿largo mínimo?). Suma de largos = largo del trazo.
4. **Qué guardan el comando y el estado** (trazo en rectas y arcos, caras con su largo, o ambos) y el coste de recalcular.
5. **Estabilidad con el planificador SCp** (S-7b) con caras cortas.

## Requisitos que lo motivan
| TR | Requisito | Estado en el registro |
|---|---|---|
| TR-agua-016 | Canal de cara en diagonal: largo corregido (SC de S-7); aquí, a cualquier ángulo y en curva | [PREGUNTA] (S-7 y S-7b recomiendan SC + SCp) |
| TR-trazado-009 | Resolución de puntos a caras (E2, ADR-0016 D5) con el mismo cálculo en la herramienta y en la simulación | resuelto en ADR-0016; la nota del 2026-12-03 deja a ADR-0020 el largo por cara |
| TR-trazado-012 | Ajuste del trazo libre a rectas y arcos con el radio mínimo | resuelto en ADR-0016 D3; falta el radio mínimo de la acequia |
| TR-ohid-001 | Canal por cara (`ChannelEdits`) | resuelto (ADR-0008 D4); se añade el largo |
| — | `radio_curva_min_acequia_m` (obras hidráulicas regla 3; extensión de trazado regla 32; CA-40) | [PREGUNTA: lo fija este spike] |

## Decisiones que alimenta
ADR-0020 «Canales de cara y obras hidráulicas en el solver»: reparto del largo por cara (TR-agua-016 generalizado), qué llevan el comando y el estado de una acequia además de la lista de caras de ADR-0016 D3, y el rango de `radio_curva_min_acequia_m`. De paso: F1 (variable L_i) y CA-39 a CA-41 de obras hidráulicas.

## Restricciones
- **Premisas de `CLAUDE.md`:** código desechable fuera de `src/`; RNG con semilla; parámetros en `sim/canales.params.json`.
- **ADR aprobados:** ADR-0001 (núcleo, D4 enteros y balance 0, D11 hash en la misma máquina; α = 0,85, R = 8); ADR-0008 D4 (canal por cara: ancho, solera; trozos 16 × 16); ADR-0016 D2 (coordenadas en mm enteros; `double` solo en lo derivado con `+ − × ÷ √`, redondeo al mm con una sola función), D3 (solo rectas y arcos (inicio, fin, flecha); muestreo de arcos por mitades hasta 10 mm de flecha; el comando de acequias lleva la lista de caras resuelta) y D5 (E2: cadena 4-conexa; en una esquina se entra por la celda cuyo centro queda más cerca del segmento; en empate, la de menor índice; diagonal apagada). Decisión del usuario del 2026-12-03 (nota de ADR-0016): trazo libre, largo real por cara, diagonal apagada.
- **Lo que viene de S-7 y S-7b (borradores, no aprobados):** la verdad de comparación es el mismo canal alineado con la rejilla a 0,5 m con R = 1 (S-7, cambio 4); el almacenamiento de la celda se deriva de sus caras (`ℓ_celda` = media de los largos de sus caras; en un extremo, el largo de su única cara); planificador **SCp** (S-7b: el resumen lleva la lámina máxima de canal y N = máx(N con Δx y la lámina máxima; N con el largo de cara más corto y la lámina de canal)). Todas las opciones de aquí se miden con SCp.
- **Determinismo:** misma máquina, mismo hash: la gemela con 1 y 16 hilos; la GPU igual entre pasadas y con el paso repartido en tramos de 7 subpasos. GPU frente a gemela: dato (D11).
- **Máquina (una sola, compartida):** portátil x64 i7-13700HX (16 núcleos, 24 hilos), 31,7 GB, RTX 4070 Laptop (Vulkan), Windows 11 10.0.26300; .NET 8 `Release`; Godot 4.7.2 mono (dispositivo local). Otra sesión (SP-10, mods) puede usarla: cada tanda guarda el estado antes y después (`scripts/estado-maquina.ps1`); una tanda con otro proceso pesado se repite una vez y, si sigue, se marca **posiblemente contaminada**. Aquí casi nada es tiempo: solo A4 (coste de recalcular).
- **Arranque:** encargo de la sesión principal (2026-12-03), sin usuario delante: los criterios que no vienen de un documento aprobado se aplican con la opción recomendada y se marcan `[PREGUNTA: aplicada la recomendada …]`.
- **Base:** se copia entero el prototipo de S-7b (`prototypes/spike-coste-canales/`, que parte de S-7 y de la base v1.1); el original no se toca. Ver «Piezas copiadas».

## Opciones
**Resolución del trazo (común a todas):** el trazo canónico de ADR-0016 D3 (puntos `Mm2` y primitivas recta / arco (inicio, fin, flecha)) se convierte en una **polilínea en mm** (los arcos, por mitades sucesivas hasta 10 mm de flecha, D3). Se recorre la polilínea en orden y se anotan los **cruces con las líneas de la rejilla** (x = 2000·k, y = 2000·k mm) con su **posición a lo largo del trazo** `s` (mm enteros: largo acumulado de los segmentos, cada uno redondeado al mm una vez, y el cruce dentro del segmento redondeado al mm). Cada cruce es una cara de la cadena; las celdas entre cruces son la cadena 4-conexa (E2). Si el trazo pasa justo por una esquina, se emiten las dos caras en el mismo `s` y la celda intermedia es la de D5 (centro más cerca del trazo; en empate, menor índice). **Largo del trazo** `T` = suma de los segmentos de la polilínea (mm).

Cómo se reparte `T` entre las caras (la pregunta 3; S de referencia):
- **S — sin corrección** (lo que hay en E2): cada cara 2 m. Referencia: S-7 ya la descartó a 45°.
- **U — uniforme por trazo** (el SC de S-7 tal cual, generalizado): cada cara recibe `T/n` (n caras), repartido en enteros (`L_k = ⌊T·(k+1)/n⌋ − ⌊T·k/n⌋`). Exacto en la suma; ignora dónde está cada celda. La más simple.
- **EM — puntos medios exactos:** cada celda de la cadena tiene un ancla `a_c` = punto medio de su tramo de trazo (entrada y salida, `⌊(s_ent + s_sal)/2⌋`); la primera celda tiene el ancla en 0 (arranque) y la última en `T` (final). La cara entre dos celdas lleva `L = a_{c+1} − a_c`. Suma = `T` por construcción (telescópica). En recta, `L ≥ Δx/2` (**E**: entre tres cruces seguidos hay al menos dos de la misma familia de líneas).
- **EMf — EM con largo mínimo `L_min`:** después de EM, una pasada hacia delante sube toda cara < `L_min` a `L_min` y resta la diferencia de la siguiente (la última que quede corta se corrige con una pasada hacia atrás). Suma = `T`. Es la «fusión» de caras cortas: la cara no desaparece (la cadena 4-conexa la necesita), su largo se reparte con la vecina. `L_min` = Δx/√2 = 1.414 mm [PREGUNTA: aplicada la recomendada — el largo de la cara a 45°: con él el planificador nunca pide más subpasos que en la diagonal de S-7].

**Qué se guarda (pregunta 4), sin medir más que el coste de recalcular:** (a) solo las caras con su largo (el comando de D3 más un largo por cara); (b) solo el trazo (rectas y arcos), y las caras se derivan; (c) los dos: el trazo es el estado (la malla visible sigue la curva) y las caras con su largo, derivadas (como la red de caminos de D3).

**Arcos (pregunta 2):** un **meandro** de cuartos de circunferencia de radio R (izquierda, izquierda, derecha, derecha…: el rumbo va de 0° a 180° y vuelve, barre todos los ángulos de la rejilla y deja los lazos a 2R unos de otros) y una recta final hasta 300 m. R = 2, 3, 5, 8, 12, 20 y 50 m. Más un **giro de 90° entre dos rectas** (modo puntos, 150 + 150 m) como dato. (Cambio antes de medir los arcos: el encargo inicial de esta ficha era una onda de rumbo ±45°; el meandro es más exigente —revisitas de celdas y lazos vecinos con R pequeño— y se fija antes de cualquier medida de arcos.)

## Métricas y criterios (fijados el 2026-12-03, antes de medir)
Carga común: los 300 m de acequia de S-7 (pendiente 0,001 a lo largo del trazo, 0,01 hacia el campo en perpendicular, zanja de 0,3 m, 2 h, controles a 75/150/225 m **a lo largo del trazo**), w = 0,5 m (0,03 m³/s) y 1 m (0,06 m³/s), cargas **aislada** (la acequia fija el paso: peor caso) y **con río** (el paso lo fija el agua más profunda, 1,4 m). Solera por F1 (desciende `pendiente × L` por cara desde la celda de arranque, con el tope `cota_terreno − profundidad`). Referencia: el mismo canal (ancho, 300 m, pendiente, zanja, caudal) **alineado con la rejilla a 0,5 m**, R = 1 (S-7, cambio 4): una por ancho, vale para todos los casos. El caudal en un control es el neto que cruza la sección perpendicular al trazo en ese punto, en un disco de 3 m (`banda_control_m`) alrededor del punto (mismo cálculo en la referencia).

| # | Métrica | Unidad | Cómo se mide | Carga | Criterio | Origen del criterio |
|---|---|---|---|---|---|---|
| A1-M1…M8 | Los M1–M8 de S-7 (caudal en régimen, t50, almacenado, campo, bloqueo, Courant en régimen, negativas y saltos del tope, balance) | como S-7 | `scripts/medir-cpu.ps1 -Only rectas` | rectas a 0°, 5°, 10°, 22,5°, 30°, 37°, 45° (arranque fuera del centro de la celda) y 45° por centros; S, U, EM, EMf; w 0,5 y 1; aislada y con río | M1 ≤ 5 %; M2 ≤ 10 % del t50 de la referencia (se mide al minuto); M3 ≤ 10 %; M4 ≤ ref + 0,1 % del volumen entrado; M5 ≥ 95 %; M6 ≤ 1 en régimen; M7 0 negativas; M8 0 | S-7 (M1–M8) y su cambio 4 |
| A1-T | Cumplir a todos los ángulos | sí/no | ídem | ídem | una opción «cumple» si cumple M1–M8 en todos los ángulos y anchos con río, y en la carga aislada en todos salvo donde la propia S-7 / S-7b ya fallaban con el SC recto (t50 con w = 1 m en la aislada: arranque en seco con R = 8, Pendiente 4 de S-7b); esos se informan | [PREGUNTA: aplicada la recomendada — no exigir aquí lo que el mismo canal a 45° ya incumplía por otra causa] |
| A2 | M1–M8 en arcos | como A1 | `-Only arcos` | meandro de arcos R = 2, 3, 5, 8, 12, 20, 50 m y giro de 90°; U, EM, EMf; w 0,5 y 1; aislada y con río | los de A1 | ídem |
| A2-R | Radio mínimo que se representa bien | m | el menor R desde el que la opción recomendada cumple A2 en todos los R mayores, y la cadena es válida (ninguna celda repetida, ninguna cara repetida) | ídem, por ancho | propuesta: ese R redondeado hacia arriba al siguiente valor de la serie; rango de validación: de ese R a 50 m | [PREGUNTA: aplicada la recomendada — no hay otro criterio en los documentos; el diseño puede pedir más radio por aspecto] |
| A3-1 | Suma de los largos = largo del trazo | mm | comprobación en cada trazo resuelto de A1, A2 y A4 | todos | igual exacto | encargo |
| A3-2 | CA-39: 45° por centros de celda | mm, m | `-Only rectas` | 45° por centros, pendiente 0,003 | cara interior 1.414 ± 1 mm; solera baja 0,0042 ± 0,0001 m entre caras interiores | obras hidráulicas, CA-39 |
| A3-3 | Largo de cara mínimo y máximo; caras < `L_min` antes de EMf | mm, cuenta | en cada trazo | todos | dato | aclaración de medida |
| A3-4 | Determinismo de la resolución | hash de (caras, largos) | dos resoluciones del mismo trazo y con 1 y 16 hilos (A4) | todos | idéntico | ADR-0016 D2 |
| A4 | Coste de resolver trazos (recalcular) | ms | `-Only recalculo`: 3 pasadas, mediana y máx. | 200 y 2.000 acequias de 200 m al azar (rectas, arcos de R ≥ 5 m y trazo mixto) en 4 km | dato; memoria por acequia: trazo frente a lista de caras | aclaración de medida |
| A5 | Estabilidad SCp con caras cortas | Courant en régimen, negativas, saltos del tope, subpasos | las pasadas de A1 y A2 con el L_min de cada caso | todos | Courant ≤ 1 en régimen; 0 negativas; subpasos: dato frente a U | S-7 M6–M7 |
| A6-1 | Gemela: hash con 1 y 16 hilos | hash | `-Only det` | EM a 22,5° w = 1; EMf arco R = 5 w = 1; U a 10° w = 0,5 | idéntico | ADR-0001 pautas |
| A6-2 | GPU: hash pasada 1 = 2 = repartida en tramos de 7; balance | hash | `scripts/medir-gpu.ps1 -Only equiv` | los tres casos de A6-1 | idéntico; balance 0; frente a la gemela: dato (D11) | ADR-0001 D6 y D11 |

Cambios posteriores a los criterios (ningún umbral se mueve; se anotan antes de medir lo que afectan):
1. **Opción UP y trazo mixto (2026-12-03, tras las rectas y antes de los arcos).** En las rectas solo U (largo uniforme) cumple en la carga aislada; EM y EMf (largos desiguales) se salen. U reparte por todo el trazo e ignora que un tramo a 0° tiene menos caras por metro que uno a 45°. Se añade **UP — uniforme por primitiva** (cada recta o arco reparte su largo entre las caras cuyo cruce cae en ella; una primitiva sin caras pasa su largo a la siguiente; suma = `T`) y un trazo **mixto** (150 m a 0° + 150 m a 45°) que separa U de UP. Mismos criterios.
2. **Regla de ida y vuelta (2026-12-03, tras la primera pasada de A4).** En 3 de 2.000 trazos al azar (arcos de R ≥ 5 m) la cadena repetía celda y cara: un arco casi tangente a una línea de la rejilla la cruza y vuelve a cruzarla por la misma cara (A → B → A; el arco entra 5–25 mm en B). Se añade a la resolución: **si el trazo vuelve por la cara que acaba de cruzar, se quita la excursión** (la celda B y los dos cruces; su largo sigue en `T`). Ningún caso de A1–A2 tenía excursiones (las 272 pasadas: celda repetida = no), así que sus resultados no cambian; A4 y A6-1 se repiten con la regla (`2026-12-03-cpu-{det,recalculo}.txt` son la segunda pasada). A4 pasa además a medir con el reparto U (la primera pasada usaba EMf; el coste es el del recorrido, no el del reparto).

Reglas de medida: `Release`; misma carga, semilla y referencia para todas las opciones; planificador SCp (S-7b) en todas; R = 8 en las candidatas. Lista cerrada: A1–A6, como mucho 3 pasadas cada una. Lo que salga fuera va a «Pendiente».

## Plan
1. Copiar el prototipo de S-7b (hecho). Añadir `sim/Libre.cs`: trazo en mm (rectas, arcos (inicio, fin, flecha)), muestreo de D3, cruces con la rejilla, cadena E2, repartos S/U/EM/EMf; escenario de la acequia libre con la referencia alineada y los controles a lo largo del trazo.
2. Medir A1 y A3 (rectas), después A2 (arcos), A6 (determinismo, gemela y GPU) y A4 (recalcular). Un solo script por banco (`scripts/medir-cpu.ps1`, `scripts/medir-gpu.ps1`).
- **Se corta:** render y malla visible (CA-41 es de captura, no de este spike), uniones de dos acequias con agua (solo se comprueba la regla de la cadena), compuertas y conductos sobre un trazo libre, otras máquinas, el coste de la GPU (S-7b: el formato no depende del largo).
- **Tiempo máximo:** el de esta sesión. Si se agota, se cierra con lo medido.
- Código: `prototypes/spike-acequias-libres/` · Salidas: `prototypes/spike-acequias-libres/resultados/`.

## Piezas copiadas y sus defectos conocidos
| Pieza | Origen | Uso aquí | Defectos que se heredan |
|---|---|---|---|
| Prototipo completo de S-7b (`godot/`, `sim/`, `scripts/`) | `prototypes/spike-coste-canales/` (commit 3c6d53c) | Gemela, núcleo de la GPU, escenario de la línea | Gemela ≠ GPU bit a bit (`pow` frente a `Cbrt`, D11); arranque en seco con R = 8 (llegada con w = 1 m en la carga aislada, Pendiente 4 de S-7b) |

## Registro de ejecución
| Fecha | Commit | Comando | Resultado (`resultados/`) | Máquina |
|---|---|---|---|---|
| 2026-12-03 | 5e2d5df | `scripts/medir-cpu.ps1 -Only ca39,rectas` | `2026-12-03-cpu-{ca39,rectas}.txt` (A1, A3, A5) | i7-13700HX, 16 hilos; sin procesos ajenos, CPU 2 % antes |
| 2026-12-03 | f1268e8 | `scripts/medir-cpu.ps1 -Only arcos,det,recalculo` | `2026-12-03-cpu-arcos.txt` (A2, A5); det y recálculo, sustituidos por la fila siguiente (cambio 2) | ídem; CPU 17 % antes (la compilación de la tanda), sin procesos ajenos |
| 2026-12-03 | e189002 (código del cambio 2) | `scripts/medir-cpu.ps1 -Only det,recalculo` | `2026-12-03-cpu-{det,recalculo}.txt` (A6-1, A4) | ídem; CPU 5 % antes |
| 2026-12-03 | e189002 | `scripts/medir-gpu.ps1 -Only equivc` | `2026-12-03-gpu-equivc.txt` (A6-2) | RTX 4070 Laptop, dispositivo local; sin procesos ajenos |

**Carga de la máquina:** la sesión SP-10 no midió durante ninguna tanda (0 procesos `dotnet`/Godot ajenos antes y después); nada se repitió por carga. Casi nada de aquí es tiempo; solo A4.

## Resultados
Todo **M** (medido en esta máquina), salvo lo marcado **E** (cuenta). Referencia (el mismo canal alineado a 0,5 m, R = 1): t50 a 75/150/225 m = 4/7/11 min (w = 0,5) y 4/7/10 min (w = 1); almacenado 28,7 y 55,8 m³; campo 0,75 y 1,51 m³ (iguales a S-7). **Balance 0 y 0 celdas negativas en las 272 pasadas.** El caudal en régimen (M1, M5) se cumple siempre (error ≤ 1,3 %); lo que separa las opciones es la llegada (M2), el almacenado (M3) y el desbordamiento al campo (M4).

### A1 — Rectas (`2026-12-03-cpu-rectas.txt`)
Llegada (t50 a 225 m, frente a la referencia) y almacenado frente a la referencia; carga aislada / con río. «Cumple» según A1-T.

| Ángulo | S (2 m por cara) | **U** (T/n) | EM (puntos medios) | EMf (EM con mínimo 1,414 m) |
|---|---|---|---|---|
| 0° | cumple | **cumple** (= S) | cumple | cumple |
| 5° | t50 +18–30 % aislada; almac. +4,5 a +8,8 % | **cumple**: almac. −2,2 / −3,7 % (w 0,5), +0,4 / −1,1 % (w 1) | aislada: 1,8–5,6 m³ al campo | aislada: +19 a +26 %, 6,6–15,2 m³ al campo |
| 10° | +18–30 %; +13 a +17 % | **cumple**, ídem | aislada: +10 a +18 %, 3,8–10,7 m³ | aislada: +28 a +32 %, 8,8–17,7 m³ |
| 22,5° | +27–50 %; +29 a +33 % | **cumple**, ídem | **cumple** (L_min 0,29 m: 45.459 subpasos, ×5) | aislada: +30 a +34 %, 9,1–18,8 m³ |
| 30° | +36–60 %; +34 a +39 % | **cumple**, ídem | aislada: +21 a +28 %, 7,0–16,1 m³ | aislada: +32 a +36 %, 9,8–20,2 m³ |
| 37° | +45–60 %; +37 a +43 % | **cumple**, ídem | aislada: +21 a +28 %, 7,0–15,9 m³ | aislada: +31 a +35 %, 9,5–19,3 m³ |
| 45° | +45–60 %; +39 a +44 % | **cumple** (0,08–0,16 m³ al campo, < 0,1 % del entrado) | cumple | cumple (w 0,5); w 1: solo t50 |
| 45° por centros (CA-39) | +45–60 %; +39 a +44 % | **cumple** | cumple | cumple |

- **U cumple a todos los ángulos**: con río, M1–M8 en todos; en la carga aislada, todo con w = 0,5 m, y con w = 1 m todo salvo la llegada (+20 %: 12 min frente a 10), que falla igual **a 0°** (el canal alineado con la rejilla) y en S-7/S-7b: es el arranque en seco con R = 8, no el ángulo (A1-T). Almacenado −2,2 a +0,8 %; llegada 0–9 % (w 0,5) o 10 % (w 1, con río).
- **S falla desde 5°** en la llegada y desde 10° en el almacenado (+13 a +44 %): confirma S-7 a cualquier ángulo.
- **EM y EMf no sirven**: con río cumplen (el paso pequeño del río lo tapa), pero en la carga aislada, con largos desiguales (EM: 1,0–3,0 m en la misma recta), la acequia almacena un 10–36 % más, llega un 18–60 % más tarde y desborda 2–20 m³ al campo, con Courant ≤ 0,93 (no es el CFL). EMf, que «funde» las caras cortas pasando el déficit a la siguiente, es peor que EM (más desigualdad). EM solo cumple donde las caras más cortas (0,29 m a 22,5°) obligan a un paso ×5 más pequeño, o donde casi no hay desigualdad (45°).
- Subpasos de U con SCp, carga aislada: 6.776 (0°) a 9.488 (45°) en 2 h, creciendo con el ángulo como 1/(L = T/n); con río, 16.800 en todos (= SC). L de U: 2.000 mm (0°) a 1.415 mm (45°).

### A2 — Arcos (`2026-12-03-cpu-arcos.txt`)
Meandro de cuartos de circunferencia (rumbo de 0° a 180° y vuelta), R = 2–50 m, recta final hasta 300 m; giro de 90° entre dos rectas; trazo mixto 0° + 45° (cambio 1).

| Trazo | U | UP (por primitiva) | EM | EMf |
|---|---|---|---|---|
| Meandro R = 2 m | **cumple** (almac. −2,1 / +0,5 %; L 1,57 m; 0 celdas repetidas) | cumple | aislada: +22 a +28 %, 7–16 m³ | aislada: +25 a +31 %, 8–17 m³ |
| R = 3 m | **cumple** | **aislada: +21 a +24 %, 7–14 m³** (L 1,18–3,27 m) | aislada: +11 a +14 % | aislada: +26 a +30 % |
| R = 5 m | **cumple** | **aislada: +25 a +29 %, 8–16 m³** | aislada: +15 a +20 % | aislada: +29 a +33 % |
| R = 8, 12, 20, 50 m | **cumple** | cumple | aislada: +12 a +24 % | aislada: +25 a +34 % |
| Giro de 90° (rectas) | **cumple** | cumple | aislada: +18 % | aislada: +30 % |
| Mixto 0° + 45° | **cumple** (almac. −2,1 / +0,5 %) | cumple | cumple | cumple |

(«cumple» = A1-T: con w = 1 m en la carga aislada solo falla la llegada, +20 %, igual que la recta a 0°. Con río, las cuatro opciones cumplen en todos los trazos.)
- **U cumple en todos los radios, de 2 a 50 m, con los dos anchos**, y en el giro en ángulo. **Ningún radio deja de representarse en el agua**: con R = 2 m (una celda) la curva cabe en una o dos celdas por cuarto y la cadena sigue sin repetir celdas; el agua ve el largo real (T/n = 1,57 m por cara) y llega y almacena como el canal recto.
- **UP no mejora a U** y falla con R = 3 y 5 m: repartir por primitiva vuelve a hacer desiguales los largos (un cuarto de arco con 2 caras y el siguiente con 3). Con trazos de primitivas largas da lo mismo que U.
- El trazo **mixto** (densidades de caras distintas, 2,0 y 1,41 m por cara reales) cumple con U aunque U da 1,66 m a todas: lo que importa es la suma (el almacenado y la llegada totales) y la uniformidad, no dónde está cada metro.

### A3 — Reparto del largo (`2026-12-03-cpu-{ca39,rectas,arcos,recalculo}.txt`)
- **Suma de largos = `T` exacta** (mm) en todos los trazos resueltos con U, UP, EM y EMf (A1, A2: 30 trazos; A4: 2.200). S no la cumple (por eso falla).
- **CA-39 (45° por centros, pendiente 0,003):** EM y EMf, caras interiores 1.414–1.415 mm y solera −0,00424 a −0,00425 m por cara: **cumple**. U da 1.415–1.416 mm (± 2 mm): en esa prueba los 300 m no terminan en un centro (106,07 pasos en diagonal) y U reparte el resto entre todas las caras. Con un trazo de centro a centro, U da T/n = 1.414,2 mm (**E**). La solera, −0,00425 m: cumple.
- **Largos de U:** 1.415–2.000 mm en recta (T/n ≥ Δx/√2 en cualquier recta, **E**), 1.562–1.649 mm en los meandros, 1.152–3.570 mm en los 2.000 trazos al azar (los extremos son arcos sueltos de 2–4 m con 1–2 caras). **No hay caras cortas que fundir**: ni largo mínimo ni fusión hacen falta con U, y la fusión de EMf empeora el agua.
- **Esquinas:** 106 cruces exactos por esquina en la recta por centros; la regla de D5 los resuelve sin empates indecisos.
- **Ida y vuelta** (cambio 2): 3 de 2.000 trazos al azar; con la regla, 0 cadenas inválidas.

### A4 — Recalcular (`2026-12-03-cpu-recalculo.txt`)
Trazos al azar en 4 km: rectas de 200 m, arcos de R = 5–50 m (hasta 90°) y arco + recta (200 m); reparto U.

| Acequias | 1 hilo, ms (mediana / máx.) | 16 hilos | Primitivas (trazo, bytes) | Caras (lista de caras, bytes) |
|---|---|---|---|---|
| 200 | 7,3 / 10,9 | 2,6 / 3,3 | 276 (≈ 9,8 KB) | 19.412 (≈ 155 KB) |
| 2.000 | 69,2 / 69,5 | 6,7 / 16,0 | 2.699 (≈ 97 KB) | 184.859 (≈ 1,5 MB) |

Mismo hash con 1 y 16 hilos. Bytes: trazo = 24 B por primitiva + 16 B por acequia; lista de caras = 8 B por cara (celda 4 B, dirección y marcas 2 B, largo 2 B) (**E**).

### A5 — Estabilidad con SCp
- **U:** Courant en régimen 0,88–0,90 en la carga aislada y 0,36–0,52 con río (≤ 1 siempre); 0 negativas; balance 0. El tope del donante salta en el arranque (hasta 9.763 veces en los 2R primeros pasos, Courant de arranque hasta 2,65, como en S-7) y, en algunas pasadas aisladas, también en régimen (hasta 13.618 veces en 2 h): dato, sin negativas ni pérdida de balance.
- **Caras cortas (EM):** con 0,29 m (22,5°) SCp pide 45.459 subpasos en 2 h (×5 frente a U) y el agua queda estable (Courant 0,99) y fiel; el planificador con la cara corta funciona, pero su coste es global. Con U no hay caras < 1,15 m.

### A6 — Determinismo (`2026-12-03-cpu-det.txt`, `2026-12-03-gpu-equivc.txt`)
| Caso | Gemela 16 / 16 / 1 hilos | GPU pasada 1 = 2 = en tramos de 7 | Balance GPU / gemela | GPU frente a gemela |
|---|---|---|---|---|
| EM 22,5° w = 1 (45.459 subpasos) | idéntico | idéntico | 0 / 0 | 130 de 13.366 celdas distintas (máx. 3 unidades); volumen igual |
| EMf meandro R = 5 w = 1 | idéntico | idéntico | 0 / 0 | 300 de 3.451 (máx. 480); volumen −6·10⁻⁵ |
| U 10° w = 0,5 | idéntico | idéntico | 0 / 0 | 146 de 8.600 (máx. 6); volumen 3,6·10⁻⁶ |

La GPU no es igual bit a bit a la gemela (D11, `pow` frente a `Cbrt`), como en S-7.

## Hipótesis
| Hipótesis (origen) | Veredicto | Dato |
|---|---|---|
| El largo real por cara basta a cualquier ángulo, no solo a 45° (decisión del usuario, 2026-12-03) | **CONFIRMADA si el largo se reparte uniforme (U)**; **REFUTADA para el largo exacto por celda (EM)** | U cumple de 0° a 45° y en arcos de 2–50 m; EM, +10 a +28 % de almacenado y desbordes en la carga aislada |
| El reparto uniforme de S-7 (U) basta también en curva | **CONFIRMADA** | Meandros de R = 2–50 m, giro de 90° y trazo mixto: almacenado −2,2 a +0,5 %, llegada como la recta |
| Las caras cortas del reparto exacto obligan a más subpasos (análisis propio) | **CONFIRMADA**, pero no es su problema principal | 0,29 m → ×5 subpasos con SCp (estable); el fallo de EM es de fidelidad con largos desiguales, no de CFL |
| Hace falta un radio mínimo para que el agua vea bien la curva (decisión del 2026-12-03, `radio_curva_min_acequia_m`) | **REFUTADA para el agua** en 2–50 m | U cumple con R = 2 m; el radio mínimo queda como parámetro de forma (vista y obra), no de agua |
| Las cadenas de trazos libres son siempre 4-conexas sin repetición (análisis propio, E2) | **REFUTADA en casos raros** | 3 de 2.000 arcos casi tangentes a una línea de la rejilla van y vuelven por la misma cara; la regla de ida y vuelta lo resuelve |

## Conclusión
**Veredicto: SUFICIENTE** para la parte del trazado libre de ADR-0020: los datos separan las opciones con los criterios fijados antes de medir; la recomendada (U) cumple los criterios de S-7 en todas las rectas (0–45°), todos los arcos (R = 2–50 m), el giro y el trazo mixto, con los dos anchos, con balance 0, Courant ≤ 0,90 con SCp y el mismo hash con 1 y 16 hilos y entre pasadas de la GPU. **Lo que no cumple:** la llegada con w = 1 m en la carga aislada (+20 %), que es del arranque en seco con R = 8 y falla igual en el canal alineado a 0° (Pendiente 4 de S-7b). Una sola máquina (portátil x64, RTX 4070 Laptop).

**Revisión de la medición (sin agentes: el encargo pide no lanzarlos).** ¿Es justa? Todas las opciones comparten trazo, terreno, referencia (una por ancho, la de S-7), planificador SCp y R; los controles son la misma sección perpendicular en un disco de 3 m, en la referencia y en las candidatas. La solera sale de F1 con el L de cada opción: eso perjudica a S (su suma de largos supera T), que ya estaba descartada. Se añadió una opción tras ver las rectas (UP, cambio 1) y una regla tras A4 (cambio 2), anotadas antes de medir lo que afectan; ninguna pasada de A1–A2 cambia con la regla. ¿Se sigue la conclusión? Sí para U frente a S, EM, EMf y UP. El **porqué** del fallo de EM (largos desiguales con paso grande) se deduce de la correlación con el paso y la desigualdad, no se ha aislado (Pendiente 1). El radio mínimo no sale del agua: los datos solo dicen que 2 m basta para ella.

### Recomendación (ordenada por los datos; la elección es del usuario)
**Reparto del largo (preguntas 1, 3 y 5):**
1. **U — largo uniforme por trazo** (el SC de S-7, generalizado). Algoritmo, todo en enteros salvo la longitud de cada segmento:
   1. Trazo canónico de ADR-0016 D3 → polilínea en mm (arcos por mitades hasta 10 mm de flecha).
   2. `T` = suma de los segmentos, cada uno redondeado al mm una vez (`GeoRound`).
   3. Recorrido de la polilínea con celdas semiabiertas [2000·k, 2000·k + 2000): cada cruce con una línea de la rejilla es una cara; cruces ordenados por su fracción exacta (`num/den`, comparación en `long`); en una esquina, la regla de D5. **Ida y vuelta:** si el trazo vuelve por la cara que acaba de cruzar, se quitan la excursión y sus dos cruces.
   4. n caras → `L_k = ⌊T·(k+1)/n⌋ − ⌊T·k/n⌋` mm. Suma = `T` exacta; sin largo mínimo ni fusión.
   5. Solera por F1 con esos `L_k`; almacenamiento de cada celda, la media de los largos de sus caras (S-7).
   - Extremos: nada especial (la celda del extremo almacena el largo de su única cara, como S-7). Giros entre rectas y arcos: el recorrido es continuo; nada especial. Uniones: la celda con 3+ caras se deriva como en S-7 (sin medir con agua: Pendiente 2).
   - **Una acequia larga se reparte entera**; si el diseño quiere tramos con anchos o tipos distintos, cada tramo es su propio trazo con su `T`.
2. **UP — uniforme por primitiva.** Igual a U con primitivas largas; falla con radios de 3–5 m. Sin ventaja.
3. Descartadas: **EM / EMf** (largo exacto por celda, con o sin fusión): almacenan +10–36 % y desbordan en la carga aislada; **S** (2 m): +13–44 % y llegada +18–60 % desde 5–10°.
- **Planificador:** SCp (S-7b) sin cambios; con U la cara más corta de una recta es Δx/√2 (1,414 m), así que el coste es como mucho el de la diagonal de S-7b (SC* en la carga aislada, nada con río).

**`radio_curva_min_acequia_m` (pregunta 2):** el agua no lo pide en 2–50 m. [PREGUNTA: aplicada la recomendada — **2 m para los dos tipos (0,5 y 1 m)**, rango de validación **2–50 m**: 2 m es una celda y el menor radio medido; por debajo, la curva queda dentro de una celda y no se ha medido. Si el diseño quiere curvas más abiertas por aspecto u obra (p. ej. 3–5 veces el ancho, regla práctica no medida aquí), el valor sube sin coste para el agua.]

**Qué guardan el comando y el estado (pregunta 4):**
1. **El trazo es el estado; las caras con su largo se derivan** (como la red de caminos de D3). Estado de una acequia: trazo canónico (≈ 24 B por primitiva), tipo y pendiente o soleras fijadas; las caras (lista de D3) y `L = T/n` se reconstruyen al cargar (2.000 acequias de 200 m: 69 ms con 1 hilo, 7 ms con 16) y entran en la tabla de canales por cara de ADR-0008 D4 con su largo. **El comando** lleva el trazo canónico **y** la lista de caras ya resuelta (D3); la simulación valida que la lista es la que sale del trazo (misma función de D5) y que es una cadena conexa. Con U, el largo por cara no hace falta en el comando: es `T/n`.
2. Solo las caras con su largo (comando de D3 + un largo por cara): la malla visible no podría seguir la curva tras cargar (CA-41) sin guardar otra geometría; 8 B por cara (≈ 1,5 MB con 2.000 acequias).
3. Las dos cosas en el estado: redundante; solo si reconstruir al cargar fuera caro, y no lo es.
- En la GPU, el largo de cara de los registros empaquetados de S-7b está en cm (9 bits, hasta 5,11 m): `T/n` cabe; redondear a cm cambia cada cara ≤ 0,5 cm (≤ 0,35 % de la pendiente local, **E**).

### ADR propuesto
- **ADR-0020 — Canales de cara y obras hidráulicas en el solver** (transversal; el mismo de S-7 y S-7b). Esta ficha cierra la parte del trazado libre: reparto U, regla de ida y vuelta, trazo como estado, rango del radio mínimo.
- **TR que cubre:** TR-agua-016 (largo por cara a cualquier ángulo y curva), TR-trazado-009 (E2 con curvas y la regla de ida y vuelta), y el rango de `radio_curva_min_acequia_m`.
- **Alternativas que llevar:** reparto U / UP / EM(f) / S; estado: trazo + caras derivadas / solo caras / ambos.
- **Propagaciones si se elige lo recomendado:** obras hidráulicas F1 (L_i = `T/n` del trazo) y CA-39 (la cara interior lleva `T/n` ± 1 mm; con un trazo de centro a centro, 1,414 m), CA-40 (rango 2–50 m), Parámetros (`radio_curva_min_acequia_m` = 2 / 2 m); extensión de trazado regla 32 y su pregunta 1; ADR-0016 D5 (regla de ida y vuelta en E2; nota del 2026-12-03: qué lleva el comando) y D3 (el comando de acequias lleva también el trazo); `agua-nucleo.md` §6 (largo por cara = `T/n` del trazo).

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — `L_min` de EMf = 1,414 m; criterio A1-T; criterio A2-R.]
- [PREGUNTA: aplicada la recomendada — `radio_curva_min_acequia_m` = 2 m para los dos tipos, rango 2–50 m; el diseño puede subirlo por aspecto.]
- Una acequia con tramos de pendiente distinta (soleras fijadas por el jugador en puntos intermedios): ¿un trazo o varios? **Decidido por el usuario (2026-12-03, pregunta 8 de ADR-0020): un solo trazo**; las soleras fijadas son la altura de sus puntos de control y F1 corre entre ellas (ADR-0020 D2, «Un trazo se reparte entero»). Tramos de tipo (ancho) distinto sí son trazos distintos.

## Pendiente (fuera de la lista cerrada)
1. Aislar por qué los largos desiguales (EM) desbordan con el paso grande (¿el almacenamiento de celda frente al largo de cara en el esquema local-inercial?). No hace falta para elegir U.
2. Uniones de dos acequias con agua (celda con 3+ caras: su almacenamiento es la mitad de la suma de sus caras) y una acequia que nace de otra.
3. Radios por debajo de 2 m y trazos que se tocan a sí mismos (validación de la herramienta: `cara_con_canal`).
4. La llegada con w = 1 m en la carga aislada (+20 %, arranque en seco con R = 8): Pendiente 4 de S-7b, sigue igual.
5. Promover a la base de spikes `sim/Libre.cs` (trazo en mm, recorrido E2 con ida y vuelta, repartos) como pieza de catálogo (propuesta para la principal).

## Destino
Escrita el 2026-12-20 (sesión r439, `.claude/rules/spikes.md`). Adoptado por el usuario al aprobar ADR-0020 (2026-12-03). Las filas B van a la épica aplazada `production/epics/obras-hidraulicas.md` (filas OH).

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| C1 | Reparto U: `L_k = ⌊T·(k+1)/n⌋ − ⌊T·k/n⌋` mm por trazo, sin largo mínimo ni fusión; regla de ida y vuelta en E2 | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D2 (línea 102) | geometria-compartida | 014 (Hecha) | A |
| C2 | El trazo canónico es estado de la acequia; el comando lleva trazo y lista de caras y la simulación comprueba que salen del trazo | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D2 | obras-hidraulicas | ninguna todavía (OH2) | B (epica aplazada: obras-hidraulicas, fila OH2) |
| C3 | Derivar del trazo toda la tabla de caras (recomendación literal de S-7c) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D1 «Estado y hash» (pregunta 6) | obras-hidraulicas | ninguna | D (motivo: el usuario eligió que la tabla de caras sea estado, alineada con ADR-0008 D9 y ADR-0012 D4; solo la cadena se deriva) |
| C4 | `radio_curva_min_acequia_m` = 2 m para los dos tipos, rango 2–50 m, en `data/` por tipo | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D2 «Radio mínimo» (pregunta 7) y D10 | obras-hidraulicas | ninguna todavía (OH8) | B (epica aplazada: obras-hidraulicas, fila OH8) |
| C5 | Soleras fijadas en puntos intermedios: un solo trazo (antes `[PREGUNTA]`) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D2 «Un trazo se reparte entero» (pregunta 8) | obras-hidraulicas | ninguna todavía (OH9, dentro de OH2) | B (epica aplazada: obras-hidraulicas, fila OH9) |
| C6 | Largo de cara en cm (9 bits) en el registro de la GPU | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D3 | obras-hidraulicas | ninguna todavía (OH3) | B (epica aplazada: obras-hidraulicas, fila OH3) |
| C7 | Uniones de dos acequias con agua y acequia que nace de otra, sin medir (Pendiente 2) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D1 («sin medir con agua») | obras-hidraulicas | ninguna todavía (OH11) | B (epica aplazada: obras-hidraulicas, fila OH11) |
| C9 | Llegada +20 % con w = 1 m en arranque en seco con R = 8 (Pendiente 4): la misma condición que K6 de `spike-coste-canales.md` | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` «Riesgos» (arranque en seco) | obras-hidraulicas | ninguna todavía (OH12) | B (epica aplazada: obras-hidraulicas, fila OH12) |
| C10 | Radios por debajo de 2 m y trazos que se tocan a sí mismos se rechazan al validar el trazo (`cara_con_canal`; Pendiente 3) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D2 «Radio mínimo» y D10 | obras-hidraulicas | ninguna todavía (OH2, con el radio de OH8) | B (epica aplazada: obras-hidraulicas, fila OH2) |
| C11 | Pendientes 1 (por qué EM desborda con el paso grande) y 5 (promover `sim/Libre.cs` a la base de spikes) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` «Alternativas consideradas», largo de la cara | — | ninguna | D (motivo: la 1 no hace falta, EM quedó descartada (C8) y U no desborda; la 5 es una propuesta de herramienta de spikes para la principal, no una decisión del juego) |
| C8 | Opciones UP, EM, EMf y S | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` «Alternativas consideradas», largo de la cara | — | ninguna | D (motivo: descartadas por medida: desbordan o almacenan de más) |
