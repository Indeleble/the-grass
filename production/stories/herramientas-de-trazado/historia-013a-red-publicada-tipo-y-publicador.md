# Historia 013a: La red de caminos publicada: tipo y publicador

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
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
- [ ] CA-H013a-1: dada una red con varios caminos y uniones, el publicador añade a la publicación un objeto inmutable con sus nodos y sus tramos: id, nodos de inicio y fin, camino, eje en `Mm2`, ancho, modos de planta y de alzado.
- [ ] CA-H013a-2: cada tramo publicado lleva su **tipo** (id de contenido) y su **estado**, este último como enumerado declarado en `TheGrass.Simulation.Publication` con un valor por cada `RoadSectionState`, y si la obra ha empezado. Un test recorre todos los valores de `RoadSectionState` y falla si alguno no tiene correspondencia. Con esto `Presentation` puede filtrar qué se dibuja (render 022, CA-H022-2) sin nombrar `TheGrass.Simulation.Roads`.
- [ ] CA-H013a-3: la red publicada responde a nodo, tramo, eje y «tramos cerca de un rectángulo» con los mismos resultados y en el mismo orden que `IRoadNetworkReader` sobre la red del estado en ese paso.
- [ ] CA-H013a-4: tras un cambio en la red (tramo nuevo o cambio de estado de un tramo) sale un objeto nuevo y el anterior no cambia; sin cambios, se reutiliza la misma referencia.
- [ ] CA-H013a-5: el hash del estado es el mismo con y sin ejecutar el publicador; la red publicada no se guarda.

`[PREGUNTA: aplicada la recomendada: si la red aún no guarda los polígonos de las uniones, se publica lo que guarda y los polígonos entran con la historia de caminos que los calcule; no se calculan aquí]`

## Archivos
Producción: 3.
- src/Simulation/Publication/PublishedRoadNetwork.cs (nuevo: red, filas y enumerado de estado)
- src/Simulation/Roads/RoadNetworkPublisher.cs (nuevo)
- src/Simulation/Roads/RoadNetwork.cs (existe: enumerar tramos y saber si algo cambió, solo si hoy no se puede)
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

**Verde final**: —

## Dependencias
- Depende de: nada pendiente (la red existe en el código). No espera a montaje 019 ni a la pasarela.
- Desbloquea: 013b, 015a y render 022.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
