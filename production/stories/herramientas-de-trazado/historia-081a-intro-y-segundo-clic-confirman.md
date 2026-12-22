# Historia 081a: Intro y el segundo clic sobre el último punto confirman

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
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
- [ ] CA-H081a-1: Intro (también la del teclado numérico) termina el trazo en curso y confirma: la misma acción que el botón (`RoadPlanController.Confirm`, con su revalidación), y la herramienta queda lista para dibujar otro. Test en `RoadToolInputTests`: `Confirm()` pide confirmar una vez. Test antes que la implementación (aserción que falla hoy: no se pide confirmar).
- [ ] CA-H081a-2: un clic de «colocar punto» que engancharía con el último punto del trazo en curso si fuera candidato (`distancia_iman_px` y `distancia_iman_max_m`, o a menos de `separacion_nodos_min_m`; regla 11) confirma, sin colocar punto. Vale también si ese punto es un nodo de la red o una T. `[PREGUNTA: aplicada la recomendada]` Con el **imán desactivado** el segundo clic también confirma: la prueba de «engancharía si fuera candidato» usa las mismas distancias, esté el imán activado o no (un clic sobre el último punto no puede colocar otro a menos de `s`). Test: con el imán desactivado, el clic a `s − 1` mm del último punto confirma. Tests en `RoadMagnetTests` (el resultado dice que está sobre el último punto: a `s − 1` mm sí; a `s` mm y fuera de los píxeles, no) y en `RoadToolInputTests` (ese clic confirma y no añade punto).
- [ ] CA-H081a-3: la segunda pulsación de un doble clic sigue terminando el trazo sin confirmar (`RoadToolInput.Click` mira `doubleClick` primero); un clic sobre el último punto sin trazo en curso no confirma. Tampoco confirma el clic que **completa un gesto armado** (regla 2c, `especificacion.md:177`; previa r619, m4): ese clic lo consume el gesto. Hoy ningún gesto armado termina en un clic de «colocar punto» en el modo recto; el test lo fija con el que exista al implementar y, si no hay ninguno, la exclusión queda para la historia del gesto (048), que la añade a su test.
- [ ] CA-H081a-4: con el plano en rojo, ni Intro ni el segundo clic envían nada: como el botón, la vista va a la primera parte no construible y el trazo no se pierde (test en `RoadToolFeedTests`, junto a los de la 018b-2a).
- [ ] CA-H081a-5: el paso `finish` de los escenarios de captura (`RoadScenarioRunner`) sigue **terminando** el trazo, no confirmando: llama a `FinishStroke` en vez de simular Intro.
- [ ] CA-H081a-6 (captura, la revisa el usuario): dibujar, pulsar Intro y ver el plano enviado; dibujar en rojo, pulsar Intro y ver que la vista va al problema; con un campo de texto activo, Intro es del campo (`_UnhandledInput`).

## Archivos
Producción: 5.
- src/Presentation/Tools/RoadMagnet.cs (`MagnetResult` dice si el cursor está sobre el último punto; `FromThePlan` y `FromTheNetwork` lo calculan donde hoy lo excluyen)
- src/Presentation/Tools/RoadToolInput.cs (`Confirm()`; `Place` confirma si el resultado está sobre el último punto; recibe la acción de confirmar)
- src/Game/Tools/RoadToolNode.cs (`RoadToolSetup` con la acción de confirmar; Intro → `Confirm`)
- src/Game/Valley/ValleyView.cs (`:202`: pasa `RoadToolFeed.Confirm` al `RoadToolSetup`)
- src/Game/Valley/RoadScenarioRunner.cs (`:205-207`: el paso `finish` termina el trazo sin pasar por Intro)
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

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura y revisión por el usuario. (CA-6; una sesión sin ventana la deja pendiente y la historia sigue `Implementada`.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
