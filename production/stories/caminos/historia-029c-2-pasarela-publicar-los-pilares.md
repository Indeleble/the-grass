# Historia 029c-2: Pasarela: los pilares se leen de la red y se publican

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: sesion/r1075-pasarela-obstaculos
> **Última actualización**: 2026-12-28
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: [029c](historia-029c-pasarela-pilares-en-el-tramo.md), partida el 2026-12-25.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 D8 y D10 (aprobado)

## Criterios de aceptación
- [x] `IRoadNetworkReader` da los pilares de un tramo; la red, la publicación y el lector de la captura dan los mismos, en el mismo orden. (`PiersOf_GivesTheSameInTheSameOrderOnTheThreeReaders`)
- [x] La publicación no se rehace si la red no ha cambiado. (`Publish_AfterNewPiers_SharesThemAndWithoutChangesTheSameObject`)
- [x] Un tramo sin pilares los da vacíos en los tres lectores. (`PiersOf_ASectionWithoutThem_IsEmptyOnTheThreeReaders`)

## Archivos (5)
`src/Simulation/Roads/IRoadNetworkReader.cs`, `RoadNetwork.Reader.cs`, `RoadNetworkPublisher.cs`, `src/Simulation/Publication/PublishedRoadNetwork.cs`, `src/Simulation/Preview/CaptureRoadReader.cs`.
Los dobles de `IRoadNetworkReader` de producción (`NoRoadsAround`, en `PlanGhost.cs`) no deben necesitar cambios: el miembro nuevo trae un valor por defecto vacío.

## Desviaciones
- Archivos reales: `IRoadNetworkReader.cs`, `RoadNetworkPublisher.cs`, `PublishedRoadNetwork.cs`, `CaptureRoadReader.cs`, `NetworkAsBuilt.cs` y `RoadSectionsAgain.cs` (6). `RoadNetwork.Reader.cs` no hizo falta. Los dos últimos envuelven la red y, con el valor por defecto, habrían dado los pilares vacíos en silencio.
- Revisión previa, H2: el reenvío de `RoadSectionsAgain.NetworkWithout` se prueba por `ReadersWithout` (`PiersOf_TheNetworkWithoutOtherSections_KeepsThem`, test `d7591097d`). Fallo inicial, sin la línea del reenvío: `Assert.Equal() Failure: Collections differ`, esperados 3 pilares y obtenidos ninguno.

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
**Verde final**: rápidas de la solución con `-m:1`: Presentation 3482 en verde; Simulation 11148 en verde, 1 omitida y 1 fallo (`AbsentPortsTests`), corregido en `9f33e77a8` y repasado con sus 26 pruebas. Lentas de Roads, Session y SimCli en Release: 93 en verde. `dotnet format --verify-no-changes` sin cambios. SimCli `--seed 1 --days 1` en Release: día 1 12:00 `d0dd847bbbbb5eac` (sin cambio), 24:00 `52eada2e84f6e527`, sin infracciones de conservación. Commits: test `df92d6c7b`, feat `987a92f61`.

## Revisión de código
Repaso de la propia sesión sobre el diff (`df92d6c7b..987a92f61`); **la revisión independiente previa a la integración está pendiente**.
- Los pilares publicados son una copia por tramo; un tramo sin pilares no reserva memoria (`ToArray` de vacío).
- El constructor de `PublishedRoadNetwork` pasa a 6 parámetros (ya pasaba de 4); el último es opcional para no rehacer sus dobles de test.
- Sin defectos abiertos que yo haya visto.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores sin recopilar; soak de 10 dias no repetido desde caminos 041
