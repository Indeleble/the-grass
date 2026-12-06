---
titulo: ADR-0019 — Luz, sombras y entorno
sistema: transversal
estado: borrador
fecha: 2026-12-06
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/rendimiento.md, docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md, docs/10-sistemas/mundo/clima/especificacion.md, docs/10-sistemas/partida/opciones-y-mods/especificacion.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0016-geometria-compartida.md, docs/40-decisiones/adr-0017-render-del-terreno.md, docs/40-decisiones/adr-0018-render-de-instancias.md, docs/40-decisiones/adr-0022-avisos.md, docs/40-decisiones/adr-0023-microclima.md]
sustituye:
---

# ADR-0019 — Luz, sombras y entorno

**Corregido el 2026-12-06 (`sesion/corregir-adr`)** tras la revisión de arquitectura independiente ([`revision-arquitectura-2026-12-06.md`](../20-arquitectura/revision-arquitectura-2026-12-06.md): I2 e I4) y las decisiones del usuario del mismo día (novena ronda de `production/informes/decisiones-2026-12-05.md`): **U4**, el clima tiene fila propia en la tabla corregida de ADR-0017 D11 (ya no sale del margen); **U7**, SP-8 se hace antes de aprobar ADR-0017, ADR-0018 y ADR-0019, que se aprueban juntos. Corregido además: la escalera de D6 (única para todo el render, con sus escalones numerados y su histéresis definida aquí; ya no remite a un «D8 de ADR-0017» ni a un «escalón 0») y cómo se mide el ms de GPU. Lo decidido va marcado «decidido por el usuario, 2026-12-06»; lo demás sigue como `[PREGUNTA: aplicada la recomendada …]`. Sigue en borrador.

## Resumen
La luz del valle (sol que gira con tope, luz directa que se apaga al horizonte, ambiente, cielo, niebla, día cubierto, luz fija y filtro contra destellos) es función de la hora y la calcula `Presentation` sin Godot (`LightCycleModel`, ADR-0011), que entrega a `Game` valores ya resueltos para una `DirectionalLight3D`, un `Environment` y los parámetros globales de sombreador. Se propone un presupuesto de sombras con una sola luz direccional en cascadas, distancia ligada a la cámara y una escalera de degradación; marcas sin sombreado por material y orden de dibujo; y la presentación del clima (lluvia, escarcha, reverberación, viento, polvo) por parámetros globales y partículas ancladas a la cámara. Los puntos con alternativa quedan como `[PREGUNTA]` con la recomendada aplicada; las cifras dependen de SP-8.

## Fecha de la decisión
Pendiente (borrador del 2026-12-06).

## Última verificación
2026-12-06: contrastado con la especificación de ciclo de luz (reglas 1 a 14, F1 a F4, requisitos visuales), la de clima (requisitos visuales), los ADR 0010, 0011, 0017 y 0018 y la documentación de Godot 4.7 por Context7 (ver «Compatibilidad con el motor»).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-luz-001 | La luz es función de la hora de mundo, nunca de la velocidad; el filtro corre en tiempo real y se congela en pausa | D1 (`LightCycleModel` con `IRealTimeSource`; Δt acotado; congelado fuera de Corriendo) |
| TR-luz-002 | Tope de velocidad angular del sol, con salto permitido solo de noche | D1 (seguidor del sol en `Presentation`); D5 (la rotación continua y lenta es la hipótesis de coste de las sombras; no se escalona la dirección) |
| TR-luz-003 | Presupuesto de coste de las sombras con luz móvil | D5 (propuesta: 2,5 ms de GPU, ADR-0017 D11), D6 (escalera de degradación única). **Parcial hasta SP-8**: nada medido |
| TR-render-003 (de ADR-0017) | Presupuesto del fotograma repartido | D6: quién decide degradar y en qué orden, para todas las partes de la tabla de ADR-0017 D11. La tabla es de ADR-0017 |
| TR-luz-004 | Marcas sin sombreado, orden de dibujo, críticas sin oclusión y nunca tapadas por el agua | D7 |
| TR-luz-005 | Reparto de la luz (directa, ambiente, cielo, niebla), día cubierto y exposición fija; coste de la radiancia del cielo y efecto en el reflejo del agua | D2, D3, D4. **Parcial hasta SP-8** (coste de la radiancia) |
| TR-clima-006 | Publicación a la vista (lluvia, escarcha, reverberación, viento, polvo) con versión fija para «reducir movimiento», dentro del presupuesto de render | D9. **Parcial hasta SP-8** |
| TR-luz-006 (ya `resuelto`) | Lógica de luz en `Presentation` | D1 la concreta; no cambia el reparto de ADR-0011 |
| Premisas | `Game` solo presenta; `Presentation` sin Godot y con TDD; valores en `data/` | D1, D8, Pautas |

No cubre: el terreno ni la distancia de niebla como dato (ADR-0017 D6); qué instancia proyecta sombra (ADR-0018 D10: aquí solo el coste y la distancia); la superficie del agua (ADR-0001 y ADR-0010 D9); el sonido; los valores artísticos (tonos, `luz_minima_noche`, umbrales: los fija el art-director con captura).

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono, Forward+ |
| Ensamblado | `Presentation` (curva, seguidor, filtro, reparto, destellos); `Game` (nodos, entorno, materiales) |
| Capa | Presentación |
| APIs de Godot usadas | `DirectionalLight3D` (`light_color`, `light_energy`, `shadow_enabled`, `directional_shadow_mode`, `directional_shadow_max_distance`, `directional_shadow_fade_start`, `directional_shadow_blend_splits`, `light_angular_distance`), `RenderingServer.directional_shadow_atlas_set_size` (global) y su ajuste de proyecto, `Environment` (fondo y cielo, luz ambiental, niebla, `fog_sky_affect`, `tonemap_exposure`, `glow_enabled`), `Sky` (`radiance_size`, `process_mode`), `CameraAttributes`, `BaseMaterial3D`/`ShaderMaterial` (`unshaded`, `disable_fog`, `no_depth_test`, `render_priority`; `render_mode unshaded, fog_disabled, depth_test_disabled`), `GeometryInstance3D.cast_shadow`, parámetros globales de sombreador, `GPUParticles3D` |
| Verificación | **Context7 (Godot 4.7, 2026-12-06):** `DirectionalLight3D` tiene `directional_shadow_max_distance` (por defecto 100 m; más distancia = menos detalle y más coste), `directional_shadow_fade_start` (por defecto 0,8), `directional_shadow_blend_splits` (coste moderado, ignorado en ortogonal) y modos de 2 y 4 cascadas y ortogonal (`RenderingServer.LightDirectionalShadowMode`); `light_angular_distance` > 0 activa sombras suaves PCSS con coste notable, solo en Forward+; el atlas de sombras direccionales es **global**, no por vista; `Environment.fog_sky_affect`, `fog_enabled`, `glow_enabled` existen; `Sky.radiance_size` y `Sky.process_mode`: la radiancia «puede ser cara de calcular»; `BaseMaterial3D.disable_fog` y `no_depth_test` («se dibuja en orden de render»), `shading_mode` sin sombreado («desactiva toda interacción con luces»); render modes de sombreador `unshaded`, `fog_disabled`, `depth_test_disabled`, `shadows_disabled`, `ambient_light_disabled`, `debug_shadow_splits`; `light_color` en sRGB no lineal. **Sin verificar:** si las sombras direccionales se pueden reutilizar entre fotogramas con el sol y la cámara quietos (no se ha encontrado API; se asume que se redibujan cada fotograma); la estabilidad (sin titileo) de las cascadas al girar el sol y al mover la cámara; los valores de `Sky.process_mode` y de `radiance_size` útiles para este caso y su coste a 1080p; `tonemap_exposure` y `CameraAttributes` con exposición fija (se asume que el valor fijo desactiva la adaptación); qué parte del procesado de pantalla afecta a un material `unshaded` (tonemap y glow sí actúan sobre el color final: hay que comprobarlo para las marcas); el orden entre materiales transparentes con `no_depth_test` y el agua; coste de las partículas ancladas a la cámara; el efecto de `Terrain3D` en el atlas de sombras (ADR-0017 D1); **cómo mide `Game` el ms de GPU del fotograma** (D6: se propone `RenderingServer.viewport_set_measure_render_time` y `viewport_get_measured_render_time_gpu`, no contrastados con Context7 para 4.7 ni medidos: su coste, su retraso en fotogramas y si incluyen el solver del agua, que corre en cómputo fuera de la vista) |
| Qué probar antes de dar por buena la decisión | SP-8 (ver «Spike») |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0011 (reparto `Presentation`/`Game`, `LightState`), ADR-0010 (hora y estación como fases continuas, clima del día, foto diaria), ADR-0022 (qué marcas existen y cuáles son críticas), ADR-0023 (clima por sitio: escarcha, calor, viento local). Todos aprobados |
| Referencias cruzadas con borradores | **ADR-0017** (borrador): distancia de niebla y planos de recorte (su D6), tabla del fotograma y escalón del terreno (su D11). **ADR-0018** (borrador): qué instancia proyecta sombra (su D10), marcas (su D7), sombra de los colonos (su D11) y escalón de las instancias (su D12). Los dos citan a este (D5, D6, D7 y D9). No es una dependencia jerárquica: **los tres se aprueban en la misma tanda** |
| Permite | Historias de ciclo de luz, entorno, sombras, marcas del mundo y presentación de clima |
| Bloquea | Las historias de luz y entorno de `Game`; las de clima visual |
| Nota de orden | **SP-8 se hace antes de aprobarlo, y se aprueba junto con ADR-0017 y ADR-0018** (decidido por el usuario, 2026-12-06, U7). No bloquea la Base ni `LightCycleModel` en `Presentation`, que no depende del motor. ADR-0001 (agua) debe aceptar que el color del cielo y la luz le llegan como parámetros (D3); si no, nota en 0001. Pide una nota en ADR-0011 (superficie ampliada de `IPresentationView`, una sola para los tres ADR) |

## Contexto
### Problema
El ciclo de luz es presentación pura, pero tiene tres partes que el diseño remite al ADR de render: (1) dónde vive la lógica y cómo llega al motor, (2) cuánto cuestan las sombras de un sol que gira sobre un valle de hasta 8 km con cientos de miles de instancias, sin que el diseño pueda dejar de moverlas, y (3) cómo se garantizan las propiedades visuales que el diseño da por obligatorias (marcas sin sombreado y siempre legibles, noche legible, exposición fija, sin destellos, día cubierto). Además, el clima añade su propia presentación (TR-clima-006) que compite por el mismo presupuesto.

### Restricciones (técnicas, de rendimiento, de las premisas)
- **Ciclo de luz:** luz y tono son función solo de la hora, el estado (Siguiendo, Tránsito a la fija, Fija, Tránsito de vuelta) y la estación; filtro de primer orden `filtro_luz_s` en tiempo real; congelado fuera de Corriendo; Δt acotado por `delta_fotograma_max_s`; la noche nunca baja de `luz_minima_noche`; ningún valor se escribe en código (reglas 1 a 14, F1 a F4).
- **Reparto (regla 13):** luz directa = L × `fraccion_luz_directa` × d(e); ambiente = L − directa; las sombras las proyecta solo la luz directa con su misma intensidad; dirección de sombra con elevación ≥ `elevacion_sombra_min_grados`; disco solar, halo y brillo en el agua siguen a la luz directa. Todo sale de la luz **ya filtrada**.
- **No degradable** (requisitos visuales): el tope del sol, la curva, el filtro y la legibilidad nocturna. **Degradable:** reutilizar sombras con el sol quieto, actualizarlas menos, quitar sombras de colonos y vegetación a distancia, prescindir de iluminación global dinámica.
- **Titileo de cascadas** al girar el sol: lo resuelve este ADR, **sin escalonar la dirección de la luz** (decisión del usuario, 2026-11-26).
- **Exposición fija** y resplandor (glow) sin adaptación, quitado o con umbral por encima de la luz máxima.
- **Marcas** (regla 10): sin sombreado ni niebla ni tono; las críticas siempre encima, con trazo distinto en la parte tapada; el agua, la lluvia y las nubes no tapan ninguna; las capas de información, con luminosidad propia.
- **Hipótesis del fotograma** (ADR-0017 D11, tabla corregida el 2026-12-06): sombras 2,5 ms de GPU; cielo, niebla y procesado 1 ms; clima 1 ms en fila propia; agua con humedad 5,6 ms a 50x; **margen de GPU de 0,5 ms a 50x con lluvia y de 0 en tormenta**, donde el agua sube a 10 ms, las sombras están apagadas (día cubierto, D4) y aun así hay que degradar partículas, instancias y terreno. ADR-0018 remite a este ADR la distancia y el coste total de las sombras (D5) y el aspecto sin sombreado (D7).
- **Arquitectura:** `Presentation` sin Godot, tiempo por `IRealTimeSource`; `Game` no decide.
- **Clima:** la lluvia es regional y cae en todo el mapa; la escarcha y la reverberación son por sitio y no empiezan antes que la consulta; «reducir movimiento» da a cada señal una versión fija; el relámpago no existe.

### Spike
Sin spike propio. SP-8 (render) está definido en `vision-general.md` con TR-luz-003 entre sus requisitos y ninguno de sus resultados incluye sombras con sol móvil. **SP-8 se hace antes de aprobar este ADR, ADR-0017 y ADR-0018, los tres juntos (decidido por el usuario, 2026-12-06, U7)**, y mide contra la tabla corregida de ADR-0017 D11. Lo que debe medir para este ADR, con el mismo terreno e instancias que los otros dos ADR, en la máquina de referencia a 1080p:
1. ms de GPU de la luz direccional con 4 cascadas a 150, 400 y 1.000 m de distancia de sombra, con atlas de 2048 y 4096, con la escena de 10⁵ plantas (ADR-0018) y Terrain3D (ADR-0017), con el sol quieto y girando a 10°/s.
2. Si algo se puede reutilizar con el sol y la cámara quietos (no se ha encontrado API) y cuánto cuesta no reutilizarlo.
3. Titileo de cascadas al girar el sol a 10°/s, al mover la cámara y al hacer zum, con y sin mezcla de cascadas; captura en vídeo corto.
4. Coste de PCSS (`light_angular_distance` > 0) frente a sombras duras.
5. Coste del cielo (`Sky` con y sin radiancia en tiempo real, tamaño mínimo) y del fondo de color con luz ambiente sólida; efecto en el reflejo del agua (captura de noche).
6. Orden de dibujo de las marcas críticas con y sin prueba de profundidad frente a agua, lluvia y niebla, y con el procesado de pantalla activo (tonemap, glow).
7. Lluvia en todo el mapa con partículas ancladas a la cámara: ms de GPU, con tormenta y agua a 10 ms.
8. Escalera de degradación (D6): ms ahorrados por cada uno de los nueve escalones (los de instancias y terreno, con ADR-0018 D12 y ADR-0017 D11).
9. Medida del ms de GPU del fotograma desde `Game` (D6): qué API la da, cuánto cuesta, con cuántos fotogramas de retraso y si incluye el solver del agua; y que la histéresis no oscila en el paso de 50x con lluvia a tormenta.

## Decisión
`[PREGUNTA]` en todos los puntos con alternativa: el usuario decide. Cada punto dice su recomendada, que es la aplicada en el borrador.

### D1. Lógica de luz en `Presentation`: `LightCycleModel` entrega valores resueltos
- **Qué vive aquí** (ADR-0011, TR-luz-006): la curva (luz, tono y color del cielo por hora), el tono de estación, el seguidor del sol con tope y esperas (reglas 6 y 7), los estados y el enfriamiento de la luz fija, el filtro (F3), el reparto de la regla 13, la fracción de luz directa por día cubierto con su filtro (regla 14) y el contador de destellos (F4). Todo es función de `IRealTimeSource` y de la fase de tiempo; con TDD.
- **Qué recibe:** la hora y la estación como fases continuas, ya interpoladas entre pasos (la interpolación es compartida con `partida/tiempo`; quién la hace se fija con ADR-0010 y se cita, no se redefine aquí), el estado efectivo de tiempo, si el día está cubierto (clima del día, ADR-0010 forma B), la opción de luz fija y los datos de presentación tipados que `Game` entrega al arrancar (ADR-0011, pregunta 3).
- **Qué entrega a `Game` cada fotograma** (`LightState`, datos planos): dirección del sol que se ve (vector unitario del sol real y vector de la luz de sombra con la elevación mínima), energía de la luz directa, color de la luz directa (tono), energía y color de la luz ambiente, color del cielo y de la niebla, y un indicador de «sombras necesarias» (directa > épsilon). **No hay ningún valor de diseño en `Game`** y `Game` no calcula d(e), ni el reparto, ni el filtro.
- **Validación al arrancar** (TR-luz-007, ya resuelto en ADR-0007): la hace `Content`; F2 con los datos de tiempo de la partida nueva; al cargar, cargar y avisar (regla 9).
- **Unidades:** la curva se expresa en fracciones de la luz de mediodía; el mapeo a energías del motor (cuánta `light_energy` es «1») es un único dato de presentación (`light_energy_at_noon`, provisional lo fija el art-director con captura), no un literal en `Game`.

`[PREGUNTA: aplicada la recomendada — Presentation entrega valores ya resueltos (LightState); ver P2]`

### D2. Reparto de la luz y entorno en `Game`
- **Una sola `DirectionalLight3D`** con sombra, cuyas energía y color son los de la luz directa y cuya dirección es la de sombra; sin segunda luz (luna) ni luces de relleno.
- **`Environment` único** con luz ambiente de color y energía de `LightState`, cielo y niebla con el color del cielo de la curva, `fog_sky_affect` para que la niebla no borre el cielo, distancia de niebla de ADR-0017 D6 (aquí solo el color y la densidad por luz).
- **Exposición fija:** la cámara no adapta la exposición y el entorno no usa exposición automática; el resplandor (`glow`) se desactiva en el MVP (la opción más simple y la que cumple «no puede difuminarse sobre las marcas»). Qué propiedad del motor fija exactamente la exposición se comprueba en SP-8 (sin verificar).
- **Disco del sol, halo y brillo en el agua** siguen a la energía de la luz directa: con directa ≈ 0, no se dibujan (regla 13).
- **Nada de tono como filtro de pantalla:** el tono va en el color de la luz, del ambiente y del cielo.

### D3. Cielo, radiancia y reflejo del agua (TR-luz-005)
**Recomendada: cielo y ambiente sin radiancia en tiempo real.** El fondo es un cielo por sombreador (degradado y disco solar) alimentado por parámetros globales (color de cielo, dirección y energía directa); la luz ambiente del entorno es de color y energía (no de la radiancia del cielo); el agua toma el color de cielo y la luz como parámetros globales de su sombreador y refleja ese degradado analítico, no un mapa de radiancia. Así no hay que regenerar la radiancia cada fotograma mientras la luz cambia (el motor avisa de que la radiancia puede ser cara) y el reflejo del agua sigue a la luz que se ve por construcción. Contras: el reflejo del agua es analítico (sin nubes ni detalle) y las superficies con material PBR no reciben un reflejo del cielo con forma. `[PREGUNTA: aplicada la recomendada — cielo por sombreador y ambiente de color; ver P3]`

El agua es de ADR-0001/0010 D9: este ADR **solo les da** los parámetros globales (`sky_colour`, `sun_direction`, `direct_energy`, `ambient_energy`); si el agua exige otra cosa, nota en ADR-0001.

### D4. Día cubierto (regla 14)
- Con el día cubierto, `Presentation` lleva la fracción de luz directa a 0 por el mismo filtro de la regla 5, sin escalón y sin cambiar L; la energía directa baja y la ambiente sube lo mismo.
- Con directa ≤ épsilon, `Game` apaga `shadow_enabled` (ahorro de todo el coste de sombras; ver D6) y no dibuja el disco solar. El paso de «con sombra» a «sin sombra» se hace con la energía ya en 0, de modo que no se ve.
- Las nubes y la lluvia son de D9; sin relámpagos.

### D5. Sombras: presupuesto y distancia (TR-luz-003)
**Recomendada:** una luz direccional con **4 cascadas** (`SHADOW_PARALLEL_4_SPLITS`), sin PCSS (`light_angular_distance` = 0), con **distancia de sombra ligada a la cámara** y presupuesto de **2,5 ms de GPU** (la cifra provisional de ADR-0017 D11; la confirma o corrige SP-8).
- **Distancia de sombra por la distancia efectiva de la cámara**, calculada en `Presentation` desde `CameraFrame` (la misma lógica en píxeles de ADR-0018 D2): sombra desde `shadow_distance_min_m` hasta un máximo proporcional a la altura y el zum (a zum estratégico, solo el entorno inmediato proyecta sombra; a 8 km, ninguna). Dato de presentación; provisional 150–600 m, lo fija SP-8.
- **Quién proyecta** (ADR-0018 D10): edificios, vegetación cercana y colonos cercanos; no el nivel lejano, ni montones pequeños, ni marcas. El terreno proyecta y recibe con el motor del terreno.
- **Titileo de cascadas:** no se escalona la dirección (decisión del usuario). Se mitiga con la rotación continua y lenta (tope de 10°/s ya acotado por F2), `directional_shadow_blend_splits` si SP-8 lo justifica y el sesgo normal. Si SP-8 mide titileo visible a 5x–50x, se abre ADR sustituto antes de tocar la regla del usuario.
- **Reutilizar con el sol quieto:** sin API conocida (sin verificar). Se mide en SP-8; si no existe, el escalón «actualizar con menos frecuencia» de D6 se hace bajando calidad (distancia y atlas), no saltándose fotogramas.
- **Sombras desactivadas** cuando la luz directa vale 0 (noche, esperas de poniente y levante, día cubierto): el coste de sombras es 0 en esas situaciones.

`[PREGUNTA: aplicada la recomendada — 4 cascadas, sin PCSS, distancia ligada a la cámara, 2,5 ms; ver P4]`

### D6. Degradación escalonada: una sola escalera para todo el render
Cuando el fotograma no cabe (a 50x con lluvia el margen es de 0,5 ms y en tormenta, de 0; ADR-0017 D11), el render baja escalones por orden, sin tocar lo que el diseño prohíbe degradar. **Hay una sola escalera y un solo dueño** (`DegradationPolicy`, en `Presentation`): ADR-0017 y ADR-0018 solo definen qué hace su parte en su escalón. El nivel 0 es «sin degradar»; el nivel n aplica los escalones 1 a n:

| Escalón | Qué se degrada | Dónde se define |
|---|---|---|
| 1 | Partículas de clima (lluvia, polvo) a la mitad | D9 |
| 2 | Sin sombras de colonos ni de vegetación a distancia | ADR-0018 D10 y D11 |
| 3 | Distancia de sombra acortada | D5 |
| 4 | De 4 a 2 cascadas y atlas más pequeño | D5 |
| 5 | Sin sombras de vegetación ni de colonos en todo el rango | ADR-0018 D10 y D11 |
| 6 | Solo sombras del terreno y de los edificios | D5 |
| 7 | Sin sombras (equivale al día cubierto) | D4 |
| 8 | Instancias: umbrales de nivel acortados | ADR-0018 D12 |
| 9 | Terreno: LOD más basto de lejos y camino como franja lisa antes | ADR-0017 D11 |

- **Escalones sin efecto:** con las sombras ya apagadas (noche, esperas del sol, día cubierto: D4 y D5) los escalones 2 a 7 no ahorran nada y la política **los salta**: de 1 pasa a 8. En tormenta el día es cubierto, así que la escalera efectiva es 1, 8 y 9, que es lo que supone la columna de tormenta de ADR-0017 D11.
- **Con qué se decide:** con el ms de GPU del fotograma que mide `Game` y entrega a `Presentation` como un número (`lastFrameGpuMs`). Cómo lo mide el motor está **sin verificar** (ver «Compatibilidad con el motor» y SP-8, punto 9). Si no hay medida fiable de GPU, se decide con la duración real del fotograma (`IRealTimeSource`), que no distingue GPU de CPU: es la alternativa D6-2.
- **Histéresis (definida aquí; no hay patrón previo en ningún ADR):** la medida se suaviza con una media móvil exponencial de constante `degradation_smoothing_s`. Se **baja** un escalón cuando la media supera `degradation_down_ms` durante `degradation_down_hold_s` seguidos; se **sube** uno cuando queda por debajo de `degradation_up_ms` durante `degradation_up_hold_s` seguidos, con `degradation_up_ms` < `degradation_down_ms` y la espera de subida más larga que la de bajada. Un escalón por decisión, nunca dos. Tras cada cambio la cuenta empieza de cero. Los cinco valores son datos de presentación (provisionales: 0,5 s; 16,0 ms; 0,5 s; 13,5 ms; 3 s), validados al arrancar; los fija SP-8.
- **Tiempo:** la política corre con `IRealTimeSource`, también en pausa (el render sigue costando), y se prueba sin motor con series de ms sintéticas (TDD): no oscila con una serie constante entre los dos umbrales y converge con un escalón de carga.
- **`Game` no decide:** recibe el nivel dentro de `ShadowPlan` y de los planes de ADR-0017 y ADR-0018 y aplica.

**Nunca se degradan:** el tope del sol, la curva, el filtro, la legibilidad nocturna, las marcas (D7), el fantasma ni la subida de ediciones del terreno. Escalones en orden de menos a más visible: el orden final lo confirma la captura del art-director.

`[PREGUNTA: aplicada la recomendada — escalera única de nueve escalones en Presentation, decidida con el ms de GPU medido por Game; ver P10]`

### D7. Marcas sin sombreado, orden de dibujo y oclusión (TR-luz-004)
- **Por material, no por pasada aparte:** toda marca del mundo (avisos, Cortado, tramo bajo agua, obras y planos de herramientas, selección y resalte, pulso de llegada, etiquetas, rellenos de capas) usa materiales sin sombreado y sin niebla (`unshaded`, `fog_disabled`/`disable_fog`), que no leen luz, tono, niebla ni hora. Las etiquetas llevan contorno o fondo propio.
- **Procesado de pantalla:** tonemap y glow afectan al color final. Con glow desactivado (D2) y exposición fija, el único procesado que queda es el tonemap, igual a cualquier hora; el color de una marca no depende de la luz. Si SP-8 mide que el tonemap altera el contraste de las marcas respecto del art, la alternativa es dibujarlas en una pasada aparte (D7-alternativa 2).
- **Orden de dibujo y profundidad:**
  - **Marcas normales:** con prueba de profundidad contra terreno, vegetación y edificios (los tapan, como pide la regla 10), **dibujadas después del agua** y después de la lluvia y las nubes, para que ni el agua ni la lluvia ni las nubes las tapen (el agua, la lluvia y las nubes no escriben profundidad sobre ellas; el orden lo da `render_priority`, y la profundidad del agua no debe tapar una marca más baja que la lámina).
  - **Marcas críticas:** dos pasadas del mismo lote (ADR-0018 D7): una con prueba de profundidad (trazo normal) y otra sin prueba de profundidad (`no_depth_test`) con trazo distinto (discontinuo) y recortada a donde la primera no pasó; ninguna crítica desaparece por oclusión, por agrupación ni por tope.
- **Capas de información:** relleno, leyenda y cuadro del cursor con luminosidad propia, no se ven afectados por luz, niebla ni hora (ADR-0018 D8).
- El **trazo distinto** de la parte tapada lo fija el art-director con captura; aquí solo el mecanismo.

`[PREGUNTA: aplicada la recomendada — marcas por material sin sombreado y dos pasadas para las críticas; ver P5]`

### D8. Destellos WCAG (F4): cómo se garantiza
**Recomendada: criterio automático en pruebas y captura de pantalla, sin limitador en ejecución.** `FlashCounter` en `Presentation` cuenta cambios sobre la serie de la luz que se ve (F4); se ejecuta en los tests (CA-41 y CA-41f con escenarios que fuerzan escalones, 1x, 5x, 50x y 100x con día de 60 s) y como contador de depuración en compilaciones de desarrollo, que registra una infracción. La captura a 50x medida sobre la luminancia relativa de la pantalla, incluida la rejilla de cuartos, la decide el usuario. El diseño ya garantiza que no hay destellos por construcción (curva con una sola subida y una sola bajada, filtro, enfriamiento de la luz fija); un limitador en ejecución sería una segunda lógica sobre L que cambiaría la luz que se ve. `[PREGUNTA: aplicada la recomendada — sin limitador en ejecución; ver P6]`

Lo que no cuenta `FlashCounter` y debe comprobar la captura: resplandor (desactivado), niebla, nubes, lluvia y el aspecto de agua, que se dibujan en `Game`.

### D9. Clima a la vista (TR-clima-006)
- **Lluvia** (regional, en todo el mapa a la vez): **partículas ancladas a la cámara** (un volumen alrededor de la cámara, no en el mapa), más un oscurecimiento por humedad en los materiales del terreno y la vegetación por parámetro global; no hay una instancia por gota en el mundo. La intensidad sigue al clima del día, nunca al de mañana.
- **Nubes:** capa de sombreador en el cielo y, con el día cubierto, el cielo cubierto desde las 00:00 del día; la luz cubierta es de D4.
- **Escarcha y reverberación** (por sitio): un canal más en la pintura del terreno y la vegetación (ADR-0017 D3, ADR-0018 D2) con la máscara por sitio de la publicación de clima y de microclima (ADR-0010 forma B, ADR-0023), y la franja horaria de presentación como parámetros globales del día. La textura y el blanqueado se leen con luz ambiente (sin depender de la luz directa).
- **Viento:** parámetros globales del sombreador de vegetación (ADR-0018 D2): dirección y fuerza; **polvo:** partículas ancladas a la cámara, solo sobre celdas con `desnudo` ≥ `desnudo_polvo` y viento ≥ `viento_polvo_ms` (datos de presentación).
- **«Reducir movimiento»:** un parámetro global `motion_scale` (0 con la opción, 1 sin ella) que cada señal convierte en su versión fija (lluvia sin caída, reverberación estática, polvo sin deriva, vegetación quieta con inclinación fija por el viento); la opción la aporta `partida/opciones-y-mods` y `Presentation` publica el valor; `Game` no decide.
- **Presupuesto** (hipótesis): 1 ms de GPU entre lluvia, nubes y polvo, **en su fila propia de la tabla de ADR-0017 D11** (decidido por el usuario, 2026-12-06, U4; ya no sale del margen); 0 sin lluvia ni polvo. Es lo primero que se degrada: el escalón 1 de D6 deja las partículas a la mitad (`rain_particles_max` y las de polvo; objetivo 0,5 ms, sin medir). Las nubes del cielo no se degradan.
- **Orden frente a las marcas:** la lluvia y las nubes no tapan ninguna marca (D7).

`[PREGUNTA: aplicada la recomendada — partículas ancladas a la cámara y parámetros globales; ver P7]`

### D10. Noche y luz fija
- **Noche:** `luz_minima_noche` es el suelo de L (la curva no baja de él: regla 1) y lo aplica `LightCycleModel`; de noche **toda** la luz es ambiente (regla 13), con el color de cielo de la curva (oscuro, no negro), y no hay segunda luz. Colonos, agua y críticos se leen por el suelo de legibilidad (que fija el art-director con captura) y por las marcas sin sombreado (D7). El agua se distingue del terreno por su material (reflejo analítico del cielo, D3). **Recomendada: sin luz de luna.** `[PREGUNTA: aplicada la recomendada — noche solo con ambiente, sin luz de luna; ver P8]`
- **Luz fija:** es parte de `LightCycleModel` (estados, tránsitos, enfriamiento) y no añade nada a `Game`: con el sol quieto en Fija, `LightState` es constante (el modelo no cambia nada). El coste de las sombras con el sol quieto no baja si no hay API para reutilizarlas (D5); no se añade lógica propia en `Game` para eso. **Recomendada: sin nada propio de render para la luz fija.** `[PREGUNTA: aplicada la recomendada — la luz fija es solo lógica de Presentation; ver P9]`

### Diagrama
```
IRealTimeSource ─┐
tiempo (hora, estación, estado) ──┐
clima del día (cubierto), microclima ─┼─► Presentation: LightCycleModel (curva, sol, filtro, reparto, luz fija) ─► LightState
opciones (luz fija, reducir movimiento) ┘                 │ FlashCounter (pruebas y depuración)      │ datos planos
                                                         │ ShadowPolicy (distancia por cámara; aplica el nivel de degradación)
Game ── ms de GPU del fotograma ──► Presentation: DegradationPolicy (media, histéresis) ─► nivel 0–9
                                                         ▼
Game ─ SunLight: DirectionalLight3D (energía, color, dirección, shadow_enabled, distancia)
     ─ WorldEnvironment: ambiente (color, energía), niebla, cielo por sombreador, exposición fija, sin glow
     ─ parámetros globales de sombreador: cielo, luz, motion_scale, viento, lluvia  ─► agua, terreno, vegetación, marcas
     ─ marcas: materiales unshaded + fog_disabled, render_priority tras agua, lluvia y nubes
     ─ clima: partículas ancladas a la cámara
```

### Interfaces
Internas, sin versión; nombres orientativos. Nada es `ModApi`.
```csharp
namespace TheGrass.Presentation.Light;     // no Godot; System.Numerics

public readonly record struct LightState(
    Vector3 SunDirection,          // unit vector pointing from the sun to the scene, elevation unclamped
    Vector3 ShadowDirection,       // same direction with elevation >= minimum shadow elevation
    float DirectEnergy,            // already includes the sun-height factor, the overcast factor and the filter
    Vector3 DirectColourLinear,
    float AmbientEnergy,
    Vector3 AmbientColourLinear,
    Vector3 SkyColourLinear,       // follows the filtered light and the tone
    Vector3 FogColourLinear,
    bool SunVisible,               // false when direct energy is ~0 (night, waits, overcast)
    bool ShadowsNeeded);

public interface ILightCycleModel
{
    // Advances by the bounded frame delta; frozen unless the effective time state is Running.
    LightState Advance(in LightInputs inputs, long nowMs);
}

public readonly record struct LightInputs(float WorldHourPhase, float SeasonPhase, TimeState State,
                                         bool OvercastDay, bool FixedLightEnabled);

public sealed class FlashCounter { public int FlashesInLastSecond { get; } public void Add(float light, long nowMs); }

// Single owner of the degradation ladder (D6). Level 0 = nothing degraded; level n applies steps 1..n.
public sealed class DegradationPolicy
{
    // Smoothed GPU time with hysteresis; skips steps that save nothing (shadows already off).
    public int Advance(float lastFrameGpuMs, bool shadowsEnabled, long nowMs);
}

public readonly record struct ShadowPlan(bool Enabled, float MaxDistanceMetres, int Cascades, int AtlasSize);
public sealed class ShadowPolicy { public ShadowPlan Plan(in CameraFrame frame, in LightState light, int degradationLevel); }

public readonly record struct WeatherView(float RainIntensity, float DustIntensity, float ParticleScale,  // ParticleScale: 1, or 0.5 from step 1
                                          Vector2 WindDirection, float WindStrength, float MotionScale);

namespace TheGrass.Game.Light;              // Godot side
public interface ILightApplier { void Apply(in LightState state, in ShadowPlan plan, in WeatherView weather); }
public interface IFrameTimeProbe { float LastFrameGpuMs { get; } }   // how Godot measures it: unverified, SP-8
```

### Pautas de implementación
**Debe:**
- `LightCycleModel` se escribe con TDD, con reloj inyectado, sin Godot, y todo valor sale de datos de presentación validados al arrancar.
- `Game` aplica `LightState` tal cual a `DirectionalLight3D`, `Environment` y parámetros globales; no calcula elevación, reparto, filtro, fracción de luz directa ni escalones.
- El filtro y el seguidor usan el Δt acotado y se congelan fuera de Corriendo.
- Con luz directa ≈ 0, `shadow_enabled` está desactivado y no se dibuja el disco solar.
- Las marcas usan materiales sin sombreado y sin niebla, con orden de dibujo posterior al agua, la lluvia y las nubes; las críticas, dos pasadas.
- La exposición es fija y el resplandor no se adapta ni se dibuja sobre las marcas.
- El tono va como color de luz, ambiente y cielo, nunca como filtro de pantalla.
- Cada escalón de degradación se mide en SP-8 y se registra con su ahorro.
- El nivel de degradación lo calcula solo `DegradationPolicy`; terreno, instancias, sombras y clima lo reciben y aplican su escalón. Sus umbrales y esperas son datos de presentación.
- La presentación del clima lee el clima **del día** y, con «reducir movimiento», usa la versión fija de cada señal.

**No debe nunca:**
- Escalonar la dirección de la luz para evitar el titileo (decisión del usuario).
- Calcular luz, reparto o destellos en `Game` ni en un sombreador.
- Decidir un escalón de degradación en `Game`, ni tener una segunda escalera en otro módulo.
- Degradar el tope del sol, la curva, el filtro, la legibilidad nocturna o las marcas.
- Usar relámpagos, destellos de luz ni cambios de L que no sean los del modelo.
- Regenerar la radiancia del cielo cada fotograma sin que SP-8 lo haya medido y aprobado.
- Dejar que el agua, la lluvia o las nubes tapen una marca.
- Meter un valor de diseño (energías, distancias, umbrales, colores) en código.

## Alternativas consideradas
### D1. Dónde se resuelve el reparto
- **1 (recomendada): `Presentation` entrega valores resueltos.** Pros: toda la regla 13 y la 14 se prueban sin motor y `Game` es una capa fina; Contras: `LightState` tiene muchos campos.
- **2: `Presentation` entrega solo L, tono y elevación y `Game` reparte.** Menos campos; la lógica de d(e) y de día cubierto pasaría a `Game` y rompería ADR-0011.
- **3: reparto en el sombreador.** Rechazada: no se prueba y rompe la pauta de no calcular luz en sombreadores.

### D3. Cielo y reflejo
- **1 (recomendada): cielo por sombreador y ambiente de color.** Coste fijo y bajo; reflejo analítico.
- **2: `Sky` con radiancia en tiempo real.** Reflejo y ambiente reales, y las superficies PBR reflejan el cielo; coste de recomputar la radiancia con la luz cambiando, a medir.
- **3: radiancia incremental o a baja resolución** (tamaño de radiancia mínimo, modo de proceso incremental). Punto medio; sin verificar su coste ni sus saltos visibles al cambiar la luz.

### D5. Sombras
- **1 (recomendada): 4 cascadas, duras, distancia ligada a la cámara, 2,5 ms.** Coste acotado y escalera de degradación; contras: distancia corta, las lomas lejanas no proyectan sombra.
- **2: 2 cascadas con distancia fija larga.** Más barato; peor detalle cerca y salto visible.
- **3: PCSS (`light_angular_distance` > 0).** Sombras más creíbles; el motor avisa de coste notable y solo en Forward+.
- **4: solo sombras del terreno** (por altura, en el sombreador) y sin sombras de instancias. Muy barato; pierde la sombra de edificios, plantas y colonos, que es lo que da la hora, y exige lógica de sombra en el sombreador del terreno.
- **5: sombras falsas** (manchas bajo cada instancia). Sin dependencia de la luz; no giran con el sol y rompen «la luz es el reloj».
- **6: escalonar la dirección del sol** para reutilizar sombras. Rechazada por decisión del usuario (choca con la interpolación de la hora de la vista).

### D6. Degradación
- **1 (recomendada): escalera única en `Presentation`, decidida con el ms de GPU que mide `Game`.** Un solo orden y una sola histéresis para sombras, clima, instancias y terreno; se prueba sin motor. Contra: depende de una medida del motor sin verificar.
- **2: la misma escalera decidida con la duración real del fotograma.** No depende de ninguna API; no distingue GPU de CPU y con sincronía vertical la duración se queda en 16,6 ms hasta que ya se ha perdido un fotograma.
- **3: una escalera por parte** (sombras aquí, instancias en ADR-0018, terreno en ADR-0017). Rechazada: tres histéresis que se pisan y ningún dueño de la suma (es el defecto que señaló la revisión).
- **4: nivel de calidad fijo elegido por el jugador, sin escalera automática.** Simple y predecible; la tormenta a 50x perdería fotogramas en el nivel alto. Compatible con la 1 como tope máximo (lo decidiría `partida/opciones-y-mods`).

### D7. Marcas
- **1 (recomendada): material sin sombreado y orden de dibujo.** Una sola pasada; las críticas, dos.
- **2: una pasada aparte** (viewport o capa de render propia compuesta al final). Aísla del tonemap y de la niebla por completo; coste de composición y de sincronizar la cámara.
- **3: capa 2D proyectada** (`Control`). Siempre encima y nítida; pierde la oclusión de las marcas normales y obliga a calcularla (misma contra que en ADR-0018 D7).

### D8. Destellos
- **1 (recomendada): pruebas y captura.** Sin lógica extra en ejecución.
- **2: limitador en ejecución** que, si F4 estuviera a punto de superarse, congela o suaviza L. Segunda garantía; segunda lógica que puede cambiar la luz que el diseño fija y que sería difícil de probar.

### D9. Clima
- **1 (recomendada): partículas ancladas a la cámara y parámetros globales.** Coste proporcional a la pantalla, no al mapa.
- **2: superposición de pantalla** (sombreador a pantalla completa). Más barata aún; sin parallax ni oclusión por el relieve, no pasa por la profundidad.
- **3: partículas en todo el mapa.** Fiel a «cae en todo el mapa»; coste que crece con el mapa. Descartada.

### D10. Noche
- **1 (recomendada): solo ambiente con suelo `luz_minima_noche`.**
- **2: luz de luna** (segunda direccional, con o sin sombras): cambia el diseño (la noche sin sombras es lo que vale en las especificaciones) y duplica el coste de sombras.

## Consecuencias
### Positivas
- Toda la lógica de luz, sol, filtro, luz fija, reparto y destellos se prueba sin motor; `Game` solo aplica.
- Un solo mecanismo de luz (una luz, un entorno, parámetros globales) y una escalera de degradación explícita.
- Las sombras cuestan 0 de noche, con día cubierto y en las esperas de sol.
- Las marcas son legibles a cualquier hora por construcción.
- El clima visual se acota por pantalla, no por mapa.

### Negativas (costes aceptados)
- Sin radiancia del cielo, el reflejo del agua y de los materiales PBR es analítico, sin nubes ni detalle.
- Las sombras solo llegan a unas centenas de metros de la cámara; de lejos no hay sombras.
- Sin API conocida para reutilizar las sombras con el sol quieto, ese coste se paga también en luz fija y en pausa (con directa > 0).
- El titileo de cascadas se mitiga, no se elimina, mientras no se escalone la dirección.
- Sin luna, la noche es plana (sin sombras).

## Riesgos
- Las cascadas titilan al girar el sol → SP-8, punto 3; mezcla de cascadas, menos cascadas, o ADR sustituto antes de tocar la regla del usuario.
- 2,5 ms no bastan con 10⁵ plantas proyectando → SP-8, puntos 1 y 8; escalera de D6; quitar sombra a la vegetación primero.
- El tonemap cambia el aspecto de las marcas → SP-8, punto 6; pasada aparte (alternativa 2 de D7).
- El orden de dibujo del agua y las marcas no es el esperado (agua transparente con profundidad) → SP-8, punto 6; prioridad de render y prueba de profundidad de las marcas.
- El reflejo analítico del agua no se lee de noche → captura del art-director (CA-42); alternativa 3 de D3.
- La opción «reducir movimiento» deja la señal ilegible → captura del art-director.
- La API de partículas o el atlas global de sombras se comportan distinto con Terrain3D → SP-8.
- Varias propiedades del motor están sin verificar → listadas en «Compatibilidad con el motor»; SP-8 antes de aprobar.
- No hay medida fiable del ms de GPU, o llega con varios fotogramas de retraso → SP-8, punto 9; alternativa D6-2 (duración real del fotograma) o esperas más largas.
- La escalera oscila entre dos escalones (se ve un parpadeo de sombras o de detalle) → dos umbrales separados, espera de subida larga y test con series sintéticas; SP-8, punto 9.
- En tormenta a 50x el margen es 0 aun con los escalones 1, 8 y 9 → SP-8 mide; el usuario decide si recorta más o acepta menos de 60 fps (ADR-0017 P15).

## Rendimiento
- **GPU (hipótesis, tabla corregida de ADR-0017 D11):** sombras 2,5 ms (0 sin luz directa, también en tormenta); cielo, niebla y procesado 1 ms; clima 1 ms en fila propia (0 sin lluvia ni polvo; 0,5 con el escalón 1). Margen del fotograma entero: 0,5 ms a 50x con lluvia y 0 en tormenta.
- **CPU (hilo principal):** `LightCycleModel`, `ShadowPolicy`, `DegradationPolicy` y `FlashCounter`, menos de 0,05 ms por fotograma (cálculo escalar); nada por paso de simulación.
- **Memoria:** atlas de sombras 4096² a 16 bits: unos 32 MB (ajustable, ver D6); resto despreciable.
- **Carga:** nada relevante.
- **Guardado:** nada (el ciclo de luz no tiene estado de simulación; la opción vive en las opciones).

## Determinismo y mods
No afecta al determinismo: es presentación derivada y no vuelve a la simulación. `LightCycleModel` es función de la hora, el estado y el reloj inyectado, por lo que dos ejecuciones con las mismas entradas dan la misma luz (comparables en capturas). Mods: la curva, `hora_luz_fija` y los tonos son datos de presentación modificables por mods de datos (validados al arrancar); un mod de código no accede a la luz ni al entorno (solo `ModApi`).

## Migración
No hay código previo de luz ni de entorno en `src/Game`.

## Criterios de validación
1. Tests en `Presentation` (CA-41): luz independiente de la velocidad; filtro y seguidor congelados fuera de Corriendo; sol con tope, esperas y salto; estados de la luz fija; reparto; día cubierto sin escalón en L.
2. `FlashCounter`: ninguna serie de los escenarios de CA-41f supera 3 destellos por segundo a 1x, 5x, 50x y 100x.
3. SP-8: sombras dentro de 2,5 ms con 10⁵ plantas a 4 km, o escalón de D6 con cifra y decisión del usuario.
4. Captura de 50x: sin titileo visible de las sombras ni sombras que barren la pantalla; fotosensibilidad medida sobre la pantalla (rejilla de cuartos).
5. Captura: marcas normales y críticas a las 6:00, a mediodía y de noche, con agua, lluvia y niebla; las críticas, siempre visibles; parte tapada con trazo distinto.
6. Captura: noche legible (colonos, agua, un estado crítico, Cortado, Inundado) y día cubierto con relieve legible sin luz directa.
7. Lluvia a pantalla completa con el agua en tormenta dentro de la columna de tormenta de ADR-0017 D11 (clima 0,5 ms con el escalón 1).
8. Con «reducir movimiento», cada señal de clima se lee y no se mueve.
9. Tests de `DegradationPolicy` en `Presentation`: con una serie constante entre los dos umbrales no cambia de nivel; con un escalón de carga baja de uno en uno y vuelve al quitarlo; con las sombras apagadas salta de 1 a 8; mismo resultado en dos ejecuciones.
10. SP-8: paso de 50x con lluvia a tormenta sin oscilación visible del nivel (captura en vídeo corto).

## Propagaciones
Para la sesión principal; no se aplican aquí.
- **Registro TR:** TR-luz-004 y TR-luz-005 (ahora `[PREGUNTA]`) pasan a `parcial` hasta SP-8 y a `resuelto` al aprobar; TR-luz-003, a `parcial` hasta SP-8; TR-clima-006, a `parcial`.
- **`vision-general.md`:** SP-8 añade los nueve puntos de «Spike» y TR-luz-003 con sombras y luz móvil; la lista de ADR sigue (fila 18).
- **ADR-0017 (borrador):** su D11 cita los escalones 1 y 9 de este D6 y su D4; coincide. La distancia de niebla es de 0017 D6 y el color, de este D2.
- **ADR-0018 (borrador):** remite a D5 (distancia y coste de sombras), a D7 (marcas) y a D6 (escalón 8, su D12); coincide.
- **ADR-0001 y ADR-0010 D9:** el agua recibe color de cielo, luz y dirección del sol como parámetros globales; confirmar. Confirmar también si los 10 ms de tormenta incluyen la humedad.
- **ADR-0011** (nota posterior única para ADR-0017, 0018 y 0019, al aprobarlos; sin cambio de reparto): `LightState` con los campos de D1 y, en `IPresentationView`, de este ADR: `ShadowPlan`, `WeatherView` (con `MotionScale`) y el nivel de degradación; en `IPresentationInput`, el ms de GPU del fotograma que mide `Game`.
- **Especificaciones** (`ciclo-de-luz`, `clima`): su «Pendiente de arquitectura» de render queda resuelto al aprobar; `delta_fotograma_max_s` mínimo (0,05): confirmar contra los fps mínimos de SP-8 (pregunta 18 de ciclo de luz).
- **Datos de presentación nuevos** (nombres provisionales): `light_energy_at_noon`, `shadow_distance_min_m`, `shadow_distance_scale`, `rain_particles_max`, `dust_*`, `weather_budget_ms` y los de la escalera: `degradation_smoothing_s`, `degradation_down_ms`, `degradation_down_hold_s`, `degradation_up_ms`, `degradation_up_hold_s`.
- **Registro de decisiones del usuario:** la regla de no escalonar la dirección de la luz (2026-11-26) queda citada en D5.

## Revisión previa (sin subagentes, por las reglas de la sesión)
- **Godot y C#:** una luz direccional con cascadas, entorno y parámetros globales de sombreador es el uso documentado y la separación (lógica en C# puro, nodos finos) es idiomática; riesgo que falta medir: estabilidad de las cascadas y coste de las sombras con instancias.
- **Coherencia con la arquitectura:** respeta ADR-0011 (reparto) y ADR-0010 (lectura por publicaciones); se cita con dos ADR en borrador (0017 y 0018), dicho en Dependencias. No contradice a ninguno de los dos.
- **Revisión independiente (2026-12-06; NOT ASSESSED en cifras, CONCERNS en diseño):** corregidos la referencia rota a «D8 de ADR-0017» (la histéresis se define en D6), el «escalón 0» (ahora escalón 1 de una escalera de nueve), I2 (b) (clima en fila propia), I2 (c) (la escalera incluye instancias y terreno) e I2 (e) (cómo se mide el ms de GPU: propuesto y marcado sin verificar). Sigue sin medir todo lo que espera a SP-8.
- **Sincronía con las especificaciones:** NOT ASSESSED en detalle (lectura por secciones); los nombres de datos son provisionales y los fija la especificación o el art-director.
- **Sin verificar:** lo listado en «Compatibilidad con el motor».

## Preguntas abiertas
Sin usuario delante: en cada una queda aplicada la recomendada (primera opción), salvo las que el usuario decidió el 2026-12-06 (P1 y la fila del clima de P7).
1. **P1. Decidido por el usuario, 2026-12-06 (U7):** SP-8 antes de aprobar, y ADR-0017, 0018 y 0019 se aprueban juntos.
2. **P2 (D1, curva de luz en `Presentation`).** `[PREGUNTA: aplicada la recomendada — Presentation entrega valores resueltos (LightState)]` (a) valores resueltos; (b) L, tono y elevación y `Game` reparte; (c) reparto en sombreador.
3. **P3 (D3, cielo y radiancia).** `[PREGUNTA: aplicada la recomendada — cielo por sombreador y ambiente de color]` (a) sin radiancia en tiempo real; (b) radiancia en tiempo real; (c) radiancia incremental o pequeña.
4. **P4 (D5, presupuesto de sombras con luz móvil, TR-luz-003).** `[PREGUNTA: aplicada la recomendada — 4 cascadas, sin PCSS, distancia ligada a la cámara, 2,5 ms]` (a) 4 cascadas, duras y 2,5 ms; (b) 2 cascadas y distancia fija; (c) con PCSS; (d) solo sombras del terreno; (e) sombras falsas.
5. **P5 (D7, marcas).** `[PREGUNTA: aplicada la recomendada — marcas por material sin sombreado y dos pasadas para las críticas]` (a) material y orden de dibujo; (b) pasada aparte compuesta; (c) capa 2D.
6. **P6 (D8, destellos WCAG).** `[PREGUNTA: aplicada la recomendada — sin limitador en ejecución]` (a) pruebas y captura; (b) limitador en ejecución.
7. **P7 (D9, clima a la vista).** `[PREGUNTA: aplicada la recomendada — partículas ancladas a la cámara y parámetros globales]` (a) partículas a la cámara; (b) superposición de pantalla; (c) partículas en todo el mapa. **Su presupuesto: decidido por el usuario, 2026-12-06 (U4):** 1 ms en fila propia de la tabla de ADR-0017 D11, fuera del margen.
8. **P8 (D10, noche).** `[PREGUNTA: aplicada la recomendada — noche solo con ambiente, sin luz de luna]` (a) solo ambiente; (b) luz de luna.
9. **P9 (D10, luz fija).** `[PREGUNTA: aplicada la recomendada — la luz fija es solo lógica de Presentation]` (a) solo lógica; (b) con ahorro de render propio (si SP-8 encuentra cómo reutilizar sombras).
10. **P10 (D6, escalera de degradación).** `[PREGUNTA: aplicada la recomendada — escalera única de nueve escalones en Presentation, decidida con el ms de GPU medido por Game]` (a) escalera única con el ms de GPU; (b) la misma con la duración real del fotograma; (c) una escalera por parte; (d) nivel de calidad fijo elegido por el jugador.
11. **P11 (D6, orden de la escalera).** `[PREGUNTA: aplicada la recomendada — partículas, sombras, instancias y terreno, en ese orden]` (a) 1 partículas, 2 a 7 sombras, 8 instancias, 9 terreno; (b) instancias antes que las sombras de edificios y terreno (conserva «la luz es el reloj» a costa de detalle lejano). Lo confirma la captura del art-director.

## Decisión del usuario
El ADR sigue **sin aprobar**. Decidido el 2026-12-06 (novena ronda de `production/informes/decisiones-2026-12-05.md`):
- **U4:** el clima tiene fila propia (1 ms) en la tabla del fotograma de ADR-0017 D11.
- **U7:** SP-8 antes de aprobar ADR-0017, 0018 y 0019, los tres juntos.

## Notas posteriores
