# Historia 051b: Los quiebros rectos de un trazo con arcos se redondean

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: En curso · **Rama**: `sesion/r1043-051b` · **Última actualización**: 2026-12-28
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: CA-H051-7 de la [051](historia-051-modo-curva-opciones-y-gesto.md), partida el 2026-12-25 (con ella eran 6 archivos).
> **Especificación**: caminos (aprobada), regla 2; `pruebas.md:293` (I6) · **ADR**: ADR-0016 D3 (aprobado)

## Criterios de aceptación
- [ ] En un trazo con arcos, cada serie de tramos rectos seguidos se redondea como un trazo recto; los arcos no se mueven. Test que hoy falla.
- [ ] La parte abierta queda marcada como ajustada y las anclas siguen en sus puntos.
- [ ] Un trazo sin arcos sale igual que hoy.

## [PREGUNTA: aplicada la recomendada]
El quiebro entre una recta y un arco no tangente no se redondea (pediría geometría nueva). Hoy el evaluador **no** lo rechaza (`KinkReasonsOf` se salta los vértices con arco); lo hará la [068c](historia-068c-un-quiebro-junto-a-un-arco-no-es-construible-sin-mas.md), que va antes de la 051. En tangente no existe; solo al pasar de recta a tres puntos.

## Archivos (1)
`src/Presentation/Tools/RoadPlanAssembler.cs`.

## Dependencias
051. En serie por `RoadPlanAssembler.cs` con 041 y 110.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (2026-12-28): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadPlanAssemblerArcKinkTests" -m:1` → 5 fallan, 1 pasa (la frontera sin sitio, que hoy ya deja el quiebro como está):
- `AKinkBeforeAnArc_IsRounded_AndTheArcStaysWhereItWas`: `Assert.Equal() Failure` · Expected `[False, True, False, True]` · Actual `[False, True]`.
- `TheRunsOnBothSidesOfAnArc_...`, `AnEngagedKinkInAStrokeWithArcs_...`, `AKinkOnAPointOfAnotherStroke_...` y `AKinkNextToAnArc_...(3001)` (Expected 3 · Actual 2): faltan las secciones del redondeo o del corte.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test. (N/A)
- [ ] Si cambia lo visible: captura y revisión por el usuario. (N/A: es la 048b)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
