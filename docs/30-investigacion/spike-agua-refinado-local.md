---
titulo: Spike — subrejilla de 8 m con refinado local automático a 2 m donde hay obras más finas que la celda
sistema: transversal
estado: borrador
fecha: 2026-11-28
relacionados: [docs/30-investigacion/spike-agua-subrejilla-embalses.md, docs/30-investigacion/agua-realismo-y-renuncias.md, docs/30-investigacion/estado-del-arte-agua.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/30-investigacion/spike-agua-optimizacion-tormenta.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/construccion/edificios/especificacion.md]
origen: octavo spike del agua, sesión en paralelo spike-agua-8 (sin usuario delante)
resultado: PARCIAL
---

# Spike: ¿subrejilla de 8 m con refinado local automático a 2 m?

## Pregunta
El sexto spike (`spike-agua-subrejilla-embalses.md`) midió que la subrejilla de 8 m reproduce la 2 m en el cauce, la tormenta repartida, el meandro y las casas sueltas, pero **falla con obras más finas que la celda gruesa en posición interior o diagonal**: un muro dentro de la celda deja pasar el 72 % (64–67 % en diagonal), una fila de casas interior no hace remanso (2 m³ frente a 275) y unos bancales con pretil guardan el 6 % de la lluvia frente al 72 % de la 2 m. Ninguna mitigación barata lo arregló todo. La opción 2 de `agua-realismo-y-renuncias.md` §2.1 (refinar a 2 m, de forma automática, las celdas gruesas con obra) quedó sin medir.

Este spike mide, en CPU y **sin reloj** (spike-agua-7 mide tiempos a la vez en esta máquina):
1. la subrejilla de 8 m con **refinado local automático a 2 m** (y la de 4 m con refinado a 2 m): cómo se detecta, interfaz exacta en balance, determinismo, cuántas celdas se refinan en una colonia grande, coste algorítmico y velocidad estimada, y fidelidad en las obras de riesgo y en el cauce;
2. el coste de rehacer el refinado cuando el jugador construye o terraforma (1, 100 y 10 000 celdas), con hash idéntico;
3. por qué en el meandro cerrado la 2 m se aparta de la 0,5 m (IoU 0,70, pico +36 %) y si algo barato lo corrige;
4. si sobra tiempo, la k real del calado de recorrido.

Para cada opción: qué gana, a qué renuncia, riesgos y complejidad. Sin decidir.

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-agua-001 | Método del agua | hidrología, «Pendiente de arquitectura» |
| TR-agua-004 | Activación dispersa coherente con lo que leen otros sistemas | ídem |
| TR-agua-007 | Determinismo del agua: orden estable, cantidades discretas | ídem |
| TR-agua-009 | Presupuesto de coste por tick | ídem |
| TR-determinismo-001 | Mundo determinista por semilla | premisas |
| — | Edificios y obras como obstáculos de cota elevada que cambian durante la partida (regla 10 de edificios, regla 15 de hidrología, caso 8b de edificios) | estado del arte, sexto spike |

## Decisiones que alimenta
ADR del método del agua (resolución de cálculo frente a resolución publicada; malla no uniforme); ADR de obstáculos del agua (cómo se representan las obras finas); ADR de determinismo y unidades. Pregunta abierta del sexto spike: «¿se mide el refinado local a 2 m de las celdas gruesas con obra?».

## Restricciones
- Decisiones vigentes que no se reabren: agua 2D en todo el mapa (4 km), **sin zonas declaradas por el jugador**, mismo resultado a cualquier velocidad, determinista, enteros de 0,1 L con balance exacto; edificios como obstáculo de cota elevada.
- **Sin medidas de reloj como resultado.** Se cuenta el trabajo (subpasos gruesos y finos, celdas·subpaso de cada nivel, franjas de interfaz·subpaso) y se **estima** la velocidad con el rendimiento medido de G (≈ 5·10⁹ celdas·subpaso/s). Máximo 4 hilos, fijados en 4 núcleos de eficiencia (máscara 0xF00000).
- Máquina del cuarto spike (i7-13700HX, RTX 4070 Laptop, Windows 11 10.0.26300), consola .NET 8 `Release`.
- Base de spikes **v1.1** (`prototypes/spike-agua-refinado-local/BASE-VERSION.txt`), partes `banco,valle`; piezas del sexto spike copiadas sin tocar su carpeta.
- Sesión sin usuario delante: lo que no fija el encargo se marca como aclaración de medida.

## Opciones
### R. Subrejilla con refinado local (`rl8`: 8 m → 2 m; `rl4`: 4 m → 2 m)
- **Dos estados por celda gruesa.** Una celda gruesa sin refinar es la de `sg8`: volumen entero V, nivel por su tabla de 16 cotas, F franjas por cara. Una celda **refinada** guarda el volumen en sus F² celdas de 2 m (como G); su V grueso es 0.
- **Detección automática (sin zonas del jugador), solo con el relieve de 2 m:** para cada celda gruesa, se inunda desde su celda fina más baja (camino minimax por caras dentro de la celda gruesa) y se calcula la **barrera interior** B = máx (cota de paso − cota propia) de sus celdas finas: la altura del umbral que separa una parte de la celda de su punto más bajo. Si B ≥ `umbral_barrera_m`, la celda se refina. Lo detecta todo obstáculo que **parte** la celda gruesa (muro interior o diagonal, pretil, fila de casas, caballón de acequia). No lo detecta lo que ya representa la subrejilla: una obra sobre la cara (la franja toma la cota mayor), una casa suelta que el agua rodea dentro de la celda, una ladera o un escalón sin cubeta. No se refinan las columnas del borde de entrada y salida.
- **Variante `e` (cambio brusco de cota):** refina además si dos celdas finas vecinas dentro de la celda gruesa difieren ≥ `umbral_escalon_m`. Se mide cuántas celdas añade y si mejora los bancales sin pretil.
- **Caras.** Gruesa–gruesa: la de `sg8`, sin cambios. Fina–fina (dentro de una celda refinada o entre dos refinadas): la cara de G (`IntWater.Face`, mismas cuentas). **Interfaz gruesa–refinada:** cada una de las F franjas une el nivel η de la celda gruesa con **una** celda fina de la refinada; cota de la franja = la mayor de las dos celdas finas a ambos lados de la cara (regla de `sg8`); distancia entre centros (Δx + Δx_f)/2 = 5 m; caudal inercial local con su propio arrastre y su movimiento entero.
- **Balance exacto en la interfaz:** cada franja mueve unidades enteras de V grueso a la celda fina o al revés. Tope del donante: una celda fina, 1/4 por cara y subpaso (como G); una celda gruesa, un **presupuesto** por cara de 1/4 de su V al empezar el subpaso grueso, que gastan sus franjas en orden fijo. La suma de topes de las 4 caras no pasa de V: nunca hay volumen negativo.
- **Paso en el tiempo, dos niveles (subciclado):** las celdas gruesas fijan n_c subpasos con el CFL a 8 m; las refinadas (y las gruesas que tocan la interfaz) fijan n_f con el CFL a 2 m. Cada subpaso grueso hace r = ⌈n_f / n_c⌉ subpasos finos de las celdas refinadas y de las franjas de interfaz. Orden fijo: caras gruesas → volumen grueso → r × (caras finas y de interfaz → volumen fino y de la interfaz). **Variante `g` (sin subciclado):** todo el mapa con n = máx(n_c, n_f), para medir lo que cuesta no tener dos niveles.
- **Editar:** al cambiar cotas finas se rehacen la tabla y las franjas (como en `sg8`) y se vuelve a detectar la celda. Al refinar, el V grueso se reparte a las celdas finas por nivel (unidades enteras; el resto, a las más bajas por cota e índice); al desrefinar, se suman. Exacto.
- **Comprobación del marco:** sin ninguna celda refinada, `rl8` es `sg8` y debe dar su mismo hash. Con todo refinado (`rl8all`), debe parecerse a la 2 m (`int`).

### Opción más simple que podría bastar
`sg8s` (mitigación 1 del sexto spike): arregla los muros rectos y las filas, no los diagonales ni los bancales. Es la línea de base de las obras.

### Meandro cerrado (pregunta 3): candidatas a explicar y corregir la 2 m
- `int@1`: la 2 m entera a 1 m (convergencia con la resolución).
- `ref@2`, `ref@1`: la 2D de referencia (float) a 2 y 1 m (separa el entero de la resolución).
- `sg@0.5x4`: subrejilla **dentro** de la 2 m: celdas de 2 m con tablas y franjas sacadas del relieve de 0,5 m (conductancia de cara de 0,5 m). Coste por celda como `sg2` con F = 4.
- `rl@0.5x4e`: celdas de 2 m con refinado local a 0,5 m donde hay cambios bruscos de cota (las orillas del cauce).

## Métricas y criterios (fijados antes de medir)
| # | Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen |
|---|---|---|---|---|---|---|
| 1 | Marco | hash | `rl8` sin obras frente a `sg8` (`det`); `rl8all` frente a `int` en el hidrograma | 1 km | Hash idéntico; `rl8all`: IoU ≥ 0,99 y pico ≤ 1 % frente a `int` (aclaración: no idénticos porque los trozos de activación son de 16 celdas gruesas, no finas) | sexto spike (marco) |
| 2 | Falsos positivos de la detección | celdas gruesas refinadas en el valle natural sin obras | `detectar` en el valle de 4 km (ruido 0,6 m, el de `coste`) y en el de 1 km (ruido 0,1 m, el de `fid`) para B ≥ 0,10 / 0,15 / 0,20 / 0,25 m | 4 km, 1 km | **`umbral_barrera_m` = el menor de esos valores que refine < 1 % de las celdas gruesas del valle de 4 km**; se fija con este dato antes de medir la fidelidad | aclaración de medida |
| 3 | Muro (recto en las 4 columnas finas, diagonal 45°) | fuga en % del agua entrada | `riesgo --casos muro`, como en el sexto spike | 1 km | \|fuga − fuga de la 2 m\| ≤ 5 % del agua entrada | regla 10 de edificios |
| 4 | Bancal con pretil (y sin pretil) | retenido a 1 h y al final; IoU > 1 cm en los bancales | `riesgo --casos bancal-pretil,bancal` | 1 km | \|retenido − retenido en la 2 m\| ≤ 5 % de la lluvia e IoU ≥ 0,9 (con pretil); sin pretil, el volumen | terraformación; sexto spike |
| 5 | Fila de casas con hueco de 12 m (4 posiciones) | remanso, IoU, pico | `riesgo --casos fila` | 1 km | IoU ≥ 0,9, pico ≤ 5 % **y remanso dentro de ±20 % del de la 2 m** (aclaración: el sexto spike lo dejó como dato y mostró que IoU y pico no ven la fila; se fija ahora, antes de medir) | edificios 8b |
| 6 | Casas sueltas | IoU, pico | `riesgo --casos casas` | 1 km | IoU ≥ 0,9, pico ≤ 5 % | regla 10 de edificios |
| 7 | Cauce | IoU meseta y pico frente a la 0,5 m; tormenta repartida 3 h frente a `int` | `fid`, `tormenta-fid --reparto-h 3` | 1 km | IoU ≥ 0,9, pico ≤ 5 % | usuario (S2) |
| 8 | Balance | unidades | entradas − salidas − almacenado | todas | 0 exacto | usuario |
| 9 | Determinismo | hash FNV-1a de V, v fino, caudales | `det-rl`: 1 km con muro diagonal, bancales con pretil y fila, pico + tormenta del 25 %, 4, 4, 2 y 1 hilos; `editar-rl` con ediciones a mitad, 4, 4 y 1 hilos | 1 km | Idéntico | usuario |
| 10 | Celdas refinadas en una colonia grande | celdas gruesas refinadas y % del mapa; por tipo de obra | `colonia`: valle de 4 km con colonia sintética (abajo), escenarios pequeño y grande | 4 km | Dato | encargo |
| 11 | Coste algorítmico con la colonia | n_c, r, celdas gruesas abiertas·subpaso, celdas finas·subpaso, franjas de interfaz·subpaso | `colonia --coste`: pico (4 h de calentamiento + 20 pasos) y tormenta del 100 % (120 pasos), `rl8`, `rl8g`, `sg8` | 4 km | Dato | encargo |
| 12 | Velocidad estimada en GPU | ms por paso y x | **ESTIMACIÓN:** trabajo equivalente de G = celdas gruesas abiertas·subpaso × (2F + 3)/3 + celdas finas·subpaso × 1 + franjas de interfaz·subpaso × 1/3; tiempo = trabajo ÷ 5·10⁹/s, banda × 1–1,5 (tablas, lista de bloques refinados); velocidad = 40 ms ÷ tiempo | 4 km | 10x ⇔ ≤ 20 M equivalentes por paso (mediana); dato | usuario (S1, S7) |
| 13 | Coste de editar el refinado | celdas gruesas que se vuelven a detectar, transiciones, unidades repartidas, caras puestas a cero, operaciones de la detección | `editar-rl`: 1, 100 y 10 000 celdas finas cambiadas en un paso (edificio, fila de edificios, terraformación de 200 × 200 m) | 1 km (no depende del mapa) | Dato; hipótesis < 1 ms (ESTIMACIÓN) | encargo |
| 14 | Meandro: qué explica la 2 m | IoU meseta, pico, IoU tras la bajada, celdas mojadas, volumen | `fid --amp 200 --lambda 400 --jitter 6 --seed 42` con las candidatas de arriba, frente a la 0,5 m en caché | 1 km | Dato; «corrige» si cumple IoU ≥ 0,9 y pico ≤ 5 % frente a la 0,5 m | encargo |

**Colonia sintética (fijada antes de medir; datos en `sim/agua.params.json`, `refinado.colonia_*`):** en el valle de 4 km, entre x = 1000 y 3000 m y a menos de 400 m del cauce, sin tocar el cauce:
- edificios: 50 (pequeña) o 200 (grande), de 6 a 16 m de lado (+3 m); la mitad sueltos y la mitad en filas de 4 a 8 con 2 m entre ellos;
- muros: 1 o 5 km, tramos rectos de 20 a 100 m con orientación aleatoria, 1 celda de grueso, +1,5 m;
- acequias: 1 o 5 km, zanja de 1 celda, 0,5 m bajo el terreno, con caballón de 1 celda y +0,3 m en el lado de abajo, en tramos de 50 a 200 m;
- bancales con pretil: 5 o 20 ha de ladera en rectángulos de 100 × 100 m, como los del sexto spike (6 m, 0,75 m, pretil de 0,3 m).

## Plan
- Se construye: copia de la base v1.1; piezas del sexto spike (`SubWater`, `Escenarios`, `IntWater`, `RefWater`, `Grid`, valle, caché de referencias); refinado local en `SubWater` (modo activado solo para `rl*`, para que `rl8` sin refinar sea `sg8` por construcción); escenarios `detectar`, `colonia`, `det-rl`, `editar-rl` y las candidatas del meandro en `fid`.
- Se corta: GPU (estimada), render, reloj, 8 km, compuertas, infiltración; la referencia de 0,5 m de la semilla 7 solo si cabe.
- Orden: marco → detección y umbral → obras de riesgo → cauce → colonia (celdas y coste) → editar → meandro → k del calado de recorrido.
- Código: `prototypes/spike-agua-refinado-local/` · Salidas: `prototypes/spike-agua-refinado-local/resultados/`

## Piezas copiadas del catálogo y sus defectos conocidos
| Pieza | Origen | Uso aquí | Defectos que se heredan |
|---|---|---|---|
| Base v1.1 (banco, valle) | `prototypes/base` | Arnés y terreno | Valle sintético de un cauce sin afluentes |
| Subrejilla (`SubWater`) | sexto spike | `sg8`, `sg8s` y la base de `rl*` | Lámina fina y secado peores que la 2 m; tormenta de golpe (+130 %) sin calado de recorrido |
| Gemela entera (`IntWater`) | cuarto spike | 2 m de referencia de las obras (`sg2`) y caras finas | Subpasos globales; retiene la mitad del agua de la 0,5 m en relieve fino |
| Agua 2D de referencia (`RefWater`) | cuarto spike (de S2) | 0,5 m del hidrograma y del meandro | float32 |
| Escenarios de riesgo, fidelidad y tormenta | sexto spike | Muro, bancales, casas, fila, hidrograma, tormenta | La escorrentía es una fracción, no infiltración |
| Referencias de 0,5 m en caché | sexto spike | Hidrograma y meandro de la semilla 42 | Las de su `fid` |

## Registro de ejecución
| Fecha | Commit | Orden | Salida |
|---|---|---|---|
| 2026-11-28 | a031805 | `detectar --threads 4` | `resultados/2026-11-28-detectar.txt` |
| 2026-11-28 | e9d55ec | `det --methods sg8,rl8x,sg4,rl4x,rl8` · `det-rl` | `resultados/2026-11-28-det-marco.txt`, `2026-11-28-det-rl.txt` |
| 2026-11-28 | 4fb9e16 | `riesgo --methods sg8s,rl8,rl8e,rl4,rl8g` | `resultados/2026-11-28-riesgo-rl.txt` |
| 2026-11-28 | c888b15 | `fid --ref int --methods rl8all,sg8,rl8` · `editar-rl` | `resultados/2026-11-28-fid-marco.txt`, `2026-11-28-editar-rl.txt` |
| 2026-11-28 | a4f7f48 | `colonia --coste` | `resultados/2026-11-28-colonia.txt` |
| 2026-11-28 | 8756b4d | `colonia --tamanos 1 --methods rl8 --coste --no-pico --reparto-h 3 --coste-methods sg8,rl8` | `resultados/2026-11-28-colonia-reparto.txt` |
| 2026-11-28 | f2b8454 | `fid --amp 200 --lambda 400 --jitter 6 --seed 42 --methods int,ref@2,sgx4@0.5,sg8` | `resultados/2026-11-28-meandro-a.txt` |
| 2026-11-28 | f92d752 | ídem `--methods int+c4,sg8+c4` · `--methods int+w,sg8+w` | `resultados/2026-11-28-meandro-c4.txt`, `-meandro-w.txt` |
| 2026-11-28 | f92d752 | ídem `--methods int@1,ref@1` | `resultados/2026-11-28-meandro-1m.txt` |
| 2026-11-28 | f92d752 | `colonia --tamanos 1 --methods rl4 --coste --coste-methods sg4,rl4` | `resultados/2026-11-28-colonia-rl4.txt` |

## Resultados
Sin reloj: todo el coste es trabajo contado y la velocidad es **ESTIMACIÓN** con el rendimiento de G (métrica 12).

### 1. Marco y determinismo (métricas 1, 8 y 9)
- `rl8x` (refinado activado, umbral infinito: no refina nada) da el **mismo hash** que `sg8` (`0x1F225A953BA9BF93`) y `rl4x` el de `sg4` (`0xE3BCDE580ADC167F`), en 4, 4, 2 y 1 hilos. Sin celdas refinadas el código es la subrejilla.
- `det-rl` (1 km, muro diagonal + bancales con pretil + fila, pico + tormenta del 25 %): `rl8`, `rl8e`, `rl8g` y `rl4` **idénticos** en 4, 4, 2 y 1 hilos; **balance 0** en todos.
- `rl8` en el valle de `det` (ruido 0,6 m, sin obras) también es idéntico entre hilos; ese valle ya tiene celdas refinadas por cubetas naturales.

### 2. Detección y umbral (métrica 2)
| Valle | Celda gruesa | B ≥ 0,10 | B ≥ 0,15 | B ≥ 0,20 | B ≥ 0,25 | Escalón ≥ 0,5 m (variante `e`) | Operaciones por celda |
|---|---|---|---|---|---|---|---|
| 4 km, ruido 0,6 m | 8 m | 0,47 % | 0,26 % | 0,15 % | 0,08 % | **28,7 %** | 278 |
| 4 km, ruido 0,6 m | 4 m | 0,00 % | 0 | 0 | 0 | **24,8 %** | 37 |
| 1 km, ruido 0,1 m | 8 m | 0,01 % | 0 | 0 | 0 | 7,2 % | 289 |
| 1 km, ruido 0,1 m | 4 m | 0 | 0 | 0 | 0 | 3,5 % | 37 |

- Con el criterio fijado antes de medir, **`umbral_barrera_m` = 0,10 m** (0,47 % del valle de 4 km a 8 m). Los positivos del valle natural son cubetas del ruido de 0,6 m: el agua sí se queda en ellas, así que no son del todo falsos.
- La variante `e` (escalón ≥ 0,5 m) **no sirve como detector en un relieve natural**: refina un cuarto del valle de 4 km (las laderas tienen pendientes de más del 25 % a 2 m). Solo se mide en el 1 km como dato.
- La detección cuesta unas 280 operaciones por celda gruesa de 8 m (37 a 4 m): unos 70 M para todo el mapa de 4 km, una vez al cargar.
- **A 4 m (F = 2) la barrera interior solo existe en diagonal**: en un bloque de 2 × 2 toda celda fina toca una cara gruesa, así que un muro recto siempre cae sobre una cara y la franja ya lo representa. `rl4` solo refina diagonales y cubetas.

### 3. Obras de riesgo (métricas 3 a 6), 1 km, frente a la 2 m (`sg2`)
`riesgo --methods sg8s,rl8,rl8e,rl4,rl8g` → `resultados/2026-11-28-riesgo-rl.txt`. Agua entrada en el muro: 27 894 m³.

| Caso | 2 m | `sg8s` (mitigación 1) | `rl8` | `rl8e` | `rl4` | `rl8g` |
|---|---|---|---|---|---|---|
| Muro, columna fina 0 | fuga 0 | 0 ✔ | 0 ✔ (0 refinadas) | 0 ✔ | 0 ✔ | 0 ✔ |
| Muro, columna 1 | 1 m³ | 1 ✔ | 1 ✔ (63 refinadas) | 1 ✔ | 0 ✔ | 1 ✔ |
| Muro, columna 2 | 1 m³ | 139 (0,5 %) ✔ | 1 ✔ (62) | 1 ✔ | 0 ✔ | 1 ✔ |
| Muro, columna 3 | 1 m³ | 0 ✔ | 0 ✔ (0) | 1 ✔ | 0 ✔ | 0 ✔ |
| **Muro diagonal 45°** | 0 | **18 582 m³ (66,6 %) ✘** | **0 ✔ (68 refinadas)** | 0 ✔ | 0 ✔ | 0 ✔ |
| Bancal sin pretil: retenido 1 h / final | 3 % / 2 % | 0 % / 0 % | 0 % / 0 % | 2 % / 1 % | 1 % / 1 % | 0 % / 0 % |
| ↳ IoU > 1 cm (1 h / final) | — | 0,31 / 0,33 ✘ | 0,31 / 0,33 ✘ (49) | 0,66 / 0,58 ✘ | 0,72 / 0,77 ✘ | 0,31 / 0,33 ✘ |
| **Bancal con pretil: retenido 1 h / final** | **72 % / 71 %** | 64 % / 64 % | **70 % / 69 %** | 71 % / 71 % | 71 % / 71 % | 70 % / 69 % |
| ↳ IoU > 1 cm (1 h / final) | — | 0,22 / 0,22 ✘ | **0,965 / 0,970 ✔** (266) | 0,982 / 0,984 ✔ | 0,978 / 0,981 ✔ | 0,967 / 0,970 ✔ |
| Casas sueltas (150): IoU, pico | — | 0,988, 0,0 % ✔ | 0,983, 0,1 % ✔ (1) | 0,969, 1,1 % ✔ | 0,992, 0,0 % ✔ (0) | 0,983, 0,1 % ✔ |

- El **muro diagonal** y los **bancales con pretil**, los dos casos que ninguna mitigación del sexto spike resolvía, quedan dentro del criterio con `rl8`, refinando 68 y 266 celdas gruesas respectivamente.
- Los **bancales sin pretil** retienen muy poco en la 2 m (3 %, 30 celdas mojadas): el volumen queda dentro del 5 % de la lluvia en todos los métodos, pero la IoU de tan pocas celdas no se cumple. La barrera no los detecta porque no hay cubeta: el agua se queda en las celdas finas del pie de cada escalón. `rl8e` los detecta (como escalón) y se acerca, pero refina 27 veces más celdas.
- Las **casas sueltas** no se refinan (el agua las rodea dentro de la celda) y la subrejilla ya las representa bien.
- `rl8g` (sin subciclado) da casi lo mismo que `rl8`: el subciclado no cambia la fidelidad.

**Fila de casas** (4 m de grueso, hueco de 12 m en el cauce). Remanso = subida del volumen aguas arriba al final de la meseta, frente a la 2 m; criterio ±20 %. IoU ≥ 0,96 y pico ≤ 2,1 % en todos los métodos y posiciones.

| Columnas finas de la fila | Remanso en la 2 m | `sg8s` | `rl8` | `rl8e` | `rl4` |
|---|---|---|---|---|---|
| 0–1 | 293 m³ | 316 (+8 %) ✔ | 316 (+8 %) ✔ (1 refinada) | 246 (−16 %) ✔ | 263 (−10 %) ✔ |
| **1–2 (interior)** | 275 m³ | **429 (+56 %) ✘** | **231 (−16 %) ✔** (22) | 240 (−13 %) ✔ | 221 (−20 %) ✔ por poco |
| 2–3 | 273 m³ | 303 (+11 %) ✔ | 303 (+11 %) ✔ (0) | 255 (−7 %) ✔ | 260 (−5 %) ✔ |
| 3–0 | 281 m³ | 296 (+5 %) ✔ | 296 (+5 %) ✔ (0) | 279 (−1 %) ✔ | 234 (−17 %) ✔ |

`rl8` cumple en las cuatro posiciones, también en la interior, que el sexto spike no conseguía (sin mitigación: 2 m³ frente a 275; `sg8s`: +56 %). Cuando la fila toca una cara gruesa, `rl8` no refina y da los mismos números que `sg8s`: la franja ya lleva la cota de la fila.

### 4. Cauce y marco con todo refinado (métricas 1 y 7)
`fid --ref int --methods rl8all,sg8,rl8` → `resultados/2026-11-28-fid-marco.txt`.
- `rl8all` (todas las celdas interiores refinadas) frente a la 2 m entera: **IoU 1,000 en la meseta, 0,992 tras la bajada y pico 0,0 %**: la interfaz y el subciclado no alteran el cauce.
- En el valle del cauce (ruido 0,1 m) `rl8` **no refina ninguna celda** y da el **mismo hash** que `sg8`. Su fidelidad en el cauce y en la tormenta repartida es, por tanto, la de `sg8` medida en el sexto spike (cumple frente a la 0,5 m); la lluvia no cambia la detección, que solo depende de las cotas.

### 5. Colonia grande: celdas refinadas y coste (métricas 10, 11 y 12)
`colonia --coste` → `resultados/2026-11-28-colonia.txt`. Valle de 4 km (250 000 celdas gruesas de 8 m; 1 000 000 de 4 m).

**Celdas refinadas** (entre paréntesis, % de las celdas gruesas tocadas por ese tipo de obra que se refinan):

| Colonia | Método | Refinadas (naturales) | % del mapa | Bancales | Acequias | Muros | Edificios | Filas |
|---|---|---|---|---|---|---|---|---|
| Pequeña | `rl8` | 1 341 (380) | 0,54 % | 807 (64 %) | 85 (36 %) | 76 (44 %) | 5 (5 %) | 6 (5 %) |
| Pequeña | `rl4` | 600 (0) | 0,06 % | 553 (13 %) | 46 (9 %) | 1 (0 %) | 3 (1 %) | 0 |
| **Grande** | **`rl8`** | **4 343 (380)** | **1,74 %** | 3 350 (73 %) | 343 (38 %) | 354 (44 %) | 31 (7 %) | 38 (11 %) |
| Grande | `rl4` | 2 629 (0) | 0,26 % | 2 450 (15 %) | 180 (9 %) | 15 (1 %) | 1 (0 %) | 5 (1 %) |
| Grande | `rl8e` | 77 214 (71 460) | 30,9 % | 95 % | 88 % | 100 % | 88 % | 89 % |

- Los **bancales** son casi todo el refinado (3 350 de 4 343 con 20 ha). Los muros y las acequias refinan en torno al 40 % de las celdas que tocan (las que no tocan una cara). Los edificios y las filas apenas refinan: el agua los rodea o caen sobre una cara.
- `rl8e` y `rl4e` refinan un cuarto o un tercio del mapa por el relieve natural: descartadas como detector.

**Coste contado y velocidad ESTIMADA en GPU** (mediana por paso de 60 s; trabajo equivalente de G según la métrica 12; 10x ⇔ ≤ 20 M):

| Colonia | Escenario | `sg8` | `rl8` (dos niveles) | `rl8g` (sin subciclado) |
|---|---|---|---|---|
| Pequeña | Pico | 4,56 M · 29–44x | 5,13 M · 26–39x | 17,8 M · 7,5–11x |
| Pequeña | Tormenta 100 % de golpe | 53,6 M · 2,5–3,7x | 60,9 M · 2,2–3,3x | 221 M · 0,6–0,9x |
| **Grande** | **Pico** | 4,83 M · 28–41x | **8,12 M · 16–25x** | 21,3 M · 6,3–9,4x |
| **Grande** | **Tormenta 100 % de golpe** | 54,5 M · 2,4–3,7x | **72,5 M · 1,8–2,8x** | 224 M · 0,6–0,9x |

Desglose de `rl8` en la colonia grande: en el pico, 1,34 M celdas gruesas·subpaso + 2,82 M finas + 1,12 M franjas, con r = 4 (39 subpasos gruesos y 153 finos). En la tormenta, 14,9 M + 16,1 M + 5,5 M, con r = 4–5.
- El refinado de la colonia grande cuesta **+68 % en el pico y +33 % en la tormenta de golpe** sobre `sg8`. Con un 1,7 % del mapa refinado, las celdas finas ya pesan tanto como todas las gruesas: cada celda gruesa refinada son 16 finas que hacen r ≈ 4 veces más subpasos (unas 64 veces el trabajo de una gruesa).
- **El subciclado de dos niveles es imprescindible**: sin él (`rl8g`) todo el mapa toma el CFL de 2 m y el trabajo se multiplica por 2,6–3,1.
- **Tormenta del 100 % repartida en 3 h**, colonia grande (`colonia-reparto`, 240 pasos): `sg8` 53,6 M · 2,5–3,7x (lo mismo que en el sexto spike sin colonia); `rl8` **71,2 M · 1,9–2,8x** (+33 %; 13,9 M gruesas + 17,9 M finas + 7,1 M franjas; r = 4–5). Como en el sexto spike, repartir la lluvia no baja el coste: la primera lluvia activa todo el mapa y los subpasos los fijan las pozas.
- Ni la tormenta de golpe ni la repartida llegan a 10x con ningún método: ya pasaba con `sg8`, y el refinado lo empeora un tercio. En el pico, `rl8` sí cabe (16–25x estimado).
- **4 m con refinado** (`colonia-rl4`, colonia grande): `sg4` 14,8 M en el pico (9–13x) y 293 M en la tormenta de golpe (0,5–0,7x); `rl4` 15,5 M y 296 M (+5 % y +1 %). Refinar a 4 m es casi gratis, pero la base de 4 m cuesta el doble que `rl8` en el pico y unas cuatro veces en la tormenta.

### 6. Meandro cerrado: por qué la 2 m se aparta de la 0,5 m (métrica 14)
`fid --amp 200 --lambda 400 --jitter 6 --seed 42` frente a la 0,5 m en caché → `resultados/2026-11-28-meandro-a.txt`, `-meandro-c4.txt`, `-meandro-w.txt`, `-meandro-1m.txt`.

| Candidata | Qué separa | IoU meseta | IoU tras la bajada | Pico x = 248 / 496 / 752 | t50 en x = 752 (0,5 m: 227 min) | Mojadas en la meseta (0,5 m: 20 576) |
|---|---|---|---|---|---|---|
| `int` (2 m entera) | — | 0,699 | 0,816 | +3,4 / +10,9 / **+35,8 %** | 176 | 26 363 |
| `ref@2` (2 m en float) | ¿el entero? | 0,700 | 0,823 | +3,4 / +10,8 / +33,7 % | 176 | 26 376 |
| `sgx4@0.5` (celdas de 2 m con tablas y franjas del relieve de 0,5 m) | ¿la geometría del cauce dentro de la celda? | 0,683 | 0,770 | +3,2 / +10,5 / +36,6 % | 162 | 25 332 |
| `int+c4` (cauce de 2 m forzado 4-conexo) | ¿el cauce se toca solo por esquinas? | — | — | — | — | 0 celdas añadidas: ya era 4-conexo |
| `int+w` (cauce de 2 m ensanchado en diagonal por \|cos θ\| + \|sin θ\|) | ¿falta conducción en los tramos diagonales? | 0,689 | 0,778 | +3,2 / +10,4 / +36,2 % | 167 | 25 340 |
| `sg8` (referencia del sexto spike) | — | 0,671 | 0,811 | +3,5 / +11,2 / +37,3 % | 171 | 27 393 |
| `int@1` (entera a 1 m) | ¿convergencia con la resolución? | 0,712 | 0,841 | +0,4 / +4,3 / **+18,0 %** | 176 | 24 079 |
| `ref@1` (float a 1 m) | ídem | 0,689 | 0,886 | +3,2 / +10,6 / +24,6 % | 168 | 26 081 |

- **No es el entero**: la 2D de referencia en float a 2 m da lo mismo que la entera.
- **No es la geometría del cauce dentro de la celda**: dar a las celdas de 2 m las tablas y las franjas del relieve de 0,5 m no lo mejora nada.
- **No es la conexión ni la anchura del cauce en diagonal**: el cauce de 2 m ya es 4-conexo, y ensancharlo para que conduzca lo mismo en diagonal no cambia el resultado.
- El patrón es siempre el mismo: la 2 m adelanta la crecida (t50 50 min antes en x = 752), atenúa mucho menos el pico aguas abajo (+36 %) y moja más al subir, pero menos al final. La 0,5 m almacena la crecida en la llanura y la suelta despacio.
- **Es convergencia con la resolución, y lenta**: a 1 m el error del pico aguas abajo se reduce a la mitad (+18 % la entera, +25 % la float), pero la extensión en la meseta apenas mejora (IoU 0,69–0,71) y la crecida sigue llegando 50 min antes. Ni la 1 m ni, probablemente, la 0,5 m están convergidas en un meandro tan cerrado. La 0,25 m, que lo confirmaría, no se ha medido por coste.
- Lectura probable (no demostrada): en un meandro con λ = 400 m y amplitud de 200 m, la crecida sale del cauce y baja por la llanura cortando los cuellos de los meandros, con una pendiente unas tres veces la del cauce. Esa lámina somera cruza una y otra vez la zanja del cauce (3 m × 0,5 m), y lo que tarda en llenarla y cruzarla depende de cuántas celdas la resuelven. Es dinámica de la lámina a resolución fina, no representación del relieve (por eso `sgx4@0.5` no ayuda).
- **Ninguna corrección barata** de las cuatro probadas lo arregla. Lo único que acerca el resultado es más resolución en todo el flujo de la llanura (la 1 m entera cuesta unas 8 veces la 2 m), y no basta para cumplir el criterio.

### 7. Coste de rehacer el refinado al editar (métrica 13)
`editar-rl` (1 km, pico, ediciones entre pasos; 4, 4 y 1 hilos) → `resultados/2026-11-28-editar-rl.txt`.

| Edición | Método | Celdas gruesas que se vuelven a detectar | Operaciones de detección | Pasan a refinadas / a gruesas | Unidades repartidas | Caras puestas a cero |
|---|---|---|---|---|---|---|
| 1 celda (+3 m) | `rl8` | 1 | 256 | 0 / 0 | 0 | 0 |
| Fila de 100 celdas (+3 m) | `rl8` | 25 | 8 064 | 25 / 0 | 345 252 | 1 400 |
| Terraformación 200 × 200 m (10 000 celdas, −1 m) | `rl8` | 676 | 228 736 | 3 / 0 | 137 802 | 168 |
| Se quita la fila | `rl8` | 25 | 7 680 | 0 / 25 | 158 772 | 1 400 |
| Terraformación 200 × 200 m | `rl8e` | 676 | 228 736 | 92 / 1 | 9 | 5 208 |
| Terraformación 200 × 200 m | `rl4` | 2 601 | 102 624 | 0 / 0 | 0 | 0 |

- **Exacto**: el volumen almacenado no cambia en ninguna edición (0 unidades), al refinar ni al desrefinar.
- **Hash idéntico** en 4, 4 y 1 hilos con las cuatro ediciones, en `rl8`, `rl8e` y `rl4`; balance 0.
- La detección es local: solo se vuelven a detectar las celdas gruesas tocadas (su barrera solo depende de sus propias cotas). El prototipo, además, recorre todo el mapa para rehacer las listas de celdas refinadas y de interfaz cuando alguna cambia (15 625 celdas en 1 km; 250 000 en 4 km). Ese recorrido se puede hacer incremental, porque solo cambian los vecinos de las celdas que pasan de estado.
- **ESTIMACIÓN** (no medida): la peor edición (terraformación de 10 000 celdas) suma unas 230 000 operaciones simples de detección, más la reconstrucción de tablas que ya hacía `sg8`; muy por debajo de 1 ms en una CPU. La hipótesis se mantiene, pero sin reloj.
- El trozo del 1 km con la fila ya refinada vuelve a ser grueso al quitar la fila: no queda rastro (refinadas 28 → 3; las 3 que quedan son de la terraformación, que deja una cubeta en el borde).

## Hallazgos
1. **El refinado local automático resuelve las obras finas que la subrejilla no veía.** Con `rl8` (umbral de barrera de 0,10 m) cumplen el criterio el muro recto en las cuatro posiciones y el diagonal (fuga 0 frente al 66,6 % de `sg8s`), los bancales con pretil (69–70 % retenido frente al 71–72 % de la 2 m, IoU 0,97), la fila de casas interior (remanso −16 %, frente a +56 % de `sg8s`) y las casas sueltas. Lo detecta solo el relieve de 2 m, sin zonas del jugador.
2. **Falla en los bancales sin pretil**, que no forman cubeta. En la 2 m retienen poco (3 %), así que el volumen cumple, pero la IoU no. Detectar escalones (`e`) los mejora, pero refina un cuarto del mapa por el relieve natural.
3. **Marco, balance y determinismo, sin fallos**: sin refinar, mismo hash que `sg8`/`sg4`; todo refinado, igual que la 2 m (IoU 1,000); balance 0 en todo; hash idéntico en 1, 2 y 4 hilos, también con ediciones que refinan y desrefinan.
4. **Coste**: con una colonia grande se refina el 1,7 % del mapa (sobre todo bancales), y eso cuesta **+68 % en el pico** (8,1 M · 16–25x ESTIMADO) y **+33 % en las tormentas** (71–73 M · 1,8–2,8x). El subciclado de dos niveles es imprescindible: sin él, el coste se multiplica por 3. El coste crece con las hectáreas de bancales, no con los edificios.
5. **Editar es barato y local**: solo se vuelven a detectar las celdas gruesas tocadas (230 000 operaciones en la terraformación de 10 000 celdas; ESTIMACIÓN muy por debajo de 1 ms), y el reparto de volumen es exacto.
6. **A 4 m el refinado casi no hace falta** (las obras rectas siempre tocan una cara) y casi no cuesta (+5 %), pero la base de 4 m cuesta el doble que `rl8` en el pico y cuatro veces en la tormenta.
7. **Meandro cerrado**: no es el entero, ni la geometría dentro de la celda, ni la conexión o la anchura del cauce en diagonal. Es convergencia lenta con la resolución de toda la lámina de la llanura (a 1 m el error del pico baja a la mitad y la extensión casi no mejora). Ninguna corrección barata.
8. **No medido**: la k del calado de recorrido (punto 4 del encargo); el reloj; la GPU; la 0,25 m del meandro.

## Conclusión
Sin decidir. Opciones medidas para el ADR del método del agua y el de obstáculos:

| Opción | Gana | Renuncia / riesgo | Coste ESTIMADO (colonia grande; pico · tormenta) | Complejidad |
|---|---|---|---|---|
| **A. `sg8` sin más** (sexto spike) | La más barata (4,8 M · 54 M) | Muros interiores y diagonales que fugan (66 %), bancales con pretil que no retienen, filas interiores sin remanso | 28–41x · 2,4–3,7x | Baja |
| **B. `sg8s`** (mitigación 1) | Muros rectos y filas casi siempre | Diagonales (66 %), bancales con pretil (IoU 0,22), fila interior (+56 %) | ≈ A | Baja |
| **C. `rl8`: 8 m con refinado local automático a 2 m** | Todas las obras de riesgo medidas salvo los bancales sin pretil; sin zonas; detección local; ediciones exactas | +68 % en el pico y +33 % en la tormenta con 20 ha de bancales; dos niveles de tiempo e interfaz (más código, más casos); el coste depende de lo que construya el jugador | **16–25x** · 1,8–2,8x | Media-alta |
| C′. `rl8` sin subciclado (`rl8g`) | Código más simple (un solo paso) | Todo el mapa al CFL de 2 m | 6–9x · 0,6–0,9x | Media |
| D. `rl4`: 4 m con refinado | La más fiel en casas y bancales con pretil; refinado casi gratis | Base de 4 m: el doble de cara que C en el pico y cuatro veces en la tormenta; fila interior en el límite (−20 %) | 9–13x · 0,5–0,7x | Media |
| E. C + detectar escalones (`rl8e`) | Bancales sin pretil algo mejor | Refina el 29–31 % del mapa por el relieve natural: descartada como detector | — | — |

- Ninguna opción llega a 10x en la tormenta del 100 % en todo el mapa de 4 km: esa renuncia ya venía del sexto spike y no la cambia el refinado.
- Si el ADR elige C, queda por diseñar: listas incrementales de celdas refinadas e interfaz, el reparto de trabajo de la GPU en dos niveles y un tope o un aviso de coste si un jugador cubre la ladera de bancales (el coste escala con sus hectáreas).
- **Meandro**: ninguna opción barata lo corrige. Las alternativas son aceptarlo como renuncia (en un meandro tan cerrado la 2 m adelanta la crecida y atenúa menos), o medir la 0,25 m para saber cuánto falta para la convergencia antes de decidir.

## Preguntas abiertas
- ¿Se mide la 0,25 m del meandro cerrado, para saber si la 0,5 m es una referencia válida en ese caso?
- ¿Cuánto bancal (en hectáreas) es razonable esperar en una partida grande? El coste de C escala con eso.
- La k del calado de recorrido (punto 4 del encargo) queda para otra sesión.
- Con reloj (otra sesión): confirmar que el trabajo equivalente de la interfaz y de las celdas finas cuesta en GPU lo que supone la métrica 12 (banda ×1–1,5).
