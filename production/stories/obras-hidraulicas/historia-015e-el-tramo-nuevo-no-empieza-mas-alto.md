# Historia 015e: La acequia que nace de un corte no queda más alta que la anterior donde se tocan

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, regla 32
> **Estado**: Implementada
> **Capa**: Presentación (y la vista previa de la simulación)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (r1299: implementada; antes, r1240: reescrita con el punto compartido, porque el fondo ya no sigue el sentido del trazo; r1232: excepción aprobada; creada al cerrar la revisión previa de la 015d)

## Contexto
**Origen**: criterio de la 015d que no se pudo hacer (hallazgo 4 de `previa-r1221-015d.md`). El usuario lo decidió el 2026-12-31. Ese mismo día decidió que el fondo lo decide el terreno (`production/informes/sentido-del-agua-2026-12-31.md`): «arranque» y «final» dejan de servir y se habla del **punto compartido**.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 32 («Toma»); `agua/obras-hidraulicas/especificacion.md` (aprobada), regla 3 y F1.
**Pruebas**: CE-102 de `pruebas-extension.md`.
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0020 (aprobado), D2 y su nota del 2026-12-31; ADR-0016 (aprobado), D3.
**Ensamblados**: Presentation y Simulation (vista previa) · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `296ddfb49`)
- Cambiar ancho u hondo con dos o más puntos parte el trazo (`StrokeCut`). La nueva toma su hondo (`PlanHistory.Do`, `StrokeBed.AtItsDepth`): con menos hondo queda más alta que la anterior en el punto del corte.
- El trazo terminado no guarda que el siguiente nació de un corte suyo.
- El fondo de la anterior en ese punto depende del terreno: solo lo sabe la vista previa (`DitchTracePreview.Levels`).
- El punto compartido puede ser el lado alto o el lado bajo de la nueva. La orden solo fija el lado alto; la 015i trae el cálculo que baja el otro extremo desde él.

## Criterios de aceptación
- [x] Test antes, con la aserción que falla: terreno plano a 10,00 y pendiente 0; primera acequia de hondo 0,5 (fondo a 9,50); corte con hondo 0,3: la nueva queda a 9,50 en el punto compartido, y no a 9,70. El manejador acepta el comando. — DitchPlanControllerCutTests.AShallowerDepthAfterACut_… (ya pasaba por la junta de la 015i)
- [x] Lo mismo con el punto compartido en el lado alto de la nueva (se sigue cuesta abajo) y en el lado bajo (cuesta arriba), con pendiente 0 y con 0,002. — Evaluate_AfterACut_WithTheSharedPointAtEitherSide_…
- [x] Si con el hondo elegido ya queda igual o más baja en ese punto, no cambia nada: es un límite, no una igualdad como en la 015i. — Evaluate_AfterACut_TheLimitIsNotAnEquality; ADeeperDepthAfterACut_KeepsItsOwnDepth
- [x] Dos cortes seguidos: cada acequia se compara con la inmediatamente anterior, ya calculada. — Evaluate_AfterTwoCuts_…
- [x] Un trazo que no nace de un corte (terminado y empezado aparte, aunque toque la punta de otro del plano) no tiene límite. — Evaluate_ATraceThatIsNotBornFromACut_HasNoLimit; AStrokeStartedApartAtTheTipOfAnother_HasNoLimit
- [x] Si el corte que hace falta pasa del tope, el plano se rechaza con `ditch_too_deep`; no queda más alta en silencio. — Evaluate_AfterACut_PastTheDeepestCut_IsRefusedAsTooDeep
- [x] Si el jugador toca la toma de la acequia nueva, manda la toma. — Evaluate_AfterACut_WithTheIntakeChosen_TheIntakeRules
- [x] Si el punto compartido cae en una boca de la anterior, el límite cuenta igual, con la solera de esa cara. — Evaluate_ACutInAMouth_StillLimits
- [x] «A nivel» en la nueva: vale el más bajo de los dos fondos, el suyo a nivel y el del límite. — Evaluate_AfterACut_AtOneHeight_TakesTheLowerOfTheTwoBeds; AtOneHeight_TakesTheOldBed
- [x] Reabrir la anterior o la nueva por cualquier punta y dejarlas igual no cambia el resultado. — ReopeningTheOneThatWasCut_…, ReopeningTheOneBornFromTheCut_…, Evaluate_WithTheOneThatWasCutLaterInThePlan_…
- [x] Deshacer el corte sigue siendo un solo paso, y rehacerlo devuelve el límite. — UndoingTheCutAndRedoingIt_BringsTheLimitBack

## Archivos
Producción: 6 (previstos 5; `DitchDirection.cs`, ya reclamado, es donde se fija el fondo).
- src/Presentation/Tools/PlanStroke.cs (identidad del trazo y de qué corte nace)
- src/Presentation/Tools/PlanHistory.cs (el corte lo marca)
- src/Presentation/Tools/DitchPlanController.cs (`PlanOf` lo pasa a `DitchTrace.CutFrom`)
- src/Simulation/Preview/DitchPlanEvaluator.cs (la cortada se calcula antes; de ella sale el límite)
- src/Simulation/Preview/DitchJoint.cs («no más alta que»)
- src/Simulation/Preview/DitchDirection.cs (baja el fondo hasta el límite)

Tests: `tests/Simulation.Tests/Preview/DitchPlanEvaluatorTests.Limit.cs` y `tests/Presentation.Tests/Tools/DitchPlanControllerCutTests.cs`.

## Fuera de alcance
- Unir las dos acequias en una sola.
- Continuar una acequia ya construida (015i).

## Preguntas abiertas
Ninguna. Cerradas el 2026-12-31 (decisión del usuario, las recomendadas):
- Si el jugador toca luego la toma de la acequia nueva, puede subirla: la excepción solo cubre la toma sin tocar.
- Si el punto compartido cae en una boca, el límite cuenta, con la solera de esa cara.

## Qué cambia en el hash, la huella y el soak
El estado y los comandos no cambian. Toca `src/Simulation`: hash con río una vez (debe salir igual).

## Dependencias
- Depende de: 015g, 015h y 015i. Ya integradas: 015d y 015.
- Desbloquea: 016.
- En serie con: las que toquen `PlanHistory.cs`, `PlanStroke.cs` o `DitchPlanEvaluator.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (2027-01-01, con solo las firmas `DitchTrace.CutFrom` y `DitchCutPoint`):

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchPlanEvaluatorTests" -m:1`
```
Evaluate_AfterACut_TheLimitIsNotAnEquality(depth: 8000)          Expected: 92000  Actual: 95000
Evaluate_AfterACut_AtOneHeight_TakesTheLowerOfTheTwoBeds(3000)   Expected: 95000  Actual: 97000
Evaluate_AfterACut_PastTheDeepestCut_IsRefusedAsTooDeep          Assert.Single() Failure: The collection was empty
Evaluate_WithTheOneThatWasCutLaterInThePlan_GivesTheSame         Expected: 95000  Actual: 97000
Evaluate_AfterTwoCuts_...                                        Expected: 92000  Actual: 97000
```
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchPlanControllerCutTests" -m:1`: 7 fallan, 2 pasan.
```
AtOneHeight_TakesTheOldBed            Expected: [5000, 5000]  Actual: [5000, 3000]
ADeeperDepthAfterACut_KeepsItsOwnDepth  Expected: 6000        Actual: 5000
```
El primer criterio (0,5 y corte a 0,3 sin «a nivel») ya pasaba antes de esta historia por la junta de la 015i: lo que faltaba es que sea un límite y no una igualdad, que valga a nivel y en una boca.
**Verde final** (2027-01-01):
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 4107/4107; Simulation 12395 pasan, 0 fallan, 1 omitido.
- `dotnet build TheGrass.sln`: 0 advertencias. `dotnet format --verify-no-changes`: sin cambios. Sin pruebas lentas en `Preview`.
- SimCli `--seed 1 --days 1` con río (Release, 8 hilos): día 1 12:00 `535b9d6f9013378b`, el esperado.

**Decisiones propias**:
- El límite sale del extremo de la cortada más cercano al punto del corte, y lo recibe el tramo de la nueva que llega más cerca de él (bocas y huecos).
- «A nivel» ignora la toma, así que el límite vale aunque la toma se hubiera tocado antes.

**Observado, no es de esta historia**: un corte con el punto justo en una raya entre casillas (x = 50,00 m con casillas de 2 m) deja sin excavar la cara entre las dos acequias (24 | 25). Con el punto en mitad de casilla se tocan.

## Revisión de código
Pendiente de revisión independiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
