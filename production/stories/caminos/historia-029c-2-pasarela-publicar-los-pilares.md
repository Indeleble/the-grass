# Historia 029c-2: Pasarela: los pilares se leen de la red y se publican

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: En curso
> **Rama**: sesion/r1075-pasarela-obstaculos
> **Última actualización**: 2026-12-28
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: [029c](historia-029c-pasarela-pilares-en-el-tramo.md), partida el 2026-12-25.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 D8 y D10 (aprobado)

## Criterios de aceptación
- [ ] `IRoadNetworkReader` da los pilares de un tramo; la red, la publicación y el lector de la captura dan los mismos, en el mismo orden.
- [ ] La publicación no se rehace si la red no ha cambiado.
- [ ] Un tramo sin pilares los da vacíos en los tres lectores.

## Archivos (5)
`src/Simulation/Roads/IRoadNetworkReader.cs`, `RoadNetwork.Reader.cs`, `RoadNetworkPublisher.cs`, `src/Simulation/Publication/PublishedRoadNetwork.cs`, `src/Simulation/Preview/CaptureRoadReader.cs`.
Los dobles de `IRoadNetworkReader` de producción (`NoRoadsAround`, en `PlanGhost.cs`) no deben necesitar cambios: el miembro nuevo trae un valor por defecto vacío.

## Dependencias
029c-1. Desbloquea 029c-3 y la malla (037).

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FootbridgePierPublication" -m:1`, con los miembros nuevos devolviendo vacío: 3 fallan y 1 pasa (el tramo sin pilares).
```
PiersOf_GivesTheSameInTheSameOrderOnTheThreeReaders: Assert.Equal() Expected: [3 pilares] Actual: []
Publish_AfterNewPiers_...: Assert.Equal() Expected: [1 pilar] Actual: []
PiersOf_TheNetworkAsABuildWillLeaveIt_...: Assert.Equal() Expected: [3 pilares] Actual: []
```
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
