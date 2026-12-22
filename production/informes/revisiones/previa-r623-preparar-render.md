# Revisión previa: sesion/r623-preparar-render

> **Revisor**: sesión r627-previa-render (solo lectura, sin dotnet) · **Fecha**: 2026-12-22
> **Diff**: `main...sesion/r623-preparar-render` (base `74c2833c`, 4 commits `6f637b96..442699bb`, 13 fichas en `production/stories/`, sin código)
> **Alcance**: particiones de la 023b (023b-0/1/2, 023c recontada, 023d nueva), la 020 (020a/020b) y la 018b-2b (2b-1/2/3)

## Filtro sin modelo
No aplica: la rama no toca `src/`, `data/` ni `tests/` (ni premisas ni batería que pasar).

## Lo comprobado (cuadra con el código de `main`)
- 018b-2b-1: `PlanConfirmation._sentStrokes` (`PlanConfirmation.cs:61`), `TryDiscard` tras `Send` (`:193`), `Returned` con `Reason` (`:207`); `RoadToolFeed.Summary` (`RoadToolFeed.cs:42`) sin `Outcome`; `RoadPlanController.Outcome` (`:69`); `ReasonCode` en `CommandOrigin.cs:26`; `BuildRoadRejections.NotBuildable`=1 y `UnknownType`=2 (`BuildRoadCommands.cs:135-137`); `RejectionReasons.ResultChanged`=−1. La 018b-2a (`sesion/r613-018b2`) toca `RoadToolFeed`, `RoadPlanController` y `RoadToolSession`: la espera está bien puesta.
- 018b-2b-2/3: `ToolPanelState` (`ToolPanel.cs:16`), `tools.po` en `en` y `es`, `data/game/tools/drawing.jsonc`, `TerrainHeightSampler` en `RoadToolNode`, TD-519 abierta sobre `PlanDrawing.cs`.
- 020a: `_background_mode = 1u` (`terrain_surface.gdshader:59`, `:421`), `view_distance_m` en `data/game/camera/`, `draw_offset_m`, `ValleyTerrainFeed.Built`, `TerrainPicker`, la captura `2026-12-18-render-028b-2-borde.png`.
- 023b-0: `road_pattern_step_mm` y `road_in_works_colour` en el jsonc, el esquema y `TerrainViewBinding.cs:74-75`; `SchemaMigrations.Register` existe.
- 023b-1: `IRoadFieldTarget` (`WriteTile`, `RemoveTile`, `CommitTiles`) en `Presentation/View`; `Terrain3DView.cs` tiene 349 líneas; el comentario de `Colours` («keeps its plain colour», `TerrainBuildSource.cs:8`).
- 023c: `RoadNetworkPublisher` solo reconstruye al cambiar `Revision` (`RoadNetworkPublisher.cs:42-46`); `PublishedRoadNetwork` con constructor `internal`; `RoadMagnetNetworkTap`; `SessionRoads.cs:44` y `:87`; constructor de `ValleyTerrainFeed` (`:30`) y `RoadFieldUploadPump.UploadFrame`; LINQ en `RoadFieldTile.cs:65-68` y `:130` (fallo inicial de CA-H023c-5 bien previsto).
- Recuentos por ficha ≤ 5: 3/5/4 (023b), 4 (023c), 3-4/3 (020), 4/4/3 (018b-2b). Las fichas enlazadas existen (036, 023a, 052a, 052b, 018b-2a, 019b-3, 028b-2, 029). Las dependencias en serie por `Terrain3DView.cs`, `ValleyView.cs`, el sombreador y `RoadToolSession.cs` son coherentes entre sí. Los criterios son comprobables (test con la aserción que falla, o una captura concreta).

## Hallazgos
| Id | Gravedad | Archivo:línea | Hallazgo y escenario |
|---|---|---|---|
| m1 | menor | `historia-018b-2b-marca-en-cola-y-rechazo.md:1` (Estado) | Dice «9 archivos de producción»; sin repetidos son 10 (4 de la 2b-1 + `RoadToolSession`, `ToolPanel` y dos PO + `QueuedPlanMarks` y `RoadToolNode`). Quien recuente el índice no cuadra la cifra. |
| m2 | menor | `historia-023b-sombreador-de-caminos.md:1` (Estado) | «9 archivos (5 de código, 1 sombreador, 3 de datos y su binding)»: sin repetidos son 11 (3 + 5 + sombreador, `ValleyView.cs` y `RoadFieldSampleTiles.cs`). El desglose deja fuera `ValleyView` y la muestra. |
| m3 | menor | `historia-020a-faldon-y-borde-del-mapa.md` (Diagnóstico, 3.ª viñeta) | Cita `terrain_surface.gdshader:548-549` para las vecinas del oeste y del norte, pero esas líneas son solo las del oeste (`h_west_0/1`); las del norte son la `:550-551`. El diagnóstico de CA-H020a-2 iría a mirar media cuenta. |
| m4 | menor | `historia-023b-0-datos-del-camino-dibujado.md` (Notas, 3.ª viñeta) | Pide «ver cómo declara su migración otra tabla con `SchemaMigrations` de versión > 1», pero ninguna existe (todas son `new SchemaMigrations(1)`): esta es la primera. Conviene decir que se usa `SchemaMigrations(2)` con `Register(1, step)` (`src/Content/SchemaMigrations.cs:23`), sin archivo nuevo, y que el test de CA-H023b0-2 es el primero que ejercita una migración real en una tabla de presentación. |
| m5 | menor | `prototypes/geometria-uniones/README.md:140` y `:151` (fuera de la rama) | Las filas G4 y G15 del `## Destino` siguen diciendo «render 023c (CA-H023c-7 / -8)», pero la rama los pasa a la 023d. La trazabilidad del spike apunta a una ficha que ya no los tiene (regla 6 de `spikes.md`). Lo arregla la rama si reclama la ruta; si no, la principal al integrar. |

## Para la principal (no son hallazgos)
- Las tablas de las épicas siguen con las fichas madre: `render-del-terreno-y-camara.md:84` (020 «Bloqueada») y `herramientas-de-trazado.md:143` (018b-2b «Borrador»). Faltan las filas de 023b-0/1/2, 023d, 020a/b y 018b-2b-1/2/3, que añade `comprobar-epicas.ps1` tras integrar.
- La 020a y la 023b-0 quedan `Lista` y no comparten archivos: pueden ir a la vez (la 020a, en serie con la 036).

## Repaso (2026-12-22, commit `46c79049`)
m1-m5 corregidos: 10 y 11 archivos recontados, `:548-551` con oeste y norte, nota de `SchemaMigrations(2)` sin archivo nuevo, G4 y G15 apuntan a la 023d. Solo se cambió texto de fichas y del README del spike.

Veredicto: APROBADA
Hallazgos abiertos: 0
