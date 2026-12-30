# Historia 051b: Los quiebros rectos de un trazo con arcos se redondean

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: CA-H051-7 de la [051](historia-051-modo-curva-opciones-y-gesto.md), partida el 2026-12-25 (con ella eran 6 archivos).
> **Especificación**: caminos (aprobada), regla 2; `pruebas.md:293` (I6) · **ADR**: ADR-0016 D3 (aprobado)

## Criterios de aceptación
- [x] En un trazo con arcos, cada serie de tramos rectos seguidos se redondea como un trazo recto; los arcos no se mueven. — `AKinkBeforeAnArc_...`, `TheRunsOnBothSidesOfAnArc_...`, `AKinkNextToAnArc_...` (frontera 3 001 / 3 000 mm).
- [x] La parte abierta queda marcada como ajustada y las anclas siguen en sus puntos. — `AKinkBeforeAnArc_...`, `AnEngagedKinkInAStrokeWithArcs_...`, `AKinkOnAPointOfAnotherStroke_...`.
- [x] Un trazo sin arcos sale igual que hoy. — `RoadPlanAssemblerAnchorTests`, `PlanCurveNodesTests`, `PlanArcsAndAnchorsTests` sin cambios y en verde.

## [PREGUNTA: aplicada la recomendada]
El quiebro entre una recta y un arco no tangente no se redondea (pediría geometría nueva). Cuando el evaluador debe rechazar ese quiebro es de la [068c](historia-068c-un-quiebro-junto-a-un-arco-no-es-construible-sin-mas.md), en Borrador; esta historia no la necesita ni la implementa. Sale al pasar de recta a tres puntos y al volver a recto tras un arco (el clic recto va en cualquier dirección); con el arco tangente no existe.

## Decisiones propias
- El trazo se parte en todo punto anclado o compartido con otro trazo, tenga al lado lo que tenga, y en todo clic que toque un arco (también entre dos arcos): así ese clic es extremo, conserva su nodo y el que pone la herramienta a menos de 2 m cede (regla 11, «mandan los clics»).
- La unión de las dos mitades de una curva de tres puntos (o de una tangente de más de media vuelta) no es un clic: `PlanSpan.Join` la marca (`CurveJoin.AtEnd` en la primera mitad, `AtStart` en la segunda, y se intercambian al invertir el trazo). La ponen `ToolPlan.PlaceCurve` y el fantasma (`PlanGhost`), y el ensamblador no corta en ella salvo que esté anclada o compartida.
- Todas las secciones de un trazo con arcos, también las de sus rectas, van en modo curva (como hoy).

## Archivos (4)
`src/Presentation/Tools/RoadPlanAssembler.cs`, `PlanStroke.cs`, `ToolPlan.cs`, `PlanGhost.cs`.

## Dependencias
051. En serie por `RoadPlanAssembler.cs` con 041 y 110.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (2026-12-28): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadPlanAssemblerArcKinkTests" -m:1` → 5 fallan, 1 pasa (la frontera sin sitio, que hoy ya deja el quiebro como está):
- `AKinkBeforeAnArc_IsRounded_AndTheArcStaysWhereItWas`: `Assert.Equal() Failure` · Expected `[False, True, False, True]` · Actual `[False, True]`.
- `TheRunsOnBothSidesOfAnArc_...`, `AnEngagedKinkInAStrokeWithArcs_...`, `AKinkOnAPointOfAnotherStroke_...` y `AKinkNextToAnArc_...(3001)` (Expected 3 · Actual 2): faltan las secciones del redondeo o del corte.
**Verde final** (2026-12-28, commit `68175f015`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 3364 pasan; Simulation 11052 pasan, 1 omitida; 0 fallan. `dotnet test tests/Presentation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Tools"` → 5 pasan. `dotnet format --verify-no-changes` sin cambios. Sin soak ni hash: el cambio es solo de Presentación.

**Arreglo de la revisión previa** (2026-12-28). **Fallo inicial** (test `d816fc07f`): `TheClickBetweenALineAndAnArc_KeepsItsNode_...` → `Assert.Equal() Failure` · Expected `(20000, 4000)` · Actual `(20000, 3001)`; igual en `..._OnAPointOfAnotherStroke_...`; `..._JoinsTheNodeItIsEngagedTo` Expected `(ExistingNode, 2)` · Actual `(NewNode, 0)`. `RoadPlanAssemblerArcTangencyTests` (tramo oblicuo antes de un arco tangente, hallazgo 2) es cobertura nueva y pasa sin cambiar código.
**Verde final** (2026-12-28, commit `98dc4c546`): rápidas de `TheGrass.sln` → Presentation 3370 pasan; Simulation 11054 pasan, 1 omitida; 0 fallan. Lentas de `Tools` en Release (Presentation) → 5 pasan.

**Hallazgo 4 y deuda del repaso** (2026-12-28). **Fallo inicial** (test `baff7d5a5`), 5 casos de `RoadPlanAssemblerCurveJoinTests`: `TheJoinOfACurveWithAStraightHalf_IsNotAClick` → `Assert.Equal() Failure` · sobra el nodo `(51900, 50003)`; `TheClickBetweenTwoCurves_...` (giro 1) y `AStrokeReopenedFromItsStart_...` → `Assert.Contains() Failure` · falta el clic `(71400, 50600)`. El giro de 180° ya pasaba. Los dos casos de `InThreePoints_TheJoinOfTheArcs_...` (fantasma igual que plano) pasaban antes del arreglo; fallan si se quita la marca solo en `PlanGhost`.
**Verde final** (2026-12-28, commit `c56f3c52c`): rápidas de `TheGrass.sln` → Presentation 3379 pasan; Simulation 11054 pasan, 1 omitida; 0 fallan. Lentas de `Tools` en Release (Presentation) → 5 pasan. `dotnet format --verify-no-changes` sin cambios. `PlanCurveNodesTests.TwoArcsInCurveMode_...` montaba las dos mitades de una curva sin marca: se le añade, con las mismas expectativas.

## Revisión de código
**Autorrevisión** de la sesión r1043-051b sobre `68175f015`; la revisión independiente previa a integrar está pendiente.
- Arquitectura: solo `src/Presentation`, sin estado nuevo ni valores de diseño. Un archivo de producción.
- TDD: `fd1d0b5c3` (test) antes que `68175f015` (implementación).
- El trazo recto y el trazo con arcos siguen ahora el mismo camino (`RoundedSides` → `Side` → `PartsOf`); desaparece `AsPlaced`.
- Sin hallazgos abiertos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test. (N/A)
- [ ] Si cambia lo visible: captura y revisión por el usuario. (N/A: es la 048b)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
