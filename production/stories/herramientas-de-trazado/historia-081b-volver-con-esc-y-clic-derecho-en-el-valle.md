# Historia 081b: Volver con Esc y clic derecho en el valle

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
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 2b «Volver» (`especificacion.md:108-114`, cambio admin 2026-12-22: el clic derecho llega al paso 3); `interfaz/camara-y-controles` (aprobada), regla 15.
**Requisitos**: TR-trazado-012 · **ADR**: ninguno propio (entrada y presentación).
**Ensamblado**: Presentation y Game · **APIs de Godot**: ninguna nueva

**Hallazgo de r617: «Volver» no está cableado en el valle.** `ToolSelector.Back` (`ToolSelector.cs:113-125`) solo lo llaman los tests: ningún nodo resuelve la acción `back` de `data/game/controls/controls.jsonc:119-120` (Esc, y `mouse_right` con gesto `click`). El clic derecho sin arrastre llega a `CameraController.ButtonChanged` (`CameraController.cs:98-109`) y `CameraGestures` lo descarta; Esc no hace nada en la herramienta. CA-H010-5 y CA-H011-4 se cumplen en Presentation, no en el juego. Además, `Back` pasa `undoesPoints: escape` (`:121`): el clic derecho no deshace puntos.

## Criterios de aceptación
- [x] CA-H081b-1: con un trazo en curso, el clic derecho deshace su último punto, como Esc (paso 3), y se puede rehacer; sin trazo en curso llega solo a los pasos 1 y 2 y nunca saca de la herramienta. Test en `ToolSelectorTests`: `Back(RightClick)` con puntos deshace el último. Test antes que la implementación (aserción que falla hoy: el punto sigue). CA-H011-4 («el clic derecho no») se reescribe con la decisión nueva. — `ToolSelectorTests.RightClick_UndoesPointsLikeEscape`, `RightClickWithNothingToDo_NeverLeavesTheTool` (sustituyen a `RightClick_NeverLeavesAndNeverUndoesPoints`). Rehacer: el deshacer de punto es el de siempre (`ToolPlan.TryStepBack`), sin cambios.
- [x] CA-H081b-2: el clic derecho que es un arrastre (`drag_threshold_px`) sigue moviendo la cámara y no deshace nada (camara-y-controles, regla 15). Test del controlador de cámara: un clic derecho sin arrastre avisa una vez y un arrastre no avisa. — `CameraControllerTests.RightClick_WithoutADrag_TellsOnce`, `RightClick_TwiceInARow_TellsTwice`, `RightDrag_DoesNotTell`, `RightClick_OverTheInterface_OrLeftClick_DoesNotTell`; los de arrastre que panea siguen en verde.
- [x] CA-H081b-3: Esc en el valle recorre la cadena entera (pasos 1 a 4: con el trazo vacío sale de la herramienta y el plano se conserva). Con un campo de texto activo, Esc es del campo. Con el diálogo de descartar abierto, volver (Esc o clic) lo cierra y no hace nada más (regla 15; previa r646 M-1): `DialogInputGuardTests`. — Cadena: `ToolSelectorTests.Escape*` (sin cambios). Cableado en `CameraNode.OnKeyPressed` (resuelve `back` con `ToolSelector.ActiveProfile`, salvo con campo de texto) y `ValleyView.Start`; sin test unitario (nodo de Godot): se ve en la captura CA-4.
- [ ] CA-H081b-4 (captura, la revisa el usuario): tres puntos, clic derecho dos veces, rehacer una; arrastre con el derecho sin perder puntos; Esc hasta salir de la herramienta.

## Archivos
Producción: 6 (los 4 previstos; por la desviación CA-5 de la 081a, `src/Game/Valley/RoadScenarioRunner.cs`; por la previa r646 m-1, `CameraActions.cs`). La guarda del diálogo (`DialogInputGuard.cs`, `ToolPanel.cs`) se cuenta en la 081a.
- src/Presentation/Tools/ToolSelector.cs (`Back`: el clic derecho también deshace puntos; solo Esc sale)
- src/Game/Valley/CameraController.cs (avisa del clic que no fue arrastre y que `data/` asigna a `back`; evento `BackClicked`)
- src/Game/Valley/CameraActions.cs (`IsBackClick`: resuelve el clic con la acción `back`; previa r646 m-1)
- src/Game/Valley/CameraNode.cs (Esc resuelto como `back` con el perfil activo, junto a los atajos de `:145`)
- src/Game/Valley/ValleyView.cs (une los dos avisos con `ToolSelector.Back`; entrega el plano al runner)
- src/Game/Valley/RoadScenarioRunner.cs (`RoadScenarioSetup.Plan`; el paso `finish` llama a `FinishStroke`, CA-H081a-5 tal como estaba escrito)
Tests: `ToolSelectorTests` y el del controlador de cámara (Presentation.Tests).

## Fuera de alcance
Cancelar un gesto armado antes de la cadena (CA-H048-3, historia 048): se engancha en el mismo punto que deja esta historia.

## Dependencias
- Depende de: 081a (comparten `ValleyView.cs`) y, por ella, de la 018b-2a.

## Evidencias
**Fallo inicial** (firma `CameraController.RightClicked` (hoy `BackClicked`) sin aviso; `Back` aún con `undoesPoints: escape`):
`dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~ToolSelectorTests|FullyQualifiedName~CameraControllerTests"`
```
ToolSelectorTests.RightClick_UndoesPointsLikeEscape [FAIL]
   Assert.Equal() Failure: Collections differ at index 0 — Expected: "back:True" Actual: "back:False"
CameraControllerTests.RightClick_TwiceInARow_TellsTwice [FAIL]
   Assert.Equal() Failure: Values differ — Expected: 2 Actual: 0
CameraControllerTests.RightClick_WithoutADrag_TellsOnce [FAIL]
   Assert.Equal() Failure: Values differ — Expected: 1 Actual: 0
```
`RightDrag_DoesNotTell`, `RightClick_OverTheInterface_OrLeftClick_DoesNotTell` y `RightClickWithNothingToDo_NeverLeavesTheTool` pasan ya (guardas de lo que no debe cambiar).

**Verde final**: `dotnet test tests/Presentation.Tests -m:1 --filter "…ToolSelectorTests|…CameraControllerTests|…Tools"` → 551 superados, 0 con error. `dotnet build src/Game/TheGrass.Game.csproj` 0 errores, 0 warnings; `dotnet format --verify-no-changes` limpio en los archivos tocados; `comprobar-premisas.ps1` sin hallazgos. Solución rápida (`dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`, sobre `d42c25df`): Presentation 2265 superados, Simulation 9148 superados (1 omitido), 0 con error. SimCli `--seed 1 --days 1`: `day=1 12:00 step=360 total=b8dd4e089ab7259d` (sin cambios). Sin cambios en `data/` ni en la simulación.
Deuda (`comprobar-deuda.ps1 -Rama`): solo TD-519 (CARPETA, colores de la marca de la órbita); su disparador (historia de colores de la interfaz) no se ha cumplido.

**Arreglos de la previa r646** (M-1 Esc, m-1):
- **Fallo inicial**: `DialogInputGuardTests.Back_WithTheDialogOpen_ClosesItAndDoesNotGoBack(Escape|RightClick): Assert.False() Failure` (`29c23aa9`); `CameraControllerTests.BackBoundToTheMiddleButton_TheMiddleClickTellsAndTheRightOneDoesNot: Expected [Middle] Actual [Right]` (`c247d7b5`).
- Arreglo: `9c14797e` (`ValleyView` une `BackRequested` a `DialogInputGuard.Back`, que con el diálogo abierto lo cierra como «Conservar» en vez de llamar a `ToolSelector.Back`), `12e2255f` (m-1: el gesto `click` se resuelve con `ActionResolver` y la acción `back`), refactor aparte `2f4e88a8` (`RightClicked` → `BackClicked`).
- **Verde final** (las dos historias): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 2273 superados, Simulation 9148 superados (1 omitido), 0 con error. `dotnet build src/Game/TheGrass.Game.csproj --no-incremental` 0 errores, 0 warnings; `dotnet format TheGrass.sln --verify-no-changes` limpio. SimCli `--seed 1 --days 1`: `day=1 12:00 step=360 total=b8dd4e089ab7259d` (sin cambios). Sin cambios en `data/`.
- Decisión: un clic de volver con modificadores ya no vuelve (la asignación de `data/` es sin modificadores); el doble clic rápido sigue contando como dos.

**Decisiones propias**
- Dos clics derechos rápidos son dos pasos atrás: el aviso sale también con `DoubleClick` (`CameraController.ButtonChanged`), para que CA-4 («clic derecho dos veces») funcione con cualquier ritmo.
- Esc se resuelve con el perfil activo en una resolución aparte de la del reloj, que sigue con el perfil sin herramienta: así un atajo de herramienta no cambia las teclas del reloj.
- El aviso se publica como `CameraNode.BackRequested(BackTrigger)` y el perfil llega como `CameraNode.ActiveProfile` (función); `ValleyView` los une al selector. La cámara no conoce el selector.
- CA-H081a-5: el runner no tiene test unitario (nodo de Godot que inyecta eventos); se comprueba al pasar `--road-scenarios`, pendiente con la captura.

## Revisión de código
Autorrevisión (r644, 2026-12-22), tras el filtro sin modelo (premisas sin hallazgos, batería rápida en verde).
- Sin defectos. Los avisos se suscriben en `Subscribe` y se quitan en `Unsubscribe`; un clic derecho sobre la interfaz o durante otro gesto no avisa (el reconocedor lo ignora).
- Sugerencia menor: `IToolPlanSlot.TryStepBack(bool undoesPoints)` ya solo se llama con `true` en producción; el parámetro sobra. Quitarlo toca `ToolPlan.cs` y sus tests: para un refactor aparte, fuera del tope de esta historia.
- Pendiente: captura CA-4 y `--road-scenarios` (CA-H081a-5), que necesitan ventana y la revisión del usuario.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura y revisión por el usuario. (CA-4; una sesión sin ventana la deja pendiente y la historia sigue `Implementada`.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
