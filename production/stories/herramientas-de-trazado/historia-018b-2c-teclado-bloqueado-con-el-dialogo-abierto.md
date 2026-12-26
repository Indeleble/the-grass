# Historia 018b-2c: El diálogo de descartar bloquea el teclado

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r747-errores-herramientas
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Origen**: CA-H018b-7 de la 018b-2 (r322, hallazgo 14, medio; `hallazgos-abiertos.md`). **El escenario ya se da** (r722): «Descartar» se activa en cuanto hay un plano (`src/Game/Tools/ToolPanel.cs:225`) y la 081b solo puso guarda a «atrás» y a confirmar (`DialogInputGuard`). Con el diálogo abierto, `CameraNode.OnKeyPressed` (`src/Game/Valley/CameraNode.cs:155-162`) sigue pasando las teclas a la cámara y a las acciones de tiempo (Espacio, 1-5), y `RoadToolNode.OnKeyPressed` (`src/Game/Tools/RoadToolNode.cs:193-199`) las pasa al imán.

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (aprobado), regla 15
**ADR**: ADR-0011 (aprobado): la decisión vive en `Presentation`; `Game` solo traduce
**Ensamblado**: Presentation y Game · **APIs de Godot**: `_Input`

## Criterios de aceptación
- [x] CA-H018b-7: con el diálogo abierto, una pulsación no llega a la cámara, a las acciones de tiempo ni al imán. La regla está en `DialogInputGuard` (`Presentation`), con test antes: con el diálogo abierto no entrega y cerrado sí.
- [x] CA-H018b2c-2: «atrás» (Esc y clic derecho) sigue cerrando el diálogo y Enter sigue sin confirmar (tests de la 081b en verde).
- [x] CA-H018b2c-3: las teclas soltadas pasan siempre, con el diálogo abierto o cerrado: ninguna tecla mantenida al abrirlo se queda «pulsada» después.
- [ ] CA-H018b2c-4 (captura, usuario): con un plano y el reloj en marcha, abrir «Descartar»: Espacio y 1-5 no cambian el reloj, WASD y giro no mueven la cámara; Esc cierra el diálogo y las teclas vuelven a actuar.
- [ ] CA-H018b2c-5 (regla 15, «La cámara no se mueve»): con el diálogo abierto la cámara no se mueve ni por el desplazamiento en el borde de la pantalla ni por una tecla que ya estaba mantenida al abrirlo. `CameraNode._Process` no avanza el controlador (`Tick`) mientras `DialogInputGuard` diga que bloquea (con test antes en la guarda); las teclas soltadas siguen pasando. Captura (usuario): con W pulsada, clic en «Descartar», y después el ratón al borde: el valle queda quieto en los dos casos.

## Archivos
Producción: 4, contados contra `main` `052469a5`. Los tests no cuentan.
- src/Presentation/Tools/DialogInputGuard.cs (deja pasar o no una pulsación)
- src/Game/Valley/CameraNode.cs (pregunta a la guarda antes de entregar y antes de avanzar la cámara; «atrás» sigue)
- src/Game/Valley/ValleyView.cs (`:155`: entrega la guarda a la cámara)
- src/Game/Tools/RoadToolNode.cs (el imán usa la `DialogGuard` que ya tiene)

Test: `tests/Presentation.Tests/Tools/DialogInputGuardTests.cs`.

## Fuera de alcance
La rueda y los clics (el diálogo ya los tapa).

## Dependencias
Depende de: 081b (integrada). Comparte `CameraNode.cs` y `ValleyView.cs` con las historias de cámara: en serie con ellas. `ValleyView.cs` lo tocan también la 088b2 y la 088c (misma épica): en serie con ellas.

## Deuda
Pasar `tools/comprobar-deuda.ps1` con los cuatro archivos al empezar.

## Evidencias
**Tipo**: UI · **Exigido**: test antes que la implementación y captura revisada por el usuario.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DialogInputGuard" -m:1`, con firmas que aún no miran el diálogo:
```
Delivers_APress_OnlyWithNoDialog(open: True, delivered: False) [FAIL]  Expected: False  Actual: True
Blocks_WhileTheDialogIsOpen(open: True) [FAIL]  Expected: True  Actual: False
Con error: 2, Superado: 9, Total: 11
```
**Verde final**: `dotnet build` sin warnings, `dotnet format --verify-no-changes` limpio y `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2391 y Simulation 9314 pasan (1 omitido), 0 fallan. `tests/Presentation.Tests` entero: 2404 pasan.

**Arreglo de la previa r747 (hallazgo 1)**: un arrastre en curso ya no mueve la cámara con el diálogo abierto ni al cerrarlo (`CameraController.CancelGesture`, `GestureRecognizer.Cancel` suelta también la pulsación que aún no arrastra). **Fallo inicial**: `CancelGesture_InTheMiddleOfADrag_*` y `CancelGesture_WithAButtonDownThatHasNotMoved_*`, `Assert.Equal() Failure: Values differ` (4 casos). **Verde**: `CameraControllerTests` y `GestureRecognizer*`, 58/58. CA-H018b2c-5 se mira también arrastrando con el botón central mientras se abre «Descartar».

**Cobertura**: CA-H018b-7 y CA-H018b2c-3: `DialogInputGuardTests` (`Delivers_*`, `Blocks_WhileTheDialogIsOpen`). CA-H018b2c-2: tests de la 081b. El cableado en `Game` no tiene test: lo cubren las capturas.

**Capturas pendientes (usuario; sesión sin MCP de Godot)**:
- CA-H018b2c-4: con un plano y el reloj en marcha, abrir «Descartar»: Espacio y 1-5 no cambian el reloj, WASD y giro no mueven la cámara; Esc cierra y las teclas vuelven a actuar.
- CA-H018b2c-5: con W pulsada, clic en «Descartar», y después el ratón al borde: el valle queda quieto en los dos casos.

**Deuda** (`comprobar-deuda.ps1`): TD-534 (EXACTA por `ValleyView.cs`) no se paga aquí: necesita `MapSkirt.cs`, fuera de esta historia, y tiene la suya (render 041). TD-519 (CARPETA): no se añaden valores; su disparador no se cumple.

## Revisión de código
Fecha: 2026-12-24 · Veredicto: APPROVED · Archivos: DialogInputGuard.cs, CameraNode.cs, ValleyView.cs, RoadToolNode.cs
Sin cambios obligatorios ni sugerencias. Test antes que implementación; premisas sin hallazgos. Autorrevisión: falta la revisión independiente previa a la integración.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
