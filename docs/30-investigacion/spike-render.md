---
titulo: Spike — Render del terreno, instancias, luz y sombras (SP-8)
sistema: transversal
estado: borrador
fecha: 2026-12-06
relacionados: [docs/40-decisiones/adr-0017-render-del-terreno.md, docs/40-decisiones/adr-0018-render-de-instancias.md, docs/40-decisiones/adr-0019-luz-sombras-y-entorno.md, docs/30-investigacion/spike-terreno-agua-caminos.md, docs/20-arquitectura/rendimiento.md, docs/40-decisiones/adr-0001-metodo-del-agua.md]
origen: SP-8, listas «Spike» de ADR-0017 (9 puntos), ADR-0018 (9) y ADR-0019 (9); decisión del usuario U7 (2026-12-06)
resultado: pendiente   # concluyente | parcial | negativo
---

# Spike: render del terreno, instancias, luz y sombras (SP-8)

Sesión sin usuario delante (`sesion/spike-render`, Opus 5.5). Donde la skill pide confirmación se aplica la opción recomendada, marcada `[PREGUNTA: aplicada la recomendada …]` y repetida en «Preguntas nuevas». Los criterios que los ADR dejan abiertos los define esta ficha y van marcados **(propuesta)**.

## Pregunta
¿Caben el terreno (Terrain3D con sus ediciones, caminos pintados y fantasma), las instancias (plantas, colonos, iconos, capas) y la luz (sombras con sol móvil, cielo, clima, marcas) en la tabla corregida de ADR-0017 D11 (60 fps, 1080p), y funcionan las técnicas recomendadas por los tres ADR (sombreador de Terrain3D con textura propia, actualización parcial visible, lotes por bloque con `RenderingServer`, animación por textura, escalera de degradación medida desde `Game`)?

## Requisitos y decisiones que alimenta
- TR-render-001, TR-render-003, TR-render-004 (propuesto), TR-terra-001, TR-cam-004, TR-min-007, TR-trazado-007, TR-camara-006 (ADR-0017); TR-luz-003, TR-luz-004, TR-luz-005, TR-clima-006 (ADR-0019); instancias de ADR-0018.
- Confirma o corrige ADR-0017 D1, D3, D6, D7, D9, D10, D11; ADR-0018 D1, D2, D7, D8, D11, D12; ADR-0019 D3, D5, D6, D7, D9. Da cifras para la GPU mínima (P13 de ADR-0017).

## Restricciones
- **Máquina:** portátil del desarrollador: Intel i7-13700HX, 32 GB, NVIDIA GeForce RTX 4070 Laptop (8 GB, controlador 581.57), Windows 11, conectado a la red (batería en estado 2 = CA). **No es el equipo de referencia que pide la sesión principal** (aunque ADR-0001 línea 70 llama «máquina de referencia» a este portátil: ver «Preguntas nuevas»). Toda cifra de tiempo va marcada «sin repetir en el equipo de referencia». Medida con la máquina inactiva (sin otras sesiones; nada en paralelo).
- **Motor:** Godot 4.7.2 stable mono, Forward+ (Vulkan), `_console.exe`, **con ventana** (el renderizador headless no dibuja). Terrain3D 1.1.0-stable (MIT, de `prototypes/base/scripts/instalar-terrain3d.ps1`; no se versiona). Sin dependencias nuevas.
- **Prototipo:** `prototypes/spike-render/` (base v1.1, parte `godot`; ver `BASE-VERSION.txt`). Desechable; no entra en `src/`. El ensamblado C# se compila con optimización activada también en Debug (Godot ejecuta el de Debug), para que el CPU medido sea el de código optimizado.
- **Lo que no es de este spike:** el solver del agua y la humedad no se ejecutan aquí: su coste de GPU se **suma** con las cifras medidas en este mismo portátil por SP-7b (5,6 ms a 50x con lluvia) y ADR-0001 (4 ms a 1x, 10 ms en tormenta). La superficie del agua sí se dibuja (malla con sombreador), como parte de la fila del agua.

## Reglas de medida (fijadas antes de medir)
- Resolución **1920 × 1080** en un `SubViewport` propio (independiente de la pantalla del portátil), `vsync` desactivado, MSAA desactivado, sin escalado de resolución.
- **GPU:** `RenderingServer.ViewportGetMeasuredRenderTimeGpu` del `SubViewport` (consultas de tiempo del propio motor). **CPU del hilo principal:** duración del `_Process` medida con `Stopwatch` para el trabajo propio; `ViewportGetMeasuredRenderTimeCpu` + `GetFrameSetupTimeCpu` para el coste de CPU del motor al dibujar.
- **Calentamiento** 120 fotogramas; **3 pasadas** de 300 fotogramas por configuración (máximo 3 por medida); se informa **mediana y p99** de cada pasada y la **variación** entre pasadas (mín–máx de la mediana). Las configuraciones de los puntos 8 (ADR-0017) y 1 (ADR-0019) se repiten en un segundo proceso.
- **Coste de una parte** = fotograma con la parte − fotograma sin ella (misma vista, mismo proceso), salvo que el punto diga otra cosa.
- **Vistas** (cámara de la especificación, campo de visión vertical 50°): **cerca** 60 m con 20°; **media** 1.000 m con 15°; **lejos** `distancia_max_m` (6.369 m a 4 km, 12.738 m a 8 km) con 30° (F7). Pivote en el centro del mapa. `[PREGUNTA: aplicada la recomendada — inclinaciones de las vistas cerca y media]`
- **Carga sintética** (en `prototypes/spike-render/godot/params.json`): valle con ruido de Godot (`FastNoiseLite`, semilla fija) y un cauce; celda de 2 m; alturas en `int32` de 0,1 mm convertidas a metros al subir; plantas repartidas por hash con 2 aspectos (árbol y arbusto) en 3 niveles; 50 km de camino en polilíneas; 1.000 colonos andando en círculos.
- **Umbrales de nivel de las plantas** `[PREGUNTA: aplicada la recomendada — umbrales en píxeles provisionales]`: cerca mientras la planta mide ≥ 40 px; media ≥ 10 px; impostor ≥ 2 px; después nada. Con planta de 5 m: 145 m, 580 m y 2.900 m.
- Estimación para la gama media de 4 años: **solo estimación declarada**, por proporción de rendimiento publicada (no medida).

## Lista cerrada de puntos, métricas y criterios (fijados el 2026-12-06, antes de medir)
Lo que no está aquí no se mide: va a «Pendiente». Comando único: `prototypes/spike-render/scripts/medir-render.ps1` (una sola tanda; cada bloque en su propio proceso).

### ADR-0017 (terreno) — se empieza por 1 y 4
| # | Punto | Métrica | Cómo | Criterio PASS (FAIL si no) | Origen |
|---|---|---|---|---|---|
| T1 | Edición visible en el fotograma de la subida | fotogramas entre `SetHeight`+`UpdateMaps(Height, false)` y el cambio de píxeles en la zona editada; captura antes/después | modo `t1`: se baja 10 m un trozo de 16 × 16 en el centro de la vista y se compara la imagen del fotograma de la subida con la anterior | Los píxeles de la zona cambian **en el mismo fotograma** en que se llama a la subida (0 fotogramas de retraso). Si es 1 fotograma, se anota como FAIL estricto y se informa | ADR-0017 punto 1 |
| T2 | Coste de subida por trozo | ms de CPU por trozo de 16 × 16 (alturas + color) y el máximo de trozos por fotograma con p99 ≤ 2 ms | modo `t2`: 1, 2, 4, 8, 16, 32 trozos por fotograma, dos vías: `SetHeight`/`SetColor` por píxel y escritura directa en las `Image` de la región; una `UpdateMaps` por mapa y fotograma | Caben **≥ 4 trozos** (el tope provisional de D3) en 2 ms (p99) con alguna de las dos vías | ADR-0017 punto 2, D3 |
| T3 | GPU del terreno lejos | ms de GPU del terreno (sombreador greybox con mapa de color y caminos), triángulos dibujados, costuras | modo `t3`, vista lejos a 4 y 8 km | **≤ 2 ms** de GPU (fila «Terreno, caminos y acequias» de D11) a 4 km; 8 km: dato. Costuras: captura para el usuario (NO VERIFICADO hasta su revisión) | ADR-0017 punto 3, D6, D11 |
| T4 | Sombreador de Terrain3D con campo de distancias propio | funciona (captura), memoria de las teselas, ms de GPU con y sin caminos con 50 km | modo `t4`: `Texture2DArray` de teselas de 128 × 128 (R8, 0,25 m/texel) + textura de indirección por trozo, leídas por un sombreador propio (`shader_override`) | (a) **Funciona:** el camino aparece donde dice el campo (captura y comprobación de píxel automática). (b) **(propuesta)** memoria de las teselas ≤ 64 MB con 50 km; (c) **(propuesta)** el camino añade ≤ 0,3 ms de GPU en las tres vistas | ADR-0017 punto 4, D7 |
| T5 | Fantasma del peor plano | ms de CPU de reescribir la malla (1 km, 40 nodos), ms de GPU | modo `t5`: plano reescrito cada fotograma (versión cambiada cada fotograma: peor caso) | CPU ≤ 1 ms p99; GPU ≤ 0,3 ms | ADR-0017 punto 5, D9 |
| T6 | Construir la vista desde la foto completa | s desde alturas `int32` hasta la primera imagen | modo `t6`: conversión, imágenes de región, `AddRegion`, mapa de color, primer fotograma | **≤ 5 s a 4 km**; 8 km: dato | ADR-0017 punto 6, ADR-0009 D13 |
| T7 | Memoria de Terrain3D | MB de memoria de vídeo y estática a 4 y 8 km, regiones de 1024 | modo `t6` (monitores `RenderVideoMemUsed`, `MemoryStatic`) antes y después de construir | Dato. **(propuesta)** ≤ 512 MB de vídeo a 8 km | ADR-0017 punto 7 |
| T8 | Fotograma entero contra D11 | ms de GPU por parte y total; CPU del hilo principal y del motor al dibujar | modo `t8`: escena completa (terreno, caminos, 10⁵ plantas, 1.000 colonos, sombras, cielo, clima, superficie del agua, iconos y capa) en vistas media y lejos; lluvia y tormenta; las partes por resta. El solver del agua se suma (5,6 / 10 ms) | GPU medida + agua sumada **≤ 16,6 ms** a 50x con lluvia; en tormenta ≤ 16,6 ms con los escalones 1, 8 y 9 aplicados. Cada parte frente a su fila de D11: dato (se informa la que se pasa). CPU del hilo principal (propio + motor) ≤ 16,6 − 10,5 = **6,1 ms** de margen para el motor (propuesta) | ADR-0017 punto 8, D11 |
| T9 | Degradación del terreno | ms de GPU ahorrados al cambiar en ejecución los niveles de Terrain3D y la distancia del camino liso; captura | modo `t9`: `mesh_lods`/`mesh_size` y parámetro del sombreador | Se puede cambiar en ejecución **y** ahorra **≥ 0,3 ms** (objetivo de D11). Si se nota: captura para el usuario | ADR-0017 punto 9, D11 |

### ADR-0018 (instancias)
| # | Punto | Métrica | Cómo | Criterio PASS (FAIL si no) | Origen |
|---|---|---|---|---|---|
| I1 | Plantas por bloque | ms de GPU y CPU con 10⁵ y 10⁶ plantas, bloques de 32, 64 y 128 m, vistas cerca, media y lejos | modo `i1` | Con **10⁵ y bloques de 64 m: ≤ 3 ms de GPU y ≤ 1,5 ms de CPU** en las tres vistas (fila de instancias de D11, sin colonos). 10⁶ y otros bloques: dato (con el mismo umbral informado) | ADR-0018 punto 1, D1 |
| I2 | Reconstruir un bloque | µs por bloque (lista + `MultimeshSetBuffer`), bloques por ms | modo `i2`, densidad 10⁶ (≈ 1.000 plantas por bloque de 64 m) y 10⁵ | **(propuesta)** caben ≥ 2 bloques (tope provisional de D1) en 1 ms con 10⁶ | ADR-0018 punto 2 |
| I3 | Nodos frente a servidor | ms de CPU del motor y de creación con N lotes como `MultiMeshInstance3D` y como instancias de `RenderingServer` | modo `i3`, mismos lotes de I1 (10⁵, 64 m) | Dato; confirma D1 si el servidor no cuesta más CPU que los nodos (propuesta) | ADR-0018 punto 3 |
| I4 | LOD automático de malla dentro de `MultiMesh` | triángulos dibujados cerca y lejos con una malla con LOD generados (`ImporterMesh.GenerateLods`) | modo `i4` | Respuesta sí / no con la cifra de triángulos | ADR-0018 punto 4 |
| I5 | 5.000 iconos y contorno de isla de 1 km² | ms de GPU | modo `i5`: iconos de tamaño fijo en pantalla sin sombreado; contorno por textura de índice en la malla de superposición | **(propuesta)** ≤ 0,5 ms de GPU juntos (la fila de interfaz es 1 ms con fantasma y capas) | ADR-0018 punto 5, D6, D7 |
| I6 | Capa en todo el mapa | ms de GPU del relleno a `distancia_max_m`; ms de CPU de F2 y de subida al cambiar `k` | modo `i6`: textura de 2000 × 2000, `k` = 1, 2, 4, 8 | GPU **(propuesta)** ≤ 0,5 ms; cambio de `k` **(propuesta)** ≤ 16,6 ms (no más de un fotograma de tirón) | ADR-0018 punto 6, D8 |
| I7 | Salto entre niveles | capturas de un acercamiento con fundido | modo `i7` | NO VERIFICADO hasta que el usuario mire las capturas (no es medible sin su ojo) | ADR-0018 punto 7 |
| I8 | 1.000 colonos animados por textura | ms de CPU de la lista y el búfer; ms de GPU cerca y media, con y sin sombra; captura | modo `i8` | CPU ≤ **0,3 ms** p99; GPU **(propuesta)** ≤ 0,5 ms con sombra; la animación se lee: captura para el usuario | ADR-0018 punto 8, D11 |
| I9 | Degradación de instancias | ms de GPU ahorrados con `instance_level_distance_scale` 0,8 y 10⁵; captura | modo `i9` | Ahorra **≥ 0,6 ms** (de 3 a 2,4) o, si no, cuánto | ADR-0018 punto 9, D12 |

### ADR-0019 (luz)
| # | Punto | Métrica | Cómo | Criterio PASS (FAIL si no) | Origen |
|---|---|---|---|---|---|
| L1 | Sombras con 4 cascadas | ms de GPU a 150, 400 y 1.000 m, atlas 2048 y 4096, con 10⁵ plantas y Terrain3D, sol quieto y girando a 10°/s | modo `l1`, vista media y cerca | Alguna configuración con distancia en 150–600 m **≤ 2,5 ms** con el sol girando | ADR-0019 punto 1, D5 |
| L2 | Reutilizar con todo quieto | ¿existe API?; ms con sol y cámara quietos frente a girando | modo `l1` (misma tanda) | Dato: si quieto ≈ girando (±5 %), no hay reutilización | ADR-0019 punto 2 |
| L3 | Titileo de cascadas | variación media de luminancia entre fotogramas seguidos con cámara quieta y sol a 10°/s, con y sin mezcla de cascadas; secuencia de capturas (girando, moviendo la cámara, zum) | modo `l3` | Dato y NO VERIFICADO hasta que el usuario mire las capturas | ADR-0019 punto 3 |
| L4 | PCSS frente a dura | ms de GPU con `light_angular_distance` 0 y 0,5° | modo `l1` | Dato | ADR-0019 punto 4 |
| L5 | Cielo | ms de GPU: color de fondo + ambiente de color; cielo por sombreador; `ProceduralSkyMaterial` con radiancia en tiempo real (tamaño mínimo); captura de noche del reflejo | modo `l5` | La recomendada (cielo por sombreador, ambiente de color) cabe con niebla y tonemap en **≤ 1 ms** (fila de D11) | ADR-0019 punto 5, D3 |
| L6 | Marcas frente a agua, lluvia, niebla y procesado | color de píxel de una marca normal y una crítica (visible y tapada) frente al color del arte, de día y de noche, sobre agua, con lluvia y niebla, con tonemap lineal y filmic | modo `l6`, capturas | **(propuesta)** la marca conserva su color (diferencia ≤ 3/255 por canal) a cualquier hora con tonemap lineal; ningún agua, lluvia o niebla la tapa; la parte tapada de la crítica se dibuja. Con otros tonemap: dato | ADR-0019 punto 6, D7 |
| L7 | Lluvia anclada a la cámara | ms de GPU con lluvia y tormenta, y a la mitad | modo `l7` | Lluvia ≤ **1 ms**; mitad ≤ **0,5 ms** (filas de D11) | ADR-0019 punto 7, D9 |
| L8 | Escalera de degradación | ms ahorrados por cada uno de los 9 escalones | modo `l8`, escena del punto T8 en vista media a 50x con lluvia | Dato por escalón; PASS si en tormenta los escalones 1, 8 y 9 ahorran juntos ≥ 1,4 ms (0,5 + 0,6 + 0,3 de D11) | ADR-0019 punto 8, D6 |
| L9 | Medida de la GPU desde `Game` e histéresis | API, coste de la llamada, retraso en fotogramas, si incluye trabajo de cómputo fuera del viewport; serie real 50x lluvia → tormenta pasada por la política de D6 | modo `l9` | La API existe y su retraso es ≤ 3 fotogramas (propuesta); la política no oscila (≤ 1 cambio de escalón en los 10 s finales de cada meseta) con los valores provisionales de D6 | ADR-0019 punto 9, D6 |

## Plan
1. Prototipo Godot: escena común (terreno Terrain3D con sombreador propio, cámara de la especificación, `SubViewport` 1080p, medidor) y un modo por punto. **Primero T1 y T4** (si fallan cambian D1 o D7: se dice en la ficha y se sigue con D1-2/3 y D7-2).
2. Resto de ADR-0017, después ADR-0018 y ADR-0019; T8 y L8 al final, con todo montado.
3. Se corta: arte, agua simulada, UI real, guardado. Tiempo máximo: esta sesión `[PREGUNTA: aplicada la recomendada]`; si se agota, se cierra con lo medido (resultado parcial).

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|

## Resultados
Pendiente.

## Preguntas nuevas
- `[PREGUNTA]` ADR-0001 (línea 70) llama «máquina de referencia» a este portátil; el encargo de SP-8 dice que no lo es. ¿Cuál vale para D11?
- `[PREGUNTA: aplicada la recomendada — inclinaciones de las vistas cerca y media]`, `[PREGUNTA: aplicada la recomendada — umbrales en píxeles provisionales]`, `[PREGUNTA: aplicada la recomendada — tiempo máximo: esta sesión]`.

## Pendiente
Nada todavía.
