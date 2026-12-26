# Historia 041: La marca de una parte ajustada tiene su clase, su motivo y el trazo original

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: En curso
> **Rama**: sesion/r876-marcas-041
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S-M
> **Última actualización**: 2026-12-25

## Contexto
**Origen**: análisis `analisis-caminos-2026-12-19.md`: con la 039 la herramienta abre los quiebros al radio mínimo y el ajuste no llega a la vista (el evaluador no sabe qué arcos puso la herramienta). **Partida el 2026-12-25** (con la silueta y los textos eran 7 o más archivos): el dibujo es la [041b](historia-041b-la-silueta-de-la-parte-ajustada.md) y el texto la [041c](historia-041c-texto-del-radio-minimo.md).
**Visto en el código**: `PlanMarkModel.Build` hace una marca por trazo y `PlanMarkBuilder.MarkOf` toma `evaluation.Parts[marks.Count]`; `Parts` va por tramo y `RoadPlanAssembler.RoundedSides` parte un trazo en varios tramos (punto enganchado o compartido). Con eso una marca toma la clase de otro tramo.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 3 · **ADR**: ADR-0016 D3 (aprobado)

## Criterios de aceptación
- [ ] La marca de un trazo reúne todos sus tramos: la peor clase y todos los motivos. Caso: dos trazos, el primero partido en dos tramos, con el segundo tramo no construible: se marca el primer trazo y no el segundo. Test que hoy falla.
- [ ] CA-H041-1 (`pruebas.md` CA-10): un trazo con una parte ajustada por la 039 (o por la 051) sale «Ajustada», o la clase peor, con el motivo `min_radius`, aunque la evaluación lo dé construible.
- [ ] CA-H041-2 (dato): la marca ajustada lleva la polilínea original (los clics). Ya se cumple hoy (`PlanMarkBuilder.Add` usa los puntos del trazo): es test de regresión y no cuenta como fallo inicial.

**Comprobado contra `63ec7d7e` (r796):** siguen las premisas y son 5 archivos; ninguno reclamado hoy. El trazo de cada tramo llega a la marca por `PlanCut`, que se calcula en otro hilo: mientras no haya corte de la versión actual, la marca no toma la clase de otro trazo (test).

## Archivos (5)
`src/Presentation/Tools/RoadPlanAssembler.cs` (trazo de cada tramo), `PieceCutter.cs`, `PlanGhost.cs` (`PlanCut`), `PlanMarkModel.cs`, `PlanMarkBuilder.cs`.

## Dependencias
039 y 040 (Implementadas). En serie por `PlanMarkBuilder.cs` con 029g, y por `RoadPlanAssembler.cs` con 051b y 110.
**Series por archivo (cruce r796, con las fichas sin cerrar)**: `PlanGhost.cs`: caminos 029c-2 (solo si toca `NoRoadsAround`), 037, 051c, 056, 076, 079 y 110; `PlanMarkModel.cs`: 051c, 076, 079 y 106; `PlanMarkBuilder.cs`: caminos 029g; `RoadPlanAssembler.cs`: 051b, 076, 079 y 110.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMarkStrokesTests"`): 6 fallan, 2 pasan (CA-H041-2, de regresión, y el motivo ya dado por el evaluador, una sola vez).
- `AMark_TakesTheWorstClassOfAllTheSectionsOfItsStroke…` y `AFailedCutOfThePieces…`: Expected `[NotBuildable, Buildable]`, Actual `[Buildable, NotBuildable]`.
- `AMark_GathersTheReasonsOfItsSections_EachOnce`: Expected `tools.class.not_buildable`, Actual `tools.class.adjusted`.
- `AStrokeWithAKinkOpenedToTheMinimumRadius…`: Expected `Adjusted`, Actual `Buildable`; y sin `tools.reason.min_radius`.
- `WithoutTheCutOfThisVersion…`: Expected `tools.status.calculating`, Actual `tools.class.buildable`.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Es la de la 041b.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
