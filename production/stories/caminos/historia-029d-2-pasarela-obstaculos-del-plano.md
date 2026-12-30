# Historia 029d-2: Pasarela: los acopios y edificios como obstáculos, en el comando y en la vista previa

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: sesion/r1075-pasarela-obstaculos
> **Última actualización**: 2026-12-28
> **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: M
> **Origen**: [029d](historia-029d-pasarela-reglas-y-obstaculos-del-plano.md), partida el 2026-12-25. La ficha original no contaba `BuildRoadHandler` (crea sus lectores sin obstáculos) ni `CaptureReaders` (la vista previa vería otra cosa que el comando).
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 D7 y D8 (aprobado)

## Criterios de aceptación
- [x] Un lector responde `Stockpile` en la celda de un acopio de terraformación y nada en una libre, tanto sobre el estado como sobre los acopios publicados de la captura. (`Obstacles_AnswerStockpileOnItsCellAndNothingOnAFreeOne`)
- [x] CA-62c sobre esos lectores, con `FootbridgeRules` de prueba: pasarela sobre un acopio a 2,00 m y 6,00 m, `deck_over_stockpile`; sin el acopio, construible. (`Deck_OverAStockpile_IsNotBuildableAtAnyHeight`)
- [x] Edificios: la fuente es un neutro con nombre (`Absent…`); con un doble de edificios, `deck_over_building`. (`Buildings_WithoutTheirSystem_AreNone`, `Deck_OverABuildingOfTheSource_IsNotBuildable`; el neutro se llama `NoRoadBuildings`, ver Desviaciones)
- [x] `roads.build` y la vista previa dan la misma huella con un acopio bajo el plano. (`Build_AndThePreview_GiveTheSameFingerprintWithAStockpileUnderThePlan`)
- [x] La vista previa no cambia el hash de la red ni el de los acopios. (`Preview_ChangesNeitherTheNetworkNorTheStockpiles`)

## Archivos (4)
`src/Simulation/Roads/RoadObstacles.cs` (nuevo), `RoadStateReaders.cs`, `BuildRoadHandler.cs` (fuente opcional en el constructor), `src/Simulation/Preview/CaptureReaders.cs`.
`src/Simulation/Session/` no se toca: es de montaje 031a.

## Desviaciones
- [PREGUNTA: aplicada la recomendada] El neutro es `NoRoadBuildings` y no `Absent…`: `AbsentPortsTests` exige que todo tipo `Absent*` viva en `Session`, que esta ficha no toca, y la vista previa (`Preview`) no debe depender de la raíz de composición.
- Revisión previa, H1: mover un nodo tampoco veía los obstáculos. `MoveNodeHandler` y `RoadSectionsAgain` reciben la fuente opcional (`EditRoadHandlers.cs` y `RoadSectionsAgain.cs`): la historia toca 6 archivos de producción. `SessionRoads` se la pasará con montaje 031a.
- En la partida, la vista previa ya ve los acopios y `roads.build` todavía no (`SessionRoads` no le pasa la fuente; montaje 031a). No se nota porque la partida no monta las reglas de la pasarela.

## Dependencias
029d-1. En serie por `BuildRoadHandler.cs` con 029c-3 y 010d-1.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FootbridgeObstacleTests" -m:1`, con `RoadObstacles` neutro: 7 fallan y 3 pasan (los casos sin acopio).
```
Obstacles_AnswerStockpileOnItsCellAndNothingOnAFreeOne: Assert.Equal() Expected: Stockpile Actual: None
Deck_OverAStockpile_IsNotBuildableAtAnyHeight: Assert.Equal() Expected: NotBuildable Actual: Buildable
Deck_OverABuildingOfTheSource_IsNotBuildable: Assert.Contains() Item not found in collection
Build_AndThePreview_...: falla la orden; Preview_ChangesNeitherTheNetworkNorTheStockpiles: falla
```
**Verde final**: rápidas de la solución con `-m:1`: Presentation 3482 en verde; Simulation 11148 en verde, 1 omitida y 1 fallo (`AbsentPortsTests`), corregido en `9f33e77a8` y repasado con sus 26 pruebas. Lentas de Roads, Session y SimCli en Release: 93 en verde. `dotnet format --verify-no-changes` sin cambios. SimCli `--seed 1 --days 1` en Release: día 1 12:00 `d0dd847bbbbb5eac` (sin cambio), 24:00 `52eada2e84f6e527`, sin infracciones de conservación. Commits: test `775b31ce1`, feat `f4dec19f4`, fix `9f33e77a8`.
**Arreglo de la revisión previa (H1)**: test `d7591097d`. Fallo inicial, sin pasar la fuente al replanificar: `MoveNode_DraggingAFootbridgeOverAStockpile_IsRejected(hasStockpile: True)`, `Assert.Equal() Expected: True Actual: False`. Verde: las 1609 pruebas de Roads (1 omitida). Pasada final tras los arreglos: rápidas de la solución (Presentation 3482; Simulation 11152 y 1 omitida), lentas de Roads, Preview, Session y SimCli en Release (93) y SimCli `--seed 1 --days 1` con el hash sin cambio (12:00 `d0dd847bbbbb5eac`, 24:00 `52eada2e84f6e527`). Arreglo en `56d6beb53`.

## Revisión de código
Repaso de la propia sesión sobre el diff (`775b31ce1..9f33e77a8`); **la revisión independiente previa a la integración está pendiente**.
- `RoadObstacles` solo lee; la consulta crece con los acopios por cada celda preguntada, como `Stockpiles.Covers`.
- `obstacles` es opcional en `BuildRoadHandler` y `RoadStateReaders`: quien no lo pasa sigue como antes. Lo pasa montaje 031a.
- Sin defectos abiertos que yo haya visto.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores sin recopilar; soak de 10 dias no repetido desde caminos 041
