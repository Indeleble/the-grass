# Historia 140: En Editar, el clic, Supr y lo que hay que dibujar (sin Godot)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2, 2b, 4, 10 y 15 · **ADR**: ADR-0016 (aprobado); ADR-0010 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **Cambia la simulación**: no.

## Criterios de aceptación
- [x] CA-H140-1: con Caminos en Editar, un clic selecciona lo que dice la 131 (`RoadEditSelection.Click`, con la selección actual), con el radio en píxeles (`min_selection_radius_px`, 139) pasado a metros del suelo; un doble clic cuenta como dos clics.
- [x] CA-H140-2: lo que se seleccionaría bajo el cursor se da como resaltado antes del clic (regla 15), aparte de lo seleccionado.
- [x] CA-H140-3: Supr marca lo seleccionado (133); sin selección, el tramo bajo el cursor (`RoadEditSelection.SectionUnder`, CA-H131-9). Si no se puede, o no hay nada, da la clave de texto del motivo para decirlo junto al cursor. Un test por motivo (claves `tools.edit.*`, una distinta por cada uno: nodo de dos ramas, camino entero, no se puede borrar, hay trazos sin confirmar, marcas pendientes, nada bajo el cursor). Los textos en los idiomas los pone la 148.
- [x] CA-H140-4: lo que se dibuja: ejes y anchos de lo resaltado, de lo seleccionado, de lo marcado (rayado) y de lo borrado que sigue en cola.
- [x] CA-H140-5: Intro **pide** confirmar (un evento, como `RoadToolInput.ConfirmRequested`): no envía nada por sí mismo. Esc o clic derecho sueltan primero la selección (regla 2b, paso 2); sin selección ni trazos, Esc sale y las marcas se conservan (no son un escalón de Esc).
- [x] CA-H140-6: cambiar de subherramienta suelta la selección y conserva las marcas; en Trazar, con marcas pendientes, el clic no pone puntos y da el motivo.
- [x] CA-H140-7: si lo seleccionado deja de estar vivo en una publicación nueva (borrado, o unido por la 143), la selección se suelta.
- [x] CA-H140-8: con marcas y sin trazos, el selector señala Caminos como herramienta con plano pendiente (regla 7).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` En Trazar con marcas pendientes no se ponen puntos (el plano no mezcla borrados y trazos, como en la 133).

## Archivos (4)
`src/Presentation/Tools/`: `RoadEditInput.cs` (nuevo), `RoadEditSight.cs` (nuevo), `RoadToolSlot.cs` (nuevo: un `IToolPlanSlot` que junta el plano, la selección y las marcas, así `ToolSelector` no cambia), `RoadToolInput.cs`.
Tests: `tests/Presentation.Tests/Tools/RoadEditInputTests.cs`, `RoadEditSightTests.cs`, `RoadToolSlotTests.cs` (nuevos).

## Fuera de alcance
Cablearlo en el valle (141); los textos (148); el panel y el diálogo (145, 142).

## Dependencias
133 y 139 (hecha).

## Rendimiento
Sin impacto esperado: la consulta bajo el cursor usa el índice por trozos de la red, como el imán.

## Evidencias
**Fallo inicial** (antes de implementar, con solo firmas): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadEditInputTests|FullyQualifiedName~RoadEditSightTests|FullyQualifiedName~RoadToolSlotTests" -m:1`
- `RoadEditInputTests.Delete_OnAWholeRoad_SaysWhy [FAIL]` — `System.NotImplementedException`
- `RoadEditSightTests.ASelectedNode_IsDrawnAsAPointAsWideAsItsWidestSection [FAIL]` — `System.NotImplementedException`
- `RoadToolSlotTests.Strokes_AreStillAPendingPlan [FAIL]` — `System.NotImplementedException`
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 2761/2761 y Simulation 10604 (1 omitido), 0 fallos, sin warnings. `dotnet test tests/Presentation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Tools"` → 4/4. Tras quitar un `using` de un test: `RoadEdit*` y `RoadToolSlot*` 141/141 y formato de `Presentation.Tests` correcto.

**Criterios cubiertos** (`tests/Presentation.Tests/Tools/`): CA-1 `Click_*`, `TwoClicksOnARoad_*`; CA-2 `Hover_*`; CA-3 `Delete_*`, `DrawWithMarksPending_*`; CA-4 `RoadEditSightTests`; CA-5 `Enter_*`, `GoingBack_*`, `WithNeitherSelectionNorStrokes_*`; CA-6 `ChangingSubTool_*`, `DrawWith*Marks*`; CA-7 `WhatIsNoLongerLive_IsLetGo`, `WhatIsStillLive_StaysSelected`; CA-8 `MarksWithoutStrokes_*`, `Strokes_AreStillAPendingPlan`.

## Desviaciones y decisiones propias
- El motivo se da como id de texto (`RoadEditReasons`, cadenas constantes) y no como `TextKey`: `Ca23` rechaza un `TextKey` que no esté en los idiomas, y esos textos son de la 148. Las seis claves: `tools.edit.two_branch_node`, `whole_road`, `not_erasable`, `pending_strokes`, `marks_pending`, `nothing_there`.
- Tras marcar con Supr, la selección se conserva.
- Sin suelo bajo el cursor, el clic no cambia la selección.
- Un nodo seleccionado o resaltado se dibuja como un eje de un punto, con el ancho de su tramo más ancho.
- Con marcas pendientes, el doble clic de Trazar sigue terminando el trazo en curso (no pone puntos).
- Archivos de test fuera de la lista: `RoadEditScene.cs` (andamio) y `RoadEditControllerTests.cs` (su `FakeInbox` pasa a `internal`).

## Para la 141 (cableado)
- `RoadToolInput.ErasuresPending` y su evento `Refused` se cablean en `RoadToolNode`, que está en los archivos de la 141 (CA-H141-7). Sin eso, CA-H140-6 no se cumple en el juego.
- Crear `RoadToolSlot` para el selector, llamar a `RoadEditSight.Take` después de `RoadEditController.PublicationApplied` y a `RoadEditInput.Hover` cada fotograma.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (revisión de la propia sesión; falta la independiente) · Archivos: `RoadEditInput.cs`, `RoadEditSight.cs`, `RoadToolSlot.cs`, `RoadToolInput.cs`
1. El resaltado volvía a consultar y reservar memoria en cada fotograma — Consecuencia: basura por fotograma en Editar — Arreglado en 5706e5c29.

Revisión previa independiente (`previa-r913-140.md`):
- M1 (freno de Trazar sin cablear): resuelto en las fichas 141 y 148; no toca esta rama.
- m1 (mover el cursor rehacía las cuatro listas), m2 (con marcas, el clic en el último punto no confirmaba) y m3 (comentario falso): arreglados en `bdfa77212`; test antes en `5dbdeec48`.
- Fallo inicial de m1 y m2: `ANewHighlight_KeepsTheOtherLists` y `ANewSelection_KeepsTheOtherLists`, `Assert.Same() Failure`; `DrawWithMarksPending_ClickOnTheLastPoint_StillAsksToConfirm`, `Expected: 1, Actual: 0`. Verde: `Tools` 865/865.
- m4 (comentario y ficha atribuían los textos a la 141; son de la 148): corregido por la vía corta, sin compilar ni pasar tests.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
