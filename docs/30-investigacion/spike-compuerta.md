---
titulo: Spike S-7e — pérdida local de la compuerta según la apertura
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md, docs/30-investigacion/spike-esquina-canales.md, docs/30-investigacion/spike-acequias-libres.md, docs/30-investigacion/spike-coste-canales.md, docs/10-sistemas/agua/obras-hidraulicas/especificacion.md, docs/20-arquitectura/agua-nucleo.md]
origen: ADR-0020, pregunta 4 (decisión del usuario 2026-12-03, mini-spike antes de la historia de compuertas); sesión en paralelo spike-compuerta, sin usuario delante
resultado: "(se rellena al cerrar)"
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

## Resultados
(pendiente)

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — criterios G1, G4, G7 y G11, ver la tabla.]
- [PREGUNTA] Falta un TR de la respuesta hidráulica de la compuerta (para `/create-architecture`, sesión principal).

## Pendiente (fuera de la lista cerrada)
