# Historia 140: En Editar, el clic, Supr y lo que hay que dibujar (sin Godot)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Lista (133 integrada el 2026-12-27; 139 hecha) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2, 2b, 4, 10 y 15 · **ADR**: ADR-0016 (aprobado); ADR-0010 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **Cambia la simulación**: no.

## Criterios de aceptación
- [ ] CA-H140-1: con Caminos en Editar, un clic selecciona lo que dice la 131 (`RoadEditSelection.Click`, con la selección actual), con el radio en píxeles (`min_selection_radius_px`, 139) pasado a metros del suelo; un doble clic cuenta como dos clics.
- [ ] CA-H140-2: lo que se seleccionaría bajo el cursor se da como resaltado antes del clic (regla 15), aparte de lo seleccionado.
- [ ] CA-H140-3: Supr marca lo seleccionado (133); sin selección, el tramo bajo el cursor (`RoadEditSelection.SectionUnder`, CA-H131-9). Si no se puede, o no hay nada, da la clave de texto del motivo para decirlo junto al cursor. Un test por motivo (claves `tools.edit.*`, una distinta por cada uno: nodo de dos ramas, camino entero, no se puede borrar, hay trazos sin confirmar, marcas pendientes, nada bajo el cursor). Los textos en los idiomas los pone la 141.
- [ ] CA-H140-4: lo que se dibuja: ejes y anchos de lo resaltado, de lo seleccionado, de lo marcado (rayado) y de lo borrado que sigue en cola.
- [ ] CA-H140-5: Intro **pide** confirmar (un evento, como `RoadToolInput.ConfirmRequested`): no envía nada por sí mismo. Esc o clic derecho sueltan primero la selección (regla 2b, paso 2); sin selección ni trazos, Esc sale y las marcas se conservan (no son un escalón de Esc).
- [ ] CA-H140-6: cambiar de subherramienta suelta la selección y conserva las marcas; en Trazar, con marcas pendientes, el clic no pone puntos y da el motivo.
- [ ] CA-H140-7: si lo seleccionado deja de estar vivo en una publicación nueva (borrado, o unido por la 143), la selección se suelta.
- [ ] CA-H140-8: con marcas y sin trazos, el selector señala Caminos como herramienta con plano pendiente (regla 7).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` En Trazar con marcas pendientes no se ponen puntos (el plano no mezcla borrados y trazos, como en la 133).

## Archivos (4)
`src/Presentation/Tools/`: `RoadEditInput.cs` (nuevo), `RoadEditSight.cs` (nuevo), `RoadToolSlot.cs` (nuevo: un `IToolPlanSlot` que junta el plano, la selección y las marcas, así `ToolSelector` no cambia), `RoadToolInput.cs`.
Tests: `tests/Presentation.Tests/Tools/RoadEditInputTests.cs`, `RoadEditSightTests.cs`, `RoadToolSlotTests.cs` (nuevos).

## Fuera de alcance
Cablearlo en el valle y los textos (141); el panel y el diálogo (145, 142).

## Dependencias
133 y 139 (hecha).

## Rendimiento
Sin impacto esperado: la consulta bajo el cursor usa el índice por trozos de la red, como el imán.

## Evidencias
**Fallo inicial** (antes de implementar, con solo firmas): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadEditInputTests|FullyQualifiedName~RoadEditSightTests|FullyQualifiedName~RoadToolSlotTests" -m:1`
- `RoadEditInputTests.Delete_OnAWholeRoad_SaysWhy [FAIL]` — `System.NotImplementedException`
- `RoadEditSightTests.ASelectedNode_IsDrawnAsAPointAsWideAsItsWidestSection [FAIL]` — `System.NotImplementedException`
- `RoadToolSlotTests.Strokes_AreStillAPendingPlan [FAIL]` — `System.NotImplementedException`
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
