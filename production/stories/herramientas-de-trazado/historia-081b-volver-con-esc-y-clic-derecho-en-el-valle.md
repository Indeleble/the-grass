# Historia 081b: Volver con Esc y clic derecho en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso (sesion/r644-081, 2026-12-22)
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
- [ ] CA-H081b-1: con un trazo en curso, el clic derecho deshace su último punto, como Esc (paso 3), y se puede rehacer; sin trazo en curso llega solo a los pasos 1 y 2 y nunca saca de la herramienta. Test en `ToolSelectorTests`: `Back(RightClick)` con puntos deshace el último. Test antes que la implementación (aserción que falla hoy: el punto sigue). CA-H011-4 («el clic derecho no») se reescribe con la decisión nueva.
- [ ] CA-H081b-2: el clic derecho que es un arrastre (`drag_threshold_px`) sigue moviendo la cámara y no deshace nada (camara-y-controles, regla 15). Test del controlador de cámara: un clic derecho sin arrastre avisa una vez y un arrastre no avisa.
- [ ] CA-H081b-3: Esc en el valle recorre la cadena entera (pasos 1 a 4: con el trazo vacío sale de la herramienta y el plano se conserva). Con un campo de texto activo, Esc es del campo.
- [ ] CA-H081b-4 (captura, la revisa el usuario): tres puntos, clic derecho dos veces, rehacer una; arrastre con el derecho sin perder puntos; Esc hasta salir de la herramienta.

## Archivos
Producción: 4.
- src/Presentation/Tools/ToolSelector.cs (`Back`: el clic derecho también deshace puntos; solo Esc sale)
- src/Game/Valley/CameraController.cs (avisa del clic derecho que no fue arrastre)
- src/Game/Valley/CameraNode.cs (Esc resuelto como `back` con el perfil activo, junto a los atajos de `:145`)
- src/Game/Valley/ValleyView.cs (une los dos avisos con `ToolSelector.Back`)
Tests: `ToolSelectorTests` y el del controlador de cámara (Presentation.Tests).

## Fuera de alcance
Cancelar un gesto armado antes de la cadena (CA-H048-3, historia 048): se engancha en el mismo punto que deja esta historia.

## Dependencias
- Depende de: 081a (comparten `ValleyView.cs`) y, por ella, de la 018b-2a.

## Evidencias
**Fallo inicial** (firma `CameraController.RightClicked` sin aviso; `Back` aún con `undoesPoints: escape`):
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

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura y revisión por el usuario. (CA-4; una sesión sin ventana la deja pendiente y la historia sigue `Implementada`.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
