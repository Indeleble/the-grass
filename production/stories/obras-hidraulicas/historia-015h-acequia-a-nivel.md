# Historia 015h: Acequia a nivel

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 28 y 32
> **Estado**: En curso
> **Capa**: Presentación (y la vista previa de la simulación)
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1271-015h
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1240: creada)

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
- [ ] Test antes (aserción que falla: el fondo en el río es 9,50 pero en el campo es 10,00): orilla a 10,00 y campo a 10,50, hondo 0,5, a nivel: 9,50 en todas las caras. El manejador acepta el comando (CA-71).
- [ ] El fondo es el punto más bajo del terreno por el que corre, menos el hondo. En una boca cuenta la orilla. Con una hondonada a 9,40, 8,90 entero (CA-62, sin pared).
- [ ] **Sale puesto** si la acequia se abre a un hueco solo por una punta y esa punta es más baja que la otra; con las dos abiertas, ninguna, la alta o las dos igual de altas, no (CE-103). Es la vista previa quien lo dice, para que el botón enseñe lo que hay.
- [ ] En un trazo que cruza un hueco, cada acequia decide la suya; si el jugador pulsa el botón, vale para todo el trazo.
- [ ] El botón pone o quita, con un solo paso de deshacer, y vale para todo el trazo en curso sin partirlo.
- [ ] Si algún corte pasa del tope, el motivo es `ditch_too_deep`, no el de la toma, y señala la cara más honda. Con el terreno más alto a 101,000 se acepta; a 101,001, no (CE-17).
- [ ] A nivel no se usan ni la toma ni la pendiente elegidas, pero no se pierden: al quitarlo, vuelven.

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/Preview/DitchPlanEvaluator.cs (`DitchTrace` lleva la elección; `DitchTracePreview` dice si quedó a nivel)
- src/Presentation/Tools/PlanStroke.cs (`StrokeBed`)
- src/Presentation/Tools/PlanHistory.cs (la elección no pasa al trazo siguiente)
- src/Presentation/Tools/DitchOptions.cs
- src/Presentation/Tools/DitchPlanController.cs (`TraceOf`)

Tests: `tests/Simulation.Tests/Preview/DitchPlanEvaluatorTests*.cs`, `tests/Presentation.Tests/Tools/DitchOptions*Tests.cs` y `DitchPlanControllerTests.cs`.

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
**Verde final**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.
