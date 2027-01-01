# Historia 135: Los botones de alzado en el panel

> **Épica**: edicion-de-caminos (`production/epics/edicion-de-caminos.md`, aplazada) · **Estado**: Aplazada (y tras la 134b) · **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Origen**: r417 H4. Parte 1 de 2: aquí el panel; el cableado, en la 135b
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 9, 10 y 12 · **ADR**: ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game · **Visible**: sí.

## Criterios de aceptación
- [ ] CA-H135-1: el panel sabe mostrar las dos opciones (seguir el terreno, rasante fija), cuál está puesta, y avisar de la pulsada; oculto si no se le da modo.
- [ ] CA-H135-2: los textos salen en inglés y en español y cambian al cambiar de idioma.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` Primero solo botones; las teclas llegan con las del límite de pendiente.

## Archivos (4)
`src/Game/Tools/ToolPanel.cs`, `ToolPanel.tscn`, `data/locale/en/tools.po`, `data/locale/es/tools.po`.

## Dependencias
134b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario (con la 135b).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
