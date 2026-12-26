# Historia 140: En Editar, el clic, Supr y lo que hay que dibujar (sin Godot)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Bloqueada (133, 139) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2, 2b, 4, 10 y 15 · **ADR**: ADR-0016 (aprobado); ADR-0010 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **Cambia la simulación**: no.

## Criterios de aceptación
- [ ] CA-H140-1: con Caminos en Editar, un clic selecciona lo que dice la 131, con el radio en píxeles (139) pasado a metros del suelo; un doble clic cuenta como dos clics.
- [ ] CA-H140-2: lo que se seleccionaría bajo el cursor se da como resaltado antes del clic (regla 15), distinto de lo seleccionado.
- [ ] CA-H140-3: Supr marca lo seleccionado (133) o da el motivo para decirlo junto al cursor.
- [ ] CA-H140-4: lo que se dibuja: ejes y anchos de lo resaltado, de lo seleccionado y de lo marcado (rayado).
- [ ] CA-H140-5: Intro confirma las marcas; Esc o clic derecho sueltan primero la selección (regla 2b, paso 2).
- [ ] CA-H140-6: cambiar de subherramienta suelta la selección y conserva las marcas; en Trazar, con marcas pendientes, el clic no pone puntos y da el motivo (`[PREGUNTA]` de la 133).

## Archivos (≤ 4)
`src/Presentation/Tools/`: `RoadEditInput.cs` (nuevo), `RoadEditSight.cs` (nuevo), `RoadToolInput.cs`; `ToolSelector.cs` solo si soltar la selección con Esc lo pide.
Tests: `tests/Presentation.Tests/Tools/RoadEditInputTests.cs`, `RoadEditSightTests.cs` (nuevos).

## Dependencias
133 y 139.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
