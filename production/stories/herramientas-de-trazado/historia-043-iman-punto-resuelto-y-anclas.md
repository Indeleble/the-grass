# Historia 043: El imán: punto resuelto y anclas a nodos y tramos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-24)
> **Rama**: sesion/r562-043
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21 (implementada en r562-043)

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`: el usuario no tiene imán ni respuesta del enganche. Hoy `ToolOptions.Magnet` existe (`src/Presentation/Tools/ToolOptions.cs:10`) pero nadie lo lee; `RoadToolInput` pone el punto del terreno tal cual y `RoadPlanAssembler.SectionOf` crea cada `StrokePoint` sin ancla (`RoadPlanAssembler.cs:36`), así que un trazo nunca se une a un nodo por el imán (solo por las reglas de proximidad del evaluador).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 «Punto resuelto», «Imán» (umbral en píxeles y en metros, `separacion_nodos_min_m`, nodo gana a tramo, después el más cercano en pantalla, después el identificador menor; el último nodo del trazo no es candidato; «suspender imán»; opción desactivada), «Trazar desde lejos» (`metros_por_pixel_max_trazado`: no engancha) y «Clic sobre lo propio»; regla 9 (el imán se activa al abrir la herramienta).
**Prototipo**: `prototypes/alineacion-trazado/INFORME.md`, hallazgo 5 (orden nodo > cruce guía–tramo > pie en el tramo; el cruce con la guía es de la 049) y C8 (el imán lleva la perpendicular a 0,0000 m del tramo).
**ADR**: ADR-0016 (aprobado) D10: `Presentation` busca candidatos en la red publicada con el índice por trozo y `ClosestPointOnAxis`, mide en píxeles con la proyección del fotograma y entrega **un ancla** (id de nodo, o id de tramo y punto del eje en `Mm2`); el comando lleva identificadores y milímetros, nunca píxeles. D2: el punto resuelto se redondea al milímetro una sola vez.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
**Premisa comprobada al empezar (2026-12-21, contra `ad24b99e`):** no había imán; `ToolOptions.Magnet` (`ToolOptions.cs:10`) sin lector; `RoadToolInput.cs:28` ponía el suelo tal cual; tras la 050 `RoadPlanAssembler` ya pone el ancla de cada punto en su `StrokePoint` (`RoadPlanAssembler.cs:58` y `:82`), así que CA-H043-5 solo pedía que el clic la pasara; `PublishedRoadNetwork.SectionsNear(Mm2, Mm2)` (`PublishedRoadNetwork.cs:106`) y `AxisQueries.ClosestPointOnAxis(Mm2, ReadOnlySpan<AxisCandidate>, int)` (`AxisQueries.cs:32`) existen con esa firma. Dos hechos de Simulation que deciden CA-H043-5b: el evaluador rechaza con `min_radius` todo quiebro entre dos rectas dentro de una sección (`RoadPlanLimits.cs:61-86`), y la topología solo resuelve por su ancla los extremos de una sección (`RoadPlanTopology.cs:184-206`). Por eso el nodo enganchado parte el trazo en dos **secciones** (no en dos redondeos dentro de una): sin tocar `StraightStroke.cs` ni Simulation. CA-H043-6: dos paradas sin ancla en el mismo milímetro son el mismo nodo (`RoadPlanTopology.cs:30-31`, `:455`).

- [x] CA-H043-1 (`RoadMagnetTests`: `NodeWithinThePixelsAndTheMetres_…`, `NearASectionAwayFromItsNodes_…`, `FreeGround_IsRoundedToTheMillimetre`): una clase sin Godot (nombre provisional `RoadMagnet`) recibe el punto del suelo, la proyección del fotograma, la red publicada (`PublishedRoadNetwork.SectionsNear` y `AxisQueries.ClosestPointOnAxis`), los nodos y tramos del propio plano y sus parámetros (un registro propio de `Presentation` con los valores de la 042: `Presentation` no referencia `Content`; la 045 los copia), y devuelve el punto resuelto y su ancla: nodo, tramo con punto del eje, punto del propio plano, o ninguna.
- [x] CA-H043-2 (`NodeAtTheThresholdOnScreen_…`, `NodeAtTheMaximumOnTheGround_…`, `NodeCloserThanTheSpacing_…`, `FootNearANodeOfItsSection_…`, `FootOnASpanNearItsPoint_…`; frontera a cada lado): un candidato engancha si está a ≤ `snap_distance_px` en pantalla y ≤ `max_snap_distance_m` en el suelo, o a menos de `min_node_spacing_m` en el suelo (a 2,00 m exactos no engancha por esta vía); un pie sobre un tramo a menos de `min_node_spacing_m` de un nodo engancha al nodo. Tests en la frontera de cada umbral.
- [x] CA-H043-3 (`NodeAndSectionBothInReach_TheNodeWins`, `TwoNodesInReach_TheCloserOnScreenWins`, `TwoNodesAsCloseOnScreen_TheLowerIdWins`, `LastPointOfTheStrokeInProgress_IsNoCandidate`, `NodeTheStrokeInProgressEndsOn_IsNoCandidate`, `TeeTheStrokeInProgressEndsOn_IsNoCandidate` y su contraste `SameSectionBeyondTheSpacingFromTheTee_EngagesAgain`, r563 m1): entre varios candidatos gana el nodo; después, el más cercano en pantalla; después, el de identificador menor. El último nodo del trazo en curso no es candidato.
- [x] CA-H043-4 (`MagnetOff_GivesTheGroundWithoutAnchor`, `FromTooFar_NoAnchorAndComeCloser` (1,001 m/px) y `AtTheMaximumMetresPerPixel_StillEngages` (1,000 m/px exactos: «más de», `>`; r563 m2), `FromTooFarOnFreeGround_NothingToComeCloserFor`, `RoadToolInputMagnetTests.ClickThatMustComeCloser_PlacesNothing`): con «suspender imán» mantenido o la opción desactivada (`ToolOptions.Magnet`) no hay ancla; si en el punto un píxel cubre más de `max_layout_m_per_px`, no hay ancla y el resultado lo dice («acércate para unir»).
- [x] CA-H043-5b (`RoadPlanAssemblerAnchorTests`: `RightAngleEngagedToANode_TheNodeIsTheCornerOfBothSides`, `KinksOnBothSidesOfTheNode_AreRoundedEachOnItsSide`, `RightAngleEngagedToANode_BothSidesJoinTheNode` con la topología real, y el contraste `RightAngleWithoutAnchor_IsOneRoundedSection`; cada lado es una sección propia, ver la premisa) (previa r551 de la 050): un punto intermedio de un trazo recto con ancla (enganchado a un nodo o tramo) parte el redondeo del quiebro (decisión del usuario, 2026-12-21: «el nodo parte el redondeo»; cada lado del nodo se redondea por separado con su curva mínima): el camino pasa por el nodo y no lo deja a un lado sin unirse (CU-04, CU-07). Hoy la 050 hace que el redondeo de la 039 pierda esa ancla en silencio. Test: un quiebro de 90° enganchado a un nodo: el nodo queda como esquina del camino y cada lado se redondea aparte. Spec regla 11, «Quiebro enganchado» (ampliada el 2026-12-21, commit `19e461e9`). Se resuelve en `RoadPlanAssembler.cs` (Presentation): partir el trazo en el punto con ancla antes de redondear; si la partición exige tocar `Simulation` (`StraightStroke.cs`), se para y se cuenta.
- [x] CA-H043-5c (`RoadPlanAssemblerAnchorTests`: `KinkOnAPointOfAnotherStroke_ThePointIsTheCornerOfBothSides`, `KinkOnAPointOfAnotherStroke_AllThreeJoinThere` con la topología real, y el contraste `KinkOnlyOnItsOwnStroke_IsStillRounded`) (decisión del usuario, 2026-12-21, sobre el punto 2 de la autorrevisión: «sí, se amplía»): un punto intermedio de un trazo recto colocado **sin ancla** sobre un punto de **otro** trazo del plano (aún sin confirmar) también parte el redondeo: cada lado se redondea aparte, el camino pasa exactamente por ese punto y la unión no se pierde (las dos secciones y el otro trazo acaban en el mismo nodo nuevo). Basta que el punto coincida al milímetro con cualquier punto de otro trazo con camino (≥ 2 puntos); un punto repetido dentro del mismo trazo no cuenta. Se resuelve en `RoadPlanAssembler.cs` con la misma técnica de una sección por lado; sin tocar `Simulation`.

**Nota «Quiebro enganchado»:** CA-H043-5b y CA-H043-5c aplican la regla 11, «Quiebro enganchado», de la especificación (cambio admin del 2026-12-21: «un clic intermedio de un trazo recto enganchado a un nodo (o a un tramo) existente parte el redondeo»). CA-H043-5c va más allá de esa redacción, que solo nombra lo **existente**: queda como propuesta para la principal ampliarla a «o a un punto de otro trazo del plano» (decisión del usuario del 2026-12-21; la especificación está aprobada y solo la edita la principal).
- [x] CA-H043-5 (`RoadToolInputMagnetTests.ClickEngagedToANode_PlacesTheNodeWithItsAnchor`, `DrawingClickOnTheEndOfAnotherStroke_PlacesThePoint`; el ensamblador ya ponía el ancla, premisa): el clic usa el punto resuelto de ese instante: `RoadToolInput` lo pasa con su ancla a `ToolPlan.PlacePoint` (050), y el ensamblador de la 050 la pone en el `StrokePoint`, así que el plano consultado y el confirmado se unen al nodo o al tramo enganchado (CU-04: unión en un nodo existente con el imán; CU-07: el segundo trazo engancha al nodo).
- [x] CA-H043-6 (`EarlierPointOfTheStrokeInProgress_…`, `EndOfAFinishedStroke_…`, `SpanOfAFinishedStroke_…`; `PlannedClickOnTheEndOfAStroke_ReopensItFromThatEnd`, `PlannedClickOnTheStartOfAStroke_ReopensItReversed`, `PlannedClickInsideAStroke_StartsANewStrokeThere`; el evaluador une dos paradas en el mismo milímetro, premisa; **salvo** el pie sobre un tramo propio oblicuo, que el evaluador no une: Revisión de código, punto 3, para Simulation): «Clic sobre lo propio»: lo propio del plano no tiene identificador (`Anchor` solo nombra nodos y tramos existentes, `src/Simulation/Geometry/Anchor.cs:6-14`), así que el imán da el punto exacto (el extremo, el nodo intermedio o el pie en el tramo propio) sin ancla. Con el plano terminado, un clic enganchado al extremo de un trazo lo prolonga con `ToolPlan.Reopen` (050, CA-H050-6: vuelve a Dibujando), y uno enganchado a un nodo intermedio o a un tramo propio empieza un trazo nuevo en ese punto exacto. Si el evaluador no une dos paradas del plano en el mismo milímetro, se para y se cuenta (sería un archivo de `Simulation`). Un extremo de trazo que solo toca la banda de otro camino sin enganchar (imán suspendido o fuera de alcance) lo une el evaluador por la historia 069 (superficies que se tocan, spec regla 11 «Unión de extremos»), no el imán.
- [x] CA-H043-7 (`SameGroundAndNetwork_SameResult`; toda distancia en el suelo se decide en milímetros enteros, el orden es total y sin `Dictionary` iterado): el mismo punto del suelo y la misma red dan el mismo punto y la misma ancla (determinismo de la entrada; los píxeles nunca llegan al comando).

## Archivos
**Reales (contra `main` `ad24b99e`): 3 de producción**, los previstos; tests: `RoadMagnetTests.cs`, `RoadToolInputMagnetTests.cs` y `RoadPlanAssemblerAnchorTests.cs` (nuevos). `RoadToolNode.cs:67` compila sin cambios.

Producción: 3 (recontar contra `main` al empezar; ≤ 5), recontados antes contra `0f66c30e` (2; la revisión previa contaba 6-7 con lo que ahora es de la 050) y con `RoadPlanAssembler.cs` por CA-H043-5b.
- src/Presentation/Tools/RoadPlanAssembler.cs (parte el trazo en el punto con ancla, o en el que coincide con otro trazo del plano, antes de redondear; CA-H043-5b y 5c)
- src/Presentation/Tools/RoadMagnet.cs (nuevo, con su registro de parámetros)
- src/Presentation/Tools/RoadToolInput.cs (el clic usa el punto resuelto y pasa el ancla al plano; el imán entra como parámetro opcional del constructor, así que `RoadToolNode.cs:64` compila sin cambios: lo conecta la 045)

Guardar el ancla en el plano (`PlanStroke`, `ToolPlan`, `PlanHistory`, `PlanConfirmation`) y ponerla en el `StrokePoint` (`RoadPlanAssembler`) son de la 050.

## Fuera de alcance
El anuncio y su texto (044); el anillo, la tecla Alt, el cursor y la conexión en el valle (045); las guías (049); Pasarela y mover un nodo en Editar.

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción y **Verde final**.

**Fallo inicial** (firmas que compilan: `RoadMagnet.Resolve` lanza `NotImplementedException` y `RoadToolInput` con resolvedor también; el ensamblador, sin cambios):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadMagnetTests|FullyQualifiedName~RoadToolInputMagnetTests|FullyQualifiedName~RoadPlanAssemblerAnchorTests" -m:1`
```
RoadPlanAssemblerAnchorTests.RightAngleEngagedToANode_TheNodeIsTheCornerOfBothSides [FAIL]
   Assert.Equal() Failure: Values differ  Expected: 2  Actual: 1        (secciones: el redondeo se come el nodo)
RoadPlanAssemblerAnchorTests.KinksOnBothSidesOfTheNode_AreRoundedEachOnItsSide [FAIL]  Expected: 2  Actual: 1
RoadPlanAssemblerAnchorTests.RightAngleEngagedToANode_BothSidesJoinTheNode [FAIL]  (línea 84: Assert.Equal(2, topology.Length))
RoadMagnetTests.* (23) y RoadToolInputMagnetTests.* (7) [FAIL]  System.NotImplementedException
Con error! - Con error: 33, Superado: 1, Total: 34
```
El que pasa es el contraste `RightAngleWithoutAnchor_IsOneRoundedSection` (comportamiento de la 039, que se conserva).
Segundo ciclo (autorrevisión, test `6363c55f` antes que el arreglo `dbf1016d`): `NodeTheStrokeInProgressEndsOn_IsNoCandidate [FAIL]  Expected: None  Actual: Node` (el imán volvía al nodo de la red donde acababa el trazo).

**Verde final** (`dbf1016d`):
- `dotnet test tests/Presentation.Tests --filter "…RoadMagnetTests|…RoadToolInput|…RoadPlanAssemblerAnchorTests" -m:1`: 62 pasan, 0 fallan; los de `Presentation.Tests.Tools`: 368 pasan.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2108 y Simulation 8986 pasan, 0 fallan, sin warnings; lentas de `Presentation.Tests.Tools`: 4 pasan.
- `dotnet format --verify-no-changes` de los archivos tocados: limpio. `tools/comprobar-premisas.ps1`: sin hallazgos. `tools/comprobar-deuda.ps1 -Rama sesion/r562-043`: sin deuda.
- SimCli Release `--seed 1 --days 1`: día 1 12:00 `b8dd4e089ab7259d` (sin cambio: es presentación).
- Captura: N/A en esta historia (lo visible es la 045); la sesión no tiene ventana.

Tercer ciclo (previa r563 y CA-H043-5c; test `e6ff72f7` antes que el arreglo `a4c7a796`):
```
RoadMagnetTests.TeeTheStrokeInProgressEndsOn_IsNoCandidate [FAIL]  Expected: None  Actual: Section
RoadPlanAssemblerAnchorTests.KinkOnAPointOfAnotherStroke_ThePointIsTheCornerOfBothSides [FAIL]  Expected: 3  Actual: 2
RoadPlanAssemblerAnchorTests.KinkOnAPointOfAnotherStroke_AllThreeJoinThere [FAIL]  Expected: 3  Actual: 2
Con error: 3, Superado: 31, Total: 34
```
`AtTheMaximumMetresPerPixel_StillEngages` (m2), `SameSectionBeyondTheSpacingFromTheTee_EngagesAgain` y `KinkOnlyOnItsOwnStroke_IsStillRounded` pasan desde el principio: son la frontera y los contrastes del comportamiento que se conserva.

**Verde final** (`a4c7a796`): `Presentation.Tests` filtrado a `Tools.`: 375 pasan; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2114 y Simulation 8986 pasan, 0 fallan, sin warnings; `comprobar-premisas.ps1`: sin hallazgos; SimCli Release `--seed 1 --days 1`: día 1 12:00 `b8dd4e089ab7259d` (sin cambio).

**Decisiones propias** (`[PREGUNTA: aplicada la recomendada]`, para `/story-done`):
1. La medida en pantalla entra por un puerto `IMagnetScreen` (`RoadMagnet.cs`: píxeles del cursor a un punto a su cota y metros por píxel en el cursor) que conecta la 045 con `CameraProjection`; así `RoadMagnet` no tiene `float` ni Godot, y solo el píxel (que ADR-0016 D10 pide en píxeles) es un `double` de la proyección. Un pie sobre un tramo o un punto del plano se mide con la cota del terreno (`null`).
2. El clic recibe el imán como resolvedor opcional `Func<ScreenPoint, Vector3, MagnetResult>` (`RoadToolInput.cs`), no como `RoadMagnet`: el estado de «suspender imán» (Alt) y la proyección del fotograma son de la 045.
3. Desempate final: a igual pantalla, la red antes que el plano, y en el plano el orden de los trazos y de sus puntos (lo propio no tiene identificador). El nodo de un pie es el extremo más cercano de **su** tramo, como la topología del evaluador (`RoadPlanTopology.cs:209-221`), no cualquier nodo.
4. «Acércate para unir» (`MustComeCloser`) solo se marca si algún candidato engancharía; sobre terreno libre se sigue trazando (regla 11, «Trazar desde lejos»). El clic con esa marca no coloca punto.
5. El nodo de la red en que acaba el trazo en curso cuenta como su último nodo: no es candidato, ni por un pie cerca de él.
6. CA-H043-5b: el corte solo se hace en trazos rectos; un trazo con arcos (051) va tal cual, como ya iba.
7. CA-H043-5c: como en CA-H043-5b, el corte se hace en todo punto intermedio que coincide con otro trazo, haya quiebro o no (sin quiebro, el redondeo no movería el punto y partir solo añade la unión); los dos trazos se parten de forma simétrica, así que también un quiebro del otro trazo sobre un extremo de este pasa por el punto. La red de m1 (decisión 5) se amplía igual a la parada en T: un pie de **ese** tramo a menos de la separación de ella no es candidato; los demás tramos, sí.

## Revisión de código
Fecha: 2026-12-21 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión de la sesión; falta la revisión independiente previa a integrar) · Archivos: `RoadMagnet.cs`, `RoadToolInput.cs`, `RoadPlanAssembler.cs`
Filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos, batería rápida en verde. Arquitectura limpia (Presentation sin Godot ni `Content`; los parámetros del imán, en un registro propio; ningún número de diseño: solo `MillimetresPerMetre`, constante universal comentada). TDD: los tests van antes en el historial (`5bdca44c` → `b5b5557f`; `6363c55f` → `dbf1016d`).
1. El imán volvía al nodo de la red donde acababa el trazo en curso — Consecuencia: el cursor no podía engancharse a otra cosa junto al último nodo, y el clic chocaba con la separación — Propuesta: arreglado en `dbf1016d`.
2. Un punto intermedio de un trazo recto colocado **sin ancla** sobre un punto de otro trazo del plano (clic sobre lo propio mientras se dibuja) no parte el redondeo: si hay quiebro allí, el arco aparta el camino de ese punto y los dos trazos no se unen — Consecuencia: la unión propia en una esquina se pierde en silencio — **Resuelto:** el usuario decidió ampliar (2026-12-21); CA-H043-5c, test `e6ff72f7` antes que `a4c7a796`.
3. **BLOQUEO PARCIAL DE CA-H043-6 (se para y se cuenta, como pide el criterio).** Pie sobre un tramo **propio** y oblicuo del plano: el evaluador no une el trazo que empieza ahí. Comprobado con la topología real (`RoadPlanTopology.Resolve` sin red, test exploratorio descartado sin commit): tramo (1000, 1000)→(31000, 8000), pies de `AxisQueries.ClosestPointOnAxis` como (5615, 2077), (5875, 2137), (6134, 2198), (6393, 2258), (6653, 2319)…; ningún stop del tramo tiene la `Identity` del inicio del trazo nuevo. Causa: el pie redondeado al milímetro cae fuera de la cuerda y `PlanCrossings` (`RoadPlanTopology.cs:287-305`) solo une si las cuerdas se cruzan con orientación exacta; un extremo sin ancla solo se compara con la red (`:196-203`), nunca con los ejes del propio plano — Consecuencia: «un clic enganchado a un tramo propio empieza un trazo nuevo unido a él» (regla 11) da un trazo suelto; con tramos alineados a los ejes sí se une — Propuesta: historia de Simulation (`RoadPlanTopology.cs`, 1 archivo: un extremo a 0 mm del eje de otra sección del plano la parte ahí, como ya hace con la red en `:196-203`), antes de la 045, que es cuando el jugador lo verá. Lo de esta ficha (el imán da el pie exacto y el clic empieza el trazo ahí) está hecho y probado.
4. `MagnetResult` con `Stroke` por referencia: la igualdad de resultados de dos fotogramas compara el trazo por referencia, como `PlanStroke` pide — sin acción.

**Revisión independiente previa** (`r563-previa-043`, `production/informes/revisiones/previa-r562-043.md`): CON DEFECTOS, 2 menores, arreglados en la rama (test `e6ff72f7` antes que `a4c7a796`):
- m1 (tras un clic enganchado a un tramo, el imán volvía a la unión en T): un pie sobre el tramo de la parada en T a menos de `min_node_spacing_m` de ella no es candidato (`RoadMagnet.IsTheTee`); a 2,00 m exactos vuelve a enganchar.
- m2 (frontera de `max_layout_m_per_px` sin probar): la regla dice «más de» y el código usa `>`; probados los dos lados (1,000 engancha; 1,001 «acércate para unir»). Solo test: pasa sin cambio de código.
- El aviso del pie sobre un tramo propio oblicuo (punto 3) lo cubre la 069 (CA-H069-2), según el revisor: no se toca aquí.

## Dependencias
- Depende de: 042 y 050; geometría 009 y 017 (Hechas); 013a (Hecha). En serie por `RoadToolInput.cs` con 049 y 051.
- Desbloquea: 044, 045 y 049.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 045.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
