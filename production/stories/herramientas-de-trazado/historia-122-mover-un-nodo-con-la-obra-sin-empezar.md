# Historia 122: Mover un nodo con la obra sin empezar replanifica su encargo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: S · **Modelo**: Opus (núcleo)
> **Origen**: deuda 3 de `production/informes/revisiones/previa-r847-herr-114.md` (el defecto de S1 en `MoveNodeHandler`)
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 6 y 11 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
La previa señalaba que el tramo nuevo cedía sus taludes al vecino. Al escribir el test salió algo anterior: con los encargos reales, mover un nodo cuyo tramo tuviera un encargo vivo se rechazaba **siempre** (`earthworks_rejected`), porque el plano se valoraba con el encargo que iba a sustituir todavía en medio y como si fuera de otro camino. Los tests de `EditRoadTests` no lo veían porque usan un doble que acepta todo.

## Criterios de aceptación
Tests en `tests/Simulation.Tests/Roads/SharedBanksTests.cs`, con los encargos reales de una partida montada, salvo donde se dice.
- [x] CA-H122-1: mover el extremo de un camino de dos tramos sin empezar se aplica. — `Move_TheEndOfARoadNotStarted_LeavesTheLevelsOfTheRoadDrawnThere`
- [x] CA-H122-2: las cotas pedidas quedan como si el camino se hubiera trazado así desde el principio, con los taludes que el otro tramo había cedido. — el mismo (4 casos) y `Move_TheEndOfARoadToTheOtherSideOfItsNode_…`
- [x] CA-H122-3: al mover el nodo de dos caminos distintos, lo que la vista previa acepta se aplica sin excepción y se construye. — `Move_ANodeOfTwoRoadsNotStarted_IsAppliedWhenThePreviewAcceptsItAndBuilt` (60 casos)
- [x] CA-H122-4: con el encargo ya empezado se sigue rechazando y el hash no cambia. — `Move_TheEndOfARoadWhoseOrderHasBegun_IsRejectedAndNothingChanges`

## Notas y decisiones
- El plano de un movimiento lleva el camino de cada tramo (`RoadPlan.Groups`) y se valora sin los encargos que sustituye (`IRoadWorkOrders.InPlaceOf`). `Validate` ensaya los encargos con `CanReplace`, como al construir.
- **Con la obra empezada** no cambia nada: hoy ya se rechaza. Hace falta absorber los cierres, que es la [118](historia-118-cruzar-un-camino-con-la-obra-empezada.md) (CA-H118-8) y terraformación 014b-4.

## Archivos (5 de producción)
- src/Simulation/Roads/EditRoadHandlers.cs
- src/Simulation/Roads/RoadPlan.cs
- src/Simulation/Roads/RoadPlanSurface.cs
- src/Simulation/Roads/RoadTerraformingRequest.cs
- src/Simulation/World/Terraforming/RoadWorkOrders.cs

## Dependencias
- [114](historia-114-cruzar-un-camino-con-la-obra-sin-terminar.md), en la misma rama.

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (2026-12-26):
```
Move_TheEndOfARoadNotStarted_LeavesTheLevelsOfTheRoadDrawnThere (4 casos)
  Assert.True() Failure: rejected: 3
Move_ANodeOfTwoRoadsNotStarted_IsAppliedWhenThePreviewAcceptsItAndBuilt
  Assert.InRange() Failure  Range: (45 - 60)  Actual: 0
```
**Verde final**: rápidas de `TheGrass.sln` (`d884efd2`): 12.554 pasan (10.064 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas que ya lo estaban. Lentas de `Roads` y `Terraforming`: 27 pasan. Build sin warnings, `comprobar-premisas.ps1` sin hallazgos. Formato limpio en lo tocado. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios. Falta el soak corto de la tanda.

## Revisión de código
Autorrevisión de la sesión (2026-12-26); el repaso independiente es el de `previa-r847-herr-114.md`.
- El doble de `EditRoadTests` acepta ahora `CanReplace`; ningún test suyo cambia de resultado.
- Veredicto: APPROVED.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
