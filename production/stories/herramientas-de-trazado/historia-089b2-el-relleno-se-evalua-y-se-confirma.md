# Historia 089b2: El relleno se evalúa y se confirma, y el plano pendiente también desde otra subherramienta

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r971-089b2
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r952: ficha nueva, segunda parte de la 089b)

## Contexto
**Origen**: segunda parte de la 089b; resuelve M9 y M10 (`previa-r743-fichas-rejilla.md`).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 1, 3, 4, 5 y 8 («Plano que vuelve»). **Pruebas**: CA-18 (con rellenar).
**Requisitos**: TR-trazado-010. **ADR**: ADR-0016 (aprobado), D6 a D9.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (`5ef472044`)
- Solo Excavar tiene plano: `Excavates`, `PlanStamp` y `HasEvaluatedPlan` (`TerrainPlanController.cs:85,88,90`), y `Confirm` no hace nada con otra subherramienta (`:149-156`), aunque la 096 deja la zanja a la vista y el botón activo.
- `Assemble` arma siempre `Excavate` + `Line` (`:169-178`). El evaluador ya admite `Fill` + `Area` (`TerraformingPlanEvaluator.cs`, `ResolvedPlan.Of`, 089a), con la cota en `TerraformingStroke.Level`.
- `Strokes()` deja fuera los trazos de un punto (`:247-265`). `ChunksOf` declara solo los trozos a lo largo de las líneas (`:269-284`): de un área grande faltaría el interior.
- La cola guarda los `PlanStroke` de cada orden (`:418`), así que tras la 089b1 llevan su subherramienta y su cota. `TakeBackSettledOrders` (`:425`) los añade siempre al plano en curso, aunque sea de otra clase.
- `TerraformingPlan` tiene una sola acción: un plano no puede mezclar zanja y relleno.
- `TerrainPlanController.cs` tiene 481 líneas (umbral 300).

## Criterios de aceptación
- [ ] CA-H089b2-1: un área dibujada se arma como `TerraformingPlan(Fill, Area)` con un `TerraformingStroke(polígono, 0, cota)` por área, cada una con la suya; varias áreas son un solo encargo. El comando enviado es el de `CommandOf` de lo evaluado. Test antes (aserción que falla: `HasEvaluatedPlan` es falso con un área).
- [ ] CA-H089b2-2 (CA-18): con el evaluador real y suelo llano a 100,00 m, un relleno a 100,00 da `plan_changes_nothing`, cuenta 1 problema y confirmar no envía; a 100,01 se envía.
- [ ] CA-H089b2-3 (lo que se descartaría no se evalúa): un área en curso que no se conservaría (089b1, CA-9) no entra en el plano evaluado. Con un área buena terminada y otra en curso de dos vértices, confirmar envía la buena y no dice que el plano ha cambiado.
- [ ] CA-H089b2-4 (región): se declara la caja de cada área, más el alcance del talud, con `ChunkBoxes.Add` (`ChunkBoxes.cs:283`). Test: en un área cuyo centro está en un trozo que ningún lado toca, ese trozo está declarado.
- [ ] CA-H089b2-5 (**M9, resuelto**): el plano se evalúa, se resume y se confirma como lo que es, sea cual sea la subherramienta de terreno elegida. Con una zanja pendiente y Rellenar, el botón envía la zanja. `[PREGUNTA: aplicada la recomendada: el botón actúa sobre el plano que se ve]` Desaparecen `Excavates` y la respuesta trasladada (`OfThePlanNow`, `_carried`, `_askedPlan`). Se reescriben, porque fijan lo contrario, `WithAnotherSubTool_ThereIsNoPlan_AndConfirmSendsNothing`, `ChangedOutsideTheExcavation_HasNoAnswer` y `LeavingWithAStrokeInProgress_KeepsTheAnswer_ForTheVersionItIsNow` (`TerrainPlanControllerTests.cs:102,124,144`): al terminar el trazo se vuelve a preguntar.
- [ ] CA-H089b2-6 (**M10, resuelto**): una orden rechazada vuelve con la clase, la cota y el tamaño de cada trazo, y se puede confirmar otra vez sin cambiar nada. No cambia la subherramienta elegida por el jugador `[PREGUNTA: aplicada la recomendada]`.
- [ ] CA-H089b2-7 (vuelve con otro plano a medias): si el plano en curso es de la misma clase, se añade como hoy. Si es de otra, espera sin mezclarse: el motivo del rechazo se dice en el momento, y vuelve en cuanto el plano en curso queda vacío (confirmado, descartado o deshecho). Si esperan varios, por orden de aplicación. No se pierde ninguno. `[PREGUNTA: aplicada la recomendada: se aparta de la regla 8 («se añade a él») solo cuando las clases son distintas, porque un encargo tiene una sola acción]`
- [ ] CA-H089b2-8 (marca «en cola»): `QueuedAxes` (`TerrainToolFeed.cs`) da el contorno cerrado de un área y la línea abierta de una zanja.
- [ ] CA-H089b2-9: sin la opción de rellenar montada, Excavar no cambia: el resto de los tests del controlador y del feed pasan sin tocar sus aserciones, salvo los de CA-5 y `BackInTheExcavation_CalculatesUntilItsRegionArrives` si depende de lo mismo.

## Archivos
Producción: 3 (≤ 5).
- src/Presentation/Tools/TerrainPlanController.cs (`TerrainTool` gana `FillOptions? Fill` como `init`, para no tocar el montaje, y arma el plano a partir de unos trazos: lo reutiliza la 089b3)
- src/Presentation/Tools/TerrainConfirmation.cs (nuevo: la clase que hoy vive al final del controlador, movida en un commit `refactor(...)` aparte y antes)
- src/Presentation/Tools/TerrainToolFeed.cs (contorno en cola; comentarios que hablan de «fuera de la excavación»)

Tests: `TerrainPlanControllerTests.cs`, `TerrainPlanControllerHarness.cs`, `TerrainToolFeedTests.cs`, `TerrainToolFeedQueueTests.cs`, en `tests/Presentation.Tests/Tools/`.

## Fuera de alcance
El dibujo (089b3) y el montaje (089b). Mezclar acciones en un plano.

## Deuda
`comprobar-deuda.ps1` (r952): ninguna EXACTA ni CARPETA en `src/Presentation/Tools/`.

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak.

## Dependencias
- Depende de: 089b1; 089a (Implementada, integrada).
- En serie con: 106, 088d2 y 092 (`TerrainPlanController.cs`).
- Desbloquea: 089b3.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Tools.TerrainPlanController|FullyQualifiedName~Tools.TerrainToolFeed"`, con solo la firma `TerrainTool.Fill`: 17 con error, 55 superados.
- CA-1 `TwoAreas_AreSentAsOneFill_EachWithItsLevel`: `Assert.True() Failure / Expected: True / Actual: False` (`HasEvaluatedPlan` con un área).
- CA-5 `ChangedWithAnotherSubTool_IsAskedAgain`: `Expected: 2 / Actual: null`.
- CA-4 `TheDeclaredRegion_HoldsTheInsideOfAnArea`: `Assert.Contains() Failure: Item not found in collection`.
- CA-7 `AWaitingPlanOfAnotherClass_DoesNotHoldBackOneOfTheSame`: `Expected: [Fill, Fill] / Actual: [Fill, Fill, Excavate]`.
- CA-8 `AQueuedArea_GivesItsClosedOutline`: `Assert.Single() Failure: The collection was empty`.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (se mira en la 089b: el botón confirma la zanja pendiente también con otra subherramienta)
- [ ] /revisar-codigo aprobado.

**Decidido por el usuario el 2026-12-27:** las siete recomendadas del relleno (confirmar desde cualquier subherramienta; el plano rechazado avisa al momento y vuelve al terminar o descartar el relleno; no cambia de subherramienta; cada área conserva su altura; la siguiente empieza a la de la anterior; línea fina hasta el cursor tras el primer clic; escribir la cota, cuentagotas, rectángulo y muro, para después). Las `[PREGUNTA: aplicada la recomendada]` sobre ellas quedan resueltas.
