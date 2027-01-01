# Historia 081a: Intro y el segundo clic sobre el último punto confirman

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r644-081
> **Capa**: Presentación
> **Tipo**: UI (lógica con test)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: prueba de juego del usuario del 2026-12-22 (historia 081, partida en 081a y 081b).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 4, «Atajos de confirmar» (`especificacion.md:177`), y regla 11, el último nodo no es candidato y su clic confirma (`:232`), cambio admin 2026-12-22 (`e403722c`).
**Requisitos**: TR-trazado-012 · **ADR**: ADR-0016 (aprobado), D10 (imán).
**Ensamblado**: Presentation y Game · **APIs de Godot**: `InputEventKey` (ya en uso)

Hoy Intro **termina el trazo** (`RoadToolNode.cs:229` → `RoadToolInput.Finish`, `RoadToolInput.cs:53-62`); confirmar solo existe en el botón del panel (018b-2a: `RoadToolSession` → `RoadToolFeed.Confirm` → `RoadPlanController.Confirm`). El imán excluye el último punto del trazo en curso (`RoadMagnet.FromThePlan`, `WithoutLast`, `:204-211`) y el nodo o la T donde acaba (`LastStopOfTheStroke`, `:169-172`).

## Criterios de aceptación
- [x] CA-H081a-1: Intro (también la del teclado numérico) termina el trazo en curso y confirma: la misma acción que el botón (`RoadPlanController.Confirm`, con su revalidación), y la herramienta queda lista para dibujar otro. Test en `RoadToolInputTests`: `Confirm()` pide confirmar una vez. Test antes que la implementación (aserción que falla hoy: no se pide confirmar). — `RoadToolInputTests.Enter_AsksToConfirmOnceOnlyWithTheRoadsToolDrawing`; el cableado (`RoadToolSession`: `node.ConfirmRequested += feed.Confirm`, el mismo destino que el botón) se verifica en la captura.
- [x] CA-H081a-2: un clic de «colocar punto» que engancharía con el último punto del trazo en curso si fuera candidato (`distancia_iman_px` y `distancia_iman_max_m`, o a menos de `separacion_nodos_min_m`; regla 11) confirma, sin colocar punto. Vale también si ese punto es un nodo de la red o una T. `[PREGUNTA: aplicada la recomendada]` Con el **imán desactivado** el segundo clic también confirma: la prueba de «engancharía si fuera candidato» usa las mismas distancias, esté el imán activado o no (un clic sobre el último punto no puede colocar otro a menos de `s`). Test: con el imán desactivado, el clic a `s − 1` mm del último punto confirma. Tests en `RoadMagnetTests` (el resultado dice que está sobre el último punto: a `s − 1` mm sí; a `s` mm y fuera de los píxeles, no) y en `RoadToolInputTests` (ese clic confirma y no añade punto). — `RoadMagnetTests.TheLastPointOfTheStrokeInProgress_IsUnderTheCursorUpToTheSpacing`, `TheLastPointWithinThePixels_IsUnderTheCursor`, `WithTheMagnetOff_TheLastPointIsStillUnderTheCursor`, `TheNodeTheStrokeInProgressEndsOn_IsUnderTheCursor`; `RoadToolInputTests.ClickOnTheLastPoint_ConfirmsAndPlacesNoPoint`, `WithTheMagnetOff_ClickJustShortOfTheSpacing_Confirms`.
- [x] CA-H081a-3: la segunda pulsación de un doble clic sigue terminando el trazo sin confirmar (`RoadToolInput.Click` mira `doubleClick` primero); un clic sobre el último punto sin trazo en curso no confirma. Tampoco confirma el clic que **completa un gesto armado** (regla 2c, `especificacion.md:177`; previa r619, m4): ese clic lo consume el gesto. Hoy ningún gesto armado termina en un clic de «colocar punto» en el modo recto; el test lo fija con el que exista al implementar y, si no hay ninguno, la exclusión queda para la historia del gesto (048), que la añade a su test. — `RoadToolInputTests.DoubleClickOnTheLastPoint_FinishesWithoutConfirming`, `ClickOnTheEndOfAFinishedStroke_DoesNotConfirm`, `RoadMagnetTests.WithNoStrokeInProgress_NoPointIsTheLast`. Gesto armado: no existe ninguno en el modo recto (`ToolPlan.cs:139`), la exclusión queda para la 048.
- [ ] CA-H081a-4: con el plano en rojo, ni Intro ni el segundo clic envían nada: como el botón, la vista va a la primera parte no construible y el trazo no se pierde (test en `RoadToolFeedTests`, junto a los de la 018b-2a). — **Cumplido**: nada se envía y el trazo no se pierde (`RoadToolFeedTests.Enter_WithThePlanInRed_SendsNothing_AndKeepsTheStrokeInProgress`: el trazo queda terminado en el plano, `Outcome = Problems` con su `Position`, lo mismo que da el botón). **Pendiente (previa r646 m-3)**: «la vista va a la primera parte no construible» no lo hace nadie, tampoco el botón; es la historia 085 (`historia-085-llevar-la-vista-al-problema.md`, la escribe la principal).
- [x] CA-H081a-5: el paso `finish` de los escenarios de captura (`RoadScenarioRunner`) sigue **terminando** el trazo, no confirmando: llama a `FinishStroke` en vez de simular Intro. — `d42c25df`: `ValleyView` entrega el plano al runner (`RoadScenarioSetup.Plan`) y `finish` llama a `FinishStroke`; se comprueba al pasar `--road-scenarios`, pendiente con la captura.
- [ ] CA-H081a-6 (captura, la revisa el usuario): dibujar, pulsar Intro y ver el plano enviado; dibujar en rojo, pulsar Intro y ver que la vista va al problema; con un campo de texto activo, Intro es del campo (`_UnhandledInput`).

## Archivos
Producción: 5 (reales, contra `main` `9097a483`).
- src/Presentation/Tools/RoadMagnet.cs (`MagnetResult.OnLastPoint`; `IsOnTheLastPoint` con `Engages`, antes de mirar si el imán está activado)
- src/Presentation/Tools/RoadToolInput.cs (`Confirm()` y `ConfirmRequested`; `Place` confirma si el resultado está sobre el último punto; `Finish()` se quita, sin usos)
- src/Game/Tools/RoadToolNode.cs (Intro → `Confirm`; reenvía `ConfirmRequested`)
- src/Game/Tools/RoadToolSession.cs (en lugar de `ValleyView.cs`, reclamado por r642-036: une `ConfirmRequested` con `RoadToolFeed.Confirm`, junto al botón)
- src/Game/Valley/RoadScenarioRunner.cs (el paso `finish` llama a `FinishStroke`, sin pasar por Intro; `d42c25df`)
Tests: `RoadMagnetTests`, `RoadToolInputTests`, `RoadToolFeedTests` (Presentation.Tests).

## Fuera de alcance
Volver con Esc y clic derecho (081b); la marca «en cola» y el motivo del rechazo (018b-2b); el teclado con un diálogo abierto (018b-2c).

## Dependencias
- Depende de: 018b-2a **integrada y limpia**. En serie con 044-046 si vuelven a tocar `RoadMagnet.cs`.
- Desbloquea: 081b (comparten `ValleyView.cs`).

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadMagnetTests|FullyQualifiedName~RoadToolInputTests|FullyQualifiedName~RoadToolFeedTests" -m:1`, firmas sin comportamiento: `MagnetResult.OnLastPoint` y `RoadToolInput.Confirm`/`ConfirmRequested`):
```
RoadToolInputTests.Enter_AsksToConfirmOnceOnlyWithTheRoadsToolDrawing: Expected: Tuple (True, 1) Actual: Tuple (True, 0)
RoadToolInputTests.ClickOnTheLastPoint_ConfirmsAndPlacesNoPoint: Expected: 1 Actual: 0
RoadToolInputTests.WithTheMagnetOff_ClickJustShortOfTheSpacing_Confirms: Expected: 1 Actual: 0
RoadMagnetTests.TheLastPointOfTheStrokeInProgress_IsUnderTheCursorUpToTheSpacing(51.999, True): Expected: True Actual: False
RoadMagnetTests.TheLastPointWithinThePixels_IsUnderTheCursor(10, True): Expected: True Actual: False
RoadMagnetTests.WithTheMagnetOff_TheLastPointIsStillUnderTheCursor: Assert.True() Failure
RoadMagnetTests.TheNodeTheStrokeInProgressEndsOn_IsUnderTheCursor: Assert.True() Failure
RoadToolFeedTests.Enter_WithThePlanInRed_SendsNothing_AndKeepsTheStrokeInProgress: Expected: Problems Actual: null
Con error: 8, Superado: 59
```
Los de CA-3 (doble clic y extremo de un trazo terminado) pasan ya: fijan lo que no debe cambiar.
Corrección del test de CA-4 tras el commit `test` (estaba mal escrito, no el criterio): el trazo nuevo no tenía respuesta vista y el resultado era `NotSeen`; el test deja que la vista lo evalúe antes de Intro, como haría el jugador.

**Verde final**: `dotnet test tests/Presentation.Tests --filter "…RoadMagnetTests|…RoadToolInputTests|…RoadToolFeedTests|…RoadMagnetCursor" -m:1` → 97 superados, 0 con error. `dotnet build src/Game/TheGrass.Game.csproj` 0 errores, 0 warnings; `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1 -Rama` sin hallazgos. Solución rápida (`dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`, sobre `cb26695c`): Presentation 2260 superados, Simulation 9148 superados (1 omitido), 0 con error. SimCli `--seed 1 --days 1`: `day=1 12:00 step=360 total=b8dd4e089ab7259d` (sin cambios). Sin cambios en `data/`.

**Captura (CA-6, pendiente, sesión sin ventana)**: (1) trazar dos puntos en verde, pulsar Intro: el plano se envía y la herramienta queda vacía; (2) trazar en rojo (p. ej. a través del río), pulsar Intro: nada se envía, el panel dice los problemas y el trazo queda; (3) trazar dos puntos y volver a hacer clic sobre el último: confirma como Intro; (4) con el imán desactivado, lo mismo; (5) doble clic: termina el trazo sin enviar; (6) con un campo de texto activo, Intro es del campo; (7) `--road-scenarios` sin diferencias (el paso `finish` llama a `FinishStroke`).

**Decisiones propias**:
- El clic sobre el último punto confirma aunque la cámara esté demasiado lejos para enganchar (`MustComeCloser`): se mira antes, porque no hay unión ambigua (`RoadToolInput.Place`).
- El último punto se mide a la altura del terreno también si es un nodo de la red (`RoadMagnet.IsOnTheLastPoint`, altura `null`).
- ~~Basta con que el cursor enganchase el último punto~~ — corregido por la previa r646 M-2: el último punto compite como candidato (nodo del plano) con los que engancha el cursor y solo confirma si el imán lo elegiría; lo que muestra el imán sigue siendo el mejor candidato real (`RoadMagnet.WouldChooseTheLastPoint`).

**Arreglos de la previa r646** (M-1 Intro, M-2, m-2, m-3, m-4):
- **Fallo inicial** (`29c23aa9`, firmas de `DialogInputGuard` sin comportamiento): `DialogInputGuardTests.Confirm_WithTheDialogOpen_DoesNothing: Assert.False() Failure`; `RoadMagnetTests.TheLastPointAndANodeEngaged_TheCloserOnScreenWins(1, 9, Node, False): Expected (Node, False) Actual (Node, True)`. La otra fila del test se escribió con `None` y se corrigió a `Node` al implementar: el resultado mostrado sigue siendo el mejor candidato (lo exige `SameSectionBeyondTheSpacingFromTheTee_EngagesAgain`); el criterio que prueba, `OnLastPoint`, no cambió.
- Arreglo: `9c14797e` (Intro pasa por `DialogInputGuard.Confirm`: con el diálogo abierto no confirma), `c191f998` (M-2), `b42fcc6d` (m-2, refactor: `IsOnTheLastPoint` lee `ToolPlan.CurrentStroke` sin copiar). m-3: CA-4 desmarcado, lo pendiente es la 085. m-4: textos de `finish` corregidos.
- Archivos de producción añadidos: `src/Presentation/Tools/DialogInputGuard.cs` (nuevo), `src/Game/Tools/ToolPanel.cs` (implementa `IModalDialog`).
- **Verde final**: ver la de la 081b (misma tanda).

## Revisión de código
Autorrevisión (sesión r644-081, tras el filtro sin modelo: premisas sin hallazgos y tests filtrados en verde).
- Arquitectura: Presentation sin Godot; Game solo reenvía. Sin valores de diseño nuevos (usa los del imán de `data/`). ~~Sin reservas por fotograma nuevas~~ (falso, previa r646 m-2: con el imán desactivado sí copiaba; arreglado en `b42fcc6d`).
- TDD: `test` (60c317c8) antes que `feat` (ec266400).
- Riesgo: `MagnetResult` cambia su igualdad con `OnLastPoint`; quien compara resultados (cursor, fantasma) redibuja si cambia, lo que es correcto.
- Sugerencia menor: `ValleyView` puede, cuando quede libre, entregar el plano al runner para que `finish` llame a `FinishStroke` directamente (CA-5 tal como estaba escrito). — Hecho en la 081b (`d42c25df`).
Veredicto: aprobada, sin defectos abiertos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura y revisión por el usuario. (CA-6; una sesión sin ventana la deja pendiente y la historia sigue `Implementada`.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
