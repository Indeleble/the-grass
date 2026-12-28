# Historia 051b: Los quiebros rectos de un trazo con arcos se redondean

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Implementada · **Rama**: `sesion/r1043-051b` · **Última actualización**: 2026-12-28
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: CA-H051-7 de la [051](historia-051-modo-curva-opciones-y-gesto.md), partida el 2026-12-25 (con ella eran 6 archivos).
> **Especificación**: caminos (aprobada), regla 2; `pruebas.md:293` (I6) · **ADR**: ADR-0016 D3 (aprobado)

## Criterios de aceptación
- [x] En un trazo con arcos, cada serie de tramos rectos seguidos se redondea como un trazo recto; los arcos no se mueven. — `AKinkBeforeAnArc_...`, `TheRunsOnBothSidesOfAnArc_...`, `AKinkNextToAnArc_...` (frontera 3 001 / 3 000 mm).
- [x] La parte abierta queda marcada como ajustada y las anclas siguen en sus puntos. — `AKinkBeforeAnArc_...`, `AnEngagedKinkInAStrokeWithArcs_...`, `AKinkOnAPointOfAnotherStroke_...`.
- [x] Un trazo sin arcos sale igual que hoy. — `RoadPlanAssemblerAnchorTests`, `PlanCurveNodesTests`, `PlanArcsAndAnchorsTests` sin cambios y en verde.

## [PREGUNTA: aplicada la recomendada]
El quiebro entre una recta y un arco no tangente no se redondea (pediría geometría nueva). Cuando el evaluador debe rechazar ese quiebro es de la [068c](historia-068c-un-quiebro-junto-a-un-arco-no-es-construible-sin-mas.md), en Borrador; esta historia no la necesita ni la implementa. En tangente no existe; solo al pasar de recta a tres puntos.

## Decisiones propias
- El enganche (ancla o punto de otro trazo) parte el trazo con arcos solo entre dos rectas, como en un trazo recto; junto a un arco no hay quiebro que redondear y no parte (como hoy).
- Todas las secciones de un trazo con arcos, también las de sus rectas, van en modo curva (como hoy).

## Archivos (1)
`src/Presentation/Tools/RoadPlanAssembler.cs`.

## Dependencias
051. En serie por `RoadPlanAssembler.cs` con 041 y 110.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (2026-12-28): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadPlanAssemblerArcKinkTests" -m:1` → 5 fallan, 1 pasa (la frontera sin sitio, que hoy ya deja el quiebro como está):
- `AKinkBeforeAnArc_IsRounded_AndTheArcStaysWhereItWas`: `Assert.Equal() Failure` · Expected `[False, True, False, True]` · Actual `[False, True]`.
- `TheRunsOnBothSidesOfAnArc_...`, `AnEngagedKinkInAStrokeWithArcs_...`, `AKinkOnAPointOfAnotherStroke_...` y `AKinkNextToAnArc_...(3001)` (Expected 3 · Actual 2): faltan las secciones del redondeo o del corte.
**Verde final** (2026-12-28, commit `68175f015`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 3364 pasan; Simulation 11052 pasan, 1 omitida; 0 fallan. `dotnet test tests/Presentation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Tools"` → 5 pasan. `dotnet format --verify-no-changes` sin cambios. Sin soak ni hash: el cambio es solo de Presentación.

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
