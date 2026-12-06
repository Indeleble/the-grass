---
titulo: ADR-0017 — Render del terreno y de sus ediciones
sistema: transversal
estado: borrador
fecha: 2026-12-06
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/rendimiento.md, docs/20-arquitectura/revision-arquitectura-2026-12-02.md, docs/30-investigacion/spike-terreno-agua-caminos.md, prototypes/geometria-uniones/README.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/10-sistemas/produccion/mineria/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md, docs/10-sistemas/interfaz/camara-y-controles/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0016-geometria-compartida.md, docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md]
sustituye:
---

# ADR-0017 — Render del terreno y de sus ediciones

**Corregido el 2026-12-06 (`sesion/corregir-adr`)** tras la revisión de arquitectura independiente ([`revision-arquitectura-2026-12-06.md`](../20-arquitectura/revision-arquitectura-2026-12-06.md): I2, I4 y G2) y las decisiones del usuario del mismo día (novena ronda de `production/informes/decisiones-2026-12-05.md`): **U4**, la tabla del fotograma de D11 se corrige con las cifras reales; **U7**, SP-8 se hace antes de aprobar ADR-0017, ADR-0018 y ADR-0019, que se aprueban juntos. Lo decidido va marcado «decidido por el usuario, 2026-12-06»; lo demás sigue como `[PREGUNTA: aplicada la recomendada …]`. Sigue en borrador.

## Resumen
El valle (4 km en el MVP, hasta 8 km) tiene que verse entero, cambiar cuando la simulación lo edita (terraformación, tajos, caminos, acequias) y mostrar antes del clic lo que se va a construir. Se propone dibujar el terreno con Terrain3D detrás de una interfaz propia `ITerrainView` en `Game`, subir las ediciones por trozos con tope por fotograma, pintar los caminos en el propio terreno con el campo de distancias del enfoque C y dibujar el fantasma como malla dinámica a partir de los polígonos de ADR-0016. Todo punto con alternativa razonable queda como `[PREGUNTA]` con la recomendada aplicada; varias cifras dependen de un spike de render (SP-8) que no está hecho.

## Fecha de la decisión
Pendiente (borrador del 2026-12-06).

## Última verificación
2026-12-06: contrastado con los ADR 0001, 0008, 0010, 0011, 0016 y 0020 aprobados, con el spike `spike-terreno-agua-caminos` (parte B) y con la documentación de Godot 4.7 por Context7 (lo que se pudo; ver «Compatibilidad con el motor»).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-render-001 | Terreno: Terrain3D o sistema propio; LOD por trozos sin costuras con la inclinación de F7; instanciado de plantas; LOD del valle entero hasta `distancia_max_m` sin saltos, con planos de recorte y niebla | D1 (motor del terreno), D2 (contrato), D6 (LOD, recorte, niebla y relleno). El instanciado de plantas es de ADR-0018. **Parcial hasta SP-8**: el LOD a 8 km y la actualización visual no están medidos |
| TR-render-003 | Presupuesto del fotograma repartido entre agua, terreno, vegetación, edificios, sombras e interfaz | D11: propuesta de reparto, provisional, corregida con lo medido en SP-7b (agua con humedad), con el clima en fila propia y con una columna de tormenta. **Parcial**: la GPU mínima y las cifras las cierra el usuario tras SP-8 |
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
| Qué probar antes de dar por buena la decisión | SP-8 (ver «Spike»): captura de la actualización visual, LOD a 8 km, coste de subida por trozo de 16 × 16, sombreador con campo de distancias, fantasma en el peor plano de CA-83 |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0008 (rejilla, celda de 2 m, trozos de 16 × 16, versiones), ADR-0010 (réplica por trozo, `ViewMirror`, tope de subidas, agua visible), ADR-0011 (`Presentation` sin Godot, `IPresentationView`), ADR-0016 (polígonos de tramos y uniones, fantasma, `Mm2`), ADR-0020 (trazo publicado de la acequia), ADR-0001 (texturas del agua; máquina de referencia), ADR-0013 (la humedad cuenta en el presupuesto de agua del fotograma). Todos aprobados |
| Referencias cruzadas con borradores | **ADR-0019** (borrador): este ADR lo cita en D6 (color de la niebla), D9 (material de las marcas, su D7) y D11 (escalera de degradación, su D6; sombras, cielo y clima de la tabla). **ADR-0018** (borrador): D7 y D8 (mallas instanciadas), D10 (reutiliza la malla de superposición) y D11 (instancias de la tabla y su degradación, su D12). A su vez ADR-0018 y ADR-0019 dependen de este. No es una dependencia jerárquica: **los tres se aprueban en la misma tanda** |
| Permite | ADR-0018 (las instancias se apoyan en la altura de la réplica y en la malla de superposición de D10), ADR-0019 (sombras sobre el terreno, niebla) |
| Bloquea | La primera épica de Presentación con terreno; las historias de dibujo de caminos, de la vista previa de las herramientas y de la cámara frente al terreno |
| Nota de orden | No bloquea la Base ni la simulación. **SP-8 se hace antes de aprobarlo, y se aprueba junto con ADR-0018 y ADR-0019** (decidido por el usuario, 2026-12-06, U7). Pide notas en ADR-0010 (D12, cota del agua) y en ADR-0011 (superficie ampliada de `IPresentationView`, una sola nota para los tres ADR) y cierra dos «sin verificar» de ADR-0008 (centro de celda o vértice; coste por trozo) |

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

## Decisión
`[PREGUNTA]` en todos los puntos con alternativa: el usuario decide. Cada punto dice su recomendada, que es la que queda aplicada en el borrador; las alternativas están más abajo.

### D1. Con qué se dibuja el terreno
**Recomendada: Terrain3D 1.1.0 detrás de `ITerrainView`.** Es lo que recomienda el spike: más barato por edición, y trae LOD, materiales, sombras y recorte ya hechos. El complemento se fija a una versión concreta, se incluye en el repositorio como dependencia de terceros (59 MB con todos los binarios; solo se versionan los de las plataformas que se publican) y nadie fuera de su adaptador lo nombra. `[PREGUNTA: aplicada la recomendada — Terrain3D detrás de ITerrainView; ver P2]`

Añadir Terrain3D es una dependencia nueva: la aprueba el usuario al aprobar este ADR (regla del proyecto).

### D2. `ITerrainView`: contrato y correspondencia con la rejilla
- `ITerrainView` vive en `Game`, es interna y es lo único que conoce el resto de `Game` del terreno. Su adaptador (`Terrain3DView`) es el único archivo que usa tipos de Terrain3D. Un adaptador propio (`ChunkMeshTerrainView`) podría sustituirlo sin tocar a nadie más.
- **Entrada:** trozos de la réplica (`ViewMirror`), nunca la rejilla de trabajo. Capas que consume: relieve (alturas) y columna superficial (sustrato visible).
- **Unidades:** la altura pasa de `int32` en 0,1 mm a `float` en metros al subirla, y solo ahí. Ningún `float` de la vista vuelve a la simulación.
- **Centro de celda o vértice** (pendiente de ADR-0008): **recomendada: un punto de altura por celda, situado en el centro de la celda.** El terreno dibujado tiene un vértice en cada centro (2000 × 2000 puntos a 4 km) y se desplaza media celda (1 m) respecto al origen del mapa; entre centros interpola el motor. La altura que ve el jugador en el centro de una celda es exactamente la de la simulación. La franja de media celda del borde del mapa la cubre el relleno de D6. `[PREGUNTA: aplicada la recomendada — altura en el centro de la celda; ver P3]`
- **Regiones:** `region_size` 1024 (2048 m con celda de 2 m): 4 regiones a 4 km y 16 a 8 km. Se fija después de añadir el nodo al árbol (hallazgo del spike).
- **Altura para el resto de la vista:** las instancias, los colonos, el fantasma y la cámara leen la altura de la réplica con una única función de `Presentation` (`TerrainHeightSampler`, interpolación bilineal entre centros), no del motor del terreno ni de la física. Así lo dibujado encima coincide con el terreno con cualquier adaptador.

### D3. Subida de las ediciones
- Cada fotograma, `Game` pide a `ViewMirror` los trozos sucios de relieve y de columna, **como mucho `terrain_uploads_per_frame_max` por fotograma**, y los sube al adaptador. El valor es un dato de presentación, provisional **4 trozos por fotograma** (un trozo de 16 × 16 equivale a cuatro ediciones de 8 × 8 del spike: 16 ediciones ≈ 1,75 ms). Lo fija SP-8 con el criterio «≤ 2 ms de CPU por fotograma en subidas». `[PREGUNTA: aplicada la recomendada — tope por número de trozos, provisional 4; ver P4]`
- **Orden:** primero los trozos dentro del campo de visión, de más cerca a más lejos del pivote; después el resto. Ningún trozo sucio se descarta: la réplica está siempre al día y lo que se reparte es la subida (ADR-0010 D4).
- **Agrupación:** los trozos de un fotograma se escriben todos y después se llama **una vez** a la actualización de las regiones tocadas. Nunca se actualizan todas las regiones (28 ms por fotograma en el spike).
- **Un tramo de terraformación** (4 m) y **un tajo de minería** tocan uno o dos trozos: caben en un fotograma. Una obra grande que termina muchos tramos a 50x se ve llegar a lo largo de varios fotogramas; es el coste aceptado del tope.
- **Transición suave de altura** (terraformación, requisitos visuales, opcional): no se hace en el MVP; el cambio se ve de una vez. `[PREGUNTA: aplicada la recomendada — sin transición en el MVP; ver P5]`
- **Carga y partida nueva:** el `FullSnapshot` se sube por regiones enteras, fuera del tope, con la pantalla de carga delante; objetivo ≤ 5 s a 4 km (ADR-0009 D13).
- **Pintura del terreno:** el sustrato visible de la columna superficial se sube con el mismo trozo. En greybox, un color por sustrato (de los datos de presentación del sustrato) en el mapa de color del terreno; el talud excavado se pinta con el estrato que queda a la vista, que es lo que publica la columna. Las texturas finales y sus mezclas quedan para el arte, con el mismo dato. `[PREGUNTA: aplicada la recomendada — color por sustrato en greybox; ver P6]`

### D4. Colisión del terreno
**Recomendada: sin colisión del terreno en el MVP.** Nada del diseño la necesita: el picking va contra la rejilla de alturas (TR-camara-001), los colonos se mueven por la simulación y su altura sale de la réplica (ADR-0010 D7), y la cámara usa la réplica (D12). Así desaparecen los 22 ms de `Collision.Update`. Si más adelante algo necesita física contra el suelo, se añade en un ADR nuevo con el modo de colisión alrededor de la cámara. `[PREGUNTA: aplicada la recomendada — sin colisión del terreno; ver P7]`

### D5. Acequias y canal fino
La rejilla de 2 m no puede tallar una zanja más estrecha que la celda (spike B4). **Recomendada: la acequia es geometría aparte**, una malla de zanja generada a lo largo del trazo publicado (ADR-0020), con su ancho real, sus dos cajeros y su solera, apoyada sobre el terreno con la altura de la réplica; el terreno no se agujerea. El agua dentro de la zanja la dibuja el render del agua con el calado de las celdas de la cadena, recortado al ancho de la zanja por la propia malla. Las mallas se agrupan por trozo de vista y se regeneran solo los trozos cuyo trazo cambia. La zanja con solera por debajo del terreno se ve porque los cajeros sobresalen lo justo o porque la simulación ya bajó las celdas; cuál de las dos lo decide la captura de SP-8. `[PREGUNTA: aplicada la recomendada — malla aparte sin agujerear el terreno; ver P8]`

### D6. LOD, distancia, recorte y relleno
- **LOD del terreno:** el del motor del terreno (niveles alrededor de la cámara, sin costuras). No se escribe LOD propio. Criterio: a `distancia_max_m` con la inclinación de F7 no se ven costuras ni saltos (captura) y el terreno cabe en su parte del fotograma (D11).
- **Planos de recorte:** `Presentation` calcula por fotograma el plano cercano y el lejano a partir de la distancia efectiva de la cámara (cercano proporcional a la distancia, lejano = `distancia_vision_m`), para que caminos, zanjas y agua no parpadeen sobre el terreno de lejos; `Game` los aplica a `Camera3D`. La relación lejano / cercano no pasa de un tope técnico (constante con comentario).
- **Niebla:** lo dibujado llega hasta `distancia_vision_m` y se pierde en la niebla; la distancia de niebla sale de ese dato y su color lo da ADR-0019.
- **Fuera del mapa:** **recomendada: un faldón**, una malla sencilla y fija que prolonga el borde del mapa hacia fuera con la altura del borde, hasta `distancia_vision_m`, sin simulación, sin plantas y sin agua simulada, con el mismo material del terreno. Se genera una vez al cargar. `[PREGUNTA: aplicada la recomendada — faldón que prolonga el borde; ver P9]`

### D7. Caminos
**Recomendada: el enfoque C aprobado, pintado en el terreno.** Los caminos de tierra no tienen malla propia: el sombreador del terreno lee un **campo de distancias con signo** del contorno de las piezas (ADR-0016 D4) y pinta la superficie del camino y su borde irregular; el terreno ya está aplanado bajo la huella por la simulación. Así el camino hereda el LOD, las sombras y la cota del terreno, y no hay parpadeo entre dos superficies.
- **Campo de distancias por trozos de vista:** una tesela por trozo de 32 m, generada en `Game` a partir de las piezas publicadas que tocan el trozo (red de caminos como objeto inmutable, ADR-0010, nota de ADR-0016). Resolución provisional 0,25 m por texel (128 × 128 por tesela, 1 byte). Solo existen las teselas de los trozos con camino.
- **Actualización localizada (TR-cam-004):** al cambiar la red, se regeneran solo las teselas de los trozos que tocan las piezas con identificador cambiado (las piezas llevan identificador estable). Una tesela regenerada entera es igual a la que saldría de regenerar todo: no hay estado incremental que pueda derivar.
- **Uniones:** no hay tratamiento aparte: el campo se calcula sobre la unión de las piezas, que comparten vértices, así que no hay costuras entre tramo y unión ni entre teselas (cada tesela calcula con un margen de sus vecinas).
- **LOD:** de lejos se usa una tesela reducida (mipmap); más allá de una distancia en píxeles, el camino es una franja de color sin borde irregular.
- **Pasarelas, muros y firmes futuros** (lo que tiene volumen) son mallas instanciadas de ADR-0018, no pintura.
- **Barro, desgaste y uso:** entran como un canal más de la misma tesela cuando su historia los pida; no cambia la técnica.
- **Tope:** las teselas regeneradas por fotograma comparten presupuesto con D3 (provisional, 2 teselas por fotograma).

`[PREGUNTA: aplicada la recomendada — caminos pintados en el terreno con campo de distancias por teselas; ver P10]`. Depende de que el sombreador de Terrain3D pueda leer una textura nuestra (sin verificar): si SP-8 dice que no, la alternativa aplicable sin cambiar de motor es la malla con borde difuminado (alternativa D7-2).

### D8. Tajos de minería y otras ediciones
Un tajo es una edición de relieve y de columna: llega por la réplica y sube por D3, sin camino propio (TR-min-007). La pared de roca y el escalón de tierra se ven como terreno, con el sustrato que publica la columna. Los muros de contención son mallas instanciadas (ADR-0018).

### D9. Dibujo del fantasma (lo que se traza con forma libre)
- `Presentation` entrega en `IPresentationView.Preview` (`ToolPreview`) las piezas del plano en curso: lista de vértices `Mm2` compartida, índices por pieza, clase por pieza (construible, ajustado, no construible, existente que cambia) y la versión del plano. Es el resultado de ADR-0016 D6, sin transformar.
- **Recomendada: malla dinámica.** `Game` mantiene una malla con una superficie por clase y la reescribe solo cuando cambia la versión del plano o el punto resuelto. Convierte milímetros a `float` relativos a un origen local cercano al cursor, para no perder precisión lejos del origen del mapa. La altura de cada vértice sale de `TerrainHeightSampler` (la cota fina llega después con la consulta, ADR-0016 D6) más un desplazamiento vertical pequeño, constante técnica.
- **Material:** sin sombreado, sin niebla y con desplazamiento de profundidad, como toda marca de interfaz en el mundo (regla 10 de ciclo de luz; el cómo general es de ADR-0019 D7). El color y el patrón por clase salen de los datos de presentación; la clase nunca se distingue solo por el color.
- **Presupuesto (provisional, a medir en SP-8):** ≤ 1 ms de CPU por fotograma para actualizar la malla en el peor plano de CA-83, además de los 2 ms de geometría de ADR-0016; ≤ 0,3 ms de GPU.

`[PREGUNTA: aplicada la recomendada — fantasma como malla dinámica; ver P11]`

### D10. Planos por celdas y marcas sobre el terreno: malla de superposición
Lo que se define por celdas o por caras (plano de terraformación, celdas inválidas de un edificio, zona en curso, caras de una acequia en curso) no se dibuja con piezas sino con una **malla de superposición**: por cada trozo visible que tenga algo que mostrar, una malla de rejilla de 16 × 16 celdas apoyada en el terreno (alturas de la réplica) con un material sin sombreado que lee una **textura de datos** de 16 × 16 (o 32 × 32 para caras) con el índice de clase de cada celda. Es independiente del motor del terreno: no toca su sombreador. ADR-0018 reutiliza esta misma malla para el contorno de zonas y el relleno de las capas de información.
- Solo existen las mallas de los trozos con contenido; se reutilizan de un conjunto fijo.
- El plano de terraformación llega de la consulta (ADR-0016 D9) y se aplica a las texturas cuando llega; el contorno del plano va por D9.
- De lejos (más de un umbral en píxeles por celda) la malla del trozo pasa a un solo cuadrilátero con la misma textura.

`[PREGUNTA: aplicada la recomendada — malla de superposición propia, sin tocar el sombreador del terreno; ver P12]`

### D11. Reparto del fotograma (TR-render-003)
No hay cifras medidas del render: esto es una **hipótesis para que SP-8 tenga con qué comparar**, no un presupuesto aprobado. **Tabla corregida con las cifras reales (decidido por el usuario, 2026-12-06, U4):** el agua con humedad a 50x, el clima en fila propia, las filas de CPU que faltaban y una columna de tormenta que dice qué degrada cada parte. A 60 fps (16,6 ms), en la máquina de referencia de ADR-0001 y 1080p:

| Parte | GPU, 50x con lluvia (ms) | GPU en tormenta (ms) | Qué degrada en tormenta | CPU del hilo principal (ms) | Origen |
|---|---|---|---|---|---|
| Agua (solver, humedad y superficie) | **5,6** | 10 | Nada: es la que sube | — | SP-7b: agua + humedad ≤ 5,6 ms a 50x en estiaje (p99 5,2); ADR-0013 cuenta la humedad en el agua. ADR-0001 D6 y D14: 4 ms sin humedad y 10 ms en tormenta |
| Terreno, caminos y acequias | 2 | 1,7 | LOD del terreno más basto de lejos y camino como franja lisa a menos distancia (abajo) | 2 (subidas, D3 y D7) | Este ADR |
| Instancias (plantas, montones, edificios, colonos) | 3 | 2,4 | Umbrales de nivel acortados (ADR-0018 D12) | 1,5 | ADR-0018 |
| Sombras | 2,5 | 0 | No es degradación: el día de tormenta es día cubierto, la luz directa vale 0 y las sombras están apagadas (ADR-0019 D4) | — | ADR-0019 |
| Cielo, niebla y procesado | 1 | 1 | — | — | ADR-0019 |
| Clima (lluvia, nubes, polvo) | **1** (0 sin lluvia ni polvo) | 0,5 | Partículas a la mitad (ADR-0019 D6, escalón 1) | — | ADR-0019 D9 |
| Interfaz, marcas, fantasma y capas | 1 | 1 | Nada: las marcas no se degradan nunca | 3 (2 de geometría del fantasma, ADR-0016; 1 de malla, D9) | Este ADR, ADR-0016, ADR-0018 |
| `Presentation` (réplica, interpolación, cámara, paneles) | — | — | — | 3 | ADR-0010, ADR-0011 |
| Simulación en el hilo principal | — | — | — | **0,5** | ADR-0002 |
| Captura de la vista previa | — | — | — | **0,5** | ADR-0016 |
| CPU del motor al dibujar (recorte, envío de lotes) | — | — | — | Sin medir; sale del margen | SP-8, punto 8 |
| **Suma** | **16,1** | **16,6** | | **10,5** | |
| **Margen** | **0,5** | **0** | | **6,1** | |

- **A 1x y sin lluvia ni polvo** el agua queda en los 4 ms de ADR-0001 y el clima en 0: la suma de GPU es 13,5 ms y el margen, 3,1 ms. El caso que manda es 50x con lluvia: **0,5 ms de margen de GPU**.
- **En tormenta no cabe sin degradar terreno e instancias.** Con el agua a 10 ms quedan 6,6 ms. Aun sin sombras (el día de tormenta es cubierto) y con las partículas a la mitad, terreno 2 + instancias 3 + cielo 1 + clima 0,5 + interfaz 1 suman 7,5 ms: sobran 0,9 ms, que solo pueden salir del terreno (−0,3) y de las instancias (−0,6). Las cifras de la columna de tormenta son el objetivo de esas dos degradaciones, **sin medir**.
- **Qué degrada el terreno** (escalón 9 de la escalera de ADR-0019 D6, el último): sus niveles de LOD pasan a ser más bastos a partir de una distancia menor y el camino pintado pasa a franja lisa sin borde irregular a menos distancia (D7). Son dos datos de presentación con valor normal y valor degradado (`terrain_lod_distance_scale`, `road_detail_distance_scale`; nombres provisionales). No se degradan: la subida de ediciones (D3), el fantasma (D9), las marcas ni la altura bajo la cámara. Que Terrain3D permita cambiar la distancia de sus niveles en ejecución está **sin verificar** (SP-8, punto 9); si no, el terreno no tiene escalón y sus 0,3 ms salen de las instancias.
- **Quién decide degradar:** la escalera única de ADR-0019 D6 (lógica en `Presentation`, con histéresis). Este ADR solo define qué hace el terreno en su escalón.
- **Sin verificar:** si los 10 ms de tormenta de ADR-0001 D14 incluyen la humedad (SP-7b midió en estiaje); el coste de CPU del motor al dibujar.
- **GPU mínima:** sigue abierta. **Recomendada: no fijarla ahora**; SP-8 mide en la máquina de referencia y estima la gama media de unos 4 años (como hizo ADR-0001), y el usuario la fija después con esas cifras.

`[PREGUNTA: aplicada la recomendada — GPU mínima tras SP-8; ver P13]`

### D12. Cámara frente al terreno y al agua (TR-camara-006)
- La lógica (valores deseados y efectivos, corrección y vuelta suaves, límite duro de `altura_min_sobre_suelo_m`) vive en `Presentation`, como fija ADR-0011, y se prueba sin motor.
- **Terreno:** lee la altura bajo la cámara y bajo el pivote con `TerrainHeightSampler` sobre la réplica. Como la réplica está al día aunque la subida al render vaya repartida, la cámara puede corregirse hasta unos fotogramas antes de que el terreno cambie en pantalla; es invisible con el suavizado.
- **Agua:** la cámara necesita la cota de la superficie bajo ella y bajo el pivote. **Recomendada: la cota máxima de superficie por trozo de agua**, tomada del resumen por trozo que el solver ya lee en cada paso (ADR-0001 D5) y añadida a la publicación como columna de forma A. Es conservadora (la cámara nunca queda bajo el agua), no añade lecturas de la GPU y llega con R pasos de retraso, que el suavizado de la especificación absorbe; el límite duro usa la mayor de los trozos bajo la cámara y sus vecinos. **No se ha comprobado qué campos lleva `WaterChunkSummary`:** si no incluye la cota máxima de superficie, hay que añadirla con una nota en ADR-0001 o pasar a la alternativa D12-2. `[PREGUNTA: aplicada la recomendada — cota máxima por trozo desde el resumen del agua; ver P14]`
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
- Las subidas de trozos por fotograma respetan `terrain_uploads_per_frame_max`, se ordenan por visibilidad y cercanía, y terminan con una sola actualización de las regiones tocadas.
- Una tesela de camino, una malla de zanja o una malla de superposición regenerada es idéntica a la que saldría de regenerarlo todo.
- Las posiciones en milímetros se convierten a `float` en el momento de dibujar, relativas a un origen local.
- Los colores, patrones, distancias y topes de presentación salen de datos; las constantes técnicas llevan comentario.
- Lo visible se verifica con captura (definición de hecho del proyecto).

**No debe nunca:**
- Usar la física o la colisión del motor para saber la altura del terreno o el punto bajo el cursor.
- Actualizar todas las regiones del terreno en un fotograma de juego.
- Leer la rejilla de trabajo de la simulación ni guardar una referencia a una publicación ya devuelta.
- Calcular en `Game` una forma, una unión, una huella o una regla de construcción: las piezas llegan hechas de ADR-0016.
- Devolver a la simulación una altura, una posición o un resultado calculado con `float` de la vista.
- Descartar un trozo sucio por haber superado el tope: se sube en un fotograma posterior.

## Alternativas consideradas
### D1. Motor del terreno
- **1 (recomendada): Terrain3D detrás de `ITerrainView`.** Pros: medido, 6 a 10 veces más barato por edición; LOD, materiales y sombras hechos; MIT; C#. Contras: dependencia de terceros (59 MB con todos los binarios, un mantenedor principal, GDExtension que puede romperse con una versión de Godot); 569 MB a 8 km con celda de 1,5 m; lo visual, el LOD y el sombreador propio están sin verificar.
- **2: sistema propio de mallas por trozo.** Pros: sin dependencia; control total del sombreador (caminos, capas); 104 MB en el spike. Contras: el del spike era un mínimo sin LOD, costuras, materiales ni recorte; 16 ediciones ya ocupan 15 ms; hay que escribir y mantener un terreno entero. Semanas de trabajo antes de ver nada.
- **3: propio por desplazamiento en GPU** (una malla por niveles fija y un sombreador que lee la textura de alturas). Pros: editar es subir una textura; sin dependencia. Contras: sin medir nada; hay que resolver sombras, recorte y precisión; es un proyecto de render propio.
- Por qué 1: es la única opción medida y la que deja el riesgo detrás de una interfaz. Si SP-8 falla en lo visual o en el sombreador, se pasa a 2 o 3 sin tocar el resto.

### D2. Centro de celda o vértice
- **1 (recomendada): punto por celda en su centro.** Pros: la altura de la simulación se ve tal cual; un texel por celda, sin cálculo. Contras: desplazamiento de media celda; un escalón entre dos celdas se ve como rampa de 2 m (no hay paredes verticales; los muros son mallas).
- **2: vértices en las esquinas** (2001 × 2001), con la media de las cuatro celdas. Pros: la celda es un cuadrilátero entero. Contras: suaviza todo escalón, cada edición recalcula vecinos, la altura visible ya no es la de la simulación.

### D3. Tope de subidas
- **1 (recomendada): número de trozos por fotograma en datos.** Simple y determinista para las capturas. Contra: no se adapta a un equipo lento.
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
- **1 (recomendada): pintados en el terreno con campo de distancias (enfoque C).** Pros: es el aspecto aprobado; sin parpadeo; LOD y sombras del terreno. Contras: exige leer una textura propia en el sombreador del terreno (sin verificar en Terrain3D); memoria de teselas (16 KB por trozo con camino a 0,25 m).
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

## Riesgos
- Terrain3D no actualiza la pantalla con la actualización parcial, o su sombreador no admite texturas propias → SP-8 lo comprueba antes de aprobar; alternativas D1-2/3 y D7-2 detrás de la misma interfaz.
- Una versión nueva de Godot rompe el complemento → versión fijada; `/setup-engine upgrade` incluye comprobar Terrain3D; el adaptador propio es el plan B.
- Memoria de Terrain3D a 8 km (16 regiones de 1024) sin medir → SP-8, punto 7; a 4 km son 4 regiones.
- El LOD del terreno muestra saltos con la inclinación de F7 a `distancia_max_m` → captura en SP-8; ajuste de niveles o de `distancia_vision_m`.
- El campo de distancias por teselas deja costuras entre teselas o entre niveles → margen de cálculo por tesela y captura de K1–K4 del prototipo sobre el terreno real.
- El desplazamiento vertical del fantasma se hunde en laderas fuertes o flota de cerca → desplazamiento de profundidad en el material y captura en ladera de 30°.
- El tope de 4 trozos se queda corto a 50x con una terraformación grande (cola de subidas creciente) → SP-8 mide la cola con la obra más grande de las pruebas; alternativa D3-2.
- `WaterChunkSummary` no lleva la cota de superficie → nota en ADR-0001 o alternativa D12-2 (P14).
- El reparto del fotograma de D11 no es alcanzable → es provisional; lo corrige SP-8 antes de que nadie lo cite como aprobado.
- A 50x con lluvia el margen de GPU es de 0,5 ms y en tormenta, de 0 → cualquier parte que se pase obliga a degradar; SP-8 (punto 8) mide el fotograma entero y el usuario decide con esas cifras qué se recorta o si 50x con tormenta admite menos de 60 fps.
- Terrain3D no deja cambiar la distancia de sus niveles en ejecución → el terreno se queda sin escalón de degradación y las instancias cargan con todo el recorte (ADR-0018 D12).

## Rendimiento
- **CPU por fotograma (provisional):** subidas ≤ 2 ms; malla del fantasma ≤ 1 ms; teselas de camino dentro de los 2 ms de subidas.
- **GPU por fotograma (provisional):** terreno, caminos y zanjas ≤ 2 ms a `distancia_max_m` en la máquina de referencia; ≤ 1,7 ms con el escalón de tormenta. El fotograma entero: tabla de D11 (margen de GPU de 0,5 ms a 50x con lluvia y de 0 en tormenta).
- **Memoria:** Terrain3D sin medir a 2 m (el spike: 569 MB a 8 km y 1,5 m, 36 regiones); teselas de camino 16 KB por trozo con camino (50 km de red ≈ 1600 trozos ≈ 26 MB); mallas de superposición, un conjunto fijo.
- **Carga:** construir la vista ≤ 5 s a 4 km (ADR-0009 D13); el spike midió 1,0–1,5 s de regiones a 8 km sin pintura.
- **Guardado:** nada. Todo es derivado de la publicación.

## Determinismo y mods
No afecta al determinismo: nada de esto entra en el estado, en el hash ni en el guardado, y ningún valor de la vista vuelve a la simulación. Las capturas de verificación piden que una tesela, una zanja o una superposición regenerada sea idéntica a la reconstruida. Mods: un mod de datos puede cambiar colores y patrones de presentación; un mod de código no accede a `ITerrainView` ni a Terrain3D (solo `ModApi`).

## Migración
No hay código de terreno en `src/Game`. El prototipo del spike no pasa a `src/`: sirve de referencia para el adaptador.

## Criterios de validación
1. Captura: una edición de un trozo se ve en pantalla en el fotograma en que se sube; la altura mostrada en el centro de la celda coincide con la de la réplica.
2. Con la terraformación más grande de las pruebas a 50x, el fotograma no pierde los 60 fps por las subidas y la cola de trozos sucios se vacía en menos de 2 s reales.
3. A `distancia_max_m` con la inclinación de F7, a 4 km: sin costuras ni saltos visibles (captura revisada por el usuario) y terreno, caminos y zanjas dentro de su parte del fotograma, también con el escalón de tormenta (1,7 ms, o la cifra que deje SP-8).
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
- **Registro TR:** TR-terra-001, TR-cam-004, TR-min-007, TR-trazado-007 y TR-camara-006 pasan a `resuelto` al aprobar; TR-render-001 y TR-render-003, a `parcial` hasta SP-8 y la decisión de la GPU mínima.
- **`vision-general.md`:** tabla de APIs (Terrain3D: visual sin verificar hasta SP-8); SP-8 con los nueve puntos de «Spike», empezando por los puntos 1 y 4 (G2).
- **`rendimiento.md`:** tabla corregida de D11 como hipótesis del fotograma (sustituye a cualquier cita de la anterior, con agua a 4 ms y margen de 3,1).
- **ADR-0011** (nota posterior única para ADR-0017, 0018 y 0019, al aprobarlos): `IPresentationView` gana de este ADR los planos de recorte (`ClipPlanes`, D6) y las marcas por celda de `ToolPreview` (D10).
- **Especificaciones** (`caminos`, `terraformacion`, `mineria`, `herramientas-de-trazado`, `camara-y-controles`, `generacion-del-mapa`): su «Pendiente de arquitectura» de render queda resuelto por este ADR al aprobarlo.
- **Datos de presentación nuevos** (nombres provisionales): `terrain_uploads_per_frame_max`, resolución del campo de distancias, colores por sustrato, distancias de LOD en píxeles.

## Revisión previa (sin subagentes, por las reglas de la sesión)
- **Godot y C#:** el adaptador único y `RenderingServer` para mallas dinámicas son idiomáticos; el riesgo real es el complemento GDExtension desde C# en lo no medido. Respeta la separación: `Presentation` no ve Godot; `Game` no decide formas.
- **Coherencia con la arquitectura:** no contradice ningún ADR aprobado; concreta el tope que ADR-0010 le delega y el dibujo que ADR-0016 y ADR-0020 le delegan. Cobertura de TR completa salvo lo marcado parcial.
- **Sincronía con las especificaciones:** NOT ASSESSED en detalle (lectura por secciones). Los nombres de parámetros citados (`distancia_max_m`, `distancia_vision_m`, `tamano_tramo_m`, `altura_min_sobre_suelo_m`) son los de las especificaciones en su redacción actual; los identificadores nuevos van en inglés (ADR-0026).
- **Revisión independiente (2026-12-06; NOT ASSESSED en cifras, CONCERNS en diseño):** corregidos I2 (a) a (d) en la tabla de D11 y la referencia cruzada con ADR-0019 y ADR-0018 en «Dependencias» (I4). Sigue sin medir todo lo que espera a SP-8.

## Preguntas abiertas
Sin usuario delante: en cada una queda aplicada la recomendada (primera opción), salvo las que el usuario decidió el 2026-12-06 (P1 y la tabla de P13).
1. **P1. Decidido por el usuario, 2026-12-06 (U7):** SP-8 antes de aprobar, y ADR-0017, 0018 y 0019 se aprueban juntos.
2. **P2 (D1).** `[PREGUNTA: aplicada la recomendada — Terrain3D detrás de ITerrainView]` (a) Terrain3D 1.1.0; (b) mallas propias por trozo; (c) terreno propio por desplazamiento en GPU.
3. **P3 (D2).** `[PREGUNTA: aplicada la recomendada — altura en el centro de la celda]` (a) un punto por celda en su centro; (b) vértices en las esquinas con media de cuatro celdas.
4. **P4 (D3).** `[PREGUNTA: aplicada la recomendada — tope por número de trozos, provisional 4]` (a) número de trozos en datos; (b) tope por tiempo.
5. **P5 (D3).** `[PREGUNTA: aplicada la recomendada — sin transición de altura en el MVP]` (a) cambio de una vez; (b) transición corta en la vista.
6. **P6 (D3).** `[PREGUNTA: aplicada la recomendada — color por sustrato en greybox]` (a) color por sustrato ahora, texturas con el arte; (b) texturas y mezclas desde el principio.
7. **P7 (D4).** `[PREGUNTA: aplicada la recomendada — sin colisión del terreno]` (a) sin colisión; (b) colisión alrededor de la cámara; (c) colisión completa.
8. **P8 (D5).** `[PREGUNTA: aplicada la recomendada — acequia como malla aparte, sin agujerear el terreno]` (a) malla sobre el terreno; (b) agujero más malla.
9. **P9 (D6).** `[PREGUNTA: aplicada la recomendada — faldón que prolonga el borde]` (a) faldón; (b) corte y niebla; (c) relieve de relleno generado.
10. **P10 (D7).** `[PREGUNTA: aplicada la recomendada — caminos pintados en el terreno con campo de distancias]` (a) campo de distancias por teselas en el sombreador del terreno; (b) malla con borde difuminado; (c) calcomanías.
11. **P11 (D9).** `[PREGUNTA: aplicada la recomendada — fantasma como malla dinámica]` (a) malla dinámica; (b) proyección en el sombreador del terreno; (c) calcomanías.
12. **P12 (D10).** `[PREGUNTA: aplicada la recomendada — malla de superposición propia]` (a) malla de rejilla por trozo con textura de datos; (b) canal extra en el sombreador del terreno.
13. **P13 (D11). La tabla: decidido por el usuario, 2026-12-06 (U4):** se corrige con las cifras reales antes de SP-8 y sigue siendo hipótesis. `[PREGUNTA: aplicada la recomendada — GPU mínima tras SP-8]` (a) GPU mínima decidida con las cifras de SP-8; (b) fijar ya una GPU mínima (por ejemplo, la gama media de 4 años de ADR-0001) y medir contra ella; (c) 30 fps como mínimo aceptable en la GPU mínima.
14. **P14 (D12).** `[PREGUNTA: aplicada la recomendada — cota máxima por trozo desde el resumen del agua]` (a) resumen por trozo en la publicación; (b) lectura asíncrona de una ventana pequeña; (c) ignorar el agua en el MVP.
15. **P15 (D11).** `[PREGUNTA: aplicada la recomendada — el terreno tiene un escalón de degradación propio, el último]` (a) LOD más basto y camino liso antes, como último escalón de la escalera de ADR-0019 D6; (b) el terreno no se degrada y todo el recorte de tormenta sale de las instancias; (c) aceptar menos de 60 fps en tormenta a 50x.

## Decisión del usuario
El ADR sigue **sin aprobar**. Decidido el 2026-12-06 (novena ronda de `production/informes/decisiones-2026-12-05.md`):
- **U4:** la tabla del fotograma de D11 se corrige con las cifras reales (agua con humedad 5,6 ms a 50x, clima 1 ms en fila propia, tormenta, degradación de terreno e instancias, filas de CPU).
- **U7:** SP-8 antes de aprobar ADR-0017, 0018 y 0019, los tres juntos.

## Notas posteriores
