# Historia 015d: Ancho, hondo, toma y pendiente de cada trazo de acequia

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 31 y 32
> **Estado**: En curso
> **Capa**: Presentación (y la vista previa de la simulación)
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1221-015d
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1216: creada al partir la 015)

## Contexto
**Origen**: partición de la 015 (r1215). El plano no guarda toma ni pendiente, y la toma que elige el jugador (un hondo bajo la orilla) no se puede pedir al evaluador.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 31 y 32 («Ancho y hondo», «Toma», «Pendiente», «Boca») y «Parámetros»; base (aprobada), reglas 6 y 9.
**Pruebas** (`pruebas-extension.md`): CE-15. CE-12 a CE-14, CE-16 y CE-17 llevan valores anteriores al 2026-12-29: no se usan sus números.
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0016 (aprobado), D3; ADR-0020 (aprobado), D2.
**Ensamblados**: Presentation y Simulation (vista previa) · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `79e052857`)
- `PlanStroke` guarda ancho y hondo (`StrokeSize`), y `ToolPlan.StepTo` ya parte el trazo (`StrokeCut`) al cambiar el tamaño. No guarda toma ni pendiente.
- `DitchTrace.Pins` lleva una cota absoluta. La toma se comprueba contra el terreno de la primera cara ya cortada, y en una boca contra la celda de tierra (`runGrounds` en `DitchSurvey.Examine`).
- `DitchSurveyResult.Levels` lleva la cota de la cara (la más baja de sus dos celdas), no la de la celda de tierra: hay que sacar esta en el resultado.
- Rangos en `DitchType`; pasos en `DrawingToolParameters` (015a) y tope de pendiente (015b).

## Criterios de aceptación
- [ ] Test antes (aserción que falla, con las firmas puestas: subir el hondo un paso no cambia la toma).
- [ ] **Ancho, hondo, toma y pendiente**: cada uno sube y baja un paso y se para en el límite de su rango, sin dejar paso de deshacer en el límite; se recuerdan entre trazos (regla 31). Valores de partida y rangos de ancho, hondo y toma, los del tipo `earth` (0,5 m, 0,5 m, toma igual al hondo; toma de 0,05 a 1,5 m); pendiente, de 0 a `max_ditch_slope_m_m`, partiendo de la del tipo; pasos, los de `data/` (CE-15).
- [ ] **Toma**: mientras el jugador no la toca, sigue al hondo. Tocada, se queda donde está aunque cambie el hondo, hasta que se vuelva a igualar `[PREGUNTA: aplicada la recomendada]`.
- [ ] **La toma se mide desde la orilla**: `DitchTrace` la lleva como hondo y el evaluador la pasa a cota con el terreno de la primera cara ya cortada (en una boca, la celda de tierra). Test: orilla a 10,00, zanja a 9,00, hondo 0,5 y toma 0,3 dan la primera solera a 9,70 y las demás a 9,50; comando aceptado por el manejador.
- [ ] En un trazo que cruza un hueco y sale como dos acequias, la toma ajustada vale solo para la primera.
- [ ] **Cambiar ancho o hondo con el trazo empezado** (regla 32; `StrokeCut`): con un solo punto, cambia el trazo entero; con dos o más, lo dibujado se queda y el clic siguiente empieza otra acequia desde el último punto, con su propio hondo y la toma igual a él, pero **sin empezar más alta** que el final de la anterior: si hace falta, queda más honda de lo elegido (usuario, 2026-12-31). Test: en pendiente, tras elegir menos hondo, la solera de arranque no supera la solera final de la anterior. Un paso de deshacer.
- [ ] **Cambiar toma o pendiente** con un trazo en curso vale para todo ese trazo, sin partirlo. Los trazos terminados no cambian, tampoco al deshacer y rehacer.

## Archivos
Producción: 5 (≤ 5).
- src/Presentation/Tools/DitchOptions.cs (nuevo, como `TrenchOptions`)
- src/Presentation/Tools/PlanStroke.cs
- src/Presentation/Tools/ToolPlan.cs
- src/Simulation/Preview/DitchPlanEvaluator.cs
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs (el resultado de `DitchSurvey` dice el terreno sobre el que corre la primera cara)
Tests: `tests/Presentation.Tests/Tools/` y `tests/Simulation.Tests/Preview/DitchPlanEvaluatorTests.cs`.

## Fuera de alcance
- Cambiar las opciones de un trazo seleccionado (no hay selección de acequias), escribir los valores con el teclado y fijar la solera de un punto.
- Los botones en pantalla (016).

## Preguntas abiertas
Ninguna. Contestadas por el usuario (2026-12-31):
1. El tramo nuevo tras cambiar ancho o hondo no empieza más alto que el final del anterior, aunque quede más hondo de lo elegido. Antes de implementar: contrastar con la regla 32 de la especificación y, si la contradice, pasar por `/propagate-design-change`; volver a contar los archivos.
2. La toma ajustada a mano se queda donde está aunque cambie el hondo, hasta que se vuelva a igualar.

## Deuda
- A 2026-12-31, ninguna EXACTA abierta en los archivos de la historia.

## Qué cambia en el hash, la huella y el soak
El estado y los comandos no cambian. Toca `src/Simulation`: lentas de `Preview` y `HydraulicWorks`, y hash con río una vez (debe salir igual).

## Dependencias
- Depende de: 015b (tope de pendiente) y 015c (`SubTool.Ditch`). Ya integrada: 041. Implementada: 015a.
- Desbloquea: 015.
- En serie con: las que toquen `ToolPlan.cs`, `PlanStroke.cs` o `BuildDitchHandler.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (firmas puestas y sin comportamiento; las dos tandas compilan):
```
dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~DitchOptionsTests"   (los 20 casos fallan)
  Deepen_WithTheIntakeUntouched_TakesItAlong: Assert.Equal() Failure  Expected: (6000, 6000)  Actual: (0, 0)
  Steepen_FromTheSlopeOfTheType_AddsTheStepOfData: Expected: 1/250  Actual: 0/1
  ANewSizeWithAPart_CutsThere_AndTheNewDitchTakesItsDepthAsIntake: Assert.Single() Failure: The collection was empty
dotnet test tests/Simulation.Tests -c Release -m:1 --filter "FullyQualifiedName~DitchPlanEvaluatorTests"   (5 fallan, 77 pasan)
  Evaluate_AnIntakeInAMouth_IsMeasuredFromTheShore: Assert.Equal() Failure  Expected: 97000  Actual: 95000
  Evaluate_ARaisedIntake_SavesATraceThatIsTooDeepWithoutIt: Expected: Buildable  Actual: NotBuildable
  Evaluate_CrossingTwoHoles_...OnlyTheFirstKeepsTheIntake: Expected: [1, 0, 0]  Actual: [0, 0, 0]
```
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
