# Historia 029d-2: Pasarela: los acopios y edificios como obstáculos, en el comando y en la vista previa

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: En curso
> **Rama**: sesion/r1075-pasarela-obstaculos
> **Última actualización**: 2026-12-28
> **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: M
> **Origen**: [029d](historia-029d-pasarela-reglas-y-obstaculos-del-plano.md), partida el 2026-12-25. La ficha original no contaba `BuildRoadHandler` (crea sus lectores sin obstáculos) ni `CaptureReaders` (la vista previa vería otra cosa que el comando).
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 D7 y D8 (aprobado)

## Criterios de aceptación
- [ ] Un lector responde `Stockpile` en la celda de un acopio de terraformación y nada en una libre, tanto sobre el estado como sobre los acopios publicados de la captura.
- [ ] CA-62c sobre esos lectores, con `FootbridgeRules` de prueba: pasarela sobre un acopio a 2,00 m y 6,00 m, `deck_over_stockpile`; sin el acopio, construible.
- [ ] Edificios: la fuente es un neutro con nombre (`Absent…`); con un doble de edificios, `deck_over_building`.
- [ ] `roads.build` y la vista previa dan la misma huella con un acopio bajo el plano.
- [ ] La vista previa no cambia el hash de la red ni el de los acopios.

## Archivos (4)
`src/Simulation/Roads/RoadObstacles.cs` (nuevo), `RoadStateReaders.cs`, `BuildRoadHandler.cs` (fuente opcional en el constructor), `src/Simulation/Preview/CaptureReaders.cs`.
`src/Simulation/Session/` no se toca: es de montaje 031a.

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
