# Historia 026: Superficie del agua en el valle: malla y sombreador

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: sesion/r661-026
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22 (/dev-story, sesión r661-026)

## Contexto
**Condición previa**: carpeta `src/Game/Water/` aprobada (P-W, D123); usa la de la 019 (`src/Game/Valley/`, P-S, concedido el 2026-12-17, D128).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 6, Estados y Requisitos visuales («Borde del agua», «Lámina por paso»)
**Pruebas**: `docs/10-sistemas/agua/hidrologia/pruebas.md` (borrador), CA-27 toma A, solo la lámina del cauce con borde fundido
**Requisitos**: TR-agua-006, TR-render-002, TR-render-003
**ADR**: ADR-0010 (aprobado), D9; ADR-0017 (aprobado), D2 (posición de la rejilla), D6 (recorte) y D11 (reparto del fotograma); ADR-0001 (aprobado), D6 y D14
**Resumen del ADR**: la vista dibuja desde la textura del solver, sin interpolar; el agua entera cabe en 4 ms de GPU (10 en tormenta); la superficie costó 0,11 ms en SP-8.
**Versión del ADR**: ADR-0010 2026-12-01 · ADR-0017 2026-12-07 · ADR-0001 2026-11-29 (con sus notas)
**Ensamblado**: Game
**APIs de Godot**: `Texture2Drd.TextureRdRid`, `ShaderMaterial`, sombreador `spatial`, `MeshInstance3D`, `PlaneMesh`, AABB propio
**Reglas del manifiesto (esta capa)**:
- Obligatorio: dibujar desde la textura del solver; capturas revisadas por el usuario.
- Prohibido: reglas del agua en `Game`; leer el estado de trabajo; números de diseño en el sombreador.
- Límite: 4 ms de GPU por fotograma para el agua entera.

**Comprobado en la documentación de Godot 4.7 (Context7, 2026-12-15)**: `Texture2DRD` sirve como textura de un material (ver 024); una malla desplazada por el sombreador de vértices necesita un AABB propio (`custom_aabb`) para que no la recorte la cámara.

**Referencia**: `prototypes/spike-render/godot/shaders/water.gdshader` (SP-8) y la lámina de S-4 dan el coste esperado. No se copian: se reescribe.

## Criterios de aceptación
- [ ] CA-H026-1: con agua en el valle se ve el río como una lámina sobre el terreno, en su sitio: en tres celdas con agua, la cota dibujada coincide con la de la textura y con la orilla del terreno (captura de cerca, sin desfase de media celda).
- [ ] CA-H026-2: no se ve agua donde la lámina es menor que `visible_min_depth_m`; al cambiar el valor en `data/` cambia la orilla sin tocar código (dos capturas).
- [ ] CA-H026-3: el color y la transparencia cambian con la profundidad, y la orilla se funde sin corte duro, sin escalones de celda y sin agua que trepe por la ladera seca (captura de cerca).
- [ ] CA-H026-4: sin parpadeo entre el agua y el terreno de cerca, a `distancia_inicial_m` y a `distancia_max_m`, al mover la cámara (grabación); el río se reconoce de lejos. No hay agua fuera del mapa.
- [ ] CA-H026-5: al reanudar, el agua avanza en pantalla; al pausar, se queda quieta (dos capturas con su paso anotado).
- [ ] CA-H026-6: medida con marcas de `RenderingDevice.CaptureTimestamp`, en la vista media a 1080p, a 1x y sin tormenta: GPU del solver, del refresco (024) y de la superficie, por separado. **La suma no pasa de 4 ms** (`gpu_budget_ms_per_frame`, p99). `[PREGUNTA: aplicada la recomendada: si el que se pasa es solo el solver (TD-485, un paso entero en un fotograma), se anota y no bloquea esta historia; el refresco más la superficie tienen que quedar en ≤ 1,2 ms]`
- [ ] CA-H026-7: sin textura de agua (gemela en el procesador, D80), la escena arranca y se ve el valle sin agua, sin errores; el aviso que ya da `SessionHost` sigue saliendo.
- [ ] CA-H026-8: capturas (cerca, media, lejos y orilla) revisadas por el usuario.
- [ ] CA-H026-9: **el agua se dibuja sin que corra ningún paso** (primer hito, D129). Con el reloj en pausa y el contador de pasos en 0 recién creada la partida (río ya asentado, generación 021b), se ve el río; tras pausar con pasos dados, sigue viéndose; y tras un `Load` sin pasos posteriores, se ve el agua guardada, también si el `Rid` de la textura es otro. Tres capturas con el número de paso anotado. Comprobado en el código (2026-12-17): `GpuWaterSurface` nace con `_changed = true` y `MarkChanged` se llama al cargar el estado (`GpuWaterSolver.cs:148, 307, 372`), y `SessionHost._Process` llama a `RefreshSurface()` cada fotograma aunque esté en pausa; lo que hay que probar es que la vista **vuelve a pedir** `GpuWaterPort.Surface` cuando cambia de partida, y que no espera a un paso para su primer dibujo.
- [ ] CA-H026-10 (previa r418 de la 038b, regla 1 de la cámara): `WaterCeilingMirror.SurfaceAt` devuelve hoy siempre nulo (aún no hay agua por celda), así que el cursor coge el lecho también sobre una balsa. Al dibujarse la lámina, el punto elegido por el arrastre, la rueda y la marca de la órbita sobre agua queda en la superficie (o en el suelo, según la regla 1) y no se ve flotar ni hundido; o esta historia anota qué historia publica el agua por celda y deja el criterio allí (captura sobre un embalse).

## Notas de implementación
- `WaterSurfaceView` (nodo): recibe de `ValleyView` el `Rid` de la textura, el tamaño del mapa y los datos de `BaseGameContent.WaterView`; crea el `Texture2Drd`, la malla y el material. No lee `data/` ni toma decisiones. Al salir del árbol o al cambiar de partida suelta el `Rid` antes de que se libere la textura (024).
- Malla: un plano por bloques que comparten `PlaneMesh`, con los vértices subidos a la cota de la textura. Partida: un vértice cada 2 celdas (1 M en total, lo medido en S-4) y la profundidad leída por píxel; la separación y el tamaño del bloque son constantes técnicas con comentario. El AABB de cada bloque cubre todo el rango de cotas del terreno.
- El centro de la celda (x, z) está a (x + 0,5, z + 0,5) lados de celda, como en `Terrain3DView`.
- En una celda seca la textura da la cota del suelo: si un vértice de orilla la usara, la lámina treparía por la ladera. Los vértices secos toman la cota de sus vecinas con agua, y una celda sin agua alrededor no dibuja.
- Opacidad 0 justo en la profundidad mínima visible, y sube en `edge_fade_depth_m`: así una celda muestra agua si y solo si cumple el umbral de los estados (CA-08e).
- Transparente, sin sombra propia, sin escribir profundidad y con prioridad de dibujo por debajo de las marcas (ADR-0019: el agua no tapa ninguna marca). Luz normal de la escena; los parámetros globales de cielo de ADR-0019 llegan con su épica.
- La medida del viewport no incluye el cómputo (ADR-0019, SP-8): por eso CA-H026-6 usa marcas propias.
- **Revisión del especialista (decisión del usuario, 2026-12-16):** además de `/revisar-codigo`, el sombreador, el material y el coste de GPU los revisa el agente `godot-shaders-specialist` (solo lectura: no edita), antes de pasar la historia a Implementada; su informe va a la sección `## Revisión de código`. Con el sombreador hecho, la sesión lo lanza con el agente `godot-shaders-specialist` pidiéndole: orilla, transparencia, orden de dibujo, coste por píxel y por vértice y riesgos en GPU modestas (GTX 1660).
- **Para las capturas**: desde generación 021a y 021b (Implementadas, integradas en `main` en 92144009) una partida nueva **empieza con el río lleno**, así que no hace falta reanudar para ver agua; CA-H026-5 (reanudar y pausar) usa la partida en curso. Anotar semilla y paso. Hash vigente del día 1 12:00: `b8dd4e089ab7259d`.

## Preguntas
- `[PREGUNTA: aplicada la recomendada: MVP con un plano de color y transparencia por profundidad y orilla suave, SIN olas ni reflejos]`. La especificación aprobada pide además «lámina con reflejo», flujo legible, agua turbia en Inundado y lectura de noche (CA-27, tomas A a H). Quedan para la pasada de arte posterior, que no tiene historia; esta no cierra CA-27.
- `[PREGUNTA: aplicada la recomendada: sin una GPU que calcule el agua, el agua no se dibuja en el MVP]`. D71 y D80 dejan jugar con el procesador, pero entonces no hay textura: se jugaría sin ver el agua. Alternativa: una historia que suba la lámina de la gemela a una textura normal. Va unida al requisito mínimo de gráfica, pendiente en D71.

## Lo que no se sabe
- Si el agua se verá continua a 1x: hoy cambia a saltos, uno por paso (TD-485; ver 024). Lo dirá CA-H026-5.
- El aspecto con Terrain3D y su nivel de detalle: de lejos el terreno dibujado se simplifica y puede asomar por encima de una lámina fina. SP-8 dibujó la superficie sin el solver y S-4 sin Terrain3D; nunca se han visto los tres juntos.

## Fuera de alcance
- Olas, reflejos, flujo, espuma, cascadas, turbidez, franja de barro, estados diarios, capas de información, agua en acequias (ADR-0017 D5), aspecto de noche y sonido.

## Archivos
- src/Game/Water/WaterSurfaceView.cs (nuevo)
- src/Game/Water/water_surface.gdshader (nuevo)
- src/Game/Valley/ValleyView.cs (de la 019)
- src/Game/Valley/Valley.tscn (de la 019)
- src/Game/SessionHost.cs (añadido el 2026-12-22: la propiedad `WaterSurface`; el puerto del agua era privado)

5 archivos de producción (recuento del 2026-12-17: 4; el quinto sale al implementar, dentro del tope de 6).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: presentación pura: capturas con godot-mcp-runtime y medida de CA-H026-6 en `production/informes/`, revisadas por el usuario (excepción TDD de CLAUDE.md).
**Fallo inicial**: N/A (presentación pura)
**Verde final**: `dotnet build src/Game/TheGrass.Game.csproj` sin warnings; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2273 superadas, Simulation 9148 superadas y 1 omitida, 0 con error. No cambia `data/` ni `Simulation`: sin lentas ni soak, y el hash del día 1 12:00 (`b8dd4e089ab7259d`) no puede cambiar.
**Commits**: feat 7c329e05 → fix 452f95e3 (revisión del especialista) → docs.

**Capturas automáticas** (sesión sin ventana; el MCP de Godot no arranca el proyecto desde el worktree porque cancela la confirmación). Se sacaron con el ejecutor de escenarios de la 064, semilla `development`, reloj en pausa en el paso 0 (día 1, 06:00), 1280 × 720, en `production/informes/evidencias/render-del-terreno-y-camara-026/auto/`:
- `near_river.png` (cámara `perspective`, 160 m, pivote 2000, 2000): el cauce estrecho sale azulado y la rambla de abajo a la derecha llena, con la orilla fundida. Compárese con `production/informes/capturas/auto/2026-12-21-010452/near_river.png`, sin agua.
- `long_road.png` (cámara `overview`, 1500 m, pivote 1000, 1300): el río se reconoce de lejos; fuera del mapa (franja izquierda) no hay agua.
Orden para repetirlas: `Godot_v4.7.2-stable_mono_win64_console.exe --path src/Game --resolution 1280x720 -- --road-scenarios --seed development --road-scenario=near_river --road-scenarios-out <carpeta>` (la primera vez en un worktree, antes `--headless --import`).

**Estado de los criterios** (ninguno se marca: son capturas que revisa el usuario):
- CA-H026-1, -3, -4 y -8: capturas de cerca, media, lejos y orilla, y grabación moviendo la cámara, **pendientes de captura y de revisión del usuario**. Las dos de arriba son un primer vistazo, no la prueba.
- CA-H026-2: pendiente. Pasos: cambiar `visible_min_depth_m` en `data/water/hydrology/hydrology.jsonc` (0,05 → 0,15) y repetir `near_river`. Ojo: ese archivo es de simulación, así que cambia el hash del contenido; se hace en una copia y se descarta.
- CA-H026-5: pendiente. Pasos: partida en curso, reanudar (`SessionHost.Resume`) y pausar, con dos capturas y su paso anotado.
- CA-H026-6: **pendiente de medida** (necesita ventana y marcas `CaptureTimestamp`). Riesgo señalado por el especialista: el bucle de 5 × 5 lecturas en los vértices secos; si la superficie pasa de su parte de 1,2 ms, se abarata con un corte previo (hallazgos 4 y 5 de abajo).
- CA-H026-7: en el código, `WaterSurfaceView.Show(null)` deja el nodo oculto y sin textura. Captura con la gemela, pendiente.
- CA-H026-9: en el código, la vista pide `SessionHost.WaterSurface` cada fotograma, también en pausa, y vuelve a enlazar si el `Rid` cambia. La captura de `near_river` está en el paso 0, en pausa: el agua se ve sin pasos. Faltan la de después de pausar con pasos y la de `Load`.
- CA-H026-10: **no se cierra aquí.** Publicar el agua por celda al cursor exige leer la lámina en la CPU, y el manifiesto lo prohíbe en `Game` («leer la lámina desde la CPU para dibujar»). No hay historia que lo haga: se propone a la principal una historia en `publicacion-a-la-vista` o en hidrología que publique la cota del agua a `WaterCeilingMirror`.

**Decisiones propias**:
- La profundidad del píxel es bilineal entre centros de celda, hecha a mano con cuatro `texelFetch`, porque una textura float de 32 bits no tiene por qué admitir filtrado. La altura del vértice se lee sin interpolar (`WaterSurfaceView`, `water_surface.gdshader`).
- Un vértice seco toma la cota más baja de las celdas con agua a ±2 celdas, y si no hay ninguna, ese triángulo se descarta antes de leer nada.
- Bloques de 256 celdas, un vértice cada 2 celdas; el primer vértice va un paso antes del centro de la primera celda para llegar al borde, y el sombreador descarta lo que cae fuera del mapa.
- El AABB vertical es el rango de alturas del suelo, medido una vez cuando el terreno está montado. Riesgo: una terraformación que suba el suelo por encima del máximo podría recortar un bloque. Se dibuja igual salvo con el bloque entero fuera de cámara.
- `render_priority` es el mínimo del motor, para que el agua quede debajo de las marcas transparentes (ADR-0019).

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-016-adaptador-de-terrain3d.md (implementada), production/stories/render-del-terreno-y-camara/historia-019b-3-camara-en-pantalla.md (la 019 y la 019b están partidas; hace falta el valle con cámara en pantalla), production/stories/render-del-terreno-y-camara/historia-024-puente-de-la-lamina-al-render.md y production/stories/render-del-terreno-y-camara/historia-025-datos-del-agua-dibujada.md
- Para el valle real hace falta el valle generado en la 019: con su relieve de prueba no hay agua.
- Comparte `ValleyView.cs` con 019c, 020, 023b, 023c, 028b-2 y herramientas-de-trazado 018a-1 y 018b-1: en serie.
- Mejora el resultado sin bloquear: TD-485 (subpasos repartidos por fotograma). El asentamiento del agua al crear (generación 021a y 021b) ya está en `main`.
- Desbloquea: la pasada de arte del agua (sin historia)

## Revisión de código
**godot-shaders-specialist** (solo lectura, 2026-12-22, sobre 7c329e05; regla de sesiones.md para sombreadores): CON DEFECTOS. Hallazgos y destino:
1. Medio, «la lámina de orilla puede quedar levantada por un vértice sin agua a ±2 celdas»: **descartado, no se da**. Un píxel solo lee las celdas del cuadrado de vértices en el que cae (entre `floor` y `floor + 1` de su posición, dentro de los 2 lados del cuadrado), y esas celdas están a ±2 de cada esquina: toda esquina de un cuadrado que enseña agua la encuentra. El comentario de `SHORE_REACH_CELLS` lo explica ahora.
2. Medio, «la bilineal contradice "una celda muestra agua si y solo si…"»: **arreglado en el comentario** (452f95e3). En el centro de la celda la profundidad es la suya, así que allí la regla se cumple exacta; entre centros la orilla sigue la bilineal, que es lo que pide CA-H026-3 (sin escalones). El «sin interpolar» de ADR-0010 D9 habla del tiempo entre pasos, no del espacio.
3. Menor-medio, «la media de cotas mezcla masas de agua junto a un dique»: **arreglado** (452f95e3). Ahora se toma la cota más baja de las celdas con agua: como mucho mete la orilla bajo el suelo, donde no se ve.
4. Medio (coste), «25 lecturas por vértice seco en ~1 M de vértices»: **pendiente de medida en CA-H026-6**, que exige ventana. Si la superficie pasa de su parte de 1,2 ms, se añade un corte previo barato antes del bucle. No se optimiza a ciegas.
5. Menor, «se rasterizan los triángulos secos»: el fragmento los descarta antes de leer (`near_water`). Va con el 4: solo se toca si la medida lo pide.
6. Menor, «división por `edge_fade_depth_m` y `deep_colour_depth_m` sin guarda»: **descartado**. El esquema exige `exclusiveMinimum` 0 y 0,2 (`water_view.schema.json:26,29`).
7. Menor, «una marca opaca bajo el agua queda teñida»: las marcas de hoy (`PlanDrawing`, `MagnetMarker`, `PivotMarker`) son transparentes o `no_depth_test` y se dibujan después del agua. Queda para la captura con una marca sobre agua profunda (CA-H026-8).
8. Menor, «LOD de Terrain3D de lejos frente a una lámina de 5 cm»: solo se ve en captura (CA-H026-4).
Lo verificado sin defecto: la alineación con los centros de celda, la cobertura de los bloques, la precisión de float32, que no haga falta filtrado, `cull_back`, sin sombra, el orden de `_ExitTree` y el AABB.

**Revisión previa independiente** (menor, 2026-12-22): `SHORE_REACH_CELLS` del sombreador debía seguir a `VertexStrideCells` del C#. **Arreglado**: ahora es el uniform `shore_reach_cells`, que `WaterSurfaceView` rellena con `VertexStrideCells`; hay una sola fuente. Presentación pura: se verifica con captura.

**Autorrevisión** (`/revisar-codigo` lo pasa la revisión previa independiente): sin Godot en `Simulation`; sin valores de diseño en el código (las constantes técnicas llevan comentario); `_Process` no reserva memoria por fotograma (`Show` compara un `Rid`); métodos ≤ 30 líneas.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
