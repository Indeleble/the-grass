# Historia 023c: Los caminos de la partida en el valle

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Visual (la entrega de la red, con test)
> **Estimación**: M
> **Rama**: sesion/r810-render-023c
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte 3 de 3 de la [023](historia-023-pintar-los-caminos-en-el-valle.md): la red publicada de la partida pasa por `RoadFieldTracker` (022), la bomba `RoadFieldUploadPump` (023a) y el adaptador (023b-1/023b-2) dentro de la escena del valle. Es lo que hace **visible lo que el jugador confirma** con la herramienta (018b-2a).

Hechos del código (2026-12-22):
- `RoadNetworkPublisher` comparte **el mismo objeto** `PublishedRoadNetwork` en cada publicación mientras la red no cambia (lo reconstruye solo al cambiar `RoadNetwork.Revision`): la «versión de la red» de la vista es la referencia del objeto. No hace falta un número de versión nuevo en la simulación.
- `ValleyView` ya pasa las publicaciones por `RoadMagnetNetworkTap`, que guarda la última red para el imán; la del campo se toma en `ValleyTerrainFeed`, que ve cada publicación antes de devolverla.
- `PublishedRoadNetwork` tiene constructor `internal`: `Game` no puede fabricar una red de prueba. La muestra visual de construido, unión y obra es la de la 023b-2 (secciones, no red); esta historia comprueba la red real.

**Condición previa**: permiso P-S para `src/Game/Valley/`, concedido por el usuario el 2026-12-17 (D128).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-cam-004, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D7; ADR-0010 (estado: aprobado), red publicada como objeto inmutable
**Resumen del ADR**: la vista lee la red publicada y sube solo las teselas que cambian.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16) · ADR-0010 2026-12-01
**Ensamblado**: Game y Presentation
**APIs de Godot**: Ninguna nueva
**Reglas del manifiesto (esta capa)**:
- Obligatorio: se lee lo publicado; cada publicación se devuelve con `Release`.
- Prohibido: reglas de caminos en `Game`; reservar memoria por fotograma.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [x] CA-H023c-1: `ValleyRoadField` (nuevo, `Presentation/View`) recibe de `ValleyTerrainFeed` la red de cada publicación y, solo cuando es **otro objeto** que el último entregado, la pasa por `RoadFieldSection.DrawnIn` y `RoadFieldTracker.Update` y marca en la bomba los trozos que este devuelve. Test antes que la implementación, con un doble de `IRoadFieldTarget`: dos publicaciones con la misma red → `Update` una vez (aserción que falla con la entrega ingenua: «llamadas = 1» frente a 2); una red nueva con un tramo más → se escriben las teselas de sus trozos. — `Take_TwoPublicationsWithTheSameNetwork_IsReadOnce`, `Frame_NetworkWithOneMoreSection_WritesTheTilesOfItsChunks`
- [x] CA-H023c-2 (antes CA-H023c-5): con la misma red, un fotograma no llama a `DrawnIn` ni a `Update` y no reserva memoria (`GC.GetAllocatedBytesForCurrentThread()` igual antes y después de `Frame` sin publicaciones nuevas; test). La bomba sube como mucho `road_tiles_per_frame_max` teselas por fotograma y hace un solo `CommitTiles` (lo cubre la 023a; aquí se comprueba que `Frame` la llama solo con el terreno construido). — `Frame_WithNoNewPublication_AllocatesNothing`, `Take_TheSameNetworkAgain_AllocatesNothing`, `Frame_ManyChunksMarked_…`, `Frame_NetworkBeforeTheTerrainIsBuilt_…`
- [x] CA-H023c-3: un tramo que desaparece de la red (cancelado o desmantelado) o pasa a un estado que no se dibuja marca sus trozos y la bomba llama a `RemoveTile` en los que se quedan sin camino (test con el doble). Captura antes y después cuando la interfaz pueda cancelar; hasta entonces se anota en la ficha como pendiente. — `Frame_SectionThatEnds_TakesItsTilesAway`, `Frame_SectionRemovedNextToAnother_…`. Captura antes y después: pendiente, la interfaz aún no cancela
- [ ] CA-H023c-4 (antes CA-H023c-2 y -4): en el valle generado (semilla anotada), un camino trazado y confirmado con la herramienta se ve **construido** al paso siguiente (en pausa, al reanudar), sin huecos entre teselas vecinas. Capturas cerca y lejos en `production/informes/capturas/`, revisadas por el usuario. El estado en obras no se ve en la partida de hoy: la terraformación se aplica en el modo de validación (`SessionTerraforming.cs:158`) y `roads.work` pasa el tramo a `Built` en el mismo paso; su captura es la de la 023b-2. — capturas 1 a 3 hechas; **falta la revisión del usuario**
- [x] CA-H023c-5 (antes CA-H023c-6, revisión r295 hallazgo 12): `RoadFieldSection.ReachWith` y `RoadFieldTile.Generate` no usan LINQ. Test antes que la implementación, con `GC.GetAllocatedBytesForCurrentThread()`: `ReachWith` reserva 0 B, y `Generate` de un trozo que ninguna sección toca reserva 0 B (hoy fallan los dos: `Axis.Min` / `Axis.Max` en `RoadFieldTile.cs:70-73` y `Where(...).ToList()` en `:135`). Para lo segundo, `Generate` puede recibir `IReadOnlyList<RoadFieldSection>` y crear la lista solo si alguna sección toca. Se anota, para un camino de 1 000 y de 10 000 puntos de eje, el tiempo de `Generate` de una tesela; si pasa de 1 ms se propone un tope por trabajo, sin rebajar el límite de 2 ms. — `Generate_ChunkThatNoRoadTouches_AllocatesNothing`, `Generate_ChunkInTheBoxOfADiagonalFarFromIt_AllocatesNothing`; tiempos en Evidencias. `ReachWith` se ha quitado en los arreglos de r813: el rastreador mira cada segmento y no la caja del tramo

## Notas de implementación
- `ValleyRoadField` guarda la última red entregada (referencia), la lista de secciones dibujadas de esa red (la que necesita `UploadFrame`), el tracker y la bomba. `ValleyTerrainFeed` recibe un `ValleyRoadField?` opcional en su constructor (sin él, el valle de hoy y sus tests no cambian), le entrega `publication.Shared<PublishedRoadNetwork>()[^1]` si la publicación trae red y, con el terreno construido, llama a su subida en `Frame`.
- `ValleyView` crea `ValleyRoadField` con los `RoadFieldSettings` que ya tiene en `roads.Field` (`ValleyView.cs:147`), `road_tiles_per_frame_max` (`view.RoadTilesPerFrameMax`) y `_terrain` como destino. La muestra `--road-field-sample` de la 023b-2 (`RoadFieldSampleTiles`) no se toca. Una red que llega antes de construir el terreno se guarda y se sube tras `Build`.
- Los trozos del campo son los trozos de vista de la 022 (`ChunksX × ChunksZ` del `TerrainHeightLayout`).

## Fuera de alcance
- Distancia al contorno de las piezas, uniones y tramos curvos: [023d](historia-023d-campo-con-el-contorno-de-las-piezas.md) (antes CA-H023c-7 y CA-H023c-8, que esperan a herramientas 052b).
- Construir o cancelar caminos desde la interfaz (herramientas-de-trazado), pasarelas, muros, acequias.

## Archivos
- src/Presentation/View/ValleyRoadField.cs (nuevo)
- src/Presentation/View/ValleyTerrainFeed.cs (de 019a: entrada opcional de la red)
- src/Presentation/View/RoadFieldTile.cs (CA-H023c-5, sin LINQ)
- src/Presentation/View/RoadFieldTracker.cs (arreglo de r813: marca por segmento)
- src/Game/Valley/ValleyView.cs (de 019a: monta `ValleyRoadField`)

5 archivos de producción (4 recontados el 2026-12-25 contra `main` en `82291af3`, más `RoadFieldTracker.cs` por el hallazgo 1 de r813). `RoadFieldSample.cs` y `ShowSampleRoads` no existen: la muestra es la de la 023b-2. Tests: `tests/Presentation.Tests/View/ValleyRoadFieldTests.cs` (nuevo), `RoadFieldTests.cs`, `RoadFieldUploadPumpTests.cs` y `ViewFakes.cs` (doble compartido).

**Lo que falla hoy**: `ValleyTerrainFeed.cs:87-106` aplica cada publicación sin leer `PublishedRoadNetwork`, y nada de `src/` crea `RoadFieldTracker` ni `RoadFieldUploadPump`: el camino confirmado no se pinta.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: test xUnit antes que la implementación para CA-H023c-1, -2, -3 y -5; capturas con godot-mcp-runtime revisadas por el usuario para CA-H023c-4.
**Fallo inicial** (2026-12-25): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ValleyRoadField|FullyQualifiedName~RoadField|FullyQualifiedName~ValleyTerrainFeed" -m:1` con solo las firmas de `ValleyRoadField`: 59 tests, 11 en rojo, todos por aserción:
- `Take_TwoPublicationsWithTheSameNetwork_IsReadOnce`: `Expected: 1, Actual: 2`.
- `Frame_NetworkWithOneMoreSection_WritesTheTilesOfItsChunks`: `Expected: [0], Actual: []`.
- `Frame_ManyChunksMarked_UploadsTheCapAndCommitsOncePerFrame`: `Expected: 2, Actual: 0`.
- `Frame_NetworkBeforeTheTerrainIsBuilt_GoesUpOnlyOnceItIs`: `Expected: [2], Actual: []`.
- `Frame_WithNoNewPublication_AllocatesNothing`: `Assert.NotEmpty() Failure` (no se subió nada). `Take_TheSameNetworkAgain_AllocatesNothing`: `Expected: False, Actual: True`.
- `Frame_SectionThatEnds_TakesItsTilesAway` (2 casos): `Expected: [1, 2], Actual: []`. `Frame_SectionRemovedNextToAnother_…`: `Expected: [1], Actual: []`.
- `ReachWith_AllocatesNothing`: `Expected: 0, Actual: 160`. `Generate_ChunkThatNoRoadTouches_AllocatesNothing`: `Expected: 0, Actual: 480`.
**Fallo inicial de los arreglos de r813** (2026-12-25): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadField" -m:1`: 58 tests, 4 en rojo, todos por aserción:
- `UploadFrame_DiagonalOfAKilometre_SpendsTheCapOnlyOnTilesWithARoad`: `Expected: 34, Actual: 265` (fotogramas).
- `Update_LongObliqueRoad_MarksTheChunksWithATileAndNoOther` (2 de 3 casos): `Expected: [0, 1, 40, 41, 42, ···], Actual: [0, 1, 2, 3, 4, ···]`.
- `Generate_ChunkInTheBoxOfADiagonalFarFromIt_AllocatesNothing`: `Expected: 0, Actual: 21224`.
- `Generate_ObliqueOverlappingRoads_IsTheFieldOfTheDefinition` (hallazgo 2) nace en verde, porque el código ya era correcto. Se comprobó que falla al estropear `Range` (`Expected: 1825,8772, Actual: 2000`) y el empate de `Offer` (`Expected: Built, Actual: InWorks`).
**Verde final** (2026-12-25, tras los arreglos de r813): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2 487 y Simulation 9 552 (1 omitido), 0 fallan. `dotnet build TheGrass.sln` sin avisos y `dotnet format --verify-no-changes` correcto. Sin tests lentos en lo tocado.

**Tiempo de `Generate`** (CA-H023c-5, una tesela, eje de un punto por metro; `Generate_LongRoad_IsMeasured`, mediana; otra sesión compilando):

| Puntos de eje | Antes (Debug) | Después (Debug) | Después (Release) |
|---|---|---|---|
| 1 000 | 174,5 ms | 0,81 ms | 0,67 ms |
| 10 000 | 3 085 ms | 1,17 ms | 0,65 ms |

Tras los arreglos de r813, en Debug: 0,45 ms con 1 000 puntos y 0,68 ms con 10 000 (Release no repetido).

Pasaba de 1 ms, pero no hace falta un tope por trabajo: cada segmento recorre solo las muestras que alcanza, con el mismo resultado (`Generate_ObliqueOverlappingRoads_IsTheFieldOfTheDefinition`, contra la definición directa del campo). El coste ya no crece con el largo del camino fuera del trozo, salvo una comparación por punto. El p99 de 2 ms por fotograma en el juego no se ha medido (la máquina no estaba en reposo y la sonda no mide teselas de camino): lo recoge la [023c-2](historia-023c-2-medida-de-las-teselas-de-camino.md), `Lista`.

**Capturas** (MCP en modo attach, semilla `development`, 1600x900, `production/informes/capturas/`):
1. `2026-12-25-023c-1-f1-camino-construido-lejos.png`: F1, el camino entero sobre el terreno (antes, tres manchas sueltas).
2. `2026-12-25-023c-2-f2-dos-caminos-lejos.png`: F2, los dos caminos construidos y unidos.
3. `2026-12-25-023c-3-f2-union-cerca.png`: los mismos de cerca, sin cortes entre teselas y con la unión continua.

**Qué debe mirar el usuario**: que el camino se ve entero y pegado al terreno. Las manchas naranjas junto al borde son el sustrato que deja al aire la nivelación de las celdas de 2 m, no son del camino.

**Deuda**: `comprobar-deuda.ps1` solo da TD-534 (`ValleyView.cs`), con destino en la 041; no se toca aquí.
**Decisiones propias**: `Generate` se reescribe para recorrer segmentos en lugar de proponer un tope [PREGUNTA: aplicada la recomendada: sin tope, porque el resultado es idéntico y el coste cabe]; `ValleyRoadField.Take` devuelve si la red era nueva; `RecordingRoadTarget` pasa a `ViewFakes.cs` para compartirlo.

## Revisión de código
Fecha: 2026-12-25 · Autorrevisión de la sesión r810 (no sustituye a la independiente) · Veredicto: APPROVED · Archivos: los cuatro de «Archivos»
- Filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos.
- `Game` solo monta; la red se lee de lo publicado y cada publicación se devuelve en el `finally`. Sin números de diseño nuevos.
- Encontrado y arreglado: `Generate` tardaba 174 ms por tesela con 1 000 puntos y habría parado el juego al pintar un camino largo.
- Sin hallazgos abiertos.

**Arreglos de la revisión independiente r813** (2026-12-25, `previa-r810-render-023c.md`; falta su repaso):
1. Medio, diagonal larga: `RoadFieldTracker` y `RoadFieldTile` usan la misma prueba por segmento (`RoadFieldSquare.IsReachedBy`). Una diagonal de 1 000 m marca 67 trozos en vez de 529 y se ve entera en 34 fotogramas (0,6 s a 60 fps) en vez de 265 (4,4 s). La tesela se crea con la primera muestra que tiene camino.
2. Menor, test contra la definición: añadido.
3. Menor, comentario de `ValleyTerrainFeed.TakeRoads`: corregido.
4. Menor, medida de los 2 ms: historia 023c-2.

## Dependencias
- Depende de: [023b-2](historia-023b-2-caminos-en-el-sombreador.md) (y por ella 023b-0, 023b-1, 036 y 020a), [019b-3](historia-019b-3-camara-en-pantalla.md) y [029](historia-029-viewmirror-tolera-capas-que-no-replica.md) (Hechas), herramientas-de-trazado 013a y 013b (Hechas) y, para CA-H023c-4, herramientas [018b-2a](../herramientas-de-trazado/historia-018b-2a-cablear-confirmar.md) integrada.
- Comparte `ValleyView.cs` con 020a, 020b, 023b-2, 026 y 036: en serie.
- Desbloquea: [023c-2](historia-023c-2-medida-de-las-teselas-de-camino.md) (medida de los 2 ms) y [023d](historia-023d-campo-con-el-contorno-de-las-piezas.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
