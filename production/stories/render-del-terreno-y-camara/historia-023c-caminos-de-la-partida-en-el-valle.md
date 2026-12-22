# Historia 023c: Los caminos de la partida en el valle

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Bloqueada (espera a la [023b-2](historia-023b-2-caminos-en-el-sombreador.md) y, para las capturas con caminos confirmados, a herramientas [018b-2a](../herramientas-de-trazado/historia-018b-2a-cablear-confirmar.md), en curso en `sesion/r613-018b2`). Premisas comprobadas el 2026-12-22 (sesión r623) contra `main` en `74c2833c`: 022, 023a, 019b-3, 029 y herramientas 013a y 013b Hechas; la raíz publica la red (`SessionRoads.cs:44`) y `roads.build` tiene su manejador (`SessionRoads.cs:87`). 4 archivos de producción recontados. Sin hash montado ni soak. Pide capturas con semilla anotada revisadas por el usuario
> **Capa**: Presentación
> **Tipo**: Visual (la entrega de la red, con test)
> **Estimación**: M
> **Rama**: la que dé la principal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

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
- [ ] CA-H023c-1: `ValleyRoadField` (nuevo, `Presentation/View`) recibe de `ValleyTerrainFeed` la red de cada publicación y, solo cuando es **otro objeto** que el último entregado, la pasa por `RoadFieldSection.DrawnIn` y `RoadFieldTracker.Update` y marca en la bomba los trozos que este devuelve. Test antes que la implementación, con un doble de `IRoadFieldTarget`: dos publicaciones con la misma red → `Update` una vez (aserción que falla con la entrega ingenua: «llamadas = 1» frente a 2); una red nueva con un tramo más → se escriben las teselas de sus trozos.
- [ ] CA-H023c-2 (antes CA-H023c-5): con la misma red, un fotograma no llama a `DrawnIn` ni a `Update` y no reserva memoria (`GC.GetAllocatedBytesForCurrentThread()` igual antes y después de `Frame` sin publicaciones nuevas; test). La bomba sube como mucho `road_tiles_per_frame_max` teselas por fotograma y hace un solo `CommitTiles` (lo cubre la 023a; aquí se comprueba que `Frame` la llama solo con el terreno construido).
- [ ] CA-H023c-3: un tramo que desaparece de la red (cancelado o desmantelado) o pasa a un estado que no se dibuja marca sus trozos y la bomba llama a `RemoveTile` en los que se quedan sin camino (test con el doble). Captura antes y después cuando la interfaz pueda cancelar; hasta entonces se anota en la ficha como pendiente.
- [ ] CA-H023c-4 (antes CA-H023c-2 y -4): en el valle generado (semilla anotada), un camino trazado y confirmado con la herramienta se ve **en obras** al paso siguiente (en pausa, al reanudar), y construido cuando la partida lo lleve a `Built`; sin huecos entre teselas vecinas. Capturas cerca y lejos en `production/informes/capturas/`, revisadas por el usuario. Si en la partida real la obra no llega a construido en un tiempo razonable de captura, se anota el motivo y la captura del construido es la de la 023b-2.
- [ ] CA-H023c-5 (antes CA-H023c-6, revisión r295 hallazgo 12): `RoadFieldTile.Generate` y `RoadFieldSection.ReachWith` no usan LINQ ni reservan en el camino de `ReachWith` / `Touches`: se recorre el eje con bucles y `nearby` se llena con un bucle. Test antes que la implementación: la reserva de `Generate` con una sola sección, sin la tesela y su lista de salida, es 0 B (fallo inicial esperado: > 0 B por los enumeradores de `Axis.Min` / `Axis.Max` y de `Where`). Se anota, para un camino de 1 000 y de 10 000 puntos de eje, el tiempo de `Generate` de una tesela; si pasa de 1 ms se propone un tope por trabajo, sin rebajar el límite de 2 ms.

## Notas de implementación
- `ValleyRoadField` guarda la última red entregada (referencia), la lista de secciones dibujadas de esa red (la que necesita `UploadFrame`), el tracker y la bomba. `ValleyTerrainFeed` recibe un `ValleyRoadField?` opcional en su constructor (sin él, el valle de hoy y sus tests no cambian), le entrega `publication.Shared<PublishedRoadNetwork>()[^1]` si la publicación trae red y, con el terreno construido, llama a su subida en `Frame`.
- `ValleyView` crea `ValleyRoadField` con `RoadFieldSettings` (trozo del mapa, `road_field_cell_mm`, `road_field_margin_mm`), `road_tiles_per_frame_max` y el adaptador como destino. Una red que llega antes de construir el terreno se guarda y se sube tras `Build`.
- Los trozos del campo son los trozos de vista de la 022 (`ChunksX × ChunksZ` del `TerrainHeightLayout`).

## Fuera de alcance
- Distancia al contorno de las piezas, uniones y tramos curvos: [023d](historia-023d-campo-con-el-contorno-de-las-piezas.md) (antes CA-H023c-7 y CA-H023c-8, que esperan a herramientas 052b).
- Construir o cancelar caminos desde la interfaz (herramientas-de-trazado), pasarelas, muros, acequias.

## Archivos
- src/Presentation/View/ValleyRoadField.cs (nuevo)
- src/Presentation/View/ValleyTerrainFeed.cs (de 019a: entrada opcional de la red)
- src/Presentation/View/RoadFieldTile.cs (CA-H023c-5, sin LINQ)
- src/Game/Valley/ValleyView.cs (de 019a: monta `ValleyRoadField`)

4 archivos de producción, recontados el 2026-12-22 contra `main` en `74c2833c`. `RoadFieldTracker.cs` no se toca: su `Update` asigna, pero ya solo corre una vez por red nueva. Ya no hay `RoadFieldSample.cs` ni `ShowSampleRoads`: la muestra es la de la 023b-2. Tests: `tests/Presentation.Tests/View/ValleyRoadFieldTests.cs` (nuevo), `RoadFieldTests.cs`, `ValleyTerrainFeedTests.cs`.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: test xUnit antes que la implementación para CA-H023c-1, -2, -3 y -5; capturas con godot-mcp-runtime revisadas por el usuario para CA-H023c-4.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [023b-2](historia-023b-2-caminos-en-el-sombreador.md) (y por ella 023b-0, 023b-1, 036 y 020a), [019b-3](historia-019b-3-camara-en-pantalla.md) y [029](historia-029-viewmirror-tolera-capas-que-no-replica.md) (Hechas), herramientas-de-trazado 013a y 013b (Hechas) y, para CA-H023c-4, herramientas [018b-2a](../herramientas-de-trazado/historia-018b-2a-cablear-confirmar.md) integrada.
- Comparte `ValleyView.cs` con 020a, 020b, 023b-2, 026 y 036: en serie.
- Desbloquea: [023d](historia-023d-campo-con-el-contorno-de-las-piezas.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
