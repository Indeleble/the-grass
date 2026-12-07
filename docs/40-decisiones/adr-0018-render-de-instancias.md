---
titulo: ADR-0018 — Render de instancias
sistema: transversal
estado: aprobado
fecha: 2026-12-07
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/rendimiento.md, docs/30-investigacion/spike-terreno-agua-caminos.md, docs/30-investigacion/spike-render.md, production/informes/decisiones-2026-12-07.md, docs/10-sistemas/ecologia/vegetacion/especificacion.md, docs/10-sistemas/produccion/recoleccion/especificacion.md, docs/10-sistemas/logistica/almacenamiento/especificacion.md, docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md, docs/10-sistemas/construccion/edificios/especificacion.md, docs/10-sistemas/produccion/zonas/especificacion.md, docs/10-sistemas/interfaz/avisos/especificacion.md, docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md, docs/40-decisiones/adr-0017-render-del-terreno.md, docs/40-decisiones/adr-0019-luz-sombras-y-entorno.md, docs/40-decisiones/adr-0021-modapi-y-mods.md, docs/40-decisiones/adr-0022-avisos.md]
sustituye:
---

# ADR-0018 — Render de instancias

**Aprobado por el usuario el 2026-12-07**, junto con ADR-0014, 0015, 0017, 0019 y 0028. Las recomendadas aplicadas quedan marcadas «asumida por el usuario al aprobar (2026-12-07)». Las notas de corrección siguientes son historial.

**Corregido el 2026-12-06 (`sesion/corregir-adr`)** tras la revisión de arquitectura independiente ([`revision-arquitectura-2026-12-06.md`](../20-arquitectura/revision-arquitectura-2026-12-06.md): I2, I4 y el hueco de los colonos) y las decisiones del usuario del mismo día (novena ronda de `production/informes/decisiones-2026-12-05.md`): **U8**, el render de los colonos se decide aquí, como una instancia más (D11 nueva; requisito TR-render-004 propuesto); **U7**, SP-8 se hace antes de aprobar ADR-0017, ADR-0018 y ADR-0019, que se aprueban juntos; **U4**, las instancias tienen su escalón de degradación (D12 nueva). Corregido además: ADR-0014 ya existe en borrador y **no publica** una etiqueta de zona; el contorno de islas (D6) se dibuja con la huella de cada isla viva. Lo decidido va marcado «decidido por el usuario, 2026-12-06»; lo demás quedaba como recomendada aplicada, a la espera de la aprobación.

**Corregido el 2026-12-07 (`sesion/corregir-adr-spikes`)** con los resultados de SP-8 ([`spike-render.md`](../30-investigacion/spike-render.md), parcial) y las decisiones del usuario de la ronda 11 ([`decisiones-2026-12-07.md`](../../production/informes/decisiones-2026-12-07.md): R3 y R4). Cambian D1 (bloques de 128 m, nodos o servidor), D2 (LOD dentro del lote), D11 (cifras de los colonos) y D12 (el objetivo de la degradación está en la CPU del motor).
## Resumen
El valle restaurado tiene cientos de miles de plantas, cientos de montones y de edificios, miles de subzonas y, con una capa abierta, un dato por celda en todo el mapa. Se propone un único mecanismo de lotes por bloques de vista (`MultiMesh` con rangos de visibilidad), cuyas listas de instancias calcula `Presentation` sin Godot y sube `Game`, más dos mecanismos de superficie para lo que se define por celdas (contornos de zonas y de islas, relleno de capas), un lote de iconos sin sombreado y un lote global para los colonos, animados en el sombreador. En los puntos con alternativa, la recomendada quedó asumida al aprobar. SP-8 midió las cifras (parcial): con greybox, las instancias cuestan muy poca GPU y lo que pesa es la CPU del motor al dibujar los lotes, que decide el tamaño de bloque.

## Fecha de la decisión
2026-12-07, aprobado por el usuario (borrador del 2026-12-06, corregido el 2026-12-07).

## Última verificación
2026-12-06: contrastado con los ADR 0010, 0011, 0021 y 0022 aprobados, con ADR-0017 (borrador de esta misma sesión) y con la documentación de Godot 4.7 por Context7 (`MultiMesh`, rangos de visibilidad, `lod_bias`, materiales). 2026-12-07: contrastado con SP-8 (medido en el portátil, Godot 4.7.2 mono) y con R3 y R4.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-veg-007 | Render de la vegetación: MultiMesh por trozos con rango de visibilidad, escenas reales cerca, generador procedural del nopal con caché, LOD o billboards y cambio de estación de las caducifolias | D1 (lotes por bloque), D2 (niveles por distancia, variantes con caché, estación, herbácea). Coste a 10⁵–10⁶ plantas medido en SP-8; **el salto entre niveles espera la revisión de capturas** (I7) |
| TR-rec-006 | Frutos por instancia (MultiMesh) con cambio por día, no por fotograma | D3 |
| TR-recur-007 | Aspecto de los recursos (icono, pila) enlazado desde `data/` y técnica para dibujar cientos de montones | D4 (montones), D9 (catálogo de aspectos) |
| TR-alm-005 | Dibujo de las pilas por recurso y su escalonado, con la técnica de los montones | D4 |
| TR-edif-006 | Mallas de edificios: instanciación, LOD y variantes por identificador; una malla por etapa y por tipo para cientos de edificios | D5 |
| TR-zonas-009 | Dibujo del contorno de zonas y subzonas (malla, rejilla o textura de índice) y su presupuesto | D6 |
| TR-avisos-008 | Coste de render del contorno de islas grandes y de muchos iconos a distancia | D6 (contorno de islas), D7 (iconos) |
| TR-capas-002 | Textura de datos por vista, resolución y agrupación F2 (GPU o CPU); flechas y etiquetas instanciadas por bloques | D8 |
| TR-render-004 (`parcial` en el registro) | Render de los colonos: 500 vivos con margen ×2, animación, niveles por distancia, sombras y altura sobre tablero | D11. Cifras medidas en SP-8; **que la animación se lea espera la revisión de capturas** (I8) |
| TR-render-003 (de ADR-0017) | Presupuesto del fotograma repartido | D12: qué degradan las instancias en su escalón de la escalera de ADR-0019 D6 |
| Premisas | `Game` solo presenta; `Presentation` sin Godot y con TDD; contenido en `data/`; mods de recursos | D1, D9, Pautas |

No cubre: el terreno, los caminos, las acequias y el fantasma (ADR-0017); sombras y aspecto sin sombreado de las marcas como regla general (ADR-0019 D5 y D7; aquí solo se aplica); quién decide degradar (ADR-0019 D6); el agua.

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono, Forward+ |
| Ensamblado | `Presentation` (listas de instancias, niveles, agrupación, clases de capa); `Game` (lotes, mallas, materiales, texturas) |
| Capa | Presentación |
| APIs de Godot usadas | `MultiMesh` (`instance_count`, `buffer`, `use_colors`, `use_custom_data`, `custom_aabb`), `MultiMeshInstance3D` o instancias de `RenderingServer`, rangos de visibilidad de `GeometryInstance3D` (`visibility_range_begin`/`end`, márgenes, modo de fundido), `lod_bias`, `cast_shadow`, `ShaderMaterial` (datos por instancia, sin sombreado, sin niebla, tamaño fijo en pantalla), `ImageTexture` para texturas de datos, `Label3D` para etiquetas |
| Verificación | **Context7 (Godot 4.7, 2026-12-06):** `MultiMesh.instance_count` borra y redimensiona los búferes al cambiarlo, y el formato (`use_colors`, `use_custom_data`) hay que fijarlo antes; `custom_aabb` evita recalcular la caja en ejecución; color y dato propio por instancia (`set_instance_color` exige `use_colors` y el color de vértice como albedo; `set_instance_custom_data`); existe `set_buffer_interpolated`. Los rangos de visibilidad valen para **cualquier** `GeometryInstance3D`, incluidos `MultiMeshInstance3D`, `Label3D` y `Sprite3D`; se configuran **por nodo** (no por instancia de un `MultiMesh`); los márgenes hacen de histéresis o de distancia de fundido según el modo; `visibility_parent` existe para la jerarquía. `lod_bias` existe en `GeometryInstance3D`. `BaseMaterial3D`: sin sombreado, `no_depth_test`, `disable_fog`, tamaño fijo en pantalla (`FLAG_FIXED_SIZE`). **Sin verificar:** `visible_instance_count`; subir el `buffer` entero desde C# sin copias intermedias y su coste; si el LOD automático de malla se aplica dentro de un `MultiMesh` y con qué distancia; el punto desde el que se mide la distancia del rango de visibilidad en un `MultiMesh` con `custom_aabb`; el coste de miles de instancias de `RenderingServer` con rango de visibilidad frente a nodos; el recorte por caja de un `MultiMesh` entero (se dibuja o no todo el lote) |
| Medido en SP-8 (2026-12-07) | Instancias de `RenderingServer` frente a nodos `MultiMeshInstance3D`: misma CPU al dibujar (1,17 frente a 1,18 ms con 23.814 lotes) y crearlas 0,2 s frente a 134 s. El LOD automático de malla **sí** actúa dentro de un `MultiMesh` (428 → 383 → 257 triángulos por instancia a 15 m, 300 m y 2 km), con el nivel elegido para el lote entero por su caja. Fuera del rango de visibilidad el lote no se dibuja. La CPU del motor al dibujar crece con el número de lotes: es lo que fija el tamaño de bloque |
| Qué probar antes de dar por buena la decisión | SP-8 hecho (parcial). Queda: la revisión visual del usuario (I7, salto entre niveles; I8, animación de los colonos; I9, degradación); el arte real; edificios y montones; otro equipo de referencia cuando exista (R3) |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0010 (qué se publica y cómo: plantas por trozo, montones, edificios, zonas, fotos de capa, marco y recorrido de los colonos e interpolación de D7), ADR-0011 (reparto `Presentation`/`Game`), ADR-0021 (paquetes de recursos de mods), ADR-0022 (las marcas del mundo se dibujan con el estado que publica caminos, D8; huella de isla por tramos de fila, D4). Todos aprobados |
| Referencias cruzadas con los ADR de la misma tanda | **ADR-0017**: altura de la réplica (su D2), malla de superposición (su D10), tabla del fotograma (su D11). **ADR-0019**: distancia y coste de las sombras (su D5), escalera de degradación (su D6), marcas sin sombreado (su D7), viento y «reducir movimiento» (su D9). Los dos citan a este. **Los tres se aprueban en la misma tanda.** **ADR-0014**: la huella de las islas vivas la calcula caminos (su D5) y el bit `OnDeck` de la posición del colono (su D4) da la altura sobre un tablero. ADR-0014 **no publica etiqueta de zona por sitio** y este ADR no la usa |
| Permite | ADR-0019 (qué proyecta sombra y a qué distancia) |
| Bloquea | Las historias de dibujo de vegetación, recolección, montones y pilas, edificios, zonas, colonos, marcas de avisos y capas de información |
| Nota de orden | No bloquea la Base ni la simulación. **SP-8 se hace antes de aprobarlo, y se aprueba junto con ADR-0017 y ADR-0019** (decidido por el usuario, 2026-12-06, U7). SP-8 está hecho (2026-12-07). El contorno de islas (parte de D6) y la altura del colono sobre un tablero (parte de D11) no se implementan antes de aprobarse ADR-0014; lo demás no depende de él. Pide notas en ADR-0010 (islas vivas con su huella; bit de superficie del colono) y en ADR-0011 (superficie ampliada de `IPresentationView`, una sola para los tres ADR) |

## Contexto
### Problema
Hay que dibujar muchas cosas pequeñas que cambian poco (plantas, montones, edificios) y muchas marcas que dependen del zoom (contornos, iconos, capas), sin que el coste crezca con el tamaño del valle y sin que `Game` decida nada. Ninguna especificación fija la técnica: todas la remiten a este ADR.

### Restricciones (técnicas, de rendimiento, de las premisas)
- **Escalas** (`rendimiento.md`): unas 3.300 plantas al empezar y decenas o cientos de miles en un valle restaurado (los presupuestos de simulación se midieron con 10⁵ y 10⁶); cientos de edificios; cientos de montones al despejar un soto; cientos de zonas y miles de subzonas; 4 M de celdas a 4 km.
- **ADR-0010:** las plantas llegan como réplica por trozo con versión (forma C, «estado visual»); montones, edificios y obras, como copia por paso (forma A); las capas diarias, como foto inmutable de la capa activa (forma B); las de paso corto del agua, por lectura de la lámina. Plantas, montones y obras no se interpolan. La vista no retiene spans tras `Release`.
- **ADR-0011:** elección de vista, clases, paletas y agrupación F2 son de `Presentation`; textura de datos, sombreadores, flechas y etiquetas instanciadas, de `Game`. Nada de lógica de decisión en `Game`.
- **Especificaciones:** vegetación pide por planta especie, posición, tamaño S, etapa, estrés σ, estado, fracción restante si está muerta, si rebrota e identificador, y por celda la herbácea (altura, biomasa seca) y la estación; recolección, el estado de fruta por instancia y por día; recursos, un montón por celda, con un escalón máximo de aspecto; zonas, el contorno solo cuando está abierto; capas, F2 con clase más frecuente y orden de empate de `data/` («ningún azar de la presentación»), flechas estáticas en el MVP y `celdas_min_px_capa`; avisos y ciclo de luz, marcas sin sombreado, las críticas siempre encima y con trazo distinto en la parte tapada.
- **Cámara:** «lo que se ve a cada distancia se decide en píxeles de pantalla, no en metros».
- **Reparto del fotograma** (ADR-0017 D11): la hipótesis daba a las instancias, colonos incluidos, 3 ms de GPU y 1,5 ms de CPU del hilo principal, y 2,4 ms de GPU en tormenta. **Medido en SP-8** (greybox, vista media, portátil): 0,06 ms de GPU y 0,14 ms de CPU propia (colonos) + 1,23 ms de CPU del motor (lotes de plantas en bloques de 64 m). El margen de GPU a 50x es de 9,85 ms con lluvia y de 5,6 en tormenta.
- **Colonos:** 500 vivos con margen ×2 (`rendimiento.md`); llegan en la copia por paso con marco y recorrido, y `Presentation` los interpola entre pasos (ADR-0010 D7); la cámara puede seguir a uno.

### Spike
Sin spike. El del terreno no midió instancias. **SP-8 (render) se hace antes de aprobar este ADR, ADR-0017 y ADR-0019, los tres juntos (decidido por el usuario, 2026-12-06, U7)**, y mide contra la tabla corregida de ADR-0017 D11. Lo que debe medir para este ADR, en la máquina de referencia a 4 km:
1. ms de GPU y de CPU con 10⁵ y 10⁶ plantas en bloques de 64 m, a distancia mínima, media y `distancia_max_m`; y con bloques de 32 y 128 m.
2. Coste de reconstruir el búfer de un bloque y cuántos caben en 1 ms.
3. Nodos `MultiMeshInstance3D` frente a instancias directas de `RenderingServer` con miles de lotes.
4. Si el LOD automático de malla actúa dentro de un `MultiMesh`.
5. 5.000 iconos sin sombreado a distancia y el contorno de una isla de 1 km².
6. Relleno de una capa en todo el mapa a `distancia_max_m` y al cambiar el nivel de agrupación.
7. Captura del salto entre niveles de distancia (que no se note el cambio).
8. Colonos (D11): 1.000 colonos animados por sombreador en un lote reescrito cada fotograma, ms de GPU y de CPU a distancia mínima y media, con y sin sombra; y que la animación por textura se lee (captura).
9. Degradación (D12): ms de GPU que ahorra acortar los umbrales de nivel con 10⁵ plantas, y si se nota (captura).

**Resultado de SP-8** ([`spike-render.md`](../30-investigacion/spike-render.md), **parcial**, 2026-12-06; portátil con RTX 4070 Laptop, referencia provisional por R3; greybox; vistas cerca, media (1.000 m a 15°) y lejos):
1. **I1 PASS en mediana:** 10⁵ plantas en bloques de 64 m, GPU 0,07 / 0,10 / 0,00 ms (cerca, media, lejos); CPU del motor +0,75 / +1,10 / +0,13, **p99 1,59 en la media** (se pasa de 1,5 por 0,09). Bloques de 32 m: CPU del motor 3,2 / **5,5** ms (FAIL). **Bloques de 128 m: 0,22 / 0,29 ms con la misma GPU.** 10⁶ plantas: GPU 0,46–0,60; CPU 0,27 / 0,36 con 128 m (0,75 / 1,06 con 64 m). Crear: 33 ms (128 m) o 88 ms (64 m).
2. **I2 PASS:** reconstruir un bloque de 64 m con 252 plantas, 39,7 µs (p99 63,5): 15,7 bloques por ms en p99.
3. **I3:** nodos y servidor cuestan lo mismo al dibujar; crear con nodos, 670 veces más.
4. **I4:** el LOD de malla actúa dentro del lote, por lote entero.
5. **I5 PASS:** 5.000 iconos y el contorno de una isla de 1 km², 0,21 ms en la media y 0,07 lejos.
6. **I6 PASS:** capa en todo el mapa 0,14 ms de GPU; cambiar `k`, 1,6 ms de mediana (2,6 máximo).
7. **I7 NO VERIFICADO:** el salto entre niveles necesita el ojo del usuario.
8. **I8 PASS en cifras:** 1.000 colonos, 0,14 ms de CPU (p99 0,24) con sombra, 0,04–0,06 ms de GPU; que la animación se lea, **no verificado**.
9. **I9 FAIL en ahorro de GPU:** el factor 0,8 ahorra 0,01–0,02 ms (0,6: 0,03–0,05), no 0,6 ms; **lo que baja es la CPU del motor (−0,35 ms en el escalón 8)**.

## Decisión
Cada punto con alternativa dice su recomendada, que el usuario asumió al aprobar (2026-12-07).

### D1. Mecanismo común: lotes por bloque de vista
- **Bloque de vista: `instance_block_size_m` = 128 m (decidido por el usuario, 2026-12-07, R4)**, múltiplo del trozo de 32 m (4 × 4 trozos): unos 1.000 bloques a 4 km. Es un dato de presentación. **Por qué:** el tamaño de bloque decide la **CPU del motor** al dibujar (recorte y envío de lotes), no la GPU, que es la misma. Medido en SP-8 con 10⁵ plantas en la vista media: 32 m, 5,5 ms (no cabe); 64 m, 1,10 ms (p99 1,59, por encima de 1,5); **128 m, 0,29 ms** (0,36 con 10⁶). Coste: el cambio de nivel es por bloque de 128 m y reconstruir un bloque cuesta unas 4 veces más (≈ 0,16–0,5 ms con 10⁶ plantas; caben 2 por ms).
- **Lote:** dentro de un bloque, un `MultiMesh` por **clave de aspecto** (malla, material) y **nivel de distancia**. Cada lote lleva su caja fijada a mano (`custom_aabb`) y su rango de visibilidad; el rango es por lote, no por instancia, y por eso el bloque es la unidad de LOD.
- **Quién hace qué:**
  - `Presentation` (sin Godot, con TDD): a partir de la réplica y de las publicaciones construye, por bloque sucio, la **lista de instancias** de cada lote: posición (metros, `float`, relativa al origen del bloque), giro, escala y cuatro valores de dato propio. Decide la clave de aspecto, la variante y el nivel. La altura sale de `TerrainHeightSampler` (ADR-0017 D2).
  - `Game`: mantiene los lotes y sube el búfer entero de cada lista que cambia. No decide nada.
- **Sin azar de presentación:** el giro, la variante y cualquier variación de una instancia salen de un hash de su identificador estable, nunca de un generador.
- **Tope por fotograma:** como mucho `instance_block_rebuilds_per_frame_max` bloques reconstruidos por fotograma (dato de presentación, provisional 2, que con bloques de 128 m caben en ≈ 1 ms con 10⁶ plantas, por extrapolación de SP-8), primero los visibles y cercanos. Un bloque pendiente sigue dibujado con su contenido anterior.
- **Bloque sucio:** cuando cambia la versión de uno de sus trozos en la capa de plantas, cuando cambia un montón, un edificio o una obra de dentro, o cuando sube al render un trozo de relieve de dentro (las alturas cambian).
- **Conjunto reutilizable:** los `MultiMesh` y sus búferes se toman de un conjunto por tamaño; cambiar `instance_count` borra el búfer, así que un lote solo se redimensiona cuando no cabe.
- **Nodos o servidor:** **recomendada: instancias directas de `RenderingServer`**, sin un nodo por lote. **Confirmada por SP-8 (I3):** al dibujar cuestan lo mismo que los nodos `MultiMeshInstance3D` (1,17 frente a 1,18 ms de CPU del motor con 23.814 lotes), pero crearlos tarda 0,2 s frente a 134 s. `[asumida por el usuario al aprobar (2026-12-07) — RenderingServer directo; ver P3]`

### D2. Vegetación
- **Niveles por distancia** (rangos de visibilidad con margen de fundido), con los umbrales en datos de presentación y expresados en **píxeles de alto de la planta en pantalla**, que `Presentation` convierte a metros con el campo de visión y la resolución del fotograma:
  1. **Cerca:** malla completa de la especie y etapa.
  2. **Media:** malla simplificada.
  3. **Lejos:** dos planos cruzados con la silueta (impostor).
  4. **Más allá:** nada por planta; la cobertura se lee en el tinte del terreno (abajo).
  - **LOD de malla dentro del lote (medido en SP-8, I4):** una malla con LOD generados baja sola de 428 a 383 y 257 triángulos por instancia (15 m, 300 m, 2 km) dentro de un `MultiMesh`; el motor elige el nivel para el lote entero, por su caja. Sirve para afinar dentro de cada nivel; los niveles siguen siendo mallas distintas.
- **Sin escenas reales cerca** en el MVP: todas las plantas son instancias de lote a cualquier distancia; el movimiento del viento va en el sombreador. La selección y el resalte de una planta se dibujan aparte (D7). `[asumida por el usuario al aprobar (2026-12-07) — sin escenas reales, todo en lotes; ver P4]`
- **Estado visual cuantizado:** para que un bloque no quede sucio cada día por el crecimiento, lo que la vista usa del tamaño S es un **escalón** (`plant_size_steps`, dato de presentación, provisional 8 por etapa); la lista de un bloque solo cambia cuando una planta cruza un escalón, cambia de etapa o de estado, nace o desaparece. Si la capa publicada lleva S continuo, la cuantización la hace `Presentation` al comparar.
- **Dato propio por instancia** (cuatro valores): estrés σ, fracción restante (muerta) o rebrote, estado de fruta (D3) y un valor de variación por hash. El sombreador los convierte en color, caída de hoja y aspecto seco.
- **Variantes y generador procedural (nopal):** por especie y etapa, un número fijo de variantes (`variants_per_species`, dato de presentación, provisional 4) generadas una vez al cargar, o la primera vez que hacen falta, y guardadas en caché; cada planta elige la suya por hash de su identificador. No hay una malla por planta. `[asumida por el usuario al aprobar (2026-12-07) — variantes fijas con caché; ver P5]`
- **Estación de las caducifolias:** la fase continua de la estación (la misma que usa el ciclo de luz, ADR-0010 D7) es un parámetro global de sombreador; la especie caducifolia tiene un material que reduce la hoja con `cobertura_invierno_frac`. No ensucia ningún bloque. Cómo se distingue de una planta muerta lo fija el art-director con captura.
- **Herbácea (por celda):** en el MVP, **tinte del terreno**: `Presentation` convierte altura y biomasa seca de la herbácea en un valor por celda que sube con el trozo como un canal más de la pintura del terreno (ADR-0017 D3). Sin briznas instanciadas. `[asumida por el usuario al aprobar (2026-12-07) — herbácea como tinte del terreno; ver P6]`
- **Afloramientos y piedras** de la generación: lotes de D1, sin niveles especiales.

### D3. Frutos
**Recomendada: el fruto es parte de la planta.** El estado de fruta (sin fruto, verde, maduro, pasado; o la fracción cosechada) es uno de los cuatro valores de dato propio de la instancia de la planta, y la malla del nopal incluye los frutos, que el sombreador muestra, colorea u oculta. Cambia cuando la publicación diaria cambia el escalón de fruta de alguna planta del bloque: el bloque se reconstruye como cualquier otro, una vez al día como mucho y nunca por fotograma. En el nivel lejano los frutos se reducen a un tono. `[asumida por el usuario al aprobar (2026-12-07) — fruto en el dato propio de la planta; ver P7]`

### D4. Montones y pilas
- **Montón suelto:** una instancia por celda con montón, en el lote de la clave (recurso dominante, escalón de tamaño). El escalón sale de la cantidad con los umbrales del aspecto del recurso (datos de presentación; el máximo es el «escalón máximo» de recursos). Con varios recursos en la celda, hasta tres instancias pequeñas desplazadas por hash, una por recurso de mayor cantidad. No hay umbral mínimo: cualquier cantidad dibuja el escalón más pequeño.
- **Pila de almacenamiento:** la misma técnica. `Presentation` reparte la cantidad de cada recurso en las celdas del almacenamiento por orden fijo (identificador de celda) y da a cada celda su escalón: el escalonado se ve como celdas que se llenan una tras otra.
- **Acopios** de terraformación: igual, con su recurso (tierra, piedra).
- Montones, pilas y acopios llegan en la copia por paso (forma A): `Presentation` compara con el paso anterior y solo ensucia los bloques con diferencias de escalón.

### D5. Edificios y obras
- **Recomendada: lotes de D1**, con clave (tipo, etapa de obra, variante). Una malla por etapa y por tipo; la variante sale del hash del identificador entre las que declare el tipo. Dos niveles por distancia (completa y simplificada) y, más allá del umbral en píxeles, nada. `[asumida por el usuario al aprobar (2026-12-07) — edificios en los lotes comunes; ver P8]`
- **Zócalo** (desnivel de la huella): una instancia aparte de una malla de caja, escalada con el volumen que publica el edificio; no hay malla procedural por edificio.
- **Estado visible** (en obra, parado, desmantelando): la etapa es parte de la clave; las marcas de obra son iconos de D7.
- **Planta libre** de edificios (si su historia la trae) queda fuera: necesita malla generada y se decidirá con ella.
- **Muros, pasarelas y obras hidráulicas con volumen:** lotes de D1 con piezas modulares a lo largo del trazo publicado, colocadas por `Presentation`.

### D6. Contornos de zonas y de islas
**Recomendada: textura de índice sobre la malla de superposición** (ADR-0017 D10). Por cada trozo visible con contenido, una textura de datos con el índice de zona y de subzona de cada celda, tomado de la réplica de zonas; el sombreador dibuja una línea donde la celda vecina tiene otro índice y, si se pide, un tinte de relleno. El coste no depende del número de zonas ni de la longitud del contorno.
- Solo se dibuja con la capa Zonas abierta o con una herramienta de zonas activa (zonas, requisitos visuales).
- **Contorno de islas** (avisos): el mismo sombreador, alimentado con la **huella de cada isla viva**, no con una etiqueta de zona. ADR-0014 D5 no publica etiqueta por sitio (es derivada, interna y cambia de valor al reetiquetar); lo que caminos tiene de cada isla es su huella por tramos de fila (fila, columna inicial, longitud), la misma que entrega a avisos en el `End` (ADR-0022 D4). Caminos publica la lista de islas vivas con su huella en la copia por paso, solo cuando cambia (contador de versión), que es «el estado que publica caminos» de ADR-0022 D8. `Presentation` vuelca esas huellas en la textura de índice de los trozos visibles (un índice de isla por celda, 0 = ninguna) cuando cambia la versión; el coste es proporcional al tamaño de las islas, por cambio y no por fotograma. Como marca crítica, va siempre encima y con trazo distinto en la parte tapada (ADR-0019 D7). **Pide una nota en ADR-0010** (la lista de islas vivas con huella entra en la forma A); si no se acepta, la alternativa D6-4 toma la huella de los avisos de isla.
- **Etiquetas** de zona: D7.
- De lejos, la malla de superposición reduce su resolución (ADR-0017 D10) y la línea mantiene un grosor mínimo en píxeles.

`[asumida por el usuario al aprobar (2026-12-07) — contornos por textura de índice; ver P9]`
`[asumida por el usuario al aprobar (2026-12-07) — contorno de islas con la huella de las islas vivas que publica caminos; ver P13]`

### D7. Iconos, marcas y etiquetas
- **Un lote de iconos** para todo el mapa por atlas: cada marca es un cuadrilátero orientado a la cámara, de **tamaño fijo en pantalla**, sin sombreado, sin niebla, con el índice del atlas y el estado en el dato propio. Dos lotes: marcas normales (con prueba de profundidad: el terreno, la vegetación y los edificios las tapan) y **marcas críticas** (dos pasadas: la parte visible normal y la parte tapada con trazo distinto, ADR-0019 D7).
- **Agrupación a distancia:** la calcula `Presentation`, sin Godot: cuando dos marcas del mismo tipo quedan a menos de `icon_merge_px` en pantalla, se muestran como una con contador. Orden y elección del representante por identificador (determinista). **Una marca crítica nunca desaparece por agrupación:** como mucho se agrupa con otras críticas del mismo tipo.
- **Lo que se dibuja** lo decide el estado publicado (ADR-0022 D8), no este ADR: aquí solo cómo.
- **Etiquetas del mundo:** `Label3D` tomados de un conjunto fijo, con contorno propio, sin sombreado; solo las que superan `texto_min_px` (dato de avisos) y hasta un tope visible (`world_labels_max`, dato de presentación); el resto se omite de lejos. `[asumida por el usuario al aprobar (2026-12-07) — etiquetas con Label3D en conjunto; ver P10]`
- **Selección y resalte:** una malla o lote aparte sin sombreado sobre lo seleccionado; no cambia el lote del objeto.

### D8. Capas de información
- **Clasificación en `Presentation`:** de la foto de la capa activa (o de la réplica, o de la lámina) saca un byte de clase por celda con las reglas de la vista (F1 de capas). Es código sin Godot, probado con TDD.
- **Agrupación F2 en CPU**, en `Presentation`: para el nivel `k` que pide el zoom, calcula el bloque `k × k` (media, o clase más frecuente con el orden de empate de `data/`). En GPU no se puede hacer «clase más frecuente con empate determinista» con el filtrado de texturas, y el cuadro del cursor tiene que decir lo mismo que el relleno. Se recalcula solo cuando cambia `k`, la foto o la región visible; los niveles ya calculados se guardan mientras la foto no cambie. `[asumida por el usuario al aprobar (2026-12-07) — F2 en CPU; ver P11]`
- **Textura de datos:** una por vista activa, de un byte por muestra, a la resolución del nivel `k` (2000 × 2000 a 4 km con `k` = 1: 4 MB; 16 MB a 8 km). `Game` la sube entera al cambiar de nivel y por regiones cuando cambian trozos.
- **Relleno:** sobre la malla de superposición de ADR-0017 D10, con un sombreador sin sombreado que lee la textura de datos, la paleta y el patrón de la vista (el patrón, en coordenadas de pantalla para que se lea a cualquier zoom). La luminosidad no depende de la luz ni de la hora (ciclo de luz, regla 10). `[asumida por el usuario al aprobar (2026-12-07) — relleno sobre la malla de superposición; ver P12]`
- **Flechas de flujo:** un lote de cuadriláteros, uno por bloque F2 visible, con dirección y clase en el dato propio; estáticas en el MVP. El número lo acota la pantalla: (ancho × alto) / `celdas_min_px_capa`².
- **Etiquetas de capa:** las de D7.
- **Cadencia:** las capas diarias se recalculan al llegar su foto; las de paso corto del agua, a `capa_agua_refresco_hz` (ADR-0010 D9).

### D9. Catálogo de aspectos, datos y mods
- Las definiciones de contenido de `data/` (especie, recurso, tipo de edificio, tipo de aviso) llevan un **identificador de aspecto** de texto. El **catálogo de aspectos** (malla por nivel, material, variantes, escalones, icono) es un archivo de datos de presentación con esquema validado al arrancar, y apunta a recursos del proyecto o de un paquete de un mod (ADR-0021).
- **Aspecto ausente:** al validar, un identificador sin entrada o un recurso que no carga da un diagnóstico y se sustituye por una malla o un icono de reserva visibles; nunca falla la partida por un recurso de presentación.
- Un mod de datos o de recursos añade aspectos; un mod de código no accede a los lotes (solo `ModApi`).
- Dónde vive ese archivo dentro de `data/` lo decide el usuario al crear la primera historia (regla del proyecto: carpeta nueva, se pregunta).

### D10. Sombras de las instancias
Cada nivel de cada aspecto declara si proyecta sombra. Por defecto: sí en el nivel cercano (plantas y colonos) y en edificios; no en el nivel lejano, en montones pequeños ni en marcas. La distancia y el coste total son de ADR-0019 D5; los escalones 2 y 5 de ADR-0019 D6 quitan la sombra de vegetación y colonos, primero a distancia y luego en todo el rango.

### D11. Colonos: una instancia más (TR-render-004)
**Decidido por el usuario, 2026-12-06 (U8):** el render de los colonos se decide en este ADR, como una instancia más, no en un ADR aparte. Lo que sigue es cómo; sus puntos con alternativa quedaron asumidos al aprobar.
- **Mismo camino de datos que D1:** `Presentation` construye la lista de instancias y `Game` sube el búfer. No hay un nodo ni un esqueleto por colono.
- **Lote propio, no por bloque:** los colonos se mueven cada fotograma, así que no van en los lotes por bloque de D1 (ensuciarían bloques sin parar). Van en **un lote global por (aspecto, nivel de distancia)**, con caja fija del tamaño del mapa, cuyo búfer se reescribe entero cada fotograma: con 1.000 colonos son 64 KB. El nivel lo decide `Presentation` **por colono** (no por bloque) con la misma regla en píxeles de D2, y cada colono entra en el lote de su nivel.
- **Posición:** la interpolada de ADR-0010 D7 (recorrido del paso con instantes). La altura sale de `TerrainHeightSampler` (ADR-0017 D2) o, si la posición lleva el bit `OnDeck` (ADR-0014 D4), de la altura del tablero del tramo. Ese bit no está hoy en el marco publicado: **nota en ADR-0010**. El giro sale de la dirección del recorrido.
- **Animación en el sombreador:** una textura de animación por vértices por aspecto, con los clips (andar, cargar, trabajar, descansar, quieto). El dato propio de la instancia lleva el clip, la fase, la carga visible y la variación por hash. La fase de andar avanza con la distancia recorrida del recorrido interpolado, así que el paso se ve a la velocidad real a cualquier velocidad de juego y se congela en pausa; `Game` no lleva reloj de animación. Qué clip toca lo decide `Presentation` desde la actividad publicada. `[asumida por el usuario al aprobar (2026-12-07) — animación por textura de vértices en el sombreador; ver P14]`
- **Niveles:** cerca, malla animada; media, malla simplificada con la misma textura; más allá del umbral en píxeles, un punto de tamaño fijo en pantalla del lote de iconos de D7 (marca normal: el terreno y los edificios lo tapan), para que el colono no desaparezca de lejos. `[asumida por el usuario al aprobar (2026-12-07) — de lejos, punto de tamaño fijo; ver P15]`
- **Variantes:** por hash del identificador entre las que declare el aspecto (D9); el aspecto puede depender de datos publicados (etapa de vida). Sin azar de presentación.
- **Sombra:** solo el nivel cercano (D10).
- **Selección, resalte y seguimiento:** malla aparte sin sombreado (D7); el colono seguido por la cámara usa la misma posición interpolada que la cámara.
- **«Reducir movimiento»:** no congela a los colonos: su movimiento es información de juego, no ambiente. `[asumida por el usuario al aprobar (2026-12-07) — los colonos se animan también con «reducir movimiento»; ver P16]`
- **Presupuesto:** dentro de la parte de instancias; la lista y el búfer de 1.000 colonos, ≤ 0,3 ms de CPU por fotograma. **Medido en SP-8 (I8):** 0,14 ms de CPU (p99 0,24) con sombra, reescribiendo el búfer cada fotograma desde C#; GPU 0,06 ms cerca con sombra (0,04 sin ella), 0,05 en la media. En la vista cerca, 30 colonos en el nivel cercano, 631 en el medio y 339 en el lejano.
- **Sin verificar:** que la animación se lea (capturas `i8-colonos-cerca-*`, revisión del usuario); la importación de texturas de animación por vértices con arte real (formato y precisión); si `set_buffer_interpolated` ahorra algo aquí.

### D12. Degradación de las instancias (escalón 8 de ADR-0019 D6)
- **Qué se degrada:** un factor `instance_level_distance_scale` (dato de presentación; 1 en normal y un valor degradado, provisional 0,8) multiplica los rangos de visibilidad de todos los niveles de plantas, montones, edificios y colonos: cada nivel pasa al siguiente antes y el nivel lejano desaparece antes (la cobertura sigue en el tinte del terreno). Solo cambia rangos (`SetRanges`): no reconstruye ningún bloque.
- **Qué no se degrada nunca:** marcas, iconos, contornos, capas de información, selección y resalte, ni el punto lejano de los colonos.
- **Objetivo (corregido con SP-8): la CPU del motor al dibujar, no la GPU.** La hipótesis era bajar de 3 a 2,4 ms de GPU; las instancias cuestan 0,06 ms de GPU con greybox y el factor 0,8 ahorra 0,01–0,02 ms (0,6: 0,03–0,05). Lo que el escalón sí baja es la **CPU del motor**: −0,35 ms en la escalera de SP-8 (de 1,56 a 0,95 ms la escalera entera). Con bloques de 128 m (D1) la CPU del motor de partida ya es menor (0,29 ms), así que el ahorro absoluto también lo será; el escalón queda como seguridad para una GPU o una CPU modestas y para el arte real. El valor degradado sigue provisional (0,8).
- **Quién decide:** `DegradationPolicy` de ADR-0019 D6. Este ADR solo define qué hace el escalón; `Presentation` aplica el factor al convertir píxeles a metros.

`[asumida por el usuario al aprobar (2026-12-07) — un único factor sobre los umbrales de nivel; ver P17]`

### Diagrama
```
StepPublication ─► ViewMirror ─► Presentation
                                  ├─ InstanceListBuilder (bloques sucios → listas por lote)   D1–D5
                                  ├─ SettlerInstanceBuilder (posición interpolada → listas por nivel, cada fotograma)  D11
                                  ├─ IconClusterer (marcas → iconos agrupados)                D7
                                  └─ LayerClassifier + F2 (foto → bytes de clase por nivel)   D8
                                             │ datos planos (IPresentationView)
                                             ▼
Game ─ InstanceBatcher: MultiMesh por (bloque, aspecto, nivel) + rango de visibilidad
     ─ IconBatch (sin sombreado, tamaño fijo)      ─ etiquetas (Label3D en conjunto)
     ─ lote global de colonos por (aspecto, nivel), búfer reescrito cada fotograma, animación en el sombreador
     ─ malla de superposición (ADR-0017 D10): textura de índice (zonas, huellas de islas) y de datos (capas)
```

### Interfaces
Internas, sin versión; nombres orientativos. Nada de esto es `ModApi`.
```csharp
namespace TheGrass.Presentation.Instances;   // no Godot

public readonly record struct BatchKey(int AppearanceId, byte Variant, byte DistanceLevel);

// Position in metres relative to the block origin; custom data is appearance-specific.
public readonly record struct InstanceRecord(float X, float Y, float Z, float YawRadians, float Scale,
                                             float Custom0, float Custom1, float Custom2, float Custom3);

public sealed class InstanceListBuilder
{
    // Blocks whose content changed since the last call, nearest visible first, capped.
    public int TakeDirtyBlocks(in CameraFrame frame, int maxBlocks, Span<int> blockIndices);
    public BlockInstances Build(int blockIndex);            // lists per BatchKey; valid until next Build
}

public static class DistanceLevels              // pixels on screen -> metres for this frame's camera
{
    // distanceScale: 1, or the degraded value while step 8 of the degradation ladder is active (D12).
    public static float RangeMetres(float heightMetres, float thresholdPx, in CameraFrame frame, float distanceScale);
}

public sealed class SettlerInstanceBuilder      // D11: rebuilt every frame from interpolated positions
{
    // Custom data: clip, phase (driven by distance walked), visible load, hash variation.
    public SettlerInstances Build(in CameraFrame frame, float stepFraction);   // lists per BatchKey
}

public sealed class IconClusterer { public ReadOnlySpan<IconRecord> Cluster(in CameraFrame frame); }

public sealed class LayerRaster                 // one byte of class per sample at grouping level k
{
    public int GroupingK { get; }
    public ReadOnlySpan<byte> Classes { get; }
}

namespace TheGrass.Game.Instances;              // Godot side

public interface IInstanceBatcher
{
    void SetBlock(int blockIndex, BlockInstances instances);   // uploads whole buffers of changed batches
    void SetRanges(BatchKey key, float beginMetres, float endMetres, float fadeMarginMetres);
    void SetSettlers(SettlerInstances instances);              // global batches, whole buffers every frame
}
```

### Pautas de implementación
**Debe:**
- Toda instancia dibujada sale de una lista construida en `Presentation` a partir de la réplica o de una publicación; `Game` solo sube búferes y mantiene lotes.
- El giro, la variante y la variación de una instancia salen de un hash de su identificador estable.
- Cada lote lleva caja fijada a mano y rango de visibilidad; los umbrales de nivel se dan en píxeles en los datos y se convierten a metros por fotograma.
- Un bloque reconstruido es idéntico al que saldría de reconstruir todo el mapa (test «reconstruido = incremental» en `Presentation`).
- Las reconstrucciones por fotograma respetan `instance_block_rebuilds_per_frame_max`; un bloque pendiente sigue dibujado con lo anterior.
- El formato de un `MultiMesh` (color, dato propio) se fija antes de dar el número de instancias, y un lote solo se redimensiona cuando no cabe.
- El cuadro del cursor y el relleno de una capa salen del mismo `LayerRaster`.
- Los aspectos, umbrales, escalones, tamaños de bloque y topes salen de datos de presentación validados al arrancar.
- Las marcas, iconos, contornos y rellenos de capa usan materiales sin sombreado y sin niebla (ADR-0019 D7).
- El colono se dibuja en la posición interpolada de ADR-0010 D7; su clip y su fase los calcula `Presentation`.
- El contorno de una isla sale de la huella publicada por caminos; el escalón de degradación solo cambia rangos de visibilidad.

**No debe nunca:**
- Crear un nodo por planta, por montón, por colono o por icono.
- Leer de la vista la etiqueta de zona de caminos ni ninguna otra estructura derivada interna de `Simulation`.
- Degradar marcas, iconos, contornos o capas, ni decidir el escalón fuera de `DegradationPolicy` (ADR-0019 D6).
- Usar un generador de azar en la presentación de una instancia.
- Reconstruir un lote en cada fotograma por un dato que puede ir en un parámetro global de sombreador (estación, viento, hora).
- Ocultar una marca crítica por distancia, por agrupación o por tope de iconos.
- Calcular F2 o una clase de capa en un sombreador.
- Conservar un span de una publicación después de devolverla: las listas se copian.
- Fallar la carga por un recurso de aspecto ausente.

## Alternativas consideradas
### D1. Unidad de lote
- **1 (elegida, R4): bloques de 128 m con un `MultiMesh` por aspecto y nivel.** Pros: recorte y LOD por bloque; reconstrucción local; CPU del motor 0,29 ms con 10⁵ plantas (SP-8). Contras: el cambio de nivel es por bloque de 128 m (frente de cambio más ancho; se mitiga con fundido); reconstrucción unas 4 veces más cara que con 64 m.
- **1b: bloques de 64 m** (la recomendada antes de SP-8). Medido: CPU del motor 1,10 ms (p99 1,59) en la vista media con 10⁵ plantas, justo por encima de 1,5.
- **2: bloques del tamaño del trozo (32 m).** LOD más fino y reconstrucciones más baratas; medido: CPU del motor 5,5 ms en la vista media. Descartada.
- **3: bloques de 256 m.** Menos lotes; LOD basto y reconstrucciones caras; sin medir.
- **4: un `MultiMesh` global por aspecto**, con las instancias ordenadas y el nivel resuelto en el sombreador. Un solo lote por especie; sin recorte ni rangos de visibilidad, y cualquier cambio reescribe un búfer de megabytes.
- **Nodos frente a `RenderingServer`:** los nodos son más cómodos de depurar en el editor. SP-8: misma CPU al dibujar, pero crear 23.814 lotes con nodos tarda 134 s frente a 0,2 s. Con bloques de 128 m hay menos lotes, pero crearlos con nodos sigue fuera de los 5 s de carga.

### D2. Vegetación cercana
- **1 (recomendada): todo en lotes.** Un solo camino, sin trasiego de nodos al mover la cámara. Contra: animación limitada al sombreador.
- **2: escenas reales cerca** (lo que apunta la especificación). Pros: animación y detalle por planta, colisión de selección. Contras: crear y destruir nodos al mover la cámara, dos representaciones que deben coincidir, tirones.
- **Variantes:** una malla por planta (generador por identificador) da variedad total, pero rompe el instanciado (un lote por planta); cuatro variantes con giro y escala por hash dan variedad suficiente a un coste fijo.
- **Herbácea:** briznas instanciadas cerca de la cámara dan mejor aspecto de cerca; son otro sistema de lotes que sigue a la cámara y cuestan relleno de píxeles. Se puede añadir después sin cambiar el contrato.

### D3. Frutos
- **1 (recomendada): dato propio de la planta.** Sin instancias nuevas; el coste no crece con los frutos. Contra: la disposición de los frutos es la de la malla de la variante.
- **2: un lote de frutos aparte**, una instancia por fruto o por grupo. Pros: número de frutos visible exacto. Contras: miles de instancias más y su reconstrucción diaria.

### D5. Edificios
- **1 (recomendada): lotes comunes.** Un solo mecanismo. Contra: el resalte, la obra animada o un edificio único piden instancias aparte.
- **2: un nodo `MeshInstance3D` por edificio.** Con cientos de edificios es viable y más simple de depurar, con LOD automático de malla; contra: segundo camino de dibujo y una llamada de dibujo por edificio.

### D6. Contornos
- **1 (recomendada): textura de índice.** Coste independiente del número de zonas; nada que triangular. Contras: el contorno sigue las celdas (escalones de 2 m, que es lo que la zona es); depende de la malla de superposición.
- **2: malla de contorno** (cintas a lo largo de los bordes). Línea limpia y grosor exacto; hay que extraer y triangular los bordes en cada cambio y crece con miles de subzonas.
- **3: rejilla de celdas dibujada.** Trivial; ilegible de lejos y cara en relleno.
- **Origen del contorno de islas. 1 (recomendada): huella de las islas vivas publicada por caminos** (forma A, solo cuando cambia). Coincide con ADR-0022 D8 y con lo que ADR-0014 D5 ya calcula; pide una nota en ADR-0010. **4: huella tomada de los avisos de isla.** Sin dato nuevo de caminos; ADR-0022 D8 dice lo contrario (las marcas del mundo no salen de los avisos) y la huella del aviso solo se guarda en su fin. **5: ADR-0014 publica la etiqueta de zona por sitio.** Sirve tal cual a la textura de índice; es un dato derivado por celda en todo el mapa que cambia de valor al reetiquetar (ensucia trozos sin que nada cambie a la vista) y ADR-0014 D5 lo descarta.

### D11. Colonos
- **1 (recomendada): lote global con animación por textura de vértices.** Un camino de dibujo, coste fijo por colono, sin nodos. Contras: sin mezcla de clips ni huesos (objetos en la mano, expresiones); exige preparar las texturas de animación en el pipeline de assets.
- **2: escenas con esqueleto cerca y lote de lejos.** Animación completa de cerca; dos representaciones que deben coincidir, nodos que se crean y destruyen al mover la cámara, y coste de esqueletos con cientos en pantalla.
- **3: impostores (planos orientados) a toda distancia.** El más barato; pobre de cerca, y los colonos son lo que el jugador mira.
- **4: lotes por bloque como D1.** Rechazada: un colono que anda ensucia dos bloques cada pocos fotogramas.
- **5: ADR aparte tras SP-8** (opción (b) de U8). Descartada por el usuario.

### D12. Degradación de las instancias
- **1 (recomendada): un factor sobre los umbrales de nivel.** Un dato, sin reconstrucciones. Contra: el frente de cambio de nivel se acerca a la cámara; en GPU ahorra casi nada (SP-8: 0,01–0,05 ms), su efecto útil es la CPU del motor (−0,35 ms).
- **2: quitar el nivel lejano (impostores) entero.** Ahorro mayor y brusco: las laderas pierden las plantas de golpe.
- **3: reducir la densidad** (dibujar una fracción de las plantas por hash). Conserva la distancia; reconstruye todos los bloques al entrar y salir del escalón y cambia lo que el jugador cuenta a la vista.

### D7. Iconos y etiquetas
- **1 (recomendada): lote 3D sin sombreado.** Una llamada de dibujo por atlas; la oclusión de las marcas normales es gratis. Contra: el trazo distinto de la parte tapada exige dos pasadas.
- **2: capa 2D** (`Control` proyectados cada fotograma). Texto nítido y siempre encima; la oclusión por el terreno de las marcas no críticas no existe en 2D y habría que calcularla.
- **3: un `Sprite3D` por marca.** Sencillo; miles de nodos.
- **Etiquetas:** en 2D se leen mejor y no dependen de `Label3D`; pierden la oclusión. Queda como alternativa de P10.

### D8. Capas
- **F2 en GPU** (reducción por sombreador): rápida para medias; no hace la clase más frecuente con empate determinista y separa el relleno del cuadro del cursor.
- **Relleno en el sombreador del terreno:** el más barato en GPU y sin malla aparte; ata las capas al motor del terreno (misma decisión que P12 de ADR-0017).

## Consecuencias
### Positivas
- Un solo mecanismo para plantas, montones, pilas, edificios y obras, con la lógica probada sin motor.
- El coste por fotograma depende de lo que se ve, no del tamaño del valle; los cambios cuestan por bloque.
- El crecimiento diario no reconstruye el mapa: solo los bloques donde una planta cruza un escalón.
- Contornos y capas cuestan lo mismo con una zona que con mil.
- Las marcas críticas no se pierden nunca.

### Negativas (costes aceptados)
- El cambio de nivel de detalle es por bloque: puede verse un frente a 128 m de paso.
- La variedad visual de las plantas es finita (variantes × giro × escala).
- Sin escenas reales, la animación de una planta cercana es solo de sombreador.
- El crecimiento se ve a escalones de tamaño.
- Los contornos siguen las celdas.
- Tres caminos de dibujo (lotes, iconos, superposición) que mantener.

## Riesgos
- 10⁶ plantas con el arte real no caben → SP-8 con greybox: 0,46–0,60 ms de GPU y 0,27–0,36 ms de CPU del motor con bloques de 128 m; el arte real multiplica la GPU. Mitigaciones: bloques más grandes de lejos (jerarquía con `visibility_parent`), umbral lejano más corto, tinte del terreno antes.
- La reconstrucción de un bloque de 128 m (≈ 4 veces la de 64 m) no cabe en el tope de 2 por fotograma con 10⁶ plantas → extrapolado, ≈ 0,16–0,5 ms cada uno; medir en la primera historia; bajar el tope a 1.
- A 50x, el cierre del día ensucia muchos bloques a la vez (cada 12 s reales) → la cuantización por escalones y el tope reparten la carga; la cola no se midió en SP-8.
- El salto entre nivel medio e impostor se nota, más con bloques de 128 m → fundido por margen y **capturas de SP-8 (I7) pendientes del usuario**.
- La malla de superposición no existe o cambia (ADR-0017 P12) → D6 y D8 pasarían al sombreador del terreno; mismos datos.
- ADR-0014 (aprobado el 2026-12-07) sin implementar → el contorno de islas y la altura sobre tablero esperan a sus historias; el contorno de zonas y el resto de D11 no dependen de él.
- ADR-0010 no acepta publicar las islas vivas con su huella → alternativa D6-4 (huella de los avisos), con nota en ADR-0022 D8.
- La animación por textura de vértices no da la calidad que pide el art-director de cerca → capturas de SP-8 (I8) pendientes del usuario; alternativa D11-2 solo para el colono seleccionado o seguido.
- El escalón de D12 apenas ahorra GPU (SP-8) → su objetivo pasa a la CPU del motor (D12); en GPU, el fotograma lo decide el agua (ADR-0017 D11).
- **Las cifras son greybox y de un solo equipo** (portátil, referencia provisional por R3), sin edificios ni montones → repetir con el arte real y en otro equipo.
- TR-render-004 queda `parcial` hasta la revisión de las capturas de I8.

## Rendimiento
Medido en SP-8 en el portátil (referencia provisional, R3), greybox:
- **GPU:** instancias (plantas y colonos) 0,06 ms en la vista media con lluvia; 10⁵ plantas 0,07–0,10 ms y 10⁶, 0,46–0,60; colonos 0,04–0,06; iconos y contorno de isla 0,07–0,21; capa en todo el mapa 0,14. Muy por debajo de la hipótesis de 3 ms; el arte real costará más.
- **CPU del hilo principal (provisional, 1,5 ms en total):** CPU del motor al dibujar los lotes 0,29 ms (10⁵) y 0,36 ms (10⁶) con bloques de 128 m; colonos 0,14 ms (p99 0,24); reconstrucción de bloques ≤ 1 ms por fotograma (tope de D1); cambiar el nivel de agrupación de una capa, 1,6 ms de mediana (2,6 máximo, fuera del régimen).
- **Memoria:** 64 B por instancia (transformación más dato propio, en `float`): 6,4 MB con 10⁵ plantas y 64 MB con 10⁶, más la lista de `Presentation`; textura de capa 4 MB a 4 km; índice de zonas 2 B por celda en los trozos visibles.
- **Carga:** construir todos los bloques al cargar entra en los ≤ 5 s de construcción de la vista (ADR-0009 D13): 10⁶ plantas en bloques de 128 m, 33 ms (SP-8).
- **Guardado:** nada.

## Determinismo y mods
No afecta al determinismo: todo es derivado de publicaciones y no vuelve a la simulación. La presentación es reproducible (hash de identificador, orden por identificador, empates por `data/`), lo que hace comparables las capturas. Mods: aspectos nuevos por datos y paquetes de recursos (D9); el identificador de aspecto es un ID de texto en inglés (ADR-0026).

## Migración
No hay código previo de instancias en `src/Game`.

## Criterios de validación
1. Con 10⁵ y 10⁶ plantas a 4 km en bloques de 128 m, CPU del motor al dibujar ≤ 1,5 ms en p99 y 60 fps en el equipo de referencia (provisional, R3) a distancia mínima, media y `distancia_max_m`. SP-8 con greybox: 0,22–0,36 ms; cumple.
2. Test en `Presentation`: la lista de un bloque reconstruido es igual a la de la reconstrucción completa; dos ejecuciones dan las mismas listas (sin azar).
3. Un día de crecimiento con 10⁵ plantas ensucia menos del 10 % de los bloques (cuantización), y la cola de reconstrucción se vacía antes del siguiente cierre a 50x.
4. Captura: cambio de nivel sin salto visible; caducifolia en invierno distinguible de una planta muerta (art-director y usuario).
5. Al despejar un soto (cientos de montones) no cae el fotograma; cualquier cantidad dibuja montón.
6. Con 1.000 zonas y la capa Zonas abierta, el coste del contorno es el mismo (± 10 %) que con 10.
7. 5.000 marcas a distancia: dentro de 1 ms de GPU y ninguna crítica oculta (test de `IconClusterer` y captura).
8. El cuadro del cursor y el relleno coinciden en cada nivel de agrupación (test de `LayerRaster`).
9. Un aspecto ausente da diagnóstico y reserva visible, sin fallo.
10. Colonos: con 1.000 colonos, dentro de la parte de instancias del fotograma; test en `Presentation` de que la fase de andar depende solo de la distancia recorrida (misma fase a 1x y a 50x, congelada en pausa) y de que el nivel y la variante son deterministas; captura de un colono sobre una pasarela a la altura del tablero.
11. Contorno de islas: test en `Presentation` de que la textura de índice de un trozo coincide con la huella publicada, y de que no se recalcula si la versión no cambia.
12. Degradación: con el escalón 8 activo no se reconstruye ningún bloque (test) y la CPU del motor al dibujar baja (SP-8: −0,35 ms con bloques de 64 m); sin diferencia molesta a la vista (capturas `i9-*`, revisión del usuario).

## Propagaciones
Para la sesión principal; no se aplican aquí.
- **Registro TR:** TR-rec-006, TR-recur-007, TR-alm-005, TR-edif-006, TR-zonas-009 y TR-capas-002 pasan a `resuelto` al aprobar; TR-veg-007 y TR-avisos-008, a `resuelto` con las cifras de SP-8 cuando el usuario revise las capturas de I7 (y el contorno de islas, cuando se apruebe ADR-0014).
- **Alta de TR-render-004 (propuesta; decidido por el usuario, 2026-12-06, U8; el registro lo edita la sesión principal).** Texto propuesto: «TR-render-004 — Render de los colonos: 500 vivos con margen ×2, dibujados como instancias en la posición interpolada entre pasos, con animación acorde a la actividad y a la velocidad real a cualquier velocidad de juego, niveles por distancia en píxeles sin que el colono desaparezca de lejos, sombra solo de cerca y altura correcta sobre tableros; dentro de la parte de instancias del fotograma. Origen: `colonos/transporte`, `interfaz/camara-y-controles`, `rendimiento.md`. ADR: ADR-0018 D11. Estado: `parcial` hasta la revisión de las capturas de SP-8 (I8).»
- **ADR-0010** (nota posterior): (1) la copia por paso lleva la lista de islas vivas con su huella por tramos de fila, copiada solo cuando cambia (D6); (2) el marco del colono lleva el bit de superficie `OnDeck` (D11; ya lo pide ADR-0014); (3) confirmar que el «estado visual» de las plantas publicado por trozo lleva lo que pide D2 (especie, posición, S, etapa, σ, estado, fracción, rebrote, fruta, identificador) y la herbácea por celda.
- **ADR-0011** (nota posterior única para ADR-0017, 0018 y 0019, al aprobarlos): `IPresentationView` gana de este ADR las listas de instancias por bloque sucio (`BlockInstances`), las de colonos por fotograma (`SettlerInstances`), los rangos por lote, los iconos agrupados (`IconRecord`), las etiquetas del mundo, la textura de índice (zonas e islas) y el `LayerRaster` de la capa activa.
- **`vision-general.md`:** tabla de APIs (`MultiMesh` con `RenderingServer` y LOD de malla dentro del lote: medidos en SP-8).
- **`rendimiento.md`:** cifras de instancias de SP-8 y bloque de 128 m (R4).
- **Especificaciones** (`vegetacion`, `recoleccion`, `recursos-y-materiales`, `almacenamiento`, `edificios`, `zonas`, `avisos`, `capas-de-informacion`): su «Pendiente de arquitectura» de render queda resuelto al aprobar. Vegetación dice «escenas reales solo cerca»: si se aprueba P4 (a), es un cambio de redacción en su presupuesto visual.
- **Datos de presentación nuevos** (nombres provisionales): `instance_block_size_m` (128), `instance_block_rebuilds_per_frame_max`, `plant_size_steps`, `variants_per_species`, `icon_merge_px`, `world_labels_max`, `instance_level_distance_scale` (normal y degradado), umbrales de nivel en píxeles (también los de los colonos) y el catálogo de aspectos.

## Revisión previa (sin subagentes, por las reglas de la sesión)
- **Godot y C#:** `MultiMesh` por bloques con rangos de visibilidad es el uso que documenta el motor para HLOD; subir búferes enteros y evitar nodos por objeto es idiomático. Riesgo que falta medir: el coste de las llamadas desde C# al subir búferes.
- **Coherencia con la arquitectura:** respeta ADR-0010 (solo publicaciones, sin retener spans) y ADR-0011 (decisión en `Presentation`). Se cita con tres ADR que estaban en borrador al redactarlo (0017, 0019 y 0014): dicho en Dependencias.
- **Revisión independiente (2026-12-06; NOT ASSESSED en cifras, CONCERNS en diseño):** corregidos I4 (ADR-0014 ya escrito; contorno de islas con la huella y no con una etiqueta que nadie publica; referencia cruzada con ADR-0019), I2 (c) (qué degradan las instancias, D12) y el hueco de los colonos (D11, con TR-render-004 propuesto). Sigue sin medir todo lo que espera a SP-8.
- **Corrección del 2026-12-07 (SP-8 y ronda 11):** D1 con bloques de 128 m (R4) y `RenderingServer` confirmado; D2 con el LOD de malla dentro del lote; D11 medido; D12 con el objetivo en la CPU del motor. Veredicto propio: **CONCERNS** menores (capturas I7, I8 e I9 sin revisar; greybox; un solo equipo).
- **Sincronía con las especificaciones:** NOT ASSESSED en detalle (lectura por secciones). Diferencia conocida: «escenas reales cerca» de vegetación frente a P4 (a).

## Preguntas abiertas
- `[PREGUNTA]` **Revisión visual** de las capturas de SP-8 (P19: I7 salto entre niveles, I8 animación de los colonos, I9 degradación). Disparador: la primera historia de dibujo de vegetación (I7), de colonos (I8) y de degradación (I9); hasta entonces TR-veg-007, TR-avisos-008 y TR-render-004 siguen `parcial`.
- `[PREGUNTA]` **Equipo de referencia definitivo** (P18; ADR-0002 P9). Disparador: cuando haya otro equipo en el que medir.

## Preguntas resueltas
Decididas por el usuario o asumidas al aprobar (2026-12-07); la primera opción de cada una es la elegida. P18 y P19 siguen arriba.
1. **P1. Decidido por el usuario, 2026-12-06 (U7):** SP-8 antes de aprobar, y ADR-0017, 0018 y 0019 se aprueban juntos.
2. **P2 (D1). Decidido por el usuario, 2026-12-07 (R4):** bloques de 128 m (CPU del motor 0,3 ms frente a 1,59 de p99 con 64 m).
3. **P3 (D1).** `[asumida por el usuario al aprobar (2026-12-07) — RenderingServer directo]` (a) instancias de `RenderingServer` (SP-8: misma CPU al dibujar, 670 veces más rápido de crear); (b) nodos `MultiMeshInstance3D`.
4. **P4 (D2).** `[asumida por el usuario al aprobar (2026-12-07) — sin escenas reales, todo en lotes]` (a) todo en lotes; (b) escenas reales cerca de la cámara, como apunta la especificación de vegetación.
5. **P5 (D2).** `[asumida por el usuario al aprobar (2026-12-07) — variantes fijas con caché]` (a) pocas variantes por especie y etapa, elegidas por hash; (b) una malla generada por planta.
6. **P6 (D2).** `[asumida por el usuario al aprobar (2026-12-07) — herbácea como tinte del terreno]` (a) tinte en el MVP; (b) briznas instanciadas cerca de la cámara desde el principio.
7. **P7 (D3).** `[asumida por el usuario al aprobar (2026-12-07) — fruto en el dato propio de la planta]` (a) parte de la planta; (b) lote de frutos aparte.
8. **P8 (D5).** `[asumida por el usuario al aprobar (2026-12-07) — edificios en los lotes comunes]` (a) lotes de D1; (b) un nodo por edificio.
9. **P9 (D6).** `[asumida por el usuario al aprobar (2026-12-07) — contornos por textura de índice]` (a) textura de índice sobre la malla de superposición; (b) malla de contorno; (c) rejilla.
10. **P10 (D7).** `[asumida por el usuario al aprobar (2026-12-07) — etiquetas con Label3D en conjunto]` (a) `Label3D` con tope; (b) etiquetas en una capa 2D.
11. **P11 (D8).** `[asumida por el usuario al aprobar (2026-12-07) — F2 en CPU]` (a) en `Presentation`; (b) en GPU.
12. **P12 (D8).** `[asumida por el usuario al aprobar (2026-12-07) — relleno sobre la malla de superposición]` (a) malla de superposición; (b) sombreador del terreno (va con P12 de ADR-0017).
13. **P13 (D6).** `[asumida por el usuario al aprobar (2026-12-07) — contorno de islas con la huella de las islas vivas que publica caminos]` (a) caminos publica las islas vivas con su huella (nota en ADR-0010); (b) huella tomada de los avisos de isla (nota en ADR-0022 D8); (c) ADR-0014 publica la etiqueta de zona por sitio.
14. **P14 (D11). Dónde se decide: decidido por el usuario, 2026-12-06 (U8):** en este ADR, como una instancia más, con el alta de TR-render-004. `[asumida por el usuario al aprobar (2026-12-07) — animación por textura de vértices en el sombreador]` (a) lote global con animación por textura de vértices; (b) escenas con esqueleto cerca y lote de lejos; (c) impostores a toda distancia.
15. **P15 (D11).** `[asumida por el usuario al aprobar (2026-12-07) — de lejos, punto de tamaño fijo]` (a) más allá del umbral el colono es un punto de tamaño fijo en pantalla; (b) desaparece como las plantas; (c) el punto solo con una capa o una opción activa. Es también una decisión de diseño de interfaz.
16. **P16 (D11).** `[asumida por el usuario al aprobar (2026-12-07) — los colonos se animan también con «reducir movimiento»]` (a) se animan siempre; (b) con la opción, se desplazan sin ciclo de paso.
17. **P17 (D12).** `[asumida por el usuario al aprobar (2026-12-07) — un único factor sobre los umbrales de nivel, con el objetivo en la CPU del motor]` (a) factor sobre los umbrales; (b) quitar el nivel lejano; (c) reducir la densidad.
18. **P18. Equipo de referencia. Decidido por el usuario, 2026-12-07 (R3), provisional:** el portátil. El definitivo sigue abierto (ver «Preguntas abiertas»).
19. **P19. Revisión visual** de las capturas de SP-8: sigue abierta (ver «Preguntas abiertas»).

## Decisión del usuario
**2026-12-07: aprobado** («Aprobar los seis»), asumiendo las recomendadas aplicadas. Decidido el 2026-12-06 (novena ronda de `production/informes/decisiones-2026-12-05.md`):
- **U8:** el render de los colonos se decide en este ADR, como una instancia más (D11), con el alta de TR-render-004.
- **U7:** SP-8 antes de aprobar ADR-0017, 0018 y 0019, los tres juntos.
- **U4:** la tabla del fotograma (ADR-0017 D11) lleva una columna de tormenta con lo que degradan las instancias (D12).

Decidido el 2026-12-07 (ronda 11, `production/informes/decisiones-2026-12-07.md`):
- **R3:** equipo de referencia provisional, el portátil.
- **R4:** `instance_block_size_m` = 128 (D1, P2); CPU del motor 0,3 ms.

## Notas posteriores
- **2026-12-07 (admin; `revision-arquitectura-2026-12-07.md`, H2, H5, M3 y M6; no cambia ninguna decisión D# ni el texto anterior).**
  1. **H2 — herbácea (D2).** D2 la sube «como un canal más de la pintura del terreno (ADR-0017 D3)», pero D3 de aquel ADR no tiene ese canal ni presupuesto, y la herbácea **no está cuantizada** (el tamaño de las plantas sí), así que cambia a diario en todo el mapa: ≈ 8 s de cola a 4 km y ≈ 32 s a 8 km, que a 50x no se vacía nunca. La cuantización y la vía quedan por fijar en la primera historia de terreno (nota de la misma fecha en ADR-0017).
  2. **H5 — criterio 1.** «SP-8 con greybox: 0,22–0,36 ms; cumple» son **medianas** con bloques de 128 m; el criterio pide p99 y la ficha solo da p99 para bloques de 64 m. Se lee «medido en mediana; el p99 con 128 m se mide en la primera historia de vegetación».
  3. **M3 — texto residual.** Donde este ADR dice que algo no se implementa o no se resuelve hasta que se apruebe ADR-0014: ADR-0014 está aprobado desde el 2026-12-07. Lo que falta del contorno de islas es implementarlo.
  4. **Preguntas abiertas que faltaban (M6):** `[PREGUNTA]` carpeta de `data/` del catálogo de aspectos (D9). Disparador: la primera historia que lo cree (carpeta nueva: se pregunta al usuario).
- **2026-12-07 (admin; decisión del usuario R21; no cambia ninguna decisión D# ni el texto anterior).** La herbácea (D2) tiene **cuota y tope propios** como canal de ADR-0017 D3, y su subida diaria **se reparte en varios fotogramas**. Las cifras y la cuantización se miden en la primera historia de terreno (nota de la misma fecha en ADR-0017).
