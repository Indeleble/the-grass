---
titulo: ADR-0017 — Render del terreno y de sus ediciones
sistema: transversal
estado: aprobado
fecha: 2026-12-07
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/rendimiento.md, docs/20-arquitectura/revision-arquitectura-2026-12-02.md, docs/30-investigacion/spike-terreno-agua-caminos.md, docs/30-investigacion/spike-render.md, production/informes/decisiones-2026-12-07.md, prototypes/geometria-uniones/README.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/10-sistemas/produccion/mineria/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md, docs/10-sistemas/interfaz/camara-y-controles/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0016-geometria-compartida.md, docs/40-decisiones/adr-0018-render-de-instancias.md, docs/40-decisiones/adr-0019-luz-sombras-y-entorno.md, docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md]
sustituye:
---

# ADR-0017 — Render del terreno y de sus ediciones

**Aprobado por el usuario el 2026-12-07**, junto con ADR-0014, 0015, 0018, 0019 y 0028. Las recomendadas aplicadas quedan marcadas «asumida por el usuario al aprobar (2026-12-07)». Las notas de corrección siguientes son historial.

**Corregido el 2026-12-06 (`sesion/corregir-adr`)** tras la revisión de arquitectura independiente ([`revision-arquitectura-2026-12-06.md`](../20-arquitectura/revision-arquitectura-2026-12-06.md): I2, I4 y G2) y las decisiones del usuario del mismo día (novena ronda de `production/informes/decisiones-2026-12-05.md`): **U4**, la tabla del fotograma de D11 se corrige con las cifras reales; **U7**, SP-8 se hace antes de aprobar ADR-0017, ADR-0018 y ADR-0019, que se aprueban juntos. Lo decidido va marcado «decidido por el usuario, 2026-12-06»; lo demás quedaba como recomendada aplicada, a la espera de la aprobación.

**Corregido el 2026-12-07 (`sesion/corregir-adr-spikes`)** con los resultados de SP-8 ([`spike-render.md`](../30-investigacion/spike-render.md), parcial) y las decisiones del usuario de la ronda 11 ([`decisiones-2026-12-07.md`](../../production/informes/decisiones-2026-12-07.md): R3, R5 y R6), marcadas «decidido por el usuario, 2026-12-07 (R#)». Cambian D1 (dos hallazgos de Terrain3D), D3 (tope por regiones y escritura directa en la imagen), D11 (tabla medida, escalón del terreno conservado y GPU mínima) y lo que de ellos depende.
## Resumen
El valle (4 km en el MVP, hasta 8 km) tiene que verse entero, cambiar cuando la simulación lo edita (terraformación, tajos, caminos, acequias) y mostrar antes del clic lo que se va a construir. Se propone dibujar el terreno con Terrain3D detrás de una interfaz propia `ITerrainView` en `Game`, subir las ediciones escribiendo en la imagen de cada región con tope de regiones tocadas por fotograma, pintar los caminos en el propio terreno con el campo de distancias del enfoque C y dibujar el fantasma como malla dinámica a partir de los polígonos de ADR-0016. En los puntos con alternativa razonable, la recomendada quedó asumida al aprobar. SP-8 midió el render (parcial): el terreno cuesta ≈ 0,5 ms de GPU y el fotograma lo decide el agua.

## Fecha de la decisión
2026-12-07, aprobado por el usuario (borrador del 2026-12-06, corregido el 2026-12-07).

## Última verificación
2026-12-06: contrastado con los ADR 0001, 0008, 0010, 0011, 0016 y 0020 aprobados, con el spike `spike-terreno-agua-caminos` (parte B) y con la documentación de Godot 4.7 por Context7 (lo que se pudo; ver «Compatibilidad con el motor»). 2026-12-07: contrastado con SP-8 (Terrain3D 1.1.0 en Godot 4.7.2 mono, medido en el portátil) y con las decisiones R3, R5 y R6.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-render-001 | Terreno: Terrain3D o sistema propio; LOD por trozos sin costuras con la inclinación de F7; instanciado de plantas; LOD del valle entero hasta `distancia_max_m` sin saltos, con planos de recorte y niebla | D1 (motor del terreno), D2 (contrato), D6 (LOD, recorte, niebla y relleno). El instanciado de plantas es de ADR-0018. LOD a 8 km y actualización visual medidos en SP-8; **las costuras esperan la revisión de las capturas** |
| TR-render-003 | Presupuesto del fotograma repartido entre agua, terreno, vegetación, edificios, sombras e interfaz | D11: reparto medido en SP-8 (con el agua de SP-7b sumada), con columna de tormenta y CPU; GPU mínima con 30 fps aceptables (R6), modelo confirmado (R10). **Parcial** hasta medirlo: la GPU mínima es una estimación |
| TR-terra-001 | Coste de enviar al render cada tramo terminado (datos, malla, colisión); agrupar por zona y fotograma; tope por fotograma | D3 (subida por trozos y tope), D4 (colisión). Cierra el resto que dejó ADR-0010 D4 |
| TR-cam-004 | Malla del camino: actualización localizada, uniones y LOD | D7 |
| TR-min-007 | Render de las ediciones de terreno por tajo y de los montones | D3 (un tajo es una edición de relieve y de columna: mismo camino). Los montones son de ADR-0018 |
| TR-trazado-007 | Presupuesto de render de la vista previa (malla dinámica o proyección sobre el terreno) | D9 y D10 |
| TR-camara-006 | Cámara y terreno: valores deseados y efectivos con terreno y agua que cambian; cota del agua bajo la cámara y el pivote, suavizada | D12 |
| Premisas | `Game` solo presenta; `Presentation` sin Godot; la vista lee publicaciones y no escribe la simulación | D2, Pautas |

No cubre: plantas, montones, edificios, contornos e iconos (ADR-0018); luz, sombras, niebla como color y entorno (ADR-0019; aquí solo la distancia de niebla y los planos de recorte); la superficie del agua (ADR-0001 y ADR-0010 D9); el relleno de las capas de información (ADR-0018, que usa la malla de superposición de D10).

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono, Forward+ (Vulkan) |
| Ensamblado | `Game` (todo el dibujo); `Presentation` (lógica de la cámara frente al terreno, D12) |
| Capa | Presentación |
| APIs de Godot usadas | Terrain3D 1.1.0 (complemento GDExtension, MIT, con enlaces de C#): `SetHeight`, `UpdateMaps`, `region_size`, colisión, mapa de control o de color, sombreador propio. `ArrayMesh` y `RenderingServer` para las mallas dinámicas. `ShaderMaterial` (`render_mode unshaded`, sin prueba de profundidad, sin niebla). `Camera3D` (`near`, `far`). `ImageTexture` o `Texture2DArray` para el campo de distancias de los caminos |
| Verificación | **Medido en el spike (4.7.2 mono):** Terrain3D 1.1.0 carga y funciona con sus enlaces de C#; `SetHeight` por píxel más `UpdateMaps(Height, false)` actualiza los datos; `UpdateMaps(Height, true)` cuesta 28 ms por fotograma; la colisión no se actualiza sola y `Collision.Update(rebuild: true)` cuesta 22,1 ms; `region_size` hay que fijarlo después de añadir el nodo al árbol. **Context7 (Godot 4.7, 2026-12-06):** `BaseMaterial3D` tiene modo sin sombreado, `no_depth_test` (pasa el objeto a la pasada transparente, ordenado por distancia) y `disable_fog`; los sombreadores espaciales admiten `render_mode unshaded`. **Sin verificar:** que la textura de alturas de Terrain3D se vea actualizada en pantalla con `UpdateMaps(.., false)` (el spike no lo comprobó con captura); los modos de colisión de Terrain3D (la revisión del 2026-12-02, M5, cita un modo dinámico alrededor de la cámara); su LOD (malla por niveles alrededor de la cámara) a 4 y 8 km con celda de 2 m y su coste; `vertex_spacing` de 2 m (el spike usó 1,5 m); el formato del mapa de control y del mapa de color; el sombreador propio de Terrain3D leyendo texturas nuestras (campo de distancias de caminos); el fondo fuera de las regiones; la importación de una región entera de una vez; la actualización parcial de una superficie de `ArrayMesh` por `RenderingServer`; `Camera3D.near`/`far` variables por fotograma sin efectos en las sombras |
| Medido en SP-8 (2026-12-07) | `UpdateMaps(Height, false)` actualiza la pantalla **en el mismo fotograma**, pero solo si la región está marcada `Edited = true`; si no, el cambio no aparece nunca. Escribir con `Image.BlitRect` en la imagen de la región funciona igual y es la vía barata. Sin ningún `Terrain3DTextureAsset`, Terrain3D impone su damero sobre el sombreador propio. El sombreador propio lee una textura nuestra (campo de distancias de caminos). `mesh_size` y `mesh_lods` cambian en ejecución sin tirones. Regiones de 1024 a 4 y 8 km medidas (memoria y LOD) |
| Qué probar antes de dar por buena la decisión | SP-8 hecho (parcial). Queda: la revisión visual del usuario (costuras del LOD, T3; capturas de T1 y T4); repetir en otro equipo de referencia cuando exista (R3); regiones de 256 o 512 para el tope de D3 (sin medir); la tormenta con la humedad |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0008 (rejilla, celda de 2 m, trozos de 16 × 16, versiones), ADR-0010 (réplica por trozo, `ViewMirror`, tope de subidas, agua visible), ADR-0011 (`Presentation` sin Godot, `IPresentationView`), ADR-0016 (polígonos de tramos y uniones, fantasma, `Mm2`), ADR-0020 (trazo publicado de la acequia), ADR-0001 (texturas del agua; máquina de referencia), ADR-0013 (la humedad cuenta en el presupuesto de agua del fotograma). Todos aprobados |
| Referencias cruzadas con los ADR de la misma tanda | **ADR-0019**: este ADR lo cita en D6 (color de la niebla), D9 (material de las marcas, su D7) y D11 (escalera de degradación, su D6; sombras, cielo y clima de la tabla). **ADR-0018**: D7 y D8 (mallas instanciadas), D10 (reutiliza la malla de superposición) y D11 (instancias de la tabla y su degradación, su D12). A su vez ADR-0018 y ADR-0019 dependen de este. No es una dependencia jerárquica: **los tres se aprueban en la misma tanda** |
| Permite | ADR-0018 (las instancias se apoyan en la altura de la réplica y en la malla de superposición de D10), ADR-0019 (sombras sobre el terreno, niebla) |
| Bloquea | La primera épica de Presentación con terreno; las historias de dibujo de caminos, de la vista previa de las herramientas y de la cámara frente al terreno |
| Nota de orden | No bloquea la Base ni la simulación. **SP-8 se hace antes de aprobarlo, y se aprueba junto con ADR-0018 y ADR-0019** (decidido por el usuario, 2026-12-06, U7). SP-8 está hecho (2026-12-07). Pide notas en ADR-0010 (D12, cota del agua) y en ADR-0011 (superficie ampliada de `IPresentationView`, una sola nota para los tres ADR) y cierra dos «sin verificar» de ADR-0008 (centro de celda o vértice; coste por trozo) |

## Contexto
### Problema
No está decidido con qué se dibuja el terreno, cómo llegan a la pantalla las ediciones de la simulación sin tirones, si el terreno necesita colisión, cómo se dibujan los caminos y las acequias sobre un terreno de celda de 2 m, cómo se dibuja el fantasma de una herramienta dentro del fotograma, ni cuánto fotograma le toca a cada parte del render.

### Restricciones (técnicas, de rendimiento, de las premisas)
- **ADR-0008:** celda de 2 m; altura `int32` en 0,1 mm; trozos de 16 × 16 celdas (32 m); 4 M de celdas a 4 km y 16 M a 8 km; versión por trozo y grupo de capas. Dejó sin verificar si la altura de la vista es de centro de celda o de vértice.
- **ADR-0010:** la vista solo lee publicaciones; el relieve, la columna superficial y la ocupación llegan como trozos sucios (forma C) a `ViewMirror`; `TryTakeDirtyForRender(layer, maxPerFrame, …)` reparte la subida al render; «`Game` no debe hacer en el fotograma más subidas de trozos al render que el tope de ADR-0017»; la publicación completa de la carga llega como `FullSnapshot`; el agua visible la dibuja el render desde las texturas del solver (D9).
- **ADR-0011:** `Presentation` no referencia Godot; `Game` solo traduce `IPresentationView` a nodos. La cuenta de picking va contra la rejilla de alturas, no contra la física (TR-camara-001).
- **ADR-0016:** la forma de lo que se traza es del dominio (piezas con vértices `Mm2` compartidos, cota e identificador); `Game` hace «mallas, campo de distancias para el shader (enfoque C), materiales y la conversión de milímetros a `float` al dibujar». El fantasma se calcula en el fotograma (≤ 2 ms de CPU, provisional) y su cota fina llega con la consulta.
- **ADR-0020:** la malla de la zanja de una acequia sigue el trazo publicado; el agua está en las celdas de la cadena.
- **Prototipo `geometria-uniones`:** aspecto aprobado por el usuario (2026-11-29) con el **enfoque C**: forma por polígonos en la simulación y pintado con campo de distancias, con el terreno aplanado bajo la huella.
- **Especificaciones:** cámara, `distancia_max_m` de 6369 m a 4 km y 12 738 m a 8 km con 50°, `distancia_vision_m` 20 000 (provisional), equipo de referencia provisional de gama media, 1080p y 60 fps, «lo que se ve a cada distancia se decide en píxeles»; terraformación, `tamano_tramo_m` 4 y transición corta opcional al cambiar la altura; generación, ≤ 5 s para construir la vista a 4 km (ADR-0009 D13); minería, cientos de celdas bajadas por día.
- **Rendimiento:** no hay presupuesto aprobado del fotograma completo ni GPU mínima (`rendimiento.md`, pregunta 1). El agua tiene 4 ms de GPU por fotograma en ADR-0001 (10 ms en tormenta), pero **lo medido en SP-7b es agua + humedad ≤ 5,6 ms por fotograma a 50x en estiaje (p99 5,2)**, y ADR-0013 dice que la humedad cuenta en el presupuesto de agua del fotograma. La simulación usa 0,5 ms del hilo principal (ADR-0002) y la captura de la vista previa, 0,5 ms (ADR-0016).

### Spike
`docs/30-investigacion/spike-terreno-agua-caminos.md`, parte B: **PARCIAL**. Terrain3D 1.1.0 es de 6 a 10 veces más barato por edición que un sistema propio mínimo (0,13 ms una edición de 8 × 8 celdas; 1,75 ms dieciséis; 6,4 ms sesenta y cuatro; sin colisión), con 569 MB de memoria estática del motor a 8 km y celda de 1,5 m frente a 104 MB del propio (que solo instanciaba 225 trozos y no tenía LOD, materiales ni sombras). La colisión cuesta 22,1 ms por `Collision.Update(rebuild: true)`. El canal de menos de 2 m no se puede tallar en la rejilla: necesita geometría aparte. **No midió:** la actualización visual con captura, el LOD ni los trozos lejanos, el render del agua sobre el terreno, los caminos ni el fantasma.

**SP-8 (render) se hace antes de aprobar este ADR, ADR-0018 y ADR-0019, los tres juntos (decidido por el usuario, 2026-12-06, U7).** SP-8 mide contra la tabla corregida de D11. **Empieza por lo de más riesgo (revisión, G2): los puntos 1 y 4**, porque si el sombreador de Terrain3D no lee una textura propia o la actualización parcial no llega a la pantalla, cambian D1 o D7 enteros. Lo que debe medir para este ADR, en la máquina de referencia y a 4 y 8 km con celda de 2 m:
1. Captura de que una edición se ve en pantalla en el fotograma en que se sube.
2. ms por trozo de 16 × 16 subido (alturas y pintura) y el tope por fotograma que cabe en 2 ms.
3. ms de GPU del terreno a `distancia_max_m` con la inclinación de F7, costuras entre niveles y triángulos dibujados.
4. Sombreador del terreno leyendo el campo de distancias de los caminos: memoria y ms con 50 km de camino.
5. Fantasma del peor plano de CA-83 (1 km, 40 nodos): ms de actualización de la malla.
6. Tiempo de construir la vista desde `FullSnapshot` (objetivo ≤ 5 s a 4 km).
7. Memoria de Terrain3D a 4 km y a 8 km con regiones de 1024.
8. El fotograma entero contra la tabla de D11, a 1x y a 50x, con lluvia y en tormenta (agua a 10 ms): ms de GPU por parte y ms de CPU del hilo principal, incluido el coste de CPU del propio motor al dibujar.
9. Cuánto ahorra la degradación del terreno de D11 (niveles de LOD más bastos y camino como franja lisa antes) y si se nota (captura).

**Resultado de SP-8** ([`spike-render.md`](../30-investigacion/spike-render.md), **parcial**, 2026-12-06; portátil del desarrollador con RTX 4070 Laptop, equipo de referencia provisional por R3; arte greybox; vista media = 1.000 m a 15°):
1. **T1 PASS:** la edición sale en el fotograma de la subida, **con la región marcada `Edited = true`**; sin marcarla no sale nunca.
2. **T2 PASS con condición:** el coste depende de **cuántas regiones** se tocan, no de cuántos trozos. En una región, 32 trozos por blit cuestan 0,63 ms de CPU (p99 0,99); la parte fija (`UpdateMaps`) 0,36 ms. Cada región más suma ≈ 0,5 ms de CPU y 0,6–0,8 ms de GPU (se vuelve a subir su capa entera): 4 trozos en 4 regiones, p99 3,04 ms (no cabe). `SetHeight` por píxel: 1,11 ms por trozo (FAIL).
3. **T3 PASS en cifra** (GPU del terreno 0,41 ms lejos a 4 km, 0,47 a 8 km; 62 k triángulos); **costuras sin verificar** (capturas para el usuario).
4. **T4 PASS:** el sombreador propio lee el campo de distancias; 50 km de camino = 2.387 teselas, 50,7 MB con mipmaps; 0,013–0,025 ms de GPU; una tesela, 0,045 ms de CPU.
5. **T5 PASS:** fantasma de 1 km reescrito cada fotograma, 0,13 ms de CPU (p99 0,22), 0,006 ms de GPU.
6. **T6 PASS:** de las alturas al primer fotograma, 0,25 s a 4 km y 0,50 s a 8 km.
7. **T7 PASS:** 149 MB de vídeo a 4 km y 309 MB a 8 km; estática 64 y 232 MB.
8. **T8 PASS:** fotograma entero en la tabla de D11 (abajo): 6,75 ms de GPU a 50x con lluvia y 11,0 en tormenta sin degradar; CPU 1,85 ms medida.
9. **T9 FAIL en ahorro:** el escalón del terreno ahorra ≤ 0,27 ms (máximo, vista lejos); acortar el camino liso, 0,000. `mesh_size` y `mesh_lods` se cambian en ejecución sin tirones.

## Decisión
Cada punto con alternativa dice su recomendada, que el usuario asumió al aprobar (2026-12-07); las alternativas están más abajo.

### D1. Con qué se dibuja el terreno
**Recomendada: Terrain3D 1.1.0 detrás de `ITerrainView`.** Es lo que recomienda el spike: más barato por edición, y trae LOD, materiales, sombras y recorte ya hechos. El complemento se fija a una versión concreta, se incluye en el repositorio como dependencia de terceros (59 MB con todos los binarios; solo se versionan los de las plataformas que se publican) y nadie fuera de su adaptador lo nombra. `[asumida por el usuario al aprobar (2026-12-07) — Terrain3D detrás de ITerrainView; ver P2]`

Añadir Terrain3D es una dependencia nueva: la aprueba el usuario al aprobar este ADR (regla del proyecto).

**Confirmada por SP-8**, con dos hallazgos de uso de Terrain3D 1.1.0 que el adaptador debe respetar:
- **Recurso de textura liso.** Si no hay **ningún** `Terrain3DTextureAsset`, Terrain3D impone su vista de damero sobre el sombreador propio. El adaptador añade un recurso liso, pone `ShowCheckered = false` después de añadirlo y llama a `Material.Update()`.
- **Marcar la región editada.** `SetHeight` (y la escritura directa en la imagen) no marcan la región como editada: el adaptador pone `region.Edited = true` antes de `UpdateMaps(.., false)`; si no, el cambio no llega nunca a la pantalla.

### D2. `ITerrainView`: contrato y correspondencia con la rejilla
*Nota posterior (2026-12-16, revisión de render 016; el usuario autorizó la propagación en modo admin):* el desplazamiento de media celda **no se logra moviendo el nodo**: Terrain3D 1.1.0 ignora la `position` del nodo (la celda 1.000 se dibuja en 2.000 m y debe verse en 2.001). Lo hace el sombreador del terreno, que desplaza la muestra media celda (decisión del usuario, 2026-12-16; historia render 027); al actualizar Terrain3D hay que volver a derivarlo. Además, el mapa real de 2.000 celdas no es múltiplo de ningún `region_size`: la rejilla del render se monta sobre **2.048** celdas y el mapa ocupa 2.000, con el margen a la altura del borde (D125).
- `ITerrainView` vive en `Game`, es interna y es lo único que conoce el resto de `Game` del terreno. Su adaptador (`Terrain3DView`) es el único archivo que usa tipos de Terrain3D. Un adaptador propio (`ChunkMeshTerrainView`) podría sustituirlo sin tocar a nadie más.
- **Entrada:** trozos de la réplica (`ViewMirror`), nunca la rejilla de trabajo. Capas que consume: relieve (alturas) y columna superficial (sustrato visible).
- **Unidades:** la altura pasa de `int32` en 0,1 mm a `float` en metros al subirla, y solo ahí. Ningún `float` de la vista vuelve a la simulación.
- **Centro de celda o vértice** (pendiente de ADR-0008): **recomendada: un punto de altura por celda, situado en el centro de la celda.** El terreno dibujado tiene un vértice en cada centro (2000 × 2000 puntos a 4 km) y se desplaza media celda (1 m) respecto al origen del mapa; entre centros interpola el motor. La altura que ve el jugador en el centro de una celda es exactamente la de la simulación. La franja de media celda del borde del mapa la cubre el relleno de D6. `[asumida por el usuario al aprobar (2026-12-07) — altura en el centro de la celda; ver P3]`
- **Regiones:** `region_size` 1024 (2048 m con celda de 2 m): 4 regiones a 4 km y 16 a 8 km. Se fija después de añadir el nodo al árbol (hallazgo del spike).
- **Altura para el resto de la vista:** las instancias, los colonos, el fantasma y la cámara leen la altura de la réplica con una única función de `Presentation` (`TerrainHeightSampler`, interpolación bilineal entre centros), no del motor del terreno ni de la física. Así lo dibujado encima coincide con el terreno con cualquier adaptador.

### D3. Subida de las ediciones
- **Vía de escritura (corregida con SP-8):** el adaptador escribe cada trozo **directamente en la `Image` de su región** (`Image.BlitRect` del bloque de 16 × 16 sobre la imagen de alturas y la de color), marca la región `Edited = true` (D1) y, al final del fotograma, llama a `UpdateMaps` **una vez por mapa** (alturas, color) con `false`. No se usa `SetHeight`/`SetColor` píxel a píxel: 1,11 ms por trozo.
- **Tope por regiones tocadas (corregido con SP-8).** El coste lo marca el número de **regiones** tocadas en el fotograma, no el de trozos: dentro de una región, 32 trozos cuestan 0,63 ms de CPU (p99 0,99); cada región más suma ≈ 0,5 ms de CPU y 0,6–0,8 ms de GPU, porque Terrain3D vuelve a subir su capa entera. Cada fotograma, `Game` pide a `ViewMirror` los trozos sucios de relieve y de columna y sube los de **como mucho `terrain_upload_regions_per_frame_max` regiones**, con **como mucho `terrain_uploads_per_frame_max` trozos** en total. Son datos de presentación; provisionales **2 regiones y 32 trozos por fotograma**, que caben en el criterio «≤ 2 ms de CPU por fotograma en subidas» (2 regiones con trozos sueltos: 0,94 ms, p99 1,37). `[asumida por el usuario al aprobar (2026-12-07) — tope de 2 regiones y 32 trozos por fotograma; ver P4]`
- **Orden:** primero las regiones con trozos dentro del campo de visión, de más cerca a más lejos del pivote; dentro de cada región, sus trozos en el mismo orden; después el resto. Ningún trozo sucio se descarta: la réplica está siempre al día y lo que se reparte es la subida (ADR-0010 D4).
- **Agrupación:** los trozos de un fotograma se escriben todos y después se llama **una vez** a la actualización de las regiones tocadas. Nunca se actualizan todas las regiones (28 ms por fotograma en el spike).
- **Regiones más pequeñas** (256 o 512) abaratarían cada región tocada, a cambio de más regiones; sin medir. Se queda en `region_size` 1024 (D2).
- **Un tramo de terraformación** (4 m) y **un tajo de minería** tocan uno o dos trozos: caben en un fotograma. Una obra grande que termina muchos tramos a 50x se ve llegar a lo largo de varios fotogramas; es el coste aceptado del tope.
- **Transición suave de altura** (terraformación, requisitos visuales, opcional): no se hace en el MVP; el cambio se ve de una vez. `[asumida por el usuario al aprobar (2026-12-07) — sin transición en el MVP; ver P5]`
- **Carga y partida nueva:** el `FullSnapshot` se sube por regiones enteras, fuera del tope, con la pantalla de carga delante; objetivo ≤ 5 s a 4 km (ADR-0009 D13). Medido en SP-8: 0,25 s a 4 km y 0,50 s a 8 km desde las alturas `int32` (sin generar el valle).
- **Pintura del terreno:** el sustrato visible de la columna superficial se sube con el mismo trozo. En greybox, un color por sustrato (de los datos de presentación del sustrato) en el mapa de color del terreno; el talud excavado se pinta con el estrato que queda a la vista, que es lo que publica la columna. Las texturas finales y sus mezclas quedan para el arte, con el mismo dato. `[asumida por el usuario al aprobar (2026-12-07) — color por sustrato en greybox; ver P6]`

### D4. Colisión del terreno
**Recomendada: sin colisión del terreno en el MVP.** Nada del diseño la necesita: el picking va contra la rejilla de alturas (TR-camara-001), los colonos se mueven por la simulación y su altura sale de la réplica (ADR-0010 D7), y la cámara usa la réplica (D12). Así desaparecen los 22 ms de `Collision.Update`. Si más adelante algo necesita física contra el suelo, se añade en un ADR nuevo con el modo de colisión alrededor de la cámara. `[asumida por el usuario al aprobar (2026-12-07) — sin colisión del terreno; ver P7]`

### D5. Acequias y canal fino
La rejilla de 2 m no puede tallar una zanja más estrecha que la celda (spike B4). **Recomendada: la acequia es geometría aparte**, una malla de zanja generada a lo largo del trazo publicado (ADR-0020), con su ancho real, sus dos cajeros y su solera, apoyada sobre el terreno con la altura de la réplica; el terreno no se agujerea. El agua dentro de la zanja la dibuja el render del agua con el calado de las celdas de la cadena, recortado al ancho de la zanja por la propia malla. Las mallas se agrupan por trozo de vista y se regeneran solo los trozos cuyo trazo cambia. La zanja con solera por debajo del terreno se ve porque los cajeros sobresalen lo justo o porque la simulación ya bajó las celdas; cuál de las dos lo decide la captura de SP-8. `[asumida por el usuario al aprobar (2026-12-07) — malla aparte sin agujerear el terreno; ver P8]`

### D6. LOD, distancia, recorte y relleno
- **LOD del terreno:** el del motor del terreno (niveles alrededor de la cámara, sin costuras). No se escribe LOD propio. Criterio: a `distancia_max_m` con la inclinación de F7 no se ven costuras ni saltos (captura) y el terreno cabe en su parte del fotograma (D11). **Cifras confirmadas en SP-8:** 0,35–0,41 ms de GPU a 4 km y 0,36–0,47 ms a 8 km (cerca a lejos; 62 k triángulos lejos a 4 km). **Las costuras esperan la revisión de las capturas por el usuario** (`t3-*-costuras.png`).
- **Planos de recorte:** `Presentation` calcula por fotograma el plano cercano y el lejano a partir de la distancia efectiva de la cámara (cercano proporcional a la distancia, lejano = `distancia_vision_m`), para que caminos, zanjas y agua no parpadeen sobre el terreno de lejos; `Game` los aplica a `Camera3D`. La relación lejano / cercano no pasa de un tope técnico (constante con comentario).
- **Niebla:** lo dibujado llega hasta `distancia_vision_m` y se pierde en la niebla; la distancia de niebla sale de ese dato y su color lo da ADR-0019.
- **Fuera del mapa:** **recomendada: un faldón**, una malla sencilla que prolonga el borde del mapa hacia fuera con la altura del borde, hasta `distancia_vision_m`, sin simulación, sin plantas y sin agua simulada, con el mismo material del terreno. Se genera al cargar y se rehace cuando cambian la altura o el sustrato de celdas del borde del mapa (historia 041 de render del terreno). `[Cambio admin 2026-12-24, decisión del usuario del 2026-12-24]` `[asumida por el usuario al aprobar (2026-12-07) — faldón que prolonga el borde; ver P9]`

### D7. Caminos
**Recomendada: el enfoque C aprobado, pintado en el terreno.** Los caminos de tierra no tienen malla propia: el sombreador del terreno lee un **campo de distancias con signo** del contorno de las piezas (ADR-0016 D4) y pinta la superficie del camino y su borde irregular; el terreno ya está aplanado bajo la huella por la simulación. Así el camino hereda el LOD, las sombras y la cota del terreno, y no hay parpadeo entre dos superficies.
- **Campo de distancias por trozos de vista:** una tesela por trozo de 32 m, generada en `Game` a partir de las piezas publicadas que tocan el trozo (red de caminos como objeto inmutable, ADR-0010, nota de ADR-0016). Resolución provisional 0,25 m por texel (128 × 128 por tesela, 1 byte). Solo existen las teselas de los trozos con camino.
- **Actualización localizada (TR-cam-004):** al cambiar la red, se regeneran solo las teselas de los trozos que tocan las piezas con identificador cambiado (las piezas llevan identificador estable). Una tesela regenerada entera es igual a la que saldría de regenerar todo: no hay estado incremental que pueda derivar.
- **Uniones:** no hay tratamiento aparte: el campo se calcula sobre la unión de las piezas, que comparten vértices, así que no hay costuras entre tramo y unión ni entre teselas (cada tesela calcula con un margen de sus vecinas).
- **LOD:** de lejos se usa una tesela reducida (mipmap); más allá de una distancia en píxeles, el camino es una franja de color sin borde irregular.
- **Pasarelas, muros y firmes futuros** (lo que tiene volumen) son mallas instanciadas de ADR-0018, no pintura.
- **Barro, desgaste y uso:** entran como un canal más de la misma tesela cuando su historia los pida; no cambia la técnica.
- **Tope:** las teselas regeneradas por fotograma comparten presupuesto con D3 (provisional, 2 teselas por fotograma).

`[asumida por el usuario al aprobar (2026-12-07) — caminos pintados en el terreno con campo de distancias por teselas; ver P10]`. **Confirmada por SP-8 (T4):** el sombreador propio de Terrain3D lee el campo de distancias (el píxel pasa de color de terreno a color de camino); 50 km de camino son 2.387 teselas y 50,7 MB con mipmaps e índice (≤ 64 MB); 0,013–0,025 ms de GPU; generar una tesela, 0,045 ms de CPU. La alternativa D7-2 no hace falta.

### D8. Tajos de minería y otras ediciones
Un tajo es una edición de relieve y de columna: llega por la réplica y sube por D3, sin camino propio (TR-min-007). La pared de roca y el escalón de tierra se ven como terreno, con el sustrato que publica la columna. Los muros de contención son mallas instanciadas (ADR-0018).

### D9. Dibujo del fantasma (lo que se traza con forma libre)
- `Presentation` entrega en `IPresentationView.Preview` (`ToolPreview`) las piezas del plano en curso: lista de vértices `Mm2` compartida, índices por pieza, clase por pieza (construible, ajustado, no construible, existente que cambia) y la versión del plano. Es el resultado de ADR-0016 D6, sin transformar.
- **Recomendada: malla dinámica.** `Game` mantiene una malla con una superficie por clase y la reescribe solo cuando cambia la versión del plano o el punto resuelto. Convierte milímetros a `float` relativos a un origen local cercano al cursor, para no perder precisión lejos del origen del mapa. La altura de cada vértice sale de `TerrainHeightSampler` (la cota fina llega después con la consulta, ADR-0016 D6) más un desplazamiento vertical pequeño, constante técnica.
- **Material:** sin sombreado, sin niebla y con desplazamiento de profundidad, como toda marca de interfaz en el mundo (regla 10 de ciclo de luz; el cómo general es de ADR-0019 D7). El color y el patrón por clase salen de los datos de presentación; la clase nunca se distingue solo por el color.
- **Presupuesto (provisional):** ≤ 1 ms de CPU por fotograma para actualizar la malla en el peor plano de CA-83, además de los 2 ms de geometría de ADR-0016; ≤ 0,3 ms de GPU. **Confirmado por SP-8 (T5):** fantasma de 1 km reescrito en cada fotograma actualizando la región de la malla, 0,13 ms de CPU (p99 0,22; reconstruyéndola entera, 0,29); 0,006 ms de GPU.

`[asumida por el usuario al aprobar (2026-12-07) — fantasma como malla dinámica; ver P11]`

### D10. Planos por celdas y marcas sobre el terreno: malla de superposición
Lo que se define por celdas o por caras (plano de terraformación, celdas inválidas de un edificio, zona en curso, caras de una acequia en curso) no se dibuja con piezas sino con una **malla de superposición**: por cada trozo visible que tenga algo que mostrar, una malla de rejilla de 16 × 16 celdas apoyada en el terreno (alturas de la réplica) con un material sin sombreado que lee una **textura de datos** de 16 × 16 (o 32 × 32 para caras) con el índice de clase de cada celda. Es independiente del motor del terreno: no toca su sombreador. ADR-0018 reutiliza esta misma malla para el contorno de zonas y el relleno de las capas de información.
- Solo existen las mallas de los trozos con contenido; se reutilizan de un conjunto fijo.
- El plano de terraformación llega de la consulta (ADR-0016 D9) y se aplica a las texturas cuando llega; el contorno del plano va por D9.
- De lejos (más de un umbral en píxeles por celda) la malla del trozo pasa a un solo cuadrilátero con la misma textura.

`[asumida por el usuario al aprobar (2026-12-07) — malla de superposición propia, sin tocar el sombreador del terreno; ver P12]`. **Confirmada por SP-8** (I5 e I6 de ADR-0018: contorno de una isla de 1 km² 0,16 ms; capa en todo el mapa 0,14 ms de GPU).

### D11. Reparto del fotograma (TR-render-003)
La tabla de este borrador era una hipótesis (U4, 2026-12-06) para que SP-8 tuviera con qué comparar. **Se sustituye por lo medido en SP-8** (T8, L8 e I8; vista media, 1080p, 60 fps; portátil del desarrollador, equipo de referencia provisional por R3; arte greybox, sin edificios ni montones). Las partes se miden por resta de la escena entera; las restas por debajo de 0,02 ms son ruido. El agua no se dibuja en el spike: se suma lo medido en SP-7b (5,6 ms a 50x con humedad) y la hipótesis de 10 ms en tormenta de ADR-0001 D14.

| Parte | Hipótesis U4, GPU lluvia / tormenta (ms) | **GPU medida, 50x con lluvia** | **GPU medida, tormenta (escalón 0 → 9)** | Hipótesis CPU (ms) | **CPU medida** |
|---|---|---|---|---|---|
| Agua (solver, humedad y superficie) | 5,6 / 10 | 5,6 sumado (SP-7b) + superficie 0,11 | 10 sumado + 0,11 | — | — |
| Terreno, caminos y acequias | 2 / 1,7 | **0,51** (caminos 0,003–0,02) | 0,41 → 0,42 | 2 | `UpdateMaps` 0,36 (p99 0,57) + 0,01 por trozo en una región; **+0,5 de CPU y +0,6–0,8 de GPU por cada región más** (D3) |
| Instancias (plantas, colonos; sin edificios ni montones) | 3 / 2,4 | **0,06** (colonos ≈ 0) | 0,06 → 0,01 | 1,5 | propia 0,14 (colonos) + **motor 1,23** (lotes de plantas, bloques de 64 m; ver ADR-0018 D1) |
| Sombras | 2,5 / 0 | **0,18** | 0 | — | 0,05–0,09 del motor |
| Cielo, niebla y procesado | 1 / 1 | **0,05** | 0,05 | — | — |
| Clima (lluvia) | 1 / 0,5 | **0,02** | 0,07 → 0,04 | — | — |
| Interfaz, marcas, fantasma y capas | 1 / 1 | **0,12** | 0,14 → 0,18 | 3 | fantasma 0,13 (p99 0,22) |
| Fondo (viewport vacío) | — | 0,08 | 0,08 | — | — |
| `Presentation`, simulación, captura de la vista previa | — | — | — | 3 + 0,5 + 0,5 | no medido (se suma la hipótesis) |
| CPU del motor al dibujar | — | — | — | sin medir | **1,42 (p99 2,41)** con lluvia; 0,96 en tormenta degradada |
| **Suma** | 16,1 / 16,6 | **1,15 + 5,6 = 6,75** (p99 1,23 + 5,6) | **1,00 + 10 = 11,0** (0,94 + 10 con el escalón 9) | 10,5 | **1,85 medido + 4 de hipótesis ≈ 5,9** (p99 ≈ 7,1) |
| **Margen a 60 fps** | 0,5 / 0 | **9,85** | **5,6** | 6,1 | ≈ 10,7 |

- **El fotograma lo decide el agua:** es el 83 % de la GPU con lluvia y el 91 % en tormenta. El render greybox entero cuesta ≈ 1,2 ms en el portátil. Con el agua a 1x (4 ms), la suma con lluvia es 5,2 ms.
- **La tormenta cabe sin degradar** (11,0 ms frente a 16,6). La escalera de ADR-0019 D6 ahorra en total 0,24 ms de GPU y 0,6 ms de CPU del motor: su papel es de seguridad y de CPU, no de GPU (ver ADR-0019 D6).
- **El arte real** costará más que el greybox: aunque multiplique el render por 3 o 4 (≈ 4–5 ms), la suma con lluvia sigue por debajo de 11 ms y en tormenta queda en ≈ 14–15 ms en el portátil.
- **Escalón de degradación del terreno: se conserva (decidido por el usuario, 2026-12-07, R5;** la recomendada de SP-8 era quitarlo). Es el último de la escalera de ADR-0019 D6. Medido en SP-8 (T9): cambiar `mesh_size` (32 o 24) y `mesh_lods` de Terrain3D en ejecución no da tirones y ahorra 0,05–0,08 ms en la vista media y **como mucho 0,27 ms** en la vista lejos; acortar la distancia del camino liso (600 → 300 m) ahorra **0,000**. Se mantiene por si el terreno pesa más en una GPU modesta. Por eso el escalón usa los dos datos del motor (`terrain_degraded_mesh_size`, `terrain_degraded_mesh_lods`; nombres provisionales) y **no** el del camino liso, que se retira (`road_detail_distance_scale` deja de existir: no ahorra nada). No se degradan: la subida de ediciones (D3), el fantasma (D9), las marcas ni la altura bajo la cámara.
- **Quién decide degradar:** la escalera única de ADR-0019 D6 (lógica en `Presentation`, con histéresis, con la marca propia del fotograma entero). Este ADR solo define qué hace el terreno en su escalón.
- **Sin verificar:** si los 10 ms de tormenta de ADR-0001 D14 incluyen la humedad (SP-7b midió en estiaje); el solver del agua dentro del mismo fotograma (se ha sumado); edificios, montones, arte real y `Presentation`.

**GPU mínima (decidido por el usuario, 2026-12-07, R6): se fija y se aceptan 30 fps como mínimo** (opción c de P13), con una GPU mínima **por debajo** de la estimada por SP-8 (≥ 0,75 veces la RTX 4070 Laptop). Modelo y fps objetivo por escalón (confirmados, R10), por proporción publicada y sin medir (como hizo ADR-0001), con tiempos de GPU = portátil ÷ rendimiento relativo y el render con arte real estimado en 4,5 ms en el portátil:

| Escalón de equipo | GPU (rendimiento frente a la RTX 4070 Laptop) | 1x sin lluvia | 50x con lluvia | 50x en tormenta | fps objetivo |
|---|---|---|---|---|---|
| Referencia (provisional, R3) | RTX 4070 Laptop (1,0×) | ≈ 8,5 ms | ≈ 10,1 ms | ≈ 14,5 ms | **60** en todo |
| Recomendada | RTX 3060 de escritorio / RX 6600 (≈ 0,75–0,9×) | ≈ 9,4–11,3 ms | ≈ 11,2–13,5 ms | ≈ 16,1–19,3 ms | **60**; en tormenta a 50x se admite bajar hasta 30 |
| **Mínima** | **nivel GTX 1660 (≈ 0,45×)** | ≈ 18,9 ms | ≈ 22,4 ms | ≈ 32,2 ms | **≥ 30** en todo |

**GPU mínima confirmada por el usuario (2026-12-07, R10):** nivel de una GTX 1660 (≈ 0,45 veces la RTX 4070 Laptop), con ≥ 30 fps en todos los casos; 60 fps en la de referencia; recomendada RTX 3060 / RX 6600 (a 60 fps salvo tormenta a 50x). Las cifras son estimadas por proporción publicada, sin medir. Consecuencias: en la GPU mínima, la tormenta a 50x con arte real queda al borde de los 30 fps y lo único que pesa es el agua: la escalera de ADR-0019 D6 no tiene de dónde recortar en GPU (0,24 ms), así que su objetivo de tiempo debe salir del escalón de equipo (33,3 ms en la mínima). Si se quiere margen en la mínima, la salida es del agua (ADR-0001) o subir la mínima.

### D12. Cámara frente al terreno y al agua (TR-camara-006)
- La lógica (valores deseados y efectivos, corrección y vuelta suaves, límite duro de `altura_min_sobre_suelo_m`) vive en `Presentation`, como fija ADR-0011, y se prueba sin motor.
- **Terreno:** lee la altura bajo la cámara y bajo el pivote con `TerrainHeightSampler` sobre la réplica. Como la réplica está al día aunque la subida al render vaya repartida, la cámara puede corregirse hasta unos fotogramas antes de que el terreno cambie en pantalla; es invisible con el suavizado.
- **Agua:** la cámara necesita la cota de la superficie bajo ella y bajo el pivote. **Recomendada: la cota máxima de superficie por trozo de agua**, tomada del resumen por trozo que el solver ya lee en cada paso (ADR-0001 D5) y añadida a la publicación como columna de forma A. Es conservadora (la cámara nunca queda bajo el agua), no añade lecturas de la GPU y llega con R pasos de retraso, que el suavizado de la especificación absorbe; el límite duro usa la mayor de los trozos bajo la cámara y sus vecinos. **No se ha comprobado qué campos lleva `WaterChunkSummary`:** si no incluye la cota máxima de superficie, hay que añadirla con una nota en ADR-0001 o pasar a la alternativa D12-2. `[asumida por el usuario al aprobar (2026-12-07) — cota máxima por trozo desde el resumen del agua; ver P14]`
- **Suavizado:** el de la especificación de cámara (`tiempo_suavizado_s`), con el tiempo de `IRealTimeSource`.

### Diagrama
```
StepPublication ──► ViewMirror (Presentation) ──► trozos sucios (tope por fotograma)
   │                    │                               │
   │                    ├─ TerrainHeightSampler ──► cámara (D12), fantasma (D9), instancias (ADR-0018)
   │                    ▼                               ▼
   │             IPresentationView              ITerrainView (Game)
   │              (ToolPreview, CameraPose)        └─ Terrain3DView: alturas, color, regiones
   ├─ red de caminos (piezas, ADR-0016) ──► teselas de campo de distancias ──► sombreador del terreno (D7)
   ├─ trazos de acequia (ADR-0020) ───────► mallas de zanja por trozo (D5)
   └─ planos por celdas ──────────────────► malla de superposición por trozo (D10)
```

### Interfaces
Internas, sin versión; nombres orientativos. Nada de esto es `ModApi`.
```csharp
namespace TheGrass.Game.Terrain;   // Godot side; the only place that may name Terrain3D types is the adapter

public interface ITerrainView
{
    void Build(TerrainBuildSource source);                       // full snapshot, behind the loading screen
    void UploadChunk(int chunkIndex, ReadOnlySpan<int> heightsTenthMm, ReadOnlySpan<ushort> surfaceIds);
    void CommitUploads();                                        // one update for the regions touched this frame
    void SetRoadFieldTile(int chunkIndex, ReadOnlySpan<byte> signedDistance);   // empty span removes the tile
}

namespace TheGrass.Presentation.View;   // no Godot

public sealed class TerrainHeightSampler      // bilinear between cell centres, reads ViewMirror
{
    public float HeightMetres(double xMetres, double zMetres);
}

public readonly record struct ClipPlanes(float Near, float Far);
public static class CameraClipping { public static ClipPlanes For(double effectiveDistanceMetres, PresentationData data); }

public sealed class ToolPreview               // drawn by Game, built by Presentation from ADR-0016 pieces
{
    public long PlanVersion { get; }
    public ReadOnlySpan<Mm2> Vertices { get; }
    public ReadOnlySpan<PreviewPiece> Pieces { get; }           // index range + PreviewClass
    public ReadOnlySpan<CellMark> CellMarks { get; }            // cell or face index + class, for the overlay mesh
}
```

### Pautas de implementación
**Debe:**
- Todo acceso al motor del terreno pasa por `ITerrainView`; solo su adaptador nombra tipos de Terrain3D.
- El terreno, los caminos, las zanjas y las superposiciones se construyen solo con datos de `ViewMirror`, de objetos publicados inmutables y de `IPresentationView`.
- La altura de cualquier cosa dibujada sobre el terreno sale de `TerrainHeightSampler`.
- Las subidas de trozos por fotograma respetan `terrain_upload_regions_per_frame_max` y `terrain_uploads_per_frame_max`, se escriben directamente en la imagen de la región, marcan la región `Edited`, se ordenan por visibilidad y cercanía, y terminan con una sola `UpdateMaps` por mapa.
- El adaptador crea siempre un `Terrain3DTextureAsset` liso y desactiva el damero antes de usar el sombreador propio.
- Una tesela de camino, una malla de zanja o una malla de superposición regenerada es idéntica a la que saldría de regenerarlo todo.
- Las posiciones en milímetros se convierten a `float` en el momento de dibujar, relativas a un origen local.
- Los colores, patrones, distancias y topes de presentación salen de datos; las constantes técnicas llevan comentario.
- Lo visible se verifica con captura (definición de hecho del proyecto).

**No debe nunca:**
- Usar la física o la colisión del motor para saber la altura del terreno o el punto bajo el cursor.
- Actualizar todas las regiones del terreno en un fotograma de juego.
- Subir ediciones con `SetHeight`/`SetColor` píxel a píxel.
- Leer la rejilla de trabajo de la simulación ni guardar una referencia a una publicación ya devuelta.
- Calcular en `Game` una forma, una unión, una huella o una regla de construcción: las piezas llegan hechas de ADR-0016.
- Devolver a la simulación una altura, una posición o un resultado calculado con `float` de la vista.
- Descartar un trozo sucio por haber superado el tope: se sube en un fotograma posterior.

## Alternativas consideradas
### D1. Motor del terreno
- **1 (recomendada): Terrain3D detrás de `ITerrainView`.** Pros: medido, 6 a 10 veces más barato por edición; LOD, materiales y sombras hechos; MIT; C#. Contras: dependencia de terceros (59 MB con todos los binarios, un mantenedor principal, GDExtension que puede romperse con una versión de Godot); 569 MB a 8 km con celda de 1,5 m; lo visual, el LOD y el sombreador propio están sin verificar.
- **2: sistema propio de mallas por trozo.** Pros: sin dependencia; control total del sombreador (caminos, capas); 104 MB en el spike. Contras: el del spike era un mínimo sin LOD, costuras, materiales ni recorte; 16 ediciones ya ocupan 15 ms; hay que escribir y mantener un terreno entero. Semanas de trabajo antes de ver nada.
- **3: propio por desplazamiento en GPU** (una malla por niveles fija y un sombreador que lee la textura de alturas). Pros: editar es subir una textura; sin dependencia. Contras: sin medir nada; hay que resolver sombras, recorte y precisión; es un proyecto de render propio.
- Por qué 1: es la única opción medida y la que deja el riesgo detrás de una interfaz. SP-8 confirmó lo visual y el sombreador propio (T1, T4), con los dos hallazgos de D1.

### D2. Centro de celda o vértice
- **1 (recomendada): punto por celda en su centro.** Pros: la altura de la simulación se ve tal cual; un texel por celda, sin cálculo. Contras: desplazamiento de media celda; un escalón entre dos celdas se ve como rampa de 2 m (no hay paredes verticales; los muros son mallas).
- **2: vértices en las esquinas** (2001 × 2001), con la media de las cuatro celdas. Pros: la celda es un cuadrilátero entero. Contras: suaviza todo escalón, cada edición recalcula vecinos, la altura visible ya no es la de la simulación.

### D3. Tope de subidas
- **1 (recomendada): número de regiones tocadas y de trozos por fotograma en datos, con escritura directa en la imagen.** Simple y determinista para las capturas; cuenta lo que de verdad cuesta (SP-8, T2). Contra: no se adapta a un equipo lento.
- **1b: solo número de trozos** (la recomendada antes de SP-8, 4 por fotograma). Contra: 4 trozos en 4 regiones cuestan 3,04 ms de p99 y 32 en una región, 0,99: el número de trozos no predice el coste.
- **1c: regiones de 256 o 512.** Cada región tocada sería más barata. Contra: sin medir; más regiones que gestionar.
- **2: tope por tiempo** (subir hasta agotar N ms). Pros: se adapta. Contras: comportamiento distinto en cada equipo, más difícil de probar; se puede añadir después sin cambiar el contrato.
- **Transición de altura:** hacerla (interpolar en la vista durante 0,2–0,5 s) da un cambio más amable, pero duplica alturas por trozo en transición y vuelve a subir el trozo cada fotograma; se deja fuera del MVP.

### D4. Colisión
- **1 (recomendada): ninguna.** Ahorra 22 ms por actualización y memoria. Contra: si un sistema futuro quiere física contra el suelo, hay que añadirla.
- **2: colisión solo alrededor de la cámara** (modo dinámico de Terrain3D, sin verificar). Pros: lista para efectos físicos. Contras: coste sin medir y nada la usa hoy.
- **3: colisión completa reconstruida con cada edición.** 22 ms por actualización: no cabe en un fotograma.

### D5. Acequias
- **1 (recomendada): malla aparte sobre el terreno.** Pros: ancho exacto, continua (spike B4), sin tocar el terreno. Contras: una zanja «hundida» depende de que la simulación baje las celdas o de cajeros visibles; a validar con captura.
- **2: agujero en el terreno más malla.** Pros: zanja realmente hundida. Contras: el agujero por celdas deja huecos escalonados junto al canal (spike B4); depende de los agujeros del motor del terreno.
- **3: tallarla en la rejilla.** Descartada por el spike: con celda de 2 m es una cadena de hoyos.

### D6. Fuera del mapa
- **1 (recomendada): faldón que prolonga el borde.** Barato y sin mundo nuevo. Contra: el valle «sigue» de forma genérica; hay que comprobar con captura que no parece jugable.
- **2: nada (corte y niebla).** Lo más barato; a `distancia_max_m` el borde del mapa se ve como un corte.
- **3: relieve de relleno generado** (montañas lejanas con el generador). Mejor aspecto; es contenido y trabajo nuevos, y toca ADR-0009.

### D7. Caminos
- **1 (recomendada): pintados en el terreno con campo de distancias (enfoque C).** Pros: es el aspecto aprobado; sin parpadeo; LOD y sombras del terreno; medido en SP-8 (0,025 ms y 51 MB con 50 km). Contras: memoria de teselas (16 KB por trozo con camino a 0,25 m, más mipmaps).
- **2: malla sobre el terreno con borde difuminado** (las piezas de ADR-0016 trianguladas, con la distancia al borde en un atributo de vértice y transparencia en el borde). Pros: independiente del motor del terreno; actualización por pieza. Contras: dos superficies casi coplanares (parpadeo de lejos, mitigado por D6); LOD propio; el borde irregular hay que rehacerlo en la malla.
- **3: calcomanías (`Decal`).** Descartada: una por tramo no escala a kilómetros de red ni da uniones continuas.

### D9 y D10. Vista previa
- **1 (recomendada): malla dinámica para las piezas y malla de superposición para las celdas.** Pros: independiente del motor del terreno; la pieza se dibuja tal como la calcula el dominio; coste proporcional al plano. Contras: dos mecanismos; desplazamiento vertical que hay que ajustar con captura.
- **2: proyección en el sombreador del terreno** (el fantasma como textura que el terreno lee). Pros: se adapta al relieve sin desplazamientos. Contras: regenerar una textura por fotograma mientras el cursor se mueve; ata la vista previa al sombreador de Terrain3D; resolución limitada por texel.
- **3: calcomanías.** Simples para rectángulos; no sirven para curvas y uniones con clases por pieza.

### D12. Cota del agua para la cámara
- **1 (recomendada): cota máxima por trozo del resumen del agua.** Sin lecturas nuevas; conservadora. Contras: resolución de 32 m (la cámara se separa algo más de lo necesario junto a una orilla); retraso de R pasos; puede pedir un campo nuevo en el resumen.
- **2: lectura asíncrona de una ventana pequeña de la lámina** alrededor de la cámara y del pivote, a pocos Hz. Pros: exacta. Contras: una lectura más de la GPU en el hilo principal, con su retraso de fotogramas; hay que añadirla a `IWaterSolver`.
- **3: ignorar el agua en el MVP** (solo terreno). Incumple la regla 5 de cámara en una crecida.

## Consecuencias
### Positivas
- El terreno deja de ser un riesgo de implementación: lo caro (LOD, materiales, sombras) lo pone un complemento medido, y el riesgo queda detrás de una interfaz.
- Las ediciones de cualquier sistema (terraformación, minería, caminos) llegan por un solo camino con un tope conocido.
- Sin colisión no hay 22 ms por edición.
- Lo dibujado sobre el terreno comparte una sola función de altura y coincide con cualquier adaptador.
- El aspecto de caminos aprobado por el usuario se conserva.

### Negativas (costes aceptados)
- Una dependencia de terceros en la capa de presentación, fijada a una versión.
- A 50x una obra grande se ve aparecer repartida en varios fotogramas.
- La altura visible entre dos centros de celda es una interpolación: un escalón de la simulación se ve como rampa.
- Tres mecanismos de dibujo sobre el terreno (campo de distancias, malla dinámica, malla de superposición) en lugar de uno.
- La cámara se aparta del agua con resolución de trozo, no de celda.
- Un escalón de degradación del terreno que ahorra poco (≤ 0,27 ms) se mantiene por prudencia (R5).
- En la GPU mínima (R6) el juego puede ir a 30 fps en los casos más cargados.

## Riesgos
- Terrain3D no actualiza la pantalla con la actualización parcial, o su sombreador no admite texturas propias → **descartado por SP-8** (T1 y T4), con las dos condiciones de D1. Riesgo que queda: olvidar `Edited = true` deja ediciones invisibles sin error → test de captura de la primera historia (criterio 1).
- Una versión nueva de Godot o de Terrain3D cambia los dos hallazgos de D1 (damero, región editada) → versión fijada; `/setup-engine upgrade` incluye comprobar Terrain3D con la captura del criterio 1; el adaptador propio es el plan B.
- Una edición que toca muchas regiones a la vez (obra en la esquina de cuatro regiones) se ve llegar en dos fotogramas → coste aceptado del tope de D3; invisible con 2 regiones por fotograma.
- El LOD del terreno muestra costuras con la inclinación de F7 a `distancia_max_m` → **capturas de SP-8 pendientes de la revisión del usuario**; ajuste de niveles o de `distancia_vision_m`.
- El campo de distancias por teselas deja costuras entre teselas o entre niveles → margen de cálculo por tesela y captura de K1–K4 del prototipo sobre el terreno real.
- El desplazamiento vertical del fantasma se hunde en laderas fuertes o flota de cerca → desplazamiento de profundidad en el material y captura en ladera de 30°.
- El tope de 2 regiones y 32 trozos se queda corto a 50x con una terraformación grande (cola de subidas creciente) → criterio 2 con la obra más grande de las pruebas (sin medir la cola); alternativas D3-2 (tope por tiempo) o D3-1c (regiones más pequeñas).
- `WaterChunkSummary` no lleva la cota de superficie → nota en ADR-0001 o alternativa D12-2 (P14).
- **Las cifras de D11 son greybox y de un solo equipo** (portátil, referencia provisional por R3; sin el CSV de `nvidia-smi` para descartar la bajada de reloj) → repetir con el arte real y en otro equipo cuando exista; la tabla de GPU mínima es una estimación por proporción publicada.
- **En la GPU mínima propuesta, la tormenta a 50x queda al borde de 30 fps** y la escalera no recorta GPU → el margen solo puede salir del agua (ADR-0001) o de subir la mínima; se decide con P13.
- **Los 10 ms de tormenta del agua** son hipótesis de ADR-0001 D14 y puede que no incluyan la humedad → medir la tormenta con humedad (pendiente de SP-8).

## Rendimiento
Cifras medidas en SP-8 en el portátil (referencia provisional, R3), greybox:
- **CPU por fotograma:** subidas ≤ 2 ms (una región: `UpdateMaps` 0,36 ms + 0,01 por trozo; 2 regiones, p99 1,37); malla del fantasma 0,13 ms (p99 0,22) frente a ≤ 1; una tesela de camino 0,045 ms. CPU del motor al dibujar el fotograma entero: 1,42 ms (p99 2,41).
- **GPU por fotograma:** terreno, caminos y zanjas 0,51 ms con lluvia en la vista media (0,35–0,47 ms el terreno solo, de cerca a lejos y a 4 u 8 km), frente a ≤ 2 ms; caminos 0,013–0,025; fantasma 0,006. Cada región subida en el fotograma suma 0,6–0,8 ms. El fotograma entero: tabla de D11 (margen de GPU de 9,85 ms a 50x con lluvia y de 5,6 en tormenta, con el agua sumada).
- **Memoria:** vídeo 149 MB a 4 km y 309 MB a 8 km (≤ 512); estática 64 y 232 MB (incluye la réplica de alturas, 23 y 92 MB); teselas de camino 50,7 MB con 50 km de red; mallas de superposición, un conjunto fijo.
- **Carga:** construir la vista 0,25 s a 4 km y 0,50 s a 8 km (≤ 5 s, ADR-0009 D13).
- **Guardado:** nada. Todo es derivado de la publicación.

## Determinismo y mods
No afecta al determinismo: nada de esto entra en el estado, en el hash ni en el guardado, y ningún valor de la vista vuelve a la simulación. Las capturas de verificación piden que una tesela, una zanja o una superposición regenerada sea idéntica a la reconstruida. Mods: un mod de datos puede cambiar colores y patrones de presentación; un mod de código no accede a `ITerrainView` ni a Terrain3D (solo `ModApi`).

## Migración
No hay código de terreno en `src/Game`. El prototipo del spike no pasa a `src/`: sirve de referencia para el adaptador.

## Criterios de validación
1. Captura: una edición de un trozo se ve en pantalla en el fotograma en que se sube; la altura mostrada en el centro de la celda coincide con la de la réplica.
2. Con la terraformación más grande de las pruebas a 50x, el fotograma no pierde los 60 fps por las subidas y la cola de trozos sucios se vacía en menos de 2 s reales.
3. A `distancia_max_m` con la inclinación de F7, a 4 km: sin costuras ni saltos visibles (captura revisada por el usuario; capturas de SP-8 pendientes) y terreno, caminos y zanjas ≤ 2 ms de GPU (SP-8: 0,51 ms).
3b. Subir en un fotograma trozos de 2 regiones cuesta ≤ 2 ms de CPU en p99 (SP-8: 1,37), y ninguna edición se queda sin `Edited` (captura).
3c. Con el escalón del terreno activo (R5), sin tirones al entrar ni al salir (SP-8: `mesh_size` y `mesh_lods` cambian en ejecución sin tirones) y sin diferencia visible en la vista media (capturas `l8-media-nivel0/9`, revisión del usuario).
3d. En la GPU mínima (nivel GTX 1660, R10), ≥ 30 fps en todos los casos de D11, también en tormenta a 50x (R6); en la de referencia, 60 fps.
4. Caminos: los casos del catálogo de uniones se ven sin huecos ni costuras sobre el terreno real (captura), y una tesela regenerada es igual byte a byte a la reconstruida.
5. Fantasma del peor plano de CA-83: ≤ 1 ms de CPU de malla en el percentil 95 y coincide con lo construido tras el clic (captura antes y después).
6. Ningún archivo de `Game` fuera del adaptador nombra tipos de Terrain3D (test de arquitectura o búsqueda en CI).
7. La cámara no queda nunca bajo el terreno ni bajo el agua en la prueba de crecida (tests de `Presentation` con réplica y cotas de agua sintéticas).
8. Construir la vista de 4 km desde `FullSnapshot` en ≤ 5 s.

## Propagaciones
Para la sesión principal; no se aplican aquí.
- **ADR-0008** (nota posterior): centro de celda (D2) y coste por trozo (tras SP-8) dejan de estar «sin verificar».
- **ADR-0010** (nota posterior): cota máxima de la superficie del agua por trozo en la publicación (D12), si se aprueba P14.
- **ADR-0001** (nota posterior): solo si `WaterChunkSummary` no lleva esa cota.
- **Registro TR:** TR-terra-001, TR-cam-004, TR-min-007, TR-trazado-007 y TR-camara-006 pasan a `resuelto` al aprobar; TR-render-001 y TR-render-003, a `parcial`: costuras sin revisar (P17) y GPU mínima (R10) estimada sin medir.
- **`vision-general.md`:** tabla de APIs (Terrain3D: visual verificada en SP-8, con los dos hallazgos de D1).
- **`rendimiento.md`:** tabla medida de D11 (sustituye a la hipótesis U4), GPU mínima y fps por escalón de equipo (R6, P13), equipo de referencia provisional (R3).
- **ADR-0001** (nota posterior): llama «máquina de referencia» al portátil; R3 lo hace provisional. Y «el agua decide la GPU mínima» (83–91 % de la GPU del fotograma).
- **ADR-0011** (nota posterior única para ADR-0017, 0018 y 0019, al aprobarlos): `IPresentationView` gana de este ADR los planos de recorte (`ClipPlanes`, D6) y las marcas por celda de `ToolPreview` (D10).
- **Especificaciones** (`caminos`, `terraformacion`, `mineria`, `herramientas-de-trazado`, `camara-y-controles`, `generacion-del-mapa`): su «Pendiente de arquitectura» de render queda resuelto por este ADR al aprobarlo.
- **Datos de presentación nuevos** (nombres provisionales): `terrain_upload_regions_per_frame_max`, `terrain_uploads_per_frame_max`, `terrain_degraded_mesh_size`, `terrain_degraded_mesh_lods`, resolución del campo de distancias, colores por sustrato, distancias de LOD en píxeles. Se retiran `terrain_lod_distance_scale` y `road_detail_distance_scale`.

## Revisión previa (sin subagentes, por las reglas de la sesión)
- **Godot y C#:** el adaptador único y `RenderingServer` para mallas dinámicas son idiomáticos; el riesgo real es el complemento GDExtension desde C# en lo no medido. Respeta la separación: `Presentation` no ve Godot; `Game` no decide formas.
- **Coherencia con la arquitectura:** no contradice ningún ADR aprobado; concreta el tope que ADR-0010 le delega y el dibujo que ADR-0016 y ADR-0020 le delegan. Cobertura de TR completa salvo lo marcado parcial.
- **Sincronía con las especificaciones:** NOT ASSESSED en detalle (lectura por secciones). Los nombres de parámetros citados (`distancia_max_m`, `distancia_vision_m`, `tamano_tramo_m`, `altura_min_sobre_suelo_m`) son los de las especificaciones en su redacción actual; los identificadores nuevos van en inglés (ADR-0026).
- **Revisión independiente (2026-12-06; NOT ASSESSED en cifras, CONCERNS en diseño):** corregidos I2 (a) a (d) en la tabla de D11 y la referencia cruzada con ADR-0019 y ADR-0018 en «Dependencias» (I4). Sigue sin medir todo lo que espera a SP-8.
- **Corrección del 2026-12-07 (SP-8 y ronda 11):** D1, D6, D7, D9 y D10 confirmados con medida; D3 reescrito (regiones y escritura directa); D11 con la tabla medida, el escalón conservado (R5) y la GPU mínima con 30 fps (R6). Veredicto propio: **CONCERNS** menores (capturas sin revisar, un solo equipo, greybox; modelo de GPU mínima por confirmar).

## Preguntas abiertas
- `[PREGUNTA]` **Revisión visual** de las capturas de SP-8 (P17: T3 costuras; T1, T4 y el escalón del terreno). Disparador: la primera historia que dibuje el terreno, antes de cerrarla con captura.
- `[PREGUNTA]` **Equipo de referencia definitivo y GPU mínima medida** (P16 y P13; ADR-0002 P9). Disparador: cuando haya otro equipo en el que medir.

## Preguntas resueltas
Decididas por el usuario o asumidas al aprobar (2026-12-07); la primera opción de cada una es la elegida. P16 y P17 siguen arriba.
1. **P1. Decidido por el usuario, 2026-12-06 (U7):** SP-8 antes de aprobar, y ADR-0017, 0018 y 0019 se aprueban juntos.
2. **P2 (D1).** `[asumida por el usuario al aprobar (2026-12-07) — Terrain3D detrás de ITerrainView]` (a) Terrain3D 1.1.0; (b) mallas propias por trozo; (c) terreno propio por desplazamiento en GPU.
3. **P3 (D2).** `[asumida por el usuario al aprobar (2026-12-07) — altura en el centro de la celda]` (a) un punto por celda en su centro; (b) vértices en las esquinas con media de cuatro celdas.
4. **P4 (D3).** `[asumida por el usuario al aprobar (2026-12-07) — tope de 2 regiones y 32 trozos por fotograma, escritura directa en la imagen (SP-8)]` (a) regiones tocadas y trozos en datos; (b) tope por tiempo; (c) regiones de 256 o 512 (sin medir).
5. **P5 (D3).** `[asumida por el usuario al aprobar (2026-12-07) — sin transición de altura en el MVP]` (a) cambio de una vez; (b) transición corta en la vista.
6. **P6 (D3).** `[asumida por el usuario al aprobar (2026-12-07) — color por sustrato en greybox]` (a) color por sustrato ahora, texturas con el arte; (b) texturas y mezclas desde el principio.
7. **P7 (D4).** `[asumida por el usuario al aprobar (2026-12-07) — sin colisión del terreno]` (a) sin colisión; (b) colisión alrededor de la cámara; (c) colisión completa.
8. **P8 (D5).** `[asumida por el usuario al aprobar (2026-12-07) — acequia como malla aparte, sin agujerear el terreno]` (a) malla sobre el terreno; (b) agujero más malla.
9. **P9 (D6).** `[asumida por el usuario al aprobar (2026-12-07) — faldón que prolonga el borde]` (a) faldón; (b) corte y niebla; (c) relieve de relleno generado.
10. **P10 (D7).** `[asumida por el usuario al aprobar (2026-12-07) — caminos pintados en el terreno con campo de distancias]` (a) campo de distancias por teselas en el sombreador del terreno; (b) malla con borde difuminado; (c) calcomanías.
11. **P11 (D9).** `[asumida por el usuario al aprobar (2026-12-07) — fantasma como malla dinámica]` (a) malla dinámica; (b) proyección en el sombreador del terreno; (c) calcomanías.
12. **P12 (D10).** `[asumida por el usuario al aprobar (2026-12-07) — malla de superposición propia]` (a) malla de rejilla por trozo con textura de datos; (b) canal extra en el sombreador del terreno.
13. **P13 (D11). La tabla: decidido por el usuario, 2026-12-06 (U4)**, y sustituida por lo medido en SP-8 (2026-12-07). **GPU mínima: decidido por el usuario, 2026-12-07 (R6):** se fija y se aceptan 30 fps como mínimo, con una GPU por debajo de 0,75 veces la RTX 4070 Laptop. **Modelo confirmado por el usuario, 2026-12-07 (R10):** nivel GTX 1660 (≈ 0,45×) con ≥ 30 fps en todo; recomendada RTX 3060 / RX 6600 a 60 fps salvo tormenta a 50x; referencia a 60 fps (tabla de D11, estimada sin medir).
14. **P14 (D12).** `[asumida por el usuario al aprobar (2026-12-07) — cota máxima por trozo desde el resumen del agua]` (a) resumen por trozo en la publicación; (b) lectura asíncrona de una ventana pequeña; (c) ignorar el agua en el MVP.
15. **P15 (D11). Decidido por el usuario, 2026-12-07 (R5): se conserva el escalón del terreno**, el último de la escalera de ADR-0019 D6 (ahorra ≤ 0,27 ms; la recomendada de SP-8 era quitarlo). Con `mesh_size` y `mesh_lods` de Terrain3D; sin el camino liso, que no ahorra nada.
16. **P16. Equipo de referencia. Decidido por el usuario, 2026-12-07 (R3), provisional:** el portátil de los spikes; las cifras de D11 son provisionales. El definitivo sigue abierto (ver «Preguntas abiertas»).
17. **P17. Revisión visual** de las capturas de SP-8: sigue abierta (ver «Preguntas abiertas»).

## Decisión del usuario
**2026-12-07: aprobado** («Aprobar los seis»), asumiendo las recomendadas aplicadas. Decidido el 2026-12-06 (novena ronda de `production/informes/decisiones-2026-12-05.md`):
- **U4:** la tabla del fotograma de D11 se corrige con las cifras reales (agua con humedad 5,6 ms a 50x, clima 1 ms en fila propia, tormenta, degradación de terreno e instancias, filas de CPU).
- **U7:** SP-8 antes de aprobar ADR-0017, 0018 y 0019, los tres juntos.

Decidido el 2026-12-07 (ronda 11, `production/informes/decisiones-2026-12-07.md`):
- **R3:** equipo de referencia provisional, el portátil.
- **R5:** se conserva el escalón de degradación del terreno (P15).
- **R6:** GPU mínima fijada con 30 fps aceptables, por debajo de 0,75× la RTX 4070 Laptop (P13).
- **R10:** GPU mínima del nivel de una GTX 1660 (≈ 0,45×) con ≥ 30 fps en todo; recomendada RTX 3060 / RX 6600; 60 fps en la referencia. Estimación sin medir.

## Notas posteriores
- **2026-12-07 (admin; `revision-arquitectura-2026-12-07.md`, H1, H2, H5, M6 y M7, y decisiones del usuario R16 y R18; no cambia ninguna decisión D# ni el texto anterior).**
  1. **H1 y R16 — el agua escala con el fps objetivo (D11).** La tabla de GPU mínima divide los ms del agua por el rendimiento relativo, como si crecieran en una GPU lenta; con el presupuesto fijo en ms de ADR-0001 D14 no crecen: lo que cae es la **velocidad del mundo**. **Decidido por el usuario (R16): el presupuesto del agua escala con el fps objetivo, y se acepta que el agua vaya más lenta en equipos débiles.** **Cuánto** se define en la primera historia de agua, con una tabla de velocidad del agua por escalón de GPU; hoy ningún documento la da. ADR-0001 llama «mínima» a la RTX 3060 / RX 6600: desde R10 es la **recomendada** de este D11. Sin comprobar: a 30 fps cada fotograma lleva el doble de pasos que a 60 y SP-7b no separó el coste por paso, así que los ≈ 22,4 ms de la mínima podrían quedarse cortos. El fps objetivo es opción del jugador (R18; nota en ADR-0019).
  2. **H2 — canales de pintura que suben por D3.** ADR-0018 D2 (herbácea) y ADR-0019 D9 (escarcha y reverberación) piden «un canal más de la pintura del terreno (ADR-0017 D3)», y D3 solo sube alturas y sustrato (`UploadChunk(heights, surfaceIds)`), con tope de 2 regiones y 32 trozos por fotograma. **Estos tres canales no tienen vía, cuantización ni presupuesto.** La herbácea cambia a diario en todo el mapa: a 4 km, 15.625 trozos ÷ 32 ≈ 488 fotogramas (≈ 8 s, con el día de 12 s a 50x); **a 8 km, 62.500 trozos ≈ 32 s: la cola no se vacía nunca a 50x.** Mientras dura, cada región tocada suma ≈ 0,5 ms de CPU y 0,6–0,8 ms de GPU (SP-8, T2), compitiendo con la terraformación (criterio 2). Vía propuesta por la revisión, **sin decidir**: textura propia por región, subida entera una vez al día fuera del tope de trozos, y no la imagen de color de Terrain3D; `ITerrainView` crece para ello. `[PREGUNTA: aplicada la recomendada de la revisión como propuesta; se cierra y se mide en la primera historia de terreno]`
  3. **H5 — criterio 3b.** El «SP-8: 1,37» ms de p99 es con **2 trozos**, uno por región. El tope de 32 trozos repartidos en 2 regiones **no se ha medido** (≈ 1,7 ms por extrapolación); con una sola región, 32 trozos dieron p99 0,99 ms.
  4. **M7 — subidas durante una obra.** La tabla de D11 no tiene las regiones que se suben mientras se edita el terreno: con el tope de 2, hasta **+1,6 ms de GPU** por fotograma durante una terraformación grande, fuera de la «Suma». Cabe en el margen del portátil; en la GPU mínima no está comprobado.
  5. **Preguntas abiertas que faltaban (M6):** `[PREGUNTA]` si `WaterChunkSummary` lleva la cota máxima de superficie (D12). **Respondida después de escribirse el ADR:** la nota del 2026-12-07 de ADR-0001 la añade al resumen; queda comprobarlo en la historia de la cámara y el agua.
- **2026-12-07 (admin; decisión del usuario R21, `production/informes/decisiones-2026-12-07.md`; no cambia ninguna decisión D# ni el texto anterior).** Cierra la `[PREGUNTA]` del punto 2 (H2) de la nota anterior. **Decidido por el usuario: en D3, cada canal de pintura (herbácea diaria, escarcha y reverberación) tiene su propia cuota y su propio tope**, aparte de los de alturas y sustrato (2 regiones y 32 trozos por fotograma). **La herbácea diaria se reparte en varios fotogramas.** Las cifras de cuota y tope, la cuantización y la forma de la subida (incluida la textura propia que propuso la revisión) siguen sin fijar y se **miden en la primera historia de terreno**, también frente al caso de 8 km a 50x. Cruzada en ADR-0018 y ADR-0019.
- **2026-12-28 (admin, con permiso del usuario; bordes que siguen la forma dibujada, D37; `prototypes/spike-suavizado-terrain3d/INFORME.md`).** (1) Lo excavado con una forma se dibuja con un campo por teselas, con el esquema de D7: distancia con signo al borde dibujado y cota del fondo, cada 0,5 m. (2) A Terrain3D se le sube el suelo sin excavar en esas casillas (altura, color y hierba); el sombreador recorre el rayo de la cámara hasta el talud o el fondo y escribe su profundidad. (3) La lámina sigue siendo la única que dibuja agua y recorta su borde contra la misma forma. (4) **D2 cambia en un punto:** en lo excavado, la altura dibujada deja de ser la de la casilla; lo que se apoya en el suelo lee la altura de la forma. (5) D5 no cambia: la acequia de menos de 2 m sigue aparte. (6) Alternativas descartadas: hundir la malla teselada (deja dientes) y pintar sin relieve (sin hueco, y tapa los objetos de dentro). Condición: terreno ≤ 2 ms de GPU medido en el valle real.
- **2026-12-29 (admin, con permiso del usuario; opción E de `prototypes/aspecto-acequia/INFORME.md`).** (1) **D5 cambia:** la acequia de 0,5 y 1 m no es una malla aparte; el sombreador del terreno la talla por píxel con la técnica de la nota del 2026-12-28, cuyo punto 5 queda sin efecto. (2) Tiene un campo propio por teselas, sacado del trazo y las soleras publicados: distancia al pie del talud y cota del fondo, cada 0,25 m. (3) El terreno no baja en sus celdas: se sube tal cual, sin rellenar nada. (4) Su agua la dibuja una cinta a lo largo del trazo, con el nivel de las celdas de la cadena y recortada por la misma forma; la lámina sigue dibujando el resto, también lo que rebosa. (5) Condición: terreno ≤ 2 ms de GPU en el valle real. Si no cabe, la reserva es pintarla sin relieve (opción A).
- **2026-12-29 (admin, decisión del usuario; presupuesto de GPU del terreno).** El límite del terreno en el valle pasa de **2 ms a 2,5 ms**, para que quepan las acequias talladas sin quitar la sombra del terreno: las sombras se quedan (afectarán a la ecología). Sustituye a la condición «≤ 2 ms» de las notas del 2026-12-28 y del 2026-12-29. Se abre una investigación de optimización para recuperar margen. Medidas: `production/informes/evidencias/obras-hidraulicas-017a/`.
- **2026-12-29 (admin, con permiso del usuario; `docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md`; sin cambiar el texto anterior).** En D5 y en la nota de la opción E, donde dice acequia «de 0,5 y 1 m», léase **de 0,2 a 1 m**. El campo actual (distancia al pie del talud cada 0,25 m) solo vale desde unos 0,3 m: por debajo, la acequia desaparece a trozos. Qué guarda el campo para los anchos pequeños lo decide el prototipo 042 de obras hidráulicas (recomendada: distancia al eje con signo, con el ancho y el hondo, sin más memoria). El límite de 2,5 ms no cambia.
- **2027-01-01 (admin, decisión del usuario; `prototypes/ancho-minimo-acequia/INFORME.md`; sin cambiar el texto anterior).** En D5, el campo de las acequias (punto 2 de la nota de la opción E) queda así: cada muestra, cada 0,25 m, guarda cuatro enteros de 16 bits (distancia al eje con signo, dirección del eje y turno, ancho y punta, solera); el hondo elegido no va en el campo y el talud va de la solera al terreno; pie `mín(0,15 m, 0,3 × ancho)`; avance del rayo de un cuarto del ancho. La medida de GPU se repite en reposo.
