# Historia 048b2: Los botones de modo aparte y el texto del gesto lejos del imán

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: sesion/r1048-048b
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: XS
> **Origen**: arreglo de la revisión previa de la 048b (`production/informes/revisiones/previa-r1048-048b.md`), hallazgos 1 y 2, y 3 y 4 del repaso.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2c y 10 · **ADR**: ADR-0027 (aprobado)

## Criterios de aceptación
- [x] CA-H048b2-1: con un gesto armado, el texto junto al cursor queda entero dentro de la ventana y no cubre el anuncio del imán, cuyo rectángulo real en pantalla se le pasa. Sin anuncio va junto al cursor; con él, a la izquierda del cursor y del anuncio, y si no cabe, debajo o encima. Tests: `WithNoAnnouncementTheTextGoesNextToTheCursorInsideTheWindow`, `WithRoomTheTextIsToTheLeftOfTheCursor`, `WithTheAnnouncementShiftedLeftTheTextGoesLeftOfIt`, `WithNoRoomLeftOfAShiftedAnnouncementTheTextGoesUnderIt`, `ByTheLeftEdgeTheTextGoesUnderTheAnnouncement`, `InTheBottomLeftCornerTheTextGoesOverTheAnnouncement`. Sin ver en el juego.
- [x] CA-H048b2-2: los botones de modo están en `ToolPanelModeButtons`; `ToolPanel` solo los crea, los muestra y les pasa el idioma, sin cambio de comportamiento (refactor; se confirma en la captura de la 048b).
- [ ] CA-H048b2-3 (captura, la revisa el usuario, junto con la de la 048b): con el gesto armado y el cursor junto a un nodo donde no se puede unir, el anuncio de dos líneas y el texto del gesto se leen enteros; lo mismo junto al borde derecho y al inferior.

## Archivos (6)
`src/Presentation/Tools/CursorTextPlacement.cs`, `src/Game/Tools/RoadEditNode.cs`, `MagnetMarker.cs`, `RoadToolNode.cs`, `ToolPanelModeButtons.cs`, `ToolPanel.cs`. El arreglo de los hallazgos 3 y 4 toca los cuatro primeros. Con la 048b son 10 en la rama (8 de código y 2 de idioma), sobre el tope de 6: la segunda parte la pidió la principal como ficha aparte.

## Dependencias
048b (misma rama).

## Evidencias
**Exigido**: test de la colocación (sin Godot) y captura.
**Fallo inicial** (la colocación devolvía abajo a la derecha; `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~CursorTextPlacementTests" -m:1`: 9 con error): `Assert.Equal() Failure: Values differ`, por ejemplo esperado 940, real 1380 (borde derecho del texto con el cursor en 960).

**Fallo inicial de los hallazgos 3 y 4** (firma nueva que ignora el anuncio; mismo filtro: 9 con error): `Assert.Equal() Failure: Values differ`, por ejemplo esperado 869, real 940 (anuncio desplazado a la izquierda) y esperado 1029, real 30 (esquina).

**Verde final**:
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3393 superados; Simulation 11052 superados, 1 omitido; 0 con error.
- `src/Game` compila sin advertencias.
- Sin lentas: no cambian `data/` ni la simulación.

## Desviaciones y decisiones propias
- El rectángulo del anuncio lo calcula `MagnetMarker` con la fuente del texto y la cámara; `RoadEditNode` lo pide al `RoadToolNode` hermano.
- Si no cabe ni debajo ni encima (ventana diminuta), el texto queda dentro de la ventana aunque cubra el anuncio.
- Sin gesto armado, el motivo de un rechazo se coloca como antes (abajo a la derecha).

## Revisión de código
Autorrevisión de la sesión (2026-12-28); falta el repaso del revisor independiente.
- La geometría es una función pura en `Presentation`, con test antes. `Game` solo convierte vectores.
- Nada nuevo se reserva en el montón por fotograma: los puntos y el rectángulo son valores, y el texto del anuncio se mide solo cuando cambia.
- El cálculo del rectángulo en `MagnetMarker` es código de Godot sin test: lo confirma la captura (CA-H048b2-3).
- El refactor va en su commit y no cambia nombres de textos ni el orden de los controles.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
