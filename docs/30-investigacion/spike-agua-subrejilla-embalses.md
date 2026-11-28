---
titulo: Spike — agua en subrejilla (8 y 4 m sobre el relieve de 2 m) y embalses de nivel horizontal automáticos
sistema: transversal
estado: borrador
fecha: 2026-11-27
relacionados: [docs/30-investigacion/estado-del-arte-agua.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/30-investigacion/spike-agua-gpu-multirresolucion.md, docs/30-investigacion/spike-agua-metodo-unico.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/construccion/edificios/especificacion.md]
origen: sexto spike del agua (candidatas A, B y C del estado del arte), sesión en paralelo spike-agua-6
resultado: PARCIAL
---

# Spike: ¿subrejilla, embalses automáticos o las dos cosas?

## Pregunta
El usuario quiere estudiar todas las posibilidades antes de decidir la simulación del agua, con el objetivo de que sea lo más realista posible y sabiendo a qué se renuncia en cada opción. Este spike mide, en CPU y **sin reloj** (otra sesión, spike-agua-5, mide tiempos en esta máquina a la vez), tres candidatas del estado del arte:
- **A. Subrejilla:** agua calculada en celdas de 8 m (y de 4 m) con tablas de volumen y de conducción sacadas del relieve de 2 m (Casulli, Volp, 3Di); la extensión mojada se publica a 2 m.
- **B. Embalses de nivel horizontal detectados automáticamente:** las charcas y los lagos quietos pasan a ser un nodo interno con un solo nivel; el estado publicado sigue siendo por celda.
- **C. A + B**, si las dos prometen.

Para cada una: fidelidad, balance, determinismo, coste algorítmico y su estimación de velocidad en GPU, qué gana, a qué renuncia, riesgos y complejidad.

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-agua-001 | Método del agua | hidrología, «Pendiente de arquitectura» |
| TR-agua-004 | Activación dispersa coherente con lo que leen otros sistemas | ídem |
| TR-agua-007 | Determinismo del agua: orden estable, cantidades discretas | ídem |
| TR-agua-009 | Presupuesto de coste por tick | ídem |
| TR-determinismo-001 | Mundo determinista por semilla | premisas |
| — | Edificios como obstáculos que cambian durante la partida (requisito nuevo del estado del arte; regla 10 de edificios, regla 15 de hidrología) | estado del arte, §«Edificios» |

## Decisiones que alimenta
ADR del método del agua (resolución de cálculo frente a resolución publicada; nodos internos); ADR de determinismo y unidades; ADR de tormenta; la decisión pendiente 1 y 2 del estado del arte (¿celda de cálculo de 8 o 4 m con relieve a 2 m?, ¿nodos internos compatibles con «el agua no es una entidad»?).

## Restricciones
- Premisas de `CLAUDE.md` y decisiones vigentes que no se reabren: agua en todo el mapa, sin zonas declaradas por el jugador, mismo resultado a cualquier velocidad, determinismo, enteros de 0,1 L con balance exacto.
- **Sin medidas de reloj como resultado.** Se mide el coste algorítmico (subpasos, celdas·subpaso, franjas·subpaso, operaciones de los nodos) y se estima la velocidad con el rendimiento medido de G. Como mucho 4 hilos, fijados en 4 núcleos de eficiencia (máscara 0xF00000), para no perturbar a spike-agua-5.
- Máquina: la del cuarto spike (i7-13700HX, RTX 4070 Laptop, Windows 11 10.0.26300), consola .NET 8.0.34 `Release`.
- Base de spikes **v1.1** (`prototypes/spike-agua-subrejilla-embalses/BASE-VERSION.txt`), partes `banco,valle`.
- Sesión sin usuario delante: las métricas y criterios son los del encargo y los del estado del arte; las aclaraciones de medida van marcadas como tales.
- Retomada el 2026-11-28 tras la parada de la principal: el reloj lo mide ahora spike-agua-7; B ya estaba descartada por el P0 del quinto spike (`spike-agua-optimizacion-tormenta.md`) y no se desarrolla más; prioridad al riesgo nuevo de `agua-realismo-y-renuncias.md` §2.1.

## Opciones
### A. Subrejilla (`sg8`, `sg4`)
- **Estado** por celda gruesa de F×F celdas de 2 m (F = 4: 8 m; F = 2: 4 m): volumen entero V (0,1 L) y nivel η.
- **Tabla de volumen:** las F² cotas de 2 m de la celda gruesa, ordenadas, con sus sumas acumuladas. Nivel ↔ volumen es exacto (lineal a trozos), sin discretizar en cotas.
- **Caras:** cada cara gruesa tiene F franjas de 2 m (una por fila o columna fina que la cruza). Cota de la franja = la mayor de las dos celdas finas a los dos lados de la cara. Cada franja lleva su propio caudal inercial local (de Almeida y Bates) con la pendiente gruesa (η_R − η_L)/Δx. Es la «tabla de conducción por cota» en su forma exacta: la conducción de la cara sale del perfil de 2 m.
- **Transporte entero** como G: la suma de las franjas mueve unidades enteras con arrastre; el donante cede como mucho 1/4 por cara y subpaso.
- **CFL** con la lámina más profunda bajo η de cualquier celda gruesa (η − cota mínima de sus celdas finas), a Δx = 8 o 4 m.
- **Extensión publicada a 2 m:** celda fina mojada si η > su cota (η plana dentro de la celda gruesa).
- **Edificios y terraformación:** cambian cotas finas; se rehacen la tabla de las celdas gruesas tocadas y las franjas de sus caras. El volumen se queda en su celda gruesa y su nivel sube.
- **Comprobación del marco:** con F = 1 (`sg2`) el código es el mismo algoritmo que `int` (la gemela de G) y debe dar su mismo hash.

### B. Embalses de nivel horizontal automáticos (`lag2`, sobre 2 m)
- Al empezar cada paso del mundo, en las celdas activas y en orden fijo: una celda es candidata si tiene agua, su punto más profundo tiene ≥ 0,1 m, su cara más rápida va a < 0,05 m/s y no está enfriándose. Componentes conexos por caras cuyo desnivel es < 5 mm; un nodo se forma si mide ≥ 64 m², su desnivel total es < 2 cm y la pérdida de carga del caudal que lo atraviesa (Manning sobre un cuadrado de su área y su calado medio) es < 5 mm.
- Dentro del paso: las caras internas no se calculan; el nodo tiene un solo nivel (tabla con todas las cotas finas de sus celdas, ordenadas); su volumen cambia solo por las caras del borde; sus celdas salen de la cuenta del CFL (cuentan las caras del borde).
- Al acabar el paso: el volumen del nodo se reparte a sus celdas por nivel, con enteros exactos (el resto, a las celdas más bajas por cota e índice). Entre pasos el estado es por celda, sin identidad del nodo.
- Rotura: si la pérdida de carga del caudal que lo atravesó en el paso supera 1 cm, sus celdas no pueden volver a un nodo durante 10 pasos (histéresis). Un edificio o un relleno dentro de un nodo no necesita invalidación: los nodos se detectan de nuevo en cada paso.
- Umbrales técnicos del spike en `sim/agua.params.json` (`lagos`), fijados antes de medir.

### C. A + B (`lag8`, `lag4`)
La misma detección sobre las celdas gruesas de la subrejilla.

### Opción más simple que podría bastar
La 8 m agregada por la media (`int8`, tercer spike): no cumple el hidrograma (IoU 0,847). Se mide otra vez como línea de base.

## Métricas y criterios (fijados antes de medir)
| Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen |
|---|---|---|---|---|---|
| Fidelidad del hidrograma | IoU de la extensión > 5 cm en la meseta del pico; error del pico en las caras de 248/496/752 m | `fid` frente a la 2D de 0,5 m (caché del cuarto spike) | 1 km | IoU ≥ 0,9 y pico ≤ 5 % | usuario (S2) |
| Fidelidad en régimen (estiaje y primavera) | IoU > 5 cm y > 1 cm; volumen almacenado; caudal medio en las caras la última hora | `fid-flujo`: caudal constante 3 h desde el estado en cauce, frente a la 2D de 0,5 m | 1 km | IoU > 5 cm ≥ 0,9 (por analogía con el hidrograma); volumen: dato | encargo (estiaje, primavera) |
| Meandro en diagonal | Igual que el hidrograma | `fid` con un meandro más cerrado (amplitud 200 m, onda 400 m: tramos en diagonal y casi perpendiculares a la rejilla gruesa), semillas 42 y 7, desplazamiento aleatorio de ±3 m del eje (corta las celdas gruesas en posiciones distintas), cada uno con su 0,5 m | 1 km | IoU ≥ 0,9 y pico ≤ 5 % | encargo (caso de riesgo) |
| Fidelidad de la tormenta | Error del pico en 248/496/752/992 m; IoU > 5 cm a 1 h (en un paso) o al acabar la lluvia (repartida) | `tormenta-fid` frente a la 2D de 2 m (`int`), 100 % de escorrentía, 20 mm en un paso y repartidos en 3 h | 1 km | IoU ≥ 0,9 y pico ≤ 5 % | usuario (S2, S9) |
| Tormenta frente a 0,5 m (informativa) | Ídem | `tormenta-fid --ref ref` (si da tiempo) | 1 km | Dato (la 2 m tampoco cumple frente a 0,5 m: pico +26 %) | aclaración de medida |
| Obstáculos | IoU en la meseta y error del pico frente a la 2 m con los mismos edificios | `obst`: 60 edificios de 10 × 10 m (+3 m) a < 120 m del cauce, hidrograma de `fid` | 1 km | IoU ≥ 0,9 y pico ≤ 5 % | encargo (edificio obstáculo) |
| Muro fino (regla 10 de edificios, regla 15 de hidrología) | Fuga: agua que acaba aguas abajo del muro más la que sale del dominio, frente a la 2 m con el mismo muro | `muro`: muro de 1 celda de 2 m de grueso y coronación horizontal 3 m sobre el lecho, a través de todo el valle; recto en cada una de las F posiciones dentro de la celda gruesa, y en diagonal a 45°; subida y meseta del hidrograma | 1 km | La fuga no supera la de la 2 m en más de un 5 % del agua entrada (aclaración de medida: el «interior seco» de la regla 10 exige que el muro retenga) | regla 10 de edificios |
| Balance | unidades | entradas − salidas − almacenado | todas | 0 exacto | usuario |
| Determinismo | hash FNV-1a de V, caudales (y enfriamiento en B/C) | `det` (1 km, 60 pasos, pico + estiaje + tormenta del 25 %) con 4, 4, 2 y 1 hilos; `editar` con ediciones a mitad, 4, 4 y 1 hilos | 1 km | Idéntico | usuario |
| Coste algorítmico | subpasos; celdas·subpaso (trozos × 16²); celdas abiertas·subpaso (sin el interior de los nodos); franjas·subpaso | `coste` (estiaje, primavera, pico: 4 h de calentamiento + 20 pasos) y `tormenta` (100/25/5 %, 120 pasos; repartida en 3 h, 240 pasos) | 4 km | Dato | encargo |
| Velocidad estimada en GPU | ms por paso y x | **ESTIMACIÓN:** trabajo equivalente de G = celdas abiertas·subpaso × k, con k = 1 a 2 m y k = (2F + 3)/3 en la subrejilla (2F franjas + volumen + búsqueda en la tabla, frente a 2 caras + volumen de una celda de 2 m): 3,67 a 8 m y 2,33 a 4 m; tiempo = trabajo ÷ 5·10⁹ celdas·subpaso/s (G medida en la tormenta), con una banda × 1–1,5 por los accesos a las tablas; velocidad = 40 ms ÷ tiempo | 4 km | 10x ⇔ ≤ 4 ms ⇔ ≤ 20 M equivalentes por paso (mediana); 1x ⇔ ≤ 200 M | usuario (S1, S7) |
| Coste de editar | celdas gruesas cuya tabla se rehace, cotas reordenadas, franjas rehechas | `editar`: 1 y 100 edificios de 10 m en un paso; terraformación de 50 × 50 y 200 × 200 m | 1 km (el coste no depende del mapa) | Dato; hipótesis < 1 ms (ESTIMACIÓN) | estado del arte (A, hipótesis 4) |
| Memoria de las tablas | bytes | Tamaño de las tablas a 4 km | 4 km | Dato | estado del arte |
| B: subpasos ahorrados | subpasos y trabajo con y sin nodos | `tormenta` y `coste` con `lag2`/`lag8` frente a `sg2`/`sg8`, y la h_max del paso con todas las celdas (P0) | 4 km | Hipótesis del estado del arte: pico ≤ 140 y tormenta ≤ 120 subpasos a 2 m | estado del arte (B, hipótesis 1) |
| B: fidelidad frente a su base | IoU, error del pico | `fid`, `tormenta-fid` de `lag2` frente a `int` y de `lag8` frente a `sg8` | 1 km | Hipótesis: IoU ≥ 0,99 y pico ≤ 1 %; criterio del usuario: el de su fila | estado del arte (B, hipótesis 2) |
| B: transiciones | nodos, celdas en nodos, celdas que entran o salen de un nodo por paso, roturas | contadores por paso | 1 y 4 km | Dato (oscilación) | estado del arte (B, riesgo) |

**Añadidas el 2026-11-28, antes de medirlas** (encargo de la principal tras el quinto spike y `agua-realismo-y-renuncias.md` §2.1: obras más finas que la celda gruesa). Todas frente a la 2 m (`sg2`) con las mismas obras, en el valle de 1 km de `fid`; datos en `sim/agua.params.json` (`subrejilla`, `_nota_riesgo`):

| Métrica | Unidad | Cómo se mide | Criterio | Origen |
|---|---|---|---|---|
| Muro dentro de la celda gruesa | fuga | `riesgo --casos muro`: el muro de arriba en las 4 columnas finas de la celda gruesa y en diagonal | \|fuga − fuga de la 2 m\| ≤ 5 % del agua entrada | regla 10 de edificios; riesgo 2.1 |
| Escalón de bancal | volumen que se queda en los bancales a 1 h y a 3 h; IoU > 1 cm en los bancales | `riesgo --casos bancal,bancal-pretil`: ladera en bancales de 6 m de ancho y 0,75 m de escalón que siguen las curvas de nivel (los escalones caen en todas las posiciones de la celda gruesa y en diagonal), sin pretil y con pretil de 0,3 m; 20 mm de lluvia sobre ellos en un paso | \|retenido − retenido en la 2 m\| ≤ 5 % de la lluvia, IoU ≥ 0,9 | terraformación (terrazas); riesgo 2.1 |
| Edificio de cota elevada dentro de la celda gruesa | IoU en la meseta, error del pico | `riesgo --casos casas`: 150 casas de 4 × 4 m (+3 m) a < 50 m del cauce | IoU ≥ 0,9, pico ≤ 5 % | regla 10 de edificios; riesgo 2.1 |
| Fila de edificios (caso 8b de edificios) | IoU, pico, remanso: volumen aguas arriba al acabar la meseta frente al mismo sin la fila | `riesgo --casos fila`: fila de casas de 4 m de grueso a través del lecho seco, con un hueco de 12 m en el cauce, en las 4 posiciones de la celda gruesa | IoU ≥ 0,9, pico ≤ 5 %; remanso: dato | edificios 8b; riesgo 2.1 |
| Mitigación 1 del riesgo | las mismas | variantes `sg8s`, `sg4s`, `sg8vs`: cada celda de obstáculo (muro, pretil, casa) sube también, como coronación, la franja de su fila (columna) en la cara gruesa más cercana; el obstáculo se desplaza hasta F/2 celdas finas | las mismas | `agua-realismo-y-renuncias.md` §2.1, opción 1 |
| CFL de pocas celdas a 8 m | subpasos si se dejaran fuera del CFL global el 0,01 / 0,1 / 1 % de celdas gruesas más profundas | `tormenta --diag` y `coste --diag` | **ESTIMACIÓN**; dato | quinto spike, hallazgo 2 |

Aclaraciones de medida (no cambian umbrales): (1) la tormenta se compara con la 2D de 2 m, como en S2; (2) el criterio de la lluvia repartida toma la extensión al acabar la lluvia (3 h) y el pico en las 4 h; (3) la estimación de GPU no incluye el render (en el cuarto spike, 1,4–1,8 ms) ni el retardo R = 3; (4) un trozo cuyo interior es todo de un nodo se sigue lanzando si es halo, pero sus celdas interiores salen pronto: se cuentan aparte («abiertas»).

## Plan
- Se construye: copia de la base v1.1 (`banco`, `valle`); piezas del cuarto spike copiadas sin tocar su carpeta (`IntWater`, `RefWater`, `Grid`, `IWater`, `AguaParams`, `Escenarios`, `Program`, la referencia de 0,5 m en caché); `sim/SubWater.cs` (A, B y C en un solo modelo: F = 1, 2, 4, con o sin nodos); escenarios nuevos (régimen constante, tormenta repartida, meandro, ediciones, obstáculos) y coste por recuento.
- Se corta: GPU (estimada), render, reloj, 8 km, infiltración, compuertas.
- Orden: comprobación del marco (`sg2` = `int`) → A (fidelidad, coste, ediciones) → B (P0, subpasos, fidelidad) → C.
- Código: `prototypes/spike-agua-subrejilla-embalses/` · Salidas: `prototypes/spike-agua-subrejilla-embalses/resultados/`

## Piezas copiadas del catálogo y sus defectos conocidos
| Pieza | Origen | Uso aquí | Defectos que se heredan |
|---|---|---|---|
| Base v1.1 (banco, valle) | `prototypes/base` | Arnés y terreno | Valle sintético de un cauce sin afluentes; ruido solo fuera del cauce |
| Gemela entera (`IntWater`) | cuarto spike | Referencia de 2 m de la tormenta y de las ediciones (`sg2`) | Subpasos globales; retiene la mitad del agua de la 0,5 m en relieve fino |
| Agua 2D de referencia (`RefWater`) | cuarto spike (de S2) | 2D de 0,5 m | float32 (cierre ~1e-9) |
| Rejilla con agregación (`Grid`) | tercer spike | `int8` | Agregación por la media |
| Escenarios de fidelidad y tormenta | cuarto spike | Hidrograma, tormenta | La escorrentía es una fracción, no infiltración |
| Referencia de 0,5 m en caché | cuarto spike | Hidrograma frente a 0,5 m | La de su `fid` |

## Registro de ejecución
Todo con `sim/bin/Release` (o una copia de la misma compilación en `bin/R2`, `bin/R3` para no pisar el ejecutable en marcha), 4 hilos fijados en 0xF00000, sin reloj. Cada salida empieza con la cabecera de la máquina y los parámetros.

| Fecha | Commit | Orden | Salida |
|---|---|---|---|
| 2026-11-27 | 20905bd | `det --methods int,sg2` · `det --methods sg8,sg4,lag2,lag8` | `S0-marco-det.txt`, `S0-humo-det.txt` |
| 2026-11-27 | 20905bd | `fid --methods int,int8,sg8,sg4,lag2,lag8,lag4` | `A-fid-hidrograma.txt` |
| 2026-11-27 | 20905bd | `tormenta-fid --methods int8,sg8,sg4,lag2,lag8,lag4` | `A-tormenta-fid-1paso.txt` |
| 2026-11-27 | 6ef3154 (variante `v`) | `tormenta-fid --methods sg8v,sg4v` · `fid --methods sg8v,sg4v,lag8v` | `A-tormenta-fid-1paso-v.txt`, `A-fid-hidrograma-v.txt` |
| 2026-11-27 | 6ef3154 | `coste --methods sg8,sg8v,sg4,sg4v,lag4v` · `tormenta --methods sg8,sg8v,sg4v,lag8v,lag4v --diag` | `A-coste-4km.txt`, `A-tormenta-coste-4km.txt` |
| 2026-11-28 | 6ef3154 | `fid … --amp 200 --lambda 400 --jitter 6 --seed 42` | `A-meandro-42.txt` |
| 2026-11-28 | d359053 | `riesgo --casos muro,bancal,bancal-pretil` | `A-riesgo-muro-bancal.txt` |
| 2026-11-28 | d359053 | `riesgo --casos muro,bancal-pretil --methods sg8w,sg4w` · `riesgo --casos casas,fila --methods sg8,sg8s,sg8w,sg4` | `A-riesgo-estanca.txt`, `A-riesgo-casas-fila.txt` |
| 2026-11-28 | d359053 | `editar` · `tormenta-fid --reparto-h 3` · `tormenta --fracs 1 --diag` · `tormenta --reparto-h 3` · `coste --flows pico --diag` | `A-editar.txt`, `A-tormenta-fid-3h.txt`, `A-tormenta-pocas-celdas-4km.txt`, `A-tormenta-3h-coste-4km.txt`, `A-coste-pocas-celdas-4km.txt` |

Variantes añadidas durante el spike, con su motivo (no estaban en el plan fijado antes de medir):
- **`v` (calado de recorrido), tras la primera tormenta:** `sg8` y `sg4` daban picos +130 % y +54 %. La franja tomaba como calado η − cota de la franja; en una ladera, la lluvia de la celda gruesa se junta en sus celdas finas más bajas (η es plano) y la franja de la cara de abajo conducía con un calado hasta F veces el de la lámina real. `v` toma como calado de la franja la media de las láminas de las F celdas finas que cruza el flujo entre los dos centros gruesos (en el espíritu de la «profundidad de fricción» de Volp et al. 2013). Su k de la estimación, (2F + 2F² + 3)/3 = 14,3 a 8 m y 7 a 4 m, se fijó después de esa primera medida (cuenta cada lectura fina como un tercio de una celda de 2 m: pesimista, ver hallazgos).
- **`s` (mitigación 1) y `w` (mitigación 1b) del riesgo 2.1**: `s` se fijó antes de medir el muro; `w`, tras ver que el muro en diagonal fuga con `s`.

## Resultados
### Comprobación del marco
`sg2` (F = 1) da el mismo hash que `int` (la gemela de G) en 60 pasos con 4, 4, 2 y 1 hilos: `0x11A789106125FB5C`. `sg8`, `sg4`, `lag2` y `lag8`: mismo hash con 4, 4, 2 y 1 hilos, balance 0 (`S0-*.txt`).

### A — hidrograma (1 km, frente a la 2D de 0,5 m)
| Modelo | IoU meseta | Error máx. del pico | IoU tras la bajada | Volumen final (ref. 6978 m³) | Subpasos (último paso) | Criterio |
|---|---|---|---|---|---|---|
| `int` (2 m) | 0,928 | 0,2 % | 0,429 | 4274 | 118 | CUMPLE |
| `int8` (8 m por la media) | 0,847 | 0,3 % | 0,859 | 6856 | 24 | NO |
| **`sg8`** | **0,940** | 0,2 % | 0,380 | 3937 | 30 | **CUMPLE** |
| **`sg4`** | **0,935** | 0,2 % | 0,405 | 4141 | 59 | **CUMPLE** |
| `sg8v` | 0,898 | 0,3 % | 0,561 | 5177 | 30 | NO (por 0,002) |
| `sg4v` | 0,933 | 0,2 % | 0,408 | 4188 | 59 | CUMPLE |
| `lag2` / `lag8` / `lag4` | = `int` / `sg8` / `sg4` (0 nodos en el último paso) | | | | | CUMPLEN |

- La subrejilla de 8 m **cumple el hidrograma con un 12 % más de IoU que la 8 m por la media** y algo más que la propia 2 m: el cauce de 3 m sí existe en sus franjas.
- Tras la bajada todas las de 2 m o subrejilla secan más que la 0,5 m (IoU 0,38–0,43). Es el defecto heredado de la gemela: el relieve fino de 0,5 m guarda charcos que la 2 m no ve. `int8` «acierta» ahí porque sus celdas planas de 8 m guardan charcos artificiales.

### A — tormenta en un paso (1 km, 20 mm, 100 %, frente a la 2D de 2 m `int`)
| Modelo | Error máx. del pico (4 caras) | IoU visible a 1 h | IoU > 1 cm a 1 h | Volumen al final (ref. 2246 m³) | Criterio |
|---|---|---|---|---|---|
| `int8` | −4,7 % | 0,815 | 0,745 | 4957 | NO |
| `sg8` | **+129,8 %** | 0,888 | 0,752 | 2157 | NO |
| `sg4` | +54,2 % | 0,955 | 0,842 | 1988 | NO |
| **`sg8v`** | −3,1 % | 0,945 | 0,823 | 3219 | **CUMPLE** |
| **`sg4v`** | +2,9 % | 0,986 | 0,898 | 2239 | **CUMPLE** |
| `lag2` | 0,0 % | 0,998 | 1,000 | 2252 | CUMPLE |
| `lag8` / `lag4` | = `sg8` / `sg4` | | | | NO |

- **Sin el calado de recorrido la subrejilla no vale para la tormenta**: la lluvia en ladera llega toda junta (pico +130 % a 8 m). Con él, cumple a 8 y a 4 m.
- `sg8v` deja más agua al final (3219 frente a 2246 m³): retiene la lámina fina en celdas gruesas de ladera. `sg4v` es casi exacta en volumen.
- **Precio:** `sg8v` pierde el hidrograma por 0,002 de IoU (0,898).

### A — tormenta repartida en 3 h (1 km, 20 mm, 100 %, frente a `int` con el mismo hietograma)
Extensión al acabar la lluvia (paso 180); pico en las 4 h (`A-tormenta-fid-3h.txt`). Los picos de la referencia (0,64–1,93 m³/s) son un 46–60 % menores que con la lluvia en un paso (dato que ya dio el quinto spike).

| Modelo | Error máx. del pico | IoU visible al acabar la lluvia | IoU > 1 cm | IoU visible al final (4 h) | Volumen final (ref. 5733 m³) | Criterio |
|---|---|---|---|---|---|---|
| **`sg8`** | +3,1 % | **0,960** | 0,695 | 0,564 | 3785 | **CUMPLE** |
| **`sg4`** | +1,7 % | 0,985 | 0,831 | 0,788 | 4580 | **CUMPLE** |
| `sg8v` | 0,7 % | **0,839** | 0,636 | 0,736 | 6463 | NO |
| **`sg4v`** | 0,3 % | 0,987 | 0,801 | 0,935 | 5466 | **CUMPLE** |

- **Con una lluvia realista, el +130 % de `sg8` desaparece**: era el frente de 20 mm de golpe sobre laderas, no un defecto de la subrejilla con intensidades normales. `sg8` cumple el hidrograma y esta tormenta sin variante.
- **La variante `v` empeora la 8 m con lluvia repartida** (IoU 0,839): con láminas finas el calado de recorrido frena demasiado el agua en las celdas gruesas de ladera y deja más agua extendida (6463 frente a 5733 m³). A 4 m (`sg4v`) es la más fiel de todas.
- Lo que la 8 m no reproduce bien es la **lámina fina (> 1 cm: IoU 0,64–0,70) y el secado** (IoU al final 0,56): el nivel único de la celda gruesa junta la lámina en sus celdas bajas.

### A — coste algorítmico a 4 km y su ESTIMACIÓN de velocidad en GPU
Trabajo equivalente de G = celdas abiertas·subpaso × k; tiempo = trabajo ÷ 5·10⁹ celdas·subpaso/s, con banda × 1–1,5; velocidad = 40 ms ÷ tiempo. **Son estimaciones, no medidas.** Mediana de 20 pasos (régimen) o 120 pasos (tormenta en un paso). Balance 0 en todas.

| Modelo | k | Estiaje | Primavera | Pico | Tormenta 100 % | Tormenta 25 % | Tormenta 5 % |
|---|---|---|---|---|---|---|---|
| G medida (quinto spike, reloj) | 1 | — | — | ~4,1 ms (~10x) | 138 ms (0,29x) | 96 ms (0,42x) | 38 ms (1,05x) |
| `sg8` | 3,67 | 2,8 M · 48–72x | 4,3 M · 31–47x | 4,5 M · 30–44x | 54 M · 2,5–3,7x | 42 M · 3,2–4,8x | 29 M · 4,7–7,0x |
| `sg8v` | 14,3 | 11,8 M · 11–17x | 16,1 M · 8–12x | 17,1 M · 7,8–11,7x | 209 M · 0,6–1,0x | 164 M · 0,8–1,2x | 111 M · 1,2–1,8x |
| `sg4` | 2,33 | 6,7 M · 20–30x | 13,5 M · 10–15x | 14,1 M · 9,5–14x | — | — | — |
| `sg4v` | 7 | 14,3 M · 9–14x | 25,5 M · 5,2–7,8x | 27,9 M · 4,8–7,2x | 544 M · 0,2–0,4x (lluvia en 3 h) | — | — |

Subpasos (mediana): `sg8` 25 / 33 / 34 en régimen y 56 / 44 / 33 en la tormenta; `sg4` 44 / 74 / 74 en régimen; `sg4v` 107 en la tormenta; G 166–170 en el pico y 270 / 210 / 132 en la tormenta. Celdas·subpaso de la tormenta del 100 % con `sg8`: 14,6 M (todo el mapa activo); con G, del orden de 0,7·10⁹ (138 ms × 5·10⁹/s: la misma cuenta al revés).

**Tormenta repartida en 3 h, coste a 4 km** (`A-tormenta-3h-coste-4km.txt`, 240 pasos): `sg8` 56 subpasos, 53,6 M, 2,5–3,7x; `sg8v` 209 M, 0,6–1,0x; `sg4v` 544 M, 0,2–0,4x. **Exactamente el mismo coste que con la lluvia en un paso**: como con G (quinto spike), la primera lluvia activa todo el mapa y los subpasos los fijan las pozas.

Memoria de las tablas a 4 km: `sg8` 57 MB en CPU (cotas ordenadas, sumas en double, franjas), 24 MB en GPU (cotas ordenadas + cotas de franja); `sg4` 68 / 32 MB.

- **La subrejilla de 8 m baja los subpasos ×5 (pico) y ×5 (tormenta) y las celdas ×16.** Sin calado de recorrido, la estimación da ≥ 30x en el pico y ~3x en la tormenta del 100 %.
- **El calado de recorrido se come casi todo lo ganado si se cuenta como en la fórmula** (k = 14,3): la tormenta del 100 % vuelve a 0,6–1,0x (G: 0,29x). Ver hallazgo 3 sobre por qué esa k es pesimista.

### B — embalses de nivel horizontal: descartada
- **Dato del quinto spike (P0, con G a 2 m y 4 km):** la lámina que fija el CFL está siempre en agua que corre (0,5–1,5 m/s): en el pico, un escalón del cauce; en la tormenta, pozas al pie de saltos. Agregar el agua quieta da ×1,00 en todos los pasos medidos. Por el criterio del estado del arte, B se descarta.
- **Lo mismo aquí a 8 m** (`A-tormenta-coste-4km.txt`, P0 con `--diag`): en la tormenta del 100 % la celda gruesa más profunda (2,44 m) sí está quieta desde el paso ~50 (0,02–0,05 m/s), pero la más profunda que se mueve tiene 1,9–2,3 m: quitar el agua quieta daría como mucho ×1,05–1,1 en subpasos. Con el 25 %: 1,47 frente a 0,9–1,3 m.
- **Nodos medidos** (antes del descarte; no se ha seguido desarrollando): en el hidrograma `lag8` y `lag4` no forman ningún nodo y `lag2` ninguno en el último paso; en la tormenta, 2–4 nodos de 31–242 celdas. En el coste de primavera y pico a 4 km, `lag4v` forma 28–44 nodos (2316 celdas) y baja los subpasos de 65–68 a 62–64 (−5 %) y el trabajo un 6 %. En el peor paso, todas las celdas de los nodos eran transiciones (entraban en un nodo nuevo): se forman y deshacen cada paso.
- Lo que B sí hace bien: fidelidad (`lag2` frente a `int`: IoU 0,998, pico 0,0 %), balance 0 y hash igual con 1–4 hilos. No compensa su complejidad (detección, histéresis, reparto entero) por un 5 %.

### A — riesgo de obras más finas que la celda gruesa (frente a la 2 m con las mismas obras)
**Muro** de 1 celda fina, coronación 3 m sobre el lecho, a través del valle; fuga en % de los 27 894 m³ entrados durante la subida y la meseta (`A-riesgo-muro-bancal.txt`; `w` en `A-riesgo-estanca.txt`):

| Posición del muro | 2 m | `sg8` | `sg8s` | `sg4` | `sg4s` | `sg8vs` | `sg8w` | `sg4w` |
|---|---|---|---|---|---|---|---|---|
| columna fina 0 de 4 (sobre la cara gruesa) | 0,0 % | 0,0 % | 0,0 % | 0,0 % | 0,0 % | 0,0 % | 0,0 % | 0,0 % |
| columna 1 (dentro) | 0,0 % | **71,8 %** | 0,0 % | 0,0 % | 0,0 % | 0,0 % | 0,0 % | 0,0 % |
| columna 2 (dentro) | 0,0 % | **71,7 %** | 0,5 % | 0,0 % | 0,0 % | 0,5 % | 0,0 % | 0,0 % |
| columna 3 (sobre la cara) | 0,0 % | 0,0 % | 0,0 % | 0,0 % | 0,0 % | 0,0 % | 0,0 % | 0,0 % |
| diagonal 45° | 0,0 % | **66,8 %** | **66,6 %** | **66,4 %** | **66,4 %** | **64,2 %** | 0,0 % | 0,0 % |

- El riesgo de `agua-realismo-y-renuncias.md` §2.1 **se confirma con datos**: un muro recto dentro de la celda de 8 m deja pasar el 72 % del agua; en diagonal, el 64–67 %, también a 4 m.
- La **mitigación 1** (llevar el obstáculo a la cara más cercana) arregla el muro recto (el 0,5 % de la columna 2 es la columna fina que queda aguas abajo del muro pero dentro de la celda gruesa de arriba: agua que se ve al otro lado, no fuga por la cara), **pero no el diagonal**: cada celda gruesa que el muro cruza en diagonal queda partida y sus dos lados comparten un solo nivel. Con F = 2 la mitigación 1 no cambia nada (toda celda fina toca una cara) y el muro diagonal fuga igual.
- La **mitigación 1b** (celda gruesa con obstáculo, estanca) cierra todos los casos, también el diagonal. Precio: el muro pasa a tener el grosor de una celda gruesa (8 o 4 m) y se desplaza hasta una celda; ver casas y fila, donde ese precio aparece.

**Bancales** (4977 celdas finas, 20 mm = 398 m³ sobre ellos en un paso; retenido sobre los bancales):

| Caso | 2 m | `sg8` | `sg8s` | `sg4` | `sg4s` | `sg8vs` | `sg8w` | `sg4w` |
|---|---|---|---|---|---|---|---|---|
| sin pretil: retenido 1 h / 3 h | 3 % / 2 % | 0 % / 0 % | 0 % / 0 % | 1 % / 1 % | 1 % / 1 % | 1 % / 1 % | — | — |
| sin pretil: IoU > 1 cm a 1 h | — | 0,31 | 0,31 | 0,72 | 0,72 | 0,29 | — | — |
| con pretil: retenido 1 h / 3 h | **72 % / 71 %** | **6 % / 6 %** | 64 % / 64 % | **17 % / 16 %** | 17 % / 16 % | 64 % / 64 % | 80 % / 80 % | 89 % / 89 % |
| con pretil: IoU > 1 cm a 1 h | — | 0,016 | 0,216 | 0,136 | 0,136 | 0,216 | 0,292 | 0,623 |

- Sin pretil, los bancales planos de 6 m desaguan también en la 2 m (se quedan 2–3 %): la diferencia en volumen está dentro del 5 %. La IoU sale de 10–32 celdas mojadas y no es significativa.
- **Con pretil (bancal de cultivo que guarda agua), la subrejilla lo borra:** la 2 m guarda el 72 % de la lluvia; `sg8` el 6 % y `sg4` el 17 %. Con la mitigación 1, `sg8s` guarda el 64 % (8 puntos menos que la 2 m: no cumple el 5 %), pero **la extensión es otra** (IoU 0,22; 597 celdas mojadas frente a 1844): en cada celda gruesa el agua se junta en su bancal más bajo en vez de quedarse en cada bancal.
- Con la mitigación 1b (`sg8w`, `sg4w`) se retiene **más** que en la 2 m (80 y 89 %): con un pretil cada 6 m casi todas las celdas gruesas quedan estancas y la lluvia no se mueve; la extensión sigue siendo otra (IoU 0,29 y 0,62). **Ninguna variante gruesa reproduce bancales con pretil**: el nivel único por celda no puede tener un bancal lleno al lado de uno vacío dentro de 8 (o 4) m.

**Casas** de 4 × 4 m (+3 m), 150 a < 50 m del cauce; hidrograma completo (`A-riesgo-casas-fila.txt`):

| Modelo | IoU meseta frente a la 2 m con casas | Error máx. del pico | Celdas que cambian las casas (2 m: 612) | Criterio |
|---|---|---|---|---|
| `sg8` | 0,983 | 0,1 % | 524 | CUMPLE |
| `sg8s` | 0,988 | 0,0 % | 781 | CUMPLE |
| `sg8w` | 0,797 | 0,4 % | 4991 | NO |
| `sg4` | 0,992 | 0,0 % | 583 | CUMPLE |

- Casas sueltas: la subrejilla las representa bien sin mitigación (su volumen sale de la tabla; el flujo las rodea casi igual). La mitigación 1 no estorba. **La 1b no sirve para edificios**: convierte cada casa de 4 m en un bloque de 8 m (8 veces más celdas cambiadas).

**Fila de casas** de 4 m de grueso a través del lecho seco, con un hueco de 12 m en el cauce (puente); remanso = volumen aguas arriba al acabar la meseta menos el mismo sin la fila (2 m: 293 m³):

| Columnas finas de la fila | Remanso 2 m | `sg8` | `sg8s` | `sg8w` | `sg4` |
|---|---|---|---|---|---|
| 0–1 (toca la cara oeste) | 293 m³ | 316 | 316 | 20 046 (pico −100 %) | 263 |
| **1–2 (toda dentro)** | 275 m³ | **2** | 429 | 20 018 (pico −100 %) | 221 |
| 2–3 (toca la cara este) | 273 m³ | 303 | 303 | 19 990 (pico −100 %) | 260 |
| 3–0 (cruza la cara) | 281 m³ | 296 | 296 | 19 963 (pico −100 %) | 234 |

IoU de la meseta ≥ 0,97 y pico ≤ 0,2 % en todas salvo `sg8w` (IoU 0,39): por el criterio de su fila todas «cumplen» salvo `sg8w`, **también `sg8` con la fila entera dentro de la celda, que no hace remanso**.
- La fila que toca una cara gruesa la ve la subrejilla sin ayuda (la cota de la franja es la mayor de las dos celdas finas). La que cae entera dentro de la celda de 8 m no existe para el agua; con la mitigación 1 vuelve a existir, con un remanso un 56 % mayor (la fila se desplaza a la cara y cierra 2 filas finas más). A 4 m toda fila de 2 celdas finas toca una cara: remanso del 80–95 % del de la 2 m.
- **La 1b tapa el puente**: las celdas gruesas que tocan la fila a 6 m del eje incluyen el cauce, y el valle queda cerrado.

### A — meandro en diagonal (amplitud 200 m, onda 400 m, eje desplazado ±3 m)
**Semilla 42, frente a la 0,5 m** (su propia referencia, `A-meandro-42.txt`):

| Modelo | IoU meseta | Error máx. del pico | IoU tras la bajada | Criterio |
|---|---|---|---|---|
| `int` (2 m) | 0,699 | 35,8 % | 0,816 | NO |
| `int8` | 0,633 | 40,4 % | 0,849 | NO |
| `sg8` | 0,671 | 37,3 % | 0,811 | NO |
| `sg4` | 0,694 | 36,0 % | 0,814 | NO |
| `sg8v` | 0,672 | 38,9 % | 0,826 | NO |
| `sg4v` | 0,695 | 36,0 % | 0,813 | NO |

**Semilla 7, frente a la 2 m** (`int` en la misma rejilla, `A-meandro-7-ref2m.txt`; aclaración de medida: la referencia de 0,5 m de la semilla 42 costó ~5 h con los 4 núcleos compartidos y la de la semilla 7 no cabía en la sesión):

| Modelo | IoU meseta | Error máx. del pico | IoU tras la bajada | Criterio |
|---|---|---|---|---|
| `int8` | 0,854 | 3,2 % | 0,880 | NO |
| **`sg8`** = `sg8s` | **0,966** | 1,1 % | 0,991 | **CUMPLE** |
| **`sg4`** | **0,991** | 0,2 % | 0,994 | **CUMPLE** |
| `sg8v` | 0,944 | 2,1 % | 0,964 | CUMPLE |

- **El meandro cerrado no lo resuelve ni la 2 m**: frente a la 0,5 m, la 2 m da IoU 0,70 y pico +36 %. La 0,5 m lamina mucho más la avenida (pico de 2,82 a 1,75 m³/s entre 248 y 752 m; la 2 m apenas lamina) y moja menos en la meseta (20 576 celdas frente a 26 363). La causa no se ha separado: puede ser resolución del cauce de 3 m en curvas cerradas (el cauce en diagonal a 2 m es una escalera de celdas) o algún defecto de la referencia en este trazado.
- **La subrejilla queda a la altura de la 2 m**: a 0,02–0,03 de IoU de la 2 m frente a la 0,5 m, y frente a la 2 m cumple con holgura (IoU 0,966 a 8 m y 0,991 a 4 m). El riesgo «meandro en diagonal» de la subrejilla, medido aquí, es pequeño comparado con el de la propia 2 m.

### A — coste de editar (relieve y edificios)
`A-editar.txt` (1 km; el coste no depende del mapa). Por edición: tablas gruesas rehechas, cotas reordenadas, franjas rehechas:

| Edición | 2 m (G) | 4 m | 8 m |
|---|---|---|---|
| 1 edificio de 10 m | 25 celdas · 70 caras | 9 tablas · 36 cotas · 56 franjas | 4 tablas · 64 cotas · 40 franjas |
| 100 edificios de 10 m | 2493 · 6960 | 895 · 3580 · 4652 | 396 · 6336 · 3376 |
| Terraformación 50 × 50 m | 625 · 1350 | 169 · 676 · 776 | 49 · 784 · 384 |
| Terraformación 200 × 200 m | 10 000 · 20 400 | 2500 · 10 000 · 10 400 | 625 · 10 000 · 5400 |

- Lo que se reordena son como mucho tantas cotas como celdas finas tocadas (10 000 en la peor), en grupos de 16 (8 m) o 4 (4 m). **ESTIMACIÓN:** ordenar 625 grupos de 16 valores y rehacer 5400 franjas son del orden de 10⁵ operaciones, < 0,1 ms en un hilo de CPU, y subirlo son ~60 KB. El quinto spike midió que escribir ≤ 10 000 cotas en la GPU no se distingue del ruido. La hipótesis «< 1 ms» es plausible; no se ha medido con reloj.
- Determinismo con ediciones a mitad de la partida: mismo hash con 4, 4 y 1 hilos en `sg2`, `sg4`, `sg8` y `sg8s`, balance 0.
- La mitigación 1 (o 1b) añade 2 franjas por celda de obstáculo (o las 4F de su celda gruesa): el mismo orden de coste.

### CFL de pocas celdas a 8 m (ESTIMACIÓN; lo mide spike-agua-7 en 2 m)
Subpasos que necesitaría el paso si las celdas gruesas más profundas no fijaran el CFL global (`A-tormenta-pocas-celdas-4km.txt`, `A-coste-pocas-celdas-4km.txt`; 4 km, `sg8`):

| Caso | Todas | Sin el 0,01 % (~23 celdas) | Sin el 0,1 % (~225) | Sin el 1 % (~2250) |
|---|---|---|---|---|
| Tormenta 100 %, paso 5 | 55 (2,37 m) | 48 (×1,15) | 41 (×1,34) | 29 (×1,9) |
| Tormenta 100 %, paso 30 | 56 (2,46 m) | 50 (×1,12) | 42 (×1,33) | 28 (×2,0) |
| Tormenta 100 %, paso 120 | 56 (2,44 m) | 50 (×1,12) | 42 (×1,33) | 28 (×2,0) |
| Pico (último paso) | 34 (0,84 m) | 34 (×1,00) | 33 (×1,03) | 32 (×1,06) |

- En la tormenta se repite lo de G a 2 m (quinto spike: ×1,2 con el 0,01 %, ×2 con el 1 %). En el pico no hay nada que ganar: a 8 m la lámina del cauce es uniforme.
- **ESTIMACIÓN del trabajo con dos niveles de paso** (las celdas profundas y su trozo de 16 × 16 hacen los subpasos que les faltan): con el corte en el 0,1 %, 14,6 M × 42/56 ≈ 11 M, más ≤ 225 trozos × 256 × 14 ≈ 0,8 M, o sea **×1,2–1,3**; con el corte en el 1 %, ≈ 7,3 M más 2–16 M según lo agrupadas que estén las celdas profundas: **×0,8–1,6**. A 8 m, el paso local llevaría la tormenta del 100 % de `sg8` de 2,5–3,7x a ~3–5x (estimado), lejos de 10x.

## Hallazgos
1. **La subrejilla de 8 m reproduce la 2 m en el cauce.** Hidrograma (IoU 0,940 frente a la 0,5 m, mejor que la 2 m), tormenta repartida en 3 h (pico +3 %, IoU 0,960 frente a la 2 m), meandro en diagonal (IoU 0,966 frente a la 2 m), casas sueltas (0,983). Con 16 veces menos celdas y 5 veces menos subpasos. Balance 0 y hash igual con 1–4 hilos y con ediciones.
2. **Con 20 mm de golpe, la 8 m falla (+130 %)**; con la lluvia repartida, no. El calado de recorrido (`v`) arregla el golpe, pero empeora la 8 m con lluvia repartida (IoU 0,839) y, contado con la k de la fórmula, cuesta ×4. Con un hietograma realista (decisión pendiente de `clima`, quinto spike), `sg8` sin variante basta.
3. **La k = 14,3 de `v` es pesimista** (fijada tras medir): cuenta cada cota fina leída como un tercio de una celda de 2 m. Si las cotas finas de un trozo se cargan una vez en memoria compartida, la lectura pesa mucho menos (ESTIMACIÓN: k ≈ 5–7, tormenta del 100 % a ~1,4–2,2x). Con lo medido, `v` solo compensa a 4 m (`sg4v`, la más fiel), que en la tormenta no mejora a G (0,2–0,4x estimado).
4. **El riesgo de las obras finas es real y lo confirman los datos.** Un muro recto dentro de la celda de 8 m deja pasar el 72 %; uno diagonal, el 64–67 % (también a 4 m); una fila de casas en posición interior no hace remanso (2 m³ frente a 275); unos bancales con pretil que en la 2 m guardan el 72 % de la lluvia guardan el 6 % (8 m) o el 17 % (4 m). **Las métricas de IoU y de pico no lo ven** (la fila cumple los dos criterios sin existir para el agua): un criterio de obras tiene que medir fuga, remanso o retención.
5. **Ninguna mitigación barata arregla todo:**
   - *1 (obstáculo a la cara más cercana):* arregla muros rectos y filas (con un remanso desplazado: 429 frente a 275 m³), no estorba a las casas; **no arregla muros diagonales ni bancales**, y a 4 m no hace nada.
   - *1b (celda gruesa estanca):* arregla cualquier muro, también diagonal; **rompe casas** (IoU 0,797) y **tapa huecos** de menos de ~2 celdas (la fila con puente de 12 m se vuelve presa: pico −100 %). No arregla bancales.
   - *2 (refinar a 2 m las celdas con obra)* y *3 (terraformación ajustada a la rejilla de 8 m)*: no medidas.
6. **El meandro cerrado no lo resuelve ni la 2 m** frente a la 0,5 m (IoU 0,70, pico +36 %). La subrejilla queda a 0,02–0,03 de la 2 m: su riesgo propio en diagonales es pequeño.
7. **B queda descartada con datos de los dos spikes**: el CFL lo fija agua que corre; a 8 m la celda más profunda llega a estar quieta, pero la más profunda que se mueve solo es un 10 % menos profunda (×1,05–1,1). `lag4v` gana un 5 %.
8. **El CFL de pocas celdas a 8 m da lo mismo que a 2 m en la tormenta** (×1,3 sin el 0,1 % más profundo, ×2 sin el 1 %) y nada en el pico. Estimado con dos niveles de paso: ×1,2–1,6 en la tormenta.
9. **Repartir la lluvia no abarata la subrejilla** (mismo coste a 4 km), como con G. La tormenta del 100 % con `sg8` sigue en ~2,5–3,7x estimado: mejor que G (0,29x medido), lejos de 10x.
10. **Editar es barato**: como mucho 625 tablas de 16 cotas y 5400 franjas por la mayor terraformación probada (ESTIMACIÓN < 0,1 ms en CPU).
11. **El secado y la lámina fina** son lo que peor hace la 8 m (IoU tras la bajada 0,38–0,56; > 1 cm 0,64–0,70): el agua de la celda gruesa se junta en sus celdas bajas.

## Hipótesis
| Hipótesis | Estado | Dato |
|---|---|---|
| `sg2` = `int` (el marco es el mismo algoritmo con F = 1) | CONFIRMADA | mismo hash con 1–4 hilos |
| La subrejilla de 8 m cumple el hidrograma (IoU ≥ 0,9, pico ≤ 5 %) | CONFIRMADA | 0,940 / 0,2 % (4 m: 0,935 / 0,2 %) |
| La subrejilla de 8 m cumple la tormenta (frente a la 2 m) | CONFIRMADA con la lluvia en 3 h; REFUTADA en un paso sin `v` | 3 h: +3,1 % / 0,960; un paso: +130 % (con `v`: −3,1 % / 0,945) |
| Cumple en el meandro en diagonal | REFUTADA frente a 0,5 m (también la 2 m); CONFIRMADA frente a 2 m | 0,671 / +37 %; frente a 2 m 0,966 / 1,1 % |
| Pico ≤ 140 y tormenta ≤ 120 subpasos a 2 m con B (estado del arte, B hipótesis 1) | REFUTADA (P0 del quinto spike) | ×1,00 |
| B fiel frente a su base (IoU ≥ 0,99, pico ≤ 1 %) | CONFIRMADA donde forma nodos | `lag2` 0,998 / 0,0 % |
| Editar cuesta < 1 ms | PLAUSIBLE (ESTIMACIÓN, sin reloj) | ≤ 10 000 cotas en grupos de 16 |
| Un muro de 2 m dentro de una celda gruesa no separa nada (riesgo 2.1) | CONFIRMADA | 72 % (recto), 64–67 % (diagonal) |
| La mitigación 1 lo arregla | CONFIRMADA para muros rectos y filas; REFUTADA para diagonales y bancales | 0–0,5 %; 66,6 %; 64 % frente a 72 % con IoU 0,22 |
| A 8 m la subrejilla llega a 10x en el pico (estimado) | CONFIRMADA (ESTIMACIÓN) | 30–44x sin `v`, 7,8–11,7x con `v` |
| A 8 m la subrejilla llega a 10x en la tormenta del 100 % (estimado) | REFUTADA (ESTIMACIÓN) | 2,5–3,7x sin `v` |

## Conclusión
**Resultado: PARCIAL.** Sin decidir; qué gana, a qué renuncia, riesgo y complejidad de cada opción con lo medido:

| Opción | Gana | Renuncia | Riesgo | Complejidad |
|---|---|---|---|---|
| **G a 2 m** (referencia, quinto spike) | Obras de 2 m exactas (muros, bancales, filas, acequias de 2 m); la más fiel en la lámina fina | Pico justo a 10x; tormenta del 100 % a 0,29x medido | Presupuesto | Ya medida |
| **A: `sg8`** (subrejilla 8 m, sin variantes) | Pico ~30–44x y tormenta ~2,5–3,7x (ESTIMACIÓN); cumple hidrograma, tormenta en 3 h, meandro (frente a 2 m) y casas | **Muros dentro de la celda (72 % de fuga), filas en posición interior, bancales con pretil**; lámina fina y secado peores; tormenta de golpe (+130 %) | Alto con terraformación libre a 2 m: el agua atraviesa obras que el jugador ve | Media: tablas por celda gruesa, franjas por cara, rehacer al editar (barato) |
| **A: `sg8s`** (+ mitigación 1) | Muros rectos y filas vuelven a separar; casas bien | Muros diagonales siguen fugando (67 %); bancales con pretil mal colocados (IoU 0,22); el remanso de una fila se desplaza (+56 %) | Medio: diagonales y bancales | Baja sobre `sg8` (2 franjas por celda de obstáculo) |
| **A: `sg8w`** (+ mitigación 1b) | Cualquier muro sella, también en diagonal | Edificios (bloques de 8 m), huecos < ~16 m tapados (un puente se vuelve presa), bancales mal | Alto para edificios y pasos estrechos | Baja |
| **A: `sg8s` para edificios + `sg8w` solo para muros**, por tipo de obra | Lo mejor de cada una con lo medido | Bancales con pretil siguen sin funcionar; los huecos estrechos en muros se tapan | Medio; hay que clasificar cada obra | Baja-media (no medida combinada) |
| **A: `sg8v`** (calado de recorrido) | Tormenta de golpe (−3 %) | Hidrograma por 0,002, tormenta repartida (0,839); ×4 de coste con la k de la fórmula (pico 8–12x, tormenta 0,6–1,0x) | Medio | Baja (cálculo), cara |
| **A: `sg4`** (subrejilla 4 m) | Más fiel que la 8 m en todo; pico ~10–14x (ESTIMACIÓN) | Muro diagonal (66 %), bancales (17 %); tormenta sin estimar sin `v`; con `v` la tormenta cuesta como G (0,2–0,4x) | Igual que 8 m en diagonales y bancales | Media |
| **A + refinado a 2 m de las celdas con obra** (opción 2, no medida) | Obras exactas donde las hay | Malla no uniforme en GPU (dos rejillas acopladas, como M del tercer spike); el coste crece con las obras del jugador | Coste en ciudades densas y bancales extensos | Alta |
| **A + terraformación ajustada a 8 m** (opción 3, no medida) | Ningún obstáculo dentro de una celda | Muros, bancales y filas solo cada 8 m: choca con la terraformación libre a 2 m | Diseño | Baja en el agua, alta en el juego |
| **B** (embalses automáticos) | Fidelidad intacta | ×1,00–1,05 en subpasos (P0 quinto spike y aquí) | — | Alta: **descartada** |
| **A + CFL de pocas celdas** | ×1,2–1,6 más en la tormenta (ESTIMACIÓN) | Más complejidad: dos niveles de paso, halos; nada en el pico | Medio | Media-alta (spike-agua-7 lo mide a 2 m) |

Lo que los datos dejan claro:
- **La pregunta del ADR ya no es «8 m o 2 m» sino «qué obras más finas que la celda tienen que funcionar para el agua»**. Si los muros, terrazas, bancales con pretil y filas de edificios a 2 m deben existir para el agua en cualquier posición y orientación, la subrejilla sola no basta (hallazgos 4–5) y hace falta G a 2 m, refinado local o ajustar la terraformación a la rejilla gruesa.
- Si basta con que funcionen los muros rectos y los edificios (o con una regla de construcción que alinee los muros a 8 m), `sg8s` cumple todo lo demás medido con ~3x en la tormenta y ~30x en el pico (estimados).
- **Ninguna opción medida lleva la tormenta del 100 % a 10x** (G 0,29x; `sg8` ~3x; con pocas celdas ~3–5x). Lo que más la cambia sigue siendo el hietograma (avenidas un 13–77 % menores repartidas en 1–6 h, quinto spike) y no el método.

## ADR propuesto
Sin decidir, estos datos alimentan:
- **ADR del método del agua:** A (subrejilla de 8 m) es viable en cauce, tormenta repartida, meandro y edificios sueltos, con un riesgo medido en obras finas; B descartada. La decisión depende de la pregunta de las obras finas (abajo).
- **ADR de obstáculos del agua:** si se elige subrejilla, la regla por tipo de obra (edificio → mitigación 1; muro → 1 o 1b; bancal con pretil → sin solución medida) y su criterio de prueba por fuga, remanso o retención, no por IoU.
- **ADR de determinismo:** las tablas se rehacen al editar con hash idéntico a cualquier número de hilos.

## Preguntas abiertas
- [PREGUNTA] ¿Qué obras más finas que 8 m tienen que funcionar para el agua en cualquier posición y orientación: muros, bancales con pretil (arrozales, terrazas de cultivo con agua), filas de edificios, acequias? Decide entre subrejilla (con o sin mitigaciones), refinado local o 2 m.
- [PREGUNTA] ¿Se puede ajustar la terraformación (muros, bancales) a una rejilla de 8 m, o tiene que ser libre a 2 m? Con rejilla de 8 m el riesgo de la subrejilla desaparece por construcción.
- [PREGUNTA] ¿Se mide el refinado local a 2 m de las celdas gruesas con obra (opción 2)? Es la única vía medible que conserva la terraformación libre con la subrejilla.
- [PREGUNTA] ¿Se mide la lectura de cotas finas en memoria compartida para fijar la k real del calado de recorrido? Decide si `sg4v` o `sg8v` son baratas.
- [PREGUNTA] El meandro cerrado: ¿se investiga por qué la 2 m se aparta tanto de la 0,5 m (IoU 0,70, pico +36 %)? Afecta a G igual que a la subrejilla.
- [PREGUNTA] (del quinto spike) ¿Qué hietograma tiene la tormenta de diseño? Con lluvia repartida, `sg8` cumple sin variante; con 20 mm de golpe, no.
