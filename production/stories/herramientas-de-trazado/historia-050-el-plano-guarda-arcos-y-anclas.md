# Historia 050: El plano de la herramienta guarda arcos y anclas, y deshace por clic

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
> **Rama**: sesion/r549-050 (sobre 039 integrada)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20 (repaso r427: C10)

## Contexto
**Origen**: primera parte de la [047](historia-047-modo-curva-tangente-y-de-tres-puntos.md) (recuento real: 6 archivos; revisión previa `previa-r413-historias-caminos.md`, hallazgos 1 y 2). Es la base común del modo curva (051) y del imán (043): hoy `PlanStroke` y `PlanContent` solo guardan `Mm2` (`src/Presentation/Tools/PlanStroke.cs:8-19`), `ToolPlan.PlacePoint(double, double)` (`ToolPlan.cs:52`) no recibe ni arco ni ancla, `PlanHistory` deshace un `PointPlaced` (`PlanHistory.cs:16-18,35-38`) y `RoadPlanAssembler` manda rectas sin ancla (`RoadPlanAssembler.cs:30,36-38`).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 6 (deshacer: un paso por clic), regla 11 «Punto resuelto» (el clic usa el punto resuelto y su ancla); `logistica/caminos` (aprobada), regla 2 «Curva» y «Forma de los trazos» (la orden lleva los trazos ya ajustados).
**ADR**: ADR-0016 (aprobado) D2 (el punto se redondea al milímetro una sola vez), D3 (forma canónica del `Stroke`: puntos con ancla opcional y, entre cada dos, recta o arco con flecha en milímetros; la parte ajustada queda marcada) y D10 (el comando lleva identificadores y milímetros).
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H050-1: `PlanStroke` guarda, además de sus puntos, el ancla opcional de cada punto (`Anchor`, de `Simulation.Geometry`) y la primitiva de cada tramo (recta, o arco con su flecha en milímetros) con la marca «ajustado»; un trazo de solo puntos sigue igual que hoy (los tests actuales del plano siguen en verde).
- [ ] CA-H050-2: `ToolPlan.PlacePoint` acepta un ancla opcional, y `ToolPlan.PlaceArc(fin, flecha, ajustado)` añade un tramo en arco desde el último punto; los dos redondean al milímetro una sola vez y rechazan el punto demasiado cerca del anterior con `JunctionLimits.NodeSpacingReason`, como hoy. Test antes que la implementación (aserción que falla hoy: el trazo terminado no tiene primitivas ni anclas).
- [ ] CA-H050-3 (CA-H047-6): deshacer quita el arco entero en un paso y rehacer lo devuelve; `UndoLastPoint` también quita el arco entero (un paso por clic, regla 6).
- [ ] CA-H050-4: `PlanConfirmation.StrokesSeen` arma el trazo en curso con sus arcos y sus anclas: la consulta y la confirmación ven lo mismo que el plano.
- [ ] CA-H050-5 (CA-H047-5): `RoadPlanAssembler` manda cada primitiva guardada en el `Stroke` (recta o arco con su flecha), el ancla de cada punto en su `StrokePoint` y `RoadPlanMode.Curve` en los trazos con algún arco (`Straight` en los demás); la consulta y la confirmación llevan exactamente esos trazos. Con un plano armado en el test con un arco de radio 10 m y otro de 5,5 m que acaban en un tramo, la evaluación da la unión limpia de CU-03.
- [ ] CA-H050-6 (regla 11 «Clic sobre lo propio»: «un clic enganchado al extremo de un trazo lo prolonga (vuelve a Dibujando)»): `ToolPlan.Reopen(trazo, extremo)` vuelve a abrir un trazo terminado por su extremo final o inicial (invertido) como trazo en curso, con sus primitivas y anclas, en un solo paso que deshacer devuelve tal cual. Lo llama el imán (CA-H043-6). Por el extremo inicial el trazo se invierte: los puntos y las anclas en orden contrario y la flecha de cada arco con el signo cambiado (el mismo arco recorrido al revés), de modo que la huella que manda `RoadPlanAssembler` es la misma (± `tolerancia_geometrica_m`). Tests: `Reopen` por el inicio de un trazo recta–arco–recta da el trazo invertido con esas flechas y anclas, y deshacer justo después devuelve el trazo terminado original (mismo orden, mismas flechas).

## Archivos
Producción: 5, recontados contra `0f66c30e`.
- src/Presentation/Tools/PlanStroke.cs (`PlanStroke` y `PlanContent`: anclas y primitivas)
- src/Presentation/Tools/ToolPlan.cs (`PlacePoint` con ancla, `PlaceArc` y `Reopen`)
- src/Presentation/Tools/PlanHistory.cs (pasos de arco y de reabrir; deshacer por clic)
- src/Presentation/Tools/PlanConfirmation.cs (`StrokesSeen` con arcos y anclas, `:157-160`)
- src/Presentation/Tools/RoadPlanAssembler.cs (primitivas, anclas y modo `Curve`)

`PlanMarkModel` (`:89,92`) y `RoadPlanController.ChunksOf` (`:163-168`) siguen leyendo solo los puntos: compilan igual. La región de un arco con flecha grande es de la 051; el dibujo, de la 040.

## Fuera de alcance
Qué arco se pide y el gesto (051); el imán que busca el ancla (043); redondear los quiebros del modo recto (039).

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción que falla (práctica 7) y **Verde final** (los rellena /dev-story).

**Fallo inicial** (firmas que compilan: `PlanSpan`, `StrokeEnd`, `PlanStroke(points, anchors, spans)`, `PlacePoint(…, anchor)`, `PlaceArc`, `CurrentPlanStroke`, `Reopen`, con `NotImplementedException`):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanArcsAndAnchorsTests" -m:1` → `Con error: 23, Superado: 0, Total: 23`.
```
Con error ...AStrokeOfPointsAlone_HasALineBetweenEachTwoAndNoAnchors
   Assert.Equal() Failure: Collections differ
Expected: [Anchor { Kind = None, EntityId = 0 }, Anchor { Kind = None, EntityId = 0 }, Anchor { Kind = None, EntityId = 0 }]
Actual:   Anchor[] []
Con error ...ARoundedStraightStroke_KeepsTheAnchorsOfItsEnds
   Assert.Equal() Failure: Values differ
Expected: Anchor { Kind = Node, EntityId = 7 }
Actual:   Anchor { Kind = None, EntityId = 0 }
Con error ...AnArcOverHalfATurn_IsNotPlaced
   Expected: typeof(System.ArgumentOutOfRangeException)  Actual: typeof(System.NotImplementedException)
(los otros 20: System.NotImplementedException de PlaceArc, CurrentPlanStroke, Reopen y HasArcs)
```

## Dependencias
- Depende de: geometría 003, 004 y 005 (Hechas). En serie por `RoadPlanAssembler.cs` con 039 (cualquiera de las dos primero; la segunda se escribe sobre la primera ya integrada, regla 6 de «Revisión independiente antes de integrar»).
- Desbloquea: 051 y 043.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 040 y la 048.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
