# Historia 015i: Continuar una acequia construida sin escalón

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, regla 32
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación (vista previa de la simulación)
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1281-015i
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (r1281: implementada y arreglados los hallazgos de la revisión previa, también el 4)

## Contexto
**Origen**: pregunta 2 de `production/informes/sentido-del-agua-2026-12-31.md`, respuesta A del usuario (2026-12-31). Va aparte de la 015g y la 015h porque trae su propio cálculo y sus casos.
**Especificación**: `agua/obras-hidraulicas/especificacion.md` (aprobada), regla 3 («Continuar una acequia construida»), F1 y caso 21; `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 32 («Toma»).
**Pruebas**: CE-104.
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0020 (aprobado), D1 y D2 y su nota del 2026-12-31.
**Ensamblados**: Simulation (vista previa) · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `296ddfb49`)
- La captura ya trae las acequias construidas: `CaptureTerrainReader.TryGetChannel` da el fondo de cada cara. No dice cuáles son boca.
- La punta de una acequia construida es la celda con una sola cara con canal; con dos o más, es media acequia o una unión.
- La orden solo fija el fondo de la primera cara (el lado alto). Para bajar el otro extremo hay que bajar el lado alto: el fondo nunca sube desde él.

## Criterios de aceptación
- [x] Test antes (aserción que falla: con hondo 0,3 la unión queda a 9,70): terreno llano a 10,00 y una acequia construida con el fondo a 9,50; continuarla por cualquiera de sus puntas con hondo 0,3 o 0,8 deja el fondo de la nueva a 9,50 en la unión (CE-104). El manejador acepta el comando. — `Evaluate_ContinuingABuiltDitchByEitherTip_TakesItsBedAtTheJoint`
- [x] **La unión en el lado alto de la nueva:** su primera cara queda a la cota de la vieja; las demás siguen F1. — `Evaluate_JoinedAtItsHighSide_TheRestOfTheBedFollowsTheGround`
- [x] **La unión en el lado bajo de la nueva:** si llegaría más alta que la vieja, baja desde el lado alto lo justo para llegar a su cota, contando la pendiente. Test con pendiente 0 (queda plana a la cota de la vieja) y con 0,002. — `Evaluate_JoinedAtItsLowSide_ComesDownFromTheHighSideJustEnough`
- [x] Una rama a media acequia (celda con dos o más caras con canal) sigue con su propio hondo. — `Evaluate_ABranchHalfwayAlongADitch_KeepsItsOwnDepth`
- [x] Una punta que cae en un hueco es una boca, no una unión: no iguala nada. — `Evaluate_ATipInAHole_IsAMouthAndNotAJoint`
- [x] Si el jugador ha tocado la toma, manda la toma. — `Evaluate_WithTheIntakeChosen_TheIntakeRulesOverTheJoint`
- [x] Una acequia que continúa a otra no sale «a nivel» por sí sola. — `Evaluate_ContinuingADitch_DoesNotComeOutLevelByItself`
- [x] Si para igualar hay que cortar más de 1,5 m, el plano se rechaza con `ditch_too_deep`, no con el motivo de la toma. — `Evaluate_MatchingWithACutPastTheMost_SaysTooDeep`
- [x] (Hallazgo 1 de la revisión previa) En una unión, los botones «toma» parten de la toma real y la enseñan, en el panel y junto al cursor; «sin tocar» es volver a esa toma, y el hondo se puede elegir como cualquier otro valor. — `DitchPlanControllerJointTests`, `DitchSightTests.WhenTheAnswerTellsTheIntakeOfAJoint…`, `Evaluate_*_TellsTheIntake…`
- [x] (Hallazgo 4) Con las dos puntas igual de altas, elegir la toma no cambia de lado la acequia: va a la misma cara que la toma de la unión, por las dos puntas y con pendiente 0 o mayor. — `Evaluate_WithBothEndsAsHigh_TheChosenIntakeGoesWhereTheOneOfTheJointWas`

## Archivos
Producción: 4 (≤ 5), más 4 del arreglo del hallazgo 1 (8 en total, con permiso de la principal). Los tres previstos y `DitchDirection.cs`, que es donde se examina cada acequia y se fija su primera cara (como en la 015h).
- src/Simulation/Preview/DitchJoint.cs (nuevo: qué punta toca la de otra acequia, a qué cota, y de dónde tiene que partir el fondo)
- src/Simulation/Preview/DitchPlanEvaluator.cs
- src/Simulation/Preview/DitchDirection.cs (fija el fondo de la unión; entre las dos direcciones, a igual terreno, gana la que no deja escalón)
- src/Simulation/HydraulicWorks/DitchBed.cs (la caída de la pendiente por cara, hoy privada, para no repetir F1)
- Arreglo del hallazgo 1:
  - src/Presentation/Tools/DitchOptions.cs (los botones parten de la toma de la unión)
  - src/Presentation/Tools/DitchPlanController.cs (la saca de la vista previa)
  - src/Presentation/Tools/DitchSight.cs (la enseña, y la reescribe cuando llega la respuesta)
  - src/Presentation/Tools/PlanStroke.cs (solo comentarios)
  - y otra vez `DitchDirection.cs` y `DitchPlanEvaluator.cs`: la vista previa dice la toma de la unión aunque el jugador haya elegido otra

Tests: `tests/Simulation.Tests/Preview/DitchPlanEvaluatorTests*.cs`; `tests/Presentation.Tests/Tools/DitchPlanControllerJointTests.cs`, `DitchPlanControllerHarness.cs` y `DitchSightTests.cs`.

## Fuera de alcance
- La acequia que nace de un corte (015e), que usará el mismo cálculo.
- Cambiar el fondo de la acequia vieja.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` **La nueva, más honda que la vieja, y la unión en su lado bajo:** no se puede igualar, porque el fondo tendría que subir hacia la unión. Queda más baja que la vieja, con escalón.
- `[PREGUNTA: aplicada la recomendada]` **Une dos acequias construidas a distinta cota:** iguala la del lado alto. Cavar más no ayudaría: el agua no volvería por encima del fondo más alto de las dos.
- `[PREGUNTA: aplicada la recomendada]` **El jugador pulsa «a nivel» en una que continúa a otra:** manda el botón, y la unión solo iguala si las cotas coinciden.
- `[PREGUNTA: aplicada la recomendada]` **La vieja queda a menos de 5 cm del terreno de la nueva, o por encima:** no se puede igualar y la nueva va a su hondo.
- `[PREGUNTA: aplicada la recomendada]` **Continuar una acequia del mismo plano, sin construir:** la decisión solo habla de la construida, y la 015e dice que un trazo aparte no tiene límite. Se ha aplicado que valga igual para las anteriores del plano, o el resultado cambiaría según se confirmase antes o después (`Evaluate_ContinuingADitchOfTheSamePlan_TakesItsBedToo`).

## Deuda
- `comprobar-deuda.ps1 -Rama sesion/r1281-015i`: sin deuda abierta en lo tocado.

## Qué cambia en el hash, la huella y el soak
El estado, el guardado y el formato del comando no cambian. Toca `src/Simulation`: hash con río una vez (debe salir igual).

## Dependencias
- Depende de: 015g y 015h.
- Desbloquea: 015e y 016.
- En serie con: las que toquen `DitchPlanEvaluator.cs` o `DitchBed.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchPlanEvaluatorTests" -m:1`: 14 fallan, 133 pasan. Aserciones: `Evaluate_ContinuingADitchOfTheSamePlan_TakesItsBedToo` y `BetweenTwoDitches…` esperan 95000 y sale 97000 (9,70 en la unión); `JoinedAtItsLowSide(2000, 40)` espera 95280… y sale 100000…; `MatchingWithACutPastTheMost` (3 casos): «The collection was empty» en vez de `ditch_too_deep`.
**Verde final** (`bf84f7fb8`): build sin avisos y `dotnet format --verify-no-changes` limpio en lo tocado.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: 4.015 de presentación y 12.359 de simulación pasan, 0 fallan, 1 omitido.
- Lentas en Release: en `Preview` y `HydraulicWorks` no hay ninguna.
- SimCli con río, `--seed 1 --days 1` (Release): 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, los mismos de antes; sin rechazos ni violaciones de conservación.
- Un test corregido tras el rojo (`abc17283f`): `Evaluate_JoinedAtItsHighSide…` esperaba una sola cota en el resto, y el terreno baja a mitad del trazo.

**Arreglo del hallazgo 1** (tests `1d9892713`, código `56fe44c7a`):
- Fallo inicial: 6 de `DitchPlanControllerJointTests` (toma esperada 5000 y sale 3000; tras «más honda», 5500 y sale 3500), `WhenTheAnswerTells…` (la versión de las opciones no cambia) y 7 del evaluador (`JointIntakeUnits` esperado 5000 y sale nulo).
- Verde: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`, 4.067 de presentación y 12.374 de simulación pasan, 0 fallan, 1 omitido.
- SimCli con río, `--seed 1 --days 1` (Release): 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin cambios; sin rechazos ni violaciones de conservación.
- Sin probar en el juego.

**Arreglo del hallazgo 4** (test `5ee6269c5`, código `04c981a43`, solo `DitchDirection.cs`):
- Fallo inicial: 3 de los 6 casos de `Evaluate_WithBothEndsAsHigh_TheChosenIntakeGoesWhereTheOneOfTheJointWas` (la toma elegida esperada en la cara 326 y sale en la 320; en la 342 y sale en la 336).
- Verde: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`, 4.067 de presentación y 12.380 de simulación pasan, 0 fallan, 1 omitido.
- SimCli con río, `--seed 1 --days 1` (Release): 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin cambios; sin rechazos ni violaciones de conservación.
- Sin probar en el juego.

**Decisiones propias** (sesión sin ventana), además de las de «Preguntas abiertas»:
1. [PREGUNTA: aplicada la recomendada] A igual terreno en las dos puntas, se elige la dirección que no deja escalón antes que la que menos excava. Con la toma elegida se conserva esa misma dirección (hallazgo 4).
2. [PREGUNTA: aplicada la recomendada] Si la del lado alto no se puede igualar (a menos de 5 cm del terreno o por encima) y hay otra en el lado bajo, se iguala la del lado bajo.
3. [PREGUNTA: aplicada la recomendada] Con un solo punto puesto no hay acequia que evaluar: la fila «toma» enseña el hondo hasta que hay un tramo.
4. [PREGUNTA: aplicada la recomendada] Los pasos van desde la toma real, aunque no sea múltiplo del paso (de 0,53 a 0,58 o 0,48 m).
5. [PREGUNTA: aplicada la recomendada] Mientras se calcula, el panel conserva la última toma de la unión. Si la unión pide más que el máximo, la enseña, no deja bajar más el fondo, y «menos honda» vuelve al máximo.

## Revisión de código
Revisión independiente en `production/informes/revisiones/previa-r1281-015i.md` (r1286): 3 hallazgos, arreglados en la rama (1: `56fe44c7a`; 2: `0419f3d01`; 3: `16e9f217e`). El repaso (r1293) los da por cerrados y abre el 4, arreglado en `04c981a43`. Repaso r1296: aprobada, 0 hallazgos.

Para el revisor:
- `DitchDirection.RunOf`, `Told` y `ToldAsTooDeep`: lo que fija la vista previa se cuenta como `ditch_too_deep`; la toma del jugador conserva su motivo.
- `DitchJoints.Of` cuenta las caras con canal de la celda de cada punta: las de la captura y las de los trazos anteriores del plano.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
