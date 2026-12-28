# Historia 048b2: Los botones de modo aparte y el texto del gesto lejos del imán

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Implementada (2026-12-28; captura pendiente)
> **Rama**: sesion/r1048-048b
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: XS
> **Origen**: arreglo de la revisión previa de la 048b (`production/informes/revisiones/previa-r1048-048b.md`), hallazgos 1 y 2.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2c y 10 · **ADR**: ADR-0027 (aprobado)

## Criterios de aceptación
- [x] CA-H048b2-1: con un gesto armado, el texto junto al cursor va a su izquierda, entero dentro de la ventana, y no cubre el anuncio del imán. Junto al borde izquierdo va bajo el anuncio; en la esquina inferior izquierda, arriba de la ventana. Tests: `WithRoomTheTextIsWholeToTheLeftOfTheCursor`, `ByTheLeftEdgeTheTextGoesUnderTheAnnouncement`, `InTheBottomLeftCornerTheTextGoesToTheTopOfTheWindow`. Sin ver en el juego.
- [x] CA-H048b2-2: los botones de modo están en `ToolPanelModeButtons`; `ToolPanel` solo los crea, los muestra y les pasa el idioma, sin cambio de comportamiento (refactor; se confirma en la captura de la 048b).
- [ ] CA-H048b2-3 (captura, la revisa el usuario, junto con la de la 048b): con el gesto armado y el cursor junto a un nodo donde no se puede unir, el anuncio de dos líneas y el texto del gesto se leen enteros; lo mismo junto al borde derecho y al inferior.

## Archivos (4)
`src/Presentation/Tools/CursorTextPlacement.cs`, `src/Game/Tools/RoadEditNode.cs`, `ToolPanelModeButtons.cs`, `ToolPanel.cs`. Con la 048b son 8, sobre el tope de 6: la segunda parte la pidió la principal como ficha aparte.

## Dependencias
048b (misma rama).

## Evidencias
**Exigido**: test de la colocación (sin Godot) y captura.
**Fallo inicial** (la colocación devolvía abajo a la derecha; `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~CursorTextPlacementTests" -m:1`: 9 con error): `Assert.Equal() Failure: Values differ`, por ejemplo esperado 940, real 1380 (borde derecho del texto con el cursor en 960).

**Verde final**:
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3391 superados; Simulation 11052 superados, 1 omitido; 0 con error.
- `src/Game` compila sin advertencias.
- Sin lentas: no cambian `data/` ni la simulación.

## Desviaciones y decisiones propias
- [PREGUNTA: aplicada la recomendada] En la esquina inferior izquierda no hay sitio ni a la izquierda ni debajo, y la altura del anuncio depende del zoom: el texto va arriba de la ventana, lejos del cursor.
- La profundidad del anuncio bajo el cursor es un valor técnico de maquetación (6 % del alto de la ventana) en `CursorTextPlacement`, no un dato.
- Sin gesto armado, el motivo de un rechazo se coloca como antes (abajo a la derecha).

## Revisión de código
Autorrevisión de la sesión (2026-12-28); falta el repaso del revisor independiente.
- La geometría es una función pura en `Presentation`, con test antes. `Game` solo convierte vectores.
- Nada nuevo se reserva por fotograma: `ScreenPoint` es un valor.
- El refactor va en su commit y no cambia nombres de textos ni el orden de los controles.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
