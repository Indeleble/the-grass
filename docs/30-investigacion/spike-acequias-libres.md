---
titulo: Spike S-7c — acequias con trazado libre (rectas a cualquier ángulo y arcos) como escalera de caras con el largo real del trazo
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/30-investigacion/spike-esquina-canales.md, docs/30-investigacion/spike-coste-canales.md, docs/20-arquitectura/agua-nucleo.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0016-geometria-compartida.md, docs/10-sistemas/agua/obras-hidraulicas/especificacion.md, docs/10-sistemas/agua/obras-hidraulicas/pruebas.md, docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md]
origen: decisión del usuario (2026-12-03) de trazar las acequias con la misma libertad que los caminos; último dato antes de ADR-0020; sesión en paralelo spike-acequias-libres, sin usuario delante
resultado: "(se rellena al cerrar)"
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

## Resultados
(se rellena al medir)

## Hipótesis
| Hipótesis (origen) | Veredicto | Dato |
|---|---|---|
| El largo real por cara basta a cualquier ángulo, no solo a 45° (decisión del usuario, 2026-12-03) | | |
| El reparto uniforme de S-7 (U) basta también en curva | | |
| Las caras cortas del reparto exacto obligan a más subpasos (análisis propio) | | |

## Conclusión
(se rellena al cerrar)

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — `L_min` de EMf = 1,414 m; criterio A1-T; criterio A2-R.]

## Pendiente (fuera de la lista cerrada)
