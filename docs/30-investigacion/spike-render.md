---
titulo: Spike — Render del terreno, instancias, luz y sombras (SP-8)
sistema: transversal
estado: borrador
fecha: 2026-12-06
relacionados: [docs/40-decisiones/adr-0017-render-del-terreno.md, docs/40-decisiones/adr-0018-render-de-instancias.md, docs/40-decisiones/adr-0019-luz-sombras-y-entorno.md, docs/30-investigacion/spike-terreno-agua-caminos.md, docs/20-arquitectura/rendimiento.md, docs/40-decisiones/adr-0001-metodo-del-agua.md]
origen: SP-8, listas «Spike» de ADR-0017 (9 puntos), ADR-0018 (9) y ADR-0019 (9); decisión del usuario U7 (2026-12-06)
resultado: parcial   # técnicas confirmadas; cifras de un solo portátil (no el equipo de referencia) y con greybox; 5 puntos esperan el ojo del usuario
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
| 2026-12-06 | c673033 (prototipo); salidas en 06f045c | `powershell -NoProfile -File prototypes\spike-render\scripts\medir-render.ps1` (26 bloques, un proceso de Godot cada uno, en serie; ≈ 25 min) | Portátil del desarrollador (i7-13700HX, RTX 4070 Laptop, controlador 581.57, Vulkan 1.4.312, .NET 10.0.15), con la máquina inactiva | 26/26 terminados, 0 errores. Salidas: `prototypes/spike-render/resultados/2026-12-06-<bloque>.txt` (líneas `RESULT`) y `capturas/` |

**Variación y estabilidad.** Variación entre las 3 pasadas (mín–máx de la mediana de GPU): casi siempre < 1 % (por ejemplo, 0,475–0,476 ms del terreno en la vista media). T8 y L8 se repitieron en dos procesos (`t8-l8-a`, `t8-l8-b`): las medianas coinciden a ±0,01 ms. Hay **picos sueltos de p99**: 4,60 ms en «media con lluvia» del proceso a (1,23 ms en el b), 4,28 ms en PCSS cerca y 2,26–3,09 ms en I1 con bloques de 32 m. Son tirones de un fotograma, no tendencia. **El reloj de la GPU no quedó registrado:** el CSV de `nvidia-smi` no se escribió porque la ruta del worktree tiene un espacio. El script ya está corregido, pero no se ha vuelto a medir, así que la bajada de reloj con poca carga queda **NO VERIFICADA**. Como todo el fotograma pesa ≈ 1 ms, es posible que la GPU no subiera a su reloj máximo. Eso inflaría las cifras, no las rebajaría.

## Resultados
Todas las cifras de tiempo son del **portátil del desarrollador, sin repetir en el equipo de referencia**. El arte es greybox (primitivas): el arte real costará más GPU. Las medianas son de las 3 pasadas (p99 entre paréntesis). «Vista media» es 1.000 m a 15°.

### ADR-0017 (terreno)
| # | Veredicto | Cifras | Comando (modo) |
|---|---|---|---|
| T1 | **PASS** | Con `SetHeight` + `UpdateMaps(Height, false)` y la región marcada `Edited = true`, el cambio sale **en el mismo fotograma de la subida** (desplazamiento 0, diferencia media 16,2/255 en la zona). La vía blit (`Image.BlitRect` sobre la imagen de la región + `Edited`) también da desplazamiento 0. **Hallazgo:** sin marcar la región (`api-sin-marcar`), el cambio **no aparece nunca**. El control (sin subida) no cambia | `t1`; capturas `t1-*-antes.png` / `t1-*-fotograma-de-la-subida.png` |
| T2 | **PASS con condición** | El coste depende de **cuántas regiones** se tocan, no de cuántos trozos. Vía blit con los trozos en **una región**: 32 trozos por fotograma cuestan 0,63 ms de CPU (p99 0,99). La parte fija (`UpdateMaps`) es 0,36 ms (p99 0,57). Con los trozos repartidos en **cuatro regiones**: 1 trozo, 0,36 (0,65); 2 trozos, 0,94 (1,37); 4 trozos, 2,11 (**3,04: no cabe**). La GPU del fotograma sube de 1,19 a **3,53 ms**, porque se vuelve a subir la capa entera de cada región tocada (≈ 0,6–0,8 ms de GPU por región). La vía API por píxel (`SetHeight`/`SetColor`) cuesta 1,11 ms por trozo (p99 1,46): con 2 trozos, p99 2,21, **FAIL**. Caben ≥ 4 trozos en 2 ms con blit **si están en ≤ 2 regiones** | `t2` |
| T3 | **PASS** (cifra); costuras **NO VERIFICADO** | Terreno lejos a 4 km: **0,41 ms** de GPU (62 k triángulos); en la media, 0,40; cerca, 0,35. A 8 km: 0,47 lejos, 0,42 media, 0,36 cerca | `t3`; capturas `t3-4km-lejos-costuras.png`, `t3-4km-rasante-costuras.png`, `t3-8km-*` |
| T4 | **PASS** (a, b, c) | (a) Funciona: el píxel central pasa de `6f8352` (sin camino) a `8d785c` (con camino). (b) 50 km de camino son 2.387 teselas: **37,3 MB** sin mipmaps y **50,7 MB** con ellos más el índice (≤ 64). (c) Coste de los caminos en GPU: **0,025** cerca, **0,023** media y **0,013** lejos (≤ 0,3). Generar una tesela cuesta 0,045 ms de CPU (2,4 ms en la versión ingenua; el resultado es idéntico) | `t4`; capturas `t4-camino-*.png`, `t4-caminos-media.png` |
| T5 | **PASS** | Fantasma de 1 km reescrito en cada fotograma. Actualizando la región: **0,13 ms de CPU (p99 0,22)**. Reconstruyendo la malla entera: 0,29 (p99 0,48). GPU: **0,006 ms** | `t5`; captura `t5-fantasma.png` |
| T6 | **PASS** | A 4 km, de las alturas `int32` al primer fotograma: **0,25 s** (conversión 14 ms, regiones y subida 86 ms). A 8 km: 0,50 s. No incluye generar el valle, que es de la simulación | `t6` |
| T7 | **PASS** | Memoria de vídeo: **149 MB** a 4 km (texturas 107) y **309 MB** a 8 km (texturas 267); ≤ 512. Memoria estática: 64 MB a 4 km y 232 MB a 8 km (incluye la réplica de alturas: 23 y 92 MB) | `t6` |
| T8 | **PASS** | En la vista media a 50x con lluvia, la GPU medida es **1,15 ms (p99 1,23)**; con el agua sumada (5,6) da **6,75 ms ≤ 16,6**. En tormenta sin degradar: 1,00 + 10 = **11,0 ms**; con los escalones 1 a 9: 0,94 + 10 = 10,9. Vista lejos: 1,01 con lluvia y 0,91 en tormenta. Vista cerca: 1,14 y 0,84. CPU del hilo principal con lluvia: propia 0,43 (p99 0,64) + motor 1,42 (p99 2,41) = **1,85 ms (p99 3,05) ≤ 6,1**. Desglose por partes en la tabla de D11 de abajo | `full`, en dos procesos |
| T9 | **FAIL** (ahorro); se puede cambiar en ejecución: **sí** | `mesh_size` y `mesh_lods` de Terrain3D cambian en ejecución sin tirones. Ahorro en la vista media: tamaño 32 → 0,047 ms; tamaño 24 → 0,084; 6 niveles con tamaño 32 → 0,081. En la vista lejos: 0,084, 0,125 y **0,273** como máximo. Todos quedan por debajo de 0,3. Acortar la distancia del camino liso (600 → 300 m) ahorra **0,000**. El ahorro no llega porque el terreno entero cuesta solo 0,4–0,5 ms | `t9`; capturas `l8-media-nivel0.png` / `l8-media-nivel9.png` (el escalón 9 es este) |

### ADR-0018 (instancias)
| # | Veredicto | Cifras | Comando (modo) |
|---|---|---|---|
| I1 | **PASS** (mediana); el p99 de la CPU en la vista media se pasa por 0,09 | Con 10⁵ plantas y bloques de 64 m, la GPU de las plantas es **0,07 cerca, 0,10 media y 0,00 lejos** (≤ 3); fuera del rango de visibilidad no se dibujan. La CPU del motor sube **0,75 / 1,10 / 0,13** sobre el terreno (en total 0,81 / 1,16 / 0,19; **p99 1,59 en la media**). Dato (umbral GPU ≤ 3 y CPU ≤ 1,5): bloques de **32 m** → CPU del motor 3,2 / **5,5** ms (FAIL); bloques de **128 m** → 0,22 / **0,29** ms con la misma GPU. Con 10⁶ plantas y 64 m: GPU 0,52 / 0,60 y CPU 0,75 / 1,06. Con 10⁶ y 128 m: GPU 0,46 / 0,56 y CPU 0,27 / 0,36. Se crean en 88 ms (64 m) o 33 ms (128 m) | `i1`; capturas `i1-1e5-64m-*.png` |
| I2 | **PASS** (con extrapolación) | Un bloque se reconstruye en **39,7 µs (p99 63,5)** con 252 plantas por bloque (10⁶ en 4 km dan 252 por bloque, no ≈ 1.000) → **15,7 bloques por ms en p99** (≥ 2). Con 10⁵ (25 por bloque): 9,3 µs. Por recta, ≈ 1.000 plantas costarían ≈ 130 µs: unos 7 bloques por ms | `i2` |
| I3 | **PASS** (confirma D1) | Con 10⁵ plantas y 23.814 lotes, la CPU del motor es la misma: **1,17 ms con el servidor** frente a 1,18 con nodos en la vista media. La GPU también es igual. Crearlos tarda **0,2 s con el servidor y 134 s con nodos `MultiMeshInstance3D`** | `i3` |
| I4 | **Sí** | La malla con LOD generados baja de **428 triángulos por instancia a 15 m, a 383 a 300 m y a 257 a 2 km** dentro de un `MultiMesh` de 400. El LOD se elige para el lote entero (por su caja), no planta a planta: es el comportamiento del motor, no se midió aparte | `i4` |
| I5 | **PASS** | 5.000 iconos más el contorno de una isla de 1 km² cuestan **0,21 ms en la media** (iconos 0,06 y contorno 0,16, con 1.215 trozos de malla de 16 × 16) y **0,07 ms lejos** (malla de 4 × 4) | `i5`; capturas `i5-iconos-contorno-*.png` |
| I6 | **PASS** | La capa en todo el mapa cuesta **0,14 ms** de GPU (15.625 trozos), con cualquier `k`. Cambiar `k` (F2 en la CPU + subida) tarda **1,6 ms de mediana, 2,6 como máximo**; la primera vez, 4,4 ms con `k` = 2, porque incluye el calentamiento de JIT. Con `k` = 1, subir los 2000 × 2000 cuesta 1,1 ms | `i6`; capturas `i6-capa-k1-lejos.png`, `i6-capa-k8-lejos.png` |
| I7 | **NO VERIFICADO** (necesita el ojo del usuario) | Acercamiento de 900 a 90 m con fundido entre niveles, en 8 capturas, y un árbol que cruza los umbrales, en 6 | `i7`; capturas `i7-acercamiento-*.png`, `i7-umbral-arbol-*.png` |
| I8 | **PASS** (cifras); que la animación se lea: **NO VERIFICADO** | 1.000 colonos: CPU propia **0,14 ms (p99 0,24)** con sombra; GPU **0,06 cerca con sombra**, 0,04 sin ella, 0,05 en la media. En la vista cerca, 30 colonos usan el nivel cerca, 631 el medio y 339 el lejano | `i8`; capturas `i8-colonos-cerca-0..3.png` |
| I9 | **FAIL** (ahorro) | `instance_level_distance_scale` 0,8 ahorra **0,012 cerca, 0,019 media y 0 lejos**; con 0,6 ahorra 0,027 / 0,047. No puede ahorrar 0,6 ms de algo que cuesta 0,1. Lo que sí baja es la CPU del motor (ver L8, escalón 8: −0,35 ms) | `i9`; capturas `i9-media-normal.png` / `i9-media-degradado.png` |

### ADR-0019 (luz)
| # | Veredicto | Cifras | Comando (modo) |
|---|---|---|---|
| L1 | **PASS** | Coste de las sombras con 4 cascadas, 10⁵ plantas y Terrain3D, con el sol girando a 10°/s. Vista cerca: **0,22** (150 m, atlas 2048), 0,31 (150 m, 4096), 0,25 (400 m, 2048), 0,34 (400 m, 4096), 0,24 / 0,37 (1.000 m). Vista media: 0,17–0,27. El peor caso es **0,38 ms** (≤ 2,5). Mezclar cascadas suma 0,11–0,12. Con 2 cascadas y 2048: 0,18–0,19 | `l1`; captura `l1-sombras-media-400m.png` |
| L2 | Dato: **no hay reutilización** | Quieto y girando cuestan lo mismo: 0,233 frente a 0,221 cerca (150 m, 2048) y 0,168 frente a 0,166 en la media. Todas las parejas caen dentro de ±10 % y sin signo fijo. `DirectionalLight3D` no tiene un modo de actualización que congele las cascadas: se dibujan en cada fotograma | `l1` |
| L3 | Dato; **NO VERIFICADO** a la vista | Con la cámara quieta y el sol a 10°/s, la luminancia media cambia **0,007/255** de un fotograma al siguiente (máximo 0,054; p99,9 por píxel 0,7/255); con mezcla de cascadas, 0,009. Con todo quieto, 0. No se mide titileo apreciable. Moviendo la cámara (0,79) y con zum (1,58), el cambio es el esperable | `l3`; capturas `l3-*-0..3.png` (5 casos × 4) |
| L4 | Dato | PCSS (0,5°) cuesta **+0,17 ms cerca y +0,13 media** sobre la sombra dura (0,31 / 0,20). Cerca tuvo un p99 suelto de 4,28 ms | `l1` |
| L5 | **PASS** | Recomendada: cielo por sombreador + ambiente de color + niebla, **0,05 ms**; con filmic, 0,06. Con color de fondo y niebla: 0,03. Con radiancia en tiempo real (sombreador o `ProceduralSkyMaterial`): **0,32**. Reflejo de noche: captura | `l5`; captura `l5-noche-reflejo-agua.png` |
| L6 | **PASS** con tonemap lineal; dato con los demás | Con lineal, la marca conserva su color exacto (`e54033`, diferencia 0) de día, de noche, con lluvia, con niebla densa y con glow, tanto sobre el agua como bajo su superficie. La parte tapada de la marca crítica se dibuja (395 de 841 píxeles: la mitad discontinua esperada). Con **filmic**, el color se desvía 15/255 y con **ACES**, 26/255; el contador no encuentra la parte tapada (0 de 841) porque busca el color exacto. Si se dibuja con otro color, se ve en la captura | `l6`; capturas `l6-marcas-*.png` |
| L7 | **PASS** | 20.000 gotas de lluvia: **0,04 ms** del fotograma entero. Tormenta (40.000): **0,07**. La mitad (10.000): 0,02–0,03. Incluye la simulación de partículas, fuera del viewport | `l7`; captura `l7-lluvia-cerca.png` |
| L8 | **FAIL** (ahorro) | Escalera completa con lluvia en la vista media. GPU del fotograma: 1,16 → 1,17 (1) → 1,16 (2) → 1,13 (3) → 1,11 (4) → 1,12 (5) → 1,11 (6) → **0,95 (7)** → 0,94 (8) → 0,92 (9). **Ahorro total: 0,24 ms**; el escalón 7 (apagar las sombras) da 0,16. En tormenta, los escalones 1, 8 y 9 juntos: 1,00 → 0,94, es decir, **0,06 ms frente a ≥ 1,4**. La CPU del motor sí baja: 1,56 → 0,95 (−0,6 ms; el escalón 8 da −0,35) | `full` (dos procesos) |
| L9 | API **PASS**; histéresis **FAIL** (según el criterio escrito, sin oscilación) | `ViewportGetMeasuredRenderTimeGpu` existe y la llamada cuesta 0,93 µs. **Va 2 fotogramas por detrás**: la carga cambia en el fotograma 182 y la cifra en el 184. **No incluye el cómputo que se registra fuera del viewport**: con un sombreador de cómputo en `_process`, el viewport marca −0,004 ms y la marca propia del fotograma, **+0,046**. Es decir, **no vería el solver del agua**. Política de D6 con el agua sumada (5,6 o 10 ms) y la GPU medida multiplicada por 1, 4 y 6. Con ×1 y ×4 nunca degrada. Con ×6 (≈ 12,7 ms con lluvia y 15,7 en tormenta): al empezar la tormenta sube a 1 → 8 → 9 en 1,7 s; en la lluvia de después vuelve **un escalón cada 3 s (9 → 1 en 21 s)**. Eso son 4 cambios en los últimos 10 s: es recuperación en una sola dirección, no oscilación. El paso de 8 a 1 solo se salta mientras dura la tormenta | `l9` |

### Tabla D11 corregida con lo medido (vista media, 1080p, 60 fps; portátil, sin repetir en el equipo de referencia; greybox)
| Parte | Hipótesis D11, GPU 50x con lluvia / tormenta (ms) | **Medido, GPU 50x con lluvia** | **Medido, GPU tormenta (escalón 0 → 9)** | Hipótesis CPU (ms) | **Medido CPU** |
|---|---|---|---|---|---|
| Agua (solver, humedad y superficie) | 5,6 / 10 | 5,6 sumado (SP-7b) + superficie 0,11 | 10 sumado + 0,11 | — | — |
| Terreno, caminos y acequias | 2 / 1,7 | **0,51** (caminos 0,003–0,02) | 0,41 → 0,42 | 2 | `UpdateMaps` 0,36 (p99 0,57) + 0,01 por trozo en una región; **+0,5 de CPU y +0,6–0,8 de GPU por cada región más** |
| Instancias (plantas, colonos; sin edificios ni montones) | 3 / 2,4 | **0,06** (colonos ≈ 0) | 0,06 → 0,01 | 1,5 | propia 0,14 (colonos) + **motor 1,23** (lotes de plantas) |
| Sombras | 2,5 / 0 | **0,18** | 0 | — | 0,05–0,09 del motor |
| Cielo, niebla y procesado | 1 / 1 | **0,05** (L5) | 0,05 | — | — |
| Clima (lluvia) | 1 / 0,5 | **0,02** | 0,07 → 0,04 | — | — |
| Interfaz, marcas, fantasma y capas | 1 / 1 | **0,12** | 0,14 → 0,18 | 3 | fantasma 0,13 (p99 0,22) |
| Fondo (viewport vacío) | — | 0,08 | 0,08 | — | — |
| `Presentation`, simulación, vista previa | — | — | — | 3 + 0,5 + 0,5 | no modelado (se suma la hipótesis) |
| CPU del motor al dibujar | — | — | — | sin medir | **1,42 (p99 2,41)** con lluvia; 0,96 en tormenta degradada |
| **Suma** | 16,1 / 16,6 | **1,15 + 5,6 = 6,75** (p99 1,23 + 5,6) | **1,00 + 10 = 11,0** (0,94 + 10 con el escalón 9) | 10,5 | **1,85 medido + 4 de hipótesis ≈ 5,9** (p99 ≈ 7,1) |
| **Margen** | 0,5 / 0 | **9,85** | **5,6** | 6,1 | ≈ 10,7 |

Las partes se miden por resta (la escena entera menos la parte). Las restas por debajo de 0,02 ms son ruido: salen restas negativas de −0,02. Con el agua a 1x (4 ms), la suma con lluvia es 5,2 ms. **El agua es el 83 % de la GPU con lluvia y el 91 % en tormenta.**

### GPU mínima (estimación declarada, no medida)
- El fotograma lo decide el **agua**, no el render. En el portátil, el render greybox cuesta ≈ 1,2 ms. Aunque el arte real lo multiplique por 3 o 4 (≈ 4–5 ms), la suma con lluvia sigue por debajo de 11 ms; en tormenta sería ≈ 14–15.
- **Gama media de hace 4 años** (RTX 3060 de escritorio / RX 6600): por proporción publicada, rinde ≈ 0,75–0,9 veces la RTX 4070 Laptop, es decir, tiempos × 1,1–1,33. Con lluvia, el agua pasaría a 6,2–7,5 ms y el render greybox a 1,3–1,5. En tormenta, el agua a 11–13,3 ms y la suma a **12,3–14,8 ms: cabe a 60 fps sin degradar**, con poco margen para el arte real.
- **Mínima razonable que se propone:** una GPU que rinda **≥ 0,75 veces la RTX 4070 Laptop**, del nivel de una RTX 3060 / RX 6600. Por debajo de ≈ 0,6 veces (tiempos × 1,67), el agua sola en tormenta llega a 16,7 ms y la escalera de D6 no tiene de dónde recortar, porque sus 9 escalones ahorran 0,24 ms. Una GTX 1660 (≈ 0,45 veces) no sostendría 60 fps en tormenta. **Sin repetir en el equipo de referencia; la decisión es del usuario (P13).**

### Confirmación o corrección de las decisiones
**ADR-0017**
- **D1 (Terrain3D con sombreador propio): confirmada**, con dos hallazgos de uso de la 1.1.0:
  - Si no hay **ningún** `Terrain3DTextureAsset`, Terrain3D impone su vista de damero sobre el sombreador propio. Hay que añadir un recurso liso, poner `ShowCheckered = false` después de añadirlo y llamar a `Material.Update()`.
  - `SetHeight` no marca la región como editada. Hay que poner `region.Edited = true` antes de `UpdateMaps(.., false)`; si no, el cambio no llega nunca a la pantalla.
- **D3 (subida por trozos con tope de 4): corregir.**
  - La vía es la escritura directa en la `Image` de la región (blit) con una `UpdateMaps` por mapa y fotograma. `SetHeight` píxel a píxel cuesta 1,1 ms por trozo.
  - El tope debería contar **regiones tocadas por fotograma** (≤ 1, o ≤ 2), no trozos. En una región caben 32 trozos en < 1 ms. Cada región de más cuesta ≈ 0,5 ms de CPU y 0,6–0,8 de GPU, porque se vuelve a subir su capa entera.
  - Alternativa sin medir: regiones más pequeñas (256 o 512).
- **D6 (LOD de Terrain3D):** las cifras quedan confirmadas (0,41 ms a 4 km y 0,47 a 8 km). Las costuras esperan la captura.
- **D7 (caminos pintados por campo de distancias): confirmada.** Cuestan 51 MB y 0,025 ms con 50 km. D7-2 no hace falta.
- **D9 (fantasma): confirmada.** Actualizar la región cuesta 0,22 ms de p99.
- **D10 (malla de superposición): confirmada** (I5 e I6).
- **D11: corregir la tabla con las cifras medidas** de arriba.
  - El escalón de degradación del terreno (P15) ahorra ≤ 0,27 ms.
  - Acortar el «camino liso» no ahorra nada.
  - Se recomienda la opción (b) de P15: el terreno no se degrada. Queda como propuesta; la decisión es del usuario.
- **D11, P13:** la GPU mínima sale del agua (ver arriba).

**ADR-0018**
- **D1 (lotes por bloque con `RenderingServer`): confirmada.**
  - Con nodos cuesta la misma CPU al dibujar, pero 670 veces más tiempo crearlos.
  - **El tamaño de bloque importa por la CPU del motor:** 32 m no vale (5,5 ms), 64 m está justo en p99 (1,59), 128 m baja a 0,3 ms con la misma GPU.
  - Propuesta: bloque de **128 m**, o mantener 64 m con margen. Reconstruir un bloque de 128 m costará unas 4 veces más (≈ 0,16–0,5 ms con 10⁶ plantas), así que caben 2 por ms.
- **D2 (LOD de malla dentro del lote): sí funciona** (428 → 257 triángulos por instancia), con el nivel elegido para el lote entero.
- **D7 (iconos), D8 (capas con F2 en la CPU) y D11 (colonos por textura de vértices): confirmadas.**
- **D12 (degradación de instancias): corregir el objetivo.**
  - En GPU ahorra 0,02–0,05 ms, no 0,6.
  - Su efecto útil es en la CPU del motor (−0,35 ms).

**ADR-0019**
- **D3 (cielo por sombreador, ambiente de color): confirmada** (0,05 ms). La radiancia en tiempo real cuesta 0,32 ms.
- **D5 (4 cascadas, 150–600 m): confirmada.** Cuesta ≤ 0,38 ms con atlas 4096 y 1.000 m. No hay reutilización con todo quieto. PCSS cuesta +0,13–0,17 ms.
- **D6 (escalera y política): corregir tres cosas.**
  1. **La medida:** `ViewportGetMeasuredRenderTimeGpu` no ve el cómputo de fuera del viewport (el solver del agua). La política debe leer una marca propia del fotograma entero (`RenderingDevice.CaptureTimestamp` al empezar `_process` → `vp_end`, como hace el prototipo) o sumar el coste medido del agua.
  2. **La escalera no tiene qué recortar en GPU** (0,24 ms en total). Si la GPU mínima se elige con margen para el agua, su papel es de seguridad. En la CPU sí recorta 0,6 ms.
  3. **La subida tras la tormenta va escalón a escalón** (21 s de 9 a 1). Propuesta: al terminar la tormenta, saltar de 8 a 1 igual que al bajar. Y el criterio de «no oscila» debería contar cambios de sentido, no cambios.
- **D7 (marcas que no se degradan y conservan su color): confirmada con tonemap lineal.** Filmic y ACES desplazan el color 15 y 26/255. Si se usa otro tonemap, las marcas deben dibujarse después del procesado.
- **D9 (lluvia anclada a la cámara): confirmada.** 40.000 gotas cuestan 0,07 ms.

### Notas posteriores que se proponen (no se editan los ADR)
- **ADR-0017**
  - Nota en D1 con los dos hallazgos de Terrain3D 1.1.0: el recurso de textura liso y `region.Edited`.
  - D3 reescrito con el tope por regiones y la vía blit.
  - D11 con la tabla medida, que sustituye a la hipótesis.
  - P15 con la opción (b) recomendada.
  - Consecuencias: «el agua decide la GPU mínima».
- **ADR-0018**
  - D1 con el tamaño de bloque, 128 m recomendado [decisión del usuario].
  - D12 con el objetivo en la CPU del motor, no en la GPU.
- **ADR-0019**
  - D6: la fuente de la medida (marca propia del fotograma) y la vuelta 8 → 1 al acabar la tormenta.
  - D7: la condición del tonemap lineal o marcas después del procesado.
- **ADR-0001**
  - Aclarar si este portátil es o no la «máquina de referencia» (ver «Preguntas nuevas»).

### Capturas que necesitan el ojo del usuario
En `prototypes/spike-render/capturas/`:
- **T3 (costuras):** `t3-4km-lejos-costuras.png`, `t3-4km-rasante-costuras.png`, `t3-8km-lejos-costuras.png`, `t3-8km-rasante-costuras.png`
- **I7 (saltos entre niveles):** `i7-acercamiento-0..7-*.png`, `i7-umbral-arbol-0..5.png`
- **I8 (animación de los colonos):** `i8-colonos-cerca-0..3.png`
- **I9 y T9 (si se nota la degradación):** `i9-media-normal.png` / `i9-media-degradado.png`, `l8-media-nivel0.png` / `l8-media-nivel9.png`
- **L3 (titileo):** `l3-<caso>-0..3.png`
- **L5 (reflejo de noche):** `l5-noche-reflejo-agua.png`
- **L6 (marcas con filmic o ACES):** `l6-marcas-*.png`
- **T1 y T4 (comprobación):** `t1-*.png`, `t4-camino-*.png`

## Preguntas nuevas
- `[PREGUNTA]` ADR-0001 (línea 70) llama «máquina de referencia» a este portátil; el encargo de SP-8 dice que no lo es. ¿Cuál vale para D11? Si vale el portátil, las cifras de tiempo de esta ficha dejan de estar «sin repetir».
- `[PREGUNTA]` Tamaño de bloque de las plantas: ¿64 m (actual, CPU p99 1,59) o 128 m (0,3)? → ADR-0018 D1.
- `[PREGUNTA]` ¿El terreno conserva su escalón de degradación (ahorra ≤ 0,27 ms) o se quita (P15 b)?
- `[PREGUNTA]` ¿La GPU mínima se fija en ≥ 0,75 veces la RTX 4070 Laptop (nivel RTX 3060 / RX 6600), según la estimación de arriba? (P13)
- `[PREGUNTA]` ¿Tonemap lineal en el juego, o marcas dibujadas después del procesado?
- `[PREGUNTA: aplicada la recomendada — inclinaciones de las vistas cerca y media]`, `[PREGUNTA: aplicada la recomendada — umbrales en píxeles provisionales]`, `[PREGUNTA: aplicada la recomendada — tiempo máximo: esta sesión]`.

## Pendiente
- Repetir la tanda en el **equipo de referencia** (cuando exista) y con el CSV de `nvidia-smi`, que ya está corregido, para descartar la bajada de reloj.
- Revisión visual del usuario: T3, I7, I8, L3, L5 y L6.
- No medido aquí:
  - el solver del agua dentro del mismo fotograma (se ha sumado);
  - edificios y montones;
  - el arte real;
  - `Presentation` (3 ms de CPU de hipótesis);
  - regiones de Terrain3D de 256 o 512 para el tope de D3;
  - la tormenta con la humedad (ADR-0017 D11, «Sin verificar»).
- Prototipo: las instancias de `RenderingServer` no se liberan al salir, lo que llena el `.log` de avisos de cierre. No afecta a la medida.
