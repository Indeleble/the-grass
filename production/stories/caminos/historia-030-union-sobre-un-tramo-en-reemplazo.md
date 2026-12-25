# Historia 030: Una unión sobre un tramo en reemplazo se rechaza

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Hecha (2026-12-25) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo M1 (medio) de `2026-12-19-caminos-revision-independiente.md` (r357): `RoadPlanEvaluator.cs:240-246` (`CutsOfUnfinishedRoads` solo rechaza ConfirmedNotStarted, UnderConstruction y Blocked); `RoadNetwork.cs:230-252` (`Split` copia a las partes el estado y el sustituto); `RoadNetwork.cs:197-209` (`EndReplacementsBy` pasa a Replaced todo lo que espera a ese sustituto).
> **Especificación**: `caminos` (aprobada), D78 (la T solo sobre lo terminado y estable) · **ADR**: ADR-0001

## Criterios de aceptación
- [x] CA-H030-1: trazar un camino C que cruza o une por la mitad un tramo En reemplazo (A–B movido a B', con A–B' como sustituto) da una razón No construible con código (`unfinished_road` o uno propio en `RoadPlanReasons.cs`); no se llega a partir el tramo.
- [x] CA-H030-2: el test del escenario del informe (mover B, trazar C sobre A–B, construir) deja de producir una T huérfana: antes del arreglo el camino C queda sin unión al terminar la obra; ahora el plan se rechaza.
- [x] CA-H030-3: cruzar o unir un tramo terminado y estable sigue siendo construible (sin cambio).
`[PREGUNTA: aplicada la recomendada: rechazar la unión (como D78) en lugar de pasarla al sustituto, que obligaría a rehacer el plano de W]`

## Archivos
Producción: 1-2 (`RoadPlanEvaluator.cs` y, si el código es propio, `RoadPlanReasons.cs`); texto del motivo en `data/locale` si es nuevo; test en `BuildRoadTests.cs`. Recontar contra `main`.
Real: 5 archivos de producción tras la revisión previa: `RoadPlanEvaluator.cs` (`CutsOfUnfinishedRoads`, `JoinsOfReplacedRoads`, reaprovechamiento), `RoadPlanReasons.cs` (`road_being_replaced`), `data/locale/en/tools.po`, `data/locale/es/tools.po` y `src/Presentation/Tools/PlanMarkModel.cs` (mapa código → texto; reclamado aparte). Glosario: propuesta en el informe.

## Evidencias
- **Fallo inicial** (commit `test(caminos): 030…`): `Build_CuttingASectionBeingReplaced_IsNotBuildableAndDoesNotSplitIt` (endZ 100000 y 120000) falla con `Assert.Equal() Failure: Expected: NotBuildable, Actual: Buildable`; `Build_AcrossASectionBeingReplaced_LeavesNoRoadWithoutItsJunctionOnceTheWorksEnd` falla con `Assert.False() Failure: Expected: False, Actual: True` (el plan se aceptaba). Los casos de CA-H030-3 pasaban ya, como debe ser (sin cambio).
- **Fallo inicial de la revisión previa** (commit `test(caminos): 030 unirse al nodo…`): `Build_JoiningTheNodeOfASectionBeingReplaced_IsNotBuildable` (cuatro formas: acabar en B, T a menos del espaciado, pasar junto a B, reaprovechar A–B) y el caso de tramo en reemplazo con el código nuevo fallan con `Expected: NotBuildable, Actual: Adjusted`. Las guardas `Build_JoiningTheNodesOfAReplacement_StaysBuildable` (nodo A compartido y B') pasaban ya.
- **Verde final**: batería completa sin filtro en `main` con la rama integrada (merge `587d61db`): `f39cc591`, 2026-12-25, PASS (Presentation 2421/2421, Simulation 10275/10276, 0 con error; `production/informes/baterias/2026-12-25-bateria.md`). Soak: no medido (ver abajo); no forma parte de este verde.
- **Verde en la rama (tras la revisión previa)**: `BuildRoadTests` 33/33; solución `Category!=Slow` Simulation 8713 y Presentation 1872; lentas `Roads` 3/3 y `Content` 381/381; `dotnet format` limpio; premisas sin hallazgos.
- **Verde final (primera pasada)**: `Roads` 637/637; solución con `Category!=Slow`: Simulation 8699 y Presentation 1870 en verde; lentas `Roads` 3/3; `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos. Soak no medido (el hash no se mide en esta sesión por encargo).

## Revisión de código
- Cambio de una condición en `RoadPlanEvaluator.cs`: sin números de diseño, sin Godot, determinista. Sin duplicación: reutiliza la razón existente.
- CA-H030-2 se comprueba a nivel de red: el plan se rechaza, el tramo nuevo no parte el viejo y al terminar el reemplazo solo quedan los dos tramos (sin T huérfana).
- Revisión previa (M1, m1) cerrada en la rama: se rechaza toda unión cuyo nodo o tramo destino tenga como único tramo vivo uno En reemplazo (nodo B, T cerca de B, paso junto a B, reaprovechamiento), con `road_being_replaced` y texto propio en `en`/`es`; se mantienen A, B' y los tramos terminados. Comentario de `UnfinishedRoad` corregido. Propuesta de glosario en el informe de sesión.
- Pendiente: repaso del revisor y veredicto.

## Dependencias
Depende de: 004, 010b-3, 011 (hechas). Registro: `hallazgos-abiertos.md` (r357).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria-b.md (commit 31efb7c3), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre (2026-12-25); Verde final acreditado por r775; bateria 2026-12-25-bateria-b
