# Historia 121: Unirse a un nodo con la obra sin terminar se construye en cualquier punto de la rejilla

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: S · **Modelo**: Opus (núcleo)
> **Origen**: hallazgo M2 (medio, anterior a la rama) de `production/informes/revisiones/previa-r847-herr-114.md`
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 6 y 11 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
Dos caminos con encargo sin terminar solo compartían, en su nodo, las celdas a 2 m del centro. En una esquina en ángulo recto las franjas de dos caminos de 4 m coinciden hasta a 2,8 m, así que B se rechazaba con `earthworks_rejected` según dónde cayera el nodo en su celda: 49 de 200 uniones al azar en ladera suave (el 24 %, lo mismo que calculó la revisión). En una esquina de dos caminos no hay plataforma; en un nodo de tres o más, tampoco se compartían las celdas de la plataforma.

## Criterios de aceptación
Tests en `tests/Simulation.Tests/Roads/SharedBanksTests.cs`, con los encargos reales de una partida montada, salvo donde se dice.
- [x] CA-H121-1: en pausa y en ladera de hasta un 10 % por eje, un camino que sale en ángulo recto del extremo de otro sin empezar es construible, se aplica y los dos quedan `Built`, caiga donde caiga el nodo en su celda; también desde el nodo que creó un cruce. — `Build_AtARightAngleFromTheEndOfARoadNotStarted_…` (60 casos), `Build_FromTheNodeThatSplitARoadNotStarted_IsBuilt`, `SharedNodeTests.Evaluate_ACellOfTheirNodeForOnlyOneOfTheRoads_DoesNotOverlap`
- [x] CA-H121-2: la vista previa sobre la captura y la validación sobre el estado dan la misma huella. — `Preview_OfARoadFromTheEndOfAnotherOverACapture_…`

## Notas y decisiones
- **Celdas de un nodo**: las de media anchura del camino más ancho, las de su plataforma y las que están a la vez bajo la franja nueva y la de un camino del nodo con la obra sin terminar.
- **Basta con que la celda sea del nodo para uno de los dos** (`RoadTie.GoesWith`): el camino más antiguo no conocía la plataforma ni la franja del nuevo. Por eso cambian dos casos de `SharedNodeTests` que daban al mismo nodo celdas distintas para cada camino y esperaban solape; «fuera del nodo» es ahora que no sea de ninguno.
- La constante `PlannedGroup` queda solo en `RoadWorkOrders` (m4 de la previa).

## Archivos (5 de producción)
- src/Simulation/Roads/RoadTerraformingRequest.cs
- src/Simulation/Roads/RoadPlanSurface.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/BuildRoadHandler.cs
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs

## Dependencias
- [114](historia-114-cruzar-un-camino-con-la-obra-sin-terminar.md), en la misma rama.

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (2026-12-26):
```
Build_AtARightAngleFromTheEndOfARoadNotStarted_IsBuiltWhereverTheNodeIsInItsCell
  Assert.True() Failure: rejected: 1 joined_node(2) earthworks_rejected(4)
Evaluate_ACellOfTheirNodeForOnlyOneOfTheRoads_DoesNotOverlap
  Assert.Equal() Failure  Expected: ReasonCode { Id = 0 }  Actual: ReasonCode { Id = 4 }
```
**Verde final**: rápidas de `TheGrass.sln` (`d884efd2`): 12.554 pasan (10.064 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas que ya lo estaban. Lentas de `Roads` y `Terraforming`: 27 pasan. Build sin warnings, `comprobar-premisas.ps1` sin hallazgos. Formato limpio en lo tocado. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios. Falta el soak corto de la tanda.

## Revisión de código
Autorrevisión de la sesión (2026-12-26); el repaso independiente es el de `previa-r847-herr-114.md`.
- ADR-0016 D8: el mismo `RoadTie` en el estado y en la captura. Las peticiones del plano se calculan antes de partir la red, como en la validación.
- Veredicto: APPROVED.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
