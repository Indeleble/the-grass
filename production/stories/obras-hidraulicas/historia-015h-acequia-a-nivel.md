# Historia 015h: Acequia a nivel

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 28 y 32
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación (y la vista previa de la simulación)
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1271-015h
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (r1271: implementada)

## Contexto
**Origen**: pregunta 1 de `production/informes/sentido-del-agua-2026-12-31.md`, respuesta A del usuario (2026-12-31). Con el fondo decidido por el terreno, una acequia del río a un campo más alto queda seca.
**Especificación**: `agua/obras-hidraulicas/especificacion.md` (aprobada), regla 3 y F1; `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 28 y 32 («A nivel»).
**Pruebas**: CA-71 y la parte «a nivel» de CA-04 y CA-62 de obras; CE-16, CE-17 y CE-103.
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0020 (aprobado), D2 y su nota del 2026-12-31; ADR-0016 (aprobado), D3.
**Ensamblados**: Presentation y Simulation (vista previa) · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `296ddfb49`)
- La orden ya admite un fondo único: una toma en la cara 0 con la cota buscada y pendiente 0. El manejador no cambia.
- Si esa toma pasa de 1,5 m, `DitchBed.Resolve` responde `ditch_intake_out_of_range`, no `ditch_too_deep`: el jugador leería un motivo de una toma que no ha tocado.
- Qué puntas son boca solo lo sabe el evaluador (`StretchOf`), así que él decide si «a nivel» sale puesto.
- Las opciones de un trazo viajan en `StrokeBed` (toma y pendiente) y pasan al evaluador en `DitchPlanController.TraceOf`.

## Criterios de aceptación
- [x] Test antes (aserción que falla: el fondo en el río es 9,50 pero en el campo es 10,00): orilla a 10,00 y campo a 10,50, hondo 0,5, a nivel: 9,50 en todas las caras. El manejador acepta el comando (CA-71). — `Evaluate_FromTheRiverToAHigherField_ComesOutLevelAtTheDepthUnderTheShore`
- [x] El fondo es el punto más bajo del terreno por el que corre, menos el hondo. En una boca cuenta la orilla. Con una hondonada a 9,40, 8,90 entero (CA-62, sin pared). — `Evaluate_LevelOverAHollow_TakesItFromTheLowestGround`
- [x] **Sale puesto** si la acequia se abre a un hueco solo por una punta y esa punta es más baja que la otra; con las dos abiertas, ninguna, la alta o las dos igual de altas, no (CE-103). Es la vista previa quien lo dice, para que el botón enseñe lo que hay. — `Evaluate_ComesOutLevel_OnlyWithOneMouthAtTheLowerEnd`, `WithOneMouthAtTheLowerEnd_TheButtonShowsOn_AndTakesItOff`
- [x] En un trazo que cruza un hueco, cada acequia decide la suya; si el jugador pulsa el botón, vale para todo el trazo. — `Evaluate_AcrossAHole_*`, `Pressed_AcrossATrench_GoesForBothDitches`
- [x] El botón pone o quita, con un solo paso de deshacer, y vale para todo el trazo en curso sin partirlo. — `SetLevel_GoesForTheStrokeInProgress_InOneStepWithoutCuttingIt`, `OnFlatGround_TheButtonShowsOff_AndPressingItIsOneStepOfTheWholeStroke`
- [x] Si algún corte pasa del tope, el motivo es `ditch_too_deep`, no el de la toma, y señala la cara más honda. Con el terreno más alto a 101,000 se acepta; a 101,001, no (CE-17). — `Evaluate_LevelWithACut*`, `Evaluate_LevelWithARidgeUnderTheHighSide_NamesTheDeepestFace`
- [x] A nivel no se usan ni la toma ni la pendiente elegidas, pero no se pierden: al quitarlo, vuelven. — `Evaluate_Level_UsesNeitherTheIntakeNorTheSlope`, `Pressed_TheCommandHasTheBedAtOneHeight_AndTheIntakeAndSlopeComeBackAfter`

## Archivos
Producción: 7. Los cinco previstos y dos más, que hicieron falta:
- src/Simulation/Preview/DitchDirection.cs (nació en la 015g: es donde se examina cada acequia y se fija su toma; ahí se decide «a nivel»)
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs (un rechazo lleva también la cadena de caras, para señalar la más honda; lo que acepta la orden no cambia)

Los previstos:
- src/Simulation/Preview/DitchPlanEvaluator.cs (`DitchTrace` lleva la elección; `DitchTracePreview` dice si quedó a nivel)
- src/Presentation/Tools/PlanStroke.cs (`StrokeBed`)
- src/Presentation/Tools/PlanHistory.cs (la elección no pasa al trazo siguiente)
- src/Presentation/Tools/DitchOptions.cs
- src/Presentation/Tools/DitchPlanController.cs (`TraceOf`)

Tests: `tests/Simulation.Tests/Preview/DitchPlanEvaluatorTests*.cs`, `tests/Presentation.Tests/Tools/DitchOptionsLevelTests.cs`, `DitchPlanControllerLevelTests.cs` y `TerrainPlanControllerHarness.cs`.

## Fuera de alcance
- El botón en pantalla y su texto en los dos idiomas (016).
- «A nivel» con pared (decidido el 2026-12-31: el fondo sale de la punta más baja): [041 de acequias-que-riegan](../acequias-que-riegan/historia-041-boton-de-pared-en-el-panel.md).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` Lo que el jugador elige con el botón vale para ese trazo; el siguiente vuelve a salir según sus puntas. La regla 31 no lo nombra entre lo que se recuerda.
- `[PREGUNTA: aplicada la recomendada]` Solo sale puesto si la toma está sin tocar y la pendiente es 0; si el jugador ha elegido una de las dos, manda su elección. Tocar la toma o la pendiente con «a nivel» puesto lo quita.
- `[PREGUNTA: aplicada la recomendada]` Si sale puesto y el corte pasa de 1,5 m, el tramo sale rechazado y el jugador lo quita con el botón; no se quita solo.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
El estado, el guardado y el formato del comando no cambian. Toca `src/Simulation`: hash con río una vez (debe salir igual).

## Dependencias
- Depende de: 015g.
- Desbloquea: 015i y 016.
- En serie con: las que toquen `DitchPlanEvaluator.cs`, `PlanStroke.cs` o `PlanHistory.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: con solo las firmas.
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchPlanEvaluatorTests" -m:1`: 10 fallan, 118 pasan. `Evaluate_FromTheRiverToAHigherField_ComesOutLevelAtTheDepthUnderTheShore`: `Expected: True / Actual: False`; `Evaluate_AcrossAHole_EachDitchComesOutByItsOwnEnds`: `Expected: [True, False] / Actual: [False, False]`.
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~LevelTests" -m:1`: `SetLevel_GoesForTheStrokeInProgress_InOneStepWithoutCuttingIt`: `Expected: True / Actual: null`; fallan también las de `DitchPlanControllerLevelTests` del botón.
**Verde final** (`fcbc250ac`): build sin avisos y `dotnet format --verify-no-changes` limpio.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: 3.994 de presentación y 12.339 de simulación pasan, 0 fallan, 1 omitido.
- Lentas en Release: `Session`, 40 pasan; `SimCli`, 30 pasan. En `Preview` y `HydraulicWorks` no hay ninguna.
- SimCli con río, `--seed 1 --days 1` (Release): 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, los mismos de antes; sin rechazos ni violaciones de conservación.
- `comprobar-deuda.ps1 -Rama`: nada. `comprobar-antes-de-revisar.ps1`: dos `using` sobrantes en un test, quitados después (`4c7f08448`); los 17 de `LevelTests` de presentación pasan.

**Arreglos de la revisión previa** (`f710f0ab3` tests, `9d17103a6` arreglo; los 3 hallazgos de `previa-r1271-015h.md`):
- Fallo inicial: `Evaluate_AcrossAHole_WithTheIntakeChosen_NoneComesOutLevel`, `Expected: [False, False] / Actual: [False, True]`; `AChangeUndoneBeforeSteppingBack_IsRedoneToo(isSecond: True)`, `Expected: False / Actual: True`.
- Verde final: rápidas de la solución, 3.996 de presentación y 12.340 de simulación pasan, 0 fallan, 1 omitido; `dotnet format` limpio; hash con río sin cambios (12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`).
- El tercero era el comentario de `PlanBeds`, corregido.

**Decisiones propias** (sesión sin ventana), además de las tres de «Preguntas abiertas»:
1. [PREGUNTA: aplicada la recomendada] Si un hueco parte el trazo, el botón se enseña puesto solo si todas sus acequias están a nivel; al pulsarlo con una sí y otra no, pone todas.
2. [PREGUNTA: aplicada la recomendada] Mientras la vista previa no ha respondido y el jugador no ha elegido, el botón no hace nada.
3. [PREGUNTA: aplicada la recomendada] Cambiar el ancho o el hondo parte el trazo: lo ya trazado conserva su elección y la acequia que empieza vuelve a salir según sus puntas.

## Revisión de código
Pendiente de la revisión independiente (`production/informes/revisiones/previa-r1271-015h.md`).

Para el revisor:
- `DitchDirection.RunOf` y `ToldByItsDeepestFace`: a nivel, `ditch_intake_out_of_range` se cambia por `ditch_too_deep`.
- `DitchSurveyResult.Chain` ya no es nulo en todos los rechazos; sus usos solo la leen sin hallazgos, salvo `ToldByItsDeepestFace`.
- `PlanBeds` (`PlanHistory.cs`): la elección del primer punto de un trazo al deshacer, rehacer y retroceder.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
