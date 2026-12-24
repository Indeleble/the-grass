# Historia 050: El plano de la herramienta guarda arcos y anclas, y deshace por clic

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-24)
> **Rama**: sesion/r549-050 (sobre 039 integrada)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21 (r549: implementada)

## Contexto
**Origen**: primera parte de la [047](historia-047-modo-curva-tangente-y-de-tres-puntos.md) (recuento real: 6 archivos; revisión previa `previa-r413-historias-caminos.md`, hallazgos 1 y 2). Es la base común del modo curva (051) y del imán (043): hoy `PlanStroke` y `PlanContent` solo guardan `Mm2` (`src/Presentation/Tools/PlanStroke.cs:8-19`), `ToolPlan.PlacePoint(double, double)` (`ToolPlan.cs:52`) no recibe ni arco ni ancla, `PlanHistory` deshace un `PointPlaced` (`PlanHistory.cs:16-18,35-38`) y `RoadPlanAssembler` manda rectas sin ancla (`RoadPlanAssembler.cs:30,36-38`).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 6 (deshacer: un paso por clic), regla 11 «Punto resuelto» (el clic usa el punto resuelto y su ancla); `logistica/caminos` (aprobada), regla 2 «Curva» y «Forma de los trazos» (la orden lleva los trazos ya ajustados).
**ADR**: ADR-0016 (aprobado) D2 (el punto se redondea al milímetro una sola vez), D3 (forma canónica del `Stroke`: puntos con ancla opcional y, entre cada dos, recta o arco con flecha en milímetros; la parte ajustada queda marcada) y D10 (el comando lleva identificadores y milímetros).
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] CA-H050-1: `PlanStroke` guarda, además de sus puntos, el ancla opcional de cada punto (`Anchor`, de `Simulation.Geometry`) y la primitiva de cada tramo (recta, o arco con su flecha en milímetros) con la marca «ajustado»; un trazo de solo puntos sigue igual que hoy (los tests actuales del plano siguen en verde). — Tests: `AStrokeOfPointsAlone_HasALineBetweenEachTwoAndNoAnchors`, `AFinishedStroke_KeepsTheAnchorsAndTheArcsAsPlaced`; tests de `ToolPlanTests` en verde.
- [x] CA-H050-2: `ToolPlan.PlacePoint` acepta un ancla opcional, y `ToolPlan.PlaceArc(fin, flecha, ajustado)` añade un tramo en arco desde el último punto; los dos redondean al milímetro una sola vez y rechazan el punto demasiado cerca del anterior con `JunctionLimits.NodeSpacingReason`, como hoy. Test antes que la implementación (aserción que falla hoy: el trazo terminado no tiene primitivas ni anclas). — Tests: `AFinishedStroke_…`, `TheEndOfAnArc_IsRoundedToTheMillimetreOnce`, `AnArcEndingTooCloseToTheLastPoint_…`, `AnArc_WithNoStrokeInProgress_CannotStart`, `AnArcOverHalfATurn_IsNotPlaced`.
- [x] CA-H050-3 (CA-H047-6): deshacer quita el arco entero en un paso y rehacer lo devuelve; `UndoLastPoint` también quita el arco entero (un paso por clic, regla 6). — Tests: `UndoingAnArc_TakesItBackWhole_AndRedoingBringsItAgain`, `SteppingBackAPoint_TakesTheWholeArc`, `UndoingTheEndOfAStroke_GivesItBackWithItsArcsAndAnchors`.
- [x] CA-H050-4: `PlanConfirmation.StrokesSeen` arma el trazo en curso con sus arcos y sus anclas: la consulta y la confirmación ven lo mismo que el plano. — Tests: `TheStrokesSeen_CarryTheArcsAndAnchorsOfTheStrokeInProgress`.
- [x] CA-H050-5 (CA-H047-5): `RoadPlanAssembler` manda cada primitiva guardada en el `Stroke` (recta o arco con su flecha), el ancla de cada punto en su `StrokePoint` y `RoadPlanMode.Curve` en los trazos con algún arco (`Straight` en los demás); la consulta y la confirmación llevan exactamente esos trazos. Con un plano armado en el test con un arco de radio 10 m y otro de 5,5 m que acaban en un tramo, la evaluación da la unión limpia de CU-03. — Tests: `AStrokeWithAnArc_IsSentAsPlacedInCurveMode_WithItsAnchors`, `ARoundedStraightStroke_KeepsTheAnchorsOfItsEnds`, `WhatIsSeenWhileDrawing_IsWhatIsConfirmed`, `ARoadEndingOnAPointOfAnArc_MakesACleanJunction` (10 m y 5,5 m, dentro y fuera: una sola plataforma de unión en `RoadPlanPieces`).
- [x] CA-H050-6 (regla 11 «Clic sobre lo propio»: «un clic enganchado al extremo de un trazo lo prolonga (vuelve a Dibujando)»): `ToolPlan.Reopen(trazo, extremo)` vuelve a abrir un trazo terminado por su extremo final o inicial (invertido) como trazo en curso, con sus primitivas y anclas, en un solo paso que deshacer devuelve tal cual. Lo llama el imán (CA-H043-6). Por el extremo inicial el trazo se invierte: los puntos y las anclas en orden contrario y la flecha de cada arco con el signo cambiado (el mismo arco recorrido al revés), de modo que la huella que manda `RoadPlanAssembler` es la misma (± `tolerancia_geometrica_m`). Tests: `Reopen` por el inicio de un trazo recta–arco–recta da el trazo invertido con esas flechas y anclas, y deshacer justo después devuelve el trazo terminado original (mismo orden, mismas flechas). — Tests: `ReopeningAStrokeByItsEnd_…`, `ReopeningAStrokeByItsStart_ReversesItsPointsAnchorsAndArcs`, `AReversedStroke_HasTheSameFootprint`, `UndoingAReopening_GivesBackTheFinishedStrokeInItsPlace`, `SteppingBackRightAfterReopening_UndoesTheReopening`, `Reopening_WhileDrawing_OrAStrokeOfAnotherPlan_IsNotAllowed`.

## Archivos
Producción: 5, recontados contra `0f66c30e` y de nuevo contra `main` (`432b2c64`, con la 039 integrada): los mismos 5. Test: `tests/Presentation.Tests/Tools/PlanArcsAndAnchorsTests.cs` (nuevo).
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


**Verde final** (commit `c34d0dff`):
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanArcsAndAnchorsTests|FullyQualifiedName~ToolPlanTests|FullyQualifiedName~PlanConfirmationTests" -m:1` → `Con error: 0, Superado: 66`.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation `Superado: 2064`, Simulation `Superado: 8942`, 0 con error. Lentas de lo tocado (`Category=Slow&FullyQualifiedName~Tools`, Presentation): 4 de 4. Build sin warnings; `dotnet format --verify-no-changes` limpio.
- `tools/comprobar-premisas.ps1 -Rama sesion/r549-050`: sin hallazgos. SimCli Release `--seed 1 --days 1`: `12:00 b8dd4e089ab7259d` (igual; es presentación).

**Decisiones propias** (`[PREGUNTA: aplicada la recomendada]`):
1. `PlaceArc(xMetres, zMetres, PlanSpan, Anchor)`: el fin en metros (se redondea aquí, como `PlacePoint`) y la flecha ya en milímetros dentro de `PlanSpan` (la calcula la 051 en enteros); un arco de más de media vuelta lanza `ArgumentOutOfRangeException` (`ArcSampling.ChordCount`), y sin trazo en curso, `InvalidOperationException` (`ToolPlan.cs`).
2. Un trazo con algún arco se manda tal cual, sin redondear sus quiebros rectos (`RoadPlanAssembler.AsPlaced`): los arcos los resolvió la herramienta y redondear movería sus extremos.
3. En un trazo recto redondeado, el ancla vuelve al punto de su misma posición (el redondeo no mueve los que conserva); la de un quiebro redondeado desaparece con él (`RoadPlanAssembler.Rounded`).
4. `Reopen` solo sin trazo en curso (si no, `InvalidOperationException`; unir el trazo en curso a otro es la 069) y solo con un trazo del plano (`ArgumentException`). `UndoLastPoint` justo tras reabrir deshace la reapertura: es el último clic.

## Dependencias
- Depende de: geometría 003, 004 y 005 (Hechas). En serie por `RoadPlanAssembler.cs` con 039 (cualquiera de las dos primero; la segunda se escribe sobre la primera ya integrada, regla 6 de «Revisión independiente antes de integrar»).
- Desbloquea: 051 y 043.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 040 y la 048.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Revisión de código
Autorrevisión de la sesión, tras el filtro sin modelo. Falta la revisión independiente previa, que reparte la principal.
- **Filtro**: `tools/comprobar-premisas.ps1 -Rama sesion/r549-050`, sin hallazgos. Batería rápida y lentas de lo tocado, en verde (Verde final).
- **Arquitectura**: solo `Presentation/Tools`, sin Godot ni valores de diseño nuevos (el espaciado sigue llegando de `data/`; `MinPointsOfASection` y `FewestPoints` ya existían). Los milímetros se redondean una sola vez, en `ToolPlan` (D2); el ensamblador no redondea nada nuevo.
- **Deshacer por clic**: un arco es un `PointPlaced` con su `PlanSpan`, así que deshacer, rehacer y `UndoLastPoint` lo tratan como un punto, sin paso propio. `StrokeReopened` guarda el índice y el trazo original, y deshacer lo vuelve a poner en su sitio por referencia.
- **Coherencia vista/confirmación**: las dos pasan por `PlanContent.CurrentStroke()` y por el mismo `Assemble` (test `WhatIsSeenWhileDrawing_IsWhatIsConfirmed`).
- **Menor, aceptado**: en `RoadPlanAssembler.Rounded` las anclas vuelven por posición (`TryAdd`). En un trazo cerrado (fin = inicio), el ancla del final se toma del inicio. Hoy no hay anclas reales (llegan con la 043) y un anillo termina en el mismo nodo.
- **Para la 043 (no es un defecto de la 050)**: un clic intermedio de un trazo recto enganchado a un nodo existente se redondea como cualquier quiebro, y su ancla se pierde (decisión propia 3). Con las decisiones del usuario del 2026-12-21 (dos nodos por curva generada, la menor curva posible), ese punto tendría que partir el redondeo o no redondearse. Lo decide la 043, o el cambio de diseño de las curvas automáticas.
- **Compatibilidad con las decisiones de curvas**: el modelo guarda un `PlanSpan` entre cada dos puntos. Una curva generada con nodo al principio y al final cabe tal cual (dos puntos y un arco entre ellos), y la herramienta de curvas reales puede guardar sus arcos sin que el modo recto los redondee (decisión propia 2). Nada de la 050 fija el redondeo de la 039.
- Veredicto de la autorrevisión: sin defectos abiertos.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
