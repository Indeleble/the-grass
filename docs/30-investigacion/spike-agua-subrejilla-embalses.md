---
titulo: Spike — agua en subrejilla (8 y 4 m sobre el relieve de 2 m) y embalses de nivel horizontal automáticos
sistema: transversal
estado: borrador
fecha: 2026-11-27
relacionados: [docs/30-investigacion/estado-del-arte-agua.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/30-investigacion/spike-agua-gpu-multirresolucion.md, docs/30-investigacion/spike-agua-metodo-unico.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/construccion/edificios/especificacion.md]
origen: sexto spike del agua (candidatas A, B y C del estado del arte), sesión en paralelo spike-agua-6
resultado: pendiente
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
(pendiente)

## Resultados
(pendiente)

## Hallazgos
(pendiente)

## Hipótesis
(pendiente)

## Conclusión
(pendiente)

## Preguntas abiertas
(pendiente)
