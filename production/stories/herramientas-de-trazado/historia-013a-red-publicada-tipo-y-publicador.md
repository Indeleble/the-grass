# Historia 013a: La red de caminos publicada: tipo y publicador

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-17)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r246-herramientas-013a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: primera mitad de la [013](historia-013-red-de-caminos-publicada.md) (D114). Es el puerto entre la simulación y sus lectores de la vista (015a, render 022), sin raíz de composición.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 1, 11 y 16; `logistica/caminos` (aprobada), estados
**Requisitos**: TR-trazado-010, TR-cam-004
**ADR**: ADR-0010 (aprobado), nota del 2026-12-02: la red de caminos se publica como objeto inmutable por referencia (forma B), en milímetros; ADR-0016 (aprobado) D8: lo que un evaluador lee debe estar publicado.
**Versión del ADR**: ADR-0010 2026-12-01; ADR-0016 2026-12-02
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Comprobado en el código (2026-12-16)**: `RoadNetwork`, `IRoadNetworkReader` y `RoadSection` (con `TypeId`, `WidthMm`, `PlanMode`, `ProfileMode`, `Condition`) existen en `src/Simulation/Roads/`; `SharedSnapshot` existe en `src/Simulation/Publication/`; ahí no hay nada de caminos. `Presentation` puede nombrar `TheGrass.Simulation.Publication` y no `TheGrass.Simulation.Roads` (`ArchitectureTests`).

## Criterios de aceptación
- [x] CA-H013a-1: dada una red con varios caminos y uniones, el publicador añade a la publicación un objeto inmutable con sus nodos y sus tramos: id, nodos de inicio y fin, camino, eje en `Mm2`, ancho, modos de planta y de alzado. — `Publish_SharesTheNodesInAscendingOrder`, `Publish_SharesTheSectionsWithTheirRoadNodesWidthAndModes`, `Publish_SharesTheSampledAxisInMillimetres`
- [x] CA-H013a-2: cada tramo publicado lleva su **tipo** (id de contenido) y su **estado**, este último como enumerado declarado en `TheGrass.Simulation.Publication` con un valor por cada `RoadSectionState`, y si la obra ha empezado. Un test recorre todos los valores de `RoadSectionState` y falla si alguno no tiene correspondencia. Con esto `Presentation` puede filtrar qué se dibuja (render 022, CA-H022-2) sin nombrar `TheGrass.Simulation.Roads`. — `StateOf_EveryStateOfASection_HasItsOwnPublishedValue`, `Publish_SharesTheStateAndWhetherTheWorksHaveStarted`, `Publish_SharesTheTypeOfEachSection`
- [x] CA-H013a-3: la red publicada responde a nodo, tramo, eje y «tramos cerca de un rectángulo» con los mismos resultados y en el mismo orden que `IRoadNetworkReader` sobre la red del estado en ese paso. — `Queries_GiveWhatTheReaderOfTheStateGives`, `SectionsNear_GivesWhatTheReaderOfTheStateGivesInTheSameOrder`
- [x] CA-H013a-4: tras un cambio en la red (tramo nuevo o cambio de estado de un tramo) sale un objeto nuevo y el anterior no cambia; sin cambios, se reutiliza la misma referencia. — `Publish_WithoutChanges_SharesTheSameReference`, `Publish_After*`
- [x] CA-H013a-5: el hash del estado es el mismo con y sin ejecutar el publicador; la red publicada no se guarda. — `Publish_DoesNotChangeTheStateThatIsHashedAndSaved`, `ThePublishedNetwork_IsNotSaved`

`[PREGUNTA: aplicada la recomendada: si la red aún no guarda los polígonos de las uniones, se publica lo que guarda y los polígonos entran con la historia de caminos que los calcule; no se calculan aquí]`

## Archivos
Producción: 5.
- src/Simulation/Publication/PublishedRoadNetwork.cs (nuevo: red, filas y enumerado de estado)
- src/Simulation/Roads/RoadNetworkPublisher.cs (nuevo)
- src/Simulation/Roads/RoadNetwork.cs (enumerar nodos, contador de cambios y dimensiones de trozos, internos)
- src/Simulation/Roads/RoadNetwork.Saving.cs (una línea: la carga sube el contador)
- src/Simulation/Roads/RoadNetwork.Reader.cs (el cálculo de trozos de un rectángulo se comparte con la red publicada)
- tests/Simulation.Tests/Roads/RoadNetworkPublisherTests.cs (nuevo; no cuenta)

## Fuera de alcance
Registrar el publicador en la raíz (013b); los lectores de la captura (015a); pasarelas (épica aplazada); la tabla de caras con canal; dibujar los caminos (render 022 y 023).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación.

**Fallo inicial** (solo firmas; `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadNetworkPublisherTests"`, compila y falla por aserción):
- `Publish_AfterANewNode_SharesANewObject`, `Publish_SharesTheTypeOfEachSection`, `SectionsNear_GivesWhatTheReaderOfTheStateGivesInTheSameOrder` y los demás que publican: `Assert.Single() Failure: The collection was empty` (la publicación no lleva ningún `PublishedRoadNetwork`).
- `StateOf_EveryStateOfASection_HasItsOwnPublishedValue`: `NotImplementedException`.
- Pasan ya con solo firmas, por ser guardas: nombres de los modos, «no se guarda» y el hash sin cambios.

**Verde final** (`4d944b69`):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8296 (Simulation) y 1481 (Presentation), 0 fallan; build sin warnings; `dotnet format TheGrass.sln --verify-no-changes` sin cambios.
- Lentas: `Roads` 3 pasan; `Publication`/`Publicacion` 1 pasa.
- Hash montado sin cambios: SimCli `--seed 1 --days 1`, `day=1 time=12:00 step=360 total=f0111ffd7b28c296` (parada tras ese punto; sin soak: el publicador aún no está montado en la raíz).

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `PublishedRoadNetwork.cs`, `RoadNetworkPublisher.cs`, `RoadNetwork.cs`, `RoadNetwork.Saving.cs`, `RoadNetwork.Reader.cs`, `RoadNetworkPublisherTests.cs`
1. Cualquier cambio en la red reconstruye el objeto entero (todos los tramos, también los finales, con copia de sus ejes) en el hilo de simulación — Consecuencia: con una red grande y muchos cambios de estado puede salir un pico en la fase 7 — Propuesta: medir con SimCli cuando 013b lo monte en la raíz.

## Dependencias
- Depende de: nada pendiente (la red existe en el código). No espera a montaje 019 ni a la pasarela.
- Desbloquea: 013b, 015a y render 022.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS).
