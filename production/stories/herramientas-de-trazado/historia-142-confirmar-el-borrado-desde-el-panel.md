# Historia 142: Confirmar el borrado desde el panel, con su diálogo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Bloqueada (141) · **Capa**: Presentación · **Tipo**: UI · **Estimación**: M
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 4, 6, 7, 15 y Requisitos de interfaz (diálogos) · **ADR**: ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game · **Visible**: sí.

## Criterios de aceptación
- [ ] CA-H142-1: en Editar con marcas, el panel dice cuántos tramos se borran, y Confirmar, Deshacer, Rehacer y Descartar actúan sobre las marcas.
- [ ] CA-H142-2: confirmar (botón o Intro) abre el diálogo que desglosa lo que se destruye (regla 15); aceptar envía, cancelar deja las marcas.
- [ ] CA-H142-3: confirmado, el camino borrado deja de dibujarse en el valle.
- [ ] CA-H142-4: una orden rechazada dice su motivo en el panel, en inglés y en español.
- [ ] CA-H142-5: capturas en los dos idiomas (panel, diálogo, antes y después) revisadas por el usuario, jugando el flujo entero.

## Archivos (5)
`src/Game/Tools/RoadToolSession.cs`, `ToolPanel.cs`, `ToolPanel.tscn`, `data/locale/en/tools.po`, `data/locale/es/tools.po`. Si el diálogo pide más, se parte antes.

## Dependencias
141.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
