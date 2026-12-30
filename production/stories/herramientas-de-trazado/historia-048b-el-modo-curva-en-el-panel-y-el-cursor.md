# Historia 048b: El modo curva en el panel y junto al cursor

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: sesion/r1048-048b
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Origen**: CA-H048-2 y 3 (la marca del gesto) de la [048](historia-048-modo-curva-en-el-valle.md), partida el 2026-12-25.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2c y 10 · **ADR**: ADR-0027 (aprobado)

## Criterios de aceptación
- [x] CA-H048-2: el panel muestra el modo activo con icono y texto y deja cambiarlo con el ratón; `tools.mode.straight`, `tools.mode.curve_tangent`, `tools.mode.curve_three_points` en inglés y español. Tests: `ChoosingAModeSetsItAndSaysItIsTheActiveOne`, `TheModeFollowsTheKeys`, `ChoosingWithAPlanIsASingleStepOfUndo`, `OutOfDrawingRoadsThereIsNoModeToShowOrChoose`, `EveryKeyOfThePanel_HasANonEmptyTextInEachLanguage`. Los botones del panel, sin ver en el juego.
- [x] CA-H048-3: con el gesto de tres puntos armado, junto al cursor se ve que espera el punto final (`tools.gesture.curve_control_point`), y el cursor toma forma de cruz (regla 2c). Tests: `WithTheGestureArmedTheCursorSaysItWaitsForTheEnd`, `WithoutTheGestureTheCursorSaysNothing`. El texto y la cruz, sin ver en el juego.
- [x] CA-H048-7 (de la [051](historia-051-modo-curva-opciones-y-gesto.md), regla 2c): un clic sin punto bajo el cursor con el gesto armado no lo completa y un mensaje lo dice (`tools.gesture.no_point`), en inglés y español. Tests: `AClickWithNoPointUnderTheCursorIsSaidAndKeepsTheGesture`, `AClickOnTheGroundTakesTheMessageAway`, `AGestureArmedAgainDoesNotCarryTheMessage`, `WithoutAGestureAClickNowhereSaysNothing`.
- [ ] CA-H048-4 (captura, la revisa el usuario): curva tangente tras una recta, una de tres puntos y una pedida más cerrada que el mínimo; semilla anotada.

**Qué debe mirar el usuario**: curvas sin quiebro donde empiezan; la demasiado cerrada se ve abierta con la silueta de lo pedido; el panel dice el modo sin color.

## Archivos (6)
`src/Game/Tools/ToolPanel.cs`, `RoadEditNode.cs`, `src/Presentation/Tools/RoadToolInput.cs`, `ToolSelector.cs`, `data/locale/en/tools.po`, `data/locale/es/tools.po`. `MagnetMarker.cs`, previsto, no cambia: solo dibuja donde engancha el imán, y sin punto bajo el cursor no hay marca.

## Dependencias
048.

## Evidencias
**Exigido**: captura (presentación pura).
**Fallo inicial** (firmas vacías; `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadToolInputCurvePanelTests|FullyQualifiedName~ToolPanelTextsTests" -m:1`: 23 con error, 78 superados):
- `TheRoadsInputWithCurvesOffersItsModesToTheSelector`: `Assert.Same()`, esperado el `RoadToolInput`, real `null`.
- El resto de `RoadToolInputCurvePanelTests`: `Assert.IsAssignableFrom()`, esperado `IPlanModes`, real `null`.
- `EveryKeyOfThePanel_HasANonEmptyTextInEachLanguage` (5 claves nuevas): `'tools.mode.straight' has no text in 'en'.`

**Verde final**:
- `dotnet build TheGrass.sln`: 0 advertencias, 0 errores. `dotnet format TheGrass.sln --verify-no-changes`: sin cambios.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3382 superados; Simulation 11052 superados, 1 omitido; 0 con error.
- Sin lentas: solo cambian `data/locale`.
- Iconos de los tres modos dibujados con Godot sin ventana: se distinguen por la forma.

**Captura: NO VERIFICADA, pendiente para la principal** (CA-H048-4; el MCP pide confirmación). Semilla: `development` (la de desarrollo, sin `--seed`). Pasos, sobre un llano junto al campamento:
1. `run_project` con `src/Game`. Pulsar C (Caminos, Trazar). Pulsar I para apagar el imán. Capturar el panel: tres botones con icono, «Recta» pulsado.
2. Tangente: dos clics para una recta de unos 20 m; clic en «Curva tangente» (o M); clic unos 10 m más allá y 10 m a un lado. Captura: sin quiebro donde empieza.
3. Tres puntos: Esc hasta vaciar el plano (o Descartar); clic en «Curva de tres puntos»; clic de inicio y clic del punto de control a unos 20 m. Captura con el cursor sobre el suelo: cruz y «Esperando el punto final de la curva». Clic al cielo (bajando la cámara): el texto pasa a decir que ese clic no tenía terreno. Clic final a un lado del punto de control. Captura de la curva.
4. Cerrada: Descartar; «Recta», dos clics de unos 20 m; «Curva tangente»; clic a 1 m más allá del extremo y 3 m a un lado (radio pedido 1,7 m; el mínimo es 3 m). Captura: arco abierto, «Ajustado» y silueta de lo pedido.
5. Comprobar además que, con el gesto armado y el cursor cerca de un nodo, el anuncio del imán (encender con I) y el texto del cursor no se tapan.

## Desviaciones y decisiones propias
- [PREGUNTA: aplicada la recomendada] El panel llega a los modos por `ToolSelector.PlanModes` (la entrada de caminos se apunta sola), y el texto del cursor sale por la etiqueta de `RoadEditNode`, que ya seguía al cursor. Así son 6 archivos; por `MagnetMarker` y el cableado eran 8.
- [PREGUNTA: aplicada la recomendada] CA-H048-7 no usa `Refused`: el mensaje de `Refused` vive hasta que cambia el plano, y al soltar el gesto con Esc seguiría diciendo que espera. Sale de `CursorHint` y muere con el gesto.
- [PREGUNTA: aplicada la recomendada] Textos: «Recta», «Curva tangente», «Curva de tres puntos», «Esperando el punto final de la curva», «Ese clic no tenía terreno debajo: haz clic en el terreno para el punto final». Clave nueva: `tools.gesture.no_point`.
- Elegir en el panel el modo que ya está activo no hace nada (no suelta el gesto ni añade un paso de deshacer); de recta a tres puntos es un solo paso.
- Los botones de modo van en columna, no toman el foco y solo se ven en Trazar.

## Revisión de código
Autorrevisión de la sesión (2026-12-28, commits `3c9fb9111`..`af56a9247`); falta la independiente previa a integrar.
- Arquitectura: la lógica en `Presentation` (`RoadToolInput`), probada; `Game` solo dibuja y reenvía. Sin números de diseño; las medidas de los iconos son técnicas.
- Nada se reserva por fotograma en `ToolPanel` ni en `RoadEditNode`. La forma del cursor se restaura al soltar el gesto y al salir del árbol.
- Los botones de modo y la colocación del texto del gesto, señalados en la revisión previa, se arreglan en la [048b2](historia-048b2-los-botones-de-modo-aparte.md).
- TDD: test antes (fallo por aserción), después la implementación.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
