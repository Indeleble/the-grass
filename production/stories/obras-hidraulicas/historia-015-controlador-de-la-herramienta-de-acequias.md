# Historia 015: Controlador de la herramienta de acequias (puntos, tamaño, toma, pendiente, confirmar)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 27, 28, 31 y 32
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1228-015
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1228: cerrados los hallazgos 1 y 3 de `previa-r1228-015.md`; el 2, en la 015f); 2026-12-31 (r1228: implementada); 2026-12-31 (r1216: reducida al controlador; 015b, 015c y 015d con ficha); 2026-12-31 (r1215: criterios revisados contra el código y partida en cuatro); 2026-12-29 (r1137: ancho, hondo y toma en vez de estrecha y ancha; r685: creada)

## Contexto
**Origen**: el jugador traza la acequia «como un camino» (decisión del usuario del 2026-12-03, extensión regla 32; y del 2026-12-23 para la zanja). Esta historia es la lógica comprobable sin Godot; el nodo y el dibujo son de la 016.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 27 (plano propio, un comando atómico), 28 (acciones: colocar punto, terminar trazo, ancho, hondo, toma, pendiente), 31 (subherramienta Acequia; opciones recordadas) y 32; base (aprobada), reglas 1-9.
**Pruebas** (`pruebas-extension.md`): CE-05, CE-07, CE-09 y CE-21, y CA-39l de la base. Las de validez (CE-22 a CE-26, CE-94, CE-97 y CE-98) son del evaluador (014 y 041).
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0016 (aprobado), D3; ADR-0020 (aprobado), D2; ADR-0027 (aprobado), textos en `data/locale/`.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `79e052857`)
- Ya integradas: 014, 041, 052, y 088b, 088b2, 088b3 y 088c de herramientas-de-trazado; 015a, Implementada. `TerrainPlanController` y `TerrainConfirmation` son el modelo; `RoadToolInput` ya recibe la herramienta en que dibuja (`DrawingTarget`), también las curvas.
- **`DitchPlanEvaluator` no es un `IPlanEvaluator`**: recibe la captura, no `IWorldReaders`, y devuelve `DitchPlanPreview`. Para usar `PreviewQuery` hace falta un adaptador que conserve ese resultado: lo dibuja la 016 y de él sale el comando.

## Partición (r1215, 2026-12-31)
| Historia | Parte |
|---|---|
| [015b](historia-015b-datos-de-la-herramienta-de-acequias.md) | Tope de pendiente y perfil de entrada |
| [015c](historia-015c-selector-y-textos-de-acequias.md) | La herramienta en el selector y los textos |
| [015d](historia-015d-opciones-de-la-acequia-por-trazo.md) | Ancho, hondo, toma y pendiente por trazo (con las dos preguntas abiertas) |
| 015 | El controlador, la confirmación y el rechazo |

## Criterios de aceptación
- [x] Test antes (aserción que falla, con las firmas puestas: tras colocar dos puntos y un fotograma, no hay ninguna vista previa). · Test: `Frame_WithTwoPoints_ShowsTheEvaluationOfTheTrace`
- [x] `DitchPlanController`: con dos puntos o más, pide una evaluación por versión del plano o cambio de lo publicado, en el ejecutor de siempre; no pide nada hasta que llega la región declarada (la del trazo más el margen de la captura), y una respuesta de otra versión no se muestra. Rectas y arcos del plano llegan al evaluador iguales, en milímetros. · Test: `Frame_AsksNothing_UntilTheDeclaredRegionArrives`, `Frame_AsksOnce_PerVersionOfThePlanAndChangeOfWhatIsPublished`, `AnAnswerOfAnotherVersion_IsNotShown`, `LinesAndArcs_ReachTheEvaluatorAsDrawn_InMillimetres`
- [x] **Confirmar**: termina el trazo en curso, revalida y envía **un solo** comando por plano (regla 27). Con una parte no construible, sin vista previa o si la revalidación da otra clase o motivo, no envía nada y lo dice. Un cambio del agua no cuenta (CA-39l). Un plano que no cambia nada (todos sus trazos dentro de un hueco) no envía nada y es **un** problema del plano entero, `plan_changes_nothing`, que señala el primer trazo; con otro trazo que sí excava, se envía. · Test: `Confirm_SendsOneCommandForThePlan_InTheDirectionDrawn`, `Confirm_WithAPartThatCannotBeBuilt_SendsNothingAndPointsAtTheStrokeDrawn`, `Confirm_WithoutAPreview_SendsNothingAndSaysSo`, `Confirm_IfTheRevalidationGivesAnotherClass_SendsNothing`, `Confirm_IfTheFacesChanged_SendsNothing`, `Confirm_AfterAPublicationWithTheSameGround_Sends`, `Confirm_WithOnlyStrokesInsideAHole_SendsNothingAndSaysThatNothingChanges`, `AStrokeInsideAHole_NextToOneThatDigs_IsNoProblem`, `Confirm_IfTheWholePlanIsInAHoleByThen_SendsNothingAndSaysWhatChanged`
- [x] Un trazo recto de un punto o sin ninguna cara se descarta al terminarlo sin preguntar (CE-21), también si va a la celda de al lado y vuelve. Un punto justo en la raya entre dos celdas es de la de índice mayor (015e): si el otro punto está en esa misma celda, el trazo se descarta; si está en la de índice menor, cruza una cara y se queda. · Test: `FinishStroke_WithBothPointsInTheSameCell_DropsIt`, `FinishStroke_FromOrToTheEdgeOfItsCell_DropsIt`, `FinishStroke_JustPastTheEdge_KeepsAStrokeThatCanBeDug`, `FinishStroke_ThatGoesToTheNextCellAndBack_DropsIt`
- [x] Deshacer, rehacer y descartar actúan sobre el plano de acequias. Un trazo que cruza una zanja sale en la vista como dos acequias: deshacerlo quita las dos y confirmar manda las dos en el mismo comando. · Test: `AStrokeAcrossATrench_IsTwoDitches_OfOneStrokeToUndoAndToSend`, `Discard_EmptiesTheDitchPlan_AndConfirmingThenSendsNothing`
- [x] **Rechazo al aplicarse**: el plano entero vuelve como un paso (base, regla 8). `DitchReasons.TryRead` da el motivo y **qué acequia de la orden** falla, que no es el trazo dibujado si uno se partió: se pasa por `DitchTracePreview.Source`. Test con un primer trazo que cruza una zanja y un segundo que falla: se señala el segundo dibujado. Un motivo común o de un mod da el texto general. · Test: `ARejectedOrder_ComesBackWholeInOneStep_PointingAtTheStrokeOfTheDitchAtFault`, `ARejection_ForAReasonNotOfTheDitches_PointsAtNoStroke`
- [x] `DitchRejectionTexts`: cada constante de `DitchReasons` (hoy 19) da su clave `tools.ditch_reason.<id>`, cuyo texto pone la 015c; `plan_changes_nothing` tiene el suyo, en los dos idiomas. · Test: `ThePlanThatChangesNothing_HasItsOwnText`, `ThePlanThatChangesNothing_HasItsText`, `EveryDitchReason_HasTheKeyOfItsText`, `AReasonNobodyKnows_HasTheGeneralText`
- [x] El primer punto es el arranque (aguas arriba): el comando lleva el trazo en el sentido en que se dibujó. · Test: `Confirm_SendsOneCommandForThePlan_InTheDirectionDrawn`

## Archivos
Producción: 6 (≤ 6), y los dos `data/locale/{en,es}/tools.po` (el texto de `plan_changes_nothing`).
- src/Presentation/Tools/DitchPlanController.cs (nuevo)
- src/Presentation/Tools/DitchConfirmation.cs (nuevo)
- src/Presentation/Tools/DitchPreview.cs (nuevo: el adaptador a `PreviewQuery`)
- src/Presentation/Tools/DitchRejectionTexts.cs (nuevo)
- src/Presentation/Tools/PlanStroke.cs (`StrokeRule.NeedsAFace`, para CE-21)
- src/Presentation/Tools/DitchOptions.cs (lo activa)

Tests: `tests/Presentation.Tests/Tools/` (dos archivos nuevos; `TerrainPlanControllerHarness.cs` gana la ocupación y un registro de publicador) y `tests/Simulation.Tests/Architecture/ArchitectureTests.cs` (tipos de acequias que la vista puede nombrar).

### Cómo quedó
- `DitchPreview` adapta `DitchPlanEvaluator` a `IPlanEvaluator<DitchPlan>` y guarda el `DitchPlanPreview` junto a su `PlanEvaluation`.
- `Outcome.PartIndex` es el trazo del plano (no la acequia de la orden); `Position`, el arranque de la acequia que falla.
- CE-21 pregunta las caras a `GridResolve.ResolveChannel`, lo mismo que usa la simulación. Un trazo con arcos no se descarta por eso: el evaluador los abre antes, y si no hay caras lo dice (`ditch_without_faces`).
- `DitchPlanController.LimitsOf(DitchType)` da los límites de las opciones; lo usará la 016.

### Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` Texto del plano que no cambia nada: «El plano no excava ninguna acequia nueva» / «The plan digs no new ditch».
- `[PREGUNTA: aplicada la recomendada]` Si al revalidar han cambiado las caras de una acequia, aunque la clase y el motivo sean los mismos, no se envía.
- Cerrada (decisión del usuario, 2026-12-31): da igual por qué punta se reabra un trazo, porque el fondo lo decide el terreno. La [015g](historia-015g-el-fondo-lo-decide-el-terreno.md) sustituye el criterio «el primer punto es el arranque» y cambia su test.

## Fuera de alcance
- Imán, guías, trazo libre, invertir sentido, fijar solera, empalmar, perfil dibujado (lo de la 014).
- Compuerta, pozo y shaduf.
- Escribir los valores con el teclado (CE-14), la nota `tramo_bajo_agua` y retirar una orden en cola durante la pausa (CE-91): sin historia todavía; las decide la principal.
- Montarlo en el juego: `ValleyTools`, `ActivePanelSource`, botón del selector y botones de las opciones ([016](historia-016-trazar-una-acequia-en-el-valle.md)). El botón pide también tocar `ToolSelectorBar.tscn`, que la 016 no cuenta.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de «Archivos» (los cuatro son nuevos).

## Qué cambia en el hash, la huella y el soak
Nada (la herramienta envía un comando que ya existe).

## Dependencias
- Depende de: 015b, 015c y 015d. Ya integradas: 014, 041, 052 y herramientas-de-trazado 088b y 088c.
- Desbloquea: 016.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (`edd49c6f3`, con las firmas puestas): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchPlanControllerTests" -m:1`
- `Frame_WithTwoPoints_ShowsTheEvaluationOfTheTrace`: `Assert.NotNull() Failure: Value is null`
- `Confirm_SendsOneCommandForThePlan_InTheDirectionDrawn`: `Assert.Single() Failure: The collection was empty`
- `TheLimits_AreThoseOfTheType`: `Assert.Equal() Failure: Values differ`
- `FinishStroke_WithBothPointsInTheSameCell_DropsIt` (dos puntos): `Assert.Empty() Failure: Collection was not empty`

**Arreglos de la revisión, fallo inicial** (`78a530c27`): `Confirm_WithOnlyStrokesInsideAHole_…`: `Assert.Single() Failure: The collection was empty`; `FinishStroke_FromOrToTheEdgeOfItsCell_DropsIt` (5 de 9 casos): `Assert.Null() Failure: Value is not null`; `ThePlanThatChangesNothing_HasItsText`: `Assert.Equal() Failure`, Actual `null`.
**Arreglos de la revisión, en verde** (`5e69d27bb`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3975 pasan, 0 fallan; Simulation 12254 pasan, 0 fallan, 1 omitido. Lentas en Release: `Content` 381 y `Presentation.Tests/Tools` 5, en verde. `dotnet format --verify-no-changes` sin cambios. Soak y lentas de `Session` y `SimCli`: N/A (de `data/` solo cambian textos).

**Verde final** (primera entrega, `a4a1bb870`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3951 pasan, 0 fallan; Simulation 12254 pasan, 0 fallan, 1 omitido. Build sin warnings y `dotnet format --verify-no-changes` sin cambios. Lentas y soak: N/A (no cambian `src/Simulation` ni `data/`).
- El arnés de los tests se corrigió tras el fallo inicial (instantánea vacía de acequias, ocupación libre, forma de la zanja y `.Value` de las claves): sin eso fallaban por el montaje.
- Comprobado aparte: sin la comparación de caras, `Confirm_IfTheFacesChanged_SendsNothing` falla.
- Deuda: TD-479 (CARPETA) no se dispara: no se añade ningún lector con `Span<T>`.

## Revisión de código
Revisión independiente en `production/informes/revisiones/previa-r1228-015.md`: 3 hallazgos. Arreglados el 1 y el 3 en `5e69d27bb` y el 2 en `651c486b3` (015f); falta el repaso del revisor. Antes de la revisión, la sesión solo pasó el filtro sin modelo: `comprobar-antes-de-revisar.ps1` sin premisas; su aviso de `using` sin uso se arregló en `a4a1bb870`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
