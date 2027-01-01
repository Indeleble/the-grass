# Historia 085: Al intentar confirmar un plano en rojo, la vista va al problema

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-27)
> **Rama**: sesion/r983-085
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Origen**: previa r646 (m-3).
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 4, «Atajos de confirmar»: con partes no construibles ni Intro, ni el segundo clic, ni el botón envían nada, «y llevan la vista a la primera».
**ADR**: ADR-0016 (aprobado), D7.

**Hoy**: `PlanConfirmation.Confirm` (`:103-112`) ya da `ConfirmationResult.Problems` con la posición de la primera parte en rojo (`Position`), y `TerrainPlanController` lo mismo (`StartOf`). Nadie usa esa posición. `CameraRig.FlyTo` existe (`Camera/CameraRig.cs:82`) y en `Game` solo se llama al montar la cámara (`CameraNode.cs:51`).

## Criterios de aceptación
- [x] CA-H085-1: con un resultado `Problems` con posición, la vista vuela a ese punto, en metros del mapa. `AProblemWithAPosition_FliesThere_InMetresOfTheMap`, `WithARig_ThePivotEndsOnTheProblem`.
- [x] CA-H085-2: cada confirmación rechazada mueve la vista una sola vez: el mismo resultado leído en fotogramas siguientes no la vuelve a mover (el jugador puede seguir moviéndose); confirmar otra vez sí. `TheSameOutcomeInLaterFrames_…`, `AnOutcomeHiddenAndShownAgain_…`, `ConfirmingAgain_FliesAgain`; en el juego, moverse tras el vuelo se respeta y el botón vuela otra vez.
- [x] CA-H085-3: vale para caminos y para zanja, con botón, Intro y segundo clic (los tres acaban en el mismo resultado). `ARoadInRed_ConfirmedEitherWay_…` (los tres) y `ATrenchInRed_FliesToItsStroke` (botón e Intro: la zanja no tiene segundo clic, aplazado en la 088c).
- [x] CA-H085-4: con un resultado `Differs` con posición (al revalidar, el plano cambió), la vista va a la primera diferencia (regla 4, «Revalidación»; CA-15 y CA-17b). Con otros resultados, o sin posición, no se mueve. Marcar la diferencia queda fuera (fila pendiente de la épica). `APlanThatDiffers_FliesToTheFirstDifference`, `AnotherResult_DoesNotMoveTheView`, `WithNoPositionOrNoOutcome_…`.
- [x] CA-H085-6: mientras dura un arrastre de la cámara, la petición de llevar la vista se ignora, también después de soltar (especificación de cámara, regla 7). `FlyTo_InTheMiddleOfADrag_IsIgnoredAlsoAfterTheRelease`, `FlyTo_AfterADragIsReleased_Flies`, `FlyTo_WithAButtonDownThatHasNotMoved_Flies`.
- [ ] CA-H085-5: captura o vídeo revisado por el usuario: confirmar un plano en rojo mirando lejos de él. Capturas en `production/informes/evidencias/herramientas-de-trazado-085/`, **pendientes del usuario**.

`[PREGUNTA: aplicada la recomendada: se vuela (con transición) y no se salta; todavía no hay ajuste de «reducir movimiento» en la partida]`
## Archivos (6)
- `src/Presentation/Tools/ProblemView.cs` (nuevo: de un resultado de confirmar a un vuelo, una vez)
- `src/Game/Valley/CameraNode.cs` (expone el vuelo)
- `src/Game/Valley/ValleyTools.cs` (entrega el feed del terreno al montar)
- `src/Game/Valley/ValleyView.cs` (pasa los resultados de las dos herramientas después de sus fotogramas)
- `src/Game/Valley/CameraController.cs` (ofrece el vuelo y lo ignora durante un arrastre)
- `src/Presentation/Input/GestureRecognizer.cs` (dice si hay un arrastre)
- Tests: `tests/Presentation.Tests/Tools/ProblemViewTests.cs`, `RoadToolFeedTests.ProblemView.cs`, `Valley/CameraControllerTests.cs`

## Dependencias
081a (en `main`). En serie con las historias que tocan `ValleyView.cs` (097, 115).

## Evidencias
**Tipo**: Integración · **Exigido**: test antes que la implementación y captura revisada.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ProblemView|FullyQualifiedName~FliesToItsFirstSection" -m:1`, con `ProblemView.Frame` sin hacer nada: 10 fallan y 6 pasan (las de «la vista no se mueve»).
```
AProblemWithAPosition_FliesThere_InMetresOfTheMap: Expected: [Tuple (40, 41,5)]  Actual: []
ConfirmingAgain_FliesAgain: Expected: 2  Actual: 0
ARoadInRed_ConfirmedEitherWay_FliesToItsFirstSection(way: Button): Expected: [Tuple (40, 40)]  Actual: []
ATrenchInRed_FliesToItsStroke(withEnter: False): Expected: [Tuple (40, 41)]  Actual: []
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: 3106 de Presentation y 10804 de Simulation (1 omitido), 0 fallos. `dotnet build` sin avisos y `dotnet format --verify-no-changes` limpio. Sin cambios en simulación ni datos: no hay lentas ni soak.
**Arreglos de la previa r986**: fallo inicial, 3 aserciones (`APlanThatDiffers_…`: `Actual: []`; `FlyTo_InTheMiddleOfADrag_…` con los dos botones: el pivote acaba en 500,500). Verde final: rápidas de la solución con 3111 de Presentation y 10804 de Simulation (1 omitido), 0 fallos; `dotnet build` y `dotnet format` limpios. No probados en el juego.
**Captura** (2026-12-27, juego real con el MCP): un camino que se pisa a sí mismo («1 problema»), cámara alejada con el teclado (`1-antes-mirando-lejos.png`) e Intro (`2-intro-la-vista-va-al-problema.png`): el inicio del camino queda en el centro. No se probó en el juego el segundo clic ni la zanja en rojo (no salió una en rojo); los cubren los tests.

## Revisión de código
Autorrevisión de la sesión sobre `a08b8cf32..f711119aa` (no sustituye a la revisión independiente previa a la integración, pendiente). Veredicto: APROBADA, sin hallazgos.
- Solo `Presentation` y `Game`; la simulación, `data/` y el guardado no cambian.
- `ProblemView` no reserva memoria por fotograma; el delegado de `ValleyView` se crea una vez al montar.
- TDD: el commit de tests precede al de la implementación; `8411c361b` corrige un test que no elegía la subherramienta Excavar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

**Captura aceptada por el usuario el 2026-12-27** (`2-intro-la-vista-va-al-problema`, CA-H085-5).

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
