# Historia 110: El plano de caminos admite trazos de pasarela

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S-M
> **Origen**: sin ella nadie puede pedir una pasarela: la subherramienta existe (`SubTool.Footbridge`) pero el ensamblador manda siempre el tipo 0.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9; `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)

## Criterios de aceptación
- [x] Cada trazo del plano recuerda si es camino o pasarela; se fija al empezarlo y lo conservan terminar, reabrir, invertir, deshacer y la devolución de un plano rechazado.
- [x] El ensamblador manda cada tramo de pasarela con el id del tipo marcado en las reglas; un plano mezcla ambos.
- [x] Un trazo de pasarela sale con cada extremo a su altura sobre el punto elegido; por defecto 0,5 m, con el valor en `data/`. El plano guarda una altura por extremo, para que la 156 la cambie.
- [x] Sin reglas de pasarela, un trazo de pasarela no se ensambla.
- [x] La consulta, la confirmación y las piezas usan el mismo ensamblado.
- [x] Con una pasarela y un camino en el plano, deshacer todo y rehacer devuelve a cada trazo su clase, aunque la subherramienta activa sea otra. Test antes.

## Nota de implementación
La clase viaja en `PlanSpan`, que `PointPlaced` ya guarda: `PlanContent.Add` la toma del primer punto del trazo (cuyo tramo hoy se ignora) y `PlanStroke` la conserva al terminar, reabrir e invertir. Así deshacer y rehacer la mantienen sin tocar `PlanHistory.cs`.

Al implementarla:
- La clase va en `PlanStroke.Footbridge` (y viaja en el primer `PlanSpan`), no en `SubTool`: un plano rechaza trazos de dos subherramientas distintas.
- El plano guarda por extremo la altura **sobre el terreno** y cómo preguntar el terreno; la cota absoluta se calcula al ensamblar, así sigue al terreno si cambia antes de confirmar.
- `PieceCutter` ensambla sin alturas: corre en el hilo del trabajador y no puede leer el relieve de la vista.
- Lista de arquitectura: `RoadFootbridgeRules` se da de alta como valor que Presentation puede leer.

## Alturas (decisión del usuario, 2026-12-28)
Los dos extremos tienen altura configurable, 0,5 m por defecto; elegirla es la historia 156.

## Archivos (6)
`src/Presentation/Tools/PlanStroke.cs`, `ToolPlan.cs`, `RoadPlanAssembler.cs`, `PlanGhost.cs` (`AssemblerOf`), `RoadPlanController.cs`, `PieceCutter.cs`.
Tests: `FootbridgeStrokeTests.cs` (nuevo), `RoadPlanControllerTests.cs`, `PlanGhostTests.cs`, `ArchitectureTests.cs`.
El dato de 0,5 m y el suelo del valle son la [110b](historia-110b-la-altura-por-defecto-y-el-suelo-de-la-pasarela.md).

## Dependencias
029d-1 (`Implementada`, ya en `main`; no `Hecha`). En serie por `ToolPlan.cs` con 051, y por `RoadPlanAssembler.cs` con 041 y 051b.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Footbridge" -m:1`, con las firmas vacías: 12 fallan y 38 pasan.
```
FootbridgeStrokeTests.AStrokeStartedWithTheFootbridge_StaysOne_...   Assert.NotNull() Failure: Value is null
FootbridgeStrokeTests.UndoingAllAndRedoing_GivesEachStrokeItsClass   Expected: [True, False] Actual: [False, False]
FootbridgeStrokeTests.TheAssembledPlan_MixesARoadAndAFootbridge      Expected: [(0, 4000), (1, 1500)] Actual: [(0, 4000), (0, 4000)]
FootbridgeStrokeTests.TheEndsOfAFootbridge_AreTheirHeight...         Expected: [1016000, 1026000] Actual: [0, 0]
FootbridgeStrokeTests.WithoutFootbridgeRules_...                     Assert.Single() Failure: 2 items
RoadPlanControllerTests.AFootbridgeStroke_IsAskedAndConfirmed...     Expected: (1, 1200, 5100) Actual: (0, 1500, 0)
PlanGhostTests.TheGhostOfAFootbridge_IsAssembledWithItsType          Expected: 1 Actual: 0
```
Segundo ciclo (las piezas): `ThePiecesOfAFootbridge_AreCutWithoutAskingTheGround` fallaba con `Expected: null Actual: "The ground is of the view."`.

**Verde final** (2026-12-28): `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 3527 de 3527; Simulation 11236 y 1 fallo (la lista de arquitectura), corregido y repetidas sus 61 en verde. Lentas en Release: `Content` 381 de 381, `Tools` 5 de 5. Build sin warnings y `dotnet format` limpio. Sin lentas de `SimCli`/`Session` ni hash: no cambia la simulación ni datos del hash.

## Revisión de código
Repaso de la propia sesión (no es la independiente, que queda pendiente), sobre el diff de la 110 y la 110b.
- Sin defectos abiertos. Corregidos: un comentario atrasado en `PlanCut.AssemblerOf` y una línea demasiado larga.
- A mirar: la alta de `RoadFootbridgeRules` en `ArchitectureTests`, y el delegado del terreno guardado en el trazo (solo el hilo de la vista puede pedir alturas).
- Deuda: `comprobar-deuda` no da ninguna EXACTA; las CARPETA de `src/Content` no cumplen su disparador.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: es la 111)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
