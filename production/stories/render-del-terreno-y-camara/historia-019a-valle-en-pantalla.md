# Historia 019a: El valle en pantalla

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-019a-valle-en-pantalla
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
Parte 1 de 3 de la [019](historia-019-escena-del-valle.md) y primer hito visible: se abre el juego y se ve el terreno del valle generado. Sin controles de cámara todavía (019b).

**Condición previa: permiso P-S, concedido por el usuario el 2026-12-17 (D128; la carpeta ya estaba aprobada en D127).**
- Con P-S se pueden crear `ValleyView.cs` y `Valley.tscn`, es decir, esta historia, y detrás de ella la 019b, la 019c y lo que escribe en esa carpeta (020, 023c, 026 y 028b), cada una con sus demás dependencias.
- P-S no sustituye a la remedición del p99 (CA-H019a-0).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): ningún caso se cierra aquí
**Requisitos**: TR-render-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D1, D2 con su nota del 2026-12-16 y D3; ADR-0010 (estado: aprobado), D4; ADR-0019 (estado: aprobado), lo mínimo de luz; ADR-0029 (estado: aprobado), D1
**Resumen del ADR**: `Game` compone: datos → `Presentation`, publicaciones → réplica → terreno. `Game` no carga `data/` con lista propia ni construye el mundo.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16) · ADR-0010 2026-12-01
**Ensamblado**: Game y Presentation
**APIs de Godot**: `Camera3D`, `DirectionalLight3D`, `WorldEnvironment`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: terreno solo a través de `ITerrainView`; toda publicación tomada se devuelve con `Release`.
- Prohibido: reglas en `Game`; retener una publicación tras `Release`.
- Límite: construcción de la vista ≤ 5 s.

## Criterios de aceptación
- [x] **CA-H019a-0 (previo: antes del primer commit de la historia). CUMPLE (2026-12-18, tras la 030, Release, tres pasadas alternadas: mediana de los p99 de 0,75 ms en 2.000 celdas con 2 regiones, 1,17 ms en el borde este y 0,77 ms en el control de 2.048; 0 B por fotograma y 0 recolecciones dentro; informe en `production/informes/capturas/2026-12-16-render-017-medida.md`, «Tras la 030»). Las medidas anteriores que no cumplían (3,10 ms en Debug, 3,17 ms en Release) se tomaron mientras `SessionHost` generaba el mundo en segundo plano. `[PREGUNTA: aplicada la recomendada: se mide con la partida ya creada, que es cuando esta historia construye el terreno (CA-H019a-5); midiendo durante la creación, tras la 030 da 2,07, 1,80 y 2,08 ms]`** Se remide el p99 de `TerrainUploader.UploadFrame` de la 017 con la máquina en reposo (sin otras sesiones, compilaciones ni Godot abiertos), en una escena temporal que no se versiona y que no depende de esta historia: mapa de 2.000 celdas, 32 trozos por fotograma en 2 regiones y 32 trozos del borde este, tres pasadas de 600 fotogramas alternadas con el control de 2.048. Se anotan p50 y p99 de cada pasada en `production/informes/capturas/`. Pasa si la mediana de los tres p99 es ≤ 2 ms en las dos series. Si no pasa, la historia no empieza: se avisa, porque lo que falta es perfilar la 017. `[PREGUNTA: aplicada la recomendada: mediana de los p99 de tres pasadas, compilación Debug como las medidas anteriores]`
- [x] CA-H019a-1: `HostedGame` expone el contenido cargado (el `LoadedContent` con el que se creó la partida, datos de presentación incluidos), sin volver a leer `data/`. Test en `HostedGameTests`, antes que la implementación.
- [x] CA-H019a-2: dada una `ISimulationView` con la publicación entera de una partida sin región de herramienta abierta (sus únicas capas de trozos son `Relief` y `Substrate`), `ValleyTerrainFeed`, con un `ViewMirror` que replica esas dos, deja la réplica completa, avisa una vez de que ya se puede construir el terreno y devuelve con `Release` cada publicación tomada, también las que solo traen filas que el valle no usa (la cota del agua, `ChunkWaterCeilingRow`). El valle no pide capas de columna ni trozos de región (`ToolRegionChunks` vacío). Tests con doble, antes que la implementación. `[PREGUNTA: aplicada la recomendada: el criterio se limita a las capas replicadas, porque ViewMirror.cs:57 lanza con un trozo de una capa que no replica; la tolerancia queda como propuesta aparte]`
- [x] CA-H019a-3: dado un paso posterior que cambia un trozo de relieve, la réplica lo recoge y el trozo llega a `TerrainUploader` por `ViewMirror.ChunkApplied`. Test.
- [x] CA-H019a-4: `TerrainUploader.UploadSnapshot` se llama una vez, tras aplicar el `FullSnapshot` y antes del primer `UploadFrame` (contrato del punto 2 de la revisión inicial de la 017). Test del orden en `Presentation`.
- [x] CA-H019a-5 (captura de la sesión; pendiente de revisión del usuario): al arrancar el proyecto se abre `Valley.tscn` y, cuando `SessionHost.Game` existe, se ve el relieve del valle generado entero, iluminado, con una cámara fija. Antes de que exista la partida la ventana responde. Captura con la semilla anotada.
- [x] CA-H019a-6: el arranque y el cierre de la ventana acaban con código 0 y `session: released`, sin errores nuevos en la salida (anotado).
- [ ] CA-H019a-7: capturas en `production/informes/capturas/` revisadas por el usuario.

## Notas de implementación
- Puerto primero: `ValleyTerrainFeed` vive en `Presentation` (sin Godot, con test) y `ValleyView` solo lo llama una vez por fotograma.
- Los datos de presentación salen de `BaseGameContent` a través de lo que expone `HostedGame`; la partida, de `SessionHost`.
- La cámara es fija y se encuadra a partir del tamaño del mapa (valor técnico, con comentario). La 019b la sustituye por la de `Presentation`.
- La luz es provisional; la épica de luz y ciclo es aparte.
- El material sigue siendo el liso de la 016. Los colores por sustrato son de la [028a](historia-028a-paleta-y-puerto-de-colores-por-sustrato.md) y la [028b](historia-028b-pintar-los-colores-por-sustrato.md).
- Comprobado contra `main` el 2026-12-17: la partida montada publica como capas de trozos `Relief` y `Substrate` (`TerrainPublisher.cs:66` y `:88`); la cota del agua va en filas, no en trozos; las capas de columna son de la región de herramienta.
- El `TerrainHeightLayout` no lo expone nadie hoy: `HostedGame` puede componerlo con la forma del `InitialTerrain` de la petición con la que crea la partida y `GridResolve.CellSizeMm`, dentro del mismo archivo. Si hiciera falta abrir `GameSession` u otro sexto archivo de producción, parar y partir.
- `ViewMirror` no se toca.

## Aparte
- Que `ViewMirror` tolere trozos de capas que no replica (hoy lanza, `ViewMirror.cs:57`) es la historia [029](historia-029-viewmirror-tolera-capas-que-no-replica.md).

## Fuera de alcance
- Tolerancia de `ViewMirror` a capas no replicadas, controles y marca del pivote (019b), medidas de fotograma (019c), comprobación del recorte del relieve (019b), colores, faldón, niebla, agua, caminos, plantas, interfaz.

## Archivos
- src/Game/HostedGame.cs
- src/Presentation/View/ValleyTerrainFeed.cs (nuevo)
- src/Game/Valley/ValleyView.cs (nuevo)
- src/Game/Valley/Valley.tscn (nuevo)
- src/Game/project.godot

5 archivos de producción, recontados contra `main` el 2026-12-17: `HostedGame.cs` y `project.godot` existen (el segundo, sin `run/main_scene`); los otros tres son nuevos. Tests, que no cuentan: `tests/Presentation.Tests/View/ValleyTerrainFeedTests.cs` y `tests/Presentation.Tests/Hosting/HostedGameTests.cs`.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: tests xUnit antes que la implementación para CA-H019a-1 a 4; capturas con godot-mcp-runtime y revisión del usuario; informe de la medida de CA-H019a-0.
**Fallo inicial** (commit `test(render-019a)`, con firmas que compilan y no hacen nada): 7 de 8 pruebas nuevas fallan por aserción: `Create_ExposesTheContentItWasCreatedWith` → `Assert.NotNull() Failure: Value is null`; `Frame_WithTheWholePublication_LeavesTheReplicaWholeAndBuildsOnce` → `Assert.Equal() Failure: Expected: 77, Actual: 0`; `Frame_AStepThatChangesAReliefChunk_ReachesTheReplicaAndTheChunkEvent` → `Expected: 123, Actual: 0`; `Frame_GivesBackEveryPublicationItTook…` → `Assert.True() Failure (Taken > 0)`; `Create_ExposesTheLayoutOfTheMapTheViewDraws`, `Frame_TheSnapshotGoesUpBeforeTheFirstFrameOfUploads` y `Frame_AsksForNoColumnLayersNorToolRegion` fallan con el valor por defecto (rejilla vacía, registro vacío, interés nulo). `Frame_WithNothingPublished_DrawsNothing` pasa por construcción (control).
**Verde final**: `ValleyTerrainFeedTests` 6/6; `Create_Exposes*` (lentas) 2/2; Presentation `Category!=Slow` 1529/1529; build sin warnings; `tools/comprobar-premisas.ps1` sin hallazgos.
**Capturas (CA-H019a-5/-7)**: Godot 4.7.2 directo con `--path` a este worktree, `--write-movie` a 10 fps, 1.152 × 648, semilla `1` (`-- --seed 1`), compilación Debug. `production/informes/capturas/2026-12-18-render-019a-valle-semilla-1.png`: el valle entero visto desde el sur a 45°, relieve con el cauce y sus terrazas, sombreado por el sol (no negro ni vacío); el terreno de alrededor es el plano gris del propio Terrain3D (faldón y niebla quedan fuera de alcance). `…-ventana-antes-de-la-partida.png`: fotograma 20, la ventana ya dibuja el fondo mientras se genera el mundo. Salida: código 0, `session: creating`, `created and paused at step 0`, `session: released`, sin líneas ERROR ni WARNING. Para repetirlo en un worktree nuevo hace falta una importación previa (`--headless --import`): sin ella Terrain3D no se registra.
**Decisiones aplicadas**: `ValleyTerrainFeed` declara el interés (`ViewInterest([], NeedsFullSnapshot: true)`) y libera cada publicación en el acto (el valle no interpola). Encuadre: distancia = mitad del lado del mapa × `full_view_margin` / sen(fov/2), con inclinación, giro y campo de visión de `data/` de cámara. Luz y ambiente provisionales en `Valley.tscn`. `HostedGame` expone además `TerrainLayout` (la rejilla que sale del tamaño del mapa de la petición). Tamaño de región 1024 y plano cercano 5 m, valores técnicos con comentario en `ValleyView`. `ArchitectureTests` prohíbe a Presentation y a Game nombrar `TerrainViewLayers` y a Game `GridResolve`: la rejilla (`LayoutOf`) y la réplica (`NewMirror`) viven en `ValleyTerrainFeed`, con los ids de capa 1 y 2 duplicados y un test que los iguala a `TerrainViewLayers`. Batería de `ArchitectureTests` 42/42 tras el cambio; la captura se tomó antes de mover ese cálculo (mismo comportamiento). Los `.uid` e `.import` que Godot generó no se commitean.

## Dependencias
- La bloqueaba la [030](historia-030-subida-sin-asignaciones.md) (quita las asignaciones de `UploadFrame` y remide el CA-H019a-0): `Implementada` el 2026-12-18.
- Depende de: [027](historia-027-media-celda-del-terreno.md) (media celda en el sombreador; ya `Implementada`), del permiso P-S (concedido, D128) y de la **remedición del p99 de la [017](historia-017-subida-por-fotograma.md) con la máquina en reposo** (punto A de su revisión r207; es CA-H019a-0).
- Ya disponibles: 015b, 016 y 017 de esta épica, y montaje 004 y 013.
- Desbloquea: [019b](historia-019b-camara-en-el-valle.md).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [~] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Una pasada, tras el filtro (`comprobar-premisas` sin hallazgos y batería rápida de Presentation en verde). Veredicto: aprobado con observaciones.
- Arquitectura: la lógica vive en `ValleyTerrainFeed` (Presentation, sin Godot, con test); `ValleyView` solo conecta y coloca la cámara. El terreno se toca solo por `ITerrainView`/`TerrainUploader`. `Game` no lee `data/` aparte: todo sale de `HostedGame.Content`.
- Sin asignaciones por fotograma en `_Process` (`in _focus`, nodos cacheados en `_Ready`).
- Observación 1 (menor): `ValleyView` guarda `_ground!` y `_game!` con `!`; es seguro porque `FrameTheValley` solo se llama tras `Start`. Se puede ordenar mejor en la 019b, que sustituye la cámara.
- Observación 2 (menor): la luz y el ambiente son números en `Valley.tscn`, provisionales hasta la épica de luz.
- Observación 3: el relieve se lee con poco contraste desde 45° y el exterior del mapa es un plano del mismo gris; es faldón/niebla/colores (fuera de alcance).

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo): capturas pendientes (016, 017, 027, 019a, 019b-3, 019b-4) aceptadas por el usuario; bateria 2026-12-18 PASS
