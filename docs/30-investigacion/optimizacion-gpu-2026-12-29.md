---
titulo: Optimización de GPU — terreno tallado, sombras, agua y lo que viene
sistema: transversal
estado: borrador
fecha: 2026-12-29
relacionados: [production/stories/render-del-terreno-y-camara/historia-046-sombras-y-suelo-mas-baratos.md, production/informes/evidencias/optimizacion-gpu/medida-m0-2026-12-29.md, docs/40-decisiones/adr-0017-render-del-terreno.md, docs/40-decisiones/adr-0018-render-de-instancias.md, docs/40-decisiones/adr-0019-luz-sombras-y-entorno.md, docs/30-investigacion/spike-render.md, docs/30-investigacion/zanjas-estrechas-2026-12-29.md, prototypes/spike-suavizado-terrain3d/INFORME.md, prototypes/aspecto-acequia/INFORME.md, production/stories/obras-hidraulicas/historia-017a-hueco-de-gpu-para-la-acequia.md, production/informes/evidencias/obras-hidraulicas-017a/sombras-del-terreno-2026-12-29.md, production/epics/luz-y-entorno.md, docs/10-sistemas/ecologia/vegetacion/especificacion.md]
origen: encargo de la sesión principal tras subir el usuario el límite del terreno a 2,5 ms (nota del 2026-12-29 de ADR-0017)
---

# Optimización de GPU: que todo quepa conservando las sombras

Etiquetas: **[medido]** en un spike o historia del proyecto; **[código]** leído hoy; **[doc]** comprobado hoy en la documentación oficial (URL en §8); **[cálculo]** resta o cuenta hecha aquí; **[análisis]** razonamiento propio sin medir. No se ha ejecutado nada para este informe: **todo ahorro es una estimación hasta que lo confirme su medida**.

## 1. Respuesta corta

- **La mitad del terreno son sombras.** En la peor vista del valle (1,95 ms), quitar las sombras del sol deja 0,98 ms **[medido]**. El tallado en la pasada de color cuesta unos 0,05 ms; lo caro es repetirlo dentro de los mapas de sombra (≈ 0,58 ms) **[cálculo; el cruce exacto no está medido]**.
- **Las sombras se pueden conservar y abaratar a la vez** cambiando *quién* las calcula: la sombra propia de la zanja, con un segundo rayo corto hacia el sol en la pasada de color; la de los montes, con un **mapa de horizonte** (una textura: «desde aquí, a qué altura está el horizonte en cada dirección»), que además llega a todo el valle y no solo a 100 m; las cascadas del motor quedan para edificios, árboles y colonos.
- **Ese mismo mapa de horizonte es el que necesita la ecología.** La simulación no puede leer la GPU; calcula el horizonte en CPU con enteros, saca de él las horas de sol de cada celda y lo publica a la vista. Una cuenta, dos usos: lo que el jugador ve en sombra es lo que la planta nota.
- **Hay ahorros baratos y sin riesgo antes de eso** (rayo más corto en las sombras, saltarse el material blanco, hierba con menos lecturas): estimo de 0,3 a 0,6 ms.
- **Aviso:** los 2,5 ms se miden hoy con una textura de suelo blanca y sin edificios. Las texturas por sustrato y lo que tape al terreno lo encarecerán (§3.4).

### Estado al 2026-12-29, tras M0 y la historia 046 [medido]
**S4 y C1 están aplicadas y la peor vista baja de 1,84 a 1,04 ms** (meta del paso 2: ≤ 1,5), sin acequias. Las secciones 2 a 6 conservan el análisis previo, con las cifras de antes. Medidas: [M0](../../production/informes/evidencias/optimizacion-gpu/medida-m0-2026-12-29.md) y [046](../../production/stories/render-del-terreno-y-camara/historia-046-sombras-y-suelo-mas-baratos.md).

| ms de GPU | 150 m sin zanjas | 150 m con zanjas | Junto al cruce | Rasante | Río a 30 m |
|---|---|---|---|---|---|
| Antes | 1,283 | 1,412 | 1,837 | 1,568 | 1,303 |
| Solo S4 (4 cascadas, atlas 2048) | 1,257 | 1,316 | 1,387 | 1,273 | 1,118 |
| Solo C1 | 0,932 | 0,989 | 1,572 | 1,326 | 0,984 |
| **S4 + C1 (el juego hoy)** | **0,903** | **0,948** | **1,037** | **1,029** | **0,851** |

- Con los 0,48 ms del prototipo de acequias serían ≈ 1,52 **[cálculo, sin medir]**; la meta del paso 3 es ≤ 2,0.
- C1 es temporal: lo que ahorra vuelve con la primera textura real. `PlainGroundTests` falla ese día.
- S1 queda aparcada: no llegó a su criterio en M0.

## 2. Presupuestos y equipos

| Parte | Presupuesto (ms de GPU) | Medido | Fuente |
|---|---|---|---|
| Agua (solver, humedad y superficie) | 5,6 con lluvia / 10 en tormenta; escala con el fps objetivo (R16) | 5,6 + 0,11 de superficie (greybox) | ADR-0017 D11, ADR-0001 D14 |
| **Terreno, caminos y acequias** | **2,5** (desde 2026-12-29; antes 2) | SP-8: 0,51. **Valle hoy: 1,37 a 1,95**; con acequias, 1,95 + 0,48 = 2,43 (suma de dos escenas distintas) | ADR-0017, nota del 2026-12-29; 017a |
| Instancias (plantas, colonos, edificios, montones) | 3 (hipótesis U4) | 0,06 (greybox, sin edificios) | ADR-0017 D11, ADR-0018 |
| Sombras | 2,5 de techo | 0,18; peor caso 0,38 (1.000 m, atlas 4096, sin tallado) | ADR-0019 D5 |
| Cielo, niebla y procesado · Clima · Interfaz, marcas y capas | 1 · 1 · 1 | 0,05 · 0,02 · 0,12 | ADR-0017 D11 |
| Fantasma | 0,3 | 0,006 | ADR-0017 D9 |
| **Suma (hipótesis U4)** | **16,1 de 16,6** | 6,75 con lluvia, 11,0 en tormenta (greybox, SP-8) | ADR-0017 D11 |

| Equipo | GPU | fps objetivo | Estado |
|---|---|---|---|
| Referencia (provisional, R3) | RTX 4070 Laptop (1,0×) | 60 en todo | El único en el que se ha medido |
| Recomendada | RTX 3060 de escritorio / RX 6600 (≈ 0,75–0,9×) | 60; tormenta a 50x, hasta 30 | Sin medir |
| **Mínima (R10)** | **nivel GTX 1660 (≈ 0,45×)** | **≥ 30 en todo** | Sin medir. 2,5 ms de terreno serían ≈ 5,6 ms **[cálculo]** |

**Hueco de contabilidad `[PREGUNTA 1]`:** el terreno se mide como «fotograma menos fotograma vacío», así que su cifra **incluye** dibujarse en los mapas de sombra y recibirlas; pero D11 tiene además una fila «Sombras» de 2,5 ms. Hoy la sombra del terreno se carga al terreno y la fila de sombras está casi vacía. No lo uso para «hacer caber» nada; hay que decidir dónde cuenta.

**Estado del motor en el juego [código]:** `Valley.tscn` enciende la sombra del sol sin más ajustes: 4 cascadas, 100 m, mezcla apagada (valores por defecto **[doc]**). La distancia ligada a la cámara (150–600 m, ADR-0019 D5) no está hecha (épica `luz-y-entorno`, LE3). `project.godot` tiene **apagada la pasada previa de profundidad** (`driver/depth_prepass/enable=false`): con ella, el tallado no daba la misma profundidad en las dos pasadas y quedaban píxeles sin dibujar (suavizado 006).

## 3. Dónde se va el tiempo

### 3.1 Valle, después de 017a (RTX 4070 Laptop, 1080p; restas sobre la tabla de la 017a)

| Parte | Junto al cruce (1,950) | 150 m sin zanjas (1,367) | Cómo sale |
|---|---|---|---|
| Sombras del sol, todo (dibujar el terreno en 4 cascadas y recibirlas) | **0,97 (50 %)** | 0,27 (20 %) | Todo − «sin sombras» **[medido]** |
| — de ello, por el tallado que escribe profundidad | ≈ 0,58 | 0 | Todo − «sin escribir `DEPTH`» **[cálculo]** |
| Tallado en la pasada de color | ≈ 0,05 | 0 | (Todo − «sin tallado») − lo anterior **[cálculo]** |
| Hierba | 0,10 | 0,19 | Todo − «sin hierba» **[medido]** |
| Caminos | 0,05 | 0,04 | Todo − «sin caminos» **[medido]** |
| Resto del sombreador (alturas, normales, color y material de Terrain3D) | ≈ 0,78 | ≈ 0,87 | Lo que queda **[cálculo]** |

Límites: las restas no son aditivas (apagar una parte cambia lo que cuestan las otras). **Atribuir los 0,58 ms a los mapas de sombra es mi lectura, no una medida**: sin `DEPTH`, el controlador deja la pasada de sombras sin sombreador de píxel, y no hay pasada previa que explique otra cosa; pero falta el cruce «sin sombras × sin `DEPTH` × sin tallado». En el spike (con otra escena y, entonces, con pasada previa) quitar el tallado de las sombras ahorraba solo 0,2 ms de 0,6. Por eso la primera acción es medir (M0, §4).

### 3.2 Por qué [código]
- **Escribir `DEPTH` obliga a ejecutar el sombreador en cada mapa de sombra.** Con 4 cascadas, una zanja cercana se recorre con el rayo hasta cuatro veces más, en texels de sombra (más densos que los píxeles de pantalla cerca de la cámara). El rayo de sombra va con la inclinación del sol (29°), más rasante que la cámara: más pasos.
- **Cada lectura del campo son 5 lecturas de textura** (índice + 4 esquinas, interpoladas a mano); un rayo son hasta `dug_ray_steps_max` lecturas más 6 bisecciones, y la normal de pared, 4 más. La acequia pide 64 pasos de 0,1 m (hoy 1 m): más del doble por píxel.
- **El material de Terrain3D se calcula entero aunque la textura es blanca de 16 × 16** (`Terrain3DView.ApplyPlainMaterial`): hasta 8 `textureGrad` con rotaciones, `exp2` y `log2` por píxel para multiplicar por 1.
- **Normales:** 12 lecturas de altura y 4 `normalize` por píxel cercano. **Hierba:** 9 lecturas por píxel y 45 de lejos, más 5 ruidos de 4 hashes.
- **Lámina de agua:** en el talud de una zanja, `dug_level` puede encadenar unas 20 lecturas del campo (≈ 100 de textura) por píxel. Su coste en el valle **no está medido aparte** (SP-8: 0,11; spike: +0,09).

### 3.3 Lo que falta por entrar
Acequias cada 0,25 m (+0,48 ms **[medido en el prototipo, sin Terrain3D]**), sombras a más de 100 m y con sol móvil (con sol a 5° cambia un 20 % de la pantalla **[medido]**), texturas reales, hierba en 3D, árboles, edificios y colonos.

### 3.4 Dos riesgos que hoy no se ven
1. **Texturas por sustrato.** Cuando la textura deje de ser blanca, el material cuesta de verdad (SP-8 estimó ×3–4 para el render con arte real). Los 2,5 ms no lo incluyen.
2. **Terreno tapado.** Un sombreador que escribe `DEPTH` pierde el descarte temprano por profundidad, y la documentación de sombreadores de 4.7 no ofrece profundidad conservadora **[doc]**. Con la pasada previa apagada, cada píxel de terreno bajo un edificio o un árbol pagará el sombreador entero. Hoy no hay nada que lo tape: coste 0 **[medido: «sin `DEPTH`» no ahorra a 150 m]**.

## 4. Técnicas

Esfuerzo en historias de ≤ 6 archivos. «Criterio» es el umbral que se fija **antes** de medir; la vista de referencia es «junto al cruce» del valle (1,95 ms) salvo que se diga otra.

### 4.1 Sombras

| Id | Técnica | Ahorro estimado y base | Riesgo | Qué se ve distinto | Historias | Medida y criterio |
|---|---|---|---|---|---|---|
| **M0** | **Medir el reparto**: cruces sin sombras × sin tallado × sin `DEPTH`; 2 cascadas, ortogonal y atlas 2048; lámina aparte; número de pasos del rayo por pasada | 0: es la base de todo lo demás | Ninguno | Nada | 1 (medidor de `DugTrial` y nodo temporal del valle) | Sin criterio: tabla. Máquina sin otra compilación |
| **S1** | **Rayo barato en la pasada de sombras**: tolerancia y paso según el tamaño del texel de la cascada, sin bisecciones (lo absorbe el sesgo), y sin rayo donde el texel es mayor que una fracción del hondo | 0,2–0,3 ms (30–50 % de los 0,58) **[análisis]** | Bajo. La sombra de la zanja puede moverse menos de un texel | Bordes de sombra dentro de la zanja, a nivel de subpíxel | 1 (1 archivo) | ≥ 0,15 ms menos y ≤ 0,5 % de píxeles con más de 8 niveles de cambio en las 11 capturas de `DugTrial` y las de sombra del 2026-12-29 |
| **S2** | **Sombra propia de la zanja por rayo hacia el sol en la pasada de color**; en los mapas de sombra la zanja no se talla (hueco con `discard`, sin rayo) | Hasta 0,58 − ≈ 0,05–0,1 del segundo rayo ≈ **0,45–0,5 ms**; más con acequias **[análisis]** | **Medio-alto.** Meter un factor de sombra propio en la luz del motor pide una función `light()` propia (la doc no dice de forma explícita que sustituya a la luz por defecto: **sin verificar**) o mover `LIGHT_VERTEX` **[doc]**, que solo da sombra de sí o no. Muro y agua dentro de la zanja dejan de recibir la sombra del talud salvo que usen la misma función | Sombra de la zanja más nítida (resolución de pantalla); posible cambio de tono si `light()` no iguala la luz por defecto | Spike + 2 | Dentro del spike SH (§4.4) |
| **S3** | **Mapa de horizonte para los montes** y el terreno deja de dibujarse en las cascadas (`cast_shadows` apagado **[doc]**): textura por capas de acimut, a 4–8 m, que el terreno y los objetos consultan con 2 lecturas | Apagar la proyección: **−0,59 ms** (1,95 → 1,36 **[medido, 017a]**). Consulta: +0,02–0,05 **[análisis; el campo de caminos mide 0,013–0,025]**. Con S2, el terreno casi no paga sombras | **Medio.** Mismo problema de inyección que S2. Bordes de sombra blandos, del ancho de una celda; el relieve pequeño de cerca (un dique de 2 m) sale difuso. CPU y memoria (4–8 MB **[cálculo]**) | **Los montes dan sombra en todo el valle** (hoy, a 100 m). Bordes más suaves. Con sol rasante, sombras largas correctas | Spike + 4 (cálculo, publicación y subida, sombreador del terreno, inclusión para objetos) | Spike SH |
| **S4** | **Ajustes de cascadas**: 2 cascadas, atlas 2048, distancia ligada a la cámara (ya decidida, D5) | SP-8: 4 cascadas 0,17–0,37; 2 con 2048, 0,18–0,19 **[medido, sin tallado]**. Con tallado, 4× menos texels ≈ −50–70 % de su parte **[análisis]** | Bajo: son datos y ya es el escalón 4 de la escalera | Sombras cercanas menos nítidas | 1 (datos de presentación; hoy son los valores por defecto del motor) | En M0. Decide el usuario con dos capturas |
| S5 | Terreno con sombreador o malla aparte solo para sombras | — | Terrain3D 1.1 tiene un solo material y, de sombras, solo `cast_shadows` **[doc]**: haría falta duplicar la malla (`SHADOWS_ONLY` existe **[doc]**), y sin tallado dentro de ella la zanja queda a oscuras (descartado en el spike) | — | — | **Descartada** como solución sola: S2 + S3 dan lo mismo sin duplicar el terreno |
| S6 | Reutilizar los mapas de sombra entre fotogramas | — | No hay API en 4.7 **[doc]**; SP-8 L2 midió que quieto cuesta lo mismo | — | — | **Descartada** |

### 4.2 Pasada de color del terreno

| Id | Técnica | Ahorro estimado y base | Riesgo | Qué se ve distinto | Historias | Medida y criterio |
|---|---|---|---|---|---|---|
| **C1** | **Atajo del material blanco**: mientras haya una sola textura blanca, no acumular materiales (color = mapa de color; normal y rugosidad, sus constantes) | 0,15–0,3 de los ≈ 0,78 **[análisis; no hay interruptor medido]** | Bajo, pero **temporal**: vuelve al llegar las texturas por sustrato (§3.4) | Nada si se copian bien las constantes | 1 | Interruptor «sin material» en M0. Se aplica si ahorra ≥ 0,1 ms y las capturas tienen 0 píxeles distintos |
| **C2** | **Campo con filtro del hardware**: `RG16F`, fondo relativo a una base por tesela (un `half` a 53 m de cota solo afina 3 cm **[cálculo]**), pendiente guardada: de 5 lecturas a 2 por muestra y la mitad de memoria (acequia: 1,28 → 0,64 MB/ha) | 30–40 % del coste del rayo en todas las pasadas (≈ 0,2 ms hoy; más con acequias) **[análisis]** | Medio: toca el formato del campo (terreno, lámina y cinta lo comparten); el filtro pondera con 8 bits | Cambios de milímetros en bordes: no dará 0 píxeles | 2 | ≥ 0,15 ms; borde ≤ 0,02 m de desvío (K2 del spike de suavizado) |
| **C3** | **Tallado según la distancia**: tolerancia de llegada proporcional al píxel (hoy 1 cm fijo; a 150 m un píxel son ≈ 15 cm), tope de pasos por distancia y, más lejos, pintado sin rayo ni profundidad | Hoy ≈ 0 (el rayo de color cuesta 0,05); con acequias, 0,1–0,2 de los 0,48 **[análisis]** | Bajo. Encaja en la 017j («la acequia de lejos») | Lejos, la zanja sin paralaje (ya no se aprecia) | Dentro de 017e y 017j | En 017e: acequias ≤ +0,35 ms en vez de +0,48 |
| **C4** | **Hierba con menos lecturas**: fuerza ya convertida al subir, filtro del hardware (4 lecturas en vez de 9) y niveles reducidos para lejos (en vez de 45) | 0,05–0,1 de 0,10–0,19 **[análisis sobre coste medido]** | Bajo-medio: los niveles reducidos se rehacen en cada subida diaria | Redondeos de 1–2 niveles | 2 | ≥ 0,05 ms a 150 m; ≤ 0,5 % de píxeles con más de 8 niveles |
| C5 | Normales precalculadas en textura (subidas con las alturas) | 0,05–0,15 **[análisis]** | Medio: más CPU por subida, 8 MB a 4 km | Hasta 1 nivel | 2 | ≥ 0,1 ms y la subida sigue ≤ 2 ms (D3) |
| C6 | Ruido de hierba y caminos desde textura | ≤ 0,05 **[análisis]** | El dibujo cambia: lo aprueba el usuario | Otro patrón de matas | 1 | No se hace salvo que M0 diga que el ruido pesa |
| C7 | Dos variantes del sombreador (sin tallado ni `DEPTH` hasta la primera tesela) | Hoy 0 **[medido]**. Valdrá cuando algo tape el terreno (§3.4) | Bajo | Nada | 1 | Medir con la primera escena con edificios: terreno tapado ≥ 0,2 ms |
| C8 | Malla de tapa: tallar solo en trozos con zanja, con otro material | Recupera el descarte temprano fuera de las zanjas | **Alto**: Terrain3D usa un material para todo; la tapa pide agujeros (de casilla entera, y cambian con el nivel de detalle) o `discard` con rendijas, y duplica el sombreado del suelo | Riesgo de costuras | ≥ 4 | **No se propone** salvo que C7 demuestre el coste y no baste |
| C9 | Geometría real cerca y por píxel lejos | — | La teselación existe (`tessellation_level` **[doc]**) pero el spike la descartó: dientes a 0,5 y 0,25 m y malla incompleta. La pieza aparte (opción B) deja huecos en las uniones | — | — | **Descartada** (T9 y AA10) |

### 4.3 Fotograma entero y lo que viene

| Id | Técnica | Ahorro estimado y base | Riesgo | Qué se ve distinto | Historias | Medida y criterio |
|---|---|---|---|---|---|---|
| **F1** | **Escala de resolución 3D** del motor: bilineal, FSR 1.0 y FSR 2.2, en Forward+ **[doc]**; como opción del jugador y escalón de la escalera | Las pasadas de color van con los píxeles: a 0,77 de escala, ≈ −40 % (≈ 0,4 ms del terreno en la referencia, ≈ 0,9 en la mínima) **[cálculo]**. Las sombras no bajan | Medio: la doc avisa de que FSR 2 puede no compensar en GPU lentas; las marcas del mundo se escalan con el 3D (TR-luz-004). La escalera de ADR-0019 D6 no tiene este escalón: nota al ADR | Imagen menos nítida | 1–2 | En la GPU mínima, que no existe (LE14): ≥ 30 fps en tormenta |
| F2 | Sombreado de tasa variable (VRS) con textura: menos precisión en la franja lejana | La doc da +10 % de fps a 1080p con su ejemplo; aquí ≤ 0,1–0,2 ms **[análisis]** | Solo NVIDIA Turing o más nueva (incluye GTX 16xx), AMD RDNA2 e Intel Arc **[doc]**. Zanjas y caminos son dibujo por píxel, no geometría: sus bordes sí se degradan | Bordes a bloques lejos | 1 | Último recurso: solo si la mínima no llega tras F1 |
| **F3** | **Lámina de agua**: medirla sola; después, no rasterizar triángulos sin agua y acortar la búsqueda del nivel en el talud | Desconocido hasta M0 | Bajo | Nada | 0–2 | Si en M0 pasa de 0,2 ms junto al cruce |
| F4 | Instancias (hierba 3D, árboles, edificios, colonos) | Ya decidido en ADR-0018 (lotes, niveles, sombra solo en el nivel cercano). El motor da `shadow_caster_mask`, `visibility_range_*` y `SHADOWS_ONLY` **[doc]** para mallas de sombra simples | Entran en las cascadas que S2 + S3 dejan libres | — | Las de su épica | Presupuestos de D11 (3 y 2,5 ms) |
| F5 | Solver del agua | Es el 83 % de la GPU con lluvia; fuera de este encargo. En la mínima, el margen real está ahí (ADR-0017 D11) | — | — | — | — |

### 4.4 Spike SH — «sombras sin cascadas del terreno» (S2 + S3), criterios fijados antes
- **K1** `light()` propia iguala la luz por defecto en suelo sin sombra: ≤ 2 niveles de 255 en las vistas del valle. Si no, se prueba `LIGHT_VERTEX`.
- **K2** Terreno junto al cruce **≤ 1,2 ms** con la zanja dándose sombra y los montes sombreando hasta 2 km (hoy 1,95 y 100 m).
- **K3** Mapa de horizonte de 4 km: ≤ 2 s al cargar y ≤ 2 ms por fotograma al rehacer lo que toca una obra (D3); resultado idéntico en dos ejecuciones.
- **K4** Capturas con sol a 5° y a 29° en las mismas cámaras del 2026-12-29, junto a las de hoy: las juzga el usuario (bordes blandos, dique de 2 m, muro dentro de la zanja).
- **K5** La insolación en CPU y la sombra dibujada coinciden: en una rejilla de puntos, ≥ 98 % de acuerdo «sol o sombra» fuera de una franja de una celda.
Si K1 falla por las dos vías, S2 y S3 caen y quedan S1 y S4.

## 5. Lo que la ecología necesita de la sombra

**Hoy [especificación de vegetación, F3 y F7]:** la sombra de la simulación es solo la de las copas más altas sobre **su propia celda**; no hay sol, ni dirección, ni relieve. Hidrología la usa para reducir la evaporación (F4). La visión habla de «umbrías». Que el relieve y la hora den sombra a las plantas es **diseño nuevo** `[PREGUNTA 3]`: lo decide el usuario y lo redacta `systems-designer` por `/propagate-design-change`; aquí solo digo cómo se calcularía.

**Cómo lo calcularía la simulación [análisis]:**
1. **Horizonte por celda y por sector de acimut**, en enteros (ADR-0004), desde las alturas de la rejilla: para cada sector del arco solar, el ángulo más alto del terreno en esa dirección hasta un alcance fijado en `data/`. Resolución gruesa (por ejemplo 8 m) y 16–24 sectores.
2. **Insolación** = fracción del recorrido del sol de la estación (tabla en `data/`) en la que el sol está por encima del horizonte de la celda. Una capa de un byte por celda, recalculada al cierre del día solo donde una obra cambió el relieve. Es dato derivado: no hace falta guardarlo, pero entra en el hash a través de lo que hace crecer.
3. **Coste [cálculo]:** 4 km a 8 m son 250.000 celdas; con 16 sectores y 500 m de alcance, ≈ 250 M de comparaciones por fuerza bruta (del orden de 1 s, una vez). A 2 m son ≈ 16.000 M: haría falta un barrido por líneas o una pirámide de máximos. Lo mide K3.
4. **Copas y edificios** podrían sumarse a la altura que tapa (un chopo daría sombra a la celda de al lado según la hora). Es más diseño `[PREGUNTA 3]`.

**Qué comparte con el render:** el mapa de horizonte. La simulación lo publica como una capa más de la réplica (ADR-0010) y la vista lo sube como textura para S3. No hay dos cálculos que puedan discrepar, y la GPU no decide nada.
**Qué es solo del render:** la sombra propia de zanjas y acequias (0,25 m: a la ecología no le hace falta), las cascadas de objetos y el suavizado de bordes.
**Determinismo:** el render se compara con la referencia de CPU por tolerancia (K5), nunca al revés.

## 6. Plan ordenado

| Orden | Qué | Por qué ahí | Meta |
|---|---|---|---|
| 1 | **M0: hecha** | Sin ella, S1, S2 y C1 son apuestas | Tabla de reparto |
| 2 | **C1 y S4: hechas** (render 046). S1, aparcada tras M0 | Riesgo bajo, sin decisiones de arquitectura | Peor vista **≤ 1,5 ms** antes de acequias: **1,04 medido** |
| 3 | **017e con C3** | La acequia entra con el rayo ya abaratado | Con acequias **≤ 2,0 ms** |
| 4 | **Spike SH** (S2 + S3), en paralelo con 2 y 3: no toca `src/` | Es el único que da sombras de montes a distancia; alimenta también la decisión de ecología | K1–K5 |
| 5 | Nota a ADR-0019 D5 y ADR-0017 (y ADR de insolación si se aprueba el diseño), con el spike | D5 rechazó «sombras del terreno por altura en el sombreador» (alternativa 4): cambiarlo es decisión del usuario | Aprobación |
| 6 | C2, C4 y, si M0 lo pide, F3 y C5 | Ahorros medios, cambian la imagen en redondeos | Peor vista con acequias **≤ 1,6 ms** |
| 7 | C7 y F1 cuando haya edificios y una GPU mínima; F2 solo si aún no llega | No se pueden medir hoy | ≥ 30 fps en la mínima |

Si todo se cumple **[análisis]**: 1,95 → ≈ 1,0–1,2 ms en la peor vista y ≈ 1,5 con acequias, con sombras de zanja y de montes, y un 40 % del límite libre para las texturas reales.

## 7. Preguntas abiertas
1. `[PREGUNTA 1]` ¿Dónde cuenta la sombra del terreno: en los 2,5 ms del terreno (como se mide hoy) o en los 2,5 ms de «Sombras»? Recomendada: en el terreno, hasta que el spike SH diga cuánto queda.
2. `[PREGUNTA 2]` ¿Se hace el spike SH (S2 + S3)? Cambia una alternativa rechazada de ADR-0019 D5. Recomendada: sí.
3. `[PREGUNTA 3]` Insolación en la ecología: (a) solo copas en su celda, como hoy; (b) más el relieve, con el mapa de horizonte; (c) más copas y edificios proyectados. Recomendada: (b), que es lo que comparte datos con S3.
4. `[PREGUNTA 4]` ¿Vale C1 sabiendo que es temporal y que las texturas por sustrato devolverán ese coste? Resuelta: C1 está aplicada. Queda `[PREGUNTA: aplicada la recomendada: se aceptan hasta 6 píxeles distintos en 1 nivel, en vez de los 0 del criterio]`.
5. `[PREGUNTA 5]` ¿Entra la escala de resolución (F1) como opción del jugador y escalón de la escalera de ADR-0019 D6?
6. `[PREGUNTA 6]` Equipo para medir la GPU mínima (LE14): sin él, todo lo de la mínima sigue siendo proporción publicada.

## 8. Fuentes comprobadas hoy (documentación oficial, Godot 4.7 y Terrain3D 1.1)
- Sombreador espacial (`DEPTH`, `LIGHT_VERTEX`, `IN_SHADOW_PASS`, `AO_LIGHT_AFFECT`, `light()`, modos de render; sin profundidad conservadora; el búfer de plantilla, experimental): https://docs.godotengine.org/en/4.7/tutorials/shaders/shader_reference/spatial_shader.html
- Variables de `fragment()` a `light()`: https://docs.godotengine.org/en/4.7/tutorials/shaders/shader_reference/shading_language.html
- `DirectionalLight3D` (100 m, 4 cascadas, cortes 0,1/0,2/0,5; sin caché): https://docs.godotengine.org/en/4.7/classes/class_directionallight3d.html
- `Light3D.shadow_caster_mask`: https://docs.godotengine.org/en/4.7/classes/class_light3d.html
- `GeometryInstance3D` (`SHADOWS_ONLY`, `visibility_range_*`): https://docs.godotengine.org/en/4.7/classes/class_geometryinstance3d.html
- Escala de resolución (bilineal, FSR 1.0, FSR 2.2): https://docs.godotengine.org/en/4.7/tutorials/3d/resolution_scaling.html
- VRS (modos, GPU compatibles, +10,7 % a 1080p en su ejemplo): https://docs.godotengine.org/en/4.7/tutorials/3d/variable_rate_shading.html
- Terrain3D (`cast_shadows`, `mesh_lods`, `mesh_size`, `tessellation_level`; nada propio para sombras): https://terrain3d.readthedocs.io/en/stable/api/class_terrain3d.html
- Terrain3D, consejos (sombreador mínimo, `get_height_maps_rid()` para otros sombreadores): https://terrain3d.readthedocs.io/en/stable/docs/tips.html

**Sin verificar:** que `light()` sustituya del todo a la luz por defecto y con qué coste; que un uniforme global pueda ser `sampler2DArray`; el tamaño por defecto del atlas de sombras direccionales (ADR-0019 cita 2048 y 4096 medidos); filtro lineal de `RG32F` en la GPU mínima; todo lo relativo a la GPU mínima.

## Decisiones del usuario (2026-12-29)
- **Sombras:** medir, hacer las mejoras baratas y, a la vez, el spike de sombras del terreno sin cascadas.
- **Ecología (fuera del MVP):** dan sombra a las plantas el relieve, los árboles y los edificios, proyectada según la posición del sol (opción B). La calcula la simulación; el diseño lo escribirá la especificación que toque.
- **Cascadas (S4):** 4 cascadas con atlas 2048. Aplicada en la historia 046.
