---
titulo: Spike — CFL local por caras, trozos menores en G, fricción implícita y acequias como canal de cara
sistema: transversal
estado: borrador
fecha: 2026-11-28
relacionados: [docs/30-investigacion/spike-agua-optimizacion-tormenta.md, docs/30-investigacion/agua-realismo-y-renuncias.md, docs/30-investigacion/estado-del-arte-agua.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/agua/hidrologia/especificacion.md]
origen: séptimo spike del agua (preguntas nuevas del quinto spike: paso local sobre las celdas que fijan el CFL y trozos de 8×8; medidas baratas de agua-realismo-y-renuncias.md)
resultado: "sin decidir; opciones medidas: CFL local (tormenta −47 %, pico +19 %, falla en láminas finas), conmutado (pico = G, tormenta −42 %), α 0,85 (pico −9 %, tormentas −13/−18 %, falla la tormenta en un solo paso); ninguna lleva el pico a ≤ 3 ms; canal de cara para acequias de 0,5–1 m (error ≤ 1,3 %); tirones del sistema"
---

# Spike: ¿cuánto ganan G y su gemela con un CFL local por caras, trozos menores y fricción implícita, y puede una celda de 2 m llevar una acequia de 0,5–1 m en sus caras?

## Pregunta
Seis partes, en este orden (orden del encargo; la 6 solo si queda tiempo):
1. **CFL local por caras.** El paso global lo fija la lámina más profunda, y P0 del quinto spike mostró que pocas celdas lo fijan (excluir el 1 % más profundo daría ×2 en la tormenta y ×1,35 en el pico). Si solo las caras de esas celdas se subciclan (m pasos finos dentro de cada subpaso grueso) con balance entero exacto y determinismo, ¿cuánto bajan el coste en el pico y en la tormenta, en la gemela de CPU y en G con el render, y cuánto se pierde de fidelidad?
2. **Trozo de 8×8 y activación cada 16 subpasos en G.** Cambian el hash de G. ¿Llevan la mediana del pico a **≤ 3 ms** y mantienen la fidelidad?
3. **Fricción totalmente implícita** (Tanaka y Yoshioka 2017) en la gemela: ¿permite un α mayor que 0,7 de forma estable y fiel?
4. **Acequia como canal en las caras de la celda** (ancho y cota del canal por cara, sin bajar la celda): acequias de 0,5 y 1 m sobre celdas de 2 m frente a una referencia de 0,5 m. ¿Llevan el caudal con fidelidad y cuánto cuestan?
5. **Equivalencia G–gemela** con obstáculos (cota elevada) y con lluvia repartida.
6. **Tirones de ~440 ms** con el perfilador de Godot.

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-agua-001 | Método del agua | hidrología, «Pendiente de arquitectura» |
| TR-agua-003 | CPU o GPU, con referencia en CPU | ídem |
| TR-agua-004 | Activación dispersa coherente con lo que leen otros sistemas | ídem |
| TR-agua-007 | Determinismo del agua: orden estable, cantidades discretas | ídem |
| TR-agua-009 | Presupuesto de coste por tick | ídem |
| TR-determinismo-001 | Mundo determinista por semilla | premisas |
| [PREGUNTA] falta el TR | Obstáculos del agua que cambian en tiempo de juego (edificios) | quinto spike, preguntas abiertas |
| [PREGUNTA] falta el TR | Acequias y canales más estrechos que la celda (obras hidráulicas sin especificación) | `agua-realismo-y-renuncias.md` §1.15, pregunta abierta 4 |

## Decisiones que alimenta
ADR del método del agua (G y sus variantes de paso y de trozo); ADR de determinismo y unidades del agua; ADR de tormenta; futura especificación de `agua/obras-hidraulicas` (ancho mínimo de acequia) y ADR de su representación; ADR de obstáculos del agua.

## Restricciones
- Premisas de `CLAUDE.md`: `Simulation` en C# puro sin Godot; RNG con semilla inyectada; sin `DateTime` ni `Random` globales; valores en datos (`sim/agua.params.json`, `sim/valle/valle.params.json`); agua en todo el mapa.
- Decisiones vigentes del usuario (no se reabren): agua 2D en todo el mapa (4 km, celdas de 2 m), sin zonas declaradas por el jugador; mismo resultado a cualquier velocidad; determinista; enteros de 0,1 L con balance exacto; lectura asíncrona R = 3; presupuesto GPU 4 ms por fotograma; única máquina de referencia este portátil; edificios como obstáculo de cota elevada; 10x con la mediana y se pierde tiempo real en los pasos lentos (S1, S7); fidelidad IoU ≥ 0,9 y pico ≤ 5 % frente a la 2D de 0,5 m en el hidrograma y frente a la 2D de 2 m en la tormenta (S2).
- ADRs vigentes: ninguno aprobado en este dominio.
- Determinismo: GPU, hash idéntico entre ejecuciones; gemela en CPU por tolerancia (no bit a bit: `pow` frente a `Cbrt`) y, en CPU, hash idéntico con 1, 8 y 16 hilos.
- Máquina de medición (la de los spikes 3–5): portátil i7-13700HX (16 núcleos, 24 hilos), 31,7 GB, NVIDIA GeForce RTX 4070 Laptop GPU (Vulkan), Windows 11 10.0.26300. Consola: .NET 8, `Release`, afinidad a 16 hilos lógicos. Godot 4.7.2 mono, Forward+, ventana 1280×720 y driver real.
- **Carga fija de la GPU al medir** (hallazgo 6 del quinto spike: el reloj depende de la carga): todas las medidas de tiempo de GPU con el render, 60 fps de tope y 1 paso por fotograma; `nvidia-smi` cada 500 ms en cada pasada.
- **Sesión en paralelo `spike-agua-6`** (subrejilla, sin reloj, ≤ 4 hilos) puede estar en marcha: esta sesión es la única que mide tiempos. En cada medida se anota si había procesos `dotnet` o Godot de otra sesión (`scripts/estado-maquina.ps1`); las medidas clave se repiten sin ella si llega a terminar.
- Arranque: normal (encargo de la sesión principal, 2026-11-28). Sesión sin usuario delante: métricas y criterios del encargo; las aclaraciones de medida se anotan como tales y no mueven umbrales.
- Base de spikes: **v1.1** (`BASE-VERSION.txt`). La carpeta quedó creada por una sesión anterior detenida, sin commit: es una copia sin cambios del código del quinto spike (comprobado con `git diff --no-index`: solo faltan sus resultados). Se reaprovecha.

## Opciones
### Parte 1 — CFL local por caras (opción C, nueva)
Cada paso del mundo: n_g = subpasos globales con la lámina máxima (como G, con el resumen del paso k − R). Con un factor **m** (dato, par o impar), el paso grueso usa **n_c = ⌈n_g / m⌉** subpasos (redondeado a par). La lámina umbral h_u es la mayor que el CFL admite con Δt_c = 60 s / n_c, con los mismos márgenes que la cuenta global: h_u = ((α·Δx/Δt_c)²/g − margen_m) / (1 + margen_rel), en unidades enteras.
- **Clasificación por cara, con el estado del subpaso:** una cara es **fina** si alguna de sus dos celdas tiene más de h_u (comparación entera, igual en CPU y GPU). La lámina de cara nunca supera la mayor de las dos celdas, así que una cara gruesa siempre cumple su CFL con Δt_c.
- **Subpaso grueso:** las caras gruesas mueven agua con Δt_c como siempre (lectura de la instantánea V, tope de 1/4 del donante). Las caras finas no mueven nada y conservan su q y su resto.
- **m pasos finos** con Δt_c / m, solo sobre las caras finas: (a) cada cara fina calcula su movimiento con la V del momento (tope de 1/4 del donante); (b) cada celda tocada por una cara fina suma sus movimientos finos. Ninguna celda baja de 0 (como mucho 4 caras × 1/4), el balance es exacto en enteros y el orden no cuenta (cada cara y cada celda se calculan una vez por paso fino con la misma instantánea).
- El máximo de trozo (activación y resumen) queda = máx(valores tras el paso grueso, valores tras cada paso fino de las celdas tocadas): puede sobrestimar un poco, nunca subestima, y es igual en CPU y GPU.
- **En G:** el núcleo fusionado clasifica, se salta las caras finas y apunta en dos listas las caras finas y las celdas tocadas (`atomicAdd`: el orden de la lista cambia, el resultado no). Por paso fino, dos despachos directos (caras, celdas), dimensionados con el máximo de caras finas del resumen del paso k − R por un factor y un margen (el despacho indirecto es inutilizable en Godot 4.7.2); se cuenta si una lista desborda. Los contadores alternan por paridad del subpaso grueso. Por subpaso grueso: 1 + 2m despachos.
- Variantes: m = 2 y m = 4.
- Ganaría si el trabajo de las caras finas es pequeño y el ahorro de subpasos gruesos no se lo comen los despachos extra. Se descarta si pierde la fidelidad (S2) o si no baja el coste.
- Diferencia con L (cuarto spike, no adoptado): L baja el paso por **trozos** de 16×16 y su nivel lo fija el agua más profunda del trozo; aquí se sube el paso de todo el mapa y solo se subciclan las **caras** de las celdas profundas.

### Parte 2 — trozo de 8×8 y activación cada 16 subpasos
- `t8a8`: trozo (y grupo de trabajo) de 8×8, activación cada 8 subpasos. Menos celdas secas en el cálculo de un cauce estrecho; 4 veces más trozos que activar.
- `t16a16`: trozo de 16×16, activación cada 16 subpasos (la mitad de despachos de activación). La regla «el trozo de halo mide ≥ la ventana» se cumple (T = A).
- (T = 8 con A = 16 no se mide: rompe esa regla; el agua podría cruzar el halo.)
- Se combinan con la mejor variante de la parte 1 si da tiempo.
- Las dos son deterministas y exactas en balance, con otro hash: se mide la fidelidad de su gemela (`--tile`, `--act-every`).

### Parte 3 — fricción totalmente implícita
Hoy (Bates 2010, ec. 11): q⁺ = b / (1 + a·|q|), con b = q − g·h·Δt·S y a = g·Δt·n²/h^{7/3}. Totalmente implícita (Tanaka y Yoshioka 2017): q⁺ + a·|q⁺|·q⁺ = b, con la solución cerrada q⁺ = signo(b)·(√(1 + 4a|b|) − 1)/(2a): mismo coste por cara, sin iteraciones. Se mide en la gemela con α = 0,7 / 0,9 / 1,0 / 1,2 / 1,5, con las dos fricciones.

### Parte 4 — acequia como canal de cara (opción nueva)
Celda de 2 m que **no se baja**: la celda de la acequia guarda, además, una zanja de ancho w y fondo z_c a lo largo de la celda.
- **Almacenamiento:** η(V) = z_c + V/(w·Δx) mientras el agua cabe en la zanja; por encima, la lámina se extiende por toda la celda (z + exceso/Δx²).
- **Caras a lo largo de la acequia:** dos caudales por cara, cada uno con su q y su resto: el de la zanja (ancho w, lámina de cara h_c = máx(η) − máx(z_c)) y el de superficie (ancho Δx − w, h_f = máx(η) − máx(z)). **Caras laterales:** solo superficie (el agua dentro de la zanja no sale por el lado).
- Misma función de cara, unidades de 0,1 L, tope de 1/4 del donante: balance exacto.
- Comparación: **referencia de 0,5 m** con la zanja tallada (1 celda para 0,5 m, 2 para 1 m); en 2 m: **canal de cara** (w = 0,5 y 1 m), **zanja tallada en la celda** (baja la celda: canal de 2 m) y **sin zanja**.
- Escenario: ladera de 1 km × 40 m con pendiente de 0,001 a lo largo de la acequia y 0,01 hacia el campo (la acequia sigue una curva de nivel); zanja de 0,3 m de fondo; caudal de entrada constante (dato); recta y en diagonal (45°).
- La opción más simple: tallar la zanja en la celda de 2 m (canal de 2 m de ancho).

### Parte 5 — equivalencia con obstáculos y lluvia
`bench=gpu mode=equiv-rain` y `mode=equiv-obst`: G en dispositivo local con R = 3 (la misma clase que en el juego) frente a su gemela `intlag` en 1 km.

### Parte 6 — tirones
Perfilador de Godot (o del MCP de Godot) durante una pasada de `R-solo-render-60`.

## Métricas y criterios (fijados el 2026-11-28, antes de medir)
| Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen del criterio |
|---|---|---|---|---|---|
| **P1** Coste de G con CFL local | ms GPU por paso: mediana, p95, máx. | `run-render.ps1` con `kernel=cfl2`/`cfl4` frente a `fused`, intercaladas; pico 240 + 600 pasos (≥ 3 pasadas por variante) y tormenta 100/25/5 % 1 h (1 pasada; el 100 % dos) | 4 km, 2 m, 60 fps, 1 paso por fotograma | Dato: ganancia en el pico y en la tormenta; objetivo del encargo en el pico ≤ 3 ms; en la tormenta, velocidad por presupuesto (≥ 1x, ≥ 10x) | usuario (encargo, S1, S7) |
| P1 Trabajo en la gemela | celdas·subpaso gruesas + evaluaciones de caras finas | `tormenta --methods intlag,cfl2,cfl4` y `coste --flows pico` | 4 km | Dato (ganancia esperable antes de los despachos) | aclaración de medida |
| **P1** Fidelidad del CFL local | error del pico en 248/496/752/992 m; IoU > 5 cm | `tormenta-fid --ref int` (1 km, 100 %, 0 y 1 h) y `fid` (hidrograma frente a 0,5 m y a `int`) | 1 km | IoU ≥ 0,9 y pico ≤ 5 % (S2); frente a la gemela de G, dato | usuario (S2) |
| P1 Determinismo y balance | hash, unidades | gemela: `det` con 16/16/8/1 hilos; GPU: dos pasadas de pico y la tormenta 100 % 1 h dos veces | 1 y 4 km | Idéntico; balance 0; 0 desbordes de lista | usuario |
| P1 Equivalencia G–gemela | volumen, IoU | `bench=gpu mode=equiv kernel=cfl2` | 1 km | Dato (los spikes anteriores: 8e-7, IoU 0,9998) | aclaración de medida |
| **P2** Coste de G con trozo de 8×8 y A = 16 | ms GPU por paso | como P1, pico, ≥ 3 pasadas intercaladas con `fused` | 4 km | Mediana de las pasadas **≤ 3 ms** | usuario (encargo, P2 del quinto spike) |
| **P2** Fidelidad de las variantes | ídem P1 | gemela con `--tile 8 --act-every 8` y `--act-every 16` (`intlag`) | 1 km | S2; frente a `intlag`, dato | usuario |
| P2 Determinismo | hash | dos pasadas de pico | 4 km | Idéntico entre ellas; balance 0 | usuario |
| **P3** Estabilidad y fidelidad con α mayor | error del pico, IoU, velocidad máxima, veces que salta el tope de 1/4 del donante | `fid` (hidrograma frente a 0,5 m) y `tormenta-fid --ref int` (con α = 0,7 semiimplícita como referencia de 2 m) | 1 km | Estable = mismas cifras de S2 que con α = 0,7 (IoU ≥ 0,9, pico ≤ 5 %) y sin crecimiento de los saltos del tope; dato: el α mayor que lo cumple con cada fricción | usuario (S2); aclaración de medida (estabilidad) |
| **P4** Fidelidad de la acequia | caudal en 250/500/750 m en régimen (error %), tiempo de llegada t50, agua fuera de la zanja (IoU de lo mojado > 1 cm), volumen almacenado | `acequia` frente a la 0,5 m | 1 km × 40 m; Q de entrada constante | Caudal en régimen ≤ 5 %, IoU ≥ 0,9 (criterio S2 aplicado a la acequia); el resto, dato | usuario (S2, por analogía; aclaración de medida) |
| P4 Coste de la acequia | ms por paso y celdas·subpaso frente a la misma celda sin acequia | ídem | ídem | Dato | aclaración de medida |
| **P5** Equivalencia con obstáculos y lluvia | volumen, IoU, celdas distintas, balance | `equiv-rain` (100 %, 1 h) y `equiv-obst` (bloque de 10×10 en el cauce) | 1 km | Dato; balance 0 en las dos | aclaración de medida |
| P6 Tirones | fotogramas > 100 ms y su atribución | perfilador | 4 km | Dato | aclaración de medida |

Notas de medida (no cambian umbrales):
1. Velocidad por presupuesto = 240 ms ÷ (ms por paso × 6), como en los spikes 4 y 5.
2. El hash de referencia de G en el pico es `0xAF7FE9579E4F922E` (spikes 4 y 5). Las partes 1 y 2 lo cambian por construcción: se comprueba que cada variante da su propio hash idéntico entre pasadas.
3. Para comparar con el quinto spike se repite `fused` en la misma sesión (el reloj de la GPU varía entre sesiones).

Cambios posteriores a los criterios (ningún umbral se mueve):
1. **P1, regla de la opción (2026-11-28, tras la primera medida de fidelidad de la gemela y antes de cualquier medida de tiempo).** La opción tal como se escribió arriba (clasificar solo por lámina y aplicar «grueso y después fino») **no cumple S2** en la gemela (tormenta de 1 h: pico −12,1 %, IoU 0,806; ver Resultados, P1). Se añaden dos reglas, y la opción medida en tiempos es la corregida:
   - **regla de velocidad:** una cara también es fina si su movimiento grueso haría saltar el tope de 1/4 del donante (el tope actúa como un CFL de velocidad: u·Δt ≤ Δx/4). Se evalúa la cara con Δt_c; si salta el tope, no se aplica y pasa a los pasos finos. Se usa el tope en coma flotante, no el entero (el entero también salta en celdas casi secas, < 4 unidades, igual que en la global). Con un margen κ < 1 (sensibilidad) empeora; se queda κ = 1;
   - **intercalado:** una celda tocada por una cara fina no aplica sus movimientos gruesos de golpe, sino en m partes enteras (⌊M·(f+1)/m⌋ − ⌊M·f/m⌋), una por paso fino. El tope de las caras finas usa el agua que no está comprometida con salidas gruesas pendientes. En el desagüe, la celda guarda esas salidas pendientes hasta su última parte. Así el agua que entra por una cara gruesa no puede salir por una fina en el mismo paso fino; sin intercalado lo hacía y aceleraba el transporte. El balance sigue siendo exacto, ninguna celda baja de 0 (contado en la gemela) y el orden sigue sin contar.
   - Las variantes medidas se llaman `cfl2-i`/`cfl4-i` (gemela) y `cfl2`/`cfl4` (G, siempre intercaladas).
2. **P3, ampliación (2026-11-28, sesión retomada; aclaración de medida).** P3 se planteó solo en la gemela y con retardo 1. Como cumplía, se llevó a G (núcleo `fi`) y se repitió la fidelidad con el retardo de G (R = 3), con los mismos criterios S2. Se añadió el α intermedio 0,85 y la fricción semiimplícita a 0,8 y 0,85, para separar el efecto de la fricción del de α. Ningún umbral cambia.
3. **Detección de la otra sesión.** `spike-agua-8` lanza su banco con una ruta relativa (`sim\bin\…\Banco.dll`), sin el nombre de su worktree. `estado-maquina.ps1` la cuenta como activa si hay un `Banco.dll` que no es de esta sesión (esta sesión no ejecuta su banco de CPU durante las medidas de GPU). Antes de este cambio la columna `spike-agua-6_active` no la veía, pero `other_dotnet_godot` sí la contaba.

## Plan
- Se construye: sobre la copia del quinto spike, `sim/CflWater.cs` (gemela del CFL local, con fricción elegible), `sim/Acequia.cs` (canal de cara y escenario), variantes de G en `godot/GCfl.cs` (CFL local y trozo parametrizable), modos `equiv-rain` y `equiv-obst`, `scripts/estado-maquina.ps1`.
- Se corta: subrejilla (spike-agua-6), otras máquinas, Terrain3D, interfaz, 8 km, formas de hietograma distintas del bloque.
- Orden: P1 (gemela → fidelidad → G → tiempos) → P2 → P3 → P4 → P5 → P6.
- Tiempo máximo: el de la sesión.
- Código: `prototypes/spike-agua-cfl-local-acequias/` · Salidas: `prototypes/spike-agua-cfl-local-acequias/resultados/`

## Piezas copiadas del catálogo y sus defectos conocidos
| Pieza | Origen | Uso aquí | Defectos que se heredan |
|---|---|---|---|
| Base v1.1 (banco, valle, godot) | `prototypes/base` (vía el quinto spike) | Arnés, terreno, plantilla Godot | Valle sintético de un cauce sin afluentes; malla sin LOD ni colisión |
| G en el dispositivo principal (`GpuWaterRender`, `RenderBench`, `run-render.ps1`) | quinto spike | Arnés de render, lluvia repartida y obstáculos | Coste según el reloj de la GPU, que fija la carga; tirones de ~440 ms sin atribuir |
| G fusionada (`GpuIntWaterFused`) y variantes (`GVariants`) | spikes 3 y 5 | Texto de los núcleos | Despacho indirecto inutilizable; no igual bit a bit a la gemela |
| Gemela entera (`IntWater`, `SubstepLag`) | spikes 3 y 4 | Referencia de 2 m y gemela de G | — |
| Escenarios de tormenta y de hietograma | spikes 2–5 | Fidelidad y coste | La fracción de escorrentía es un parámetro, no infiltración |
| Referencia de 0,5 m en caché | spikes 3–5 | Hidrograma frente a 0,5 m | — |

## Registro de ejecución
| Fecha | Commit | Comando | Resultado (`resultados/`) | ¿spike-agua-6 activa? |
|---|---|---|---|---|
| 2026-11-28 | sin commit (código de la primera regla) | `run-cpu.ps1 -Only C-det,C-tfid-0h,C-tfid-1h,C-fid` | `2026-11-28-C-*.txt` | no (`MACHINE` al final de cada archivo) |
| 2026-11-28 | ídem + diagnósticos | `tormenta-fid`/`fid` con `cfl1@1.4`, `cfl2-fi`, `-k50`, `-k25`, `-i`, `-k0` | `2026-11-28-C-diag*.txt` (los de `--no-file`, solo en este registro y en Resultados) | no |
| 2026-11-28 | sin commit (regla corregida) | `run-cpu.ps1 -Only C-det,Ci-tfid-0h,Ci-tfid-1h,Ci-fid,Ci-fid-int,Ci-pico,Ci-tormenta` (`Ci-tormenta` parada a mano tras `intlag` para liberar la CPU) | `2026-11-28-C-det.txt`, `2026-11-28-Ci-*.txt` | no |
| 2026-11-28 | ídem | `bench=gpu mode=equiv2` (hydro `fused`, `cfl2`, tile 8; rain; obst) | `E-*.txt` | no |
| 2026-11-28 | ídem | `acequia` y `acequia --diagonal` | `2026-11-28-A-recta.txt`, `2026-11-28-A-diagonal.txt` | no |
| 2026-11-28 | ídem | `run-cpu.ps1 -Bin sim/bin/alt -Only T8-*,A16-*,F-*` | `2026-11-28-T8-*`, `A16-*`, `F-*` | no |
| 2026-11-28 | `25a5762` (listas con tamaño retrasado) | `run-inter.ps1 -Tag p7` (pico: `fused`, `cfl2`, `cfl4`, `t8`, `a16`, `c2t8`; tormentas 100/25/5 %) | `P-pico-p7-*`, `T-*-p7-*` (tormentas con CFL local inválidas: desbordes) | no |
| 2026-11-28 | `55c6825` (listas de capacidad fija) | `run-inter.ps1 -Tag p7b` (pico: `fused`, `cfl2`, `cfl4`; tormentas `cfl2`, `cfl4`) | `P-pico-p7b-*`, `T-*-p7b-*` | no |
| 2026-11-28 | ídem | `bench=gpu mode=equiv2 kernel=cfl2` (hydro, rain); `run-cpu.ps1 -Only Ck0-*` | `E-hydro-cfl2.txt`, `E-rain-cfl2.txt`, `2026-11-28-Ck0-*` | no |
| 2026-11-28 (sesión retomada) | `c967839`, `c94dc25` (núcleos `fi` y `cfl2fi`, dato `alfa=`) | `equiv2` con `fi` (α 0,7 y 0,9) y `cfl2fi` α 0,9; `run-inter.ps1 -Tag p8` (pico y tormentas) | `E-*-fi0*.txt`, `E-rain-cfl2fi09.txt`, `*-p8-*` | `spike-agua-8` sí desde la 2.ª pasada (CPU, 4 hilos); `spike-agua-6` no |
| 2026-11-28 | ídem | `run-cpu.ps1 -Only G9-*,G8-*,G8s-*,C85-*` (gemela con R = 3) | `2026-11-28-G9-*`, `G8-*`, `G8s-*`, `C85-*` | `spike-agua-8` sí |
| 2026-11-28 | ídem | `run-inter.ps1 -Tag p9` (α 0,8 y 0,85 en `fused` y `cfl2`) | `*-p9-*` | `spike-agua-8` sí |
| 2026-11-28 | ídem | `run-cpu.ps1 -Only G8s-tfid-0h,G80-tfid-0h` (tormenta en un solo paso, α 0,7–0,85) | `2026-11-28-G8s-tfid-0h.txt`, `G80-tfid-0h.txt` | `spike-agua-8` sí |
| 2026-11-28 | sin commit → `b4d7ea3` | P6: `run-render.ps1 -NoSmi` (pico y solo render), `fps=0`, `--rendering-driver d3d12`, ejecutable sin consola | `*-p6-*` | `spike-agua-8` sí |
| 2026-11-28 | `cd1b431` (opción D, `cfl-from=`) | `run-inter.ps1 -Tag p10` (primer intento) y `-Tag p10b` | `*-p10-*`, `*-p10b-*` | `spike-agua-8` sí (salvo una pasada) |

## Resultados

### P1 — CFL local por caras en la gemela (fidelidad y trabajo)
1 km, frente a la 2D de 2 m global (`int`) con la misma lluvia (S2) y, en el hidrograma, también frente a la 0,5 m. Determinismo (`C-det`): `cfl1` da el mismo hash que `intlag` (`0x6AFBD9D360C3E75F`); `cfl2`, `cfl4`, `cfl2-i` y `cfl4-i`, cada una su hash, **idéntico con 16, 16, 8 y 1 hilos**; balance 0 en todas las ejecuciones; 0 celdas negativas con la regla final.

Con m = 2 el umbral en 1 km queda en 0,12–0,17 m (el h_max del valle de 1 km es menor que el de 4 km). Con m = 4 queda en 0–0,006 m: casi todas las caras son finas y la variante se reduce al paso global, así que en 1 km m = 4 no dice nada de la regla.

| Variante (m = 2 salvo indicación) | Tormenta 1 h: pico / IoU 1 h | Tormenta en 1 paso: pico / IoU 1 h | Hidrograma frente a `int`: pico / IoU meseta / IoU tras la bajada (volumen final) | ¿S2? |
|---|---|---|---|---|
| `intlag` (gemela de G, referencia de la comparación) | 0,0 % / 0,997 | 4,9 % / 0,981 | 0,0 % / 1,000 / 0,998 (4274 m³) | Sí |
| Solo lámina, «grueso y después fino» (`cfl2`, primera regla) | −12,1 % / 0,806 | −9,7 % / 0,857 | 22,7 % / 0,865 / 0,560 (6117 m³) | **No** |
| Todo el mapa con α = 1,4 (`cfl1@1.4`, para comparar) | 45,3 % / 0,489 | — | — | No (el tope salta 167 000 veces en el último paso, frente a 1420 con α = 0,7) |
| + regla de velocidad, sin intercalar (`cfl2`, κ = 1) | 7,3 % / 0,930 | — | 9,3 % / 0,929 / 0,560 | No |
| + regla de velocidad con margen κ = 0,5 / 0,25 | 11,9 % / 0,773 · 6,4 % / 0,885 | — | — | No (empeora: no es el tope) |
| **Intercalado + regla de velocidad (`cfl2-i`)** | **0,1 % / 0,995** | 14,7 % / 0,796 | 0,0 % / 1,000 / **0,512 (6265 m³)** | Tormenta 1 h sí; tormenta en 1 paso no; hidrograma sí en meseta y pico, con agua retenida tras la bajada |
| **Intercalado, solo lámina (`cfl2-i-k0`, = el núcleo `cfl2` de G)** | **0,1 % / 0,996** | 20,9 % / 0,722 | 0,0 % / 1,000 / **0,477 (6454 m³)** | Ídem |
| Intercalado con fricción totalmente implícita (`cfl2-fi-i`) | 0,0 % / 0,997 | 27,1 % / 0,763 | 0,0 % / 1,000 / 0,458 (6884 m³) | Ídem |

- **La primera opción falla porque el agua salta dos celdas por subpaso grueso.** Al aplicar primero las caras gruesas y después las finas, el agua que entra por una cara gruesa sale por una fina en el mismo subpaso. Eso acelera el transporte y adelanta los picos. El intercalado lo resuelve en las tormentas repartidas: pico ≤ 0,1 %, IoU ≥ 0,995.
- **Lo que no resuelve ninguna variante es la lámina fina y rápida.** En la tormenta en un solo paso (20 mm de golpe) y en la bajada del hidrograma, el agua de la llanura se queda: el volumen final es un 47–61 % mayor y la extensión, IoU 0,46–0,51. Las caras gruesas de esas láminas usan Δt_c, el doble del global, y el tope de 1/4 del donante (u·Δt ≤ Δx/4) las frena. La regla de velocidad (pasar a fino lo que salta el tope) lo arregla en la tormenta y lo empeora en la bajada; la fricción implícita no lo arregla.
- Dato de contexto: frente a la 0,5 m, la 2D de 2 m **drena la llanura más deprisa que la 0,5 m** (tras la bajada, `intlag` deja 4274 m³ y la 0,5 m, 6978; IoU 0,429). El agua que retiene `cfl2-i` (6265 m³) queda más cerca de la 0,5 m en volumen (IoU 0,714). No es mérito del método: retiene por otra razón (el tope).
- **Trabajo en 4 km, pico** (`Ci-pico`, gemela, 20 pasos): `intlag` 32,4 M celdas·subpaso (162 subpasos); `cfl2-i` 18,7 M gruesas + 5,5 M evaluaciones de caras finas (94 subpasos gruesos, umbral 0,40 m): **≈ ×1,5 menos trabajo**; `cfl4-i` 8,8 M + 17,2 M (44 gruesos, umbral 0,05 m): ≈ ×1,9. El tiempo de CPU sube (207 → 278 y 368 ms) porque las listas finas de la gemela no están optimizadas; el coste que cuenta es el de G (abajo).

- **Tormenta de 3 h** (`Ck0-tfid-3h`, la lluvia más repartida): `cfl2-i-k0` 0,2 % / IoU 0,986; `cfl2-i` 0,1 % / 0,988; `intlag` 0,0 % / 0,992. Las dos cumplen S2, con 64–66 subpasos gruesos frente a 120 de `intlag` y un 47 % menos de celdas·subpaso.

### P1 — CFL local en G: coste con el render
`run-inter.ps1`, 60 fps, 1 paso por fotograma, pasadas intercaladas. Las primeras tormentas (`T-*-p7-cfl*`) **no valen**: las listas finas, dimensionadas con el máximo del paso k − R por un factor, desbordaron en los pasos de subida (52–61 desbordes, balance roto de 10⁷ a 10¹² unidades). Se arregló (commit `55c6825`) con listas de capacidad fija (celdas y 2·celdas: no pueden desbordar) y núcleos finos en bucle de paso de rejilla con un lanzamiento fijo de 1024 × 64 hilos. Las pasadas válidas son las `p7b` (y las de pico `p7`, que dan el mismo hash que las `p7b` y 0 desbordes). `spike-agua-6` no activa en ninguna.

| Variante | Pico: mediana de cada pasada (ms) → mediana | Reloj GPU en el pico | Subpasos gruesos en el pico | Hash del pico (3 pasadas) | Tormenta 1 h, 100 %: mediana / p95 (ms) | 25 %: mediana / p95 | 5 %: mediana / p95 | Balance y desbordes |
|---|---|---|---|---|---|---|---|---|
| `fused` (G) | 4,08 / 4,09 / 4,08 → **4,08** | 1545–1635 MHz | 166 | `0xAF7FE9579E4F922E` | 145,1 / 190 | 94,0 / 115 | 39,5 / 47 | 0 / — |
| `cfl2` | 4,86 / 4,87 / 4,86 → **4,86 (+19 %)** | 2130–2175 | 92 | `0x8BBAB9B8EACFC2CF` | **77,1 y 76,8 / 102 (−47 %)** | **52,1 / 63 (−45 %)** | **23,9 / 28 (−40 %)** | 0 / 0 |
| `cfl4` | 6,98 / 6,89 / 6,91 → **6,91 (+69 %)** | 2475 | 44 | `0xE4AF11392B5C2724` | 76,0 y 76,1 / **209 (+10 %)** | 40,2 / 141 | 18,2 / 54 | 0 / 0 |
| `cfl2` con trozo de 8×8 (`p7`) | 4,86 / 4,87 / 4,76 → 4,86 | 2175 | 92 | `0x242734C72036C59A` | — | — | — | 0 / 0 |

Tormentas: reloj de 2175–2475 MHz en todas (misma carga), 50–68 °C; hash idéntico en las dos pasadas del 100 % de cada variante.

- **En la tormenta, `cfl2` casi divide por dos el coste de G**: −40 % a −47 % en la mediana y −46 % en el p95 del 100 % (190 → 102 ms). Es la primera variante de los siete spikes que baja la tormenta de G a la mitad. Aun así, la tormenta del 100 % sigue por debajo de 1x (240 ÷ (77 × 6) = 0,52x; G daba 0,28x).
- **En el pico, el CFL local es más caro** (+19 % con m = 2, +69 % con m = 4), y eso con la GPU a un reloj un 35–55 % más alto que con `fused` (más despachos → más carga → más reloj). A igual reloj la diferencia sería mayor. El ahorro de subpasos (166 → 92) no compensa los 1 + 2m despachos por subpaso grueso (92 × 5 = 460 frente a 166 de G) ni las listas: en el pico, el río ocupa poco y casi todo el coste es fijo por despacho.
- **`cfl4` gana en la mediana de las tormentas de 25 % y 5 %, pero empeora el p95**: en los pasos de subida casi todas las caras pasan a finas (lista de 3,7–8 M) y el paso cuesta más que con G.
- **El trozo de 8×8 tampoco ayuda a `cfl2`** en el pico (4,86 ms, igual).
- Fidelidad (gemela de este núcleo, `cfl2-i-k0`): cumple S2 en las tormentas repartidas de 1 h y 3 h; **no cumple** en la tormenta en un solo paso (pico 20,9 %, IoU 0,722) y retiene agua en la llanura tras la bajada del hidrograma (IoU 0,477 frente a `int`, +51 % de volumen). Equivalencia G–gemela: ver P5.

### P1 — opción D: conmutar G ↔ CFL local según los subpasos (medida tras la conclusión inicial)
Cada paso usa el CFL local (`cfl2`, α = 0,7) solo si los subpasos globales, calculados con el resumen del paso k − R (determinista), llegan a un umbral (`cfl-from`, dato; aquí 200). Por debajo, el núcleo fusionado de G sobre los mismos buffers. Alternar es seguro: el núcleo grueso del CFL local reescribe `flags` de todas las celdas activas antes de que los núcleos finos los lean, y los contadores se borran en cada paso. `*-p10*`; `spike-agua-8` activa (CPU).

| Variante | Pico: mediana por pasada → mediana (ms) | Hash del pico | Tormenta 1 h 100 %: mediana / p95 | 25 %: mediana / p95 | 5 %: mediana / p95 |
|---|---|---|---|---|---|
| `fused` (G) | 4,02 / 3,99 / 3,94 → **3,99** | `0xAF7FE9579E4F922E` | 145,2 / 190 | 93,9 / 115 | 39,5 / 47 |
| **D (umbral 200)** | 4,10 / 4,08 / 3,99 → **4,08 (+2 %, dentro del ruido entre pasadas)** | `0xAF7FE9579E4F922E` (= G: 166 subpasos < 200) | **84,4 y 84,6 / 117 (−42 %)** | **57,6 / 108 (−39 %)** | 39,4 / 47 (= G, mismo hash: 140 subpasos < 200) |
| D sin núcleo fusionado (primer intento: el núcleo grueso del CFL local sin caras finas) | 4,58 / 4,57 / 4,61 → 4,58 (+15 %) | = G | — | — | — |

- **D conserva el pico de G y se queda con la mayor parte del ahorro del CFL local en la tormenta del 100 %** (−42 % frente al −47 % de C). El p95 sale peor que con C (117 frente a 102 ms): son los pasos de transición, que usan el núcleo fusionado con muchos subpasos.
- El núcleo grueso del CFL local cuesta un 15 % más que el fusionado aunque no haya ninguna cara fina (escribe `flags` y lleva más registros). Por eso D tiene que conmutar al núcleo fusionado y no basta con desactivar las caras finas.
- **Fidelidad: no medida en la gemela** (la gemela no conmuta). Mientras está activa, D tiene las renuncias de C; si no, es G. El umbral depende del mapa: en el valle de 1 km de las pruebas de fidelidad, el hidrograma no pasa de 118 subpasos, así que D con umbral 200 sería G en todo el hidrograma, y la retención en la bajada de C no aparecería. En la tormenta en un solo paso sí se activaría.

### P2 — trozo de 8×8 y activación cada 16: fidelidad de la gemela
`intlag` con `--tile 8 --act-every 8` y con `--act-every 16`, 1 km (la referencia `int` usa los mismos parámetros de trozo, que no cambian su física):

| Variante | Tormenta 1 h frente a `int`: pico / IoU 1 h | Hidrograma frente a 0,5 m: pico / IoU meseta / IoU tras la bajada | Trabajo en el hidrograma (último paso) | ¿S2? |
|---|---|---|---|---|
| `intlag` (trozo 16, A = 8) | 0,0 % / 0,997 | 0,2 % / 0,929 / 0,429 | 6,07 M celdas·subpaso | Sí |
| Trozo 8×8, A = 8 | 0,0 % / 0,997 | 0,2 % / 0,929 / 0,429 | **3,89 M (−36 %)** | Sí |
| Trozo 16, A = 16 | 0,0 % / 0,996 | 0,2 % / 0,929 / 0,429 | 6,07 M | Sí |

- **Las dos variantes conservan la fidelidad** (mismas cifras a tres decimales): el conjunto activo cambia, pero la física de las caras que se calculan es la misma. Con el trozo de 8×8, la gemela calcula un 36 % menos de celdas en el cauce.

### P2 — trozo de 8×8 y activación cada 16: coste de G con el render
`run-inter.ps1`, 60 fps, 1 paso por fotograma, pasadas intercaladas (`P-pico-p7-*`, `T-*-p7-*`); `spike-agua-6` no activa en ninguna (`MACHINE` en cada archivo); 43–48 °C en el pico y 52–68 °C en las tormentas, sin limitación térmica.

| Variante | Pico: mediana de cada pasada (ms) → mediana | Reloj GPU (mediana por pasada) | Hash tras 840 pasos de pico | Tormenta 1 h, 100 % / 25 % / 5 %: mediana (ms) | Balance |
|---|---|---|---|---|---|
| `fused` (G) | 4,04 / 3,86 / 4,03 → **4,03** | 1725 / 1695 / 1635 MHz | `0xAF7FE9579E4F922E` (= spikes 4 y 5) | 145,1 y 145,3 / 94,0 / 39,5 | 0 |
| Trozo 8×8, A = 8 | 4,03 / 4,09 / 4,04 → **4,04** | 1620 / 1560 / 1605 | `0x4AA3C75C6F6748C3` (idéntico en las 3) | 146,7 y 146,8 / 90,3 / **30,1** | 0 |
| Trozo 16, A = 16 | 4,07 / 4,02 / 4,03 → **4,03** | 1575 / 1590 / 1605 | **`0xAF7FE9579E4F922E` (= G)** | — | 0 |

- **Ninguna llega a ≤ 3 ms en el pico**: las dos quedan en 4,03–4,04 ms, igual que G.
- **El trozo de 8×8 calcula un 36 % menos de celdas (gemela) y no ahorra tiempo** en el pico ni en la tormenta del 100 %. Con grupos de 64 hilos baja la ocupación y hay 4 veces más trozos que activar; lo que se ahorra en celdas secas se pierde ahí. Solo gana con la escorrentía dispersa del 5 %: −24 % (39,5 → 30,1 ms), donde los parches mojados son pequeños.
- **A = 16 da el mismo hash que G en el pico**: con el cauce lleno, ningún trozo entra o sale del conjunto activo entre dos activaciones, así que el resultado es el mismo con la mitad de activaciones. El ahorro (21 despachos de un hilo y 21 de activación por paso, de ~208) no se distingue del ruido. En una tormenta sí cambiaría el resultado (no medido en GPU; la gemela cumple S2).
- Determinismo: las 3 pasadas de pico de cada variante y las 2 de la tormenta del 100 % dan el mismo hash; balance 0 en todas.

### P3 — fricción totalmente implícita y α mayor (gemela, retardo 1)
`F-fid` (hidrograma frente a 0,5 m) y `F-tfid-1h` (tormenta de 1 h frente a `int` con α = 0,7 semiimplícita); `cfl1-r1@α` = semiimplícita (Bates), `cfl1-fi-r1@α` = totalmente implícita (Tanaka y Yoshioka). La tormenta en un solo paso (`F-tfid-0h`) se paró a mano tras empezar, para liberar la CPU para las medidas de G: no hay datos.

| α | Fricción | Hidrograma: pico / IoU meseta / subpasos | Tormenta 1 h: pico / IoU 1 h / subpasos | Saltos del tope en el último paso (hidrograma / tormenta) | ¿Cumple S2 en los dos? |
|---|---|---|---|---|---|
| 0,7 | semi | 0,2 % / 0,929 / 118 | 0,0 % / 0,996 / 120 | 354 / 1864 | Sí |
| 0,7 | implícita | 0,2 % / 0,929 / 118 | 0,0 % / 0,996 / 118 | 354 / 120 | Sí |
| 0,9 | semi | **5,3 %** / 0,928 / 106 | **10,1 %** / 0,951 / 88 | 749 / 4710 | **No** |
| 0,9 | **implícita** | **0,2 % / 0,928 / 102** | **1,5 % / 0,942 / 96** | 866 / 470 | **Sí** |
| 1,0 | semi / implícita | 9,4 % / 0,882 · 11,0 % / 0,899 (100) | 23,7 % / 0,695 · 22,7 % / 0,658 (100) | 14 000–15 000 / 5000–7000 | No |
| 1,2 | semi / implícita | 7,0 % / 0,742 · 3,2 % / 0,735 (88–90) | 34–36 % / 0,55 (80–84) | 116 000–125 000 / ~100 000 | No |
| 1,5 | semi / implícita | 30–33 % / 0,64–0,66 (70–74) | 57–61 % / 0,40–0,42 (66) | 0,85–1,3 M / ~300 000 | No |

- **La fricción totalmente implícita sube el α estable de 0,7 a 0,9** con la misma fidelidad: con 0,9 la semiimplícita ya no cumple (5,3 % y 10,1 %) y la implícita sí (0,2 % y 1,5 %). Ganancia: ×1,16–1,23 menos subpasos (118 → 102 en el hidrograma; 118 → 96 en la tormenta). Mismo coste por cara (fórmula cerrada) y a 0,7 da el mismo resultado que la semiimplícita (el hidrograma, idéntico a tres decimales).
- **Con α ≥ 1,0 fallan las dos.** Lo que manda ya no es la fricción, sino el tope de 1/4 del donante: sus saltos se multiplican ×20–×2500 y el agua se frena y se retiene (+60 % a +190 % de volumen en el hidrograma). Es el mismo límite de velocidad (u·Δt ≤ Δx/4) que apareció en la parte 1.
- Es una ganancia de constante, compatible con todo lo demás (también con el CFL local, donde no arregló la lámina fina).

### P3 con el retardo de G (R = 3): el α que se sostiene
La tabla anterior usa retardo 1 para aislar la fricción. G fija los subpasos con el resumen de tres pasos atrás (R = 3), que deja menos margen. Gemela con R = 3 (`G9-*`, `G8-*`, `G8s-*`, `C85-*`; 1 km, misma referencia que arriba):

| Variante (R = 3) | Tormenta 1 h: pico / IoU 1 h / subpasos | Tormenta 3 h: pico / IoU 1 h | Hidrograma frente a 0,5 m: pico / IoU meseta / IoU tras la bajada (volumen) | ¿S2? |
|---|---|---|---|---|
| `intlag` (α = 0,7, semi) | 0,0 % / 0,997 / 120 | 0,0 % / 0,992 | 0,2 % / 0,929 / 0,429 (4274 m³) | Sí |
| α = 0,8 semi (`cfl1@0.8`) | 0,0 % / 0,997 / 106 | 0,2 % / 0,991 | 0,2 % / 0,928 / 0,430 (4288 m³) | Sí |
| **α = 0,85 semi (`cfl1@0.85`)** | **0,0 % / 0,997 / 94** | — | **0,2 % / 0,928 / 0,430 (4295 m³), 98 subpasos** | **Sí** |
| α = 0,8 implícita | 0,0 % / 0,995 / 104 | 0,2 % / 0,993 | 0,2 % / 0,928 / 0,430 | Sí |
| α = 0,85 implícita | 0,0 % / 0,996 / 96 | — | 0,2 % / 0,928 / 0,430 | Sí |
| α = 0,9 implícita (`cfl1-fi@0.9`) | **11,9 %** / 0,905 / 92 | — | 0,2 % / 0,928 / **0,555 (4893 m³, +14 %)** | **No** |
| `cfl2` (CFL local) α = 0,7 | 0,1 % / 0,996 / 66 gruesos | 0,2 % / 0,986 | 0,0 % frente a `int` / 1,000 / 0,477 | Tormentas sí; bajada no (P1) |
| `cfl2` α = 0,8 / 0,85 | 0,5 % / 0,996 · 0,0 % / 0,900 | — | **22,1 % / 0,762 · 13,3 % / 0,801** | No |
| `cfl2` + implícita α = 0,7 / 0,8 / 0,9 | 0,1 % / 0,995 · 0,3 % / 0,996 · **11,2 % / 0,691** | — | 0,2 % / 0,928 · **21,2 % / 0,756** · **15,1 % / 0,905** | Solo α = 0,7 |

- **Tormenta en un solo paso** (20 mm de golpe, `G8s-tfid-0h`, la prueba más dura): α = 0,7 da pico 4,9 % / IoU 0,981 (cumple, igual que `intlag`); **α = 0,85 da 11,0 % / 0,984 (no cumple)**; **α = 0,8 da 20,0 % / 0,806, con +64 % de agua al final (3685 frente a 2250 m³), y α = 0,75 da 6,2 % / 0,923** (`G80-tfid-0h`): ninguna cumple. El error no crece de forma monótona con α (0,8 es peor que 0,85). Con la lámina de 20 mm de golpe, cualquier α > 0,7 queda en la zona en que el tope de 1/4 del donante decide el resultado.
- **Con R = 3, α = 0,9 ya no se sostiene** ni con fricción implícita (pico 11,9 % en la tormenta). La conclusión de P3 con retardo 1 (α = 0,9 implícita cumple) no se traslada a G.
- **α = 0,85 con la fricción semiimplícita de siempre cumple el hidrograma y las tormentas repartidas de 1 y 3 h**, con la misma agua retenida tras la bajada que α = 0,7 (4295 frente a 4274 m³), **pero no la tormenta en un solo paso** (11,0 %). En ese margen, la fricción implícita no aporta nada (mismos subpasos y mismas cifras).
- **El CFL local no admite subir α**: con α ≥ 0,8, `cfl2` falla el hidrograma (pico −13 % a −22 %). Las dos ganancias no se suman: el CFL local ya lleva las caras gruesas al límite del tope de 1/4 del donante.

### P3 en G: coste con el render
`run-inter.ps1`, 60 fps, 1 paso por fotograma, intercaladas (`*-p8-*`, `*-p9-*`). `spike-agua-8` estuvo activa en casi todas (CPU, 4 hilos, sin GPU; `MACHINE` en cada archivo). Lo comprueba `fused`: 4,05–4,11 ms en el pico y 145,1–145,2 ms en la tormenta, iguales a las pasadas sin ella. Núcleo `fi` = G con la fricción totalmente implícita (misma fórmula cerrada que la gemela); `alfa=` cambia el dato α.

| Variante | Pico: mediana por pasada → mediana (ms) | Subpasos en el pico (mediana) | Reloj en el pico | Tormenta 1 h 100 %: mediana / p95 | 25 %: mediana / p95 | 5 %: mediana / p95 | ¿S2 en la gemela con R = 3? |
|---|---|---|---|---|---|---|---|
| `fused` (G, α = 0,7) | 4,09 / 4,08 / 4,08 · 4,05 / 4,07 / 4,07 → **4,07** | 166 | 1545–1815 MHz | 145,2 / 190 | 93,9 / 115 | 39,5 / 47 | Sí |
| `fi`, α = 0,7 | 4,15 / 4,15 / 4,13 → 4,15 (+2 %) | 166 | 1545–1605 | — | — | — | Sí (equivalente a la gemela: 3e-4, IoU 0,999) |
| **`fused`, α = 0,85** | 3,67 / 3,69 / 3,73 → **3,69 (−9 %)** | 140 | 1350–1440 | **125,6 / 167 (−13,5 %)** | **79,1 / 98 (−16 %)** | **32,5 / 38 (−18 %)** | Hidrograma y tormentas repartidas sí; tormenta en un solo paso no (11,0 %) |
| `fused`, α = 0,8 | 3,84 / 3,80 / 3,86 → 3,84 (−6 %) | 144 | 1425–1470 | — | — | — | Sí |
| `fi`, α = 0,9 | 3,86 / 3,86 / 3,87 → 3,86 (−5 %) | 136 | 1380–1410 | 121,1 / 156 (−17 %) | 77,8 / 96 | 30,9 / 37 | **No** |
| `cfl2fi`, α = 0,9 | 4,57 × 3 → 4,57 (+12 %) | 78 gruesos | 1950–1980 | 66,6 / 84 (−54 %) | 42,1 / 51 | 18,7 / 21 | **No** |
| `cfl2`, α = 0,85 | — | — | — | 67,2 / 85 | 43,1 / 52 | 18,9 / 22 | **No** |
| `cfl2`, α = 0,7 (P1) | 4,86 (+19 %) | 92 gruesos | 2130–2175 | 77,1 / 102 (−47 %) | 52,1 / 63 | 23,9 / 28 | Tormentas sí; bajada no |

Hash idéntico entre pasadas en todas; balance 0; 0 desbordes de lista.

- **Subir α de 0,7 a 0,85 es la ganancia más barata del spike**: es un dato y no cambia el código. Baja el pico un 9 % (4,07 → 3,69 ms) y las tormentas un 13–18 %. Cumple S2 en la gemela con el retardo de G, salvo en la tormenta en un solo paso.
- **En el pico, el ahorro de trabajo se convierte solo en parte en milisegundos.** Con α = 0,85 hay un 16 % menos de subpasos, pero el reloj de la GPU baja de ~1590 a ~1390 MHz: con el tope de 60 fps, menos carga lleva a menos reloj (hallazgo 6 del quinto spike). Por eso el pico no llega a ≤ 3 ms con ninguna variante (la mejor, 3,69 ms).
- Con el CFL local pasa al revés: más despachos suben el reloj (1950–2175 MHz) y aun así el pico sale más caro.
- Equivalencia G–gemela con fricción implícita: con α = 0,7, equivalentes (volumen 3e-4, IoU 0,999). Con α = 0,9 divergen en la bajada (44–47 pasos con distinto número de subpasos, 2–3 % de volumen, IoU 0,91–0,95): con el α al límite del tope, G y la gemela se separan más (`E-*-fi09`, `E-rain-cfl2fi09`).

### P4 — acequia como canal de cara
`acequia` (recta) y `acequia --diagonal`; ladera con la acequia en una curva de nivel (pendiente 0,001), campo con pendiente 0,01, zanja de 0,3 m; 2 h; control en 250/500/750 m (recta) y 100/200/300 m (diagonal). Referencia: 0,5 m con la zanja tallada. Balance 0 en todas.

| Caso | Modelo | Caudal en régimen (error frente a 0,5 m) | Llegada t50 (retraso frente a 0,5 m) | Volumen almacenado | Agua en el campo | Subpasos por paso |
|---|---|---|---|---|---|---|
| Recta, 0,5 m, 0,03 m³/s | 0,5 m tallada | 100 % de la entrada | 12 / 25 / 39 min | 96,2 m³ | 0 | 279 |
| | **canal de cara 2 m** | **0,0 %** | **0 / 0 / 0 min** | 96,4 m³ | 0 | 70 |
| | zanja tallada en la celda de 2 m | 0,0 % | +10 / +21 / +31 min | 169,2 m³ | 0 | 51 |
| | sin zanja (2 m) | 0,0 / −0,4 / **−15,4 %** | +24 / +47 / +68 min | 216 m³ (todo en el campo) | 1340 celdas | 47 |
| Recta, 1 m, 0,06 m³/s | 0,5 m tallada | 100 / 99,5 / 98,7 % (rebosa un poco: 1,3 m³) | 11 / 24 / 36 min | 189,2 m³ | 1,3 m³ | 303 |
| | **canal de cara 2 m** | **0,0 / 0,5 / 1,3 %** | **+1 / +1 / +3 min** | 192,7 m³ | 0 | 70 |
| | zanja tallada en la celda de 2 m | 0,0 / 0,5 / 1,3 % | +5 / +10 / +16 min | 255,6 m³ | 0 | 59 |
| | sin zanja | 0,0 / 0,4 / −1,7 % | +19 / +35 / +53 min | 424 m³ en el campo | 2064 celdas | 51 |
| Diagonal 45°, 0,5 m | 0,5 m (escalera de 2 celdas) | 100 % | 10 / 22 / 33 min | 84,8 m³ | 0,4 m³ | 293 |
| | **canal de cara 2 m** | **0,0 %** | **0 / 0 / +1 min** | 86,0 m³ | 0 | 75 |
| | zanja tallada en la celda | −0,1 % | +10 / +20 / +31 min | 158,2 m³ | 0 | 56 |
| | sin zanja | **no llega nada** (−100 %) | — | 216 m³ en el campo | 683 celdas | 93 |
| Diagonal 45°, 1 m | 0,5 m (escalera de 3 celdas) | 100 % | 8 / 16 / 25 min | 127,1 m³ | 1,0 m³ | 294 |
| | canal de cara 2 m | 0,0 % | **+2 / +6 / +9 min** | 171,9 m³ | 0 | 75 |
| | zanja tallada en la celda | 0,0 % | +6 / +14 / +22 min | 232,8 m³ | 0 | 64 |
| | sin zanja | no llega nada | — | 432 m³ en el campo | 1063 celdas | 113 |

- **El canal de cara lleva el caudal de una acequia de 0,5 y 1 m con la celda de 2 m**: error en régimen ≤ 1,3 % y llegada con 0–3 min de retraso en la recta; en la diagonal de 0,5 m, igual. Cumple el criterio (≤ 5 %, sin agua en el campo en ninguno de los dos, como la referencia). El IoU del campo no discrimina: ni la referencia ni el canal mojan el campo (IoU = 1 por vacío; 0,000 en la diagonal de 1 m porque la referencia moja una celda y el canal ninguna).
- **En diagonal la escalera almacena √2 veces el ancho nominal**: el canal de cara pone una zanja de ancho w a lo largo de cada celda de la escalera. Con 0,5 m coincide con la escalera más estrecha de la 0,5 m. Con 1 m la referencia (escalera de 3 celdas) almacena menos, y el canal llega 9 min tarde a 300 m (+27 %). Corregible con el largo de la zanja por celda (w/√2 en las celdas de esquina); no medido.
- **Tallar la zanja en la celda de 2 m** (la opción más simple, que baja la celda) lleva el caudal, pero es un canal de 2 m: almacena 1,4–1,8 veces más y llega un 40–80 % más tarde. Además baja el terreno de 2 m de ancho para todo lo demás (caminos, edificios, terraformación).
- **Sin zanja la acequia no funciona**: el agua se va al campo (en diagonal no llega nada al control).
- **Coste:** las mismas celdas; cada cara de canal calcula dos caudales (una cara de cada celda de la acequia). El paso global lo fija el agua más profunda: con la zanja (0,3 m) más el calado, 70–75 subpasos frente a 47–56 sin canal en esta ladera. En el mapa real lo fija el río (1,4 m): la acequia no sube los subpasos salvo que sea el agua más profunda.

### P5 — equivalencia G–gemela con lluvia y obstáculos
`bench=gpu mode=equiv2` (G = `GpuWaterRender` en dispositivo local, R = 3; gemela = `CflWater` con m = 1, R = 3, subpasos pares), 1 km:

| Escenario | Volumen GPU / CPU (diferencia relativa) a mitad / al final | IoU > 5 cm a mitad / al final | Celdas distintas al final | Pasos con distinto número de subpasos | Balance GPU / CPU |
|---|---|---|---|---|---|
| Hidrograma (`fused`) | 2,4e-7 / 2,6e-6 | 0,9996 / 0,9992 | 9991 de 250 000 | 0 | 0 / 0 |
| Lluvia 20 mm en 1 h, 100 % (`fused`) | 3,4e-8 / −1,5e-7 | 0,9993 / 0,9977 | 64 012 | 1 | 0 / 0 |
| Obstáculo 10×10 en el cauce (+2,5 m), puesto en el paso 120 y quitado en el 240 (`fused`) | 1,1e-7 / −1,4e-7 | 0,9997 / 0,9985 | 10 185 | 0 | 0 / 0 |
| Hidrograma, trozo de 8×8 (`fused tile=8`) | 2,4e-7 / 6,3e-6 | 0,9996 / 0,9989 | 10 003 | 1 | 0 / 0 |
| Hidrograma, CFL local (`cfl2` frente a `cfl2-i-k0`) | 6,1e-7 / 6,9e-4 | 0,9995 / 0,868 | 18 362 | 25 | 0 / 0 (0 desbordes de lista) |
| Lluvia 20 mm en 1 h, CFL local (`cfl2` frente a `cfl2-i-k0`) | −2,1e-6 / −1,6e-4 | 0,9956 / 0,9962 | 72 485 | 0 | 0 / 0 (0 desbordes) |

- **Con lluvia y con obstáculos, G y su gemela son equivalentes** (como en el hidrograma de los spikes 3 y 4): diferencias de volumen ≤ 1,5e-7 e IoU ≥ 0,998. No es igual bit a bit (`pow` frente a `Cbrt`).
- **Con el CFL local, la equivalencia se pierde en la bajada** (IoU 0,868 al final; a mitad, 0,9995): la diferencia de `pow` frente a `Cbrt` cambia qué caras son finas en el borde del umbral y el número de subpasos de 25 pasos, y la lámina fina de la llanura es sensible a eso (la misma zona que la gemela retiene frente a `int`). El volumen sigue casi igual (6,9e-4).

### P6 — tirones de ~440 ms
No se usó el perfilador de Godot: una cadena de pasadas cortas, cambiando una cosa cada vez, bastó para descartar las causas internas (`*-p6-*`). Cada pasada dura 600 fotogramas.

| Pasada | Fotogramas > 20 ms | Duración (ms) | Tiempo real (s; ideal 10) |
|---|---|---|---|
| Pico `fused`, sin `nvidia-smi` | 17 | 421–461 | 16,8 |
| Solo render (sin agua, sin GC: 0 colecciones), sin `nvidia-smi` | 18 | 433–477 | 17,2 |
| Solo render, sin tope de fps (6000 fotogramas, ~680 fps) | 13 en 15 s | 498–518 | 15,4 (ideal 8,8) |
| Solo render con D3D12 en lugar de Vulkan | 19 | 459–463 | 18,0 |
| Solo render con el ejecutable sin consola (sin tubería de salida) | 21 | 434–464 | 18,4 |
| Todas las pasadas `p8` (19:45–19:53; pico, 12 pasadas) | **0** | — | 10,0 |
| Pasadas `p7`/`p7b` (10:40–11:03) · `p9` (20:09–20:13) | 1–17 · 17–26 | 415–486 | 10,8–12,4 · — |

- **El tirón no lo provoca nada del juego ni del arnés**: aparece sin simulación de agua, sin recolección de basura, sin `nvidia-smi`, sin tope de fps, con Vulkan y con D3D12, y sin la tubería de la consola. Durante el tirón no sube el tiempo de GPU del render ni el del agua (máximos de 1,5 y 5–7 ms): el hilo principal se queda bloqueado fuera de la GPU.
- **Es intermitente y periódico**: un tirón de ~450–520 ms cada ~1 s (38 fotogramas a 60 fps más el propio tirón) durante unos ratos, y ninguno durante otros (las 12 pasadas `p8`). No depende de `spike-agua-8`: estaba activa en las `p8` sin tirones y en las `p9` con tirones.
- Candidatos, sin confirmar: un proceso del sistema con contexto en la GPU (`nvidia-smi` lista Steam y LM Studio; LM Studio, como proceso de cómputo) o la presentación con Optimus (la pantalla va por la gráfica integrada: `Disp.A Off`). No se cerraron programas del usuario. Siguiente paso posible: Windows Performance Recorder durante un rato con tirones, o repetir con Steam y LM Studio cerrados.
- **Efecto en las medidas**: no cambia el tiempo de GPU por paso (la métrica de los criterios). Sí cambia el tiempo real y la velocidad conseguida: una pasada de 10 s ideales tarda 17–18 s cuando hay tirones, y eso explica las velocidades conseguidas bajas de algunos archivos (p. ej. 5,9x con un presupuesto de 10,3x).

## Hallazgos
1. **El CFL local por caras (m = 2) casi divide por dos la tormenta de G** (−40 % a −47 %; 145 → 77 ms en la del 100 %) y cumple S2 en las tormentas repartidas, **pero encarece el pico un 19 %** (más despachos por subpaso) y retiene agua en las láminas finas y rápidas (tormenta en un solo paso: pico 20,9 %; bajada del hidrograma: +51 % de volumen). La primera regla escrita (solo lámina, grueso y después fino) falla S2. Para cumplir hacen falta el intercalado de los movimientos gruesos en partes por paso fino y, opcionalmente, la regla de velocidad. Con m = 4, el pico cuesta un 69 % más.
2. **Con el retardo de G (R = 3) el margen de α es menor que con retardo 1.** α = 0,85 con la fricción de siempre cumple el hidrograma y las tormentas repartidas (pico −9 %, tormentas −13 % a −18 % en G), pero no la tormenta en un solo paso. Ningún α entre 0,75 y 0,85 la cumple, y el error no es monótono: solo α = 0,7 la cumple. α = 0,9 falla incluso con la fricción totalmente implícita. Con R = 3, la fricción implícita no aporta nada frente a la semiimplícita.
3. **Las dos ganancias no se suman**: el CFL local solo cumple con α = 0,7. Con α ≥ 0,8 falla el hidrograma (pico −13 % a −22 %). El límite común es el tope de 1/4 del donante, que actúa como un CFL de velocidad (u·Δt ≤ Δx/4).
4. **Ninguna variante baja el pico a ≤ 3 ms.** Trozo de 8×8: 4,04; A = 16: 4,03; α = 0,85: 3,69; CFL local: 4,86. En el pico, el ahorro de trabajo se convierte solo en parte en milisegundos: con el tope de 60 fps, menos carga hace que la GPU baje el reloj (con α = 0,85 hay un 16 % menos de subpasos y el tiempo baja un 9 %).
5. **El trozo de 8×8 calcula un 36 % menos de celdas y no ahorra tiempo**, salvo con la escorrentía dispersa del 5 % (−24 %). Con A = 16 el pico da exactamente el hash de G.
6. **Una acequia de 0,5–1 m cabe en una celda de 2 m como canal en sus caras**: caudal en régimen con error ≤ 1,3 % y llegada con 0–3 min de retraso, sin bajar la celda. Tallar la zanja en la celda lleva el caudal, pero como un canal de 2 m (llega un 40–80 % más tarde y almacena 1,4–1,8 veces más). Sin zanja, la acequia no funciona.
7. **G equivale a su gemela con lluvia y con obstáculos** (volumen ≤ 1,5e-7, IoU ≥ 0,998). Con el CFL local, o con α al límite (0,9), la equivalencia se pierde en la bajada (IoU 0,87–0,95). Las láminas finas cerca del umbral amplifican la diferencia entre `pow` y `Cbrt`.
8. **Los tirones de ~450 ms son del sistema, no del juego** (P6). Son intermitentes, de ~1 por segundo durante ratos, y no afectan al tiempo de GPU por paso.
9. **Conmutar G ↔ CFL local por paso (D) conserva el pico de G** (mismo hash) y se queda con −39 % a −42 % en las tormentas fuertes. Hace falta el núcleo fusionado por debajo del umbral: el del CFL local sin caras finas cuesta un 15 % más.
10. Arreglo de método: las listas finas de G dimensionadas con el máximo del paso k − R desbordaron en la subida de la tormenta (balance roto). Con capacidad fija y bucle de paso de rejilla no pueden desbordar, sin coste medible.

## Hipótesis
| Hipótesis | Estado | Dato |
|---|---|---|
| (P1) El CFL local con m = 2 baja la tormenta del 100 % en G un ≥ 30 % con la misma fidelidad (S2) | **Parcial** | −47 % en la mediana (145 → 77 ms) y cumple S2 en las tormentas repartidas de 1 y 3 h; no cumple en la tormenta en un solo paso (pico 20,9 %) ni en la bajada del hidrograma (retiene un 51 % más de agua) |
| (P1) El CFL local no empeora el pico más de un 5 % | **Refutada** | +19 % con m = 2 (4,08 → 4,86 ms) y +69 % con m = 4 |
| (P2) El trozo de 8×8 o A = 16 llevan el pico a ≤ 3 ms | **Refutada** | 4,04 y 4,03 ms (G: 4,03). El trozo de 8×8 solo gana con la escorrentía del 5 % (−24 %) |
| (P3) La fricción totalmente implícita admite α > 0,7 con la misma fidelidad | **Confirmada con retardo 1, sin valor práctico con R = 3** | Con retardo 1: α = 0,9 implícita cumple y la semiimplícita no. Con R = 3: α = 0,9 falla con las dos; α = 0,85 cumple también con la semiimplícita (sin código nuevo), salvo la tormenta en un solo paso |
| (P4) El canal de cara de 0,5 y 1 m lleva el caudal con error ≤ 5 % e IoU ≥ 0,9 frente a la 0,5 m | **Confirmada** (el IoU no discrimina) | Error en régimen ≤ 1,3 %; retraso de 0–3 min en la recta y de hasta 9 min en la diagonal de 1 m |

## Conclusión
Sin decidir: son opciones medidas para el ADR del método del agua, el de tormenta y la futura especificación de obras hidráulicas. Todas parten de G (`fused`, α = 0,7): pico 4,07 ms y tormenta del 100 % en 1 h 145 ms por paso.

| Opción | Qué gana (G con el render, 4 km) | A qué renuncia | Fidelidad S2 (gemela, R = 3) | Coste de implementación |
|---|---|---|---|---|
| **A. G tal cual (α = 0,7)** | — | — | Cumple todo, también la tormenta en un solo paso | Ninguno |
| **B. α = 0,85** (un dato) | Pico −9 % (3,69 ms); tormentas −13 % a −18 % | Fidelidad en la tormenta concentrada en un solo paso (pico 11,0 % frente a 4,9 %) | Hidrograma y tormentas de 1 y 3 h sí; un solo paso no | Ninguno (cambio de `data/`) |
| B'. α = 0,75–0,8 (un dato) | Pico −6 % con 0,8 (3,84 ms) | Falla aún más la tormenta en un solo paso (0,75: 6,2 %; 0,8: 20,0 % y +64 % de agua retenida): no es un término medio seguro | Hidrograma y tormentas de 1 y 3 h sí; un solo paso no | Ninguno |
| **C. CFL local por caras, m = 2, α = 0,7** | Tormentas −40 % a −47 % (100 %: 77 ms; p95 190 → 102) | Pico +19 % (4,86 ms); láminas finas y rápidas: la tormenta en un solo paso (20,9 %) y la bajada del hidrograma retienen agua (+51 %); equivalencia G–gemela peor en la bajada (IoU 0,87) | Tormentas repartidas sí; un solo paso y bajada no | Alto: 3 núcleos nuevos, listas, intercalado, 1 + 2m despachos por subpaso grueso |
| **D. Conmutar A ↔ C según los subpasos** (umbral 200, dato) | Pico igual a G (4,08 frente a 3,99 ms, mismo hash); tormenta del 100 % −42 % (84 ms; p95 117), 25 % −39 %, 5 % igual a G | Las renuncias de C mientras está activa (tormenta en un solo paso); un umbral más que fijar, que depende del mapa | Como C cuando se activa y como A cuando no (no medida en la gemela) | Alto (el de C, más un núcleo fusionado sobre los mismos buffers); determinista: el umbral se evalúa con el resumen del paso k − R |
| E. Trozo de 8×8 | Solo con la escorrentía del 5 % (−24 %) | Nada en fidelidad; +1 % en la tormenta del 100 % y −4 % en la del 25 % | Cumple | Bajo (parámetro) |
| F. Fricción totalmente implícita | Con R = 3, nada frente a subir α | — | — | Bajo (fórmula cerrada) |

**Acequias**: el **canal de cara** (ancho y cota de la zanja por cara, sin bajar la celda) lleva una acequia de 0,5–1 m en una celda de 2 m con error ≤ 1,3 %. La alternativa simple, tallar la zanja en la celda, es un canal de 2 m: llega un 40–80 % más tarde y baja el terreno de 2 m de ancho. En diagonal falta corregir el largo de la zanja en las celdas de esquina (sin medir). El coste es un caudal más por cara de canal.

**Sigue abierto**: ninguna opción lleva el pico a ≤ 3 ms. La tormenta del 100 % sigue lejos de 1x con todas (C: 0,52x; G: 0,28x). Los tirones de ~450 ms son del sistema y quedan sin atribuir del todo.

## Preguntas abiertas
- [PREGUNTA] falta el TR de los obstáculos del agua (edificios) para `/create-architecture` (heredada del quinto spike).
- [PREGUNTA] falta el TR de las acequias y canales más estrechos que la celda; el ancho mínimo que debe llevar agua es de diseño (`agua-realismo-y-renuncias.md`, pregunta 4).

## Revisión
(pendiente)
